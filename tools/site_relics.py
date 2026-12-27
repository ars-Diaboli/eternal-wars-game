"""Original map art for field blessings, ruins, garrisons and arena encounters."""
from functools import partial
from math import cos, sin, tau

import numpy as np

from site_art import bark, beam, box, brass, face, faces, finish, iron, pick, rand, rod, stone, strip, wood
from site_sacred import ashlar, basalt, dais, ivory, paving, shadow, step, turned, umber, votive


lichen = ("82954b", "57844a", "456538", "7c853e")
chalk = ("ddcca1", "c4ae88", "ad9b7c", "98866e")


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


def footing(x, z, w, d, colors):
    """Exposed roots of a plinth, with grit in the beds and dark soil at the joints."""
    with finish("Earth"):
        for i in range(14):
            a = tau*i/14
            r = rand(.056, .114)
            stone(x+w*cos(a), .004, z+d*sin(a), r, rand(.073, .157), pick(colors), n=5)


def war_drum(x, z, r, h):
    # Sectioned oak shell with a skin stretched over the top lip.
    turned(x, z, bark, [(.023, r*.82), (h*.47, r*.98), (h, r*.945)], 12)
    for i in range(12):
        def stave(k, y, f):
            return x+r*f*cos(k*tau/12), y, z+r*f*sin(k*tau/12)
        a, b = i, i+.962
        c = pick(("734434", "623b30", "794936", "604538"))
        with finish("Timber"):
            for y, t, u, v in ((.035, .46*h, .856, 1), (.46*h, h, 1, .968)):
                face([stave(a, y, u), stave(a, t, v), stave(b, t, v), stave(b, y, u)], c)
    for f, y in ((.91, .017), (1.025, h-.063)):
        turned(x, z, iron, [(y, r*f), (y+.072, r*f)], 12)
        turned(x, z, brass, [(y+.034, r*f+.009), (y+.057, r*f+.009)], 12)
    turned(x, z, "c4aa80", [(h, r*.976), (h+.024, r*.934)], 12)
    for i in range(12):
        def tie(k):
            return stave(k, .053 if k%2 else h-.044, 1.058)
        rod(tie(i), tie(i+1), .013, "b09873", 4)
    for s in (-1, 1):
        tip = (x+s*r*.69, h+.079, z-r*.524)
        rod((x-s*r*.683, h+.042, z+r*.672), tip, .019, bark, 5)
        rod(tip, (tip[0]+s*.03, tip[1], tip[2]-.03), .044, "ad9272", 7)


def rally():
    paving(.416, dark=True)
    x, z = -.538, -.439
    dais(x, z, .365, basalt)
    footing(x, z, .346, .335, ("524832", "645637", "654c31"))
    rod((x, .115, z), (x, 2.016, z), .051, wood)
    for y in (.238, .394, 1.122, 1.877):
        turned(x, z, iron, [(y, .078), (y+.088, .075)], 8)
        turned(x, z, brass, [(y+.036, .081), (y+.072, .081)], 8)
    for i in range(4):
        a = i*tau/4
        beam((x+.254*cos(a), .136, z+.254*sin(a)), (x, .521, z), .087, bark)
    turned(x, z, brass, [(1.944, .063), (2.028, .129), (2.262, .004)], 5, .61)
    # Sewn saltire. The diagonal braid follows the folds, including at the deeply forked fly.
    def cloth(u, v, lift=0):
        gust = u**.54
        return (x+.038+1.398*u-.366*(1-abs(2*v-1))*u**5,
                1.919-.788*v-.159*sin(u*3.22)+gust*(.053*sin(12*u+2*v)+.048*v),
                z+.177*gust*sin(u*9+v*1.41)+.189*v*gust-.154*u+lift)
    for i in range(18):
        a, b = i/18, (i+1)/18
        for j in range(8):
            c = "412e35" if j < 4 else "a36429"
            u, v = j/8, (j+1)/8
            points = [cloth(a, u), cloth(a, v), cloth(b, v), cloth(b, u)]
            face(points, c)
            face(points[::-1], c)
        for k, band in enumerate((lambda u: 0, lambda u: 1, lambda u: u, lambda u: 1-u)):
            for s in (-1, 1):
                def braid(u, edge):
                    v = max(0, min(1, band(u)+edge*.052))
                    return cloth(u, v, s*(.009+.003*k))
                quad = [braid(a, -1), braid(a, 1), braid(b, 1), braid(b, -1)]
                face(quad[::s], "cbb482" if k < 2 else ivory)
    war_drum(-.432, .394, .319, .618)
    war_drum(.389, -.374, .248, .469)


