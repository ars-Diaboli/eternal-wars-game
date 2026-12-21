"""Regional marketplaces. Match the town paintings in docs/content/art/towns.

The booths face south (+Z) across the same three-by-two footprint as the
neutral market. Keep the hanging scales high and the centre aisle open.
"""
import site_architecture as town
import site_village as village
from site_art import (
    bark, barrel, beam, box, brass, coal, face, finish, iron, oak, post, rand,
    rod, stone, strip, table, timber, wood,
)


def balance(style):
    """The same brass trade sign stands proud of every roof, on a recessed pole."""
    z = -.264
    town.drum(0, z, 0, 1.91, .043, post)
    town.drum(0, z, 1.69, .235, .053, brass)
    box(0, 1.738, z, 1.044, .059, .068, brass)
    town.lantern(0, 1.918, z, .074, style.light)
    for s in (-1, 1):
        x = s*.419
        beam((0, 1.88, z), (x, 1.765, z), .029, brass)
        for t in (-1, 1):
            rod((x, 1.767, z), (x+t*.154, 1.461, z), .013, brass, 5)
        strip((x, 1.357, z), (x, 1.477, z), brass,
              [(0, .057), (.72, .179), (1, .185)], 12)


def awning(style, x, dye, lining):
    """Canvas pitched over a high back rail. Suspended points on the valance."""
    for side in (-1, 1):
        a = x+side*.36
        for z, h in ((.035, 1.047), (.571, .732)):
            town.drum(a, z, 0, h+.036, .031, post, 6)
            town.drum(a, z, h+.028, .077, .035, brass, 6)
        beam((a, .415, .571), (a, .698, .273), .04, timber)
    box(x, .681, .571, .783, .05, .044, wood)
    box(x, 1.012, .035, .801, .047, .047, oak)

    def cloth(u, v, drop=0):
        sag = .067*(1-u*u)
        return x+.409*u, .738+.319*(1-v)**2-sag-drop, .016+v*.602

    for i in range(5):
        a, b = .4*i-1, .4*i-.6
        tint = dye if i % 2 == 0 else lining
        for j in range(4):
            t, u = j/4, (j+1)/4
            panel = [cloth(a, t), cloth(a, u), cloth(b, u), cloth(b, t)]
            face(panel, tint)
            face(panel[::-1], tint, .58)
        tip = .153 if i % 2 == 0 else .094
        face([cloth(a, 1), cloth(a, 1, .068), cloth((a+b)*.5, 1, tip),
              cloth(b, 1, .068), cloth(b, 1)], tint)
    for s in (-1, 1):
        if style in (town.inferno, town.stronghold):
            town.horn(x+s*.36, 1.08, .035, s, .241,
                      town.bone if style == town.stronghold else style.trim)
        if style in (town.dungeon, town.necropolis, town.swamp, town.sylvan):
            town.lantern(x+s*.36, .827, .571, .052, style.light)


def rolls(a, tint):
    for dx, y in ((-.076, .414), (.076, .414), (0, .531)):
        rod((a+dx, y, .566), (a+dx, y, .855), .07, tint, 9)
        rod((a+dx, y, .694), (a+dx, y, .734), .073, oak, 9)
        rod((a+dx, y, .853), (a+dx, y, .861), .028, bark, 7)


def jars(a, tint):
    for dx, z, h in ((-.078, .616, .211), (.075, .654, .17), (-.041, .777, .133)):
        strip((a+dx, .343, z), (a+dx, .343+h, z), tint,
              [(0, .053), (.46, .078), (.76, .046), (.89, .04), (1, .052)], 7)
        town.drum(a+dx, z, .343+h, .009, .039, coal, 7)


def bars(a, tint):
    for j in range(3):
        for i in range(3-j):
            box(a+(i-1+j*.5)*.101, .344+j*.06, .709, .094, .061, .261, tint, .018)


def crystals(a, tint):
    for i in range(5):
        dx, z = rand(-.11, .11), rand(.59, .804)
        strip((a+dx, .343, z), (a+dx*1.3, rand(.476, .575), z), tint,
              [(0, .048), (.71, .051), (1, .005)], 5)


