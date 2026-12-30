"""Recruitment sites at 2560×1440, 15 m travel. The woodland and marsh
quarters keep their town trades, with the approach facing +Z.

BB/BA: 1.8 × 1.8 m, 1.53–1.95 m tall, about 115 × 135 px.
BBB/BAB: up to 2.74 × 1.8 m, 1.55–2.46 m tall, about 165 × 155 px.
Four/six cells plan for 42–48k / 63–81k. Target 6,400 travel triangles
with the 2 px² review. Limit the whole site to 12k or the lower fitted cap.
"""
from functools import partial
from math import cos, sin, tau

import numpy as np

from dwelling_parts import fit
from site_architecture import bone, drum, horn, lancet, lantern, shell, swamp, sylvan, taper
from site_art import finish, m, pick, rand
from site_groves import limb, roots, spray, tuft
import town_bestiary as marsh
import town_forest_quarters as forest
import town_sylvan as wood


# Width, height and forward limit. Leave the space below the boughs and
# at the mouths of the dens open for the approach from the neighbouring tile.
WOOD = {
    "pixie": (1.76, 1.68, .47),
    "satyr": (1.74, 1.78, .49),
    "blade-dancer": (1.81, 1.24, .45),
    "hunter": (1.82, 1.56, .26),
    "druid": (2.65, 1.32, .62),
    "pegasus": (2.72, 1.83, .38),
    "moon-doe": (2.54, 2.07, .72),
    "fire-bird": (2.44, 2.38, .56),
}
MARSH = {
    "lizardman": (1.68, 1.77, .44),
    "kappa": (1.61, 1.57, .41),
    "shaman": (1.81, 1.94, .52),
    "mantis": (1.78, 1.72, .56),
    "basilisk": (2.63, 1.58, .77),
    "owlbear": (2.68, 1.81, .59),
    "gorgon": (2.61, 2.03, .61),
    "wyvern": (2.26, 2.41, .61),
}


def _walk(x, height, start, wet):
    """Split planks on trestles. The little lots bend round to the right,
    with a level landing at the gate and steps down to the road."""
    for sign in (-1, 1):
        a = (sign*.157, height-.076, start)
        b = (x+sign*.157, height-.076, .445)
        m.beam(a, b, .079, m.post)
        m.beam(b, (b[0], .044, .813), .072, m.bark)
    for i in range(7):
        t = i/6
        z = start+(.459-start)*t
        m.box(x*t, height-.061, z, .524, .062, (.459-start)/6-.004,
              pick((m.plank, m.timber, m.wood)))
    for j in range(4):
        z = .554+.097*j
        rise = height*(1-j/4)
        m.box(x, max(0, rise-.067), z, .55+.019*j, min(.067, rise), .095,
              pick((m.post, m.timber) if wet else wood._HEWN))
        if j in (0, 3):
            for s in (-1, 1):
                drum(x+s*.272, z, 0, height*(1-j/4)+.065, .043, m.post, 6)


def _bower(x, height, light, high):
    """Paired saplings bound into a pointed arch, or a low pair of
    lanterns where the antlers or carved wings frame the entrance."""
    for s in (-1, 1):
        u = x+s*.286
        m.rubble(u, 0, .48, .105, .233, sylvan.foot)
        top = height+(.557 if high else .261)
        path = [(u, .072, .482, .073), (u+s*.044, height+.206, .477, .054)]
        if high:
            path.extend([(u, top, .448, .047), (x+.139*s, top+.139, .426, .039),
                         (x-.126*s, top+.266, .394, .013)])
        wood._bough(path)
        lantern(u, top-.104, .526, .068, light)
        if high:
            taper((u, top-.173, .453), (u+.075*s, top+.173, .438), .043, .005, sylvan.trim)
        tuft(u, .113, .584, .097, wood._CROWN, 4)


