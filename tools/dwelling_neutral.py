"""Outlying recruitment sites for the independent creatures. Y up, +Z approach.

At 15 m, 2560×1440, BB/BA fits 1.84 × 1.84 m and BBB/BAB fits
2.76 × 1.84 m, height 1.53–2.47 m (~110–170 × 120–160 px).
Budget 6,400 travel triangles at 2 px², cap 12,000 or the lower fitted
limit. Four-cell plan 42,000–54,000, six-cell plan 63,000–81,000.
"""
from math import cos, sin, tau

import site_architecture as town
import site_groves as grove
import site_village as village
from site_architecture import bone, drum, lancet, lantern, shadow, taper
from site_art import finish, m, pick, rand
from site_banks import basalt, cairn, chalk, fire, ice, pier, plum, portal
from site_sacred import column, gem, step, votive


flint = ("8a847b", "696b66", "6b625b", "787474")
sandstone = ("c98e53", "d5ae79", "b67d50", "a9693d")
thatch = ("af7b3b", "d09a49", "ab7334", "c4924d")
steel = "b9cddd"


def terrace(palette, large=False):
    """Broken skirt and a tapered stair set into the approach, with projecting cheeks."""
    x = 0 if large else .435
    half = 1.23 if large else .778
    for i in range(32):
        a = i*tau/32
        u, v = cos(a), sin(a)
        edge = (u**4+v**4)**-.25
        px, pz = half*u*edge, .788*v*edge
        if pz > .3 and abs(px-x) < .41:
            continue
        m.rubble(px, 0, pz, rand(.073, .117), rand(.073, .164), pick(palette))
    for j in range(5):
        z, h = .217+j*.136, .26-j*.051
        joint = rand(-.11, .11)
        w = (.35 if large else .245)+j*.014
        for s in (-1, 1):
            m.box(x+(joint+s*w)/2, 0, z, w-joint*s-.005, h, .138, pick(palette), .021)
            m.box(x+s*(w+.063), 0, z, .124, h+.103, .142, pick(palette), .031)
    m.box(x, 0, .04, .75 if large else .57, .278, .242, pick(palette))


def stockade(x, z, count, h, dx, dz=0):
    for i in range(count):
        u, v = x+i*dx, z+i*dz
        m.strip((u, 0, v), (u+rand(-.03, .03), h*rand(.88, 1.15), v),
                pick((m.bark, m.post, m.wood)), [(0, .069), (.79, .062), (1, .007)], 6)
    for y in (.16, h*.61):
        m.beam((x-.48*dz, y, z+.48*dx), (u-.48*dz, y, v+.48*dx), .051, m.timber)


def den(palette):
    """A slumped ledge resting on a wedge of black rock behind the mouth."""
    m.stone(-.075, 0, -.29, .707, 1.29, palette[1], .681, 9)
    cairn(-.403, -.148, 1.264, .411, palette)
    cairn(-.463, .449, .636, .296, palette)
    cairn(.647, -.294, 1.051, .217, palette)
    m.box(.387, .12, .085, .66, .513, .269, shadow)
    m.rod((.386, .622, -.28), (.386, .622, .219), .327, shadow, 11)
    for s in (-1, 1):
        for j in range(3):
            m.stone(.39+s*(.31+.024*j), .218*j, .203, .113, .318, pick(palette))
        m.stone(.39+s*.247, .632, .18, .208, .302, pick(palette))
    m.stone(.383, .848, .146, .364, .294, palette[0], .94, 8)
    m.arch(.388, .59, .259, .307, 7, palette, .142)


def wolf():
    """Dark cleft below two leaning firs. Gnawed bones on a scree fan."""
    terrace(flint)
    den(flint)
    grove.conifer(-.451, -.431, 1.92, .337)
    grove.conifer(.248, -.526, 1.515, .292)
    for x, z in ((-.598, .38), (-.18, .611), (.051, -.22)):
        grove.tuft(x, .157, z, .229)
    for i in range(5):
        x, z = -.664+.101*i, .733-.096*(i%2)
        m.rod((x, .117, z), (x+.128, .099, z+.076), .026, bone, 5)
        m.stone(x, .087, z, .046, .075, bone, n=5)


def jungle_horror():
    """Overgrown cat temple. Matched ivory canines hang from a cracked lintel."""
    moss = ("98a177", "465448", "677251", "878e67")
    terrace(moss)
    den(moss)
    grove.elder(-.347, -.281, 1.923, .391)
    for j in range(3):
        m.box(.394, .921+j*.116, .183, .952-.135*j, .13, .334, pick(moss), .035)
    for s in (-1, 1):
        x = .397+.213*s
        m.box(x, .91, .374, .242, .132, .146, moss[1], .026)
        gem(x, .962, .451, .049, "e0c256", .49)
        taper((x, .901, .371), (x-.065*s, .461, .419), .081, .006, bone, 7)
    for i in range(5):
        grove.ivy(.019+i*.173, 1.259, .389, rand(.22, .39))
    for x, z in ((-.491, .615), (-.264, .418), (.59, -.547)):
        grove.tuft(x, .12, z, .294)


