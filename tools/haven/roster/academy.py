"""Academy smiths, bound spirits and high mountain kin. Bind axes as in Haven."""
from math import cos, sin, tau

import numpy as np

from arms import direction, sword
from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LIGHT, LINEN, MAIL, METAL, PALE, SHADOW, SIDES, SKIN, STEEL,
                  TEAM, WOOD, X, Y, Z, Skin, blend, unit, v)

ROYAL, INK, COBALT = '2847aa', '161526', '385dca'
ICE, FROST, SNOW = '6ec6ff', 'a4eaff', 'f4fcff'
IRON, SILVER, BONE = '586473', 'c5d2e0', 'eeeae1'


def model(name):
    family, metres = {
        'gremlin': (gremlin, .84), 'gremlin-master': (gremlin, .91),
        'dwarf': (dwarf, 1.17), 'dwarf-defender': (dwarf, 1.24),
        'gargoyle': (gargoyle, 1.24), 'obsidian-gargoyle': (gargoyle, 1.32),
        'iron-golem': (construct, 2.4), 'animated-armor': (construct, 2.55),
        'golden-golem': (construct, 2.7),
        'sorcerer': (caster, 1.52), 'mage': (caster, 1.57),
        'snow-maiden': (caster, 1.48), 'enchantress': (caster, 1.59),
        'djinn': (spirit, 2.2), 'djinn-sultan': (spirit, 2.36),
        'naga': (serpent, 2.16), 'naga-queen': (serpent, 2.28),
        'colossus': (sentinel, 4.7), 'titan': (sentinel, 5.2),
        'thane': (thane, 2.38), 'thunder-thane': (thane, 2.56),
    }[name]
    m = Skin(name, metres)
    family(m, m.bone('Spine', 0, v(0, .54)))
    return m


def breast(m, spine, colour, w, depth, finish=CLOTH, waist=.63):
    m.loft(spine, colour, [
        (v(0, .44), depth*.85, w*.79, colour, 0), (v(0, .55), depth*.74, w*waist),
        (v(0, .675), depth*.82, w*waist), (v(.013, .81), depth, w),
        (v(0, .87), depth*.93, w*1.05), (v(0, .942), depth*.65, w*.48)], 12, finish)
    # Keep a patch of team colour visible even from the far side of the formation.
    m.vane(spine, v(-depth*.57, .942), v(-depth*.78, .54), w*.5, -X,
           ROYAL, COBALT, TEAM, .72)


def arc(m, bone, a, b, offset, r=.012):
    start = a
    for t, d in ((.33, .85), (.53, -.68), (.82, .64), (1, 0)):
        p = a+(b-a)*t+offset*d
        m.tube(bone, FROST, start, p, r, r*.73, 4, LIGHT)
        start = p


def ring(m, bone, p, u, w, radius, thickness, colour=GOLD, n=10):
    for i in range(n):
        def at(j):
            return p+radius*(u*cos(tau*j/n)+w*sin(tau*j/n))
        m.tube(bone, colour, at(i), at(i+1), thickness, n=4, finish=METAL)


def chain(m, wrist, start, end, links):
    axis = unit(end-start)
    radial = unit(np.cross(axis, Z))
    for i in range(links):
        p = start+(end-start)*(i+.5)/links
        u = Z if i % 2 else radial
        ring(m, wrist, p, 1.37*axis, u, .029, .011, STEEL, 6)


def workshop_face(m, spine, c, goblin):
    """The angular brow, eye sockets, hooked nose and cheekbones share one skin."""
    skin, shadow, bright = ('93826a', '66513c', 'c1ae8d') if goblin else ('bd704b', '82442f', 'edaa72')
    head = m.bone('Skull', spine, c-v(.061, .104))
    m.tube(spine, shadow, v(0, .804), c-.064*Y, .098, .075, 7, 10, head)
    rows = [(-.082, .084, .048, .058, shadow), (-.044, .044, .083, .098, skin),
            (-.023, .017, .103, .109, bright), (.003, .005, .103, .114, shadow),
            (.036, .005, .119, .123, skin), (.083, -.018, .095, .104, skin),
            (.107, -.028, .053, .067, shadow)]
    m.loft(head, skin, [(c+v(x, h), d, w, col) for h, x, d, w, col in rows], 12, 10)
    m.loft(head, skin, [(c+v(.159 if goblin else .133, -.054), .016, .016, shadow),
                        (c+v(.143 if goblin else .127, -.033), .039, .035, bright),
                        (c+v(.103, .014), .018, .018)], 7, 10)
    for s in SIDES:
        eye = c+v(.097, .004, .051*s)
        m.oval(head, SHADOW, eye, (.015, .014, .029), 5)
        m.oval(head, 'c9a76b' if goblin else '9c9180', eye+v(.008, -.001),
               (.009, .008, .016), 4)
        m.oval(head, INK, eye+v(.014, .0, -.002*s), (.005, .008, .006), 4)
        m.vane(head, c+v(.119, .009, .014*s), c+v(.044, .047, .117*s),
               .021, X, shadow if goblin else '713015', bright if goblin else 'a54a21', FUR, .76)
        if goblin:
            # Recess the reddish cup into a thick cartilage rim.
            outline = [(-.010, -.037, .091), (-.066, -.029, .156), (-.186, .053, .292),
                       (-.109, .073, .236), (-.043, .067, .163), (.017, .033, .097)]
            cup = c+v(-.071, .016, .166*s)
            a = m.point(head, cup, '673e2f', 10)
            m.point(head, cup-.052*X, shadow, 10)
            for x, y, z in outline:
                p = c+v(x, y, z*s)
                m.point(head, p, bright, 10)
                m.point(head, .72*p+.28*cup+.022*X, 'b97158', 10)
            for i in range(6):
                b, d = a+2+2*i, a+2+2*((i+1) % 6)
                faces = [(a, b+1, d+1), (b+1, b, d), (b+1, d, d+1), (a+1, d, b)]
                m.tris.extend(faces if s > 0 else [t[::-1] for t in faces])
            for i in range(5):
                m.vane(head, c+v(-.043, .022-.023*i, .093*s),
                       c+v(-.213+.013*i, .012-.039*i, .129*s), .029, Z*s,
                       '544335', '999384', FUR, .54)
    return head


def scamp_teeth(m, head, c, master):
    jaw = m.bone('Jaw', head, c+v(.061, -.047))
    m.loft(jaw, 'a98d71', [(c+v(.096, -.114), .038, .033, '63503d'),
                           (c+v(.095, -.093), .055, .074), (c+v(.089, -.066), .049, .086)], 8, 10)
    for s in SIDES:
        m.tube(jaw, '291914', c+v(.137, -.069), c+v(.077, -.022, .089*s), .017, .006, 5)
        for i in range(4):
            p = c+v(.148-.012*i, -.073+.009*i, (.009+.018*i)*s)
            m.spike(jaw, 'dec58b', p, p+v(.001, .017+.005*(i % 2)), .009, CLOTH, 4)
    if master:
        m.loft(head, '633721', [(c+.037*Y, .141, .133, BOOT), (c+.055*Y, .145, .132),
                                (c+v(-.028, .084), .162, .149, '774427'),
                                (c+v(-.016, .123), .135, .111, BELT),
                                (c+v(.054, .165), .057, .041, BOOT)], 12, 7)
        for s in SIDES:
            p = c+v(.026, .054, .134*s)
            m.tube(head, GOLD, p, p+Z*s*.019, .016, n=6, finish=METAL)
        m.loft(head, BELT, [(c+v(.094, .046), .088, .112, BOOT),
                            (c+v(.101, .057), .086, .105)], 8, 7)
        m.sun(head, c+v(.137, .102), X, .047, rays=5)
    else:
        for i in range(-3, 4):
            m.vane(head, c+v(.053, .067, i*.024), c+v(-.165+.008*i*i, .144-.006*i*i, i*.033),
                   .029, Y, '483b34', 'ada699', FUR, 1)


def shackle(m, ankle, shin):
    m.loft(shin, IRON, [(ankle+Y*y+.61*y*X, r, r, col) for y, r, col in (
        (.023, .061, BRONZE), (.033, .069, IRON), (.099, .071, DARK), (.108, .074, STEEL))], 8, METAL)
    ball = ankle+v(-.33, .056, .031)
    m.loft(0, DARK, [(ball+.121*sin(h)*Y, .121*cos(h), .121*cos(h))
                     for h in (-1.36, -.81, -.28, .28, .81, 1.36)], 10, METAL)
    # Elliptical links with triangular cross-sections, alternating through each other.
    for i in range(5):
        t = i*.25
        p = ankle+v(-.024-.052*i, .063-.09*t+.087*t*t-.041*t, .025)
        u, w = (Y, Z) if i % 2 else (Z, Y)
        start = len(m.xyz)
        for j in range(6):
            a = j*tau/6
            radial = .035*X*cos(a)+.022*u*sin(a)
            for k in range(3):
                b = k*tau/3
                m.point(blend(shin, 0, t), p+radial+.008*(unit(radial)*cos(b)+w*sin(b)), IRON, METAL)
        for j in range(6):
            for k in range(3):
                a, b = start+3*j+k, start+3*j+(k+1)%3
                step = 3 if j < 5 else -15
                m.tris.extend([(a, b, a+step), (b, b+step, a+step)])


