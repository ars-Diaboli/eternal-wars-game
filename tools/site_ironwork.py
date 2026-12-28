"""One-cell guard towers and shared fittings for gates and the prison. Y up, one unit per cell."""
from math import cos, sin, tau

from site_art import finish, m


steel = ("625f5c", "716967", "625554", "6e6c6c", "585659")
rust = ("895840", "85563f", "704639")
stone = ("938375", "9c9181", "b3a289", "ada595", "8c877c")
edge, bronze, gilt = "aba596", "b4834c", "edc780"


def panel(x, y, z, angle, east=False, width=1):
    """Raise the reading face towards the travel camera."""
    def at(u, v, d):
        a, b = v*cos(angle)+d*sin(angle), d*cos(angle)-v*sin(angle)
        return (x+b, y+a, z-u*width) if east else (x+u*width, y+a, z+b)
    return at


def plate(at, shape, back, front, pigment, bevel=1):
    """Extrude a convex, anticlockwise pattern, optionally leaving a worn chamfer."""
    lo = [at(u, v, back) for u, v in shape]
    hi = [at(u*bevel, v*bevel, front) for u, v in shape]
    m.face(lo[::-1], pigment, .66)
    for i in range(len(lo)):
        m.face([lo[i-1], lo[i], hi[i], hi[i-1]], pigment, m.rand(.67, 1.18))
    m.face(hi, pigment)


def roundel(n, r, x=0, y=0):
    return [(x-r*sin(tau*i/n), y+r*cos(tau*i/n)) for i in range(n)]


def stud(at, u, v, d, size, tint=edge):
    m.strip(at(u, v, d), at(u, v, d+size), tint, [(0, size), (1, .53*size)], 5)


def keyhole(at, n, d, size, tint):
    r = .061*size
    head = roundel(n, r, y=.046*size)
    if n == 3:
        # A downward bow follows the keymaster's key and avoids an upward arrow.
        head = [(u*1.14, .108*size-v) for u, v in reversed(head)]
    plate(at, head, d, d+.009, tint)
    plate(at, [(u*r, v*r) for u, v in ((-.27, .5), (-.53, -1.32), (.53, -1.32), (.27, .5))],
          d, d+.011, tint)


def escutcheon(at, tint, sides):
    shield = [(0, .224), (-.155, .159), (-.146, -.045), (-.096, -.146),
              (0, -.231), (.096, -.146), (.146, -.045), (.155, .159)]
    plate(at, shield, -.048, 0, m.pick(steel))
    # Deep forged lip beyond the enamel. Let the crown shade the field.
    for i, (u, v) in enumerate(shield):
        x, y = shield[i-1]
        m.face([at(x, y, -.006), at(x*1.065, y*1.054, .043),
                at(u*1.065, v*1.054, .043), at(u, v, -.006)], m.pick(rust))
        m.face([at(x*1.065, y*1.054, .043), at(x*.957, y*.963, .041),
                at(u*.957, v*.963, .041), at(u*1.065, v*1.054, .043)],
               edge if i in (0, 1, 7) else bronze)
    plate(at, shield, -.003, .018, gilt, .96)
    field = [(.865*u, .87*v) for u, v in shield]
    # Hammered enamel catches light differently on each face. Reserve emission for the lantern.
    with finish("Weathered"):
        for i, (u, v) in enumerate(field):
            m.face([at(*field[i-1], .019), at(u, v, .019), at(0, 0, .029)], tint,
                   (.87, 1.15, .81, .64, .89, .72, 1.04, 1.18)[i])
    # Light key silhouette and a dark inset, including on the black enamel.
    keyhole(at, sides, .028, 1.37, "ffde92")
    keyhole(at, sides, .04, .94, "2c2020")
    for s in (-1, 1):
        for v in (.125, -.022):
            stud(at, .107*s, v, .028, .014, gilt)
        m.beam(at(.109*s, -.055, .029), at(0, -.17, .029), .013, bronze)
    stud(at, 0, .157, .028, .016, gilt)


