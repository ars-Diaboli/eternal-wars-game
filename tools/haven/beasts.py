"""Lions, horses, and the mounted orders. Joint positions are in battle space."""
from math import cos, sin, tau

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LINEN, MAIL, METAL, PALE, SHADOW, SIDES, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, v)
from wings import feather, wings
import menagerie as fine

TIMBER, LEATHER = 6, 7


def barrel(m, coat, sections):
    m.loft(0, coat, [(v(x, y), ry, rz) for x, y, ry, rz in sections],
           12, FUR, axis=X, across=Y)


def tail(m, brush, horse):
    root = v(-.40, .657) if horse else v(-.394, .494)
    tail = m.bone('Tail', 0, root)
    flowing = m.name in ('champion', 'royal-griffin')
    tuft = v(-.704 if flowing else -.572, .365 if flowing else .247)
    if m.detail and m.name in ('lancer', 'champion'):
        return fine.hair(m, tail, root, tuft, brush, flowing)
    if horse and m.name not in ('lancer', 'champion'):
        for i in range(-4, 5):
            bow = tuft + v(.011*i, .022*i, .022*i)
            end = bow + v(.035, -.143, -.014*i)
            m.vane(tail, root, bow-.075*Y, .075, Z, brush, brush, FUR, .56)
            m.vane(tail, bow+.112*Y, end, .048, Z, brush, LINEN, FUR, .8)
    elif horse:
        for i in range(10):
            a = tau*i/10
            ridge = v(.046*cos(a), .039*sin(a), .057*cos(a))
            bow = tuft + v(-.031, .016, 0) + 1.37*ridge
            end = bow + (v(-.204, -.157) if flowing else v(.019, -.141)) + .61*ridge
            # One taper per lock. An S curve frames the hocks and catches light.
            crimp = v(-.062, .009, .021*sin(3*a))
            m.loft(tail, brush, [(root+ridge*.63, .028, .023, '958473'),
                                 (.46*root+.54*bow+crimp, .052, .044),
                                 (bow, .043, .033, 'f8eedc' if flowing else 'c9b396'),
                                 (.41*bow+.59*end-.61*crimp, .026, .019),
                                 (end, .002, .002, LINEN)], 4, FUR, end-root, Z)
    else:
        m.loft(tail, WOOD, [(root, .038, .035), (v(-.479, .426), .027, .027),
                            (tuft+v(.045, .023), .024, .023), (tuft, .03, .03)],
               7, FUR, -X-Y, Z)
        for i in range(-3, 4):
            m.vane(tail, tuft+.032*X, tuft+v(-.087+.021*i, -.166, i*.02),
                   .046, Z, brush, WOOD, FUR, .5)


