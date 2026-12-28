"""Town-screen guilds, lodges and unique services. Y up, +Z approach.

At 2560×1440 the completed towers stand 400–650 px tall and the low courts
span 160–500 px. Aim for 8–14k triangles at completion, 20k cap. Fit the
authored Hover volumes, with the original 5 m square for the Transformer.
"""
from math import cos, sin, tau

import numpy as np

from site_architecture import (academy, bone, canopy, drum, dungeon, haven, horn, inferno,
                               lancet, lantern, necropolis, orbit, shadow, shell, swamp, taper)
from site_art import finish, m, pick, rand
from site_groves import spray, yew
from site_town_stronghold import stronghold_hide, stronghold_skin
import town_academy as scholars
import town_bestiary as mire
import town_dungeon as caves
import town_haven as parish
import town_inferno as furnace
import town_necropolis as graves
import town_sylvan as grove


def _bays(count, radius, offset=0):
    for i in range(count):
        a = (i+offset)*tau/count
        yield a, radius*sin(a), radius*cos(a)


def _colonnade(y, r, style):
    """Open arcades with recessed blue glass. Each new floor has a walkable balcony."""
    drum(0, 0, y, .21, r*1.35, style.foot, 12)
    drum(0, 0, y+.21, .11, r*1.38, style.trim, 12)
    drum(0, 0, y+.32, 3.45, r*.73, style.foot, 12)
    for a, x, z in _bays(12, r):
        m.strip((x, y+.32, z), (x, y+3.78, z), style.wall,
                [(0, .22), (.11, .13), (.81, .11), (.88, .18), (.94, .19), (1, .32)], 7)
        m.beam((x, y+2.88, z), (1.25*x, y+3.75, 1.25*z), .159, style.foot)
        m.beam((x, y+.96, z), (r*sin(a+tau/12), y+.96, r*cos(a+tau/12)), .1, style.trim)
        for dy in (.56, 3.13):
            drum(x, z, y+dy, .105, .174, m.brass, 7)
        a += tau/24
        lancet(.707*r*sin(a), y+.64, .707*r*cos(a), .322*r, 2.66,
               "72d4ff" if style == academy else "e5b879", a)


def _parish(level):
    # The brass cage replaces the temporary slate roof once the blue star arrives.
    if level == 4:
        parish.guild()
        return
    h = 6.43 if level == 1 else 9.79
    drum(0, 0, 0, h, 1.92, haven.wall, 12)
    for y in (0, 3.19, h-.28):
        drum(0, 0, y, .272, 2.11, pick(parish.stone), 12)
    parish.portal(0, 1.89, 1.32, parish.stone)
    for a, x, z in _bays(12, 1.92):
        if abs(x) > .72 or z < 0:
            m.beam((x, 0, z), (x, h-.1, z), .179, haven.foot)
            m.box(x, .12, z, .39, 3.05, .39, pick(parish.stone))
        for i in range(min(2, level)):
            b = a+tau/24
            lancet(1.86*sin(b), 4.01+i*3.1, 1.86*cos(b), .51, 1.87, "d39450", b)
    if level >= 2:
        for s in (-1, 1):
            parish.lookout(s*1.61, .14, .61, 5.53, 1.57)
        parish.standard(0, h-.12, 2.139, 1.31, 4)
    if level == 3:
        _colonnade(h, 1.63, haven)
        h += 3.74
        lantern(0, h+.2, 0, .59, "6cbbff")
        orbit(0, h+1.23, 0, 1.31, .12, m.brass, .102)
    else:
        canopy(haven, 0, 0, h, 2.186, 3.34)
        parish.pennant(0, h+3.23, 0, 1.671, "f0e2d2")
    drum(0, 0, h, .22, 2.23, haven.trim, 12)


