(() => {
    'use strict';

    document.addEventListener('DOMContentLoaded', () => {
        const form = document.querySelector('[data-order-status-form]');
        const select = document.querySelector('[data-order-status-select]');
        const submitBtn = document.querySelector('[data-order-status-submit]');

        if (!form || !select || !submitBtn) {
            return;
        }

        const currentStatus = select.dataset.currentStatus || '';

        const syncButtonState = () => {
            const isUnchanged = select.value === currentStatus;
            submitBtn.disabled = isUnchanged;
        };

        select.addEventListener('change', syncButtonState);
        syncButtonState();

        form.addEventListener('submit', (event) => {
            if (select.value === currentStatus) {
                event.preventDefault();
                return;
            }

            if (select.value === 'Cancelled') {
                const confirmed = window.confirm('Cancel this order and restore stock?');
                if (!confirmed) {
                    event.preventDefault();
                }
            }
        });
    });
})();
