"""Haven's market and council hall, viewed from the street (+Z).

At 2560 x 1440 the final plot fits 74 x 57 x 56 m (roughly 370 x 300 px).
Keep each stage below 48k triangles, aiming for at most 36/38/40/42k.
Build in square plan units, then compensate for the hall marker's shorter Y.
"""
from contextlib import contextmanager
from math import cos, sin, tau

import numpy as np

from site_architecture import haven, shadow
from site_art import faces, finish, m, pick
from town_haven import slate, stone


WALL = "b6ae9f"
TRIM = haven.trim
OAK = "5c3525"
GOLD = "efba53"
BLUE = "253a55"
TILES = ("963f2e", "b75337", "ad4932", "b5593d", "9f4630", "b85f42")
BAY = .96
FRONT = 2.15


@contextmanager
def _side(x, z, turn):
    """Reuse the street elevation's joinery on the gable ends and returns."""
    first = len(faces)
    c, s = cos(turn), sin(turn)
    yield
    rotation = np.array([[c, 0, -s], [0, 1, 0], [s, 0, c]])
    for i in range(first, len(faces)):
        p, tint, pigment = faces[i]
        faces[i] = (p @ rotation + [x, 0, z], tint, pigment)


def _arch(x, spring, z, r, rise, border, depth, segments, spandrel=None):
    """Cut each voussoir back into the reveal. Leave open air under the loggia."""
    def point(i, offset, back=0):
        a = tau*.5*i/segments
        return x + (r+offset)*cos(a), spring + (rise+offset)*sin(a), z-back

    for j in range(segments):
        a, b = point(j, 0), point(j+1, 0)
        c, d = point(j+1, border), point(j, border)
        color = TRIM if j == segments//2 else pick(stone)
        m.face([a, d, c, b], color)
        m.face([a, b, point(j+1, 0, depth), point(j, 0, depth)], color, .72)
        m.face([c, d, point(j, border, depth), point(j+1, border, depth)], color)
        if spandrel is not None:
            for back in (.035, depth):
                u, v = point(j, border, back), point(j+1, border, back)
                quad = [v, u, (u[0], spandrel, u[2]), (v[0], spandrel, v[2])]
                m.face(quad if back < depth else quad[::-1], WALL)
        e, f = point(j, border*1.35), point(j+1, border*1.35)
        m.face([d, e, f, c], TRIM)


def _window(x, y, z, w, h, lit, fine=False):
    """Recessed paired lights with a carved hood, mullion and stone transom."""
    r, rise = w*.5, w*.62
    top = y+h-rise
    m.box(x, y-.046, z+.051, w+.22, .061, .165, TRIM)
    m.box(x, y-.09, z+.018, w+.135, .05, .133, pick(stone))
    m.box(x, y, z+.012, w, top-y, .038, shadow)
    arch = [(x+r*cos(a*tau/20), top+rise*sin(a*tau/20), z+.03) for a in range(11)]
    m.face(arch, shadow)
    _arch(x, top, z+.102, r, rise, .066, .09, 9)
    for sign in (-1, 1):
        p = x+sign*(r+.032)
        m.box(p, y, z+.05, .065, top-y, .104, pick(stone))
        m.box(p, top-.026, z+.068, .101, .054, .131, TRIM)
        a = x+sign*w*.242
        t = top+.034
        with finish("Glow" if lit else "Weathered"):
            m.face([(a-w*.18, y+.038, z+.036), (a+w*.18, y+.038, z+.036),
                    (a+w*.18, t, z+.036), (a, t+w*.227, z+.036),
                    (a-w*.18, t, z+.036)], pick(("ffcd73", "ffde95", "ffc267")) if lit else "485564")
        for side in (-1, 1):
            m.beam((a+side*w*.20, t, z+.061), (a, t+w*.249, z+.061), .031, haven.wall)
        if fine:
            m.box(a, y+.042, z+.052, .017, top-y+.04, .024, OAK)
    m.box(x, y, z+.06, .048, h-.026, .057, TRIM)
    m.box(x, top-.21*h, z+.068, w, .033, .048, haven.wall)
    m.rod((x, top+w*.36, z+.063), (x, top+w*.36, z+.092), w*.116, TRIM, 10)
    m.rod((x, top+w*.36, z+.09), (x, top+w*.36, z+.10), w*.07, BLUE, 8)


