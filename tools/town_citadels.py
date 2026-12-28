"""Citadels, castles and Grail monuments from the town paintings.

Fort upgrades use the layout's existing wall and tower pick volumes. At
2560×1440 the wards cover ~680×290–460 px, with a 20k cap per level.
Grail plots allow a 5.5×11.6×5.4 m shrine (154–206 px equivalent side),
capped at 14k for Haven and 20k elsewhere. Y up, doors and steps to +Z.
"""
from math import cos, sin, tau

from site_architecture import (STYLES, academy, bone, canopy, drum, dungeon, haven, horn,
                               inferno, lancet, lantern, necropolis, orbit, shadow, shell,
                               stronghold, sunburst, swamp, sylvan, taper)
from site_art import finish, m, pick, rand
from site_groves import limb, spray, tuft, yew
from site_town_stronghold import stronghold_hide, stronghold_skin
from town_dungeon import _needle
from town_forts import build as fort
from town_fort_detail import monument
from town_haven import pennant
from town_inferno import flame


_CLOTH = {haven: "e8e2cf", academy: "244679", sylvan: "b3c9a1", inferno: "942e1d",
          necropolis: "84858d", dungeon: "573174", stronghold: "ab4a29", swamp: "637454"}


def _banner(style, x, y, z, width, length):
    """Split standards draped from the gallery, picked out in faction metalwork."""
    edging = m.brass if style in (haven, academy, inferno) else style.trim
    m.rod((x-width*.62, y, z), (x+width*.62, y, z), .062, edging, 6)

    def cloth(u, t):
        return (x+width*u, y-length*t*(1-.23*(1-2*abs(u))**2),
                z+.048*cos(12*u+3*t)+.06*t)

    for i in range(10):
        u, v = i*.1-.5, i*.1-.4
        for j in range(6):
            a, b = j/6, (j+1)/6
            panel = [cloth(u, a), cloth(u, b), cloth(v, b), cloth(v, a)]
            m.face(panel, edging if i in (0, 9) else _CLOTH[style], .93+.18*cos(i))
            m.face(panel[::-1], _CLOTH[style], .68)
    cy, cz = y-.34*length, z+.094
    if style == haven:
        m.rod((x, cy, cz), (x, cy, cz+.044), width*.165, edging, 10)
        sunburst(x, cy, cz, width*.14, width*.36, .053, .014, 4)
    else:
        for s in (-1, 1):
            m.beam((x, cy+width*.43, cz), (x+s*width*.26, cy, cz), .061, edging)
            m.beam((x, cy-width*.43, cz), (x+s*width*.26, cy, cz), .061, edging)
        with finish("Glow"):
            m.rod((x, cy, cz), (x, cy, cz+.031), .124, style.light, 8)


