"""Visitable places of learning, trials and astronomy, plus the two-cell prison."""
from math import cos, sin, tau

import site_groves as grove
from site_art import (
    arch, bark, beam, box, brass, coal, face, finish, iron, m, oak, pick, post,
    rand, rod, stone, strip, timber, wood,
)
from site_arenas import stadium
from site_prison import prison
from site_school_fronts import (annex, cloister, dream_seat, gatehouse, garden_steps,
                                instrument, quintain)
from site_village import bone, clay, crow, door, hall, lime, spire


def ring(x, y, z, r, h, pigment, n=12):
    rod((x, y, z), (x, y+h, z), r, pigment, n)


def bead(x, y, z, r, tint):
    strip((x, y-r, z), (x, y+r, z), tint,
          [(0, .304*r), (.254, .856*r), (.577, r), (.862, .67*r), (1, .279*r)], 8)


def hoop(at, r, tint=brass, n=16):
    for i in range(n):
        rod(at(i*tau/n), at((i+1)*tau/n), r, tint, 5)


def book(x, y, z, r):
    # Leather covers, raised leaves and a bookmark over a central binding.
    for s in (-1, 1):
        for h, length, col in ((0, 1, "7b4034"), (.151, .918, bone)):
            beam((x, y+h*r, z), (x+length*s*r, y+(.273+h)*r, z), .166*r, col, 7.72)
        for i in range(4):
            beam((x+.167*r*s, y+.315*r, z+(.318-.188*i)*r),
                 (x+.759*r*s, y+.474*r, z+(.318-.188*i)*r), .037*r, "9e7959")
    box(x, y+.166*r, z+.302*r, .106*r, .136*r, 1.174*r, clay[1])


def footing(x, z, radius, count=12):
    """Broken stone and damp soil around a foundation, irregular at ground level."""
    with finish("Earth"):
        strip((x, 0, z), (x, .068, z), "625143", [(0, radius), (1, radius*.91)],
              11, rough=.064)
    for i in range(count):
        a = i*2.4
        u, v = x+.87*radius*cos(a), z+.87*radius*sin(a)
        r = rand(.13, .25)*radius
        stone(u, .018, v, r, rand(.9, 1.8)*r, pick(m.granite), n=6)
        with finish("Earth"):
            stone(u-.048, .014, v+.032, r*.88, r, pick(m.moss), n=5)


def library():
    from site_architecture import lancet
    from site_gothic import creeper

    slate = ("384355", "53627a", "475565", "394859")
    hall(.143, -.489, 2.134, .639, 1.026, .433, slate, "a69b88", bays=3)
    # A corbelled gallery of lancet windows above the older, battered drum.
    x, z = -.927, -.402
    footing(x, z, .428)
    strip((x, 0, z), (x, 1.457, z), "908677",
          [(0, .397), (.186, .353), (.58, .353), (.667, .422), (.71, .416),
           (.732, .342), (1, .342)], 12, tau/24)
    for y, r in ((.119, .397), (.819, .377), (.963, .418), (1.425, .398)):
        ring(x, y, z, r, .061, pick(m.limestone))
    for i in range(12):
        a = i*tau/12
        u, v = sin(a+tau/24), cos(a+tau/24)
        beam((x+.341*u, .638, z+.341*v), (x+.392*u, .958, z+.392*v), .086, pick(m.granite))
        strip((x+.365*u, 1.002, z+.365*v), (x+.365*u, 1.465, z+.365*v),
              pick(m.limestone), [(0, .056), (.21, .03), (.8, .03), (1, .061)], 6)
        lancet(x+.334*sin(a), 1.035, z+.334*cos(a), .142, .376, "e3af67", a)
    spire(x, z, .447, 1.456, .672, slate)
    creeper(x-.102, .831, z+.351, .511)
    gatehouse(.007, slate, library=True)
    annex(slate)
    # A brass-bound cabinet with a gilt folio spread across its sloping desk.
    footing(x, .419, .392)
    box(x, .091, .418, .691, .454, .431, bark)
    for i in range(9):
        u = x+.069*(i-4)
        h = rand(.253, .356)
        with finish("Timber"):
            box(u, .154, .642, .064, h, .066, pick(("3b584e", "794d3a", "67313a", "654736")))
        for dy in (.071, h-.049):
            box(u, .148+dy, .672, .059, .019, .016, brass)
    for s in (-1, 1):
        box(x+.342*s, .061, .632, .076, .497, .112, post)
        box(x+.342*s, .104, .632, .087, .069, .124, iron)
    box(x, .053, .415, .784, .097, .568, wood)
    box(x, .52, .413, .802, .084, .548, wood)
    book(x, .607, .412, .395)
    for s in (-1, 1):
        ring(x+.34*s, .591, .184, .045, .12, brass, 6)
        with finish("Glow"):
            strip((x+.34*s, .707, .184), (x+.34*s-.023, .811, .184), "ffb954",
                  [(0, .018), (.36, .032), (1, .003)], 6)


