"""Common tools, palette and seeded scene for the pickup workshops."""
import runpy
from math import cos, sin
from pathlib import Path

import numpy as np

lib = runpy.run_path(str(Path(__file__).with_name("mine-models.py")))
strip, rod, beam, stone, wheel, faces, rng, rand, color = (
    lib[k] for k in "strip rod beam stone wheel faces rng rand color".split())
oak, bark, honey, dark = "ae7043", "593325", "edb970", "291b1c"
gold, bronze, silver, iron = "ffca51", "c18239", "dbe6f8", "596273"
navy, blue, ruby, bone = "193563", "165cdc", "b70e31", "e7d2a3"
flame = "ff7710"
sides = (-1, 1)


def rotate(start, angle, axis=1, pivot=(0, 0, 0)):
    a, b = (axis+1) % 3, (axis+2) % 3
    rot = np.eye(3)
    rot[a, a] = rot[b, b] = cos(angle)
    rot[a, b], rot[b, a] = -sin(angle), sin(angle)
    for i in range(start, len(faces)):
        pts, *finish = faces[i]
        faces[i] = ((np.asarray(pts)-pivot) @ rot.T + pivot, *finish)


def box(x, y, z, w, h, d, c):
    beam((x-w/2, y, z), (x+w/2, y, z), h, c, d/h)
