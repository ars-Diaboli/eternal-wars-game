"""Regional roadside inns, after the key paintings in docs/content/art/towns.

The architecture belongs to the region. A foaming tankard over a tapped tun
and a pair of cups on a roadside table identify the tavern from above.
"""
from math import cos, sin, tau

import site_towns as town
import site_village as village
from site_art import finish, m
from site_towns import canopy, drum, lancet, lantern, taper


def beer_garden(style):
    # A bronze sign on a timber gallows, clear of the doorway and any roof.
    m.box(1.34, 0, .478, .078, 1.382, .078, m.post)
    m.box(1.074, 1.278, .478, .718, .074, .076, m.oak)
    m.beam((1.34, .991, .478), (1.116, 1.302, .478), .058, m.wood)
    for y in (.16, 1.355):
        drum(1.34, .478, y, .064, .067, m.iron, 6)
    for x in (.801, .984):
        drum(x, .478, 1.057, .234, .013, m.iron, 5)
    drum(.89, .478, .793, .308, .143, m.brass)
    for y in (.813, 1.042):
        drum(.89, .478, y, .028, .15, m.iron)
    for i in range(3):
        m.stone(.814+.076*i, 1.058, .478, .087, .108, village.bone)
    def handle(i):
        return 1.008+.119*sin(i*tau/14), .942+.097*cos(i*tau/14), .478
    for i in range(7):
        m.rod(handle(i), handle(i+1), .024, m.brass, 6)

    # Dark hoops and a recessed barrel head, brass spigot on the road side.
    m.strip((.962, .354, .036), (.962, .354, .744), m.timber,
            [(0, .243), (.48, .316), (1, .251)], 14)
    for z, r in ((.058, .266), (.343, .327), (.68, .277)):
        m.rod((.962, .354, z), (.962, .354, z+.058), r, m.iron, 14)
    m.rod((.962, .354, .726), (.962, .354, .762), .207, m.oak, 14)
    m.rod((.962, .292, .73), (.962, .292, .866), .035, m.brass)
    drum(.962, .838, .231, .132, .022, m.brass, 6)
    for x in (.787, 1.14):
        m.box(x, 0, .39, .108, .18, .751, m.bark)

    m.table(-.96, .621, .738, .357)
    for x in (-1.215, -.737):
        m.barrel(x, .189, .15, 0)
    for x in (-1.157, -.866):
        drum(x, .623, .302, .126, .056, m.oak)
        drum(x, .623, .419, .031, .059, village.bone)
    drum(-1.315, .069, 0, .9, .039, m.post, 6)
    lantern(-1.315, .853, .069, .086, style.light)
    drum(-1.315, .069, 1.007, .038, .074, m.brass, 6)


def threshold(style, wood=False):
    """Framed door and lit transom, with the approach facing +Z."""
    trim = m.post if wood else style.trim
    if style == town.swamp:
        for i in range(8):
            m.box(0, 0, i*.12-.087, m.rand(.49, .61), .086-.006*i, .112, m.pick((m.oak, m.wood)))
    else:
        village.approach(0)
    m.box(0, 0, -.156, .438, .654, .043, town.shadow)
    for i in range(-2, 3):
        m.box(i*.075, .05, -.126, .069, .411, .029, m.pick((m.wood, m.post, m.bark)))
    for s in (-1, 1):
        m.box(s*.221, .028, -.135, .068, .622, .087, trim)
        for y in (.14, .384):
            m.box(s*.115, y, -.109, .161, .033, .022, m.iron)
        m.rod((s*.052, .26, -.113), (s*.052, .26, -.06), .023, m.brass)
    m.box(0, .622, -.135, .571, .074, .135, trim)
    for i in range(-1, 2):
        with finish("Glow"):
            m.box(i*.118, .492, -.132, .096, .095, .026, village.amber)
    beer_garden(style)


def haven():
    # A half-timbered coaching house with a thatched hall and slate sun gable.
    village.hall(0, -.502, 2.405, .594, .926, .583,
                 ("d9b670", "b88446", "bb985f", "be8b54"), bays=5)
    village.hall(0, -.416, .723, .464, 1.297, .32,
                 ("475779", "617490", "4f6281"), town.haven.wall, bays=1)
    village.flue(-.943, -.593, 1.892, m.brick[0])
    village.flue(-.69, -.564, 1.707, m.brick[1])
    m.rod((0, .954, -.202), (0, .954, -.094), .164, town.haven.roof, 12)
    m.rod((0, .954, -.102), (0, .954, -.06), .097, m.brass)
    for i in range(8):
        t = i*tau/8
        taper((.081*cos(t), .954+.081*sin(t), -.08),
              (.188*cos(t), .954+.188*sin(t), -.08), .036, .005, m.brass, 4)
    threshold(town.haven)


