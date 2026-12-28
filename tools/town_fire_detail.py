"""Frontage craft for the ash foundries and sun-bleached highland camps.

All work is in the host plot's coordinate frame, before the final camp offset.
"""
from math import sin, cos, tau

from site_architecture import bone, drum, shadow, taper
from site_art import finish, m
from town_inferno import BASALT, BRONZE, EDGE, IRON
from town_stronghold import LOGS


def ties(x, y, z, radius, count=3):
    """Tight turns of rawhide with the crossing end tucked under the first turn."""
    for j in range(count):
        drum(x, z, y+j*.049, .042, radius, ("b99260", "896342")[j%2], 8)
    m.rod((x-radius*.7, y, z+radius*.79), (x+radius*.7, y+count*.049, z+radius*.79),
          .031, m.oak, 5)


def fringe(a, b, length, n):
    """Fur strips bound to a weathered timber, with a tooth at each seam."""
    m.rod(a, b, .067, m.bark, 6)
    for i in range(n):
        def at(t, down):
            return tuple(u+(v-u)*(i+t)/n-offset for u, v, offset in zip(a, b, (0, down, 0)))
        h = length*m.rand(.58, 1)
        m.face([at(.02, 0), at(.24, h), at(.81, h*.81), at(.98, 0)], m.pick(("a34c29", "7a3825", "733427")))
        taper(at(.08, 0), at(.12, h*1.17), .047, .012, bone, 5)
        m.rod(at(.53, -.017), at(.53, .079), .05, m.brass, 6)


def skirt(r, h, count, rows):
    """Woven hurdle fence with paired pointed stakes and an open approach."""
    for i in range(2, count-1):
        def point(j, y, shift=0):
            return (r+shift)*sin(tau*j/count), y, (r+shift)*cos(tau*j/count)
        height = h*m.rand(.83, 1.21)
        x, _, z = point(i, 0)
        m.strip((x, 0, z), (x, height, z), m.pick(LOGS),
                [(0, .11), (.75, .094), (.86, .084), (1, .014)], 7)
        ties(x, .54*h, z, .116, 2)
        if i < count-2:
            for j in range(rows):
                y = h*(.19+j*.47/rows)
                shift = .068*(-1)**(i+j)
                m.rod(point(i, y, shift), point(i+1, y, -shift), .049, m.pick(LOGS), 5)


def sunshade(x, z, h, r):
    """Radial battens, pegged hide patches, smoke collar and shadow under the eave."""
    for i in range(14):
        def point(j, t):
            a = tau*j/14
            f = r*(.15+.86*(1-t)**1.39)
            return x+f*cos(a), h+r*.657*t+.028*sin(3*a), z+f*sin(a)
        m.rod(point(i, 0), point(i, .39), .037, m.timber, 5)
        m.rod(point(i, .39), point(i, 1), .032, m.post, 5)
        m.rod(point(i, 0), point(i+1, 0), .052, m.bark, 6)
        m.rod(point(i, .39), point(i+1, .39), .037, m.oak, 5)
        m.rod(point(i, .97), point(i+1, .97), .047, m.bark, 6)
        for t in (0, .39):
            u, v, w = point(i, t)
            drum(u, w, v-.024, .077, .061, m.brass, 6)


def camp(line, up):
    if line == "goblin":
        sunshade(-.61, -.72, 1.7, 1.58)
        sunshade(1.05, -.93, 1.22, 1.06)
        if up:
            sunshade(1.46, 1.77, 1.19, .77)
    else:
        for s in (-1, 1):
            for i in range(6):
                t = i*.2
                x = s*(1.97*t-.18*sin(3.14*t))
                y = 2.74-2.49*t
                for j in range(6):
                    def peg(k):
                        return x, y-.14*sin(3.14*k/6), -1.87+2.39*k/6
                    m.rod(peg(j), peg(j+1), .032, m.oak, 5)
            fringe((s*.24, 2.57, .56), (s*1.82, .48, .56), .29, 11)
    skirt(2.46, .71, (25 if line == "orc" else 24) if not up else (24 if line == "orc" else 20), 4)
    if not up and line == "goblin":
        for s in (-1, 1):
            x, z = s*1.52, 1.49
            for i in range(4):
                drum(x+.21*i*s, z-.12*i, .117, 1.31-.16*i, .09, m.post)
                ties(x+.21*i*s, 1.23-.16*i, z-.12*i, .102)
            fringe((x, 1.31, z), (x+.63*s, .83, z-.36), .29, 5)
    if up or line == "goblin":
        for s in (-1, 1):
            for j in range(8 if line == "orc" else 5):
                x = s*(1.3+.14*j)
                z = -1.74+.23*j
                h = 2.11-.12*j
                m.rod((x, .11, z), (x, h, z), .062, m.post, 6)
                ties(x, h-.21, z, .071)
                taper((x, h, z), (x-.091*s, h+.39, z), .11, .01, m.iron, 7)


