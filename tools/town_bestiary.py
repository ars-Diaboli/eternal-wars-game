"""Bestiary town screen, in metres above the marker with +Z toward the visitor.

2560×1440 town shot. Hall 9.6 × 12 × 7.6 m (~228 × 285 px) inside the
separate Shell Wall, totem 5.6 × 15.5 × 5.6 m (~145 × 404 px).
Aim for 10k triangles per interactive plot, 20k ceiling each.
"""
from math import cos, sin, tau

import numpy as np

from site_architecture import bone, drum, horn, lantern, shadow, shell, swamp, taper
from site_art import finish, m, pick, rand
from site_gothic import creeper
from site_groves import tuft
from site_town_bestiary import bestiary_totem


_BLOCK = ("c0b894", "979675", "a7a580", "999476", "a8af90")
_MOSS = ("666f38", "6e7943", "596136", "7d8647")
_REEDS = ("b38b51", "c29557", "ae8848", "957347", "977446", "937043")


def _column(x, z, h, r):
    taper((x, .08, z), (x, h, z), r, r*.82, pick(_BLOCK), 10)
    for y, size in ((.046, 1.372), (.521, 1.147), (h*.81, 1.018), (h-.136, 1.21)):
        drum(x, z, y, .181, r*size, pick(_BLOCK), 10)
    m.box(x, h, z, 2.64*r, .158, 2.64*r, pick(_BLOCK), .024)


def _moss(x, y, z, r):
    with finish("Earth"):
        m.rubble(x, y-.102, z, r, r*.612, pick(_MOSS))
    tuft(x, y, z, r*1.08, _MOSS, 5)
    creeper(x, y, z+r*.536, r*rand(1.34, 3.42))


def _longhouse(level):
    """Split reed bundles hang below the eaves of a bowed ridgepole."""
    m.box(0, 4.197, -.396, 7.868, 3.462, 4.007, "533e2d")
    rise = (1.76, 2.267, 2.79, 3.073)[level-1]
    for side in (-1, 1):
        def slope(u, v, lift=0):
            return (u*4.589, 7.421+rise*(1-v)**1.39+.464*u**4+lift, -.326+side*v*3.108)

        for i in range(24):
            a, b = i/12-1, (i+1)/12-1
            for j in range(5):
                p, q = j/5, (j+1)/5
                lift = rand(.084, .214)
                u, v = slope(a, q, lift), slope(b, q, lift)
                m.face([slope(a, p), u, v, slope(b, p)][::side], pick(_REEDS))
                m.face([u, slope(a, q), slope(b, q), v][::side], "694727")
            for j in range(3):
                p, q = a+j/36, a+(j+1)/36
                m.face([slope(p, 1, .162), slope((p+q)/2, 1, rand(-.496, -.114)),
                        slope(q, 1, .172)][::side], pick(_REEDS))
            if side > 0:
                m.rod(slope(a, 0), slope(b, 0), .162, m.post, 7)
            if i%4 == 0:
                for j in range(4):
                    m.rod(slope(a, j/4, .154), slope(a, (j+1)/4, .154), .091, m.post, 5)
        for s in (-1, 1):
            for i in range(5):
                a, b = slope(s, i/5), slope(s, (i+1)/5)
                m.face([a, (4.589*s, 7.269, -.326), b][::-side*s], m.bark)
                m.rod(a, b, .102, m.post, 6)
            x, y, z = slope(s, .136)
            m.rod((x, y, z), (x, 8.66+rise, -.326-side*.597), .133, m.timber, 7)
        # Deep shutters and diagonal bracing on the exposed gable walls.
        for i in range(3):
            x, z = 3.989*side, -.381+(i-1)*1.246
            m.box(x, 5.213, z, .147, 1.607, 1.052, shadow)
            with finish("Glow"):
                m.box(x+.082*side, 5.347, z, .061, 1.326, .783, "b67c38")
            for h in (5.217, 5.823, 6.29, 6.797):
                m.box(x+.134*side, h, z, .203, .159, 1.051, m.post)
            m.beam((x+.101*side, 4.152, z-.617), (x+.481*side, 7.717, z-.617), .177, m.timber)
            m.beam((x+.192*side, 6.161, z-.617), (x+.488*side, 7.716, z+.441), .119, m.timber)
        m.box(4.244*side, 7.367, -.353, .285, .241, 4.817, m.post)
    # Three shutters either side of the door, behind a rail of wet poles.
    for s in (-1, 1):
        for i in range(3):
            x = s*(1.863+i*.811)
            m.box(x, 5.361, 1.641, .59, 1.261, .119, shadow)
            with finish("Glow"):
                m.box(x, 5.397, 1.704, .483, 1.148, .061, "efaa5d")
            m.box(x, 5.31, 1.763, .107, 1.35, .117, m.post)
            m.rod((x, 4.047, 2.424), (x+.083, 7.721, 2.208), .123, m.post, 7)
            m.rod((x, 6.51, 2.294), (x+s*.74, 7.411, 2.178), .091, m.timber, 5)
        for y in (4.58, 5.167):
            m.beam((1.32*s, y, 2.436), (4.221*s, y, 2.436), .133, m.timber)
        shell(3.144*s, 4.982, 2.583, .641)
    # The portico is framed by unearthed ribs. The full wall is its own plot.
    m.box(0, 4.047, 1.853, 2.206, 3.389, .657, shadow)
    for j in range(9):
        m.box((j-4)*.211, 4.137, 2.216, .202, 2.827, .103, pick((m.bark, m.post, m.char)))
    for s in (-1, 1):
        for y in (4.846, 6.367):
            m.beam((s*.128, y, 2.274), (s*1.022, y, 2.274), .105, m.iron)
        horn(s*1.163, 4.116, 2.672, s, 1.823, bone)
        taper((1.627*s, 5.643, 2.634), (1.191*s, 7.784, 2.729), .243, .184, bone, 9)
        taper((1.191*s, 7.762, 2.729), (-.55*s, 9.723, 2.731), .213, .067, bone, 9)
        lantern(s*1.262, 5.811, 2.873, .221, "fbc170")
        for i in range(5):
            x = s*(.091+i*.182)
            taper((x, 7.82-x*x*.21, 2.789), (x, 7.52-x*x*.31, 2.814), .072, .023, bone, 5)
    m.beam((-1.117, 7.673, 2.769), (1.117, 7.673, 2.769), .147, m.post)


