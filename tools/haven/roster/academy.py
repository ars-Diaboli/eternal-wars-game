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


def model(name, detail=False):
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
    m = Skin(name, metres, detail)
    family(m, m.bone('Spine', 0, v(0, .54)))
    if detail and family in (gremlin, dwarf):
        from roster import workshop
        workshop.fit_crew(m, family == gremlin)
    if detail and family in (caster, spirit):
        from roster.academy_detail import anatomy
        anatomy(m)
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
    if m.detail:
        from roster import workshop
        workshop.face(m, head, spine, c, goblin)
        return head
    m.tube(spine, shadow, v(0, .804), c-.064*Y, .098, .075, 7, 10, head)
    # Forehead overhang, recessed sockets, wedge at the tip of the nose.
    rows = [(-.081, .070, .061, .057, shadow), (-.044, .044, .091, .091, skin),
            (-.021, .021, .092, .110, bright), (.003, .005, .100, .111, shadow),
            (.036, .005, .117, .118, skin), (.083, -.018, .095, .104, skin),
            (.107, -.028, .053, .067, shadow)]
    m.loft(head, skin, [(c+v(x, h), d, w, col) for h, x, d, w, col in rows], 10, 10)
    m.loft(head, skin, [(c+v(.162 if goblin else .133, -.048), .009, .013, shadow),
                        (c+v(.145 if goblin else .125, -.034), .037, .033, skin),
                        (c+v(.124, -.019), .031, .026, bright),
                        (c+v(.100, .024), .017, .017)], 7, 10)
    for s in SIDES:
        eye = c+v(.092, .003, .049*s)
        m.oval(head, SHADOW, eye, (.015, .014, .029), 5, 10)
        m.oval(head, 'dda760' if goblin else '9c9180', eye+v(.008, -.001),
               (.009, .008, .016), 4, 10)
        m.spike(head, INK, eye+v(.012, .003), eye+v(.016, -.008), .006, CLOTH, 4)
        m.vane(head, c+v(.119, .009, .011*s), c+v(.039, .033, .117*s),
               .016, X, shadow if goblin else '713015', bright if goblin else 'a54a21', FUR, .78)
        m.vane(head, c+v(.106,-.014,.028*s), c+v(.024,-.017,.111*s),
               .012, X+s*Z, shadow, bright, 10, .96)
        if goblin:
            # Recess the reddish cup into a thick cartilage rim.
            outline = [(-.010, -.037, .091), (-.066, -.029, .156), (-.212, .041, .254),
                       (-.128, .069, .218), (-.043, .067, .163), (.017, .033, .097)]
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
            for i in range(4):
                m.vane(head, c+v(-.043, .022-.023*i, .093*s),
                       c+v(-.202+.008*i, .048-.052*i, (.114+.006*i)*s), .029, Z*s,
                       '544335', '999384', FUR, .54)
    return head


def scamp_teeth(m, head, c, master):
    jaw = m.bone('Jaw', head, c+v(.061, -.047))
    if m.detail:
        from roster import workshop
        return workshop.grin(m, head, jaw, c, master)
    m.loft(jaw, 'a98d71', [(c+v(.096, -.121), .038, .033, '63503d'),
                           (c+v(.095, -.098), .055, .074), (c+v(.089, -.074), .049, .086)], 8, 10)
    for s in SIDES:
        m.loft(jaw, '251612', [(c+v(.143-.066*t*t,-.069+.04*t,.089*s*t), .013-.008*t, .011-.007*t)
                               for t in (0,.58,1)], 4, 10, s*Z, Y)
        for i in range(5):
            t = (i+.5)/5
            p = c+v(.156-.068*t*t, -.07+.038*t, .086*t*s)
            y = .007+.004*(i%2)
            m.spike(jaw, 'd4b683', p+.008*Y, p-y*Y, .007, CLOTH, 4)
    if master:
        m.loft(head, '633721', [(c+.037*Y, .141, .133, BOOT), (c+.055*Y, .145, .132),
                                (c+v(-.028, .084), .162, .149, '774427'),
                                (c+v(-.016, .123), .135, .111, BELT),
                                (c+v(.064, .203), .034, .032, BOOT)], 12, 7)
        for s in SIDES:
            p = c+v(.026, .054, .134*s)
            m.tube(head, GOLD, p, p+Z*s*.019, .016, n=6, finish=METAL)
        m.loft(head, BELT, [(c+v(.094, .046), .088, .112, BOOT),
                            (c+v(.104, .060), .105, .118)], 8, 7)
        m.sun(head, c+v(.140, .126), unit(X+.23*Y), .047, rays=5)
    else:
        for i in range(-4, 5):
            m.vane(head, c+v(.039, .076, i*.02), c+v(-.206+.005*i*i, .117-.005*i*i+.017*sin(i*3), i*.024),
                   .026, Y, '53473d', '948b7f', FUR, .52+.25*cos(i))


