document.querySelectorAll('.news-design__tabs').forEach((tabs) => {
    const cards = Array.from(document.querySelectorAll('.news-design__grid--all [data-news-category]'));
    tabs.querySelectorAll('[data-news-filter]').forEach((button) => {
        button.addEventListener('click', () => {
            const filter = button.dataset.newsFilter;
            tabs.querySelectorAll('[data-news-filter]').forEach((tab) => {
                const active = tab === button;
                tab.classList.toggle('is-active', active);
                tab.setAttribute('aria-pressed', String(active));
            });
            cards.forEach((card) => {
                card.hidden = filter !== 'all' && card.dataset.newsCategory !== filter;
            });
        });
    });
});
