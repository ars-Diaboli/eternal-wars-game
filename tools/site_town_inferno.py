"""Inferno town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import curtain, drum, inferno, lancet, lantern, shadow, taper
from site_art import finish, m


def inferno_town():
    """The Ashen Court on the ruins of a human city. The altar feeds the lower basins."""
    style = inferno._replace(wall="534d4e", foot="343035", trim="796357", roof="40383b")
    basalt = ("40383b", "514748", "564b48", "473e3d", "363238")
    burnt = ("554448", "625354", "6b5b54", "816d5f")
    bronze, copper = "966343", "b38153"
    fire, lava = "ed792f", "b7351c"

    def inferno_door(x, y, z, width, h, light=False):
        # A recessed pointed door with a bolted bronze frame.
        for s in (-1, 1):
            jamb = x+s*width*.5
            m.box(jamb, y, z, .082, .72*h, .093, style.trim)
            m.beam((jamb, y+.69*h, z), (x, y+h, z), .088, style.trim, 1.15)
            with finish("Glow" if light else "Timber"):
                c = "d45324" if light else m.char
                m.face([(x, y, z-.006), (jamb, y, z-.006), (jamb, y+.676*h, z-.006),
                        (x, y+.979*h, z-.006)][::s], c)
            with finish("Alloy"):
                m.box(x+s*width*.37, y, z+.01, .029, .761*h, .039, bronze)
                for k in range(2):
                    a, b = y+(.335+.25*k)*h, y+(.239+.42*k)*h
                    m.beam((x+s*.021, a, z+.022), (x+width*.351*s, b, z+.022), .035, copper)
        m.box(x, y, z+.009, .036, .929*h, .046, m.iron)

    def inferno_standard(x, y, z, w, h):
        m.rod((x-w*.69, y, z), (x+w*.69, y, z), .026, m.iron, 5)
        for i in range(5):
            def hem(j, v):
                u = j/5-.5
                return x+u*w, y-v*h*(1-.564*abs(u)), z+.032+.026*sin(j*2.7)+v*.02
            m.face([hem(i, 0), hem(i, 1), hem(i+1, 1), hem(i+1, 0)],
                   "a3754d" if i in (0, 4) else "692d31")

    def inferno_rift(x, z, u, v, y, width):
        # The intermittent incandescent thread runs in a much wider bed of clinker.
        prev = (x, y, z)
        for i in range(1, 8):
            p = (x+(u-x)*i/7+m.rand(-.041, .041), y, z+(v-z)*i/7+m.rand(-.036, .036))
            with finish("Earth"):
                m.beam(prev, p, width, "702f28", .28)
            with finish("Glow"):
                m.beam((prev[0], y+.026, prev[2]), (p[0], y+.026, p[2]),
                       m.rand(.13, .45)*width, lava, .41)
            prev = p

    # Clipped terrace with a notch at the end of the causeway. The foundations
    # continue down the slope and the four unoccupied corners stay clear.
    first = len(m.faces)
    with finish("Earth"):
        for j in range(13):
            z = (j-6)*.43
            w = min(2.94, 4.12-abs(z))
            if j < 11:
                m.box(0, 0, z, 2*w, .14, .437, "453a39")
            else:
                for s in (-1, 1):
                    m.box(s*(w+.557)*.5, 0, z, w-.557, .14, .437, "453a39")
    for poly, _, _ in m.faces[first:]:
        for vertex in poly:
            if vertex[1] == 0:
                vertex[1] = -.52

    path = [(1.025, 2.864), (1.649, 2.864), (2.864, 1.649), (2.864, -1.649),
            (1.649, -2.864), (-1.649, -2.864), (-2.864, -1.649), (-2.864, 1.649),
            (-1.649, 2.864), (-1.025, 2.864)]
    for a, b in zip(path, path[1:]):
        curtain(style, a, b, .578 if max(a[1], b[1]) > 2 else .716)
    for x, z in path:
        h = 1.07-.128*z
        m.strip((x, .04, z), (x, h, z), style.wall,
                [(0, .35), (.448, .285), (.877, .269), (1, .34)], 8, tau/16)
        drum(x, z, h-.022, .11, .326, style.foot, 8)
        for k in range(8):
            t = (k+.5)*tau/8
            x0, z0 = x+.248*cos(t), z+.248*sin(t)
            m.beam((x0, h+.062, z0), (x0, h+m.rand(.221, .347), z0), .123, m.pick(basalt))
            if k%4 == 0:
                taper((x0, h+.201, z0), (x0, h+.389, z0), .048, .008, bronze, 4)
        lancet(x, h-.507, z+.283, .113, .329, "ac3b24")
    # Rasps of obsidian rack the outer walls around the remains of the old settlement.
    with finish("Earth"):
        for s in (-1, 1):
            for i in range(14):
                z = -1.424+.216*i
                m.strip((3*s, 0, z), (s*m.rand(2.92, 3.12), m.rand(.35, .988), z-.154),
                        m.pick(basalt), [(0, .229), (.591, .184), (1, .046)], 5, .314, .154)
    for j in range(7):
        for s in (-1, 1):
            m.box(s*.221, .117, 1.81-j*.211, .436, m.rand(.064, .096), .206, m.pick(burnt), .014)
    for s in (-1, 1):
        curtain(style, (s*.783, 1.577), (s*1.025, 2.864), .677)
        m.box(s*.711, 0, 1.588, .402, 1.152, .439, style.wall)
        m.box(s*.711, 1.117, 1.627, .479, .134, .597, style.trim)
        for u in (-1, 1):
            taper((s*.711+u*.16, 1.244, 1.804), (s*.711+u*.16, 1.645, 1.804),
                  .102, .006, style.foot, 5)
        inferno_standard(.847*s, 1.204, 1.924, .186, .756)
        inferno_rift(.618*s, 2.611, 1.79*s, 2.517, .157, .144)
        m.box(s*.68, .631, 1.869, .157, .2, .166, m.iron)
        lantern(s*.68, .83, 1.87, .1, style.light)
    inferno_door(0, .114, 1.805, 1.054, 1.317)
    for s in (-1, 1):
        for i in range(4):
            t = i*.25
            m.beam((s*.56*t, 1.493-.407*t, 1.728),
                   (s*.56*(t+.25), 1.493-.407*(t+.25), 1.728), .176, m.pick(burnt), 1.929)
    m.rod((0, 1.352, 1.789), (0, 1.352, 1.937), .147, m.brass, 6)

    # Basalt escarpment beneath the sickle keep. The remnants of a crusader
    # arcade are still visible between the outcrops.
    for i in range(13):
        x = .54+.153*i
        if x < .873 or x > 1.984:
            m.stone(x, .123, -.82+m.rand(-.17, .086), .295, m.rand(.554, .956), m.pick(basalt))
    for k in range(9):
        x = 1.413
        m.box(x, .131, -.111-.093*k, .666, .095+.078*k, .122, m.pick(burnt))
        for s in (-1, 1):
            m.box(x+s*.378, .124, -.111-.093*k, .089, .183+.078*k, .12, style.wall)
    m.box(1.412, .14, -1.733, 2.051, .659, 1.657, style.wall)
    for i in range(3):
        m.box(1.393, .733+i*.526, -1.751, 1.956-i*.27, .545, 1.425-i*.159, m.pick(basalt))
        m.box(1.393, 1.194+i*.526, -1.751, 2.019-i*.27, .112, 1.466-i*.159, style.trim)
    for i in range(6):
        x = .803+i*.235
        lancet(x, 1.848, -1.189, .117, .308, "d34227")
    inferno_door(1.413, .827, -.96, .625, .895, True)

    def inferno_sickle(x, y, z, size):
        # Continuous curved blade with a hammered spine, echoing the harvest.
        profile = [(0, 0, .193), (-.036, .233, .178), (.017, .532, .146),
                   (.147, .736, .114), (.337, .887, .071), (.564, 1, .003)]
        def edge(i, j):
            u, v, r = profile[i]
            return x+size*(u+r*cos(j*tau/6)), y+v*size, z+r*size*sin(j*tau/6)
        for i in range(len(profile)-1):
            for j in range(6):
                m.face([edge(i, j), edge(i+1, j), edge(i+1, j+1), edge(i, j+1)],
                       m.pick(("35353a", "39353a", "403d43")))
            m.beam(edge(i, 2), edge(i+1, 2), .023*size, bronze)

    for x, z, h, blade in ((.706, -1.187, 2.354, .827), (1.285, -1.92, 2.803, 1.32),
                           (2.064, -1.637, 2.571, 1.023), (2.236, -1.076, 1.83, .714)):
        m.strip((x, .668, z), (x, h, z), style.foot,
                [(0, .334), (.654, .269), (.942, .239), (1, .263)], 8, tau/16)
        for i in range(8):
            a = i*tau/8
            lancet(x+.231*sin(a), h-.647, z+.231*cos(a), .116, .469, "df512b", a)
            t = a+.3927
            m.beam((x+.313*sin(t), .789, z+.313*cos(t)), (x+.265*sin(t), h+.141, z+.265*cos(t)),
                   .065, style.wall)
        for y in (h-.713, h-.109):
            drum(x, z, y, .074, .289, style.trim, 8)
        inferno_sickle(x, h-.029, z, blade)
    for s in (-1, 1):
        inferno_standard(1.413+.474*s, 1.667, -.91, .195, .514)

    # The Brimstone Altar, a terraced kiln with flues behind a crust of sulphur.
    x, z = -.544, -1.128
    for i in range(5):
        h = .115+i*.399
        r = 1.288-.157*i
        m.strip((x, h, z), (x, h+.43, z), m.pick(basalt),
                [(0, r), (.817, r-.104), (.893, r-.062), (1, r-.069)], 12, tau/24)
        for j in range(12):
            t = j*tau/12
            if j != 0:
                u, v = sin(t), cos(t)
                m.beam((x+u*r, h, z+v*r), (x+u*(r-.151), h+.501, z+v*(r-.151)),
                       .114, m.pick(burnt))
            if i >= 2 and j%4:
                for k in range(3):
                    a = t-.23+k*.161
                    m.rubble(x+(r-.088)*sin(a), h+.307, z+(r-.088)*cos(a),
                             .105, m.rand(.126, .209), m.pick(("a58037", "96723b", "7c6239")))
    for j in range(14):
        h = .173+j*.138
        m.box(x, .124, .33-j*.076, .567, h, .09, m.pick(basalt))
        for s in (-1, 1):
            m.box(x+.309*s, h-.033, .33-j*.076, .091, .263, .114, m.pick(burnt))
    drum(x, z, 2.064, .254, .536, style.wall, 12)
    with finish("Glow"):
        drum(x, z, 2.318, .021, .436, "9e401e", 12)
        for i in range(11):
            a = tau*i/11
            h = m.rand(.211, .562) * (1 if i%3 else .57)
            p, q = x+.216*cos(a), z+.216*sin(a)
            m.strip((p, 2.326, q), (p+.056, 2.338+h, q-.045), m.pick(("a23b1e", "c06124", "e89a41")),
                    [(0, .135), (.36, .116), (.754, .031), (1, .008)], 5, a, .31)
    # Charred vents rise above the fire bowl. Slits of light remain between them.
    for i in range(10):
        a = i*tau/10
        taper((x+.568*sin(a), 2.029, z+.568*cos(a)), (x+.45*sin(a), 2.586, z+.45*cos(a)),
              .096, .041, style.trim, 5)

    # Black watchtower opposite the keep. Narrow projecting galleries mark the
    # diminishing floors and a banner hangs from the south face.
    x, z = -2.098, -1.307
    for i in range(4):
        y, r = .11+i*.693, .537-i*.072
        m.strip((x, y, z), (x, y+.695, z), style.foot,
                [(0, r), (.923, r*.854), (1, r*.843)], 8, tau/16)
        drum(x, z, y+.623, .101, r+.033, style.trim, 8)
        for j in range(8):
            a = tau*j/8
            lancet(x+.85*r*sin(a), y+.117, z+.85*r*cos(a), r*.331, .482,
                   "bc4127" if j%3 else "7d3824", a)
            t = a+tau/16
            m.beam((x+r*sin(t), y, z+r*cos(t)),
                   (x+.86*r*sin(t), y+.689, z+.86*r*cos(t)), .081, m.pick(basalt))
    taper((x, 2.904, z), (x, 3.736, z), .341, .028, "34313a", 8)
    for i in range(8):
        a = i*tau/8
        m.beam((x+.312*cos(a), 2.923, z+.312*sin(a)), (x, 3.733, z), .034, bronze)
        taper((x+.327*cos(a), 2.874, z+.327*sin(a)), (x+.324*cos(a), 3.165, z+.324*sin(a)),
              .062, .008, style.wall)
    inferno_standard(x, 1.485, z+.521, .304, .697)

    # Foundry. Soot-dark standing seams bridge the trusses, rising stacks
    # pierce the ridge and a loaded ore cart waits under the furnace doors.
    x, z = -1.782, .526
    m.box(x, .123, z, 1.358, 1.006, .952, style.wall)
    m.box(x, 1.051, z, 1.455, .097, 1.034, style.trim)
    for s in (-1, 1):
        m.face([(x-.681*s, 1.133, z-.491*s), (x-.681*s, 1.133, z+.491*s),
                (x-.681*s, 1.469, z)], style.foot)
        for i in range(4):
            y1, y2 = 1.48-i*.081, 1.48-(i+1)*.081
            for j in range(6):
                a = x-.651+j*.259
                m.beam((a, y1, z+s*i*.145), (a, y2, z+s*(i+1)*.145), .254,
                       m.pick(("463e3e", "513e37", "514844")), .164)
        for k in range(7):
            a = x-.781+.26*k
            m.beam((a, 1.493, z), (a, 1.156, z+s*.584), .034, m.iron)
    for j in range(3):
        a = x-.449+j*.445
        y = 2.186-.083*j
        m.strip((a, 1.27, z), (a, y, z), style.foot,
                [(0, .194), (.177, .142), (.926, .113), (1, .147)], 9)
        for h in (1.486, y-.104):
            drum(a, z, h, .066, .148, bronze, 9)
        drum(a, z, y, .012, .104, "211c21", 8)
    inferno_door(x, .173, 1.031, .635, .743, True)
    for s in (-1, 1):
        m.box(x+.571*s, .114, 1.007, .163, 1.189, .147, style.foot)
        lancet(x+.563*s, .649, 1.085, .083, .314, fire)
    m.crate_frame(-1.627, .289, 1.477, .545, .339, False)
    m.load(-1.627, .44, 1.477, .491, .307, basalt, 9, .091)
    for s in (-1, 1):
        drum(-1.627+.206*s, 1.292, .16, .169, .082, m.char, 6)
        m.rod((-1.627+.196*s, .269, 1.641), (-1.627+.196*s, .269, 1.717), .125, m.iron, 8)

    # The birthing basins descend from the hot escarpment towards the kennels.
    pools = ((.762, .442, .438), (1.444, .825, .377), (2.202, .212, .511))
    for x, z, r in pools:
        drum(x, z, .147, .197, r, style.foot, 12)
        with finish("Glow"):
            drum(x, z, .345, .015, .8*r, "8c3717", 12)
        for k in range(4):
            t = k*2.39
            m.rubble(x+.53*r*sin(t), .333, z+.49*r*cos(t), r*m.rand(.205, .338),
                     .049+.02*k, m.pick(basalt))
        for i in range(12):
            t = tau*i/12
            m.beam((x+r*.94*sin(t), .379, z+r*.94*cos(t)),
                   (x+r*.94*sin(t+.51), .379, z+r*.94*cos(t+.51)), .116, m.pick(burnt), 1.65)
            m.rubble(x+.714*r*sin(t), .341, z+.714*r*cos(t), .061, .082, m.pick(basalt))
    inferno_rift(.631, .339, 1.121, 2.171, .171, .091)
    inferno_rift(2.025, .248, 2.493, 1.611, .171, .113)

    # Chained pit with a hoist. The winch stands on the two rear corner posts.
    x, z = 1.712, 1.592
    with finish("Glow"):
        m.box(x, .139, z, .897, .037, .601, "702f20")
    for s in (-1, 1):
        m.box(x+.455*s, .132, z, .121, .219, .731, style.wall)
        m.box(x, .132, z+.316*s, .922, .21, .123, style.wall)
        m.box(x+.403*s, .141, z-.27, .165, .707, .165, m.char)
        for k in range(6):
            a = x+.41*s
            m.beam((a, .496-.156*sin(k*tau/12), z-.28+k*.097),
                   (a, .496-.156*sin((k+1)*tau/12), z-.183+k*.097), .043, m.iron)
    m.rod((x-.507, .774, z-.27), (x+.507, .774, z-.27), .102, m.iron, 8)
    for i in range(6):
        a = x-.269+i*.095
        m.rod((a, .774, z-.27), (a+.051, .774, z-.27), .112, bronze, 8)
    for s in (-1, 1):
        m.rod((x+s*.2, .748, z-.176), (x+s*.204, .18, z-.113), .023, m.iron, 5)

    # A ribbed cap behind the sickles and the old arcade embedded in the ramp.
    for i in range(-4, 5):
        a = 1.392+.142*i
        m.beam((a, 2.376, -2.302), (a, 2.376, -1.244), .048, m.pick(basalt), 2.6)
    for i in range(3):
        a = .45+.21*i
        m.arch(a, .52, -.487, .092, 6, burnt, .042)
        m.box(a, .157, -.518, .14, .391, .067, shadow)
        for s in (-1, 1):
            m.box(a+.091*s, .142, -.478, .047, .383, .053, m.pick(burnt))
    with finish("Earth"):
        for i in range(20):
            x = m.rand(-2.307, -.946)
            m.rubble(x, .123, m.rand(1.71, 2.143), m.rand(.083, .147), m.rand(.102, .246),
                     m.pick(basalt))

    # Sintered fragments have a hot lower lip and a cold upper face.
    for i in range(9):
        a = tau*i/9
        r = .291+.052*sin(5*a)
        u, v = -.544+r*cos(a), -1.128+r*sin(a)
        h = 2.574+.192*cos(2*a)+.038*sin(4*a)
        m.strip((u, 2.325, v), (u+.053*cos(a), h, v+.049*sin(a)),
                m.pick(("512e2a", "674635", "392d2b")),
                [(0, .147), (.72, .11), (1, .073)], 5, a, .094)

    # Each grate has a different run of split iron bars over a recessed hearth.
    with finish("Alloy"):
        for (x, z, r), angle in zip(pools, (.38, -.46, .74)):
            u, v = cos(angle), sin(angle)
            for i in (-2, -1, 0, 1, 2):
                offset = .306*i
                length = r*(.9-offset*offset)**.5
                def end(t):
                    return x+offset*r*u-t*v, .421+.018*sin(i*3.6), z+offset*r*v+t*u
                m.beam(end(-length), end(length if i != 1 else -.09*r),
                       .137*r, m.pick(("463738", "664237", "423538")), 1.24)
        for i in range(4):
            m.box(1.412+.197*i, .202, 1.592, .114, .076, .579, "473737")
