
import pytest

from actuators.grow_light import GrowLight
from services.light_control_service import LightControlService


@pytest.fixture
def system(monkeypatch):
    # Test aldrig på fysisk hardware
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")

    grow_light = GrowLight()
    service = LightControlService(grow_light)

    settings = {
        "minLightLevelLux": 500,
        "maxLightLevelLux": 1000,
        "isAutomaticLightEnabled": True
    }

    return service, grow_light, settings


# US18 – Tænd ved lavt lysniveau
def test_light_turns_on_when_below_threshold(system):
    service, grow_light, settings = system

    service.update_light_status(300, settings)

    assert grow_light.is_on() is True


# US18 – Sluk når der er tilstrækkeligt lys
def test_light_turns_off_when_above_threshold(system):
    service, grow_light, settings = system

    service.update_light_status(300, settings)
    assert grow_light.is_on() is True

    service.update_light_status(800, settings)

    assert grow_light.is_on() is False


# US18 – Sluk når lysniveauet er lig grænsen
def test_light_turns_off_at_threshold(system):
    service, grow_light, settings = system

    service.update_light_status(300, settings)
    service.update_light_status(500, settings)

    assert grow_light.is_on() is False


# US18 – Automatisk styring kan deaktiveres
def test_light_respects_automatic_setting(system):
    service, grow_light, settings = system

    settings["isAutomaticLightEnabled"] = False

    service.update_light_status(100, settings)

    assert grow_light.is_on() is False


# US18 – Sluk hvis styringen deaktiveres
def test_light_turns_off_when_automatic_disabled(system):
    service, grow_light, settings = system

    service.update_light_status(100, settings)
    assert grow_light.is_on() is True

    settings["isAutomaticLightEnabled"] = False

    service.update_light_status(100, settings)

    assert grow_light.is_on() is False


# US18 – Manglende lysgrænse må ikke tænde
def test_light_stays_off_without_threshold(system):
    service, grow_light, settings = system

    settings["minLightLevelLux"] = 0

    service.update_light_status(100, settings)

    assert grow_light.is_on() is False


# US18 – Ugyldig måling slukker vækstlyset
@pytest.mark.parametrize(
    "invalid_light",
    [float("nan"), float("inf"), -10]
)
def test_invalid_light_reading_turns_light_off(
    system,
    invalid_light
):
    service, grow_light, settings = system

    service.update_light_status(100, settings)
    assert grow_light.is_on() is True

    service.update_light_status(invalid_light, settings)

    assert grow_light.is_on() is False


# US18 – Gentagne målinger bevarer korrekt tilstand
def test_repeated_measurements_keep_light_on(system):
    service, grow_light, settings = system

    service.update_light_status(200, settings)
    service.update_light_status(250, settings)

    assert grow_light.is_on() is True
