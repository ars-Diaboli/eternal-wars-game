"""Firstborn recruitment sites. The gate faces +Z, offset right on a two-cell frontage.

2560×1440 at 15 m, fit 1.65 or 2.45 × 1.64 m and 1.53–2.47 m high.
Target 6,400 travel triangles at 2 px², cap 12,000 or the lower fitted limit.
Planning allowance 36,000–48,000 for four cells and 54,000–76,500 for six.
"""
from math import cos, sin, tau

from site_architecture import bone, canopy, conflux, drum, orbit, taper, turret, utopia
from site_art import finish, m
from site_lodges import crystal


lime = ("b0a68d", "bfb79f", "8b826f", "a19d86")
granite = ("62616a", "4d535d", "736b62", "48484b", "606668")
jade, brass = "436559", "aa8650"


def terrace(x, stone, wide=False):
    """Broken flight ending in a recessed bronze arch. The visitor stops outside."""
    r = .326 if wide else .246
    m.box(x, 0, .185, r*2+.181, .28, .597, stone[2])
    for i in range(5):
        z = .493+i*.086
        m.box(x, 0, z, 2*r+.152+.026*i, .264-.054*i, .092, m.pick(stone), .024)
    for s in (-1, 1):
        u = x+s*r
        for i in range(3):
            m.box(u, .182+i*.159, .379, .136, .16, .227, m.pick(stone), .037)
        m.box(u, .636, .386, .173, .074, .251, stone[1])
        m.box(u, .601, .121, .119, .108, .541, stone[0])
        m.box(u+.053*s, 0, .548, .125, .371, .161, stone[2], .028)
        m.beam((u+s*.04, .34, .57), (u+s*.098, .094, .818), .103, stone[1])
        with finish("Alloy"):
            for j in range(3):
                a = (j+.5)/3
                v = x+r*s*a
                m.box(v, .256, .292-.036*a, r*.331, .413+r*(1-a*a)**.5, .072, jade)
                for y in (.363, .593):
                    m.box(v, y, .339-.036*a, r*.337, .037, .033, brass)
            drum(u+.051*s, .559, .352, .059, .062, brass, 8)
    m.arch(x, .685, .376, r, 11, stone, .108)
    with finish("Alloy"):
        m.arch(x, .685, .448, r, 9, (jade, brass), .049)
        m.box(x, .623+r, .491, .073, .141, .054, brass)


def apron(stone, small=False):
    """Clumps of lichen in the lee of shattered blocks."""
    for s in (-1, 1):
        for i in range(11):
            if small and s > 0 and i > 5:
                continue
            x = (.748 if small else 1.194) - .12*max(0, i-6)
            z = min(.785, -.632+.221*i)
            m.rubble(s*x, .001, z, m.rand(.093, .141), m.rand(.085, .192), m.pick(stone))
            m.stone(s*x, .013, z+.049, .067, .071, m.pick(("797749", "566343", "847c5d")), n=5)


def colonnade(x, y, z, r, h, count, colour):
    for i in range(count):
        t = i*tau/count
        u, v = x+r*cos(t), z+r*sin(t)
        m.strip((u, y, v), (u, y+h, v), colour,
                [(0, .081), (.141, .083), (.195, .061), (.829, .048), (.891, .084), (1, .086)], 6)


def shrine(light, metal, h, x=-.203, r=.497):
    """Open rotunda with the same ribbed bronze dome as the plateau shrines."""
    z = -.338
    apron(lime, True)
    for i in range(3):
        drum(x, z, .112*i, .125, r+.065-.039*i, lime[2-i], 12)
    colonnade(x, .321, z, r-.11, h-.312, 8, lime[0])
    drum(x, z, h-.043, .089, r+.022, lime[1], 12)
    crystal(x, .322, z, .148, h-.346, 0, light)
    canopy(conflux._replace(roof=metal), x, z, h+.036, r, .434)
    crystal(x, h+.543, z, .105, .351, 0, light)
    terrace(.416, lime)