def shackle(m, ankle, shin):
    m.loft(shin, IRON, [(ankle+Y*y+.49*y*X, r, r, col) for y, r, col in (
        (.023, .053, BRONZE), (.033, .061, IRON), (.099, .061, DARK), (.108, .059, STEEL))], 8, METAL)
    ball = ankle+v(-.313, .056, .031)
    m.loft(0, '564d47', [(ball+.121*sin(h)*Y, .121*cos(h), .121*cos(h), '796e65' if h > 0 else '4e4038')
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
    knee = v(.104-.065*s if master else .125-.014*s, .26+.015*s, .111*s)
    ankle = v(-.124*s-.004 if master else -.036*s+.029, .066, .131*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if m.detail:
        from roster import workshop
        workshop.scamp_leg(m, thigh, shin, foot, hip, knee, ankle, s)
        if s > 0 and not master:
            workshop.irons(m, ankle, shin)
        return
    skin = '968069'
    patella = blend(thigh, shin, .4)
    m.loft(thigh, skin, [(hip, .068,.063), (hip*.51+knee*.49,.061,.057,'ae9876'),
                        (knee,.038,.045,skin,patella)], 7, 10, knee-hip, Z)
    m.loft(shin, skin, [(ankle-.021*Y,.034,.029), (ankle*.68+knee*.32-.018*X,.031,.033),
                        (ankle*.48+knee*.52-.017*X,.044,.042), (knee-.025*Y,.041,.039,'705342'),
                        (knee+.014*Y,.042,.044,skin,patella), (knee+.039*Y,.021,.027,skin,patella)], 7, 10)
    m.loft(foot, skin, [(ankle+v(.04,-.061), .102, .058, '664637'),
                        (ankle+v(.033,-.027), .091, .061), (ankle, .043, .037)], 7, 10)
    for j in range(4):
        p = ankle+v(.095, -.034, (j-1.5)*.032)
        q = p+v(.069-.008*j, -.01, (j-1.5)*.012)
        m.tube(foot, skin, p, q, .022, .017, 4, 10)
        m.spike(foot, LINEN, q, q+v(.026,-.019), .014, CLOTH, 4)
    if s > 0 and not master:
        shackle(m, ankle, shin)


def scamp_coat(m, spine, master, coat, trim):
    hem = m.bone('Mantle', 0, v(-.04,.516))
    if m.detail:
        from roster import workshop
        return workshop.smock(m, spine, hem, master)
    m.loft(spine, coat, [(v(-.053,.397), .115, .134, coat, 0),
                         (v(-.035,.535), .106, .12), (v(.026,.701), .132, .142),
                         (v(.041,.791), .133, .157), (v(.062,.856), .092, .104)], 12, folds=.09)
    m.vane(spine, v(-.055,.827), v(-.141,.559), .054, -X, coat, ROYAL, TEAM, .48)
    first = len(m.xyz)
    m.loft(hem, coat, [(v(-.060,.288), .201, .211, trim), (v(-.055,.302), .195, .205),
                       (v(-.036,.397), .176,.184), (v(-.034,.519), .129, .142, coat, 0)], 18, folds=.131)
    for i in range(54):
        t = i*tau/18
        # The master's front panel hangs between the knees. Both sides are split for movement.
        split = .038*abs(sin(t))-.038*cos(2*t) if master else .048*(i%2)+.052*cos(3*t)
        m.xyz[first+i][1] += (.045*cos(t)+split+.020*sin(5*t))*(.32 if i>=36 else 1)
    # Close the irregular tunic hem with a dark recessed lining, rather
    # than a single stretched fan of triangles across the knees.
    del m.tris[-32::2]
    lining = m.point(hem, v(-.05,.371), BOOT, CLOTH)
    for i in range(18):
        m.tris.append((lining,first+(i+1)%18,first+i))
    m.loft(0, BELT, [(v(-.03,.473), .138, .149, BOOT), (v(-.027,.527), .13, .146)], 11, 7)
    if master:
        m.sun(hem, v(.146,.377,.009), X, .056)
        for s in SIDES:
            m.vane(hem,v(.082,.499,.076*s),v(.125,.274,.108*s),.012,X,GOLD,BRONZE,METAL,.85)
    else:
        # Uneven tatters run up over the belt line and split beneath it.
        for i in range(11):
            t = (i+1)*tau/12
            n = v(cos(t), 0, sin(t))
            root = v(-.036,.462)+.128*n
            tip = v(-.056,.210+.09*cos(t)+.037*sin(4*t))+.20*n
            m.vane(hem, root, tip, .047, n, '62442f', 'aa8c67', bend=.51)
        for s in SIDES:
            m.vane(spine,v(.139,.824,.083*s),v(.119,.586,-.057*s),.031,X,trim,'4c3824',CLOTH,.61)
            m.vane(spine,v(-.038,.78,.123*s),v(-.185,.448,.112*s),.044,-X,coat,trim,FUR,.54)
        # Crossing knot and two loose rope ends.
        m.tube(0,'c8a572',v(.056,.474,.106),v(.071,.519,.097),.023,.019,6,7)
        for t in (1,-1):
            m.vane(hem,v(.069,.487,.111),v(.097,.365+t*.04,.158+t*.041),
                   .013,Z,'cfac77','7a5839',7,1.08)
        for h in (.475,.493,.512):
            m.tube(0, 'aa885a', v(-.032,h), v(-.031,h+.013), .151, .15, 9)


def blunderbuss(m, spine, stock, chamber, axis, up):
    if m.detail:
        from roster import workshop
        workshop.gun(m, spine, stock, chamber, axis, up)
    else:
        m.tube(spine, BOOT, v(.110,.817,.139), v(.129,.536,-.114), .046, .044, 6, 7)
        for i in range(5):
            p = v(.161,.786-.042*i,.142-.041*i)
            m.tube(spine, BELT, p, p+v(-.005,.044,-.042), .022, n=6, finish=7)
            m.tube(spine, GOLD, p, p+v(.005,-.019,.02), .021, n=6, finish=METAL)
        # Powder horn curves forward below the breech.
        m.loft(0, LINEN, [(v(-.215,.493,.159),.051,.045,BRONZE),
                          (v(-.207,.419,.171),.053,.044),
                          (v(-.153,.373,.184),.041,.039),
                          (v(-.071,.366,.188),.027,.023,IVORY),
                          (v(.027,.407,.162),.009,.008,BRONZE)], 7, CLOTH, X-Y, Y)
        for s in SIDES:
            p = v(.294,.61,s*.081)
            m.tube(stock,GOLD,p,p+.018*s*Z,.027,n=6,finish=METAL)
        m.loft(stock, WOOD, [(v(-.117,.425,.145),.057,.042,BOOT),
                            (v(-.084,.431,.135),.062,.043), (v(.103,.499,.107),.043,.038),
                            (v(.189,.549,.049),.038,.042), (chamber,.049,.043,BELT)], 6,6,X,Y)
        m.loft(stock, BRONZE, [(chamber+axis*d,r,r,col) for d,r,col in
               [(-.056,.054,DARK),(.009,.065,BRONZE),(.057,.069,GOLD),(.078,.064,BRONZE),
                (.233,.046,BRONZE),(.247,.061,GOLD),(.266,.052,BELT),(.378,.106,BRONZE),
                (.393,.116,GOLD),(.4,.096,EDGE),(.36,.085,BOOT),(.33,.077,INK)]], 11, METAL, axis, up)


def gremlin(m, spine):
    master = m.name == 'gremlin-master'
    skin = '968069'
    coat = '223375' if master else '81664f'
    trim = 'c5914e' if master else 'af9070'
    for s in SIDES:
        scamp_legs(m, s, master)
    scamp_coat(m, spine, master, coat, trim)
    c = v(.203,.925 if master else .913)
    head = workshop_face(m, spine, c, True)
    scamp_teeth(m, head, c, master)
    if master:
        axis = direction(-.31)
        up = np.cross(Z, axis)
        stock = m.bone('Stock', spine, v(0,.733))
        chamber = v(.264,.565)
        blunderbuss(m, spine, stock, chamber, axis, up)
        m.bone('Grip', stock, chamber+.4*axis, label='muzzle')
    for s in SIDES:
        if master:
            h = chamber+.177*axis-.048*up-.022*Z if s < 0 else v(.148,.52,.094)
            elbow = v(.026 if s > 0 else .19, .524, s*.222)
        else:
            h = v(-.041 if s > 0 else .295, .390 if s > 0 else .458, .195*s)
            elbow = v(-.086 if s > 0 else .125, .577, .166*s)
        a = v(.028,.755,s*.141)
        upper = m.bone('Support' if master else 'Fist', stock if master else spine, a, s)
        fore = m.bone('Forearm', upper, elbow, s)
        grip = m.bone('Grip', fore, h, s)
        if m.detail:
            from roster import workshop
            workshop.scamp_arm(m, upper, fore, grip, a, elbow, h, s, master)
            continue
        m.loft(upper, skin, [(a,.049,.053), (a*.48+elbow*.52,.046,.039),
                             (elbow,.033,.031,skin,blend(upper,fore,.45))], 6, 10, elbow-a, Z)
        start = len(m.xyz)
        m.loft(upper, coat, [(a-.181*(elbow-a), .042, .046, trim), (a, .077, .081),
                            (a+.24*(elbow-a), .067, .071), (a+.285*(elbow-a), .067, .07, trim)],
               8, CLOTH, unit(elbow-a), Z)
        if not master:
            for i in range(16, 32):
                m.xyz[start+i] += (.14*sin(i*2.35)-.099)*(elbow-a)
        m.loft(fore, skin, [(elbow-.047*(h-elbow),.025,.028,skin,blend(upper,fore,.45)),
                            (elbow*.8+h*.2,.041,.039,'b19a79'), (elbow*.35+h*.65,.027,.024),
                            (h,.025,.023,skin,grip)], 7, 10, unit(h-elbow), Z)
        m.oval(grip, skin, h, (.052,.055,.033), 6, 10)
        for j in range(4):
            u = j-1.5
            p = h+v(.021*u,-.022,.014*s)
            q = p+v(.009 if master else u*.017, -.016 if master else -.053-.007*cos(u),-.012*s)
            r = q+v(.017 if master else -.015,-.015 if master else -.031,-.032*s)
            m.loft(grip, skin, [(p,.015,.017), (q,.014,.013,'c1a684'),
                                 (r,.007,.008,'76533b')], 4,10,r-p,X)
            if not master:
                m.spike(grip,LINEN,r,r+v(-.018,.005,-.014*s),.007,CLOTH,4)
        m.tube(grip, skin, h+.036*X, h+v(.061,-.03,-.02*s), .017,.01,5,10)


def ironbeard(m, spine, guard):
    c = v(.051,.984)
    head = workshop_face(m, spine, c, False)
    beard = m.bone('Plume', head, c+v(.077,-.064), label='braid')
    if m.detail:
        from roster import workshop
        return workshop.ironbeard(m, head, beard, c, guard)
    # A forked beard merges into sideburns and the upper lip. Alternate the lay
    # of each knot in the side braids, cinching it on either side of the cuff.
    m.loft(beard, 'a74314', [(c+v(.172,-.343),.015,.018,'5d230e'),
                             (c+v(.159,-.241),.055,.052,'893311'),
                             (c+v(.121,-.153),.064,.089,'a34318'),
                             (c+v(.084,-.086),.069,.103,'bf5c22'),
                             (c+v(.059,-.042),.061,.095,'74361a')], 10, FUR, folds=.17)
    for s in SIDES:
        m.vane(beard, c+v(.152,-.041,-.012*s), c+v(.175,-.124,.086*s), .021,
               X+.64*Y, 'd77128', '63301c', FUR, 1.12)
        m.vane(beard, c+v(.004,.033,.100*s), c+v(.138,-.191,.094*s), .041,
               s*Z,'76341b','c65a1b',FUR,.55)
        m.loft(beard, '974220', [(c+v(.195,-.302,.069*s), .009,.009),
                 (c+v(.187,-.281,.068*s),.024,.028,'bd5923'),
                 (c+v(.165,-.242,.064*s),.029,.026),
                 (c+v(.182,-.211,.064*s),.032,.029,'d26c28'),
                 (c+v(.170,-.177,.066*s),.042,.033),
                 (c+v(.171,-.144,.071*s),.037,.038,'c25e21'),
                 (c+v(.136,-.112,.083*s),.044,.043),
                 (c+v(.086,-.072,.081*s),.043,.038,'713518')], 6, FUR, folds=.12)
        p = c+v(.175,-.256,.065*s)
        m.tube(beard, GOLD if guard else BRONZE, p-.019*Y, p+.019*Y, .029, .034, 6, METAL)
    trim = GOLD if guard else '705f52'
    steel = 'a4acb5' if guard else '657282'
    m.loft(head, steel, [(c+.018*Y,.129,.125,DARK),
                        (c+.022*Y,.135,.131,trim), (c+.043*Y,.133,.132,trim),
                        (c+.052*Y,.129,.125), (c+.107*Y,.106,.109),
                        (c+.135*Y,.057,.058), (c+.148*Y,.019,.017)], 10, 13 if guard else METAL)
    m.vane(head,c+v(-.046,.134),c+v(.134,.021),.015,v(1,1),trim,trim,METAL,3.72)
    if guard:
        m.vane(head,c+v(.131,.048),c+v(.144,-.016),.016,X,GOLD,EDGE,METAL)
    else:
        for i in range(-3,4):
            p = c+v(.135*cos(.47*i),.031,.134*sin(.47*i))
            m.spike(head, BRONZE, p-.003*Y,p+.006*Y,.010,METAL,4)


def mine_boot(m, s, guard):
    hip = v(0,.419,.103*s)
    knee = v(.081-s*.066,.248,.149*s)
    ankle = v(.024-.077*s,.073,.177*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if m.detail:
        from roster import workshop
        return workshop.boot(m, thigh, shin, foot, hip, knee, ankle, s, guard)
    steel = '9b9ba0'
    cloth = steel if guard else '634839'
    trim = GOLD if guard else 'ac9274'
    mat = 13 if guard else 7
    m.loft(thigh, cloth, [(knee-.039*Y,.078,.073,DARK if guard else BOOT),
                          (knee+.012*Y,.095,.089), (knee+.057*Y,.102,.105),
                          (hip,.119,.10)], 7, mat,folds=0 if guard else .116)
    m.loft(shin, cloth, [(ankle-.021*Y,.073,.072),
                         (ankle+.027*Y,.072,.071), (ankle*.55+knee*.45,.083,.086),
                         (knee-.067*Y,.092,.093,trim),
                         (knee-.044*Y,.096,.095,trim),
                         (knee-.021*Y,.085,.081)], 7, mat)
    toe = v(.061,0,.026*s)
    m.loft(foot, cloth, [(ankle+toe-.073*Y,.139,.081,BOOT),
                         (ankle+toe-.056*Y,.14,.08,BRONZE if guard else BELT),
                         (ankle+toe-.026*Y,.134,.081),
                         (ankle+toe*.3+.018*Y,.087,.074)], 8, mat)
    if guard:
        m.loft(shin, STEEL, [(knee+v(.062,-.058),.047,.062,GOLD),
                              (knee+v(.054,.0),.066,.084), (knee+v(.033,.065),.067,.071,GOLD)], 6, 13)
    else:
        for i in range(3):
            p = ankle+(knee-ankle)*(.07+.16*i)+.084*X
            m.tube(shin, 'a0805e', p+v(-.015,.014,.046), p+v(-.015,-.004,-.046), .007, n=4)


def miner_coat(m, spine, guard):
    cape = m.bone('Mantle', spine, v(-.1,.844))
    if m.detail:
        from roster import workshop
        return workshop.doublet(m, spine, cape, guard)
    coat = '263c83' if guard else '60402f'
    trim = GOLD if guard else '895736'
    m.loft(spine, coat, [(v(0,.442),.172,.191,coat,0),
                     (v(0,.608),.163,.188), (v(.011,.752),.179,.227),
                     (v(0,.831),.157,.217), (v(0,.907),.116,.152)], 10, CLOTH if guard else 7)
    first = len(m.xyz)
    m.loft(0, coat, [(.279*Y,.227,.268,trim), (.297*Y,.228,.265),
                     (.481*Y,.182,.199)], 16, CLOTH if guard else 7, folds=.073)
    for i in range(32):
        t = i*tau/16
        m.xyz[first+i] += v(.014*sin(3*t),.021*cos(t)+.018*sin(3*t)-.018*sin(t),.012*sin(t))
    m.loft(0, BOOT, [(.448*Y,.199,.23),(.524*Y,.195,.221)], 10, 7)
    if guard:
        m.sun(0, v(.202,.486), X, .045, rays=5)
    else:
        m.loft(0, 'ad7142', [(v(.193,.486),.049,.039),(v(.206,.486),.048,.038),
                             (v(.209,.486),.033,.026,BOOT)], 4,METAL,X,Y+Z)
        m.vane(spine, v(.08,.855,.219), v(.174,.523,-.074), .054, X, '805440',BOOT,7,.99)
    fabric = coat if guard else '736758'
    start = len(m.xyz)
    m.loft(cape, fabric, [(v(-.282,.163),.083,.315,trim), (v(-.274,.189),.082,.319),
                       (v(-.196,.55),.067,.257), (v(-.114,.799),.101,.209)],
           16, CLOTH if guard else FUR)
    for i in range(64):
        t = i*tau/16
        fall = 1-i//16*.25
        m.xyz[start+i] += fall*v(.031*cos(6*t)+.028*sin(3*t), .051*sin(3*t)+.037*cos(t), .021*cos(5*t))
    m.vane(cape,v(-.192,.791),v(-.368,.215,.022),.078,-X,ROYAL,COBALT,TEAM,.23)
    # The pelt follows the slope of the shoulders.
    start = len(m.xyz)
    m.loft(spine, '70655b', [(v(-.092,.751),.162,.333,'65544a'),
                      (v(-.063,.842),.207,.307,'998376'),
                      (v(-.034,.904),.194,.25,'c0af95'),
                      (v(-.037,.95),.118,.155)], 13, FUR, folds=.118)
    for i in range(39):
        t = i*tau/13
        m.xyz[start+i][1] += (.069*cos(t)-.044*abs(sin(t))+.018*sin(5*t))*(1-i//13*.36)
    if guard:
        m.loft(0, ROYAL, [(v(.229,.216),.016,.075,GOLD), (v(.228,.247),.017,.079),
                           (v(.202,.464),.014,.063)], 7)
        m.sun(0, v(.249,.317), X, .041, rays=5)
        for s in SIDES:
            p = v(.061,.381,s*.207)
            m.loft(0, STEEL, [(p-.064*Y,.126,.094,GOLD),
                               (p-.044*Y,.124,.091), (p+.029*Y,.105,.067),
                               (p+.044*Y,.114,.081,GOLD), (p+.079*Y,.108,.073)], 6, 13)
    if not guard:
        m.loft(0, BELT, [(v(.166,.313,.141),.034,.063,BOOT), (v(.181,.386,.134),.05,.069),
                         (v(.156,.473,.123),.047,.071)], 6, 7)
        m.tube(0, BOOT, v(.182,.421,.074), v(.182,.421,.191), .043, n=6, finish=7)
        m.oval(0, BRONZE, v(.235,.404,.14), (.015,.021,.015), 5, METAL)
        for s in SIDES:
            for i in range(4):
                p = v(.114-.078*i,.882,.158*s)
                m.vane(cape,p,p+v(-.085,-.161+.031*cos(i),s*.174),.071,s*Z,'b2a08a','514639',FUR,.57)


def forge_tool(m, grip, h, axis, guard):
    edge = np.cross(axis, Z)
    tip = h+(.276 if guard else .224)*axis
    base = h-axis*(.319 if guard else .356)
    m.tube(grip, WOOD if guard else '72432b', base, tip, .018,.023,6,6)
    for p in (base,tip-.148*axis):
        m.tube(grip, GOLD if guard else IRON, p-.018*axis,p+.031*axis,.029,.031,5,METAL)
    if guard:
        # Draw the inner hook and blade crescent with a bevel on each face.
        m.tube(grip, IRON, tip-.1*axis,tip+.064*axis,.046,.041,6,METAL)
        start = len(m.xyz)
        surface = len(m.tris)
        for y, inner, outer in [(-.239,.169,.175),(-.157,.102,.221),(-.068,.025,.248),
                                 (.043,.021,.257),(.128,.086,.235),(.198,.179,.19)]:
            p = tip+axis*y
            for d, z, col in ((inner,-.019,IRON), (outer-.023,-.017,STEEL),
                              (outer,0,PALE), (outer-.023,.017,STEEL), (inner,.019,IRON)):
                m.point(grip,p+edge*d+Z*z,col,13)
            if y != -.239:
                m.join(start,5)
                start += 5
        for i in range(1,4):
            a = start-25
            m.tris.extend([(a,a+i+1,a+i),(start,start+i,start+i+1)])
        m.tris[surface:] = [tri[::-1] for tri in m.tris[surface:]]
    else:
        # Eight-sided section with narrow corner bevels and recessed striking faces.
        start = len(m.xyz)
        for t, w, col in [(-.148,.067,STEEL),(-.135,.079,IRON),(.123,.079,'746969'),(.140,.067,STEEL)]:
            for x, z in ((1,.78),(.78,1),(-.78,1),(-1,.78),(-1,-.78),(-.78,-1),(.78,-1),(1,-.78)):
                m.point(grip,tip+t*edge+w*(x*axis+z*Z),col,METAL)
        for i in range(3):
            m.join(start+8*i,8)
        for i in range(1,7):
            m.tris.extend([(start,start+i+1,start+i),(start+24,start+24+i,start+25+i)])
        for i in range(6):
            p = h-axis*(.093+.044*i)
            m.tube(grip,'4a3228',p,p+.012*axis,.023,.024,4,7)


def aegis(m, grip, hand):
    facing = unit(X+.16*Z)
    surface = len(m.tris)
    side = np.cross(Y,facing)
    c = hand+.067*facing
    outline = [(.0,.346),(.184,.263),(.213,.13),(.186,-.154),(.122,-.262),(0,-.377)]
    outline += [(-x,y) for x,y in outline[1:-1][::-1]]
    start = len(m.xyz)
    for k,(scale,depth,col) in enumerate([(1,-.04,BOOT),(1,-.004,BRONZE),(.965,.011,GOLD),
                                          (.893,.016,GOLD),(.877,.005,'a9acb4')]):
        for x,y in outline:
            m.point(grip,c+side*x*scale+Y*y*scale+facing*(depth-x*x*.72),col,METAL)
        if k:
            m.join(start+10*(k-1),10)
    m.tris[surface:] = [tri[::-1] for tri in m.tris[surface:]]
    a = m.point(grip, c-.041*facing, IRON, METAL)
    b = m.point(grip, c+.023*facing, STEEL, METAL)
    for i in range(10):
        j = (i+1)%10
        m.tris.extend([(a,start+i,start+j),(b,start+40+j,start+40+i)])
    m.sun(grip,c+.028*facing, facing, .147,rays=8)
    for i in (0,1,3,5,7,9):
        x,y = outline[i]
        p = c+side*.926*x+Y*.926*y+facing*(.014-.72*x*x)
        m.spike(grip,EDGE,p,p+.013*facing,.012,METAL,4)


def dwarf(m, spine):
    guard = m.name == 'dwarf-defender'
    miner_coat(m, spine, guard)
    ironbeard(m, spine, guard)
    for s in SIDES:
        mine_boot(m, s, guard)
        hand = (v(.316,.544,-.259) if guard else v(.178,.454,-.288)) if s < 0 else v(.126,.511,.298)
        elbow = v(-.029,.588,s*.276)
        hub = v(0,.762,.207*s)
        upper = m.bone('Shield' if s<0 else 'UpperArm',spine,hub,s)
        fore = m.bone('Forearm' if s<0 else 'Elbow',upper,elbow,s)
        wrist = m.bone('Grip' if s<0 else 'Sword',fore,hand,s)
        if m.detail:
            from roster import workshop
            workshop.arm(m, upper, fore, wrist, hub, elbow, hand, s, guard,
                         direction(.924 if guard else .864))
            continue
        metal = STEEL if guard else '755240'
        trim = GOLD if guard else BELT
        mat = 13 if guard else 7
        if guard:
            m.loft(upper,metal,[(hub-.139*Y,.112,.117,trim),
                                (hub-.126*Y,.108,.112), (hub-.064*Y,.099,.098)], 7, mat)
        m.loft(upper,metal,[(elbow-.02*Y,.084,.085,BOOT,fore),
                            (hub-.104*Y,.104,.119), (hub-.075*Y,.128,.139,trim),
                            (hub,.141,.129), (hub+.073*Y,.098,.109)],8,mat)
        axis = unit(hand-elbow)
        m.loft(fore,metal,[(elbow-.05*axis,.068,.072),
                           (elbow+.049*axis,.094,.084,trim), (hand-.099*axis,.076,.079),
                           (hand-.061*axis,.071,.074,trim), (hand,.046,.048,BOOT,wrist)],7,mat,axis,Z)
        p = v(.113,.832,.171*s)
        m.tube(upper,trim,p,p+.031*X,.038,.043,6,METAL)
        if not guard:
            for i in range(2):
                point = elbow+axis*(.029+.021*i)
                m.tube(fore, 'a18060', point, point+.014*axis, .091,.092,7,7)
        tool = direction(.924 if guard else .864)
        m.oval(wrist,SKIN,hand,(.056,.065,.055),6,10)
        for i in range(4):
            p = hand+tool*(i-1.5)*.026+.037*Z*s
            m.tube(wrist,SKIN,p,p+v(.047,-.021,-.039*s),.017,n=4,finish=10)
        m.tube(wrist,SKIN,hand+v(.019,.046,-.024*s),
               hand+v(.064,.008,-.014*s),.022,.017,5,10)
        if s>0:
            forge_tool(m,wrist,hand,tool,guard)
        elif guard:
            aegis(m,wrist,hand)


def gargoyle(m, spine):
    # A crouching roof sentinel. The haunches sit outside the braced arms.
    black = m.name.startswith('obsidian')
    rock, edge, shade = ('32323f', '72778c', '12101b') if black else ('817b77', 'b0a9a2', '4b4442')
    stone = 14
    c = v(.278, .982 if black else 1.011)
    head = m.bone('Skull', spine, c-.109*X)
    jaw = m.bone('Jaw', head, c-.069*Y)
    limbs = {}
    for s in SIDES:
        upper = m.bone('Fist', spine, v(.048, .778, .226*s), s)
        fore = m.bone('Forearm', upper, v(.107, .509, .256*s), s)
        claw = m.bone('Grip', fore, v(.302, .092, .186*s), s)
        thigh = m.bone('Thigh', 0, v(-.167, .276, .154*s), s)
        shin = m.bone('Shin', thigh, v(.014, .427, .337*s), s)
        foot = m.bone('Hoof', shin, v(-.188, .098, .384*s), s)
        wing = m.bone('Wing', spine, v(-.111, .792, .128*s), s)
        hub = v(-.061, 1.298, .453*s) if black else v(-.091, 1.211, .254*s)
        fan = m.bone('Forewing', wing, hub, s)
        limbs[s] = upper, fore, claw, thigh, shin, foot, wing, fan
    tail = m.bone('Tail', 0, v(-.171, .327))
    if m.detail:
        from roster.academy_sculpt import stone_sentinel
        return stone_sentinel(m, spine, c, head, jaw, limbs, tail, black)
    m.loft(spine, rock, [
        (v(-.14, .137), .109, .125, shade, 0), (v(-.153, .288), .188, .194, rock, 0),
        (v(-.119, .456), .152, .163, rock, blend(0, spine, .44)), (v(-.066, .598), .185, .197),
        (v(-.004, .729), .223, .239), (v(.034, .828), .214, .216),
        (v(.116, .906), .159, .143), (v(.18, .942), .111, .126)], 11, stone)
    m.vane(spine, v(-.079, .897), v(-.26, .449), .061, -X, ROYAL, COBALT, TEAM, .72)
    m.loft(head, rock, [(c-.082*Y, .112, .091, shade), (c-.044*Y, .134, .122),
                        (c+.024*Y, .128, .123), (c+.079*Y, .113, .102),
                        (c+v(-.022, .112), .063, .054)], 10, stone)
    m.loft(head, rock, [(c+v(.115, -.075), .054, .081, shade),
                        (c+v(.117, -.056), .07, .079),
                        (c+v(.128, -.03), .067, .055, edge),
                        (c+v(.111, .014), .042, .028)], 8, stone)
    m.loft(jaw, rock, [(c+v(.151, -.159), .013, .016, shade),
                       (c+v(.123, -.116), .06, .048, edge),
                       (c+v(.084, -.096), .089, .08),
                       (c+v(.095, -.076), .078, .078, '19151b')], 7, stone)
    for s in SIDES:
        side = s*Z
        # A low scowl, high cheekbones and a deep, swept ear.
        m.vane(head, c+v(.136, -.013, .026*s), c+v(.083, .017, .114*s),
               .019, X, FROST if black else '171417', ICE if black else shade, LIGHT if black else stone, .72)
        m.vane(head, c+v(.145, -.008, .001*s), c+v(-.005, .068, .151*s),
               .039, X+side, rock, edge, stone, .76)
        m.vane(head, c+v(.146, -.071, .054*s), c+v(-.02, .001, .139*s),
               .037, side, shade, rock, stone, .88)
        ear = c+v(-.13, .112, .218*s)
        m.vane(head, c+v(.041, -.054, .092*s), ear, .061, X, shade, rock, stone, .14)
        m.vane(head, c+v(.065, .027, .091*s), ear, .016, X, rock, edge, stone, .31)
        m.spike(head, '141315', c+v(.19, -.04, .014*s), c+v(.171, -.057, .063*s), .011, stone)
        for i in range(3):
            p = c+v(.172-i*.012, -.064, s*(.021+i*.023))
            m.spike(head, edge, p, p-.024*Y, .01, stone, 4)
        horn = c+v(.005, .066, s*.071)
        path = [(-.108, .068, .054), (-.162, .191, .087), (-.25, .261, .115),
                (-.327, .262, .132)] if black else [(-.052, .044, .045), (-.068, .097, .035),
                                                   (-.046, .139, .009), (-.016, .151, -.003)]
        m.loft(head, rock, [(horn, .058, .057, shade)] + [
            (horn+v(x, y, z*s), r, r, color) for (x, y, z), r, color in zip(
                path, (.051, .036, .021, .003), (rock, rock, edge, edge))],
            6, stone, unit(v(-1, .83 if black else 2)), Z)
        # Chiselled chest, deltoid, biceps, and knotted wrist.
        m.loft(spine, rock, [(v(.11,.609,.064*s), .068, .055, shade),
                             (v(.159,.679,.094*s), .087, .108),
                             (v(.142,.756,.122*s), .105, .126),
                             (v(.073,.843,.154*s), .103, .08)], 7, stone)
        m.vane(spine, v(.193,.743,.035*s), c+v(-.11,-.013,.115*s),
               .035, X+side, rock, edge, stone, .6)
        upper, fore, claw, thigh, shin, foot, wing, fan = limbs[s]
        a, b, hand, hip, knee, ankle = (m.joints[j][2] for j in limbs[s][:6])
        # A continuous deltoid and upper arm keeps the elbow connected under load.
        m.loft(upper, rock, [(b-.033*Y, .064, .068, shade, blend(upper, fore, .75)),
                             (b, .081, .071, rock, blend(upper, fore, .44)),
                             (b+v(.016,.09), .098, .092),
                             (a+v(.023,-.113), .116, .094, shade),
                             (a+v(.014,-.065,.024*s), .14, .114),
                             (a+.027*Y, .153, .137), (a+v(-.024,.106), .122, .103),
                             (a+v(-.043,.149,-.039*s), .063, .064)], 8, stone)
        m.vane(upper, b+.057*side, a+v(.093,-.059,.069*s), .046, side, shade, rock, stone, .62)
        m.loft(fore, rock, [(hand, .067, .075), (hand+v(-.041, .095), .063, .064),
                            (.52*b+.48*hand, .09, .074), (.77*b+.23*hand, .114, .098),
                            (.94*b+.06*hand, .094, .086), (b+Y*.039, .071, .063, shade,
                            blend(fore, upper, .71))], 8, stone)
        m.vane(fore, b+.083*side, hand+v(.017,0,.063*s), .054, side, edge, rock, stone, .56)
        m.vane(fore, b+.082*X, hand+v(.056,0,.024*s), .045, X, rock, edge, stone, .62)
        m.loft(thigh, rock, [(hip-.167*Y, .079, .087, shade), (hip+v(-.035,-.076,.091*s), .157, .139),
                             (hip+.132*side, .18, .154), (knee+v(-.078,-.052), .167, .156),
                             (knee+v(-.032,.034), .15, .132), (knee+.103*Y, .089, .083),
                             (knee+.124*Y, .047, .049)], 8, stone)
        m.loft(shin, rock, [(ankle, .066, .073), (ankle+v(.062, .087, .014*s), .064, .073),
                            (knee+v(-.034, -.119, .068*s), .098, .089),
                            (knee+v(.018,-.044,.054*s), .114, .1),
                            (knee+v(.044,.045,.009*s), .081, .084)], 8, stone)
        m.vane(shin, knee+v(.046,.025,.11*s), ankle+.064*side, .059, side, rock, edge, stone, .97)
        for joint, palm in ((claw, hand), (foot, ankle)):
            m.loft(joint, rock, [(palm+v(.05, -.072), .128, .11, shade),
                                 (palm+v(.044, -.024), .124, .103),
                                 (palm+.034*Y, .069, .074)], 6, stone)
            for i in (-1.5, -.5, .5, 1.5):
                p = palm+v(.153-.026*abs(i), -.046, i*.066)
                m.loft(joint, rock, [(p+v(-.102,.037,-.031*i), .036, .032),
                                     (p+v(-.012,.013), .041, .037),
                                     (p+v(.046, -.01, .006*i), .027, .023, edge),
                                     (p+v(.06, -.044, .009*i), .002, .002, shade)], 3, stone, X, Y)
        if black:
            m.vane(spine, v(.251, .749, .132*s), v(.237, .676, .013*s), .006, X, ICE, ICE, LIGHT, 1)
            m.vane(fore, b+.111*side, hand+v(-.07, .157, .097*s), .006, side, ICE, ICE, LIGHT, .63)
            m.vane(upper, a+v(-.056,.087,.116*s), a+v(.043,-.092,.125*s),
                   .006, side, ICE, FROST, LIGHT, .84)
        sentinel_wing(m, wing, fan, s, black, rock, edge, shade)
    m.loft(tail, rock, [(v(-.162, .312), .088, .088), (v(-.337, .133), .064, .057),
                         (v(-.565, .077), .036, .048), (v(-.723, .158), .009, .008)],
           6, stone, -X, Z)


def sentinel_wing(m, wing, fan, s, black, rock, edge, shade):
    root, hub = m.joints[wing][2], m.joints[fan][2]
    m.loft(wing, rock, [(root, .086, .089), (.46*hub+.54*root-.07*X, .07, .073),
                        (hub, .048, .052, edge)], 7, 14, unit(hub-root), X)
    m.spike(fan, edge, hub, hub+v(.093, .032, -.024*s), .041, 14)
    # The stone membrane cups between each pair of curved spines.
    tips = [(-.147, .66, .138), (-.312, .403, .632), (-.296, .232, .971),
            (-.257, .49, 1.057), (-.222, .813, 1.014)] if black else [
                (-.135, .541, .131), (-.423, .1, .201), (-.524, .287, .32),
                (-.567, .513, .374), (-.54, .809, .388)]
    for i, (x, y, z) in enumerate(tips):
        tip = v(x, y, s*z)
        mid = .53*hub+.47*tip+v(-.122, .06, .105*s)
        m.loft(fan, edge, [(hub, .038, .034), (mid, .035, .034, rock), (tip, .007, .01)],
               4, 14, unit(tip-hub), Z)
        if i:
            crease = (prev+tip)*.386+.228*hub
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
                # Follow the forward skin of the folded panel.
                lift = normal*np.sign(normal[0])*.012
                m.vane(fan, bend+lift, crease+lift, .006, lift, FROST, ICE, LIGHT)
        prev, back = tip, mid


def construct(m, spine):
    # All suits are built around a dark, articulated core. The iron cuirass
    # hangs in a shallow arch. The enchanted one drops to a central keel.
    royal = m.name == 'animated-armor'
    metal = 13 if royal else METAL
    plate, trim, dark = ('989295', 'd09b44', '292432') if royal else ('716765', 'a27859', '302928')
    width = .244 if royal else .253
    gilded = m.name == 'golden-golem'
    if gilded:
        metal, plate, trim, dark, width = 13, 'bb8032', 'efc871', '432919', .266

    head = m.bone('Skull', spine, v(.015, .964))
    limbs = {}
    for s in SIDES:
        carry = royal and s == 1
        hip = v(0, .476, .121*s)
        knee = v(.069-.063*s, .287, .156*s) if gilded else v(.043-.026*s, .264, .151*s)
        ankle = v(-.047-.117*s, .079, .188*s) if gilded else v(-.018-.084*s, .079, .19*s)
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        shoulder = v(0, .857, s*width)
        elbow = v(-.039, .641, s*(width+.102)) if gilded else v(-.039, .66, s*(width+.143))
        hand = v(.111, .407, s*(width+.114)) if gilded else (
            v(.132, .494, s*(width+.174)) if carry else v(.082, .465, s*(width+.15)))
        upper = m.bone('UpperArm' if carry else 'Fist', spine, shoulder, s)
        fore = m.bone('Elbow' if carry else 'Forearm', upper, elbow, s)
        grip = m.bone('Sword' if carry else 'Grip', fore, hand, s)
        limbs[s] = thigh, shin, foot, upper, fore, grip
    if m.detail and gilded:
        from roster.highlands import golden_guardian
        golden_guardian(m, spine, head, limbs)
    elif m.detail:
        from roster.academy_sculpt import forged_suit
        forged_suit(m, spine, head, limbs, royal)
    else:
        guard_suit(m, spine, head, limbs, royal, gilded, metal, plate, trim, dark, width)

    if not gilded:
        fit_suit(m)


def guard_suit(m, spine, head, limbs, royal, gilded, metal, plate, trim, dark, width):

    def studs(joint, positions):
        for p in positions:
            if gilded:
                # Shallow brass rivets, leaving the budget for articulated plates.
                m.loft(joint, trim, [(p-.009*Y,.008,.008), (p+.009*Y,.008,.008)], 3, METAL)
            else:
                m.oval(joint, trim, p, (.013, .013, .013), 4, METAL)

    def shell(joint, center, rings, peak, n=12):
        # Tapered, raised lips with a shaped front, returning round the back.
        start = len(m.xyz)
        m.loft(joint, plate, [(center+y*Y, x, z, col) for y, x, z, col in rings], n, metal)
        for i in range(start, len(m.xyz)):
            a = tau*(i-start)/n
            p = m.xyz[i]
            p[1] += peak * max(0, cos(a))**4
            if gilded:
                p[0] += .009*max(0, cos(a))**4
            elif royal:
                p[0] += .017*max(0, cos(a))**10

    def escutcheon(joint, center, depth, width, length):
        # A curved shield-shaped plate. The raised edge follows the point down
        # the leg, while the sides roll back into the greave.
        border = [(0, .66), (.74, .44), (1, .19), (.91, -.29),
                  (.51, -.51), (0, -.87), (-.51, -.51), (-.91, -.29),
                  (-1, .19), (-.74, .44)]
        peak = m.point(joint, center+X*depth*1.14, plate, metal)
        for z, y in border:
            p = v(depth*(1-.5*z*z-.37*y*y), length*y, width*z)
            for d, colour in ((.87, plate), (.91, trim), (1., trim), (.985, dark)):
                q = p*d
                q[0] = p[0] + (.005 if d == .91 else -.025 if d == .985 else 0)
                m.point(joint, center+q, colour, metal)
        for j in range(len(border)):
            a, b = peak+1+4*j, peak+1+4*((j+1) % len(border))
            m.tris.append((peak, a, b))
            for i in range(3):
                m.tris.extend([(a+i, a+i+1, b+i), (a+i+1, b+i+1, b+i)])

    def leaf(joint, root, normal, w):
        # Fluted gold inlay following the arc of the plate.
        across = np.cross(normal, Y)
        m.vane(joint, root, root+w*Y, .066*w, normal, BRONZE, EDGE, METAL, .34)
        for s in SIDES:
            for i in range(2):
                start = root + (.12+.27*i)*w*Y
                end = start+w*(.38*s*across+.32*Y-.15*normal)
                m.vane(joint, start, end, .064*w, normal, GOLD, EDGE, METAL, .81)
                if w > .1:
                    m.vane(joint, end, end+w*(.07*Y-.16*s*across+.064*normal),
                           .026*w, normal, GOLD, EDGE, METAL, .8)

    m.loft(spine, dark, [(v(0, .391), .143, .181, dark, 0), (v(0, .51), .159, .187),
                         (v(0, .664), .155, .178), (v(0, .866), .168, .221)], 14, METAL)
    shell(spine, v(0, .683), [
        (-.027, .187, width*.83, dark), (-.015, .194, width*.86, trim),
        (.032, .202, width*.93, plate), (.133, .21, width*1.03, plate),
        (.22, .176, width*.96, plate), (.262, .142, width*.73, trim)],
        -.054 if royal else .047, 16)
    if gilded:
        # Faceted blue compass rose set directly into the convex breast.
        center = v(.225, .801)
        peak = m.point(spine, center+.024*X, '517af9', METAL)
        for i in range(16):
            a = tau*i/16
            r = (.079 if i%4 == 0 else .067) if i%2 == 0 else .029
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
        leaf(spine, v(.228, .662), X, .18)
    else:
        studs(spine, [v(.198*cos(t), .689+.047*max(0, cos(t))**4, .229*sin(t))
                      for t in (tau*i/18 for i in range(18))])
    if gilded:
        # Curved nested plackart behind the breastplate, above a gilded belt.
        shell(spine, v(0, .587), [(-.053,.183,.194,dark), (-.026,.196,.206,trim),
              (-.015,.194,.204,plate), (.096,.189,.20,plate), (.137,.189,.196,dark)], -.005, 16)
        shell(0, v(0, .559), [(-.024,.191,.209,trim), (-.013,.199,.219,plate),
              (.019,.197,.212,plate), (.027,.196,.21,trim)], -.006, 14)
        escutcheon(0, v(.091, .469), .123, .113, .167)
        leaf(0, v(.228, .404), X, .088)
    for i in range(0 if gilded else 2 if royal else 1):
        shell(spine, v(0, .594+.059*i), [
            (0, .178, .189, trim), (.012, .183, .192, plate),
            (.073, .164, .179, dark)], -.042 if royal else 0)
    shell(0, v(0, .419), [
        (0, .166, .221, trim), (.044, .181, .216, plate), (.136, .164, .186, plate),
        (.155, .165, .191, trim)], -.071 if royal else -.038)
    if not gilded:
        escutcheon(0, v(.102, .468), .11, .129, .147)
        if royal:
            leaf(0, v(.215, .394), X, .096)
        else:
            studs(0, [v(.188, .491, .076*s) for s in SIDES])
        shell(spine, v(0, .56), [
            (-.009, .173, .198, dark), (0, .183, .203, trim),
            (.026, .184, .204, plate), (.032, .177, .206, trim)], -.012, 16)
    if gilded:
        m.vane(spine, v(-.167, .905), v(-.199, .573), .085, -X, ROYAL, COBALT, TEAM, .72)
    else:
        m.vane(spine, v(-.138, .904), v(-.165, .573), .082, -X, ROYAL, COBALT, TEAM, .73)
    shell(spine, v(0, .927), [(0, .16, .164, trim), (.021, .162, .162, plate),
                              (.065, .116, .117, trim)], -.031)
    c = v(.031, 1.063)
    # Recessed slit under a projecting brow. The sword carrier also has a
    # vertical vent in its lower visor.
    shell(head, c, [(-.1, .092, .105, dark), (.008, .091, .105, '0d0e13'),
                    (.026, .112, .117, trim if royal or gilded else dark),
                    (.049, .106, .115, plate), (.086, .093, .1, plate),
                    (.116, .065, .069, plate), (.128, .027, .028, trim)], -.016 if royal else 0,
          18 if gilded else 12)
    if gilded:
        # The eye slit stops at the temples. The bronze hood curls round it.
        m.loft(head, ICE, [(c+v(.085,.003),.027,.073), (c+v(.085,.016),.029,.073,FROST)],
               10, LIGHT)
    else:
        # The eye recess extends to the rolled lip of the visor. Its bottom
        # forms the narrow black cross of the animated suit.
        m.loft(head, '090912', [(c+v(.072, -.097 if royal else -.008), .037, .033),
                                (c+v(.078, .003), .042, .061),
                                (c+v(.074, .015), .039, .077)], 10, CLOTH)
    for i in range(15):
        a = (i/14-.5)*(tau-(.46 if royal else .024))
        start = len(m.xyz)
        for y, r, col in ((-.103, .12, trim), (-.092, .118, plate),
                          (-.01, .109, plate), (0, .111, dark)):
            if not gilded:
                # Cheeks wrap forward beneath the eye slit. The skull
                # silhouette stays solid round the back of the helmet.
                if abs(a) < 2.38:
                    if y == 0:
                        y, r, col = .044, .111, plate
                    elif y == -.01:
                        y = .023
                if royal:
                    r += .023*max(0, -cos(a))**6
                    y -= .014*max(0, -cos(a))**4
            if gilded and abs(a) < 2.5 and y == 0:
                y, r, col = .044, .111, plate
            m.point(head, c+v(-r*cos(a), y, r*sin(a)), col, metal)
        if i:
            for j in range(start, start+3):
                m.tris.extend([(j-4, j, j+1), (j-4, j+1, j-3)])
    if not gilded:
        shell(head, c, [(.018, .117, .123, dark), (.025, .121, .128, trim),
                        (.032, .116, .121, plate)], -.016 if royal else 0, 16)
        if royal:
            for s in SIDES:
                m.tube(head, GOLD, c+v(.141,-.106,.031*s), c+v(.131,-.011,.029*s),
                       .006, n=5, finish=METAL)
    if royal:
        m.loft(head, GOLD, [(c+v(.121, .004), .009, .009), (c+v(.08, .099), .032, .012),
                            (c+v(.025, .134), .032, .012), (c+v(-.071, .108), .02, .009),
                            (c+v(-.108, .023), .012, .009)], 6, METAL, -X, Z)
    else:
        studs(spine, [v(.16*cos(t), .948-.031*max(0, cos(t))**4, .16*sin(t))
                      for t in (tau*i/14 for i in range(14))])

    for s in SIDES:
        side = s*Z
        thigh, shin, foot, upper, fore, grip = limbs[s]
        hip, knee, ankle, shoulder, elbow, hand = (m.joints[j][2] for j in limbs[s])
        if gilded:
            m.loft(thigh, plate, [(knee-.023*Y, .091, .088, dark),
                                  (knee+.028*Y,.106,.099,trim), (.58*knee+.42*hip, .114, .108),
                                  (hip, .121, .111)], 11, metal)
        else:
            m.loft(thigh, plate, [(knee-.029*Y, .082, .084, dark), (knee+.028*Y, .09, .09, dark),
                                  (knee+.042*Y, .099, .098, trim), (.58*knee+.42*hip, .108, .104),
                                  (hip, .128, .119)], 11, metal)
        for i in range(2):
            shell(thigh, hip+v(.029, -.066*i, .043*s), [
                (-.017, .117, .109, trim), (0, .119, .108, plate), (.082, .098, .087, plate)], -.016, 9)
        m.loft(shin, plate, [(ankle-.007*Y, .094, .082, trim), (ankle+.014*Y, .095, .081),
                             (.66*ankle+.34*knee, .067, .069), (.21*ankle+.79*knee, .091, .091),
                             (knee, .082, .088, dark)], 10, metal)
        shell(shin, knee+.018*X, [
            (-.042, .091, .107, trim), (-.018, .095, .115, plate), (.031, .095, .113, plate),
            (.053, .079, .104, trim)], -.029, 10)
        if gilded:
            shell(shin, ankle, [(0,.106,.09,trim),(.024,.107,.094,plate),
                  (.058,.098,.091,plate)], .009, 10)
            escutcheon(shin, knee+v(.046,-.003), .089, .112, .092)
            m.loft(shin, plate, [(knee+.105*X,.051,.068,dark),
                  (knee+.125*X,.046,.062,trim),(knee+.135*X,.039,.056),
                  (knee+.147*X,.017,.024)],8,metal,X,Y)
        else:
            escutcheon(shin, knee+v(.049,-.003), .099, .099, .095)
            m.vane(shin, ankle+v(.092,.012), knee+v(.111,-.048),
                   .045, X, plate, trim, metal, .66)
        if royal:
            leaf(shin, knee+v(.153, -.051), X, .078)
        else:
            studs(shin, [knee+v(.092, .014, .072*t) for t in SIDES])
        toe = v(.075, 0, .022*s) if gilded else v(.077, 0, .011*s)
        m.loft(foot, plate, [(ankle+toe-.079*Y, .164, .099, dark),
                            (ankle+toe-.059*Y, .164, .099, trim),
                            (ankle+toe-.022*Y, .153, .098),
                            (ankle+.56*toe+.008*Y, .131, .093),
                            (ankle+.036*Y, .079, .076)], 10, metal)
        if gilded:
            shell(foot, ankle+1.62*toe, [(-.074,.133,.107,trim),(-.058,.132,.107,plate),
                  (-.019,.115,.104,plate),(.007,.082,.084,trim),(.017,.039,.043,plate)], 0)
        for j in range(0 if gilded else 3 if royal else 2):
            p = ankle+(1.07+.5*j)*toe-.022*j*Y
            shell(foot, p, [(-.021, .085, .104, trim), (-.012, .084, .103, plate),
                            (.013, .067, .089, plate)], -.009, 8)
        carry = royal and s == 1
        m.tube(upper, dark, shoulder, elbow, .107, .087, 9, METAL)
        for i in range(2 if royal or gilded else 1):
            shell(upper, shoulder+v(0, -.113-i*.052, s*(.052+.023*i)), [
                (-.03, .124, .112, trim), (-.017, .128, .115, plate),
                (.064, .109, .101, plate)], .021, 10)
        if gilded:
            shell(upper, shoulder+.036*side, [(-.093,.165,.158,dark),(-.081,.178,.166,trim),
                  (-.045,.179,.165,plate),(.011,.172,.158,plate),(.074,.141,.129,plate),
                  (.106,.102,.091,plate),(.127,.048,.045,trim)], .011, 14)
            leaf(upper, shoulder+v(0,-.045,.199*s), side, .09)
            for i in range(3):
                p = shoulder+v(.172,-.056,.014*s+.038*s*i)
                m.vane(upper,p,p+v(-.012,.076-.009*i,.031*s),.011,X,BRONZE,EDGE,METAL,.77)
        else:
            shell(upper, shoulder+.036*side, [(-.078, .171, .148, trim), (-.057, .176, .152, plate),
                                              (.041, .154, .143, plate), (.097, .113, .115, plate),
                                              (.12, .055, .061, trim)], .022, 12)
        if royal:
            leaf(upper, shoulder+v(0, -.054, s*.193), side, .133)
            # A rolled crescent stands above the collar to catch descending blows.
            m.loft(upper, plate, [
                (shoulder+v(0,-.045,.025*s),.173,.095, trim),
                (shoulder+v(0,.039,.023*s),.154,.093),
                (shoulder+v(0,.122,.009*s),.126,.059),
                (shoulder+v(0,.174,0),.078,.024, trim),
                (shoulder+v(0,.189,0),.038,.017, trim)], 10, metal)
            leaf(upper, shoulder+v(.179,-.035,.037*s), X, .115)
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
        if not gilded:
            # Flared bracer against the elbow, narrow overlapping cuff at the hand.
            m.loft(fore, plate, [(elbow-.031*axis, .092,.096,dark),
                                 (elbow-.021*axis, .113,.116,trim),
                                 (elbow+.009*axis, .121,.123),
                                 (elbow+.045*axis, .123,.121,trim)], 12, metal, axis, Z)
            m.loft(fore, plate, [(hand-.092*axis,.082,.084,dark),
                                 (hand-.083*axis,.095,.089,trim),
                                 (hand-.046*axis,.102,.097,plate),
                                 (hand-.04*axis,.104,.099,trim)], 10, metal, axis, Z)
            if royal:
                leaf(fore, elbow+side*.111-.035*Y, side, .085)
        if gilded:
            # Rows of shallow rivets follow the forged lip of the vambrace.
            tangent = unit(np.cross(axis, Z))
            m.loft(fore, plate, [(elbow-.02*axis,.099,.098,dark),
                    (elbow-.006*axis,.118,.112,trim), (elbow+.016*axis,.116,.113),
                    (elbow+.046*axis,.111,.114,trim)], 12, metal, axis, Z)
            m.loft(fore, plate, [(hand-.092*axis,.091,.092,dark),
                 (hand-.078*axis,.103,.101,trim), (hand-.042*axis,.107,.099)], 11, metal, axis, Z)
            for offset, radius in ((.025,.112), (np.linalg.norm(hand-elbow)-.069,.093)):
                studs(fore, [elbow+axis*offset+radius*(tangent*cos(t)+Z*sin(t))
                             for t in (tau*i/8 for i in range(8))])
            studs(shin, [ankle+.033*Y+v(.087*cos(t), 0, .081*sin(t))
                         for t in (tau*i/8 for i in range(8))])
            studs(thigh, [hip+v(.029+.117*cos(t), -.067, .043*s+.108*sin(t))
                          for t in (tau*i/9 for i in range(9))])
        if gilded:
            m.loft(grip, plate, [(hand-.076*Y,.092,.063,dark), (hand-.038*Y,.104,.082),
                                 (hand,.103,.08,trim), (hand-.067*axis,.078,.073)], 10, metal)
            for i in range(4):
                q = hand+.045*(i-1.5)*unit(v(1,.34,-.16*s))
                m.loft(grip, plate, [(q+.068*side,.026,.024,trim),
                      (q+.076*side-.05*Y,.029,.026), (q+.052*side-.087*Y,.027,.023),
                      (q-.018*side-.09*Y,.024,.021,dark),(q-.047*side-.042*Y,.017,.017)],
                      5, metal, unit(-Y-side), X)
            m.loft(grip, plate, [(hand+v(.073,.021,-.039*s),.041,.033),
                  (hand+v(.115,-.027,-.039*s),.037,.033),
                  (hand+v(.061,-.078,.011*s),.033,.026,trim)],6,metal,-Y,X)
        else:
            # A gauntlet has a broad metacarpal plate above four separate,
            # curled fingers. The thumb overlaps the first two knuckles.
            knuckles = v(.033, -.074, 0)
            m.loft(grip, plate, [(hand+knuckles, .081,.068,dark),
                                 (hand+knuckles+.027*Y, .104,.084,trim),
                                 (hand, .092,.081),
                                 (hand-.063*axis, .077,.072,dark)], 9, metal)
            for i in range(4):
                q = hand+(.042*(i-1.5))*unit(v(1,.31,-.13*s))
                m.loft(grip, plate, [(q+.064*side+.01*Y,.025,.024,trim),
                                     (q+.08*side-.045*Y,.026,.026),
                                     (q+.049*side-.086*Y,.023,.023),
                                     (q-.016*side-.082*Y,.023,.02,dark),
                                     (q-.038*side-.033*Y,.018,.016,plate)], 5, metal,
                       unit(-Y-side), X)
            m.loft(grip, plate, [(hand+v(.066,.022,-.043*s), .036,.031),
                                 (hand+v(.103,-.026,-.036*s), .038,.03),
                                 (hand+v(.068,-.077,.018*s), .035,.025,dark),
                                 (hand+v(.021,-.08,.029*s), .024,.023)], 6, metal, -Y, X)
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


def fit_suit(m):
    # Shift the weight down onto longer legs. Apply the same mapping
    # to every pivot, retaining the fixed battle root at 0.39.
    def fit(p):
        x, y, z = p
        h = np.interp(y, [0,.08,.28,.46,.59,.85,.96,1.08,1.25],
                      [0,.091,.337,.54,.677,.932,1.014,1.122,1.274])
        taper = np.interp(y, [0,.3,.46,.626,.84,.95,1.03,1.25],
                          [1.01,1.1,1.02,.92,1.,.92,.817,.817])
        return v(x*taper-.202*max(0, h-.75), h, z*taper)
    m.xyz = [fit(p) for p in m.xyz]
    for i, (name, parent, pivot) in enumerate(m.joints[1:], 1):
        m.joints[i] = name, parent, fit(pivot)


def arcanist_head(m, spine, skin, hair, woman, size=1, bald=False):
    """Sculpt brow, nasal bridge, cheeks and chin on one continuous surface."""
    c = v(.035, 1.043+.045*(size-1))
    neck = c-v(.019, .089*size)
    head = m.bone('Skull', spine, neck)
    if m.detail:
        from roster.academy_detail import face
        face(m, head, c, skin, hair, woman, size, bald)
        return head, c
    m.loft(spine, skin, [(v(0, .878), .066*size, .072*size), (neck, .035*size, .039*size),
                         (c-.044*size*Y, .043*size, .043*size, skin, head)], 8, 10)
    # Profile radii run down the bridge, under the iris, across the cheek and around the temple.
    dark = '33466c' if woman else '2b2731' if bald else '503534'
    rows = [(-67, 55, 48, 30, 21, -19), (-57, 63, 54, 35, 36, -28),
            (-50, 59, 54, 36, 41, -38), (-42, 65, 53, 39, 43, -45),
            (-39, 65, 55, 41, 44, -49), (-31, 63, 54, 44, 46, -54),
            (-26, 79, 56, 46, 49, -55), (-18, 74, 58, 49, 51, -61),
            (-9, 67, 57, 49, 52, -64), (-1, 64, 51, 42, 51, -67),
            (8, 65, 61, 49, 52, -67), (30, 60, 55, 44, 51, -64),
            (52, 48, 42, 32, 43, -56), (66, 27, 21, 14, 27, -34)]
    start = len(m.xyz)
    for k, (h, nose, mid, cheek, w, back) in enumerate(rows):
        if woman:
            w *= .91 if h < -31 else .98
            if h < -23:
                nose -= 3
        section = [(nose, 0), (mid+(7 if k in (6, 7) else 3), .16), (mid, .46),
                   (cheek, .78), (0, 1), (.74*back, .73), (back, 0)]
        for j in range(-6, 6):
            x, z = section[abs(j)]
            r = w*z
            y = h+.125*x+max(0, -h-34)*z*z*.64
            tone = dark if k == 3 and abs(j) < 2 else skin
            idx = m.point(head, c+.001*size*v(x, y, r if j < 0 else -r), tone, 10)
            if (k == 9 and abs(j) in (1, 2, 3)) or (k == 5 and abs(j) < 2):
                m.colours[idx] *= .32
            elif k < 4 and m.name in ('sorcerer', 'mage', 'djinn'):
                m.colours[idx] *= (.58, .54, .61)
            elif k == 7 and abs(j) == 2:
                m.colours[idx] *= .65
            elif k == 4 and abs(j) < 2 and not bald:
                m.colours[idx] *= (1., .68, .68)
        if k:
            m.join(start+12*(k-1), 12)
    last = len(m.xyz)-12
    for i in range(1, 11):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])
    for s in SIDES:
        glow = woman or bald
        eye = c+size*v(.0565, .005, .023*s)
        m.vane(head, eye+size*v(.004, -.001, -.012*s), eye+size*v(-.006, .002, .013*s),
               size*.003, X, FROST if glow else SHADOW, SNOW if glow else LINEN, LIGHT if glow else CLOTH)
        m.vane(head, c+size*v(.064, .013, s*.008), c+size*v(.049, .021, .04*s),
               .005*size, X, dark, hair, FUR)
        m.oval(head, skin, c+size*v(0, -.009, .05*s), size*v(.011, .018, .008), 4, 10)
    if not bald:
        m.loft(head, hair, [(c+size*v(-.036, -.054), .028*size, .04*size),
                            (c+size*v(-.027, .013), .051*size, .06*size),
                            (c+size*v(-.009, .048), .073*size, .064*size),
                            (c+size*v(-.018, .074), .061*size, .051*size),
                            (c+size*v(-.021, .084), .026*size, .025*size)], 9, FUR)
    return head, c


def streamer(m, joint, points, radii, colours, finish=FUR, n=5):
    """A tapered sweep with an independent bend and colour at each station."""
    start = len(m.xyz)
    u = Z if abs(unit(points[1]-points[0])[2]) < .79 else X
    for i, p in enumerate(points):
        tangent = unit(points[min(i+1,len(points)-1)]-points[max(i-1,0)])
        u = unit(u-tangent*np.dot(u,tangent))
        w = np.cross(tangent,u)
        for j in range(n):
            angle = tau*j/n
            m.point(joint, p+radii[i]*(u*cos(angle)+.74*w*sin(angle)), colours[i], finish)
        if i:
            m.join(start+n*(i-1), n)
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start,start+i+1,start+i),(last,last+i,last+i+1)])