def _grove(key):
    w, h, front = WOOD[key]
    small = w < 2
    fit(partial(forest._DWELLINGS[key], False), w, h, -.91, front)
    if key == "blade-dancer":
        # A long swallowtail marks the high end of the practice floor.
        taper((-.509, 0, -.553), (-.509, 1.699, -.553), .051, .022, m.post)
        with forest._at(-.509, 1.542, -.515, .24):
            wood._pennant(0, 0, 0, 2.75)
        taper((-.509, 1.61, -.553), (-.509, 1.794, -.553), .056, .005, sylvan.trim)
    elif key == "druid":
        # Stone lintels over the rear arc of the ring. The sun shaft
        # opens above the offering table, visible between the jambs.
        for s in (-1, 1):
            p = (s*.52, 1.067, -.761)
            m.beam((0, 1.21, -.802), p, .163, pick(m.granite))
            m.beam(p, (s*.958, .956, -.553), .153, pick(m.granite))
            limb([(s*.11, .559, -.153, .092), (s*.239, 1.109, -.144, .068),
                  (s*.113, 1.535, -.139, .037), (s*.22, 1.789, -.132, .011)], sylvan.trim)
        lantern(0, 1.29, -.146, .157, "9edfc3")
    elif key == "hunter":
        # Fletching bench beneath the left eaves, shafts laid across it.
        m.table(-.539, .422, .548, .337, .297)
        for i in range(4):
            z = .318+i*.063
            m.rod((-.842, .342, z), (-.24, .342, z), .017, m.oak, 5)
            taper((-.31, .342, z), (-.186, .342, z), .039, .004, bone, 5)
        m.barrel(-.702, .736, .107, 0)
    light = {"moon-doe": "c6e8cd", "druid": "9edfc3", "fire-bird": "ff9233"}.get(key, sylvan.light)
    x = .5 if small else 0
    height = .247 if small else .267
    _walk(x, height, .043 if small else .186, False)
    _bower(x, height, light, key not in ("moon-doe", "pegasus", "blade-dancer"))


def _stilt(kappa):
    """The marsh pier without the town's long straight stair. Bone ribs
    surround the hatchery, spear racks protect the thatched guard hut."""
    forest._pier(2.396, 1.268, 3.31)
    if kappa:
        forest._hatchery(False)
    else:
        forest._pavilion(0, 0, 1.379, 2.118, 2.171, swamp)
        drum(0, 0, 1.366, 2.16, 1.442, m.char)
        for i in range(1, 10):
            t = i*tau/10
            lancet(1.444*sin(t), 1.51, 1.444*cos(t), .64, 1.542, "f8b363", t)
        for s in (-1, 1):
            for i in range(5):
                x, z = (1.17+.349*i)*s, 2.171-.39*i
                p = (x, 2.682-.17*i, z)
                taper((x, 0, z), p, .137, .083, m.post)
                taper(p, (x+.149*s, p[1]+.852, z), .19, .009, bone)
            for y in (.774, 1.523):
                m.beam((s*1.181, y, 2.185), (s*2.569, y, .611), .166, m.timber)
    for s in (-1, 1):
        shell(s*1.417, 1.317, 1.95, .481)
        tuft(s*1.716, .021, 1.681, 1.101, marsh._MOSS)


def _cocoons():
    """Use a continuous ribbed carapace for each hanging egg case."""
    forest._pool(0, .162, 1.243, True)
    for i in range(6):
        a = 1.165+i*.791
        x, z = 1.876*sin(a), 1.771*cos(a)
        h = 3.473-1.22*cos(a)
        roots(x, z, .601)
        limb([(x, 0, z, .183), (x*1.172, h*.59, z*1.083, .151),
              (x, h, z, .126), (x*.543, h-.271, z*.519, .068)], "615733")
        tuft(x, h-.372, z, .697, marsh._MOSS)
        u, v = x*.547, z*.531
        with finish("Leaf"):
            m.strip((u, h-1.672, v), (u, h-.234, v), pick(marsh._MOSS),
                    [(j/8, .104+.291*sin(j*tau/16)) for j in range(9)], 8, rough=.078)
        for j in range(3):
            drum(u, v, h-1.264+.259*j, .063, .418-.062*abs(1-j), swamp.trim, 7)
        lantern(u, h-1.921, v, .228, swamp.light)