def sphinx():
    """Sandstone oracle. Its paws flank the steps, leaving room for the rider."""
    paving(0, .829)
    sandstone = ("af8250", "b99469", "a07651", "c39d72")
    lapis = "29505b"
    step(0, -.485, 0, 2.746, .871, .156, sandstone[2])
    step(0, -.351, .148, 1.287, .632, .085, chalk[0])
    box(0, .219, -.528, 1.208, .784, .621, shadow)
    for i in range(-4, 5):
        box(i*.102, .219, -.213, .097, .718, .039, bark)
    # A leonine chest emerging from the lintel above a dark bronze door.
    for y in (.324, .746):
        box(0, y, -.181, .879, .044, .032, iron)
    strip((0, .526, -.171), (0, .526, -.092), brass, [(0, .128), (.6, .128), (1, .079)], 10)
    step(0, -.421, .888, 1.33, .714, .137, sandstone[1])
    strip((0, .952, -.459), (0, 1.482, -.39), sandstone[1],
          [(0, .639), (.44, .602), (.79, .53), (1, .372)], 16, rough=.023, aspect=.717)
    for s in (-1, 1):
        # Paired courses and recumbent lion forelegs with carved toes.
        x = .981*s  # Allow the rider through even at the extreme legacy building angles.
        step(x, .263, 0, .613, 1.274, .164, sandstone[2])
        for j in range(5):
            box(x, .158, -.219+j*.245, .613, .117, .238, pick(sandstone), .034)
        strip((x, .24, -.396), (s*.612, 1.23, -.452), sandstone[1],
              [(0, .29), (.28, .274), (.746, .329), (1, .217)], 11, rough=.039, aspect=1.255)
        strip((x, .536, -.379), (x, .362, .712), sandstone[1],
              [(0, .281), (.472, .229), (.73, .186), (.889, .247), (1, .223)], 10, rough=.025, aspect=.94)
        for j in range(4):
            t = j-1.5
            toe = x+.113*t
            strip((toe, .369, .603), (toe, .34, .87-.018*abs(t)), pick(sandstone),
                  [(0, .064), (.56, .068), (.89, .057), (1, .032)], 8, aspect=1.53)
        # Broken pylons, each retaining part of its turquoise-and-gold collar.
        col = s*1.164
        step(col, -.563, .13, .516, .594, .137, pick(sandstone))
        count = 6 if s < 0 else 4
        for j in range(count):
            y = .248+j*.261
            strip((col, y, -.563), (col, y+.265, -.563), pick(sandstone),
                  [(0, .258-.008*j), (.901, .256-.008*j), (1, .234-.008*j)], 10, rough=.032)
            if j in (0, 3):
                turned(col, -.563, lapis, [(y+.042, .267), (y+.131, .267)], 10)
                turned(col, -.563, brass, [(y+.124, .269), (y+.151, .269)], 10)
        h = .241+count*.261
        for i in range(6):
            stone(col+.105*cos(i), h, -.566+.099*sin(i), .085, rand(.073, .237), pick(sandstone), n=6)
        for j in range(7):
            stone(s*rand(1.115, 1.231), .013, rand(-.158, .672), rand(.084, .142),
                  rand(.128, .342), pick(sandstone), n=6)
        footing(1.199*s, .189, .117, .527, ("8b6e4a", "80664a", "88643c"))
    # Royal collar and the winged sun are visible over the gate from travel height.
    for y, r, c in ((1.139, .614, lapis), (1.219, .575, brass), (1.294, .537, lapis)):
        turned(0, -.448, c, [(y, r), (y+.079, r-.034)], 14, .724)
    for s in (-1, 1):
        for j in range(3):
            strip((.059*s, 1.151-j*.072, -.046), (s*(.621-j*.085), 1.217-j*.086, -.049),
                  brass, [(0, .042), (.828, .044), (1, .013)], 5)
    rod((0, 1.082, -.131), (0, 1.082, .004), .154, brass, 14)
    # Carved headdress with flared, stepped lappets framing the cheeks.
    turned(0, -.539, sandstone[1], [(1.372, .441), (1.912, .525), (2.132, .467),
                                   (2.25, .312), (2.29, .187)], 16, .716)
    for s in (-1, 1):
        for j in range(8):
            def band(t):
                return s*(.398+.183*sin(t*3.14)), 1.185+t*.886, -.371-.195*t
            a, b = band(j/8), band((j+1)/8)
            strip(a, b, lapis if j%2 else sandstone[1], [(0, .183), (.968, .186)], 7, aspect=1.663)
        # Side panels connect the headdress to the shoulders.
        strip((s*.277, 1.313, -.418), (s*.306, 1.887, -.512), sandstone[0],
              [(0, .154), (.77, .204), (1, .167)], 8, aspect=1.33)
    turned(0, -.437, "c4a077", [(1.365, .134), (1.421, .224), (1.604, .299), (1.774, .339),
                                (1.878, .334), (2.025, .374), (2.132, .306)], 16, .962)
    turned(0, -.499, lapis, [(1.99, .482), (2.095, .451)], 16, .978)
    turned(0, -.499, brass, [(2.082, .46), (2.117, .446)], 16, .978)
    for s in (-1, 1):
        beam((s*.048, 1.876, -.112), (s*.258, 1.89, -.209), .063, sandstone[2])
        beam((s*.062, 1.794, -.129), (s*.236, 1.827, -.202), .065, shadow)
        with finish("Glow"):
            beam((s*.079, 1.799, -.094), (s*.184, 1.817, -.129), .03, "d99a44")
    strip((0, 1.663, -.099), (0, 1.893, -.144), sandstone[1],
          [(0, .041), (.212, .074), (1, .034)], 6, aspect=1.32)
    beam((-.113, 1.561, -.144), (.113, 1.561, -.144), .027, umber)
    strip((0, 1.331, -.156), (0, 1.438, -.214), sandstone[2], [(0, .087), (1, .103)], 7)
    turned(0, -.068, brass, [(1.994, .044), (2.124, .075), (2.257, .033)], 6)