def _citadel(style):
    """Reinforce the planked gate with iron straps and two watch bays."""
    gate = .37 if style == sylvan else 2
    timber = style in (stronghold, sylvan, swamp)
    crown = 3.94 if timber else 5.92 if style == haven else 4.93
    front = 7.31 if style == stronghold else 7.45
    metal = m.brass if style in (academy, haven, inferno) else m.iron
    for s in (-1, 1):
        with finish("Alloy"):
            for u in (.12, 1.33):
                m.box(gate+s*u, .11, 7.244, .144, 2.92, .075, metal)
            for j in range(3):
                y = .2+j*1.14
                m.box(gate+s*.74, y, 7.26, 1.37, .13, .058, metal)
                for i in range(4):
                    x = gate+s*(.216+i*.335)
                    m.rod((x, y+.059, 7.28), (x, y+.059, 7.33), .049, style.trim, 5)
            m.rod((gate+s*.36, 1.67, 7.21), (gate+s*.36, 1.67, 7.31), .135, style.trim, 8)
        # A pair of lit guardrooms flank the doorway. Their timber and stone
        # casings follow the existing curtains without masking the arch.
        x = gate+s*2.35
        width = 1.52
        m.box(x, .05, 7, width, crown-.59, .66 if style == stronghold else .99, style.foot)
        m.box(x, crown-1.67, front+.05, 1.24, .81, .058, shadow)
        for i in range(3):
            u = x+.369*(i-1)
            with finish("Glow"):
                m.box(u, crown-1.56, front+.082, .168, .59, .014, style.light)
        for k in (-1, 1):
            v = x+k*.69
            for j in range(5):
                m.box(v, j*(crown-.69)/5, front, .235, (crown-.78)/5,
                      .164 if style == stronghold else .28, pick((style.wall, style.trim)))
        m.box(x, crown-.78, 7, width+.24, .22, .796 if style == stronghold else 1.185, style.trim)
        if timber:
            for j in range(5):
                v = x+.323*(j-2)
                taper((v, crown-.58, 7.14), (v, crown, 7.15), .17, .058, m.post, 5)
        else:
            for k in (-1, 1):
                m.box(x+k*.524, crown-.56, 7, .54, .53, 1.03, style.wall)
    if timber:
        for s in (-1, 1):
            x = gate+1.4*s
            m.beam((gate, 3.89, 7.19), (x, 3.04, 7.19), .183, style.trim)
            for i in range(4):
                u = x-.25*i*s
                taper((u, 3.02+.161*i, 7.22), (u, 2.76+.15*i, 7.24), .104, .019, bone)
    else:
        m.box(gate, 3.91, 7, 3.27, crown-4.42, 1.076, style.wall)
        for i in range(-2, 3):
            m.box(gate+i*.641, crown-.52, 7, .374, .487, .93, style.wall)
        m.arch(gate, 2.14, 7.356, 1.81, 13, (style.wall, style.trim), .247)
    if style == sylvan:
        for side in (-1, 1):
            limb([(gate+side*1.72, 0, 7.47, .36), (gate+side*1.73, 2.91, 7.47, .24),
                  (gate+side*.97, 4.19, 7.46, .22), (gate-side*.48, 4.84, 7.39, .07)], m.post)
    elif style == swamp:
        shell(gate, 4.34, 7.44, .932)
    elif style == dungeon:
        for side in (-1, 1):
            m.beam((gate+side*1.82, 4.48, 7.29), (gate, 6.72, 7.29), .36, style.trim)
            _needle(gate+side*1.82, 7.29, 4.61, 2.84, .37)
    elif style == necropolis:
        for i in range(-5, 6):
            top = 3.83-.31*abs(i)
            taper((gate+i*.25, top, 7.44), (gate+i*.25, 0, 7.44), .073, .059, m.iron, 5)
        for y in (.22, 1.49, 2.38):
            m.box(gate, y, 7.44, 2.91, .126, .18, m.iron)
    elif style == inferno:
        for sign in (-1, 1):
            horn(gate+sign*1.9, crown-.48, 7.2, sign, 2.9, "743e2b")
            m.beam((gate, .51, 7.34), (gate+sign*1.31, 2.95, 7.34), .18, "aa6939")


def _rampart(style):
    """Fit the east and west curtains with covered firing positions."""
    for side in (-1, 1):
        x = side*(10 if style == haven else 10.3)
        if style in (swamp, stronghold, sylvan):
            for j in range(-5, 6):
                z = j*.879
                m.rod((x, .21, z-.42), (x, 3.36, z+.42), .143, m.timber, 5)
                m.rod((x, .21, z+.42), (x, 3.36, z-.42), .143, m.post, 5)
            continue
        y = 4.91 if style == haven else 3.91
        m.box(x, y-.69, 0, 1.117, .68, 10.48, style.foot)
        for j in range(-5, 6):
            z = j*.91
            m.box(x, y-.62, z, 1.169, .571, .254, style.wall)
            m.box(x, y-.49, z+.38, 1.122, .16, .28, shadow)
            if j%2 == 0:
                m.box(x, .29, z, 1.129, y-.99, .53, style.wall)


