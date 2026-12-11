
import os
import time
from datetime import datetime, timezone

import truststore
truststore.inject_into_ssl()

import requests
import config

from sensors.soil_moisture_sensor import SoilMoistureSensor
from sensors.light_sensor import LightSensor
from sensors.water_tank_sensor import WaterTankSensor

from actuators.water_pump import WaterPump
from actuators.grow_light import GrowLight

from services.api_client import ApiClient
from services.watering_service import WateringService
from services.light_control_service import LightControlService
from services.device_status_service import DeviceStatusService


# ==================================================
# INITIALISERING AF SMARTPLANT
# ==================================================

def initialize_system() -> dict:

    soil_sensor = SoilMoistureSensor()
    light_sensor = LightSensor()
    api_client = ApiClient()

    # Kun jordfugtighed og lys
    if config.SENSOR_ONLY_MODE:

        return {
            "sensor_only_mode": True,
            "soil_sensor": soil_sensor,
            "light_sensor": light_sensor,
            "api_client": api_client
        }

    # Initialisering af det komplette system
    water_tank_sensor = WaterTankSensor()
    water_pump = WaterPump()
    grow_light = GrowLight()

    watering_service = WateringService(
        water_pump,
        water_tank_sensor,
        api_client
    )

    light_control_service = LightControlService(
        grow_light
    )

    device_status_service = DeviceStatusService(
        soil_sensor,
        light_sensor,
        water_tank_sensor,
        water_pump,
        grow_light,
        api_client
    )

    return {
        "soil_sensor": soil_sensor,
        "light_sensor": light_sensor,
        "water_tank_sensor": water_tank_sensor,
        "water_pump": water_pump,
        "grow_light": grow_light,
        "api_client": api_client,
        "watering_service": watering_service,
        "light_control_service": light_control_service,
        "device_status_service": device_status_service
    }


# ==================================================
# US01 + US02 – LÆS SENSORDATA
# ==================================================

def read_sensors(system: dict) -> dict:

    soil_moisture = None
    light_level = None

    try:
        soil_moisture = (
            system["soil_sensor"].read_moisture()
        )

    except (
        RuntimeError,
        ValueError,
        NotImplementedError
    ) as exc:
        print(f"Jordfugtighedssensor: {exc}")

    try:
        light_level = (
            system["light_sensor"].read_light_level()
        )

    except (
        RuntimeError,
        ValueError,
        NotImplementedError
    ) as exc:
        print(f"Lyssensor: {exc}")

    return {
        "soil_moisture_percent": soil_moisture,
        "light_level_lux": light_level,
        "recorded_at": datetime.now(timezone.utc)
    }


# ==================================================
# US03 – SEND SENSORDATA TIL C# REST API
# ==================================================

def process_measurements(
    system: dict,
    measurements: dict
) -> None:

    soil = measurements["soil_moisture_percent"]
    light = measurements["light_level_lux"]
    recorded_at = measurements["recorded_at"]

    if soil is None and light is None:
        print("Ingen gyldige sensordata. Intet sendes.")
        return

    system["api_client"].send_sensor_data(
        soil_moisture_percent=soil,
        light_level_lux=light,
        recorded_at=recorded_at
    )

    print(
        f"Sendt til API: jordfugtighed={soil}, "
        f"lys={light}, tidspunkt={recorded_at.isoformat()}"
    )


# ==================================================
# US05 + US12 + US17 – HENT PLANTEINDSTILLINGER
# ==================================================

def get_watering_settings(system: dict) -> dict | None:

    simulation_enabled = (
        os.getenv(
            "SMARTPLANT_SIMULATION_MODE", ""
        ).lower() == "true"
    )

    us05_test_enabled = (
        os.getenv(
            "SMARTPLANT_US05_TEST_MODE", ""
        ).lower() == "true"
    )

    # Midlertidige indstillinger til US05-test
    if simulation_enabled and us05_test_enabled:
        return {
            "plantId": 1,
            "minSoilMoisturePercent": 40,
            "wateringDurationSeconds": 2,
            "wateringCooldownMinutes": 10,
            "isAutomaticWateringEnabled": True
        }

    # Hent rigtige indstillinger fra C# API
    return system[
        "api_client"
    ].get_active_plant_settings()


# ==================================================
# US05 + US06 + US17 – AUTOMATISK VANDING
# ==================================================

def process_automatic_watering(
    system: dict,
    measurements: dict
) -> None:

    soil = measurements["soil_moisture_percent"]

    if soil is None:
        return

    watering_service = system.get(
        "watering_service"
    )

    if watering_service is None:
        return

    try:
        settings = get_watering_settings(system)

        if settings is None:
            print(
                "Ingen aktive planteindstillinger. "
                "Vanding springes over."
            )
            return

        if watering_service.should_water(
            soil,
            settings
        ):

            print(
                f"Jordfugtighed {soil}% "
                "er under minimumsgrænsen."
            )

            print(
                "Kontrollerer vandbeholder "
                "og sikkerhedsregler..."
            )

            watering_service.perform_automatic_watering(
                settings
            )

    except (
        requests.RequestException,
        RuntimeError,
        ValueError,
        NotImplementedError,
        KeyError
    ) as exc:

        print(
            f"Automatisk vanding kunne "
            f"ikke udføres: {exc}"
        )


