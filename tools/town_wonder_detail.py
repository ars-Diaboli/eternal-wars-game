"""Architectural finishes for the towers and civic services. +Z is the street."""
from math import cos, sin, tau

from site_architecture import (academy, bone, drum, dungeon, haven, inferno,
                               lantern, necropolis, stronghold, swamp, sylvan, taper)
from site_art import m, pick, rand


def _span(x, y, z, angle, width, height, style, *, panes=False, ribs=7):
    """Paired engaged colonnettes, voussoirs, carved coping and inset mullions."""
    def point(u, h, depth=0):
        return x+u*cos(angle)+depth*sin(angle), y+h, z-u*sin(angle)+depth*cos(angle)

    w = width/2
    r = min(.103, width*.092)
    spring = height*.75
    def arch(f):
        return point(-w*cos(f*tau/2), spring+(height-spring)*sin(f*tau/2))

    for side in (-w, w):
        m.strip(point(side, 0), point(side, spring), style.wall,
                [(0, 1.65*r), (.09, 1.51*r), (.13, r), (.84, .89*r), (.93, 1.67*r), (1, 1.76*r)], 7)
        m.rod(point(side, spring*.82), point(side, spring*.86), r*1.3, style.trim, 6)
    for i in range(ribs):
        m.beam(arch(i/ribs), arch((i+.98)/ribs), r*(2.94 if 2*i+1 == ribs else 2.13),
               pick((style.wall, style.trim)), 1.24)
    m.beam(point(-1.25*w, .05), point(1.25*w, .05), 2.5*r, style.foot, 1.47)
    if panes:
        m.rod(point(0, .04), point(0, spring), r*.48, style.foot, 5)
        for t in (.31, .62):
            m.beam(point(-w, height*t), point(w, height*t), .95*r, style.foot)
        for s in (-1, 1):
            m.beam(point(0, spring*.9), point(.82*w*s, height*.84), .74*r, style.trim)
    else:
        for i in range(-2, 3):
            p = .353*i*w
            m.strip(point(p, 0), point(p, .264*height), style.trim,
                    [(0, r), (.56, .47*r), (.81, .814*r), (1, .61*r)], 5)
        m.beam(point(-w, height*.26), point(w, height*.26), 1.5*r, style.wall)


def _ring(x, z, y, radius, sides, style, depth=.17):
    """Projecting cornice with radial corbels and a drip edge."""
    drum(x, z, y, depth, radius, style.wall, sides)
    drum(x, z, y+depth*.88, depth*.44, radius+.064, style.trim, sides)
    for i in range(sides*2):
        a = i*tau/(sides*2)
        u, v = sin(a), cos(a)
        m.beam((x+radius*.82*u, y-depth*1.9, z+radius*.82*v),
               (x+radius*u, y+.025, z+radius*v), depth*.85, style.foot)
        m.rod((x+radius*.89*u, y, z+radius*.89*v),
              (x+radius*u, y, z+radius*v), depth*.54, style.trim, 5)


def _parish(level):
    if level < 4:
        for j in range(min(2, level)):
            for i in (range(12) if level < 3 else range(-3, 3)):
                a = (i+.5)*tau/12
                _span(1.89*sin(a), 4.01+j*3.1, 1.89*cos(a), a, .565, 1.87, haven, panes=True)
        _ring(0, 0, 3.24, 2.14, 12, haven)
        _ring(0, 0, 6.43 if level == 1 else 9.79, 2.18, 12, haven)
        if level == 1:
            for i in range(1, 11):
                a = (i+.5)*tau/12
                _span(1.946*sin(a), .402, 1.946*cos(a), a, .884, 2.706, haven)
            _ring(-1.79, -.89, 2.89, .619, 8, haven, .12)
            _ring(-1.79, -.89, 3.451, .738, 8, haven, .11)
    if level >= 3:
        for i in range(12):
            a = (i+.5)*tau/12
            _span(1.557*sin(a), 9.94 if level == 3 else 11.84, 1.557*cos(a),
                  a, .766, 3.22 if level == 3 else 2.58, haven)
    # Dressed lower ashlar with returning corner quoins around the gate.
    for i in range(1, 11):
        a = (i+.5)*tau/12
        for j in range(10):
            for k in range(2):
                r = 1.899 if level == 4 else 1.859
                u = (k-.5)*.49
                x, z = r*sin(a)+u*cos(a), r*cos(a)-u*sin(a)
                m.beam((x-.236*cos(a), .46+j*.295, z+.236*sin(a)),
                       (x+.236*cos(a), .46+j*.295, z-.236*sin(a)), .286,
                       pick(("c6baaa", "c0b69d", "c3b9ab", "d2ccbb")), rand(.35, .59))
    if level == 4:
        for i in range(1, 11):
            a = (i+.5)*tau/12
            _span(1.593*sin(a), 8.03, 1.593*cos(a), a, .456, 1.68, haven, panes=True)