def watch_drum(x, z, h, palette, glass):
    """Battered plinth, broken-bond stone, slit windows and a corbelled wall walk."""
    from site_architecture import lancet
    from site_gothic import creeper

    def pt(a, radius, y):
        return x+radius*sin(a), y, z+radius*cos(a)
    ring(x, 0, z, .366, h, "494347")
    courses = round(h/.142)
    for j in range(courses):
        y = (j+.5)*h/courses
        for i in range(12):
            a = (i+.5*(j%2))*tau/12
            r = rand(.356, .364)
            beam(pt(a, r, y), pt(a+.513, r, y), .092, pick(palette), (h/courses-.006)/.092)
    for j in range(8):
        a = (j+.5)*tau/8
        beam(pt(a, .463, .037), pt(a, .376, h*.59), .112, pick(palette))
        beam(pt(a, .385, h-.237), pt(a, .461, h-.074), .097, pick(palette))
        a -= tau/16
        cx, y, cz = pt(a, .412, h-.509)
        lancet(cx, y, cz, .115, .311, glass, a)
        for s in (-1, 1):
            beam(pt(a+s*.142, .417, y+.218), pt(a, .417, y+.321), .034, pick(palette))
        beam(pt(a-.179, .421, y), pt(a+.179, .421, y), .052, pick(palette))
    for y, r, d in ((.013, .467, .153), (h-.578, .417, .063), (h-.12, .44, .072),
                    (h-.059, .475, .083)):
        ring(x, y, z, r, d, pick(palette), 16)
    creeper(x-.158, h-.547, z+.397, (h-.56)*.84)
    with finish("Earth"):
        for cz, r in ((z, .495), (.457, .394)):
            strip((x, 0, cz), (x, .062, cz), "685642", [(0, r), (1, r*.86)], 10, rough=.032)
            for i in range(12):
                a = i*tau/12
                stone(x+.892*r*cos(a), .016, cz+.89*r*sin(a), rand(.054, .095),
                      rand(.054, .122), pick(m.moss), n=5)


