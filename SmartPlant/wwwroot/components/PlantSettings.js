
const PlantSettings = {

    template: `
        <section class="card p-3 h-100">

            <div class="d-flex justify-content-between
                        align-items-center mb-3">

                <h5 class="mb-0">Planteindstillinger</h5>

                <button
                    type="button"
                    class="btn btn-outline-success btn-sm"
                    :disabled="loading || saving"
                    @click="loadSettings"
                >
                    Opdater
                </button>

            </div>

            <p
                v-if="loading && !settings"
                class="text-muted"
            >
                Henter planteindstillinger...
            </p>

            <template v-if="settings">

                <p class="text-muted">
                    Vælg, hvor lav jordfugtigheden må være,
                    før automatisk vanding starter.
                </p>

                <label
                    for="moisture-threshold-input"
                    class="form-label"
                >
                    Minimum jordfugtighed (%)
                </label>

                <div class="input-group mb-2">

                    <input
                        id="moisture-threshold-input"
                        type="number"
                        min="0"
                        max="100"
                        step="0.1"
                        v-model="moistureThreshold"
                        @input="isEditing = true"
                        class="form-control"
                        :disabled="saving"
                    >

                    <span class="input-group-text">
                        %
                    </span>

                </div>

                <small class="text-muted">
                    Tilladte værdier: 0–100 %
                </small>

                <p class="mt-3 mb-3">
                    <strong>Nuværende grænse:</strong>
                    {{ settings.minSoilMoisturePercent }} %
                </p>

                <button
                    id="save-settings-button"
                    type="button"
                    class="btn btn-success w-100"
                    :disabled="saving || loading"
                    @click="saveMoistureThreshold"
                >
                    {{ saving ? "Gemmer..." : "Gem grænseværdi" }}
                </button>

            </template>

            <p
                v-if="message"
                id="plant-settings-message"
                role="status"
                aria-live="polite"
                class="mt-3 mb-0"
                :class="error
                    ? 'text-danger'
                    : 'text-success'"
            >
                {{ message }}
            </p>

        </section>
    `,

    data() {
        return {
            settings: null,
            moistureThreshold: "",

            loading: true,
            saving: false,

            error: false,
            message: "",

            // US23 - Beskyt brugerens indtastning
            isEditing: false
        };
    },

    methods: {

        // ==========================================
        // US12 + US17 + US23
        // Anvend planteindstillinger fra API
        // ==========================================
        applySettings(settings) {

            if (
                !settings ||
                !Number.isInteger(settings.plantId)
            ) {
                this.settings = null;
                this.moistureThreshold = "";

                this.isEditing = false;
                this.loading = false;

                return;
            }

            // Kontrollér om der er valgt en ny plante
            const plantChanged =
                this.settings?.plantId !== settings.plantId;

            // Opdater den aktuelle grænseværdi
            this.settings = settings;

            // Overskriv ikke inputfeltet,
            // mens brugeren skriver.
            if (
                plantChanged ||
                (!this.isEditing && !this.saving)
            ) {

                this.moistureThreshold = String(
                    settings.minSoilMoisturePercent
                );
            }

            if (plantChanged) {
                this.isEditing = false;
                this.message = "";
            }

            this.error = false;
            this.loading = false;
        },

        // ==========================================
        // US12 + US17 - Manuel hentning
        // ==========================================
        async loadSettings() {

            if (this.saving) {
                return;
            }

            this.loading = true;
            this.error = false;
            this.message = "";

            try {

                const settings =
                    await settingsApi.getActiveSettings();

                if (
                    !settings ||
                    !Number.isInteger(settings.plantId)
                ) {
                    throw new Error(
                        "Ingen aktiv plante er valgt."
                    );
                }

                // Manuel opdatering erstatter
                // også eventuelt ufærdigt input.
                this.isEditing = false;

                this.applySettings(settings);

            } catch (error) {

                this.settings = null;
                this.moistureThreshold = "";
                this.isEditing = false;

                this.error = true;

                this.message =
                    error.response?.status === 404
                        ? "Vælg først en aktiv plante."
                        : "Kunne ikke hente planteindstillinger.";

                console.error("US17:", error);

            } finally {

                this.loading = false;
            }
        },

        // ==========================================
        // US17 - Gem jordfugtighedsgrænse
        // ==========================================
        async saveMoistureThreshold() {

            if (this.saving || !this.settings) {
                return;
            }

            this.error = false;
            this.message = "";

            const input = String(
                this.moistureThreshold
            ).trim();

            if (input === "") {

                this.error = true;

                this.message =
                    "Indtast en jordfugtighedsgrænse.";

                return;
            }

            const threshold = Number(input);

            // Accepter kun værdier mellem 0 og 100
            if (
                !Number.isFinite(threshold) ||
                threshold < 0 ||
                threshold > 100
            ) {

                this.error = true;

                this.message =
                    "Grænsen skal være mellem 0 og 100 %.";

                return;
            }

            this.saving = true;

            try {

                // Gem den nye grænse i C# API
                const updatedSettings =
                    await settingsApi.updateMoistureThreshold(
                        threshold
                    );

                // Opdater værdierne i komponenten
                this.settings = updatedSettings;

                this.moistureThreshold = String(
                    updatedSettings.minSoilMoisturePercent
                );

                this.isEditing = false;

                this.message =
                    "Grænseværdien er gemt!";

                // ==================================
                // US23 - Fortæl app.js at
                // indstillingerne er ændret
                // ==================================
                window.dispatchEvent(
                    new Event(
                        "smartplant:settings-updated"
                    )
                );

            } catch (error) {

                this.error = true;

                this.message =
                    error.response?.data?.message ??
                    error.message ??
                    "Kunne ikke gemme grænseværdien.";

                console.error("US17:", error);

            } finally {

                this.saving = false;
            }
        },

        // ==========================================
        // US23 - Modtag fælles dashboardopdatering
        // ==========================================
        onDashboardRefresh(event) {

            const detail = event.detail || {};

            // Undgå at ændre formularen,
            // mens en gemning er i gang.
            if (this.saving) {
                return;
            }

            const settings = detail.settings;

            if (
                settings &&
                Number.isInteger(settings.plantId)
            ) {

                // app.js har allerede hentet
                // eller genbrugt indstillingerne.
                this.applySettings(settings);

            } else if (!this.settings) {

                this.loading = false;
                this.error = true;

                this.message =
                    "Vælg først en aktiv plante, eller kontrollér API-forbindelsen.";
            }
        },

        // ==========================================
        // US11 + US23 - Aktiv plante ændres
        // ==========================================
        onActivePlantChanged() {

            // Fjern den tidligere plantes værdier
            this.settings = null;
            this.moistureThreshold = "";

            this.isEditing = false;

            this.error = false;
            this.message = "";

            this.loading = true;

            // app.js henter nye indstillinger
            // via den fælles opdatering.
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

        window.addEventListener(
            "smartplant:active-plant-changed",
            this.onActivePlantChanged
        );

        // Første indstillinger kommer fra app.js.
    },

    // ==========================================
    // US23 - Fjern event-lyttere
    // ==========================================
    beforeUnmount() {

        window.removeEventListener(
            "smartplant:dashboard-refresh",
            this.onDashboardRefresh
        );

        window.removeEventListener(
            "smartplant:active-plant-changed",
            this.onActivePlantChanged
        );
    }
};
