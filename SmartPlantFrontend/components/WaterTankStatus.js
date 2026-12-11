
const WaterTankStatus = {

    template: `
        <section class="card p-3 h-100">

            <h5>Vandbeholder</h5>

            <p
                id="water-tank-status"
                class="mb-0 fw-semibold"
                :class="{
                    'text-success': isWaterTankEmpty === false,
                    'text-danger': isWaterTankEmpty === true,
                    'text-muted': isWaterTankEmpty === null
                }"
            >
                {{ statusText }}
            </p>

            <small
                v-if="isWaterTankEmpty === true"
                class="text-danger d-block mt-2"
            >
                Vanding er blokeret.
                Kontrollér vandbeholderen.
            </small>

            <small
                v-else-if="isWaterTankEmpty === null"
                class="text-muted d-block mt-2"
            >
                Afventer en gyldig status fra systemet.
            </small>

        </section>
    `,

    data() {
        return {
            isWaterTankEmpty: null
        };
    },

    computed: {

        // ==========================================
        // US24 - Vis vandbeholderens status
        // ==========================================
        statusText() {

            if (this.isWaterTankEmpty === true) {
                return "Tom eller kræver kontrol";
            }

            if (this.isWaterTankEmpty === false) {
                return "Vand registreret";
            }

            return "Status: Ukendt eller ikke opdateret";
        }
    },

    methods: {

        // ==========================================
        // US24 - Behandl vandbeholderstatus
        // ==========================================
        loadWaterTankStatus(status) {

            const value = status?.isWaterTankEmpty;

            // Kun true eller false er gyldige
            this.isWaterTankEmpty =
                typeof value === "boolean"
                    ? value
                    : null;
        },

        // ==========================================
        // US23 - Modtag fælles dashboardopdatering
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // Hvis systemstatus ikke kan hentes,
            // skal status vises som ukendt.
            if (
                detail.statusError === true ||
                !detail.status
            ) {

                this.isWaterTankEmpty = null;

                return;
            }

            // Brug samme systemstatus som
            // SystemAlerts.js og app.js.
            this.loadWaterTankStatus(
                detail.status
            );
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
