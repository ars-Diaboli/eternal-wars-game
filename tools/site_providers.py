"""Mills, alchemist's garden and six L-shaped weekly stores, with south at +Z."""
from functools import partial
from math import cos, sin, tau

import numpy as np

import site_groves as grove
from site_store_fronts import delivery_bay, eastern_wing, grain_stage
from site_art import (
    bark, barrel, beam, box, brass, coal, finish, iron, m, oak, pick, post,
    rand, rod, roof, rubble, stone, strip, timber, wood,
)

def mill_house(x, width, eave, tiles):
    """Limewashed timber frame on wet, worn courses with a hoist gable above the door."""
    from site_gothic import creeper

    left, right = x-width/2, x+width/2
    box(x, .031, -.493, width, eave-.031, .711, "bda88d")
    roof(x, -.503, width+.123, .883, eave, .412, tiles)
    for side in (-1, 1):
        a = x+side*width/2
        m.face([(a, eave-.026, -.501-.367*side), (a, eave+.413, -.501),
                (a, eave-.026, -.501+.367*side)], "998977")
        for t in (-1, 1):
            beam((a, eave, -.501+t*.368), (a, eave+.401, -.501), .054, bark)
            beam((a, .246, -.501), (a, eave, -.501+t*.34), .058, post)
        box(a, .173, -.501, .064, eave+.219, .069, wood)
        for i in range(5):
            box(a, 0, -.784+i*.146, .129, rand(.161, .216), .147, pick(m.granite), .063)
    for i in range(round(width/.16)):
        w = width/round(width/.16)
        u = left+w*(i+.5)
        for j in range(2):
            box(u, .113*j, -.143, w, .112, .109, pick(m.granite), .068)
    for y in (.202, eave-.082):
        box(x, y, -.134, width+.063, .076, .081, bark)
    for u in (left, right, .249, .714):
        box(u, .051, -.117, .067, eave-.05, .079, post)
    box(.48, .029, -.089, .404, .528, .081, coal)
    for i in range(6):
        box(.325+.062*i, .056, -.056, .059, .469, .037, pick((post, timber, wood)))
    for s in (-1, 1):
        for y in (.148, .427):
            box(.48+s*.125, y, -.038, .151, .034, .032, "473f3e")
        rod((.48+s*.047, .285, -.052), (.48+s*.047, .285, -.006), .021, "b78944", 6)
        beam((.48+s*.215, .575, -.104), (.48+s*.089, .698, -.104), .054, timber)
    box(.48, .516, -.089, .551, .075, .099, post)
    # A dormer is set across the ridge. Its projecting beams support the grain hoist.
    y = eave+.109
    box(.472, eave-.076, -.26, .378, .233, .335, timber)
    for s in (-1, 1):
        a = .472+s*.229
        m.face([(.472, y, -.091), (a, y, -.091), (.472, y+.22, -.091)][::s], "a99173")
        beam((a, y, -.071), (.472, y+.221, -.071), .052, bark)
        for j in range(4):
            z = -.081-j*.112
            beam((a, y+.014, z), (.472, y+.234, z), .035, pick(tiles), 3.52)
    box(.472, y-.167, -.081, .193, .238, .034, coal)
    for i in (-1, 0, 1):
        box(.472+.059*i, y-.146, -.063, .041, .174, .021, "d6974e")
    box(.472, y-.202, -.062, .261, .043, .059, post)
    chimney = left+.126 if x < .1 else right-.116
    for i in range(6):
        box(chimney, eave+.163+i*.078, -.608, .142, .077, .159, pick(m.brick), .056)
    box(chimney, eave+.624, -.608, .187, .063, .186, m.shale)
    box(chimney, eave+.684, -.608, .094, .013, .118, coal)
    creeper(right-.084, eave-.042, -.093, .52)