def circlet(m, bone, c, u, w, radius, thickness, n):
    # A continuous rolled gold fillet, smooth across each turn of the astrolabe.
    start = len(m.xyz)
    axis = unit(np.cross(u,w))
    for j in range(n):
        angle = tau*j/n
        d = u*cos(angle)+w*sin(angle)
        for h,col in enumerate((GOLD,EDGE,BRONZE,GOLD)):
            p = c+d*(radius+thickness*cos(h*tau/4))+axis*thickness*sin(h*tau/4)
            m.point(bone,p,col,13)
    for j in range(n):
        lo = start+4*j
        hi = start+4*((j+1)%n)
        for k in range(4):
            q = (k+1)%4
            m.tris.extend([(lo+k, hi+k, lo+q), (lo+q, hi+k, hi+q)])


def arcanist_hand(m, wrist, p, skin, forward, s, scale, hold=False):
    if m.detail:
        from roster.academy_detail import hand
        hand(m, wrist, p, skin, forward, s, scale, hold)
        return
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
        a = p+scale*(along*.021+across*i*.016)
        if scale > 1:
            # Curl knuckle, middle phalanx and fingertip into a half-open grasp.
            u = along*(.029-.003*i*i)+across*.004*i
            b = a+scale*(u+.004*Y)
            d = b+scale*(.7*u+.021*Y)
            e = d+scale*(.023*Y-.007*along-.002*i*across)
            streamer(m, wrist, [a,b,d,e], np.array([.011,.0095,.0085,.005])*scale, [skin]*4, 10, 4)
        else:
            b = a+scale*(along*(.052-.006*abs(i))+across*.007*i+Y*.018)
            m.tube(wrist, skin, a, b, .011*scale, .007*scale, 4, 10)
    m.tube(wrist, skin, p, p+scale*(.038*along+.047*s*across+.021*Y), .015*scale, .008*scale, 4, 10)


