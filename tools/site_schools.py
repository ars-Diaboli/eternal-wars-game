"""Visitable places of learning, trials and astronomy, plus the single-cell prison."""
from math import cos, sin, tau

from site_art import (
    arch, bark, beam, box, brass, coal, face, finish, iron, m, oak, pick, post,
    rand, rod, roof, stone, strip, timber, wall, wood,
)
from site_village import (
    approach, bone, clay, crow, door, grape, hall, indigo, lamp, lime, peacock, spire,
)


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


def library():
    hall(.179, -.489, 1.317, .639, .818, .393, indigo, bone, bays=2)
    door(.505, -.165)
    # Round archive tower with a corbelled reading gallery.
    x, z = -.451, -.412
    strip((x, 0, z), (x, 1.352, z), lime,
          [(0, .393), (.183, .324), (.608, .324), (.669, .413), (.722, .408), (.759, .336), (1, .342)], 12)
    for y, r in ((.119, .397), (.819, .377), (.963, .412), (1.285, .376)):
        ring(x, y, z, r, .051, brass)
    for i in range(12):
        a = i*tau/12
        u, v = cos(a), sin(a)
        rod((x+.341*u, 1.01, z+.341*v), (x+.341*u, 1.295, z+.341*v), .04, bone, 6)
    lamp(x, .437, z+.319)
    spire(x, z, .45, 1.336, .591, indigo)
    # Books beneath the open folio on the front lectern.
    box(x, 0, .413, .711, .42, .449, post)
    for i in range(10):
        box(x+.061*(i-4.5), .072, .647, .056, rand(.209, .339), .061, pick((peacock, bark, clay[1], oak)))
    box(x, .406, .409, .802, .084, .548, wood)
    book(x, .513, .412, .401)


def marletto():
    hall(.362, -.489, .958, .629, .683, .217, clay, "918171", 1)
    door(.493, -.172, .183, .318)
    x, z = -.391, -.339
    ring(x, 0, z, .389, 1.387, "8e8477")
    # Stagger the redoubt's masonry courses. The angled corner spurs buttress the drum.
    for j in range(8):
        for i in range(11):
            a = (i+.5*(j%2))*tau/11
            b = a+.97*tau/11
            def point(t):
                return (x+.396*cos(t), .087+.16*j, z+.396*sin(t))
            beam(point(a), point(b), .151, pick(m.granite), .691)
    for i in range(6):
        a = i*tau/6
        u, v = cos(a), sin(a)
        beam((x+.479*u, .04, z+.479*v), (x+.39*u, .848, z+.39*v), .113, "b39980")
    for y, r in ((.024, .471), (.825, .46), (1.24, .446), (1.321, .507)):
        ring(x, y, z, r, .116, "bbac91")
    for dx in (-.166, .166):
        box(x+dx, .953, z+.396, .053, .249, .055, coal)
    spire(x, z, .506, 1.435, .527, clay)
    # A red shield and a boss mounted on a rack beside the tower.
    for s in (-1, 1):
        beam((x+.235*s, .014, .762), (x+.154*s, .719, .461), .065, post)
        beam((x+.234*s, .015, .271), (x+.154*s, .719, .461), .065, oak)
    strip((x, .115, .782), (x, .714, .463), brass, [(0, .018), (.413, .284), (1, .302)], 6, aspect=.231)
    strip((x, .19, .808), (x, .681, .541), clay[0], [(0, .028), (.413, .241), (1, .259)], 6, aspect=.244)
    bead(x, .461, .702, .091, brass)


