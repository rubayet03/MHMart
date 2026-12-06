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

    const confirmForms = document.querySelectorAll('form[data-confirm]');
    confirmForms.forEach((form) => {
        form.addEventListener('submit', (event) => {
            const message = form.getAttribute('data-confirm') || 'Are you sure?';
            if (!window.confirm(message)) {
                event.preventDefault();
            }
        });
    });

    const cartQtyForms = document.querySelectorAll('form[data-cart-qty-form]');
    cartQtyForms.forEach((form) => {
        const decBtn = form.querySelector('[data-cart-qty-dec]');
        const incBtn = form.querySelector('[data-cart-qty-inc]');
        const input = form.querySelector('[data-cart-qty-input]');

        if (!input) {
            return;
        }

        const minQty = Math.max(1, Number.parseInt(input.min || '1', 10) || 1);
        const maxQty = Math.max(minQty, Number.parseInt(input.max || '1', 10) || minQty);

        const clampCartQty = (rawValue) => {
            const parsed = Number.parseInt(String(rawValue).trim(), 10);
            if (Number.isNaN(parsed) || parsed < minQty) {
                return minQty;
            }
            return Math.min(maxQty, parsed);
        };

        let lastSubmittedQty = clampCartQty(input.value);
        let debounceTimer = null;
        let isSubmitting = false;

        const syncButtons = (qty) => {
            if (decBtn) {
                decBtn.disabled = isSubmitting || qty <= minQty;
            }
            if (incBtn) {
                incBtn.disabled = isSubmitting || qty >= maxQty;
            }
        };

        const submitQuantity = (nextQty) => {
            const clamped = clampCartQty(nextQty);
            input.value = String(clamped);

            if (isSubmitting || clamped === lastSubmittedQty) {
                syncButtons(clamped);
                return;
            }

            if (debounceTimer) {
                window.clearTimeout(debounceTimer);
                debounceTimer = null;
            }

            isSubmitting = true;
            lastSubmittedQty = clamped;
            syncButtons(clamped);

            if (typeof form.requestSubmit === 'function') {
                form.requestSubmit();
            } else {
                form.submit();
            }
        };

        if (decBtn) {
            decBtn.addEventListener('click', () => {
                const current = clampCartQty(input.value);
                submitQuantity(Math.max(minQty, current - 1));
            });
        }

        if (incBtn) {
            incBtn.addEventListener('click', () => {
                const current = clampCartQty(input.value);
                submitQuantity(Math.min(maxQty, current + 1));
            });
        }

        input.addEventListener('input', () => {
            if (debounceTimer) {
                window.clearTimeout(debounceTimer);
                debounceTimer = null;
            }

            const raw = input.value.trim();
            if (raw === '') {
                return;
            }

            const parsed = Number.parseInt(raw, 10);
            if (Number.isNaN(parsed)) {
                return;
            }

            const clamped = Math.min(maxQty, Math.max(minQty, parsed));
            if (parsed > maxQty) {
                input.value = String(clamped);
            }
            syncButtons(clamped);

            debounceTimer = window.setTimeout(() => {
                submitQuantity(clamped);
            }, 450);
        });

        input.addEventListener('keydown', (event) => {
            if (event.key === 'Enter') {
                event.preventDefault();
                submitQuantity(input.value);
            }
        });

        input.addEventListener('change', () => {
            submitQuantity(input.value);
        });

        input.addEventListener('blur', () => {
            submitQuantity(input.value);
        });

        window.addEventListener('pageshow', (event) => {
            if (event.persisted) {
                isSubmitting = false;
                lastSubmittedQty = clampCartQty(input.value);
                syncButtons(lastSubmittedQty);
            }
        });

        syncButtons(lastSubmittedQty);
    });
});
