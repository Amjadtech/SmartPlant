
const SoilMoistureChart = {

    template: `
        <section class="card p-3 h-100">

            <h5>Jordfugtighed – historik</h5>

            <form
                class="row g-2 align-items-end mt-1 mb-3"
                @submit.prevent="loadMoistureHistory"
            >
                <div class="col-5">
                    <label
                        for="soil-history-from"
                        class="form-label small"
                    >
                        Fra
                    </label>

                    <input
                        id="soil-history-from"
                        type="date"
                        class="form-control form-control-sm"
                        v-model="fromDate"
                        required
                    >
                </div>

                <div class="col-5">
                    <label
                        for="soil-history-to"
                        class="form-label small"
                    >
                        Til
                    </label>

                    <input
                        id="soil-history-to"
                        type="date"
                        class="form-control form-control-sm"
                        v-model="toDate"
                        required
                    >
                </div>

                <div class="col-2">
                    <button
                        id="soil-history-load"
                        type="submit"
                        class="btn btn-success btn-sm w-100"
                        :disabled="loading"
                    >
                        Vis
                    </button>
                </div>
            </form>

            <p
                v-if="loading"
                id="soil-history-loading"
                class="text-muted"
            >
                Henter målinger...
            </p>

            <p
                v-if="error"
                id="soil-history-error"
                class="text-danger"
                role="alert"
            >
                {{ error }}
            </p>

            <p
                v-if="!loading && !error && readings.length === 0"
                id="soil-moisture-no-data"
                class="text-muted"
            >
                Ingen historiske jordfugtighedsmålinger
                i den valgte periode.
            </p>

            <div
                v-show="!error && readings.length > 0"
                style="position: relative; height: 280px;"
            >
                <canvas
                    id="soil-moisture-chart"
                    ref="chartCanvas"
                    role="img"
                    aria-label="Graf over jordfugtighed med tidsakse"
                ></canvas>
            </div>

        </section>
    `,

    data() {
        const today = new Date();
        const sevenDaysAgo = new Date(today);

        sevenDaysAgo.setDate(today.getDate() - 7);

        const formatDate = (date) => {
            const year = date.getFullYear();

            const month = String(date.getMonth() + 1)
                .padStart(2, "0");

            const day = String(date.getDate())
                .padStart(2, "0");

            return `${year}-${month}-${day}`;
        };

        return {
            readings: [],
            chart: null,
            loading: false,
            error: null,

            fromDate: formatDate(sevenDaysAgo),
            toDate: formatDate(today)
        };
    },

    methods: {

        // ==========================================
        // US13 - Hent historiske jordfugtighedsmålinger
        // ==========================================
        async loadMoistureHistory() {

            // US23 - Undgå samtidige API-kald
            if (this.loading) {
                return;
            }

            this.loading = true;
            this.error = null;

            try {
                const from = new Date(
                    `${this.fromDate}T00:00:00`
                );

                const to = new Date(
                    `${this.toDate}T23:59:59.999`
                );

                // Kontrollér valgt datoperiode
                if (
                    Number.isNaN(from.getTime()) ||
                    Number.isNaN(to.getTime()) ||
                    from > to
                ) {
                    throw new Error(
                        "Vælg en gyldig datoperiode."
                    );
                }

                // Hent historiske data fra C# API
                const response = await sensorApi.getHistory(
                    "SoilMoisture",
                    from.toISOString(),
                    to.toISOString()
                );

                if (!Array.isArray(response)) {
                    throw new Error(
                        "API'et returnerede ugyldige historikdata."
                    );
                }

                // ==================================
                // US13 - Validér og sortér målinger
                // ==================================
                this.readings = response
                    .filter(item => {

                        const value = item.value;

                        const date = new Date(
                            item.recordedAt
                        );

                        return (
                            typeof value === "number" &&
                            Number.isFinite(value) &&
                            value >= 0 &&
                            value <= 100 &&
                            !Number.isNaN(date.getTime())
                        );
                    })
                    .sort((a, b) =>
                        new Date(a.recordedAt) -
                        new Date(b.recordedAt)
                    );

                // Sørg for, at canvas er opdateret
                // inden grafen tegnes.
                this.loading = false;

                await this.$nextTick();

                this.renderChart();

            } catch (error) {

                this.readings = [];

                this.destroyChart();

                this.error =
                    error.message?.includes("datoperiode")
                        ? error.message
                        : "Kunne ikke hente jordfugtighedshistorik.";

                console.error("US13:", error);

            } finally {

                this.loading = false;
            }
        },

        // ==========================================
        // US13 - Tegn graf med Chart.js
        // ==========================================
        renderChart() {

            // Fjern den gamle graf før en ny tegnes
            this.destroyChart();

            if (this.readings.length === 0) {
                return;
            }

            if (typeof Chart === "undefined") {
                throw new Error(
                    "Chart.js er ikke indlæst."
                );
            }

            const canvas = this.$refs.chartCanvas;

            if (!canvas) {
                return;
            }

            const labels = this.readings.map(reading =>
                new Date(reading.recordedAt)
                    .toLocaleString("da-DK", {
                        day: "2-digit",
                        month: "2-digit",
                        hour: "2-digit",
                        minute: "2-digit"
                    })
            );

            const values = this.readings.map(
                reading => reading.value
            );

            this.chart = Vue.markRaw(
                new Chart(canvas, {

                    type: "line",

                    data: {
                        labels: labels,

                        datasets: [{
                            label: "Jordfugtighed (%)",
                            data: values,

                            borderColor: "#41865a",

                            backgroundColor:
                                "rgba(65, 134, 90, 0.12)",

                            borderWidth: 2,
                            tension: 0.2,
                            pointRadius: 3,
                            fill: true
                        }]
                    },

                    options: {
                        responsive: true,
                        maintainAspectRatio: false,

                        plugins: {
                            legend: {
                                display: true
                            }
                        },

                        scales: {
                            x: {
                                title: {
                                    display: true,
                                    text: "Tidspunkt"
                                },

                                ticks: {
                                    maxTicksLimit: 7
                                }
                            },

                            y: {
                                min: 0,
                                max: 100,

                                title: {
                                    display: true,
                                    text: "Jordfugtighed (%)"
                                }
                            }
                        }
                    }
                })
            );
        },

        // ==========================================
        // Fjern gammel Chart.js-graf
        // ==========================================
        destroyChart() {

            if (this.chart) {

                this.chart.destroy();

                this.chart = null;
            }
        },

        // ==========================================
        // US23 - Modtag fælles opdatering fra app.js
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // app.js bestemmer, hvornår grafer
            // skal opdateres (hvert 60. sekund).
            if (detail.refreshCharts === true) {

                this.loadMoistureHistory();
            }
        }
    },

    // ==========================================
    // US23 - Tilmeld fælles opdatering
    // ==========================================
    mounted() {

        window.addEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );

        // Første hentning sker via app.js.
        // Dermed undgår vi et ekstra API-kald.
    },

    // ==========================================
    // US23 - Ryd op
    // ==========================================
    beforeUnmount() {

        window.removeEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );

        this.destroyChart();
    }
};
