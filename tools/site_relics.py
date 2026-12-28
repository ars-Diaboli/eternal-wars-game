"""Original map art for field blessings, ruins, garrisons and arena encounters."""
from functools import partial
from math import cos, sin, tau

import numpy as np

from site_art import bark, beam, box, brass, face, faces, finish, iron, pick, rand, rod, stone, strip, wood
from site_sacred import ashlar, basalt, dais, ivory, paving, shadow, step, turned, umber, votive


lichen = ("82954b", "57844a", "456538", "7c853e")
chalk = ("ddcca1", "c4ae88", "ad9b7c", "98866e")


def meadow():
    """Broken turf over the whole occupied clearing, tapering into the grass at its edges."""
    with finish("Earth"):
        # A low scalloped skirt allows the map grass to show through between runners.
        edge = [rand(.78, .92) + .064*sin(3*a-.45) + .057*sin(7*a+.7)
                for a in np.arange(32)*tau/32]
        previous = [(0,.059,0)]*32
        for r,y in ((.33,.055),(.62,.068),(.84,.029),(1,0)):
            ring = [(r*edge[j]*cos(a), y*rand(.66,1.18), r*edge[j]*sin(a))
                    for j,a in enumerate(np.arange(32)*tau/32)]
            for i in range(32):
                patch = [previous[i],ring[i],ring[i-1]]
                palette = ("695841","705d43","695c44") if r < .84 else ("55552f","626135","55522d")
                face(patch if r == .33 else patch+[previous[i-1]], pick(palette))
            previous = ring
        for i in range(37):
            a, r = tau*i/37, rand(.59,.817)
            stone(r*cos(a), 0, r*sin(a), rand(.069,.145), rand(.065,.139),
                  pick(("514c31","61693e","747042","46462c")), n=6)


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


def meadow_edge():
    """Islands of long grass beyond the undergrowth, with a gap at the approach."""
    for angle, spread in ((.17, .39), (.88, .22), (2.12, .53), (2.91, .21), (3.72, .6), (5.16, .51)):
        for i in range(8):
            a = angle + spread*i/8
            r = rand(.696, .826)
            grass_tuft(r*cos(a), r*sin(a), rand(.087, .199), 5)


def mushroom(x, z, h, r):
    """Sienna woodland caps with curled margins, a fluted stem and radial gills."""
    tilt = rand(-.45, .45)
    n = 17 if r > .153 else 10
    drift = rand(-.34, .34)*r
    with finish("Fungus"):
        # The cap hides the upper stem. Reserve the fluting for mature caps.
        stem = [(0, .395*r), (.66, .201*r), (1, .277*r)]
        if r > .153:
            stem.insert(1, (.27, .317*r))
        strip((x, .038, z), (x+drift, h, z), pick(("dfc49a", "ddc7aa", "c5ae89")),
              stem, 6 if r > .153 else 5, rough=.096)
        a0 = rand(0, tau)
        # Button caps are pale and high, old ones spread flat with a dark crown.
        dome = rand(.32, .65) if r > .153 else rand(.67, 1.06)
        cap = pick(("954d2c", "743a26", "934f2e") if r > .153 else
                   ("b47d52", "ae6337", "995530", "c38954"))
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
    # The advancing edge of the colony crosses the former approach. Bare moss in
    # its centre makes the irregular circle easy to recognise from overhead.
    def ring(a):
        radius = .607+.034*sin(3*a+.32)+.042*sin(5*a)
        return -.033+radius*cos(a), .063+radius*.898*sin(a)
    for i in (0, 2, 4, 5, 6, 9, 10, 11, 12, 14, 17, 18):
        a = tau*(i+rand(-.32, .32))/19
        x, z = ring(a)
        r = rand(.063, .134)
        mushroom(x, z, .106+rand(.72, 1.49)*r, r)
        grass_tuft(x-.04, z+.061, rand(.117, .214))
        if i in (0, 5, 9, 12, 14):
            mushroom(x-.085, z+.074, rand(.118,.184), rand(.042,.069))
    for x, z, h, r in [(.167,-.512,.603,.239), (.556,-.42,.394,.163), (.682,-.242,.234,.091),
                       (-.69,.314,.392,.179), (-.55,.492,.211,.087), (-.34,-.636,.371,.167),
                       (.497,.47,.334,.187), (.668,.447,.228,.088), (.376,.651,.194,.063)]:
        mushroom(x, z, h, r)
        grass_tuft(x, z+.047, .264)
    for i in range(9):
        a = rand(.57, 2.71)
        stone(.307*cos(a), .033, .046+.244*sin(a), rand(.037, .106), .092, pick(basalt), n=6)
    for x, z, h in [(-.617,-.547,.367), (-.752,-.231,.201), (-.764,.105,.208), (.558,-.642,.317),
                    (.607,-.185,.238), (-.337,.702,.161), (-.492,.585,.247), (-.241,-.627,.264),
                    (.494,.582,.242), (.689,.277,.269), (.149,.725,.174)]:
        fringe(x, z, .043, h)
    for i in range(36):
        a = tau*i/36
        x, z = ring(a)
        grass_tuft(x, z, rand(.121, .221), 5)
    meadow_edge()


