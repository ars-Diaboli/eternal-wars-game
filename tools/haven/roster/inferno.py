"""Ash-born combat skins and their wild wolf cousins, in Haven bind space."""
from math import cos, sin, tau

import numpy as np

from beasts import barrel
from roster import inferno_close as high
from skin import (BLUE, BRONZE, CLOTH, DARK, FUR, GOLD, IVORY, LIGHT, LINEN,
                  METAL, SHADOW, SIDES, STEEL, TEAM, X, Y, Z, Skin, blend, unit, v)

COAL, SLATE, COPPER = '241e2a', '463843', 'bd7544'
EMBER, FIRE, HOT = 'ff4218', 'ff9c23', 'ffdf69'
HORN, ASH, WINE = 'dbae77', '7e6970', '6e1827'


HIDE, WEB, FLESH, INLAY, BASALT = 7, 9, 10, 13, 14


def sweep(m, bone, path, radii, tones, finish, n=5, depth=1, across=Z):
    """Continuous ridged horn, lock or talon with a moving cross-section."""
    if m.detail:
        return high.curve(m, bone, path, radii, tones, finish, n*2+2, depth, across)
    start = len(m.xyz)
    for k, (p, r) in enumerate(zip(path, radii)):
        tangent = unit(path[min(k+1, len(path)-1)] - path[max(0, k-1)])
        across = unit(across - tangent*np.dot(tangent, across))
        up = np.cross(tangent, across)
        for i in range(n):
            angle = tau*i/n
            offset = r*(depth*cos(angle)*across + sin(angle)*up)
            m.point(bone, p+offset, tones[k], finish)
        if k:
            m.join(start+n*(k-1), n)
    end = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])


def hook(m, b, a, bend, tip, radius, paint=COAL, edge=SLATE, n=6):
    if m.detail:
        return high.curve(m, b, [a, bend, tip], [radius, radius*.7, .001],
                          [paint, paint, edge], HIDE, 14)
    m.tube(b, paint, a, bend, radius, radius*.66, n, METAL)
    m.spike(b, edge, bend, tip, radius*.72, LIGHT if edge in (HOT, FIRE) else METAL, n)


def flame(m, b, a, height):
    if m.detail:
        return high.fire(m, b, a, height)
    for i in (-1, 0, 1):
        m.vane(b, a+v(i*.015, -.01, .01*i), a+height*v(-.33+i*.29, 1-.34*abs(i), .28*i),
               .25*height, Z, HOT if not i else EMBER, FIRE, LIGHT, .45)


def link(m, b, p, radius, colour=STEEL, sections=8):
    if m.detail:
        return high.ring(m, b, p, radius, colour)
    start = len(m.xyz)
    for i in range(sections):
        d = X*cos(tau*i/sections)+Y*sin(tau*i/sections)
        for side in (Z, -d, -Z, d):
            m.point(b, p+radius*(d+.31*side), colour, METAL)
    for k in range(sections):
        for j in range(4):
            a, c = start+k*4, start+(k+1)%sections*4
            n = (j+1)%4
            m.tris.extend([(a+j, a+n, c+j), (c+j, a+n, c+n)])


def cracks(m, b, anchor, scale, s):
    if m.detail:
        return high.seam(m, b, anchor, anchor-scale*1.52*X, s*Z, scale*.043)
    for i in range(3):
        a = anchor+scale*v(-.51*i, .14 if i%2 else -.17, .01*s)
        p = a+scale*v(-.64, -.41 if i%2 else .41, 0)
        m.vane(b, a, p, .09*scale, s*Z, EMBER, FIRE, LIGHT)


def charger_leg(m, coat, s, front, wild):
    # Keep the original hoof and haunch centres but carry a single hide
    # from the shoulder or stifle down the long cannon bone to the fetlock.
    hip = v(.215 if front else -.322, .492, .121*s)
    knee = v(.21-.041*s if front else -.384+.05*s, .255, .126*s)
    ankle = knee + v(-.018*s if front else .042+.028*s, -.179)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
    shank = m.bone('Hoof' if front else 'Hock', leg, knee, s)
    flex = blend(leg, shank, .48)
    bend = -.026 if front else .071
    tendon = '483a3a' if wild else '493e40'
    m.loft(leg, coat, [(ankle-.01*Y, .032, .036, coat, shank),
                        (ankle+.021*Y, .039, .035, tendon, shank),
                        (.28*knee+.72*ankle, .026, .024, coat, shank),
                        (.82*knee+.18*ankle, .029, .028, coat, shank),
                        (knee, .043, .039, tendon, flex),
                        (.86*knee+.14*hip+.38*bend*X, .041, .039),
                        (.57*knee+.43*hip+X*bend, .065 if front else .086, .058),
                        (.3*knee+.7*hip+.81*bend*X, .086 if front else .123, .077),
                        (hip+.013*Y, .098 if front else .133, .092),
                        (hip+.101*Y, .106 if front else .124, .087, tendon),
                        (hip+.173*Y-.016*X, .053, .042)], 9, FUR)
    base = ankle+v(.037,-.073)
    m.loft(shank, COAL, [(base, .059, .046), (base+.013*Y, .06, .048, '81331e'),
                          (.52*base+.48*ankle, .05, .039, SLATE),
                          (ankle+.011*Y, .039, .034, coat)], 8, HIDE)
    m.tube(shank, FIRE if wild else EMBER, base, base+.008*Y, .06, .058, 9, LIGHT)
    if m.detail:
        high.charger_leg(m, leg, shank, hip, knee, ankle, front, coat, s, wild)
    if wild:
        flame(m, shank, base+v(-.046, .016, .016*s), .057)
    else:
        # Tendon highlight, continuing into a teardrop of shoulder muscle.
        m.vane(leg, hip+v(.059, .093, .065*s), knee+v(.002, .041, .033*s),
               .037, Z*s, tendon, coat, FUR, .58)
        m.oval(leg, coat, hip+v(.012, .007, .063*s), (.079, .163, .032), 9, FUR)


