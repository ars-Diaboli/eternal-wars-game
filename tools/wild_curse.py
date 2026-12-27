"""Blighted one-cell growth. All bark, fruit, stone and curled leaves share the opaque blight atlas."""
import argparse
from math import cos, pi, sin, tau
from pathlib import Path

import numpy as np

from blight_trees import brackets
from obstacle_parts import BARK, FLINT, UP, Patch, paint, radial
from woodland_obstacles import roots


OLD = paint("76604e")
GREY = paint("a28e78")
RUSSET = paint("a27250")
OLIVE = paint("848053")


def leaves(s, start, end, angle, reach, tone, count):
    """Fold and curl the surviving leaves around each shoot. Their tips hang below the midrib."""
    for k in range(count):
        t = 1-.75*k/count
        root = start+(end-start)*t
        a = angle+(-1)**k*s.u(.55, 1.74)
        length = reach*s.u(.64, 1.16)
        along = radial(a)*length
        side = radial(a+pi/2)*length*s.u(.16, .29)
        mid = root+along*.46+UP*length*s.u(-.13, .32)
        tip = root+along+UP*length*s.u(-.72, .03)
        tint = tone*s.u(.54, 1.27)
        base = s.point(root, tint*.52, (.5, .99))
        apex = s.point(mid, tint*1.14, (.5, .52))
        point = s.point(tip, tint*.74, (.5, .02))
        for sign in (-1, 1):
            wing = mid+side*sign-UP*length*s.u(.07, .23)
            edge = s.point(wing, tint, (.5+.48*sign, .64))
            if sign > 0:
                s.tri("birch", base, edge, apex)
                s.tri("birch", apex, edge, point)
            else:
                s.tri("birch", base, apex, edge)
                s.tri("birch", apex, point, edge)


def canker(s, base, angle, width):
    """Raised callus around a split oval of rotten cambium."""
    outward = radial(angle)
    across = radial(angle+pi/2)
    for k, (depth, radius, colour) in enumerate(((0, 1., OLD), (.73, .71, GREY),
                                                 (.74, .52, RUSSET), (.29, .22, OLD*.58))):
        ring = []
        for j in range(8):
            a = tau*j/8
            offset = across*cos(a)+UP*1.68*sin(a)
            q = base+width*(depth*outward+offset*radius*s.u(.89, 1.13))
            ring.append(s.point(q, colour))
        if k:
            s.strip("soil", prev+[prev[0]], ring+[ring[0]])
        prev = ring
    centre = s.point(base+width*.24*outward, OLD*.37)
    for j in range(8):
        s.tri("soil", prev[j-1], centre, prev[j])


def hazel(s):
    """Coppiced stool with crooked swelling stems and a few patches of scorched leaves."""
    s.bed(.126, .117, .041, n=10)
    roots(s, UP*.104, .337, .113, 6, OLD, collar=.052, y=.003)
    for j in range(6):
        a = j*2.4
        reach = s.u(.16, .267)
        h = s.u(.271, .527)
        branch = [radial(a+.37*sin(5*t+j))*reach*(.32+.78*t)+UP*(.037+t*h)
                  for t in (0, .28, .52, .78, 1)]
        s.tube(branch, [.046, .038, .046, .018, .005], BARK*s.u(.81, 1.26), 6)
        if j != 4:
            canker(s, branch[2]+radial(a)*.024, a, .046)
        for k in (1, 3):
            start = branch[k]
            d = radial(a+(-1)**j*(k-2)*1.12)
            elbow = start+d*.062+UP*.039
            tip = elbow+d*.044+UP*s.u(.073, .157)
            s.tube([start, elbow, tip], [.021, .014, .003], OLD, 4)
            s.tube([elbow, elbow+UP*.071-d*.059], [.011, .002], GREY, 3)
            if (j+k)%4:
                leaves(s, elbow, tip, a+k, .089, OLIVE if j%3 else RUSSET, 7)
        if j%2:
            leaves(s, branch[-2], branch[-1], a, .096, RUSSET, 8)


