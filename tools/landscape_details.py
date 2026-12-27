"""Assemble blocked road margins, working caves and woodland habitats at map scale."""
import argparse
import csv
from math import cos, sin, tau
from pathlib import Path

import numpy as np

import organic_surface
import woodland_parts
import stone_scenery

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
        woodland_parts.flax(p)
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
    woodland_parts.fungus(p, foot, h, cap, tall)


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
    for sign in (-1, 1):
        brace = side*(x+sign*width*.535)
        beam(p, brace+vec([0, .051, -.571]), brace+vec([0, (a[1]+b[1])*.5, -.062]),
             .067, .055, oak)
        for t in (.093, .487, .881):
            point = a+(b-a)*t+side*(sign*width*.535)+up*.048
            beam(p, point-up*.1, point+up*.112, .124, .103, iron)
            p.stem(point, point+side*.083*sign, .027, slate*.53, 6, cap=True)


def gear(p, centre, radius, count, broken=False):
    """A braced, iron-shod wheel in the YZ plane. One damaged felloe exposes the spokes."""
    for i in range(count):
        a = i*tau/count
        ray = forward*cos(a)+up*sin(a)
        rim = centre+ray*radius
        chord = centre+(forward*cos(a+tau/count)+up*sin(a+tau/count))*radius
        beam(p, centre, rim, .067, .043, oak*.89)
        if not broken or i != 2:
            beam(p, rim, chord, .071, .079, oak*p.rng.uniform(.7, 1.16))
            beam(p, centre+(rim-centre)*1.088, centre+(chord-centre)*1.088, .081, .021, iron)
        p.stem(rim, rim+side*(.139 if broken else .063), .027, bark if broken else slate*.61, 6, cap=True)
    turned(p, centre, side, [(-.079, .091), (.081, .097), (.093, .068), (.127, .068)], iron*2, 12, True)


def rimstone(p, x, z, width, depth, height, phase):
    """Undercut scalloped terraces with mineral staining below a pale calcite rim."""
    origin = vec([x, 0., z])
    outline = []
    for i in range(41):
        a = i*tau/41
        r = 1+.132*sin(3*a+phase)+.076*cos(7*a)+.038*sin(13*a+phase)
        outline.append(vec([width*cos(a), 0., depth*sin(a)])*r)
    last = []
    stain = [sin(3*phase+i*1.41)+.62*cos(i*2.9) for i in range(len(outline))]
    # Keep the water line continuous. Fins of calcite swell outward over dark runoff.
    for t, ratio, relief, colour in ((0, 1.17, .01, slate*.42), (.37, .98, .078, umber*.75),
                                      (.77, 1.04, .053, ashlar*.57), (.84, 1.055, .048, bone*.51),
                                      (.96, 1., .021, ashlar*.82), (1, .932, .016, chalk),
                                      (.86, .872, 0, ashlar*.67), (.86, .671, 0, wet*1.29)):
        ring = [origin+d*(ratio+k*relief)+up*height*(t+relief*k) for d, k in zip(outline, stain)]
        if last:
            for i, point in enumerate(ring):
                p.face([last[i-1], ring[i-1], point, last[i]], colour*(.92+stain[i]*relief*3))
        last = ring
    for i, point in enumerate(last):
        p.face([last[i-1], origin+up*(height*.86), point], wet*.86)
        v, n, uv, _ = p.vertices[-2]
        p.vertices[-2] = v, n, uv, wet*.38


def flute(p, foot, h, r, fungal=False):
    """Curl a fungal lip over its gills, or break a mineral column across the grain."""
    rng = p.rng
    phase = rng.random()*tau
    lean = radial(phase)*h*rng.uniform(.08, .231)
    count = 13 if fungal else 23
    rim = [rng.uniform(.838, 1.16) for _ in range(count)]
    if fungal:
        profile = [(0, 1.29, slate*.37), (.43, .47, umber), (.74, .55, rust),
                   (.87, .92, ashlar*.61), (.94, 1.18, bone*.64), (1, 1.12, umber*1.48),
                   (.933, .861, rust*.76), (.654, .39, soot*.39)]
    else:
        profile = [(0, 1.45, slate*.42), (.23, 1.1, ashlar*.51), (.26, 1.16, ashlar*.66),
                   (.58, .92, slate*.97), (.67, .81, ashlar*.7), (.684, .889, chalk*.82),
                   (.952, .838, ashlar*.86), (1, .752, chalk), (1.01, .22, bone*.64)]
    last = []
    for t, width, colour in profile:
        row = []
        for i, factor in enumerate(rim):
            a = i*tau/count+phase
            d = radial(a+t*.17)
            warp = (.073*sin(3*a)+.065*cos(a)) if fungal else (.15*cos(a)+.38*(factor-1))
            pos = foot+lean*t*t+d*width*r*factor+up*h*t*(1+warp*t*min(1, width*1.53))
            row.append(pos)
        if last:
            for j, v in enumerate(row):
                p.face([last[j-1], row[j-1], v, last[j]], colour*rim[j]**2)
        last = row
    centre = np.mean(last, axis=0)
    for i, v in enumerate(last):
        p.face([v, last[i-1], centre], soot*.21 if fungal else chalk*.86)