def clover(x, y, z, r, leaf_count):
    """Folded leaflets with a broken, pale chevron and scalloped outer margin."""
    rod((x-.027, .048, z+.03), (x, y, z), .041*r, "647238", 4)
    turn = rand(0, tau)
    for i in range(leaf_count):
        a, lift = turn+tau*i/leaf_count+.165*sin(turn+3*i), rand(-.33, .52)
        length, roll = r*rand(.77, 1.11), rand(-.66, .66)
        c = pick(("4d6c36", "5e793c", "4d753f", "52672c", "3e6036", "718746"))
        def p(u, v, h):
            return (x+length*(u*cos(a)+v*sin(a)), y+length*(h+lift*v+roll*u),
                    z+length*(v*cos(a)-u*sin(a)))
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
    # Uncut clover spreads in patches on either side of the stones. Stagger
    # the runners, flower heads and leaf height so stems show through the gaps.
    for u, v, density in ((-.48,-.26,14), (.26,-.53,7), (.5,-.05,12),
                          (-.46,.38,11), (.216,.44,13), (.075,.014,8)):
        for i in range(density):
            x, z = u+rand(-.223,.208), v+rand(-.22,.215)
            grass_tuft(x, z, rand(.136, .318), 5)
            with finish("Leaf"):
                clover(x, rand(.13, .31), z, rand(.069, .168), 3)
    meadow_edge()
    with finish("Leaf"):
        for x, z, r, h in [(-.385,-.318,.227,.403), (.459,-.121,.167,.349),
                           (-.443,.332,.185,.326), (.229,.363,.294,.512)]:
            clover(x, h, z, r, 4)
    # Dense white clover heads, the younger florets still tinged with pink.
    for i in range(21):
        u, v = pick(((-.48,-.26), (.26,-.53), (.5,-.05), (-.46,.38), (.216,.44)))
        x, z, y = u+rand(-.18, .18), v+rand(-.16, .16), rand(.232, .391)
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
        # A broader, ragged fan of spray near the pool narrows towards the crest.
        spray = cos(a)**6
        w = .779-.169*band + spray*((.5-band)*.202+.014*sin(51*a))
        return (w*cos(a), .129+(1.156-.189*band)*sin(a),
                -.028-.417*sin(a)-.336*cos(a)+spray*.075*sin(35*a+band))
    with finish("Rainbow"):
        for j, c in enumerate(colors):
            for i in range(cuts):
                u, v = i/cuts, j/len(colors)
                t, w = (i+1)/cuts, (j+1)/len(colors)
                quad = [(u, v), (t, v), (t, w), (u, w)]
                # Ease into the existing translucent arc shader so neither end
                # describes a solid band against the bank.
                rainbow_uv[len(faces)] = np.array([(s-.054*sin(tau*s), f) for s, f in quad])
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
    vessel = len(faces)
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
        for i in range(48):
            a, r = rand(0, tau), rand(.012, .168)
            u, v = x+r*cos(a), z+r*sin(a)
            y = .509-.255*r+rand(0, .018)
            rod((u,y-.012,v), (u+rand(-.004,.004),y,v+rand(-.003,.003)), .034,
                pick(("bb813c", "edb654", "ffdc85", "d2923f")), 8)
    for i in range(vessel, len(faces)):
        poly, tint, pigment = faces[i]
        poly = np.array(poly)
        poly[:, 1] = np.maximum(0, poly[:, 1]-.114+.192*(poly[:, 0]-x))
        faces[i] = poly, tint*.85, pigment
    for i in range(11):
        a = i*tau/11
        u, v = x+.272*cos(a), z+.289*sin(a)
        stone(u, .018, v, rand(.073,.135), rand(.133,.244), pick(("696661","575447","687342")), n=6)
        grass_tuft(u,v,rand(.19,.331))
    # A runnel spills through a gap in the upper basin. The lower pool fills
    # the hollow beside the pot, with shingle and curled reeds at its outlet.
    water(.061, -.438, .199, .602, ("203739", "284849", "365556", "50665d"), .499, sink=.022)
    water(.308, .298, .134, .361, clear, 1.183, sink=.029)
    with finish("Water"):
        # Broken ripple fronts radiate from the landing of the runnel.
        for k in range(5):
            radius = .049 + .039*k
            for j in range(11):
                if (j+3*k)%5 == 0:
                    continue
                def ripple(t, dr):
                    return .291+(radius+dr)*cos(t), .137-.007*k, .186+.72*(radius+dr)*sin(t)
                a = .13+.278*j
                face([ripple(a,0), ripple(a,.013), ripple(a+.278,.008), ripple(a+.278,0)],
                     pick(("8aaba4","728e8d","bdd1bb")))
        last = None
        for i in range(10):
            t = i/9
            x = .166+.159*t+.018*sin(8*t)
            y = .208-.075*t+.072*sin(t*tau*.5)
            z = -.258+.443*t
            edge = [(x+u*(.161-.04*sin(8*t)),y-.012*u*u,z) for u in (-1,-.82,-.26,.33,.79,1)]
            if last:
                for j in range(5):
                    face([last[j],edge[j],edge[j+1],last[j+1]],
                         ("87a9a0","447a73","609589","35665f","7d9581")[j])
            last = edge
    for i in range(24):
        a = -.37 + 5.29*i/23
        x,z = .308+.366*cos(a), .298+.427*sin(a)
        height = rand(.139,.285)
        stone(x,0,z,rand(.084,.145),height,pick(("494b46","575047","6c6352","50483e")),n=7)
        if i%4 == 0:
            fringe(x,z,.079,rand(.168,.277))
        if i%3 == 1:
            grass_tuft(x,z,rand(.218,.395))
    for i in range(13):
        x,z = rand(.531,.693),rand(.238,.521)
        h = rand(.245,.518)
        top = (x+rand(-.087,.026), h, z+rand(-.04,.04))
        with finish("Leaf"):
            rod((x,.056,z),top,.008,pick(("7f8744","6c6d34","698344")),4)
        if i%3:
            rod(top,(top[0]-.009,h+.101,top[2]),.019,"75432b",6)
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
    # The standard, kettledrums and calling horn share one rough oak rostrum.
    for i in range(11):
        z = -.736+.146*i
        x = rand(-.035,.035)
        board = rand(1.51,1.688)
        box(x,0,z,board,rand(.051,.073),.138,pick((wood,bark,"876040")), .013)
        if i%2 == 0:
            for s in (-1,1):
                rod((s*.621,.041,z),(s*.621,.079,z),.018,iron,5)
    x, z = -.538, -.439
    dais(x, z, .365, basalt)
    footing(x, z, .346, .335, ("524832", "645637", "654c31"))
    rod((x, .115, z), (x, 2.016, z), .051, wood)
    for y in (.238, .394, 1.122, 1.877):
        turned(x, z, iron, [(y, .078), (y+.088, .075)], 8)
        turned(x, z, brass, [(y+.036, .081), (y+.072, .081)], 8)
    for i in range(4):
        a = i*tau/4
        u, v = x+.256*cos(a), z+.256*sin(a)
        step(u, v, .103, .142, .142, .107, basalt[1])
        beam((u, .177, v), (x, .621, z), .099, bark)
        rod((u,.171,v),(u,.256,v),.048,iron,6)
    for y in (1.163, 1.886):
        for k in range(3):
            turned(x, z, "ab8c5c", [(y+.022*k, .085), (y+.022*k+.02, .087)], 8)
        rod((x+.045,y,z),(x+.139,y-.143,z+.068),.012,"997b4f",5)
    turned(x, z, brass, [(1.944, .063), (2.028, .129), (2.262, .004)], 5, .61)
    # Sewn saltire. The diagonal braid follows the folds, including at the deeply forked fly.
    def cloth(u, v, lift=0):
        gust = u**.54
        pleat = .068*sin(23*v-9*u)*(1-u)**3*sin(v*3.14)
        return (x+.038+1.398*u-.413*(1-abs(2*v-1))*u**5,
                1.919-.788*v-.183*sin(u*3.22)+gust*(.053*sin(12*u+2*v)+.168*v),
                z+.224*gust*sin(u*8.5+v*1.82)+.191*v*gust-.126*u+lift+pleat)
    for i in range(23):
        a, b = i/23, (i+1)/23
        for j in range(12):
            c = "5a2831" if j < 6 else "9a612f"
            u, v = j/12, (j+1)/12
            points = [cloth(a, u), cloth(a, v), cloth(b, v), cloth(b, u)]
            face(points, c)
            face(points[::-1], c)
        for k, band in enumerate((lambda u: 0, lambda u: 1, lambda u: u, lambda u: 1-u)):
            for s in (-1, 1):
                def braid(u, edge):
                    v = max(0, min(1, band(u)+edge*(.043-.024*u)))
                    return cloth(u, v, s*(.009+.003*k))
                quad = [braid(a, -1), braid(a, 1), braid(b, 1), braid(b, -1)]
                face(quad[::s], "cbb482" if k < 2 else ivory)
    war_drum(-.432, .394, .319, .618)
    war_drum(.389, -.374, .248, .469)
    # A flared ox horn with a hollow bell, hung in iron cradles.
    for x,z,h in ((.194,.218,.44), (.553,.424,.513)):
        box(x,.049,z,.353,.068,.142,bark)
        for s in (-1,1):
            beam((x+s*.131,.094,z-s*.076),(x-s*.138,h,z+s*.076),.059,wood)
        rod((x-.068,.295,z+.095),(x+.061,.295,z-.095),.044,iron,6)
    def bell(t,a,r):
        return (.026+.721*t-.49*r*sin(a), .452-.303*t+.519*t*t+r*cos(a),
                .129+.437*t+.861*r*sin(a))
    profile = [(0,.032),(.212,.064),(.425,.087),(.668,.129),(.856,.174),
               (1,.234),(.996,.201),(.831,.133),(.619,.087),(.556,.001)]
    for i in range(13):
        a,b = i*tau/13,(i+1)*tau/13
        for j,((t,r),(v,s)) in enumerate(zip(profile,profile[1:])):
            face([bell(t,a,r),bell(t,b,r),bell(v,b,s),bell(v,a,s)],
                 ("694637","8c6846","ab865c","bd9d71","cdb78d",brass,"604334","362628","201823")[j])
        # Conical brass collars fold over at the edges to meet the bell.
        with finish("Alloy"):
            for t,r in ((.101,.049),(.38,.083),(.687,.138),(.931,.214)):
                for (u,p),(v,q) in (((t,r-.006),(t,r+.012)),
                                   ((t,r+.012),(t+.041,r+.021)),
                                   ((t+.041,r+.021),(t+.041,r+.002))):
                    face([bell(u,a,p),bell(u,b,p),bell(v,b,q),bell(v,a,q)],brass)