def marletto():
    tiles = ("76382d", "874535", "8b4e39", "6e392f")
    hall(.362, -.489, .958, .629, .683, .217, tiles, "918171", 1)
    x, z = -.405, -.361
    watch_drum(x, z, 1.382, m.granite, "ffbd64")
    # Stagger the overlapping courses on the guardhouse's conical roof.
    ring(x, 1.39, z, .47, .061, bark)
    for j in range(6):
        for i in range(16):
            def tile(t, v):
                a = (i+t+.5*(j%2))*tau/16
                r = .526*(1-(j+v)/6.43)**1.17
                return x+r*cos(a), 1.436+(j+v)*.093, z+r*sin(a)
            c = pick(tiles)
            face([tile(0, 0), tile(0, 1.21), tile(1, 1.21), tile(1, 0)], c)
            beam(tile(0, 0), tile(1, 0), .025, c)
    rod((x, 1.95, z), (x, 2.243, z), .019, iron)
    bead(x, 2.237, z, .035, brass)
    for i in range(6):
        def flag(j, d):
            return x+j*.066, 2.232-.185*d-.01*j+.077*(j/6)**3*d, z+.049*sin(1.37*j)
        panel = [flag(i, 0), flag(i, 1), flag(i+1, 1), flag(i+1, 0)]
        for side in (panel, panel[::-1]):
            face(side, "ad7c38" if i == 1 else "89352b")
    # A rimmed, convex heater shield leans against an oak trestle.
    for s in (-1, 1):
        beam((x+.235*s, .014, .762), (x+.154*s, .719, .461), .065, post)
        beam((x+.234*s, .015, .271), (x+.154*s, .719, .461), .065, oak)
        def panel(u, v):
            return x+s*.293*u, .163+.562*v, .818-.271*v-.121*u*u
        for i in range(5):
            u, v = i/5, (i+1)/5
            a, b = .548*u**1.51, .548*v**1.51
            board = [panel(u, a), panel(v, b), panel(v, 1), panel(u, 1)][::s]
            face(board, "c89b5b" if i == 0 else "8c2f24")
            face(board[::-1], bark)
            beam(panel(u, a), panel(v, b), .032, brass)
            beam(panel(u, 1), panel(v, 1), .035, brass)
        beam(panel(1, .548), panel(1, 1), .032, brass)
        beam(panel(0, .64), panel(.55, .64), .056, brass)
    bead(x, .522, .664, .079, brass)
    gatehouse(.464, tiles)


def training_grounds():
    # Mud worn bare beneath the targets, planked retaining fence and a rack of spears.
    for u, v, r in ((-.36, -.42, .441), (.46, -.422, .411), (-.446, .404, .414)):
        footing(u, v, r, 8)
    for i in range(13):
        x = -.777+i*.128
        h = rand(.391, .726)
        strip((x, .045, -.878), (x+rand(-.034, .034), h, -.878),
              pick((bark, post, wood)), [(0, .084), (.79, .079), (1, .014)], 5, rough=.049)
    for i in range(4):
        box(-.828, .044, -.591+.348*i, .139, .329, .329, pick(m.granite), .038)
    for s in (-1, 1):
        for i in range(5):
            a = -.838+.417*i
            x, z = (a, -.835) if s == -1 else (-.826, a)
            strip((x, 0, z), (x, .47, z), post, [(0, .071), (.824, .061), (1, .014)], 5)
        # Crossed practice swords on a timber rack.
        x = -.418+s*.174
        box(x, 0, .456, .075, .673, .079, wood)
        beam((x, .171, .26), (x, .611, .453), .043, oak)
        box(x, 0, .432, .095, .081, .626, post)
        def blade(t):
            return -.431+(.306-.573*t)*s, .159+.639*t, .524+.036*s-.079*t
        with finish("Alloy"):
            strip(blade(0), blade(.75), "99978f", [(0, .003), (.254, .039), (.99, .057)], 4)
        beam(blade(.74), blade(1), .047, bark)
        bead(*blade(1), .045, brass)
        a, b, c = blade(.744)
        beam((a-.124*s, b-.098, c), (a+.124*s, b+.098, c), .045, iron)
    box(-.422, .477, .421, .648, .094, .066, oak)
    for h in (.131, .321):
        box(0, h, -.819, 1.729, .064, .052, timber)
        box(-.813, h, 0, .058, .066, 1.737, timber)
    for i in range(6):
        x, z = -.661+.088*i, -.657
        h = rand(1.09, 1.324)
        ring(x, 0, z, .022, h, wood, 6)
        strip((x, h-.041, z), (x, h+.152, z), iron, [(0, .027), (.38, .051), (1, .003)], 6)
    box(-.429, .974, -.657, .617, .089, .102, post)
    for u in (-.714, -.144):
        box(u, .051, -.662, .076, 1.051, .094, bark)
    # Straw targets and faded oxblood scoring rings.
    for x, r in [(-.283, .342), (.488, .263)]:
        for s in (-1, 1):
            beam((x+s*.225, .016, -.164), (x-s*.077, .951, -.548), .073, timber)
            beam((x+s*.244, .016, -.746), (x-s*.071, .819, -.48), .074, post)
        for i, c in enumerate((post, timber, "cead77", "813628", "d7bd85", "862f25")):
            d = .027*i
            with finish("Timber"):
                rod((x, .737+d*.527, -.417+d), (x, .761+d*.527, -.381+d), r*(1-.171*i), c, 14)
        for i in range(14):
            a = tau*i/14
            u, v = r*cos(a), r*sin(a)
            beam((x+u, .744+v*.85, -.418-.52*v), (x+.94*u, .787+v*.81, -.343-.52*v),
                 .032, pick((oak, post, timber)))
        for i in range(3):
            a = x+rand(-.139, .149)
            rod((a, .719, -.306), (a+.051, .629, -.056), .012, post, 5)
            rod((a+.04, .647, -.126), (a+.051, .629, -.056), .021, bone, 5)
    footing(.497, .462, .405)
    quintain(.497, .462)



