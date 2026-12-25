"""The bird models of the Rooftops package."""
from kit.props import new_mesh
from remains_rooftops_birds import CROW, PIGEON, add_bird
from remains_rooftops_plumage import plumage
from remains_rooftops_poses import (CROW_CALLING, CROW_PECKING, CROW_PREENING, CROW_SITTING, PIGEON_PECKING,
                                    PIGEON_PREENING, PIGEON_SITTING)


def _bird(build, posture, species):
    def make():
        mesh = new_mesh()
        add_bird(mesh, build, posture, plumage(species))
        return mesh

    return make


BIRDS = {
    "CrowSitting": _bird(CROW, CROW_SITTING, "Crow"),
    "CrowCalling": _bird(CROW, CROW_CALLING, "Crow"),
    "CrowPreening": _bird(CROW, CROW_PREENING, "Crow"),
    "CrowPecking": _bird(CROW, CROW_PECKING, "Crow"),
    "PigeonSitting": _bird(PIGEON, PIGEON_SITTING, "Pigeon"),
    "PigeonPreening": _bird(PIGEON, PIGEON_PREENING, "Pigeon"),
    "PigeonPecking": _bird(PIGEON, PIGEON_PECKING, "Pigeon"),
}