def sylvan():
    # Root braces clasp the porch. Two offset leaf roofs open around a split bole.
    style = town.sylvan
    town.hall(style, 0, -.481, 2.238, .579, .844, .305)
    for x, r, h, rise in ((-.698, .424, 1.17, .706), (.769, .361, .941, .582)):
        m.strip((x, 0, -.5), (x, h, -.5), m.wood,
                [(0, r), (.497, r*.635), (.91, r*.731), (1, r*.957)], 10)
        drum(x, -.5, h-.041, .06, r*.994, m.brass)
        canopy(style, x, -.5, h, r*1.1, rise)
    for s in (-1, 1):
        branch = [(s*.534, 0, -.136), (s*.416, .478, -.12),
                  (s*.314, .754, -.087), (0, 1.049, -.104)]
        for i in range(3):
            taper(branch[i], branch[i+1], .105-.023*i, .084-.022*i, m.oak)
        for dx in (.813, .973):
            lancet(s*dx, .321, -.191, .128, .33, style.light)
        taper((s*.912, .307, -.179), (s*1.271, 1.096, -.309), .094, .022, style.trim)
        lantern(s*1.17, .721, -.26, .084, style.light)
    threshold(style, wood=True)


def academy():
    # A copper observatory rises above the classical colonnade.
    style = town.academy
    m.box(0, 0, -.49, 2.29, .889, .638, style.wall)
    for y, h, w, d, c in ((0, .165, 2.49, .795, style.foot), (.836, .104, 2.532, .797, style.trim),
                          (.94, .037, 2.485, .76, m.brass), (.977, .105, 2.41, .736, style.wall)):
        m.box(0, y, -.49, w, h, d, c)
    for s in (-1, 1):
        for i in range(3):
            x = s*(.34+.421*i)
            taper((x, .11, -.162), (x, .87, -.162), .069, .051, style.trim, 8)
            for y in (.16, .769):
                drum(x, -.162, y, .072, .091, style.trim)
            if i:
                lancet(x-s*.211, .257, -.171, .218, .513, style.light)
        canopy(style, s*.846, -.49, 1.102, .29, .244)
        drum(s*.846, -.49, 1.064, .065, .291, style.foot)
    drum(0, -.49, 1.054, .239, .377, style.trim, 12)
    for i in range(12):
        t = (i+.5)*tau/12
        lancet(.365*sin(t), 1.094, -.49+.365*cos(t), .109, .176, style.light, t)
    canopy(style, 0, -.49, 1.272, .424, .412)
    for angle in (.296, -.849):
        town.orbit(0, 1.868, -.49, .144, angle, m.brass, .015)
    lantern(0, 1.803, -.49, .066, style.light)
    threshold(style)


def necropolis():
    # A narrow, steep slate manor with an asymmetric belfry and iron cresting.
    style = town.necropolis
    town.hall(style, 0, -.488, 2.233, .591, .937, .634)
    x = -.921
    m.box(x, 0, -.494, .507, 1.606, .591, style.wall)
    m.box(x, 1.533, -.494, .622, .073, .704, style.trim)
    canopy(style, x, -.494, 1.59, .358, .704)
    for side in (-1, 1):
        lancet(x+side*.083, .955, -.198, .117, .492, style.light)
        for dx in (.433, 1.134):
            x0 = side*dx
            m.box(x0, 0, -.157, .139, .927, .143, style.foot)
            m.box(x0, .867, -.157, .18, .091, .197, style.trim)
            taper((x0, .941, -.157), (x0, 1.331, -.157), .109, .016, style.foot, 4)
        m.beam((side*.388, .762, -.084), (0, 1.173, -.084), .069, style.trim)
    lancet(0, .702, -.187, .123, .212, style.light)
    for i in range(9):
        x0 = -.513+.163*i
        taper((x0, 1.546, -.486), (x0, 1.756, -.486), .031, .009, m.iron, 4)
    m.box(.134, 1.647, -.486, 1.337, .026, .035, m.iron)
    threshold(style)


def inferno():
    # Three glowing brewhouse flues on a basalt terrace with hooked eaves.
    style = town.inferno
    for y, h, w, d, c in ((0, .185, 2.384, .738, style.foot), (.154, .66, 2.192, .621, style.wall),
                          (.768, .088, 2.485, .757, style.trim), (.855, .112, 2.369, .687, style.foot),
                          (.967, .128, 2.123, .58, style.roof)):
        m.box(0, y, -.491, w, h, d, c)
    for x, h, r in ((-.682, .68, .271), (-.09, .978, .33), (.513, .456, .216)):
        canopy(style, x, -.534, 1.078, r, h)
        for t in (.327, .616):
            drum(x, -.534, 1.073+h*t, .045, .712*r, m.iron, 8)
    for s in (-1, 1):
        for i in range(3):
            lancet(s*(.53+i*.166), .222, -.18, .16, .448, style.light)
        for x in (.384, 1.025):
            taper((s*x, .074, -.181), (s*x, .833, -.181), .128, .06, m.iron)
        town.horn(s*1.013, .853, -.316, s, .656, style.trim)
        def link(t):
            return s*1.193*t-.09*(1-t), 1.346-.901*t*(1-t), -.356+.062*t
        for i in range(7):
            m.rod(link(i/7), link((i+1)/7), .021, m.iron, 5)
    threshold(style)


