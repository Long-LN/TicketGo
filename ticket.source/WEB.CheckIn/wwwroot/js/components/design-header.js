(() => {
    'use strict';

    const search = document.querySelector('.home-search');
    if (!search) return;

    const header = search.closest('.home-header');
    const greeting = header?.querySelector('.home-greeting');
    const form = search.querySelector('.home-search-form');
    const toggle = search.querySelector('.home-search-toggle');
    const input = search.querySelector('#home-keyword');
    const close = search.querySelector('.home-search-close');
    const suggestions = search.querySelector('.home-search-suggestions');
    const results = search.querySelector('[data-search-results]');
    const status = search.querySelector('[data-search-status]');
    let timer;
    let request;

    const showStatus = message => {
        status.textContent = message;
        status.hidden = !message;
    };

    const hideSuggestions = () => {
        suggestions.hidden = true;
        input.setAttribute('aria-expanded', 'false');
        results.replaceChildren();
        showStatus('');
    };

    const cancelSearch = () => {
        clearTimeout(timer);
        request?.abort();
        request = undefined;
    };

    const setOpen = (open, focusInput = false) => {
        search.classList.toggle('is-open', open);
        header?.classList.toggle('is-search-open', open);
        greeting?.toggleAttribute('inert', open);
        toggle.setAttribute('aria-expanded', String(open));
        toggle.setAttribute('aria-label', open ? 'Tìm kiếm' : 'Mở tìm kiếm');
        input.tabIndex = open ? 0 : -1;
        input.setAttribute('aria-hidden', String(!open));
        close.tabIndex = open ? 0 : -1;
        close.setAttribute('aria-hidden', String(!open));

        if (!open) {
            cancelSearch();
            hideSuggestions();
            input.value = '';
        } else if (focusInput) {
            requestAnimationFrame(() => input.focus());
        }
    };

    const addSuggestion = show => {
        const name = show.ShowName ?? show.showName;
        const url = show.Url ?? show.url;
        if (typeof name !== 'string' || !name.trim() || typeof url !== 'string' || !url.startsWith('/') || url.startsWith('//')) return;

        const item = document.createElement('li');
        const link = document.createElement('a');
        link.href = url;

        const posterUrl = show.PosterUrl ?? show.posterUrl;
        if (posterUrl) {
            const image = document.createElement('img');
            image.src = posterUrl;
            image.alt = '';
            image.width = 76;
            image.height = 44;
            link.append(image);
        } else {
            const placeholder = document.createElement('span');
            placeholder.className = 'home-search-placeholder';
            link.append(placeholder);
        }

        const details = document.createElement('span');
        const title = document.createElement('strong');
        title.className = 'home-search-title';
        title.textContent = name.trim();
        details.append(title);

        const hall = show.HallName ?? show.hallName;
        if (typeof hall === 'string' && hall.trim()) {
            const subtitle = document.createElement('small');
            subtitle.textContent = hall.trim();
            details.append(subtitle);
        }

        link.append(details);
        item.append(link);
        results.append(item);
    };

    const fetchSuggestions = async keyword => {
        const currentRequest = new AbortController();
        request = currentRequest;

        try {
            const url = new URL(search.dataset.suggestionsUrl, window.location.origin);
            url.searchParams.set('keyword', keyword);
            if (search.dataset.historyOnly === 'true') url.searchParams.set('historyOnly', 'true');

            const response = await fetch(url, {
                signal: currentRequest.signal,
                headers: { Accept: 'application/json' },
            });
            if (!response.ok) throw new Error('Search failed');

            const payload = await response.json();
            if (request !== currentRequest || !search.classList.contains('is-open') || input.value.trim() !== keyword) return;

            const shows = payload.Data ?? payload.data;
            if (!Array.isArray(shows)) throw new Error('Invalid search response');

            results.replaceChildren();
            shows.slice(0, 8).forEach(addSuggestion);
            showStatus(results.childElementCount ? '' : 'Không tìm thấy suất diễn phù hợp.');
        } catch (error) {
            if (error.name !== 'AbortError' && request === currentRequest) {
                showStatus('Chưa thể tìm kiếm. Vui lòng thử lại.');
            }
        }
    };

    const searchAsYouType = immediate => {
        cancelSearch();
        results.replaceChildren();
        const keyword = input.value.trim();
        if (!keyword) {
            hideSuggestions();
            return;
        }

        suggestions.hidden = false;
        input.setAttribute('aria-expanded', 'true');
        if (keyword.length < 2) {
            showStatus('Nhập ít nhất 2 ký tự để tìm suất diễn.');
            return;
        }

        showStatus('Đang tìm suất diễn...');
        timer = setTimeout(() => fetchSuggestions(keyword), immediate ? 0 : 220);
    };

    form.addEventListener('submit', event => {
        if (!search.classList.contains('is-open')) {
            event.preventDefault();
            setOpen(true, true);
        } else if (!input.value.trim()) {
            event.preventDefault();
            input.focus();
        }
    });

    close.addEventListener('click', () => {
        setOpen(false);
        toggle.focus();
    });

    input.addEventListener('input', () => searchAsYouType(false));

    document.addEventListener('keydown', event => {
        if (event.key === 'Escape' && search.classList.contains('is-open')) {
            setOpen(false);
            toggle.focus();
        }
    });

    document.addEventListener('click', event => {
        if (search.classList.contains('is-open') && !search.contains(event.target)) setOpen(false);
    });

    if (search.classList.contains('is-open')) {
        setOpen(true);
        if (input.value.trim()) searchAsYouType(true);
    }
})();
