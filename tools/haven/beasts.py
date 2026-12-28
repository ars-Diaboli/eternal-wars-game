"""Lions, horses, and the mounted orders. Joint positions are in battle space."""
from math import cos, sin, tau

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LINEN, MAIL, METAL, PALE, SHADOW, SIDES, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, v)
from wings import wings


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
    tail(m, LINEN if royal else BELT, False)
    neck = m.bone('Neck', 0, v(.17, .50))
    m.loft(neck, down, [(v(.19, .29), .10, .097, down, 0),
                        (v(.22, .45), .20, .204, down, 0),
                        (v(.218, .594), .217, .196, down, blend(0, neck, .37)),
                        (v(.245, .722), .143, .143), (v(.266, .852), .136, .133, quill),
                        (v(.302, .923), .11, .117, quill)], 12, FUR)
    for i in range(13):
        d = v(cos(tau*i/13), 0, sin(tau*i/13))
        m.vane(neck, v(.26, .843)+.098*d, v(.198, .59)+.226*d, .051,
               d, down, quill, FUR, .49)
        if not royal:
            m.vane(0, v(.226, .633)+.16*d, v(.19, .339)+.198*d, .065,
                   d, quill, down, FUR, .7)
    if royal:
        m.loft(0, IVORY, [(v(.306, .242), .156, .031, BLUE),
                          (v(.33, .322), .143, .189, BLUE),
                          (v(.33, .348), .142, .194),
                          (v(.315, .565), .124, .191)], 16, folds=.13)
        m.loft(0, '235581', [(v(.223, .422), .242, .209, GOLD),
                             (v(.225, .448), .247, .214), (v(.226, .611), .222, .205),
                             (v(.226, .635), .215, .198, GOLD)], 12, METAL)
        m.tube(0, BRONZE, v(.428, .523), v(.475, .523), .074, .059, 9, METAL)
        m.sun(0, v(.475, .523), X, .128)
        for s in SIDES:
            m.vane(0, v(.213, .6, .212*s), v(.229, .374, .222*s),
                   .06, s*Z, BLUE, BLUE, TEAM)
    eagle(m, neck, royal, down, quill)
    for s in SIDES:
        lion_leg(m, s, tawny)
        talon(m, s, royal and s == 1, down, quill)
    wings(m, 0, False)
    return m


def eagle(m, neck, royal, down, quill):
    head = m.bone('Skull', neck, v(.282, .87))
    m.loft(head, quill, [(v(.147, .868), .076, .092), (v(.242, .88), .132, .131),
                         (v(.365, .895), .11, .115), (v(.431, .885), .078, .077),
                         (v(.456, .865), .045, .044)], 10, FUR, X, Y)
    # A hooked rapacious beak with a dark, separate lower mandible.
    m.loft(head, GOLD, [(v(.397, .883), .063, .079), (v(.462, .881), .043, .059),
                        (v(.512, .865), .036, .038), (v(.535, .843), .024, .023),
                        (v(.541, .804), .006, .007, BOOT)], 8, METAL, X-.65*Y, Z)
    jaw = m.bone('Jaw', head, v(.39, .843))
    m.loft(jaw, BRONZE, [(v(.369, .826), .046, .072), (v(.447, .808), .025, .049),
                         (v(.497, .781), .013, .018)], 7, CLOTH, X, Y)
    m.tube(jaw, '682826', v(.401, .841), v(.495, .798), .043, .015)
    for s in SIDES:
        eye = v(.387, .914, s*.104)
        m.oval(head, SHADOW, eye, (.039, .035, .019), 7)
        m.oval(head, 'ffb92c', eye+v(.004, -.003, .014*s), (.02, .024, .014), 7)
        m.oval(head, SHADOW, eye+v(.01, 0, .024*s), (.008, .015, .008), 5)
        m.tube(head, quill, v(.44, .923, .085*s), v(.321, .965, .106*s), .021, .034, 6, FUR)
        for i in range(5):
            base = v(.34, .934-i*.022, .104*s)
            end = v(.098-.021*i, 1.073-.064*i, (.096+.017*i)*s)
            m.vane(head, base, end, .041, s*Z, quill, GOLD if royal else down, FUR, .64)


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
    wrist = v(.31 if lifted else .20+.066*s, .329 if lifted else .205, .172*s)
    palm = wrist + (v(.154, .065) if lifted else v(.051, -.152))
    arm = m.bone('Talon', 0, root, s)
    hand = m.bone('Toe', arm, wrist, s)
    m.loft(arm, down, [(wrist, .049, .043), (.68*wrist+.32*root, .091, .088),
                       (root-.046*Y, .118, .097), (root+.083*Y, .062, .069)], 9, FUR)
    for i in range(7):
        d = v(cos(tau*i/7), 0, sin(tau*i/7))
        m.vane(arm, root+.086*d, wrist+.074*d-.03*Y, .047, d, quill, down, FUR, .76)
    m.tube(hand, 'c88335', wrist+.018*Y, palm, .039, .031, 7)
    if m.name == 'griffin':
        m.tube(hand, BLUE, wrist, wrist+.228*(palm-wrist), .049, .045, 7, TEAM)
    for t in (.26, .48, .69):
        p = wrist+t*(palm-wrist)
        m.tube(hand, GOLD, p, p+.076*(palm-wrist), .041, .041)
    m.oval(hand, BRONZE, palm, (.057, .055, .061), 7)
    for i in range(-1, 2):
        end = palm + (v(-.012, .077, .055*i) if lifted else v(.082-.021*abs(i), -.016, .062*i))
        tip = end + (v(-.071, -.019, -.027*i) if lifted else v(.061, -.036, .013*i))
        m.tube(hand, GOLD, palm, end, .03, .025)
        m.spike(hand, SHADOW, end, tip, .029, CLOTH)
    m.spike(hand, SHADOW, palm, palm+v(-.071, -.042), .021, CLOTH)


