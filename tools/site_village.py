"""Original roadside halls, workshops, schools and camps. South is +Z."""
from math import cos, sin, tau

from site_art import (
    arch, bark, barrel, beam, box, brass, coal, face, finish, iron, m, oak, pick,
    post, rand, rod, roof, stone, strip, table, timber, wall, wheel, wood,
)

lime, bone, amber = "d3bb94", "efe1be", "ffbc60"
copper, peacock, grape = "c57d48", "407b78", "855a91"
clay = ("ad4b35", "88372a", "bd6040", "974532")
pine = ("47775b", "4f7754", "39685a", "578360")
indigo = ("40578b", "476f9c", "5488aa", "384a72")
crow = ("39354a", "545066", "384653", "494958")


def approach(x):
    """Broken paving to meet the road, clear even for a mounted visitor."""
    for i in range(5):
        w = .28 - .022*i
        for side in (-1, 1):
            box(x + side*w*.52 + rand(-.018, .018), 0, .155*i,
                w, .054 - .007*i, .147, pick(m.limestone), .021)


def lamp(x, y, z, w=.145, h=.25):
    box(x, y-.024, z, w+.05, h+.048, .052, bark)
    with finish("Glow"):
        box(x, y, z+.023, w, h, .023, amber)
    box(x, y, z+.036, .018, h, .02, post)
    box(x, y+h*.56, z+.036, w, .018, .02, post)
    box(x, y-.038, z+.04, w+.094, .039, .077, timber)


def door(x, z, r=.211, h=.36):
    approach(x)
    box(x, 0, z, r*2, h, .067, coal)
    rod((x, h, z), (x, h, z+.034), r, coal, 18)
    for i in range(-3, 4):
        dx = r*i*.27
        box(x+dx, .04, z+.036, r*.248, h+(r*r-dx*dx)**.5-.07, .018, pick((bark, wood, post)))
    for side in (-1, 1):
        for j in range(3):
            box(x+side*r, j*h/3, z+.025, .078, h/3, .103, pick(m.limestone), .021)
        for y in (.16, h):
            box(x+side*r*.59, y, z+.047, r*.62, .032, .019, iron)
        rod((x+side*.046, .25, z+.044), (x+side*.046, .25, z+.075), .017, brass)
    arch(x, h, z+.024, r, 11, m.limestone, .073)
    box(x, h+r-.051, z+.037, .083, .124, .112, lime, .024)


def hall(x, z, w, d, h, rise, tiles, plaster=lime, bays=3):
    """Limewash panels, diagonal braces and joints over a dressed sill."""
    box(x, 0, z, w+.052, .18, d+.036, m.granite[0])
    box(x, .12, z, w, h-.12, d, plaster)
    front = z+d/2
    wall(x-w/2, front, w, 2)
    for y in (.19, h-.084):
        box(x, y, z, w+.073, .082, d+.075, bark)
    for side in (-1, 1):
        a = x+side*w/2
        cheek = [(a, h-.01, z-side*d*.5), (a, h+rise-.02, z), (a, h-.01, z+side*d*.5)]
        face(cheek, plaster)
        box(a, h-.03, z, .065, rise, .068, wood)
        for b in (-1, 1):
            beam((a, .24, z), (a, h-.05, z+b*d*.5), .055, post)
            box(a, .12, z+b*d*.5, .078, h-.12, .078, post)
    for i in range(bays):
        mid = x+w*((i+.5)/bays-.5)
        if i:
            box(mid-w/(2*bays), .13, front, .066, h-.13, .066, bark)
        if i != bays//2:
            lamp(mid, h*.52-.054, front+.014, min(.206, w/bays*.39), .22)
            for side in (-1, 1):
                beam((mid+side*w/(2*bays), h-.252, front),
                     (mid+side*(w/(2*bays)-.194), h-.054, front), .05, wood)
    roof(x, z, w+.15, d+.147, h, rise, tiles)


