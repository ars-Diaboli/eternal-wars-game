"""Base recruit workshops. +Z recruitment gates on BB/BA and BBB/BAB.

At 15 m, 2560×1440, fit about 2.4 × 1.6 m of ground, 1.5–2.25 m high
(~150 × 120 px). Aim for 6,400 travel triangles, cap 12,000 or the lower
screen budget. Six-cell planning allowance 54,000–76,500. Compact sites fit
1.65 × 1.65 m, 1.4–1.95 m high (~110 × 125 px, four cells 36,000–48,000).
Keep the 2 px² review, 6,400 travel target and 12,000 site ceiling for both.
"""
from functools import partial

import dwelling_parts
import dwelling_academy
import dwelling_ashen
import dwelling_fire
import dwelling_forest
import dwelling_neutral
import dwelling_outlands
import site_lodges as court
from site_architecture import haven, taper, turret
from site_art import m
import town_dawn_quarters as dawn
import town_haven as parish


# Width, height, back and front of the town shell, including its forecourt.
HAVEN = {
    "monk": (1.39, 2.35, -.92, .38),
    "griffin": (1.83, 2.09, -.92, .61),
    "lancer": (2.32, 1.99, -.92, .74),
    "paladin": (2.13, 2.31, -.92, .37),
    "radiant-spirit": (2.37, 2.46, -.92, .79),
}


def town_shell(key, fit, x=0):
    dwelling_parts.fit(partial(dawn.dwelling_shell, key, compact=True), *fit, x=x)


def cloister(s):
    """Low, open arcades on either side of the abbey bell tower."""
    for j in range(3):
        x = s*(.68+j*.32)
        m.box(x, 0, -.19, .104, .67, .13, haven.wall)
        m.box(x, .05, -.19, .154, .14, .16, haven.foot)
        m.box(x, .51, -.19, .135, .083, .16, haven.trim)
        if j:
            m.arch(x-.16*s, .57, -.19, .16, 7, parish.stone, .062)
    m.box(s*.96, 0, -.72, .82, .76, .12, haven.foot)
    m.roof(s*.95, -.44, .91, .78, .74, .31, dawn.clay, lean=True)


def arms(x, pikes):
    """A low rack facing the road. Leave daylight between the weapons."""
    for dx in (-.26, .26):
        m.box(x+dx, 0, .32, .078, .74, .09, m.post)
        m.beam((x+dx, .57, .32), (x+dx, 0, .02), .061, m.timber)
    for y in (.16, .54):
        m.box(x, y, .32, .65, .081, .088, m.wood)
    for j in (-1, 0, 1):
        u = x+j*.14
        if pikes:
            h = 1.24-.15*abs(j)
            tip = (u+j*.08, h, .34)
            m.rod((u, .03, .34), tip, .023, m.oak, 6)
            taper(tip, (tip[0]+j*.02, h+.21, .34), .066, .003, "d7e1ea", 5)
        else:
            taper((u, .57, .36), (u, .074, .36), .047, .004, "d7e1ea", 4)
            m.box(u, .55, .36, .141, .033, .04, m.brass)
            m.box(u, .58, .36, .033, .15, .043, m.bark)
    m.barrel(x-.17, .61, .095, 0)


def stoop(x, width, z, courses):
    """Split treads, a low string wall and worn stones at the foot."""
    for i in range(courses):
        y = .051*(courses-i)
        half = width*.5+.019*i
        joint = m.rand(-.13, .13)
        for s in (-1, 1):
            m.box(x+(joint+s*half)/2, 0, z+.118*i, half-s*joint-.005, y, .122, m.pick(parish.stone), .036)
            m.box(x+s*(half+.063), 0, z+.118*i, .126, y+.117, .132, m.pick(parish.stone), .031)
            m.box(x+s*(half+.063), y+.111, z+.118*i, .146, .045, .136, haven.trim, .023)
    for i in range(8):
        m.rubble(x+m.rand(-width*.73, width*.73), 0, z+courses*.118, .068, m.rand(.032, .077), m.pick(m.granite))


def hitching_rail(x, z, width):
    for side in (-1, 1):
        u = x+side*width*.46
        m.box(u, .001, z, .077, .425, .084, m.bark)
        m.box(u, .369, z, .093, .032, .101, m.iron)
        m.beam((u, .19, z), (u-side*.134, .33, z), .055, m.post)
    m.box(x, .294, z, width+.093, .081, .085, m.oak)
    m.box(x, .111, z, width, .052, .052, m.post)


