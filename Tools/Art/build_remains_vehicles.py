"""The wrecks the streets are missing: cars of the 1970s rusted through, a van, and parts of them lying about.

    blender --background --factory-startup --python Tools/Art/build_remains_vehicles.py --
        [--only A,B] [--preview <folder>] [--keep-sheets]
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import remains_vehicles_cars as cars
import remains_vehicles_rolled as rolled
import remains_vehicles_singles as singles
import remains_vehicles_tractor as tractor
import remains_vehicles_van as van
from kit import remains
from remains_vehicles_paint import Layout, paint_skin
from remains_vehicles_shapes import HATCHBACK, SALOON, VAN

MODELS = {
    "CarWreckSaloon": cars.saloon,
    "CarWreckBurnt": cars.burnt,
    "CarWreckHatchback": cars.hatchback,
    "CarWreckRolled": rolled.rolled,
    "VanWreck": van.van,
    "TractorOld": tractor.tractor,
    "CarDoorFallen": singles.door,
    "CarBonnetFallen": singles.bonnet,
    "CarSeatRotten": singles.seat,
    "EngineBlock": singles.engine,
}
SKINS = {
    "CarWreckSaloon": (cars.SAGE, SALOON),
    "CarWreckBurnt": (cars.SOOTED, SALOON),
    "CarWreckHatchback": (cars.MUSTARD, HATCHBACK),
    "CarWreckRolled": (cars.GREY_BLUE, SALOON),
    "VanWreck": (van.CREAM, VAN),
}


def _sheets():
    """The painted skins, as kit.remains wants them: {slot: (model, paint(obj))}."""
    sheets = {}
    for name, (finish, shape) in SKINS.items():
        slot = "Scan" + name + "Body"
        layout = Layout(shape.atlas_metres)
        sheets[slot] = (name, lambda obj, s=slot, f=finish, m=layout: paint_skin(obj, s, f, m))
    lone = {**singles.LONE_PANELS, "TractorOld": (tractor.FADED_RED, tractor.LAYOUT)}
    for name, (finish, layout) in lone.items():
        slot = "Scan" + name + "Body"
        sheets[slot] = (name, lambda obj, s=slot, f=finish, m=layout: paint_skin(obj, s, f, m))
    return sheets


remains.run("Vehicles", MODELS, sheets=_sheets())