def eyrie(line, up):
    roc = line == "roc"
    r, h = (2.52, 9.13) if roc else (1.53, 3.17)
    for j in range(12):
        def at(k, f, height):
            return f*r*sin(k*tau/12), height, f*r*cos(k*tau/12)
        fringe(at(j, 1, h-.07), at(j+1, 1, h-.07), .81 if roc else .45, 4)
        for i in range(5):
            y = h+.09+i*.148
            m.rod(at(j, .98, y), at(j+1, .98, y+.14), .069, m.pick(LOGS), 6)
        m.rod(at(j, .98, h-.12), at(j, 1.01, h+.79), .078, m.bark, 6)
        x, y, z = at(j, .99, h+.32)
        ties(x, y, z, .09)
    for j in range(8):
        a = tau*j/8
        for f in (.45, .71):
            d = r*(.94-.26*f/1.06)
            ties(d*sin(a), h*f, d*cos(a), .171)
    if roc:
        for j in range(26):
            for side in (-1, 1):
                ties(side*.44, h*j/26, r*(1.19-.22*j/26), .091, 2)
        for i in range(3):
            y = h*(i+1)/4
            for s in (-1, 1):
                m.rod((s*1.76, y+.78, 2.62), (s*1.76, y+.78, 1.52), .052, m.post)
                for j in range(5):
                    drum(s*1.76, 2.5-j*.19, y, .79, .043, m.oak, 6)
    else:
        for s in (-1, 1):
            sunshade(s*1.54, -.39, 1.39, 1.18)
    if up:
        for s in (-1, 1):
            fringe((s*r*.83-.63, h+3.16, -.56), (s*r*.83+.63, h+3.16, -.56), .36, 7)


def quarry(line, up):
    beast = line == "behemoth"
    r = 4.11 if beast else 2.37
    z = .53+r*.36
    for j in range(18):
        def at(i, f):
            a = tau*i/36
            return r*f*cos(a), 1.13+r*f*sin(a), z+.18
        m.rod(at(j, .49), at(j+1, .49), .095, m.bark, 7)
        m.rod(at(j, .57), at(j+1, .57), .071, m.timber, 6)
        m.rod(at(j, .49), at(j, .57), .066, m.oak, 5)
        m.rod(at(j, .53), tuple(a+b for a, b in zip(at(j, .53), (0, 0, .14))), .077, m.iron, 6)
    for s in (-1, 1):
        x = r*.49*s
        for y in (.16, .87):
            ties(x, y, z, .257)
        for j in range(6):
            m.rod((s*(.24+j*.24), .01, z+.35), (s*(.24+j*.24), .01, z+1.12),
                  .102, m.pick(LOGS), 6)
    if not beast:
        for i in range(13):
            a = tau*i/24
            u, v = 1.39*cos(a), 1.13+1.39*sin(a)
            drum(u, z+.25, v-.14, .28, .086, m.iron, 8)
            taper((u, v, z+.24), (u*.94, v-.26, z+.43), .103, .01, bone, 7)
        for s in (-1, 1):
            for i in range(6):
                x = (1.21+.171*i)*s
                y = 2.43-.12*i
                m.rod((x, 0, 1.26), (x, y, 1.26), .086, m.post, 6)
                ties(x, y-.22, 1.26, .098)
    if beast:
        skirt(4.39, 1.14, 44, 6)
    elif line == "ogre":
        for s in (-1, 1):
            for x in (1.61*s, 2.29*s):
                for i in range(12):
                    def at(j, y):
                        return x+.409*sin(tau*j/12), y, 1.52+.409*cos(tau*j/12)
                    m.rod(at(i, .27), at(i+.5, 1.27), .038, m.oak, 6)
                    m.rod(at(i+.5, 1.27), at(i+1, .27), .038, m.oak, 6)
                    m.rod(at(i, 1.46), at(i+1, 1.46), .051, m.bark, 6)
                    m.rod(at(i, .09), at(i+1, .09), .051, m.bark, 6)
        sunshade(0, -.32, 2.97, 2.33)
        fringe((-1.4, 2.95, 1.53), (1.4, 2.95, 1.53), .45, 22)
    else:
        for j in range(11):
            x = (j-5)*.352
            m.rod((x, 2.92, 1.72), (x, 3.8, 1.72), .089, m.bark)
            ties(x, 3.54, 1.72, .112)
        fringe((-1.87, 3.76, 1.72), (1.87, 3.76, 1.72), .41, 12)
        if up:
            skirt(2.69, .75, 22, 4)

