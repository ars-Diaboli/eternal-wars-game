"""Build fitted winter, wetland and volcanic scenery using shared stone and timber parts."""
import argparse
from math import cos, sin, tau
from pathlib import Path

from farm_scenery import export as timber_export, radial, vec
from habitat_obstacles import build as build_obstacle, scenery_catalog
from obstacle_fit import OBSTACLES
from landscape_finish import Landscape
from rock_weathering import weather
from rural_vehicles import beam, iron, rope, turned
from scenery_parts import unit, up
from stone_scenery import block, curtain, export
from terrain_formations import Formation, basalt, coal
from winter_detail import rime, winter

char, clinker = vec(coal), vec(basalt)


def reeds(p, x, z, height, colour, count=10):
    for i in range(count):
        d = radial(i*2.4)
        foot = vec([x, -.16 if p.tidal else 0., z])+d*p.rng.uniform(.012, .143)
        tip = foot+d*.064+up*(height*p.rng.uniform(.48, 1.16)-foot[1])
        p.stem(foot, tip, .019, colour*p.rng.uniform(.62, 1.4), 4, .005)
        if i%3 == 0:
            p.stem(tip-up*.1, tip+up*.04, .027, rope, 5, .017, True)


def tidal(p, kind):
    from tidal_detail import build
    build(p, kind)


def burnt_stump(p, x, z, height, thickness):
    """The bark has gone. Fluted mineral casts preserve the fibres and hollow broken crown."""
    from cinder_detail import join, lid, limb

    u = p.rng.uniform
    large = thickness > .08
    angle = u(0, tau)
    n = 16 if large else 9
    foot = vec([x, 0., z])
    lean = radial(angle)*height*.19
    fibres = [(i*tau/n, u(.71, 1.26), u(.61, 1.78)) for i in range(n)]
    crown = [u(-.18, .16)+.09*sin(3*a) for a, _, _ in fibres]
    last = []
    wood = vec([.096, .071, .054])*u(.67, 1.16)
    for h, width, colour in ((0, 1.62, char), (.21, 1.21, wood), (.46, .96, wood*.81),
                             (.74, .81, wood), (1., .73, wood*1.14),
                             (1., .42, wood*2.15), (.56, .26, char*.32)):
        ring = []
        for i, (a, r, _) in enumerate(fibres):
            centre = foot+lean*h+radial(angle+1.6)*sin(h*5)*thickness*.46
            rise = height*(h+(crown[i] if h == 1 else 0))
            ring.append(centre+up*rise+radial(a+.51*h)*width*r*thickness)
        if last:
            join(p, last, ring, colour, [f[-1] for f in fibres])
        last = ring
    lid(p, ring, char*.12)
    for i in range(7 if large else 4):
        d = radial(angle+i*2.4)
        along = radial(angle+i*2.4+1.57)
        knee = foot+d*thickness*1.73+up*height*u(.083, .21)
        end = foot+(d*u(2.84, 3.78)+along*u(-1.3, 1.3))*thickness
        limb(p, [foot+lean*.28+up*height*.34, knee, knee*.44+end*.56, end],
             thickness*vec([.56, .53, .36, .13]), wood, 6 if large else 4)
    for i in range(5 if large else 3):
        d = radial(i*2.4+z)
        h = u(.36, .72)
        start = foot+lean*h+up*height*h
        bend = start+(d*.18+up*u(.045, .18))*height
        fork = bend+(d*.12+radial(i)*.08+up*u(-.05, .18))*height
        tip = fork+(d*.06+up*u(.03, .17))*height
        limb(p, [start, bend, fork, tip], thickness*vec([.49, .31, .19, .053]), wood)
        if i%2 == 0:
            spur = radial(i*2.4+1.4)*height*.14
            limb(p, [bend, bend+spur+up*height*.13, bend+spur*1.41+up*height*.26],
                 thickness*vec([.23, .14, .033]), wood*.72, 4)