def _jetty(x, height, high):
    """Tusk-tipped mooring posts. Leave the den masks in full view."""
    y = height+(.446 if high else .148)
    for s in (-1, 1):
        u = x+s*.282
        drum(u, .498, 0, y, .061, m.post, 7)
        for h in (height-.067, y-.054):
            drum(u, .498, h, .045, .073, m.timber, 7)
        horn(u, y-.01, .498, s, .296, bone)
        if high:
            lantern(u, y-.198, .571, .067, swamp.light)
        m.beam((u, y-.083, .503), (u, height*.25+.057, .833), .047, m.bark)
    if high:
        m.beam((x-.387, y, .504), (x+.387, y, .504), .073, m.wood)


def _bayou(key):
    w, h, front = MARSH[key]
    small = w < 2
    if key in ("kappa", "lizardman"):
        draw = partial(_stilt, key == "kappa")
    elif key == "mantis":
        draw = _cocoons
    else:
        draw = partial(forest._DWELLINGS[key], False)
    fit(draw, w, h, -.91, front)
    x = .5 if small else 0
    height = {"kappa": .427, "lizardman": .441, "shaman": .332}.get(key, .228)
    _walk(x, height, .037 if small else .164, True)
    _jetty(x, height, key in ("mantis", "lizardman", "wyvern"))
    if key in ("kappa", "lizardman"):
        with forest._at(-.514, 0, .484, .257):
            forest._pool(0, 0, 1.054, key == "kappa")
    if small:
        # Broken masonry and sedges on the bank opposite the landing.
        for i in range(3):
            u, v = -.737+.237*i, .722+.033*sin(i)
            m.rubble(u, 0, v, .096, rand(.073, .223), pick(marsh._BLOCK))
            tuft(u, .061, v, .102, marsh._MOSS, 4)


# The split oak and the drowned vault occupy six cells. Build at map scale
# so the branch tapers and the thicknesses of the arches survive the fit.
# ~150 × 145 px at 15 m, 2–2.25 m high. 72–76.5k planning, 12k absolute.
_BARK = ("625044", "504239", "735843", "865f44", "594538")
_SPLIT = ("b3784c", "cd995f", "986141", "ddb877")


def _half_trunk(side, spine):
    """Concave break down to the roots. Fold the bark back over the
    splintered edge, leaving a dark narrow channel between the halves."""
    section = [(1, 0), (.81, .38), (.92, .63), (.55, .93), (.24, .81), (.02, 1.08),
               (-.38, .92), (-.69, .99), (-.52, .645), (-.81, .381),
               (-.42, .184), (-.69, -.13), (-.55, -.66), (-.14, -.92),
               (.42, -.87), (.79, -.621), (.74, -.293)]
    rings = []
    for i, (x, y, z, r) in enumerate(spine):
        t = .19*sin(i*1.351)-.033*i
        ring = []
        for u, v in section:
            length = r*rand(.88, 1.139)
            ring.append((x+side*length*(u*cos(t)-v*sin(t)),
                         max(0, y+rand(-.064, .071)) if i else 0,
                         z+length*(u*sin(t)+v*cos(t))))
        rings.append(ring)
    with finish("Bark"):
        for j in range(len(section)):
            m.face([spine[-1][:3], rings[-1][j], rings[-1][j-1]][::side], "926a46")
            colour = pick(_SPLIT if 8 <= j <= 10 else _BARK)
            for i, (a, b) in enumerate(zip(rings, rings[1:])):
                face = [a[j-1], b[j-1], b[j], a[j]]
                m.face(face[::side], colour, rand(.76, 1.11)*min(1, .53+i*.29))
            if j in (0, 2, 4, 6, 7, 9, 14):
                limb([(*q[j], p[3]*rand(.061, .128)) for q, p in zip(rings, spine)],
                     pick(_BARK if j != 9 else _SPLIT), 5)
        # Tough strips of sapwood left standing where the lightning ran out.
        for j in (7, 8, 9, 10):
            x, y, z = rings[-3][j]
            limb([(x, y-.082, z, .051), (*rings[-2][j], .034),
                  (x-side*rand(.009, .155), y+rand(.317, .603), z+.062, .004)], pick(_SPLIT), 5)