def horse(name, detail=False):
    wild = name == 'nightmare'
    m = Skin(name, 2.15 if wild else 1.94, detail)
    coat = '241f23' if wild else '31282a'
    barrel(m, coat, [(-.469, .57, .057, .065), (-.422, .548, .133, .127),
                     (-.351, .551, .17, .159), (-.268, .567, .136, .142),
                     (-.16, .566, .122, .138), (-.059, .535, .154, .168),
                     (.041, .523, .175, .181), (.17, .536, .19, .169),
                     (.268, .523, .179, .16), (.338, .503, .13, .113), (.363, .501, .074, .075)])
    neck = m.bone('Neck', 0, v(.23, .55))
    m.loft(neck, coat, [(v(.20, .47), .135, .125, coat, 0),
                        (v(.208, .634), .174, .148, coat, blend(0,neck,.58)),
                        (v(.235, .733), .156, .125), (v(.261, .82), .138, .104),
                        (v(.297, .911), .117, .096), (v(.351, .999), .109, .084),
                        (v(.397, 1.043), .063, .059)], 13, FUR)
    skull = m.bone('Skull', neck, v(.407, .93))
    jaw = m.bone('Jaw', skull, v(.435, .872))
    m.loft(skull, coat, [(v(.353, 1.009), .053, .063), (v(.42, .976), .101, .099),
                         (v(.461, .958), .103, .096), (v(.502, .935), .083, .091),
                         (v(.541, .881), .062, .069), (v(.585, .825), .055, .061),
                         (v(.622, .787), .062, .071, '433538'),
                         (v(.64, .754), .05, .053), (v(.648, .74), .041, .039)],
           12, FUR, X-Y, Z)
    m.loft(jaw, coat, [(v(.424, .905), .084, .083), (v(.469, .851), .078, .058),
                       (v(.537, .771), .054, .033), (v(.586, .721), .049, .029),
                       (v(.61, .707), .033, .018)], 10, FUR, X-Y, Z)
    anchor = v(-.395, .632)
    tail = m.bone('Tail', 0, anchor)
    if detail:
        high.charger(m, neck, skull, jaw, tail, coat, wild)
    for i in range(-5, 6):
        a = i*.016
        strand = (anchor+.32*a*Z, v(-.535, .571+.37*a, a),
                  v(-.627-.52*a, .432+.4*a, a), v(-.658-.76*a, .289+.43*a, a*.88),
                  v(-.723-.74*a, .173+.72*a, .62*a),
                  v(-.803-.6*a, .106+abs(a)+.045*sin(i), .39*a))
        spark = i%4 == 0
        sweep(m, tail, strand, [.036, .064, .052, .044, .025, .003],
              [COAL, SLATE, COAL, coat, WINE if spark else COAL,
               EMBER if spark else SLATE], FUR, 5, .48)
    for s in SIDES:
        for front in (False, True):
            charger_leg(m, coat, s, front, wild)
        ear = v(.38, 1.004, .056*s)
        m.spike(skull, coat, ear, ear+v(-.06, .128, .039*s), .045, FUR)
        horn = v(.461, 1.013, .055*s)
        if wild:
            path = [horn, v(.421, 1.104, .082*s), v(.336, 1.156, .119*s),
                    v(.243, 1.195, .141*s), v(.139, 1.244, .158*s), v(.031, 1.239, .166*s)]
        else:
            path = [horn, v(.478, 1.077, .079*s), v(.472, 1.123, .096*s),
                    v(.453, 1.159, .103*s), v(.425, 1.181, .116*s), v(.391, 1.186, .126*s)]
        if detail:
            high.horn(m, skull, path, [.044, .035, .029, .021, .011, .001], COAL, '604a42')
        else:
            sweep(m, skull, path, [.044, .035, .029, .021, .011, .001],
                  [COAL, '473439', COAL, '604a42', '372c30', SLATE], HIDE, 8)
        if not wild:
            for i in range(7):
                a = v(.313-.026*i, .987-.034*i, .059*s)
                q = sin(i*1.8)
                sweep(m, neck, [a, a+v(-.119, .053, .074*s), a+v(-.224, -.032, .094*s),
                              a+v(-.253, -.156, .098*s), a+v(-.297, -.149+.036*q, .105*s)],
                      [.021, .031, .029, .017, .002], [COAL, SLATE, COAL, SLATE, COAL], FUR, 6, .71)
        if not detail:
            m.oval(skull, SHADOW, v(.511, .948, .08*s), (.028, .021, .013), 7, HIDE)
            m.oval(skull, EMBER, v(.514, .946, .089*s), (.013, .009, .008), 7, LIGHT)
            m.oval(skull, SHADOW, v(.639, .799, .056*s), (.017, .014, .012))
        m.vane(skull, v(.452, .998, .089*s), v(.553, .945, .076*s), .018, Z*s,
               SLATE, COAL, FUR)
        if wild:
            m.spike(skull, IVORY, v(.593, .762, s*.052), v(.549, .66, s*.054), .021)
        m.vane(skull, v(.505, .969, .084*s), v(.665, .795, .068*s), .021, Z*s,
               '68555a', SLATE, HIDE, .5)
        m.oval(skull, coat, v(.427, .917, .071*s), (.074, .098, .036), 9, FUR)
        for i in range(8):
            root = v(.363-.026*i, .996-.031*i, (.038+.013*sin(i*1.39))*s)
            q = .039*sin(i*1.6)
            sweep(m, neck, [root, root+v(-.103, .066, s*.039),
                            root+v(-.205, .031+q, .083*s), root+v(-.253, -.054+q, .119*s),
                            root+v((-.363 if wild else -.339)+.068*sin(i*1.6), -.115+2*q, (.129-.024*cos(i))*s)],
                  [.034, .044, .039, .023, .002], [coat, '362c29', COAL, coat, SLATE], FUR, 5, .68)
            if wild and i%3 == 0:
                m.vane(neck, root+v(-.078, .116, s*.056), root+v(-.28, .057+q, .11*s),
                       .013, s*Z, EMBER, FIRE, LIGHT, .45)
        for i in range(3):
            offset = v(-.031*i, -.029*i, s*.019*i)
            m.vane(neck, v(.412, .827, .083*s)+offset, v(.227, .552, .143*s)+offset,
                   .043, s*Z, coat, SLATE, FUR, .53)
        m.vane(0, v(.119, .642, .151*s), v(.084, .388, .202*s), .037,
               s*Z, BLUE, BLUE, TEAM, .72)
        if wild:
            # Cupped tassets with an arched gold lip wrap the heavy muscles.
            for x in (-.31, .213):
                p = v(x, .523, .152*s)
                for j in range(3):
                    a = p+v(-.011*j, .061*j-.029, .017*j*s)
                    w = .153-.012*j
                    start = len(m.xyz)
                    for i in range(12):
                        t = tau*i/22
                        arch = w*cos(t)*X+.137*sin(t)*Y
                        for k, colour in enumerate((GOLD, 'a66c36', COAL, '50433c', COAL)):
                            pos = a + (1.-.071*k)*arch + (.075+.009*k)*Y*(k*.22)
                            pos += (.016+.058*sin(t)+.009*sin(k*.67))*Z*s
                            m.point(0,pos,colour,INLAY)
                        if i:
                            for l in range(4):
                                q = start+i*5+l
                                tris = [(q-5,q,q-4),(q-4,q,q+1)]
                                m.tris.extend(tris if s < 0 else [t[::-1] for t in tris])
                for i in range(-1, 2):
                    a = p+v(.091*i, .149, .055*s)
                    hook(m, 0, a, a+v(-.012, .045, .027*s), a+v(-.053, .101-.033*abs(i), .051*s),
                         .023, '715038', GOLD)
                m.vane(0, p+v(.092, .143, .075*s), p+v(.156, -.038, .046*s),
                       .013, s*Z, GOLD, COPPER, METAL, .34)
            for i in range(3):
                p = v(.203+.047*i, .612-.043*i, .15*s)
                m.vane(0, p, p+v(.158, -.17, -.152*s), .052, X, COAL, GOLD, INLAY, .75)
    if wild:
        m.loft(0, COAL, [(v(-.33, .576), .159, .206), (v(-.084, .51), .174, .194),
                          (v(.189, .532), .175, .204)], 14, INLAY, X, Y, .026)
    else:
        for s in SIDES:
            for i in range(7):
                root = v(.257-.021*i, .935-.038*i, .102*s)
                m.vane(neck, root, root+v(-.167-.052*sin(i), -.11, .048*s),
                       .031, s*Z, SLATE, COAL, FUR, .44)
    return m


def canine(name, detail=False):
    wolf = name in ('wolf', 'dire-wolf')
    dire, triple = name == 'dire-wolf', name == 'cerberus'
    heavy = dire or triple
    coat = {'wolf': '776a5d', 'dire-wolf': '332b2c', 'cerberus': '912e14',
            'hell-hound': '633529'}[name]
    ruff = ('584944' if dire else 'c5b7a4') if wolf else '392728'
    saddle = ('272327' if dire else '514844') if wolf else '3f2724'
    m = Skin(name, 1.55 if wolf else 2.25, detail)
    lift = .055 if heavy else 0
    m.loft(0, coat, [(v(-.455,.46),.065,.069), (v(-.379,.46),.15,.149),
                     (v(-.261,.471),.154,.151), (v(-.188,.493),.131,.126),
                     (v(-.094,.496),.145,.144),
                     (v(.026,.487+lift),.196+lift,.172+lift),
                     (v(.148,.482+lift),.211+lift,.196+lift),
                     (v(.25,.49+lift),.202+lift,.171+lift),
                     (v(.344,.497),.116,.123,ruff)],10,FUR,X,Y)
    tail = m.bone('Tail', 0, v(-.397, .508))
    if detail:
        high.canine(m, tail, coat, saddle, ruff, wolf, dire, triple, lift)
    if wolf:
        tip = v(-.761, .154)
        sweep(m, tail,[v(-.386,.518),v(-.512,.461),v(-.616,.342),v(-.69,.211),tip],
              [.051,.069,.081,.054,.006],[saddle,saddle,coat,ruff,saddle],FUR,7,.82)
        for i in range(5):
            root=v(-.474-.035*i,.479-.048*i,.022*cos(i*2.7))
            m.vane(tail, root, root+v(-.146,-.161+.023*sin(i),.031*cos(i)),
                   .057, Z, saddle, coat, FUR, .46)
    else:
        tip = v(-.44, .848)
        path = [v(-.381,.506),v(-.517,.478),v(-.643,.527),v(-.694,.628),
                v(-.678,.723),v(-.596,.786),v(-.51,.807),tip]
        sweep(m, tail,path,[.046,.029,.024,.021,.017,.014,.011,.002],
              [coat,ruff,coat,COAL,coat,COAL,coat,COAL],HIDE,6)
        for i,a in enumerate(path[1:-1]):
            m.spike(tail, COAL, a, a+v(-.042, .057-.004*i), .019, HIDE)
    if triple:
        flame(m, tail, tip, .165)
    for s in SIDES:
        for front in (False, True):
            hip = v(.225 if front else -.33, .495 if front else .441, s*(.166+lift if front else .113))
            knee = v(.237-.071*s if front else -.451+.067*s, .201, hip[2]+s*.04)
            ankle = knee+v((.055 if wolf else .167) if front else .035, -.146, s*.017)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
            shank = m.bone('Hoof' if front else 'Hock', leg, knee, s)
            paw = coat if wolf or triple else COAL
            bend = -.036 if front else .096
            width = 1.13 if heavy else 1
            bone = blend(leg,shank,.51)
            m.loft(leg, coat, [(ankle-.021*Y,.039,.037,paw,shank),
                        (ankle+.027*Y,.046,.039,paw,shank),
                        (.55*knee+.45*ankle,.042,.038,paw,shank),
                        (knee,.055*width,.047*width,coat,bone),
                        (.78*knee+.22*hip+.38*bend*X,.069,.052),
                        (.52*knee+.48*hip+bend*X,.07 if front else .102,.069),
                        (.28*knee+.72*hip+.62*bend*X,.098 if front else .127,.087),
                        (hip,.119*width,.087*width),
                        (hip+.081*Y-.017*X,.096,.073,saddle),
                        (hip+.129*Y-.028*X,.047,.034,saddle)], 7 if wolf else 9,FUR)
            if detail:
                high.dog_leg(m, leg, shank, hip, knee, ankle, paw, coat, front, s, wolf)
            else:
                m.oval(shank, paw, ankle+.038*X, (.092, .066, .079), 7, FUR)
                for i in range(-1, 2):
                    toe = ankle+v(.093-.018*abs(i), -.021, .046*i)
                    m.oval(shank, paw, toe, (.052, .041, .035), 5, FUR)
                    m.spike(shank, SHADOW, toe+.021*X, toe+v(.067, -.029), .017, HIDE,4)
            if not wolf:
                m.loft(leg, COAL, [(hip+v(-.042, -.171, .051*s), .052, .049),
                       (hip+v(-.033, -.047, .048*s), .113, .086),
                       (hip+v(.021, .069, .056*s), .129, .087),
                       (hip+v(.052, .109, .046*s), .081, .056)], 9, BASALT)
                if not triple:
                    for j in range(5):
                        a = hip+v(.112-.041*j, .047-.026*j, s*.094)
                        m.vane(leg, a, a+v(-.108, -.103, .059*s), .05, s*Z,
                               '733b31', COAL, BASALT, .64)
                cracks(m, leg, hip+v(.073, .013, .133*s), .11, s)
                if front:
                    m.tube(shank, BLUE, knee, knee+.34*(ankle-knee), .062, .056, 8, TEAM)
                for i in range(2):
                    a = hip+v(-.057*i, .083-.042*i, .086*s)
                    hook(m, leg, a, a+v(-.048, .04, .044*s), a+v(-.136, .082, .049*s), .037)
        if wolf:
            for i in range(6):
                root = v(.247-.055*i, .581+.028*sin(i)+lift, s*(.145+lift-.011*i))
                m.vane(0, root, root+v(-.121, -.191-.038*cos(i), .053*s),
                       .058, s*Z, saddle, ruff if i<4 else coat, FUR, .51)
        else:
            for i in range(5 if not triple else 3):
                root = v(.38-.123*i, .559+lift-.017*i, s*(.177+lift-.009*i))
                m.vane(0, root+.103*Y, root+v(-.206, -.046, .048*s),
                       .103, s*Z, '59322e', COAL, BASALT, .41)
                cracks(m, 0, root+v(-.035, .037, .046*s), .079, s)
        m.vane(0, v(.146, .633, s*(.14+lift)), v(.022, .434, s*(.217+lift)), .031,
               s*Z, BLUE, BLUE, TEAM, .8)
    for i in range(8):
        p = v(.31-.089*i, .655-.011*i+lift)
        h = (.209 if heavy else .155)-i*.012
        if wolf:
            for s in SIDES:
                m.vane(0, p+.045*s*Z, p+v(-.113, h*.22+.024*cos(i*2), .095*s), .041,
                       s*Z, coat, saddle, FUR, .37)
        else:
            hook(m, 0, p, p+v(-.047, .057), p+v(-.114, h*.75), .038)
    for side in ((-1, 0, 1) if triple else (0,)):
        dog_head(m, side, coat, ruff, wolf, dire, triple)
    return m


