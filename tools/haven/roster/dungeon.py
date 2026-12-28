"""Combat skins of the lightless deep and the two reed-stalking jungle cats."""
from math import cos, sin, tau

import numpy as np

from roster.sylvan_heads import features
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
    # Keep the woodland faces' cheek planes and narrow eyelids. Cool the
    # undertone and pull the hairline back from the temples of the dark court.
    first = len(m.xyz)
    features(m, head, p, not mask, False, False, False, False)
    for i in range(first, len(m.xyz)):
        m.xyz[i] = p+1.26*(m.xyz[i]-p)
        if not elf and abs(m.xyz[i][2]-p[2]) > .067:
            span = m.xyz[i][2]-p[2]
            m.xyz[i][2] = p[2]+.16*span+.84*np.sign(span)*.067
        m.colours[i] *= [.88, 1.15, 1.64] if elf else [1, 1.06, .83]
    if hood:
        m.loft(head, INK, [(p+v(-.057, -.139), .083, .138, PLATE),
                           (p+v(-.041, .018), .107, .119),
                           (p+v(-.009, .069), .127, .092),
                           (p+v(-.021, .115), .049, .046, SLATE)], 12)
        for s in SIDES:
            curve(m, head, SLATE, [p+v(.105, .064), p+v(.077, .038, .064*s),
                  p+v(.052, -.012, .091*s), p+v(.07, -.096, .112*s),
                  p+v(-.08, -.153, .173*s)], [.018, .022, .021, .028, .009], 7, end=INK)
            m.vane(head, p+v(.06, .032, .086*s), p+v(-.048, -.126, .12*s),
                   .049, Z*s, PLATE, INK, bend=.69)
    else:
        m.loft(head, PLATE if helm else PALE if elf else flesh,
               [(p+v(-.047, -.075), .048, .057), (p+v(-.022, .004), .067, .076),
                (p+v(-.012, .043), .091, .079), (p+v(-.021, .081), .067, .061),
                (p+v(-.031, .092), .036, .037)], 10, METAL if helm else FUR)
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
    # A flared, fluted hem with a different lining on the inside. Wind lifts
    # the outer edges of the silk, leaving the central folds in shadow.
    n = 24
    start = len(m.xyz)
    for k, t in enumerate((0, .14, .55, 1)):
        for i in range(n):
            angle = tau*i/n
            side = -sin(angle)
            outer = cos(angle) < 0
            x = (.033+.017*t)*cos(angle)+.058*side*side+.026*(i % 2)*(1-t)
            y = (1-t)**2*(.078*side*side-.06*(i % 2))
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
        m.tube(thigh, PLATE, hip, knee, .084, .054, 7)
        m.loft(shin, INK, [(ankle-.03*Y, .046, .044), (.38*ankle+.62*knee, .067, .055),
                           (knee, .06, .053), (knee+.031*Y, .065, .065, EDGE)], 7)
        m.vane(shin, knee+.054*X, ankle+.046*X, .041, X, SLATE, INK, METAL)
        m.loft(boot, INK, [(ankle+v(.042, -.077), .119, .061),
                           (ankle+v(.052, -.049), .124, .056, PLATE),
                           (ankle, .061, .044)], 7)
        if witch:
            m.vane(thigh, hip+v(.063, .053, .049*s), ankle+v(.093, .015, .068*s),
                   .089, X+s*Z, INK, BLOOD, bend=.46)


def court(m, witch, medusa, elite, flesh):
    chest = m.bone('Spine', 0, v(0, .536))
    m.loft(chest, PLATE, [(v(0, .445), .098, .137, INK, 0), (v(0, .53), .111, .155, PLATE, 0),
                         (v(0, .666), .088, .102), (v(.011, .815), .127, .156),
                         (v(0, .893), .105, .178, SLATE), (v(0, .95), .071, .086, EDGE)], 10, METAL)
    m.loft(0, '73364c' if medusa else PLATE, [(v(0, .506), .119, .163),
               (v(0, .555), .117, .147, SLATE), (v(0, .589), .11, .13)], 12, 7)
    m.vane(0, v(-.103, .571), v(-.145, .353), .045, -X, VIOLET, INK, TEAM)
    for s in SIDES:
        m.vane(0, v(.126, .538), v(-.054, .608, .158*s), .026, X+s*Z, EDGE, PLATE, METAL, .99)
    m.oval(0, VIOLET, v(.152, .558), (.019, .025, .02), 6, LIGHT)
    m.tube(0, EDGE, v(.126, .558), v(.158, .558), .043, .029, 4, METAL)
    m.tube(chest, flesh, v(0, .907), v(.014, 1.028), .054, .045, finish=10)
    for s in SIDES:
        for i in range(3):
            m.vane(chest, v(.117, .61+i*.078), v(.011, .698+i*.079, (.13+i*.016)*s),
                   .034, X+s*Z, EDGE, INK, METAL, .34)
    if not medusa:
        elf_legs(m, witch)
        if not witch or elite:
            cloak(m, chest, v(-.086, .921), v(-.343, .146 if elite else .24),
                  '352f42', BLOOD if witch else PLATE, .258)
        for s in SIDES:
            for i in range(3):
                a = v(.096-.064*i, .535, (.077+.042*i)*s)
                b = a+v(-.066, -.21-.076*sin(i+1), .096*s)
                m.vane(0, a, b, .067, X+s*Z, SLATE, INK, METAL if elite else 7, .39)
            if witch:
                m.vane(0, v(.137, .519, .029*s), v(.146, .085+.043*s, .059*s),
                       .042, X, BLOOD, '411328', bend=.76)
        m.tube(chest, INK, v(0, .916), v(0, .986), .118, .145, 8)
    return chest


