"""Reusable components for irrigated fields and desert masonry."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, radial, vec
from landscape_details import clay, forward, rush
from rural_vehicles import beam, dark, oak, turned
from scenery_parts import unit, up
from stone_scenery import block
from woodland_parts import blade, branch, moss, rust

sand = vec([.56, .322, .143])
lime = vec([.707, .548, .337])
heath = vec([.118, .145, .068])


def waterwheel(p, centre, radius, broken):
    def point(a, z, r=1):
        return centre+vec([cos(a)*r, sin(a)*r, z])*radius
    p.stem(centre-forward*.31, centre+forward*.31, .092, dark, 10, .086, True)
    for i in range(18):
        if broken and i in (0, 1, 2, 6, 7):
            continue
        a, b = i*tau/18, (i+1)*tau/18
        for z in (-.17, .17):
            beam(p, point(a, z), point(b, z), .045, .059, oak*p.rng.uniform(.7, 1.31))
            if i%2 == 0:
                beam(p, centre+forward*z*radius, point(a, z), .037, .046, bark)
        beam(p, point(a, -.21), point(a, .21), .057, .121, dark*1.71)
        if not broken:
            base = point(a, .004, .978)
            turned(p, base, unit(point(a+tau/4, 0)-centre),
                   [(0, .034), (.047, .072), (.129, .064), (.136, .047), (.069, .038)], clay, 7)


def palm(p, foot, h):
    bend = radial(p.rng.uniform(0, tau))
    path = [foot+h*(up*t+bend*.126*t*t) for t in np.linspace(0, 1, 6)]
    branch(p, path, np.array([.078, .064, .052, .049, .053, .076])*h, oak, 7)
    for i in range(11):
        d = radial(i*2.4)
        top = path[-1]
        tip = top+h*(d*(.383-.117*cos(i))+.103*up*sin(i))
        mid = (top+tip)*.5+up*h*(.177+.079*cos(i))
        p.stem(top, mid, .019, moss, 3, .011)
        p.stem(mid, tip, .011, heath, 3, .004)
        for j in range(9):
            t = j/9
            a = (1-t)**2*top+2*(1-t)*t*mid+t*t*tip
            for sign in (-1, 1):
                end = a+h*(d*.146+np.cross(up, d)*sign*(.095-.051*t)-up*(.083+.103*t))
                blade(p, a, end, .019*h, (heath if i%3 else rush)*p.rng.uniform(.54, 1.41))
        if i%2:
            p.tuft(top+d*.092-up*.102, [.056, .126, .05], rust*.89, 6, 3)


def melon(p, pos, length):
    prev = pos
    for i in range(10):
        d = radial(i*2.4)
        q = pos+vec([length*(i/9-.5), .069+.026*sin(i), .065*cos(i*1.26)])
        if i:
            p.stem(prev, q, .012, moss, 4)
        for j in range(3):
            end = q+radial(i*2.4+j*.79)*.141+up*p.rng.uniform(-.041, .115)
            blade(p, q, end, .063, moss*p.rng.uniform(.44, 1.48))
        if i in (2, 6, 9):
            scale = p.rng.uniform(.63, 1.07)
            fruit = q+d*.123+up*(scale-.82)*.09
            p.tuft(fruit, vec([.118, .107, .101])*scale, rush*p.rng.uniform(.59, 1.18), 9, 5, .029)
            for k in range(7):
                edge = radial(k*tau/7)
                p.stem(fruit+edge*.11*scale, fruit+(edge*.081+up*.077)*scale, .008, heath, 4, .005)
        prev = q


def desert_tower(p, x, z, h, wind=False):
    for i in range(6):
        w = .642-.034*i
        block(p, x, h*i/6, z, w, h/6, w, sand*p.rng.uniform(.78, 1.14), 0, -.021)
        if i in (1, 4):
            for j in range(4):
                p.stem((x-.19+j*.127, h*i/6, z), (x-.19+j*.127, h*i/6, z+w*.69), .023, dark, 5, cap=True)
    block(p, x, h, z, .519, .087, .519, lime)
    if wind:
        p.box(x, h+.085, z, .367, .396, .367, dark*.39)
        for sign in (-1, 1):
            for t in (-.194, 0, .194):
                p.box(x+t, h+.087, z+sign*.199, .053, .415, .078, lime)
                p.box(x+sign*.199, h+.087, z+t, .078, .415, .053, lime)
        block(p, x, h+.487, z, .545, .079, .545, sand)
    else:
        for i in range(8):
            d = radial(i*tau/8)
            block(p, x+.217*d[0], h+.074, z+.217*d[2], .095, .163, .111, sand, -i*tau/8)
        for sign in (-1, 1):
            for j in range(3):
                p.box(x+sign*.219, h*(.63+j*.104), z+.262, .031, .095, .028, dark)