def writ(at, tint, sides):
    # A tall pointed tablet, rolled vellum, cut ribbon ends and a thick wax stamp.
    tablet = [(-.151, .146), (-.151, -.159), (-.121, -.18), (.121, -.18), (.151, -.159),
              (.151, .146), (0, .264)]
    plate(at, tablet, -.05, .006, bronze, .96)
    with finish("Weathered"):
        plate(at, [(u*.88, v*.904) for u, v in tablet], .004, .022, "503427")
        for s in (-1, 1):
            m.beam(at(.132*s, -.169, .025), at(.132*s, .145, .025), .037, "87593d")
            m.beam(at(-.14, .142*s, .03), at(.14, .142*s, .03), .029, "a7774c")
        # A dog-eared writ lifts clear of its backing beside a single iron tack.
        plate(at, [(-.097, .117), (-.104, -.053), (-.055, -.096), (.105, -.101), (.098, .117)],
              .022, .033, "f2d6a1")
        m.face([at(-.104, -.053, .033), at(-.074, -.078, .066), at(-.055, -.096, .033)], "c99a61")
        m.rod(at(-.111, .107, .042), at(.117, .11, .042), .016, "ffe3aa", 6)
    stud(at, -.055, .11, .054, .024, "393130")
    for s in (-1, 1):
        stud(at, s*.129, -.14, .044, .014, m.pick(steel))
    for i, end in enumerate((.042, .07, .061, .001)):
        y = .069-.032*i
        m.beam(at(-.068, y, .043), at(end, y, .043), .012, "845c39")
    for s in (-1, 1):
        m.beam(at(.016, -.058, .042), at(.019+.048*s, -.146, .046), .029, "88251c")
        m.beam(at(s*.143, .143, .019), at(0, .262, .019), .031, edge)
    plate(at, roundel(sides, .057, .025, -.065), .043, .07, "ac3426", .85)
    stud(at, .025, -.065, .069, .019, gilt)
    with finish("Glow"):
        plate(at, roundel(8, .035, y=.181), .021, .033, tint)


def lock_shield(tint, sides):
    """One full-size embossed lock plate. Its cut matches the corresponding tent."""
    at = panel(0, 1.601, .344, .222, width=.906)
    shield = [(0, .353), (-.316, .258), (-.293, -.045), (-.212, -.194),
              (0, -.328), (.212, -.194), (.293, -.045), (.316, .258)]
    with finish("Alloy"):
        plate(at, shield, -.029, .001, "393336", .982)
        plate(at, shield, 0, .02, bronze, .96)
        plate(at, [(u*.964, v*.964) for u, v in shield], .019, .025, gilt, .975)
        with finish("Weathered"):
            field = [(u*.879, v*.879) for u, v in shield]
            for i, uv in enumerate(field):
                m.face([at(*field[i-1], .026), at(*uv, .026), at(0, 0, .041)],
                       tint, (1.09, 1.24, .93, .71, .76, .9, 1.18, 1.03)[i])
        for s in (-1, 1):
            for x, y in ((.253, .203), (.235, -.03), (.171, -.149)):
                stud(at, s*x, y, .027, .018, gilt)
        # Recess the cut in a wide brass surround, with a glint inside the lock.
        keyhole(at, sides, .041, 2.45, "ffdb86")
        keyhole(at, sides, .053, 1.68, "180f14")
        with finish("Glow"):
            plate(at, roundel(sides, .019, 0, .087), .065, .069, "ffb041")


def watchtower():
    """Coursed ashlar around a hollow square shaft with four dressed corners."""
    for side in (-1, 1):
        m.box(side*.34, 0, 0, .143, 1.24, .81, "625c55")
        m.box(0, 0, side*.303, .626, 1.24, .125, "534c45")
        for j in range(9):
            y = .008+j*.136
            radius = .344 if j < 2 else .319
            for z in (-1, 1):
                m.box(side*radius, y, z*radius, .201 if j%2 else .182, .133,
                      .178 if j%2 else .205, m.pick(stone), .031)
            m.box(side*(radius+.033), y, 0, .14, .133, .452, m.pick(stone), .029)
            for x in (-1, 1):
                m.box(x*.113, y, side*(radius+.016), .222, .133, .112, m.pick(stone), .022)
        m.box(side*.355, .174, 0, .193, .098, .873, "938578", .023)
        m.box(0, .174, side*.393, .546, .098, .101, "807567", .022)
        for j in range(5):
            m.rubble(side*m.rand(.205, .389), .004, .425,
                     m.rand(.029, .054), m.rand(.061, .128), m.pick(stone+m.moss))
        # Arrow loops recessed between the quoins on the flanks.
        m.box(side*.414, .634, 0, .026, .287, .056, "241f1b")
        for z in (-.078, .078):
            m.box(side*.414, .632, z, .04, .302, .082, m.pick(stone), .021)
        for h in (.586, .926):
            m.box(side*.418, h, 0, .053, .055, .275, m.pick(stone), .022)


