"""Academy recruitment courts. +Z faces the road, copper and slate above granite.

At 15 m, 2560 × 1440, fit about 1.65 × 1.65 m (110 × 125 px, four cells)
or 2.45 × 1.65 m (155 × 140 px, six cells). Target 6,400 travel triangles.
Cap 12,000 or the lower fitted limit. Keep the 2 px² check. Planning ranges
36,000–48,000 and 54,000–76,500 respectively.
"""
from math import cos, sin, tau

from dwelling_parts import fit
from site_architecture import academy, drum, lantern, orbit, taper, turret
from site_art import finish, m, pick, rand
from town_academy import blue, bronze, granite, marble, snow
from town_dawn_quarters import dwelling_shell


def hall(key, width, height, front, x=0):
    fit(lambda: dwelling_shell(key), width, height, -.917, front, x)


def rubble(x, z, count, span):
    """Split stone fragments at the end of a wall."""
    for i in range(count):
        size = rand(.044, .093)
        m.rubble(x+rand(-span, span), 0, z+rand(-.062, .062), size, size*rand(.66, 1.44), pick(granite))


def stairs(x, start, width, rise, count):
    """Cut steps with staggered joints, bronze nosings and sloping marble curbs."""
    tread = (.836-start)/count
    for i in range(count):
        h = rise*(1-i/count)
        z = start+(i+.5)*tread
        joint = rand(-.19, .19)*width
        for s in (-1, 1):
            edge = s*width*.5
            m.box(x+(edge+joint)/2, 0, z, abs(edge-joint)-.003, h, tread, pick(granite), .023)
            m.box(x+edge+s*.065, 0, z, .13, h+.062, tread+.008, pick(granite))
        if i%2 == 0:
            m.box(x, h-.026, z+.5*tread, width, .022, .017, bronze)
    for s in (-1, 1):
        u = x+s*(.5*width+.066)
        m.beam((u, rise+.093, start), (u, .107, .819), .132, marble, .61)


def plinth(x, z, width, height):
    m.box(x, 0, z, width, height, width, granite[0], .032)
    m.box(x, .054, z, width*1.14, .079, width*1.14, granite[2])
    m.box(x, height-.073, z, width*1.1, .075, width*1.1, marble)
    m.box(x, height, z, width*.92, .033, width*.92, bronze)


def gremlin():
    hall("gremlin", 1.37, 1.91, .369, .205)
    # A clockmaker's extension. The low roof leaves the toothed wheels visible.
    m.box(-.621, 0, -.289, .446, .553, .928, m.bark)
    m.roof(-.629, -.28, .563, 1.135, .548, .337, m.slate, lean=True)
    m.table(-.503, .483, .676, .327, .281)
    with finish("Alloy"):
        m.wheel(-.66, .441, .506, .134, n=10, spokes=5)
        for i in range(3):
            drum(-.378+i*.081, .454, .312, .094, .036, bronze, 6)
            drum(-.378+i*.081, .454, .404, .068, .02, m.iron, 6)
    # A timber landing carried on stone pads.
    for side in (-1, 1):
        u = .255+side*.328
        m.box(u, .002, .531, .09, .169, .646, granite[2])
        m.box(u, .121, .633, .079, .303, .079, m.post)
        m.beam((u, .394, .631), (u, .479, .208), .068, m.wood)
    for i in range(5):
        m.box(.255, .011, .308+i*.122, .671, .139-.022*i, .117, pick((m.plank, m.timber)))
    rubble(-.467, .759, 9, .303)


def dwarf():
    hall("dwarf", 1.75, 1.816, .66)
    # Six lengths of stock beside the furnace, with the anvil kept clear.
    for layer in range(3):
        for j in range(3-layer):
            x = -.664+.109*j+.055*layer
            m.box(x, .064+.092*layer, .594, .104, .089, .563, pick((m.iron, "716255", "625e58")), .047)
    for z in (.416, .748):
        m.box(-.552, .008, z, .473, .074, .089, m.post)
    m.crate(.661, .58, .382, .421, "ore", y=.006)
    # The long forging tongs and a cross-peen hammer on their own block.
    drum(.334, .667, 0, .221, .138, m.post, 8)
    drum(.334, .667, .165, .042, .146, m.iron, 8)
    m.rod((.27, .244, .785), (.423, .245, .476), .027, m.wood, 6)
    m.beam((.333, .249, .469), (.519, .25, .563), .082, m.iron)
    for s in (-1, 1):
        m.rod((-.298+s*.037, .013, .763), (-.316-s*.027, .27, .209), .018, m.iron, 5)
    rubble(.042, .789, 11, .234)
    rubble(-.75, -.61, 8, .041)


