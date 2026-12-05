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

    const autoSubmitSelects = document.querySelectorAll('select[data-auto-submit="true"]');
    autoSubmitSelects.forEach((selectEl) => {
        selectEl.addEventListener('change', () => {
            const parentForm = selectEl.closest('form');
            if (parentForm) {
                if (typeof parentForm.requestSubmit === 'function') {
                    parentForm.requestSubmit();
                } else {
                    parentForm.submit();
                }
            }
        });
    });

    const qtySteppers = document.querySelectorAll('[data-qty-stepper]');
    qtySteppers.forEach((stepper) => {
        const decBtn = stepper.querySelector('[data-qty-dec]');
        const incBtn = stepper.querySelector('[data-qty-inc]');
        const input = stepper.querySelector('[data-qty-input]');
        const container = stepper.closest('form') || stepper.parentElement;
        const subtotalEl = container ? container.querySelector('[data-qty-subtotal]') : null;

        if (!input) {
            return;
        }

        const unitPrice = Number.parseFloat(stepper.dataset.unitPrice || '0') || 0;
        const maxQty = Math.max(1, Number.parseInt(stepper.dataset.maxQty || input.max || '1', 10) || 1);

        const formatBdt = (amount) =>
            '৳ ' + amount.toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            });

        const clampQty = (rawValue) => {
            const parsed = Number.parseInt(String(rawValue).trim(), 10);
            if (Number.isNaN(parsed) || parsed < 1) {
                return 1;
            }
            return Math.min(maxQty, parsed);
        };

        const syncState = (qty, writeInput = true) => {
            if (writeInput) {
                input.value = String(qty);
            }
            if (decBtn) {
                decBtn.disabled = qty <= 1;
            }
            if (incBtn) {
                incBtn.disabled = qty >= maxQty;
            }
            if (subtotalEl) {
                subtotalEl.textContent = formatBdt(qty * unitPrice);
            }
        };

        if (decBtn) {
            decBtn.addEventListener('click', () => {
                const current = clampQty(input.value);
                syncState(Math.max(1, current - 1));
            });
        }

        if (incBtn) {
            incBtn.addEventListener('click', () => {
                const current = clampQty(input.value);
                syncState(Math.min(maxQty, current + 1));
            });
        }

        input.addEventListener('input', () => {
            const raw = input.value.trim();
            if (raw === '') {
                syncState(1, false);
                return;
            }
            const parsed = Number.parseInt(raw, 10);
            if (Number.isNaN(parsed)) {
                syncState(1, false);
                return;
            }
            const clamped = Math.min(maxQty, Math.max(1, parsed));
            if (parsed > maxQty) {
                syncState(clamped, true);
            } else {
                syncState(clamped, false);
            }
        });

        input.addEventListener('change', () => {
            syncState(clampQty(input.value), true);
        });

        input.addEventListener('blur', () => {
            syncState(clampQty(input.value), true);
        });

        syncState(clampQty(input.value), true);
    });
});
