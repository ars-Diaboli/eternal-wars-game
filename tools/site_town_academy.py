"""Academy town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import (
    academy, canopy, curtain, drum, gate, hall, lancet, lantern, shadow, sunburst, taper,
)
from site_art import finish, m


def academy_town():
    """Twin peaks of the mage city. The low forge leaves the sky-wheel in clear view."""
    from site_prison import forging

    snow, marble, granite = "dae2e3", "c9c5b6", "858996"
    rock = ("59616e", "777f8a", "646572", "676d79")
    blue, bronze, light = "344a74", "bb8e52", "72bce9"

    def academy_peak(x, z, w, d, h):
        # Split granite shoulders carry the well-hewn marble terraces.
        m.box(x, .097, z, w*.685, h-.107, d*.66, granite)
        for i in range(13):
            a = tau*i/13
            u, v = x+w*.457*cos(a), z+d*.464*sin(a)
            m.strip((u, .045, v), (x*.205+u*.795, h, z*.205+v*.795), m.pick(rock),
                    [(0, .418), (.43, .377), (.87, .313), (1, .227)], 6, rough=.171)
            m.stone(u, .051, v, .337, h*m.rand(.38, .79), m.pick(rock), n=5)
        m.box(x, h-.115, z, w, .127, d, granite)
        m.box(x, h, z, w+.05, .061, d+.05, snow)

    def academy_banner(x, y, z):
        # Split tails and the eight-point star of the Covenant.
        m.beam((x-.191, y, z), (x+.191, y, z), .041, m.brass)
        for s in (-1, 1):
            m.face([(x, y, z), (x, y-.53, z+.029), (x+s*.149, y-.644, z),
                    (x+s*.149, y, z)][::s], blue)
            m.beam((x+s*.147, y, z), (x+s*.147, y-.644, z), .016, bronze)
        for i in range(8):
            a = tau*i/8
            r = .127 if i%2 == 0 else .084
            m.face([(x-.036*sin(a), y-.298+.036*cos(a), z+.047),
                    (x+.036*sin(a), y-.298-.036*cos(a), z+.047),
                    (x+r*cos(a), y-.298+r*sin(a), z+.047)], "f7cd77")

    leading = []

    def academy_lantern(x, z, base, height, radius, crown=True):
        # Stepped drum with an open arcaded lantern above its frost line.
        top = base+height
        m.strip((x, base, z), (x, top, z), granite,
                [(0, radius*1.15), (.38, radius), (.84, radius), (.92, radius*1.13), (1, radius*1.13)], 12)
        for y in (base+.061, top-.18, top):
            drum(x, z, y, .069, radius*1.19, snow if y == top else marble, 12)
        for k in range(8):
            a = k*tau/8
            # The glass sits at the back of a tapered arch. Give the
            # sun-facing bays a pale stone sill and an overhanging hood.
            y = base+height*.297
            w, h = radius*.464, height*.47
            glass = ("537c9e", "416583", "709fb6", "577e92")[k%4]
            lancet(x+radius*sin(a), y, z+radius*cos(a), w, h, glass, a)
            outline = [(-.5, 0), (.5, 0), (.5, .76), (0, 1), (-.5, .76)]
            def reveal(point, depth):
                u, v = point
                r = radius+depth
                return x+r*sin(a)+u*w*cos(a), y+v*h, z+r*cos(a)-u*w*sin(a)
            for j, p in enumerate(outline):
                q = outline[j-1]
                front = .046 if j in (3, 4) else .032
                m.face([reveal(p, .005), reveal(q, .005), reveal(q, front), reveal(p, front)],
                       marble if j == 1 else "666877")
            if k in (0, 1, 7):
                leading.append((reveal(outline[0], .033), reveal(outline[1], .033), .047, marble))
                leading.append((reveal((0, .04), .019), reveal((0, .91), .019), .021, bronze))
            t = a+tau/16
            m.beam((x+radius*sin(t), base, z+radius*cos(t)),
                   (x+radius*sin(t), top-.144, z+radius*cos(t)), .067, marble)
        if crown:
            canopy(academy, x, z, top+.063, radius*1.128, radius*.946)
            taper((x, top+radius, z), (x, top+radius+.277, z), .049, .004, m.brass, 6)

    def academy_construct(x, y, z, building=False):
        # Wedged breastplate, segmented gauntlets and broad squared boots.
        for s in (-1, 1):
            px = x+s*.117
            m.box(px, y, z+.043, .199, .147, .288, m.pick(rock), .069)
            taper((px, y+.094, z), (px, y+.471, z), .114, .089, granite, 6)
            if building and s > 0:
                continue
            elbow = x+s*.338, y+.539, z+.018
            m.stone(x+s*.246, y+.617, z, .181, .259, granite, n=5)
            taper((x+s*.29, y+.718, z), elbow, .108, .081, m.iron, 5)
            taper(elbow, (x+s*.339, y+.333, z+.129), .119, .091, granite, 6)
            m.box(x+s*.339, y+.228, z+.133, .143, .143, .153, m.iron, .034)
        m.strip((x, y+.378, z), (x, y+.841, z), "757679",
                [(0, .211), (.328, .182), (.834, .317), (1, .211)], 7, aspect=.717)
        if building:
            return
        m.strip((x, y+.783, z), (x, y+1.052, z), granite,
                [(0, .114), (.55, .153), (1, .095)], 7)
        m.box(x, y+.905, z+.121, .18, .046, .044, shadow)
        lantern(x, y+.634, z+.185, .067, light)
        m.box(x, y+.458, z+.232, .687, .046, .053, m.iron)
        for i in range(8):
            def link(t):
                return x+.089*(t-4), y+.43-.099*sin(t*tau/16), z+.261
            m.beam(link(i), link(i+1), .036, bronze if i%2 else m.iron)

    # A low trace of curtain follows the snow shelf around the island of bedrock.
    path = [(1.04, 2.89), (1.66, 2.89), (2.89, 1.66), (2.89, -1.66),
            (1.66, -2.89), (-1.66, -2.89), (-2.89, -1.66), (-2.89, 1.66),
            (-1.66, 2.89), (-1.04, 2.89)]
    first = len(m.faces)
    for j in range(13):
        z = (j-6)*.43
        w = min(2.91, 4.1-abs(z))
        if j >= 11:
            for s in (-1, 1):
                m.box(s*(w+.584)*.5, 0, z, w-.584, .134, .435, "a1aab2")
        else:
            m.box(0, 0, z, w*2, .134, .435, "a1aab2")
    for poly, _, _ in m.faces[first:]:
        for v in poly:
            if v[1] == 0:
                v[1] = -.52
    for a, b in zip(path, path[1:]):
        curtain(academy, a, b, .403 if max(a[1], b[1]) > 2 else .682)
        # Spur rock projects just below the battlements with thin snow cornices.
        with finish("Earth"):
            for i in range(5):
                t = (i+.5)/5
                x, z = (1-t)*a[0]+t*b[0], (1-t)*a[1]+t*b[1]
                if abs(x)+abs(z) > 4.38 or abs(z) > 2.45:
                    continue
                h = m.rand(.372, .735)
                m.stone(x, .018, z, .409, h, m.pick(rock), n=6)
                m.stone(x, h*.604, z, .291, .105, snow, n=5)
    gate(academy)
    for s in (-1, 1):
        m.box(s*1.245, .034, 2.812, .902, .561, .721, granite)
        m.box(s*1.245, .585, 2.812, .936, .081, .744, snow)
        academy_construct(s*1.245, .659, 2.809)
        academy_banner(s*.693, 1.034, 1.976)
    for j in range(8):
        for s in (-1, 1):
            m.box(s*.229, 0, 1.81-.246*j, .446, .167, .239, m.pick((granite, marble)), .023)

    # The observatory keep on the high eastern spur. A central gold pivot sits in three
    # inclined bronze circles. A clear gap behind the great ring keeps its silhouette.
    academy_peak(1.277, -1.525, 2.269, 1.641, .938)
    hall(academy, 1.266, -1.52, 1.929, 1.371, 1.056, .393, "56697a", .994)
    for i in range(9):
        m.box(1.243, .111, .126-.104*i, .756, .087+.101*i, .112, marble)
    for s in (-1, 1):
        academy_lantern(1.271+s*.918, -.936, .926, 1.268+.24*s, .26)
        academy_banner(1.275+s*.581, 2.041, -.784)
    x, z = 1.368, -1.674
    academy_lantern(x, z, 1.984, .854, .515, False)
    drum(x, z, 2.88, .127, .565, academy.roof, 16)
    drum(x, z, 2.99, .073, .246, m.brass)
    with finish("Alloy"):
        for j, normal in enumerate(((0, -.355, .935), (.68, .733, 0), (0, .735, .678))):
            points = []
            for i in range(29):
                t = i*tau/28
                u, v = cos(t), sin(t)
                a, b, c = [(.641*u, .599*v, .228*v), (.414*u, -.384*u, .565*v),
                           (.513*u, .348*v, -.377*v)][j]
                points.append((x+a, 3.571+b, z+c))
            forging(points, normal, .043 if not j else .032, "c49753", 6)
        m.rod((x, 2.979, z), (x, 4.197, z), .034, m.brass)
    lantern(x, 3.398, z, .164, light)

    # Cloud temple on a separate needle of rock. Twin rows of white columns
    # frame the sky rather than a solid building. The west stair falls to the lake.
    x, z = -1.606, -1.707
    academy_peak(x, z, 1.554, 1.425, 1.612)
    for i in range(7):
        m.box(x, .575, -.962+.088*i, .807, 1.093-.152*i, .103, marble)
    for s in (-1, 1):
        for i in range(5):
            u, v = x+(i-2)*.314, z+s*.529
            m.strip((u, 1.66, v), (u, 2.615, v), marble,
                    [(0, .122), (.119, .091), (.898, .076), (1, .128)], 7)
        for i in (-1, 0, 1):
            u, v = x+s*.628, z+i*.264
            taper((u, 1.66, v), (u, 2.615, v), .091, .074, marble, 7)
        m.face([(x-.834, 2.719, z+s*.698), (x+.834, 2.719, z+s*.698),
                (x, 3.052, z+s*.698)][::s], "bdc1c7")
        m.face([(x+s*.89, 2.709, z+.719), (x, 3.065, z+.719),
                (x, 3.065, z-.719), (x+s*.89, 2.709, z-.719)][::s], snow)
        m.beam((x+s*.892, 2.703, z+.712), (x, 3.064, z+.712), .084, marble)
        academy_banner(x+s*.476, 2.541, z+.525)
    m.box(x, 2.604, z, 1.729, .128, 1.391, marble)
    sunburst(x, 2.841, z+.721, .018, .147, .03, .003)
    academy_lantern(-.461, -.365, .136, 1.651, .443, False)
    academy_lantern(-.461, -.365, 1.851, 1.134, .296)

    # Hall of Records. Tall leaded lancets below a broken snow mantle.
    x, z = -1.838, .675
    m.box(x, .134, z, 1.326, 1.004, 1.74, "a6a6a7")
    for s in (-1, 1):
        for i in range(5):
            v = z-.68+i*.331
            lancet(x+s*.667, .38, v, .228, .703, "6893b5", s*tau/4)
            m.beam((x+s*.766, .141, v+.164), (x+s*.696, 1.132, v+.164), .097, granite)
        for i in range(8):
            v = z-.971+.242*i
            def tile(t, w):
                return x+s*t*.761, 1.728-t*.606, v+w
            for j in range(4):
                t = j*.25
                m.face([tile(t, 0), tile(t, .244), tile(t+.26, .244), tile(t+.26, 0)][::s],
                       m.pick(("657584", "64727e", "5d6877", "748492")))
            # Windblown snow thins toward the verge on the leeward slope.
            drift = m.rand(.346, .957)
            p, q = tile(0, 0), tile(0, .244)
            a, b = tile(drift, 0), tile(drift*.816, .244)
            m.face([(u, y+.027, w) for u, y, w in (p, q, b, a)][::s], snow)
            m.beam(tile(0, 0), tile(1, 0), .024, granite)
            if i%2:
                p = tile(.981, 0)
                taper(p, (p[0], p[1]-m.rand(.121, .272), p[2]), .039, .002, "9db2c4", 5)
        m.beam((x+s*.762, 1.124, z+.96), (x, 1.734, z+.96), .082, marble)
        m.box(x+s*.561, .126, z+.865, .137, 1.279, .183, granite)
        taper((x+s*.561, 1.376, z+.865), (x+s*.561, 1.808, z+.865), .174, .014, academy.roof)
        lancet(x+s*.384, .38, z+.871, .223, .69, "79acc5")
    for s in (-1, 1):
        m.beam((x+s*.734, 1.137, z-.99), (x+s*.734, 1.137, z+.977), .071, marble)
    m.beam((x, 1.739, z-.988), (x, 1.739, z+.978), .084, marble)
    m.face([(x-.677, 1.112, z+.871), (x+.677, 1.112, z+.871), (x, 1.722, z+.871)], granite)
    m.box(x, .137, z+.881, .386, .692, .074, shadow)
    m.arch(x, .831, z+.917, .202, 9, m.granite, .078)
    m.rod((x, 1.283, z+.867), (x, 1.283, z+.918), .158, m.brass, 10)
    lantern(x, 1.174, z+.913, .112, light)

    # A lamp and a frozen curl of genie light under the little bronze baldachin.
    x, z = .671, .834
    drum(x, z, .094, .178, .49, marble)
    for i in range(6):
        a = i*tau/6
        u, v = x+.39*cos(a), z+.39*sin(a)
        taper((u, .236, v), (u, 1.073, v), .067, .055, marble, 6)
    canopy(academy, x, z, 1.053, .505, .31)
    m.strip((x, .266, z), (x, .629, z), m.brass,
            [(0, .209), (.396, .067), (.72, .205), (1, .169)], 9)
    with finish("Glow"):
        forging([(x+.047*sin(i*.88), .608+i*.046, z) for i in range(10)], (0, 0, 1), .035, light)

    # Construction yard. The unfinished golem awaits an arm hanging from a timber crane.
    academy_construct(1.997, .14, 1.127, True)
    for a in (1.526, 2.507):
        m.box(a, .117, .699, .084, 1.396, .118, m.post)
        m.beam((a, .141, 1.235), (a, 1.058, .716), .092, m.post)
    for y in (.63, 1.076):
        m.box(2.015, y, .705, 1.156, .049, .361, m.plank)
    m.beam((1.493, 1.027, .644), (2.483, 1.761, 1.379), .103, m.timber)
    m.rod((2.41, 1.71, 1.319), (2.41, 1.115, 1.319), .022, m.iron, 5)
    taper((2.41, 1.145, 1.319), (2.41, .845, 1.319), .114, .091, granite)

    # A lit forge under the crane and loose beams on the assembly floor.
    m.box(2.069, .11, -.061, .896, .589, .651, "685550")
    m.box(2.069, .647, -.061, 1.016, .112, .778, snow)
    m.strip((2.26, .721, -.186), (2.26, 1.492, -.186), "6a5a55",
            [(0, .224), (.713, .141), (.843, .178), (1, .151)], 4, tau/8)
    drum(2.26, -.186, 1.491, .013, .112, shadow, 8)
    m.arch(2.038, .341, .311, .228, 7, m.granite, .093)
    m.box(2.038, .152, .289, .381, .261, .062, shadow)
    lantern(2.037, .168, .328, .135, "ff9947")
    for j in range(3):
        m.beam((1.38, .197+j*.067, 1.718), (1.931, .197+j*.067, 1.711-.031*j), .066, m.timber)

    # Mountain pines and boulders bridge the transition down from the cloud stair.
    with finish("Earth"):
        for x, z, h in ((-2.47, -.533, .954), (-2.151, -.437, .683), (-2.549, -.187, .728),
                        (2.471, -.629, .829), (-.826, .618, .528), (-2.336, 1.828, .589)):
            m.stone(x, .099, z, .332, .287, m.pick(rock), n=6)
            for i in range(3):
                y = .217+h*i*.232
                r = h*(.342-.068*i)
                m.strip((x, y, z), (x, y+h*.52, z), "364b50", [(0, r), (1, .011)], 8, rough=.182)
                m.strip((x, y+h*.078, z), (x, y+h*.557, z), snow, [(0, r*.89), (1, .004)], 8, rough=.154)
        for i in range(18):
            s = m.pick((-1, 1))
            x, z = s*m.rand(.747, 2.288), m.rand(.892, 2.139)
            m.rubble(x, .116, z, m.rand(.115, .318), m.rand(.081, .173), snow)
    # Snow load on the temple roof lies in sheets separated by stone ribs.
    for s in (-1, 1):
        for j in range(7):
            v = -2.418+j*.228
            m.beam((-1.606, 3.078, v), (-1.606+s*.871, 2.722, v), .047, marble)
        for j in range(5):
            u = -1.606+s*(.257+j*.143)
            taper((u, 2.642, -1.046), (u, 2.511-m.rand(0, .163), -1.046), .039, .002, "9db2c4", 5)
    m.beam((-1.606, 3.073, -2.458), (-1.606, 3.073, -.942), .092, granite)
    # Small-scale battlements break up the great hall's long ridge.
    for i in range(12):
        m.box(.356+i*.161, 2.032, -.809, .103, .139, .144, marble)
    for x, z, y in ((1.978, -1.738, 2.141), (-.458, -.367, 3.35)):
        m.rod((x, y, z), (x, y+.612, z), .026, m.brass, 6)
        for i in range(6):
            def pennon(j, bottom):
                return x+.082*j, y+.591-.191*bottom-.013*j+.102*bottom*(j/6)**3, z+.051*sin(1.43*j)
            cloth = [pennon(i, 0), pennon(i, 1), pennon(i+1, 1), pennon(i+1, 0)]
            for side in (cloth, cloth[::-1]):
                m.face(side, blue if i != 1 else bronze)

    # Oak leaves recessed under hood moulds, barred with wrought iron and brass.
    for x, y, z, width, height in ((-1.838, .14, 1.601, .341, .65), (1.266, .995, -.753, .304, .648)):
        for i in range(6):
            m.box(x+(i-2.5)*width/6, y, z, width*.157, height, .037, m.pick((m.char, m.post)))
        for s in (-1, 1):
            for h in (.197, .482):
                m.box(x+s*width*.248, y+h, z+.029, width*.436, .036, .038, m.iron)
            m.rod((x+s*.056, y+.341, z), (x+s*.056, y+.341, z+.067), .025, m.brass, 6)
    for x in (-1.187, -2.482):
        m.box(x, .12, 1.541, .209, .147, .311, granite)
        for i in range(4):
            m.box(x, .267+i*.225, 1.541, .161, .214, .234, m.pick((granite, marble)), .033)
    for i in range(7):
        a = i*tau/7
        m.rod((-1.838, 1.283, 1.038), (-1.838+.177*cos(a), 1.283+.177*sin(a), 1.038),
              .014, m.brass, 4)
    for j in range(3):
        m.box(-1.838, .129, 1.69+.144*j, .626, .109-.031*j, .151, marble)

    for start, end, width, tint in leading:
        m.beam(start, end, width, tint)

    # A broken frost line on the exposed edge of the curtain. Wind
    # strips the frozen caps back to darker stone between merlons.
    for a, b in zip(path, path[1:]):
        u, v = b[0]-a[0], b[1]-a[1]
        count = round((u*u+v*v)**.5/.41)
        h = .403 if max(a[1], b[1]) > 2 else .682
        for i in range(count):
            def coping(t, side):
                shift = .174*side/(u*u+v*v)**.5
                return a[0]+u*t-v*shift, h+.066, a[1]+v*t+u*shift
            lo, hi = (i+.241)/count, (i+.759)/count
            tint = m.pick(("9ea4ac", "777f8d", "b6bec2", "b4aca0"))
            m.face([coping(lo, 1), coping(hi, 1), coping(hi, -1), coping(lo, -1)], tint)
    # Bronze and blue stone divide the two white temple slopes into
    # staggered rows where the underlying slate has shed the snow.
    for s in (-1, 1):
        for j in range(3):
            for i in range(5):
                def tile(u, v):
                    return -1.606+s*u*.89, 3.076-u*.356, -2.42+v*.282
                u = (j+.056)/3
                v = (j+.922)/3
                colour = snow if i+j+s > 3 or (i+j)%3 == 0 else "8494a2"
                m.face([tile(u, i), tile(u, i+.96), tile(v, i+.96), tile(v, i)][::s], colour)
        m.box(-1.838+s*.384, .358, 1.57, .284, .067, .163, marble)
        m.box(-1.838+s*.384, .38, 1.579, .028, .637, .048, bronze)
    m.beam((-1.606, 3.086, -2.429), (-1.606, 3.086, -.985), .076, bronze)
