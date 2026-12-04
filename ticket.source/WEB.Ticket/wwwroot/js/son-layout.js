(() => {
    'use strict';
    const menu = document.querySelector('.son-navigation');
    const menuToggle = document.querySelector('.son-menu-toggle');
    const search = document.querySelector('.son-search');
    const searchToggle = document.querySelector('.son-search-toggle');
    const searchClose = document.querySelector('.son-search__close');
    const searchInput = document.querySelector('#son-search-input');
    const searchForm = search?.querySelector('.son-search__form');
    const suggestions = search?.querySelector('.son-search__suggestions');
    const searchResults = search?.querySelector('[data-search-results]');
    const searchStatus = search?.querySelector('[data-search-status]');
    const searchScrollbar = search?.querySelector('.son-search__scrollbar');
    const header = search?.closest('.son-header');
    const account = document.querySelector('.son-account');
    const accountToggle = account?.querySelector('summary');
    const navigationLinks = [...(menu?.querySelectorAll('a') ?? [])];
    let searchRequest;
    let searchTimer;

    const setMenuOpen = open => {
        if (open) account?.removeAttribute('open');
        menu?.classList.toggle('is-open', open);
        menuToggle?.setAttribute('aria-expanded', String(open));
        menuToggle?.setAttribute('aria-label', open ? 'Đóng menu' : 'Mở menu');
        document.querySelectorAll('.banner--home .banner__content, .banner--home .banner__pagination').forEach(element => {
            element.inert = (open || !!account?.open) && window.matchMedia('(max-width: 800px)').matches;
        });
    };

    const normalizeSearch = value => value.toLocaleLowerCase('vi').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/đ/g, 'd');
    account?.addEventListener('toggle', () => {
        accountToggle?.setAttribute('aria-expanded', String(account.open));
        if (account.open && window.matchMedia('(max-width: 800px)').matches) {
            setMenuOpen(false);
            if (search?.classList.contains('is-open')) setSearchOpen(false);
        } else {
            setMenuOpen(menu?.classList.contains('is-open') || false);
        }
    });
    const highlightTitle = (element, keyword) => {
        const title = element.dataset.title ?? element.textContent;
        element.dataset.title = title;
        const index = normalizeSearch(title).indexOf(normalizeSearch(keyword));
        if (index < 0) { element.textContent = title; return; }
        const match = document.createElement('mark');
        match.textContent = title.slice(index, index + keyword.length);
        element.replaceChildren(title.slice(0, index), match, title.slice(index + keyword.length));
    };
    const showSearchStatus = message => {
        searchStatus.textContent = message;
        searchStatus.hidden = !message;
    };
    const updateSearchScrollbar = () => {
        if (suggestions.hidden) { searchScrollbar.hidden = true; return; }
        const maxScroll = searchResults.scrollHeight - searchResults.clientHeight;
        searchScrollbar.hidden = maxScroll <= 0;
        if (maxScroll > 0) {
            const travel = Math.max(0, searchScrollbar.clientHeight - searchScrollbar.firstElementChild.clientHeight);
            searchScrollbar.style.setProperty('--son-search-scroll', `${Math.round(searchResults.scrollTop / maxScroll * travel)}px`);
        }
    };
    const updateObscuredLinks = open => {
        const left = searchForm.getBoundingClientRect().right - Math.min(420, window.innerWidth - 32);
        navigationLinks.forEach(link => {
            const obscured = open && link.getBoundingClientRect().right > left - 8;
            link.classList.toggle('is-search-obscured', obscured);
            link.toggleAttribute('inert', obscured);
        });
    };
    const updateSuggestions = () => {
        suggestions.hidden = false;
        searchInput.setAttribute('aria-expanded', 'true');
        updateSearchScrollbar();
    };
    const resetSearch = () => {
        suggestions.hidden = true;
        clearTimeout(searchTimer);
        searchRequest?.abort();
        searchRequest = undefined;
        searchInput.value = '';
        searchResults.replaceChildren();
        showSearchStatus('');
        suggestions.setAttribute('aria-busy', 'false');
        searchResults.scrollTop = 0;
        searchScrollbar.hidden = true;
        searchInput.setAttribute('aria-expanded', 'false');
    };
    const setSearchOpen = open => {
        if (!search) return;
        search.classList.toggle('is-open', open);
        header?.classList.toggle('is-search-open', open);
        searchToggle.setAttribute('aria-expanded', String(open));
        searchToggle.setAttribute('aria-label', open ? 'Tìm kiếm' : 'Mở tìm kiếm');
        searchClose.tabIndex = open ? 0 : -1;
        searchClose.setAttribute('aria-hidden', String(!open));
        searchInput.tabIndex = open ? 0 : -1;
        searchInput.setAttribute('aria-hidden', String(!open));
        updateObscuredLinks(open);
        if (open) {
            account?.removeAttribute('open');
            setMenuOpen(false);
            requestAnimationFrame(() => searchInput.focus());
        } else resetSearch();
    };
    const addSearchItem = (result, seen) => {
        if (!result || !Number.isSafeInteger(result.EntityId) || result.EntityId <= 0
            || !['SHOW', 'VIDEO', 'NEWS', 'SERVICE'].includes(result.EntityType)
            || typeof result.Title !== 'string' || !result.Title.trim()
            || typeof result.DetailUrl !== 'string' || !result.DetailUrl.trim()) return;
        const key = `${result.EntityType}:${result.EntityId}`;
        if (seen.has(key)) return;
        let detailUrl;
        try { detailUrl = new URL(result.DetailUrl, window.location.origin); }
        catch { return; }
        if (!['http:', 'https:'].includes(detailUrl.protocol) || detailUrl.username || detailUrl.password) return;
        seen.add(key);
        const item = document.createElement('li');
        const link = document.createElement('a');
        link.href = detailUrl.href;
        if (result.OpensNewTab) {
            link.target = '_blank';
            link.rel = 'noopener noreferrer';
        }
        const image = document.createElement('img');
        image.src = result.ImageUrl || search.dataset.fallbackImage;
        image.alt = '';
        image.width = 76;
        image.height = 44;
        image.addEventListener('error', () => { image.src = search.dataset.fallbackImage; }, { once: true });
        link.append(image);
        const details = document.createElement('span');
        const title = document.createElement('strong');
        title.className = 'son-search__title';
        title.textContent = result.Title.trim();
        highlightTitle(title, searchInput.value.trim());
        const type = document.createElement('small');
        type.textContent = result.EntityTypeName;
        details.append(title, type);
        const excerpt = result.HighlightText || result.SubTitle;
        if (typeof excerpt === 'string' && excerpt.trim()) {
            const description = document.createElement('small');
            description.className = 'son-search__description';
            description.textContent = excerpt;
            details.append(description);
        }
        link.append(details);
        item.append(link);
        searchResults.append(item);
    };
    const fetchSearch = async keyword => {
        searchRequest?.abort();
        const request = new AbortController();
        searchRequest = request;
        try {
            const url = new URL(search.dataset.searchEndpoint, window.location.origin);
            url.searchParams.set('keyword', keyword);
            const response = await fetch(url, { signal: request.signal, headers: { Accept: 'application/json' } });
            if (!response.ok) throw new Error('Search failed');
            const payload = await response.json();
            if (request !== searchRequest || !search.classList.contains('is-open')) return;
            if (payload.Status !== true || payload.ResponseCode !== Number(search.dataset.successCode)
                || !Array.isArray(payload.Data?.Items) || !Number.isSafeInteger(payload.Data.TotalMatches)
                || payload.Data.TotalMatches < payload.Data.Items.length) throw new Error('Unexpected search response');
            const seen = new Set();
            payload.Data.Items.forEach(result => addSearchItem(result, seen));
            const count = searchResults.children.length;
            const partial = payload.Data.IsPartial || count < payload.Data.Items.length;
            if (partial) showSearchStatus('Một số kết quả chưa thể hiển thị. Vui lòng thử lại.');
            else if (!count) showSearchStatus('Không tìm thấy kết quả phù hợp.');
            else showSearchStatus(payload.Data.TotalMatches > count ? `Hiển thị ${count} trên ${payload.Data.TotalMatches} kết quả.` : '');
            updateSuggestions();
        } catch (error) {
            if (error.name !== 'AbortError' && request === searchRequest) {
                searchResults.replaceChildren();
                showSearchStatus('Chưa thể tìm kiếm. Vui lòng thử lại.');
                updateSuggestions();
            }
        } finally {
            if (request === searchRequest) suggestions.setAttribute('aria-busy', 'false');
        }
    };
    const searchAsYouType = immediate => {
        clearTimeout(searchTimer);
        searchRequest?.abort();
        searchRequest = undefined;
        searchResults.replaceChildren();
        searchResults.scrollTop = 0;
        const keyword = searchInput.value.trim();
        if (!keyword) {
            showSearchStatus('');
            suggestions.setAttribute('aria-busy', 'false');
            suggestions.hidden = true;
            searchScrollbar.hidden = true;
            searchInput.setAttribute('aria-expanded', 'false');
            return;
        }
        showSearchStatus('Đang tìm kiếm...');
        suggestions.setAttribute('aria-busy', 'true');
        updateSuggestions();
        searchTimer = setTimeout(() => fetchSearch(keyword), immediate ? 0 : 220);
    };

    menuToggle?.addEventListener('click', () => {
        const open = menuToggle.getAttribute('aria-expanded') !== 'true';
        setMenuOpen(open);
        setSearchOpen(false);
        account?.removeAttribute('open');
    });
    navigationLinks.forEach(link => {
        link.addEventListener('click', () => { setMenuOpen(false); });
    });
    searchForm?.addEventListener('submit', event => {
        event.preventDefault();
        if (!search.classList.contains('is-open')) setSearchOpen(true);
        else if (searchInput.value.trim()) searchAsYouType(true);
        else searchInput.focus();
    });
    searchClose?.addEventListener('click', () => { setSearchOpen(false); searchToggle.focus(); });
    searchInput?.addEventListener('input', () => searchAsYouType(false));
    search?.addEventListener('keydown', event => {
        if (suggestions.hidden || !['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) return;
        if (event.target === searchInput && ['Home', 'End'].includes(event.key)) return;
        const links = [...searchResults.querySelectorAll('a[href]')];
        if (!links.length) return;
        const index = links.indexOf(document.activeElement);
        let next;
        if (event.key === 'Home') next = 0;
        else if (event.key === 'End') next = links.length - 1;
        else if (event.key === 'ArrowDown') next = (index + 1) % links.length;
        else next = index <= 0 ? links.length - 1 : index - 1;
        event.preventDefault(); links[next].focus();
    });
    searchResults?.addEventListener('scroll', updateSearchScrollbar);
    window.addEventListener('resize', () => {
        if (search?.classList.contains('is-open')) {
            updateObscuredLinks(true);
            updateSearchScrollbar();
        }
        setMenuOpen(menu?.classList.contains('is-open') || false);
    });
    document.addEventListener('keydown', event => {
        if (event.key !== 'Escape') return;
        if (search?.classList.contains('is-open')) { setSearchOpen(false); searchToggle.focus(); }
        if (menu?.classList.contains('is-open')) { setMenuOpen(false); menuToggle.focus(); }
        if (account?.open) {
            account.removeAttribute('open');
            accountToggle?.focus();
        }
    });
    document.addEventListener('click', event => {
        if (!event.target.closest('.son-account')) account?.removeAttribute('open');
        if (search?.classList.contains('is-open') && !search.contains(event.target)) setSearchOpen(false);
        if (!event.target.closest('.son-header')) {
            setMenuOpen(false);
            account?.removeAttribute('open');
        }
    });
    window.matchMedia('(min-width: 1251px)').addEventListener('change', event => {
        if (event.matches) { setMenuOpen(false); }
    });
    const consultationForms = document.querySelectorAll('[data-consultation]');
    const consultationSuccess = document.querySelector('[data-consultation-success]');
    const consultationClose = consultationSuccess?.querySelector('[data-consultation-close]');
    let consultationPreviousFocus;
    let consultationPreviousOverflow;

    const closeConsultationSuccess = () => {
        consultationSuccess.classList.remove('is-active');
        consultationSuccess.setAttribute('aria-hidden', 'true');
        document.body.style.overflow = consultationPreviousOverflow;
        consultationPreviousFocus?.focus({ preventScroll: true });
    };
    consultationClose?.addEventListener('click', closeConsultationSuccess);
    consultationSuccess?.addEventListener('click', event => {
        if (event.target === consultationSuccess) {
            closeConsultationSuccess();
        }
    });
    document.addEventListener('keydown', event => {
        if (!consultationSuccess?.classList.contains('is-active')) {
            return;
        }
        if (event.key === 'Escape') {
            event.preventDefault();
            closeConsultationSuccess();
        }
        if (event.key === 'Tab') {
            event.preventDefault();
            consultationClose.focus();
        }
    });
    consultationForms.forEach(consultationForm => {
        consultationForm.addEventListener('submit', async event => {
            event.preventDefault();
            const form = event.currentTarget;
            const button = form.querySelector('[type="submit"]');
            if (button.disabled) {
                return;
            }
            form.querySelectorAll('input:not([type="hidden"])').forEach(input => { input.value = input.value.trim(); });
            if (!form.reportValidity()) {
                return;
            }
            const hint = form.querySelector('[role="status"]');
            hint.textContent = '';
            hint.hidden = true;
            const buttonContent = button.innerHTML;
            button.disabled = true;
            button.textContent = 'Đang gửi...';
            form.setAttribute('aria-busy', 'true');
            try {
                const response = await fetch(form.action, {
                    method: 'POST',
                    headers: { Accept: 'application/json' },
                    body: new FormData(form)
                });
                if (!response.ok) {
                    hint.textContent = response.status === 400
                        ? 'Phiên gửi thông tin đã hết hạn. Vui lòng tải lại trang và thử lại.'
                        : 'Chưa thể xác nhận đăng ký. Vui lòng gọi hotline để được hỗ trợ.';
                    hint.hidden = false;
                    return;
                }
                const result = await response.json();
                if (result?.Status !== true || result.ResponseCode !== Number(form.dataset.successCode)
                    || !(result.Data?.SubmissionId > 0)) {
                    hint.textContent = result?.Description || 'Chưa thể gửi đăng ký. Vui lòng thử lại sau.';
                    hint.hidden = false;
                    return;
                }
                form.reset();
                if (!consultationSuccess.classList.contains('is-active')) {
                    consultationPreviousFocus = button;
                    consultationPreviousOverflow = document.body.style.overflow;
                }
                document.body.style.overflow = 'hidden';
                consultationSuccess.classList.add('is-active');
                consultationSuccess.setAttribute('aria-hidden', 'false');
                requestAnimationFrame(() => {
                    if (consultationSuccess.classList.contains('is-active')) {
                        consultationClose.focus({ preventScroll: true });
                    }
                });
            } catch {
                hint.textContent = 'Chưa thể xác nhận đăng ký do lỗi kết nối. Vui lòng gọi hotline để được hỗ trợ.';
                hint.hidden = false;
            } finally {
                button.disabled = false;
                button.innerHTML = buttonContent;
                form.removeAttribute('aria-busy');
            }
        });
    });
    if (typeof utils !== 'undefined') {
        document.cookie = `deviceDetail=${encodeURIComponent(utils.deviceDetail())};path=/;SameSite=Lax${location.protocol === 'https:' ? ';Secure' : ''}`;
    }
})();
