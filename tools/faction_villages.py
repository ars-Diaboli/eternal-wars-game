"""Eight unflagged settlement assemblies on a three-tile square. See the production brief."""
import argparse
from math import sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import Plot, bark, dark, export, iron, leaf, oak, radial, red, rope, straw, vec
from landscape_finish import Landscape, grass, scree, spray
from rural_vehicles import beam, turned, up
from scenery_parts import unit
from site_architecture import STYLES

brass = vec([.57, .294, .081])
bone = vec([.77, .597, .336])
shade = vec([.032, .022, .017])


def paint(code):
    return (vec(list(bytes.fromhex(code)))/255.)**2.15


def settle(p, size):
    """Keep the original fitted dimensions and the waterline through the final surface wear."""
    p.finish(1)
    points, normals, uv, tint = map(np.array, zip(*p.vertices))
    scale = size / np.ptp(points, axis=0)
    points[:, (0, 2)] -= (points.min(0) + points.max(0))[[0, 2]] / 2
    points *= scale
    normals /= scale
    if p.tidal:
        # Braced pile ends project below the landing. Leave the walking deck dry.
        points[:, 1] += -.34039 - points[:, 1].min()
    p.vertices = list(zip(points, normals, uv, tint))


def telescope(p, base, axis, length):
    """Ash tripod, sliding tubes, lens hood and recessed glass."""
    axis = unit(vec(axis))
    for i in range(3):
        foot = base + radial(i*tau/3+.27)*.246
        p.stem(foot, base+up*.421, .024, oak, 7, .036)
        p.stem(foot, foot+(base+up*.421-foot)*.22, .029, iron, 7)
    joint = base + up*.437
    turned(p, joint, up, [(-.073, .082), (.01, .061), (.05, .037)], brass*.61)
    centre = joint + up*.084
    for a, b, r, tint in ((-.48, -.35, .036, iron), (-.35, -.1, .049, brass),
                          (-.12, .29, .071, bark), (.27, .47, .092, brass)):
        turned(p, centre, axis, [(a*length, r*.89), (b*length, r)], tint, 12, True)
    for t, r in ((-.39, .041), (-.19, .053), (-.09, .074), (.16, .076), (.29, .093), (.47, .106)):
        turned(p, centre+axis*t*length, axis, [(-.014, r), (.014, r), (.014, .77*r)],
               brass if t < .29 else brass*.53, 12)
    p.stem(centre+axis*(length*.47), centre+axis*(length*.47+.005),
           .081, vec([.014, .058, .081]), 12, cap=True)


def hearth(p, centre, width, depth):
    """An iron-bound hearth with a thin glow between spent coals."""
    x, y, z = centre
    p.box(x, y, z, width, .023, depth, vec([.61, .082, .013]))
    for s in (-1, 1):
        p.box(x+s*width/2, y-.048, z, .04, .125, depth+.064, iron)
        p.box(x, y-.048, z+s*depth/2, width, .095, .039, iron)
    for i in range(23):
        p.tuft(centre+vec([width*p.rng.uniform(-.43, .43), .034, depth*p.rng.uniform(-.42, .42)]),
               [.057, .044, .064], shade*p.rng.uniform(.36, 1.77), 5, 2, .26)


