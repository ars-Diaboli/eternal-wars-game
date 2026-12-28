"""Sylvan. The same leaf-shaped steel and pale wood run from dancers to sky riders."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT,
                  LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, unit, v)


PINE, FERN, JADE, MINT = '143d34', '42834b', '19966e', '9cffe2'
SILVER, ASH, HIDE, FAIR = 'badbe7', 'deb777', '60412d', 'eab490'


def model(name):
    if name in ('moon-doe', 'unicorn', 'pegasus', 'silver-pegasus'):
        return courser(name)
    if name in ('fire-bird', 'phoenix'):
        return phoenix(name)
    if name in ('treant', 'ancient-treant'):
        return treant(name)
    return woodland(name)


def woodland(name):
    fey = name in ('pixie', 'sprite')
    goat = name in ('satyr', 'satyr-warrior')
    dance = name in ('blade-dancer', 'war-dancer')
    archer = name in ('hunter', 'arcane-archer')
    druid = name in ('druid', 'druid-elder')
    high = name in ('sprite', 'satyr-warrior', 'war-dancer', 'arcane-archer', 'druid-elder')
    m = Skin(name, .55 if fey else 1.36 if goat else 1.55)
    chest = m.bone('Spine', 0, v(0, .55))
    seat = v(.018, -.025) if dance or goat else v(.009, -.017)
    head = m.bone('Skull', chest, v(.02, .954)+seat)
    skin = 'bd825e' if goat or dance else 'ebb18a'
    trim = 'd3cab8' if archer and high else 'bb9659' if high or fey else '987344'
    coat = {'pixie': '465f29', 'sprite': 'a6afc6', 'satyr': skin, 'satyr-warrior': '584533',
            'hunter': '846349', 'arcane-archer': '344825', 'blade-dancer': '414438',
            'war-dancer': '263529', 'druid': '665640', 'druid-elder': '273924'}[name]
    breadth = .127 if fey or name == 'hunter' else .18 if goat else .148
    raw = goat and not high
    waist = .064 if fey else .084 if raw or dance else .095
    m.loft(chest, coat, [(v(-.015, .475), waist+.029, .116 if fey else .133, coat, 0),
                         (v(0, .562), waist+.014, .119),
                         (v(0, .635), waist, .083 if fey else .099),
                         (v(.005, .722), waist+.01, breadth*.8),
                         (v(.018, .817), waist+.026, breadth*.98),
                         (v(.008, .875), waist+.019, breadth),
                         (v(.004, .925), waist*.74, .087)], 12, 10 if raw else 7 if archer or dance else CLOTH)
    m.loft(chest, skin, [(v(.006,.89),.061, .087), (v(.022,.939),.04,.037),
                         (v(.03,1.008)+seat,.038,.036)], 8,10)
    if not fey:
        m.loft(0, '523722', [(v(0, .542), waist+.031, .14, trim),
                             (v(0, .551), waist+.033, .141), (v(0, .591), waist+.019, .123)], 10, 7)
        m.tube(0, trim, v(.088, .562), v(waist+.04, .562), .034, .027, 6, METAL)
    # Restrict heraldry to a narrow strip at the back below the shoulder blades.
    m.vane(0, v(-.079, .573), v(-.145, .407), .05, -X, JADE, JADE, TEAM, .41)
    def leaf(joint, root, point, normal, width, body, edging, mat=CLOTH, curve=.009):
        # Thin open panels keep their painted selvedge. The central crease tapers
        # toward the tip and never pushes through a neighbouring panel.
        side = unit(np.cross(point-root, normal))*width
        for i,(t,w) in enumerate(((0,.53),(.31,1),(.72,.76))):
            c = root+(point-root)*t + normal*curve*sin(t*3.14)
            j = m.point(joint,c-side*w-normal*.004,edging,mat)
            m.point(joint,c+normal*.002,body,mat)
            m.point(joint,c+side*w-normal*.004,body,mat)
            if i:
                for a in (j,j+1):
                    m.tris.extend([(a-3,a-2,a),(a-2,a+1,a)])
        k = m.point(joint,point,edging,mat)
        m.tris.extend([(k-3,k-2,k),(k-2,k-1,k)])

    for s in SIDES:
        hind(m, s, goat)
        if raw:
            m.oval(chest, skin, v(.075, .824, s*.063), (.055, .058, .07), 9, 10)
            for i in range(3):
                m.oval(chest, skin, v(.078-i*.006, .762-.052*i, s*.029), (.025,.035,.036), 7, 10)
        elif not druid:
            leaf(chest, v(.021, .927, s*breadth*.7), v(.112, .687, -.055*s),
                 X, .026,coat,trim,7,.051)
            for k in range(3 if fey or goat else 2):
                start = v(.022,.867-.056*k,s*breadth*(.99-.083*k))
                tip = v(waist+.046-.012*k, .777-.057*k, -.007*s)
                leaf(chest,start,tip,unit(X+.55*s*Z),.031,coat,trim,
                     METAL if high and not archer else 7,.046)
    if fey:
        for i in range(10):
            for k in range(3):
                a = (i+.5*(k%2))*tau/10
                d = v(cos(a), 0, sin(a))
                tip = v(0,.334+.059*k+.019*(i%2))+(.166-.017*k)*d
                colour = ('acaed1','d9e3ed','b3c2d4')[k] if high else ('8b5044','b47258','6c8335')[k]
                leaf(0,v(0,.509+.058*k)+(.117-.008*k)*d,tip,d,.053,colour,trim,CLOTH,.014)
        gossamer(m, chest, high)
    elif druid:
        m.loft(0, coat, [(v(-.04, .056), .255, .243, trim), (v(-.04, .087), .253, .244),
                         (v(-.018, .26), .23, .216), (v(0, .451), .163, .175), (v(0, .585), .115, .142)], 20, folds=.15)
        for s in SIDES:
            leaf(0,v(.106,.595,.035*s),v(.241,.055+.046*s,.075*s),X,.067,coat,trim,curve=.027)
            m.tube(0, trim, v(.113,.571,.024*s), v(.191,.298,.065*s), .009, n=5)
            if high:
                for i in range(6):
                    off = v(.112+.018*i,.558-.074*i,.033*s)
                    leaf(0,off,off+v(.029,-.067,.049*s),X,.012,GOLD,trim,METAL)
        m.loft(chest, coat, [(v(0, .746), .16, .251, trim), (v(0, .766), .161, .25),
                             (v(0, .942), .119, .151)], 16, folds=.08)
        if high:
            for i in range(11):
                d = v(cos(i*tau/11), 0, sin(i*tau/11))
                leaf(chest,v(0,.964)+.074*d,v(0,.748)+.235*d,d,.073,HIDE,BOOT,FUR,.018)
    else:
        for i in range(12):
            a = i*tau/12
            d = v(cos(a),0,sin(a))
            hem = v(-.024-.076*d[2],.281+.047*(i%2)+.072*abs(d[2]))+.208*d
            leaf(0,v(.108*d[0],.556,.138*d[2]),hem,d,.064,
                 '504131' if raw else coat,'937447' if raw else trim,7,.009)
        if dance and high:
            scarf = m.bone('Pennon', 0, v(-.084, .55))
            for s in SIDES:
                m.vane(scarf, v(-.069,.55), v(-.514,.334+.099*s,.163*s), .078,
                       Z, PINE, '496134', bend=.86)
    if archer or goat and high or druid:
        cloak = m.bone('Mantle', chest, v(-.071, .911))
        green = '63803d' if archer and not high else '354924' if archer else '324328'
        if archer:
            for s in SIDES:
                leaf(cloak,v(-.04,.927,s*.079),v(-.129,.565,s*.232),s*Z,.105,green,trim,curve=.028)
                leaf(cloak,v(-.049,.896,s*.133),v(-.213,.297,s*.318),s*Z,.09,green,trim,curve=.02)
        # Fold the open mantle in cross sections that widen and trail at the hem.
        for i in range(19):
            u = i/9-1
            hem = .048+.122*u*u+.035*sin(11*u)
            start = len(m.xyz)
            for t in (0, .031, .088, .44, .75, 1):
                fold = .023*cos(i*tau/3 + 1.4*t)
                p = v(-.105-(.298-.36*u*u)*(1-t)**1.39+fold+.116*t*u*u,
                      hem+t*(.92-hem), u*(.329-.185*t+fold))
                edge = t == .031 or i in (0,18)
                idx = m.point(cloak,p,GOLD if high and druid and edge else trim if edge else green,CLOTH)
                m.colours[idx] *= .77 + fold*9
            if i:
                for j in range(start,start+5):
                    m.tris.extend([(j-6,j,j+1),(j-6,j+1,j-5)])
    first, joints = len(m.xyz), len(m.joints)
    face(m, head, high, goat, fey, dance, druid)
    for i in range(first,len(m.xyz)):
        m.xyz[i] = m.xyz[i]+seat
    for i in range(joints,len(m.joints)):
        joint, parent, pivot = m.joints[i]
        m.joints[i] = joint,parent,pivot+seat
    if archer:
        bow(m, chest, high)
    else:
        for s in SIDES:
            a = v(0, .868, breadth*s*.94)
            b = v(-.026, .651, .23*s)
            h = v(.091, .457, .297*s)
            if fey:
                b, h = v(-.041, .683, .156*s), v(.033, .532+.026*s, .251*s)
            elif druid:
                b = v(.024, .67, .235*s)
                h = v(.22, .477, .241) if s == 1 else v(.224, .804, -.282)
            elif dance:
                b, h = v(-.052, .667, .214*s), v(.05, .503+.034*s, .298*s)
                if high:
                    b = v(-.114*s, .824, .307*s)
                    h = v(.138-.137*s, .664+.073*s, .398*s)
            elif high and s < 0:
                h = v(.225,.633,-.268)
            shield = goat and high and s == -1
            kind = ('Prayer' if s == 1 else 'Relic') if druid else 'Shield' if shield else 'UpperArm'
            arm = m.bone(kind, chest, a, s)
            fore = m.bone('Elbow' if kind == 'UpperArm' else 'Forearm', arm, b, s)
            grip = m.bone('Sword' if dance or goat and s == 1 else 'Grip', fore, h, s)
            palm = fey or (raw and s == -1) or (druid and s == 1)
            sleeve(m, arm, fore, grip, a, b, h, coat if druid else skin, trim, palm, dance, high)
            if druid and s == -1:
                staff(m, grip, h, high)
            if dance:
                direction = unit(v(1, -.57, -.17*s)) if not high else unit(v(.6,-.27,-.92*s) if s>0 else v(-.23,-.33,1))
                sabre(m, grip, h, direction, .595 if high else .49, trim)
            if goat:
                satyr_gear(m, grip, h, s, high)
    return m


def hind(m, s, goat):
    fey = m.name in ('pixie', 'sprite')
    druid = m.name in ('druid', 'druid-elder')
    war = m.name == 'war-dancer'
    stance = .312 if war else .18 if not fey else .041
    stride = .159 if war else .029 if fey else .121
    hip = v(-.015, .513, .068*s)
    knee = v(.045-s*stride*.46, .304, stance*s*.68)
    ankle = v(-.014-s*stride, .059, stance*s)
    if goat:
        knee[0] += .037
        ankle[1] = .079
    if fey:
        ankle += v(-.071, .082 if s < 0 else .03)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if druid:
        m.tube(thigh, HIDE, hip, ankle, .052, .034, 6, 7, tip=shin)
    else:
        paint = '77533b' if goat else 'e6ad89' if fey else '45392f'
        heel = .57*knee+.43*ankle-(.108 if goat else .018)*X
        r = .085 if goat else .057
        m.loft(thigh, paint, [(knee-.019*Y, r*.59,r*.63,paint,blend(thigh,shin,.43)),
                              (knee+.063*Y, r*.78, r*.76), (.76*hip+.24*knee, r*1.12,r),
                              (hip+.034*Y, r, r)], 7,FUR if goat else 10 if fey else 7)
        m.loft(shin, paint if fey or goat else HIDE, [(ankle-.007*Y, .032, .028),
                         (ankle*.64+heel*.36, .036, .033), (heel, .049, .044),
                         (.63*knee+.37*heel, r*.79,r*.78), (knee+.021*Y, r*.66,r*.68)], 7,
                         FUR if goat else 10 if fey else 7)
        m.oval(shin,paint,knee,(r*.69,r*.84,r*.71),6,FUR if goat else 10 if fey else 7)
    if goat:
        for i in SIDES:
            m.loft(foot, BOOT, [(ankle+v(.034, -.078, .029*i), .079, .027, SHADOW),
                                (ankle+v(.032, -.055, .029*i), .075, .029),
                                (ankle+.017*i*Z, .04, .024)], 5,7)
            m.vane(thigh, hip+.03*s*Z, knee+v(.022*i, -.075, .06*s), .061, s*Z, BOOT, HIDE, FUR)
    elif fey:
        m.loft(foot, 'e8ae89', [(ankle+v(.016,-.083),.019,.015), (ankle-.049*Y,.027,.02),
                                 (ankle+.01*Y,.031,.029)], 6,10)
    else:
        m.loft(foot, HIDE, [(ankle+v(.042,-.059),.096,.04,BOOT), (ankle+v(.042,-.043),.096,.043),
                            (ankle+v(.038,-.027),.091,.042), (ankle+.019*Y,.038,.033)],7,7)
        if not druid:
            m.tube(shin, '967344', .64*knee+.36*ankle, .79*knee+.21*ankle, .05, .055,6,7)
            m.vane(shin, ankle+.045*X,knee+.048*X,.038,X,BOOT,BRONZE,METAL,.34)


def face(m, head, high, goat, fey, dance, druid):
    from .sylvan_heads import sculpt
    sculpt(m, head, high, goat, fey, dance, druid)


def sleeve(m, arm, fore, grip, a, b, hand, cloth, trim, open_palm, dance, high):
    s = 1 if a[2] > 0 else -1
    fey = m.name in ('pixie', 'sprite')
    druid = m.name in ('druid', 'druid-elder')
    archer = m.name in ('hunter', 'arcane-archer')
    satyr = m.name in ('satyr','satyr-warrior')
    width = .034 if fey else .079 if druid else .069 if satyr else .054
    d, f = unit(b-a), unit(hand-b)
    mat = CLOTH if druid or archer else 10
    cloth = '485932' if archer and high else '886846' if archer else cloth
    hinge = blend(arm, fore, .46)
    m.loft(arm, cloth, [(a-.042*d,width*.51,width*.51),(a-.024*d,width*.92,width*.92),
                        (a+.009*d,width,width),
                          (a*.49+b*.51,width*.91,width*.95),(b+.01*d,width*.68,width*.7,cloth,hinge)],
           7, mat, d, Z)
    wrist = b+(hand-b)*.8
    if druid:
        drop = .09*Y
        m.loft(fore, cloth, [(b-.037*f, .06, .07,cloth,hinge), (b+.024*f, .077,.086),
                              (.39*b+.61*wrist-.6*drop,.084,.093), (wrist-drop, .089, .129,trim),
                              (wrist+.024*f-drop,.081,.12), (wrist-drop-.012*f,.066,.09,BOOT)],
               10, CLOTH, f, Z,.1)
        m.tube(fore, SKIN, wrist-.103*f,hand,.035,.025,6,10,tip=grip)
    else:
        paint = cloth if fey or m.name == 'satyr' else '68503d' if archer else HIDE
        m.loft(fore, paint, [(b-.029*f, width*.56,width*.65,cloth,hinge), (b+.035*f,width*.8,width*.76),
                              (wrist,width*.52,width*.54),(hand,width*.45,width*.45,paint,grip)],
               7, 10 if paint == cloth else 7, f,Z)
        if not (fey or m.name == 'satyr'):
            m.tube(fore,trim,wrist-.014*f,wrist+.008*f,width*.65,width*.68,6,METAL)
            m.vane(fore,b+.034*s*Z,wrist+.039*s*Z,.026,s*Z,BOOT,trim,METAL,.56)
    if dance:
        for i in range(3):
            root = a+(.12+i*.21)*(b-a)+s*Z*.049
            m.vane(arm, root-.035*Y, root+v(.054,.028),.012,Z*s,
                   PINE,'a8db73' if high else '264c38',LIGHT if high else CLOTH)
        m.tube(arm, HIDE, a-.043*d,a-.016*d,.052,.059,8,7)
    if m.name == 'arcane-archer':
        for i in range(-1, 2):
            m.vane(arm, a+v(.043*i, .066, -.043*s), a+v(.127*i-.069, -.065, .134*s),
                   .069, Y+Z*s, SILVER, trim, METAL, .77)
    paint = FAIR if fey or archer else SKIN
    if open_palm:
        out = unit(f+.23*X)
        side = unit(np.cross(out,Z))
        m.tube(grip, paint,hand-.02*out,hand+.024*out,.019,.027,6,10)
        for i in range(4):
            q = hand+.018*out+(i-1.5)*.011*side
            m.tube(grip,paint,q,q+(.056-.012*abs(i-1))*out+.008*(i-1.5)*side,.008,.005,4,10)
        m.tube(grip, paint,hand,hand+.035*side+.024*out,.012,.006,4,10)
    else:
        m.loft(grip,paint,[(hand-.042*Y,.021,.022),(hand,.033,.031),
                           (hand+.038*Y,.025,.023)],6,10)
        for i in range(4 if not satyr else 3):
            q = hand+v(.022,.027-.016*i,s*.017)
            m.tube(grip,paint,q,q+v(.009,-.007,-s*.035),.01,.007,4,10)
        m.tube(grip,paint,hand+.028*Y,hand+.031*X,.015,.008,4,10)


def sabre(m, grip, hand, axis, length, trim):
    # Tapered cross-section. The inlaid spine follows the blade's recurved cutting edge.
    up = unit(np.cross(Z, axis))
    hilt = hand+.099*axis
    m.tube(grip, BOOT, hand-.105*axis, hilt, .022, n=6)
    m.tube(grip, trim, hand-.121*axis, hand-.086*axis, .027, .031, 6, METAL)
    m.tube(grip, trim, hilt-.089*up, hilt+.089*up, .013, .018, 6, METAL)
    m.oval(grip, JADE, hilt, (.041, .041, .039), 6, METAL)
    m.loft(grip, SILVER, [(hilt, .024, .009), (hilt+axis*length*.33-up*.01, .022, .009),
                          (hilt+axis*length*.64-up*.006, .023, .009),
                          (hilt+axis*length*.79+up*.002, .021, .009, PALE),
                          (hilt+axis*length*.935+up*.027, .013, .006, PALE),
                          (hilt+axis*length+up*.058, .002, .003, IVORY)],
           4, METAL, axis, up)
    for i in range(4):
        p = hand + axis*(.039*i-.085)
        m.tube(grip, trim, p, p+axis*.009, .023, .024, 5, METAL)
    if m.name == 'war-dancer':
        for s in SIDES:
            m.vane(grip, hilt+.009*s*Z, hilt+axis*length*.81+up*.004+s*.009*Z, .008,
                   Z*s, GOLD, EDGE, METAL)


def satyr_gear(m, grip, h, s, high):
    if s == -1:
        if high:
            normal = unit(X-.14*Z)
            mid = h+.088*normal
            m.tube(grip, BRONZE, h+.048*normal, mid, .19, .201, 12, METAL)
            m.tube(grip, HIDE, mid, mid+.024*normal, .18, .169, 12, 6)
            m.tube(grip, GOLD, mid, mid+.062*normal, .081, .046, 8, METAL)
            for i in range(8):
                d = Y*cos(tau*i/8)+np.cross(normal, Y)*sin(tau*i/8)
                m.spike(grip, BRONZE, mid+.025*normal+.13*d, mid+.039*normal+.13*d, .018)
        return
    axis = unit(X-.648*Y)
    end = h+axis*(.32 if high else .233)
    m.tube(grip, HIDE, h-.107*axis, end, .021, .03, finish=6)
    if high:
        m.tube(grip, GOLD, end-.072*axis, end+.038*axis, .043, .048, 7, METAL)
        # A downward crescent. Extrude along the curve so both bevels follow its edge.
        for i in range(10):
            angle = i*.301
            radial = v(sin(angle),cos(angle))
            c = end-.132*Y+.132*radial
            w = .032*sin(1.48+angle*.52)+.004
            j = m.point(grip,c+w*radial,EDGE,METAL)
            m.point(grip,c+.013*Z,BRONZE,METAL)
            m.point(grip,c-w*radial,PALE,METAL)
            m.point(grip,c-.013*Z,BRONZE,METAL)
            if i:
                m.join(j-4,4)
        m.tube(grip, GOLD, h-.133*axis, h-.101*axis, .031, finish=METAL)
    else:
        m.loft(grip, WOOD, [(end-.109*axis, .043, .041), (end, .069, .067),
                            (end+.132*axis, .092, .098), (end+.189*axis, .067, .069, LINEN)],
               8, 6, axis, Z, .119)
        for i in range(6):
            d = Z*cos(i*tau/6)+np.cross(axis, Z)*sin(i*tau/6)
            knot = end+axis*(.031+.087*(i % 2))
            m.tube(grip, HIDE, knot+.043*d, knot+.118*d, .044, .017, 5)


def bow(m, chest, high):
    origin = v(0, .875)
    axis = v(cos(.48), -sin(.48))
    up = np.cross(Z, axis)
    centre = origin+.529*axis
    string = centre-.208*axis
    bow = m.bone('Bow', chest, origin)
    nock = m.bone('Nock', bow, string)
    for s in SIDES:
        a = origin+.158*s*Z
        b = a+v(.047, -.209, .072) if s == 1 else (a+centre)*.5+v(0, -.048, -.041)
        hand = string+.028*Z if s == 1 else centre-.045*up
        arm = m.bone('DrawArm' if s == 1 else 'Support', chest if s == 1 else bow, a, s)
        fore = m.bone('Forearm', arm, b, s)
        wrist = m.bone('Grip', nock if s == 1 else fore, hand, s)
        sleeve(m, arm, fore, wrist, a, b, hand, PINE, SILVER if high else ASH, False, False, high)
        curve = centre+up*s*(.302 if high else .234)
        bend = curve+.225*s*up-.146*axis
        tip = bend+.082*s*up+.019*axis
        trim = SILVER if high else IVORY
        m.loft(bow, HIDE, [(centre, .015, .014), (centre+.12*s*up, .013, .014),
                           (curve-.07*s*up+.047*axis, .024, .016), (curve+.021*axis, .022, .016),
                           (.5*(curve+bend), .015, .011, ASH), (bend, .012, .009, trim),
                           (tip, .008, .008, trim)], 6, 6, up*s, axis)
        m.tube(bow, trim, curve+.021*axis, curve+.021*axis+.026*s*up, .029, .028, 6, METAL)
        m.tube(bow, LINEN, tip, string, .0025, n=4, tip=nock)
    m.tube(bow, HIDE, centre-.102*up, centre+.044*up, .028, n=7)
    muzzle = centre+.037*axis+.03*up
    m.bone('Grip', bow, muzzle, label='muzzle')
    if high:
        m.vane(bow, muzzle-.059*axis, muzzle+.046*axis, .031, Z, JADE, MINT, LIGHT)
    base, lip = v(-.079, .385, .181), v(-.274, .712, .193)
    m.tube(0, HIDE, base, lip, .052, .063, 8)
    m.tube(0, trim, lip-.017*Y, lip+.011*Y, .076, .075, 7, METAL)
    for i in range(-2, 3):
        d = unit(v(-.66+i*.172, 1, (i % 2)*.24))
        root = lip+v(i*.019, -.027, .012*(-1)**i)
        tail = root+d*(.237-.016*i)
        m.tube(0, WOOD, root, tail, .008, n=4)
        m.vane(0, tail-.119*d, tail+.019*d, .021, Z, JADE, PALE if high else ASH)


def staff(m, grip, hand, high):
    axis = unit(v(.127, 1))
    crown = hand+(.558 if high else .424)*axis
    tip = crown+(.103 if high else .08)*axis
    m.loft(grip, IVORY if high else HIDE, [(hand-.802*axis,.016,.016),
           (hand-.452*axis-.012*Z,.02,.019), (hand,.021,.022),
           (crown-.171*axis+.026*X,.026,.023),(crown,.032,.031)], 8,6,axis,Z,.13)
    m.tube(grip, GOLD if high else HIDE, crown-.083*axis, crown, .039, .05, 7, METAL)
    width = .081 if high else .052
    m.loft(grip, 'e2ffff' if high else MINT, [(crown, .017, .018, JADE),
                                            (tip, width, width), (tip+1.6*width*axis, .005, .006)],
           6, LIGHT, axis, Z)
    m.bone('Grip', grip, tip, label='muzzle')
    if high:
        for i in range(5):
            d = X*cos(tau*i/5)+Z*sin(tau*i/5)
            corner = tip+.131*d
            m.vane(grip, crown-.046*Y, corner+.041*Y, .036, d, GOLD, IVORY, METAL, .62)
            m.spike(grip, PALE, corner, tip+.151*Y+.086*d, .014, LIGHT)


def gossamer(m, chest, high):
    # The ridge and coloured veins share vertices with each scalloped leaf.
    for s in SIDES:
        root = v(-.078,.838,.066*s)
        wing = m.bone('HaloWing', chest, root, s)
        lower = m.bone('Forewing', wing, root, s)
        edge = '393044' if high else '78713b'
        web = ['41355e','7464a3','8986ac','686194'] if high else ['3c6542','507e5e','496555','70815e']
        for upper in (True, False):
            joint = wing if upper else lower
            axis = v(-.41,.749,.442*s) if upper else v(-.501,-.776,.413*s)
            width = (.264 if upper else .208) if high else .134
            across = unit(np.cross(v(.65,0,.79*s),axis))*s
            normal = unit(np.cross(axis,across))
            # The second pair sweeps back below a narrow waist at the thorax.
            count = 14
            root_id = len(m.xyz)
            for i in range(count+1):
                u = i/count
                span = width * (.03 + sin(u*tau*.5)**.77) * (1 if upper else 1.0-.65*u)
                p = root+axis*u + across*(.07*sin(tau*.5*u)) + normal*.05*sin(tau*.5*u)
                start = len(m.xyz)
                for j, t in enumerate((-1,-.77,0,.71,1)):
                    scallop = .81 if high and i%2 and j==4 else 1
                    paint = edge if abs(t)==1 else 'a48752' if j==3 and i%2 else web[(i//2+j)%4]
                    idx = m.point(joint,p+across*t*span*scallop + normal*(.01-.024*t*t),paint,CLOTH)
                    m.finish[idx] = (9, .5+.5*t, u)
                if i:
                    for j in range(start,start+4):
                        m.tris.extend([(j-5,j-4,j),(j-4,j+1,j)])
            for i in range(3,count,2):
                start = root_id + 5*i
                a = m.xyz[start+1] - axis*.147
                m.vane(joint, a, m.xyz[start+4], .006, normal,
                       'd9ad70' if high else 'b29958', edge, METAL,.28)


def antler(m, head, base, s, colour, moon):
    p = base
    for i, (x, y, z) in enumerate(((.009, .088, .078), (-.036, .168, .151),
                                    (-.057, .249, .161), (-.016, .326, .113), (.024, .376, .045))):
        scale = 1 if moon else .698
        q = base+scale*v(x, y, z*s)
        m.tube(head, colour, p, q, .026-.004*i, .022-.004*i, 6, LIGHT if moon else CLOTH)
        if i in (1, 2, 3):
            m.spike(head, PALE if moon else IVORY, p, p+scale*v(.128-.024*i, .128, -.012*i*s),
                    .016, LIGHT if moon else CLOTH)
        p = q


def courser(name):
    deer = name == 'moon-doe'
    mounted = name in ('pegasus', 'silver-pegasus')
    silver = name == 'silver-pegasus'
    coat = 'a4acbf' if deer else 'd1d1d5' if silver else 'd2c8ba' if mounted else 'dfd9d3'
    m = Skin(name, 1.63 if deer else 1.94)
    # A high croup, tucked flank, long rib cage and muscle over each shoulder.
    stations = [(-.434, .567, .061, .082), (-.344, .55, .141, .132),
                (-.178, .549, .111, .123), (.108, .513, .157, .141),
                (.222, .516, .162, .149), (.323, .533, .087, .09)] if deer else [
                (-.486, .54, .061, .086), (-.408, .51, .171, .147),
                (-.317, .527, .181, .159), (-.179, .509, .156, .154),
                (.015, .494, .174, .169), (.169, .518, .195, .17),
                (.249, .523, .175, .167), (.357, .52, .108, .128), (.39, .547, .061, .068)]
    m.loft(0, coat, [(v(x, y), ry, rz) for x, y, ry, rz in stations], 12 if mounted else 20, FUR, X, Y)
    for s in SIDES:
        for front in (False, True):
            courser_leg(m, coat, front, s, deer, mounted, silver)
    tail = m.bone('Tail', 0, v(-.403, .623))
    neck = m.bone('Neck' if mounted else 'Ram', 0, v(.226, .534))
    w = .72 if deer else 1
    # The crest arches past the throatlatch. Ink the underside of the neck.
    m.loft(neck, coat, [(v(.202, .423), .101, .097, coat, 0), (v(.228, .569), .173, .156),
                        (v(.244, .668), .174*w, .14*w),
                        (v(.262, .764), .143*w, .11*w),
                        (v(.295, .865), .13*w, .092*w),
                        (v(.348, .961), .097*w, .081*w),
                        (v(.413, 1.012), .053*w, .063*w)], 12 if mounted else 18, FUR)
    head = m.bone('Rein', neck, v(.393, .959))
    nose = v(.596, .918) if deer else v(.605, .734) if mounted else v(.647, .815)
    eye = v(.49, .972)
    muzzle = unit(nose - eye)
    nose_colour = '544b51' if deer else '766564'
    m.loft(head, coat, [(v(.341, .986), .059*w, .058*w),
                        (v(.391, .97), .094*w, .108*w),
                        (v(.445, .939), .102*w, .116*w),
                        (eye-.036*Y, .088*w, .087*w),
                        (.7*eye+.3*nose-.019*Y, .07*w, .065*w),
                        (.35*eye+.65*nose, .055*w, .048*w),
                        (nose-.036*muzzle, .057*w, .055*w, '88858b' if deer else 'ad9993'),
                        (nose, .063*w, .055*w, nose_colour),
                        (nose+.035*w*muzzle, .046*w, .036*w, nose_colour)],
           10 if mounted else 16, FUR, muzzle, Z)
    jaw = m.bone('Jaw', head, v(.434, .889))
    m.loft(jaw, coat, [(v(.393, .894), .058*w, .05*w),
                       (.69*eye+.31*nose+v(-.057, -.071)*w, .069*w, .049*w),
                       (nose+v(-.031, -.039)*w, .043*w, .024*w, '685d60'),
                       (nose+v(-.011, -.041)*w, .036*w, .017*w, '473937')], 8, FUR, muzzle, Z)
    for s in SIDES:
        ear = v(.393, 1.003, .047*s)
        apex = ear+v(-.08, .125, .146*s) if deer else ear+v(.014, .113, .041*s)
        m.vane(head, ear, apex, .056 if deer else .033, X, coat, PALE, FUR, .58)
        m.vane(head, ear+.019*X, apex+.057*(ear-apex), .033 if deer else .018,
               X, '534850', 'b79e96', FUR, .51)
        p = eye+v(-.011, -.003, .08*s*w)
        m.oval(head, '58473d', p, (.026, .019, .011), 6, FUR)
        m.oval(head, '180f10', p+.008*w*s*Z, (.02, .014, .009), 6)
        m.oval(head, IVORY, p+v(.005, .006, .016*w*s), (.004, .004, .003), 4, LIGHT)
        m.vane(head, p+v(-.046, .003, .014*s), p+v(.037, .017, -.009*s),
               .014, s*Z, '685955', coat, FUR, .69)
        m.oval(head, SHADOW, nose+v(.019, .01, .057*s)*w, (.014, .018, .008), 6)
        if mounted:
            bit = nose+v(-.025, -.009, .063*s)
            temple = v(.397, .954, .109*s)
            m.tube(head, HIDE, temple+.069*Y, temple, .011, n=5, finish=7)
            m.tube(head, HIDE, temple, bit, .011, n=5, finish=7)
            m.tube(head, GOLD, bit-.012*s*Z, bit+.013*s*Z, .017, n=6, finish=METAL)
        elif deer:
            crescent(m, head, ear+.045*X, s)
        if not mounted:
            m.vane(neck, v(.341, .961, .058*s), v(.136, .696, .102*s),
                   .016, s*Z, SILVER, PALE, TEAM)
    mane_and_tail(m, coat, neck, tail, deer, mounted)
    if deer:
        # A small luminous crescent between the antlers.
        centre = v(.498, 1.004)
        arc = []
        for i in range(13):
            angle = -.26*tau+.76*tau*i/12
            r = .001+.003*sin(tau*i/24)
            arc.append((centre+.023*(Z*cos(angle)+unit(Y-X)*sin(angle)), r, r))
        m.loft(head, PALE, arc, 6, LIGHT, Z, X)
    if name == 'unicorn':
        base = v(.488, 1.004)
        axis = unit(v(.76, 1))
        m.spike(head, EDGE, base, base+.422*axis, .038, METAL, 12)
        # One continuous raised helical ridge, tapering into the tip.
        rings = []
        for i in range(74):
            radial = Z*cos(i*.61)+np.cross(axis, Z)*sin(i*.61)
            r = .009*(1-i/79)
            rings.append((base+i*.00563*axis+4.1*r*radial, r, r, 'c69656' if i%3 else EDGE))
        m.loft(head, GOLD, rings, 6, METAL, axis, Z)
    if mounted:
        m.tube(head, HIDE, nose-.066*muzzle, nose-.046*muzzle, .061, .061, 9, 7)
        rider(m, head, nose, silver)
        pegasus_wings(m, silver)
    return m


def courser_leg(m, coat, front, s, deer, mounted, silver):
    hip = v(.223 if front else -.328, .524, s*(.089 if deer else .109))
    raised = mounted and front and s > 0
    if raised:
        knee, ankle = v(.504, .381, .135), v(.411, .196, .129)
    elif front:
        knee = v(.234-.036*s, .248, .118*s)
        ankle = v(.246-.068*s, .067, .124*s)
    else:
        knee = v(-.418+.066*s, .249, .123*s)
        ankle = v(-.37+.117*s, .067, .13*s)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s)
    hock = m.bone('Hoof' if front else 'Hock', leg, knee, s)
    n = 8 if mounted else 12
    w = .59 if deer else 1
    muscle = (.53*hip+.47*knee)+X*(-.036 if front else .088)
    colour = '77788b' if deer else 'a89c95'
    m.loft(leg, coat, [(knee, .042*w, .043*w, coat, hock),
                       (.68*knee+.32*muscle, .05*w, .048*w),
                       (muscle, .087*w, .08*w),
                       (hip-.049*Y, (.123 if front else .13)*w, .088*w),
                       (hip+.041*Y, (.117 if front else .13)*w, .078*w),
                       (hip+.116*Y, .079*w, .052*w)], n, FUR, hip-knee, X)
    m.loft(hock, coat, [(ankle-.018*Y, .031*w, .034*w, colour),
                        (ankle+.008*Y, .04*w, .039*w),
                        (ankle+.052*Y, .029*w, .025*w),
                        (.33*ankle+.67*knee, .03*w, .028*w),
                        (knee-.013*Y, .045*w, .042*w),
                        (knee+.018*Y, .047*w, .044*w),
                        (knee+.054*Y, .042*w, .036*w)], n, FUR, knee-ankle, X)
    if silver:
        m.loft(hock, SILVER, [(.9*ankle+.1*knee, .038, .036, GOLD), (.55*ankle+.45*knee, .037, .036),
                              (.19*ankle+.81*knee, .046, .042, STEEL), (knee, .051, .047, GOLD)], 7, METAL, knee-ankle)
        m.vane(hock, knee+v(.029, .067), ankle+.033*X, .047, X, PALE, GOLD, METAL, .64)
    if not (mounted or deer):
        for i in range(11):
            a = tau*i/11
            base = ankle+v(.033*cos(a), .04+.01*cos(3*a), .031*sin(a))
            m.vane(hock, base, base+v(.023*cos(a)-.014, -.081+.017*cos(4*a), .015*sin(a)),
                   .013, v(cos(a), 0, sin(a)), colour, PALE, FUR, .77)
    for h in SIDES if deer else (0,):
        base = ankle + (v(-.05, -.063) if raised else v(.031, -.067)) + h*.013*Z
        width = .013 if deer else .043
        m.loft(hock, '564846', [(base, .055*w, width), (base+.013*Y, .057*w, width, '776a67'),
                               (.47*base+.53*ankle, .046*w, width*.91, '958b86'),
                               (ankle+.01*h*Z, .038*w, width*.83, colour)], n, FUR,
               ankle-base if raised else Y, X)


def crescent(m, bone, p, s):
    from wings import sample
    points = [p+x for x in (v(0, 0), v(-.003, .086, .071*s), v(-.017, .154, .207*s),
                              v(.014, .26, .234*s), v(.067, .369, .098*s))]
    rings = []
    for i in range(21):
        t = i/20
        r = .002+.017*(1-t*t)
        rings.append((sample(points, t), r, r, 'aca191' if i < 7 else PALE))
    m.loft(bone, PALE, rings, 9, FUR)
    for t, d in ((.28, v(.071, .111, .032*s)), (.5, v(-.065, .082, .049*s))):
        q = sample(points, t)
        m.loft(bone, SILVER, [(q, .016, .016), (q+.33*d, .011, .011),
                              (q+d, .002, .002, IVORY)], 8, FUR)


def mane_and_tail(m, coat, neck, tail, deer, mounted):
    # Curved ribbons with a folded ridge catch light on either side of the animal.
    def strand(bone, nodes, radius, normal, moon=False):
        from wings import sample
        steps = 4 if mounted else 9
        start = len(m.xyz)
        for i in range(steps+1):
            t = i/steps
            p = sample(nodes, t)
            along = sample(nodes, min(1, t+.04)) - sample(nodes, max(0, t-.04))
            across = unit(np.cross(normal, along))
            w = radius*(.05+(.47+sin(t*3.1))*(1-t*t))
            m.point(bone, p-across*w, '8a90a9' if moon else 'a19283', FUR)
            m.point(bone, p+normal*w*.54, PALE if moon else IVORY, FUR)
            m.point(bone, p+across*w, coat, FUR)
            if i:
                for k in (0, 1):
                    a = start+3*(i-1)+k
                    m.tris.extend([(a, a+3, a+1), (a+1, a+3, a+4)])
    count = 10 if mounted else 11
    for i in range(count):
        u = 2*i/(count-1)-1
        a = v(-.397, .614, u*.039)
        b = a+v(-.173, -.063+.058*cos(i), .034*u)
        c = b+v(-.077-.04*sin(i), -.181, .032*sin(3*i))
        end = c+v(-.082*cos(i*4), -.178+.06*u, .013)
        if deer:
            b = a+v(-.124, -.075+.087*cos(i), .057*u)
            c = b+v(-.068, -.136+.056*sin(i), -.048*u)
            end = c+v(-.073*cos(2*i), -.091+.056*sin(i), .039*u)
        strand(tail, [a, b, c, end], .042 if not deer else .018, v(0, .08, 1), deer)
    for s in SIDES:
        for i in range(6 if mounted else 7):
            a = v(.403-.028*i, 1.029-.022*i, .044*s)
            b = a+v(-.104, .03-.018*i, .032*s)
            c = b+v(-.073, -.093, .032*s)
            end = c+v(-.037*cos(i), -.121-.04*sin(2*i), .018*s)
            if deer:
                b = a+v(-.143, -.086, .039*s)
                c = b+v(-.177, .033*cos(i*3), .034*s)
                end = c+v(-.162, .086*sin(i), .015*s)
            strand(neck, [a, b, c, end], .013 if deer else .041, s*Z, deer)
        if deer:
            # Thin aurora following the flank into the trailing mist.
            for k in range(3):
                nodes = [v(.284, .854, .072*s), v(.134, .601, .148*s),
                         v(-.131, .57+.036*k, .118*s), v(-.37, .538+.036*k, .129*s),
                         v(-.59, .448+.074*k, .151*s)]
                strand(0, nodes, .012, s*Z, True)


def rider(m, bridle, nose, silver):
    seat = v(-.094, .703)
    plate, trim, cloth = ('b3bbbe', 'c99a51', '153d2a') if silver else ('a68a56', 'cbb181', '3b4927')
    m.loft(0, HIDE, [(seat-.101*Y, .198, .186), (seat, .17, .157, BELT)], 9, 7)
    knight = m.bone('Rider', 0, seat)
    hinge = seat+v(.029, .348)
    m.loft(knight, cloth, [(seat-.048*Y, .085, .11), (seat+.056*Y, .083, .098),
                           (seat+.077*Y, .069, .084, trim), (hinge-.213*Y, .068, .087, plate),
                           (hinge-.088*Y, .085, .109, plate), (hinge-.043*Y, .076, .114, plate),
                           (hinge, .056, .064, trim)], 9, METAL)
    head = m.bone('Skull', knight, hinge)
    m.loft(head, FAIR, [(hinge+v(.032, -.006), .032, .027, '905c43'),
                        (hinge+v(.025, .02), .047, .041), (hinge+v(.02, .052), .054, .047),
                        (hinge+v(.016, .082), .052, .043), (hinge+v(.01, .111), .038, .037)], 8, 10)
    m.spike(head, SKIN, hinge+v(.07, .054), hinge+v(.087, .035), .01, 10, 4)
    m.oval(head, plate if silver else 'b2814b', hinge+v(.002, .093), (.062, .05, .06),
           8, METAL if silver else FUR)
    for s in SIDES:
        m.vane(head, hinge+v(.011, .034, .039*s), hinge+v(-.035, .082, .09*s), .013, X, FAIR, SKIN)
        m.vane(head, hinge+v(.071, .052, .008*s), hinge+v(.055, .061, .041*s), .005, X, SHADOW, SHADOW)
        m.vane(head, hinge+v(.018, .086, .051*s), hinge+v(-.184, .024, .077*s),
               .039, Z*s, 'ae7842', 'e7bb72', FUR)
        if silver:
            for i in range(2):
                m.vane(head, hinge+v(.042, .079, .044*s), hinge+v(-.074-.033*i, .181-.042*i, .065*s),
                       .019, Z*s, STEEL, PALE, METAL)
        knee, foot = seat+v(.12, -.114, .189*s), seat+v(.028, -.295, .208*s)
        m.tube(0, '413a31', seat+.089*s*Z, knee, .059, .048, 6)
        m.tube(0, HIDE, knee, foot, .045, .031, 6, 7)
        m.oval(0, BOOT, foot+.035*X, (.065, .035, .037), 6, 7)
        m.vane(0, knee+.053*Y, foot+.032*Y, .055, Z*s, plate, trim, METAL, .99)
        a = hinge+v(0, -.048, .101*s)
        b = a+v(-.034 if s == 1 else .043, -.109, .044*s)
        hand = b+v(.106, .12 if s == 1 else -.006, .125 if s == 1 else .021)
        arm = m.bone('Arm', knight, a, s)
        m.tube(arm, cloth, a, b, .046, .033)
        m.tube(arm, plate if silver else HIDE, b, hand, .038, .022, 6, METAL if silver else 7)
        for j in range(2):
            m.vane(arm, a+v(.074, .036-j*.032), a+v(-.083, -.018-j*.041, .063*s),
                   .074, Y+s*Z, plate, trim, METAL, .65)
        m.oval(arm, BOOT, hand, (.031, .039, .029), 5, 7)
        m.vane(knight, hinge+.051*s*Z, seat+v(-.51, .136, .108*s), .116, s*Z, PINE, cloth, TEAM, .57)
        # Deep green, gold-edged split cape in the gap between the wing roots.
        for j in range(7):
            t = j/6
            start = len(m.xyz)
            for h, shade in ((0, trim), (.073, cloth), (.42, cloth), (.76, PINE), (1, cloth)):
                p = hinge+v(-.06,.004,.087*s*t)
                end = v(-.609-.12*t+.051*cos(13*t), .81-.297*t, .223*s*t)
                m.point(knight, h*p+(1-h)*end+.077*Y*sin(3*h)+.031*Y*cos(16*t)*(1-h), shade, CLOTH)
            if j:
                for k in range(start, start+4):
                    m.tris.extend([(k-5, k, k+1), (k-5, k+1, k-4)])
        if s == -1:
            for z in SIDES:
                m.tube(arm, BOOT, hand, nose+.078*z*Z, .006, n=4, finish=7, tip=bridle)
        else:
            grip = m.bone('Joust', arm, hand)
            axis = unit(v(.267, 1))
            top = hand+axis*(.417 if silver else .366)
            m.tube(grip, plate, hand-.691*axis, top, .016, .011, 6, METAL if silver else 6)
            m.tube(grip, GOLD, top-.034*axis, top+.032*axis, .026, .019, 6, METAL)
            m.vane(grip, top, top+axis*.325+.029*X, .059, Z, STEEL, PALE, METAL, .29)
            m.vane(grip, top-.063*X, top+.1*axis, .026, Z, BRONZE, GOLD, METAL)
        # Gilt-edged saddlecloth, swept back from the rider's shins.
        for j in range(6):
            t = j/5
            top = v(.029-.445*t, .671, .119*s)
            low = v(-.046-.548*t, .312+.165*t, (.188+.036*sin(t*9))*s)
            start = len(m.xyz)
            for u, paint in ((0, trim), (.058, cloth), (.49, cloth), (1, cloth)):
                m.point(0, top*u+low*(1-u)+.049*sin(u*3)*s*Z, paint, CLOTH)
            if j:
                for k in range(start, start+3):
                    m.tris.extend([(k-4, k, k+1), (k-4, k+1, k-3)])
        strap = [v(.083, .641, s*.174), v(.238, .565, s*.194),
                 v(.347, .536, s*.146), v(.388, .46, .051*s), v(.386, .432)]
        for start, end in zip(strap, strap[1:]):
            m.tube(0, trim if silver else HIDE, start, end, .023, n=5, finish=METAL if silver else 7)
        m.vane(0, strap[1], strap[-1], .068, X+Z*s, plate, trim, METAL, .48)
        m.vane(knight, hinge+v(.079, -.043), seat+v(.079,.111,.063*s),
               .03, X, plate, GOLD, METAL, 1.12)
        if silver:
            for j in range(3):
                p = v(.129-.115*j, .626, .173*s)
                m.vane(0, p, p+v(-.195, -.202, .047*s), .078, s*Z, STEEL, PALE, METAL, .33)
    m.oval(0, GOLD, v(.392, .45), (.025, .049, .036), 6, METAL)
    m.oval(0, JADE, v(.412, .45), (.014, .03, .019), 5, METAL)
    if silver:
        m.loft(0, STEEL, [(v(.302, .355), .081, .127), (v(.24, .501), .162, .209, SILVER),
                          (v(.24, .609), .141, .195, PALE)], 9, METAL)
        m.vane(bridle, v(.411, 1.059), nose+.057*X, .057, X+Y, SILVER, GOLD, METAL, .75)


def pegasus_wings(m, silver):
    from wings import feather
    palette = ('6e6c6d', '929294', 'bcbfc7', 'dee3ec', 'f4f3ea') if silver else (
        '68584b', '988979', 'bbc0bc', 'e0d9ce', 'f3e7d2')
    for s in SIDES:
        a, b, c = v(.026, .615, .139*s), v(-.21, .784, .254*s), v(-.396, 1.133, .44*s)
        arm = m.bone('Wing', 0, a, s)
        elbow = m.bone('Forewing', arm, b, s)
        wrist = m.bone('Fan', elbow, c, s)
        label = 'left' if s < 0 else 'right'
        fan = [m.bone('Primary', wrist, c, i, label) for i in (-1, 0, 1)]
        normal = unit(v(.81, .08, s))
        m.tube(arm, palette[1], a, b, .073, .058, 6, FUR, blend(arm, elbow, .5))
        m.tube(elbow, palette[2], b, c, .055, .036, 6, FUR, blend(elbow, wrist, .5))
        for i in range(11):
            t = i/10
            start = b+(c-b)*(.44+.61*t)-.026*normal
            tip = v(-.885+.368*t-.114*sin(3*t), .81+.807*t, s*(.68+.107*t+.12*sin(3*t)))
            feather(m, fan[i//4], start, tip, .089, normal, v(-.052, -.049, s*.05), palette)
        for i in range(9):
            t = i/8
            start = a+(b-a)*t+(c-b)*t*t*.92
            end = v(-.306-.581*t, .492+.347*t-.101*sin(3*t), s*(.211+.47*t))
            bone = blend(arm, elbow, t)
            feather(m, bone, start, end, .105, normal, v(-.014, -.057, s*.032), palette, True)
            mid = .55*start+.45*end+v(-.089*t, .23*t**3, .047*s)
            feather(m, bone, start+.058*Y+.05*normal, mid, .085, normal, .033*normal, palette, True)
            m.vane(bone, start+.05*Y-.032*normal, mid-.084*normal, .084,
                   -normal, palette[2], palette[4], FUR, .36)


def phoenix(name):
    high = name == 'phoenix'
    m = Skin(name, 2.12 if high else 1.92)
    core, down, quill = ('ac3110', 'ed8c32', 'ffead3') if high else ('6f120f', 'bb3017', 'ea571d')
    pale, ember = ('fff9e9', 'ffc143') if high else ('ffac34', 'ff790a')

    def pinion(bone, a, end, normal, width, colours, curve, flame=False):
        # Centre spine and swept webs. Arch the vane off its plane and let
        # the narrow end reverse direction on a long tongue of fire.
        along = unit(end-a)
        edge = unit(np.cross(normal, along))
        face = np.cross(along, edge)
        def point(p, t, u, paint):
            i = m.point(bone, p, paint, LIGHT if flame else 11)
            if not flame:
                m.finish[i] = (11, u, t)
            return i

        first = point(a, 0, .5, colours[0])
        sections = ((.24, .81), (.46, .74), (.67, .56), (.85, .27)) if flame else (
            (.25, .92), (.56, 1), (.81, .55))
        for i, (t, w) in enumerate(sections):
            p = a+(end-a)*t + curve*(sin(t*tau) if flame else 4*t*(1-t))
            p += face*(width*.41*sin(t*3.14))
            shade, ridge = colours[min(i, 2)], colours[min(i+1, 2)]
            point(p-w*width*edge, t, 0, shade)
            point(p+width*w*face*.31, t, .5, ridge)
            point(p+w*width*edge, t, 1, ridge)
        tip = point(end, 1, .5, colours[-1])
        m.tris.extend([(first, first+2, first+1), (first, first+3, first+2),
                       (tip, tip-3, tip-2), (tip, tip-2, tip-1)])
        for k in range(first+1, tip-3, 3):
            for j in (k, k+1):
                m.tris.extend([(j, j+1, j+3), (j+1, j+4, j+3)])

    # A proud raptor's chest and S-curve from breast to nape.
    neck = m.bone('Neck', 0, v(.135, .651))
    head = m.bone('Skull', neck, v(.194, .997))
    m.loft(0, core, [(v(-.088, .329), .1, .105), (v(-.047, .416), .233, .173),
                    (v(.029, .536), .293, .198), (v(.088, .695), .227, .171, down),
                    (v(.116, .817), .14, .121, down, blend(0, neck, .66)),
                    (v(.133, .936), .087, .079, down, neck),
                    (v(.192, 1.016), .091, .083, quill, neck)], 14, FUR)
    for k in range(3):
        for i in range(16):
            a = (i+.44*k)*tau/16
            d = v(cos(a), 0, sin(a))
            gold = d[0] > .54
            feather = pale if gold else quill if high and k < 2 else down
            start = (v(.03, .585), v(.09, .754), v(.147, .991))[k]+d*(.133, .133, .076)[k]
            end = (v(-.045, .334), v(.026, .479), v(.093, .669))[k]+d*(.208, .249, .216)[k]
            end[0] += .051*cos(a)
            end[1] += .036*sin(i*8+k)-(.042 if k else 0)
            pinion(neck if k == 2 else 0, start, end, d, (.057, .065, .053)[k],
                   (down if gold else core, quill if gold else down, feather), d*.034)
    m.loft(head, down, [(v(.061, 1.046), .047, .043), (v(.147, 1.046), .098, .087),
                        (v(.226, 1.062), .092, .089, quill), (v(.306, 1.058), .068, .068, down),
                        (v(.346, 1.035), .042, .047, quill)], 11, FUR, X, Y)
    m.loft(head, 'c38849', [(v(.301, 1.042), .039, .05), (v(.35, 1.043), .035, .043),
                            (v(.414, 1.029), .025, .025, 'e2b074'), (v(.437, 1.002), .014, .014, BELT),
                            (v(.441, .961), .004, .004, SHADOW)], 8, CLOTH, X-.4*Y, Z)
    jaw = m.bone('Jaw', head, v(.304, 1.018))
    m.tube(jaw, '6f371f', v(.301, 1.006), v(.417, .997), .029, .007, 7)
    plume = m.bone('Plume', head, v(.159, 1.091))
    for i in range(-5, 6):
        a = v(.257, 1.093-.007*abs(i), .013*i)
        end = v(-.248-.067*cos(4*i), (1.294 if high else 1.182)-.043*abs(i), .037*i)
        pinion(plume, a, end, Z, .043, (down, quill, pale if high else ember),
               v(.024, .031+.009*sin(3*i), .022*cos(2*i)), high or i % 3 == 0)
    for s in SIDES:
        eye = v(.276, 1.057, s*.078)
        m.oval(head, SHADOW, eye, (.03, .019, .011), 6)
        m.oval(head, pale, eye+.009*s*Z, (.015, .012, .008), 5, LIGHT)
        m.oval(head, SHADOW, eye+.015*s*Z+.003*X, (.006, .009, .004), 4)
        m.oval(head, BELT, v(.363, 1.05, .039*s), (.009, .005, .005), 4)
        m.tube(head, core, eye+v(.045, .007, -.02*s), eye+v(-.059, .026, .004*s), .01, .022, 6, FUR)
        for i in range(6):
            a = eye+v(-.02, .033-.02*i)
            pinion(head, a, a+v(-.278, .08-.041*i, .044*s), Z*s, .026,
                   (quill, down, ember if high else core), v(0, .034, .023*s))
        # Long trailing sickles with a hooked silhouette that clears the talons.
        start = v(-.15, .494, s*.052)
        train = m.bone('Train', 0, start, s)
        for i in range(8):
            a = start+v(.026, .016*i, .009*i*s)
            tip = v(-.619-.057*i, .085+.043*sin(i*4)+.017*i, s*(.015+.043*i))
            pinion(train, a, tip, Y+.83*s*Z, .081, (core, down, quill if high and i%3 else core),
                   v(-.058, -.082+.035*cos(i*4), .033*s))
            pinion(train, a, tip+v(-.115, .052, -.026*s), Z, .023, (down, ember, pale),
                   v(-.016, .053, .02*s), True)
        hip = v(-.009, .488, s*.109)
        knee = v(-.076-.084*s, .214, .146*s)
        foot = v(.034-.109*s, .061, .147*s)
        leg = m.bone('Talon', 0, hip, s)
        toe = m.bone('Toe', leg, knee, s)
        m.tube(leg, core, hip, knee, .094, .048, 8, FUR)
        for i in range(8):
            d = v(cos(tau*i/8), 0, sin(tau*i/8))
            pinion(leg, hip+.07*d, knee+.053*d-.044*Y, d, .044, (core, down, quill), d*.038)
        m.tube(toe, '935929', knee, foot, .029, .024, 7)
        m.tube(toe, '618589', knee-.022*Y, knee-.038*Y+.011*X, .031, .031, 7, TEAM)
        for i in (-1, 0, 1):
            joint = foot+v(.113-.032*abs(i), -.015, .062*i)
            m.tube(toe, 'ab713b', foot, joint, .024, .016, 5)
            m.spike(toe, SHADOW, joint, joint+v(.039, -.044, .017*i), .018, CLOTH)
        m.spike(toe, SHADOW, foot, foot+v(-.079, -.056), .021, CLOTH)

        # The fire bird folds its wings against its back. The reborn bird
        # spreads the same joints wide with a separate fan of flaming primaries.
        root = v(.121, .772, .139*s)
        if high:
            middle, hand = v(-.033, .841, .401*s), v(.053, 1.155, .641*s)
            flank, outer, top = v(-.352, .344, .187*s), v(-.59, .611, 1.089*s), v(.043, 1.561, 1.135*s)
            normal = unit(v(1, .25, s*.45))
        else:
            middle, hand = v(-.054, .767, .195*s), v(-.26, .652, .226*s)
            flank, outer, top = v(-.136, .455, .159*s), v(-.473, .271, .281*s), v(-.795, .393, .369*s)
            normal = unit(v(.022, .31, s))
        wing = m.bone('Wing', 0, root, s)
        elbow = m.bone('Forewing', wing, middle, s)
        wrist = m.bone('Fan', elbow, hand, s)
        m.tube(wing, down, root, middle, .081, .054, 7, FUR, blend(wing, elbow, .5))
        m.tube(elbow, quill, middle, hand, .061, .04, 7, FUR, blend(elbow, wrist, .5))
        fan = [m.bone('Primary', wrist, hand, i, 'left' if s < 0 else 'right') for i in (-1, 0, 1)]
        for i in range(14):
            t = i/13
            part = fan[min(2, i//5)]
            a = middle+(hand-middle)*(.2+.8*t)
            b = outer+(top-outer)*t+4*t*(1-t)*v(-.088, .066, s*(.241 if high else .054))
            b[1] += .021*cos(i*3)
            pinion(part, a, b, normal, .103 if high else .068, (core, quill, ember), normal*.049)
            pinion(part, .26*a+.74*b+.038*normal, b+v(-.093, .093*t-.046, s*.067), normal, .047,
                   (quill, ember, pale), v(-.011, .026, .013*s), True)
        for i in range(15):
            t = i/14
            a = root+(middle-root)*t+(hand-middle)*t*t
            b = flank+(outer-flank)*t-Y*(.106*4*t*(1-t))
            b += (top-outer)*.45*t**3
            skin = blend(wing, elbow, t) if t < .58 else blend(elbow, wrist, t)
            arch = normal*(.061+.021*sin(7*t))
            pinion(skin, a, b, normal, .079, (core, down, quill), arch*.6)
            for side in SIDES:
                end = .19*a+.81*b+.046*normal*side
                pinion(skin, a+.03*Y+.017*side*normal, end, normal*side, .072,
                       (core, quill, pale if high else down), side*arch)
                pinion(skin, a+.046*Y+.039*side*normal, .56*a+.44*end+.073*normal*side,
                       normal*side, .065, (down, quill, pale if high else quill), side*arch*.51)
    return m


def treant(name):
    ancient = name == 'ancient-treant'
    m = Skin(name, 3.64 if ancient else 3.12)
    bark, outer, root = ('47351d', 'a78752', '645939') if ancient else ('49382b', 'ad966e', '776957')
    moss = '6c7323' if ancient else '72713b'
    trunk = m.bone('Spine', 0, v(-.08, .516))
    crown = m.bone('Skull', trunk, v(.067, .877))
    canopy = m.bone('Plume', crown, v(.051, 1.029))

    def bough(bone, path, radii, n=5, paint=None, joints=None):
        # Sweep a twisted, fluted branch along successive tangent frames.
        # Let the ridges carry light down into the roots.
        first = len(m.xyz)
        for i, (p, r) in enumerate(zip(path, radii)):
            axis = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
            if not i:
                edge = X if abs(axis[0]) < .79 else Z
            edge = unit(edge-axis*np.dot(axis, edge))
            face = np.cross(axis, edge)
            for j in range(n):
                theta = j*tau/n+.27*i+.10*sin(j*13+i)
                d = edge*cos(theta)+face*sin(theta)
                rib = .76+.20*(j % 2)+.087*sin(i*2.9+j*14.1)
                shade = paint or (bark if j % 2 == 0 else outer if (j+i)%3 else root)
                m.point(joints[i] if joints else bone, p+r*rib*d, shade, 6)
            if i:
                m.join(first+(i-1)*n, n)
        last = len(m.xyz)-n
        for j in range(1, n-1):
            m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])

    def oak_leaves(p, count, radius, seed):
        # Low, broken layers of foliage around an exposed twig. The short
        # leaves at its centre form a crown above the longer hanging sprays.
        for j in range(count):
            angle = 2.4*j+seed
            d = v(cos(angle), 0, sin(angle))
            t = (j+.5)/count
            a = p+.03*d
            b = p+radius*((.35+.94*t)*d+(.72-.91*t+.17*sin(j*5))*Y)
            elbow = a+.48*(b-a)+.17*radius*Y
            side = np.cross(Y, d)*radius*(.29+.14*cos(j*7))
            colour = ('bac250', '87971c', '75801e', '959e2f', '515e17')[j%5] if ancient else (
                'a79f3c', '746c22', '8c9138', '8e842d', '66661a')[j%5]
            k = m.point(canopy, a, '37411c', 12)
            m.point(canopy, elbow-side, moss, 12)
            m.point(canopy, elbow+.12*radius*Y, colour, 12)
            m.point(canopy, elbow+side, colour, 12)
            m.point(canopy, b, colour, 12)
            m.tris.extend([(k, k+1, k+2), (k, k+2, k+3), (k+4, k+2, k+1), (k+4, k+3, k+2)])

    # A forward-leaning trunk. A hollow and a pair of small dark knots
    # suggest the face without breaking the uninterrupted bark.
    girth = 1.46 if ancient else 1
    spine = [v(-.048, .337), v(-.097, .466), v(-.068, .594), v(.019, .736),
             v(.078, .882), v(.093, .99), v(.034, 1.12)]
    widths = np.array([.182, .137, .111, .123, .135, .111, .083])*girth
    joints = [0, 0, trunk, trunk, blend(trunk, crown, .54), crown, crown]
    bough(trunk, spine, widths, 18, joints=joints)
    for i in range(11):
        points = []
        for j, p in enumerate(spine):
            a = i*tau/11 + .16*j+.16*sin(i*5+j*3)
            points.append(p+.79*widths[j]*v(cos(a), 0, sin(a)))
        bough(trunk, points, [.045, .032, .027, .036, .031, .027, .017], 5,
              moss if i%4 == 2 else outer if i%3 else root, joints)
    for s in SIDES:
        eye = v(.083+.102*girth, .922+.021*s, .047*girth*s)
        m.oval(crown, '241e14', eye, (.029, .039, .035), 5, 6)
        bough(crown, [eye-.068*s*Z+.026*Y, eye+.031*Y+.018*X, eye+.058*s*Z+.064*Y],
              [.023, .017, .015], paint=root)
        # Exposed, crooked roots reach forward from the weight-bearing knee.
        hip = v(-.042, .418, .099*s)
        knee = v(-.069-.184*s, .234+.026*s, .193*s)
        ankle = v(-.052-.239*s, .083, .243*s)
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        path = [hip+.048*Y, hip-.059*Y, .5*(hip+knee)+.041*X, knee, (ankle+knee)/2-.051*X,
                ankle, ankle-.066*Y]
        bough(leg, path, np.array([.108, .117, .079, .091, .069, .084, .101])*girth,
              10, joints=[0, leg, leg, shin, shin, foot, foot])
        for i in range(7):
            a = tau*i/7
            d = v(cos(a), 0, sin(a))
            tip = ankle+(.223+.081*sin(i*17))*d+v(.045, -.074)
            line = [hip+.072*girth*d, path[2]+.056*girth*d,
                    knee+.066*girth*d, path[4]+.072*girth*d,
                    ankle+.106*girth*d-.024*Y, tip-.043*d+.007*Y, tip]
            bough(shin, line, np.array([.034, .024, .031, .025, .039, .017, .004])*girth,
                  5, moss if i == 2 else None, [leg, leg, shin, shin, foot, foot, foot])
            if i % 2 == 1:
                twig = tip-.043*d+.007*Y
                m.spike(foot, root, twig, twig+.093*np.cross(Y,d)-.011*Y, .016, 6)

        # The long arm branches sag at the wrists and divide into hooked twigs.
        shoulder = v(.038, .861, .116*s)
        middle = v(-.057-.086*s, .665, .331*s)
        hand = v(.093-.171*s, .52+.033*s, .498*s)
        arm = m.bone('UpperArm', trunk, shoulder, s)
        elbow = m.bone('Elbow', arm, middle, s)
        fist = m.bone('Grip', elbow, hand, s)
        line = [shoulder, shoulder+.139*s*Z-.06*Y, middle,
                .54*middle+.46*hand+.039*Y, hand, hand-.052*Y+.028*X]
        radii = np.array([.092, .064, .052, .063, .054, .05])*(1.67 if ancient else 1)
        bones = [trunk, arm, elbow, elbow, fist, fist]
        bough(arm, line, radii, 9, joints=bones)
        for i in range(3 if ancient else 2):
            twist = [p+r*.74*v(cos(i*2+j*1.12), sin(i*2+j*1.12), s*.26)
                     for j, (p, r) in enumerate(zip(line, radii))]
            bough(arm, twist, [.034, .023, .018, .026, .019, .007], 5,
                  moss if i == 1 else outer, bones)
        m.vane(arm, line[1]-.06*X, line[1]+v(-.194, -.115, .063*s), .021, Z, FERN, ASH, TEAM, .6)
        for i in range(4):
            t = i-1.6
            p = hand+v(.02, -.03, .014*t)
            q = p+v(.059-.069*abs(t), -.105+.033*abs(t), .054*t)
            tip = q+v(-.043, -.109+.028*abs(t), -.012*t)
            bough(fist, [p, q, q+.57*(tip-q)+.029*X, tip],
                  np.array([.03, .023, .015, .003])*girth, 5)
            if i in (0, 3):
                m.spike(fist, outer, q, q+v(-.046, -.037, .028*t), .014, 6)
        bough(fist, [hand, hand+v(.108, -.037, -.043*s), hand+v(.13, -.112, -.064*s)],
              [.043, .027, .005])
        for i in range(3):
            start = line[1+i]
            end = start+v(-.093+.026*i, .146-.012*i, .105*s)
            bough(bones[i+1], [start, start+.075*s*Z+.054*Y, end], [.027, .017, .003], 4)
            m.spike(bones[i+1], outer, start+.075*s*Z+.054*Y,
                    end+.082*s*Z-.081*Y, .012, 6)

    # A few shoots on one side of the younger crown. Mature limbs spread
    # outwards under overlapping banks of leaves.
    for i in range(9):
        d = v(cos(i*tau/9), 0, sin(i*tau/9))
        side = np.cross(Y, d)
        origin = v(.061, .937+.06*cos(i*7))+.04*d
        bend = origin+.131*Y+.154*d+.04*side
        tip = bend+(.297 if ancient else .144)*d+(.079+.127*sin(i*7))*Y-.115*side
        high = tip+(.091+.047*cos(i*9))*Y+(.081 if ancient else .047)*side
        bough(canopy, [origin, bend, .47*bend+.53*tip+.041*side, tip, high],
              np.array([.071, .052, .033, .018, .004])*girth, 6)
        for j in SIDES:
            pivot = tip if j > 0 else bend
            end = pivot+.128*Y+.102*j*side+.026*d
            bough(canopy, [pivot, pivot+.066*Y+.084*j*side, end], [.023, .012, .002], 4)
            m.spike(canopy, outer, pivot+.066*Y+.084*j*side, end+.05*d-.11*Y, .012, 6)
            if not ancient:
                # The sapling's bare crown tapers into forked twigs.
                spur = end+.072*Y+.04*d-.051*j*side
                bough(canopy, [end-.013*Y, spur, spur+.044*Y+.085*d], [.011, .008, .002], 4)
                m.spike(canopy, outer, spur, spur+.061*Y+.056*j*side, .009, 6)
        if ancient or d[2] < -.25:
            oak_leaves(high, 17 if ancient else 9, .164 if ancient else .105, i)
            oak_leaves(tip, 12 if ancient else 8, .136 if ancient else .099, i+3)
        if ancient:
            oak_leaves(bend+.106*Y, 13, .16, i*.7)
    for p in m.xyz:
        p[1] = max(p[1], 0)
    return m
