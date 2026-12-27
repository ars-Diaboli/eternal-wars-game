"""Layered rock, geodes, mineral growth and shell impressions in fitted outcrops."""
from math import cos, exp, pi, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import FLINT, UP, paint, radial


def frame(axis):
    side = unit(np.cross(UP if abs(axis[1]) < .95 else radial(0), axis))
    return side, np.cross(side, axis)


def ring(p, key, prev, points, colours):
    cur = [p.point(pos, col) for pos, col in zip(points, colours, strict=True)]
    if prev:
        p.strip(key, prev+[prev[0]], cur+[cur[0]])
    return cur


def close(p, key, row, point, colour):
    mid = p.point(point, colour)
    for i, index in enumerate(row):
        p.tri(key, row[i-1], mid, index)


def slab(p, pos, size, colour=FLINT, *, key='bedded', n=13, slope=.1, moss=0, lean=.12):
    """Broken bedding plane. The recessed seam follows the dip of this block."""
    u = p.u
    phase = u(0, tau)
    facet = [u(.78, 1.08) for _ in range(n)]
    dip = u(-.17, .15)
    seam = u(.3, .61)
    rows = [(0, .8, .64), (.16, 1, .84), (seam, .99, 1.), (seam+.065, .91, .69),
            (seam+.13, .98, .93), (.87, .92, 1.06), (1., .68, 1.13), (1.03, .31, 1.06)]
    prev = []
    for height, radius, value in rows:
        points, shades = [], []
        for i in range(n):
            a = phase+tau*i/n+u(-.071, .071)
            w = facet[i]*radius*u(.92, 1.06)
            x, z = w*cos(a), w*sin(a)
            y = height+min(1, 2*height)*(u(-.062, .05)+slope*x+dip*z)
            points.append(pos+np.asarray(size)*[x+lean*height, y, z])
            cover = moss*np.clip(2*height-.93+.38*sin(3*a)+u(-.55, .44), 0, 1)
            shades.append((colour*(1-cover)+paint('89944c')*cover)*value*u(.87, 1.12))
        prev = ring(p, key, prev, points, shades)
    close(p, key, prev, pos+np.asarray(size)*[lean, 1., 0], shades[-1])


def surface(p):
    """Project a colony or trailing stem onto the frontmost existing stone triangles."""
    points = np.array(p.points)[:, :3]
    a, b, c = points[np.vstack(list(p.faces.values()))].transpose(1, 0, 2)
    ab, ac = b-a, c-a
    normal = np.cross(ab, ac)
    normals = unit(normal)

    def hit(start, axis=UP):
        ray = normal@axis
        indices = np.flatnonzero(ray > 1e-8)
        edge = np.cross(start-a[indices], axis)
        u = -(ac[indices]*edge).sum(axis=1)
        v = (ab[indices]*edge).sum(axis=1)
        indices = indices[(u >= 0) & (v >= 0) & (u+v <= ray[indices])]
        if not len(indices):
            return None
        height = ((a[indices]-start)*normal[indices]).sum(axis=1)/ray[indices]
        i = height.argmax()
        return start+axis*height[i], normals[indices[i]]

    return hit


def prism(p, root, axis, length, radius, colour, *, chipped=False):
    """Uneven six-sided prism terminating in either a growth point or a cleavage face."""
    u = p.u
    side, cross = frame(axis)
    phase = u(0, tau)
    offsets = [(side*cos(a)+cross*sin(a))*radius*u(.83, 1.07) for a in
               (phase+i*pi/3 for i in range(6))]
    tip = root+axis*length+side*radius*u(-.54, .41)
    prev = []
    for h, width, shade in [(-.12, .88, .53), (.2, 1, .86), (.63 if not chipped else .88, .93, 1.06)]:
        pts = [root+v*width+axis*length*(h+u(-.066, .08)) for v in offsets]
        prev = ring(p, 'crystal', prev, pts, [colour*shade*u(.85, 1.14) for v in offsets])
    if chipped:
        prev = ring(p, 'crystal', prev, [tip+.72*v+axis*radius*u(-.28, .18) for v in offsets],
                    [colour*u(1.02, 1.22) for v in offsets])
    close(p, 'crystal', prev, tip, colour*1.35)