def pens(line, up):
    centaur = line == "centaur"
    for j in range(2, 31):
        a = tau*j/32
        ties(2.69*sin(a), .69, 2.69*cos(a), .107, 2)
    if centaur:
        fringe((-1.87, 2.77, .42), (1.87, 2.77, .42), .34, 13)
    else:
        for x in (-1.03, 1.03):
            fringe((x-.62, 1.61, .57), (x+.62, 1.61, .57), .22, 7)
            for i in range(11):
                a = tau*i/20
                m.rod((x+1.02*cos(a), .8+1.045*sin(a), .49),
                      (x+1.02*cos(a), .8+1.045*sin(a), -1.82), .052, m.oak, 6)
    if not centaur:
        for s in (-1, 1):
            for j in range(7):
                x = s*(.33+.233*j)
                z = .593
                h = 1.24+.52*sin(j*tau/12)
                m.rod((x, 0, z), (x, h, z), .066, m.post, 6)
                ties(x, h-.16, z, .079)
                taper((x, h, z), (x, h+.29, z), .092, .014, bone, 6)
    if up:
        skirt(2.57, .82, 18 if centaur else 28, 4)


def forged_post(x, y, z, h, radius):
    """Octagonal cast iron shaft with flared shoe, bronze stops and a chisel point."""
    m.strip((x, y, z), (x, y+h, z), IRON, [
        (0, 1.54*radius), (.13, 1.38*radius), (.24, .93*radius), (.75, .85*radius),
        (.84, 1.29*radius), (.88, 1.29*radius), (1, .012)], 8)
    for t in (.11, .73):
        drum(x, z, y+h*t, .062*h, radius*1.41, BRONZE, 8)


def gallery(x, z, y, r, h, n, opening=0):
    """Fluted drum with hot slits and a continuous pair of straps around its waist."""
    for j in range(opening, n+1-opening if opening else n):
        def at(i, f, height):
            return x+sin(tau*i/n)*r*f, y+height*h, z+cos(tau*i/n)*r*f
        u, _, v = at(j, 1, 0)
        forged_post(u, y, v, h, min(.11, r/n*.74))
        if opening and j == n-opening:
            break
        for t in (.15, .71):
            m.beam(at(j, 1, t), at(j+1, 1, t), .102, BRONZE)
        m.beam(at(j, .98, .44), at(j+1, .98, .44), .28*h, m.pick(BASALT), .44)
        with finish("Glow"):
            m.beam(at(j+.21, 1, .433), at(j+.79, 1, .433), .082*h, "db5926", 1.53)
        m.rod(at(j, 1, .71), at(j, 1+.11/r, .71), .054, EDGE, 6)


def firegrate(x, z, h, r):
    """Scalloped rim, tie bolts and hot coals breaking the molten surface."""
    for j in range(14):
        def at(i):
            return x+sin(tau*i/14)*r, h, z+cos(tau*i/14)*r
        m.rod(at(j), at(j+1), .091, IRON, 8)
        u, _, v=at(j)
        drum(u, v, h-.12, .225, .064, BRONZE, 7)
        drum(u, v, h+.102, .057, .086, EDGE, 6)
        for k in range(2):
            a = (k*14+j)*2.399
            d = r*(.19+.023*(k*14+j))
            m.rubble(x+sin(a)*d, h-.066, z+cos(a)*d, .117, m.rand(.11, .22), m.pick(BASALT))


def pools(line, up):
    if line == "imp":
        for x, z, h in ((-1.24, .81, .83), (1.24, .81, .83), (0, -1.13, 1.5)):
            gallery(x, z, 0, 1.13, h+.22, 10)
            firegrate(x, z, h+.084, .86)
    else:
        gallery(0, -.25, 0, 2.37, 1.46, 18)
        firegrate(0, -.25, 2.4, 1.71)
        if up:
            gallery(0, -.25, 1.36, 2.24, 1.44, 14)


