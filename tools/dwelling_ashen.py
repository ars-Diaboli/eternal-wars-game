"""Necropolis and Dungeon base quarters, with their gates facing +Z.

At 15 m, 2560 × 1440, fit about 1.65 × 1.65 m or 2.45 × 1.65 m, 1.53–2.47 m high.
Aim for 6,400 travel triangles at ~140–160 px. Cap at 12,000 or the lower
fitted limit, with the 2 px² review. Four-cell planning allowance 36–48k,
six-cell allowance 54–76.5k. Keep the highest surfaces behind the gate.
"""
from functools import partial
from math import cos, sin, tau

import numpy as np

from dwelling_parts import fit
from site_architecture import drum, lancet, necropolis, shadow, taper
from site_art import finish, m, pick, rand
import town_ashen_quarters as town
import town_dungeon as cave
import town_necropolis as grave


def steps(x, z, width, stone, rise=.23):
    """Split stone stringers framing a landing in the blocked approach."""
    for i in range(5):
        v = z+(.88-z)*(i+.5)/5
        depth = (.88-z)/5
        h = rise*(5-i)/5
        w = width+.018*i
        m.box(x, 0, v, w, h, depth, pick(stone), .031)
        for side in (-1, 1):
            u = x+side*(w+.099)/2
            m.box(u, 0, v, .103, h+.085, depth, pick(stone), .037)
            m.box(u, h+.081, v, .124, .041, depth, stone[-1], .016)


def scree(x, z, stone, height=.46):
    """A low bank falling away towards the road."""
    for i in range(5):
        m.stone(x+rand(-.079, .079), 0, z+.124*i, rand(.118, .173),
                height*(1-.18*i), pick(stone), n=6)
        for side in (-1, 1):
            m.rubble(x+side*rand(.12, .189), 0, z+.14*i,
                     rand(.064, .101), rand(.073, .164), pick(stone))


def beacon(x, z, height, colour=town.CYAN):
    """A caged funeral light on a battered stone plinth."""
    m.box(x, 0, z, .271, .126, .276, grave.BASALT[0], .032)
    taper((x, .115, z), (x, height, z), .13, .093, grave.ASHLAR[2], 6)
    drum(x, z, height-.037, .054, .143, grave.CAPS[1], 6)
    start = len(m.faces)
    fit(lambda: town._fire(0, 0, 0, colour), .258, .386, z-.12, z+.12, x)
    for vertices, _, _ in m.faces[start:]:
        vertices[:, 1] += height


def obelisk(x, z, height):
    m.box(x, 0, z, .344, .172, .357, grave.BASALT[1], .017)
    m.strip((x, .16, z), (x, height, z), pick(grave.CAPS),
            [(0, .205), (.07, .19), (.86, .115), (1, .003)], 4, tau/8)
    for i in range(6):
        m.box(x, .32+i*.105, z+.145-.006*i, .134-.011*i, .021, .049, shadow)
    for y in (.212, height*.807):
        m.box(x, y, z, .283 if y < .3 else .196, .05, .28 if y < .3 else .196, m.iron)


def skeleton():
    fit(partial(town._graves, False), 1.71, .648, -.765, .581)
    # A broken cemetery wall and the tall epitaph of the common grave.
    for i in range(7):
        for j in range(2+abs(3-i)):
            m.box((i-3)*.233, j*.121, -.78, .228, .128, .193, pick(grave.ASHLAR), .035)
    obelisk(-.374, -.576, 1.709)
    m.box(-.374, 1.046, -.575, .578, .113, .118, grave.CAPS[1])
    for i in range(7):
        x = -.787+i*.122
        m.strip((x, .03, .74), (x, rand(.41, .606), .74), m.iron,
                [(0, .022), (.79, .019), (.85, .046), (1, .002)], 5)
    for h in (.145, .321):
        m.beam((-.819, h, .74), (-.03, h, .74), .041, m.iron)
    steps(.406, .421, .406, grave.ASHLAR)