def spire(x, z, r, y, h, tiles, bend=0):
    """Layered flared shingles and turned cap. The witch's rafters curl across the ridge."""
    for i in range(6):
        def ring(t):
            return (x+bend*t**3, y+t*h, z), r*(.055+.945*(1-t)**1.37)
        a, ra = ring(i/6)
        b, rb = ring((i+1)/6)
        strip(a, b, tiles[i % len(tiles)], [(0, ra*1.04), (.18, ra*.89), (1, rb*.87)], 12)
    rod(b, (b[0], y+h+.113, z), .023, brass)
    rod((b[0], y+h+.029, z), (b[0], y+h+.076, z), .051, brass)


def turret(x, z, r, h, tiles, rise, tint=lime):
    strip((x, 0, z), (x, h, z), tint, [(0, r*1.1), (.23, r), (.74, r*.92), (1, r)], 10)
    for y in (.131, h-.43, h-.083):
        rod((x, y, z), (x, y+.074, z), r*1.054, pick(m.granite), 10)
    lamp(x, h-.338, z+r*.941, .11, .186)
    spire(x, z, r*1.25, h, rise, tiles)


def flue(x, z, height, c):
    strip((x, .1, z), (x, height, z), c, [(0, .206), (.69, .137), (1, .128)], 8)
    for y in (height*.74, height-.135, height-.048):
        rod((x, y, z), (x, y+.054, z), .161, iron, 8)
    rod((x, height, z), (x, height+.009, z), .105, coal)


def tavern():
    hall(0, -.485, 2.45, .622, 1.036, .413, m.tile, bays=5)
    door(0, -.164)
    # A dormer over the door, chimney stacks and an outdoor ale bench.
    hall(0, -.356, .602, .404, 1.277, .351, clay, bays=1)
    lamp(0, .825, -.121, .254, .304)
    flue(-.838, -.59, 1.853, m.brick[0])
    flue(-1.07, -.63, 1.705, m.brick[1])
    table(-.967, .599, .727, .331)
    for x in (-1.229, -.741):
        barrel(x, .165, .16, 0)
    for x in (-1.14, -.886):
        rod((x, .302, .535), (x, .43, .535), .052, oak)
        rod((x, .427, .535), (x, .447, .535), .058, bone)
    # Brass-hooped tun in a cradle. A suspended foaming mug marks the inn.
    strip((.962, .354, .052), (.962, .354, .737), timber,
          [(0, .245), (.46, .324), (1, .25)], 14)
    for z, r in ((.09, .27), (.346, .333), (.654, .272)):
        rod((.962, .354, z), (.962, .354, z+.055), r, iron, 14)
    for x in (.786, 1.134):
        box(x, 0, .381, .106, .179, .752, bark)
    rod((.962, .29, .73), (.962, .29, .851), .031, brass)
    box(1.332, 0, .338, .069, 1.385, .073, post)
    box(1.064, 1.261, .338, .678, .074, .073, oak)
    beam((1.33, .969, .338), (1.107, 1.278, .338), .056, wood)
    rod((.921, .867, .338), (.921, 1.294, .338), .016, iron)
    rod((.921, .827, .338), (.921, 1.098, .338), .12, brass, 10)
    for y in (.844, 1.052):
        rod((.921, y, .338), (.921, y+.026, .338), .127, iron)
    for i in range(3):
        stone(.86+.067*i, 1.074, .338, .083, .077, bone)
    for i in range(7):
        def handle(j):
            return (1.016+.102*sin(j*tau/14), .965+.082*cos(j*tau/14), .338)
        rod(handle(i), handle(i+1), .018, brass)


def dwelling():
    hall(0, -.48, 1.875, .67, .844, .407, pine, "bd8c57")
    door(0, -.147, .253)
    # Horned lintel and two matching roof peaks above a curved palisade.
    for s in (-1, 1):
        turret(s*1.051, -.32, .274, 1.022, pine, .565, timber)
        beam((s*.36, .572, -.068), (-s*.379, 1.104, -.068), .085, oak)
        strip((s*.209, 1.003, -.106), (s*.464, 1.415, -.106),
              bone, [(0, .09), (.54, .062), (1, .004)], 7)
        prev = None
        for i in range(13):
            t = i*tau/19-.195
            x, z = s*(.961+.36*cos(t)), .174+.563*sin(t)
            h = rand(.412, .546)
            strip((x, 0, z), (x, h, z), pick((wood, timber, post)),
                  [(0, .087), (.78, .074), (1, .009)], 6)
            if prev:
                beam(prev, (x, .277, z), .055, bark)
            prev = (x, .277, z)
        roof(s*.928, .257, .631, .568, .461, .167, m.roof_oak, lean=True)



