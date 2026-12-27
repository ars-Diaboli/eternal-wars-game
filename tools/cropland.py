"""Seasonal orchard and arable plots. Stage with cropland.py <folder>."""
import argparse
from math import cos, sin
from pathlib import Path

import numpy as np

from farm_scenery import bark, beam, bed, blade, dark, export, leaf, oak, radial, sheaf, vec
from landscape_finish import Landscape, grass, scree, spray
from scenery_parts import up

# Direction of old wood, upward growth and bearing habit. The scaffolds are
# deliberately lopsided. Keep separate sky holes through the crown in plan.
TREES = {
    "bloom": (1.3, .11, [.64, .48, .58, .36, .44, .36, .34, .18]),
    "pear": (2.8, .26, [.52, .43, .23, .47, .28, .29, .17, .08]),
    "russet": (-.5, .15, [.6, .39, .55, .46, .22, .39, .31, .19]),
    "split": (3.4, .18, [.49, .56, .31, .23, .45, .29, .16]),
}
FIELDS = ("shoots", "rye", "lodged", "swath", "gleaned", "fallow")


def bough(p, kind, base, tip, angle, bare):
    r = p.rng.uniform
    for j in range(7):
        d = radial(angle+2.4*j)
        start = tip+(base-tip)*(j/10)
        end = start+d*r(.11, .234)+up*r(.034, .25)
        p.stem(start, end, .016, bark, 4, .006)
        if bare:
            for k in range(3):
                root = end+(start-end)*.23*k
                p.stem(root, root+.134*radial(angle+2.4*k)+.1*up, .008, dark, 3, .002)
            continue
        colour = leaf
        if kind == "russet":
            colour = vec([.46, .224, .035]) if j%3 else vec([.246, .222, .041])
        elif kind == "split":
            colour = vec([.134, .137, .042])
        tone = colour*r(.51, 1.15)
        for k in range(13 if kind != "split" else 9):
            origin = end+(start-end)*(.056*k)
            side = radial(angle+j+.71+2.4*k)
            reach = r(.086, .18)
            point = origin+reach*(side+up*r(-.64, .81))
            blade(p, origin, point, reach*r(.24, .39), tone*r(.62, 1.42), .53)
        if kind == "bloom":
            for k in range(4):
                flower = end+radial(2.4*k)*.058+up*r(-.028, .067)
                p.tuft(flower, vec([.056, .031, .051]),
                       vec([.97, .785, .69])*r(.65, 1.19), 4, 2, .28)
        elif kind in ("pear", "russet") and j%2 == 0:
            pear = kind == "pear"
            pos = end+d*.036-up*.098
            p.stem(end, pos, .005, dark, 3)
            tint = vec([.65, .494, .074]) if pear else vec([.61, .069, .017])
            p.tuft(pos, vec([.047, .072 if pear else .052, .047]), tint*r(.73, 1.1), 6, 3)


def orchard(p, kind):
    r = p.rng.uniform
    angle, lean, lengths = TREES[kind]
    wind = radial(angle)
    heel = -wind*lean
    joint = heel+up*.22+radial(angle+1.12)*.097
    fork = wind*-.034+up*(.489 if kind == "pear" else .366)
    p.stem(heel, joint, .135, bark, 10, .088)
    p.stem(joint-up*.028, fork, .097, bark, 9, .076)
    for i in range(9):
        d = radial(i*2.4)
        toe = heel+d*r(.213, .37)
        p.stem(joint*.67+heel*.33, toe, .052, dark, 5, .015)
        grass(p, toe, r(.082, .22))
    for i, length in enumerate(lengths):
        a = angle+i*2.4
        reach = radial(a)*length+wind*lean*(.4+i*.084)
        height = .611+i*(.108 if kind == "pear" else .077)+r(-.104, .094)
        shoulder = fork+.37*reach+up*r(.09, .24)+radial(a-.97)*.086
        tip = reach+up*height
        p.stem(fork, shoulder, .058, bark, 7, .037)
        p.stem(shoulder, tip, .04, bark, 6, .012)
        bough(p, kind, shoulder, tip, a, kind == "split" and i in (0, 3, 5, 6))
    if kind == "split":
        # Broken leader with bleached splinters and a low thicket of suckers.
        end = fork+up*.4-wind*.224
        p.stem(fork, end, .099, bark, 8, .066, True)
        for i in range(7):
            a = end+radial(i*2.4)*.042
            p.stem(a, a+up*r(.061, .212)-wind*.066, .021, oak, 4, .002)
        for i in range(47):
            d = radial(i*2.4)
            start = heel+d*r(.097, .391)
            spray(p, start, d*.41+up, r(.14, .39), leaf*.58)
        broken_fence(p, -.61, .56, .49)
    elif kind == "russet":
        for i in range(54):
            foot = radial(i*2.4)*r(.19, .592)+up*.018
            if i%7:
                blade(p, foot, foot+radial(i)*.111, .047, vec([.35, .154, .021]))
            else:
                p.tuft(foot+up*.022, [.048]*3, vec([.46, .042, .016]), 5, 2)


