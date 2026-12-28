"""Close-view carving, foliage and weathered roof courses on forest town plots."""
from math import cos, sin, tau

import numpy as np

from site_architecture import bone, drum, swamp, sylvan, taper
from site_art import finish, m, pick, rand
from site_groves import limb, spray, tuft
import town_sylvan as wood
import town_bestiary as marsh


def _trail(x, y, z, t, length, wet):
    """Ivy flows over the drip edge. Opposed fronds catch light at different angles."""
    palette = marsh._MOSS if wet else wood._CROWN
    end = (x, y, z)
    for j in range(4):
        a = t + .94*sin(j*2.7)
        p = x+.113*sin(a), y-length*(j+1)/4, z+.113*cos(a)
        taper(end, p, .042-.005*j, .034-.007*j, pick(palette), 5)
        spray(np.array(end), tau/4-a, .32-.036*j, -.14, palette, 6)
        end = p


def _arch(x, y, z, t, width, height, wet):
    """Twin cusps under a pointed arch with forked supporting brackets."""
    def point(u, v, d=0):
        return x+width*u*cos(t)+d*sin(t), y+height*v, z-width*u*sin(t)+d*cos(t)
    trim = swamp.trim if wet else sylvan.trim
    for s in (-1, 1):
        for size, h, pigment in ((.5, 1, m.post), (.43, .94, trim)):
            line = [point(s*size, .34), point(s*size*.94, h*.71),
                    point(s*size*.68, h*.88), point(0, h)]
            for a, b in zip(line, line[1:]):
                m.beam(a, b, .079 if size == .5 else .052, pigment)
        m.beam(point(s*.47, .63), point(s*.41, .99), .089, m.timber)
        m.beam(point(s*.2, .92), point(s*.31, 1), .056, trim)
    m.rod(point(0, .89, -.073), point(0, .89, .087), .113, m.brass, 8)
    m.rod(point(0, .89, .087), point(0, .89, .115), .074, trim, 7)


def _balcony(a, b, h, wet):
    a, b = np.array(a), np.array(b)
    rise = np.array([0, h, 0])
    for y in (.1, 1):
        m.beam(a+rise*y, b+rise*y, .11, m.post)
    for i in range(4):
        p = a+(b-a)*i/4
        q = p+(b-a)/4
        m.beam(p, p+rise, .081, m.post)
        m.beam(p, (p+q)/2+rise*.78, .061, swamp.trim if wet else sylvan.trim)
        m.beam(q, (p+q)/2+rise*.78, .061, m.timber)


def _gallery(x, y, z, r, h, wet, rails=True, vines=True):
    """The gallery posts are at half-bay angles. Keep the centre bay open."""
    radius = r*.867
    for i in range(8):
        t = i*tau/8
        side = radius*cos(tau/16)
        _arch(x+side*sin(t), y, z+side*cos(t), t, radius*.765, h, wet)
        a, b = t-tau/16, t+tau/16
        u, v = x+radius*sin(a), z+radius*cos(a)
        if i and rails:
            _balcony((u, y+.14, v), (x+radius*sin(b), y+.14, z+radius*cos(b)), .46, wet)
        if vines:
            _trail(u, y+h, v, a, rand(.42, .61)*h, wet)


def _thatch(x, y, z, r, h, count):
    """Bundled reed tips protrude below the roof. Copper hoops bind the ridge."""
    for i in range(count):
        t = i*tau/count
        u, v = sin(t)*r, cos(t)*r
        for j in range(3):
            a = 1.032-j*.278
            with finish("Timber"):
                taper((x+u*a, y+h*(1-a)+rand(-.08, .02), z+v*a),
                      (x+u*(a-.329), y+h*(1.304-a), z+v*(a-.329)),
                      r*.056, r*.037, pick(marsh._REEDS), 5)
    drum(x, z, y+h-.18, .082, r*.171, m.brass, 12)


def _slate(x, y, z, r, h):
    """Staggered pointed shakes following the concave slope of the living roof."""
    for row in range(5):
        a = row/6
        n = 30-4*row
        for j in range(n):
            angle = (j+(row%2)*.5)*tau/n
            def tile(k, f, extra=0):
                t = angle+tau*k/n
                radius = r*(1-f)**1.53+.035+extra
                return x+radius*sin(t), y+f*h, z+radius*cos(t)
            p = tile(0, a-.037)
            u, v = tile(-.49, a), tile(.49, a)
            l, b = tile(-.49, a+.18), tile(.49, a+.18)
            q = tile(0, a+.057, .072)
            tint = pick(wood._SLATE)
            for f, g in ((u, p), (p, v), (v, b), (b, l), (l, u)):
                m.face([f, g, q], tint)
            m.face([l, b, v, p, u], m.post)
            m.beam(p, q, .033, m.timber)


