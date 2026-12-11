
const WateringHistory = {

    template: `
        <section class="card p-3 h-100">

            <div class="d-flex justify-content-between
                        align-items-center mb-3">

                <h5 class="mb-0">Vandingshistorik</h5>

                <button
                    id="watering-history-refresh"
                    type="button"
                    class="btn btn-outline-success btn-sm"
                    :disabled="loading"
                    @click="loadWateringHistory"
                >
                    Opdater
                </button>

            </div>

            <p
                v-if="loading && events.length === 0"
                id="watering-history-loading"
                class="text-muted"
            >
                Henter vandingshistorik...
            </p>

            <p
                v-if="error"
                id="watering-history-error"
                class="text-danger"
                role="alert"
            >
                {{ error }}
            </p>

            <div id="watering-history">

                <p
                    v-if="!loading && !error && !plantId"
                    class="text-muted"
                >
                    Vælg en aktiv plante for at se vandinger.
                </p>

                <p
                    v-else-if="!loading && !error &&
                               events.length === 0"
                    id="watering-history-empty"
                    class="text-muted"
                >
                    Ingen registrerede vandinger.
                </p>

                <!-- Vis kun de seneste 4 eller alle vandinger -->
                <div
                    v-for="event in visibleEvents"
                    :key="event.id"
                    class="border rounded p-3 mb-2"
                    data-watering-event
                >

                    <div class="d-flex justify-content-between
                                align-items-center flex-wrap gap-2">

                        <strong>
                            {{ formatDate(event.wateredAt) }}
                        </strong>

                        <span
                            class="badge"
                            :class="isAutomatic(event)
                                ? 'bg-success'
                                : 'bg-secondary'"
                        >
                            {{ formatType(event.wateringType) }}
                        </span>

                    </div>

                    <div class="small text-muted mt-2">
                        Varighed:
                        {{ event.durationSeconds }} sekunder
                    </div>

                </div>

                <!-- Vis alle / Vis færre -->
                <div
                    v-if="events.length > 4"
                    class="text-center mt-3"
                >

                    <button
                        id="watering-history-toggle"
                        type="button"
                        class="btn btn-outline-success"
                        @click="showAll = !showAll"
                    >
                        {{ showAll
                            ? "Vis færre vandinger ▲"
                            : "Vis alle vandinger (" +
                              events.length + ") ▼"
                        }}
                    </button>

                </div>

            </div>

        </section>
    `,

    data() {
        return {
            plantId: null,
            events: [],
            loading: false,
            error: null,

            // US15 - Vis de seneste 4 som standard
            showAll: false
        };
    },

    computed: {

        // US15 - Bestem hvilke vandinger der vises
        visibleEvents() {

            if (this.showAll) {
                return this.events;
            }

            return this.events.slice(0, 4);
        }
    },

    methods: {

        // ==========================================
        // US15 - Hent vandingshistorik fra API
        // ==========================================
        async loadWateringHistory() {

            // Undgå samtidige API-kald
            if (this.loading) {
                return;
            }

            this.loading = true;
            this.error = null;

            try {

                // US11 - Find den aktive plante
                const plant =
                    await plantApi.getActivePlant();

                const nextPlantId =
                    plant?.id ?? null;

                // Nulstil visning ved planteskift
                if (this.plantId !== nextPlantId) {
                    this.showAll = false;
                }

                this.plantId = nextPlantId;

                if (!this.plantId) {
                    this.events = [];
                    return;
                }

                // US15 - Hent registrerede vandinger
                const response =
                    await wateringApi.getWateringHistory(
                        this.plantId
                    );

                if (!Array.isArray(response)) {
                    throw new Error(
                        "Ugyldigt API-svar."
                    );
                }

                // Vis nyeste vanding først
                this.events = response
                    .filter(event =>
                        event.id != null &&
                        event.wateredAt &&
                        !Number.isNaN(
                            new Date(
                                event.wateredAt
                            ).getTime()
                        )
                    )
                    .sort((a, b) =>
                        new Date(b.wateredAt) -
                        new Date(a.wateredAt)
                    );

            } catch (error) {

                this.events = [];

                this.error =
                    "Kunne ikke hente vandingshistorik.";

                console.error("US15:", error);

            } finally {

                this.loading = false;
            }
        },

        // ==========================================
        // US23 - Fælles opdatering fra app.js
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // app.js bestemmer, hvornår
            // vandingshistorikken opdateres.
            if (detail.refreshWatering === true) {
                this.loadWateringHistory();
            }
        },

        // ==========================================
        // US15 - Formatér dato
        // ==========================================
        formatDate(value) {

            const date = new Date(value);

            return date.toLocaleString("da-DK", {
                day: "2-digit",
                month: "2-digit",
                year: "numeric",
                hour: "2-digit",
                minute: "2-digit",
                second: "2-digit"
            });
        },

        // ==========================================
        // US15 - Kontrollér vandingstype
        // ==========================================
        isAutomatic(event) {

            return (
                event.wateringType === "Automatic" ||
                event.wateringType === 0
            );
        },

        formatType(type) {

            return type === "Automatic" || type === 0
                ? "Automatisk"
                : "Manuel";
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

        // Opdater også efter en vanding
        window.addEventListener(
            "smartplant:watering-updated",
            this.loadWateringHistory
        );

        // Opdater ved skift af aktiv plante
        window.addEventListener(
            "smartplant:active-plant-changed",
            this.loadWateringHistory
        );
    },

    // ==========================================
    // US23 - Ryd op
    // ==========================================
    beforeUnmount() {

        window.removeEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );

        window.removeEventListener(
            "smartplant:watering-updated",
            this.loadWateringHistory
        );

        window.removeEventListener(
            "smartplant:active-plant-changed",
            this.loadWateringHistory
        );
    }
};
