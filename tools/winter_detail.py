"""Snow deposition, fractured ice and winter camps for the terrain edge assemblies."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, blade, radial, vec
from landscape_finish import sky_access
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
from stone_scenery import ashlar, block, curtain, slate
from terrain_formations import ice, snow

frost, white = vec(ice), vec(snow)
deep = vec([.062, .169, .224])
timber = vec([.196, .116, .068])


def drift(p, x, z, width, depth, h, base=0, sides=13):
    """Sweep a cornice toward +X. Raised caps curl under the edge of their supports."""
    phase = p.rng.random()*tau
    rim = []
    for i in range(sides):
        a = phase+tau*i/sides
        r = 1+.079*sin(3*a+phase)+.065*sin(5*a)
        rim.append((r*cos(a), r*sin(a), .109*cos(2*a+phase)+.054*sin(5*a)))
    profile = [(1, 0, 0), (.81, .34, .12), (.55, .74, .217), (.27, .93, .256)]
    if base:
        profile = [(.58, -.37, 0), (.952, -.17, 0), (1, .32, .04),
                   (.82, .71, .141), (.42, .94, .169)]
    start = len(p.vertices)
    for j, (radius, lift, offset) in enumerate(profile):
        for i, (a, b, ripple) in enumerate(rim):
            u, v = a*radius+offset, b*radius
            pos = vec([x+width*u, base+h*(lift+ripple*radius*(j > 0)), z+depth*v])
            # Smooth the crest while keeping a blue-grey shadow under the eave.
            n = unit(vec([h*a/width, lift if base else lift+.15, h*b/depth]))
            p.vertices.append((pos, n, (.12*u+.46, .14*v+.51), white*(.743+.25*lift)))
            if j:
                k = start+j*sides+i
                l = start+j*sides+(i-1)%sides
                p.faces.extend([(l-sides, l, k), (l-sides, k, k-sides)])
    tip = len(p.vertices)
    p.vertices.append((vec([x+width*offset, base+h, z]), up, (.12*offset+.46, .51), white))
    for i in range(sides):
        p.faces.append((tip-sides+i, tip-sides+(i-1)%sides, tip))
        if base and i >= 2:
            p.faces.append((start, start+i-1, start+i))


def plate(p, x, z, w, d, h, angle, lean=0, sides=7):
    """Split ice with an oblique fracture face, a thin milky rim and a scoured top."""
    rng = p.rng
    edge = radial(angle)
    across = radial(angle+tau/4)
    slope = rng.uniform(-.42, .42)
    corners = []
    for k in range(sides):
        a = tau*(k+rng.uniform(-.15, .15))/sides
        corners.append((cos(a)*rng.uniform(.81, 1.13), sin(a)*rng.uniform(.83, 1.08)))
    center = vec([x, 0, z])
    peak = center+up*h+across*lean
    last = []
    for level, scale, colour in ((0, 1, deep), (.62, .936, deep), (.91, .923, frost*.68),
                                 (1, .827, white*.71)):
        ring = []
        for u, v in corners:
            shift = edge*w*u+across*d*v
            crack = sin(17*v-4*u+angle)
            rise = h*level*(1+slope*u+.128*v+crack*(.11 if level < 1 else .043))
            ring.append(center+shift*(scale+.048*crack)+across*lean*level+up*rise)
        if last:
            for i, b in enumerate(ring):
                shade = colour*rng.uniform(.78, 1.15)
                p.facet(last[i-1], ring[i-1], b, shade)
                p.facet(last[i-1], b, last[i], shade*.85)
        last = ring
    for i, point in enumerate(ring):
        p.facet(point, ring[i-1], peak, frost*rng.uniform(.71, 1.14))


def slab(p):
    for j in range(5):
        # The neighbouring floes have ridden over one another in the same direction.
        z = (j-2)*.108
        plate(p, .38*z, z, .29-.039*abs(j-2), .135, .12+.033*j, -.42, .072, 9)
    for j in range(11):
        x = (-1)**j*p.rng.uniform(.153, .291)
        z = p.rng.uniform(-.233, .236)
        plate(p, x+.29*z, z, .105, .062, p.rng.uniform(.047, .134), -.48, .045, 5)
    drift(p, -.019, -.206, .269, .126, .121)
    drift(p, -.179, .186, .156, .068, .069)


def blister(p):
    """Two uplifted half shells. Paired edges follow the same torn line."""
    for side in (-1, 1):
        for j in range(10):
            rows = []
            for t in (j/10, (j+1)/10):
                u = 2*t-1
                root = vec([.395*u, 0, -.111*u+.028*sin(21*t)+side*.012])
                radius = (1-.99*u*u)**.5
                crown = radius*(.298+.038*side+.025*sin(23*t+side))
                row = [root+vec([.069*v*side, crown*lift, side*radius*v*.357])
                       for v, lift in ((0, .06), (.039, .816), (.046, .966), (.134, 1),
                                       (.51, .857), (.813, .482), (1, 0))]
                rows.append(row)
            a, b = rows[::side]
            for k, colour in enumerate((deep*.58, frost*.53, white, frost, frost*.58, deep)):
                p.facet(a[k], a[k+1], b[k], colour)
                p.facet(b[k], a[k+1], b[k+1], colour*.88)
            if j in (0, 9):
                rim = rows[0 if j == 0 else 1]
                for k in range(1, len(rim)-1):
                    p.facet(rim[0], rim[k], rim[k+1], deep)
    for i in range(13):
        a = tau*i/13
        plate(p, .344*cos(a), .288*sin(a)-.082*cos(a), .097, .058,
              p.rng.uniform(.052, .178), a+tau/4, -.033, 6)
    for i in range(8):
        x = -.287+i*.079
        h = .231*(1-4*x*x)
        plate(p, x, -.28*x, .084, .055, h, -.21, .027, 5)
    drift(p, -.043, .261, .257, .116, .108)
    drift(p, .09, -.303, .224, .104, .094)


def brine(p):
    """Salt frost grows in fans of serrated vanes."""
    for j in range(5):
        foot = radial(j*2.4)*(.063+j*.049)+vec([.051, 0, .018])
        plate(p, foot[0], foot[2], .172, .142, .093, j)
        for i in range(8):
            d = radial(i*2.4+.16*j)
            side = np.cross(d, up)
            size = p.rng.uniform(.19, .29)*(1-.105*j)
            axis = unit(d*p.rng.uniform(.28, 1.34)+up)*size
            start = foot+up*.056
            mid = start+axis*.65+d*.009
            for sign in (-1, 1):
                wing = mid+side*size*.193*sign-d*.027
                p.face([start, wing, start+axis, mid], frost*(.843+.136*sign))
                for k in range(3):
                    a = start+axis*(.23+.151*k)
                    end = a+axis*.39+side*sign*size*(.35-.049*k)
                    p.face([a, end, a+axis*.173-d*.027], white*(.861+.122*sign))
    drift(p, -.032, -.028, .284, .213, .089)


def icicles(p, start, end, count, length, radius):
    for i in range(count):
        lip = start+(end-start)*(i+p.rng.uniform(.16, .86))/count
        h = length*p.rng.uniform(.32, 1)
        r = radius*p.rng.uniform(.54, 1.14)
        turned(p, lip, -up, [(0, r), (.37*h, r*.76), (h, .002)], frost, 5)


def mushrooms(p):
    p.colours = np.array([slate*.39, slate*.61, slate*.83])
    for x, z, h, r in ((-.17, -.168, .399, .167), (.191, -.059, .295, .142),
                       (-.109, .192, .173, .154)):
        p.rock(x, z, r, .85*r, h, "strata", -.028, sides=9)
        p.rock(x+.67*r, z-.32*r, .58*r, .67*r, .43*h, "block", -.024, sides=6)
        drift(p, x-.03, z, 1.17*r, r, h*.39, h*.89)
        icicles(p, vec([x-.088, h*.953, z+.78*r]), vec([x+.065, h*.933, z+.78*r]), 3, h*.35, .016)
    drift(p, .123, .156, .215, .137, .091)
    drift(p, -.164, .002, .201, .194, .113)


def pressure(p):
    for i in range(12):
        x = (i-5.5)*.117
        z = .076*sin(x*6)+p.rng.uniform(-.062, .043)
        h = (.546-.28*abs(x))*p.rng.uniform(.58, 1.09)
        plate(p, x, z, .172, .076, h, -.236+.31*sin(i), -.39*h)
        for sign in (-1, 1):
            plate(p, x, z+sign*.118, .131, .069, h*p.rng.uniform(.33, .71),
                  -.164+.18*cos(i), sign*h*.16, 6)
    drift(p, -.132, .189, .569, .117, .138)
    drift(p, .341, -.174, .396, .132, .18)
    drift(p, .45, .122, .237, .089, .096)


def icefall(p):
    p.colours = np.array([slate*.41, slate*.72, slate])
    for i in range(6):
        x = (i-2.5)*.236
        z = -.406+.124*cos(6*x)
        h = 1.091+.184*sin(8*x)+.137*x
        p.rock(x, z, .215, .227, h, "strata", -.095, -.31, sides=8)
        drift(p, x-.075, z, .251, .239, .186, h*.92, 10)
        # Frozen runnels spill from the upper ledge, then pool on a broken lower step.
        sill = .442+.126*sin(9*x)
        lip = vec([x-.073, h*.961, z+.137])
        plate(p, x, z+.467, .203, .232, sill, -.19, .022)
        for j in range(6):
            a = lip+vec([.049*(j-2), .044*cos(j*3), .047*sin(j*4+i)])
            b = a+vec([.07, sill-a[1]-.102, .16])
            r = p.rng.uniform(.036, .081)
            middle = a+(b-a)*(.47+.17*cos(j+i))+vec([.027*sin(j+i), 0, .044])
            colour = frost*p.rng.uniform(.41, .83)
            p.stem(a, middle, r*1.27, colour, 7, r*.83)
            p.stem(middle, b, r*.86, colour, 7, r*1.69)
        icicles(p, lip+vec([-.11, 0, .094]), lip+vec([.119, 0, .109]), 7, h*.49, .042)
        drift(p, x-.029, z+.422, .176, .152, .119, sill*.91, 9)
        plate(p, x, z+.636, .17, .097, sill*.91, -.26, -.102)
        for j in range(3):
            plate(p, x+.094*(j-1), z+.834, .138, .126, p.rng.uniform(.086, .291), j, -.044)
    drift(p, .214, .523, .488, .164, .153)
    drift(p, -.413, .349, .285, .174, .209)

def birch(p):
    wind = radial(-.52)
    for i in range(5):
        d = radial(i*2.4)
        foot = vec([-.117, 0, .068])+d*.091
        h = p.rng.uniform(.291, .503)
        curve = foot+up*(.427*h)+d*.091
        elbow = curve+up*(.25*h)+d*.046+wind*.089
        tip = elbow+up*(.33*h)+wind*.141
        points = [foot, curve, elbow, tip]
        for j, (a, b) in enumerate(zip(points, points[1:])):
            r = .033-.008*j
            p.stem(a, b, r, vec([.743, .71, .654])*(1-.16*j), 6, r-.007)
            p.stem(a, a+(b-a)*.072, r+.001, dark, 6, r-.002)
            if not j:
                continue
            for k in range(3):
                root = a+(b-a)*(.216+.356*k)
                twig = radial(i*1.6+k*2.4+j)
                bend = root+twig*.071+up*p.rng.uniform(.023, .079)+wind*.042
                end = bend+wind*.073+up*.061
                p.stem(root, bend, .014, bark, 4, .009)
                p.stem(bend, end, .009, dark, 4, .002)
                p.stem(bend, end+twig*.074-up*.038, .008, bark, 4, .002)
                if (k+i+j)%3 == 0:
                    p.stem(end, end-up*.048+wind*.022, .009, timber, 4, .005)
    drift(p, -.045, .031, .342, .241, .103)
    drift(p, .193, -.106, .223, .141, .065)


def brush(p):
    drift(p, -.047, .041, .313, .24, .117)
    drift(p, .138, -.102, .246, .178, .069)
    for j in range(5):
        centre = radial(j*2.4)*(.031+j*.046)
        h = .387-.047*j
        for i in range(7):
            d = radial(i*2.4+j)
            foot = centre+d*p.rng.uniform(.017, .078)
            bend = foot+up*h*p.rng.uniform(.31, .75)+d*.061
            tip = bend+up*h*p.rng.uniform(.12, .43)+d*.032+radial(-.29)*.057
            colour = rope*p.rng.uniform(.32, .85)
            p.stem(foot, bend, .011, bark, 4, .008)
            p.stem(bend, tip, .009, colour, 4, .004)
            rimed = white*.67 if i%4 == 2 else colour*.81
            for root, leaf, shade in ((foot, bend, colour), (bend, tip, rimed)):
                # The cold has bent each blade under its own weight.
                axis = leaf-root
                side = np.cross(d, up)*.013
                curve = [root, root+axis*.71+d*.031, leaf+d*.062, leaf+d*.117-up*.083]
                p.band([q-side*w for q, w in zip(curve, (.4, 1, .73, .07))],
                       [q+side*w for q, w in zip(curve, (.4, 1, .73, .07))],
                       [unit(up*.4-d), unit(up*.77-d), up, unit(up+.94*d)], shade)
            if i%4 == 0:
                plume = tip+(tip-bend)*.45
                for k in range(8):
                    root = tip+(plume-tip)*(k/9)
                    blade(p, root, root+radial(k*2.4)*.021+up*.048, .008, colour*.86+white*.24)

def fence(p):
    for i in range(5):
        x = (i-2)*.354
        y = .479+.035*cos(i*2)
        beam(p, (x, 0, -.207), (x, y, .129), .059, .062, dark)
        beam(p, (x, 0, .237), (x, y-.039, .102), .056, .064, timber)
        for j in range(3):
            p.hoop(vec([x, y-.098+j*.022, .088]), .061, .012, rope*.72, 7)
        p.stem((x, y-.061, .017), (x, y-.061, .154), .018, iron, 6, cap=True)
    for i in range(5):
        y, z = .059+i*.082, -.121+i*.053
        for sign in (-1, 1):
            # One span has broken under the drift. Its upper boards buckle outward.
            x = -.079+.047*i
            a = vec([sign*.814, y+.026*cos(i), z+.024*sin(i)])
            b = vec([x+sign*.012, y, z])
            if i > 1:
                b[1] -= .141 if sign < 0 else .024
                b[2] += .059*sign
            beam(p, a, b, .036, .064, timber*p.rng.uniform(.53, 1.24))
            if i > 1:
                p.face([b-up*.026, b+up*.026, b-radial(.21)*sign*.098], oak)
            if i == 4:
                beam(p, a+up*.037, b+up*.038, .046, .016, white)
    drift(p, -.106, .179, .689, .171, .262)
    drift(p, .297, -.179, .474, .154, .143)
    drift(p, .479, .24, .285, .084, .118)


def sledge(p):
    for z in (-.201, .201):
        curve = [(-.765, .047), (.473, .047), (.612, .076), (.725, .132), (.791, .248), (.762, .339)]
        for (x, y), (v, h) in zip(curve, curve[1:]):
            beam(p, (x, y, z), (v, h, z), .062, .069, dark)
            beam(p, (x, y-.033, z), (v, h-.033, z), .065, .012, iron)
        beam(p, (-.55, .058, z), (-.741, .547, z), .043, .057, timber)
        for x in (-.526, -.156, .139, .498):
            p.box(x, .054, z, .055, .186, .047, dark)
        p.box(-.05, .22, z, 1.106, .044, .044, timber)
    beam(p, (-.733, .509, -.228), (-.733, .509, .228), .042, .046, timber)
    for i in range(10):
        p.box(-.542+i*.11, .081, 0, .098, .049, .502, timber*p.rng.uniform(.63, 1.26))
    # Iron-bound chest, a rolled hide and the last of the tied provisions.
    for i in range(5):
        p.box(-.264, .107+i*.056, 0, .524, .053, .358, timber*(.73+.077*i))
    for x in (-.456, -.082):
        for z in (-.189, .189):
            p.box(x, .107, z, .043, .288, .026, iron)
        p.box(x, .381, 0, .043, .016, .412, iron)
    for i in range(3):
        p.tuft((.221+.058*sin(i), .209+i*.058, .047*cos(i)), [.201, .098, .136], rope*.68, 9, 4)
    for x in (.149, .327):
        for sign in (-1, 1):
            a = vec([x, .113, sign*.222])
            b = vec([x+.068, .341, sign*.124])
            c = vec([x+.024, .427, 0])
            p.stem(a, b, .017, dark)
            p.stem(b, c, .017, dark)
    for z in (-.201, .201):
        for i in range(4):
            p.hoop(vec([-.736, .474+i*.016, z]), .049, .009, rope*.73, 7)
        p.stem((.773, .311, z), (.844, .017, 0.), .018, rope*.58)
    drift(p, -.211, -.061, .241, .135, .068, .384)
    drift(p, -.119, .212, .584, .123, .135)
    drift(p, .387, -.134, .329, .157, .092)


def cutters(p):
    for i in range(3):
        for j in range(3-i):
            x = -.546+j*.362+i*.143
            z = -.35+.037*sin(i+j)
            block(p, x, i*.208, z, .354, .21, .526, frost*.689, .074*sin(i*2+j))
            if not j:
                drift(p, x-.024, z, .164, .231, .062, i*.208+.198)
    for x in (-.614, -.238, .138):
        block(p, x, 0, .384, .363, .134, .421, frost*.74, .059)
    for z in (-.42, .24):
        p.stem((.543, 0, z), (.543, .803, z), .052, timber, 7, .047, True)
        beam(p, (.531, .398, z), (.317, 0, z), .051, .067, dark)
        for j in range(3):
            p.hoop(vec([.543, .654+j*.027, z]), .063, .014, rope*.59, 8)
    beam(p, (.543, .734, -.548), (.543, .734, .388), .084, .065, dark)
    drift(p, .543, -.049, .069, .436, .044, .752)
    for i in range(4):
        z = -.307+i*.14
        x = .537+.063*sin(i)
        tip = vec([x, .059, z])
        grip = vec([.536, .711, z])
        beam(p, tip, grip, .018, .072, iron)
        for j in range(10):
            a = tip+(grip-tip)*(.044+.062*j)+radial(0)*.032
            p.face([a, a+radial(0)*.045, a+up*.043], iron)
        p.box(.537, .752, z, .219, .059, .042, timber)
    # A cant hook rests against the remaining uncut slab.
    beam(p, (-.639, .141, .397), (.074, .146, .282), .041, .047, dark)
    beam(p, (.043, .146, .247), (.064, .146, .414), .038, .042, iron)
    for i in range(19):
        plate(p, p.rng.uniform(-.731, .28), p.rng.uniform(-.082, .186), .087, .069,
              p.rng.uniform(.052, .162), i, .044, 6)
    drift(p, -.312, -.517, .456, .171, .134)
    drift(p, .641, .162, .162, .429, .172)


def tower(p):
    courses = [7, 8, 4, 2, 1, 3, 5, 5, 8, 9, 8, 8, 6, 5]
    for j in range(9):
        for i, count in enumerate(courses):
            if j >= count:
                continue
            stagger = .5 if i in (9, 10, 11) and j >= 2 else .5*(j%2)
            a = (i+stagger)*tau/14
            r = .556+.021*sin(3*a+j*.36)
            x, z = r*cos(a), r*sin(a)
            if i == 10 and 3 <= j <= 6:
                # The arrow loop has straight reveals even where the courses stagger.
                for side in (-1, 1):
                    block(p, side*.11, j*.146, -.568, .119, .148, .264, ashlar*.73)
                continue
            tint = slate*.68 if j%4 else ashlar*.55
            block(p, x, j*.146, z, .279, .149, .219, tint, tau/4-a+.047*sin(i))
            if j == count-1 and count >= 3:
                drift(p, x, z, .177, .134, p.rng.uniform(.041, .081), count*.146-.015, 10)
                if i in (0, 1, 2, 6, 7, 8, 9, 11, 12):
                    start = radial(a-.151)*.681+up*(count*.146)
                    end = radial(a+.149)*.681+up*(count*.146)
                    icicles(p, start, end, 5, .342, .029)
    curtain(p, [4, 3, 2, 2], .711, -.171, .183, .146, .223, slate*.74, -.14)
    for i in range(5):
        beam(p, (-.318+.117*i, .047, .491-.153*i),
             (.396*cos(i*2.7), .389+.11*i, -.407+.125*sin(i)), .082, .076, dark)
    for i in range(17):
        block(p, p.rng.uniform(-.347, .347), .046*(i%3), p.rng.uniform(.097, .713),
              .242, .139, .144, slate*.68, i, .086)
    for i in range(7):
        a = i*tau/7
        drift(p, .642*cos(a), .576*sin(a), .365, .229, p.rng.uniform(.097, .271))
    for i in range(11):
        block(p, p.rng.uniform(-1.07, -.624), 0, p.rng.uniform(-.27, .434),
              .213, .137, .192, slate*.72, i, .089)
    drift(p, -.897, .118, .294, .294, .173)


# Existing fitted spans, in cells. Retain the clearance around a low slab and thin brush.
SPANS = {
    "birch": (birch, .690, .478, .591),
    "blister": (blister, .878, .374, .797),
    "brine": (brine, .805, .321, .681),
    "brush": (brush, .758, .452, .663),
    "cutters": (cutters, 1.658, .774, 1.220),
    "fence": (fence, 1.692, .520, .641),
    "icefall": (icefall, 1.578, 1.272, 1.409),
    "mushrooms": (mushrooms, .703, .491, .663),
    "pressure": (pressure, 1.693, .607, .626),
    "slab": (slab, .603, .257, .633),
    "sledge": (sledge, 1.692, .591, .608),
    "tower": (tower, 2.397, 1.333, 1.649),
}


def winter(p, kind):
    build, *span = SPANS[kind]
    build(p)
    points, normals, uv, tint = map(np.array, zip(*p.vertices))
    points[:, 1] = np.maximum(0, points[:, 1])
    scale = span/np.ptp(points, axis=0)
    normals /= scale
    normals /= np.linalg.norm(normals, axis=1, keepdims=True)
    p.vertices = list(zip(points*scale, normals, uv, tint))


def rime(p):
    """Let snow settle on exposed ledges. Keep sheltered wood, crevices and ice distinct."""
    points, normals, uv, tint = map(np.array, zip(*p.vertices))
    x, y, z = points.T
    sky = sky_access(points, p.faces)
    wind = np.sin(12*z+3*x+.43*np.sin(23*x))
    cold = tint[:, 2] >= tint[:, 0]*.98
    # Vary the cloudy layers in fractured ice, and bleach exposed wood grain in the wind.
    ice_mask = tint[:, 2] > tint[:, 0]*1.48
    striae = .79+.14*np.sin(29*y+2*x-5*z+wind)+.07*wind
    tint[ice_mask] = tint[ice_mask]*striae[ice_mask, None]+[.044, .052, .063]
    age = .077*sky*(.66+.34*wind)
    tint[~cold] += age[~cold, None]*([.606, .598, .54]-tint[~cold])
    deposit = np.clip((normals[:, 1]-.59)*1.69+wind*.18, 0, 1)*sky**2
    deposit *= np.where(cold, .78, .257)
    tint += deposit[:, None]*([.818, .862, .887]-tint)
    tint *= (.57+.393*sky+.053*wind)[:, None]
    tint *= (.64+.36*np.clip(y*11, 0, 1))[:, None]
    p.vertices = list(zip(points, normals, uv, tint))