def pocket(p):
    """Sliced chalcedony or an open cavity with amethyst druse along its walls."""
    geode = p.name == 'amethyst_pocket'
    u = p.u
    centre = np.array([-.034, .382, .011])
    axis = unit(np.array([.22, .72, .68]))
    side, cross = frame(axis)
    stones = paint('8b8281' if geode else 'a1775b')
    n = 23 if geode else 29
    angles = [i*tau/n+u(-.04, .04) for i in range(n)]
    rough = [u(.92, 1.04) for _ in angles]
    outline = [(.43*side*cos(a)+.39*cross*sin(a))*(1+.11*sin(3*a+.6)+.072*cos(5*a))
               for a in angles]
    rows = [(.42, -.395, '53473d'), (.88, -.285, '776763'), (1.02, -.106, 'a4978a'),
            (1, .084, '756558'), (.92, .158, 'bbae9c'), (.87, .171, 'e2d5be')]
    if geode:
        rows += [(.80, .134, 'ac9ca5'), (.72, .053, '665873'), (.57, -.042, '51425b'),
                 (.34, -.108, '493953')]
    else:
        rows += [(.81, .173, '935237'), (.77, .163, 'c5916c'), (.655, .169, 'e4c59a'),
                 (.62, .173, '9d5a35'), (.557, .175, '6f412e'), (.51, .164, 'd5b890'),
                 (.42, .167, 'a57258'), (.395, .166, 'e7d4b8'), (.32, .168, '895446'),
                 (.23, .165, '553c37'), (.196, .162, 'dbc2aa'), (.095, .163, 'ae7f5e')]
    prev = []
    for j, (r, lift, code) in enumerate(rows):
        # The inward banding follows the host outline but migrates off-centre.
        wobble = .043 if j < 5 else .005
        pts = [centre+v*rough[i]*r+axis*(lift+u(-wobble, wobble))+
               (1-r)*(.074*side-.042*cross+.017*side*sin(angles[i]*2+r*11))
               for i, v in enumerate(outline)]
        prev = ring(p, 'rock' if j < 5 else 'crystal', prev, pts,
                    [paint(code)*u(.91, 1.06) for _ in angles])
        if not j:
            close(p, 'rock', prev[::-1], centre-axis*.426, stones*.65)
    close(p, 'crystal', prev, centre+axis*lift+(side*.074-cross*.042), paint(code))
    if geode:
        for j in range(35):
            t = (j/35)**.53
            a = 2.4*j
            v = side*cos(a)+cross*sin(a)
            root = centre+axis*(-.126+.21*t*t)+v*.294*t
            direction = unit(axis-v*(.59*t+u(-.15, .12)))
            prism(p, root, direction, u(.143, .239), u(.038, .064),
                  paint(p.rng.choice(['ac91c5', '8973a5', '735685', '9873b3'])), chipped=j%5 == 0)
    for x, z, w in [(-.23, .16, .21), (.24, -.09, .25), (.14, .26, .158)]:
        slab(p, [x, 0, z], (w, .174, w*.84), stones, n=10)
    p.rubble(9, span=.39, r=.092, y=.0)


def quartz(p):
    u = p.u
    for x, z, w in [(-.16, -.09, .32), (.18, .07, .27), (-.03, .24, .21)]:
        slab(p, [x, 0, z], (w, w*.84, .82*w), paint('8c8480'), key='rock')
    for j in range(23):
        t = (j/23)**.48
        a = 2.4*j
        v = radial(a)
        normal = unit(UP+v*t*u(.24, .91)+radial(4)*.26)
        root = UP*.111+v*t*.276
        h = (.98-.79*t)*u(.68, 1.08)
        prism(p, root, normal, h, h*.137+.036, paint('b8c5c6')*u(.81, 1.13), chipped=j%4 == 2)
    p.rubble(14, r=.104, y=.0)


def copper(p):
    """Botryoidal malachite following a branching seam in the weathering surface."""
    u = p.u
    for x, z, w, h in [(-.135, -.069, .331, .61), (.177, .071, .269, .37), (-.19, .21, .22, .26)]:
        slab(p, [x, 0, z], (w, h, w*.88), paint('9f6b4c'), n=13, slope=-.29, key='rock')
    hit = surface(p)
    for j in range(41):
        t = j/32 if j <= 32 else (j-26)/28
        x = -.324+.629*t
        z = .068-.14*t+.068*sin(t*8)+u(-.022, .022)
        if j > 32:
            z += (j-32)*.023
        sample = hit(np.array([x, 0., z]))
        if sample:
            pos, normal = sample
            w = u(.022, .067)
            tint = paint(p.rng.choice(['39715f', '63957a', '477260', '547d69', '5a8b7b']))
            p.rock(pos-normal*w*.31, (w, w*u(.48, .82), w*.88), tint, 'crystal', n=7, broken=.083)
    p.rubble(8, r=.091, y=0.)


