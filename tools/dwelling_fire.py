"""Badland camps and volcanic workshops. Town quarters face +Z.

2560×1440 at 15 m, ~140–160 px equivalent side. Fit 1.65 × 1.65 m
or 2.4 × 1.6 m of ground, 1.5–2.4 m high. Target 6,400 travel triangles
with a 2 px² review. Limit 12,000 or the lower projected cap.
"""
from functools import partial
from math import cos, sin, tau

from dwelling_parts import fit
from site_architecture import bone, drum, shadow, taper
from site_art import finish, m, slots
from site_town_stronghold import stronghold_hide
import town_fire_quarters as town
from town_inferno import BASALT, BRONZE, EDGE, IRON
from town_stronghold import LOGS, trophy


# Width, height, front and lateral offset of each unupgraded town shell.
# Preserve space for the raised landing at (+.5,+.5) on the smaller sites.
CAMPS = {
    "goblin": (1.72, 1.54, .58, -.05),
    "harpy": (1.81, 1.79, .47, 0),
    "orc": (1.73, 1.63, .58, -.035),
    "wolf-rider": (1.73, 1.58, .63, -.018),
    "ogre": (2.43, 2.03, .41, 0),
    "centaur": (2.62, 1.78, .68, 0),
    "roc": (1.79, 2.39, .58, 0),
    "cyclops": (2.25, 2.07, .42, -.085),
    "behemoth": (2.72, 1.55, .81, 0),
}

WORKSHOPS = {
    "imp": (1.69, 1.55, .43, -.046),
    "horned-demon": (1.62, 1.78, .39, -.088),
    "hell-hound": (1.81, 1.18, .64, 0),
    "tormentor": (1.56, 1.81, .49, -.118),
    "succubus": (2.21, 2.21, .79, 0),
    "hell-charger": (2.53, 1.89, .73, 0),
    "pit-fiend": (2.31, 1.72, .46, -.09),
    "juggernaut": (2.58, 2.18, .68, 0),
    "devil": (2.34, 2.44, .85, 0),
}


def verge(half, stone):
    """Broken rock skirts on the flanks, tapering towards the road."""
    for s in (-1, 1):
        for i in range(10):
            x = s*(half-m.rand(.11, .26))
            z = -.74+i*.166
            r = m.rand(.065, .134)
            m.rubble(x, 0, z, r, r*m.rand(.42, 1.91), m.pick(stone))
        for i in range(5):
            m.rubble(s*(half-.13-.103*i), 0, m.rand(.714, .814),
                     m.rand(.039, .083), m.rand(.042, .098), m.pick(stone))


def boards(x, width, length=.53):
    """Two bearers carry a rough split-log landing."""
    for s in (-1, 1):
        u = x+s*width*.336
        m.rod((u, .061, .845-length), (u, .061, .836), .063, m.bark, 6)
    for i in range(6):
        z = .846-length*(i+.5)/6
        m.box(x+m.rand(-.023, .023), .097, z, width*m.rand(.94, 1.03),
              .072, length*.159, m.pick(LOGS), .046)


def perch(x, z, height, width):
    """Forked perch with hide markers under its crossbar."""
    for s in (-1, 1):
        m.rod((x, height*.58, z), (x+s*width*.39, height, z), .027, m.bark, 5)
    m.rod((x, 0, z), (x, height, z), .047, m.post, 7)
    m.rod((x-width/2, height, z), (x+width/2, height, z), .043, m.timber, 7)
    stronghold_hide(x, height-.025, z+.049, width*.7, height*.46, town.RUST)


