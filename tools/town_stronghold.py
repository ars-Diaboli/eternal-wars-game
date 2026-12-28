"""Stronghold town screen, in metres, +Y up, +Z to the approach.

2560×1440 town shot. Lodge 12.5×16×10.4 m, centred 1.4 m forward
(~315×400 px). Arena 12.5×3.4×13 m centred .25 m back (~315×160 px).
Aim for 10k triangles per plot, cap 20k. The fort owns the outer stockade.
"""
from math import cos, sin, tau

import numpy as np

from site_architecture import bone, drum, lantern, shadow, taper
from site_art import finish, m
from site_town_stronghold import stronghold_hide


LOGS = (m.bark, m.post, "694938", "896047", "624338")
SKINS = ("9a613e", "b67b50", "784b38", "a7734b", "8f5c43")


def trophy(size):
    """Deep cheek hollows and iron-bound horns mounted on a lashed trestle."""
    first = len(m.faces)
    m.strip((0, 9.18, 4.93), (0, 13.97, 3.42), bone,
            [(0, .54), (.24, .69), (.45, .96), (.65, 1.66), (.86, 1.53), (1, .77)],
            14, rough=.023, aspect=.84)
    for s in (-1, 1):
        # A sunken orbit looking outward beneath the brow.
        def socket(j, radius, depth):
            u, v = radius*cos(j*tau/14), radius*sin(j*tau/14)
            return s*(1.09+u), 12.26+.84*v+.28*u, depth-.36*u-.25*v

        rim = [(.76, 5.12), (.57, 5.54), (.41, 5.23)]
        for j in range(14):
            for k, colour in enumerate((bone, "97754e")):
                m.face([socket(j, *rim[k]), socket(j+1, *rim[k]),
                        socket(j+1, *rim[k+1]), socket(j, *rim[k+1])][::s], colour)
            m.face([socket(j, *rim[2]), socket(j+1, *rim[2]), socket(0, 0, 5.2)][::s], shadow)
        taper((s*.2, 12.7, 5.35), (s*1.66, 13.05, 4.74), .22, .15, bone, 8)
        taper((s*1.39, 12, 4.91), (s*.59, 10.37, 5.32), .36, .12, "d7bc91")
        taper((s*.16, 9.4, 5.47), (s*.29, 10.42, 5.45), .16, .055, shadow)
        for i in range(4):
            x = s*(.08+i*.137)
            taper((x, 9.46, 5.17), (x, 8.86+m.rand(-.13, .14), 5.24), .115, .052, bone)

        # Both horns curve up and slightly in. The outer ridges narrow towards the tips.
        def sweep(t):
            a = 2.45*t-.26
            return (s*(1.93+3.08*sin(a)+1.2*t), 12.72+1.86*(1-cos(a)), 3.87+t*t)

        for j in range(15):
            a, b = sweep(j/15), sweep((j+1)/15)
            r = .69-.044*j
            m.strip(a, b, "ddc499" if j < 11 else "b59873",
                    [(-.12, r*1.03), (.14, r*1.06), (1.1, r-.045)], 10)
            if j in (2, 3, 8):
                with finish("Alloy"):
                    m.strip(a, b, "86613d", [(.08, r*1.1), (.78, r*1.06)], 10)
    if size != 1:
        # A smaller kill first hangs low over the doorway. Grow the entire
        # armature about its foot on the ridge, keeping the tines in proportion.
        for i in range(first, len(m.faces)):
            poly, tint, pigment = m.faces[i]
            foot = (0, 9.02, 4.31)
            m.faces[i] = foot+(np.asarray(poly)-foot)*size, tint, pigment


