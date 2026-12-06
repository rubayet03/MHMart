(() => {
    'use strict';

    document.addEventListener('DOMContentLoaded', () => {
        const previewImg = document.getElementById('productImagePreview');
        const fileInput = document.querySelector('[data-product-image-file]');
        const urlInput = document.querySelector('[data-product-image-url]');

        if (!previewImg) {
            return;
        }

        const placeholderUrl = previewImg.dataset.placeholder || '/images/products/placeholder.jpg';
        const existingUrl = previewImg.dataset.existing || placeholderUrl;
        let currentObjectUrl = null;

        const revokeObjectUrl = () => {
            if (currentObjectUrl) {
                URL.revokeObjectURL(currentObjectUrl);
                currentObjectUrl = null;
            }
        };

        const isValidPreviewUrl = (value) => {
            if (!value) {
                return false;
            }
            const lower = value.trim().toLowerCase();
            return (
                lower.startsWith('https://') ||
                lower.startsWith('http://') ||
                lower.startsWith('/')
            );
        };

        const updateFromUrlOrFallback = () => {
            const rawUrl = urlInput ? urlInput.value.trim() : '';
            if (isValidPreviewUrl(rawUrl)) {
                previewImg.src = rawUrl;
                return;
            }
            previewImg.src = rawUrl === '' ? placeholderUrl : existingUrl;
        };

        previewImg.addEventListener('error', () => {
            if (previewImg.getAttribute('src') !== placeholderUrl) {
                previewImg.src = placeholderUrl;
            }
        });

        if (fileInput) {
            fileInput.addEventListener('change', () => {
                revokeObjectUrl();

                const file = fileInput.files && fileInput.files[0];
                if (file && file.type && file.type.startsWith('image/')) {
                    currentObjectUrl = URL.createObjectURL(file);
                    previewImg.src = currentObjectUrl;
                    return;
                }

                updateFromUrlOrFallback();
            });
        }

        if (urlInput) {
            urlInput.addEventListener('input', () => {
                const hasSelectedFile = Boolean(fileInput && fileInput.files && fileInput.files.length > 0);
                if (hasSelectedFile) {
                    return;
                }
                updateFromUrlOrFallback();
            });
        }

        window.addEventListener('beforeunload', revokeObjectUrl);
    });
})();