def griffin(name, detail=False):
    m = Skin(name, 1.75, detail)
    royal = name == 'royal-griffin'
    tawny = 'd9a565' if royal else 'c38349'
    down, quill = ('b39c82', 'f9eacf') if royal else ('785740', 'ae9980')
    barrel(m, tawny, [(-.487, .48, .059, .082), (-.392, .465, .165, .16),
                      (-.237, .461, .16, .176), (-.124, .47, .128, .15),
                      (.105, .463, .206, .19), (.232, .48, .182, .187), (.302, .51, .106, .119)])
    plume_tail(m, royal, tawny)
    neck = m.bone('Neck', 0, v(.17, .50))
    m.loft(neck, down, [(v(.19, .29), .10, .097, down, 0),
                        (v(.22, .45), .20, .204, down, 0),
                        (v(.218, .594), .217, .196, down, blend(0, neck, .37)),
                        (v(.245, .722), .143, .143), (v(.266, .852), .136, .133, quill),
                        (v(.302, .923), .11, .117, quill)], 12, FUR)
    # Shingle the neck from the keel upward. Each hackle lies tangent to
    # the curved throat, with a warmer outer web and a dark recessed base.
    hackle = ('746450', 'bfa27e', 'ded0bc', 'fff3d7', 'fffdf2') if royal else (
        '3a2a27', '5c4839', '8a7465', 'ba9e7d', 'ebc493')
    rows = (21, 22) if royal else (21, 22, 23)
    if detail:
        rows = (31, 33) if royal else (29, 31, 33)
    for row, count in enumerate(rows):
        for i in range(count):
            a = tau*(i+.48*row)/count
            d = v(cos(a), 0, sin(a))
            r = (.122, .172, .185)[row]
            start = v(.26-.025*row, .867-.114*row)+r*d
            end = (v(.192-.021*row, .674-.128*row+.025*sin(4*a)+.026*cos(a))
                   + (.201+.024*row)*d + .049*sin(a)*v(-sin(a), 0, cos(a)))
            if detail:
                end += .013*sin(i*1.71)*d + .023*cos(i*2.7)*Y
            width = (.027+.006*row) if detail else (.048+.008*row)
            feather(m, neck if row < 2 else 0, start, end, width, d, d*.024, hackle, True)
    if not royal:
        for row in range(2):
            for i in range(-6, 7):
                a = .235*i + .12*row
                d = v(cos(a), 0, sin(a))
                p = v(.223, .642-.129*row)+.206*d
                q = v(.214, .416-.125*row+.056*abs(a)+.016*sin(i*2.7))+.21*d
                q += .076*sin(a)*v(-sin(a), 0, cos(a))
                feather(m, 0, p, q, .039, d, .039*d, hackle, True)
    if royal and detail:
        fine.gorget(m)
    elif royal:
        # Swept breastplate over a draped tabard. The V at the keel repeats the portrait.
        for i in range(17):
            a = (i-8)*.262
            d = v(cos(a), 0, sin(a))
            low = .113*(1-abs(i-8)/8)**3
            for h, r, shade in ((.366, .235, GOLD), (.377, .236, '29426a'),
                                (.403, .233, '29426a'), (.409, .229, GOLD),
                                (.413, .228, IVORY), (.61, .184, LINEN)):
                pos = v(.234, h-low) + d*(r+.014*(i%2))
                m.point(0, pos, shade, CLOTH)
            for h, r, shade in ((.513, .253, BRONZE), (.526, .254, GOLD), (.534, .251, '223d5b'),
                                (.642, .225, '294d76'), (.647, .226, GOLD), (.658, .224, EDGE)):
                m.point(0, v(.23, h-low)+r*d, shade, METAL)
            if i:
                for k in range(len(m.xyz)-24, len(m.xyz)-13):
                    if k != len(m.xyz)-19:
                        m.tris.extend([(k, k+1, k+12), (k+1, k+13, k+12)])
        m.tube(0, BRONZE, v(.428, .519), v(.491, .519), .058, .047, 9, METAL)
        m.sun(0, v(.491, .519), X, .102)
        for s in SIDES:
            m.vane(0, v(.213, .6, .212*s), v(.229, .374, .222*s),
                   .06, s*Z, BLUE, BLUE, TEAM)
            for i in range(6):
                a = .248+.198*i
                p = v(.231, .568-.051*(1-i/6)**2) + .251*v(cos(a), 0, s*sin(a))
                m.spike(0, GOLD, p, p+.012*v(cos(a), 0, s*sin(a)), .009, METAL, 6)
    eagle(m, neck, royal, down, quill)
    for s in SIDES:
        griffin_leg(m, s, tawny)
        talon(m, s, royal and s == 1, down, quill)
    wings(m, 0, False)
    return m


def plume_tail(m, royal, tawny):
    base = v(-.401, .47)
    joint = m.bone('Tail', 0, base)
    tuft = v(-.778 if royal else -.667, .268, .041)
    if m.detail:
        return fine.brush(m, joint, base, tuft, tawny, royal)
    m.loft(joint, tawny, [(base, .042, .042), (v(-.477, .395), .027, .027),
                          (v(-.537, .304), .022, .021), (tuft+.064*X, .023, .023),
                          (tuft, .041, .039)], 7, FUR, -X-Y, Z)
    for i in range(9):
        a = i*tau/9
        start = tuft+v(.072, .023*sin(a), .021*cos(a))
        end = tuft+v(-.132+.042*sin(a), -.209+.052*cos(2*a), .066*cos(a))
        m.vane(joint, start, end, .069, -X-.34*Y, tawny, LINEN if royal else '594032', FUR, .84)