def peasant():
    """Cruck cottage and straw ricks. A three-tined fork stands by the low yard wall."""
    terrace(flint)
    village.hall(0, -.266, 1.496, .971, .867, .621, thatch, bays=4)
    village.door(.422, .272, .232, .514, pave=False)
    village.flue(-.43, -.359, 1.773, "98583e")
    m.wall(-.798, .759, .795, 2)
    m.wheel(-.521, .373, .609, .237, n=12, spokes=6)
    for x, z, h in ((-.627, .404, .847), (-.219, .432, .579)):
        m.strip((x, 0, z), (x, h, z), thatch[1],
                [(0, .232), (.65, .195), (.86, .136), (1, .049)], 12, rough=.098)
        for i in range(16):
            u, v = cos(i*tau/16), sin(i*tau/16)
            taper((x+.22*u, .077, z+.22*v), (x+.053*u, h, z+.053*v), .032, .011, pick(thatch), 4)
    m.rod((-.074, 0, .585), (-.205, .883, .577), .027, m.wood)
    m.box(-.205, .85, .58, .227, .066, .053, m.iron)
    for j in (-1, 0, 1):
        taper((-.205+j*.089, .89, .58), (-.246+j*.097, 1.161, .59), .022, .004, steel, 5)


def halfling():
    """Sod-roofed mound, green round door, vegetable beds and a clay chimney."""
    terrace(flint)
    m.strip((0, 0, -.176), (-.097, 1.216, -.232), "667341",
            [(0, .821), (.58, .864), (.82, .682), (1, .324)], 13, rough=.039, aspect=.717)
    m.box(.152, 0, .315, 1.191, .93, .343, "c4a471", .016)
    m.wall(-.541, .486, 1.183, 3)
    village.flue(-.334, -.342, 1.667, "955642")
    for x, y, r in ((.415, .591, .329), (-.216, .636, .143)):
        m.rod((x, y, .48), (x, y, .548), r, shadow, 18)
        for s in (-1, 1):
            m.arch(x, y, .561, r, 11, m.limestone, .066)
            for j in range(10):
                a, b = j*tau/20, (j+1)*tau/20
                m.beam((x+r*cos(a), y-r*sin(a), .561), (x+r*cos(b), y-r*sin(b), .561), .066, m.post)
            break
    for j in range(-4, 5):
        half = (.287**2-(.061*j)**2)**.5
        m.box(.415+.061*j, .591-half, .559, .059, 2*half, .041, "43684c")
    m.rod((.418, .577, .579), (.418, .577, .619), .052, m.brass)
    village.lamp(-.216, .544, .57, .181, .183)
    for i in range(7):
        grove.tuft(-.581+i*.197, .908, .331, .206, grove.oak)
        grove.tuft(-.377+.121*i, 1.186, -.207, .273, grove.oak)
    for i in range(5):
        x = -.724+i*.156
        grove.tuft(x, .087, .729, .169)
        m.stone(x, .139, .779, .077, .144, "d87324")
    m.box(-.384, 0, .877, .913, .16, .049, m.timber)


def bandit():
    """Toll barricade and a crooked lookout with a blood-red pennon."""
    terrace(flint)
    village.hall(.208, -.386, 1.102, .752, .716, .407, village.crow)
    village.door(.37, .087, .257, .439, pave=False)
    stockade(-.757, .72, 7, .743, .131)
    stockade(.757, .249, 5, .61, 0, .128)
    for x in (-.726, -.196):
        for z in (-.447, .173):
            m.box(x, .002, z, .095, 1.43, .092, m.post)
            m.beam((x, .17, z), (-.921-x, .912, z), .073, m.timber)
    for j in range(8):
        x = -.813+j*.099
        m.box(x, .922, -.142, .095, .071, .856, m.timber)
        m.box(x, .963, .226, .092, rand(.282, .394), .054, pick((m.bark, m.wood)))
    m.roof(-.447, -.147, .864, .872, 1.416, .328, village.crow)
    m.rod((-.464, 1.527, -.168), (-.464, 2.118, -.168), .028, m.oak)
    for i in range(6):
        x, z = -.468+i*.103, -.168+.06*sin(i*1.72)
        a, b = (x, 1.817+.034*i, z), (x, 2.099-.012*i, z)
        if i:
            m.face([u, a, b, v], "b43b2c")
            m.face([v, b, a, u], "803126")
        u, v = a, b
    m.barrel(-.412, .45, .174, 0)
    m.wheel(-.394, .243, .821, .225, n=12)