def _prop(foot, fork, width):
    """A squared shore with a bearing shoe, a scarf repair and dark
    bindings. The grain and collars follow the load, even on the lean."""
    a, b = np.array(foot), np.array(fork)
    d = b-a
    length = np.linalg.norm(d)
    cross = m.unit(np.cross(d, [0, 0, 1]))
    face = m.unit(np.cross(cross, d))
    m.rubble(a[0], 0, a[2], width*1.34, .169, pick(m.granite))
    with finish("Timber"):
        m.beam(a, b, width, "c4ae80")
        for t in (.11, .863):
            m.beam(a+d*t, a+d*t+d*.042/length, width*1.29, "8c6a47")
        # A split face patched from one side with two different joints.
        for p, q in ((.342, .579), (.57, .806)):
            m.beam(a+p*d+face*width*.521, a+q*d+face*width*.521, width*.76, pick(wood._HEWN), .43)
        for t in (.412, .688, .935):
            for i in range(3):
                p = a+d*(t+i*.019/length)
                m.rod(p, p+d*.017/length, width*.794, pick(("654532", "98724b", "725338")), 9)
        m.beam(b-cross*.165, b+cross*.165, width*1.051, "d7c7a2")


def _branch(nodes, living):
    """An old branch, then a short succession of bent, tapering twigs.
    Only the sheltered eastern tips still carry their leaves."""
    colour = pick(_BARK) if living else pick(("8c7557", "9d815e", "745e4c"))
    with finish("Bark"):
        limb(nodes, colour, 8)
        for j, (x, y, z, r) in enumerate(nodes[-3:-1]):
            u = (1 if j else -1)*rand(.111, .221)
            v = rand(.088, .192)*(-1 if z > 0 else 1)
            h = rand(.145, .249)
            elbow = x+u*.44, y+h*.662, z+v
            tip = x+u, y+h, z+.824*v
            limb([(x, y, z, r*.67), (*elbow, r*.397), (*tip, .007)], colour, 5)
            limb([(*elbow, .018), (x+.18*u, y+h, z+v, .011),
                  (x-.101*u, y+h+.046, z+1.406*v, .004)], colour, 5)
    if living:
        for node in nodes[-2:]:
            p = np.array(node[:3])
            # Discontinuous shelves of leaves, with several pale new shoots.
            for i in range(7):
                spray(p, i*2.39+rand(-.18, .18), rand(.132, .271), rand(-.072, .112),
                      ("53703b", "84933f", "95a658", "537348", "938a46"), 6)


