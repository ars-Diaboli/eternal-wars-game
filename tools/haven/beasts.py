"""Lions, horses, and the mounted orders. Joint positions are in battle space."""
from math import cos, sin, tau

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LINEN, MAIL, METAL, PALE, SHADOW, SIDES, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, v)
from wings import wings

TIMBER, LEATHER = 6, 7


def barrel(m, coat, sections):
    m.loft(0, coat, [(v(x, y), ry, rz) for x, y, ry, rz in sections],
           12, FUR, axis=X, across=Y)


def tail(m, brush, horse):
    root = v(-.40, .657) if horse else v(-.394, .494)
    tail = m.bone('Tail', 0, root)
    flowing = m.name in ('champion', 'royal-griffin')
    tuft = v(-.704 if flowing else -.572, .365 if flowing else .247)
    if horse:
        for i in range(-4, 5):
            bow = tuft + v(.011*i, .022*i, .022*i)
            end = bow + v(-.156 if flowing else .035, -.143, -.014*i)
            m.vane(tail, root, bow-.075*Y, .075, Z, brush, brush, FUR, .56)
            m.vane(tail, bow+.112*Y, end, .048, Z, brush, LINEN, FUR, .8)
    else:
        m.loft(tail, WOOD, [(root, .038, .035), (v(-.479, .426), .027, .027),
                            (tuft+v(.045, .023), .024, .023), (tuft, .03, .03)],
               7, FUR, -X-Y, Z)
        for i in range(-3, 4):
            m.vane(tail, tuft+.032*X, tuft+v(-.087+.021*i, -.166, i*.02),
                   .046, Z, brush, WOOD, FUR, .5)


def griffin(name):
    m = Skin(name, 1.75)
    royal = name == 'royal-griffin'
    tawny = 'd49d58' if royal else 'bf7f40'
    down, quill = (IVORY, 'fff3d4') if royal else ('827060', 'bcb2a5')
    barrel(m, tawny, [(-.45, .45, .059, .082), (-.376, .441, .16, .15),
                      (-.237, .461, .16, .176), (-.124, .47, .128, .15),
                      (.105, .463, .206, .19), (.232, .48, .182, .187), (.302, .51, .106, .119)])
    plume_tail(m, royal, tawny)
    neck = m.bone('Neck', 0, v(.17, .50))
    m.loft(neck, down, [(v(.19, .29), .10, .097, down, 0),
                        (v(.22, .45), .20, .204, down, 0),
                        (v(.218, .594), .217, .196, down, blend(0, neck, .37)),
                        (v(.245, .722), .143, .143), (v(.266, .852), .136, .133, quill),
                        (v(.302, .923), .11, .117, quill)], 12, FUR)
    for row in range(2 if royal else 3):
        count = 15 if row == 0 else 17
        for i in range(count):
            a = tau*(i+.5*row)/count
            d = v(cos(a), 0, sin(a))
            r = (.122, .172, .185)[row]
            start = v(.26-.025*row, .867-.114*row)+r*d
            end = v(.18-.02*row, .68-.13*row+.022*sin(4*a)+.035*cos(a)) + (.196+.024*row)*d
            m.vane(neck if row < 2 else 0, start, end, .048+.007*row,
                   d, down, quill if i%3 else (LINEN if royal else 'a2866c'), FUR, .57)
    if royal:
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
    eagle(m, neck, royal, down, quill)
    for s in SIDES:
        lion_leg(m, s, tawny)
        talon(m, s, royal and s == 1, down, quill)
    wings(m, 0, False)
    return m


def plume_tail(m, royal, tawny):
    base = v(-.401, .47)
    joint = m.bone('Tail', 0, base)
    tuft = v(-.707 if royal else -.584, .291, .041)
    m.loft(joint, tawny, [(base, .042, .042), (v(-.477, .357), .027, .027),
                          (tuft+.064*X, .023, .023), (tuft, .041, .039)], 7, FUR, -X-Y, Z)
    for i in range(9):
        a = i*tau/9
        start = tuft+v(.054, .023*sin(a), .021*cos(a))
        end = tuft+v(-.127+.061*sin(a), -.208+.037*cos(2*a), .066*cos(a))
        m.vane(joint, start, end, .049, Z-.44*X, tawny, LINEN if royal else '635042', FUR, .82)