# ==================================================
# US18 – SLUK VÆKSTLYSET SIKKERT
# ==================================================

def stop_grow_light_safely(system: dict) -> None:

    grow_light = system.get("grow_light")

    if grow_light is None:
        return

    try:
        grow_light.turn_off()

    except Exception as exc:
        print(
            f"Kunne ikke slukke vækstlyset: {exc}"
        )


# ==================================================
# US18 – AUTOMATISK STYRING AF VÆKSTLYS
# ==================================================

def process_automatic_light(
    system: dict,
    measurements: dict
) -> None:

    light_level = measurements.get(
        "light_level_lux"
    )

    light_control_service = system.get(
        "light_control_service"
    )

    if light_control_service is None:
        stop_grow_light_safely(system)
        return

    try:
        settings = (
            system["api_client"]
            .get_active_plant_settings()
        )

        if settings is None:
            settings = {}

        light_control_service.update_light_status(
            light_level,
            settings
        )

    except (
        requests.RequestException,
        RuntimeError,
        ValueError,
        NotImplementedError,
        KeyError,
        TypeError
    ) as exc:

        print(
            f"Automatisk lysstyring kunne "
            f"ikke udføres: {exc}"
        )

        stop_grow_light_safely(system)


# ==================================================
# US03 + US05 + US16 + US18 – HOVEDCYKLUS
# ==================================================

def run_cycle(system: dict) -> None:

    # 1. Læs sensormålinger
    measurements = read_sensors(system)

    print("-------------------------")
    print(
        "Jordfugtighed:",
        measurements["soil_moisture_percent"],
        "%"
    )
    print(
        "Lys:",
        measurements["light_level_lux"],
        "lux"
    )

    # 2. US03 – Send sensordata til REST API
    try:
        process_measurements(
            system,
            measurements
        )

    except (
        requests.RequestException,
        RuntimeError,
        ValueError
    ) as exc:

        print(
            f"Kunne ikke sende sensordata: {exc}"
        )

        stop_grow_light_safely(system)
        return

    # Sensor Only Mode
    # Spring vanding og vækstlys over
    if system.get("sensor_only_mode", False):
        return

    # 3. US16 – Manuel vanding
    watering_service = system.get(
        "watering_service"
    )

    if watering_service is not None:

        try:
            watering_service.process_pending_commands()

        except (
            requests.RequestException,
            RuntimeError,
            ValueError
        ) as exc:

            print(
                f"Kunne ikke behandle manuel vanding: {exc}"
            )

        # 4. US05 + US06 + US17 – Automatisk vanding
        process_automatic_watering(
            system,
            measurements
        )

    # 5. US18 – Automatisk vækstlys
    process_automatic_light(
        system,
        measurements
    )

    # 6. Send enhedens status til REST API
    device_status_service = system.get(
        "device_status_service"
    )

    if device_status_service is not None:

        try:
            device_status_service.send_status()

        except (
            requests.RequestException,
            RuntimeError,
            ValueError,
            NotImplementedError
        ) as exc:

            print(
                f"Kunne ikke sende enhedsstatus: {exc}"
            )


# ==================================================
# SIKKER NEDLUKNING
# ==================================================

def shutdown(system: dict) -> None:

    pump = system.get("water_pump")

    if pump is not None:

        try:
            if pump.is_running():
                pump.stop()

        except Exception as exc:
            print(
                f"Kunne ikke stoppe pumpen: {exc}"
            )

    stop_grow_light_safely(system)


# ==================================================
# START SMARTPLANT
# ==================================================

def main() -> None:

    if not config.API_BASE_URL:
        print(
            "Konfigurér SMARTPLANT_API_URL før opstart."
        )
        return

    system = initialize_system()

    print("SmartPlant IoT startet.")

    if config.SENSOR_ONLY_MODE:
        print("Sensor Only Mode er aktiveret.")
        print("Jordfugtighedssensor: Aktiv")
        print("Lyssensor: Aktiv")
        print("Vandpumpe: Deaktiveret")
        print("Vækstlys: Deaktiveret")
        print("Vandniveausensor: Deaktiveret")

    print("Tryk Ctrl+C for at stoppe.")

    try:
        while True:

            run_cycle(system)

            time.sleep(
                config.SENSOR_READING_INTERVAL_SECONDS
            )

    except KeyboardInterrupt:
        print("Sensorovervågning stoppet.")

    finally:
        shutdown(system)


if __name__ == "__main__":
    main()
