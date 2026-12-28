"""Stronghold and Inferno plot upgrades, in town metres. +Z is the entrance.

2560×1440 town shot. Dwellings span ~112–290 px by ~84–420 px, target
8–19k triangles under the 10k/14k/20k projected caps. Default lot 6×9×6 m.
Keep the goblin and orc camps inside 5.97×3.6×7.435 m at (-.885,-.4475),
roc 7.2×15.4×7.2, behemoth 9.8×3.2×9.8, kennel 6.1×3×5.3, pit 6.8×2.8×6.8.
Capitols retain the original hall envelopes and target 16–19k, cap 20k.
"""
from math import cos, sin, tau

from site_architecture import bone, drum, lancet, lantern, shadow, taper
from site_art import finish, m
from site_town_stronghold import stronghold_hide, stronghold_skin, stronghold_yurt
import town_inferno
from town_inferno import BASALT, BRONZE, EDGE, IRON, brazier, flame
import town_stronghold
import town_fire_detail
from town_stronghold import LOGS


OCHRE = ("b78a5a", "956947", "a57350", "785643", "986947")
RUST = "9c422f"


def shield(x, y, z, r):
    for radius, colour, depth in ((1, m.iron, 0), (.88, RUST, .05), (.31, m.brass, .09)):
        m.rod((x, y, z+depth), (x, y, z+depth+.065), r*radius, colour, 10)
    for i in range(8):
        u, v = x+r*.73*sin(i*tau/8), y+r*.73*cos(i*tau/8)
        m.rod((u, v, z+.1), (u, v, z+.15), .044, m.oak, 5)


def watch(x, y, z, r, h):
    """Criss-cross timbers supporting an open, roofed watch platform."""
    def at(j, f, height):
        return x+r*f*sin(j*tau/8), y+height*h, z+r*f*cos(j*tau/8)

    for j in range(8):
        taper(at(j, .87, 0), at(j, .72, 1.01), .12, .08, m.pick(LOGS))
        m.rod(at(j, .87, .04), at(j+1, .77, .67), .071, m.timber, 5)
        m.rod(at(j, .84, .39), at(j-1, .73, .67), .057, m.post, 5)
        for t in (.36, .65, .78):
            m.rod(at(j, .79, t), at(j+1, .79, t), .075, m.post, 5)
    drum(x, z, y+h*.63, .18, r*.98, m.bark, 12)
    lantern(x, y+h*.63+.19, z, r*.23, "f49b4c")
    stronghold_skin(x, z, y+h, r*1.12, r*.74, "a3754b", 12)
    stronghold_hide(x, y+h*.76, z+r*.86, r, h*.44, RUST)


def tusks(x, y, z, w, h, colour=bone):
    for s in (-1, 1):
        for i in range(6):
            def at(t):
                return (x+s*w*(.63+.32*sin(2.89*t)), y+h*t, z-.29*t*t)
            taper(at(i/6), at((i+1)/6), .19*w*(1.04-i/6), .19*w*(1.04-(i+1)/6), colour, 7)
        drum(x+s*w*.69, z, y+.06*h, .06*h, .19*w, BRONZE, 8)


def lodge(level):
    town_stronghold.hall(level)
    # A full-width gallery under the skull. Leave the stair open beneath it.
    for j in range(25):
        x = (j-12)*.434
        m.box(x, 5.58, 4.86, .427, .21, m.rand(2, 2.31), m.pick(LOGS))
        if j%3 == 0:
            m.rod((x, 5.5, 5.82), (x, 6.98, 5.82), .11, m.post, 6)
            if abs(x) > 2:
                m.rod((x, 4.49, 3.91), (x, 5.57, 5.86), .13, m.timber, 6)
    for h in (6.12, 6.85):
        m.rod((-5.38, h, 5.84), (5.38, h, 5.84), .11, m.timber, 7)
    for i in range(-4, 5):
        shield(i*1.19, 6.34, 5.96, .55)
    if level >= 3:
        for s in (-1, 1):
            watch(s*4.64, 5.98, -.47, 1.39, 4.52)
            for t in (-1, 1):
                m.rod((s*5.61, 2, t*.88-.47), (s*5.61, 6.7, t*.88-.47), .18, m.bark)
    if level == 4:
        # A second ridge of hide and a tall lookout rising behind the trophy.
        watch(0, 7.12, -1.12, 2.14, 7.12)
        for s in (-1, 1):
            m.rod((s*3.47, 6.72, 3.91), (s*3.31, 11.31, 3.93), .164, m.post)
            stronghold_hide(3.35*s, 10.74, 4.18, 1.52, 3.53, "b64027")
            tusks(4.7*s, 7.81, .43, 1.33, 2.36)