def gnoll():
    """A spotted hide canopy with a lash-bound bone rack and a hanging spiked flail."""
    terrace(sandstone)
    town.lodge(town.stronghold, -.167, -.222, .482, .792, .787)
    stockade(-.719, .732, 6, .542, .127)
    stockade(-.742, .147, 5, .737, 0, .117)
    for x in (.094, .746):
        m.rod((x, .021, .424), (x, 1.179, .349), .073, m.post)
        for y in (.279, .799, .924):
            drum(x, .42-.061*y, y, .051, .083, m.oak, 6)
        taper((x, 1.088, .342), (x+.111, 1.467, .33), .108, .011, bone)
    m.beam((-.054, .87, .421), (.883, .858, .349), .107, m.bark)
    for j in range(6):
        x = .214+j*.083
        taper((x, .89, .443), (x, rand(.593, .806), .476), .049, .004, bone)
    m.rod((-.584, .085, .472), (-.507, 1.784, .424), .054, m.bark)
    m.beam((-.696, 1.512, .427), (-.102, 1.538, .426), .071, m.timber)
    for j in range(5):
        m.box(-.199, 1.106+.083*j, .429, .051 if j%2 else .092, .101, .089 if j%2 else .048, m.iron)
    m.stone(-.198, .852, .424, .178, .314, m.iron)
    for j in range(9):
        a = j*tau/9
        taper((-.198, .992, .427), (-.198+.249*cos(a), .992+.244*sin(a), .5), .082, .004, steel)
    for i in range(15):
        a = tau*i/15
        x, z = -.166+.407*cos(a), -.222+.407*sin(a)
        m.stone(x, .808, z, .062, .086, m.bark)


def troll():
    """A timber toll bridge spans a boulder ravine. The den is under the arch."""
    terrace(flint, True)
    for s in (-1, 1):
        cairn(s*.939, -.457, 1.861 if s < 0 else 1.593, .393, flint)
        cairn(s*.927, .335, .826, .411, flint)
        grove.tuft(s*.92, .49, .574, .323)
        for j in range(4):
            m.box(s*.637, .173*j, -.242, .326, .179, 1.077, pick(flint), .044)
    m.box(0, 0, -.348, 1.388, .62, .938, shadow)
    m.rod((0, .617, -.799), (0, .617, .122), .566, shadow, 17)
    for z in (.178, .073, -.561):
        m.arch(0, .549, z, .602, 13, chalk, .194)
    for i in range(17):
        x = (i-8)*.144
        m.box(x, 1.198-.193*x*x, -.191, .141, .132, 1.049, pick((m.wood, m.timber, m.post)), .025)
    for z in (.273, -.647):
        for i in range(7):
            x = (i-3)*.361
            y = 1.676-.193*x*x
            drum(x, z, y-.513, .581, .055, m.post, 6)
            if i:
                m.beam(prev, (x, y, z), .069, m.timber)
            prev = (x, y, z)
    for x in (-.697, .697):
        grove.ivy(x, 1.089, .327, .63)
    m.barrel(-.657, .618, .146, 0)


def mammoth():
    """A fur tent on the tundra, approached through a pair of curving mammoth tusks."""
    terrace(flint, True)
    town.lodge(town.stronghold, 0, -.156, .651, .912, .753)
    for s in (-1, 1):
        cairn(s*.987, -.416, .892, .382, flint)
        stockade(.658*s, .403, 5, .613, .116*s, -.042)
        grove.limb([(1.049*s, .018, .129, .188), (.967*s, .424, .339, .162),
                    (.882*s, .793, .531, .139), (.704*s, 1.029, .629, .116),
                    (.436*s, 1.166, .673, .074), (.061*s, 1.472, .62, .011)], bone, 10)
        for j in range(4):
            x = s*(.749+.132*j)
            m.strip((x, 0, .59), (x, .499, .55), pick((m.bark, m.wood, m.timber)),
                    [(0, .085), (.8, .099), (1, .038)], 6)
        m.barrel(.601*s, .643, .142, 0)
    for i in range(17):
        a = tau*i/17
        if sin(a) < .837:
            m.rod((.84*cos(a), 0, -.136+.751*sin(a)), (.126*cos(a), 1.76, -.149+.101*sin(a)), .034, m.timber, 5)
    village.door(0, .512, .326, .552, pave=False)


def thane():
    """Blue slate mead hall. Crossed rafters, two great steel axes and shield bosses."""
    terrace(chalk, True)
    village.hall(0, -.247, 2.164, 1.076, 1.029, .693, village.indigo, bays=5)
    village.door(0, .377, .273, .593, pave=False)
    for s in (-1, 1):
        x = .917*s
        m.beam((x, .084, .572), (x, 1.863, .468), .107, m.post)
        m.beam((x, 1.142, .471), (.487*s, 1.807, .063), .087, m.timber)
        with finish("Alloy"):
            for d in (-1, 1):
                m.beam((x, 1.567, .487), (x+.219*d, 1.603, .487), .181, m.iron, .67)
                m.beam((x+.203*d, 1.393, .487), (x+.243*d, 1.862, .487), .116, steel)
            for j in range(3):
                m.rod((x, .481, .567), (x, .481, .671+j*.022), .266-j*.065,
                      (steel, "365f95", m.brass)[j], 12)
        for y in (.98, 1.4, 1.697):
            drum(x, .573-.059*y, y, .048, .094, m.brass, 8)
    m.roof(0, .478, 1.061, .663, .993, .356, village.indigo, lean=True)


