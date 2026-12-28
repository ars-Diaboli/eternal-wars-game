"""Town-screen outer wards in plot_fort space (+Z approach, Y up).

The gate meets the stairs at Z=7. Keep to the hall's 24–26 × 17–18 m
rock ledge, 10–17 m high. At 2560×1440 the surrounds span ~600×300–460 px,
targeting 16–19.8k triangles, hard cap 20k per level.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, canopy, drum, dungeon, haven,
                               horn, inferno, lancet, lantern, necropolis, shadow,
                               shell, stronghold, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, yew
from site_town_stronghold import stronghold_hide, stronghold_skin
from town_academy import bronze, flag, lantern as observatory_tower, snow
from town_dungeon import _needle, _spire
from town_haven import lookout, pennant
from town_necropolis import _tower as grave_tower
from town_fort_detail import ward


def _watch(x, z, deck):
    """Hide shelter lashed over the lookout floor. Posts splay at the foot."""
    for i in range(6):
        a, b = i*tau/6, (i+1)*tau/6
        u, v = sin(a), cos(a)
        p = x+u*.88, 0, z+v*.88
        taper(p, (x+u*.74, deck+2.27, z+v*.74), .198, .099, pick((m.post, m.bark)))
        m.rod((x+u*.85, deck*.45, z+v*.85), (x+.8*sin(b), deck, z+.8*cos(b)), .087, m.timber, 5)
        for y in (deck*.56, deck+.92):
            m.rod((x+u*.89, y, z+v*.89), (x+.89*sin(b), y, z+.89*cos(b)), .103, m.timber, 5)
    drum(x, z, deck, .23, 1.074, m.post, 8)
    stronghold_hide(x, deck+.81, z+.97, 1.25, 2.31, "a6583b")
    stronghold_skin(x, z, deck+2.24, 2.12, 1.72, "9e7957", 12)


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


def _bulwark(style, x, z, r, h):
    """A low gun platform framed by heavy corbels, open to the sky."""
    m.strip((x, 0, z), (x, h, z), style.wall,
            [(0, 1.05*r), (.38, .85*r), (.83, .84*r), (.95, r), (1, r)], 12)
    drum(x, z, h-.19, .23, r*1.04, style.trim, 12)
    drum(x, z, h+.04, .03, r*.86, style.foot, 12)
    for i in range(12):
        a = i*tau/12
        u, v = r*sin(a), r*cos(a)
        m.beam((x+.73*u, h-1.42, z+.73*v), (x+.94*u, h-.16, z+.94*v), .29, style.foot)
        m.box(x+.88*u, h, z+.88*v, r*.29, .72, r*.29, style.wall)
        if i%2 == 0:
            lancet(x+.871*u, h*.31, z+.871*v, .31, 1.17, shadow, a)


def _haven():
    # Three ascending slate caps and a broad open artillery drum by the lake.
    _bulwark(haven, -10, 7, 2.26, 6.13)
    lookout(-10, -5.73, 1.38, 8.07, 3.34)
    lookout(-3.77, 7, 1.96, 10.31, 4.12)
    lookout(10, -7, 1.71, 9.84, 3.49)
    lookout(10, 7, 1.32, 7.61, 2.98)
    pennant(-10, 11.59, -5.73, 2.51, "f3e7d4")
    # A short length of timber hoarding projects out of the west wall.
    for j in range(7):
        z = -3.2+j*1.17
        m.box(-10.31, 4.66, z, 1.86, 1.1, 1.15, m.post)
        m.box(-11.25, 5.02, z, .04, .41, .73, shadow)
        m.beam((-10.34, 3.01, z), (-11.24, 4.72, z), .18, m.bark)
        for side in (-1, 1):
            m.beam((-10.3, 6.72, z), (-10.3+1.24*side, 5.64, z), .18, haven.roof, 6.57)


def _academy():
    # A low copper half-rotunda faces the lake. The taller visual weight
    # sits across the court on a paired observatory, above the snow line.
    observatory_tower(-10.3, -7, 0, 8.64, 1.25)
    observatory_tower(10.3, -5.74, 0, 12.21, 1.51)
    observatory_tower(10.3, -.82, 0, 8.57, 1.19)
    _bulwark(academy, 10.3, 7, 1.9, 5.12)
    x, z = -9.83, 6.47
    m.strip((x, 0, z), (x, 5.41, z), academy.foot,
            [(0, 2.47), (.76, 2.07), (.88, 2.51), (1, 2.53)], 16)
    for i in range(12):
        a = i*tau/12
        u, v = x+2.13*sin(a), z+2.13*cos(a)
        drum(u, v, 5.41, 2.52, .17, academy.wall, 8)
        for y in (5.41, 7.76):
            drum(u, v, y, .21, .29, bronze, 8)
    drum(x, z, 7.9, .23, 2.51, snow, 16)
    canopy(academy, x, z, 8.12, 2.36, 1.51)
    lantern(x, 5.59, z, .98, academy.light)
    for j in range(4):
        x = -6.62+j*1.83
        m.arch(x, 3.42, 7.47, .83, 9, (academy.trim, snow), .181)
        drum(x-.86, 7.45, .09, 3.38, .19, academy.wall, 8)
        flag(x, 3.75, 7.67, .92, 2.27)


def _necropolis():
    # The long western block steps down into a broken prison and fuel yard.
    grave_tower(-9.75, 5.91, 3.49, 12.59)
    grave_tower(-10.3, -6.37, 2.62, 9.72)
    grave_tower(10.3, -7, 2.61, 11.65)
    for i in range(3):
        x = -7.08+1.72*i
        h = 10.82-i*1.59
        m.box(x, 0, 6.44, 1.76, h, 3.21, necropolis.wall)
        m.box(x, h-.61, 6.44, 2.07, .27, 3.42, necropolis.trim)
        lancet(x, h-4.01, 8.05, .72, 2.77, "3b6068")
        for s in (-1, 1):
            m.box(x+s*.59, h, 7.84, .52, rand(.42, .97), .68, necropolis.wall, .041)
    # Charred supports in the missing eastern corner. Keep the centre hollow.
    for i in range(4):
        for side in (-1, 1):
            x, z = 10.3+side*1.21, 7-i*1.54
            h = rand(5.47, 7.63)
            m.box(x, 0, z, .84, h, .86, necropolis.foot, .052)
            m.rubble(x, h-.27, z, .52, .86, necropolis.wall)
            m.box(x, 4.34, z, 1.13, .32, 1.15, necropolis.trim)
        m.beam((9.12, 4.48, z), (11.54, 4.48, z), .44, m.char)
    for i in range(11):
        m.rubble(rand(9.1, 11.55), 0, rand(7.51, 8.39), rand(.32, .76), rand(.41, 1.51), necropolis.wall)


def _inferno():
    _sickle(-10.3, -7, 8.64)
    _sickle(-10.3, 6.48, 11.94)
    _sickle(10.3, -7, 9.31)
    # Stagger the exhausts so a turn of the camera reveals three throats.
    for i, (x, z, h) in enumerate(((7.52, 7, 6.18), (10.13, 6.42, 8.66), (10.3, 3.64, 10.82))):
        m.strip((x, 0, z), (x, h, z), inferno.foot,
                [(0, 1.61), (.39, 1.24), (.72, .87), (.94, .72), (1, 1.03)], 10)
        for y, r in ((h*.43, 1.26), (h*.76, .93), (h-.13, 1.09)):
            drum(x, z, y, .22, r, inferno.trim)
        for k in range(5):
            a = k*tau/5
            u, v = sin(a), cos(a)
            m.rod((x+1.61*u, 0, z+1.61*v), (x+.96*u, h*.76, z+.96*v), .16, "804633", 5)
        with finish("Glow"):
            drum(x, z, h+.08, .03, .79, "db501d")
        if i:
            for j in (-1, 1):
                horn(x+.76*j, h-.41, z, j, 2.24, "6b4744")


def _dungeon():
    # A row of clustered organ-pipe spires and silver flying struts.
    _spire(-10.3, -7, 1.21, 0, 8.76, 13.25, 2)
    _spire(10.3, -7, 1.16, 0, 7.43, 10.42, 1)
    _spire(10.3, 5.21, 1.57, 0, 10.77, 16.91, 2)
    for i, (x, y) in enumerate(((-10.34, 5.78), (-8.52, 8.63), (-6.89, 11.14),
                                (-5.25, 8.71), (-3.57, 6.43))):
        z = 7-.28*(i%2)
        drum(x, z, 0, y, .86, dungeon.foot, 8)
        drum(x, z, y-.19, .19, 1.02, dungeon.trim, 8)
        _needle(x, z, y, y*.49, 1.01)
        lancet(x, y*.38, z+.86, .51, y*.56, dungeon.light)
        for s in (-1, 1):
            taper((x+s*.51, 0, z+.77), (x+s*.51, y+1.31, z+.77), .23, .046, dungeon.wall)
    for j in range(2):
        z = 1.49-j*3.4
        x = 10.72+.29*j
        m.box(x, 0, z, 1.21, 6.87-j, 1.21, dungeon.wall)
        _needle(x, z, 6.87-j, 4.24, .93)
        m.beam((x, 5.91-j, z), (10.37, 9.3-j, 5.22 if j == 0 else -6.81), .44, dungeon.trim)


def _stronghold():
    # Only the two lookouts carry peaked hides. Open fighting decks along
    # the other diagonal show the red earth through their crossed braces.
    _watch(-10.3, -7, 4.46)
    _watch(10.3, 7, 6.43)
    with finish("Timber"):
        for x, z, h in ((-9.16, 6.28, 4.16), (10.08, -6.42, 5.32)):
            for i in range(10):
                m.box(x+i*.46-2.07, h, z, .445, .29, rand(3.84, 4.08), pick((m.wood, m.oak)))
            for u in (-1, 1):
                for v in (-1, 1):
                    a, b = x+u*1.91, z+v*1.76
                    taper((a, 0, b), (a, h+1.42, b), .271, .176, m.post)
                    m.rod((a, .36, b), (x-u*1.91, h, b), .174, m.bark, 6)
                    if u == 1:
                        m.rod((a, h+.94, b), (x-1.91, h+.94, b), .12, m.wood, 6)
                    if v == 1:
                        m.rod((a, h+.94, b), (a, h+.94, z-1.76), .12, m.wood, 6)
            stronghold_hide(x, h+.94, z+1.91, 3.59, 2.61, "9c4636")
    for s in (-1, 1):
        m.rod((2+s*2.08, 0, 7.6), (2+s*2.61, 5.43, 7.56), .21, m.post)
        horn(2+s*2.61, 5.41, 7.56, -s, 2.33, bone)
    m.rod((-.81, 4.31, 7.54), (4.81, 4.31, 7.54), .24, m.timber)


def _sylvan():
    _gallery(sylvan, -10.3, -6.19, 4.17)
    _gallery(sylvan, -10.3, 6.26, 9.51)
    _gallery(sylvan, 10.3, -7, 6.47)
    # A drooping plank walk joins the western tower to a fork above the gate.
    def span(t):
        return -10.31+8.41*t, 9.51-2.81*t-6.61*t*(1-t), 6.26+1.12*t

    with finish("Timber"):
        for i in range(18):
            x, y, z = span((i+.5)/18)
            m.box(x, y-.18, z, .44, .18, 1.52, pick((m.timber, m.post)))
            if i%2 == 0:
                for side in (-1, 1):
                    a, b, c = span(i/18)
                    d, e, f = span((i+2)/18)
                    m.rod((a, b, c+side*.69), (a, b+1.06, c+side*.69), .082, m.timber, 5)
                    m.rod((a, b+.94, c+side*.69), (d, e+.94, f+side*.69), .06, m.oak, 5)
        for x, z, h in ((-1.9, 7.38, 6.7), (10.31, 7, 5.48)):
            for i in range(7):
                a = i*tau/7
                u, v = sin(a), cos(a)
                limb([(x+u*1.92, 0, z+v*1.92, .28), (x+u*.64, 2, z+v*.64, .42),
                      (x+u*.42, h*.7, z+v*.42, .29), (x+u*1.36, h, z+v*1.36, .18)], m.post)
            drum(x, z, h-.29, .33, 1.54, m.timber, 10)
            lantern(x, h, z, .69, sylvan.light)
            for side in (-1, 1):
                limb([(x+side*1.28, h, z, .2), (x+side*.83, h+1.64, z, .16),
                      (x, h+2.48, z, .076)], sylvan.trim)


def _bestiary():
    _gallery(swamp, 10.3, 6.41, 8.77)
    _gallery(swamp, 10.3, -6.55, 4.64)
    # The last standing arcade has lost its cornice on the north side.
    for i in range(5):
        z = -6.92+i*3.42
        h = (4.69, 6.03, 9.14, 9.14, 6.61)[i]
        for j in range(5):
            drum(-10.3, z, j*h/5, h/5-.019, rand(.77, .94), pick((swamp.wall, "79795b")), 10)
        drum(-10.3, z, h-.46, .46, 1.17, swamp.trim)
        if i in (0, 1, 4):
            m.rubble(-10.3, h, z, .96, 1.13, "7e8356")
            horn(-10.3, h+.21, z, -1, 2.51, bone)
        for j in range(7):
            a = j*tau/7
            spray((-10.3+sin(a), h, z+cos(a)), tau/4-a, .49, rand(-1.3, -.13), yew)
    m.box(-10.3, 9.12, 1.63, 2.15, .82, 5.28, swamp.wall)
    shell(-10.3, 5.26, 7.61, 1.32)
    for x in (-7.78, -4.85):
        horn(x, 3.04, 7.11, 1, 2.67, bone)
        shell(x, 3.21, 7.64, .81)


_WARDS = {haven: _haven, academy: _academy, necropolis: _necropolis, inferno: _inferno,
          dungeon: _dungeon, stronghold: _stronghold, sylvan: _sylvan, swamp: _bestiary}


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


def build(town, level=1):
    style = STYLES[town]
    half = 10 if style == haven else 10.3
    gate = .37 if style == sylvan else 2
    _curtain(style, -half, gate-1.71, 7)
    _curtain(style, gate+1.71, half, 7)
    _gate(style, gate)
    for s in (-1, 1):
        _curtain(style, -7, 7, s*half, side=True)
    _WARDS[style]()
    # The largest halls have their own rear facade between two short returns.
    if style == inferno:
        _curtain(style, -half, -6.7, -7)
        _curtain(style, 7.54, half, -7)
    else:
        _curtain(style, -half, half, -7)
    state = m.rng.getstate()
    ward(style, gate, half, level)
    m.rng.setstate(state)