def _treant():
    # The two staves twist away from one another. Keep the high bleached
    # fork over the left-hand braces, clear of the owner's flag.
    _half_trunk(-1, [(-.379, 0, -.051, .472), (-.312, .245, -.084, .39),
                     (-.381, .443, -.123, .349), (-.284, .678, -.188, .323),
                     (-.315, .888, -.148, .293), (-.491, 1.092, -.091, .263),
                     (-.651, 1.211, -.088, .203), (-.721, 1.402, -.113, .104)])
    _half_trunk(1, [(.371, 0, -.088, .462), (.344, .268, -.084, .394),
                    (.253, .457, -.189, .348), (.229, .627, -.206, .33),
                    (.16, .889, -.218, .277), (.202, 1.101, -.246, .239),
                    (.39, 1.272, -.254, .205), (.508, 1.476, -.196, .116)])
    with finish("Bark"):
        for s in (-1, 1):
            # The forward roots curl around the worn threshold.
            for i, (u, v) in enumerate(((.319, .831), (.765, .679), (1.189, .419),
                                        (1.24, -.224), (.903, -.746), (.317, -.827))):
                u *= s
                v *= rand(.827, 1.017)
                a = .491*s
                h = rand(.23, .42)
                p = (a*.79+u*.31, h, v*.319, .174)
                q = (a*.293+.74*u, h*.347, v*.819, .084)
                limb([(.312*s, h+.259, -.107, .161), p, q, (u, .021, v, .016)], pick(_BARK), 8)
                limb([(*p[:3], .086), (q[0]+s*.11, .087, q[2]-.047, .057),
                      (u-.117*s, .014, v-.106, .012)], pick(_BARK), 5)
                if i < 4:
                    tuft(q[0]-.08*s, .086, q[2], .141, wood._MOSS, 5)
    _branch([(-.588, 1.165, -.108, .219), (-.718, 1.397, -.101, .173),
             (-.598, 1.612, -.258, .114), (-.661, 1.816, -.372, .077),
             (-.522, 1.963, -.479, .05), (-.516, 2.177, -.589, .009)], False)
    _branch([(-.645, 1.343, -.112, .126), (-.932, 1.418, .032, .098),
             (-1.023, 1.644, .116, .062), (-1.165, 1.751, .037, .033),
             (-1.242, 1.964, .083, .008)], False)
    _branch([(-.64, 1.572, -.247, .103), (-.392, 1.726, -.155, .068),
             (-.332, 1.963, -.108, .039), (-.179, 2.086, -.228, .009)], False)
    _branch([(-.558, 1.155, -.032, .139), (-.563, 1.338, .242, .101),
             (-.741, 1.432, .477, .062), (-.638, 1.611, .553, .014)], False)
    _branch([(.298, 1.169, -.268, .219), (.511, 1.409, -.143, .166),
             (.458, 1.756, -.119, .111), (.568, 1.898, -.34, .079),
             (.654, 2.113, -.366, .021)], True)
    _branch([(.449, 1.391, -.151, .158), (.716, 1.475, -.132, .105),
             (.871, 1.707, -.096, .067), (1.046, 1.839, .016, .038)], True)
    _branch([(.443, 1.689, -.129, .105), (.31, 1.826, -.421, .086),
             (.063, 1.941, -.561, .054), (.186, 2.074, -.547, .027)], True)
    _branch([(.227, .982, -.084, .146), (.44, 1.213, .194, .123),
             (.765, 1.33, .239, .091), (.885, 1.497, .41, .062), (.985, 1.572, .514, .022)], True)
    _prop((-1.119, .087, .333), (-.79, 1.358, -.061), .103)
    _prop((-.61, .094, .611), (-.749, 1.323, -.017), .089)
    m.beam((-1.048, .395, .239), (-.688, .778, .263), .073, m.timber)
    # Worn sill, then the path into the hollow. A single amber work lamp
    # hangs clear of the splinters under the slanting shore.
    for i in range(5):
        z = .309+i*.109
        m.box(.009-.034*sin(i), 0, z, .53-.051*cos(i), .234-.036*i, .112, pick(wood._HEWN), .042)
    m.beam((-.694, .856, .215), (-.372, .867, .391), .048, m.timber)
    m.rod((-.417, .854, .363), (-.417, .687, .363), .015, m.iron, 5)
    lantern(-.417, .503, .363, .093, "ffad4b")
    for y in (.491, .662):
        drum(-.417, .363, y, .039, .083, m.brass, 7)


_LIME = ("a49d7d", "b6ac8a", "988e75", "c4ba92", "8e8973")
_SOAKED = ("445748", "626849", "343f37", "5a6956", "797555")
_COPPER = ("496750", "637653", "597364", "546054", "465d53")


def _voussoir(outside, inside, tint):
    """A closed, individually cut wedge. The stones work round the
    curved wall, across the arch or up the slope of a vault."""
    a, b = np.array(outside), np.array(inside)
    if np.dot(np.cross(a[1]-a[0], a[2]-a[0]), np.mean(a-b, axis=0)) < 0:
        a, b = a[::-1], b[::-1]
    m.face(a, tint)
    m.face(b[::-1], tint, .689)
    for j in range(4):
        m.face([a[j], a[j-1], b[j-1], b[j]], tint, rand(.778, 1.01))


