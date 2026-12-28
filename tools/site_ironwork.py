"""Paired roadside standards and forged fittings for the prison. Y up, one unit per cell."""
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


def lantern(x, tint, quest):
    """Recess coloured glass between the iron finials. Quest lanterns have a peaked hood."""
    z = -.038

    def pane(j, y):
        a = tau*j/6
        return x+.077*cos(a), y, z-.077*sin(a)

    with finish("Glow"):
        for i in range(6):
            m.face([pane(i, .761), pane(i+1, .761), pane(i+1, .868), pane(i, .868)],
                   tint, (.51, .38, .44, .54, .69, .62)[i])
    m.rod((x, .747, z), (x, .766, z), .092, bronze, 6)
    for s in (-1, 1):
        m.box(x+s*.041, .759, z+.067, .015, .116, .018, m.pick(steel))
    if quest:
        for s in (-1, 1):
            m.beam((x+s*.12, .841, z), (x, .956, z), .043, "7a776c", 4)
        m.beam((x, .952, z-.1), (x, .952, z+.1), .047, bronze)
        m.rod((x, .856, z), (x, .876, z), .092, bronze, 6)
    else:
        m.strip((x, .862, z), (x, .999, z), "8d8170",
                [(0, .096), (.14, .102), (.54, .041), (1, .003)], 6)


def standard(x, tint, sides, quest):
    # Battered stone shoe, iron-clad heartwood and two splayed foot braces.
    m.box(x, 0, -.01, .268, .066, .534, m.pick(stone), .033)
    m.box(x, .065, -.01, .24, .025, .461, "4c4039")
    for s in (-1, 1):
        m.box(x, .089, -.01+s*.108, .238, .122, .203, m.pick(stone), .043)
        m.box(x+s*.111, .108, .135, .062, .159, .201, m.pick(stone), .032)
        m.box(x+s*.1, .073, -.208, .054, .155, .14, m.pick(stone), .035)
    m.box(x, .2, -.01, .213, .033, .381, m.pick(stone), .032)
    with finish("Timber"):
        for s in (-1, 1):
            m.box(x+.047*s, .201, -.038, .092, .547, .185, m.pick(m.roof_oak), .027)
            m.beam((x, .205, s*.196), (x, .445, s*.064), .078, "855537")
    with finish("Alloy"):
        for y in (.22, .676):
            m.box(x, y, -.038, .218, .057, .213, m.pick(steel), .02)
            m.box(x, y+.044, -.038, .222, .014, .218, m.pick(rust) if y < .6 else bronze)
        for s in (-1, 1):
            m.box(x+.09*s, .24, .056, .038, .468, .042, m.pick(steel))
            m.box(x, .203, .219*s, .114, .064, .06, m.pick(rust), .02)
            for y in (.25, .703):
                m.rod((x, y, -.037), (x+.123*s, y, -.037), .02, edge, 5)
            # Forged side cusps, lower than the central point.
            u = x+s*.10
            m.strip((u, .6, -.037), (u, .947, -.037), m.pick(steel),
                    [(0, .024), (.51, .025), (.63, .039), (1, .003)], 4)
        m.box(x, .282, -.132, .156, .321, .025, tint)
        lantern(x, tint, quest)
        m.beam((x, .361, .061), (x, .533, .165), .097, m.pick(rust))
        face = panel(x, .492, .164, .62, width=.86)
        if quest:
            writ(face, tint, sides)
        else:
            escutcheon(face, tint, sides)


def guard(tint, sides, quest=False):
    """A barred toll stop. Set the crosspiece behind the legacy rider position."""
    for s in (-1, 1):
        standard(.35*s, tint, sides, quest)
    for i in range(4):
        for j in range(3):
            m.box(.146*(j-1), 0, .188*(i-1.5), .143, m.rand(.035, .053), .183, m.pick(stone), .046)
    for s in (-1, 1):
        m.box(s*.35, 0, .318, .219, .103, .203, m.pick(stone), .04)
        m.box(s*.35, 0, -.314, .22, .116, .202, m.pick(stone), .04)
        for j in range(7):
            m.rubble(s*m.rand(.192, .425), .016, m.rand(.275, .401),
                     m.rand(.046, .075), m.rand(.064, .139), m.pick(("625b52", "71695c", "4f503a")))
    with finish("Timber"):
        for y in (.22, .45):
            m.box(0, y, -.335, .848, .074, .063, m.pick(m.roof_oak), .011)
        for s in (-1, 1):
            m.beam((s*.35, .29, -.323), (s*.35, .57, -.085), .074, "724e34")
            m.beam((s*.35, .124, .338), (s*.35, .305, .083), .065, "765036")
    with finish("Alloy"):
        for i in range(-4, 5):
            x = i*.09
            top = .66-.11*abs(i)/4
            m.strip((x,.098,-.307), (x,top,-.307), m.pick(steel),
                    [(0,.018),(.76,.021),(.84,.039),(1,.002)], 4)
            for h in (.25, .48):
                m.rod((x, h, -.291), (x, h, -.269), .021, m.pick(rust), 5)
        # Riveted brass lock case at the break between the two leaves.
        at = panel(0, .384, -.294, .36)
        plate(at, [(-.077,.093),(-.077,-.076),(0,-.116),(.077,-.076),(.077,.093)],
              -.022, .021, bronze, .91)
        keyhole(at, 8, .023, .55, "281f1b")