def stadium(magic):
    # The open quarter of both rings is the entire SE tile. Carry the sand to the approach.
    n = 15
    start, sweep = tau/4+.14, .75*tau-.28
    sand = "94837f" if magic else "d4ae7c"
    trim, stonework = (brass, "726d85") if magic else (lime, "af7249")
    ring(0, 0, 0, .634, .035, sand, 24)
    for i in range(n+1):
        a, b = start+sweep*i/n, start+sweep*(i+1)/n
        h = (.593 if magic else .462) + (.243 if 4 <= i <= 11 else 0)
        def place(t, r, y):
            return (r*cos(t), y, r*sin(t))
        strip(place(a, .771, .036), place(a, .771, h+.062), pick(m.limestone),
              [(0, .095), (.15, .076), (.866, .057), (1, .082)], 7)
        if i < n:
            for j in range(3):
                r, y = .482+.102*j, .076+.096*j
                beam(place(a, r, y), place(b, r, y), .114, pick(m.granite if magic else m.limestone))
            beam(place(a, .773, h-.126), place(b, .773, h-.126), .218, stonework, .569)
            beam(place(a, .773, h+.024), place(b, .773, h+.024), .114, trim, 1.76)
        if i%3 == 0:
            ring(*place(a, .765, h+.071), .085, .117, trim, 8)
            strip(place(a, .766, h+.174), place(a, .766, h+.45), grape if magic else clay[0],
                  [(0, .069), (.38, .099), (1, .006)], 6)
    # A raised focus distinguishes the spell court from the sandy fighting pit.
    if magic:
        x, z = -.254, -.254
        for y, r, col in ((.034, .339, crow[0]), (.101, .279, brass), (.161, .211, crow[1])):
            ring(x, y, z, r, .067, col)
        with finish("Alloy"):
            bead(x, .408, z, .194, "b998d3")
        for i in range(6):
            a = tau*i/6
            rod((x+.176*cos(a), .203, z+.176*sin(a)), (x+.241*cos(a), .498, z+.241*sin(a)), .021, brass)
    else:
        for i in range(14):
            a = i*tau/14
            beam((.347*cos(a), .037, .347*sin(a)),
                 (.347*cos(a+tau/14), .037, .347*sin(a+tau/14)), .03, bone)
        for s in (-1, 1):
            box(-.277+s*.204, .038, -.269, .152, .014, .111, "946549")


def training_grounds():
    approach(.507)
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
        beam((-.431+.306*s, .159, .493), (-.431-.267*s, .798, .414), .067, oak)
        beam((-.431+.081*s, .209, .493), (-.431+.313*s, .413, .463), .045, wood)
    box(-.422, .477, .421, .648, .094, .066, oak)
    for h in (.131, .321):
        box(0, h, -.819, 1.729, .064, .052, timber)
        box(-.813, h, 0, .058, .066, 1.737, timber)
    for i in range(9):
        x, z = -.611+.042*i, -.657
        h = rand(1.09, 1.324)
        ring(x, 0, z, .015, h, wood, 6)
        strip((x, h-.041, z), (x, h+.152, z), iron, [(0, .027), (.38, .051), (1, .003)], 6)
    for x, r in [(-.283, .342), (.488, .263)]:
        for s in (-1, 1):
            beam((x+s*.225, .016, -.164), (x-s*.077, .951, -.548), .073, timber)
            beam((x+s*.244, .016, -.746), (x-s*.071, .819, -.48), .074, post)
        for i, c in enumerate((wood, oak, bone, clay[0], bone, clay[0])):
            d = .027*i
            rod((x, .737+d*.527, -.417+d), (x, .761+d*.527, -.381+d), r*(1-.171*i), c, 14)
        for i in range(3):
            a = x+rand(-.139, .149)
            rod((a, .719, -.306), (a+.051, .629, -.056), .012, post, 5)
            rod((a+.04, .647, -.126), (a+.051, .629, -.056), .021, bone, 5)



def leaves(x, y, z, r, h, pigment):
    strip((x, y, z), (x, y+h, z), pigment,
          [(0, .426*r), (.37, r), (.697, .947*r), (1, .34*r)], 7, rand(0, tau), .083)


def gazebo():
    approach(.497)
    # Eight fluted pillars and a verdigris roof. The lower garden gates lead inside.
    x, z = -.381, -.382
    for y, r, c in ((0, .519, "a59c91"), (.071, .508, lime), (.151, .457, bone)):
        ring(x, y, z, r, .083, c, 8)
    for i in range(8):
        a = i*tau/8
        u, v = x+.369*cos(a), z+.369*sin(a)
        strip((u, .221, v), (u, 1.095, v), bone,
              [(0, .071), (.13, .057), (.722, .041), (.916, .056), (1, .086)], 8)
        for y in (.314, .976):
            ring(u, y, v, .069, .052, brass, 8)
    ring(x, 1.056, z, .491, .091, lime, 8)
    strip((x, 1.113, z), (x, 1.603, z), peacock,
          [(0, .523), (.17, .503), (.701, .433), (.913, .263), (1, .091)], 8)
    for i in range(8):
        a = i*tau/8
        last = None
        for y, r in ((1.123, .526), (1.433, .448), (1.569, .243), (1.609, .082)):
            p = (x+r*cos(a), y, z+r*sin(a))
            if last:
                rod(last, p, .014, brass, 5)
            last = p
    bead(x, 1.656, z, .077, brass)
    for s in (-1, 1):
        for i in range(5):
            a = .217+i*.139
            u, v = (a, -.546) if s == -1 else (-.546, a)
            ring(u, 0, v, .101, .279, lime, 8)
            ring(u, .258, v, .111, .071, bone, 8)
            leaves(u, .291, v, .124, rand(.149, .263), pick(("528061", "668643")))
        u, v = (.739, -.233) if s == -1 else (-.233, .739)
        ring(u, .007, v, .119, .498, lime)
        bead(u, .546, v, .111, bone)