def specter():
    """Ruined belfry and processional gate, punctuated with floating witch lights."""
    terrace(basalt)
    village.turret(-.273, -.287, .421, 1.163, plum, .979, tint="615969")
    for s in (-1, 1):
        x = .391+s*.291
        pier(x, .4, .991, basalt, .099, chalk[0])
        m.beam((x, .949, .409), (.394, 1.419, .409), .099, chalk[1])
        m.beam((x, .893, .409), (.394, 1.31, .409), .057, basalt[0])
        m.beam((x, .879, .383), (x, .877, -.369), .102, basalt[1])
        taper((x, .987, .406), (x, 1.297, .399), .103, .007, basalt[2])
    m.box(.419, 0, -.381, .716, 1.146, .674, basalt[2])
    lancet(.434, .191, -.043, .463, .901, ice)
    m.rod((.392, 1.314, .424), (.392, .968, .424), .022, m.iron)
    gem(.392, .907, .424, .114, ice)
    for i in range(4):
        x, z = -.709+.207*i, .698-.13*(i%2)
        m.box(x, 0, z, .164, .137, .204, pick(chalk))
        m.box(x, .11, z, .131, .363, .116, pick(basalt), .021)
        m.rod((x, .462, z-.066), (x, .462, z+.067), .074, pick(chalk))
        lantern(x, .539, z, .057, ice)


def mummy():
    """Terraced sandstone mastaba with a lapis-and-gold winged disc and funerary pillars."""
    terrace(sandstone)
    for j in range(7):
        w = 1.71-.146*j
        z = -.168-.021*j
        step(0, z, .194*j, w, 1.291-.116*j, .198, pick(sandstone))
        m.box(0, .194*j+.121, z, w+.04, .044, 1.32-.116*j, "ebc189")
    m.box(.389, .08, .356, .679, .994, .365, sandstone[0])
    m.box(.389, .254, .548, .369, .67, .064, shadow)
    for s in (-1, 1):
        column(.39+.242*s, .578, .114, 1.03, .069, sandstone[1])
    for j in range(3):
        step(.391, .482, 1.018+.056*j, .743+.072*j, .431+.043*j, .071,
             (m.brass, "235376", sandstone[1])[j])
    for x, z, h in ((-.649, .456, 1.713), (-.209, .569, 1.29)):
        m.strip((x, 0, z), (x, h, z), sandstone[2], [(0, .196), (.88, .127), (1, .009)], 4, tau/8)
        for j in range(6):
            m.box(x, .214+j*.201, z+.14-.009*j, .081, .091, .037, m.brass if j%2 else "265879")
    for s in (-1, 1):
        for i in range(6):
            x = (.081+i*.071)*s
            m.beam((x, 1.567+.024*i, -.224), (x+.074*s, 1.346+.055*i, -.217),
                   .071, m.brass if i%2 else "2c7180")
    m.rod((0, 1.524, -.312), (0, 1.524, -.119), .172, m.brass, 16)
    m.rod((0, 1.524, -.12), (0, 1.524, -.103), .12, "ae4734", 14)


def lich_dragon():
    """A giant rib vault with twin horned skulls and a suspended phylactery."""
    terrace(basalt, True)
    portal(basalt, .386, .581, .24, ironwork=True)
    m.box(0, 0, -.272, 1.127, 1.058, .946, basalt[2])
    gem(0, 1.427, .341, .198, ice, 1.9)
    m.rod((0, 1.677, .341), (0, 1.949, .341), .023, m.iron)
    for s in (-1, 1):
        x = .939*s
        town.tower(town.necropolis, x, -.162, .311, 1.247)
        for i in range(5):
            z = -.629+.274*i
            h = 1.742+.214*sin(i*.682)
            grove.limb([(.826*s, 0, z, .128), (.77*s, .896, z, .086), (.573*s, h-.411, z, .074),
                        (.276*s, h-.095, z, .067), (0, h, z, .059)], "c7bda0", 7)
        m.stone(x, 1.166, -.182, .324, .537, bone)
        m.box(x, 1.224, .188, .344, .293, .629, "b8ae98", .059)
        for d in (-1, 1):
            u = x+d*.159
            taper((u, 1.523, -.19), (u+d*.133, 2.187, -.449), .123, .004, bone, 8)
            m.rod((u, 1.474, -.082), (u, 1.474, .117), .119, shadow)
            gem(u, 1.473, .12, .06, ice, .91)
            for j in range(4):
                taper((u, 1.249, .165+j*.089), (u, 1.071+.073*(j%2), .186+j*.089), .045, .004, bone)
        votive(x, .611, 0, .642, .109, ice)
    m.rod((0, 1.783, -.618), (0, 1.924, .457), .103, m.iron)


