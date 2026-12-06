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
            const pageHeight = doc.internal.pageSize.getHeight();
            const margin = 16;
            const contentWidth = pageWidth - margin * 2;

            // 1. Header
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(18);
            doc.setTextColor(17, 24, 39);
            doc.text('MHMart', margin, 20);

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(9);
            doc.setTextColor(107, 114, 128);
            doc.text('ORDER RECEIPT', pageWidth - margin, 20, { align: 'right' });

            doc.setDrawColor(229, 231, 235);
            doc.setLineWidth(0.3);
            doc.line(margin, 24, pageWidth - margin, 24);

            // 2. Order Metadata Box
            const metaY = 30;
            const metaHeight = 18;
            doc.setFillColor(249, 250, 251);
            doc.setDrawColor(229, 231, 235);
            doc.setLineWidth(0.3);
            doc.roundedRect(margin, metaY, contentWidth, metaHeight, 2, 2, 'FD');

            const colWidth = contentWidth / 3;
            const metaColumns = [
                { label: 'ORDER ID', value: String(data.formattedOrderId || '') },
                { label: 'ORDER DATE (BDT)', value: String(data.orderDate || '') },
                { label: 'STATUS', value: String(data.status || '') }
            ];

            metaColumns.forEach((col, index) => {
                const colX = margin + colWidth * index + 5;
                doc.setFont('helvetica', 'bold');
                doc.setFontSize(7.5);
                doc.setTextColor(107, 114, 128);
                doc.text(col.label, colX, metaY + 6);

                doc.setFont('helvetica', 'bold');
                doc.setFontSize(9.5);
                doc.setTextColor(17, 24, 39);
                doc.text(col.value, colX, metaY + 12.8);
            });

            // 3. Two-Column Details Block
            const detailsY = metaY + metaHeight + 9;
            const leftX = margin;
            const rightX = margin + 94;

            // Left Column: Shipping Address
            let leftY = detailsY;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(8);
            doc.setTextColor(107, 114, 128);
            doc.text('SHIPPING ADDRESS', leftX, leftY);
            leftY += 5.5;

            doc.setFont('helvetica', 'bold');
            doc.setFontSize(10);
            doc.setTextColor(17, 24, 39);
            const nameLines = doc.splitTextToSize(String(data.shippingName || ''), 82);
            doc.text(nameLines, leftX, leftY);
            leftY += nameLines.length * 4.5 + 0.5;

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9);
            doc.setTextColor(55, 65, 81);
            doc.text(String(data.shippingPhone || ''), leftX, leftY);
            leftY += 4.5;

            doc.setTextColor(75, 85, 99);
            const addressLines = doc.splitTextToSize(String(data.shippingAddress || ''), 82);
            doc.text(addressLines, leftX, leftY);
            leftY += addressLines.length * 4.2;

            // Right Column: Delivery & Payment
            let rightY = detailsY;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(8);
            doc.setTextColor(107, 114, 128);
            doc.text('DELIVERY & PAYMENT', rightX, rightY);
            rightY += 5.5;

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9);
            doc.setTextColor(75, 85, 99);
            doc.text('Delivery Zone:', rightX, rightY);
            doc.setFont('helvetica', 'bold');
            doc.setTextColor(17, 24, 39);
            doc.text(String(data.deliveryZone || ''), pageWidth - margin, rightY, { align: 'right' });
            rightY += 5.2;

            doc.setFont('helvetica', 'normal');
            doc.setTextColor(75, 85, 99);
            doc.text('Payment Method:', rightX, rightY);
            doc.setFont('helvetica', 'bold');
            doc.setTextColor(17, 24, 39);
            doc.text(String(data.paymentMethod || 'Cash on Delivery'), pageWidth - margin, rightY, { align: 'right' });
            rightY += 4.5;

            const detailsBottomY = Math.max(leftY, rightY);

            // 4. Order Items Table
            const tableStartY = detailsBottomY + 8;
            const tableRows = Array.isArray(data.items)
                ? data.items.map((item) => [
                    String(item.productName || ''),
                    formatPdfBdt(item.unitPrice),
                    String(item.quantity ?? 0),
                    formatPdfBdt(item.lineTotal)
                ])
                : [];

            if (typeof doc.autoTable === 'function') {
                doc.autoTable({
                    startY: tableStartY,
                    margin: { left: margin, right: margin },
                    theme: 'plain',
                    head: [['Product', 'Unit Price', 'Qty', 'Line Total']],
                    body: tableRows,
                    styles: {
                        font: 'helvetica',
                        fontSize: 9,
                        textColor: [17, 24, 39],
                        cellPadding: { top: 3, right: 3, bottom: 3, left: 3 },
                        lineColor: [229, 231, 235],
                        lineWidth: { bottom: 0.25 }
                    },
                    headStyles: {
                        fillColor: [248, 249, 250],
                        textColor: [75, 85, 99],
                        fontStyle: 'bold',
                        fontSize: 8,
                        lineColor: [229, 231, 235],
                        lineWidth: { top: 0.25, bottom: 0.4 }
                    },
                    columnStyles: {
                        0: { halign: 'left', cellWidth: 'auto' },
                        1: { halign: 'right', cellWidth: 34 },
                        2: { halign: 'right', cellWidth: 16 },
                        3: { halign: 'right', cellWidth: 36, fontStyle: 'bold' }
                    }
                });
            }

            // 5. Right-Aligned Totals Block
            let totalsY = (doc.lastAutoTable ? doc.lastAutoTable.finalY : tableStartY + 12) + 8;
            if (totalsY + 32 > pageHeight - 20) {
                doc.addPage();
                totalsY = 20;
            }

            const totalsLabelX = pageWidth - margin - 64;
            const totalsValueX = pageWidth - margin;

            doc.setFont('helvetica', 'normal');
            doc.setFontSize(9.5);
            doc.setTextColor(107, 114, 128);
            doc.text('Subtotal', totalsLabelX, totalsY);
            doc.setTextColor(17, 24, 39);
            doc.text(formatPdfBdt(data.subTotal), totalsValueX, totalsY, { align: 'right' });

            totalsY += 5.5;
            doc.setTextColor(107, 114, 128);
            doc.text('Delivery Fee', totalsLabelX, totalsY);
            doc.setTextColor(17, 24, 39);
            doc.text(formatPdfBdt(data.deliveryFee), totalsValueX, totalsY, { align: 'right' });

            totalsY += 3.5;
            doc.setDrawColor(229, 231, 235);
            doc.setLineWidth(0.3);
            doc.line(totalsLabelX, totalsY, totalsValueX, totalsY);

            totalsY += 6.5;
            doc.setFont('helvetica', 'bold');
            doc.setFontSize(12);
            doc.setTextColor(17, 24, 39);
            doc.text('Grand Total', totalsLabelX, totalsY);
            doc.text(formatPdfBdt(data.grandTotal), totalsValueX, totalsY, { align: 'right' });

            // 6. Subtle Footer
            doc.setFont('helvetica', 'normal');
            doc.setFontSize(8.5);
            doc.setTextColor(107, 114, 128);
            doc.text('Thank you for shopping with MHMart \u00B7 Cash on Delivery', pageWidth / 2, pageHeight - 14, { align: 'center' });

            const orderIdSuffix = data.formattedOrderId ? `-${data.formattedOrderId}` : '';
            doc.save(`MHMart-Receipt${orderIdSuffix}.pdf`);
        } catch {
            showToast('Unable to generate receipt PDF. Please try again.', 'error');
        } finally {
            btn.innerHTML = originalHtml;
            btn.disabled = false;
        }
    });
});
