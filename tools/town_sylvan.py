"""Sylvan's high court and Elder Grove. Town camera, 2560×1440, +Z approach.

Fit the court to 17.6 × 16.9 × 7.6 m (~420 × 403 px), clear of the fort,
and the grove to 16.3 × 26.2 × 12.9 m (~430 × 680 px). Aim at 10k triangles
per interactive building with a hard limit of 20k each.
"""
from math import cos, sin, tau

import numpy as np

from site_architecture import drum, lancet, lantern, sylvan, taper
from site_art import finish, m, pick, rand
from site_groves import limb, spray, tuft


_BARK = ("625344", "56483e", "706453", "766756", "463f36", "584c40")
_MOSS = ("515e38", "5a6740", "727847", "434f32")
_CROWN = ("6d793f", "526333", "7c8042", "8b8b4d", "425735", "547044")
_SLATE = ("35494c", "4f6364", "485e61", "3e545c", "4e5e5d")
_HEWN = ("a39272", "b19d80", "8c785a", "917c62")


def _bough(nodes, n=6):
    with finish("Timber"):
        limb(nodes, pick(_BARK), n)


def _pennant(x, y, z, length):
    """Split bark stave on ivory linen, with the tip clear of the root."""
    w = .186*length
    m.rod((x-w*1.3, y, z), (x+w*1.3, y, z), .088, m.timber, 6)

    def cloth(u, t):
        return (x+w*(u+.19*t*t), y-length*(t-.21*abs(u)*t**3),
                z+.098*sin(7*t+1.6*u)+.07*t)

    for i in range(6):
        a, b = i/6, (i+1)/6
        for side in (-1, 1):
            m.face([cloth(0, a), cloth(0, b), cloth(side, b), cloth(side, a)][::side],
                   "dfd7af" if side > 0 else "cac6a6")
    for side in (-1, 1):
        for i in range(3):
            t = .16+.133*i
            m.beam((x, y-length*(t+.14), z+.165),
                   (x+side*w*.58, y-length*t, z+.165), .067, "43604d")
    m.beam((x, y-length*.19, z+.165), (x, y-length*.75, z+.165), .08, "43604d")


def _gallery(x, y, z, width, height, bays):
    """Tree tracery in front of recessed amber lancets."""
    span = width/bays
    m.box(x, y, z-.91, width, height, 1.24, "584839")
    for i in range(bays):
        u = x-width/2+(i+.5)*span
        lancet(u, y+.21, z-.286, span*.84, height*.81, "d99b50")
        m.box(u, y+.11, z-.245, .093, height*.71, .1, m.char)
        for s in (-1, 1):
            a = u+s*span*.5
            if s == -1 or i == bays-1:
                m.box(a, y, z, .161, height, .201, pick(_HEWN))
            m.beam((a, y+height*.48, z), (a-s*.128*span, y+height*.786, z), .142, m.timber)
            m.beam((a-s*.128*span, y+height*.786, z), (u, y+height, z), .135, pick(_HEWN))
            m.beam((a, y+.053, z), (u, y+.723, z), .097, pick(_HEWN))
    for h in (0, .731, height):
        m.box(x, y+h, z, width+.33, .131 if h else .238, .376, pick(_HEWN))


def _roof(x, y, z, width, depth, rise, across):
    """Slate courses with lifted tips. The choir roof crosses the nave."""
    for side in (-1, 1):
        def slope(u, v, lift=0):
            a = u*width*.5
            b = side*depth*.5*v
            h = y+rise*(1-v)**1.43+.58*u**4+lift
            return (x+a, h, z+b) if across else (x+b, h, z+a)

        order = side if across else -side
        for j in range(7):
            v, w = j/7, (j+1)/7
            for i in range(14):
                a, b = i/7-1, (i+1)/7-1
                p, q = slope(a, w, .102), slope(b, w, .102)
                m.face([slope(a, v), p, q, slope(b, v)][::order], pick(_SLATE))
                m.face([p, slope(a, w), slope(b, w), q][::order], sylvan.foot)
                if j == 0 and side == 1:
                    m.beam(slope(a, 0), slope(b, 0), .229, m.timber)
        for end in (-1, 1):
            for j in range(7):
                a, b = j/7, (j+1)/7
                m.beam(slope(end, a), slope(end, b), .206, pick(_HEWN))
                foot = (x, y-.51, z+end*width*.5) if not across else (x+end*width*.5, y-.51, z)
                m.face([slope(end, a), foot, slope(end, b)][::-order*end], "564a40")
            if side == 1:
                u, h, v = slope(end, 0)
                taper((u, h, v), (u, h+1.15, v), .13, .013, sylvan.trim)