def dog_head(m, s, coat, ruff, wolf, dire, triple):
    base = v(.204, .535, .131*s)
    p = v(.475-.088*abs(s), (.779 if dire else .698) if wolf else .742-.186*abs(s) if triple else .508, .32*s)
    neck = m.bone('Bite', 0, base, s)
    m.loft(neck, coat, [(base-.066*X, .192, .197), (.68*base+.32*p, .197 if dire else .171, .18),
                        (.38*base+.62*p, .184 if dire else .154,.169),
                        (p-.046*X, .127, .138), (p, .112, .112)], 9, FUR, p-base, Z)
    if wolf or not triple:
        for t in SIDES:
            for i in range(7):
                a = p+v(-.109-.014*i, .128-.043*i, t*(.098+.047*sin(i*.42)))
                m.vane(neck, a, a+v(-.17+.015*i, -.075-.018*i, .067*t), .062, t*Z, coat, ruff, FUR, .48)
            if not wolf:
                for i in range(4):
                    a = base+v(.233-.091*i, .123, .036*t)
                    sweep(m, neck, [a, a+v(-.031, .076, .048*t), a+v(-.146, .132, .065*t)],
                          [.043, .033, .002], [COAL, '572f2b', SLATE], BASALT, 7)
                for i in range(3):
                    cracks(m, neck, base+v(.27-.095*i, .081-.043*i, .149*t), .104, t)
    if dire:
        m.tube(neck, 'aa8757', p-v(.141, .141), p-v(.094, .069), .207, .188, 12, INLAY)
    skull = m.bone('Skull', neck, p-.044*X, s)
    jaw = m.bone('Jaw', skull, p-.052*Y, s)
    if wolf:
        p = p+v(.006,-.041)
    def at(x, y, z=0):
        return p+v(x-.37*z*s, y-(.34 if wolf else .27)*x, z+.37*x*s)
    if m.detail:
        return high.dog_head(m, skull, jaw, neck, at, s, coat, ruff, wolf, dire, triple)
    m.loft(skull, coat, [(at(-.119, .018), .111, .123), (at(-.038, .016), .144, .146),
                         (at(.033, .023), .129, .139), (at(.091, .019), .09, .11),
                         (at(.141, .003), .063, .079), (at(.212,-.014), .049,.073,ruff),
                         (at(.267, -.029), .038, .056, ruff)], 9, FUR, X+.37*s*Z, Y)
    m.oval(skull, SHADOW, at(.265, -.001), (.036, .029, .054))
    m.loft(jaw, ruff if wolf else coat, [(at(-.005,-.073),.071,.106),
                  (at(.099,-.104),.051,.075), (at(.215,-.139),.031,.057),
                  (at(.247,-.14),.021,.038)], 7,FUR,X+.37*s*Z,Y)
    m.tube(jaw, WINE if wolf else EMBER, at(.073, -.076), at(.231, -.121), .046, .021,
           6, CLOTH if wolf else LIGHT)
    for t in SIDES:
        m.oval(skull, SHADOW, at(.104, .037, .103*t), (.029,.016,.011),5,HIDE)
        m.oval(skull, 'd4c07c' if wolf else FIRE, at(.108, .037, .111*t), (.017, .009, .008), 6, LIGHT)
        m.vane(skull, at(.128, .049, .097*t), at(.256, -.038, .063*t), .022, t*Z,
               ruff, 'c7ada2' if wolf else SLATE, HIDE, .71)
        m.vane(skull, at(.138, .021, .108*t), at(-.11, -.071, .153*t), .035, t*Z,
               ruff, coat, FUR, .95)
        for i in range(3):
            a = at(.204-.036*i, -.125+i*.012, (.044+.009*i)*t)
            m.spike(jaw, 'dbbc8e', a, a+v(.014, .054 if i else .071), .013, HIDE, 4)
        m.tube(skull, coat, at(.126, .056, .084*t), at(.031, .108, .104*t), .017, .029,6,FUR)
        for i in range(4):
            a = at(.217-.038*i, -.062, (.051+i*.009)*t)
            length = (.045 if i else .065) if wolf else (.047 if i else .091)
            m.spike(skull, IVORY, a, a-v(.014, length), .012 if wolf else .019, HIDE, 4)
        if wolf:
            m.spike(skull, coat, at(-.041, .095, .078*t), at(-.072, .235, .113*t), .069, FUR)
            m.vane(skull, at(.027, .101, .079*t), at(-.063, .231, .116*t), .041, X,
                   '463239', SHADOW, FUR, .39)
            for i in range(4 if dire else 3):
                m.vane(skull, at(.029, .081-i*.034, .089*t),
                       at(-.186, .061-.072*i, .191*t), .063, Z*t, coat, ruff, FUR, .67)
            if dire:
                m.vane(skull, at(.134, .048, .088*t), at(.191, -.052, .085*t),
                       .009, Z*t, ASH, '9f6051')
        else:
            if t > 0:
                m.oval(skull, COAL, at(-.032, .086), (.147, .099, .134), 7, BASALT)
            if not triple:
                for i in range(5):
                    a = at(.116-.054*i, .053+.015*i, .085*t)
                    m.vane(skull, a, a+v(-.164, .036-.03*i, .116*t), .044, Z*t,
                           '763527', COAL, BASALT, .44)
                cracks(m, skull, at(.06, .099, .098*t), .078, t)
            for i in range(2 if triple else 3):
                a = at(.036-.075*i, .117-.021*i, .077*t)
                hook(m, skull, a, a+v(-.041, .065, .033*t),
                     a+v(-.16, .16 if triple else .104, .076*t), .044)
            if triple:
                for i in range(2):
                    link(m, jaw, at(.009-.019*i, -.114-.058*i, .094*t), .038, DARK, 5)


def bat(m, spine, root, s, span, burning, skeletal=False):
    """Five phalanges with separate arched webs, or a thorned bare skeleton."""
    imp = m.name in ('imp', 'familiar')
    devil = m.name in ('devil', 'arch-devil')
    wrist = root+span*v(-.156, .403 if imp else .344, .298*s)
    elbow = root+span*v(-.257, .122, .131*s)
    rib = '4e1917' if imp or devil else '311720'
    arm = m.bone('Wing', spine, root, s)
    hand = m.bone('Forewing', arm, wrist, s)
    scale = 1.4 if skeletal else 1
    m.tube(arm, rib, root+.03*X, elbow, .033*scale, .024*scale, 5, HIDE)
    m.tube(arm, rib, elbow, wrist, .027*scale, .022*scale, 5, HIDE)
    m.spike(arm, rib, elbow+.03*X, elbow+v(-.12, .04, .035*s), .029)
    if skeletal:
        tips = [(-.265, .716, .499), (-.628, .448, .675), (-.822, .022, .616),
                (-.725, -.251, .509), (-.486, -.337, .299)]
    elif imp:
        tips = [(-.215, .72, .386), (-.525, .456, .512), (-.608, .177, .505),
                (-.653, -.102, .438), (-.622, -.357, .342)]
    else:
        tips = [(-.145, .533, .412), (-.318, .291, .642), (-.408, .044, .743),
                (-.464, -.251, .695), (-.449, -.536, .493)]
    if m.detail:
        return high.wing(m, arm, hand, spine, root, elbow, wrist, s, span, tips, rib,
                         burning and not imp, skeletal)
    previous = None
    for i, coords in enumerate(tips):
        x, y, z = coords
        tip = root+span*v(x, y, s*z)
        joint = wrist+.57*(tip-wrist)+span*v(-.063 if imp else -.022, .085, .047*s)
        radius = (.017-.002*i)*scale
        sweep(m, hand, [wrist, joint, tip], [radius*1.1, radius, .002],
              [rib, COAL if not imp else WINE, EMBER if burning and not imp else SLATE],
              HIDE, 4, across=X)
        if i == 0:
            end = tip+span*v(.077, .013, .043*s)
            hook(m, hand, tip-.12*(tip-joint), tip+span*v(.026, .046, .017*s), end, .018, rib, SLATE, 4)
        if skeletal:
            m.spike(hand, SLATE, joint, joint+v(-.066, .124, .071*s), .027)
            if burning and i%2 == 0:
                flame(m, hand, joint, .133)
        if not skeletal and previous is not None:
            old, end = previous
            # A web with a hollow trailing edge and a raised central fold.
            # Bow the web behind each pair of fingers. The folded edge
            # catches the light while the root stays dark under the wrist.
            hot = burning and not imp
            hollow = .35*(end+tip)+.15*(old+joint)
            central = .5*(old+joint)+v(-.031, .003, -.019*s)
            first = m.point(hand, wrist, rib, WEB)
            for t in (.42, 1.):
                row = len(m.xyz)
                for k in range(5):
                    f = k*.25
                    p = old+f*(joint-old)
                    q = end+f*(tip-end)
                    q += 4*f*(1-f)*(hollow-.5*(end+tip))
                    p += 4*f*(1-f)*(central-.5*(old+joint))
                    c = rib if k in (0, 4) else 'bb4522' if imp or hot else '85262a'
                    if hot and t == 1.:
                        c = EMBER if k == 2 else 'b52e16'
                    m.point(hand, p+(t-.42)/.58*(q-p), c, WEB)
                    if k:
                        j = row+k
                        if t < 1:
                            m.tris.append((first,j-1,j))
                        else:
                            m.tris.extend([(j-6,j-1,j), (j,j-5,j-6)])
            if devil and burning:
                for side in (tip, end):
                    m.tube(hand, EMBER, side, hollow, .011, .006, 4, LIGHT)
        if skeletal and previous is not None:
            m.tube(hand, COAL, previous[0], joint, .013, .011, 4, HIDE)
        previous = joint, tip
    if not skeletal:
        # Skin the inner web to all three bones to keep it taut on the downstroke.
        fold = m.point(blend(arm, hand, .41), (joint+root+elbow)/3, WINE, WEB)
        edge = ((spine, root), (arm, elbow), (hand, wrist), (hand, joint), (hand, tip),
                (blend(hand, spine, .54), root+v(-.18, -.104, .11*s)),
                (spine, root+v(-.047, -.169)))
        for i, (bone, p) in enumerate(edge):
            m.point(bone, p, '59192b' if i != 5 or not burning else EMBER, WEB)
            m.tris.append((fold, fold+1+i, fold+1+(i+1)%len(edge)))


