(() => {
    'use strict';
    const root = document.getElementById('localBooking');
    if (!root) return;
    const scheduleSelect = document.getElementById('localSchedule');
    const message = document.getElementById('localBookingMessage');
    const map = document.getElementById('localSeatMap');
    const next = document.getElementById('localHoldNext');
    const release = document.getElementById('localHoldRelease');
    const retry = document.getElementById('localHoldRetry');
    const byId = id => document.getElementById(id);
    const confirmation = byId('localHoldConfirmation');
    const payment = byId('localPaymentSection');
    const vietQrEnabled = payment.dataset.paymentMode === 'live';
    const paymentTotal = byId('localPaymentTotal');
    const paymentMessage = byId('localPaymentMessage');
    const choosePayment = byId('localChoosePayment');
    const paymentBack = byId('localPaymentBack');
    const createOrder = byId('localCreateOrder');
    const seatSection = byId('localSeatSection');
    const dateSection = byId('localScheduleSection');
    const dateStrip = byId('localBookingDates');
    const seatDateStrip = byId('localSeatDates');
    const returnToDates = byId('localReturnToDates');
    const eventCard = byId('localCheckoutEvent');
    const continueToSeats = byId('localChooseSeats');
    const timer = byId('localHoldTimer');
    const sessionLogin = byId('localBookingSessionLogin');
    const csrf = root.querySelector('[name="__RequestVerificationToken"]').value;
    const authenticated = root.dataset.authenticated === 'true';
    const money = new Intl.NumberFormat('vi-VN', { style: 'currency', currency: 'VND' });
    let scheduleId = Number(root.dataset.scheduleId) || 0;
    let snapshot = null;
    let busy = false;
    let pending = null;
    let serverClockAt = 0;
    let localClockAt = 0;
    let readInFlight = false;
    let readSequence = 0;
    let lastReadAt = 0;
    let hub = null;
    let orderRequest = null;
    const voucherInput = document.getElementById('localVoucherCode'), voucherButton = document.getElementById('localVoucherPreview'), voucherMessage = document.getElementById('localVoucherMessage');
    let voucherQuote = null, voucherBusy = false;
    let step = 1, selectedDate = '', zoom = 1;
    let schedules = [];
    const schedulesByDate = new Map();
    const details = new Map(), detailLoading = new Set(), filteredTiers = new Set();
    const dayFormat = new Intl.DateTimeFormat('sv-SE', {timeZone: 'Asia/Ho_Chi_Minh', year: 'numeric', month: '2-digit', day: '2-digit'});
    const today = dayFormat.format(new Date());
    let visibleMonth = calendarMonth(today);
    const timeFormat = new Intl.DateTimeFormat('vi-VN', {timeZone: 'Asia/Ho_Chi_Minh', hour: '2-digit', minute: '2-digit'});
    const formatEventTime = window.utils.formatVietnamDateTime;
    const weekdayLabels = ['Chủ nhật', 'Thứ 2', 'Thứ 3', 'Thứ 4', 'Thứ 5', 'Thứ 6', 'Thứ 7'];
    const unavailableStatuses = {
        READY: 'Chưa mở bán',
        PAUSED: 'Tạm dừng bán',
        SOLD_OUT: 'Hết vé',
        CLOSE_SALE: 'Đã đóng bán',
        RUNNING: 'Đang diễn'
    };

    function notify(text, error = false) {
        message.textContent = text;
        message.hidden = !text;
        message.dataset.error = String(error);
    }

    function element(tag, text = '', className = '') {
        const node = document.createElement(tag);
        node.textContent = text;
        node.className = className;
        return node;
    }

    function button(text, className, pressed, action) {
        const node = element('button', text, className);
        node.type = 'button';
        node.setAttribute('aria-pressed', String(pressed));
        node.addEventListener('click', action);
        return node;
    }

    function vietTime(value) {
        return new Date(/[Zz]|[+-]\d\d:\d\d$/.test(value) ? value : value + '+07:00');
    }

    function calendarMonth(day) {
        return Number(day.slice(0, 4)) * 12 + Number(day.slice(5, 7)) - 1;
    }

    function currentSchedule() {
        return schedules.find(item => item.ScheduleId === scheduleId);
    }

    function updateUrl() {
        const url = new URL(location.href);
        url.searchParams.set('step', String(step));
        if (scheduleId) url.searchParams.set('scheduleId', String(scheduleId));
        else url.searchParams.delete('scheduleId');
        history.replaceState(null, '', url);
        const target = '/dang-nhap?returnUrl=' + encodeURIComponent(url.pathname + url.search);
        sessionLogin.href = target;
        const login = byId('localBookingLogin');
        if (login) login.href = target;
    }

    function goToStep(value, focus = false) {
        step = value;
        dateSection.hidden = value !== 1;
        seatSection.hidden = value !== 2;
        confirmation.hidden = value !== 3;
        payment.hidden = value !== 4;
        eventCard.hidden = value === 1;
        returnToDates.disabled = value !== 2 || busy || !!pending;
        root.querySelectorAll('[data-checkout-step]').forEach(item => {
            const number = Number(item.dataset.checkoutStep);
            item.dataset.complete = String(number < step);
            if (number === step) item.setAttribute('aria-current', 'step');
            else item.removeAttribute('aria-current');
        });
        updateUrl();
        if (focus) {
            const heading = byId(['', 'localScheduleHeading', 'localSeatHeading', 'localConfirmHeading', 'localPaymentHeading'][value]);
            heading.focus({preventScroll: true});
            root.querySelector('.checkout-progress').scrollIntoView({block: 'start'});
        }
    }

    function showArt(path) {
        let url;
        try { url = path ? new URL(path, location.origin) : null; } catch { url = null; }
        const valid = url && (url.origin === location.origin || url.origin === 'http://localhost:9100' || url.origin === 'http://127.0.0.1:9100');
        const poster = byId('localEventPoster');
        const posterUrl = valid ? url.href : new URL('/images/home/media-placeholder.svg', location.origin).href;
        if (poster.src !== posterUrl) poster.src = posterUrl;
    }

    function renderEvent() {
        const item = currentSchedule();
        if (!item) return;
        const metadata = details.get(scheduleId);
        showArt(metadata?.PosterUrl || metadata?.AvatarUrl);
        byId('localEventTitle').textContent = byId('localConfirmShow').textContent = item.ShowName;
        const displayTime = formatEventTime(item.start);
        const [clock, day] = displayTime.split(' ');
        byId('localEventTime').textContent = clock;
        byId('localEventDate').textContent = day;
        byId('localConfirmTime').textContent = displayTime;
        const hall = metadata?.HallName || '';
        byId('localEventHall').textContent = metadata?.VenueName || hall;
        byId('localEventAddress').textContent = metadata?.VenueAddr || '';
        byId('localEventLocation').hidden = !metadata?.VenueName && !hall;
        byId('localConfirmHall').textContent = hall;
        byId('localConfirmHall').hidden = byId('localConfirmHallLabel').hidden = !hall;
        const sale = byId('localEventSaleTimes');
        for (const [id, timestamp] of [['localEventOpenSale', metadata?.OpenSaleTime], ['localEventCloseSale', metadata?.CloseSaleTime]]) {
            const field = byId(id);
            field.hidden = !timestamp;
            field.querySelector('dd').textContent = timestamp ? formatEventTime(vietTime(timestamp)) : '';
        }
        sale.hidden = !metadata?.OpenSaleTime && !metadata?.CloseSaleTime;
    }

    async function fetchDayDetails(day) {
        const pendingDetails = schedules.filter(item => item.day === day && !details.has(item.ScheduleId) && !detailLoading.has(item.ScheduleId));
        for (const item of pendingDetails) detailLoading.add(item.ScheduleId);
        for (let i = 0; i < pendingDetails.length; i += 4) {
            await Promise.all(pendingDetails.slice(i, i + 4).map(async item => {
                try {
                    const response = await fetch('/dat-ve/GetScheduleDetailJson?scheduleId=' + item.ScheduleId, {
                        credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(8000)
                    });
                    if (response.ok) {
                        const {detail} = await response.json();
                        if (detail?.ResponseCode === 1 && detail.Data?.ScheduleId === item.ScheduleId && detail.Data.ShowID === item.ShowId)
                            details.set(item.ScheduleId, detail.Data);
                    }
                } catch { /* Base schedule and seat selection remain available. */ }
                finally { detailLoading.delete(item.ScheduleId); }
            }));
        }
        if (selectedDate === day) {
            renderTimes();
            renderEvent();
        }
    }

    function dateButton(day, change) {
        const node = button('', 'checkout-date', day === selectedDate, change);
        node.dataset.day = day;
        const weekday = new Date(day + 'T00:00:00Z').getUTCDay();
        const statuses = (schedulesByDate.get(day) || []).map(item => item.Status);
        const canBook = statuses.includes('OPEN_SALE');
        const status = canBook ? 'Có lịch' : statuses.every(value => value === statuses[0])
            ? unavailableStatuses[statuses[0]] || 'Không mở bán' : 'Không mở bán';
        const shortDate = day.slice(8) + '/' + day.slice(5, 7);
        node.dataset.unavailableDay = String(statuses.length > 0 && !canBook);
        const dateLabel = weekdayLabels[weekday] + ', ' + shortDate + '/' + day.slice(0, 4);
        node.setAttribute('aria-label', dateLabel + ' · ' + (statuses.length ? status : 'Không có suất diễn'));
        node.append(element('span', weekdayLabels[weekday]), element('strong', shortDate));
        if (statuses.length) node.append(element('small', status));
        node.disabled = busy || !!pending;
        return node;
    }

    function keepSelectedDateVisible(strip) {
        const selected = strip.querySelector('[aria-pressed="true"]');
        if (!selected || !strip.clientWidth) return;
        const card = selected.getBoundingClientRect();
        const viewport = strip.getBoundingClientRect();
        if (card.left < viewport.left || card.right > viewport.right)
            strip.scrollLeft += (card.left + card.right - viewport.left - viewport.right) / 2;
    }

    function renderDates() {
        const year = Math.floor(visibleMonth / 12);
        const month = visibleMonth % 12 + 1;
        const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate();
        const prefix = year + '-' + String(month).padStart(2, '0') + '-';
        const days = Array.from({length: daysInMonth}, (_, index) => prefix + String(index + 1).padStart(2, '0'));
        byId('localMonthLabel').textContent = 'Tháng ' + month + ', ' + year;
        byId('localSeatMonthLabel').textContent = byId('localMonthLabel').textContent;
        byId('localMonthPrev').disabled = byId('localSeatMonthPrev').disabled = busy || !!pending || visibleMonth === 100 * 12;
        byId('localMonthNext').disabled = byId('localSeatMonthNext').disabled = busy || !!pending || visibleMonth === 9999 * 12 + 11;
        for (const strip of [dateStrip, seatDateStrip]) {
            const scroll = strip.firstElementChild?.dataset.day === days[0] ? strip.scrollLeft : 0;
            strip.replaceChildren(...days.map(day => dateButton(day, () => {
                selectDate(day);
                if (strip.clientWidth) strip.querySelector('[aria-pressed="true"]')?.focus({preventScroll: true});
            })));
            strip.scrollLeft = scroll;
            keepSelectedDateVisible(strip);
        }
        updateDateArrows();
    }

    function updateDateArrows() {
        const end = dateStrip.scrollWidth - dateStrip.clientWidth;
        const previous = byId('localDatesPrev');
        const nextDates = byId('localDatesNext');
        const edgeTolerance = 5;
        previous.hidden = nextDates.hidden = end <= edgeTolerance;
        previous.disabled = busy || !!pending || dateStrip.scrollLeft <= edgeTolerance;
        nextDates.disabled = busy || !!pending || dateStrip.scrollLeft >= end - edgeTolerance;
    }

    function renderTimes() {
        const groups = new Map();
        const active = document.activeElement;
        const dayIsVisible = !!selectedDate && calendarMonth(selectedDate) === visibleMonth;
        const dayTimes = dayIsVisible ? schedulesByDate.get(selectedDate) || [] : [];
        const empty = byId('localDateAvailability');
        empty.textContent = dayIsVisible ? 'Ngày này chưa có suất diễn.' : 'Chọn ngày để xem địa điểm và khung giờ.';
        empty.hidden = dayTimes.length > 0;
        for (const item of dayTimes) {
            const metadata = details.get(item.ScheduleId);
            const key = metadata?.VenueId ? 'venue-' + metadata.VenueId : metadata?.HallId ? 'hall-' + metadata.HallId : 'unknown';
            if (!groups.has(key)) {
                groups.set(key, {
                    name: metadata?.VenueName || metadata?.HallName || 'Suất biểu diễn',
                    address: metadata?.VenueAddr,
                    items: []
                });
            }
            groups.get(key).items.push(item);
        }
        const timeButton = (item, showHall = false) => {
            const time = timeFormat.format(item.start);
            const hall = details.get(item.ScheduleId)?.HallName;
            const node = button(time, 'checkout-time', scheduleId === item.ScheduleId, () => selectSchedule(item.ScheduleId));
            const unavailable = item.Status !== 'OPEN_SALE';
            if (unavailable) node.dataset.unavailable = 'true';
            node.disabled = busy || !!pending || unavailable;
            node.dataset.schedule = String(item.ScheduleId);
            const status = unavailable ? unavailableStatuses[item.Status] || 'Không mở bán' : '';
            if (showHall && hall) node.append(element('small', hall));
            if (status) node.append(element('small', status));
            node.setAttribute('aria-label', [time, hall || item.ShowName, status].filter(Boolean).join(' · '));
            return node;
        };
        const desktopTimes = byId('localBookingTimes');
        desktopTimes.replaceChildren();
        for (const {name, address, items} of groups.values()) {
            const card = element('article', '', 'checkout-card checkout-venue');
            card.append(element('h3', name));
            if (address) card.append(element('p', address, 'checkout-venue-address'));
            const row = element('div', '', 'checkout-venue-times');
            const controls = element('div', '', 'checkout-seat-times');
            const counts = new Map();
            for (const item of items) {
                const time = timeFormat.format(item.start);
                counts.set(time, (counts.get(time) ?? 0) + 1);
            }
            controls.append(...items.map(item => timeButton(item, counts.get(timeFormat.format(item.start)) > 1)));
            row.append(element('span', 'Khung giờ chiếu', 'checkout-venue-time-label'), controls);
            card.append(row);
            desktopTimes.append(card);
        }
        const sidebarTimes = byId('localSeatTimes');
        sidebarTimes.replaceChildren(...dayTimes.map(item => timeButton(item)));
        if (active?.dataset.schedule)
            (step === 1 ? desktopTimes : sidebarTimes).querySelector('[data-schedule="' + Number(active.dataset.schedule) + '"]')?.focus({preventScroll: true});
        continueToSeats.disabled = busy || !!pending || !dayIsVisible || !scheduleId;
    }

    function selectDate(day) {
        if (!day || busy || pending) return;
        selectedDate = day;
        visibleMonth = calendarMonth(day);
        const current = currentSchedule();
        if (current?.day !== day || current.Status !== 'OPEN_SALE') {
            const first = schedulesByDate.get(day)?.find(item => item.Status === 'OPEN_SALE');
            selectSchedule(first?.ScheduleId ?? 0);
            if (!first && step !== 1) goToStep(1, true);
        }
        renderDates();
        renderTimes();
        fetchDayDetails(day);
    }

    function selectSchedule(id) {
        if (busy || pending || (id !== 0 && !schedules.some(item => item.ScheduleId === id && item.Status === 'OPEN_SALE'))) return;
        const changed = scheduleId !== id;
        scheduleId = id;
        scheduleSelect.value = id ? String(id) : '';
        if (changed) {
            snapshot = null;
            lastReadAt = 0;
            ++readSequence;
            zoom = 1;
            filteredTiers.clear();
            byId('localSeatTiers').replaceChildren();
            delete byId('localSeatTiers').dataset.tiers;
            byId('localSelectedSeats').replaceChildren();
            byId('localHoldSummary').textContent = 'Ghế đã chọn (0)';
            byId('localSeatTotal').textContent = money.format(0);
            timer.hidden = true;
            map.replaceChildren();
            if (step !== 1 && id) refresh();
        }
        updateUrl();
        renderEvent();
        renderTimes();
    }

    function moveMonth(offset) {
        const target = visibleMonth + offset;
        if (busy || pending || target < 100 * 12 || target > 9999 * 12 + 11) return;
        visibleMonth = target;
        renderDates();
        renderTimes();
    }

    byId('localMonthPrev').onclick = byId('localSeatMonthPrev').onclick = () => moveMonth(-1);
    byId('localMonthNext').onclick = byId('localSeatMonthNext').onclick = () => moveMonth(1);
    byId('localDatesPrev').onclick = () => dateStrip.scrollBy({left: -dateStrip.clientWidth * .85, behavior: 'smooth'});
    byId('localDatesNext').onclick = () => dateStrip.scrollBy({left: dateStrip.clientWidth * .85, behavior: 'smooth'});
    dateStrip.addEventListener('scroll', updateDateArrows, {passive: true});
    for (const strip of [dateStrip, seatDateStrip]) {
        let width = 0;
        new ResizeObserver(([entry]) => {
            if (entry.contentRect.width === width) return;
            width = entry.contentRect.width;
            keepSelectedDateVisible(strip);
            if (strip === dateStrip) updateDateArrows();
        }).observe(strip);
        enableCalendarDrag(strip);
    }

    function enableCalendarDrag(strip) {
        let pointer = null;
        let dragged = false;
        strip.addEventListener('pointerdown', event => {
            dragged = false;
            if (event.pointerType !== 'mouse' || event.button !== 0 || strip.scrollWidth <= strip.clientWidth) return;
            pointer = {id: event.pointerId, x: event.clientX, scroll: strip.scrollLeft};
        });
        strip.addEventListener('pointermove', event => {
            if (pointer?.id !== event.pointerId || !event.buttons) return;
            const distance = pointer.x - event.clientX;
            if (!dragged && Math.abs(distance) < 6) return;
            if (!dragged) {
                dragged = true;
                strip.dataset.dragging = 'true';
                strip.setPointerCapture(event.pointerId);
            }
            strip.scrollLeft = pointer.scroll + distance;
        });
        function endDrag(event) {
            if (pointer?.id !== event.pointerId) return;
            pointer = null;
            delete strip.dataset.dragging;
        }
        strip.addEventListener('pointerup', endDrag);
        strip.addEventListener('pointercancel', endDrag);
        strip.addEventListener('lostpointercapture', endDrag);
        strip.addEventListener('pointerleave', event => { if (!dragged) endDrag(event); });
        strip.addEventListener('click', event => {
            if (!dragged || event.detail === 0) return;
            event.preventDefault();
            event.stopPropagation();
        }, true);
    }
    continueToSeats.onclick = () => {
        if (!scheduleId || busy || pending || calendarMonth(selectedDate) !== visibleMonth) return;
        goToStep(2, true);
        refresh();
    };
    returnToDates.onclick = () => {
        if (step === 2 && !busy && !pending) goToStep(1, true);
    };

    function setZoom(factor) {
        zoom = Math.max(.65, Math.min(2, factor));
        const drawing = map.querySelector('.checkout-seat-drawing');
        if (drawing && map.clientWidth) {
            const availableWidth = map.clientWidth - 10;
            const availableHeight = parseFloat(getComputedStyle(map).maxHeight) - 16;
            const fit = Math.max(.34, Math.min(1, availableWidth / drawing.offsetWidth, availableHeight / drawing.offsetHeight));
            drawing.style.zoom = String(fit * zoom);
        }
        byId('localSeatZoomIn').disabled = zoom >= 2;
        byId('localSeatZoomOut').disabled = zoom <= .65;
    }
    byId('localSeatZoomIn').onclick = () => setZoom(zoom + .2);
    byId('localSeatZoomOut').onclick = () => setZoom(zoom - .2);
    byId('localSeatZoomReset').onclick = () => { setZoom(1); map.scrollTo(0, 0); };
    let mapWidth = 0;
    new ResizeObserver(([entry]) => {
        if (entry.contentRect.width === mapWidth) return;
        mapWidth = entry.contentRect.width;
        setZoom(zoom);
    }).observe(map);

    async function request(path, data) {
        const response = await fetch('/dat-ve/local/' + path, {
            method: data ? 'POST' : 'GET', credentials: 'same-origin', cache: 'no-store',
            headers: data ? { 'Content-Type': 'application/json', 'X-CSRF-TOKEN': csrf } : {},
            body: data ? JSON.stringify(data) : undefined,
            signal: AbortSignal.timeout(20000)
        });
        let body = null;
        try { body = await response.json(); } catch { /* Keep HTTP status if the dependency returned no envelope. */ }
        return { status: response.status, body, serverDate: response.headers.get('Date') };
    }

    function remaining() {
        if (!snapshot?.HoldId || !snapshot.ExpiresAtUtc) return 0;
        return Math.max(0, Date.parse(snapshot.ExpiresAtUtc) - (serverClockAt + performance.now() - localClockAt));
    }

    function changeSeat(seat) {
        if (busy || pending || !snapshot?.CanHold) return;
        const held = snapshot.Seats.filter(item => item.IsMine).map(item => item.SeatId);
        const desired = seat.IsMine ? held.filter(id => id !== seat.SeatId) : [...held, seat.SeatId];
        if (desired.length > snapshot.MaxTicketPerOrder) {
            byId('localSeatLimitText').textContent = 'Mỗi lượt được chọn tối đa ' + snapshot.MaxTicketPerOrder + ' ghế.';
            const dialog = byId('localSeatLimit');
            if (typeof dialog.showModal === 'function') dialog.showModal();
            else notify(byId('localSeatLimitText').textContent, true);
            return;
        }
        write('selection', { ScheduleId: scheduleId, SeatIds: desired, RequestId: crypto.randomUUID(), ExpectedRevision: snapshot.Revision });
    }

    function renderTiers() {
        const tiers = new Map();
        for (const seat of snapshot.Seats) {
            if (!tiers.has(seat.SeatType)) tiers.set(seat.SeatType, { color: seat.Color, prices: new Set() });
            tiers.get(seat.SeatType).prices.add(seat.Price);
        }
        const filter = byId('localSeatTiers');
        const key = JSON.stringify(Array.from(tiers, ([name, value]) => [name, value.color, Array.from(value.prices)]));
        if (filter.dataset.tiers === key) return;
        filter.dataset.tiers = key;
        filter.replaceChildren();
        for (const [name, tier] of tiers) {
            const label = element('label', '', 'checkout-tier');
            const input = document.createElement('input');
            input.type = 'checkbox';
            input.checked = filteredTiers.has(name);
            input.addEventListener('change', () => {
                if (input.checked) filteredTiers.add(name);
                else filteredTiers.delete(name);
                render();
            });
            const dot = element('i', '', 'checkout-dot');
            if (/^#[a-f\d]{6}$/i.test(tier.color)) dot.style.backgroundColor = tier.color;
            dot.setAttribute('aria-hidden', 'true');
            label.append(input, dot, element('span', name), element('strong', [...tier.prices].sort((a, b) => a - b).map(price => money.format(price)).join(' / ')));
            filter.append(label);
        }
    }

    function renderSeats() {
        const drawing = element('div', '', 'checkout-seat-drawing');
        const focused = document.activeElement?.dataset?.seatId;
        const scroll = {left: map.scrollLeft, top: map.scrollTop};
        const positioned = snapshot.Seats.length > 0 && snapshot.Seats.every(seat =>
            Number.isFinite(seat.X) && Number.isFinite(seat.Y) && seat.Width > 0 && seat.Height > 0);
        const labelSpace = 28;
        const sortedSeats = snapshot.Seats.slice().sort((a, b) => a.RowName.localeCompare(b.RowName, 'vi', {numeric: true}) || a.SeatNumber - b.SeatNumber);
        const floorStarts = new Map();
        for (const seat of sortedSeats) {
            const floor = /^T([1-9])-([A-Z])$/.exec(seat.RowName)?.[1];
            if (floor && Number.isFinite(seat.Y)) floorStarts.set(floor, Math.min(floorStarts.get(floor) ?? Infinity, seat.Y));
        }
        const floorSpace = positioned && floorStarts.size ? 38 : 4;
        let left = 0, top = 0;
        if (positioned) {
            left = Math.min(...snapshot.Seats.map(seat => seat.X));
            top = Math.min(...snapshot.Seats.map(seat => seat.Y));
            const right = Math.max(...snapshot.Seats.map(seat => seat.X + seat.Width));
            const bottom = Math.max(...snapshot.Seats.map(seat => seat.Y + seat.Height));
            drawing.classList.add('local-seat-canvas');
            drawing.style.width = (right - left + 2 * labelSpace) + 'px';
            drawing.style.height = (bottom - top + floorSpace + 4) + 'px';
        }
        const rows = new Map();
        const labeledFloors = new Set();
        for (const seat of sortedSeats) {
            if (!rows.has(seat.RowName)) {
                const tier = /^T([1-9])-([A-Z])$/.exec(seat.RowName);
                if (tier && !labeledFloors.has(tier[1])) {
                    const label = element('div', 'Tầng ' + tier[1], 'checkout-floor-heading');
                    if (positioned) label.style.top = (floorStarts.get(tier[1]) - top + floorSpace - 32) + 'px';
                    drawing.append(label);
                    labeledFloors.add(tier[1]);
                }
                const row = element('div', '', positioned ? 'checkout-positioned-row' : 'local-seat-row');
                if (positioned) row.style.top = (seat.Y - top + seat.Height / 2 + floorSpace) + 'px';
                for (const side of ['start', 'end']) {
                    const label = element('span', tier?.[2] || seat.RowName, 'checkout-row-label checkout-row-label--' + side);
                    label.setAttribute('aria-hidden', 'true');
                    row.append(label);
                }
                rows.set(seat.RowName, row);
                drawing.append(row);
            }
            const filtered = filteredTiers.size > 0 && !filteredTiers.has(seat.SeatType) && !seat.IsMine;
            const node = button('', 'checkout-seat', seat.IsMine, () => changeSeat(seat));
            node.append(element('span', seat.SeatName));
            node.dataset.seatId = seat.SeatId;
            node.dataset.filtered = String(filtered);
            node.dataset.seatStatus = seat.Status;
            node.setAttribute('aria-label', seat.SeatName + ', ' + seat.SeatType + ', ' + money.format(seat.Price) + ', ' +
                (seat.IsMine ? 'ghế của bạn' : seat.Status === 'AVAILABLE' ? 'còn trống' : 'không khả dụng'));
            node.title = seat.SeatName + ' · ' + seat.SeatType + ' · ' + money.format(seat.Price);
            if (/^#[a-f\d]{6}$/i.test(seat.Color)) node.style.setProperty('--seat-color', seat.Color);
            if (positioned) {
                node.style.left = (seat.X - left + labelSpace) + 'px';
                node.style.top = (seat.Y - top + floorSpace) + 'px';
                node.style.width = seat.Width + 'px';
                node.style.height = seat.Height + 'px';
            }
            node.disabled = busy || !!pending || !authenticated || !snapshot.CanHold || filtered || (seat.Status !== 'AVAILABLE' && !seat.IsMine);
            if (positioned) drawing.append(node);
            else rows.get(seat.RowName).lastElementChild.before(node);
        }
        map.replaceChildren(drawing);
        setZoom(zoom);
        map.scrollTo(scroll);
        if (focused) map.querySelector('[data-seat-id="' + Number(focused) + '"]')?.focus({preventScroll: true});
    }

    function render() {
        const blocked = busy || !!pending;
        const canContinue = !blocked && !readInFlight && snapshot?.CanHold && remaining() > 0 && Date.now() - lastReadAt <= 10000;
        if (voucherInput) {
            voucherInput.disabled = blocked || voucherBusy;
            voucherButton.disabled = blocked || voucherBusy || !snapshot?.HoldId || remaining() <= 0;
        }
        next.disabled = !canContinue;
        release.disabled = blocked || !snapshot?.HoldId || remaining() <= 0;
        retry.hidden = !pending || busy;
        choosePayment.disabled = !canContinue || voucherBusy;
        paymentBack.disabled = blocked;
        createOrder.disabled = true;
        byId('localHoldBack').disabled = blocked;
        returnToDates.disabled = blocked || step !== 2;
        updateDateArrows();
        continueToSeats.disabled = blocked || !scheduleId || calendarMonth(selectedDate) !== visibleMonth;
        root.querySelectorAll('.checkout-date, .checkout-time').forEach(control => { control.disabled = blocked || control.dataset.unavailable === 'true'; });
        if (!snapshot) return;
        if (voucherQuote && (voucherQuote.HoldId !== snapshot.HoldId || voucherQuote.Revision !== snapshot.Revision)) {
            voucherQuote = null;
            voucherMessage.textContent = 'Ghế đã thay đổi. Vui lòng kiểm tra lại ưu đãi.';
        }
        const mine = snapshot.Seats.filter(seat => seat.IsMine);
        byId('localHoldSummary').textContent = 'Ghế đã chọn (' + mine.length + ')';
        byId('localConfirmSummary').textContent = mine.map(seat => seat.SeatName).join(', ');
        byId('localSeatTotal').textContent = money.format(snapshot.TotalAmount);
        byId('localConfirmSubtotal').textContent = money.format(voucherQuote?.SubtotalAmount ?? snapshot.TotalAmount);
        byId('localConfirmDiscount').textContent = voucherQuote ? '−' + money.format(voucherQuote.DiscountAmount) : '';
        byId('localConfirmDiscountLabel').hidden = byId('localConfirmDiscount').hidden = !voucherQuote;
        const total = voucherQuote?.TotalAmount ?? snapshot.TotalAmount;
        byId('localOrderTotal').textContent = paymentTotal.textContent = money.format(total);
        if (step === 4) {
            paymentMessage.textContent = !vietQrEnabled ? 'Thanh toán VietQR chưa sẵn sàng. Vui lòng thử lại sau.'
                : total <= 0 ? 'VietQR yêu cầu số tiền lớn hơn 0 đ. Quay lại để kiểm tra mã giảm giá.' : '';
            createOrder.disabled = !vietQrEnabled || total <= 0 || !canContinue || voucherBusy;
        }
        if (step === 2) {
            const selected = byId('localSelectedSeats');
            const former = document.activeElement?.dataset?.removeSeat;
            selected.replaceChildren();
            for (const seat of mine) {
                const item = element('li', '', 'checkout-selected-seat');
                const remove = element('button', '×');
                remove.type = 'button';
                remove.dataset.removeSeat = seat.SeatId;
                remove.setAttribute('aria-label', 'Bỏ ghế ' + seat.SeatName);
                remove.disabled = blocked || !snapshot.CanHold;
                remove.onclick = () => changeSeat(seat);
                item.append(element('strong', seat.SeatName), element('span', seat.SeatType), element('span', money.format(seat.Price)), remove);
                selected.append(item);
            }
            if (!mine.length) selected.append(element('li', 'Vui lòng chọn ghế trên sơ đồ.'));
            if (former) selected.querySelector('[data-remove-seat="' + Number(former) + '"]')?.focus({preventScroll: true});
            renderTiers();
            renderSeats();
        }
    }

    function accept(data, serverDate) {
        if (data.PendingOrderId) {
            location.assign('/ve-cua-toi/local/' + encodeURIComponent(data.PendingOrderId));
            return;
        }
        snapshot = data;
        // A replay intentionally returns its stored snapshot. Its original
        // ServerUtc must not rewind the timer; HTTP Date belongs to this reply.
        const replyTime = Date.parse(serverDate || '');
        const projectedTime = serverClockAt ? serverClockAt + performance.now() - localClockAt : 0;
        serverClockAt = Math.max(replyTime || 0, Date.parse(data.ServerUtc) || 0, projectedTime) || Date.now();
        localClockAt = performance.now();
        lastReadAt = Date.now();
        render();
    }

    async function refresh(quiet = false) {
        if (step === 1 || !scheduleId || busy || readInFlight) return false;
        readInFlight = true;
        next.disabled = true;
        const sequence = ++readSequence;
        try {
            const result = await request('snapshot?ScheduleId=' + scheduleId);
            if (sequence !== readSequence || busy) return false;
            if (result.status !== 200 || !result.body?.Data) {
                lastReadAt = 0;
                render();
                if (result.status === 401) sessionLogin.hidden = false;
                if (!quiet || result.status === 401) notify(result.status === 401 ? 'Phiên đã hết hạn. Vui lòng đăng nhập lại.' : 'Chưa tải được trạng thái ghế. Vui lòng thử lại.', true);
                return false;
            }
            sessionLogin.hidden = true;
            accept(result.body.Data, result.serverDate);
            return true;
        } catch {
            lastReadAt = 0;
            render();
            if (!quiet) notify('Mất kết nối. Chưa thể xác nhận trạng thái ghế.', true);
            return false;
        } finally {
            readInFlight = false;
            render();
            if (sequence !== readSequence && !busy) queueMicrotask(() => refresh(true));
        }
    }

    async function write(operation, data) {
        if (busy) return;
        busy = true;
        ++readSequence;
        pending = { operation, data };
        render();
        notify(operation === 'orders' ? 'Đang tạo đơn…' : 'Đang cập nhật ghế…');
        try {
            const result = await request(operation, data);
            if (result.status === 200 && result.body?.Data) {
                pending = null;
                if (operation === 'orders') {
                    const orderId = encodeURIComponent(result.body.Data.OrderId);
                    location.assign('/ve-cua-toi/local/' + orderId);
                    return;
                }
                accept(result.body.Data, result.serverDate);
                notify(result.body.Data.HoldId ? 'Ghế đã được giữ.' : 'Đã bỏ giữ ghế.');
            } else if (result.status >= 500) {
                notify('Chưa xác định kết quả. Thử lại yêu cầu vừa gửi để kiểm tra, không chọn thêm ghế lúc này.', true);
            } else {
                pending = null;
                if (result.status === 401) sessionLogin.hidden = false;
                notify(result.status === 401 ? 'Phiên đã hết hạn. Vui lòng đăng nhập lại.' : result.status === 409 ? 'Ghế hoặc lượt chọn đã thay đổi. Đang tải trạng thái mới.' : 'Không giữ được tập ghế này. Vui lòng kiểm tra lại.', true);
            }
        } catch {
            notify('Mất kết nối khi gửi. Dùng “Thử lại yêu cầu vừa gửi” để nhận lại kết quả an toàn.', true);
        } finally {
            busy = false;
            render();
            if (!pending) await refresh(true);
        }
    }

    scheduleSelect.addEventListener('change', () => selectSchedule(Number(scheduleSelect.value)));
    release.addEventListener('click', () => {
        if (snapshot?.HoldId) write('release', { HoldId: snapshot.HoldId, RequestId: crypto.randomUUID(), ExpectedRevision: snapshot.Revision });
    });
    retry.addEventListener('click', () => {
        if (pending) write(pending.operation, pending.data);
    });
    next.addEventListener('click', async () => {
        if (pending || busy || !await refresh()) return;
        if (snapshot?.CanHold && remaining() > 0 && snapshot.Seats.some(seat => seat.IsMine)) {
            goToStep(3, true);
            render();
        } else notify('Lượt giữ đã hết hạn hoặc không còn hợp lệ. Vui lòng chọn lại ghế.', true);
    });
    byId('localHoldBack').addEventListener('click', () => { goToStep(2, true); render(); });

    function confirmedVoucherCode() {
        const code = voucherInput?.value.trim().toUpperCase() || '';
        if (code && (!voucherQuote || voucherQuote.VoucherCode !== code || voucherQuote.HoldId !== snapshot.HoldId || voucherQuote.Revision !== snapshot.Revision)) {
            goToStep(3, true);
            voucherMessage.textContent = 'Vui lòng kiểm tra lại mã ưu đãi cho các ghế đang giữ.';
            return null;
        }
        return code;
    }

    choosePayment.addEventListener('click', () => {
        if (step !== 3 || choosePayment.disabled || readInFlight || remaining() <= 0 || confirmedVoucherCode() === null) return;
        notify('');
        goToStep(4, true);
        render();
    });
    paymentBack.addEventListener('click', () => { goToStep(3, true); render(); });
    createOrder.addEventListener('click', () => {
        if (step !== 4 || createOrder.disabled || readInFlight || remaining() <= 0) return;
        const code = confirmedVoucherCode();
        if (code === null) return;
        if (!orderRequest || orderRequest.HoldId !== snapshot.HoldId || orderRequest.Revision !== snapshot.Revision || (orderRequest.VoucherCode || '') !== code)
            orderRequest = { HoldId: snapshot.HoldId, Revision: snapshot.Revision, RequestId: crypto.randomUUID(), VoucherCode: code || null };
        write('orders', orderRequest);
    });
    voucherInput?.addEventListener('input', () => { voucherQuote = null; orderRequest = null; voucherMessage.textContent = ''; delete voucherMessage.dataset.error; render(); });
    if (voucherButton) voucherButton.onclick = async () => {
        if (busy || pending || voucherBusy || !snapshot?.HoldId || remaining() <= 0) return;
        const quoteRequest = { HoldId: snapshot.HoldId, Revision: snapshot.Revision, VoucherCode: voucherInput.value.trim().toUpperCase() };
        if (!quoteRequest.VoucherCode) { voucherQuote = null; voucherMessage.textContent = ''; render(); return; }
        voucherBusy = true; voucherQuote = null; delete voucherMessage.dataset.error; voucherMessage.textContent = 'Đang kiểm tra ưu đãi…'; render();
        try {
            const result = await request('voucher-preview', quoteRequest);
            if (snapshot?.HoldId !== quoteRequest.HoldId || snapshot?.Revision !== quoteRequest.Revision) { voucherMessage.textContent = 'Ghế đã thay đổi. Vui lòng kiểm tra lại.'; return; }
            if (result.status === 200 && result.body?.Status && result.body.Data) { voucherQuote = result.body.Data; voucherInput.value = voucherQuote.VoucherCode; voucherMessage.textContent = 'Giảm dự kiến ' + money.format(voucherQuote.DiscountAmount) + '. Ưu đãi được kiểm tra lại khi tạo đơn.'; }
            else {
                voucherMessage.dataset.error = 'true';
                voucherMessage.textContent = result.body?.Description || 'Chưa áp dụng được mã ưu đãi.';
            }
        } catch { voucherMessage.dataset.error = 'true'; voucherMessage.textContent = 'Chưa kiểm tra được ưu đãi. Vui lòng thử lại.'; }
        finally { voucherBusy = false; render(); }
    };
    setInterval(() => {
        const seconds = Math.ceil(remaining() / 1000);
        timer.hidden = !snapshot?.HoldId;
        timer.dataset.expired = String(seconds <= 0);
        const timeLeft = seconds > 0 ? window.utils.formatCountdown(seconds) : 'Hết thời gian giữ';
        if (timer.textContent !== timeLeft) timer.textContent = timeLeft;
        next.disabled = busy || readInFlight || !!pending || !snapshot?.CanHold || seconds <= 0 || Date.now() - lastReadAt > 10000;
        if (step >= 3 && seconds <= 0 && !busy && !pending) {
            goToStep(2);
            notify('Đã hết thời gian giữ ghế. Vui lòng chọn lại ghế.', true);
            render();
        }
    }, 250);
    setInterval(() => refresh(true), 5000);
    document.addEventListener('visibilitychange', () => { if (!document.hidden) refresh(true); });
    window.addEventListener('online', () => refresh());

    async function start() {
        const showId = Number(root.dataset.showId);
        if (showId <= 0) {
            dateSection.hidden = true;
            byId('localBookingEmpty').hidden = false;
            return;
        }
        try {
            const response = await fetch('/dat-ve/local/schedules?showId=' + showId, {credentials: 'same-origin', cache: 'no-store', signal: AbortSignal.timeout(10000)});
            const body = await response.json();
            if (!response.ok || body.ResponseCode <= 0 || !Array.isArray(body.Data)) throw new Error();
            schedules = body.Data.map(item => ({...item, start: vietTime(item.StartTime)}))
                .filter(item => Number.isFinite(item.start.getTime())).sort((a, b) => a.start - b.start)
                .map(item => ({...item, day: dayFormat.format(item.start)}));
            for (const item of schedules) {
                if (!schedulesByDate.has(item.day)) schedulesByDate.set(item.day, []);
                schedulesByDate.get(item.day).push(item);
            }
            scheduleSelect.replaceChildren(new Option('Chọn suất diễn', ''));
            for (const item of schedules) scheduleSelect.append(new Option(formatEventTime(item.start), item.ScheduleId));
            const requested = currentSchedule();
            const preferred = requested?.Status === 'OPEN_SALE' ? requested : null;
            scheduleId = preferred?.ScheduleId ?? 0;
            if (!schedules.length) {
                selectDate(today);
                notify('Chưa có suất diễn phù hợp.');
            } else {
                const firstOpen = schedules.find(item => item.Status === 'OPEN_SALE');
                selectDate(requested?.day || firstOpen?.day || schedules[0].day);
                if (preferred && Number(root.dataset.step) >= 2) {
                    goToStep(2);
                    const fresh = await refresh();
                    if (Number(root.dataset.step) >= 3 && fresh && snapshot?.CanHold && remaining() > 0 && snapshot.Seats.some(seat => seat.IsMine)) {
                        goToStep(3);
                        render();
                    }
                }
            }
        } catch {
            notify('Chưa tải được lịch diễn. Vui lòng tải lại trang.', true);
        }
        if (authenticated && window.signalR) {
            hub = new signalR.HubConnectionBuilder().withUrl('/local-seat-hub').withAutomaticReconnect().build();
            hub.on('SeatsChanged', () => refresh(true));
            hub.onreconnected(() => refresh(true));
            try { await hub.start(); } catch { /* DB polling remains active without realtime. */ }
        }
    }
    start();
})();