def caster(m, spine):
    if m.detail:
        from roster import academy_detail as carve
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
        if m.detail and not snow:
            carve.quilted_boot(m, ankle, foot, shin)
            continue
        m.loft(foot, skin if snow else BOOT, [(ankle+v(.045, -.058), .098, .04, trim),
                                               (ankle+v(.044, -.037), .097, .042),
                                               (ankle+v(.007, .004), .057, .039),
                                               (ankle+.121*Y, .042, .043, coat, shin)], 12 if m.detail else 6, 10 if snow else 7)
    if snow:
        # Keep a continuous S-curve from the hip through the ribs and shoulder line.
        m.loft(spine, coat, [(v(.008,.467),.094,.126,coat,0), (v(.009,.557),.103,.121,coat,0),
                            (v(.015,.634),.08,.089), (v(.006,.686),.073,.083),
                            (v(-.007,.736),.086,.1), (v(.014,.798),.115,.118),
                            (v(-.003,.857),.095,.133), (v(-.004,.898),.073,.115),
                            (v(.003,.916),.055,.052)], 22 if m.detail else 12)
        m.vane(spine, v(-.046,.906), v(-.122,.563), .048, -X, ROYAL, COBALT, TEAM, .72)
    else:
        breast(m, spine, coat, .147, .105, waist=.74)
    # The outer folds sweep back into a train. The front fold follows the leading foot.
    hem = m.bone('Mantle', 0, .542*Y)
    if m.detail:
        carve.skirt(m, hem, steps, coat, trim, snow, mage)
    else:
        rings = 24 if snow else 26
        start = len(m.xyz)
        for j in range(rings):
            theta = j*tau/rings
            front = cos(theta)
            trail = (1-front)**2*.25
            low = (.009 if snow else .048)+(.013 if snow else .06)*max(0, front)**4
            low += .012*(1+sin(theta*3+.4))+.012*(j%2)
            for i, t in enumerate((0, .025, .049, .28, .53, .78, 1)):
                a = theta+t*(1.025 if snow else .121) + .038*sin(6*t+theta*3)
                r = (1-.21*(j % 2)*(1-.68*t))*(1+.043*sin(3*a))
                w = .1+(.165 if snow else .168)*(1-t)**1.61
                x = .006+r*cos(a)*w*.92-trail*(1-t)**2*(.32 if snow else .177)
                if snow:
                    # The leading folds twist into the bodice with no horizontal seam.
                    x += .015*t*t
                    w += .016*sin(t*3.1)
                p = v(x, low+(.612-low)*t+(.034*t**3*cos(a+.8) if snow else 0), r*w*sin(a))
                dye = trim if i == 1 or (mage and j in (2, rings-2)) else 'f2f4ff' if snow and j % 2 == 0 else coat
                # One continuous apron's worth of fabric between the boots. A hard
                # change of left/right weight down its centre inverts the pleats.
                side = 1 if p[2] > 0 else -1
                weight = min(1., abs(p[2])/.139)*(1-t)**2*(1-trail)
                skinning = blend(hem, steps[side], .59*weight)
                if not snow:
                    p[0] += .029*(1-t)**2*max(front,0)
                    p[1] += .022*sin(4*theta+1.6*t)*(1-t)**2
                k = m.point(0 if i == 6 else skinning, p, dye, CLOTH)
                if j % 2 and dye == coat:
                    m.colours[k] *= .34
                elif not snow and i > 1:
                    m.colours[k] *= 1.12+.27*sin(4.*theta+7.*t)
        for j in range(rings):
            a, b = start+7*j, start+7*((j+1) % rings)
            for i in range(6):
                m.tris.extend([(a+i, a+i+1, b+i), (a+i+1, b+i+1, b+i)])
    head, c = arcanist_head(m, spine, skin, hair, snow)
    plume = m.bone('Plume', head, c-.045*X)
    if m.detail:
        carve.hair_locks(m, head, plume, c, hair, snow, mage)
        if snow:
            carve.frost_mantle(m, spine, head, c, queen)
            carve.snow_bodice(m, spine, queen)
        else:
            carve.fur(m, spine, mage)
            carve.regalia(m, spine, hem, mage)
            carve.drapery(m, spine, hem, coat, trim, mage)
    if snow:
        # Layer flyaway curls over the crown. Each lock returns in a slender hook.
        for i in (() if m.detail else range(-4, 5)):
            p = c+v(-.019, .067-.0021*i*i, i*.013)
            high = (i+4)/8
            reach = -.269-.063*cos(4.2*i)
            drop = -.39+.298*high if queen else -.25+.367*high
            curl = .04*sin(i*3.69)
            streamer(m, plume, [p, p+v(-.061, .016+.6*curl, .011*i), p+v(-.119, drop*.26+curl, .017*i),
                                p+v(reach*.66, drop*.52+.32*curl, .022*i),
                                p+v(reach*.81, drop*.81-.21*curl, .022*i),
                                p+v(reach, drop+.38*curl, .019*i),
                                p+v(reach-.056, drop-.058, .015*i),
                                p+v(reach-.037, drop-.091, .009*i)],
                     [.021, .028, .024, .022, .017, .011, .005, .001],
                     [SNOW, hair, PALE, hair, '8eabcd', PALE, SNOW, SNOW], n=4)
        # Diagonal ridges of frost follow the bias of the dress, crossing the hip.
        for s in SIDES:
            for i in range(4):
                p = v(.096-.034*i, .83+.012*i, .073*s)
                m.vane(spine, p, p+v(-.138, .093-.014*i, .136*s), .034, X,
                       '4972a7' if queen else PALE, FROST if queen else SNOW, 15, .37)
            for i in (() if m.detail else range(7)):
                t = i/6
                q = v(.096+.045*t, .68-.39*t, s*(.012+.036*t))
                m.vane(hem, q, v(-.184-.237*t, .496-.45*t, s*(.088+.08*t)), .024+.019*t,
                       v(.374, .11, s), '477eac' if queen else '93a8cb', SNOW, 15, .95+.26*sin(i))
            for i in range(4):
                p = v(.067-.008*i, .886-.011*i, .093*s)
                m.vane(spine, p, v(.109, .664-.035*i, -.049*s), .042,
                       X, '6f94bb', SNOW, 15, .91)
        if queen and not m.detail:
            for i in range(-5, 6):
                a = .468*i
                p = c+v(.069*cos(a), .041, .063*sin(a))
                m.spike(head, ICE if i%2 else FROST, p,
                        p+v(-.061-.024*abs(i), .149-.012*abs(i), .012*i), .014, 15, 5)
    else:
        for i in (() if m.detail else range(-5, 6)):
            a = tau*i/13
            p = c+v(-.037*cos(a), .066-.014*cos(i*4), .05*sin(a))
            m.vane(plume, p, p+v(-.058, -.14+.0026*i*i, .006*i), .029,
                   v(-cos(a), .33, sin(a)), hair, SILVER if mage else '553c2b', FUR, .37)
        # One draped fur mantle with an uneven lower edge and a V-shaped throat.
        start = len(m.xyz)
        m.loft(spine, '807c7f', [(.799*Y, .122, .192, '4e4541'), (.837*Y, .136, .214, '736968'),
                                 (.889*Y, .131, .201), (.931*Y, .112, .155, 'aca092'),
                                 (.953*Y, .085, .111)], 20, FUR, folds=.055)
        for j in range(start, len(m.xyz)):
            t = ((j-start)//20)/4
            a = tau*(j-start)/20
            p = m.xyz[j]
            p[1] -= .091*max(0, cos(a))**6+.021*sin(a)**4
            p[1] += .042*t+.02
            p[1] += .024*cos(9*a)*(1-t)**3
            p[0] += .012*cos(a)
            p[2] *= 1.05
            if (j-start) % 2:
                m.colours[j] *= .73
        for s in SIDES:
            m.vane(spine, v(.071, .926, .117*s), v(.123, .745, .04*s), .023,
                   X, 'b5aa9b', '6f6366', FUR, .21)
            for i in range(2 if mage else 3):
                a = .538+.521*i
                p = v(.11*cos(a),.911,.172*s*sin(a))
                m.vane(spine,p,p+v(.042*cos(a),-.121-.014*sin(3*i),.074*s*sin(a)),
                       .037,v(cos(a),0,s*sin(a)),'bdb4ae','4c443f',FUR,.55)
        m.loft(0, BELT, [(.545*Y, .122, .144, '473328'), (.557*Y, .126, .146, trim),
                         (.582*Y, .114, .14, '674638'), (.61*Y, .118, .136, trim),
                         (.619*Y, .115, .132, '533522')], 12, 7)
        for s in SIDES:
            m.vane(spine, v(.106, .928, .116*s), v(.152, .746), .045, X, trim, coat, bend=.3)
            m.vane(spine, v(.063,.96,.078*s), v(.118,.84,.147*s), .037,
                   unit(X+s*Z), 'b8a78d', '4f4447', FUR, .76)
        if mage:
            m.tube(head, GOLD, c+.031*Y, c+.044*Y, .074, n=10, finish=13)
            for s in SIDES:
                m.oval(spine, GOLD, v(.138, .833, .089*s), (.016, .034, .032), 4, 13)
                m.tube(0, GOLD, v(.122, .603, .017*s), v(.17, .392+.031*s, .026*s), .006, .004, 5, METAL)
            for i in (() if m.detail else range(-3, 4)):
                p = c+v(.063-.009*abs(i), -.041, i*.013)
                m.vane(head, p, p+v(.019, -.077+.012*abs(i), .004*i), .024, X, SILVER, STEEL, FUR)
            m.oval(0, GOLD, v(.128,.581), (.024,.042,.04), 6, 13)
            m.loft(hem, coat, [(v(.302,.105),.008,.011,trim), (v(.281,.147),.012,.059),
                               (v(.191,.347),.014,.045), (v(.124,.563),.01,.037)], 6)
            for i in (() if m.detail else range(4)):
                p = v((.167,.198,.238,.278)[i], .477-.094*i)
                for a in range(4):
                    d = Y*cos(a*tau/8)+Z*sin(a*tau/8)
                    j = m.point(hem,p+.035*d,GOLD,METAL)
                    m.point(hem,p-.035*d,GOLD,METAL)
                    m.point(hem,p+.007*np.cross(X,d),EDGE,METAL)
                    m.point(hem,p-.007*np.cross(X,d),EDGE,METAL)
                    m.tris.extend([(j,j+2,j+1),(j,j+1,j+3)])
        else:
            m.loft(0, BELT, [(v(.017, .412, .164), .084, .027, BRONZE),
                              (v(.013, .511, .172), .072, .029, '674126'),
                              (v(.01, .55, .142), .068, .024)], 5, 7)
            if not m.detail:
                m.sun(0, v(.018, .473, .195), Z, .043)
            for s in SIDES:
                m.tube(0, LINEN, v(.134, .603, s*.017), v(.184, .396+s*.023, s*.026), .008, .005, 5, 6)
                m.tube(0, trim, v(.184, .396+s*.023, s*.026), v(.195, .319+s*.023, s*.026), .008, .013, 6, 6)
                m.vane(spine, v(.079, .852, s*.118), v(.127, .61, -.071*s), .037, X, BELT, BRONZE, 7, .52)
                for i in (() if m.detail else range(3)):
                    p = v(-.091, .841, s*(.091+.052*i))
                    m.vane(spine, p, p+v(-.173, -.61+.042*i, .044*s), .076, Z, coat, '1f202c', bend=.86)
            for i in (() if m.detail else range(11)):
                theta = .67+i*.49
                n = v(cos(theta), .0, sin(theta))
                p = c+v(.058*cos(theta), .053+.009*sin(2*theta), .062*sin(theta))
                m.vane(plume, p, p+v(-.046, -.073+.031*sin(3*theta), .021*sin(theta)),
                       .018, n, '271922', '754e39', FUR, .67)
            for i in (() if m.detail else range(6)):
                d = v(.029-.008*i,.04+.003*i,.054*sin(i))
                m.vane(plume, c+d+.027*Y,c+d+v(.046,-.016*sin(i),-.022),.015,Y,
                       '43332e','85573b', FUR, .78)
    for s in SIDES:
        cast = s < 0
        rod = not cast and (queen or mage)
        hand = v(.321, .813, -.244) if cast else v(-.101, .615, .31) if queen else v(.067, .768, .403) if mage else v(-.115, .496, .308) if snow else v(.005, .468, .245)
        root = v(0, .864, .127*s if snow else .156*s)
        elbow = v(.127 if cast else -.053, .65 if not rod else .656, s*(.238 if rod else .206))
        upper = m.bone('Cast' if cast else 'Relic', spine, root, s)
        fore = m.bone('Forearm', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        if m.detail:
            carve.caster_arm(m, upper, fore, root, elbow, hand, skin, coat, trim,
                             snow, queen, mage, cast or rod)
        else:
            r = .042 if snow else .078
            m.loft(upper, skin if snow else coat, [(root-.047*(elbow-root), r, r), (root*.71+elbow*.29, r*1.14, r),
                         (elbow+.017*unit(elbow-root), r*.76, r*.76, skin if snow else coat, fore)],
                   7, 10 if snow else CLOTH, elbow-root, Z)
            axis = unit(hand-elbow)
            if snow:
                m.loft(fore, skin, [(elbow-.021*axis, .034, .032), (elbow+.062*axis, .036, .034),
                                    (hand, .021, .019, skin, wrist)], 7, 15 if queen else 10, axis, Z)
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
                                        (cuff-.027*fall, .068, .17, INK)], 8, CLOTH, fall, width, .13)
                else:
                    m.loft(fore, coat, [(elbow, .072, .077),
                                        (end-.119*axis, .088, .079),
                                        (end-.049*axis, .073, .082, trim),
                                        (end, .046, .044)], 10, CLOTH, axis, Z, .16)
                m.tube(fore, skin, elbow-.017*axis, hand, .043, .024, 6, 10, wrist)
        arcanist_hand(m, wrist, hand, skin, X if cast else Z if rod else -Y+.21*X, s, 1, rod)
        if cast:
            orb = hand+v(.056, .108)
            m.bone('Grip', wrist, orb, label='muzzle')
            if m.detail:
                carve.spell(m, wrist, orb, snow, mage)
                continue
            if mage:
                m.oval(wrist, 'f38c19', orb, (.061, .082, .061), 7, LIGHT)
                for i in range(-2, 3):
                    m.vane(wrist, orb+v(-.039, -.046, .022*i), orb+v(.036*sin(i+1), .161-.031*abs(i), .024*i),
                           .033, v(.7,.1,i+.4), 'ff5421', EDGE, LIGHT, .58)
            elif snow:
                m.loft(wrist, PALE, [(orb+.078*cos(a)*Y, .078*sin(a), .078*sin(a), col)
                                    for a,col in zip((2.96,2.38,1.9,1.35,.76,.21),
                                                     ('5275b0',FROST,SNOW,'738ed8',FROST,SNOW))], 10, 15)
                for i in range(4):
                    d = v(cos(i*tau/4), -.26, sin(i*tau/4))
                    m.vane(wrist, orb+.069*d-.024*Y, orb+.082*np.cross(Y,d)+.039*Y,
                           .012, d, ICE, SNOW, LIGHT, 1.53)
            else:
                m.oval(wrist, '5372ce', orb, (.052,.061,.052), 6, 15)
                m.sun(wrist, orb+.032*unit(X+Z), unit(X+Z), .071, True, 6)
                for j in range(4):
                    p = orb+v(-.018,.012,.021*(j-2))
                    m.vane(wrist,p,p+v(-.035+.023*j,.11-.02*j,.021),.012,Z,ICE,FROST,LIGHT,.6)
                m.tube(wrist, ICE, orb-.063*Y, orb+.06*Y, .012, n=6, finish=LIGHT)
        elif rod:
            p = hand+v(-.093,.261) if queen else hand+.332*Y
            base = hand+v(.219,-.608) if queen else hand-.746*Y
            if m.detail:
                carve.staff(m, wrist, base, p, queen)
                continue
            m.tube(wrist, ICE if queen else WOOD, base, p, .015, .012, 7, 15 if queen else 6)
            m.tube(wrist, trim, p-.092*Y, p+.038*Y, .023, .034, 7, METAL)
            if queen:
                m.loft(wrist, ICE, [(p, .024, .015), (p+v(-.054, .061), .053, .022),
                                    (p+v(-.087, .122), .084, .023), (p+v(-.06,.204), .064,.018),
                                    (p+v(-.017,.279),.036,.01), (p+v(.102, .36), .003, .005, SNOW)],
                       6, 15)
                for i in range(3):
                    m.spike(wrist, FROST, p+v(-.036,.053+.052*i), p+v(.045,.126+.063*i), .019, 15)
            else:
                centre = p+.111*Y
                circlet(m, wrist, centre, Y, unit(X-Z), .089, .009, 13)
                circlet(m, wrist, centre, unit(Y+.6*Z), X, .069, .006, 9)
                m.oval(wrist, EDGE, centre, (.032, .046, .032), 6, LIGHT)