def _winter(level):
    drum(0, 0, 0, 5.68, 2.134, scholars.granite[0], 12)
    for y in (0, .27, 4.87, 5.49):
        drum(0, 0, y, .24, 2.45, scholars.marble if y else academy.foot, 12)
    parish.portal(0, 2.11, 1.52, scholars.granite)
    for a, x, z in _bays(12, 2.12):
        if abs(x) > .83 or z < 0:
            m.strip((x, 0, z), (x, 5.59, z), scholars.marble,
                    [(0, .39), (.26, .21), (.83, .195), (1, .41)], 8)
        if cos(a+tau/24) < .94:
            lancet(2.07*sin(a+tau/24), .73, 2.07*cos(a+tau/24), .64, 3.61, academy.light, a+tau/24)
    for j in range(level):
        _colonnade(5.71+j*3.72, 1.96-.134*j, academy)
    y = 5.71+level*3.72
    drum(0, 0, y, .28, 2.33, scholars.snow, 12)
    scholars.dome(0, 0, y+.244, 2.141)
    for s in (-1, 1):
        scholars.flag(1.42*s, 4.78, 1.98, 1.129, 2.84)
    if level > 2:
        for a, x, z in _bays(6, 2.04, .5):
            drum(x, z, y+.12, 1.33, .188, scholars.bronze, 7)
            lantern(x, y+1.41, z, .214, academy.light)
    if level == 4:
        with finish("Alloy"):
            orbit(0, y+3.22, 0, .734, .13, scholars.bronze, .09)
        lantern(0, y+2.87, 0, .33, academy.light)


def _tree_house(level):
    """A winding ladder of timber galleries round the trunk, then a lookout in the crown."""
    top = 4.24+3.04*(level-1)
    grove._tower(0, 0, top)
    grove._gallery(0, .12, 1.97, 2.68, 3.15, 3)
    for j in range(level-1):
        y = 4.21+j*3.06
        r = 2.94-.27*j
        drum(0, 0, y, .181, r, m.post, 12)
        for a, x, z in _bays(12, r*.934):
            b = a+tau/12
            u, v = r*.934*sin(b), r*.934*cos(b)
            grove._bough([(x*.45, y-1.773, z*.45, .186), (x*.79, y-.47, z*.79, .135),
                          (x, y+.18, z, .085)])
            taper((x, y+.16, z), (x, y+1.04, z), .084, .068, m.timber)
            for h in (.82, 1.02):
                m.beam((x, y+h, z), (u, y+h, v), .088, m.timber)
            m.beam((x, y+.21, z), (u, y+.83, v), .08, m.post)
            if sin(a) > .85 or sin(a) < -.85:
                lantern(x, y+1.07, z, .213, "efbf69")
            for k in range(3):
                spray((x, y+.213, z), tau/4-a+.14*k, .22, rand(-1.27, -.29), yew)
    if level == 4:
        for s in (-1, 1):
            grove._bough([(1.22*s, top-3.15, 0, .221), (2.53*s, top-.1, 0, .146),
                          (2.73*s, top+2.3, .11, .074)])
            grove._pennant(2.73*s, top+2.21, .12, 2.52)


def _vault(level):
    """A needle chapel with flying ribs. Upper spires grow out from the side chapels."""
    high = 5.61+3.63*(level-1)
    caves._spire(0, -.2, 1.268, 0, high, high+3.184+level*.81, level+1)
    for s in (-1, 1):
        for i in range(level):
            y = i*3.63+.52
            x = s*1.361
            m.strip((x, y-.51, .275), (x, y+3.16, .275), pick(caves.SLATE),
                    [(0, .294), (.111, .239), (.74, .146), (1, .29)], 6)
            for dy in (0, 2.61):
                drum(x, .275, y+dy, .119, .276, caves.SILVER, 6)
            a = (x, y+1.63, .28)
            b = (.984*s, y+2.991, .373)
            m.beam(a, b, .178, dungeon.trim)
            if i == level-1:
                caves._needle(x, .275, y+3.14, 2.31+i*1.34, .304)
        for j in range(3):
            x = s*(.415+j*.153)
            z = 1.18-j*.109
            drum(x, z, .04, 2.64, .081, dungeon.trim, 6)
            m.beam((x, 2.58, z), (0, 3.66+j*.46, z), .142, pick(caves.SLATE))
        lantern(s*.712, 1.478, 1.032, .147, "f78f46")
        m.beam((s*.712, 1.014, 1.06), (s*.712, 1.04, 1.474), .151, m.iron)
    lancet(0, .071, 1.111, .914, 3.643, dungeon.light)
    for i in range(4):
        m.box(0, .121*i, 1.629-.181*i, 1.56-.132*i, .147, .245, pick(caves.SLATE))
    for j in range(level):
        y = high-1.88-3.61*j
        # A pierce of purple in each projecting ring, rimmed with tarnished silver.
        with finish("Alloy"):
            orbit(0, y, 1.224, .52, .16, caves.SILVER, .065)
        lantern(0, y-.237, 1.226, .256, dungeon.light)
        for s in (-1, 1):
            x = s*1.374
            taper((x, y-.814, -.482), (x, y+1.93, -.482), .226, .076, dungeon.trim)
            caves._needle(x, -.482, y+1.832, 1.84, .19)
            m.beam((x, y-.723, -.482), (s*.728, y-1.769, -.482), .177, caves.BLACK)


