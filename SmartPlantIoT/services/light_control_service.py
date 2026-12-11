
import math

from actuators.grow_light import GrowLight


class LightControlService:

    def __init__(self, grow_light: GrowLight):
        self.grow_light = grow_light

    # US18 – Skal vækstlyset tændes?
    def should_turn_on_light(
        self,
        light_level: float,
        settings: dict
    ) -> bool:

        if not isinstance(settings, dict):
            return False

        # Automatisk lysstyring skal være aktiveret
        if settings.get("isAutomaticLightEnabled") is not True:
            return False

        minimum = settings.get("minLightLevelLux")

        # US19 skal senere levere lysgrænsen
        if (
            type(minimum) not in (int, float)
            or not math.isfinite(minimum)
            or minimum <= 0
        ):
            return False

        # Valider sensormålingen
        if (
            type(light_level) not in (int, float)
            or not math.isfinite(light_level)
            or light_level < 0
        ):
            return False

        return light_level < minimum

    # US18 – Opdater vækstlysets tilstand
    def update_light_status(
        self,
        light_level: float,
        settings: dict
    ) -> None:

        should_be_on = self.should_turn_on_light(
            light_level,
            settings
        )

        is_currently_on = self.grow_light.is_on()

        # Lysniveauet er for lavt
        if should_be_on and not is_currently_on:
            self.grow_light.turn_on()

        # Tilstrækkeligt lys, deaktiveret automatisk
        # styring eller ugyldige målinger
        elif not should_be_on and is_currently_on:
            self.grow_light.turn_off()
