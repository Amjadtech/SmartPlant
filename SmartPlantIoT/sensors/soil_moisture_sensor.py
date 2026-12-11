
import math
import os


class SoilMoistureSensor:

    def __init__(self):
        self._simulation_mode = (
            os.getenv("SMARTPLANT_SIMULATION_MODE", "false")
            .strip().lower() in ("true", "1", "yes")
        )

        self._dry_raw = None
        self._wet_raw = None

        self._adc_enabled = os.getenv(
            "SMARTPLANT_SOIL_ADC_ENABLED", "false"
        ).lower() == "true"

    def read_digital(self) -> int:

        if self._simulation_mode:
            raise RuntimeError(
                "Digital aflæsning kræver fysisk sensor."
            )

        try:
            from gpiozero import DigitalInputDevice

            with DigitalInputDevice(
                17,
                pull_up=None,
                active_state=True
            ) as sensor:

                return int(sensor.value)

        except (ImportError, OSError) as exc:
            raise RuntimeError(
                "GPIO kunne ikke aflæses."
            ) from exc

    def read_raw(self) -> int:

        if not self._adc_enabled:
            raise RuntimeError(
                "PCF8591 er ikke aktiveret."
            )

        try:
            from smbus2 import SMBus, i2c_msg

            with SMBus(1) as bus:

                bus.write_byte(0x48, 0x02)

                msg = i2c_msg.read(0x48, 2)
                bus.i2c_rdwr(msg)

                return list(msg)[1]

        except (ImportError, OSError) as exc:
            raise RuntimeError(
                "PCF8591 svarer ikke."
            ) from exc

    def read_moisture(self) -> float:

        if self._simulation_mode:

            if not self.is_connected():
                raise RuntimeError(
                    "Jordfugtighedssensoren svarer ikke."
                )

            raw = os.getenv(
                "SMARTPLANT_SIMULATED_SOIL_RAW"
            )

        else:
            raw = self.read_raw()

        if raw is not None:

            if self._dry_raw is None or self._wet_raw is None:
                self.calibrate()

            raw_value = self._parse_number(
                raw, "Rå sensorværdi"
            )

            moisture = (
                (raw_value - self._dry_raw)
                * 100
                / (self._wet_raw - self._dry_raw)
            )

        else:
            moisture = self._parse_number(
                os.getenv(
                    "SMARTPLANT_SIMULATED_SOIL_MOISTURE_PERCENT",
                    "45.0"
                ),
                "Jordfugtighed"
            )

        # Begræns fysiske målinger til 0-100 %
        if not self._simulation_mode:

            if not 0 <= moisture <= 100:
                print(
                    f"RAW {raw} ligger uden for "
                    "kalibreringsintervallet."
                )

            moisture = max(0.0, min(100.0, moisture))

        # Behold validering til simulator og unit tests
        if not 0 <= moisture <= 100:
            raise ValueError(
                "Jordfugtighed skal være mellem 0 og 100."
            )

        return round(moisture, 2)

    def is_connected(self) -> bool:

        if self._simulation_mode:
            return os.getenv(
                "SMARTPLANT_SIMULATED_SOIL_CONNECTED",
                "true"
            ).strip().lower() in ("true", "1", "yes")

        try:
            self.read_raw()
            return True

        except (RuntimeError, ValueError):
            return False

    def calibrate(self) -> None:

        dry_raw = os.getenv("SMARTPLANT_SOIL_DRY_RAW")
        wet_raw = os.getenv("SMARTPLANT_SOIL_WET_RAW")

        if dry_raw is None or wet_raw is None:
            raise RuntimeError(
                "Kalibrering kræver rå målinger "
                "i tør og våd jord."
            )

        dry = self._parse_number(
            dry_raw, "Tør reference"
        )

        wet = self._parse_number(
            wet_raw, "Våd reference"
        )

        if dry == wet:
            raise ValueError(
                "Tør og våd reference må ikke være ens."
            )

        self._dry_raw = dry
        self._wet_raw = wet

    @staticmethod
    def _parse_number(value, name: str) -> float:

        try:
            result = float(value)

        except (ValueError, TypeError) as exc:
            raise ValueError(
                f"{name} skal være et tal."
            ) from exc

        if not math.isfinite(result):
            raise ValueError(
                f"{name} skal være et endeligt tal."
            )

        return result