def scamp_legs(m, s, master):
    hip = v(-.05, .404, s*.071)
    knee = v(.127-.085*s, .266, .124*s)
    ankle = v(-.128*s-.026, .065, .154*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    skin = '968069'
    m.tube(thigh, skin, hip, knee, .071, .044, 7, 10)
    m.loft(shin, skin, [(ankle-.029*Y, .033, .031), (ankle*.6+knee*.4, .041, .04),
                        (knee-.02*Y, .047, .047, '705342'), (knee+.023*Y, .04, .044)], 7, 10)
    m.loft(foot, skin, [(ankle+v(.04,-.061), .102, .058, '664637'),
                        (ankle+v(.033,-.027), .091, .061), (ankle, .043, .037)], 7, 10)
    for j in range(4):
        p = ankle+v(.092, -.034, (j-1.5)*.032)
        q = p+v(.083-.008*j, -.01, (j-1.5)*.012)
        m.tube(foot, skin, p, q, .022, .017, 4, 10)
        m.spike(foot, LINEN, q, q+v(.026,-.019), .014, CLOTH, 4)
    if s > 0 and not master:
        shackle(m, ankle, shin)


def gremlin(m, spine):
    master = m.name == 'gremlin-master'
    skin = '968069'
    coat = '263776' if master else '806247'
    trim = BRONZE if master else '56382a'
    for s in SIDES:
        scamp_legs(m, s, master)
    m.loft(spine, coat, [(v(-.053,.397), .115, .134, coat, 0),
                         (v(-.025,.535), .106, .12), (v(.026,.701), .132, .142),
                         (v(.041,.791), .133, .157), (v(.057,.858), .089, .105)], 12, folds=.07)
    m.vane(spine, v(-.055,.844), v(-.145,.553), .074, -X, coat, ROYAL, TEAM, .99)
    hem = m.bone('Mantle', 0, v(-.04,.516))
    first = len(m.xyz)
    m.loft(hem, coat, [(v(-.061,.282), .19, .205, trim), (v(-.055,.311), .193, .208),
                       (v(-.034,.519), .129, .142, coat, 0)], 18, folds=.146)
    for i in range(36):
        m.xyz[first+i][1] += .067*cos(i*tau/18)+.039*(i%2)+.018*sin(i*tau/6)
    m.loft(0, BELT, [(v(-.03,.473), .138, .149, BOOT), (v(-.027,.527), .13, .146)], 11, 7)
    if master:
        m.sun(hem, v(.125,.398,.02), X, .054)
    else:
        # Uneven tatters run up over the belt line and split beneath it.
        for i in range(13):
            t = i*tau/13
            n = v(cos(t), 0, sin(t))
            root = v(-.036,.462)+.128*n
            tip = v(-.093,.204+.064*cos(t)+.031*sin(4*t))+.225*n
            m.vane(hem, root, tip, .057, n, '62442f', 'aa8c67', bend=.51)
        for s in SIDES:
            m.tube(spine, LINEN, v(-.039,.762,.127*s), v(.103,.824,.119*s), .032, .027, 6)
        for h in (.475,.493,.512):
            m.tube(0, LINEN, v(-.032,h), v(-.031,h+.013), .151, .15, 10)
    c = v(.203,.925 if master else .913)
    head = workshop_face(m, spine, c, True)
    scamp_teeth(m, head, c, master)
    if master:
        axis = direction(-.31)
        up = np.cross(Z, axis)
        stock = m.bone('Stock', spine, v(0,.733))
        chamber = v(.264,.565)
        m.tube(spine, BOOT, v(.110,.817,.139), v(.129,.536,-.114), .046, .044, 6, 7)
        for i in range(5):
            p = v(.161,.786-.042*i,.142-.041*i)
            m.tube(spine, BELT, p, p+v(-.005,.044,-.042), .022, n=6, finish=7)
            m.tube(spine, GOLD, p, p+v(.005,-.019,.02), .021, n=6, finish=METAL)
        m.loft(0, LINEN, [(v(-.282,.373,.172),.014,.016,IVORY),
                          (v(-.216,.384,.172),.063,.041),
                          (v(-.136,.449,.158),.056,.048),
                          (v(-.093,.516,.145),.044,.039,BELT)], 7, CLOTH, X, Y)
        for s in SIDES:
            p = v(.294,.61,s*.081)
            m.tube(stock,GOLD,p,p+.018*s*Z,.027,n=6,finish=METAL)
        m.tube(stock, '744329', chamber-.357*axis-.059*up, chamber, .064, .052, 6, 6)
        m.loft(stock, BRONZE, [(chamber+axis*d,r,r,col) for d,r,col in
               [(-.056,.054,DARK),(.009,.077,BRONZE),(.057,.081,GOLD),(.078,.081,BRONZE),
                (.233,.059,BRONZE),(.247,.073,GOLD),(.266,.067,BELT),(.378,.126,BRONZE),
                (.393,.132,GOLD),(.4,.11,EDGE),(.357,.091,INK)]], 9, METAL, axis, up)
        m.bone('Grip', stock, chamber+.4*axis, label='muzzle')
    for s in SIDES:
        if master:
            h = chamber+(.204 if s < 0 else -.084)*axis-.051*up+s*.037*Z
            elbow = v(.026 if s > 0 else .19, .524, s*.222)
        else:
            h = v(.038 if s > 0 else .367, .347 if s > 0 else .46, .238*s)
            elbow = v(-.052 if s > 0 else .181, .561, .196*s)
        a = v(.028,.755,s*.141)
        upper = m.bone('Support' if master else 'Fist', stock if master else spine, a, s)
        fore = m.bone('Forearm', upper, elbow, s)
        grip = m.bone('Grip', fore, h, s)
        m.tube(upper, skin, a, elbow, .048, .033, 7, 10)
        m.loft(upper, coat, [(a-.181*(elbow-a), .042, .046, trim), (a, .077, .081),
                            (a+.24*(elbow-a), .067, .071), (a+.285*(elbow-a), .067, .07, trim)],
               9, CLOTH, unit(elbow-a), Z)
        m.loft(fore, skin, [(elbow, .037,.038), (elbow*.67+h*.33,.039,.037),
                            (h,.024,.021,skin,grip)], 7, 10, unit(h-elbow), Z)
        m.oval(grip, skin, h, (.052,.068,.036), 6, 10)
        for j in range(4):
            p = h+v(.024*(j-1.5),-.025,.019*s)
            q = p+v(.016 if master else (j-1.5)*.015, -.024 if master else -.071,-.011*s)
            m.tube(grip, skin, p, q, .017,.012,4,10)
            m.tube(grip, skin, q, q+v(.017,-.015,-.029*s), .012,.006,4,10)
        m.tube(grip, skin, h+.036*X, h+v(.061,-.03,-.02*s), .017,.01,5,10)


def ironbeard(m, spine, guard):
    c = v(.083,.941)
    head = workshop_face(m, spine, c, False)
    beard = m.bone('Plume', head, c+v(.077,-.064), label='braid')
    # Thick moustache above a deep central lock and two bound side braids.
    m.loft(beard, 'a74314', [(c+v(.173,-.338),.017,.021,'6a2811'),
                              (c+v(.149,-.221),.057,.072),
                              (c+v(.084,-.116),.092,.116,'b7571f'),
                              (c+v(.059,-.042),.061,.113,'733316')], 12, FUR, folds=.21)
    for s in SIDES:
        m.vane(beard, c+v(.157,-.043), c+v(.142,-.158,.098*s), .043,
               X, 'd77128', '63301c', FUR, .88)
        m.vane(beard, c+v(.013,.031,.102*s), c+v(.166,-.191,.094*s), .041,
               s*Z, '76341b', 'c65a1b', FUR, .37)
        m.loft(beard, '974220', [(c+v(.171,-.322,.062*s), .009,.009),
                 (c+v(.18,-.279,.065*s),.026,.028,'bd5923'),
                 (c+v(.159,-.248,.064*s),.043,.032),
                 (c+v(.178,-.214,.073*s),.035,.035,'d26c28'),
                 (c+v(.156,-.179,.075*s),.046,.044),
                 (c+v(.161,-.138,.082*s),.043,.047,'c25e21'),
                 (c+v(.091,-.084,.089*s),.044,.047)], 6, FUR, folds=.12)
        p = c+v(.177,-.259,.063*s)
        m.tube(beard, GOLD if guard else BRONZE, p-.024*Y, p+.019*Y, .034, .043, 6, METAL)
    trim = GOLD if guard else '83604a'
    steel = '8a909a' if guard else '665950'
    m.loft(head, steel, [(c+.021*Y,.136,.14,DARK),
                        (c+.027*Y,.144,.146,trim), (c+.049*Y,.141,.141,trim),
                        (c+.053*Y,.134,.139), (c+.101*Y,.109,.115),
                        (c+.146*Y,.055,.057), (c+.156*Y,.018,.02)], 11, 13 if guard else METAL)
    m.vane(head, c+.169*Y, c+v(.145,.033), .019, v(1,1), trim, trim, METAL, 1.86)
    if guard:
        m.vane(head, c+v(.155,.047), c+v(.163,-.038), .018, X, GOLD, EDGE, METAL)
    else:
        for i in range(-3,4):
            m.oval(head, BRONZE, c+v(.146*cos(.51*i),.037,.146*sin(.51*i)), (.009,.008,.009), 4, METAL)


def mine_boot(m, s, guard):
    hip = v(0,.419,.107*s)
    knee = v(.093-s*.085,.239,.167*s)
    ankle = v(-.099*s,.073,.19*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    steel = '9b9ba0'
    cloth = steel if guard else '634839'
    trim = GOLD if guard else 'ac9274'
    mat = 13 if guard else 7
    m.loft(thigh, cloth, [(knee-.039*Y,.078,.073,DARK if guard else BOOT),
                          (knee+.012*Y,.094,.084), (hip,.119,.10)], 7, mat)
    m.loft(shin, cloth, [(ankle-.021*Y,.073,.072),
                         (ankle+.027*Y,.068,.064), (knee-.067*Y,.086,.084),
                         (knee-.044*Y,.091,.09,trim),
                         (knee-.021*Y,.085,.081)], 7, mat)
    toe = v(.063,0,.022*s)
    m.loft(foot, cloth, [(ankle+toe-.073*Y,.139,.081,BOOT),
                         (ankle+toe-.056*Y,.14,.08,BRONZE if guard else BELT),
                         (ankle+toe-.026*Y,.134,.081),
                         (ankle+toe*.3+.018*Y,.087,.074)], 8, mat)
    if guard:
        m.loft(shin, STEEL, [(knee+v(.062,-.058),.047,.062,GOLD),
                              (knee+v(.054,.0),.066,.084), (knee+v(.033,.065),.067,.071,GOLD)], 6, 13)
    else:
        for i in range(3):
            p = ankle+(knee-ankle)*(.07+.16*i)+.074*X
            m.tube(shin, 'a0805e', p+v(-.015,.014,.046), p+v(-.015,-.004,-.046), .007, n=4)


def miner_coat(m, spine, guard):
    coat = '263c83' if guard else '60402f'
    trim = GOLD if guard else '895736'
    m.loft(spine, coat, [(v(0,.442), .179,.204,coat,0),
                     (v(0,.608),.177,.199), (v(.011,.752),.197,.248),
                     (v(0,.831),.178,.254), (v(0,.899),.116,.152)], 12, CLOTH if guard else 7)
    m.loft(0, coat, [(.285*Y,.23,.27,trim), (.319*Y,.228,.268),
                     (.481*Y,.19,.207)], 14, folds=.08)
    m.loft(0, BOOT, [(.448*Y,.199,.23),(.524*Y,.195,.221)], 10, 7)
    m.sun(0, v(.202,.486), X, .047, rays=5)
    cape = m.bone('Mantle', spine, v(-.1,.844))
    fabric = coat if guard else '736758'
    start = len(m.xyz)
    m.loft(cape, fabric, [(v(-.295,.156),.066,.34,trim), (v(-.284,.186),.068,.339),
                       (v(-.204,.55),.061,.285), (v(-.119,.852),.096,.263)],
           14, CLOTH if guard else FUR, folds=.16)
    for i in range(28):
        t = i*tau/14
        m.xyz[start+i] += v(.044*sin(t),.046*sin(3*t)+.06*cos(t),.035)
    m.vane(cape, v(-.213,.79), v(-.384,.25,.016), .106, -X, ROYAL, COBALT, TEAM, .47)
    m.loft(spine, '70655b', [(v(-.066,.764),.192,.325,'65544a'),
                      (v(-.048,.823),.232,.303,'998376'),
                      (v(-.034,.88),.199,.263,'c0af95'),
                      (v(-.037,.914),.136,.174)], 16, FUR, folds=.147)
    if guard:
        m.loft(0, ROYAL, [(v(.229,.216),.016,.075,GOLD), (v(.228,.247),.017,.079),
                           (v(.202,.464),.014,.063)], 7)
        m.sun(0, v(.249,.317), X, .041, rays=5)
        for s in SIDES:
            p = v(.061,.381,s*.207)
            m.loft(0, STEEL, [(p-.064*Y,.126,.094,GOLD),
                               (p-.044*Y,.124,.091), (p+.029*Y,.105,.067),
                               (p+.044*Y,.114,.081,GOLD), (p+.079*Y,.108,.073)], 7, 13)
    if not guard:
        m.loft(0, BELT, [(v(.166,.313,.141),.034,.063,BOOT), (v(.181,.386,.134),.05,.069),
                         (v(.156,.473,.123),.047,.071)], 6, 7)
        m.tube(0, BOOT, v(.182,.421,.074), v(.182,.421,.191), .043, n=6, finish=7)
        m.oval(0, BRONZE, v(.235,.404,.14), (.015,.021,.015), 5, METAL)
        for s in SIDES:
            for i in range(4):
                p = v(.143-.079*i,.842,.183*s)
                m.vane(cape,p,p+v(-.068,-.163,s*.147),.063,s*Z,'b2a08a','514639',FUR,.39)


def forge_tool(m, grip, h, axis, guard):
    edge = np.cross(axis, Z)
    tip = h+(.312 if guard else .253)*axis
    base = h-axis*(.296 if guard else .412)
    m.tube(grip, WOOD if guard else '72432b', base, tip, .021,.03,7,6)
    for p in (base,tip-.148*axis):
        m.tube(grip, GOLD if guard else IRON, p-.018*axis,p+.031*axis,.037,.036,7,METAL)
    if guard:
        # Draw the inner hook and blade crescent with a bevel on each face.
        m.tube(grip, IRON, tip-.1*axis,tip+.064*axis,.049,.043,7,METAL)
        start = len(m.xyz)
        for y, inner, outer in [(-.239,.169,.175),(-.157,.102,.221),(-.068,.025,.248),
                                 (.043,.021,.257),(.128,.086,.235),(.198,.179,.19)]:
            p = tip+axis*y
            for d, z, col in ((inner,-.019,IRON), (outer-.023,-.017,STEEL),
                              (outer,0,PALE), (outer-.023,.017,STEEL), (inner,.019,IRON)):
                m.point(grip,p+edge*d+Z*z,col,13)
            if y != -.239:
                m.join(start,5)
                start += 5
    else:
        m.loft(grip, IRON, [(tip+t*edge,w,w,c) for t,w,c in
                            [(-.167,.092,STEEL),(-.151,.11,IRON),(.139,.11,'746969'),(.158,.092,STEEL)]],
               4,METAL,edge,axis+Z)
        for i in range(6):
            p = h-axis*(.095+.047*i)
            m.tube(grip, '4a3228', p, p+.013*axis, .029,.03,5,7)


def aegis(m, grip, hand):
    facing = unit(X+.28*Z)
    side = np.cross(Y,facing)
    c = hand+.067*facing
    outline = [(.0,.346),(.184,.263),(.213,.13),(.186,-.154),(.122,-.262),(0,-.377)]
    outline += [(-x,y) for x,y in outline[1:-1][::-1]]
    start = len(m.xyz)
    for k,(scale,depth,col) in enumerate([(1,-.04,BOOT),(1,-.004,BRONZE),(.965,.011,GOLD),
                                          (.893,.016,GOLD),(.877,.005,'4d5059')]):
        for x,y in outline:
            m.point(grip,c+side*x*scale+Y*y*scale+facing*(depth-x*x*.72),col,METAL)
        if k:
            m.join(start+10*(k-1),10)
    a = m.point(grip, c-.041*facing, IRON, METAL)
    b = m.point(grip, c+.023*facing, STEEL, METAL)
    for i in range(10):
        j = (i+1)%10
        m.tris.extend([(a,start+i,start+j),(b,start+40+j,start+40+i)])
    m.sun(grip,c+.028*facing, facing, .151,rays=7)


def dwarf(m, spine):
    guard = m.name == 'dwarf-defender'
    miner_coat(m, spine, guard)
    ironbeard(m, spine, guard)
    for s in SIDES:
        mine_boot(m, s, guard)
        hand = (v(.316,.549,-.206) if guard else v(.196,.442,-.26)) if s < 0 else v(.137,.493,.34)
        elbow = v(-.013,.573,s*.319)
        hub = v(0,.762,.228*s)
        upper = m.bone('Shield' if s<0 else 'UpperArm',spine,hub,s)
        fore = m.bone('Forearm' if s<0 else 'Elbow',upper,elbow,s)
        wrist = m.bone('Grip' if s<0 else 'Sword',fore,hand,s)
        metal = STEEL if guard else '755240'
        trim = GOLD if guard else BELT
        mat = 13 if guard else 7
        if guard:
            m.loft(upper,metal,[(hub-.137*Y,.124,.115,trim),
                                (hub-.121*Y,.119,.108), (hub-.057*Y,.111,.11)], 8, mat)
        m.loft(upper,metal,[(elbow-.02*Y,.084,.085,BOOT,fore),
                            (hub-.089*Y,.112,.127), (hub-.061*Y,.14,.139,trim),
                            (hub,.143,.141), (hub+.051*Y,.109,.122)],8,mat)
        axis = unit(hand-elbow)
        m.loft(fore,metal,[(elbow-.05*axis,.068,.072),
                           (elbow+.049*axis,.094,.084,trim), (hand-.099*axis,.076,.079),
                           (hand-.061*axis,.071,.074,trim), (hand,.046,.048,BOOT,wrist)],7,mat,axis,Z)
        p = v(.124,.825,.18*s)
        m.tube(upper, trim, p,p+.031*X,.041,.045,7,METAL)
        tool = direction(.91 if guard else .818)
        m.oval(wrist, BOOT if guard else SKIN,hand,(.065,.077,.066),6,7 if guard else 10)
        for i in range(4):
            p = hand+tool*(i-1.5)*.026+.037*Z*s
            m.tube(wrist,BOOT if guard else SKIN,p,p+v(.047,-.021,-.039*s),.017,n=4,finish=7 if guard else 10)
        m.tube(wrist, BOOT if guard else SKIN, hand+v(.019,.046,-.024*s),
               hand+v(.064,.008,-.014*s),.022,.017,5,7 if guard else 10)
        if s>0:
            forge_tool(m,wrist,hand,tool,guard)
        elif guard:
            aegis(m,wrist,hand)


def gargoyle(m, spine):
    # A crouching roof sentinel. The haunches sit outside the braced arms.
    black = m.name.startswith('obsidian')
    rock, edge, shade = ('37394a', '686d83', '151722') if black else ('928d89', 'bcb7b1', '544f4d')
    stone = 14
    m.loft(spine, rock, [
        (v(-.105, .202), .108, .125, shade, 0), (v(-.117, .346), .181, .187, rock, 0),
        (v(-.086, .51), .164, .161), (v(-.025, .695), .212, .239),
        (v(.044, .813), .211, .239), (v(.083, .924), .143, .145),
        (v(.144, .978), .105, .107)], 10, stone)
    m.vane(spine, v(-.079, .897), v(-.26, .449), .061, -X, ROYAL, COBALT, TEAM, .72)
    c = v(.247, .99)
    head = m.bone('Skull', spine, c-.109*X)
    jaw = m.bone('Jaw', head, c-.069*Y)
    m.loft(head, rock, [(c-.082*Y, .102, .093, shade), (c-.044*Y, .129, .125),
                        (c+.024*Y, .123, .129), (c+.079*Y, .105, .111),
                        (c+.111*Y, .056, .054)], 9, stone)
    m.loft(head, rock, [(c+v(.123, -.075), .055, .087, shade),
                        (c+v(.127, -.044), .068, .081),
                        (c+v(.104, -.007), .046, .059, edge)], 7, stone)
    m.loft(jaw, rock, [(c+v(.156, -.146), .013, .016), (c+v(.101, -.105), .078, .079),
                       (c+v(.103, -.081), .084, .089, shade)], 7, stone)
    for s in SIDES:
        side = s*Z
        # A low scowl, high cheekbones and a deep, swept ear.
        m.vane(head, c+v(.118, -.02, .014*s), c+v(.072, .008, .112*s),
               .014, X, shade, FROST if black else edge, LIGHT if black else stone)
        m.vane(head, c+v(.145, -.008, .001*s), c+v(-.005, .068, .151*s),
               .039, X+side, rock, edge, stone, .76)
        m.vane(head, c+v(.146, -.071, .054*s), c+v(-.02, .001, .139*s),
               .037, side, shade, rock, stone, .88)
        m.vane(head, c+v(.041, -.043, .092*s), c+v(-.118, .097, .226*s),
               .064, X, shade, edge, stone, .38)
        m.spike(head, shade, c+v(.18, -.037, .017*s), c+v(.18, -.056, .056*s), .01, stone)
        for i in range(3):
            p = c+v(.172-i*.012, -.064, s*(.021+i*.023))
            m.spike(head, edge, p, p-.024*Y, .01, stone, 4)
        horn = c+v(.005, .066, s*.071)
        path = [(-.09, .074, .054), (-.16, .168, .087), (-.264, .207, .115),
                (-.33, .199, .132)] if black else [(-.052, .044, .045), (-.068, .097, .035),
                                                   (-.046, .139, .009), (-.016, .151, -.003)]
        m.loft(head, rock, [(horn, .058, .057, shade)] + [
            (horn+v(x, y, z*s), r, r, color) for (x, y, z), r, color in zip(
                path, (.051, .036, .021, .003), (rock, rock, edge, edge))],
            6, stone, unit(v(-1, .83 if black else 2)), Z)
        # Chiselled chest, deltoid, biceps, and knotted wrist.
        m.oval(spine, rock, v(.154, .732, s*.098), (.113, .132, .107), 7, stone)
        a, b, hand = v(.066, .756, .212*s), v(.086, .482, .234*s), v(.281, .092, .175*s)
        upper = m.bone('Fist', spine, a, s)
        fore = m.bone('Forearm', upper, b, s)
        claw = m.bone('Grip', fore, hand, s)
        m.oval(upper, rock, a, (.141, .171, .127), 8, stone)
        m.loft(upper, rock, [(b, .076, .071), (b+v(.035, .109), .105, .098),
                             (a-.051*Y, .098, .087, shade), (a, .098, .088)], 7, stone)
        m.loft(fore, rock, [(hand, .07, .073), (hand+v(-.044, .102), .058, .058),
                            (.55*b+.45*hand, .079, .075), (.85*b+.15*hand, .099, .096),
                            (b+Y*.047, .072, .072)], 7, stone)
        m.vane(fore, b+.092*side, hand+.042*side, .057, side, edge, rock, stone, .89)
        hip, knee, ankle = v(-.144, .308, .151*s), v(.013, .42, .302*s), v(-.182, .098, .355*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        m.loft(thigh, rock, [(hip-.157*Y, .065, .072), (hip+side*.061, .167, .133),
                             (knee, .145, .125), (knee+.108*Y, .091, .093)], 8, stone)
        m.loft(shin, rock, [(ankle, .065, .076), (ankle+v(.033, .101), .067, .071),
                            (knee+v(-.018, -.108, .065*s), .09, .085),
                            (knee+.033*side, .104, .095)], 7, stone)
        for joint, palm in ((claw, hand), (foot, ankle)):
            m.loft(joint, rock, [(palm+v(.05, -.072), .128, .11, shade),
                                 (palm+v(.044, -.024), .124, .103),
                                 (palm+.034*Y, .069, .074)], 7, stone)
            for i in (-1, 0, 1):
                p = palm+v(.129-.028*abs(i), -.044, i*.073)
                m.tube(joint, rock, p+v(-.063, .024, -.023*i), p, .042, .034, 5, stone)
                m.spike(joint, edge, p, p+v(.074, -.047, .024*i), .032, stone, 5)
        if black:
            m.vane(spine, v(.245, .773, .128*s), v(.266, .68, .01*s), .006, X, ICE, ICE, LIGHT, 1)
            m.vane(fore, b+.114*side, hand+v(-.064, .14, .097*s), .007, side, ICE, ICE, LIGHT)
        sentinel_wing(m, spine, s, black, rock, edge, shade)
    tail = m.bone('Tail', 0, v(-.171, .327))
    m.loft(tail, rock, [(v(-.162, .312), .088, .088), (v(-.337, .133), .064, .057),
                         (v(-.565, .077), .036, .048), (v(-.723, .158), .009, .008)],
           6, stone, -X, Z)


def sentinel_wing(m, spine, s, black, rock, edge, shade):
    root = v(-.111, .792, .128*s)
    hub = v(-.196, 1.283, s*(.394 if black else .256))
    wing = m.bone('Wing', spine, root, s)
    fan = m.bone('Forewing', wing, hub, s)
    m.loft(wing, rock, [(root, .086, .089), (.46*hub+.54*root-.07*X, .07, .073),
                        (hub, .048, .052, edge)], 7, 14, unit(hub-root), X)
    m.spike(fan, edge, hub, hub+v(.087, .055, -.018*s), .041, 14)
    # The stone membrane cups between each pair of curved spines.
    tips = [(-.175, .578, .113), (-.402, .284, .63), (-.44, .191, .94),
            (-.485, .379, 1.056), (-.466, .707, 1.02)] if black else [
                (-.171, .541, .113), (-.51, .074, .19), (-.64, .298, .251),
                (-.662, .555, .301), (-.582, .911, .337)]
    for i, (x, y, z) in enumerate(tips):
        tip = v(x, y, s*z)
        mid = .53*hub+.47*tip+v(-.075, .047, .113*s)
        m.loft(fan, edge, [(hub, .038, .034), (mid, .035, .034, rock), (tip, .007, .01)],
               5, 14, unit(tip-hub), Z)
        if i:
            crease = (prev+tip)*.38+.24*hub
            bend = (back+mid)*.5-.026*s*Z
            start = len(m.xyz)
            normal = unit(np.cross(back-hub, mid-hub))
            contour = ((hub, rock), (back, rock), (bend, shade), (mid, rock),
                       (prev, edge), (crease, rock), (tip, edge))
            for sign in SIDES:
                for position, col in contour:
                    m.point(fan, position+.009*normal*sign, col, 14)
            for a, b, c in ((0, 1, 2), (0, 2, 3), (1, 4, 5), (1, 5, 2), (2, 5, 6), (2, 6, 3)):
                m.tris.extend([(start+a, start+c, start+b),
                               (start+7+a, start+7+b, start+7+c)])
            for a, b in ((0, 1), (1, 4), (4, 5), (5, 6), (6, 3), (3, 0)):
                m.tris.extend([(start+a, start+b, start+a+7), (start+b, start+b+7, start+a+7)])
            if black and i % 2:
                m.vane(fan, bend, crease, .009, X, FROST, ICE, LIGHT)
        prev, back = tip, mid


def construct(m, spine):
    # All suits are built around a dark, articulated core. The iron cuirass
    # hangs in a shallow arch. The enchanted one drops to a central keel.
    royal = m.name == 'animated-armor'
    metal = 13 if royal else METAL
    plate, trim, dark = ('a4a8aa', 'e1aa48', '34303b') if royal else ('76685f', 'aa7750', '392e2b')
    width = .234 if royal else .266
    gilded = m.name == 'golden-golem'
    if gilded:
        metal, plate, trim, dark = 13, 'dc993e', 'ffd780', '5a3924'

    def studs(joint, positions):
        for p in positions:
            m.oval(joint, trim, p, (.013, .013, .013), 4, METAL)

    def shell(joint, center, rings, peak, n=12):
        # Tapered, raised lips with a shaped front, returning round the back.
        start = len(m.xyz)
        m.loft(joint, plate, [(center+y*Y, x, z, col) for y, x, z, col in rings], n, metal)
        for i in range(start, len(m.xyz)):
            a = tau*(i-start)/n
            p = m.xyz[i]
            p[1] += peak * max(0, cos(a))**4
            if royal:
                p[0] += .017*max(0, cos(a))**10

    def leaf(joint, root, normal, w):
        # Fluted gold inlay following the arc of the plate.
        across = np.cross(normal, Y)
        m.vane(joint, root, root+w*Y, .102*w, normal, BRONZE, EDGE, METAL, .34)
        for s in SIDES:
            for i in range(2):
                start = root + (.12+.27*i)*w*Y
                end = start+w*(.38*s*across+.32*Y-.15*normal)
                m.vane(joint, start, end, .074*w, normal, GOLD, EDGE, METAL, .81)

    m.loft(spine, dark, [(v(0, .391), .143, .181, dark, 0), (v(0, .51), .159, .187),
                         (v(0, .664), .155, .178), (v(0, .866), .168, .221)], 14, METAL)
    shell(spine, v(0, .683), [
        (-.027, .187, width*.83, dark), (-.015, .194, width*.86, trim),
        (.032, .202, width*.93, plate), (.133, .21, width*1.03, plate),
        (.22, .176, width*.96, plate), (.262, .142, width*.73, trim)],
        -.054 if royal else .047, 16)
    if gilded:
        # Faceted blue compass rose set directly into the convex breast.
        center = v(.218, .798)
        peak = m.point(spine, center+.028*X, '476df0', METAL)
        for i in range(16):
            a = tau*i/16
            r = (.091 if i%4 == 0 else .075) if i%2 == 0 else .03
            radial = Y*cos(a)+Z*sin(a)
            p = center + r*radial - 1.53*r*r*X
            m.point(spine, p, '1b365e' if i%2 else ROYAL, METAL)
            m.point(spine, p+.011*radial-.003*X, trim, METAL)
            j, k = peak+1+2*i, peak+1+2*((i+1)%16)
            m.tris.extend([(peak, j, k), (j, j+1, k), (k, j+1, k+1)])
        for s in SIDES:
            for i in range(6):
                y = .69 + .041*i
                p = v(.156-.022*(i/5)**3, y, s*(.145+.035*sin(tau*i/10)))
                studs(spine, [p])
    elif royal:
        leaf(spine, v(.226, .67), X, .193)
    else:
        studs(spine, [v(.198*cos(t), .689+.047*max(0, cos(t))**4, .229*sin(t))
                      for t in (tau*i/18 for i in range(18))])
    for i in range(2 if royal else 1):
        shell(spine, v(0, .594+.059*i), [
            (0, .178, .189, trim), (.012, .183, .192, plate),
            (.073, .164, .179, dark)], -.042 if royal else 0)
    shell(0, v(0, .419), [
        (0, .166, .221, trim), (.044, .181, .216, plate), (.136, .164, .186, plate),
        (.155, .165, .191, trim)], -.071 if royal else -.038)
    m.vane(spine, v(-.167, .905), v(-.199, .573), .085, -X, ROYAL, COBALT, TEAM, .72)
    shell(spine, v(0, .927), [(0, .16, .164, trim), (.021, .162, .162, plate),
                              (.065, .116, .117, trim)], -.031)
    head = m.bone('Skull', spine, v(.015, .964))
    c = v(.031, 1.063)
    # Recessed slit under a projecting brow. The sword carrier also has a
    # vertical vent in its lower visor.
    shell(head, c, [(-.1, .092, .105, dark), (.008, .091, .105, '0d0e13'),
                    (.026, .112, .117, trim if royal else dark),
                    (.049, .106, .115, plate), (.086, .093, .1, plate),
                    (.116, .065, .069, plate), (.128, .027, .028, trim)], -.016 if royal else 0)
    if gilded:
        # The eye slit stops at the temples. The bronze hood curls round it.
        m.loft(head, ICE, [(c+v(.085,.003),.027,.073), (c+v(.085,.016),.029,.073,FROST)],
               10, LIGHT)
    for i in range(15):
        a = (i/14-.5)*(tau-(.46 if royal else .024))
        start = len(m.xyz)
        for y, r, col in ((-.103, .12, trim), (-.092, .118, plate),
                          (-.01, .109, plate), (0, .111, dark)):
            if gilded and abs(a) < 2.5 and y == 0:
                y, r, col = .044, .111, plate
            m.point(head, c+v(-r*cos(a), y, r*sin(a)), col, metal)
        if i:
            for j in range(start, start+3):
                m.tris.extend([(j-4, j, j+1), (j-4, j+1, j-3)])
    if royal:
        m.loft(head, GOLD, [(c+v(.121, .004), .009, .009), (c+v(.08, .121), .032, .012),
                            (c+v(.025, .159), .032, .012), (c+v(-.102, .139), .02, .009),
                            (c+v(-.127, .023), .012, .009)], 6, METAL, -X, Z)
    else:
        studs(spine, [v(.16*cos(t), .948-.031*max(0, cos(t))**4, .16*sin(t))
                      for t in (tau*i/14 for i in range(14))])

    for s in SIDES:
        side = s*Z
        hip = v(0, .476, .121*s)
        knee = v(.069-.063*s, .287, .156*s)
        ankle = v(-.047-.117*s, .079, .188*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        m.loft(thigh, plate, [(knee, .081, .079, dark), (.58*knee+.42*hip, .097, .094),
                              (hip, .113, .102)], 9, metal)
        for i in range(2):
            shell(thigh, hip+v(.029, -.066*i, .043*s), [
                (-.017, .117, .109, trim), (0, .119, .108, plate), (.082, .098, .087, plate)], -.016, 9)
        m.loft(shin, plate, [(ankle-.007*Y, .094, .082, trim), (ankle+.014*Y, .095, .081),
                             (.66*ankle+.34*knee, .067, .069), (.21*ankle+.79*knee, .091, .091),
                             (knee, .082, .088, dark)], 10, metal)
        shell(shin, knee+.018*X, [
            (-.042, .091, .107, trim), (-.018, .095, .115, plate), (.031, .095, .113, plate),
            (.053, .079, .104, trim)], -.029, 10)
        if royal:
            leaf(shin, knee+v(.126, -.051), X, .092)
        else:
            studs(shin, [knee+v(.092, .014, .072*t) for t in SIDES])
        toe = v(.075, 0, .022*s)
        m.loft(foot, plate, [(ankle+toe-.079*Y, .164, .099, dark),
                            (ankle+toe-.059*Y, .164, .099, trim),
                            (ankle+toe-.022*Y, .153, .098),
                            (ankle+.56*toe+.008*Y, .131, .093),
                            (ankle+.036*Y, .079, .076)], 10, metal)
        for j in range(3 if royal or gilded else 1):
            p = ankle+(1.07+.5*j)*toe-.022*j*Y
            shell(foot, p, [(-.021, .085, .104, trim), (-.012, .084, .103, plate),
                            (.013, .067, .089, plate)], -.009, 8)
        carry = royal and s == 1
        shoulder = v(0, .857, s*width)
        elbow = v(-.039, .641, s*(width+.102))
        hand = v(.155, .492, s*(width+.165)) if carry else v(.111, .407, s*(width+.114))
        upper = m.bone('UpperArm' if carry else 'Fist', spine, shoulder, s)
        fore = m.bone('Elbow' if carry else 'Forearm', upper, elbow, s)
        grip = m.bone('Sword' if carry else 'Grip', fore, hand, s)
        m.tube(upper, dark, shoulder, elbow, .107, .087, 9, METAL)
        for i in range(2 if royal or gilded else 1):
            shell(upper, shoulder+v(0, -.113-i*.052, s*(.052+.023*i)), [
                (-.03, .124, .112, trim), (-.017, .128, .115, plate),
                (.064, .109, .101, plate)], .021, 10)
        shell(upper, shoulder+.036*side, [(-.078, .171, .148, trim), (-.057, .176, .152, plate),
                                         (.041, .154, .143, plate), (.097, .113, .115, plate),
                                         (.12, .055, .061, trim)], .022, 12)
        if royal:
            leaf(upper, shoulder+v(0, -.054, s*.193), side, .133)
            m.vane(upper, shoulder+v(.161, -.064), shoulder+v(-.008, .185), .06, X,
                   BRONZE, GOLD, METAL, 1.3)
        else:
            studs(upper, [shoulder+v(.174*cos(t), -.036, s*(.04+.154*sin(t)))
                          for t in (tau*i/12 for i in range(12))])
        axis = unit(hand-elbow)
        m.oval(fore, dark, elbow, (.101, .12, .102), 8, METAL)
        m.loft(fore, plate, [(elbow, .103, .107, trim), (elbow+.018*axis, .108, .11),
                             (elbow+.072*axis, .121, .119), (elbow+.093*axis, .112, .11, trim),
                             (hand-.099*axis, .087, .083), (hand-.065*axis, .095, .092, trim),
                             (hand-.034*axis, .087, .083, plate, blend(fore, grip, .65))],
               10, metal, axis, Z)
        blade = unit(v(1, .387, -.31)) if carry else unit(v(.022, .67, .72*s))
        if gilded:
            # Rows of shallow rivets follow the forged lip of the vambrace.
            tangent = unit(np.cross(axis, Z))
            for offset, radius in ((.025,.112), (np.linalg.norm(hand-elbow)-.069,.093)):
                studs(fore, [elbow+axis*offset+radius*(tangent*cos(t)+Z*sin(t))
                             for t in (tau*i/8 for i in range(8))])
            studs(shin, [ankle+.033*Y+v(.087*cos(t), 0, .081*sin(t))
                         for t in (tau*i/8 for i in range(8))])
            studs(thigh, [hip+v(.029+.117*cos(t), -.067, .043*s+.108*sin(t))
                          for t in (tau*i/9 for i in range(9))])
        m.oval(grip, plate, hand, (.099, .107, .096), 8, metal)
        for i in range(4):
            q = hand+.039*(i-1.5)*blade
            q += v(.014, -.052, .042) if carry else v(.069, -.031)
            m.tube(grip, plate, q+.036*side, q-.062*Y, .034, .032, 6, metal)
            m.tube(grip, dark, q-.063*Y, q-.052*Y-.067*side, .029, .023, 5, METAL)
        m.tube(grip, plate, hand+.081*side, hand+.077*X-.009*Y+.021*side, .047, .035, 7, metal)
        if carry:
            guard = hand+.14*blade
            m.tube(grip, BRONZE, hand-.161*blade, guard, .026, n=7, finish=METAL)
            m.oval(grip, GOLD, hand-.171*blade, (.036, .037, .04), 7, METAL)
            across = unit(np.cross(Z, blade))
            m.loft(grip, SILVER, [(guard, .046, .016), (guard+.047*blade, .052, .019),
                                  (guard+.354*blade, .032, .014), (guard+.467*blade, .001, .002)],
                   4, METAL, blade, across)
            for t in SIDES:
                end = guard+.096*t*across
                m.tube(grip, GOLD, guard, end, .032, .022, 7, METAL)
                m.spike(grip, GOLD, end, end+.05*blade, .024)
            m.sun(grip, guard+.023*Z, Z, .047)


def arcanist_head(m, spine, skin, hair, woman, size=1, bald=False):
    """Sculpt brow, nasal bridge, cheeks and chin on one continuous surface."""
    c = v(.031, 1.034+.048*(size-1))
    neck = c-v(.019, .089*size)
    head = m.bone('Skull', spine, neck)
    m.loft(spine, skin, [(v(0, .878), .077*size, .091*size), (neck, .042*size, .044*size),
                         (c-.044*size*Y, .043*size, .043*size, skin, head)], 8, 10)
    # Profile radii run down the bridge, under the iris, across the cheek and around the temple.
    dark = '202239' if woman or bald else '503534'
    rows = [(-68, 56, 49, 28, 22, -19), (-53, 62, 54, 30, 39, -28),
            (-41, 65, 53, 37, 43, -39), (-34, 62, 54, 43, 45, -49),
            (-23, 78, 56, 46, 49, -55), (-11, 67, 58, 48, 51, -64),
            (-2, 64, 51, 41, 51, -67), (9, 64, 60, 48, 52, -67),
            (38, 55, 53, 39, 49, -60), (60, 36, 34, 24, 37, -43),
            (69, 14, 11, 8, 15, -20)]
    start = len(m.xyz)
    for k, (h, nose, mid, cheek, w, back) in enumerate(rows):
        section = [(nose, 0), (mid+6, .18), (mid, .46), (cheek, .78), (0, 1), (.74*back, .73), (back, 0)]
        for j in range(-6, 6):
            x, z = section[abs(j)]
            r = w*z
            y = h+.113*x+max(0, -h-34)*z*z*.64
            tone = dark if k == 2 and abs(j) < 2 else skin
            idx = m.point(head, c+.001*size*v(x, y, r if j < 0 else -r), tone, 10)
            if (k == 6 and abs(j) in (1, 2, 3)) or (k == 3 and abs(j) < 2):
                m.colours[idx] *= .44
        if k:
            m.join(start+12*(k-1), 12)
    last = len(m.xyz)-12
    for i in range(1, 11):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])
    for s in SIDES:
        glow = woman or bald
        eye = c+size*v(.058, .004, .023*s)
        m.vane(head, eye+size*v(.004, -.001, -.012*s), eye+size*v(-.006, .002, .013*s),
               size*.004, X, FROST if glow else SHADOW, SNOW if glow else LINEN, LIGHT if glow else CLOTH)
        m.vane(head, c+size*v(.064, .013, s*.008), c+size*v(.049, .021, .04*s),
               .005*size, X, dark, hair, FUR)
        m.oval(head, skin, c+size*v(0, -.009, .05*s), size*v(.011, .018, .008), 4, 10)
    if not bald:
        m.loft(head, hair, [(c+size*v(-.039, -.058), .043*size, .05*size),
                            (c+size*v(-.027, .013), .064*size, .067*size),
                            (c+size*v(-.008, .053), .078*size, .063*size),
                            (c+size*v(-.012, .077), .053*size, .043*size)], 10, FUR)
    return head, c


def streamer(m, joint, points, radii, colours, finish=FUR, n=5):
    """A tapered sweep with an independent bend and colour at each station."""
    axis = unit(points[-1]-points[0])
    across = Z if abs(axis[2]) < .8 else X
    m.loft(joint, colours[0], [(p, r, .74*r, col) for p, r, col in zip(points, radii, colours)],
           n, finish, axis, across)


def arcanist_hand(m, wrist, p, skin, forward, s, scale, hold=False):
    if hold:
        # Keep the finger joints around the shaft as the relic tilts.
        m.loft(wrist, skin, [(p+v(-.009, -.039), .023, .022), (p-.009*X, .031, .031),
                             (p+v(-.012, .038), .025, .025)], 6, 10)
        for i in range(4):
            q = p+Y*(.026-.017*i)
            m.tube(wrist, skin, q+.023*Z, q+.021*X-.014*Z, .012, .008, 4, 10)
        m.tube(wrist, skin, p+v(-.018, .031, -.019), p+v(.025, -.008, -.014), .015, .009, 4, 10)
        return
    along = unit(forward)
    across = unit(np.cross(along, Y if abs(along[1]) < .86 else X))
    m.loft(wrist, skin, [(p-.045*scale*along, .022*scale, .018*scale),
                         (p, .033*scale, .019*scale), (p+.029*scale*along, .036*scale, .013*scale)],
           6, 10, along, across)
    for i in (-1.5, -.5, .5, 1.5):
        a = p+scale*(along*.023+across*i*.016)
        b = a+scale*(along*(.052-.006*abs(i))+across*.007*i+Y*.018)
        if scale > 1:
            b -= .012*scale*Y
            m.tube(wrist, skin, b, b+scale*v(.014, .021, .002*i), .009*scale, .005*scale, 4, 10)
        m.tube(wrist, skin, a, b, .011*scale, .008*scale, 4, 10)
    m.tube(wrist, skin, p, p+scale*(.038*along+.047*s*across+.021*Y), .015*scale, .008*scale, 4, 10)


def caster(m, spine):
    snow = m.name in ('snow-maiden', 'enchantress')
    queen = m.name == 'enchantress'
    mage = m.name == 'mage'
    coat = 'a4b9d1' if snow else '28224c' if mage else '34364a'
    trim = FROST if snow else 'd39b45' if mage else '876748'
    skin = 'bccde1' if snow else 'c48764'
    hair = 'e3eafa' if snow else 'a9a7a5' if mage else '3b2823'
    steps = {}
    for s in SIDES:
        ankle = v(-.082*s-.033, .058, s*.083)
        thigh = m.bone('Thigh', 0, v(0, .493, s*.066), s)
        shin = m.bone('Shin', thigh, v(.04-s*.043, .286, s*.079), s)
        foot = m.bone('Hoof', shin, ankle, s)
        steps[s] = shin
        m.loft(foot, skin if snow else BOOT, [(ankle+v(.045, -.058), .098, .04, trim),
                                               (ankle+v(.044, -.037), .097, .042),
                                               (ankle+v(.007, .004), .057, .039),
                                               (ankle+.121*Y, .042, .043, coat, shin)], 6, 10 if snow else 7)
    breast(m, spine, coat, .126 if snow else .154, .093 if snow else .109, waist=.63 if snow else .76)
    # The outer folds sweep back into a train. The front fold follows the leading foot.
    hem = m.bone('Mantle', 0, .542*Y)
    rings = 24 if snow else 20
    start = len(m.xyz)
    for j in range(rings):
        theta = j*tau/rings
        front = cos(theta)
        trail = (1-front)**2*.25
        low = .017+(0 if snow else .051)+.04*max(0, front)**4
        low += .027*(1+sin(theta*3+.4))
        for i, t in enumerate((0, .034, .077, .32, .63, .85, 1)):
            a = theta+t*(.875 if snow else .217)
            r = (1-.19*(j % 2)*(1-.67*t))*(1+.049*sin(3*a))
            w = .111+(.172 if snow else .153)*(1-t)**1.39
            x = r*cos(a)*w*.91-trail*(1-t)**2*(.301 if snow else .141)
            p = v(x, low+(.612-low)*t, r*w*sin(a))
            dye = trim if i == 1 or (mage and j % 5 == 1) else 'f2f4ff' if snow and j % 2 == 0 else coat
            skinning = blend(hem, steps[1 if p[2] > 0 else -1], .64*(1-t)**2*(1-trail))
            k = m.point(0 if i == 6 else skinning, p, dye, CLOTH)
            if j % 2 and dye == coat:
                m.colours[k] *= .44
    for j in range(rings):
        a, b = start+7*j, start+7*((j+1) % rings)
        for i in range(6):
            m.tris.extend([(a+i, a+i+1, b+i), (a+i+1, b+i+1, b+i)])
    head, c = arcanist_head(m, spine, skin, hair, snow)
    plume = m.bone('Plume', head, c-.045*X)
    if snow:
        for i in range(-4, 5):
            p = c+v(-.015, .069-.005*abs(i), i*.014)
            rise = -.287 if queen else -.115
            lift = .047*cos(2*i)
            streamer(m, plume, [p, p+v(-.088, .014+lift, .012*i), p+v(-.201, rise*.38+.033*i, .017*i),
                                p+v(-.285+.032*sin(3*i), rise*.84+lift+.043*i, .025*i),
                                p+v(-.356+.003*i*i, rise+.042*i, .019*i),
                                p+v(-.307+.004*i*i, rise+.042*i-.043, .011*i)],
                     [.031, .042, .034, .023, .013, .002], [SNOW, hair, PALE, '8eabcd', PALE, SNOW], n=6)
            z = .037*i
            m.vane(hem, v(.084-.008*abs(i), .628, z*.56), v(.162-.018*abs(i), .128+.032*(i%3), 1.38*z),
                   .054, X, ICE if queen else '8799ba', SNOW, 15, .81)
        for s in SIDES:
            for i in range(5):
                p = v(.086-.032*i, .823+.014*i, .081*s)
                m.vane(spine, p, p+v(-.18, .141-.013*i, .138*s), .042, X, '4972a7' if queen else PALE,
                       FROST if queen else SNOW, 15, .47)
        # Ice follows the waist down the windward folds in sweeping shards.
        for s in SIDES:
            for i in range(5):
                q = v(.131-.018*i, .62-.073*i, .057*s)
                m.vane(hem, q, q+v(-.188-.049*i, -.161, .132*s), .046,
                       v(.68, .15, s), '477eac' if queen else '93a8cb', PALE, 15, .95)
            for i in range(4):
                p = v(.09, .846-.016*i, .088*s)
                m.vane(spine, p, v(.083+.007*i, .669-.022*i, -.047*s), .037,
                       X, '6f94bb', SNOW, 15, .94)
        if queen:
            for i in range(-5, 6):
                a = .468*i
                p = c+v(.069*cos(a), .041, .063*sin(a))
                m.spike(head, ICE if i%2 else FROST, p,
                        p+v(-.048-.022*abs(i), .139-.012*abs(i), .011*i), .02, 15, 5)
    else:
        for i in range(-5, 6):
            a = tau*i/12
            p = c+v(-.054*cos(a), .055, .061*sin(a))
            m.vane(plume, p, p+v(-.059, -.143+.002*i*i, .008*i), .043, Z, hair,
                   SILVER if mage else '553c2b', FUR, .56)
        # One draped fur mantle with an uneven lower edge and a V-shaped throat.
        start = len(m.xyz)
        m.loft(spine, '807c7f', [(.799*Y, .122, .192, '4e4541'), (.837*Y, .136, .214, '736968'),
                                 (.889*Y, .131, .201), (.931*Y, .112, .155, 'aca092'),
                                 (.953*Y, .085, .111)], 24, FUR, folds=.055)
        for j in range(start, len(m.xyz)):
            t = ((j-start)//24)/4
            a = tau*(j-start)/24
            p = m.xyz[j]
            p[1] -= .103*max(0, cos(a))**8+.035*sin(a)**4
            p[1] += .021*cos(11*a)*(1-t)**3
            if (j-start) % 2:
                m.colours[j] *= .73
        for s in SIDES:
            m.vane(spine, v(.071, .926, .117*s), v(.123, .745, .04*s), .023,
                   X, 'b5aa9b', '6f6366', FUR, .21)
        m.loft(0, BELT, [(.543*Y, .13, .159), (.557*Y, .13, .159, trim),
                         (.606*Y, .123, .146), (.617*Y, .119, .142, trim)], 10, 7)
        for s in SIDES:
            m.vane(spine, v(.106, .928, .116*s), v(.152, .746), .045, X, trim, coat, bend=.3)
            m.vane(hem, v(.137, .576, .061*s), v(.244, .099, .126*s), .062, X, coat, trim, bend=.4)
        if mage:
            m.tube(head, GOLD, c+.033*Y, c+.052*Y, .078, n=10, finish=13)
            for s in SIDES:
                m.sun(spine, v(.148, .847, .09*s), X, .041, rays=5)
                m.tube(0, GOLD, v(.122, .603, .017*s), v(.17, .392+.031*s, .026*s), .006, .004, 5, METAL)
            for i in range(-3, 4):
                p = c+v(.063-.009*abs(i), -.041, i*.013)
                m.vane(head, p, p+v(.019, -.077+.012*abs(i), .004*i), .024, X, SILVER, STEEL, FUR)
            for i in range(3):
                m.sun(hem, v(.15+.034*i, .463-.128*i), X, .047, rays=5)
        else:
            m.loft(0, BELT, [(v(.017, .412, .164), .084, .027, BRONZE),
                              (v(.013, .511, .172), .072, .029, '674126'),
                              (v(.01, .55, .142), .068, .024)], 5, 7)
            m.sun(0, v(.018, .473, .195), Z, .043)
            for s in SIDES:
                m.tube(0, LINEN, v(.134, .603, s*.017), v(.184, .396+s*.023, s*.026), .008, .005, 5, 6)
                m.tube(0, trim, v(.184, .396+s*.023, s*.026), v(.195, .319+s*.023, s*.026), .008, .013, 6, 6)
                m.vane(spine, v(.079, .852, s*.118), v(.127, .61, -.071*s), .037, X, BELT, BRONZE, 7, .52)
                for i in range(4):
                    p = v(-.091, .841, s*(.091+.039*i))
                    m.vane(spine, p, p+v(-.173, -.61+.042*i, .044*s), .076, Z, coat, '1f202c', bend=.86)
            for i in range(7):
                theta = i*tau/7
                n = v(cos(theta), .0, sin(theta))
                p = c+v(.067*cos(theta), .037, .065*sin(theta))
                m.vane(plume, p, p+v(-.039, -.057+.023*sin(3*theta), .024*sin(theta)),
                       .026, n, '271922', '754e39', FUR, .76)
    for s in SIDES:
        cast = s < 0
        rod = not cast and (queen or mage)
        hand = v(.354, .803, -.237) if cast else v(.066, .737, .384) if rod else v(-.033, .438, .256)
        root = v(0, .864, .127*s if snow else .156*s)
        elbow = v(.147 if cast else -.056, .66, .2*s)
        upper = m.bone('Cast' if cast else 'Relic', spine, root, s)
        fore = m.bone('Forearm', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        r = .043 if snow else .073
        m.loft(upper, skin if snow else coat, [(root-.047*(elbow-root), r, r), (root*.71+elbow*.29, r*1.14, r),
                     (elbow, r*.76, r*.76, skin if snow else coat, fore)], 7, 10 if snow else CLOTH, elbow-root, Z)
        axis = unit(hand-elbow)
        if snow:
            m.loft(fore, skin, [(elbow-.02*axis, .031, .03), (elbow+.061*axis, .039, .035),
                                (hand, .021, .021, skin, wrist)], 7, 15 if queen else 10, axis, Z)
        else:
            end = hand-.065*axis
            if cast or rod:
                fall = unit(v(axis[0], 0, axis[2]))
                width = np.cross(fall, Y)
                cuff = end-.136*Y
                m.loft(fore, coat, [(elbow-.075*Y-.068*fall, .074, .126),
                                    (elbow-.116*Y, .066, .166),
                                    (cuff-.052*fall, .08, .204),
                                    (cuff-.015*fall, .082, .206, trim),
                                    (cuff, .081, .208, trim),
                                    (cuff+.004*fall, .074, .197, INK),
                                    (cuff-.027*fall, .068, .17, INK)], 10, CLOTH, fall, width, .13)
            else:
                m.loft(fore, coat, [(elbow, .072, .077),
                                    (end-.119*axis, .088, .079),
                                    (end-.049*axis, .073, .082, trim),
                                    (end, .046, .044)], 10, CLOTH, axis, Z, .16)
            m.tube(fore, skin, hand-.17*axis, hand, .038, .022, 6, 10, wrist)
        arcanist_hand(m, wrist, hand, skin, X if cast else Z if rod else -Y+.21*X, s, 1, rod)
        if cast:
            orb = hand+v(.056, .108)
            m.bone('Grip', wrist, orb, label='muzzle')
            if mage:
                m.oval(wrist, 'f38c19', orb, (.061, .082, .061), 7, LIGHT)
                for i in range(-2, 3):
                    m.vane(wrist, orb+v(-.024, -.045, .023*i), orb+v(.031, .166-.026*abs(i), .029*i),
                           .031, Z, 'ff5421', EDGE, LIGHT, .33)
            elif snow:
                m.oval(wrist, '4a81cf', orb, (.082, .101, .082), 10, 15)
                for i in range(7):
                    d = v(cos(i*tau/7), .23*sin(i*tau/7), sin(i*tau/7))
                    p = orb+.087*d
                    m.vane(wrist, p, p+.089*np.cross(Y, d)+.051*Y, .015, d, ICE, SNOW, LIGHT)
            else:
                m.sun(wrist, orb, unit(X+Z), .078, True, 6)
                m.tube(wrist, ICE, orb-.063*Y, orb+.06*Y, .012, n=6, finish=LIGHT)
        elif rod:
            p = hand+.347*Y
            m.tube(wrist, ICE if queen else WOOD, hand-.703*Y, p, .015, .012, 7, 15 if queen else 6)
            m.tube(wrist, trim, p-.092*Y, p+.038*Y, .023, .034, 7, METAL)
            if queen:
                m.loft(wrist, ICE, [(p, .019, .014), (p+v(-.042, .089), .076, .023),
                                    (p+v(-.083, .178), .051, .014), (p+v(.088, .304), .003, .005, SNOW)],
                       5, 15)
            else:
                centre = p+.111*Y
                ring(m, wrist, centre, Y, unit(X-Z), .089, .009, n=9)
                ring(m, wrist, centre, unit(Y+.6*Z), X, .069, .006, BRONZE, 7)
                m.oval(wrist, EDGE, centre, (.032, .046, .032), 6, LIGHT)


def vortex(m, skin, royal):
    """Tapering spiral wisps follow a bowed axis and gather into the waist."""
    base, mid, light = ('19255d', '263b89', '7793db') if royal else ('353643', '596073', '9499a7')
    tail = m.bone('Train', 0, v(0, .51))
    tip = m.bone('Tail', tail, v(-.117, .26))

    def path(u):
        sweep = sin(tau*u*1.28-.68)*(1-u)
        return v(-.16*(1-u)-.176*sweep if royal else -.085*(1-u)-.153*sweep,
                 .008+.548*u, .038*sin(u*tau*1.52)*(1-u))

    def follow(u):
        return blend(tip, tail, min(1., u*1.85)) if u < .73 else blend(tail, 0, (u-.73)/.27)

    def radius(u):
        return .006+.128*sin(u*2.52)**2+.048*u

    count = 13
    rings = 20
    start = len(m.xyz)
    for k in range(rings):
        t = k/(rings-1)
        p = path(t)
        for i in range(count):
            angle = tau*i/count+3.4*t
            r = radius(t)*(1+.115*sin(angle*4+10*t))
            m.point(follow(t), p+r*v(cos(angle), .14*sin(3*angle), -sin(angle)),
                    skin if k > 15 else mid if i % 4 else base, CLOTH)
        if k:
            m.join(start+count*(k-1), count)
    for i in range(1, count-1):
        m.tris.append((start, start+i+1, start+i))
        end = start+count*(rings-1)
        m.tris.append((end, end+i, end+i+1))
    # Each wisp has its own dark underside and silver or cornflower crest.
    for j in range(9):
        start = len(m.xyz)
        for i in range(13):
            t = i/12
            u = .56*t+.053*j
            angle = j*1.86+4.12*t
            outward = v(cos(angle), 0, -sin(angle))
            p = path(u)+radius(u)*(.98+.14*sin(t*5))*outward
            p += v(-(.134 if royal else .08), .047, .042*sin(j))*(1-t)**2*min(1., .24*j)
            width = (.018+.023*sin(t*3))*(.48+u)*(.16+.94*sin(t*3.14))
            for z, height, paint in ((-1, .0, base), (0, 1, light if j%3 == 2 else skin),
                                     (1, .0, mid), (0, -.54, base)):
                m.point(follow(u), p+width*(z*Y+height*outward), paint, CLOTH)
            if i:
                m.join(start+4*(i-1), 4)


def spirit(m, spine):
    royal = m.name == 'djinn-sultan'
    skin, shadow, trim = ('4262b4', '233264', GOLD) if royal else ('737988', '454e65', '836544')
    radius = .177 if royal else .222
    anatomical = 10
    # The sternum and abdomen share a continuous skin. Ease each rib into the
    # flank so light rolls down the torso instead of outlining separate pieces.
    start = len(m.xyz)
    m.loft(spine, skin, [(.415*Y, .139, .154, shadow, 0),
                         (.495*Y, .118, .154, skin, 0),
                         (.562*Y, .109 if royal else .14, radius*.69),
                         (.595*Y, .111 if royal else .142, radius*.70),
                         (.633*Y, .109 if royal else .144, radius*.72),
                         (v(.011, .671), .107 if royal else .141, radius*.77),
                         (v(.012, .707), .113 if royal else .15, radius*.84),
                         (v(.016, .745), .121 if royal else .156, radius*.94),
                         (v(.022, .791), .137 if royal else .171, radius),
                         (v(.021, .835), .135 if royal else .165, radius*1.06),
                         (.882*Y, .119 if royal else .144, radius*1.04),
                         (.933*Y, .093, radius*.73), (.995*Y, .071, .091)], 24, anatomical)
    for j in range(start, len(m.xyz)):
        p = m.xyz[j]
        if p[0] > .06:
            ridge = sin(12*abs(p[2]))**2
            row = (j-start)//24
            if row in (3, 5, 6, 8, 9):
                p[0] += (.005 if royal else .013)*ridge
            if row in (2, 4, 7):
                m.colours[j] *= .9
    vortex(m, skin, royal)
    m.vane(spine, v(-.1, .889), v(-.165, .673), .061, -X, ROYAL, COBALT, TEAM, .7)
    for s in SIDES:
        # Chest, rib cage, deltoids and latissimus taper down towards the smoke.
        pad = v(.101, .8, s*radius*.455)
        if royal:
            m.loft(spine, 'a56e2d',
                   [(pad-.068*Y, .048, .052, BRONZE),
                    (pad-.047*Y, .074, radius*.47, GOLD),
                    (pad-.012*Y, .088, radius*.53), (pad+.024*Y, .081, radius*.48),
                    (pad+.055*Y, .062, radius*.39, GOLD),
                    (pad+.069*Y, .037, .055, EDGE)], 12, 13)
        m.loft(spine, skin, [(v(-.049, .633, s*.081), .041, .03),
                             (v(-.055, .777, s*radius*.69), .072, .077),
                             (v(-.059, .877, s*radius*.65), .069, .078),
                             (v(-.01, .954, s*.063), .055, .045)], 9, anatomical)
        if royal:
            streamer(m, spine, [v(.111, .738), pad+v(.054, .009, .068*s), pad+v(.091, .011, .004*s),
                                pad+v(.081, .085, .019*s)], [.013, .018, .013, .002],
                     [BRONZE, EDGE, GOLD, EDGE], METAL)
            m.vane(spine, pad+v(.018, -.047, .083*s), v(.048, .589, s*.102), .023, X, GOLD, BRONZE, 13, .52)
            streamer(m, spine, [v(-.043, .953, s*.074), v(.061, .937, s*.091), v(.114, .889, .071*s),
                                v(.138, .872)], [.014, .016, .011, .014], [GOLD, EDGE, GOLD, GOLD], 13)
    head, c = arcanist_head(m, spine, skin, INK, royal, 1.16 if royal else 1.36, not royal)
    if royal:
        m.oval(spine, GOLD, v(.144, .88), (.026, .046, .031), 7, METAL)
        m.oval(spine, ICE, v(.164, .88), (.011, .026, .018), 6, 15)
        hair = m.bone('Plume', head, c-.061*X)
        for i in range(-6, 7):
            p = c+v(-.025, .064-.011*abs(i), .012*i)
            ripple = sin(i*2.7)
            streamer(m, hair, [p, p+v(-.114, -.035+.029*ripple, .009*i), p+v(-.219, -.083+.014*i, .016*i),
                               p+v(-.314, -.142+.053*ripple+.016*i, .022*i), p+v(-.414+.002*i*i, -.244+.019*i, .022*i),
                               p+v(-.371+.032*ripple, -.296+.025*i, .014*i)],
                     [.029, .049, .053, .044, .026, .003],
                     ['272234', '332b42', '1d1930', '2b2343', '171429', '686080'])
        m.tube(head, GOLD, c+.031*Y, c+.045*Y, .092, .089, n=14, finish=13)
        m.oval(head, EDGE, c+v(.093, .032), (.014, .033, .029), 6, METAL)
        for i, rad in enumerate((.164, .205, .119, .061)):
            ring(m, head, c+(.078+i*.037)*Y, X, unit(Z+.116*Y*(-1)**i), rad, .006, n=12)
        for s in SIDES:
            ring(m, head, c+v(-.002, -.055, s*.076), X, Y, .026, .005, n=8)
            m.vane(head, c+v(.004, -.075, s*.076), c+v(.006, -.128, s*.082),
                   .013, Z, GOLD, EDGE, METAL)
    for s in SIDES:
        hand = v(.208, .507-.024*s, s*.387) if royal else v(.097, .474-.039*s, s*.404)
        elbow = v(.013, .66, s*(.288 if royal else .336))
        shoulder = v(0, .859, s*radius)
        upper = m.bone('UpperArm', spine, shoulder, s)
        fore = m.bone('Elbow', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        d = unit(elbow-shoulder)
        r = .061 if royal else .094
        m.loft(upper, skin, [(shoulder-.79*r*d, r*.78, r*.82), (shoulder, r*1.22, r*1.26),
                             (shoulder+.66*r*d, r*1.12, r*1.19), (shoulder*.43+elbow*.57, r, r*1.11),
                             (elbow, r*.66, r*.69, skin, fore)], 11, anatomical, d, X)
        axis = unit(hand-elbow)
        band = hand-.079*axis
        m.loft(fore, skin, [(elbow-.041*axis, r*.47, r*.48), (elbow, .75*r, .72*r),
                            (elbow+.068*axis, r, .98*r), (band, .83*r, .77*r),
                            (hand, .57*r, .52*r, skin, wrist)], 10, anatomical, axis, Z)
        m.loft(fore, trim, [(band-.046*axis, r*1.09, r*1.07, BRONZE),
                            (band-.033*axis, r*1.12, r*1.11, trim),
                            (band-.021*axis, r*.99, r, EDGE if royal else IRON),
                            (band+.027*axis, r*.84, r*.83),
                            (band+.048*axis, r*.92, r*.92, EDGE if royal else BRONZE)],
               11, 13 if royal else METAL, axis, Z)
        arcanist_hand(m, wrist, hand, skin, v(.94, -.24, -.24*s), s, 1.5 if royal else 1.91)
        if royal:
            m.tube(upper, GOLD, shoulder+.078*d, shoulder+.102*d, .071, .069, n=10, finish=13)
            for i in SIDES:
                arc(m, wrist, hand+.042*X, hand+v(.155, .096+.076*i, .073*s), .045*Z, .006)
        else:
            chain(m, fore, band-.079*Y, band+v(-.081, -.296), 5)


def monumental_face(m, spine, c, naga):
    # Shared chisel planes. The Naga has a tapered pearl jaw, the giant's
    # cheekbones, brow and squared chin are sculpted from the same metal.
    head = m.bone('Skull', spine, c-v(.018, .087))
    skin, shadow, highlight = ('e0d6ce', '97888d', 'fff3eb') if naga else ('aca197', '665c58', 'd4cbc3')
    finish = 10 if naga else METAL
    k = 1 if naga else 1.16
    m.loft(spine, skin, [(v(0, .9), .071*k, .09*k), (c-.077*Y, .043*k, .042*k),
                         (c-.034*Y, .042*k, .043*k, shadow, head)], 9, finish)
    start = len(m.xyz)
    for i, (height, chin, rear, w) in enumerate((
            (-.079, .053, -.016, .018 if naga else .032), (-.067, .069, -.022, .037 if naga else .047),
            (-.048, .068, -.043, .048), (-.031, .067, -.053, .055), (-.014, .062, -.061, .057),
            (-.003, .055, -.066, .056), (.011, .064, -.071, .059), (.041, .054, -.062, .055),
            (.067, .036, -.045, .034), (.075, .011, -.029, .016))):
        for j in range(12):
            a = tau*j/12
            x = chin*cos(a) if cos(a) > 0 else -rear*cos(a)
            if j in (1, 11) and i == 4:
                x += .007
            y = height+(.018*sin(a)**2 if i < 2 else 0)
            tone = shadow if i == 5 or i == 0 else highlight if i == 4 else skin
            m.point(head, c+k*v(x, y, -w*sin(a)), tone, finish)
        if i:
            m.join(start+12*(i-1), 12)
    for i in range(1, 11):
        m.tris.extend([(start, start+i+1, start+i), (start+108, start+108+i, start+109+i)])
    m.loft(head, skin, [(c+k*v(.067, -.031), .009*k, .011*k, shadow),
                        (c+k*v(.071, -.024), .012*k, .01*k, highlight),
                        (c+k*v(.058, .009), .007*k, .006*k)], 5, finish)
    m.vane(head, c+k*v(.07, -.043, -.018), c+k*v(.07, -.043, .018), .004*k,
           X, '784748' if naga else DARK, shadow, finish)
    for s in SIDES:
        eye = c+k*v(.052, -.003, .026*s)
        m.oval(head, INK, eye, k*v(.005, .006, .014), 4, finish)
        m.oval(head, EDGE if naga else SHADOW, eye+.005*X, k*v(.003, .004, .005), 4, LIGHT if naga else CLOTH)
        m.vane(head, c+k*v(.062, .005, s*.008), c+k*v(.045, .016, s*.042), .005*k, X, INK, shadow)
    return head


def royal_coil(m):
    # Parallel-transport the cross section over the lifted S-curve so the
    # armoured hide remains continuous from the belt to the uncoiling tip.
    path = [(v(0, .594), .086), (v(-.018, .532), .117), (v(-.04, .464), .132),
            (v(-.041, .4), .135), (v(.011, .348), .126), (v(.094, .312), .116),
            (v(.145, .249, .012), .113)]
    for i in range(29):
        a = .24*i+.23
        r = .119-.00135*i
        # Widen the outer turn so the tail passes in front of the neck.
        extra = .238*min(1, max(0, (i-18)/6))
        path.append((v((.318+extra)*cos(a)-.107, r+.065*max(0, 1-.2*i),
                       (.297+extra)*sin(a)), r))
    path.extend([(v(.126, .064, .486), .064), (v(-.022, .048, .533), .046),
                 (v(-.132, .033, .536), .03), (v(-.229, .029, .528), .021),
                 (v(-.271, .042, .491), .011), (v(-.307, .074, .426), .003)])
    tail = m.bone('Tail', 0, path[5][0])
    sweep = m.bone('Train', tail, path[27][0])
    u = Z
    n = 14
    first = len(m.xyz)
    for i, (p, r) in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)][0]-path[max(i-1, 0)][0])
        u = unit(u-axis*np.dot(axis, u))
        w = np.cross(axis, u)
        joint = blend(0, tail, max(0, min(1, (i-3)/6))) if i < 24 else blend(tail, sweep, min(1, (i-24)/6))
        for j in range(n+1):
            angle = tau*j/n
            d = u*cos(angle)+w*sin(angle)
            paint = '48526c' if d[1] < -.25 else '627595' if d[1] < .6 else '94a3bc'
            idx = m.point(joint, p+r*d, paint, 16)
            m.finish[idx] = (16, j/n, i/(len(path)-1))
            if i and j:
                k = idx-n-2
                m.tris.extend([(k, k+1, idx-1), (k+1, idx, idx-1)])
    last = len(m.xyz)-n-1
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])


