(() => {
    'use strict';

    document.addEventListener('DOMContentLoaded', () => {
        const root = document.querySelector('[data-sales-analytics]');
        const canvas = document.getElementById('salesChart');
        if (!root || !canvas) {
            return;
        }

        const endpoint = root.dataset.endpoint || '/Admin/GetSalesData';
        const periodButtons = Array.from(root.querySelectorAll('[data-period]'));
        const loadingEl = root.querySelector('[data-sales-loading]');
        const emptyEl = root.querySelector('[data-sales-empty]');
        const errorEl = root.querySelector('[data-sales-error]');
        const errorTextEl = root.querySelector('[data-sales-error-text]');
        const retryBtn = root.querySelector('[data-sales-retry]');

        const styles = getComputedStyle(document.documentElement);
        const token = (name, fallback) => {
            const value = styles.getPropertyValue(name).trim();
            return value || fallback;
        };

        const theme = {
            accent: token('--mh-accent', '#1B5E4B'),
            accentHover: token('--mh-accent-hover', '#154B3C'),
            border: token('--mh-border', '#E6E3DC'),
            ink: token('--mh-ink', '#161614'),
            inkMuted: token('--mh-ink-muted', '#64625C'),
            surface: token('--mh-surface', '#FFFFFF'),
            fontFamily: "'Plus Jakarta Sans', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, sans-serif"
        };

        const formatBdtCurrency = (value) => {
            const amount = Number(value) || 0;
            return '৳ ' + amount.toLocaleString('en-US', {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            });
        };

        const formatYAxisTick = (value) => {
            const num = Number(value) || 0;
            const hasDecimals = !Number.isInteger(num);
            return '৳ ' + num.toLocaleString('en-US', {
                minimumFractionDigits: 0,
                maximumFractionDigits: hasDecimals ? 2 : 0
            });
        };

        let activePeriod = 'weekly';
        let chartInstance = null;
        let currentController = null;
        let currentRequestId = 0;

        const setPeriodButtons = (selectedPeriod) => {
            periodButtons.forEach((btn) => {
                const isActive = btn.dataset.period === selectedPeriod;
                btn.classList.toggle('is-active', isActive);
                btn.setAttribute('aria-pressed', isActive ? 'true' : 'false');
            });
        };

        const setUiState = ({ loading = false, empty = false, error = null }) => {
            if (loadingEl) {
                loadingEl.classList.toggle('d-none', !loading);
            }
            if (emptyEl) {
                emptyEl.classList.toggle('d-none', !empty);
            }
            if (errorEl) {
                errorEl.classList.toggle('d-none', !error);
            }
            if (errorTextEl && error) {
                errorTextEl.textContent = error;
            }

            const hideCanvas = empty || Boolean(error);
            canvas.classList.toggle('d-none', hideCanvas);
        };

        const renderChart = (labels, totals, orderCounts) => {
            if (typeof window.Chart === 'undefined') {
                throw new Error('Chart library failed to load.');
            }

            if (chartInstance) {
                chartInstance.data.labels = labels;
                chartInstance.data.datasets[0].data = totals;
                chartInstance.data.datasets[0].orderCounts = orderCounts;
                chartInstance.update();
                chartInstance.resize();
                return;
            }

            chartInstance = new window.Chart(canvas, {
                type: 'bar',
                data: {
                    labels,
                    datasets: [
                        {
                            label: 'Booked Revenue',
                            data: totals,
                            orderCounts,
                            backgroundColor: theme.accent,
                            hoverBackgroundColor: theme.accentHover,
                            borderRadius: 4,
                            borderSkipped: 'bottom',
                            maxBarThickness: 44
                        }
                    ]
                },
                options: {
                    responsive: true,
                    maintainAspectRatio: false,
                    interaction: {
                        mode: 'index',
                        intersect: false
                    },
                    plugins: {
                        legend: {
                            display: false
                        },
                        tooltip: {
                            backgroundColor: theme.ink,
                            titleColor: theme.surface,
                            bodyColor: theme.surface,
                            footerColor: theme.border,
                            padding: 12,
                            cornerRadius: 8,
                            displayColors: false,
                            titleFont: {
                                family: theme.fontFamily,
                                size: 12,
                                weight: '600'
                            },
                            bodyFont: {
                                family: theme.fontFamily,
                                size: 13,
                                weight: '600'
                            },
                            afterBodyFont: {
                                family: theme.fontFamily,
                                size: 12,
                                weight: '400'
                            },
                            callbacks: {
                                label: (ctx) => formatBdtCurrency(ctx.parsed.y),
                                afterLabel: (ctx) => {
                                    const counts = ctx.dataset.orderCounts || [];
                                    const count = Number(counts[ctx.dataIndex]) || 0;
                                    return `${count} ${count === 1 ? 'order' : 'orders'}`;
                                }
                            }
                        }
                    },
                    scales: {
                        x: {
                            grid: {
                                display: false
                            },
                            border: {
                                color: theme.border
                            },
                            ticks: {
                                color: theme.inkMuted,
                                font: {
                                    family: theme.fontFamily,
                                    size: 12,
                                    weight: '500'
                                }
                            }
                        },
                        y: {
                            beginAtZero: true,
                            border: {
                                display: false
                            },
                            grid: {
                                color: theme.border,
                                drawTicks: false
                            },
                            ticks: {
                                color: theme.inkMuted,
                                padding: 10,
                                font: {
                                    family: theme.fontFamily,
                                    size: 12,
                                    weight: '500'
                                },
                                callback: (value) => formatYAxisTick(value)
                            }
                        }
                    }
                }
            });
        };

        const loadSalesData = async (period) => {
            if (currentController) {
                currentController.abort();
            }

            currentController = new AbortController();
            const requestId = ++currentRequestId;

            setUiState({ loading: true, empty: false, error: null });

            try {
                const url = `${endpoint}?period=${encodeURIComponent(period)}`;
                const response = await fetch(url, {
                    method: 'GET',
                    headers: {
                        Accept: 'application/json'
                    },
                    signal: currentController.signal
                });

                if (!response.ok) {
                    throw new Error(`Request failed (${response.status})`);
                }

                const payload = await response.json();
                if (requestId !== currentRequestId) {
                    return;
                }

                const labels = Array.isArray(payload.labels) ? payload.labels : [];
                const totals = Array.isArray(payload.totals) ? payload.totals.map((v) => Number(v) || 0) : [];
                const orderCounts = Array.isArray(payload.orderCounts)
                    ? payload.orderCounts.map((v) => Number(v) || 0)
                    : [];

                const hasData = totals.length > 0 && totals.some((amount) => amount !== 0);
                if (!hasData) {
                    setUiState({ loading: false, empty: true, error: null });
                    return;
                }

                setUiState({ loading: false, empty: false, error: null });
                renderChart(labels, totals, orderCounts);
            } catch (err) {
                if (err && err.name === 'AbortError') {
                    return;
                }
                if (requestId !== currentRequestId) {
                    return;
                }

                setUiState({
                    loading: false,
                    empty: false,
                    error: 'Could not load sales data. Please try again.'
                });
            }
        };

        periodButtons.forEach((btn) => {
            btn.addEventListener('click', () => {
                const nextPeriod = btn.dataset.period;
                if (!nextPeriod || nextPeriod === activePeriod) {
                    return;
                }

                activePeriod = nextPeriod;
                setPeriodButtons(activePeriod);
                loadSalesData(activePeriod);
            });
        });

        if (retryBtn) {
            retryBtn.addEventListener('click', () => {
                loadSalesData(activePeriod);
            });
        }

        setPeriodButtons(activePeriod);
        loadSalesData(activePeriod);
    });
})();