def selenite(p, base, direction, width, length, colour):
    """Tabular crystals with long cleavage planes and a sloping chisel edge."""
    across = unit(np.cross(direction, up))
    depth = np.cross(direction, across)
    rings = []
    for t, scale in ((0, .88), (.27, 1), (.91, .94), (1, .76)):
        row = [base+width*scale*(across*x+depth*z)+direction*(t*length+width*x*t*.76)
               for x, z in ((-.95, -.2), (-.68, -.42), (.97, -.22),
                            (1, .13), (.42, .437), (-1, .16))]
        if rings:
            for i, v in enumerate(row):
                p.face([rings[-1][i], v, row[i-1], rings[-1][i-1]],
                       colour*(.44+.51*t)*(.81+.166*(i%3)))
        rings.append(row)
    for i in range(2, 6):
        p.face([row[0], row[i-1], row[i]], colour*1.26)


def drapery(p):
    """A folded sheet of flowstone with rusty growth bands and a wavering crest."""
    last = []
    for t, offset, colour in ((0, .096, slate*.42), (.19, .035, ashlar*.57), (.35, .038, chalk*.65),
                              (.371, .017, umber*1.22), (.39, .027, ashlar), (.733, .014, chalk),
                              (.779, .019, ashlar*.79), (1, 0, bone*.68)):
        row = []
        for i in range(91):
            x = (i-45)/56
            a = .73*i+1.23*sin(.251*i)+.638*cos(.417*i)+t*(.536+.63*sin(.137*i))
            h = 1.053+.273*cos(5.2*x-2)+.121*cos(9.4*x)+.089*sin(a)
            z = (.083+.044*sin(.254*i))*cos(a)+.097*sin(x*5+.42*t)
            row.append(vec([x+.029*sin(a)*t, h*t, z+offset]))
        if last:
            for i in range(1, len(row)):
                p.face([last[i-1], last[i], row[i], row[i-1]], colour*(.88+.151*sin(i*.8)))
        last = row
    for i in range(12):
        x = .131*(i-5.5)
        p.rock(x, .099*sin(x*5), .176, .208, .43+.329*cos(5.2*x-2), "strata", .047, sides=7)


def bracket(p, origin, r, turn):
    """Half fans of bracket fungus with a pale growing edge over a recessed pore surface."""
    last = []
    for t, radius, colour in ((-.29, .116, ashlar*.62), (-.12, .932, bone*.63), (.021, 1., chalk),
                              (.097, .891, umber*1.71), (.176, .617, rust*.84), (.226, .319, dark)):
        ring = []
        for i in range(14):
            a = tau*(i/13*.636-.068)
            d = radial(a+turn)
            ring.append(origin+r*(d*radius*(1+.064*sin(7*a)+.123*cos(3*a))+
                                  up*(t+radius*(.082*cos(4*a)+.093*sin(2*a)))))
        if last:
            for i in range(1, len(ring)):
                p.face([last[i-1], ring[i-1], ring[i], last[i]], colour)
        last = ring
    for i in range(1, len(last)):
        p.face([last[i], last[i-1], origin+up*r*.24], bark)


def ochre_drain(p):
    """Cut one meandering channel with iron precipitate deposited along both banks."""
    profile = ((-.35, 0, slate*.35), (-.279, .143, slate*.88), (-.229, .18, ashlar*.68),
               (-.181, .116, rust*1.65), (-.143, .079, clay*1.88), (-.082, .067, rust),
               (0, .067, wet*.63), (.073, .067, wet), (.118, .068, rust*.74),
               (.154, .102, clay*1.62), (.209, .147, rust*.91), (.278, .129, slate*.83),
               (.327, 0, slate*.64))
    last = []
    for i in range(25):
        x = (i-12)*.078
        z = .054*cos(i*.39)+.017*sin(i*.579)
        row = []
        for d, h, colour in profile:
            bank = abs(d) > .12
            rise = h*p.rng.uniform(.63, 1.22) if bank else h
            row.append(vec([x, rise*(1-i*.012), z+d*(1+.091*cos(9*d+i*.65))]))
        if last:
            for j in range(1, len(row)):
                p.face([last[j-1], last[j], row[j], row[j-1]], profile[j][2]*p.rng.uniform(.79, 1.12))
        last = row
    for i in range(14):
        x = p.rng.uniform(-.704, .713)
        p.rock(x, .21*(-1)**i+.059*cos(5.7*x), .13, .086, p.rng.uniform(.091, .218),
               "block", .042, i*.864, sides=6)