def canopy(x, z, w, d, h, pigment, stripes):
    """Stretched striped canvas with alternating scallops along the valance."""
    for s in (-1, 1):
        for t in (-1, 1):
            box(x+s*(w*.5-.053), 0, z+t*(d*.5-.057), .053, h+.036, .053, timber)
        box(x+s*(w*.5-.05), 0, z, .068, h+.291, .066, oak)
        rod((x+s*(w*.5-.05), h+.294, z), (x+s*(w*.5-.05), h+.365, z), .041, brass)
        box(x, h-.04, z+s*(d*.5-.042), w, .054, .052, post)
        for i in range(stripes):
            col = pigment if i%2 == 0 else bone
            left, right = i/stripes-.5, (i+1)/stripes-.5

            def point(u, v, drop=0):
                return (x+s*w*u, h+.277*(1-v)**2-.042*(1-4*u*u)-drop, z+s*v*d*.5)

            for j in range(3):
                a, b = j/3, (j+1)/3
                p = [point(left, a), point(left, b), point(right, b), point(right, a)]
                face(p, col)
                face(p[::-1], col, .62)
            a, b = point(left, 1, .088), point(right, 1, .088)
            face([point(left, 1), a, point((left+right)*.5, 1, .142), b, point(right, 1)], col)
    box(x, h+.205, z, w, .056, .054, oak)


def marketplace():
    approach(0)
    canopy(0, -.491, 2.533, .827, .982, "bb813f", 13)
    # Opposed stalls and trays of fruit. Scales occupy the high point of the market.
    for s, cloth, goods in [(-1, "ab4132", ("cd5b34", "dd8238")), (1, peacock, ("a8ab42", "d7c66b"))]:
        x = s*.992
        canopy(x, .337, .802, .697, .727, cloth, 5)
        table(x, .628, .759, .394)
        for j in range(2):
            a = x+(j-.5)*.352
            box(a, .302, .628, .345, .064, .336, wood)
            for i in range(10):
                stone(a+rand(-.102, .102), .344, .628+rand(-.092, .092),
                      .061, rand(.073, .116), goods[j], n=5)
        barrel(s*.612, -.116, .117, 0)
        box(s*.81, .02, -.493, .812, .36, .423, post)
        box(s*.81, .347, -.493, .881, .05, .45, oak)
    rod((0, 1.163, -.505), (0, 1.777, -.505), .041, brass)
    box(0, 1.639, -.505, .969, .054, .06, brass)
    for s in (-1, 1):
        x = s*.385
        for t in (-1, 1):
            rod((x, 1.667, -.505), (x+t*.143, 1.405, -.505), .011, brass)
        strip((x, 1.331, -.505), (x, 1.419, -.505), brass, [(0, .068), (1, .174)], 12)


