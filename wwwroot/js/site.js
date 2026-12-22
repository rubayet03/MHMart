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
        const paymentRadios = checkoutForm.querySelectorAll('input[name="PaymentMethod"]');

        const getSelectedPaymentMethod = () => {
            const checked = checkoutForm.querySelector('input[name="PaymentMethod"]:checked');
            return checked ? checked.value : 'CashOnDelivery';
        };

        const syncPaymentMethodUi = () => {
            const isOnline = getSelectedPaymentMethod() === 'OnlinePayment';

            paymentRadios.forEach((radio) => {
                const card = radio.closest('.mh-zone-card, .mh-payment-card');
                if (card) {
                    card.classList.toggle('is-selected', radio.checked);
                }
            });

            if (submitBtn && checkoutForm.dataset.submitting !== 'true') {
                submitBtn.textContent = isOnline
                    ? 'Proceed to Payment'
                    : 'Place Order (Cash on Delivery)';
            }
        };

        paymentRadios.forEach((radio) => {
            radio.addEventListener('change', syncPaymentMethodUi);
        });

        syncPaymentMethodUi();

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
                submitBtn.textContent = getSelectedPaymentMethod() === 'OnlinePayment'
                    ? 'Redirecting to Payment...'
                    : 'Placing Order...';
            }
        });

        window.addEventListener('pageshow', (event) => {
            if (event.persisted) {
                delete checkoutForm.dataset.submitting;
                if (submitBtn) {
                    submitBtn.disabled = false;
                }
                syncPaymentMethodUi();
            } else {
                syncPaymentMethodUi();
            }
        });
    }

    document.addEventListener('click', (event) => {
        const btn = event.target instanceof Element
            ? event.target.closest('[data-save-receipt]')
            : null;

        if (!btn || btn.disabled) {
            return;
        }

        const dataEl = document.getElementById('mh-receipt-data');
        if (!dataEl) {
            return;
        }

        if (!window.jspdf || typeof window.jspdf.jsPDF !== 'function') {
            showToast('PDF generator is currently unavailable. Please try again in a moment.', 'error');
            return;
        }

        let data;
        try {
            data = JSON.parse(dataEl.textContent || '{}');
        } catch {
            showToast('Unable to read receipt data.', 'error');
            return;
        }

        const formatPdfBdt = (val) =>
            `BDT ${Number(val || 0).toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            })}`;

        const originalHtml = btn.innerHTML;
        btn.disabled = true;
        btn.textContent = 'Saving PDF...';

        try {
            const { jsPDF } = window.jspdf;
            const doc = new jsPDF({ unit: 'mm', format: 'a4', orientation: 'portrait' });

            const pageWidth = doc.internal.pageSize.getWidth();
            const margin = 16;
            const contentWidth = pageWidth - margin * 2; // 178 mm
            const rightEdge = pageWidth - margin;        // 194 mm

            const INK = [17, 24, 39];
            const BODY = [55, 65, 81];
            const MUTED = [107, 114, 128];
            const EMERALD = [6, 95, 70];
            const EMERALD_SOFT = [236, 253, 245];
            const EMERALD_BORDER = [167, 243, 208];
            const BORDER = [229, 231, 235];
            const SURFACE = [249, 250, 251];
            const SLATE_HEAD = [243, 244, 246];
            const ALT_ROW = [252, 252, 253];

            const statusColors = {
                Pending: { fill: [243, 244, 246], text: [55, 65, 81] },
                Processing: { fill: [219, 234, 254], text: [30, 64, 175] },
                Shipped: { fill: [254, 243, 199], text: [146, 64, 14] },
                Delivered: { fill: [220, 252, 231], text: [22, 101, 52] },
                Cancelled: { fill: [254, 226, 226], text: [153, 27, 27] }
            };

            // 1. Top Accent Bar & Editorial Header
            doc.setFillColor(...EMERALD);
            doc.rect(0, 0, pageWidth, 2.5, 'F');

            doc.setFillColor(...EMERALD);
            doc.circle(margin + 2.2, 15.8, 2.2, 'F');

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(18);
            doc.setTextColor(...INK);
            doc.text('MHMart', margin + 6.5, 18);

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(8.5);
            doc.setTextColor(...MUTED);
            doc.text('Everyday Essentials Store', margin, 23.5);

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(8.5);
            doc.setTextColor(...EMERALD);
            doc.text('ORDER RECEIPT', rightEdge, 13.5, { align: 'right' });

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(13);
            doc.setTextColor(...INK);
            doc.text(String(data.formattedOrderId || ''), rightEdge, 19, { align: 'right' });

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(8.5);
            doc.setTextColor(...MUTED);
            doc.text(`${String(data.orderDate || '')} (BDT)`, rightEdge, 23.5, { align: 'right' });

            doc.setDrawColor(...BORDER);
            doc.setLineWidth(0.3);
            doc.line(margin, 27.5, rightEdge, 27.5);

            // 2. Glanceable Summary Strip
            const stripY = 32.5;
            const stripH = 20;
            doc.setFillColor(...SURFACE);
            doc.setDrawColor(...BORDER);
            doc.setLineWidth(0.3);
            doc.roundedRect(margin, stripY, contentWidth, stripH, 2.5, 2.5, 'FD');

            // Col 1: Order Status pill
            const statusText = String(data.status || 'Pending');
            const badgePalette = statusColors[statusText] || statusColors.Pending;

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(7.5);
            doc.setTextColor(...MUTED);
            doc.text('ORDER STATUS', margin + 5, stripY + 6.5);

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(8.5);
            const pillW = Math.max(20, doc.getTextWidth(statusText) + 8);
            doc.setFillColor(...badgePalette.fill);
            doc.roundedRect(margin + 5, stripY + 9.2, pillW, 6.8, 3.4, 3.4, 'F');
            doc.setTextColor(...badgePalette.text);
            doc.text(statusText, margin + 5 + pillW / 2, stripY + 13.7, { align: 'center' });

            // Col 2: Payment Method
            const col2X = margin + 64;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(7.5);
            doc.setTextColor(...MUTED);
            doc.text('PAYMENT METHOD', col2X, stripY + 6.5);

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(10);
            doc.setTextColor(...INK);
            doc.text(String(data.paymentMethod || 'Cash on Delivery'), col2X, stripY + 14.2);

            // Col 3: Amount Due (right-aligned)
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(7.5);
            doc.setTextColor(...MUTED);
            doc.text('AMOUNT DUE', rightEdge - 5, stripY + 6.5, { align: 'right' });

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(11.5);
            doc.setTextColor(...EMERALD);
            doc.text(formatPdfBdt(data.grandTotal), rightEdge - 5, stripY + 14.3, { align: 'right' });

            // 3. Two Equal-Height Rounded Info Cards (86 mm each, 6 mm gap)
            const cardsY = stripY + stripH + 6;
            const cardW = 86;
            const rightCardX = margin + cardW + 6; // 108 mm

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(10);
            const nameLines = doc.splitTextToSize(String(data.shippingName || ''), 76);

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9);
            const addressLines = doc.splitTextToSize(String(data.shippingAddress || ''), 76);

            const extraNameHeight = Math.max(0, nameLines.length - 1) * 4.5;
            const cardHeight = Math.max(32, 18 + extraNameHeight + addressLines.length * 4.6);

            doc.setFillColor(255, 255, 255);
            doc.setDrawColor(...BORDER);
            doc.setLineWidth(0.3);
            doc.roundedRect(margin, cardsY, cardW, cardHeight, 2.5, 2.5, 'FD');
            doc.roundedRect(rightCardX, cardsY, cardW, cardHeight, 2.5, 2.5, 'FD');

            // Left Card: Shipping Address
            let leftY = cardsY + 6.5;
            const leftPadX = margin + 5;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(7.5);
            doc.setTextColor(...MUTED);
            doc.text('SHIPPING ADDRESS', leftPadX, leftY);
            leftY += 6;

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(10);
            doc.setTextColor(...INK);
            doc.text(nameLines, leftPadX, leftY);
            leftY += nameLines.length * 4.5 + 0.5;

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9);
            doc.setTextColor(...BODY);
            doc.text(`Phone: ${String(data.shippingPhone || '')}`, leftPadX, leftY);
            leftY += 4.6;

            doc.text(addressLines, leftPadX, leftY);

            // Right Card: Delivery Details
            const rightPadX = rightCardX + 5;
            const rightValX = rightCardX + cardW - 5;
            let rightY = cardsY + 6.5;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(7.5);
            doc.setTextColor(...MUTED);
            doc.text('DELIVERY DETAILS', rightPadX, rightY);

            const itemsArray = Array.isArray(data.items) ? data.items : [];
            const totalItems = itemsArray.reduce((sum, item) => sum + (Number(item.quantity) || 0), 0);
            const totalItemsLabel = `${totalItems} ${totalItems === 1 ? 'item' : 'items'}`;

            const detailRows = [
                { label: 'Delivery Zone', value: String(data.deliveryZone || '') },
                { label: 'Payment', value: 'Pay upon delivery' },
                { label: 'Total Items', value: totalItemsLabel }
            ];

            rightY += 6.5;
            detailRows.forEach((row) => {
                doc.setFont('helvetica', 'normal');
                doc.setFontSize(9);
                doc.setTextColor(...MUTED);
                doc.text(row.label, rightPadX, rightY);

                doc.setFont('helvetica', 'bold');
                doc.setTextColor(...INK);
                doc.text(row.value, rightValX, rightY, { align: 'right' });
                rightY += 6.2;
            });

            // 4. Order Items Section
            const itemsLabelY = cardsY + cardHeight + 9;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(8);
            doc.setTextColor(...MUTED);
            doc.text('ORDER ITEMS', margin, itemsLabelY);

            const tableStartY = itemsLabelY + 3.5;
            const tableRows = itemsArray.map((item) => [
                String(item.productName || ''),
                formatPdfBdt(item.unitPrice),
                String(item.quantity ?? 0),
                formatPdfBdt(item.lineTotal)
            ]);

            if (typeof doc.autoTable === 'function') {
                doc.autoTable({
                    startY: tableStartY,
                    margin: { left: margin, right: margin },
                    theme: 'plain',
                    head: [['PRODUCT', 'UNIT PRICE', 'QTY', 'LINE TOTAL']],
                    body: tableRows,
                    styles: {
                        font: 'helvetica',
                        fontSize: 9.5,
                        textColor: INK,
                        cellPadding: { top: 4, right: 3, bottom: 4, left: 3 },
                        lineColor: BORDER,
                        lineWidth: { bottom: 0.25 }
                    },
                    headStyles: {
                        fillColor: SLATE_HEAD,
                        textColor: BODY,
                        fontStyle: 'bold',
                        fontSize: 8,
                        cellPadding: { top: 3.5, right: 3, bottom: 3.5, left: 3 },
                        lineColor: BORDER,
                        lineWidth: { top: 0.25, bottom: 0.35 }
                    },
                    alternateRowStyles: {
                        fillColor: ALT_ROW
                    },
                    columnStyles: {
                        0: { halign: 'left', cellWidth: 92 },
                        1: { halign: 'right', cellWidth: 34 },
                        2: { halign: 'center', cellWidth: 18 },
                        3: { halign: 'right', cellWidth: 34, fontStyle: 'bold' }
                    },
                    didParseCell: (hookData) => {
                        if (hookData.section === 'head') {
                            if (hookData.column.index === 1 || hookData.column.index === 3) {
                                hookData.cell.styles.halign = 'right';
                            } else if (hookData.column.index === 2) {
                                hookData.cell.styles.halign = 'center';
                            }
                        }
                    }
                });
            }

            // 5. Right-Aligned Totals Box (80 mm wide, x = 114 to 194)
            let totalsY = (doc.lastAutoTable ? doc.lastAutoTable.finalY : tableStartY + 12) + 8;
            if (totalsY + 34 > 272) {
                doc.addPage();
                totalsY = 20;
            }

            const totalsX = 114;
            const totalsW = 80;

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9.5);
            doc.setTextColor(...MUTED);
            doc.text('Subtotal', totalsX, totalsY);
            doc.setTextColor(...INK);
            doc.text(formatPdfBdt(data.subTotal), rightEdge, totalsY, { align: 'right' });

            totalsY += 6;
            doc.setTextColor(...MUTED);
            doc.text(`Delivery Fee (${String(data.deliveryZone || '')})`, totalsX, totalsY);
            doc.setTextColor(...INK);
            doc.text(formatPdfBdt(data.deliveryFee), rightEdge, totalsY, { align: 'right' });

            totalsY += 4;
            doc.setDrawColor(...BORDER);
            doc.setLineWidth(0.3);
            doc.line(totalsX, totalsY, rightEdge, totalsY);

            totalsY += 3.5;
            const grandBoxH = 11;
            doc.setFillColor(...EMERALD_SOFT);
            doc.setDrawColor(...EMERALD_BORDER);
            doc.setLineWidth(0.3);
            doc.roundedRect(totalsX, totalsY, totalsW, grandBoxH, 2, 2, 'FD');

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(11);
            doc.setTextColor(...INK);
            doc.text('Grand Total', totalsX + 4, totalsY + 7.2);

            doc.setFontSize(11.5);
            doc.setTextColor(...EMERALD);
            doc.text(formatPdfBdt(data.grandTotal), rightEdge - 4, totalsY + 7.3, { align: 'right' });

            const contentEndY = totalsY + grandBoxH;

            // 6. Anchored Editorial Footer
            const isMultiPage = doc.getNumberOfPages() > 1;
            let footerY = isMultiPage ? Math.min(280, contentEndY + 18) : 280;
            if (contentEndY + 14 > 282) {
                doc.addPage();
                footerY = 280;
            }

            doc.setDrawColor(...BORDER);
            doc.setLineWidth(0.3);
            doc.line(margin, footerY - 5, rightEdge, footerY - 5);

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(8);
            doc.setTextColor(...MUTED);
            doc.text('MHMart - Everyday Essentials', margin, footerY);
            doc.text(
                'Thank you for your order. Please retain this receipt for COD delivery.',
                rightEdge,
                footerY,
                { align: 'right' }
            );

            const orderIdSuffix = data.formattedOrderId ? `-${data.formattedOrderId}` : '';
            doc.save(`MHMart-Receipt${orderIdSuffix}.pdf`);
        } catch {
            showToast('Unable to generate receipt PDF. Please try again.', 'error');
        } finally {
            btn.innerHTML = originalHtml;
            btn.disabled = false;
        }
    });

    const mockGateway = document.querySelector('[data-mock-gateway]');
    if (mockGateway) {
        const channelButtons = mockGateway.querySelectorAll('[data-gateway-channel]');
        const channelPanels = mockGateway.querySelectorAll('[data-channel-panel]');
        const channelInputs = mockGateway.querySelectorAll('[data-gateway-channel-input]');
        const actionForms = mockGateway.querySelectorAll('form[data-gateway-action-form]');
        const submitButtons = mockGateway.querySelectorAll('form[data-gateway-action-form] button[type="submit"]');
        const defaultButtonTexts = new Map();

        submitButtons.forEach((btn) => {
            defaultButtonTexts.set(btn, btn.textContent);
        });

        const selectChannel = (channel) => {
            if (!channel) {
                return;
            }

            channelButtons.forEach((btn) => {
                const isActive = btn.dataset.gatewayChannel === channel;
                btn.classList.toggle('is-active', isActive);
                btn.setAttribute('aria-pressed', isActive ? 'true' : 'false');
            });

            channelPanels.forEach((panel) => {
                const isMatch = panel.dataset.channelPanel === channel;
                panel.classList.toggle('d-none', !isMatch);
            });

            channelInputs.forEach((input) => {
                input.value = channel;
            });
        };

        channelButtons.forEach((btn) => {
            btn.addEventListener('click', () => {
                selectChannel(btn.dataset.gatewayChannel);
            });
        });

        actionForms.forEach((form) => {
            form.addEventListener('submit', (event) => {
                if (mockGateway.dataset.submitting === 'true') {
                    event.preventDefault();
                    return;
                }

                mockGateway.dataset.submitting = 'true';
                const clickedBtn = form.querySelector('button[type="submit"]');
                submitButtons.forEach((btn) => {
                    btn.disabled = true;
                });
                if (clickedBtn) {
                    clickedBtn.textContent = 'Processing...';
                }
            });
        });

        window.addEventListener('pageshow', (event) => {
            if (event.persisted) {
                delete mockGateway.dataset.submitting;
                submitButtons.forEach((btn) => {
                    btn.disabled = false;
                    if (defaultButtonTexts.has(btn)) {
                        btn.textContent = defaultButtonTexts.get(btn);
                    }
                });
            }
        });
    }
});