def gazebo():
    from site_gothic import creeper

    # Eight fluted pillars and a verdigris roof. The lower garden gates lead inside.
    x, z = -.381, -.382
    footing(x, z, .487)
    for y, r, c in ((0, .519, "897d72"), (.071, .508, "918778"), (.151, .457, "bfb197")):
        ring(x, y, z, r, .083, c, 8)
    for i in range(8):
        a = i*tau/8
        u, v = x+.369*cos(a), z+.369*sin(a)
        strip((u, .221, v), (u, 1.095, v), pick(m.limestone),
              [(0, .071), (.13, .057), (.722, .041), (.916, .056), (1, .086)], 8)
        for y in (.314, .841):
            ring(u, y, v, .069, .052, brass, 8)
        for s in (-1, 1):
            def half(t):
                angle = a+s*t*t*tau/16
                return x+.369*cos(angle), .808+.268*t, z+.369*sin(angle)
            for j in range(3):
                beam(half(j/3), half((j+1)/3), .063, pick(m.limestone))
    ring(x, 1.056, z, .491, .091, "aba089", 8)
    profile = ((1.123, .526), (1.192, .441), (1.419, .334), (1.613, .142), (1.73, .049))
    for i in range(8):
        a = i*tau/8
        def edge(j, t):
            y, r = profile[j]
            return x+r*cos(t), y, z+r*sin(t)
        with finish("Alloy"):
            for j in range(4):
                b = a+tau/8
                face([edge(j, a), edge(j+1, a), edge(j+1, b), edge(j, b)],
                     pick(("395751", "426865", "487774", "476660")))
                rod(edge(j, a), edge(j+1, a), .016, "927248", 5)
        beam(edge(0, a), edge(0, a+tau/8), .049, "4c5146")
    strip((x, 1.687, z), (x, 1.953, z), brass,
          [(0, .074), (.43, .047), (.53, .063), (1, .005)], 8)
    creeper(x-.033, 1.109, z+.411, .694)
    for s in (-1, 1):
        for i in range(5):
            a = .228+i*.134
            u, v = (a, -.546) if s == -1 else (-.546, a)
            box(u, 0, v, .156, .244, .156, pick(m.granite), .034)
            box(u, .223, v, .164, .071, .164, pick(m.limestone), .031)
            grove.tuft(u, .287, v, rand(.129, .171), count=5)
        u, v = (.739, -.233) if s == -1 else (-.233, .739)
        footing(u, v, .151, 6)
        strip((u, .014, v), (u, .482, v), pick(m.limestone),
              [(0, .139), (.233, .136), (.33, .093), (.88, .082), (1, .144)], 8)
        with finish("Glow"):
            ring(u, .477, v, .077, .175, "d99a51", 6)
        strip((u, .647, v), (u, .822, v), iron, [(0, .125), (.36, .088), (1, .008)], 6)
        for i in range(4):
            a = i*tau/4
            ring(u+.079*cos(a), .475, v+.079*sin(a), .014, .181, iron, 5)
    cloister()


