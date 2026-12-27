"""Mills, alchemist's garden and the six weekly stores. The southeast quarter stays walkable."""
from functools import partial
from math import cos, sin, tau

import site_groves as grove
from site_art import (
    bark, barrel, beam, box, brass, coal, finish, iron, m, oak, pick, post,
    rand, rod, roof, rubble, stone, strip, timber, wood,
)

lime, chalk, russet = "d1b894", "ffe5af", "92392c"
clay = ("ad422d", "cb603b", "b45b32", "973b2e")


def paving():
    for i in range(5):
        for j in range(2):
            box(.35+.277*j, 0, .079+i*.191, .274, rand(.023, .045), .183, pick(m.limestone), .045)


def lodge(x, width, eave, tiles):
    left, right = x-width/2, x+width/2
    box(x, .02, -.49, width, eave-.02, .762, lime)
    for z in (-.876, -.103):
        for y in (.072, eave-.064):
            box(x, y, z, width+.051, .067, .055, timber)
        for a in (left, right, .249, .719):
            box(a, 0, z, .065, eave, .06, bark)
    # Deep lintel, paired leaves, iron straps and lantern by the threshold.
    box(.48, .01, -.065, .43, .565, .051, coal)
    for i in range(6):
        box(.326+.061*i, .048, -.037, .056, .458, .025, pick((wood, timber, post)))
    for s in (-1, 1):
        for y in (.131, .403):
            box(.48+.129*s, y, -.022, .129, .028, .016, iron)
        rod((.48+.045*s, .251, -.025), (.48+.045*s, .251, -.001), .021, brass)
    box(.48, .532, -.06, .531, .07, .099, post)
    box(.776, .35, -.067, .105, .174, .097, bark)
    with finish("Glow"):
        box(.776, .371, -.048, .073, .116, .079, "ffb554")
    roof(x, -.505, width+.153, .902, eave, .32, tiles)
    box(left+.163, eave+.08, -.627, .163, .36, .144, "a56147")
    box(left+.163, eave+.406, -.627, .193, .071, .182, m.shale)


def windmill():
    paving()
    lodge(.53, .714, .669, m.roof_oak)
    x, z = -.252, -.558
    def course(y, h, r, r2, c):
        strip((x, y, z), (x, y+h, z), c, [(0, r), (1, r2)], 14)
    course(0, 1.497, .441, .289, "efdbaf")
    for j in range(3):
        course(j*.093, .089, .462-j*.013, .451-j*.013, pick(m.limestone))
    for h, r in ((.673, .384), (1.13, .354), (1.426, .401)):
        course(h, .056, r, r, timber)
    for i in range(12):
        t = i*tau/12
        def at(r, h):
            return x+r*cos(t), h, z+r*sin(t)
        beam(at(.403, .24), at(.299, 1.462), .042, post)
        beam(at(.341, 1.258), at(.417, 1.457), .036, wood)
    for i in range(6):
        course(1.47+.067*i, .086, .447-.067*i, .351-.067*i, pick(clay))
    course(1.861, .119, .061, .016, brass)
    for i in range(3):
        barrel(-.746+i*.264, .204, .12, 0)
    m.log_pile(-.519, .65, 4, .491, .092)
    # The spindle runs out to the rotating sail frame, centred in site_machinery.
    rod((x, 1.373, z), (x, 1.373, -.018), .069, wood)
    with finish("Sails"):
        for i in range(4):
            t = (i+.5)*tau/4
            def pt(r, w=0, depth=.034):
                return x+cos(t)*r-sin(t)*w, 1.373+sin(t)*r+cos(t)*w, depth-.086
            beam(pt(0), pt(.712), .045, bark)
            beam(pt(.19, .083, .019), pt(.692, .083, .019), .155, chalk, .143)
            beam(pt(.188, .082, .039), pt(.238, .082, .039), .159, russet, .064)
            beam(pt(.621, .082, .039), pt(.682, .082, .039), .159, russet, .064)
            for k in range(5):
                beam(pt(.183+k*.131, -.018, .052), pt(.183+k*.131, .181, .052), .017, wood)
        rod((x, 1.373, -.06), (x, 1.373, .029), .102, iron, 12)
        rod((x, 1.373, .016), (x, 1.373, .052), .058, brass)


