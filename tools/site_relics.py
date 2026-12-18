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


def mushroom(x, z, h, r):
    drift = rand(-.26, .26)*r
    strip((x, .048, z), (x+drift, h, z), "f8dbb0",
          [(0, .366*r), (.489, .237*r), (.634, .357*r), (.751, .176*r), (1, .224*r)], 6)
    x += drift
    turned(x, z, "ebbd83", [(h-.084*r, .246*r), (h+.079*r, .98*r)], 9)
    turned(x, z, pick(("ab352d", "c4422c", "d75e2c")),
           [(h, r), (h+r*.27, .978*r), (h+r*.74, .591*r), (h+r*.89, .176*r)], 9)
    for i in range(5):
        a = i*tau/5
        dx, dz = cos(a)*r, sin(a)*r
        rod((x+dx*.618, h+r*.546, z+dz*.618), (x+dx*.72, h+r*.664, z+dz*.72), r*.13, "ffe9bd", 5)


def faerie_ring():
    stepping_stones()
    # The circle spans both western cells. Small glow caps edge a quiet clearing.
    x, z = -.469, -.058
    turned(x, z, "566d3a", [(0, .419), (.096, .384)], 15, 1.772)
    for i in range(12):
        a = tau*i/12
        u, v = x+.299*cos(a), z+.648*sin(a)
        size = rand(.086, .124)
        stone(u, 0, v, size*1.36, .144, pick(lichen))
        mushroom(u, v, rand(.196, .36), size)
        if i%2 == 0:
            gem(u+.058, .441, v, .027, "ffe88b")
    # A broken, lichen-covered lintel and a pair of tall fruiting bodies.
    for i in range(6):
        stone(.069+i*.139, 0, -.648, .148, rand(.306, .71), pick(ashlar))
    for i in range(5):
        leaves(.131+i*.146, -.278, 0, rand(.17, .266), 5)
    mushroom(.39, -.542, .936, .248)
    mushroom(.67, -.398, .503, .181)
    mushroom(.219, -.343, .287, .141)


def clover(x, y, z, r, leaf_count):
    """Each folded heart has a pale midrib and two lobes."""
    rod((x-.04, .035, z), (x, y, z), .055*r, "597337", 5)
    turn = rand(0, tau)
    for i in range(leaf_count):
        a = turn+tau*i/leaf_count
        def point(u, v, h):
            return x+r*(u*cos(a)+v*sin(a)), y+r*h, z+r*(v*cos(a)-u*sin(a))
        center = point(0, 0, 0)
        edge = [(0, .824, .097), (.137, 1, .18), (.362, .951, .23), (.536, .65, .217), (.446, .396, .116)]
        for s in (-1, 1):
            palette = ("388e3c", "57a434", "408d35") if s == 1 else ("5faa3f", "85b637")
            for p, q in zip(edge, edge[1:]):
                u, v, d = p
                a2, b, e = q
                points = [center, point(u*s, v, d), point(a2*s, b, e)]
                face(points[::s], pick(palette))
            beam(point(0, .254, .049), point(.274*s, .591, .179), .036*r, "b3ce60")


def clover_field():
    stepping_stones()
    for cx, cz in [(-.464, -.446), (.417, -.477), (-.466, .383)]:
        turned(cx, cz, "547534", [(0, .432), (.119, .389)], 9)
        for i in range(9):
            a = tau*i/9
            x, z = cx+.298*cos(a), cz+.298*sin(a)
            stone(x, 0, z, .117, .217, pick(lichen))
            clover(x, rand(.204, .307), z, .127, 3)
            if i%3 == 0:
                rod((x, .15, z), (x, .403, z), .012, "8c9a4c", 5)
                turned(x, z, pick(("f1dcbe", "dd88a2")), [(.331, .039), (.413, .074), (.458, .025)], 6)
        clover(cx, .391 if cz > 0 else .533, cz, .327, 4)
    # The largest, gilded four-leaf clover grows from a split standing stone.
    stone(-.448, 0, -.393, .174, .915, "b9ac8a")
    clover(-.448, 1.151, -.393, .403, 4)
    gem(-.448, 1.165, -.393, .055, gilt)