def _winter(level):
    for i in range(1, 11):
        a = (i+.5)*tau/12
        _span(2.084*sin(a), .73, 2.084*cos(a), a, .724, 2.91, academy, panes=True)
    for j in sorted({level-1, 0} if level < 4 else {3}):
        half = 6 if level == 1 else 3
        for i in range(-half, half):
            a = (i+.5)*tau/12
            _span(.36+1.481*sin(a), 4.56+3.92*j, -.38+1.481*cos(a), a, .745, 3.42, academy,
                  ribs=3 if level == 3 else 7)
    _ring(.36, -.38, 8.62+3.92*(level-1), 2.17, 12, academy)
    if level == 1:
        _ring(0, 0, 3.736, 2.311, 12, academy)


def _tree_house(level):
    top = 4.24+3.04*(level-1)
    for i in range(10):
        a = (i+.5)*tau/10
        _span(1.72*sin(a), top+.04, 1.72*cos(a), a, 1.063, 2.42, sylvan)
        # A second, interior frame follows the glazed room, inside the open promenade.
        if level < 3:
            _span(1.16*sin(a), top+.201, 1.16*cos(a), a, .65, 1.933, sylvan, panes=True)
    if level < 4:
        _ring(0, 0, top-.202, 1.879, 10, sylvan)
        # Curving root stays from the trunk up to the edge of the gallery.
        for i in range(10):
            a = i*tau/10
            for f in (.09, .76):
                for j in range(3):
                    drum(1.807*sin(a), 1.807*cos(a), top+2.42*f+.066*j, .055, .121, m.oak, 6)
            for s in (-1, 1):
                m.strip((1.04*sin(a), top-1.812, 1.04*cos(a)),
                        (1.81*sin(a+.233*s), top-.116, 1.81*cos(a+.233*s)), m.bark,
                        [(0,.157),(.36,.097),(.824,.091),(1,.127)], 6, rough=.078)
    # Flowing ribs curl from flared eaves to the gilded peak.
    for i in range(20):
        a = i*tau/20
        def point(j):
            r = .127+2.23*(1-j/7)**1.65
            return r*sin(a), top+2.45+3.41*j/7, r*cos(a)
        for j in range(7):
            m.rod(point(j), point(j+1), .056 if j < 4 else .035, m.post if i%2 else m.timber, 5)
    for i in range(10):
        a = i*tau/10
        u, v = sin(a), cos(a)
        m.rod((1.77*u, top, 1.77*v), (1.48*u, top-.82, 1.48*v), .12, m.bark)
        for k in (-1, 1):
            m.beam((1.807*u, top+1.72, 1.807*v), (2.24*u+.22*k*v, top+2.47, 2.24*v-.22*k*u),
                   .136, m.timber)
        if i%2:
            m.rod((2.21*u, top+2.44, 2.21*v), (2.21*u, top+1.91, 2.21*v), .038, m.iron, 5)
            lantern(2.21*u, top+1.9, 2.21*v, .193, sylvan.light)


