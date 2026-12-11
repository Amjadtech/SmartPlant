
const statusApi = {

    // US20 – Hent systemadvarsler
    async getSystemStatus() {
        const response = await axios.get(
            `${CONFIG.API_BASE_URL}/status`,
            {
                timeout: CONFIG.REQUEST_TIMEOUT
            }
        );

        return response.data;
    },

    // US18 – Hent Raspberry Pi-status
    async getDeviceStatus() {
        try {
            const response = await axios.get(
                `${CONFIG.API_BASE_URL}/devicestatus/latest`,
                {
                    timeout: CONFIG.REQUEST_TIMEOUT
                }
            );

            return response.data;

        } catch (error) {
            if (error.response?.status === 404) {
                return null;
            }

            throw error;
        }
    },

    // Detaljeret lysstatus – senere integration
    async getLightStatus() {
        throw new Error("Not implemented yet");
    }
};