def _castle(style):
    """The final addition belongs to each fort's leading tower or wall walk."""
    _rampart(style)
    if style == haven:
        # A slate guardhouse over the main gate and the sun standard.
        m.box(2, 4.91, 7, 3.29, 2.27, 1.83, style.wall)
        for x in (1.21, 2, 2.79):
            lancet(x, 5.59, 7.92, .42, 1.19, "915f34")
        for side in (-1, 1):
            m.beam((2, 8.92, 7), (2+side*2.16, 7.14, 7), .24, style.roof, 10.4)
        _banner(style, -3.77, 8.86, 9.32, 2.19, 6.27)
        pennant(-3.77, 14.64, 7, 3.18, "f3e7d4")
    elif style == academy:
        # A rooftop telescope on the open eastern bulwark.
        drum(10.3, 7, 5.13, 1.62, .64, style.trim)
        orbit(10.3, 7.74, 7, 1.62, .41, m.brass, .13)
        with finish("Alloy"):
            m.strip((11.31, 6.82, 7.56), (8.21, 9.64, 5.84), "b47c3f",
                    [(0, .22), (.61, .46), (.85, .47), (.93, .66), (1, .66)], 10)
        for x in (-9.83, 10.3):
            _banner(style, x, 5.03, 9.11, 1.42, 3.86)
    elif style == necropolis:
        # Ribbed belfry above the battlements. A single exposed bell.
        for x in (-10.76, -8.74):
            drum(x, 5.91, 12.59, 2.09, .169, style.foot)
            m.beam((x, 14.48, 5.91), (-9.75, 15.27, 5.91), .31, style.trim)
        m.box(-9.75, 14.43, 5.91, 2.42, .24, .33, style.wall)
        m.strip((-9.75, 13.18, 5.91), (-9.75, 14.45, 5.91), "5d504a",
                [(0, .68), (.23, .47), (.72, .35), (1, .12)], 9)
        _banner(style, -9.75, 11.16, 7.98, 1.84, 6.19)
        for x in (0, 4):
            lantern(x, 4.91, 7, .52, style.light)
    elif style == inferno:
        # Low, glowing vaulted fireboxes under a row of bronze chimney hoods.
        for j in range(4):
            x = -7.29+j*1.78
            h = 8.12-j*.82
            m.box(x, 0, 7.13, 1.72, h, 1.86, style.foot)
            canopy(style, x, 7, h, .91, 1.31)
            m.arch(x, 1.93, 8.08, .73, 9, (style.wall, style.trim), .18)
            lancet(x, .41, 8.07, 1.22, 2.19, style.light)
        _banner(style, -10.3, 10.72, 8.24, 1.48, 5.39)
    elif style == dungeon:
        for j in range(3):
            x = 5.61+1.45*j
            h = 6.45+1.18*j
            drum(x, 7, 0, h, .54, style.wall, 8)
            _needle(x, 7, h, 3.61+j*.61, .67)
            lancet(x, h-2.27, 7.55, .4, 1.95, style.light)
            m.beam((x, h-.64, 7), (x+1.48, h+.39, 7), .27, style.trim)
        _banner(style, -6.89, 10.86, 8.06, 1.12, 4.49)
    elif style == stronghold:
        # Spar-bound hide shelter on the western fighting deck.
        stronghold_skin(-9.16, 6.28, 6.31, 2.43, 1.72, "ad7c55", 14)
        for s in (-1, 1):
            for t in (-1, 1):
                m.rod((-9.16+s*1.84, 4.19, 6.28+t*1.67),
                      (-9.16+s*.97, 7.54, 6.28+t*.84), .13, m.bark, 6)
            m.rod((10.3+s*.74, 6.66, 7), (10.3+s*2.52, 10.28, 7), .128, m.post, 6)
        stronghold_hide(10.3, 8.17, 8.12, 1.41, 4.22, "852f21")
    elif style == sylvan:
        # Twin open walkways around a single tree, hung with pennants.
        for h in (4.11, 6.64):
            drum(-10.3, 6.26, h, .31, 2.21, m.post, 12)
            for i in range(10):
                a, b = tau*i/10, tau*(i+1)/10
                x, z = -10.3+2.06*sin(a), 6.26+2.06*cos(a)
                m.rod((x, h+.2, z), (x, h+1.1, z), .093, m.timber, 5)
                m.rod((x, h+.95, z), (-10.3+2.06*sin(b), h+.95, 6.26+2.06*cos(b)), .066, m.oak, 5)
                m.beam((-10.3+.64*sin(a), h-1.74, 6.26+.64*cos(a)), (x, h, z), .19, m.post)
        _banner(style, -10.3, 6.87, 8.58, 1.46, 4.61)
    elif style == swamp:
        # A guardian skull built into the broken architrave.
        shell(-10.3, 9.79, 3.11, 1.51)
        for s in (-1, 1):
            horn(-10.3+s*1.05, 9.47, 2.42, s, 2.67, bone)
        for j in range(5):
            x = -11.12+j*.41
            drum(x, 3.01, 7.82, 1.46, .08, m.post, 5)
            lantern(x, 7.38, 3.01, .25, style.light)
        _banner(style, 10.3, 8.76, 8.04, 1.27, 4.35)