def hall(level=1):
    size = (.43, .67, .84, 1)[level-1]
    # Split-log walls on a raised floor. A dark vestibule behind the two open leaves.
    m.box(0, 0, .47, 9.85, 5.56, 6.63, "493327")
    for j in range(13):
        y = .2+j*.428
        for s in (-1, 1):
            c = m.pick(LOGS)
            m.rod((4.92*s, y, -3.1), (4.92*s, y, 4.03), .24, c, 7)
            m.rod((1.41*s, y, 3.82), (5.21*s, y, 3.82), .241, c, 7)
        m.rod((-5.1, y, -2.91), (5.11, y, -2.91), .23, m.pick(LOGS), 7)
    for j in range(9):
        m.box(0, 0, 6.36-j*.299, 3.43, (j+1)*.178, .304, m.pick((m.timber, m.post)))
    m.box(0, 1.58, 3.82, 2.9, 3.93, .12, shadow)
    for s in (-1, 1):
        for j in range(4):
            m.box(s*(1.36-.106*j), 1.61, 4+.225*j, .156, 3.81, .251, m.timber)
        for h in (2.12, 4.68):
            m.beam((1.29*s, h, 3.93), (.9*s, h, 4.81), .108, m.iron)
        for x in (1.56, 4.77):
            m.rod((s*x, 0, 4.23), (s*x, 6.1, 4.14), .24, m.bark)
        m.box(s*3.23, 3.52, 4.05, 1.65, 1.21, .16, shadow)
        with finish("Glow"):
            for j in range(4):
                m.box(s*(2.71+j*.343), 3.64, 4.14, .26, .95, .042, "eba34e")
        stronghold_hide(s*4.77, 5.66, 4.61, 1.17, 3.6, "993f27")
        lantern(s*1.71, 3.68, 4.56, .26, "ffa24f")
        m.barrel(3.21*s, 4.74, .52, 0)
        m.barrel(2.57*s, 5.43, .36, 0)

    # Hide roof, sagging between spars, with open triangular vents above the lintel.
    for z, facing in ((3.91, 1), (-2.98, -1)):
        m.face([(-5.44, 5.49, z), (5.44, 5.49, z), (0, 9.1, z)][::facing], "4a3027")
        m.rod((-5.81, 5.45, z), (5.81, 5.45, z), .33, m.post)
        for j in range(-9, 10):
            x = .5*j
            m.rod((x, 5.59, z+.12*facing), (x, 9.04-.62*abs(x), z+.12*facing),
                  .21, m.pick(LOGS), 6)
    for s in (-1, 1):
        for j in range(8):
            def roof(u, t):
                return (s*(.07+5.73*t), 9.17-3.68*t-.35*sin(t*3.14)-.171*sin(u*3.14),
                        -3.5+(j+u)*1.047)

            for k in range(3):
                a, b = k/3, (k+1)/3
                m.rod(roof(0, a), roof(0, b), .125, m.post, 6)
                c = m.pick(SKINS)
                for l in range(4):
                    u, v = l*.25, (l+1)*.25
                    m.face([roof(u, a), roof(v, a), roof(v, b), roof(u, b)][::s], c)
                m.rod(roof(0, b), roof(1, b), .066, m.oak, 5)
        for j in range(5):
            z = -3.26+j*1.94
            m.rod((5.64*s, 0, z), (5.71*s, 5.88, z), .17, m.pick(LOGS), 7)
            m.rod((5.65*s, 2.04, z), (5.67*s, 5.57, z-1.57 if j else z+1.57), .13, m.bark, 6)
        # Raised hide shutters on the flanks, with firelight behind the slats.
        for z in (-1.75, .19, 2.13):
            m.box(5.156*s, 2.61, z, .13, 1.21, 1.28, shadow)
            with finish("Glow"):
                for j in (-1, 0, 1):
                    m.box(5.221*s, 2.73, z+j*.354, .047, .99, .249, "ca864b")
            m.beam((s*5.13, 3.96, z), (s*5.89, 3.57, z), .114, m.post, 13)
            m.box(5.24*s, 2.47, z, .36, .14, 1.53, m.post)
        height = 9.02+6.24*size
        m.rod((4.27*s, 0, 4.61), (1.13*s*size, height, 4.31-.84*size), .236, m.post)
        m.rod((4.63*s, 0, -2.73), (1.39*s*size, 9.02+5.17*size, 4.31-.76*size), .201, m.bark)
        for h in (5.76, 9.04+.65*size, 9.02+5.41*size):
            for dy in (-.11, 0, .11):
                drum((4.27-(4.27-1.13*size)*h/height)*s, 4.61-(.3+.84*size)*h/height,
                     h+dy, .108, .309, m.plank, 7)
        m.rod((1.44*s*size, 9.02+5.6*size, 4.31-.77*size), (5.85*s, .03, -.68), .046, m.oak, 5)
    m.rod((0, 9.09, -3.51), (0, 9.09, 5.09), .251, m.bark)
    for y, w, z in ((9.02+5.39*size, 2.47*size, 4.31-.8*size),
                    (9.02+.65*size, 1.1+2.66*size, 4.31-.46*size)):
        m.rod((-w, y, z), (w, y, z), .19, m.bark)
    trophy(size)


