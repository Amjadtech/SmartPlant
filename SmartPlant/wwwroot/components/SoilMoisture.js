
const SoilMoisture = {

    template: `
        <section class="card p-3 h-100">

            <h5>Jordfugtighed</h5>

            <h2 id="soil-moisture-value">
                {{ formattedMoisture }}
            </h2>

            <small
                id="soil-moisture-timestamp"
                class="text-muted"
            >
                {{ formattedTimestamp }}
            </small>

            <p
                v-if="error"
                class="text-danger small mt-2 mb-0"
                role="alert"
            >
                {{ error }}
            </p>

        </section>
    `,

    data() {
        return {
            soilMoisture: null,
            recordedAt: null,
            loading: true,
            error: null
        };
    },

    computed: {

        formattedMoisture() {
            if (this.soilMoisture === null) {
                return "— %";
            }

            return (
                this.soilMoisture.toLocaleString("da-DK", {
                    maximumFractionDigits: 1
                }) + " %"
            );
        },

        formattedTimestamp() {
            if (this.loading) {
                return "Henter måling...";
            }

            if (!this.recordedAt) {
                return "Ingen måling";
            }

            const date = new Date(this.recordedAt);

            if (Number.isNaN(date.getTime())) {
                return "Ukendt tidspunkt";
            }

            return (
                "Målt: " +
                date.toLocaleString("da-DK")
            );
        }
    },

    methods: {

        // ==========================================
        // US07 - Modtag og validér jordfugtighed
        // ==========================================
        applyReadings(readings) {

            const value = readings.soilMoisturePercent;

            this.soilMoisture =
                typeof value === "number" &&
                Number.isFinite(value) &&
                value >= 0 &&
                value <= 100
                    ? value
                    : null;

            this.recordedAt =
                readings.soilMoistureRecordedAt ?? null;

            this.error = null;
            this.loading = false;
        },

        // ==========================================
        // US07 - Bevar eksisterende hentemetode
        // ==========================================
        async loadSoilMoisture() {

            this.loading = true;
            this.error = null;

            try {
                const readings =
                    await sensorApi.getLatestReadings();

                if (!readings || typeof readings !== "object") {
                    throw new Error("Ugyldigt sensorsvar.");
                }

                this.applyReadings(readings);

            } catch (error) {

                this.soilMoisture = null;
                this.recordedAt = null;

                this.error =
                    "Kunne ikke hente jordfugtighed.";

                console.error("US07:", error);

            } finally {
                this.loading = false;
            }
        },

        // ==========================================
        // US23 - Modtag fælles dashboardopdatering
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            if (
                detail.readingsError ||
                !detail.readings ||
                typeof detail.readings !== "object"
            ) {
                this.soilMoisture = null;
                this.recordedAt = null;

                this.error =
                    "Kunne ikke hente jordfugtighed.";

                this.loading = false;

                return;
            }

            this.applyReadings(detail.readings);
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

        // Første måling kommer fra app.js,
        // når dashboardet initialiseres.
    },

    // ==========================================
    // US23 - Fjern event-lytter
    // ==========================================
    beforeUnmount() {

        window.removeEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );
    }
};
