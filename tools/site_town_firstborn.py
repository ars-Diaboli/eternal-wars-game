"""Conflux and Dragon Utopia town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bone, drum, lancet, orbit, shadow, taper
from site_art import finish, m


def firstborn_terrace(colour):
    """High plateau for the two ancient sanctuaries. Leave a cleft in the rock at the gate."""
    with finish("Earth"):
        for i in range(-7, 8):
            z = i*.394
            w = min(3.018, 4.376-abs(z))
            gap = .626 if i >= 5 else 0
            for sign in (-1, 1):
                m.box(sign*(gap+w)*.5, 0, z, w-gap, .129, .395, colour)
                for poly, _, _ in m.faces[-6:]:
                    for point in poly:
                        if point[1] == 0:
                            point[1] = -.52


def conflux_town():
    """Four elemental houses stand apart from the court of Thought."""
    from site_architecture import conflux as style

    jade, brass, lilac = "44685b", "b89860", "986fcb"
    pale = (style.wall, "a79e84", "bdb39b", "9d947b")
    firstborn_terrace("686547")

    def prism(x, y, z, h, light):
        with finish("Glow"):
            m.strip((x, y, z), (x, y+h, z), light,
                    [(0, .018*h), (.38, .218*h), (.53, .207*h), (1, .018*h)], 6, tau/18)

    def pillar(x, z, y, h, r, stone):
        m.strip((x, y, z), (x, y+h, z), stone,
                [(0, 1.27*r), (.16, 1.24*r), (.21, r), (.78, .82*r), (.9, 1.25*r), (1, 1.28*r)], 6)

    def dome(x, y, z, r, metal):
        with finish("Alloy"):
            m.strip((x, y, z), (x, y+.91*r, z), metal,
                    [(0, r), (.37, .95*r), (.79, .638*r), (1, .138*r)], 12)
            drum(x, z, y-.037, .067, r*1.04, brass, 12)
            for i in range(6):
                a = i*tau/6
                def rib(t, s):
                    return x+r*cos(a)*s, y+.91*r*t, z+r*sin(a)*s
                for low, high in zip(((0, 1), (.37, .95), (.79, .638)), ((.37, .95), (.79, .638), (1, .138))):
                    m.rod(rib(*low), rib(*high), .018, brass, 4)
            drum(x, z, y+.84*r, .124, .073, brass, 6)

    # Interrupted wall, weathered chamfers and a patinated bronze boss at the arch.
    for sign in (-1, 1):
        for j in range(5):
            x = sign*(.689+j*.324)
            for k in range((5, 3, 2, 1, 2)[j]):
                m.box(x, .12+.155*k, 1.89+.08*j, .335, .159, .366, m.pick(pale), .061)
        m.box(sign*.682, .119, 1.896, .305, .793, .372, style.wall)
        m.box(sign*.682, .833, 1.896, .38, .124, .441, style.trim)
        pillar(sign*.682, 2.087, .13, .724, .086, jade)
        for j in range(6):
            a = (j+1)*.394
            m.box(2.897*sign, .12, 1.61-a, .254, m.rand(.204, .594), .398, m.pick(pale), .081)
            m.box(sign*(j+.5)*.376, .12, -2.656, .384, m.rand(.427, .73), .243, m.pick(pale), .06)
    m.arch(0, .887, 1.876, .672, 13, pale, .211)
    m.arch(0, .887, 2.012, .689, 13, (jade, "596e61"), .109)
    with finish("Alloy"):
        for r, z, c in ((.189, 2.087, brass), (.142, 2.11, jade), (.068, 2.128, brass)):
            m.rod((0, 1.557, z-.059), (0, 1.557, z), r, c, 10)
    for i in range(4):
        for sign in (-1, 1):
            m.box(sign*.21, .113, 1.384+i*.119, .414, .078, .116, m.pick(pale))

    # Fragmented granite apron, soft turf in the cuts and a few scattered toppled columns.
    for sign in (-1, 1):
        for j in range(10):
            a = m.rand(1.76, 2.71) if j < 5 else m.rand(.855, 1.94)
            b = m.rand(.208, .623) if j < 5 else m.rand(2.211, 2.57)
            m.stone(sign*a, .097, b, m.rand(.122, .222), m.rand(.08, .262), m.pick(pale), n=6)
            with finish("Earth"):
                m.stone(sign*a+.08, .099, b-.069, .168, .143, m.pick(("667038","798149","576435")), n=5)
        for j in range(5):
            m.box(sign*(1.17+.263*j), .121, .222, .234, m.rand(.029, .066), .44, m.pick(pale), .037)
        for j in range(3):
            m.box(sign*(1.096+.336*j), .126, 2.559, .288, .19, .348, m.pick(pale), .146)

    # The keep's highest lantern looks down over a pair of flanking rotundas.
    for i in range(5):
        m.stone(.133+.492*i, .044, -1.32, .437, .639, m.pick(pale))
        m.box(.793, .136, -.866-i*.111, .572, .095*(i+1), .14, style.wall)
    m.box(1.151, .102, -1.949, 2.337, .526, 1.371, style.foot)
    m.box(1.151, .599, -2.022, 1.821, .946, 1.164, style.wall)
    m.box(1.151, 1.493, -2.022, 1.963, .137, 1.241, style.trim)
    for i in range(7):
        m.box(.409+i*.247, 1.62, -1.461, .142, .145, .143, style.wall)
    for x, z, h, r in ((.114, -1.659, 1.943, .276), (1.971, -1.659, 2.112, .297),
                      (1.223, -2.085, 2.891, .538)):
        m.strip((x, .431, z), (x, h, z), style.wall,
                [(0, r*1.14), (.36, r), (.881, r), (.932, r*1.126), (1, r*1.11)], 10)
        for i in range(5):
            a = (i-2)*tau/10
            lancet(x+.96*r*sin(a), h-.599, z+.96*r*cos(a), .133, .403, "9785ae", a)
        for i in range(6):
            a = i*tau/6
            pillar(x+r*cos(a), z+r*sin(a), h-.856, .838, .063, style.trim)
        dome(x, h, z, r*1.212, jade)
        prism(x, h+r*1.11+.044, z, r*.82, lilac)
    m.box(.793, .575, -1.424, .423, .523, .074, shadow)
    m.arch(.793, 1.098, -1.375, .218, 7, pale, .121)
    for sign in (-1, 1):
        pillar(.793+.22*sign, -1.375, .56, .562, .061, style.trim)

    for i in (0, 1, 4, 5, 6):
        x = .408+i*.243
        lancet(x, .858, -1.439, .109, .51, "917dab")
        m.box(x-.109, .595, -1.44, .068, .951, .124, style.foot)

    # Open guild tower. Upper floors are carried on arcades, never floating.
    x, z = -1.162, -1.853
    drum(x, z, .118, .463, .737, style.foot, 10)
    for deck, r in enumerate((.604, .494, .398, .284)):
        y = .527+.703*deck
        drum(x, z, y, .122, r+.105, style.trim, 12)
        drum(x, z, y+.103, .066, r+.067, jade, 12)
        for i in range(10):
            a = i*tau/10
            m.box(x+(r+.048)*cos(a), y+.11, z+(r+.048)*sin(a), .09, .168, .083, style.wall)
        if deck < 3:
            drum(x, z, y, .745, r*.612, style.foot, 8)
        for i in range(7):
            a = (i+.18)*tau/7
            pillar(x+r*cos(a), z+r*sin(a), y+.158, .57, .059, style.wall)
    drum(x, z, 3.344, .118, .391, style.trim, 10)
    with finish("Alloy"):
        orbit(x, 3.727, z, .474, 1.24, brass, .029)
    prism(x, 3.44, z, .72, lilac)

    # Four rotundas. Each elemental influence reaches from the ground to the crown.
    for x, z, y, light, metal in ((-2.218, -.43, .564, "6dbfee", "71919e"),
                                  (-1.71, 1.253, .337, "ff8b38", "56443c"),
                                  (2.31, -.339, .482, "f1ca68", "907557"),
                                  (1.741, 1.154, .33, "9cd250", "607438")):
        frost, fire, wind = light == "6dbfee", light == "ff8b38", light == "f1ca68"
        rock = "ced7dd" if frost else "4e4143" if fire else style.foot
        for i in range(9):
            a = i*tau/9
            m.stone(x+.567*cos(a), .06, z+.574*sin(a), .236, y-.022, rock, n=5)
        for step in range(3):
            drum(x, z, y-.202+.093*step, .104, .731-.064*step, rock, 12)
        for i in range(6):
            angle = i*tau/6
            a, b = x+.441*cos(angle), z+.441*sin(angle)
            pillar(a, b, y+.09, .699, .076, rock if fire else style.wall)
            if frost:
                for sign in (-1, 1):
                    taper((a+.088*sign, y+.8, b), (a+.088*sign, y+m.rand(.391,.57), b), .046, .003, "c4e0ea", 4)
            elif fire:
                with finish("Glow"):
                    m.rod((a, y+.092, b), (x+.698*cos(angle), .181, z+.698*sin(angle)), .03, "e76f29", 4)
            elif not wind:
                m.rod((x+.681*cos(angle), .109, z+.733*sin(angle)), (a, y+.332, b), .054, m.bark, 5)
                for j in range(3):
                    m.stone(a+.051*j, y+.626, b, .142, .224, m.pick(("4c5b2b","657337")), n=5)
        drum(x, z, y+.756, .092, .578, style.wall, 12)
        dome(x, y+.841, z, .545, metal)
        prism(x, y+.172, z, .484, light)
        prism(x, y+1.348, z, .347, light)
        if frost:
            for i in range(13):
                a = i*tau/13
                taper((x+.516*cos(a), y+.903, z+.516*sin(a)),
                      (x+.551*cos(a), y+m.rand(.487, .716), z+.551*sin(a)), .056, .005, "dcecf2", 4)
        if wind:
            for j in range(3):
                def streamer(t, v):
                    return x+.684*t, y+1.359-.237*t-.103*j+.075*sin(7*t+j), z+.277*t+v
                for i in range(5):
                    ribbon = [streamer(i/5, 0), streamer((i+1)/5, 0), streamer((i+1)/5, .091), streamer(i/5, .091)]
                    m.face(ribbon, "d3b16d")
                    m.face(ribbon[::-1], "af8658")

    # Altar of Thought. Floating chips sweep around the point of stillness.
    for i in range(4):
        drum(0, .072, .122+.089*i, .102, 1.204-.106*i, m.pick(pale), 24)
    for i in range(16):
        a = (i+.5)*tau/16
        drum(.671*cos(a), .072+.671*sin(a), .478, .04, .084, brass, 5)
    for i in range(10):
        a = i*tau/10
        x, z = .856*cos(a), .072+.856*sin(a)
        h = .549 if z > .54 else .782
        pillar(x, z, .482, h, .081, style.wall)
        drum(x, z, .48+h, .062, .114, brass, 6)
    with finish("Alloy"):
        m.strip((0, .46, .072), (0, 1.051, .072), jade,
                [(0, .458), (.155, .419), (.269, .267), (.841, .277), (1, .401)], 12)
        drum(0, .072, 1.044, .07, .442, brass, 12)
    # A bronze cradle carries the clear upper hemisphere. The shadow of
    # the bowl cools the glass below its equator and darkens the lower rim.
    def lens(i, j):
        angle = j*tau/16
        radius = .401*sin(i*tau/16)
        return radius*cos(angle), 1.691-.401*cos(i*tau/16), .072-radius*sin(angle)

    bands = ("342547", "493158", "583672", "69408b", "7a4aa3", "8253b1", "935fac", "ab85c5")
    for i, tint in enumerate(bands):
        with finish("Glow" if i >= 3 else "Alloy"):
            for j in range(16):
                face = [lens(i, j), lens(i, j+1), lens(i+1, j+1), lens(i+1, j)]
                m.face(face, tint, .78+.21*cos(.3927*j-.83))

    with finish("Alloy"):
        m.strip((0, 1.101, .072), (0, 1.492, .072), "597066",
                [(0, .279), (.33, .237), (.57, .284), (1, .419)], 12)
        for k in range(8):
            a = (k+.5)*tau/8
            def brace(r, y):
                return r*cos(a), y, .072+r*sin(a)
            m.beam(brace(.334, 1.107), brace(.449, 1.459), .067, brass)
            m.beam(brace(.449, 1.459), brace(.419, 1.68), .054, brass)
            m.beam(brace(.419, 1.68), brace(.354, 1.913 if k%2 else 1.837), .038, brass)
            m.rod(brace(.409, 1.663), brace(.471, 1.663), .045, "cab57d", 6)
        for k in range(16):
            p, u = lens(4, k), lens(4, k+1)
            m.beam(p, u, .038, brass)

    for i in range(11):
        a = i*tau/11
        m.stone(.713*cos(a), 1.576+.277*cos(a+.35), .072+.713*sin(a), m.rand(.048, .11),
                m.rand(.08, .163), m.pick(pale), n=5)


def dragon_utopia_town():
    """Empty perches carved into a terraced granite cliff. Only the hoard carries light."""
    from site_architecture import hip_roof, utopia as style

    firstborn_terrace("5d5a50")
    granite = ("464a53", "565966", "646669", "524f4f", "737679", "515360")
    lichens = ("7f815a", "6e734e", "956e4e")
    patina, bronze, soot = "496960", "9c7e4c", "211f24"

    def outcrop(x, y, z, r, h):
        dx = m.rand(-.19, .23)*r
        m.strip((x, y, z), (x+dx, y+h, z-.148*r), m.pick(granite),
                [(0, r), (.55, .914*r), (.887, .764*r), (1, .426*r)], 7, m.rand(0, .6), .139)
        for side in (-1, 1):
            m.strip((x+.41*r*side, y, z+.512*r), (x+.66*r*side+dx, y+.91*h, z+.42*r),
                    m.pick(granite), [(0, .539*r), (.716, .412*r), (1, .165*r)], 5, .3, .128)
        m.rubble(x+dx+.184*r, y+h-.113*r, z-.042*r, .29*r, .153*r, m.pick(lichens))

    def cavern(x, y, z, r, vault=False):
        # A deeply recessed, fire-blackened tunnel. The archivolts lie in the same beds as the cliff.
        m.box(x, y, z-.748, 2.48*r, 1.569*r, .462, soot)
        m.box(x, y+1.525*r, z-.439, 2.523*r, .252*r, 1.047, style.foot, .032)
        for i in range(8):
            u = x+(i-3.5)*.303*r
            m.box(u, y+1.652*r, z-.274, .339*r, m.rand(.147, .276), m.rand(.695, .88), m.pick(granite), .071)
            m.rubble(u, y+1.809*r, z-.093, .146, .153, m.pick(granite))
            if i%2 == 0:
                m.rubble(u+.077, y+1.814*r, z+.028, .092, .081, m.pick(lichens))
        m.box(x, y+.018, z-.211, 1.566*r, .011, .772, "13141b")
        m.box(x, y, z-.266, 1.71*r, 1.317*r, .072, "100f14")
        for sign in (-1, 1):
            m.box(x+sign*r, y, z-.211, .496*r, .936*r, .821, style.foot, .038)
            for i in range(4):
                m.box(x+sign*.967*r, y+i*.196*r, z+.09, .376*r, .201*r, .229, m.pick(granite), .049)
            taper((x+1.193*r*sign, y, z+.163), (x+1.208*r*sign, y+1.281*r, z+.06),
                  .151, .08, m.pick(granite), 7)
            for i in range(5):
                m.rubble(x+1.144*r*sign, y+.176*i, z+.159, .143, .208, m.pick(granite))
        for i in range(13):
            def ring(a, radius, depth):
                return x+radius*r*cos(a), y+(.745+.831*radius*sin(a))*r, z+depth
            a, b = tau*i/26, tau*(i+1)/26
            for depth, radius, width, colour in ((-.267, 1.032, .457, "39363d"),
                                                  (.034, .987, .32, m.pick(granite)),
                                                  (.153, .839, .133, style.wall)):
                m.beam(ring(a, radius, depth), ring(b, radius, depth), width*r, colour, 1.56)
        # Shelf with chipped lip, claw-scored stone and a shattered parapet.
        m.box(x, y-.132, z-.179, 2.646*r, .156, 1.315, style.foot)
        for j in range(9):
            m.box(x+(j-4)*.286*r, y-.149, z+.477, .295*r, m.rand(.13,.21), m.rand(.18,.342),
                  m.pick(granite), .079)
        for j in range(3):
            u = x-.391*r+.08*j
            m.beam((u, y+.035, z+.127), (u+.089, y+.036, z+.379), .028, soot)
        if not vault:
            return

        # The bronze doors sit ajar. The light is reflected from the hoard, never from fire.
        with finish("Alloy"):
            for sign in (-1, 1):
                for i in range(5):
                    a = .303+.091*i
                    z0 = z+.244-.386*a
                    h = r*(1.337-.667*a*a)
                    m.box(x+sign*r*a, y, z0, .11*r, h, .065, patina)
                    for j in (.158, .551, .947):
                        m.box(x+sign*r*a, y+j*r, z0+.039, .112*r, .044, .049, bronze)
                    if i in (0, 4):
                        m.box(x+sign*r*a, y, z0+.027, .032, h, .037, bronze)
                for j in range(5):
                    m.rod((x+sign*.349*r, y+.163+.144*j, z+.116),
                          (x+sign*.349*r, y+.163+.144*j, z+.154), .029, bronze, 6)
        for i in range(19):
            u = m.rand(-.31, .31)
            depth = m.rand(-.31, .177)
            m.rubble(x+u, y+.016, z+depth, .141, .231-.288*depth, m.pick(("a37938", bronze, "c1a060")))
        with finish("Glow"):
            for i in range(16):
                u, v = m.rand(-.187, .187), m.rand(-.218, .127)
                drum(x+u, z+v, y+.192-.261*v, .05, .044, style.light, 6)

    # Granite massif, stepped back to make landing places under each cave.
    for i in range(6):
        x = -.76+.524*i
        outcrop(x, .097, -2.226, .574, m.rand(2.608, 3.287))
    for sign, x in ((-1, -.755), (1, 2.272)):
        for i in range(4):
            outcrop(x+.043*i*sign, .054, -1.785+.532*i, .449, 2.79-.286*i)
    m.box(.693, .131, -1.321, 3.207, 1.103, 1.857, style.foot)
    m.box(1.719, .123, -.374, 1.484, 1.168, 1.451, style.foot)
    for i in range(4):
        outcrop(2.632, .044, -.277+.414*i, .39, 1.451-.171*i)
    for i in range(3):
        outcrop(.805, .051, -.177+.402*i, .271, 1.122-.08*i)
    cavern(1.706, .29, .916, .683, True)
    cavern(-.051, 1.295, -.511, .617)
    cavern(1.529, 1.482, -.425, .704)
    cavern(.731, 2.488, -1.248, .469)
    for i in range(11):
        m.box(-.684+.103*i, .105, 1.043-.103*i, .579, .112*(i+1), .154, m.pick(granite), .018)
        m.box(-.963+.103*i, .105, 1.043-.103*i, .107, .112*(i+2), .151, style.wall, .038)
    for i in range(9):
        m.box(-.861, 1.271, -.172-.113*i, .376, .136*(i+1), .146, style.wall)

    # The ridge itself forms a weather-beaten profile with a split jaw and paired swept horns.
    m.strip((1.649, 3.02, -2.143), (-.238, 3.412, -1.044), "61636b",
            [(0, .663), (.433, .562), (.591, .403), (.913, .291), (1, .208)], 8, .324, .079)
    m.strip((.685, 3.247, -1.58), (-.318, 3.253, -.947), "777476",
            [(0, .303), (.551, .237), (1, .131)], 6, .28, .095)
    for i in range(5):
        a = -.193+i*.079
        taper((a, 3.257, -.919-.034*i), (a-.028, 3.107, -.955-.029*i), .054, .007, "aba392", 4)
    for sign in (-1, 1):
        m.stone(.436+.135*sign, 3.421, -1.432+.337*sign, .243, .184, m.pick(granite))
        taper((.573+.188*sign, 3.548, -1.569+.291*sign),
              (1.479+.223*sign, 4.137, -2.086+.457*sign), .207, .021, "787875")
        for i in range(4):
            a = .717+.213*i
            taper((a, 3.446, -1.644+.328*sign), (a+.411, 3.893-.069*i, -1.697+.464*sign),
                  .166, .013, m.pick(granite), 5)
    m.rod((.531, 3.459, -1.075), (.514, 3.464, -1.033), .073, soot, 6)

    # A shattered stone effigy on the other side of the cleft. Its torn wing has lost its tip.
    for i in range(4):
        outcrop(-2.086+.389*cos(i*tau/4), .099, -1.526+.396*sin(i*tau/4),
                .548, 1.932+.24*sin(i*tau/4))
    x, z = -2.085, -1.509
    drum(x, z, 1.952, .236, .48, style.wall, 8)
    m.strip((x, 2.135, z), (x+.403, 3.312, z+.107), "777672",
            [(0, .246), (.333, .297), (.641, .177), (1, .091)], 7, .14, .092)
    m.strip((x+.296, 3.247, z+.101), (x+.862, 3.276, z+.311), "878680",
            [(0, .111), (.34, .153), (1, .074)], 6, .321, .033)
    for sign in (-1, 1):
        taper((x+.442, 3.33, z+.15+.067*sign), (x+.23, 3.573, z+.179*sign), .061, .01, style.wall)
        m.beam((x, 2.546, z), (x+.279, 2.227, z+.271*sign), .104, style.wall)
        m.box(x+.304, 2.16, z+.272*sign, .201, .08, .111, style.wall)
        elbow = (x-.191, 3.327 if sign > 0 else 3.127, z+.367*sign)
        base = (x+.065, 2.651, z+.092*sign)
        m.rod(base, elbow, .089, style.wall, 5)
        for i in range(5):
            tip = (x-.725+.193*i, 2.862-.189*i+.142*(i%2), z+(.686-.112*i)*sign)
            if i:
                m.face([elbow, last, tip], style.wall)
                m.face([elbow, tip, last], style.wall)
            taper(elbow, tip, .054, .018, style.trim, 4)
            last = tip

    # The keepers' hamlet huddles below the crag. No lamps or lit windows.
    for x, z, w, h in ((-2.263, -.394, .631, 1.429), (-1.542, -.291, .588, .609),
                      (-2.396, .515, .68, .557), (-1.536, .552, .595, .512)):
        m.box(x, .118, z, w, h, .583, "918771")
        m.box(x, .118, z, w+.064, .139, .655, style.foot)
        m.box(x, .15, z+.296, .169, .364, .024, soot)
        for sign in (-1, 1):
            m.box(x+sign*.199, h*.637, z+.294, .064, .124, .033, shadow)
            m.box(x+sign*w*.487, .142, z+.292, .052, h, .062, style.trim)
        if h > 1:
            m.box(x, h-.23, z, w+.104, .084, .712, style.wall)
            for i in (-1, 0, 1):
                m.box(x+.164*i, h-.147, z+.295, .101, .224, .054, soot)
        hip_roof(style, x, z, w-.025, .537, h+.105, .502 if h > 1 else .27, "55565a")

    # Dry-stone cottages gather behind a break in the hillside.
    for i in range(4):
        a = i*tau/4
        outcrop(-1.296+.19*cos(a), .047, -1.834+.502*sin(a), .226, m.rand(1.184, 1.871))
    for i in range(8):
        m.box(-2.482+.227*i, .116, .919, .212, m.rand(.176, .341), .184, m.pick(granite), .052)
    for x, z in ((-2.717, -.593), (-1.297, .779), (2.454, 1.331)):
        # Wind-bent pines. The leeward side holds most of the living branches.
        m.strip((x, .128, z), (x+.218, 1.109, z-.268), m.bark,
                [(0, .079), (.417, .052), (1, .014)], 5)
        for j in range(6):
            a = j*tau/6
            b = (x+.234+.184*cos(a), .699+.081*j, z-.118+.182*sin(a))
            taper((x+.087, .472+.078*j, z-.141), b, .029, .013, m.bark, 4)
            with finish("Earth"):
                m.stone(b[0], b[1]-.052, b[2], .212-.012*j, .173, m.pick(("454d32", "3c483b", "4c573e")), n=6)

    # Old dragon vertebrae lie broken along the eastern ledge.
    for i in range(10):
        x, z = 1.22+.177*i, 1.872-.041*i+.18*sin(i*.579)
        width = .16-.009*i
        m.strip((x-.069, .233, z), (x+.084, .266, z-.02), "b7aa8e",
                [(0, width), (.463, width*.68), (1, width)], 6)
        taper((x, .261, z), (x+.092, .258+width*2.39, z-.058), .068, .013, bone, 5)
        for sign in (-1, 1):
            elbow = x+.046, .194+width, z+sign*width*1.632
            taper((x, .261, z), elbow, .047, .035, "bca78b", 5)
            if (i+sign)%3:
                taper(elbow, (x+.121, .139, z+sign*width*1.964), .032, .01, bone, 5)
    for j in range(5):
        for i in range(-1, 2):
            m.box(.301*i, .116, .921+j*.206, .299, .036, .196, m.pick(granite), .029)

    # Crossing ribs in granite shoes, set back from the southernmost tile.
    for sign in (-1, 1):
        m.box(sign*.898, .112, 1.788, .465, .351, .516, style.foot, .051)
        m.box(sign*.898, .417, 1.788, .504, .096, .562, style.wall, .029)
        for j in range(2):
            def rib(t):
                return (sign*(.879-.382*t-.76*t*t), .463+(1.542-.341*j)*(1.56*t-.56*t*t),
                        1.596+.29*j+.068*sign*t)
            for i in range(7):
                taper(rib(i/7), rib((i+1)/7), .109-.013*i, .106-.013*i, bone, 7)
        for i in range(5):
            m.box(sign*(1.016+.219*i), .126, 2.281, .223, m.rand(.197, .388), .273, m.pick(granite), .049)

    # Small sheltered spring under the village and weather-stained talus.
    with finish("Earth"):
        m.strip((-2.031, .116, 1.536), (-2.031, .174, 1.536), "41636c",
                [(0, .671), (1, .639)], 14, .091, .019, .736)
    for i in range(17):
        a = i*tau/17
        m.rubble(-2.031+.631*cos(a), .113, 1.536+.439*sin(a), .167, m.rand(.147, .319), m.pick(granite))
    for sign in (-1, 1):
        for i in range(12):
            u, v = m.rand(.879, 1.661)*sign, m.rand(2.48, 2.712)
            m.rubble(u, .113, v, .186, m.rand(.123, .282), m.pick(granite))
            with finish("Earth"):
                m.stone(u+.121, .106, v+.082, .112, .156, m.pick(lichens), n=5)
