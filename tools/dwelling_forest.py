"""Recruitment sites at 2560×1440, 15 m travel. The woodland and marsh
quarters keep their town trades, with the approach facing +Z.

BB/BA: 1.8 × 1.8 m, 1.53–1.95 m tall, about 115 × 135 px.
BBB/BAB: up to 2.74 × 1.8 m, 1.55–2.46 m tall, about 165 × 155 px.
Four/six cells plan for 42–48k / 63–81k. Target 6,400 travel triangles
with the 2 px² review. Limit the whole site to 12k or the lower fitted cap.
"""
from functools import partial
from math import cos, sin, tau

from dwelling_parts import fit
from site_architecture import bone, drum, horn, lancet, lantern, shell, swamp, sylvan, taper
from site_art import finish, m, pick, rand
from site_groves import limb, roots, tuft
import town_bestiary as marsh
import town_forest_quarters as forest
import town_sylvan as wood


# Width, height and forward limit. Leave the space below the boughs and
# at the mouths of the dens open for the approach from the neighbouring tile.
WOOD = {
    "pixie": (1.76, 1.68, .47),
    "satyr": (1.74, 1.78, .49),
    "blade-dancer": (1.81, 1.24, .45),
    "hunter": (1.82, 1.56, .26),
    "druid": (2.65, 1.32, .62),
    "pegasus": (2.72, 1.83, .38),
    "moon-doe": (2.54, 2.07, .72),
    "treant": (2.59, 2.46, .74),
    "fire-bird": (2.44, 2.38, .56),
}
MARSH = {
    "lizardman": (1.68, 1.77, .44),
    "kappa": (1.61, 1.57, .41),
    "shaman": (1.81, 1.94, .52),
    "mantis": (1.78, 1.72, .56),
    "basilisk": (2.63, 1.58, .77),
    "owlbear": (2.68, 1.81, .59),
    "gorgon": (2.61, 2.03, .61),
    "wyvern": (2.26, 2.41, .61),
    "hydra": (2.74, 1.91, .68),
}


def _walk(x, height, start, wet):
    """Split planks on trestles. The little lots bend round to the right,
    with a level landing at the gate and steps down to the road."""
    for sign in (-1, 1):
        a = (sign*.157, height-.076, start)
        b = (x+sign*.157, height-.076, .445)
        m.beam(a, b, .079, m.post)
        m.beam(b, (b[0], .044, .813), .072, m.bark)
    for i in range(7):
        t = i/6
        z = start+(.459-start)*t
        m.box(x*t, height-.061, z, .524, .062, (.459-start)/6-.004,
              pick((m.plank, m.timber, m.wood)))
    for j in range(4):
        z = .554+.097*j
        rise = height*(1-j/4)
        m.box(x, max(0, rise-.067), z, .55+.019*j, min(.067, rise), .095,
              pick((m.post, m.timber) if wet else wood._HEWN))
        if j in (0, 3):
            for s in (-1, 1):
                drum(x+s*.272, z, 0, height*(1-j/4)+.065, .043, m.post, 6)


def _bower(x, height, light, high):
    """Paired saplings bound into a pointed arch, or a low pair of
    lanterns where the antlers or carved wings frame the entrance."""
    for s in (-1, 1):
        u = x+s*.286
        m.rubble(u, 0, .48, .105, .233, sylvan.foot)
        top = height+(.557 if high else .261)
        path = [(u, .072, .482, .073), (u+s*.044, height+.206, .477, .054)]
        if high:
            path.extend([(u, top, .448, .047), (x+.139*s, top+.139, .426, .039),
                         (x-.126*s, top+.266, .394, .013)])
        wood._bough(path)
        lantern(u, top-.104, .526, .068, light)
        if high:
            taper((u, top-.173, .453), (u+.075*s, top+.173, .438), .043, .005, sylvan.trim)
        tuft(u, .113, .584, .097, wood._CROWN, 4)


def _grove(key):
    w, h, front = WOOD[key]
    small = w < 2
    fit(partial(forest._DWELLINGS[key], False), w, h, -.91, front)
    if key == "blade-dancer":
        # A long swallowtail marks the high end of the practice floor.
        taper((-.509, 0, -.553), (-.509, 1.699, -.553), .051, .022, m.post)
        with forest._at(-.509, 1.542, -.515, .24):
            wood._pennant(0, 0, 0, 2.75)
        taper((-.509, 1.61, -.553), (-.509, 1.794, -.553), .056, .005, sylvan.trim)
    elif key == "druid":
        # Stone lintels over the rear arc of the ring. The sun shaft
        # opens above the offering table, visible between the jambs.
        for s in (-1, 1):
            p = (s*.52, 1.067, -.761)
            m.beam((0, 1.21, -.802), p, .163, pick(m.granite))
            m.beam(p, (s*.958, .956, -.553), .153, pick(m.granite))
            limb([(s*.11, .559, -.153, .092), (s*.239, 1.109, -.144, .068),
                  (s*.113, 1.535, -.139, .037), (s*.22, 1.789, -.132, .011)], sylvan.trim)
        lantern(0, 1.29, -.146, .157, "9edfc3")
    elif key == "hunter":
        # Fletching bench beneath the left eaves, shafts laid across it.
        m.table(-.539, .422, .548, .337, .297)
        for i in range(4):
            z = .318+i*.063
            m.rod((-.842, .342, z), (-.24, .342, z), .017, m.oak, 5)
            taper((-.31, .342, z), (-.186, .342, z), .039, .004, bone, 5)
        m.barrel(-.702, .736, .107, 0)
    light = {"moon-doe": "c6e8cd", "druid": "9edfc3", "fire-bird": "ff9233"}.get(key, sylvan.light)
    x = .5 if small else 0
    height = .247 if small else .267
    _walk(x, height, .043 if small else .186, False)
    _bower(x, height, light, key not in ("moon-doe", "pegasus", "blade-dancer"))


