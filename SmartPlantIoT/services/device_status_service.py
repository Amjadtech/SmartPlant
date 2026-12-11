
from datetime import datetime, timezone

from sensors.soil_moisture_sensor import SoilMoistureSensor
from sensors.light_sensor import LightSensor
from sensors.water_tank_sensor import WaterTankSensor

from actuators.water_pump import WaterPump
from actuators.grow_light import GrowLight

from services.api_client import ApiClient


class DeviceStatusService:

    def __init__(
        self,
        soil_sensor: SoilMoistureSensor,
        light_sensor: LightSensor,
        water_tank_sensor: WaterTankSensor,
        water_pump: WaterPump,
        grow_light: GrowLight,
        api_client: ApiClient
    ):
        self.soil_sensor = soil_sensor
        self.light_sensor = light_sensor
        self.water_tank_sensor = water_tank_sensor
        self.water_pump = water_pump
        self.grow_light = grow_light
        self.api_client = api_client

    # US18 – Kontroller sensorforbindelse
    @staticmethod
    def _is_connected(sensor) -> bool:
        try:
            return sensor.is_connected() is True
        except (
            RuntimeError,
            ValueError,
            NotImplementedError
        ):
            return False

    # US18 – Hent enhedens status
    def collect_status(self) -> dict:

        soil_connected = self._is_connected(
            self.soil_sensor
        )

        light_connected = self._is_connected(
            self.light_sensor
        )

        tank_connected = self._is_connected(
            self.water_tank_sensor
        )

        # Hvis vandbeholderen ikke kan kontrolleres,
        # behandles den som tom af sikkerhedshensyn.
        tank_empty = True

        if tank_connected:
            try:
                tank_empty = (
                    self.water_tank_sensor.is_empty()
                )

                if type(tank_empty) is not bool:
                    raise ValueError(
                        "Ugyldig status for vandbeholder."
                    )

            except (
                RuntimeError,
                ValueError,
                NotImplementedError
            ):
                tank_empty = True

        # Pumpens og vækstlysets tilstand må ikke gættes.
        pump_running = self.water_pump.is_running()
        grow_light_on = self.grow_light.is_on()

        if (
            type(pump_running) is not bool
            or type(grow_light_on) is not bool
        ):
            raise ValueError(
                "Ugyldig aktuatorstatus."
            )

        return {
            "isWaterTankEmpty": tank_empty,
            "isPumpRunning": pump_running,
            "isGrowLightOn": grow_light_on,
            "isSoilSensorConnected": soil_connected,
            "isLightSensorConnected": light_connected,
            "updatedAt": (
                datetime.now(timezone.utc)
                .isoformat()
                .replace("+00:00", "Z")
            )
        }

    # US18 – Send status til C# REST API
    def send_status(self) -> None:

        status = self.collect_status()

        self.api_client.send_device_status(status)

        print(
            "Enhedsstatus sendt til API: "
            f"Vækstlys = "
            f"{'Tændt' if status['isGrowLightOn'] else 'Slukket'}"
        )
