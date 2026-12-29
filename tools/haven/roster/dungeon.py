"""Combat skins of the lightless deep and the two reed-stalking jungle cats."""
from math import cos, sin, tau

import numpy as np

from roster.sylvan_heads import features
from roster import dungeon_fine as fine, dungeon_beasts as wild, dungeon_abyss as abyss
from roster import dungeon_fittings as fittings
from arms import direction, shoulder
from beasts import barrel, lion_leg
from skin import (BELT, BOOT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, LINEN,
                  METAL, PALE, SIDES, STEEL, TEAM, WOOD, Skin, X, Y, Z,
                  blend, unit, v)

INK, SLATE, PLATE, EDGE = '211d29', '675d70', '40374e', 'b5aaa8'
ELF, VIOLET, IRIS, BLOOD = 'd8c8d4', '703b8a', 'd05fec', '83213a'
BONE, CYAN, MOUTH = 'dfc99e', '79ebdd', '321428'


def curve(m, bone, paint, points, radii, n=6, finish=CLOTH, end=None):
    """Sweep circular rings normal to the path, carrying the section around bends."""
    if m.detail:
        return fine.cord(m, bone, points, radii, paint, finish, n=max(10, n*2), tip=end)
    first = len(m.xyz)
    u = None
    for i, (p, r) in enumerate(zip(points, radii, strict=True)):
        d = unit(points[min(i+1, len(points)-1)] - points[max(0, i-1)])
        if u is None or abs(np.dot(u, d)) > .99:
            u = Z if abs(d[2]) < .9 else X
        u = unit(u - d*np.dot(u, d))
        w = np.cross(d, u)
        for j in range(n):
            angle = tau*j/n
            col = end if end and i == len(points)-1 else paint
            m.point(bone, p+r*(cos(angle)*u+sin(angle)*w), col, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = first+(len(points)-1)*n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (last, last+i, last+i+1)])


def muzzle(m, parent, p):
    m.bone('Grip', parent, p, label='muzzle')


def bolt_case(m, short, full):
    a, b = v(-.08, .39, .157), v(-.18, .575, .19)
    if m.detail:
        return fine.quiver(m, a, b, short, full)
    m.tube(0, BOOT, a, b, .049, .064, 7)
    m.tube(0, EDGE, b-.028*Y, b+.004*Y, .068, n=6, finish=METAL)
    for i in range(5 if full else 3):
        base = b + v(.019*(i-2), -.02, .014*(-1)**i)
        d = unit(v(-.9+.16*i, 1, .1))
        end = base+d*(.167 if short else .235)
        m.tube(0, WOOD, base, end, .009, n=4)
        m.vane(0, end-.08*d, end+.013*d, .022, Z, VIOLET, PALE)


def elf_face(m, chest, p, flesh, mask=False, hood=False, helm=False):
    head = m.bone('Skull', chest, p-.092*Y, label='elf')
    elf = flesh == ELF
    if m.detail:
        return fine.court_face(m, head, p, flesh, elf, mask, hood, helm)
    # Keep the woodland faces' cheek planes and narrow eyelids. Cool the
    # undertone and pull the hairline back from the temples of the dark court.
    first = len(m.xyz)
    features(m, head, p, not (mask or helm or 'raider' in m.name), False, False, False, False)
    for i in range(first, len(m.xyz)):
        m.xyz[i] = p+v(1.23, 1.33, 1.17)*(m.xyz[i]-p)
        if not elf and abs(m.xyz[i][2]-p[2]) > .067:
            span = m.xyz[i][2]-p[2]
            m.xyz[i][2] = p[2]+.16*span+.84*np.sign(span)*.067
        m.colours[i] *= ([.69, 1.04, 1.67] if elf else
                         [.95, .88, 1.48] if flesh == 'dfabc1' else [.54, .96, .39])
    if not mask:
        for s in SIDES:
            m.vane(head, p+v(.080, -.001, .011*s), p+v(.063, .004, .048*s),
                   .004, X, IRIS if elf else 'e35e47', INK, LIGHT)
    if hood:
        m.loft(head, INK, [(p+v(-.057, -.139), .083, .138, PLATE),
                           (p+v(-.041, .018), .107, .119),
                           (p+v(-.009, .069), .112, .094),
                           (p+v(-.021, .114), .049, .046, SLATE)], 10, folds=.09)
        for s in SIDES:
            curve(m, head, PLATE, [p+v(.105, .069), p+v(.084, .046, .059*s),
                  p+v(.047, -.012, .091*s), p+v(.059, -.096, .105*s),
                  p+v(-.08, -.153, .173*s)], [.013, .016, .017, .020, .009], 5, end=INK)
            m.vane(head, p+v(.076, .076, .016*s), p+v(.047, -.075, .081*s),
                   .012, X+s*.4*Z, PALE, STEEL, FUR, .78)
            m.vane(head, p+v(.06, .032, .086*s), p+v(-.048, -.126, .12*s),
                   .049, Z*s, PLATE, INK, bend=.69)
    else:
        m.loft(head, PLATE if helm else PALE if elf else flesh,
               [(p+v(-.047, -.075), .048, .057), (p+v(-.022, .004), .067, .076),
                (p+v(-.012, .043), .091, .079), (p+v(-.021, .081), .067, .061),
                (p+v(-.031, .092), .036, .037)], 10 if elf else 7, METAL if helm else FUR)
        if elf:
            for s in SIDES:
                curve(m, head, STEEL, [p+v(.043, .048, .047*s), p+v(.039, .009, .065*s),
                      p+v(.048, -.045, .066*s), p+v(.008, -.133, .092*s)],
                      [.016, .014, .011, .001], 4, FUR, PALE)
    if mask:
        m.loft(head, PLATE, [(p+v(.029, -.106), .051, .059, INK),
                             (p+v(.025, -.064), .081, .07),
                             (p+v(.021, -.018), .079, .074, INK)], 10, 7)
        for s in SIDES:
            for i in range(3):
                a = p+v(.099, -.037-.024*i)
                m.vane(head, a, a+v(-.086, .022, .081*s), .011, X+s*Z, SLATE, INK, 7, .93)
    return head


def cloak(m, chest, origin, hem, colour, lining, width):
    cape = m.bone('Mantle', chest, origin)
    if m.detail:
        return fine.cloak(m, cape, origin, hem, colour, lining, width)
    # A flared, fluted hem with a different lining on the inside. Wind lifts
    # the outer edges of the silk, leaving the central folds in shadow.
    n = 20
    start = len(m.xyz)
    for k, t in enumerate((0, .14, .55, 1)):
        for i in range(n):
            angle = tau*i/n
            side = -sin(angle)
            outer = cos(angle) < 0
            x = (.022+.025*t)*cos(angle)+.062*side*side+(.042+.018*sin(3*angle))*(i % 2)*(1-t)
            y = (1-t)**2*(.072*side*side-.054*(i % 2)+.032*sin(angle*5))
            offset = v(x, y, side*(width*(1-t)+.137*t))
            m.point(cape, hem*(1-t)+origin*t+offset,
                    colour if outer else lining, CLOTH)
        if k:
            m.join(start+n*(k-1), n)
    for i in range(1, n-1):
        a = start+3*n
        m.tris.extend([(start, start+i+1, start+i), (a, a+i, a+i+1)])


def elf_legs(m, witch):
    for s in SIDES:
        hip = v(0, .508, s*.07)
        knee = v(.043+s*.049, .313, s*.108)
        ankle = v(s*(.087 if witch else .142)-.044, .079, s*.125)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        boot = m.bone('Hoof', shin, ankle, s)
        if m.detail:
            fine.boot(m, thigh, shin, boot, hip, knee, ankle, s, witch)
            continue
        m.loft(thigh, PLATE, [(knee-.012*Y, .047, .047, INK, blend(thigh, shin, .55)),
                              (knee*.45+hip*.55+.009*X, .077, .067), (hip, .082, .076, INK)],
               7, 7 if witch else CLOTH)
        m.loft(shin, INK, [(ankle-.025*Y, .043, .039), (.73*ankle+.27*knee, .038, .038),
                           (.36*ankle+.64*knee-.014*X, .061, .051, PLATE),
                           (knee, .056, .049), (knee+.027*Y, .056, .059, SLATE)], 7, 7)
        m.vane(shin, knee+.053*Y+.043*X, ankle+.042*X, .046, X, SLATE, INK, METAL, .39)
        m.loft(boot, INK, [(ankle+v(.041, -.077), .096, .049),
                           (ankle+v(.048, -.056), .102, .048, PLATE),
                           (ankle+v(.025, -.029), .067, .043), (ankle, .047, .041)], 7, 7)


def court(m, witch, medusa, elite, flesh):
    chest = m.bone('Spine', 0, v(0, .536))
    if m.detail:
        fine.cuirass(m, chest, witch, medusa, elite, flesh)
    # Continuous cinched cuirass, narrowing again into the neck. The scales
    # and leather straps of the snake archers follow the same ribcage.
    m.loft(chest, PLATE if not medusa else '695240',
           [(v(0, .445), .096, .137, INK, 0), (v(0, .53), .111, .15, PLATE, 0),
            (v(0, .598), .093, .116, INK, blend(0, chest, .65)),
            (v(-.008, .658), .079, .092), (v(-.003, .738), .101, .117),
            (v(.016, .814), .12, .148, SLATE), (v(0, .866), .113, .159),
            (v(-.007, .91), .086, .156, INK), (v(0, .95), .057, .065, flesh)],
           10, 8 if medusa else METAL if witch or elite else 7)
    m.loft(0, '73364c' if medusa else PLATE, [(v(0, .506), .119, .163),
               (v(0, .555), .117, .147, SLATE), (v(0, .589), .11, .13)], 12, 7)
    m.vane(0, v(-.103, .571), v(-.145, .353), .045, -X, VIOLET, INK, TEAM)
    for s in SIDES:
        m.vane(0, v(.126, .538), v(-.054, .608, .158*s), .026, X+s*Z, EDGE, PLATE, METAL, .99)
    m.oval(0, VIOLET, v(.152, .558), (.019, .025, .02), 6, LIGHT)
    m.tube(0, EDGE, v(.126, .558), v(.158, .558), .043, .029, 4, METAL)
    if not m.detail:
        m.tube(chest, flesh, v(0, .907), v(.014, 1.028), .054, .045, finish=10)
    for s in SIDES:
        for i in range(2 if witch or medusa else 3):
            m.vane(chest, v(.09+i*.017, .609+i*.075), v(.011, .691+i*.089, (.11+i*.023)*s),
                   .014 if witch else .023, X+s*Z, SLATE if not medusa else '9b735c',
                   INK, METAL if witch else 7, .66)
    if not medusa:
        elf_legs(m, witch)
        if not witch or elite:
            cloak(m, chest, v(-.086, .921), v(-.399 if witch else -.278, .161 if witch else .106),
                  '43152a' if witch else '302535' if elite else '2b2527', BLOOD if witch else PLATE, .238)
        for s in SIDES:
            for i in range(2 if witch else 3):
                a = v(.115-.064*i, .555, (.04+.047*i)*s)
                b = a+v(-.066, -.11-.053*i if witch else -.192-.067*sin(i+1), .088*s)
                m.vane(0, a, b, .043, X+s*Z, SLATE, INK, METAL if elite else 7, .61)
            if witch:
                m.vane(0, v(.119, .534, .028*s), v(.078, .094+.043*s, .039*s),
                       .037, X, BLOOD, '411328', bend=1.1)
        m.loft(chest, INK, [(v(0, .897), .119, .173), (v(0, .944), .104, .118, PLATE),
                             (v(-.026, .995), .084, .081)], 8, 7)
    if m.detail:
        fittings.dark_court(m,chest,witch,medusa,elite)
    return chest


