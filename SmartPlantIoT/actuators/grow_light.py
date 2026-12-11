
import os


class GrowLight:

    def __init__(self):
        self._is_on = False

    def _require_simulation(self) -> None:
        simulation = os.getenv(
            "SMARTPLANT_SIMULATION_MODE", "false"
        ).strip().lower() == "true"

        if not simulation:
            raise NotImplementedError(
                "Fysisk styring af vækstlys er ikke "
                "implementeret endnu."
            )

    # US18 – Tænd vækstlyset
    def turn_on(self) -> None:
        self._require_simulation()

        if not self._is_on:
            self._is_on = True
            print("SIMULATION: Vækstlys tændt")

    # US18 – Sluk vækstlyset
    def turn_off(self) -> None:
        self._require_simulation()

        if self._is_on:
            self._is_on = False
            print("SIMULATION: Vækstlys slukket")

    # US18 – Kontroller om lyset er tændt
    def is_on(self) -> bool:
        self._require_simulation()
        return self._is_on