def windmill():
    mill_house(.533, .713, .701, m.roof_oak)
    x, z = -.252, -.558
    strip((x, 0, z), (x, 1.454, z), "b7a58d", [(0, .426), (1, .283)], 16)
    for i in range(14):
        a = i*tau/14
        def at(r, h):
            return x+r*cos(a), h, z+r*sin(a)
        beam(at(.403, .216), at(.282, 1.423), .043, post)
        beam(at(.334, 1.177), at(.374, 1.456), .042, bark)
        for j in range(3):
            angle = a+.203*(j%2)
            r = .391-.011*j
            strip((x+r*cos(angle), .109*j, z+r*sin(angle)),
                  (x+r*cos(angle), .109*(j+1), z+r*sin(angle)), pick(m.granite),
                  [(0, .123), (.83, .129), (1, .115)], 5, angle, .051, .797)
    for h, r in ((.312, .415), (.727, .379), (1.13, .334), (1.422, .376)):
        rod((x, h, z), (x, h+.062, z), r, timber, 16)
    # Steep, overlapping courses of burnt clay follow the round cap.
    strip((x, 1.447, z), (x, 1.929, z), "703728", [(0, .385), (1, .049)], 15)
    for j in range(6):
        count = 22-j*3
        def tile(i, top):
            a = (i+.5*(j%2))*tau/count
            r = .398-.058*j-.077*top
            return x+r*cos(a), 1.469+.078*j+.094*top, z+r*sin(a)
        for i in range(count):
            a, b = tile(i, 0), tile(i+1, 0)
            m.face([a, tile(i, 1), tile(i+1, 1), b], pick(m.tile))
            m.face([a, b, (b[0], b[1]-.024, b[2]), (a[0], a[1]-.024, a[2])], "663827")
    strip((x, 1.887, z), (x, 2.071, z), brass,
          [(0, .094), (.37, .061), (.54, .073), (1, .011)], 8)
    with finish("Earth"):
        strip((-.477, 0, .406), (-.477, .054, .406), "675740",
              [(0, .456), (1, .411)], 13, rough=.071, aspect=1.062)
        for i in range(24):
            a = i*tau/24
            rubble(-.486+.387*cos(a), 0, .406+.391*sin(a), rand(.053, .108),
                   rand(.071, .129), pick(m.moss+m.granite))
    for a in (.87, 1.767, 2.67):
        u, v = cos(a), sin(a)
        for h in (.486, .909):
            r = .442-.094*h
            box(x+r*u, h, z+r*v, .103, .179, .077, coal)
            box(x+r*u, h+.036, z+r*v+.021, .049, .102, .058, "ce8845")
            box(x+r*u, h-.022, z+r*v, .163, .046, .114, m.granite[0])
    barrel(-.777, .266, .123)
    barrel(-.627, .558, .147)
    # Sacks waiting to be lifted.
    for u, v, h in ((-.327, .405, .354), (-.223, .622, .299), (-.482, .719, .276)):
        strip((u, .046, v), (u+.024, h, v), "ad956b",
              [(0, .106), (.31, .128), (.71, .1), (.906, .044), (1, .073)], 9, rough=.092)
        rod((u+.024, h-.044, v), (u+.024, h-.018, v), .067, bark)

    # The shader tilts the entire rotating frame around the tip of this spindle.
    rod((x, 1.373, z), (x, 1.373, -.052), .069, wood)
    with finish("Sails"):
        for i in range(4):
            t = (i+.5)*tau/4
            def pt(r, w=0, d=0):
                return x+cos(t)*r-sin(t)*w, 1.373+sin(t)*r+cos(t)*w, d-.052
            def cloth(k, f):
                r = .141+.59*k/8
                belly = .025*sin(f*tau*.5)+.008*sin(k*tau/4)
                return pt(r, .007+(.087+.04*k/8)*f, -.013+belly-.032*f)
            # Keep the outer rail inside the original rotating disc. The
            # reefing points leave the root and tip of each lattice bare.
            beam(pt(0), pt(.751), .044, bark)
            beam(pt(.124, .094, -.043), pt(.731, .134, -.045), .018, timber)
            reef = 4 if i == 1 else 2
            for k in range(8):
                beam(pt(.141+k*.07375, -.024), cloth(k, 1), .015, wood)
                if k < reef or k == 7:
                    continue
                for j in range(4):
                    a, b = j/4, (j+1)/4
                    panel = [cloth(k, a), cloth(k+1, a), cloth(k+1, b), cloth(k, b)]
                    tint = "93553e" if k == 6 else pick(("c2ad8b", "c4ae80", "baa273"))
                    m.face(panel, tint)
                    m.face(panel[::-1], tint, .83)
            beam(pt(.731, -.024), cloth(8, 1), .022, timber)
            # Bind the bundled cloth to the first covered crossbar.
            rod(cloth(reef, 0), cloth(reef, 1), .019, "c8ae81", 6)
            for f in (.24, .79):
                rod(cloth(reef, f-.05), cloth(reef, f+.05), .022, bark, 5)
        strip((x, 1.373, -.105), (x, 1.373, .021), iron,
              [(0, .088), (.671, .119), (1, .082)], 12)
        rod((x, 1.373, .015), (x, 1.373, .042), .051, brass)
    grain_stage(.701, water=False)


