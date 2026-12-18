"""Paired watch towers and training yards for regional recruit dwellings.

Use each town's roof profile, masonry and light. The outlying courts draw
on the same key paintings (docs/content/art/towns). +Z faces the player.
The central half-tile in front of the threshold stays clear for the rider.
"""
from math import cos, sin, tau

import site_towns as town
from site_art import finish, m


conflux = town.Fabric("b5ab8d", "e1d6ae", "807969", "697c64", "d2a4ff", "dome")
utopia = town.Fabric("817e75", "b6a58b", "514c46", "51545a", "ffc46a", "slate")


def threshold(style, wood=False):
    """Sunken double doors, a pair of crossed spears and low approach steps."""
    trim = m.oak if wood else style.trim
    door = m.wood if wood else m.bark
    if style in (town.inferno, town.dungeon, town.necropolis, town.academy):
        door = style.roof
    if style == utopia:
        door = "9c703f"
    # A projecting pediment supports the roundel and interrupts the eave.
    m.box(0, .522, -.248, .528, .227, .231, style.wall)
    m.face([(-.285, .74, -.121), (.285, .74, -.121), (0, .996, -.121)], style.foot)
    for s in (-1, 1):
        m.beam((.302*s, .725, -.284), (0, .992, -.284), .064, style.roof, 5.69)
    # The arch sits just proud of the hall, with two iron-bound doors below.
    m.box(0, .016, -.164, .457, .405, .089, town.shadow)
    m.rod((0, .42, -.201), (0, .42, -.115), .228, town.shadow, 16)
    m.arch(0, .42, -.136, .264, 11, (trim, trim, style.wall), .084)
    for s in (-1, 1):
        m.box(s*.264, 0, -.136, .09, .43, .129, trim)
        for i in range(3):
            m.box(s*(.037+i*.067), .019, -.106, .064, .543-i*i*.021, .021, door)
        for y in (.16, .426):
            m.box(s*.127, y, -.087, .154, .031, .025, m.iron)
        m.rod((s*.062, .287, -.094), (s*.062, .287, -.061), .024, m.brass)
        m.rod((s*.185, .563, -.084), (-s*.176, .968, -.084), .021, trim, 5)
        town.taper((-s*.14, .929, -.084), (-s*.224, 1.03, -.084), .046, .003, m.iron)
    for z, r, colour in ((-.077, .135, m.brass), (-.055, .106, style.foot), (-.044, .049, trim)):
        m.rod((0, .768, z-.026), (0, .768, z), r, colour, 10)
    for i in range(4):
        m.box(0, 0, -.005+i*.191, .72-.043*i, .093-.019*i, .189,
              m.pick((m.oak, m.wood)) if wood else m.pick((style.foot, style.wall)), .018)


def barracks(style, height=1.16, rise=.587, pitch=.374):
    town.hall(style, 0, -.497, 1.685, .57, .81, pitch)
    threshold(style)
    for s in (-1, 1):
        town.turret(style, s*.995, -.302, .293, height, rise)


def rail(s, colour):
    for i in range(5):
        x, z = s*(1.231-.017*i*i), .108+i*.151
        top = m.rand(.36, .44)
        town.drum(x, z, 0, top, .054, colour, 6)
        if i:
            for h in (.151, .299):
                m.rod((u, h, v), (x, h, z), .029, m.wood, 5)
        u, v = x, z


def bank(style, s, height=.28):
    for i in range(8):
        t = i*tau/20
        x, z = (.979+.227*cos(t))*s, .127+.48*sin(t)
        h = height*m.rand(.76, 1.28)
        m.stone(x, 0, z, m.rand(.127, .187), h, m.pick((style.wall, style.foot, style.foot)))
        if style in (town.sylvan, town.swamp, utopia, conflux):
            m.stone(x, h*.71, z, .112, .094, m.pick(m.moss))


def brazier(style, x, z, height):
    town.drum(x, z, 0, .124, .148, style.foot, 8)
    town.taper((x, .11, z), (x, height, z), .114, .087, style.wall, 8)
    town.drum(x, z, height-.066, .068, .132, style.trim, 8)
    town.taper((x, height, z), (x, height+.138, z), .083, .178, m.iron, 8)
    for i in (-1, 0, 1):
        town.lantern(x+i*.071, height+.119, z, .106-.047*abs(i), style.light)