def sphinx():
    """Sandstone oracle with a bronze offering table between its paws."""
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
        x = .959*s
        step(x, .263, 0, .602, 1.274, .148, "785338")
        for j in range(5):
            box(x, .139, -.219+j*.245, .574, .087, .228, pick(("76523a","85613d","906a44")), .069)
        # A low shadow return separates the carved paw from its two courses.
        box(x,.204,.279,.401,.081,1.018,"574032",.037)
        strip((x, .24, -.396), (s*.612, 1.23, -.452), sandstone[1],
              [(0, .29), (.28, .274), (.746, .329), (1, .217)], 11, rough=.039, aspect=1.255)
        strip((x, .624, -.379), (x, .446, .711), "c9a477",
              [(0, .272), (.472, .208), (.73, .173), (.889, .231), (1, .25)], 12, rough=.038, aspect=1.16)
        for j in range(4):
            t = j-1.5
            toe = x+.138*t
            tip = .936-.061*abs(t)
            strip((toe, .472, .573), (toe, .382, tip), pick(("c89e70","b89464","d3ae7d")),
                  [(0, .067), (.56, .082), (.89, .062), (1, .032)], 9, aspect=1.73)
            strip((toe,.438,tip-.055),(toe,.291,tip+.023),"a17a4f",
                  [(0,.039),(.55,.044),(1,.006)],6)
        # Abraded ledges follow the shoulder rather than the horizontal courses.
        for i in range(5):
            y = .391+.122*i
            u = s*(1.189-.046*i)
            strip((u,y,-.55),(u-.045*s,y-.053,-.145),pick(("926538","b38957","ab774f")),
                  [(0,.019),(.31,.057),(.74,.04),(1,.01)],6,rough=.113)
        # Broken pylons, each retaining part of its turquoise-and-gold collar.
        col = s*1.164
        step(col, -.563, .13, .516, .594, .137, pick(sandstone))
        count = 4 if s < 0 else 3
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
    # Lean the head out over the gate, undercutting the jaw. The back of the
    # carving stays buried in the headdress when viewed from above.
    strip((0,1.309,-.237),(0,2.127,-.19),"c4a077",
          [(0,.168),(.21,.291),(.55,.362),(.83,.351),(1,.316)],16,aspect=1.274)
    turned(0, -.499, lapis, [(1.99, .482), (2.095, .451)], 16, .978)
    turned(0, -.499, brass, [(2.082, .46), (2.117, .446)], 16, .978)
    # Central bridge, split muzzle pads and projecting basalt nose.
    strip((0,1.892,.131),(0,1.766,.501),"b28b5b",
          [(0,.119),(.53,.105),(.89,.122),(1,.098)],10,aspect=1.26)
    strip((0,1.537,.099),(0,1.526,.407),"765135",[(0,.222),(.72,.195),(1,.119)],11,aspect=.57)
    strip((0,1.751,.43),(0,1.732,.546),"59392b",[(0,.122),(.67,.128),(1,.073)],8,aspect=.71)
    for s in (-1, 1):
        strip((s*.145,1.662,.074),(s*.089,1.632,.463),"d3ad79",
              [(0,.159),(.68,.15),(.88,.114),(1,.072)],10,aspect=.82)
        strip((s*.193,1.631,.042),(s*.244,1.736,.214),"bc905c",
              [(0,.17),(.67,.135),(1,.063)],9)
        strip((s*.343,1.993,-.259),(s*.482,2.265,-.123),"ae7e50",
              [(0,.146),(.66,.121),(1,.063)],9,aspect=.86)
        beam((s*.048, 1.915, .266), (s*.319, 1.989, .113), .085, sandstone[2])
        beam((s*.076, 1.841, .252), (s*.309, 1.911, .133), .095, shadow)
        with finish("Glow"):
            beam((s*.119, 1.862, .287), (s*.222, 1.891, .228), .031, "ce8c42")
    strip((0, 1.277, .097), (0, 1.458, .281), sandstone[2], [(0, .087), (1, .132)], 7)
    turned(0, -.068, brass, [(1.994, .044), (2.124, .075), (2.257, .033)], 6)
    # Eroded stair, split along different joints in each course.
    for j in range(4):
        z = .786-j*.198
        x = -.688
        for i in range(3):
            w = rand(.303,.51) if i < 2 else .688-x
            box(x+w/2,0,z,w-.009,.073+j*.076,.205,pick(sandstone),.051)
            x += w
    for s in (-1,1):
        for i in range(5):
            box(.561*s,.046,.039+i*.17,.176,.35-.043*i,.165,pick(sandstone),.064)
        # A pair of broken sandstone braziers. The patina under the rims and
        # inset coal beds keep the bowls readable even from above.
        x,z = s*.534,.581
        turned(x,z,pick(sandstone),[(.211,.141),(.294,.142),(.341,.086),(.521,.062),(.587,.131)],8)
        turned(x,z,lapis,[(.369,.089),(.446,.081)],8)
        turned(x,z,brass,[(.558,.077),(.624,.171),(.678,.186),(.694,.17)],12)
        turned(x,z,shadow,[(.686,.142),(.697,.151)],12)
        for i in range(8):
            a=tau*i/8
            stone(x+.095*cos(a),.685,z+.095*sin(a),.044,rand(.037,.099),pick(("392826","604032","362724")),n=5)
        for i in range(17):
            t = rand(-.301,.788)
            stone(s*rand(.421,.821),0,t,rand(.031,.105),rand(.114,.242),pick(sandstone),n=5)
    # A stone lectern carries the riddle tablet at a shallow tilt. The dark
    # recesses read as columns of carved pictographs between lapis borders.
    step(0,.302,.138,.642,.403,.196,sandstone[0])
    step(0,.302,.311,.487,.362,.252,sandstone[1])
    step(0,.302,.511,.627,.398,.097,lapis)
    def tablet(x,t,h=0):
        return (x,.621+.255*t+.57*h,.518-.355*t+.821*h)
    for s in (-1,1):
        beam(tablet(.307*s,0),tablet(.307*s,1),.061,brass)
    for i in (0,1):
        beam(tablet(-.316,i),tablet(.316,i),.052,brass)
    face([tablet(-.299,0),tablet(.299,0),tablet(.299,1),tablet(-.299,1)],sandstone[1])
    for s in (-1,1):
        face([tablet(.298*s,0),tablet(.298*s,1),(.298*s,.567,.163),(.298*s,.567,.518)][::-s],
             sandstone[2])
    box(0,.564,.174,.593,.307,.037,sandstone[0])
    for i in range(6):
        x = -.229+.09*i
        for j in range(5):
            t = .129+.173*j
            beam(tablet(x-.029,t,.012),tablet(x+.023,t+rand(-.057,.072),.012),.016,umber)
            if (i+j)%3:
                beam(tablet(x,t,.012),tablet(x,t+.096,.012),.019,lapis)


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
    start = len(faces)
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
    # Turn the chest along the long axis of the plot, with the shield below
    # the headstone. The front cell now holds the foot of the sarcophagus.
    for i in range(start,len(faces)):
        poly,tint,pigment = faces[i]
        faces[i] = (np.asarray(poly)[:,[2,1,0]]*[.868,1,-.925]+[.408,0,.172], tint, pigment)
    # Crumbling memorial stele with an old gilt cross and clustered votives.
    step(0, -.738, 0, .902, .446, .197, ashlar[2])
    step(0, -.754, .193, .791, .328, .173, basalt[2])
    strip((0,.241,-.768),(0,1.574,-.768),"928979",
          [(0,.432),(.62,.381),(.811,.394),(1,.074)],4,tau/8,aspect=.416)
    for s in (-1, 1):
        x = s*.322
        turned(x,-.739,pick(ashlar),[(.279,.104),(.414,.073),(1.073,.066),
                                     (1.122,.095),(1.178,.071),(1.369,.007)],7)
        beam((x,1.158,-.721),(0,1.639,-.721),.091,ashlar[2],2.42)
        for i in range(3):
            votive(s*.374,-.519+i*.129,.075,rand(.298,.554),.041)
        for i in range(10):
            z = -.787+.17*i
            box(s*.367,0,z,.154,rand(.094,.151),.166,pick(basalt),.087)
            with finish("Earth"):
                stone(s*.395,.091,z,.068,rand(.08,.174),pick(lichen),n=5)
        # Weathered wrought iron handles over the foot panels.
        for x in (.094,.265):
            rod((x*s,.385,.819),(x*s,.385,.887),.031,iron,6)
        rod((.094*s,.385,.887),(.265*s,.385,.887),.028,brass,6)
        for y in (.222,.515):
            beam((s*.083,y,.817),(s*.307,y,.817),.041,iron)
    box(0,.841,-.657,.079,.586,.073,brass)
    box(0,1.183,-.655,.421,.084,.076,brass)
    rod((0,1.222,-.619),(0,1.222,-.547),.074,iron,8)
    step(0,.902,0,.926,.127,.099,ashlar[1])
    with finish("Earth"):
        for i in range(10):
            stone(rand(-.334,-.296),.631,rand(-.438,.825),.071,rand(.072,.138),pick(lichen),n=5)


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
    # A stone lining above the hatch recesses the walkway. A timber mantlet
    # shelters the outer side, clear of the stair up from the open passage.
    for i in range(12):
        a = tau*i/12
        b = a+.49
        def breast(t, r, y):
            return x+r*cos(t), h+y, r*sin(t)
        beam(breast(a,.303,.145), breast(b,.303,.145), .094, pick(basalt), 1.8)
        if i%2:
            beam(breast(a,.315,.253), breast(b,.315,.253), .138, pick(ashlar), 1.09)
    outer = 1 if x > 0 else -1
    for side in (-1, 1):
        u, v = x+.185*outer, .169*side
        beam((u,h+.031,v),(u,h+.432,v),.048,bark)
        beam((u,h+.405,v),(x+.371*outer,h+.342,v),.046,wood)
    for j in range(5):
        v = (j-2)*.079
        beam((x+.094*outer,h+.464,v), (x+.385*outer,h+.369,v), .077, pick((bark,wood)),.58)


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
        # Set the wagon tracks down into the surface, and vary their width
        # as they leave the passage. Keep the centre below the feet of riders.
        z = -.382+.128*i
        rut = .202+.038*cos(i*.672)
        joint = rand(-.079, .079)
        joints = [-.585, -rut-.056, -rut+.057, joint, rut-.05, rut+.066, .585]
        for j, (a,b) in enumerate(zip(joints, joints[1:])):
            track = j in (1,4)
            c = pick(("846849", "856f59", "655135") if track else chalk)
            h = rand(.021,.028) if track else rand(.04,.057)
            box((a+b)*.5,.014,z,b-a-.006,h,.124,c,.022)
    for s in (-1, 1):
        x = s*.989
        # The near tower on a north-south road stays lower for visibility.
        h = .971 if vertical and s < 0 else 1.259+.056*s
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
            for i in range(20):
                a = tau*(i+rand(-.34,.34))/20
                stone(x+.391*cos(a), .016, .377*sin(a), rand(.053,.108), rand(.099, .248),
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


def buckle_impact(start, a, b):
    """Hammer blows deform both the hide panels and the iron band underneath."""
    normal = (b-a)/np.linalg.norm(b-a)
    up = np.array([0,normal[2],-normal[1]])
    for i in range(start,len(faces)):
        poly, tint, pigment = faces[i]
        p = np.array(poly)-a
        plane = p-(p@normal)[:,None]*normal
        impact = np.zeros(len(p))
        for x,t,size in ((-.216,.227,.098),(.288,-.119,.083),(-.058,-.321,.069)):
            delta = plane-([x,0,0]+up*t)
            impact += np.exp(-np.sum(delta*delta,axis=1)/(size*size))
        bent = p-impact[:,None]*(normal*.082+plane*.118)
        faces[i] = bent+a,tint*(1-.38*impact.mean()),pigment


def combat(vertical):
    if vertical:
        paving(0, .493, True)
    start = len(faces)
    dais(0, -.481, .421, basalt)
    turned(0, -.481, ashlar[1], [(.119, .337), (.212, .331)], 12)
    turned(0, -.481, basalt[2], [(.201, .327), (.312, .313), (.36, .266)], 12)
    for s in (-1, 1):
        sword(-.249*s, .272, -.303+.041*s, .498*s, .817, -.301, .073, worn=not vertical)
    a, b = np.array([0, .491, -.493]), np.array([0, .817, -.188])
    start_shield = len(faces)
    if vertical:
        # Keep the older north-south encounter marker for legacy exports.
        strip(a, b, brass, [(.34, .322), (.591, .329), (.62, .293)], 16)
        strip(a, b, "952f32", [(.608, .286), (.763, .245), (.89, .117)], 16)
        strip(a, b, brass, [(.847, .131), (.961, .116), (1, .044)], 12)
        for i in range(12):
            angle = tau*i/12
            p = a+(b-a)*.607 + [.311*cos(angle), .211*sin(angle), -.225*sin(angle)]
            rod(p, p+(b-a)*.066, .022, iron, 5)
        buckle_impact(start_shield, a, b)
    else:
        field_buckler(a, b)
        buckle_impact(start_shield, a, b)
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
        turned(0,-.481,basalt[2],[(.027,.446),(.101,.441),(.127,.421)],16)
    # The buried masonry is exposed only between tufts of grit and churned dirt.
    for i in range(start,len(faces)):
        poly, tint, pigment = faces[i]
        poly = np.array(poly)
        poly[:,1] = np.maximum(0,poly[:,1]-.079)
        faces[i] = poly,tint,pigment
    for j in range(21):
        t = tau*(j+rand(-.31,.31))/21
        x,z = .374*cos(t), -.481+.389*sin(t)
        stone(x,0,z,rand(.047,.096),rand(.049,.114),pick(("554634","72604a","795a43")),n=6)
        if j%3 == 0:
            beam((x,.052,z),(x+.069*cos(t),.082,z-.059*sin(t)),.032,bark)
    if not vertical:
        for i in range(start, len(faces)):
            poly, tint, pigment = faces[i]
            faces[i] = (np.asarray(poly)+[0,0,.481], tint, pigment)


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