def _foundry(level):
    """Jacketed flues narrow to an open top. Copper plates bind successive firing chambers."""
    drum(0, 0, 0, 2.57, 2.16, furnace.IRON, 12)
    parish.portal(0, 2.08, 1.38, furnace.BASALT)
    for j in range(level):
        y, r = 2.46+4.11*j, 1.846-.158*j
        drum(0, 0, y, 4.135, r, pick(furnace.BASALT), 12)
        for v, h, extra, c in ((0, .39, .286, furnace.IRON), (.37, .13, .315, furnace.BRONZE),
                               (3.44, .35, .168, furnace.IRON), (3.81, .15, .252, furnace.BRONZE)):
            drum(0, 0, y+v, h, r+extra, c, 12)
        for a, x, z in _bays(12, r):
            m.strip((x, y+.48, z), (x, y+4.11, z), furnace.IRON,
                    [(0, .213), (.631, .121), (.897, .234), (1, .203)], 6)
            m.rod((x, y+3.76, z), (x*1.19, y+3.76, z*1.19), .13, furnace.EDGE, 6)
            b = a+tau/24
            lancet(.968*r*sin(b), y+.628, .968*r*cos(b), .326*r, 2.81, "ee541c", b)
            m.beam((x, y+1.39, z), (x*1.149, y+2.263, z*1.149), .119, furnace.BRONZE)
    y = 2.46+4.11*level
    for a, x, z in _bays(8, 1.27):
        horn(x, y-.557, z, 1, 2.161, furnace.IRON)
        drum(x, z, y-.181, .259, .401, furnace.BRONZE, 7)
    drum(0, 0, y, .113, 1.624, furnace.IRON, 12)
    furnace.flame(0, y+.11, 0, .807)
    for s in (-1, 1):
        furnace.brazier(s*1.38, 0, 1.986)


