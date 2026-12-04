document.addEventListener('DOMContentLoaded', () => {
    const form = document.getElementById('show-filter-form');
    if (!form) {
        return;
    }
    const filters = [...document.querySelectorAll('.show-filter')];
    let dateRangePicker = null;

    function closeFilters(except) {
        for (const filter of filters) {
            if (filter === except) {
                continue;
            }
            filter.classList.remove('is-open');
            filter.querySelector('.show-filter__trigger').setAttribute('aria-expanded', 'false');
            const menu = filter.querySelector('.show-filter__options');
            if (menu) {
                menu.hidden = true;
            } else if (dateRangePicker) {
                dateRangePicker.hide();
            }
        }
    }

    document.querySelectorAll('[data-show-select]').forEach((filter) => {
        const select = filter.querySelector('select');
        const trigger = filter.querySelector('.show-filter__trigger');
        const menu = filter.querySelector('.show-filter__options');
        const value = filter.querySelector('.show-filter__value');
        let options = [];
        const renderOptions = () => {
            menu.replaceChildren();
            options = [...select.options].map((option, index) => {
                const button = document.createElement('button');
                button.type = 'button';
                button.className = 'show-filter__option';
                button.id = menu.id + '-' + index;
                button.setAttribute('role', 'option');
                button.setAttribute('aria-selected', String(option.selected));
                button.tabIndex = -1;
                button.textContent = option.text;
                button.addEventListener('click', () => {
                    select.selectedIndex = index;
                    select.dispatchEvent(new Event('change', { bubbles: true }));
                    closeFilters();
                    trigger.focus();
                });
                menu.append(button);
                return button;
            });
            value.textContent = select.selectedOptions[0].text;
        };

        renderOptions();
        select.addEventListener('show-filter:refresh', renderOptions);
        select.hidden = true;
        trigger.hidden = false;

        select.addEventListener('change', () => {
            value.textContent = select.selectedOptions[0].text;
            options.forEach((option, index) => {
                option.setAttribute('aria-selected', String(index === select.selectedIndex));
            });
        });

        trigger.addEventListener('click', () => {
            const opening = menu.hidden;
            closeFilters();
            if (opening) {
                menu.hidden = false;
                filter.classList.add('is-open');
                trigger.setAttribute('aria-expanded', 'true');
                options[select.selectedIndex].focus();
            }
        });

        trigger.addEventListener('keydown', (event) => {
            if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) {
                return;
            }
            event.preventDefault();
            closeFilters(filter);
            menu.hidden = false;
            filter.classList.add('is-open');
            trigger.setAttribute('aria-expanded', 'true');
            const index = event.key === 'Home' ? 0 : event.key === 'End' ? options.length - 1 : select.selectedIndex;
            options[index].focus();
        });

        menu.addEventListener('keydown', (event) => {
            if (!['ArrowDown', 'ArrowUp', 'Home', 'End'].includes(event.key)) {
                return;
            }
            event.preventDefault();
            const current = options.indexOf(document.activeElement);
            const index = event.key === 'Home' ? 0 : event.key === 'End' ? options.length - 1
                : (current + (event.key === 'ArrowDown' ? 1 : -1) + options.length) % options.length;
            options[index].focus();
        });
    });

    const citySelect = form.querySelector('select[name="city"]');
    const venueSelect = form.querySelector('select[name="venue"]');
    if (citySelect && venueSelect && form.dataset.venueUrl) {
        citySelect.addEventListener('change', async () => {
            const provinceId = citySelect.value;
            try {
                const response = await fetch(form.dataset.venueUrl, {
                    method: 'POST',
                    credentials: 'same-origin',
                    headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
                    body: JSON.stringify({ ProvinceId: provinceId ? Number(provinceId) : null })
                });
                if (!response.ok) {
                    return;
                }
                const result = await response.json();
                if (citySelect.value !== provinceId) {
                    return;
                }
                if (!result || !result.Status || !Array.isArray(result.Data)) {
                    return;
                }
                venueSelect.options.length = 1;
                result.Data.forEach((venue) => {
                    if (venue.VenueID <= 0) {
                        return;
                    }
                    if (!venue.VenueName) {
                        return;
                    }
                    venueSelect.add(new Option(venue.VenueName, venue.VenueID));
                });
                venueSelect.selectedIndex = 0;
                venueSelect.dispatchEvent(new Event('show-filter:refresh'));
            } catch (error) {
                console.error(error);
            }
        });
    }

    const dateTrigger = document.getElementById('show-date-trigger');
    if (dateTrigger && window.jQuery?.fn.daterangepicker && window.moment) {
        const dateFilter = dateTrigger.closest('.show-filter');
        const dateValue = document.getElementById('show-date-value');
        const startTime = document.getElementById('show-start-time');
        const endTime = document.getElementById('show-end-time');
        const initialStart = moment(startTime.value, 'YYYY-MM-DD', true);
        const initialEnd = moment(endTime.value, 'YYYY-MM-DD', true);
        const startDate = initialStart.isValid() ? initialStart : moment().startOf('day');
        const endDate = initialEnd.isValid() && !initialEnd.isBefore(startDate, 'day') ? initialEnd : startDate.clone();
        const dateRange = $(dateTrigger).daterangepicker({
            linkedCalendars: false,
            autoApply: true,
            autoUpdateInput: false,
            parentEl: '.show-filter--date',
            opens: 'left',
            drops: 'down',
            startDate: startDate,
            endDate: endDate,
            locale: {
                format: 'DD/MM/YYYY',
                separator: ' - ',
                firstDay: 0,
                daysOfWeek: ['CN', 'T2', 'T3', 'T4', 'T5', 'T6', 'T7'],
                monthNames: Array.from({ length: 12 }, (_, index) => 'Tháng ' + (index + 1) + ' -'),
                applyLabel: 'Chọn',
                cancelLabel: 'Đóng',
                fromLabel: 'Từ ngày',
                toLabel: 'Đến ngày',
                customRangeLabel: 'Chọn khoảng ngày'
            }
        });
        dateRangePicker = dateRange.data('daterangepicker');
        dateRangePicker.container.addClass('show-filter__date-panel').attr({
            id: 'show-date-panel',
            role: 'dialog',
            'aria-labelledby': 'show-date-label'
        });
        dateRange.off('focus.daterangepicker click.daterangepicker');
        dateTrigger.addEventListener('click', () => {
            dateRangePicker.toggle();
        });
        dateRange.on('show.daterangepicker', () => {
            closeFilters(dateFilter);
            dateFilter.classList.add('is-open');
            dateTrigger.setAttribute('aria-expanded', 'true');
        });
        dateRange.on('hide.daterangepicker', () => {
            dateFilter.classList.remove('is-open');
            dateTrigger.setAttribute('aria-expanded', 'false');
        });
        dateRange.on('apply.daterangepicker', (event, picker) => {
            startTime.value = picker.startDate.format('YYYY-MM-DD');
            endTime.value = picker.endDate.format('YYYY-MM-DD');
            dateValue.textContent = picker.startDate.format('DD/MM/YYYY') + ' - ' + picker.endDate.format('DD/MM/YYYY');
        });
    }

    document.addEventListener('click', (event) => {
        if (!event.composedPath().some((element) => filters.includes(element))) {
            closeFilters();
        }
    });
    document.addEventListener('focusin', (event) => {
        if (event.target !== document.body && !event.target.closest('.show-filter')) {
            closeFilters();
        }
    });
    document.addEventListener('keydown', (event) => {
        if (event.key === 'Escape') {
            const filter = event.target.closest('.show-filter.is-open');
            if (filter) {
                event.preventDefault();
                closeFilters();
                filter.querySelector('.show-filter__trigger').focus();
            }
        }
    });

    let loadId = 0;
    let currentSearch = window.location.search;
    form.addEventListener('submit', async (event) => {
        closeFilters();
        event.preventDefault();
        const url = form.action + '?' + new URLSearchParams(new FormData(form)).toString();
        const list = document.querySelector('.show-list');
        const current = ++loadId;
        list.setAttribute('aria-busy', 'true');
        try {
            const response = await fetch(url, { credentials: 'same-origin', headers: { Accept: 'text/html' } });
            if (!response.ok) {
                throw new Error('Không tải được danh sách chương trình.');
            }
            const nextList = new DOMParser().parseFromString(await response.text(), 'text/html').querySelector('.show-list');
            if (!nextList) {
                throw new Error('Không tải được danh sách chương trình.');
            }
            if (current !== loadId) {
                return;
            }
            list.replaceWith(nextList);
            window.history.pushState(null, '', url);
            currentSearch = window.location.search;
        } catch (error) {
            console.error(error);
            if (current === loadId) {
                window.location.href = url;
            }
        } finally {
            list.removeAttribute('aria-busy');
        }
    });

    window.addEventListener('popstate', () => {
        if (window.location.search !== currentSearch) {
            window.location.reload();
        }
    });
});
