"""Articulated dragons. +X faces the enemy, the two wings fold behind the neck."""
from math import sin, cos, pi

import numpy as np

from skin import LIGHT, METAL, TEAM, SIDES, X, Y, Z, Skin, blend, unit, v

SCALES, VEINS, ICE, BONE = 16, 9, 15, 8
# Dorsal scales, breast plates, horn, membrane, eye, weathered ridges.
PAINT = {
    'red':    ('67241e', '96745c', '584235', '591e18', 'ff7213', 'b56142'),
    'green':  ('314331', '928261', '83714d', '3b482d', 'c4fa46', '7b7b49'),
    'azure':  ('344c78', '9f9e9d', 'cbd7df', '263853', '66c4fa', '7386ae'),
    'gold':   ('a27237', 'd4af7e', 'dca658', '714121', 'ffdd58', 'eabf76'),
    'black':  ('23222a', '423b41', '393445', '191821', 'df47ed', '585563'),
    'dragonyte': ('545156', '93806a', '806d5d', '363539', 'ffad38', 'ab9580'),
    'faerie': ('471c52', '784d6e', '9255a9', '431548', 'ffabff', '854c90'),
    'bone':   ('ad9275', '503d33', '6c5142', '564747', '45fff1', 'e0ceb3'),
    'ghost':  ('759297', '466372', 'afada4', '537880', '82ffff', 'c5dad8'),
    'lich':   ('5f5855', '231c23', '938470', '271b22', '1bffef', 'b0a28e'),
}
DEAD = ('bone', 'ghost', 'lich')
MEDIUM = ('faerie', 'dragonyte')


def sweep(m, bone, paint, path, finish, n=6, guide=Z):
    """Circular sections perpendicular to a curved spine. Carry the local frame along the arc."""
    if m.detail:
        from roster.drake import spline
        return spline(m, bone, paint, path, finish, n=12, steps=4, guide=guide)
    start = len(m.xyz)
    for i, (p, r, *tint) in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0])
        guide = unit(guide - axis * np.dot(guide, axis))
        across = np.cross(axis, guide)
        for k in range(n):
            angle = 2*pi*k/n
            m.point(bone, p + r*(cos(angle)*guide + sin(angle)*across),
                    tint[0] if tint else paint, finish)
        if i:
            m.join(start+n*(i-1), n)
    last = start+n*(len(path)-1)
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def model(name, detail=False):
    kind = name.split('-')[0]
    m = Skin(name, 2.15 if kind == 'dragonyte' else 1.55 if kind == 'faerie' else 3.2, detail)
    hide, belly, horn, web, eye, edge = PAINT[kind]
    if kind in DEAD:
        ribcage(m, kind)
    if detail:
        from roster.drake import trunk
        trunk(m, kind)
    elif kind not in DEAD:
        m.loft(0, hide, [(v(-.49, .49), .115, .12), (v(-.35, .50), .191, .201),
                         (v(-.166, .535), .173, .161), (v(.026, .56), .226, .204),
                         (v(.165, .598), .294, .248), (v(.279, .598), .255, .215),
                         (v(.398, .629), .197, .159), (v(.465, .635), .102, .093)],
               14, SCALES, axis=X, across=Y)
        for s in SIDES:
            for j in range(2 if kind in MEDIUM else 3):
                for i, w in enumerate((.21, .235, .227, .204, .176, .158, .157, .188)):
                    a = v(.26-.08*i-.025*(j%2), .523+.069*j-.012*i, (w-.016*j-.033)*s)
                    m.vane(0, a, a+v(-.139, .023*j-.049, .029*s), .056, s*Z,
                           hide, edge if j == 2 else hide, SCALES, bend=.29)
    for i in range(0 if detail else 9):
        x = -.49+i*.078
        a = v(x, .736+x*.29 - (.014 if kind in DEAD else .006)+.035*cos(i*.84))
        h = .16 if kind == 'dragonyte' else .089
        if kind == 'dragonyte':
            sweep(m, 0, hide, [(a-.039*Y, .068), (a+v(-.037, .047), .057),
                  (a+v(-.089, .094), .034, edge), (a+v(-h, .12), .002, horn)], SCALES, 5)
        elif kind in DEAD:
            p = v(x,.682+.34*x)
            sweep(m, 0, hide, [(p,.042), (p+v(-.048,.084),.026,edge),
                  (p+v(-.137,.128+.027*cos(i*.7)),.002,horn)], BONE, 4)
        else:
            m.vane(0, a-.041*Y, a+v(-h, h*.86+.036*cos(i*.7)), .044, Z,
                   hide, edge, BONE if kind in DEAD else SCALES, bend=.2)
    tail(m, kind)
    for s in SIDES:
        legs(m, kind, s)
        if kind == 'faerie':
            butterfly(m, s)
        elif kind != 'dragonyte':
            wing(m, kind, s)
    for s in SIDES if kind == 'lich' else (0,):
        head(m, kind, s)
    return m


