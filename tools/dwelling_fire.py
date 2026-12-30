"""Badland camps and volcanic workshops. Town quarters face +Z.

2560×1440 at 15 m, ~140–160 px equivalent side. Fit 1.65 × 1.65 m
or 2.4 × 1.6 m of ground, 1.5–2.4 m high. Target 6,400 travel triangles
with a 2 px² review. Limit 12,000 or the lower projected cap.
"""
from functools import partial
from math import cos, sin, tau

import numpy as np

from dwelling_parts import fit
from site_architecture import bone, drum, shadow, taper
from site_art import finish, m, slots
from site_town_stronghold import stronghold_hide
import town_fire_quarters as town
from town_inferno import BASALT, BRONZE, EDGE, IRON
from town_stronghold import LOGS, trophy


# Width, height, front and lateral offset of each unupgraded town shell.
# Preserve space for the raised landing at (+.5,+.5) on the smaller sites.
CAMPS = {
    "goblin": (1.72, 1.54, .58, -.05),
    "orc": (1.73, 1.63, .58, -.035),
    "wolf-rider": (1.73, 1.58, .63, -.018),
    "ogre": (2.43, 2.03, .41, 0),
    "centaur": (2.62, 1.78, .68, 0),
    "roc": (1.79, 2.39, .58, 0),
    "cyclops": (2.25, 2.07, .42, -.085),
    "behemoth": (2.72, 1.55, .81, 0),
}

WORKSHOPS = {
    "imp": (1.69, 1.55, .43, -.046),
    "horned-demon": (1.62, 1.78, .39, -.088),
    "hell-hound": (1.81, 1.18, .64, 0),
    "tormentor": (1.56, 1.81, .49, -.118),
    "succubus": (2.21, 2.21, .79, 0),
    "hell-charger": (2.53, 1.89, .73, 0),
    "juggernaut": (2.58, 2.18, .68, 0),
    "devil": (2.34, 2.44, .85, 0),
}


def verge(half, stone):
    """Broken rock skirts on the flanks, tapering towards the road."""
    for s in (-1, 1):
        for i in range(10):
            x = s*(half-m.rand(.11, .26))
            z = -.74+i*.166
            r = m.rand(.065, .134)
            m.rubble(x, 0, z, r, r*m.rand(.42, 1.91), m.pick(stone))
        for i in range(5):
            m.rubble(s*(half-.13-.103*i), 0, m.rand(.714, .814),
                     m.rand(.039, .083), m.rand(.042, .098), m.pick(stone))


def boards(x, width, length=.53):
    """Two bearers carry a rough split-log landing."""
    for s in (-1, 1):
        u = x+s*width*.336
        m.rod((u, .061, .845-length), (u, .061, .836), .063, m.bark, 6)
    for i in range(6):
        z = .846-length*(i+.5)/6
        m.box(x+m.rand(-.023, .023), .097, z, width*m.rand(.94, 1.03),
              .072, length*.159, m.pick(LOGS), .046)


def perch(x, z, height, width):
    """Forked perch with hide markers under its crossbar."""
    for s in (-1, 1):
        m.rod((x, height*.58, z), (x+s*width*.39, height, z), .027, m.bark, 5)
    m.rod((x, 0, z), (x, height, z), .047, m.post, 7)
    m.rod((x-width/2, height, z), (x+width/2, height, z), .043, m.timber, 7)
    stronghold_hide(x, height-.025, z+.049, width*.7, height*.46, town.RUST)