def horns(m, skull, face, s, size, paint, tip, crowned=False):
    a = face+v(.028, .066, s*.053)
    if m.name in ('imp', 'familiar'):
        p = [a, a+v(-.011, .047, .009*s), a+v(-.041, .092, .011*s)]
        if m.name == 'familiar':
            p += [a+v(-.134, .163, .031*s), a+v(-.281, .162, .064*s),
                  a+v(-.355, .104, .053*s)]
        sweep(m, skull, p, np.linspace(.029, .002, len(p)),
              [COAL] + ['98503a']*(len(p)-2) + [HORN], HIDE, 5)
        return
    bend = a+size*v(-.052, .088, .067*s)
    peak = bend+size*v(-.153, .031, .021*s)
    sweep(m, skull, [a, bend, .46*bend+.54*peak+.019*Y, peak,
                     peak+size*v(-.093,.052,.025*s), peak+size*v(-.101,.129,.011*s)],
          [.041,.037,.032,.025,.014,.001], [SLATE,paint,SLATE,paint,tip,tip], HIDE, 6)
    if crowned:
        for i in (.32, .62, .92):
            p = a+i*(bend-a)
            r = .052-i*.016
            m.tube(skull, GOLD, p, p+.12*(bend-a), r, r, 7, METAL)


def greaves(m, s, skin, devil, elite):
    # A balanced contrapposto with an extended boot, high knee and narrow heel.
    hip = v(-.018, .516, .082*s)
    knee = v(.065-.094*s, .307, .126*s)
    hock = v(-.018-.157*s, .073, .16*s)
    thigh = m.bone('Thigh', 0, hip, s)
    leg = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', leg, hock, s)
    if m.detail:
        high.boot(m, thigh, leg, foot, hip, knee, hock, s, skin, devil, elite)
    trim = GOLD if devil else 'a46742' if elite else SLATE
    m.loft(thigh, COAL if devil else skin, [(knee-.016*Y, .043, .048),
           (.74*knee+.26*hip, .052, .063), (.43*knee+.57*hip+.009*X, .07, .084),
           (hip, .078, .083), (hip+.041*Y, .066, .053)],
           8, HIDE if devil else FLESH, hip-knee, Z)
    m.loft(leg, COAL, [(hock-.027*Y, .036, .037), (hock+.042*Y, .029, .032),
           (.52*knee+.48*hock-.017*X, .051, .059), (knee, .053, .059, trim),
           (knee+.067*Y, .052, .061, COAL)], 8, INLAY, knee-hock, Z)
    m.loft(foot, COAL, [(hock+v(.049,-.073), .086, .039, trim),
           (hock+v(.048,-.057), .098,.042), (hock+.019*X, .056,.036),
           (hock+.036*Y,.03,.032)], 7, METAL)
    m.vane(leg, knee+v(.054, .075), hock+.042*X, .057, X, trim, COAL, METAL, .32)
    if devil:
        for i in range(3):
            a = hock+v(-.009, .059*i, .039*s)
            m.vane(leg, a+v(.018, .087, .019*s), a+v(.072, -.037),
                   .058, Z*s, SLATE, trim, INLAY, .3)
        m.spike(leg, GOLD, knee+.037*X, knee+v(.108, .102, .018*s), .029)
    return thigh


def tabard(m, thighs, elite):
    """Two-tone split skirt with hemmed panels following the weight-bearing thigh."""
    if m.detail:
        return high.skirt(m, thighs, elite)
    for side in SIDES:
        for layer in range(2):
            for i in range(12):
                f = i/11
                angle = .18 + 2.98*f
                d = v(cos(angle), 0, sin(angle)*side)
                pleat = (i%2)*.034
                hem = .319-.209*f+.029*sin(i*1.76)+.041*layer
                for t, tone in ((0, COAL), (.23, COPPER), (.34, WINE), (.942, '842225'),
                               (.97, GOLD if elite else COPPER), (1, SHADOW)):
                    drop = (.594-hem)*t
                    p = v(-.021-.8*drop*drop, .594-drop)
                    r = .14+(.241+.13*layer)*drop+pleat*.68
                    col = GOLD if i<1 and layer else tone
                    m.point(blend(0, thighs[side], t*.62), p+d*r, col, HIDE if layer else CLOTH)
                if i:
                    for k in range(len(m.xyz)-12, len(m.xyz)-7):
                        m.tris.extend([(k, k+6, k+1), (k+1, k+6, k+7)])
    for i in range(-1, 2):
        a = v(.15, .607, .047*i)
        m.vane(0, a, a+v(.081, -.391+.071*abs(i), .031*i), .048, X,
               BRONZE, GOLD if elite else DARK, INLAY, .41)


def goat_legs(m, s, coat, spread, knee_y, bulky=False, rocky=False):
    hip = v(-.021, .524, s*spread*.72)
    knee = v(.12-.071*s, knee_y, s*spread*1.14)
    hock = v(-.114-.102*s, .145, s*spread*1.21)
    foot = hock+v(.091, -.083)
    thigh = m.bone('Thigh', 0, hip, s)
    leg = m.bone('Shin', thigh, knee, s)
    ankle = m.bone('Hoof', leg, hock, s)
    size = 1.4 if bulky else .84 if m.name in ('imp', 'familiar') else .98
    shin = COAL if rocky else coat
    # One uninterrupted contour from the ankle through the folded knee.
    # Keep a narrow tendon in the hollow below the calf.
    rings = [(hock-.018*X,.042,.044,shin,ankle),
             (hock*.72+knee*.28,.037,.039,shin,leg),
             (.66*knee+.34*hock-.008*Y,.056,.06,shin,leg),
             (knee-.026*Y,.048,.048,coat,blend(leg,thigh,.34)),
             (knee+.024*Y,.055,.067,coat,blend(leg,thigh,.7)),
             (knee*.57+hip*.43+.018*X,.081,.099,coat,thigh),
             (hip,.089,.092,coat,thigh),(hip+.063*Y,.061,.053,coat,thigh)]
    start = len(m.xyz)
    m.loft(thigh, coat, [(p,rx*size,rz*size,c,b) for p,rx,rz,c,b in rings], 8, FLESH, Y, Z)
    # Keep the shin thick in profile even when the hock sweeps far
    # behind the knee. Rotate just the calf sections across the shin.
    direction = unit(np.cross(knee-hock, Z))
    for i, (p, *_) in enumerate(rings[:3]):
        for j in range(start+8*i, start+8*(i+1)):
            m.xyz[j] += (direction-X)*(m.xyz[j][0]-p[0])
    m.tube(ankle, shin, hock+.02*Y, foot, .041*size, .033*size)
    if m.detail:
        high.hind(m, thigh, leg, ankle, hip, knee, hock, foot, coat, s, size, rocky)
    if bulky:
        for i in SIDES:
            p = foot+v(.032, -.062, .046*i)
            if m.name.startswith('pit-'):
                sweep(m,ankle,[p+.058*Y,p+.087*X+.04*Y,p+.132*X+(.003*Y if m.detail else 0)],
                      [.052,.033,.003],[coat,SLATE,COAL],HIDE,6)
            else:
                m.loft(ankle, COAL, [(p, .097, .046), (p+.029*Y, .099, .045, SLATE),
                                     (foot+.019*Y+.021*i*Z, .064, .043)], 6, METAL)
    else:
        m.oval(ankle, shin, foot+v(.031, -.019), (.084, .054, .061), 6)
        for i in (-1, 0, 1):
            toe = foot+v(.074-.012*abs(i), -.021, .035*i)
            if m.name in ('tormentor', 'lacerator'):
                hook(m, ankle, toe, toe+v(.048, .011, .014*i), toe+v(.107, -.037, .018*i),
                     .021, COAL, FIRE if m.name == 'lacerator' else HORN, 4)
            else:
                m.spike(ankle, SHADOW, toe, toe+v(.086, -.037, .014*i), .025)
    if rocky:
        for i in range(3):
            p = knee+v(-.076*i, -.052*i, s*.066)
            m.spike(leg, SLATE, p, p+v(-.11, .129, .057*s), .056)
        cracks(m, leg, knee+v(.018, -.035, .102*s), .095, s)
    return thigh, leg, knee


