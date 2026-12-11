
const wateringApi = {

    // US15 – Hent vandingshistorik
    async getWateringHistory(plantId) {

        if (!Number.isInteger(plantId) || plantId <= 0) {
            throw new Error("Ugyldigt plante-ID.");
        }

        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/watering/history`,
            {
                params: {
                    plantId: plantId
                },
                timeout: CONFIG.REQUEST_TIMEOUT
            }
        );

        return response.data;
    },

    async requestManualWatering() {
    const response = await axios.post(
        `${CONFIG.API_BASE_URL}/watering/manual`,
        null,
        { timeout: CONFIG.REQUEST_TIMEOUT }
    );

    return response.data;
},

async getCommandStatus(commandId) {
    const response = await axios.get(
        `${CONFIG.API_BASE_URL}/watering/commands/${commandId}`,
        { timeout: CONFIG.REQUEST_TIMEOUT }
    );

    return response.data;
}

};