def haven():
    """Limestone archery range with slate bartizans and straw butts."""
    barracks(town.haven)
    for s in (-1, 1):
        for x in (.357, .628):
            m.box(x*s, .097, -.193, .045, .645, .057, m.wood)
        m.box(s*.509, .181, -.193, .37, .051, .071, m.bark)
        for i in range(3):
            m.beam((s*(.309+.155*i), .793, -.095), (s*(.309+.155*i), 1.195, -.447), .036, "828595")
        rail(s, m.bark)
        x = .843*s
        for a in (-1, 1):
            m.beam((x+a*.164, 0, .592), (x-a*.028, .609, .427), .052, m.oak)
        m.beam((x, 0, .135), (x, .544, .451), .053, m.bark)
        for i, colour in enumerate((m.oak, town.bone, "485679", town.bone, "ae4733")):
            z = .514+i*.009
            m.rod((x, .407, .36 if i == 0 else z-.012), (x, .407, z), .211-.041*i, colour, 14)
    town.drum(0, -.499, 1.14, .538, .032, m.brass, 6)
    town.orbit(0, 1.484, -.499, .147, 0, m.brass, .022)
    town.lantern(0, 1.405, -.499, .079, town.haven.light)


def sylvan():
    """An elevated lodge grown around the fork of two living trees."""
    style = town.sylvan
    with finish("Timber"):
        town.hall(style, 0, -.497, 1.611, .57, .788, .275)
        threshold(style, True)
    for s in (-1, 1):
        x = .927*s
        bank(style, s)
        m.strip((x, 0, -.24), (x+.073*s, 1.248, -.336), m.bark,
                [(0, .39), (.29, .207), (.66, .167), (.97, .299)], 8, rough=.109)
        for i in range(5):
            a = (i-1)*tau/9
            town.taper((x, .587, -.24), (x+.417*s*cos(a), .022, -.24+.686*sin(a)), .129, .067, m.wood)
        with finish("Timber"):
            town.drum(x, -.321, .929, .105, .42, m.oak)
            town.turret(style, x, -.321, .216, 1.394, .654)
            town.lancet(x, 1.062, -.055, .11, .26, style.light)
        for i in range(4):
            u, h, z = x+s*(.234-.13*i), 1.01-.147*i, .117+.118*i
            town.taper((x, h-.401, -.17), (u, h, z), .088, .042, m.bark)
            for _ in range(3):
                m.stone(u+m.rand(-.107, .107), h-.114, z+m.rand(-.08, .08),
                        .167, .244, m.pick(("344d31", "52713a", "73843d")))
        town.drum(x, .767, 0, .633, .059, m.wood, 6)
        town.lantern(x, .62, .767, .086, style.light)
    town.bridge((-.908, 1.255, -.309), (.908, 1.255, -.309))


def academy():
    """Paired cupolas, an armillary and two small colonnades."""
    style = town.academy
    barracks(style, 1.397, .419, .296)
    for s in (-1, 1):
        for i in range(3):
            x = s*(.331+.168*i)
            town.drum(x, -.148, .795, .254, .039, style.trim, 6)
        m.box(.5*s, 1.025, -.148, .5, .054, .127, m.brass)
        m.box(.5*s, .794, -.148, .5, .073, .127, style.trim)
        x = s*1.059
        for y, h, w, colour in ((0, .127, .427, style.foot), (.755, .097, .346, style.trim),
                                 (.852, .063, .302, style.roof)):
            m.box(x, y, .377, w, h, .874, colour)
        for z in (.099, .398, .697):
            town.drum(x, z, .126, .621, .077, style.wall, 8)
            town.drum(x, z, .642, .114, .106, m.brass, 8)
            town.drum(x, z, .107, .11, .109, style.trim, 8)
        brazier(style, s*.689, .608, .299)
    town.drum(0, -.486, 1.04, .361, .132, style.trim)
    for tilt in (0, 1.159, -1.139):
        town.orbit(0, 1.634, -.486, .291, tilt, m.brass, .019)
    town.lantern(0, 1.523, -.486, .111, style.light)


def necropolis():
    """A bell spire above a crenellated crypt and its iron graveyard."""
    style = town.necropolis
    barracks(style, 1.14, .613, .517)
    m.box(0, 1.059, -.495, .371, .61, .361, style.wall)
    town.lancet(0, 1.383, -.314, .161, .243, style.light)
    m.box(0, 1.609, -.495, .437, .087, .432, style.trim)
    m.strip((0, 1.68, -.495), (0, 2.273, -.495), style.roof,
            [(0, .357), (.133, .259), (.561, .105), (1, .018)], 4, tau/8)
    for s in (-1, 1):
        brazier(style, s*.71, .671, .551)
        for z in (.148, .427):
            m.box(.893*s, 0, z, .237, .306, .116, style.wall, .04)
            m.arch(.893*s, .301, z, .081, 7, (style.trim,), .076)
        for i in range(10):
            t = i*tau/23
            x, z = s*(.915+.299*cos(t)), .081+.598*sin(t)
            h = .485+.101*cos(t*3)
            town.drum(x, z, 0, h, .02, m.iron, 5)
            town.taper((x, h-.062, z), (x, h+.062, z), .041, .002, m.iron, 4)
            if i:
                for y in (.172, .324):
                    m.rod((u, y, v), (x, y, z), .021, m.iron, 5)
            u, v = x, z


