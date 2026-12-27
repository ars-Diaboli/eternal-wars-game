"""Original map art for field blessings, ruins, garrisons and arena encounters."""
from functools import partial
from math import cos, sin, tau

import numpy as np

from site_art import bark, beam, box, brass, face, faces, finish, iron, oak, pick, rand, rod, stone, strip, wood
from site_sacred import ashlar, basalt, dais, gem, gilt, ivory, paving, shadow, step, turned, umber, votive


lichen = ("82954b", "57844a", "456538", "7c853e")
chalk = ("ddcca1", "c4ae88", "ad9b7c", "98866e")


def stepping_stones():
    for i in range(6):
        x = .4+rand(-.059, .059)
        turned(x, .054+i*.14, pick(chalk), [(0, .185), (.028, .179), (.045, .136)], 7, .42)


def leaves(x, z, y, h, count=8):
    for i in range(count):
        a = i*tau/count
        top = rand(.53, 1)*h
        strip((x, y, z), (x+.41*h*cos(a), y+top, z+.41*h*sin(a)), pick(lichen),
              [(0, .068*h), (.48, .102*h), (1, .007*h)], 4, a)


def meadow():
    """Overlapping turf lobes, scree and a worn tread. Leave the old rider approach low."""
    with finish("Earth"):
        for x, z, r in [(-.51, -.51, .43), (-.03, -.49, .43), (.52, -.49, .397),
                        (-.47, -.11, .38), (-.48, .43, .46), (-.51, .705, .237)]:
            stone(x, 0, z, r, rand(.073, .116), pick(("685741", "756343", "6e6347")), .96, 13)
        for i in range(35):
            x, z = rand(-.82, .79), rand(-.77, .77)
            if x > -.17 and z > -.17:
                # Leave space for a rider on the original south-east visit tile.
                x -= .9 if x > .14 else .29
            stone(x, 0, z, rand(.089, .163), rand(.084, .127), pick(("595a32", "697044", "707345", "505327")), n=6)
    for i in range(12):
        x, z = rand(.13, .63), rand(.034, .79)
        r, h = rand(.066, .157), rand(.028, .077)
        strip((x, 0, z), (x, h, z), pick(("969180", "b2a693", "7c7669")),
              [(0, r), (.66, r), (1, .74*r)], 5, rand(0, tau), rough=.13, aspect=.79)


def grass_tuft(x, z, h, count=7):
    """Bent and folded blades, from shaded basal litter to straw tips."""
    with finish("Leaf"):
        for i in range(count):
            a = tau*i/count + rand(-.38, .38)
            u, v, w = cos(a), sin(a), rand(.072, .133)*h
            length, pitch = rand(.38, .91)*h, rand(.43, 1)*h
            def p(t, y, d=0):
                return x+t*u-d*v, y, z+t*v+d*u
            low = p(.06*h, .044)
            fold = p(length*.36, .053+pitch*.71)
            tip = p(length, .05+pitch*.86)
            c = pick(("797842", "948449", "5a642c", "666b34", "929055"))
            for s in (-1, 1):
                edge = p(length*.37, .038+pitch*.71, s*w)
                face([low, edge, fold][::s], c, .76)
                face([fold, edge, tip][::s], c, 1.15)