def garden():
    grove.conifer(-.524, -.483, 1.96, .41)
    grove.conifer(-.148, -.615, 1.419, .276)
    grove.conifer(.618, -.69, 1.283, .257)
    for s in (-1, 1):
        x = .46+.307*s
        ring(x, 0, -.284, .093, .725, lime, 8)
        for y in (.106, .666):
            ring(x, y, -.284, .117, .067, brass, 8)
        for i in range(8):
            a = i*tau/8
            ring(x+.084*cos(a), .161, -.284+.084*sin(a), .022, .491, bone, 5)
    arch(.46, .721, -.284, .31, 14, (bone, lime), .096)
    for i in range(11):
        t = i*tau/20
        x, y = .462+.329*cos(t), .714+.33*sin(t)
        grove.tuft(x, y, -.257, .126, count=6)
        stone(x, y+.061, -.202, .047, .09, pick(("f7bf56", "efd571")), n=5)
        if i in (0, 1, 4, 8, 10):
            grove.ivy(x, y, -.195, rand(.209, .579))
    # A gilt lotus opens above the water, in a low mossy stone basin.
    x, z = -.488, .436
    for y, r, c in ((.013, .432, "928264"), (.096, .386, bone), (.168, .328, "316e6a")):
        ring(x, y, z, r, .086, c, 18)
    for i in range(16):
        t = i*tau/16
        stone(x+.375*cos(t), .125, z+.374*sin(t), .095, .163, pick(m.limestone))
        if i % 3:
            grove.tuft(x+.387*cos(t), .179, z+.373*sin(t), .091, count=5)
        strip((x, .252, z), (x+.258*cos(t), .42+(.143 if i%2 else 0), z+.258*sin(t)),
              pick(("d5a246", "f7cf71", "ffe5aa")), [(0, .041), (.53, .082), (1, .007)], 6, aspect=.52)
    bead(x, .451, z, .104, "fff4b1")
    garden_steps()


def knowledge_tree():
    # Roots have grown up through the old arc of stone steps around the lectern.
    grove.elder(-.006, -.397, 2.204, .438)
    for i in range(7):
        a = i*tau/7
        grove.tuft(.261*cos(a), .066, -.466+.291*sin(a), .136)
    x, z = .012, .453
    for y, r, h in ((0, .33, .123), (.119, .205, .279), (.391, .245, .075)):
        ring(x, y, z, r, h, pick(m.limestone), 8)
    ring(x, .345, z, .221, .028, brass, 8)
    book(x, .467, z, .324)
    for i in range(13):
        a = i*tau/18-.515
        x1, z1 = .393*cos(a), z+.393*sin(a)
        stone(x1, .011, z1, .107, rand(.122,.196), pick(m.granite))
        if i not in (4,5,6):
            grove.tuft(x1, .118, z1, rand(.084,.137), count=5)
    for side in (-1, 1):
        with finish("Bark"):
            for i in range(3):
                grove.limb([(0,.51,-.387,.074),(.186*side,.168,-.094,.068),
                            ((.217+.066*i)*side,.142,.186,.056),
                            ((.381-.023*i)*side,.063,.425+.136*i,.022)], pick((wood,oak,bark)), 6)