def water_wheel():
    mill_house(-.003, 1.704, .88, m.tile)
    for x in (-.731, -.277, .109):
        box(x, .203, -.112, .055, .653, .067, bark)
        beam((x, .823, -.108), (x+.167, .635, -.108), .054, wood)
    for x in (-.526, -.091):
        box(x, .371, -.131, .226, .342, .069, coal)
        for side in (-1, 1):
            box(x+side*.043, .431, -.093, .074, .215, .021, "ce8845")
        box(x, .534, -.086, .193, .021, .031, post)
        box(x, .378, -.085, .277, .047, .084, timber)

    # Sunken millrace. A shallow stony lip hides the edge of the horizontal
    # Water surface where the channel runs out beneath the mossy apron.
    with finish("Water"):
        for i in range(8):
            a = -.856+i*.0915
            for j in range(11):
                z = -.096+j*.091
                shade = ("557568" if i in (0, 7) or j > 9 else
                         pick(("497373", "467372", "365c62")) if j > 6 else "2c5358")
                m.face([(a, .095, z), (a, .095, z+.091), (a+.0915, .095, z+.091),
                        (a+.0915, .095, z)], shade)
        for i in range(22):
            x, z = rand(-.723, -.266), rand(.532, .862)
            m.face([(x-.014, .099, z), (x+.019, .099, z+rand(.031, .07)),
                    (x+.023, .099, z+.011)], pick(("98bcae", "79a5a4", "629290")))
    for side in (-1, 1):
        a = -.49+side*.373
        for i in range(7):
            box(a, 0, -.031+.138*i, .147, rand(.149, .204), .147, pick(m.granite), .081)
            with finish("Earth"):
                for j in range(3):
                    rubble(a+rand(-.038, .034), .103, -.047+.138*i+rand(-.037, .033),
                           rand(.036, .081), rand(.057, .123), pick(m.moss))
        box(a, .129, .457, .092, .432, .113, post)
        for j in (-1, 1):
            beam((a, .14, .457+.29*j), (a, .471, .457), .057, timber)
        box(a, .517, .457, .129, .066, .214, bark)
        box(a, .493, .457, .141, .036, .179, "50494a")
    for i in range(14):
        rubble(-.886+i*.061, 0, .925, rand(.061, .089), rand(.103, .154), pick(m.granite), .637)
    with finish("Earth"):
        for i in range(14):
            x = -.873+i*.058
            rubble(x, .054, rand(.887, .932), rand(.033, .069), rand(.067, .108), pick(m.moss))
        for x, z in ((-.86, .733), (-.143, .833), (-.826, .225)):
            for j in range(16):
                u, v = rand(-.047, .044), rand(-.056, .076)
                m.face([(x+u-.017, .131, z+v), (x+u+.017, .136, z+v),
                        (x+1.527*u, rand(.213, .376), z+1.48*v)], pick(m.moss))
    rod((-.962, .474, .457), (-.012, .474, .457), .058, "4c4140", 10)
    with finish("Paddles"):
        for x in (-.708, -.272):
            rod((x-.058, .474, .457), (x+.058, .474, .457), .109, post, 12)
            for s in (-1, 1):
                rod((x+s*.031, .474, .457), (x+s*.053, .474, .457), .117, iron, 12)
        for i in range(16):
            def rim(x, r, j=i):
                return x, .474+cos(j*tau/16)*r, .457+sin(j*tau/16)*r
            for x in (-.708, -.272):
                beam(rim(x, .365), rim(x, .365, i+1), .067, pick((post, timber, wood)))
                beam(rim(x, .391), rim(x, .391, i+1), .027, iron, 1.94)
                if i%2 == 0:
                    beam(rim(x, .059), rim(x, .361), .049, timber)
                    for s in (-1, 1):
                        beam(rim(x, .243), rim(x, .352, i+s), .031, post)
                rod(rim(x-.044, .365), rim(x+.044, .365), .024, "a58958", 6)
            # Pitched bucket boards span both rims with an open throat between buckets.
            for j in range(3):
                y = .352+.028*j
                beam(rim(-.749, y, i-.277+j*.091), rim(-.231, y, i-.277+j*.091),
                     .043, pick((wood, timber, post)), .91)
            beam(rim(-.758, .42, i-.089), rim(-.222, .42, i-.089), .026, "51463c", 1.24)
    grain_stage(.88, water=True)