def _tower(x, z, level):
    """A pair of galleries held by living roots under a high flared spire."""
    trunk = [(x, 0, z, 1.84), (x-.26, 2.2, z+.25, 1.46),
             (x+.2, level*.73, z, 1.12), (x, level, z, .94)]
    _bough(trunk, 12)
    drum(x, z, level, 2.51, 1.194, m.char, 10)
    drum(x, z, level-.18, .252, 1.94, m.post, 10)
    for i in range(10):
        a, b = i*tau/10, (i+1)*tau/10
        c, s = sin(a), cos(a)
        u, v = x+1.807*c, z+1.807*s
        _bough([(x+2.56*c, .03, z+2.53*s, .22),
                (x+1.72*c-.26, 1.94, z+1.73*s, .408),
                (x+1.1*c+.2, .61*level, z+1.13*s, .23),
                (u, level, v, .103)])
        m.rod((u, level, v), (u, level+2.623, v), .104, pick(_HEWN), 6)
        m.beam((u, level+.72, v), (x+1.807*sin(b), level+.72, z+1.807*cos(b)),
               .107, m.timber)
        lancet(x+1.199*c, level+.24, z+1.199*s, .702, 1.85, "ffb25b", a)
    top = level+2.45
    for j in range(7):
        a, b = j/7, (j+1)/7
        taper((x, top+3.41*a, z), (x, top+3.41*b, z),
              .13+2.23*(1-a)**1.65, .072+2.16*(1-b)**1.65, pick(_SLATE), 12)
    taper((x, top+3.38, z), (x, top+4.38, z), .135, .016, sylvan.trim)
    _pennant(x, level-.224, z+1.917, 3.65)


def _cradle(x, z, y, side):
    """Living branches hook underneath the eaves and support a hanging side lamp."""
    for dz in (-1.64, 1.64):
        wrist = (x+2.318*side, y-1.397, z+.617*dz)
        _bough([(x+1.013*side, y-4.994, z+.159*dz, .371),
                (x+1.266*side, y-3.116, z+.33*dz, .263), (*wrist, .214),
                (x+2.456*side, y+.22, z+.683*dz, .123),
                (x+1.944*side, y+2.843, z+.667*dz, .084)], 7)
        spray(np.array(wrist), (0 if side>0 else tau/2)+.32*dz, .689, .554, _MOSS, 6)
    m.rod((x+2.309*side, y-1.311, z-1.018), (x+2.309*side, y-1.311, z+1.018), .172, m.timber, 7)
    m.rod((x+2.309*side, y-1.269, z), (x+2.309*side, y-2.267, z), .055, m.iron, 5)
    lantern(x+2.309*side, y-2.82, z, .313, "ffb95a")