def mushroom(x, z, h, r):
    """Sienna woodland caps with curled margins, a fluted stem and radial gills."""
    tilt = rand(-.37, .37)
    n = 17 if r > .153 else 10
    drift = rand(-.34, .34)*r
    with finish("Fungus"):
        strip((x, .038, z), (x+drift, h, z), pick(("dfc49a", "ddc7aa", "c5ae89")),
              [(0, .395*r), (.27, .317*r), (.66, .201*r), (.93, .229*r), (1, .277*r)], 8, rough=.096)
        a0, dome = rand(0, tau), rand(.43, .81)
        cap = pick(("a34f2b", "8f4329", "ac6536", "8c5333", "b07941"))
        angles = [a0+tau*i/n for i in range(n)]
        def point(a, width, lift):
            f = width*r*(1+.075*sin(3*a+a0)+.051*sin(5*a))
            return (x+drift+f*cos(a), h+r*lift+f*(tilt*cos(a)+.082*sin(4*a+a0)), z-.85*f*sin(a))
        profile = [(0, -.052), (.57, -.17), (.956, -.106), (1, .016), (.913, dome*.44),
                   (.653, dome*.844), (.28, dome), (0, dome*1.022)]
        rings = [[point(a, w, y) for a in angles] for w, y in profile]
        colors = ["947757", "c9ae83", "d3ab74", "b67a46", cap, cap, cap]
        for j, (lo, hi) in enumerate(zip(rings, rings[1:])):
            for i in range(n):
                poly = [lo[i-1], lo[i], hi[i], hi[i-1]]
                if j == 0:
                    poly.pop(0)
                if j == len(colors)-1:
                    poly.pop()
                stain = .89 + .08*cos(3*angles[i]+a0) + .08*sin(2*angles[i]+j)
                face(poly, colors[j], rand(.92, 1.05)*(.73 if j < 2 and i%2 else stain))
        if r > .153:
            for a in angles:
                face([point(a, .20, -.054), point(a+.071, .887, -.123), point(a, .68, -.235)], "b49266")


def faerie_ring():
    from site_waters import fringe

    meadow()
    # Decaying hazel at the back shelters the tallest group. Broken boughs lead into the ring.
    with finish("Bark"):
        strip((-.47, .114, -.681), (.697, .232, -.628), "69503c",
              [(0, .087), (.36, .104), (.92, .16), (1, .117)], 11, rough=.19)
        for x, y, z, u, v, w in [(.5,.188,-.63,.69,.677,-.754), (.59,.483,-.70,.846,.596,-.672),
                                   (.23,.143,-.663,.072,.448,-.705), (.589,.154,-.577,.788,.051,-.248)]:
            strip((x,y,z), (u,v,w), "69503c", [(0, .071), (.72, .042), (1, .018)], 7, rough=.24)
    # Oval ring following the diagonal of the clearing, clear of the rider's path.
    def ring(a):
        return -.288+.446*cos(a)-.168*sin(a), -.167+.471*sin(a)-.184*cos(a)
    for i in range(16):
        a = tau*(i+rand(-.16, .16))/16
        x, z = ring(a)
        r = rand(.079, .13)
        mushroom(x, z, .106+rand(.72, 1.49)*r, r)
        grass_tuft(x-.04, z+.061, rand(.117, .214))
        if i%3 == 0:
            mushroom(x-.067, z+.091, .169, .068)
    for x, z, h, r in [(.174,-.487,.565,.266), (.565,-.418,.382,.195), (.682,-.242,.234,.124),
                       (-.69,.314,.392,.179), (-.55,.492,.244,.114), (-.34,-.636,.371,.167)]:
        mushroom(x, z, h, r)
        grass_tuft(x, z+.047, .264)
    for i in range(9):
        a = tau*i/9
        stone(-.288+.241*cos(a), .025, -.167+.235*sin(a), rand(.037, .106), .092, pick(basalt), n=6)
    for x, z, h in [(-.617,-.547,.367), (-.752,-.231,.201), (-.764,.105,.208), (.558,-.642,.317),
                    (.607,-.185,.238), (-.337,.702,.161), (-.492,.585,.247), (-.241,-.627,.264)]:
        fringe(x, z, .043, h)
    for i in range(36):
        a = tau*i/36
        x, z = ring(a)
        grass_tuft(x, z, rand(.121, .221), 5)


