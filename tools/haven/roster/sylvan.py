"""Sylvan. The same leaf-shaped steel and pale wood run from dancers to sky riders."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT,
                  LINEN, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, Skin, blend, unit, v)


PINE, FERN, JADE, MINT = '143d34', '42834b', '19966e', '9cffe2'
SILVER, ASH, HIDE, FAIR = 'badbe7', 'deb777', '60412d', 'eab490'


def model(name, detail=False):
    if name in ('moon-doe', 'unicorn', 'pegasus', 'silver-pegasus'):
        m = courser(name, detail)
    elif name in ('fire-bird', 'phoenix'):
        m = phoenix(name, detail)
    elif name in ('treant', 'ancient-treant'):
        m = treant(name, detail)
    else:
        m = woodland(name, detail)
    if detail:
        m.round_lofts()
        m.angle_normals = True
    return m


def woodland(name, detail):
    fey = name in ('pixie', 'sprite')
    goat = name in ('satyr', 'satyr-warrior')
    dance = name in ('blade-dancer', 'war-dancer')
    archer = name in ('hunter', 'arcane-archer')
    druid = name in ('druid', 'druid-elder')
    high = name in ('sprite', 'satyr-warrior', 'war-dancer', 'arcane-archer', 'druid-elder')
    m = Skin(name, .55 if fey else 1.36 if goat else 1.55, detail)
    chest = m.bone('Spine', 0, v(0, .55))
    seat = v(.018, -.025) if dance or goat else v(.009, -.017)
    head = m.bone('Skull', chest, v(.02, .954)+seat)
    skin = 'b88465' if goat else 'ce9069' if dance else 'efb591'
    trim = 'd9d3ba' if archer and high else 'c89a55' if high or fey else 'b39063'
    coat = {'pixie': '49611e', 'sprite': '7885a1', 'satyr': skin, 'satyr-warrior': '594734',
            'hunter': '87694b', 'arcane-archer': '505631', 'blade-dancer': '474337',
            'war-dancer': '283328', 'druid': '76573d', 'druid-elder': '243c2b'}[name]
    breadth = .114 if fey else .128 if name == 'hunter' else .175 if goat else .148
    raw = goat and not high
    waist = .059 if fey else .083 if raw or dance else .089
    torso = [(v(-.015, .475), waist+.029, .116 if fey else .133, coat, 0),
             (v(0, .562), waist+.014, .119),
             (v(0, .635), waist, .083 if fey else .099),
             (v(.003, .714), waist+.007, breadth*.79),
             (v(.012, .784), waist+.022, breadth*.91),
             (v(.016, .830), waist+.025, breadth),
             (v(.008, .877), waist+.011, breadth*.97),
             (v(.004, .925), waist*.74, .087)]
    if detail and raw:
        # Model the linea alba and obliques within one continuous abdominal wall.
        from .sylvan_detail import abdomen
        abdomen(m, chest, torso)
    elif detail and fey:
        # A low bodice leaves a continuous curved sweep from shoulder to throat.
        m.loft(chest,coat,torso[:-2]+[(v(.013,.855),.083,.112),
                                     (v(.011,.862),.08,.109,trim)],32,CLOTH)
    else:
        m.loft(chest, coat, torso, 28 if detail else 12, 10 if raw else 7 if archer or dance else CLOTH)
    if detail and fey:
        m.loft(chest,skin,[(v(.011,.842),.076,.103),(v(.008,.864),.071,.111),
                           (v(.004,.884),.059,.119),(v(.004,.896),.051,.109),
                           (v(.006,.908),.044,.072),(v(.01,.921),.037,.044),
                           (v(.017,.944),.031,.029),(v(.026,.967),.029,.026),
                           (v(.034,.988),.032,.029),(v(.037,1.009),.033,.034)],36,10,smooth=4)
    elif detail:
        r = .031 if name=='hunter' else .044 if goat else .038
        m.loft(chest,skin,[(v(.004,.89),.061,.083),(v(.009,.919),r*1.25,r*1.37),
                           (v(.015,.944),r,r),(v(.022,.965),r*.96,r*.92),
                           (v(.026,1.026)+seat,r*1.12,r)],24,10,smooth=3)
    else:
        m.loft(chest, skin, [(v(.006,.89),.061, .087), (v(.022,.939),.04,.037),
                             (v(.03,1.008)+seat,.038,.036)], 8,10)
    if not fey:
        m.loft(0, '523722', [(v(0, .542), waist+.031, .14, trim),
                             (v(0, .551), waist+.033, .141), (v(0, .591), waist+.019, .123)], 10, 7)
        m.tube(0, trim, v(.088, .562), v(waist+.044, .562), .032, .027, 6, METAL)
    # Restrict heraldry to a narrow strip at the back below the shoulder blades.
    m.vane(0, v(-.079, .573), v(-.145, .407), .05, -X, JADE, JADE, TEAM, .41)
    def leaf(joint, root, point, normal, width, body, edging, mat=CLOTH, curve=.009):
        if detail:
            from .sylvan_detail import leaf_panel
            return leaf_panel(m, joint, root, point, normal, width, body, edging, mat, curve)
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
        if raw and not detail:
            # Sculpt each pectoral into the ribs with a short tapered undercut.
            m.loft(chest, skin, [(v(.082,.768,.054*s),.024,.042,'8b563e'),
                                 (v(.081,.787,.066*s),.049,.073),
                                 (v(.073,.825,.074*s),.063,.075,'cd9975'),
                                 (v(.062,.865,.078*s),.042,.059),
                                 (v(.038,.886,.090*s),.027,.036)], 9, 10)
            for i in range(3):
                p = v(.096-.009*i, .745-.049*i, s*.033)
                m.oval(chest, 'c08c69', p,(.021,.034,.033), 7, 10)
                m.vane(chest, p+v(.004,-.043,.009*s),
                       p+v(-.034,.024,.077*s),.016,X,'8d5d45','b4815d',10,.48)
        elif not druid and not raw:
            leaf(chest, v(.018, .911, s*breadth*.72), v(waist+.037, .705, -.022*s),
                 X, .032,coat,trim,7,.039)
            for k in range(4 if fey or goat else 3):
                start = v(.024,.863-.053*k,s*breadth*(.99-.067*k))
                tip = v(waist+.044-.011*k, .784-.057*k, -.012*s)
                leaf(chest,start,tip,unit(X+.55*s*Z),.041,coat,trim,
                     METAL if high and not archer else 7,.024)
        if dance or druid or (high and goat):
            # Diagonal overlapping waist wraps tuck beneath the central clasp.
            for i in range(3):
                leaf(chest,v(.031,.71-.046*i,s*.105),v(.127,.61-.023*i,-.023*s),
                     X,.027,coat,trim,7,.035)
    if fey:
        petals = 14 if detail else 10
        for i in range(petals):
            for k in range(3):
                a = (i+.5*(k%2))*tau/petals
                d = v(cos(a), 0, sin(a))
                tip = v(-.018,.38+.05*k+.017*(i%2)) + (.169-.009*k)*d
                colour = ('93a3b8','adbedd','858dac')[k] if high else ('a34d4b','bd6350','526e25')[k]
                if detail:
                    tip += (.027*sin(3.1*i+2*k)-.01)*Y+.015*np.cross(d,Y)
                    tip += (.018+.007*cos(6*a))*d
                leaf(0,v(-.009,.489+.048*k)+(.121-.008*k)*d,tip,d,.045 if detail else .057,colour,trim,
                     METAL if high else CLOTH,.011)
        gossamer(m, chest, high)
    elif druid:
        m.loft(0, '755a3e', [(v(-.043, .048), .245, .226, trim), (v(-.041, .066), .242, .225),
                            (v(-.025, .24), .203, .20), (v(0, .451), .164, .164),
                            (v(0, .585), .115, .142)], 20, folds=.19)
        for s in SIDES:
            leaf(0,v(.102,.586,.031*s),v(.213,.079+.019*s,.107*s),X,.074,coat,trim,curve=.035)
            m.tube(0, trim, v(.113,.571,.024*s), v(.193,.189,.086*s), .009, n=4)
            if high:
                for i in range(5):
                    off = v(.112+.018*i,.558-.074*i,.033*s)
                    leaf(0,off,off+v(.029,-.067,.049*s),X,.012,GOLD,trim,METAL)
    else:
        # A split coat follows the legs. Long side panels trail behind the
        # archers and the hem rises above the bent knee of a dancer.
        fabric = '50632e' if archer else '584837' if raw else coat
        for i in range(10):
            a = i*tau/10
            x,z = cos(a),sin(a)
            d = v(x,0,z)
            low = .213 if archer else .291 if not goat else .344
            if archer:
                low -= .107*abs(z)
            hem = v(.176*x-.109*z-.01,low+.063*(i%2),(.293 if dance and high else .208)*z)
            leaf(0,v(.119*x,.553,.139*z),hem,d,.078,fabric,trim,7,.024)
            if not raw:
                leaf(0,v(.127*x,.56,.14*z),hem*.58+v(.045*x,.205,.048*z),
                     d,.065,coat,trim,7,.018)
        if dance and high:
            scarf = m.bone('Pennon', 0, v(-.084, .55))
            for s in SIDES:
                m.vane(scarf, v(-.069,.55), v(-.514,.334+.099*s,.163*s), .078,
                       Z, PINE, '496134', bend=.86)
    if archer or goat and high or druid:
        cloak = m.bone('Mantle', chest, v(-.071, .911))
        green = '576e2f' if archer and not high else '4e5034' if druid and not high else '304529'
        if detail:
            from .sylvan_detail import shoulder_wrap
            shoulder_wrap(m,chest,green,trim,high,druid,archer)
        elif not archer:
            # Shoulder wrap tapers toward the throat, exposing the undercoat.
            fur = druid and high
            mantle = '6b4631' if fur else green
            for s in SIDES:
                for j in range(10):
                    a = .24+.32*j
                    root = v(.108*cos(a), .955-.035*cos(a), .117*s*sin(a))
                    hem = v(.176*cos(a), .712+.131*cos(a)-.028*(j%2), .254*s*sin(a))
                    start = len(m.xyz)
                    for t in (0, .053, .55, 1):
                        p = hem*(1-t)+root*t+sin(t*3.14)*v(.032*cos(a), .049, .045*s*sin(a))
                        m.point(chest,p,trim if t==.053 else mantle,FUR if fur else CLOTH)
                    if j:
                        for k in range(start, start+3):
                            m.tris.extend([(k-4,k,k+1),(k-4,k+1,k-3)] if s<0 else
                                          [(k-4,k+1,k),(k-4,k-3,k+1)])
                    if fur and j%2:
                        leaf(chest,root,hem-.057*Y,unit(v(cos(a),.3,s*sin(a))),
                             .069,HIDE,BOOT,FUR,.052)
                m.tube(chest,trim,v(.103,.872,.085*s),v(.148,.87,.088*s),.029,.025,6,METAL)
        if archer and not detail:
            for s in SIDES:
                leaf(cloak,v(-.04,.927,s*.079),v(-.129,.565,s*.232),s*Z,.105,green,trim,curve=.028)
                leaf(cloak,v(-.049,.896,s*.133),v(-.173,.297,s*.182),s*Z,.09,green,trim,curve=.02)
        from .sylvan_detail import FIELD_HEMS, field_cloak, mantle
        if detail:
            mantle(m, cloak, green, trim, high, druid)
        for i in range(0 if detail else 17):
            u = i/8-1
            hem = .048+.122*u*u+.035*sin(11*u)
            start = len(m.xyz)
            for t in (0, .031, .088, .44, .75, 1):
                fold = .023*cos(i*tau/3 + 1.4*t)
                p = v(-.113-(.265-.44*u*u)*(1-t)**1.39+fold+.142*t*u*u,
                      hem+t*(.938-hem), u*(.322-.171*t+fold))
                if m.name in FIELD_HEMS:
                    p = field_cloak(m.name,u,t)
                edge = t == .031 or i in (0,16)
                idx = m.point(cloak,p,GOLD if high and druid and edge else trim if edge else green,CLOTH)
                m.colours[idx] *= .77 + fold*9
            if i:
                for j in range(start,start+5):
                    m.tris.extend([(j-6,j,j+1),(j-6,j+1,j-5)])
    if detail:
        from .sylvan_detail import dress_torso
        dress_torso(m, chest, waist, breadth, coat, trim, high, raw, fey, druid)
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
            shoulder = .127 if fey else .18 if goat else .148
            a = v(0, .868, shoulder*s*.94)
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
                    b = v(-.083*s, .701, .254*s)
                    h = v(.157-.069*s, .576+.046*s, .293*s)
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
                from .sylvan_detail import blade_axis
                direction = blade_axis(s, high)
                sabre(m, grip, h, direction, .595 if high else .49, trim)
            if goat:
                satyr_gear(m, chest, grip, h, s, high)
    if detail:
        from .sylvan_detail import proportions
        proportions(m, goat, fey, druid, dance)
    return m


def hind(m, s, goat):
    fey = m.name in ('pixie', 'sprite')
    druid = m.name in ('druid', 'druid-elder')
    war = m.name == 'war-dancer'
    stance = .206 if war else .18 if not fey else .041
    stride = .124 if war else .029 if fey else .121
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
    if m.detail:
        from .sylvan_detail import leg
        return leg(m, thigh, shin, foot, hip, knee, ankle, s, goat, fey, druid)
    if druid:
        m.tube(thigh, HIDE, hip, ankle, .052, .034, 6, 7, tip=shin)
    else:
        paint = '765742' if goat else 'ebb18a' if fey else '433a33'
        heel = .57*knee+.43*ankle-(.108 if goat else .018)*X
        r = .092 if goat else .052 if fey else .067
        m.loft(thigh, paint, [(knee-.019*Y, r*.59,r*.63,paint,blend(thigh,shin,.43)),
                              (knee+.057*Y, r*.83, r*.81), (.76*hip+.24*knee, r*1.12,r),
                              (hip+.034*Y, r, r)], 7,FUR if goat else 10 if fey else 7)
        leather = '40352a' if war or m.name=='blade-dancer' else '75553a'
        m.loft(shin, paint if fey or goat else leather, [(ankle-.007*Y, .024 if fey else .033, .022 if fey else .029),
                         (ankle*.64+heel*.36, .029 if fey else .036, .026 if fey else .033),
                         (heel, .037 if fey else .049, .033 if fey else .044),
                         (.63*knee+.37*heel, r*.79,r*.78), (knee+.021*Y, r*.66,r*.68)], 7,
                         FUR if goat else 10 if fey else 7)
        m.oval(shin,paint,knee,(r*.67,r*.76,r*.65),5 if not fey else 7,FUR if goat else 10 if fey else 7)
    if goat:
        for i in SIDES:
            m.loft(foot, BOOT, [(ankle+v(.034, -.078, .029*i), .079, .027, SHADOW),
                                (ankle+v(.032, -.055, .029*i), .075, .029),
                                (ankle+.017*i*Z, .04, .024)], 5,7)
            m.vane(thigh, hip+.03*s*Z, knee+v(.022*i, -.075, .06*s), .061, s*Z, BOOT, HIDE, FUR)
    elif fey:
        m.loft(foot, 'e8ae89', [(ankle+v(.023,-.081),.013,.018), (ankle+v(.012,-.065),.016,.021),
                                 (ankle-.029*Y,.022,.021), (ankle+.01*Y,.024,.022)], 7,10)
    else:
        m.loft(foot, HIDE, [(ankle+v(.042,-.059),.096,.04,BOOT), (ankle+v(.042,-.043),.096,.043),
                            (ankle+v(.038,-.027),.091,.042), (ankle+.019*Y,.038,.033)],7,7)
        if not druid:
            m.tube(shin, '907555', .72*knee+.28*ankle, .79*knee+.21*ankle, .054, .057,6,7)
            m.vane(shin, ankle+.045*X,knee+.048*X,.042,X,BOOT,BRONZE,METAL,.34)
            for i in range(3 if war or m.name=='blade-dancer' else 2):
                p = ankle+(knee-ankle)*(.28+.223*i)+.044*s*Z
                m.vane(shin,p-.046*X,p+.039*X+.048*Y,.011,s*Z,BOOT,'b99569',7,.39)


def face(m, head, high, goat, fey, dance, druid):
    from .sylvan_heads import sculpt
    sculpt(m, head, high, goat, fey, dance, druid)


def sleeve(m, arm, fore, grip, a, b, hand, cloth, trim, open_palm, dance, high):
    s = 1 if a[2] > 0 else -1
    fey = m.name in ('pixie', 'sprite')
    druid = m.name in ('druid', 'druid-elder')
    archer = m.name in ('hunter', 'arcane-archer')
    satyr = m.name in ('satyr','satyr-warrior')
    width = .032 if fey else .079 if druid else .067 if satyr else .051
    d, f = unit(b-a), unit(hand-b)
    mat = CLOTH if druid or archer else 10
    cloth = '485932' if archer and high else '886846' if archer else cloth
    hinge = blend(arm, fore, .46)
    if m.detail:
        from .sylvan_relief import sleeve as fitted
        fitted(m,arm,fore,grip,a,b,hand,cloth,trim,width,fey,archer,druid)
    else:
        m.loft(arm, cloth, [(a-.043*d,width*.48,width*.48),(a-.017*d,width*.94,width*.94),
                        (a+.014*d,width,width),
                        (a*.7+b*.3,width*.78,width*.82),
                        (a*.45+b*.55+.007*X,width*.92,width*.94),(b+.01*d,width*.59,width*.65,cloth,hinge)],
           6 if archer or druid else 8, mat, d, Z)
    wrist = b+(hand-b)*.8
    if druid and not m.detail:
        drop = .09*Y
        m.loft(fore, cloth, [(b-.037*f, .06, .07,cloth,hinge), (b+.024*f, .077,.086),
                              (.39*b+.61*wrist-.6*drop,.084,.093), (wrist-drop, .089, .129,trim),
                              (wrist+.024*f-drop,.081,.12), (wrist-drop-.012*f,.066,.09,BOOT)],
               8, CLOTH, f, Z,.14)
        m.tube(fore, SKIN, wrist-.103*f,hand,.035,.025,6,10,tip=grip)
    elif not m.detail:
        paint = cloth if fey or m.name == 'satyr' else '68503d' if archer else HIDE
        m.loft(fore, paint, [(b-.029*f, width*.56,width*.65,cloth,hinge), (b+.035*f,width*.8,width*.76),
                              (wrist,width*.52,width*.54),(hand,width*.45,width*.45,paint,grip)],
               6 if archer else 7, 10 if paint == cloth else 7, f,Z)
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
        for i in range(3):
            root = a+v(.027, .09-.024*i, -.073*s)
            m.vane(arm,root,a+v(-.026-.018*i, .004-.033*i, .088*s),
                   .102, Y+Z*s, '786d5c', trim, METAL, .37)
    paint = FAIR if fey or archer else SKIN
    if m.detail:
        from .sylvan_detail import arm_and_hand
        return arm_and_hand(m, arm, fore, grip, a, b, hand, cloth, trim, open_palm, dance, high, width)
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
                           (hand+.038*Y,.025,.023)],5,10)
        for i in range(4 if not satyr else 3):
            q = hand+v(.022,.027-.016*i,s*.017)
            m.tube(grip,paint,q,q+v(.009,-.007,-s*.035),.01,.007,3,10)
        m.tube(grip,paint,hand+.028*Y,hand+.031*X,.015,.008,3,10)


def sabre(m, grip, hand, axis, length, trim):
    if m.detail:
        from .sylvan_detail import blade
        return blade(m, grip, hand, axis, length, trim)
    # Tapered cross-section. The inlaid spine follows the blade's recurved cutting edge.
    up = unit(np.cross(Z, axis))
    hilt = hand+.099*axis
    m.tube(grip, BOOT, hand-.105*axis, hilt, .022, n=6)
    m.tube(grip, trim, hand-.121*axis, hand-.086*axis, .027, .031, 6, METAL)
    m.tube(grip, trim, hilt-.089*up, hilt+.089*up, .013, .018, 6, METAL)
    m.oval(grip, BRONZE, hilt, (.031, .031, .022), 6, METAL)
    m.loft(grip, SILVER, [(hilt, .024, .009), (hilt+axis*length*.33-up*.01, .022, .009),
                          (hilt+axis*length*.64-up*.006, .023, .009),
                          (hilt+axis*length*.79+up*.002, .021, .009, PALE),
                          (hilt+axis*length*.935+up*.027, .013, .006, PALE),
                          (hilt+axis*length+up*.058, .002, .003, IVORY)],
           4, METAL, axis, up)
    for i in range(2):
        p = hand + axis*(.152*i-.085)
        m.tube(grip, trim, p, p+axis*.009, .023, .024, 5, METAL)
    if m.name == 'war-dancer':
        for s in SIDES:
            m.vane(grip, hilt+.009*s*Z, hilt+axis*length*.81+up*.004+s*.009*Z, .008,
                   Z*s, GOLD, EDGE, METAL)


def satyr_gear(m, chest, grip, h, s, high):
    if m.detail:
        from .sylvan_detail import satyr_weapon
        return satyr_weapon(m, chest, grip, h, s, high)
    if s == -1:
        if high:
            normal = unit(X-.14*Z)
            mid = h+.088*normal
            m.tube(grip, BRONZE, h+.048*normal, mid, .19, .201, 12, METAL)
            m.tube(grip, HIDE, mid, mid+.024*normal, .18, .176, 12, 6)
            m.tube(grip, GOLD, mid, mid+.062*normal, .081, .046, 8, METAL)
            for i in range(6):
                d = Y*cos(tau*i/6)+np.cross(normal, Y)*sin(tau*i/6)
                m.spike(grip, BRONZE, mid+.025*normal+.13*d, mid+.039*normal+.13*d, .018)
            m.tube(grip,'957142',mid+.023*normal,mid+.037*normal,.073,.064,8,METAL)
        return
    axis = unit(X-.49*Y)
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
        m.loft(grip, '63432c', [(end-.109*axis, .024, .023), (end, .044, .041),
                              (end+.125*axis, .058, .053), (end+.169*axis, .044, .043, '95754e')],
               9, 6, axis, Z, .12)
        for i in range(6):
            d = Z*cos(i*tau/6)+np.cross(axis, Z)*sin(i*tau/6)
            knot = end+axis*(.031+.087*(i % 2))
            m.tube(grip, HIDE, knot+.027*d, knot+.069*d+.014*axis, .021, .015, 5,6)
        for s in SIDES:
            for i in range(5):
                root = v(-.039-.014*i,.834+.032*i,.133*s)
                m.vane(chest,root,root+v(-.102,-.087,.009*s),.029,s*Z,HIDE,BOOT,FUR,.44)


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
        if m.detail:
            from .sylvan_detail import bow_limb
            bow_limb(m, bow, nock, string, centre, curve, bend, tip, axis, up*s, high)
            continue
        m.loft(bow, WOOD, [(centre, .015, .014), (centre+.083*s*up, .013, .014),
                           (curve-.099*s*up+.026*axis, .024, .016), (curve+.021*axis, .022, .016),
                           (.5*(curve+bend)+.031*axis, .015, .011, ASH),
                           (bend-.044*s*up, .013, .009, trim), (bend-.018*axis, .012, .009, ASH),
                           (tip, .007, .005, trim)], 5, 6, up*s, axis)
        m.tube(bow, trim, curve+.021*axis, curve+.021*axis+.026*s*up, .029, .028, 6, METAL)
        m.tube(bow, LINEN, tip, string, .0025, n=4, tip=nock)
    m.tube(bow, HIDE, centre-.102*up, centre+.044*up, .028, n=7)
    muzzle = centre+.037*axis+.03*up
    m.bone('Grip', bow, muzzle, label='muzzle')
    if high:
        m.vane(bow, muzzle-.059*axis, muzzle+.046*axis, .031, Z, JADE, MINT, LIGHT)
    base, lip = v(-.079, .385, .181), v(-.274, .712, .193)
    if m.detail:
        from .sylvan_detail import quiver
        return quiver(m, bow, centre, up, base, lip, trim, high)
    m.tube(0, HIDE, base, lip, .052, .063, 8)
    m.tube(0, trim, lip-.017*Y, lip+.011*Y, .076, .075, 7, METAL)
    for i in range(-1, 2):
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
           (crown-.171*axis+.026*X,.026,.023),(crown,.032,.031)], 8,6,axis,Z,.18)
    m.tube(grip, GOLD if high else HIDE, crown-.083*axis, crown, .039, .05, 7, METAL)
    width = .081 if high else .052
    m.loft(grip, 'c3d6ff' if high else 'a7cb58', [(crown, .017, .018, JADE),
                                            (tip, width, width), (tip+1.6*width*axis, .005, .006)],
           6, LIGHT, axis, Z)
    m.bone('Grip', grip, tip, label='muzzle')
    if m.detail:
        from .sylvan_detail import totem
        totem(m, grip, hand, axis, crown, tip, high)
    if not high:
        for i in range(4):
            d = X*cos(tau*i/4)+Z*sin(tau*i/4)
            m.loft(grip,WOOD,[(crown-.212*Y+.018*d,.009,.009),
                              (crown-.095*Y+.053*d,.014,.014),(crown+.048*d,.018,.016),
                              (tip+.069*d,.01,.011,BRONZE),
                              (tip+.034*Y+.051*d,.003,.003,ASH)],5,6,Y,d)
            m.vane(grip,tip+.049*d,tip+.072*Y+.027*d,.024,d,WOOD,ASH,6)
    else:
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
        edge = '302236' if high else '6b5521'
        web = ['302740','584878','657696','504887'] if high else ['22432d','385b3d','284639','475637']
        for upper in (True, False):
            joint = wing if upper else lower
            axis = v(-.41,.684,.408*s) if upper else v(-.446,-.799,.345*s)
            width = (.218 if upper else .183) if high else .102
            across = unit(np.cross(v(.65,0,.79*s),axis))*s
            normal = unit(np.cross(axis,across))
            if m.detail:
                from .sylvan_detail import membrane
                membrane(m, joint, high, upper, root, axis, width, across, normal, edge)
                continue
            # The second pair sweeps back below a narrow waist at the thorax.
            count = 14
            root_id = len(m.xyz)
            for i in range(count+1):
                u = i/count
                span = width * (.014 + sin(u*tau*.5)**.86) * (1 if upper else 1.0-.67*u)
                p = root+axis*u + across*((.069 if upper else -.105)*sin(tau*.5*u)) + normal*.05*sin(tau*.5*u)
                start = len(m.xyz)
                for j, t in enumerate((-1,-.77,0,.71,1)):
                    scallop = .80 if high and i%2 and j==4 else 1
                    paint = edge if abs(t)==1 else 'ca9745' if j==3 and i%2 else web[(i//2+j)%4]
                    idx = m.point(joint,p+across*t*span*scallop + normal*(.01-.024*t*t),paint,CLOTH)
                    m.finish[idx] = (9, .5+.5*t, u)
                if i:
                    for j in range(start,start+4):
                        m.tris.extend([(j-5,j-4,j),(j-4,j+1,j)])
            for i in range(3,count,2):
                start = root_id + 5*i
                a = m.xyz[start-9] + normal*.004
                m.vane(joint, a, m.xyz[start+4], .008, normal,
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


def courser(name, detail):
    deer = name == 'moon-doe'
    mounted = name in ('pegasus', 'silver-pegasus')
    silver = name == 'silver-pegasus'
    coat = 'b7c7d9' if deer else 'dedce2' if silver else 'd9d2c9' if mounted else 'f2ede8'
    m = Skin(name, 1.63 if deer else 1.94, detail)
    # A high croup, tucked flank, long rib cage and muscle over each shoulder.
    stations = [(-.43, .551, .067, .071), (-.366, .557, .119, .108),
                (-.29, .551, .124, .117), (-.167, .552, .098, .103),
                (-.05, .534, .106, .115), (.107, .513, .142, .128),
                (.216, .528, .159, .133), (.327, .553, .091, .088)] if deer else [
                (-.496, .542, .065, .087), (-.438, .52, .154, .143),
                (-.341, .524, .181, .156), (-.224, .52, .161, .151),
                (-.131, .495, .156, .158), (.015, .474, .175, .177),
                (.14, .488, .194, .181), (.233, .516, .184, .17),
                (.343, .532, .137, .142), (.397, .553, .074, .089)]
    m.loft(0, coat, [(v(x, y), ry, rz) for x, y, ry, rz in stations],
           36 if detail else 12 if mounted else 20, FUR, X, Y, smooth=4 if detail else 1)
    for s in SIDES:
        for front in (False, True):
            courser_leg(m, coat, front, s, deer, mounted, silver)
    tail = m.bone('Tail', 0, v(-.403, .623))
    neck = m.bone('Neck' if mounted else 'Ram', 0, v(.226, .534))
    w = .71 if deer else .92 if mounted else .96
    # The crest arches past the throatlatch. Ink the underside of the neck.
    m.loft(neck, coat, [(v(.202, .423), .101, .097, coat, 0), (v(.228, .569), .173, .156),
                        (v(.228, .668), .196*w, .14*w),
                        (v(.252, .764), .158*w, .11*w),
                        (v(.276, .865), .129*w, .092*w),
                        (v(.321, .962), .105*w, .081*w),
                        (v(.394, 1.021), .064*w, .063*w)], 32 if detail else 12 if mounted else 18, FUR)
    head = m.bone('Rein', neck, v(.393, .959))
    nose = v(.626, .926) if deer else v(.632, .778) if mounted else v(.654, .81)
    eye = v(.49, .972)
    muzzle = unit(nose - eye)
    nose_colour = '403f4c' if deer else '706665'
    m.loft(head, coat, [(v(.341, .986), .059*w, .058*w),
                        (v(.391, .97), .094*w, .108*w),
                        (v(.437, .943), .098*w, .105*w),
                        (eye-.036*Y, .088*w, .087*w),
                        (.7*eye+.3*nose-.019*Y, .07*w, .065*w),
                        (.35*eye+.65*nose, .055*w, .048*w),
                        (nose-.036*muzzle, .057*w, .054*w, 'a8afc2' if deer else 'bcb4ae'),
                        (nose, .059*w, .051*w, nose_colour),
                        (nose+.032*w*muzzle, .042*w, .033*w, nose_colour)],
           32 if detail else 10 if mounted else 16, FUR, muzzle, Z, smooth=4 if detail else 1)
    jaw = m.bone('Jaw', head, v(.434, .889))
    if detail:
        from .sylvan_beasts import features
        features(m, neck, head, jaw, eye, nose, coat, w, mounted, deer, silver)
    m.loft(jaw, coat, [(v(.393, .894), .058*w, .05*w),
                       (.69*eye+.31*nose+v(-.057, -.071)*w, .069*w, .049*w),
                       (nose+v(-.031, -.039)*w, .043*w, .024*w, '685d60'),
                       (nose+v(-.011, -.041)*w, .036*w, .017*w, '473937')], 8, FUR, muzzle, Z)
    for s in SIDES:
        ear = v(.393, 1.003, .047*s)
        apex = ear+v(-.08, .125, .146*s) if deer else ear+v(.014, .113, .041*s)
        if detail:
            if not mounted:
                m.vane(neck, v(.341, .961, .058*s), v(.136, .696, .102*s),
                       .016, s*Z, SILVER, PALE, TEAM)
            continue
        m.vane(head, ear, apex, .056 if deer else .033, X, coat, PALE, FUR, .58)
        m.vane(head, ear+.019*X, apex+.057*(ear-apex), .033 if deer else .018,
               X, '534850', 'b79e96', FUR, .51)
        p = eye+v(-.011, -.003, .08*s*w)
        m.oval(head, '58473d', p, (.026, .019, .011), 6, FUR)
        m.oval(head, '180f10', p+.008*w*s*Z, (.02, .014, .009), 6)
        m.oval(head, IVORY, p+v(.005, .006, .016*w*s), (.004, .004, .003), 4, LIGHT)
        m.vane(head, p+v(-.046, .003, .014*s), p+v(.037, .017, -.009*s),
               .014, s*Z, '685955', coat, FUR, .69)
        m.oval(head, SHADOW, nose+v(.013, .013, .053*s)*w, (.013*w, .017*w, .007*w), 6)
        if not mounted:
            # Short luminous rim on the cheek, brow and bridge of the nose.
            m.vane(head, p+v(-.05, -.042, .01*s)*w, nose+v(-.024, .012, .049*s)*w,
                   .012*w, s*Z, '939bb3' if deer else 'bdaca0', PALE, FUR, .36)
            for i in range(3):
                a = v(.418-.016*i, 1.012, .012*s*i)
                m.vane(head, a, a+v(.076-.023*i, -.061-.021*i, s*.034),
                       .018, X, PALE, coat, FUR, .72)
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
    if name == 'unicorn' and not detail:
        base = v(.488, 1.004)
        axis = unit(v(.76, 1))
        m.spike(head, EDGE, base, base+.422*axis, .028, METAL, 12)
        # One continuous raised helical ridge, tapering into the tip.
        rings = []
        for i in range(74):
            radial = Z*cos(i*.61)+np.cross(axis, Z)*sin(i*.61)
            r = .0064*(1-i/79)
            rings.append((base+i*.00563*axis+4.1*r*radial, r, r, 'c69656' if i%3 else EDGE))
        m.loft(head, GOLD, rings, 6, METAL, axis, Z)
    if mounted:
        m.tube(head, HIDE, nose-.066*muzzle, nose-.046*muzzle, .061, .061, 9, 7)
        rider(m, head, nose, silver)
        pegasus_wings(m, silver)
    if detail:
        from .sylvan_beasts import conformation
        conformation(m, deer, mounted)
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
    if m.detail:
        from .sylvan_beasts import courser_leg_detail
        return courser_leg_detail(m, leg, hock, hip, knee, ankle, coat, s, front, deer, raised, silver)
    n = 8 if mounted else 12
    w = .59 if deer else 1
    muscle = (.53*hip+.47*knee)+X*(-.023 if front else .078)
    colour = '77788b' if deer else 'a89c95'
    m.loft(leg, coat, [(knee, .042*w, .043*w, coat, hock),
                       (.68*knee+.32*muscle, .05*w, .048*w),
                       (muscle, (.074 if front else .099)*w, .067*w),
                       (hip-.068*Y, (.107 if front else .129)*w, .084*w),
                       (hip+.013*Y, (.108 if front else .139)*w, .086*w),
                       (hip+v(-.042 if front else -.017, .11), .084*w, .051*w),
                       (hip+v(-.062 if front else .012, .144, -.049*s), .048*w, .043*w)],
           n, FUR, hip-knee, X)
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
        for i in range(8):
            a = tau*i/8
            base = ankle+v(.033*cos(a), .04+.01*cos(3*a), .031*sin(a))
            m.vane(hock, base, base+v(.017*cos(a)-.012, -.064+.012*cos(3*a), .013*sin(a)),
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
    points = [p+x for x in (v(0, 0), v(-.003, .068, .089*s), v(-.017, .117, .177*s),
                             v(-.026, .193, .208*s), v(-.017, .274, .182*s),
                             v(.013, .337, .078*s))]
    rings = []
    for i in range(21):
        t = i/20
        r = .001+.021*(1-t**3)
        rings.append((sample(points, t), r, r, 'aca191' if i < 7 else PALE))
    m.loft(bone, PALE, rings, 9, FUR)
    for t, d in ((.28, v(.028, .077, -.018*s)), (.43, v(-.025, .049, .064*s))):
        q = sample(points, t)
        m.loft(bone, SILVER, [(q, .016, .016), (q+.33*d, .011, .011),
                              (q+d, .002, .002, IVORY)], 8, FUR)


def mane_and_tail(m, coat, neck, tail, deer, mounted):
    # Curved ribbons with a folded ridge catch light on either side of the animal.
    def strand(bone, nodes, radius, normal, moon=False):
        if m.detail:
            from .sylvan_beasts import mane
            return mane(m, bone, nodes, radius, normal, moon, mounted)
        from wings import sample
        steps = 4 if mounted else 9
        start = len(m.xyz)
        for i in range(steps+1):
            t = i/steps
            p = sample(nodes, t)
            along = sample(nodes, min(1, t+.04)) - sample(nodes, max(0, t-.04))
            across = unit(np.cross(normal, along))
            w = radius*(.021+(.64+sin(t*3.1))*(1-t**1.45))
            m.point(bone, p-across*w, '8595b0' if moon else 'a4978a', FUR)
            m.point(bone, p+normal*w*.29, 'def4ff' if moon else 'fffdf6', FUR)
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
        end = c+v(.054*cos(i*4), -.193+.06*u, .013)
        if deer:
            b = a+v(-.126, .065*u+.012*cos(i), .057*u)
            c = b+v(-.104, -.147+.091*u, -.048*u)
            end = c+v(-.142+.058*cos(2*i), -.103+.087*u, .039*u)
        strand(tail, [a, b, c, end], .033 if not deer else .021, v(0, .08, 1), deer)
    for s in SIDES:
        for i in range(6 if mounted else 7):
            a = v(.408-.021*i, 1.018-.028*i, .027*s)
            b = a+v(-.09, .038-.011*i, .033*s)
            c = b+v(-.082+.007*i, -.062-.011*i, .019*s)
            end = c+v(-.053+.008*i, -.142-.021*sin(2*i), .017*s)
            if deer:
                b = a+v(-.164, -.157+.03*sin(i), .039*s)
                c = b+v(-.183, -.04+.051*cos(i), .034*s)
                end = c+v(-.221+.058*cos(i), .084*sin(i), .015*s)
            strand(neck, [a, b, c, end], .009 if deer else .029, s*Z, deer)
        if not deer and not mounted:
            for i in range(6):
                a = v(.36-.024*i, 1.026-.033*i, .045*s)
                strand(neck, [a, a+v(-.063, .004, .028*s), a+v(-.12, -.101, .053*s),
                              a+v(-.145, -.195+.017*sin(i*3), .068*s)], .016, s*Z)
        if deer:
            # Thin aurora following the flank into the trailing mist.
            for k in range(3):
                nodes = [v(.284, .854, .072*s), v(.134, .601, .148*s),
                         v(-.131, .57+.036*k, .118*s), v(-.37, .538+.036*k, .129*s),
                         v(-.59, .448+.074*k, .151*s)]
                strand(0, nodes, .012, s*Z, True)


def rider(m, bridle, nose, silver):
    seat = v(-.094, .703)
    plate, trim, cloth = ('ced8e2', 'd4ac66', '153d2a') if silver else ('b5a68b', 'cbb181', '3b4927')
    m.loft(0, HIDE, [(seat-.101*Y, .198, .186), (seat, .17, .157, BELT)], 9, 7)
    knight = m.bone('Rider', 0, seat)
    hinge = seat+v(.029, .348)
    m.loft(knight, cloth, [(seat-.048*Y, .085, .11), (seat+.056*Y, .083, .098),
                           (seat+.077*Y, .069, .084, trim), (hinge-.213*Y, .068, .087, plate),
                           (hinge-.088*Y, .085, .109, plate), (hinge-.043*Y, .076, .114, plate),
                           (hinge, .056, .064, trim)], 9, METAL)
    head = m.bone('Skull', knight, hinge)
    if m.detail:
        from .sylvan_beasts import knight_detail
        return knight_detail(m, knight, head, bridle, nose, hinge, seat, plate, trim, cloth, silver)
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
        for j in range(1 if silver else 2):
            m.vane(arm, a+v(.074, .036-j*.032), a+v(-.083, -.018-j*.041, .063*s),
                   .074, Y+s*Z, plate, trim, METAL, .65)
        m.oval(arm, BOOT, hand, (.031, .039, .029), 5, 7)
        m.vane(knight, hinge+.071*s*Z, seat+v(-.333, .144, .108*s), .026, s*Z, PINE, cloth, TEAM, .57)
        # Sweep the mantle from beneath the clavicle over the rider's upper arm.
        m.loft(arm, plate, [(a+v(-.007,-.048,.032*s), .078, .055, trim),
                            (a+v(.004,-.02,.022*s), .083, .064),
                            (a+v(.003,.017,.007*s), .073, .059),
                            (a+v(-.014,.042,-.011*s), .044, .04, trim)], 6, METAL)
        m.vane(head, hinge+v(.041,.077,.034*s), hinge+v(-.202,.063,.078*s),
               .019, s*Z, '946137', 'f7d191', FUR, .41)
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
            axis = unit(v(.216, 1))
            top = hand+axis*(.417 if silver else .366)
            m.tube(grip, plate, hand-.691*axis, top, .016, .011, 6, METAL if silver else 6)
            m.tube(grip, GOLD, top-.034*axis, top+.032*axis, .026, .019, 6, METAL)
            m.vane(grip, top, top+axis*.282+.029*X, .046, Z, STEEL, PALE, METAL, .29)
            m.vane(grip, top-.066*X, top+.15*axis, .023, Z, BRONZE, GOLD, METAL)
            m.vane(grip, top+.043*X, top+.166*axis, .018, Z, GOLD, EDGE, METAL)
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
    if m.detail:
        from .sylvan_beasts import flight_feather as feather
    palette = ('6e6c6d', '929294', 'bcbfc7', 'dee3ec', 'f4f3ea') if silver else (
        '68584b', '988979', 'bbc0bc', 'e0d9ce', 'f3e7d2')
    for s in SIDES:
        a, b, c = v(.026, .615, .139*s), v(-.21, .784, .254*s), v(-.396, 1.133, .44*s)
        arm = m.bone('Wing', 0, a, s)
        elbow = m.bone('Forewing', arm, b, s)
        wrist = m.bone('Fan', elbow, c, s)
        label = 'left' if s < 0 else 'right'
        fan = [m.bone('Primary', wrist, c, i, label) for i in (-1, 0, 1)]
        normal = unit(v(1, .075, s*.55))
        m.tube(arm, palette[1], a, b, .073, .058, 6, FUR, blend(arm, elbow, .5))
        m.tube(elbow, palette[2], b, c, .055, .036, 6, FUR, blend(elbow, wrist, .5))
        for i in range(11):
            t = i/10
            start = b+(c-b)*(.43+.61*t)-.026*normal
            tip = v(-.73+.37*t-.091*sin(3*t), .893+.73*t,
                    s*(.613+.152*t+.126*sin(t*3.67)))
            feather(m, fan[i//4], start, tip, .081, normal, v(-.067, -.037, s*.057), palette)
        for i in range(9):
            t = i/8
            start = a+(b-a)*t+(c-b)*t*t*.92
            end = v(-.317-.427*t, .423+.467*t-.069*sin(3*t), s*(.221+.4*t))
            bone = blend(arm, elbow, t)
            feather(m, bone, start, end, .085, normal, v(-.014, -.057, s*.032), palette, True)
            mid = .51*start+.49*end+v(-.036*t, .206*t**3, .063*s)
            feather(m, bone, start+.056*Y+.05*normal, mid, .071, normal, .033*normal, palette, True)
            if not silver or i in (0, 5):
                feather(m, bone, start+.048*Y+.086*normal, .37*start+.63*mid+.063*normal,
                        .057, normal, .048*normal, palette, True)
            m.vane(bone, start+.05*Y-.032*normal, mid-.084*normal, .084,
                   -normal, palette[2], palette[4], FUR, .36)


def phoenix(name, detail):
    high = name == 'phoenix'
    m = Skin(name, 2.12 if high else 1.92, detail)
    core, down, quill = ('ae3009', 'ef7921', 'ffeedc') if high else ('691211', 'c4230a', 'ee4d12')
    pale, ember = ('fff8c6', 'ffad1b') if high else ('ffb530', 'ff6805')

    def pinion(bone, a, end, normal, width, colours, curve, flame=False):
        if detail:
            from .sylvan_beasts import fire_feather
            return fire_feather(m, bone, a, end, normal, width, colours, curve, flame)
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
        sections = ((.21, .94), (.47, .61), (.68, .47), (.84, .19)) if flame else (
            (.22, .82), (.52, 1), (.85, .49))
        for i, (t, w) in enumerate(sections):
            p = a+(end-a)*t + curve*(sin(t*tau) if flame else 4*t*(1-t))
            p += face*(width*.41*sin(t*3.14))
            shade, ridge = colours[min(i, 2)], colours[min(i+1, 2)]
            point(p-w*width*edge, t, 0, shade)
            point(p+width*w*face*.23, t, .46, ridge)
            point(p+.86*w*width*edge, t, 1, shade)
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
    for k in range(5):
        for i in range(17):
            a = (i+.43*k)*tau/17
            d = v(cos(a), 0, sin(a))
            gold = d[0] > .72 and k > 1
            feather = pale if high and gold else quill if gold or high else down
            start = (v(.03, .54), v(.06, .636), v(.094, .776), v(.116, .89), v(.16, 1.014))[k]
            start += d*(.151, .176, .158, .098, .069)[k]
            end = (v(-.077,.316), v(-.023,.425), v(.036,.533), v(.085,.681), v(.105,.791))[k]
            end += d*(.153,.205,.226,.194,.143)[k]
            end[0] += (.036+.035*cos(a)**2)*cos(a)
            end[1] += .033*sin(i*8+k)-.018*cos(a*3)
            pinion(neck if k >= 3 else 0, start, end, d, (.044, .052, .052, .043, .035)[k],
                   (down if gold else core, quill if gold else down, feather), d*.033)
    if detail:
        from .sylvan_beasts import breast_feathers
        breast_feathers(m,neck,high)
    m.loft(head, down, [(v(.061, 1.046), .047, .043), (v(.147, 1.046), .098, .087),
                        (v(.226, 1.062), .092, .089, quill), (v(.306, 1.058), .068, .068, down),
                        (v(.346, 1.035), .042, .047, quill)], 11, FUR, X, Y)
    m.loft(head, 'c38849', [(v(.301, 1.042), .039, .05), (v(.35, 1.043), .035, .043),
                            (v(.414, 1.029), .025, .025, 'e2b074'), (v(.437, 1.002), .014, .014, BELT),
                            (v(.441, .961), .004, .004, SHADOW)], 8, CLOTH, X-.4*Y, Z)
    jaw = m.bone('Jaw', head, v(.304, 1.018))
    if detail:
        from .sylvan_beasts import raptor
        raptor(m, head, jaw, core, down, quill, pale)
    m.tube(jaw, '6f371f', v(.301, 1.006), v(.417, .997), .029, .007, 7)
    plume = m.bone('Plume', head, v(.159, 1.091))
    for i in range(-5, 6):
        a = v(.257, 1.093-.007*abs(i), .013*i)
        end = v(-.197-.112*cos(4*i), (1.31 if high else 1.19)-.043*abs(i)+.033*sin(i), .026*i)
        pinion(plume, a, end, Z, .041, (down, quill, pale if high else ember),
               v(.024, .043+.021*sin(3*i), .022*cos(2*i)), high or i % 3 == 0)
        if i%2 == 0:
            pinion(plume, .76*a+.24*end, end+v(-.072, .057, .008*i), Z, .014,
                   (quill, ember, pale), v(.011, .062, .007*i), True)
    for s in SIDES:
        eye = v(.276, 1.057, s*.078)
        if not detail:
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
            tip = v(-.611-.041*i, .032+.023*sin(i*4)+.006*i, s*(.015+.027*i))
            pinion(train, a, tip, Y*.45+s*Z, .083, (core, down, quill if high and i%3 else core),
                   v(-.185, .015+.074*cos(i*4), .023*s))
            pinion(train, a+.035*s*Z, tip+v(-.105, .02, .014*s), Z, .018,
                   (down, ember, pale), v(-.054, .069, .02*s), True)
        hip = v(-.009, .488, s*.109)
        knee = v(-.076-.084*s, .214, .146*s)
        foot = v(.034-.109*s, .061, .147*s)
        leg = m.bone('Talon', 0, hip, s)
        toe = m.bone('Toe', leg, knee, s)
        if detail:
            from .sylvan_beasts import talons
            talons(m, toe, knee, foot, s)
        m.tube(leg, core, hip, knee, .094, .048, 8, FUR)
        for i in range(8):
            d = v(cos(tau*i/8), 0, sin(tau*i/8))
            pinion(leg, hip+.07*d, knee+.053*d-.044*Y, d, .044, (core, down, quill), d*.038)
        m.loft(toe, '935929', [(knee, .037,.032), (.6*knee+.4*foot, .026,.024, 'bb7d44'),
                               (foot+.029*Y,.021,.022), (foot,.035,.038,'ad7035')], 7, CLOTH, foot-knee, Z)
        m.tube(toe, '618589', knee-.022*Y, knee-.038*Y+.011*X, .031, .031, 7, TEAM)
        for i in (() if detail else (-1, 0, 1)):
            joint = foot+v(.113-.032*abs(i), -.015, .062*i)
            m.tube(toe, 'ab713b', foot, joint, .024, .016, 5)
            m.spike(toe, SHADOW, joint, joint+v(.039, -.044, .017*i), .018, CLOTH)
        m.spike(toe, SHADOW, foot, foot+v(-.079, -.056), .021, CLOTH)

        # The fire bird folds its wings against its back. The reborn bird
        # spreads the same joints wide with a separate fan of flaming primaries.
        root = v(.121, .772, .139*s)
        if high:
            middle, hand = v(-.033, .843, .396*s), v(.028, .951, .61*s)
            flank, outer, top = v(-.352, .344, .187*s), v(-.472, .338, .836*s), v(.073, .693, 1.139*s)
            normal = unit(v(1, .25, s*.45))
        else:
            middle, hand = v(-.054, .767, .195*s), v(-.26, .652, .226*s)
            flank, outer, top = v(-.136, .455, .159*s), v(-.433, .255, .281*s), v(-.813, .314, .34*s)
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
            b += v(.034*sin(i*6.79), .047*cos(i*4), s*.031*sin(i*7))
            pinion(part, a, b, normal, .083 if high else .059, (core, quill, ember),
                   normal*.049+Y*(.022+.024*sin(i)))
            pinion(part, .26*a+.74*b+.038*normal, b+v(-.057, .14*t-.076, s*.072), normal, .036,
                   (quill, ember, pale), v(-.011, .034, .023*s), True)
            if high and i%2 == 0:
                pinion(part, .19*a+.81*b-.023*normal, b+v(.029,.125*t-.068,s*.106),
                       normal, .024, (ember, pale, ember), v(.016,.043,.015*s), True)
        for i in range(15):
            t = i/14
            a = root+(middle-root)*t+(hand-middle)*t*t
            b = flank+(outer-flank)*t-Y*(.106*4*t*(1-t))
            b += (top-outer)*.45*t**3 + Y*.024*sin(i*11)
            skin = blend(wing, elbow, t) if t < .58 else blend(elbow, wrist, t)
            arch = normal*(.061+.021*sin(7*t))
            pinion(skin, a, b, normal, .079, (core, down, quill), arch*.6)
            for side in SIDES:
                end = .24*a+.76*b+.046*normal*side+v(.013*sin(i*5),.016*cos(i*5))
                pinion(skin, a+.03*Y+.017*side*normal, end, normal*side, .072,
                       (core, quill if high else down, pale if high else quill), side*arch)
                pinion(skin, a+.046*Y+.039*side*normal, .56*a+.44*end+.073*normal*side,
                       normal*side, .065, (down, quill, pale if high else quill), side*arch*.51)
    if detail:
        from .sylvan_beasts import raptor_profile
        raptor_profile(m, high)
    return m


def treant(name, detail):
    ancient = name == 'ancient-treant'
    m = Skin(name, 3.64 if ancient else 3.12, detail)
    bark, outer, root = ('392b1b', '928465', '796541') if ancient else ('483727', 'b5a288', '756046')
    moss = '62621e' if ancient else '757034'
    trunk = m.bone('Spine', 0, v(-.08, .516))
    crown = m.bone('Skull', trunk, v(.067, .877))
    canopy = m.bone('Plume', crown, v(.051, 1.029))

    def bough(bone, path, radii, n=5, paint=None, joints=None):
        if detail:
            from .sylvan_beasts import branch
            return branch(m, bone, path, radii, n, paint, joints, bark, outer, root, moss)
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
                theta = j*tau/n+.16*i+.18*sin(j*13+i)
                d = edge*cos(theta)+face*sin(theta)
                rib = .71+.26*(j % 2)+.089*sin(i*2.9+j*14.1)
                shade = paint or (bark if j % 2 == 0 else outer if (j+i)%3 else root)
                m.point(joints[i] if joints else bone, p+r*rib*d, shade, 6)
            if i:
                m.join(first+(i-1)*n, n)
        last = len(m.xyz)-n
        for j in range(1, n-1):
            m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])

    def oak_leaves(p, count, radius, seed):
        if detail:
            from .sylvan_beasts import foliage
            return foliage(m, canopy, p, count, radius, seed, ancient)
        # Low, broken layers of foliage around an exposed twig. The short
        # leaves at its centre form a crown above the longer hanging sprays.
        for j in range(count):
            angle = 2.4*j+seed
            d = v(cos(angle), 0, sin(angle))
            t = (j+.5)/count
            a = p+.022*d+radius*.17*t*Y
            b = p+radius*((.43+.75*t)*d+(.54-.83*t+.31*sin(j*5))*Y)
            elbow = a+.64*(b-a)+.21*radius*Y
            side = (np.cross(Y,d)+Y*.32*sin(4*j))*radius*(.234+.083*cos(j*7))
            colour = ('889138', '586816', '6e7429', 'a9a947', '304617')[j%5] if ancient else (
                '919531', '6c6d14', '829032', '827923', '545f19')[j%5]
            k = m.point(canopy, a, '37411c', 12)
            m.point(canopy, elbow-side, moss, 12)
            m.point(canopy, elbow+.12*radius*Y, colour, 12)
            m.point(canopy, elbow+side, colour, 12)
            m.point(canopy, b, colour, 12)
            m.tris.extend([(k, k+1, k+2), (k, k+2, k+3), (k+4, k+2, k+1), (k+4, k+3, k+2)])

    # A forward-leaning trunk. A hollow and a pair of small dark knots
    # suggest the face without breaking the uninterrupted bark.
    girth = 1.46 if ancient else 1
    spine = [v(-.048, .358), v(-.086, .466), v(-.057, .594), v(.016, .736),
             v(.078, .882), v(.093, .99), v(.034, 1.12)]
    widths = np.array([.084, .14, .108, .099, .111, .101, .063])*girth
    joints = [0, 0, trunk, trunk, blend(trunk, crown, .54), crown, crown]
    bough(trunk, spine, widths, 13, joints=joints)
    if detail:
        from .sylvan_beasts import bark_plates
        bark_plates(m,spine[:5],widths[:5],joints[:5],ancient)
    for i in range(11):
        points = []
        for j, p in enumerate(spine):
            a = i*tau/11 + .245*j+.124*sin(i*5+j*3)
            points.append(p+.82*widths[j]*v(cos(a), 0, sin(a)))
        bough(trunk, points, [.021, .038, .034, .028, .036, .028, .011], 5,
              moss if i%4 == 2 else outer if i%3 else root, joints)
    for s in SIDES:
        eye = v(.083+.093*girth, .922+.018*s, .046*girth*s)
        if detail:
            from .sylvan_beasts import knot
            knot(m, crown, eye, s, bark, root)
        m.oval(crown, '241e14', eye, (.016, .031, .024), 5, 6)
        bough(crown, [eye-.068*s*Z+.026*Y, eye+.031*Y+.018*X, eye+.058*s*Z+.064*Y],
              [.023, .017, .015], paint=root)
        # Exposed, crooked roots reach forward from the weight-bearing knee.
        hip = v(-.042, .418, .099*s)
        knee = v(-.069-.184*s, .234+.026*s, .193*s)
        ankle = v(-.052-.239*s, .083, .243*s)
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        foot = m.bone('Hoof', shin, ankle, s)
        path = [hip+v(-.051,.119,-.087*s), hip+.018*Y, .5*(hip+knee)+.026*X, knee, (ankle+knee)/2-.051*X,
                ankle, ankle-.066*Y]
        bough(leg, path, np.array([.042, .091, .084, .069, .057, .076, .097])*girth,
              10, joints=[0, leg, leg, shin, shin, foot, foot])
        for i in range(7):
            a = tau*i/7
            d = v(cos(a), 0, sin(a))
            tip = ankle+(.223+.081*sin(i*17))*d+v(.045, -.074)
            line = [path[0]+.09*girth*d, path[2]+.076*girth*d,
                    knee+.061*girth*d, path[4]+.057*girth*d,
                    ankle+.106*girth*d-.024*Y, tip-.043*d+.007*Y, tip]
            bough(shin, line, np.array([.019, .033, .027, .024, .039, .017, .003])*girth,
                  5, moss if i == 2 else None, [0, leg, shin, shin, foot, foot, foot])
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
        line = [shoulder-.083*s*Z, shoulder+.105*s*Z-.084*Y, middle,
                .54*middle+.46*hand+.017*Y, hand, hand-.052*Y+.028*X]
        radii = np.array([.062, .047, .041, .037, .033, .027])*(1.81 if ancient else 1)
        bones = [trunk, arm, elbow, elbow, fist, fist]
        bough(arm, line, radii, 9, joints=bones)
        if detail:
            bark_plates(m,line,radii,bones,ancient)
        for i in range(3):
            twist = [p+r*.81*v(cos(i*2+j*1.12), sin(i*2+j*1.12), s*.26)
                     for j, (p, r) in enumerate(zip(line, radii))]
            bough(arm, twist, [.024, .021, .017, .021, .013, .005], 5,
                  moss if i == 1 else outer, bones)
        m.vane(arm, line[1]-.06*X, line[1]+v(-.194, -.115, .063*s), .021, Z, FERN, ASH, TEAM, .6)
        for i in range(4):
            t = i-1.6
            p = hand+v(.02, -.03, .014*t)
            q = p+v(.059-.069*abs(t), -.094+.027*abs(t), .046*t)
            tip = q+v(-.029, -.117+.023*abs(t), -.012*t)
            bough(fist, [p, q, q+.57*(tip-q)+.021*X, tip],
                  np.array([.022, .017, .009, .002])*girth, 5)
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
        bend = origin+(.112+.044*cos(i*3))*Y+.146*d+.063*side
        tip = bend+(.226 if ancient else .126)*d+(.095+.116*sin(i*5))*Y-.081*side
        high = tip+(.104+.059*cos(i*9))*Y+(.053 if ancient else .029)*side
        bough(canopy, [origin, bend, .47*bend+.53*tip+.041*side, tip, high],
              np.array([.055, .034, .019, .012, .003])*girth, 5)
        for j in SIDES:
            pivot = tip if j > 0 else bend
            end = pivot+.128*Y+.102*j*side+.026*d
            bough(canopy, [pivot, pivot+.066*Y+.084*j*side, end], [.015, .008, .002], 4)
            m.spike(canopy, outer, pivot+.066*Y+.084*j*side, end+.05*d-.11*Y, .012, 6)
            if not ancient:
                # The sapling's bare crown tapers into forked twigs.
                spur = end+.072*Y+.04*d-.051*j*side
                bough(canopy, [end-.013*Y, spur, spur+.044*Y+.085*d], [.011, .008, .002], 4)
                m.spike(canopy, outer, spur, spur+.061*Y+.056*j*side, .009, 6)
        if ancient or d[2] < -.25:
            oak_leaves(high, 18 if ancient else 13, .157 if ancient else .09, i)
            oak_leaves(tip, 13 if ancient else 9, .129 if ancient else .096, i+3)
        if ancient:
            oak_leaves(bend+.133*Y, 13, .166, i*.7)
        else:
            # Alternating lateral forks keep gaps of sky in the leafless crown.
            for j in SIDES:
                bud = high+.075*j*side-.034*d+.052*Y
                branch = bud+.043*d+.045*Y
                bough(canopy, [high-.021*Y,bud,branch], [.008,.006,.001], 4)
                m.spike(canopy, outer, bud, bud+.069*j*side+.027*Y, .006, 6)
    if detail:
        from .sylvan_beasts import heartwood
        heartwood(m, crown, girth, ancient)
    for p in m.xyz:
        p[1] = max(p[1], 0)
    return m
