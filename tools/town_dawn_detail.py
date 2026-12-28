"""Architectural carving and craft fittings for the Dawn Covenant quarters."""
from math import cos, sin, tau

import town_academy as north
import town_haven as parish
from site_architecture import drum, taper
from site_art import finish, m, pick, rand


def lamp(x, y, z, r, cold=False):
    """Octagonal shrine lamps. Open bronze cage around a glass taper."""
    with finish('Alloy'):
        m.strip((x, y, z), (x, y+4*r, z), m.iron,
                [(0, 1.07*r), (.11, 1.07*r), (.18, .77*r), (.68, .77*r),
                 (.72, 1.22*r), (.81, 1.22*r), (1, .21*r)], 8)
        for i in range(8):
            a = i*tau/8
            drum(x+.84*r*sin(a), z+.84*r*cos(a), y+.52*r, 2.45*r, .093*r, m.brass, 5)
        taper((x, y+3.89*r, z), (x, y+4.91*r, z), r*.28, r*.075, m.brass)
    with finish('Glow'):
        drum(x, z, y+.74*r, 1.99*r, .813*r, '99d6ff' if cold else 'ffb75a', 8)


def ring(x, z, y, radius, width, colour, bays=24):
    """Fitted stones with narrow joints. Leave the centre open."""
    for i in range(bays):
        a, b = i*tau/bays, (i+.984)*tau/bays
        m.beam((x+radius*sin(a), y, z+radius*cos(a)),
               (x+radius*sin(b), y, z+radius*cos(b)), width, pick(colour))


def cornice(x, z, y, r, stones, n=16):
    """Projecting scalloped ledge on pairs of brackets."""
    ring(x, z, y, r, .17, stones, n)
    ring(x, z, y+.12, r+.04, .096, stones, n)
    for i in range(n):
        a = (i+.5)*tau/n
        u, v = sin(a), cos(a)
        m.beam((x+u*(r-.155), y-.42, z+v*(r-.155)),
               (x+u*(r+.048), y, z+v*(r+.048)), .134, pick(stones))
        m.box(x+u*r, y-.158, z+v*r, .175, .114, .172, pick(stones), .03)


def casement(x, y, z, a, w, h, stones):
    """Leaded panes, layered archivolts and a deep sill around a lancet."""
    def at(u, v, d=.05):
        return x+u*cos(a)+d*sin(a), y+v, z-u*sin(a)+d*cos(a)
    for s in (-1, 1):
        for j in range(4):
            m.beam(at(w*s*.536, j*h*.19), at(w*s*.536, (j+1)*h*.19-.012),
                   .19*w, pick(stones), 1.36)
        m.beam(at(w*s*.58, .766*h), at(0, 1.05*h), .16*w, pick(stones))
        m.beam(at(w*s*.285, .425*h, .021), at(0, .66*h, .021), w*.049, m.iron)
    m.beam(at(-.735*w, 0), at(.735*w, 0), w*.21, pick(stones), 1.63)
    m.beam(at(0, .078*h, .021), at(0, .845*h, .021), w*.052, m.iron)
    for f in (.345, .645):
        m.beam(at(-.454*w, f*h, .021), at(.454*w, f*h, .021), w*.05, m.iron)


def door(z, w, stones):
    """Twin colonnettes, voussoirs, projecting keystone and iron scroll hinges."""
    r, y = w*.5, w*1.28
    m.arch(0, y, z+.19, r*1.34, 17, stones, .111*w)
    m.box(0, y+.55*w, z+.27, w*.19, w*.247, .21, pick(stones), .025)
    for s in (-1, 1):
        x = w*s*.656
        m.strip((x, 0, z+.224), (x, y, z+.224), pick(stones),
                [(0, .16), (.16, .16), (.21, .095), (.83, .095), (.9, .15), (1, .15)], 8)
        for f in (.35, .75):
            for i in range(5):
                m.rod((w*s*(.124+i*.074), .28+y*f+.05, z+.14),
                      (w*s*(.124+i*.074), .28+y*f+.05, z+.179), .027, m.brass, 5)
        for j in range(6):
            m.box(x, .1+j*(y-.15)/6, z+.102, .21, (y-.15)/6-.015, .27, pick(stones))
        for i in range(3):
            m.box(w*s*.719, i*.12, z+.41-i*.095, .178, .12, .23, pick(stones))