def _dawnspire():
    """Pale buttressed shrine crowned with a disk of gold and two lengths of ray."""
    for i, r in enumerate((2.61, 2.26, 1.94)):
        drum(0, 0, .224*i, .224, r, haven.foot, 8)
        drum(0, 0, .224*i+.146, .077, r+.04, haven.wall, 8)
    for side in (-1, 1):
        x = side*1.48
        drum(x, 1.68, .21, 1.68, .26, haven.wall, 8)
        lantern(x, 1.88, 1.68, .34, haven.light)
        for j in range(5):
            m.box(x, .21+j*.31, 1.68, .62, .076, .62, haven.trim)
    m.strip((0, .67, 0), (0, 6.44, 0), haven.wall,
            [(0, 1.56), (.28, 1.22), (.39, 1.38), (.92, .53), (1, .73)], 12)
    for y, r in ((.93, 1.59), (1.84, 1.42), (2.91, 1.45), (6.34, .77)):
        drum(0, 0, y, .152, r, haven.trim, 12)
    for i in range(8):
        a = i*tau/8
        x, z = sin(a), cos(a)
        taper((1.56*x, .68, 1.56*z), (.81*x, 4.65, .81*z), .284, .166, haven.trim, 6)
        drum(.81*x, .81*z, 4.49, .212, .254, haven.foot)
        taper((.81*x, 4.69, .81*z), (.81*x, 5.94, .81*z), .25, .026, haven.roof)
        if i%2 == 0:
            m.rod((1.29*x, 3.04, 1.29*z), (.62*x, 6.52, .62*z), .092, m.brass)
    with finish("Alloy"):
        orbit(0, 8.44, 0, 2.04, 0, "a97332", .136)
        orbit(0, 8.44, 0, 1.87, 0, "f6d881", .063)
        sunburst(0, 8.44, 0, .782, 2.661, .295, .02, 8)
        for i in range(8):
            a = (i+.5)*tau/8
            taper((.56*sin(a), 8.44+.56*cos(a), 0),
                  (1.64*sin(a), 8.44+1.64*cos(a), 0), .162, .011, "f9be54")
        m.rod((0, 8.44, -.29), (0, 8.44, .29), 1.026, m.brass, 16)
    with finish("Glow"):
        m.strip((0, 8.44, -.53), (0, 8.44, .53), "ffce6c",
                [(0, .26), (.19, .835), (.81, .835), (1, .26)], 16)


def _orrery():
    """A two-storey astronomical clock with an hourglass on the celestial axis."""
    # Bronze hour markers set into the marble foot of the clock.
    for i, r in enumerate((2.51, 2.23, 1.96)):
        drum(0, 0, i*.224, .224, r, academy.wall, 16)
        drum(0, 0, i*.224+.16, .055, r+.026, m.brass, 16)
    for i in range(24):
        a = tau*i/24
        u, v = sin(a), cos(a)
        m.beam((1.85*u, .61, 1.85*v), (2.51*u, .17, 2.51*v), .17 if i%3 == 0 else .058, m.brass)
    for y, r, h, color in ((.67, 1.72, .29, academy.trim), (.96, 1.44, 2.54, academy.foot),
                           (3.5, 1.84, .21, m.brass), (3.71, 2.01, .28, academy.wall),
                           (3.99, 1.91, .21, "f3f5ff"), (4.2, 1.42, .61, academy.roof)):
        drum(0, 0, y, h, r, color, 16)
    for i in range(12):
        a = i*tau/12
        x, z = 1.55*sin(a), 1.55*cos(a)
        m.strip((x, .92, z), (x, 3.64, z), academy.wall,
                [(0, .237), (.23, .153), (.87, .132), (1, .261)], 8)
        with finish("Glow"):
            drum(1.42*sin(a+.26), 1.42*cos(a+.26), 1.54, 1.49, .069, "73caff", 6)
    with finish("Alloy"):
        orbit(0, 7.24, 0, 2.49, 0, m.brass, .135)
        for y in (4.71, 8.86):
            drum(0, 0, y, .967, .133, m.brass, 8)
            drum(0, 0, y+.447, .171, .29, academy.roof, 10)
        for i in range(24):
            a = i*tau/24
            taper((2.21*sin(a), 7.24+2.21*cos(a), 0), (2.63*sin(a), 7.24+2.63*cos(a), 0),
                  .094, .061, "efcd7e", 5)
        for h in (5.66, 8.72):
            drum(0, 0, h, .14, 1.08, m.brass, 12)
        for side in (-1, 1):
            drum(side*.94, 0, 5.76, 2.99, .083, "edbc63", 6)
            m.rod((0, 7.24, 0), (2.49*side, 7.24, 0), .071, m.brass)
            m.rod((1.93*side, 7.24, 0), (1.93*side, 7.24, -.82*side), .065, m.brass)
            m.stone(1.93*side, 6.92, -.82*side, .393, .733, academy.roof, 1, 10)
        for i in range(2):
            tilt = (1.21, -1.32)[i]
            orbit(0, 7.24, 0, 1.94, tilt, "b67938", .066)
            a = i*3.22+1.09
            m.stone(1.94*cos(a), 6.89+1.94*sin(a)*cos(tilt), 1.94*sin(a)*sin(tilt),
                    .421, .804, academy.roof if i else "c59e5f", 1, 12)
    with finish("Glow"):
        m.strip((0, 5.77, 0), (0, 8.72, 0), "77beff",
                [(0, .732), (.21, .684), (.48, .09), (.52, .09), (.83, .67), (1, .732)], 12)