def wisp():
    """Pierced lantern above an open court dotted with small lights."""
    apron(lime, True)
    x, z = -.275, -.289
    for i in range(3):
        y, r = i*.409, .479-i*.065
        drum(x, z, y, .121, r, lime[i], 10)
        drum(x, z, y+.104, .061, r-.02, jade, 10)
        colonnade(x, y+.154, z, r-.11, .273, 6, lime[0])
        with finish("Glow"):
            m.stone(x, y+.139, z, r*.296, .312, "c4c6a9")
    drum(x, z, 1.222, .108, .351, lime[1], 10)
    with finish("Glow"):
        m.strip((x, 1.329, z), (x, 1.713, z), "b7d0cd",
                [(0, .079), (.39, .186), (.72, .157), (1, .041)], 9)
    for s in (-1, 1):
        taper((x+s*.319, 1.247, z), (x+s*.125, 1.831, z), .073, .016, jade)
    for i in range(4):
        u, v = -.705+.164*i, .238+.134*i
        drum(u, v, 0, .257, .099, lime[2], 7)
        crystal(u, .253, v, .077, .217, -.03, "92bbbd")
    terrace(.416, lime)


def air():
    """A pair of long, wind-stretched streamers over an open-sided shrine."""
    shrine("d4a948", "8a724a", 1.168)
    for u, v, y in ((.644, -.013, 1.535), (-.049, .51, 1.242)):
        drum(u, v, 0, .356, .118, lime[2])
        taper((u, .33, v), (u, y+.076, v), .047, .019, brass)
        for i in range(8):
            def hem(j, d):
                return u-.097*j, y-.018*j-d*(.194-.015*j), v+.073*sin(j*1.082)
            p = [hem(i, 0), hem(i+1, 0), hem(i+1, 1), hem(i, 1)]
            m.face(p, "c39d56")
            m.face(p[::-1], "ad8952")
            m.rod(p[0], p[1], .015, "dfcf99", 4)


def spring(x, z, r, y):
    drum(x, z, 0, y, r, "474b4e", 13)
    drum(x, z, y-.012, .033, .914*r, "427782", 14)
    for i in range(13):
        a = i*tau/13
        m.rubble(x+r*cos(a), y-.048, z+r*sin(a), r*.271, m.rand(.106, .179), m.pick(granite))


def water():
    """Blue ice overhangs the aqueduct spilling into the spring."""
    shrine("60adce", "587984", .951, -.172)
    spring(-.413, .457, .309, .14)
    for u in (-.591, -.343):
        m.box(u, .113, .026, .111, .572, .391, "94abb0")
    m.box(-.467, .548, .106, .276, .054, .438, "518398")
    for i in range(5):
        u = -.564+i*.049
        taper((u, .586, .297), (u, .143, .412), .032, .046, m.pick(("5389a3", "7cabb7")))
    for i in range(11):
        t = tau*i/20
        u, v = -.172+.494*cos(t), -.338+.494*sin(t)
        taper((u, .995, v), (u, m.rand(.486, .841), v), .056, .005, "b3cbd3", 5)
    for i in range(5):
        u = .485+.063*i
        taper((u, .023, -.687), (u+.065, 1.427-.19*i, -.657), .126, .017, "739eaf")


def roots(x, z, y):
    """A wind-bent trunk with spreading roots and low lobed branches."""
    for i in range(7):
        t = tau*i/7
        taper((x, y+.263, z), (x+.265*cos(t), y, z+.25*sin(t)), .067, .016, m.bark)
    taper((x, y, z), (x+.193, y+.901, z-.12), .135, .062, m.bark)
    for i in range(6):
        u, v = x+.15+.197*cos(i), z-.11+.16*sin(i)
        h = y+.847+.165*sin(i*1.431)
        taper((x+.121, y+.586, z-.071), (u, h, v), .06, .016, m.wood)
        for j in range(3):
            m.stone(u+.072*cos(j*2), h-.043, v+.07*sin(j*2), .14, m.rand(.149, .253), m.pick(m.moss))


def earth():
    shrine("90bb55", "4e6446", .898, -.117)
    roots(-.614, .376, .045)
    for i in range(9):
        u, v = .626+.083*cos(i), -.691+.089*i
        m.stone(u, 0, v, .163, 1.372-.115*i, m.pick(lime))
        m.stone(u, 1.148-.115*i, v, .157, .202, m.pick(m.moss))