def vortex(m, skin, royal):
    """Tapering spiral wisps follow a bowed axis and gather into the waist."""
    base, mid, light = ('131844', '233d98', '688ce7') if royal else ('2d3340', '525968', 'abb5cc')
    tail = m.bone('Train', 0, v(0, .51))
    tip = m.bone('Tail', tail, v(-.117, .26))

    def path(u):
        sweep = sin(tau*u*1.34+.42)*(1-u)**1.15
        return v(-.19*(1-u)-.127*sweep if royal else -.153*(1-u)-.128*sweep,
                 .011+.568*u, .086*sin(u*tau*1.52)*(1-u))

    def follow(u):
        return blend(tip, tail, min(1., u*1.85)) if u < .73 else blend(tail, 0, (u-.73)/.27)

    def radius(u):
        return .004+.13*sin(u*2.16)**1.44+.032*u

    if m.detail:
        from roster.academy_detail import cloud
        cloud(m, skin, royal, path, radius, follow)
        return
    count = 13
    rings = 22
    start = len(m.xyz)
    for k in range(rings):
        t = k/(rings-1)
        p = path(t)
        for i in range(count):
            angle = tau*i/count+2.68*t
            r = radius(t)*(1+.106*sin(angle*3+9*t)+.06*cos(2*angle-13*t))
            m.point(follow(t), p+r*v(cos(angle), .165*sin(3*angle), -sin(angle)),
                    skin if k > 18 else mid if i % 3 else base, 18)
        if k:
            m.join(start+count*(k-1), count)
    for i in range(1, count-1):
        m.tris.append((start, start+i+1, start+i))
        end = start+count*(rings-1)
        m.tris.append((end, end+i, end+i+1))
    # Each wisp has its own dark underside and silver or cornflower crest.
    for j in range(8 if royal else 11):
        start = len(m.xyz)
        for i in range(13):
            t = i/12
            u = .41*t+.055*j+.012
            angle = j*1.86+6.78*t+.32*sin(t*7+j)
            outward = v(cos(angle), 0, -sin(angle))
            p = path(u)+radius(u)*(.946+.131*sin(t*5+j))*outward
            p += v(-.043, .048*sin(9*t+j), .054*sin(j))*(1-t)**2*min(1., .24*j)
            width = (.012+.032*sin(t*3))*(.57+u)*(.04+.96*sin(t*3.14))
            for z, height, paint in ((-1, .0, base), (0, 1, light if j%3 == 2 else mid),
                                     (1, .0, mid), (0, -.54, base)):
                m.point(follow(u), p+width*(z*Y+height*outward), paint, 18)
            if i:
                m.join(start+4*(i-1), 4)