def garden():
    for x, z, height in ((-.468, -.47, .127), (-.468, .479, .215), (.48, -.47, .159)):
        for side in (-1, 1):
            box(x, 0, z+.374*side, .845, height+.011*side, .095, pick(m.limestone), .044)
            box(x+.368*side, 0, z, .088, height-.009*side, .686, pick(m.limestone), .049)
        soil = height-.044
        with finish("Earth"):
            box(x, 0, z, .71, soil, .71, "463627")
        for i in range(10):
            # Group herbs by the wetter corners instead of spacing blooms evenly.
            a = x+(.132 if i < 6 else -.145)+rand(-.135, .135)
            b = z+rand(-.205, .258)
            size = rand(.09, .203)
            grove.tuft(a, soil-.014, b, size, grove.fern if i%3 else grove.oak)
            if i%2:
                flower = i in (1, 3) or (i == 7 and z > 0)
                with finish("Glow" if flower else "Earth"):
                    stone(a, soil+size*.62 if flower else soil-.008, b, .038, .054,
                          pick(("ad7593", "d68879", "d9ad54") if flower else m.moss), n=5)
    grove.elder(-.447, -.461, 1.908, .423, enchanted=True)
    # A broken front arch leaves the runner hanging from the two snapped ends.
    with finish("Bark"):
        for z in (-.726, -.206):
            arch = [(.48+.354*cos(i*tau/20), .591+.373*sin(i*tau/20), z) for i in range(11)]
            for foot in (arch[0], arch[-1]):
                beam((foot[0], .1, z), foot, .071, timber)
            for j, (a, b) in enumerate(zip(arch, arch[1:])):
                if z < -.3 or j not in (4, 5):
                    beam(a, b, .062, post)
        left, right = np.array(arch[6]), np.array(arch[4])
        for end, sign in ((left, 1), (right, -1)):
            beam(end, end+[.046*sign, -.022, .014], .037, timber)
        def vine(t):
            return (1-t)*left+t*right+[0, -.238*sin(t*tau/2), .046*sin(t*tau/2)]
        for j in range(8):
            rod(vine(j/8), vine((j+1)/8), .013, "594732", 5)
            grove.spray(vine(j/8), .52+j*2.7, .093, -.061, grove.fern, 4)
        for i in range(1, 10, 2):
            t = i*tau/20
            x, y = .48+.354*cos(t), .591+.373*sin(t)
            beam((x, y, -.8), (x, y-.043*(i==5), -.451 if i==5 else -.132), .05, timber)
            for z in ((-.72,) if i==5 else (-.72, -.45, -.19)):
                grove.tuft(x, y, z, .143, count=4)
            if i != 5:
                grove.ivy(x, y, -.181, rand(.186, .492))
    # A trailing herb spills over the front coping away from the path.
    for j in range(6):
        x = -.742+.047*j
        grove.spray(np.array([x,.196,.772]), 1.46, .116, .063, grove.fern, 4)
        grove.spray(np.array([x,.243,.875]), 1.57, .048, -.157, grove.fern, 4)
    with finish("Earth"):
        for j in range(4):
            rubble(-.795+j*.115,.213,.865,.045,.028,pick(m.moss))
    # A stone-paved potting shed, with seedlings and hanging bunches of
    # herbs drying on the open frame. Keep the fruiting beds in view.
    for i in range(4):
        for j in range(3):
            box(.198+.277*j, 0, .154+i*.216, .269, rand(.038,.062), .21, pick(m.limestone), .037)
    with finish("Bark"):
        m.table(.481, .444, .769, .352, .369)
        for x in (.184,.773):
            box(x, .054, .184, .067, .817, .071, post)
            beam((x,.609,.18),(x,.873,-.163),.047,timber)
            beam((x,.366,.557),(x,.179,.209),.041,wood)
        box(.473,.776,.171,.804,.065,.067,timber)
    for i in range(5):
        x = .238+i*.124
        h = rand(.115,.184)
        rod((x,.791,.208),(x,.708,.208),.013,bark,5)
        for j in range(4):
            a = tau*j/4
            strip((x,.733,.214),(x+.035*cos(a),.728-h,.214+.04*sin(a)),
                  pick(("786046","a29559","818048","72744f")),
                  [(0,.011),(.72,.029),(1,.013)],4)
    for x,z,y,r in ((.233,.463,.402,.096),(.547,.414,.402,.114),(.754,.514,.402,.065),
                    (.165,.758,.047,.145),(.769,.756,.047,.119)):
        top = y+1.79*r
        strip((x,y,z),(x,top,z),pick(("a4563f","bd7154","87493a")),
              [(0,r*.58),(.79,r),(.86,r*1.1),(1,r*1.09)],9,rough=.037)
        with finish("Earth"):
            rod((x,top,z),(x,top+.011,z),r*.879,"483f34",9)
        grove.tuft(x,top,z,r*1.46,grove.fern,count=4)


