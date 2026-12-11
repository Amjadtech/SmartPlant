
const LightLevel = {

    template: `
        <section class="card p-3 h-100">

            <h5>Lysniveau</h5>

            <h2 id="light-level-value">
                {{ formattedLightLevel }}
            </h2>

            <small
                id="light-level-status"
                class="fw-semibold"
            >
                {{ lightStatus }}
            </small>

            <small
                id="light-level-timestamp"
                class="text-muted d-block mt-2"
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
            lightLevel: null,
            recordedAt: null,
            lightStatus: "Ukendt",
            loading: true,
            error: null
        };
    },

    computed: {

        formattedLightLevel() {

            if (this.lightLevel === null) {
                return "— lux";
            }

            return (
                this.lightLevel.toLocaleString("da-DK", {
                    maximumFractionDigits: 1
                }) + " lux"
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
        // US08 - Modtag og validér lysmåling
        // ==========================================
        applyReadings(readings) {

            const value = readings.lightLevelLux;

            this.lightLevel =
                typeof value === "number" &&
                Number.isFinite(value) &&
                value >= 0
                    ? value
                    : null;

            this.recordedAt =
                readings.lightLevelRecordedAt ?? null;

            this.error = null;
            this.loading = false;
        },

        // ==========================================
        // US19 - Vurder lysniveau ud fra plantekrav
        // ==========================================
        applyLightSettings(settings) {

            if (this.lightLevel === null) {
                this.lightStatus = "Ingen lysmåling";
                return;
            }

            const min = settings?.minLightLevelLux;
            const max = settings?.maxLightLevelLux;

            if (
                !Number.isFinite(min) ||
                !Number.isFinite(max) ||
                min < 0 ||
                max <= min
            ) {
                this.lightStatus =
                    "Afventer plantens lysgrænser";

                return;
            }

            if (this.lightLevel < min) {

                this.lightStatus =
                    "Lavt lysniveau";

            } else if (this.lightLevel > max) {

                this.lightStatus =
                    "Højt lysniveau";

            } else {

                this.lightStatus =
                    "Passende lysniveau";
            }
        },

        // ==========================================
        // US08 - Bevar eksisterende hentemetode
        // ==========================================
        async loadLightLevel() {

            this.loading = true;
            this.error = null;
            this.lightStatus = "Ukendt";

            try {

                const readings =
                    await sensorApi.getLatestReadings();

                if (
                    !readings ||
                    typeof readings !== "object"
                ) {
                    throw new Error(
                        "Ugyldigt sensorsvar."
                    );
                }

                this.applyReadings(readings);

                await this.evaluateLightLevel();

            } catch (error) {

                this.lightLevel = null;
                this.recordedAt = null;
                this.lightStatus = "Ukendt";

                this.error =
                    "Kunne ikke hente lysmåling.";

                console.error("US08:", error);

            } finally {

                this.loading = false;
            }
        },

        // ==========================================
        // US19 - Bevar eksisterende vurderingsmetode
        // ==========================================
        async evaluateLightLevel() {

            if (this.lightLevel === null) {

                this.lightStatus =
                    "Ingen lysmåling";

                return;
            }

            try {

                const settings =
                    await settingsApi.getActiveSettings();

                this.applyLightSettings(settings);

            } catch (error) {

                this.lightStatus =
                    "Afventer planteindstillinger";

                console.warn(
                    "Lysgrænser er ikke tilgængelige:",
                    error
                );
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

                this.lightLevel = null;
                this.recordedAt = null;
                this.lightStatus = "Ukendt";

                this.error =
                    "Kunne ikke hente lysmåling.";

                this.loading = false;

                return;
            }

            // Brug samme sensordata som SoilMoisture.js
            this.applyReadings(detail.readings);

            // Brug planteindstillinger fra app.js.
            // Undgå endnu et API-kald.
            this.applyLightSettings(detail.settings);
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

        // Første opdatering kommer fra app.js.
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