def delve(p, kind):
    p.colours = np.array([soot*1.35, slate*.79, ashlar*.64])
    if kind == "pearl":
        rimstone(p, -.028, 0., .328, .274, .113, .93)
        for x, z, size in ((-.139, .051, .059), (.144, -.008, .041), (-.03, -.093, .032)):
            for i in range(5):
                r = size if i == 0 else size*p.rng.uniform(.31, .62)
                foot = vec([x, .097, z])+radial(i*2.4)*(size+r)*bool(i)
                p.tuft(foot+up*r*.21, vec([r]*3), bone*p.rng.uniform(.79, 1.17),
                       10 if not i else 6, 5 if not i else 3, .04)
        p.rock(-.162, -.176, .158, .124, .326, "strata", .047, sides=6)
        p.rock(-.031, -.218, .103, .091, .162, "block", .032, sides=6)
        p.rock(.224, -.199, .136, .112, .231, "fin", .027, -.38, sides=7)
    elif kind == "gypsum":
        for i in range(19):
            d = radial(i*2.4)
            base = d*p.rng.uniform(.039, .179)
            direction = unit(d*(.17+.053*i)+up)
            h = p.rng.uniform(.419, .591)-i*.012
            width = p.rng.uniform(.048, .09)
            selenite(p, base, direction, width, h, chalk*p.rng.uniform(.81, 1.321))
            if not i%4:
                selenite(p, base, unit(direction-d*.41), width*.63, h*.81, bone*.79)
        bank(p, -.046, .022, .338, .287, .153, slate*.78)
        p.rock(.278, -.275, .156, .11, .143, "block", .047, -.7, sides=6)
        scree(p, vec([.244, .014, -.216]), .142, 10)
    elif kind == "funnel":
        for i in range(3):
            d = radial(tau*i/3)
            block(p, .338*d[0], 0, .338*d[2], .221, .079, .192, slate*.77, -tau*i/3)
            beam(p, d*.319, d*.113+up*.524, .056, .069, oak)
            beam(p, d*.14+up*.456, d*.344+up*.694, .034, .047, bark)
            for h in (.059, .45):
                pos = d*(.319-.393*h)+up*h
                p.stem(pos, pos+d*.061, .031, iron*2, 6, cap=True)
        cup(p, up*0., .199, .254, clay, wet)
        for h, r in ((.086, .18), (.187, .199), (.427, .066)):
            p.hoop(up*h, r, .017, iron, 14)
        # Lapped panels of copper. Oxide collects in the seams, with the outlet left open.
        for i in range(18):
            d, e = radial(i*tau/18), radial((i+1)*tau/18)
            patina = vec([.147, .211, .173]) if i%5 == 0 else clay*p.rng.uniform(.87, 1.42)
            for y, h, a, b in ((.307, .51, .046, .065), (.51, .739, .065, .378),
                               (.739, .768, .378, .381)):
                p.face([d*a+up*y, d*b+up*h, e*b+up*h, e*a+up*y], patina)
            if not i%3:
                p.stem(up*.51+d*.065, up*.745+d*.375, .009, wet*1.38, 4)
        p.hoop(up*.763, .383, .019, iron*2, 24)
    elif kind == "chimney":
        for i in range(6):
            foot = radial(i*2.4)*(.091+i*.031)
            flute(p, foot, .571-i*.068, p.rng.uniform(.056, .102), True)
        bank(p, 0, 0, .362, .323, .18, slate*.61)
    elif kind == "shelves":
        for i in range(5):
            x = .302*(i-2)
            h = .658+.207*sin(i)
            p.rock(x, -.236, .245, .219, h, "strata", .093, sides=8)
            for j in range(2+i%2):
                r = .191+.074*cos(2*i+3*j)
                pos = vec([x+.065*sin(j*4), h*(.273+j*.218+.092*cos(i)), -.039])
                bracket(p, pos, r, .51*sin(i*3.71+j))
        for i in range(5):
            x = .315*(i-2)
            bank(p, x, -.023, .149, .139, .149+.044*sin(i), slate*.48)
    elif kind == "drapery":
        p.colours = np.array([slate*.49, ashlar*.61, chalk])
        drapery(p)
        for i in range(4):
            p.rock((i-1.6)*.327, .161, .148, .131, .117, "block", .038, i, sides=7)
    elif kind == "column":
        for x, h in ((-.511, .919), (.522, .461)):
            flute(p, side*x, h, .208)
            for i in range(8):
                d = radial(i*2.4)
                pos = side*x+d*.179
                p.rock(pos[0], pos[2], .094, .117, h*p.rng.uniform(.27, .83),
                       "pillar", -.061, -i*2.4, sides=7)
        for i in range(4):
            p.rock((i-1.6)*.14, -.094+.12*sin(i), .142, .135, .12+.056*cos(i),
                   "strata", .063, 1.14, sides=7)
        debris(p, -.227, .101, .141, 13, ashlar*.77)
    elif kind == "scree":
        for i in range(5):
            x = (i-2)*.311
            bank(p, x, -.031, .261, .28-.023*i, .134-.016*i, slate*.66)
        for i in range(33):
            t = i/33
            r = p.rng.uniform(.102, .216)*(1-.69*t)
            x = (t-.5)*1.417+p.rng.uniform(-.084, .083)
            z = p.rng.uniform(-.183, .217)
            p.rock(x, z, r, r*.64, r*(1.72-.93*t), "strata" if i%4 == 0 else "block",
                   r*.77, .598+.49*sin(i), sides=6)
    elif kind == "rail":
        for i in range(8):
            x = (i-3.5)*.216
            y = .045*i
            offset = .088 if i == 5 else .026*sin(i)
            beam(p, (x-offset, y+.037, -.332), (x+offset, y+.042, .332),
                 .127, .082, bark*p.rng.uniform(.77, 1.49))
            bank(p, x, 0, .183, .324, .052*i+.043, slate*.53)
            for s in (-1, 1):
                u = x+offset*s*.73
                p.box(u, y+.072, s*.246, .103, .035, .126, iron)
                p.stem((u, y+.079, s*.289), (u, y+.13, s*.289), .022, slate*.51, 5, cap=True)
                scree(p, vec([x, .016, s*.238]), .126, 4)
        for sign in (-1, 1):
            z = .241*sign
            # The derailed car curled one iron strap up and dragged the other sideways.
            runs = [((-.848, .116, z), (.116, .319, z)), ((.116, .319, z), (.207, .391, z-.051)),
                    ((.347, .389+.045*sign, z-.139), (.516, .412, z-.053)),
                    ((.516, .412, z-.053), (.829, .456, z))]
            for a, b in runs:
                beam(p, a, b, .053, .066, iron*2)
                beam(p, a+up*.032, b+up*.032, .077, .018, slate*.76)
        debris(p, .193, .136, .214, 18, soot)
    elif kind == "ochre":
        ochre_drain(p)
        for i in range(8):
            x = (i-3.5)*.216
            d = .261*(-1)**i+.041*cos(5.1*x)
            bank(p, x, d, .179, .097, .112, clay*.78)
    elif kind == "harness":
        stand(p, 0, 0, 1.42, .783)
        for s in (-1, 1):
            p.box(s*.698, 0, .021, .146, .086, .311, bark)
            beam(p, (s*.41, .76, -.02), (s*.716, .423, -.02), .061, .07, dark)
        for i in range(4):
            x = (i-1.5)*.366
            y = .565+.068*sin(i*2)
            for j in range(2):
                loop = []
                for k in range(14):
                    a = k*tau/14
                    u = (.134-.033*j)*cos(a)*(1-.32*sin(a))
                    loop.append(vec([x+u+.032*sin(a+i), .821-(.82-y)*(1-sin(a)), .072+j*.074]))
                for k, point in enumerate(loop):
                    p.stem(loop[k-1], point, .021 if j else .037, dark if j else oak*1.41, 5)
            # Use the actual strap positions even for the short, twisted collars.
            beam(p, loop[7], loop[13], .029, .051, dark)
            for s, anchor in ((-1, loop[9]), (1, loop[12])):
                p.box(anchor[0], anchor[1]-.026, anchor[2], .048, .052, .043, slate*.81)
                beam(p, anchor, (x+s*.061, .114+.088*sin(i+s), .186), .021, .034, bark)
            # A brass buckle and keeper round the hanging collar.
            x, base, _ = (loop[10]+loop[11])*.5
            for u, v in ((-.056, .056), (.056, -.056)):
                p.box(x+u, base-.081, .153, .017, .076, .021, rope*.72)
                p.box(x, base-.054+v*.621, .151, .124, .021, .027, rope*.72)
            p.box(x, base-.031, .123, .071, .092, .112, bark)
            p.stem((loop[3][0], .785, -.071), (loop[3][0], .785, .217), .031, bark, 7, cap=True)
    elif kind == "pools":
        for i, (x, z, r, d, h) in enumerate([
                (-.24, -.416, .487, .326, .537), (.429, -.188, .353, .364, .398),
                (-.21, .015, .475, .361, .318), (.286, .411, .422, .299, .162),
                (-.431, .427, .339, .232, .113)]):
            rimstone(p, x, z, r, d, h, i*1.81)
        for i in range(8):
            p.rock(.197*(i-3.5), -.624, .184, .203, .61+.189*sin(i), "strata", .086, sides=7)
        for i in range(6):
            p.rock(-.714, i*.201-.54, .169, .195, .514-.072*i, "block", .051)
        # Thin curtains of falling water only where adjoining lips overlap.
        for x, y, z, h in ((-.28, .54, -.085, .27), (.426, .401, .17, .135), (-.198, .32, .367, .093)):
            for i in range(6):
                u = x+i*.027
                end = z+.066+.014*sin(i)
                p.face([vec([u, y, z-.036]), vec([u+.034, y, z-.036]),
                        vec([u+.024, h, end]), vec([u, h, end])], wet*(1.72+.57*cos(i*4)))
    elif kind == "vent":
        for j in range(7):
            r = .52-.029*j
            for i in range(13):
                a = (i+.5*(j%2))*tau/13
                if j == 6 and i in (0, 1, 2, 4) or j == 5 and i == 1:
                    continue
                stain = .81+.22*cos(a*3.21)+.214*cos(a*9-j*.42)
                material = rust*.72+slate*.27 if j < 5 else ashlar*.69
                block(p, r*cos(a), j*.121, r*sin(a), r*.479, .125, .171, material*stain,
                      tau/4-a, p.rng.uniform(-.041, .041))
        turned(p, up*0., up, [(0, .426), (.54, .289), (.707, .268)], soot*.38, 19)
        p.stem(up*.17, up*.263, .419, soot*.11, 17, cap=True)
        for i in range(7):
            d = .403-.0185*(i-3)**2
            x = (i-3)*.09
            beam(p, (x, .72, -d), (x, .687 if i == 4 else .72, d), .031, .046, iron*1.63)
        for s in (-1, 1):
            p.box(0, .721, s*.165, .621, .041, .041, iron)
            for i in range(3):
                block(p, .441*s, .189*i, .29, .241-.029*i, .191, .268-.034*i, slate, .698*i, .044)
        for j in (1, 4):
            p.hoop(up*(j*.121), .617-.029*j, .017, iron, 26)
        for i in range(5):
            y = .137*i+.065
            x = .708-.034*i
            for z in (-.109, .109):
                p.stem((x-.228, y, z), (x, y, z), .02, iron, 5)
            p.stem((x, y, -.119), (x, y, .119), .021, iron*2, 6)
        for i in range(5):
            block(p, -.572, 0, .21-.116*i, .379, .192, .114, rust*.91, .363*i)
        debris(p, .361, .421, .328, 18, slate)
    elif kind == "settling":
        p.box(0, .027, 0, 1.332, .166, 1.374, wet*.74)
        for s in (-1, 1):
            for j in range(3):
                p.box(0, .119*j, s*.679, 1.436, .116, .073, oak*(.49+.342*j))
                p.box(s*.68, .119*j, 0, .078, .116, 1.285, bark)
            for i in range(5):
                z = .326*(i-2)
                p.stem((s*.745, 0, z), (s*.745, .435+.026*sin(i), z), .047, dark, 8, cap=True)
                p.hoop(vec([s*.745, .338, z]), .049, .018, iron*2, 8)
            for x in (-.556, -.24, .312, .539):
                p.box(x, .031, s*.724, .069, .3, .043, dark)
                p.stem((x, .26, s*.728), (x, .26, s*.764), .018, slate*.77, 5, cap=True)
        # A removable baffle and a half-submerged rake separate solids from the overflow.
        for j in range(2):
            p.box(-.271, .116+j*.097, 0, .064, .093, 1.31, bark)
        beam(p, (.531, .28, .513), (.219, .513, -.721), .053, .059, oak*1.35)
        p.box(.31, .346, -.688, .187, .123, .077, bark)
        p.box(.47, .235, .442, .327, .083, .062, bark)
        for i in range(6):
            p.box(.335+.056*i, .169, .442, .026, .112, .039, iron*1.8)
        for i in range(11):
            bank(p, -.466+.076*cos(i), .432*sin(i), .145, .183, .157, rust*.83, .123)
        channel(p, vec([.089, .584, -.791]), vec([.081, .312, .128]), .234, oak, rust)
        stand(p, .089, -.561, .289, .482)
        for i in range(4):
            x = .013+.047*i
            beam(p, (x, .274, .117), (x, .171, .241), .041, .026, clay*.77)
            p.tuft(vec([x, .193, .236]), vec([.084, .023, .094]), wet*1.39, 7, 3)
    elif kind in ("grading", "jig"):
        grading = kind == "grading"
        h = 1.051 if grading else .674
        sloping_rack(p, 0, (0, h, -.691), (0, .296, .596), .903, 9, bark if grading else iron*2.36)
        p.colours = np.array([soot*.27, soot*.76, slate*.392])
        for i in range(31):
            t = p.rng.uniform(.03, .965)**1.37
            x = p.rng.uniform(-.377, .374)
            r = p.rng.uniform(.056, .127)
            p.rock(x, -.691+1.287*t, r, r*.82, r*1.18, "block", .022, i, sides=6,
                   base=h+(.296-h)*t-.012)
        if grading:
            # Splayed hopper sitting on the head of the sorting screen.
            for i in range(4):
                y = h-.187+.107*i
                w = .452+.049*i
                p.box(0, y, -.692-.023*i, w*2, .11, .073, oak*(.67+.148*i))
                for s in (-1, 1):
                    beam(p, (s*w, y+.051, -.706-.023*i), (s*w*.796, y+.051, -.285),
                         .061, .104, oak)
            for s in (-1, 1):
                beam(p, (s*.483, .049, -.556), (s*.573, 1.321, -.789), .109, .084, bark)
                beam(p, (s*.479, .253, .457), (s*.453, .981, -.389), .066, .091, oak)
            for i in range(15):
                p.rock(p.rng.uniform(-.362, .384), p.rng.uniform(.36, .641),
                       .104, .122, .131, "block", .037, i, sides=6)
        else:
            p.box(0, 0, 0, 1.36, .144, 1.446, wet*.69)
            for s in (-1, 1):
                p.box(.703*s, .025, 0, .055, .204, 1.488, oak)
                p.box(0, .025, .704*s, 1.356, .158, .068, bark)
                for j in range(4):
                    p.box(.705*s, .059, .374*(j-1.5), .082, .188, .064, iron*1.38)
            turned(p, vec([-.716, .717, -.416]), side, [(0, .123), (1.46, .123)], oak, 14, True)
            for x in (-.653, .653):
                p.box(x, 0, -.416, .094, .857, .121, bark)
                turned(p, vec([x*.81, .717, -.416]), side, [(-.059, .143), (.059, .143)], iron, 12, True)
            # Offset crank fixed to the pitman running down to the sieve frame.
            gear(p, vec([.731, .717, -.416]), .241, 8)
            beam(p, (.768, .717, -.175), (.548, .426, .146), .057, .069, oak*1.24)
            p.stem((.539, .426, .146), (.627, .426, .146), .046, iron, 8, cap=True)
            for j in range(6):
                z = .078*j
                p.tuft(vec([-.577, .144, z]), vec([.094, .031, .161]), wet*1.38, 9, 3)
    elif kind == "threadcap":
        for i in range(3):
            x = (i-1)*.522
            p.box(x, 0, 0, .458, .184, 1.421, soil)
            for s in (-1, 1):
                p.box(x+s*.228, 0, 0, .037, .234, 1.46, oak)
                p.box(x, .017, s*.712, .452, .183, .037, bark)
                for j in range(3):
                    p.box(x+s*.227, .025, .65*(j-1), .047, .241, .069, dark)
            for j in range(4):
                foot = vec([x+p.rng.uniform(.034, .084)*(-1)**j, .176, (j-1.5)*.343])
                bank(p, foot[0], foot[2], .172, .163, .067, soil, .143)
                pigment = vec([.321, .239, .149]) if (i+j)%3 else vec([.214, .196, .151])
                h = p.rng.uniform(.216, .391)
                mushroom(p, foot, h, pigment)
                mushroom(p, foot+side*.117*(-1)**(j+1)+forward*.054, h*.557, bone*.57)
                woodland_parts.litter(p, foot+up*.027, .146, 8)
    elif kind == "windlass":
        curtain(p, [4, 4, 2, 1, 1, 3, 5, 6], -1.023, -.571, .295, .166, .263, slate)
        for x in (-.742, .741):
            for z in (-.457, .513):
                beam(p, (x, 0, z), (x+.041, .839, 0), .114, .142, bark)
                block(p, x, 0, z, .247, .145, .221, slate, .081)
            p.box(x, .247, .034, .103, .077, .701, oak)
            p.box(x+.041, .681, 0, .176, .117, .214, iron*1.75)
            for z in (-.081, .081):
                p.stem((x+.041, .743, z), (x+.041, .864, z), .026, iron, 6, cap=True)
        turned(p, vec([-.891, .693, 0.]), side, [(0, .069), (1.931, .069)], iron, 14, True)
        for x in (-.54, .524):
            hub = side*x+up*.693
            turned(p, hub, side, [(-.043, .39), (.049, .39)], oak, 24, True)
            turned(p, hub, side, [(-.051, .398), (.057, .398)], iron, 24)
        turned(p, vec([-.528, .693, 0.]), side, [(0, .262), (1.08, .262)], dark, 20, True)
        # A frayed, tapering drum with raised coils instead of stacked solid discs.
        for j in range(16):
            r = .363-.004*j+.012*cos(2.31*j)
            turned(p, vec([j*.059-.468, .693, 0.]), side, [(0, r-.064), (.014, r), (.049, r), (.063, r-.043)],
                   rope*(.386+.069*(j%4)), 18)
        for i in range(9):
            beam(p, (-1.239, .071, .627-i*.118), (-.781, .836, .496-i*.117), .119, .061,
                 oak*p.rng.uniform(.52, 1.17))
        for y in (.238, .581):
            x = -1.191+(y-.071)*.587
            beam(p, (x, y, -.402), (x, y, .637), .091, .064, dark)
        gear(p, vec([.97, .693, 0.]), .439, 10, True)
        # A snapped lintel leans across the remains of the wheel house.
        beam(p, (-.259, .098, -.211), (.994, .949, -.576), .143, .138, oak)
        for i in range(5):
            block(p, .864+.066*cos(i), .016, -.294+.121*i, .261, .166, .187, ashlar, i*.746)
        for i in range(3):
            p.stem((.363+i*.024, .743, .304), (.18+i*.033, .063, .688), .019, rope*.58, 5)
        for j in range(4):
            p.hoop(vec([.18, .026+j*.034, .689]), .166, .021, rope*.71, 16)
        debris(p, .714, .386, .337, 21)
    elif kind == "ovens":
        for i in range(3):
            x = (i-1)*.832
            turned(p, side*x, up, [(0, .421), (.518, .413), (.866, .221), (1.071, .216),
                                   (1.071, .134), (.782, .136)], soot*.71, 16)
            p.stem((x, .71, 0), (x, .783, 0), .191, soot*.11, 16, cap=True)
            for j, r in enumerate([.424, .423, .421, .419, .402, .329, .26, .208, .21]):
                for k in range(14):
                    a = (k+.5*(j%2))*tau/14
                    if j <= 2 and sin(a) > .81:
                        continue
                    if j == 8 and (k+i*3)%14 in (2, 3):
                        continue
                    u = radial(a)
                    centre = side*x+u*(r+p.rng.uniform(-.014, .014))+up*(.061+j*.119)
                    tangent = radial(a+tau/4)*r*.218
                    stain = .47+.29*cos(a*3+1.4*i)+.121*cos(9*a+j*.24)
                    tint = rust*(.511+stain)+soot*.61 if j < 6 else soot*(1.294+stain)
                    beam(p, centre-tangent, centre+tangent, .082, .113, tint*p.rng.uniform(.62, 1.12))
            arch(p, vec([x, .067, .409]), .249, .198, ashlar*.49)
            p.stem((x, .092, .352), (x, .092, .475), .209, soot*.114, 12, cap=True)
            for j in range(5):
                p.box(x+.072*(j-2), 0, .479, .026, .285-.013*(j-2)**2, .035, iron*1.66)
            p.box(x, .157, .51, .413, .029, .029, iron*2)
            p.hoop(side*x+up*.567, .453, .028, iron)
            p.hoop(side*x+up*.837, .299, .021, iron)
            for j in range(3):
                block(p, x, j*.117, -.531, .451-.066*j, .118, .461-.071*j, slate*.77)
            for sign in (-1, 1):
                block(p, x+.278*sign, 0, .43, .121, .149, .176, slate, .036*sign)
            # A stepped lip to draw the burnt coke, scattered cinders at each mouth.
            for j in range(3):
                block(p, x+.141*(j-1), 0, .575, .142, .082, .231, slate*.67)
            debris(p, x-.167, .544, .266, 10, soot*.64)
    elif kind == "vault":
        for z, broken in ((-.447, 2), (.404, 8)):
            centre = vec([-.137, .256, z])
            arch(p, centre, .817, .312, ashlar*.79, 15, broken)
            arch(p, centre+forward*.139, .684, .154, slate*.68, 15, broken)
            arch(p, centre+forward*.192, .741, .069, ashlar, 19, round(broken*19/15))
            for i in range(15-broken):
                a = (i+.5)*tau/30
                d = side*cos(a)+up*sin(a)
                edge = centre+d*.922
                # The broken rear vault retains slabs of its stone roof.
                length = p.rng.uniform(.052, .197) if z > 0 else p.rng.uniform(.337, .702)
                if i not in (4, 5, 11):
                    beam(p, edge-forward*.121, edge+forward*length, .206, .102, slate*p.rng.uniform(.61, 1.17))
                if i%3 == 1:
                    p.stem(edge+forward*.131, edge+forward*.241, .086, ashlar*.68, 8, .064, True)
            for s in (-1, 1):
                x = -.137+s*.819
                for j in range(3):
                    block(p, x, j*.098, z, .506-.053*j, .098, .547-.047*j, slate)
                for i in range(4):
                    block(p, x+s*.183, i*.116, z, .193, .122, .391, ashlar)
                for i in range(3):
                    u = x+.096*(i-1)
                    p.stem((u, .051, z+.243), (u, .309, z+.243), .059, ashlar*.76, 8, .052, True)
        for i in range(3):
            block(p, .722, i*.107, -.028, .424, .113, .687, slate*.76)
        p.rock(-.611, .074, .316, .241, .268, "strata", -.083, .721)
        for i in range(4):
            block(p, -.562+.114*i, 0, .731, .211, .143, .223, slate, .323*i)
        for j in range(5):
            block(p, .537-.056*j, .042*j, -.137, .39, .186, .292, slate, .811*j, .062)
        curtain(p, [4, 3, 3, 2, 1], -.951, -.548, .247, .169, .364, ashlar, -tau/4)
        debris(p, .384, .141, .614, 54)
    else:
        raise ValueError(kind)