def zombie():
    fit(partial(town._vault, "zombie", False), 1.576, 1.718, -.904, .397, .106)
    steps(.242, .27, .468, grave.ASHLAR)
    # The mortuary's loading bier, canted lid and iron bands.
    for z in (.204, .646):
        for side in (-1, 1):
            m.beam((-.533+side*.193, 0, z), (-.533-side*.153, .315, z), .069, m.post)
    for i in range(4):
        m.box(-.53+(i-1.5)*.136, .297, .435, .13, .059, .786, m.timber)
    m.strip((-.566, .424, .074), (-.493, .417, .797), m.bark,
            [(0, .121), (.256, .19), (1, .113)], 6, aspect=.61)
    for z in (.281, .662):
        m.box(-.54+.1*z, .356, z, .396 if z < .3 else .31, .178, .039, m.iron)
    scree(-.625, -.543, grave.BASALT)


def ghoul():
    fit(partial(town._vault, "ghoul", False), 1.672, 1.573, -.873, .541, .065)
    steps(.227, .335, .498, grave.BASALT)
    scree(-.594, .154, grave.BASALT, .759)
    for i in range(11):
        x = -.717+i*.142
        m.stone(x, .892, .075, .152, .463-.632*x*x, pick(m.moss), n=6)
    for i in range(5):
        x = -.156+.107*i
        taper((x, .932, .344), (x+.014, .751-.053*abs(i-2), .357), .062, .004, town.IVORY)
    for x, z in ((-.398, .56), (-.639, .644)):
        m.rod((x, .121, z), (x+.058, .558, z-.103), .036, town.IVORY)
        m.stone(x+.058, .519, z-.098, .075, .108, town.IVORY)


def weaver():
    fit(partial(town._sanctum, "death-weaver", False), 1.604, 1.946, -.917, .412, .067)
    steps(.239, .286, .476, grave.CAPS)
    # Web strands are anchored in the broken masonry left of the stairs.
    scree(-.607, .177, grave.ASHLAR)
    for i in range(4):
        m.rod((-.746+i*.12, .23, .671), (-.427, 1.272, .253), .009, grave.CAPS[2], 4)
    for i in range(4):
        t = i*.176
        m.rod((-.746+.319*t, .23+1.042*t, .671-.418*t),
              (-.386-.041*t, .23+1.042*t, .671-.418*t), .008, grave.CAPS[2], 4)


def vampire():
    # Use the town's steep nave and its lower transepts with fewer masonry courses.
    def manor():
        town._chapel(necropolis, 3.74, 3.11, 4.23, 3.02)
        for i in range(-2, 3):
            lancet(i*.372, 3.24, .81, .318, 2.73-.451*abs(i), "9b4642")
        for s in (-1, 1):
            x = s*2.636
            for i in range(6):
                m.box(x, .506*i, -.599, 1.72, .503, 2.62, pick(grave.ASHLAR), .014)
            town._gable(x, -.599, 1.932, 2.968, 3.04, 1.758, necropolis)
            for dx in (-.311, .311):
                lancet(x+dx, .658, .716, .482, 2.029, "5e859b")
            taper((s*3.364, 0, .851), (s*3.364, 3.01, .851), .238, .131, grave.CAPS[1])
        town._masonry(-2.586, -1.087, .611, .602, 4.081, 1.826, grave.ASHLAR)
    fit(manor, 2.584, 2.361, -.892, .562)
    steps(0, .514, .491, grave.CAPS, .131)
    for s in (-1, 1):
        scree(s*.94, .195, grave.BASALT, .433)
        beacon(.594*s, .568, .506)


def wight():
    fit(partial(town._belfry, False), 1.542, 2.271, -.898, .492)
    steps(0, .34, .486, grave.ASHLAR)
    for s in (-1, 1):
        # Flying buttresses, cut away to reveal the open bell chamber.
        for z in (-.561, .223):
            x = s*.786
            m.box(x, 0, z, .29, .641, .248, pick(grave.ASHLAR), .049)
            m.box(x, .625, z, .326, .093, .284, grave.CAPS[0])
            m.beam((x, .616, z), (s*.552, 1.427, z), .146, grave.CAPS[1])
            m.beam((x, .269, z), (s*.55, .879, z), .112, grave.BASALT[0])
        scree(.663*s, .212, grave.BASALT, .353)