def _lantern():
    """A violet beacon hanging between two long, hooked crags."""
    m.strip((0, 0, 0), (0, .68, 0), dungeon.foot,
            [(0, 2.57), (.5, 2.32), (1, 2.01)], 9, rough=.066)
    for i in range(11):
        a = i*tau/11
        u, v = sin(a), cos(a)
        h = rand(.87, 2.96)*(1-.42*v)
        taper((2.08*u, .14, 2.08*v), (2.55*u, h, 2.55*v), .52, .026, dungeon.wall, 5)
        with finish("Glow"):
            taper((2.31*u, .23, 2.31*v), (2.68*u, h*.71, 2.68*v), .147, .017, dungeon.light, 5)
    for s in (-1, 1):
        path = [(1.13, .57, .81), (1.74, 3.5, .61), (2.11, 6.74, .41),
                (1.91, 8.44, .327), (1.29, 9.81, .229), (0, 10.79, .098)]
        for (x, y, r), (u, v, w) in zip(path, path[1:]):
            taper((s*x, y, 0), (s*u, v, 0), r, w, dungeon.wall, 8)
            m.beam((s*x, y, .89*r), (s*u, v, .89*w), .127, dungeon.trim)
        taper((s*1.892, 3.38, 0), (s*2.589, 7.36, 0), .332, .011, dungeon.foot, 6)
    with finish("Alloy"):
        drum(0, 0, 8.53, 2.21, .089, dungeon.trim, 6)
        for y in (8.64, 9.1, 9.56, 10.02):
            drum(0, 0, y, .141, .197, dungeon.foot, 8)
        for y, r0, r1 in ((7.82, 1.28, .184), (3.72, .109, 1.293)):
            taper((0, y, 0), (0, y+.89, 0), r0, r1, dungeon.foot, 10)
        for y in (4.51, 7.78):
            drum(0, 0, y, .206, 1.374, dungeon.trim)
        for i in range(8):
            a = (i+.5)*tau/8
            x, z = 1.128*sin(a), 1.128*cos(a)
            drum(x, z, 4.62, 3.31, .088, dungeon.foot, 6)
            taper((x, 7.93, z), (x, 8.93, z), .14, .011, dungeon.trim)
            taper((x, 4.51, z), (x, 3.33, z), .16, .014, dungeon.trim)
            for d in (-1, 1):
                b = a+d*tau/16
                m.beam((x, 6.83, z), (1.18*sin(b), 7.82, 1.18*cos(b)), .092, dungeon.trim)
    with finish("Glow"):
        m.strip((0, 4.68, 0), (0, 7.79, 0), dungeon.light,
                [(0, .153), (.37, .82), (.7, .497), (1, .071)], 7)
    for i in range(10):
        a = i*tau/10
        m.rubble(1.14*sin(a), .6, 1.14*cos(a), .54, rand(1.23, 2.91), dungeon.foot)


