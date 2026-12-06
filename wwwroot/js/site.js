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

    const getToastContainer = () => {
        let container = document.querySelector('.mh-toast-container');
        if (!container) {
            container = document.createElement('div');
            container.className = 'mh-toast-container';
            container.setAttribute('aria-live', 'polite');
            container.setAttribute('aria-atomic', 'false');
            document.body.appendChild(container);
        }
        return container;
    };

    const showToast = (message, type = 'success') => {
        if (!message) {
            return;
        }

        const normalizedType = type === 'warning' || type === 'error' ? type : 'success';
        const iconMap = {
            success: 'bi-check-circle-fill',
            warning: 'bi-exclamation-triangle-fill',
            error: 'bi-x-circle-fill'
        };

        const container = getToastContainer();
        const toast = document.createElement('div');
        toast.className = `mh-toast mh-toast-${normalizedType}`;
        toast.setAttribute('role', normalizedType === 'error' ? 'alert' : 'status');

        const icon = document.createElement('i');
        icon.className = `bi ${iconMap[normalizedType]} mh-toast-icon`;
        icon.setAttribute('aria-hidden', 'true');

        const text = document.createElement('div');
        text.className = 'mh-toast-message';
        text.textContent = message;

        const closeBtn = document.createElement('button');
        closeBtn.type = 'button';
        closeBtn.className = 'mh-toast-close';
        closeBtn.setAttribute('aria-label', 'Dismiss notification');
        closeBtn.innerHTML = '&times;';

        toast.appendChild(icon);
        toast.appendChild(text);
        toast.appendChild(closeBtn);
        container.appendChild(toast);

        window.requestAnimationFrame(() => {
            toast.classList.add('mh-toast-show');
        });

        let dismissed = false;
        let dismissTimer = null;

        const dismiss = () => {
            if (dismissed) {
                return;
            }
            dismissed = true;
            if (dismissTimer) {
                window.clearTimeout(dismissTimer);
                dismissTimer = null;
            }
            toast.classList.remove('mh-toast-show');
            window.setTimeout(() => {
                toast.remove();
            }, 240);
        };

        closeBtn.addEventListener('click', dismiss);
        dismissTimer = window.setTimeout(dismiss, 3500);
    };

    const updateCartBadges = (cartCount) => {
        const count = Number.parseInt(String(cartCount), 10);
        if (Number.isNaN(count) || count < 0) {
            return;
        }

        const badges = document.querySelectorAll('[data-cart-badge]');
        badges.forEach((badge) => {
            badge.textContent = String(count);
            if (count > 0) {
                badge.classList.remove('d-none');
            }
            badge.classList.toggle('has-items', count > 0);
            badge.classList.remove('mh-badge-pop');
            void badge.offsetWidth;
            badge.classList.add('mh-badge-pop');

            const link = badge.closest('.mh-cart-link');
            if (link) {
                link.setAttribute('aria-label', `Shopping cart, ${count} ${count === 1 ? 'item' : 'items'}`);
            }
        });
    };

    document.addEventListener('submit', async (event) => {
        const form = event.target instanceof Element
            ? event.target.closest('form[data-ajax-add-to-cart]')
            : null;

        if (!form) {
            return;
        }

        event.preventDefault();

        if (form.dataset.submitting === 'true') {
            return;
        }

        const submitBtn = form.querySelector('button[type="submit"], input[type="submit"]');
        form.dataset.submitting = 'true';
        if (submitBtn) {
            submitBtn.disabled = true;
        }

        try {
            const response = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),
                headers: {
                    'X-Requested-With': 'XMLHttpRequest'
                }
            });

            if (!response.ok) {
                throw new Error(`HTTP ${response.status}`);
            }

            const contentType = response.headers.get('content-type') || '';
            if (!contentType.toLowerCase().includes('application/json')) {
                throw new Error('Non-JSON response');
            }

            const data = await response.json();
            if (!data || typeof data.cartCount !== 'number') {
                throw new Error('Invalid cart JSON payload');
            }

            updateCartBadges(data.cartCount);
            showToast(data.message, data.type);

            if (data.success || data.type === 'success' || data.type === 'warning') {
                const qtyInput = form.querySelector('[data-qty-stepper] input[name="quantity"]:not([type="hidden"])');
                if (qtyInput) {
                    qtyInput.value = '1';
                    qtyInput.dispatchEvent(new Event('input', { bubbles: true }));
                }
            }
        } catch {
            form.submit();
        } finally {
            delete form.dataset.submitting;
            if (submitBtn) {
                submitBtn.disabled = false;
            }
        }
    });

    const checkoutSummary = document.querySelector('[data-checkout-summary]');
    if (checkoutSummary) {
        const deliveryFeeEl = checkoutSummary.querySelector('[data-checkout-delivery-fee]');
        const grandTotalEl = checkoutSummary.querySelector('[data-checkout-grand-total]');
        const zoneRadios = document.querySelectorAll('input[name="DeliveryZone"]');

        const subtotal = Number.parseFloat(checkoutSummary.dataset.subtotal || '0') || 0;
        const feeInside = Number.parseFloat(checkoutSummary.dataset.feeInside || '0') || 0;
        const feeOutside = Number.parseFloat(checkoutSummary.dataset.feeOutside || '0') || 0;

        const formatCheckoutBdt = (amount) =>
            '৳ ' + amount.toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            });

        const syncCheckoutTotals = () => {
            const checkedRadio = document.querySelector('input[name="DeliveryZone"]:checked');
            const selectedFee = checkedRadio && checkedRadio.value === 'OutsideDhaka'
                ? feeOutside
                : feeInside;
            const grandTotal = subtotal + selectedFee;

            if (deliveryFeeEl) {
                deliveryFeeEl.textContent = formatCheckoutBdt(selectedFee);
            }
            if (grandTotalEl) {
                grandTotalEl.textContent = formatCheckoutBdt(grandTotal);
            }

            zoneRadios.forEach((radio) => {
                const card = radio.closest('.mh-zone-card');
                if (card) {
                    card.classList.toggle('is-selected', radio.checked);
                }
            });
        };

        zoneRadios.forEach((radio) => {
            radio.addEventListener('change', syncCheckoutTotals);
        });

        syncCheckoutTotals();
        window.addEventListener('pageshow', syncCheckoutTotals);
    }

    const checkoutForm = document.querySelector('form[data-checkout-form]');
    if (checkoutForm) {
        const submitBtn = checkoutForm.querySelector('[data-checkout-submit]');
        const defaultSubmitText = submitBtn ? submitBtn.textContent : '';

        checkoutForm.addEventListener('submit', (event) => {
            if (checkoutForm.dataset.submitting === 'true') {
                event.preventDefault();
                return;
            }

            if (window.jQuery && typeof window.jQuery.fn.valid === 'function') {
                if (!window.jQuery(checkoutForm).valid()) {
                    return;
                }
            } else if (typeof checkoutForm.checkValidity === 'function' && !checkoutForm.checkValidity()) {
                return;
            }

            checkoutForm.dataset.submitting = 'true';
            if (submitBtn) {
                submitBtn.disabled = true;
                submitBtn.textContent = 'Placing Order...';
            }
        });

        window.addEventListener('pageshow', (event) => {
            if (event.persisted) {
                delete checkoutForm.dataset.submitting;
                if (submitBtn) {
                    submitBtn.disabled = false;
                    submitBtn.textContent = defaultSubmitText;
                }
            }
        });
    }

    document.addEventListener('click', async (event) => {
        const btn = event.target instanceof Element
            ? event.target.closest('[data-save-receipt]')
            : null;

        if (!btn) {
            return;
        }

        const receiptEl = document.getElementById('mh-receipt-capture');
        if (!receiptEl || btn.disabled) {
            return;
        }

        if (typeof window.html2pdf === 'undefined') {
            showToast('PDF export is currently unavailable. Please try again in a moment.', 'error');
            return;
        }

        const filename = btn.dataset.receiptFilename || 'MHMart-Receipt';
        const originalHtml = btn.innerHTML;

        btn.disabled = true;
        btn.textContent = 'Saving PDF...';
        receiptEl.classList.add('mh-exporting-pdf');

        try {
            const opt = {
                margin: [10, 10, 10, 10],
                filename: `${filename}.pdf`,
                image: { type: 'jpeg', quality: 0.98 },
                html2canvas: { scale: 2, useCORS: true, backgroundColor: '#ffffff' },
                jsPDF: { unit: 'mm', format: 'a4', orientation: 'portrait' },
                pagebreak: { mode: ['avoid-all', 'css', 'legacy'] }
            };
            await window.html2pdf().set(opt).from(receiptEl).save();
        } catch {
            showToast('Unable to generate receipt PDF. Please try again.', 'error');
        } finally {
            receiptEl.classList.remove('mh-exporting-pdf');
            btn.innerHTML = originalHtml;
            btn.disabled = false;
        }
    });
});
