
const plantApi = {

    // US09 – Søg planter
    async searchPlants(query) {
        const name = query?.trim();

        if (!name || name.length > 100) {
            throw new Error("Indtast et gyldigt plantenavn.");
        }

        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/plants/search`,
            {
                params: { query: name },
                timeout: 60000
            }
        );

        return response.data;
    },

    // US10 – Hent gemte planter
    async getAllPlants() {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/plants`,
            { timeout: CONFIG.REQUEST_TIMEOUT }
        );

        return response.data;
    },

    // US10 – Hent én plante
    async getPlantById(id) {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/plants/${id}`,
            { timeout: CONFIG.REQUEST_TIMEOUT }
        );

        return response.data;
    },

    // US10 – Tilføj plante
    async addPlant(externalPlantId) {
        const response = await axios.post(
            `${CONFIG.API_BASE_URL}/plants`,
            { externalPlantId: String(externalPlantId) },
            { timeout: 60000 }
        );

        return response.data;
    },

   async getActivePlant() {
    try {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/plants/active`,
            { timeout: CONFIG.REQUEST_TIMEOUT }
        );

        return response.data;
    } catch (error) {
        if (error.response?.status === 404) {
            return null;
        }

        throw error;
    }
},

async setActivePlant(plantId) {
    await axios.put(
        `${CONFIG.API_BASE_URL}/plants/${plantId}/activate`,
        null,
        { timeout: CONFIG.REQUEST_TIMEOUT }
    );
}
};