def cinder(p, kind):
    from cinder_detail import chimney, crust, fin, join, lid, oxide, sulphur, talus, vault

    u = p.rng.uniform
    if kind == "clinker":
        # Heaved plates face each other across a shallow, diagonal pressure crack.
        for side in (-1, 1):
            for i in range(4):
                z = (i-1.5)*.136
                x = -.49*z+side*u(.115, .163)
                crust(p, x, z, .146, .121, u(.073, .164), clinker*u(.47, 1.23),
                      (.52 if side == -1 else .52+tau/2)+u(-.23, .24), .49, sides=8)
        talus(p, .161, .137, .11, .13, .082, 11)
        talus(p, -.19, -.138, .14, .16, .093, 11, oxide*.65)
    elif kind == "sulfur":
        # A scalloped pool crust with an ochre efflorescence concentrated at its inner lip.
        joints = [(i*tau/24, u(.81, 1.12), u(.65, 1.39)) for i in range(24)]
        last = []
        for r, h, tint in ((.395, 0., char), (.339, .081, clinker), (.281, .123, oxide*.83),
                           (.224, .155, sulphur), (.17, .092, sulphur*.52),
                           (.106, .036, char*.49)):
            ring = []
            for a, radius, height in joints:
                y = h*(height-.23*sin(a))*(1-.64*max(0, sin(a))**8)
                ring.append(radial(a)*r*radius+up*y)
            if last:
                join(p, last, ring, tint, [.92+.51*sin(5*a+2) for a, _, _ in joints])
            last = ring
        lid(p, ring, char*.29)
        for i in range(12):
            a = i*2.4
            crust(p, cos(a)*.292, sin(a)*.292, .095, .072, u(.072, .186),
                  sulphur*.74 if i%3 else clinker, a, .32, sides=6)
        talus(p, -.14, .213, .17, .134, .073, 11)
    elif kind == "cast":
        burnt_stump(p, -.025, 0, .677, .099)
        talus(p, .116, -.112, .231, .129, .116, 10)
        talus(p, -.139, .149, .171, .127, .101, 9)
    elif kind == "vent":
        for i, (x, z, w, h) in enumerate(((-.126, -.098, .144, .481), (.149, -.067, .121, .37),
                                         (.031, .152, .113, .251), (-.183, .091, .076, .146))):
            chimney(p, x, z, w, h, i*2.4+2., oxide if i%2 else clinker)
            for j in range(4):
                a = j*tau/4+.37*i
                crust(p, x+w*cos(a), z+w*sin(a), w*.72, w*.49, h*u(.21, .71),
                      oxide*.74 if j%3 else clinker, a, -.48, sides=6)
        talus(p, .14, .113, .152, .163, .103, 9)
    elif kind == "teeth":
        # Two bent tie rails and the remains of a twisted spear gate, partly fused in slag.
        for y in (.11, .237):
            strap = [(-.378, y+.071, -.032), (-.117, y+.051, .012),
                     (.114, y-.043, .054), (.371, y-.024, -.015)]
            for a, b in zip(strap, strap[1:]):
                beam(p, a, b, .053, .067, iron*1.52)
        for i, h in enumerate((.558, .384, .442, .296, .432)):
            x = (i-2)*.146
            z = .029*sin(i*1.66-1.4)
            bend = vec([x, .235-.155*x, z])
            end = vec([x+.081*sin(i+1), h, .079*cos(i*4)])
            beam(p, (x, 0, z), bend, .047, .057, iron)
            beam(p, bend, end, .046, .051, iron*1.34)
            if i%2 == 0:
                turned(p, end, unit(end-bend), [(-.051, .036), (.009, .036), (.037, .058),
                                                (.093, .032), (.161, .004)], iron*1.79, 5)
            for y in (.11, .237):
                p.stem((x, y-.155*x, z), (x, y-.155*x, z+.063), .027, oxide, 6, .018, True)
            crust(p, x, z, .127, .144, u(.119, .216), clinker, i, .37)
        talus(p, -.104, .138, .23, .114, .124, 11, oxide*.54)
        talus(p, .146, -.129, .17, .137, .096, 8)
    elif kind == "glass":
        for j in range(3):
            for i in range(8):
                x = (i-3.5)*.172+u(-.092, .066)
                z = (j-1)*.142+u(-.054, .063)
                rise = (.71-.14*j-.47*abs(x))*u(.51, 1.47)
                fin(p, x, z, u(.128, .212), u(.051, .088), rise, -.87+u(-.27, .23))
        for x in (-.56, -.161, .428):
            talus(p, x, .201, .23, .117, .123, 10, char)
    elif kind == "hedge":
        for i, h in enumerate((.415, .68, .303, .519, .438)):
            x, z = .277*(i-2), .071*sin(i*4)
            burnt_stump(p, x, z, h, .052+.012*cos(i))
            crust(p, x, z, .213, .227, .168+.047*sin(i), clinker, i, .42, sides=9)
        talus(p, -.21, .184, .473, .103, .126, 16)
        talus(p, .31, -.12, .29, .137, .143, 12)
    elif kind == "tube":
        vault(p)
    elif kind == "dome":
        # Half of a corbelled furnace. Soot-dark lining and a pile of firebrick beneath the break.
        for j in range(6):
            r = .607-.012*j*j
            for i in range(16):
                a = (i+.5*(j%2))*tau/16
                if sin(a) > .84-.069*j or (cos(a) > .19 and j > 1+int(-sin(a)*2)):
                    continue
                tint = oxide*u(.67, 1.54) if j else clinker
                block(p, r*cos(a), j*.122, r*sin(a), r*.41, .123, .194, tint, tau/4-a)
                if j < 5:
                    block(p, (r-.132)*cos(a), j*.122, (r-.132)*sin(a),
                          (r-.132)*.414, .122, .092, char, tau/4-a)
        crust(p, 0, 0, .439, .476, .09, char*.58, .38, sides=12)
        for i in range(16):
            block(p, .328+.207*sin(i), .048*(i%3), .403*cos(i*2.4), .216, .126, .176,
                  oxide*u(.54, 1.15), i, .081)
        talus(p, .302, .269, .441, .346, .18, 19, oxide)
        talus(p, -.466, .416, .221, .211, .131, 12)
    elif kind == "dryer":
        # Open iron grids over a thermal vent. Partially loaded tiers expose the flue below.
        chimney(p, -.04, 0., .41, .231, 2.9, clinker)
        for z in (-.529, .529):
            for x in (-.574, .574):
                block(p, x, 0., z, .257, .173, .253, clinker)
                p.box(x, .123, z, .088, u(.729, .793), .084, iron)
            beam(p, (-.574, .142, z), (.574, .838, z), .041, .058, oxide*.45)
        for j in range(3):
            y = .217+.261*j
            for k in range(7):
                p.box(0, y, (k-3)*.153, 1.204, .054, .115, iron)
            for x in (-.579, .579):
                p.box(x, y-.023, 0., .122, .089, 1.231, iron*1.43)
            for z in (-.527, .527):
                p.box(0., y-.023, z, 1.221, .089, .106, oxide*.57)
                for x in (-.579, .579):
                    p.stem((x, y, z), (x, y, z+.078), .034, iron, 6, .027, True)
            for i in range(5):
                for k in range(4):
                    if i+j+k > 6 or (j == 2 and i%3 == 2):
                        continue
                    block(p, .197*(i-2), y+.052, .225*(k-1.5), .176, .119, .192,
                          oxide*(.76+.31*j), u(-.078, .078))
        for i in range(6):
            block(p, .215+.243*sin(i), .063*(i%2), .631+.055*cos(i),
                  .208, .111, .162, oxide, i, .052)
        talus(p, -.411, .451, .261, .264, .151, 14)
        talus(p, .364, -.418, .35, .338, .143, 14)
    elif kind == "wall":
        curtain(p, [8, 7, 5, 5, 3, 1], -1.196, -.279, .21, .134, .342, clinker, -.36, .033)
        curtain(p, [1, 2, 4, 6, 5, 7], .117, .123, .21, .134, .342, oxide, .342, -.046)
        # Buttresses buckle outwards. A few dark coping slabs cling to the broken skyline.
        for side in (-1, 1):
            x = side*1.029
            for j in range(6):
                block(p, x-side*j*.026, j*.139, .017, .339-.023*j, .139, .567-.026*j,
                      clinker, side*.24, -side*.026)
            block(p, x-side*.148, .833, .001, .317, .128, .546, char*1.73, side*.24)
            for i in range(4):
                j = i*side
                crust(p, x*.86-j*.251, .236+.087*cos(i), .241, .264,
                      .269+.151*sin(i+side), clinker, j, .54)
                block(p, x*.86-j*.222, .038, .441, .199, .16, .211, oxide, j, .087)
            talus(p, side*.639, .323, .483, .286, .174, 19)
        talus(p, -.112, -.094, .322, .432, .222, 26, oxide*.56)
    elif kind == "casting":
        # Tapped crucible feeding an iron chute. Separate moulds collect the spills.
        for i in range(4):
            for j in (-1, 1):
                block(p, -.846+.184*j, .178*i, -.076, .369, .18, .876, clinker)
        origin = vec([-.846, .713, -.076])
        turned(p, origin, up, [(0, .344), (.244, .336), (.433, .269), (.452, .183),
                               (.084, .112)], oxide, 14)
        for y in (.091, .268):
            p.hoop(origin+up*y, .335 if y < .1 else .328, .037, iron, 14, 4)
        for i in range(7):
            a = i*tau/7
            p.stem(origin+.336*radial(a), origin+.286*radial(a)+up*.382, .027, iron, 5, .033)
        for j in (-1, 1):
            beam(p, (-.539, .635, -.076+j*.136), (.937, .146, -.076+j*.136), .114, .213, iron)
            for i in range(7):
                p.box(.231*i-.473, .481-.076*i, -.076+j*.136, .043, .267, .164, oxide*.56)
        beam(p, (-.536, .639, -.076), (.934, .134, -.076), .237, .089, oxide)
        for i in range(6):
            x = .27*i-.279
            block(p, x, 0, -.076, .209, .483-.077*i, .449, clinker)
            for j in (-1, 1):
                z = -.076+j*.501
                block(p, x, 0, z, .241, .144, .338, oxide*u(.65, 1.13), .047*sin(i))
                block(p, x, .138, z, .153, .031, .226, char if i%3 else clinker, .023*cos(i))
                beam(p, (x, .114, z), (x, .108, -.076+j*.218), .078, .086, char)
        talus(p, -.807, .316, .393, .334, .184, 22)
        talus(p, 1.083, -.046, .121, .401, .131, 18, oxide*.63)
    else:
        raise ValueError(kind)