# Full width and depth of the walls, wall plate, roof rise, centre, side bay count.
_NAVES = {
    'footman': (2.71, 3.61, 2.94, 1.24, -.35, 3),
    'zealot': (3.39, 3.84, 3.84, 2.05, -.34, 3),
    'monk': (5.76, 10.1, 5.44, 3.15, -.31, 8),
    'paladin': (3.79, 3.84, 3.97, 1.69, -.27, 3),
    'lancer': (3.72, 2.14, 2.47, 1.29, -1.11, 3),
    'gremlin': (3.33, 3.76, 2.82, 1.28, -.52, 3),
    'naga': (3.01, 3.36, 3.52, 1.19, -.36, 3),
}


def aisle(key, stones):
    w, d, h, rise, z, bays = _NAVES[key]
    timber = key in ('footman', 'gremlin', 'lancer')
    for s in (-1, 1):
        x = w*.5*s
        for i in range(bays):
            mid = z+d*((i+.5)/bays-.5)
            casement(x, h*.44, mid, s*tau/4, min(.49, d/bays*.56), h*.42, stones)
            for j in range(3):
                u = mid+d*(j-1)/(bays*3)
                for k in range(2 if timber else 4):
                    m.box(x, .54+k*.16*h/2, u, .094, .08*h-.018,
                          d/(bays*3)-.015, pick((m.bark, m.post)) if timber else pick(stones))
                m.beam((x, h-.04, u), (x+s*.21, h-.24, u), .113, m.post)
            if timber:
                m.beam((x*1.04, h*.37, mid), (x*1.04, h*.85, mid-d*.5/bays), .105, m.post)
        for side in (-1, 1):
            edge = z+(d/2+.24)*side
            for j in range(7):
                t = (j+.5)/7
                m.beam(((x+.22*s)*(t-.069), h+(1-t+.069)*rise, edge),
                       ((x+.22*s)*(t+.069), h+(1-t-.069)*rise, edge),
                       .154, pick((m.bark, m.post)) if timber else pick(stones))
        # Bronze eave channel with a return spout.
        m.rod((x+s*.22, h-.025, z-d/2-.23), (x+s*.22, h-.025, z+d/2+.23), .083, m.iron, 7)
        m.rod((x+s*.22, h, z-d/2), (x+s*.15, .16, z-d/2), .082, m.iron, 7)
        for j in range(4):
            drum(x+s*(.15+.07*j/4), z-d/2, .38+(h-.74)*j/3, .084, .115, m.brass, 7)


def arcade(r, y, stones, n=8, start=1):
    """Open arcades between the standing columns, stepping around the shrine."""
    for i in range(start, n-start):
        a, b = i*tau/n, (i+1)*tau/n
        u, v = r*sin(a), r*cos(a)
        dx, dz = r*sin(b)-u, r*cos(b)-v

        def point(t, drop):
            return u+dx*t, y-drop-.56+.56*sin(t*tau/2), v+dz*t

        for j in range(10):
            m.beam(point(j/10, .055), point((j+.99)/10, .055), .15, pick(stones))
            m.beam(point(j/10, .176), point((j+1)/10, .176), .052, m.brass)
        m.beam((u, y, v), (u+dx, y, v+dz), .16, pick(stones))


def rail(r, height, stones, start=2, base=.67, centre=0):
    """Stone parapet interrupted at the entry to the terrace."""
    for i in range(start, 24-start):
        a, b = i*tau/24, (i+1)*tau/24
        x, z = centre+r*sin(a), r*cos(a)
        u, v = centre+r*sin(b), r*cos(b)
        for j in range(2):
            t = j*.5
            px, pz = x*(1-t)+u*t, z*(1-t)+v*t
            m.strip((px, base, pz), (px, height, pz), pick(stones),
                    [(0, .088), (.23, .084), (.49, .054), (.78, .074), (1, .063)], 6)
        m.beam((x, height, z), (u, height, v), .133, pick(stones))
        m.beam((x, base+.042, z), (u, base+.042, v), .19, pick(stones))