def clover(x, y, z, r, leaf_count):
    """Folded leaflets with a broken, pale chevron and scalloped outer margin."""
    rod((x-.027, .048, z+.03), (x, y, z), .041*r, "647238", 4)
    turn = rand(0, tau)
    for i in range(leaf_count):
        a, lift = turn+tau*i/leaf_count+.08*sin(turn+3*i), rand(-.19, .349)
        c = pick(("4d6c36", "5e793c", "4d753f", "52672c", "3e6036", "718746"))
        def p(u, v, h):
            return x+r*(u*cos(a)+v*sin(a)), y+r*(h+lift*v), z+r*(v*cos(a)-u*sin(a))
        # Two surfaces meet at a creased midrib.
        for s in (-1, 1):
            edge = [p(0, 0, 0), p(.297*s,.404,.17), p(.383*s,.534,.211),
                    p(.405*s,.753,.29), p(.351*s,.875,.31), p(.244*s,.965,.298),
                    p(.117*s,.952,.262), p(0,.863,.214)]
            vein = [p(0,.628,.084), p(0,.702,.123)]
            for j, poly in enumerate(([edge[0], vein[0], edge[1]], [vein[0], vein[1], edge[2], edge[1]],
                                      [vein[1], *edge[:1:-1]])):
                face(poly[::s], "7e9555" if j == 1 else c, 1 if s == 1 else .89)


def clover_field():
    meadow()
    # A sunken boundary stone and fragments of slate emerge through a flowering meadow.
    for i in range(10):
        stone(rand(-.773, .68), 0, rand(-.663, -.43), rand(.113, .186), rand(.17, .409), pick(basalt))
    for i in range(48):
        x, z = rand(-.776, .739), rand(-.78, .708)
        if x > -.23 and z > -.23:
            x = -.251 - .49*(x+.23)
        grass_tuft(x, z, rand(.129, .256), 5)
        with finish("Leaf"):
            clover(x, rand(.153, .341), z, rand(.109, .192), 3)
    with finish("Leaf"):
        for x, z, r, h in [(-.385,-.378,.331,.516), (.444,-.356,.24,.381), (-.443,.332,.263,.413)]:
            clover(x, h, z, r, 4)
    # Dense white clover heads, the younger florets still tinged with pink.
    for i in range(15):
        x, z, y = rand(-.779, .683), rand(-.72, .713), rand(.369, .535)
        if x > -.075 and z > -.075:
            x = -.13 - .81*(x+.075)
        with finish("Leaf"):
            rod((x-.032, .063, z), (x, y, z), .007, "7b8548", 4)
            for k in range(14):
                a, f = k*2.39996, k/14
                r = .061*(1-f*f)**.5
                dx, dz = r*cos(a), r*sin(a)
                base = (x, y-.028, z)
                tip = (x+dx, y+.069*f, z+dz)
                for s in (-1, 1):
                    face([base, tip, (x+.61*dx-s*.35*dz, y+.058*f+.011, z+.61*dz+s*.35*dx)][::s],
                         pick(("eadfc2", "d5b9a2", "d29898", "e2d7b6")))


def mineral_spring():
    from site_waters import mineral_spring as draw
    draw()


# Per-face arc distance and band position for the translucent shader.
rainbow_uv = {}