def _vault(level):
    high = 5.32+3.49*(level-1)
    rise = high/(level+1)
    # Rear chapel lights show between the secondary needles at the turn limits.
    if level < 4:
        for j in range(2 if level == 1 else 1):
            for i in (3, 4, 5):
                a = i*tau/8
                _span(.184+.999*sin(a), (j+.168)*rise, -.26+.999*cos(a), a,
                      .593, .723*rise, dungeon, panes=True)
        _ring(.184, -.26, rise-.084, 1.152, 8, dungeon, .112)
        if level == 1:
            _ring(.184, -.26, .242, 1.179, 8, dungeon, .109)
    for j in range(level+1):
        for i in range(-2, 3):
            a = i*tau/8
            _span(.184+.999*sin(a), (j+.168)*rise, -.26+.999*cos(a), a,
                  .593, .723*rise, dungeon, panes=True)
    for j in range(level):
        _span(1.38, .627+3.49*j, -.227, tau/4, .806, 2.442, dungeon, panes=True)
    for i in range(8):
        a = (i+.5)*tau/8
        u, v = sin(a), cos(a)
        x, z = .184+1.059*u, -.26+1.059*v
        for j in range(level+1):
            y = rise*j
            m.strip((x+.139*u, y, z+.139*v), (x+.139*u, y+rise, z+.139*v), dungeon.foot,
                    [(0, .115), (.21, .078), (.76, .066), (.92, .109), (1, .129)], 6)
            taper((x+.19*u, y+rise*.86, z+.19*v),
                  (x+.284*u, y+rise*1.282, z+.284*v), .1, .013, dungeon.trim)
    _ring(.184, -.26, high-.07, 1.21, 8, dungeon, .123)


def _foundry(level):
    if level < 3:
        for i in range(1, 11):
            a = (i+.5)*tau/12
            _span(2.12*sin(a), .189, 2.12*cos(a), a, .937, 2.176, inferno, panes=True)
        _ring(0, 0, .292, 2.18, 12, inferno)
        if level == 1:
            for x, z, height, radius in ((-1.833, .617, .82*6.47, .429), (1.849, -.684, .61*6.47, .454),
                                         (1.603, .976, .425*6.47, .389)):
                for fraction in (.29, .72, .92):
                    _ring(x, z, height*fraction, radius, 8, inferno, .086)
    for j in range(level):
        y, radius = 2.46+4.01*j, 1.714-.149*j
        for i in (range(-2, 3) if j < 2 and level == 4 else range(8)):
            a = i*tau/8
            u, v = sin(a), cos(a)
            x, z = -.19+.952*radius*u, -.138+.952*radius*v
            _span(x, y+.598, z, a, .667*radius, 2.73, inferno, panes=True)
            for k in (-1, 1):
                m.rod((x+.267*k*radius*v, y+.612, z-.267*k*radius*u),
                      (x+.267*k*radius*v, y+2.864, z-.267*k*radius*u), .053, m.iron, 6)
    _ring(0, 0, 2.378, 2.174, 12, inferno, .221)
    _ring(-.19, -.138, 2.34+4.01*level, 1.679, 12, inferno, .181)