def threshold():
    """A closed iron-bound door and worn sill below the heraldry."""
    m.box(0, 0, .412, .521, .091, .124, "b0a393", .028)
    with finish("Timber"):
        for i in range(-3, 4):
            x = i*.061
            m.box(x, .081, .428, .059, .512+(.217**2-x*x)**.5, .033, m.pick(m.roof_oak))
    for side in (-1, 1):
        for j in range(4):
            m.box(side*.252, .081+j*.129, .418, .089, .125, .088, m.pick(stone), .029)
    m.arch(0, .593, .421, .249, 11, stone, .082)
    with finish("Alloy"):
        for h in (.176, .48):
            m.box(0, h, .45, .419, .056, .019, "48403a")
            for i in (-2, -1, 1, 2):
                m.rod((i*.085, h+.028, .457), (i*.085, h+.028, .477), .012, bronze, 6)
        m.box(0, .259, .45, .081, .164, .022, bronze)
        keyhole(panel(0, .337, .46, 0), 8, .012, .48, "2a2021")


def battlements(pigment):
    """Projecting corbel course, timber wall walk and stone merlons."""
    for side in (-1, 1):
        for t in (-.319, -.108, .108, .319):
            m.box(side*.407, 1.022, t, .111, .155, .109, m.pick(stone), .024)
            m.box(t, 1.022, side*.407, .109, .155, .111, m.pick(stone), .024)
        m.box(side*.39, 1.169, 0, .157, .103, .923, m.pick(stone), .012)
        m.box(0, 1.169, side*.396, .617, .103, .149, m.pick(stone), .012)
        m.box(side*.356, 1.263, -.028, .14, .361, .776, "776d60")
        with finish("Timber"):
            m.box(0, 1.491, -.251 if side < 0 else .257, .69, .067, .055, "724431")
            for j in range(5):
                m.box(side*(.227+j*.02), 1.541, -.029, .02, .061, .627, m.pick(m.roof_oak))
        for j in range(3):
            m.box(side*.38, 1.26+j*.127, -.049, .117, .122, .514, m.pick(stone), .025)
        with finish("Weathered"):
            m.box(side*.446, 1.511, -.045, .023, .085, .602, pigment)
        for z in (-.358, .354):
            for j in range(4):
                m.box(side*.376, 1.265+j*.143, z, .175, .142, .187, m.pick(stone), .021)
            m.box(side*.376, 1.828, z, .199, .071, .219, "b3a68f", .022)
        for z in (-.214, .102):
            m.box(side*.373, 1.614, z, .14, .06, .157, "ad9b83", .017)
        m.box(side*.374, 1.62, -.051, .155, .193, .154, m.pick(stone), .015)
        m.box(side*.374, 1.811, -.051, .185, .052, .174, "c1b196", .021)
    for j in range(3):
        m.box(0, 1.254+j*.129, -.354, .626, .124, .143, m.pick(stone), .023)
    for j in range(-2, 3):
        m.box(j*.103, 1.547, -.284, .098, .065, .134, m.pick(m.roof_oak), .011)
    m.box(0, 1.638, -.357, .213, .213, .162, m.pick(stone), .024)
    m.box(0, 1.844, -.357, .232, .067, .193, "bdaa91", .021)
    with finish("Timber"):
        m.box(0, 1.267, .249, .613, .291, .058, "633824")
    with finish("Alloy"):
        for y in (1.304, 1.501):
            m.box(0, y, .268, .722, .045, .059, bronze)


def wall_lantern(x):
    with finish("Alloy"):
        m.box(x, .602, .412, .092, .19, .059, m.pick(steel))
        m.rod((x, .676, .422), (x, .688, .454), .035, bronze, 6)
        m.rod((x, .68, .441), (x, .719, .441), .061, bronze, 8)
        with finish("Glow"):
            m.rod((x, .714, .441), (x, .863, .441), .046, "ffb94b", 6)
        for s in (-1, 1):
            m.rod((x+s*.032, .712, .474), (x+s*.032, .866, .474), .009, "594235", 5)
        m.strip((x, .858, .441), (x, .96, .441), "746154",
                [(0, .062), (.25, .066), (1, .013)], 6, aspect=.61)