def spire(x, y, z, r, h):
    """Iron lantern tower with a corbelled rim and radial arrow slits."""
    m.strip((x, y, z), (x, y+h, z), m.pick(BASALT),
            [(0, r), (.17, .81*r), (.78, .81*r), (.83, r), (1, r)], 10, tau/20)
    for t, w in ((.09, .96), (.25, .86), (.76, .86), (.95, 1.05)):
        drum(x, z, y+h*t, .038*h, r*w, BRONZE, 10)
    for k in range(10):
        a = k*tau/10
        u, v = sin(a)*r, cos(a)*r
        lancet(x+u*.785, y+h*.34, z+v*.785, .37*r, .37*h, "f36323", a)
        m.rod((x+u*.88, y+.03*h, z+v*.88), (x+u*.79, y+.83*h, z+v*.79),
              .063*r, IRON, 5)
        if k%2 == 0:
            taper((x+.86*u, y+.98*h, z+.86*v), (x+.94*u, y+1.23*h, z+.94*v),
                  .16*r, .012, IRON, 5)
    taper((x, y+h, z), (x, y+1.36*h, z), .72*r, .018, IRON, 10)


def citadel(level):
    town_inferno.hall(level)
    # Processional arch built out over the gatehouse.
    m.arch(0, 6.08, 4.29, 2.25, 16, BASALT, .48)
    m.arch(0, 6.08, 4.57, 2.07, 16, (EDGE, BRONZE), .17)
    for s in (-1, 1):
        for j in range(10):
            m.box(2.25*s, j*.602, 4.08, .53, .594, .91, m.pick(BASALT))
            m.rod((s*2.24, j*.6+.32, 4.5), (s*2.24, j*.6+.32, 4.67), .094, EDGE, 6)
        spire(4.23*s, 7.71, 1.21, 1.16, 5.01)
        m.box(2.07*s, 5.99, 4.33, .85, .27, .73, BRONZE)
        # Deep blind arches in each side wall continue around the entry steps.
        for j in range(3):
            portal(s*(2.99+j*.91), 2.98, 1.31, .346, 1.96, True)
        if level >= 3:
            spire(s*2.58, 11.79, 2.75, 1.15, 5.77)
            m.box(4.12*s, 5.01, 3.68, 2.17, .31, 1.74, "52494a")
            for i in range(4):
                brazier((3.35+i*.51)*s, 5.32, 4.17)
    if level == 4:
        # Golden furnace and a line of fire over the clerestory.
        spire(0, 12.11, 1.42, 1.76, 6.48)
        tusks(0, 11.93, 3.25, 2.14, 5.67, BRONZE)
        drum(0, 1.42, 18.37, .42, 1.89, EDGE, 14)
        flame(0, 18.76, 1.42, .94)
        for j in range(-4, 5):
            brazier(j*.47, 8.86, 3.67)


def stockade(r, height, metal=False):
    """Keep the 44-degree opening on local +Z, facing the approach."""
    def at(j, f, h):
        return r*f*sin(j*tau/32), h, r*f*cos(j*tau/32)

    for j in range(2, 31):
        h = height*(1.14 if j%4 == 2 else m.rand(.72, 1.04))
        c = IRON if metal else m.pick(LOGS)
        m.rod(at(j, .94, 0), at(j, 1, .86*h), .076, c, 6)
        taper(at(j, 1, .84*h), at(j, 1.016, h), .09, .011, BRONZE if metal else m.timber, 5)
        if j < 30:
            for t in (.27, .61):
                m.rod(at(j, .97, height*t), at(j+1, .97, height*t), .051, c, 5)
        if j%4 == 2:
            m.strip(at(j, .94, 0), at(j, 1, .86*h), BRONZE if metal else m.oak,
                    [(.62, .087), (.69, .087)], 6)


def scree(r, stone):
    for j in range(31):
        a = m.rand(.46, tau-.46)
        d = m.rand(.8, 1)*r
        m.stone(d*sin(a), 0, d*cos(a), m.rand(.08, .26), m.rand(.14, .49), m.pick(stone), .98, 6)


def _war_tent():
    """A low campaign tent. Patches sag away from the lashed ridge pole."""
    for z in (-1.79, .37):
        for s in (-1, 1):
            taper((s*1.93, .12, z), (-s*.29, 2.98, z), .127, .062, m.post)
            for h in (2.51, 2.64):
                drum(0, z, h, .09, .187, m.oak, 6)
            m.rod((s*1.74, .41, z), (s*2.08, .13, z*1.1), .043, m.oak, 5)
        m.rod((0, .11, z-.32), (0, 2.64, z-.32), .112, m.bark)
    m.rod((0, 2.67, -2.04), (0, 2.67, .72), .094, m.post)

    def canvas(s, u, t):
        return (s*(1.97*t-.18*sin(3.14*t)), 2.74-2.49*t-.14*sin(3.14*u), -1.87+2.39*u)
    for s in (-1, 1):
        for i in range(6):
            a, b = i/6, (i+1)/6
            c = m.pick(("914531", "803d35", "ae6844"))
            for j in range(4):
                u, v = j*.25, (j+1)*.25
                p = [canvas(s, a, u), canvas(s, b, u), canvas(s, b, v), canvas(s, a, v)][::s]
                m.face(p, c)
                m.face(p[::-1], "59362a")
                if i%2 == 0:
                    m.rod(canvas(s, a, u), canvas(s, a, v), .047, m.bark, 5)
        m.face([canvas(s, 1, 0), canvas(s, 1, 1), (.59*s, .2, .47)][::-s], RUST)
        m.face([canvas(s, 0, 0), canvas(s, 0, 1), (0, .17, -1.87)][::s], "64352a")
        for j in range(4):
            x = s*(1.27+.17*j)
            taper((x, .12, -.77), (x, 1.81-.27*j, -.81), .088, .048, m.bark)
    m.face([(-.73, .13, .26), (.73, .13, .26), (0, 2.58, .26)], shadow)
    m.log_pile(1.71, .1, 3, 1.06, .126)