def garden():
    approach(.497)
    # A flowering gold trellis between clipped cypresses and a lily pool.
    for i, (x, z) in enumerate([(-.719, -.715), (-.238, -.591), (-.711, -.092), (.724, -.714)]):
        h = (1.569, 1.202, .937, 1.051)[i]
        ring(x, 0, z, .083, .464, post, 7)
        for j in range(4):
            t = j*.169
            leaves(x, h*(t+.144), z, .178-.026*j, h*(.416-.044*j), pick(("315e44", "537545", "355f4b")))
    for s in (-1, 1):
        x = .46+.307*s
        ring(x, 0, -.284, .093, .725, lime, 8)
        for y in (.106, .666):
            ring(x, y, -.284, .117, .067, brass, 8)
    arch(.46, .721, -.284, .31, 14, (bone, lime), .096)
    for i in range(18):
        t = i*tau/34
        x, y = .462+.329*cos(t), .714+.33*sin(t)
        leaves(x, y-.054, -.283, .092, rand(.137, .229), pick(("548441", "789447")))
        stone(x, y+.061, -.202, .047, .09, pick(("f7bf56", "efd571")), n=5)
    x, z = -.449, .451
    for y, r, c in ((.013, .432, "928264"), (.096, .386, bone), (.168, .328, peacock)):
        ring(x, y, z, r, .086, c)
    for i in range(12):
        t = i*tau/12
        box(x+.375*cos(t), .156, z+.374*sin(t), .119, .108, .117, pick(m.limestone), .018)
        strip((x, .252, z), (x+.258*cos(t), .42+(.105 if i%2 else 0), z+.258*sin(t)),
              pick(("d5a246", "f7cf71")), [(0, .041), (.53, .086), (1, .007)], 6)
    bead(x, .451, z, .104, "fff4b1")


def knowledge_tree():
    approach(.491)
    x, z = -.332, -.349
    strip((x, 0, z), (x-.148, 1.558, z), post,
          [(0, .321), (.211, .228), (.496, .163), (.812, .134), (1, .059)], 10, rough=.143)
    # Low boughs across both blocked arms. Lift bright fruit above the broad leaves.
    branches = [(-.564, -.579, 1.446), (-.176, -.59, 1.31), (-.611, -.047, 1.274),
                (-.252, -.197, 1.524), (.182, -.435, 1.337), (.537, -.538, 1.115),
                (-.437, .24, 1.213), (-.492, .516, .983), (-.372, -.397, 1.724)]
    for i, (u, v, y) in enumerate(branches):
        a = (x, .171, z)
        b = ((x+u)*.5, y-.416, (z+v)*.5)
        strip(a, b, bark, [(0, .145), (.71, .107), (1, .086)], 7, rough=.073)
        strip(b, (u, y+.118, v), wood, [(0, .106), (1, .039)], 7)
        for j in range(6):
            t = j*tau/6
            leaves(u+.136*cos(t), y-.092+rand(-.064, .029), v+.136*sin(t), .172,
                   rand(.209, .344), pick(("568144", "88a043", "406440", "679342")))
        leaves(u, y+.029, v, .221, .287, "9aa94f")
        bead(u+.097, y+.28, v+.032, .077, brass)
        t = tau*i/9
        strip((x, .369, z), (x+.479*cos(t), .058, z+.464*sin(t)),
              pick((bark, wood, post)), [(0, .128), (.682, .079), (1, .018)], 6)
    for u, v in ((.484, -.463), (-.497, .475)):
        for i in range(8):
            t = tau*i/8
            stone(u+.264*cos(t), 0, v+.253*sin(t), .117, rand(.166, .243), pick(m.granite))
    book(.423, .233, -.29, .272)
    box(.423, 0, -.29, .442, .237, .306, "9e9286")