# Footprint groups are also the authoring limits in the production brief.
FAMILIES = {
    "winter": (winter, "serac", "chalk_scree", {
        (1, 1): "brush slab blister mushrooms brine birch",
        (2, 1): "pressure fence sledge",
        (2, 2): "cutters icefall",
        (3, 2): "tower",
    }),
    "tidal": (tidal, "fen", "tilted_slate", {
        (1, 1): "arrowhead lotus pollard bar midden",
        (2, 1): "silt kerb raft ladders",
        (2, 2): "pier weir kiln rice peat",
        (3, 2): "keel house",
    }),
    "cinder": (cinder, "caldera", "basalt_pipes", {
        (1, 1): "clinker sulfur cast vent teeth",
        (2, 1): "glass hedge",
        (2, 2): "tube dome dryer",
        (3, 2): "wall casting",
    }),
}


def assemble(folder, family=None):
    folder.mkdir(exist_ok=True, parents=True)
    catalog = scenery_catalog() if family in (None, "tidal") else {}
    for prefix, (build, bed, texture, groups) in FAMILIES.items():
        if family and family != prefix:
            continue
        for (w, h), kinds in groups.items():
            for kind in kinds.split():
                name = prefix+"_"+kind
                if name in OBSTACLES:
                    build_obstacle(folder, OBSTACLES[name], catalog[name])
                    continue
                if prefix == "tidal":
                    p = Landscape(bed, name)
                    build(p, kind)
                    p.finish(p.footprint_scale(w, h)*.973)
                    timber_export(p, folder, name, 10000 if w == 3 else 1500*w*h)
                    continue
                p = Formation("arete" if kind == "mushrooms" else bed, False)
                p.rng.seed(name)
                build(p, kind)
                if prefix == "winter":
                    rime(p)
                if prefix == "cinder":
                    from cinder_detail import finish
                    weather(p, volcanic=True)
                    finish(p, kind)
                scale = p.footprint_scale(w, h)
                if prefix == "winter":
                    scale = min(1., scale)
                if prefix == "cinder" and kind in ("teeth", "cast"):
                    # Preserve the shorter, recessed reach of the two skeletal singles.
                    scale *= .88
                for i, (point, normal, uv, tint) in enumerate(p.vertices):
                    point = point*scale
                    if not p.tidal:
                        point[1] = max(0., point[1])
                    p.vertices[i] = point, normal, uv, tint
                export(p, folder, name, 10000 if w == 3 else 1500*w*h, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
