"""Assemble blocked road margins, working caves and woodland habitats at map scale."""
import argparse
import csv
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import bark, export as timber_export, leaf, radial, soil, stook, straw, vec
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
from stone_scenery import ashlar, block, bone, curtain, debris, export as stone_export, slate
from terrain_edges import reeds
from terrain_formations import Formation

turf = vec([.247, .372, .054])
clay = vec([.417, .199, .074])
rush = vec([.492, .519, .095])
rust = vec([.403, .109, .032])
wet = vec([.072, .239, .224])
soot = vec([.064, .059, .076])
chalk = vec([.856, .809, .679])
umber = vec([.311, .142, .052])
forward = vec([0., 0., 1.])
side = vec([1., 0., 0.])


def mound(p, x, z, width, depth, h, colour, base=0):
    p.tuft(vec([x, base+.19*h, z]), vec([width, .82*h, depth]), colour, 10, 4, .116)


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
        for j in range(3):
            p.box(-.033, .381+j*.092, .133, .143, .024, .023, dark)
        debris(p, -.167, .089, .189, 12)
        reeds(p, .195, -.163, .298, rush, 8)
    elif kind == "outlet":
        mound(p, 0, -.085, .442, .284, .323, clay)
        arch(p, vec([0., .023, .074]), .178, .29, ashlar, 9)
        mound(p, 0, .231, .171, .228, .042, wet)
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
            p.tuft(tip, vec([.152, .131, .134]), leaf*(1+.6*sin(i)), 6, 3)
        for j in range(5):
            p.hoop(up*(.087+j*.077), .244, .032, rope, 15)
    elif kind == "wheel":
        for j in range(5):
            p.hoop(up*(.043+j*.077), .299, .046, iron if j%2 else oak)
        p.stem(up*.055, up*.449, .104, oak, 12, cap=True)
        for i in range(10):
            beam(p, up*.343, up*.343+radial(i*tau/10)*.284, .027, .046, rope)
    elif kind == "lynchet":
        for i in range(7):
            x = (i-3)*.244
            p.rock(x, -.033, .226, .288, .328+.056*sin(i), "strata", -.053, sides=7)
            mound(p, x-.041, -.068, .211, .256, .129, turf, .253+.059*sin(i))
        debris(p, .213, .182, .227, 13, clay)
    elif kind == "hedge":
        for i in range(8):
            x = .205*(i-3.5)
            p.stem((x, 0, -.074), (x+.235, .485, .013), .037, bark, 6, .015)
            for s in (-1, 1):
                y = .317+.069*sin(i*3+s)
                p.tuft(vec([x, y, s*.091]), vec([.199, y, .157]), leaf*p.rng.uniform(.74, 1.57), 8, 4)
                p.tuft(vec([x, y*1.72, s*.151]), vec([.056, .041, .054]), bone, 5, 2)
        p.fence((-.77, 0, .209), (.77, 0, .209), .339, 5)
    elif kind == "ditch":
        for i in range(6):
            x = .284*(i-2.5)
            for s in (-1, 1):
                mound(p, x, s*.231, .239, .158, .144, soil*1.59)
            reeds(p, x, -.201, .414+.125*cos(i), rush, 7)
        p.box(0, .023, 0, 1.724, .018, .343, wet)
    elif kind == "culvert":
        for x in (-.589, .589):
            curtain(p, [3, 3, 3], x-.168, -.018, .175, .141, .388, ashlar)
        arch(p, vec([0., .072, .024]), .353, .494, ashlar)
        for i in range(7):
            block(p, .238*(i-3), .422, 0, .241, .107, .486, slate)
        mound(p, 0, .157, .381, .305, .074, wet)
        for s in (-1, 1):
            mound(p, s*.426, .223, .264, .146, .109, soil)
            debris(p, s*.424, .263, .119, 5, slate)
        for x in range(-2, 3):
            p.box(.095*x, 0, .091, .022, .36-.027*x*x, .031, iron)
    elif kind == "trough":
        for i in range(3):
            x = (i-1)*.623
            for sign in (-1, 1):
                beam(p, (x, 0, sign*.287), (x, .477-.082*i, -sign*.149), .067, .066, oak)
            p.hoop(vec([x, .316-.053*i, 0.]), .101, .028, rope)
        channel(p, side*-.849+up*.518, side*.849+up*.299, .264, bark, wet)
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
                h = min(1., (14-j)*.31, j*.71)*p.rng.uniform(.119, .181)
                row = [vec([x+.057*k+.024*sin(j*.46+i), h*(1-(k/3)**2), z])
                       for k in range(-3, 4)]
                if last:
                    for k in range(1, 7):
                        col = umber*p.rng.uniform(.84, 1.16)*(.59 if k in (1, 6) else 1.)
                        p.face([last[k-1], row[k-1], row[k], last[k]], col)
                last = row
                if kind == "onions" and j in (2, 5, 8, 11):
                    p.tuft(vec([x, .163, z]), vec([.088, .081, .085]), bone if i%2 else rust)
                    reeds(p, x, z, .423, turf, 4)
        if kind == "furrows":
            for i in range(10):
                mound(p, .153*(i-4.5), .809, .158, .094, .087, soil)
    elif kind == "flax":
        for z in (-.435, .35):
            stand(p, 0, z, 1.346, .745)
            for i in range(7):
                x = (i-3)*.177
                for s in (-1, 1):
                    p.stem((x, .789, z), (x+.039, p.rng.uniform(.114, .346), z+s*.147),
                           .041, rope if i%3 else rush, 7, .103, True)
                p.hoop(vec([x, .673, z]), .073, .015, dark, 12)
    elif kind == "winnow":
        for x in (-.544, .544):
            for z in (-.345, .345):
                beam(p, (x, 0, z), (x, .516, -z), .058, .078, bark)
        for j in range(11):
            p.box(0, .422, .069*(j-5), 1.398, .045, .058, oak)
        for s in (-1, 1):
            p.box(0, .461, s*.371, 1.389, .128, .039, rope)
        mound(p, -.134, .026, .429, .294, .157, straw, .462)
        for x in (-.473, .304):
            turned(p, vec([x, 0., .596]), up, [(0, .156), (.267, .205), (.382, .096), (.435, .128)],
                   rope, 18, True)
            p.hoop(vec([x, .378, .596]), .106, .024, dark)
    elif kind == "thresh":
        turned(p, vec([-.288, 0., 0.]), up, [(0, .851), (.063, .836), (.081, .738)], clay, 28, True)
        p.hoop(vec([-.288, .091, 0.]), .781, .046, ashlar, 36)
        for i in range(19):
            a = i*tau/19
            start = vec([-.288, .103, 0.])+radial(a)*.696
            p.stem(start, start-radial(a+.37)*.371, .029, straw, 5, .079)
        for i in range(4):
            stook(p, .729+.263*(i%2), .663*(i//2)-.423, 1.134)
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
        turned(p, centre, up, [(.663, .569), (.736, .502), (1.184, .067), (1.301, .017)], rust, 8, True)
        p.fence((-1.119, 0, .628), (1.146, 0, .641), .279, 9, True)
        for j in range(3):
            stook(p, .439+j*.244, -.13+.236*sin(j*4), .876)
    else:
        raise ValueError(kind)

def cup(p, centre, radius, height, colour, contents, count=20):
    """Raised lip, hollow inner wall and recessed contents."""
    turned(p, centre, up, [(0, radius*.77), (height*.78, radius), (height, radius*.94),
                           (height, radius*.82), (height*.54, radius*.72)], colour, count)
    turned(p, centre, up, [(height*.54, radius*.735), (height*.67, radius*.76)],
           contents, count, True)


def mushroom(p, foot, h, cap, tall=False):
    turned(p, foot, up, [(0, .143*h), (.65*h, .079*h), (.82*h, .122*h)], bone, 7)
    if tall:
        profile = [(.43, .132), (.542, .237), (.86, .16), (1, .049)]
    else:
        profile = [(.689, .117), (.74, .497), (.853, .424), (.994, .164)]
    turned(p, foot, up, [(a*h, b*h) for a, b in profile], cap, 9, True)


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


def rimstone(p, z, width, height, phase):
    """A shallow scalloped pool with a thick spill edge over the next shelf."""
    origin = vec([0., 0., z])
    outline = []
    for i in range(28):
        a = i*tau/28
        outline.append(vec([width*cos(a), 0., .374*sin(a)])*(1+.085*sin(5*a+phase)+.055*cos(8*a)))
    last = []
    for y, ratio, colour in ((0, .92, slate), (height*.61, .962, ashlar),
                             (height-.067, 1., bone), (height, .979, chalk),
                             (height, .861, chalk), (height-.052, .846, ashlar)):
        ring = [origin+d*ratio+up*y for d in outline]
        if last:
            for i, point in enumerate(ring):
                p.face([last[i-1], ring[i-1], point, last[i]], colour*p.rng.uniform(.863, 1.071))
        last = ring
    for i, point in enumerate(last):
        p.face([last[i-1], origin+up*(height-.052), point], wet*1.56)


def delve(p, kind):
    if kind == "pearl":
        cup(p, vec([0., 0., 0.]), .391, .193, ashlar, wet)
        for i in range(13):
            r = p.rng.uniform(.041, .093)
            p.tuft(radial(i*2.4)*(.107+.076*sin(i))+up*(.137+r*.45), vec([r]*3), chalk, 7, 3)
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
        for i in range(8):
            foot = radial(i*2.4)*(.188+.058*sin(i))
            h = p.rng.uniform(.326, .629)
            turned(p, foot, up, [(0, .112), (h*.67, .062), (h, .111), (h, .073), (.74*h, .042)],
                   vec([.39, .313, .556])*(.73+.27*cos(i)), 10)
        mound(p, 0, 0, .362, .323, .18, slate)
    elif kind == "shelves":
        for i in range(5):
            x = .302*(i-2)
            h = .696+.217*sin(i)
            p.rock(x, -.153, .245, .161, h, "pillar")
            for j in range(3):
                r = .181+.051*cos(i+j)
                pos = vec([x+.081*sin(j*4), h*(.258+j*.258), .038])
                p.tuft(pos, vec([r, .049, r*1.14]), bone, 9, 3)
                p.tuft(pos+up*.027, vec([r*.96, .038, r]), rust*(.816+.22*sin(j)), 9, 3)
    elif kind == "drapery":
        p.colours = np.array([slate, ashlar, chalk])
        for i in range(15):
            h = .983+.263*cos(i*.53)
            p.rock(.103*(i-7), .126*sin(i*1.457), .124, .182, h, "fin", .088, .64, sides=7)
    elif kind == "column":
        for x, h in ((-.511, .919), (.522, .461)):
            turned(p, side*x, up, [(0, .303), (.154, .223), (.251, .166), (.87*h, .123),
                                   (h, .193)], ashlar, 11, True)
            for i in range(8):
                d = radial(i*tau/8)
                p.stem(side*x+d*.212, side*x+d*.126+up*h, .049, bone, 5, .033, True)
        debris(p, 0, 0, .26, 19, ashlar)
    elif kind == "scree":
        for i in range(7):
            x = (i-3)*.249
            r = .242-.026*i
            p.rock(x, -.063, r, r*1.34, r*1.36, "block", .092)
            for j in range(5):
                mound(p, x+p.rng.uniform(-.135, .12), p.rng.uniform(.089, .274), r*.51, r*.39, r*.61,
                      slate*p.rng.uniform(.674, 1.391))
    elif kind == "rail":
        for i in range(8):
            x = (i-3.5)*.216
            p.box(x, .051*i, 0, .104, .082, .684, bark)
            block(p, x, 0, 0, .156, .045*i+.046, .452, slate)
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
            mound(p, x, z, .227, .171, .068, rust*(1.12-.082*i))
            mound(p, x, z, .202, .085, .079, wet)
    elif kind == "harness":
        stand(p, 0, 0, 1.42, .783)
        for i in range(4):
            x = (i-1.5)*.366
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
        for i in range(3):
            z = (i-1)*.493
            rimstone(p, z, .673+.092*i, .652-.207*i, i*1.81)
            for sign in (-1, 1):
                p.rock(sign*(.607+.086*i), z-.076, .207, .273, .767-.235*i, "strata")
    elif kind == "vent":
        for j in range(6):
            r = .532-.037*j
            for i in range(12):
                a = (i+.5*(j%2))*tau/12
                block(p, r*cos(a), j*.144, r*sin(a), r*.51, .146, .187, rust, tau/4-a)
        for i in range(7):
            p.box((i-3)*.09, .863, 0, .046, .046, .804-.037*(i-3)**2, iron)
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
            mound(p, -.402+.118*cos(i), .389*sin(i), .141, .156, .17, rust*.83, .123)
        channel(p, vec([.089, .626, -.862]), vec([.081, .312, .128]), .234, oak, rust)
        stand(p, .089, -.561, .289, .482)
    elif kind in ("grading", "jig"):
        grading = kind == "grading"
        h = 1.051 if grading else .674
        sloping_rack(p, 0, (0, h, -.691), (0, .296, .596), .903, 9, bark if grading else iron*2.36)
        for i in range(21):
            t = p.rng.uniform(.038, .97)
            x = p.rng.uniform(-.377, .374)
            mound(p, x, -.691+1.287*t, .091, .114, .121, soot, h+(.296-h)*t)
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
                mushroom(p, foot, p.rng.uniform(.214, .453), vec([.326, .465, .541]))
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
        debris(p, .714, .386, .337, 21)
    elif kind == "ovens":
        for i in range(3):
            x = (i-1)*.832
            turned(p, side*x, up, [(0, .446), (.614, .413), (.866, .221), (1.071, .216),
                                   (1.071, .134), (.782, .136)], rust, 14)
            arch(p, vec([x, .067, .409]), .249, .198, ashlar)
            p.stem((x, .092, .352), (x, .092, .475), .209, soot, 12, cap=True)
            for j in range(3):
                p.box(x+.103*(j-1), 0, .479, .035, .289, .035, iron)
            p.hoop(side*x+up*.567, .427, .028, iron)
        debris(p, -.151, .579, .291, 18, soot)
    elif kind == "vault":
        for z, broken in ((-.447, 2), (.404, 8)):
            arch(p, vec([-.137, .256, z]), .817, .312, ashlar, 15, broken)
            for s in (-1, 1):
                block(p, -.137+s*.819, 0, z, .406, .299, .453, slate)
        curtain(p, [4, 3, 3, 2, 1], -.951, -.548, .247, .169, .364, ashlar, -tau/4)
        debris(p, .384, .141, .614, 54)
    else:
        raise ValueError(kind)


def frond(p, foot, radius, colour):
    """Fold each leafy blade along a midrib and turn its outer tip down."""
    for i in range(7):
        d = radial(i*2.4)
        scale = radius*p.rng.uniform(.72, 1.22)
        across = np.cross(d, up)*scale*.137
        knee = foot+(d*.493+up*.733)*scale
        middle = knee+up*scale*.136
        tip = foot+(d+up*.346)*scale
        for sign in (-1, 1):
            fold = knee+across*sign
            for tri in ([foot, fold, middle], [middle, fold, tip]):
                points = tri if sign > 0 else tri[::-1]
                p.face(points, colour*(.961+.19*sign))
                p.face(points[::-1], colour*.59)


def nest(p, foot, r, eggs=False):
    turned(p, foot, up, [(0, .39*r), (.321*r, .873*r), (.65*r, r),
                         (.657*r, .794*r), (.291*r, .549*r)], bark, 13)
    for i in range(23):
        a = i*2.4
        pos = foot+radial(a)*r*.839+up*r*p.rng.uniform(.277, .628)
        twig = radial(a+tau/4)*r*.556
        p.stem(pos-twig, pos+twig+up*.04, r*.067, rope*(.423+.27*sin(i)), 4, r*.049)
    if eggs:
        for i in range(3):
            p.tuft(foot+radial(i*tau/3)*r*.287+up*r*.557, vec([.218, .319, .211])*r, bone, 8, 4)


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
            p.tuft(point, vec([.811, .351, .681])*r, turf*(.666+.22*sin(i)), 7, 3)


def sapling(p, foot, height, bend):
    joint = foot+(up*.714+bend*.66)*height
    p.stem(foot, joint, .037, bark, 6, .021)
    for i in range(4):
        tip = joint+(up*(.179+.096*sin(i))+radial(i*2.4)*.154+bend*.26)*height
        p.stem(joint, tip, .022, oak, 5, .009)
        p.tuft(tip, vec([.151, .176, .132])*height, leaf*p.rng.uniform(.734, 1.637), 7, 3, .209)


def burrow(p, x, z, radius):
    mound(p, x, z, radius*1.52, radius*1.24, radius*.932, umber)
    for s in (-1, 1):
        a = vec([x+s*radius*.506, radius*.358, z+radius*1.028])
        direction = unit(forward+up*.457)
        turned(p, a, direction, [(0, radius*.352), (radius*.172, radius*.369),
                                 (radius*.185, radius*.284), (radius*.091, radius*.194)], soil, 13)
        p.stem(a, a+direction*radius*.115, radius*.277, dark*.187, 14, cap=True)
        debris(p, a[0], a[2]+radius*.399, radius*.32, 7, clay)


def woodlot(p, kind):
    if kind == "nest":
        mound(p, 0, 0, .37, .334, .097, leaf)
        nest(p, up*.071, .229, True)
        for i in range(3):
            frond(p, radial(i*tau/3)*.258, .197, turf)
    elif kind == "ants":
        mound(p, 0, 0, .433, .417, .364, umber)
        for i in range(37):
            a = i*2.4
            r = p.rng.uniform(.042, .371)
            centre = radial(a)*r+up*(.356-1.071*r*r)
            twig = radial(a*.773)*.086
            p.stem(centre-twig, centre+twig, .012, rope if i%4 else bark, 4, .006)
        for i in range(3):
            mound(p, .129*cos(i*2), .114*sin(i*2), .048, .052, .017, dark, .342)
    elif kind == "bramble":
        for i in range(9):
            d = radial(i*2.4)
            foot = d*.081
            tip = d*.236+up*(.347+.107*sin(i))
            p.stem(foot, tip, .019, bark, 5)
            p.tuft(tip, vec([.214, .169, .171]), leaf*(.932+.369*sin(i)), 8, 4, .225)
            for j in range(3):
                pos = tip+up*.118+d*.074+radial(j*2.4)*.053
                p.tuft(pos, vec([.045]*3), vec([.138, .033, .096]), 5, 2)
    elif kind == "morels":
        mound(p, 0, 0, .373, .326, .109, turf*.682)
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
            mound(p, base[0], 0, .293, .211, .131, soil)
            mound(p, base[0]-.098, -.071, .229, .147, .154, leaf)
            p.stem(base, base+up*.197, .156, bark, 9, .142, True)
            for j in range(2):
                sapling(p, base+side*(j-.5)*.216, p.rng.uniform(.483, .886), radial(j*3.1)*.172)
            frond(p, base+forward*.157, .179, rush)
    elif kind == "tracks":
        mound(p, 0, .087, .86, .297, .069, umber)
        for i in range(2):
            sapling(p, vec([i*1.266-.633, 0., -.079]), 1.096, side*(i-.5)*.224)
        for i in range(4):
            for j in (-1, 1):
                mound(p, .253*(i-1.5), .136+.071*(-1)**i+j*.043, .089, .032, .027, dark, .061)
        for j in range(3):
            beam(p, (-.221, .079, -.092+j*.039), (.142, .081, -.17+j*.046), .018, .023, clay)
    elif kind == "arch":
        for j in range(5):
            last = None
            for i in range(10):
                a = i*tau/18
                point = vec([(.706-.062*j)*cos(a)+.082*sin(a*2+j),
                             (.652-.109*j+.056*cos(i+j))*sin(a),
                             .099*(j-2)+.087*cos(i+j)])
                if last is not None:
                    r = .054+.014*cos(i+j)
                    p.stem(last, point, r, oak if j%2 else bark, 6, r*.937)
                    if j == 0:
                        p.tuft(point+up*.054, vec([.106, .067, .092]), turf*.75, 6, 3)
                if i%2 == 0:
                    p.stem(point, point+forward*.146-up*point[1]*.726, .037, dark, 5, .008)
                last = point
        for x in (-.622, .622):
            mound(p, x, 0, .237, .306, .22, turf)
    elif kind == "ivy":
        log(p, vec([-.772, .174, -.074]), vec([.764, .207, .037]), .178)
        for i in range(29):
            foot = side*(i-14)*.052+up*.191
            d = forward*cos(i*.811)+up*sin(i*.811)
            p.tuft(foot+d*.216, vec([.104, .076, .093]), leaf*p.rng.uniform(.614, 1.411), 6, 3)
    elif kind == "sticks":
        for i in range(5):
            mound(p, .338*(i-2), .023, .288, .177, .206, soil)
        for j in range(31):
            x = p.rng.uniform(-.476, .459)
            h = .073+.115*(j%4)
            z = .17*cos(j*2.4)
            p.stem((x-.436, h, z), (x+.46, h+.062, -.56*z), .062, oak*(.67+.47*sin(j)), 6, .042, True)
        for x in (-.74, -.351, .235, .741):
            p.stem((x, 0, .192), (x+.123, .59, .208), .049, bark, 7, cap=True)
    elif kind == "hollow":
        mound(p, .276, .01, .521, .686, .104, soil)
        mound(p, .365, .092, .378, .437, .066, wet, .063)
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
            mound(p, pos[0], pos[2], .172, .156, .213, turf)
    elif kind == "fairy":
        for i in range(18):
            r = .607+.05*sin(i*3)
            foot = radial(i*tau/18)*r
            mushroom(p, foot, p.rng.uniform(.161, .347), rust if i%4 else bone)
            mound(p, foot[0], foot[2], .161, .163, .067, leaf)
        for j in range(3):
            frond(p, radial(j*tau/3)*.304, .274, rush)
    elif kind == "hazel":
        mound(p, 0, 0, .494, .472, .229, bark)
        for i in range(8):
            d = radial(i*2.4)
            sapling(p, d*.123+up*.089, p.rng.uniform(.692, 1.274), d*.514)
            frond(p, d*.401, .323, turf)
    elif kind == "rookery":
        for j in range(3):
            base = vec([.839*(j-1), 0., .216*sin(j*4)])
            top = base+up*(1.242+.274*sin(j))+side*.171
            p.stem(base, top, .147, bark, 8, .079, True)
            mound(p, base[0], base[2], .277, .263, .154, turf*.83)
            for i in range(6):
                d = radial(i*2.4)
                p.stem(base+up*.263, base+d*.336, .083, dark, 6, .029)
                joint = top+d*.326-up*.166
                p.stem(top-up*.489, joint, .069, oak, 6, .042)
                p.stem(joint, joint+up*.452+d*.129, .043, bark, 6, .01)
                if i%3 == 0:
                    nest(p, joint-up*.024, .189)
            nest(p, top-up*.068, .228)
    elif kind == "glade":
        for a, b in [((-1.042, .162, -.29), (.337, .191, -.662)),
                     ((.506, .159, -.574), (1.095, .171, .516)),
                     ((-.312, .105, .561), (-1.064, .146, .407))]:
            log(p, vec(a), vec(b), .151)
        for i in range(18):
            a = i*tau/18
            foot = vec([.874*cos(a), 0., .52*sin(a)])
            mound(p, foot[0], foot[2], .242, .209, .123, leaf)
            frond(p, foot+up*.076, p.rng.uniform(.223, .376), turf if i%4 else rush)
        for i in range(7):
            mushroom(p, vec([-.524+.116*sin(i), 0., .217*cos(i)]), .223, rust)
    else:
        raise ValueError(kind)


FAMILIES = {
    "verge": (verge, "gully"),
    "delve": (delve, "cavern"),
    "woodlot": (woodlot, "roots"),
}


def assemble(folder, family=None):
    """The catalog owns footprint dimensions. Emit a single material per model."""
    folder.mkdir(exist_ok=True, parents=True)
    data = Path(__file__).resolve().parents[1]/"src/Core/data"
    with (data/"scenery.csv").open(encoding="utf-8-sig") as file:
        shapes = {row["id"]: row["footprint"].split("/") for row in csv.DictReader(file)}
    with (data/"scenery-models.csv").open(encoding="utf-8-sig") as file:
        for row in csv.DictReader(file):
            name = row["model"]
            prefix, _, kind = name.partition("_")
            if prefix not in FAMILIES or family and prefix != family:
                continue
            shape = shapes[row["row"]]
            w, h = len(shape[0]), len(shape)
            build, bed = FAMILIES[prefix]
            p = Formation(bed, False)
            p.rng.seed(name)
            build(p, kind)
            scale = p.footprint_scale(w, h)
            for i, (point, normal, uv, tint) in enumerate(p.vertices):
                point = point*scale
                point[1] = max(0., point[1])
                p.vertices[i] = point, normal, uv, tint
            cap = 10000 if w == 3 else 1500*w*h
            if prefix == "delve":
                stone_export(p, folder, name, cap, "tilted_slate")
            else:
                timber_export(p, folder, name, cap)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
