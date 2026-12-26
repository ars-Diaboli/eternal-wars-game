"""Build fitted winter, wetland and volcanic scenery using shared stone and timber parts."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import bark, blade, export as timber_export, leaf, radial, straw, vec
from landscape_finish import Landscape, sky_access, spray
from rock_weathering import weather
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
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


def drift(p, x, z, width, depth, h, base=0):
    # Long, low lee slopes, with a higher lip on the windward side.
    for i in range(3):
        p.tuft(vec([x+width*(i-1)*.52, base, z+depth*.18*sin(x*5+i)]),
               vec([width*.62, h*(.63+.32*i), depth*(.92-.13*i)]),
               white*(.83+.047*i), 11, 5, .065)


def scrub(p, centre, h):
    # Low, wind-trained birch. Dark scars mark joints in the pale bark.
    for i in range(5):
        d = radial(i*2.4)
        foot = centre+d*.106
        bend = foot+(up*.37+d*.134)*h
        tip = bend+(up*p.rng.uniform(.22, .58)+d*.24+radial(-.6)*.37)*h
        colour = white*p.rng.uniform(.39, .76)
        p.stem(foot, bend, .037, colour, 6, .024)
        p.stem(bend, tip, .023, colour, 6, .009)
        p.stem(bend, bend+(tip-bend)*.08, .026, dark, 6, .023)
        for k in range(4):
            fork = bend+(tip-bend)*(.17+.22*k)
            a = radial(i*1.7+k*2.4)*.142+up*p.rng.uniform(.08, .23)
            end = fork+(a+radial(-.6)*.19)*h
            p.stem(fork, end, .013, bark, 4, .005)
            p.stem(end, end+(up*.16+radial(-.6)*.18)*h, .006, dark, 4, .002)
            p.stem(end, end+a*.6*h, .006, dark, 4, .002)


def winter(p, kind):
    p.colours = np.array([[.079, .148, .183], [.212, .327, .384], [.48, .614, .66]])
    rng = p.rng
    if kind == "brush":
        drift(p, 0, 0, .344, .285, .11)
        for i in range(46):
            a = radial(i*2.4)
            foot = a*rng.uniform(.037, .28)
            bend = foot+up*rng.uniform(.095, .274)+a*.062
            tip = bend+up*rng.uniform(-.041, .254)+a*.074+radial(-.41)*.074
            p.stem(foot, bend, .012, bark, 4, .008)
            p.stem(bend, tip, .009, rope, 4, .003)
            if i%3 == 0:
                p.stem(tip, tip+(tip-bend)*.38, .016, straw*.53, 5, .011)
                p.stem(bend, tip+up*.019, .007, white, 4, .004)
    elif kind == "slab":
        for i in range(7):
            p.rock(.035*(i-3), .083*(i-3), rng.uniform(.194, .409), .142,
                   .081+.038*i, "block", .092, -.46, sides=8)
        for i in range(14):
            p.rock(.279*sin(i), .28*cos(i), .086, .071, rng.uniform(.043, .181),
                   "fin", .049, -.64, sides=5)
        drift(p, -.11, -.131, .222, .156, .105)
    elif kind == "blister":
        # A frost heave torn along an oblique seam.
        for i in range(9):
            a = tau*i/9
            p.rock(.169*cos(a), .137*sin(a), .214, .146, .264+.078*sin(a*2),
                   "round", -.12, -a, sides=8)
        for i in range(10):
            p.rock(.314*cos(i), .283*sin(i), .118, .096, rng.uniform(.048, .175),
                   "block", .034, i, sides=6)
        drift(p, .096, .211, .219, .142, .093)
    elif kind == "mushrooms":
        p.colours = np.array([char, slate*.54, slate])
        for x, z, h in ((-.17, -.168, .494), (.18, -.07, .32), (-.114, .183, .227)):
            p.rock(x, z, .184, .163, h, "round", -.042, sides=9)
            drift(p, x-.047, z, .163, .166, .076, h*.87)
        drift(p, .108, .165, .215, .137, .091)
    elif kind == "brine":
        for j in range(5):
            foot = radial(j*2.4)*(.071+j*.037)
            p.rock(foot[0], foot[2], .143, .124, .102, "block", sides=6)
            for i in range(7):
                axis = unit(up*rng.uniform(.28, 1.37)+radial(i*2.4))
                h = rng.uniform(.124, .29)*(1-j*.098)
                turned(p, foot+up*.05, axis, [(0, .016), (h*.68, .035), (h, .004)],
                       frost*rng.uniform(.52, 1.03), 5)
    elif kind == "birch":
        scrub(p, vec([-.108, 0, .054]), .681)
        drift(p, .013, .045, .363, .227, .121)
    elif kind == "pressure":
        for i in range(21):
            x = (i-10)*.077
            z = .083*sin(x*6)+rng.uniform(-.106, .079)
            h = (.56-.31*abs(x))*rng.uniform(.5, 1.31)
            p.rock(x, z, .167, .089, h, "pillar", -.48*h, .53+.29*sin(i), sides=6)
            p.rock(x, z+.186, .114, .097, h*.36, "block", .059, -.17, sides=5)
        drift(p, -.123, .212, .651, .134, .092)
        drift(p, .344, -.161, .396, .174, .148)
    elif kind == "fence":
        for i in range(5):
            x = (i-2)*.354
            beam(p, (x, 0, -.207), (x, .512, .129), .056, .064, bark)
            beam(p, (x, 0, .237), (x, .469, .102), .056, .064, oak)
            for j in range(4):
                p.hoop(vec([x, .414+j*.019, .089]), .061, .012, rope, 7)
        for i in range(5):
            y, z = .064+i*.089, -.144+i*.059
            beam(p, (-.818, y, z), (.139, y-.024, z), .045, .062, oak)
            beam(p, (.151, y-.028, z), (.822, y-.046*(i%3), z), .046, .059, bark)
        drift(p, -.106, .201, .697, .165, .257)
        drift(p, .311, -.194, .477, .167, .134)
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
        for i in range(5):
            p.box(-.256, .146+i*.059, 0, .524, .056, .361, oak*(.77+.08*i))
        for x in (-.448, -.094):
            for z in (-.19, .19):
                p.box(x, .136, z, .044, .318, .025, iron)
            p.box(x, .438, 0, .044, .016, .412, iron)
        for i in range(4):
            p.tuft((.209, .231+i*.041, .086*sin(i)), [.182, .096, .128], rope*.68, 9, 4)
        drift(p, -.262, -.076, .237, .161, .057, .451)
        drift(p, -.187, .208, .518, .135, .111)
        for sign in (-1, 1):
            for i in range(4):
                p.hoop(vec([.31, .178+i*.014, sign*.178]), .041, .009, rope, 7)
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
            x = .537+.041*sin(i)
            beam(p, (x, .052, -.319+i*.121), (.537, .73, -.319+i*.121), .032, .044, iron)
            for j in range(9):
                p.box(x+.024, .077+j*.038, -.319+i*.121, .025, .019, .023, iron)
            p.box(.537, .727, -.319+i*.121, .174, .056, .055, oak)
        drift(p, -.312, -.517, .456, .171, .134)
        drift(p, .641, .162, .162, .432, .148)
        for i in range(24):
            p.rock(rng.uniform(-.793, .295), rng.uniform(-.136, .187), .082, .065,
                   rng.uniform(.048, .159), "block", .039, i, sides=6)
    elif kind == "icefall":
        for j in range(3):
            for i in range(7):
                x, z = (i-3)*.204, .368*(j-1)+.094*sin(i*1.72)
                h = (1.194-.357*j)*(.87+.16*cos(i*1.7+j)+.21*x)
                p.rock(x, z, .207, .263, h, "pillar", -.136*h, -.33, sides=8)
                for k in range(6):
                    a = vec([x-.132*h+.041*(k-2), h*.913, z+.192])
                    r = rng.uniform(.021, .057)
                    p.stem(a, a-up*rng.uniform(.161, min(h*.87, .556)), r, frost, 6, .006)
        for i in range(16):
            p.rock(.092*(i-8), .596+.089*sin(i), .161, .157,
                   rng.uniform(.093, .284), "block", .059, i, sides=6)
        drift(p, .184, .645, .565, .178, .134)
    elif kind == "tower":
        courses = [7, 8, 4, 2, 1, 3, 5, 5, 8, 9, 7, 5, 3, 6]
        for j in range(9):
            for i in range(14):
                if j >= courses[i]:
                    continue
                a = (i+.5*(j%2))*tau/14
                block(p, .554*cos(a), j*.147, .554*sin(a), .249, .148, .191,
                      slate if j%4 else ashlar, tau/4-a)
        curtain(p, [4, 3, 2, 2], .711, -.171, .18, .154, .223, slate)
        for i in range(7):
            a = i*tau/7
            drift(p, .642*cos(a), .632*sin(a), .365, .244, rng.uniform(.097, .284))
        for i in range(6):
            beam(p, (-.318+.094*i, .047, .491-.153*i),
                 (.396*cos(i*2.7), .389+.11*i, -.407+.125*sin(i)),
                 .082, .076, bark)
        for i in range(19):
            block(p, rng.uniform(-.347, .347), .046*(i%3), rng.uniform(.097, .713),
                  .242, .139, .144, slate, i, .086)
        for j in (0, 1, 8, 9, 10, 13):
            a = (j+.13)*tau/14
            ledge = .147*courses[j]
            p.tuft((.554*cos(a), ledge, .554*sin(a)), [.161, .048, .129], white, 8, 4)
        for i in range(28):
            a = (i%2*4.6)+rng.uniform(-.191, .268)
            foot = radial(a)*.624+up*(.891+.081*sin(i))
            p.stem(foot, foot-up*rng.uniform(.106, .436), .027, frost, 5, .004)
        debris(p, -.83, .197, .347, 24)
    else:
        raise ValueError(kind)


def rime(p):
    points, normals, uv, tint = map(np.array, zip(*p.vertices))
    x, y, z = points.T
    sky = sky_access(points, p.faces)
    wind = np.sin(12*z+3*x+.43*np.sin(23*x))
    cold = tint[:, 2] >= tint[:, 0]*.98
    # Keep blue in the thickness of fractured ice and off the fresh snow.
    tint[cold] = tint[cold]*[.59, .643, .681]+[.026, .046, .062]
    deposit = np.clip((normals[:, 1]-.46)*2+wind*.21, 0, 1)*sky
    deposit *= np.where(cold, 1., .39)
    tint += deposit[:, None]*([.818, .862, .887]-tint)
    tint *= (.62+.33*sky+.053*wind)[:, None]
    tint *= (.71+.29*np.clip(y*11, 0, 1))[:, None]
    p.vertices = list(zip(points, normals, uv, tint))


def staging(p, x, z, count, length, y=.206):
    for i in range(count):
        u = x+(i-(count-1)*.5)*.136
        p.box(u, y, z, .13, .054, length*p.rng.uniform(.934, 1.058), oak*p.rng.uniform(.68, 1.45))
    for sign in (-1, 1):
        for end in (-1, 1):
            u, v = x+sign*(count-1)*.066, z+end*length*.42
            p.stem((u, -.332, v), (u, y+.184, v), .047, bark, 7, cap=True)


def rushes(p, x, z, height, colour, count=10):
    for i in range(count):
        d = radial(i*2.4)
        foot = vec([x, -.147, z])+d*p.rng.uniform(.016, .129)
        tip = foot+d*height*.267+up*(height*p.rng.uniform(.49, 1.21)+.147)
        tint = colour*p.rng.uniform(.42, 1.09)
        p.stem(foot, tip, .011, tint, 4, .005)
        for j in range(3):
            start = foot+up*(.106+.052*j)
            end = .36*start+.64*tip+radial(i+j*2.4)*height*.33
            blade(p, start, end, .014, tint, 1.8)
        if i%4 == 0:
            p.stem(tip-up*.073, tip+up*.032, .019, bark, 5, .012, True)


def tidal(p, kind):
    p.colours = np.array([[.079, .066, .047], [.183, .157, .109], [.163, .191, .078]])
    rng = p.rng
    if kind in ("arrowhead", "lotus"):
        for i in range(9):
            foot = radial(i*2.4)*(.172+.132*sin(i))
            tip = foot+up*(.243+.124*cos(i*3))+radial(i)*.055
            p.stem(foot-up*.177, tip, .009, leaf, 5)
            if kind == "lotus":
                # V-shaped cleft in the pads, with the rim curled above the water.
                centre = foot+up*(.036+.018*sin(i))
                size = rng.uniform(.097, .172)
                for j in range(15):
                    arc = [centre+(radial(i+k*tau/16)+up*(.067+.073*sin(k*2)))*size for k in (j, j+1)]
                    p.face([centre, arc[1], arc[0]], leaf*rng.uniform(.51, .87))
                if i%3:
                    for j in range(14):
                        d = radial(j*2.4)
                        blade(p, tip, tip+d*(.086-.003*j)+up*(.021+.006*j),
                              .025, bone*vec([.95, .717, .793]), .54)
                    p.tuft(tip+up*.04, vec([.034, .032, .033]), straw*.69, 6, 3)
                else:
                    turned(p, tip, up, [(0, .014), (.053, .046), (.062, .037)], rope*.58, 8, True)
            else:
                for j in range(5):
                    d = radial(i+j*tau/5)
                    side = np.cross(d, up)
                    root = tip-up*.136
                    end = tip+d*.127+up*rng.uniform(.051, .214)
                    for sign in (-1, 1):
                        lobe = root+sign*.058*side+d*.036
                        p.face([root, lobe-up*.057, lobe+up*.061, end], leaf*rng.uniform(.51, 1.21))
                if i%3 == 0:
                    rushes(p, foot[0], foot[2], .366, rush, 6)
    elif kind == "pollard":
        snag(p, -.053, .061, .803, bark, None)
        for i in range(6):
            d = radial(i*2.4)
            base = vec([.029, .605+.069*sin(i), .01])+d*.169
            for j in range(4):
                spray(p, base, radial(i*2.4+.68*j)+up*(1.67-.67*j), rng.uniform(.163, .363),
                      leaf*rng.uniform(.45, 1.21), 11)
        p.rock(0., 0., .272, .269, .091, "block")
        rushes(p, -.164, .071, .338, rush)
    elif kind in ("bar", "midden"):
        bank = kind == "bar"
        p.rock(0., 0., .426, .216 if bank else .348, .093 if bank else .242, "round")
        for i in range(34):
            a = i*2.4
            r = rng.uniform(0, 1)
            h = (.091 if bank else .242)*(1-.68*r*r)
            foot = vec([.373*r*cos(a), h, (.19 if bank else .31)*r*sin(a)])
            size = rng.uniform(.023, .079)
            p.tuft(foot, vec([1., .48, .72])*size, slate*rng.uniform(.44, 1.45), 6, 3, .22)
            if not bank or i%3 == 0:
                for j in range(6):
                    d = radial(a+j*.39)
                    edge = foot+size*d
                    p.face([foot+up*.016, edge, edge+size*.39*np.cross(d, up)], bone*rng.uniform(.49, .85))
        rushes(p, -.117, -.126, .338, rush, 8)
    elif kind == "silt":
        for i in range(7):
            x = .212*(i-3)
            z = .086*sin(i)
            p.rock(x, z, .227, .251-.019*i, .157-.016*i, "round", -.062)
            rushes(p, x, z-.059, rng.uniform(.18, .576), rush, 14)
    elif kind == "kerb":
        for i in range(7):
            x = .248*(i-3)
            for j in range(2):
                block(p, x, -.186, j*.217-.125+.037*sin(i), .238, .289-.017*i, .215, ashlar*.63, .057*i)
            block(p, x, -.169, -.254, .239, .39-.027*i, .094, slate, -.05)
        rushes(p, -.444, -.283, .449, rush)
        for i in range(11):
            x = .148*(i-5)
            p.rock(x, .214, .135, .111, .071+.034*cos(i), "shale", .033, i, sides=6)
    elif kind == "raft":
        for i in range(3):
            p.hoop(vec([.487, .191+i*.053, .049]), .139, .033, bark)
        for i in range(9):
            z = (i-4)*.066
            p.stem((-.724+.058*sin(i), .066, z), (.727+.076*cos(i), .066, z), .044,
                   oak*p.rng.uniform(.63, 1.26), 7, .041, True)
        for x in (-.468, .444):
            p.box(x, .106, 0, .059, .051, .679, bark)
        for x in (-.511, -.424, .412, .489):
            for i in range(9):
                z = (i-4)*.066
                p.hoop(vec([x, .11, z]), .039, .009, rope, 8)
        log_stack(p, -.117, .051, 4, straw*.43, .108)
        for x in (-.43, .196):
            for j in range(2):
                beam(p, (x+.03*j, .088, -.207), (x+.03*j, .381, -.097), .021, .018, dark)
                beam(p, (x+.03*j, .381, -.097), (x+.03*j, .381, .167), .021, .018, dark)
                beam(p, (x+.03*j, .381, .167), (x+.03*j, .088, .269), .021, .018, dark)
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
            start = vec([x, .69, .082])
            for j in range(3):
                blade(p, start, start+vec([.086*sin(i+j), -rng.uniform(.24, .611), .139]),
                      .021, leaf*rng.uniform(.34, .86), 2.1)
    elif kind == "pier":
        staging(p, -.399, 0, 6, 1.164)
        for i in range(3):
            p.hoop(vec([-.391, .292+i*.051, -.171]), .175, .032, rope)
        for j in (-.41, .399):
            beam(p, (-.506, .157, j), (.701, -.084, j), .096, .116, dark)
            p.stem((.725, -.341, j), (.842, .566, j-.129), .064, bark, 7, cap=True)
        for z in (-.51, .483):
            rushes(p, .193, z, .378, rush, 17)
            beam(p, (-.737, .27, z), (-.09, .559, z), .041, .063, dark)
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
        for i in range(23):
            d = radial(i*tau/23)
            a = vec([d[0]*.115, .159+d[2]*.115, .212])
            b = vec([d[0]*.253, .159+d[2]*.253, .472])
            p.stem(a, b, .011, bark, 4)
            p.stem(b, vec([d[0]*.161, .159+d[2]*.161, .831]), .011, bark, 4)
        rushes(p, -.677, -.546, .457, rush)
    elif kind == "kiln":
        for j in range(5):
            for i in range(15):
                a = (i+.5*(j%2))*tau/15
                if j > 2-2*sin(a):
                    continue
                block(p, .598*cos(a), -.207+j*.147, .598*sin(a), .249, .148, .224,
                      rust, tau/4-a)
        for i in range(14):
            block(p, rng.uniform(-.347, .256), -.061, rng.uniform(.259, .679),
                  .197, .146, .143, rust*.57, rng.random()*tau, .063)
        rushes(p, .287, .312, .671, rush, 19)
        p.rock(-.523, .309, .299, .29, .136, "round")
    elif kind == "rice":
        for i in range(4):
            p.rock((i-1.5)*.384, 0, .095, .846, .112, "block")
            for j in range(6):
                rushes(p, (i-1.5)*.384+.052*sin(j), .225*(j-2.5), rng.uniform(.214, .441), rush, 8)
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
            rushes(p, .683, i*.315-.447, .687, straw)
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
        for i in range(8):
            x = (i-4.5)*.237
            for j in range(3 if i < 4 else 1):
                a, b = [vec([u, .211+j*.098, -(.643-.286*u*u)*(.673+.081*j)]) for u in (x, x+.237)]
                beam(p, a, b, .051, .088, oak*rng.uniform(.67, 1.12))
            if i%3 == 0:
                rushes(p, x, -.082, .369, rush, 12)
        beam(p, (1.04, .056, 0), (1.387, .916, 0), .129, .142, bark)
        rushes(p, -.821, .336, .597, rush, 19)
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
        for x in (-1.077, -.701, -.302, .087, .361):
            p.box(x, .237, .226, .061, .661, .054, dark)
        for x in (-.897, -.122):
            p.box(x, .493, .223, .239, .231, .052, dark*.43)
            for i in range(4):
                p.box(x+(i-1.5)*.054, .488, .25, .026, .236, .023, bark)
        for s in (-1, 1):
            for j in range(4):
                p.box(-.393, .871+.107*j, -.178+s*(.557-.128*j), 1.686, .05, .047, dark)
            for i in range(46):
                x = rng.uniform(-1.211, .425)
                p.stem((x, .966, -.176+s*.467), (x+.027, rng.uniform(.697, .808), -.176+s*.637),
                       .019, rope*rng.uniform(.51, .83), 4, .005)
        p.box(-.817, .246, -.387, .231, 1.227, .243, rust)
        p.box(-.817, 1.457, -.387, .276, .085, .284, slate)
        log_stack(p, -.621, .443, 4, bark, .26)
        rushes(p, .887, -.562, .683, rush, 19)
    else:
        raise ValueError(kind)


def burnt_stump(p, x, z, height, thickness):
    """Split, fire-killed stems with a broken crown and exposed root flares."""
    rng = p.rng
    foot = vec([x, 0, z])
    lean = radial(rng.random()*tau)*height*.21
    fork = foot+lean*.49+up*height*.44
    stump = fork+lean+up*height*.51
    p.stem(foot, fork, thickness*1.52, char, 8, thickness)
    p.stem(fork, stump, thickness, char*.81, 7, thickness*.55, True)
    for i in range(6):
        direction = radial(i*2.4+x)
        knee = foot+direction*thickness*1.72+up*height*rng.uniform(.09, .24)
        p.stem(fork, knee, thickness*.46, char*1.37, 5, thickness*.57)
        p.stem(knee, foot+direction*thickness*rng.uniform(2.4, 4.2),
               thickness*.58, char, 5, thickness*.14)
    for i in range(rng.randint(3, 5)):
        direction = radial(i*2.4+z)
        start = fork+(stump-fork)*rng.uniform(.02, .87)
        bend = start+(direction*.19+up*rng.uniform(.02, .34))*height
        end = bend+(direction*.16+up*rng.uniform(-.12, .29))*height
        p.stem(start, bend, thickness*.56, char, 5, thickness*.31)
        p.stem(bend, end, thickness*.33, char*1.32, 4, .006, True)
        if i%2 == 0:
            p.stem(bend, bend+(radial(i*2.4+1)*.14+up*.18)*height,
                   thickness*.23, char, 4, .004)


def cinder(p, kind):
    p.colours = np.array([char*1.25, [.216, .071, .035], [.166, .154, .143]])
    if kind == "clinker":
        for i in range(17):
            x, z = (i%5-2)*.141, (i//5-1.25)*.151
            lift = .062+.21*max(0, 1-abs(x+.71*z)*3.9)
            p.rock(x, z, p.rng.uniform(.092, .166), .158, lift*p.rng.uniform(.69, 1.21),
                   "block", -.42*lift, -.76+.31*sin(i), sides=7)
    elif kind == "sulfur":
        p.colours[2] = [.419, .352, .083]
        for i in range(19):
            a = i*5.64/19+1.98
            r = p.rng.uniform(.18, .32)
            p.rock(cos(a)*r, sin(a)*r*.83, .123, .113, p.rng.uniform(.083, .213),
                   "round", -.057, a, sides=6)
        debris(p, -.073, .246, .176, 12, straw*.47)
    elif kind == "cast":
        burnt_stump(p, -.056, 0, .643, .097)
        p.ring(8, "round", .223, .106, .094)
    elif kind == "vent":
        p.rock(0, 0, .34, .289, .159, "strata", sides=11)
        for i in range(5):
            foot = radial(i*2.4)*(.143+.079*sin(i))
            h = .376+.241*cos(i*4)
            axis = unit(up+radial(i*2.7)*.227)
            turned(p, foot, axis, [(0, .139), (h*.39, .104), (h*.76, .064), (h, .082),
                                  (h, .049), (h*.74, .027)], rust*.51 if i%2 else clinker, 9)
            for k in range(7):
                d = radial(k*tau/7)
                p.stem(foot+d*.105, foot+axis*h*p.rng.uniform(.62, 1.02)+d*.069,
                       .028, clinker*p.rng.uniform(.68, 1.32), 5, .012)
    elif kind == "teeth":
        # A buckled portcullis. Leave the straps attached to both snapped bars.
        for y in (.083, .198):
            beam(p, (-.38, y+.052, 0), (.391, y-.048, 0), .072, .057, iron)
        for i, h in enumerate((.526, .387, .474, .251, .328)):
            x = (i-2)*.146
            block(p, x, 0, .036*sin(i), .146, .107, .213, clinker)
            bend = vec([x, .205-.13*x, 0])
            end = vec([x+.065*sin(i+1), h, .065*cos(i*4)])
            beam(p, (x, .044, 0), bend, .047, .057, iron)
            beam(p, bend, end, .046, .051, iron)
            if i%2 == 0:
                turned(p, end, unit(end-bend), [(0, .026), (.041, .063), (.153, .003)], iron, 4)
            for y in (.083, .198):
                p.stem((x, y-.13*x, .032), (x, y-.13*x, .056), .018, rust*.64, 6, .013, True)
        debris(p, -.057, .184, .191, 8, char)
    elif kind == "glass":
        p.colours = np.array([coal, (.096, .064, .129), (.183, .175, .236)])
        for i in range(31):
            x = p.rng.uniform(-.764, .719)
            z = p.rng.uniform(-.179, .169)
            rise = (.52-.32*z-.28*abs(x))*p.rng.uniform(.37, 1.41)
            p.rock(x, z, p.rng.uniform(.061, .148), .115, rise,
                   "fin", rise*.34, -.72+.25*cos(i), sides=6)
    elif kind == "hedge":
        for i, h in enumerate((.513, .762, .394, .547, .712)):
            x = .326*(i-2)
            burnt_stump(p, x, .115*sin(i*4), h, .055+.018*cos(i))
            p.rock(x, 0, .221, .253, .143+.064*sin(i), "round")
    elif kind == "tube":
        # A splintered roof over a hollow throat. Open one side onto the talus.
        for j in range(5):
            for i in range(11):
                if j >= 3 and abs(i-5) <= j-2:
                    continue
                a = i*tau/20
                x, z = .493*cos(a), .286*(j-2)
                p.rock(x, z, .184, .242, .279, "block", .111*cos(a), .33*i, sides=6,
                       base=.456*sin(a)-.071)
        debris(p, .319, .517, .34, 24, rust*.57)
    elif kind == "dome":
        for j in range(6):
            r = .607-.014*j*j
            for i in range(14):
                a = (i+.5*(j%2))*tau/14
                if sin(a) > .839 or (j >= 3 and cos(a) > .06):
                    continue
                block(p, r*cos(a), j*.129, r*sin(a), r*.46, .134, .221, rust, tau/4-a)
        for i in range(13):
            block(p, .392+.254*sin(i), .051*(i%3), .396*cos(i*2.4), .216, .126, .176,
                  rust*.52, i, .093)
        debris(p, .421, .238, .427, 29, clinker)
    elif kind == "dryer":
        for j in range(6):
            p.rock((j-2.5)*.234, 0, .166, .679, .149, "block")
        for z in (-.552, .552):
            for x in (-.594, .594):
                p.box(x, 0, z, .093, .868, .093, char)
        for s in (-1, 1):
            beam(p, (-.594, .079, s*.55), (.594, .826, s*.55), .039, .057, iron)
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
        for i in range(8):
            x = .293*(i-3.5)
            p.rock(x, .337+.086*cos(i), .241, .264, .269+.151*sin(i), "fin", -.16)
            block(p, x, .047, .493, .216, .161, .211, clinker, i, .064)
        for x in (-1.048, .91):
            for j in range(6):
                block(p, x, j*.139, .009, .334-.023*j, .139, .547-.026*j, clinker, -.21, .049)
        debris(p, -.655, .345, .417, 31, clinker)
    elif kind == "casting":
        for i in range(4):
            block(p, -.846, .186*i, -.076, .744, .187, .863, clinker)
        turned(p, vec([-.846, .746, -.076]), up,
               [(0, .347), (.433, .269), (.452, .183), (.084, .112)], rust, 14)
        for j in (-1, 1):
            for i in range(7):
                p.box(.231*i-.473, .435-.066*i, -.076+j*.136, .043, .235, .164, clinker)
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


def assemble(folder, family=None):
    folder.mkdir(exist_ok=True, parents=True)
    for prefix, (build, bed, texture, groups) in FAMILIES.items():
        if family and family != prefix:
            continue
        for (w, h), kinds in groups.items():
            for kind in kinds.split():
                name = prefix+"_"+kind
                if prefix == "tidal":
                    p = Landscape(bed, name)
                    build(p, kind)
                    p.finish(p.footprint_scale(w, h)*.973)
                    timber_export(p, folder, name, 10000 if w == 3 else 1500*w*h)
                    continue
                p = Formation("arete" if kind == "mushrooms" else bed, False)
                p.rng.seed(name)
                build(p, kind)
                if prefix == "winter":
                    rime(p)
                if prefix == "cinder":
                    # Shattered crust gathers in short runs at the foot of the formation.
                    cap = 10000 if w == 3 else 1500*w*h
                    for i in range(7*w*h):
                        if len(p.faces)+48 > cap:
                            break
                        x = p.rng.uniform(-.347, .347)*w
                        z = (.217+.073*sin(7*x)+p.rng.uniform(-.128, .082))*h
                        r = p.rng.uniform(.049, .137)
                        p.rock(x, z, r, r*.86, r*p.rng.uniform(.57, 1.36), "block", -.048, i, sides=5)
                    weather(p, volcanic=True)
                scale = p.footprint_scale(w, h)
                for i, (point, normal, uv, tint) in enumerate(p.vertices):
                    point = point*scale
                    if not p.tidal:
                        point[1] = max(0., point[1])
                    p.vertices[i] = point, normal, uv, tint
                export(p, folder, name, 10000 if w == 3 else 1500*w*h, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