def maw(m, head, p, s, wide, length, skin, tusks=False, glow=False, eyes=True):
    """Wedge-shaped upper muzzle, separate hinged lower jaw and interleaving teeth."""
    if m.detail:
        if s == -1:
            jaw = m.bone('Jaw', head, p+v(.012, -.034))
            high.maw(m, head, jaw, p, wide, length, skin, tusks, glow, eyes)
        return
    if s == -1:
        jaw = m.bone('Jaw', head, p+v(.012, -.034))
        m.loft(head, skin, [(p-.122*X, .086, wide*.59), (p-.015*X, .136, wide),
                            (p+v(.063, .021), .112, wide*.95),
                            (p+v(.116, .005), .075, wide*.83),
                            (p+v(length, -.019), .045, wide*.63)], 10, FLESH, X, Y)
        m.loft(jaw, skin, [(p+v(-.025, -.071), .061, wide*.63),
                           (p+v(length*.62, -.113), .047, wide*.9),
                           (p+v(length-.008, -.133), .028, wide*.61)],
               7, FLESH, X, Y)
        m.tube(jaw, EMBER if glow else SHADOW, p+v(.049, -.063), p+v(length-.021, -.093),
               wide*.61, wide*.43, 7, LIGHT if glow else CLOTH)
    else:
        jaw = next(i for i, joint in enumerate(m.joints) if joint[0] == 'Jaw_C')
    if eyes:
        eye = p+v(.099, .036, s*wide*.81)
        m.oval(head, HOT, eye, (.026, .014, .016), 6, LIGHT)
        m.tube(head, skin, eye+v(.03, .005, -.014*s), eye+v(-.072, .052, -.003*s), .021, .044)
        m.oval(head, SHADOW, p+v(length, -.006, s*wide*.36), (.006, .01, .012), 5)
    m.vane(head, p+v(length-.021, .011, s*wide*.708),
           p+v(-.048, .116, s*wide*.81), .043, Z*s, skin, '602425', FLESH, .53)
    for i in range(4):
        a = p+v(length-.039-.036*i, -.125, wide*s*(.61+.048*i))
        m.spike(jaw,
                'ad7951', a, a+v(.011, .057), .009, HIDE, 4)
    for i in range(5):
        a = p+v(length-.017-i*length*.166, -.056, s*wide*(.62+.059*i))
        m.spike(head, 'c9a477', a, a+v(-.006, -.078 if i%2 else -.054, s*.009), .012, HIDE, 4)
    for i in range(2):
        a = p+v(length, -.042, s*wide*(.11+.264*i))
        m.spike(head, IVORY, a, a+v(.008, -.056), .017, METAL, 4)
    if tusks:
        a = p+v(length-.022, -.037, s*wide*.66)
        hook(m, head, a, a+v(.019, -.111, .03*s),
             a+v(-.044, -.208 if glow else -.17, .032*s), .034,
             HORN, HOT if glow else IVORY)


def brute(name, detail=False):
    rock = name in ('juggernaut', 'ravager')
    big = name in ('horned-overseer', 'ravager')
    molten = name == 'ravager'
    skin = {'juggernaut': '945636', 'ravager': '76281c', 'horned-overseer': '713029',
            'horned-demon': '9c4630'}[name]
    m = Skin(name, 2.92 if rock else 1.63, detail)
    spine = m.bone('Spine', 0, v(-.04, .46))
    shoulder = v(.073 if rock else .111, .916 if rock else .751)
    head = shoulder+v(.323, -.074 if rock else -.052)
    skull = m.bone('Skull', spine, head-.137*X)
    width = .32 if rock else .284
    m.loft(spine, skin, [(v(-.062, .368), .128, .15, skin, 0),
                         (v(-.088, .539), .18, .236, skin, blend(0, spine, .55)),
                         (shoulder-.164*Y, .216, width*.86),
                         (shoulder-.054*Y-.047*X, .286, width),
                         (shoulder+.085*Y-.086*X, .264, width*.87),
                         (shoulder+.189*Y-.115*X, .158, width*.61),
                         (shoulder+.212*Y-.103*X, .071, width*.26)], 14, FLESH)
    m.loft(spine, skin, [(shoulder, .191, .204), (.5*shoulder+.5*head, .198, .188),
                          (head, .131, .123)], 10, FLESH, head-shoulder, Z)
    for s in SIDES:
        thigh, leg, knee = goat_legs(m, s, skin, .174, .312, True, rock)
        maw(m, skull, head, s, .138 if rock else .136, .188 if rock else .164, skin, rock, molten)
        # A growing spiral sweeps from the temple past the cheek and back into the curl.
        n = 19 if rock else 13
        pivot = head+v(.029, .069, s*.091)
        path, radii, tones = [pivot], [.072], ['715443']
        for i in range(n):
            t = i/(n-1)
            angle = 1.19+t*(5.41 if rock else 3.84)
            r = (.185 if big else .153)*(1-(.47 if rock else .14)*t)
            path.append(pivot+v(r*cos(angle)+.081*t-.024, r*sin(angle)-.073,
                                s*(.036+.113*sin(t*2.7)+.099*t)))
            radii.append((.079 if big else .067)*(1-.975*t**1.65)*(.89 if i%2 else 1))
            tones.append('704230' if i%2 else 'c09363')
        if detail:
            high.horn(m, skull, path, radii, '71452c', 'c5a176', ribs=27 if rock else 22)
        else:
            sweep(m, skull, path, radii, tones, HIDE, 8 if rock else 6)
        if big:
            a = head+v(.032, -.042, .116*s)
            if not rock:
                hook(m, skull, a, a+v(.035, -.112, .076*s), a+v(.142, -.164, .071*s),
                     .034, HORN, IVORY)
            for i in range(3):
                a = head+v(.045-.047*i, .077, s*(.038+i*.026))
                m.spike(skull, FIRE if molten else HORN, a, a+v(-.047, .135, .014*s), .037)
                if not rock:
                    m.vane(leg, knee+v(-.048*i, -.02, .083*s), knee+v(-.082*i, -.178, .10*s),
                           .058, Z*s, ASH, SLATE, FUR)
        chest = shoulder+v(.107, -.137, .126*s)
        sweep(m, spine, [chest+.081*s*Z+.071*Y,chest+.043*s*Z,
              chest-.061*s*Z-.023*Y,chest-.122*s*Z], [.102,.134,.112,.061],
              [skin,skin,skin,'5e3028'], FLESH, 8, .91, X)
        if rock:
            for i in range(3):
                a = shoulder+v(.153-.043*i, -.268-.074*i, .067*s)
                m.oval(spine, skin, a, (.081, .078, .079), 9, FLESH)
                m.vane(spine, a+.093*s*Z, a+v(-.092, .089, .129*s), .052, s*Z,
                       skin, '592823', FLESH, .45)
            for i in range(4):
                a = knee+v(.033-.019*i, .062*i, .088*s)
                m.vane(thigh, a, a+v(.046, -.12, .024*s), .047, s*Z, skin, '773a28', FLESH, .48)
            if molten:
                for i in range(3):
                    a = shoulder+v(.163-.072*i, .096, .264*s)
                    cracks(m, spine, a, .145, s)
                    flame(m, spine, a+.037*Y, .097+i*.033)

        root = shoulder+width*.93*s*Z
        elbow = root+v(.006, -.342, .107*s)
        palm = v(.413-.051*s, .184 if rock else .115, elbow[2]-.03*s)
        arm = m.bone('Fist', spine, root, s)
        # Shoulder, biceps, elbow and wrist follow the arc of one load-bearing arm.
        sweep(m, arm, [root+v(-.048,.159,-.028*s),root+v(-.023,.113),root,
              .38*elbow+.62*root,.69*elbow+.31*root,elbow,elbow*.74+palm*.26,
              elbow*.56+palm*.44,elbow*.24+palm*.76,palm],
              [.051,.129,.19,.175,.16,.128,.145,.159,.112,.097],
              [skin,skin,skin,skin,skin,skin,skin,skin,COAL if rock else skin,
               COAL if rock else skin], FLESH, 10, .95, Z)
        for i in range(1 if big else 3):
            a = root+v(.092-.071*i, .04-.02*i, .094*s)
            m.vane(arm, a, elbow+v(.097-.079*i, .027, .059*s), .077,
                   s*Z, skin, '6b3326', FLESH, .76)
        cuff = .35*elbow+.65*palm
        if detail:
            high.brute(m, spine, arm, shoulder, root, elbow, palm, cuff, s, skin, rock, big)
        m.tube(arm, BLUE, cuff, cuff+.032*(palm-elbow), .146, .137, 8, TEAM)
        if not rock:
            m.tube(arm, '634037', cuff-.169*(palm-elbow), cuff, .169, .151, 9, METAL)
            if big:
                link(m, arm, cuff+.149*s*Z, .052, '8e7363', sections=6)
        else:
            m.loft(arm, COAL, [(elbow,.132,.124),(.62*elbow+.38*palm,.157,.165),
                   (cuff,.137,.144),(palm,.111,.126)],10,BASALT,palm-elbow,Z,folds=.08)
            for i in range(3):
                a = elbow+(palm-elbow)*(.118+.254*i)
                for j in range(5):
                    angle = -.87+j*.66+.085*i
                    d = v(.67*sin(angle), .74*sin(angle), s*cos(angle))
                    p = a+d*(.144-.012*i)
                    m.vane(arm, p-.205*(palm-elbow), p+.385*(palm-elbow),
                           .087, d, '5f4139', COAL, BASALT, .43)
                    if j == 2 or molten and j == 3:
                        cracks(m, arm, p+.045*d, .083, s)
            for i in range(4):
                a = elbow+(palm-elbow)*.25*i+s*.111*Z
                hook(m, arm, a, a+v(-.063, .085, .093*s),
                     a+v(-.153, .196, .151*s), .085)
            cracks(m, arm, cuff+.158*s*Z, .149, s)
            cracks(m, spine, shoulder+v(.097, .081, width*.792*s), .127, s)
        m.oval(arm, COAL if rock else skin, palm+v(.041, .032, -.122*s), (.103, .078, .062), 6)
        for i in range(4):
            finger = palm+v(.074-.019*abs(i-1), 0, (i-1.5)*.057)
            sweep(m, arm, [finger+v(-.099,.074),finger+.031*Y,
                  finger+v(.028,-.047),finger+v(-.029,-.075)],
                  [.049,.059,.054,.038], [COAL,SLATE,SLATE,COAL] if rock else [skin,skin,skin,'713025'],
                  BASALT if rock else FLESH, 5, .61)
            if rock:
                m.spike(arm, COAL, finger+.037*X, finger+v(.112, .062), .033)
        for i in range(4 if molten else 3):
            p = root+v(.072-.086*i, .103, s*(.132-.05*i))
            m.spike(arm, SLATE if rock else HORN, p, p+v(-.057, .219 if molten else .078, .057*s), .039)
    for i in range(5):
        root = shoulder+v(-.072*i, .093-.014*i*i)
        m.spike(spine, COAL if rock else HORN, root, root+v(-.122, .132), .042)
    if big:
        flame(m, skull, head+.102*Y, .108)
        if not rock:
            for i in range(-1, 2):
                m.vane(skull, head+v(.11, -.118, .018*i), head+v(.057, -.263, .028*i),
                       .032, Z, ASH, SLATE, FUR)
    return m


