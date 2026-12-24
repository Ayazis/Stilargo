"""Parts of cars lying about: a door and a bonnet off the saloon's own body, a seat, an engine."""
import math

import remains_vehicles_ground as ground
import remains_vehicles_parts as parts
import remains_vehicles_wreck as wreck
from kit.props import at, new_mesh, sheet
from remains_street_moves import merge, rested
from remains_vehicles_cars import skin_slot
from remains_vehicles_paint import Finish, Layout
from remains_vehicles_shapes import SALOON
from remains_vehicles_skin import Loft, emit, rust_holes

# A panel on its own fills its sheet: the metres that sheet then spans.
LONE_PANELS = {
    "CarDoorFallen": (Finish((0.44, 0.47, 0.41), 0.55, 911), Layout(1.2, 1024, damp_height=0.02)),
    "CarBonnetFallen": (Finish((0.39, 0.45, 0.48), 0.55, 937), Layout(1.45, 1024, damp_height=0.02)),
}


def _panel(model, name, fate):
    """One panel of the saloon, aged as on a car, its UVs filling its own sheet."""
    loft = Loft(SALOON)
    skin = loft.panels(rust_holes(loft, fate.rust, fate.seed))[name]
    skin = skin.warped(wreck.aged(SALOON, fate))
    if name in fate.bends:
        skin = skin.warped(fate.bends[name])
    return skin.refit_uvs()


def _lay(skin, turn):
    """The panel turned as given, centred on the origin with its lowest point on the ground."""
    turned = skin.moved(turn)
    low, high = turned.bounds()
    return turned.moved(at(x=-(low.x + high.x) / 2, y=-(low.y + high.y) / 2, z=-low.z))


def door():
    fate = wreck.Fate(skin_slot("CarDoorFallen"), seed=41.0, rust=1.3,
                      dents=(((-0.83, -0.25, 0.55), 0.4, (0.08, 0.0, 0.02)),))
    skin = _lay(_panel("CarDoorFallen", "front_left", fate), at(rz=14.0) @ at(rx=3.0, ry=94.0))
    mesh = new_mesh()
    emit(mesh, skin.moved(at(z=0.012)), fate.paint_slot, thickness=0.03)
    ground.soil(mesh, ((0.1, 0.0, 0.4, 0.65, 0.03),), "door", reach=0.1)
    ground.tufts(mesh, ground.around(0.5, 0.55, 16, "door", reach=0.1), "door", blades=(5, 9), height=(0.08, 0.22))
    return mesh


def bonnet():
    fate = wreck.Fate(skin_slot("CarBonnetFallen"), seed=53.0, rust=0.9,
                      bends={"bonnet": wreck.buckle(-1.4, 0.16, slant=0.35, reach=0.3)})
    skin = _lay(_panel("CarBonnetFallen", "bonnet", fate), at(rz=-8.0) @ at(rx=5.0, ry=-9.0))
    mesh = new_mesh()
    emit(mesh, skin.moved(at(z=-0.03)), fate.paint_slot, thickness=0.016)
    ground.soil(mesh, ((-0.45, 0.2, 0.4, 0.65, 0.06),), "bonnet", reach=0.12)
    ground.tufts(mesh, ground.around(0.68, 0.62, 22, "bonnet", reach=0.1), "bonnet", blades=(5, 9),
                 height=(0.1, 0.28))
    ground.weeds(mesh, ((0.62, -0.45, 1.8),), "bonnet")
    ground.moss(mesh, ((-0.2, 0.2, 0.15),), "bonnet")
    return mesh


def seat():
    """A front seat thrown out: sunk on its runners, a rag of its cover still stretched over the springs."""
    frame = new_mesh()
    parts.seat(frame, 0.0, 0.0, 0.06, recline=19.0, seed=61, scraps=6)

    def cover(u, v):
        x = -0.235 + 0.47 * u
        sag = 0.035 * math.sin(math.pi * u) * math.sin(math.pi * v)
        return (x, 0.20 + 0.19 * v + sag, 0.24 + 0.52 * v)

    def holed(u, v):
        return math.sin(u * 9.0 + v * 4.0) + math.sin(v * 13.0 - u * 3.0) > -0.35 and (v > 0.45 or u < 0.55)
    sheet(frame, (16, 18), cover, holed, 0.012, parts.CLOTH, (0.47, 0.6), stray=0.8)
    lying = new_mesh()
    merge(lying, frame, at(rz=23.0) @ at(rx=-9.0, ry=13.0))
    rested(lying, sink=0.07)
    ground.soil(lying, ((0.0, 0.1, 0.3, 0.45, 0.03),), "seat", reach=0.1)
    ground.tufts(lying, ground.around(0.34, 0.45, 16, "seat", reach=0.08), "seat", blades=(5, 9),
                 height=(0.1, 0.26))
    return lying


def engine():
    """An engine lifted out and left: down on its sump, leaning on the manifold."""
    block = new_mesh()
    parts.engine_block(block, (0.0, 0.0, 0.0))
    lying = new_mesh()
    merge(lying, block, at(rz=32.0) @ at(ry=17.0, rx=-3.0))
    rested(lying, sink=0.07)
    ground.moss(lying, ((-0.05, 0.05, 0.09),), "engine")
    ground.soil(lying, ((0.0, 0.0, 0.25, 0.4, 0.045),), "engine", reach=0.11)
    ground.tufts(lying, ground.around(0.3, 0.38, 18, "engine", reach=0.08), "engine", blades=(6, 10),
                 height=(0.1, 0.27))
    return lying