def small_site(key):
    for j in range(18):
        x, z = (m.rand(-.83, -.16), m.rand(.69, .84)) if j%2 else (-.83, m.rand(-.75, .74))
        m.rubble(x, 0, z, m.rand(.057, .104), m.rand(.054, .15), m.pick(m.granite))
        m.stone(x+.03, 0, z+.04, .058, m.rand(.047, .11), m.pick(m.moss), n=5)
    # Keep the workshop on the left. The mast stands on the rear roof, clear of the door.
    if key == "footman":
        town_shell(key, (1.21, 1.61, -.93, .38), .282)
        m.box(-.55, 0, -.468, .56, .91, .70, m.timber)
        m.roof(-.562, -.323, .706, .97, .81, .38, dawn.clay, lean=True)
        for x in (-.81, -.288):
            m.box(x, 0, .081, .071, .87, .084, m.bark)
            m.beam((x, .54, .08), (x, .87, -.22), .076, m.post)
        for i in range(7):
            m.box(-.59, .203*i, -.536, .189, .205, .18, m.pick(parish.stone))
        m.box(-.59, 1.42, -.536, .226, .079, .23, haven.foot)
        m.box(-.59, 1.5, -.536, .126, .012, .13, m.char)
        arms(-.493, False)
        stoop(.31, .48, .302, 4)
        for x in (-.03, .653):
            m.box(x, .15, .437, .068, .664, .067, m.post)
            m.beam((x, .568, .442), (x, .859, .238), .048, m.timber)
        m.roof(.31, .338, .791, .331, .808, .194, dawn.clay, lean=True)
    elif key == "pikeman":
        town_shell(key, (1.32, 1.83, -.93, .324), .22)
        for j in range(9):
            m.box(.22+(j-4)*.098, 1.354, -.34, .095, .023, .81, m.pick((m.wood, m.timber)))
        m.box(.43, 1.38, -.41, .28, .029, .23, m.char)
        m.wall(-.64, -.85, .86, 7, along_z=True)
        for j in range(4):
            m.box(-.64, .73, -.76+.224*j, .19, .23, .144, m.pick(parish.stone))
        arms(-.535, True)
        stoop(.278, .481, .313, 4)
        for i in range(8):
            x = .28+(i-3.5)*.069
            m.box(x, .149, .63, .065, .363, .074, m.pick((m.post, m.wood)))
        m.beam((.016, .198, .674), (.539, .451, .674), .043, m.timber)
        m.box(.28, .478, .63, .625, .055, .094, m.iron)
    elif key == "zealot":
        town_shell(key, (1.434, 1.86, -.93, .318), .202)
        turret(haven, -.568, -.159, .245, 1.29, .75)
        court.brazier(haven, -.526, .516, .384)
        for x in (-.81, -.24):
            m.wall(x, .14, .689, 2, along_z=True)
        stoop(.285, .57, .262, 5)
    else:
        # Set the targets forward of the eaves so all three read from above.
        town_shell(key, (1.70, 1.136, -.745, .218))
        m.box(0, .05, -.835, 1.7, 1.09, .116, m.bark)
        m.roof(0, -.668, 1.818, .494, 1.099, .426, dawn.clay)
        for i in range(13):
            m.box((i-6)*.128, .053, -.766, .121, 1.05, .047, m.pick((m.timber, m.post)))
        m.table(-.516, .37, .711, .322, .382)
        for j in range(5):
            z = .268+j*.047
            m.rod((-.843, .433, z), (-.194, .433, z), .012, m.oak, 5)
            taper((-.282, .433, z), (-.186, .433, z), .016, .029, "a44232", 4)
        m.barrel(-.73, .638, .102, 0)
        for i in range(9):
            m.box(.407+(i-4)*.098, .007, .42, .093, .084, .73, m.pick((m.plank, m.timber)))
        hitching_rail(.382, .674, .827)
        m.barrel(.639, .422, .132, .066)


def haven_site(key):
    town_shell(key, HAVEN[key])
    for s in (-1, 1):
        if key == "monk":
            cloister(s)
        elif key == "griffin":
            for j in range(5):
                x, z = s*(.85+.08*j), -.43+j*.16
                m.stone(x, 0, z, .29, 1.21-.21*j, m.pick(m.granite))
                m.rubble(x, .03, z+.28, .18, .24, m.pick(m.moss))
        elif key == "paladin":
            court.buttress(haven, s*.94, .585, .765)
            court.brazier(haven, s*.94, .519, .78)
        elif key == "radiant-spirit":
            court.brazier(haven, s*.947, .624, .49)
        if key == "lancer":
            hitching_rail(s*.66, .789, .953)
        elif key == "monk":
            m.wall(s*.89, .042, .677, 4, along_z=True)
            for i in range(7):
                m.stone(s*m.rand(.87, 1.17), .12, m.rand(.1, .68), .135, m.rand(.19, .41), m.pick(m.moss))
        else:
            court.bank(haven, s, .21)
    court.edge_stones(haven)
    if key == "griffin":
        for j in range(9):
            m.box((j-4)*.135, .041, .611, .132, .117, .552, m.pick((m.plank, m.timber, m.wood)))
        for s in (-1, 1):
            m.box(s*.514, 0, .738, .108, .568, .102, m.post)
            m.beam((s*.515, .426, .744), (s*.728, .814, .05), .063, m.wood)
        m.barrel(-.351, .625, .119, .151)
    elif key == "lancer":
        m.table(0, .413, .857, .339, .372)
        for i in range(3):
            m.rod((-.66, .446+i*.039, .367), (.66, .446+i*.039, .455), .023, m.oak, 6)
            taper((.64, .446+i*.039, .455), (.839, .446+i*.039, .47), .048, .004, "dce6e6", 5)
        m.barrel(-.591, .409, .129, 0)
    elif key == "radiant-spirit":
        stoop(0, .84, .567, 3)
    else:
        stoop(0, .52 if key == "monk" else .85, .316, 5)


MODELS = {"dwelling.haven."+key: partial(haven_site, key) for key in HAVEN}
MODELS.update({"dwelling.haven."+key: partial(small_site, key) for key in ("footman", "pikeman", "zealot", "archer")})
for workshop in (dwelling_academy, dwelling_ashen, dwelling_fire, dwelling_forest, dwelling_neutral, dwelling_outlands):
    MODELS.update(workshop.MODELS)
