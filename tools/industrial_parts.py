"""Regional pit heads, saw sheds and freestanding workshops. Y up, +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from faction_villages import STYLES, brass, paint, shade
from farm_scenery import Plot, bark, dark, export, iron, oak, rope, straw, vec
from rural_vehicles import beam, turned, up

FACTIONS = tuple(key for key in STYLES if key not in ("conflux", "dragon-utopia"))


def profile(kind):
    """Cross section from left eave to right, relative to the lintel."""
    if kind == "dome":
        return [(cos(a), .388*sin(a)) for a in (i*tau/16 for i in range(8, -1, -1))]
    if kind == "leaf":
        return [(-1, .081), (-.68, .067), (-.36, .144), (0, .404), (.36, .144), (.68, .067), (1, .081)]
    if kind == "hide":
        return [(-1, 0), (-.48, .074), (0, .301), (.48, .074), (1, 0)]
    if kind == "steeple":
        return [(-1, 0), (-.72, .051), (-.72, .179), (-.431, .179), (-.431, .321),
                (.431, .321), (.431, .179), (.72, .179), (.72, .051), (1, 0)]
    if kind == "vent":
        return [(-1, 0), (-.73, .02), (-.608, .174), (.608, .174), (.73, .02), (1, 0)]
    return [(-1, 0), (0, {"slate": .364, "needle": .492, "reed": .435}[kind]), (1, 0)]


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
            beam(p, a+forward*dz*.5, b+forward*dz*.5, dz+.007, .063, roof*(.822+.12*((i+j)%3)))
            if j in (0, 3) or kind == "dome":
                edge = forward*(dz if j else 0)
                beam(p, a+edge, b+edge, .044, .079, brass if kind in ("dome", "vent") else trim)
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
            p.tuft(((i-4)*.141, y+.404-.085*abs(i-4), z+.151), [.079, .092, .042], straw, 5, 2)
    if ruined:
        beam(p, (-w+.099, .098, z+.184), (w-.12, .742, z+.187), .086, .062, bark)
    return p


def workshop(faction):
    p = Plot(faction)
    p.add(canopy(faction), vec([0., 0., -.215]), .875)
    for i in range(9):
        p.box((i-4)*.125, 0, -.562, .122, .838, .074, oak*(.76+.18*(i%3)))
    p.box(0, 0, .071, 1.194, .087, 1.353, dark)
    for i in range(9):
        p.box(0, .083, -.496+i*.144, 1.204, .045, .141, oak)
    p.box(0, .129, -.019, .921, .213, .428, bark)
    p.box(0, .343, -.019, 1.011, .047, .493, rope)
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
    return p


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for faction in FACTIONS:
        export(workshop(faction), folder, "workshop_"+faction.replace("-", "_"), 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