def camp(line):
    width, height, front, x = CAMPS[line]
    fit(partial(town.QUARTERS[line], line, False), width, height, -.9, front, x)
    small = line in ("goblin", "orc", "wolf-rider")
    verge(.89 if small else 1.35, town.OCHRE)
    if line == "goblin":
        # A low bench and pickled stores beside the cooking pot.
        m.table(.462, .621, .669, .293, .304)
        m.barrel(.748, .338, .113, 0)
        m.log_pile(-.524, .594, 3, .384, .073)
        for i in range(3):
            drum(.268+.166*i, .629, .337, .09, .057, m.pick(town.OCHRE), 7)
    elif line == "roc":
        boards(.03, .93)
        for s in (-1, 1):
            # The cliff narrows at its foot. Timber struts brace the roost.
            for j in range(6):
                m.stone(s*(.868+.045*j), 0, -.54+.204*j, .211,
                        1.28-.157*j, m.pick(town.OCHRE))
            m.rod((s*1.04, .17, .624), (s*.586, 1.68, -.056), .063, m.bark, 7)
            perch(s*.952, .514, .88+s*.121, .417)
        m.barrel(-.292, .674, .106, .164)
    elif line == "orc":
        # A rack of spare javelins across from the cleavers.
        boards(.423, .732, .38)
        for u in (-.762, -.192):
            m.box(u, 0, .591, .064, .75, .071, m.bark)
            m.beam((u, .522, .59), (u, 0, .289), .054, m.post)
        for y in (.16, .566):
            m.box(-.477, y, .585, .73, .08, .069, m.timber)
        for i in range(-2, 3):
            u, h = -.477+.104*i, 1.12-.084*abs(i)
            m.rod((u, .026, .651), (u+.038*i, h, .651), .02, m.wood, 5)
            taper((u+.038*i, h, .651), (u+.043*i, h+.187, .651), .051, .003, bone, 5)
    elif line == "wolf-rider":
        boards(.319, .811, .364)
        # Feed trough and old bones by the twin pens.
        for s in (-1, 1):
            m.box(-.48, .021, .654+s*.122, .65, .221, .054, m.timber)
            m.box(-.48+s*.296, .021, .654, .058, .217, .235, m.bark)
        m.box(-.48, .032, .654, .587, .117, .217, shadow)
        for i in range(7):
            u = -.712+.077*i
            taper((u, .16, .64), (u+.045, m.rand(.241, .348), .714), .043, .011, bone, 5)
    elif line == "centaur":
        boards(0, .966, .441)
        for s in (-1, 1):
            m.box(s*.431, 0, .715, .094, .536, .092, m.post)
            m.beam((s*.44, .27, .715), (s*.224, .434, .715), .053, m.bark)
            m.cords((s*.432, .477, .687), (s*.63, .574, .435), .021)
        m.box(0, .421, .715, 1.075, .086, .11, m.wood)
    elif line == "cyclops":
        # Stone sled on a short incline below the hoist.
        boards(0, 1.133)
        for s in (-1, 1):
            m.beam((s*.371, .189, .844), (s*.371, .36, .275), .085, m.oak)
            m.log_pile(s*1.073, .452, 3, .57, .079)
        for i in range(3):
            m.stone((i-1)*.236, .166, .51+.074*i, .166, m.rand(.241, .398), m.pick(town.OCHRE))
    elif line == "ogre":
        boards(0, 1.077)
        for s in (-1, 1):
            # Drum beaters leaning on the hide drums.
            m.rod((s*.26, .174, .74), (s*.764, .694, .39), .037, m.post, 7)
            m.stone(s*.745, .601, .39, .097, .173, bone)
            perch(s*1.09, -.303, 1.31, .346)
    else:
        # The great horned skull from the town lodge hangs above the pen.
        for s in (-1, 1):
            m.rod((s*.545, 0, .153), (s*.545, 2.023, .147), .081, m.post)
        m.box(0, 1.79, .15, 1.552, .129, .143, m.timber)
        start = len(m.faces)
        fit(partial(trophy, 1), 2.2, 1.19, .134, .634)
        for poly, _, _ in m.faces[start:]:
            poly[:, 1] += 1.106
        boards(0, .92, .361)


def flight_feather(root, tip, width):
    """Split, barred vanes with a pale rachis. The long tips stream to the left."""
    root, tip = np.array(root), np.array(tip)
    span = tip-root
    cross = m.unit(np.cross(span, (0, 1, 1)))
    lift = m.unit(np.cross(cross, span))
    quill = root+.48*span+lift*.19*width
    taper(root, quill, .083*width, .065*width, bone, 4)
    taper(quill, tip, .065*width, .012*width, "bcaa8f", 4)
    for side in (-1, 1):
        prev = root+.12*span
        for t, w, colour in ((.35, .57, "544944"), (.56, .5, "ae9d87"), (.66, .32, "635958"),
                             (.75, .41, "403d43"), (.86, .28, "c4b598"), (1, 0, "524c50")):
            axis = root+t*span+lift*width*.38*min(t, 1-t)
            vane = axis+cross*(side*width*w)-lift*(width*w*.34)+span*w*.17
            poly = [prev, vane, axis] if t == .35 else [prev, edge, vane, axis]
            if t == 1:
                poly.pop()
            m.face(poly if side > 0 else poly[::-1], colour, 1+.18*side)
            prev, edge = axis, vane


