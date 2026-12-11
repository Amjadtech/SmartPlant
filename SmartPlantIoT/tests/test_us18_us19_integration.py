
from types import SimpleNamespace

import pytest

import main
from actuators.grow_light import GrowLight
from services.light_control_service import LightControlService


@pytest.fixture
def system(monkeypatch):
    # Test må aldrig bruge fysisk hardware
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATION_MODE", "true"
    )

    light = GrowLight()

    settings = {
        "plantId": 2,
        "minLightLevelLux": 1000,
        "maxLightLevelLux": 2000,
        "isAutomaticLightEnabled": True
    }

    api = SimpleNamespace(
        get_active_plant_settings=lambda: settings
    )

    statuses = []

    device_status = SimpleNamespace(
        send_status=lambda: statuses.append(light.is_on())
    )

    system = {
        "grow_light": light,
        "light_control_service": LightControlService(light),
        "api_client": api,
        "device_status_service": device_status,
        "watering_service": SimpleNamespace(
            process_pending_commands=lambda: None
        )
    }

    # Ingen netværkskald eller vanding under testen
    monkeypatch.setattr(
        main,
        "process_measurements",
        lambda system, measurements: None
    )

    monkeypatch.setattr(
        main,
        "process_automatic_watering",
        lambda system, measurements: None
    )

    return system, settings, statuses


# US18 + US19 – Tænd og sluk uden at genstarte Python
def test_light_switches_on_and_off(system, monkeypatch):
    device, settings, statuses = system

    measurement = {"lux": 300}

    monkeypatch.setattr(
        main,
        "read_sensors",
        lambda system: {
            "soil_moisture_percent": 70,
            "light_level_lux": measurement["lux"]
        }
    )

    main.run_cycle(device)

    assert device["grow_light"].is_on() is True
    assert statuses[-1] is True

    # Naturligt lys stiger under samme kørsel
    measurement["lux"] = 1200

    main.run_cycle(device)

    assert device["grow_light"].is_on() is False
    assert statuses[-1] is False


# US19 – Ændret grænse anvendes næste måling
def test_updated_threshold_is_applied(system):
    device, settings, statuses = system

    measurements = {"light_level_lux": 700}

    main.process_automatic_light(device, measurements)
    assert device["grow_light"].is_on() is True

    # Ny grænse fra API
    settings["minLightLevelLux"] = 500

    main.process_automatic_light(device, measurements)
    assert device["grow_light"].is_on() is False


# US18 – Deaktiveret styring slukker vækstlyset
def test_disabling_automatic_light_switches_off(system):
    device, settings, statuses = system

    measurements = {"light_level_lux": 300}

    main.process_automatic_light(device, measurements)
    assert device["grow_light"].is_on() is True

    settings["isAutomaticLightEnabled"] = False

    main.process_automatic_light(device, measurements)
    assert device["grow_light"].is_on() is False


# US18 – Manglende indstillinger slukker vækstlyset
def test_missing_settings_switches_off(system):
    device, settings, statuses = system

    measurements = {"light_level_lux": 300}

    main.process_automatic_light(device, measurements)
    assert device["grow_light"].is_on() is True

    device["api_client"].get_active_plant_settings = (
        lambda: None
    )

    main.process_automatic_light(device, measurements)

    assert device["grow_light"].is_on() is False