def _pyre():
    """An iron fire-basket slung between three riveted gallows."""
    drum(0, 0, 0, .69, 2.61, inferno.foot, 8)
    for i in range(16):
        a = i*tau/16
        u, v = sin(a), cos(a)
        m.beam((1.39*u, .69, 1.39*v), (2.61*u, .69, 2.61*v), .29, inferno.wall)
        m.beam((2.61*u, .69, 2.61*v), (2.68*u, .13, 2.68*v), .225, inferno.trim)
    with finish("Glow"):
        drum(0, 0, .37, .117, 2.64, "ba3815", 8)
    for i in range(3):
        a = (i+.5)*tau/3
        x, z = 2.21*sin(a), 2.21*cos(a)
        m.strip((x, 0, z), (x, 8.31, z), inferno.foot,
                [(0, .43), (.16, .49), (.73, .268), (1, .212)], 8)
        for j in range(6):
            drum(x, z, 1.51+j*1.09, .16, .491-j*.036, "a56636", 8)
        m.beam((x, 7.89, z), (.67*x, 7.89, .67*z), .307, "683c31")
        m.beam((x, 6.52, z), (.72*x, 7.82, .72*z), .225, "513b34")
        taper((x, 8.31, z), (x, 9.73, z), .281, .012, inferno.wall, 6)
        # Alternate each link's plane so the chains read in the three-quarter shot.
        with finish("Alloy"):
            for j in range(8):
                y = 5.18+.338*j
                for s in (-1, 1):
                    u, v = (.118*s, 0) if j%2 else (0, .118*s)
                    p = .74*x+u, y, .74*z+v
                    m.rod((.74*x, y-.213, .74*z), p, .052, "a66d42", 4)
                    m.rod(p, (.74*x, y+.213, .74*z), .052, "a66d42", 4)
    with finish("Alloy"):
        m.strip((0, 3.33, 0), (0, 5.11, 0), "602e24", [(0, .19), (.69, 1.49), (1, 1.71)], 14)
        for j in range(14):
            a = j*tau/14
            p = 1.6*sin(a), 5.11, 1.6*cos(a)
            m.beam((0, 3.25, 0), p, .169, "b47337")
            taper(p, (1.45*sin(a), 6.161, 1.45*cos(a)), .161, .049, "996041")
        drum(0, 0, 4.99, .136, 1.79, "a8643d", 14)
    flame(0, 5.11, 0, 1.17)
    with finish("Glow"):
        drum(0, 0, 5.11, .143, 1.54, inferno.light, 14)
        drum(0, 0, .69, .061, 1.27, "e43016", 14)
        # A crosswind bends the tongues apart as they rise through the hooks.
        for i in range(12):
            a = i*tau/12
            x, z = 1.09*sin(a), 1.09*cos(a)
            h = rand(7.08, 10.83)
            limb([(x, 5.14, z, .421), (.9*x-.23, 6.19, .9*z, .364),
                  (.81*x+.33, 6.52+.42*(h-6.52), .68*z, .213),
                  (.71*x+.59, h, .55*z, .017)], pick(("f96528", "ffb233", "dc3917")), 6)
    for i in range(12):
        a = i*tau/12
        m.rubble(1.51*sin(a), .67, 1.51*cos(a), .39, rand(.42, 1.39), inferno.foot)


def _throne():
    """A basalt seat with paired tusks for arms and a great fan of rib bones."""
    for j in range(3):
        m.box(0, j*.224, 0, 5.18-j*.56, .224, 5.22-j*.58, necropolis.foot)
    for side in (-1, 1):
        for j in range(6):
            z = j*.75-1.96
            x = side*2.19
            h = 2.62-.32*j
            drum(x, z, .19, h, .09, m.iron, 6)
            taper((x, h+.16, z), (x, h+.77, z), .17, .01, necropolis.trim, 5)
        m.beam((x, 2.5, -2.02), (x, .9, 1.88), .147, m.iron)
    for j in range(5):
        m.box(0, .67+j*.214, -.029-j*.175, 3.28-.11*j, .217, 3.52-.364*j, necropolis.wall)
    m.box(0, 1.74, -.51, 2.59, 1.11, 2.28, necropolis.foot)
    m.box(0, 2.85, -.51, 2.83, .271, 2.49, necropolis.trim)
    for i in range(-4, 5):
        x = i*.294
        h = 7.98-.48*i*i/4
        m.box(x, 3, -1.481, .284, h-3, .51, necropolis.foot)
        taper((x, h, -1.49), (1.63*x, h+2.71, -1.73), .209, .022, bone)
        with finish("Glow"):
            m.box(x, h-1.56, -1.21, .052, 1.49, .053, necropolis.light)
    for s in (-1, 1):
        for j in range(7):
            h = 3.23+.664*j
            limb([(s*.86, h, -1.51, .159), (s*1.71, h+.67, -1.19, .171),
                  (s*2.03, h+1.168, -.76, .13), (s*2.26, h+2.04, .08, .036)], bone)
        for j in range(4):
            z = .59-.49*j
            drum(s*1.18, z, 1.59, 2.63, .148, necropolis.wall)
            drum(s*1.18, z, 3.61, .243, .188, necropolis.trim)
        m.rod((s*1.18, 4.24, -1.29), (s*1.18, 4.24, .81), .221, bone)
        horn(s*1.18, 4.26, .63, s, 1.39, bone)
        lantern(s*1.18, 4.19, .951, .261, necropolis.light)
        m.beam((s*1.11, 5.21, -1.15), (0, 6.76, -1.09), .157, "969299")
    orbit(0, 5.18, -1.083, .78, 0, bone, .092)
    lantern(0, 4.79, -1.08, .383, necropolis.light)