def hall(level=1):
    # The fort is two metres west of the hall marker.
    x = -1.63
    m.box(x, 0, -.74, 12.12, 8.67, 4.77, m.char)
    for s in (-1, 1):
        # The western trunk grows first. The east galleries follow the crown in stages.
        height = (8.168, 9.486, 9.991, 9.991) if s < 0 else (5.337, 6.72, 7.673, 9.63)
        _tower(x+s*5.877, -.84, height[level-1])
        _cradle(x+s*5.877, -.84, height[level-1], s)
        for j in range(2):
            _gallery(x+s*3.411, .497+4.12*j, 2.11, 3.176, 4.09, 2)
    _roof(x, 8.424, -.519, 12.076, 6.05, 2.44, True)
    _roof(x, 10.186, .312, 5.79, 5.933, 3.806, False)
    m.box(x, 0, .176, 4.969, 10.51, 5.37, "574734")
    _gallery(x, 6.609, 3.187, 4.881, 3.948, 3)
    for i in range(5):
        m.box(x, i*.171, 3.581-i*.164, 4.13-.19*i, .202, .364, pick(m.granite))
    # Paired leaves of the portal under a pointed arch.
    for j in range(-5, 6):
        u = j*.294
        m.box(x+u, .77, 2.94, .289, 5.387-1.11*abs(u), .234, pick(_BARK))
    for s in (-1, 1):
        u = x+1.709*s
        _bough([(u+s*.401, .013, 3.076, .454), (u, 2.24, 3.133, .298),
                (u, 4.491, 3.1, .294), (u-.447*s, 5.326, 3.159, .193),
                (x, 6.336, 3.109, .112)])
        for j in range(3):
            m.beam((x, 1.091+j*1.28, 3.088), (x+s*1.511, 2.213+j*1.28, 3.088),
                   .113, m.timber)
        lantern(x+2.188*s, 3.816, 3.23, .269, sylvan.light)
    lancet(x, 10.761, 3.213, 1.915, 3.073, "efb462")
    m.box(x, 10.733, 3.276, .116, 3.033, .123, m.post)
    for s in (-1, 1):
        for i in range(3):
            y = 11.111+.533*i
            m.beam((x, y, 3.288), (x+.699*s, y+.581, 3.288), .103, m.timber)
        m.beam((x+1.241*s, 10.722, 3.301), (x+1.241*s, 12.528, 3.301), .153, m.timber)
        m.beam((x+1.241*s, 12.528, 3.301), (x, 13.972, 3.301), .133, pick(_HEWN))
        for j in range(3):
            m.beam((x, 1.302+j*1.28, 3.147), (x+s*.716, 2.742+j*1.28, 3.147),
                   .094, pick(_HEWN))
    m.beam((x, .823, 3.148), (x, 6.247, 3.148), .114, m.post)


def _crown(origin, radius):
    with finish("Leaf"):
        m.stone(*origin, radius*.82, radius*.794, pick(_MOSS), n=7)
    for i in range(8):
        t = i*2.4
        start = np.array(origin)+radius*np.array([.419*cos(t), .34, .391*sin(t)])
        spray(start, t, radius*rand(.55, 1.04), radius*rand(-.389, .721), _CROWN, 6)


def _fork(a, b, r, depth):
    """Broken twigs lean away from the crown. Grow shorter side shoots at each bend."""
    along = b-a
    cross = np.array([-along[1], along[0], along[2]*.36])
    middle = a+along*.53+cross*rand(-.261, .269)
    _bough([(*a, r), (*middle, r*.669), (*b, r*.397)], 5 if depth else 4)
    if depth:
        sign = pick((-1, 1))
        for i, origin in enumerate((middle, b)):
            end = origin+along*rand(.18, .56)+sign*cross*rand(.129, .483)
            end += np.array([-.031, rand(-.237, .341), rand(-.415, .405)])
            end = np.clip(end, (-6.77, 12.6, -4.7), (1.84, 26.066, 4.7))
            if np.linalg.norm(end-origin) > .21:
                _fork(origin, end, r*(.429 if i else .39), depth-1)
            sign *= -1


def _curved(nodes):
    """Round the broken grain into the next part of the trunk."""
    path = np.asarray(nodes)
    result = []
    for i, (a, b) in enumerate(zip(path, path[1:])):
        prev, after = path[max(i-1, 0)], path[min(i+2, len(path)-1)]
        result.extend((a, (9*(a+b)-prev-after)/16))
    result.append(path[-1])
    return result