def furnace(x, z, r, h):
    """Banded kiln with a hot throat, glowing vents and projecting black teeth."""
    town.tower(town.inferno, x, z, r, h*.706)
    town.canopy(town.inferno, x, z, h*.706, r*1.203, h*.294)
    for j in range(8):
        a = tau*j/8
        u, v = r*cos(a), r*sin(a)
        taper((x+.934*u, h-.116, z+.934*v), (x+1.23*u, h+.151, z+1.23*v), .182*r, .005, m.iron)
        lantern(x+.571*u, h+.009, z+.571*v, r*.29, fire)
    lantern(x, h, z, r*.616, "ffbb4a")


def gog():
    """A smoking foundry of horned kilns. The barred hatch glows below the main chimney."""
    terrace(basalt)
    furnace(-.36, -.348, .403, 1.547)
    furnace(.487, -.444, .276, 1.193)
    furnace(-.5, .421, .237, .829)
    m.box(.341, 0, .051, .819, .919, .729, basalt[2])
    for j in range(4):
        m.box(.335, .192*j+.183, .081, .913, .067, .787, m.iron)
    with finish("Glow"):
        m.box(.349, .226, .487, .54, .539, .068, "d74a1d")
    for j in range(6):
        m.box(.119+j*.092, .21, .53, .042, .571, .067, m.iron)
    for s in (-1, 1):
        x = .345+s*.326
        pier(x, .542, .89, basalt, .079)
        grove.limb([(x, .839, .546, .093), (x+s*.094, 1.086, .462, .078),
                    (x+s*.069, 1.216, .341, .05), (x, 1.32, .196, .005)], "b4683e")
    m.arch(.347, .748, .515, .311, 9, basalt, .124)


def breeder():
    """An obsidian brood chamber. A split carapace cradles a cluster of vermilion eggs."""
    terrace(basalt, True)
    m.strip((0, 0, -.226), (0, 1.916, -.293), "6a2234",
            [(0, .721), (.32, .788), (.697, .624), (.918, .383), (1, .114)], 11, rough=.042, aspect=.759)
    portal(basalt, .369, .599, .423)
    for s in (-1, 1):
        for j in range(5):
            z, h = -.56+.229*j, 2.249-.299*j
            grove.limb([(s*.794, 0, z, .19), (s*.767, .441*h, z-.026, .139),
                        (s*.607, .811*h, z+.051, .104), (s*.273, h, z+.169, .009)], pick(basalt), 8)
        for i in range(6):
            x = (.968+.146*cos(i*2.83))*s
            z, h = -.577+.235*i, rand(.592, 1.053)
            m.strip((x, .024, z), (x, h, z+.11), "bf3f34",
                    [(0, .113), (.44, .208), (.774, .159), (1, .037)], 8, rough=.081)
            gem(x, h*.612, z+.243, .048, "ff9f3c", 2.43)
            for d in (-1, 1):
                taper((x+.104*d, 0, z+.143), (x+.204*d, h*.611, z+.201), .099, .004, basalt[1])
    for i in range(3):
        gem(0, 1.123+i*.23, .327-i*.104, .104-i*.017, fire, 1.07)


def efreet():
    """Verdigris dome, twin braziers and the torn links of the fire spirit's shackles."""
    terrace(sandstone, True)
    palace = town.academy._replace(wall="996044", roof="307978", trim="daa356", light=fire)
    town.turret(palace, 0, -.104, .558, 1.317, .828)
    portal(sandstone, .368, .604, .448)
    for s in (-1, 1):
        x = .956*s
        town.turret(palace, x, -.436, .266, 1.419, .539)
        pier(x, .443, .682, sandstone, .168)
        taper((x, .68, .443), (x, .891, .443), .142, .313, m.brass, 10)
        for j in range(6):
            a = tau*j/6
            lantern(x+.13*cos(a), .876, .443+.13*sin(a), .097, fire)
        lantern(x, .87, .443, .193, "ffca4f")
        column(.446*s, .557, .076, 1.088, .081, sandstone[1])
        m.beam((x, .658, .369), (x, .867, -.374), .15, sandstone[0])
        for i in range(4):
            u, y = (.446+.094*i)*s, 1.073-.082*i
            with finish("Alloy"):
                m.rod((u-.078, y+.037, .572), (u+.078, y-.037, .572), .049, m.brass, 6)
    gem(0, 1.117, .533, .087, ice)