def _belfry(level):
    """An open bell chamber over a gothic school, with a large hanging bronze bell."""
    h = 3.32+2.534*(level-1)
    m.box(0, 0, 0, 4.57, h, 4.57, pick(graves.ASHLAR))
    for j in range(level):
        y = j*2.534
        m.box(0, y, 0, 4.98, .256, 4.98, pick(graves.CAPS))
        for i in (-1, 0, 1, 2):
            a = i*tau/4
            for k in (-1, 0, 1):
                if i == 0 and k == 0 and j < 2:
                    continue
                x, z = 2.292*sin(a)+k*1.25*cos(a), 2.292*cos(a)-k*1.25*sin(a)
                lancet(x, y+.38, z, .623, 1.92, "61959d" if k else necropolis.light, a)
    parish.portal(0, 2.341, 1.64, graves.ASHLAR)
    if h > 7:
        graves._weather(0, 0, 4.57, h, graves.ASHLAR[2])
    for s in (-1, 1):
        for t in (-1, 1):
            x, z = s*2.282, t*2.282
            m.box(x, 0, z, 1.141, h, 1.141, pick(graves.BASALT))
            for j in range(2*level):
                m.box(x, j*1.282, z, 1.237, .211, 1.237, pick(graves.ASHLAR))
            if level >= 2:
                m.beam((s*3.675, 0, z), (x, h*.81, z), .447, pick(graves.CAPS))
            taper((x, h, z), (x, h+2.641, z), .752, .018, necropolis.roof, 8)
            drum(s*1.718, t*1.718, h, 3.25, .338, pick(graves.ASHLAR), 8)
            for y in (h, h+2.85):
                drum(s*1.718, t*1.718, y, .352, .434, pick(graves.CAPS), 8)
        m.arch(0, h+1.823, 1.718*s, 1.657, 11, graves.ASHLAR, .397)
    with finish("Alloy"):
        m.rod((-1.76, h+2.82, 0), (1.76, h+2.82, 0), .162, m.iron)
        m.strip((0, h+.826, 0), (0, h+2.89, 0), "99856a",
                [(0, 1.12), (.13, 1.05), (.31, .753), (.74, .611), (.89, .512), (1, .207)], 12)
        drum(0, 0, h+.24, .977, .162, m.iron)
        drum(0, 0, h+1.224, .11, .964, "ba9e72", 12)
    lantern(0, h+.137, 0, .291, necropolis.light)
    for s in (-1, 1):
        for j in range(9):
            u = (j-4)*.502
            m.box(u, h+2.982, 2.259*s, .224, .451, .381, pick(graves.CAPS))
            m.box(2.259*s, h+2.982, u, .381, .451, .224, pick(graves.CAPS))
        for y in range(level):
            for t in (-1, 1):
                u = 2.347*s
                m.box(u, 1.67+2.52*y, 2.334*t, 1.178, .169, 1.179, pick(graves.CAPS))
    m.box(0, h+3.16, 0, 4.815, .416, 4.815, pick(graves.CAPS))
    for j in range(7):
        r = 3.804*(1-j/7)**1.39
        m.strip((0, h+3.52+.551*j, 0), (0, h+4.091+.551*j, 0), pick(graves.BASALT),
                [(0, r), (1, .074+3.462*(1-(j+1)/7)**1.39)], 4, tau/8)


_GUILDS = {"haven": _parish, "academy": _winter, "sylvan": _tree_house,
           "inferno": _foundry, "dungeon": _vault, "necropolis": _belfry}


def _war_drum(x, y, z, r):
    """A sloping hide drum with bronze hoops and criss-crossed rawhide cords."""
    m.strip((x, y-.23*r, z-.78*r), (x, y+.23*r, z+.78*r), m.post,
            [(0, .902*r), (.49, 1.082*r), (1, .902*r)], 12)
    for s in (-1, 1):
        m.rod((x, y+s*.19*r, z+s*.68*r), (x, y+s*.243*r, z+s*.81*r), .996*r, m.brass, 12)
        m.rod((x, y+s*.213*r, z+s*.76*r), (x, y+s*.25*r, z+s*.887*r), .907*r, bone, 12)
        m.rod((x-s*.81*r, y-r, z), (x+s*.74*r, y-.42*r, z), .126*r, m.bark)
    def knot(a, s):
        return x+r*cos(a), y+r*(.992*sin(a)+s*.218), z+r*(s*.713-.269*sin(a))
    for i in range(12):
        a = i*tau/12
        for s in (-1, 1):
            m.rod(knot(a, 1), knot(a+s*tau/24, -1), r*.047, "d2a766", 5)
    m.rod((x, y+.218*r, z+.85*r), (x, y+.27*r, z+.946*r), r*.431, "8e4229", 10)