def rainbow():
    from site_waters import clear, fringe, water

    meadow()
    # Rain over a dark hollow. A single translucent curtain resolves into the spray.
    rainbow_uv.clear()
    colors = ("b84d49", "d78952", "e1be73", "89b478", "60a5a1", "668abd", "896c9c")
    cuts = 36
    def vertex(t, band):
        a = tau*t*.5
        w = .82-.23*band
        return w*cos(a), .129+(1.156-.236*band)*sin(a), -.028-.417*sin(a)-.336*cos(a)
    with finish("Rainbow"):
        for j, c in enumerate(colors):
            for i in range(cuts):
                u, v = i/cuts, j/len(colors)
                t, w = (i+1)/cuts, (j+1)/len(colors)
                quad = [(u, v), (t, v), (t, w), (u, w)]
                rainbow_uv[len(faces)] = np.array(quad)
                face([vertex(*p) for p in quad], c)

    # Slick stones, a dark reflecting pool and the sparse grass of the spray zone.
    for j in range(18):
        a, r = tau*(j+.5)/18, rand(.073, .16)
        x, z = .076+.613*cos(a), -.438+.306*sin(a)
        stone(x, 0, z, r, rand(.147, .26), pick(("696661", "806d59", "625f57", "817868")), n=8)
        if j%2:
            grass_tuft(x, z, rand(.121, .18) if z > -.31 else rand(.173, .289))
    for i in range(12):
        x, z = rand(.297, .782), rand(-.738, -.327)
        stone(x, 0, z, rand(.089, .171), rand(.262, .664), pick(basalt), n=8)
        if i%2 == 0:
            with finish("Earth"):
                stone(x-.023, .091, z+.081, .101, .208, "687444", n=6)
    for i in range(7):
        grass_tuft(rand(-.749, -.386), rand(-.624, -.316), rand(.264, .377))

    # Weathered, riveted bronze pot. Mottled verdigris gathers below the rolled lip.
    x, z = -.454, .361
    with finish("Alloy"):
        turned(x, z, "58473b", [(.043,.16), (.091,.214), (.259,.276), (.35,.249),
                                (.421,.202), (.445,.221), (.462,.207)], 18)
        for y, r, c in [(.102,.216,"735836"), (.279,.276,"8d663c"), (.396,.229,"3b6760"), (.45,.226,"af854a")]:
            turned(x, z, c, [(y-.012,r-.009), (y,r), (y+.015,r-.004)], 18)
        for j in range(13):
            a = tau*j/13
            rod((x+.261*cos(a),.28,z+.261*sin(a)), (x+.281*cos(a),.28,z+.281*sin(a)), .016, "a47b44", 5)
        for s in (-1, 1):
            def eye(a):
                return x+s*(.271+.068*cos(a)), .33+.074*sin(a), z
            for i in range(10):
                rod(eye(i*tau/10), eye((i+1)*tau/10), .014, "956e46", 5)
        turned(x, z, "b48942", [(.44,.193), (.481,.126), (.502,.044)], 13)
        for i in range(72):
            a, r = rand(0, tau), rand(.012, .168)
            u, v = x+r*cos(a), z+r*sin(a)
            y = .509-.255*r+rand(0, .018)
            rod((u,y-.012,v), (u+rand(-.004,.004),y,v+rand(-.003,.003)), .034,
                pick(("bb813c", "edb654", "ffdc85", "d2923f")), 8)
    for i in range(8):
        grass_tuft(x+.313*cos(i*tau/8), z+.313*sin(i*tau/8), rand(.142,.26))
    water(.061, -.438, .136, .602, clear, .499)
    for x, z, h in [(-.633,-.322,.312), (.572,-.279,.268), (.721,-.247,.229), (-.639,.586,.229),
                    (.418,-.538,.324), (-.267,-.659,.213), (-.292,.636,.289), (.118,-.192,.209)]:
        fringe(x, z, .094, h)


