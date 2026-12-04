(() => {
    'use strict';

    const root = document.getElementById('localStaffGate');
    if (!root) return;
    const byId = id => document.getElementById(id);
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    const login = byId('gateLogin');
    const workspace = byId('gateWorkspace');
    const schedule = byId('gateSchedule');
    const code = byId('gateQRCode');
    const preview = byId('gatePreview');
    const confirm = byId('gateConfirm');
    const resultDialog = byId('gateResultDialog');
    const eventDialog = byId('gateEventDialog');
    const video = byId('gateVideo');
    const canvas = byId('gateCanvas');
    const keyword = byId('gateHistoryKeyword');
    const scheduleSearch = byId('gateScheduleSearch');
    const dayKey = new Intl.DateTimeFormat('sv-SE', { timeZone: 'Asia/Ho_Chi_Minh' });
    const dayFormat = new Intl.DateTimeFormat('en-GB', { timeZone: 'Asia/Ho_Chi_Minh', day: '2-digit', month: '2-digit', year: 'numeric' });
    const clockFormat = new Intl.DateTimeFormat('vi-VN', { timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit', hourCycle: 'h23' });
    const numberFormat = new Intl.NumberFormat('vi-VN');
    const svgNamespace = 'http://www.w3.org/2000/svg';
    let schedules = [];
    let view = 'home';
    let selected = null;
    let pending = null;
    let busy = false;
    let page = 1;
    let historyReady = false;
    let historyRequest = null;
    let selectedEvent = null;
    let eventVersion = 0;
    let stream = null;
    let cameraVersion = 0;
    let cameraOpening = false;
    let torchOn = false;
    let resumeCamera = false;

    function element(tag, text = '', className = '') {
        const node = document.createElement(tag);
        node.textContent = text;
        node.className = className;
        return node;
    }

    function icon(name) {
        const svg = document.createElementNS(svgNamespace, 'svg');
        const use = document.createElementNS(svgNamespace, 'use');
        svg.setAttribute('aria-hidden', 'true');
        use.setAttribute('href', '#gate-i-' + name);
        svg.append(use);
        return svg;
    }

    function timeText(value, formatter) {
        const time = Date.parse(value);
        return Number.isFinite(time) ? formatter.format(time) : '—';
    }

    function scheduleTime(item) {
        if (item.CheckInTime && item.CheckInEndTime) {
            return 'Giờ check-in ' + timeText(item.CheckInTime, clockFormat) + ' – ' + timeText(item.CheckInEndTime, clockFormat);
        }
        return 'Giờ diễn ' + timeText(item.StartTime, clockFormat);
    }

    function scheduleState(item) {
        if (['ENDED', 'CANCELED'].includes(item.Status)) {
            return ['closed', item.Status === 'ENDED' ? 'Đã kết thúc' : 'Đã hủy suất'];
        }
        const opens = Date.parse(item.CheckInTime);
        const closes = Date.parse(item.CheckInEndTime);
        if (Number.isFinite(opens) && Number.isFinite(closes)) {
            const now = Date.now();
            if (now < opens) return ['waiting', 'Chưa đến giờ check-in'];
            if (now > closes) return ['closed', 'Đã hết giờ check-in'];
            return ['ready', 'Sẵn sàng check-in'];
        }
        return ['', 'Được phân quyền'];
    }

    function scheduleCard(item, target) {
        const card = element(target ? 'button' : 'div', '', 'gate-card');
        const [state, label] = scheduleState(item);
        if (state === 'closed') card.classList.add('gate-card--closed');
        const date = element('span', '', 'gate-card-time');
        const today = timeText(item.StartTime, dayKey) === dayKey.format(Date.now());
        date.append(element('span', today ? 'Hôm nay' : timeText(item.StartTime, dayFormat)),
            element('strong', timeText(item.StartTime, clockFormat)));
        const artwork = element('span', '', 'gate-card-art');
        artwork.append(icon('calendar'));
        const details = element('span');
        const hall = element('span', '', 'gate-card-meta');
        if (item.HallName) hall.append(icon('place'), element('span', item.HallName));
        else hall.hidden = true;
        const time = element('span', '', 'gate-card-meta');
        time.append(icon('time'), element('span', scheduleTime(item)));
        const badge = element('span', label, 'gate-status');
        if (state) badge.classList.add('gate-status--' + state);
        details.append(element('strong', item.ShowName, 'gate-card-title'), hall, time, badge);
        card.append(date, artwork, details);
        if (target) {
            card.type = 'button';
            card.dataset.scheduleId = item.ScheduleId;
            const arrow = element('span', '', 'gate-card-chevron');
            arrow.append(icon('next'));
            card.append(arrow);
            card.addEventListener('click', () => selectSchedule(item.ScheduleId, target));
        }
        return card;
    }

    function renderSchedules() {
        const query = byId('gateScheduleKeyword').value.trim().toLocaleLowerCase('vi');
        const filtered = schedules.filter(item => (item.ShowName + ' ' + (item.HallName || '')).toLocaleLowerCase('vi').includes(query));
        const today = dayKey.format(Date.now());
        const home = byId('gateScheduleCards');
        const historyCards = byId('gateHistoryCards');
        const available = filtered.filter(item => scheduleState(item)[0] !== 'closed' || timeText(item.StartTime, dayKey) === today);
        const todaysShows = available.filter(item => timeText(item.StartTime, dayKey) === today)
            .sort((first, second) => Number(scheduleState(first)[0] === 'closed') - Number(scheduleState(second)[0] === 'closed'));
        const otherShows = available.filter(item => timeText(item.StartTime, dayKey) !== today);
        const ended = filtered.filter(item => scheduleState(item)[0] === 'closed');
        const remaining = filtered.filter(item => scheduleState(item)[0] !== 'closed');

        home.replaceChildren();
        historyCards.replaceChildren();
        byId('gateHomeTitle').querySelector('em').textContent = todaysShows.length || !available.length ? 'hôm nay' : 'được phân quyền';
        for (const item of todaysShows) home.append(scheduleCard(item, 'scan'));
        if (todaysShows.length && otherShows.length) home.append(element('h2', 'Suất diễn khác', 'gate-title'));
        for (const item of otherShows) home.append(scheduleCard(item, 'scan'));
        if (!available.length) home.append(element('p', query ? 'Không tìm thấy suất phù hợp.' : 'Chưa có suất diễn để soát vé.', 'gate-empty'));

        for (const item of ended) historyCards.append(scheduleCard(item, 'history-detail'));
        if (!ended.length) historyCards.append(element('p', query ? 'Không tìm thấy suất đã kết thúc.' : 'Chưa có suất đã kết thúc trong danh sách được phân quyền.', 'gate-empty'));
        if (remaining.length) {
            const otherHistory = element('details', '', 'gate-other-history');
            otherHistory.open = !ended.length || Boolean(query);
            otherHistory.append(element('summary', 'Lịch sử các suất khác'));
            for (const item of remaining) otherHistory.append(scheduleCard(item, 'history-detail'));
            historyCards.append(otherHistory);
        }
    }

    function addFact(list, label, value) {
        const row = element('div');
        row.append(element('dt', label), element('dd', value || '—'));
        list.append(row);
    }

    function notify(text = '') {
        byId('gateMessage').textContent = workspace.hidden ? '' : text;
        byId('gateLoginMessage').textContent = workspace.hidden ? text : '';
    }

    async function api(path, data, signal) {
        const response = await fetch('/local-gate/' + path, {
            method: data ? 'POST' : 'GET',
            credentials: 'same-origin',
            cache: 'no-store',
            headers: data ? { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf } : {},
            body: data ? JSON.stringify(data) : undefined,
            signal: signal ? AbortSignal.any([signal, AbortSignal.timeout(20000)]) : AbortSignal.timeout(20000)
        });
        let body = null;
        try { body = await response.json(); } catch { /* Dependency may return a status without a JSON body. */ }
        if (response.status === 401) signedOut();
        return { status: response.status, body };
    }

    function stopCamera() {
        ++cameraVersion;
        if (stream) stream.getTracks().forEach(track => track.stop());
        stream = null;
        video.srcObject = null;
        video.hidden = true;
        torchOn = false;
        byId('gateCamera').hidden = false;
        byId('gateTorch').hidden = true;
        byId('gateTorch').setAttribute('aria-pressed', 'false');
        byId('gateTorch').setAttribute('aria-label', 'Bật đèn flash');
        byId('gateCameraStop').hidden = true;
    }

    function showView(next, focus = true) {
        if ((busy || pending) && view === 'scan' && next !== 'scan') return;
        if (view === 'scan' && next !== 'scan') stopCamera();
        if (view === 'history-detail' && next !== 'history-detail') {
            historyRequest?.abort();
            ++eventVersion;
        }
        view = next;
        const generalHeader = ['home', 'history', 'profile'].includes(next);
        byId('gateHeader').hidden = !generalHeader;
        const canSearchSchedules = ['home', 'history'].includes(next);
        byId('gateSearchToggle').hidden = !canSearchSchedules;
        if (!canSearchSchedules) scheduleSearch.hidden = true;
        else if (byId('gateScheduleKeyword').value) scheduleSearch.hidden = false;
        byId('gateSearchToggle').setAttribute('aria-expanded', String(!scheduleSearch.hidden));
        const panel = root.querySelector('[data-gate-panel="' + next + '"]');
        for (const item of root.querySelectorAll('[data-gate-panel]')) item.hidden = item !== panel;
        const current = next.startsWith('history') ? 'history' : next === 'scan' ? 'home' : next;
        for (const button of root.querySelectorAll('.gate-nav [data-gate-view]')) {
            if (button.dataset.gateView === current) button.setAttribute('aria-current', 'page');
            else button.removeAttribute('aria-current');
        }
        if (focus) {
            window.scrollTo({top: 0, behavior: 'instant'});
            const title = panel.querySelector('h1');
            title.tabIndex = -1;
            title.focus({preventScroll: true});
        }
    }

    function clearPreview() {
        if (preview.open) preview.close();
        preview.hidden = true;
        confirm.textContent = 'Xác nhận check-in';
        byId('gateConfirmMessage').textContent = '';
    }

    function signedOut() {
        historyRequest?.abort();
        ++eventVersion;
        schedules = [];
        pending = selected = selectedEvent = null;
        historyReady = resumeCamera = false;
        schedule.value = code.value = keyword.value = byId('gateScheduleKeyword').value = '';
        scheduleSearch.hidden = true;
        schedule.replaceChildren(new Option('Chọn suất', ''));
        schedule.disabled = code.disabled = false;
        clearPreview();
        resultDialog.close();
        eventDialog.close();
        stopCamera();
        for (const id of ['gateHistory', 'gateHistoryCards', 'gateHistorySchedule', 'gateScheduleCards', 'gateStats', 'gateProfile', 'gateEventInfo']) byId(id).replaceChildren();
        for (const id of ['gateUsername', 'gateAvatar', 'gatePageInfo']) byId(id).textContent = '';
        workspace.hidden = true;
        byId('gateSignIn').hidden = false;
        notify();
        view = 'home';
    }

    async function loadWorkspace() {
        try {
            const [list, profile] = await Promise.all([api('schedules'), api('profile')]);
            if (list.status === 401 || profile.status === 401) {
                signedOut();
                return;
            }
            if (!Array.isArray(list.body?.Data?.Items) || !profile.body?.Data || list.status !== 200 || profile.status !== 200) {
                notify('Chưa tải được danh sách suất được phân quyền.');
                return;
            }
            schedules = list.body.Data.Items.slice().sort((first, second) => Date.parse(first.StartTime) - Date.parse(second.StartTime));
            const staff = profile.body.Data;
            const username = staff.Username || 'Nhân viên';
            byId('gateUsername').textContent = username;
            byId('gateAvatar').textContent = Array.from(username.trim()).slice(0, 2).join('').toLocaleUpperCase('vi');
            const profileCard = byId('gateProfile');
            profileCard.replaceChildren();
            addFact(profileCard, 'Tài khoản', username);
            addFact(profileCard, 'Hạn phiên', timeText(staff.ExpiresAtUtc, clockFormat) + ' · ' + timeText(staff.ExpiresAtUtc, dayFormat));
            schedule.replaceChildren(new Option('Chọn suất', ''), ...schedules.map(item => new Option(item.ShowName, item.ScheduleId)));
            renderSchedules();
            notify();
            byId('gateSignIn').hidden = true;
            workspace.hidden = false;
            showView('home', false);
        } catch { notify('Chưa kết nối được hệ thống soát vé.'); }
    }

    function selectSchedule(id, target) {
        if (busy || pending) return;
        const item = schedules.find(entry => entry.ScheduleId === id);
        if (!item) return;

        historyRequest?.abort();
        ++eventVersion;
        selected = selectedEvent = null;
        historyReady = false;
        page = 1;
        schedule.value = String(id);
        code.value = keyword.value = '';
        clearPreview();
        resultDialog.close();
        eventDialog.close();
        notify();

        byId('gateScanTitle').textContent = item.ShowName;
        byId('gateScanVenue').textContent = item.HallName || '';
        byId('gateScanTime').textContent = scheduleTime(item);
        byId('gateHistoryTitle').textContent = item.ShowName;
        byId('gateHistorySchedule').replaceChildren(scheduleCard(item));
        for (const id of ['gateHistory', 'gateStats', 'gatePageInfo']) byId(id).replaceChildren();
        for (const id of ['gatePrevious', 'gateNext', 'gatePrint']) byId(id).disabled = true;
        showView(target);
        if (target === 'history-detail') loadHistory();
    }

    login.addEventListener('submit', async event => {
        event.preventDefault();
        if (busy || !login.reportValidity()) return;
        busy = true;
        const button = login.querySelector('button');
        button.disabled = true;
        try {
            const response = await api('login', { Username: login.elements.username.value, Password: login.elements.password.value });
            if (response.status === 200) await loadWorkspace();
            else notify(response.status === 429 ? 'Đã quá số lần thử. Vui lòng thử lại sau 15 phút.' : 'Không đăng nhập được. Kiểm tra tài khoản và quyền suất.');
        } catch { notify('Mất kết nối khi đăng nhập. Vui lòng thử lại.'); }
        finally {
            login.elements.password.value = '';
            busy = false;
            button.disabled = false;
        }
    });

    function showResult(success, title, description = '', seat = '') {
        resultDialog.dataset.result = success ? 'success' : 'error';
        byId('gateResultIcon').setAttribute('href', '#gate-i-' + (success ? 'check' : 'close'));
        byId('gateResultTitle').textContent = title;
        byId('gateResultDescription').textContent = description;
        byId('gateResultSeatName').textContent = seat;
        byId('gateResultSeat').hidden = !seat;
        byId('gateResultContinue').textContent = success ? 'Tiếp tục quét' : 'Quét lại';
        if (!resultDialog.open) resultDialog.showModal();
    }

    function scanError(response) {
        if (response.status === 403) return ['Không có quyền soát vé', 'Bạn không có quyền soát vé cho suất này.'];
        if (response.status === 409) {
            const copy = {
                'Ticket revoked or already checked in': 'Vé này đã được check-in hoặc đã bị vô hiệu.',
                'Outside check-in window': 'Suất diễn đang ngoài khung giờ check-in.',
                'Ticket stock is inconsistent': 'Ghế của vé chưa đủ điều kiện soát vé.',
                'Request key conflict': 'Yêu cầu xác nhận không khớp. Hãy quét lại vé.'
            };
            return ['Không thể check-in', copy[response.body?.Description] || 'Vé không còn hợp lệ cho lượt xác nhận này.'];
        }
        if (response.status >= 500) return ['Chưa kiểm tra được vé', 'Hãy thử lại khi kết nối ổn định.'];
        return ['Mã QR không hợp lệ', 'Mã vé không hợp lệ cho suất đã chọn.'];
    }

    async function validate() {
        if (busy || pending || view !== 'scan' || !schedule.value || !code.value.trim()) return;
        busy = true;
        resumeCamera = Boolean(stream) || resumeCamera;
        stopCamera();
        clearPreview();
        selected = null;
        byId('gateValidate').disabled = true;
        notify();
        try {
            const request = { ScheduleId: Number(schedule.value), QRCode: code.value.trim() };
            const response = await api('validate', request);
            if (response.status === 401) return;
            if (response.status === 200 && response.body?.ResponseCode > 0 && response.body.Data) {
                const ticket = response.body.Data;
                selected = { request, seat: ticket.SeatName };
                byId('gatePreviewSeat').textContent = ticket.SeatName || '—';
                byId('gateTicketInfo').textContent = [ticket.TicketCode, ticket.CustomerName].filter(Boolean).join(' · ');
                preview.hidden = false;
                preview.showModal();
            } else showResult(false, ...scanError(response));
        } catch { showResult(false, 'Chưa kiểm tra được vé', 'Mất kết nối. Vui lòng thử lại.'); }
        finally {
            busy = false;
            byId('gateValidate').disabled = false;
        }
    }

    byId('gateScanForm').addEventListener('submit', event => {
        event.preventDefault();
        validate();
    });

    async function confirmCheckIn() {
        if (busy || !selected) return;
        pending ||= { ...selected.request, RequestId: crypto.randomUUID() };
        busy = true;
        for (const control of [confirm, schedule, code, byId('gatePreviewClose')]) control.disabled = true;
        byId('gateConfirmMessage').textContent = '';
        try {
            const response = await api('confirm', pending);
            if (response.status === 401) return;
            if (response.status >= 500) throw new Error();
            const seat = response.body?.Data?.SeatName || selected.seat;
            pending = selected = null;
            code.value = '';
            clearPreview();
            if (response.status === 200 && response.body?.ResponseCode > 0) {
                showResult(true, 'Check-in thành công', '', seat);
            } else showResult(false, ...scanError(response));
        } catch {
            byId('gateConfirmMessage').textContent = 'Chưa xác định kết quả. Hãy xác nhận lại để kiểm tra cùng yêu cầu.';
            confirm.textContent = 'Kiểm tra lại xác nhận vừa gửi';
        } finally {
            busy = false;
            confirm.disabled = false;
            for (const control of [schedule, code, byId('gatePreviewClose')]) control.disabled = Boolean(pending);
        }
    }

    function restartScan() {
        code.value = '';
        if (resumeCamera) openCamera();
        else code.focus();
        resumeCamera = false;
    }

    confirm.addEventListener('click', confirmCheckIn);
    byId('gatePreviewClose').addEventListener('click', () => {
        if (busy || pending) return;
        clearPreview();
        selected = null;
        restartScan();
    });
    preview.addEventListener('cancel', event => {
        event.preventDefault();
        byId('gatePreviewClose').click();
    });
    byId('gateResultContinue').addEventListener('click', () => {
        resultDialog.close();
        restartScan();
    });
    resultDialog.addEventListener('cancel', event => {
        event.preventDefault();
        byId('gateResultContinue').click();
    });

    function renderHistory(items) {
        const list = byId('gateHistory');
        list.replaceChildren();
        for (const item of items) {
            const row = element('article', '', 'gate-history-item');
            const badge = element('span', '', 'gate-result-icon');
            badge.append(icon('check'));
            const detail = element('div');
            const codeLine = element('p', 'Mã vé: ');
            codeLine.append(element('strong', item.TicketCode));
            const meta = [item.SeatName && 'Ghế ' + item.SeatName, item.Actor, timeText(item.CreatedAtUtc, clockFormat)].filter(Boolean);
            const button = element('button', 'Chi tiết');
            button.type = 'button';
            button.addEventListener('click', () => loadEvent(item.EventId));
            detail.append(codeLine, element('p', meta.join(' · '), 'gate-history-entry-meta'), button);
            row.append(badge, detail);
            list.append(row);
        }
        if (!items.length) list.append(element('p', 'Chưa có kết quả phù hợp.', 'gate-empty'));
    }

    function renderStats(data) {
        const stats = byId('gateStats');
        const issued = element('p', 'Tổng vé', 'gate-stat');
        issued.append(element('strong', numberFormat.format(data.Issued)));
        const checked = element('p', 'Vé đã check-in', 'gate-stat gate-stat--checked');
        checked.append(element('strong', numberFormat.format(data.CheckedIn)));
        stats.replaceChildren(issued, checked);
        if (data.Revoked > 0) stats.append(element('p', 'Vé vô hiệu: ' + numberFormat.format(data.Revoked), 'gate-revoked'));
    }

    async function loadHistory(replace = false) {
        if (view !== 'history-detail' || busy || !schedule.value || workspace.hidden) return;
        if (historyRequest && !replace) return;
        historyRequest?.abort();
        const request = new AbortController();
        historyRequest = request;
        const id = schedule.value;
        const pageNumber = page;
        const filter = keyword.value.trim();
        historyReady = false;
        byId('gatePrint').disabled = true;
        try {
            const params = new URLSearchParams({ scheduleId: id, page: pageNumber, keyword: filter });
            const [history, stats] = await Promise.all([
                api('history?' + params, null, request.signal),
                api('stats?scheduleId=' + id, null, request.signal)
            ]);
            if (request.signal.aborted || id !== schedule.value || view !== 'history-detail' || workspace.hidden) return;
            if (history.status !== 200 || stats.status !== 200 || !Array.isArray(history.body?.Data?.Items) || !stats.body?.Data) {
                byId('gateHistory').replaceChildren();
                byId('gateStats').replaceChildren();
                notify('Chưa đọc được lịch sử hoặc quyền suất đã thay đổi.');
                return;
            }
            const data = history.body.Data;
            renderHistory(data.Items);
            renderStats(stats.body.Data);
            byId('gatePageInfo').textContent = 'Trang ' + pageNumber + ' · ' + data.Total + ' kết quả' + (filter ? ' cho “' + filter + '”' : '');
            historyReady = true;
            byId('gatePrint').disabled = !data.Items.length;
            byId('gatePrevious').disabled = pageNumber <= 1;
            byId('gateNext').disabled = pageNumber * 20 >= data.Total;
            if (byId('gateMessage').textContent.startsWith('Chưa đọc được lịch sử')) notify();
        } catch {
            if (!request.signal.aborted) notify('Chưa đọc được lịch sử. Vui lòng thử lại.');
        } finally {
            if (historyRequest === request) historyRequest = null;
        }
    }

    async function loadEvent(eventId) {
        if (!Number.isSafeInteger(eventId) || eventId <= 0 || view !== 'history-detail' || !schedule.value) return false;
        const version = ++eventVersion;
        const id = schedule.value;
        try {
            const response = await api('detail?scheduleId=' + id + '&eventId=' + eventId);
            if (version !== eventVersion || id !== schedule.value || view !== 'history-detail' || workspace.hidden) return false;
            if (response.status !== 200 || !response.body?.Data) {
                selectedEvent = null;
                eventDialog.close();
                notify('Chưa đọc được chi tiết check-in.');
                return false;
            }
            const item = response.body.Data;
            const info = byId('gateEventInfo');
            info.replaceChildren();
            addFact(info, 'Chương trình', item.ShowName);
            addFact(info, 'Suất', timeText(item.StartTime, clockFormat) + ' · ' + timeText(item.StartTime, dayFormat));
            addFact(info, 'Mã vé', item.TicketCode);
            addFact(info, 'Ghế', item.SeatName);
            addFact(info, 'Nhân viên', item.Actor);
            addFact(info, 'Check-in', timeText(item.CreatedAtUtc, clockFormat) + ' · ' + timeText(item.CreatedAtUtc, dayFormat));
            selectedEvent = eventId;
            if (!eventDialog.open) eventDialog.showModal();
            return true;
        } catch {
            notify('Chưa đọc được chi tiết check-in.');
            return false;
        }
    }

    function printView(name) {
        document.body.dataset.gatePrint = name;
        window.print();
    }

    root.querySelectorAll('[data-gate-view]').forEach(button => button.addEventListener('click', () => {
        if (pending && view === 'scan') return;
        if (view === 'scan' && busy) return;
        notify();
        showView(button.dataset.gateView);
    }));

    byId('gateSearchToggle').addEventListener('click', () => {
        scheduleSearch.hidden = !scheduleSearch.hidden;
        byId('gateSearchToggle').setAttribute('aria-expanded', String(!scheduleSearch.hidden));
        if (!scheduleSearch.hidden) byId('gateScheduleKeyword').focus();
        else {
            byId('gateScheduleKeyword').value = '';
            renderSchedules();
        }
    });
    scheduleSearch.addEventListener('submit', event => event.preventDefault());
    byId('gateScheduleKeyword').addEventListener('input', renderSchedules);
    schedule.addEventListener('change', () => selectSchedule(Number(schedule.value), view.startsWith('history') ? 'history-detail' : 'scan'));
    byId('gateHistorySearch').addEventListener('submit', event => {
        event.preventDefault();
        page = 1;
        loadHistory(true);
    });
    byId('gatePrevious').addEventListener('click', () => { if (page > 1 && !historyRequest) { --page; loadHistory(); } });
    byId('gateNext').addEventListener('click', () => { if (!historyRequest) { ++page; loadHistory(); } });
    byId('gateEventClose').addEventListener('click', () => eventDialog.close());
    byId('gatePrint').addEventListener('click', async () => {
        await loadHistory(true);
        if (historyReady && view === 'history-detail' && !byId('gatePrint').disabled) printView('history');
    });
    byId('gateEventPrint').addEventListener('click', async () => {
        if (await loadEvent(selectedEvent)) printView('detail');
    });
    window.addEventListener('afterprint', () => delete document.body.dataset.gatePrint);

    byId('gateLogout').addEventListener('click', async () => {
        if (busy) return;
        busy = true;
        try {
            const response = await api('logout', {});
            if (response.status !== 200 && response.status !== 401) throw new Error();
            signedOut();
            notify('Đã đăng xuất.');
        } catch { notify('Chưa xác nhận đăng xuất. Vui lòng thử lại.'); }
        finally { busy = false; }
    });

    async function openCamera() {
        if (stream || cameraOpening || busy || pending || view !== 'scan' || !schedule.value) return;
        cameraOpening = true;
        byId('gateCamera').disabled = true;
        const version = ++cameraVersion;
        try {
            const opened = await navigator.mediaDevices.getUserMedia({video: {facingMode: {ideal: 'environment'}}, audio: false});
            if (version !== cameraVersion || workspace.hidden || view !== 'scan') {
                opened.getTracks().forEach(track => track.stop());
                return;
            }
            stream = opened;
            video.srcObject = stream;
            video.hidden = false;
            byId('gateCamera').hidden = true;
            byId('gateCameraStop').hidden = false;
            byId('gateTorch').hidden = opened.getVideoTracks()[0]?.getCapabilities?.().torch !== true;
            await video.play();
            const context = canvas.getContext('2d', {willReadFrequently: true});
            if (!context || typeof jsQR !== 'function') throw new Error();
            notify();
            function readFrame() {
                if (!stream || version !== cameraVersion) return;
                if (!busy && video.readyState >= 2) {
                    canvas.width = video.videoWidth;
                    canvas.height = video.videoHeight;
                    context.drawImage(video, 0, 0);
                    const pixels = context.getImageData(0, 0, canvas.width, canvas.height);
                    const result = jsQR(pixels.data, pixels.width, pixels.height);
                    if (result?.data) {
                        code.value = result.data;
                        validate();
                        return;
                    }
                }
                requestAnimationFrame(readFrame);
            }
            requestAnimationFrame(readFrame);
        } catch {
            if (version === cameraVersion) {
                stopCamera();
                notify('Không mở được camera. Bạn có thể nhập mã QR thủ công.');
            }
        } finally {
            cameraOpening = false;
            byId('gateCamera').disabled = false;
        }
    }

    byId('gateCamera').addEventListener('click', openCamera);
    byId('gateCameraStop').addEventListener('click', stopCamera);
    byId('gateTorch').addEventListener('click', async () => {
        const track = stream?.getVideoTracks()[0];
        if (!track || track.getCapabilities?.().torch !== true) return;
        const button = byId('gateTorch');
        button.disabled = true;
        try {
            await track.applyConstraints({advanced: [{torch: !torchOn}]});
            if (track !== stream?.getVideoTracks()[0]) return;
            torchOn = !torchOn;
            button.setAttribute('aria-pressed', String(torchOn));
            button.setAttribute('aria-label', torchOn ? 'Tắt đèn flash' : 'Bật đèn flash');
        } catch { notify('Thiết bị chưa điều khiển được đèn flash.'); }
        finally { button.disabled = false; }
    });

    window.addEventListener('pagehide', stopCamera);
    document.addEventListener('visibilitychange', () => { if (document.hidden) stopCamera(); });
    setInterval(loadHistory, 5000);
    loadWorkspace();
})();