def _ring(r, y, n, wet, z=0):
    """Sloped coping stones and a drip bead over the joints."""
    for i in range(n):
        t = i*tau/n
        u, v = r*sin(t), z+r*cos(t)
        m.strip((u, y, v), (u, y+.224, v), pick(marsh._BLOCK if wet else m.granite),
                [(0, .741*r*tau/n), (.68, .741*r*tau/n), (1, .637*r*tau/n)],
                4, tau/8+t, .017)
        if not i%2:
            tuft(u, y+.186, v, rand(.24, .38), marsh._MOSS if wet else wood._MOSS, 6)


def _grove(r, y, h, count, wet):
    """Overgrown buttress roots with leafy shoots on either side of the path."""
    for i in range(count):
        t = .516 + (tau-1.032)*i/(count-1)
        u, v = r*sin(t), r*cos(t)
        limb([(u*.731, y+h, v*.731, .075), (u*.85, y+h*.41, v*.85, .125),
              (u, y+.057, v, .155), (u*1.065, y+.011, v*1.065, .064)], m.bark)
        tuft(u, y+.069, v, rand(.28, .504), marsh._MOSS if wet else wood._MOSS, 6)


def _longhouse(wing, up):
    """Fretted timber arches over each stall, layered slate and ridge guards."""
    scale = .628 if wing else .869
    first = len(m.faces)
    for s in (-1, 1):
        for j in range(5):
            x = (j-2)*1.569
            _arch(x, .35, s*1.633, 0, 1.569, 2.67, False)
            if j != 2:
                _balcony((x-.789, .351, s*1.663), (x+.789, .351, s*1.663), .51, False)
        for i in range(6):
            x = (i-2.5)*1.569
            _trail(x, 2.965, s*1.694, 0, rand(.42, 1.28), False)
        if not wing:
            for j in range(6):
                a, b = j/7, (j+1)/7
                def course(u, v, lift):
                    return u*4.582, 2.962+1.398*(1-v)**1.43+.58*u**4+lift, s*v*2.23
                for i in range(24):
                    u, v = i/12-1, (i+1)/12-1
                    front = [course(u,b,.164), course(v,b,.164)]
                    m.face([course(u,a,.056), *front, course(v,a,.056)][::s], pick(wood._SLATE))
                    m.face([front[0], course(u,b,.081), course(v,b,.081), front[1]][::s], m.post)
                    m.beam(course(u,a,.065), front[0], .031, sylvan.foot)
        elif not up:
            for j in range(6):
                x = s*(.437+(j+.5)*4.235/6)
                y = 3.02+2.308*((j+.5)/6)**2
                m.beam((x-.353*s, 3.02+2.308*(j/6)**2, 2.093), (x, y-.65, 2.093), .093, sylvan.trim)
                m.beam((x, y-.65, 2.093), (x+.353*s, 3.02+2.308*((j+1)/6)**2, 2.093), .093, sylvan.trim)
    for i in range(first, len(m.faces)):
        p, tint, pigment = m.faces[i]
        m.faces[i] = (np.asarray(p)*scale+(0, 0, -.141), tint, pigment)


def _bower(mantis, up):
    """Flowers climbing the bower or the calyx around each luminous cocoon."""
    n = 6 if mantis else 5
    for i in range(n):
        t = 1.165+i*.791 if mantis else .871+i*1.131
        x, z = (1.876*sin(t), 1.771*cos(t)) if mantis else (1.414*sin(t), 1.414*cos(t))
        h = 3.473-1.22*cos(t) if mantis else 2.24
        for k in range(3):
            previous = (x, .06, z)
            for j in range(8):
                phase = tau*k/3+.72*j
                r = 1+.17*sin((j+1)*tau/16)
                p = (x*r+.178*cos(phase), h*(j+1)/8, z*r+.178*sin(phase))
                taper(previous, p, .047, .041, pick(marsh._MOSS if mantis else wood._HEWN), 5)
                if j%2:
                    spray(np.array(p), phase, .39, .15, marsh._MOSS if mantis else wood._CROWN, 6)
                previous = p
        for k in range(4):
            t = k*tau/4
            _trail(x+.136*sin(t), h-.238, z+.136*cos(t), t, rand(.42, .95), mantis)
    if mantis:
        _ring(1.21, .132, 22, True)
    elif up:
        _slate(0, 4.295, -.31, 1.262, 1.186)
    else:
        _grove(1.67, 0, .91, 13, False)
        # A low braided enclosure for the nesting buds.
        _ring(1.284, .032, 26, False)
        for i in range(10):
            a, b = .506+.526*i, .506+.526*(i+1)
            _balcony((1.284*sin(a), .133, 1.284*cos(a)),
                     (1.284*sin(b), .133, 1.284*cos(b)), .563, False)