def gargoyle():
    hall("gargoyle", 1.524, 2.194, .435, .067)
    stairs(.115, .301, .597, .147, 4)
    # A projecting rain spout drains the tower into the catch basin.
    plinth(-.571, .528, .463, .247)
    drum(-.571, .528, .279, .068, .226, granite[0], 8)
    drum(-.571, .528, .347, .018, .178, "335460", 8)
    m.beam((-.438, 1.394, -.126), (-.571, 1.274, .514), .141, granite[0])
    for s in (-1, 1):
        m.beam((-.438+s*.072, 1.482, -.126), (-.571+s*.072, 1.362, .514), .052, marble)
    for i in range(4):
        m.box(.697, i*.184, .188-.044*i, .229, .184, .337, pick(granite), .061)
    m.beam((.697, .764, .108), (.541, 1.026, -.104), .238, marble, .45)
    rubble(-.531, .768, 9, .241)
    rubble(.742, .479, 7, .054)


def iron_golem():
    hall("iron-golem", 1.804, 2.342, .429)
    # Rails meet the derrick. A wheeled bogie carries a second gauntlet.
    for i in range(5):
        m.box(.495, 0, .228+i*.144, .682, .054, .098, m.bark)
    for side in (-1, 1):
        x = .495+side*.217
        m.box(x, .05, .539, .046, .044, .72, m.iron)
        for z in (.425, .741):
            m.rod((x-.033, .173, z), (x+.033, .173, z), .088, m.iron, 10)
            m.rod((x, .173, z), (x+side*.048, .173, z), .039, bronze, 8)
    for j in range(5):
        m.box(.495, .202, .359+j*.107, .479, .079, .103, pick((m.plank, m.timber)))
    with finish("Alloy"):
        m.box(.495, .281, .502, .303, .118, .213, "8496ac")
        for j in range(4):
            x = .384+.074*j
            taper((x, .349, .591), (x, .329, .769), .042, .031, "a0adbf")
        m.box(.495, .37, .426, .365, .081, .103, bronze)
    rubble(-.41, .548, 16, .327)
    m.barrel(-.691, .36, .12, 0)
    m.crate(-.355, .63, .386, .359, "ore", y=.001)


def snow_maiden():
    hall("snow-maiden", 2.14, 2.267, .759)
    stairs(0, .554, .613, .256, 3)
    # The two broken ice shelves frame the radial crown.
    for s in (-1, 1):
        for j in range(7):
            x = s*(1.131-.048*abs(j-3))
            z = -.579+.204*j
            h = (.34+.836*(1-j/7))*rand(.57, 1.09)
            m.stone(x, 0, z, .194, .45*h, pick(granite), n=6)
            m.strip((x, h*.171, z), (x+s*.119, h, z+.046), pick(("5895b0", "7badc7", "99c6df")),
                    [(0, .139), (.69, .133), (1, .023)], 5)
            m.stone(x-s*.043, .3*h, z+.069, .132, .157, snow, n=5)
        rubble(s*.784, .716, 9, .211)


def sorcerer():
    hall("sorcerer", 1.498, 2.426, .473)
    stairs(0, .303, .618, .152, 5)
    # The smaller observation tower and the bronze sky dial share a low cloister.
    turret(academy, 1.001, -.326, .266, 1.062, .342)
    for side in (-1, 1):
        x = side*.853
        for j in range(3):
            m.box(x+.15*side*j, 0, -.127, .141, .574, .671, pick(granite))
        m.box(side, .547, -.116, .573, .116, .833, marble)
        rubble(side*.943, .778, 9, .264)
    plinth(-.963, .421, .471, .567)
    with finish("Alloy"):
        drum(-.963, .421, .588, .151, .099, bronze, 8)
        orbit(-.963, .926, .421, .247, .52, bronze, .026)
        orbit(-.963, .926, .421, .247, 1.94, bronze, .021)
        taper((-1.099, .636, .47), (-.807, 1.246, .37), .032, .023, m.iron)
    lantern(-.963, .868, .421, .07, academy.light)
    m.table(.937, .485, .604, .336, .311)
    for j in range(4):
        m.box(.819, .344+j*.046, .433, .201, .044, .191, pick((blue, m.bark, marble)), .071)
    for j in range(3):
        m.rod((1.016+.067*j, .377, .365), (1.016+.067*j, .377, .627), .032, "dccda6", 6)