def camp(line, up):
    """A low goblin camp, or a war shelter with a shield rack and crossed cleavers."""
    goblin = line == "goblin"
    drum(0, 0, 0, .145, 2.67, "98724f", 16)
    if goblin:
        stronghold_yurt(-.61, -.72, 1.58, 1.7, "be8855")
        stronghold_yurt(1.05, -.93, 1.06, 1.22, "ad7c55")
    else:
        _war_tent()
    m.log_pile(-1.64, 1.29, 3, 1.17, .163)
    for j in range(3):
        m.barrel(1.29+j*.41, .96+j*.31, .26, .12)
    if goblin:
        for i in range(9):
            a = i*tau/9
            m.stone(.45+.44*sin(a), .113, 1.5+.44*cos(a), .17, .27, m.pick(OCHRE))
        flame(.45, .16, 1.5, .31)
        for s in (-1, 1):
            m.rod((.45+s*.56, .12, 1.5), (.45+s*.56, 1.38, 1.5), .068, m.bark)
        m.rod((-.28, 1.32, 1.5), (1.18, 1.32, 1.5), .066, m.oak)
        drum(.45, 1.5, .74, .39, .29, m.iron)
        m.rod((.45, 1.11, 1.5), (.45, 1.32, 1.5), .032, m.iron)
    else:
        for s in (-1, 1):
            m.rod((1.37-.57*s, .11, 1.73), (1.37+s*.64, 2.52, 1.73), .067, m.post)
            taper((1.37+s*.44, 2.15, 1.73), (1.37+s*.96, 1.92, 1.73), .11, .38, m.iron)
        for j in range(3):
            shield(.51+j*.78, .84, 1.79, .46)
    if up:
        stockade(2.6, 1.27)
        for s in (-1, 1):
            x, z = (s*1.22, 2.3) if goblin else (s*1.94, -.91)
            m.rod((x, 0, z), (x, 3.41, z), .099, m.post)
            stronghold_hide(x, 3.23, z+.09, .94, 1.66, RUST)
        if goblin:
            stronghold_yurt(1.46, 1.77, .77, 1.19, "bd8a55")
        else:
            tusks(0, 1.02, 2.44, 1.34, 2.47)


def eyrie(line, up):
    roc = line == "roc"
    h, r = (9.13, 2.52) if roc else (3.17, 1.53)
    for i in range(12):
        a = i*tau/12
        m.stone(r*.68*sin(a), 0, r*.68*cos(a), r*.48, h*m.rand(.42, .78), m.pick(OCHRE))
    for j in range(8):
        def at(i, f, t):
            return f*r*sin(i*tau/8), h*t, f*r*cos(i*tau/8)
        taper(at(j, .94, 0), at(j, .68, 1.06), .154, .113, m.post, 7)
        for t in (.45, .71):
            m.rod(at(j, .78, t), at(j+1, .71, t+.24), .095, m.timber, 6)
            m.rod(at(j, .78, t), at(j+1, .78, t), .079, m.post, 6)
        m.rod(at(j, .71, .76), at(j, .99, .99), .13, m.bark, 6)
    for s in (-1, 1):
        m.rod((s*.44, 0, r*1.19), (s*.44, h, .97*r), .068, m.post)
    for j in range(26 if roc else 12):
        f = j/(26 if roc else 12)
        m.box(0, h*f, r*(1.19-.22*f), .99, .078, .094, m.timber)
    drum(0, 0, h-.14, .24, r, m.post, 14)
    for j in range(72):
        a = j*2.4
        y = h+.11+.011*j
        m.rod((r*.81*sin(a), y, r*.81*cos(a)),
              (r*1.15*sin(a+1.44), y+.11, r*1.15*cos(a+1.44)),
              m.rand(.048, .098), m.pick(LOGS), 5)
    for j in range(3):
        x = (j-1)*r*.42
        m.strip((x, h+.11, .1), (x+.13, h+1.53, .12), bone,
                [(0, .23), (.31, .41), (.62, .36), (1, .09)], 9)
    if not roc:
        # Harpies hang torn hides and light woven roosts below the high nest.
        stronghold_yurt(-1.54, -.39, 1.18, 1.39, "904333")
        stronghold_yurt(1.54, -.39, 1.18, 1.39, "a47a4e")
    if up:
        for s in (-1, 1):
            x = s*r*.83
            m.rod((x, h*.76, -.72), (x, h+3.37, -.72), .119, m.bark)
            stronghold_hide(x, h+3.18, -.65, 1.29, 1.88, "b54d29")
            shield(x, h-.42, r*.43, .47)
    if roc:
        # Stacked platforms on the cliff, with an outward landing for each ladder.
        for i in range(3):
            y = h*(i+1)/4
            for j in range(10):
                m.box((j-4.5)*.406, y, 2.22, .39, .142, 1.41, m.pick(LOGS))
            for s in (-1, 1):
                m.rod((s*1.72, y-1.42, 1.68), (s*1.72, y, 2.74), .119, m.bark)
                m.rod((s*1.76, y, 2.62), (s*1.76, y+.88, 2.62), .083, m.post)
                stronghold_hide(s*1.76, y+.71, 2.83, .91, 1.19, RUST)
                shield(s*1.76, y+.27, 2.93, .41)
        if up:
            tusks(0, h-.44, -1.45, 2.67, 5.13)
    elif up:
        stronghold_skin(0, 0, h+2.42, 2.11, 1.14, "8c5934", 14)