def grove():
    # The authored picking volumes put the live crown on the east side.
    trunk = [(0, 0, 0, 3), (-.47, 3, -.3, 2.59), (.46, 7.02, .2, 2.203),
             (.18, 11.84, 0, 1.851), (-.66, 14.7, .14, 1.346),
             (.112, 17.3, -.42, 1.12), (1.33, 20.5, 0, .762), (.52, 23.63, -.863, .312)]
    _bough(_curved(trunk), 16)
    for i in range(11):
        t = i*tau/11
        path = [(3.38*cos(t), 0, 3.32*sin(t), .32)]
        for j, (x, h, z, r) in enumerate(trunk):
            angle = t+.228*j+.147*cos(4.6*j+i)
            path.append((x+.93*r*cos(angle), h+.86, z+.95*r*sin(angle), rand(.155,.245)*r))
        _bough(_curved(path), 5)
        tuft(3.018*cos(t), .737, 3.018*sin(t), .861, _MOSS, 5)
    for i in range(13):
        t = (i-6)*.223
        u, v = 6.924*cos(t), 4.144*sin(t)
        y = 18.279+((i*3)%7)*.81
        start = trunk[4+i%3][:3]
        elbow = .51*u+.31, y-1.522, .468*v-.592
        tip = u+.47*sin(i), y-.508, v
        _bough([(*start, .73), (*elbow, .429), (*tip, .252),
                (u+.53, y+.17, v+.16, .088)], 7)
        _crown(tip, 1.464)
        _crown((elbow[0], y-.664, elbow[2]), 1.561)
    for x, y, z in ((1.021, 23.191, -.941), (2.177, 22.196, .162), (.657, 22.163, .92)):
        _crown((x, y, z), 1.772)
    # One low broken limb and a wind-cut fan of bare wood above it.
    for joint, point, tip in (
        (3, (-2.016, 14.173, 1.172), (-4.221, 15.836, 2.541)),
        (4, (-2.536, 16.175, -.311), (-5.146, 17.02, -.168)),
        (4, (-1.474, 17.094, -1.172), (-1.869, 20.013, -2.202)),
        (5, (-1.954, 18.886, 1.651), (-4.337, 21.039, .715)),
        (5, (-1.492, 19.644, -.183), (-1.95, 22.426, -.614)),
        (6, (-.172, 21.481, -1.464), (-2.113, 23.241, -2.623)),
    ):
        start = trunk[joint][:3]
        a, b = np.array(point), np.array(tip)
        _bough([(*start, .737), (*a, .382), (*(a+.186*(b-a)), .273)], 7)
        _fork(a, b, .341, 3)
    for s in (-1, 1):
        # The old tree is shored with paired spars and their iron lashings.
        for z in (1.112, 1.748):
            a, b = (s*6.452, 0, z), (s*1.181, 11.994, z)
            m.beam(a, b, .536, m.post)
            m.beam((s*4.116, 5.334, z), (s*1.261, 8.61, z), .281, m.timber)
            for t in (.112, .459, .864):
                p, q = np.array(a), np.array(b)
                with finish("Alloy"):
                    m.beam(p+t*(q-p), p+(t+.022)*(q-p), .621, m.iron)
        m.beam((s*.519, 12.616, .691), (s*2.838, 12.616, 2.387), .174, m.timber)
        _pennant(s*2.754, 12.563, 2.382, 3.544)
        m.rod((s*2.834, 6.663, 1.828), (s*2.834, 8.049, 1.828), .054, m.iron, 5)
        lantern(s*2.834, 6.142, 1.828, .292, "a4db9e")
    # Garlands hang from the living side only, below the dense crown.
    for i, (x, y, z) in enumerate(((3.72, 16.91, -1.53), (5.014, 17.687, .649),
                                   (3.284, 18.115, 2.084), (1.873, 16.77, 2.774))):
        tail = 4.12+.667*i
        start = (1.123, 16.088, .222)
        tip = (x, y, z)
        _bough([(*start, .383), (x*.822, y-.628, z*.663, .216), (*tip, .105)])
        p = tip
        for j in range(5):
            q = x+.222*sin(j*.91+i), y-tail*(j+1)/5, z+.219*sin(j*1.72)
            m.rod(p, q, .049, m.bark, 5)
            if j < 4:
                spray(np.array(q), 1.15+j*2.39, .468, -.493, _CROWN, 4)
            p = q
        lantern(q[0], q[1]-.437, q[2], .231, "c4bd78")


BUILDINGS = {"town-hall": hall, "elder-grove": grove}