def roost_hide(rear, front, sag, colour, tear, patch, scrap):
    """Two weathered pelts part at a burst seam. A few old ties still hold."""
    prev = None
    for j in range(7):
        v = j/6
        left, right = (1-v)*rear+v*front
        row = []
        for i in range(17):
            u = i/16
            p = left+(right-left)*u
            p[1] -= 4*sag*u*(1-u)+.36*v*(1-v)+.059*sin(13*u+v)*sin(tau*u)
            if 0 < i < 16:
                # Scalloped edges recede where the leather has pulled away.
                p[0] += .021*sin(3*i+2*j)
                p[2] += .03*sin(i+3*v)+m.rand(-.044, .044)*(v*2-1)
                if j == 6:
                    p[1] -= m.rand(0, .091)
                if i == tear:
                    p += (-.052*sin(v*3), -.089*sin(4*v), .048)
                if i == tear+2:
                    p += (.043*sin(v*3), .049*sin(4*v), -.035)
            row.append(p)
        if prev:
            for i in range(16):
                if tear <= i < tear+2:
                    continue
                leather = colour
                if patch <= i < patch+3 and 2 <= j <= 4 and (i != patch or j > 2):
                    leather = scrap
                light = (.68 if i in (0, 15, tear-1) else 1)*m.rand(.84, 1.12)
                quad = [prev[i], row[i], row[i+1], prev[i+1]]
                if j in (1, 6) and i in (2, 6, 12, 14):
                    quad.pop(0 if j == 1 else 2)
                m.face(quad, leather, light)
            for i in (tear, tear+2):
                m.rod(prev[i], row[i], .014, "613528", 5)
            if j in (1, 5, 6):
                m.cords(prev[tear], row[tear+2], .016)
                m.cords(prev[tear+2], row[tear], .016)
            if 2 <= j <= 4:
                for i in (patch, patch+3):
                    m.cords(row[i]+(-.037, .017, .013), row[i]+(.03, .019, -.03))
        prev = row
    for i, (a, b) in enumerate(zip(row, row[1:])):
        if tear <= i < tear+2 or i in (2, 6, 12, 14):
            continue
        length = m.rand(.103, .344)
        tail = (a+b)*.5+(-length*.54, -length, length*.56)
        m.face([a, tail, b], colour, m.rand(.72, 1.05))
    return row