def eagle(m, neck, royal, down, quill):
    head = m.bone('Skull', neck, v(.282, .87))
    if m.detail:
        return fine.eagle(m, head, m.bone('Jaw', head, v(.39, .843)), royal, down, quill)
    m.loft(head, quill, [(v(.147, .868), .076, .092), (v(.242, .88), .132, .131),
                         (v(.365, .895), .11, .115), (v(.431, .885), .078, .077),
                         (v(.456, .865), .045, .044)], 10, FUR, X, Y)
    # A hooked rapacious beak with a dark, separate lower mandible.
    m.loft(head, 'c38b3b', [(v(.397, .883), .061, .054, BRONZE), (v(.462, .881), .051, .041),
                           (v(.505, .87), .037, .033, GOLD if royal else '936a42'),
                           (v(.532, .849), .024, .023, BRONZE if royal else BOOT),
                           (v(.536, .829), .017, .014, BOOT), (v(.526, .799), .003, .003, SHADOW)],
           9, CLOTH, X-.65*Y, Z)
    jaw = m.bone('Jaw', head, v(.39, .843))
    m.loft(jaw, BRONZE, [(v(.369, .826), .046, .072), (v(.447, .808), .025, .049),
                         (v(.497, .781), .013, .018)], 7, CLOTH, X, Y)
    m.tube(jaw, '682826', v(.401, .841), v(.495, .798), .043, .015)
    for s in SIDES:
        eye = v(.384, .908, s*.105)
        m.oval(head, SHADOW, eye, (.036, .021, .011), 7)
        m.oval(head, 'd48d32', eye+v(.004, 0, .012*s), (.014, .014, .007), 7)
        m.oval(head, SHADOW, eye+v(.008, 0, .019*s), (.008, .011, .005), 5)
        m.oval(head, SHADOW, v(.468, .886, .048*s), (.012, .006, .004), 5)
        m.vane(head, v(.439, .902, .088*s), v(.267, .987, .131*s), .023, Z*s,
               '684a32', quill, FUR, .37)
        m.vane(head, v(.429, .876, .088*s), v(.28, .907, .139*s), .014, Z*s,
               down, '5c422c', FUR, .26)
        for i in range(9):
            base = v(.418, .953-i*.013, (.072+.004*i)*s)
            end = v(.104-.058*sin(i*2.7), 1.046-.031*i+.017*cos(i), (.061+.012*i)*s)
            feather(m, head, base, end, .039, s*Z+.66*Y, v(0, .029, .028*s),
                    ('63422e', down, quill, 'dbc7a1' if royal else '966f48', quill), True)


def lion_leg(m, s, coat):
    hip = v(-.319, .44, .104*s)
    hock = v(-.415+.054*s, .164, .138*s)
    ankle = hock + v(.046, -.107)
    thigh = m.bone('Haunch', 0, hip, s)
    shank = m.bone('Hock', thigh, hock, s)
    foot = m.bone('Hoof', shank, ankle, s)
    m.loft(thigh, coat, [(hock, .046, .044), (.53*hock+.47*hip+.028*X, .079, .064),
                         (hip+v(.037, -.128), .119, .091),
                         (hip, .139, .115), (hip+v(-.003, .102), .078, .081)], 9, FUR)
    m.tube(shank, coat, hock+.016*Y, ankle, .052, .042, 7, FUR)
    m.oval(foot, coat, ankle+v(.024, -.014), (.075, .052, .049), 7, FUR)
    for i in range(-1, 2):
        toe = ankle+v(.086-.013*abs(i), -.024, .031*i)
        m.oval(foot, LINEN, toe, (.038, .038, .022), 6, FUR)
        m.spike(foot, BOOT, toe+.019*X, toe+v(.056, -.022), .014, CLOTH)


def griffin_leg(m, s, coat):
    hip = v(-.341, .468, .107*s)
    hock = v(-.446-.107*s, .17, .142*s)
    ankle = hock + v(.021-.044*s, -.108)
    thigh = m.bone('Haunch', 0, hip, s)
    shank = m.bone('Hock', thigh, hock, s)
    foot = m.bone('Hoof', shank, ankle, s)
    if m.detail:
        return fine.haunch(m, thigh, shank, foot, hip, hock, ankle, coat)
    m.loft(thigh, coat, [(hock-.019*Y, .039, .035, '95613e', blend(thigh, shank, .55)),
                         (hock+.032*Y, .057, .044),
                         (.53*hock+.47*hip+.028*X, .085, .064),
                         (hip+v(.032, -.128), .119, .091),
                         (hip, .139, .115), (hip+v(-.003, .099), .078, .081)], 9, FUR)
    m.loft(shank, coat, [(ankle, .048, .042), (.48*hock+.52*ankle, .038, .034),
                         (hock+.022*Y, .053, .042)], 7, FUR)
    m.oval(foot, coat, ankle+v(.024, -.014), (.075, .052, .049), 7, FUR)
    for i in range(-1, 2):
        toe = ankle+v(.086-.013*abs(i), -.024, .031*i)
        m.oval(foot, LINEN, toe, (.038, .038, .022), 6, FUR)
        m.spike(foot, BOOT, toe+.019*X, toe+v(.056, -.022), .014, CLOTH)


