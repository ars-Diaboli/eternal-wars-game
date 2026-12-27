"""Haven town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bone, drum, gate, haven, lancet, lantern, orbit, shadow, sunburst, taper
from site_art import finish, m


def haven_town():
    """The last lit citadel rises above a working parish, a forge and a drill yard."""
    from site_gothic import creeper

    slate = ("3d4651", "505962", "465361", "555862", "40464a")
    tile = ("915b46", "94563d", "855442", "aa7552", "83513c")
    ashlar = ("948e83", "a19d93", "a59c89", "8e887f")
    brass = "bd873a"
    stone, coping = "9d978c", "b6ac98"

    def haven_shingled(x, z, width, depth, h, rise, colours, rows, across=False):
        # Break the bond at every course. Projecting tails cast a dark reveal.
        def point(u, t, lift=0):
            a, b = u, side*depth*.5*t
            return (x+b if across else x+a, h+rise*(1-t)+lift, z+a if across else z+b)
        for side in (-1, 1):
            order = -side if across else side
            for j in range(rows):
                a, b = j/rows, (j+1)/rows
                u = -width/2
                while u < width/2-.001:
                    end = min(width/2, u+(.079 if j%2 and u == -width/2 else m.rand(.14, .227)))
                    if end > width/2-.05:
                        end = width/2
                    gap = m.rand(.017, .031)
                    p, q = point(u, b, gap), point(end, b, gap)
                    tint = m.pick(colours)
                    m.face([point(u, a), p, q, point(end, a)][::order], tint, m.rand(.88, 1.14))
                    m.face([p, point(u, b, -.008), point(end, b, -.008), q][::order], tint, .55)
                    u = end
            m.beam(point(-width/2, 1), point(width/2, 1), .063, m.bark)
            for s in (-1, 1):
                m.beam(point(s*width/2, 0), point(s*width/2, 1), .061, m.post)
        m.beam(point(-width/2, 0), point(width/2, 0), .078, colours[0])

    def haven_flag(x, z, y, length):
        m.rod((x, y-.061, z), (x, y+.389, z), .021, m.iron, 5)
        def cloth(t, u):
            return (x+length*t, y+.338-.186*u-.057*t+.042*sin(t*tau),
                    z+.116*sin(t*tau*.83)+.028*t*u)
        for i in range(8):
            a, b = i/8, (i+1)/8
            for u, v, tint in ((0, .34, bone), (.34, .62, brass), (.62, 1, bone)):
                if i > 5 and tint == brass:
                    continue
                panel = [cloth(a, u), cloth(a, v), cloth(b, v), cloth(b, u)]
                m.face(panel, tint)
                m.face(panel[::-1], tint, .74)

    def haven_lookout(x, z, r, h, rise, colour=slate):
        # Projecting stone gallery on corbels above the battered foot.
        m.strip((x, 0, z), (x, h, z), stone,
                [(0, 1.14*r), (.29, r), (.76, r), (.84, 1.16*r), (1, 1.16*r)], 10, tau/20)
        drum(x, z, h*.822, .055, r*1.214, coping, 10)
        for j in range(10):
            a = tau*j/10
            u, v = sin(a), cos(a)
            if v > -.51:
                lancet(x+u*r*1.109, h*.858, z+v*r*1.109, .27*r, h*.113, "875634", a)
                m.box(x+u*r, h*.742, z+v*r, .082, .123, .081, m.pick(ashlar))
        for j in range(4):
            k = j/4
            m.strip((x, h+k*rise, z), (x, h+(k+.267)*rise, z), m.pick(colour),
                    [(0, r*1.409*(1-k)), (1, r*max(.047, .974-1.312*k))], 10)
        taper((x, h+rise-.041, z), (x, h+rise+.125, z), .037, .008, m.iron, 5)

    # Recessed gate; leave a full open riding lane between the angled cheek walls.
    path = [(1.025, 2.933), (1.652, 2.933), (2.933, 1.652), (2.933, -1.652),
            (1.652, -2.933), (-1.652, -2.933), (-2.933, -1.652), (-2.933, 1.652),
            (-1.652, 2.933), (-1.025, 2.933)]
    with finish("Earth"):
        for i in range(14):
            z = (i-6.5)*.417
            w = min(2.954, 4.423-abs(z))
            gap = .603 if i >= 11 else 0
            for s in (-1, 1):
                x = s*(w+gap)/2
                # Strip primitives clamp to ground; the terrace reaches below it on slopes.
                m.box(x, 0, z, w-gap, .134, .418, "645f40")
                for poly, _, _ in m.faces[-6:]:
                    for point in poly:
                        if point[1] == 0:
                            point[1] = -.52
    for (x, z), (u, v) in zip(path, path[1:]):
        height = .597 if z+v > 0 else .863
        length = ((u-x)**2+(v-z)**2)**.5
        for y, h, depth, tint in ((0, height, .279, stone), (height, .083, .327, coping),
                                  (.021, .221, .347, haven.foot)):
            m.beam((x, y+h/2, z), (u, y+h/2, v), h, tint, depth/h)
        count = round(length/.38)
        for i in range(count):
            t = (i+.5)/count
            a, b = x+t*(u-x), z+t*(v-z)
            m.box(a, height+.074, b, .214, .146, .246, m.pick(ashlar))
            if i%2 == 0 and min(abs(a), abs(b)) < 2.084:
                with finish("Earth"):
                    m.rubble(a*1.067, .019, b*1.067, .194, m.rand(.173, .299), m.pick(m.moss))
    gate(haven._replace(wall=stone, trim=coping, foot="756f65"))
    for s in (-1, 1):
        haven_lookout(1.025*s, 2.933, .284, .976, .382, tile)
        haven_lookout(2.933*s, 1.652, .287, 1.027, .419)
        haven_lookout(2.933*s, -1.652, .319, 1.329, .594)
    for i in range(9):
        for s in (-1, 1):
            m.box(.219*s, .113, 1.839-.234*i, .432, m.rand(.052, .083), .224, m.pick(ashlar))

    # North-east keep. Dark ledges emerge beneath the raised inner ward.
    m.box(.998, .1, -1.469, 2.846, .669, 2.033, "786f62")
    m.box(.998, .733, -1.469, 2.909, .139, 2.074, haven.foot)
    with finish("Earth"):
        for i in range(15):
            x = -.43+i*.202
            if abs(x-.338) < .476:
                continue
            m.stone(x, .109, -.441, m.rand(.231, .358), m.rand(.601, .922),
                    m.pick(("736f63", "807869", "666657", "6d693e")))
    for j in range(8):
        m.box(.348, .124, .329-.114*j, .786, .113+.09*j, .125, m.pick(ashlar))
    for x, z, r, h, rise in ((-.238, -1.728, .329, 2.533, .641), (2.04, -1.951, .426, 2.759, .818),
                              (1.986, -.775, .348, 1.971, .614), (-.087, -.78, .246, 1.659, .507)):
        haven_lookout(x, z, r, h, rise)
    haven_flag(2.04, -1.951, 3.557, .436)
    m.box(.917, .801, -1.516, 1.609, 2.175, 1.391, stone)
    for y, w, h in ((.837, 1.716, .157), (1.941, 1.663, .07), (2.614, 1.774, .106),
                    (2.72, 1.733, .329), (2.989, 1.822, .095)):
        m.box(.917, y, -1.516, w, h, w-.194, coping if h < .2 else stone)
    for i in range(9):
        for s in (-1, 1):
            m.box(.148+.192*i, 2.476, -1.516+s*.728, .107, .197, .149, m.pick(ashlar))
            m.box(.917+s*.811, 2.476, -2.19+.166*i, .166, .197, .104, m.pick(ashlar))
        lancet(.188+i*.181, 2.789, -.744, .082, .176, "634434")
    for s in (-1, 1):
        for i in range(7):
            m.box(.917+s*.742, 1.039+i*.214, -.858, .161, .209, .159, m.pick(ashlar))
        for y in (1.338, 2.028):
            for i in (-1, 1):
                lancet(.917+s*(.459+.083*i), y, -.816, .113, .362, haven.light)
                lancet(.917+.804*s, y, -1.52+.32*i, .118, .389, haven.light, s*tau/4)
    for j in range(5):
        a, b = j/5, (j+1)/5
        m.strip((.917, 3.052+.757*a, -1.516), (.917, 3.078+.757*b, -1.516),
                m.pick(slate), [(0, 1.348-1.196*a), (1, 1.302-1.196*b)], 4, tau/8, aspect=.899)
    haven_flag(.917, -1.516, 3.81, .759)
    # Leaded hip seams and individual courses on the donjon's slate cap.
    for s in (-1, 1):
        for t in (-1, 1):
            m.beam((.917+s*.953, 3.056, -1.516+t*.859),
                   (.917+s*.083, 3.862, -1.516+t*.071), .061, slate[0])
        for j in range(7):
            def slope(f, u):
                return (.917+u*(.968-.858*f), 3.091+.759*f, -1.516+s*(.883-.779*f))
            a, b = j/7, (j+1)/7
            count = 11-j
            for i in range(count):
                u, v = 2*i/count-1, 2*(i+1)/count-1
                m.face([slope(a, u), slope(a, v), slope(b, v), slope(b, u)][::s],
                       m.pick(slate), m.rand(.9, 1.11))
    # Leaded dormers and crow-stepped hood over the iron-bound entrance.
    for u in (.427, .927, 1.427):
        m.box(u, 3.147, -.887, .169, .171, .187, stone)
        lancet(u, 3.162, -.792, .078, .144, "bb8033")
        for s in (-1, 1):
            m.beam((u+.128*s, 3.303, -.846), (u, 3.417, -.846), .047, slate[0], 5.61)
    m.box(.423, .851, -.775, .477, .599, .106, shadow)
    for i in range(6):
        m.box(.244+i*.072, .868, -.714, .064, .476, .036, m.pick((m.bark, m.post)))
    for y in (.976, 1.239):
        m.box(.423, y, -.692, .468, .042, .036, m.iron)
    for s in (-1, 1):
        m.box(.423+s*.281, .839, -.716, .112, .594, .193, coping)
        for i in range(4):
            m.box(.423+s*(.283-.074*i), 1.423+i*.057, -.716,
                  .128, .113, .192, m.pick(ashlar))
    # The long sun standard hangs from iron brackets below the murder holes.
    m.rod((.604, 2.627, -.676), (1.23, 2.627, -.676), .031, m.iron, 6)
    for i in range(10):
        def hem(k, top):
            u = k/10-.5
            return .917+.521*u, 2.61 if top else 1.481-.493*abs(u), -.683+.036*sin(2*tau*u)
        m.face([hem(i, 0), hem(i+1, 0), hem(i+1, 1), hem(i, 1)], bone)
    m.rod((.917, 2.096, -.631), (.917, 2.096, -.592), .103, brass, 12)
    sunburst(.917, 2.096, -.612, .098, .217, .032, .003, 4)

    # A bronze armillary on an open arcade, standing clear of the taller donjon.
    x, z = -1.097, -1.924
    m.strip((x, .11, z), (x, 2.21, z), stone,
            [(0, .531), (.31, .346), (.92, .317), (1, .414)], 10, tau/20)
    for y, r in ((.644, .386), (1.937, .364), (2.146, .433), (2.622, .467)):
        drum(x, z, y, .084, r, coping)
    for i in range(10):
        a = i*tau/10
        u, v = sin(a), cos(a)
        drum(x+.343*u, z+.343*v, 2.194, .428, .063, stone, 6)
        drum(x+.343*u, z+.343*v, 2.518, .107, .091, coping, 6)
        if v > -.51:
            lancet(x+.334*u, 1.271, z+.334*v, .113, .432, "89abb6", a)
    orbit(x, 3.076, z, .426, .078, "805a37", .036)
    orbit(x, 3.076, z, .393, 1.324, m.brass, .021)
    with finish("Glow"):
        m.strip((x, 2.852, z), (x, 3.299, z), "4887c9",
                [(0, .04), (.109, .134), (.297, .203), (.5, .222),
                 (.704, .203), (.892, .134), (1, .04)], 12)
    for i in range(10):
        a = i*tau/10
        taper((x+.391*cos(a), 2.689, z+.391*sin(a)),
              (x+.391*cos(a), 2.917, z+.391*sin(a)), .044, .017, m.iron, 5)
    taper((x, 3.423, z), (x, 3.654, z), .062, .007, m.brass, 6)

    # The open belfry beside the nave holds a bronze bell on a timber yoke.
    x, z = -1.655, -.357
    m.box(x, .123, z, 1.356, 1.154, 1.928, "b3a68e")
    m.box(x, .126, z, 1.473, .228, 2.025, haven.foot)
    m.box(x, 1.18, z, 1.449, .098, 2.047, coping)
    haven_shingled(x, z, 2.158, 1.564, 1.271, .739, tile, 6, True)
    for s in (-1, 1):
        m.face([(x-.728*s, 1.239, z+.964*s), (x+.728*s, 1.239, z+.964*s),
                (x, 1.996, z+.964*s)], "ad9e8a")
        for i in range(4):
            u, v = x+s*.678, -1.245+.589*i
            m.box(u, .113, v, .173, 1.146, .149, m.pick(ashlar))
            m.box(u, .116, v, .277, .572, .207, haven.foot)
            if i < 3:
                lancet(u, .566, v+.287, .223, .584, "c8925c", s*tau/4)
        lancet(x+s*.411, .567, .608, .134, .504, haven.light)
        m.box(x+s*.287, .194, .659, .116, .634, .159, coping)
        m.beam((x+s*.287, .814, .659), (x, 1.052, .659), .104, coping, 1.571)
    m.box(x, .117, .642, .463, .756, .049, shadow)
    for j in range(5):
        m.box(x+.079*(j-2), .171, .681, .073, .594, .053, m.pick((m.post, m.bark)))
    m.rod((x, 1.343, .607), (x, 1.343, .694), .121, brass, 12)
    sunburst(x, 1.343, .653, .103, .246, .038, .006, 5)
    x, z = -2.202, -.342
    m.box(x, .119, z, .676, 1.941, .686, stone)
    for y in (1.651, 2.019, 2.553):
        m.box(x, y, z, .741, .093, .749, coping)
    for s in (-1, 1):
        for t in (-1, 1):
            m.box(x+s*.261, 2.074, z+t*.261, .157, .503, .157, stone)
            m.box(x+s*.261, 2.494, z+t*.261, .202, .104, .202, haven.foot)
    m.box(x, 2.461, z, .59, .079, .091, m.post)
    with finish("Alloy"):
        m.strip((x, 2.193, z), (x, 2.489, z), "91663e",
                [(0, .179), (.154, .183), (.37, .136), (.84, .114), (1, .048)], 10)
    m.strip((x, 2.621, z), (x, 3.253, z), "965634",
            [(0, .621), (.139, .477), (.416, .366), (1, .023)], 4, tau/8)
    m.box(x, 3.179, z, .043, .371, .041, m.iron)
    m.box(x, 3.409, z, .196, .037, .033, m.iron)
    creeper(-2.187, 1.268, .648, .691)

    # Half-timbered alehouse and a smithy facing the horse yard.
    for cx, cz, width, eave, forge in ((-1.719, 1.644, 1.369, .961, False),
                                       (1.811, .439, 1.282, .903, True)):
        front = cz+.397
        m.box(cx, .124, cz, width, eave-.124, .786, "b39876" if not forge else "554536")
        for y in (.212, eave-.096):
            m.box(cx, y, cz, width+.093, .091, .879, m.bark)
        for s in (-1, 1):
            a = cx+s*width*.5
            m.face([(a, eave-.02, cz-.393*s), (a, eave+.508, cz), (a, eave-.02, cz+.393*s)], "967b5f")
            m.box(a, .149, cz, .079, eave+.348, .084, m.post)
            for t in (-1, 1):
                m.box(a, .137, cz+t*.389, .089, eave-.137, .089, m.bark)
                m.beam((a, .239, cz), (a, eave-.097, cz+t*.365), .073, m.post)
            m.box(cx+s*.203, .151, front, .069, eave-.141, .079, m.post)
            m.beam((a, eave-.291, front), (a-s*.202, eave-.074, front), .064, m.post)
            lancet(cx+s*.394, .329, front, .206, .352, haven.light)
        m.box(cx, .161, front, .301, .534, .064, shadow)
        haven_shingled(cx, cz, width+.227, 1.04, eave, .528, slate if forge else m.roof_oak, 5)
        if forge:
            u = cx-.073
            m.strip((u, .133, front), (u, 1.895, front-.169), haven.foot,
                    [(0, .353), (.361, .352), (.596, .179), (1, .135)], 4, tau/8)
            m.box(u, 1.813, front-.169, .285, .121, .279, stone)
            m.box(u, 1.926, front-.169, .173, .026, .175, shadow)
            m.box(u, .349, front+.239, .391, .329, .053, shadow)
            for i in range(4):
                lantern(u-.114+.077*i, .381, front+.287, m.rand(.071, .133), "ff8531")
        else:
            m.barrel(cx-.296, front+.161, .147, .129)
            m.barrel(cx+.329, front+.162, .119, .129)

    # A stable with a plank manger, paddock rail and two straw butts at the drill yard.
    for i in range(4):
        x = 1.156+i*.379
        for z in (1.395, 1.937):
            m.box(x, .123, z, .068, .664, .067, m.post)
            m.beam((x, .547, z), (x+.128, .773, z), .041, m.wood)
        m.beam((x, .733, 1.356), (x, .733, 1.988), .066, m.bark)
    m.box(1.727, .114, 1.397, 1.173, .665, .078, m.bark)
    m.box(1.728, .718, 1.949, 1.257, .072, .083, m.post)
    for j in range(3):
        m.box(1.726, .163+j*.082, 1.915, 1.171, .077, .081, m.timber)
    haven_shingled(1.727, 1.661, 1.361, .776, .754, .309, m.roof_oak, 4)
    for i in range(4):
        x = 1.219+.271*i
        m.box(x, .116, 2.282, .064, .381, .069, m.post)
    for y in (.238, .421):
        m.box(1.622, y, 2.282, .916, .049, .053, m.timber)
    for i in range(2):
        x = .739+.328*i
        for s in (-1, 1):
            m.beam((x+s*.131, .131, 1.129), (x, .728, 1.086), .043, m.bark)
        for j, tint in enumerate(("9c794e", "dabb87", "526475", "c59666", "90382b")):
            z = 1.122+j*.019
            m.rod((x, .529, z), (x, .529, z+.026), .156-.032*j, tint, 11)
    # Broken limestone and moss along the exposed curtain. Stagger the
    # joints to avoid long uninterrupted lines at the base of the rampart.
    for s in (-1, 1):
        for i in range(12):
            m.box(3.059*s, .047, -1.533+i*.281, .118, m.rand(.284, .397), .282,
                  m.pick(ashlar), .044)
        for i in range(5):
            x, z = s*(1.927+.224*i), 2.877-.224*i
            m.beam((x-.112*s, .263, z+.112), (x+.112*s, .263, z-.112),
                   m.rand(.217, .306), m.pick(ashlar), .641)
        creeper(1.039*s, .692, 3.201, .56)
    # Strata under the front bastions, topped with evergreen shrubs.
    with finish("Earth"):
        for s in (-1, 1):
            for i in range(11):
                x = s*(1.569+.141*i)
                z = 3.067-max(0, abs(x)-1.566)
                m.rubble(x, .006, z, m.rand(.109, .171), m.rand(.179, .392),
                         m.pick(("78736a", "736956", "706d53", "777548")))
            for i in range(9):
                x, z = s*(.733+.071*i), m.rand(2.916, 3.163)
                m.rubble(x, 0, z, m.rand(.083, .141), m.rand(.109, .221), m.pick(m.moss))
        for x, z, h in ((-2.37, .711, 1.335), (-2.541, .918, .805), (-.735, -.722, 1.154),
                        (2.451, -.167, 1.032), (1.222, -.203, .797), (-.936, .509, .891)):
            for j in range(6):
                a, r = j*tau/6, m.rand(.066, .124)
                m.strip((x+r*cos(a), .129, z+r*sin(a)), (x+.029, h*m.rand(.771, 1.097), z),
                        m.pick(("3e5135", "354834", "4d5a39", "53603c")),
                        [(0, .068), (.31, .117), (.76, .097), (1, .019)], 6, a, .194)