def eagle(m, neck, royal, down, quill):
    head = m.bone('Skull', neck, v(.282, .87))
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
        m.oval(head, SHADOW, eye, (.044, .027, .013), 7)
        m.oval(head, 'd48d32', eye+v(.004, 0, .012*s), (.015, .018, .008), 7)
        m.oval(head, SHADOW, eye+v(.008, 0, .019*s), (.008, .011, .005), 5)
        m.oval(head, SHADOW, v(.468, .886, .048*s), (.012, .006, .004), 5)
        m.vane(head, v(.444, .896, .087*s), v(.257, .989, .127*s), .026, Z*s, down, quill, FUR, .46)
        for i in range(8):
            base = v(.392, .966-i*.014, (.079+.006*i)*s)
            end = v(.064-.026*sin(i), 1.038-.035*i, (.085+.015*i)*s)
            m.vane(head, base, end, .032, s*Z, quill, 'dfb767' if royal else '735239', FUR, .64)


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


def talon(m, s, lifted, down, quill):
    root = v(.191, .518, .14*s)
    wrist = v(.374 if lifted else .233+.084*s, .345 if lifted else .205, .177*s)
    palm = wrist + (v(.156, .083) if lifted else v(.072, -.152))
    arm = m.bone('Talon', 0, root, s)
    hand = m.bone('Toe', arm, wrist, s)
    m.loft(arm, down, [(wrist, .049, .043), (.68*wrist+.32*root, .091, .088),
                       (root-.046*Y, .118, .097), (root+.083*Y, .062, .069)], 9, FUR)
    for i in range(7):
        d = v(cos(tau*i/7), 0, sin(tau*i/7))
        m.vane(arm, root+.086*d, wrist+.074*d-.03*Y, .047, d, quill, down, FUR, .76)
    m.tube(hand, 'a66c34', wrist+.018*Y, palm, .039, .033, 8)
    if m.name == 'griffin':
        m.tube(hand, BLUE, wrist, wrist+.228*(palm-wrist), .049, .045, 7, TEAM)
    for t in (.26, .39, .52, .65, .78):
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


def rider(name):
    m = Skin(name, 1.65)
    charge = name == 'champion'
    coat = 'e7deca' if charge else '8e7d6d'
    mane = 'd8c6a9' if charge else 'b2a898'
    trim, plate = ('d1a353', '958d80') if charge else ('a2937f', '807c77')
    barrel(m, coat, [(-.451, .537, .076, .097), (-.376, .509, .191, .162),
                     (-.195, .488, .162, .162), (.021, .468, .188, .178),
                     (.198, .493, .195, .191), (.282, .499, .149, .151), (.349, .501, .108, .096)])
    tail(m, mane, True)
    for s in SIDES:
        horse_leg(m, coat, s, False, charge)
        horse_leg(m, coat, s, True, charge)
    barding(m, charge)
    bridle, bit = horse_head(m, charge, coat, mane, trim)
    knight(m, charge, plate, trim, bridle, bit)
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