def _heartwood():
    """A divided trunk encloses a luminous amber heart under short folded sprays."""
    m.strip((0, 0, 0), (.1, .91, 0), "48553c",
            [(0, 2.41), (.52, 2.23), (1, 1.33)], 14, rough=.124)
    for i in range(10):
        a = i*tau/10
        u, v = cos(a), sin(a)
        limb([(2.61*u, .08, 2.61*v, .06), (2.29*u, .59, 2.29*v, .22),
              (1.51*u, .91, 1.51*v, .31)], m.post)
        limb([(u*1.81, .611, v*1.81, .36), (u*.65, 1.41, v*.65, .36),
              (u*.45, 2.96, v*.45, .29), (u*.82, 4.36, v*.81, .11)], m.post)
        tuft(1.54*u, .69, 1.54*v, .71, yew, 4)
    for s in (-1, 1):
        limb([(0, 2.51, 0, .57), (.44*s, 3.67, 0, .53), (1.51*s, 5.69, 0, .53),
              (1.41*s, 6.87, .12, .43), (.84*s, 7.76, 0, .41),
              (.18*s, 8.87, -.15, .29), (.57*s, 10.11, 0, .132)], "695341", 9)
        for j in range(6):
            y = 6.53+.591*j
            a = j*1.36+s*.619
            p = (s*(1.39+.36*cos(a)), y+rand(.704, 1.12), 1.34*sin(a))
            u = s*max(.35, 1.63-.36*j)
            limb([(u, y, 0, .196), (u+.39*s, y+.52, .33*p[2], .17), (*p, .126),
                  (.76*p[0], y+1.37, 1.13*p[2], .049)], m.timber)
            m.stone(*p, .637, .77, "445c3b")
            for i in range(6):
                spray(p, i*tau/6+a, .756, rand(-.71, .72), yew)
    with finish("Glow"):
        m.strip((0, 4.29, .137), (0, 7.82, .137), "fbad3e",
                [(0, .096), (.37, .834), (.69, .52), (1, .061)], 10)
    for j in range(7):
        a = tau*j/7
        limb([(0, 3.48, 0, .13), (1.11*sin(a), 5.14, 1.11*cos(a), .081),
              (.83*sin(a+.54), 6.87, .83*cos(a+.54), .059), (0, 8.17, 0, .061)], sylvan.trim)


def _mire():
    """Mother Mire. A luminous egg cupped by weathered shell and guardians' tusks."""
    drum(0, 0, 0, .68, 1.79, swamp.foot, 10)
    for i in range(13):
        a = i*tau/13
        x, z = 2.06*sin(a), 2.06*cos(a)
        m.rubble(x, 0, z, .69, rand(.42, 1.29), pick((swamp.wall, "575f42")))
        if i%3 == 0:
            lantern(x, .49, z, .37, swamp.light)
    m.strip((0, .65, 0), (0, 5.03, 0), swamp.wall,
            [(0, 1.62), (.31, 1.13), (.61, .83), (.92, 1.38), (1, 1.59)], 12)
    for i in range(8):
        a = i*tau/8
        x, z = 1.54*sin(a), 1.54*cos(a)
        taper((x, .66, z), (.62*x, 4.46, .62*z), .258, .16, swamp.trim, 7)
        tuft(x, .68, z, .74, yew, 5)
        x, z = .89*x, .89*z
        y = 5.1+1.48*(1-cos(a))
        limb([(x*.8, 4.18, z*.8, .314), (x*1.27, 5.36, z*1.27, .222),
              (x*1.21, y+.76, z*1.21, .136), (x*.92, y+1.36, z*.92, .022)], bone)
        m.stone(x, 4.66, z, .31, .71, "58715b")
    for s in (-1, 1):
        shell(s*.78, 2.52, 1.19, .671)
        horn(s*1.62, 4.64, -.21, s, 2.42, bone)
    with finish("Glow"):
        m.strip((0, 4.96, 0), (0, 9.21, 0), "56e9d8",
                [(0, .39), (.2, 1.15), (.45, 1.31), (.72, 1.03), (.94, .46), (1, .137)], 13)
    for i in range(12):
        a = i*tau/12
        u, v = sin(a), cos(a)
        limb([(u*1.49, 4.46, v*1.49, .14), (u*1.58, 5.64, v*1.58, .133),
              (u*1.38, 6.79+.43*(i%2), v*1.38, .039)], "ba9c59", 5)


