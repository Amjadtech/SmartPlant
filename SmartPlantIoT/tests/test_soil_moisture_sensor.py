
import pytest

from sensors.soil_moisture_sensor import SoilMoistureSensor


def test_read_moisture_returns_valid_percentage(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_SOIL_MOISTURE_PERCENT",
        "45.5"
    )

    sensor = SoilMoistureSensor()

    assert sensor.read_moisture() == 45.5


@pytest.mark.parametrize(
    "value",
    ["-10", "120", "nan", "inf"]
)
def test_read_moisture_rejects_invalid_values(
    monkeypatch, value
):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_SOIL_MOISTURE_PERCENT",
        value
    )

    sensor = SoilMoistureSensor()

    with pytest.raises(ValueError):
        sensor.read_moisture()


def test_sensor_connection_is_detected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")

    sensor = SoilMoistureSensor()

    assert sensor.is_connected() is True


def test_sensor_without_hardware_is_not_connected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "false")

    sensor = SoilMoistureSensor()

    assert sensor.is_connected() is False

    with pytest.raises(RuntimeError):
        sensor.read_moisture()


def test_sensor_calibration(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SOIL_DRY_RAW", "800")
    monkeypatch.setenv("SMARTPLANT_SOIL_WET_RAW", "200")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_SOIL_RAW", "500")

    sensor = SoilMoistureSensor()
    sensor.calibrate()

    assert sensor.read_moisture() == 50.0


def test_calibration_supports_reversed_sensor_values(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SOIL_DRY_RAW", "200")
    monkeypatch.setenv("SMARTPLANT_SOIL_WET_RAW", "800")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_SOIL_RAW", "500")

    sensor = SoilMoistureSensor()

    assert sensor.read_moisture() == 50.0


def test_calibration_rejects_equal_references(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SOIL_DRY_RAW", "500")
    monkeypatch.setenv("SMARTPLANT_SOIL_WET_RAW", "500")

    sensor = SoilMoistureSensor()

    with pytest.raises(ValueError):
        sensor.calibrate()


def test_calibration_requires_references(monkeypatch):
    monkeypatch.delenv(
        "SMARTPLANT_SOIL_DRY_RAW", raising=False
    )
    monkeypatch.delenv(
        "SMARTPLANT_SOIL_WET_RAW", raising=False
    )

    sensor = SoilMoistureSensor()

    with pytest.raises(RuntimeError):
        sensor.calibrate()


def test_disconnected_simulated_sensor_raises_error(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATED_SOIL_CONNECTED",
        "false"
    )

    sensor = SoilMoistureSensor()

    assert sensor.is_connected() is False

    with pytest.raises(RuntimeError):
        sensor.read_moisture()


def test_calibrated_out_of_range_raw_value_raises_error(
    monkeypatch
):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SOIL_DRY_RAW", "800")
    monkeypatch.setenv("SMARTPLANT_SOIL_WET_RAW", "200")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_SOIL_RAW", "900")

    sensor = SoilMoistureSensor()

    with pytest.raises(ValueError):
        sensor.read_moisture()


@pytest.mark.skip(
    reason="Afventer fysisk sensor og Raspberry Pi"
)
def test_real_sensor_reading():
    raise NotImplementedError()
