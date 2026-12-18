"""Shared Y-up geometry, pigments and material selection for visitable adventure sites."""
from contextlib import contextmanager
from pathlib import Path
import runpy
from types import SimpleNamespace

# Use the mine workshops' primitives and timber construction at the same scale.
_lib = runpy.run_path(str(Path(__file__).with_name("mine-models.py")))
m = SimpleNamespace(**_lib)
pick = m.pick
unit, color, faces, rng, rand, strip, rod, beam, stone, wheel, face, box, rubble, wall, shingle, roof, trestle, barrel, table, crate, cords, wheel_rim, log_pile, boards, arch, occlusion = (
    _lib[key] for key in ("unit color faces rng rand strip rod beam stone wheel face box rubble wall shingle roof "
                          "trestle barrel table crate cords wheel_rim log_pile boards arch occlusion").split())
rock, shale, sand, coal, wood, bark, oak, iron, brass, timber, post, plank, heart, char = (
    _lib[key] for key in "rock shale sand coal wood bark oak iron brass timber post plank heart char".split())
woods = _lib["woods"] | {wood, bark, oak}
slots = {}


@contextmanager
def finish(name):
    """Override the finish of a group of faces. A nested detail keeps its own finish."""
    start = len(faces)
    yield
    for i in range(start, len(faces)):
        slots.setdefault(i, name)


def reset(name):
    faces.clear()
    slots.clear()
    rng.seed(name)
