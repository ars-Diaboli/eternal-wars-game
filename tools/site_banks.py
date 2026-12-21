"""Guarded sites. The visitor stands in the empty front bay of BBB/BVB."""
from math import cos, sin, tau

from site_art import finish, m
from site_architecture import bone, drum, horn, lancet, lantern, shadow, taper


slate = ("384355", "536276", "4b5062", "424c61")
plum = ("52394c", "643852", "6e455a", "492e48")
basalt = ("4b424b", "605e6a", "413942", "635760")
chalk = ("aba69d", "918d88", "b6ac98", "7e7c7b")
bronze = ("367373", "509591", "3e847e", "459497")
ice, fire, amethyst = "70dcfc", "ff8431", "cd98ff"


def court(palette):
    """Split paving, two lateral aprons and the broken edges of the foundation."""
    for s in (-1, 1):
        x = s*.987
        m.strip((x, 0, .343), (x, .058, .343), m.pick(palette),
                [(0, .447), (1, .426)], 8, tau/16, rough=.018, aspect=1.285)
        for i in range(9):
            u, v = cos(i*tau/9), sin(i*tau/9)
            m.rubble(x+.371*u, .004, .327+.476*v, .077, .081, m.pick(palette))
        for i in range(13):
            u, v = x+m.rand(-.293, .293), m.rand(.029, .812)
            m.rubble(u, .027, v, m.rand(.058, .15), m.rand(.047, .105), m.pick(palette))
        for i in range(9):
            m.box(s*(.087+.139*i), 0, -.166, .138, m.rand(.06, .096), .228, m.pick(palette), .021)
    m.box(0, 0, -.537, 2.691, .063, .735, m.pick(palette))


def pier(x, z, h, palette, r=.134, trim=m.brass):
    """Stacked, fluted column with a collar between its courses."""
    for i in range(4):
        m.strip((x, i*h/4, z), (x, (i+1)*h/4, z), m.pick(palette),
                [(0, .93*r), (.083, r), (.923, r), (1, .938*r)], 9)
    for y in (.019, h-.14):
        m.box(x, y, z, 2.524*r, .124, 2.524*r, palette[0], .028)
    drum(x, z, h-.194, .061, r*1.155, trim)


def portal(palette, r=.32, h=.441, z=-.181, ironwork=False):
    """Deep round opening with a metal-bound keystone and optional grille."""
    m.box(0, 0, z, 2*r, h+.003, .088, shadow)
    m.rod((0, h, z-.044), (0, h, z+.043), r, shadow, 18)
    m.arch(0, h, z+.014, r, 13, palette, .116)
    for s in (-1, 1):
        for i in range(4):
            m.box(s*r, h*i*.25, z+.018, .133, h*.251, .179, m.pick(palette), .026)
    m.box(0, h+r-.097, z+.033, .129, .185, .197, m.brass)
    if ironwork:
        for i in range(-3, 4):
            m.box(i*r*.25, .059, z+.058, .029, h+r*(.803-abs(i)*.138), .037, m.iron)
        for y in (.183, h):
            m.box(0, y, z+.073, 2*r, .042, .042, m.iron)


def chamber(width, h, tiles, stone, rise=.407):
    """Slates along a long ridge, exposed quoins and tall front windows."""
    m.box(0, 0, -.543, width, h, .644, stone[1])
    m.box(0, .086, -.543, width+.093, .116, .71, stone[2])
    m.box(0, h-.098, -.543, width+.083, .082, .701, stone[0])
    for s in (-1, 1):
        x = s*width*.5
        for i in range(7):
            m.box(x, i*h/7, -.222, .155 if i % 2 else .21, h/7, .163, m.pick(stone), .019)
        m.face([(x, h-.031, -.54+s*.34), (x, h-.031, -.54-s*.34), (x, h+rise, -.54)], stone[0])
        for j in range(2 if width > 1.87 else 1):
            lancet(s*(.526+j*.225), .333, -.221, .164, h*.49, ice if tiles == plum else "ffc978")
    m.roof(0, -.524, width+.181, .776, h, rise, tiles)