def _court(druid):
    """Petalled inlaid floor with silver and bronze radial seams."""
    r = 3.069 if druid else 2.759
    for i in range(16):
        t = tau*i/16
        for s in (-1, 1):
            p = None
            for j in range(7):
                angle = t+s*.154*sin(tau*j/12)
                radius = (.346+.056*j)*r
                q = radius*sin(angle), .254, radius*cos(angle)
                if p:
                    m.beam(p, q, .043, m.brass if druid else m.iron)
                p = q
        m.rod((r*.533*sin(t), .24, r*.533*cos(t)),
              (r*.533*sin(t), .281, r*.533*cos(t)), .134, m.brass, 8)
    _grove(r*.915, 0, .544, 16, False)
    _ring(.741*r, .097, 34, False)


def _tower(wyvern, up):
    r = 2.182 if wyvern else 3.194
    h = 4.074 if wyvern else 2.046
    floors = (3 if up else 2) if wyvern else 1
    for floor in range(floors):
        y = floor*h
        for i in range(10):
            t = tau*i/10
            a = t+tau/20
            x, z = r*sin(a), r*cos(a)
            if floor==0 or not up:
                _arch(.951*r*sin(t), y, .951*r*cos(t), t, r*.618, h, True)
            if floor:
                _balcony((x, y+.21, z), (r*sin(t-tau/20), y+.21, r*cos(t-tau/20)), .653, True)
            _trail(x, y+h, z, a, rand(.58, 1.42), True)
            for j in range(1 if wyvern and up else 3):
                drum(x, z, y+h*(.62+.055*j), .079, .325, swamp.trim, 8)
    if not wyvern:
        _ring(3.434, 2.032, 48, True)
        _grove(3.456, 0, 1.168, 28, True)
        for i in range(5 if up else 10):
            t = i*tau/10
            _trail(3.36*sin(t), 2.194, 3.36*cos(t), t, rand(.417, .923), True)


def _den(name, up):
    """Two weathered pilasters, a carved soffit and the den's outer shutters."""
    for s in (-1, 1):
        x = s*1.394
        for i in range(8):
            t = tau*i/8
            u, v = x+.315*sin(t), 1.228+.315*cos(t)
            m.strip((u, .052, v), (u, 1.326, v), pick(marsh._BLOCK),
                    [(0, .124), (.24, .093), (.91, .073), (1, .121)], 6)
        for i in range(8):
            a = (.5+i)*tau/32
            _trail(s*1.433*sin(a), 1.389+1.433*cos(a), 1.472, s*.437, rand(.392, .746), True)
        if up and name != "gorgon":
            for j in range(7):
                x = s*(.089+.163*j)
                m.strip((x, .086, 1.128), (x, 2.104-.363*x*x, 1.128), pick(wood._BARK),
                        [(0, .083), (.75, .079), (1, .067)], 5)
                for y in (.378, 1.491):
                    m.rod((x, y, 1.189), (x, y, 1.293), .071, m.brass, 7)
            for y in (.378, 1.491):
                m.box(.592*s, y-.082, 1.226, 1.131, .154, .059, m.iron)
            # Forged diamonds cross the door planks and frame the lock plate.
            for i in range(3):
                x = s*(.246+.34*i)
                for j in range(4):
                    y = .483+.261*j
                    for side in (-1, 1):
                        mid = (x+.16*side, y, 1.241)
                        for k in (-1, 1):
                            m.beam(mid, (x, y+.131*k, 1.241), .046, m.brass)
                    m.rod((x, y, 1.179), (x, y, 1.303), .064, bone, 6)
            for i in range(6):
                drum(s*1.097, 1.242, .149+i*.28, .272, .133, m.iron, 8)
                drum(s*1.097, 1.242, .149+i*.28, .054, .176, m.brass, 8)
        for j in range(10):
            a = j*tau/40
            x = s*1.444*sin(a)
            y = 1.389+1.444*cos(a)
            m.rod((x, y, 1.371), (x, y, 1.571), .118, m.brass, 7)
    _grove(2.223, 0, 1.274, 20, True)


