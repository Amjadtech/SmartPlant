import os


class WaterTankSensor:

    def __init__(self):
        pass

    def is_connected(self) -> bool:
        if os.getenv("SMARTPLANT_SIMULATION_MODE", "").lower() != "true":
            return False

        return (
            os.getenv("SMARTPLANT_SIMULATED_TANK_CONNECTED", "").lower()
            == "true"
        )

    def is_empty(self) -> bool:
        if not self.is_connected():
            raise RuntimeError(
                "Vandbeholderens sensor er ikke tilgængelig."
            )

        value = os.getenv("SMARTPLANT_SIMULATED_TANK_EMPTY", "").lower()

        if value not in ("true", "false"):
            raise RuntimeError("Vandbeholderens status er ukendt.")

        return value == "true"