def woodlot(p, kind):
    from woodlot_habitats import HABITATS
    HABITATS[kind](p)


def ground_contact(p, kind, w, h, cap):
    """Gather rubble and weeds in patches against the existing supports."""
    xyz = np.array([v[0] for v in p.vertices if v[0][1] < .082])
    if not len(xyz):
        return
    for j in range(2+w*h):
        x, _, z = xyz[p.rng.randrange(len(xyz))]
        x, z = np.clip([x, z], [-.36*w, -.36*h], [.36*w, .36*h])
        if (kind in ("culvert", "outlet") and abs(x) < .18) or kind in ("thresh", "furrows", "onions"):
            continue
        if len(p.faces)+184 > cap:
            break
        r = p.rng.uniform(.109, .184)
        bank(p, x, z, r*1.14, r*.88, r*.413, soil)
        scree(p, vec([x, .006, z]), r, 8)
        grass(p, vec([x, .027, z]), r)
        grass(p, vec([x+r*.41, .016, z-r*.53]), r*.72)


FAMILIES = {
    "verge": (verge, "gully"),
    "delve": (delve, "cavern"),
    "woodlot": (woodlot, "roots"),
}


ORGANIC = {"woodlot_arch", "woodlot_split", "woodlot_fairy", "woodlot_morels",
           "woodlot_glade", "delve_threadcap", "verge_flax"}


