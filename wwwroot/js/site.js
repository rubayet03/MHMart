document.addEventListener('DOMContentLoaded', () => {
    const navbar = document.getElementById('mh-navbar');
    if (navbar) {
        const updateNavbarScrollState = () => {
            navbar.classList.toggle('is-scrolled', window.scrollY > 10);
        };

        updateNavbarScrollState();
        window.addEventListener('scroll', updateNavbarScrollState, { passive: true });
    }

    const autoDismissAlerts = document.querySelectorAll('[data-auto-dismiss="true"]');
    autoDismissAlerts.forEach((alertEl) => {
        window.setTimeout(() => {
            if (typeof bootstrap !== 'undefined' && bootstrap.Alert) {
                bootstrap.Alert.getOrCreateInstance(alertEl).close();
            } else {
                alertEl.remove();
            }
        }, 5000);
    });
});