def artifact_merchant():
    hall(0, -.49, 2.386, .629, .802, .26, (grape, "683c65", "724572"))
    door(0, -.173)
    for z in (.764, .909):
        box(0, 0, z, .426, .019, .13, "b5a48b")
    # Ribbed silk pavilion and open coronet above the merchant's galleries.
    rod((0, 1.016, -.483), (0, 1.183, -.483), .41, brass, 14)
    layers = [(0, .377), (.22, .45), (.41, .427), (.77, .193), (1, .053)]
    strip((0, 1.173, -.483), (0, 1.866, -.483), grape, layers, 14)
    for i in range(7):
        a = i*tau/7
        last = None
        for t, r in layers:
            p = (r*cos(a), 1.173+.693*t, -.483-r*sin(a))
            if last:
                rod(last, p, .016, brass, 5)
            last = p
    for i in range(6):
        a = i*tau/6
        strip((.059*cos(a), 1.828, -.483+.059*sin(a)), (.163*cos(a), 2.009, -.483+.163*sin(a)),
              brass, [(0, .048), (.66, .067), (1, .017)], 5)
    rod((0, 1.827, -.483), (0, 1.898, -.483), .097, brass)
    # Two tall cut stones, cradled in the jeweller's claws.
    for s, gem in [(-1, "48c5c6"), (1, "d44672")]:
        x, z = s*.971, .357
        strip((x, 0, z), (x, .604, z), crow[0],
              [(0, .356), (.24, .317), (.43, .211), (.86, .264), (1, .363)], 10)
        for y, r in ((.108, .344), (.422, .265), (.591, .368)):
            rod((x, y, z), (x, y+.051, z), r, brass, 10)
        for i in range(5):
            a = i*tau/5
            strip((x+.321*cos(a), .61, z+.321*sin(a)), (x+.245*cos(a), .886, z+.245*sin(a)),
                  brass, [(0, .041), (.83, .031), (1, .008)], 5)
        with finish("Alloy"):
            strip((x, .556, z), (x, 1.157, z), gem, [(0, .061), (.61, .26), (.76, .237), (1, .087)], 7)