def spirit(m, spine):
    if m.detail:
        from roster import academy_detail as carve
    royal = m.name == 'djinn-sultan'
    skin, shadow, trim = ('425ba3', '233264', GOLD) if royal else ('737783', '454e60', '836544')
    radius = .169 if royal else .212
    anatomical = 10
    if m.detail:
        carve.torso(m, spine, skin, royal)
    else:
        # The sternum and abdomen share a continuous skin. Ease each rib into the
        # flank so light rolls down the torso instead of outlining separate pieces.
        start = len(m.xyz)
        m.loft(spine, skin, [(.415*Y, .112, .128, shadow, 0),
                             (.504*Y, .122, .138, skin, 0),
                             (.562*Y, .11 if royal else .136, radius*.69),
                             (.595*Y, .111 if royal else .142, radius*.70),
                             (.633*Y, .109 if royal else .144, radius*.72),
                             (v(.011, .671), .107 if royal else .141, radius*.77),
                             (v(.012, .707), .113 if royal else .15, radius*.84),
                             (v(.016, .745), .121 if royal else .156, radius*.94),
                             (v(.022, .791), .137 if royal else .171, radius),
                             (v(.021, .835), .135 if royal else .165, radius*1.06),
                             (.882*Y, .119 if royal else .144, radius*1.04),
                             (.918*Y, .097, radius*.78), (.953*Y, .079, radius*.47),
                             (.986*Y, .065, .069)], 24, anatomical)
        for j in range(start, len(m.xyz)):
            p = m.xyz[j]
            if p[0] > .06:
                z = abs(p[2])
                row = (j-start)//24
                if 2 <= row <= 6:
                    ridge = sin(29*z)**2
                    p[0] += (.005 if royal else .017)*ridge*(.2 if row%2==0 else 1)
                    m.colours[j] *= 1-.17*(1-ridge)
                if row in (8,9) and not royal:
                    ridge = sin(14*z)**2
                    p[0] += .029*ridge
                    p[1] -= .022*ridge
                    m.colours[j] *= .84+.19*ridge
                if row in (2,4,7):
                    m.colours[j] *= .8
    vortex(m, skin, royal)
    if not royal:
        for s in SIDES:
            # Oblique muscle crests and curved trails of smoke peeling off the shoulders.
            for j in range(3):
                root = v(.132,.621+.052*j,s*(.053+.008*j))
                m.vane(spine, root, root+v(-.103,.086,s*.089), .025,
                       v(.62,0,s), shadow, skin, 10, .45)
            for k in range(3):
                p = v(-.039,.845-.093*k,s*(.18-.032*k))
                points = [p+v(-(.215+.026*k)*t, (.061+.018*k)*sin(5.4*t+k*.47)-.033*t, .048*s*sin(4*t))
                          for t in np.linspace(0,1,9)]
                streamer(m, spine, points, np.linspace(.016,.0008,9), [skin]*6+[STEEL]*3, CLOTH,4)
    m.vane(spine, v(-.1, .889), v(-.165, .673), .061, -X, ROYAL, COBALT, TEAM, .7)
    for s in SIDES:
        # Chest, rib cage, deltoids and latissimus taper down towards the smoke.
        pad = v(.101, .8, s*radius*.455)
        if royal and m.detail:
            m.loft(spine, 'b8813e',
                   [(pad-.069*Y, .029, .028, BRONZE),
                    (pad-.056*Y, .061, .055, BRONZE),
                    (pad-.047*Y, .079, .067, GOLD),
                    (pad-.028*Y, .093, .079),
                    (pad-.006*Y, .098, .083),
                    (pad+.016*Y, .089, .08),
                    (pad+.034*Y, .079, .077, GOLD),
                    (pad+.046*Y, .068, .069, EDGE),
                    (pad+.053*Y, .042, .046, GOLD)], 34, 13, smooth=4)
        elif royal:
            m.loft(spine, 'a56e2d',
                   [(pad-.068*Y, .048, .052, BRONZE),
                    (pad-.047*Y, .074, radius*.47, GOLD),
                    (pad-.012*Y, .088, radius*.53), (pad+.024*Y, .081, radius*.48),
                    (pad+.055*Y, .062, radius*.39, GOLD),
                    (pad+.069*Y, .037, .055, EDGE)], 12, 13)
        m.loft(spine, skin, [(v(-.049, .633, s*.081), .041, .03),
                             (v(-.055, .777, s*radius*.69), .072, .077),
                             (v(-.059, .877, s*radius*.65), .069, .078),
                             (v(-.01, .954, s*.063), .055, .045)], 24 if m.detail else 9, anatomical,
               smooth=4 if m.detail else 1)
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
        if m.detail:
            carve.sultan(m, spine, head, hair, c)
    if royal and not m.detail:
        for i in range(-5, 6):
            p = c+v(-.025, .064-.007*abs(i), .012*i)
            ripple = sin(i*2.7)
            streamer(m, hair, [p, p+v(-.114, -.025+.029*ripple, .009*i), p+v(-.219, -.083+.014*i, .016*i),
                               p+v(-.31,-.128+.069*ripple+.02*i,.028*i), p+v(-.414+.002*i*i,-.192+.027*i,.032*i),
                               p+v(-.422+.022*ripple,-.241+.033*i,.022*i),
                               p+v(-.366+.039*ripple,-.274+.039*i,.018*i)],
                     [.029, .041, .043, .033, .018, .011, .003],
                     ['272234', '332b42', '1d1930', '2b2343', '171429', '2b2343', '686080'], n=4)
        m.tube(head, GOLD, c+.031*Y, c+.045*Y, .092, .089, n=14, finish=13)
        m.oval(head, EDGE, c+v(.093, .032), (.014, .033, .029), 6, METAL)
        for i, rad in enumerate((.164, .205, .119, .061)):
            circlet(m, head, c+(.101+i*.033)*Y, X, unit(Z+.116*Y*(-1)**i), rad*.85, .005, 17)
        for s in SIDES:
            circlet(m, head, c+v(-.002, -.055, s*.076), X, Y, .026, .005, 8)
            m.vane(head, c+v(.004, -.075, s*.076), c+v(.006, -.128, s*.082),
                   .013, Z, GOLD, EDGE, METAL)
    for s in SIDES:
        hand = v(.146, .525-.013*s, s*.401) if royal else v(.086, .502+.014*s, s*.417)
        elbow = v(.011, .678, s*(.298 if royal else .324))
        shoulder = v(0, .859, s*radius)
        upper = m.bone('UpperArm', spine, shoulder, s)
        fore = m.bone('Elbow', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        if m.detail:
            axis, band, r = carve.bound_arm(m, upper, fore, shoulder, elbow, hand, skin, royal)
            carve.cuff(m, upper, fore, shoulder, elbow, s, royal, axis, band, r)
        else:
            d = unit(elbow-shoulder)
            r = .058 if royal else .084
            m.loft(upper, skin, [(shoulder-.94*r*d, r*.45, r*.56), (shoulder-.62*r*d,r,1.08*r),
                                 (shoulder, r*1.22, r*1.26), (shoulder+.79*r*d, r*.93, r*.87),
                                 (shoulder*.43+elbow*.57+.011*X, r*1.07, r*.91),
                                 (shoulder*.21+elbow*.79+.005*X, r*.93, r*.78),
                                 (elbow, r*.66, r*.69, skin, fore)], 10, anatomical, d, X)
            axis = unit(hand-elbow)
            band = hand-.068*axis
            m.loft(fore, skin, [(elbow-.041*axis, r*.47, r*.48), (elbow, .75*r, .72*r),
                                (elbow+.068*axis, r, .98*r), (band, .83*r, .77*r),
                                (hand, .57*r, .52*r, skin, wrist)], 10, anatomical, axis, Z)
            m.loft(fore, trim, [(band-.046*axis, r*1.09, r*1.07, BRONZE),
                                (band-.033*axis, r*1.12, r*1.11, trim),
                                (band-.021*axis, r*.99, r, EDGE if royal else IRON),
                                (band+.027*axis, r*.84, r*.83),
                                (band+.048*axis, r*.92, r*.92, EDGE if royal else BRONZE)],
                   11, 13 if royal else METAL, axis, Z)
        arcanist_hand(m, wrist, hand, skin, v(.93, -.28, -.39*s), s, 1.46 if royal else 1.82)
        if royal:
            if not m.detail:
                m.tube(upper, GOLD, shoulder+.078*d, shoulder+.102*d, .071, .069, n=10, finish=13)
            for i in SIDES:
                arc(m, wrist, hand+.042*X, hand+v(.155, .096+.076*i, .073*s), .045*Z, .006)
        elif not m.detail:
            chain(m, fore, band-.079*Y, band+v(-.081, -.296), 5)


def monumental_face(m, spine, c, naga):
    # Shared chisel planes. The Naga has a tapered pearl jaw, the giant's
    # cheekbones, brow and squared chin are sculpted from the same metal.
    head = m.bone('Skull', spine, c-v(.018, .087))
    if m.detail:
        from roster.monuments import face
        face(m, spine, head, c, naga)
        return head
    skin, shadow, highlight = ('e0d6ce', '97888d', 'fff3eb') if naga else ('c5b7a8', '796d65', 'ebdece')
    finish = 10 if naga else METAL
    k = .95 if naga else 1.08
    m.loft(spine, skin, [(v(0, .894), .071*k, .089*k), (c-.077*Y, .043*k, .042*k),
                         (c-.034*Y, .042*k, .043*k, shadow, head)], 9, finish)
    start = len(m.xyz)
    for i, (height, chin, rear, w) in enumerate((
            (-.079, .053, -.016, .018 if naga else .032), (-.067, .069, -.022, .037 if naga else .047),
            (-.048, .068, -.043, .048), (-.031, .067, -.053, .055), (-.014, .062, -.061, .057),
            (-.003, .056, -.066, .056), (.011, .064, -.071, .059), (.041, .054, -.062, .055),
            (.067, .036, -.045, .034), (.075, .011, -.029, .016))):
        for j in range(12):
            a = tau*j/12
            x = chin*cos(a) if cos(a) > 0 else -rear*cos(a)
            if j in (1, 11):
                x += (.0, .002, .004, .005, .006, -.003, .007, .005, 0, 0)[i]
            if j == 0 and i in (0, 1, 3):
                x += .004
            y = height+(.018*sin(a)**2 if i < 2 else 0)
            tone = shadow if i in (5, 0) else highlight if i == 4 and j in (1, 11) else skin
            m.point(head, c+k*v(x, y, -w*sin(a)), tone, finish)
        if i:
            m.join(start+12*(i-1), 12)
    for i in range(1, 11):
        m.tris.extend([(start, start+i+1, start+i), (start+108, start+108+i, start+109+i)])
    m.loft(head, skin, [(c+k*v(.069, -.032), .011*k, .012*k, shadow),
                        (c+k*v(.074, -.025), .013*k, .011*k, highlight),
                        (c+k*v(.058, .009), .007*k, .006*k)], 5, finish)
    m.vane(head, c+k*v(.074, -.043, -.017), c+k*v(.074, -.043, .017), .003*k,
           X, '784748' if naga else DARK, shadow, finish)
    for s in SIDES:
        ear = c+k*v(-.014, -.013, .055*s)
        m.oval(head, skin, ear, k*v(.012, .023, .008), 5, finish)
        eye = c+k*v(.052, -.004, .023*s)
        m.oval(head, INK, eye, k*v(.005, .0045, .012), 4, finish)
        m.oval(head, EDGE if naga else '98816d', eye+.005*X, k*v(.003, .003, .004), 4, LIGHT if naga else CLOTH)
        m.vane(head, c+k*v(.062, .005, s*.008), c+k*v(.045, .016, s*.042), .004*k, X, INK if naga else shadow, shadow)
        m.vane(head, c+k*v(.067, -.026, s*.012), c+k*v(.045, -.017, s*.044),
               .005*k, X, skin, highlight, finish)
    return head


def royal_coil(m):
    # Parallel-transport the cross section over the lifted S-curve so the
    # armoured hide remains continuous from the belt to the uncoiling tip.
    path = [(v(0, .594), .092), (v(-.029, .536), .118), (v(-.059, .469), .128),
            (v(-.057, .408), .127), (v(-.012, .35), .119), (v(.074, .303), .112),
            (v(.138, .249, .012), .108)]
    for i in range(29):
        a = .24*i+.23
        r = .116-.0014*i
        # Widen the outer turn so the tail passes in front of the neck.
        extra = .215*min(1, max(0, (i-17)/8))
        path.append((v((.305+extra)*cos(a)-.115, r+.065*max(0, 1-.2*i),
                       (.266+extra)*sin(a)), r))
    path.extend([(v(.109, .063, .438), .062), (v(-.002, .055, .442), .054),
                 (v(-.119, .042, .421), .041), (v(-.201, .034, .382), .033),
                 (v(-.285, .027, .352), .026), (v(-.341, .022, .353), .021),
                 (v(-.386, .017, .385), .016), (v(-.421, .015, .437), .012),
                 (v(-.432, .022, .496), .007), (v(-.401, .047, .549), .002)])
    tail = m.bone('Tail', 0, path[5][0])
    sweep = m.bone('Train', tail, path[27][0])
    if m.detail:
        from roster.monuments import coil
        return coil(m, path, tail, sweep)
    u = Z
    n = 15
    first = len(m.xyz)
    for i, (p, r) in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)][0]-path[max(i-1, 0)][0])
        u = unit(u-axis*np.dot(axis, u))
        w = np.cross(axis, u)
        joint = blend(0, tail, max(0, min(1, (i-3)/6))) if i < 24 else blend(tail, sweep, min(1, (i-24)/6))
        for j in range(n+1):
            angle = tau*j/n
            d = u*cos(angle)+w*sin(angle)
            paint = '485064' if d[1] < -.25 else '73819a' if d[1] < .6 else 'a2adc4'
            q = p+r*d
            q[1] = max(0, q[1]-.0015)
            idx = m.point(joint, q, paint, 16)
            m.finish[idx] = (16, j/n, i/(len(path)-1))
            if i and j:
                k = idx-n-2
                m.tris.extend([(k, k+1, idx-1), (k+1, idx, idx-1)])
    last = len(m.xyz)-n-1
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])


