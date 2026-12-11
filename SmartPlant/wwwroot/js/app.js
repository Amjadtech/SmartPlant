
﻿// US23 - En fælles timer styrer dashboardets automatiske opdatering.
// Komponenterne modtager data via smartplant:dashboard-refresh.

const app = Vue.createApp({

    data() {
        return {
            lastUpdated: null,
            refreshTimer: null,
            isRefreshing: false,

            cachedSettings: null,
            settingsFetchedAt: 0,
            settingsDirty: true,
            settingsRevision: 0,

            lastHistoryRefreshAt: 0,
            lastWateringRefreshAt: 0
        };
    },

    methods: {

        // ==========================================
        // US23 - Initialiser dashboard
        // ==========================================
        async initializeDashboard() {
            await this.refreshDashboard();
            this.startAutoRefresh();
        },

        // ==========================================
        // US23 - Fælles opdatering
        // ==========================================
        async refreshDashboard() {

            // Undgå samtidige opdateringsrunder
            if (this.isRefreshing) {
                return;
            }

            this.isRefreshing = true;

            try {
                const now = Date.now();

                // Planteindstillinger hentes kun,
                // når de er ændret eller for gamle.
                const fetchSettings =
                    this.settingsDirty ||
                    now - this.settingsFetchedAt >=
                        CONFIG.SETTINGS_REFRESH_INTERVAL;

                const settingsRevisionAtStart =
                    this.settingsRevision;

                // Hent alle relevante data.
                // Sensorerne deler ét API-svar.
                // Systemadvarslerne deler ét API-svar.
                const results = await Promise.allSettled([

                    // US20, US21, US22, US24
                    statusApi.getSystemStatus(),

                    // US07, US08
                    sensorApi.getLatestReadings(),

                    // US18 - Enhedsstatus
                    statusApi.getDeviceStatus(),

                    // US12, US17, US19
                    fetchSettings
                        ? settingsApi.getActiveSettings()
                        : Promise.resolve(this.cachedSettings)
                ]);

                const [
                    statusResult,
                    readingsResult,
                    deviceResult,
                    settingsResult
                ] = results;

                const statusError =
                    statusResult.status === "rejected";

                const readingsError =
                    readingsResult.status === "rejected";

                const deviceStatusError =
                    deviceResult.status === "rejected";

                const status = statusError
                    ? null
                    : statusResult.value;

                const readings = readingsError
                    ? null
                    : readingsResult.value;

                const deviceStatus = deviceStatusError
                    ? null
                    : deviceResult.value;

                // ==================================
                // Cache planteindstillinger
                // ==================================
                if (fetchSettings) {

                    if (
                        settingsResult.status === "fulfilled" &&
                        settingsRevisionAtStart ===
                            this.settingsRevision
                    ) {
                        this.cachedSettings =
                            settingsResult.value;

                        this.settingsFetchedAt = Date.now();

                        this.settingsDirty = false;

                    } else if (
                        settingsResult.status === "rejected"
                    ) {
                        this.settingsDirty = true;

                        console.warn(
                            "US23: Planteindstillinger kunne ikke hentes:",
                            settingsResult.reason
                        );
                    }
                }

                // ==================================
                // Opdater historikgrafer hvert 60. sekund
                // ==================================
                const refreshCharts =
                    this.lastHistoryRefreshAt === 0 ||
                    now - this.lastHistoryRefreshAt >=
                        CONFIG.HISTORY_REFRESH_INTERVAL;

                // ==================================
                // Opdater vandingshistorik hvert 15. sekund
                // ==================================
                const refreshWatering =
                    this.lastWateringRefreshAt === 0 ||
                    now - this.lastWateringRefreshAt >=
                        CONFIG.WATERING_HISTORY_REFRESH_INTERVAL;

                if (refreshCharts) {
                    this.lastHistoryRefreshAt = now;
                }

                if (refreshWatering) {
                    this.lastWateringRefreshAt = now;
                }

                // ==================================
                // Send fælles opdatering til komponenter
                // ==================================
                window.dispatchEvent(
                    new CustomEvent(
                        "smartplant:dashboard-refresh",
                        {
                            detail: {
                                status,
                                readings,
                                deviceStatus,
                                settings: this.cachedSettings,

                                statusError,
                                readingsError,
                                deviceStatusError,

                                refreshCharts,
                                refreshWatering
                            }
                        }
                    )
                );

                // ==================================
                // US23 - Sidst opdateret
                // ==================================
                const successful =
                    !statusError ||
                    !readingsError ||
                    !deviceStatusError;

                if (successful) {

                    const checkedAt = status?.checkedAt;

                    const parsed = checkedAt
                        ? new Date(checkedAt)
                        : null;

                    this.lastUpdated =
                        parsed &&
                        !Number.isNaN(parsed.getTime())
                            ? parsed
                            : new Date();
                }

            } catch (error) {

                console.error(
                    "US23: Dashboard kunne ikke opdateres:",
                    error
                );

            } finally {

                this.isRefreshing = false;
            }
        },

        // ==========================================
        // US23 - Start automatisk opdatering
        // ==========================================
        startAutoRefresh() {

            // Stop tidligere timer
            this.stopAutoRefresh();

            // Opdater hvert 5. sekund
            this.refreshTimer = setInterval(
                () => this.refreshDashboard(),
                CONFIG.DASHBOARD_REFRESH_INTERVAL
            );
        },

        // ==========================================
        // US23 - Stop automatisk opdatering
        // ==========================================
        stopAutoRefresh() {

            if (this.refreshTimer !== null) {

                clearInterval(this.refreshTimer);

                this.refreshTimer = null;
            }
        },

        // ==========================================
        // Opdater indstillinger ved planteændringer
        // ==========================================
        onPlantOrSettingsChanged() {

            this.settingsDirty = true;
            this.settingsRevision++;

            this.cachedSettings = null;
            this.settingsFetchedAt = 0;

            this.lastWateringRefreshAt = 0;

            this.refreshDashboard();
        },

        // ==========================================
        // US23 - Formatér tidspunkt på dansk
        // ==========================================
        formatDate(date) {

            if (!date) {
                return "Ikke opdateret endnu";
            }

            const value = new Date(date);

            if (Number.isNaN(value.getTime())) {
                return "Ikke opdateret endnu";
            }

            return value.toLocaleString("da-DK", {
                dateStyle: "short",
                timeStyle: "medium"
            });
        }
    },

    // ==========================================
    // Start Vue-dashboard
    // ==========================================
    mounted() {

        window.addEventListener(
            "smartplant:settings-updated",
            this.onPlantOrSettingsChanged
        );

        window.addEventListener(
            "smartplant:active-plant-changed",
            this.onPlantOrSettingsChanged
        );

        window.addEventListener(
            "smartplant:plants-changed",
            this.onPlantOrSettingsChanged
        );

        this.initializeDashboard();
    },

    // ==========================================
    // Ryd op, når dashboardet lukkes
    // ==========================================
    beforeUnmount() {

        this.stopAutoRefresh();

        window.removeEventListener(
            "smartplant:settings-updated",
            this.onPlantOrSettingsChanged
        );

        window.removeEventListener(
            "smartplant:active-plant-changed",
            this.onPlantOrSettingsChanged
        );

        window.removeEventListener(
            "smartplant:plants-changed",
            this.onPlantOrSettingsChanged
        );
    }
});

// ==========================================
// Registrer eksisterende Vue-komponenter
// ==========================================

app.component("soil-moisture", SoilMoisture);
app.component("light-level", LightLevel);
app.component("plant-search", PlantSearch);
app.component("plant-selection", PlantSelection);
app.component("soil-moisture-chart", SoilMoistureChart);
app.component("light-level-chart", LightLevelChart);
app.component("watering-history", WateringHistory);
app.component("manual-watering", ManualWatering);
app.component("plant-settings", PlantSettings);
app.component("grow-light-status", GrowLightStatus);
app.component("system-alerts", SystemAlerts);
app.component("water-tank-status", WaterTankStatus);

// ==========================================
// Start applikationen
// ==========================================

app.mount("#app");