def rider(name):
    m = Skin(name, 1.65)
    charge = name == 'champion'
    coat = 'faf1e1' if charge else '828185'
    mane = IVORY if charge else 'b2a898'
    trim, plate = (GOLD, 'c5b99c') if charge else (STEEL, '8691a3')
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
    trim = GOLD if charge else BELT
    lining = '39739a' if charge else '434553'
    cloth = IVORY if charge else '5d6267'
    train = m.bone('Mantle', 0, v(-.32, .613))
    for s in SIDES:
        # Fluted edges drop lower over the haunches. Only the free end streams back.
        start = len(m.xyz)
        for j in range(13):
            t = j/12
            x = .32-.79*t
            z = .258+.011*cos(3*tau*t)
            hem = .314-.084*t-.043*cos(1.33*tau*t)
            if charge:
                hem += .087*t**5
            for h, shade in ((0, trim), (.034, lining), (.151, lining), (.173, trim), (.19, cloth),
                             (.62, cloth), (.91, cloth), (1, cloth)):
                end = x-(.266 if charge else .011)*t**3*(1-h)
                attach = blend(0, train, max(0, (t-.67)*3)*(1-h))
                width = (z+.014*(1-h))*(1-h**23)
                m.point(attach, v(end, hem*(1-h)+(.688-.026*sin(t*3))*h, s*width),
                        shade, CLOTH if charge else MAIL)
            if j:
                for k in range(7):
                    a = start+(j-1)*8+k
                    b, c, d = a+1, a+8, a+9
                    if s == 1:
                        m.tris.extend([(a, b, d), (a, d, c)])
                    else:
                        m.tris.extend([(a, d, b), (a, c, d)])
        if charge:
            m.tube(0, 'c5893d', v(-.337, .441, .174*s), v(-.337, .441, .279*s),
                   .069, .045, 10, METAL)
            m.sun(0, v(-.337, .441, .279*s), Z*s, .135, rays=12)
        m.tube(0, trim, v(.102, .681, .16*s), v(.398, .494, .054*s), .036, .031)
        m.tube(0, trim, v(.306, .582, .065*s), v(.306, .582, .173*s), .034, .032, 6, METAL)
        m.sun(0, v(.306, .582, .173*s), s*Z, .052)
    m.loft(0, BOOT, [(v(-.062, .61), .235, .204), (v(-.071, .698), .204, .163, BELT),
                     (v(-.071, .731), .153, .123)], 10)
    m.loft(0, cloth, [(v(.222, .348), .123, .142, trim),
                      (v(.222, .488), .171, .18), (v(.204, .637), .141, .155)],
           12, CLOTH if charge else MAIL)
    m.sun(0, v(.396, .491), X, .062)


def horse_head(m, charge, coat, mane, trim):
    neck = m.bone('Neck', 0, v(.232, .564))
    m.loft(neck, coat if charge else '656875',
           [(v(.212, .513), .126, .141, coat, 0), (v(.238, .644), .174, .148),
            (v(.292, .796), .164, .129), (v(.366, .922), .131, .106),
            (v(.436, .979), .088, .089)], 10, FUR if charge else MAIL)
    for i in range(9):
        root = v(.304-.022*i, .979-.031*i, .016*sin(i))
        m.vane(neck, root+.041*X, root+v(-.221 if charge else -.129, -.081, .027*sin(i)),
               .053, Z, mane, LINEN, FUR, .78)
    head = m.bone('Rein', neck, v(.398, .912))
    muzzle = v(.648, .716) if charge else v(.607, .724)
    bit = muzzle+v(-.036, .034)
    eye = v(.506, .914)
    m.loft(head, coat, [(v(.357, .94), .086, .091), (v(.431, .902), .129, .111),
                        (eye, .102, .092), (.48*eye+.52*muzzle, .066, .068),
                        (muzzle, .073, .082, '686064'), (muzzle+v(.025, -.044), .051, .059, DARK)],
           9, FUR, X-Y, Z)
    m.tube(head, BELT, bit, bit+v(.019, -.027), .087, .09, 9)
    for s in SIDES:
        ear = v(.409, .973, .052*s)
        m.spike(head, coat, ear, ear+v(.025, .134, .035*s), .042, FUR)
        m.tube(head, BELT, ear, bit+s*.079*Z, .023, .017)
        m.tube(head, BELT, v(.371, .957, .081*s), v(.458, .806, .095*s), .017)
        m.oval(head, SHADOW, eye+s*.102*Z, (.021, .023, .015), 6)
        m.oval(head, SHADOW, muzzle+v(.048, .012, s*.049), (.016, .026, .016), 6)
        m.tube(head, trim, bit+s*.076*Z, bit+s*.105*Z, .025, .023, 7, METAL)
    if charge:
        m.sun(head, v(.532, .991), X+.45*Y, .055)
    else:
        m.loft(head, STEEL, [(v(.426, 1.001), .105, .055),
                             (v(.547, .942), .074, .04), (muzzle+v(.024, .053), .044, .034)],
               7, METAL, X-Y, Z)
    return head, bit