def scriptorium():
    """Corbelled stone foot and braced oak reading room."""
    for side in (-1, 1):
        m.box(side*.344, 0, 0, .118, .876, .771, "675b53")
        m.box(0, 0, side*.344, .597, .876, .11, "706456")
        for j in range(6):
            h = j*.145
            for z in (-1, 1):
                m.box(side*.331, h, z*.33, .189 if j%2 else .21, .144,
                      .208 if j%2 else .171, m.pick(stone), .017)
            for x in (-1, 1):
                m.box(side*.37, h, .109*x, .09, .142, .214, m.pick(stone), .022)
                m.box(x*.117, h, side*.354, .228, .142, .112, m.pick(stone), .012)
        m.box(side*.372, .037, 0, .156, .121, .866, "968b73", .031)
        for z in (-.322, .322):
            m.box(side*.371, .715, z, .161, .152, .155, m.pick(stone), .019)
        for j in range(5):
            m.rubble(side*m.rand(.24, .405), .003, .42,
                     m.rand(.029, .05), m.rand(.033, .117), m.pick(stone+m.moss))
        with finish("Timber"):
            m.box(0, .855, side*.364, .851, .104, .138, m.post)
            m.box(side*.381, .852, 0, .119, .108, .749, m.wood)
            m.box(0, 1.221, side*.352, .828, .099, .109, "794429")
            for z in (-.324, .321):
                m.box(side*.35, .953, z, .09, .348-.59*z, .089, m.wood)
            m.box(side*.35, .958, 0, .068, .47, .061, m.post)
            m.beam((side*.391, .949, -.267), (side*.391, 1.255, -.028), .057, m.post)
            m.beam((side*.391, 1.255, .026), (side*.391, .949, .273), .057, m.post)
            m.beam((side*.366, 1.271, .338), (side*.366, 1.677, -.338), .082, m.wood)
            m.beam((side*.377, 1.299, -.27), (side*.377, 1.494, -.032), .055, m.post)
            m.box(side*.346, 1.25, 0, .089, .057, .697, m.wood)
        m.box(side*.346, .944, 0, .055, .342, .59, "dbbc8f")
        m.box(0, .955, side*.323, .621, .286, .056, "c1a17c")
        m.face([(side*.355, 1.287, -.326), (side*.355, 1.287, .32),
                (side*.355, 1.665, -.326)][::side], "d5b686")
        with finish("Timber"):
            for z in (-.085, .085):
                m.box(side*.419, .392, z, .032, .308, .041, m.post)
            for h in (.37, .664):
                m.box(side*.423, h, 0, .045, .046, .211, m.wood)
            m.box(side*.423, .404, 0, .043, .272, .015, m.wood)
            m.box(side*.424, .526, 0, .046, .022, .144, m.post)
        with finish("Glow"):
            m.box(side*.413, .414, 0, .019, .254, .143, "df9048")
            m.box(side*.207, .987, .37, .14, .219, .031, "f3b056")
        with finish("Timber"):
            for x in (.12, .206, .293):
                m.box(side*x, .963, .383, .029, .267, .043, m.post)
            m.box(side*.206, 1.097, .393, .187, .023, .017, m.wood)
    m.box(0, 1.263, -.336, .617, .398, .083, "956844")
    with finish("Timber"):
        for x in (-.278, 0, .278):
            m.box(x, 1.264, -.368, .061, .428, .068, m.wood)
        m.box(0, 1.635, -.342, .669, .074, .089, m.post)


