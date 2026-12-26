"""Eight unflagged settlement assemblies on a three-tile square. See the production brief."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from farm_scenery import Plot, bark, dark, export, iron, leaf, oak, radial, red, rope, straw, vec
from landscape_finish import Landscape, grass, scree, spray
from rural_vehicles import beam, turned, up
from site_architecture import STYLES

brass = vec([.57, .294, .081])
bone = vec([.77, .597, .336])
shade = vec([.032, .022, .017])


def paint(code):
    return (vec(list(bytes.fromhex(code)))/255.)**2.15


def courses(p, x, z, y, w, d, h, tint, rows):
    p.box(x, y, z, w-.02, h, d-.02, tint*.68)
    height = h/rows
    for row in range(rows):
        for side in (-1, 1):
            # Break the mortar lines at alternate half-blocks.
            n = 4+row%2
            for i in range(n):
                xx = x+((i+.5)/n-.5)*w
                p.box(xx, y+row*height, z+side*(d-.038)/2, w/n-.005, height*.94, .04,
                      tint*p.rng.uniform(.78, 1.17))
            p.box(x+side*(w-.036)/2, y+row*height, z, .04, height*.94, d-.055, tint*.89)


def door(p, z, y, colour, pointed=False):
    p.box(0, y, z, .238, .352, .033, shade)
    for i in range(5):
        p.box((i-2)*.036, y+.018, z+.02, .033, .296, .022, dark*(1.+i*.11))
    for h in (.074, .251):
        p.box(0, y+h, z+.042, .193, .023, .017, iron)
    for s in (-1, 1):
        p.box(.116*s, y, z+.016, .043, .359, .071, colour)
        if pointed:
            beam(p, (.139*s, y+.345, z), (0, y+.485, z), .079, .044, colour)
    if not pointed:
        p.box(0, y+.33, z+.013, .316, .063, .095, colour)
    for i in range(2):
        p.box(0, y, z+.074+i*.071, .338, .082-.04*i, .082, colour*.8)


def gable(p, y, roof, wall, timber):
    for s in (-1, 1):
        p.face([(-s*.453, y, s*.35), (s*.453, y, s*.35), (0, y+.393, s*.35)], wall)
        for row in range(4):
            a = vec([s*.546*(1-row/4), y-.044+row*.112, 0])
            b = a+vec([-s*.169, .139, 0])
            for i in range(6):
                z = (i-2.5)*.148
                lip = a+vec([s*.016, -.026, z])
                beam(p, lip, b+[0, 0, z], .146, .039, roof*p.rng.uniform(.63, 1.26))
                beam(p, lip-[0, 0, .073], lip+[0, 0, .073], .023, .017, roof*.62)
        for end in (-1, 1):
            beam(p, (s*.555, y-.057, .446*end), (0, y+.412, .446*end), .038, .046, timber)
        beam(p, (0, y+.054, s*.365), (0, y+.365, s*.365), .043, .056, timber)
    p.box(0, y+.383, 0, .079, .052, .96, roof*1.1)
    p.box(-.263, y+.122, -.14, .121, .366, .124, wall*.7)
    p.box(-.263, y+.481, -.14, .155, .057, .151, wall*.52)


def square_house(p, style, tall):
    w, d = .91, .70
    y = .69 if tall else .56
    wall, trim, foot, roof = map(paint, style[:4])
    kind = style.crown
    courses(p, 0, 0, 0, w+.05, d+.05, .176, foot, 2)
    courses(p, 0, 0, .17, w, d, y-.17, wall*(.73 if kind == "dome" else .91), 4)
    door(p, d/2, .052, bark if kind == "slate" else trim, kind == "needle")
    for s in (-1, 1):
        x = .285*s
        p.box(x, .263, .361, .125, .19, .024, shade)
        p.box(x, .249, .383, .16, .025, .049, trim)
        p.box(x, .283, .379, .017, .166, .014, trim*.66)
        p.box(x, .364, .379, .12, .016, .014, trim*.66)
        if kind == "slate":
            for edge in (-1, 1):
                p.box(.44*s, .136, edge*.344, .068, y-.136, .068, bark)
                beam(p, (s*.44, .17, edge*.32), (s*.44, y, 0), .053, .049, oak)
        if kind == "needle":
            p.stem((.423*s, .062, .36), (s*.51, y+.25, .36), .103, trim, 5, .008)
    p.box(0, y-.055, 0, w+.081, .068, d+.076, bark if kind == "slate" else trim)
    if kind == "slate":
        gable(p, y, roof if tall else vec([.259, .081, .046]), wall, oak)
    elif kind == "dome":
        p.box(0, y, 0, .98, .094, .82, wall)
        profile = [(0, .39), (.12, .38), (.24, .317), (.345, .2), (.391, .059)]
        origin = vec([0, y+.092, 0])
        turned(p, origin, up, profile, vec([.061, .197, .181]), 16, True)
        for i in range(8):
            d = radial(i*tau/8)
            for (a, r), (b, q) in zip(profile, profile[1:]):
                p.stem(origin+a*up+r*d, origin+b*up+q*d, .015, brass, 5)
        turned(p, origin, up, [(.376, .079), (.426, .069), (.55, .013)], brass, 8, True)
    elif kind == "vent":
        for i in range(3):
            p.box(0, y+i*.073, 0, .999-.158*i, .078, .833-.13*i, roof*(.7+.23*i))
        for s in (-1, 1):
            a = vec([s*.147, y+.2, 0])
            b = a+vec([s*.052, .205, 0])
            c = b+vec([-s*.103, .142, 0])
            p.stem(a, b, .146, brass*.81, 6, .076)
            p.stem(b, c, .077, brass, 6, .048, True)
            p.stem(c, c+.004*up, .037, shade, 6, cap=True)
    elif kind == "needle":
        for i in range(4):
            a = i/4
            p.stem((0, y+a*.643, 0), (0, y+(a+.25)*.643, 0),
                   .61*(1-a)**1.64, vec([.16, .067, .229])*(.87+.081*i), 6,
                   .02+.55*(.75-a)**1.64, True)
        for s in (-1, 1):
            p.stem((s*.37, y, -.21), (s*.51, y+.51, -.21), .057, trim, 5, .002)
    else:
        for i in range(3):
            p.box(0, y+i*.097, 0, 1.06-.22*i, .098, .892-.209*i, roof*(1.4-i*.19))
            p.box(0, y+i*.097, 0, 1.08-.22*i, .023, .91-.209*i, trim*.76)
        p.box(0, y+.26, 0, .175, .152, .169, foot)
        p.box(0, y+.398, 0, .241, .045, .231, trim)


def round_house(p, style, tall):
    kind = style.crown
    wet = kind == "reed"
    base = .255 if wet else .118 if kind == "leaf" else .053
    h = base+(.524 if tall else .391)
    skin = paint(style.wall)
    roof = {"leaf": vec([.077, .168, .053]), "reed": straw*.398, "hide": paint(style.roof)}[kind]
    if wet:
        for i in range(9):
            p.box((i-4)*.11, base-.081, .05, .105, .083, 1.02, oak*p.rng.uniform(.71, 1.16))
    turned(p, (0, 0, 0), up, [(base, .437), (h, .39)], skin, 12, True)
    for i in range(10):
        d = radial(tau*i/10)
        foot = .469*d if not wet else .432*d-.31*up
        p.stem(foot, .398*d+(h+.019)*up, .045, bark, 7, .031)
        if kind == "leaf":
            p.stem(.442*d+up*.225, .575*d+up*(h+.139), .056, oak, 6, .012)
    door(p, .414, base, bark, kind == "leaf")
    for i in range(3):
        rise = .148 if kind == "leaf" else .125
        y = h+i*rise
        r = (.588, .433, .281)[i]
        turned(p, (0, y, 0), up, [(-.042, r*.971), (0, r), (rise, r-.194)], roof*(.776+.143*i), 14, True)
        for j in range(14):
            d = radial(tau*(j+i*.5)/14)
            a = d*r+up*y
            b = d*(r-.194)+up*(y+rise)
            if wet:
                p.stem(a-.061*up, b, .023, roof*p.rng.uniform(.66, 1.23), 4, .012)
            elif kind == "leaf":
                v = vec([-d[2], 0, d[0]])
                p.face([a+d*.039-.053*up, a+.117*v, b+.012*up, a-.117*v],
                       roof*p.rng.uniform(.69, 1.4))
            elif j%2 == 0:
                p.stem(a, b, .017, dark, 5)
    turned(p, (0, h, 0), up, [(.306, .152), (.436, .085), (.504, .023)], bark, 9, True)
    if kind == "hide":
        for s in (-1, 1):
            p.stem((-.14*s, h+.166, 0), (.137*s, h+.62, 0), .031, oak, 6, .023, True)
            p.stem((.19*s, base, .416), (.226*s, .42, .418), .061, bone, 6, .009)
    if wet:
        for i in range(7):
            p.tuft(radial(.66+i*.304)*.559+up*(h-.072), [.052, .061, .044], bone, 6, 3)


def workyard(p, style):
    kind = style.crown
    if kind == "slate":
        for x, z in ((-.145, .64), (.199, .717), (.042, .953)):
            p.box(x, .018, z, .262, .192, .216, oak)
            for off in (-.11, .11):
                p.box(x+off, .012, z, .028, .223, .236, dark)
            for i in range(8):
                p.tuft((x+(i%3-1)*.063, .224, z+(i//3-1)*.061), [.042]*3, red, 6, 3)
        p.fence((-.998, 0, .982), (-.342, 0, .982), .285, 3)
    elif kind == "dome":
        for i in range(3):
            p.stem(radial(i*tau/3)*.255+vec([0, 0, .596]), (0, .443, .596), .031, oak, 6)
        turned(p, vec([0, .443, .596]), vec([.8, .36, .48]),
               [(-.28, .054), (.119, .086), (.224, .104), (.225, .129), (.322, .129)], brass, 12, True)
        p.box(.438, .019, .928, .18, .279, .18, paint(style.wall))
        p.hoop(vec([.438, .319, .928]), .172, .021, brass)
    elif kind == "vent":
        courses(p, 0, .642, 0, .585, .44, .274, paint(style.foot), 3)
        p.box(0, .274, .642, .517, .018, .342, vec([.65, .093, .017]))
        for i in range(17):
            p.tuft((p.rng.uniform(-.21, .21), .305, p.rng.uniform(.545, .767)),
                   [.059]*3, shade, 5, 2)
        for s in (-1, 1):
            p.stem((.355*s, 0, .648), (.355*s, .534, .648), .033, iron, 6)
        beam(p, (-.413, .504, .648), (.413, .504, .648), .053, .056, brass)
    elif kind == "reed":
        for i in range(11):
            p.box(0, .148, .06+i*.098, .644, .067, .093, oak*p.rng.uniform(.76, 1.22))
        for x in (-.271, .271):
            p.stem((x, -.326, .902), (x, .698, .902), .031, bark, 7, cap=True)
        p.box(0, .646, .902, .645, .039, .05, oak)
        for i in range(6):
            x = -.211+i*.082
            p.tuft((x, .527, .902), [.033, .114, .047], vec([.32, .402, .422]), 7, 4)
            p.face([(x, .461, .902), (x-.043, .381, .902), (x+.043, .381, .902)], iron)
    elif kind == "hide":
        p.fence((-.717, 0, 1.064), (.743, 0, 1.064), .226)
        for s in (-1, 1):
            p.fence((.37*s, 0, .36), (.37*s, 0, 1.064), .256, 3)
        for i in range(3):
            p.tuft((-.168+i*.163, .135, .68), [.125, .124, .185], straw*.59)
    elif kind == "leaf":
        for i in range(7):
            p.stem((-.357, .093+.106*(i//3), .537+i%3*.122), (.357, .093+.106*(i//3), .537+i%3*.122),
                   .061, oak, 8, cap=True)
        for s in (-1, 1):
            p.stem((.316*s, 0, .482), (.343*s, .37, .482), .036, bark, 6)
            for i in range(5):
                root = vec([s*(.612+.117*i), .026, .898])
                for j in range(4):
                    spray(p, root, radial(j*2.4)+up*1.41, p.rng.uniform(.116, .247), leaf)
    elif kind == "needle":
        p.box(0, .03, .633, .53, .197, .456, dark)
        for i in range(9):
            a = vec([(i%3-1)*.142, .216, .63+(i//3-1)*.125])
            p.stem(a, a+up*p.rng.uniform(.101, .25)+radial(i)*.055,
                   .083, vec([.259, .11, .322]), 5, .009)
        for x in (-.262, .262):
            p.box(x, .01, .633, .051, .269, .49, iron)
    else:
        p.fence((-.946, 0, 1.02), (.445, 0, 1.02), .26, 9)
        for i in range(4):
            p.box((i%2-.5)*.286, .021+(i//2)*.126, .549, .263, .121, .522,
                  paint(style.trim)*(.81+.116*i))
        p.box(.64, 0, .996, .311, .385, .18, paint(style.wall))


# (anchor x, depth, scale, facing angle). Keep a usable yard on the south side.
YARDS = {
    "slate": ((-.17, -.57, 1.16, -.09), (-.83, .23, .68, .59), (.737, .156, .82, -.42)),
    "dome": ((.036, -.58, 1.183, 0), (-.793, .292, .72, .386), (.798, .292, .72, -.386)),
    "steeple": ((-.42, -.518, 1.27, .01), (.658, -.548, .761, -.09), (.714, .283, .64, -.4)),
    "vent": ((.31, -.54, 1.18, -.07), (-.707, -.431, .78, .074), (-.78, .36, .614, .481)),
    "needle": ((-.181, -.529, 1.14, -.146), (-.754, .326, .572, .43), (.684, .161, .844, -.571)),
    "leaf": ((-.278, -.564, 1.17, .18), (.828, -.194, .716, -.63), (-.834, .336, .673, .316)),
    "hide": ((.023, -.566, 1.217, .101), (-.842, .066, .739, .771), (.833, .173, .712, -.816)),
    "reed": ((.338, -.544, 1.021, -.109), (-.676, -.252, .806, .174), (.711, .426, .644, -.641)),
}


def details(p, style, tall):
    """Regional roof structures, eaves, downbraces and recessed side openings."""
    kind = style.crown
    y = .69 if tall else .56
    trim, stone, roof = map(paint, (style.trim, style.foot, style.roof))
    if kind in ("reed", "leaf", "hide"):
        base = .255 if kind == "reed" else .118 if kind == "leaf" else .053
        y = base+(.524 if tall else .391)
        for i in range(16):
            d = radial(i*tau/16)
            if kind == "leaf":
                tip = d*.721+up*(y+.057*sin(i))
                knee = d*.394+up*(y+.213)
                p.stem(knee, tip, .031, bark, 5, .012)
                spray(p, tip, d-up*.71, .174, leaf, 10)
                p.stem(d*.361+up*.37, d*.564, .046, dark, 6, .018)
            elif kind == "reed":
                for j in range(4):
                    a = radial((i+j*.25)*tau/16)
                    p.stem(a*.384+up*(y+.125), a*.608+up*(y-p.rng.uniform(.049, .167)),
                           .02, straw*p.rng.uniform(.26, .63), 4, .013)
                p.stem(d*.487-up*.228, d*.412+up*.389, .038, dark, 6, .027)
            else:
                p.stem(d*.589+up*(y+.016), d*.691, .014, rope*.49, 4)
                p.stem(d*.686, d*.669+up*.138, .031, bark, 5, .016, True)
                p.stem(d*.565+up*y, d*.121+up*(y+.373), .019, dark, 5, .009)
        if kind == "hide":
            for i in range(3):
                p.hoop(up*(y-.094-.053*i), .428, .023, bark, 16)
        return
    for s in (-1, 1):
        for j in range(3):
            z = (j-1)*.201
            p.box(.459*s, .267, z, .026, .193, .098, shade)
            p.box(.482*s, .247, z, .055, .029, .146, stone)
            if kind == "slate":
                beam(p, (s*.451, y-.184, z), (s*.546, y-.031, z), .041, .047, bark)
            else:
                for side in (-1, 1):
                    beam(p, (s*.471, .449, z+side*.063), (s*.471, .523, z), .026, .035, trim)
        if kind == "slate":
            beam(p, (s*.332, y, .363), (0, y+.279, .363), .036, .037, bark)
            beam(p, (s*.286, .178, .379), (s*.417, y-.083, .379), .052, .045, bark)
            for i in range(5):
                p.box(s*.519, y-.076, (i-2)*.191, .123, .052, .041, dark)
        elif kind == "steeple":
            for z in (-.267, .267):
                for i in range(4):
                    p.box(s*(.539-i*.021), .164*i, z, .156-i*.019, .167, .166, stone)
                p.stem((s*.488, .649, z), (s*.476, 1.058, z), .092, roof, 5, .012)
        elif kind == "dome":
            for j in range(4):
                z = (j-1.5)*.216
                p.stem((s*.503, .053, z), (s*.503, y, z), .029, trim, 7, .021)
                p.box(s*.503, y-.083, z, .094, .066, .094, stone)
            if tall:
                tower = vec([s*.456, 0., -.322])
                turned(p, tower, up, [(0, .119), (.769, .09), (.799, .127),
                                       (.853, .089), (1.091, .019)], stone, 8, True)
        elif kind == "vent":
            # Cast-iron hoods with soot-dark throats.
            centre = vec([.292*s, y+.092, -.214])
            h = .411 if tall else .227
            turned(p, centre, up, [(0, .116), (h, .079), (h+.027, .107),
                                    (h+.091, .103), (h+.091, .068), (h-.061, .057)], iron, 8)
            for j in range(3):
                p.hoop(centre+up*(.039+.062*j), .106, .014, brass*.53, 10)
        elif kind == "needle":
            for z in (-.223, .223):
                a = vec([s*.593, 0., z])
                b = vec([s*.532, y*.86, z])
                p.stem(a, b, .077, stone, 6, .041)
                p.stem(b, vec([s*.31, y+.197, z]), .049, trim, 6, .029)
    if kind == "steeple" and tall:
        # A steep lantern with a capped, unlit belfry.
        for s in (-1, 1):
            for z in (-.117, .117):
                p.box(.117*s, y+.254, z, .057, .294, .057, stone)
        p.box(0, y+.526, 0, .377, .067, .377, trim)
        turned(p, up*(y+.563), up, [(0, .299), (.193, .137), (.579, .009)], roof, 4, True)


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for kind in ("haven", "inferno", "academy", "stronghold", "sylvan", "swamp-bestiary", "dungeon", "necropolis"):
        style = STYLES[kind]
        name = "village_"+kind.replace("-", "_")
        plot = Landscape("fen" if style.crown == "reed" else "roots", name)
        build = round_house if style.crown in ("leaf", "hide", "reed") else square_house
        for i, (x, z, scale, turn) in enumerate(YARDS[style.crown]):
            house = Plot(name+str(i))
            build(house, style, i == 0)
            details(house, style, i == 0)
            plot.add(house, vec([x, 0, z]), scale, turn)
        workyard(plot, style)
        for i in range(12):
            if len(plot.faces)+90 > 10000:
                break
            pos = radial(i*2.4)*plot.rng.uniform(.844, 1.119)
            grass(plot, pos, plot.rng.uniform(.083, .229))
            if style.crown != "reed":
                scree(plot, pos, .114, 5)
        plot.finish(1)
        # Villages can rotate 15 degrees either way at the largest editor size.
        limit = max(max(abs(x)+.259*abs(z), abs(z)+.259*abs(x)) for (x, _, z), *_ in plot.vertices)
        scale = 1.342/limit
        plot.vertices = [(point*scale, n, uv, tint) for point, n, uv, tint in plot.vertices]
        export(plot, folder, name, 10000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