# At 9° the casting house fits 2.54 × 1.63 m, 2.12 m high (~170 × 165 px).
# Target 5,000–6,400 travel triangles at 2 px². Keep the 12k site limit.
def _golem_cradle(x):
    """The heavier plated side hangs lower. Only the bare frame has been fitted on the left."""
    from site_ironwork import panel, stud
    from town_dawn_detail import chain

    # Roll the casting and its yoke as one piece about the hoist. The falls hang plumb.
    incline = panel(0, 0, .092, .73)
    lean = .238

    def at(u, v, d):
        _, h, z = incline(u, v, d)
        return x+u*cos(lean)+h*sin(lean), 1.005+h*cos(lean)-u*sin(lean), z

    gold, lip, aged, core = "c08330", "eab357", "855023", "352c2c"

    def shell(bottom, top, profile, tint, u=0, d=0, depth=.8, n=10):
        m.strip(at(u, bottom, d), at(u, top, d), tint, profile, n, aspect=depth)

    def casting(centre, edge, colour, thickness):
        # The mould leaves an uneven seam of untrimmed metal around each casting.
        u, v, d = centre
        inside = at(u, v, d-thickness)
        for i, point in enumerate(edge):
            a, b = edge[i-1], point
            back = [at(u, v, d-thickness) for u, v, d in (a, b)]
            m.face([at(*centre), at(*a), at(*b)], colour, rand(.77, 1.14))
            m.face([*back, at(*b), at(*a)], pick((aged, core, aged)))
            m.face([inside, back[1], back[0]], core)

    with finish("Alloy"):
        for s in (-1, 1):
            u = s*.423
            m.beam(at(.49*s, -.254, -.17), at(.49*s, .224, -.17), .081, m.iron)
            m.beam(at(.49*s, .171, -.17), at(.254*s, .385, -.17), .078, m.iron)
            m.beam(at(.25*s, -.484, -.181), at(.25*s, .411, -.181), .087, "363138")
            # The shackle passes through the exposed ends of the yoke.
            chain(x+u, 1.928, -.181, .963+s*.106, 5)
            m.rod(at(u, .196, -.238), at(u, .196, .059), .087, m.iron)
        for v in (-.356, .162):
            m.beam(at(-.517, v, -.181), at(.517, v, -.181), .098, m.iron)

        # The sternum and the three ribs on the left are still bare wrought iron.
        shell(-.454, .29, [(0, .106), (.55, .141), (.841, .319), (1, .185)], core, d=-.042)
        shell(-.466, -.352, [(0, .194), (.75, .229), (1, .203)], "645347")
        for i in range(3):
            y, w = -.283+i*.132, .221+i*.049
            m.beam(at(-w, y+.108, -.054), at(-w, y+.059, .132), .058, aged)
            m.beam(at(-w, y+.059, .132), at(-.034, y, .207), .061, "887468")
            m.beam(at(.091, y, .143), at(.208, y+.043, -.029), .046, m.iron)
        m.beam(at(-.022, -.375, .146), at(-.022, .194, .273), .074, "5b4b42")
        # A scalloped tear in the plate leaves the lower ribs and clamps showing.
        casting((.117, .057, .294), [
            (.052, -.303, .174), (.102, -.234, .167), (.119, -.261, .162),
            (.189, -.203, .141), (.196, -.225, .128), (.279, -.123, .071),
            (.377, .143, .075), (.273, .246, .119), (.048, .284, .166),
            (-.106, .206, .251), (-.087, .108, .274), (-.101, .081, .274),
            (.016, -.058, .244), (.002, -.107, .24)], gold, .061)
        casting((-.175, .155, .239), [
            (-.337, .059, .114), (-.23, .046, .211), (-.203, .089, .225),
            (-.182, .065, .237), (-.105, .13, .256), (-.071, .251, .195),
            (-.263, .224, .137), (-.354, .18, .066)], aged, .059)
        for s in (-1, 1):
            m.beam(at(.271*s, -.368, -.194), at(.223*s, -.348, .124), .087, m.iron)
            m.beam(at(.223*s, -.348, .124), at(.127*s, -.334, .179), .082, "736660")
            stud(at, .162*s, -.342, .19, .035, core)
            shell(-.122, .202, [(0, .071), (.73, .132), (1, .088)], core, .434*s)

        # An unfinished shoulder socket with a transverse pin. The opposite arm
        # has one cast sleeve and a ragged sprue where the hand will be keyed in.
        m.rod(at(-.443, .061, -.161), at(-.443, .061, .138), .147, "645550", 9)
        m.rod(at(-.443, .061, .127), at(-.443, .061, .153), .109, core)
        stud(at, -.443, .061, .143, .067, aged)
        for u in (-.488, -.398):
            m.beam(at(u, .025, -.011), at(u-.027, -.203, .045), .058, m.iron)
        m.rod(at(-.471, -.194, -.043), at(-.471, -.194, .114), .071, "99795f")
        shell(-.017, .281, [(0, .167), (.6, .184), (.84, .135), (1, .071)], gold, .432)
        shell(-.046, .023, [(0, .177), (.47, .195), (1, .168)], aged, .432)
        for i in range(3):
            stud(at, .432+.078*(i-1), .066, .137-.015*abs(i-1), .026, aged)
        m.strip(at(.49, -.41, .147), at(.436, -.09, -.004), "ab6a2a",
                [(0, .105), (.72, .154), (.918, .147), (1, .089)], 8, rough=.096)
        for i in range(3):
            u = .484+.054*(i-1)
            m.beam(at(u, -.37, .121), at(u+.015, -.465-.049*(i%2), .171), .052, "6d4830")

        # A small royal-blue enamel star set into the raised breastplate.
        m.rod(at(.039, .1, .211), at(.039, .1, .293), .094, lip, 8)
        for i in range(8):
            a = tau*i/8
            r = .085 if i%2 == 0 else .058
            taper(at(.039, .1, .301), at(.039+r*cos(a), .1+r*sin(a), .301), .031, .004, "17396d", 4)

        # Two heavy pieces of beaten gold close over the iron core. Their deep
        # bevels frame a single thin vein of blue under the brow.
        shell(.218, .29, [(0, .208), (.68, .253), (1, .196)], "6e4625")
        shell(.237, .715, [(0, .118), (.49, .186), (.894, .169), (1, .111)], "241e1d", d=.104, depth=1)
        casting((0, .381, .339), [
            (-.093, .262, .246), (.085, .258, .253), (.168, .328, .206),
            (.199, .473, .203), (.105, .46, .299), (0, .456, .337),
            (-.105, .46, .299), (-.196, .475, .199), (-.168, .314, .209)], gold, .082)
        casting((-.026, .586, .33), [
            (-.206, .492, .194), (-.131, .515, .299), (0, .521, .349),
            (.125, .515, .297), (.207, .493, .202), (.174, .655, .164),
            (.074, .716, .209), (-.087, .705, .224), (-.17, .649, .167)], "b6772d", .101)
        for s in (-1, 1):
            m.beam(at(.196*s, .359, .161), at(.18*s, .625, .128), .063, "70432a")
            stud(at, .13*s, .375, .235, .029, aged)
            stud(at, .128*s, .61, .24, .026, aged)
            stud(at, .061*s, .657, .25, .02, lip)

        def slit(i, v):
            angle = (i-4.5)*.167
            return at(.194*sin(angle), v, .104+.194*cos(angle))

        with finish("Glow"):
            for j in range(9):
                m.face([slit(j, .479), slit(j+1, .479), slit(j+1, .496), slit(j, .496)], "52b7dc")