def talon(m, s, lifted, down, quill):
    root = v(.191, .518, .14*s)
    wrist = v(.401 if lifted else .228+.079*s, .31 if lifted else .205, .177*s)
    palm = wrist + (v(.159, .086) if lifted else v(.072, -.152))
    arm = m.bone('Talon', 0, root, s)
    hand = m.bone('Toe', arm, wrist, s)
    if m.detail:
        return fine.talon(m, arm, hand, root, wrist, palm, lifted, down, quill)
    m.loft(arm, down, [(wrist, .049, .043), (.68*wrist+.32*root, .091, .088),
                       (root-.046*Y, .118, .097), (root+.083*Y, .062, .069)], 9, FUR)
    for i in range(12):
        d = v(cos(tau*i/12), 0, sin(tau*i/12))
        feather(m, arm, root+.084*d, wrist+.068*d-(.034+.02*sin(i))*Y, .039,
                d, .042*d, ('6b4c39', down, quill, quill, down), True)
    m.tube(hand, 'a66c34', wrist+.018*Y, palm, .039, .033, 8)
    if m.name == 'griffin':
        m.tube(hand, BLUE, wrist, wrist+.228*(palm-wrist), .049, .045, 7, TEAM)
    for t in (.28, .43, .58, .73):
        p = wrist+t*(palm-wrist)
        m.tube(hand, 'c8944f', p, p+.099*(palm-wrist), .043-.005*t, .038-.004*t)
    m.oval(hand, 'ac763a', palm, (.057, .055, .061), 7)
    for i in range(-1, 2):
        end = palm + (v(-.025, .09, .055*i) if lifted else v(.108-.021*abs(i), -.016, .069*i))
        tip = end + (v(-.075, -.047, -.027*i) if lifted else v(.056, -.036, .013*i))
        arc = .5*(end+tip)+(v(-.01, .037) if lifted else v(.017, .024))
        m.tube(hand, 'bd8239', palm, end, .03, .022)
        m.loft(hand, '443b31', [(end, .025, .026), (arc, .016, .015, '5a4839'),
                                (tip, .002, .002, '1f1a17')], 6, CLOTH, tip-end, Z)
    m.spike(hand, SHADOW, palm, palm+v(-.071, -.042), .021, CLOTH)


def rider(name, detail=False):
    m = Skin(name, 1.65, detail)
    charge = name == 'champion'
    coat = 'e7deca' if charge else '8e7d6d'
    mane = 'd8c6a9' if charge else 'b2a898'
    trim, plate = ('c39854', 'bcb9b3') if charge else ('a2937f', 'a29f9c')
    barrel(m, coat, [(-.451, .537, .076, .097), (-.376, .509, .191, .162),
                     (-.195, .488, .162, .162), (.021, .468, .188, .178),
                     (.198, .493, .195, .191), (.282, .499, .149, .151), (.349, .501, .108, .096)])
    tail(m, mane, True)
    for s in SIDES:
        destrier_leg(m, coat, s, False, charge)
        destrier_leg(m, coat, s, True, charge)
    barding(m, charge)
    bridle, bit = horse_head(m, charge, coat, mane, trim)
    knight(m, charge, plate, trim, bridle, bit)

    # A warhorse is deep through the ribs and relatively narrow across the chest.
    # Fit the tack and the skeleton together. The long cannon and pastern add
    # height below the breast without enlarging the rider's head.
    def conformation(p):
        x, y, z = p
        return v(x*1.065, y+.108*min(y/.385, 1), z*.844)
    m.xyz = [conformation(p) for p in m.xyz]
    m.joints = [(n, parent, conformation(p) if parent is not None else p)
                for n, parent, p in m.joints]
    return m


def horse_leg(m, coat, s, front, charge):
    hip = v(.215 if front else -.322, .492, .121*s)
    if not charge:
        knee = v(.21-.041*s if front else -.384+.05*s, .255, .126*s)
        ankle = knee + v(-.018*s if front else .042+.028*s, -.179)
    elif front:
        knee = v(.328, .265, .133) if s == 1 else v(.488, .434, -.134)
        ankle = v(.456, .077, .125) if s == 1 else v(.434, .244, -.132)
    else:
        knee = v(-.33, .239, .129) if s == 1 else v(-.522, .304, -.135)
        ankle = v(-.218, .103, .14) if s == 1 else v(-.634, .077, -.134)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
    shank = m.bone('Hoof' if front else 'Hock', leg, knee, s)
    bend = -.053 if front else .07
    m.loft(leg, coat, [(hip+.074*Y, .102, .093), (hip, .11 if front else .128, .108),
                       (.47*hip+.53*knee+bend*X, .079 if front else .098, .075),
                       (knee, .043, .048)], 8, FUR, knee-hip, Z)
    m.oval(shank, coat, knee, (.051, .059, .041), 6, FUR)
    m.tube(shank, coat, knee, ankle, .034, .027, 7, FUR)
    m.oval(shank, coat, ankle, (.043, .041, .043), 6, FUR)
    raised = charge and front and s < 0
    base = ankle + (v(-.046, -.052) if raised else v(.037, -.073))
    m.loft(shank, SHADOW, [(base, .059, .042), (.88*base+.12*ankle, .061, .044, DARK),
                           (.65*base+.35*ankle, .055, .043, BOOT),
                           (ankle-.007*Y, .037, .033, coat)], 8, CLOTH, ankle-base if raised else Y, X)


