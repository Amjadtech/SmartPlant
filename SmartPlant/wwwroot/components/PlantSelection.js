const PlantSelection = {
  template: `
        <section class="card p-3 h-100">
            <h5>Aktiv plante</h5>

            <h3 id="active-plant-name">
                {{ activePlant?.name || "Ingen plante valgt" }}
            </h3>

            <div v-if="activePlant" class="mt-2">
                <p class="mb-1">
                    <strong>Vandingsbehov:</strong>
                    {{ activePlant.wateringNeeds }}
                </p>

                <p class="mb-1">
                    <strong>Lysbehov:</strong>
                    {{ activePlant.lightNeeds }}
                </p>

                <p v-if="activePlant.careDescription"
                   class="small mt-2">
                    {{ activePlant.careDescription }}
                </p>
            </div>

            <hr>

            <h6>Mine planter</h6>

            <p v-if="loading">Henter planter...</p>

            <p v-else-if="plants.length === 0"
               class="text-muted">
                Ingen gemte planter.
            </p>

            <div id="plant-list">
                <div v-for="plant in plants"
                     :key="plant.id"
                     class="border rounded p-2 mb-2">

                    <div class="d-flex justify-content-between
                                align-items-center gap-2">

                        <span>{{ plant.name }}</span>

                        <span v-if="plant.id === activePlant?.id"
                              class="text-success fw-bold">
                            Aktiv
                        </span>

                        <button
                            v-else
                            type="button"
                            class="btn btn-success btn-sm"
                            :disabled="saving"
                            @click="selectPlant(plant.id)">
                            Vælg
                        </button>
                    </div>
                </div>
            </div>

            <p v-if="error"
               class="text-danger mt-2"
               role="alert">
                {{ error }}
            </p>
        </section>
    `,

  data() {
    return {
      plants: [],
      activePlant: null,
      loading: false,
      saving: false,
      error: null,
    };
  },

  methods: {
    // ==========================================
    // US10 - Hent gemte planter
    // ==========================================
    async loadPlants() {
      const result = await plantApi.getAllPlants();

      this.plants = Array.isArray(result) ? result : [];
    },

    // ==========================================
    // US11 - Hent aktiv plante
    // ==========================================
    async loadActivePlant() {
      this.activePlant = await plantApi.getActivePlant();
    },

    // ==========================================
    // US10 + US11 - Opdater planteliste
    // ==========================================
    async refreshPlants() {
      this.loading = true;
      this.error = null;

      try {
        await this.loadPlants();
        await this.loadActivePlant();
      } catch (error) {
        this.error = "Kunne ikke hente planter.";

        console.error("US11:", error);
      } finally {
        this.loading = false;
      }
    },

    // ==========================================
    // US11 - Vælg aktiv plante
    // ==========================================
    async selectPlant(plantId) {
      if (this.saving) {
        return;
      }

      this.saving = true;
      this.error = null;

      try {
        // Gem den aktive plante i C# API
        await plantApi.setActivePlant(plantId);

        // Hent den opdaterede aktive plante
        await this.loadActivePlant();

        // Opdater listen med gemte planter
        await this.loadPlants();

        // ==================================
        // US23 - Fortæl hele dashboardet,
        // at den aktive plante er ændret
        // ==================================
        window.dispatchEvent(new Event("smartplant:active-plant-changed"));
      } catch (error) {
        this.error =
          error.response?.data?.message ?? "Kunne ikke vælge planten.";

        console.error("US11:", error);
      } finally {
        this.saving = false;
      }
    },
  },

  // ==========================================
  // Start komponenten
  // ==========================================
  mounted() {
    this.refreshPlants();

    window.addEventListener("smartplant:plants-changed", this.refreshPlants);
  },

  // ==========================================
  // Ryd op
  // ==========================================
  beforeUnmount() {
    window.removeEventListener("smartplant:plants-changed", this.refreshPlants);
  },
};
