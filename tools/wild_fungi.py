"""Single-cell fruiting bodies on the shared agaric sheet. Y up, one unit per cell."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from fallen_timber import trunk
from obstacle_parts import BARK, MOSS, PEAT, UP, Patch, paint, radial
from woodland_obstacles import roots


def crown(p, centre, radius, profile, n, *, bearing=None, split=False):
    """Follow a fruiting body from its underside over the margin into the crown.

    The texture centre stays on the stipe so the relief on the gills runs radially.
    A bracket grows outward from the bark with a much shorter heel inside the wood.
    """
    fan = bearing is not None
    phase = p.u(0, tau)
    tilt = p.u(-.21, .22)
    notch = p.rng.randrange(n)
    for j, (width, height, colour, key) in enumerate(profile):
        ring = []
        for i in range(n):
            # Keep most of the sections along the visible ruffled margin of a shelf.
            a = tau*i/n
            if fan:
                a = (i/(n-2)-.5)*tau*.557 if i < n-1 else tau*.5
            ripple = .113*sin(3*a+phase)+.076*sin(5*a-phase)
            edge = 1+ripple+.041*cos(7*a+phase)
            rise = height+width*(ripple*.83+tilt*cos(a+phase))
            if split and j in (1, 2, 3) and (i-notch) % n in (0, n//3, n-4):
                # The blackened rim breaks into separate teeth as the veil dissolves.
                edge *= .71
                rise += .27+.144*cos(i*4.31)
            ray = radial(a)
            if fan:
                depth = cos(a) if cos(a) > 0 else .25*cos(a)
                ray = radial(bearing)*depth+radial(bearing+tau/4)*sin(a)*.924
            pos = centre+radius*(ray*width*edge+UP*rise)
            uv = .5+.437*width*ray[[0, 2]]
            ring.append(p.point(pos, paint(colour)*(.97+ripple*.5), uv))
        if j:
            p.strip(key, prev+[prev[0]], ring+[ring[0]])
        prev = ring
    tip = p.point(centre+UP*radius*height, paint(colour), (.5, .5))
    for i in range(n):
        p.tri(key, ring[i-1], tip, ring[i])


TAIL = ((.12, -.095, '907254', 'cap'), (.93, -.094, 'ddc9a5', 'cap'),
        (1., .015, 'e2d4b8', 'cap'), (.86, .052, '815944', 'cap'),
        (.72, .092, 'bf926a', 'cap'), (.48, .153, '624b3c', 'cap'),
        (.34, .18, '988875', 'cap'), (.137, .203, '58473b', 'cap'))
SULPHUR = ((.12, -.204, 'ae7842', 'cap'), (.861, -.12, 'dfb36c', 'cap'),
           (1., .039, 'f2d89a', 'cap'), (.83, .097, 'e7ad55', 'cap'),
           (.59, .173, 'be6b35', 'cap'), (.35, .199, 'd58941', 'cap'),
           (.108, .22, '854429', 'cap'))
INK = ((.18, -.07, 'bfb7a2', 'gills'), (.704, -.25, '746156', 'gills'),
       (.96, -.43, '342e30', 'gills'), (1., -.343, '4a3b36', 'cap'),
       (.818, .319, '9e836d', 'cap'), (.609, .791, 'dbccad', 'cap'),
       (.33, .962, 'ab8c71', 'cap'))
HORN = ((.144, -.74, '564538', 'gills'), (.381, -.31, 'aa9983', 'gills'),
        (.816, -.039, 'c5ad8f', 'gills'), (1., .12, 'b69d79', 'gills'),
        (.93, .164, '85725e', 'cap'), (.643, -.073, '514336', 'cap'),
        (.212, -.378, '292625', 'cap'), (.087, -.473, '151312', 'cap'))


def tail(p):
    """An elm log with a hollow end. Stagger the small concentric fans along a bark seam."""
    path = np.array([[-.318, .113, -.059], [-.153, .119, -.073], [.014, .135, -.051],
                     [.139, .146, -.006], [.299, .155, .051]])
    trunk(p, path, [.109, .134, .149, .115, .105], BARK*.88, n=13, tear=.81)
    p.rock([-.07, 0, -.014], (.279, .111, .24), MOSS*.83, 'soil', n=11)
    p.tube([path[1], [-.177, .217, -.144], [-.231, .303, -.184]],
           [.067, .055, .036], BARK, 7, split=.037)
    for i, (q, bearing, r) in enumerate((
            ((-.19, .161, .021), 1.93, .147), ((-.06, .147, .037), 1.53, .181),
            ((.123, .134, .068), 1.07, .126), ((.074, .207, .036), 1.48, .118),
            ((-.105, .242, -.049), 1.94, .104), ((.106, .219, -.073), -1.32, .139))):
        crown(p, np.array(q), r, TAIL, 12 if i < 2 else 9, bearing=bearing)


def sulphur(p):
    """A cropped, splintering stump carrying overlapping orange shelves."""
    base = np.array([-.031, .082, -.047])
    p.tube([base-UP*.082, base, [.016, .253, -.012], [-.042, .441, -.032]],
           [.193, .162, .129, .108], BARK*.87, 16, hollow=True, split=.081)
    roots(p, base, .317, .116, 6, BARK*.81, collar=.083)
    p.tube([base, [.097, .19, -.139], [.154, .29, -.177]],
           [.101, .063, .049], BARK, 7, split=.043)
    for i, (y, a, r) in enumerate(((.109, 1.54, .213), (.241, 2.67, .214),
                                   (.208, .382, .198), (.237, 1.51, .237),
                                   (.327, .922, .157), (.38, -1.98, .164))):
        foot = np.array([-.012, y, -.028])+radial(a)*.075
        crown(p, foot, r, SULPHUR, 14 if i < 4 else 10, bearing=a)


def antlers(p):
    """Pale powder caps contrast with old carbon-black fingers on a raised root crown."""
    p.rock([.0, 0, .0], (.221, .137, .206), MOSS*.89, 'soil', n=11)
    for a, lift, branches in ((.21, .258, 3), (.84, .121, 0), (1.66, .113, 1),
                              (2.12, .164, 2), (3.4, .061, 1), (4.11, .26, 3),
                              (5.66, .09, 0)):
        ridge = radial(a)*p.u(.079, .148)+UP*p.u(.081, .178)
        toe = radial(a+p.u(-.21, .33))*p.u(.252, .363)
        elbow = radial(a-.24)*.208+UP*p.u(.038, .103)
        p.tube([UP*.046, ridge, elbow, toe*.91+UP*.034, toe+radial(a+.69)*.054],
               [.067, .076, .041, .024, .006], BARK*p.u(.69, 1.12), 7)
        p.tube([elbow, radial(a+.12)*.248+UP*.043, radial(a+.33)*.316],
               [.023, .017, .005], BARK*.78, 4)
        if not branches:
            continue
        drift = radial(a+.62)
        fork = ridge+UP*lift+drift*.047
        p.tube([ridge-UP*.052, ridge+UP*lift*.52-drift*.023, fork],
               [.027, .035, .022], paint('59463e'), 6, key='cap')
        # Older fruiting bodies split more than once. The young ones are still clubs.
        for j in range(branches):
            lean = radial(a+j*2.35)*p.u(.044, .108)
            tip = fork+lean+UP*p.u(.069, .172)
            start = len(p.points)
            p.tube([fork-UP*.029, fork+lean*.28+UP*.012, tip-UP*.029, tip],
                   [.018, .021, .016, .009], paint('ece0c8'), 5, key='cap')
            for idx in range(start, len(p.points)):
                x, y, z, *colour = p.points[idx]
                frost = np.clip((y-fork[1])/.083, 0, 1)
                dust = np.minimum(colour, paint('e2d6c1'))*(.34+.66*frost)
                p.points[idx] = (x, y, z, *dust)


def clusters(p, ink):
    """The pale inkcaps rise high over peat. The dark horns flare close to a mossy bank."""
    p.bed(.266, .237, .089, n=12, moss=not ink)
    if ink:
        group = ((-.141, -.121, .417, .137), (.143, -.073, .309, .125),
                 (-.013, .164, .223, .103), (-.21, .098, .165, .077),
                 (.189, .142, .154, .073))
        sides = (19, 17, 15, 11, 10)
    else:
        group = ((.083, -.148, .293, .168), (.194, .141, .207, .129),
                 (-.166, .122, .172, .134), (-.193, -.127, .247, .106),
                 (.026, .204, .132, .073))
        sides = (17, 14, 11, 10, 9)
    for i, (x, z, h, r) in enumerate(group):
        foot = np.array([x*.74, .017, z*.74])
        sway = radial(i*2.4+.68)*p.u(.018, .046)
        top = np.array([x, h, z])
        end = top if ink else top-UP*(r*.652)
        p.tube([foot, .5*(foot+end)-sway, end],
               [r*.321, r*.166, r*.186], paint('e2d1af' if ink else '87705e'), 7, key='cap')
        crown(p, top, r, INK if ink else HORN, sides[i], split=ink)
    for i in range(4):
        c = radial(i*1.61+.84)*.204
        p.rock(c, (.093, .079, .106), (PEAT if i == 2 else MOSS)*p.u(.72, 1.16), 'soil', n=5)
    p.tube([[.24, .011, .189], [.11, .083, .161], [-.043, .072, .203], [-.224, .022, .119]],
           [.022, .028, .019, .008], BARK, 5)


RECIPES = {
    'tail': (tail, .75, .34, .53),
    'antlers': (antlers, .68, .52, .63),
    'sulphur': (sulphur, .65, .61, .62),
    'inkcaps': (lambda p: clusters(p, True), .68, .58, .65),
    'trumpets': (lambda p: clusters(p, False), .71, .43, .64),
}


def assemble(folder: Path):
    folder.mkdir(parents=True, exist_ok=True)
    for kind, (draw, width, height, depth) in RECIPES.items():
        name = 'wild_fungi_'+kind
        p = Patch(dict(model=name, family='woodland', width=width, height=height, depth=depth,
                       bottom=0, planning=3000 if height > .5 else 2000, intake=1500))
        p.finish = 'agaric'
        draw(p)
        if p.count() > p.limit:
            raise ValueError(f'{name} exceeds authoring budget ({p.count()} > {p.limit})')
        print(name, p.save(folder, 1.), 'triangles')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    assemble(parser.parse_args().folder)