def destrier_leg(m, coat, s, front, charge):
    hip = v(.215 if front else -.322, .492, .121*s)
    if not charge:
        knee = v(.228-.031*s if front else -.408+.058*s, .255, .126*s)
        ankle = knee + v(-.018*s if front else .042+.028*s, -.179)
    elif front:
        knee = v(.352, .265, .133) if s == 1 else v(.519, .427, -.134)
        ankle = v(.496, .073, .125) if s == 1 else v(.461, .226, -.132)
    else:
        knee = v(-.33, .239, .129) if s == 1 else v(-.522, .304, -.135)
        ankle = v(-.215, .103, .14) if s == 1 else v(-.658, .073, -.134)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
    shank = m.bone('Hoof' if front else 'Hock', leg, knee, s)
    bend = -.036 if front else .07
    if m.detail:
        return fine.leg(m, leg, shank, hip, knee, ankle, front, charge, s, coat, bend)
    # Two loops at the carpus/hock and a blended stretch of tendon prevent
    # hard ball joints when the forelegs gather beneath the chest.
    m.loft(leg, coat, [(hip+.074*Y, .102, .093), (hip, .11 if front else .128, .108),
                       (.47*hip+.53*knee+bend*X, .079 if front else .098, .075),
                       (.22*hip+.78*knee+.28*bend*X, .049, .045),
                       (knee, .044, .049, coat, blend(leg, shank, .47)),
                       (knee+.156*(ankle-knee), .032, .036, coat, shank),
                       (knee+.696*(ankle-knee), .026, .031, coat, shank),
                       (ankle+.022*Y, .033, .045, coat, shank),
                       (ankle, .041, .039, coat, shank)], 8, FUR, ankle-hip, Z)
    raised = charge and front and s < 0
    base = ankle + (v(-.046, -.052) if raised else v(.037, -.073))
    m.loft(shank, '382d29', [(base, .061, .044), (.87*base+.13*ankle, .062, .045, '948577'),
                             (.52*base+.48*ankle, .052, .041, '766353'),
                             (.48*base+.52*ankle, .052, .04, coat),
                             (ankle+.01*Y, .039, .035, coat)], 7, CLOTH,
           ankle-base if raised else Y, X)