def ribcage(m, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    if m.detail:
        from roster.drake import thorax
        draw = thorax
    else:
        draw = sweep
    m.tube(0, belly, v(-.425, .523), v(.24, .768), .046, .063, 8, BONE)
    draw(m, 0, hide, [(v(-.14,.406),.016), (v(.025,.357),.031),
          (v(.262,.416),.051,edge), (v(.324,.605),.042)], BONE, 7)
    m.oval(0, hide, v(-.33, .50), (.122, .089, .192), 8, BONE)
    for i in range(9):
        x = -.256+i*.066
        spine = v(x, .682+.34*x)
        m.oval(0, hide, spine, (.041, .073, .082), 6, BONE)
        for s in SIDES:
            width = (.091+.147*sin(.294*i))*s
            # Floating caudal ribs flare into a vaulted breast. Sweep each
            # rib back under the spine then forward to the curved sternum.
            low = .419-.053*sin(.45*i)
            draw(m, 0, hide, [(spine, .029,belly), (spine+v(-.049,-.037,width*.68),.022,edge),
                   (v(x-.066,.567+.32*x,width),.017), (v(x-.053,low+.09,width*.97),.016,edge),
                   (v(x+.009,low+.016,width*.66),.014),
                   (v(x+.091,low+.009,width*(.38 if i < 2 else .046)),.011,belly)],
                  BONE, 4 if kind == 'lich' else 6, X)
    for s in SIDES:
        # Clavicles and sternal ribs bridge the hollow between the neck
        # and the forelimbs. Keep the lich's crystal visible in the centre.
        for i in range(4):
            y = .483+.058*i
            w = .216-.014*i
            draw(m,0,hide,[(v(.166,y+.082,w*s),.024,belly),
                  (v(.235,y+.024,w*s),.018,edge),
                  (v(.302,y-.022,w*.77*s),.016),
                  (v(.329,y-.038,w*.41*s),.014,edge),
                  (v(.328,y-.017,0),.017)],BONE,5,X)
        # Blade of the scapula arches around the wing root.
        draw(m, 0, hide, [(v(-.061,.741,.16*s),.029),
              (v(.067,.765,.187*s),.051,edge),(v(.153,.694,.235*s),.046),
              (v(.188,.607,.198*s),.031,belly)],BONE,6)
        draw(m, 0, hide, [(v(-.425,.522,.031*s),.036),
              (v(-.378,.604,.157*s),.069,edge),(v(-.297,.536,.193*s),.053),
              (v(-.248,.433,.117*s),.024)],BONE,5)
    if kind == 'ghost':
        # Trailing wisps around the ribs leave the skeleton legible.
        for s in SIDES:
            for i in range(5):
                a = v(.228-.102*i, .782-.031*i, .109*s)
                sweep(m,0,belly,[(a,.034),(a+v(-.103,-.041,.083*s),.063,web),
                     (a+v(-.196,-.125,.132*s),.044),
                     (a+v(-.286,-.127,.124*s),.027,edge),
                     (a+v(-.419,-.161-.04*(i%3),.149*s),.001)],ICE,4)
    if kind == 'lich':
        # The phylactery hangs between open ribs, in front of the tattered stole.
        p = v(.369, .518)
        m.loft(0, eye, [(p-Y*.115, .002, .002,belly), (p, .049, .064),
                        (p+Y*.058, .042, .049,'afffff'), (p+Y*.101,.004,.004,web)], 6, LIGHT)
        if m.detail:
            return  # The combat reliquary has a fitted mantle and chain.
        for s in SIDES:
            for i in range(7):
                a = v(.245-.082*i, .75-.025*i, .151*s)
                m.vane(0, a, a+v(-.307-.019*i, -.548+.131*(i%3), s*.195), .119, Z*s,
                       '33252c', '814038' if i%2 else web, bend=.5)
                if i%2 == 0:
                    m.vane(0,a+.031*s*Z,a+v(-.476,-.587+.075*(i%3),s*.246),
                           .037,Z*s,'514447','58312d',bend=.57)
            sweep(m,0,'906e44',[(p-.107*Y,.009),(p+v(.025,0,.068*s),.012),
                   (p+v(0,.098),.016),(p+v(-.119,.182,s*.136),.009)], METAL,4)


def tail(m, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    # The taper sweeps around the outside of the back foot into a rising hook.
    path = [v(-.31, .495), v(-.544, .417, .044), v(-.728, .29, .124),
            v(-.862, .242, .276), v(-.902, .189, .441), v(-.816, .169, .59),
            v(-.645, .142, .682), v(-.435, .142, .695), v(-.292, .186, .614),
            v(-.284, .258, .497)]
    base = m.bone('Tail', 0, path[0], 0, 'base')
    tip = m.bone('Train', base, path[4], 1, 'tip')
    wide = .059 if dead else .103 if kind == 'faerie' else .166
    rings = [(p, wide*(1-i*.104)) for i, p in enumerate(path)]
    if m.detail:
        from roster.drake import tail_skin
        return tail_skin(m, kind, base, tip, rings)
    if dead:
        for b, segment in [(base, rings[:5]), (tip, rings[4:])]:
            sweep(m, b, belly, segment, BONE, 6, Y)
    else:
        # A continuous skin across the two tail joints keeps the hook smooth in motion.
        height = .068 if kind in ('black', 'azure', 'gold') else .035
        rings = [(p-height*min(1, i/4)*Y, r) for i, (p, r) in enumerate(rings)]
        if kind in ('black', 'azure', 'gold'):
            rings[-2:] = [(v(-.204, .112, .652), .044), (v(-.034, .065, .555), .014)]
        path = [p for p, r in rings]
        start = len(m.xyz)
        sweep(m, base, hide, rings, SCALES, 9, Y)
        for k in range(start+4*9, len(m.xyz)):
            m.bones[k] = (base, tip, 0, 0)
            t = .5 if k < start+5*9 else 1.
            m.weights[k] = (1-t, t, 0, 0)
    for i, ((p, r), (q, _)) in enumerate(zip(rings, rings[1:])):
        bone = base if i < 4 else tip
        if dead:
            m.oval(bone, hide, p, (1.42*r, 1.47*r, 1.34*r), 5, BONE)
            if kind != 'lich':
                d = unit(q-p)
                sweep(m,bone,hide,[(p+.28*(q-p),r), (p+.44*(q-p),1.37*r,edge),
                      (p+.57*(q-p),.78*r)],BONE,5,Y)
                for s in SIDES:
                    u = unit(np.cross(d, Y))*s
                    m.spike(bone,hide,p+.35*r*u,p+1.93*r*u+1.6*r*d,.47*r,BONE,4)
        for t in ((.33,) if kind == 'faerie' else (.11, .56)):
            a = (1-t)*p+t*q
            h = (.98 if kind == 'dragonyte' else .68)*r+.024
            m.vane(bone, a+(.59 if dead else .34)*r*Y, a+(r+h)*Y+unit(q-p)*h, .48*h, np.cross(q-p, Y),
                   hide, edge, BONE if dead else SCALES, bend=.26)
        if not dead and kind != 'faerie':
            for s in SIDES:
                across = unit(np.cross(q-p, Y))*s
                a = p+(q-p)*.08+across*r*.81
                m.vane(bone, a, a+(q-p)*1.11+Y*r*.27, .54*r, across, hide, edge, SCALES, .38)
    if kind in ('black', 'azure', 'gold'):
        m.vane(tip, path[-2], path[-1]+v(.113, -.035, -.052), .054, Y, hide, edge, BONE)
    else:
        m.vane(tip, path[-1]+.044*Z, path[-1]+v(-.103, .066, -.06), .032, Z, hide, edge, BONE)


def legs(m, kind, s):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    fine = kind in MEDIUM
    bulk = 1.15 if kind == 'dragonyte' else .61 if kind == 'faerie' else 1.
    for front in (False, True):
        # The leading claw and trailing hock begin on opposite diagonals.
        x = .18 if front else -.331
        z = s*(.165 if dead else .18)
        hip = v(x, .64 if front else .492, z*.81)
        knee = v(x+(-.084 if front else .114), .34 if front else .293, z*1.25)
        ankle = v(x+(.143 if front else -.067)+.069*s*(1 if front else -1), .084, z*1.32)
        leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
        shin = m.bone('Toe' if front else 'Hock', leg, knee, s)
        paw = m.bone('Hoof', shin, ankle, s, 'fore' if front else 'rear')
        if m.detail:
            from roster.drake import limb
            limb(m, kind, s, front, hip, knee, ankle, leg, shin, paw, bulk)
            continue
        if dead:
            for a, end, joint in [(hip, knee, leg), (knee, ankle, shin)]:
                sweep(m, joint, hide, [(a, .063, edge), (.74*a+.26*end, .035),
                                       (.28*a+.72*end, .026), (end, .052, horn)], BONE, 6)
                sweep(m, joint, hide, [(a+.026*s*Z, .023), ((a+end)*.5+.061*s*Z, .015,edge),
                                       (end+.021*s*Z, .019)], BONE, 4)
                if kind == 'ghost':
                    sweep(m,joint,web,[(a,.021),(a+v(-.071,-.081,.065*s),.039,edge),
                          (end+v(-.082,.051,.056*s),.021),(end+v(-.153,-.074,.091*s),.001,edge)],
                          ICE,5)
            if front:
                m.vane(leg, hip+.13*Y, knee+.12*Y+s*.037*Z, .097, s*Z, hide, edge, BONE, .48)
        else:
            width = (.132 if front else .153)*bulk
            # An uninterrupted line from the shoulder to the pastern. Bend the
            # rear limb back into a raised hock before descending to the paw.
            hock = .38*knee+.62*ankle+X*(-.087 if not front else .012)
            m.loft(leg, hide, [(ankle-.018*Y, .064*bulk, .064*bulk, hide, shin),
                               (hock, .068*bulk, .059*bulk, hide, shin),
                               (.67*knee+.33*hock, .097*bulk, .092*bulk, hide, shin),
                               (knee, .091*bulk, .089*bulk, hide, blend(leg, shin, .52)),
                               (.55*knee+.45*hip, width*.92, width*.79),
                               (hip-.024*Y, width, width*.91),
                               (hip+.058*Y, width*.88, width*.74),
                               (hip+.124*Y, width*.41, width*.41)], 8 if fine else 11, coat)
            for i in range(1 if kind == 'faerie' else 3):
                t = .19+i*.134
                a = hock*t+(1-t)*knee+s*Z*.073*bulk
                m.vane(shin, a+.043*X, a+v(-.133, .092-.02*i, s*.056), .053*bulk,
                       s*Z, hide, edge, coat, .43)
            if not fine:
                for i in range(4):
                    p = hip+v(.098-.038*i, -.073, s*.087)
                    m.vane(leg, p, p+v(-.105, .173, s*.033), .064, Z*s, hide, edge, coat, .33)
        if dead:
            m.oval(shin, hide, knee, (.071*bulk, .077*bulk, .064*bulk), 6, coat)
        m.spike(shin, horn, knee-.048*X, knee+v(-.146, .071), .049 if dead else .035*bulk, BONE)
        if dead:
            m.oval(paw, hide, ankle+v(.019,-.018), (.066,.064,.071), 6, coat)
        else:
            m.oval(paw, hide, ankle+v(.026, -.021), (.108*bulk, .076, .096*bulk), 6, coat)
        for i in (-1, 0, 1):
            toe = ankle+v(.111-.018*abs(i), -.033, .063*i*bulk)
            if dead and kind != 'lich':
                sweep(m,paw,hide,[(ankle+.033*i*Z,.023),(toe-.046*X+.022*Y,.021),
                      (toe-.012*X,.031,edge),(toe,.026)],BONE,5)
            else:
                m.tube(paw, hide, ankle+.033*i*Z, toe, .042*bulk, .036*bulk, 5, coat)
            sweep(m, paw, edge, [(toe-.023*X, .032*bulk), (toe+v(.033, .003, .009*i), .028*bulk, horn),
                                 (toe+v(.086, -.048, .022*i), .002, horn)], BONE, 5)
        if not dead and kind != 'faerie':
            for j in range(4):
                t = .19+j*.16
                p = hock*t+(1-t)*knee
                m.vane(shin, p+v(.043, .048), p+v(.102-.008*j, -.044),
                       .062*bulk, X, hide, edge, SCALES, .25)
        if front:
            # Small heraldic band inset into the wrist scale.
            m.tube(shin, '4789a6', .32*knee+.68*ankle, .231*knee+.769*ankle,
                   .055 if dead else .071*bulk, .046 if dead else .064*bulk, 8, TEAM)


def neck(m, kind, side):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    shoulder = v(.163, .609, .078*side)
    n = m.bone('Neck', 0, shoulder, side)
    p = v(.384, 1.18+.126*side, .281*side)
    if kind == 'dragonyte':
        p += v(.09, -.168)
    elif kind == 'faerie':
        p += v(.041, .081)
    elif kind == 'black':
        p += .057*Y
    skull = m.bone('Skull', n, p, side)
    # The keel thrusts forward before the upper neck bends back under the horns.

    def centre(t):
        bend = .092 if dead else .066 if kind == 'dragonyte' else .074
        return (1-t)*shoulder+t*p+v(bend*sin(t*2*pi), 0, .057*side*sin(t*pi))

    if m.detail:
        from roster.drake import throat
        throat(m, kind, n, skull, centre, side)
        return p, skull

    if dead:
        for i in range(10):
            a = centre(i*.1)
            c = centre((i+1)*.1)
            d = unit(c-a)
            r = .059+.023*(1-i*.1)
            m.loft(n,hide,[(a-.01*d,r*.79,r*.78,belly),
                   (a+.014*d,r*1.07,r,edge),(a+.039*d,r*.72,r*.74),
                   (c+.007*d,r*.57,r*.62,belly)],5 if kind=='lich' else 7,BONE,d,Z)
            sweep(m,n,hide,[(a-.018*X,.033), (a+v(-.091,.064),.024,edge),
                  (a+v(-.151,.072+.018*cos(i)),.002,horn)],BONE,4)
            if kind == 'bone':
                for s in SIDES:
                    m.vane(n, a+.043*Z*s, a+v(-.089,-.046,.107*s), .021, Z*s,hide,edge,BONE,.44)
            elif kind == 'lich' and i%2 == 0:
                m.vane(n, a, c+v(.067, .009, .029*side), .018, Z, belly, eye, LIGHT)
    else:
        thin = .65 if kind == 'faerie' else 1.
        def radius(t):
            return (.101+.171*(1-t)**1.85)*thin

        rings = [(centre(t), radius(t), .89*radius(t), hide, blend(n, skull, max(0, (t-.81)*3)))
                 for t in np.linspace(0, 1, 10)]
        m.loft(n, hide, rings, 12, SCALES)
        for i in range(10):
            t = i*.088
            r = radius(t)
            a = centre(t)
            # The two halves of each scute meet in a long keel. The ends wrap
            # around the neck so the underside reads from a side view too.
            for j in range(3 if i else 0):
                for k in range(-2, 3):
                    theta = .60*k
                    u = t+.045-.051*j+.078*abs(k)/2
                    pos = centre(u)
                    q = radius(u)*(.98, 1.087, 1.114)[j]
                    pos += q*v(cos(theta), 0, .81*sin(theta))
                    colour = belly if j == 1 else hide if j == 0 or abs(k) == 2 else edge
                    m.point(n, pos, colour, BONE)
                    if j and k > -2:
                        f = len(m.xyz)-1
                        m.tris.extend([(f-6, f-5, f), (f-6, f, f-1)])
            m.vane(n, a-.73*r*X, a+v(-r-.111, .078), .042, Z, hide, edge, SCALES)
            for s in SIDES:
                b = a+v(.69*r, 0, r*.57*s)
                m.vane(n, b, b+v(-r*1.5, .068, r*.39*s), .046, Z*s,
                       hide, edge, SCALES, .20)
                if kind not in MEDIUM:
                    c = a+v(-.29*r, 0, r*.78*s)
                    m.vane(n, c, c+v(-.127, -.042, .027*s), .052, Z*s,
                           hide, edge, SCALES, .31)
        if kind == 'gold':
            for s in SIDES:
                for i in range(7):
                    a = centre(.88-.069*i)+.092*s*Z
                    drift = .042*sin(i*1.7)
                    sweep(m, n, 'cca25f', [(a, .035), (a+v(-.145, .049+drift, .091*s), .022, 'f8cf82'),
                          (a+v(-.206, -.021+drift, .138*s), .018),
                          (a+v(-.243+drift, -.155, .143*s), .011, 'ffe19c'),
                          (a+v(-.375, -.21-drift, .154*s), .002)], METAL, 5)
                    m.vane(n, a, a+v(-.307, -.17+drift, .175*s), .035, Z*s,
                           '775231', 'd4a554', METAL, .67)
    if kind == 'ghost':
        for s in SIDES:
            for i in range(8):
                a = centre(i*.114)+.055*s*Z
                m.vane(n, a, a+v(-.264, .046-.027*(i%4), .049*s),
                       .054, s*Z, belly, 'a8edec', ICE, .66)
    return p, skull


def head(m, kind, side):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    p, skull = neck(m, kind, side)
    jaw = m.bone('Jaw', skull, p+v(.022, -.035), side)
    if m.detail:
        from roster.drake import mask
        return mask(m, kind, skull, jaw, p)
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    # Deep cheek sockets narrow to a long, hooked beak. The open lower jaw carries
    # a separate row of teeth so a roar opens a dark wedge of negative space.
    m.loft(skull, hide, [(p-.124*X, .056, .076), (p-.061*X, .112, .123),
                          (p+.029*X, .119, .132), (p+v(.115, -.009), .074, .096),
                          (p+v(.195, -.027), .051, .071), (p+v(.268, -.047), .044, .079),
                          (p+v(.328, -.074), .034, .052), (p+v(.342, -.108), .032, .022)],
           11, coat, axis=X, across=Y)
    closed = kind in ('red', 'green', 'azure', 'gold')
    jaw_start = len(m.xyz)
    m.loft(jaw, hide, [(p+v(.004, -.074), .067, .092), (p+v(.093, -.119), .041, .088),
                       (p+v(.206, -.186), .033, .059), (p+v(.287, -.227), .021, .041)],
           8, coat, axis=X, across=Y)
    if not dead:
        m.vane(jaw, p+v(.03, -.049), p+v(.276, -.198), .071, Y, '200e16', '71232c')
    if closed:
        fire = {'red': 'ec6020', 'green': '809f32', 'azure': 'addaf9', 'gold': 'ebc659'}[kind]
        m.vane(jaw, p+v(.042, -.051), p+v(.219, -.163), .049, Y, fire, '553137', LIGHT)
    m.spike(jaw, horn, p+v(.25, -.206), p+v(.219, -.295), .031, BONE)
    m.vane(skull, p+v(.276, -.018), p+v(-.068, .155), .047, Y, hide, edge, coat, .45)
    if kind == 'lich':
        m.tube(skull, '795735', p+.077*Y, p+.121*Y, .123, .134, 10, METAL)
        for i in range(7):
            a = p+v(.12*cos(i*2*pi/7), .126, .12*sin(i*2*pi/7))
            m.spike(skull, 'af8754', a, a+v(-.064, .073+.063*(i%2)), .023)
        m.oval(skull, eye, p+v(.139, .114), (.022, .041, .022), 6, LIGHT)
    for s in SIDES:
        pupil = p+v(.091, .009, s*.11)
        if dead:
            m.oval(skull, '0f1218', pupil, (.071,.054,.029), 6)
            m.oval(skull,'292022',p+v(.195,-.031,s*.068),(.042,.025,.013),5)
        else:
            m.oval(skull, '151218', pupil, (.066, .04, .023), 7)
        m.vane(skull, pupil+v(-.039, .017, .024*s), pupil+v(.051, -.009, .009*s),
               .026 if dead else .013, v(.4, 0, s), eye, eye, LIGHT, .44 if dead else .24)
        m.vane(skull, p+v(-.107, .125, s*.177), p+v(.204, -.001, s*.074), .048,
               v(.35, .91, s), hide, edge, coat, .48)
        m.vane(skull, pupil+v(.093, -.056, -.039*s), p+v(-.135, -.034, s*.204),
               .032, Z*s, hide, edge, coat, .59)
        m.oval(skull, '211719', p+v(.28, -.037, s*.072), (.023, .013, .013), 5)
        for i in range(7):
            fang = p+v(.106+.035*i, -.069-.004*i, (.084-.0055*i)*s)
            length = (.041+.028*(i in (2, 5)))*(.51 if closed else 1.)
            m.spike(skull, 'e4d4b8', fang, fang+v(-.012, -length), .013, BONE)
        for i in range(5):
            root = p+v(.107+.042*i, -.101-.025*i, s*(.075-.008*i))
            m.spike(jaw, edge, root, root+v(.008, .021 if closed else .041), .012, BONE)
        if not dead:
            # Bony cheek spurs and the raised nasal ridge bracket the eye.
            m.vane(skull, p+v(.28, -.057, .059*s), p+v(.032, .086, .071*s), .021,
                   v(.2, .82, s), hide, horn, SCALES, .34)
            for i in range(3):
                root = p+v(.018+.041*i, -.037, s*(.102-.011*i))
                m.vane(skull, root, root+v(-.093+.01*i, -.061-.009*i, .048*s),
                       .024, Z*s, hide, horn, BONE, .17)
        headdress(m, skull, p, kind, s)
    if closed:
        # Leave space for the mouth seam and keep the original hinge for the roar.
        hinge = m.joints[jaw][2]
        turn = .25 if kind == 'red' else .308
        for i in range(jaw_start, len(m.xyz)):
            if m.bones[i][0] == jaw:
                x, y, z = m.xyz[i]-hinge
                m.xyz[i] = hinge+v(x*cos(turn)-y*sin(turn), x*sin(turn)+y*cos(turn), z)


def headdress(m, skull, p, kind, s):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    b = p+v(-.039, .063, .083*s)
    if kind == 'faerie':
        for i in range(3):
            a = b+v(.054*i, 0, -.022*i*s)
            sweep(m, skull, edge, [(a, .032), (a+v(-.222, .096, s*.104), .022),
                  (a+v(-.336, .24, s*.156), .008, horn), (a+v(-.443, .257, s*.207), .002)], BONE, 5)
        a = p+v(.076, -.114, s*.07)
        sweep(m, skull, horn, [(a, .013), (a+v(.072, -.156, s*.094), .008),
              (a+v(.18, -.28, s*.114), .005), (a+v(.172, -.368, s*.048), .002)], BONE, 5)
    elif kind == 'red':
        # Ram horns curl forward again over the temple.
        sweep(m, skull, horn, [(b, .061), (b+v(-.092, .019, .064*s), .071, edge),
              (b+v(-.173, .004, .102*s), .055), (b+v(-.278, -.011, .136*s), .049),
              (b+v(-.348, .021, .147*s), .042, edge), (b+v(-.364, .091, .148*s), .031),
              (b+v(-.318, .163, .136*s), .02), (b+v(-.317, .195, .128*s), .014),
              (b+v(-.351, .203, .113*s), .008), (b+v(-.375, .184, .101*s), .001)], BONE, 8)
        sweep(m, skull, horn, [(b, .049), (b+v(-.092, .095, .024*s), .032),
              (b+v(-.155, .145, .031*s), .018, edge), (b+v(-.22, .128, .042*s), .002)], BONE)
    elif kind == 'black':
        for i in range(2):
            root = b-i*.042*Y
            sweep(m, skull, horn, [(root, .052), (root+v(-.135, .068, .092*s), .055, edge),
                  (root+v(-.201, .098-.053*i, .129*s), .043),
                  (root+v(-.298, .17-.091*i, .168*s), .024),
                  (root+v(-.392, .202-.103*i, .189*s), .012, edge),
                  (root+v(-.481, .182-.128*i, .215*s), .002)], BONE, 7)
    else:
        fork = kind in ('azure', 'green')
        height = .052 if kind == 'azure' else .103 if fork else .18
        # The close-set vertical growth rings break the silhouette of the lateral horns.
        path = [(b, .061), (b+v(-.063, .039, .053*s), .064, edge),
                (b+v(-.084, .046, .069*s), .05), (b+v(-.119, .056, s*.113), .049),
                (b+v(-.173, .063, s*.155), .043, edge), (b+v(-.196, .066, s*.172), .034),
                (b+v(-.27, .046+height*.45, s*.196), .022),
                (b+v(-.348 if fork else -.283, .065+height, s*.171), .002, horn)]
        sweep(m, skull, horn, path, ICE if kind == 'azure' else BONE, 8)
        if kind == 'azure':
            for i in range(2):
                root = path[3+2*i][0]
                sweep(m, skull, horn, [(root, .031), (root+v(-.067, .039, .032*s), .021),
                      (root+v(-.075, .102, .042*s), .004, 'f8ffff')], ICE, 6)
        if kind != 'lich':
            m.vane(skull, b+.094*X, b+v(-.238, .21, -.043*s),
                   .034, s*Z, hide, edge, BONE, .48)
    count = 6 if kind == 'green' else 4
    for i in range(count):
        start = p+v(-.042, .058-.031*i, s*.094)
        d = v(-.211+.014*i, .093-.069*i, s*(.098+.019*i))
        if kind in DEAD:
            if i%2==0:
                sweep(m,skull,hide,[(start,.034),(start+.68*d,.022,edge),
                      (start+1.23*d-.029*Y,.002,horn)],BONE,4)
        elif kind == 'green':
            if i:
                # Stretch a recessed sail between the green dragon's cheek spines.
                a = start+.031*Y
                prev = d+v(-.014, .069, -.019*s)
                base = len(m.xyz)
                for j in range(7):
                    t = j/6
                    for l in range(4):
                        r = l/3
                        point = (1-t)*a+t*start + ((1-t)*prev+t*d)*r*(1.49-.4*r*r*sin(t*pi))
                        m.point(skull, point, '8e763d' if l == 3 else '44512f', VEINS)
                        if j and l:
                            u = base+4*j+l
                            m.tris.extend([(u-5, u-4, u), (u-5, u, u-1)])
            m.spike(skull, horn, start, start+d*1.54, .024, BONE, 6)
        elif kind == 'gold':
            sweep(m, skull, 'e2b159', [(start, .023), (start+d*.72, .019, 'ffdc8a'),
                  (start+d, .012), (start+d*1.34-.095*Y, .002, horn)], METAL, 6)
        else:
            m.vane(skull, start, start+d, .039, Z*s, hide, edge, BONE, .32)


def butterfly(m, s):
    root = v(.08, .641, s*.134)
    a = m.bone('Wing', 0, root, s)
    # The upper and lower lobes share a scalloped border with the wing veins.
    for i, d in enumerate((v(-.642, 1.09, s*.844), v(-1.134, .354, s*.469))):
        b = m.bone('Forewing', a, root, s, 'upper' if not i else 'lower')
        edge = unit(v(-.864, .495, .391*s) if not i else v(.14, .99))
        edge = unit(edge-unit(d)*edge.dot(unit(d)))
        face = s*unit(np.cross(d, edge))
        width = .483 if not i else .286

        def pos(t, h):
            bulge = sin(2.69*t)**.83
            return (root+d*t+edge*(width*h*bulge)+face*(.128*t*(1-h*h))
                    + Y*.109*sin(t*pi)*(1 if not i else -1))

        if m.detail:
            from roster.drake import moth
            moth(m, b, pos, face, i)
            continue

        for j in range(4):
            hue = '763479' if j in (1, 3) else '552561'
            for k in range(3):
                h = (j+.5*k)*.5-1
                last = .9-.079*(k%2)-.173*h*h
                for l in range(6):
                    t = .042+l*.2*last
                    paint = '331537' if l in (0, 5) or abs(h) > .95 else hue
                    if k == 1 and l == 4:
                        paint = 'b464b1' if j in (1, 2) else '8b408c'
                    u = m.point(b, pos(t, h), paint, VEINS)
                    if k and l:
                        m.tris.extend([(u-7, u-1, u), (u, u-6, u-7)])
            for k in ((0, 2) if j == 3 else (0,)):
                h = (j+.5*k)*.5-1
                last = .9-.173*h*h
                vein = [(pos(.042+l*.2*last, h), .016-.0025*l) for l in range(6)]
                sweep(m, b, '381338', vein, BONE, 3)
                if k == 0:
                    m.vane(b, pos(.65, h), pos(last+.107, h), .026, face, '802c85', '3b103f')


def wing(m, kind, s):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    root = v(.108, .662, s*.167)
    lift = -.32 if kind == 'black' else .086 if dead else 0
    elbow = v(-.349, .861+lift*.36, s*.393)
    wrist = v(-.206, 1.357+lift, s*.645)
    a = m.bone('Shoulder', 0, root, s)
    b = m.bone('Wrist', a, elbow, s)
    fan = m.bone('Fan', b, wrist, s)
    if m.detail:
        from roster.drake import pinion
        joints = [m.bone('Primary', fan, wrist, k, 'right' if s > 0 else 'left') for k in (-1, 0, 1)]
        return pinion(m, kind, s, a, b, fan, joints, root, elbow, wrist, lift)
    sweep(m, a, hide, [(root, .086), (.77*root+.23*elbow, .103 if not dead else .074, edge),
                       (.31*root+.69*elbow, .053), (elbow, .072)], coat, 9)
    sweep(m, b, hide, [(elbow, .066), (.58*elbow+.42*wrist, .035 if dead else .058),
                       (.19*elbow+.81*wrist, .033), (wrist, .043, edge)], coat, 8)
    m.tube(b, edge, elbow-.03*X, wrist-.012*X, .023, .017, 6, BONE)
    sweep(m, b, horn, [(wrist-.019*Y, .046), (wrist+v(.046, .057), .035),
                       (wrist+v(.093, .045), .015), (wrist+v(.113, -.007), .002)], BONE)
    m.spike(b, edge, elbow, elbow+v(-.168, -.052, .048*s), .047, BONE)
    # The outer fingers and the cloth between them share their exact edge weights.
    ribs = [v(-.898, 1.18+lift, s*.999), v(-1.036, .893+lift*.87, s*.878),
            v(-1.056, .594+lift*.71, s*.692), v(-.919, .407+lift*.58, s*.493),
            v(-.61, .408+lift*.36, s*.312)]
    if not dead:
        # Fold the fingers down towards the tail. The black dragon carries
        # the fan lower and tighter against the flanks, as in its painting.
        fold = .16 if kind == 'black' else .034
        ribs = [v(-.893, .968+lift, s*(.97-fold)), v(-1.004, .748+lift*.71, s*(.891-fold)),
                v(-.98, .463+lift*.48, s*(.778-fold)), v(-.841, .362+lift*.44, s*(.596-fold)),
                v(-.604, .448+lift*.27, s*.403)]
    joints = [m.bone('Primary', fan, wrist, k, 'right' if s > 0 else 'left') for k in (-1, 0, 1)]
    fingers = [joints[2], joints[2], joints[1], joints[0], joints[0]]

    def curve(end, t):
        arc = v(-.088, .096, s*.049) if dead else v(-.156, .117, s*.079)
        return wrist*(1-t)+end*t+arc*sin(pi*t)

    # Carry the scalloped trailing edge back towards the elbow. Both sides
    # retain the rig weights of the joint they attach to during the downstroke.
    if not dead:
        apex = m.point(fan, wrist, hide, VEINS)
        for k in range(7):
            t = k/6
            bulge = sin(pi*t)
            for l in range(1, 7):
                f = l/6
                r = f-.24*bulge*f**4
                p = (1-t)*curve(ribs[-1], r)+t*((1-r)*wrist+r*elbow)
                p += v(.027, -.015, .048*s)*bulge*sin(pi*f)
                u = m.point(blend(fingers[-1], b, t), p, edge if l == 6 else web, VEINS)
                if k:
                    m.tris.append((u-6, apex if l == 1 else u-1, u))
                    if l > 1:
                        m.tris.append((u-6, u-7, u-1))
        for i in range(4):
            start = elbow+(root-elbow)*(.21*i+.16)
            m.vane(a, start, start+v(-.18, -.098, .036*s), .048, s*Z, hide, edge, SCALES, .37)
        # A row of keratin hooks breaks the leading edge near the wrist.
        for i in range(3):
            p = curve(ribs[0], .053+.077*i)
            sweep(m, fingers[0], horn, [(p, .027), (p+v(-.071, .024, s*.029), .016, edge),
                  (p+v(-.142, -.011, s*.061), .001)], BONE, 5)
    for i, (end, joint) in enumerate(zip(ribs, fingers)):
        breadth = 1.26 if not i else 1 if dead else .64
        if dead:
            # Phalanx shafts widen into paired knuckles under the torn skin.
            shaft = [(curve(end,t),r*breadth,col) for t,r,col in
                     [(0,.043,edge),(.26,.021,hide),(.37,.032,edge),(.44,.019,belly),
                      (.65,.014,hide),(.71,.024,edge),(.79,.013,hide),(1,.007,horn)]]
            sweep(m,joint,hide,shaft,BONE,4 if kind=='lich' else 6)
        else:
            sweep(m, joint, hide, [(curve(end, k/6), (.036-.0038*k)*breadth,
                                    edge if k in (3, 5) else hide) for k in range(7)], coat, 6)
        m.spike(joint, horn, end, end+unit(end-curve(end, .84))*.102, .017, BONE)
        if kind == 'bone':
            for t in (.37,.71):
                q = curve(end,t)
                m.oval(joint,hide,q,(.037,.033,.031),5,BONE)
                m.spike(joint,edge,q,q+v(-.04,-.048,-.062*s),.024,BONE,5)
            # Shredded remnants cling only to the starved finger bones.
            if i:
                for u in (.24,.48,.73):
                    a = curve(end,u)
                    m.vane(joint,a,a+v(-.044,-.086-.053*sin(i*3+u),.022*s),
                           .024,Z*s,'745b49','392f2b',BONE,.4)
        if i == 0 or kind == 'bone':
            continue
        torn = kind in ('ghost', 'lich')
        apex = m.point(fan, wrist, hide, VEINS)
        for k in range(9):
            t = k/8
            j = blend(fingers[i-1], joint, t)
            arc = sin(t*pi)
            depth = arc*(.38 if torn and k%2 else .16+.041*sin(t*4*pi))
            if not dead:
                depth = .205*arc**.74 + .029*(k%2)
            for l in range(1, 7):
                f = l/6
                r = f-depth*f**4
                p = (1-t)*curve(ribs[i-1], r)+t*curve(end, r)
                p += v(.032, -.047, -.043*s)*arc*sin(f*pi)
                paint = web if l < 6 else edge
                if not dead:
                    if l == 6:
                        paint = horn if k%2 else edge
                    elif l == 5 and k in (2, 6):
                        paint = hide
                    elif l == 1 or k in (0, 8):
                        paint = '221820'
                if kind == 'ghost':
                    paint = 'aedddb' if l == 6 or k in (0,8) else '73999e' if l == 5 else web
                elif kind == 'lich':
                    paint = '67483c' if l == 6 else '482329' if k in (1,7) else web
                u = m.point(j, p, paint, VEINS)
                if k:
                    m.tris.append((u-6, apex if l == 1 else u-1, u))
                    if l > 1:
                        m.tris.append((u-6, u-7, u-1))
