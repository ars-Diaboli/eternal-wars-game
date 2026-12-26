"""Assemble blocked road margins, working caves and woodland habitats at map scale."""
import argparse
import csv
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import bark, export as timber_export, leaf, radial, sheaf, soil, straw, vec
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
from stone_scenery import ashlar, block, bone, curtain, debris, slate
from terrain_edges import reeds
from landscape_finish import Landscape, bank, grass, scree, spray

turf = vec([.098, .137, .037])
clay = vec([.271, .146, .071])
rush = vec([.284, .259, .088])
rust = vec([.244, .088, .048])
wet = vec([.043, .109, .104])
soot = vec([.064, .059, .076])
chalk = vec([.543, .522, .452])
umber = vec([.176, .093, .045])
forward = vec([0., 0., 1.])
side = vec([1., 0., 0.])


def arch(p, centre, radius, depth, colour, count=11, broken=0):
    """Wedge-shaped stones radiate around a horizontal passage facing +Z."""
    for i in range(count-broken):
        tint = colour*p.rng.uniform(.73, 1.18)
        rings = []
        for j in (.017, .983):
            a = (i+j)*tau/(2*count)
            d = vec([cos(a), sin(a), 0.])
            rings.append([centre+d*radius*r+forward*depth*z for r, z in
                          ((.786, -.5), (1.204, -.5), (1.204, .5), (.786, .5))])
        a, b = rings
        for j in range(4):
            p.face([a[j-1], b[j-1], b[j], a[j]], tint)
        p.face(a, tint*.73)
        p.face(b[::-1], tint*.73)


def channel(p, start, end, width, material, water):
    for sign in (-1, 1):
        across = unit(np.cross(up, np.subtract(end, start)))*width*.5*sign
        beam(p, start+across, end+across, .056, .161, material)
    beam(p, start-up*.041, end-up*.041, width, .038, water)


def stand(p, x, z, width, height):
    for sign in (-1, 1):
        u = x+sign*width/2
        p.stem((u, 0, z), (u, height+.065, z), .043, bark, 7, cap=True)
        beam(p, (u, .072, z), (u-sign*.293, height, z), .043, .048, oak)
    p.box(x, height-.03, z, width+.24, .072, .086, oak)


