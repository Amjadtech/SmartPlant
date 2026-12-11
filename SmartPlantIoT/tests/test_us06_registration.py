
from datetime import datetime, timezone
from unittest.mock import patch

import pytest
import requests

from services.api_client import ApiClient


def test_register_watering_sends_correct_json():
    client = ApiClient("https://localhost:7246")
    watered_at = datetime(
        2026, 12, 1, 22, 30, tzinfo=timezone.utc
    )

    with patch("services.api_client.requests.post") as post:
        client.register_watering(
            plant_id=1,
            duration_seconds=2,
            watering_type="Automatic",
            watered_at=watered_at
        )

        post.assert_called_once()

        args, kwargs = post.call_args

        assert args[0] == (
            "https://localhost:7246/api/watering/events"
        )
        assert kwargs["json"] == {
            "plantId": 1,
            "durationSeconds": 2,
            "wateringType": "Automatic",
            "wateredAt": "2026-12-01T22:30:00Z"
        }


@pytest.mark.parametrize(
    "plant_id,duration,watering_type",
    [
        (0, 2, "Automatic"),
        (1, 0, "Automatic"),
        (1, 2, "Invalid")
    ]
)
def test_register_watering_rejects_invalid_data(
    plant_id, duration, watering_type
):
    client = ApiClient("https://localhost:7246")

    with pytest.raises(ValueError):
        client.register_watering(
            plant_id=plant_id,
            duration_seconds=duration,
            watering_type=watering_type,
            watered_at=datetime.now(timezone.utc)
        )


def test_register_watering_reports_api_failure():
    client = ApiClient("https://localhost:7246")

    with patch("services.api_client.requests.post") as post:
        post.return_value.raise_for_status.side_effect = (
            requests.HTTPError("503 Service Unavailable")
        )

        with pytest.raises(requests.HTTPError):
            client.register_watering(
                plant_id=1,
                duration_seconds=2,
                watering_type="Automatic",
                watered_at=datetime.now(timezone.utc)
            )