def tail(m, s, colour, thick=False, burning=False):
    root = v(-.079, .544, .048*s)
    bone = m.bone('Tail', 0, root, s)
    path = [root, v(-.247, .45, .083*s), v(-.421, .217, .13*s),
            v(-.602, .158, .239*s), v(-.716, .231, .383*s), v(-.69, .357, .424*s)]
    if not thick:
        if m.name.startswith('succubus'):
            path = [root,v(-.26,.386,.034*s),v(-.31,.261,.119*s),
                    v(-.227,.208,.245*s),v(.027,.222,.229*s),v(.158,.129,.135*s)]
            diameters = [.014,.013,.012,.01,.007,.002]
        else:
            path[1:] = [v(-.24,.461,.097*s),v(-.364,.294,.15*s),
                        v(-.523,.195,.214*s),v(-.627,.212,.274*s),
                        v(-.658,.306,.336*s),v(-.59,.396,.382*s),v(-.514,.435,.39*s)]
            diameters = [.027,.023,.02,.018,.016,.014,.011,.008]
        sweep(m, bone, path, diameters, [colour]*len(path), LIGHT if burning else FLESH, 5)
        if not m.name.startswith('succubus'):
            m.vane(bone, path[-1]-.025*unit(path[-1]-path[-2]), path[-1]+v(.11,.04,.034*s),
                   .034, s*Z, WINE, COAL, HIDE, .22)
        return
    if m.detail:
        return high.pit_tail(m, bone, path, colour)
    radius = .122
    for i, (a, end) in enumerate(zip(path, path[1:])):
        m.tube(bone, colour, a, end, radius, .78*radius, 6, LIGHT if burning else CLOTH)
        m.spike(bone, COAL, a, a+v(-.121, .108, .018*s), radius*.71)
        radius *= .78
    m.spike(bone, EMBER if burning else COAL, path[-1]-.024*Y, path[-1]+v(.086, .124, .041*s),
            .058, LIGHT if burning else METAL, 4)


def pole(m, hand, palm, scythe=False, little=False):
    haft = m.bone('Pike', hand, palm)
    axis = Y+(.096 if little else .259)*X
    butt, crown = palm-.691*axis, palm+(.586 if little else .682)*axis
    metal = '89502b' if little else COAL
    if m.detail:
        return high.pole(m, haft, palm, axis, butt, crown, metal, scythe, little)
    m.tube(haft, metal, butt, crown, .019, .016, 8, METAL)
    m.tube(haft, GOLD, crown-.111*axis, crown, .029, .042, 7, METAL)
    m.spike(haft, metal, butt+.024*Y, butt-.072*Y, .036)
    for i in (0, 1, 6, 7, 10, 11):
        a = butt+i*.102*axis
        m.tube(haft, BRONZE if little else GOLD, a, a+.019*axis, .024, .025, 5, INLAY)
    if scythe:
        blade = [(crown-.142*X, .026, .016), (crown, .081, .033),
                 (crown+v(.112, .054), .083, .027),
                 (crown+v(.25, .079), .08, .024),
                 (crown+v(.398, .059), .073, .021),
                 (crown+v(.526, .001), .059, .017),
                 (crown+v(.63,-.099), .036, .01),
                 (crown+v(.696, -.239), .002, .002, FIRE)]
        m.loft(haft, COAL, blade, 6, METAL, X, Y)
        for i in range(len(blade)-1):
            a, b = blade[i:i+2]
            m.tube(haft, FIRE, a[0]-a[1]*Y, b[0]-b[1]*Y, .013, .011, 5, LIGHT)
            m.tube(haft, COPPER, a[0]+a[1]*Y, b[0]+b[1]*Y, .008, .006, 4, INLAY)
        for i in range(3):
            a = crown+v(.026*i, .066-.11*i)
            m.spike(haft, GOLD, a, a+v(-.182, -.036), .044)
        m.oval(haft, EMBER, crown, (.071, .072, .057), 9, LIGHT)
        for i in range(6):
            a = blade[i+1][0]+blade[i+1][1]*Y
            hook(m, haft, a-.054*Y, a+v(-.03, .024), a+v(-.106, .084), .028, COAL, GOLD, 5)
            flame(m, haft, a-.133*Y, .063+.064*abs(sin(i)))
    else:
        for i in (-1, 0, 1):
            x = i*(.113 if little else .142)
            bend = crown+v(x, .068)
            sweep(m, haft, [crown-.041*Y,crown+.65*x*X,bend],
                  [.022,.017,.014], [metal,BRONZE,metal], METAL, 5)
            m.loft(haft, metal, [(bend-.014*Y, .016, .014),
                   (bend+.078*Y, .012, .012), (bend+.093*Y, .028, .012, COPPER),
                   (bend+v(-.014*i, .196 if i else .268), .002, .002)], 5, INLAY)
            if not little:
                m.tube(haft, GOLD, bend-.013*Y, bend+.018*Y, .036, .031, 7, METAL)
                m.spike(haft, GOLD, bend+.052*Y, bend+v(.052, -.033), .018)


def cleaver(m, hand, palm, burning):
    blade = m.bone('Cleaver', hand, palm)
    d = v(.087, -.996)
    guard = palm+.177*d
    if m.detail:
        return high.sword(m, blade, palm, guard, d, burning)
    m.tube(blade, COPPER, palm-.16*d, guard, .032, .034, 8, METAL)
    m.spike(blade, COAL, palm-.115*d, palm-.254*d, .056)
    edge = v(.996, .087)
    link(m, blade, guard, .097, COPPER, 12)
    m.tube(blade, SLATE, guard-.198*edge, guard+.203*edge, .038, .046, 7, METAL)
    m.loft(blade, COAL, [(guard+.057*d, .062, .028), (guard+.142*d, .112, .041),
                         (guard+.174*d, .085, .038), (guard+.348*d, .078, .033),
                         (guard+.445*d, .059, .027, SLATE),
                         (guard+.573*d, .002, .002)], 6, METAL, d, edge)
    for sign in SIDES:
        for i in range(5):
            point = guard+(.145+.065*i)*d+sign*(.082-.005*i)*edge
            m.vane(blade,point-.017*sign*edge,point+.052*sign*edge-.065*d,.025,
                   Z,COAL,EMBER if burning else ASH,METAL)
    for i in range(3):
        a = guard+(.171+.062*i)*d
        m.tube(blade, DARK if not burning else EMBER, a-.122*edge, a+.106*edge+.059*d,
               .019, .019, 6, LIGHT if burning else METAL)
        link(m, blade, a-.084*edge, .032, STEEL, 6)
    for s in SIDES:
        hook(m, blade, guard+.173*s*edge, guard+.237*s*edge, guard+.248*s*edge+.103*d, .045)
    if burning:
        flame(m, blade, palm+.032*Z, .184)


def talons(m, b, hand, s, length, colour, bright=False):
    if m.detail:
        return high.claw(m, b, hand, s, length, colour, bright)
    rake = length>.18
    for i in range(-1, 2):
        root = hand+v(.015, -.01, .032*i)
        end = root+v(.093-.017*abs(i), -.031, (.072 if rake else .031)*i)
        m.tube(b, colour, root, end, .023, .017, 5)
        if rake:
            sweep(m, b, [end, end+length*v(.153, -.132, i*.076),
                       end+length*v(.19, -.336, i*.144),
                       end+length*v(.069, -.554, i*.204),
                       end+length*v(-.176, -.761, i*.201)],
                  [.024, .022, .018, .011, .002],
                  [WINE, COAL, EMBER, FIRE, HOT] if bright else [WINE, HORN, LINEN, IVORY, IVORY],
                  LIGHT if bright else HIDE, 5)
        else:
            hook(m, b, end, end+length*v(.376, -.45, i*.12),
                 end+length*v(-.112, -.91, i*.21), .021, COAL, SLATE, 4)
    m.spike(b, colour, hand, hand+v(.072, .046, -.054*s), .021)