def _drum_lodge(level):
    # Crossing spars support the sounding deck. Keep the low stairs to its right.
    for i in range(6):
        x = (i-2.5)*.939
        for z in (-1.589, .57, 1.617):
            taper((x, 0, z), (x, 1.887, z), .209, .147, pick((m.bark, m.post)), 7)
            for h in (.302, 1.267):
                drum(x, z, h, .176, .208, m.timber, 7)
        if i < 5:
            for s in (-1, 1):
                m.rod((x, .721+.566*s, 1.687), (x+.923, .721-.566*s, 1.687), .074, m.timber, 5)
    for i in range(18):
        m.box((i-8.5)*.318, 1.644, -.113, .309, .182, 4.04, pick((m.char, m.post, m.timber)))
    for i in range(7):
        m.box(2.148, i*.25, 2.313-.257*i, 1.281, .189, .295, m.timber)
    drum(-.36, -.698, 1.769, 1.536, 1.429, "836246", 12)
    stronghold_skin(-.36, -.698, 3.269, 1.761, 1.179, "b68552", 14)
    for s in (-1, 1):
        u = 2.294*s
        top = 4.51 if level == 1 else 6.56
        taper((u, 1.761, -.987), (u, top, -1.087), .219, .119, m.bark, 7)
        horn(u, top-.28, -1.071, s, 1.25, bone)
        stronghold_hide(u, top-.526, -.903, .969, 1.843, "a94c34")
        for y in (top-.571, top-.395, top-.177):
            drum(u, -1.06, y, .143, .164, m.timber, 6)
    _war_drum(-1.074, 2.896, .966, 1.046)
    if level >= 2:
        _war_drum(.853, 2.649, 1.032, .806)
        m.rod((-2.461, 6.159, -.991), (2.461, 6.159, -.991), .155, m.post, 7)
        stronghold_hide(-.34, 6.168, -.51, 2.759, 2.267, "a12e21")
        for s in (-1, 1):
            m.rod((s*2.293, 3.067, -1.032), (s*.491, 6.238, -.926), .111, m.post)
    if level == 3:
        m.rod((-2.52, 4.364, .018), (2.516, 4.364, .018), .167, m.bark)
        for s in (-1, 1):
            x = 1.472*s
            _war_drum(x, 5.409, .102, 1.041)
            m.rod((2.29*s, 1.744, .217), (x, 4.378, .024), .166, m.post, 7)
            horn(x, 6.263, .07, s, 1.679, bone)


def _spirit_circle(level):
    if level == 3:
        mire.totem()
        return
    drum(0, 0, 0, .312, 2.694, swamp.foot, 16)
    drum(0, 0, .285, .084, 2.338, "345455", 16)
    for a, x, z in _bays(10, 2.189, .5):
        h = (2.536 if level == 1 else 3.21)+rand(-.31, .55)
        if z > 1.872:
            h = 1.526
        mire._column(x, z, h, .338)
        if z > 0:
            shell(x, h-.505, z+.409, .332)
        if z < 0:
            horn(x, h, z, 1 if x < 0 else -1, 1.463, bone)
        lantern(x, h+.16, z+.1, .261, swamp.light)
    # A shorter shrine stands in the centre until the last carving is raised.
    for s in ((-1, 1) if level == 2 else (0,)):
        x, z = 1.094*s, -.272
        h = 8.847+.62*s if s else 5.273
        m.strip((x, .301, z), (x, h, z), "787d59",
                [(0, .99), (.27, .824), (.716, .526), (.843, .714), (1, .597)], 11, rough=.064)
        for j in range(4+level):
            y = .416+j*(h-1.446)/(3+level)
            drum(x, z, y, .279, .977-j*.049, pick(mire._BLOCK), 10)
        for t in (-1, 1):
            horn(x+.523*t, h-.764, z, t, 2.137, bone)
            lantern(x+.262*t, h-.697, z+.709, .202, swamp.light)
            m.beam((x, h-.44, z+.725), (x+.668*t, h-.11, z+.538), .202, swamp.foot)
        shell(x, h-2.011, z+.815, .897)
        mire._moss(x, 1.593, z+.85, .481)
        for i in range(9):
            u = .136*(i-4)
            taper((x+u, h-1, z+.753), (x+u, h-1.106-.81*u*u, z+.786), .087, .016, bone)
        for j in range(3):
            b = s+.69*j
            lantern(x+.893*sin(b), .353, z+1.24*cos(b), .324, swamp.light)


