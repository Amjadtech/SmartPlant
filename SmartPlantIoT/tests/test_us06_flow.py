
from unittest.mock import Mock

import pytest
import requests

from actuators.water_pump import WaterPump
from sensors.water_tank_sensor import WaterTankSensor
from services.api_client import ApiClient
from services.watering_service import WateringService


def make_settings():
    return {
        "plantId": 1,
        "minSoilMoisturePercent": 40,
        "wateringDurationSeconds": 2,
        "wateringCooldownMinutes": 10,
        "isAutomaticWateringEnabled": True
    }


def make_service():
    pump = Mock(spec=WaterPump)
    pump.is_running.return_value = False

    tank = Mock(spec=WaterTankSensor)
    tank.is_connected.return_value = True
    tank.is_empty.return_value = False

    api_client = Mock(spec=ApiClient)

    service = WateringService(pump, tank, api_client)

    return service, pump, tank, api_client


@pytest.fixture
def fast_clock(monkeypatch):
    class Clock:
        current = 100.0

        def monotonic(self):
            return self.current

        def sleep(self, seconds):
            self.current += seconds

    clock = Clock()

    monkeypatch.setattr(
        "services.watering_service.time",
        clock
    )

    return clock


def test_watering_is_registered_after_pump_stops(fast_clock):
    service, pump, tank, api_client = make_service()
    actions = []

    pump.start.side_effect = lambda: actions.append("start")
    pump.stop.side_effect = lambda: actions.append("stop")

    api_client.register_watering.side_effect = (
        lambda **kwargs: actions.append("register")
    )

    settings = make_settings()

    assert service.should_water(25, settings)

    service.perform_automatic_watering(settings)

    assert actions == ["start", "stop", "register"]

    api_client.register_watering.assert_called_once()

    kwargs = api_client.register_watering.call_args.kwargs

    assert kwargs["plant_id"] == 1
    assert kwargs["duration_seconds"] == 2
    assert kwargs["watering_type"] == "Automatic"
    assert kwargs["watered_at"] is not None


def test_empty_tank_prevents_registration(fast_clock):
    service, pump, tank, api_client = make_service()

    tank.is_empty.return_value = True

    settings = make_settings()

    assert service.should_water(25, settings)

    service.perform_automatic_watering(settings)

    pump.start.assert_not_called()
    api_client.register_watering.assert_not_called()


def test_api_failure_does_not_leave_pump_running(fast_clock):
    service, pump, tank, api_client = make_service()

    api_client.register_watering.side_effect = (
        requests.HTTPError("503 Service Unavailable")
    )

    settings = make_settings()

    assert service.should_water(25, settings)

    with pytest.raises(requests.HTTPError):
        service.perform_automatic_watering(settings)

    pump.stop.assert_called_once()