def rally():
    paving(.416)
    dais(-.508, -.439, .382, basalt)
    rod((-.508, .163, -.439), (-.508, 1.816, -.439), .048, wood)
    for y in (.264, .372, 1.132, 1.728):
        turned(-.508, -.439, brass, [(y, .069), (y+.064, .071)], 8)
    gem(-.508, 1.882, -.439, .071, gilt)
    # Sewn, forked field standard in neutral charcoal and ochre. Two pale saltire bands
    # distinguish it from the small solid player pennants that mark ownership.
    def cloth(i, j):
        u, v = i/16, j/8
        return (-.512+1.328*u-.223*min(v, 1-v)*u**6, 1.753-.694*v-.13*sin(u*3.1),
                -.426+.18*sin(u*6.4+.83*v)+.208*v-.111*u)
    for i in range(16):
        for j in range(8):
            c = "43343a" if j < 4 else "b57f37"
            if j in (0, 7) or abs(i-2*j) < 2 or abs(15-i-2*j) < 2:
                c = ivory
            points = [cloth(i, j), cloth(i, j+1), cloth(i+1, j+1), cloth(i+1, j)]
            face(points, c)
            face(points[::-1], c)
    # A pair of horizontal rope-tensioned war drums beneath the standard.
    for x, z, r, y in [(-.432, .394, .319, .618), (.389, -.374, .248, .469)]:
        turned(x, z, wood, [(0, r*.863), (y, r)], 12)
        for h in (.065, y-.047):
            turned(x, z, brass, [(h, r*1.041), (h+.061, r*1.041)], 12)
        turned(x, z, ivory, [(y, r*.947), (y+.027, r*.947)], 12)
        for i in range(16):
            def tie(k):
                return x+r*1.017*cos(k*tau/16), .103 if k%2 else y-.022, z+r*1.017*sin(k*tau/16)
            rod(tie(i), tie(i+1), .013, oak, 4)
        for s in (-1, 1):
            tip = (x+s*r*.69, y+.077, z-r*.524)
            rod((x-s*r*.683, y+.048, z+r*.672), tip, .019, bark, 5)
            rod(tip, (tip[0]+s*.03, tip[1], tip[2]-.03), .043, "b49566", 7)


def sphinx():
    """The riddle court. A solar disk, hieroglyphs and broken pylons flank a sealed door."""
    paving(0, .828)
    sandstone = ("d0a063", "e1b478", "c08c57", "d3a771")
    lapis = "265174"
    step(0, -.472, 0, 2.71, .887, .143, sandstone[2])
    step(0, -.341, .133, 1.194, .574, .095, chalk[0])
    box(0, .203, -.542, 1.42, 1.01, .484, shadow)
    for s in (-1, 1):
        x = .875*s
        # Battered walls and contrasting fillets beneath the cavetto cornice.
        for i in range(8):
            step(x, -.457, .116+i*.163, .93-.038*i, .78-.033*i, .166, pick(sandstone))
        for y, w, c in [(1.398, .691, lapis), (1.468, .746, brass), (1.541, .843, sandstone[1])]:
            box(x, y, -.457, w, .081, w*.76, c)
        if s == -1:
            for j in range(3):
                step(x, -.457, 1.62+j*.077, .655-j*.167, .486-j*.141, .083, pick(sandstone))
            turned(x, -.457, brass, [(1.857, .131), (2.024, .012)], 4)
        else:
            for i in range(6):
                box(x+rand(-.234, .221), 1.61, -.475+rand(-.163, .166),
                    .172, rand(.073, .208), .124, pick(sandstone), .11)
        for j in range(3):
            y = .466+j*.284
            z = -.048-j*.032
            for u in (-1, 1):
                beam((x, y-.103, z), (x+.142*u, y, z-.012), .043, lapis)
                beam((x, y+.103, z-.023), (x+.142*u, y, z-.012), .043, lapis)
            rod((x, y, z-.047), (x, y, z), .045, brass)
        box(.39*s, .161, -.259, .116, 1.047, .223, chalk[0])
        for i in range(3):
            box(.39*s, .247+i*.364, -.237, .155, .047, .266, brass)
        step(.974*s, .39, 0, .784, .928, .109, sandstone[2])
        for j in range(2):
            for i in range((5 if s == 1 else 3) - j*2):
                y = .106+i*.183
                turned((.783+.37*j)*s, .283+.248*j, pick(sandstone),
                       [(y, .155), (y+.158, .157), (y+.181, .128)], 9)
        for i in range(9):
            stone(s*rand(.678, 1.264), .081, rand(.42, .798), .088, rand(.143, .326), pick(chalk), n=6)
    step(0, -.484, 1.139, 1.334, .684, .139, sandstone[1])
    step(0, -.484, 1.271, 1.201, .613, .124, lapis)
    rod((0, 1.311, -.499), (0, 1.516, -.317), .318, brass, 20)
    rod((0, 1.492, -.338), (0, 1.548, -.286), .231, "cd5d32", 16)
    for j in range(3):
        for s in (-1, 1):
            strip((.059*s, 1.392-j*.084, -.121), (s*(.621-j*.085), 1.457-j*.081, -.119),
                  brass, [(0, .048), (.828, .044), (1, .013)], 5)