def barding(m, charge):
    # Withers, shoulder, and hindquarter fullness are independent of the waist.
    trim = GOLD if charge else '574433'
    lining = '2e658b' if charge else '685844'
    cloth = 'ece0c9' if charge else '948a7c'
    train = m.bone('Mantle', 0, v(-.32, .613))
    if m.detail:
        return fine.barding(m, charge, train)
    for s in SIDES:
        # Fluted edges drop lower over the haunches. Only the free end streams back.
        start = len(m.xyz)
        for j in range(23):
            t = j/22
            x = .32-.79*t
            fold = sin(4*tau*t) + .43*cos(7*tau*t)
            z = .224+.024*cos(1.43*tau*t)
            hem = .29-.084*t-.043*cos(1.33*tau*t)+.009*fold
            if charge:
                hem += .127*t**5+.082*fold*t + .045*cos(3.24*tau*t)
            for h, shade in ((0, trim), (.023, lining), (.133, lining), (.146, trim), (.158, cloth),
                             (.44, cloth), (.73, cloth), (.91, cloth), (1, cloth)):
                end = x-(.34 if charge else .035)*t**2*(1-h)
                wave = sin(4*tau*t+1.23*h) + .43*cos(7*tau*t+1.8*h)
                attach = blend(0, train, max(0, (t-.67)*3)*(1-h))
                width = (z+.035*(1-h)+(.047*wave if charge else .017*wave)*(1-h)**1.37)*(1-h**12)
                m.point(attach, v(end, hem*(1-h)+(.688-.026*sin(t*3))*h, s*width),
                        shade, CLOTH if charge else MAIL)
            if j:
                for k in range(8):
                    a = start+(j-1)*9+k
                    b, c, d = a+1, a+9, a+10
                    if s == 1:
                        m.tris.extend([(a, b, d), (a, d, c)])
                    else:
                        m.tris.extend([(a, d, b), (a, c, d)])
        if charge:
            m.tube(0, 'c5893d', v(-.337, .441, .174*s), v(-.337, .441, .279*s),
                   .069, .045, 10, METAL)
            m.sun(0, v(-.337, .441, .279*s), Z*s, .135, rays=12)
        else:
            # Croup harness tied to the same panels as the mail it rides on.
            fasteners = []
            for path in ([10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21],
                         [18, 19, 20, 21, 22]):
                points = []
                for i, j in enumerate(path):
                    h = 7-(i*4/(len(path)-1)) if path[0] == 18 else 7-(i*2/(len(path)-1))
                    a = start+9*j+int(h)
                    t = h-int(h)
                    p = (1-t)*m.xyz[a]+t*m.xyz[a+1]+.009*s*Z
                    bone = blend(0, train, max(0, (j/22-.67)*3)*(1-h/8))
                    points.append((p,.016,.009,'684b36',bone))
                    if j in (14, 17, 21):
                        fasteners.append((p, bone))
                m.loft(0, BELT, points, 5, LEATHER, -X-.46*Y, Y)
            for p, bone in fasteners:
                m.tube(bone, 'bd996b', p, p+.019*s*Z, .012, .008, 5, METAL)
        # A continuous overlaid breast strap, buckle and rivets.
        strap = [v(.048, .672, .224*s), v(.16, .578, .255*s), v(.305, .53, .257*s),
                 v(.377, .502, .156*s), v(.416, .488)]
        for a, b in zip(strap, strap[1:]):
            m.tube(0, GOLD if charge else '59402c', a, b, .023 if charge else .014,
                   n=6, finish=METAL if charge else LEATHER)
        for p in (strap[2],strap[3]):
            m.tube(0, BRONZE, p, p+.027*s*Z, .032, .027, 8, METAL)
            m.tube(0, trim, p+.026*s*Z, p+.036*s*Z, .016, .013, 6, METAL)
    m.loft(0, BOOT, [(v(-.062, .61), .235, .204), (v(-.071, .698), .204, .163, BELT),
                     (v(-.071, .731), .153, .123)], 10)
    m.loft(0, cloth, [(v(.222, .348), .123, .142, trim),
                      (v(.222, .488), .171, .18), (v(.204, .637), .141, .155)],
           12, CLOTH if charge else MAIL)
    m.tube(0, trim, v(.39, .49), v(.43, .49), .041, .03, 9, METAL)
    m.sun(0, v(.43, .491), X, .048)


def horse_head(m, charge, coat, mane, trim):
    neck = m.bone('Neck', 0, v(.232, .564))
    if m.detail:
        return fine.horse(m, neck, charge, coat, mane, trim)
    m.loft(neck, coat if charge else '786b5d',
           [(v(.212, .513), .126, .141, coat, 0), (v(.238, .644), .174, .148),
            (v(.292, .796), .164, .129), (v(.366, .922), .131, .106),
            (v(.436, .979), .088, .089)], 10, FUR if charge else MAIL)
    if charge:
        for i in range(11):
            root = v(.354-.018*i, .986-.023*i, .038*sin(i))
            m.vane(neck, root+.041*X, root+v(-.234+.026*sin(2*i), -.036-.042*cos(i), .093*sin(i)),
                   .05, Y+.5*Z, mane, IVORY, FUR, .97)
    head = m.bone('Rein', neck, v(.398, .912))
    muzzle = v(.648, .716) if charge else v(.607, .724)
    bit = muzzle+v(-.036, .034)
    eye = v(.506, .914)
    m.loft(head, coat, [(v(.357, .94), .086, .091), (v(.431, .902), .129, .111),
                        (eye, .102, .092), (.48*eye+.52*muzzle, .066, .068),
                        (muzzle, .073, .082, '686064'), (muzzle+v(.025, -.044), .051, .059, DARK)],
           9, FUR, X-Y, Z)
    m.tube(head, '604733', bit, bit+v(.019, -.027), .087, .09, 10, LEATHER)
    for s in SIDES:
        ear = v(.409, .973, .052*s)
        m.loft(head, coat, [(ear, .041, .033), (ear+v(.018,.064,.017*s), .028,.03),
                            (ear+v(.043,.115,.023*s), .004, .003, BOOT)], 6, FUR)
        m.vane(head, ear+.032*X, ear+v(.041,.107,.026*s), .019, X, BOOT, '937059', FUR, .61)
        cheek = v(.439, .872, s*.117)
        m.tube(head, '533e2a', ear, cheek, .013, .011, 6, LEATHER)
        m.tube(head, '533e2a', cheek, bit+s*.079*Z, .012, .01, 6, LEATHER)
        m.tube(head, BELT, v(.371, .957, .081*s), v(.458, .806, .095*s), .011, finish=LEATHER)
        m.tube(head, trim, cheek, cheek+.014*s*Z, .019, .015, 6, METAL)
        m.oval(head, SHADOW, eye+s*.1*Z, (.021, .017, .011), 6)
        m.vane(head, eye+v(.037,-.005,s*.087), eye+v(-.054,.041,s*.105),
               .019, Z*s, coat, coat, FUR, .75)
        m.oval(head, SHADOW, muzzle+v(.048, .012, s*.049), (.016, .026, .016), 6)
        m.tube(head, trim, bit+s*.076*Z, bit+s*.105*Z, .025, .023, 7, METAL)
    if charge:
        m.sun(head, v(.532, .991), X+.45*Y, .055)
    else:
        m.loft(head, '89817b', [(v(.426, 1.001), .105, .055, trim),
                                (v(.537, .956), .087, .047),
                                (v(.574, .907), .046, .034),
                                (muzzle+v(.032, .073), .065, .038),
                                (muzzle+v(.03, .065), .067, .039, trim)], 10, METAL, X-Y, Z)
        for s in SIDES:
            m.vane(head, v(.475, 1.023, s*.092), v(.456, .835, s*.113),
                   .046, s*Z, STEEL, trim, METAL, .34)
            for i in range(5):
                p = v(.557+.023*i, .969-.043*i, s*(.06-.009*sin(i)))
                m.oval(head, trim, p, (.008,.009,.009), 5, METAL)
    return head, bit