def fire():
    shrine("e57d2f", "5a4741", 1.031, -.22, .467)
    for i in range(8):
        u, v = -.363-.039*i, .013+.102*i
        for s in (-1, 1):
            m.stone(u+.13*s, 0, v, .112, .451-.041*i, m.pick(("453c3c", "503e39", "534c45")))
        with finish("Glow"):
            m.box(u, 0, v, .139, .366-.041*i, .135, "be471d", .093)
    for i in range(3):
        u, z, h = .497+.118*i, -.579+.208*i, 1.596-.342*i
        taper((u, 0, z), (u, h, z), .161, .099, "4b4142", 7)
        for y in (h-.317, h-.048):
            drum(u, z, y, .054, .15, "70534b", 7)
        drum(u, z, h, .017, .091, m.char, 7)


def thought():
    """Altar of Thought. Suspended stones rise above the two flanking sanctuaries."""
    apron(lime)
    for i in range(4):
        drum(0, -.203, .113*i, .134, .671-i*.054, m.pick(lime), 14)
    colonnade(0, .418, -.203, .473, .931, 9, lime[1])
    drum(0, -.203, 1.303, .093, .613, lime[2], 12)
    drum(0, -.203, 1.38, .072, .591, jade, 12)
    for s in (-1, 1):
        turret(conflux, s*.915, -.366, .313, .796, .324)
        m.arch(.744*s, .389, .164, .237, 9, lime, .108)
        for u in (.502, .984):
            drum(u*s, .164, 0, .419, .096, lime[0], 7)
    with finish("Glow"):
        m.strip((0, 1.531, -.203), (0, 2.179, -.203), "9565ad",
                [(0, .06), (.17, .247), (.47, .328), (.74, .294), (.93, .165), (1, .045)], 12)
    for i in range(13):
        a = i*tau/13
        m.rubble(.671*cos(a), 1.67+.236*cos(a), -.203+.552*sin(a), .085, .173, m.pick(lime))
    terrace(0, lime, True)


def void():
    """Cleft observatory, with a starless aperture between the two scarps."""
    apron(lime)
    for s in (-1, 1):
        for i in range(6):
            x, z = s*(.648+.087*i), -.489+.149*i
            h = 2.362-.251*i
            m.strip((x, 0, z), (x+.122*s, h, z), m.pick(lime),
                    [(0, .26), (.743, .192), (.913, .133), (1, .021)], 6)
            crystal(x-.073*s, h-.407, z+.116, .072, .451, .099*s, "70629c")
        for i in range(4):
            m.box(s*(.611+.156*i), 0, .421, .163, .576-.129*i, .52, lime[i], .051)
        m.arch(s*.916, .478, .357, .213, 7, lime, .124)
        drum(s*1.126, .357, 0, .506, .087, lime[1], 7)
    for i in range(4):
        drum(0, -.203, .149*i, .161, .663-i*.091, m.pick(lime), 14)
    with finish("Alloy"):
        orbit(0, 1.449, -.199, .793, -.947, brass, .062)
        orbit(0, 1.449, -.199, .714, -1.02, jade, .043)
    m.rod((0, 1.403, -.263), (0, 1.461, -.182), .568, "211c35", 24)
    with finish("Glow"):
        orbit(0, 1.46, -.183, .581, -.947, "756196", .026)
    terrace(0, lime, True)


def spur(x, z, r, h, stone=granite):
    """Split granite with a pale lichen cap and a fracture on the lit face."""
    dx = m.rand(-.19, .19)*r
    m.strip((x, 0, z), (x+dx, h, z), m.pick(stone),
            [(0, r), (.55, .914*r), (.887, .764*r), (1, .426*r)], 7, .33, .115)
    for s in (-1, 1):
        m.strip((x+.41*r*s, 0, z+.512*r), (x+.66*r*s+dx, .91*h, z+.42*r),
                m.pick(stone), [(0, .539*r), (.716, .412*r), (1, .165*r)], 5, .3, .128)
    m.rubble(x+dx+.184*r, h-.122*r, z-.042*r, .292*r, .153*r, "8c865e")


