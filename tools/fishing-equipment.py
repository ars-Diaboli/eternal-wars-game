"""Build the shore equipment in staging. See docs/papers/asset-reuse-production.md."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from farm_scenery import Plot, bark, radial
from rural_vehicles import beam, dark, iron, oak, turned
from scenery_parts import Part, export, models, unit, up, weather_wood

wicker = np.array([.42, .214, .078])
twig = np.array([.203, .094, .033])
rope = np.array([.70, .52, .31])


def basket(swamp):
    """Reusable lobster shell or round-shouldered willow trap with an open, recessed funnel."""
    part = Part()
    segments = 16
    height = .85 if swamp else 1.28
    def radius(f):
        return .54-.31*f+.16*sin(f*2.88) if swamp else .71-.208*f
    for i in range(segments):
        angle = tau*i/segments
        def rail(delta):
            return [radial(angle+delta+.052*sin(4*f+i))*(radius(f)+.006)+up*height*f
                    for f in (0, .34, .68, 1)]
        part.band(rail(.049), rail(-.049), [radial(angle)]*4, twig*(.81+.12*(i%4)), .6)
    rows = 10 if swamp else 9
    for j in range(1, rows+1):
        f = j/(rows+1)
        slope = (radius(f-.025)-radius(f+.025))/.05/height
        ring = [radial(i*tau/segments) for i in range(segments+1)]
        def edge(v):
            return [d*(radius(f+v/height)+.021*(-1)**(j+i))+up*(height*f+v+.013*sin(j+tau*i/8))
                    for i, d in enumerate(ring)]
        half = .024 if swamp else .032
        part.band(edge(-half), edge(half), [unit(d+up*slope) for d in ring],
                  wicker*(.46+.096*(j%4)+.37*f), 1.28)
    part.hoop(up*.035, radius(0), .043, twig*.56, 16)
    part.hoop(up*height, radius(1), .046, twig*.84, 16, 4)
    for j in range(1, 4):
        part.hoop(up*(height-.048*j), radius(1)*(1-.17*j), .024, wicker*(1.26-.26*j), 13)
    for i in range(10):
        d = radial(tau*i/10)
        part.stem(d*radius(1)+up*height, d*radius(1)*.44+up*(height-.154), .013, twig, 3)
    part.hoop(up*(height-.165), radius(1)*.44, .025, twig, 12)
    # A warped rim still follows the ends of the vertical stakes.
    for i, (point, normal, uv, color) in enumerate(part.vertices):
        x, y, z = point
        bend = y/height
        fit = 1+.067*sin(6*x+4*z)+.033*cos(11*z-6*y)
        place = np.array([x*fit+.069*bend, y*(1+.062*sin(6*z+3*x)), z*fit*.94])
        part.vertices[i] = place, normal, uv, color
    return part


def rushes():
    p = Part()
    for i in range(19):
        a = i*2.4
        d = np.array([cos(a), 0, sin(a)])
        spread = np.cross(d, up)*.031
        blade = [d*.091, up*(.37+.18*sin(i))+d*.14, up*(.49+.32*sin(3*a))+d*(.31+.118*cos(4*a))]
        p.band([blade[0]-spread*.24, blade[1]-spread, blade[2]],
               [blade[0]+spread*.24, blade[1]+spread, blade[2]+spread*.01], [up]*3,
               np.array([.16, .205, .037])*(.73+sin(a)*.35))
    for i in range(3):
        tip = np.array([.19*cos(2*i), .91-.11*i, .19*sin(2*i)])
        p.stem(tip*[.26, 0, .26], tip, .011, np.array([.12, .17, .03]), 4)
        p.stem(tip, tip+up*.145, .026, twig, 6, .017, True)
    return p


def cord(p, a, b, sag, radius=.018, steps=9):
    a, b = np.array(a), np.array(b)
    prev = a
    for t in np.linspace(0, 1, steps+1)[1:]:
        point = a+(b-a)*t-4*t*(1-t)*sag*up
        p.stem(prev, point, radius, rope, 4)
        prev = point


def coil(p, foot, r, count, steps=18):
    """Sweep a single line of rope so the turns can simplify without splitting."""
    sides = 6
    angles = np.arange(steps*count+1)*tau/steps
    axis = np.array([radial(t) for t in angles])
    centres = np.array([foot+d*(r+.013*cos(t*3+t*.31))+up*(.063*t/tau+.012*sin(2*t))
                        for t, d in zip(angles, axis)])
    def normals(j):
        a = tau*j/sides
        return axis*cos(a)+up*sin(a)
    for i in range(sides):
        p.band(centres+.033*normals(i), centres+.033*normals(i+1), normals(i+.5),
               rope*(.56+.17*sin(tau*(i+.5)/sides)), count)
    return centres[-1]


def creels(swamp):
    group = Part()
    shell = basket(swamp)
    if swamp:
        group.add(shell, (-.364, 0, .179))
        group.add(shell, (.429, 0, -.322), .76, .82)
        group.add(rushes(), (-.67, 0, -.46))
        group.stem((.856, 0, .268), (.91, .94, .277), .079, twig, 9, .063, True)
        for i in range(4):
            group.hoop(up*(.739+i*.038)+[.902, 0, .277], .079, .023, rope*.79, 10)
        cord(group, (-.083, .816, .337), (.903, .843, .339), .193, .023)
        cord(group, (.642, .617, -.216), (.903, .781, .279), .146)
        for i in range(4):
            group.stem((.919, .812-.093*i, .356), (.927, .71-.094*i, .369), .018, rope, 4)
    else:
        group.add(shell, (-.587, 0, .055))
        group.add(shell, (.662, 0, -.264), .816, .76)
        end = coil(group, np.array([.554, .046, .537]), .196, 3, steps=24)
        cord(group, end, (1.122, .131, .379), .064, .023, 6)
        turned(group, np.array([.826, .118, .366]), np.array([1., 0, 0]),
               [(0, .037), (.081, .097), (.354, .116), (.427, .065)], wicker*.63, 7, True)
        cord(group, (-.056, 1.211, .124), (.592, 1.031, .092), .274, .021)
    weather_wood(group, .21)
    return group


def drift_log(seed):
    """Battered timber with unequal broken ends and a short snapped limb."""
    p = Part()
    rng = np.random.default_rng(seed)
    bark = np.array([.173, .132, .089])*(.72+.29*seed)
    rays = [np.array([0, cos(t), sin(t)]) for t in np.arange(14)*tau/14]
    rings = []
    for j in range(10):
        x = -.5+j/9
        ring = []
        for i, d in enumerate(rays):
            cut = rng.uniform(-.048, .038) if j in (0, 9) else 0
            centre = np.array([x+cut, .141+.114*(.25-x*x), .048*sin(7*x+seed)])
            r = (.116-.047*x)*rng.uniform(.87, 1.13)
            ring.append(centre+r*d)
        rings.append(ring)
    for i, d in enumerate(rays):
        left = [ring[i] for ring in rings]
        right = [ring[(i+1)%len(rays)] for ring in rings]
        p.band(left, right, [d]*len(left), bark*rng.uniform(.68, 1.17), .85)
        if i%2 == 0:
            a = 1+i%3
            for j in range(a, a+4):
                p.stem(left[j], left[j+1], .016, bark*rng.uniform(.43, 1.56), 3, .007)
        for sign, k in [(-1, 0), (1, -1)]:
            if (i+seed)%5 == 1 and (seed+sign)%3:
                p.stem(left[k], left[k]+np.array([sign*rng.uniform(.018, .064), .018, -.009]),
                       .022, bark*1.41, 5, .007)
    for sign, k in [(-1, 0), (1, -1)]:
        centre = np.mean(rings[k], axis=0)
        for i, q in enumerate(rings[k]):
            start = len(p.vertices)
            for v in [centre, q, rings[k][i-1]]:
                p.vertices.append((v, np.array([sign, 0, 0]), v[1:]*3, bark*1.39))
            p.faces.append((start, start+1, start+2) if sign < 0 else (start, start+2, start+1))
    for i in range(3):
        point = rings[2+i*3][i+1]
        fork = point+np.array([-.061+.097*sin(seed+i), .106, .11*cos(i)])
        p.stem(point, fork, .047, bark*.76, 7, .032)
        p.stem(fork, fork+[.049, .105, .078], .033, bark, 5, .012, True)
        p.stem(fork, fork+[-.058, .026, .112], .025, bark, 5, .006, True)
    return p


def driftwood():
    group = Plot("driftwood")
    for i, (origin, angle, scale) in enumerate([
            ((.05, 0, .35), -.13, 1.12), ((.12, .035, -.35), .46, 1.01),
            ((-.19, .24, .04), -.52, .97), ((-.04, .35, .05), -1.32, .63),
            ((-.10, .51, .09), .16, .86)]):
        p = drift_log(i%3)
        p.vertices = [(point*[3.63, 1.6, 1.6], unit(n/[3.63, 1.6, 1.6]), uv, c)
                      for point, n, uv, c in p.vertices]
        group.add(p, origin, scale, angle)
    group.add(rushes(), (-1.59, 0, -.38), .81)
    group.add(rushes(), (1.55, 0, .45), .52)
    rng = np.random.default_rng(42)
    for i in range(31):
        x, z = rng.uniform(-1.91, 1.91), rng.uniform(-1, 1)
        size = rng.uniform(.089, .303)
        group.tuft((x, .12*size, z), [size*1.21, size*.92, size*.88],
                   np.array([.19, .181, .159])*rng.uniform(.62, 1.21), 7, 3, .27)
    for i in range(11):
        start = np.array([rng.uniform(-1.72, 1.72), .081, rng.uniform(-.86, .96)])
        bend = start+radial(i*2.4)*.477+up*.207
        group.stem(start, bend, .046, twig, 5, .031)
        group.stem(bend, bend+radial(i*2.4+.61)*.343, .036, bark, 5, .014)
    # Flatten the buried part of the stones so the timber rests at the waterline.
    group.vertices = [(point.clip(min=[-np.inf, 0, -np.inf]), n, uv, c)
                      for point, n, uv, c in group.vertices]
    weather_wood(group, .319)
    return group


def jetty(p):
    """Split piles, raking braces and a short flight of steps to the landing."""
    for z in (-2.97, -.62, 1.88):
        for x in (-2.58, -.37, 2.56):
            foot = np.array([x+p.rng.uniform(-.09, .09), 0, z])
            head = np.array([x, 1.08, z])
            collar = foot*.58+head*.42
            p.stem(foot, collar, .16, dark, 9, .161)
            p.stem(collar, head, .161, bark, 9, .133)
            if x < 2:
                beam(p, foot+up*.17, (x+1.24, 1, z), .13, .15, oak*.67)
            if z < 1:
                beam(p, foot+up*.25, (x, .99, z+1.75), .13, .142, oak*.72)
        p.box(0, .85, z, 5.86, .214, .216, dark)
    for i in range(24):
        x = -2.76+i*.24
        beam(p, (x, 1.116, -3.2), (x, 1.12, 2.11+p.rng.uniform(-.062, .08)),
             .232, .121, oak*p.rng.uniform(.64, 1.23))
    for x in (-.43, .73):
        beam(p, (x, 1.036, 1.97), (x, .037, 3.58), .142, .145, dark)
    for i in range(6):
        p.box(.15, .925-i*.157, 2.228+i*.263, 1.46, .098, .29, oak*(.94-i*.076))
    for x in (-2.732, 2.73):
        for z in (-3.03, .76, 1.967):
            p.stem((x, .96, z), (x+.023, p.rng.uniform(1.94, 2.26), z),
                   .096, bark, 9, .085, True)
        cord(p, (x, 1.851, -3.03), (x, 1.85, .76), .348, .035)
        cord(p, (x, 1.85, .76), (x, 1.87, 1.967), .126, .035)


def smoke_house(p):
    """Planked gables, batten door, shuttered lights and overlapping split shakes."""
    ridge = -.34
    p.box(ridge, 1.17, -1.14, 3.84, 2.42, 3.34, dark*.39)
    for z in (-2.84, .56):
        for i in range(-10, 11):
            x = ridge+i*.183
            beam(p, (x, 1.22, z), (x, 5.772-abs(x-ridge)*.944, z),
                 .073, .176, oak*p.rng.uniform(.6, 1.16))
        for y in (1.29, 3.52):
            p.box(ridge, y, z, 4.064, .14, .21, dark)
        for sign in (-1, 1):
            beam(p, (ridge, 4.08, z+.078), (ridge+sign*1.09, 4.73, z+.078), .125, .12, dark)
        p.box(ridge, 3.59, z, .132, 2.13, .222, dark)
    for x in (ridge-1.947, ridge+1.947):
        for i in range(15):
            p.box(x, 1.19+i*.164, -1.141, .114, .156, 3.48, oak*p.rng.uniform(.56, 1.07))
        for z in (-2.87, -1.2, .584):
            p.box(x, 1.16, z, .201, 2.582, .206, dark)
        for z in (-2.31, -.51):
            p.box(x, 2.097, z, .24, .834, .845, iron*.18)
            for y in (1.98, 2.493, 2.874):
                p.box(x, y, z, .307, .081, 1.012, bark)
            for dz in (-.42, 0, .42):
                p.box(x, 2.047, z+dz, .288, .884, .058, bark)
    for i in range(6):
        p.box(-.327+i*.189, 1.2, .683, .178, 1.964, .09,
              np.array([.078, .094, .066])*p.rng.uniform(.7, 1.18))
    for x in (-.499, .791):
        p.box(x, 1.18, .712, .168, 2.078, .18, dark)
    p.box(.15, 3.175, .711, 1.631, .176, .22, bark)
    for y in (1.52, 2.763):
        p.box(.15, y, .763, 1.108, .118, .068, dark)
    beam(p, (-.334, 1.61, .766), (.653, 2.75, .766), .062, .128, bark)
    p.stem((.538, 2.022, .78), (.538, 2.022, .921), .059, iron, 8, .075, True)
    p.box(-1.348, 2.065, .647, .962, .932, .09, iron*.23)
    for i in range(-2, 3):
        p.box(-1.348+i*.223, 2.065, .712, .052, .948, .06, oak)
    for y in (2.032, 2.539, 2.981):
        p.box(-1.348, y, .722, 1.103, .091, .201, bark)

    shakes = np.array([.136, .097, .066])
    for sign in (-1, 1):
        def roof(x, z, lift=0):
            return np.array([ridge+sign*x, 5.83-.944*x+lift-.079*cos(z*1.26), z])
        for z in np.linspace(-3.397, 1.054, 11):
            beam(p, roof(0, z, -.128), roof(2.506, z, -.128), .132, .212, dark)
        beam(p, roof(2.347, -3.48, -.158), roof(2.347, 1.116, -.158), .149, .173, bark)
        for j in range(8):
            x = j*.304
            # Half-width end boards break up continuous vertical seams.
            seams = [-3.491]+[-3.491+(i-.5*(j%2))*.383 for i in range(1, 12+j%2)]+[1.105]
            for a, b in zip(seams, seams[1:]):
                z = (a+b)*.5
                beam(p, roof(x, z), roof(x+p.rng.uniform(.389, .483), z, p.rng.uniform(.09, .169)),
                     b-a-.005, .102, shakes*p.rng.uniform(.49, 1.39))
        for z in (-3.495, 1.119):
            beam(p, roof(0, z, .093), roof(2.621, z, .093), .128, .226, oak*.67)
    for z in np.linspace(-3.516, .586, 8):
        p.stem(roof(0, z, .067), roof(0, z+.62, .067), .133, dark, 9, .122, True)
    stone = np.array([.17, .15, .129])
    for j in range(9):
        for sign in (-1, 1):
            shift = sign*.139
            p.box(-1.524+(shift if j%2 else 0), 4.381+.17*j, -2.193+(0 if j%2 else shift),
                  .274 if j%2 else .56, .164, .56 if j%2 else .274,
                  stone*p.rng.uniform(.58, 1.25))
    p.box(-1.524, 5.911, -2.193, .695, .168, .701, stone*.59)
    p.box(-1.524, 6.077, -2.193, .432, .012, .414, iron*.14)


def hanging_net(p):
    """A slack panel dries between two posts beside the steps."""
    def knot(u, v):
        sag = 4*u*(1-u)
        return np.array([1.019+1.707*u, 2.262-.196*u-.281*sag-v*(.802+.15*sag),
                         1.97+.19*sag*v+.04*sin(6*u+v)])
    for u in (0, 1):
        p.stem(knot(u, 0)-up*1.24, knot(u, 0)+up*.186, .088, bark, 8, .074, True)
        for j in range(3):
            p.hoop(knot(u, 0)+up*(.036*j), .087, .021, rope, 10)
    for vertical, count, steps in ((True, 16, 5), (False, 8, 12)):
        for t in np.linspace(0, 1, count+1):
            line = [knot(t, s) if vertical else knot(s, t) for s in np.linspace(0, 1, steps+1)]
            for a, b in zip(line, line[1:]):
                p.stem(a, b, .021 if t in (0, 1) else .009, rope*.58, 3)
    for u in np.linspace(.09, .91, 6):
        p.tuft(knot(u, 0), [.077, .059, .062], wicker, 6, 3)


def stilt_hut():
    p = Plot("stilt hut")
    jetty(p)
    smoke_house(p)
    hanging_net(p)
    p.add(basket(False), (-1.751, 1.192, 1.383), .819, .44)
    p.add(basket(True), (1.846, 1.187, 1.131), .742)
    coil(p, np.array([-.932, 1.214, 1.716]), .235, 4)
    for x, z, size in ((2.687, 1.476, 1.133), (-2.21, 2.06, .82), (-2.79, 1.93, 1.16)):
        p.add(rushes(), (x, 0, z), size, x)
    weather_wood(p, .476)
    return p


def assemble(folder):
    if folder.resolve() == models.resolve():
        raise ValueError("Stage equipment outside the source library before rebuilding the LOD pairs")
    folder.mkdir(exist_ok=True, parents=True)
    export(creels(False), folder, "obstacle_lobster_creels", 3000, "Eternal Wars fishing equipment")
    export(creels(True), folder, "obstacle_willow_creels", 3000, "Eternal Wars fishing equipment")
    export(driftwood(), folder, "obstacle_log_jam", 6000, "Eternal Wars fishing equipment")
    export(stilt_hut(), folder, "building_fisher_stilts", 14000, "Eternal Wars fishing equipment")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