def djinn():
    hall("djinn", 2.027, 1.688, .748)
    stairs(0, .507, .521, .279, 3)
    # Bronze lamps at the eastern and western gates of the open rotunda.
    for s in (-1, 1):
        x = s*1.067
        plinth(x, -.283, .489, .39)
        taper((x, .415, -.283), (x, .849, -.283), .188, .092, granite[0], 8)
        with finish("Alloy"):
            taper((x, .801, -.283), (x, .967, -.283), .103, .224, bronze, 10)
            drum(x, -.283, .945, .036, .233, m.brass)
        lantern(x, .967, -.283, .102, academy.light)
        for j in range(5):
            m.box(x-s*.057*j, 0, .134+j*.131, .226, .334-j*.049, .156, pick(granite), .062)
        m.beam((x, .359, .113), (x-s*.259, .145, .71), .163, marble, .48)
        rubble(x, .486, 13, .157)


def naga():
    hall("naga", 1.879, 1.917, .455)
    stairs(0, .187, .701, .144, 5)
    # Long shallow reflecting pools between the coiled columns and the road.
    for s in (-1, 1):
        x = s*.941
        m.box(x, .01, .577, .664, .123, .369, granite[0])
        m.box(x, .133, .577, .581, .026, .337, "306168")
        for t in (-1, 1):
            m.box(x+t*.303, .131, .577, .082, .098, .394, marble)
            m.box(x, .135, .577+t*.174, .587, .074, .064, marble)
        for j in range(6):
            m.box(x+rand(-.133, .133), .157, .454+j*.044, rand(.073, .213), .009, .014, "689494")
        for j in range(4):
            m.box(1.089*s, 0, -.573+j*.252, .278, .833-.136*j, .236, pick(granite), .044)
        m.beam((1.089*s, .87, -.671), (1.089*s, .381, .284), .267, academy.roof, .38)
        rubble(s*1.183, .157, 8, .063)


def colossus():
    hall("colossus", 2.55, 1.77, .477)
    stairs(0, .394, .894, .274, 4)
    # The unroofed temple has a bronze lightning conductor on the exposed beams.
    for s in (-1, 1):
        x = s*1.019
        plinth(x, .551, .479, .467)
        m.strip((x, .497, .551), (x, 1.064, .551), granite[0],
                [(0, .172), (.217, .132), (.791, .132), (1, .163)], 8)
        drum(x, .551, 1.066, .053, .188, marble, 8)
        taper((x, 1.098, .551), (x, 1.442, .551), .106, .016, bronze, 6)
        rubble(s*.827, .779, 6, .157)
    with finish("Alloy"):
        drum(0, -.221, 1.721, .106, .361, m.iron, 12)
        drum(0, -.221, 1.817, .044, .299, bronze, 12)
        for i in range(8):
            angle = tau*i/8
            taper((.239*sin(angle), 1.834, -.221+.239*cos(angle)),
                  (.541*sin(angle), 1.768, -.221+.541*cos(angle)), .054, .018, bronze, 5)
        for s in (-1, 1):
            taper((s*.193, 1.846, -.221), (s*.241, 2.073, -.221), .067, .038, bronze)
            taper((s*.241, 2.073, -.221), (s*.093, 2.189, -.221), .038, .017, bronze)
    lantern(0, 1.855, -.221, .158, academy.light)


MODELS = {
    "dwelling.academy.gremlin": gremlin,
    "dwelling.academy.dwarf": dwarf,
    "dwelling.academy.gargoyle": gargoyle,
    "dwelling.academy.iron-golem": iron_golem,
    "dwelling.academy.snow-maiden": snow_maiden,
    "dwelling.academy.sorcerer": sorcerer,
    "dwelling.academy.djinn": djinn,
    "dwelling.academy.naga": naga,
    "dwelling.academy.colossus": colossus,
}
