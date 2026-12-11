import pytest

from sensors.water_tank_sensor import WaterTankSensor


def test_empty_water_tank_is_detected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_TANK_CONNECTED", "true")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_TANK_EMPTY", "true")

    assert WaterTankSensor().is_empty()


def test_refilled_water_tank_is_detected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_TANK_CONNECTED", "true")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_TANK_EMPTY", "false")

    assert not WaterTankSensor().is_empty()


def test_sensor_disconnection_is_detected(monkeypatch):
    monkeypatch.setenv("SMARTPLANT_SIMULATION_MODE", "true")
    monkeypatch.setenv("SMARTPLANT_SIMULATED_TANK_CONNECTED", "false")

    with pytest.raises(RuntimeError):
        WaterTankSensor().is_empty()