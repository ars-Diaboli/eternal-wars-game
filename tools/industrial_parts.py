"""Regional pit heads, saw sheds and freestanding workshops. Y up, +Z front."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from faction_villages import STYLES, billets, brass, courses, hearth, paint, settle, shade, telescope
from farm_scenery import Plot, bark, dark, export, iron, leaf, oak, rope, straw, vec
from landscape_finish import Landscape, grass, scree, spray
from rural_vehicles import beam, turned, up, wheel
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


def roof_detail(p, kind, ribs, w, y, back, front, roof, trim, gallery, ruined, mine):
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
            # On mine roofs the crossed spars sit on the outer face of the hide.
            z = b+.028 if mine else front-.134
            beam(p, (side*(w-.081), y-.18, z),
                 (-side*.159, y+ridge+.139, z), .058, .072, bark)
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


def canopy(faction, ruined=False, gallery=False, *, mine=False):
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
    roof_detail(p, kind, ribs, w, y, back, z+.136, roof, trim, gallery, ruined, mine)
    if kind == "vent":
        for s in (-1, 1):
            if ruined and s > 0:
                continue
            a = vec([s*.286, y+.15, -.141])
            if mine:
                # A flashed flue with a recessed throat rather than a solid post.
                turned(p, a, up, [(0, .144), (.064, .14), (.084, .103),
                                  (.284, .088), (.297, .116), (.349, .116), (.349, .071)], brass, 8)
                turned(p, a, up, [(.349, .071), (.263, .069)], shade, 8, caps=True)
            else:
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


# Width and height in cells at the authored fit. Each bay retains the 1.472 deep plot.
SHOP_SIZE = {
    "slate": (1.505, 1.460), "vent": (1.509, 1.460), "dome": (1.552, 1.308),
    "steeple": (1.472, 1.141), "needle": (1.531, 1.324), "hide": (1.513, 1.194),
    "reed": (1.473, 1.255), "leaf": (1.548, 1.265),
}


def shelter(p, faction):
    """Add the trade-specific roof and back wall to the same bays as the working mines."""
    style = STYLES[faction]
    kind = style.crown
    bay = canopy(faction)
    roof, foot, wall = map(paint, (style.roof, style.foot, style.wall))
    # Glazed ridge tiles, bundled reeds or weighted hide seams follow the actual pitches.
    for side in (-1, 1):
        if kind in ("slate", "reed", "needle"):
            height = max(y for _, y in profile(kind))
            for j in range(5):
                count = 9 if kind == "reed" else 6
                for i in range(count):
                    t = j/5
                    lo = (i+.5)/count*1.21-.58
                    start = vec([side*.738*(1-t), .933+height*t, lo])
                    end = start+vec([-.169*side, height*.23, 0])
                    tone = roof*bay.rng.uniform(.68, 1.44)
                    if kind == "reed":
                        bay.stem(start+vec([side*bay.rng.uniform(.03, .097), -.027, 0]),
                                 end+up*.046, .078, tone, 7, .049)
                    else:
                        beam(bay, start+vec([.036*side, .049, 0]), end+up*.034,
                             .198, .055, tone)
            beam(bay, (0, 1.011+height, -.636), (0, 1.011+height, .682), .121, .083, roof*1.41)
        elif kind == "hide":
            for j in range(5):
                z = -.51+j*.269
                bay.stem((side*.682, .948, z), (side*.35, 1.038, z), .017, dark, 5)
                bay.stem((side*.35, 1.038, z), (0, 1.277, z), .016, dark, 5)
                bay.stem((side*.682, .948, z), (side*.864, .016, z-.034), .012, rope*.58, 4)
                bay.stem((side*.864, 0, z-.034), (side*.838, .156, z-.032), .028, bark, 5, cap=True)
        elif kind == "leaf":
            for j in range(6):
                z = -.53+.213*j
                root = vec([0, 1.477, z])
                elbow = vec([.454*side, 1.041, z+.028])
                tip = vec([.821*side, 1.125+sin(j)*.047, z-.032])
                bay.stem(root, elbow, .036, oak, 6, .05)
                bay.stem(elbow, tip, .052, bark, 6, .017)
                for k in range(5):
                    start = root+(elbow-root)*(.145*k)+up*.021
                    end = start+(elbow-root)*.285
                    v = vec([0, 0, .107])
                    crest = start+vec([.029*side, .051, 0])
                    point = end+vec([.042*side, .046, 0])
                    bay.face([start-v, crest, point, end-v], roof*1.62)
                    bay.face([crest, start+v, end+v, point], roof*bay.rng.uniform(.94, 1.53))
                spray(bay, tip, vec([side*.32, -1, .34]), .209, leaf, 8)
        elif kind in ("steeple", "vent"):
            for j in range(4):
                z = .54-.319*j
                bay.box(side*(.193 if kind == "vent" else .159), 1.107 if kind == "vent" else 1.254, z,
                        .379 if kind == "vent" else .314, .065, .31, roof*bay.rng.uniform(.69, 1.38))
            if kind == "steeple":
                for j in range(7):
                    bay.box(side*.434, 1.109, .527-.174*j, .204, .045, .171, foot*bay.rng.uniform(.8, 1.62))
        if kind == "dome":
            for j in range(3):
                x = (.712-.085*j)*side
                beam(bay, (x, .961+j*.105, -.58), (x, .961+j*.105, .62), .033, .031, brass*.71)
    if kind in ("slate", "steeple", "dome", "vent", "needle"):
        courses(bay, 0, -.489, 0, 1.193, .164, .91, wall*.71, 5)
        for s in (-1, 1):
            # Spalled plinth blocks at the load-bearing corners.
            for i in range(3):
                bay.box(s*.594, .121*i, .498, .294-i*.041, .115, .271-i*.027, foot*(.87+.28*i))
            if kind in ("slate", "dome", "needle"):
                bay.box(s*.525, .348, .551, .209, .248, .143, wall*.74)
                bay.box(s*.525, .547, .551, .242, .068, .201, wall)
                # Tie the exposed arch to the roof truss above it.
                for j in range(3):
                    x = .182+.114*j
                    y = (.946-.807*x if kind == "needle" else .511+.438*(1-(x/.548)**2)**.5)
                    beam(bay, (s*x, y, .577), (s*x, .972, .577), .057, .065, foot)
    else:
        for i in range(6):
            bay.box(0, .125*i, -.492, 1.182, .121, .069, oak*bay.rng.uniform(.63, 1.04))
        for s in (-1, 1):
            beam(bay, (.54*s, .049, -.396), (.54*s, .894, .402), .059, .082, bark)
    # The canopy is shallower on trades with exposed outdoor work.
    scale = .745 if kind in ("hide", "needle", "reed") else .817
    p.add(bay, vec([0, .088 if kind == "reed" else 0, -.259]), scale)


def smithy(p, furnace):
    if furnace:
        # A tapered, banded blast furnace. Short stepped channels feed ingot moulds.
        centre = vec([-.298, 0., -.235])
        turned(p, centre, up, [(0, .304), (.48, .287), (.657, .231), (1.32, .153),
                                (1.372, .186), (1.435, .189), (1.435, .139), (1.234, .111)],
               paint("704d40"), 10)
        for y, r in ((.312, .301), (.66, .238), (1., .211), (1.247, .173), (1.372, .193)):
            turned(p, centre+y*up, up, [(0, r), (.055, r-.006)], iron, 10)
        # A separate soot-dark lining inside the open vent of the shared canopy.
        nozzle = vec([.329, 1.094, -.218])
        axis = unit(vec([.103, .344, .038]))
        turned(p, nozzle, axis, [(-.126, .094), (.106, .079), (.124, .096), (.168, .091),
                                 (.168, .067), (.119, .062)], iron, 10)
        for i in range(4):
            x = -.511+.19*i
            p.box(x, 0, .481, .173, .109, .461, paint("563f34"))
            p.box(x, .109, .481, .106, .012, .384, iron)
            p.box(x, .121, .512, .079, .008, .29, vec([.34, .058, .009]) if i < 2 else shade)
            beam(p, (-.294, .263, .114), (x, .097, .347), .073, .046, iron)
        p.box(-.29, .208, .048, .278, .147, .117, shade)
        p.box(-.29, .214, .116, .183, .079, .035, vec([.87, .116, .013]))
        crucible = vec([.366, 0, .448])
        turned(p, crucible, up, [(0, .17), (.236, .228), (.277, .219), (.277, .171), (.039, .135)], iron, 11)
        p.hoop(crucible+up*.206, .216, .025, brass*.54, 11)
        for i in range(16):
            p.tuft(crucible+vec([.121*sin(i), .183+.058*sin(i*8), .123*cos(i)]),
                   [.076, .093, .081], shade*p.rng.uniform(.71, 2.67), 6, 3, .32)
        return
    # Bond the stack into the brick forge. Flue cap, iron cowl and tooth courses.
    stone = paint("8b6a51")
    courses(p, -.265, -.168, 0, .481, .748, .285, stone, 3)
    courses(p, -.265, -.326, .285, .301, .289, 1.031, stone, 9)
    for y, w in ((1.071, .361), (1.249, .386), (1.379, .409)):
        p.box(-.265, y, -.326, w, .054, w, stone*.59)
    for s in (-1, 1):
        p.box(-.265+.107*s, 1.299, -.326, .042, .088, .197, iron)
    hearth(p, vec([-.265, .285, .007]), .435, .355)
    # Tongs and cross-peen hammer beside the anvil, out in the daylight.
    block = vec([.257, 0, .385])
    turned(p, block, up, [(0, .196), (.188, .171), (.253, .183)], oak, 11, True)
    p.hoop(block+.178*up, .175, .022, iron, 11)
    turned(p, block+up*.257, up, [(0, .137), (.067, .071), (.148, .089)], iron, 7, True)
    p.box(.231, .396, .385, .364, .079, .173, iron)
    p.stem((.416, .432, .385), (.572, .456, .385), .07, iron, 7, .008)
    beam(p, (.291, .511, .419), (.184, .387, .689), .028, .028, rope*.83)
    p.box(.291, .469, .419, .145, .063, .056, iron)
    for s in (-1, 1):
        beam(p, (-.241+s*.038, .362, .047), (-.249-s*.033, .316, .408), .026, .019, iron)
    tub = vec([-.355, 0, .476])
    turned(p, tub, up, [(0, .171), (.198, .21), (.198, .183), (.126, .18)], bark, 12, True)
    for y in (.057, .163):
        p.hoop(tub+up*y, .174+.215*y, .014, iron, 12)
    p.stem(tub+up*.119, tub+up*.132, .179, paint("42484b"), 12, cap=True)


def lapidary(p):
    # A raked ore grizzly. Rough stone at the top, low trough and sorted shards below.
    for side in (-1, 1):
        x = .336*side
        beam(p, (x, .601, -.254), (x, .173, .566), .07, .107, bark)
        p.box(x, 0, -.218, .075, .571, .088, dark)
        p.box(x, 0, .426, .086, .227, .101, oak)
    for i in range(10):
        x = (i-4.5)*.064
        beam(p, (x, .571, -.254), (x, .143, .566), .027, .035, iron)
    for z in (-.267, .309):
        p.box(0, .442-.52*z-.079, z, .738, .079, .07, oak)
    for i in range(24):
        z = p.rng.uniform(-.214, .389)
        a = vec([p.rng.uniform(-.244, .245), .466-.52*z, z])
        p.tuft(a, [.069, .065, .083], paint("927e9d") if i%4 == 0 else paint("524b51"), 6, 3, .34)
    for i in range(3):
        x = -.252+.252*i
        p.box(x, 0, .603, .239, .084, .216, bark)
        for j in range(5):
            a = vec([x+.068*sin(j), .074, .601+.051*cos(j)])
            d = unit(up+vec([.42*sin(j), 0, .59*cos(j)]))
            h = p.rng.uniform(.07, .152)
            turned(p, a, d, [(0, .043), (h*.75, .041), (h, .012)],
                   paint("765682")*(.59+.42*i), 5, True)


def mason(p):
    # Braced lifting frame with a drum and a two-point sling over a shaped stone.
    for s in (-1, 1):
        x = s*.379
        for z in (.224, .646):
            beam(p, (x, 0, z), (x, .798, .414), .067, .093, oak)
        beam(p, (x, .341, .281), (x, .344, .59), .039, .047, bark)
        p.box(x, .726, .415, .113, .141, .122, dark)
    beam(p, (-.523, .777, .415), (.492, .777, .415), .072, .077, iron)
    drum = vec([0, .779, .415])
    axis = vec([1., 0, 0])
    turned(p, drum, axis, [(-.261, .116), (-.215, .069), (.218, .069), (.256, .116)], bark, 12, True)
    for i in range(8):
        turned(p, drum+axis*(i-3.5)*.041, axis, [(-.019, .073), (.019, .079)], rope*.73, 10)
    p.stem((.481, .786, .415), (.481, .598, .513), .025, iron, 6)
    p.stem((.481, .598, .513), (.63, .598, .513), .039, oak, 7, cap=True)
    for s in (-1, 1):
        x = .165*s
        p.stem((x, .781, .479), (x, .362, .415), .019, rope, 5)
        for z in (.224, .606):
            p.stem((x, .362, .415), (x, .162, z), .018, rope, 5)
            p.stem((x, .162, z), (x, .071, z), .022, iron, 5)
    p.box(0, .052, .412, .509, .132, .354, paint("aca18e"))
    for i in range(4):
        p.box(-.213+i*.143, 0, -.19, .134, .264+.069*i, .471, paint("938e81")*(.71+.108*i))
    scree(p, vec([.51, 0, .351]), .172, 24)


def reed_worker(p):
    # Raised deck, loaded rack and open wicker traps. Keep all the fibres under the roof.
    for x in (-.437, .437):
        p.box(x, 0, -.039, .083, .089, 1.406, bark)
    for i in range(11):
        p.box(0, .086, -.602+i*.116, p.rng.uniform(1.178, 1.296), .051, .112, oak*p.rng.uniform(.63, 1.14))
    for i in range(4):
        x, z = .361-.287*i, .418+.075*cos(i*4)
        foot = vec([x, .137, z])
        h = .217+.055*i
        turned(p, foot, up, [(0, .083), (.56*h, .137), (.94*h, .112),
                             (h, .096), (h, .078), (.25*h, .083)], rope*.67, 11)
        for j in range(4):
            t = (.2+.2*j)
            p.hoop(foot+t*h*up, .121+.015*sin((t-.3)*tau), .012, bark, 11)
        for j in range(6):
            d = vec([sin(j*tau/6), 0., cos(j*tau/6)])
            p.stem(foot+d*.078, foot+d*.143+up*h*.6, .009, oak, 4)
            p.stem(foot+d*.143+up*h*.6, foot+d*.096+up*h, .009, oak, 4)
    for i in range(29):
        x = -.341+i*.024
        p.stem((x, .138, .154), (x-.046, .57+.107*cos(i), -.069), .017, straw*.59, 5, .012, True)
    beam(p, (-.386, .432, .019), (.361, .432, .019), .031, .057, oak)


def workshop(faction):
    p = Landscape("pasture", faction)
    kind = STYLES[faction].crown
    shelter(p, faction)
    if kind in ("slate", "vent"):
        smithy(p, kind == "vent")
    elif kind == "needle":
        lapidary(p)
    elif kind == "steeple":
        mason(p)
    elif kind == "dome":
        # A stepped survey terrace below the measuring bench.
        for i in range(2):
            for j in range(5):
                p.box((j-2)*.216, .084*i, .258-.067*i, .211, .082,
                      .921-.134*i, paint("9e9c92")*p.rng.uniform(.72, 1.17))
        telescope(p, vec([-.176, .168, .421]), (.836, .377, .401), .792)
        origin = vec([.317, .435, .381])
        turned(p, origin, up, [(-.272, .148), (-.239, .131), (-.053, .067), (0, .146)], brass*.61, 10, True)
        for i in range(3):
            a = i*1.02
            turned(p, origin+up*.172, unit(vec([sin(a), .238, cos(a)])),
                   [(-.014, .181), (.014, .181), (.014, .161), (-.014, .161)], brass, 16)
        p.stem(origin, origin+up*.391, .016, brass, 8, cap=True)
    elif kind == "hide":
        # A wheel upright on the axle, a second felloe lying on the chocks.
        for s in (-1, 1):
            beam(p, (-.159, .395, .259), (-.159+.208*s, .031, .208), .059, .082, oak)
            p.box(.324, 0, .337+.148*s, .428, .062, .066, dark)
        p.stem((-.159, .365, .177), (-.159, .365, .511), .051, iron, 8, cap=True)
        p.add(wheel(.573), vec([-.159, .365, .43]), .621)
        p.add(wheel(.573, True), vec([.328, .128, .342]), .427, .34)
    elif kind == "reed":
        reed_worker(p)
    else:
        # Drawhorse with a tilted shaving head, sawn poles and a coppiced stool.
        billets(p, vec([-.146, 0, .473]), 8, .811)
        for x in (-.259, .249):
            for s in (-1, 1):
                beam(p, (x, .293, .014), (x+s*.041, 0, .157*s), .049, .064, bark)
        p.box(0, .269, .024, .789, .071, .28, oak)
        beam(p, (.146, .072, .117), (-.036, .58, .094), .061, .07, bark)
        beam(p, (-.016, .498, -.077), (-.016, .498, .153), .061, .067, oak)
        for i in range(4):
            p.stem((-.453, .361, -.063+i*.041), (.353+.062*sin(i), .449, -.047+i*.043),
                   .027, rope*.76, 6, .019, True)
        root = vec([.532, 0, .293])
        p.stem(root, root+.239*up, .123, bark, 9, .084, True)
        for i in range(7):
            a = i*2.39
            tip = root + vec([.091+.121*sin(a), .602+.152*sin(i), .153*cos(a)])
            p.stem(root+.118*up, tip, .025, oak, 5, .008)
            spray(p, tip, tip-root, .157, leaf)
    for side in (-1, 1):
        root = vec([side*.539, 0., -.483*side])
        scree(p, root, .166, 12)
        if kind not in ("needle", "vent", "reed"):
            grass(p, root, .161, 17)
    settle(p, (*SHOP_SIZE[kind], 1.472))
    return p


def assemble(folder):
    folder.mkdir(exist_ok=True, parents=True)
    for faction in FACTIONS:
        export(workshop(faction), folder, "workshop_"+faction.replace("-", "_"), 6000)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