def knight():
    fit(partial(town._cavalry, False), 2.168, 1.957, -.895, .668)
    steps(0, .527, .646, grave.ASHLAR, .145)
    for s in (-1, 1):
        x = s*.941
        for v in (.387, .761):
            m.box(x, 0, v, .123, .745, .138, m.post)
            m.box(x, .634, v, .146, .066, .164, m.iron)
        m.box(x, .496, .57, .091, .114, .502, m.timber)
        # Heavy riding lances in a narrow fan, their tips higher than the rail.
        for i in range(3):
            tip = (s*(.817+.116*i), 1.036+.126*i, .518)
            m.rod((x, .06, .52), tip, .022, m.bark, 6)
            taper(tip, (tip[0]+s*(i-1)*.025, tip[1]+.261, tip[2]), .059, .003, cave.SILVER)
        scree(1.088*s, -.304, grave.ASHLAR)


def lich():
    fit(partial(town._sanctum, "lich", False), 1.913, 2.024, -.902, .585)
    steps(0, .408, .677, grave.ASHLAR)
    for s in (-1, 1):
        x = 1.046*s
        obelisk(x, -.366, 1.577)
        scree(x, .014, grave.BASALT, .614)
        beacon(s*.821, .573, .718)


def dragon():
    # Lay the skeleton across the yard, so its horned skull faces the road.
    def bones():
        start = len(m.faces)
        town._dragon(False)
        a = 1.239
        turn = np.array([[cos(a), 0, -sin(a)], [0, 1, 0], [sin(a), 0, cos(a)]])
        for i in range(start, len(m.faces)):
            vertices, tint, paint = m.faces[i]
            m.faces[i] = (vertices @ turn, tint, paint)
    fit(bones, 2.694, .908, -.818, .913)
    for i, h in enumerate((1.018, 1.864, 1.216, .713)):
        x = -.539+i*.411
        m.strip((x, 0, -.62), (x-.11, h, -.707), pick(grave.BASALT),
                [(0, .229), (.68, .164), (.82, .17), (1, .021)], 6, rough=.066)
    for j in range(6):
        z = .408+.079*j
        m.beam((-.334, .112, z), (.256, .091, z+.022), .063, town.IVORY)
    beacon(-.462, .623, .41)


def troglodyte():
    fit(partial(town._den, False, False), 1.805, 1.56, -.905, .516)
    steps(.367, .308, .431, cave.SLATE)
    scree(-.511, .143, cave.SLATE)
    for i in range(7):
        x, h = -.762+i*.108, rand(.223, .628)
        z = .53+.105*cos(i)
        m.rod((x, 0, z), (x-.031, h, z), .029, "a79c95", 5)
        m.strip((x-.031, h-.04, z), (x-.031, h+.118, z), pick(("964656", "724775")),
                [(0, .111), (.24, .134), (.816, .068), (1, .029)], 7)


def scout():
    fit(partial(town._watch, "scout", False), 1.421, 1.971, -.894, .349, .153)
    steps(.264, .247, .451, cave.SLATE)
    # An inclined ladder follows the exposed wall to the lookout deck.
    for x in (-.644, -.352):
        m.beam((x, 0, .636), (x, 1.373, .036), .044, m.post)
    for j in range(9):
        m.beam((-.687, .117+j*.149, .595-j*.065), (-.31, .117+j*.149, .595-j*.065), .036, m.wood)
    scree(-.665, -.343, cave.SLATE, .799)
    scree(-.47, .174, cave.SLATE, .21)
    for i in range(4):
        cave._shard(-.694, -.27+i*.107, .228, .119, .642-.095*i, -1.4, .078, i == 1)


def medusa():
    fit(partial(town._temple, False), 1.759, 1.731, -.893, .401)
    steps(.189, .295, .426, cave.SLATE)
    # A pale petrified sentinel on the left of the snake colonnade.
    x, z = -.544, .57
    for i in range(3):
        m.box(x, .088*i, z, .506-.054*i, .09, .458-.049*i, pick(cave.SLATE), .029)
    m.strip((x, .257, z), (x, .869, z), "aca49f",
            [(0, .192), (.46, .134), (.722, .11), (.876, .17), (1, .067)], 8, aspect=.68)
    m.stone(x, .815, z, .126, .244, "bab1a7")
    for s in (-1, 1):
        m.beam((x+.14*s, .758, z), (x+.22*s, .559, z+.084), .088, "948e8b")
    scree(-.614, -.108, cave.SLATE, .421)