def sword(x, y, z, dx, dy, dz, w, worn=False):
    """A broad diamond-section blade with a bronze guard, leather grip and faceted pommel."""
    a = np.array([x, y, z])
    axis = np.array([dx, dy, dz])
    b = a+axis
    side = np.array([dz, 0, -dx]) if abs(dy) < .1 else np.array([dy, -dx, 0])
    side = side/np.linalg.norm(side)
    with finish("Alloy"):
        if worn:
            # Small notches interrupt one cutting edge of the old arena blades.
            normal = np.cross(axis, side)/np.linalg.norm(axis)
            for s in (-1, 1):
                last = None
                chip = .681 if dx*s > 0 else .827
                for t, r in ((0, .05), (.149, .78), (chip-.016, .919), (chip, .62),
                             (chip+.025, .924), (.956, 1), (1, 1)):
                    p = a+t*axis
                    edge = p+s*side*w*r
                    ridge = [p+normal*w*.277, edge, p-normal*w*.277]
                    if last:
                        for k in (0, 1):
                            face([last[k], last[k+1], ridge[k+1], ridge[k]][::-s], "9ba0a4")
                    last = ridge
        else:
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
        if j:
            # A row of recessed Gothic lancets in the apron.
            for s in (-1, 1):
                u = x-.108+.073*s
                beam((u, .16, -.066), (u, .407, -.066), .038, pick(ashlar))
                beam((u, .391, -.066), (x-.108, .488, -.066), .04, pick(ashlar))
    for s in (-1, 1):
        for j in range(4):
            box(s*.727, .169, -.206-.168*j, .088, .331, .14, pick(ashlar), .044)
        for j in range(5):
            box(-.656+.328*j, .119, -.464+s*.366, .318, .081, .094, pick(basalt), .048)
    step(0, -.47, .514, 1.618, .809, .137, ashlar[1])
    step(0, -.47, .649, 1.468, .681, .063, basalt[1])
    # Iron-bound shield with a hammered boss and recessed panel.
    turned(.267, -.47, brass, [(.712, .279), (.779, .275), (.796, .252)], 14)
    turned(.267, -.47, "743428", [(.788, .239), (.815, .224)], 14)
    turned(.267, -.47, iron, [(.793, .132), (.837, .116), (.871, .063)], 10)
    for i in range(8):
        a = i*tau/8
        turned(.267+.214*cos(a), -.47+.214*sin(a), brass, [(.804, .023), (.832, .018)], 5)
    sword(.632, .854, -.47, -.911, 0, 0, .093)
    # Crumbling memorial stele with an old gilt cross and clustered votives.
    dais(-.464, .464, .412, basalt)
    step(-.47, .406, .137, .492, .334, .197, ashlar[2])
    strip((-.47, .27, .404), (-.47, 1.309, .404), "928979",
          [(0, .265), (.53, .221), (.773, .262), (1, .074)], 4, tau/8, aspect=.481)
    for s in (-1, 1):
        x = -.47+s*.215
        turned(x, .419, pick(ashlar), [(.279, .089), (.414, .066), (.809, .064),
                                      (.869, .085), (.904, .071), (1.076, .007)], 6)
        beam((x, .986, .414), (-.47, 1.354, .414), .083, ashlar[2], 2.67)
    box(-.47, .483, .498, .058, .649, .048, brass)
    box(-.47, .879, .499, .351, .064, .052, brass)
    rod((-.47, .912, .521), (-.47, .912, .568), .064, iron, 8)
    for i in range(4):
        votive(-.713+i*.157, .671, .139, rand(.17, .313), .045)
    footing(-.493, .462, .291, .319, ("646638", "484a2f", "5a572c"))
    with finish("Earth"):
        for i in range(10):
            stone(rand(-.768, .671), .642, rand(-.826, -.739), .079, rand(.073, .134), pick(lichen), n=5)


