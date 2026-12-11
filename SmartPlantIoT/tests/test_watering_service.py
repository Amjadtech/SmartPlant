import time
from unittest.mock import Mock

import pytest

from actuators.water_pump import WaterPump
from sensors.water_tank_sensor import WaterTankSensor
from services.api_client import ApiClient
from services.watering_service import WateringService


def settings(**changes):
    value = {
        "plantId": 1,
        "minSoilMoisturePercent": 40,
        "wateringDurationSeconds": 1,
        "wateringCooldownMinutes": 10,
        "isAutomaticWateringEnabled": True,
    }
    value.update(changes)
    return value


def make_service():
    pump = Mock(spec=WaterPump)
    pump.is_running.return_value = False

    tank = Mock(spec=WaterTankSensor)
    tank.is_connected.return_value = True
    tank.is_empty.return_value = False

    service = WateringService(
        pump,
        tank,
        Mock(spec=ApiClient)
    )

    return service, pump, tank


def test_should_water_when_below_threshold():
    service, _, _ = make_service()
    assert service.should_water(25, settings())


def test_should_not_water_at_or_above_threshold():
    service, _, _ = make_service()
    assert not service.should_water(40, settings())
    assert not service.should_water(55, settings())


def test_should_not_water_without_valid_settings():
    service, _, _ = make_service()

    assert not service.should_water(25, None)
    assert not service.should_water(
        25, settings(isAutomaticWateringEnabled=False)
    )
    assert not service.should_water(
        25, settings(wateringDurationSeconds=99)
    )
    assert not service.should_water(
        float("nan"), settings()
    )


def test_watering_respects_cooldown():
    service, _, _ = make_service()

    service._last_attempt_monotonic = time.monotonic()

    assert not service.should_water(25, settings())


def test_watering_is_blocked_when_tank_is_empty():
    service, pump, tank = make_service()

    tank.is_empty.return_value = True

    assert service.should_water(25, settings())
    service.perform_automatic_watering(settings())

    pump.start.assert_not_called()


def test_watering_is_blocked_when_tank_status_is_unknown():
    service, pump, tank = make_service()

    tank.is_connected.return_value = False

    assert service.should_water(25, settings())
    service.perform_automatic_watering(settings())

    pump.start.assert_not_called()


def test_automatic_watering_stops_and_records_success(monkeypatch):
    service, pump, _ = make_service()

    class Clock:
        current = 100.0

        def monotonic(self):
            return self.current

        def sleep(self, seconds):
            self.current += seconds

    monkeypatch.setattr(
        "services.watering_service.time",
        Clock()
    )

    assert service.should_water(25, settings())

    service.perform_automatic_watering(settings())

    pump.start.assert_called_once()
    pump.stop.assert_called_once()

    assert service.last_watered_at is not None
    assert not service.should_water(25, settings())


def test_pump_stops_after_failure():
    service, pump, tank = make_service()

    tank.is_empty.side_effect = [False, True]

    assert service.should_water(25, settings())

    with pytest.raises(RuntimeError, match="Vanding afbrudt"):
        service.perform_automatic_watering(settings())

    pump.stop.assert_called_once()
    assert service.last_watered_at is None


def test_simulated_pump_stops_after_run(monkeypatch):
    monkeypatch.setenv(
        "SMARTPLANT_SIMULATION_MODE", "true"
    )
    monkeypatch.setattr(
        "actuators.water_pump.time.sleep",
        lambda _: None
    )

    pump = WaterPump()
    pump.run_for_seconds(1)

    assert not pump.is_running()


def test_pump_refuses_physical_mode_without_hardware(monkeypatch):
    monkeypatch.delenv(
        "SMARTPLANT_SIMULATION_MODE",
        raising=False
    )

    with pytest.raises(RuntimeError, match="Fysisk pumpe"):
        WaterPump().start()


def test_automatic_watering_requires_recent_moisture_check():
    service, pump, _ = make_service()

    service.perform_automatic_watering(settings())

    pump.start.assert_not_called()


@pytest.mark.skip(reason="US06 er ikke implementeret endnu")
def test_automatic_watering_is_registered():
    pass


@pytest.mark.skip(reason="US16 er ikke implementeret endnu")
def test_manual_watering_command_is_processed():
    pass