def inferno():
    """Twin furnaces, hooked iron blades and beds of embers."""
    style = town.inferno
    barracks(style, 1.243, .403, .216)
    for s in (-1, 1):
        bank(style, s, .371)
        with finish("Alloy"):
            for i in range(2):
                town.horn(s*(.541+.117*i), .937, -.284-i*.319, -s, 1.067-.307*i, "42383b")
            m.box(s*.479, .114, -.148, .241, .537, .097, style.foot)
            m.box(s*.48, .731, -.423, .351, .237, .59, style.foot)
        for i in range(3):
            town.lancet(s*(.41+.069*i), .169, -.097, .063, .385, style.light)
        for z in (.17, .448):
            x = .873*s
            town.drum(x, z, .014, .231, .214, style.foot)
            with finish("Glow"):
                town.drum(x, z, .248, .012, .16, "e64017")
        brazier(style, s*.754, .702, .408)
        def link(t):
            return s*(.754+.264*t), .442+.372*t-.826*t*(1-t), .702-.754*t
        for i in range(5):
            m.rod(link(i*.2), link((i+1)*.2), .027, m.iron, 6)


def crystal(x, y, z, w, h, dx, colour):
    with finish("Glow"):
        m.strip((x, y, z), (x+dx, y+h, z), colour, [(0, .34*w), (.211, w), (.733, .841*w), (1, .014)], 5)


def dungeon():
    """Amethyst galleries. Faceted spurs and luminous fungi at the feet."""
    style = town.dungeon
    barracks(style, 1.189, .956, .356)
    crystal(0, 1.136, -.477, .14, .675, 0, style.light)
    for s in (-1, 1):
        bank(style, s)
        town.taper((s*.277, .816, -.466), (s*.087, 1.524, -.447), .138, .009, style.trim)
        for i in range(4):
            x, z, h = s*(1.09-.046*i), .126+.149*i, 1.335-.211*i
            town.taper((x, .035, z), (x+.167*s, h, z), .174, .008, style.wall)
            crystal(x, .271, z+.118, .068, h*.578, -.136*s, "9157dc")
        for i in range(5):
            x, z, h = s*(.736+.116*i), .66+m.rand(-.074, .089), m.rand(.127, .352)
            town.taper((x, 0, z), (x, h, z), .037, .025, "718d99")
            m.strip((x, h, z), (x, h+.085, z), m.pick(("417885", "5f588f")),
                    [(0, .127), (.548, .087), (1, .033)], 8)
            town.lantern(x, h-.051, z, .044, "6ad5e9")


def stilt_hall(style):
    with finish("Timber"):
        for s in (-1, 1):
            town.lodge(style, 1.013*s, -.287, .394, 1.262, .495, True)
            m.beam((.276*s, .57, -.103), (.643*s, 1.039, -.103), .068, m.oak)
        town.hall(style, 0, -.497, 1.674, .57, .788, .39, "ac5c38" if style == town.stronghold else "847342")
        threshold(style, True)


def stronghold():
    """Hide lookouts. A log palisade surrounds a pair of war drums."""
    style = town.stronghold
    stilt_hall(style)
    for s in (-1, 1):
        m.beam((s*.337, .81, -.078), (s*.337, 1.202, -.455), .072, m.oak)
        m.beam((s*.607, .81, -.078), (s*.607, 1.202, -.455), .072, m.oak)
        town.horn(.173*s, 1.093, -.474, s, .663, town.bone)
        town.curtain(style, (s*1.221, -.063), (s*1.192, .538), .572)
        town.curtain(style, (s*1.192, .538), (s*.701, .715), .416)
        x = .824*s
        m.strip((x, .022, .294), (x, .683, .294), m.wood,
                [(0, .144), (.394, .136), (.639, .207), (1, .194)], 10)
        town.drum(x, .294, .683, .024, .197, town.bone, 10)
        for y in (.238, .622):
            town.drum(x, .294, y, .056, .145 if y < .3 else .211, m.iron)
        for i in range(6):
            a, b = i*tau/6, (i+.5)*tau/6
            m.rod((x+.139*cos(a), .279, .294+.139*sin(a)), (x+.211*cos(b), .656, .294+.211*sin(b)),
                  .017, m.oak, 4)