def dungeon():
    # Black needles surround the violet gem above the entry arch.
    style = town.dungeon
    town.hall(style, 0, -.489, 2.151, .585, .812, .332)
    for x, h, r, rise in ((0, 1.104, .391, .926), (-.881, .991, .293, .768),
                          (.878, .945, .287, .533)):
        drum(x, -.502, .082, h-.082, r*.786, style.wall, 8)
        drum(x, -.502, h-.069, .077, r*.869, style.trim, 8)
        canopy(style, x, -.502, h, r, rise)
    for s in (-1, 1):
        for dx, h in ((.37, 1.107), (1.121, 1.291)):
            taper((s*dx, 0, -.193), (s*dx, .774, -.176), .13, .079, style.foot)
            taper((s*dx, .734, -.176), (s*dx*1.072, h, -.138), .117, .009, style.trim, 5)
        for dx in (.768, .917):
            lancet(s*dx, .307, -.195, .116, .318, style.light)
        taper((s*.378, .772, -.14), (s*.114, 1.004, -.14), .064, .023, style.trim, 5)
    with finish("Glow"):
        m.strip((0, .806, -.128), (0, 1.279, -.128), style.light,
                [(0, .012), (.574, .119), (1, .011)], 5, aspect=.61)
    threshold(style)


def stronghold():
    # A stretched hide roof over heavy poles, a vented peak and round shields.
    style = town.stronghold
    m.strip((0, 0, -.51), (0, .818, -.51), style.wall,
            [(0, 1.203), (.116, 1.142), (.932, 1.136), (1, 1.184)], 16, aspect=.313)
    for y, h, r, top, c in ((.778, .213, 1.337, .99, "883e2f"), (.946, .312, 1.086, .527, style.roof),
                           (1.222, .175, .607, .343, style.trim)):
        m.strip((0, y, -.51), (0, y+h, -.51), c, [(0, r), (.138, .981*r), (1, top)], 16, aspect=.332)
    drum(0, -.511, 1.337, .203, .138, m.bark)
    drum(0, -.511, 1.508, .057, .162, m.iron)
    for i in range(12):
        t = i*tau/12
        if abs(cos(t)) < .1:
            continue
        x, z = 1.277*cos(t), -.51+.419*sin(t)
        m.rod((x, .781, z), (.232*cos(t), 1.548, -.51+.11*sin(t)), .033, m.oak, 6)
        taper((x*.959, 0, z), (x, .961, z), .065, .049, m.post)
        for y in (.644, .699, .837):
            drum(x, z, y, .039, .069, style.trim, 6)
    for s in (-1, 1):
        town.horn(.281*s, .044, -.126, s, .831, town.bone)
        x = .86*s
        m.rod((x, .466, -.352), (x, .466, -.194), .221, m.iron, 12)
        m.rod((x, .466, -.202), (x, .466, -.176), .18, "983829", 12)
        taper((x, .466, -.184), (x, .466, -.092), .089, .034, m.brass)
    m.rod((-.711, 0, -.602), (-.849, 1.835, -.602), .047, m.bark)
    for i in range(3):
        m.box(-.915-i*.127, 1.538+.03*i, -.595+.025*i, .134, .243-.023*i, .041, "9e422e")
    threshold(style, wood=True)


def swamp():
    # Pier posts, reed fringe and a broken column with a suspended marsh light.
    style = town.swamp
    m.box(0, .161, -.49, 2.271, .115, .756, m.bark)
    m.box(0, .249, -.49, 2.088, .578, .623, style.foot)
    for i in range(-4, 5):
        x = i*.259
        for z in (-.175, -.792):
            drum(x, z, 0, .32, .073, m.bark, 6)
            if abs(i) >= 1:
                drum(x, z, .265, .642, .042, m.oak, 6)
        if abs(i) in (2, 3):
            lancet(x+.123, .35, -.177, .145, .335, style.light)
    m.roof(0, -.49, 2.352, .771, .827, .387, ("755638", "af8242", "946b36", "ab8153"))
    for i in range(29):
        x = -1.126+.08*i
        taper((x, .891, -.162), (x+m.rand(-.044, .044), m.rand(.674, .756), -.087),
              .056, .038, m.pick(("a0824f", "74572b", "5a6333")), 5)
    for x, h, r in ((-.68, 1.179, .398), (.781, .988, .337)):
        drum(x, -.505, .796, h-.796, r*.709, m.wood)
        canopy(style, x, -.505, h, r, r*1.443)
    town.shell(0, .935, -.181, .198)
    drum(-1.246, -.466, 0, 1.052, .125, style.wall, 8)
    for y in (.108, .886, 1.012):
        drum(-1.246, -.466, y, .073, .16, style.foot, 8)
    m.beam((-1.247, 1.078, -.466), (-1.297, 1.081, -.084), .069, m.bark)
    lantern(-1.298, .862, -.092, .098, style.light)
    threshold(style, wood=True)


MODELS = {
    "tavern.haven": haven, "tavern.sylvan": sylvan, "tavern.academy": academy,
    "tavern.necropolis": necropolis, "tavern.inferno": inferno, "tavern.dungeon": dungeon,
    "tavern.stronghold": stronghold, "tavern.swamp-bestiary": swamp,
}