def rosette(p, centre, span, leaves, colour):
    """Intergrown gypsum blades, coarsely cleaved, growing at several inclinations."""
    u = p.u
    bias = radial(u(0, tau))*u(.08, .51)
    for j in range(leaves):
        t = (j+.5)/leaves
        v = radial(j*2.4+u(-.27, .29))
        axis = unit(UP*(1.09-t)+v*t+bias)
        tangent = unit(np.cross(axis, v)+radial(.6)*u(-.46, .42))
        front = np.cross(tangent, axis)
        w = span*u(.24, .42)
        length = span*u(.7, 1.24)
        tint = colour*u(.79, 1.13)
        prev = []
        for z, width, value in [(0, .33, .71), (.57, 1, 1), (.87, .79, 1.12), (.965, .36, 1.18)]:
            points = []
            for x, y in [(-1, 0), (-.75, -.18), (.23, -.28), (.91, -.13), (1, 0), (.3, .17), (-.8, .16)]:
                pos = centre+axis*length*(z+u(-.074, .059))+tangent*width*w*x+front*y*w
                points.append(pos)
            # Ring runs from the negative edge of the blade toward its underside.
            prev = ring(p, 'crystal', prev, points, [tint*value*u(.91, 1.09) for _ in points])
        close(p, 'crystal', prev, centre+axis*length, tint*1.24)


def gypsum(p):
    if p.name == 'desert_rose':
        blooms = [(-.175, -.095, .311, 17), (.187, .123, .254, 12), (-.15, .231, .174, 8)]
        colour = paint('d6ac7d')
    else:
        blooms = [(-.036, -.036, .387, 25), (.22, .177, .216, 9)]
        colour = paint('ddc8ab')
    for x, z, w, count in blooms:
        slab(p, [x, 0, z], (w*.83, w*.23, w*.72), paint('997757'), n=11, key='soil')
        rosette(p, np.array([x, w*.193, z]), w, count, colour)
    p.rubble(12, r=.102, y=.0)


def ammonite(p, centre, normal, span, colour, *, turns, n):
    """A ribbed whorl with an eroded, hollow aperture. Bury its back in the slab."""
    side, cross = frame(normal)
    prev = []
    for j in range(turns+1):
        angle = (j-turns)*.176+.16
        ray = side*cos(angle)+cross*sin(angle)
        radius = exp((j-turns)*.0279)*span
        axis = centre+ray*radius
        rib = 1 if j%2 == 0 else .827
        points, colours = [], []
        for k in range(n):
            a = -k*tau/n
            bend = .086*cos(a)*sin(a+.29)
            points.append(axis+radius*(.454*ray*cos(a)+.385*normal*sin(a)+
                          bend*np.cross(normal, ray))*rib)
            colours.append(colour*(.86+.25*sin(a))*rib*p.u(.94, 1.05))
        prev = ring(p, 'crystal', prev, points, colours)
    turn = unit(np.cross(ray, normal))
    for w, sink, value in [(.77, -.03, 1.22), (.65, .23, .42)]:
        rim = [axis+(pt-axis)*w-turn*radius*sink for pt in points]
        prev = ring(p, 'crystal', prev, rim, [colour*value for _ in rim])
    close(p, 'crystal', prev, axis-turn*radius*.245, colour*.34)


def fossils(p):
    scatter = p.name == 'fossil_scree'
    tone = paint('ad8064' if scatter else 'a28c73')
    slab(p, [0., 0., 0.], (.536, .254, .418), tone, n=17, slope=-.17)
    if scatter:
        for i in range(6):
            x, z = radial(i+.51)[::2]
            slab(p, [.39*x, .0, .317*z], (.156, p.u(.093, .22), .139), tone*p.u(.76, 1.12), n=9)
        ammonite(p, np.array([-.113, .318, .021]), unit(np.array([.074, 1, .218])),
                 .261, paint('e2c99b'), turns=68, n=8)
        ammonite(p, np.array([.238, .236, .232]), unit(np.array([.25, 1, .18])),
                 .096, paint('dcc09a'), turns=36, n=6)
    else:
        slab(p, [-.068, .16, -.082], (.417, .203, .261), tone, n=16, slope=-.11)
        ammonite(p, np.array([-.048, .413, -.042]), unit(np.array([.074, 1, .337])),
                 .286, paint('f1dba8'), turns=86, n=10)
    p.rubble(9, r=.104, y=0.)