def _vault():
    """A seven-bay arcade. The near bays are under water and the left
    part of the drum has subsided, taking several courses with it."""
    bay = tau/11

    def stone(t, y, depth=1):
        return (1.094*sin(t)*depth, y+.064*sin(t)-.097*(1-cos(t)), -.035-.708*depth*cos(t))

    def roof(t, angle, depth=1):
        # The roof has settled to one side. Preserve a broad shoulder on
        # the right, with the torn copper sloping into the central breach.
        x, y, z = stone(t, .949+.516*sin(angle)*depth, cos(angle)*depth)
        return (x+.123*(1-cos(angle)), y+.13*sin(t)*sin(angle),
                z+.219*(1-cos(angle)))

    for i in range(8):
        t = (i-3.5)*bay
        x, y, z = stone(t, .543)
        m.box(x, 0, z, .248, .262, .243, pick(_SOAKED), .07)
        taper((x, .204, z), (x, y, z), .121, .095, pick(_LIME), 9)
        m.box(x, y-.067, z, .237, .099, .229, pick(_LIME), .051)
        if i == 7:
            break
        # Spring the arch from the two capitals. Each voussoir has its
        # own intrados, outer face and depth back into the arcade.
        for j in range(7):
            def arch(depth):
                def point(k, radius):
                    a = k*tau/14
                    return stone(t+bay*(.5-.499*radius*cos(a)), .543+.254*radius*sin(a), depth)
                return [point(j+.013, .737), point(j+.013, 1.043),
                        point(j+.987, 1.043), point(j+.987, .737)]
            _voussoir(arch(rand(1.065, 1.096)), arch(.894), pick(_LIME))
        # Masonry between the haunches and the cornice.
        for j in range(4):
            def backing(depth):
                def rise(k):
                    return .54+.254*(1-(k/2-1)**2)**.5
                a, b = t+j*bay/4, t+(j+1)*bay/4
                return [stone(a, rise(j), depth), stone(b, rise(j+1), depth),
                        stone(b, .941, depth), stone(a, .941, depth)]
            _voussoir(backing(1.023), backing(.932), pick(_SOAKED))
        for j in range(2):
            a, b = t+bay*(j+.008)/2, t+bay*(j+.992)/2
            cornice = [(a, .847), (a, .981), (b, .981), (b, .847)]
            _voussoir([stone(u, h, 1.109) for u, h in cornice],
                      [stone(u, h, .864) for u, h in cornice], pick(_LIME))
        # The copper skin ends on different joints. Widen the missing
        # quarter into a jagged oculus, exposing the black water below.
        for j in range(3):
            courses = (0, 1, 1, 3, 2, 1, 1, 2, 2, 3, 3, 4, 5, 4, 5, 5, 5, 4, 4, 2, 0)[3*i+j]
            for k in range(courses):
                a, b = t+bay*(j+.006)/3, t+bay*(j+.994)/3
                low, high = k*.269, (k+1)*.269
                cut = rand(-.129, .056) if k == courses-1 else 0
                corners = [(a, low), (a, high+cut), (b, high), (b, low)]
                depth = rand(.967, .998)
                _voussoir([roof(u, h, depth) for u, h in corners],
                          [roof(u, h, .898) for u, h in corners], pick(_COPPER))
        # Carved ribs remain in projection above the torn sheets.
        for j in range((1, 4, 2, 3, 5, 5, 4)[i]):
            a, b = .269*j, .269*(j+1)
            wide = .051+.009*j
            corners = [(t-wide, a), (t+wide, a), (t+wide, b), (t-wide, b)]
            _voussoir([roof(u, h, 1.105) for u, h in corners],
                      [roof(u, h, .928) for u, h in corners], pick(_LIME))
    for t in (-1.899, -1.533, -.641, .544, 1.381, 1.908):
        x, y, z = stone(t, .976, 1.028)
        tuft(x, y, z, .144, marsh._MOSS, 4)