def harpy():
    # Each dead snag carries two skins on its spreading limbs. The windward
    # fork still has its crown. Pale split wood shows through the old bark.
    forks = np.array([[[-.63, 1.61, -.69], [.49, 1.42, -.457]],
                      [[-.419, 1.082, -.128], [.675, 1.284, .166]],
                      [[-.682, .797, .31], [.433, .716, .383]]])
    for s, (top, mid, low) in zip((-1, 1), forks.transpose(1, 0, 2)):
        base = np.array([s*.47, .02, -.32])
        knot = np.array([s*.56, .62, -.26])
        for i in range(7):
            m.stone(s*m.rand(.39, .635), 0, -.62+i*.148,
                    m.rand(.15, .225), m.rand(.31, .68)-.034*i, m.pick(town.OCHRE))
        for j in range(11):
            m.rubble(s*m.rand(.37, .795), 0, m.rand(-.76, .74), .081, m.rand(.05, .23), m.pick(town.OCHRE))
        m.strip(base, knot, m.bark, [(0, .226), (.52, .163), (1, .14)], 8, rough=.13)
        for i, end in enumerate((top, mid, low)):
            bend = knot+.63*(end-knot)+(s*.083, .032, -.05)
            taper(knot, bend, .121-.018*i, .093-.012*i, m.bark, 7)
            taper(bend, end, .095-.012*i, .071-.009*i, m.post, 7)
            spur = end+(-s*.105, .21-.062*i, -.075+.076*i)
            taper(end, spur, .068-.009*i, .025, "977255", 7)
            taper(bend, bend+(s*.18, .16, -.013), .045, .008, "be9870", 5)
            # A narrow, talon-polished branch projects past each lashing.
            m.strip(end-(s*.29, .078, .094), end+(s*.176, .068, .092),
                    m.timber, [(0, .023), (.38, .052), (1, .031)], 7, rough=.105)
            for k in range(3):
                y = -.038+k*.027
                drum(end[0], end[2], end[1]+y, .024, .092-i*.008, "c3a472", 8)
        for a, b in ((top, mid), (mid, low)):
            m.rod(a, b, .041, m.wood, 7)
            m.cords(a, b+(0, .057, 0), .017)
    upper = roost_hide(forks[0], forks[1], .268, town.RUST, 11, 6, "c8935d")
    lower = roost_hide(forks[1], forks[2], .195, "bd8c57", 5, 9, "724134")
    for hem, indices in ((upper, (1, 2, 4, 10, 13, 14)), (lower, (2, 3, 4, 7, 11, 12, 14))):
        for i in indices:
            p = hem[i]
            flight_feather(p, p+(-m.rand(.117, .266), -m.rand(.214, .416), m.rand(.157, .285)), .112)
    # A long exposed crook rises from the windward trunk. The outer wood has
    # been stripped by claws, and a fan of flight feathers hangs from the elbow.
    elbow = np.array([-.331, 1.854, -.494])
    joint = np.array([.094, 1.967, -.372])
    hook = np.array([.317, 2.049, -.506])
    m.strip(forks[0, 0], elbow, m.bark, [(0, .114), (.68, .092), (1, .097)], 8, rough=.096)
    m.strip(elbow, joint, m.timber, [(0, .105), (.6, .076), (1, .084)], 8, rough=.097)
    taper(joint, hook, .084, .065, "906548", 8)
    taper(hook, (.284, 2.143, -.737), .067, .009, "caab7c", 7)
    taper(elbow, (-.252, 1.959, -.819), .069, .017, "996d4a", 7)
    taper(joint, (.23, 2.105, -.22), .046, .01, "b08d61")
    for i, length in enumerate((.52, .736, .821, .72, .76, .628, .45)):
        u = i/6
        root = elbow+(joint-elbow)*u
        along = m.unit(joint-elbow)
        m.rod(root-along*.018, root+along*.018, .107-.017*u, "c6a371", 8)
        angle = -.83+1.24*u
        tip = root+length*np.array([sin(angle), -.69, .74*cos(angle)])
        flight_feather(root, tip, .176-.044*abs(u-.5))
    boards(.36, .86, .604)
    # Two remaining rungs and the splintered end of a third.
    def ladder(x, t):
        return (x-.091*t, .152+.602*t, .79-.477*t)
    for x in (.287, .633):
        m.rod(ladder(x, 0), ladder(x, 1.11), .037, m.post, 7)
    for t, x in ((.11, .662), (.31, .387), (.88, .662)):
        m.rod(ladder(.258, t), ladder(x, t), .032, m.wood, 6)
    for i in range(6):
        x, z = m.rand(.08, .27), m.rand(.41, .61)
        flight_feather((x, .18, z), (x-.166, .184, z+.188), .077)
    for i in range(9):
        x = -.58+.143*i
        m.rubble(x, 0, -.73, .122, m.rand(.105, .335), m.pick(town.OCHRE))


def grate(x, width, z, height):
    """Bronze-bound grating over a narrow strip of hot clinker."""
    m.box(x, 0, z, width, height-.06, .429, IRON)
    with finish("Glow"):
        m.box(x, height-.067, z, width*.77, .011, .386, "8c2c14")
    for i in range(7):
        m.box(x, height-.047, z+(i-3)*.063, width, .063, .042, m.iron)
    for s in (-1, 1):
        m.box(x+width*s*.492, .006, z, .062, height+.035, .492, BRONZE)