def humanoid_head(m, spine, face, skin, style, elite):
    devil, witch = style == 'devil', style == 'witch'
    head = m.bone('Skull', spine, face-.071*Y)
    if m.detail:
        high.portrait(m, head, face, skin, devil, witch, elite)
        return head
    m.loft(head, skin, [(face+v(.057, -.093), .026, .021), (face+v(.035,-.074), .054,.049),
                        (face+v(.022,-.048),.068,.064),(face+v(.007,-.021),.081,.077),
                        (face,.084,.074),(face+.034*Y,.091,.077),
                        (face+.071*Y,.077,.068),(face+.093*Y,.052,.044)], 9, FLESH)
    m.loft(head, skin, [(face+v(.091,-.039),.009,.014),
                        (face+v(.095,-.031),.014 if witch else .023,.015),
                        (face+v(.084,.022),.009,.011)], 5, FLESH)
    m.vane(head, face+v(.084,-.057,-.033), face+v(.084,-.057,.033),
           .007, X, WINE, SHADOW)
    for s in SIDES:
        eye = face+v(.078,.002,.033*s)
        m.vane(head,eye+v(.008,-.004,-.016*s),eye+v(-.016,.005,.021*s),
               .006,X,HOT if not witch else '5d3025',FIRE if not witch else COAL,LIGHT if not witch else CLOTH)
        m.vane(head,eye+v(-.009,-.018,.032*s),face+v(.081,-.062,.026*s),
               .014,X+Z*s,skin,'8a3228' if not witch else 'b67755',FLESH,.38)
        m.vane(head,eye+v(.009,.007,-.024*s),eye+v(-.031,.028,.034*s),
               .009 if witch else .015,X,COAL if witch else WINE,skin)
        m.spike(head, skin,face+v(-.005,-.014,.055*s),
                face+v(-.114 if not witch else -.068,.067,.137*s),.026,FLESH)
        if not witch:
            for i in range(3):
                p = face+v(.091-i*.005,-.051,(.009+i*.012)*s)
                m.spike(head,HORN,p,p+v(.001,-.017 if i else -.012,.003*s),.005,HIDE,4)
        scale = (1.22 if elite else .91) if devil else (.76 if elite else .52)
        horns(m, head, face, s, scale, HORN if witch and not elite else COAL,
              GOLD if witch or devil and elite else SLATE, devil and elite)
        if witch:
            for i in range(4):
                p = face+v(.018+.013*i, .083-.012*i, (.021+.009*i)*s)
                tip = p+v(-.354+.063*i, -.146-.066*i, (.071+.018*i)*s)
                sweep(m, head, [p,p+v(-.079,.012,.038*s),.36*p+.64*tip+.052*Y,
                      .18*p+.82*tip-.026*Y,tip],
                      [.033,.044,.049,.026,.003],
                      ['721917','a03022','8d2015','4e1212', EMBER if elite else WINE],
                      FUR,4,.63)
        elif devil:
            for i in range(3):
                p = face+v(.079, -.068, .014*i*s)
                m.vane(head, p, p+v(-.015, -.149+.024*i, .014*s), .028, Z*s, COAL, SLATE, FUR)
                if elite:
                    a = face+v(.067-.026*i, .061, .031*i*s)
                    m.spike(head, COAL, a, a+v(-.021, .162-.024*i, .016*i*s), .031)
    if devil and elite:
        m.tube(head, GOLD, face+.047*Y, face+.073*Y, .093, .089, 10, METAL)
    if witch:
        m.oval(head, '702922', face+v(-.021,.067),(.101,.062,.091),6,FUR)
    return head