def broken_fence(p, left, right, z):
    ends = []
    for i in range(5):
        foot = vec([left+(right-left)*i/4, 0., z])
        head = foot+radial(1.7*i)*.081+up*(.082 if i == 2 else p.rng.uniform(.31, .47))
        p.stem(foot, head, .037, bark, 6, .029, True)
        ends.append((foot, head))
        grass(p, foot, .29)
    for i, ((a, b), (c, d)) in enumerate(zip(ends, ends[1:])):
        for t in (.39, .84):
            if i == 2 and t > .5:
                continue
            beam(p, a+t*(b-a), c+t*(d-c), .03, .048, oak*.67)


def cereal(p, kind, root, d, h, tone):
    # The grain's weight bends the ear. A storm knocks the whole culm
    # sideways while the remaining heads turn back towards the light.
    side = np.cross(d, up)*.013
    tip = root+d*(.066+.73*max(0, .39-h))+h*up
    p.face([root-side, tip-side*.51, tip+side*.51, root+side], tone*.64)
    mid = tip+up*.079+d*.046
    end = tip+up*.064+d*.147 if kind == "lodged" else tip+up*.126+d*.096
    for sign in (-1, 1):
        wing = mid+side*2.09*sign-up*.026
        ear = [tip, wing, end, mid]
        p.face(ear if sign > 0 else ear[::-1], tone*1.38)
    blade(p, (tip+root)*.5, tip-d*.133, .028, tone*.88)


def windrow(p, x, z):
    for i in range(119):
        t = p.rng.uniform(-1, 1)
        along = p.rng.uniform(-.91, .91)
        root = vec([x+along, .074+.126*(1-t*t), z+t*.146+.057*sin(5*along)])
        side = vec([.0, .012, .023])
        mid = root+up*.035+vec([.135, 0, -.024])
        tip = root+vec([p.rng.uniform(.25, .446), -.048, p.rng.uniform(-.094, .046)])
        tone = vec([.724, .446, .117])*p.rng.uniform(.58, 1.26)
        p.face([root-side, root+side, mid+side, mid-side], tone)
        p.face([mid-side, mid+side, tip], tone*.74)


def field(p, kind):
    r = p.rng.uniform
    for i in range(11):
        x = (i-5)*.212
        bed(p, x, 1.437, .279, .049 if kind == "fallow" else .072)
        for j in range(10):
            z = (j-4.5)*.141
            if kind == "fallow":
                if p.rng.random() < .72:
                    grass(p, vec([x, .025, z]), r(.132, .487))
                continue
            angle = -.61+.44*sin(i*.82+j*.47)
            for k in range(5):
                d = radial(angle+r(-.71, .71))
                root = vec([x+r(-.093, .093), .041, z+r(-.08, .08)])
                if kind == "shoots":
                    for s in (-1, 1):
                        tip = root+up*r(.074, .197)+radial(k*2.4)*.084*s
                        blade(p, root, tip, .024, leaf*r(.76, 1.61), 1.2)
                elif kind == "rye":
                    cereal(p, kind, root, d, r(.344, .482), vec([.29, .38, .084])*r(.66, 1.25))
                elif kind == "lodged":
                    blown = max(0, cos(.42*i+.295*j-2.95))
                    cereal(p, kind, root, d, r(.33, .466)*(1-.83*blown), vec([.764, .396, .089])*r(.72, 1.21))
                else:
                    tip = root+up*r(.052, .123)+d*r(.017, .057)
                    side = np.cross(d, up)*.017
                    p.face([root-side, tip-side*.68, tip+side*.68, root+side],
                           vec([.626, .401, .138])*r(.63, 1.21))
    if kind == "swath":
        for z in (-.41, -.002, .412):
            windrow(p, -.2, z)
    elif kind == "gleaned":
        for x, z, s in ((.49, .29, .94), (.78, .192, .83), (.53, -.036, .87), (-.81, -.39, .76)):
            sheaf(p, x, z, s)
        windrow(p, -.21, -.45)
    elif kind == "fallow":
        broken_fence(p, -1.087, 1.053, -.554)
        for i in range(8):
            origin = vec([r(-.94, .94), .046, r(-.51, .51)])
            scree(p, origin, .269)
            for j in range(11):
                d = radial(j*2.4)
                spray(p, origin+d*.07, d*.68+up, r(.18, .521), leaf*r(.39, .91))
        # Fallen rails half lost among last year's furrows.
        for i in range(3):
            beam(p, (-.91, .053, .28+i*.069), (-.156, .078+i*.027, -.16+i*.18), .052, .053, bark)
    for i in range(18):
        x = r(-1.087, 1.087)
        grass(p, vec([x, 0., (-1)**i*.668]), r(.071, .218))


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for kind in (*TREES, *FIELDS):
        name = "cropland_"+kind
        p = Landscape("roots", name)
        tree = kind in TREES
        (orchard if tree else field)(p, kind)
        p.finish(.974*p.footprint_scale(2 if tree else 3, 2))
        export(p, folder, name, 6000 if tree else 10000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