def _belfry(level):
    h = 3.32+2.321*(level-1)
    for i in (-1, 0, 1, 2):
        a = i*tau/4
        x, z = 2.3*sin(a), 2.3*cos(a)
        for k in (-1, 0, 1):
            for j in range(level):
                if i == 0 and k == 0 and j < 2:
                    continue
                if level >= 3 and (i == 2 or (level == 4 and k == 0)):
                    continue
                _span(x+1.25*k*cos(a), .38+j*2.321, z-1.25*k*sin(a), a, .68, 1.78, necropolis, panes=True)
        _span(x*.748, h, z*.748, a, 3.29, 3.095, necropolis)
        if level == 1:
            for k in range(7):
                u = (k-3)*.517
                m.box(x+u*cos(a), h-.293, z-u*sin(a), .249, .233, .249, necropolis.foot)
            for k in (-1, 1):
                _span(2.882*sin(a)+k*2.282*cos(a), .349, 2.882*cos(a)-k*2.282*sin(a),
                      a, .79, 2.688, necropolis)
        # Recessed slate scales laid against the square hips.
        for j in range(7):
            count = 15-j*2
            def tile(t, f):
                half = (3.804*(1-j/7)**1.39*(1-f)+(.074+3.462*(1-(j+1)/7)**1.39)*f)*.707+.045
                return (sin(a)+t*cos(a))*half, h+3.52+(j+f)*.674, (cos(a)-t*sin(a))*half
            for k in range(count):
                left, right = 2*k/count-1, 2*(k+.97)/count-1
                m.face([tile(left, 0), tile(right, 0), tile(right, 1), tile(left, 1)],
                       pick(("3a3b46", "41434b", "505059", "3e404a")))
                m.beam(tile(left, 0), tile(right, 0), .048, necropolis.foot)


def guild(town, level):
    {"academy": _winter, "haven": _parish, "sylvan": _tree_house, "dungeon": _vault,
     "inferno": _foundry, "necropolis": _belfry}[town](level)


def lodge(town, level):
    if town == "stronghold":
        # Split-log retaining palisade, spiked posts with braided bindings and flank galleries.
        for s in (-1, 1):
            for j in range(6):
                x, z = (j-2.5)*.939, 1.617 if s > 0 else -1.589
                # Braided timber collars on the deck stilts and their diagonal struts.
                for y in (.469, 1.386):
                    _ring(x, z, y, .207, 5, stronghold, .072)
            for i in range(4):
                m.barrel(2.105*s, -.65+.624*i, .287, 1.82)
            for i in range(13):
                x, z = 2.647*s, -1.984+i*.28
                h = 2.44+.32*cos(.719*i)
                taper((x, .011, z), (x, h, z), .148, .131, pick((m.bark, m.post)))
                taper((x, h, z), (x, h+.473, z), .13, .021, m.timber)
                for y in (.22, 1.34, h-.19):
                    drum(x, z, y, .115, .163, m.oak, 6)
            for i in range(5):
                x, z = 2.59*s, -1.782+i*.665
                m.rod((x, 1.71, z), (x, 3.425, z), .108, m.post, 7)
                for j in range(5):
                    drum(x, z, 2.615+j*.108, .078, .129, "b78d59", 6)
                taper((x, 3.414, z), (x, 3.917, z), .179, .019, bone)
                if i:
                    for side in (-1, 1):
                        m.rod((x, 2.77+.424*side, z), (x, 2.77-.424*side, z-.665), .051, m.wood, 5)
    else:
        n = 14 if level == 3 else 10
        radius = 2.422 if level == 3 else 2.189
        for i in range(n):
            a = (i if level == 3 else i+.5)*tau/n
            x, z = radius*sin(a), radius*cos(a)
            for k in (range(2) if level < 3 or i in (0, 1, n-1) else (1,)):
                _ring(x, z, .308+.419*k, .321 if level == 3 else .393, 7, swamp, .108)
            # Hanging scallops under a sagging rope.
            if i != n-1 and level < 3:
                for j in range(6):
                    b = a+(j+1)*tau/(6*n)
                    point = radius*sin(b), 1.44-.36*sin(tau*(j+1)/12), radius*cos(b)
                    m.rod((x, 1.44, z) if j==0 else last, point, .045, m.post, 5)
                    last = point
                    u, y, v = point
                    taper(point, (u, y-.253-.092*(j%2), v), .127, .029, bone)


def _records():
    for s in (-1, 1):
        for i in range(3):
            _span(s*(1.398+i*.469), .677, 1.529, 0, .416, 3.114, academy, panes=True)
        for i in range(4):
            _span(4.26*s, .706, -1.573+i*.662, s*tau/4, .562, 3.218, academy, panes=True, ribs=5)
        for i in range(8):
            a = i*tau/8
            _span(s*3.431+.81*sin(a), .497, 1.433+.81*cos(a), a, .51, 3.398, academy,
                  panes=True, ribs=5)


