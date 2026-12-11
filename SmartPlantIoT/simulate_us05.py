
import os
from unittest.mock import Mock

os.environ["SMARTPLANT_SIMULATION_MODE"] = "true"
os.environ["SMARTPLANT_SIMULATED_TANK_CONNECTED"] = "true"
os.environ["SMARTPLANT_SIMULATED_TANK_EMPTY"] = "false"

from actuators.water_pump import WaterPump
from sensors.water_tank_sensor import WaterTankSensor
from services.api_client import ApiClient
from services.watering_service import WateringService

service = WateringService(
    WaterPump(),
    WaterTankSensor(),
    Mock(spec=ApiClient)
)

settings = {
    "plantId": 1,
    "minSoilMoisturePercent": 40,
    "wateringDurationSeconds": 2,
    "wateringCooldownMinutes": 10,
    "isAutomaticWateringEnabled": True
}

soil_moisture = 25

print(f"Jordfugtighed: {soil_moisture}%")
print("Minimumsgrænse: 40%")

if service.should_water(soil_moisture, settings):
    print("Jordfugtigheden er for lav.")
    service.perform_automatic_watering(settings)
    print("Automatisk vanding gennemført.")
else:
    print("Vanding er ikke nødvendig.")