def verge(p, kind):
    if kind == "milestone":
        block(p, 0, 0, 0, .477, .157, .394, slate)
        block(p, 0, .145, 0, .316, .582, .259, ashlar, .115, -.033)
        # Recessed Gothic lancet on a leaning, iron-bound waystone.
        for s in (-1, 1):
            foot = vec([s*.092-.019, .332, .139-s*.011])
            beam(p, foot, foot+up*.191, .022, .029, slate)
            beam(p, foot+up*.191, (-.024, .652, .142), .024, .026, slate)
        beam(p, (-.022, .321, .143), (-.022, .539, .143), .019, .029, iron)
        beam(p, (-.096, .466, .151), (.043, .466, .137), .014, .029, iron)
        for i in range(4):
            block(p, -.027, .709+.022*i, 0, .379-.06*i, .028, .301-.047*i, slate, .112)
        for j in range(7):
            grass(p, radial(j*2.4)*.231, .119+.062*sin(j))
        debris(p, -.167, .089, .189, 12)
        reeds(p, .195, -.163, .298, rush, 8)
    elif kind == "outlet":
        bank(p, 0, -.085, .442, .284, .323, clay)
        arch(p, vec([0., .023, .074]), .178, .29, ashlar, 9)
        bank(p, 0, .231, .171, .228, .042, wet)
        for s in (-1, 1):
            block(p, s*.244, 0, .189, .164, .133, .402, slate, s*.406)
        for s in (-1, 1):
            debris(p, s*.181, .326, .094, 4, slate)
    elif kind == "wattle":
        p.stem((0, 0, 0), (.06, .856, 0), .044, bark, 8, .017)
        for i in range(8):
            d = radial(i*tau/8)
            p.stem(d*.242, d*.242+up*.478, .024, bark, 5, cap=True)
            tip = d*.205+up*(.663+.209*cos(i))
            p.stem(up*.471, tip, .018, oak, 4, .007)
            spray(p, tip-d*.069, d+up*.56, .198, leaf, 12)
            spray(p, tip, d+up*2, .137, turf)
        for j in range(5):
            p.hoop(up*(.087+j*.077), .244, .032, rope, 15)
    elif kind == "wheel":
        # Separate iron tyres, broken felloes and a dished wheel with a missing spoke.
        for j in range(4):
            p.hoop(up*(.035+j*.047)+side*.023*sin(j), .295, .029, iron, 22)
        p.stem(up*.039, up*.331, .071, oak, 11, cap=True)
        for y in (.212, .297):
            p.hoop(up*y, .074, .013, iron, 13)
        for i in range(12):
            a = i*tau/12
            at = up*.221+radial(a)*.292
            if i != 4:
                beam(p, up*.237, at, .024, .029, oak)
            if i not in (3, 4):
                beam(p, at, up*.221+radial(a+tau/12)*.292, .049, .056, bark)
        for i in range(3):
            grass(p, radial(i*2.4)*.319, .172)
    elif kind == "lynchet":
        p.colours = np.array([soil, umber, clay*.66])
        for i in range(7):
            x = (i-3)*.244
            h = .232+.042*sin(i)
            p.rock(x, -.033, .226, .288, h, "ridge", -.053, sides=7)
            bank(p, x-.041, -.068, .22, .256, .123, turf, h*.71)
            for j in range(4):
                grass(p, vec([x+.046*(j-2), h*.92, -.077+.081*sin(j+i)]), .143)
        debris(p, .213, .182, .227, 13, clay)
    elif kind == "hedge":
        for i in range(11):
            x = .143*(i-5)
            root = vec([x, 0., -.088])
            fork = root+vec([.134, .253+.114*sin(i*3), .043])
            p.stem(root, fork, .036, bark, 5, .017)
            for j in range(5):
                d = radial(j*2.4+i)
                tip = fork+d*.169+up*p.rng.uniform(-.116, .128)
                p.stem(fork, tip, .018, bark, 4, .005)
                spray(p, tip-d*.08, d+up*.91, .21, leaf*p.rng.uniform(.74, 1.34), 10)
            grass(p, root+forward*.193, .157)
        p.fence((-.77, 0, .209), (.77, 0, .209), .339, 5)
    elif kind == "ditch":
        for i in range(8):
            x = .211*(i-3.5)
            for s in (-1, 1):
                z = s*.231+.061*sin(i)
                bank(p, x, z, .227, .163, p.rng.uniform(.081, .179), soil*1.53)
                grass(p, vec([x, .051, z]), p.rng.uniform(.12, .32))
            reeds(p, x, -.201+.06*sin(i), .365+.165*cos(i), rush, 6)
        p.box(0, .005, 0, 1.635, .019, .306, wet)
    elif kind == "culvert":
        for x in (-.589, .589):
            curtain(p, [3, 3, 3], x-.168, -.018, .175, .141, .388, ashlar)
        arch(p, vec([0., .072, .024]), .353, .494, ashlar)
        for i in range(7):
            block(p, .238*(i-3), .422, 0, .241, .107, .486, slate)
        bank(p, 0, .157, .381, .305, .074, wet)
        for s in (-1, 1):
            bank(p, s*.426, .223, .264, .146, .109, soil)
            debris(p, s*.424, .263, .119, 5, slate)
        for x in range(-2, 3):
            p.box(.095*x, 0, .091, .022, .36-.027*x*x, .031, iron)
    elif kind == "trough":
        for i in range(3):
            x = (i-1)*.623
            for sign in (-1, 1):
                z = sign*.237
                beam(p, (x, 0, z), (x, .509-.082*i, -sign*.149), .058, .066, oak)
                block(p, x, 0, z, .119, .117, .143, slate, x)
                grass(p, vec([x+.068, 0., z]), .162)
            beam(p, (x, .374-.082*i, -.242), (x, .374-.082*i, .242), .084, .074, bark)
            if i < 2:
                beam(p, (x, .113, .146), (x+.61, .325-.082*i, .116), .041, .052, bark)
        channel(p, side*-.849+up*.518, side*.849+up*.299, .264, bark, wet)
        for x in (-.762, -.546, -.057, .546, .761):
            for s in (-1, 1):
                p.box(x, .376-.129*x, s*.157, .043, .177, .019, iron)
            p.box(x, .371-.129*x, 0, .043, .022, .33, iron)
    elif kind == "hurdle":
        p.fence((-.79, 0, -.173), (.674, 0, -.148), .519, 9, True)
        p.fence((-.611, 0, .293), (.784, 0, .078), .326, 7, True)
        for j in range(3):
            p.hoop(vec([-.667, .043+j*.057, .044]), .139, .029, rope)
    elif kind in ("furrows", "onions"):
        for i in range(5):
            x = (i-2)*.318
            # A continuous ridge fades into the headland at the end of the plough run.
            last = None
            for j in range(15):
                z = .114*(j-7)
                h = min(1., (14-j)*.31, j*.71)*p.rng.uniform(.082, .156)
                row = [vec([x+.057*k+.024*sin(j*.46+i)+p.rng.uniform(-.018, .018),
                            h*(1-(k/3)**2)*p.rng.uniform(.71, 1.13), z+p.rng.uniform(-.031, .031)])
                       for k in range(-3, 4)]
                if last:
                    for k in range(1, 7):
                        col = umber*p.rng.uniform(.84, 1.16)*(.59 if k in (1, 6) else 1.)
                        p.face([last[k-1], row[k-1], row[k], last[k]], col)
                last = row
                if kind == "onions" and j in (2, 5, 8, 11):
                    p.tuft(vec([x, .11, z]), vec([.052, .049, .047]), bone*.62 if i%2 else rust)
                    grass(p, vec([x, .129, z]), .254, 10)
                if j%2:
                    scree(p, vec([x+.134, .013, z]), .123, 3)
        if kind == "furrows":
            for i in range(10):
                bank(p, .153*(i-4.5), .809, .158, .094, .087, soil)
    elif kind == "flax":
        for z in (-.435, .35):
            stand(p, 0, z, 1.346, .745)
            for i in range(7):
                x = (i-3)*.177
                for s in (-1, 1):
                    end = vec([x+.031*sin(i), p.rng.uniform(.13, .334), z+s*.139])
                    p.stem((x, .789, z), end, .034, rope*.76, 7, .071, True)
                    for j in range(8):
                        d = radial(j*2.4)
                        p.stem(vec([x, .788, z])+d*.036, end+d*.078-up*p.rng.uniform(.03, .14),
                               .012, straw*p.rng.uniform(.29, .75), 3, .007)
                p.hoop(vec([x, .688, z]), .077, .012, dark, 9)
    elif kind == "winnow":
        for x in (-.544, .544):
            for z in (-.345, .345):
                beam(p, (x, 0, z), (x, .516, -z), .058, .078, bark)
        for j in range(11):
            p.box(0, .422, .069*(j-5), 1.398, .045, .058, oak)
        for s in (-1, 1):
            p.box(0, .461, s*.371, 1.389, .128, .039, rope)
        bank(p, -.134, .026, .429, .294, .118, straw*.59, .462)
        for i in range(87):
            d = radial(i*2.4)
            radius = p.rng.uniform(.09, 1)
            centre = vec([-.106, .471+.102*(1-radius), 0.])+d*[.361, 0., .261]*radius
            p.tuft(centre, vec([.034, .019, .025]), straw*p.rng.uniform(.48, .89), 4, 2)
        beam(p, (.291, .523, -.236), (.589, .543, .226), .041, .032, bark)
        for x in (-.473, .304):
            turned(p, vec([x, 0., .596]), up, [(0, .156), (.267, .205), (.382, .096), (.435, .128)],
                   rope, 18, True)
            p.hoop(vec([x, .378, .596]), .106, .024, dark)
    elif kind == "thresh":
        turned(p, vec([-.288, 0., 0.]), up, [(0, .851), (.063, .836), (.081, .738)], clay, 28, True)
        p.hoop(vec([-.288, .091, 0.]), .781, .046, ashlar, 36)
        for i in range(162):
            a = p.rng.uniform(0, tau)
            start = vec([-.288, .103, 0.])+radial(a)*p.rng.uniform(.176, .723)
            stop = start-radial(a+p.rng.uniform(-.74, .82))*p.rng.uniform(.118, .463)
            p.stem(start, stop+up*.027, .011, straw*p.rng.uniform(.31, .75), 3, .008)
        for i in range(4):
            sheaf(p, .729+.316*(i%2), .583*(i//2)-.373, 1.041+.216*sin(i))
        beam(p, (-.752, .154, .229), (.292, .166, -.197), .046, .044, oak)
    elif kind == "dovecote":
        for x in (-.661, -.213):
            for z in (-.528, -.092):
                p.stem((x, 0, z), (x, .921, z), .061, oak, 8)
        centre = vec([-.439, .792, -.311])
        turned(p, centre, up, [(0, .514), (.062, .481), (.066, .368), (.664, .373)], ashlar, 8, True)
        for j in range(2):
            for i in range(8):
                d = radial((i+.5)*tau/8)
                foot = centre+d*.349+up*(.195+.227*j)
                p.stem(foot-d*.049, foot+d*.016, .073, dark, 9, cap=True)
                p.stem(foot-up*.079, foot+d*.128-up*.079, .026, oak, 6, cap=True)
        # Overlapping slate courses, a timber cornice and a narrow iron finial.
        for k in range(6):
            r = .547-.082*k
            y = .659+.126*k
            turned(p, centre, up, [(y, r), (y+.029, r), (y+.149, r-.09)],
                   slate*(.461+.073*cos(k)), 8, True)
        p.stem(centre+up*1.388, centre+up*1.687, .048, iron, 7, .003)
        for i in range(8):
            d = radial(i*tau/8)
            beam(p, centre+d*.359, centre+d*.374+up*.679, .041, .044, bark)
            beam(p, centre+d*.361+up*.53, centre+d*.486+up*.657, .052, .041, oak)
        for s in (-1, 1):
            beam(p, (-.661, .098, -.31+s*.218), (-.213, .797, -.31+s*.218), .067, .056, bark)
        p.fence((-1.119, 0, .628), (1.146, 0, .641), .279, 9, True)
        for j in range(3):
            sheaf(p, .439+j*.244, -.13+.236*sin(j*4), .876+.136*sin(j))
    else:
        raise ValueError(kind)

def cup(p, centre, radius, height, colour, contents, count=20):
    """Raised lip, hollow inner wall and recessed contents."""
    turned(p, centre, up, [(0, radius*.77), (height*.78, radius), (height, radius*.94),
                           (height, radius*.82), (height*.54, radius*.72)], colour, count)
    turned(p, centre, up, [(height*.54, radius*.735), (height*.67, radius*.76)],
           contents, count, True)


def mushroom(p, foot, h, cap, tall=False):
    axis = unit(up+radial(p.rng.random()*tau)*p.rng.uniform(.09, .43))
    turned(p, foot, axis, [(0, .106*h), (.51*h, .058*h), (.74*h, .079*h)], bone*.63, 6)
    if tall:
        profile = [(.39, .114), (.552, .193), (.84, .152), (1, .049)]
        for i in range(7):
            d = radial(i*tau/7)
            p.stem(foot+(axis*.46+d*.101)*h, foot+(axis*.81+d*.153)*h,
                   .019*h, bark, 3, .023*h)
    else:
        profile = [(.621, .096), (.694, .406), (.76, .415), (.874, .265), (.917, .115)]
    turned(p, foot, axis, [(a*h, b*h) for a, b in profile], cap*p.rng.uniform(.53, 1.15), 9, True)


def sloping_rack(p, x, start, end, width, count, colour):
    a = vec(start)+side*x
    b = vec(end)+side*x
    for i in range(count):
        u = width*(i/(count-1)-.5)
        beam(p, a+side*u, b+side*u, width/count*.76, .055, colour)
    for s in (-1, 1):
        offset = side*width*.52*s+up*.047
        beam(p, a+offset, b+offset, .072, .165, bark)
    for i in range(3):
        at = a+(b-a)*(.093+.394*i)
        stand(p, x, at[2], width, at[1]-.061)


def rimstone(p, x, z, width, depth, height, phase):
    """Undercut scalloped terraces with mineral staining below a pale calcite rim."""
    origin = vec([x, 0., z])
    outline = []
    for i in range(37):
        a = i*tau/37
        r = 1+.17*sin(3*a+phase)+.101*cos(7*a)+.052*sin(13*a+phase)
        outline.append(vec([width*cos(a), 0., depth*sin(a)])*r)
    last = []
    for t, ratio, colour in ((0, 1.18, slate*.42), (.46, .97, umber), (.77, 1.05, ashlar*.52),
                             (.94, 1., bone*.63), (1, .925, chalk), (.79, .852, ashlar*.67)):
        ring = [origin+d*ratio+up*height*t for d in outline]
        if last:
            for i, point in enumerate(ring):
                p.face([last[i-1], ring[i-1], point, last[i]], colour*p.rng.uniform(.763, 1.081))
        last = ring
    for i, point in enumerate(last):
        p.face([last[i-1], origin+up*(height*.79), point], wet*.93)


def flute(p, foot, h, r, fungal=False):
    """Bent, ribbed growths. The narrow bore stays dark inside the torn rim."""
    rng = p.rng
    phase = rng.random()*tau
    lean = radial(phase)*h*rng.uniform(.07, .29)
    rim = [rng.uniform(.82, 1.17) for _ in range(13)]
    palette = [slate*.43, umber, rust, bone*.59] if fungal else [slate*.73, ashlar*.64, chalk, bone*.76]
    last = []
    for t, width, index in [(0, 1.57, 0), (.19, 1.04, 1), (.59, .54, 2),
                            (.86, .65, 2), (1, .89, 3), (1, .61, 2), (.68, .39, 0)]:
        row = []
        for i, factor in enumerate(rim):
            d = radial(i*tau/13+phase+t*.32)
            pos = foot+lean*t*t+d*width*r*factor+up*h*t*(1+(factor-1)*t*.63)
            row.append(pos)
        if last:
            for j, v in enumerate(row):
                p.face([last[j-1], row[j-1], v, last[j]], palette[index]*rim[j]**2)
        last = row
    for i, v in enumerate(last):
        p.face([v, last[i-1], foot+lean*.34+up*h*.61], soot*.21)


def delve(p, kind):
    p.colours = np.array([soot*1.35, slate*.79, ashlar*.64])
    if kind == "pearl":
        rimstone(p, -.028, 0., .328, .257, .113, .93)
        for i in range(23):
            r = p.rng.uniform(.011, .055)
            foot = radial(i*2.4)*(.137+.068*sin(i))+.091*up
            p.tuft(foot+up*r*.48, vec([r]*3), chalk*1.24, 7, 3)
        for i in range(5):
            p.rock(.113*(i-2), -.211, .108, .081, .211+.101*cos(i), "fin", .032, sides=6)
    elif kind == "gypsum":
        for i in range(12):
            d = radial(i*2.4)
            base = d*p.rng.uniform(.079, .239)
            direction = unit(d*p.rng.uniform(.11, .636)+up)
            h = p.rng.uniform(.212, .598)
            turned(p, base, direction, [(0, .086), (h*.813, .062), (h, .006)],
                   chalk*p.rng.uniform(.617, 1.078), 5, True)
        debris(p, -.046, .022, .32, 14, slate)
    elif kind == "funnel":
        for i in range(3):
            d = radial(tau*i/3)
            beam(p, d*.319, d*.136+up*.659, .046, .061, oak)
        cup(p, up*0., .199, .254, clay, wet)
        turned(p, up*.311, up, [(0, .048), (.216, .055), (.421, .381),
                                (.463, .391), (.463, .342), (.236, .022)], iron*3.1, 21)
        p.hoop(up*.761, .385, .032, rope)
    elif kind == "chimney":
        for i in range(7):
            foot = radial(i*2.4)*(.141+.087*sin(i))
            flute(p, foot, p.rng.uniform(.192, .571), p.rng.uniform(.049, .102), True)
        bank(p, 0, 0, .362, .323, .18, slate*.61)
    elif kind == "shelves":
        for i in range(5):
            x = .302*(i-2)
            h = .696+.217*sin(i)
            p.rock(x, -.153, .245, .219, h, "block", .093)
            for j in range(3):
                r = .158+.069*cos(i+j)
                pos = vec([x+.081*sin(j*4), h*(.258+j*.258), .038])
                p.tuft(pos, vec([r, .049, r*1.14]), bone*.61, 9, 3)
                p.tuft(pos+up*.027, vec([r*.96, .038, r]), rust*(.816+.22*sin(j)), 9, 3)
    elif kind == "drapery":
        p.colours = np.array([slate*.49, ashlar*.61, chalk])
        for i in range(15):
            h = .983+.263*cos(i*.53)
            p.rock(.103*(i-7), .126*sin(i*1.457), .124, .182, h, "fin", .088, .64, sides=7)
    elif kind == "column":
        for x, h in ((-.511, .919), (.522, .461)):
            flute(p, side*x, h, .208)
            for i in range(5):
                d = radial(i*2.4)
                flute(p, side*x+d*.173, h*p.rng.uniform(.22, .76), .075)
        debris(p, 0, 0, .26, 19, ashlar)
    elif kind == "scree":
        for i in range(7):
            x = (i-3)*.249
            r = .242-.026*i
            p.rock(x, -.063, r, r*1.34, r*1.36, "block", .092)
            for j in range(3):
                p.rock(x+p.rng.uniform(-.135, .12), p.rng.uniform(.089, .274), r*.51, r*.39, r*.61,
                       "shale", .042, i+j, sides=5)
    elif kind == "rail":
        for i in range(8):
            x = (i-3.5)*.216
            p.box(x, .051*i, 0, .104, .082, .684, bark)
            bank(p, x, 0, .183, .324, .058*i+.043, slate*.53)
            for s in (-1, 1):
                p.box(x, .051*i+.072, s*.246, .087, .035, .126, iron)
                scree(p, vec([x, .016, s*.238]), .151, 6)
        for sign in (-1, 1):
            z = .241*sign
            beam(p, (-.848, .09, z), (.217, .336, z), .049, .077, iron*2)
            beam(p, (.352, .462, z+.047), (.829, .492, z), .049, .076, iron*2)
        debris(p, .193, .136, .214, 18, soot)
    elif kind == "ochre":
        for i in range(7):
            x = (i-3)*.246
            z = .094*cos(i)
            for s in (-1, 1):
                p.rock(x, z+s*.207, .173, .121, .224-.019*i, "block", .046, sides=6)
            bank(p, x, z, .227, .171, .068, rust*(1.12-.082*i))
            bank(p, x, z, .202, .085, .079, wet)
    elif kind == "harness":
        stand(p, 0, 0, 1.42, .783)
        for i in range(4):
            x = (i-1.5)*.366
            beam(p, (x-.101, .51, .159), (x+.097, .427, .157), .029, .041, dark)
            for s in (-1, 1):
                p.box(x+s*.092, .337, .151, .048, .052, .043, iron*2)
                beam(p, (x+s*.093, .348, .161), (x+s*.061, .139+.052*sin(i+s), .186), .021, .034, bark)
            for j in range(2):
                loop = []
                for k in range(14):
                    a = k*tau/14
                    loop.append(vec([x+(.132-.038*j)*cos(a), .532+.295*sin(a), .072+j*.074]))
                for k, point in enumerate(loop):
                    p.stem(loop[k-1], point, .023, oak if j else rope, 4)
            p.box(x, .224, .123, .134, .074, .089, iron)
            p.stem((x, .785, -.071), (x, .785, .217), .031, bark, 7, cap=True)
    elif kind == "pools":
        for i, (x, z, r, d, h) in enumerate([
                (-.24, -.416, .487, .326, .537), (.429, -.188, .353, .364, .398),
                (-.21, .015, .475, .361, .318), (.286, .411, .422, .299, .162),
                (-.431, .427, .339, .232, .113)]):
            rimstone(p, x, z, r, d, h, i*1.81)
        for i in range(8):
            p.rock(.197*(i-3.5), -.624, .184, .203, .61+.189*sin(i), "fin", .086)
        for i in range(6):
            p.rock(-.714, i*.201-.54, .169, .195, .514-.072*i, "block", .051)
    elif kind == "vent":
        for j in range(7):
            r = .52-.029*j
            for i in range(13):
                a = (i+.5*(j%2))*tau/13
                if j == 6 and i in (0, 1, 2, 4):
                    continue
                block(p, r*cos(a), j*.121, r*sin(a), r*.479, .125, .171,
                      rust*p.rng.uniform(.55, 1.27), tau/4-a)
        for i in range(7):
            p.box((i-3)*.09, .714, 0, .031, .046, .806-.037*(i-3)**2, iron)
        for j in (1, 4):
            p.hoop(up*(j*.121), .617-.029*j, .017, iron, 26)
        debris(p, .361, .421, .328, 18, slate)
    elif kind == "settling":
        p.box(0, .027, 0, 1.332, .166, 1.374, wet)
        for s in (-1, 1):
            for j in range(3):
                p.box(0, .119*j, s*.679, 1.436, .116, .073, oak)
                p.box(s*.68, .119*j, 0, .078, .116, 1.285, bark)
            for i in range(5):
                p.stem((s*.745, 0, .326*(i-2)), (s*.745, .435, .326*(i-2)), .047, dark, 8, cap=True)
        for i in range(13):
            bank(p, -.402+.118*cos(i), .389*sin(i), .141, .156, .17, rust*.83, .123)
        channel(p, vec([.089, .626, -.862]), vec([.081, .312, .128]), .234, oak, rust)
        stand(p, .089, -.561, .289, .482)
    elif kind in ("grading", "jig"):
        grading = kind == "grading"
        h = 1.051 if grading else .674
        sloping_rack(p, 0, (0, h, -.691), (0, .296, .596), .903, 9, bark if grading else iron*2.36)
        for i in range(21):
            t = p.rng.uniform(.038, .97)
            x = p.rng.uniform(-.377, .374)
            bank(p, x, -.691+1.287*t, .091, .114, .121, soot, h+(.296-h)*t)
        if grading:
            for i in range(7):
                p.box(0, h-.043*i, -.73+.072*i, 1.16, .089, .068, oak)
        else:
            p.box(0, 0, 0, 1.36, .144, 1.446, wet)
            for s in (-1, 1):
                p.box(.703*s, .025, 0, .055, .204, 1.488, oak)
            turned(p, vec([-.679, .851, -.416]), side, [(0, .128), (1.36, .128)], oak, 14, True)
            for x in (-.653, .653):
                p.box(x, 0, -.416, .094, .857, .121, bark)
    elif kind == "threadcap":
        for i in range(3):
            x = (i-1)*.522
            p.box(x, 0, 0, .458, .184, 1.421, soil)
            for s in (-1, 1):
                p.box(x+s*.228, 0, 0, .037, .234, 1.46, oak)
            for j in range(8):
                foot = vec([x+.099*(-1)**j, .149, (j-3.5)*.168])
                mushroom(p, foot, p.rng.uniform(.137, .391), vec([.176, .217, .235]))
    elif kind == "windlass":
        curtain(p, [4, 4, 2, 1, 1, 3, 5, 6], -1.023, -.571, .295, .166, .263, slate)
        for x in (-.742, .741):
            for z in (-.457, .513):
                beam(p, (x, 0, z), (x+.116, .839, 0), .106, .129, bark)
        turned(p, vec([-.891, .693, 0.]), side, [(0, .069), (1.931, .069)], iron, 14, True)
        for x in (-.54, .524):
            turned(p, side*x+up*.693, side, [(-.043, .476), (.049, .476)], oak, 24, True)
        for j in range(14):
            turned(p, vec([j*.067-.468, .693, 0.]), side, [(0, .316), (.063, .316)],
                   rope*(.704+.064*(j%4)), 18, True)
        for i in range(6):
            beam(p, (-1.239, .071, .683-i*.106), (-.584, .836, .534-i*.113), .086, .071, oak)
        for i in range(8):
            d = radial(i*tau/8)
            start = vec([.618, .693, 0.])
            end = start+vec([0., d[0], d[2]])*.47
            beam(p, start, end, .074, .063, bark)
            p.stem(end, end+side*.159, .033, oak, 6, cap=True)
        for i in range(3):
            p.stem((.363+i*.024, .743, .304), (.18+i*.033, .063, .688), .019, rope*.58, 5)
        for j in range(4):
            p.hoop(vec([.18, .026+j*.034, .689]), .166, .021, rope*.71, 16)
        debris(p, .714, .386, .337, 21)
    elif kind == "ovens":
        for i in range(3):
            x = (i-1)*.832
            turned(p, side*x, up, [(0, .421), (.518, .413), (.866, .221), (1.071, .216),
                                   (1.071, .134), (.782, .136)], soot*1.41, 16)
            for j, r in enumerate([.424, .423, .421, .419, .402, .329, .26, .208, .21]):
                for k in range(14):
                    a = (k+.5*(j%2))*tau/14
                    if j <= 2 and sin(a) > .81:
                        continue
                    u = radial(a)
                    centre = side*x+u*r+up*(.061+j*.119)
                    tangent = radial(a+tau/4)*r*.218
                    tint = rust if j < 6 else soot*1.3
                    beam(p, centre-tangent, centre+tangent, .082, .113, tint*p.rng.uniform(.62, 1.12))
            arch(p, vec([x, .067, .409]), .249, .198, ashlar*.68)
            p.stem((x, .092, .352), (x, .092, .475), .209, soot*.39, 12, cap=True)
            for j in range(3):
                p.box(x+.103*(j-1), 0, .479, .035, .289, .035, iron)
            p.hoop(side*x+up*.567, .453, .028, iron)
        debris(p, -.151, .579, .291, 18, soot)
    elif kind == "vault":
        for z, broken in ((-.447, 2), (.404, 8)):
            centre = vec([-.137, .256, z])
            arch(p, centre, .817, .312, ashlar, 15, broken)
            arch(p, centre+forward*.139, .684, .154, slate, 15, broken)
            for s in (-1, 1):
                x = -.137+s*.819
                for j in range(3):
                    block(p, x, j*.098, z, .506-.053*j, .098, .547-.047*j, slate)
                for i in range(4):
                    block(p, x+s*.183, i*.116, z, .193, .122, .391, ashlar)
        for j in range(5):
            block(p, .537-.056*j, .042*j, -.137, .39, .186, .292, slate, .811*j, .062)
        curtain(p, [4, 3, 3, 2, 1], -.951, -.548, .247, .169, .364, ashlar, -tau/4)
        debris(p, .384, .141, .614, 54)
    else:
        raise ValueError(kind)


def frond(p, foot, radius, colour):
    """Arcing bracken with paired pinnae and dry lower blades."""
    for i in range(7):
        d = radial(i*2.4)
        scale = radius*p.rng.uniform(.72, 1.22)
        knee = foot+(d*.429+up*.673)*scale
        p.stem(foot, knee, scale*.028, bark, 3, scale*.013)
        spray(p, knee, d+up*p.rng.uniform(-.731, .65), scale*.61,
              colour if i%5 else rush, 8)


def nest(p, foot, r, eggs=False):
    turned(p, foot, up, [(0, .39*r), (.321*r, .873*r), (.65*r, r),
                         (.657*r, .794*r), (.291*r, .549*r)], bark, 13)
    for i in range(32):
        a = i*2.4
        pos = foot+radial(a)*r*.883+up*r*p.rng.uniform(.282, .687)
        twig = radial(a+tau/4)*r*p.rng.uniform(.391, .824)
        p.stem(pos-twig, pos+twig+up*.04, r*.051, rope*(.423+.27*sin(i)), 3, r*.031)
    if eggs:
        for i in range(3):
            p.tuft(foot+radial(i*tau/3)*r*.237+up*r*.457, vec([.164, .237, .163])*r, bone, 8, 4)


def log(p, a, b, r, moss=True):
    """Split bark, pale heartwood, radial cracks and an irregular upper moss seam."""
    direction = unit(b-a)
    across = unit(np.cross(direction, up))
    normal = np.cross(across, direction)
    length = np.linalg.norm(b-a)
    turned(p, a, direction, [(0, .89*r), (.224*length, r), (.691*length, .956*r),
                             (length, .814*r)], bark, 11)
    for i in range(11):
        angle = tau*i/11
        d = across*cos(angle)+normal*sin(angle)
        p.stem(a+r*d*.846, b+r*d*.791, r*.177, dark*(1.269+.453*sin(i)), 5, r*.117)
    for end, sign in ((a, -1), (b, 1)):
        p.stem(end, end+direction*sign*.013, r*.842, umber, 11, cap=True)
        for i in range(3):
            tip = end+direction*sign*.014
            p.stem(tip, tip+(across*cos(i*2)+normal*sin(i*2))*r*.642, .008, dark, 4, .016)
    if moss:
        for i in range(7):
            point = a+(b-a)*(.121+.118*i)+normal*r*.876+across*r*.233*sin(i)
            spray(p, point, radial(i*2.4)+up*.54, r*.912, turf*(.826+.32*sin(i)), 10)


def sapling(p, foot, height, bend):
    joint = foot+(up*.482+bend*.52)*height
    p.stem(foot, joint, .029, bark, 6, .017)
    for i in range(6):
        d = radial(i*2.4)
        tip = joint+(up*(.178+.054*i)+d*.154+bend*.33)*height
        p.stem(joint, tip, .018, bark, 5, .006)
        for j in range(2):
            spray(p, tip-(tip-joint)*j*.41, d+up*.87+radial(i+j*3)*.84, .213*height,
                  leaf*p.rng.uniform(.57, 1.38), 8)


def burrow(p, x, z, radius):
    bank(p, x, z, radius*1.41, radius*1.13, radius*.831, umber)
    for s in (-1, 1):
        a = vec([x+s*radius*.468, radius*.196, z+radius*.675])
        for i in range(9):
            angle = i*tau/16
            root = a+radius*vec([.377*cos(angle), .269*sin(angle), .074*cos(i)])
            p.tuft(root, radius*vec([.191, .109, .206]), soil*p.rng.uniform(.76, 1.27), 6, 3, .25)
        p.tuft(a+forward*radius*.086, radius*vec([.306, .206, .196]), dark*.072, 9, 4)
        scree(p, a-up*a[1]+forward*radius*.283, radius*.441, 13)


def woodlot(p, kind):
    if kind == "nest":
        bank(p, 0, 0, .37, .334, .097, leaf)
        nest(p, up*.071, .229, True)
        for i in range(3):
            frond(p, radial(i*tau/3)*.258, .197, turf)
    elif kind == "ants":
        bank(p, 0, 0, .433, .417, .364, umber)
        # Rest needle litter on the slope itself, even where it undercuts.
        faces = p.faces.copy()
        for i in range(182):
            ids = p.rng.choice(faces)
            v, w, q = (p.vertices[k][0] for k in ids)
            centre = (v+w+q)/3+up*.006
            twig = (v-w)*p.rng.uniform(.14, .51)
            p.stem(centre-twig, centre+twig, .005, rope*.62 if i%4 else bark, 3, .002)
        for i in range(3):
            pos = np.mean([p.vertices[k][0] for k in faces[-i*4-1]], axis=0)
            p.tuft(pos, vec([.032, .019, .027]), dark*.19, 7, 3)
    elif kind == "bramble":
        for i in range(10):
            d = radial(i*2.4)
            foot = d*.079
            tip = d*.204+up*(.282+.096*sin(i))
            p.stem(foot, tip, .019, bark, 5)
            for j in range(4):
                direction = radial(i*2.4+j*1.81)+up*(.78-.41*j)
                origin = tip-(tip-foot)*j*.17
                spray(p, origin, direction, .231, leaf*p.rng.uniform(.69, 1.34), 10)
            for j in range(3):
                pos = tip+up*.068+d*.055+radial(j*2.4)*.036
                p.tuft(pos, vec([.023]*3), vec([.115, .018, .046]), 5, 2)
    elif kind == "morels":
        bank(p, 0, 0, .373, .326, .109, turf*.682)
        for i in range(6):
            mushroom(p, radial(i*2.4)*.202+up*.05, .316+.107*cos(i), umber*(1.6+.532*sin(i)), True)
        frond(p, vec([-.177, 0., -.158]), .273, rush)
    elif kind == "split":
        p.stem((-.427, 0, 0), (-.318, .663, 0), .244, dark, 10, .183, True)
        for i in range(10):
            base = vec([-.352, .544, 0.])+radial(i*2.4)*.156
            tip = base+up*p.rng.uniform(.161, .624)+side*.065
            p.stem(base, tip, .069, rope if i%3 else bark, 5, .004)
        log(p, vec([-.156, .318, 0.]), vec([.781, .123, -.072]), .124, False)
        for x in (-.641, .312):
            frond(p, vec([x, 0., .171]), .218, turf)
    elif kind == "coppice":
        for i in range(3):
            base = side*(i-1)*.517
            bank(p, base[0], 0, .293, .211, .131, soil)
            grass(p, base-forward*.084, .172)
            p.stem(base, base+up*.197, .156, bark, 9, .142, True)
            for j in range(2):
                sapling(p, base+side*(j-.5)*.216, p.rng.uniform(.483, .886), radial(j*3.1)*.172)
            frond(p, base+forward*.157, .179, rush)
    elif kind == "tracks":
        bank(p, 0, .087, .86, .297, .069, umber)
        for i in range(2):
            sapling(p, vec([i*1.266-.633, 0., -.079]), 1.096, side*(i-.5)*.224)
        for i in range(4):
            for j in (-1, 1):
                bank(p, .253*(i-1.5), .136+.071*(-1)**i+j*.043, .089, .032, .027, dark, .061)
        for j in range(3):
            beam(p, (-.221, .079, -.092+j*.039), (.142, .081, -.17+j*.046), .018, .023, clay)
    elif kind == "arch":
        for j in range(5):
            last = None
            for i in range(10):
                a = i*tau/18
                point = vec([(.706-.062*j)*cos(a)+.146*sin(a*2+j),
                             (.652-.099*j+.093*cos(i+j))*sin(a),
                             .072*(j-2)+.119*cos(i+j)])
                if last is not None:
                    r = .067+.028*cos(i+j)
                    p.stem(last, point, r, dark if j%2 else bark, 6, r*.89)
                    if j in (0, 2, 4):
                        spray(p, point+up*.042, radial(i*2.4)+up*.5, p.rng.uniform(.09, .227), turf)
                if i%2 == 0:
                    p.stem(point, point+forward*.146-up*point[1]*.726, .037, dark, 5, .008)
                last = point
        for x in (-.622, .622):
            bank(p, x, 0, .237, .306, .22, turf)
    elif kind == "ivy":
        log(p, vec([-.772, .174, -.074]), vec([.764, .207, .037]), .178)
        for i in range(29):
            foot = side*(i-14)*.052+up*.191
            d = forward*cos(i*.811)+up*sin(i*.811)
            spray(p, foot+d*.168, d+side*sin(i), p.rng.uniform(.09, .178),
                  leaf*p.rng.uniform(.53, 1.21), 9)
            if i%3 == 0:
                p.stem(foot+d*.164, foot+d*.228-up*.129, .014, bark, 4, .005)
    elif kind == "sticks":
        for i in range(5):
            bank(p, .338*(i-2), .023, .288, .177, .206, soil)
        for j in range(31):
            x = p.rng.uniform(-.476, .459)
            h = .073+.115*(j%4)
            z = .17*cos(j*2.4)
            start = vec([x-.436, h, z])
            end = vec([x+.46, h+.046*sin(j), -.56*z])
            knee = (start+end)*.5+radial(j*2.4)*.123
            p.stem(start, knee, .057, bark, 6, .041)
            p.stem(knee, end, .041, oak*(.67+.47*sin(j)), 6, .026, True)
            p.stem(knee, knee+radial(j*1.1)*.231+up*.128, .026, dark, 4, .005)
        for x in (-.74, -.351, .235, .741):
            p.stem((x, 0, .192), (x+.123, .59, .208), .049, bark, 7, cap=True)
    elif kind == "hollow":
        bank(p, .276, .01, .521, .686, .104, soil)
        bank(p, .365, .092, .378, .437, .066, wet, .063)
        log(p, vec([-.768, .179, -.206]), vec([-.337, .526, 0.]), .217)
        for i in range(17):
            a = i*2.4
            d = up*cos(a)+forward*sin(a)
            joint = vec([-.28, .533, 0.])+d*.461
            p.stem((-.323, .483, 0), joint, .096, bark if i%3 else umber, 7, .047)
            p.stem(joint, joint+d*.233+side*.176, .054, oak, 5, .008)
            p.tuft(joint, vec([.14, .146, .128]), soil, 6, 3)
        for j in range(4):
            frond(p, vec([.14+.133*j, 0., -.537]), .274, turf)
    elif kind == "sett":
        burrow(p, -.058, -.12, .512)
        for i in range(8):
            pos = radial(tau*(i+3)/10)*.599
            frond(p, pos, .284, leaf*1.51)
            bank(p, pos[0], pos[2], .172, .156, .213, turf)
    elif kind == "fairy":
        for i in range(24):
            a = i*tau/24+p.rng.uniform(-.101, .101)
            r = .573+p.rng.uniform(-.097, .119)
            foot = radial(a)*r
            if i not in (2, 5, 9, 10, 17):
                mushroom(p, foot, p.rng.uniform(.094, .254), umber if i%6 else bone*.57)
            grass(p, foot, p.rng.uniform(.051, .193))
            if i%2:
                bank(p, foot[0], foot[2], .171, .127, .046, turf*.73)
        for j in range(3):
            frond(p, radial(j*tau/3)*.337, p.rng.uniform(.123, .294), rush)
    elif kind == "hazel":
        bank(p, 0, 0, .494, .472, .229, bark)
        for i in range(8):
            d = radial(i*2.4)
            sapling(p, d*.123+up*.089, p.rng.uniform(.692, 1.274), d*.514)
            frond(p, d*.401, .323, turf)
    elif kind == "rookery":
        for j in range(3):
            base = vec([.839*(j-1), 0., .216*sin(j*4)])
            top = base+up*(1.174+.317*sin(j*4))+side*(.21*cos(j*3))
            fork = base*.476+top*.524+forward*.094
            p.stem(base, fork, .144, bark, 8, .092)
            p.stem(fork, top, .093, dark, 7, .049, True)
            bank(p, base[0], base[2], .277, .263, .154, turf*.83)
            for i in range(8):
                d = radial(i*2.4)
                p.stem(base+up*.219, base+d*.298, .067, dark, 5, .016)
                joint = top+d*p.rng.uniform(.173, .387)-up*p.rng.uniform(.107, .446)
                p.stem(fork, joint, .056, bark, 6, .036)
                end = joint+up*p.rng.uniform(.175, .526)+d*.112
                p.stem(joint, end, .034, dark, 5, .008)
                for k in range(3):
                    a = joint+(end-joint)*(.19+.26*k)
                    b = a+radial(i+k*3)*.142+up*p.rng.uniform(.05, .193)
                    p.stem(a, b, .014, bark, 4, .003)
                if i%4 == 0:
                    nest(p, joint-up*.011, .153)
            nest(p, top-up*.068, .228)
    elif kind == "glade":
        for a, b in [((-1.042, .162, -.29), (.337, .191, -.662)),
                     ((.506, .159, -.574), (1.095, .171, .516)),
                     ((-.312, .105, .561), (-1.064, .146, .407))]:
            log(p, vec(a), vec(b), .151)
        for i in range(13):
            a = i*tau/13
            foot = vec([.874*cos(a), 0., .52*sin(a)])
            bank(p, foot[0], foot[2], .242, .209, .091, turf)
            frond(p, foot+up*.076, p.rng.uniform(.223, .376), turf if i%4 else rush)
        for i in range(7):
            mushroom(p, vec([-.524+.116*sin(i), 0., .217*cos(i)]), .223, rust)
    else:
        raise ValueError(kind)


def ground_contact(p, prefix, kind, w, h, cap):
    """Gather rubble and weeds in patches against the existing supports."""
    xyz = np.array([v[0] for v in p.vertices if v[0][1] < .082])
    if not len(xyz):
        return
    stone = prefix == "delve"
    for j in range(2+w*h):
        x, _, z = xyz[p.rng.randrange(len(xyz))]
        x, z = np.clip([x, z], [-.36*w, -.36*h], [.36*w, .36*h])
        if (kind in ("culvert", "outlet") and abs(x) < .18) or kind in ("thresh", "furrows", "onions"):
            continue
        if len(p.faces)+184 > cap:
            break
        r = p.rng.uniform(.109, .184)
        bank(p, x, z, r*1.14, r*.88, r*.413, slate*.42 if stone else soil)
        scree(p, vec([x, .006, z]), r, 8)
        if not stone:
            grass(p, vec([x, .027, z]), r)
            grass(p, vec([x+r*.41, .016, z-r*.53]), r*.72)


FAMILIES = {
    "verge": (verge, "gully"),
    "delve": (delve, "cavern"),
    "woodlot": (woodlot, "roots"),
}


def assemble_catalog(folder, families, family=None):
    """The catalog owns footprint dimensions. Emit a single material per model."""
    folder.mkdir(exist_ok=True, parents=True)
    data = Path(__file__).resolve().parents[1]/"src/Core/data"
    with (data/"scenery.csv").open(encoding="utf-8-sig") as file:
        shapes = {row["id"]: row["footprint"].split("/") for row in csv.DictReader(file)}
    with (data/"scenery-models.csv").open(encoding="utf-8-sig") as file:
        for row in csv.DictReader(file):
            name = row["model"]
            prefix, _, kind = name.partition("_")
            if prefix not in families or family and prefix != family:
                continue
            shape = shapes[row["row"]]
            w, h = len(shape[0]), len(shape)
            build, bed = families[prefix]
            p = Landscape(bed, name)
            build(p, kind)
            cap = 10000 if w == 3 else 1500*w*h
            ground_contact(p, prefix, kind, w, h, cap)
            scale = p.footprint_scale(w, h)
            p.finish(scale*.983)
            timber_export(p, folder, name, cap)


def assemble(folder, family=None):
    assemble_catalog(folder, FAMILIES, family)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