def _pool():
    """Nearly black at depth, tinted along the submerged masonry.
    Keep the brightest narrow ripples under the carved necks."""
    def point(a, r):
        return (1.104*r*sin(a), .203, -.036+.707*r*cos(a))
    with finish("Water"):
        for i in range(28):
            a, b = tau*i/28, tau*(i+1)/28
            m.face([(0, .203, -.036), point(a, .437), point(b, .437)], "0b2327")
            for inner, outer, tint in ((.437, .748, "134044"), (.748, .928, "226261"), (.928, 1.03, "233a33")):
                m.face([point(a, inner), point(a, outer), point(b, outer), point(b, inner)], tint)
    for x, z, radius in ((-.336, -.154, .36), (.539, .004, .288), (-.682, .183, .248)):
        with finish("Water"):
            for i in range(7):
                a = rand(-1.513, 1.84)
                r = radius*rand(.517, 1.231)
                width = rand(.008, .019)
                reach = rand(.32, .76)
                def glint(t, v):
                    return (x+v*sin(t), .206+i*.0006, z+v*cos(t)*.804)
                tint = pick(("227978", "379993", "47b4ae"))
                for j in range(3):
                    u, v = a+reach*j/3, a+reach*(j+1)/3
                    m.face([glint(u, r-width*.34), glint(u, r+width),
                            glint(v, r+width), glint(v, r-width*.34)], tint)


def _gargoyle(origin, angle, scale):
    """Two weathered jaws. A dark open rain channel runs between
    the brows and over the chipped end of the upper lip."""
    forward = np.array([sin(angle), 0, cos(angle)])
    across = np.array([cos(angle), 0, -sin(angle)])

    def point(t, u, h):
        return np.array(origin)+scale*(t*forward+u*across+[0, h, 0])

    # Distance along the snout, height of the cutting edge, half-width.
    # The carved stone projects further on one side of the open gutter.
    stations = [(-.126, .071, .095), (.012, .134, .196), (.137, .078, .148),
                (.216, .043, .089), (.321, -.024, .077), (.389, -.117, .038)]
    for sign in (-1, 1):
        def slice_at(t, h, r):
            root = .193*sign*r
            tip = sign*r
            return (point(t, root, h-.052), point(t, tip*.754, h+.009*sign),
                    point(t, tip, h-.062), point(t, tip*.77, h-.126),
                    point(t, root, h-.117))
        slices = [slice_at(*s) for s in stations]
        for i, (a, b) in enumerate(zip(slices, slices[1:])):
            tint = pick(("5e6650", "727357", "596751", "49584a"))
            for j in range(5):
                colour = "273f39" if j == 0 else tint if j < 3 else "374c42"
                m.face([a[j-1], b[j-1], b[j], a[j]][::sign], colour)
            if sign == 1:
                # Mineral stain in the bottom of the trough.
                t, y, r = stations[i]
                u, h, s = stations[i+1]
                m.face([point(t, -.21*r, y-.058), point(u, -.21*s, h-.058),
                        point(u, .21*s, h-.058), point(t, .21*r, y-.058)], "142d2c")
        m.face(slices[-1][::-sign], "39443d")
        # Swept brow over a deep socket, turned up towards the sky.
        limb([(*point(.162, .101*sign, .029), .046*scale),
              (*point(.036, .153*sign, .134), .062*scale),
              (*point(-.125, .167*sign, .167), .041*scale),
              (*point(-.228, .212*sign, .217), .013*scale)], "788269", 6)
        m.strip(point(-.023, .194*sign, .065), point(.169, .139*sign, .019),
                "182825", [(0, .018*scale), (.444, .051*scale), (1, .011*scale)], 6)
        m.rod(point(.029, .226*sign, .077), point(.091, .197*sign, .059),
              .013*scale, "568e82", 5)
        # Eroded canine on one edge and a short broken stump on the other.
        taper(point(.263, .059*sign, -.078),
              point(.24, .074*sign, -.237 if sign == 1 else -.162),
              .041*scale, .009*scale, "a79a70", 5)
    limb([(*point(-.11, 0, -.048), .102*scale), (*point(.022, -.016, -.145), .094*scale),
          (*point(.144, -.041, -.241), .063*scale), (*point(.302, -.059, -.281), .026*scale)],
         "59644e", 7)
    for t, u, h in ((.202, -.064, -.241), (.267, -.032, -.268)):
        taper(point(t, u, h), point(t+.026, u-.019, h+.097), .031*scale, .007*scale, "918765", 5)