def crescent(m, wrist, hand, s, lower):
    axis = unit(v(.284, -1 if lower else 1, s*.39))
    edge = unit(np.cross(Z, axis))
    guard = hand+axis*.072
    m.tube(wrist, BELT, hand-.075*axis, guard, .013, n=6, finish=7)
    m.oval(wrist, GOLD, hand-.082*axis, (.02, .024, .021), 5, METAL)
    m.loft(wrist, GOLD, [(guard+t*edge+axis*(abs(t)*.32), r, .014)
                         for t, r in [(-.063, .008), (0, .029), (.063, .008)]], 6, 13, edge, axis)
    length = .388 if lower else .48
    m.loft(wrist, SILVER, [(guard+t*length*axis+t*t*.098*edge, r, .009, col)
                           for t, r, col in [(0, .019, IRON), (.24, .025, SILVER), (.57, .024, PALE),
                                           (.85, .016, SILVER), (1, .001, SNOW)]], 4, METAL, axis, edge)


def serpent(m, spine):
    queen = m.name == 'naga-queen'
    royal_coil(m)
    cobalt = '244897'
    skin = 'ded4cd'
    m.loft(spine, STEEL, [(v(0, .485), .121, .137, STEEL, 0), (.59*Y, .091, .097),
                          (.699*Y, .073, .082), (.775*Y, .089, .111),
                          (.854*Y, .108, .142), (.896*Y, .097, .135), (.931*Y, .071, .074)], 12, 16)
    m.vane(spine, v(-.076, .923), v(-.094, .591), .05, -X, ROYAL, COBALT, TEAM, .4)
    for i in range(3):
        y = .538+i*.047
        m.loft(spine, '646e81', [(y*Y, .128-.014*i, .154-.017*i, GOLD),
                                 ((y+.011)*Y, .128-.014*i, .154-.017*i),
                                 ((y+.065)*Y, .095-.012*i, .113-.011*i)], 12, 13)
    for s in SIDES:
        m.oval(spine, SILVER, v(.078, .822, s*.06), (.057, .061, .071), 8, 16)
        for i in range(4):
            p = v(.099, .643+i*.044)
            m.vane(spine, p, p+v(-.057, .069, .10*s), .013, X, EDGE, BRONZE, METAL, .34)
        for i in range(2):
            p = v(.121, .881-i*.284)
            m.vane(spine, p, p+v(-.132, .047, .124*s), .019, X, GOLD, BRONZE, METAL)
    for y in (.556, .857):
        p = v(.136, y)
        m.vane(spine, p-.069*Y, p+.062*Y, .057, X, BRONZE, EDGE, 13, .32)
        m.vane(spine, p-.042*Y+.021*X, p+.042*Y+.021*X, .028, X,
               cobalt if queen else IRON, ICE if queen else SILVER, 15 if queen else METAL)
    c = v(.029, 1.048)
    head = monumental_face(m, spine, c, True)
    hair = m.bone('Plume', head, c+v(-.055, .052))
    m.oval(head, INK, c+v(-.022, .031), (.083, .082, .077), 8, FUR)
    m.oval(hair, '281e22', c+v(-.106, .037), (.07, .084, .079), 8, FUR)
    m.tube(hair, GOLD, c+v(-.072, .048), c+v(-.092, .039), .072, .074, 9, 13)
    for i in range(-4, 5):
        d = .027*sin(i*3.1)
        m.loft(hair, INK, [(c+v(-.311+d, -.419+.087*abs(i), i*.027), .008, .006),
                           (c+v(-.183+d, -.247+.034*abs(i), i*.025), .044, .032, '41303a'),
                           (c+v(-.136+d, -.121, i*.013), .045, .037),
                           (c+v(-.071, .058, i*.008), .035, .023)], 5, FUR)
    for s in SIDES:
        m.vane(head, c+v(.045, .054), c+v(-.032, -.032, s*.081), .031, s*Z, INK, '322631', FUR, .72)
        m.vane(head, c+v(.014, -.023, s*.057), c+v(.014, -.087, s*.067), .013, s*Z, GOLD, EDGE, METAL)
    if queen:
        m.tube(head, GOLD, c+.034*Y, c+.054*Y, .081, .087, 12, 13)
        for i in range(9):
            normal = v(cos(tau*i/9), 0, sin(tau*i/9))
            p = c+.08*normal+.04*Y
            m.vane(head, p-.052*Y, p+.031*normal+(.103+.039*normal[0])*Y, .039, normal, BRONZE, EDGE, 13, .44)
        m.vane(head, c+v(.103, .024), c+v(.127, .12), .028, X, cobalt, ICE, 15)

    # Both ranks have four arms. The lower hands open on the initiate,
    # while the queen bears a second, reversed pair of curved swords.
    for s in SIDES:
        for i in range(2):
            shoulder = v(0, .87-i*.091, s*(.133-i*.022))
            elbow = v(.025, .769-i*.113, s*(.275-i*.042))
            hand = v(.168-i*.042, .858-i*.304, s*.374)
            label = 'low' if i else 'high'
            upper = m.bone('UpperArm', spine, shoulder, s, label)
            fore = m.bone('Elbow', upper, elbow, s, label)
            wrist = m.bone('Sword' if queen or not i else 'Grip', fore, hand, s, label)
            axis = unit(hand-elbow)
            m.loft(upper, skin, [(shoulder, .052, .054), (.56*shoulder+.44*elbow, .043, .039),
                               (elbow, .031, .033, skin, fore)], 7, 10, unit(elbow-shoulder), X)
            m.loft(fore, skin, [(elbow-.02*axis, .027, .03), (elbow+.047*axis, .038, .036),
                              (hand, .021, .022, skin, wrist)], 7, 10, axis, X)
            m.loft(fore, SILVER, [(elbow+.042*axis, .044, .044, GOLD), (elbow+.059*axis, .043, .042),
                                (hand-.051*axis, .029, .03), (hand-.033*axis, .03, .03, GOLD)], 8, 13, axis, X)
            m.oval(wrist, skin, hand, (.032, .043, .031), 6, 10)
            if queen or not i:
                # Fold the four knuckles over the hilt; the thumb hooks
                # beneath it on the reversed lower pair.
                for j in range(4):
                    q = hand+.017*(j-1.5)*Y
                    m.tube(wrist, skin, q+.022*s*Z, q+.029*X-.009*s*Z, .011, .009, 4, 10)
                m.tube(wrist, skin, hand+(.032 if not i else -.032)*Y,
                       hand+.032*X+.018*s*Z, .014, .009, 5, 10)
                crescent(m, wrist, hand, s, i)
            else:
                for j in range(4):
                    p = hand+.014*(j-1.5)*X
                    m.tube(wrist, skin, p, p+.076*axis-.013*Y, .008, .005, 4, 10)
            if not i:
                for j in range(3):
                    p = shoulder+v(0, .029-.032*j, .027*j*s)
                    m.loft(upper, SILVER, [(p-.011*Y, .084, .076, BRONZE), (p, .087, .078, GOLD),
                                         (p+.059*Y, .027, .025)], 8, 13)