def _shingles(width, depth, eaves, rise, slate, z=0):
    """Along X, staggered slate or split oak. Boarded gables with projecting ridge beam."""
    for s in (-1, 1):
        def slope(u, f):
            return (u, eaves+rise*(1-f), z+s*f*depth/2)
        nx = round(width/.436)
        for j in range(8):
            for i in range(nx):
                u = width*((i+.5)/nx-.5)
                m.shingle(slope(u, j/8), slope(u, (j+1.069)/8), width/nx, pick(slate))
            if j:
                y = eaves+rise*(1-j/8)
                m.box(0, y-.127, z+s*j*depth/16, width, .122, .176, m.post)
        for t in (-1, 1):
            x = t*width*.49
            m.face([(x, eaves, z), slope(x, 1), slope(x, 0)][::-s*t], m.bark)
            m.beam(slope(x, 0), slope(x, 1), .154, m.post)
    m.box(0, eaves+rise-.079, z, width+.144, .216, .297, m.timber)


def _stables():
    # Broad timber shed, dark interior and half doors. Horses lean out over two leaves.
    m.box(0, 0, -.289, 12.52, 3.38, 3.954, "47372e")
    _shingles(13.71, 4.97, 3.467, 2.48, ("805c49", "725748", "6b5548", "937661"))
    for i in range(6):
        x = (i-2.5)*2.029
        m.box(x, 0, 1.715, 1.864, 3.41, .138, shadow)
        for j in range(7):
            m.box(x+(j-3)*.249, .082, 1.86, .239, 1.266, .121, pick((m.post, m.wood, m.bark)))
        m.beam((x-.813, .192, 1.959), (x+.816, 1.251, 1.959), .142, m.timber)
        m.box(x, 1.298, 1.887, 1.83, .123, .19, m.plank)
        for s in (-1, 1):
            u = x+.919*s
            m.box(u, 0, 1.934, .185, 3.481, .247, m.post)
            m.beam((u, 2.61, 1.954), (x, 3.379, 1.954), .167, m.timber)
        if i in (1, 4):
            _horse(x, 1 if i == 1 else -1, "86462c" if i == 1 else "918a7f")
    m.box(0, 3.264, 1.881, 12.639, .229, .33, m.post)
    for s in (-1, 1):
        x = s*6.239
        for j in range(9):
            m.box(x, 0, (j-4)*.442-.274, .176, 3.48, .429, pick((m.wood, m.post, m.bark)))
        for j in range(4):
            u = s*(1.569+j*1.846)
            drum(u, 6.579, 0, rand(1.38, 1.61), .133, m.post, 6)
            drum(7.103*s, .331+2.051*j, 0, 1.479, .125, m.post, 7)
        for y in (.469, 1.088):
            m.box(s*4.324, y, 6.574, 5.519, .181, .159, m.timber)
            m.box(7.103*s, y, 3.176, .16, .161, 6.72, m.wood)
        for i in range(3):
            u, v = s*(5.28+.382*i), 3.9+.392*i
            m.strip((u, 0, v), (u, 1.154, v), pick(("d2a556", "b98941", "b18946")),
                    [(0, .524), (.531, .366), (1, .477)], 9, rough=.168)
            drum(u, v, .54, .125, .426, m.bark, 9)
    for j in range(5):
        m.box(0, 3.31+j*.351, 2.239-.329*j, 2.325, .352, .226, pick((m.wood, m.post)))
    with finish("Alloy"):
        def point(i):
            a = i*tau/16
            return .746*cos(a), 4.34+.549*sin(a), 1.552-.543*sin(a)
        for i in range(7, 18):
            m.rod(point(i), point(i+1), .168, m.brass, 6)


def _horse(x, side, coat):
    # Same bay horse proportions as the roadside stable.
    m.strip((x, 1.318, 1.677), (x, 2.57, 2.189), coat,
            [(0, .453), (.45, .394), (.847, .318), (1, .195)], 10, aspect=1.28)
    m.strip((x, 2.484, 2.06), (x+.499*side, 1.859, 2.996), coat,
            [(0, .166), (.227, .345), (.469, .298), (.732, .187), (1, .202)], 10)
    for s in (-1, 1):
        u = x+.14*s
        taper((u, 2.516, 2.133), (u+.118*s, 2.965, 2.067), .103, .023, m.bark, 6)
        m.stone(x+.134*side+.292*s, 2.369, 2.343, .055, .074, m.coal, n=6)
        m.rod((x+.134*side+.291*s, 2.359, 2.364), (x+.405*side+.19*s, 1.941, 2.848), .041, m.char, 5)
    m.rod((x+.39*side, 1.995, 2.814), (x+.426*side, 1.956, 2.867), .224, m.brass, 9)
    m.rod((x+.46*side, 1.91, 2.935), (x+.529*side, 1.797, 3.108), .213, m.char, 9)