def knight(m, charge, plate, trim, bridle, bit):
    seat = v(-.082, .721)
    rider = m.bone('Rider', 0, seat)
    lean = .146 if charge else .024
    shoulder = seat+v(lean, .271 if charge else .334)
    throat = shoulder+v(.018, .06)
    helm = m.bone('Skull', rider, throat)
    if m.detail:
        return fine.knight(m, rider, helm, seat, shoulder, throat, charge, plate, trim, bridle, bit)
    m.loft(rider, plate, [(seat-.024*Y, .113, .132, DARK), (seat+.041*Y, .117, .132, trim),
                          (seat+v(.28*lean, .107), .083, .102),
                          (seat+v(.44*lean, .14), .098, .117, trim),
                          (seat+v(.45*lean, .15), .099, .12, DARK),
                          (shoulder+v(-.021,-.078), .118, .14),
                          (shoulder+v(-.003, -.033), .107, .146),
                          (shoulder, .087, .13),
                          (throat, .077, .084, trim)], 10, METAL)
    m.tube(rider, BOOT, seat+v(.23*lean, .082), seat+v(.29*lean, .108), .113, .113, 9)
    m.sun(rider, shoulder+v(.109, -.054), X, .056)
    if charge:
        mantle = m.bone('Mantle', rider, throat, label='cape')
        for s in SIDES:
            m.loft(mantle, '285875', [(throat+v(-.569, -.207, .19*s), .021, .112, trim),
                                      (throat+v(-.472, -.155, .174*s), .034, .16),
                                      (throat+v(-.29, -.103, .139*s), .041, .133),
                                      (throat+v(-.066, -.009, .043*s), .051, .094)],
                   8, TEAM, X, Y, .19)
    # Inclined visor and a recessed, narrow sight slit under a reinforced brow.
    m.loft(helm, plate, [(throat-.021*Y, .089, .081, trim), (throat, .071, .063, DARK),
                         (throat+v(.029, .017), .076, .069, trim),
                         (throat+v(.031, .073), .086, .071),
                         (throat+v(.019, .078), .082, .07, SHADOW),
                         (throat+v(.019, .088), .082, .07, SHADOW),
                         (throat+v(.02, .091), .091, .076, trim),
                         (throat+v(.016, .106), .088, .074),
                         (throat+v(.01, .14), .069, .067),
                         (throat+v(.008, .166), .03 if charge else .069, .036 if charge else .067, trim)],
           12, METAL)
    m.vane(helm, throat+v(.113, .106), throat+v(.104, .012), .007, X, trim, plate, METAL)
    for s in SIDES:
        for row in range(2 if not charge else 1):
            for i in range(3):
                a = .22+.226*i
                p = throat+v(.023+.087*cos(a)-.003*row, .066-.014*row, s*.073*sin(a))
                m.spike(helm, SHADOW, p, p-.011*Y, .004, CLOTH, 4)
    if charge:
        disk = throat+v(-.058, .126)
        m.tube(helm, BRONZE, disk-.018*X, disk+.018*X, .096, .096, 12, METAL)
        m.tube(helm, GOLD, disk+.018*X, disk+.036*X, .088, .081, 12, METAL)
        for i in range(13):
            a = -.16+.29*i
            d = cos(a)*Z+sin(a)*Y
            m.vane(helm, disk+.077*d, disk+(.18 if i%2 else .15)*d,
                   .021, X+.93*(sin(a)*Z-cos(a)*Y), GOLD, EDGE, METAL, .97)
    for s in SIDES:
        knee = seat+v(.143, -.156, .29*s)
        foot = seat+v(.082, -.384, .307*s)
        m.loft(0, plate, [(seat+.102*s*Z, .084, .079),
                           (.63*seat+.37*knee+.06*s*Z, .088, .078, trim),
                           (knee,.062,.064)], 7, METAL, knee-seat, X)
        m.loft(0, plate, [(foot,.041,.039, trim), (foot+.042*Y,.039,.037),
                          (.47*foot+.53*knee,.052,.049), (knee,.054,.052,trim)], 8, METAL)
        m.oval(0, plate, knee, (.065, .072, .054), 7, METAL)
        m.oval(0, plate, foot+.035*X, (.093, .045, .045), 7, METAL)
        m.tube(0, trim, foot+v(.06, -.037, -.051), foot+v(.06, -.037, .051), .016, n=5, finish=METAL)
        m.tube(0, BELT, seat+v(.038, -.053, .221*s), foot+v(.063, -.031, .051*s), .014, n=5)
        hinge = shoulder+.134*s*Z
        elbow = hinge+v(-.081 if charge and s == 1 else -.006, -.151, s*.052)
        grasp = elbow+v(.15, .023 if charge else .057, .045*s if s==1 else .131)
        arm = m.bone('Arm', rider, hinge, s) if s == 1 else rider
        m.tube(arm, DARK, hinge, elbow, .058, .046, 7, MAIL)
        for i in range(3):
            p = hinge+(.31-.17*i)*(elbow-hinge)
            w = .071+.008*i
            m.loft(arm, plate, [(p-.036*Y, w, w*.91, trim), (p-.028*Y, w, w*.92),
                                (p+(.044 if i==2 else .003)*Y, w*.79, w*.78),
                                (p+(.059 if i==2 else .016)*Y, w*.52, w*.54)], 7, METAL)
        m.oval(arm, trim, elbow, (.056, .064, .052), 6, METAL)
        m.tube(arm, plate, elbow, grasp, .053, .034, 7, METAL)
        m.oval(arm, DARK, grasp, (.043, .048, .038), 7, METAL)
        for i in range(4):
            p = grasp+v(.024,.024-.016*i,s*.012)
            m.tube(arm, plate, p-.014*s*Z, p+.028*s*Z, .009, .008, 4, METAL)
        if s == 1:
            lance(m, arm, grasp, charge, trim)
        else:
            for z in SIDES:
                end = bit+.094*z*Z
                sag = .51*grasp+.49*end+v(0, -.076, .168*z)
                m.loft(arm, '503322', [(grasp, .009, .007),
                       (sag, .009, .007, '503322', blend(arm, bridle, .49)),
                       (end, .009, .007, '503322', bridle)], 4, LEATHER, end-grasp, Y)