def sword(x, y, z, dx, dy, dz, w):
    """A broad diamond-section blade with a bronze guard, leather grip and faceted pommel."""
    a = np.array([x, y, z])
    axis = np.array([dx, dy, dz])
    b = a+axis
    side = np.array([dz, 0, -dx]) if abs(dy) < .1 else np.array([dy, -dx, 0])
    side = side/np.linalg.norm(side)
    with finish("Alloy"):
        r = w*.278 if abs(dy) < .1 else w
        strip(a, b, "cfdae2", [(0, .045*r), (.137, r*.803), (.866, .947*r), (1, r)],
              4, aspect=1/.278 if abs(dy) < .1 else .278)
    rod(b-2.37*w*side, b+2.37*w*side, .34*w, brass, 6)
    for s in (-1, 1):
        rod(b+side*s*2.091*w, b+side*s*2.447*w, .464*w, brass, 6)
    rod(b, b+.283*axis, w*.418, bark, 7)
    for j in range(3):
        t = .068+j*.068
        rod(b+t*axis, b+(t+.022)*axis, .447*w, brass, 6)
    rod(b+.251*axis, b+.319*axis, .741*w, brass, 8)


def tomb():
    paving(.45, dark=True)
    # A stone coffin, its lid bearing a shield and a full-length sword.
    step(0, -.47, 0, 1.667, .874, .149, basalt[2])
    step(0, -.47, .144, 1.487, .72, .388, umber)
    for j in range(7):
        x = -.649+.217*j
        box(x, .157, -.111, .133, .363, .119, pick(ashlar))
        box(x, .223, -.061, .082, .247, .031, basalt[0])
    step(0, -.47, .514, 1.618, .809, .137, ashlar[1])
    step(0, -.47, .649, 1.468, .681, .063, basalt[1])
    turned(.267, -.47, brass, [(.717, .26), (.754, .254)], 12)
    turned(.267, -.47, "874137", [(.751, .221), (.799, .16)], 12)
    sword(.632, .826, -.47, -.911, 0, 0, .093)
    # A broken memorial slab with an old gilt cross and clustered votives.
    dais(-.464, .464, .412, basalt)
    step(-.47, .406, .137, .492, .334, .197, ashlar[2])
    strip((-.47, .27, .404), (-.47, 1.309, .404), "928979",
          [(0, .265), (.53, .221), (.773, .262), (1, .074)], 4, tau/8, aspect=.481)
    box(-.47, .483, .498, .058, .649, .048, brass)
    box(-.47, .879, .499, .351, .064, .052, brass)
    for i in range(4):
        votive(-.713+i*.157, .671, .139, rand(.17, .313), .045)