def _casting_gantry(x, granite):
    """Stone abutment and a single piston lift a braced oak headstock."""
    # The heavy post leans on a deep plinth. The rolling beam sits behind the mask.
    for s in (-1, 1):
        u = x+.714*s
        for j in range(4 if s < 0 else 2):
            step(u, -.338, j*.217, .377-.025*j, .938-.066*j, .215, pick(granite))
        if s < 0:
            for z in (-.526, -.118):
                m.box(u, .849, z, .149, 1.203, .163, m.bark)
                m.beam((u, .918, z), (u, 1.73, -.644-z), .09, m.timber)
                for y in (.895, 1.716):
                    m.box(u, y, z, .177, .088, .201, m.iron)
        else:
            with finish("Alloy"):
                m.strip((u, .421, -.313), (u, 1.41, -.313), "405c62",
                        [(0, .189), (.14, .171), (.87, .147), (1, .163)], 10)
                for y in (.472, .848, 1.278):
                    drum(u, -.313, y, .087, .186, "473f3c")
                drum(u, -.313, 1.343, .531, .103, steel)
                drum(u, -.313, 1.721, .147, .174, "624b3e")
        m.beam((u, 1.536, -.322), (u-s*.377, 1.944, -.322), .133, m.post)
        m.box(u, 1.836, -.323, .195, .137, .711, m.post)
    for z in (-.439, -.178):
        m.box(x, 1.921, z, 1.764, .161, .141, m.bark)
        m.box(x, 2.075, z, 1.792, .039, .179, "578881")
    for s in (-1, 1):
        u = x+s*.423
        m.box(u, 1.883, -.302, .13, .251, .461, m.iron)
        m.rod((u, 1.994, -.578), (u, 1.994, -.011), .061, "735444", 8)
        m.rod((u, 1.994, -.077), (u, 1.994, .025), .111, "948274", 10)
        m.rod((u, 1.994, .023), (u, 1.994, .054), .054, steel, 6)