def stump(s):
    """Rot splits the remaining sapwood into ridges over a dark, hollow heart."""
    path = np.array([[0, .0, .0], [.004, .102, .0], [-.017, .193, .007], [.017, .292, .014]])
    s.tube(path, [.191, .151, .131, .129], GREY, 16, split=.083, hollow=True)
    s.bed(.201, .166, .049, n=12, moss=True)
    for j in range(9):
        a = j*tau/9+s.u(-.216, .216)
        d = radial(a)
        end = radial(a+.43*cos(j*2.74))*s.u(.261, .381)-UP*.014
        root = path[1]+d*.094
        knee = d*.205+UP*s.u(.034, .084)
        turn = knee*.61+end*.39+radial(a+1.4)*.045
        s.tube([root, knee, turn, end], [.067, .052, .023, .004], OLD, 6)
        if not j%3:
            side = radial(a-.64)*.328-UP*.007
            s.tube([knee, side], [.027, .004], BARK)
        strand = [root, path[2]+radial(a+.08)*.122, path[3]+d*.118]
        tip = strand[-1]+d*.011+UP*s.u(.009, .083)
        s.tube(strand+[tip], [.058, .034, .019, .002], GREY*s.u(.69, 1.18), 5, key="birch")
        if j in (0, 4, 7):
            s.rock(knee, (.064, .052, .048), OLIVE*.77, "soil", n=6)
    for a, y, radius in ((1.24, .217, .113), (3.24, .146, .1)):
        brackets(s, radial(a)*.106+UP*y, a, radius, 2)


def berry(s, centre, radius):
    """Dark sloes with a powdery grey-blue bloom on the exposed side."""
    top = s.point(centre+UP*radius, paint("817f90"), (.5, .02))
    bottom = s.point(centre-UP*radius, paint("382735"), (.5, .98))
    ring = []
    for j in range(5):
        d = radial(j*tau/5)
        ring.append(s.point(centre+d*radius, paint("4e4b60"), .5+.44*d[[0, 2]]))
    for j in range(5):
        s.tri("birch", ring[j-1], top, ring[j])
        s.tri("birch", ring[j], bottom, ring[j-1])


def sloe(s):
    """Dark arching thorns retain small clutches of fruit after leaf fall."""
    s.bed(.106, .121, .059, n=10)
    roots(s, UP*.114, .28, .12, 4, OLD, collar=.052, y=.003)
    for j in range(7):
        a = 2.4*j
        h = s.u(.355, .643)
        width = s.u(.141, .315)
        branch = [radial(a+sin(j+4*t)*.46)*width*(.117+.94*t)+UP*(.042+h*sin((1.68+.086*j)*t))
                  for t in (0, .18, .41, .67, .82, 1)]
        s.tube(branch, [.047, .039, .026, .022, .016, .002], OLD, 5)
        for k in (1, 2, 3, 4):
            q = branch[k]
            direction = radial(a+(-1)**k*(1.02+.32*cos(k*2+j)))
            turn = q+direction*.071+UP*(.059+.036*cos(j*2.4+k))
            end = turn+direction*.046+UP*s.u(-.013, .113)
            s.tube([q, turn, end], [.018, .012, .001], BARK, 4)
            s.tube([turn, turn+UP*.047-direction*.038], [.011, .001], GREY, 3)
            if k == 3:
                for i in range(2):
                    berry(s, turn+radial(a+i*2.4)*.014-UP*i*.012, .019)
            if k == 2 or (k == 4 and j%2):
                leaves(s, q, turn, a, .077, OLIVE*.86, 4)


