
import math
import os
from datetime import datetime, timezone

import requests
import config


class ApiClient:

    def __init__(self, base_url: str = config.API_BASE_URL):
        self.base_url = base_url.rstrip("/")
        self.timeout = config.REQUEST_TIMEOUT_SECONDS

    # US03 – Send sensordata til REST API
    def send_sensor_data(
        self,
        soil_moisture_percent: float | None,
        light_level_lux: float | None,
        recorded_at: datetime
    ) -> None:

        if not self.base_url:
            raise RuntimeError(
                "SMARTPLANT_API_URL er ikke konfigureret."
            )

        if soil_moisture_percent is None and light_level_lux is None:
            raise ValueError("Ingen gyldige sensormålinger.")

        if soil_moisture_percent is not None:
            if (
                isinstance(soil_moisture_percent, bool)
                or not isinstance(soil_moisture_percent, (int, float))
                or not math.isfinite(soil_moisture_percent)
                or not 0 <= soil_moisture_percent <= 100
            ):
                raise ValueError("Ugyldig jordfugtighed.")

        if light_level_lux is not None:
            if (
                isinstance(light_level_lux, bool)
                or not isinstance(light_level_lux, (int, float))
                or not math.isfinite(light_level_lux)
                or light_level_lux < 0
            ):
                raise ValueError("Ugyldigt lysniveau.")

        if (
            not isinstance(recorded_at, datetime)
            or recorded_at.tzinfo is None
            or recorded_at.utcoffset() is None
        ):
            raise ValueError("Tidsstemplet skal indeholde tidszone.")

        timestamp = (
            recorded_at.astimezone(timezone.utc)
            .isoformat()
            .replace("+00:00", "Z")
        )

        payload = {
            "soilMoisturePercent": soil_moisture_percent,
            "lightLevelLux": light_level_lux,
            "recordedAt": timestamp
        }

        if self.base_url.endswith("/api"):
            url = f"{self.base_url}/sensorreadings"
        else:
            url = f"{self.base_url}/api/sensorreadings"

        response = requests.post(
            url,
            json=payload,
            timeout=self.timeout
        )

        response.raise_for_status()

    # US05 – Hent indstillinger for aktiv plante
    def get_active_plant_settings(self) -> dict | None:

        if not self.base_url:
            raise RuntimeError(
                "SMARTPLANT_API_URL er ikke konfigureret."
            )

        path = os.getenv(
            "SMARTPLANT_ACTIVE_PLANT_SETTINGS_PATH",
            "/api/plantsettings/active"
        ).strip().lstrip("/")

        if self.base_url.endswith("/api") and path.startswith("api/"):
            path = path[4:]

        if not path:
            raise ValueError(
                "API-stien til planteindstillinger mangler."
            )

        url = f"{self.base_url}/{path}"

        response = requests.get(
            url,
            timeout=self.timeout
        )

        if response.status_code in (204, 404):
            return None

        response.raise_for_status()

        try:
            settings = response.json()
        except ValueError as exc:
            raise ValueError(
                "API'et returnerede ugyldig JSON."
            ) from exc

        if not isinstance(settings, dict):
            raise ValueError(
                "Planteindstillinger skal være et JSON-objekt."
            )

        return settings

    # US06 – Registrer udført vanding
    def register_watering(
        self,
        plant_id: int,
        duration_seconds: int,
        watering_type: str,
        watered_at: datetime
    ) -> None:

        if not self.base_url:
            raise RuntimeError(
                "SMARTPLANT_API_URL mangler."
            )

        if type(plant_id) is not int or plant_id <= 0:
            raise ValueError("Ugyldigt PlantId.")

        if (
            type(duration_seconds) is not int
            or duration_seconds <= 0
        ):
            raise ValueError("Ugyldig vandingsvarighed.")

        if watering_type not in ("Automatic", "Manual"):
            raise ValueError("Ugyldig vandingstype.")

        if (
            not isinstance(watered_at, datetime)
            or watered_at.tzinfo is None
            or watered_at.utcoffset() is None
        ):
            raise ValueError(
                "Ugyldigt vandingstidspunkt."
            )

        timestamp = (
            watered_at.astimezone(timezone.utc)
            .isoformat()
            .replace("+00:00", "Z")
        )

        payload = {
            "plantId": plant_id,
            "durationSeconds": duration_seconds,
            "wateringType": watering_type,
            "wateredAt": timestamp
        }

        if self.base_url.endswith("/api"):
            url = f"{self.base_url}/watering/events"
        else:
            url = f"{self.base_url}/api/watering/events"

        response = requests.post(
            url,
            json=payload,
            timeout=self.timeout
        )

        response.raise_for_status()

    # US16 – Hent næste manuelle vandingskommando
    def claim_next_watering_command(self) -> dict | None:
        if not self.base_url:
            raise RuntimeError("SMARTPLANT_API_URL mangler.")

        base = self.base_url.rstrip("/")
        if not base.endswith("/api"):
            base += "/api"

        response = requests.post(
            f"{base}/watering/commands/claim",
            timeout=self.timeout
        )

        if response.status_code == 204:
            return None

        response.raise_for_status()

        command = response.json()

        if not isinstance(command, dict):
            raise ValueError("Ugyldigt kommandosvar fra API.")

        return command

    def complete_watering_command(
        self,
        command_id: int,
        success: bool,
        completed_at: datetime,
        duration_seconds: int
    ) -> None:
        if not self.base_url:
            raise RuntimeError("SMARTPLANT_API_URL mangler.")

        if type(command_id) is not int or command_id <= 0:
            raise ValueError("Ugyldigt kommando-ID.")

        if type(success) is not bool:
            raise ValueError("Ugyldig status.")

        if type(duration_seconds) is not int or not 0 <= duration_seconds <= 10:
            raise ValueError("Ugyldig varighed.")

        if success and duration_seconds == 0:
            raise ValueError("Gennemført vanding kræver en varighed.")

        if (
            not isinstance(completed_at, datetime)
            or completed_at.tzinfo is None
            or completed_at.utcoffset() is None
        ):
            raise ValueError("Ugyldigt tidspunkt.")

        timestamp = (
            completed_at.astimezone(timezone.utc)
            .isoformat()
            .replace("+00:00", "Z")
        )

        base = self.base_url.rstrip("/")
        if not base.endswith("/api"):
            base += "/api"

        response = requests.put(
            f"{base}/watering/commands/{command_id}/complete",
            json={
                "success": success,
                "completedAt": timestamp,
                "durationSeconds": duration_seconds
            },
            timeout=self.timeout
        )

        response.raise_for_status()

    
    # US18 – Send enhedens status til API'et
    def send_device_status(self, status: dict) -> None:

        if not self.base_url:
            raise RuntimeError(
                "SMARTPLANT_API_URL mangler."
            )

        if not isinstance(status, dict):
            raise ValueError(
                "Enhedsstatus skal være et JSON-objekt."
            )

        fields = (
            "isWaterTankEmpty",
            "isPumpRunning",
            "isGrowLightOn",
            "isSoilSensorConnected",
            "isLightSensorConnected"
        )

        for field in fields:
            if type(status.get(field)) is not bool:
                raise ValueError(
                    f"Ugyldig enhedsstatus: {field}"
                )

        if not isinstance(status.get("updatedAt"), str):
            raise ValueError(
                "Enhedsstatus mangler tidspunkt."
            )

        base = self.base_url.rstrip("/")

        if not base.endswith("/api"):
            base += "/api"

        response = requests.post(
            f"{base}/devicestatus",
            json=status,
            timeout=self.timeout
        )

        response.raise_for_status()

