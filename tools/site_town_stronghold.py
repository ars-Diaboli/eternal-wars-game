"""Stronghold town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bone, curtain, drum, lantern, shadow, stronghold, taper
from site_art import finish, m


def stronghold_stockade():
    # A dusty, cut-back mesa. The two lips curl in behind the visiting rider.
    edge = [(.65, 1.964), (.65, 3.14), (1.51, 3.14), (3.15, 1.52), (3.15, -1.52),
            (1.52, -3.15), (-1.52, -3.15), (-3.15, -1.52), (-3.15, 1.52),
            (-1.51, 3.14), (-.65, 3.14), (-.65, 1.964)]
    with finish("Earth"):
        for i in range(len(edge)):
            a, b = edge[i-1], edge[i]
            p, q = (a[0], .121, a[1]), (b[0], .121, b[1])
            pivot = (0, .188, 0)
            if i == 2 or i == 10:
                pivot = (.65 if i == 2 else -.65, .121, 1.964)
            if i in (1, 11):
                continue
            m.face([p, q, pivot], "96714e", m.rand(.88, 1.14))
            m.face([q, p, (a[0], -.52, a[1]), (b[0], -.52, b[1])], "77533c")
        for s in (-1, 1):
            m.face([(s*.65, .121, 1.964), (s*1.51, .121, 3.14), (0, .188, 0)][::s], "926d4b")
            m.face([(s*.65, .121, 1.964), (s*.65, -.52, 1.964),
                    (s*.65, -.52, 3.14), (s*.65, .121, 3.14)][::s], "77533c")
        # A scalloped berm and coarse, churned wagon ruts break up the fence line.
        for s in (-1, 1):
            for i in range(16):
                x = (1.1+.122*i)*s
                z = min(3.008, 4.331-abs(x))
                m.rubble(x, .099, z, m.rand(.083, .157), m.rand(.118, .231),
                         m.pick(("a47a55", "765740", "91704e")))
            for i in range(9):
                z = 1.681-.159*i
                m.rubble(s*.292, .122, z, .112, .066, "634633", 1.74)
        for i in range(57):
            u, v = m.rand(-2.51, 2.51), m.rand(-2.55, 1.83)
            if abs(u)+abs(v)<4.21:
                m.rubble(u, .127, v, m.rand(.081, .229), m.rand(.092, .227),
                         m.pick(("a58260", "776c48", "907557")))
    path = [(1.12, 2.776), (1.647, 2.776), (2.86, 1.513), (2.86, -1.428),
            (1.488, -2.849), (-1.465, -2.849), (-2.887, -1.458), (-2.887, 1.462),
            (-1.638, 2.776), (-1.12, 2.776)]
    with finish("Timber"):
        for a, b in zip(path, path[1:]):
            curtain(stronghold, a, b, .578 if a[1] > 1.51 else .824)
    # Iron-strapped timbers across the stockade door.
    for i in range(12):
        x = (i-5.5)*.11
        m.box(x, .123, 1.808, .106, 1.076-.285*abs(x)+m.rand(-.023, .039), .141,
              m.pick((m.timber, m.post, m.plank)))
    for s in (-1, 1):
        for h in (.293, .869):
            m.box(s*.337, h, 1.889, .624, .071, .049, m.iron)
        m.beam((s*.092, .337, 1.884), (s*.62, .891, 1.884), .068, m.post)
        m.rod((s*.093, .601, 1.892), (s*.093, .601, 1.964), .055, m.brass)
        m.beam((s*.657, .467, 1.804), (s*1.252, .467, 2.663), .179, m.bark)
        stronghold_watch(s*1.09, 2.254)


def stronghold_hide(x, y, z, width, length, tint):
    """The wet edge of the hide hangs in folds. Torn tails catch the wind."""
    def knot(i, f):
        t = i/8
        return (x+width*((t-.5)*(1-.19*f)+.122*f*f), y-length*f-.046*sin(t*tau/2),
                z+.048*sin(t*tau*2.7)+.043*f)
    m.beam((x-.65*width, y, z), (x+.65*width, y, z), .041, m.post)
    for i in range(8):
        a, b = knot(i, 0), knot(i+1, 0)
        c, d = knot(i+1, .779), knot(i, .779)
        m.face([a, d, c, b], tint, m.rand(.81, 1.17))
        m.face([d, knot(i+.5, m.rand(.829, 1.132)), c], tint)


def stronghold_watch(x, z):
    for i in range(8):
        a = i*tau/8
        u, v = cos(a), sin(a)
        taper((x+.391*u, .072, z+.391*v), (x+.257*u, 1.272, z+.257*v),
              .079, .06, m.pick((m.post, m.timber)), 5)
        if i%2:
            drum(x+.277*u, z+.277*v, 1.167, .541, .047, m.post, 5)
        for h in (.43, .995, 1.352):
            r = .291 if h > 1 else .371
            m.rod((x+r*u, h, z+r*v), (x+r*cos(a+tau/8), h, z+r*sin(a+tau/8)), .038, m.oak, 4)
    drum(x, z, .102, .941, .284, m.post, 8)
    for i in range(11):
        a = i*tau/11
        taper((x+.369*cos(a), .083, z+.369*sin(a)), (x+.289*cos(a), 1.14, z+.289*sin(a)),
              .084, .074, m.pick((m.timber, m.post, m.bark)), 5)
    drum(x, z, 1.061, .128, .401, m.timber, 8)
    stronghold_hide(x, 1.063, z+.346, .48, .624, "904333")
    stronghold_skin(x, z, 1.691, .443, .257, "725036", 10)
    lantern(x, 1.187, z+.046, .088, stronghold.light)


def stronghold_skin(x, z, height, radius, rise, colour, count):
    """Stitched hide panels, bent spars and a short collar at the smoke hole."""
    def point(a, t):
        r = radius*(.148+.852*(1-t)**1.39)
        return x+r*cos(a), height+rise*t+.028*sin(3*a), z+r*sin(a)
    for i in range(count):
        a, b = i*tau/count, (i+1)*tau/count
        tint = m.rand(.783, 1.222)
        for lo, hi in ((0, .39), (.39, 1)):
            m.face([point(a, lo), point(a, hi), point(b, hi), point(b, lo)], colour, tint)
        m.face([point(a, 0), (x+radius*.974*cos((a+b)/2), height-m.rand(.056, .116),
                              z+radius*.974*sin((a+b)/2)), point(b, 0)], colour, tint*.73)
        if i%2 == 0:
            m.rod(point(a, 0), point(a, .39), .022, m.post, 4)
            m.rod(point(a, .39), point(a, 1), .019, m.timber, 4)
    drum(x, z, height+rise-.041, .072, radius*.144, m.bark, 8)
    drum(x, z, height+rise+.031, .005, radius*.117, shadow, 8)


def stronghold_yurt(x, z, r, h, tint):
    # The poles are driven wide of the wall, leaving a gap for the door.
    drum(x, z, .129, h-.111, .792*r, tint, 12)
    stronghold_skin(x, z, h, r, .657*r, tint, 14)
    for i in range(9):
        a = (i+.5)*tau/9
        if sin(a)>.92:
            continue
        taper((x+r*cos(a), .119, z+r*sin(a)), (x+.822*r*cos(a), h, z+.822*r*sin(a)),
              .048, .029, m.post, 5)
        # Ropes and short pegs take the strain of the skirt.
        m.rod((x+.89*r*cos(a), h, z+.89*r*sin(a)),
              (x+1.092*r*cos(a), .149, z+1.092*r*sin(a)), .016, m.oak, 4)
    for i in range(11):
        a, b = i*tau/11, (i+1)*tau/11
        m.rod((x+.789*r*cos(a), h*.704, z+.789*r*sin(a)),
              (x+.789*r*cos(b), h*.704, z+.789*r*sin(b)), .025, m.bark, 4)
    m.box(x, .143, z+.784*r, .551*r, h-.222, .043, shadow)
    for s in (-1, 1):
        m.beam((x+s*.381*r, .119, z+.855*r), (x+s*.24*r, h, z+.796*r), .07, m.post)
    lantern(x, .256, z+.843*r, .067, stronghold.light)


def stronghold_lodge():
    # Ridge lodge behind a second fence on a thrust of red sandstone.
    x, z = 1.051, -1.367
    with finish("Earth"):
        first = len(m.faces)
        m.stone(x, .052, z, 1.434, .911, "8e6144", .761, 10)
        for i in range(15):
            a = i*tau/15
            m.stone(x+1.271*cos(a), .048, z+1.198*sin(a), .331, m.rand(.391, .884),
                    m.pick(("7c5743", "946549", "a2724e")), .853, 6)
        # Recess the cut face behind the broad steps.
        for poly, _, _ in m.faces[first:]:
            for p in poly:
                if abs(p[0]-x)<.604:
                    p[2] = min(-.468, p[2])
    for s in (-1, 1):
        for i in range(6):
            u = x+s*(.463+.148*i)
            taper((u, .471, -.397), (u, m.rand(1.18, 1.568), -.308), .099, .012, m.post)
        m.box(x+s*.645, .652, z, .623, .823, 1.63, m.post)
        for j in range(6):
            v = z-.891+.351*j
            crown = 2.525-.139*sin(j*.611)
            a, b, c = (x+s*1.146, 1.617, v), (x+s*.521, 1.966, v), (x, crown, v)
            m.rod((x+s*1.075, .577, v), (x+s*.952, 1.793, v), .067, m.timber, 5)
            m.rod(a, b, .052, m.post, 5)
            m.rod(b, c, .055, m.post, 5)
            if j:
                for u, w, p, q in ((a, b, prev[0], prev[1]), (b, c, prev[1], prev[2])):
                    m.face([u, w, q, p][::-s], m.pick(("976046", "744838", "9c6856")))
            prev = a, b, c
    m.box(x, .709, -.609, 1.876, .958, .135, m.bark)
    m.face([(x-.971, 1.582, -.553), (x+.971, 1.582, -.553), (x, 2.532, -.553)], "81533d")
    m.box(x, .795, -.531, .668, .804, .077, shadow)
    for i in range(8):
        u = x+(i-3.5)*.084
        m.box(u, .841, -.473, .077, .739, .059, m.pick((m.post, m.bark)))
    for h in (.941, 1.435):
        m.box(x, h, -.423, .766, .067, .055, m.iron)
    for s in (-1, 1):
        m.rod((x+s*.383, .786, -.493), (x+s*.383, 1.776, -.493), .069, m.timber, 5)
        lantern(x+s*.426, 1.281, -.383, .097, stronghold.light)
    for j in range(6):
        m.box(x, .119, .479-j*.169, .688, .163+j*.112, .188, m.timber)
    for s in (-1, 1):
        m.rod((x+s*.963, .618, -.499), (x+s*.407, 3.622, -.733), .082, m.timber, 7)
        m.rod((x+s*.473, 3.377, -.662), (x+s*.883, 1.309, -2.046), .073, m.bark, 6)
        for h in (1.789, 2.443, 3.176):
            drum(x+s*(1.076-.186*h), -.476-.068*h, h, .088, .112, m.oak, 6)
        stronghold_hide(x+s*.711, 1.976, -.359, .309, .837, "8a3c2a")
    m.beam((x-1.026, 3.048, -.655), (x+1.026, 3.048, -.655), .122, m.bark)
    # Bleached cranium. A long cleft muzzle and raised orbital ridges surround deep sockets.
    m.strip((x, 2.323, -.076), (x, 3.41, -.461), bone,
            [(0, .144), (.324, .233), (.581, .319), (.711, .438), (.923, .391), (1, .212)], 13, aspect=.782)
    for s in (-1, 1):
        # Ovoid orbits set deep behind a weathered ring of bone.
        for i in range(12):
            def orbit_rim(j, r, depth):
                a = j*tau/12
                return (x+s*(.235+r*cos(a)), 3.031+r*(.896*sin(a)+.195*cos(a)),
                        depth-.51*r*cos(a)-.28*r*sin(a))
            a, b = i, i+1
            m.face([orbit_rim(a, .184, -.091), orbit_rim(b, .184, -.091),
                    orbit_rim(b, .124, .006), orbit_rim(a, .124, .006)][::s], bone, .816)
            m.face([orbit_rim(a, .124, .006), orbit_rim(b, .124, .006),
                    orbit_rim(b, .105, -.031), orbit_rim(a, .105, -.031)][::s], "927658")
            m.face([orbit_rim(a, .105, -.031), orbit_rim(b, .105, -.031),
                    orbit_rim(a, 0, -.046)][::s], shadow)
        m.beam((x+s*.037, 3.083, -.069), (x+s*.39, 3.227, -.159), .088, bone)
        m.beam((x+s*.37, 3.063, -.118), (x+s*.17, 2.674, .022), .084, bone)
        m.beam((x+s*.066, 2.367, .057), (x+s*.084, 2.682, .022), .067, shadow)
        for i in range(3):
            taper((x+s*(.056+i*.049), 2.411, .044), (x+s*(.054+i*.051), 2.229+.031*i, .066),
                  .039, .017, bone, 5)
        points = [(.312, 3.156, -.462, .189), (.648, 3.087, -.436, .167), (.986, 3.117, -.393, .131),
                  (1.166, 3.298, -.347, .112), (1.228, 3.529, -.281, .076), (1.109, 3.843, -.166, .014)]
        for i, (a, b) in enumerate(zip(points, points[1:])):
            u = (x+s*a[0], a[1], a[2])
            v = (x+s*b[0], b[1], b[2])
            taper(u, v, a[3], b[3], bone, 9)
            if i in (0, 2):
                m.strip(u, v, "98815c", [(.2, a[3]*1.046), (.373, a[3]*1.029)], 9)


def stronghold_roost():
    # An improvised forge under a scavenged arch, roost and access ladder above.
    x, z = -1.765, -1.731
    for i in range(7):
        a = i*tau/7
        m.stone(x+.528*cos(a), .04, z+.487*sin(a), .467, 1.497+.21*cos(a),
                m.pick(("785743", "916249", "856a53")), .914, 7)
    m.box(x, .123, -.921, .91, .491, .107, shadow)
    m.rod((x, .571, -.99), (x, .571, -.883), .432, shadow, 13)
    m.arch(x, .576, -.861, .469, 11, m.granite, .146)
    for s in (-1, 1):
        m.box(x+s*.457, .16, -.869, .16, .465, .175, m.pick(m.granite))
        for t in (-1, 1):
            m.rod((x+.406*s, .748, z+t*.393), (x+.307*s, 2.337, z+.306*t), .068, m.post, 5)
            m.beam((x-.396*s, 1.283, z+.411*t), (x+.293*s, 2.248, z+.331*t), .074, m.timber)
        m.rod((x+.362*s, 2.125, z-.453), (x+.362*s, 2.125, z+.449), .061, m.timber, 5)
        m.beam((x+.573, .203, z+.731+.101*s), (x+.307, 2.236, z+.427+.101*s), .046, m.oak)
    for i in range(11):
        m.box(x+.553-.023*i, .334+i*.178, z+.724-.029*i, .04, .041, .217, m.plank)
    drum(x, z, 2.171, .143, .627, m.bark)
    for i in range(33):
        a = i*2.4
        y = 2.251+i*.011
        m.rod((x+.556*cos(a), y, z+.556*sin(a)),
              (x+.728*cos(a+1.336), y+.064, z+.728*sin(a+1.336)), m.rand(.029, .059),
              m.pick((m.timber, m.post, m.bark)), 4)
    m.box(x, .162, -.779, .648, .181, .242, m.iron)
    for i in range(11):
        lantern(x+m.rand(-.218, .218), .328, -.784+m.rand(-.061, .049), m.rand(.061, .142), "ff822e")
    for j in range(7):
        m.box(x-.399, .893+j*.142, z+.565, .28, .141, .29, m.pick(m.granite), .043)
    m.box(x-.399, 1.886, z+.565, .336, .083, .336, m.pick(m.granite))
    m.box(x-.399, 1.968, z+.565, .234, .008, .234, shadow)


def stronghold_town():
    stronghold_stockade()
    stronghold_lodge()
    stronghold_roost()
    # Proving Ring. Scuffed earth drops below the level of the spectators.
    x, z = -1.629, .829
    with finish("Earth"):
        drum(x, z, .043, .171, .932, "b1865e", 20)
        drum(x, z, .21, .018, .741, "a37952", 17)
    for i in range(23):
        a = (i+1)*tau/24
        u, v = cos(a), sin(a)
        taper((x+.869*u, .088, z+.869*v), (x+.981*u, m.rand(.561, .907), z+.981*v),
              .074, .017, m.pick((m.timber, m.post)), 5)
        if i:
            for h in (.344, .496):
                m.rod((x+.934*u, h, z+.934*v),
                      (x+.934*cos(a-tau/24), h, z+.934*sin(a-tau/24)), .036, m.post, 4)
    # Elevated platform of war drums under a torn ochre standard.
    for j in range(6):
        m.box(-.535, .492, -.901+j*.111, 1.334, .078, .109, m.timber)
    for s in (-1, 1):
        for t in (-1, 1):
            m.rod((-.535+s*.546, .093, -.616+t*.251), (-.535+s*.546, .508, -.616+t*.251),
                  .053, m.post, 5)
        m.rod((-.535+s*.324, .57, -.863), (-.535+s*.307, 2.137, -.892), .041, m.post, 5)
    stronghold_hide(-.535, 2.078, -.831, .671, .903, "aa412b")
    for j in (-1, 0, 1):
        x = -.535+.424*j
        a, b = (x, .711, -.737), (x, .916, -.429)
        m.strip(a, b, m.post, [(0, .166), (.63, .219), (1, .216)], 10)
        m.strip(a, b, m.iron, [(.787, .222), (.921, .226)], 10)
        m.strip(a, b, "ddba87", [(1, .222), (1.076, .21)], 10)
        for i in range(7):
            t = i*tau/7
            m.rod((x+.167*cos(t), .709+.134*sin(t), -.737-.095*sin(t)),
                  (x+.226*cos(t+.383), .916+.171*sin(t+.383), -.429-.131*sin(t+.383)),
                  .017, m.iron, 4)
        # Crossed lashings at the rim and a rawhide patch on the striking surface.
        m.strip(a, b, "a77c51", [(1.076, .071), (1.091, .065)], 9)
        for i in range(12):
            t = i*tau/12
            m.rod((x+.207*cos(t), .934+.171*sin(t), -.409-.116*sin(t)),
                  (x+.207*cos(t+tau/12), .934+.171*sin(t+tau/12), -.409-.116*sin(t+tau/12)),
                  .017, m.post, 4)
    stronghold_yurt(2.033, .547, .71, .863, "c49864")
    stronghold_yurt(1.967, 1.684, .546, .677, "8c5338")
    stronghold_yurt(.836, 1.164, .537, .713, "af8054")
    for x, z in ((-1.583, 2.208), (-1.763, 2.413), (1.572, 2.362), (1.397, .269)):
        m.barrel(x, z, .116, .117)
