"""Town-screen outer wards in plot_fort space (+Z approach, Y up).

The front curtain is broken at the corresponding hall entrance. The two
back corners share the hall's rock ledge. At 2560×1440 the surrounds span
~600×300–460 px, targeting 10k triangles per fort, hard cap 20k.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, canopy, drum, dungeon, haven, inferno,
                               lancet, lantern, necropolis, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew
from site_town_stronghold import stronghold_hide, stronghold_skin
from town_academy import lantern as observatory_tower
from town_dungeon import _spire
from town_haven import lookout
from town_necropolis import _tower as grave_tower


def _watch(x, z):
    """Hide shelter lashed over the lookout floor. Posts splay at the foot."""
    for i in range(6):
        a, b = i*tau/6, (i+1)*tau/6
        u, v = sin(a), cos(a)
        p = x+u*.88, 0, z+v*.88
        taper(p, (x+u*.74, 8.19, z+v*.74), .198, .099, pick((m.post, m.bark)))
        m.rod((x+u*.85, 2.99, z+v*.85), (x+.8*sin(b), 5.94, z+.8*cos(b)), .087, m.timber, 5)
        for y in (3.4, 6.84):
            m.rod((x+u*.89, y, z+v*.89), (x+.89*sin(b), y, z+.89*cos(b)), .103, m.timber, 5)
    drum(x, z, 5.92, .23, 1.074, m.post, 8)
    stronghold_hide(x, 6.73, z+.97, 1.25, 2.31, "a6583b")
    stronghold_skin(x, z, 8.16, 2.12, 1.72, "9e7957", 12)


def _sickle(x, z, h):
    """Metal-bound masonry around a glowing vent with an inward-curving blade."""
    m.strip((x, 0, z), (x, h, z), inferno.foot,
            [(0, 1.63), (.32, 1.35), (.76, 1.31), (.88, 1.62), (1, 1.64)], 10)
    for i in range(10):
        a = i*tau/10
        u, v = sin(a), cos(a)
        lancet(x+u*1.555, h-.97, z+v*1.555, .29, .79, "ce511e", a)
        m.rod((x+u*1.51, 0, z+v*1.51), (x+u*1.32, h*.81, z+v*1.32), .14, inferno.wall, 5)
    for y, r in ((.33, 1.69), (h-1.19, 1.64), (h-.15, 1.69)):
        drum(x, z, y, .143, r, "95604b")
    sign = 1 if x > 0 else -1
    with finish("Alloy"):
        for scale in (1, -.65):
            # The tips curl toward the axis of the tower.
            for i in range(6):
                def point(t):
                    sweep = (.94+1.84*t)*(1-t)**2.4
                    return x+sign*scale*sweep, h+t*5.42*abs(scale), z
                taper(point(i/6), point((i+1)/6), .64-i*.103, .55-i*.103, "513e3e", 7)
    with finish("Glow"):
        drum(x, z, h, .09, .82, inferno.light)


def _gallery(style, x, z, h):
    """The marsh lookouts sit on scavenged columns, the forest ones on living wood."""
    if style == sylvan:
        with finish("Timber"):
            limb([(x, 0, z, 1.11), (x+.27, h*.41, z, .91),
                  (x-.22, h*.61, z, .57), (x, h, z, .9)], "615447", 9)
            for i in range(7):
                a = i*tau/7
                u, v = cos(a), sin(a)
                limb([(x+u*1.31, 0, z+v*1.31, .22), (x+u*.72, 2.1, z+v*.71, .31),
                      (x+u*.54, h*.78, z+v*.54, .17), (x+u*1.33, h, z+v*1.33, .13)], m.post)
    else:
        drum(x, z, 0, h, 1.17, style.foot, 10)
        for j in range(7):
            drum(x, z, j*h/7, h/7-.03, rand(1.22, 1.36), pick((style.wall, "74705c")), 10)
        for i in range(18):
            a = tau*i/18
            spray((x+1.32*sin(a), h-.08, z+1.32*cos(a)), tau/4-a, .21, rand(-1.73, -.31), yew)
    drum(x, z, h-.14, .21, 1.53, style.wall)
    drum(x, z, h, 2.23, .95, "41352c")
    for i in range(8):
        a, b = tau*i/8, tau*(i+1)/8
        u, v = x+1.34*sin(a), z+1.34*cos(a)
        drum(u, v, h, 2.37, .1, m.timber, 6)
        m.rod((u, h+.67, v), (x+1.34*sin(b), h+.67, z+1.34*cos(b)), .066, m.post, 5)
        lancet(x+.959*sin(a), h+.22, z+.959*cos(a), .49, 1.72, style.light, a)
    canopy(style, x, z, h+2.21, 1.81, 3.03)


def _corner(style, x, z):
    rear = z < 0
    height = 11.5 if rear else 10
    if style == haven:
        lookout(x, z, 1.61, 10 if rear else 9, 3.57)
    elif style == academy:
        observatory_tower(x, z, 0, height, 1.41)
    elif style == dungeon:
        _spire(x, z, 1.31, 0, height, height+5.35, 2)
    elif style == necropolis:
        grave_tower(x, z, 2.74, height+1.81)
    elif style == inferno:
        _sickle(x, z, height)
    elif style == stronghold:
        _watch(x, z)
    else:
        _gallery(style, x, z, height-3.11)


def _curtain(style, a, b, depth, side=False):
    """Front and rear walls run along X. The flank walls run along Z."""
    def point(u, y, dz=0):
        return (depth+dz, y, u) if side else (u, y, depth+dz)

    def block(u, y, w, h, d, colour):
        m.box(*point(u, y), d if side else w, h, w if side else d, colour)

    width = b-a
    centre = (a+b)/2
    if style == stronghold:
        with finish("Timber"):
            count = round(width/.41)
            for i in range(count):
                u = a+width*(i+.5)/count
                m.strip(point(u, 0), point(u, rand(3.35, 3.99), rand(-.08, .08)),
                        pick((m.post, "694938", "896047", m.bark)),
                        [(0, .246), (.84, .19), (1, .023)], 5)
            for y in (.63, 2.82):
                for s in (-1, 1):
                    m.rod(point(a, y, s*.24), point(b, y, s*.24), .109, m.timber, 5)
        return
    if style in (sylvan, swamp):
        count = round(width/2.95)
        pitch = width/count
        block(centre, 0, width, .59, 1.1, style.foot)
        block(centre, 3.23, width, .31, .87, style.wall)
        for i in range(count+1):
            u = a+pitch*i
            if style == swamp:
                x, _, z = point(u, 0)
                drum(x, z, .49, 2.84, .39, style.wall)
                block(u, 2.87, 1, .37, 1, style.trim)
                m.stone(*point(u, 3.47), .43, .29, "556535")
            else:
                with finish("Timber"):
                    limb([(*point(u, .44), .4), (*point(u+.18, 1.42), .25),
                          (*point(u, 3.91), .13)], m.post)
            for s in (-1, 1):
                if (i == 0 and s < 0) or (i == count and s > 0):
                    continue
                taper(point(u, 1.81), point(u+s*pitch*.51, 3.34), .18, .085, style.wall)
        return
    top = 5.18 if style == haven else 4.18
    block(centre, 0, width, top, .75, style.wall)
    block(centre, 0, width, .62, 1.16, style.foot)
    block(centre, top-.29, width, .28, 1.14, style.trim)
    count = round(width/1.26)
    for i in range(count):
        u = a+width*(i+.5)/count
        if style in (inferno, dungeon):
            taper(point(u, top-.07), point(u, top+.76), .34, .028, style.foot, 5)
        else:
            block(u, top-.03, .71, rand(.51, .71), .94, style.wall)
        block(u, top-.88, .29, .61, 1.05, style.foot)
        if i%2 == 0:
            block(u, .56, .48, top-1.36, .92, style.wall)
        else:
            block(u, top-2.47, .12, 1.11, .77, "25232a")


def _gate(style, x):
    for s in (-1, 1):
        u = x+s*1.72
        m.box(u, 0, 7, .51, 3.6, .76, style.wall)
        if style in (stronghold, sylvan):
            taper((u, 3.27, 7), (x, 3.8, 7), .23, .13, m.timber)
        else:
            lantern(u, 3.59, 7.31, .193, style.light)
    if style not in (stronghold, sylvan):
        m.arch(x, 2.14, 7, 1.71, 13, (style.wall, style.trim), .28)
    # Planked and strapped leaves under the arch.
    for i in range(-5, 6):
        u = .263*i
        h = 3.65-.25*abs(u) if style in (stronghold, sylvan) else 2.14+(2.59-u*u)**.5
        m.box(x+u, 0, 7, .26, h, .31, pick((m.bark, m.post, m.char)))
    for s in (-1, 1):
        for y in (.61, 2.33):
            m.box(x+s*.74, y, 7.18, 1.33, .17, .082, m.iron)


def build(town):
    style = STYLES[town]
    half = 10 if style == haven else 10.3
    gate = .37 if style == sylvan else 2
    _curtain(style, -half, gate-1.71, 7)
    _curtain(style, gate+1.71, half, 7)
    _gate(style, gate)
    if style == haven:
        lookout(-3, 7, 1.61, 11, 3.57)
    for s in (-1, 1):
        _curtain(style, -7, 7, s*half, side=True)
        for z in (-7, 7):
            _corner(style, s*half, z)
    # The largest halls have their own rear facade between two short returns.
    if style == inferno:
        _curtain(style, -half, -6.7, -7)
        _curtain(style, 7.54, half, -7)
    else:
        _curtain(style, -half, half, -7)
