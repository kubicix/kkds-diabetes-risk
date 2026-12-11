// Sidebar toggle + mobil drawer — saf JS, Blazor state'inden bağımsız.
(function () {
    'use strict';

    const STORAGE_KEY = 'kkds.sidebar.collapsed';
    const MOBILE_BREAK = 960;

    function isMobile() {
        return window.matchMedia('(max-width: ' + MOBILE_BREAK + 'px)').matches;
    }

    function applyStoredState() {
        const page = document.getElementById('appPage');
        if (!page) return;
        if (isMobile()) {
            // mobilde collapse rail kullanılmaz; drawer her zaman kapalı başlar
            page.classList.remove('is-collapsed');
            page.classList.remove('is-drawer-open');
            return;
        }
        try {
            if (localStorage.getItem(STORAGE_KEY) === '1') {
                page.classList.add('is-collapsed');
            } else {
                page.classList.remove('is-collapsed');
            }
        } catch { /* localStorage erişilemez olabilir */ }
    }

    function toggleCollapse() {
        const page = document.getElementById('appPage');
        if (!page) return;
        if (isMobile()) {
            // mobilde collapse butonu burger gibi davransın
            page.classList.toggle('is-drawer-open');
            return;
        }
        page.classList.toggle('is-collapsed');
        try {
            localStorage.setItem(STORAGE_KEY, page.classList.contains('is-collapsed') ? '1' : '0');
        } catch { }
    }

    function openDrawer() {
        const page = document.getElementById('appPage');
        if (!page) return;
        page.classList.add('is-drawer-open');
    }

    function closeDrawer() {
        const page = document.getElementById('appPage');
        if (!page) return;
        page.classList.remove('is-drawer-open');
    }

    function onClick(e) {
        const btn = e.target.closest('[data-action]');
        if (!btn) {
            // sidebar dışında bir yere tık → mobilde drawer kapansın
            return;
        }
        const action = btn.getAttribute('data-action');
        if (action === 'toggle-collapse') toggleCollapse();
        else if (action === 'open-drawer') openDrawer();
        else if (action === 'close-drawer') closeDrawer();
    }

    function onResize() {
        applyStoredState();
    }

    // ilk yükleme + Blazor enhanced nav sonrası tekrar
    function bootstrap() {
        applyStoredState();
    }

    document.addEventListener('click', onClick);
    window.addEventListener('resize', onResize);
    document.addEventListener('DOMContentLoaded', bootstrap);

    // Blazor enhanced navigation sonrası DOM yeniden eklendiğinde stored state'i tekrar uygula
    document.addEventListener('enhancedload', bootstrap);
    window.addEventListener('pageshow', bootstrap);

    // sayfa rotası değişince mobilde drawer kapansın
    document.addEventListener('click', function (e) {
        const link = e.target.closest('a[href]');
        if (link && isMobile()) {
            // küçük gecikme: navigation gerçekleşsin
            setTimeout(closeDrawer, 0);
        }
    });

    // Escape ile drawer kapat
    document.addEventListener('keydown', function (e) {
        if (e.key === 'Escape') closeDrawer();
    });

    // hemen çalıştır (DOM hazırsa)
    if (document.readyState !== 'loading') bootstrap();
})();