def elm(s):
    """Dieback progresses down a snapped central leader, leaving a lopsided live crown."""
    path = np.array([[0, .0, .0], [.061, .147, -.04], [-.024, .315, .016],
                     [-.063, .463, .041], [-.016, .623, -.076], [-.108, .768, -.052]])
    s.bed(.137, .123, .052, n=9)
    roots(s, path[1], .334, .16, 7, OLD, collar=.045, y=.004)
    s.tube(path, [.084, .062, .046, .051, .031, .021], BARK, 9, split=.069)
    for k in range(4):
        a = .42+k*1.68
        bark = [q+radial(a+t*.17)*r for t, (q, r) in enumerate(zip(path[1:], (.054, .041, .047, .028, .019)))]
        s.tube(bark+[bark[-1]+UP*s.u(.077, .171)], [.021, .016, .019, .011, .009, .002], GREY, 4)
    for j, a in enumerate((.47, 2.11, 3.42, 4.93, 1.48, 5.94, 3.07)):
        q = path[2+j%3]
        d = radial(a)
        bend = q+d*.118+UP*s.u(.012, .114)
        knee = bend+radial(a-.38)*.094+UP*.099
        tip = knee+radial(a+.15)*.086+UP*s.u(-.076, .122)
        s.tube([q, bend, knee, tip], [.032, .027, .014, .002], OLD, 5)
        for i, shoot in enumerate((bend, knee)):
            fork = shoot+radial(a+(-1)**i)*.112+UP*.068
            end = fork+d*.021+UP*s.u(.059, .167)
            s.tube([shoot, fork, end], [.017, .011, .002], GREY, 4)
            s.tube([fork, fork+radial(a+.91)*.092], [.009, .002], OLD, 3)
            if j in (0, 3, 5, 6):
                leaves(s, fork, end, a, .108, RUSSET if i else OLIVE, 8)
        if j in (0, 3, 5):
            leaves(s, knee, tip, a, .107, RUSSET, 8)


def root(s):
    """Bleached roots grip a split mass of shale. Mineral crust follows the grain into the fissures."""
    grey = paint("ad9881")
    s.bed(.203, .172, .058, n=12)
    for x, z, w, h, d in ((-.124, -.063, .177, .223, .157), (.085, .042, .143, .209, .149),
                           (.097, -.166, .148, .169, .114), (-.089, .178, .173, .124, .091)):
        s.rock([x, -.004, z], (w, h, d), FLINT*.74, n=10, lean=-.26)
    crown = np.array([-.168, .219, -.077])
    s.tube([crown, crown+UP*.064, crown+UP*.146+radial(2.94)*.061],
           [.091, .068, .059], grey, 9, key="birch", split=.065, hollow=True)
    for j, a in enumerate((.27, .61, 1.36, 2.45, 4.27, 5.94)):
        run = radial(a)
        high = s.u(.184, .251)
        bend = s.u(-.49, .43)
        path = [crown, crown*.61+run*.036+UP*(high-.083), run*.081+UP*high,
                radial(a+bend)*.177+UP*(high-.041), run*.277+UP*.072, radial(a+.23)*.368-UP*.012]
        radii = np.array([.062, .046, .032, .027, .017, .004])*(1.12-.07*j)
        s.tube(path, radii, grey*s.u(.69, 1.17), 6, key="birch")
        tip = radial(a-.59)*.331-UP*.012
        s.tube([path[3], path[3]+run*.054-UP*.086, tip], [.026, .016, .004], GREY, 5)
        seam = [p+UP*h*.91 for p, h in zip(path, radii)]
        s.tube(seam, [.018, .013, .011, .008, .005, .002], GREY*.83, 4)
        if j%2 == 0:
            s.rock(path[4]-UP*.076, (.097, .082, .071), FLINT, n=6)
        else:
            s.rock(path[4]-UP*.076, (.081, .114, .064), FLINT*.67, n=6, lean=.44)


# Fitted bounds in cells at the authored 0.847458 scale. The smallest intake band sets the cap.
BRIEFS = {
    "hazel": (hazel, .74, .58, .69),
    "stump": (stump, .77, .39, .72),
    "sloe": (sloe, .76, .66, .72),
    "elm": (elm, .72, .94, .69),
    "root": (root, .78, .43, .71),
}


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for kind, (build, width, height, depth) in BRIEFS.items():
        name = "wild_curse_"+kind
        patch = Patch(dict(model=name, width=width, height=height, depth=depth, family="blight",
                           intake=1500, planning=1000*np.ceil(height*4), bottom=0))
        build(patch)
        # Sink the tips into the soil while leaving the knots and root flares exposed.
        patch.points = [(x, y if y > .027 else .027+(y-.027)*.13, z, *colour)
                        for x, y, z, *colour in patch.points]
        if patch.count() > patch.limit:
            raise ValueError(f"{name} requires {patch.count()} triangles, limit {patch.limit}")
        count = patch.save(folder, 1.18*.847458)
        print(name, count, "triangles")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