def _records():
    """A snow-bound library with a vaulted reading room and two archive stacks."""
    m.box(0, 0, -.268, 8.44, 4.323, 3.493, scholars.granite[0])
    for y, h, pigment in ((0, .39, scholars.granite[1]), (.39, .186, scholars.marble),
                          (3.976, .34, scholars.marble), (4.303, .169, scholars.snow)):
        m.box(0, y, -.219, 8.636, h, 3.959, pigment)
    _shingles(8.783, 4.548, 4.425, 1.911, ("85949e", "b6c0c6", "d2dee7", "748b93"))
    parish.portal(0, 1.889, 1.587, scholars.granite)
    for s in (-1, 1):
        x = s*3.431
        scholars.lantern(x, 1.433, 0, 4.381, .821)
        scholars.flag(x, 3.94, 2.318, .936, 2.37)
        for i in range(3):
            u = s*(1.398+i*.469)
            lancet(u, .677, 1.487, .445, 3.114, academy.light)
            m.box(u+s*.238, .472, 1.582, .091, 3.521, .167, scholars.marble)
        for i in range(4):
            z = -1.573+i*.662
            lancet(s*4.231, .706, z, .63, 3.218, "7ec5ff", s*tau/4)
            m.box(s*4.23, .388, z-.322, .269, 3.766, .174, scholars.marble)
        for j in range(8):
            m.box(1.11*s, .519+j*.421, 1.793, .297, .414, .661, pick(scholars.granite))
        # A giant stone folio opens above the portico.
        m.beam((1.416*s, 4.019, 1.937), (0, 5.772, 1.937), .234, scholars.marble)
        for i in range(9):
            m.box(s*(i+.5)*.136, 4.18, 1.831, .132, 1.519-i*.166, .21, scholars.blue)
        for i in range(4):
            m.beam((0, 4.128+.168*i, 2.078), (.591*s, 4.369+.168*i, 2.079),
                   .118, scholars.snow if i else scholars.bronze)
        for i in range(6):
            x = s*rand(1.447, 2.748)
            m.stone(x, 0, rand(1.85, 2.19), rand(.155, .322), rand(.131, .423), scholars.snow, n=5)


def _shell_wall():
    """A second revetment outside the arcade. Leave the fort's gateway at local X=2 clear."""
    for a, b in ((-9.57, .29), (3.71, 10.02)):
        n = round((b-a)/3.18)
        span = (b-a)/n
        m.box((a+b)*.5, 0, .19, b-a, 1.527, 1.413, swamp.foot)
        for i in range(n):
            x = a+(i+.5)*span
            r = rand(1.154, 1.364)
            for j in range(6):
                u = x+(j-2.5)*span/6
                m.box(u, .138, .837, span*.164, rand(1.027, 1.637), .379, pick(mire._BLOCK), .024)
                for k in range(3):
                    m.strip((u, 1.627-.389*k, 1.144), (u, 1.097-.389*k, 1.329),
                            pick(("c5ae89", "999476", "a7a580")), [(0, .271), (.64, .255), (1, .101)], 7)
            y = r+1.262
            m.strip((x, y, -.717), (x, y, 1.41), bone,
                    [(0, .471*r), (.24, .834*r), (.56, r), (.86, .948*r), (1, .764*r)], 16)
            shell(x, y, 1.534, r)
            for j in range(13):
                t = j*tau/13
                m.rod((x+.817*r*cos(t), y+.817*r*sin(t), -.269),
                      (x+r*cos(t), y+r*sin(t), .637), .076, "a48665", 6)
            mire._moss(x-.92, 1.551, 1.213, .467)
        for i in range(n+1):
            x = a+i*span
            mire._column(x, .387, 2.479, .425)
            horn(x, 1.497, 1.286, 1 if x < 2 else -1, 3.086, bone)
            lantern(x, 2.683, .586, .284, swamp.light)