def learning_stone():
    approach(.505)
    x, z = -.402, -.332
    for i in range(18):
        a = tau*i/18
        stone(x+.361*cos(a), 0, z+.352*sin(a), .125, rand(.19, .382), pick(m.granite))
    # Split, inclined stele. The amber angular inscription is inlaid in both face and cap.
    strip((x, 0, z), (x-.087, 1.575, z-.029), "777472",
          [(0, .438), (.188, .47), (.861, .392), (1, .274)], 6, tau/12, .047, .684)
    strip((x-.043, .392, -.053), (x-.121, 1.365, -.097), "453f42",
          [(0, .241), (.817, .293), (1, .211)], 8, aspect=.296)
    for i in range(3):
        y, u, v = .627+.254*i, x-.036-.023*i, .049-.023*i
        for s in (-1, 1):
            beam((u, y-.116, v), (u+.124*s, y, v), .047, brass)
            beam((u, y+.136, v-.01), (u+.124*s, y, v), .047, brass)
    for s in (-1, 1):
        beam((x-.089, 1.606, z-.136), (x-.089+.169*s, 1.598, z-.029), .05, brass)
        beam((x-.089, 1.599, z+.081), (x-.089+.169*s, 1.598, z-.029), .05, brass)
    # Smaller tablets line the path to the tall one.
    for u, v, h in [(.313, -.521, .913), (.709, -.398, .612), (-.562, .564, .602), (-.223, .588, .419)]:
        strip((u, 0, v), (u-.042, h, v), pick(m.granite),
              [(0, .183), (.755, .136), (1, .094)], 6, rough=.048)
        ring(u-.031, .584*h, v, .16, .046, brass, 6)
        for i in range(7):
            a = tau*i/7
            stone(u+.134*cos(a), 0, v+.137*sin(a), .058, rand(.097, .173), pick(m.moss), n=5)


def dream_teacher():
    approach(.477)
    x, z = -.374, -.372
    # Lotus couch and veiled violet pavilion. Each embroidered fold ends in a brass weight.
    for y, r, c in ((0, .541, crow[0]), (.101, .489, brass), (.164, .449, "644376")):
        ring(x, y, z, r, .107, c)
    for i in range(12):
        a = tau*i/12
        u, v = cos(a), sin(a)
        strip((x+.299*u, .207, z+.299*v), (x+.491*u, .465, z+.491*v),
              grape if i%2 else "ac7a9a", [(0, .093), (.477, .126), (1, .006)], 6)
        if i not in (1, 2):
            rod((x+.41*u, .197, z+.41*v), (x+.315*u, .918, z+.315*v), .026, brass, 6)
        b = a+tau/12
        p = [(x+r*cos(t), y, z+r*sin(t)) for t, r, y in (
            (a, .047, 1.593), (b, .047, 1.593), (b, .516, .669), (a, .516, .669))]
        col = grape if i%2 else "684680"
        face(p, col)
        face(p[::-1], col, .679)
        rod(p[0], p[-1], .016, brass, 5)
        bead(p[-1][0], .635, p[-1][2], .038, brass)
    bead(x, 1.663, z, .136, bone)
    hoop(lambda a: (x+.253*cos(a), 1.683+.156*sin(a), z+.223*sin(a)), .021)
    for u, v in [(.479, -.385), (-.451, .484)]:
        ring(u, 0, v, .277, .096, lime)
        for i in range(6):
            a = tau*i/6
            strip((u+.138*cos(a), .096, v+.138*sin(a)), (u+.259*cos(a), .493, v+.259*sin(a)),
                  grape, [(0, .091), (.524, .117), (1, .007)], 6)
        bead(u, .343, v, .139, bone)