def chain(x, y, z, length, links):
    """Rigging suspended from a crane or anchored to the ladder frame."""
    pitch = length/links
    for i in range(links):
        def link(t):
            d = pitch*.427*cos(t)
            return x+d*(i%2), y-i*pitch+pitch*.71*sin(t), z+d*((i+1)%2)
        for j in range(8):
            m.beam(link(tau*j/8), link(tau*(j+1)/8), pitch*.195, m.iron)


def timber_canopy(x, z, w, h, d, cold):
    """Shingled lean-to stall with braces, planking and a projecting lantern."""
    for s in (-1, 1):
        u = x+w*s/2
        m.box(u, 0, z, .14, h, .14, m.post)
        m.beam((u, h-.24, z+d/2), (u, h+.16, z-d/2), .143, m.bark)
        m.beam((u, h-.63, z), (u-.31*s, h-.21, z), .108, m.timber)
        m.beam((u, h-.67, z), (u, h-.25, z+d*.42), .123, m.post)
        for y in (.22, .82, h-.22):
            drum(u, z, y, .094, .117, m.iron, 8)
    for j in range(4):
        m.beam((x-w/2, h+.15-j*.13, z-d/2+d*j/3),
               (x+w/2, h+.15-j*.13, z-d/2+d*j/3), .119, m.bark)
    for i in range(8):
        u = x+w*(i/7-.5)
        for j in range(3):
            m.shingle((u, h+.24-j*.13, z-d/2+d*j/3),
                      (u, h+.14-j*.13, z-d/2+d*(j+1)/3), w/7, pick(parish.slate))
        m.box(u, 0, z, w*.135, .12, d, pick((m.timber, m.post)))
    m.box(x+w/2, h-.819, z+.12, .261, .087, .382, m.post)
    lamp(x+w/2, h-.75, z+.19, .105, cold)


def masonry(x, z, width, end, rows, stones, base=0):
    """Broken bond with individually pitched stone faces."""
    for k in range(rows):
        y = base+k*(end-base)/rows
        n = round(width/.41)+k%2
        for i in range(n):
            m.box(x+width*((i+.5)/n-.5), y, z, width/n-.012,
                  (end-base)/rows-.013, rand(.139, .193), pick(stones), .037)


def keepers(x, z, height, cold):
    """Two tapering torcheres with octagonal bases, bands and a sheltered light."""
    stones = north.granite if cold else parish.stone
    for s in (-1, 1):
        u = s*x
        m.strip((u, 0, z), (u, height, z), pick(stones),
                [(0, .28), (.18, .27), (.31, .154), (.83, .14), (.96, .236), (1, .236)], 8)
        for i in range(8):
            a = tau*i/8
            drum(u+.146*sin(a), z+.146*cos(a), .28*height, .61*height, .038, m.brass, 5)
        for f in (.31, .84):
            drum(u, z, f*height, .084, .198, m.iron, 8)
        lamp(u, height, z, .185, cold)