def fence(s, height, c):
    for i in range(9):
        x = s*(.596+i*.097)
        taper((x, .04, .804), (x, height+.073*(i % 2), .804), .037, .008, c, 4)
    for y in (.144, height*.71):
        m.beam((.581*s, y, .804), (1.398*s, y, .804), .043, c)


def cairn(x, z, h, r, colors):
    """A split outcrop of upright, irregularly bedded stones."""
    for j in range(8):
        u, v = cos(j*tau/8), sin(j*tau/8)
        a = (x+.541*r*u, .039, z+.521*r*v)
        b = (x+.418*r*u, h*m.rand(.397, .87), z+.37*r*v)
        m.strip(a, b, m.pick(colors), [(0, r*.469), (.76, r*.421), (1, r*.262)], 5, j, .108)
    m.strip((x, .014, z), (x+.136*r, h, z), m.pick(colors),
            [(0, r*.75), (.74, r*.492), (.93, r*.368), (1, r*.161)], 6, 1, .084)


def churchyard():
    court(chalk)
    chamber(1.634, .83, slate, chalk, .471)
    portal(chalk, .241, .386, ironwork=True)
    # Open belfry with a cast bronze bell under a steep flared cap.
    x, z = .967, -.452
    m.box(x, 0, z, .609, 1.197, .623, chalk[0])
    for y in (.295, 1.103, 1.599):
        m.box(x, y, z, .702, .086, .693, chalk[2])
    for s in (-1, 1):
        for k in (-1, 1):
            m.box(x+s*.254, 1.179, z+k*.251, .074, .483, .074, chalk[1])
    m.strip((x, 1.219, z), (x, 1.65, z), m.brass,
            [(0, .157), (.177, .197), (.342, .134), (.723, .105), (1, .033)], 10)
    for j in range(4):
        y = 1.679+.157*j
        r = .564-.123*j
        m.strip((x, y, z), (x, y+.16, z), slate[j],
                [(0, r), (.09, r), (1, r-.153)], 4, tau/8)
    drum(x, z, 2.291, .107, .046, m.brass, 6)
    for s in (-1, 1):
        fence(s, .326, m.iron)
        for i in range(4):
            u, v = s*(.776+.401*(i % 2)), .188+(i//2)*.338
            m.box(u, .067, v, .286, .077, .313, chalk[3], .034)
            m.box(u, .12, v-.133, .18, m.rand(.246, .383), .099, chalk[0], .069)
    cairn(-1.108, -.431, .76, .311, chalk)


def mansion():
    court(basalt)
    chamber(2.237, 1.122, plum, basalt)
    portal(chalk, .29, .541, ironwork=True)
    lancet(0, .931, -.221, .236, .181, ice)
    for s in (-1, 1):
        x = 1.032*s
        h = 1.34+.109*s
        drum(x, -.413, 0, h, .318, basalt[1], 8)
        for y in (.255, h-.396, h-.064):
            drum(x, -.413, y, .064, .344, chalk[1], 8)
        for i in range(2):
            lancet(x, .371+i*.519, -.095, .124, .342, ice)
        for i in range(3):
            r = .402-.119*i
            taper((x, h+.218*i, -.413), (x, h+.218*(i+1), -.413), r, r-.144, plum[i], 8)
        drum(x, -.413, h+.611, .171, .038, m.iron)
        fence(s, .459, m.iron)
        for i in range(6):
            m.stone(x+m.rand(-.238, .238), .082, m.rand(.247, .565), .158,
                    m.rand(.236, .487), m.pick(("433e47", "493444", "645259")))
        for i in range(2):
            m.box(s*(.436+i*.227), 1.271, -.681, .167, .444, .157, basalt[0])
            m.box(s*(.436+i*.227), 1.688, -.681, .198, .083, .201, chalk[1])


def crypt():
    court(basalt)
    # Burial vault under an earth-covered barrel roof with pale transverse ribs.
    m.box(0, .019, -.567, 1.371, .574, .63, basalt[1])
    m.rod((0, .551, -.892), (0, .551, -.238), .638, "60684e", 16)
    for i in range(4):
        m.arch(0, .563, -.846+.201*i, .671, 14, chalk, .117)
    portal(basalt, .328, .499, ironwork=True)
    for s in (-1, 1):
        pier(s*.605, -.226, .787, basalt, .109, chalk[2])
        lantern(s*.605, .806, -.226, .129, ice)
        cairn(s*1.037, -.476, .748, .364, basalt)
        # Two raised sarcophagi with sloped lids and stone bindings.
        m.box(s*.979, .058, .419, .511, .286, .711, chalk[1], .026)
        m.strip((s*.979, .342, .419), (s*.979, .495, .419), chalk[0],
                [(0, .434), (.288, .434), (1, .259)], 4, tau/8, aspect=1.27)
        for k in (-1, 1):
            m.box(s*.979, .475, .419+k*.147, .391, .037, .059, basalt[1])


def keep():
    court(chalk)
    chamber(1.798, 1.044, ("506f97", "485d80", "5a7899"), chalk)
    portal(chalk, .289, .507, ironwork=True)
    for s in (-1, 1):
        x = s*1.001
        h = 1.428+.109*s
        m.strip((x, .008, -.426), (x, h, -.426), chalk[0],
                [(0, .393), (.25, .335), (.816, .335), (.91, .369), (1, .372)], 12)
        for i in range(8):
            a = i*tau/8
            m.box(x+.304*cos(a), h, -.426+.308*sin(a), .151, .174, .149, m.pick(chalk))
        drum(x, -.426, h-.162, .064, .387, chalk[3], 12)
        drum(x, -.426, h, .011, .241, m.bark, 12)
        for i in range(2):
            lancet(x, .423+i*.512, -.09, .11, .248, "edbc74")
        # Low curtain returns along the approach.
        for a in (.681, 1.306):
            m.wall(s*a, -.182, .921, 4, True)
        m.wall(x-.37, .711, .734, 4)
        for i in range(3):
            m.box(x+(i-1)*.281, .41, .711, .163, .141, .163, chalk[1])
        m.barrel(x, .372, .131)


def ruins():
    court(m.granite)
    m.wall(-1.231, -.731, 2.462, 10, ruin=True)
    # A broken lintel patched with stretched hide and a split-log brace.
    for i, h in enumerate((1.266, 1.354, .641, .407)):
        x = -1.097+.729*i
        for j in range(6):
            m.box(x, h*j/6, -.347, .32, h/6, .361, m.pick(m.limestone), .064)
        m.box(x, h, -.347, .415, .113, .436, m.pick(m.limestone), .032)
    m.beam((-1.354, 1.392, -.347), (-.18, 1.479, -.347), .185, m.limestone[0], 1.628)
    for i in range(7):
        x = -.218+i*.17
        z = -.717
        y = 1.212-.467*x
        m.face([(x, y, z), (x, y-.296, -.074), (x+.169, y-.369, -.074),
                (x+.169, y-.074, z)], m.pick(("aa593b", "c87846", "995738")))
    m.beam((-.341, 1.07, -.096), (.923, .404, -.096), .102, m.bark)
    for s in (-1, 1):
        for i in range(5):
            x = s*(.687+.151*i)
            taper((x, .029, .57), (x, m.rand(.376, .825), .813), .084, .013, m.wood)
        m.beam((s*.607, .261, .646), (s*1.351, .261, .646), .073, m.bark)
        m.barrel(s*.972, .164, .161)
        m.wall(s*1.311, -.56, 1.236, 5, True, ruin=True)


def hideout():
    court(m.granite)
    m.box(-.205, .026, -.507, 1.674, .667, .593, m.bark)
    for i in range(7):
        m.rod((-1.09, .076+i*.095, -.234), (.638, .076+i*.095, -.234), .061,
              m.pick((m.timber, m.wood, m.bark)), 7)
    m.roof(-.201, -.51, 1.943, .778, .71, .376, ("695844", "787344", "8f7645"))
    portal((m.wood, m.oak, m.timber), .231, .361, -.154)
    cairn(.939, -.446, 1.383, .408, m.granite)
    m.wall(-1.249, -.56, 1.183, 4, True, ruin=True)
    for i in range(5):
        m.stone(-1.109, .346, -.693+.136*i, .241, .649, m.pick(("5e653e", "424b36")))
    m.table(-.948, .393, .688, .426)
    m.barrel(-1.167, .688, .124)
    m.barrel(.842, .569, .182)
    m.barrel(1.193, .39, .142)
    for i in range(4):
        m.rod((-.743-i*.128, .331, .282), (-.82-i*.118, .349, .502), .026, m.iron)


def cavern(colors):
    court(colors)
    # Rear rock face with an inset door and a fractured, overhanging brow.
    m.box(0, .013, -.548, 1.481, .823, .602, colors[0])
    for i in range(7):
        x = -.683+i*.227
        m.stone(x, .612, -.549, .314, m.rand(.421, .726), m.pick(colors), .883)
    for s in (-1, 1):
        cairn(s*.949, -.447, 1.434+s*.141, .414, colors)
        cairn(s*.649, -.22, .879, .251, colors)
    portal(colors, .371, .506)


def lair():
    cavern(basalt)
    # Mineral teeth, a cluster of cave fungi and amethyst veins on one flank.
    for i in range(9):
        t = i*tau/16
        u, y = .317*cos(t), .506+.336*sin(t)
        taper((u, y, -.117), (u*.86, y-m.rand(.109, .219), -.123), .049, .008, chalk[0])
    for s in (-1, 1):
        for i in range(8):
            x = s*(.714+.143*(i%4))
            z = .241+.343*(i//4)
            r = m.rand(.093, .146)
            if s > 0:
                m.strip((x, .062, z), (x+.061, m.rand(.337, .797), z), m.pick(plum+("ac76c9",)),
                        [(0, .076), (.68, .128), (1, .014)], 5, i)
            else:
                h = m.rand(.214, .529)
                drum(x, z, .036, h, .041, chalk[1], 6)
                m.strip((x, h, z), (x, h+.157, z), m.pick(("8677b6", "a579ca", "519d9f")),
                        [(0, r), (.466, r*.86), (.914, r*.47), (1, .024)], 8)
    for i in range(3):
        lantern(-.917+.156*i, .558+i*.091, -.06, .081, amethyst)


def imp_cache():
    slag = ("4a3534", "703e36", "4f3c41", "704a39")
    cavern(slag)
    # Fragmented kiln mouths jutting out of the slag.
    for i in range(3):
        x = -.42+i*.412
        h = (1.488, 1.804, 1.312)[i]
        m.strip((x, .618, -.537), (x, h, -.537), slag[2],
                [(0, .249), (.64, .126), (.921, .149), (1, .185)], 9)
        drum(x, -.537, h-.062, .069, .193, m.iron)
        with finish("Glow"):
            drum(x, -.537, h, .022, .138, fire)
    for s in (-1, 1):
        x = s*.96
        drum(x, .428, .067, .163, .359, m.iron)
        with finish("Glow"):
            drum(x, .428, .216, .027, .291, "da391b")
        for i in range(8):
            t = i*tau/8
            u, v = cos(t), sin(t)
            taper((x+.304*u, .081, .428+.304*v), (x+.208*u, .756, .428+.208*v), .041, .018, m.iron, 4)
        drum(x, .428, .711, .061, .275, m.iron)
        for y in (.22, .437):
            lantern(x, y, .428, .124, fire)


def dragon_city():
    granite = ("555866", "444652", "666571", "566075")
    cavern(granite)
    # Crag of stepped eyries with bronze galleries above a double rib gate.
    for i, h in enumerate((1.628, 2.163, 1.799)):
        x = (i-1)*.774
        cairn(x, -.538, h, .382, granite)
        z = -.293
        m.box(x, h-.711, z, .497, .496, .217, granite[2])
        m.box(x, h-.704, z+.109, .265, .227, .039, shadow)
        m.rod((x, h-.477, z+.074), (x, h-.477, z+.129), .132, shadow)
        m.arch(x, h-.479, z+.133, .143, 9, m.granite, .057)
        m.box(x, h-.739, -.225, .617, .097, .416, m.brass)
        for k in range(5):
            m.box(x+(k-2)*.116, h-.645, -.128, .093, .045, .186, m.pick(granite))
        for j in range(5):
            taper((x+(j-2)*.116, h-.278, z), (x+(j-2)*.162, h+.155-abs(j-2)*.087, z),
                  .119, .017, granite[0])
    for s in (-1, 1):
        for i in range(3):
            horn(s*(1.027+i*.055), .026, .175+i*.243, -s, 1.203-.207*i, bone)
        for j in range(12):
            x, z = s*m.rand(.677, 1.252), m.rand(.206, .796)
            m.stone(x, .058, z, .122, .172, m.pick(("bd8849", "8e774d", "ac8044")))


def forest_glen():
    forest = ("4c5d3d", "616743", "725a39", "817444")
    court(forest)
    for x, z, h in ((-1.024, -.484, 1.654), (-.396, -.495, 1.294), (.151, -.554, 1.853),
                    (.945, -.499, 1.541), (-1.077, .375, 1.164), (1.037, .466, .988)):
        taper((x, .021, z), (x, h, z), .169, .033, m.bark)
        for j in range(4):
            y = h*(.238+.167*j)
            r = .326-.045*j
            m.strip((x, y, z), (x, y+h*.391, z), m.pick(("385944", "48694d", "517554")),
                    [(0, r*.87), (.18, r), (.67, .516*r), (1, .029)], 9, j, .121)
        for i in range(5):
            t = i*tau/5
            u, v = cos(t), sin(t)
            taper((x, .423, z), (x+.291*u, .042, z+.287*v), .081, .046, m.wood, 5)
    # Paired tusks frame the hollow in the old grove.
    for s in (-1, 1):
        horn(s*.646, .081, -.229, -s, .792, bone)
        for j in range(15):
            x, z = s*m.rand(.717, 1.286), m.rand(.042, .733)
            m.stone(x, .049, z, .154, m.rand(.14, .356), m.pick(forest))
    for i in range(5):
        m.rod((-.553, .151+i*.137, -.55), (.482, .167+i*.139, -.436), .094, m.bark, 7)
    portal(m.granite, .304, .353, -.219)


def dwarven_treasury():
    court(m.granite)
    # Vault door of concentric iron and copper plates with radial locking bars.
    for i in range(6):
        w = 2.301-i*.149
        m.box(0, .231*i, -.547, w, .231, .643, m.pick(chalk))
        m.box(0, .217+.231*i, -.547, w+.04, .037, .706, basalt[2])
    for i, (r, c) in enumerate(((.526, m.iron), (.434, m.brass), (.358, shadow), (.279, m.iron), (.153, m.brass))):
        z = -.241+i*.036
        m.rod((0, .619, z), (0, .619, z+.051), r, c, 16)
    for i in range(12):
        t = i*tau/12
        u, v = cos(t), sin(t)
        m.beam((.172*u, .619+.172*v, -.082), (.372*u, .619+.372*v, -.082), .044, m.brass)
    for s in (-1, 1):
        x = .997*s
        pier(x, -.37, 1.138, chalk, .237)
        drum(x, -.37, 1.088, .112, .325, m.brass, 8)
        m.strip((x, 1.199, -.37), (x, 1.536, -.37), bronze[1], [(0, .328), (.427, .29), (1, .084)], 8)
        m.crate(x, .414, .566, .473, "crystal")
        for i in range(5):
            m.box(x-.198+.099*i, .379, .733, .093, .066, .17, m.brass)
    m.box(0, 1.397, -.552, 1.638, .137, .727, m.granite[0])
    for j in range(7):
        x = (j-3)*.225
        m.box(x, 1.534, -.552, .213, .07, .662, m.pick(chalk))
        for s in (-1, 1):
            m.box(x, 1.597, -.552+s*.276, .193, .037, .058, m.brass)
    for s in (-1, 1):
        m.beam((0, 1.623, -.765), (s*.464, 1.623, -.552), .066, m.brass)
        m.beam((0, 1.623, -.339), (s*.464, 1.623, -.552), .066, m.brass)
    m.strip((0, 1.601, -.552), (0, 1.814, -.552), bronze[1], [(0, .196), (1, .023)], 6)


def medusa_stores():
    court(chalk)
    m.wall(-1.233, -.756, 2.466, 8, ruin=True)
    for i, h in enumerate((.857, 1.34, 1.396, 1.396, 1.34, .498)):
        x = (i-2.5)*.484
        pier(x, -.332, h, chalk, .133)
    m.box(0, 1.336, -.371, 1.884, .172, .547, chalk[0])
    for s in (-1, 1):
        for j in range(5):
            x = j*.201
            m.beam((s*x, 1.892-.394*x, -.367), (s*(x+.198), 1.814-.394*x, -.367),
                   .116, m.pick(chalk), 4.813)
        m.beam((s*.986, 1.533, -.087), (0, 1.912, -.087), .049, m.brass)
        for i in range(4):
            x, z = s*(.775+.384*(i%2)), .174+.402*(i//2)
            h = m.rand(.392, .687)
            m.strip((x, .062, z), (x, h, z), m.pick(("a76747", "805059", "814b38")),
                    [(0, .092), (.496, .184), (.692, .167), (.85, .082), (.955, .092), (1, .138)], 11)
            drum(x, z, h-.023, .044, .147, m.brass)
            drum(x, z, h+.017, .011, .107, shadow)
            for a in (-1, 1):
                m.rod((x+a*.135, h*.586, z), (x+a*.182, h*.83, z), .027, m.brass, 5)
                m.rod((x+a*.182, h*.83, z), (x+a*.077, h*.947, z), .027, m.brass, 5)
    m.face([(-.84, 1.486, -.224), (.84, 1.486, -.224), (0, 1.838, -.224)], basalt[1])
    lantern(0, 1.481, -.128, .117, amethyst)
    portal(basalt, .263, .554, -.554, True)


def naga_bank():
    court(chalk)
    # A bronze scale vault and two matching open rotundas.
    m.box(0, .016, -.546, 2.261, .868, .622, chalk[2])
    m.box(0, .816, -.539, 2.414, .144, .768, chalk[0])
    portal(bronze, .284, .483, ironwork=True)
    for s in (-1, 1):
        pier(.568*s, -.316, .858, chalk)
        for i in range(3):
            x = s*(.674+.178*i)
            lancet(x, .239, -.235, .107, .455, ice)
        for i in range(7):
            t = i*tau/7
            pier(s*.976+.296*cos(t), .397+.295*sin(t), .844, chalk, .063)
        lantern(s*.976, .124, .399, .176, ice)
    for x, z, y, r, h, aspect in ((0, -.537, .943, 1.233, .812, .324),
                                   (-.976, .396, .843, .396, .364, 1), (.976, .396, .843, .396, .364, 1)):
        for i in range(5):
            t, u = i/5, (i+1)/5
            a, b = r*cos(t*tau/4), max(.026, r*.941*cos(u*tau/4))
            m.strip((x, y+t*h, z), (x, y+u*h, z), m.pick(bronze),
                    [(0, a), (.217, a), (1, b)], 16, aspect=aspect)
        drum(x, z, y+h-.038, .141, .067, m.brass)


MODELS = {
    "bank.churchyard": churchyard,
    "bank.mansion": mansion,
    "bank.crypt": crypt,
    "bank.orc-ruins": ruins,
    "bank.lair": lair,
    "bank.keep": keep,
    "bank.hideout": hideout,
    "bank.forest-glen": forest_glen,
    "bank.dragon-city": dragon_city,
    "bank.dwarven-treasury": dwarven_treasury,
    "bank.imp-cache": imp_cache,
    "bank.medusa-stores": medusa_stores,
    "bank.naga-bank": naga_bank,
}
