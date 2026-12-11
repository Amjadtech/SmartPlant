
const ManualWatering = {

    template: `
        <section class="card p-3 h-100">
            <h5>Manuel vanding</h5>

            <button
                id="manual-watering-button"
                type="button"
                class="btn btn-success w-100"
                :disabled="busy"
                @click="startManualWatering"
            >
                {{ busy ? "Vanding behandles..." : "Vand nu" }}
            </button>

            <div
                id="manual-watering-status"
                class="mt-2"
                role="status"
                aria-live="polite"
                :class="error ? 'text-danger' : 'text-body'"
            >
                {{ statusMessage }}
            </div>
        </section>
    `,

    data() {
        return {
            commandId: null,
            status: null,
            statusMessage: "Klar til manuel vanding.",
            busy: false,
            checking: false,
            error: false,
            pollTimer: null
        };
    },

    methods: {

        async startManualWatering() {
            if (this.busy) return;

            this.busy = true;
            this.error = false;
            this.statusMessage = "Sender vandingskommando...";

            try {
                const activePlant =
                    await plantApi.getActivePlant();

                if (!activePlant) {
                    throw new Error(
                        "Vælg først en aktiv plante."
                    );
                }

                const command =
                    await wateringApi.requestManualWatering();

                if (!Number.isInteger(command?.id)) {
                    throw new Error(
                        "API'et returnerede ikke et kommando-ID."
                    );
                }

                this.commandId = command.id;
                this.status = command.status;
                this.statusMessage =
                    "Kommando sendt. Venter på Python...";

                this.pollTimer = setInterval(
                    () => this.checkWateringStatus(),
                    CONFIG.WATERING_STATUS_INTERVAL
                );

                await this.checkWateringStatus();

            } catch (error) {
                this.error = true;
                this.statusMessage =
                    error.response?.data?.message ??
                    error.message ??
                    "Kunne ikke starte manuel vanding.";

                this.stopPolling();
                this.busy = false;

                console.error("US16:", error);
            }
        },

        async checkWateringStatus() {
            if (!this.commandId || this.checking) return;

            this.checking = true;

            try {
                const command =
                    await wateringApi.getCommandStatus(
                        this.commandId
                    );

                this.status = command.status;

                switch (command.status) {

                    case "Pending":
                        this.statusMessage =
                            "Venter på Python...";
                        break;

                    case "Processing":
                        this.statusMessage =
                            "Vandingen udføres...";
                        break;

                    case "Completed":
                        this.statusMessage =
                            "Manuel vanding gennemført!";
                        this.error = false;
                        this.busy = false;
                        this.stopPolling();

                        window.dispatchEvent(
                            new Event("smartplant:watering-updated")
                        );
                        break;

                    case "Failed":
                        this.statusMessage =
                            "Manuel vanding mislykkedes.";
                        this.error = true;
                        this.busy = false;
                        this.stopPolling();
                        break;

                    default:
                        this.statusMessage =
                            "Ukendt kommandostatus.";
                        break;
                }

            } catch (error) {
                this.error = true;
                this.statusMessage =
                    "Kunne ikke hente vandingsstatus. " +
                    "Kontrollér status, før du forsøger igen.";

                this.stopPolling();

                // Undgå at sende samme vanding igen,
                // når udfaldet er ukendt.
                console.error("US16:", error);

            } finally {
                this.checking = false;
            }
        },

        stopPolling() {
            if (this.pollTimer !== null) {
                clearInterval(this.pollTimer);
                this.pollTimer = null;
            }
        }
    },

    beforeUnmount() {
        this.stopPolling();
    }
};