def _stable():
    for i in range(6):
        x = (i-2.5)*2.029
        # Forged latches, stall numbers, and boarded door ironwork.
        for j in range(2):
            h = .231+j*.897
            m.box(x, h, 2.024, 1.668, .108, .076, m.iron)
            for k in range(-4, 5):
                u = x+.185*k
                m.rod((u, h+.054, 2.038), (u, h+.054, 2.093), .051, m.brass, 6)
            drum(x-.818, 2.044, h-.04, .192, .077, m.iron, 6)
        for s in (-1, 1):
            u = x+.919*s
            for y in (.11, 1.329, 2.749):
                m.box(u, y, 1.942, .244, .184, .291, m.iron)
            m.beam((u, 2.834, 2.031), (u, 3.411, 2.493), .155, m.timber)
        if i not in (1, 4):
            for j in range(-3, 4):
                u = x+.201*j
                m.rod((u, 1.331, 1.873), (u, 3.297, 1.873), .045, m.iron, 6)
        m.box(x, 3.069, 2.047, .729, .386, .122, m.bark)
        for j in range(i+1):
            m.box(x+.088*(j-i*.5), 3.139, 2.129, .049, .243, .041, m.brass)
    for s in (-1, 1):
        for j in range(3):
            x = s*(2.651+j*1.93)
            for t in (-1, 1):
                m.beam((x-.857, .746+.291*t, 6.553), (x+.857, .746-.291*t, 6.553), .097, m.timber)
        for i in range(4):
            m.barrel(s*(5.68+.598*(i%2)), 2.79+.586*(i//2), .287)
            for x, z in ((s*(1.569+i*1.846), 6.579), (7.103*s, .331+2.051*i)):
                for j in range(4):
                    drum(x, z, .448+.621*(j//2)+.113*(j%2), .071, .162, m.oak, 6)
                taper((x, 1.382, z), (x, 1.66, z), .158, .063, m.timber)
        for i in range(22):
            x = s*(.173+i*.31)
            taper((x-s*.162, 5.996, 0), (x+s*.161, 5.991, 0), .191, .162, "94745f", 8)


def _shell_wall():
    for a, b in ((-9.57,.29),(3.71,10.02)):
        n = round((b-a)/3.18)
        for i in range(n+1):
            x = a+(b-a)*i/n
            for j in range(3):
                _ring(x, .387, .453+.756*j, .471, 6 if j == 0 else 7, swamp, .126)


def _transformer():
    for s in (-1, 1):
        for t in (-1, 1):
            x, z = s*1.826, t*1.229
            for j in range(3):
                _ring(x, z, 1.15+j*1.32, .485, 8, necropolis, .123)
            for i in (-1, 1):
                _span(x+.244*i, 1.26, z+.386*t, 0, .269, 2.224, necropolis)
        # Iron safety screens between the hoist piers.
        for i in range(10):
            z = (i-4.5)*.177
            x = 1.879*s
            m.rod((x, .471, z), (x, 2.393, z), .042, m.iron, 6)
            taper((x, 2.386, z), (x, 2.703, z), .101, .014, necropolis.trim)
            drum(x, z, 2.287, .098, .069, necropolis.trim, 6)
        for y in (.84, 1.763, 2.144):
            m.rod((x, y, -.914), (x, y, .914), .066, m.iron, 6)
        for k in (-1, 1):
            m.rod((s*.74, 1.79, k*.642), (s*.74, 1.79, k*1.164), .066, m.iron, 7)
            for z in (.642, 1.164):
                m.rod((s*.623, 1.79, k*z), (s*.77, 1.79, k*z), .088, necropolis.trim, 6)


def service(plot):
    {"stables": _stable, "hall-of-records": _records,
     "shell-wall": _shell_wall, "undead-transformer": _transformer}[plot]()
