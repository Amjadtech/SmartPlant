
const settingsApi = {

    // US12 – Hent indstillinger for aktiv plante
    async getActiveSettings() {
        try {
            const response = await axios.get(
                `${CONFIG.API_BASE_URL}/plantsettings/active`,
                {
                    timeout: CONFIG.REQUEST_TIMEOUT
                }
            );

            return response.status === 204
                ? null
                : response.data;

        } catch (error) {
            if (error.response?.status === 404) {
                return null;
            }

            throw error;
        }
    },

    // US17 – Opdater jordfugtighedsgrænse
    async updateMoistureThreshold(threshold) {

        // Kontroller gyldig værdi
        if (
            typeof threshold !== "number" ||
            !Number.isFinite(threshold) ||
            threshold < 0 ||
            threshold > 100
        ) {
            throw new Error(
                "Grænseværdien skal være mellem 0 og 100 %."
            );
        }

        // Send ny grænseværdi til C# API
        const response = await axios.put(
            `${CONFIG.API_BASE_URL}/plantsettings/moisture`,
            {
                minSoilMoisturePercent: threshold
            },
            {
                timeout: CONFIG.REQUEST_TIMEOUT
            }
        );

        return response.data;
    }

};
