
const GrowLightStatus = {

    template: `
        <section class="card p-3 h-100">

            <h5>Vækstlys</h5>

            <h3
                id="grow-light-status"
                :class="{
                    'text-success': isGrowLightOn === true,
                    'text-secondary': isGrowLightOn === false
                }"
            >
                {{ statusText }}
            </h3>

            <p class="text-muted small mb-0">
                {{ message }}
            </p>

        </section>
    `,

    data() {
        return {
            isGrowLightOn: null,
            message: "Afventer enhedsstatus..."
        };
    },

    computed: {

        // US18 - Vis vækstlysets aktuelle status
        statusText() {

            if (this.isGrowLightOn === true) {
                return "Tændt";
            }

            if (this.isGrowLightOn === false) {
                return "Slukket";
            }

            return "Ukendt";
        }
    },

    methods: {

        // ==========================================
        // US18 - Kontrollér enhedsstatus
        // ==========================================
        applyDeviceStatus(status) {

            if (!status || !status.updatedAt) {

                this.isGrowLightOn = null;

                this.message =
                    "Ingen enhedsstatus modtaget.";

                return;
            }

            const timestamp =
                new Date(status.updatedAt).getTime();

            const age = Date.now() - timestamp;

            // En gammel status må ikke vises som aktuel
            if (
                !Number.isFinite(timestamp) ||
                age < -30000 ||
                age > 30000
            ) {

                this.isGrowLightOn = null;

                this.message =
                    "Enhedsstatus er ikke opdateret.";

                return;
            }

            // Kontrollér at status er true eller false
            if (
                typeof status.isGrowLightOn !== "boolean"
            ) {

                this.isGrowLightOn = null;

                this.message =
                    "Kunne ikke hente enhedsstatus.";

                return;
            }

            // Opdater vækstlysets status
            this.isGrowLightOn = status.isGrowLightOn;

            this.message = status.isGrowLightOn
                ? "Vækstlyset er aktivt."
                : "Vækstlyset er slukket.";
        },

        // ==========================================
        // US18 - Bevar eksisterende hentemetode
        // ==========================================
        async loadGrowLightStatus() {

            try {

                const status =
                    await statusApi.getDeviceStatus();

                this.applyDeviceStatus(status);

            } catch (error) {

                this.isGrowLightOn = null;

                this.message =
                    "Kunne ikke hente enhedsstatus.";

                console.error("US18:", error);
            }
        },

        // ==========================================
        // US23 - Modtag fælles dashboardopdatering
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // Fejl ved hentning af enhedsstatus
            if (detail.deviceStatusError === true) {

                this.isGrowLightOn = null;

                this.message =
                    "Kunne ikke hente enhedsstatus.";

                return;
            }

            // Brug enhedsstatus fra app.js
            // uden at sende endnu et API-kald.
            this.applyDeviceStatus(
                detail.deviceStatus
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
    // US23 - Ryd op
    // ==========================================
    beforeUnmount() {

        window.removeEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );
    }
};