def mineral_spring():
    stepping_stones()
    for i in range(10):
        x = -.742+.167*i
        stone(x, 0, -.748, .178, rand(.537, 1.013), pick(chalk), .748)
    # Three staggered terraces of pale travertine. The spillways have a white lip.
    for x, z, y, r in [(-.477, .407, .173, .389), (-.44, -.274, .444, .395), (.342, -.468, .71, .396)]:
        turned(x, z, "c1aa84", [(0, r*.901), (y*.50, .878*r), (y, r)], 11)
        with finish("Alloy"):
            turned(x, z, "46c3bc", [(y-.042, .915*r), (y+.023, r*.923)], 18)
        for i in range(18):
            a = tau*i/18
            stone(x+r*.923*cos(a), y-.11, z+r*.923*sin(a), .085, rand(.14, .21), pick(chalk), .869, 5)
        for i in range(4):
            a = rand(.11, tau)
            stone(x+.186*cos(a), y+.019, z+.186*sin(a), .034, .032, "c2e9cf", n=4)
    for i in range(5):
        u = (i-2)*.034
        for a, b in [((.076, .746, -.401+u), (-.211, .461, -.288+u)),
                     ((-.486+u, .487, .004), (-.54+u, .184, .293))]:
            rod(a, b, .029, pick(("70dad2", "d1f6ef")), 5)
    for x, z in [(-.758, .117), (-.207, .093), (.739, -.173)]:
        leaves(x, z, 0, .331)
    for i in range(5):
        a = i*tau/5
        strip((.49, .359, -.724), (.49+.157*cos(a), rand(.973, 1.348), -.724+.142*sin(a)), "9ad6c9",
              [(0, .066), (.741, .093), (1, .007)], 5)


def rainbow():
    stepping_stones()
    # A faceted glass arch, leaned away from the visitor to expose its spectrum overhead.
    colors = ("b24c5c", "d67e4b", "efd05c", "75af68", "489bac", "4f699f", "8f66ac")
    for j, c in enumerate(colors):
        def point(i, k, back):
            a = tau*i/44
            return (.842-k*.048)*cos(a), .253+(1.204-k*.067)*sin(a), -.231-(.574-k*.033)*sin(a)-back*.084
        with finish("Alloy"):
            for i in range(22):
                front = [point(i, j, 0), point(i+1, j, 0), point(i+1, j+1, 0), point(i, j+1, 0)]
                back = [point(i, j, 1), point(i+1, j, 1), point(i+1, j+1, 1), point(i, j+1, 1)]
                face(front, c, 1.34)
                face(back[::-1], c, .86)
                for k in (0, 2):
                    face([front[k+1], front[k], back[k], back[k+1]], c)
    for s in (-1, 1):
        stone(.675*s, 0, -.289, .191, .392, chalk[0])
        for j in range(7):
            stone(s*rand(.357, .755), 0, rand(-.742, -.214), .148, rand(.211, .456), pick(ashlar))
        for i in range(5):
            gem(s*rand(.419, .77), rand(.239, .567), rand(-.642, -.177), .079, pick(("ffda91", "b6ece5")))
    # A low copper cauldron full of irregular coins anchors the western end.
    x, z = -.478, .393
    turned(x, z, iron, [(0, .24), (.193, .357), (.4, .327), (.46, .273), (.493, .312)], 12)
    turned(x, z, brass, [(.479, .313), (.536, .307)], 12)
    for i in range(41):
        a, r = rand(0, tau), rand(.01, .237)
        u, v = x+r*cos(a), z+r*sin(a)
        y = .562-r*.213+rand(0, .043)
        rod((u, y-.054, v), (u+.006, y, v), .047, brass, 7)
    for s in (-1, 1):
        for i in range(8):
            def at(j):
                return x+s*(.328+.09*cos(j*tau/8)), .308+.091*sin(j*tau/8), z
            rod(at(i), at(i+1), .021, brass, 5)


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