def fruit(a, tint):
    for i in range(9):
        stone(a+(i%3-1)*.098, .34, .71+(i//3-1)*.096, .067,
              rand(.102, .166), tint, n=5)


def counter(x, wares):
    """Two trays below each awning. The front edges project into the light."""
    table(x, .693, .781, .41)
    box(x, .24, .891, .771, .072, .034, post)
    for a, (display, tint) in zip((x-.183, x+.183), wares):
        box(a, .302, .71, .349, .043, .359, wood)
        box(a, .338, .877, .346, .044, .029, timber)
        display(a, tint)


def market(style, cloth, left, right):
    if style not in (town.haven, town.swamp):
        village.approach(0)
    balance(style)
    for s, dye, wares in zip((-1, 1), cloth[:2], (left, right)):
        x = s*.998
        awning(style, x, dye, cloth[2])
        counter(x, wares)


def haven():
    village.hall(0, -.505, 2.396, .642, .832, .37, village.clay, town.haven.wall, 5)
    village.door(0, -.18)
    for s in (-1, 1):
        town.turret(town.haven, s*.995, -.49, .212, 1.126, .47)
        barrel(s*.54, -.069, .103, 0)
    market(town.haven, ("b44232", "396e8a", "efe1be"),
           ((fruit, "d45428"), (fruit, "95b344")),
           ((rolls, "973b38"), (rolls, "d6984c")))


def sylvan():
    # Paired arches grow from fluted trunks. The gallery hangs from their limbs.
    for s in (-1, 1):
        x = s*.934
        strip((x, 0, -.49), (x, 1.164, -.49), post,
              [(0, .286), (.2, .166), (.63, .126), (1, .263)], 9, rough=.139)
        for t in (-1, 1):
            town.taper((x, .512, -.49), (x+t*.374, .019, -.211), .102, .04, town.sylvan.wall)
            town.taper((x, .647, -.49), (x+t*.356, 1.131, -.49), .095, .046, timber)
        town.canopy(town.sylvan, x, -.49, 1.122, .435, .487)
        knee = s*.611, .917, -.403
        town.taper((x, .346, -.429), knee, .079, .054, town.sylvan.trim)
        town.taper(knee, (0, 1.229, -.402), .054, .034, town.sylvan.trim)
        rod(knee, (knee[0], .694, knee[2]), .014, brass, 5)
        town.lantern(knee[0], .519, knee[2], .095, town.sylvan.light)
    village.canopy(0, -.492, 1.416, .762, .979, town.sylvan.roof, 7)
    box(0, 0, -.481, 1.548, .309, .55, bark)
    box(0, .308, -.481, 1.575, .065, .594, oak)
    market(town.sylvan, ("397466", "709354", "ecdbab"),
           ((jars, "b67e3f"), (fruit, "d0b543")),
           ((fruit, "963950"), (fruit, "a7c452")))


def academy():
    # Three open rotundas, each a ribbed copper dome on cut marble.
    style = town.academy
    for i in (-1, 0, 1):
        x = i*.916
        height = 1.111 if i else .928
        town.drum(x, -.509, 0, .19, .413, style.foot)
        town.drum(x, -.509, .181, .063, .426, style.trim)
        town.drum(x, -.509, height-.069, .076, .439, style.wall)
        for s in (-1, 1):
            for t in (-1, 1):
                u, v = x+s*.228, -.509+t*.214
                town.drum(u, v, .228, height-.28, .056, style.wall)
                for y in (.242, height-.179):
                    town.drum(u, v, y, .097, .082, style.trim)
                    town.drum(u, v, y+.038, .027, .086, brass)
        town.canopy(style, x, -.509, height, .437, .325)
        if i:
            town.drum(x, -.509, .242, .197, .139, style.trim)
            town.lantern(x, .432, -.509, .168, style.light)
            town.orbit(x, .619, -.509, .221, -.53, brass, .019)
            town.orbit(x, 1.587, -.509, .113, .2, brass, .018)
    market(town.academy, ("386f9c", "267788", "f9edcb"),
           ((rolls, "ffe3b5"), (rolls, "c6d9db")),
           ((jars, "6fa6c3"), (jars, "dab978")))


def necropolis():
    style = town.necropolis
    town.hall(style, 0, -.503, 2.251, .592, .84, .425)
    # A recessed iron grille, ashlar buttresses and two watch fires.
    for i in range(-4, 5):
        h = .559-.033*abs(i)
        town.drum(i*.046, -.161, 0, h, .012, iron, 5)
        town.taper((i*.046, h, -.161), (i*.046, h+.063, -.161), .023, .003, style.trim)
    for y in (.174, .37):
        box(0, y, -.161, .483, .03, .028, iron)
    for s in (-1, 1):
        x = s*.994
        tower = 1.222
        box(x, 0, -.494, .486, tower, .627, style.wall)
        town.lancet(x, .413, -.179, .18, .551, style.light)
        for t in (-1, 1):
            box(x+t*.192, 0, -.172, .107, tower, .136, style.foot)
        for y in (.145, .984, 1.172):
            box(x, y, -.468, .56, .081, .781, style.trim)
        box(x, 1.248, -.468, .508, .048, .729, style.foot)
        town.taper((x, 1.295, -.461), (x, 1.429, -.461), .103, .213, iron, 8)
        town.lantern(x, 1.411, -.461, .114, style.light)
    market(town.necropolis, ("495163", "514962", "b3b5af"),
           ((jars, "8ba6a9"), (jars, "7e6955")),
           ((rolls, "d1ccaf"), (jars, "ddd4b5")))


def inferno():
    style = town.inferno
    town.hall(style, 0, -.517, 2.367, .572, .827, .214)
    for s in (-1, 1):
        for x, h in ((s*.784, 1.295), (s*1.152, 1.507)):
            town.drum(x, -.537, .694, h-.692, .154, style.wall, 8)
            town.canopy(style, x, -.537, h, .177, .175)
            for y in (1.021, 1.218, h-.037):
                town.drum(x, -.537, y, .047, .171, iron, 8)
        town.horn(s*.334, .711, -.248, s, .577, style.trim)
        for i in range(5):
            x = s*(.553+.128*i)
            box(x, .245, -.215, .105, .351, .045, coal)
            with finish("Glow"):
                box(x, .262, -.188, .056, .304, .023, style.light)
        box(s*.81, .59, -.199, .717, .078, .087, iron)
    market(town.inferno, ("a33622", "7a2c2d", "ce8c54"),
           ((bars, "b8623d"), (bars, "92919a")),
           ((bars, "cec49b"), (jars, "c26034")))


def dungeon():
    style = town.dungeon
    town.hall(style, 0, -.506, 1.788, .584, .758, .268)
    for s in (-1, 1):
        town.turret(style, s*1.012, -.529, .257, 1.052, .77)
        town.turret(style, s*.677, -.41, .172, .817, .544)
        for t in (-1, 1):
            x = s*1.012+t*.228
            town.taper((x, .644, -.259), (x, 1.355, -.259), .102, .006, style.trim, 5)
        town.lantern(s*1.012, .827, -.236, .106, style.light)
    market(town.dungeon, ("604786", "7b4266", "b8a5ba"),
           ((crystals, "d393ea"), (crystals, "8a8dde")),
           ((rolls, "be826a"), (jars, "7ab9b6")))


def stronghold():
    style = town.stronghold
    village.canopy(0, -.498, 1.549, .765, .903, "994639", 7)
    for s in (-1, 1):
        x = s*.938
        town.drum(x, -.496, 0, .819, .363, style.wall)
        for y in (.162, .664, .743):
            town.drum(x, -.496, y, .039, .382, bark)
        town.canopy(style, x, -.496, .822, .445, .433)
        for t in (-1, 1):
            rod((x+t*.32, 0, -.195), (x-t*.149, 1.369, -.195), .047, timber, 7)
            town.horn(x+t*.04, 1.256, -.195, t, .393, town.bone)
        barrel(s*.543, -.074, .126, 0)
    box(0, 0, -.49, 1.349, .336, .415, post)
    box(0, .32, -.49, 1.417, .073, .493, wood)
    market(town.stronghold, ("934437", "b25d35", "d4b377"),
           ((rolls, "a56b48"), (rolls, "d1b684")),
           ((jars, "ce613c"), (fruit, "be913f")))


def swamp():
    # A low boardwalk runs between stilt houses and shell-capped temple ruins.
    style = town.swamp
    for i in range(6):
        box(0, .019, .145*i, .605, .056, .13, timber, .047)
    town.hall(style, 0, -.511, 1.462, .569, .652, .244)
    for s in (-1, 1):
        x = s*.967
        for t in (-1, 1):
            for z in (-.716, -.265):
                town.drum(x+t*.221, z, 0, 1.061, .05, post, 7)
        town.drum(x, -.49, .298, .094, .422, timber)
        town.drum(x, -.49, 1.023, .077, .425, wood)
        town.canopy(style, x, -.49, 1.087, .443, .381)
        town.shell(s*.409, .959, -.235, .216)
        box(s*.464, 0, -.51, .227, 1.068, .333, style.wall, .057)
        box(s*.464, 1.036, -.51, .283, .085, .395, style.trim)
        town.lantern(s*.464, 1.116, -.51, .087, style.light)
    market(town.swamp, ("328582", "6f8945", "dbc381"),
           ((fruit, "d47948"), (jars, "4da6a0")),
           ((fruit, "acc559"), (fruit, "e1d4b0")))


MODELS = {
    "marketplace.haven": haven,
    "marketplace.sylvan": sylvan,
    "marketplace.academy": academy,
    "marketplace.necropolis": necropolis,
    "marketplace.inferno": inferno,
    "marketplace.dungeon": dungeon,
    "marketplace.stronghold": stronghold,
    "marketplace.swamp-bestiary": swamp,
}