def sleeve(m, s, arm, elbow, hand, glove, elite, magic=False, hinge=None):
    root = shoulder(s)
    fore = m.bone(hinge or 'Forearm', arm, elbow, s)
    grip = m.bone('Grip', fore, hand, s) if glove is None else glove
    scaled = 'medusa' in m.name
    base = 'dfabc1' if elite else 'a7aa56'
    m.tube(arm, base if scaled else ELF if magic else INK, root, elbow, .052, .037, 7,
           8 if scaled else 10 if magic else 7, tip=fore)
    if magic:
        m.oval(fore, ELF, elbow, (.047, .054, .041), 7, 10)
        for i in range(3):
            a = elbow+(.26+.21*i)*(hand-elbow)
            m.tube(fore, EDGE, a, a+.032*(hand-elbow), .059-i*.006, n=6, finish=METAL)
    m.tube(fore, base if scaled else SLATE, elbow, hand, .057, .033, 7, 8 if scaled else METAL, grip)
    m.oval(grip, base if scaled else INK, hand, (.046, .044, .044), 6, 8 if scaled else 7)
    m.loft(arm, PLATE, [(root-.051*Y, .089, .087, EDGE), (root+.026*Y, .093, .113),
                        (root+.074*Y, .048, .068, SLATE)], 7, METAL)
    if elite:
        m.spike(arm, EDGE, root+v(-.016, .043, s*.062), root+v(-.139, .154, s*.177), .043)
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
        m.tube(sword, INK, hand-.107*d, guard, .022, n=6)
        m.vane(sword, guard-.096*u, guard+.107*u, .031, Z, EDGE, PALE, METAL)
        tip = guard+(.478 if elite else .409)*d+.109*u
        m.loft(sword, PLATE if elite else STEEL, [(guard, .033, .018), (guard+.184*d-.023*u, .044, .015),
                                               (tip-.133*d-.068*u, .044, .014), (tip, .002, .003, PALE)],
               4, METAL, d, u)
        if elite:
            m.vane(sword, guard+.021*s*Z, tip-.064*d-.047*u+.013*s*Z, .012, Z, PALE, STEEL, METAL)
            m.vane(head, v(.135, 1.041, s*.043), v(.135, .962, .011*s), .027, X, SLATE, INK, METAL)
        for i in range(4):
            a = (.29+.159*i)*hand+(.71-.159*i)*v(-.052, .67, .238*s)
            m.tube(blade if i == 3 else m.joints[blade][1], SLATE, a-.008*Y, a+.009*Y,
                   .058-.004*i, n=6, finish=METAL if elite else 7)
        m.vane(chest, v(.132, .821, .031*s), v(-.096, .953, .245*s),
               .084, X+s*Z, SLATE, INK, bend=.66)
        for i in range(4):
            a = shoulder(s)+v(.079-i*.043, .023, .017*s)
            m.vane(arm, a, a+v(-.069, -.126-.02*i, .092*s), .041,
                   s*Z, PLATE, EDGE if elite else INK, METAL if elite else 7, bend=.56)
    if elite:
        # A pivot on the shoulder sling leaves both swords in the hands.
        bolt_case(m, True, False)
        base = v(-.146, .99, -.193)
        stock = m.bone('Stock', chest, base)
        axis = direction(-.32)
        nose = base+.446*axis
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
    for i in range(-2, 3):
        curve(m, pony, PALE, [tie, tie+v(-.105, .041, i*.022), tie+v(-.146, -.096, i*.026),
                             tie+v(-.203, -.298, i*.034), tie+v(-.271-.019*i, -.54+.043*i, i*.045)], [.021, .03, .028, .024, .002], 6, FUR, STEEL)
        if elite:
            m.vane(head, p+v(.069, .019, .025*i), p+v(-.126, .238-abs(i)*.051, i*.094),
                   .058, X, SLATE, INK, METAL, .62)
    for s in SIDES:
        for i in range(3):
            a = shoulder(s)+v(.038, .029-.032*i, .049*s)
            m.vane(chest, a, a+v(-.158, .099-.058*i, .087*s), .053, Z*s, SLATE, INK, METAL, .59)
        active = elite or s == 1
        arm = m.bone('Cast' if active else 'Shield', chest, shoulder(s), s)
        hand = v(.333, .88+.037*s, .272*s) if active else v(.042, .474, s*.225)
        grip = sleeve(m, s, arm, v(.105 if active else -.079, .666, .248*s), hand, None, elite, active)
        if active:
            centre = hand+v(.067, .082)
            for j in range(2):
                points = [centre+v(.039*cos(.85*i+j*tau/2), .022*i-.059, .037*sin(.85*i+j*tau/2))
                          for i in range(9)]
                curve(m, grip, VIOLET, points, [.006, .01, .012, .015, .014, .013, .009, .007, .001],
                      4, LIGHT, IRIS)
            if s == 1:
                muzzle(m, grip, centre+.092*X)


def medusa(m, elite):
    flesh, belly = ('dfabc1', 'eac8a7') if elite else ('a7aa56', 'dacf8a')
    chest = court(m, False, True, elite, flesh)
    tail = m.bone('Tail', 0, v(-.101, .273))
    points = [v(-.037, .531), v(-.104, .317), v(-.013, .144), v(.223, .121, -.065),
              v(.192, .112, -.269), v(-.135, .105, -.263), v(-.364, .092, -.041),
              v(-.322, .082, .225), v(-.08, .067, .292), v(.217, .045, .261), v(.352, .113, .207)]
    curve(m, tail, flesh, points, [.144, .146, .143, .121, .115, .103, .091, .082, .065, .038, .006],
          16, 16, belly)
    for s in SIDES:
        for i in range(3):
            a = v(.105-.046*i, .545, s*(.089+.036*i))
            m.vane(0, a, a+v(.016, -.19+.046*i, .06*s), .036, X+s*Z, 'ad628e', '64294c', bend=.38)
    p = v(.03, 1.064)
    head = elf_face(m, chest, p, flesh)
    for i in range(-4, 5):
        a = p+v(-.023, .074, i*.023)
        end = p+v(.043-abs(i)*.026, .179-abs(i)*.057, .059*i)
        snake = m.bone('Plume', head, a, label=str(i+3))
        curve(m, snake, flesh, [a, a+v(-.123, .065, i*.024), end+v(-.131, -.018), end+v(-.053, .027), end],
              [.023, .023, .016, .013, .018], 6, 8, belly)
        m.oval(snake, flesh, end, (.029, .022, .021), 5, 8)
        m.spike(snake, BLOOD, end+.018*X, end+v(.044, -.028), .01, 10)
        if elite:
            m.spike(snake, CYAN, end+.027*X, end+v(.037, -.063), .012, LIGHT)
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
        curve(m, bow, BONE if elite else INK, [hand, hand+.51*limb-.038*axis,
              tip-.094*axis-.176*limb, tip], [.031, .025, .02, .012], 6, end=STEEL)
        m.tube(bow, LINEN, tip, string, .006, n=4, tip=nock)
        for i in range(3):
            a = hand+limb*(.19+.23*i)-(.019+.061*i)*axis
            m.vane(bow, a, a+.224*limb-.041*axis, .025, Z, GOLD, BRONZE, METAL, .41)
        m.oval(bow, IRIS, hand+.237*limb-.023*axis, (.016, .029, .019), 5, LIGHT)
    m.tube(nock, WOOD, string, string+.555*axis, .011, n=5)
    m.spike(nock, STEEL, string+.553*axis, string+.621*axis, .022)
    muzzle(m, nock, string+.621*axis)


