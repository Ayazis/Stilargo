"""The transport of the dead town: lorry, bus, lesser cars, caravan, trailers, two-wheelers and their parts.

    blender --background --factory-startup --python Tools/Art/build_remains_transport.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import remains_transport_bus as bus
import remains_transport_cars as cars
import remains_transport_lorry as lorry
import remains_transport_small as small
import remains_transport_trailers as trailers
from kit import remains
from remains_transport_panels import paint_slot, sheet_job
from remains_vehicles_paint import Finish

MODELS = {
    "LorryWreck": lorry.lorry,
    "BusWreck": bus.bus,
    "PickupWreck": cars.pickup,
    "EstateWreck": cars.estate,
    "CarShellStripped": cars.shell_stripped,
    "AmbulanceWreck": cars.ambulance,
    "CaravanRotten": trailers.caravan,
    "LorryChassisBare": lorry.chassis_bare,
    "TrailerFlatRusted": trailers.trailer_flat,
    "LorryCabDropped": lorry.cab_dropped,
    "BusSeatsRotten": bus.seats_rotten,
    "BusDoorFallen": bus.door_fallen,
    "LorryWheelsLoose": lorry.wheels_loose,
    "LorryBonnetFallen": lorry.bonnet_fallen,
    "AxleRusted": lorry.axle_rusted,
    "FuelPumpRusted": small.fuel_pump,
    "TrailerCarTipped": trailers.trailer_tipped,
    "MotorcycleRusted": small.motorcycle,
    "MopedTipped": small.moped,
    "ForkliftRusted": small.forklift,
}

LORRY_GREEN = Finish((0.37, 0.42, 0.38), 0.5, 1201)
BUS_CREAM = Finish((0.47, 0.46, 0.39), 0.62, 1301)
PICKUP_BLUE = Finish((0.38, 0.43, 0.45), 0.55, 1409)
ESTATE_SAND = Finish((0.47, 0.43, 0.34), 0.55, 1511)
SHELL_GREY = Finish((0.40, 0.39, 0.35), 0.3, 1613)
AMBULANCE_WHITE = Finish((0.55, 0.55, 0.51), 0.66, 1709)
TRAILER_GREEN = Finish((0.40, 0.43, 0.37), 0.4, 1811)
PUMP_RED = Finish((0.45, 0.33, 0.28), 0.55, 1901)
BIKE_GREY = Finish((0.36, 0.40, 0.42), 0.45, 2003)
MOPED_GREEN = Finish((0.42, 0.47, 0.42), 0.5, 2111)
FORKLIFT_OCHRE = Finish((0.50, 0.43, 0.27), 0.55, 2203)

SHEETS = dict((
    sheet_job("LorryWreck", LORRY_GREEN, texels=2048, damp_height=0.7),
    sheet_job("BusWreck", BUS_CREAM, texels=2048, damp_height=0.75),
    sheet_job("PickupWreck", PICKUP_BLUE, car_metres=cars.PICKUP.atlas_metres),
    sheet_job("EstateWreck", ESTATE_SAND, car_metres=cars.ESTATE.atlas_metres),
    sheet_job("CarShellStripped", SHELL_GREY, car_metres=cars.SALOON.atlas_metres, damp_height=0.35),
    sheet_job("AmbulanceWreck", AMBULANCE_WHITE, car_metres=cars.AMBULANCE.atlas_metres, damp_height=0.6),
    sheet_job("LorryCabDropped", LORRY_GREEN, damp_height=0.55),
    sheet_job("BusDoorFallen", BUS_CREAM, damp_height=0.15),
    sheet_job("LorryBonnetFallen", LORRY_GREEN, damp_height=0.3),
    sheet_job("FuelPumpRusted", PUMP_RED, damp_height=0.3),
    sheet_job("TrailerCarTipped", TRAILER_GREEN, damp_height=0.35),
    sheet_job("MotorcycleRusted", BIKE_GREY, damp_height=0.25),
    sheet_job("MopedTipped", MOPED_GREEN, damp_height=0.2),
    sheet_job("ForkliftRusted", FORKLIFT_OCHRE, damp_height=0.45),
))
SHEETS[paint_slot("CaravanRotten")] = ("CaravanRotten", trailers.paint_aluminium)

remains.run("Transport", MODELS, sheets=SHEETS)