def _arcade():
    # The steps land on the existing street at the front of the plot.
    for j in range(7):
        m.box(0, j*.035, 2.79-j*.067, 2.74-j*.116, .036, 1.65-j*.134, pick(stone))
    m.box(0, 0, -.26, 6.85, .244, 5.39, haven.foot)
    m.box(0, .205, -.26, 6.93, .052, 5.46, pick(stone))
    m.box(0, .255, -.725, 6.71, 1.147, 4.31, WALL)
    for j in range(-3, 4):
        x = j*BAY
        _arch(x, .92, FRONT+.167, .384, .382, .096, .375, 13, 1.445)
        m.box(x, .254, 1.46, .742, .963, .072, shadow)
        if j:
            _window(x, .405, 1.5, .47, .71, abs(j) != 2)
        else:
            with finish("Timber"):
                for k in range(12):
                    m.box((k-5.5)*.056, .258, 1.505, .053, .914, .054, pick((OAK, "794b30", "69402c")))
            for sign in (-1, 1):
                for h in (.38, .94):
                    m.box(sign*.182, h, 1.54, .299, .036, .037, m.iron)
                m.rod((sign*.071, .66, 1.53), (sign*.071, .66, 1.592), .038, m.brass)
    for j in range(-4, 4):
        x = (j+.5)*BAY
        for y, h, width, d in ((.249, .092, .339, .396), (.341, .06, .285, .35),
                               (.401, .421, .207, .312), (.822, .055, .263, .375),
                               (.877, .046, .295, .407)):
            m.box(x, y, FRONT-.018, width, h, d, pick(stone) if h > .07 else TRIM)
        for side in (-1, 1):
            m.rod((x+side*.074, .402, FRONT+.126), (x+side*.074, .822, FRONT+.126), .041, haven.wall)
        m.box(x, .92, FRONT-.058, .047, .493, .292, WALL)
    for x in (-1.11, 1.11):
        m.box(x, .203, 2.935, .177, .226, .177, pick(stone))
        m.box(x, .429, 2.935, .218, .057, .218, TRIM)
        m.rod((x, .48, 2.935), (x, .746, 2.935), .026, m.iron)
        with finish("Glow"):
            m.rod((x, .73, 2.935), (x, .925, 2.935), .071, "ffdb79")
        m.strip((x, .925, 2.935), (x, 1.04, 2.935), m.brass, [(0, .118), (1, .013)])
        for k in (-1, 1):
            m.box(x+k*.056, .71, 2.985, .016, .224, .018, m.iron)


def _balcony():
    for k in range(-3, 4):
        x = k*.45
        m.beam((x, 1.144, 2.266), (x, 1.463, 2.86), .091, pick(stone))
    for y, w, d, h, color in ((1.381, 2.92, .792, .095, WALL), (1.463, 3.04, .835, .063, TRIM),
                              (1.526, 2.97, .824, .051, haven.foot)):
        m.box(0, y, 2.503, w, h, d, color)
    for k in range(-12, 13):
        x = k*.119
        if k % 4:
            m.strip((x, 1.572, 2.86), (x, 1.87, 2.86), TRIM,
                    [(0, .056), (.3, .031), (.68, .047), (1, .026)], 6)
        else:
            m.box(x, 1.557, 2.86, .109, .361, .123, haven.wall)
            m.box(x, 1.899, 2.86, .136, .043, .147, TRIM)
    m.box(0, 1.855, 2.86, 2.995, .067, .136, TRIM)
    for s in (-1, 1):
        m.box(s*1.422, 1.565, 2.516, .1, .294, .702, pick(stone))
        m.box(s*1.422, 1.855, 2.516, .136, .067, .702, TRIM)