def saurianskull(m, parent, p, hide, trim, blind, elite):
    head = m.bone('Skull', parent, p)
    jaw = m.bone('Jaw', head, p+v(.029, -.066))
    m.loft(head, hide, [(p-.14*X, .079, .091), (p-.061*X, .129, .142),
                        (p+.063*X, .122, .137), (p+v(.141, -.006), .101 if blind else .069, .103),
                        (p+v(.236, -.017), .079 if blind else .061, .096),
                        (p+v(.287, -.024), .056, .087), (p+v(.326, -.038), .031, .056)], 11, 8,
           axis=X, across=Y)
    m.loft(jaw, hide, [(p+v(-.031, -.074), .062, .128), (p+v(.119, -.122), .036, .107),
                       (p+v(.272, -.156), .031, .092), (p+v(.301, -.154), .022, .064, trim)],
           8, axis=X, across=Y)
    m.tube(jaw, MOUTH, p+v(.038, -.075), p+v(.286, -.134), .061, .031, 7)
    for s in SIDES:
        side = s*Z
        if not blind:
            eye = p+v(.083, .031, .116*s)
            m.oval(head, INK, eye, (.046, .044, .023), 7)
            m.oval(head, 'ffb781', eye+.016*side, (.029, .016, .014), 7, LIGHT)
            m.oval(head, INK, eye+.028*side, (.006, .021, .004), 5)
            m.tube(head, trim, eye+v(-.094, .061), eye+v(.064, .009, -.026*s), .046, .016, 7, METAL)
            m.spike(head, trim, p+v(-.026, .082, .084*s), p+v(-.205, .161, .144*s), .049)
        # The blind ones have a vaulted, unbroken brow and gill slits.
        if blind:
            for i in range(3):
                a = p+v(.081-.049*i, .044+.015*i, .119*s)
                m.vane(head, a, a+v(-.048, -.092, .019*s), .021, side, hide, PLATE, 8, .36)
        curve(m, head, trim if blind else SLATE, [p+v(-.07, .018, .127*s), p+v(.082, -.047, .119*s),
              p+v(.196, -.068, .089*s), p+v(.313, -.061, .049*s)],
              [.029, .016, .011, .005], 6, 8, hide)
        m.oval(head, MOUTH, p+v(.28, -.02, .087*s), (.022, .013, .011), 5)
        for i in range(7):
            a = p+v(.083+i*.035, -.067-.001*i, s*(.091-.002*i))
            m.spike(head, IVORY, a, a+v(.007, -.049-.019*(i % 2)), .015, CLOTH, 4)
            b = a+v(.017, -.051-.004*i)
            m.spike(jaw, BONE, b, b+v(-.01, .033), .013, CLOTH, 4)
    if elite and not blind:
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
    skin, trim = ('98615d', 'd4a074') if elite else ('89818a', 'b5a090')
    hip = v(-.121, .479)
    scaly_legs(m, hip, skin, BONE, False, elite)
    chest = m.bone('Spine', 0, hip)
    m.loft(chest, skin, [(hip-.093*Y, .139, .154, skin, 0), (hip, .17, .162, skin, 0),
                         (v(-.152, .598), .153, .124), (v(-.108, .786), .181, .197),
                         (v(-.044, .878), .169, .171), (v(.042, .961), .097, .127)], 10)
    m.loft(0, BELT, [(hip-.146*Y, .197, .214), (hip+.048*Y, .178, .183, BOOT)], 10, folds=.089)
    m.tube(0, VIOLET, hip+.02*Y, hip+.081*Y, .193, .18, 9, TEAM)
    neck = m.bone('Neck', chest, v(.013, .848))
    m.tube(neck, skin, v(-.02, .85), v(.159, .978), .145, .116, 9)
    head = saurianskull(m, neck, v(.208, .99), skin, trim, True, elite)
    for i, (bone, x, y) in enumerate([(head, .236, 1.091), (head, .149, 1.104),
                                     (neck, .059, 1.026), (chest, -.062, .952),
                                     (chest, -.169, .886), (chest, -.238, .814),
                                     (chest, -.272, .741), (chest, -.28, .667)]):
        a = v(x, y)
        tip = a+v(-.142-.007*i, .103-.023*i)* (1.17 if elite else 1)
        curve(m, bone, skin, [a-.024*Y, a+.051*Y-.037*X, tip+.024*Y, tip-.043*X],
              [.04, .027, .009, .001], 5, 8, trim)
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
            spear(m, grip, hand, .906, .735, elite, False)
        if elite:
            for i in range(2):
                a = elbow+.193*(1+i)*(hand-elbow)
                m.tube(fore, BELT, a-.019*X, a+.019*X, .069, .073)
                m.spike(fore, BONE, a+s*.041*Z, a+v(-.097, .019, s*.156), .031)