def crescent(m, wrist, hand, s, lower):
    axis = unit(v(.12, -1 if lower else 1, s*.42))
    edge = unit(v(.66, -.05, -.74*s)-axis*np.dot(axis, v(.66, -.05, -.74*s)))
    guard = hand+axis*.072
    m.tube(wrist, BELT, hand-.075*axis, guard, .013, n=6, finish=7)
    m.oval(wrist, GOLD, hand-.082*axis, (.02, .024, .021), 5, METAL)
    m.loft(wrist, GOLD, [(guard+t*edge+axis*(abs(t)*.32), r, .014)
                         for t, r in [(-.063, .008), (0, .029), (.063, .008)]], 6, 13, edge, axis)
    length = .428 if lower else .452
    m.loft(wrist, SILVER, [(guard+t*length*axis+t*t*.129*edge, r, .006, col)
                           for t, r, col in [(0, .019, IRON), (.2, .021, SILVER), (.42, .022, PALE),
                                           (.67, .019, SILVER), (.87, .013, PALE), (1, .001, SNOW)]],
           4, METAL, axis, edge)
    m.oval(wrist, BRONZE, guard, (.034, .016, .029), 4, 13)
    m.oval(wrist, EDGE, guard+.024*X, (.013, .016, .016), 4, METAL)


def serpent(m, spine):
    queen = m.name == 'naga-queen'
    royal_coil(m)
    cobalt = '244897'
    skin = 'ded4cd'
    if m.detail:
        from roster.monuments import naga_cuirass
        naga_cuirass(m, spine, queen)
    else:
        serpent_mail(m, spine, queen, cobalt)
    c = v(.037, 1.043)
    head = monumental_face(m, spine, c, True)
    hair = m.bone('Plume', head, c+v(-.055, .052))
    if m.detail:
        from roster.monuments import naga_hair
        naga_hair(m, head, hair, c, queen)
    else:
        serpent_hair(m, head, hair, c, queen, cobalt)
    serpent_arms(m, spine, queen, skin)


def serpent_mail(m, spine, queen, cobalt):
    # Shape the mail over the ribs in one surface so highlights run continuously
    # across the bust and sternum. Give the cuirass an arched lower rim.
    start = len(m.xyz)
    m.loft(spine, STEEL, [(v(-.026, .485), .121, .127, STEEL, 0), (.59*Y, .099, .109),
                          (.692*Y, .078, .087), (.746*Y, .083, .102), (.787*Y, .092, .124),
                          (.828*Y, .101, .132), (.867*Y, .101, .138),
                          (.896*Y, .09, .125), (.931*Y, .067, .071)], 16, 16)
    for i, p in enumerate(m.xyz[start:]):
        if p[0] > 0:
            row, j = divmod(i, 16)
            p[0] += (.0, .0, .0, .0, .022, .049, .026, .012, 0)[row] * (
                .44 if j == 0 else 1 if j in (1, 15) else .58 if j in (2, 14) else 0)
    m.vane(spine, v(-.076, .923), v(-.094, .591), .044, -X, ROYAL, COBALT, TEAM, .21)
    for i in range(3):
        y = .538+i*.047
        start = len(m.xyz)
        m.loft(spine, '838a96', [(y*Y, .129-.014*i, .145-.015*i, GOLD),
                                 ((y+.009)*Y, .128-.014*i, .145-.015*i),
                                 ((y+.063)*Y, .102-.012*i, .122-.012*i)], 16, 13)
        for j, p in enumerate(m.xyz[start:]):
            p[1] -= .071*max(0, cos(tau*j/16))**3
    for s in SIDES:
        for i in range(4):
            p = v(.105, .608+i*.046)
            m.vane(spine, p, p+v(-.063, .069, .1*s), .008, X, EDGE, BRONZE, METAL, .12)
        for i in range(2):
            p = v(.121, .881-i*.284)
            m.vane(spine, p, p+v(-.132, .047, .124*s), .012, X, GOLD, BRONZE, METAL, .83)
    for y in (.531, .857):
        p = v(.127, y)
        m.vane(spine, p-.049*Y, p+.052*Y, .033, X, BRONZE, EDGE, 13, .32)
        m.vane(spine, p-.033*Y+.02*X, p+.033*Y+.02*X, .02, X,
               cobalt if queen else IRON, ICE if queen else SILVER, 15 if queen else METAL)


def serpent_hair(m, head, hair, c, queen, cobalt):
    m.loft(head, INK, [(c+v(-.051, -.028), .041, .063), (c+v(-.022, .035), .079, .072),
                       (c+v(-.014, .072), .07, .057), (c+v(-.016, .091), .028, .028)], 10, FUR)
    m.oval(hair, '281e22', c+v(-.124, .041), (.062, .082, .07), 10, FUR)
    m.tube(hair, BRONZE, c+v(-.073, .045), c+v(-.105, .042), .054, .061, 9, 13)
    for i in range(8):
        d = v(0, .058*cos(tau*i/8), .059*sin(tau*i/8))
        m.oval(hair, GOLD, c+v(-.088, .041)+d, (.012, .015, .015), 4, 13)
    for i in range(-4, 5):
        locks = []
        for j in range(8):
            t = 1-j/7
            w = .033*sin(2.6*j+1.6*i)
            q = v(-.092-.205*t+w, .042-t*(.45-.026*abs(i)+.046*sin(i)), i*(.01+.013*t)+w*.4)
            r = .039*(1-.83*t**6)
            locks.append((c+q, r, r*.8, '403138' if (i+j)%3 == 0 else '211a21'))
        m.loft(hair, INK, locks, 4, FUR)
    for s in SIDES:
        m.vane(head, c+v(.045, .054), c+v(-.032, -.032, s*.081), .031, s*Z, INK, '322631', FUR, .72)
        m.vane(head, c+v(.014, -.023, s*.057), c+v(.014, -.087, s*.067), .013, s*Z, GOLD, EDGE, METAL)
    if queen:
        m.tube(head, GOLD, c+.034*Y, c+.054*Y, .081, .087, 12, 13)
        for i in range(9):
            normal = v(cos(tau*i/9), 0, sin(tau*i/9))
            p = c+.08*normal+.04*Y
            m.vane(head, p-.024*Y, p+.017*normal+(.094+.025*normal[0])*Y, .024, normal, BRONZE, EDGE, 13, .44)
        m.vane(head, c+v(.103, .024), c+v(.127, .12), .028, X, cobalt, ICE, 15)


def serpent_arms(m, spine, queen, skin):
    # Both ranks have four arms. The lower hands open on the initiate,
    # while the queen bears a second, reversed pair of curved swords.
    for s in SIDES:
        for i in range(2):
            shoulder = v(0, .87-i*.091, s*(.133-i*.031))
            elbow = v(.016, .736-i*.088, s*(.264-i*.052))
            hand = v(.144-i*.031, .808-i*.281, s*(.387-i*.056))
            label = 'low' if i else 'high'
            upper = m.bone('UpperArm', spine, shoulder, s, label)
            fore = m.bone('Elbow', upper, elbow, s, label)
            wrist = m.bone('Sword' if queen or not i else 'Grip', fore, hand, s, label)
            if m.detail:
                from roster.monuments import naga_arm
                naga_arm(m, upper, fore, wrist, shoulder, elbow, hand, queen, s, i)
                continue
            axis = unit(hand-elbow)
            m.loft(upper, skin, [(shoulder-.019*unit(elbow-shoulder), .049, .052), (.56*shoulder+.44*elbow, .043, .039),
                               (elbow+.016*unit(elbow-shoulder), .032, .034, skin, fore)], 7, 10, unit(elbow-shoulder), X)
            m.loft(fore, skin, [(elbow-.025*axis, .025, .025), (elbow, .033, .035),
                               (elbow+.047*axis, .038, .036), (hand, .021, .022, skin, wrist)], 7, 10, axis, X)
            m.loft(fore, SILVER, [(elbow+.042*axis, .044, .044, GOLD), (elbow+.059*axis, .043, .042),
                                (hand-.051*axis, .029, .03), (hand-.033*axis, .03, .03, GOLD)], 8, 13, axis, X)
            m.oval(wrist, skin, hand, (.028, .039, .026), 6, 10)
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
                    m.tube(wrist, skin, p, p+.07*axis-.009*Y+.01*(j-1.5)*X, .008, .005, 4, 10)
            if not i:
                for j in range(3):
                    p = shoulder+v(0, .029-.032*j, .027*j*s)
                    m.loft(upper, '9c9fa7', [(p-.009*Y, .078, .071, GOLD), (p, .08, .072),
                                           (p+.039*Y, .061, .05), (p+.055*Y, .024, .023)], 8, 13)
                    m.vane(upper, p+v(.025, .046, .022*s), p+v(-.042, -.045, .119*s),
                           .028, s*Z, IRON, GOLD, 13, .56)


def sentinel_leg(m, s, titan, bronze):
    hip = v(0, .572, s*.071)
    knee = v(.049-.043*s, .327, .116*s)
    ankle = v(-.018-.089*s, .066, s*.164)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if m.detail:
        from roster.monuments import giant_leg
        return giant_leg(m, thigh, shin, foot, hip, knee, ankle, s, titan)
    # From the ankle through the Achilles tendon, calf, kneecap and quadriceps.
    # A shared ring across the knee prevents a seam even at maximum flexion.
    joint = blend(thigh, shin, .55)
    m.loft(shin, bronze, [(ankle, .043, .037),
                         (.74*ankle+.26*knee-.009*X, .047, .041),
                         (.55*ankle+.45*knee-.02*X, .06, .053),
                         (.34*ankle+.66*knee-.023*X, .074, .059),
                         (.17*ankle+.83*knee-.015*X, .062, .05),
                         (knee-.031*Y, .055, .052),
                         (knee+.003*X, .062, .056, bronze, joint),
                         (knee+.032*Y, .063, .056, bronze, thigh),
                         (.7*knee+.3*hip+.009*X, .077, .065, bronze, thigh),
                         (.53*knee+.47*hip+.015*X, .09, .071, bronze, thigh),
                         (.3*knee+.7*hip, .097, .082, bronze, thigh),
                         (hip, .086, .073, bronze, thigh)], 10, METAL)
    if not titan:
        m.loft(joint, bronze, [(knee+v(.045, -.035), .014, .02), (knee+.05*X, .021, .034),
                               (knee+v(.041, .037), .019, .042)], 8, METAL)
    axis = unit(knee-ankle)
    toe = v(.052, 0, .015*s)
    m.loft(foot, '584032', [(ankle+toe-.066*Y, .113, .056, SHADOW),
                           (ankle+toe-.05*Y, .111, .057, GOLD if titan else BOOT),
                           (ankle+toe-.031*Y, .102, .053, SILVER if titan else bronze),
                           (ankle+.24*toe+.022*Y, .047, .041)], 10, METAL)
    if titan:
        start = len(m.xyz)
        m.loft(shin, '99979d', [(ankle, .067, .059, GOLD), (ankle+.021*Y, .058, .052),
                               (ankle*.64+knee*.36-.013*X, .07, .061),
                               (ankle*.34+knee*.66-.021*X, .084, .068), (knee, .076, .069),
                               (knee+.016*Y, .087, .078, GOLD)], 12, 13, Y, X)
        for i in range(start, len(m.xyz)):
            a = tau*(i-start)/12
            m.xyz[i][1] += .067*max(0, cos(a))**4*max(0, (i-start)//12-3)*.5
        m.vane(shin, knee+.09*X+.078*Y, ankle+.069*X, .036, X, GOLD, BRONZE, METAL, .56)
    else:
        for i in range(3):
            p = ankle+(i*.026-.009)*axis
            m.tube(shin, '53473d', p, p+.03*axis, .056, .055, 9, 7)
        for i in range(5):
            p = ankle+v(.134-.006*abs(i-1), -.037, s*(.019*i-.022))
            m.oval(foot, bronze, p, (.029, .018, .011), 5, METAL)
    for i in range(3):
        q = ankle+v(.111-.032*i, -.005+.017*i, .009*s)
        m.loft(foot, GOLD if titan else '503f32', [(q+t*Z-(.033+.014*i)*(t/.05)**2*Y, .012, .008)
                                                   for t in (-.05, -.034, 0, .034, .05)],
               5, METAL if titan else 7, Z, X)


def sentinel(m, spine):
    titan = m.name == 'titan'
    bronze = 'c4bab2'
    for s in SIDES:
        sentinel_leg(m, s, titan, bronze)
    if m.detail:
        from roster.monuments import giant_torso
        giant_torso(m, spine, titan)
    else:
        sentinel_torso(m, spine, titan, bronze)
    c = v(.039, 1.079)
    head = monumental_face(m, spine, c, False)
    trim = GOLD if titan else '786d61'
    if m.detail:
        from roster.monuments import helmet
        plume = m.bone('Plume', head, c+.104*Y) if titan else None
        helmet(m, head, plume, c, titan)
    else:
        sentinel_helmet(m, head, c, titan, trim, bronze)
    sentinel_arms(m, spine, titan, trim, bronze)


def sentinel_torso(m, spine, titan, bronze):
    # Sculpt the sternum, pectorals, lats and rectus into a single anatomical shell.
    # Each row describes height, back depth, chest depth, width and muscle relief.
    rows = [(.499, .104, .109, .142, 0), (.591, .094, .102, .116, .003),
            (.622, .097, .106, .12, .016), (.65, .103, .11, .126, .002),
            (.681, .108, .111, .133, .023), (.708, .113, .115, .142, .001),
            (.74, .117, .12, .154, .026), (.769, .123, .121, .166, .004),
            (.79, .13, .121, .18, .008), (.809, .135, .125, .19, .035),
            (.839, .14, .128, .198, .046), (.881, .137, .124, .209, .029),
            (.911, .124, .105, .202, .022), (.939, .097, .089, .149, .005),
            (.972, .077, .07, .081, 0), (.99, .063, .059, .062, 0)]
    start = len(m.xyz)
    n = 20 if titan else 28
    for i, (y, rear, front, span, relief) in enumerate(rows):
        for j in range(n):
            angle = tau*j/n
            x, z = cos(angle), -sin(angle)
            # Broader pectoral than abdominal ridges. An inset central line
            # separates the paired muscles, widening towards the collarbones.
            flank = abs(z)
            ridge = max(0, 1-abs(flank-(.45 if i > 8 else .29))*1.56)
            d = x*rear if x < 0 else x*front+relief*(ridge if j else -.21)
            height = y + (.034*flank**3 if 8 <= i <= 10 else 0)
            groove = (i in (3, 5, 8) and x > .57) or (j == 0 and 1 < i < 12)
            shade = '94877d' if groove else bronze
            m.point(0 if i == 0 else spine, v(d, height, span*z), shade, METAL)
        if i:
            m.join(start+n*(i-1), n)
    last = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(start, start+j+1, start+j), (last, last+j, last+j+1)])
    if titan:
        for s in SIDES:
            for i in range(3):
                m.vane(spine, v(.107, .632+i*.05, s*.061), v(.046, .697+i*.047, s*(.127+.012*i)),
                       .013, X, GOLD, bronze, METAL, .34)
    m.vane(spine, v(-.137, .857), v(-.118, .574), .063, -X, ROYAL, ROYAL, TEAM, .06)
    # A folded hide and belt under the two overlapping tiers of gilded pteruges.
    start = len(m.xyz)
    m.loft(0, '625652', [(.372*Y, .197, .245), (.445*Y, .17, .217), (.536*Y, .13, .167)], 20, 7, folds=.066)
    for i, p in enumerate(m.xyz[start:]):
        if not titan and i < 40:
            # Front slit and raised sides expose the thighs. The diagonal
            # cut falls below the buckle, covered by the folded centre tab.
            t = abs(sin(tau*i/20))
            p[1] += (.112 if i < 20 else .059)*min(1, 1.77*t)
            p[0] *= 1.05
            p[2] *= 1-.111*t
    m.loft(0, '544940', [(.518*Y, .143, .181, GOLD if titan else SHADOW), (.537*Y, .14, .172),
                   (.59*Y, .127, .144, GOLD if titan else '77655b')], 14, 13 if titan else 7)
    if titan:
        for row in range(2):
            for i in range(14):
                a = (i+.5*row)*tau/14
                out = v(cos(a), 0, sin(a))
                across = np.cross(Y, out)
                p = v(.13*cos(a), .528+.012*row, .155*sin(a))
                q = p+out*(.092-.026*row)-Y*(.196-.058*row)
                m.loft(0, 'a19480', [(q, .006, .008, GOLD), (q+.029*Y, .049, .01, 'b79864'),
                                     (p+.014*out, .034, .01, '6b6053')], 4, 13, Y, across)
                m.vane(0, q+.011*Y+.007*out, p+.018*out, .04, out, 'adaba9', 'a39d92', METAL)
        for i in range(3):
            p = v(.144, .585+i*.037)
            for s in SIDES:
                m.vane(spine, p, v(.025, .655+i*.036, s*.143), .012, X, BRONZE, EDGE, 13, .4)
    else:
        m.loft(0, '574a40', [(v(.219, .297), .008, .016), (v(.217, .388), .017, .068),
                              (v(.191, .456), .018, .075), (v(.137, .544), .011, .062)], 12, 7, folds=.27)
        for i in range(12):
            a = tau*i/12
            m.oval(0, '968979', v(.139*cos(a), .553, .164*sin(a)), (.007, .007, .007), 4, METAL)
        for s in SIDES:
            m.tube(0, IRON, v(.145, .521, .048*s), v(.145, .581, .048*s), .007, n=5, finish=METAL)
            m.tube(0, IRON, v(.145, .552+.029*s, -.048), v(.145, .552+.029*s, .048), .007, n=5, finish=METAL)


