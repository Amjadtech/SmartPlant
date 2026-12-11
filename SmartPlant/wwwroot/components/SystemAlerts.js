
const SystemAlerts = {

    template: `
        <section class="card p-3 h-100">

            <h5 class="mb-3">Systemadvarsler</h5>

            <!-- ==================================
                 US20 - Lav jordfugtighed
                 ================================== -->
            <div
                id="soil-moisture-alert"
                v-show="
                    soilCritical === true &&
                    sensorConnectionLost !== true
                "
                class="alert alert-warning"
                role="alert"
            >
                <strong>
                    Advarsel: Lav jordfugtighed!
                </strong>

                <p class="mb-0 mt-2">
                    Jordfugtigheden er under minimumsgrænsen
                    for den aktive plante.
                </p>
            </div>

            <!-- ==================================
                 US21 - Mistet sensorforbindelse
                 ================================== -->
            <div
                id="sensor-connection-alert"
                v-show="sensorConnectionLost === true"
                class="alert alert-danger"
                role="alert"
            >
                <strong>
                    Advarsel: Sensorforbindelsen er mistet!
                </strong>

                <p class="mb-0 mt-2">
                    SmartPlant har ikke modtaget nye
                    sensormålinger inden for den forventede tid.
                    Kontrollér Raspberry Pi og sensorforbindelsen.
                </p>
            </div>

            <!-- ==================================
                 US22 - Plante-API utilgængeligt
                 ================================== -->
            <div
                id="plant-api-alert"
                v-show="plantApiAvailable === false"
                class="alert alert-danger"
                role="alert"
            >
                <strong>
                    Advarsel: Plante-API'et er utilgængeligt!
                </strong>

                <p class="mb-0 mt-2">
                    SmartPlant kan ikke kontakte Perenual.
                    Plantesøgning og hentning af planteoplysninger
                    kan være utilgængelige.
                </p>
            </div>

            <!-- ==================================
                 US24 - Tom vandbeholder
                 ================================== -->
            <div
                id="water-tank-alert"
                v-show="waterTankEmpty === true"
                class="alert alert-danger"
                role="alert"
            >
                <strong>
                    Advarsel: Vandbeholderen kræver kontrol!
                </strong>

                <p class="mb-0 mt-2">
                    Vandbeholderen er tom, eller sensoren
                    kan ikke aflæses.

                    Kontrollér vandbeholderen og fyld vand på,
                    hvis den er tom.

                    Vanding er blokeret, indtil systemet
                    registrerer en sikker vandbeholder.
                </p>
            </div>

            <!-- ==================================
                 Fejl ved hentning af systemstatus
                 ================================== -->
            <p
                v-if="error"
                class="text-danger mb-0"
                role="alert"
            >
                {{ error }}
            </p>

            <p
                v-else-if="loading && !alerts"
                class="text-muted mb-0"
            >
                Henter systemstatus...
            </p>

            <!-- ==================================
                 US20 - Normal jordfugtighed
                 ================================== -->
            <p
                v-else-if="
                    soilCritical === false &&
                    sensorConnectionLost === false
                "
                id="soil-moisture-ok"
                class="text-success mb-0"
            >
                Ingen advarsel om lav jordfugtighed.
            </p>

            <p
                v-else-if="
                    soilCritical === null &&
                    sensorConnectionLost !== true
                "
                class="text-muted mb-0"
            >
                Jordfugtigheden kan ikke vurderes endnu.
            </p>

            <!-- ==================================
                 US24 - Ukendt vandbeholderstatus
                 ================================== -->
            <p
                v-if="
                    waterTankEmpty === null &&
                    alerts !== null &&
                    !error
                "
                id="water-tank-unknown"
                class="text-muted mb-0 mt-2"
            >
                Vandbeholderstatus er ukendt eller ikke opdateret.
            </p>

        </section>
    `,

    data() {
        return {

            alerts: null,

            // US20 - Jordfugtighed
            soilCritical: null,

            // US21 - Sensorforbindelse
            sensorConnectionLost: null,

            // US22 - Perenual
            plantApiAvailable: null,

            // US24 - Vandbeholder
            waterTankEmpty: null,

            loading: true,
            error: null
        };
    },

    methods: {

        // ==========================================
        // US20 + US21 + US22 + US24
        // Opdater komponentens statusværdier
        // ==========================================
        updateAlerts() {

            const moisture =
                this.alerts?.isSoilMoistureCritical;

            this.soilCritical =
                typeof moisture === "boolean"
                    ? moisture
                    : null;

            const sensor =
                this.alerts?.isSensorConnectionLost;

            this.sensorConnectionLost =
                typeof sensor === "boolean"
                    ? sensor
                    : null;

            const plantApi =
                this.alerts?.isPlantApiAvailable;

            this.plantApiAvailable =
                typeof plantApi === "boolean"
                    ? plantApi
                    : null;

            const tank =
                this.alerts?.isWaterTankEmpty;

            this.waterTankEmpty =
                typeof tank === "boolean"
                    ? tank
                    : null;
        },

        // ==========================================
        // Bevar eksisterende hentemetode
        // ==========================================
        async loadAlerts() {

            if (this.loading && this.alerts !== null) {
                return;
            }

            this.loading = true;
            this.error = null;

            try {

                const status =
                    await statusApi.getSystemStatus();

                if (
                    !status ||
                    typeof status !== "object"
                ) {
                    throw new Error(
                        "Ugyldigt systemstatus-svar."
                    );
                }

                this.alerts = status;

                this.updateAlerts();

            } catch (error) {

                this.clearAlerts();

                this.error =
                    "Kunne ikke hente systemadvarsler.";

                console.error(
                    "SystemAlerts:",
                    error
                );

            } finally {

                this.loading = false;
            }
        },

        // ==========================================
        // Nulstil status ved API-fejl
        // ==========================================
        clearAlerts() {

            this.alerts = null;

            this.soilCritical = null;
            this.sensorConnectionLost = null;
            this.plantApiAvailable = null;
            this.waterTankEmpty = null;
        },

        // ==========================================
        // US23 - Modtag fælles dashboardopdatering
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // app.js har allerede hentet
            // systemstatus fra C# API'et.
            if (
                detail.statusError === true ||
                !detail.status ||
                typeof detail.status !== "object"
            ) {

                this.clearAlerts();

                this.error =
                    "Kunne ikke hente systemadvarsler.";

                this.loading = false;

                return;
            }

            // Brug samme API-svar som app.js
            this.alerts = detail.status;

            this.error = null;

            // Opdater alle fire systemadvarsler
            this.updateAlerts();

            this.loading = false;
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

        // Første status kommer fra app.js.
        // Ingen separat API-request ved opstart.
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
