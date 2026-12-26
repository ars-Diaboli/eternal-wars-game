"""Regional pit heads, saw sheds and freestanding workshops. Y up, +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from faction_villages import STYLES, brass, paint, shade
from farm_scenery import Plot, bark, dark, export, iron, leaf, oak, rope, straw, vec
from landscape_finish import Landscape, grass, scree, spray
from rural_vehicles import beam, turned, up
from scenery_parts import unit

FACTIONS = tuple(key for key in STYLES if key not in ("conflux", "dragon-utopia"))


def profile(kind):
    """Cross section from left eave to right, relative to the lintel."""
    if kind == "dome":
        return [(cos(a), .465*sin(a)) for a in (i*tau/16 for i in range(8, -1, -1))]
    if kind == "leaf":
        return [(-1, .148), (-.68, .064), (-.36, .171), (0, .493), (.36, .171), (.68, .064), (1, .148)]
    if kind == "hide":
        return [(-1, 0), (-.48, .074), (0, .301), (.48, .074), (1, 0)]
    if kind == "steeple":
        return [(-1, 0), (-.72, .051), (-.72, .179), (-.431, .179), (-.431, .321),
                (.431, .321), (.431, .179), (.72, .179), (.72, .051), (1, 0)]
    if kind == "vent":
        return [(-1, 0), (-.73, .02), (-.608, .174), (.608, .174), (.73, .02), (1, 0)]
    return [(-1, 0), (0, {"slate": .448, "needle": .553, "reed": .482}[kind]), (1, 0)]


def roof_detail(p, kind, ribs, w, y, back, front, roof, trim, gallery, ruined):
    """Split the roof into courses, retaining only supported runs on a wreck."""
    ridge = max(h for _, h in ribs)
    for side in (-1, 1):
        a = back if not ruined or side > 0 else back+.51*(front-back)
        b = front if not ruined or side < 0 else back+.49*(front-back)
        # Fascia with exposed purlin ends and a distinct drip line.
        height = y+ribs[0][1]
        beam(p, (side*w, height-.037, a), (side*w, height-.037, b+.061), .051, .089, trim*.54)
        count = 3 if gallery else 7
        for i in range(count):
            z = a+(b-a)*(i+.5)/count
            beam(p, (side*(w-.174), height-.041, z), (side*(w+.062), height-.073, z),
                 .047, .057, bark)
        if kind in ("reed", "slate", "needle"):
            courses = 5 if kind == "reed" else 4
            for j in range(courses):
                t = (j+.52)/courses
                level = y+t*ridge+.038
                n = (3+j%2) if not gallery else 1
                for k in range(n):
                    lo = a+(b-a)*k/n
                    hi = lo+(b-a)/n
                    x = w*side*(1-t)
                    beam(p, (x, level, lo), (x, level, hi-.004), .036, .032,
                         roof*p.rng.uniform(.53, 1.18))
        if kind in ("steeple", "needle", "vent"):
            x = side*(w-.081)
            for z in ([front-.096] if gallery else [back+.129, front-.096]):
                if ruined and z > 0 and side > 0:
                    continue
                foot = vec([x, y-.127, z])
                turned(p, foot, up, [(0, .073), (.231, .089), (.283, .067), (.527, .008)],
                       trim, 5)
        elif kind == "leaf":
            foot = vec([side*(w-.128), y-.112, front-.109])
            end = foot+vec([side*.236, .414, .023])
            p.stem(foot, end, .074, oak, 6, .012)
            spray(p, (foot+end)*.5, vec([side, -.4, .44]), .203, leaf)
        elif kind == "hide":
            beam(p, (side*(w-.081), y-.18, front-.134),
                 (-side*.159, y+ridge+.139, front-.134), .058, .072, bark)
            for i in range(4):
                t = i*.19+.16
                p.stem((side*w*t, y+ridge*(1-t)-.039, a),
                       (side*w*t, y+ridge*(1-t)-.039, b), .021, rope, 4)
    if kind == "dome":
        turned(p, vec([0., y+ridge-.046, back+.177]), up,
               [(0, .114), (.067, .092), (.113, .032), (.193, .009)], brass*.61, 6)
    elif kind in ("reed", "slate", "needle", "leaf"):
        beam(p, (0, y+ridge+.021, back-.041), (0, y+ridge+.021, front+.051),
             .086, .064, roof*.62)
    if ruined:
        # One broken rafter still hangs at the back. Do not mask the track.
        beam(p, (0, y+ridge, back+.102), (-w*.83, y-.327, back+.296), .054, .063, bark)


def canopy(faction, ruined=False, gallery=False):
    """The same canopy spans the working track, the blade or a yard bench."""
    fabric = STYLES[faction]
    kind = fabric.crown
    wall, foot, trim, roof = (paint(t) for t in (fabric.wall, fabric.foot, fabric.trim, fabric.roof))
    p = Plot(faction)
    y = .907 if gallery else .933
    z = .15 if gallery else .487
    w = .642 if gallery else .738
    back = -.471 if gallery else -.58
    forward = vec([0., 0., 1.])
    ribs = profile(kind)

    for s in (-1, 1):
        for d in ([z] if gallery else [back+.085, z]):
            x = s*(w-.144)
            if kind in ("leaf", "hide", "reed"):
                p.stem((x+s*.065, .018, d), (x, y+.059, d), .071, oak, 7, .049, True)
                p.stem((x, .522, d), (x-s*.194, y-.028, d), .037, bark, 6)
                for j in range(3):
                    p.hoop(vec([x, .687+j*.037, d]), .076, .017, rope, 8)
            else:
                for i in range(5):
                    a = .199 if i in (0, 4) else .16
                    p.box(x, i*y/5, d, a, y/5-.004, a, foot if not i else wall*(.79+.1*(i%3)))
            if kind == "slate":
                beam(p, (x, .57, d+.076), (x-s*.226, y-.031, d+.076), .078, .074, oak)
        if not gallery:
            p.box(s*(w-.144), y-.063, (z+back)/2, .093, .082, z-back+.095, bark)
    p.box(0, y-.078, z, w*1.956, .097, .152, trim if kind in ("dome", "steeple") else dark)
    if kind in ("slate", "dome", "needle"):
        # Half arch or pointed arch, with the opening left clear for the cart.
        for s in (-1, 1):
            prev = vec([s*(w-.19), y-.422, z+.091])
            for i in range(1, 6):
                a = i*tau/20
                end = vec([s*(w-.19)*cos(a), y-.422+.438*(i/5 if kind == "needle" else sin(a)), z+.091])
                beam(p, prev, end, .105, .092, trim if i%2 else wall)
                prev = end

    # Short bays expose broken rafters on abandoned sites. Leave the far rib standing.
    for j in range(4):
        dz = (z+.136-back)/4
        rear = back+j*dz
        for i, ((u, h), (v, k)) in enumerate(zip(ribs, ribs[1:])):
            a, b = vec([w*u, y+h, rear]), vec([w*v, y+k, rear])
            if ruined and ((u >= 0 and j >= 2) or (v <= 0 and j == 1)):
                if j == 2:
                    beam(p, a, b, .053, .061, bark)
                continue
            # A four-sided plank with its grain running down the slope.
            beam(p, a+forward*dz*.5, b+forward*dz*.5, dz+.007, .063, roof*p.rng.uniform(.73, 1.08))
            if j in (0, 3) or kind == "dome":
                edge = forward*(dz if j else 0)
                beam(p, a+edge, b+edge, .044, .079, brass if kind in ("dome", "vent") else trim)
    roof_detail(p, kind, ribs, w, y, back, z+.136, roof, trim, gallery, ruined)
    if kind == "vent":
        for s in (-1, 1):
            if ruined and s > 0:
                continue
            a = vec([s*.286, y+.15, -.141])
            p.stem(a, a+vec([s*.103, .344, .038]), .126, brass, 8, .087)
            p.stem(a+vec([s*.103, .344, .038]), a+vec([s*.116, .406, .043]), .112, shade, 8, .092, True)
    elif kind == "needle":
        for s in (-1, 1):
            p.stem((s*.537, y+.014, z), (s*.612, y+.356, z), .079, trim, 5, .006, True)
    elif kind == "reed":
        for i in range(9 if not ruined else 5):
            x = (i-4)*.141
            p.stem((x, y+.463-.482*abs(x)/w, z+.113),
                   (x+.023, y+.316-.482*abs(x)/w, z+.191), .043, straw*.69, 5, .017)
    if ruined:
        beam(p, (-w+.099, .098, z+.184), (w-.12, .742, z+.187), .086, .062, bark)
    return p


def yard_details(p, faction):
    """Local trade equipment on the open side of the bench."""
    for side in (-1, 1):
        foot = vec([side*.601, 0, -.329*side])
        scree(p, foot, .173, 14)
        if faction not in ("inferno", "dungeon"):
            grass(p, foot, .211, 24)
        for i in range(3):
            beam(p, (side*.524, .228+i*.081, -.516), (side*.524, .224+i*.081, .179),
                 .039, .077, bark*(.91+i*.132))
    if faction in ("haven", "inferno"):
        # Tongs and a cross-peen hammer beside the hearth.
        for s in (-1, 1):
            beam(p, (.041+s*.041, .399, .222), (.041-s*.023, .409, -.146), .017, .019, iron)
            beam(p, (-.109, .243, s*.41+.061), (-.109, .374, s*.123), .049, .041, dark)
        beam(p, (.17, .409, .179), (.466, .403, .126), .027, .036, oak)
        p.box(.404, .401, .137, .061, .067, .144, iron)
        for i in range(11):
            p.tuft((-.34+.132*sin(i), .167, .452+.142*cos(i)), [.082, .076, .073], shade, 5, 3)
        p.hoop(vec([-.341, .198, .454]), .236, .023, iron, 12)
        for x in (-.406, -.178):
            p.box(x, 1.343, -.242, .065, .116, .266, iron)
        p.box(-.292, 1.459, -.242, .371, .048, .376, dark)
    elif faction == "stronghold":
        for y in (.238, .369):
            p.hoop(vec([.336, y, .501]), .191, .033, bark, 14)
            for i in range(8):
                a = i*tau/8
                p.stem((.336, y, .501), (.336+.177*cos(a), y, .501+.177*sin(a)), .016, oak, 5)
        p.stem((.336, .138, .501), (.336, .424, .501), .052, iron, 8, cap=True)
    elif faction == "sylvan":
        for i in range(10):
            x = -.577+.122*i
            spray(p, vec([x, .881, .249]), vec([.36*sin(i), -.31, .213]),
                  p.rng.uniform(.171, .359), leaf)
        for i in range(12):
            p.stem((.532, .098, -.304+i*.027), (.663, .768+.124*sin(i), -.337+.047*i),
                   .021, oak, 5, .012)
    elif faction == "swamp-bestiary":
        for i in range(39):
            x = -.581+i*.031
            p.stem((x, .839-.076*cos(i), .331), (x+.014, 1.242, -.183),
                   .021, straw*p.rng.uniform(.41, .98), 4, .013)
        for i in range(3):
            x = .623-.021*i
            turned(p, vec([x, 0, -.432+i*.321]), up,
                   [(0, .079), (.248, .143), (.298, .139), (.299, .115), (.102, .084)], rope, 10)
    elif faction == "academy":
        origin = vec([-.187, .586, .039])
        for i in range(3):
            angle = i*1.04
            axis = vec([sin(angle), .221, cos(angle)])
            turned(p, origin, unit(axis),
                   [(-.013, .158), (.013, .161), (.013, .144), (-.013, .144)], brass, 14)
        p.stem(origin-up*.186, origin+up*.212, .014, brass, 8)
    else:
        for i in range(6):
            p.box(-.457+i*.062, .397, .041, .051, .067+.093*(i%3), .132, shade)
        if faction == "necropolis":
            for i in range(3):
                x = .529+.071*i
                p.box(x, .033, -.18, .066, .368+.134*i, .287, paint(STYLES[faction].wall))
                p.box(x, .393+.134*i, -.18, .086, .074, .312, dark)
        else:
            for i in range(14):
                x = -.617+.091*i
                p.stem((x, .848, .224), (x*.953, .745-.143*cos(i)**2, .243),
                       .043, iron, 5, .005)


def workshop(faction):
    p = Landscape("pasture", faction)
    p.add(canopy(faction), vec([0., 0., -.215]), .875)
    for i in range(9):
        p.box((i-4)*.125, 0, -.562, .122, .838, .074, oak*(.76+.18*(i%3)))
    for x in (-.496, 0, .496):
        p.box(x, 0, .071, .118, .092, 1.353, dark)
    for i in range(9):
        p.box(0, .083, -.496+i*.144, p.rng.uniform(1.156, 1.279), .045, .139, oak*p.rng.uniform(.63, 1.21))
    for side in (-1, 1):
        for z in (-.182, .134):
            p.box(side*.369, .128, z, .093, .219, .082, bark)
        beam(p, (side*.493, .158, -.551), (side*.481, .783, .199), .068, .089, oak)
        p.box(side*.39, .186, -.022, .064, .052, .426, dark)
    for i in range(3):
        p.box(0, .343, -.18+.162*i, 1.011, .047, .159, oak*1.41)
    if faction in ("haven", "inferno"):
        # Iron tyre blanks cooling beside the anvil.
        for j in range(4):
            p.hoop(vec([.296, .164+j*.062, .486]), .206, .036, iron)
        for i in range(6):
            p.box(-.292, .392+.147*i, -.242, .27, .146, .288, paint(STYLES[faction].wall)*(.69+.19*(i%2)))
        p.box(-.292, 1.271, -.242, .33, .083, .342, iron)
        p.box(-.278, .391, .016, .322, .063, .277, vec([.76, .115, .018]))
        for i in range(13):
            p.tuft((p.rng.uniform(-.39, -.13), .468, p.rng.uniform(-.064, .139)), [.043]*3, shade, 5, 2)
        p.stem((.276, .396, .031), (.276, .539, .031), .091, iron)
        p.box(.276, .525, .031, .307, .089, .129, iron)
        p.stem((.419, .572, .031), (.572, .582, .031), .065, iron, 6, .014)
    elif faction in ("sylvan", "stronghold"):
        for i in range(8):
            z = .426+.122*(i%2)
            p.stem((-.561, .196+.119*(i//2), z), (.167, .196+.119*(i//2), z), .064, oak, 8, cap=True)
        for i in range(3):
            p.hoop(vec([.332, .19+i*.097, .51]), .126, .037, rope)
    elif faction == "swamp-bestiary":
        for i in range(8):
            p.stem(((i-4)*.124, .168, .512), ((i-4)*.124, .596, .512), .02, bark, 5)
        for i in range(6):
            p.stem((-.544, .214+i*.061, .521), (.443, .214+i*.061, .521), .021, rope, 6)
    else:
        for i in range(6):
            p.box((i%3-1)*.25, .138+.087*(i//3), .517, .239, .086, .212, paint(STYLES[faction].trim))
        if faction == "necropolis":
            for j in range(3):
                p.hoop(vec([-.136, .429+j*.067, -.022]), .161, .036, iron)
        if faction == "academy":
            for j in range(3):
                p.hoop(vec([-.214, .416+j*.057, .026]), .173, .022, brass)
            turned(p, vec([.259, .428, .062]), up, [(0, .126), (.065, .057), (.279, .123)], brass, 9, True)
        else:
            for j in range(4):
                p.stem((-.312+.165*j, .396, .041), (-.229+.165*j, .645, .023), .042, iron, 6, cap=True)
    yard_details(p, faction)
    p.finish(.966)
    return p


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for faction in FACTIONS:
        export(workshop(faction), folder, "workshop_"+faction.replace("-", "_"), 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