def cavern(x, z, y, r, stone=granite):
    """Dark cleft with two courses of voussoirs and an overhanging lip."""
    m.box(x, 0, z-.209, 2.62*r, y+.149, .729, stone[2])
    m.box(x, y, z-.333, 2.282*r, r*1.531, .398, "1c1c22")
    m.box(x, y+.151, z-.073, 1.962*r, .024, .427, "242228")
    for s in (-1, 1):
        for j in range(4):
            m.box(x+s*r, y+j*.179*r, z-.104, .468*r, .185*r, .479, m.pick(stone), .067)
    for i in range(2):
        m.arch(x, y+.692*r, z-.106+i*.169, r*(1.015-.087*i), 13, stone, .347*r-.061*i)
    for i in range(8):
        u = x+(i-3.5)*.303*r
        m.box(u, y+1.481*r, z-.143, .329*r, m.rand(.283, .521)*r, .518, m.pick(stone), .083)
        m.rubble(u, y+.038, z+.151, .191*r, .191, m.pick(stone))


def cliff(heights, stone=granite, flank=4):
    """Stepped skyline, open in front so the terrace can run into the rock."""
    apron(stone)
    terrace(0, stone, True)
    for i, h in enumerate(heights):
        spur((i-2)*.474, -.571, .317, h, stone)
    for s in (-1, 1):
        for i in range(flank):
            spur(s*(1.063-.039*i), -.183+i*.268, .246, heights[2+2*s]*(.78-.152*i), stone)


def rib(x, y, z, reach, h, tint=bone):
    def point(t):
        return x+reach*t*t, y+h*t, z-.123*t
    for i in range(5):
        taper(point(i*.2), point((i+1)*.2), .109-.02*i, .089-.02*i, tint, 7)


def haspid():
    """Warm spring sheltered by a flared, green-bronze hood."""
    cliff((.997, 1.327, 1.673, 1.434, .915))
    cavern(0, -.081, .312, .586)
    for s in (-1, 1):
        spring(.731*s, .392, .267, .237)
        rib(s*.682, .115, -.092, -.489*s, 1.842)
        with finish("Alloy"):
            for i in range(9):
                x, y = (.687+.446*sin(i*.344))*s, .493+.135*i
                m.strip((x, y, -.174), (x-.087*s, y+.227, -.243), m.pick((jade, "526e60", "746041")),
                        [(0, .028), (.54, .173), (1, .191)], 7, aspect=.34)


def dragonyte():
    """Warden's lodge overlooking a double pen. Heavy rails keep the drakes apart."""
    cliff((1.342, 1.547, 1.179, .933, .812), flank=3)
    for s in (-1, 1):
        cavern(s*.477, .062, .226, .342)
        for i in range(4):
            x = s*(.527+.177*i)
            drum(x, .575, 0, .704-.051*i, .073, m.bark, 7)
            drum(x, .575, .623-.051*i, .052, .081, m.iron, 7)
        for h in (.216, .445):
            m.beam((s*.482, h, .569), (s*1.132, h, .569), .079, m.post)
    turret(utopia, -.673, -.293, .354, 1.472, .529)
    m.roof(.437, -.169, 1.276, .89, 1.081, .397, ("4a5353", "656963", "4b5a58"))


def faerie():
    """A tall drilled pinnacle. Violet geodes grow along the fracture."""
    cliff((.773, 1.135, 1.483, 1.677, .947))
    cavern(.381, -.119, .745, .576)
    cavern(-.496, .082, .311, .339)
    for s in (-1, 1):
        for i in range(7):
            x, z = s*(.563+.081*i), .388+.245*cos(i)
            h = .679+.491*sin(.551*i)-s*.303
            m.strip((x, .097, z), (x+.144*s, h, z-.124), m.pick(("654e72", "877095", "594464")),
                    [(0, .139), (.776, .121), (1, .009)], 5)
        rib(.381+s*.58, .38, -.124, -.47*s, 1.787, "a496ac")


def red():
    """Scorched ledge and split chimney, red iron oxide on the basalt."""
    stone = ("554039", "794936", "5a4241", "443b39", "744438")
    cliff((1.509, 1.883, 1.344, 1.593, 1.962), stone)
    cavern(0, -.051, .304, .737, stone)
    for s in (-1, 1):
        for i in range(4):
            x, z = s*(.616+.156*i), .466-.169*i
            h, r = .727+.414*i, .147+.025*i
            m.strip((x, 0, z), (x, h, z), m.pick(stone), [(0, r*1.25), (.77, r), (1, .891*r)], 6)
            drum(x, z, h-.022, .025, r*.684, "242123", 6)
        rib(s*.709, .202, .353, -.441*s, 1.292, "baa78c")


