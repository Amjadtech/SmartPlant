
from datetime import datetime, timezone

import pytest
import requests

from services.api_client import ApiClient
from main import run_cycle


def test_send_sensor_data(monkeypatch):
    captured = {}

    class FakeResponse:
        def raise_for_status(self):
            pass

    def fake_post(url, json, timeout):
        captured["url"] = url
        captured["json"] = json
        captured["timeout"] = timeout
        return FakeResponse()

    monkeypatch.setattr(requests, "post", fake_post)

    client = ApiClient("http://localhost:5107/api")

    client.send_sensor_data(
        45.5,
        650.0,
        datetime(2026, 12, 1, 19, 0, tzinfo=timezone.utc)
    )

    assert captured["url"] == (
        "http://localhost:5107/api/sensorreadings"
    )
    assert captured["json"] == {
        "soilMoisturePercent": 45.5,
        "lightLevelLux": 650.0,
        "recordedAt": "2026-12-01T19:00:00Z"
    }


def test_api_connection_failure(monkeypatch):
    def fake_post(*args, **kwargs):
        raise requests.ConnectionError("API utilgængeligt")

    monkeypatch.setattr(requests, "post", fake_post)

    client = ApiClient("http://localhost:5107/api")

    with pytest.raises(requests.ConnectionError):
        client.send_sensor_data(
            45,
            650,
            datetime.now(timezone.utc)
        )


def test_send_sensor_data_rejects_missing_values():
    client = ApiClient("http://localhost:5107/api")

    with pytest.raises(ValueError):
        client.send_sensor_data(
            None,
            None,
            datetime.now(timezone.utc)
        )


def test_send_sensor_data_rejects_invalid_timestamp():
    client = ApiClient("http://localhost:5107/api")

    with pytest.raises(ValueError):
        client.send_sensor_data(
            45,
            650,
            datetime(2026, 12, 1, 19, 0)
        )


def test_run_cycle_sends_measurements():
    captured = {}

    class FakeSoilSensor:
        def read_moisture(self):
            return 45.5

    class FakeLightSensor:
        def read_light_level(self):
            return 650.0

    class FakeApiClient:
        def send_sensor_data(
            self,
            soil_moisture_percent,
            light_level_lux,
            recorded_at
        ):
            captured["soil"] = soil_moisture_percent
            captured["light"] = light_level_lux
            captured["time"] = recorded_at

    system = {
        "soil_sensor": FakeSoilSensor(),
        "light_sensor": FakeLightSensor(),
        "api_client": FakeApiClient()
    }

    run_cycle(system)

    assert captured["soil"] == 45.5
    assert captured["light"] == 650.0
    assert captured["time"].tzinfo is not None


@pytest.mark.skip(reason="Afventer planteindstillinger")
def test_get_active_plant_settings():
    raise NotImplementedError()


@pytest.mark.skip(reason="Afventer US06")
def test_register_watering():
    raise NotImplementedError()


@pytest.mark.skip(reason="Afventer US16")
def test_claim_next_watering_command():
    raise NotImplementedError()


@pytest.mark.skip(reason="Afventer US16")
def test_complete_watering_command():
    raise NotImplementedError()


@pytest.mark.skip(reason="Afventer statusintegration")
def test_send_device_status():
    raise NotImplementedError()