def arcade(x, z, y, w, h, r):
    """Counterforts tied by a toothed chain of voussoirs down the stair."""
    for s in (-1, 1):
        for j in range(5):
            u, v = s*(w-.12*j)+x, z+.283*j
            ht = h*(1-.155*j)
            forged_post(u, y, v, ht, r)
            m.box(u, y, v, r*2.35, ht*.52, .297, m.pick(BASALT))
            if j<4:
                for t in (.29, .66):
                    m.rod((u, y+ht*t, v), (u-.12*s, y+(ht-.155*h)*t, v+.283), .052, BRONZE, 6)
        for j in range(9):
            def at(k, f):
                a = tau*k/36
                return x+s*w*f*cos(a), y+.77*h+w*f*sin(a), z
            m.beam(at(j, 1), at(j+1, 1), .23, m.pick(BASALT), 1.49)
            m.rod(at(j, .89), at(j+1, .89), .046, EDGE, 7)
            m.rod(at(j, 1.1), at(j+1, 1.1), .072, IRON, 7)
            a, b, c = at(j+.5, 1)
            m.rod((a, b, c+.09), (a, b, c+.21), .071, BRONZE, 6)


def furnace(line, up):
    if line != "juggernaut":
        for s in (-1, 1):
            for i in range(6):
                forged_post(s*2.17, .06, .21-.389*i, 1.63 if line=="hell-hound" else 3.19, .114)
    if line == "hell-hound":
        gallery(0, 0, 0, 2.48, .88, 24, 4)
        for x in (-1.32, 0, 1.32):
            for j in range(5):
                m.rod((x-.51+j*.255, 1.77, -1.99), (x-.51+j*.255, 1.77, .46), .051, IRON, 6)
    elif line == "juggernaut":
        arcade(0, .82, 0, 1.28, 3.01, .115)
        for x in (-1.21, 0, 1.21):
            z = -1.03 if x else -1.21
            top = (5.07+.54*x/1.21+(.72 if up else 0)) if x else (7.28 if up else 5.86)
            gallery(x, z, 3.86, .495 if x else .589, top-3.65, 10)
    else:
        arcade(0, .81, 0, 1.27, 2.94, .127)
        for i in range(5):
            z = -.72+i*.238
            y = 4.19-.18*i
            for j in range(11):
                x = (j-5+.23*(i%2))*.385
                m.beam((x, y, z), (x, y-.25, z+.342), .371, m.pick(BASALT), .36)
                m.rod((x, y+.055, z), (x, y-.195, z+.342), .037, BRONZE, 5)


def court(line, up):
    arcade(0, 1.03, 1.06, 1.22, 2.56, .105)
    for s in (-1, 1):
        for j in range(5):
            m.box(s*(1.22-.12*j), 0, 1.03+.283*j, .28, 1.09, .301, m.pick(BASALT))
        for z in (-1.65, .42):
            gallery(1.73*s, z, .06, .752, 1.58, 8)
        for j in range(6):
            u, v = 1.13*s, 2.71-.25*j
            y = .149*j
            m.rod((u, y, v), (u, y+.18, v), .078, EDGE, 7)
            m.rod((u, y+.16, v), (1.49*s, y+.16, v), .056, IRON, 6)


def pit(line, up):
    gallery(0, 0, 0, 2.62, .94, 24)
    if line == "tormentor" and up:
        gallery(0, 0, 1, .97, 2.22, 12)
    for j in range(12):
        t = tau*j/12
        u, v = 1.92*sin(t), 1.92*cos(t)
        m.beam((u, .52, v), (.76*u, .41, .76*v), .227, IRON)
        drum(u, v, .56, .14, .112, BRONZE, 6)


def hall(town, level):
    if town == "stronghold":
        for j in range(9):
            x = (j-4)*1.302
            ties(x, 6.73, 5.82, .169)
            ties(x, 6.04, 5.82, .169)
        for s in (-1, 1):
            fringe((s*1.46, 5.62, 5.96), (s*5.31, 5.62, 5.96), .67, 10)
            if level < 4:
                for j in range(4):
                    x = s*(2.14+j*.91)
                    m.rod((x, .03, 4.11), (x, 5.65, 5.47), .18, m.bark)
                    ties(x, 4.85, 5.28, .21)
                    ties(x, 1.02, 4.36, .21)
    elif level < 4:
        for s in (-1, 1):
            gallery(4.23*s, 1.21, 8.12, 1.02, 2.94, 8 if level == 3 else 10)
    else:
        for s in (-1, 1):
            forged_post(s*2.08, 6.21, 4.41, 1.34, .138)


def dress(line, up):
    if line in ("orc", "goblin"):
        camp(line, up)
    elif line in ("roc", "harpy"):
        eyrie(line, up)
    elif line in ("ogre", "behemoth", "cyclops"):
        quarry(line, up)
    elif line in ("centaur", "wolf-rider"):
        pens(line, up)
    elif line in ("horned-demon", "imp"):
        pools(line, up)
    elif line in ("juggernaut", "hell-charger", "hell-hound"):
        furnace(line, up)
    elif line in ("succubus", "devil"):
        court(line, up)
    else:
        pit(line, up)
