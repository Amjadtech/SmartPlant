
const PlantSearch = {

    template: `
        <section class="card p-3 h-100">
            <h5>Søg efter planter</h5>

            <form @submit.prevent="searchPlants">
                <label for="plant-search-input"
                       class="visually-hidden">
                    Plantenavn
                </label>

                <input
                    id="plant-search-input"
                    v-model="query"
                    class="form-control"
                    placeholder="Søg efter en plante"
                    maxlength="100"
                    required
                >

                <button
                    id="plant-search-button"
                    class="btn btn-success mt-2 w-100"
                    type="submit"
                    :disabled="loading || !query.trim()"
                >
                    {{ loading ? "Søger..." : "Søg" }}
                </button>
            </form>

            <p v-if="message"
               id="plant-search-message"
               class="mt-3"
               role="status">
                {{ message }}
            </p>

            <div id="plant-search-results" class="mt-3">

                <div
                    v-for="plant in results"
                    :key="plant.externalPlantId"
                    class="border rounded p-2 mb-2"
                >
                    <div class="d-flex gap-3">

                        <img
                            v-if="plant.imageUrl"
                            :src="plant.imageUrl"
                            :alt="plant.name"
                            width="65"
                            height="65"
                            style="object-fit:cover"
                            @error="hideBrokenImage"
                        >

                        <div class="flex-grow-1">

                            <strong>{{ plant.name }}</strong>

                            <div class="small text-muted">
                                {{ plant.scientificName }}
                            </div>

                            <button
                                type="button"
                                class="btn btn-success btn-sm mt-2"
                                :disabled="savingId !== null ||
                                           addedIds.includes(plant.externalPlantId)"
                                @click="addPlant(plant.externalPlantId)"
                            >
                                {{
                                    addedIds.includes(plant.externalPlantId)
                                        ? "Tilføjet"
                                        : savingId === plant.externalPlantId
                                            ? "Gemmer..."
                                            : "Tilføj plante"
                                }}
                            </button>

                        </div>
                    </div>
                </div>

            </div>

            <hr>

            <h5>Mine planter</h5>

            <p v-if="savedPlantsError"
               class="text-danger small"
               role="alert">
                {{ savedPlantsError }}
            </p>

            <div id="saved-plant-list">
                <p v-if="savedPlants.length === 0"
                   class="text-muted">
                    Ingen gemte planter endnu.
                </p>

                <div
                    v-for="plant in savedPlants"
                    :key="plant.id"
                    class="border rounded p-2 mb-2"
                >
                    <strong>{{ plant.name }}</strong>

                    <div class="small">
                        Vanding: {{ plant.wateringNeeds }}
                    </div>

                    <div class="small">
                        Lys: {{ plant.lightNeeds }}
                    </div>
                </div>
            </div>

        </section>
    `,

    data() {
        return {
            query: "",
            results: [],
            savedPlants: [],
            addedIds: [],
            message: "",
            savedPlantsError: "",
            loading: false,
            savingId: null
        };
    },

    methods: {

        async searchPlants() {
            if (this.loading || !this.query.trim()) {
                return;
            }

            this.loading = true;
            this.message = "";
            this.results = [];

            try {
                const plants = await plantApi.searchPlants(
                    this.query
                );

                this.results = Array.isArray(plants)
                    ? plants
                    : [];

                if (this.results.length === 0) {
                    this.message = "Ingen planter fundet.";
                }

            } catch (error) {
                this.message =
                    error.response?.data?.message ??
                    error.message ??
                    "Kunne ikke søge efter planter.";

                console.error("US09:", error);

            } finally {
                this.loading = false;
            }
        },

        async loadSavedPlants() {
            try {
                const plants = await plantApi.getAllPlants();

                this.savedPlants = Array.isArray(plants)
                    ? plants
                    : [];

                this.savedPlantsError = "";

            } catch (error) {
                this.savedPlantsError =
                    "Kunne ikke hente gemte planter.";

                console.error("US10:", error);
            }
        },

        async addPlant(externalPlantId) {
            if (this.savingId !== null) {
                return;
            }

            this.savingId = externalPlantId;
            this.message = "";

            try {
                const saved = await plantApi.addPlant(
                    externalPlantId
                );

                this.addedIds.push(externalPlantId);

                this.savedPlants = [
                    saved,
                    ...this.savedPlants.filter(p => p.id !== saved.id)
                ];

                window.dispatchEvent(
               new Event("smartplant:plants-changed")
                );

            } catch (error) {
                this.message =
                    error.response?.data?.message ??
                    "Kunne ikke gemme planten.";

                console.error("US10:", error);

            } finally {
                this.savingId = null;
            }
        },

        hideBrokenImage(event) {
            event.target.style.display = "none";
        }
    },

    mounted() {
        this.loadSavedPlants();
    }
};