def sleeve(m, s, arm, elbow, hand, glove, elite, magic=False, hinge=None):
    root = shoulder(s)
    fore = m.bone(hinge or 'Forearm', arm, elbow, s)
    grip = m.bone('Grip', fore, hand, s) if glove is None else glove
    scaled = 'medusa' in m.name
    base = 'dfabc1' if elite else 'a7aa56'
    if m.detail:
        fine.sleeve(m, s, root, elbow, hand, arm, fore, grip, elite, magic, scaled, base)
        return grip
    m.loft(arm, base if scaled else ELF if magic else INK,
           [(root, .052, .049), (.57*root+.43*elbow+.008*X, .047, .044),
            (elbow, .033, .035, base if scaled else 'a18f9d' if magic else PLATE, blend(arm, fore, .52))],
           6, 8 if scaled else 10 if magic else 7, elbow-root, Z)
    if magic:
        m.oval(fore, ELF, elbow, (.034, .038, .037), 5, 10)
        m.vane(fore, elbow+.039*s*Z, hand+.031*s*Z, .033, Z*s, EDGE, INK, METAL, .34)
    m.loft(fore, base if scaled else PLATE, [(elbow, .036, .037),
            (elbow*.75+hand*.25, .048, .042, base if scaled else SLATE),
            (elbow*.23+hand*.77, .031, .029), (hand, .026, .024, base if scaled else INK, grip)],
           6, 8 if scaled else METAL, hand-elbow, Y)
    m.oval(grip, base if scaled else INK, hand, (.045, .038, .036), 6, 8 if scaled else 7)
    if scaled:
        m.oval(arm, base, root-.016*Z*s, (.066, .076, .062), 6, 8)
    else:
        m.loft(arm, PLATE, [(root-.039*Y, .072, .071, SLATE), (root+.022*Y, .08, .077),
                            (root+.055*Y, .048, .044, SLATE)], 7, METAL)
    if elite and not scaled:
        m.vane(arm, root+v(.025, .049, s*.018), root+v(-.108, .104, s*.126),
               .045, Y, SLATE, EDGE, METAL, .51)
    if magic:
        for i in range(-1, 2):
            a = hand+v(.019, -.014, .029*i)
            curve(m, grip, INK, [a, a+v(.067, -.018, i*.02), a+v(.081, .046, i*.013)],
                  [.019, .015, .002], 4)
    return grip


def scout(m, elite):
    chest = court(m, False, False, elite, ELF)
    head = elf_face(m, chest, v(.042, 1.066), ELF, mask=True, hood=True)
    for s in SIDES:
        arm = m.bone('UpperArm', chest, shoulder(s), s)
        hand = v(.136, .455 if s > 0 else .533, .243*s)
        blade = sleeve(m, s, arm, v(-.052, .67, .238*s), hand, None, elite, hinge='Elbow')
        sword = m.bone('Sword', blade, hand, s)
        d = direction(-.86 if s > 0 else -.54)
        u = np.cross(Z, d)
        guard = hand+.083*d
        if m.detail:
            fine.scimitar(m, chest, arm, sword, hand, d, u, s, elite)
            fittings.binding(m,sword,hand-.078*d,d,.017,.155,9,'75544b')
            continue
        for i in (-1, 0, 1):
            a = hand+i*.019*d+.029*s*Z
            m.vane(blade, a-.029*u, a+.032*u, .013, Z*s, SLATE, INK, 7, .96)
        m.tube(sword, INK, hand-.107*d, guard, .022, n=6)
        curve(m, sword, EDGE, [guard-.065*u+.021*d, guard-.034*u, guard+.031*u,
                               guard+.069*u+.026*d], [.006, .014, .014, .005], 4, METAL)
        length = .513 if elite else .417
        tip = guard+length*d+.081*u
        # A long shallow sabre arc. Keep the fuller inside the cutting edge.
        m.loft(sword, SLATE if elite else STEEL,
               [(guard+length*t*d+.081*t**3*u, w, max(.001, w*.34), col)
                for t, w, col in ((0, .016, EDGE), (.23, .019, STEEL), (.53, .02, SLATE),
                                  (.76, .017, STEEL), (.92, .009, PALE), (1, .001, PALE))],
               4, METAL, d, u)
        if elite:
            m.vane(sword, guard+.006*s*Z, tip-.19*d-.064*u+.006*s*Z, .004, Z, PALE, EDGE, METAL)
            m.vane(head, v(.135, 1.041, s*.043), v(.135, .962, .011*s), .027, X, SLATE, INK, METAL)
        elbow = v(-.052, .67, .238*s)
        for i in range(3):
            a = elbow+(.24+.25*i)*(hand-elbow)
            m.tube(m.joints[blade][1], SLATE, a, a+.066*(hand-elbow),
                   .05-.007*i, n=5, finish=METAL if elite else 7)
        m.vane(chest, v(.143, .872, .016*s), v(-.096, .942, .244*s),
               .081, X+s*Z, PLATE, INK, bend=.54)
        for i in range(4):
            a = shoulder(s)+v(.079-i*.043, .023, .017*s)
            m.vane(arm, a, a+v(-.069, -.126-.02*i, .092*s), .041,
                   s*Z, PLATE, EDGE if elite else INK, METAL if elite else 7, bend=.56)
    m.vane(chest, v(.075, .57, -.093), v(.071, .924, .126),
           .02, X, '755c51', BELT, 7, 2.45)
    if not elite:
        bolt_case(m, True, False)
        for s in SIDES:
            for i in range(3):
                a = v(.076-.06*i, .4, (.103+.016*i)*s)
                m.vane(0, a, a+v(-.095, -.172-.027*i, .066*s),
                       .064, X+s*Z, PLATE, INK, bend=.47)
    if elite:
        # A pivot on the shoulder sling leaves both swords in the hands.
        bolt_case(m, True, False)
        base = v(-.146, .99, -.193)
        stock = m.bone('Stock', chest, base)
        axis = direction(-.32)
        nose = base+.446*axis
        if m.detail:
            fittings.stock(m,stock,base,axis,nose)
            muzzle(m,stock,nose+.029*Y)
            return
        m.tube(stock, BOOT, base-.123*axis, nose, .046, .028, 6)
        m.tube(stock, STEEL, base, nose+.029*Y, .019, n=5, finish=METAL)
        for s in SIDES:
            tip = nose+v(-.096, .209*s, .067*s)
            m.tube(stock, SLATE, nose, tip, .029, .012, 5, METAL)
            m.tube(stock, LINEN, tip, base+.162*axis, .006, n=4)
        muzzle(m, stock, nose+.029*Y)


def witch(m, elite):
    chest = court(m, True, False, elite, ELF)
    p = v(.018, 1.069)
    head = elf_face(m, chest, p, ELF)
    tie = p+v(-.063, .076)
    pony = m.bone('Plume', head, tie)
    if m.detail:
        fine.diadem(m, head, pony, p, tie, elite)
    for i in range(-2, 3):
        curve(m, pony, PALE if i % 2 else 'bfb1aa',
              [tie, tie+v(-.065, .046, i*.013), tie+v(-.114, .008, i*.017),
               tie+v(-.151, -.13, i*.022), tie+v(-.217-.034*sin(i), -.29, i*.034),
               tie+v(-.281-.029*sin(i+1), -.407+.014*i, i*.029),
               tie+v(-.238-.043*sin(i*2), -.521+.043*i, i*.04)],
              [.014, .029, .033, .032, .027, .016, .001], 4, FUR, STEEL)
        if elite:
            m.vane(head, p+v(.056, .025, .022*i), p+v(-.084-abs(i)*.081, .196-abs(i)*.047, i*.048),
                   .038, X+.35*Y, SLATE, EDGE, METAL, .45)
    if not elite:
        m.tube(pony, EDGE, tie, tie+v(-.04, .029), .041, .052, 8, METAL)
        for s in SIDES:
            for i in range(3):
                a = p+v(.03-.026*i, .06, s*.047)
                curve(m, head, PALE, [a, a+v(-.025, -.077, .021*s),
                      a+v(-.119, -.199, .053*s), a+v(-.228, -.266-.034*i, .095*s)],
                      [.009, .014, .011, .001], 4, FUR, STEEL)
    for s in SIDES:
        # A lifted rim frames the fitted bodice and the sweep of the collar.
        if elite:
            m.vane(head, p+v(.071, .023), p+v(-.063, .035, .081*s),
                   .024, X+s*Z, EDGE, SLATE, METAL, .78)
        else:
            for i in range(3):
                a = v(.091-.074*i, .53, (.084+.036*i)*s)
                m.vane(0, a, a+v(-.034, -.127-.019*i, .049*s),
                       .035, X+s*Z, SLATE, INK, METAL, .71)
            for i in range(3):
                a = v(.084, .61+.035*i, .025*s)
                m.vane(chest, a, a+v(-.037, .034, .078*s), .01,
                       X+s*Z, SLATE, INK, METAL, .91)
        m.vane(chest, v(.125, .792), v(.018, .873, .148*s), .012,
               X+s*Z, EDGE, SLATE, METAL, 4.0)
        m.vane(chest, v(.041, .921, .089*s), v(-.122, 1.044, .111*s),
               .045, s*Z, SLATE, INK, METAL, .34)
        m.vane(0, v(.114, .488), v(-.038, .561, .159*s), .015,
               X+s*Z, EDGE, PLATE, METAL, 3.2)
        for i in range(3):
            a = shoulder(s)+v(.038, .029-.032*i, .049*s)
            d = v(-.145, .099-.058*i, .087*s) if elite else v(-.103, .045-.042*i, .051*s)
            m.vane(chest, a, a+d, .043, Z*s, SLATE, INK, METAL, .59)
        active = elite or s == 1
        arm = m.bone('Cast' if active else 'Shield', chest, shoulder(s), s)
        hand = v(.333, .88+.037*s, .272*s) if active else v(.042, .474, s*.225)
        grip = sleeve(m, s, arm, v(.105 if active else -.079, .666, .248*s), hand, None, elite, active)
        if active:
            centre = hand+v(.067, .082)
            if m.detail:
                fine.shadow_spell(m, grip, centre, s)
            for j in range(2):
                drift = .0008 if m.detail else .002
                points = [centre+v(.037*cos(1.13*i+j*2.7)-drift*i*i, .026*i-.059, .042*sin(1.13*i+j*2.7))
                          for i in range(7)]
                curve(m, grip, VIOLET, points, [.006, .01, .015, .012, .013, .008, .001],
                      4, LIGHT, IRIS)
            if s == 1:
                muzzle(m, grip, centre+.092*X)