# The receiving yard lies west of the projecting delivery bay.
slate = ("505769", "4b535d", "626675", "444653")
patina = ("406866", "407775", "527b72", "40645f")
ochre = ("9b633e", "956140", "71422d", "915139")
brick = ("874e43", "9c5541", "703e36", "82463d")


def store_wall(x, width, eave, stonework):
    # Deep stone footings and battered infill panels behind the posts.
    box(x, .041, -.511, width, eave-.041, .681, "807774" if stonework else "ab977d")
    for j in range(3):
        for i in range(6):
            w = width/6
            box(x+(i-2.5)*w, .072*j, -.507, w-.004, .076, .737-j*.012, pick(m.granite), .024)
    for s in (-1, 1):
        a = x+s*width*.5
        for z in (-.837, -.174):
            if stonework:
                for j in range(7):
                    box(a, eave*j/7, z, .147 if j%2 else .098, eave/7, .141,
                        pick(m.limestone), .027)
            else:
                box(a, .129, z, .076, eave-.117, .081, bark)
            beam((a, eave, z), (a, eave+.296, -.51), .061, post)
        beam((a, .182, -.784), (a, eave-.04, -.211), .044, bark)
        box(x, eave-.068, -.511+.339*s, width+.065, .072, .077, timber)
        # Gable boards close the end of the tiled loft.
        for j in range(9):
            box(a, eave-.019, -.51+(j-4)*.078, .058, .32-.065*abs(j), .077, pick((bark, wood, timber)))


def store_yard():
    with finish("Earth"):
        strip((-.47, 0, .411), (-.47, .052, .411), "71563f", [(0, .441), (1, .425)],
              16, rough=.032, aspect=1.148)
        for i in range(21):
            a = i*tau/21
            x, z = -.47+.41*cos(a), .411+.482*sin(a)
            rubble(x, 0, z, rand(.044,.075), rand(.053,.133), pick(m.moss))
    for j in range(7):
        box(-.478, .032, .046+j*.126, .802, .056, .122, pick((post, timber, wood)), .012)
    for x in (-.84, -.113):
        box(x, .076, .427, .051, .067, .877, bark)