def minotaur():
    fit(partial(town._labyrinth, False), 1.738, 1.606, -.915, .558)
    # Dark bronze gong suspended between the two horned gateposts.
    m.beam((-.362, .851, .431), (.358, .851, .431), .071, cave.BLACK)
    for s in (-1, 1):
        m.rod((s*.128, .854, .454), (s*.074, .664, .565), .019, town.IRON, 5)
    with finish("Alloy"):
        m.strip((0, .537, .506), (0, .537, .659), "976841",
                [(0, .21), (.41, .213), (.538, .146), (.829, .092), (1, .046)], 12)
    steps(.207, .422, .512, cave.SLATE)
    scree(-.642, .21, cave.SLATE, .497)


def raider():
    fit(partial(town._raiders, False), 2.39, 2.116, -.896, .762)
    # Two tracks meet at the central stall, with a notched hitching stone.
    for s in (-1, 1):
        for j in range(6):
            m.box(s*(.408-.03*j), .003, .216+.114*j, .408, .124-.014*j, .119, pick(cave.SLATE), .067)
        scree(1.091*s, .169, cave.SLATE, .416)
    m.box(0, 0, .606, .197, .482, .234, cave.BLACK, .043)
    m.box(0, .44, .606, .341, .081, .179, cave.SILVER, .043)


def mistress():
    fit(partial(town._watch, "shadow-mistress", False), 1.832, 2.359, -.9, .497)
    steps(0, .295, .557, cave.SLATE)
    for s in (-1, 1):
        scree(s*.923, .155, cave.SLATE, .647)
        for i in range(7):
            x = s*(.942+.113*sin(i))
            cave._shard(x, -.621+.196*i, .026, .199, 1.713-.181*i, s*1.25, .143, i%3 == 1)


def manticore():
    fit(partial(town._den, True, False), 2.483, 1.608, -.896, .833)
    # Bone-strewn lower jaw, angled inward to frame the black throat.
    for i in range(-4, 5):
        x, z = i*.167, .765-.011*i*i
        m.stone(x, 0, z, .138, .163+.013*i*i, pick(cave.SLATE), n=6)
        taper((x, .118, z), (.934*x, .213+.022*i*i, z-.046), .064, .006, town.IVORY)
    for s in (-1, 1):
        scree(1.101*s, -.133, cave.SLATE, .753)


def spectator():
    fit(partial(town._watch, "spectator", False), 1.683, 2.379, -.897, .539)
    steps(0, .318, .652, cave.SLATE)
    for s in (-1, 1):
        # Shorter faceted watchers flank the main lens in a hollow crescent.
        scree(s*.956, .127, cave.SLATE, .489)
        for i in range(3):
            x, z = s*(.921+.215*sin(i*1.23)), -.517+.49*i
            h = 1.298-i*.311
            m.strip((x, 0, z), (x, h, z), pick(cave.SLATE),
                    [(0, .191), (.762, .104), (.91, .158), (1, .13)], 6)
            cave._shard(x, z, h-.061, .138, .35, -s*1.17, .097, True)


def horror():
    fit(partial(town._rift, False), 2.143, 2.426, -.916, .638)
    for s in (-1, 1):
        scree(s*1.108, -.073, cave.SLATE, .846)
        for j in range(5):
            x = s*(.178+j*.131)
            z = .809-j*.078
            cave._shard(x, z, .006, .099, .251+.081*j, -s*1.296, .071, j == 2)
    m.box(0, 0, .603, .484, .179, .469, cave.BLACK, .056)


MODELS = {
    "dwelling.necropolis.skeleton": skeleton,
    "dwelling.necropolis.zombie": zombie,
    "dwelling.necropolis.ghoul": ghoul,
    "dwelling.necropolis.death-weaver": weaver,
    "dwelling.necropolis.vampire": vampire,
    "dwelling.necropolis.wight": wight,
    "dwelling.necropolis.dark-knight": knight,
    "dwelling.necropolis.lich": lich,
    "dwelling.necropolis.bone-dragon": dragon,
    "dwelling.dungeon.troglodyte": troglodyte,
    "dwelling.dungeon.scout": scout,
    "dwelling.dungeon.medusa": medusa,
    "dwelling.dungeon.minotaur": minotaur,
    "dwelling.dungeon.dark-raider": raider,
    "dwelling.dungeon.shadow-mistress": mistress,
    "dwelling.dungeon.manticore": manticore,
    "dwelling.dungeon.spectator": spectator,
    "dwelling.dungeon.shadow-horror": horror,
}