def barding(m, charge):
    # Withers, shoulder, and hindquarter fullness are independent of the waist.
    trim = GOLD if charge else '574433'
    lining = '365e76' if charge else '685844'
    cloth = IVORY if charge else '736759'
    train = m.bone('Mantle', 0, v(-.32, .613))
    for s in SIDES:
        # Fluted edges drop lower over the haunches. Only the free end streams back.
        start = len(m.xyz)
        for j in range(23):
            t = j/22
            x = .32-.79*t
            fold = sin(4*tau*t) + .43*cos(7*tau*t)
            z = .232+.022*cos(1.43*tau*t)
            hem = .329-.101*t-.033*cos(1.33*tau*t)+.014*fold
            if charge:
                hem += .146*t**5+.05*fold*t
            for h, shade in ((0, trim), (.023, lining), (.133, lining), (.146, trim), (.158, cloth),
                             (.44, cloth), (.73, cloth), (.91, cloth), (1, cloth)):
                end = x-(.307 if charge else .012)*t**2*(1-h)
                attach = blend(0, train, max(0, (t-.67)*3)*(1-h))
                width = (z+.033*(1-h)+(.038*fold if charge else .016*fold)*(1-h)**2)*(1-h**23)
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
    m.loft(neck, coat if charge else '786b5d',
           [(v(.212, .513), .126, .141, coat, 0), (v(.238, .644), .174, .148),
            (v(.292, .796), .164, .129), (v(.366, .922), .131, .106),
            (v(.436, .979), .088, .089)], 10, FUR if charge else MAIL)
    if charge:
        for i in range(11):
            root = v(.304-.017*i, .987-.026*i, .032*sin(i))
            m.vane(neck, root+.041*X, root+v(-.189+.028*sin(2*i), -.06-.028*cos(i), .085*sin(i)),
                   .046, Z, mane, IVORY, FUR, .78)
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
    lean = .116 if charge else .011
    shoulder = seat+v(lean, .279 if charge else .307)
    throat = shoulder+v(.018, .06)
    helm = m.bone('Skull', rider, throat)
    m.loft(rider, plate, [(seat-.024*Y, .113, .132, DARK), (seat+.041*Y, .117, .132, trim),
                          (seat+v(.28*lean, .107), .083, .102),
                          (shoulder-.071*Y, .116, .14), (shoulder, .103, .142),
                          (throat, .084, .096, trim)], 10, METAL)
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
    m.loft(helm, plate, [(throat-.021*Y, .098, .084, trim), (throat, .08, .069, DARK),
                         (throat+v(.021, .017), .079, .072, trim),
                         (throat+v(.022, .081), .089, .073),
                         (throat+v(.018, .086), .082, .07, SHADOW),
                         (throat+v(.018, .095), .082, .07, SHADOW),
                         (throat+v(.019, .098), .091, .076, trim),
                         (throat+v(.016, .106), .088, .074),
                         (throat+v(.01, .14), .069, .067),
                         (throat+v(.008, .159), .04 if charge else .069, .046 if charge else .067, trim)],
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
        for i in range(11):
            a = -.19+.35*i
            d = cos(a)*Z+sin(a)*Y
            m.vane(helm, disk+.077*d, disk+(.172 if i%2 else .142)*d,
                   .017, X, GOLD, EDGE, METAL, .62)
    for s in SIDES:
        knee = seat+v(.136, -.138, .289*s)
        foot = seat+v(.067, -.355, .298*s)
        m.tube(0, plate, seat+.102*s*Z, knee, .084, .062, 7, METAL)
        m.loft(0, plate, [(foot,.041,.039, trim), (foot+.042*Y,.039,.037),
                          (.47*foot+.53*knee,.052,.049), (knee,.054,.052,trim)], 8, METAL)
        m.oval(0, trim, knee, (.069, .081, .06), 7, METAL)
        m.oval(0, DARK, foot+.035*X, (.088, .048, .042), 7)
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
                                (p+(.059 if i==2 else .02)*Y, w*.55, w*.58)], 8, METAL)
        m.oval(arm, trim, elbow, (.056, .064, .052), 6, METAL)
        m.tube(arm, plate, elbow, grasp, .053, .034, 7, METAL)
        m.oval(arm, DARK, grasp, (.043, .048, .038), 7, METAL)
        for i in range(4):
            p = grasp+v(.024,.024-.016*i,s*.012)
            m.tube(arm, plate, p-.014*s*Z, p+.028*s*Z, .009, .008, 5, METAL)
        if s == 1:
            lance(m, arm, grasp, charge, trim)
        else:
            for z in SIDES:
                m.tube(arm, BOOT, grasp, bit+.094*z*Z, .008, n=4, tip=bridle)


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
        for i in range(6):
            a = grip+axis*(.168+.094*i)
            m.tube(joint, trim, a, a+.025*axis, .023, .021, 7, METAL)
    else:
        pos = tip-.044*axis
        flag = m.bone('Pennon', joint, pos)
        m.vane(flag, pos+.024*X, pos-v(.382, .13), .078, Z, BLUE, BLUE, TEAM, .51)