def astronomy(astrologer):
    x, z = -.414, -.414
    # Annex faces the road, clear of the main instrument's line of sight.
    hall(.411, -.496, .869, .632, .661, .236, indigo if astrologer else m.slate,
         "867e8c" if astrologer else lime, 1)
    door(.498, -.177, .168, .301)
    h = 1.142 if astrologer else .918
    strip((x, 0, z), (x, h, z), crow[1] if astrologer else "d4c7b1",
          [(0, .443), (.326, .359), (.819, .356), (1, .478)], 12)
    for y, r in ((.126, .437), (h-.249, .388), (h-.063, .479)):
        ring(x, y, z, r, .083, brass)
    for i in range(10):
        a = i*tau/10
        u, v = cos(a), sin(a)
        rod((x+.406*u, .139, z+.406*v), (x+.358*u, h-.198, z+.358*v), .032,
            "b69f80" if astrologer else bone, 6)
    lamp(x, h-.569, z+.365)
    if astrologer:
        # A great brass orrery and a star chart under its base.
        ring(x, h, z, .409, .081, indigo[0])
        ring(x, h+.062, z, .229, .112, brass)
        y = 1.627
        bead(x, y, z, .217, "464e8e")
        hoop(lambda a: (x+.43*cos(a), y+.417*sin(a), z+.118*sin(a)), .026, n=20)
        hoop(lambda a: (x+.329*cos(a), y+.231*cos(a), z+.402*sin(a)), .023, n=20)
        hoop(lambda a: (x+.173*sin(a), y+.344*sin(a), z+.387*cos(a)), .019, n=20)
        rod((x, h+.127, z), (x, y+.447, z), .041, brass)
        for i in range(5):
            a = tau*i/5
            bead(x+.329*cos(a), y+.231*cos(a), z+.402*sin(a), .047, bone)
        ring(x, 0, .476, .381, .139, "817875")
        ring(x, .123, .476, .348, .083, brass)
        ring(x, .197, .476, .312, .046, indigo[0])
        for i in range(8):
            a = tau*i/8
            strip((x, .239, .476), (x+.292*cos(a), .241, .476+.292*sin(a)),
                  bone, [(0, .062), (1, .005)], 4)
    else:
        strip((x, h, z), (x, h+.488, z), bone,
              [(0, .469), (.351, .442), (.618, .372), (.847, .253), (1, .087)], 16)
        # A copper-banded refractor points across the annex roof.
        def tube(t):
            return (x+t*1.078, 1.205+t*.596, z+.043*t)
        strip(tube(0), tube(1), peacock,
              [(0, .096), (.371, .107), (.384, .136), (.642, .152), (.682, .183), (1, .188)], 12)
        for t, r in ((.304, .134), (.367, .146), (.679, .199), (.91, .21), (.996, .211)):
            rod(tube(t), tube(t+.048), r, brass, 12)
        with finish("Alloy"):
            rod(tube(1.043), tube(1.049), .162, "51879e", 12)
        # Garden sundial.
        strip((x, 0, .473), (x, .453, .473), lime, [(0, .287), (.267, .179), (.791, .139), (1, .317)], 10)
        ring(x, .427, .473, .331, .059, brass)
        ring(x, .483, .473, .295, .039, "c4ba9e", 16)
        for i in range(14):
            a = i*tau/14
            beam((x+.221*cos(a), .529, .473+.221*sin(a)), (x+.29*cos(a), .529, .473+.29*sin(a)), .022, bark)
        beam((x, .519, .563), (x, .743, .321), .041, brass)


def prison():
    # The only east-facing door in this group. Keep the whole cage on the western square.
    x = -.49
    for i in range(6):
        box(.161*i, .002, 0, .151, .048-.006*i, .463-.038*i, pick(m.granite), .014)
    ring(x, 0, 0, .437, .158, "777379")
    ring(x, .115, 0, .401, .083, "514c47")
    for y in (.16, .934, 1.02):
        ring(x, y, 0, .414, .069, iron)
    for i in range(14):
        a = (i+.5)*tau/14
        u, v = x+.361*cos(a), .361*sin(a)
        ring(u, .189, v, .031, .823, iron, 6)
        for y in (.251, .856):
            ring(u, y, v, .044, .044, brass, 6)
        rod((u, 1.074, v), (x, 1.412, 0), .033, iron, 6)
        if i%2 == 0:
            strip((u, 1.079, v), (u, 1.234, v), "949397",
                  [(0, .037), (.461, .05), (1, .002)], 5)
    ring(x, 1.392, 0, .096, .074, brass)
    hoop(lambda a: (x+.126*cos(a), 1.546+.123*sin(a), .051*cos(a)), .03, iron)
    box(-.108, .293, 0, .059, .50, .329, iron)
    # Padlock, shackle and keyhole.
    hoop(lambda a: (-.093, .644+.096*cos(a), .084*sin(a)), .025, brass)
    box(-.079, .421, 0, .083, .193, .228, brass)
    rod((-.042, .531, 0), (-.027, .531, 0), .032, coal)
    box(-.038, .463, 0, .024, .077, .035, coal)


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