def haven_details(key, up):
    stone = parish.stone
    if key in _NAVES:
        aisle(key, stone)
    if key in ('footman', 'pikeman', 'zealot', 'monk', 'paladin'):
        z, w = {'footman': (1.48, 1.06), 'pikeman': (1.32, 1.02), 'zealot': (1.61, 1.57),
                'monk': (7.59, 1.49), 'paladin': (1.66, 1.47)}[key]
        door(z, w, stone)
    if key == 'footman':
        for s in (-1, 1):
            masonry(s*.991, 1.456, .61, 1.236, 5, stone)
        timber_canopy(.01, 1.86, 1.59, 2.58, .92, False)
        masonry(0, -2.153, 2.71, 2.81, 9, stone)
        if up:
            keepers(.736, 2.16, 1.17, False)
            cornice(-.92, -.97, 4.12, .91, stone)
            cornice(-.92, -.97, 4.88, .94, stone)
    elif key == 'pikeman':
        for s in (-1, 1):
            for k in (-1, 1):
                casement(s*1.61, 1.17, k*.741-.35, s*tau/4, .29, 1.22, stone)
        # Tiled guard walk beneath the crenels, deep scuppers around the lip.
        for s in (-1, 1):
            for j in range(7):
                x = (j-3)*.463
                for z in (-1.99, 1.31):
                    m.box(x, 3.27, z, .45, .154, .37, pick(stone), .02)
                    m.box(x, 2.85, z, .28, .411, .307, pick(stone), .02)
                if s == 1:
                    for k in range(7):
                        m.box(x, 3.387, -.35+(k-3)*.43, .449, .083, .418, pick(stone))
                m.box(s*1.63, 2.84, x-.35, .29, .41, .32, pick(stone), .04)
            for i in range(5):
                m.box(s*1.51, 3.91, -.35+(i-2)*.741, .416, .121, .46, pick(stone), .022)
            for z in (-1.94, 1.24):
                lamp(1.51*s, 4.02, z, .14)
        masonry(0, -1.979, 3.11, 2.78, 10, stone)
        if up:
            keepers(.83, 2.07, 1.71, False)
            for y, r in ((4.31, 1.35), (5.09, 1.41)):
                cornice(0, -.53, y, r, stone)
    elif key in ('zealot', 'monk', 'paladin'):
        if key == 'zealot':
            masonry(0, -2.258, 3.33, 3.81, 12, stone)
        elif key == 'paladin':
            masonry(0, -2.189, 3.77, 3.94, 13, stone)
            for s in (-1, 1):
                m.arch(1.56*s, 2.11, 2.104, .587, 17, stone, .108)
        elif not up:
            for s in (-1, 1):
                masonry(2.07*s, 4.74, 1.32, 1.19, 5, stone)
        for s in (-1, 1):
            if key == 'zealot':
                casement(s*1.29, 1.34, 1.58, 0, .38, 1.84, stone)
                if up:
                    cornice(s*1.43, -.31, 5.19, .74, stone)
            if key == 'monk':
                casement(s*2.06, 1.23, 4.75, 0, .77, 3.01, stone)
                if up:
                    cornice(2.42*s, -3.49, 6.95, 1.12, stone)
            if key == 'paladin':
                cornice(1.57*s, 1.37, 4.24, .81, stone)
        if key == 'paladin' and up:
            cornice(0, -1.17, 5.52, 1.17, stone)
    elif key == 'lancer':
        for s in (-1, 1):
            for j in range(5):
                m.barrel(1.695*s, .276+j*.321, .159)
        masonry(0, -2.178, 3.71, 2.39, 9, stone)
        keepers(1.197, 2.17, 1.06, False)
        for i in range(8):
            for j in range(9):
                m.box((i-3.5)*.352, .004, .272+j*.236, .34, rand(.057, .109),
                      .224, pick(stone), .036)
        for s in (-1, 1):
            timber_canopy(s*1.09, .43, 1.54, 2.18, 1.07, False)
            for j in range(5):
                x = 2.066*s
                z = j*.53
                m.beam((x, .41, z), (x, 1.14, z+.385), .114, m.bark)
                for y in (.524, 1.147):
                    m.rod((x, y, z), (x+s*.131, y, z), .053, m.brass, 6)
        if up:
            cornice(-1.49, -1.13, 3.79, .947, stone)
    elif key == 'archer':
        for s in (-1, 1):
            for t in (-1, 1):
                m.box(3*s, .053, -.38+.084*t, .23, .62, .094, m.iron)
                for j in range(4):
                    m.rod((3*s, .15+.143*j, -.38), (3*s, .15+.143*j, -.38+.172*t),
                          .041, m.brass, 6)
        for j in range(19):
            x = (j-9)*.326
            m.box(x, 0, .524, .315, .158, .185, m.post, .041)
            m.rod((x, .087, .58), (x, .087, .64), .039, m.iron, 6)
            for s in (-1, 1):
                m.box(x, 1.95, -.38+s*.109, .171, .26, .057, m.iron)
        for s in (-1, 1):
            for k in range(3):
                x = s*(2.34+.31*k)
                for y in (.22, 1.93):
                    m.box(x, y, -.35, .26, .21, .22, m.post, .026)
        # Bow limbs and woven straw stoppers on each of the target edges.
        for centre in (-1.65, 0, 1.65):
            for i in range(32):
                a, b = tau*i/32, tau*(i+1)/32
                x, y = centre+.643*sin(a), 1.1+.643*cos(a)
                u, v = centre+.643*sin(b), 1.1+.643*cos(b)
                for j in range(3):
                    m.beam((x, y, -.219+j*.047), (u, v, -.219+j*.047), .048,
                           pick(('976430', 'c5a35b', 'ae8155')))
                if not i%2:
                    m.beam((x, y, -.279), (x, y, -.066), .068, m.bark)
        if up:
            for s in (-1, 1):
                for i in range(18):
                    m.box((i-8.5)*.331, 2.09, -.14+s*.745, .315, .152, .144, m.bark, .044)
            for i in range(18):
                x = (i-8.5)*.331
                for s in (-1, 1):
                    m.beam((x, 2.185, -.14+s*.763), (x, 2.525, -.14), .108, m.bark)
                    for j in range(5):
                        m.shingle((x, 2.59-.067*j, -.14+s*.148*j),
                                  (x, 2.545-.067*j, -.14+s*.148*(j+1)), .31, pick(parish.slate))
            for s in (-1, 1):
                lamp(s*3, 1.48, -.07, .128)
                m.box(s*3, 1.37, -.19, .294, .115, .54, m.post)
    elif key == 'griffin':
        for i in range(18):
            a = tau*i/18
            m.stone(1.63*sin(a), 2.53, 1.63*cos(a), .279, .859, pick(m.granite))
        cornice(0, 0, 3.61, 1.53, (m.bark, m.post), 22)
        ring(0, 0, 3.27, 1.42, .189, (m.bark, m.timber))
        for i in range(12):
            a = tau*i/12
            m.beam((.96*sin(a), 1.07, .96*cos(a)), (1.55*sin(a), 3.61, 1.55*cos(a)), .19, m.post)
            m.stone(1.21*sin(a), 1.11, 1.21*cos(a), .489, 1.86, pick(m.granite))
        rail(1.48, 4.37, (m.bark, m.post), base=3.79)
        for s in (-1, 1):
            m.beam((s*.48, 3.74, 1.57), (s*.48, 4.47, 1.57), .16, m.post)
            lamp(s*.48, 4.47, 1.57, .146)
            for i in range(11):
                m.rod((s*.48, i*.34, 2.48-i*.074), (s*.568, i*.34, 2.48-i*.074), .054, m.iron, 5)
    elif key == 'radiant-spirit':
        for i in range(1, 8):
            a = tau*i/8
            for k in range(8):
                b = tau*k/8
                drum(1.99*sin(a)+.21*sin(b), 1.99*cos(a)+.21*cos(b), .87,
                     (2.94-1.42*cos(a))*.807, .047, m.brass, 6)
        ring(0, 0, 1.53, .533, .133, stone)
        ring(0, 0, .89, .454, .14, stone)
        rail(2.22, 1.38, stone)
        cornice(0, 0, 2.05, 1.04, stone)
        for s in (-1, 1):
            lamp(s*1.11, 1.43, 1.923, .143)
        if up:
            arcade(1.95, 2.11, stone)
            rail(1.71, 1.31, stone, start=6)
            for s in (-1, 1):
                cornice(1.49*s, -1.09, 5.94, .237, stone, 10)