def learning_stone():
    x, z = -.109, -.225
    footing(x, z, .481)
    # Flaking slabs shelter the dressed face of the inscribed stele.
    strip((x, 0, z), (x-.077, 1.579, z-.084), "575450",
          [(0, .389), (.451, .356), (.859, .398), (1, .221)], 7, .254, .119, .642)
    for s in (-1, 1):
        for i in range(4):
            u, v = x+.315*s, z+.222-.146*i
            strip((u, .046, v), (u-.097, rand(.757, 1.721), v-.112), pick(m.granite),
                  [(0, .143), (.69, .106), (1, .052)], 5, rand(0, 1), .125)
    strip((x, .182, -.009), (x-.092, 1.486, -.103), "484644",
          [(0, .313), (.821, .32), (1, .25)], 4, tau/8, aspect=.44)
    # Bronze pointing follows the face's rake. The dark recess under the glyph
    # separates it from the weathered stone even in direct sun.
    for i in range(3):
        y, u, v = .476+.304*i, x-.021-.022*i, .071-.022*i
        for s in (-1, 1):
            for h in (-.152, .152):
                for d, w, c in ((0, .088, coal), (.034, .054, brass)):
                    beam((u-.073*h, y+h, v+d-.073*h), (u+.141*s, y, v+d), w, c)
    # Leaning tablets and broken paving in an irregular ring around the stele.
    for u, v, h in [(.438, -.285, .982), (.517, .134, .607), (-.541, .163, .702),
                    (-.338, .441, .48), (.306, .465, .392)]:
        strip((u, 0, v), (u-.042, h, v), pick(m.granite),
              [(0, .183), (.755, .136), (1, .094)], 6, rough=.048)
        beam((u-.128, h*.61, v+.111), (u+.046, h*.668, v+.111), .046, brass)
        with finish("Earth"):
            stone(u, .012, v, .224, .129, "57523e", n=7)
            for i in range(3):
                a = tau*i/3
                stone(u+.141*cos(a), .047, v+.137*sin(a), .097, rand(.121, .183), pick(m.moss), n=5)
        grove.tuft(u+.032,.078,v+.133,.139,count=6)
    for i in range(3):
        box(-.028,.018,.193+.155*i,.36-.034*i,.164-.048*i,.17,pick(m.granite),.036)


def dream_teacher():
    x, z = -.374, -.372
    footing(x, z, .517)
    # The ivory and plum dais is open towards the path. Brass weights scallop the valance.
    for y, r, c in ((0, .541, crow[0]), (.101, .489, "8c7046"), (.164, .449, "583944")):
        ring(x, y, z, r, .107, c)
    strip((x, .262, z), (x, .356, z), "a3917c",
          [(0, .32), (.538, .337), (1, .303)], 12, rough=.032)
    for i in range(12):
        a = tau*i/12
        u, v = cos(a), sin(a)
        if i not in (1, 2):
            strip((x+.408*u, .197, z+.408*v), (x+.43*u, .928, z+.43*v), post,
                  [(0, .058), (.334, .034), (.814, .027), (1, .055)], 6)
            ring(x+.411*u, .383, z+.411*v, .05, .06, brass, 6)
        # A double-sided canvas sheet pulled taut along the radial seams.
        def fold(k, j):
            t = a+k*tau/48
            sag = sin(k*tau/8)
            r, y = ((.044, 1.55), (.172, 1.247), (.411, .968), (.51, .884), (.497, .802))[j]
            r -= .026*sag
            return (x+r*cos(t), y-sag*(.086 if j==4 else .022), z+r*sin(t))
        with finish("Timber"):
            for k in range(4):
                for j in range(4):
                    p = [fold(k, j), fold(k+1, j), fold(k+1, j+1), fold(k, j+1)]
                    c = "896844" if j==3 else ("593e54", "493047", "533550", "6a5065")[k]
                    face(p, c)
                    face(p[::-1], c, .66)
        for j in range(4):
            rod(fold(0, j), fold(0, j+1), .015, brass, 5)
        px, py, pz = fold(0, 4)
        strip((px, py-.119, pz), (px, py, pz), brass,
              [(0, .021), (.38, .043), (1, .009)], 6)
    ring(x, 1.484, z, .046, .194, brass)
    with finish("Glow"):
        bead(x, 1.677, z, .12, "be97c2")
    hoop(lambda a: (x+.219*cos(a), 1.683+.182*sin(a), z+.149*sin(a)), .021)
    for u, v in [(.479, -.385), (-.451, .484)]:
        footing(u, v, .303, 9)
        strip((u, .036, v), (u, .365, v), pick(m.granite),
              [(0, .247), (.26, .242), (.398, .136), (.74, .11), (1, .198)], 8)
        ring(u, .33, v, .207, .052, brass)
        for i in range(8):
            a = tau*i/8
            strip((u+.107*cos(a), .334, v+.107*sin(a)), (u+.208*cos(a), .547, v+.208*sin(a)),
                  pick(("664467", "795663", "443245")), [(0, .061), (.524, .087), (1, .007)], 6)
        with finish("Glow"):
            bead(u, .497, v, .109, "baa2d3")
    dream_seat(.397, .405)