def store_hoist():
    # A braced lifting jib with a suspended iron ring over the ore bunker.
    x = -.421
    for j in range(3):
        box(x, j*.081, -.239, .335-j*.041, .089, .337-j*.044, pick(m.granite), .041)
    box(x, .209, -.239, .113, 1.26, .119, timber)
    for s in (-1, 1):
        beam((x+s*.225, .047, -.51), (x, .674, -.239), .059, bark)
    rod((x-.227, .54, -.239), (x+.167, .54, -.239), .082, iron, 10)
    for j in range(6):
        a = x-.177+.021*j
        rod((a, .54, -.239), (a+.018, .54, -.239), .089, "937651", 10)
    m.cords((x-.098, .54, -.315), (x-.054, 1.332, -.367))
    for y in (.282, .687, 1.408):
        box(x, y, -.239, .13, .045, .139, iron)
    beam((x, .755, -.218), (x, 1.293, .363), .087, bark)
    beam((x, 1.317, -.453), (x, 1.317, .603), .102, "af7948")
    for z in (-.276, .391, .538):
        box(x, 1.254, z, .113, .125, .036, iron)
    rod((x-.069, 1.217, .484), (x+.069, 1.217, .484), .089, iron, 10)
    rod((x-.083, 1.217, .484), (x+.083, 1.217, .484), .03, brass)
    for s in (-1, 1):
        rod((x, 1.218, .484+s*.083), (x, .796, .48+s*.029), .013, "c1a473", 5)
    def link(i):
        return x+.061*sin(tau*i/7), .724+.061*cos(tau*i/7), .482

    for j in range(7):
        rod(link(j), link(j+1), .016, iron, 5)


def oilcloth(crystal):
    """A lashed back edge, loose side flap and split hem over the ore."""
    def fold(k, edge):
        length = (.435 if crystal else .468) + .026*sin(3*k) + (.124 if k==1 else 0)
        spread = edge/3
        dip = (.048 if k in (0,8) else 0) + .014*sin(k*2)
        return (-.811+.084*k, .357+.129*sin(spread*2.7)-dip, .263+spread*(length-.238))

    for i in range(8):
        x = -.811+.084*i
        shade = pick(("3a3934","484a41","4c4438","434238"))
        for j in range(3):
            m.face([fold(i,j),fold(i,j+1),fold(i+1,j+1),fold(i+1,j)],shade)
        if i in (0,4,7):
            rod((x,.249,.279),fold(i,2),.009,"956f45",5)
        a,b = fold(i,3),fold(i+1,3)
        tip = (x+.023,.298 if i in (1,6) else .351,a[2]+.057)
        m.face([a,tip,b],shade)