def bestiary():
    """A reed roof and a hatchery in a half-submerged stone arcade."""
    style = town.swamp
    stilt_hall(style)
    town.shell(0, 1.18, -.331, .249)
    for s in (-1, 1):
        # Coarse bundles of reeds with ragged, trailing ends.
        for i in range(5):
            x = (.247+i*.094)*s
            town.taper((x, m.rand(.69, .803), -.067), (x, 1.196, -.443), .075, .047,
                       m.pick(("99824d", "ac8b53", "ad935d", "79633d")))
        m.rod((0, 1.184, -.485), (s*.871, 1.307, -.485), .063, m.bark)
        bank(style, s)
        x = .891*s
        town.drum(x, .365, 0, .157, .361, style.foot)
        town.drum(x, .365, .156, .019, .304, "365f5d")
        for i in range(4):
            town.lantern(x+.144*cos(i*tau/4), .159, .365+.144*sin(i*tau/4), .099, "55bdb2")
        for i in range(3):
            u, z, h = s*1.205, .054+.285*i, .83-.146*i
            town.taper((u, .027, z), (u+s*.044, h, z), .118, .079, style.wall, 8)
            town.drum(u+s*.044, z, h-.081, .092, .139, style.trim, 8)
            m.stone(u+s*.044, h, z, .12, .07, m.pick(m.moss))
        town.shell(x, .244, .682, .183)


def elemental():
    """Patinated rotundas above the fire and water sanctuaries."""
    style = conflux
    town.hall(style, 0, -.497, 1.674, .57, .811, .239)
    threshold(style)
    town.drum(0, -.456, .952, .26, .283, style.foot, 12)
    town.drum(0, -.456, 1.15, .108, .318, style.trim, 12)
    crystal(0, 1.364, -.456, .173, .687, 0, style.light)
    town.orbit(0, 1.628, -.456, .27, 1.26, m.brass, .019)
    for s, light in ((-1, "ff8b38"), (1, "7de9ff")):
        x = s*1.007
        town.taper((.231*s, 1.241, -.456), (.163*s, 1.499, -.456), .061, .016, m.brass)
        for i in range(3):
            m.box(s*(.308+.154*i), .866, -.279, .137, .146, .162, style.trim)
        bank(style, s)
        town.drum(x, -.324, 0, .78, .306, style.wall, 12)
        town.drum(x, -.324, 0, .18, .354, style.foot, 12)
        town.drum(x, -.324, .702, .094, .359, style.trim, 12)
        for i in range(7):
            a = (i+.25)*tau/7
            town.drum(x+.254*cos(a), -.324+.254*sin(a), .761, .551, .052, style.wall, 6)
        town.drum(x, -.324, 1.273, .075, .344, style.trim, 12)
        town.canopy(style, x, -.324, 1.33, .351, .316)
        crystal(x, .859, -.324, .109, .327, 0, light)
        brazier(style._replace(light=light), .768*s, .59, .358)


def dragon_utopia():
    """A rib-vaulted entrance cut between two weathered rock bastions."""
    style = utopia
    town.hall(style, 0, -.497, 1.674, .57, .847, .157)
    threshold(style)
    for s in (-1, 1):
        x = .966*s
        bank(style, s, .472)
        for i in range(5):
            u, z = x+.185*s*cos(i*tau/5), -.324+.207*sin(i*tau/5)
            m.stone(u, 0, z, .237, m.rand(1.09, 1.436), m.pick((style.wall, style.foot, "6c6d6a")))
        town.drum(x, -.324, 1.028, .179, .319, style.foot, 8)
        town.turret(style, x, -.324, .213, 1.616, .399)
        # Each pair of tusks curves inwards from a carved stone shoe.
        m.box(s*.62, 0, -.098, .256, .321, .258, style.foot)
        m.box(s*.62, .298, -.098, .282, .091, .283, style.trim)
        def point(t):
            return s*(.62-.641*t*t), .364+1.236*t, -.098
        for a, b in ((0, .33), (.33, .69), (.69, 1)):
            town.taper(point(a), point(b), .114-.097*a, .114-.097*b, town.bone, 8)
        for i in range(5):
            m.stone(s*(.093+i*.142), .916, -.51, .156, m.rand(.123, .38), m.pick(m.slate))
        brazier(style, s*.751, .642, .437)


MODELS = {
    "dwelling.haven": haven,
    "dwelling.sylvan": sylvan,
    "dwelling.academy": academy,
    "dwelling.necropolis": necropolis,
    "dwelling.inferno": inferno,
    "dwelling.dungeon": dungeon,
    "dwelling.stronghold": stronghold,
    "dwelling.swamp-bestiary": bestiary,
    "dwelling.conflux": elemental,
    "dwelling.dragon-utopia": dragon_utopia,
}
