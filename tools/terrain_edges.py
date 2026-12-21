"""Build fitted winter, wetland and volcanic scenery using shared stone and timber parts."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import bark, leaf, radial, straw, vec
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import up
from stone_scenery import ashlar, block, bone, curtain, debris, export, slate
from terrain_formations import Formation, basalt, coal, ice, snow

frost, white = vec(ice), vec(snow)
char, clinker = vec(coal), vec(basalt)
rust = vec([.48, .136, .043])
rush = vec([.343, .442, .083])


def reeds(p, x, z, height, colour, count=10):
    for i in range(count):
        d = radial(i*2.4)
        foot = vec([x, -.16 if p.tidal else 0., z])+d*p.rng.uniform(.012, .143)
        tip = foot+d*.064+up*(height*p.rng.uniform(.48, 1.16)-foot[1])
        p.stem(foot, tip, .019, colour*p.rng.uniform(.62, 1.4), 4, .005)
        if i%3 == 0:
            p.stem(tip-up*.1, tip+up*.04, .027, rope, 5, .017, True)


def snag(p, x, z, h, wood, crown):
    foot = vec([x, 0., z])
    fork = foot+vec([.082, h*.61, -.051])
    p.stem(foot-up*.16, fork, .104, wood, 8, .075, True)
    for i in range(6):
        d = radial(i*2.4)
        p.stem(foot+up*.19, foot+d*.31-up*.07, .063, wood, 5, .022)
        bend = fork+d*.169+up*(.116+.069*sin(i))
        tip = bend+d*.084+up*p.rng.uniform(.038, .263)
        p.stem(fork, bend, .047, wood, 5, .032)
        p.stem(bend, tip, .034, wood, 5, .009, True)
        if crown is not None:
            p.tuft(bend+up*.046, vec([.156, .089, .129]), crown, 5, 2)


def log_stack(p, x, z, count, colour, base):
    for j in range(count):
        for i in range(count-j):
            dz = z+(i-(count-j-1)/2)*.098
            y = base+.05+.086*j
            p.stem((x-.335, y, dz), (x+.335, y, dz), .052, colour, 7, cap=True)


def winter(p, kind):
    if kind == "brush":
        p.rock(0, 0, .39, .283, .093, "block")
        for i in range(3):
            reeds(p, (i-1)*.177, .086*sin(i*4), .48-i*.08, frost, 8)
    elif kind == "slab":
        for i in range(4):
            p.rock(.11*(i-2), .145*(i-1.6), .368, .204, .164+i*.067, "block", .141, -.29)
    elif kind == "blister":
        p.rock(0, 0, .37, .392, .384, "round", sides=16)
        p.ring(11, "fin", .351, .115, .138)
    elif kind == "mushrooms":
        for x, z, h in ((-.17, -.168, .494), (.18, -.07, .32), (-.114, .183, .227)):
            p.rock(x, z, .159, .143, h, "mushroom")
            p.tuft(vec([x, h, z]), vec([.206, .116, .183]), white, 8, 4)
    elif kind == "brine":
        p.ring(9, "fin", .103, .091, .318)
        p.rock(0, 0, .11, .131, .477, "fang")
    elif kind == "birch":
        snag(p, -.093, .05, .69, white*.77, white)
        reeds(p, -.18, .16, .27, bark)
    elif kind == "pressure":
        for j in range(2):
            for i in range(9):
                p.rock((i-4)*.183, .187*j-.116, .166, .128, p.rng.uniform(.21, .614)-j*.111,
                       "fin", .149, .62-j*.71, sides=7)
    elif kind == "fence":
        for i in range(5):
            x = (i-2)*.354
            beam(p, (x, 0, -.207), (x, .512, .129), .056, .064, bark)
            beam(p, (x, 0, .237), (x, .469, .102), .056, .064, oak)
        for i in range(5):
            p.box(0, .064+i*.089, -.144+i*.059, 1.652, .063, .045, oak)
        for i in range(9):
            p.tuft(vec([.18*(i-4), .026, .174]), vec([.245, .109+.079*sin(i), .151]), white)
    elif kind == "sledge":
        for i in range(2):
            p.hoop(vec([.452, .17+.053*i, .016]), .139, .032, rope)
        for z in (-.194, .194):
            beam(p, (-.736, .059, z), (.546, .059, z), .062, .094, bark)
            beam(p, (.54, .061, z), (.768, .27, z), .062, .082, bark)
            beam(p, (-.55, .058, z), (-.747, .538, z), .042, .054, oak)
            p.box(-.05, .231, z, 1.106, .052, .044, oak)
        for i in range(10):
            p.box(-.542+i*.11, .096, 0, .098, .049, .502, oak)
        for x in (-.332, .081, .336):
            p.tuft(vec([x, .265, 0]), vec([.26, .174, .214]), rope if x < 0 else frost*.59)
            p.tuft(vec([x, .391, 0]), vec([.217, .076, .179]), white)
            for z in (-.167, .167):
                beam(p, (x, .129, z), (x, .412, z*.74), .041, .04, dark)
    elif kind == "cutters":
        for i in range(3):
            for j in range(3-i):
                block(p, -.546+j*.362+i*.143, i*.208, -.35, .354, .21, .526, frost)
        for x in (-.66, -.236, .19):
            p.box(x, 0, .364, .382, .13, .394, frost)
            p.box(x, .13, .364, .353, .012, .383, white)
        for z in (-.42, .24):
            p.stem((.543, 0, z), (.543, .803, z), .046, oak, cap=True)
        beam(p, (.543, .772, -.548), (.543, .772, .388), .081, .063, bark)
        for i in range(5):
            p.box(.537, .201, -.319+i*.121, .051, .535, .063, iron)
            p.box(.537, .727, -.319+i*.121, .174, .056, .055, oak)
    elif kind == "icefall":
        for j in range(3):
            for i in range(6):
                x, z = (i-2.5)*.242, .423*(j-1)
                h = 1.256-.418*j+.118*cos(i)
                p.rock(x, z, .223, .285, h, "pillar", -.046)
                for k in range(3):
                    a = vec([x+.081*(k-1), h*.947, z+.205])
                    p.stem(a, a-up*p.rng.uniform(.219, .446), .074, frost, 6, .015)
    elif kind == "tower":
        for j in range(9):
            for i in range(14):
                if j >= [7, 8, 4, 2, 1, 3, 5, 5, 8, 9, 7, 5, 3, 6][i]:
                    continue
                a = (i+.5*(j%2))*tau/14
                block(p, .554*cos(a), j*.147, .554*sin(a), .249, .148, .191,
                      slate if j%4 else ashlar, tau/4-a)
        curtain(p, [4, 3, 2, 2], .711, -.171, .18, .154, .223, slate)
        for i in range(12):
            p.tuft(radial(i*tau/12)*.628+up*.05, vec([.441, .168, .249]), white)
        debris(p, -.83, .197, .347, 24)
    else:
        raise ValueError(kind)

def staging(p, x, z, count, length, y=.206):
    for i in range(count):
        u = x+(i-(count-1)*.5)*.136
        p.box(u, y, z, .13, .054, length*p.rng.uniform(.934, 1.058), oak*p.rng.uniform(.68, 1.45))
    for sign in (-1, 1):
        for end in (-1, 1):
            u, v = x+sign*(count-1)*.066, z+end*length*.42
            p.stem((u, -.332, v), (u, y+.184, v), .047, bark, 7, cap=True)


def tidal(p, kind):
    if kind in ("arrowhead", "lotus"):
        for i in range(8):
            foot = radial(i*2.4)*(.143+.124*sin(i))
            tip = foot+up*(.288+.139*cos(i*3))
            p.stem(foot-up*.177, tip, .013, leaf, 4)
            if kind == "lotus":
                p.tuft(foot+up*.039, vec([.136, .031, .142]), rush, 12, 3, .044)
                turned(p, tip, up, [(0, .018), (.086, .071), (.098, .062)], rope, 6, True)
                if i%2 == 0:
                    p.hoop(tip+up*.091, .065, .011, straw, 16)
            else:
                for j in range(3):
                    d = radial(i+j*tau/3)
                    a = tip-up*.131
                    b = a+d*.072
                    p.stem(a, b+up*.122, .036, rush, 4, .061)
                    p.stem(b+up*.122, b+d*.064+up*.246, .061, leaf*1.6, 4, .003)
    elif kind == "pollard":
        snag(p, -.053, .061, .803, bark, leaf)
        p.rock(0., 0., .272, .269, .091, "block")
    elif kind in ("bar", "midden"):
        bank = kind == "bar"
        p.rock(0., 0., .426, .216 if bank else .348, .093 if bank else .242, "round")
        for i in range(19):
            a = i*2.4
            r = p.rng.uniform(0, 1)
            h = (.115 if bank else .281)*(1-.59*r*r)
            foot = vec([.37*r*cos(a), h, (.19 if bank else .31)*r*sin(a)])
            p.tuft(foot, vec([.085, .064, .071]), bone if i%4 else slate, 8, 3)
        if not bank:
            for i in range(3):
                p.hoop(vec([.043, .319+i*.021, .049]), .095-i*.024, .023, bone, 16)
            reeds(p, -.137, -.126, .42, straw, 6)
    elif kind == "silt":
        for i in range(6):
            p.rock(.239*(i-2.5), 0, .268, .327-.035*i, .184-.021*i, "round")
            reeds(p, .216*(i-2.5), -.043, .584-.063*i, rush)
    elif kind == "kerb":
        for i in range(7):
            x = .248*(i-3)
            for j in range(2):
                block(p, x, -.186, j*.217-.125, .243, .289-.017*i, .215, ashlar, .026*i)
            block(p, x, -.169, -.254, .239, .39-.027*i, .094, slate, -.05)
        reeds(p, -.444, -.283, .449, rush)
    elif kind == "raft":
        for i in range(3):
            p.hoop(vec([.487, .191+i*.053, .049]), .139, .033, bark)
        for i in range(9):
            z = (i-4)*.066
            p.stem((-.724, .066, z), (.727, .066, z), .055, rope, 7, cap=True)
        for x in (-.468, .444):
            p.box(x, .106, 0, .059, .051, .679, bark)
        log_stack(p, -.117, .051, 4, straw*.73, .108)
        beam(p, (-.239, .131, -.287), (.874, .536, -.183), .038, .046, oak)
    elif kind == "ladders":
        for x in (-.756, 0, .756):
            for i in range(3):
                p.hoop(vec([x, .582+i*.048, 0.]), .093-i*.014, .029, rope)
            for dz in (-.26, .26):
                p.stem((x, -.257, dz), (x, .733, 0), .043, bark, 6, cap=True)
        for i in range(4):
            p.box(0, .238+i*.143, .143-i*.036, 1.612, .032, .046, rope)
        for i in range(16):
            x = (i-7.5)*.093
            beam(p, (x, .69, .082), (x+.055, p.rng.uniform(.136, .478), .233), .037, .059,
                 leaf*p.rng.uniform(.44, 1.27))
    elif kind == "pier":
        staging(p, -.399, 0, 6, 1.164)
        for i in range(3):
            p.hoop(vec([-.391, .292+i*.051, -.171]), .175, .032, rope)
        for j in (-.41, .399):
            beam(p, (-.506, .157, j), (.701, -.084, j), .096, .116, dark)
            p.stem((.725, -.341, j), (.842, .566, j-.129), .064, bark, 7, cap=True)
        for i in (0, 1, 3, 5):
            p.box(.071+i*.134, .127-i*.031, .043*sin(i), .121, .059, .964, oak)
    elif kind == "weir":
        for sign in (-1, 1):
            for i in range(3):
                p.hoop(vec([sign*.797, .417-i*.045, -.654]), .058, .026, rope)
            p.fence((sign*.797, -.197, -.654), (sign*.104, -.197, .393), .654, 9, True)
        turned(p, vec([0., .159, .212]), vec([0., 0., 1.]), [(0, .116), (.26, .249), (.61, .153)],
               rope, 14, True)
        for i in range(4):
            turned(p, vec([0., .159, .424+i*.108]), vec([0., 0., 1.]),
                   [(0, .271-i*.024), (.031, .271-i*.024)], bark, 14)
    elif kind == "kiln":
        for j in range(5):
            for i in range(15):
                a = (i+.5*(j%2))*tau/15
                if j > 2-2*sin(a):
                    continue
                block(p, .598*cos(a), -.207+j*.147, .598*sin(a), .249, .148, .224,
                      rust, tau/4-a)
        reeds(p, .287, .312, .671, rush, 19)
        p.rock(-.523, .309, .299, .29, .136, "round")
    elif kind == "rice":
        for i in range(4):
            p.rock((i-1.5)*.384, 0, .095, .846, .112, "block")
            for j in range(6):
                reeds(p, (i-1.5)*.384, .225*(j-2.5), .332, rush, 6)
        p.fence((-.739, -.199, -.744), (.742, -.199, -.744), .599)
    elif kind == "peat":
        staging(p, -.284, 0, 8, 1.301)
        for i in range(4):
            for j in range(4-i):
                for k in range(3):
                    p.box(-.676+j*.185+.088*i, .26+i*.091, k*.164-.431, .176, .089, .151,
                          dark*(.83+.14*k))
        for i in range(4):
            p.rock(.582, i*.321-.481, .257, .242, .197, "block")
            reeds(p, .683, i*.315-.447, .687, straw)
    elif kind == "keel":
        beam(p, (-1.229, .072, 0), (1.163, .072, 0), .143, .166, dark)
        for i in range(10):
            x = (i-4.5)*.237
            w = .643-.286*x*x
            for sign in (-1, 1):
                knee = (x, .174, w*sign*.66)
                beam(p, (x, .084, 0), knee, .075, .083, oak)
                beam(p, knee, (x, .574 if i%3 else .282, w*sign), .072, .077, bark)
                if i < 9:
                    beam(p, knee, (x+.237, .174, (.643-.286*(x+.237)**2)*sign*.66), .065, .139, oak)
        beam(p, (1.04, .056, 0), (1.387, .916, 0), .129, .142, bark)
        reeds(p, -.821, .336, .597, rush, 19)
    elif kind == "house":
        staging(p, -.384, 0, 12, 1.362)
        staging(p, .807, .201, 5, .744)
        for i in range(12):
            p.box(-1.073+.121*i, .255, -.169, .116, .615, .764, oak*(.643+.09*(i%4)))
        for sign in (-1, 1):
            for i in range(21):
                x = -1.213+i*.081
                beam(p, (x, 1.346, -.176), (x, .821, -.176+sign*.611), .086, .108,
                     rope*p.rng.uniform(.68, 1.136))
        p.box(-.817, .246, -.387, .231, 1.227, .243, rust)
        p.box(-.817, 1.457, -.387, .276, .085, .284, slate)
        log_stack(p, -.621, .443, 4, bark, .26)
        reeds(p, .887, -.562, .683, rush, 19)
    else:
        raise ValueError(kind)

def cinder(p, kind):
    if kind == "clinker":
        for i in range(5):
            p.rock(.139*(i-2), 0, .14, .283, .243+.073*sin(i), "block", .12, -.283)
    elif kind == "sulfur":
        p.colours[2] = [.914, .636, .042]
        p.ring(11, "block", .277, .119, .151, .48)
        debris(p, -.073, .246, .176, 12, straw)
    elif kind == "cast":
        snag(p, -.07, 0, .529, char, None)
        p.ring(5, "round", .223, .136, .127)
    elif kind == "vent":
        p.rock(0, 0, .34, .289, .159, "strata", sides=11)
        for i in range(5):
            foot = radial(i*2.4)*(.143+.079*sin(i))
            h = .46+.154*cos(i*4)
            turned(p, foot, up, [(0, .157), (h*.76, .079), (h, .096), (h, .051), (h*.66, .032)],
                   rust if i%2 else clinker, 8)
    elif kind == "teeth":
        for i in range(4):
            x = (i-1.5)*.177
            block(p, x, 0, .036*sin(i), .174, .148, .243, clinker)
            p.rock(x, 0, .081, .085, .483-.103*i, "fang", .126, sides=6, base=.116)
        debris(p, -.057, .184, .191, 8, char)
    elif kind == "glass":
        p.colours = np.array([coal, (.096, .064, .129), (.183, .175, .236)])
        for i in range(14):
            p.rock(.111*(i-6.5), .141*cos(i*3), .142, .161, .436+.246*sin(i*1.3),
                   "fin", .143, .46, sides=6)
    elif kind == "hedge":
        for i in range(5):
            snag(p, .326*(i-2), .046*sin(i), .45+.061*i, char, None)
            p.rock(.326*(i-2), 0, .221, .253, .224, "round")
    elif kind == "tube":
        for j in range(4):
            for i in range(9):
                if j == 3 and i in (3, 4, 5):
                    continue
                a = i*tau/16
                foot = vec([.493*cos(a), .493*sin(a), .368*(j-1.5)])
                p.tuft(foot, vec([.239, .239, .326]), clinker*p.rng.uniform(.68, 1.24), 8, 4, .21)
        debris(p, .319, .517, .34, 24, rust)
    elif kind == "dome":
        for j in range(6):
            r = .607-.014*j*j
            for i in range(14):
                a = (i+.5*(j%2))*tau/14
                if sin(a) > .839 or (j >= 3 and cos(a) > .06):
                    continue
                block(p, r*cos(a), j*.129, r*sin(a), r*.46, .134, .221, rust, tau/4-a)
        debris(p, .421, .238, .427, 29, clinker)
    elif kind == "dryer":
        for j in range(6):
            p.rock((j-2.5)*.234, 0, .166, .679, .149, "block")
        for z in (-.552, .552):
            for x in (-.594, .594):
                p.box(x, 0, z, .093, .868, .093, char)
        for j in range(3):
            y = .199+.252*j
            p.box(0, y, 0, 1.325, .067, 1.209, iron)
            for i in range(5):
                for k in range(4):
                    block(p, .208*(i-2), y+.066, .239*(k-1.5), .196, .116, .226,
                          rust*(.64+.193*j))
    elif kind == "wall":
        curtain(p, [8, 7, 5, 5, 2, 1], -1.196, -.279, .21, .134, .342, clinker, -.36, .033)
        curtain(p, [2, 3, 5, 6, 5, 7], .117, .123, .21, .134, .342, rust*.57, .342, -.046)
        for i in range(6):
            p.rock(.39*(i-2.5), .33, .238, .274, .379, "fin", -.16)
        debris(p, -.655, .345, .417, 31, clinker)
    elif kind == "casting":
        for i in range(4):
            block(p, -.846, .186*i, -.076, .744, .187, .863, clinker)
        turned(p, vec([-.846, .746, -.076]), up,
               [(0, .347), (.433, .269), (.452, .183), (.084, .112)], rust, 14)
        for j in (-1, 1):
            beam(p, (-.536, .578, -.076+j*.136), (.937, .146, -.076+j*.136), .114, .183, iron)
        beam(p, (-.523, .496, -.076), (.934, .062, -.076), .237, .089, rust)
        for i in range(6):
            x = .27*i-.279
            block(p, x, 0, -.076, .209, .435-.074*i, .449, clinker)
            for j in (-1, 1):
                block(p, x, 0, -.076+j*.531, .232, .132, .324, slate)
                p.box(x, .13, -.076+j*.531, .143, .025, .242, char)
    else:
        raise ValueError(kind)


# Footprint groups are also the authoring limits in the production brief.
FAMILIES = {
    "winter": (winter, "serac", "chalk_scree", {
        (1, 1): "brush slab blister mushrooms brine birch",
        (2, 1): "pressure fence sledge",
        (2, 2): "cutters icefall",
        (3, 2): "tower",
    }),
    "tidal": (tidal, "fen", "tilted_slate", {
        (1, 1): "arrowhead lotus pollard bar midden",
        (2, 1): "silt kerb raft ladders",
        (2, 2): "pier weir kiln rice peat",
        (3, 2): "keel house",
    }),
    "cinder": (cinder, "caldera", "basalt_pipes", {
        (1, 1): "clinker sulfur cast vent teeth",
        (2, 1): "glass hedge",
        (2, 2): "tube dome dryer",
        (3, 2): "wall casting",
    }),
}


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for prefix, (build, bed, texture, groups) in FAMILIES.items():
        for (w, h), kinds in groups.items():
            for kind in kinds.split():
                name = prefix+"_"+kind
                p = Formation("arete" if kind == "mushrooms" else bed, False)
                p.rng.seed(name)
                build(p, kind)
                # Allow 10% growth at placement and a 7.2 degree turn either way.
                # Small props can turn a full circle.
                x, _, z = np.abs([v[0] for v in p.vertices]).T
                scale = .444/np.hypot(x, z).max() if w == 1 else min(
                    .444*w/(x+.126*z).max(), .444*h/(z+.126*x).max())
                for i, (point, normal, uv, tint) in enumerate(p.vertices):
                    point = point*scale
                    if not p.tidal:
                        point[1] = max(0., point[1])
                    if prefix == "cinder":
                        # Ash settles on ledges. Keep vertical fractures dark under the lava light.
                        ash = max(0., normal[1])**2
                        tint = tint*(1.22-.38*ash)+vec([.38, .346, .315])*ash
                    p.vertices[i] = point, normal, uv, tint
                export(p, folder, name, 10000 if w == 3 else 1500*w*h, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