def raider(m, elite):
    hip = v(-.116, .498)
    hide = '514655' if elite else '675663'
    scaly_legs(m, hip, hide, STEEL, True, elite)
    barrel(m, hide, [(-.36, .51, .088, .102), (-.201, .495, .17, .182),
                    (.031, .5, .15, .175), (.203, .538, .179, .173), (.354, .639, .109, .112)])
    tail = m.bone('Tail', 0, v(-.268, .519))
    path = [v(-.232, .507), v(-.417, .494), v(-.641, .408),
            v(-.751, .299), v(-.733, .168), v(-.58, .094)]
    curve(m, tail, hide, path, [.123, .095, .061, .043, .027, .003], 11, 8, SLATE)
    for i in range(4):
        a = path[i]
        m.vane(tail, a, a+v(-.154, .153-.031*i), .056-.008*i, Z,
               EDGE if elite else SLATE, PLATE, METAL if elite else 8)
        if elite:
            m.tube(tail, PLATE, a, a*.45+.55*path[i+1], .13-.027*i, .125-.022*i, 9, 13)
    neck = m.bone('Neck', 0, v(.254, .558))
    m.loft(neck, hide, [(v(.223, .494), .129, .151), (v(.337, .644), .143, .143),
                        (v(.42, .772), .119, .118), (v(.497, .818), .126, .113, SLATE)], 10)
    head = saurianskull(m, neck, v(.497, .835), hide, EDGE, False, elite)
    for s in SIDES:
        for i in range(4):
            a = v(.287+i*.049, .537+i*.051, s*.107)
            m.vane(neck, a+.084*X, a+v(-.051, -.054, s*.056), .053, Z*s, EDGE, PLATE, METAL, .34)
            if elite:
                m.spike(neck, STEEL, a+.034*s*Z, a+v(-.053, .068, s*.131), .038)
        arm = m.bone('Arm', 0, v(.215, .498, .123*s), s)
        wrist = v(.354, .392, .157*s)
        curve(m, arm, hide, [v(.198, .532, .127*s), v(.191, .383, .174*s), wrist],
              [.061, .042, .028])
        for i in (-1, 1):
            m.spike(arm, BONE, wrist, wrist+v(.058, -.076, i*.024), .017)
        m.tube(head, BELT, v(.538, .758, .142*s), v(.678, .845, .103*s), .02, n=5)
    m.loft(0, '673e61', [(v(-.069, .355), .174, .225), (v(-.069, .517), .195, .243),
                       (v(-.069, .65), .149, .175, PLATE)], 12, 7)
    m.oval(0, BELT, v(-.081, .654), (.191, .084, .179), 8)
    rider = m.bone('Rider', 0, v(-.092, .676))
    m.loft(rider, PLATE, [(v(-.093, .669), .102, .119), (v(-.103, .796), .076, .092),
                          (v(-.055, .987), .104, .146, SLATE), (v(-.041, 1.044), .068, .079, EDGE)],
           9, METAL)
    m.tube(rider, VIOLET, v(-.1, .745), v(-.103, .798), .108, .101, 8, TEAM)
    m.tube(rider, ELF, v(-.046, 1.015), v(-.03, 1.113), .059)
    cloak(m, rider, v(-.136, .993), v(-.651, .571), '603663', '3f273f', .241)
    skull = elf_face(m, rider, v(-.026, 1.154), ELF, mask=elite, helm=elite)
    for s in SIDES:
        for i in range(4):
            a = v(.043, .802+.044*i, .019*s)
            m.vane(rider, a, a+v(-.121, .062, (.112+.009*i)*s),
                   .026, X+s*Z, EDGE, SLATE, 13, .57)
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
        m.vane(skull, v(.032, 1.202, .051*s), v(-.172, 1.276, .118*s),
               .038, Z*s, EDGE if elite else PALE, SLATE if elite else STEEL, METAL if elite else FUR, .41)
        if elite:
            for i in range(4):
                a = v(.156-.053*i, .662-.033*i, .116*s)
                m.vane(0, a, a+v(-.166, .076, .111*s), .06, Z*s, SLATE, EDGE, 13, .31)

    plume = m.bone('Plume', skull, v(-.049, 1.232))
    for i in range(-2, 3):
        m.vane(plume, v(-.04, 1.211), v(-.384, 1.321-abs(i)*.047 if elite else 1.047, .051*i),
               .069, Y, '643068' if elite else PALE, 'b2689e' if elite else STEEL, FUR, .99)
    for s in SIDES:
        knee, boot = v(.073, .571, .242*s), v(-.062, .359, .268*s)
        m.tube(0, INK, v(-.103, .693, .088*s), knee, .084, .052, 7)
        m.tube(0, SLATE, knee, boot, .068, .043, 7, METAL)
        m.oval(0, INK, boot+.034*X, (.101, .064, .047), 7)
        m.oval(0, EDGE, knee+.021*s*Z, (.063, .074, .063), 7, METAL)
        root = v(-.057, .984, s*.139)
        elbow = root+v(-.07, -.159, s*.066)
        hand = v(.121, .82, .294) if s > 0 else v(.11, .863, -.132)
        arm = m.bone('Arm' if s > 0 else 'Rein', rider, root, s, 'rider')
        m.oval(arm, PLATE, root, (.095, .108, .091), 8, METAL)
        m.tube(arm, INK, root, elbow, .064, .046)
        m.tube(arm, SLATE, elbow, hand, .054, .031, 7, METAL)
        m.oval(arm, INK, hand, (.052, .058, .046))
        if s > 0:
            lance = m.bone('Lance', arm, hand, s)
            spear(m, lance, hand, .391, .738, elite, True)
        else:
            m.tube(arm, BELT, hand, v(.539, .76, -.144), .012, n=5, tip=head)