def assemble_catalog(folder, families, family=None, organic=ORGANIC, stone=(), grounded=()):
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
            if name == "woodlot_tracks":
                from habitat_obstacles import build as build_obstacle
                from obstacle_fit import OBSTACLES
                build_obstacle(folder, OBSTACLES[name], row)
                continue
            shape = shapes[row["row"]]
            w, h = len(shape[0]), len(shape)
            build, bed = families[prefix]
            p = Landscape(bed, name)
            build(p, kind)
            cap = 10000 if w == 3 else 1500*w*h
            # The caves and forest floor have fitted plinths, spoil and root beds.
            if prefix not in ("delve", "woodlot") and name not in grounded:
                ground_contact(p, kind, w, h, cap)
            scale = p.footprint_scale(w, h)
            p.finish(scale*.983)
            export = organic_surface.export if name in organic else timber_export
            if name in stone:
                # The slate sheet tiles across the full UV square at a common world scale.
                points, normals, _, colours = map(np.array, zip(*p.vertices))
                axes = np.argmax(abs(normals), axis=1)
                uv = np.take_along_axis(points, (axes[:, None]+[1, 2])%3, axis=1)*1.21
                p.vertices = list(zip(points, normals, uv, colours))
                export = stone_scenery.export
            export(p, folder, name, cap)


def assemble(folder, family=None):
    assemble_catalog(folder, FAMILIES, family)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
