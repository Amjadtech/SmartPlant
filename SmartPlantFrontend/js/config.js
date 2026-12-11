
const CONFIG = {
    API_BASE_URL: "https://localhost:7246/api",

    // ==========================================
    // US23 - Automatisk opdatering
    // ==========================================

    // Opdater dashboardet hvert 5. sekund
    DASHBOARD_REFRESH_INTERVAL: 5000,

    // Opdater historikgrafer hvert 60. sekund
    HISTORY_REFRESH_INTERVAL: 60000,

    // Opdater vandingshistorik hvert 15. sekund
    WATERING_HISTORY_REFRESH_INTERVAL: 15000,

    // Opdater planteindstillinger hvert 60. sekund
    SETTINGS_REFRESH_INTERVAL: 60000,

    // US16 - Kontroller manuel vandingsstatus
    WATERING_STATUS_INTERVAL: 2000,

    // Maksimal ventetid for API-requests
    REQUEST_TIMEOUT: 15000
};