def minotaur(m, elite):
    hair, rust = ('51362f', '935e4c') if elite else ('493638', '795448')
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
    m.oval(head, INK, v(.409, .997), (.076, .081, .119), 9)
    jaw = m.bone('Jaw', head, v(.223, .984))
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
        b = a+.13*d-v(.015, .266+.089*cos(i*3))
        m.vane(0, a, b, .077, d, '79455b', '462439', bend=.51)
        if elite:
            m.vane(0, a+.022*d, b+.038*d+.061*Y, .056, d, '693d35', BRONZE, 13, .35)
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
    broad = np.cross(d, cross)
    top = pivot+.517*d
    m.tube(haft, WOOD, pivot-.37*d, top+.128*d, .036, .029, 9)
    m.tube(haft, SLATE, top-.143*d, top+.123*d, .056, .064, 9, METAL)
    for s in SIDES:
        side = s*Z
        scale = 1.22 if elite else .935
        a = v(.133, 1.163, s*.117)
        horn = [a, a+.117*side, a+v(.032, .044, s*.212)*scale, a+v(.071, .138, s*.285)*scale,
                a+v(.151, .228, s*.293)*scale]
        curve(m, head, BONE, horn, [.083, .076, .064, .036, .004], 9, end=IVORY)
        if elite:
            m.tube(head, GOLD, horn[2], horn[3], .07, .044, 9, METAL)
            m.spike(head, BRONZE, horn[3], horn[4]+.017*Y, .043)
        m.vane(head, v(.119, 1.106, .12*s), v(.049, 1.031, .346*s), .076, X, rust, hair, FUR)
        m.oval(head, MOUTH, v(.467, 1.011, s*.064), (.021, .021, .024), 6)
        pupil = v(.303, 1.145, .118*s)
        m.oval(head, INK, pupil, (.041, .042, .027), 7)
        m.oval(head, 'ffb55d', pupil+v(.016, 0, .017*s), (.023, .021, .013), 6, LIGHT)
        m.tube(head, hair, pupil+v(.03, .009, -.029*s), pupil+v(-.083, .057, .055*s), .027, .046, 7, FUR)
        root = v(-.031, .923, .267*s)
        elbow = v(.071, .661, .338*s)
        hand = pivot-.164*s*d
        arm = m.bone('Support', chest, root, s)
        fore = m.bone('Forearm', arm, elbow, s)
        grip = m.bone('Grip', haft, hand, s)
        m.oval(arm, rust, root, (.173, .177, .165), 11, FUR)
        m.oval(arm, rust, .54*root+.46*elbow+.059*X, (.129, .176, .111), 9, 10)
        m.oval(arm, rust, .38*root+.62*elbow-.073*X, (.082, .128, .093), 8, FUR)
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
        m.tube(arm, rust, root, elbow, .13, .089, 9, FUR)
        m.tube(fore, hair, elbow, hand, .117, .067, 9, FUR, grip)
        m.tube(blend(fore, grip, .68), BELT, .51*hand+.49*elbow, .83*hand+.17*elbow,
               .103, .091, 8, tip=grip)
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
        u = cross*s*scale
        m.loft(haft, INK, [(top, .072, .043), (top+.095*u, .093, .032),
                           (top+.194*u, .177, .031), (top+.232*u, .211, .015, STEEL),
                           (top+.26*u, .19, .003, PALE)], 6, METAL, u, d)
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
        m.tube(wing, INK, root, elbow, .067, .055, 8, tip=fore)
        m.tube(fore, INK, elbow, tip, .056, .033, 8, tip=fan)
        m.spike(fan, BONE, tip, tip+v(.068, .092, .021*s), .033)
        fingers = [v(-.482, 1.104, .663*s), v(-.587, .93, .599*s),
                   v(-.474, .841, .49*s), v(-.239, .674, .329*s), root]
        web = '672438' if elite else '59383f'
        for i, point in enumerate(fingers):
            end = wing if i == 4 else fan
            m.tube(fan, INK, tip, point, .021, .008, 6, tip=end)
            if i:
                a = fingers[i-1]
                middle = .413*a+.413*point+.174*tip
                # A shallow crease in each scallop catches light on both sides.
                for side in SIDES:
                    ridge = .5*(tip+middle)+v(.012, .012, .017*s*side)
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
    venom = '781831' if elite else '472033'
    for i, (a, b) in enumerate(zip(points, points[1:])):
        bone = tail if i < 3 else sting
        r = (.084 if elite else .066)-.003*i
        m.tube(bone, INK, a, b, r*.8, r*.72, 9)
        m.tube(bone, venom, a+.081*(b-a), b, r, r*1.11, 9, METAL)
        for s in SIDES:
            m.vane(bone, a+.56*r*s*Z, b+1.23*r*s*Z, r*.42, s*Z, INK, BLOOD, METAL, .34)
    tip = points[-1]
    scale = 1.37 if elite else 1
    m.oval(barb, venom, tip, (.116*scale, .107*scale, .084*scale), 9)
    curve(m, barb, INK, [tip, tip+v(.124, -.068)*scale, tip+v(.155, -.156)*scale,
                         tip+v(.121, -.222)*scale], [.076*scale, .054*scale, .029*scale, .002],
          8, METAL, STEEL)
    if elite:
        for s in SIDES:
            m.spike(barb, BLOOD, tip+v(.167, -.128), tip+v(.143, -.03, .09*s), .032)


