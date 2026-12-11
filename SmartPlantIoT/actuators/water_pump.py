import os
import time

import config


class WaterPump:

    def __init__(self):
        self._running = False

    def start(self) -> None:
        if os.getenv("SMARTPLANT_SIMULATION_MODE", "").lower() != "true":
            raise RuntimeError("Fysisk pumpe er endnu ikke implementeret.")

        if self._running:
            raise RuntimeError("Pumpen kører allerede.")

        self._running = True
        print("SIMULATION: Vandpumpe startet")

    def stop(self) -> None:
        self._running = False
        print("SIMULATION: Vandpumpe stoppet")

    def run_for_seconds(self, seconds: int) -> None:
        if type(seconds) is not int or not (
            1 <= seconds <= config.MAX_WATERING_DURATION_SECONDS
        ):
            raise ValueError("Ugyldig vandingsvarighed.")

        try:
            self.start()
            time.sleep(seconds)
        finally:
            self.stop()

    def is_running(self) -> bool:
        return self._running