def water_wheel():
    paving()
    lodge(-.003, 1.704, .838, clay)
    box(-.49, 0, .453, .827, .054, .987, "316275")
    for side in (-1, 1):
        a = -.49+side*.371
        for i in range(5):
            box(a, 0, .072+.199*i, .131, rand(.127, .164), .194, pick(m.granite), .07)
        box(a, .129, .457, .077, .427, .088, timber)
        for j in (-1, 1):
            beam((a, .128, .457+.31*j), (a, .507, .457), .05, wood)
    for i in range(21):
        box(rand(-.811, -.195), .053, rand(.064, .86), .019, .011, rand(.052, .125), pick(("7fcac7", "bbdcd4")))
    rod((-.963, .474, .457), (-.034, .474, .457), .059, iron, 12)
    with finish("Paddles"):
        for i in range(16):
            def rim(x, r, j=i):
                return x, .474+cos(j*tau/16)*r, .457+sin(j*tau/16)*r
            for x in (-.706, -.274):
                beam(rim(x, .37), rim(x, .37, i+1), .066, post)
                if i%2 == 0:
                    beam(rim(x, .056), rim(x, .363), .04, oak)
            # Paddles laid tangentially across the two rims.
            for j in range(2):
                a, b = -.748+.258*j, -.49+.258*j
                plank = pick((wood, oak, timber))
                corners = [rim(a, .419, i-.43), rim(a, .419, i+.43),
                           rim(b, .419, i+.43), rim(b, .419, i-.43)]
                m.face(corners, plank)
                m.face(corners[::-1], plank)
            beam(rim(-.748, .401), rim(-.232, .401), .052, timber)
    for x in (-.891, -.08):
        rod((x-.043, .474, .457), (x+.043, .474, .457), .084, brass)


def garden():
    paving()
    for x, z in ((-.468, -.47), (-.468, .479), (.48, -.47)):
        for side in (-1, 1):
            box(x, 0, z+.374*side, .845, .154, .095, pick(m.limestone), .044)
            box(x+.368*side, 0, z, .088, .149, .686, pick(m.limestone), .049)
        with finish("Earth"):
            box(x, 0, z, .71, .107, .71, "614633")
        for i in range(15):
            a, b = x+rand(-.274, .274), z+rand(-.265, .265)
            size = rand(.117, .196)
            grove.tuft(a, .097, b, size, grove.fern if i%3 else grove.oak)
            if i%2:
                with finish("Glow"):
                    stone(a, size+.043, b, .046, .078, pick(("c899b8", "ec9789", "f7cc63")), n=5)
    grove.elder(-.447, -.461, 1.908, .423, enchanted=True)
    # A flowering timber trellis over the east bed. Leave the paving to its south clear.
    with finish("Bark"):
        for z in (-.726, -.206):
            arch = [(.48+.354*cos(i*tau/20), .591+.373*sin(i*tau/20), z) for i in range(11)]
            for foot in (arch[0], arch[-1]):
                beam((foot[0], .1, z), foot, .071, timber)
            for a, b in zip(arch, arch[1:]):
                beam(a, b, .067, oak)
        for i in range(1, 10, 2):
            t = i*tau/20
            x, y = .48+.354*cos(t), .591+.373*sin(t)
            beam((x, y, -.8), (x, y, -.132), .05, timber)
            for z in (-.72, -.45, -.19):
                grove.tuft(x, y, z, .143, count=5)
            grove.ivy(x, y, -.181, rand(.186, .492))


def warehouse(resource):
    paving()
    accent = dict(lumber="739965", ore="969eac", gold="f2b634", crystal="c02f63",
                  sulfur="ebcf39", mercury="71c0cf")[resource]
    lodge(0, 1.69, .74, (accent, m.slate[0], accent) if resource in ("ore", "lumber", "mercury") else clay)
    for i in range(7):
        a = -.803+i*.121
        box(a, .137, -.093, .129, .52, .059, pick((wood, oak, post)))
        beam((a, .594, -.111), (a, .377, .238), .058, accent, 2.26)
    for s in (-1, 1):
        box(-.486+s*.347, .012, .194, .068, .445, .065, bark)
    if resource == "lumber":
        m.log_pile(-.478, .55, 5, .754, .087, tiers=4)
        return
    m.crate(-.465, .557, .732, .656, resource)
    if resource == "mercury":
        for i in range(3):
            m.flask(-.688+i*.219, .289, .61, .113, False)
    elif resource == "crystal":
        m.shards(-.466, .283, .552, .341)
    elif resource == "gold":
        with finish("Alloy"):
            for i in range(3):
                for j in range(4-i):
                    box(-.47+(j-1.5+i*.5)*.167, .27+i*.074, .57, .151, .069, .387, "ffc52c", .044)
    else:
        for i in range(23):
            rubble(rand(-.746, -.173), .23, rand(.359, .772), .109, rand(.097, .293),
                   pick(m.minerals[resource]))


MODELS = {
    "provider.windmill": windmill,
    "provider.water-wheel": water_wheel,
    "provider.mystical-garden": garden,
    **{"warehouse."+key: partial(warehouse, key) for key in m.ore},
}
