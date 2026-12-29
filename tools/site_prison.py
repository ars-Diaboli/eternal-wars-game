"""One-cell prison. Swing the lock towards the south-east corner of the cage."""
from math import cos, sin, tau

import numpy as np

from site_art import finish, m
from site_ironwork import bronze, edge, gilt, keyhole, panel, plate, rust, steel, stone, stud


centre = -.5
bays = 12
pitch = tau/bays


def radial(a, r, h):
    return centre+r*cos(a), h, r*sin(a)


def forging(path, normal, width, tint, sides=5):
    """Bend one continuous rod in a plane. Ends are socketed in other ironwork."""
    points = np.asarray(path)
    tangent = np.gradient(points, axis=0)
    cross = np.cross(tangent/np.linalg.norm(tangent, axis=1, keepdims=True), normal)
    t = np.arange(sides)*tau/sides
    rings = points[:, None] + width*(np.cos(t)[:, None]*normal + np.sin(t)[:, None]*cross[:, None])
    for a, b in zip(rings, rings[1:]):
        for i in range(sides):
            m.face([a[i-1], a[i], b[i], b[i-1]], tint, m.rand(.8, 1.16))


def course(a, b, inner, outer, y, h, pigment, chamfer=0):
    """An annular sector with a sloping drip edge. Leave the inside of iron hoops open."""
    def section(t):
        outline = [(inner, y), (outer, y)]
        if chamfer:
            outline.append((outer, y+h-chamfer))
        outline.extend(((outer-chamfer, y+h), (inner, y+h)))
        return [radial(t, r, height) for r, height in outline]
    left, right = section(a), section(b)
    # Omit buried faces on stone and the lower face on the hoop seated on it.
    for i in range(len(left)):
        if (chamfer and i == 0) or (i == 1 and y <= .19):
            continue
        m.face([left[i-1], left[i], right[i], right[i-1]], pigment, m.rand(.84, 1.07))
    if chamfer:
        m.face(left[::-1], pigment)
        m.face(right, pigment)


def footing():
    # Three worn granite steps under the iron door, contained by the two jambs.
    for i in range(3):
        x = centre+.56-i*.073
        h = .056+i*.057
        split = m.rand(-.079, .079)
        for s in (-1, 1):
            d = .19-i*.016-s*split
            m.box(x, 0, split+s*d/2, .094, h, d-.004, m.pick(stone), .018)
    for s in (-1, 1):
        for i in range(3):
            m.rubble(centre+.372+i*.058, 0, s*(.217-i*.024), .044, .079, m.pick(stone))
    # Dark mortar shows through the open joints between the two courses.
    m.rod((centre, 0, 0), (centre, .187, 0), .397, "514840", 12)
    for row in range(2):
        for i in range(bays):
            a = (i-row*.5)*pitch
            high = row and i != 0
            course(a+.018, a+pitch-.018, .305, m.rand(.453, .47)-.031*row,
                   row*.116, .184 if high else .109, m.pick(stone), .023)
    # Interior drainage grating visible between the bars.
    with finish("Alloy"):
        for i in range(-3, 4):
            z = i*.08
            x = (.315**2-z*z)**.5
            m.face([(centre+s*x, .191, z+t*.027) for s, t in ((-1, 1), (1, 1), (1, -1), (-1, -1))],
                   m.pick(steel))


def hoop(h, r, thickness, tint):
    for i in range(bays):
        a = (i-.5)*pitch
        course(a, a+pitch, r-.048, r, h, thickness, tint)


def tracery(a):
    # Pointed heads spring from two neighbouring bars, behind the riveted top hoop.
    def at(u, y):
        return radial(a+u*pitch, .354, y)
    forging([at(u, h) for u, h in ((-.5, .699), (-.34, .799), (0, .899), (.34, .799), (.5, .699))],
            (cos(a), 0, sin(a)), .018, edge if a < tau/2 else m.pick(steel), 4)


def rib(a, main):
    radius = .031 if main else .022
    # Square bars socket directly into the masonry. The short iron roof
    # folds at the shoulder and runs straight to the lift eye.
    m.rod(radial(a,.354,.266),radial(a,.354,.977),radius,m.pick(steel) if main else "877d74",4)
    path = [(.354, .936), (.354, 1.082), (.194, 1.254), (.065, 1.364)]
    forging([radial(a, r, y) for r, y in path], (-sin(a), 0, cos(a)), radius,
            "a09585" if main else m.pick(steel), 4)
    m.rod(radial(a, .388, .929), radial(a, .42, .929), .021, bronze, 4)
    if main:
        # Lancet finials outside the load-bearing shoulder.
        m.strip(radial(a, .385, .962), radial(a, .408, 1.18), edge,
                [(0, .023), (.32, .022), (.5, .051), (1, .003)], 4, a)


def lock():
    # The door replaces two bays of bars. Lock case is tipped towards the camera.
    for s in (-1, 1):
        m.box(-.165, .234, .159*s, .056, .622, .049, m.pick(steel), .02)
        m.box(-.153, .234, .067*s, .039, .58, .032, edge)
    for y in (.299, .739):
        m.box(-.14, y, 0, .048, .058, .376, m.pick(rust), .02)
        m.rod((-.15, y-.023, -.18), (-.15, y+.089, -.18), .036, edge, 6)
        for s in (-1, 1):
            m.rod((-.119, y+.028, .129*s), (-.098, y+.028, .129*s), .021, gilt, 6)
    # The hasp passes behind the shackle, clear of the tilted brass face.
    m.box(-.171, .625, 0, .051, .133, .079, "493933")
    tilt = .61
    at = panel(-.058, .562, 0, tilt, east=True)
    loop = [at(-.079, .098, 0)]
    loop.extend(at(-.079*cos(a), .15+.082*sin(a), 0) for a in np.linspace(0, tau/2, 9))
    loop.append(at(.079, .098, 0))
    forging(loop, (cos(tilt), sin(tilt), 0), .024, gilt, 5)
    case = [(-.137, .085), (-.137, -.077), (-.083, -.132), (.083, -.132),
            (.137, -.077), (.137, .085), (.11, .112), (-.11, .112)]
    plate(at, case, -.035, .031, bronze)
    with finish("Weathered"):
        plate(at, case, .031, .048, "ffe298", .87)
    keyhole(at, 10, .048, .91, "261d1e")
    for s in (-1, 1):
        stud(at, .091*s, .056, .048, .016, bronze)
        stud(at, .087*s, -.058, .048, .016, bronze)


def prison():
    footing()
    with finish("Alloy"):
        for h, r, thick, tint in ((.293, .395, .043, "695947"), (.891, .407, .09, "948576"),
                                  (1.223, .231, .039, "675b53")):
            hoop(h, r, thick, tint)
        for i in range(1, bays):
            rib(i*pitch, i % 2 == 1)
        for i in range(1, bays-1):
            tracery((i+.5)*pitch)
        lock()
        m.strip((centre, 1.314, 0), (centre, 1.395, 0), m.pick(steel),
                [(0, .119), (.52, .117), (1, .073)], 8)
        loop = [(centre+.073*cos(a), 1.395+.086*sin(a), -.027*cos(a)) for a in np.linspace(0, tau/2, 9)]
        forging(loop, m.unit(np.array([.027, 0, .073])), .026, edge, 5)
    for i, (points, tint, material) in enumerate(m.faces):
        x, y, z = np.asarray(points).T
        x = x-centre
        # A diagonal landing makes use of the otherwise empty front corner.
        m.faces[i] = (np.column_stack(((x-z)*.68, y, (z+x)*.68)), tint, material)
