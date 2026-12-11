
import math
import os
from time import sleep


class LightSensor:

    def __init__(self):
        self._simulation_mode = (
            os.getenv("SMARTPLANT_SIMULATION_MODE", "false")
            .strip().lower() in ("true", "1", "yes")
        )

        self._address = os.getenv(
            "SMARTPLANT_LIGHT_I2C_ADDRESS"
        )

    def _read_hardware(self) -> float:

        if self._address is None:
            raise RuntimeError(
                "Lyssensoren er ikke konfigureret."
            )

        try:
            from smbus2 import SMBus, i2c_msg

            address = int(self._address, 0)

            if address not in (0x23, 0x5C):
                raise ValueError("Ugyldig BH1750-adresse.")

            with SMBus(1) as bus:

                bus.write_byte(address, 0x01)
                bus.write_byte(address, 0x10)

                sleep(0.2)

                msg = i2c_msg.read(address, 2)
                bus.i2c_rdwr(msg)

                data = list(msg)

            return ((data[0] << 8) | data[1]) / 1.2

        except (OSError, ImportError) as exc:
            raise RuntimeError(
                "Lyssensoren svarer ikke."
            ) from exc

    def read_light_level(self) -> float:

        if self._simulation_mode:

            if not self.is_connected():
                raise RuntimeError(
                    "Lyssensoren svarer ikke."
                )

            raw_value = os.getenv(
                "SMARTPLANT_SIMULATED_LIGHT_LUX",
                "650.0"
            )

        else:
            raw_value = self._read_hardware()

        try:
            lux = float(raw_value)

        except (ValueError, TypeError) as exc:
            raise ValueError(
                "Lysniveauet skal være et tal."
            ) from exc

        if not math.isfinite(lux) or lux < 0:
            raise ValueError(
                "Lysniveauet skal være et gyldigt, "
                "ikke-negativt tal."
            )

        return round(lux, 2)

    def is_connected(self) -> bool:

        if self._simulation_mode:
            return os.getenv(
                "SMARTPLANT_SIMULATED_LIGHT_CONNECTED",
                "true"
            ).strip().lower() in ("true", "1", "yes")

        try:
            self.read_light_level()
            return True

        except (RuntimeError, ValueError):
            return False
