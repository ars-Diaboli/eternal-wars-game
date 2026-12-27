"""Visitable places of learning, trials and astronomy, plus the two-cell prison."""
from math import cos, sin, tau

import site_groves as grove
from site_art import (
    arch, bark, beam, box, brass, coal, face, finish, iron, m, oak, pick, post,
    rand, rod, stone, strip, timber, wood,
)
from site_arenas import stadium
from site_prison import prison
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
    grove.conifer(-.524, -.483, 1.96, .41)
    grove.conifer(-.148, -.615, 1.419, .276)
    grove.conifer(.618, -.69, 1.283, .257)
    for s in (-1, 1):
        x = .46+.307*s
        ring(x, 0, -.284, .093, .725, lime, 8)
        for y in (.106, .666):
            ring(x, y, -.284, .117, .067, brass, 8)
        for i in range(8):
            a = i*tau/8
            ring(x+.084*cos(a), .161, -.284+.084*sin(a), .022, .491, bone, 5)
    arch(.46, .721, -.284, .31, 14, (bone, lime), .096)
    for i in range(11):
        t = i*tau/20
        x, y = .462+.329*cos(t), .714+.33*sin(t)
        grove.tuft(x, y, -.257, .126, count=6)
        stone(x, y+.061, -.202, .047, .09, pick(("f7bf56", "efd571")), n=5)
        if i in (0, 1, 4, 8, 10):
            grove.ivy(x, y, -.195, rand(.209, .579))
    # A gilt lotus opens above the water, in a low mossy stone basin.
    x, z = -.488, .436
    for y, r, c in ((.013, .432, "928264"), (.096, .386, bone), (.168, .328, "316e6a")):
        ring(x, y, z, r, .086, c, 18)
    for i in range(16):
        t = i*tau/16
        stone(x+.375*cos(t), .125, z+.374*sin(t), .095, .163, pick(m.limestone))
        if i % 3:
            grove.tuft(x+.387*cos(t), .179, z+.373*sin(t), .091, count=5)
        strip((x, .252, z), (x+.258*cos(t), .42+(.143 if i%2 else 0), z+.258*sin(t)),
              pick(("d5a246", "f7cf71", "ffe5aa")), [(0, .041), (.53, .082), (1, .007)], 6, aspect=.52)
    bead(x, .451, z, .104, "fff4b1")


def knowledge_tree():
    # Keep the trunk and crown in the rear cell, the illuminated manuscript in front.
    approach(.109)
    grove.elder(-.006, -.473, 2.204, .421)
    for i in range(7):
        a = i*tau/7
        grove.tuft(.261*cos(a), .066, -.466+.291*sin(a), .136)
    x, z = -.22, .192
    for y, r, h in ((0, .196, .103), (.099, .127, .252), (.343, .171, .061)):
        ring(x, y, z, r, h, pick(m.limestone), 8)
    ring(x, .297, z, .143, .024, brass, 8)
    book(x, .397, z, .205)
    for side in (-1, 1):
        box(.109+side*.095, 0, .775, .178, .023, .149, pick(m.limestone), .021)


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