def hall(level=1):
    # The stone lower court admits the visitor under the older ruin.
    m.box(0, 0, -.711, 7.702, 4.04, 4.758, swamp.foot)
    m.box(0, 3.737, -.156, 9.246, .358, 6.549, swamp.wall)
    m.box(0, 4.042, -.153, 9.421, .181, 6.651, swamp.trim)
    for j in range(6):
        x = -4.149+1.66*j
        _column(x, 2.756, 2.576, .309)
        if j:
            m.arch(x-.83, 2.603, 2.758, .826, 9, _BLOCK, .312)
            m.box(x-.83, .167, 1.741, 1.07, 2.701, .191, shadow)
            if j != 3:
                lantern(x-.83, 1.64, 1.968, .203, swamp.light)
        if j != 2:
            _moss(x, 3.993, 3.059, .437)
        for s in (-1, 1):
            if j < 4:
                _column(4.139*s, 1.264-1.446*j, 3.648, .288)
    for i in range(5):
        m.box(0, .132*i, 3.501-.338*i, 2.317-i*.218, .156, .426, pick(_BLOCK), .012)
    _longhouse(level)


def totem():
    """Keep the same coiled carving as the exterior. Add a court and offering strings."""
    start = len(m.faces)
    bestiary_totem()
    # Re-seat only this carving. Keep its continuous coils, throat folds and paired fangs.
    for i in range(start, len(m.faces)):
        poly, tint, pigment = m.faces[i]
        points = (np.asarray(poly)+(.199, -.051, .511))*(3.073, 3.661, 3.073)
        m.faces[i] = (points+(.0, .142, .0), tint, pigment)
    drum(0, 0, 0, .227, 2.714, swamp.foot, 16)
    for i in range(14):
        a = i*tau/14
        x, z = 2.422*sin(a), 2.422*cos(a)
        _column(x, z, 1.967, .177)
        if i%2 == 0:
            _moss(x*.911, 2.994, z*.911, .315)
        if i in (1, 13):
            lantern(x, 2.968, z, .271, swamp.light)
    # Two cords of scallop offerings. Fluting converges toward the knot.
    for s in (-1, 1):
        for i in range(7):
            u = .173+i*.19
            x, y, z = s*sin(u)*1.797, 4.383-.689*cos(u), 1.844*cos(u)
            if i:
                m.rod(last, (x, y, z), .051, m.post, 5)
            last = (x, y, z)
            h = y-rand(.19, .47)
            m.rod(last, (x, h, z), .038, m.oak, 5)
            for j in range(8):
                def edge(k):
                    a = k*.184-.736
                    return x+.318*sin(a), h-.37*cos(a), z+.042*(k%2)
                m.face([(x, h, z), edge(j), edge(j+1)], pick((bone, "c8976e", "dbad84")))


BUILDINGS = {"town-hall": hall, "war-lodge": totem}
