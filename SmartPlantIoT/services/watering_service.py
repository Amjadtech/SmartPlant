
import math
import os
import threading
import time
from datetime import datetime, timezone

import config
from actuators.water_pump import WaterPump
from sensors.water_tank_sensor import WaterTankSensor
from services.api_client import ApiClient


class WateringService:

    def __init__(
        self,
        water_pump: WaterPump,
        water_tank_sensor: WaterTankSensor,
        api_client: ApiClient
    ):
        self.water_pump = water_pump
        self.water_tank_sensor = water_tank_sensor
        self.api_client = api_client

        self.last_watered_at = None
        self._last_attempt_monotonic = None
        self._watering_lock = threading.Lock()
        self._approved_request = None

    # ==================================================
    # US05 – Valider planteindstillinger
    # ==================================================

    @staticmethod
    def _valid_settings(settings: dict) -> bool:

        if not isinstance(settings, dict):
            return False

        try:
            plant_id = settings["plantId"]
            threshold = settings["minSoilMoisturePercent"]
            duration = settings["wateringDurationSeconds"]
            cooldown = settings["wateringCooldownMinutes"]
            enabled = settings["isAutomaticWateringEnabled"]

        except KeyError:
            return False

        return (
            type(plant_id) is int
            and plant_id > 0
            and type(enabled) is bool
            and enabled
            and type(threshold) in (int, float)
            and math.isfinite(threshold)
            and 0 <= threshold <= 100
            and type(duration) is int
            and 1 <= duration <= config.MAX_WATERING_DURATION_SECONDS
            and type(cooldown) is int
            and 1 <= cooldown <= 1440
        )

    # ==================================================
    # US05 – Kontroller cooldown
    # ==================================================

    def _cooldown_elapsed(self, settings: dict) -> bool:

        if self._last_attempt_monotonic is None:
            return True

        seconds = settings["wateringCooldownMinutes"] * 60

        return (
            time.monotonic() - self._last_attempt_monotonic
            >= seconds
        )

    # ==================================================
    # US05 – Skal planten vandes automatisk?
    # ==================================================

    def should_water(
        self,
        soil_moisture: float,
        settings: dict
    ) -> bool:

        self._approved_request = None

        if not self._valid_settings(settings):
            return False

        if type(soil_moisture) not in (int, float):
            return False

        if (
            not math.isfinite(soil_moisture)
            or not 0 <= soil_moisture <= 100
        ):
            return False

        approved = (
            soil_moisture < settings["minSoilMoisturePercent"]
            and self._cooldown_elapsed(settings)
        )

        if approved:
            self._approved_request = (
                self._settings_signature(settings),
                time.monotonic()
            )

        return approved

    # ==================================================
    # US05 – Signatur for planteindstillinger
    # ==================================================

    @staticmethod
    def _settings_signature(settings: dict) -> tuple:

        return (
            settings["plantId"],
            settings["minSoilMoisturePercent"],
            settings["wateringDurationSeconds"],
            settings["wateringCooldownMinutes"],
            settings["isAutomaticWateringEnabled"]
        )

    # ==================================================
    # US05 – Kontroller vandbeholder
    # ==================================================

    def _tank_is_safe(self) -> bool:

        try:
            return (
                self.water_tank_sensor.is_connected()
                and not self.water_tank_sensor.is_empty()
            )

        except (
            RuntimeError,
            ValueError,
            NotImplementedError
        ):
            return False

    # ==================================================
    # US05 – Må pumpen starte?
    # ==================================================

    def can_water(self) -> bool:

        try:
            return (
                not self.water_pump.is_running()
                and self._tank_is_safe()
            )

        except (
            RuntimeError,
            ValueError,
            NotImplementedError
        ):
            return False

    # ==================================================
    # US05 + US06 – Automatisk vanding
    # ==================================================

    def perform_automatic_watering(
        self,
        settings: dict
    ) -> None:

        if not self._valid_settings(settings):
            return

        if not self._watering_lock.acquire(blocking=False):
            return

        try:
            approval = self._approved_request
            self._approved_request = None

            if approval is None:
                return

            signature, approved_at = approval

            if signature != self._settings_signature(settings):
                return

            if (
                time.monotonic() - approved_at
                > config.SENSOR_READING_INTERVAL_SECONDS * 2
            ):
                return

            if (
                not self._cooldown_elapsed(settings)
                or not self.can_water()
            ):
                return

            duration = settings["wateringDurationSeconds"]

            self._last_attempt_monotonic = time.monotonic()

            # US05 – Start pumpen
            try:
                self.water_pump.start()

                deadline = time.monotonic() + duration

                while True:
                    remaining = deadline - time.monotonic()

                    if remaining <= 0:
                        break

                    if not self._tank_is_safe():
                        raise RuntimeError(
                            "Vanding afbrudt: "
                            "tom eller ukendt vandbeholder."
                        )

                    time.sleep(min(0.1, remaining))

            finally:
                # Pumpen stoppes altid ved afslutning
                self.water_pump.stop()

            # US06 – Registrer udført vanding
            self.last_watered_at = datetime.now(timezone.utc)

            self.api_client.register_watering(
                plant_id=settings["plantId"],
                duration_seconds=duration,
                watering_type="Automatic",
                watered_at=self.last_watered_at
            )

            print("Vanding registreret i REST API.")

        finally:
            self._watering_lock.release()

    # ==================================================
    # US16 – Udfør manuel vanding
    # ==================================================

    def perform_manual_watering(
        self,
        command: dict
    ) -> None:

        if not isinstance(command, dict):
            raise ValueError("Ugyldig vandingskommando.")

        command_id = command.get("id")
        plant_id = command.get("plantId")
        duration = command.get("durationSeconds")
        status = command.get("status")

        # Valider kommandoen fra API
        if (
            type(command_id) is not int
            or command_id <= 0
            or type(plant_id) is not int
            or plant_id <= 0
            or type(duration) is not int
            or not 1 <= duration <= min(
                10,
                config.MAX_WATERING_DURATION_SECONDS
            )
            or status not in ("Processing", 1)
        ):
            raise ValueError("Ugyldige kommandodata.")

        # Undgå samtidig manuel og automatisk vanding
        if not self._watering_lock.acquire(blocking=False):
            raise RuntimeError(
                "Pumpen er allerede optaget."
            )

        successful = False
        failure = None
        completed_at = None

        try:
            try:
                # Hent indstillinger for aktiv plante
                settings = (
                    self.api_client.get_active_plant_settings()
                )

                # Kontroller korrekt plante
                if (
                    not settings
                    or settings.get("plantId") != plant_id
                ):
                    raise RuntimeError(
                        "Kommandoen tilhører ikke "
                        "den aktive plante."
                    )

                # Kontroller vandbeholder og pumpe
                if not self.can_water():
                    raise RuntimeError(
                        "Vanding blokeret: kontroller "
                        "vandbeholder og pumpe."
                    )

                print(
                    f"Manuel vanding startet: "
                    f"{duration} sekunder."
                )

                # Registrer tidspunkt for vandingsforsøg
                self._last_attempt_monotonic = (
                    time.monotonic()
                )

                # Start pumpen
                self.water_pump.start()

                deadline = time.monotonic() + duration

                while True:
                    remaining = deadline - time.monotonic()

                    if remaining <= 0:
                        break

                    # Kontroller vandbeholderen under vanding
                    if not self._tank_is_safe():
                        raise RuntimeError(
                            "Vanding afbrudt: "
                            "vandbeholderen er tom "
                            "eller ikke tilsluttet."
                        )

                    time.sleep(min(0.1, remaining))

                successful = True

            except Exception as exc:
                failure = exc

            finally:
                # Stop altid pumpen, også hvis der sker fejl
                try:
                    self.water_pump.stop()

                except Exception as exc:
                    successful = False

                    if failure is None:
                        failure = exc

            # Registrer det faktiske sluttidspunkt
            completed_at = datetime.now(timezone.utc)

            if successful:
                self.last_watered_at = completed_at

            # Send resultatet til C# API
            self.api_client.complete_watering_command(
                command_id=command_id,
                success=successful,
                completed_at=completed_at,
                duration_seconds=duration if successful else 0
            )

            if failure is not None:
                raise RuntimeError(
                    f"Manuel vanding mislykkedes: {failure}"
                ) from failure

            print(
                "Manuel vanding gennemført "
                "og registreret i API."
            )

        finally:
            self._watering_lock.release()

    # ==================================================
    # US16 – Hent og behandl manuelle kommandoer
    # ==================================================

    def process_pending_commands(self) -> None:

        simulation = (
            os.getenv(
                "SMARTPLANT_SIMULATION_MODE",
                "false"
            ).strip().lower() == "true"
        )

        # Kun simulation indtil videre
        if not simulation:
            return

        # Hent næste kommando fra REST API
        command = (
            self.api_client.claim_next_watering_command()
        )

        # Ingen kommando afventer
        if command is None:
            return

        # Udfør manuel vanding
        self.perform_manual_watering(command)
