
const sensorApi = {

    // US07 + US08 – Hent seneste målinger
    async getLatestReadings() {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/sensorreadings/latest`,
            {
                timeout: CONFIG.REQUEST_TIMEOUT
            }
        );

        return response.data;
    },

    // US13 + US14 – Hent historiske målinger
    async getHistory(sensorType, from, to) {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/sensorreadings/history`,
            {
                params: {
                    sensorType: sensorType,
                    from: from,
                    to: to
                },
                timeout: CONFIG.REQUEST_TIMEOUT
            }
        );

        return response.data;
    }
};