def workshop(line):
    width, height, front, x = WORKSHOPS[line]
    fit(partial(town.QUARTERS[line], line, False), width, height, -.898, front, x)
    verge(.89 if width < 2 else 1.35, BASALT)
    if line == "tormentor":
        # A short iron bridge joins the rim. Keep the cage visible.
        u = .342
        grate(u, .568, .593, .239)
        for s in (-1, 1):
            v = u+s*.292
            drum(v, .724, 0, .521, .054, IRON, 6)
            drum(v, .724, .465, .072, .077, EDGE, 6)
            m.beam((v, .471, .725), (v-.111*u, .537, .242), .058, BRONZE)
    elif line in ("imp", "horned-demon"):
        # Slag curls over the lip and down into the casting trough.
        large = line == "horned-demon"
        u = -.142 if large else -.423
        high = .724 if large else .326
        for s in (-1, 1):
            m.beam((u+s*.117, high, .188), (u+s*.117, .191, .78), .096, IRON)
        with finish("Glow"):
            m.beam((u, high, .188), (u, .192, .77), .171, "a73117", .34)
        for i in range(5):
            m.box(.448, 0, .261+.125*i, .494+.038*i, .104*(5-i), .133, m.pick(BASALT), .06)
        drum(.793, .295, 0, .826, .069, BRONZE)
        taper((.793, .823, .295), (.796, 1.033, .328), .106, .008, IRON)
    elif line == "hell-hound":
        # Low kennel roof with a smoke vent and a three-bay pen gate.
        fit(partial(town.spire, 0, 0, 0, .673, 3.32), .397, 1.654, -.764, -.36, -.493)
        for i in range(4):
            u = (i-1.5)*.436
            m.box(u, .02, .626, .053, .48, .064, IRON)
        for i in range(15):
            m.box((i-7)*.084, .055, .628, .031, .355, .032, m.iron)
        for y in (.062, .397):
            m.box(0, y, .628, 1.39, .054, .062, BRONZE)
    elif line in ("hell-charger", "juggernaut"):
        grate(0, .768, .58, .156)
        if line == "juggernaut":
            # A load of ore waits at the twin drive wheels.
            m.crate(-.813, .534, .563, .447, "ore", .132)
            for s in (-1, 1):
                m.wheel_rim(-.814+s*.296, .16, .526, .149, 1, .073, 6)
        else:
            for s in (-1, 1):
                m.rod((s*.423, 0, .625), (s*.423, .607, .625), .053, IRON, 7)
                m.rod((s*.429, .435, .633), (s*.639, .358, .243), .034, BRONZE, 6)
            m.box(0, .41, .621, .951, .081, .085, BRONZE)
    else:
        # Dark basalt flanks make a broken sill beneath the court towers.
        for s in (-1, 1):
            for i in range(5):
                u, v = s*(.766+.104*i), .642-.132*i
                m.stone(u, 0, v, .173, m.rand(.312, .765), m.pick(BASALT))
            if line == "devil":
                taper((s*.968, .32, .454), (s*.924, 1.19, .524), .151, .076, IRON)
                taper((s*.924, 1.19, .524), (s*.688, 1.66, .563), .076, .008, BRONZE)
            else:
                m.rod((s*.934, .02, .536), (s*.934, 1.21, .536), .052, BRONZE, 7)
                stronghold_hide(s*.934, 1.152, .579, .427, .708, "8c2032")
    # Keep the orange flames legible over darker pools at travel zoom.
    for i, slot in slots.items():
        if slot == "Glow":
            poly, tint, paint = m.faces[i]
            m.faces[i] = poly, tint*(.44 if paint in ("b42512", "c13212", "cc3214") else .83), paint


def pit_chain(start, end, sag, count):
    """Space interleaved links by distance along the sag, including the steep ends."""
    t = np.linspace(0, 1, 101)[:, None]
    curve = (1-t)*start+t*end
    curve[:, 1] -= 4*sag*t[:, 0]*(1-t[:, 0])
    length = np.r_[0, np.cumsum(np.linalg.norm(np.diff(curve, axis=0), axis=1))]
    step = length[-1]/(count-1)
    for i in range(count):
        u = np.interp(i*step, length, t[:, 0])
        center = (1-u)*start+u*end-(0, 4*sag*u*(1-u), 0)
        axis = m.unit(end-start-(0, 4*sag*(1-2*u), 0))
        across = m.unit(np.cross(axis, [0, 0, 1]))
        roll = tau*i/4+.37+.41*u
        side = across*cos(roll)+np.cross(axis, across)*sin(roll)
        normal = np.cross(axis, side)
        rings = []
        for j in range(10):
            c, s = cos(tau*j/10), sin(tau*j/10)
            point = center+step*(.682*c*axis+.453*s*side)
            out = m.unit(.453*c*axis+.682*s*side)
            rings.append([point+.163*step*(out*cos(tau*k/5)+normal*sin(tau*k/5)) for k in range(5)])
        hot = i in (0, count-1)
        with finish("Glow" if hot else "Alloy"):
            for j, ring in enumerate(rings):
                last = rings[j-1]
                for k in range(5):
                    paint = "da5019" if hot else ("a98668" if k == 0 else "807470")
                    m.face([last[k-1], ring[k-1], ring[k], last[k]], paint, m.rand(.88, 1.09))


