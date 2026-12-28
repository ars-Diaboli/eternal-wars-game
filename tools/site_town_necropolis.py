"""Necropolis town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import drum, lancet, lantern, necropolis, shadow, taper
from site_art import finish, m


def necropolis_town():
    """A funerary precinct beneath the Amplifier, between the manor and the black keep."""
    from math import hypot

    grey = ("69686a", "5a5960", "7c7976", "6e6b69")
    basalt = ("42444a", "53555a", "515156", "47474c")
    ash, slate, ivory, blue = "958f89", "363943", "c0b59e", necropolis.light

    def necropolis_skull(x, y, z, r):
        # The lower jaw and brow are carved proud of the gate pier.
        m.strip((x, y-r, z), (x, y+r, z), ivory,
                [(0, .45*r), (.42, .69*r), (.56, .92*r), (.85, .76*r), (1, .41*r)], 7,
                aspect=.63)
        for side in (-1, 1):
            m.rod((x+.34*r*side, y, z), (x+.34*r*side, y+.077*r, z+.51*r), .246*r, shadow, 6)
        taper((x, y-.57*r, z+.35*r), (x, y-.16*r, z+.47*r), .162*r, .041*r, shadow, 4)

    # Sunken ash terrace. Stop the paving at the inner gate, even under a slope.
    first = len(m.faces)
    with finish("Earth"):
        for i in range(-7, 8):
            z = i*.4
            w = min(3.022, 4.65-abs(z))
            if i < 5:
                m.box(0, 0, z, 2*w, .14, .402, m.pick(("605d5a", "646060", "665f5a")))
            else:
                for s in (-1, 1):
                    m.box(s*(w+.593)/2, 0, z, w-.593, .14, .402, "605d5a")
    for poly, _, _ in m.faces[first:]:
        for v in poly:
            if v[1] == 0:
                v[1] = -.52

    # Much of the old outer wall has collapsed. Capstones follow the fractures.
    edge = [(.99, 2.98), (1.62, 2.98), (2.98, 1.62), (2.98, -1.62), (1.62, -2.98)]
    path = edge+[(-x, z) for x, z in edge[::-1]]
    for (x, z), (u, v) in zip(path, path[1:]):
        n = round(hypot(u-x, v-z)/.407)
        def course(t, y):
            return x+(u-x)*t/n, y, z+(v-z)*t/n
        def block(a, b, y, w, h, pigment):
            # For a beam in the XZ plane, strip's first axis is vertical except along Z.
            if x != u:
                w, h = h, w
            m.beam(course(a, y), course(b, y), w, pigment, h/w)
        block(0, n, .219, .379, .338, m.pick(basalt))
        for i in range(n):
            h = m.rand(.118, .284) if z > 1.6 and v > 1.6 else m.rand(.257, .524)
            block(i, i+.996, .342+h/2, .291, h, m.pick(grey))
            block(i, i+.99, .383+h, .327, .116, m.pick(grey))
        m.box(x, 0, z, .41, .857, .41, m.pick(basalt), .017)
        m.box(x, .815, z, .458, .124, .458, m.pick(grey), .024)
    m.box(-.99, 0, 2.98, .41, .857, .41, m.pick(basalt), .017)
    m.box(-.99, .815, 2.98, .458, .124, .458, m.pick(grey), .024)
    # The weathered foot of the curtain projects below the terrace. Keep it
    # buried, including where the terrain drops away beneath the front corners.
    foundation = len(m.faces)
    for x, z in path:
        m.box(x, 0, z, .484, .336, .484, m.pick(basalt))
    for s in (-1, 1):
        m.beam((s*1.619, .063, 2.98), (s*2.98, .063, 1.619), .218, m.pick(basalt), 1.546)
    for poly, _, _ in m.faces[foundation:]:
        for point in poly:
            if point[1] < .01:
                point[1] = -.52
    with finish("Earth"):
        for s in (-1, 1):
            for i in range(15):
                m.rubble(s*m.rand(3.018, 3.173), 0, -1.569+.221*i,
                         m.rand(.093, .193), m.rand(.191, .605), m.pick(grey))
            for i in range(7):
                m.rubble(s*(.827+.157*i), .014, 3.12, m.rand(.087, .162),
                         m.rand(.153, .429), m.pick(basalt))
            for i in range(8):
                t = (i+.5)/8
                m.rubble(s*(1.651+1.369*t), .013, 3.02-1.383*t, m.rand(.076, .128),
                         m.rand(.156, .411), m.pick(grey))
    for i in range(7):
        x = -.042 if i%2 else .036
        for s in (-1, 1):
            w = .488-s*x
            m.box(x+s*w/2, 0, 1.765-i*.222, w-.008, .181, .215, m.pick(grey), .012)
    # Open leaves of the wrought gate. A pair of braziers guide the rider.
    for s in (-1, 1):
        x = .845*s
        m.beam((x, .272, 1.68), (.99*s, .272, 2.984), .276, m.pick(basalt), 1.38)
        m.box(x, .095, 1.683, .409, 1.001, .401, m.pick(grey))
        for y in (.162, .947, 1.063):
            m.box(x, y, 1.683, .505, .116, .514, m.pick(grey), .013)
        necropolis_skull(x, .706, 1.899, .144)
        with finish("Alloy"):
            for i in range(7):
                t = i/6
                h = 1.137+.258*t*t
                u, v = s*(.841+.141*t), 1.919+.866*t
                m.strip((u, .393, v), (u, h, v), "625650",
                        [(0, .023), (.76, .021), (.81, .049), (1, .004)], 4)
            for y in (.671, .985):
                m.beam((.841*s, y, 1.889), (.997*s, y, 2.849), .041, "574d49")
            m.strip((x, 1.147, 1.683), (x, 1.357, 1.683), "564d4d",
                    [(0, .148), (.29, .094), (.83, .213), (1, .226)], 9)
        for i in range(7):
            a = tau*i/7
            m.beam((x+.114*cos(a), 1.212, 1.683+.114*sin(a)),
                   (x+.224*cos(a), 1.416, 1.683+.224*sin(a)), .032, m.iron)
        with finish("Glow"):
            for i in range(3):
                u = x+(i-1)*.085
                m.strip((u, 1.337, 1.683), (u+.045, 1.793-.203*abs(i-1), 1.691),
                        ("387184", "88d8df", "458494")[i], [(0, .066), (.32, .073), (1, .009)], 5)

    # The Amplifier. Nested basalt blades rise from a stepped radial plinth.
    x, z = -.013, -.428
    for i in range(4):
        drum(x, z, .137+i*.112, .128, .963-.069*i, m.pick(grey), 8)
    for i in range(5):
        m.box(x, .135, .755-.108*i, .644, .096*(i+1), .138, m.pick(grey))
    m.strip((x, .517, z), (x, 3.973, z), "272933",
            [(0, .528), (.237, .394), (.627, .228), (1, .081)], 8, tau/16)
    for i in range(8):
        a = (i+.5)*tau/8
        def blade(r, y):
            return x+r*cos(a), y, z+r*sin(a)
        m.strip(blade(.74, .501), blade(.266, 1.826), m.pick(basalt),
                [(0, .159), (.386, .138), (.657, .124), (1, .079)], 4, tau/8)
        m.strip(blade(.469, .539), blade(.108, 4.027-.417*(i%2)), m.pick(("37383c", "42454e")),
                [(0, .181), (.29, .136), (.76, .072), (1, .018)], 5)
        taper(blade(.673, .819), blade(.594, 1.971+.34*(i%2)), .118, .008, "35363d", 5)
        if i%2:
            with finish("Glow"):
                m.beam(blade(.532, .801), blade(.396, 1.406), .046, "54bacb")
    with finish("Glow"):
        m.strip((x, 3.789, z), (x, 4.207, z), "80b6c4", [(0, .097), (.47, .123), (1, .008)], 6)

    def necropolis_door(x, y, z, w, h):
        m.box(x, y, z, w, h, .081, shadow)
        for s in (-1, 1):
            u = x+w*.5*s
            m.face([(x, y+h, z+.04), (u, y+h, z+.04), (x, y+h+.56*w, z+.04)][::s], shadow)
            m.box(u, y, z, .085, h, .178, m.pick(grey))
            m.beam((u, y+h, z), (x, y+h+.56*w, z), .109, ash, 1.57)
        for i in range(6):
            dx = (i-2.5)*w/6
            with finish("Timber"):
                m.box(x+dx, y, z+.045, w/7, h+.495*w-abs(dx), .037, m.pick(("423b3a", "37322f")))

    # The keep has a high inner ward, two lower flanking towers and a processional stair.
    m.box(1.634, .073, -1.785, 1.877, 1.663, 1.269, m.pick(basalt))
    for i in range(6):
        m.box(1.633, .124, -.448-i*.119, .602, .091*(i+1), .126, m.pick(grey))
    necropolis_door(1.633, .657, -1.122, .391, .513)
    necropolis_skull(1.633, 1.542, -1.092, .137)
    for x, z, w, h in ((1.821, -2.04, .951, 2.92), (.828, -1.234, .589, 2.112),
                       (2.426, -1.234, .589, 2.369), (.912, -2.184, .552, 2.477)):
        m.box(x, .123, z, w, h-.123, w, m.pick(basalt))
        for y in (.16, h-.241, h-.082):
            m.box(x, y, z, w+.094, .088, w+.094, m.pick(grey))
        m.box(x, h, z, w-.107, .019, w-.107, shadow)
        for s in (-1, 1):
            for j in range(3):
                u = .39*(j-1)*w
                m.box(x+u, h-.364, z+s*w*.5, .091, .255, .144, m.pick(grey))
                if j == 1:
                    m.box(x+s*w*.5, h-.364, z+u, .144, .255, .091, m.pick(grey))
            for u, v in ((s*.436, .436), (s*.436, 0), (0, s*.436), (s*.436, -.436)):
                m.box(x+w*u, h, z+w*v, .157, .182, .157, m.pick(grey))
            m.box(x+s*(w/2-.078), .149, z+w*.5, .099, h-.282, .168, m.pick(grey))
            m.box(x+s*w/2, h-.831, z, .039, .362, .063, shadow)
        lancet(x, h-.813, z+w*.5, .126, .417, "5095a0" if w > .8 else shadow)
    for s in (-1, 1):
        m.box(1.632+s*.408, .118, -1.106, .187, 1.659, .24, m.pick(grey))
        x = 1.632+s*.408
        m.rod((x-.16, 1.774, -.973), (x+.16, 1.774, -.973), .027, m.iron, 5)
        for i in range(6):
            def drape(j, low):
                return x+(j-3)*.039, 1.767-low*(.79-.208*(1-abs(j-3)/3)), -.964+.021*cos(j*2.7)+low*.064
            cloth = [drape(i, 0), drape(i, 1), drape(i+1, 1), drape(i+1, 0)]
            for side in (cloth, cloth[::-1]):
                m.face(side, "85807c", m.rand(.69, .94))
    for s in (-1, 1):
        m.beam((1.631+s*.352, .217, -.421), (1.631+s*.352, .817, -1.13), .126, m.pick(grey))
        for i in range(5):
            m.box(1.631+s*.352, .122, -.491-.121*i, .134, .143+i*.108, .134, m.pick(basalt))
    m.box(1.635, 1.691, -1.219, 1.196, .116, .262, m.pick(grey))
    for i in range(5):
        m.box(1.635+.218*(i-2), 1.805, -1.219, .139, .154, .183, m.pick(grey))

    def necropolis_gable(x, z, w, d, h, rise):
        # Paired slate pitches. Broken courses project past the eaves and throw shadows.
        for s in (-1, 1):
            front = z+s*d/2
            m.face([(x-w/2, h, front), (x+w/2, h, front), (x, h+rise, front)][::s], m.pick(grey))
            for side in (-1, 1):
                m.beam((x+side*w*.553, h-.047, front), (x, h+rise, front), .079, m.pick(grey), 1.847)
            for i in range(6):
                a, b = i/6, (i+1)/6
                def pitch(t, v, out):
                    return x+s*(w*.556*(1-t)+out), h+t*rise, z+v*(d*.5+.068)
                m.face([pitch(a, -1, .026), pitch(b, -1, 0), pitch(b, 1, 0), pitch(a, 1, .026)][::s],
                       m.pick(("3c3f4b", "43444d", "383d46")))
                m.face([pitch(a, -1, 0), pitch(a, -1, .026), pitch(a, 1, .026), pitch(a, 1, 0)][::s], slate)
        m.box(x, h+rise-.013, z, .079, .062, d+.181, "5c5856")
        for i in range(9):
            m.box(x, h+rise+.027, z+(i-4)*(d+.118)/9, .104, .047, (d+.109)/9, m.pick(basalt), .021)

    # House of the vampire lords, a steep cross gable and cold slit windows.
    m.box(-1.507, .118, -1.824, 1.712, 1.351, 1.151, m.pick(grey))
    m.box(-1.442, .139, -1.191, .856, 1.514, .711, m.pick(basalt))
    necropolis_gable(-1.442, -1.269, .875, .9, 1.643, .961)
    from site_architecture import hip_roof
    hip_roof(necropolis, -1.507, -1.769, 1.712, 1.042, 1.466, .702)
    necropolis_door(-1.442, .14, -.819, .363, .459)
    for i in (-1, 0, 1):
        lancet(-1.442+.144*i, 1.061, -.834, .148, .833-.158*abs(i), ("426f7d", "6a95a6", "537785")[i+1])
    for s in (-1, 1):
        x = -1.442+s*.381
        m.box(x, .138, -.818, .131, 1.598, .195, m.pick(grey))
        taper((x, 1.671, -.818), (x, 2.159, -.818), .104, .003, slate, 4)
        m.box(-1.51+s*.73, .171, -1.21, .168, 1.394, .173, m.pick(basalt))
        m.box(-1.51+s*.73, 1.492, -1.818, .157, .838, .195, m.pick(grey))
        for y in (.357, .985):
            lancet(-1.5+s*.592, y, -1.248, .187, .407, shadow)
            lancet(-1.504+s*.856, y, -1.818, .207, .404, "547c85", s*tau/4)
    for s in (-1, 1):
        x = -1.442+s*.381
        for y in (.22, .774, 1.513):
            m.box(x, y, -.809, .18, .092, .227, m.pick(grey))
        for i in range(4):
            t = i/4
            m.beam((x-.381*s*t, 1.572+.912*t, -.828),
                   (x-.381*s*(t+.25), 1.572+.912*(t+.25), -.828), .069, ash)
        m.box(-1.442+s*.107, 1.649, -.791, .056, .28, .089, m.pick(grey))
    m.rod((-1.442, 2.101, -.858), (-1.442, 2.101, -.79), .153, shadow, 10)
    with finish("Glow"):
        m.rod((-1.442, 2.101, -.79), (-1.442, 2.101, -.771), .107, "467d87", 10)
    for i in range(4):
        a = i*tau/8
        m.rod((-1.442-.125*cos(a), 2.101-.125*sin(a), -.76),
              (-1.442+.125*cos(a), 2.101+.125*sin(a), -.76), .012, m.iron, 4)
    # Bell tower. The open upper chamber exposes the bell and its suspension.
    x, z = -2.338, -.653
    m.box(x, .119, z, .609, 1.741, .609, m.pick(grey))
    for y in (.127, 1.349, 1.783, 2.474):
        m.box(x, y, z, .716, .096, .716, m.pick(basalt))
    for s in (-1, 1):
        for t in (-1, 1):
            m.box(x+.26*s, .128, z+.261*t, .144, 2.411, .152, m.pick(basalt))
        lancet(x+.306*s, .73, z, .181, .387, shadow, s*tau/4)
    lancet(x, .73, z+.303, .179, .454, "407780")
    m.strip((x, 2.013, z), (x, 2.523, z), m.iron,
            [(0, .217), (.118, .226), (.392, .156), (.638, .149), (1, .049)], 8)
    lantern(x, 1.925, z, .064, blue)
    m.strip((x, 2.5, z), (x, 3.405, z), slate,
            [(0, .616), (.144, .399), (.636, .197), (1, .016)], 4, tau/8)
    for s in (-1, 1):
        for t in (-1, 1):
            m.beam((x+.296*s, 2.612, z+.296*t), (x, 3.422, z), .034, m.iron)

    for s in (-1, 1):
        for i in range(5):
            t = i/4
            m.box(x+.26-.13*i, 2.202+.142*sin(t*tau/2), z+s*.263,
                  .128, .281, .129, m.pick(grey))
            if 0 < i < 4:
                m.box(x+s*.259, 2.202+.142*sin(t*tau/2), z+.26-.13*i,
                      .129, .281, .128, m.pick(grey))
    # A dragon's spine curls around the crypt. Narrow ribs arch down to the ash.
    def vertebra(t):
        return 2.276-.923*t, .389+.262*sin(t*tau/2)+.113*t, .624+1.267*t

    for j in range(10):
        t = j/10
        x, y, z = vertebra(t)
        m.strip((x, y, z), vertebra(t+.094), ivory,
                [(0, .092), (.431, .068), (1, .104)], 6, rough=.103)
        taper((x, y, z), (x+.067, y+.197, z-.085), .073, .005, ivory, 5)
        for s in (-1, 1):
            def rib(a):
                r = s*(.209+.216*sin(t*tau/2))*sin(a)
                return x+.828*r, .158+(y-.133)*cos(a), z+.556*r
            for k in range(4):
                taper(rib(.46*k), rib(.46*(k+1)), .049-k*.006, .043-k*.006, ivory, 5)
    x, y, z = vertebra(1)
    m.stone(x, .123, z+.143, .24, .285, m.pick(grey))
    m.strip((x, y, z), (x-.226, .403, z+.545), ivory,
            [(0, .163), (.241, .213), (.748, .094), (1, .109)], 7, rough=.094)
    for s in (-1, 1):
        m.rod((x+s*.111-.036, y+.067, z+.109), (x+s*.164-.062, y+.136, z+.148), .081, shadow, 6)
        corner = (x+s*.201, y+.212, z-.071)
        taper((x+s*.127, y+.083, z+.104), corner, .082, .049, ivory)
        taper(corner, (x+s*.311+.085, y+.376, z-.293), .049, .004, ivory)
        m.beam((x+s*.086, .211, z+.114), (x+s*.088-.197, .272, z+.513), .063, ivory)
        for k in range(4):
            u, v = x-.108-.032*k+s*.081, z+.281+.058*k
            taper((u, .373, v), (u, .267, v), .019, .003, ivory, 4)

    # A half-buried vault sunk into the slope below the keep.
    for j in range(15):
        a = tau*j/15
        m.stone(1.932+.648*cos(a), .116, .092+.368*sin(a), .215, m.rand(.3, .742), m.pick(grey))
    m.box(1.871, .144, .112, 1.14, .737, .721, m.pick(grey))
    necropolis_gable(1.871, .112, 1.152, .774, .881, .348)
    necropolis_door(1.871, .26, .476, .313, .348)
    m.box(1.871, .14, .596, .714, .12, .286, ash)
    for s in (-1, 1):
        for dx in (.286, .456):
            x = 1.871+s*dx
            m.strip((x, .143, .505), (x, .852, .505), m.pick(grey),
                    [(0, .116), (.22, .102), (.29, .074), (.817, .069), (.931, .105), (1, .112)], 7)
    m.box(1.871, .842, .514, 1.198, .074, .251, ash)
    necropolis_skull(1.871, 1.002, .564, .113)

    # Open-sided workshop, with a sunken stone vat beneath the eaves.
    x, z = -1.378, .024
    m.box(x, .12, z, 1.141, .116, .857, m.pick(grey))
    necropolis_gable(x, z, 1.098, .808, .959, .449)
    for s in (-1, 1):
        for t in (-1, 1):
            u, v = x+s*.452, z+t*.319
            m.box(u, .186, v, .155, .785, .155, m.pick(grey))
            m.box(u, .813, v, .194, .156, .207, m.pick(basalt))
            m.beam((u, .624, v), (x+s*.106, .958, v), .093, ash)
        m.box(x, .923, z+s*.343, 1.073, .081, .134, m.pick(grey))
    m.strip((x, .196, z), (x, .561, z), m.pick(basalt),
            [(0, .202), (.823, .317), (.918, .342), (1, .336)], 10)
    with finish("Glow"):
        drum(x, z, .554, .019, .267, "4899ac")
    for j in range(4):
        lantern(x+m.rand(-.13, .13), .552, z+m.rand(-.12, .12), m.rand(.053, .088), "5ab4c3")

    # Charnel yard with tilted headstones. The dark slot and spoil mark a fresh grave.
    for i in range(3):
        for j in range(3):
            x, z = -2.197+.493*i, .703+j*.486
            if (i, j) == (1, 2):
                m.box(x, .14, z+.067, .313, .017, .496, shadow)
                for k in range(6):
                    m.rubble(x+.213, .139, z-.131+k*.081, .083, m.rand(.056, .179), m.pick(basalt))
                continue
            m.box(x, .131, z+.134, .308, .077, .373, m.pick(grey), .033)
            h, lean = m.rand(.296, .536), m.rand(-.074, .059)
            if (i+j)%3:
                m.strip((x, .137, z), (x+lean, .136+h, z), m.pick(grey),
                        [(0, .126), (.776, .119), (.894, .129), (1, .067)], 6, rough=.044, aspect=.451)
                for k in range(2):
                    m.box(x+lean*.57, .146+h*(.525+.15*k), z+.047, .129, .023, .039, shadow)
            else:
                m.beam((x, .119, z), (x+lean, .266+h, z), .093, ash)
                m.beam((x+lean-.143, .106+h, z), (x+lean+.144, .1+h, z), .083, ash)
    with finish("Alloy"):
        for (x, z), (u, v) in (((-2.354, .554), (-2.354, 1.814)),
                              ((-2.354, 1.814), (-1.92, 2.188)),
                              ((-1.92, 2.188), (-.903, 2.188)), ((-.903, 2.188), (-.903, 1.246))):
            n = round(hypot(u-x, v-z)/.142)
            for i in range(n):
                a, b = x+(u-x)*i/n, z+(v-z)*i/n
                m.strip((a, .126, b), (a, m.rand(.58, .69), b), "594f4b",
                        [(0, .023), (.719, .017), (.79, .037), (1, .004)], 4)
            for y in (.238, .459):
                m.beam((x, y, z), (u, y, v), .033, m.iron)

    # Split the surviving paving around the vault into isolated runs of flagstones.
    for i in range(5):
        m.box(.636+i*.227, .136, .866+m.rand(-.052, .052), .216, m.rand(.029, .054),
              m.rand(.192, .279), m.pick(grey), .034)
    # Ash trees lean away from the necromantic spire.
    with finish("Timber"):
        for x, z, h in ((-2.414, .207, 1.831), (2.541, -.416, 1.493), (-1.124, 2.293, .994)):
            s = 1 if x > 0 else -1
            base = (x, .113, z)
            for k in range(6):
                a = k*2.39
                f = (k+1)/6
                end = (x+s*.139*f+.042*cos(a), .106+h*f, z+.16*f+.061*sin(a))
                taper(base, end, .119-.017*k, .101-.016*k, "4c4442", 6)
                if k:
                    u, y, v = base
                    for j in range(3):
                        r = .167*(j+1)*(1-.078*k)
                        branch = (u+r*cos(a), y+r*(.491+.286*j), v+r*sin(a))
                        taper(base, branch, .061-.019*j, .042-.019*j, "403d3d", 5)
                        if j:
                            taper(base, (u+.342*cos(a+.61), y+.419, v+.344*sin(a+.61)), .027, .004, "403d3d", 4)
                        base = branch
                base = end

    # A bronze cage encloses each gate flame. Its hoops and crockets rise
    # to a single finial, preserving the twin silhouettes above the gate.
    with finish("Alloy"):
        for s in (-1, 1):
            x = .845*s
            def bar(i, r, h):
                return x+r*cos(tau*i/6), h, 1.683+r*sin(tau*i/6)
            for i in range(6):
                m.beam(bar(i, .202, 1.341), bar(i, .194, 1.591), .038, "726150")
                m.beam(bar(i, .194, 1.591), bar(i, .017, 1.868), .036, "93816c")
                m.beam(bar(i, .198, 1.591), bar(i+1, .198, 1.591), .028, "584d44")
            taper((x, 1.839, 1.683), (x, 2.013, 1.683), .062, .008, ash, 5)

    # Recess the spire's pale glass behind the tips of the black fins.
    for i in range(4):
        a = tau*(i+.33)/4
        taper((-.013+.148*cos(a), 3.614, -.428+.148*sin(a)),
              (-.013+.089*cos(a), 4.121, -.428+.089*sin(a)), .057, .005, slate, 5)

    # Deep carved reveals keep the narrow lancets separate at dusk.
    for i in (-1, 0, 1):
        x = -1.442+.144*i
        spring = 1.618-.118*abs(i)
        for s in (-1, 1):
            a = x+s*.068
            m.box(a, 1.038, -.789, .027, spring-1.038, .115, "706f70")
            m.beam((a, spring, -.771), (x, spring+.153, -.771), .035, ash)
        m.box(x, 1.341, -.796, .132, .044, .079, slate)
    m.box(-1.442, .968, -.779, .629, .091, .203, m.pick(grey))
    for j in range(7):
        a, b = tau*j/14, tau*(j+1)/14
        m.beam((-1.442+.167*cos(a), 2.101+.167*sin(a), -.773),
               (-1.442+.167*cos(b), 2.101+.167*sin(b), -.773), .065, m.pick(grey))

    # Weathered limestone coping on the curtain facing the rider.
    for s in (-1, 1):
        for i in range(5):
            t = (i+.5)/5
            m.box(s*(.845+.145*t), .389, 1.68+1.304*t, .337, .063, .247, m.pick(grey), .046)