def _wolf_den(up):
    """Low, separate bays for wolves under a hide stretched over bent ribs."""
    for x in (-1.03, 1.03):
        m.box(x, .08, -.71, 1.85, .91, 2.23, "5c392a")
        m.box(x, .09, .422, 1.33, .77, .077, shadow)
        m.rod((x, .84, .32), (x, .84, .49), .684, shadow, 10)
        for j in range(4):
            z = -1.83+j*.783
            m.arch(x, .81, z, .92, 7, LOGS, .099)
            if j < 3:
                for i in range(7):
                    def skin(k, t):
                        a = k*tau/14
                        return x+1.013*cos(a), .79+1.03*sin(a), z+t
                    m.face([skin(i, 0), skin(i+1, 0), skin(i+1, .783), skin(i, .783)],
                           m.pick(("905a3f", "70422f", "85523d")))
        for s in (-1, 1):
            u = x+s*.88
            m.rod((u, 0, .5), (u, 1.19, .5), .139, m.post, 6)
            m.rod((u, .94, .5), (u, .94, -1.87), .13, m.bark, 6)
        if up:
            m.rod((x, .11, -1.37), (x, 4.12, -1.37), .16, m.bark)
            stronghold_hide(x, 3.81, -1.15, 1.19, 1.83, RUST)
    if up:
        # A lookout on the spine between both dens.
        watch(0, 1.41, -.7, 1.46, 3.37)


def pens(line, up):
    centaur = line == "centaur"
    stockade(2.73, 1.19)
    for j in range(3):
        m.barrel(1.18+j*.39, .63, .205, 0)
    if centaur:
        for j in range(7):
            m.rod((-1.76, .14+j*.276, -1.82), (1.76, .14+j*.276, -1.82), .157, m.pick(LOGS), 6)
        for i in range(3):
            x = (i-1)*1.59
            m.rod((x, 0, -.19), (x, 2.71, -.19), .137, m.post, 6)
            m.beam((x, 1.89, -1.91), (x, 2.62, .32), .201, m.post)
            for j in range(3):
                m.box(x, .12+j*.42, -.91, .126, .111, 1.64, m.timber)
        for i in range(16):
            x = (i-7.5)*.24
            m.beam((x, 1.97, -2.13), (x, 2.73, .34), .248, m.pick(LOGS), .51)
        stronghold_hide(-1.42, 2.77, .31, .83, 1.42, RUST)
        for s in (-1, 1):
            m.rod((s*1.47, 0, 1.65), (s*1.47, 2.14, 1.65), .094, m.bark)
            for j in range(4):
                m.rod((s*1.47, 1.52, 1.75+j*.044), (s*1.47, 1.52, 1.82+j*.044),
                      .59-.141*j, (bone, RUST)[j%2], 12)
    else:
        _wolf_den(up)
        for s in (-1, 1):
            m.rod((s*1.42, .06, 1.26), (s*1.42, 1.62, 1.26), .134, m.bark)
            shield(s*1.42, 1.18, 1.39, .48)
        tusks(0, .11, 2.28, 1.29, 2.88)
    if up and centaur:
        watch(-1.42, .18, -.97, 1.21, 4.67)
        stronghold_skin(1.13, -.81, 2.71, 1.45, 1.77, "995b39", 14)
        for s in (-1, 1):
            m.rod((1.12+s*.81, 0, -.91), (1.12+s*.81, 3.19, -.91), .13, m.bark)