def ring():
    """Scuffed sand, split stakes, an open approach and stepped seating at the back."""
    with finish("Earth"):
        drum(0, -.25, 0, .15, 5.72, "ab805a", 16)
        drum(0, -.25, .143, .024, 3.68, "c59768", 16)
        for j in range(56):
            t, r = m.rand(0, tau), m.rand(.74, 3.83)
            m.rubble(sin(t)*r, .138, cos(t)*r-.25, m.rand(.09, .27), .055,
                     m.pick(("a47d59", "c39a71", "a67952")), .53)

    def at(j, r, h):
        a = j*tau/48
        return r*sin(a), h, r*cos(a)-.25

    # A sagging awning over the west benches, lashed to the inward posts.
    for j in range(26, 35, 2):
        for r, h in ((5.19, 3.32), (3.74, 2.77)):
            m.rod(at(j, r, .13), at(j, r, h+.2), .096, m.post, 6)
        m.rod(at(j, 5.19, 3.32), at(j, 3.74, 2.77), .09, m.oak, 6)
        if j != 26:
            for i in (0, 1):
                a = j-2+i
                p = [at(a, 5.19, 3.32-i*.19), at(a, 3.74, 2.77-i*.19),
                     at(a+1, 3.74, 2.58+i*.19), at(a+1, 5.19, 3.13+i*.19)]
                m.face(p, "b5753a")
                m.face(p[::-1], "734127")

    for i in range(2, 47):
        h = m.rand(1.39, 2.39)-.53*cos(i*tau/48)
        if i in (2, 46, 17, 31):
            h = 3.31
        taper(at(i, 5.19, 0), at(i, 5.64, .81*h), .177, .136, m.pick(LOGS))
        taper(at(i, 5.64, .81*h), at(i, 5.76, h), .133, .014, m.timber)
        if i < 46:
            for y in (.45, .91):
                m.rod(at(i, 5.34, y), at(i+1, 5.34, y), .092, m.post, 5)
        if i%3 == 0:
            m.rod(at(i, 6.03, .038), at(i, 5.39, min(1.76, h*.76)), .136, m.timber, 5)
        if 12 <= i < 36:
            for k in range(3):
                r, y = 3.98+.464*k, .49+.426*k
                m.beam(at(i, r, y), at(i+1, r, y), .171, m.pick(LOGS), 2.72)
            if i%2 == 0:
                m.rod(at(i, 3.73, .15), at(i, 5.24, 1.55), .109, m.bark)
    for s in (-1, 1):
        x, _, z = at(2*s, 5.63, 0)
        m.rod((x, 2.92, z), (x+s*1.49, 2.92, z-.32), .08, m.bark, 6)
        stronghold_hide(x+s*.66, 2.9, z-.094, 1.13, 1.76, "a04325")
        x, _, z = at(17*s, 5.62, 0)
        m.rod((x, 2.91, z-.16), (x, 2.91, z+.32), .081, m.post, 5)
        stronghold_hide(x, 2.91, z+.26, 1.26, 1.7, "9a3e21")


BUILDINGS = {"town-hall": hall, "proving-ring": ring}