def astronomy(astrologer):
    from site_sacred import armillary

    x, z = -.405, -.398
    # Annex faces the road, clear of the main instrument's line of sight.
    hall(.411, -.496, .869, .632, .661, .236, crow if astrologer else m.slate,
         "867e8c" if astrologer else "ada08a", 1)
    if astrologer:
        gatehouse(.461, crow, arcane=True)
    else:
        door(.498, -.146, .168, .301)
        instrument(.464, .439)
    h = 1.24 if astrologer else 1.057
    watch_drum(x, z, h, crow if astrologer else m.limestone, "c1d9ff" if astrologer else "ffc468")
    if astrologer:
        # A great brass orrery and a star chart under its base.
        ring(x, h+.018, z, .411, .075, crow[0])
        ring(x, h+.081, z, .193, .129, brass)
        armillary(x, h+.617, z, .454, False)
        ring(x, 0, .476, .381, .139, "817875")
        ring(x, .123, .476, .348, .083, brass)
        ring(x, .197, .476, .312, .046, crow[0])
        for i in range(8):
            a = tau*i/8
            r = .291 if i%2 == 0 else .19
            strip((x, .239, .476), (x+r*cos(a), .241, .476+r*sin(a)),
                  bone, [(0, .062), (1, .005)], 4)
    else:
        # Standing seams between hammer-formed copper plates.
        profile = [(0, .453), (.156, .443), (.297, .373), (.398, .252), (.459, .124)]
        for i in range(16):
            def plate(j, p):
                y, r = p
                a = j*tau/16
                return x+r*cos(a), h+y, z+r*sin(a)
            with finish("Alloy"):
                patina = pick(("3e7777", "416768", "3c5b62", "41716b"))
                for a, b in zip(profile, profile[1:]):
                    face([plate(i, a), plate(i, b), plate(i+1, b), plate(i+1, a)], patina)
                    beam(plate(i, a), plate(i, b), .021, "827055")
        ring(x, h+.439, z, .136, .068, brass)
        # A banded refractor with a recessed blue lens and a dark rim.
        def tube(t):
            return (x+t*1.078, h+.291+t*.596, z+.097*t)
        with finish("Alloy"):
            strip(tube(0), tube(1), "38575a",
                  [(0, .096), (.371, .107), (.384, .136), (.642, .152), (.682, .183), (1, .188)], 12)
            for t, r in ((.304, .134), (.367, .146), (.679, .199), (.91, .21), (.996, .211)):
                rod(tube(t), tube(t+.048), r, brass, 12)
            rod(tube(1.043), tube(1.062), .171, "28282f", 12)
            rod(tube(1.06), tube(1.066), .152, "48758d", 12)
        # Garden sundial.
        strip((x, 0, .473), (x, .453, .473), "9c9284",
              [(0, .287), (.267, .179), (.791, .139), (1, .317)], 10)
        ring(x, .427, .473, .331, .059, brass)
        ring(x, .483, .473, .295, .039, "c4ba9e", 16)
        for i in range(14):
            a = i*tau/14
            beam((x+.221*cos(a), .529, .473+.221*sin(a)), (x+.29*cos(a), .529, .473+.29*sin(a)), .022, bark)
        beam((x, .519, .563), (x, .743, .321), .041, brass)


MODELS = {
    "training.learning-stone": learning_stone,
    "training.gazebo": gazebo,
    "training.library": library,
    "training.tree-of-knowledge": knowledge_tree,
    "training.arena": lambda: stadium(False),
    "training.colosseum": lambda: stadium(True),
    "training.dream-teacher": dream_teacher,
    "training.training-grounds": training_grounds,
    "training.marletto-tower": marletto,
    "training.garden-of-revelation": garden,
    "observatory": lambda: astronomy(False),
    "astrologers-tower": lambda: astronomy(True),
    "prison": prison,
}