def _serpent(spine, angle, scale):
    """Three carved spouts. Only the broken stump survives on the near rib."""
    limb(spine, "485f50", 9)
    for j, (a, b) in enumerate(zip(spine, spine[1:])):
        p, q = np.array(a[:3]), np.array(b[:3])
        axis = m.unit(q-p)
        normal = m.unit(np.cross(axis, [0, 0, 1]))
        # Serrated keel where bronze plates have torn free of the rib.
        if j >= 2 and angle is not None:
            heel = p-normal*a[3]*.757
            tip = heel+scale*(-normal*rand(.107, .184)+axis*.094-[0, 0, .068])
            m.strip(heel, tip, pick(_SOAKED), [(0, a[3]*.683), (.68, a[3]*.459), (1, .035)],
                    5, rough=.076, aspect=.62)
        # Thin worn collars at the joints between courses of stone.
        u = p+(q-p)*.119
        m.rod(u, u+axis*.044*scale, a[3]*1.106, pick(_LIME if j < 2 else _COPPER), 8)
    if angle is not None:
        _gargoyle(spine[-1][:3], angle, scale)
    else:
        x, y, z, _ = spine[-1]
        for dx, dz, h in ((-.09, -.053, .165), (.066, -.059, .082), (.034, .074, .059)):
            m.rubble(x+dx, y-.094, z+dz, .083, h+.094, pick(_LIME))
        drum(x, z, y-.026, .045, .081, "172628", 7)


def _hydra():
    _pool()
    _vault()
    _serpent([(-.336, .073, -.154, .179), (-.484, .344, -.092, .179),
              (-.477, .666, -.137, .144), (-.271, .986, -.081, .136),
              (-.206, 1.384, -.107, .158), (-.288, 1.696, -.197, .142),
              (-.474, 1.824, -.161, .144), (-.621, 1.872, -.057, .139)], -1.153, 1.15)
    _serpent([(.539, .066, .004, .152), (.407, .379, .041, .154),
              (.392, .73, .139, .144), (.604, 1.027, .092, .128),
              (.737, 1.314, .116, .124), (.715, 1.493, .176, .123),
              (.608, 1.558, .269, .108)], -.687, .947)
    _serpent([(-.682, .059, .183, .138), (-.799, .362, .214, .135),
              (-.831, .589, .306, .132), (-.719, .787, .286, .142)], None, .728)
    # Fallen springers dam the basin. One arc of masonry has rolled
    # towards the bank. Leave a gap for the keeper's worn landing.
    for s in (-1, 1):
        for j in range(12):
            a = .279+.183*j
            u, v = s*1.084*sin(a), -.039+.738*cos(a)
            r = rand(.119, .181)
            m.stone(u, 0, v, r, rand(.262, .479), pick(_SOAKED), n=5)
            if j in (0, 3, 8):
                tuft(u, .196, v, .155, marsh._MOSS, 4)
    for i in range(6):
        t = .336+i*.185
        p = (.31+.786*sin(t), .05+.151*sin(t), .089+.537*cos(t))
        m.box(*p, .168, .229+.183*sin(t), .236, pick(_LIME), .081)
    for i in range(4):
        z = .409+.123*i
        x = -.021+.049*sin(i*1.733)
        m.box(x, 0, z, .583+.039*i, .356-.079*i, .129, pick(_LIME), .042)
    with finish("Glow"):
        m.beam((-.263, .353, .363), (.106, .357, .356), .021, "318480")


MODELS = {"dwelling.sylvan."+key: partial(_grove, key) for key in WOOD}
MODELS.update({"dwelling.swamp-bestiary."+key: partial(_bayou, key) for key in MARSH})
MODELS["dwelling.sylvan.treant"] = _treant
MODELS["dwelling.swamp-bestiary.hydra"] = _hydra