def codex():
    """The two sides of the roof are the leaves of a gilded book."""
    at = panel(0, 1.565, -.036, 1.04)
    for s in (-1, 1):
        def leaf(u, v, d):
            return at(s*u, v, d)

        def band(a, b, low, high, tint):
            corners = [(a, -.451), (b, -.451), (b, .451), (a, .451)][::s]
            plate(leaf, corners, low, high, tint)

        with finish("Timber"):
            band(.006, .46, -.059, .014, "71252a")
            m.beam(leaf(.438, -.432, .014), leaf(.438, .425, .014), .018, "b18954")
            for v in (-.433, .433):
                m.beam(leaf(.023, v, .014), leaf(.439, v, .014), .017, bronze)
        with finish("Alloy"):
            for v in (-.398, .398):
                uv = [(.363, v-.06), (.466, v-.06), (.466, v+.06), (.363, v+.06)]
                plate(leaf, uv[::s], -.073, .029, bronze, .99)
                stud(leaf, .44, v, .028, .016, gilt)
        with finish("Weathered"):
            for j in range(4):
                t = .012+.019*j
                edge = .423-j*.004
                uv = [(.009, -edge), (.407, -edge), (.407, edge), (.009, edge)]
                plate(leaf, uv[::s], t, t+.019, ("ba8442", "efc57c", "ba8743", "efd395")[j])
            profile = [(.008, .088), (.049, .128), (.154, .15), (.237, .147), (.342, .13), (.407, .122)]
            for (u, h), (v, k) in zip(profile, profile[1:]):
                a, b = leaf(u, -.41, h), leaf(v, -.41, k)
                c, d = leaf(v, .41, k), leaf(u, .41, h)
                m.face([a, b, c, d][::s], "ffe8b6", .95 if u < .05 else 1.04)
                for side in (-1, 1):
                    end = side*.41
                    m.face([leaf(u, end, .085), leaf(v, end, .085), leaf(v, end, k), leaf(u, end, h)][::s*(-side)], "d5b075")
            m.face([leaf(.407, -.41, .085), leaf(.407, .41, .085), leaf(.407, .41, .122), leaf(.407, -.41, .122)][::s], "ebc88e")
            # Rubric, lines of iron gall ink and a red initial.
            for j in range(8):
                v = .313-j*.088
                a = .076 if j in (0, 7) else .221
                b = .351 if j%3 != 1 else .308
                if s == 1 and j < 2:
                    continue
                m.beam(leaf(a, v, .146), leaf(b, v, .135), .021 if j else .032, "774636" if j else "a53024")
            if s == -1:
                for v in (-.245, -.349):
                    m.beam(leaf(.071, v, .158), leaf(.161, v, .157), .024, "ad3524")
                for u in (.072, .16):
                    m.beam(leaf(u, -.35, .158), leaf(u, -.244, .158), .026, "ad3524")
    with finish("Timber"):
        m.rod(at(0, -.469, .006), at(0, .468, .006), .057, "84372a", 10)
        for v in (-.433, -.373, .319, .43):
            m.rod(at(0, v-.018, .006), at(0, v+.018, .006), .062, bronze, 10)


def bookmark():
    """A red satin marker drops over the fore edge, held by a wax seal."""
    with finish("Weathered"):
        path = [(1.575, .262), (1.473, .379), (1.391, .455), (1.04, .45), (.913, .453)]
        for (h, z), (h2, z2) in zip(path, path[1:]):
            m.face([(-.083, h, z), (-.083, h2, z2), (.083, h2, z2), (.083, h, z)], "b02322")
            for s in (-1, 1):
                m.beam((s*.068, h, z), (s*.068, h2, z2), .012, "e2a35a")
        at = panel(0, 1.243, .448, .033)
        plate(at, roundel(12, .133), 0, .031, "bd261b", .91)
        plate(at, roundel(12, .09), .031, .04, "8a2119")
        plate(at, roundel(4, .05), .04, .048, gilt)
        plate(at, roundel(4, .026), .048, .052, "8a2119")


def quill():
    """Raked pale feather in a bronze-footed inkwell."""
    with finish("Alloy"):
        m.strip((.268, 1.79, -.274), (.268, 2.035, -.274), "292535",
                [(0, .106), (.2, .107), (.56, .09), (.73, .06), (1, .062)], 9)
        for y, r in ((1.88, .092), (1.997, .073)):
            m.rod((.268, y, -.274), (.268, y+.024, -.274), r, bronze, 9)
    with finish("Weathered"):
        def vane(t, w=0):
            return (.268-.46*t+.52*w, 2.021+.392*t+.32*w, -.274-.122*t-.81*w)
        m.rod(vane(0), vane(.28), .014, gilt, 6)
        profile = [(.219, .012), (.38, .112), (.614, .125), (.776, .094), (.922, .047), (1, .002)]
        for (u, a), (v, b) in zip(profile, profile[1:]):
            m.rod(vane(u), vane(v), .014, "9b652e", 6)
            for s in (-1, 1):
                pts = [vane(u), vane(v), vane(v, s*b), vane(u+.035, s*a)]
                for face in (pts, pts[::-1]):
                    m.face(face, "fff5cc" if s == 1 else "cf9952")


def guard(tint, sides, quest=False):
    """The book or shield replaces the two small signs on the permanent gates."""
    if quest:
        scriptorium()
        threshold()
        codex()
        bookmark()
        quill()
    else:
        watchtower()
        threshold()
        battlements(tint)
        for side in (-1, 1):
            wall_lantern(side*.36)
        lock_shield(tint, sides)