def garrison(vertical):
    # Keep a whole tile open between the towers for the owner, attacker or guard.
    for i in range(7):
        for j in range(3):
            box(-.352+j*.352, 0, -.382+.128*i, .344, .035, .123, pick(ashlar), .014)
    for s in (-1, 1):
        x = s*.969
        h = 1.016 if vertical and s < 0 else 1.333
        turned(x, 0, basalt[2], [(0, .442), (.179, .442), (.379, .363), (h, .338)], 12)
        for i in range(5):
            y = .242+i*(h-.242)/5
            turned(x, 0, pick(ashlar), [(y, .377-.008*i), (y+(h-.24)/5-.011, .373-.008*i)], 12)
        for i in range(8):
            a = i*tau/8
            u, v = cos(a), sin(a)
            rod((x+u*.36, .532, v*.36), (x+u*.35, .803, v*.35), .036, shadow, 5)
            rod((x+u*.346, h-.174, v*.346), (x+u*.407, h, v*.407), .052, bark, 5)
        turned(x, 0, basalt[1], [(h-.077, .38), (h+.021, .444), (h+.106, .444)], 12)
        turned(x, 0, wood, [(h+.081, .371), (h+.127, .371)], 12)
        # A trapdoor in the timber fighting platform.
        box(x, h+.121, -.035, .289, .031, .286, bark)
        for i in range(5):
            box(x-.104+i*.052, h+.15, -.035, .049, .021, .246, oak)
        for i in (-1, 1):
            box(x, h+.168, -.035+.067*i, .287, .023, .03, iron)
        for i in range(10):
            a = tau*i/10
            def at(t):
                return x+.365*cos(t), h+.187, .365*sin(t)
            beam(at(a-.152), at(a+.152), .137, pick(ashlar), 1.33)
        # The gate hinge and raised outer stakes bracket the pass on both sides.
        for j in (-1, 1):
            for k in range(3):
                u, v = s*(.597+k*.092), j*.33
                strip((u, 0, v), (u, .547+k*.093, v), wood, [(0, .052), (.761, .06), (1, .005)], 6)
            beam((.57*s, .245, j*.379), (.817*s, .245, j*.379), .064, iron)
            votive(s*1.287, .32*j, 0, .503, .071)


def combat(vertical):
    if vertical:
        paving(0, .493, True)
    else:
        oriented(partial(paving, 0, .493, True))
    start = len(faces)
    dais(0, -.481, .421, basalt)
    turned(0, -.481, ashlar[1], [(.119, .337), (.212, .331)], 12)
    turned(0, -.481, basalt[2], [(.201, .327), (.312, .313), (.36, .266)], 12)
    for s in (-1, 1):
        sword(-.249*s, .272, -.303+.041*s, .498*s, .817, -.301, .073)
    # A tilted crimson buckler over two crossed swords.
    a, b = np.array([0, .491, -.493]), np.array([0, .817, -.188])
    strip(a, b, brass, [(.34, .322), (.591, .329), (.62, .293)], 16)
    strip(a, b, "952f32", [(.608, .286), (.763, .245), (.89, .117)], 16)
    strip(a, b, brass, [(.847, .131), (.961, .116), (1, .044)], 12)
    for i in range(12):
        angle = tau*i/12
        p = a+(b-a)*.607 + [.311*cos(angle), .211*sin(angle), -.225*sin(angle)]
        rod(p, p+(b-a)*.066, .022, iron, 5)
    for s in (-1, 1):
        votive(s*.369, -.229, 0, .338, .061)
    if not vertical:
        # Place the crest west of the visit tile with its crossed blades still readable from the south.
        for i in range(start, len(faces)):
            poly, tint, pigment = faces[i]
            faces[i] = (np.asarray(poly)+[-.5, 0, .427], tint, pigment)


def oriented(draw):
    """A quarter turn about the footprint centre preserves both winding and the open tile."""
    start = len(faces)
    draw()
    for i in range(start, len(faces)):
        poly, tint, pigment = faces[i]
        faces[i] = (np.asarray(poly)[:, [2, 1, 0]] * [1, 1, -1], tint, pigment)


MODELS = {
    "buff.faerie-ring": faerie_ring,
    "buff.mineral-spring": mineral_spring,
    "buff.clover-field": clover_field,
    "buff.rainbow": rainbow,
    "buff.rally-flag": rally,
    "sphinx": sphinx,
    "loot.warriors-tomb": tomb,
    "garrison": partial(garrison, False),
    "garrison.vertical": partial(oriented, partial(garrison, True)),
    "combat-place": partial(combat, False),
    "combat-place.vertical": partial(combat, True),
}