def lance(m, arm, grip, charge, trim):
    # The two wrists reach the same striking angle from different guard positions.
    joint = m.bone('Couch' if charge else 'Joust', arm, grip)
    angle = -.136 if charge else 1.516
    axis = cos(angle)*X+sin(angle)*Y
    reach = 1.553 if charge else 1.191
    rear = -.573 if charge else -.741
    butt = grip+rear*axis
    tip = grip+reach*axis
    m.tube(joint, '735138', butt, tip, .022, .012, 8, TIMBER)
    m.tube(joint, trim, grip+.059*axis, grip+.149*axis, .041, .023, 8, METAL)
    m.tube(joint, trim, butt-.061*axis, butt+.04*axis, .019, .037, 7, METAL)
    m.tube(joint, trim, tip-.082*axis, tip, .025, .023, 7, METAL)
    m.spike(joint, PALE, tip, tip+.201*axis, .029, METAL, 4)
    if charge:
        for i in range(5):
            a = grip+axis*(.168+.094*i)
            m.tube(joint, trim, a, a+.025*axis, .023, .021, 7, METAL)
    else:
        pos = tip-.044*axis
        flag = m.bone('Pennon', joint, pos)
        m.vane(flag, pos+.024*X, pos-v(.382, .13), .078, Z, BLUE, BLUE, TEAM, .51)