def giant(line, up):
    """Caves under shattered arches, ammunition ramp, ogre drums or tusked stock pen."""
    beast = line == "behemoth"
    r, h = (4.11, 2.58) if beast else (2.37, 3.35)
    scree(r, OCHRE)
    for j in range(16):
        a = .81+j*(tau-1.62)/15
        m.stone(.76*r*sin(a), 0, .76*r*cos(a), .322*r, m.rand(.81, 1.03)*h, m.pick(OCHRE))
    m.box(0, 0, .38, 1.53*r, h*.83, r*.71, "594638")
    m.box(0, 0, .44+r*.36, r*.91, 1.2, .14, shadow)
    m.rod((0, 1.13, .39+r*.36), (0, 1.13, .49+r*.36), r*.444, shadow, 14)
    m.arch(0, 1.13, .53+r*.36, r*.5, 13, OCHRE, .304)
    for s in (-1, 1):
        m.box(r*.484*s, 0, .51+r*.36, .32, 1.23, .36, m.post)
    if beast:
        stockade(4.53, 1.56)
        tusks(0, 0, 2.58, 2.81, 2.94)
        if up:
            for s in (-1, 1):
                stronghold_hide(2.33*s, 2.52, 3, 1.15, 1.72, RUST)
                m.rod((s*2.32, 0, 2.93), (s*2.32, 2.96, 2.93), .16, m.bark)
                for j in range(5):
                    taper((s*(2.48+.38*j), .31, 2.3-.59*j),
                          (s*(2.25+.32*j), 2.7-.14*j, 2.3-.59*j), .312, .012, bone)
    elif line == "ogre":
        stronghold_skin(0, -.32, 2.97, 2.33, 2.07, "825237", 16)
        for s in (-1, 1):
            for j in range(2):
                x = s*(1.61+j*.68)
                drum(x, 1.52, 0, 1.49, .393, m.post)
                drum(x, 1.52, 1.45, .09, .4, bone)
                for y in (.22, 1.21):
                    drum(x, 1.52, y, .14, .426, m.iron)
            if up:
                watch(1.52*s, 1.99, -.72, 1.18, 3.94)
                tusks(1.75*s, 1.54, 1.49, .88, 2.13)
    else:
        m.box(0, 2.68, 0, 3.89, .41, 3.39, m.post)
        for j in range(10):
            m.stone(m.rand(-1.55, .91), 3.09, m.rand(-1.17, 1.12), .56, .92, m.pick(OCHRE))
        m.wheel_rim(1.41, 4.11, .73, .88, 0, .36, 8)
        m.rod((1.41, 3, .56), (1.41, 5.69, .56), .21, m.bark)
        m.rod((1.41, 5.51, .56), (-1.68, 4.72, .56), .166, m.post)
        m.cords((-1.61, 4.69, .56), (-1.61, 3.43, .56), .054)
        if up:
            watch(-1.31, 3.02, -.68, 1.19, 3.64)
            stronghold_hide(.03, 3.08, 1.81, 1.82, 1.46, RUST)


def portal(x, z, y, w, h, bars=False):
    """Recessed doorway with glowing slits behind a wrought grille."""
    m.rod((x, y+h, z-.04), (x, y+h, z+.04), w, shadow, 14)
    m.box(x, y, z, w*2, h, .09, shadow)
    m.arch(x, y+h, z+.09, w, 12, BASALT, .21)
    m.arch(x, y+h, z+.23, w*.93, 12, (BRONZE, EDGE), .054)
    for s in (-1, 1):
        for j in range(4):
            m.box(x+s*w, y+j*h/4, z+.1, .253, h*.243, .32, m.pick(BASALT))
        m.box(x+s*w, y+h, z+.13, .32, .13, .37, BRONZE)
    for k in range(-4, 5):
        u = k*.191
        top = h+w*(1-u*u)**.5
        if bars:
            with finish("Glow"):
                m.box(x+w*u, y, z+.061, w*.174, top*.64, .022, "c54321")
            m.box(x+w*u, y, z+.1, w*.093, top, .08, IRON)
        else:
            m.box(x+w*u, y, z+.09, w*.178, top*.962, .092, "693e2d")
        for t in (.18, .83):
            m.rod((x+w*u, y+t*h, z+.18), (x+w*u, y+t*h, z+.24), .041, EDGE, 5)
    for t in (.18, .83):
        m.box(x, y+t*h-.049, z+.159, w*1.72, .098, .09, BRONZE)


