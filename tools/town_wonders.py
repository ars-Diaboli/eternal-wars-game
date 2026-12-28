"""Town-screen guilds, lodges and unique services. Y up, +Z approach.

At 2560×1440 the guilds and lodges fit 3.3–7.8 m wide and 3.2–6.1 m deep.
Allow 14k triangles for Dungeon I–II (127–155 px) and 20k for the other levels
(169–355 px) at the opening camera. The Transformer uses a 5 m square.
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
import town_wonder_detail as detail


def _bays(count, radius, offset=0):
    for i in range(count):
        a = (i+offset)*tau/count
        yield a, radius*sin(a), radius*cos(a)


def _oriel(level):
    """The stair projects from the west wall, with a steep slate cap above its gallery."""
    x = -1.79
    y = (3.53, 6.62, 8.29, 9.04)[level-1]
    z = -.89
    m.strip((x, .04, z), (x, y, z), haven.foot,
            [(0, .66), (.16, .56), (.79, .55), (.834, .72), (1, .71)], 8)
    for a, u, v in _bays(8, .667, .5):
        if u < .3:
            lancet(x+u, y*.84, z+v, .291, y*.146, "ffc16d", a)
    if level >= 2:
        for i in range(1, level+2):
            a = -.2-tau*(i-.5)/8
            lancet(x+.519*sin(a), y*.68*i/(level+3), z+.519*cos(a), .207, .74, "ad7c46", a)
        for k in (.19, .81, .97):
            drum(x, z, y*k, .172, .769, pick(parish.stone), 8)
    for j in range(level):
        r = .809/level
        taper((x, y+j*.58, z), (x, y+(j+1)*.58, z),
              r*(level-j), r*(level-j-1)+.012, pick(parish.slate), 8)
    if level > 1:
        parish.pennant(x, y+level*.58-.04, z, 1.24, "f0e2d2")


def _parish(level):
    # The brass cage replaces the temporary slate roof once the blue star arrives.
    if level == 4:
        parish.guild()
        _oriel(level)
        # A few broken courses show through the limewash under the belfry.
        for a, x, z in _bays(12, 1.56, .5):
            if z < -.82 or cos(a) > .91:
                continue
            for y in (6.84, 7.24, 9.84, 10.24, 10.64):
                u = rand(-.36, .12)
                w = rand(.183, .346)
                m.face([(x+t*cos(a), h, z-t*sin(a))
                        for t, h in ((u, y), (u+w, y), (u+w, y+.38), (u, y+.341))], pick(parish.stone))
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
    _oriel(level)
    if level >= 2:
        for s in (-1, 1):
            parish.lookout(s*1.61, .14, .61, 5.53, 1.57)
        parish.standard(0, h-.12, 2.139, 1.31, 4)
    if level == 3:
        # The gallery is open to the sky on all sides, a first mounting for the orb.
        drum(0, 0, h, .217, 2.146, haven.trim, 12)
        for a, x, z in _bays(12, 1.63):
            m.strip((x, h+.16, z), (x, h+3.48, z), pick(parish.stone),
                    [(0, .249), (.14, .132), (.77, .124), (.91, .27), (1, .33)], 8)
            m.beam((x, h+2.6, z), (x*1.27, h+3.53, z*1.27), .184, haven.foot)
            m.beam((x, h+1, z), (1.63*sin(a+tau/12), h+1, 1.63*cos(a+tau/12)), .118, haven.trim)
            drum(x, z, h+.56, .123, .183, m.brass, 7)
        h += 3.47
        lantern(0, h+.2, 0, .59, "6cbbff")
        orbit(0, h+1.23, 0, 1.31, .12, m.brass, .102)
    else:
        canopy(haven, 0, 0, h, 2.186, 3.34)
        parish.pennant(0, h+3.23, 0, 1.671, "f0e2d2")
    drum(0, 0, h, .22, 2.23, haven.trim, 12)


def _winter(level):
    """A blue glass lantern rises from a snowy podium between unequal copper domes."""
    drum(0, 0, 0, 4.25, 2.134, scholars.granite[0], 12)
    for y in (0, .27, 3.91, 4.16):
        drum(0, 0, y, .24, 2.45, scholars.marble if y else academy.foot, 12)
    parish.portal(0, 2.11, 1.52, scholars.granite)
    for a, x, z in _bays(12, 2.12):
        if abs(x) > .83 or z < 0:
            m.strip((x, 0, z), (x, 4.21, z), scholars.marble,
                    [(0, .39), (.26, .21), (.83, .195), (1, .41)], 8)
        if cos(a+tau/24) < .94:
            lancet(2.07*sin(a+tau/24), .73, 2.07*cos(a+tau/24), .64, 2.91, academy.light, a+tau/24)
    # Continuous ribs over several storeys, with the lift to the west and a smaller reading room east.
    cx, cz = .36, -.38
    high = 8.72+3.92*(level-1)
    drum(cx, cz, 4.31, high-4.31, 1.292, academy.foot, 12)
    for a, x, z in _bays(12, 1.544):
        u, v = cx+x, cz+z
        m.strip((u, 4.38, v), (u, high, v), scholars.marble,
                [(0, .242), (.26/level, .126), (1-.24/level, .112), (1-.13/level, .193), (1, .34)], 8)
        m.beam((u, high-1.11, v), (cx+1.38*x, high, cz+1.38*z), .194, pick(scholars.granite))
        b = a+tau/24
        for j in range(level):
            floor = 4.62+j*3.92
            lancet(cx+1.257*sin(b), floor, cz+1.257*cos(b), .619, 3.55, academy.light, b)
            drum(u, v, floor+.28, .137, .183, scholars.bronze, 8)
            m.beam((u, floor+.37, v), (cx+1.544*sin(a+tau/12), floor+.37, cz+1.544*cos(a+tau/12)),
                   .099, academy.trim)
            if j:
                m.beam((u, floor-.89, v), (cx+1.26*x, floor-.14, cz+1.26*z), .123, scholars.marble)
                m.beam((cx+1.282*sin(b), floor+.43, cz+1.282*cos(b)),
                       (cx+1.282*sin(b), floor+2.87, cz+1.282*cos(b)), .063, scholars.bronze)
    for j in range(level):
        y = 4.39+j*3.92
        r = 2.133 if j % 2 == 0 else 1.794
        drum(cx, cz, y-.21, .202, r, academy.foot, 12)
        drum(cx, cz, y-.02, .113, r+.074, scholars.snow, 12)
    for s in (-1, 1):
        scholars.flag(1.42*s, 4.11, 1.98, 1.129, 2.53)
    studies = [(-1.686, .496, .891, high*.75)]
    if level >= 2:
        studies.append((1.904, .832, .693, 4.91+.624*level))
    for x, z, radius, roof in studies:
        floors = round(roof*.68/3)
        m.strip((x, 0, z), (x, roof, z), pick(scholars.granite),
                [(0, radius*1.16), (.58, radius), (.72, radius*.86), (.95, radius*.86), (1, radius)], 10)
        for a, u, v in _bays(10, radius*.97):
            m.beam((x+u, .1, z+v), (x+u*.88, roof, z+v*.88), .106, scholars.marble)
            b = a+tau/20
            lancet(x+radius*.825*sin(b), roof*.73, z+radius*.825*cos(b),
                   radius*.428, roof*.209, academy.light, b)
            if level > 1:
                for j in range(1, floors):
                    y = roof*.68*j/floors
                    lancet(x+radius*sin(b), y+.11, z+radius*cos(b), .443*radius, 2.156, "5880a1", b)
        if level > 1:
            for j in range(floors):
                y = roof*.68*(j+1)/floors
                drum(x, z, y-.219, .227, radius*1.103, scholars.marble, 10)
                drum(x, z, y-.013, .116, radius*1.139, scholars.snow, 10)
        if level > 2 and x < 0:
            scholars.flag(x, roof*.679, z+radius*1.029, 1.066, 3.248)
        drum(x, z, roof, .139, radius*1.1, scholars.snow, 10)
        canopy(academy, x, z, roof+.13, radius*1.07, radius*1.36)
    drum(cx, cz, high, .28, 2.204, scholars.snow, 12)
    scholars.dome(cx, cz, high+.244, 2.031)
    if level > 2:
        for a, x, z in _bays(6, 2.04, .5):
            drum(cx+x, cz+z, high+.12, 1.33, .188, scholars.bronze, 7)
            lantern(cx+x, high+1.41, cz+z, .214, academy.light)
    if level == 4:
        with finish("Alloy"):
            orbit(cx, high+3.22, cz, .734, .13, scholars.bronze, .09)
        lantern(cx, high+2.87, cz, .33, academy.light)


def _tree_house(level):
    """A plank ramp spirals round the trunk, widening into sheltered reading bays."""
    top = 4.24+3.04*(level-1)
    grove._tower(0, 0, top)
    grove._gallery(0, .12, 1.97, 2.68, 3.15, 3)
    grove._bough([(-1.799, .06, 1.37, .246), (-1.572, 1.89, 1.747, .155),
                  (-1.31, 3.16, 1.87, .164), (-.41, 3.61, 1.765, .069)])
    for k in range(4):
        spray((-1.352+.173*k, 3.074+.11*k, 1.956), k*.814, .318, -.52, yew)
    # Continuous handrail and split-log stringer. The ramp begins behind the door.
    turns = level-1
    for i in range(12*turns):
        a, b = tau*(i+6)/12, tau*(i+7)/12
        y = 3.77+3.04*i/12
        # Broader on the outside of each bend, narrowing through the tree's fork.
        r = 2.56+.38*sin(2*a+.41)-.07*(i/12)
        q = 2.56+.38*sin(2*b+.41)-.07*((i+1)/12)
        x, z = r*sin(a), r*cos(a)
        u, v = q*sin(b), q*cos(b)
        grove._bough([(x*.32, y-1.42, z*.32, .195), (x*.76, y-.47, z*.76, .142),
                      (x, y+.14, z, .102)])
        m.beam((x, y, z), (u, y+.254, v), .216, m.bark)
        for k in range(4):
            plank = []
            for t, f in ((k, .43), (k, 1), (k+.97, 1), (k+.97, .43)):
                plank.append((f*(x+(u-x)*t/4), y+.11+.254*t/4, f*(z+(v-z)*t/4)))
            timber = pick(grove._HEWN)
            m.face(plank, timber)
            m.face(plank[::-1], timber, .59)
        taper((x, y+.04, z), (x, y+1.04, z), .084, .068, m.timber)
        for h in (.67, 1.02):
            m.beam((x, y+h, z), (u, y+h+.254, v), .091, m.timber)
        if i % 4 == 2:
            lantern(x, y+1.07, z, .213, "efbf69")
        if i % 2:
            for k in range(3):
                spray((x, y+.113, z), tau/4-a+.14*k, .22, rand(-1.27, -.29), yew)
    for j in range(level-1):
        s = 1 if j % 2 else -1
        x, y, z = s*1.959, 5.41+j*3.04+s*.874, -.56
        grove._bough([(x*.39, y-2.23, z*.29, .263), (x, y+.14, z, .163)])
        drum(x, z, y-.073, .19, .952, m.bark, 8)
        drum(x, z, y, 1.923, .733, m.char, 8)
        for a, u, v in _bays(8, .68, .5):
            lancet(x+u, y+.245, z+v, .423, 1.521, "d99b50", a)
        for k in range(3):
            taper((x-.088*k*s, y+1.86+k*.42, z), (x-.088*(k+1)*s, y+2.28+k*.42, z),
                  (1.14, .803, .449)[k], (.701, .341, .079)[k], pick(grove._SLATE), 9)
        for a, u, v in _bays(6, .824):
            m.rod((x+u, y, z+v), (x+u, y+1.969, z+v), .067, m.post, 5)
    if level == 4:
        for s in (-1, 1):
            grove._bough([(1.22*s, top-3.15, 0, .221), (2.53*s, top-.1, 0, .146),
                          (2.73*s, top+2.3, .11, .074)])
            grove._pennant(2.73*s, top+2.21, .12, 2.52)


def _vault(level):
    """A slender choir between a tall west chapel and a screen of silver-tipped ribs."""
    high = 5.32+3.49*(level-1)
    caves._spire(.184, -.26, 1.059, 0, high, high+3.86+level*.716, level+1)
    # The west tower has its own needle. Paired arches span its narrow light well.
    x = -1.285
    shoulder = high*(.61+.069*level)
    m.strip((x, 0, -.19), (x, shoulder, -.19), pick(caves.SLATE),
            [(0, .487), (.46, .344), (.981, .339), (1, .458)], 8, tau/16)
    caves._needle(x, -.19, shoulder, 2.96+.81*level, .473)
    for k in range(level):
        y = k*shoulder/level
        drum(x, -.19, y, .17, .441, caves.BLACK, 8)
        for a in (-tau/4, -tau/8, 0, tau/8):
            lancet(x+.38*sin(a), y+.395, -.19+.38*cos(a), .245, .693*shoulder/level, dungeon.light, a)
        for s in (-1, 1):
            m.beam((x, y+.6, -.19+s*.232), (-.64, y+1.81, -.19+s*.53), .186, dungeon.trim)
    for s in (-1, 1):
        for j in range(3):
            u = s*(.415+j*.153)
            z = 1.18-j*.109
            drum(u, z, .04, 2.64, .081, dungeon.trim, 6)
            m.beam((u, 2.58, z), (0, 3.66+j*.46, z), .142, pick(caves.SLATE))
        lantern(s*.712, 1.478, 1.032, .147, "f78f46")
        m.beam((s*.712, 1.014, 1.06), (s*.712, 1.04, 1.474), .151, m.iron)
    lancet(0, .071, 1.111, .914, 3.643, dungeon.light)
    for i in range(4):
        m.box(0, .121*i, 1.629-.181*i, 1.56-.132*i, .147, .245, pick(caves.SLATE))
    for j in range(level):
        y = 3.44+3.49*j
        # A star of amethyst in the uppermost window. Smaller tracery below it.
        if j == level-1:
            with finish("Alloy"):
                orbit(.18, y+.43, .872, .538, .16, caves.SILVER, .061)
            lantern(.18, y+.193, .876, .256, dungeon.light)
        elif j:
            lantern(.18, y+.011, .882, .238, "9e67c8")
        # A lantern lights the enclosed stair between the ribs of the east wall.
        m.box(1.173, y-3.44, -.227, .376, 3.501, 1.174, caves.BLACK)
        lancet(1.364, y-2.813, -.227, .787, 2.442, "84598d", tau/4)
        for s in (-1, 1):
            m.beam((1.472, y-1.071, -.227+s*.617), (1.486, y-.272, -.227), .115, caves.SILVER)
            m.beam((1.269, y-2.69, -.227+s*.309), (1.269, y-3.23, -.227), .123, dungeon.trim)
        for k in (-1, 1):
            x, z = 1.459, k*.641-.227
            m.strip((x, y-3.44, z), (x, y+.09, z), pick(caves.SLATE),
                    [(0, .274), (.111, .232), (.74, .146), (1, .29)], 6)
            for dy in (-3.19, -.61):
                drum(x, z, y+dy, .119, .276, caves.SILVER, 6)
            m.beam((x, y-1.812, z), (1.013, y-.528, z), .178, dungeon.trim)
            taper((x, y-.01, z), (x+.14, y+1.31, z), .196, .114, dungeon.trim)
            caves._needle(x+.14, z, y+1.227, 2.31+.46*k, .196)
            m.beam((x, y-.3, z), (1.04, y+1.74, z), .138, caves.BLACK)


def _foundry(level):
    """A battered furnace tower between staggered exhaust stacks and hooked iron struts."""
    drum(0, 0, 0, 2.61, 2.16, furnace.IRON, 12)
    # Soot-dark lining behind the portcullis and a furnace seen through the bars.
    for j in range(3):
        m.box(0, .146*j, 2.187-.12*j, 2.118-.196*j, .156, .629, pick(furnace.BASALT))
    lancet(0, .418, 2.18, 1.811, 2.378, "ff8b38")
    for j in range(-2, 3):
        m.box(j*.277, .397, 2.219, .103, 2.18-.291*abs(j), .11, furnace.IRON)
    for s in (-1, 1):
        m.box(.877*s, 0, 2, .283, 2.164, .536, pick(furnace.BASALT))
        m.beam((.911*s, 1.965, 2.207), (0, 2.873, 2.207), .218, furnace.BRONZE)
        furnace.brazier(s*1.38, 0, 1.986)
    # Receding octagonal drums with projecting supports along the diagonal arrises.
    cx, cz = -.19, -.138
    for j in range(level):
        y, r = 2.46+4.01*j, 1.714-.149*j
        m.strip((cx, y, cz), (cx, y+4.043, cz), pick(furnace.BASALT),
                [(0, r*1.11), (.16, r), (.812, r), (1, r*1.12)], 8, tau/16)
        for v, h, extra, c in ((0, .39, .286, furnace.IRON), (.37, .13, .315, furnace.BRONZE),
                               (3.44, .35, .168, furnace.IRON), (3.81, .15, .252, furnace.BRONZE)):
            m.strip((cx, y+v, cz), (cx, y+v+h, cz), c, [(0, r+extra), (1, r+extra)], 8, tau/16)
        for a, x, z in _bays(8, r, .5):
            m.strip((cx+x, y+.48, cz+z), (cx+x, y+4.11, cz+z), furnace.IRON,
                    [(0, .213), (.631, .121), (.897, .234), (1, .203)], 6)
            m.beam((cx+x, y+1.39, cz+z), (cx+x*1.18, y+3.46, cz+z*1.18), .153, furnace.BRONZE)
            b = a-tau/16
            u, v = cx+.929*r*sin(b), cz+.929*r*cos(b)
            for s in (-1, 1):
                lancet(u+.163*r*s*cos(b), y+.633, v-.163*r*s*sin(b),
                       .269*r, 2.704, "e4511b" if j % 2 else "f47c2a", b)
    y = 2.46+4.01*level
    # The free-standing flues step up to a higher one on the west. Strap each to the shaft.
    for x, z, height, radius in ((-1.833, .617, .82*y, .429), (1.849, -.684, .61*y, .454),
                                 (1.603, .976, .425*y, .389)):
        m.strip((x, .024, z), (x, height, z), pick(furnace.BASALT),
                [(0, radius*1.16), (.81, radius*.77), (.91, radius), (1, radius)], 8)
        for k in range(level):
            h = height*(k+.46)/level
            drum(x, z, h, .226, radius*1.079, furnace.IRON, 8)
            m.beam((x, h+.107, z), (x*.471, h*.804, z*.471), .241, furnace.IRON)
            if height > 6:
                for a, u, v in _bays(8, radius*.96, .5):
                    if z*v+x*u > 0:
                        lancet(x+u, h+.312, z+v, .214, .293*height/level, "b64722", a)
                drum(x, z, h+.213, .089, radius*1.062, furnace.BRONZE, 8)
        drum(x, z, height-.228, .24, radius*1.089, furnace.BRONZE, 8)
        drum(x, z, height, .038, radius*.931, shadow, 8)
        with finish("Glow"):
            drum(x, z, height+.033, .031, radius*.71, "e04817", 8)
    for j in range(level):
        # Short service walks join the stacks. Their struts cast raking shadows on the shaft.
        h = 2.628+4.01*j
        radius = 2.042-.109*j
        for k in range(5):
            a, b = tau*(k-2.5)/10, tau*(k-1.5)/10
            x, z = cx+radius*sin(a), cz+radius*cos(a)
            u, v = cx+radius*sin(b), cz+radius*cos(b)
            m.beam((x, h, z), (u, h, v), .236, furnace.IRON)
            plate = [(cx+sin(t)*radius*f, h+.062, cz+cos(t)*radius*f)
                     for t, f in ((a, .6), (a, 1), (b, 1), (b, .6))]
            m.face(plate, furnace.IRON)
            m.face(plate[::-1], furnace.IRON, .42)
            if j:
                m.beam((x, h-.04, z), (x*.69, h-1.26, z*.69), .17, furnace.IRON)
                m.beam((x, h, z), (x, h+.756, z), .092, furnace.BRONZE)
                m.beam((x, h+.743, z), (u, h+.743, v), .087, furnace.IRON)
                m.beam((x, h+.23, z), (u, h+.23, v), .072, furnace.IRON)
        if j:
            m.beam((u, h, v), (u, h+.756, v), .092, furnace.BRONZE)
    for a, x, z in _bays(6, 1.117):
        horn(cx+x, y-.557, cz+z, 1 if x < 0 else -1, 2.72-1.139*x, furnace.IRON)
        drum(cx+x, cz+z, y-.181, .259, .401, furnace.BRONZE, 7)
    drum(cx, cz, y, .113, 1.624, furnace.IRON, 12)
    furnace.flame(cx, y+.11, cz, .663)


def _belfry(level):
    """An open bell chamber over a gothic school, with a large hanging bronze bell."""
    h = 3.32+2.321*(level-1)
    m.box(0, 0, 0, 4.57, h, 4.57, pick(graves.ASHLAR))
    for j in range(level):
        y = j*2.321
        m.box(0, y, 0, 4.98, .256, 4.98, pick(graves.CAPS))
        for i in (-1, 0, 1, 2):
            a = i*tau/4
            for k in (-1, 0, 1):
                if i == 0 and k == 0 and j < 2:
                    continue
                x, z = 2.292*sin(a)+k*1.25*cos(a), 2.292*cos(a)-k*1.25*sin(a)
                lancet(x, y+.38, z, .643, 1.78, "61959d" if k else necropolis.light, a)
    parish.portal(0, 2.341, 1.64, graves.ASHLAR)
    if h > 7:
        graves._weather(0, 0, 4.57, h, graves.ASHLAR[2])
    for s in (-1, 1):
        for t in (-1, 1):
            x, z = s*2.282, t*2.282
            m.box(x, 0, z, 1.141, h, 1.141, pick(graves.BASALT))
            for j in range(2*level):
                m.box(x, j*1.16, z, 1.237, .211, 1.237, pick(graves.ASHLAR))
            if level >= 2:
                m.beam((s*3.675, 0, z), (x, h*.81, z), .447, pick(graves.CAPS))
            if (s, t) == (-1, 1):
                # The stair carries on above the west bell arch into a steep slate cap.
                rise = 1.73+.492*level
                m.box(x, h, z, 1.12, rise, 1.12, pick(graves.BASALT))
                m.box(x, h+rise-.19, z, 1.42, .299, 1.42, pick(graves.CAPS))
                for a in (0, -tau/4, tau/4):
                    for j in range(level+1):
                        lancet(x+.568*sin(a), .643+j*2.32, z+.568*cos(a), .432, 1.461, "427282", a)
                for k in range(3):
                    r = .989-k*.288
                    m.strip((x, h+rise+k*1.009, z), (x, h+rise+(k+1)*1.009, z),
                            pick(graves.BASALT), [(0, r), (1, r-.319)], 4, tau/8)
            else:
                taper((x, h, z), (x, h+1.67+.39*t, z), .752, .018, necropolis.roof, 8)
            drum(s*1.718, t*1.718, h, 3.25, .338, pick(graves.ASHLAR), 8)
            for y in (h, h+2.85):
                drum(s*1.718, t*1.718, y, .352, .434, pick(graves.CAPS), 8)
        m.arch(0, h+1.625, 1.718*s, 1.616, 11, graves.ASHLAR, .397)
        for t in (-1, 1):
            m.beam((1.718*s, h+1.71, 1.718*t), (1.718*s, h+3.19, .472*t), .276, pick(graves.ASHLAR))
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
                m.box(u, 1.67+2.32*y, 2.334*t, 1.178, .169, 1.179, pick(graves.CAPS))
    m.box(0, h+3.16, 0, 4.815, .416, 4.815, pick(graves.CAPS))
    for j in range(7):
        r = 3.804*(1-j/7)**1.39
        m.strip((0, h+3.52+.674*j, 0), (0, h+4.217+.674*j, 0), pick(graves.BASALT),
                [(0, r), (1, .074+3.462*(1-(j+1)/7)**1.39)], 4, tau/8)
    taper((0, h+8.21, 0), (0, h+9.48, 0), .154, .021, m.iron, 6)
    if level >= 2:
        for s in (-1, 1):
            m.beam((-.21, h+9.068, 0), (s*1.14, h+8.907, 0), .079, m.iron)
        vane = [(0, h+9.42, .05), (0, h+8.656, .05), (1.04, h+8.917, .05)]
        m.face(vane, m.iron)
        m.face(vane[::-1], m.iron)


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
        top = (4.72 if level == 1 else 6.88)-s*.411
        taper((u, 1.761, -.987), (u, top, -1.087), .219, .119, m.bark, 7)
        horn(u, top-.28, -1.071, s, 1.25, bone)
        stronghold_hide(u, top-.526, -.903, .969, 1.843, "a94c34")
        for y in (top-.571, top-.395, top-.177):
            drum(u, -1.06, y, .143, .164, m.timber, 6)
    # The taut hides bend from the top of the drum rack to the shorter rear stakes.
    rack = 4.32 if level == 1 else 6.47
    for s in (-1, 1):
        m.rod((s*2.39, .03, -2.046), (s*2.39, rack-1.621-.223*s, -2.046), .129, m.post, 7)
        m.beam((s*2.39, rack-1.72-.223*s, -2.046), (s*2.31, rack-.411*s, -.97), .221, m.bark)
    for k in range(10):
        panel = []
        for u, f in ((k, 0), (k, 1), (k+1, 1), (k+1, 0)):
            t = u*.2-1
            panel.append((2.366*t, rack-1.69*f-(.411-.188*f)*t-.32*(1-t*t), -.97-1.08*f))
        tone = pick(("bb8856", "ae7851", "c79562"))
        m.face(panel, tone)
        m.face(panel[::-1], tone, .562)
        m.rod(panel[0], panel[1], .034, m.bark, 5)
    _war_drum(-1.074, 2.896, .966, 1.046)
    if level >= 2:
        _war_drum(.853, 2.649, 1.032, .806)
        m.rod((-2.461, 6.159, -.991), (2.461, 6.159, -.991), .155, m.post, 7)
        m.beam((-2.07, 6.159, -.976), (-2.07, 6.159, -.51), .127, m.timber)
        m.beam((1.33, 6.159, -.976), (1.33, 6.159, -.51), .127, m.timber)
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
    # A broken arcade at the water's edge frames the new carving behind the forecourt.
    for i in range(3):
        x = -.58+i*1.14
        height = (2.763, 2.763, 1.07)[i]
        m.strip((x, .146, -1.751), (x, height, -1.751), pick(mire._BLOCK),
                [(0, .303), (.769, .229), (1, .276)], 8, rough=.081)
        if i < 2:
            m.box(x, height, -1.751, .688, .221, .656, pick(mire._BLOCK))
        if i == 2:
            mire._moss(x, height, -1.751, .3)
    m.arch(-.01, 2.88, -1.751, .571, 7, mire._BLOCK, .381)
    m.box(-.11, 3.484, -1.751, 2.11, .26, .761, pick(mire._BLOCK))
    mire._moss(-.674, 3.774, -1.751, .431)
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
        detail.guild(town, level)
        # Keep the chapel steps and the foundry's fire baskets inside their offset plots.
        if town in ("dungeon", "inferno"):
            scale, dz = (.926, -.24) if town == "dungeon" else (.897, -.213)
            for i in range(start, len(m.faces)):
                points, tint, pigment = m.faces[i]
                p = np.asarray(points) * (1, 1, scale) + (0, 0, dz)
                m.faces[i] = p, tint, pigment
    elif plot == "war-lodge":
        {"stronghold": _drum_lodge, "swamp-bestiary": _spirit_circle}[town](level)
        detail.lodge(town, level)
    else:
        {"stables": _stables, "hall-of-records": _records,
         "shell-wall": _shell_wall, "undead-transformer": _transformer}[plot]()
        detail.service(plot)