def cat(m, elite):
    jungle = m.name.startswith('jungle')
    if jungle:
        fur, mane, bib = ('6f8a38', '18241b', 'cebf8e') if elite else ('9f9e3f', '4c4a26', 'd4c195')
    else:
        fur, mane, bib = ('782d39', '521e2b', 'bd9080') if elite else ('975337', '612b22', 'd29e74')
    barrel(m, fur, [(-.432, .451, .093, .083), (-.324, .436, .182, .175), (-.154, .46, .141, .135),
                     (.036, .458, .195, .191), (.183, .491, .227, .204), (.315, .531, .159, .143)])
    neck = m.bone('Bite', 0, v(.164, .548))
    p = v(.521, .547) if jungle else v(.454, .819)
    m.loft(neck, fur, [(v(.151, .478), .187, .17), (.49*v(.176, .511)+.51*p,
           .213 if jungle else .237, .184), (p-.061*X, .148, .162)], 13, FUR, p-v(.161, .485), Y)
    head = m.bone('Skull', neck, p-.069*X)
    jaw = m.bone('Jaw', head, p+v(.058, -.077))
    m.loft(head, fur, [(p-.161*X, .121, .128), (p-.061*X, .171, .183),
                        (p+.064*X, .147, .162), (p+v(.143, -.014), .079, .099),
                        (p+v(.221, -.059), .058, .07, bib)], 11, FUR, X, Y)
    m.tube(jaw, MOUTH, p+v(.011, -.08), p+v(.194, -.149), .093, .046, 8)
    m.oval(jaw, bib, p+v(.137, -.164), (.098, .051, .093), 8, FUR)
    m.oval(head, INK, p+v(.221, -.029), (.047, .039, .069), 7)
    for s in SIDES:
        ear = p+v(-.063, .121, s*.116)
        m.loft(head, mane, [(ear-.051*Y, .051, .067), (ear+.028*Y, .055, .058, fur),
                     (ear+v(-.023, .11, .047*s), .01, .019, mane)], 8, FUR)
        m.oval(head, bib, ear+.038*X, (.025, .062, .038), 6, FUR)
        eye = p+v(.111, .032, s*.1)
        m.oval(head, INK, eye, (.041, .023, .029), 7)
        m.oval(head, 'ffcb47', eye+v(.019, .001, s*.016), (.022, .017, .017), 7,
               LIGHT if jungle and elite else CLOTH)
        m.oval(head, INK, eye+v(.031, .001, .023*s), (.006, .015, .006), 5)
        m.tube(head, mane, eye+v(.031, .008, -.047*s), eye+v(-.08, .069, .044*s), .015, .033, 7, FUR)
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
        m.oval(arm, fur, root, (.122, .16, .104), 9, FUR)
        m.tube(arm, fur, root, elbow, .093, .068, 8, FUR)
        curve(m, fore, fur, [elbow, .5*(elbow+ankle)+.029*X, ankle], [.073, .058, .048], 8, FUR)
        m.oval(paw, bib, ankle+v(.035, -.021), (.086, .065, .064), 7, FUR)
        for i in range(-1, 2):
            toe = ankle+v(.103-.017*abs(i), -.038, .044*i)
            m.oval(paw, fur, toe, (.056, .046, .029), 6, FUR)
            m.spike(paw, BONE, toe+.019*X, toe+v(.079, -.026), .018)
        m.vane(arm, root+.098*Z*s, elbow+.075*Z*s, .019, Z*s, VIOLET, PLATE, TEAM, .57)
        m.loft(arm, fur, [(elbow, .067, .066), (.58*elbow+.42*root+.03*X, .092, .081),
                           (root+.024*Y, .1, .087)], 9, FUR, root-elbow, Z)
        for i in range(5):
            a = (.16*i+.13)*root+(.87-.16*i)*elbow
            m.vane(arm, a+v(-.061, .044, .046*s), a+v(-.133, -.061, .049*s),
                   .036, Z*s, mane if jungle else fur, mane, FUR, .5)
            if jungle:
                m.vane(arm, a-.059*X+.048*s*Z, a+v(.118, -.02, .031*s), .02, Z*s,
                       mane, mane, FUR, 2.85)
                m.vane(fore, elbow+.17*i*(ankle-elbow)-.04*X+.041*s*Z,
                       elbow+.17*i*(ankle-elbow)+v(.107, -.046, .041*s), .012, Z*s,
                       mane, mane, FUR, 2.16)
    if jungle:
        tail = m.bone('Tail', 0, v(-.332, .481))
        points = [v(-.327, .48), v(-.514, .491), v(-.625, .585), v(-.636, .719), v(-.589, .84),
                  v(-.461, .929), v(-.337, .931), v(-.247, .857)]
        curve(m, tail, fur, points, [.061, .047, .039, .035, .031, .028, .028, .022], 10, FUR, mane)
        for a,b in zip(points[1:], points[2:]):
            m.tube(tail, mane, a, .65*a+.35*b, .043, .039, 9, FUR)
        for i in range(-2,3):
            m.vane(tail, points[-1]+v(-.053, .059), points[-1]+v(.038, -.053, .016*i),
                   .021, Z, fur, mane, FUR, .76)
        for i in range(8):
            x = -.337+.082*i
            y = .615+.084*(i/7)
            for s in SIDES:
                a = v(x, y, .031*s)
                b = v(x+.051, .486, s*(.188 if i > 3 else .15))
                curve(m, 0, mane, [a, .5*(a+b)+v(-.024, .051, .061*s), b, b+v(-.061, -.122)],
                      [.022, .032, .025, .002], 5, FUR)
                if i % 2:
                    m.vane(0, a-.054*Y, a+v(-.119, .119, .112*s), .023, s*Z, '607539', LINEN)
            if elite:
                m.spike(0, BONE, v(x, y-.055), v(x-.071, y+.091+.01*i), .053, CLOTH, 7)
        for i in range(-3, 4):
            a = p+v(-.023, .12, i*.039)
            m.vane(head, a, a+v(-.199, .14, i*.023), .028, Y, mane, 'e2cb79', FUR, .59)
    else:
        # A long mantle reaches the brisket, with swept tufts behind the jaw.
        for i in range(19):
            a = p+v(-.104, -.056, .016*(i-9))
            b = a+v(-.09, -.447+.02*abs(i-9)+.042*sin(i), .006*(i-9))
            m.vane(neck, a, b, .053, X, mane, fur, FUR, .91)
        for i in range(22):
            d = v(0, cos(tau*i/22), sin(tau*i/22))
            a = p-.071*X
            m.vane(neck, a+.113*d, a-.143*X+(.269+.043*(i % 2))*d, .072, d, fur, mane, FUR, .62)
            m.vane(neck, a+.12*d, a+v(-.169, -.162)+.249*d, .086, d, mane, fur, FUR, .51)
            m.vane(neck, a+.086*d, a+v(-.281, -.152)+(.263+.027*sin(i))*d,
                   .061, d, fur, mane, FUR, .88)
        bat_wings(m, elite)
        scorpion(m, elite)