def watch_platform(x, h):
    # Oak boards across the drum and a strap-hinged hatch in the fighting deck.
    for i in range(-4, 5):
        d = (.271**2-(i*.058)**2)**.5
        box(x+i*.058, h+.009, 0, .055, .029, d*2, pick((bark, wood, "79563b")))
    box(x, h+.035, -.035, .289, .031, .286, bark)
    for i in range(5):
        box(x-.104+i*.052, h+.065, -.035, .049, .021, .246, "976d45")
    for s in (-1, 1):
        z = -.035+.067*s
        box(x, h+.086, z, .287, .023, .03, iron)
        rod((x-.133, h+.099, z-.034), (x-.133, h+.099, z+.034), .019, iron, 6)
    # Recessed brass handle on the hatch.
    box(x, h+.084, .046, .107, .026, .035, brass)


def gate_leaf(s, j):
    """The two leaves are swung back against the jambs. Keep the centre open."""
    def at(t, y, d=0):
        return s*(.579+.294*t), y, j*(.316+.071*t+d)
    for k in range(4):
        t = k/3
        strip(at(t, .031), at(t, .696-.233*t+rand(-.034, .038)), pick((wood, bark, "745136")),
              [(0, .068), (.74, .068), (.86, .057), (1, .006)], 5, .21, .033)
    for y in (.16, .402):
        beam(at(-.176, y, .056), at(1.116, y, .056), .054, iron)
        for t in (0, .667, 1):
            rod(at(t, y, .071), at(t, y, .101), .017, brass, 5)
    beam(at(.041, .196, .059), at(.926, .37, .059), .033, iron)
    # Banded oak hinge post and spear cap.
    x, z = s*.573, j*.212
    rod((x, .024, z), (x, .843, z), .067, bark)
    for y in (.112, .391, .721):
        turned(x, z, iron, [(y, .076), (y+.083, .076)], 7)
    turned(x, z, iron, [(.805, .043), (.874, .084), (1.019, .008)], 5, .6)


def garrison(vertical):
    from site_banks import keep_tower

    # Stagger the paving stones between the two towers. Recessed mortar and
    # rutted edges stay below the rider's feet in either orientation.
    with finish("Earth"):
        box(0, 0, 0, 1.223, .029, .873, "554934")
    for i in range(7):
        n = 4 if i%2 else 3
        for j in range(n):
            x = (j-(n-1)*.5)*1.17/n
            box(x, .014, -.382+.128*i, 1.17/n-.007, rand(.031, .061), .125, pick(chalk), .026)
    for s in (-1, 1):
        x = s*.989
        # The near tower on a north-south road stays lower for visibility.
        h = 1.205 if vertical and s < 0 else 1.497+.056*s
        keep_tower(x, 0, h, False)
        watch_platform(x, h)
        for i in range(8):
            a = tau*i/8
            def slit(t, y, r):
                return x+sin(t)*r, y, cos(t)*r
            if (i+s)%3:
                with finish("Glow"):
                    beam(slit(a, .514, .355), slit(a, .624, .354), .026, "e6a351")
            # Tapered stone corbels and an iron binding below the parapet.
            beam(slit(a, h-.323, .337), slit(a, h-.071, .404), .091, pick(chalk))
        turned(x, 0, iron, [(h-.132, .391), (h-.093, .406)], 16)
        with finish("Earth"):
            for i in range(12):
                a = tau*i/12
                stone(x+.382*cos(a), .016, .339*sin(a), .073, rand(.099, .227),
                      pick(("52572e", "675b3a", "534c34")), n=5)
        for j in (-1, 1):
            gate_leaf(s, j)
            u, v = s*1.287, .322*j
            step(u, v, .016, .228, .211, .147, basalt[2])
            votive(u, v, .151, .461, .076)
            for k in (-1, 1):
                beam((u+.057*k, .487, v), (u+.102*k, .723, v), .019, iron)
            turned(u, v, iron, [(.715, .132), (.748, .13), (.858, .017)], 6)