def store_stock(resource):
    if resource == "lumber":
        # Stagger the end grain and retain the growth rings on the delivery side.
        first = len(m.faces)
        with finish("Timber"):
            m.log_lot(-.474, .443, 4, .724, .092, -.045, braced=True)
        for _, tint, pigment in m.faces[first:]:
            if pigment == m.log_tints[1]:
                tint *= [1.32, 1.48, 1.62]
        for s in (-1, 1):
            box(-.47+s*.362, .085, .534, .062, .36, .061, timber)
            box(-.47+s*.362, .348, .534, .074, .063, .074, iron)
        return
    m.crate_frame(-.473, .083, .531, .666, .542, False)
    box(-.473, .144, .531, .636, .106, .518, "292125" if resource=="mercury" else "4d4136")
    for s in (-1, 1):
        box(-.473+.257*s, .13, .825, .053, .178, .023, iron)
        for y in (.16, .276):
            rod((-.473+.257*s, y, .828), (-.473+.257*s, y, .849), .016,
                iron if resource == "ore" else brass, 5)
    if resource == "crystal":
        for i in range(19):
            rubble(rand(-.733, -.223), .248, rand(.419, .748), .087, rand(.065, .143),
                   pick(("746768","988b7c","ac9f8c","665d58")))
        with finish("Alloy"):
            strip((-.467,.257,.638),(-.401,.587,.614),"8f1b34",
                  [(0,.106),(.712,.089),(1,.006)],6)
            strip((-.419,.309,.622),(-.311,.477,.656),"581632",
                  [(0,.059),(.732,.053),(1,.006)],5)
        oilcloth(True)
    elif resource == "mercury":
        for i in range(3):
            for j in range(2):
                x,z = -.473+(i-1)*.211, .417+j*.236
                if (i,j) in ((0,0),(1,1),(2,1)):
                    h = rand(.478,.558)
                    strip((x,.242,z),(x,h,z),pick(("774939","b99873","a57350")),
                          [(0,.069),(.18,.087),(.67,.092),(.81,.048),(.92,.044),(1,.054)],8)
                    rod((x,h,z),(x,h+.041,z),.038,oak,7)
                else:
                    with finish("Alloy"):
                        m.flask(x, .241, z, rand(.084, .103), False)
        for x in (-.58, -.37):
            box(x, .227, .531, .023, .149, .539, oak)
        with finish("Alloy"):
            for x in (-.777,-.169):
                box(x,.238,.531,.036,.087,.531,"322b26")
            for z in (.279,.78):
                box(-.473,.238,z,.629,.087,.036,"322b26")
    elif resource == "gold":
        with finish("Alloy"):
            for i in range(2):
                for j in range(3-i):
                    x = -.626+(j-1+i*.5)*.116
                    strip((x, .248+i*.077, .513), (x, .325+i*.077, .513),
                          pick(("b37b32", "b99754", "bd8c3d")),
                          [(0, .075), (1, .058)], 4, tau/8, .016, 2.72)
            # A locked cage and a single bar awaiting assay.
            for j in range(5):
                z = .31+.104*j
                for x in (-.807,-.436):
                    box(x,.251,z,.027,.24,.023,iron)
                box(-.621,.47,z,.392,.026,.023,iron)
            for x in (-.797,-.629,-.436):
                box(x,.483,.518,.032,.03,.454,iron)
                box(x,.25,.718,.034,.239,.041,iron)
            strip((-.291,.25,.697),(-.291,.323,.697),"d9ab55",
                  [(0,.079),(1,.062)],4,tau/8,aspect=.91)
            rod((-.283,.253,.441),(-.283,.642,.441),.026,iron,7)
            beam((-.431,.601,.441),(-.138,.557,.441),.021,"997743")
            for s in (-1,1):
                x,y = -.283+.126*s,.578-.019*s
                for z in (.378,.504):
                    rod((x,y,.441),(x,y-.131,z),.008,iron,4)
                strip((x,y-.159,.441),(x,y-.124,.441),"956837",[(0,.034),(1,.074)],8)
    else:
        palette = (("a38a58", "b4a371", "d7c693", "887960", "b5a680") if resource == "sulfur"
                   else ("556171", "775345", "464450", "696c7d", "a15d3b"))
        # Set the largest fragments back from the slats. Break up the top
        # with smaller chips, keeping the base inside the crate.
        for j in range(4):
            for i in range(5):
                x, z = (i-2)*.098, (j-1.5)*.091
                h = .092+.09*(1-14*(x*x+z*z))
                stone(-.473+x, .233, .531+z, .084, h*rand(.89, 1.28), pick(palette), .88, 6)
        m.load(-.473, .338, .531, .398, .303, palette, 17, .059)
        if resource == "sulfur":
            stone(-.404,.298,.631,.149,.143,"e1d09e",.92,7)
            m.face([(-.506,.418,.669),(-.428,.443,.703),(-.311,.418,.626),
                    (-.424,.451,.563)], "ebc335")
            oilcloth(False)
        if resource == "ore":
            # Keep these small details independent of the rear wing layout.
            state = m.rng.getstate()
            # Friction strips the scale from the riveted corners.
            with finish("Alloy"):
                for s in (-1, 1):
                    x = -.473+.327*s
                    box(x,.119,.813,.049,.223,.055,"433837")
                    box(x-.027*s,.317,.827,.095,.023,.042,"9c9690")
                    beam((x+.024*s,.141,.839),(x+.019*s,.328,.839),.013,"948877")
                    beam((x,.334,.808),(x,.334,.741),.022,"7d7774")
            # Rust and fines collect beneath the hook, settling through the
            # forward slats onto the receiving platform.
            with finish("Earth"):
                for j in range(17):
                    a = j*2.39
                    r = .036+.008*j
                    rubble(-.421+r*cos(a), .331, .482+r*sin(a), .043,
                           .132-.24*r, pick(("a26844","84533b","6a4735","b07a4e")))
                for j in range(17):
                    x = -.474+rand(-.205,.257)
                    rubble(x,.083,rand(.819,.851),rand(.019,.046),rand(.021,.055),
                           pick(("674334","926142","5a4337")), .63)
            m.rng.setstate(state)