def eye(m, elite):
    # The crown, jaw and pupil track a common aiming pivot. Outer stalks fan
    # apart as the central eye fires and the hanging limbs carry the stride.
    p = v(0, .799)
    plate = '494355' if elite else '827883'
    neck = m.bone('Neck', 0, p-.168*Y)
    skull = m.bone('Skull', neck, p)
    head = m.bone('Gaze', skull, p)
    m.loft(head, '563d54', [(p-.321*Y, .149, .194), (p-.252*Y, .249, .273),
                         (p-.128*Y, .308, .324), (p+.036*Y, .338, .357),
                         (p+.194*Y, .278, .319), (p+.303*Y, .192, .222, plate),
                         (p+.341*Y, .11, .126, plate)], 19, 10)
    for i in range(13):
        d = v(cos(tau*i/13), 0, sin(tau*i/13))
        a = p+.289*Y+.121*d
        b = p+.066*Y+.364*d
        m.vane(head, a, b, .146, d, EDGE, plate, 13, .52)
        # Overlapping skull plates leave the pupil and tooth rows clear.
        if d[0] < .6:
            m.vane(head, a+.016*d-.111*Y, b+.047*d-.168*Y, .138, d, EDGE, PLATE, 13, .4)
            m.vane(head, a+.013*d-.184*Y, b+.022*d-.267*Y, .111, d, SLATE, INK, METAL, .44)
        if elite:
            m.vane(head, a+.032*d, b+.025*d, .013, d, VIOLET, IRIS, LIGHT, .58)
    # The pupil is tall and vertical. Each exposed layer is sunk into its socket.
    for offset, colour, radii, finish in [(.269, INK, (.094, .171, .211), 10),
                                         (.327, '63277c', (.059, .136, .164), 10),
                                         (.358, 'b142dd', (.044, .116, .101), LIGHT),
                                         (.396, INK, (.015, .101, .021), CLOTH)]:
        m.oval(head, colour, p+v(offset, .045), radii, 12, finish)
    for i in range(24):
        d = v(0, .107*cos(tau*i/24), .095*sin(tau*i/24))
        a = p+v(.403, .045)
        m.vane(head, a+.27*d, a-.025*X+d, .009, X, PALE, VIOLET, LIGHT, .3)
    m.oval(head, PALE, p+v(.404, .097, .035), (.018, .029, .021), 6, LIGHT)
    muzzle(m, head, p+v(.413, .045))
    jaw = m.bone('Jaw', head, p+v(.1, -.188))
    m.oval(head, MOUTH, p+v(.233, -.19), (.1, .086, .249), 11)
    m.oval(jaw, plate, p+v(.176, -.261), (.162, .101, .241), 11)
    for s in SIDES:
        for i in range(3):
            a = p+v(.351-.006*i, -.061-.021*i)
            curve(m, head, '683d5c', [a, a+v(-.021, -.003, .095*s), a+v(-.073, .021, .185*s),
                  a+v(-.166, .089, .285*s)], [.013, .018, .014, .012], 7, 10, '36243b')
        for i in range(3):
            a = p+v(.104-.119*i, .121, .32*s)
            m.vane(head, a, a+v(-.121, .137+.038*i, .117*s), .063, Z*s, PLATE, EDGE, 13, .42)
        curve(m, head, plate, [p+v(.375, .137), p+v(.342, .216, .143*s),
                               p+v(.223, .199, .281*s), p+v(.106, .071, .334*s)],
              [.044, .073, .059, .027], 8, METAL, EDGE)
        for i in range(8):
            a = p+v(.337-.0012*i*i, -.125-.002*i, s*(.015+.028*i))
            m.spike(head, BONE, a, a+v(-.009, -.067-.031*(i % 3 == 0)-.027*elite), .015, CLOTH)
            m.spike(jaw, IVORY, a-.111*Y, a+v(.009, -.063, s*.008), .013, CLOTH)
        if elite:
            for i in range(3):
                a = p+v(.326-.027*i, .224, s*(.063+.081*i))
                m.spike(head, SLATE, a, a+v(-.029, .104+.044*i, .061*s), .039)
    count = 8 if elite else 5
    for i in range(count):
        theta = tau*i/count
        d = v(cos(theta), 0, sin(theta))
        a = p+.213*Y+.194*d
        b = a+d*(.281 if elite else .178)+Y*(.237+.089*sin(3*theta)+.047*elite)
        stalk = m.bone('Pulse', head, a, 1 if d[2] >= 0 else -1, str(i))
        curve(m, stalk, '573649', [a, a+.082*Y+.014*d, a+.143*Y+.05*d,
              b-.109*d+.011*Y, b-.062*d+.031*Y, b],
              [.051, .041, .033, .022, .024, .023], 7, 8, '69475b')
        m.oval(stalk, plate, b, (.069, .066, .068), 7, 13)
        m.vane(stalk, b-.083*X+.01*Y, b+.104*X+.03*Y, .071, Y, SLATE, PLATE, METAL, .57)
        m.oval(stalk, IRIS, b+.048*X, (.031, .033, .043), 6, LIGHT)
        m.oval(stalk, INK, b+.078*X, (.009, .026, .01), 5)
    count = 16 if elite else 11
    for i in range(count):
        d = v(cos(tau*i/count), 0, sin(tau*i/count))
        a = p+.177*d-.241*Y
        b = a+v(-.112, -.239)+(.076+.046*sin(i))*d
        c = b+v(-.094+.152*sin(i), -.232+.07*cos(i), .082*cos(i))
        c[1] = max(.055, c[1])
        tendril = m.bone('Thigh', head, a, 1 if i % 2 else -1, str(i))
        points = [a, .65*a+.35*b+.051*d, .3*a+.7*b+.049*d, b,
                  .65*b+.35*c-.039*d, .3*b+.7*c-.039*d, c, c+v(.036, -.042)+.051*d]
        curve(m, tendril, '523b50', points, [.063, .056, .041, .032, .027, .015, .008, .001],
              7, TEAM if i == count//2 else 10, '745572')


def horror(m, elite):
    chest = m.bone('Spine', 0, v(-.033, .529))
    m.loft(chest, INK, [(v(-.038, .396), .105, .151, INK, 0), (v(-.021, .565), .093, .136, PLATE),
                        (v(-.062, .737), .093, .094), (v(-.077, .906), .127, .184, PLATE),
                        (v(-.061, 1.037), .173, .249, SLATE), (v(-.057, 1.111), .137, .159)], 12)
    m.tube(chest, SLATE, v(-.049, 1.032), v(.095, 1.187), .105, .081, 9)
    p = v(.129, 1.189)
    head = m.bone('Skull', chest, p-.086*X)
    # A seamless reflective mask with a swept crown and tapered chin.
    m.loft(head, '79859a', [(p+v(.086, -.139), .012, .012, PLATE),
              (p+v(.056, -.096), .051, .059, SLATE),
              (p+v(.017, -.05), .106, .089, SLATE), (p, .127, .107),
              (p+v(-.009, .049), .124, .102, '8e94a6'),
              (p+v(-.026, .089), .105, .089, '929aaf'),
              (p+v(-.046, .116), .064, .061, SLATE),
              (p+v(-.063, .127), .027, .028, PLATE)], 16, METAL)
    for i in range(-4, 5):
        a = v(-.211+.006*abs(i), 1.016, .043*i)
        b = a+v(.081, -.491+.063*abs(i), -.021*i)
        m.vane(chest, a, b, .046, -X, SLATE, INK, 10, .47)
    count = 16 if elite else 11
    for i in range(count):
        d = v(0, cos(tau*i/count), sin(tau*i/count))
        a = p-.059*X+.083*d
        plume = m.bone('Plume', head, a, label=str(i))
        end = a+v(-.629 if elite else -.493, -.011+.103*sin(i))+.091*d
        path = [a, a+v(-.102, .058)+.03*d,
                a+v(-.222, .026)+(.082 if elite else .034)*d,
                a+v(-.309, -.02+.049*cos(i))+.081*d,
                .37*a+.63*end+.053*d, .16*a+.84*end-.031*Y, end]
        curve(m, plume, '443b50', path, [.024, .023, .017, .013, .011, .008, .001],
              6, FUR, SLATE)
    m.oval(chest, VIOLET, v(.091, .964), (.043, .081, .031), 9, LIGHT)
    m.vane(chest, v(.139, .874), v(.139, 1.051), .027 if elite else .015, X, IRIS, PALE, LIGHT)
    for s in SIDES:
        side = s*Z
        for i in range(5):
            a = v(.106, .967)
            b = a+v(-.033, .051*i-.093, .163*s)
            m.vane(chest, a, b, .011, X, PALE, VIOLET, LIGHT, .55)
        curve(m, chest, SLATE, [v(.111, .983), v(.089, 1.078, .067*s),
              v(.104, 1.145, .047*s)], [.027, .014, .011], 7, 10)
        for i in range(6):
            a = v(.037+.014*i, .686+.055*i)
            b = v(-.093, .762+.061*i, s*(.106+.022*i))
            curve(m, chest, SLATE, [a, .5*(a+b)+.043*X, b, b-.069*X],
                  [.014, .03, .019, .009], 7, METAL if elite else CLOTH)
            m.vane(chest, a+.022*Y, b+.022*Y, .012, X+s*Z, IRIS, VIOLET, LIGHT, .64)
            if elite:
                m.vane(chest, a, b+v(-.113, .106, .052*s), .059, X+side, INK, PLATE, METAL, .83)
        root = v(-.058, 1.008, s*.226)
        elbow = v(-.085, .722, s*.329)
        wrist = v(.016, .434, s*.424)
        arm = m.bone('UpperArm', chest, root, s)
        fore = m.bone('Elbow', arm, elbow, s)
        hand = m.bone('Sword', fore, wrist, s)
        m.oval(arm, SLATE, root, (.117, .109, .091), 9)
        m.tube(arm, PLATE, root, elbow, .089, .052, 8)
        m.tube(fore, INK, elbow, wrist, .084, .046, 8)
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
            b = a+v(-.138-.049*i, .119-.046*i, .096*s)
            m.vane(arm, a, b, .071 if elite else .031, side, SLATE, INK, METAL, .76)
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
        else:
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
        m.tube(thigh, INK, hip, knee, .091, .061, 8)
        m.tube(shin, INK, knee, foot, .072, .043, 8)
        m.loft(shin, SLATE, [(foot+v(.033, -.059), .076, .052),
               (foot+v(.016, -.026), .067, .055), (foot+.016*Y, .046, .04, PLATE)], 8, 10)
        for i in range(-2, 3):
            toe = foot+v(.172-.017*abs(i), -.057, i*.031)
            m.tube(shin, PLATE, foot+v(.063, -.039, .017*i), toe+.006*Y, .019, .009, 6, 10)
            m.spike(shin, SLATE, toe+.008*Y, toe+.043*X, .011, METAL)
        for i in range(6):
            a = hip+v(.021*i-.08, -.014*i, s*.066)
            curve(m, thigh, PLATE, [a, a+v(-.083, -.059, s*.051), a+v(-.088-.014*i, -.157),
                  a+v(-.201-.023*i, -.223+.031*cos(i), .065*sin(i)),
                  a+v(-.221-.021*i, -.275+.06*cos(i), .088*sin(i))],
                  [.032, .027, .016, .008, .001], 6, 10, SLATE)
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


def model(name):
    for build, metres, base, upgrade in PAIRS:
        if name in (base, upgrade):
            m = Skin(name, metres)
            build(m, name == upgrade)
            if build == minotaur:
                # The long hocks of the painted bull support a high, broad chest.
                # Move every rest pivot with the hide, including the axe grip.
                def rise(p):
                    return p+.172*np.clip((p[1]-.1)/.41, 0, 1)*Y
                m.xyz = [rise(p) for p in m.xyz]
                m.joints = [m.joints[0]] + [(kind, parent, rise(p)) for kind, parent, p in m.joints[1:]]
            return m
    raise KeyError(name)