def foundry(line, up):
    """Three arched kennels, a charger stable or the armoured juggernaut forge."""
    dogs, forge = line == "hell-hound", line == "juggernaut"
    h = 1.53 if dogs else 3.11
    m.box(0, 0, -.71, 4.23, h, 2.21, "453d40")
    for j in range(4):
        for s in (-1, 1):
            m.box(2.07*s, j*h/4, -.74, .22, h*.242, 2.39, m.pick(BASALT))
    if forge:
        # A steep, stepped hood collects exhaust under three iron flues.
        for i in range(4):
            m.box(0, h+.241*i, -.78, 4.52-.31*i, .23, 2.46-.18*i, m.pick(BASALT))
        m.strip((0, h+.71, -1.21), (0, 7.28 if up else 5.86, -1.21), IRON,
                [(0, .66), (.16, .57), (.84, .43), (.93, .57), (1, .58)], 10)
        drum(0, -1.21, 7.27 if up else 5.85, .061, .5, shadow)
    elif dogs:
        for j in range(12):
            m.box((j-5.5)*.381, h, -.78, .373, .211, 2.55, m.pick(BASALT))
    else:
        # A steep gable over the charger's stalls, with an open vent
        # beneath each bronze verge.
        for i in range(10):
            x = (i-4.5)*.451
            m.beam((x, h, -1.93), (x, h+.88, -.77), .439, m.pick(BASALT), .43)
            m.beam((x, h+.88, -.77), (x, h, .42), .439, m.pick(BASALT), .43)
        for s in (-1, 1):
            m.face([(2.17*s, h-.04, -1.89), (2.17*s, h+.86, -.77),
                    (2.17*s, h-.04, .42)][::s], shadow)
            for z in (-1.87, .4):
                m.beam((2.19*s, h-.09, z), (2.19*s, h+.89, -.77), .124, BRONZE)
                m.beam((2.19*s, h-.07, -.77), (2.19*s, h+.51, z*.36-.49), .141, BRONZE)
    stockade(2.53 if dogs else 2.72, .96 if dogs else 1.43, True)
    if dogs:
        for x in (-1.32, 0, 1.32):
            portal(x, .43, .036, .496, .69, True)
        for s in (-1, 1):
            for z in (-1.46, -.74, -.02):
                lancet(s*2.18, .24, z, .47, 1, "d84226", s*tau/4)
                m.box(s*2.18, .11, z, .23, .14, .61, m.pick(BASALT))
            for z in (-1.79, -.35):
                m.beam((s*2.31, .06, z), (s*2.17, 1.64, z), .206, IRON)
            for j in range(5):
                m.box(.67*s, 0, .66+.31*j, .079, .66, .083, IRON)
            m.box(.67*s, .61, 1.23, .081, .11, 1.32, BRONZE)
        if up:
            # Three paired horns over the Cerberus pens.
            for x in (-1.34, 0, 1.34):
                tusks(x, 1.67, .27, .61, 1.26, BRONZE)
                brazier(x, 1.69, -.91)
    else:
        portal(0, .43, .06, 1.06, 1.67, forge)
        for s in (-1, 1):
            lancet(1.63*s, .54, .41, .61, 2.1, "ee4b20")
            if forge:
                # Heavy drive wheels sit either side of the blast doors.
                m.wheel_rim(1.67*s, 1.12, .91, .79, 0, .56, 9)
                for i in range(12):
                    a = i*tau/12
                    m.box(1.67*s+.79*cos(a), 1.04+.79*sin(a), .91, .227, .19, .22, m.iron)
                top = 5.07+.54*s+(.72 if up else 0)
                m.strip((1.21*s, 3.19, -1.03), (1.21*s, top, -1.03), IRON,
                        [(0, .62), (.36, .44), (.94, .36), (1, .47)], 10)
                drum(1.21*s, -1.03, top-.04, .13, .49, BRONZE)
                drum(1.21*s, -1.03, top+.09, .013, .412, shadow)
                for j in (-1, 0, 1):
                    lancet(s*2.18, .72, -.78+.63*j, .47, 1.94, "c44324", s*tau/4)
                if up:
                    flame(1.21*s, top+.09, -1.03, .33)
            else:
                # Horseshoe above the open paddock.
                m.rod((1.73*s, 0, 1.73), (1.73*s, 2.18, 1.73), .134, IRON)
                brazier(1.73*s, 2.11, 1.73)
                m.box(1.39*s, .36, 1.19, .51, .42, .96, "684731")
        if not forge:
            m.arch(0, 3.61, -.32, 1.01, 12, (BRONZE, EDGE), .24)
            for s in (-1, 1):
                m.box(s, 3.26, -.32, .26, .38, .32, BRONZE)
        if up and forge:
            # Hoist above the loading bay. Two chains drop to the travelling beam.
            m.box(0, 5.31, .76, 4.13, .31, .32, IRON)
            for s in (-1, 1):
                m.beam((s*1.9, .06, .68), (s*1.9, 5.5, .76), .26, IRON)
                m.beam((s*1.9, 4.11, .76), (s*.89, 5.31, .76), .17, BRONZE)
                chains(s*.71, .76, 5.34, 1.65)
            m.box(0, 3.79, .76, 1.86, .17, .18, BRONZE)
        elif up:
            for s in (-1, 1):
                spire(1.78*s, 2.85, .065, .74, 3.37)
            tusks(0, 3.17, .46, 1.53, 2.83, BRONZE)


def chains(x, z, y, length):
    for i in range(10):
        for j in range(6):
            def at(k):
                u = .094*cos(k*tau/6)
                return (x+u*(i%2), y-length*(i+sin(k*tau/6)*.72)/10, z+u*(1-i%2))
            m.rod(at(j), at(j+1), .026, m.iron, 4)