def academy_details(key, up):
    stone = north.granite
    if key in _NAVES:
        aisle(key, stone)
    if key in ('gremlin', 'sorcerer', 'naga', 'gargoyle'):
        z, w = {'gremlin': (1.39, 1.17), 'sorcerer': (1.68, 1.32),
                'naga': (1.36, 1.54), 'gargoyle': (1.88, 1.35)}[key]
        door(z, w, stone)
    if key == 'sorcerer':
        keepers(.939, 1.87, 1.27, True)
        cornice(0, -.22, 4.77, 2.16, stone, 24)
        for i in range(12):
            a = (i+.5)*tau/12
            casement(1.79*sin(a), 1.415, -.22+1.79*cos(a), a, .537, 2.39, stone)
        if up:
            for s in (-1, 1):
                cornice(1.83*s, -.74, 5.84, .757, stone)
    elif key == 'gremlin':
        masonry(0, -2.4, 3.33, 2.76, 11, stone)
        for i in range(12):
            a = (i+.5)*tau/12
            if cos(a) < .68:
                casement(.74+.931*sin(a), 1.352, -.51+.931*cos(a), a, .278, 2.28, stone)
        cornice(.74, -.51, 4.55, 1.136, stone)
        for s in (-1, 1):
            m.box(1.43*s, 1.33, 1.55, .318, .15, .55, m.post)
            lamp(1.43*s, 1.47, 1.722, .136, True)
    elif key == 'gargoyle':
        for i in range(8):
            a = (i+.5)*tau/8
            m.box(1.85*sin(a), 4.86, 1.85*cos(a), .472, .131, .478, north.snow, .023)
        keepers(1.07, 1.817, 1.45, True)
        cornice(0, 0, 4.08, 2.17, stone, 24)
        cornice(0, 0, .62, 1.95, stone, 24)
        rail(1.99, 4.82, stone, base=4.31)
        for i in range(1, 8):
            a = i*tau/8
            casement(1.71*sin(a), 1.12, 1.71*cos(a), a, .66, 1.94, stone)
        if up:
            cornice(0, -.89, 6.66, .978, stone)
    elif key in ('djinn', 'snow-maiden'):
        if key == 'djinn':
            arcade(2.06, 3.05, stone)
            ring(0, 0, 3.15, 2.04, .192, stone)
            ring(0, 0, 3.23, 2.09, .11, (north.snow,))
            rail(2.13, 1.1, stone)
            for s in (-1, 1):
                lamp(1.066*s, 1.13, 1.84, .13, True)
        else:
            for i in range(4, 14, 2):
                a = tau*i/16
                drum(1.47*sin(a), 1.47*cos(a), .67, 1.14, .106, north.marble, 8)
            arcade(1.47, 1.79, stone, n=16, start=3)
            rail(2.03, 1.19, stone, start=3)
        for s in (-1, 1):
            for j in range(12):
                a = s*(j+.5)*tau/24
                for k in range(3):
                    x, z = (1.17+.27*k)*sin(a), (1.17+.27*k)*cos(a)
                    m.strip((x, .66, z), (x, .72, z), pick(stone),
                            [(0, .159), (1, .143)], 6)
    elif key == 'dwarf':
        masonry(0, -2.224, 3.38, 2.1, 9, stone)
        keepers(.879, 1.87, .92, False)
        # Firebrick courses over the vault with a windbreak on the cold side.
        for s in (-1, 1):
            for j in range(18):
                a, b = tau*j/72, tau*(j+.986)/72
                for k in range(8):
                    z = -2.02+k*.416
                    m.beam((1.69*s*cos(a), 2.1+1.69*sin(a), z),
                           (1.69*s*cos(b), 2.1+1.69*sin(b), z), .125, pick(stone), 3.24)
            for j in range(5):
                m.box(s*1.13, j*.34, 1.38, .32, .33, .244, pick(stone), .042)
        m.arch(0, 1.73, 1.48, 1.11, 19, stone, .174)
        if up:
            for s in (-1, 1):
                chain(s*1.89, 2.12, 1.19, 1.84, 16)
                m.box(1.89*s, 2.08, 1.19, .32, .18, .41, m.iron)
    elif key == 'iron-golem':
        rail(1.83, 1.18, stone, 3, .532, -1.13)
        for i in range(22):
            a = tau*i/22
            x, z = -1.13+1.992*sin(a), 1.992*cos(a)
            for k in range(4):
                drum(x, z, .12*k, .112, .21, pick(stone), 7)
        for z in (-.81, .81):
            m.wheel(2.13, 1.17, z, .613)
            m.rod((2.13, 1.17, 0), (2.13, 1.17, z), .137, m.iron, 7)
        cornice(-1.13, 0, .52, 2.1, stone, 24)
        for z in (-.175, .175):
            chain(-3.82, 8.29, z, 3.26, 19)
        for j in range(4):
            h = j*1.67
            for s in (-1, 1):
                for i in range(5):
                    m.box(2.18+.766*s, h, (i-2)*.527, .087, .718, .083, m.post)
                m.box(2.18+.766*s, h+.659, 0, .097, .112, 2.32, m.post)
            for k in range(5):
                m.beam((1.64, h+k*.33, 1.22), (2.12, h+k*.33, 1.22), .076, m.timber)
            for x in (1.64, 2.12):
                m.box(x, h, 1.22, .081, 1.74, .09, m.post)
    elif key == 'naga':
        if not up:
            masonry(0, -2.041, 3.01, 3.41, 12, stone)
            for s in (-1, 1):
                for i in range(9):
                    m.box(1.57*s, i*.375, -.78, .553, .363, .539, pick(stone), .038)
                cornice(s*1.57, -.78, 3.37, .334, stone, 12)
                lamp(s*1.57, 3.48, -.78, .211, True)
        keepers(.863, 1.814, 1.126, True)
    elif key == 'colossus':
        keepers(1.937, 2.93, 1.66, True)
        for i in range(14):
            for j in range(14):
                x, z = (i-6.5)*.426, (j-6.5)*.426
                if abs(x)>1.68 or abs(z+.67)>1.68:
                    m.box(x, .581, z, .413, .071, .414, pick(stone), .032)
        masonry(0, -2.359, 3.31, 3.79, 10, stone, .624)
        # Channelled shafts, sculpted capitals and a high blue frieze.
        for s in (-1, 1):
            for i in range(6):
                u = (i-2.5)*1.12
                for x, z in ([(u, s*2.79), (s*2.79, u)] if 0 < i < 5 else [(u, s*2.79)]):
                    for j in range(8):
                        a = tau*j/8
                        m.rod((x+.189*sin(a), 1.03, z+.189*cos(a)),
                              (x+.162*sin(a), 3.32, z+.162*cos(a)), .032, north.marble, 5)
                    m.box(x, 3.618, z, .654, .219, .654, north.marble, .026)
                    m.box(x, .59, z, .65, .21, .65, pick(stone), .036)
            for j in range(18):
                k = (j-8.5)*.34
                for x, z in ((3.28*s, k), (k, 3.28*s)):
                    m.box(x, 3.76, z, .272, .184, .272, pick(stone), .033)
                    m.box(x, 3.94, z, .325, .099, .325, north.snow)


def council(town, level):
    if level == 2:
        keepers(1.236, 3.694 if town == 'academy' else 2.839, 2.52, town == 'academy')
    if town == 'academy':
        h = (0, 0, 3.46, 4.31, 5.32)[level]
        cornice(0, -.32, 9.65+h-.11, 2.92, north.granite, 24)
        if level < 4:
            for i in range(12):
                a = (i+.5)*tau/12
                casement(2.39*sin(a), 9.65+h*.29, -.32+2.39*cos(a), a, .726, h*.49, north.granite)
            cornice(3.05, 2.85, 11.19 if level == 2 else 12.59, 1.59, north.granite)
    else:
        y = 8.82 if level == 2 else 10.83
        for s in (-1, 1):
            for j in range(9):
                k = (j-4)*.635
                casement(k, y+.48, -.41+2.928*s, tau/4*(1-s), .315, .99, parish.stone)
                if level < 4:
                    casement(2.88*s, y+.48, -.41+k, tau/4*s, .315, .99, parish.stone)
