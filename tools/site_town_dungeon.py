"""Dungeon town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bone, curtain, drum, dungeon, hall, lancet, shadow, taper
from site_art import finish, m


def dungeon_town():
    """The Mana Spring and Ashen Court, framed by an overhanging cavern lip."""
    slate = ("3d3b49", "595363", "514f57", "494455", "5a5866")
    silver, black, stone = "ada6ae", "242332", "48444f"

    def pinnacle(x, y, z, r, h):
        m.strip((x, y, z), (x, y+h, z), black,
                [(0, r), (.22, .71*r), (.26, .79*r), (1, .011)], 6)
        with finish("Alloy"):
            taper((x, y+.27*h, z), (x, y+.304*h, z), .81*r, .763*r, "8c838a", 6)

    def flame(x, y, z, r=.087):
        taper((x, y-.117, z), (x, y, z), r*.57, r*1.22, m.iron, 7)
        with finish("Glow"):
            m.strip((x, y, z), (x+r*.41, y+2.67*r, z), "ff9549",
                    [(0, r*.69), (.33, r), (1, .009)], 6)

    def arch(x, y, z, width, rise, colour, beam):
        # Paired lancet ribs meet in a blade above the crown of the doorway.
        for s in (-1, 1):
            prev = (x+s*width, y, z)
            for u, v in ((.89, .35), (.56, .64), (.22, .82), (0, 1)):
                pt = (x+s*width*u, y+rise*v, z)
                m.beam(prev, pt, beam, colour, 1.21)
                prev = pt

    # A skewed shelf of bedrock. Split it ahead of the arch to leave the rider's
    # tile vacant and let its broken lower edge sink into the map on slopes.
    first = len(m.faces)
    for i in range(14):
        z = (i-6.5)*.436
        radius = min(3, 4.27-abs(z))
        if i >= 12:
            for s in (-1, 1):
                m.box(s*(radius+.696)*.5, 0, z, radius-.696, .147, .45, stone)
        else:
            m.box(0, 0, z, radius*2, .147, .45, stone)
    for poly, _, _ in m.faces[first:]:
        for v in poly:
            if v[1] == 0:
                v[1] = -.52
    for i in range(7):
        for j in range(3):
            m.box(.336*(j-1), .125, 1.927-i*.301, .331, m.rand(.049, .065), .292, m.pick(slate))
    for s in (-1, 1):
        path = [(.778, 2.883), (1.615, 2.883), (2.907, 1.59), (2.907, -.716)]
        for a, b in zip(path, path[1:]):
            curtain(dungeon, (a[0]*s, a[1]), (b[0]*s, b[1]), .566 if a[0] < 2 else .73)
        for x, z in path:
            h = .938 if x < 1 else .741
            drum(s*x, z, 0, h, .191, stone, 6)
            drum(s*x, z, h-.026, .085, .216, "6e6571", 6)
            if x < 1:
                flame(s*x, h+.152, z, .13)
            else:
                pinnacle(s*x, h+.044, z, .184, .692)
        # Bind the two inward sweeps of the curtain to the arch.
        m.box(s*.749, 0, 2.22, .259, .402, 1.238, dungeon.foot)
        m.box(s*.749, .369, 2.22, .302, .072, 1.238, dungeon.trim)
        for z in (2.18, 2.41, 2.64):
            taper((s*.742, .412, z), (s*.751, .709, z), .051, .012, m.iron, 4)
        m.box(s*.659, 0, 1.737, .274, 1.181, .404, black)
        for u in (-1, 1):
            drum(s*.659+u*.091, 1.931, 0, 1.26, .046, dungeon.trim, 5)
        pinnacle(s*.659, 1.121, 1.737, .223, .649)
    arch(0, .897, 1.731, .611, .903, stone, .258)
    arch(0, .897, 1.911, .598, .945, silver, .042)
    pinnacle(0, 1.774, 1.731, .087, .382)

    # Fractured cave ledge, lit chambers and a broken overhang with stalactites.
    with finish("Earth"):
        for i in range(17):
            t = i/16
            x, z = -2.726+4.395*t**1.83, -.579-2.041*(1-(1-t)**3)
            h = m.rand(1.34, 2.67) if i < 10 else m.rand(.8, 1.49)
            m.strip((x, 0, z), (x+.146, h, z+.092), m.pick(slate),
                    [(0, .447), (.67, .392), (.78, .458), (.892, .39), (1, .218)], 7, i, .121)
            if i < 9:
                for j in range(3):
                    a, b = x+.244+m.rand(-.162, .162), z+.308
                    taper((a, .778*h, b), (a+.04, .778*h-m.rand(.22, .62), b+.023),
                          m.rand(.066, .118), .012, m.pick(slate), 5)
    for x, y, z in ((-.852, 1.244, -2.046), (-1.537, 1.581, -1.879)):
        m.box(x, .12, z-.174, .451, y-.158, .452, dungeon.foot)
        m.box(x, y-.14, z, .587, .107, .445, stone)
        m.box(x, y-.07, z, .49, .447, .134, black)
        for j in (-1, 0, 1):
            lancet(x+.124*j, y-.056, z+.068, .117, .356, "ff9954")
        arch(x, y+.207, z+.086, .24, .281, dungeon.foot, .097)

    # A stepped basilica. Clustered ribs and small pinnacles break
    # up the black stone at the base of each of the taller, fluted spires.
    def keep(x, z, y, r, h, crown, tiers=1):
        m.strip((x, y, z), (x, y+h, z), stone,
                [(0, r*1.12), (.14, r), (.918, r), (1, r*1.107)], 8, tau/16)
        for i in range(tiers):
            base = y+h*i/tiers
            drum(x, z, base+h/tiers-.079, .091, r*1.133, "716978", 8)
            for k in range(-2, 3):
                a = k*tau/8
                lancet(x+sin(a)*.926*r, base+.153*h/tiers, z+cos(a)*.926*r,
                       r*.467, h*.742/tiers, m.pick(("9160b2", "643979", "8243a3")), a)
        for k in range(8):
            a = (k+.5)*tau/8
            u, v = x+r*sin(a), z+r*cos(a)
            m.strip((u, y, v), (u, y+h+.457*crown, v), black,
                    [(0, .167*r), (.78, .127*r), (1, .011)], 4)
            if k%2 == 0:
                drum(u, v, y+h, .062, r*.134, silver, 5)
        pinnacle(x, y+h, z, r*.952, crown)

    with finish("Earth"):
        for i in range(13):
            x = -.211+i*.221
            m.rubble(x, .123, -.754-m.rand(0, .146), .259, m.rand(.548, .73), m.pick(slate))
        for i in range(6):
            m.rubble(2.607, 0, -.613-i*.238, .349, m.rand(.742, 1.24), m.pick(slate))
    m.box(1.108, 0, -1.547, 2.634, .775, 1.776, dungeon.foot)
    m.box(1.108, .762, -1.532, 2.671, .101, 1.817, stone)
    for i in range(7):
        m.box(1.077, .14, .061-i*.103, .734, .104*(i+1), .133, m.pick(slate))
    hall(dungeon, 1.109, -1.504, 2.242, 1.149, 1.23, .666, black, base=.84)
    keep(1.207, -1.667, 1.72, .46, 1.44, 1.031, 2)
    for x, z, h, r in ((.086, -1.074, 1.446, .284), (.457, -2.189, 1.627, .233),
                       (2.257, -1.125, 1.311, .287), (2.001, -1.983, 1.858, .266)):
        keep(x, z, .843, r, h, 2.758*r)
    # Lead seams over the steep roof. A fan of flanking lancets beneath the ribs.
    for i in (-4, -3, -2, 2, 3, 4):
        m.beam((1.109+i*.183, 2.079, -.816), (1.109+i*.157, 2.729, -1.347), .037, "685e6f")
    for s in (-1, 1):
        for j in range(2):
            u = 1.096+s*(.582+.12*j)
            lancet(u, 1.047, -.909, .112, .613-.067*j, "6a468b")
        for j in range(5):
            u = 1.077+s*(.475+.026*j)
            m.box(u, .178, .052-j*.131, .154, .199+.111*j, .173, m.pick(slate))
    for j in range(3):
        m.box(1.077+(j-1)*.114, .89, -.832, .024, .67-.137*abs(j-1), .04, m.iron)
    # Buttresses flank an amethyst door, above the steps cut into the spur.
    for s in (-1, 1):
        x = 1.077+s*.411
        m.box(x, .824, -.845, .134, 1.318, .265, dungeon.foot)
        pinnacle(x, 2.134, -.845, .132, .574)
        flame(x, .968, -.659)
        m.beam((x+s*.43, 1.276, -.834), (x, 1.959, -.834), .074, dungeon.trim)
    lancet(1.077, .873, -.874, .615, 1.073, "7c3d9d")
    arch(1.077, 1.449, -.784, .413, .784, stone, .166)
    arch(1.077, 1.449, -.691, .406, .779, silver, .042)
    keep(-1.473, -1.149, .135, .37, 2.455, .924, 3)

    # The Mana Spring grows through a collar of black mineral blades. Cut the
    # gemstone by hand so the facets split the light even on emissive glass.
    x, z = -.361, -.324
    for i in range(12):
        a = i*tau/12
        m.rubble(x+.655*cos(a), .129, z+.653*sin(a), .224, m.rand(.152, .367), m.pick(slate))
    drum(x, z, .134, .169, .708, dungeon.foot, 11)
    with finish("Glow"):
        drum(x, z, .292, .022, .585, "502e6f", 11)
        for i in range(18):
            a = i*tau/18
            h = m.rand(.581, 1.124)
            reach = .58+.234*cos(3*a)
            m.strip((x+.313*cos(a), .277, z+.313*sin(a)), (x+reach*cos(a), h, z+reach*sin(a)),
                    m.pick(("38224d", "473367", "632e85")), [(0, .102), (.641, .132), (1, .004)], 5)
        prev = None
        for y, r, shift, tint in ((.268, .241, 0, "331c43"), (1.155, .378, .071, "482564"),
                                  (2.051, .263, -.088, "6437a3"), (2.792, .289, .167, "783ec6"),
                                  (3.334, .207, .416, "a36be4"), (3.874, .014, .276, "d8b8ff")):
            ring = [(x+r*cos(tau*j/7+shift), y+r*m.rand(-.25, .25), z-r*sin(tau*j/7+shift))
                    for j in range(7)]
            if prev:
                for j in range(7):
                    # A partly opaque rind cleaves open on the southern facets.
                    fracture = j in (0, 5, 6) and 2 < y < 3.8
                    m.face([prev[j-1], prev[j], ring[j]], tint, m.rand(.195, .93))
                    m.face([prev[j-1], ring[j], ring[j-1]],
                           "3c2257" if fracture else tint, m.rand(.23, .649))
            prev = ring
        m.face(ring, "edd3ff")
    for i in range(9):
        a = i*tau/9
        m.strip((x+.237*cos(a), .238, z+.237*sin(a)),
                (x+.41*cos(a), m.rand(1.37, 2.8), z+.41*sin(a)), m.pick(("38254d", "412967")),
                [(0, .172), (.319, .182), (.725, .125), (1, .008)], 5)

    # Black rock around the base has two off-axis splinters torn from the
    # parent crystal. Pale quartz is only visible on their cut inner faces.
    for sign, length in ((-1, 2.98), (1, 2.52)):
        def vein(u, y, v):
            return x+sign*(.234+.16*(y-1)+u), y, z+.286+v
        tip = vein(-.044, length, -.09)
        for i in range(6):
            def plane(j, y, r):
                a = tau*j/6
                return vein(r*cos(a), y+.106*cos(a), r*sin(a))
            a, b = plane(i, 1.128, .125), plane(i+1, 1.128, .125)
            c, d = plane(i, length-.493, .151), plane(i+1, length-.493, .151)
            with finish("Glow" if i in (0, 1, 2) else "Weathered"):
                m.face([a, c, d, b][::sign], ("53376b", "7552a7", "3e2159")[i%3])
                m.face([c, tip, d][::sign], "b087de" if i == 2 else "674684")

    # A bronze serpent winds around the pediment above the Medusa sanctuary.
    x, z = -1.742, .496
    for i in range(5):
        m.box(x, .123, 1.682-.121*i, .876, .088*(i+1), .138, m.pick(slate))
    m.box(x, .117, z, 1.613, .361, 1.273, dungeon.foot)
    m.box(x, .457, z, 1.692, .101, 1.374, dungeon.trim)
    m.box(x, .546, z-.248, .972, .759, .644, shadow)
    lancet(x, .532, z+.092, .344, .712, dungeon.light)
    for i in range(6):
        u = x+(i-2.5)*.271
        for v in ([z-.506, z+.54] if i in (0, 5) else [z+.54]):
            m.strip((u, .538, v), (u, 1.238, v), m.pick(slate),
                    [(0, .107), (.105, .094), (.162, .064), (.89, .054), (.919, .086), (1, .088)], 8)
            m.box(u, 1.23, v, .186, .069, .186, dungeon.trim)
    m.box(x, 1.272, z, 1.642, .147, 1.336, dungeon.foot)
    for s in (-1, 1):
        m.box(x+s*.636, .121, 1.209, .263, .573, .25, stone)
        flame(x+s*.636, .797, 1.209)
        m.box(x+s*.738, .579, z, .101, .645, .766, dungeon.foot)
        m.face([(x-.815*s, 1.383, z+s*.665), (x+.815*s, 1.383, z+s*.665),
                (x, 1.834, z+s*.665)], stone)
        for k in range(6):
            a, b = .914-k*.152, .754-k*.152
            h = 1.339+.081*k
            m.face([(x+s*a, h, z+s*.717), (x+s*a, h, z-s*.717),
                    (x+s*b, h+.092, z-s*.717), (x+s*b, h+.092, z+s*.717)], m.pick(slate))
            m.box(x+s*a, h-.044, z, .049, .064, 1.439, black)
            for j in (-1, 0, 1):
                v = z+j*.391+.101*(k%2)
                m.beam((x+s*a, h, v), (x+s*b, h+.092, v), .019, "78747a")
        m.beam((x+s*.917, 1.328, z+.723), (x, 1.863, z+.723), .079, dungeon.trim)
    m.box(x, 1.786, z, .123, .091, 1.511, black)
    with finish("Alloy"):
        prev = (x-.718, 1.39, z+.717)
        for j in range(1, 17):
            t = j/16
            u = x+1.332*t-.717
            pt = (u, 1.459+.074*sin(t*tau*2.7), z+.769+.041*sin(t*tau*4))
            taper(prev, pt, .029+.044*t, .032+.044*t, "a59989", 6)
            prev = pt
        for pt in ((x+.627, 1.62, z+.803), (x+.318, 1.762, z+.793),
                   (x+.132, 1.936, z+.798), (x, 1.946, z+.92)):
            taper(prev, pt, .079, .091, "a59989", 6)
            prev = pt
        m.strip(prev, (x, 1.886, z+1.149), silver, [(0, .113), (.521, .132), (1, .072)], 6)
        for s in (-1, 1):
            taper((x+s*.064, 1.841, z+1.064), (x+s*.059, 1.758, z+1.066), .023, .004, bone, 5)

    # Open corridors of the minotaur Labyrinth. The two horned skulls frame
    # the barred gate in the south wall.
    x, z = 1.562, 1.319
    m.box(x, .131, z, 1.484, .103, 1.458, shadow)
    walls = [(-3, -3, 3, -3), (-3, -3, -3, 3), (3, -3, 3, 3), (-3, 3, -1, 3),
             (1, 3, 3, 3), (-2, -3, -2, -1), (-1, -2, 1, -2), (2, -2, 2, 1),
             (-3, 0, -1, 0), (-1, -1, 2, -1), (0, -1, 0, 1), (-2, 1, 1, 1),
             (1, 0, 1, 1), (-2, 1, -2, 2), (-1, 3, -1, 2), (0, 2, 3, 2)]
    for i, (a, b, u, v) in enumerate(walls):
        w, d = abs(a-u)*.229+.067, abs(b-v)*.229+.067
        mid, pos = x+(a+u)*.1145, z+(b+v)*.1145
        h = .548 if i < 5 else .466
        m.box(mid, .179, pos, w, h, d, m.pick(slate))
        m.box(mid, .179+h, pos, w+.012, .042, d+.012, "726b7b")
    for s in (-1, 1):
        u = x+s*.294
        m.box(u, .133, 2.025, .172, .747, .192, dungeon.foot)
        m.strip((u, .674, 2.143), (u, .926, 2.112), "cdba9a",
                [(0, .041), (.33, .054), (.75, .12), (1, .089)], 6)
        for side in (-1, 1):
            m.rod((u+side*.046, .839, 2.192), (u+side*.046, .839, 2.227), .033, m.coal, 5)
            taper((u+side*.078, .874, 2.122), (u+side*.197, .903, 2.129), .054, .034, bone, 5)
            taper((u+side*.197, .903, 2.129), (u+side*.236, 1.042, 2.131), .034, .005, bone, 5)
    m.box(x, .648, 2.019, .585, .113, .154, black)
    for j in range(-2, 3):
        m.box(x+j*.084, .231, 2.028, .028, .439, .044, m.iron)
    for y in (.319, .598):
        m.box(x, y, 2.042, .452, .041, .043, m.iron)

    # A manticore's open jaws guard the caves. Cut the upper fangs forward
    # of the dark throat, framing the fire inside the overhang.
    x, z = -2.461, -.863
    m.strip((x, .131, z-.526), (x, 2.504, z-.478), stone,
            [(0, .639), (.59, .559), (.88, .536), (1, .25)], 8, .21, .061)
    m.strip((x, 1.585, z-.226), (x, 1.647, z+.247), "171321",
            [(0, .413), (.5, .377), (1, .379)], 10, .311, 0, 1.24)
    m.box(x, 1.058, z+.056, .879, .179, .749, dungeon.foot)
    flame(x, 1.348, z+.318, .103)
    for s in (-1, 1):
        m.rubble(x+s*.396, .132, z-.041, .238, 1.593, m.pick(slate))
        m.strip((x+s*.399, 1.678, z+.138), (x+s*.213, 2.257, z+.119), m.pick(slate),
                [(0, .172), (.613, .246), (1, .116)], 6, .219, .065, 1.73)
        m.rubble(x+s*.24, 2.006, z+.252, .238, .417, "3b3948")
        taper((x+s*.293, 2.261, z+.167), (x+s*.469, 2.767, z+.05), .116, .008, "7b716a", 6)
        with finish("Glow"):
            taper((x+s*.11, 2.017, z+.439), (x+s*.278, 2.09, z+.427), .044, .017, "e78553", 5)
    m.rubble(x, 1.848, z+.231, .311, .426, stone, .882)
    for j in range(-3, 4):
        t = j/3
        taper((x+t*.309, 1.941, z+.446-.042*t*t), (x+t*.284, 1.791-.324*t*t, z+.403),
              .061, .005, "baab94", 6)
        taper((x+t*.328, 1.189, z+.411), (x+t*.288, 1.301+.09*t*t, z+.447), .048, .006, "ae9689", 5)

    # Scree between the bedrock folds, and shafts of dark calcite behind the keep.
    with finish("Earth"):
        for i in range(13):
            x = -1.961+i*.331
            z = -2.671+.103*abs(x)
            h = m.rand(1.235, 2.032)
            m.strip((x, 0, z), (x+.129, h, z), m.pick(slate),
                    [(0, .327), (.53, .266), (.89, .147), (1, .045)], 6, i, .114)
        for i in range(14):
            x = 2.559+m.rand(-.13, .163)
            z = -2.051+i*.22
            h = m.rand(.965, 1.732) if z < -.418 else m.rand(.323, .926)
            m.strip((x, .103, z), (x+.088, h, z+.077), m.pick(slate),
                    [(0, .248), (.651, .229), (1, .122)], 6, i, .135)
        for s in (-1, 1):
            for i in range(21):
                u = i/20
                m.rubble(s*(1.281+u*1.376), .123, 2.442-u*1.04+m.rand(-.082, .049),
                         m.rand(.109, .236), m.rand(.124, .476), m.pick(slate))
    # Bioluminescent caps collect on the sheltered, damp southern steps.
    for x, y, z, count in ((-1.383, .131, 2.176, 6), (-2.272, .141, 1.717, 5),
                           (2.268, .13, .174, 4), (-2.117, 1.944, -1.732, 3),
                           (1.378, .14, 2.276, 3), (-.929, .143, .725, 3)):
        for i in range(count):
            u, v = x+m.rand(-.228, .252), z+m.rand(-.129, .108)
            h, r = m.rand(.237, .629), m.rand(.071, .164)
            tip = (u+m.rand(-.113, .086), y+h, v)
            m.strip((u, y, v), tip, "a19d9c", [(0, .051), (.7, .019), (1, .027)], 5, i)
            with finish("Glow"):
                m.strip(tip, (tip[0]-.026, y+h+r*.733, v), m.pick(("433e63", "584562", "426466", "505f6c")),
                        [(0, r*.736), (.23, r), (.824, r*.52), (1, r*.161)], 7, i, .046)

    # A line of drooping iron chains between the lightless watch and the court.
    a = (-1.463, 2.522, -1.237)
    for i in range(1, 13):
        t = i/12
        b = (-1.463+1.871*t, 2.522-.151*t-1.654*t*(1-t), -1.237-.927*t)
        m.rod(a, b, .021, silver, 4)
        a = b
    for s in (-1, 1):
        # Rippled swallowtail pennants hang from the two braziers.
        u = .772*s
        m.rod((u-.114, .959, 3.076), (u+.114, .959, 3.076), .023, m.iron, 5)
        def hem(i):
            t = i/4
            return (u+.18*t-.09, .953, 3.089), (u+.184*t-.11, .566-.137*abs(2*t-1), 3.119+.022*sin(9*t))

        for j in range(4):
            top, bottom = hem(j)
            right, end = hem(j+1)
            m.face([top, bottom, end, right], "452b54", .831+.143*j)
        m.rod((u, .644, 3.15), (u, .932, 3.15), .012, silver, 4)
        m.rod((u-.061, .831, 3.15), (u+.061, .831, 3.15), .012, silver, 4)
        for j in range(6):
            t = (j+.5)/6
            u, v = s*(1.612+1.292*t), 2.883-1.293*t
            m.box(u, 0, v, .186, .686, .193, m.pick(slate))
            taper((u, .675, v), (u, .916+j%2*.183, v), .115, .006, black, 5)
            if j%2:
                m.box(u, .612, v, .193, .067, .198, dungeon.trim)
    for i in range(14):
        a = tau*i/14
        x, z = -.361+.87*cos(a), -.324+.87*sin(a)
        h = m.rand(.37, .82)
        m.strip((x, .152, z), (x+.121*cos(a), h, z+.116*sin(a)), "473054",
                [(0, .107), (.614, .083), (1, .013)], 5, i)

    # A mineral seam through the terrace interrupts the circular spring.
    with finish("Earth"):
        for i in range(16):
            a = .24+i*.177
            r = .719+.127*cos(a*5)
            m.stone(-.361+r*cos(a), .133, -.324+r*sin(a), .131+.046*sin(a*7),
                    .341+.17*cos(a*6.7), m.pick(slate), n=5)