def sentinel_leg(m, s, titan, bronze):
    hip = v(0, .54, s*.079)
    knee = v(.046-.094*s, .307, .126*s)
    ankle = v(-.021-.16*s, .066, s*.166)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    m.loft(thigh, bronze, [(knee-.025*Y, .054, .052), (knee+.052*Y, .072, .062),
                         (.52*knee+.48*hip+.017*X, .084, .073), (hip, .079, .077)], 10, METAL)
    m.oval(shin, bronze, knee+.037*X, (.049, .069, .056), 8, METAL)
    m.loft(shin, bronze, [(ankle, .043, .039), (.74*ankle+.26*knee, .046, .039),
                        (.34*ankle+.66*knee-.023*X, .075, .061), (knee, .054, .053)], 10, METAL)
    axis = unit(knee-ankle)
    toe = v(.065, 0, .027*s)
    m.loft(foot, '584032', [(ankle+toe-.066*Y, .115, .057, SHADOW),
                          (ankle+toe-.05*Y, .112, .059, GOLD if titan else BOOT),
                          (ankle+toe-.023*Y, .106, .056, SILVER if titan else bronze),
                          (ankle+.28*toe+.03*Y, .052, .045)], 10, METAL)
    if titan:
        start = len(m.xyz)
        m.loft(shin, '99979d', [(ankle, .067, .059, GOLD), (ankle+.021*Y, .058, .052),
                               (ankle*.64+knee*.36, .065, .061), (knee, .085, .076),
                               (knee+.016*Y, .087, .078, GOLD)], 12, 13, axis, X)
        for i in range(start, len(m.xyz)):
            a = tau*(i-start)/12
            m.xyz[i][1] += .067*max(0, cos(a))**4*max(0, (i-start)//12-2)*.5
        m.vane(shin, knee+.09*X+.078*Y, ankle+.069*X, .036, X, GOLD, BRONZE, METAL, .56)
    else:
        for i in range(3):
            p = ankle+(i*.026-.009)*axis
            m.tube(shin, BOOT, p, p+.03*axis, .056, .055, 9, 7)
        for i in range(5):
            p = ankle+v(.14-.01*abs(i-2), -.031, s*(.025*i-.026))
            m.oval(foot, bronze, p, (.028, .018, .014), 5, METAL)
    for i in range(3):
        q = ankle+toe*(1.9-.48*i)+(.014*i-.02)*Y
        m.tube(foot, GOLD if titan else BOOT, q-.046*Z, q+.052*Z, .011, n=6, finish=METAL if titan else 7)


def sentinel(m, spine):
    titan = m.name == 'titan'
    bronze = 'a89a90'
    for s in SIDES:
        sentinel_leg(m, s, titan, bronze)
    m.loft(spine, bronze, [(v(0, .477), .107, .145, bronze, 0), (.592*Y, .099, .115),
                         (.71*Y, .118, .145), (.84*Y, .149, .209), (.914*Y, .117, .219),
                         (.957*Y, .092, .121), (.99*Y, .066, .08)], 14, METAL)
    for s in SIDES:
        m.oval(spine, bronze, v(.103, .842, s*.093), (.078, .093, .109), 10, METAL)
        for i in range(3):
            m.oval(spine, bronze, v(.098+.011*i, .627+.061*i, .044*s), (.041, .045, .049), 8, METAL)
        for i in range(3):
            m.vane(spine, v(.131, .631+i*.055, s*.063), v(.043, .69+i*.057, s*(.145+.016*i)),
                   .038, X, GOLD if titan else '8e8279', bronze, METAL, .38)
    m.vane(spine, v(-.137, .857), v(-.12, .584), .083, -X, ROYAL, ROYAL, TEAM, .43)
    # A folded hide and belt under the two overlapping tiers of gilded pteruges.
    m.loft(0, BOOT, [(.348*Y, .174, .207), (.432*Y, .149, .197), (.543*Y, .116, .153)], 20, 7, folds=.12)
    m.loft(0, BOOT, [(.518*Y, .131, .163, GOLD if titan else SHADOW), (.537*Y, .135, .164),
                   (.587*Y, .127, .144, GOLD if titan else BOOT)], 14, 13 if titan else 7)
    if titan:
        for row in range(2):
            for i in range(14):
                a = (i+.5*row)*tau/14
                out = v(cos(a), 0, sin(a))
                across = np.cross(Y, out)
                p = v(.14*cos(a), .557+.014*row, .16*sin(a))
                q = p+out*(.08-.025*row)-Y*(.226-.083*row)
                m.loft(0, SILVER, [(q, .006, .009, GOLD), (q+.039*Y, .046, .012, IRON),
                                 (p+.014*out, .032, .012, BRONZE)], 4, 13, Y, across)
                m.vane(0, q+.043*Y+.011*out, p+.025*out, .023, out, SILVER, EDGE, METAL)
        for i in range(3):
            p = v(.156, .585+i*.037)
            for s in SIDES:
                m.vane(spine, p, v(.025, .667+i*.036, s*.152), .025, X, BRONZE, EDGE, 13, .4)
    else:
        m.vane(0, v(.137, .55), v(.218, .293), .112, X, '756456', '433732', 7, .28)
        for s in SIDES:
            m.tube(0, IRON, v(.138, .521, .048*s), v(.138, .581, .048*s), .007, n=5, finish=METAL)
            m.tube(0, IRON, v(.138, .552+.029*s, -.048), v(.138, .552+.029*s, .048), .007, n=5, finish=METAL)
    c = v(.043, 1.083)
    head = monumental_face(m, spine, c, False)
    trim = GOLD if titan else '786d61'
    m.loft(head, bronze, [(c+.016*Y, .101, .091, trim), (c+.029*Y, .106, .094),
                        (c+.069*Y, .092, .077), (c+.097*Y, .061, .055), (c+.104*Y, .022, .02)], 12, 13)
    for s in SIDES:
        p = c+v(0, .023, s*.079)
        m.vane(head, p+.027*Y, p-.104*Y+.023*X, .042, s*Z, bronze, trim, METAL, .27)
        m.oval(head, trim, p+v(.012, -.015, .009*s), (.018, .021, .01), 6, METAL)
        for i in range(4):
            q = c+v(-.061, .019, .016*i*s)
            m.vane(head, q, q+v(-.021, -.131+.01*i, .023*s), .024, s*Z, IRON, PALE, FUR, .44)
    if titan:
        plume = m.bone('Plume', head, c+.104*Y)
        for i in range(17):
            a = .89+i*.134
            d = direction(a)
            p = c+v(-.023, .024)
            m.vane(plume, p+.078*d, p+.257*d-.062*X, .039, Z, '817568', IVORY, FUR, .41)
            q = p+.109*d
            m.tube(plume, BRONZE, q, p+.109*direction(a+.134), .018, n=5, finish=METAL)
    for s in SIDES:
        throw = titan and s < 0
        shoulder = v(0, .891, s*.206)
        elbow = v(.165, .985, -.287) if throw else v(-.038, .679, s*.296)
        hand = v(.367, 1.114, -.303) if throw else v(.129, .494+.024*s, s*.281)
        # A high guard at rest. The two opposing pitch channels swing the
        # lightning down into a level cast and let it rise during recoil.
        upper = m.bone('DrawArm' if throw else 'Fist', spine, shoulder, s)
        fore = m.bone('Bow' if throw else 'Forearm', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        axis = unit(hand-elbow)
        m.oval(upper, bronze, shoulder, (.092, .104, .094), 9, METAL)
        m.loft(upper, bronze, [(shoulder, .068, .071), (.5*(shoulder+elbow)+.016*X, .089, .073),
                             (elbow, .053, .054, bronze, fore)], 10, METAL, unit(elbow-shoulder), Z)
        m.loft(fore, bronze, [(elbow-.031*axis, .048, .052), (elbow+.068*axis, .077, .068),
                            (hand, .042, .044, bronze, wrist)], 10, METAL, axis, Z)
        m.loft(fore, IRON if titan else '533d32', [(elbow+.072*axis, .081, .078, trim),
                           (elbow+.089*axis, .074, .073), (hand-.047*axis, .052, .051),
                           (hand-.032*axis, .058, .057, trim)], 9, 13 if titan else 7, axis, Z)
        if titan:
            for i in range(3):
                q = shoulder+v(0, .052-.047*i, s*.027*i)
                m.loft(upper, SILVER, [(q, .117, .112, GOLD), (q+.015*Y, .118, .111),
                                     (q+.075*Y, .066, .058, IRON)], 10, 13)
        m.oval(wrist, bronze, hand, (.053, .066, .059), 7, METAL)
        for i in range(4):
            p = hand+(.026*(i-1.5))*Y+.024*X
            q = p+(v(.072, .041, .013*i) if throw else v(.031, .003, -.041*s))
            m.tube(wrist, bronze, p+.03*s*Z, q, .019, .015, 5, METAL)
            m.tube(wrist, bronze, q, q+(v(.046, -.003, .014) if throw else -.035*X), .015, .011, 5, METAL)
        m.tube(wrist, bronze, hand+.044*Y, hand+v(.077, .021, -.03*s), .024, .016, 6, METAL)
        if throw:
            origin = hand+v(.058, .071)
            end = origin+v(.247, .148)
            arc(m, wrist, origin, end, .032*Y, .017)
            for i in SIDES:
                arc(m, wrist, origin, end+v(-.069, .037*i, .065*i), .028*Z, .009)
            m.bone('Grip', wrist, end, label='muzzle')


def thane_leg(m, s, storm):
    hip = v(0, .555, .101*s)
    knee = v(.069+.047*s, .301, .163*s)
    ankle = v(-.035+.084*s, .07, .197*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    cloth, hide = '504755', '4b3935'
    m.loft(thigh, cloth, [(knee-.036*Y, .067, .071, SHADOW),
                          (knee-.01*Y, .098, .089), (knee+.031*Y, .083, .076, DARK),
                          (.45*knee+.55*hip, .11, .113), (hip, .11, .109)],
           10, folds=.1)
    m.loft(shin, hide, [(ankle, .061, .057), (.63*ankle+.37*knee, .063, .064),
                         (.25*ankle+.75*knee, .087, .08), (knee, .072, .077, SHADOW)], 9, 7)
    toe = v(.055, 0, .014*s)
    m.loft(foot, hide, [(ankle+toe-.07*Y, .138, .071, SHADOW),
                         (ankle+toe-.051*Y, .139, .072), (ankle+toe-.018*Y, .124, .071),
                         (ankle+.041*Y, .067, .061)], 10, 7)
    # Cross-bound leather puttees or chased bronze greaves.
    edge = GOLD if storm else '866951'
    if storm:
        m.loft(shin, IRON, [(ankle+.01*Y, .072, .066, GOLD),
                             (.44*ankle+.56*knee, .081, .078), (knee, .092, .089, GOLD)], 9, 13)
    for i in range(3):
        for sign in SIDES:
            start = len(m.xyz)
            for j in range(10):
                a = tau*j/10
                for d in (-.026, .026):
                    t = .18+.249*i+.121*sign*sin(a)+d
                    center = ankle*(1-t)+knee*t
                    r = (.076 if storm else .066)+.026*t
                    m.point(shin, center+v(r*cos(a),0,-r*sin(a)), edge, METAL if storm else 7)
            for j in range(10):
                a, b = start+2*j, start+2*((j+1)%10)
                m.tris.extend([(a, b, a+1), (b, b+1, a+1)])
    m.tube(shin, edge, knee-.057*Y,knee-.028*Y,.091,.092,9,13 if storm else 7)
    for i in range(2):
        center = ankle+v(.062+.044*i,.011-.016*i,.014*s)
        for side in SIDES:
            m.tube(foot, '786653',center,center+v(0,-.037,.067*side),.012,n=5,finish=7)
    # Ragged split skirt, individually weighted to the moving thighs.
    col = '867571' if not storm else '776050'
    m.loft(thigh, col, [(.64*knee+.36*hip, .125, .126, 'b39772'),
                         (.36*knee+.64*hip, .124, .129),
                         (hip+.056*Y, .104, .104, hide, 0)], 12, 13 if storm else 7, folds=.07)
    for i in range(7):
        a = i*tau/10-.33
        p = .58*knee+.42*hip+v(.115*cos(a), .016, s*.12*sin(a))
        m.vane(thigh, p, p+v(.015, -.067-.039*(i%2), .028*s), .046,
               v(cos(a),0,s*sin(a)), col, 'c5b7a3' if storm else hide, FUR)


def thane_face(m, spine, skin, storm):
    c = v(.053, 1.155)
    head = m.bone('Skull', spine, v(.026,1.053))
    m.loft(head, skin, [(c+v(.029,-.102), .054, .05),
                        (c+v(.019,-.054), .078, .073),
                        (c+v(.004,-.006), .084, .081),
                        (c+v(-.007,.036), .096, .082),
                        (c+v(-.013,.079), .078, .068),
                        (c+v(-.013,.101), .046, .044)], 12, 10)
    m.loft(head, skin, [(c+v(.102,-.039), .013,.02), (c+v(.106,-.027), .02,.017),
                         (c+v(.085,.021), .012,.01)], 6, 10)
    beard = m.bone('Plume', head, c+v(.08,-.053), label='braid')
    wool, white = 'b3b0a7', 'eee6d4'
    for s in SIDES:
        side = s*Z
        m.oval(head, skin, c+v(-.018,-.015,.08*s), (.016,.041,.013), 6, 10)
        m.oval(head, '475273', c+v(.081,.001,.038*s), (.012,.016,.027), 5, 10)
        m.vane(head, c+v(.095,-.004,.012*s), c+v(.084,.004,.059*s), .007,
               X, ICE, FROST if storm else PALE, LIGHT)
        m.tube(head, skin, c+v(.095,.009,.009*s), c+v(.069,.025,.066*s), .014,.01,5,10)
        m.vane(head, c+v(.102,.01,.004*s), c+v(.075,.023,.067*s), .009, X, wool, PALE, FUR)
        m.vane(head, c+v(.118,-.048,.001*s), c+v(.101,-.111,.08*s),
               .022,X, white, wool, FUR, .94)
        m.vane(beard, c+v(-.011,-.017,.074*s), c+v(.124,-.183,.097*s),
               .031, side, wool, white, FUR, .46)
    # Three lengths of rope braid, each wound through its own bronze clasp.
    for s in (-1, 0, 1):
        a = c+v(.08-.033*abs(s), -.048, .057*s)
        b = c+v(.171, -.282+.068*abs(s), .064*s)
        r = .044-.015*abs(s)
        for turn in SIDES:
            points = [a+(b-a)*t + turn*r*.43*(Z*cos(tau*t*1.65)+X*sin(tau*t*1.65))
                      for t in np.linspace(0,1,10)]
            streamer(m, beard, points, [r*.82]*10, [wool, white]*5, n=5)
        axis = unit(b-a)
        m.tube(beard, GOLD, b-.013*axis, b+.02*axis, 1.16*r, 1.02*r, 7, 13)
        m.vane(beard, b, b+v(.011,-.086,.011*s), r*.98, X, white, wool, FUR, .16)
    if storm:
        m.loft(head, '7d7981', [(c+.024*Y, .096,.089,GOLD),
                                 (c+.069*Y,.099,.085,GOLD)], 14, 13)
        for i in range(9):
            normal = v(cos(tau*i/9),0,sin(tau*i/9))
            p = c+.029*Y+.091*normal
            m.vane(head, p-.024*Y, p+(.102 if i==0 else .079)*Y+.009*normal,
                   .019, normal, BRONZE, EDGE, METAL, .34)
    else:
        for s in SIDES:
            arc(m, head, c+v(.052,.049,.061*s), c+v(-.063,.043,.072*s), .014*Y, .003)


def thane_weapon(m, joint, p, axis, storm):
    # The edge lies in the same inclined plane as the haft and its two grips.
    normal = unit(np.cross(axis, Y))
    edge = unit(np.cross(normal, axis))
    center = p+.485*axis
    m.tube(joint, '604437', p-.421*axis, center, .024,.027,9,7)
    for t in (-.41,-.09,.09,.289,.381):
        c = p+t*axis
        m.tube(joint, 'bf965f', c-.013*axis, c+.013*axis,.032,n=8,finish=13)
    m.loft(joint, IRON, [(center+t*axis,r,r,col) for t,r,col in
                          [(-.081,.051,GOLD),(-.06,.062,IRON),(.064,.062,STEEL),(.086,.042,GOLD)]],
           8, 13, axis, normal)
    if storm:
        m.loft(joint, '6a6062', [(center+t*edge,r,r,col) for t,r,col in
                                  [(-.172,.092,STEEL),(-.148,.111,GOLD),(-.118,.106,IRON),
                                   (.118,.106,IRON),(.148,.111,GOLD),(.172,.092,STEEL)]],
               8, 13, edge, normal)
        for s in SIDES:
            m.sun(joint, center+.109*s*normal, normal*s, .084, rays=6)
            tip = center+.143*s*edge+.092*normal
            arc(m, joint, tip-.134*axis, tip+.134*axis, .041*edge, .007)
        arc(m,joint,center+.14*edge-.106*axis,p+.155*axis+.059*Y,.059*normal,.006)
    else:
        # Convex silver cutting edge and a scooped beard under the axe socket.
        for s in SIDES:
            size = 1 if s < 0 else .69
            # Sweep a bevel section along the cutting arc, narrowing the
            # inside to form a hook at each end of the blade.
            start = len(m.xyz)
            for t, inner, outer in [(-.199,.186,.19),(-.134,.129,.219),(-.086,.092,.23),
                                    (-.047,.032,.237),(0,.018,.239),(.047,.032,.236),
                                    (.077,.112,.228),(.14,.143,.206),(.162,.181,.185)]:
                depth = min(.034, (outer-inner)*.32)
                for d,z,col in [(inner,-depth,IRON), (outer-depth,-depth*.51,STEEL),
                                (outer,0,PALE), (outer-depth,depth*.51,STEEL), (inner,depth,IRON)]:
                    m.point(joint, center+size*(axis*t+s*edge*d)+s*z*normal, col,13)
            for i in range(8):
                m.join(start+5*i,5)
            for i in range(1,4):
                m.tris.extend([(start,start+i+1,start+i),(start+40,start+40+i,start+41+i)])
            for i in SIDES:
                m.vane(joint, center+.051*s*edge+.042*i*normal,
                       center+.214*s*size*edge+.018*i*normal,.021,
                       normal*i,GOLD,EDGE,METAL,.16)


def thane_arm(m, spine, s, skin, storm, weapon, pivot, axis):
    shoulder = v(0, .951, s*.227)
    elbow = v(.062-.047*s, .694-.051*s, .306*s)
    hand = pivot-.196*s*axis
    upper = m.bone('Support', spine, shoulder, s)
    fore = m.bone('Forearm', upper, elbow, s)
    wrist = m.bone('Grip', weapon, hand, s)
    m.loft(upper, skin, [(elbow-.031*Y,.062,.066,skin,fore),
                          (elbow+.047*Y,.073,.076),
                          (.6*shoulder+.4*elbow+.018*X,.095,.089),
                          (shoulder,.099,.098),(shoulder+.068*Y,.064,.071)], 10,10)
    for i in range(2):
        a = shoulder+v(.068,-.047*i,.073*s)
        b = .55*shoulder+.45*elbow+v(.105,-.038*i,.023*s)
        arc(m, upper, a, b, .021*Z, .007 if storm else .004)
        arc(m, upper, b, .31*shoulder+.69*elbow+v(.07,-.03*i,.052*s), .021*Z, .005 if storm else .003)
    if storm:
        m.loft(upper, '846f52', [(shoulder-.083*Y, .119,.126,GOLD),
                                (shoulder-.055*Y,.121,.137),
                                (shoulder+.063*Y,.111,.111,IRON)], 11,13)
    # The rigid grip follows the weapon. Blend the cuff from elbow to wrist.
    along = unit(hand-elbow)
    inset = .72*elbow+.28*hand
    blend1, blend2 = blend(fore,wrist,.32), blend(fore,wrist,.8)
    m.tube(fore, skin, elbow-.028*along, inset+.024*along,.066,.081,8,10,blend1)
    trim = GOLD if storm else SILVER
    m.loft(fore, '7d7371', [(inset-.014*along,.088,.088,trim,blend1),
                             (inset+.013*along,.093,.092,IRON,blend1),
                             (hand-.083*along,.063,.065,IRON,blend2),
                             (hand-.049*along,.067,.067,trim,wrist)], 10,13,along,Z)
    m.tube(blend1,trim,inset-.011*along,inset+.004*along,.091,.096,9,13)
    m.tube(wrist,trim,hand-.067*along,hand-.049*along,.071,.071,9,13)
    m.oval(wrist, skin, hand-.014*X,(.051,.071,.061),7,10)
    for i in range(4):
        q = hand+(i-1.5)*.032*axis
        m.tube(wrist,skin,q+v(.02,.041),q+v(.046,-.032),.019,.016,5,10)
    m.tube(wrist, skin, hand-.04*X, hand+.05*Y-.03*s*axis, .025,.019,5,10)


def thane(m, spine):
    storm = m.name == 'thunder-thane'
    skin = '8294b7'
    coat, hem = '243779', 'be9355'
    m.loft(spine, skin, [(v(0,.542),.148,.178,skin,0), (v(0,.701),.134,.148),
                          (v(.009,.878),.163,.223), (v(.008,.965),.146,.232),
                          (v(0,1.015),.095,.138), (v(.041,1.101),.077,.079)], 14,10)
    pivot, axis = v(.323, .679), unit(v(.487,.396,-.786))
    weapon = m.bone('Polearm', spine, pivot)
    thane_weapon(m, weapon, pivot, axis, storm)
    thane_face(m, spine, skin, storm)
    for s in SIDES:
        thane_leg(m, s, storm)
        thane_arm(m, spine, s, skin, storm, weapon, pivot, axis)
        m.oval(spine, skin, v(.116,.897,.097*s), (.079,.103,.119), 9,10)
        m.oval(spine, '91847d',v(-.049,.996,.173*s), (.192,.097,.159), 9,FUR)
        for i in range(11):
            a = .31*i
            root = v(-.043+.132*cos(a),1.054,.133*s+.096*s*sin(a))
            tip = root+v(.078*cos(a),-.084-.032*(i%2),s*(.047+.066*sin(a)))
            m.vane(spine,root,tip,.046,v(cos(a),0,s*sin(a)), 'bdb4a9','665a55',FUR,.43)
        start = v(.145,.988,.142*s)
        m.tube(spine, hem, start-.022*X, start+.012*X,.041,n=9,finish=13)
        m.sun(spine,start+.014*X,X,.034,rays=6)
        if storm:
            m.vane(spine, start, v(.118,.659,.117*s), .071,X,coat,ROYAL,bend=1.16)
        else:
            m.tube(spine,'57443f',start,v(.19,.872,.034*s),.026,n=6,finish=7)
            m.tube(spine,'57443f',v(.19,.872,.034*s),v(.084,.717,-.14*s),.027,n=6,finish=7)
    m.loft(0, '5b463e', [(.512*Y,.177,.221,hem),(.593*Y,.171,.2),
                          (.668*Y,.145,.164,hem)],14,7)
    m.tube(0,hem,v(.153,.604),v(.186,.604),.054,.051,12,13)
    m.sun(0,v(.187,.604),X,.046)
    sash = m.bone('Pennon', 0, v(.175,.559))
    m.loft(sash, coat, [(v(.207,.211,-.014),.018,.046,hem),
                         (v(.226,.289,-.003),.028,.084),
                         (v(.177,.571),.018,.066)], 12,folds=.18)
    for s in SIDES:
        m.vane(sash,v(.198,.567,.042*s),v(.237,.226,.043*s),
               .012,X,hem,GOLD,METAL,.77)
    mantle = m.bone('Mantle', spine, v(-.113,.989))
    base = v(-.383,.151) if storm else v(-.229,.688)
    m.loft(mantle, coat if storm else '81746f',
           [(base,.074,.318,hem if storm else '534b4a'),
            (base+.049*Y,.079,.311),
            (.55*base+v(-.073,.407),.077,.255),
            (v(-.108,.983),.059,.208)],20,CLOTH if storm else FUR,folds=.22)
    m.vane(mantle,v(-.17,.958),base-.083*X+.034*Y,.071,-X,ROYAL,COBALT,TEAM,.37)