def camp(line):
    width, height, front, x = CAMPS[line]
    fit(partial(town.QUARTERS[line], line, False), width, height, -.9, front, x)
    small = line in ("goblin", "harpy", "orc", "wolf-rider")
    verge(.89 if small else 1.35, town.OCHRE)
    if line == "goblin":
        # A low bench and pickled stores beside the cooking pot.
        m.table(.462, .621, .669, .293, .304)
        m.barrel(.748, .338, .113, 0)
        m.log_pile(-.524, .594, 3, .384, .073)
        for i in range(3):
            drum(.268+.166*i, .629, .337, .09, .057, m.pick(town.OCHRE), 7)
    elif line in ("harpy", "roc"):
        high = line == "roc"
        boards(.03 if high else .24, .93 if high else .817)
        for s in (-1, 1):
            if high:
                # The cliff narrows at its foot. Timber struts brace the roost.
                for j in range(6):
                    m.stone(s*(.868+.045*j), 0, -.54+.204*j, .211,
                            1.28-.157*j, m.pick(town.OCHRE))
                m.rod((s*1.04, .17, .624), (s*.586, 1.68, -.056), .063, m.bark, 7)
            perch(s*(.952 if high else .623), .514, (.88 if high else .656)+s*.121, .417)
        m.barrel(-.292, .674, .106, .164 if high else 0)
    elif line == "orc":
        # A rack of spare javelins across from the cleavers.
        boards(.423, .732, .38)
        for u in (-.762, -.192):
            m.box(u, 0, .591, .064, .75, .071, m.bark)
            m.beam((u, .522, .59), (u, 0, .289), .054, m.post)
        for y in (.16, .566):
            m.box(-.477, y, .585, .73, .08, .069, m.timber)
        for i in range(-2, 3):
            u, h = -.477+.104*i, 1.12-.084*abs(i)
            m.rod((u, .026, .651), (u+.038*i, h, .651), .02, m.wood, 5)
            taper((u+.038*i, h, .651), (u+.043*i, h+.187, .651), .051, .003, bone, 5)
    elif line == "wolf-rider":
        boards(.319, .811, .364)
        # Feed trough and old bones by the twin pens.
        for s in (-1, 1):
            m.box(-.48, .021, .654+s*.122, .65, .221, .054, m.timber)
            m.box(-.48+s*.296, .021, .654, .058, .217, .235, m.bark)
        m.box(-.48, .032, .654, .587, .117, .217, shadow)
        for i in range(7):
            u = -.712+.077*i
            taper((u, .16, .64), (u+.045, m.rand(.241, .348), .714), .043, .011, bone, 5)
    elif line == "centaur":
        boards(0, .966, .441)
        for s in (-1, 1):
            m.box(s*.431, 0, .715, .094, .536, .092, m.post)
            m.beam((s*.44, .27, .715), (s*.224, .434, .715), .053, m.bark)
            m.cords((s*.432, .477, .687), (s*.63, .574, .435), .021)
        m.box(0, .421, .715, 1.075, .086, .11, m.wood)
    elif line == "cyclops":
        # Stone sled on a short incline below the hoist.
        boards(0, 1.133)
        for s in (-1, 1):
            m.beam((s*.371, .189, .844), (s*.371, .36, .275), .085, m.oak)
            m.log_pile(s*1.073, .452, 3, .57, .079)
        for i in range(3):
            m.stone((i-1)*.236, .166, .51+.074*i, .166, m.rand(.241, .398), m.pick(town.OCHRE))
    elif line == "ogre":
        boards(0, 1.077)
        for s in (-1, 1):
            # Drum beaters leaning on the hide drums.
            m.rod((s*.26, .174, .74), (s*.764, .694, .39), .037, m.post, 7)
            m.stone(s*.745, .601, .39, .097, .173, bone)
            perch(s*1.09, -.303, 1.31, .346)
    else:
        # The great horned skull from the town lodge hangs above the pen.
        for s in (-1, 1):
            m.rod((s*.545, 0, .153), (s*.545, 2.023, .147), .081, m.post)
        m.box(0, 1.79, .15, 1.552, .129, .143, m.timber)
        start = len(m.faces)
        fit(partial(trophy, 1), 2.2, 1.19, .134, .634)
        for poly, _, _ in m.faces[start:]:
            poly[:, 1] += 1.106
        boards(0, .92, .361)


def grate(x, width, z, height):
    """Bronze-bound grating over a narrow strip of hot clinker."""
    m.box(x, 0, z, width, height-.06, .429, IRON)
    with finish("Glow"):
        m.box(x, height-.067, z, width*.77, .011, .386, "8c2c14")
    for i in range(7):
        m.box(x, height-.047, z+(i-3)*.063, width, .063, .042, m.iron)
    for s in (-1, 1):
        m.box(x+width*s*.492, .006, z, .062, height+.035, .492, BRONZE)