def _stilt(kappa):
    """The marsh pier without the town's long straight stair. Bone ribs
    surround the hatchery, spear racks protect the thatched guard hut."""
    forest._pier(2.396, 1.268, 3.31)
    if kappa:
        forest._hatchery(False)
    else:
        forest._pavilion(0, 0, 1.379, 2.118, 2.171, swamp)
        drum(0, 0, 1.366, 2.16, 1.442, m.char)
        for i in range(1, 10):
            t = i*tau/10
            lancet(1.444*sin(t), 1.51, 1.444*cos(t), .64, 1.542, "f8b363", t)
        for s in (-1, 1):
            for i in range(5):
                x, z = (1.17+.349*i)*s, 2.171-.39*i
                p = (x, 2.682-.17*i, z)
                taper((x, 0, z), p, .137, .083, m.post)
                taper(p, (x+.149*s, p[1]+.852, z), .19, .009, bone)
            for y in (.774, 1.523):
                m.beam((s*1.181, y, 2.185), (s*2.569, y, .611), .166, m.timber)
    for s in (-1, 1):
        shell(s*1.417, 1.317, 1.95, .481)
        tuft(s*1.716, .021, 1.681, 1.101, marsh._MOSS)


def _cocoons():
    """Use a continuous ribbed carapace for each hanging egg case."""
    forest._pool(0, .162, 1.243, True)
    for i in range(6):
        a = 1.165+i*.791
        x, z = 1.876*sin(a), 1.771*cos(a)
        h = 3.473-1.22*cos(a)
        roots(x, z, .601)
        limb([(x, 0, z, .183), (x*1.172, h*.59, z*1.083, .151),
              (x, h, z, .126), (x*.543, h-.271, z*.519, .068)], "615733")
        tuft(x, h-.372, z, .697, marsh._MOSS)
        u, v = x*.547, z*.531
        with finish("Leaf"):
            m.strip((u, h-1.672, v), (u, h-.234, v), pick(marsh._MOSS),
                    [(j/8, .104+.291*sin(j*tau/16)) for j in range(9)], 8, rough=.078)
        for j in range(3):
            drum(u, v, h-1.264+.259*j, .063, .418-.062*abs(1-j), swamp.trim, 7)
        lantern(u, h-1.921, v, .228, swamp.light)


def _jetty(x, height, high):
    """Tusk-tipped mooring posts. Leave the den masks in full view."""
    y = height+(.446 if high else .148)
    for s in (-1, 1):
        u = x+s*.282
        drum(u, .498, 0, y, .061, m.post, 7)
        for h in (height-.067, y-.054):
            drum(u, .498, h, .045, .073, m.timber, 7)
        horn(u, y-.01, .498, s, .296, bone)
        if high:
            lantern(u, y-.198, .571, .067, swamp.light)
        m.beam((u, y-.083, .503), (u, height*.25+.057, .833), .047, m.bark)
    if high:
        m.beam((x-.387, y, .504), (x+.387, y, .504), .073, m.wood)


def _bayou(key):
    w, h, front = MARSH[key]
    small = w < 2
    if key in ("kappa", "lizardman"):
        draw = partial(_stilt, key == "kappa")
    elif key == "mantis":
        draw = _cocoons
    else:
        draw = partial(forest._DWELLINGS[key], False)
    fit(draw, w, h, -.91, front)
    x = .5 if small else 0
    height = {"kappa": .427, "lizardman": .441, "shaman": .332}.get(key, .228)
    _walk(x, height, .037 if small else .164, True)
    if key == "hydra":
        # A drowned lintel rests on a pair of fluted greenstone pillars.
        for s in (-1, 1):
            u = s*.311
            taper((u, .01, .531), (u, .833, .531), .093, .065, swamp.foot, 8)
            m.box(u, .764, .531, .198, .112, .197, swamp.trim)
            lantern(u, .921, .531, .091, swamp.light)
        m.box(0, .837, .531, .852, .101, .173, swamp.wall)
    else:
        _jetty(x, height, key in ("mantis", "lizardman", "wyvern"))
    if key in ("kappa", "lizardman"):
        with forest._at(-.514, 0, .484, .257):
            forest._pool(0, 0, 1.054, key == "kappa")
    if small:
        # Broken masonry and sedges on the bank opposite the landing.
        for i in range(3):
            u, v = -.737+.237*i, .722+.033*sin(i)
            m.rubble(u, 0, v, .096, rand(.073, .223), pick(marsh._BLOCK))
            tuft(u, .061, v, .102, marsh._MOSS, 4)


MODELS = {"dwelling.sylvan."+key: partial(_grove, key) for key in WOOD}
MODELS.update({"dwelling.swamp-bestiary."+key: partial(_bayou, key) for key in MARSH})