def war_machine_factory():
    hall(.067, -.502, 2.282, .628, .803, .292, m.slate, "82716a")
    door(0, -.192, .279, .377)
    for i in range(2):
        flue(-1.167+.331*i, -.503, 1.98-.26*i, m.brick[0])
    # Cast gear half-emerging from the roof, with exposed keyed shaft.
    for i in range(14):
        a = tau*i/14
        beam((.702+.297*cos(a), 1.137+.297*sin(a), -.298),
             (.702+.398*cos(a), 1.137+.398*sin(a), -.298), .088, iron, 1.31)
    wheel(.702, 1.137, -.298, .316, 20, spokes=7)
    rod((.702, 1.137, -.478), (.702, 1.137, -.164), .084, brass)
    # Field ballista on spoked wheels, with paired bow arms drawn back to the lock.
    box(.964, .33, .351, .187, .148, .973, timber)
    beam((.964, .47, -.065), (.964, .72, .879), .147, post)
    for s in (-1, 1):
        wheel(.967+s*.256, .304, .395, .297, 12, 1, 6)
        rod((.968, .304, .395), (.967+s*.327, .304, .395), .066, oak)
        a, b = (.964+s*.262, .631, .451), (.964+s*.414, .593, .206)
        beam((.964, .671, .597), a, .087, oak)
        beam(a, b, .067, wood)
        rod(b, (.964, .558, -.065), .013, bone, 5)
    rod((.964, .551, -.066), (.964, .818, .884), .021, oak)
    strip((.964, .778, .713), (.964, .835, .925), iron, [(0, .081), (1, .008)], 4)
    for i in range(5):
        h = .231 if i==4 else .012
        x, z = (-.971, .489) if i==4 else (-1.133+.324*(i%2), .332+.318*(i//2))
        strip((x, h, z), (x, h+.326, z), iron,
              [(0, .072), (.2, .131), (.52, .163), (.8, .13), (1, .042)], 9)
    for s in (-1, 1):
        box(-.973+s*.367, 0, .491, .083, .157, .767, bark)
        box(-.973, 0, .491+s*.366, .673, .157, .084, wood)



def hill_fort():
    # Rectangular gatehouse and two lower round drums rise from split granite.
    box(0, 0, -.489, 1.126, 1.317, .649, "897e69")
    for y in (.16, .892, 1.289):
        box(0, y, -.489, 1.218, .107, .731, "baad94")
    for y in (.22, .535):
        for s in (-1, 1):
            box(s*.488, y, -.167, .162, .318, .123, pick(m.granite), .037)
    door(0, -.162, .312, .424)
    for x in (-.351, 0, .351):
        box(x, .995, -.158, .068, .207, .042, coal)
    for s in (-1, 1):
        for i in range(5):
            box((i-2)*.262, 1.377, -.489+s*.299, .159, .218, .168, pick(m.limestone), .031)
        box(s*.528, 1.377, -.489, .156, .213, .163, pick(m.limestone), .028)
        x, z = .963*s, .339
        wall(s*.718, -.733, 1.041, 7, along_z=True)
        for i in range(11):
            a = i*tau/11
            stone(x+.291*cos(a), 0, z+.332*sin(a), .142, rand(.325, .57), pick(m.granite))
        for i in range(4):
            stone(s*(1.053+rand(-.093, .093)), 0, -.61+.201*i,
                  .214, rand(.521, .858), pick(m.granite))
        strip((x, .051, z), (x, 1.083, z), "b39f81",
              [(0, .391), (.456, .328), (.874, .329), (1, .41)], 12)
        for y, r in ((.443, .363), (.919, .349), (1.049, .424)):
            rod((x, y, z), (x, y+.077, z), r, pick(m.granite), 12)
        rod((x, 1.117, z), (x, 1.14, z), .296, bark, 12)
        for i in range(9):
            a = tau*i/9
            box(x+.336*cos(a), 1.115, z+.336*sin(a), .144, .179, .143, pick(m.limestone), .034)
            if i%3 == 0:
                rod((x+.331*cos(a), .625, z+.331*sin(a)), (x+.331*cos(a), .806, z+.331*sin(a)), .033, coal, 5)


def stables():
    hall(0, -.492, 1.691, .655, .722, .444, clay, timber, bays=2)
    door(.477, -.165, .228, .312)
    # Large brass shoe laid on the front slope of the hayloft.
    def shoe(t):
        return (-.408+.274*cos(t), .997+.168*sin(t), -.286-.152*sin(t))
    for i in range(13):
        beam(shoe((i+4)*tau/20), shoe((i+5)*tau/20), .078, brass)
    for i in (4, 17):
        rod(shoe(i*tau/20), tuple(v+w for v, w in zip(shoe(i*tau/20), (0, .069, .056))), .059, brass)
    # Fenced paddock, manger, haystack and tie rail.
    for s in (-1, 1):
        x = -.471+.362*s
        for z in (.082, .437, .802):
            strip((x, 0, z), (x, .446, z), wood, [(0, .059), (.89, .059), (1, .035)], 5)
        for y in (.129, .298):
            box(x, y, .437, .056, .055, .793, oak)
            if s == -1:
                box(-.471, y, .802, .776, .054, .05, timber)
    box(-.464, .031, .609, .561, .202, .211, wood)
    box(-.464, .236, .609, .548, .022, .219, oak)
    box(-.464, .254, .609, .495, .008, .16, "4c696a")
    for i in range(9):
        x, z = -.47+.133*(i%3-1), .213+.089*(i//3-1)
        h = rand(.306, .501)
        strip((x, 0, z), (x, h, z), pick(("ddaf51", "ecc671", "bc8833")),
              [(0, .088), (.59, .067), (.94, .106), (1, .034)], 7, rough=.083)
        rod((x, .191, z), (x, .231, z), .082, post)


def den():
    hall(.237, -.49, 1.215, .637, .698, .319, crow, bark, bays=2)
    door(.505, -.174, .184, .279)
    # Shuttered watch post over a subsiding boarded cellar.
    x = -.49
    box(x, 0, -.362, .611, 1.08, .703, "635a56")
    for z in (-.671, -.052):
        for s in (-1, 1):
            box(x+s*.287, 0, z, .094, 1.349, .087, bark)
            beam((x+s*.284, .067, z), (x-s*.284, .772, z), .063, wood)
    for y in (.731, .82, .91, 1.212):
        box(x, y, -.356, .725, .084, .765, pick((bark, wood, post)))
    box(x, .981, -.363, .539, .243, .648, coal)
    with finish("Glow"):
        box(x, 1.052, -.038, .184, .045, .023, amber)
    roof(x, -.358, .853, .874, 1.276, .352, crow, ruin=True)
    # A hatch recessed in stone, topped by an iron-bound sliding cover.
    for side in (-1, 1):
        wall(x+side*.321, .152, .687, 2, along_z=True)
    box(x, .054, .479, .529, .054, .64, coal)
    for i in range(5):
        box(x-.071, .108, .234+.127*i, .449, .077, .123, pick((post, timber, wood)))
    for s in (-1, 1):
        box(x-.071+s*.143, .179, .482, .047, .029, .628, iron)
    barrel(-.251, .195, .118, .173)


def cartographer(deep):
    hall(.187, -.497, 1.278, .614, .702, .246, crow if deep else m.roof_oak, lime, bays=2)
    door(.5, -.177, .181, .291)
    x, z = -.432, -.391
    strip((x, 0, z), (x, 1.024, z), "92899b" if deep else lime,
          [(0, .367), (.317, .306), (.818, .316), (1, .414)], 10)
    for y, r in ((.135, .37), (.803, .355), (1.021, .434)):
        rod((x, y, z), (x, y+.067, z), r, brass, 10)
    lamp(x, .436, z+.301)
    # The world sphere: brass meridian, polar pin and raised land on a blue or violet sea.
    globe_y = 1.456
    strip((x, globe_y-.354, z), (x, globe_y+.354, z), "655087" if deep else "397899",
          [(.5-.5*cos(i*tau/20), .351*max(.113, sin(i*tau/20))) for i in range(11)], 16)
    for i in range(24):
        def arc(j):
            a = tau*j/24
            return (x+.419*cos(a), globe_y+.416*sin(a), z+.126*sin(a))
        rod(arc(i), arc(i+1), .025, brass, 6)
    rod((x-.179, .982, z-.094), (x+.174, 1.922, z+.095), .028, brass)
    for start, end, tilt in [(.5, 1.49, .6), (2.31, 3.36, .44), (1.97, 2.67, -.248)]:
        for i in range(9):
            a = rand(start, end)
            b = tilt + rand(-.33, .28)
            u, v, w = cos(a)*cos(b), sin(b), sin(a)*cos(b)
            strip((x+.306*u, globe_y+.306*v, z+.306*w), (x+.359*u, globe_y+.359*v, z+.359*w),
                  pick(("c89679", "b19e88") if deep else ("b3b363", "b8a768")),
                  [(0, .079), (1, .055)], 6)
    table(-.492, .442, .762, .552)
    box(-.487, .302, .433, .606, .015, .473, bone)
    for s in (-1, 1):
        rod((-.486+s*.283, .344, .184), (-.486+s*.283, .344, .692), .053, lime)
        rod((-.486+s*.283, .344, .123), (-.486+s*.283, .344, .74), .024, wood)
    for i in range(9):
        a = i*tau/9
        rod((-.486, .318, .433), (-.486+.173*cos(a), .32, .433+.169*sin(a)), .006, bark, 4)
    if deep:
        for i in range(4):
            a = -.756+.141*i
            strip((a, .001, .791), (a+rand(-.05, .051), rand(.272, .561), .849),
                  grape, [(0, .092), (.766, .067), (1, .005)], 5)



def university():
    hall(0, -.491, 2.524, .643, .951, .205, indigo, bone)
    door(0, -.174, .254, .449)
    # Ribbed lapis cupola, shallow lantern and finial.
    strip((0, 1.073, -.48), (0, 1.688, -.48), indigo[1],
          [(0, .422), (.31, .423), (.651, .365), (.866, .267), (1, .099)], 16)
    for y, r in ((1.205, .45), (1.665, .157), (1.852, .134)):
        rod((0, y, -.48), (0, y+.051, -.48), r, brass, 12)
    for i in range(8):
        a = i*tau/8
        u, v = cos(a), sin(a)
        rod((u*.094, 1.688, -.48+v*.094), (u*.094, 1.862, -.48+v*.094), .021, lime, 5)
        for y, r, h, end in ((1.238, .427, 1.479, .37), (1.48, .37, 1.617, .265), (1.617, .265, 1.686, .12)):
            rod((r*u, y, -.48+r*v), (end*u, h, -.48+end*v), .014, brass, 4)
    strip((0, 1.886, -.48), (0, 2.058, -.48), brass, [(0, .142), (1, .021)], 8)

    # Paired arcades ending in reading rooms, blue pediments and open books.
    for s in (-1, 1):
        x = s*.992
        box(x, .005, .291, .811, .121, 1.061, "aea292")
        for t in (-1, 1):
            a = x+t*.28
            for z in (.134, .526):
                strip((a, .098, z), (a, .745, z), bone,
                      [(0, .102), (.189, .071), (.846, .056), (1, .107)], 8)
                for y in (.177, .639):
                    rod((a, y, z), (a, y+.038, z), .086, brass)
        box(x, .724, .204, .737, .092, .792, lime)
        roof(x, .208, .799, .843, .813, .246, indigo)
        box(x, .127, .61, .38, .278, .266, "958b7e")
        for t in (-1, 1):
            beam((x, .421, .61), (x+.207*t, .472, .61), .066, bark, 4.3)
            beam((x, .448, .61), (x+.19*t, .498, .61), .061, bone, 4.1)


def war_academy():
    hall(0, -.483, 1.849, .616, .917, .419, clay, "bca681")
    door(0, -.175, .257, .439)
    for s in (-1, 1):
        turret(s*1.034, -.406, .291, 1.212, clay, .682)
        # Crossed blades are above the gate. Keep their hilts clear of the arch.
        a, b = (.293*s, .861, -.08), (-.362*s, 1.502, -.08)
        strip(a, b, "d2d6d5", [(0, .083), (.845, .064), (1, .004)], 4, aspect=.361)
        beam((.166*s, .734, -.08), (.425*s, .988, -.08), .052, brass)
        beam((.284*s, .869, -.08), (.461*s, .701, -.08), .064, post)
        # Round straw archery butts with contrasting rings on a trestle.
        x = s*.979
        for t in (-1, 1):
            beam((x+.261*t, .006, .693), (x-.126*t, .67, .235), .071, timber)
            beam((x+.223*t, .006, .022), (x-.086*t, .62, .377), .058, post)
        for i, col in enumerate((oak, clay[0], bone, clay[0], bone, clay[0])):
            d = i*.024
            rod((x, .486+d, .318+d-.035), (x, .506+d, .308+d+.034), .352-.057*i, col, 14)
        for t in (-1, 1):
            rod((x+.13*t, .484, .445), (x+.153*t, .329, .827), .011, oak, 4)
            rod((x+.148*t, .371, .724), (x+.153*t, .329, .827), .027, bone, 4)


def iron_pot(x, y, z, r):
    strip((x, y, z), (x, y+1.39*r, z), iron,
          [(0, .62*r), (.46, r), (.73, .98*r), (.927, .83*r), (1, .928*r)], 12)
    rod((x, y+1.39*r, z), (x, y+1.425*r, z), .829*r, coal, 12)
    for s in (-1, 1):
        rod((x+s*.74*r, y+1.16*r, z), (x+s*1.184*r, y+1.16*r, z), r*.122, brass, 6)


def hut(seer):
    x, z = -.404, -.358
    hall(.365, -.492, .925, .618, .68, .253, crow if seer else pine,
         "b89d8c" if seer else timber, 1)
    door(.495, -.175, .196, .294)
    # Splayed stilts, wattle waist and a roof that widens towards the eaves.
    for i in range(9):
        a = tau*i/9
        u, v = cos(a), sin(a)
        beam((x+.452*u, 0, z+.467*v), (x+.287*u, .809, z+.287*v), .073, post)
    strip((x, .204, z), (x, .996, z), "b69686" if seer else "918365",
          [(0, .317), (.29, .408), (.871, .366), (1, .391)], 9)
    for y, r in ((.172, .38), (.381, .409), (.874, .421)):
        rod((x, y, z), (x, y+.085, z), r, wood, 9)
    lamp(x, .51, .042, .132, .227)
    if seer:
        spire(x, z, .496, .927, .624, (grape, "69486e", "594067"))
        # Crescent on the ridge, with the same gold repeated around the pool.
        for i in range(12):
            def moon(j):
                a = (j+2)*tau/16
                return (x+.193*cos(a), 1.834-.208*sin(a), z)
            strip(moon(i), moon(i+1), brass, [(0, .007+.046*sin(i*tau/24)),
                                               (1, .007+.046*sin((i+1)*tau/24))], 6)
        rod((x, 1.615, z), (x, 1.828, z), .031, brass)
        strip((x, .012, .526), (x, .497, .526), "ada799",
              [(0, .311), (.235, .282), (.38, .161), (.681, .198), (.93, .337), (1, .361)], 10)
        rod((x, .477, .526), (x, .541, .526), .359, brass, 10)
        rod((x, .54, .526), (x, .548, .526), .311, "405580", 10)
        with finish("Alloy"):
            strip((x, .479, .526), (x, .816, .526), "84b7d1",
                  [(0, .084), (.347, .171), (.593, .181), (.833, .126), (1, .048)], 10)
    else:
        spire(x, z, .491, .917, .916, ("67794b", "627c50", "436851", "485e48"), -.376)
        iron_pot(x, .091, .508, .269)
        rod((x, .47, .508), (x, .485, .508), .211, "afce3e", 12)
        rod((x-.027, .473, .483), (x-.389, .863, .573), .021, oak)
        for i in range(13):
            a = tau*i/13
            stone(x+.293*cos(a), 0, .508+.294*sin(a), .071, rand(.073, .154), pick(m.granite))
            stone(x+rand(-.136, .136), .47, .508+rand(-.128, .128), .032, .046, "dce25d", n=4)


def refugee_camp():
    approach(.504)
    # Pegged canvas with a split doorway. The smaller tent sits across the wind.
    for x, z, w, h, d, tint in [(.454, -.492, .856, 1.116, .724, "c6996d"),
                                 (-.493, -.261, .772, .798, .976, "9e795c")]:
        box(x, h-.029, z, .049, .053, d+.078, post)
        for side in (-1, 1):
            a, b = x+side*w*.5, z+side*d*.5
            rod((x, 0 if side == -1 else h-.05, b), (x, h+.107, b), .029, oak)
            for i in range(5):
                p, q = z+side*d*(i/5-.5), z+side*d*((i+1)/5-.5)
                if i%2 == 0:
                    peg = (a+side*.025, .04, (p+q)/2)
                    rod(peg, (a+side*.031, .172, peg[2]), .022, oak, 6)
                    rod(peg, (x+side*w*.18, h*.541, peg[2]), .009, bone, 4)
                for j in range(3):
                    def fold(t, depth):
                        return (x+side*w*.5*t**1.296, h*(1-.937*t), depth)
                    pts = [fold(j/3, p), fold(j/3, q), fold((j+1)/3, q), fold((j+1)/3, p)]
                    face(pts, tint, rand(.776, 1.046))
                    face(pts[::-1], tint, .621)
            for t in (-1, 1):
                c = z+t*d*.5
                beam((x, h+.037, c), (a, .006, c), .033, wood)
                stone(a, 0, c, .046, .078, "a69e8c")
                face([(x, h, c), (a, .044, c), (x+side*w*.214, .03, c)], tint)
                face([(x, h, c), (x+side*w*.214, .03, c), (a, .044, c)], tint)
    for i in range(9):
        a = tau*i/9
        stone(-.408+.256*cos(a), 0, .612+.239*sin(a), .078, rand(.122, .202), pick(m.granite))
        with finish("Glow"):
            stone(-.413+rand(-.135, .135), 0, .615+rand(-.114, .115),
                  .053, .109, "ef743b", n=5)
    iron_pot(-.412, .174, .613, .151)
    for i in range(3):
        a = i*tau/3
        rod((-.413+.318*cos(a), 0, .61+.321*sin(a)), (-.417, .649, .612), .026, oak)
    rod((-.416, .329, .614), (-.416, .662, .611), .016, iron)


MODELS = {
    "tavern": tavern,
    "dwelling": dwelling,
    "marketplace": marketplace,
    "artifact-merchant": artifact_merchant,
    "war-machine-factory": war_machine_factory,
    "hill-fort": hill_fort,
    "buff.stables": stables,
    "den-of-thieves": den,
    "cartographer.surface": lambda: cartographer(False),
    "cartographer.underground": lambda: cartographer(True),
    "university": university,
    "war-academy": war_academy,
    "witch-hut": lambda: hut(False),
    "seer-hut": lambda: hut(True),
    "refugee-camp": refugee_camp,
}