def field_buckler(a, b):
    """Iron-bound red hide over a curved plank core, with a battered bronze boss."""
    strip(a, b, bark, [(.285, .303), (.483, .336), (.58, .297)], 16)
    strip(a, b, iron, [(.399, .333), (.54, .344), (.646, .328), (.676, .283)], 20)
    strip(a, b, brass, [(.607, .336), (.647, .332)], 20)
    normal = b-a
    tangent = np.array([0, normal[2], -normal[1]])/np.linalg.norm(normal)

    def at(t, radius, depth):
        return a+normal*depth+np.array([radius*cos(t), 0, 0])+tangent*(radius*sin(t))

    # Radial panels. Scratches run down the dish away from the raised boss.
    for i in range(20):
        u, v = i*tau/20, (i+1)*tau/20
        c = pick(("742922", "87312a", "722326", "752723"))
        for r, d, r2, d2 in ((.296, .67, .235, .789), (.235, .789, .098, .887)):
            face([at(u, r, d), at(v, r, d), at(v, r2, d2), at(u, r2, d2)], c)
        if i%2 == 0:
            rod(at(u, .309, .65), at(u, .309, .706), .021, brass, 5)
        if i in (0, 5, 10, 15):
            for side in (-1, 1):
                face([at(u, .282, .72), at(u+.201*side, .116, .91),
                      at(u, .105, .963)][::side], brass)
        if i in (2, 6, 7, 11, 12, 19):
            face([at(u, .239, .793), at(u+.049, .24, .796), at(v, .139, .874)], "c1a17f")
    with finish("Alloy"):
        strip(a, b, "a07942", [(.84, .131), (.913, .136), (.937, .102)], 12)
        strip(a, b, "75614b", [(.921, .097), (1.048, .078), (1.081, .034)], 12)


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
        sword(-.249*s, .272, -.303+.041*s, .498*s, .817, -.301, .073, worn=not vertical)
    a, b = np.array([0, .491, -.493]), np.array([0, .817, -.188])
    if vertical:
        # Keep the older north-south encounter marker for legacy exports.
        strip(a, b, brass, [(.34, .322), (.591, .329), (.62, .293)], 16)
        strip(a, b, "952f32", [(.608, .286), (.763, .245), (.89, .117)], 16)
        strip(a, b, brass, [(.847, .131), (.961, .116), (1, .044)], 12)
        for i in range(12):
            angle = tau*i/12
            p = a+(b-a)*.607 + [.311*cos(angle), .211*sin(angle), -.225*sin(angle)]
            rod(p, p+(b-a)*.066, .022, iron, 5)
    else:
        field_buckler(a, b)
        # Bind the blades to a weathered timber stand, with sockets in the plinth.
        turned(0, -.481, iron, [(.302, .321), (.34, .306)], 12)
        for s in (-1, 1):
            beam((s*.139, .284, -.636), (s*.137, .83, -.46), .09, bark)
            strip((-.211*s, .281, -.338+.041*s), (-.131*s, .452, -.375+.041*s), iron,
                  [(0, .097), (.716, .078), (1, .084)], 6)
        beam((-.226, .748, -.461), (.226, .748, -.461), .093, wood)
        for i in range(10):
            t = i*tau/10
            stone(.338*cos(t), .115, -.481+.339*sin(t), .078,
                  rand(.083, .164), pick(ashlar), n=6)
        footing(0, -.481, .35, .304, ("4f5334", "686540", "535435"))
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
