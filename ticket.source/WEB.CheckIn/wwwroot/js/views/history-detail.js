(() => {
    const search = document.getElementById('txtSearch');
    const clear = document.getElementById('clearSearch');
    const items = [...document.querySelectorAll('#historyList .history-item')];
    const empty = document.getElementById('historySearchEmpty');
    if (!search || !clear || !empty) return;

    function normalize(value) {
        return value.toLocaleLowerCase('vi').normalize('NFD')
            .replace(/\p{Diacritic}/gu, '').replace(/đ/g, 'd');
    }

    function filterHistory() {
        const query = normalize(search.value.trim());
        let visibleCount = 0;
        for (const item of items) {
            item.hidden = !normalize(item.textContent).includes(query);
            if (!item.hidden) visibleCount++;
        }
        empty.hidden = !query || visibleCount > 0 || items.length === 0;
    }

    search.addEventListener('input', filterHistory);
    clear.addEventListener('click', () => {
        search.value = '';
        filterHistory();
        search.focus();
    });
})();
