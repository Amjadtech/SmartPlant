
import pytest

from sensors.light_sensor import LightSensor


def test_read_light_level_returns_lux(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_LIGHT_LUX",
        "650.5"
    )

    sensor = LightSensor()

    assert sensor.read_light_level() == 650.5


def test_light_sensor_connection_is_detected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")

    sensor = LightSensor()

    assert sensor.is_connected() is True


@pytest.mark.parametrize(
    "invalid_lux",
    ["-1", "nan", "inf", "-inf", "hello"]
)
def test_invalid_light_level_raises_exception(
    monkeypatch, invalid_lux
):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_LIGHT_LUX",
        invalid_lux
    )

    sensor = LightSensor()

    with pytest.raises(ValueError):
        sensor.read_light_level()


def test_zero_lux_is_valid(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_LIGHT_LUX",
        "0"
    )

    sensor = LightSensor()

    assert sensor.read_light_level() == 0


def test_disconnected_light_sensor_raises_exception(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_LIGHT_CONNECTED",
        "false"
    )

    sensor = LightSensor()

    assert sensor.is_connected() is False

    with pytest.raises(RuntimeError):
        sensor.read_light_level()


def test_physical_sensor_without_configuration(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "false")

    sensor = LightSensor()

    assert sensor.is_connected() is False

    with pytest.raises(RuntimeError):
        sensor.read_light_level()


@pytest.mark.skip(
    reason="Afventer fysisk lyssensor og Raspberry Pi"
)
def test_real_light_sensor_reading():
    raise NotImplementedError()