def _transformer():
    """A sarcophagus hauled through paired arches, with the soul well glowing below."""
    m.box(0, 0, 0, 4.921, .409, 4.9, necropolis.foot)
    for i in range(10):
        m.box(0, .409, (i-4.5)*.471, 4.713, .141, .468, pick(graves.ASHLAR))
    for s in (-1, 1):
        z = 1.229*s
        m.arch(0, 4.212, z, 1.826, 13, graves.CAPS, .47)
        for t in (-1, 1):
            x = t*1.826
            for i in range(9):
                m.box(x, .48+i*.423, z, .696, .419, .713, pick(graves.ASHLAR), .024)
            for y in (.479, .948, 3.678, 4.002):
                m.box(x, y, z, .996, .262, 1, pick(graves.CAPS))
            m.box(x, 4.124, z, .61, .962, .618, pick(graves.BASALT))
            taper((x, 5, z), (x, 6.326, z), .467, .019, necropolis.roof)
            lantern(x, 4.116, z*1.418, .199, necropolis.light)
        m.box(0, 5.826, z, .732, .718, .846, pick(graves.ASHLAR))
        m.box(0, 6.488, z, .891, .136, .937, pick(graves.CAPS))
        lantern(0, 6.586, z, .468, necropolis.light)
    for a, x, z in _bays(14, 1.361):
        m.rod((x, .554, z), (x, .931, z), .331, pick(graves.ASHLAR), 7)
    with finish("Glow"):
        drum(0, 0, .582, .184, 1.213, "5dbcca", 14)
    m.rod((0, 6.106, -1.198), (0, 6.106, 1.198), .123, m.iron, 8)
    for s in (-1, 1):
        m.wheel(0, 5.62, .779*s, .488, 12, spokes=5)
        for t in (-1, 1):
            x = t*.61
            m.rod((0, 5.547, s*.779), (x, 4.993, s*.873), .071, m.iron)
            for k in range(9):
                m.strip((x, 4.991-.311*k, s*.873), (x, 4.67-.311*k, s*.873), m.iron,
                        [(0, .052), (.26, .091), (.73, .087), (1, .056)], 6)
    for y, w, h, pigment in ((1.476, 1.644, .188, graves.CAPS[1]), (1.66, 1.334, .639, necropolis.foot),
                              (2.284, 1.609, .182, graves.ASHLAR[2]), (2.457, 1.21, .22, graves.CAPS[2])):
        m.box(0, y, 0, w, h, w+1.513, pigment)
    for s in (-1, 1):
        m.box(0, 1.527, .873*s, 1.764, .979, .142, m.iron)
        m.box(.69*s, 1.95, 0, .053, .103, 2.87, necropolis.trim)
        for j in range(3):
            m.box(0, 1.744+j*.159, 1.441*s, 1.126, .074, .063, necropolis.trim)


def draw(town, plot, level):
    if plot == "mage-guild":
        start = len(m.faces)
        _GUILDS[town](level)
        # Set the chapel's approach back inside its offset plot. The foundry shares
        # the same deep stone porch as Haven, on a shallower basalt foundation.
        if town in ("dungeon", "inferno"):
            scale, dz = (.926, -.24) if town == "dungeon" else (.897, -.213)
            for i in range(start, len(m.faces)):
                points, tint, pigment = m.faces[i]
                p = np.asarray(points) * (1, 1, scale) + (0, 0, dz)
                m.faces[i] = p, tint, pigment
    elif plot == "war-lodge":
        {"stronghold": _drum_lodge, "swamp-bestiary": _spirit_circle}[town](level)
    else:
        {"stables": _stables, "hall-of-records": _records,
         "shell-wall": _shell_wall, "undead-transformer": _transformer}[plot]()