def pit(line, up):
    """The hoist spans the pit. The Tormentor hangs a bladed cage above it."""
    winch = line == "pit-fiend"
    h = 1.97 if winch else 3.86
    drum(0, 0, 0, .31, 2.73, IRON, 16)
    with finish("Glow"):
        drum(0, 0, .29, .046, 2.28, "c13212", 16)
    for j in range(16):
        def at(i):
            return 2.44*sin(i*tau/16), .46, 2.44*cos(i*tau/16)
        m.beam(at(j), at(j+1), .43, m.pick(BASALT), 1.15)
        x, _, z = at(j)
        for i in range(3):
            a = (j+i/3)*tau/16
            u, v = 2.01*sin(a), 2.01*cos(a)
            m.stone(u, .27, v, .261, m.rand(.13, .52), m.pick(BASALT), .96, 7)
            drum(x, z, .72+i*.081, .046, .211, BRONZE, 6)
        if j%2:
            drum(x, z, .62, .32, .15, BRONZE, 6)
            taper((x, .92, z), (x, 1.29, z), .14, .012, IRON)
    for s in (-1, 1):
        for t in (-1, 1):
            m.beam((2.29*s, .42, 1.25*t), (2.31*s, h, 0), .32, IRON)
        drum(2.27*s, 0, h-.26, .39, .419, BRONZE)
        chains(.78*s, .19, h-.18, h-.66)
    m.rod((-2.66, h, 0), (2.66, h, 0), .232, m.iron, 10)
    for j in range(13):
        m.rod((-.91+.15*j, h, 0), (-.834+.15*j, h, 0), .306, BRONZE, 10)
    if winch:
        m.wheel_rim(-2.87, h, 0, .68, 1, .22, 7)
        if up:
            for s in (-1, 1):
                for t in (-1, 1):
                    x, z = s*1.82, t*1.86
                    drum(x, z, .5, .82, .33, IRON)
                    brazier(x, 1.32, z)
                tusks(0, .41, 2.28*s, 1.5, 2.28, "6f5545")
    else:
        for j in range(10):
            a = tau*j/10
            x, z = .96*sin(a), .96*cos(a)
            drum(x, z, 1.03, 2.16, .081, m.iron, 6)
            taper((x, 1.08, z), (x*.68, 1.58, z*.68), .119, .017, BRONZE)
        for y in (1, 3.12):
            drum(0, 0, y, .14, 1.03, IRON)
        if up:
            for s in (-1, 1):
                spire(2.29*s, .37, -.88, .61, 4.89)
            tusks(0, 3.89, 0, 1.22, 2.67, BRONZE)


def _imp_pools():
    for j, (x, z) in enumerate(((-1.24, .81), (1.24, .81), (0, -1.13))):
        h = .83 if j != 2 else 1.5
        m.strip((x, 0, z), (x, h, z), IRON,
                [(0, 1.16), (.3, .92), (.84, 1.07), (1, 1.16)], 12)
        for y in (.22, h-.11):
            drum(x, z, y, .13, 1.17, BRONZE, 12)
        with finish("Glow"):
            drum(x, z, h, .064, .94, "cc3214", 12)
        for i in range(10):
            a = i*tau/10
            u, v = x+1.01*sin(a), z+1.01*cos(a)
            m.stone(u, h, v, .17, m.rand(.13, .37), m.pick(BASALT))
            m.box(u, .07, v, .21, h-.16, .198, m.pick(BASALT))
        if j == 2:
            flame(x, h+.04, z, .57)


def hatchery(line, up):
    """Sunken birthing pools beneath the horned shrine or the imps' perches."""
    scree(2.49, BASALT)
    if line == "imp":
        _imp_pools()
        for s in (-1, 1):
            x = s*1.82
            m.rod((x, 0, -1.32), (x, 3.46, -1.32), .124, IRON)
            for j in range(4):
                m.rod((x-.68, 1.69+j*.48, -1.32), (x+.68, 1.69+j*.48, -1.32), .092, BRONZE)
            if up:
                spire(x, 0, -1.67, .81, 4.53)
    else:
        # One great cauldron split by a broken crown, molten rock between
        # the buttresses. The plaza of low individual pools belongs to imps.
        m.strip((0, .03, -.25), (0, 2.31, -.25), IRON,
                [(0, 2.21), (.24, 1.66), (.61, 1.92), (.84, 2.12), (1, 2.17)], 16)
        with finish("Glow"):
            drum(0, -.25, 2.31, .084, 1.84, "b42512", 16)
        for j in range(14):
            a = j*tau/14
            u, v = sin(a), cos(a)
            m.strip((u*2.24, 0, v*2.24-.25), (u*2.06, 2.61-.37*v, v*2.06-.25), m.pick(BASALT),
                    [(0, .41), (.49, .21), (.81, .32), (1, .22)], 7)
            for h in (.18, 1.79):
                m.beam((u*2.17, h, v*2.17-.25),
                       (sin(a+tau/14)*2.17, h, cos(a+tau/14)*2.17-.25), .182, BRONZE)
            for i in range(3):
                p = a+i*tau/42
                m.rubble(sin(p)*1.94, 2.29, cos(p)*1.94-.25, .237, m.rand(.13, .42), m.pick(BASALT))
        tusks(0, 1.74, -.81, 2.33, 2.87, "6a544b")
        flame(0, 2.3, -.25, .61)
        if up:
            m.arch(0, 3.13, -1.71, 1.76, 14, BASALT, .44)
            for s in (-1, 1):
                m.box(s*1.76, 0, -1.71, .47, 3.18, .57, IRON)
            tusks(0, 4.66, -1.71, .98, 1.89, BRONZE)