def _khan():
    """The Khan's gilded death mask and helmet, raised above a stand of spears."""
    with finish("Timber"):
        for side in (-1, 1):
            m.rod((side*1.44, .175, -2.42), (side*1.44, .175, 2.42), .179, m.bark, 7)
        for j in range(11):
            z = (j-5)*.443
            m.rod((-rand(2.35, 2.64), .51, z), (rand(2.22, 2.66), .51, z), .231, pick((m.bark, m.post)), 7)
    for i in range(10):
        a = tau*i/10
        x, z = 1.33*sin(a), 1.33*cos(a)
        m.rod((x, .59, z), (.47*x, 5.39, .47*z), .23, pick((m.bark, m.post)), 7)
        if i in (0, 1, 9):
            continue
        y = 7.81-1.31*cos(a)
        m.rod((x, .59, z), (1.47*x, y, 1.47*z), .094, m.wood, 6)
        taper((1.47*x, y, 1.47*z), (1.6*x, y+1.09, 1.6*z), .172, .021, m.iron, 5)
    for y, r in ((1.24, 1.55), (3.73, 1.12), (4.61, 1.13)):
        drum(0, 0, y, .179, r, m.iron, 10)
    stronghold_hide(0, 4.57, 1.139, 1.92, 2.81, "912f1f")
    m.strip((0, 4.64, .5), (0, 8.17, -.22), bone,
            [(0, .51), (.26, .84), (.48, 1.42), (.82, 1.54), (1, 1.17)], 14, aspect=.91)
    for s in (-1, 1):
        def socket(i, r, depth):
            u, v = r*cos(tau*i/12), r*sin(tau*i/12)
            return s*(.608+u), 6.36+.81*v+.23*u, depth-.33*u-.29*v

        rim = ((.581, 1.245), (.487, 1.591), (.366, 1.392))
        for j in range(12):
            for k, colour in enumerate((bone, "97754e")):
                m.face([socket(j, *rim[k]), socket(j+1, *rim[k]),
                        socket(j+1, *rim[k+1]), socket(j, *rim[k+1])][::s], colour)
            m.face([socket(j, *rim[2]), socket(j+1, *rim[2]), socket(0, 0, 1.385)][::s], shadow)
        m.beam((s*.18, 6.73, 1.56), (s*1.27, 6.98, 1.19), .223, bone)
        taper((s*.096, 5.63, 1.49), (s*.22, 6.24, 1.44), .141, .027, shadow, 5)
        for i in range(4):
            x = s*(.091+.187*i)
            taper((x, 5.24, 1.26), (x, 4.79+.091*i, 1.37), .107, .066, bone, 6)
        limb([(s*1.16, 7.49, 0, .379), (s*2.03, 7.81, .17, .313),
              (s*2.36, 8.59, .31, .213), (s*2.14, 9.89, .09, .044)], bone, 9)
    with finish("Alloy"):
        m.strip((0, 7.04, -.11), (0, 9.72, -.11), "785236",
                [(0, 1.63), (.35, 1.53), (.64, 1.01), (.78, .36), (1, .034)], 14)
        drum(0, -.11, 7.03, .239, 1.71, m.brass, 14)
        for j in range(14):
            a = tau*j/14
            x, z = sin(a), cos(a)
            m.rod((1.63*x, 7.03, 1.63*z-.11), (1.54*x, 7.98, 1.54*z-.11), .069, m.brass, 5)
            m.rod((1.54*x, 7.98, 1.54*z-.11), (1.04*x, 8.76, 1.04*z-.11), .054, m.brass, 5)
            m.rod((1.04*x, 8.76, 1.04*z-.11), (.36*x, 9.13, .36*z-.11), .054, m.brass, 5)


_GRAILS = {haven: _dawnspire, academy: _orrery, necropolis: _throne, inferno: _pyre,
           dungeon: _lantern, stronghold: _khan, sylvan: _heartwood, swamp: _mire}


def draw(town, plot, level):
    style = STYLES[town]
    if plot == "fort" and level in (2, 3):
        fort(town, level)
        _citadel(style)
        if level == 3:
            _castle(style)
    elif plot == "grail" and level == 1:
        _GRAILS[style]()
        monument(style)
    else:
        raise ValueError(f"Unknown citadel or monument: {town}/{plot}_{level}")