def medusa(m, elite):
    flesh, belly = ('dfabc1', 'eac8a7') if elite else ('a7aa56', 'dacf8a')
    chest = court(m, False, True, elite, flesh)
    tail = m.bone('Tail', 0, v(-.101, .273))
    # Throw a tapering loop out from the hips and curl the tip back on itself.
    # Half-steps follow the tangent of the coil to avoid kinks on the inside.
    keys = [v(-.025, .537), v(-.085, .343), v(-.006, .159), v(.195, .128, -.103),
            v(.144, .115, -.306), v(-.125, .113, -.319), v(-.365, .102, -.085),
            v(-.326, .087, .205), v(-.081, .071, .318), v(.192, .049, .286),
            v(.356, .036, .241), v(.437, .149, .228), v(.371, .221, .219), v(.309, .194, .203)]
    widths = [.142, .145, .148, .123, .111, .107, .1, .085, .068, .048, .032, .022, .013, .003]
    points, radii = [keys[0]], [widths[0]]
    for i, b in enumerate(keys[1:]):
        a = keys[i]
        if i > 0 and i+2 < len(keys):
            points.append((9*(a+b)-keys[i-1]-keys[i+2])/16)
            radii.append(.5*(widths[i]+widths[i+1]))
        points.append(b)
        radii.append(widths[i+1])
    if m.detail:
        fine.coils(m, tail, flesh, belly, keys, widths, elite)
    else:
        start = len(m.xyz)
        curve(m, tail, flesh, points, radii, 8, 16, belly)
        for j in range(start, len(m.xyz)):
            delta = m.xyz[j]-points[(j-start)//8]
            m.colours[j] *= (.79+.15*cos((j-start)*tau/8))*np.array([.92, .91, .86])
            if delta[1] < -.045:
                m.colours[j] *= [1.32, 1.12, .91]
    for s in SIDES:
        for i in range(3):
            a = v(.105-.046*i, .545, s*(.089+.036*i))
            m.vane(0, a, a+v(.016, -.19+.046*i, .06*s), .036, X+s*Z, 'ad628e', '64294c', bend=.38)
    p = v(.03, 1.064)
    head = elf_face(m, chest, p, flesh)
    for i in range(-4, 5):
        a = p+v(-.023, .074, i*.023)
        strand = abs(i)
        side = 1 if i >= 0 else -1
        end = p+v(.035-strand*.017+.051*sin(5*i), .168-strand*.053+.031*sin(4*i),
                  side*(.024+.183*sin(strand*.49)))
        snake = m.bone('Plume', head, a, label=str(i+3))
        if m.detail:
            # Let the vipers reach outward in a loose crown with daylight
            # between the lower coils. Keep the original root of each lock.
            end += v(.007, .027+.016*sin(i), .049*side*strand/4)
            fine.viper(m, snake, end, side, elite, i)
        curve(m, snake, '957282' if elite else '79763c',
              [a, a+v(-.063, .028-.023*strand, i*.004), a+v(-.116, -.053+.043*sin(i), i*.011),
               end+v(-.163, -.042, -.053*side), end+v(-.136, .017, -.021*side),
               end+v(-.089, -.021), end+v(-.068, .019, -.011*side), end+v(-.029, .026),
               end, end+v(.019, -.014)],
              [.023, .024, .018, .014, .014, .012, .012, .013, .016, .009] if m.detail else
              [.033, .035, .031, .027, .025, .021, .019, .018, .024, .012],
              4, 8, flesh)
        if not m.detail:
            m.spike(snake, BLOOD, end+.012*X, end+v(.033, -.048), .006, 10, 4)
            m.spike(snake, IRIS if elite else 'ed9b41', end+.015*side*Z,
                    end+v(.006, .003, .026*side), .007, LIGHT, 4)
    for s in SIDES:
        curve(m, head, 'ad8999' if elite else '8b8943',
              [p+v(-.054, .007, .069*s), p+v(.012, .074, .103*s),
               p+v(.062, .08, .049*s), p+v(.079, .032, .027*s), p+v(.043, .014, .085*s)],
              [.034, .026, .019, .014, .003], 4, 8, belly)
    bolt_case(m, False, elite)
    origin = shoulder(0)
    axis, up = direction(-.48), direction(tau/4-.48)
    hand, string = origin+.529*axis, origin+.314*axis
    bow = m.bone('Bow', chest, origin)
    nock = m.bone('Nock', bow, string)
    left = m.bone('Support', bow, shoulder(-1), -1)
    right = m.bone('DrawArm', chest, shoulder(1), 1)
    sleeve(m, -1, left, v(.225, .695, -.108), hand, None, elite)
    rear = string+.027*Z
    sleeve(m, 1, right, v(.035, .666, .19), rear, m.bone('Grip', nock, rear, 1), elite)
    for s in SIDES:
        limb = s*up*(.51 if elite else .405)
        tip = hand+limb-.104*axis
        if m.detail:
            fine.bow_limb(m, bow, hand, limb, axis, tip, elite)
        curve(m, bow, 'cc9565' if elite else '795439',
              [hand, hand+.25*limb+.006*axis, hand+.47*limb-.022*axis,
               hand+.71*limb-.112*axis, tip-.037*axis-.151*limb, tip-.029*axis-.054*limb, tip],
              [.017, .024, .018, .016, .013, .01, .003], 5, METAL, GOLD)
        m.tube(bow, LINEN, tip, string, .002 if m.detail else .006, n=4, tip=nock)
        for i in range(2):
            a = hand+limb*(.13+.2*i)+(.014-.016*i)*axis
            m.vane(bow, a, a+.22*limb-.021*axis, .017, Z, GOLD, BRONZE, METAL, .41)
        m.oval(bow, IRIS, hand+.237*limb+.008*axis, (.016, .028, .023), 5, LIGHT)
    if m.detail:
        fittings.binding(m,bow,hand-.076*up,up,.021,.149,10,'885049')
        m.tube(nock,WOOD,string,string+.556*axis,.0058,n=14,finish=6)
        m.loft(nock,STEEL,[(string+t*axis,w,r,dye) for t,w,r,dye in [
               (.539,.008,.008,BRONZE),(.548,.008,.008,GOLD),
               (.557,.022,.005,SLATE),(.572,.017,.007,STEEL),
               (.607,.005,.003,EDGE),(.621,.0008,.0006,PALE)]],12,METAL,axis,up)
        for i in range(3):
            out=up*cos(tau*i/3)+Z*sin(tau*i/3)
            a=string+.036*axis+.005*out
            for j in range(6):
                q=a+.013*j*axis
                m.vane(nock,q,q-.031*axis+(.022-.002*j)*out,.006,
                       np.cross(out,axis),'67294b','b66f89',FUR,.26)
    else:
        m.tube(nock, WOOD, string, string+.555*axis, .011, n=5)
        m.spike(nock, STEEL, string+.553*axis, string+.621*axis, .022)
    muzzle(m, nock, string+.621*axis)


def saurianskull(m, parent, p, hide, trim, blind, elite):
    head = m.bone('Skull', parent, p)
    jaw = m.bone('Jaw', head, p+v(.029, -.066))
    if m.detail:
        wild.saurian(m, head, jaw, p, hide, trim, blind, elite)
        return head
    if blind:
        # A long eyeless dome flows into the swept lip. The lower jaw opens
        # below the lip while the nostrils, gill slits and crown stay fixed.
        m.loft(head, hide, [(p-.161*X, .079, .091), (p-.061*X, .131, .134),
                            (p+v(.057, .013), .117, .132), (p+v(.144, .012), .098, .114),
                            (p+v(.219, .002), .071, .095), (p+v(.276, -.017), .047, .078),
                            (p+v(.323, -.044), .016, .043, trim)], 12, 8, X, Y)
        m.loft(jaw, hide, [(p+v(-.031, -.074), .062, .125), (p+v(.119, -.114), .034, .101),
                           (p+v(.246, -.132), .024, .077), (p+v(.295, -.132), .008, .041, trim)],
               9, 8, X, Y)
        m.loft(jaw, MOUTH, [(p+v(.02, -.081), .052, .113), (p+v(.109, -.083), .038, .102),
                            (p+v(.251, -.09), .032, .075), (p+v(.289, -.096), .027, .046)],
               8, CLOTH, X, Y)
        for s in SIDES:
            for i in range(4):
                a = p+v(.094-.046*i, .043+.013*i, .115*s)
                m.vane(head, a, a+v(-.052, -.108, .018*s), .018, Z*s, trim, INK, 8, .57)
            curve(m, head, trim, [p+v(-.081, .023, .123*s), p+v(.05, -.018, .133*s),
                  p+v(.168, -.052, .109*s), p+v(.268, -.057, .076*s), p+v(.314, -.054, .009*s)],
                  [.019, .018, .014, .011, .008], 6, 8, hide)
            for i in range(10):
                a = p+v(.068+i*.024, -.036-.0029*i, s*(.113-.00065*i*i))
                m.spike(head, BONE, a, a+v(.007, -.037-.012*(i % 2)), .009, CLOTH, 4)
                if i % 2:
                    b = a+v(.007, -.062, -.004*s)
                    m.spike(jaw, BONE, b, b+v(-.005, .029), .011, CLOTH, 4)
        return head
    m.loft(head, hide, [(p-.14*X, .079, .091), (p-.061*X, .129, .142),
                        (p+.063*X, .122, .137), (p+v(.141, -.006), .069, .103),
                        (p+v(.236, -.017), .061, .096),
                        (p+v(.287, -.024), .056, .087), (p+v(.326, -.038), .031, .056)], 11, 8,
           axis=X, across=Y)
    m.loft(jaw, hide, [(p+v(-.031, -.074), .062, .128), (p+v(.119, -.122), .036, .107),
                       (p+v(.272, -.156), .031, .092), (p+v(.301, -.154), .022, .064, trim)],
           8, axis=X, across=Y)
    m.tube(jaw, MOUTH, p+v(.038, -.075), p+v(.286, -.134), .061, .031, 7)
    for s in SIDES:
        side = s*Z
        eye = p+v(.083, .031, .116*s)
        m.oval(head, INK, eye, (.046, .044, .023), 7)
        m.oval(head, 'ffb781', eye+.016*side, (.029, .016, .014), 7, LIGHT)
        m.oval(head, INK, eye+.028*side, (.006, .021, .004), 5)
        m.tube(head, trim, eye+v(-.094, .061), eye+v(.064, .009, -.026*s), .046, .016, 7, METAL)
        m.spike(head, trim, p+v(-.026, .082, .084*s), p+v(-.205, .161, .144*s), .049)
        curve(m, head, SLATE, [p+v(-.07, .018, .127*s), p+v(.082, -.047, .119*s),
              p+v(.196, -.068, .089*s), p+v(.313, -.061, .049*s)],
              [.029, .016, .011, .005], 6, 8, hide)
        m.oval(head, MOUTH, p+v(.28, -.02, .087*s), (.022, .013, .011), 5)
        for i in range(7):
            a = p+v(.083+i*.035, -.067-.001*i, s*(.091-.002*i))
            m.spike(head, IVORY, a, a+v(.007, -.049-.019*(i % 2)), .015, CLOTH, 4)
            b = a+v(.017, -.051-.004*i)
            m.spike(jaw, BONE, b, b+v(-.01, .033), .013, CLOTH, 4)
    if elite:
        m.loft(head, PLATE, [(p+v(-.164, .059), .095, .137), (p+v(-.012, .089), .076, .159),
                             (p+v(.154, .026), .024, .077, EDGE)], 7, METAL, X, Y)
        m.vane(head, p+v(-.059, .171), p+v(.178, .041), .064, Y, VIOLET, PALE, TEAM)
    return head


def scaly_legs(m, hip, skin, claws, mount, elite):
    for s in SIDES:
        root = hip+.127*s*Z
        knee = root+v(.193+.061*s, -.146, .073*s)
        hock = v(-.189+.13*s, .178, s*.227)
        ankle = hock+v(.082, -.113)
        thigh = m.bone('Thigh', 0, root, s)
        shin = m.bone('Shin', thigh, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        radius = .148 if mount else .113
        if m.detail:
            wild.saurian_leg(m, thigh, shin, foot, root, knee, hock, ankle, skin, claws, s, mount, elite)
            continue
        m.loft(thigh, skin, [(knee-.044*Y, .059, .059), (knee, .082, .074),
                             (.46*knee+.54*root, radius, .105), (root, radius, radius*.86),
                             (root+.112*Y, .083, .074)], 9)
        m.tube(shin, skin, knee, hock, .078, .041, 8)
        m.oval(shin, skin, hock, (.051, .066, .047), 7)
        m.tube(shin, skin, hock, ankle, .051, .046)
        m.oval(foot, skin, ankle+.029*X, (.102, .065, .071), 7)
        for i in range(-1, 2):
            end = ankle+v(.161-.027*abs(i), -.039, i*.076)
            m.tube(foot, skin, ankle+.036*X, end, .034, .023, 5)
            m.spike(foot, claws, end-.017*X, end+v(.064, -.021, i*.012), .027, CLOTH)
        if mount:
            for i in range(4):
                a = root+v(.023*i, .044-.033*i, .104*s)
                m.vane(thigh, a, a+v(-.109, -.04, s*.031), .039, s*Z, SLATE, INK, METAL)
            if elite:
                m.oval(thigh, PLATE, knee+.042*s*Z, (.094, .116, .072), 8, METAL)
                m.spike(thigh, EDGE, knee+v(.016, .009, .083*s), knee+v(.091, .037, .182*s), .046)
        else:
            m.tube(shin, BELT, .21*knee+.79*hock, .35*knee+.65*hock, .058, .065)


def spear(m, grip, hand, angle, reach, elite, mounted):
    d = direction(angle)
    u = np.cross(Z, d)
    point = hand+reach*d
    butt = hand-(.418 if mounted else .53)*d
    if m.detail:
        fittings.binding(m,grip,hand-.255*d,d,.023,.543,21,'855539')
        fittings.binding(m,grip,point-.095*d,d,.031,.132,7,'ba905c')
        return wild.stone_spear(m, grip, hand, d, u, point, butt, elite)
    m.tube(grip, INK if mounted else WOOD, butt, point, .023, .017, 7)
    m.tube(grip, EDGE if mounted else BELT, point-.093*d, point+.014*d, .033, .027, 7)
    m.spike(grip, STEEL, butt+.04*d, butt-.072*d, .026)
    blade = (.327 if mounted else .236)*d + (.103 if mounted else 0)*u
    m.loft(grip, SLATE if mounted else '92847a', [(point, .035, .024), (point+.21*blade, .069, .019),
                                               (point+.76*blade-.021*u, .039, .017, STEEL),
                                               (point+blade, .002, .003, PALE)], 5, METAL, d, u)
    if elite:
        for i in range(2):
            a = point+(.24+.27*i)*blade
            for s in SIDES:
                m.spike(grip, BONE if not mounted else EDGE, a, a+.117*s*u-.098*d, .04)
    for i in range(3):
        a = point-(.029*i+.023)*d
        m.tube(grip, PALE if mounted else LINEN, a-.012*d, a, .033, .034, 5)


def reptile(m, elite):
    skin, trim = ('754a48', 'b68364') if elite else ('706874', 'b7a294')
    hip = v(-.121, .479)
    scaly_legs(m, hip, skin, BONE, False, elite)
    chest = m.bone('Spine', 0, hip)
    m.loft(chest, skin, [(hip-.093*Y, .139, .154, skin, 0), (hip, .17, .162, skin, 0),
                         (v(-.152, .598), .139, .114), (v(-.108, .786), .181, .197),
                         (v(-.044, .878), .169, .171), (v(.042, .961), .097, .127)], 10, 8)
    m.loft(0, BELT, [(hip-.146*Y, .197, .214), (hip+.048*Y, .178, .183, BOOT)], 10, folds=.089)
    m.tube(0, BELT, hip+.02*Y, hip+.081*Y, .193, .18, 9, 7)
    m.vane(0, hip+v(-.184, .068), hip+v(-.264, -.174), .042, -X, VIOLET, INK, TEAM)
    neck = m.bone('Neck', chest, v(.013, .848))
    m.tube(neck, skin, v(-.02, .85), v(.159, .978), .145, .116, 9)
    head = saurianskull(m, neck, v(.208, .99), skin, trim, True, elite)
    if m.detail:
        wild.cave_hide(m, chest, neck, hip, skin, trim, elite)
        fittings.cave_scales(m,chest,neck,hip,skin,trim,elite)
    for i, (bone, x, y) in enumerate([(head, .236, 1.091), (head, .149, 1.104),
                                     (neck, .059, 1.026), (chest, -.062, .952),
                                     (chest, -.169, .886), (chest, -.238, .814),
                                     (chest, -.272, .741), (chest, -.28, .667)]):
        a = v(x, y)
        tip = a+v(-.126-.022*i, .082-.021*i)*(1.12 if elite else 1)
        curve(m, bone, skin, [a-.044*Y, a+.041*Y-.045*X, .72*tip+.28*a+.042*Y, tip-.029*X],
              [.036, .023, .011, .001], 5, 8, trim)
    for i in range(11):
        r = v(.17*cos(i*tau/11), 0, .195*sin(i*tau/11))
        m.vane(0, hip+r+.064*Y, hip+1.4*r-v(.044, .22+.063*sin(i*1.9)), .063,
               r, '705645', '3b3028', 7, .52)
    for s in SIDES:
        for i in range(4):
            a = v(.066-.01*i, .741-.044*i)
            m.vane(chest, a, a+v(-.143, .081, (.193-.019*i)*s), .025,
                   X+s*Z, trim, skin, 8, .39)
    for s in SIDES:
        root = v(-.041, .786, .158*s)
        elbow = v(-.154 if s > 0 else .023, .534, s*.273)
        hand = v(.172, .479, .298) if s > 0 else v(.344, .437, -.215)
        arm = m.bone('UpperArm', chest, root, s)
        fore = m.bone('Elbow', arm, elbow, s)
        grip = m.bone('Sword' if s > 0 else 'Grip', fore, hand, s)
        if m.detail:
            wild.cave_arm(m, arm, fore, grip, root, elbow, hand, skin, trim, s, elite)
            if s > 0:
                spear(m, grip, hand, .54, .919, elite, False)
            continue
        m.oval(arm, skin, root, (.092, .12, .086), 8)
        m.loft(arm, skin, [(root, .078, .077), (.44*root+.56*elbow, .072, .077),
                          (elbow, .052, .051)], 9, 8, elbow-root, Z)
        m.vane(arm, root+.073*s*Z, elbow+.046*s*Z, .047, s*Z, trim, skin, 8, .43)
        m.vane(fore, elbow+.024*Y, hand+.043*Y, .062, Y, skin, trim, 8, .46)
        m.tube(fore, skin, elbow, hand, .068, .04, 7)
        m.oval(grip, skin, hand, (.075, .068, .054), 6)
        for i in range(-1, 2):
            a = hand+v(.027, .023*i, .029*s)
            b = a+v(.054, -.027, -.067*s) if s > 0 else a+v(.121, -.047, i*.022)
            curve(m, grip, skin, [a, b+.031*Y, b-.025*Y], [.015, .014, .002], 4, end=BONE)
        if s > 0:
            spear(m, grip, hand, .54, .919, elite, False)
        if elite:
            for i in range(2):
                a = elbow+.193*(1+i)*(hand-elbow)
                m.tube(fore, BRONZE, a-.019*X, a+.019*X, .069, .073, 6, METAL)
                m.spike(fore, BONE, a+s*.041*Z, a+v(-.097, .019, s*.156), .031)


def raider(m, elite):
    hip = v(-.116, .498)
    hide = '514655' if elite else '675663'
    scaly_legs(m, hip, hide, STEEL, True, elite)
    barrel(m, hide, [(-.36, .51, .088, .102), (-.201, .495, .17, .182),
                    (.031, .5, .15, .175), (.203, .538, .179, .173), (.354, .639, .109, .112)])
    tail = m.bone('Tail', 0, v(-.268, .519))
    path = [v(-.232, .507), v(-.417, .494), v(-.567, .453), v(-.694, .39),
            v(-.762, .293), v(-.759, .196), v(-.693, .128), v(-.561, .073)]
    curve(m, tail, hide, path, [.125, .1, .078, .063, .048, .032, .019, .003], 10, 8, SLATE)
    for i in range(4):
        a = path[i]
        m.vane(tail, a, a+v(-.154, .153-.031*i), .056-.008*i, Z,
               EDGE if elite else SLATE, PLATE, METAL if elite else 8)
        if elite:
            m.tube(tail, PLATE, a, a*.45+.55*path[i+1], .133-.021*i, .124-.019*i, 9, 13)
    neck = m.bone('Neck', 0, v(.254, .558))
    m.loft(neck, hide, [(v(.223, .494), .129, .151), (v(.307, .616), .143, .143),
                        (v(.356, .737), .116, .121), (v(.412, .811), .12, .114),
                        (v(.497, .838), .126, .113, SLATE)], 11, 8)
    head = saurianskull(m, neck, v(.497, .835), hide, EDGE, False, elite)
    for s in SIDES:
        if not m.detail:
            # A brow overhang and lower lid narrow the deep-set watchful eye.
            m.vane(head, v(.519, .908, .139*s), v(.652, .868, .116*s),
                   .019, Z*s, SLATE, EDGE, 8, .89)
            m.vane(head, v(.527, .849, .126*s), v(.627, .863, .128*s),
                   .011, Z*s, hide, SLATE, 8, 1.81)
        if not elite:
            for i in range(4):
                a = v(.497-.045*i, .934-.022*i, .093*s)
                m.vane(head, a, a+v(-.091, .043-.014*i, .047*s),
                       .039, Z*s, hide, SLATE, 8, .49)
        for i in range(4):
            a = v(.287+i*.049, .537+i*.051, s*.107)
            m.vane(neck, a+.084*X, a+v(-.051, -.054, s*.056), .053, Z*s, EDGE, PLATE, METAL, .34)
            if elite:
                m.spike(neck, STEEL, a+.034*s*Z, a+v(-.053, .068, s*.131), .038)
        arm = m.bone('Arm', 0, v(.215, .498, .123*s), s)
        wrist = v(.354, .392, .157*s)
        curve(m, arm, hide, [v(.198, .532, .127*s), v(.213, .461, .148*s),
              v(.191, .383, .174*s), v(.269, .397, .167*s), wrist],
              [.062, .055, .044, .036, .024], 6, 8)
        for i in (-1, 0, 1):
            curve(m, arm, BONE, [wrist, wrist+v(.044-.008*i*i, -.024, i*.021),
                  wrist+v(.052, -.074+.013*i*i, i*.031)], [.014, .012, .001], 4, METAL, BOOT)
        # A bridle over the cheek and two gilt-edged breast straps hold
        # the saddle in silhouette even when the head turns.
        m.tube(head, BELT, v(.538, .758, .142*s), v(.678, .845, .103*s), .014, n=5)
        m.oval(head, EDGE, v(.537, .759, .146*s), (.022, .024, .012), 5, METAL)
        curve(m, neck, BELT, [v(.143, .648, .148*s), v(.291, .559, .159*s),
              v(.401, .529, .098*s), v(.435, .507)], [.017, .015, .016, .023], 5, 7, EDGE)
        if not elite:
            for i in range(3):
                a = v(.29+.041*i, .53+.056*i, s*.151)
                m.spike(neck, EDGE, a, a+v(.018, .013, .021*s), .012)
    m.loft(0, '673e61', [(v(-.069, .355), .174, .225), (v(-.069, .517), .195, .243),
                       (v(-.069, .65), .149, .175, PLATE)], 12, 7)
    m.oval(0, BELT, v(-.081, .654), (.191, .084, .179), 8)
    rider = m.bone('Rider', 0, v(-.092, .676))
    m.loft(rider, PLATE, [(v(-.093, .669), .102, .119), (v(-.094, .796), .08, .094),
                          (v(-.081, .872), .094, .114), (v(-.059, .939), .114, .142, SLATE),
                          (v(-.055, .987), .102, .145), (v(-.041, 1.044), .068, .079, EDGE)],
           10, 13)
    m.tube(rider, VIOLET, v(-.098, .759), v(-.097, .785), .099, .098, 8, TEAM)
    m.tube(rider, ELF, v(-.046, 1.015), v(-.03, 1.113), .059)
    cloak(m, rider, v(-.136, .993), v(-.629, .686), '603663', '3f273f', .221)
    skull = elf_face(m, rider, v(-.026, 1.154), ELF, helm=elite)
    if m.detail:
        wild.raider_harness(m, rider, head, neck, tail, path, elite)
        fittings.saddle(m,rider,neck,elite)
    for s in SIDES:
        if elite:
            m.vane(skull, v(.043, 1.187), v(.052, 1.135, .016*s),
                   .018, X, EDGE, PLATE, METAL, .86)
            m.vane(skull, v(.017, 1.197, .052*s), v(.036, 1.068, .062*s),
                   .033, Z*s, STEEL, PLATE, METAL, .81)
            for i in range(3):
                a = v(.029-.038*i, 1.184+.017*i, .048*s)
                m.vane(skull, a, a+v(-.121, .051, .031*s), .029, Z*s, SLATE, EDGE, METAL, .32)
        else:
            # Saddlebags and rolled bedroll on the lighter outrider.
            m.loft(0, '855748', [(v(-.192, .419, .238*s), .062, .025),
                   (v(-.187, .526, .25*s), .074, .034), (v(-.176, .563, .226*s), .069, .026, BELT)], 7, 7)
            m.vane(0, v(-.177, .562, .244*s), v(-.183, .452, .276*s), .083, Z*s, BELT, BOOT, 7, .32)
            m.oval(0, GOLD, v(-.184, .482, .283*s), (.012, .013, .009), 5, METAL)
            m.tube(0, BELT, v(-.259, .624), v(-.259, .624, .219*s), .053, n=9, finish=7)
            m.tube(0, BOOT, v(-.259, .624, .132*s), v(-.259, .624, .154*s), .058, n=9, finish=7)
        for i in range(4):
            a = v(-.008+.017*i, .802+.043*i, .014*s)
            m.vane(rider, a, a+v(-.092, .058, (.097+.01*i)*s),
                   .026, X+s*Z, EDGE, SLATE, 13, .87)
        curve(m, rider, BELT, [v(-.127, .668, .128*s), v(-.096, .429, .252*s),
              v(.121, .349, .159*s), v(.366, .514, .045*s)], [.034, .021, .034, .021], 6, 7)
        for i in range(4):
            a = v(-.012-.038*i, 1.039, .139*s)
            m.vane(rider, a, a+v(-.111, .049-.034*i, .126*s),
                   .056, Z*s, SLATE, EDGE, METAL, .34)
            b = v(.139-.077*i, .546, .162*s)
            m.vane(0, b, b+v(-.112, -.237+.015*i, .097*s), .068,
                   s*Z, PLATE, EDGE if elite else '8b537b', 13 if elite else 7, .63)
            b = v(.525-.03*i, .952-.009*i, .036*s)
            m.vane(head, b, b+v(-.125, .074-.021*i, .096*s), .046,
                   s*Z, SLATE, EDGE, METAL if elite else 8, .37)
        m.vane(skull, v(.032, 1.202, .051*s), v(-.16, 1.248 if elite else 1.173, .094*s),
               .038, Z*s, EDGE if elite else PALE, SLATE if elite else STEEL, METAL if elite else FUR, .41)
        if elite:
            for i in range(4):
                a = v(.156-.053*i, .662-.033*i, .116*s)
                m.vane(0, a, a+v(-.166, .076, .111*s), .06, Z*s, SLATE, EDGE, 13, .31)

    plume = m.bone('Plume', skull, v(-.049, 1.232))
    if m.detail:
        wild.horsehair(m, plume, elite)
    for i in range(-2, 3):
        rise = .045 if elite else -.013
        curve(m, plume, '643068' if elite else PALE,
              [v(-.052, 1.214), v(-.109, 1.277+rise, .012*i), v(-.192, 1.284+rise, .018*i),
               v(-.249, 1.227+rise, .029*i), v(-.309, 1.161+rise-.013*i, .039*i),
               v(-.396+.019*i, 1.143-.019*i, .043*i)], [.019, .026, .03, .028, .021, .002],
              4, FUR, 'b2689e' if elite else STEEL)
    for s in SIDES:
        knee, boot = v(.073, .571, .242*s), v(-.062, .359, .268*s)
        m.tube(0, INK, v(-.103, .693, .088*s), knee, .084, .052, 7)
        m.loft(0, PLATE, [(boot, .039, .04), (.65*knee+.35*boot, .066, .052, SLATE),
                           (knee, .057, .044)], 7, METAL, knee-boot, Z)
        m.vane(0, knee+.041*X, boot+.052*X, .041, X+s*Z, EDGE, PLATE, METAL, .71)
        m.oval(0, INK, boot+.034*X, (.101, .064, .047), 7)
        m.oval(0, SLATE, knee+.021*s*Z, (.062, .069, .054), 7, METAL)
        m.vane(0, knee+v(.037, .059, .029*s), knee+v(-.063, -.04, .081*s),
               .019, Z*s, EDGE, PLATE, METAL, 1.54)
        root = v(-.057, .984, s*.139)
        elbow = root+v(-.07, -.159, s*.066)
        hand = v(.121, .82, .294) if s > 0 else v(.11, .863, -.132)
        arm = m.bone('Arm' if s > 0 else 'Rein', rider, root, s, 'rider')
        m.oval(arm, PLATE, root, (.095, .108, .091), 8, METAL)
        m.tube(arm, INK, root, elbow, .064, .046)
        m.loft(arm, PLATE, [(elbow, .045, .046), (.73*elbow+.27*hand, .054, .049, SLATE),
                             (hand, .03, .029)], 7, METAL, hand-elbow, Y)
        m.oval(arm, INK, hand, (.052, .058, .046))
        if m.detail:
            wild.rider_arm(m, arm, root, elbow, hand, knee, boot, s, elite)
        if s > 0:
            lance = m.bone('Lance', arm, hand, s)
            d = direction(.539)
            u = np.cross(Z, d)
            point = hand+.708*d
            if m.detail:
                wild.lance(m, lance, hand, d, u, point, elite)
                fittings.binding(m,lance,hand-.21*d,d,.019,.372,16,'854962')
                continue
            m.tube(lance, BOOT, hand-.674*d, point, .018, .014, 8, 7)
            m.spike(lance, STEEL, hand-.646*d, hand-.77*d, .021)
            m.loft(lance, SLATE, [(point, .024, .012), (point+.072*d, .043, .016, EDGE),
                   (point+.163*d+.009*u, .042, .014), (point+.253*d+.036*u, .026, .009, STEEL),
                   (point+.334*d+.096*u, .002, .002, PALE)], 4, METAL, d, u)
            for i in range(3):
                a = point-(.029*i+.023)*d
                m.tube(lance, EDGE, a-.012*d, a, .023, .024, 5, METAL)
                barb = point+(.064+.071*i)*d+.004*i*i*u
                m.spike(lance, STEEL, barb-.034*u, barb-.045*d-.066*u, .014)
                if elite:
                    m.spike(lance, EDGE, barb+.033*u, barb-.048*d+.072*u, .015)
            for i in range(-1, 2):
                a = hand+i*.019*d+.031*Z
                m.vane(arm, a-.029*Y, a+.032*Y, .013, Z, STEEL, INK, METAL, .98)
        else:
            m.tube(arm, BELT, hand, v(.539, .76, -.144), .012, n=5, tip=head)


def minotaur(m, elite):
    hair, rust = ('45302c', '88584a') if elite else ('37292c', '674b40')
    chest = m.bone('Spine', 0, v(0, .54))
    m.loft(chest, hair, [(v(-.048, .406), .126, .164, hair, 0), (v(-.036, .594), .13, .177),
                         (v(-.036, .774), .189, .269), (v(-.059, .919), .217, .299),
                         (v(-.094, 1.032), .171, .18), (v(-.088, 1.134), .124, .096)], 12, FUR)
    neck = m.bone('Ram', chest, v(.017, .948))
    m.tube(neck, hair, v(-.038, .936), v(.182, 1.098), .202, .164, 10, FUR)
    head = m.bone('Skull', neck, v(.156, 1.101))
    m.loft(head, rust, [(v(.061, 1.084), .123, .146, hair), (v(.173, 1.103), .172, .191, hair),
                        (v(.277, 1.092), .142, .154), (v(.337, 1.032), .097, .112),
                        (v(.426, .998), .071, .108)], 11, FUR, X, Y)
    m.loft(head, '4c3634', [(v(.37, 1.015), .067, .093), (v(.432, .989), .071, .111),
                            (v(.48, .993), .044, .079, '755249')], 12, 10, X, Y)
    jaw = m.bone('Jaw', head, v(.223, .984))
    if m.detail:
        wild.bull_head(m, head, jaw, hair, rust, elite)
    m.tube(jaw, hair, v(.186, .977), v(.418, .932), .097, .054, 9, FUR)
    for i in range(-4, 5):
        a = v(.239, 1.204, .027*i)
        m.vane(head, a, a+v(.072, -.108+.014*abs(i), .004*i), .032, X, rust, hair, FUR)
        m.vane(jaw, v(.272, .975, i*.02), v(.19, .729+abs(i)*.041, .031*i),
               .038, X, rust, hair, FUR)
    tail = m.bone('Tail', 0, v(-.154, .5))
    curve(m, tail, hair, [v(-.142, .51), v(-.3, .405), v(-.478, .359), v(-.513, .271),
                         v(-.462, .179)], [.029, .023, .017, .015, .012], 7, FUR)
    for i in range(-2, 3):
        m.vane(tail, v(-.482, .234), v(-.435-i*.018, .079+.021*cos(i), .02*i),
               .025, Z, rust, hair, FUR, bend=.9)
    for i in range(14):
        d = v(cos(i*tau/14), 0, sin(i*tau/14))
        a = v(-.041, .524)+.182*d
        b = a+.123*d-v(.015, .249+.051*cos(i*3)+.168*d[0]**6)
        m.vane(0, a, b, .079, d, '79455b', '462439', bend=.38)
        if elite:
            m.vane(0, a+.022*d, a+.13*d-.194*Y, .068, d, '683d34', BRONZE, 13, .38)
            m.spike(0, GOLD, a+.063*d-.04*Y, a+.089*d-.04*Y, .015)
    m.loft(0, '643546', [(v(-.034, .315), .199, .254), (v(-.038, .486), .166, .21, INK),
                       (v(-.034, .583), .158, .195)], 16, folds=.15)
    m.tube(0, BELT, v(-.04, .518), v(-.04, .595), .19, .183, 12)
    m.tube(0, BRONZE, v(.129, .554), v(.179, .554), .066, .057, 6, METAL)
    if elite:
        m.loft(chest, BRONZE, [(v(-.022, .596), .145, .177, GOLD), (v(-.024, .67), .17, .208),
                              (v(-.023, .867), .218, .299), (v(-.059, .969), .204, .261, GOLD)], 12, METAL)
    pivot = v(.441, .669, .072)
    haft = m.bone('Polearm', chest, pivot)
    d = unit(v(.582, .781, -.187))
    cross = unit(np.cross(Z, d))
    cross = unit(cross+.48*np.cross(d, cross))
    broad = np.cross(d, cross)
    top = pivot+.637*d
    if m.detail:
        wild.bull_harness(m, chest, tail, hair, rust, elite)
        wild.labrys(m, haft, pivot, top, d, cross, broad, elite)
        fittings.bull(m,chest,elite)
        fittings.binding(m,haft,pivot-.307*d,d,.038,.738,26,'88503c')
    m.tube(haft, WOOD, pivot-.37*d, top+.128*d, .036, .029, 9)
    m.tube(haft, SLATE, top-.143*d, top+.123*d, .056, .064, 9, METAL)
    for t in (-.351, .499, .594, .698):
        radius = .069 if t > .37 else .048
        m.tube(haft, GOLD if elite else STEEL, pivot+t*d, pivot+(t+.022)*d,
               radius, radius, 8, METAL)
    for s in SIDES:
        side = s*Z
        scale = 1.22 if elite else .935
        a = v(.133, 1.163, s*.117)
        horn = [a, a+.117*side, a+v(.028, -.009, s*.217)*scale, a+v(.046, .016, s*.29)*scale,
                a+v(.057, .082, s*.328)*scale, a+v(.076, .164, s*.294)*scale,
                a+v(.092, .212, s*.213)*scale]
        if m.detail:
            wild.horn_sheath(m, head, horn, elite)
        else:
            curve(m, head, 'ad9276' if elite else '908170', horn,
                  [.072, .065, .061, .057, .044, .023, .001], 9, end=IVORY)
        if elite:
            for loc in (2, 4):
                axis = unit(horn[loc+1]-horn[loc-1])
                m.tube(head, BRONZE, horn[loc]-.012*axis, horn[loc]+.012*axis,
                       .069 if loc == 2 else .051, n=8, finish=METAL)
        m.vane(head, v(.119, 1.106, .12*s), v(.049, 1.031, .346*s), .076, X, rust, hair, FUR)
        if not m.detail:
            m.oval(head, INK, v(.472, 1.011, s*.059), (.014, .014, .026), 7)
            pupil = v(.303, 1.145, .118*s)
            m.oval(head, INK, pupil, (.041, .042, .027), 7)
            m.oval(head, 'efb97b', pupil+v(.016, 0, .017*s), (.019, .012, .012), 6)
            m.tube(head, hair, pupil+v(.03, .009, -.029*s), pupil+v(-.083, .057, .055*s), .027, .046, 7, FUR)
        root = v(-.031, .923, .267*s)
        elbow = v(.071, .661, .338*s)
        hand = pivot-.164*s*d
        arm = m.bone('Support', chest, root, s)
        fore = m.bone('Forearm', arm, elbow, s)
        grip = m.bone('Grip', haft, hand, s)
        if m.detail:
            wild.bull_arm(m, arm, fore, grip, root, elbow, hand, d, s, hair, rust, elite)
        m.loft(arm, rust, [(root+.116*Y, .063, .072, hair), (root+.054*Y, .153, .138),
                            (root-.019*Y, .166, .148), (.66*root+.34*elbow, .141, .128),
                            (.4*root+.6*elbow, .14, .115), (elbow, .079, .087, hair)],
               12, FUR, -Y, X)
        m.oval(arm, rust, .51*root+.49*elbow+.061*X, (.106, .164, .095), 9, 10)
        m.oval(chest, BRONZE if elite else rust, v(.071, .873, .138*s),
               (.136, .088, .138), 10, 13 if elite else FUR)
        m.vane(chest, v(-.251, .953, .116*s), v(-.203, .64, .135*s),
               .07, -X, SLATE, INK, TEAM, .48)
        if elite:
            curve(m, arm, '733d30', [root+v(-.179, .021), root+v(-.089, .153),
                  root+v(.068, .158), root+v(.158, .091), root+v(.107, -.009)],
                  [.077, .081, .092, .084, .068], 9, 7)
            for i in range(6):
                a = root+v(.174*cos(i*.56), .171*sin(i*.56), s*.081)
                m.spike(arm, GOLD, a, a+.036*side, .024)
        else:
            for i in range(3):
                m.oval(chest, rust, v(.112+.011*i, .65+.065*i, s*.07),
                       (.056, .049, .072), 8, FUR)
        for i in range(3):
            a = elbow+(.24+.175*i)*(hand-elbow)
            m.tube(fore, BRONZE if elite else BOOT, a, a+.111*(hand-elbow),
                   .128-i*.01, .119-i*.01, 9, 13 if elite else 7)
            m.oval(fore, GOLD if elite else SLATE, a+(.129-i*.01)*side,
                   (.017, .021, .019), 5, METAL)
        for i in range(8):
            a = v(-.194, 1.065-.029*i, s*(.089+.019*i))
            m.vane(chest, a, a+v(-.127, -.077, .042*s), .052, -X+side, rust, hair, FUR, .69)
        m.loft(fore, rust, [(elbow-.037*X, .072, .072), (elbow+.051*X, .119, .108),
                            (.55*elbow+.45*hand, .115, .102),
                            (hand, .063, .07, hair, grip)], 10, FUR, hand-elbow, Y)
        m.tube(blend(fore, grip, .68), BELT, .51*hand+.49*elbow, .83*hand+.17*elbow,
               .103, .091, 8, tip=grip)
        if not m.detail:
            m.oval(grip, rust, hand, (.099, .107, .094), 9)
            for i in range(-1, 2):
                a = hand+i*.04*d
                m.tube(grip, hair, a+.061*X, a+.091*X, .031, .023, 6, FUR)
        for i in range(5):
            a = root+v(.091-.051*i, .044, .111*s)
            m.vane(arm, a, a+v(-.081, -.16, .055*s), .046, side, rust, hair, FUR, .41)
        if elite:
            m.tube(chest, BOOT, v(.091, .637), v(.102, .98, s*.212), .043, .07, 7)
            for i in range(4):
                m.oval(chest, GOLD, v(.149, .707+.067*i, s*(.056+i*.041)), (.018, .021, .02), 6, METAL)
        hip = v(-.051, .443, s*.126)
        knee = v(.088+.093*s, .261, s*.187)
        ankle = v(-.044+.104*s, .09, .205*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        hoof = m.bone('Hoof', shin, ankle, s)
        m.loft(thigh, hair, [(knee-.039*Y, .079, .071), (knee+.047*Y, .107, .087, rust),
                (.58*hip+.42*knee, .128, .11), (hip, .126, .125)], 11, FUR)
        m.oval(thigh, rust, .49*hip+.51*knee+.058*side, (.115, .142, .064), 9, FUR)
        m.oval(shin, hair, knee-.045*Y, (.091, .099, .079), 8, FUR)
        curve(m, shin, hair, [knee, ankle+v(-.056, .087), ankle], [.088, .078, .067], 8, FUR)
        m.tube(shin, BRONZE if elite else BELT, ankle+.028*Y, ankle+.083*Y, .084, .092, 9, METAL)
        for i in SIDES:
            toe = ankle+v(.048, -.089, i*.051)
            m.loft(hoof, INK, [(toe, .119, .048), (toe+.046*Y, .114, .044, SLATE),
                              (ankle+i*.028*Z, .064, .044)], 7)
        if m.detail:
            wild.bull_leg(m, thigh, shin, hoof, hip, knee, ankle, s, hair, rust, elite)
            continue
        u = cross*s*scale
        # A narrow neck, flared horns and a continuous convex cutting edge.
        m.loft(haft, PLATE, [(top+.134*u-.199*d, .004, .002, PALE),
                            (top+.166*u-.152*d, .049, .01, STEEL),
                            (top+.167*u-.087*d, .079, .019),
                            (top+.126*u-.042*d, .136, .026),
                            (top+.126*u+.042*d, .136, .026),
                            (top+.167*u+.087*d, .079, .019),
                            (top+.166*u+.152*d, .049, .01, STEEL),
                            (top+.134*u+.199*d, .004, .002, PALE)], 6, METAL, d, u)
        for sign in SIDES:
            for i in range(3):
                a = top+.026*sign*broad + (.075+.046*i)*u
                b = a+(.078+.033*i)*d
                m.vane(haft, a, b, .013, broad, GOLD if elite else EDGE, BRONZE if elite else SLATE, METAL)
        m.vane(haft, top+.027*broad*s-.206*cross, top+.027*broad*s+.206*cross, .023, broad, STEEL, PALE, METAL)
        m.tube(haft, BRONZE if elite else STEEL, top, top+.061*s*broad, .074, .054, 8, METAL)


def bat_wings(m, elite):
    for s in SIDES:
        root = v(.088, .575, .135*s)
        elbow = v(-.073, 1.006, .279*s)
        tip = v(.014, 1.323, .422*s)
        wing = m.bone('Wing', 0, root, s)
        fore = m.bone('Forewing', wing, elbow, s)
        fan = m.bone('Fan', fore, tip, s)
        if m.detail:
            wild.bat_wing(m, wing, fore, fan, root, elbow, tip, s, elite)
            continue
        m.tube(wing, INK, root, elbow, .067, .055, 8, tip=fore)
        m.tube(fore, INK, elbow, tip, .056, .033, 8, tip=fan)
        curve(m, fan, '64514d', [tip, tip+v(.044, .014), tip+v(.084, -.009),
              tip+v(.099, -.061)], [.033, .027, .018, .001], 6, 8, BONE)
        fingers = [v(-.447, 1.279, .649*s), v(-.644, 1.061, .784*s),
                   v(-.586, .885, .644*s), v(-.397, .674, .467*s), v(-.166, .572, .301*s), root]
        web = '472530' if elite else '493439'
        for i, point in enumerate(fingers):
            end = wing if i == len(fingers)-1 else fan
            m.tube(fan, '362328', tip, point, .022, .005, 5, tip=end)
            if i:
                a = fingers[i-1]
                middle = .442*a+.442*point+.116*tip
                # A shallow crease in each scallop catches light on both sides.
                for side in SIDES:
                    ridge = .5*(tip+middle)+v(.012, .023, .017*s*side)
                    start = m.point(fan, tip, INK, 9)
                    m.point(fan, a, PLATE, 9)
                    m.point(blend(fan, end, .45), middle, web, 9)
                    m.point(end, point, INK, 9)
                    m.point(blend(fan, end, .24), ridge, web, 9)
                    for j in range(4):
                        k = (j+1) % 4
                        u, w = (j, k) if s*side > 0 else (k, j)
                        m.tris.append((start+u, start+w, start+4))


def scorpion(m, elite):
    root, arc = v(-.334, .503), v(-.62, .938)
    tail = m.bone('Tail', 0, root)
    if elite:
        points = [root, v(-.572, .614), v(-.669, .759), arc, v(-.568, 1.128),
                  v(-.477, 1.314), v(-.285, 1.469), v(-.086, 1.451)]
    else:
        points = [root, v(-.495, .457), v(-.658, .488), v(-.738, .627),
                  v(-.752, .768), v(-.689, .853), v(-.563, .887), v(-.474, .856)]
    sting = m.bone('Sting', tail, points[3])
    barb = m.bone('Barb', sting, points[-1])
    venom = '53262a' if elite else '553338'
    for i, (a, b) in enumerate(zip(points, points[1:])):
        bone = tail if i < 3 else sting
        r = (.084 if elite else .066)-.003*i
        if m.detail:
            wild.sting_plate(m, bone, a, b, r, venom)
            continue
        m.loft(bone, venom, [(a, r*.79, r*.76, INK), (a+.165*(b-a), r, r),
                             (a+.72*(b-a), r*1.18, r*1.14), (b, r*.94, r*.94, '37262c')],
               8, 8, b-a, Z)
        for s in SIDES:
            m.vane(bone, a+.56*r*s*Z, b+1.23*r*s*Z, r*.42, s*Z, INK, BLOOD, METAL, .34)
    tip = points[-1]
    scale = 1.37 if elite else 1
    m.oval(barb, venom, tip, (.087*scale, .074*scale, .068*scale), 9)
    curve(m, barb, INK, [tip, tip+v(.124, -.068)*scale, tip+v(.155, -.156)*scale,
                         tip+v(.121, -.222)*scale], [.076*scale, .054*scale, .029*scale, .002],
          8, METAL, STEEL)
    if elite:
        for s in SIDES:
            m.spike(barb, BLOOD, tip+v(.167, -.128), tip+v(.143, -.03, .09*s), .032)


def jungle_hide(m, elite, fur, mane, bib):
    # Stripe colour is part of the continuous hide. Offset each band down
    # the side of the ribs and break it up above the cream underside.
    cross = [(-.464,.417,.047,.049),(-.406,.439,.132,.136),
             (-.323,.457,.172,.158),(-.226,.46,.146,.119),
             (-.133,.463,.121,.113),(-.047,.451,.133,.125),
             (.043,.44,.177,.169),(.129,.481,.204,.186),
             (.212,.51,.216,.188),(.295,.534,.183,.141),(.35,.541,.102,.107)]
    if m.detail:
        fittings.striped_hide(m,cross,fur,mane,bib,elite)
    start = len(m.xyz)
    n = 16
    for k in range(len(cross)-1):
        x,y,h,w = cross[k]
        nx,ny,nh,nw = cross[k+1]
        for offset in (0, .35, .59, .7):
            for i in range(n):
                angle = i*tau/n
                up, side = cos(angle), sin(angle)
                wave = .112*sin(4*angle+1.26*k)+.058*cos(angle+2.7*k)
                t = offset + wave*(1 if k else .06)
                light = offset in (.35,.59)
                colour = ('98a44a' if elite else 'b2a34e') if light else fur
                if up < -.62:
                    colour = bib
                elif not light and up > -.34+.26*sin(k*1.6):
                    colour = mane
                p = v(x+t*(nx-x), y+t*(ny-y)+(h+t*(nh-h))*up,
                      (w+t*(nw-w))*side)
                m.point(0,p,colour,FUR)
            if len(m.xyz)>start+n:
                m.join(len(m.xyz)-2*n,n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])


def jungle_foreleg(m, s, root, elbow, ankle, arm, fore, fur, mane, bib):
    # The long wrist is almost horizontal when the cat crouches. Transition
    # through the elbow with the two skin weights available to a guard.
    start = len(m.xyz)
    m.loft(arm, fur, [(ankle-.026*Y,.049,.043,bib,fore),
                       (ankle+.025*Y,.054,.047,fur,fore),
                       (.76*ankle+.24*elbow,.063,.051,mane,fore),
                       (.68*ankle+.32*elbow,.065,.052,fur,fore),
                       (.44*ankle+.56*elbow,.077,.059,fur,fore),
                       (.3*ankle+.7*elbow,.085,.067,mane,fore),
                       (.21*ankle+.79*elbow,.082,.064,fur,fore),
                       (elbow,.078,.067,fur,blend(arm,fore,.5)),
                       (.79*elbow+.21*root,.086,.073),
                       (.54*elbow+.46*root,.099,.085,mane),
                       (.39*elbow+.61*root,.103,.087),
                       (root,.127,.097),(root+.047*Y,.123,.082,mane),
                       (root+.083*Y,.107,.079),(root+.146*Y,.059,.039)], 10, FUR)
    for i in range(start,len(m.xyz)):
        ring, sector = divmod(i-start,10)
        if 2 <= ring <= 12:
            m.xyz[i] += .017*cos(.62*sector+.23*ring)*Y
    m.vane(arm, root+.089*Z*s, elbow+.059*Z*s, .03, Z*s, fur, mane, FUR, .53)


def cat(m, elite):
    jungle = m.name.startswith('jungle')
    if jungle:
        fur, mane, bib = ('56672e', '19201d', 'b9a67c') if elite else ('878235', '342b1e', 'ceb688')
        jungle_hide(m, elite, fur, mane, bib)
    else:
        fur, mane, bib = ('62292e', '381d25', 'b79a83') if elite else ('79402b', '4d271b', 'bd9877')
        barrel(m, fur, [(-.432, .451, .093, .083), (-.324, .436, .182, .175), (-.154, .46, .141, .135),
                         (.036, .458, .195, .191), (.183, .491, .227, .204), (.315, .531, .159, .143)])
    neck = m.bone('Bite', 0, v(.164, .548))
    p = v(.521, .547) if jungle else v(.454, .819)
    m.loft(neck, fur, [(v(.151, .478), .187, .17), (.49*v(.176, .511)+.51*p,
           .213 if jungle else .237, .184), (p-.061*X, .148, .162)], 13, FUR, p-v(.161, .485), Y)
    head = m.bone('Skull', neck, p-.069*X)
    jaw = m.bone('Jaw', head, p+v(.058, -.077))
    if jungle:
        p = p+v(.014,-.037)
        m.loft(head,fur,[(p-.175*X,.133,.141),(p-.111*X,.158,.173,mane),
                         (p-.069*X,.172,.182),(p-.018*X,.158,.177),
                         (p+.004*X,.149,.16,mane),(p+.035*X,.143,.152),
                         (p+v(.084,-.012),.112,.125),(p+v(.131,-.023),.082,.095),
                         (p+v(.173,-.042),.073,.089),(p+v(.216,-.062),.056,.064,bib)],
               13,FUR,X,Y)
    else:
        m.loft(head, fur, [(p-.161*X, .121, .128), (p-.061*X, .171, .183),
                            (p+.064*X, .147, .162), (p+v(.143, -.014), .079, .099),
                            (p+v(.221, -.059), .058, .07, bib)], 11, FUR, X, Y)
    if m.detail:
        wild.cat_face(m, head, jaw, neck, p, fur, mane, bib, jungle, elite)
    m.tube(jaw, MOUTH, p+v(.011, -.08), p+v(.194, -.149), .093, .046, 8)
    m.oval(jaw, bib, p+v(.137, -.164), (.098, .051, .093), 8, FUR)
    if not m.detail:
        m.oval(head, INK, p+v(.221, -.029), (.047, .039, .069), 7)
    for s in SIDES:
        ear = p+v(-.063, .086 if jungle else .121, s*.116)
        m.loft(head, mane, [(ear-.051*Y, .051, .067), (ear+.028*Y, .055, .058, fur),
                     (ear+v(-.023, .11, .047*s), .01, .019, mane)], 8, FUR)
        m.oval(head, bib, ear+.038*X, (.025, .062, .038), 6, FUR)
        eye = p+v(.111, .032, s*.1)
        if jungle:
            for i in range(4):
                a = p+v(.127-.012*i, .002-.017*i, .099*s)
                sweep = a+v(-.115,.021-.015*i,.081*s)
                m.vane(head,a,sweep,.018,Z*s,mane,mane,FUR,1.14)
            m.vane(head,p+v(.202,-.056,.027*s),p+v(.024,.121,.081*s),
                   .013,Z*s,mane,mane,FUR,.78)
        if not m.detail:
            m.oval(head, INK, eye, (.041, .023, .029), 7)
            m.oval(head, 'ffcb47' if jungle else 'd89b55', eye+v(.019, .001, s*.016),
                   (.022, .017, .017) if jungle else (.018, .011, .015), 7,
                   LIGHT if jungle and elite else CLOTH)
            m.oval(head, INK, eye+v(.031, .001, .023*s), (.006, .015, .006), 5)
            m.tube(head, mane, eye+v(.031, .008, -.047*s), eye+v(-.08, .069, .044*s), .015, .033, 7, FUR)
        if not m.detail:
            m.oval(head, bib, p+v(.156, -.066, .067*s), (.089, .071, .067), 7, FUR)
            for i in range(5):
                a = p+v(.19-.009*i, -.062-.009*i, .116*s)
                m.spike(head, LINEN, a, a+v(.091-.019*i, -.044-.016*i, .132*s), .004, FUR, 4)
                m.vane(head, p+v(.11-.021*i, .089+.009*i, .054*s), p+v(.094-.027*i, .057, .157*s),
                       .016, s*Z, mane, fur, FUR, .78)
            for i in range(8):
                a = p+v(.177-.011*i, -.143, .075*s)
                m.vane(jaw, a, a+v(-.049, -.103+.022*sin(i), -.017*s), .019, s*Z+X, bib, fur, FUR, .57)
        fang = p+v(.189, -.088, .093*s)
        curve(m, head, IVORY, [fang, fang+v(.016, -.087), fang+v(-.031, -.189 if jungle else -.102)],
              [.027, .017, .002])
        for i in range(3):
            tooth = p+v(.076+.029*i, -.088, .092*s)
            m.spike(head, IVORY, tooth, tooth-.051*Y, .018)
        for i in range(6):
            a = p+v(.011-.016*i, .082-.046*i, .131*s)
            m.vane(head, a, a+v(-.177, .031-.032*i, .051*s), .051, s*Z, bib if jungle else fur, mane, FUR, .32)
        lion_leg(m, s, fur)
        if m.detail:
            wild.hind_leg(m, s, fur, mane, bib, jungle)
        for i in range(8):
            a = v(.262-.033*i, .372+.018*i, s*.131)
            m.vane(neck, a, a+v(-.061, -.114-.025*sin(i), .047*s), .038,
                   s*Z, bib if jungle else mane, fur, FUR, .8)
        root = v(.203, .516, s*.155)
        elbow = v(.106+.051*s, .306, s*.175)
        ankle = v((.366 if jungle else .251)+.103*s, .076, s*.175)
        arm = m.bone('Foreleg', 0, root, s)
        fore = m.bone('Hock', arm, elbow, s, 'front')
        paw = m.bone('Toe', fore, ankle, s)
        if m.detail:
            wild.front_leg(m, s, arm, fore, paw, root, elbow, ankle, fur, mane, bib, jungle)
        if jungle:
            jungle_foreleg(m, s, root, elbow, ankle, arm, fore, fur, mane, bib)
        else:
            m.oval(arm, fur, root, (.122, .16, .104), 9, FUR)
            m.tube(arm, fur, root, elbow, .093, .068, 8, FUR)
            curve(m, fore, fur, [elbow, .5*(elbow+ankle)+.029*X, ankle], [.073, .058, .048], 8, FUR)
        m.oval(paw, bib, ankle+v(.035, -.021), (.086, .065, .064), 7, FUR)
        for i in range(-1, 2):
            toe = ankle+v(.103-.017*abs(i), -.038, .044*i)
            m.oval(paw, fur, toe, (.056, .046, .029), 6, FUR)
            m.spike(paw, BONE, toe+.019*X, toe+v(.079, -.026), .018)
        if jungle:
            m.vane(arm,root+.095*Z*s,elbow+.065*Z*s,.013,Z*s,VIOLET,PLATE,TEAM,.42)
            continue
        m.vane(arm, root+.098*Z*s, elbow+.075*Z*s, .019, Z*s, VIOLET, PLATE, TEAM, .57)
        m.loft(arm, fur, [(elbow, .067, .066), (.58*elbow+.42*root+.03*X, .092, .081),
                           (root+.024*Y, .1, .087)], 9, FUR, root-elbow, Z)
        for i in range(5):
            a = (.16*i+.13)*root+(.87-.16*i)*elbow
            m.vane(arm, a+v(-.061, .044, .046*s), a+v(-.133, -.061, .049*s),
                   .036, Z*s, mane if jungle else fur, mane, FUR, .5)
    if jungle:
        tail = m.bone('Tail', 0, v(-.332, .481))
        points = [v(-.327,.48),v(-.468,.492),v(-.566,.545),v(-.627,.618),v(-.642,.712),
                  v(-.629,.791),v(-.586,.871),v(-.498,.922),v(-.395,.941),v(-.302,.932),
                  v(-.231,.884),v(-.189,.814)]
        radii = [.053,.042,.037,.036,.035,.034,.033,.031,.029,.026,.023,.014]
        if m.detail:
            fittings.tail_tufts(m,tail,points,radii,fur,mane)
        curve(m,tail,fur,points,radii,10,FUR,mane)
        for i in range(1,len(points)-1):
            a, b = points[i:i+2]
            m.tube(tail,mane,a,.64*a+.36*b,radii[i]+.002,radii[i]+.001,8,FUR)
        for i in range(-2,3):
            m.vane(tail, points[-1]+v(-.053, .059), points[-1]+v(.038, -.053, .016*i),
                   .021, Z, fur, mane, FUR, .76)
        for s in SIDES:
            if elite:
                for i in range(3):
                    a = v(-.229+.091*i,.583+.012*i,.051*s)
                    m.vane(0,a,a+v(-.121,.064,.029*s),.026,s*Z,fur,mane,FUR,.52)
            else:
                # Ragged dried vines trail behind the hips of the unarmoured cat.
                for i in range(4):
                    a = v(-.21+.047*i,.579,.018*s)
                    curve(m,0,'92733a',[a,a+v(-.141,-.023,.102*s),
                          a+v(-.172,-.116,.165*s),a+v(-.182,-.233,.194*s),
                          a+v(-.181,-.286-.054*sin(i*2),.221*s)],
                          [.015,.013,.012,.008,.001],5,FUR,'cfab60')
        for i in range(-3, 4):
            a = p+v(-.023, .12, i*.039)
            m.vane(head, a, a+v(-.199, .061+.014*cos(i), i*.024), .027, Y, mane, fur, FUR, .59)
    else:
        # A continuous mane lies beneath the locks. The longer strands wrap
        # under the jaw and drape down the throat to the brisket.
        m.loft(neck, mane, [(p+v(-.126, -.471), .071, .109),
                            (p+v(-.122, -.361), .168, .18),
                            (p+v(-.13, -.169), .227, .243),
                            (p+v(-.116, -.014), .206, .249),
                            (p+v(-.136, .121), .168, .203, fur),
                            (p+v(-.128, .193), .109, .114, fur)], 13, FUR, folds=.07)
        if not m.detail:
            for i in range(15):
                a = p+v(.044, -.104, .024*(i-7))
                b = a+v(-.102, -.417+.014*abs(i-7)+.043*sin(i*1.81), .004*(i-7))
                m.vane(neck, a, b, .043, X, mane, fur, FUR, .97)
            for i in range(20):
                angle = tau*i/20
                d = v(0, cos(angle), sin(angle))
                a = p-.041*X
                b = a+v(-.193, -.057+.029*sin(i*2.7)) + (.252+.027*sin(i))*d
                m.vane(neck, a+.117*d, b, .058, d, fur, mane, FUR, .49)
                m.vane(neck, a+.162*d, a+v(-.249, -.199+.037*cos(i*1.7))+.248*d, .067,
                       d, mane, fur, FUR, .72)
                m.vane(neck, a-.101*X+.178*d, a+v(-.361, -.201)+(.194+.02*sin(i))*d,
                       .05, d, fur, mane, FUR, .74)
        bat_wings(m, elite)
        scorpion(m, elite)


def eye(m, elite):
    # The crown, jaw and pupil track a common aiming pivot. Outer stalks fan
    # apart as the central eye fires and the hanging limbs carry the stride.
    p = v(0, .799)
    plate = '45384c' if elite else '766977'
    neck = m.bone('Neck', 0, p-.168*Y)
    skull = m.bone('Skull', neck, p)
    head = m.bone('Gaze', skull, p)
    if m.detail:
        abyss.carapace(m, head, p, plate, elite)
        fittings.shell(m,head,p,elite)
    m.loft(head, '563d54', [(p-.321*Y, .149, .194), (p-.252*Y, .249, .273),
                         (p-.128*Y, .308, .324), (p+.036*Y, .338, .357),
                         (p+.194*Y, .278, .319), (p+.303*Y, .192, .222, plate),
                         (p+.341*Y, .11, .126, plate)], 19, 10)
    # Interlocking carapace plates sweep down on either side of the eye.
    for i in range(11):
        d = v(cos(tau*i/11), 0, sin(tau*i/11))
        a = p+.308*Y+.108*d
        b = p+(.037+.121*max(d[0],0))*Y+.356*d
        across = np.cross(d, Y)
        m.loft(head, plate, [(a, .079, .021), (.54*a+.46*b+.051*d, .135, .031),
                             (b+.054*Y, .102, .028), (b+.024*across, .008, .005, EDGE)],
               5, 13, b-a, across)
        if d[0] < .6:
            m.vane(head, a+.016*d-.111*Y, b+.047*d-.168*Y-.092*across, .145, d, plate, EDGE, 13, .61)
            m.vane(head, a+.013*d-.184*Y, b+.022*d-.267*Y-.116*across, .142, d, PLATE, SLATE, METAL, .53)
        if elite:
            m.vane(head, a+.032*d, b+.025*d, .013, d, VIOLET, IRIS, LIGHT, .58)
    if not m.detail:
        # The pupil is tall and vertical. Each exposed layer is sunk into its socket.
        for offset, colour, radii, finish in [(.269, INK, (.094, .171, .211), 10),
                                             (.327, '63277c', (.059, .136, .164), 10),
                                             (.358, 'b142dd', (.044, .116, .101), LIGHT),
                                             (.396, INK, (.015, .101, .021), CLOTH)]:
            m.oval(head, colour, p+v(offset, .045), radii, 12, finish)
        for i in range(14):
            d = v(0, .104*cos(tau*i/14), .093*sin(tau*i/14))
            a = p+v(.403, .045)
            m.vane(head, a+.27*d, a-.025*X+d, .009, X, PALE, VIOLET, LIGHT, .3)
        m.oval(head, PALE, p+v(.404, .097, .035), (.018, .029, .021), 6, LIGHT)
    muzzle(m, head, p+v(.413, .045))
    jaw = m.bone('Jaw', head, p+v(.1, -.188))
    if m.detail:
        abyss.maw(m, head, jaw, p, elite)
    m.oval(head, '20101f', p+v(.233, -.19), (.114, .076, .249), 13)
    m.oval(jaw, '55384b', p+v(.176, -.261), (.161, .077, .241), 13)
    for s in SIDES:
        for i in range(3):
            a = p+v(.351-.006*i, -.061-.021*i)
            curve(m, head, '683d5c', [a, a+v(-.021, -.003, .095*s), a+v(-.073, .021, .185*s),
                  a+v(-.166, .089, .285*s)], [.013, .018, .014, .012], 7, 10, '36243b')
        curve(m, head, plate, [p+v(.348, .18), p+v(.331, .183, .121*s),
                               p+v(.256, .129, .247*s), p+v(.106, .025, .334*s)],
              [.034, .047, .039, .017], 8, METAL, EDGE)
        if not m.detail:
            for i in range(9):
                a = p+v(.349-.0015*i*i, -.132-.0007*i*i, s*(.014+.025*i))
                m.spike(head, BONE, a, a+v(-.006, -.047-.017*(i % 3 == 0)-.009*elite), .011, CLOTH)
                b = a+v(-.004, -.086+.00054*i*i, -.011*s)
                m.spike(jaw, BONE, b, b+v(.004, .028+.009*sin(2*i)), .009, CLOTH)
        if elite:
            for i in range(3):
                a = p+v(.326-.027*i, .224, s*(.063+.081*i))
                m.spike(head, SLATE, a, a+v(-.029, .104+.044*i, .061*s), .039)
    count = 8 if elite else 5
    for i in range(count):
        theta = tau*i/count
        d = v(cos(theta), 0, sin(theta))
        a = p+.213*Y+.194*d
        b = a+d*(.246 if elite else .158)+Y*(.209+.063*sin(3*theta)+.031*elite)
        stalk = m.bone('Pulse', head, a, 1 if d[2] >= 0 else -1, str(i))
        if m.detail:
            abyss.stalk(m, stalk, a, b, d, plate, elite)
        curve(m, stalk, '442e43', [a, .77*a+.23*b-.035*d, .5*(a+b)+.059*Y-.063*d,
              b-.106*d-.008*Y, b-.052*d+.019*Y, b],
              [.047, .033, .026, .021, .021, .023], 6, 8, '69475b')
        if not m.detail:
            m.oval(stalk, plate, b, (.058, .042, .054), 7, 13)
            m.vane(stalk, b-.063*X+.01*Y, b+.076*X+.031*Y, .067, Y, SLATE, PLATE, METAL, .43)
            m.oval(stalk, IRIS, b+.044*X, (.024, .023, .029), 6, LIGHT)
            m.oval(stalk, INK, b+.066*X, (.006, .021, .007), 5)
    count = 16 if elite else 11
    for i in range(count):
        d = v(cos(tau*i/count), 0, sin(tau*i/count))
        a = p+.177*d-.241*Y
        b = a+v(-.112, -.239)+(.076+.046*sin(i))*d
        c = b+v(-.094+.152*sin(i), -.232+.07*cos(i), .082*cos(i))
        c[1] = max(.055, c[1])
        tendril = m.bone('Thigh', head, a, 1 if i % 2 else -1, str(i))
        c += .074*d
        points = [a, .65*a+.35*b+.051*d, .3*a+.7*b+.049*d, b,
                  .65*b+.35*c-.048*d, .3*b+.7*c-.031*d, c, c+v(.036, -.042)+.051*d]
        if m.detail:
            abyss.tendril(m, tendril, points, d, elite, i)
        curve(m, tendril, '463044', points, [.073, .059, .041, .031, .025, .016, .009, .001],
              6, TEAM if i == count//2 else 10, '745572')


def horror(m, elite):
    chest = m.bone('Spine', 0, v(-.033, .529))
    m.loft(chest, INK, [(v(-.038, .396), .092, .137, INK, 0), (v(-.021, .565), .081, .112, PLATE),
                        (v(-.062, .737), .077, .09), (v(-.077, .906), .116, .166, PLATE),
                        (v(-.061, 1.037), .144, .227, SLATE), (v(-.057, 1.111), .106, .131)], 12, 10)
    m.loft(chest, PLATE, [(v(-.049, 1.032), .088, .112), (v(.039, 1.101), .067, .055),
                          (v(.095, 1.187), .069, .059, SLATE)], 9, 10, X+Y, Z)
    p = v(.129, 1.189)
    head = m.bone('Skull', chest, p-.086*X)
    if m.detail:
        abyss.torso(m, chest, head, p, elite)
        fittings.spectral_veil(m,chest,elite)
    if not m.detail:
        # A seamless reflective mask with a swept crown and tapered chin.
        m.loft(head, '63718b', [(p+v(.093, -.127), .007, .01, PLATE),
                  (p+v(.056, -.096), .051, .059, SLATE),
                  (p+v(.029, -.05), .083, .071, '424157'), (p, .112, .085),
                  (p+v(-.009, .043), .106, .083, '8b94ae'),
                  (p+v(-.026, .075), .084, .073, 'a5afc7'),
                  (p+v(-.039, .097), .053, .051, SLATE),
                  (p+v(-.048, .105), .023, .022, PLATE)], 16, METAL)
    for i in range(-4, 5):
        a = v(-.211+.006*abs(i), 1.016, .043*i)
        b = a+v(.081, -.491+.063*abs(i), -.021*i)
        m.vane(chest, a, b, .046, -X, SLATE, INK, 10, .47)
    count = 16 if elite else 11
    for i in range(count):
        d = v(0, cos(tau*i/count), sin(tau*i/count))
        a = p-.059*X+.083*d
        plume = m.bone('Plume', head, a, label=str(i))
        run = (.591 if elite else .507)+.089*sin(2.3*i)
        path = []
        for j in range(11):
            t = j/10
            fall = (.159+.141*sin(i))*t
            wave = .031*(sin(10*t+.8*i)-sin(.8*i))
            path.append(a+v(-run*t, wave-fall)+t*.116*d)
        curve(m, plume, '393544', path, [.023, .021, .02, .018, .017, .015, .014, .012, .009, .006, .001],
              4, FUR, SLATE)
        if m.detail:
            abyss.smoke(m,plume,path,.022,i,5 if elite else 7)
    m.oval(chest, VIOLET, v(.091, .964), (.043, .081, .031), 9, LIGHT)
    m.vane(chest, v(.139, .874), v(.139, 1.051), .027 if elite else .015, X, IRIS, PALE, LIGHT)
    for s in SIDES:
        side = s*Z
        for i in range(5):
            a = v(.104, .967)
            b = a+v(-.033, .027*i-.049, .072*s)
            m.vane(chest, a, b, .007, X, IRIS, VIOLET, LIGHT, .55)
        curve(m, chest, SLATE, [v(.111, .983), v(.089, 1.078, .067*s),
              v(.104, 1.145, .047*s)], [.027, .014, .011], 7, 10)
        for i in range(6):
            a = v(.016+.018*i, .713+.05*i)
            b = v(-.093, .776+.053*i, s*(.106+.022*i))
            curve(m, chest, '666479', [a, .58*a+.42*b+v(.057, -.019), .24*a+.76*b+.039*X,
                  b, b-.064*X], [.011, .021, .022, .017, .007], 6, METAL if elite else 10)
            m.vane(chest, a+.015*Y, b+.015*Y, .006, X+s*Z, VIOLET, PLATE, LIGHT, .64)
            if elite:
                m.vane(chest, a, b+v(-.113, .106, .052*s), .059, X+side, INK, PLATE, METAL, .83)
        root = v(-.058, 1.008, s*.226)
        elbow = v(-.085, .722, s*.329)
        wrist = v(.016, .434, s*.424)
        arm = m.bone('UpperArm', chest, root, s)
        fore = m.bone('Elbow', arm, elbow, s)
        hand = m.bone('Sword', fore, wrist, s)
        if m.detail:
            abyss.arm(m, arm, fore, hand, root, elbow, wrist, s, elite)
            fittings.mantle(m,arm,root,s,elite)
        m.loft(arm, PLATE, [(root+.061*Y, .026, .029), (root, .078, .073, SLATE),
                            (.52*root+.48*elbow, .055, .058), (elbow, .041, .037)], 8, 10, -Y, X)
        m.tube(fore, INK, elbow, wrist, .056, .035, 8)
        m.vane(arm, root-.079*X, elbow-.051*X, .04, -X, VIOLET, INK, TEAM, .41)
        for i in range(3):
            a = root+v(.049-.043*i, .048, .061*s)
            b = elbow+v(.051-.051*i, -.023, .037*s)
            c = wrist+v(.043-.039*i, -.038, .046*s)
            curve(m, arm, SLATE, [a, .47*a+.53*b+.042*side, b],
                  [.026, .034, .019], 6, 10, PLATE)
            curve(m, fore, PLATE, [b, .69*b+.31*c+.056*side, c],
                  [.029, .035, .012], 6, 13 if elite else 10, SLATE)
            m.vane(fore, b+.061*side, c+.013*side, .009, side, VIOLET, IRIS, LIGHT, .72)
            if elite:
                m.vane(fore, b, b+v(-.149, .133-.127*i, .088*s), .057, side, SLATE, INK, 13, .86)
        for i in range(5):
            a = root+v(.05-.022*i, .051, .066*s)
            b = a+v(-.083-.021*i, .154-.061*i, .066*s)
            m.vane(arm, a, b, .051 if elite else .013, side, SLATE, INK, METAL, .76)
        if elite:
            # The long outside cutting edge returns beneath the wrist.
            d = direction(-.91)
            u = np.cross(Z, d)
            end = wrist+.294*d-.214*u
            m.loft(hand, INK, [(wrist-.093*d, .069, .054), (wrist+.065*d, .086, .048, SLATE),
                    (wrist+.168*d-.019*u, .064, .039), (wrist+.248*d-.066*u, .041, .026),
                    (wrist+.289*d-.138*u, .022, .014), (end, .003, .002, IRIS)], 8, 13, d, u)
            curve(m, hand, VIOLET, [wrist+.079*u, wrist+.066*d+.085*u, wrist+.174*d+.042*u,
                  wrist+.259*d-.027*u, wrist+.306*d-.117*u, end],
                  [.005, .012, .011, .008, .005, .001], 5, LIGHT, IRIS)
        elif not m.detail:
            m.oval(hand, INK, wrist, (.098, .119, .061), 8)
            for i in range(4):
                a = wrist+v(.061-.028*i, -.043, .031*(i-2))
                curve(m, hand, INK, [a, a+v(.114-.019*i, -.093), a+v(.127-.023*i, -.203),
                                     a+v(.073-.018*i, -.259)], [.029, .024, .017, .001], 6, end=SLATE)
        hip = v(-.041, .474, s*.099)
        knee = v(.071+.091*s, .307, .139*s)
        foot = v(-.074+.15*s, .061, .165*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        if m.detail:
            abyss.leg(m, thigh, shin, hip, knee, foot, s, elite)
        m.tube(thigh, INK, hip, knee, .072, .042, 8)
        m.tube(shin, INK, knee, foot, .049, .029, 8)
        m.loft(shin, SLATE, [(foot+v(.033, -.059), .076, .052),
               (foot+v(.016, -.026), .067, .055), (foot+.016*Y, .046, .04, PLATE)], 8, 10)
        for i in range(-2, 3):
            toe = foot+v(.172-.017*abs(i), -.057, i*.031)
            m.tube(shin, PLATE, foot+v(.063, -.039, .017*i), toe+.006*Y, .019, .009, 6, 10)
            m.spike(shin, SLATE, toe+.008*Y, toe+.043*X, .011, METAL)
        for i in range(5):
            a = hip+v(.021*i-.08, -.014*i, s*.066)
            curve(m, thigh, '332f3b', [a, a+v(-.062, -.055, s*.042), a+v(-.061-.014*i, -.133),
                  a+v(-.091-.021*i, -.189, -.026*s), a+v(-.166-.023*i, -.236, .065*sin(i)),
                  a+v(-.212-.021*i, -.301+.038*cos(i), .088*sin(i)),
                  a+v(-.184-.019*i, -.374+.041*cos(i), .048*sin(i))],
                  [.032, .026, .021, .018, .014, .008, .001], 4, 10, SLATE)
            t = i*.16
            start = (1-t)*knee+t*foot+.044*side
            curve(m, shin, PLATE, [start, start+v(-.079, .014, .038*s),
                  start+v(-.122, -.044, .066*s), start+v(-.183, -.031, .071*s)],
                  [.018, .013, .009, .001], 4, 10, SLATE)


PAIRS = (
    (reptile, 1.23, 'troglodyte', 'deep-troglodyte'),
    (scout, 1.5, 'scout', 'stalker'),
    (medusa, 1.57, 'medusa', 'putrid-medusa'),
    (minotaur, 2.26, 'minotaur', 'minotaur-guard'),
    (raider, 2.14, 'dark-raider', 'grim-raider'),
    (witch, 1.54, 'shadow-mistress', 'shadow-matriarch'),
    (cat, 2.15, 'manticore', 'scorpicore'),
    (eye, 1.98, 'spectator', 'beholder'),
    (horror, 2.61, 'shadow-horror', 'shadow-reaper'),
    (cat, 1.68, 'jungle-horror', 'jungle-terror'),
)


def model(name, detail=False):
    for build, metres, base, upgrade in PAIRS:
        if name in (base, upgrade):
            m = Skin(name, metres, detail)
            build(m, name == upgrade)
            if build == minotaur:
                # The long hocks of the painted bull support a high, broad chest.
                # Move every rest pivot with the hide, including the axe grip.
                def rise(p):
                    return p+.172*np.clip((p[1]-.1)/.41, 0, 1)*Y
                m.xyz = [rise(p) for p in m.xyz]
                m.joints = [m.joints[0]] + [(kind, parent, rise(p)) for kind, parent, p in m.joints[1:]]
            if detail:
                from roster.dungeon_anatomy import proportions
                m.round_lofts()
                proportions(m, build.__name__)
                if build in (cat,minotaur,reptile,raider):
                    from roster.dungeon_hide import patches
                    patches(m, build.__name__)
            return m
    raise KeyError(name)