def court(line, up):
    """A red-curtained gallery for succubi or a furnace portal for devils."""
    devil = line == "devil"
    for j in range(8):
        m.box(0, 0, 2.63-.23*j, 2.21, .134*(j+1), .242, m.pick(BASALT))
    m.box(0, 0, -.67, 4.65, 1.18, 3.33, IRON)
    m.box(0, 1.15, -.71, 3.42, 3.36, 2.28, "48393f")
    portal(0, .54, 1.1, 1.12, 1.76, devil)
    for s in (-1, 1):
        spire(1.73*s, 0, -1.65, .83, 3.42)
        for j in range(5):
            m.box(1.42*s, .201*j, 2.58-j*.247, .45, .29, .41, m.pick(BASALT))
            m.rod((1.42*s, .201*j+.21, 2.58-j*.247), (1.42*s, .201*j+.71, 2.58-j*.247),
                  .094, BRONZE, 6)
        m.rod((1.42*s, .67, 2.68), (1.42*s, 1.57, 1.49), .087, EDGE, 6)
        spire(1.76*s, .03, .42, .88, 3.83 if devil else 4.89)
        brazier(1.41*s, 1.04, 1.26)
        for j in range(4):
            lancet(1.72*s, 1.78, -.33-j*.41, .33, 1.99, "e96532", s*tau/4)
        if devil:
            tusks(0, 3.88, s*.78-.34, 1.74, 3.73, "655151")
            if up:
                spire(s*1.95, .18, -1.46, .94, 6.29)
        else:
            stronghold_hide(s*1.8, 3.76, 1.47, 1.18, 2.43, "8c2032")
    if devil:
        flame(0, 4.5, -.43, 1.12 if up else .63)
    else:
        drum(0, -.86, 4.47, .28, 1.71, BRONZE, 12)
        stronghold_skin(0, -.86, 4.73, 1.92, 1.71, "882a38", 16)
        if up:
            spire(0, 4.84, -.83, 1.15, 2.93)
            m.box(0, 3.98, 1.16, 3.68, .21, 1.47, "874b39")
            for j in range(12):
                m.box((j-5.5)*.29, 4.19, 1.82, .11, .77, .12, BRONZE)
            m.box(0, 4.91, 1.82, 3.41, .14, .16, EDGE)


QUARTERS = {
    "goblin": camp, "orc": camp, "harpy": eyrie, "roc": eyrie,
    "centaur": pens, "wolf-rider": pens, "ogre": giant, "cyclops": giant, "behemoth": giant,
    "imp": hatchery, "horned-demon": hatchery, "hell-hound": foundry, "hell-charger": foundry,
    "juggernaut": foundry, "pit-fiend": pit, "tormentor": pit, "succubus": court, "devil": court,
}


def draw(town, plot, level):
    if plot == "town-hall":
        (lodge if town == "stronghold" else citadel)(level)
        town_fire_detail.hall(town, level)
        return
    line = plot.removeprefix("dwelling-" + town + ".")
    QUARTERS[line](line, level == 2)
    if town == "stronghold":
        if line in ("ogre", "cyclops"):
            stockade(2.81, 1.14)
            for s in (-1, 1):
                shield(s*1.51, .83, 2.43, .52)
                stronghold_hide(s*1.51, 1.41, 2.26, 1.12, 1.11, RUST)
        if line in ("goblin", "orc", "wolf-rider", "centaur", "harpy", "behemoth"):
            scree(2.48 if line != "behemoth" else 4.51, OCHRE)
            for s in (-1, 1):
                m.log_pile(1.96*s, -.38, 3, 1.45, .138)
    elif line in ("horned-demon", "imp", "succubus"):
        stockade(2.79, 1.19, True)
    elif line in ("hell-charger", "juggernaut", "devil"):
        scree(2.51, BASALT)
    town_fire_detail.dress(line, level == 2)
    if line in ("orc", "goblin", "behemoth"):
        import numpy as np
        for i, (poly, tint, pigment) in enumerate(m.faces):
            points = np.asarray(poly)
            if line == "behemoth":
                points[:, 1] *= .93
            else:
                points = points + (-.885, 0, -.4475)
            m.faces[i] = points, tint, pigment