def pit_fiend():
    # A rift far below the shoulders. Slumped, charred shelves reach into
    # the fracture on either side, leaving a narrow zigzag of liquid rock.
    fissure = [(-.89, -.34), (-.54, -.135), (-.36, -.16), (-.16, .014), (.085, -.05),
               (.24, .12), (.55, .077), (.91, .35)]
    for s in (-1, 1):
        last = None
        for i, (x, z) in enumerate(fissure):
            gap = (.006, .043, .027, .059, .031, .019, .064, .006)[i]
            lip = .72*s+m.rand(-.084, .084)
            row = [(x, .06, z), (x, .062, z+s*gap), (x, .083, z+s*(gap+.112)),
                   (x, .209, lip*.76), (x, m.rand(.29, .48) if s < 0 else .226, lip),
                   (x, 0, lip+s*.068)]
            if last:
                for j, colour in enumerate(("ce3d14", "371916", "161119", "231e25", "453b40")):
                    poly = [last[j], last[j+1], row[j+1], row[j]]
                    with finish("Glow" if j == 0 else "Weathered"):
                        m.face(poly if s > 0 else poly[::-1], colour)
            last = row
    high = np.array([[-.85, 1.41, -.39], [.89, 1.14, -.29]])
    low = np.array([[-.86, .73, .308], [.87, .857, .207]])
    for s, (rear, fore) in zip((-1, 1), zip(high, low)):
        # A fan of swept basalt blades. The foremost ribs buckle inward under
        # tension, exposing a fresh fracture at the foot of the iron anchor.
        for j in range(7):
            z = -.585+.184*j
            x = s*(.863+.071*sin(2*j))
            height = (2.095, 1.67, 1.79, 1.18, 1.33, .85, .56)[j]*(1 if s < 0 else .83+.045*j)
            point = (s*(1.28-.041*j), height, z-.184)
            knee = (s*(.95+.054*sin(j)), height*.69, z)
            m.strip((x, 0, z), knee, m.pick(BASALT),
                    [(0, .275), (.53, .252), (.89, .201), (1, .162)], 7, rough=.125, aspect=.84)
            m.strip(knee, point, "5e5456", [(0, .166), (.46, .104), (1, .012)], 6, rough=.15)
            taper((s*.69, .16, z+.049), knee, .134, .079, IRON)
            taper((s*.635, .28, z+.06), knee, .038, .025, "78625e")
        for anchor in (rear, fore):
            # The clamp reaches through the rock to a wedge at the outer edge.
            with finish("Alloy"):
                axis = np.array([s, .088, .031])
                m.strip(anchor-.05*axis, anchor+.277*axis, IRON,
                        [(0, .167), (.37, .168), (.48, .132), (1, .128)], 8)
                for d in (-.042, .206):
                    m.rod(anchor+d*axis, anchor+(d+.044)*axis, .177, BRONZE)
                taper(anchor+.27*axis, anchor+.45*axis, .118, .008, EDGE)
                for v in (-1, 1):
                    m.beam(anchor+(.08*s, -.07, .117*v), (.61*s, .178, anchor[2]+.134*v), .059, BRONZE)
        for j in range(13):
            m.rubble(s*m.rand(.566, 1.198), 0, m.rand(.545, .737),
                     m.rand(.079, .145), m.rand(.133, .44), m.pick(BASALT))
    pit_chain(*high, .464, 10)
    pit_chain(*low, .355, 12)
    # A worn projecting tongue of split flagstones, iron-cramped at the brink.
    for i in range(7):
        x = (i-3)*.153
        m.box(x, 0, .65+.017*sin(i), .151, .268+.013*sin(2*i), .411, m.pick(BASALT), .048)
    for s in (-1, 1):
        m.box(s*.39, .219, .633, .061, .082, .432, BRONZE)
        for z in (.483, .76):
            drum(s*.39, z, .296, .036, .047, IRON, 6)
        for i in range(6):
            m.stone(s*(.087+.137*i), 0, -.678, .149, m.rand(.401, .687), m.pick(BASALT))


MODELS = {"dwelling.stronghold."+line: partial(camp, line) for line in CAMPS}
MODELS.update({"dwelling.inferno."+line: partial(workshop, line) for line in WORKSHOPS})
MODELS["dwelling.stronghold.harpy"] = harpy
MODELS["dwelling.inferno.pit-fiend"] = pit_fiend