def green():
    """A spring under an overgrown natural bridge."""
    cliff((.847, 1.384, 1.081, 1.462, 1.794), flank=3)
    cavern(.089, -.021, .346, .627)
    roots(-.936, .213, .472)
    roots(.632, -.217, 1.127)
    spring(.768, .403, .267, .221)
    for i in range(13):
        x, y = (i-6)*.117, 1.472-.417*abs(sin((i-6)*.22))
        m.stone(x, y, .039, .179, .262, m.pick(m.moss))
        taper((x, y+.109, .164), (x+.051, y-m.rand(.204, .658), .224), .046, .016, "60643f", 5)


def azure():
    """An ice shelf above a glacial cave, with long teeth of ice under the lip."""
    ice = ("6d8698", "596a7a", "87949c", "4f5c69", "6e7885")
    cliff((1.841, 1.263, 1.541, 2.214, 1.311), ice)
    cavern(0, -.042, .357, .706, ice)
    for i in range(15):
        x = (i-7)*.113
        y = 1.546-.496*abs(x)**2
        m.stone(x, y, -.101, .183, .216, m.pick(("b8c6c8", "c8d3d5", "9fb8c8")))
        taper((x, y+.071, .079), (x-.035, y-m.rand(.177, .603), .128), .068, .003, "90b5cb", 5)
    for s in (-1, 1):
        for i in range(5):
            x, z = (.631+.128*i)*s, .369+.168*cos(i*2)
            taper((x, 0, z), (x+.108*s, .938+.577*sin(i), z-.096), .161, .019, "7ba3b9", 5)


def gold():
    """Two weathered keepers' towers flank the partly open hoard."""
    cliff((.86, 1.418, 1.758, 1.527, 1.135))
    cavern(0, -.081, .378, .604)
    for s in (-1, 1):
        turret(utopia._replace(roof=jade), .899*s, -.272, .332, 1.339+s*.16, .594)
        with finish("Alloy"):
            for i in range(5):
                x, z = (.179+.071*i)*s, .211-.048*i
                m.box(x, .473, z, .077, .852-.016*i*i, .086, jade)
                for y in (.553, .928):
                    m.box(x, y, z+.041, .082, .056, .054, brass)
            for i in range(22):
                x, z = m.rand(.324, .973)*s, m.rand(.317, .672)
                m.rubble(x, .085, z, .109, .531-.555*z, m.pick((brass, "c49748", "8e6936")))
        rib(s*.569, .226, .258, -.431*s, 1.672, "b69a61")


def black():
    """Tiered obsidian aerie. Bleached ribs curve in towards the upper entrance."""
    stone = ("383941", "46464e", "35333b", "504e55", "474752")
    cliff((1.271, 1.674, 2.286, 1.901, 1.471), stone)
    cavern(0, -.208, 1.321, .502, stone)
    cavern(0, .138, .251, .557, stone)
    for s in (-1, 1):
        for i in range(3):
            x, z = s*(.681+.163*i), .444-.221*i
            rib(x, .176, z, -s*(.249+.303*i), .901+.681*i, "baae98")
            for j in range(4):
                m.stone(x+.051*s*j, .173*j, z-.013*j, .122, .27, m.pick(stone), n=5)


MODELS = {
    "dwelling.conflux.wisp": wisp,
    "dwelling.conflux.air-spirit": air,
    "dwelling.conflux.water-spirit": water,
    "dwelling.conflux.earth-spirit": earth,
    "dwelling.conflux.fire-spirit": fire,
    "dwelling.conflux.psychic-elemental": thought,
    "dwelling.conflux.void-elemental": void,
    "dwelling.dragon-utopia.haspid": haspid,
    "dwelling.dragon-utopia.dragonyte": dragonyte,
    "dwelling.dragon-utopia.faerie-dragon": faerie,
    "dwelling.dragon-utopia.red-dragon": red,
    "dwelling.dragon-utopia.green-dragon": green,
    "dwelling.dragon-utopia.azure-dragon": azure,
    "dwelling.dragon-utopia.gold-dragon": gold,
    "dwelling.dragon-utopia.black-dragon": black,
}