def workshop(line):
    width, height, front, x = WORKSHOPS[line]
    fit(partial(town.QUARTERS[line], line, False), width, height, -.898, front, x)
    verge(.89 if width < 2 else 1.35, BASALT)
    if line in ("tormentor", "pit-fiend"):
        # A short iron bridge joins the rim. Keep the cage or winch visible.
        small = line == "tormentor"
        u = .342 if small else 0
        grate(u, .568 if small else .836, .593, .239)
        for s in (-1, 1):
            v = u+s*(.292 if small else .424)
            drum(v, .724, 0, .521, .054, IRON, 6)
            drum(v, .724, .465, .072, .077, EDGE, 6)
            m.beam((v, .471, .725), (v-.111*u, .537, .242), .058, BRONZE)
    elif line in ("imp", "horned-demon"):
        # Slag curls over the lip and down into the casting trough.
        large = line == "horned-demon"
        u = -.142 if large else -.423
        high = .724 if large else .326
        for s in (-1, 1):
            m.beam((u+s*.117, high, .188), (u+s*.117, .191, .78), .096, IRON)
        with finish("Glow"):
            m.beam((u, high, .188), (u, .192, .77), .171, "a73117", .34)
        for i in range(5):
            m.box(.448, 0, .261+.125*i, .494+.038*i, .104*(5-i), .133, m.pick(BASALT), .06)
        drum(.793, .295, 0, .826, .069, BRONZE)
        taper((.793, .823, .295), (.796, 1.033, .328), .106, .008, IRON)
    elif line == "hell-hound":
        # Low kennel roof with a smoke vent and a three-bay pen gate.
        fit(partial(town.spire, 0, 0, 0, .673, 3.32), .397, 1.654, -.764, -.36, -.493)
        for i in range(4):
            u = (i-1.5)*.436
            m.box(u, .02, .626, .053, .48, .064, IRON)
        for i in range(15):
            m.box((i-7)*.084, .055, .628, .031, .355, .032, m.iron)
        for y in (.062, .397):
            m.box(0, y, .628, 1.39, .054, .062, BRONZE)
    elif line in ("hell-charger", "juggernaut"):
        grate(0, .768, .58, .156)
        if line == "juggernaut":
            # A load of ore waits at the twin drive wheels.
            m.crate(-.813, .534, .563, .447, "ore", .132)
            for s in (-1, 1):
                m.wheel_rim(-.814+s*.296, .16, .526, .149, 1, .073, 6)
        else:
            for s in (-1, 1):
                m.rod((s*.423, 0, .625), (s*.423, .607, .625), .053, IRON, 7)
                m.rod((s*.429, .435, .633), (s*.639, .358, .243), .034, BRONZE, 6)
            m.box(0, .41, .621, .951, .081, .085, BRONZE)
    else:
        # Dark basalt flanks make a broken sill beneath the court towers.
        for s in (-1, 1):
            for i in range(5):
                u, v = s*(.766+.104*i), .642-.132*i
                m.stone(u, 0, v, .173, m.rand(.312, .765), m.pick(BASALT))
            if line == "devil":
                taper((s*.968, .32, .454), (s*.924, 1.19, .524), .151, .076, IRON)
                taper((s*.924, 1.19, .524), (s*.688, 1.66, .563), .076, .008, BRONZE)
            else:
                m.rod((s*.934, .02, .536), (s*.934, 1.21, .536), .052, BRONZE, 7)
                stronghold_hide(s*.934, 1.152, .579, .427, .708, "8c2032")
    # Keep the orange flames legible over darker pools at travel zoom.
    for i, slot in slots.items():
        if slot == "Glow":
            poly, tint, paint = m.faces[i]
            m.faces[i] = poly, tint*(.44 if paint in ("b42512", "c13212", "cc3214") else .83), paint


MODELS = {"dwelling.stronghold."+line: partial(camp, line) for line in CAMPS}
MODELS.update({"dwelling.inferno."+line: partial(workshop, line) for line in WORKSHOPS})