def sentinel_helmet(m, head, c, titan, trim, bronze):
    m.loft(head, bronze, [(c+.018*Y, .089, .078, trim), (c+.028*Y, .094, .082, trim),
                        (c+.069*Y, .077, .071), (c+.091*Y, .051, .043), (c+.104*Y, .022, .02)], 12, 13)
    for s in SIDES:
        p = c+v(0, .023, s*.065)
        m.vane(head, p+.027*Y, p-.104*Y+.03*X, .031, s*Z, bronze, trim, METAL, .21)
        m.oval(head, trim, p+v(.012, -.015, .009*s), (.014, .017, .009), 6, METAL)
        m.vane(head, c+v(.094, .023), c+v(.036, .015, s*.081), .01, Y, trim, bronze, METAL, .18)
        for i in range(4):
            q = c+v(-.057, .028, .014*i*s)
            m.vane(head, q, q+v(-.021, -.131+.01*i, .023*s), .024, s*Z, IRON, PALE, FUR, .44)
    if titan:
        plume = m.bone('Plume', head, c+.104*Y)
        for i in range(14):
            a = .95+i*.181
            d = direction(a)
            p = c+v(-.023, .024)
            m.vane(plume, p+.078*d, p+.235*d-.05*X-.039*Y, .064, Z, 'cac5bb', SNOW, FUR, .48)
            q = p+.109*d
            m.tube(plume, BRONZE, q, p+.109*direction(a+.181), .018, n=5, finish=METAL)


def sentinel_arms(m, spine, titan, trim, bronze):
    for s in SIDES:
        throw = titan and s < 0
        shoulder = v(0, .875, s*.188)
        elbow = v(.165, .985, -.287) if throw else v(-.008, .665, s*.272)
        hand = v(.367, 1.114, -.303) if throw else v(.088, .489+.019*s, s*.279)
        # A high guard at rest. The two opposing pitch channels swing the
        # lightning down into a level cast and let it rise during recoil.
        upper = m.bone('DrawArm' if throw else 'Fist', spine, shoulder, s)
        fore = m.bone('Bow' if throw else 'Forearm', upper, elbow, s)
        wrist = m.bone('Grip', fore, hand, s)
        if m.detail:
            from roster.monuments import giant_arm
            giant_arm(m, upper, fore, wrist, shoulder, elbow, hand, titan, s, throw)
            if throw:
                m.bone('Grip', wrist, hand+v(.058,.071)+v(.247,.148), label='muzzle')
            continue
        axis = unit(hand-elbow)
        shaft = unit(elbow-shoulder)
        m.loft(upper, bronze, [(shoulder-.083*shaft, .029, .028),
                             (shoulder-.057*shaft, .072, .07),
                             (shoulder, .088, .088),
                             (shoulder+.056*shaft, .069, .07),
                             (.5*(shoulder+elbow)+.011*X, .073, .077),
                             (.27*shoulder+.73*elbow+.005*X, .061, .063),
                             (elbow, .049, .053, bronze, blend(upper, fore, .5))], 11, METAL, shaft, Z)
        m.loft(fore, bronze, [(elbow-.042*axis, .041, .045, bronze, blend(upper, fore, .5)),
                            (elbow, .054, .06), (elbow+.037*axis, .066, .07),
                            (elbow+.077*axis, .063, .068),
                            (hand, .037, .039, bronze, wrist)], 10, METAL, axis, Z)
        m.loft(fore, 'a1968a' if titan else '554841',
               [(elbow+.072*axis, .081, .078, trim), (elbow+.089*axis, .074, .073),
                (hand-.047*axis, .052, .051), (hand-.032*axis, .053, .052, trim)],
               9, 13 if titan else 7, axis, Z)
        if not titan:
            for i in range(3):
                p = elbow+.083*axis+i*.034*axis
                r = .078-.008*i
                m.tube(fore, '54493f', p, p+.017*axis, r, r-.005, 11, 7)
        if throw:
            m.loft(upper, 'b5ad9e', [(shoulder-.034*Y, .11, .093, BRONZE), (shoulder, .11, .094, GOLD),
                                     (shoulder+.056*Y, .073, .072)], 8, 13)
        elif titan:
            for i in range(3):
                q = shoulder+v(0, .041-.042*i, s*.027*i)
                m.loft(upper, SILVER, [(q, .117, .112, GOLD), (q+.015*Y, .118, .111),
                                     (q+.075*Y, .066, .058, IRON)], 10, 13)
        m.oval(wrist, bronze, hand, (.047, .06, .053), 7, METAL)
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
    cloth, hide = '302933', '3b2b28'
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
    edge = 'baa06a' if storm else '716251'
    if storm:
        m.loft(shin, IRON, [(ankle+.01*Y, .072, .066, GOLD),
                             (.44*ankle+.56*knee, .081, .078), (knee, .092, .089, GOLD)], 9, 13)
    for i in range(2 if storm else 3):
        for sign in SIDES:
            start = len(m.xyz)
            for j in range(10):
                a = tau*j/10
                for d in (-.026, .026):
                    t = (.25+.39*i if storm else .18+.249*i)+.121*sign*sin(a)+d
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
    col = '61504b' if not storm else '665345'
    m.loft(thigh, col, [(.64*knee+.36*hip, .125, .126, '9c8464'),
                         (.36*knee+.64*hip, .124, .129),
                         (hip+.056*Y, .104, .104, hide, 0)], 12, 13 if storm else 7, folds=.07)
    for i in range(5):
        a = i*tau/7-.33
        p = .58*knee+.42*hip+v(.115*cos(a), .016, s*.12*sin(a))
        m.vane(thigh, p+.076*Y, p+v(.015, -.058-.041*(i%2), .033*s), .061,
               v(cos(a),0,s*sin(a)), col, 'b9a489' if storm else hide, 7,.38)


def thane_face(m, spine, skin, storm):
    c = v(.053, 1.155)
    head = m.bone('Skull', spine, v(.026,1.053))
    if m.detail:
        from roster.highlands import elder
        beard = m.bone('Plume', head, c+v(.08,-.053), label='braid')
        elder(m, head, beard, c, storm)
        return
    m.loft(head, skin, [(c+v(.031,-.102), .048, .043),
                        (c+v(.017,-.071), .067, .062,'4b5066'),
                        (c+v(.012,-.037), .074, .063),
                        (c+v(.006,-.021), .081, .074,'94a2bb'),
                        (c+v(.003,.008), .078, .071),
                        (c+v(-.004,.029), .092, .074,'99abc6'),
                        (c+v(-.013,.065), .082, .069),
                        (c+v(-.018,.093), .059, .054),
                        (c+v(-.025,.105), .027, .026,'b0bace')], 12, 10)
    m.loft(head, skin, [(c+v(.091,-.04), .016,.017,'504b57'),
                         (c+v(.103,-.03), .021,.016,'94a3bd'),
                         (c+v(.085,.021), .013,.012)], 7, 10)
    beard = m.bone('Plume', head, c+v(.08,-.053), label='braid')
    wool, white = '8d8890', 'dedbd1'
    for s in SIDES:
        side = s*Z
        m.oval(head, skin, c+v(-.018,-.015,.08*s), (.016,.041,.013), 6, 10)
        m.oval(head, '272335', c+v(.078,.001,.037*s), (.011,.011,.024), 6, 10)
        m.vane(head,c+v(.099,-.016,.016*s),c+v(.058,-.009,.067*s),.013,
               X+.42*side,'96a2b3','625c70',10,.57)
        m.vane(head, c+v(.095,-.004,.012*s), c+v(.084,.004,.059*s), .007,
               X, ICE, FROST if storm else PALE, LIGHT)
        m.tube(head, skin, c+v(.095,.009,.009*s), c+v(.069,.025,.066*s), .014,.01,5,10)
        m.vane(head, c+v(.104,.012,.004*s), c+v(.069,.024,.067*s), .012, X, wool, PALE, FUR,.42)
        m.vane(head, c+v(.118,-.048,.001*s), c+v(.101,-.111,.08*s),
               .022,X, white, wool, FUR, .94)
        m.vane(beard, c+v(-.011,-.017,.074*s), c+v(.124,-.183,.097*s),
               .031, side, wool, white, FUR, .46)
    # A full beard under the chin breaks into three silver plaits.
    m.loft(beard,wool,[(c+v(.136,-.261),.028,.034,white),
         (c+v(.109,-.173),.049,.081), (c+v(.077,-.095),.051,.095,white),
         (c+v(.052,-.041),.047,.07)],9,FUR,folds=.16)
    for s in (-1, 0, 1):
        a = c+v(.08-.033*abs(s), -.048, .057*s)
        b = c+v(.161, -.318+.09*abs(s), .057*s)
        r = .031-.009*abs(s)
        for turn in SIDES:
            points = [a+(b-a)*t + (.029+.012*abs(s))*sin(tau*.5*t)*X
                      + turn*r*.54*(Z*cos(tau*t*1.6)+X*sin(tau*t*1.6))
                      for t in np.linspace(0,1,8)]
            axis = unit(points[-1]-points[0])
            across = Z if abs(axis[2]) < .8 else X
            m.loft(beard, wool, [(p, r*.82, .74*(r*.82), col)
                                 for p, col in zip(points, [wool, white]*4)], 4, FUR, axis, across)
        axis = unit(b-a)
        m.tube(beard, 'a2834c', b-.01*axis, b+.014*axis, 1.16*r, 1.02*r, 6, 13)
        m.vane(beard, b, b+v(.011,-.063,.011*s), r*.98, X, white, wool, FUR, .16)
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
    if m.detail:
        from roster.clan_gear import polearm
        polearm(m, joint, p, axis, storm)
        return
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
            # A bright crossed knot on the dark steel face of the hammer.
            m.sun(joint, center+.109*s*normal, normal*s, .064, rays=4)
            for k in SIDES:
                root = center+.105*s*normal+.127*k*edge
                for t in SIDES:
                    m.vane(joint, root, center+.105*s*normal+.044*k*edge+.056*t*axis,
                           .009, s*normal, GOLD, EDGE, METAL,.28)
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
                # Interlocked silver and brass kite inlay on both axe cheeks.
                for k in SIDES:
                    p = center+s*size*.14*edge+i*.028*normal
                    for j in SIDES:
                        m.vane(joint, p+.085*size*k*axis, p+.052*size*j*edge,
                               .009, normal*i, '9f7345', EDGE, METAL,.21)


def thane_arm(m, spine, s, skin, storm, weapon, pivot, axis):
    shoulder = v(0, .951, s*.227)
    elbow = v(.062-.047*s, .694-.051*s, .306*s)
    hand = pivot-.196*s*axis
    upper = m.bone('Support', spine, shoulder, s)
    fore = m.bone('Forearm', upper, elbow, s)
    wrist = m.bone('Grip', weapon, hand, s)
    m.loft(upper, skin, [(elbow-.031*Y,.062,.066,skin,fore),
                         (elbow+.047*Y,.073,.076),
                         (.4*shoulder+.6*elbow+.023*X,.094,.084,'8593af'),
                         (.6*shoulder+.4*elbow+.018*X,.098,.091),
                         (shoulder,.102,.107),(shoulder+.068*Y,.064,.071)], 10,10)
    if not storm:
        for i in range(2):
            root = .65*shoulder+.35*elbow+.089*s*Z
            arc(m,upper,root,elbow+v(-.026+.054*i,.031,.067*s),.052*X,.004)
    for i in range(2 if storm else 1):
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
    if m.detail:
        from roster.highlands import fist
        fist(m, wrist, hand, axis, s, upper, shoulder, elbow, skin, storm)
        return
    m.oval(wrist, skin, hand-.014*X,(.051,.071,.061),7,10)
    for i in range(4):
        q = hand+(i-1.5)*.032*axis
        m.tube(wrist,skin,q+v(.02,.041),q+v(.046,-.032),.019,.016,5,10)
    m.tube(wrist, skin, hand-.04*X, hand+.05*Y-.03*s*axis, .025,.019,5,10)


def thane(m, spine):
    storm = m.name == 'thunder-thane'
    skin = '697c9f'
    coat, hem = '182d66', 'b09054'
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
        m.oval(spine, '746969',v(-.046,1.008,.167*s), (.181,.092,.154), 10,FUR)
        for i in range(13):
            a = .26*i
            root = v(-.043+.139*cos(a),1.055+.013*cos(7*a),.137*s+.098*s*sin(a))
            tip = root+v(.061*cos(a)-.031,-.08-.041*abs(sin(3*a)),s*(.044+.061*sin(a)))
            m.vane(spine,root,tip,.039,v(cos(a),0,s*sin(a)), 'afa29b','48404a',FUR,.62)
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
    m.loft(sash, coat, [(v(.209,.184,-.014),.013,.064,hem),
                         (v(.219,.215,-.014),.021,.067),
                         (v(.226,.289,-.003),.028,.084),
                         (v(.177,.571),.018,.066)], 12,folds=.18)
    for s in SIDES:
        m.vane(sash,v(.198,.567,.042*s),v(.237,.226,.043*s),
               .012,X,hem,GOLD,METAL,.77)
    mantle = m.bone('Mantle', spine, v(-.113,.989))
    if m.detail:
        from roster.clan_gear import outfit
        from roster.highlands import regalia
        m.round_lofts()
        outfit(m, mantle, storm)
        regalia(m, spine, sash, mantle, weapon, pivot, axis, storm)
        return
    base = v(-.371,.17) if storm else v(-.231,.697)
    m.loft(mantle, coat if storm else '81746f',
           [(base,.071,.32,hem if storm else '534b4a'),
            (base+.021*Y,.076,.316),
            (base+.046*Y,.082,.313,hem if storm else '736664'),
            (base+.058*Y,.082,.312),
            (.55*base+v(-.073,.407),.082,.255),
            (v(-.108,.983),.061,.208)],18,CLOTH if storm else FUR,folds=.26)
    m.vane(mantle,v(-.17,.958),base-.083*X+.034*Y,.071,-X,ROYAL,COBALT,TEAM,.37)