def _roof(x, eave, z, width, run, rise, rows, columns, colors):
    """Ridged roof with staggered courses. Each tile overlaps the one below."""
    half = width*.5
    # The far pitch faces away throughout the camera orbit.
    for side, courses, count in ((1, rows, columns), (-1, rows//2, columns//2)):
        for j in range(courses):
            t, u = j/courses, (j+1)/courses
            start = z+side*((1-t)*run+.023)
            end = z+side*(1-u)*run
            low, high = eave+t*rise, eave+u*rise
            for i in range(count+j%2):
                left = x-half + width*max(0, i-.5*(j%2))/count
                right = x-half + width*min(1, (i+1-.5*(j%2))/count)
                tint = pick(colors)
                a, b = (left, low, start), (right, low, start)
                m.face([a, b, (right, high, end), (left, high, end)][::side], tint)
                m.face([b, a, (left, low-.015, start-side*.026),
                        (right, low-.015, start-side*.026)][::side], tint, .78)
        m.beam((x-half, eave, z+side*run), (x+half, eave, z+side*run), .092, OAK)
        for end in (-1, 1):
            p = x+end*(half-.041)
            m.beam((p, eave, z+side*run), (p, eave+rise, z), .113, haven.foot)
        # Seal the soffit so the overhang casts a continuous shadow.
        base = eave-.048
        m.face([(x-half, base, z+side*run), (x+half, base, z+side*run),
                (x+half, base+rise, z), (x-half, base+rise, z)][::-side], OAK)
    for i in range(columns//2):
        a = x-half+width*i/(columns//2)
        m.rod((a, eave+rise, z), (a+width/(columns//2), eave+rise, z), .069, pick(colors), 8)


def _dormer(x, y, z):
    # Sink the cheeks into both pitches and turn the flashing over the tiles.
    m.box(x, y-.265, z-.323, .542, .846, .653, WALL)
    m.face([(x-.31, y-.217, z+.092), (x+.31, y-.217, z+.092),
            (x+.31, y+.018, z+.012), (x-.31, y+.018, z+.012)], haven.roof)
    m.face([(x-.271, y+.581, z), (x+.271, y+.581, z), (x, y+.934, z)], haven.wall)
    _window(x, y+.081, z+.015, .281, .478, False)
    for s in (-1, 1):
        m.face([(x, y+.938, z+.11), (x+s*.37, y+.534, z+.11),
                (x+s*.37, y+.534, z-1.09), (x, y+.938, z-1.09)][::s], pick(slate))
        m.beam((x+s*.37, y+.534, z+.118), (x, y+.938, z+.118), .062, TRIM)
    m.rod((x, y+.9, z+.09), (x, y+1.052, z+.09), .031, m.brass)


def _dial(h, z, clock):
    # A stone rosette in the Town Hall becomes a gilded astronomical clock.
    radius = .624 if clock else .431
    m.strip((0, h, z), (0, h, z+.173), haven.foot,
            [(0, radius+.134), (.5, radius+.09), (.85, radius+.09), (1, radius)], 40)
    with finish("Alloy"):
        m.rod((0, h, z+.166), (0, h, z+.222), radius+.05, GOLD, 40)
    m.rod((0, h, z+.219), (0, h, z+.239), radius, BLUE, 48)

    def point(a, r, depth):
        return r*radius*sin(a), h+r*radius*cos(a), z+depth

    with finish("Alloy"):
        if clock:
            for i in range(60):
                a = i*tau/60
                major = i%5 == 0
                m.beam(point(a, .665 if major else .884, .258), point(a, .952, .258),
                       .048 if major else .017, GOLD)
                m.beam(point(a, .632, .257), point(a+tau/60, .632, .257), .019, m.brass)
            for a, length, d in ((-tau*.16, .615, .303), (tau*.156, .85, .355)):
                m.beam(point(a, -.24, d), point(a, length, d), .057, "ffe3a2")
                m.rod(point(a, length*.78, d), point(a, length*.78, d+.011), .061, GOLD)
        else:
            for i in range(12):
                a = tau*i/12
                m.face([point(a-.215, .28, .25), point(a+.215, .28, .25),
                        point(a, .947, .25)], GOLD)
        m.rod((0, h, z+.235), (0, h, z+.38), .092 if clock else .146, GOLD, 16)


def _gable(eave, level):
    # A projecting cross gable above the proclamation balcony. The capstones
    # step in towards the ridge instead of wrapping a parapet around the eaves.
    z = FRONT+.289
    m.box(0, 1.49, FRONT+.084, 2.757, eave-1.49, .405, WALL)
    for i in range(7):
        y = eave+i*.346
        width = 2.76-.381*i
        m.box(0, y, z-.121, width, .346, .241, pick(stone))
        m.box(0, y+.29, z-.122, width+.093, .063, .315, TRIM)
        m.box(0, y+.26, z+.011, width+.031, .031, .062, haven.foot)
    with _side(0, 0, tau/4):
        _roof(-1.16, eave-.028, 0, 2.273, 1.302, 2.04, 12, 12, TILES)
    m.box(0, eave-.061, z, 2.937, .116, .195, TRIM)
    for side in (-1, 1):
        for k in range(2):
            x = side*(1.304-.326*k)
            h = (.64, 1.315)[k]
            m.box(x, eave, z+.043, .115, h, .11, haven.wall)
            m.box(x, eave+h, z+.06, .146, .065, .134, TRIM)
            m.strip((x, eave+h+.065, z+.06), (x, eave+h+.342, z+.06),
                    m.brass, [(0, .076), (.49, .038), (1, .013)], 6)
        for i in range(3):
            m.box(side*(i+.5)*.177, eave+1.618, z+.013, .081, .425-i*.095, .04, shadow)
    _dial(eave+.827, z, level >= 3)
    _finial(0, eave+2.42, z-.12, .377)


def _finial(x, y, z, h):
    with finish("Alloy"):
        m.strip((x, y, z), (x, y+h, z), GOLD,
                [(0, .039), (.23, .037), (.39, .089), (.52, .083), (.63, .028), (1, .006)], 10)


def _banner(x, y, z, w, drop):
    m.rod((x-w*.709, y, z), (x+w*.709, y, z), .028, m.brass)
    for i in range(10):
        u, v = i/10, (i+1)/10
        def edge(t, bottom):
            return (x+w*(t-.5), y-bottom*(drop-w*.52*abs(2*t-1)), z+.069*sin(t*tau)+.029*bottom)
        m.face([edge(u, 1), edge(v, 1), edge(v, 0), edge(u, 0)], GOLD if i in (0, 9) else "8b2422")
    with finish("Alloy"):
        m.rod((x, y-drop*.387, z+.079), (x, y-drop*.387, z+.126), .181*w, GOLD, 12)
        for i in range(8):
            a = i*tau/8
            m.beam((x, y-drop*.387, z+.10),
                   (x+w*.34*sin(a), y-drop*.387+w*.34*cos(a), z+.10), .032, GOLD)


def _belfry(capitol):
    """A single open bell chamber over the stair at the east end of the hall."""
    x, z = 4.01, 1.516
    sill = 4.951 if capitol else 4.372
    m.box(x, 0, z, 1.477, sill, 1.538, WALL)
    for y, h, w, color in ((0, .33, 1.59, haven.foot), (.33, .09, 1.567, TRIM),
                          (1.396, .132, 1.592, TRIM), (sill-.42, .116, 1.56, haven.foot),
                          (sill-.31, .178, 1.662, haven.wall), (sill-.145, .148, 1.784, TRIM)):
        m.box(x, y, z, w, h, w+.05, color)
    for s in (-1, 1):
        for t in (-1, 1):
            u, v = x+s*.651, z+t*.682
            for i in range(19):
                m.box(u, .416+(sill-.805)*i/19, v, .261 if i%2 else .214,
                      (sill-.805)/19-.009, .214 if i%2 else .267, pick(stone))
            m.box(u, sill, v, .183, .976, .183, haven.wall)
            for y in (sill, sill+.834):
                m.box(u, y, v, .25, .143, .25, TRIM)
    for i in range(4):
        with _side(x, z, i*tau/4):
            _arch(0, sill+.519, .805, .563, .381, .106, .215, 15, sill+1.068)
            if i in (0, 1):
                _window(0, .549, .78, .417, .716, True)
                _window(0, 1.728, .78, .629, 1.311, False, True)
                _window(0, 3.218, .78, .49, sill-3.781, True)
                if capitol:
                    for side in (-1, 1):
                        _banner(side*.555, 3.166, .932, .284, 1.436)
    # A bronze profile, flared lip, sound bow, clapper and oak headstock.
    m.beam((x-.65, sill+.843, z), (x+.65, sill+.843, z), .131, OAK)
    with finish("Alloy"):
        m.strip((x, sill+.189, z), (x, sill+.807, z), "eeb45d",
                [(0, .409), (.082, .411), (.13, .349), (.29, .287),
                 (.76, .215), (.846, .219), (.95, .149), (1, .049)], 24)
        m.rod((x, sill+.22, z), (x, sill+.268, z), .403, GOLD, 24)
        m.rod((x, sill+.545, z), (x, sill+.574, z), .268, GOLD, 24)
        m.strip((x, sill+.06, z), (x, sill+.199, z), GOLD, [(0, .044), (.39, .092), (1, .049)])
    crown = sill+1.013
    m.box(x, crown-.039, z, 1.804, .104, 1.827, TRIM)
    # Square eaves turn into a narrow slate lantern with gilded ribs.
    rings = [(0, 1.396), (.156, 1.123), (.534, .655), (.596, .689)]
    if capitol:
        rings += [(.737, .363), (.946, .325), (1.012, .435), (1.343, .039)]
    else:
        rings += [(1.029, .233), (1.274, .038)]
    for j, ((a, r), (b, q)) in enumerate(zip(rings, rings[1:])):
        m.strip((x, crown+a, z), (x, crown+b, z), m.brass if j in (2, 5) else pick(slate),
                [(0, r), (1, q)], 4, tau/8)
        for k in range(4):
            t = (k+.5)*tau/4
            m.beam((x+r*cos(t), crown+a, z+r*sin(t)), (x+q*cos(t), crown+b, z+q*sin(t)),
                   .035, m.brass if capitol else haven.foot)
    top = crown+rings[-1][0]
    _finial(x, top-.022, z, .405)
    if capitol:
        with finish("Alloy"):
            for i in range(8):
                def tip(j, drop):
                    return x+.119*j, top+.266-.194*drop-.087*j/8, z+.086*sin(j*.7)
                quad = [tip(i, 1), tip(i+1, 1), tip(i+1, 0), tip(i, 0)]
                m.face(quad, GOLD)
                m.face(quad[::-1], GOLD)


def _records_wing(level):
    """Lower chancery behind the stair. Its ridge runs towards the square."""
    x = 4.574
    h = (1.819, 2.26, 2.65, 3.27)[level-1]
    m.box(x, 0, -1.152, 2.525, h, 4.347, WALL)
    m.box(x, 0, -1.152, 2.618, .263, 4.433, haven.foot)
    m.box(x, h-.161, -1.152, 2.649, .168, 4.476, TRIM)
    m.face([(x-1.26, h, 1.021), (x+1.26, h, 1.021), (x, h+1.49, 1.021)], WALL)
    for offset in (-.759, 0, .759):
        if level < 3 or offset > 0:
            _window(x+offset, h-1.302, 1.022, .402, .977, offset != 0)
    _window(x+.201, h+.157, 1.022, .365, .677, False)
    with _side(x, 0, tau/4):
        _roof(1.142, h, 0, 4.63, 1.415, 1.57, 14, 25, TILES)
        for j in range(5):
            _window(-.651+j*.863, h-1.302, 1.263, .417, .991, j%2 == 0)


def _council(level, eave):
    m.box(0, 1.392, -.364, 6.726, eave-1.392, 5.029, WALL)
    for y, h, w, d, color in ((1.371, .108, 6.913, 5.417, haven.foot),
                              (1.462, .089, 7.024, 5.523, TRIM),
                              (eave-.163, .097, 6.851, 5.218, haven.wall),
                              (eave-.072, .091, 7.056, 5.403, TRIM)):
        m.box(0, y, -.364, w, h, d, color)
    for j in range(-3, 4):
        x = j*BAY
        z = FRONT+.296 if level > 1 and abs(j) <= 1 else FRONT
        _window(x, 1.687, z, .494 if level == 1 else .577,
                .78 if level == 1 else 1.121, j in (-3, -1, 0, 1, 2), level > 1)
        if level == 4:
            _window(x, 2.987, z, .369, .545, j%2 == 0)
        if level == 1:
            with finish("Timber"):
                for side in (-1, 1):
                    m.beam((x+side*.426, 2.13, z+.089), (x+side*.202, 1.542, z+.089),
                           .069, OAK)
        if level >= 2 and abs(j) > 1:
            for k in range(6):
                m.box(x, 1.512+k*.228, z+.008, .907, .221, .02, pick(stone))
    for j in range(-4, 4):
        x = (j+.5)*BAY
        z = FRONT+.32 if level > 1 and abs(j) < 2 else FRONT+.061
        color = OAK if level == 1 else haven.wall
        m.box(x, 1.508, z, .112, eave-1.508, .138, color)
        for y in (1.535, eave-.228):
            m.box(x, y, z, .177, .104, .186, color)
    if level == 1:
        with finish("Timber"):
            for y in (1.583, eave-.127):
                m.box(0, y, FRONT+.038, 6.821, .093, .125, OAK)
    else:
        _balcony()
        _gable(eave, level)
        if level >= 3:
            for s in (-1, 1):
                _banner(s*1.443, eave-.203, FRONT+.504, .495, eave-1.65)
    if level == 4:
        m.box(0, 2.879, -.322, 6.894, .067, 5.217, TRIM)
        m.box(0, 2.879, FRONT+.325, 2.821, .067, .112, TRIM)
    # The west gable and its windows are visible from the orbit camera.
    for sign in (-1, 1):
        with _side(sign*3.363, -.364, sign*tau/4):
            m.face([(-2.51, eave, 0), (2.51, eave, 0), (0, eave+2.123, 0)], WALL)
            for j in range(-2, 3):
                if sign < 0:
                    _window(j*.954, 1.689, 0, .475, eave-1.983, j%2 != 0)
                    if j < 2:
                        _window(j*.954, .464, 0, .383, .739, j == 0)
            for j in (-1, 0, 1):
                _window(j*.772, eave+.192, 0, .382, .995 if j == 0 else .701, j == 0)
            for side in (-1, 1):
                m.beam((side*2.589, eave, .031), (0, eave+2.19, .031), .144, TRIM)
    _roof(0, eave, -.364, 7.097, 2.71, 2.266, 24, 49, TILES)
    for s in (-1, 1):
        for j in (2, 3):
            _dormer(s*(j-.097)*BAY, eave+.375, 2.154)
        if level == 1:
            _dormer(s*.695, eave+.375, 2.154)
        if level == 4:
            _dormer(s*2.351, eave+1.295, 1.018)
        for k in range(8):
            m.box(s*2.736, eave+1.574+k*.119, -1.223, .409, .117, .407, pick(stone))
        m.box(s*2.736, eave+2.519, -1.223, .505, .098, .504, haven.foot)
        m.box(s*2.736, eave+2.617, -1.223, .324, .027, .315, shadow)


def draw(level):
    first = len(faces)
    _arcade()
    _council(level, (2.703, 3.075, 3.135, 3.796)[level-1])
    _records_wing(level)
    if level >= 3:
        _belfry(level == 4)
    scale = np.array([1., 7.45/3.21147, 1.])
    for i in range(first, len(faces)):
        p, tint, pigment = faces[i]
        faces[i] = (p * scale, tint, pigment)