def humanoid(name, detail=False):
    style = {'imp': 'imp', 'familiar': 'imp', 'devil': 'devil', 'arch-devil': 'devil',
             'succubus': 'witch', 'succubus-mistress': 'witch', 'tormentor': 'rake',
             'lacerator': 'rake', 'pit-lord': 'pit', 'pit-fiend': 'pit'}[name]
    elite = name in ('familiar', 'arch-devil', 'succubus-mistress', 'lacerator', 'pit-lord')
    witch, devil, imp = style == 'witch', style == 'devil', style == 'imp'
    rake, pit = style == 'rake', style == 'pit'
    base, upgrade, metres, height, lean, width = {
        'imp': ('a43e2a', '883225', 1.01, .826, .127, .131),
        'devil': ('9c3729', '932821', 2.45, 1.084, .013, .196),
        'witch': ('c08b74', 'b6785e', 1.57, 1.007, -.006, .139),
        'rake': ('842021', '691617', 1.85, .932, .147, .171),
        'pit': ('77432e', '832921', 2.83, .904, .165, .261),
    }[style]
    skin = upgrade if elite else base
    m = Skin(name, metres, detail)
    spine = m.bone('Spine', 0, v(-.018, .568))
    shoulder = v(lean, height)
    belly = v(-.021, .645)
    chest = COAL if witch else skin
    radius = width*(.66 if imp or rake else .75)
    # The lower ribs turn into a pinched waist. Tilt the rib cage forward
    # over the pelvis on the smaller, crouched demons.
    waist = belly+.13*(shoulder-belly)
    chestline = .43*belly+.57*shoulder
    m.loft(spine, skin, [(v(-.033, .459), radius*.67, width*.53, chest, 0),
                         (v(-.027,.548),radius*.91,.123 if witch else width*.77,chest,0),
                         (belly,radius*.73,width*.57,chest,blend(0,spine,.55)),
                         (waist,radius*.72,width*.57,chest),
                         (chestline,radius*.97,width*.77,chest),
                         (shoulder-.051*Y-.017*X,radius*1.09,width*1.04,chest),
                         (shoulder-.03*X,radius,width,chest),
                         (shoulder+.052*Y-.022*X,radius*.77,width*.71,chest),
                         (shoulder+.078*Y,radius*.51,width*.46,chest)], 10 if witch else 12, FLESH)
    face = shoulder+(v(.351, -.024) if pit else v(.182, .029) if rake else v(.113, .094) if imp else v(.037, .151))
    m.loft(spine, skin, [(shoulder-.023*Y,radius*.72,radius*.79),
                          (.43*shoulder+.57*face,radius*.46,radius*.52),
                          (face,radius*.51,radius*.58)],8,FLESH,face-shoulder,Z)
    if witch:
        m.loft(spine, COAL, [(belly-.062*Y, .109, .109, COPPER, 0),
               (belly+.032*Y, .095, .092), (shoulder-.19*Y, .116, .124, SLATE),
               (shoulder-.069*Y, .139, .166), (shoulder+.012*Y, .105, .127, COPPER)],
               8, INLAY)
        for side in SIDES:
            for i in range(2):
                a = shoulder+v(.044, -.061-.048*i, .14*side)
                m.vane(spine, a, a+v(.104-.012*i, -.107, -.142*side), .038,
                       X+side*Z, SLATE, COPPER, INLAY, .64)
    if witch or devil:
        m.tube(0, COAL, v(-.032,.535),v(-.022,.62),.146 if devil else .121,.109,8,METAL)
        m.tube(0, GOLD if devil else COPPER, v(-.027,.592),v(-.023,.608),.135 if devil else .117,.114,8,METAL)
        m.oval(0, FIRE if elite else GOLD, v(.124, .584), (.014, .05, .044), 6, METAL)
    if m.detail:
        high.torso(m, spine, shoulder, belly, width, radius, skin, style, elite)
    if pit or rake:
        head = m.bone('Skull', spine, face-.087*X)
    else:
        head = humanoid_head(m, spine, face, skin, style, elite)
    if not rake:
        if witch and elite:
            tail(m, -1, EMBER, burning=True)
        tail(m, 1, EMBER if witch else skin, pit, witch and elite)
    if imp and elite:
        m.tube(spine, COPPER, shoulder+.038*Y, shoulder+.076*Y, .105, .096, 9, METAL)
    thighs = {}
    for s in SIDES:
        if witch:
            for i in range(2):
                a = v(.036-.059*i, .614, s*.108)
                m.vane(0, a, a+v(-.074-.046*i, -.236+.018*i, .056*s), .076,
                       Z*s, SLATE, COAL, INLAY, .51)
        if not rake:
            bat(m, spine, shoulder+v(-.07, -.043, .088*s), s,
                1.19 if devil else .87 if witch else 1.05, elite, pit)
        if witch or devil:
            thighs[s] = greaves(m, s, skin, devil, elite)
        else:
            thigh, leg, knee = goat_legs(m, s, skin, width*.79 if pit else .137,
                                         .305 if rake else .263, pit)
        if pit or rake:
            maw(m, head, face, s, .135, .245 if pit else .15, skin, False, elite, pit)
            for i in range(4 if elite else 3):
                a = face+v(.094-i*.047, .074, s*(.034+.029*i))
                tip = a+v(-.28 if pit else -.214, .18-.037*i, .052*s)
                centre = a+v(-.069, .102-.026*i, .033*s)
                sweep(m, head, [a, centre, .51*centre+.49*tip+.028*Y, tip],
                      [.043 if pit else .036, .026, .016, .002],
                      [COAL if pit else WINE, SLATE if pit else '662729',
                       EMBER if elite else HORN, HOT if elite else SLATE if pit else IVORY],
                      HIDE, 5)
            if rake:
                for i in range(3):
                    a = face+v(.154, .021-.016*i, s*(.064+.017*i))
                    m.vane(head, a, a+v(-.235, .123-.036*i, s*.054), .031, s*Z,
                           skin, WINE, HIDE, .51)
                    m.vane(thigh, knee+v(-.026*i, .176, .059*s),
                           knee+v(.049-.034*i, .015, .05*s), .036, s*Z,
                           WINE, skin, FLESH, .51)
            if pit and elite:
                flame(m, head, face+v(-.062, .159, .064*s), .146)
            if rake:
                hook(m, leg, knee, knee+v(.064, .065, .018*s),
                     knee+v(.098, .17 if elite else .116, .041*s), .03, HORN, HOT if elite else IVORY)
        if pit or devil or rake:
            pec = shoulder+v(radius*.7,-.096,width*.46*s)
            sweep(m,spine,[pec+v(.038,-.014,-.39*width*s),pec,
                  pec+v(-.046,.058,width*.48*s)], [.042,.083,.05],
                  [skin,skin,skin],FLESH,8,.81,X)
            for i in range(3):
                u = .39+.181*i
                p = (1-u)*shoulder+u*belly+v(radius*(.89-.092*i),0,.041*s)
                m.loft(spine,skin,[(p-.032*Y,.021,.029),(p,.039,.049),
                       (p+.029*Y,.034,.036)],6,FLESH)
            if devil:
                # Articulated skirt lames over the hips, with a matching gold gorget.
                for i in range(3):
                    root = v(.003, .616-.07*i, s*(.137+.019*i))
                    m.vane(0, root+.036*Y, root+v(-.047, -.169, .046*s),
                           .119, Z*s, COAL, GOLD, METAL, .21)
                m.tube(spine, GOLD, shoulder+v(.127, -.044, .179*s),
                       shoulder+v(.181, -.146, .012*s), .017, .024, 7, METAL)
            if pit:
                for i in range(4):
                    a = face+v(.147-.083*i, .079, .081*s)
                    m.vane(head, a, a+v(-.163, .031, .083*s), .053, s*Z,
                           SLATE, COAL, BASALT, .57)
                    m.vane(spine, shoulder+v(.095-.065*i, .018, .158*s),
                           shoulder+v(.206-.082*i, -.135, .24*s), .059, s*Z,
                           skin, COAL, HIDE, .66)
                cracks(m, spine, shoulder+v(.08, -.058, .287*s), .097, s)
        elif imp:
            for i in range(3):
                p = shoulder+v(.078-.029*i, -.088-.038*i, .048*s)
                m.vane(spine, p, p+v(-.089, -.048, .093*s), .024, Z*s, skin,
                       EMBER if elite else WINE, LIGHT if elite else CLOTH, .38)
        root = shoulder+v(0, 0, width*s)
        polearm = (devil or name == 'familiar') and s == 1
        blade = pit and s == 1
        cast = witch and s < 0 or name == 'pit-lord' and s < 0
        elbow = root+v(-.018, -.217, .178*s if rake else .057*s)
        palm = elbow+v(.219, -.124, .14*s if rake else .042*s)
        if polearm:
            elbow += v(.121, .045, 0)
            palm = v(.542 if imp else .436, .809, .158 if imp else .23)
        if blade:
            elbow += v(-.044, .015, .048*s)
            palm = v(.449, .769, .412)
        if cast:
            elbow = root+v(.167, -.163, .057*s)
            palm = elbow+v(.223, -.021, .042*s)
        if rake:
            palm += v(.083, -.107, -.044*s)
        elif witch and not cast:
            elbow = root+v(-.06, -.21, .046*s)
            palm = elbow+v(-.081, -.174, .043*s)
        elif devil and not polearm:
            elbow = root+v(-.039, -.223, .075*s)
            palm = elbow+v(.048, -.211, .027*s)
        arm = m.bone('Cast' if cast else 'UpperArm', spine, root, s)
        hand = m.bone('Grip' if cast else 'Elbow', arm, elbow, s)
        r = .114 if pit else .076 if devil else .042 if witch else .05
        m.loft(arm, skin, [(elbow-.02*Y,r*.72,r*.71),
               (.57*elbow+.43*root+.009*X,r*1.15,r),
               (.28*elbow+.72*root,r,r*.94),
               (root,r*1.32,r*1.29),(root+.063*Y,r*.66,r*.68)],
               6 if witch else 8,FLESH,root-elbow,X)
        gauntlet = COAL if witch and s > 0 or devil and elite else skin
        if m.detail:
            high.arm(m, arm, hand, root, elbow, palm, skin, r, style, elite, s,
                     blade or polearm or witch and s == 1)
        m.loft(hand,gauntlet,[(elbow-.017*X,r*.76,r*.77,skin,blend(arm,hand,.62)),
                              (elbow*.67+palm*.33,r*1.056,r*1.127),
                              (elbow*.31+palm*.69,r*.68,r*.75),
                              (palm,r*.52,r*.58)],6 if witch else 7,
               HIDE if gauntlet == COAL else FLESH,palm-elbow,Z)
        m.oval(hand,gauntlet,palm,(r*.86,r,r*.81),5,HIDE if gauntlet == COAL else FLESH)
        m.tube(hand,BLUE,elbow*.41+palm*.59,elbow*.381+palm*.619,r*.87,r*.84,6,TEAM)
        if devil:
            m.loft(hand, COAL, [(elbow, r*1.12, r*1.12, GOLD), (.69*elbow+.31*palm, r*1.23, r*1.23),
                   (.47*elbow+.53*palm, r*1.06, r*1.06, COPPER)], 9, INLAY, palm-elbow, Z)
            for i in range(3):
                a = root+v(-.008*i, .063-.047*i, .017*i*s)
                m.vane(arm, a+.095*X, a+v(-.129, -.054, s*.173), .076,
                       Y+s*Z, COAL, GOLD, INLAY, .48)
                m.vane(arm, a+.035*Y, a+v(.074, -.121, .146*s), .063,
                       X+s*Z, SLATE, GOLD, INLAY, .57)
                a = elbow+.169*i*(palm-elbow)
                m.spike(hand, GOLD, a+.04*s*Z, a+v(-.056, .058, .137*s), .029)
            for i in range(5):
                a = shoulder+v(.086+i*.02, -.029-.039*i, (.176-.032*i)*s)
                m.vane(spine, a, a+v(.02, -.074, -.056*s), .019, X, BRONZE, GOLD, INLAY, .44)
        if pit or rake or imp:
            for i in range(2 if rake else 3):
                a = elbow*.925+palm*.075+s*Z*r*(.62+.115*i)
                m.vane(hand, a+.026*(i-1)*Y, palm+v(-.016, .022*i-.018, .46*r*s),
                       r*.22, s*Z, skin, '611b16', FLESH, .27)
                a = root+v(-.027*i, .028, .052*s)
                m.vane(arm, a, elbow+v(-.016*i, .013, .043*s), r*.42,
                       Z*s, skin, '782a25', FLESH, .44)
        if devil:
            for i in range(4):
                a = elbow+.193*i*(palm-elbow)
                m.tube(hand, GOLD, a, a+.045*(palm-elbow), r*1.17, r*1.14, 7, INLAY)
        if rake or witch or devil:
            armour = devil or witch
            if armour:
                m.loft(arm,COPPER if devil else COAL,
                       [(root-.047*Y,1.58*r,1.61*r,BRONZE),
                        (root+.016*Y,1.54*r,1.57*r),
                        (root+.064*Y,.98*r,1.07*r)],7,INLAY)
                if devil:
                    m.oval(arm, COAL, root+.022*Y, (r*1.74, r*1.9, r*1.58), 8, METAL)
            for i in range(3 if elite else 2):
                a = root+v(.049-.043*i, r if armour else .036, .024*s*i)
                sweep(m,arm,[a,a+v(-.047,.061,.048*s),
                      a+v(-.179 if rake else -.117,.147 if elite else .106,.081*s)],
                      [r*.49,r*.32,.002],[COAL if armour else WINE,SLATE if armour else HORN,
                      GOLD if devil else HOT if elite else SLATE if armour else IVORY],
                      HIDE,4,across=X)
                if rake:
                    a = elbow+.169*i*(palm-elbow)
                    m.spike(hand, HOT if elite else HORN, a, a+v(-.117, .089, .155*s), .033)
        if imp:
            for i in range(3):
                a = shoulder+v(.067-.019*i, -.116-.035*i, .029*s)
                m.oval(spine, skin, a, (.032, .034, .036), 5, FLESH)
        if (blade or polearm) and not detail:
            for i in range(-1, 2):
                a = palm+v(.014, .028*i, .034)
                m.tube(hand, skin, a-.051*X, a+.053*X, .016, .017, 5, FLESH)
        if polearm:
            pole(m, hand, palm, elite and devil, imp)
        elif blade:
            cleaver(m, hand, palm, elite)
        elif witch and s == 1:
            dagger = m.bone('Sword', hand, palm)
            if detail:
                high.sickle(m, dagger, palm, elite)
            else:
                sweep(m, dagger, [palm, palm+v(-.063, -.08), palm+v(-.158, -.166), palm+v(-.201, -.286)],
                      [.012, .029, .026, .002], [COAL, COPPER, SLATE, FIRE if elite else SLATE], METAL, 4, .35)
        else:
            talons(m, hand, palm, s, (.354 if elite else .257) if rake else .117,
                   gauntlet, elite and (rake or pit))
        if cast:
            origin = palm+v(.109, .063)
            muzzle = m.bone('Grip', hand, origin, label='muzzle')
            m.oval(muzzle, HOT, origin, (.058, .067, .059), 7, LIGHT)
            flame(m, muzzle, origin, .146 if elite else .092)
    if devil:
        tabard(m, thighs, elite)
    if pit:
        for i in range(8):
            a = v(.365-.086*i, .918-.043*max(0, i-4)**2)
            m.vane(spine, a, a+v(-.167, .167-.011*i), .063, Z, SLATE, COAL, BASALT, .47)
            if elite:
                cracks(m, spine, a+.021*Z, .109, 1)
        jaw = next(i for i, (tag, *_) in enumerate(m.joints) if tag == 'Jaw_C')
        for i in range(4):
            link(m, jaw, face+v(.176-.013*i, -.17-.058*i), .036, DARK)
    if pit or rake:
        for i in range(5):
            p = shoulder+v(-radius*.74-.027*i, .035-.067*i)
            m.spike(spine, COAL if pit else HORN, p, p+v(-.196, .151 if elite else .083), .051)
            if pit and elite:
                flame(m, spine, p-.092*X, .173)
    return m


def model(name, detail=False):
    if name in ('hell-charger', 'nightmare'):
        m = horse(name, detail)
    elif name in ('hell-hound', 'cerberus', 'wolf', 'dire-wolf'):
        m = canine(name, detail)
    elif name in ('horned-demon', 'horned-overseer', 'juggernaut', 'ravager'):
        m = brute(name, detail)
    else:
        m = humanoid(name, detail)
    if detail:
        m.round_lofts()
        high.fit_anatomy(m)
    return m