def _casting_furnace(x, granite):
    """A soot-streaked flue and black crucible on trunnions. Cool slag breaks up the metal."""
    z = -.436
    for j in range(5):
        step(x, z, .19*j, .721-.034*j, .694-.022*j, .19, pick(granite))
    m.strip((x, .906, z), (x, 1.846, z), "485564",
            [(0, .337), (.31, .224), (.834, .172), (1, .217)], 8, tau/16)
    with finish("Alloy"):
        for y, r in ((.886, .38), (1.147, .269), (1.652, .211), (1.794, .238)):
            drum(x, z, y, .078, r, "497970" if y < 1.5 else "393338", 8)
        drum(x, z, 1.862, .014, .174, "17171b", 8)
        for j in range(7):
            a = tau*j/7
            taper((x+.132*cos(a), .95, z+.132*sin(a)), (x+.336*cos(a), .943, z+.336*sin(a)),
                  .141, .047, "457472", 5)
    # The lower arch carries a band of clinker that darkens up the flue.
    for j in range(4):
        m.box(x, .12+j*.146, .203, .689, .148, .761, "4c4a4b", .021)
    m.box(x, 0, .598, .369, .404, .087, shadow)
    m.arch(x, .271, .592, .219, 9, basalt, .121)
    with finish("Glow"):
        for i in range(-2, 3):
            m.box(x+i*.059, .099, .641, .027, .208-.039*abs(i), .014, "b64f1c")
    for i in range(9):
        m.rubble(x+rand(-.139, .139), .045, .667, rand(.044, .079), rand(.073, .16), "313039")
    for s in (-1, 1):
        m.box(x+s*.36, .053, .268, .127, .821, .304, pick(granite), .024)
        m.box(x+s*.36, .799, .268, .146, .124, .333, m.iron)
    with finish("Alloy"):
        m.rod((x-.458, .866, .263), (x+.458, .866, .263), .073, m.iron, 8)
        m.strip((x, .581, .263), (x, 1.081, .263), "2c272b",
                [(0, .196), (.47, .302), (.884, .336), (.91, .363), (1, .364),
                 (1, .304), (.81, .276)], 12)
        with finish("Glow"):
            drum(x, .263, .987, .017, .274, "c35315", 12)
        # Raking has broken the crust into rafts, leaving a channel of hot metal.
        for u, v, r in ((-.166, -.111, .126), (-.047, -.169, .129), (-.142, .016, .118),
                        (-.187, .154, .083), (.021, -.034, .084), (.182, -.088, .106),
                        (.162, .064, .116), (.066, .165, .123), (-.063, .183, .062),
                        (-.022, .079, .044), (.115, -.219, .048)):
            m.rubble(x+u, .988, .263+v, r, rand(.044, .093),
                     pick(("372729", "63342b", "8f3919", "502421")), 1.07)


def golden_golem():
    """Open casting house. The shell hangs to the west of the tilting crucible."""
    from town_academy import granite
    from site_ironwork import panel, plate

    # Recessed casting floor. Rutted treads widen towards the map's interaction cell.
    m.box(0, 0, -.177, 2.41, .128, 1.207, "3c414a")
    for i in range(4):
        z, h = .217+.159*i, .224-.051*i
        w = .331+.031*i
        for s in (-1, 1):
            m.box(s*w/2, 0, z, w-.006, h, .159, pick(granite), .019)
            m.box(s*(w+.063), 0, z, .121, h+.099, .17, "58626a", .024)
            m.box(s*.229, h-.003, z, .046, .016, .158, m.iron)
    for i in range(6):
        m.box(-.471, .113, -.672+.137*i, 1.33, .061, .128, pick((m.bark, m.post)))
    for i in range(12):
        m.rubble(rand(.48, 1.177), 0, rand(.631, .766), rand(.051, .098), rand(.066, .144), pick(basalt))
    _casting_gantry(-.349, granite)
    _golem_cradle(-.349)
    _casting_furnace(.844, granite)

    # Hinged mould opened towards the camera. The matching empty wrist impression
    # sits beside the dulling sprue of the newly poured gauntlet.
    for i in range(2):
        x = -.996+i*.309
        m.box(x, 0, .496, .294, .263, .619, "514741", .047)
        at = panel(x, .279, .503, 1.431)
        plate(at, [(-.146, -.323), (.146, -.323), (.146, .323), (-.146, .323)], -.084, .023, "807066", .93)
        pattern = [(-.082, -.211), (.082, -.211), (.119, .151), (.091, .218), (-.091, .218), (-.119, .151)]
        plate(at, pattern, .024, .053, shadow)
        if i:
            with finish("Alloy"):
                plate(at, pattern, .053, .099, "c88031", .78)
                for v in (-.181, .127):
                    m.beam(at(-.099, v, .113), at(.099, v, .113), .042, "dda458")
    for z in (.229, .739):
        m.rod((-.842, .296, z-.073), (-.842, .296, z+.073), .034, m.iron, 6)


MODELS = {"dwelling.neutral."+build.__name__.replace("_", "-"): build for build in (
    wolf, bandit, troll, specter, mummy, lich_dragon, thane, mammoth, gog, jungle_horror,
    peasant, gnoll, halfling, breeder, efreet, golden_golem,
)}