def civic(forest, level):
    if forest:
        for i in range(3):
            x = -1.63+(i-1)*1.627
            _arch(x, 6.63, 3.23, 0, 1.627, 3.925, False)
            _balcony((x-.817, 6.734, 3.341), (x+.817, 6.734, 3.341), .853, False)
        for s in (-1, 1):
            if level < 4:
                _gallery(-1.63+s*5.877, 5.619, -.84, 2.454, 2.291, False, False, level==2)
    else:
        for i in range(6):
            x = -4.149+1.66*i
            if level < 4:
                _trail(x, 4.193, 3.068, 0, rand(.566, 1.371), True)
            drum(x, 2.756, 1.929, .124, .376, swamp.trim, 10)
            if i and level < 4:
                _arch(x-.83, .171, 2.866, 0, 1.66, 3.383, True)
            if i and level==2:
                _balcony((x-1.66, 4.247, 3.128), (x, 4.247, 3.128), .809, True)


def dress(name, up):
    if name in ("pixie", "mantis"):
        _bower(name=="mantis", up)
    elif name in ("blade-dancer", "druid"):
        _court(name=="druid")
    elif name in ("hunter", "pegasus"):
        _longhouse(name=="pegasus", up)
    elif name=="satyr":
        _gallery(0, .039, -.327, 1.897, 2.236, False, not up, not up)
        _slate(0, 2.275, -.327, 2.163, 2.032)
    elif name=="moon-doe":
        _gallery(0, .117, -.687, 2.016, 2.418, False)
        _ring(1.134, .057, 24, False, .731)
        if up:
            _slate(0, 2.535, -.687, 2.298, 2.159)
            for i in range(8):
                t = i*tau/8
                _trail(2.069*sin(t), 2.539, 2.069*cos(t)-.687, t, .719, False)
    elif name=="treant":
        for s in (-1, 1):
            x = -.21+s*1.812
            if up:
                _gallery(x, 6.697, -.521, 1.35, 1.782, False, False)
            else:
                for i in range(7):
                    a = i*tau/7
                    u, v = x+1.119*cos(a), -.39+1.621*sin(a)
                    h = 6.136+1.706*sin(i*2.514)
                    for j in range(4):
                        _trail(u, h, v, j*tau/4, rand(1.23, 2.14), False)
        _grove(2.797, 0, 2.168, 19, False)
    elif name=="fire-bird":
        _ring(2.038, 4.348, 28, False)
        _grove(2.417, 0, 2.111, 21, False)
        for i in range(11):
            a = i*tau/11
            _trail(2.027*sin(a), 4.121, 2.027*cos(a), a, rand(.932, 1.973), False)
            if up:
                _arch(1.69*sin(a), 1.691, 1.69*cos(a), a, 1.097, 2.583, False)
    elif name=="shaman":
        _gallery(0, .93, 0, 1.786, 2.846, True)
        _thatch(0, 3.776, 0, 1.975, 1.554, 53)
        if up:
            _thatch(0, 6.314, 0, 1.353, 1.064, 41)
    elif name in ("kappa", "lizardman"):
        for i in range(10):
            t = (i+.5)*tau/10
            x, z = 2.118*sin(t), 2.118*cos(t)-.792
            if i != 9:
                _balcony((x, 1.371, z), (2.118*sin(t+.628), 1.371, 2.118*cos(t+.628)-.792), .71, True)
            for y in (.22, .39, 1.174):
                drum(x, z, y, .125, .227, m.timber, 8)
            _trail(x, 1.332, z, t, rand(.57, 1.153), True)
        if name=="lizardman":
            _gallery(0, 1.379, -.792, 2.118, 2.171, True, False)
            _thatch(0, 3.55, -.792, 2.342, 1.843, 78)
        else:
            for i in range(9):
                a = (i+1)*tau/10
                x, z = 2.149*sin(a), 2.149*cos(a)-.792
                h = 3.46-.543*cos(a)+.371*sin(a)
                for j in range(5):
                    drum(x, z, 1.589+(h-1.636)*j/5, .097, .291, swamp.trim, 8)
                _trail(x, h, z, a, .814, True)
            _ring(1.583, 1.628, 32, True, -.792)
            for i in range(16):
                t = i*tau/16
                _trail(2.271*sin(t), 1.299, 2.271*cos(t)-.792, t, .798, True)
    elif name in ("wyvern", "hydra"):
        _tower(name=="wyvern", up)
    else:
        _den(name, up)