def warehouse(resource):
    from site_village import flue, turret
    from site_gothic import creeper

    west = len(m.faces)
    store_yard()
    # Split the hoist and open seasoning yard from the enclosed stores.
    open_bay = resource in ("ore", "lumber")
    fortified = resource in ("gold", "crystal")
    x, width = (.448, .746) if open_bay else (0, 1.662)
    eave = {"gold": 1.049, "crystal": .89, "mercury": .831, "sulfur": .719}.get(resource, .786)
    tiles = {"ore": slate, "lumber": ("84624c","946e4c","756052","a57b55","947256"),
             "gold": brick, "mercury": patina,
             "sulfur": ochre, "crystal": slate}[resource]
    store_wall(x, width, eave, fortified)
    roof(x, -.509, width+.151, .841, eave, .341, tiles)
    if open_bay:
        if resource == "ore":
            store_hoist()
            box(-.46, 0, -.629, .851, .105, .118, bark)
            for i in range(7):
                box(-.804+i*.114, .087, -.633, .11, rand(.455,.643), .046, pick((wood, timber, bark)))
            for y in (.211,.414):
                box(-.46, y, -.661, .842, .05, .051, post)
        else:
            m.trestle(-.489, -.334, .67, .861, .703, .179, tiles)
            for side in (-1, 1):
                box(-.458+.207*side, 0, -.357, .093, .125, .686, bark)
            for i in range(6):
                box(-.458, .124+i*.072, -.357, rand(.597,.715), .072, .664, pick((oak, timber, wood)))
    elif resource == "gold":
        turret(-.48, -.461, .331, 1.186, slate, .573, "91847a")
        for i in range(7):
            box(-.496+i*.078, .205, -.12, .036, .484, .041, iron)
        for y in (.306, .591):
            box(-.284, y, -.096, .577, .046, .039, brass)
    elif resource == "crystal":
        # A raised lantern with red panes admits light into the cutting loft.
        strip((-.39, .972, -.497), (-.39, 1.473, -.497), "665463",
              [(0, .266), (.89, .229), (1, .254)], 8)
        for i in range(8):
            a = i*tau/8
            x, z = -.39+.226*cos(a), -.497+.226*sin(a)
            with finish("Glow"):
                rod((x, 1.232, z), (x, 1.414, z), .055, "d7586c", 6)
        strip((-.39, 1.445, -.497), (-.39, 1.906, -.497), tiles[1],
              [(0, .307), (.163, .283), (.512, .161), (1, .008)], 8)
        rod((-.39, 1.85, -.497), (-.39, 1.98, -.497), .031, brass)
    else:
        if resource == "mercury":
            flue(-.55, -.538, 1.573, "864c39")
            flue(-.172, -.608, 1.368, "765344")
        else:
            for i in range(4):
                box(-.271, .298+i*.083, -.106, .661, .053, .106, bark)
        # A sloping shingled hood shelters the volatile cargo.
        roof(-.463, .051, .817, .544, .582, .206, tiles, lean=True)
        for s in (-1,1):
            box(-.463+.351*s, .081, .263, .061, .547, .069, bark)
    store_stock(resource)

    # Translate the yard and its backing hall as one assembly. Keep the
    # eastern wing entirely behind the missing corner of the footprint.
    for i in range(west, len(m.faces)):
        polygon, tint, pigment = m.faces[i]
        m.faces[i] = (np.asarray(polygon) - (.486, 0, 0), tint, pigment)
    eastern_wing(resource, eave, tiles)
    delivery_bay(resource, eave, tiles, fortified)
    creeper(-.385, eave-.091, .235, .342)
    if resource == "lumber":
        # A wet course marks the floor below the louvres. Darken the runoff
        # at the two exposed eaves without obscuring the newly sawn stock.
        for polygon, tint, pigment in m.faces[west:]:
            x,y,z = np.mean(polygon,axis=0)
            if y < .29 and pigment not in m.log_tints:
                wet = min(1., .48+.37*cos(x*11+z*2)+.18*sin(z*31))
                tint *= 1-(.29-y)*wet*np.array([1.59,1.08,.94])


MODELS = {
    "provider.windmill": windmill,
    "provider.water-wheel": water_wheel,
    "provider.mystical-garden": garden,
    **{"warehouse."+key: partial(warehouse, key) for key in m.ore},
}