def billets(p, point, count, length):
    """Stack bark-on timber with broken sapwood, exposed rings and two retaining stakes."""
    for s in (-1, 1):
        root = point + vec([s*length*.4, 0, .19])
        p.stem(root, root+up*.32, .031, bark, 7, .024, True)
    for i in range(count):
        z = (i%3-1)*.119+.053*((i//3)%2)
        start = point + vec([-length/2, .066+.108*(i//3), z])
        end = start + vec([length+p.rng.uniform(-.065, .049), .012, .008*sin(i)])
        p.stem(start, end, .064, bark*p.rng.uniform(.54, 1.19), 8, .069)
        for side, pos in ((1, end), (-1, start)):
            tip = pos + vec([.008*side, 0, 0])
            p.stem(pos, tip, .054, rope, 8, .052, True)
            p.stem(tip, tip+vec([.006*side, 0, 0]), .034, oak, 7, .026, True)


def courses(p, x, z, y, w, d, h, tint, rows):
    p.box(x, y, z, w-.02, h, d-.02, tint*.68)
    height = h/rows
    for row in range(rows):
        for side in (-1, 1):
            # Break the mortar lines at alternate half-blocks.
            n = 4+row%2
            for i in range(n):
                xx = x+((i+.5)/n-.5)*w
                p.box(xx, y+row*height, z+side*(d-.038)/2, w/n-.005, height*.94, .04,
                      tint*p.rng.uniform(.78, 1.17))
            p.box(x+side*(w-.036)/2, y+row*height, z, .04, height*.94, d-.055, tint*.89)


def door(p, z, y, colour, pointed=False):
    p.box(0, y, z, .238, .352, .033, shade)
    for i in range(5):
        p.box((i-2)*.036, y+.018, z+.02, .033, .296, .022, dark*(1.+i*.11))
    for h in (.074, .251):
        p.box(0, y+h, z+.042, .193, .023, .017, iron)
    for s in (-1, 1):
        p.box(.116*s, y, z+.016, .043, .359, .071, colour)
        if pointed:
            beam(p, (.139*s, y+.345, z), (0, y+.485, z), .079, .044, colour)
    if not pointed:
        p.box(0, y+.33, z+.013, .316, .063, .095, colour)
    for i in range(2):
        p.box(0, y, z+.074+i*.071, .338, .082-.04*i, .082, colour*.8)


def gable(p, y, roof, wall, timber):
    for s in (-1, 1):
        p.face([(-s*.453, y, s*.35), (s*.453, y, s*.35), (0, y+.393, s*.35)], wall)
        beam(p, (s*.552, y-.064, 0), (0, y+.401, 0), .891, .054, roof*.49)
        for row in range(6):
            # Overlapping slate or clay courses, half-tile joints stepped along the slope.
            a = vec([s*.546*(1-row/6), y-.047+row*.077, 0])
            b = a+vec([-s*.101, .081, 0])
            for i in range(7+row%2):
                low = max(-.445, (i-.5*(row%2))*.127-.445)
                high = min(.445, (i+1-.5*(row%2))*.127-.445)
                z = (low+high)*.5
                lip = a+vec([s*p.rng.uniform(.015, .034), .012, z])
                beam(p, lip, b+[0, 0, z], high-low-.003, .037, roof*p.rng.uniform(.67, 1.39))
        for end in (-1, 1):
            beam(p, (s*.555, y-.057, .446*end), (0, y+.412, .446*end), .038, .046, timber)
        beam(p, (0, y+.054, s*.365), (0, y+.365, s*.365), .043, .056, timber)
    for j in range(6):
        p.box(0, y+.397, (j-2.5)*.154, .092, .072, .151, roof*p.rng.uniform(.98, 1.42))
    for i in range(5):
        p.box(-.263, y+.122+.077*i, -.14, .14, .076, .152, wall*p.rng.uniform(.33, .71))
    p.box(-.263, y+.501, -.14, .178, .057, .187, wall*.43)
    p.box(-.263, y+.556, -.14, .114, .008, .117, shade)


def fleche(p, y, radius, height, colour, sides):
    """Concave spire with stepped slate seams and raised hip ribs."""
    for i in range(5):
        t = i/5
        top = ((4-i)/5)**1.62*radius+.012
        bottom = (1-t)**1.62*radius+.036
        for j in range(sides):
            a, b = radial(tau*j/sides), radial(tau*(j+1)/sides)
            lo, hi = up*(y+t*height), up*(y+(t+.216)*height)
            p.face([lo+a*bottom, hi+a*top, hi+b*top, lo+b*bottom],
                   colour*p.rng.uniform(.68, 1.31))
            beam(p, lo+a*bottom, hi+a*top, .025, .024, colour*1.62)
            beam(p, lo+a*bottom, lo+b*bottom, .021, .034, colour*.73)
    p.stem(up*(y+height-.067), up*(y+height+.043), .042, iron, 7, .011, True)


def square_house(p, style, tall):
    w, d = .91, .70
    y = .69 if tall else .56
    wall, trim, foot, roof = map(paint, style[:4])
    kind = style.crown
    courses(p, 0, 0, 0, w+.05, d+.05, .176, foot, 2)
    courses(p, 0, 0, .17, w, d, y-.17, wall*(.73 if kind == "dome" else .91), 4)
    door(p, d/2, .052, bark if kind == "slate" else trim, kind in ("needle", "steeple"))
    for s in (-1, 1):
        x = .285*s
        p.box(x, .263, .361, .125, .19, .024, shade)
        p.box(x, .249, .383, .16, .025, .049, trim)
        p.box(x, .283, .379, .017, .166, .014, trim*.66)
        p.box(x, .364, .379, .12, .016, .014, trim*.66)
        if kind == "slate":
            for edge in (-1, 1):
                p.box(.44*s, .136, edge*.344, .068, y-.136, .068, bark)
                beam(p, (s*.44, .17, edge*.32), (s*.44, y, 0), .053, .049, oak)
        if kind == "needle":
            p.stem((.423*s, .062, .36), (s*.51, y+.25, .36), .103, trim, 5, .008)
        if kind in ("needle", "steeple"):
            for side in (-1, 1):
                beam(p, (x+.076*side, .44, .38), (x, .537, .38), .043, .033, trim)
                p.box(x+.069*side, .264, .38, .029, .182, .043, trim)
        if kind == "slate":
            for side in (-1, 1):
                p.box(x+.09*side, .269, .388, .061, .187, .033, oak)
            p.box(x, .456, .369, .203, .041, .064, bark)
    p.box(0, y-.055, 0, w+.081, .068, d+.076, bark if kind == "slate" else trim)
    if kind == "slate":
        gable(p, y, roof if tall else vec([.259, .081, .046]), wall, oak)
    elif kind == "dome":
        p.box(0, y, 0, .98, .094, .82, wall)
        profile = [(0, .39), (.12, .38), (.24, .317), (.345, .2), (.391, .059)]
        origin = vec([0, y+.092, 0])
        verdigris = vec([.061, .197, .181])
        turned(p, origin, up, profile, verdigris, 16, True)
        for level, radius in profile[:4]:
            p.hoop(origin+up*level, radius, .011, verdigris*.64, 16)
        for i in range(8):
            d = radial(i*tau/8)
            for (a, r), (b, q) in zip(profile, profile[1:]):
                p.stem(origin+a*up+r*d, origin+b*up+q*d, .015, brass, 5)
        turned(p, origin, up, [(.376, .079), (.426, .069), (.55, .013)], brass, 8, True)
        if tall:
            # Sliding observatory shutters follow the curve and leave a narrow dark slit.
            for a, b in zip(profile, profile[1:]):
                u = origin+up*a[0]+vec([0, .018, a[1]+.014])
                v = origin+up*b[0]+vec([0, .018, b[1]+.014])
                beam(p, u, v, .082, .029, shade)
                for s in (-1, 1):
                    d = vec([s*.081, 0, -.006])
                    beam(p, u+d, v+d, .104, .064, verdigris*1.35)
                    beam(p, u+d*.46, v+d*.46, .022, .083, brass*.71)
    elif kind == "vent":
        for i in range(3):
            w, d = .999-.158*i, .833-.13*i
            p.box(0, y+i*.073, 0, w, .078, d, roof*(.7+.23*i))
            for j in range(5):
                p.box((j-2)*w/5, y+i*.073, d/2, w/5-.004, .076, .071,
                      wall*p.rng.uniform(.54, 1.21))
        for s in (-1, 1):
            # Smoke-blackened lip inside a riveted cast sleeve.
            a = vec([s*.147, y+.194, .054])
            h = .327+.051*s
            turned(p, a, up, [(0, .143), (.115, .121), (h, .079), (h+.019, .096),
                               (h+.068, .092), (h+.068, .063), (.109, .057)], trim*.81, 9)
            p.hoop(a+up*.127, .116, .017, iron, 9)
            p.hoop(a+up*(h+.052), .088, .014, iron, 9)
            p.stem(a, a+up*h, .058, shade*.51, 9, cap=True)
    elif kind == "needle":
        fleche(p, y, .577, .643, vec([.119, .066, .16]), 8)
        for s in (-1, 1):
            p.stem((s*.37, y, -.21), (s*.51, y+.51, -.21), .057, trim, 5, .002)
    else:
        for i in range(3):
            for j in range(5):
                w = (1.06-.22*i)/5
                p.box((j-2)*w, y+i*.097, 0, w-.004, .098, .892-.209*i,
                      roof*p.rng.uniform(.8, 1.59))
            p.box(0, y+i*.097, 0, 1.08-.22*i, .023, .91-.209*i, trim*.76)
        p.box(0, y+.26, 0, .175, .152, .169, foot)
        p.box(0, y+.398, 0, .241, .045, .231, trim)


def round_house(p, style, tall):
    kind = style.crown
    wet = kind == "reed"
    base = .255 if wet else .118 if kind == "leaf" else .053
    h = base+(.524 if tall else .391)
    skin = paint(style.wall)
    roof = {"leaf": vec([.077, .168, .053]), "reed": straw*.398, "hide": paint(style.roof)}[kind]
    if wet:
        for i in range(9):
            p.box((i-4)*.11, base-.081, .05, .105, .083, 1.02, oak*p.rng.uniform(.71, 1.16))
    turned(p, (0, 0, 0), up, [(base, .437), (h, .39)], skin, 12, True)
    for i in range(10):
        d = radial(tau*i/10)
        foot = .469*d if not wet else .432*d-.31*up
        p.stem(foot, .398*d+(h+.019)*up, .045, bark, 7, .031)
        if kind == "leaf":
            p.stem(.442*d+up*.225, .575*d+up*(h+.139), .056, oak, 6, .012)
    door(p, .414, base, bark, kind == "leaf")
    if kind == "hide":
        # Tensioned skins dip between the poles. Sewn laps protect a central smoke hole.
        def tent(i, t):
            point = radial(i*tau/24)
            sag = .046*(i%2)*(1-t)
            return point*(.601-.513*t)+up*(h+.391*t**1.41-sag)

        for i in range(24):
            colour = roof*p.rng.uniform(.66, 1.24)
            for j in range(4):
                a, b = tent(i, j/4), tent(i, (j+1)/4)
                p.face([a, b, tent(i+1, (j+1)/4), tent(i+1, j/4)], colour*(.84+.097*j))
                if i%2 == 0:
                    p.stem(a, b, .009, dark, 4)
            p.face([tent(i, 0)-.071*up, tent(i, 0), tent(i+1, 0), tent(i+1, 0)-.071*up],
                   colour*.68)
        p.hoop(up*(h+.387), .088, .023, dark, 14)
    else:
        for i in range(4):
            # Ragged sheaves for reed roofs; deep, folded overlapping shingles for leaf roofs.
            rise = .114 if kind == "leaf" else .104
            y = h+i*rise
            r = .588-.124*i
            turned(p, (0, y, 0), up, [(-.051, r*.971), (0, r), (rise, r-.136)], roof*.79, 16, True)
            count = 32-i*4
            for j in range(count):
                d = radial(tau*(j+i*.41)/count)
                v = vec([-d[2], 0, d[0]])*r*tau/count*.67
                a = d*r+up*y
                b = d*(r-.152)+up*(y+rise+.03)
                edge = a+d*p.rng.uniform(.021, .068)-up*p.rng.uniform(.029, .091)
                if wet:
                    p.stem(edge, b, r*3.93/count, roof*p.rng.uniform(.68, 1.23), 5, r*2.7/count)
                else:
                    ridge = a+up*.041
                    for side in (-1, 1):
                        wing = a+v*side+up*.008
                        colour = roof*p.rng.uniform(.78, 1.62)
                        p.face([edge, wing, ridge], colour*.88)
                        p.face([ridge, wing, b], colour)
        turned(p, (0, h, 0), up, [(.361, .162), (.448, .093), (.504, .032)], bark, 9, True)
    if kind == "hide":
        for s in (-1, 1):
            p.stem((-.14*s, h+.166, 0), (.137*s, h+.62, 0), .031, oak, 6, .023, True)
            p.stem((.19*s, base, .416), (.226*s, .42, .418), .061, bone, 6, .009)
    if wet:
        for i in range(4):
            p.hoop(up*(h+.442+.026*i), .114-i*.019, .016, rope*.58, 12)
        for side in (-1, 1):
            beam(p, (.375*side, -.188, .276), (-.375*side, .196, .276), .054, .063, dark)
            beam(p, (.37*side, -.213, .278), (.37*side, .174, -.278), .054, .061, bark)


def workyard(p, style):
    kind = style.crown
    if kind == "slate":
        for x, z in ((-.145, .64), (.199, .717), (.042, .953)):
            for j in range(3):
                p.box(x, .063*j, z, .262, .058, .216, oak*(.84+.24*j))
            for off in (-.11, .11):
                p.box(x+off, 0, z, .028, .223, .236, dark)
            for i in range(8):
                p.tuft((x+(i%3-1)*.063, .207, z+(i//3-1)*.061), [.042]*3,
                       red*p.rng.uniform(.26, .85)+vec([.047, .035, .006]), 6, 3)
        p.fence((-.998, 0, .982), (-.342, 0, .982), .285, 3)
        # A screw press above the slatted fruit tub.
        press = vec([-.627, 0, .753])
        turned(p, press, up, [(0, .174), (.209, .159), (.209, .13), (.146, .126)], oak, 12, True)
        for y in (.057, .157):
            p.hoop(press+up*y, .169, .014, iron, 12)
        for s in (-1, 1):
            p.box(-.627+s*.197, 0, .753, .056, .393, .082, bark)
        p.box(-.627, .366, .753, .527, .054, .11, bark)
        p.stem(press+up*.146, press+up*.549, .036, oak, 7, cap=True)
        beam(p, (-.798, .512, .672), (-.441, .512, .844), .027, .032, oak)
    elif kind == "dome":
        telescope(p, vec([.009, 0, .57]), (.863, .438, .163), .872)
        sundial = vec([.399, 0, .978])
        turned(p, sundial, up, [(0, .119), (.053, .106), (.067, .071), (.239, .071),
                                (.275, .181), (.306, .181)], paint(style.wall), 10, True)
        p.hoop(sundial+up*.312, .172, .021, brass)
        p.face([sundial+up*.31, sundial+up*.31+radial(.29)*.14, sundial+up*.435], brass)
    elif kind == "vent":
        courses(p, 0, .642, 0, .585, .44, .274, paint(style.foot), 3)
        hearth(p, vec([0, .274, .642]), .517, .342)
        for s in (-1, 1):
            p.stem((.355*s, 0, .648), (.355*s, .534, .648), .033, iron, 6)
        beam(p, (-.413, .504, .648), (.413, .504, .648), .053, .056, iron)
        for i in range(5):
            x = (i-2)*.103
            beam(p, (x, .347, .511), (x, .615, .826), .039, .042, brass*.71)
    elif kind == "reed":
        for i in range(11):
            p.box(0, .148, .06+i*.098, .644, .067, .093, oak*p.rng.uniform(.76, 1.22))
        for x in (-.271, .271):
            p.stem((x, -.326, .902), (x, .698, .902), .031, bark, 7, cap=True)
            p.stem((x, -.305, .382), (x, .308, .382), .035, dark, 7, cap=True)
            p.box(x, .104, .495, .071, .052, 1.161, bark)
            beam(p, (x, -.147, .902), (x, .131, .382), .044, .059, bark)
            for j in range(3):
                p.hoop(vec([x, .246+.026*j, .902]), .043, .014, rope, 9)
        p.box(0, .646, .902, .645, .039, .05, oak)
        for i in range(6):
            x = -.211+i*.082
            fish = vec([x, .637-p.rng.uniform(.094, .144), .924])
            tint = vec([.32, .402, .422])*p.rng.uniform(.46, .94)
            p.tuft(fish, [.033, .103, .041], tint, 7, 4)
            p.stem(fish+up*.084, (x, .681, .902), .009, rope, 4)
            p.face([fish-.066*up, fish+vec([-.034, -.155, .012]), fish+vec([.044, -.151, -.021])], tint*.5)
    elif kind == "hide":
        p.fence((-.717, 0, 1.064), (.743, 0, 1.064), .226)
        for s in (-1, 1):
            p.fence((.37*s, 0, .36), (.37*s, 0, 1.064), .256, 3)
        # Sheaves bound into low fodder stacks inside the pen.
        for i in range(3):
            pos = vec([-.183+i*.184, 0., .735-.045*i])
            for j in range(15):
                d = radial(j*2.4)
                p.stem(pos+d*.103, pos+d*.039+up*p.rng.uniform(.193, .363),
                       .032, straw*p.rng.uniform(.31, .75), 5, .012, True)
            p.hoop(pos+up*.135, .098, .017, bark, 10)
    elif kind == "leaf":
        billets(p, vec([0, 0, .662]), 7, .704)
        stump = vec([-.536, 0, .626])
        p.stem(stump, stump+up*.182, .161, bark, 9, .131, True)
        p.stem(stump+up*.181, stump+up*.189, .11, rope*.75, 9, cap=True)
        beam(p, stump+vec([-.028, .374, -.161]), stump+vec([.038, .227, .036]), .027, .032, oak)
        p.box(-.499, .166, .661, .105, .083, .047, iron)
        for s in (-1, 1):
            p.stem((.316*s, 0, .482), (.343*s, .37, .482), .036, bark, 6)
            for i in range(5):
                root = vec([s*(.612+.117*i), .026, .898])
                for j in range(4):
                    spray(p, root, radial(j*2.4)+up*1.41, p.rng.uniform(.116, .247), leaf)
    elif kind == "needle":
        p.box(0, .03, .633, .53, .197, .456, dark)
        for i in range(9):
            a = vec([(i%3-1)*.142, .216, .63+(i//3-1)*.125])
            h = p.rng.uniform(.122, .271)
            axis = up+radial(i)*p.rng.uniform(.22, .58)
            turned(p, a, unit(axis), [(0, .079), (.71*h, .069), (h, .012)],
                   vec([.194, .106, .246])*p.rng.uniform(.58, 1.53), 6, True)
        for x in (-.262, .262):
            p.box(x, .01, .633, .051, .269, .49, iron)
        # Faceting wheel on two short A frames.
        for x in (-.654, -.405):
            for s in (-1, 1):
                beam(p, (x, 0, .812+s*.17), (x, .283, .812), .054, .049, oak)
        axle = vec([1., 0, 0])
        turned(p, vec([-.536, .26, .812]), axle, [(-.081, .196), (-.059, .216),
                                                 (.059, .216), (.081, .196)], paint(style.trim), 14, True)
        p.stem((-.719, .26, .812), (-.329, .26, .812), .037, iron, 8, cap=True)
        beam(p, (-.344, .26, .812), (-.344, .158, .926), .038, .036, iron)
    else:
        p.fence((-.946, 0, 1.02), (.445, 0, 1.02), .26, 9)
        for i in range(4):
            p.box((i%2-.5)*.286, .021+(i//2)*.126, .549, .263, .121, .522,
                  paint(style.trim)*(.81+.116*i))
        for j in range(3):
            x = .458+j*.19
            h = .262+.056*j
            p.box(x, 0, .942, .179, .051, .194, paint(style.foot))
            p.box(x, .048, .942, .146, h, .147, paint(style.trim))
            p.box(x, .038+h, .942, .175, .058, .196, paint(style.wall))
            for s in (-1, 1):
                beam(p, (x+s*.093, .087+h, .942), (x, .191+h, .942), .205, .031, paint(style.trim))
        scree(p, vec([.512, 0, 1.039]), .182, 18)


# (anchor x, depth, scale, facing angle). Keep a usable yard on the south side.
YARDS = {
    "slate": ((-.17, -.57, 1.16, -.09), (-.83, .23, .68, .59), (.737, .156, .82, -.42)),
    "dome": ((.036, -.58, 1.183, 0), (-.793, .292, .72, .386), (.798, .292, .72, -.386)),
    "steeple": ((-.42, -.518, 1.27, .01), (.658, -.548, .761, -.09), (.714, .283, .64, -.4)),
    "vent": ((.31, -.54, 1.18, -.07), (-.707, -.431, .78, .074), (-.78, .36, .614, .481)),
    "needle": ((-.181, -.529, 1.14, -.146), (-.754, .326, .572, .43), (.684, .161, .844, -.571)),
    "leaf": ((-.278, -.564, 1.17, .18), (.828, -.194, .716, -.63), (-.834, .336, .673, .316)),
    "hide": ((.023, -.566, 1.217, .101), (-.842, .066, .739, .771), (.833, .173, .712, -.816)),
    "reed": ((.338, -.544, 1.021, -.109), (-.676, -.252, .806, .174), (.711, .426, .644, -.641)),
}


def details(p, style, tall):
    """Regional roof structures, eaves, downbraces and recessed side openings."""
    kind = style.crown
    y = .69 if tall else .56
    trim, stone, roof = map(paint, (style.trim, style.foot, style.roof))
    if kind in ("reed", "leaf", "hide"):
        base = .255 if kind == "reed" else .118 if kind == "leaf" else .053
        y = base+(.524 if tall else .391)
        count = 12 if kind == "hide" else 16
        for i in range(count):
            d = radial(i*tau/count)
            if kind == "leaf":
                tip = d*p.rng.uniform(.593, .742)+up*(y+.109*sin(i))
                knee = d*.412+up*(y-.132)
                p.stem(knee, tip, .036, bark, 6, .012)
                p.stem(d*.361+up*.37, d*.564, .053, dark, 6, .018)
                for j in range(3 if i%4 < 2 else 1):
                    spray(p, tip, radial(i*tau/count+.45*(j-1))-up*p.rng.uniform(.47, 1.33),
                          p.rng.uniform(.125, .261), leaf*p.rng.uniform(.51, .93), 8)
            elif kind == "reed":
                a = radial((i+.5)*tau/16)
                p.stem(a*.384+up*(y+.125), a*.608+up*(y-p.rng.uniform(.049, .167)),
                       .02, straw*p.rng.uniform(.26, .63), 4, .013)
                p.stem(d*.487-up*.228, d*.412+up*.389, .038, dark, 6, .027)
            else:
                p.stem(d*.589+up*(y+.016), d*.691, .014, rope*.49, 4)
                p.stem(d*.686, d*.669+up*.138, .031, bark, 5, .016, True)
        if kind == "hide":
            for i in range(3):
                p.hoop(up*(y-.094-.053*i), .428, .023, bark, 16)
        return
    for s in (-1, 1):
        for j in range(3):
            z = (j-1)*.201
            p.box(.459*s, .267, z, .026, .193, .098, shade)
            p.box(.482*s, .247, z, .055, .029, .146, stone)
            if kind == "slate":
                beam(p, (s*.451, y-.184, z), (s*.546, y-.031, z), .041, .047, bark)
            else:
                for side in (-1, 1):
                    beam(p, (s*.471, .449, z+side*.063), (s*.471, .523, z), .026, .035, trim)
        if kind == "slate":
            beam(p, (s*.332, y, .363), (0, y+.279, .363), .036, .037, bark)
            beam(p, (s*.286, .178, .379), (s*.417, y-.083, .379), .052, .045, bark)
            for i in range(5):
                p.box(s*.519, y-.076, (i-2)*.191, .123, .052, .041, dark)
        elif kind == "steeple":
            for z in (-.267, .267):
                for i in range(4):
                    p.box(s*(.539-i*.021), .164*i, z, .156-i*.019, .167, .166, stone)
                p.stem((s*.488, .649, z), (s*.476, 1.058, z), .092, roof, 5, .012)
        elif kind == "dome":
            for j in range(4):
                z = (j-1.5)*.216
                p.stem((s*.503, .053, z), (s*.503, y, z), .029, trim, 7, .021)
                p.box(s*.503, y-.083, z, .094, .066, .094, stone)
            if tall:
                tower = vec([s*.456, 0., -.322])
                turned(p, tower, up, [(0, .119), (.769, .09), (.799, .127),
                                       (.853, .089), (1.091, .019)], stone, 8, True)
        elif kind == "vent":
            # Cast-iron hoods with soot-dark throats.
            centre = vec([.292*s, y+.092, -.214])
            h = .411 if tall else .227
            turned(p, centre, up, [(0, .116), (h, .079), (h+.027, .107),
                                    (h+.091, .103), (h+.091, .068), (h-.061, .057)], iron, 8)
            for j in range(3):
                p.hoop(centre+up*(.039+.062*j), .106, .014, brass*.53, 10)
        elif kind == "needle":
            for z in (-.223, .223):
                a = vec([s*.593, 0., z])
                b = vec([s*.532, y*.86, z])
                p.stem(a, b, .077, stone, 6, .041)
                p.stem(b, vec([s*.31, y+.197, z]), .049, trim, 6, .029)
    if kind == "steeple" and tall:
        # A steep lantern with a capped, unlit belfry.
        for s in (-1, 1):
            for z in (-.117, .117):
                p.box(.117*s, y+.254, z, .057, .294, .057, stone)
        p.box(0, y+.526, 0, .377, .067, .377, trim)
        fleche(p, y+.573, .244, .571, roof, 4)


def outbuilding(p, style):
    """A low open-front work building groups with the principal house and cottage."""
    kind = style.crown
    wet = kind == "reed"
    base = .223 if wet else 0
    posts = bark if kind in ("reed", "slate", "leaf", "hide") else paint(style.wall)
    if wet:
        for i in range(9):
            p.box((i-4)*.111, .162, 0, .107, .061, .97, oak*p.rng.uniform(.67, 1.31))
    for s in (-1, 1):
        x = .413*s
        for z in (-.329, .329):
            foot = vec([x, -.326 if wet else 0, z])
            p.stem(foot, (x, base+.531, z), .062, posts, 7, .049)
            beam(p, (x, base+.283, z), (x*.47, base+.495, z), .056, .048, oak)
        p.box(x, base+.466, 0, .126, .078, .894, posts)
        p.box(0, base+.476, s*.341, .893, .063, .085, oak)
    for i in range(5):
        p.box(0, base+i*.091, -.348, .854, .088, .063, posts*p.rng.uniform(.64, 1.14))

    y = base+.532
    roof = paint(style.roof)
    if kind in ("vent", "steeple"):
        for j in range(3):
            for i in range(5):
                w = .208-.041*j
                p.box((i-2)*w, y+.073*j, 0, w-.005, .077, .873-.163*j,
                      roof*p.rng.uniform(.81, 1.39))
    else:
        h = {"dome": .135, "slate": .282, "needle": .428, "leaf": .267,
             "hide": .172, "reed": .322}[kind]
        for s in (-1, 1):
            beam(p, (s*.536, y-.053, 0), (0, y+h, 0), .917, .055, roof*.77)
            for j in range(8):
                z = (j-3.5)*.117
                for k in range(3):
                    a = vec([s*.181*(3-k), y+.111*h+(h+.054)*k/3-.031, z])
                    b = a+vec([-s*.201, (h+.038)/3, 0])
                    if wet:
                        p.stem(a, b, .077, roof*p.rng.uniform(.61, 1.31), 6, .059)
                    else:
                        beam(p, a, b, .114, .048, roof*p.rng.uniform(.78, 1.42))
            beam(p, (s*.542, y-.037, .468), (0, y+h, .468), .059, .069, posts)
        p.box(0, y+h, 0, .096, .075, 1.018, bark)

    # Keep stock in the open bay and leave a visible gap to the eaves.
    if kind == "slate":
        for x in (-.185, .185):
            cask = vec([x, 0, .107])
            turned(p, cask, up, [(0, .141), (.18, .173), (.357, .143)], oak, 11, True)
            for level in (.061, .296):
                p.hoop(cask+up*level, .151, .017, iron, 11)
    elif kind == "leaf":
        billets(p, vec([0, 0, .095]), 6, .627)
    elif kind in ("dome", "vent", "steeple", "needle"):
        for i in range(3):
            x = (i-1)*.243
            p.box(x, 0, .016, .21, .134+.058*i, .449, paint(style.trim)*(.61+.156*i))
            p.box(x, .134+.058*i, .016, .234, .043, .476, posts)
            if kind == "vent":
                turned(p, vec([x, y+.152, 0]), up, [(0, .094), (.179, .074), (.188, .095),
                                                     (.221, .095), (.221, .071), (.157, .067)], iron, 9)
    elif kind == "reed":
        for i in range(3):
            origin = vec([.213*(i-1), base, .153])
            turned(p, origin, up, [(0, .063), (.171, .115), (.251, .077), (.274, .078),
                                    (.274, .052), (.127, .073)], rope*.7, 9)
            p.hoop(origin+.151*up, .113, .014, bark, 9)
    else:
        p.fence((-.424, 0, .367), (.424, 0, .367), .263, 4)
        for i in range(7):
            x = (i-3)*.094
            p.stem((x, .011, .062), (x, .318+.051*sin(i), .152), .064, straw*.55, 7, .039, True)


# Fitted extents from the regional scenery brief, in cells.
VILLAGE_SIZE = {
    "slate": (2.580, 1.392, 2.196), "vent": (2.405, 1.560, 2.389),
    "dome": (2.574, 1.608, 2.326), "needle": (2.447, 1.523, 2.216),
    "steeple": (2.213, 2.125, 2.057), "leaf": (2.275, 1.049, 2.108),
    "hide": (2.479, 1.342, 2.304), "reed": (2.426, 1.702, 2.517),
}


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for kind in ("haven", "inferno", "academy", "stronghold", "sylvan", "swamp-bestiary", "dungeon", "necropolis"):
        style = STYLES[kind]
        name = "village_"+kind.replace("-", "_")
        plot = Landscape("fen" if style.crown == "reed" else "roots", name)
        build = round_house if style.crown in ("leaf", "hide", "reed") else square_house
        for i, (x, z, scale, turn) in enumerate(YARDS[style.crown]):
            house = Plot(name+str(i))
            if i == 2:
                outbuilding(house, style)
            else:
                build(house, style, i == 0)
                details(house, style, i == 0)
            plot.add(house, vec([x, 0, z]), scale, turn)
        workyard(plot, style)
        for i in range(12):
            if len(plot.faces)+90 > 10000:
                break
            pos = radial(i*2.4)*plot.rng.uniform(.844, 1.119)
            grass(plot, pos, plot.rng.uniform(.083, .229))
            if style.crown != "reed":
                scree(plot, pos, .114, 5)
        settle(plot, VILLAGE_SIZE[style.crown])
        export(plot, folder, name, 10000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