def knight(m, charge, plate, trim, bridle, bit):
    seat = v(-.082, .721)
    rider = m.bone('Rider', 0, seat)
    lean = .142 if charge else .011
    shoulder = seat+v(lean, .266)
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
    m.loft(helm, plate, [(throat, .083, .08, DARK),
                         (throat+v(.021, .054), .096, .09),
                         (throat+v(.019, .137), .094, .087),
                         (throat+v(.01, .174), .076, .075),
                         (throat+v(.01, .187), .063, .056)], 10, METAL)
    m.tube(helm, SHADOW, throat+v(.022, .092), throat+v(.022, .112), .098, .098, 10)
    m.tube(helm, trim, throat+v(.022, .112), throat+v(.022, .126), .105, .096, 10, METAL)
    m.vane(helm, throat+v(.126, .124), throat+v(.11, .016), .011, X, trim, plate, METAL)
    if charge:
        disk = throat+v(-.037, .186)
        m.tube(helm, GOLD, disk-.018*Z, disk+.018*Z, .08, .08, 12, METAL)
        for i in range(10):
            a = -.15+.377*i
            d = cos(a)*X+sin(a)*Y
            m.vane(helm, disk+.047*d, disk+.15*d, .022, Z, GOLD, EDGE, METAL, .21)
    for s in SIDES:
        knee = seat+v(.117, -.126, .293*s)
        foot = seat+v(.025, -.319, .298*s)
        m.tube(0, plate, seat+.102*s*Z, knee, .084, .062, 7, METAL)
        m.tube(0, plate, knee, foot, .052, .037, 7, METAL)
        m.oval(0, trim, knee, (.069, .081, .06), 7, METAL)
        m.oval(0, DARK, foot+.035*X, (.088, .048, .042), 7)
        m.tube(0, trim, foot+v(.06, -.037, -.051), foot+v(.06, -.037, .051), .016, n=5, finish=METAL)
        m.tube(0, BELT, seat+v(.038, -.053, .221*s), foot+v(.063, -.031, .051*s), .014, n=5)
        hinge = shoulder+.134*s*Z
        elbow = hinge+v(-.081 if charge and s == 1 else -.006, -.151, s*.052)
        grasp = elbow+v(.134, .022 if charge else -.014, .047*s)
        arm = m.bone('Arm', rider, hinge, s) if s == 1 else rider
        m.tube(arm, plate, hinge, elbow, .065, .049, 7, METAL)
        m.loft(arm, plate, [(hinge-.071*Y, .096, .084, trim), (hinge-.049*Y, .098, .084),
                            (hinge+.024*Y, .086, .071), (hinge+.06*Y, .047, .045)], 9, METAL)
        m.oval(arm, trim, elbow, (.056, .064, .052), 6, METAL)
        m.tube(arm, plate, elbow, grasp, .061, .041, 7, METAL)
        m.oval(arm, DARK, grasp, (.051, .053, .043), 7, METAL)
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
    m.tube(joint, WOOD, butt, tip, .031, .017, 8)
    m.tube(joint, trim, grip+.059*axis, grip+.149*axis, .071, .036, 8, METAL)
    m.tube(joint, trim, butt-.061*axis, butt+.04*axis, .019, .037, 7, METAL)
    m.tube(joint, trim, tip-.082*axis, tip, .025, .023, 7, METAL)
    m.spike(joint, PALE, tip, tip+.193*axis, .039, METAL, 4)
    if charge:
        for i in range(6):
            a = grip+axis*(.168+.094*i)
            m.tube(joint, trim, a, a+.037*axis, .033, .031, 7, METAL)
    else:
        pos = tip-.044*axis
        flag = m.bone('Pennon', joint, pos)
        m.vane(flag, pos+.024*X, pos-v(.382, .13), .078, Z, BLUE, BLUE, TEAM, .51)
