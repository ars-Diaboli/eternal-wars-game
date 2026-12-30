"""Mounted hero equipment in the combat workshop's +X forward bind space."""
from math import cos, sin, tau

import numpy as np

from heraldry_mesh import pennant
from skin import BRONZE, EDGE, GOLD, IVORY, LIGHT, METAL, PALE, STEEL, X, Y, Z, colour, unit, v


VIOLET, SKY, FIRE = 'a56cf0', '6ceafa', 'ff6f1a'
IRON, BONE, OAK = '545363', 'e2c694', '684026'


def _wire(m, bone, paint, points, radius, finish=METAL):
    """Sweep a circular wire round a curve, transporting the previous radial axis."""
    axis = Z if abs(unit(points[1]-points[0])[2]) < .9 else X
    for i, p in enumerate(points):
        tangent = unit(points[min(i+1,len(points)-1)]-points[max(0,i-1)])
        axis = unit(axis-tangent*(axis@tangent))
        along = np.cross(tangent, axis)
        r = radius[i] if isinstance(radius, list) else radius
        start = len(m.xyz)
        for j in range(10):
            a = tau*j/10
            m.point(bone, p+r*(cos(a)*axis+sin(a)*along), paint, finish)
        if i:
            m.join(start-10, 10)
        if i == 0:
            for j in range(1,9):
                m.tris.append((start,start+j+1,start+j))
    for j in range(1,9):
        m.tris.append((start,start+j,start+j+1))


def _ring(m, bone, paint, p, a, b, r=.004):
    """A closed orbit with a constant wire thickness."""
    normal = unit(np.cross(a,b))
    start = len(m.xyz)
    for j in range(40):
        theta = tau*j/40
        radial = cos(theta)*a+sin(theta)*b
        for k in range(10):
            phi = tau*k/10
            m.point(bone, p+radial+r*(cos(phi)*unit(radial)-sin(phi)*normal), paint, METAL)
        if j:
            m.join(start+10*(j-1),10)
    for k in range(10):
        i, j = start+k, start+(k+1)%10
        m.tris.extend([(i+390,j+390,i),(j+390,j,i)])


def _jewel(m, b, p, color, size, height):
    # Distinct table, girdle and pavilion. The two cuts catch light at different angles.
    m.loft(b, color, [(p-Y*height, .001, .001, color),
                      (p-.09*height*Y, size, .78*size, color),
                      (p+.08*height*Y, size, .78*size, 'ffffff'),
                      (p+.72*height*Y, .38*size, .34*size, color),
                      (p+height*Y, .001, .001, 'ffffff')], 6, LIGHT)


def _orb(m, b, p, color, r, finish=LIGHT):
    m.loft(b, color, [(p+r*sin(i*.154)*Y, r*cos(i*.154),r*cos(i*.154))
                      for i in range(-10,11)], 20, finish)


def _fork(m, b, p, color, spread, height):
    for side in (-1, 1):
        path = [p+x*spread*side*X+y*height*Y
                for x,y in [(0,0),(.21,.17),(.65,.32),(.97,.51),(1,.68),(.84,.88),(.7,1)]]
        _wire(m,b,color,path,[.008,.011,.013,.011,.008,.005,.0008])


def _blade(m, b, p, blade, trim, town):
    if town == 'dungeon':
        for s in (-1,1):
            _jewel(m,b,p+Z*s*.015,VIOLET,.009,.017)
    width = .024 if town != 'sylvan' else .029
    curve = .009 if town == 'sylvan' else .042
    edge = EDGE if blade == GOLD else PALE
    # Diamond section with separate honed bevels, dark fullers and a raised spine.
    section = [(1,0,edge),(.75,.35,blade),(.22,.62,blade),(.11,.68,IRON),(0,1,edge)]
    profile = section+[(-x,z,c) for x,z,c in reversed(section[:-1])]
    profile += [(x,-z,c) for x,z,c in reversed(profile[1:-1])]
    for row,(y,w,d) in enumerate([(0,.013,.01),(.021,.012,.008),(.033,width,.010),
                                  (.09-curve,.8*width,.009),(.112,.007,.004),(.136,.0006,.0005)]):
        start = len(m.xyz)
        for x,z,c in reversed(profile):
            m.point(b,p+v(x*w,y,z*d),trim if row==0 else c,METAL)
        if row:
            m.join(start-len(profile),len(profile))
        if row in (0,5):
            cap = m.point(b,p+Y*y,blade,METAL)
            for i in range(len(profile)):
                a, b1 = start+i, start+(i+1)%len(profile)
                m.tris.append((cap,a,b1) if row else (cap,b1,a))
    for side in (-1,1):
        m.spike(b,trim,p+.017*Y+side*.008*Z,p+.091*Y+side*.006*Z,.003, METAL, 8)


def _covenant(m,b,p,town,female):
    if town == 'haven':
        q = p+Y*.072
        _ring(m,b,GOLD,q,.049*X,.049*Y,.006)
        for d in (X,-X,Y,-Y):
            m.tube(b,GOLD,q,q+d*.061,.007,.004,12,METAL)
            _orb(m,b,q+.051*d,EDGE,.009,METAL)
            m.spike(b,GOLD,q+.056*d,q+.08*d,.011,METAL,8)
        _orb(m,b,q,GOLD,.021,METAL)
        _orb(m,b,q+.014*Z,IVORY,.009)
    elif town == 'sylvan':
        if female:
            _fork(m,b,p,EDGE,.053,.106)
            _orb(m,b,p+.081*Y,'ffc845',.023)
        else:
            for s in (-1,1):
                _wire(m,b,BRONZE,[p+x*s*X+y*Y for x,y in
                    [(0,0),(.009,.027),(.035,.047),(.044,.075),(.024,.099),(.029,.141)]],
                    [.013,.014,.011,.008,.007,.001])
            _jewel(m,b,p+.078*Y,'ffb132',.023,.039)
    elif female:
        q = p+Y*.069
        _ring(m,b,GOLD,q,.048*X,.048*Y,.006)
        for i in range(8):
            a = tau*i/8
            d = cos(a)*X+sin(a)*Y
            m.spike(b, GOLD, q+.039*d, q+(.082 if i%2==0 else .064)*d, .012)
        _jewel(m,b,q,'64c7ff',.033,.05)
    else:
        q = p+.074*Y
        _orb(m,b,q,GOLD,.027,METAL)
        m.tube(b,GOLD,p,q+.068*Y,.003,n=12,finish=METAL)
        for i in range(3):
            a = i*tau/3
            d = cos(a)*X+sin(a)*Z
            _ring(m,b,GOLD,q,d*.067, Y*.058, .003)
            _orb(m,b,q+d*.067,STEEL,.009,METAL)
        _ring(m,b,BRONZE,q,(X+.25*Y)*.084,Z*.074,.004)
        m.sun(b,q+.073*Y,Z,.021,True)


def _ashen(m,b,p,town,female):
    if town == 'inferno':
        if female:
            m.loft(b,IRON,[(p,.012,.012),(p+.03*Y,.045,.045,BRONZE),
                           (p+.041*Y,.052,.052,IRON)],18,METAL)
            for i in range(6):
                d = X*cos(tau*i/6)+Z*sin(tau*i/6)
                m.spike(b, BRONZE, p+.04*Y+.045*d,p+.075*Y+.056*d,.009)
            for i in (-1,0,1):
                _wire(m,b,'ff6515' if i else 'ffb12b',
                      [p+v(i*.019+x,.044+y) for x,y in
                       [(0,0),(-.009,.025),(.007,.042),(.003,.060),(.012,.103-.027*abs(i))]],
                      [.015,.017,.011,.007,.0008], LIGHT)
        else:
            _fork(m,b,p,IRON,.054,.121)
            _jewel(m,b,p+.074*Y,FIRE,.028,.052)
            m.spike(b,BRONZE,p+.105*Y,p+.152*Y,.009)
    elif town == 'dungeon':
        if female:
            t = [p+v(.029*sin(a),h,.026*cos(a)) for a,h in
                 [(tau*i/22,.0037*i) for i in range(32)]]
            _wire(m,b,STEEL,t,.01)
            q = t[-1]+v(.016,.004)
            m.oval(b,STEEL,q,(.024,.012,.014),16,METAL)
            for s in (-1,1):
                _orb(m,b,q+v(.009,.003,s*.012),VIOLET,.003)
                m.spike(b,IVORY,q+v(.017,-.004,.005*s),q+v(.013,-.024,.005*s),.003)
            _orb(m,b,p+.078*Y,VIOLET,.023)
        else:
            _fork(m,b,p,'8c7965',.055,.128)
            _jewel(m,b,p+.079*Y,VIOLET,.029,.061)
    elif female:
        _fork(m,b,p,IRON,.046,.09)
        _fork(m,b,p+.127*Y,IRON,.046,-.09)
        _jewel(m,b,p+.066*Y,SKY,.014,.043)
        m.spike(b,IRON,p+.124*Y,p+.155*Y,.011)
        for s in (-1,1):
            for y in (.044,.083):
                m.spike(b,IRON,p+v(.042*s,y),p+v(.063*s,y+.009),.007)
    else:
        _jewel(m,b,p+.074*Y,SKY,.033,.039)
        for i in range(5):
            a = tau*i/5
            d = cos(a)*X+sin(a)*Z
            _wire(m,b,BONE,[p+d*x+Y*y for x,y in
                  [(0,0),(.019,.032),(.043,.056),(.045,.088),(.028,.118),(.004,.134)]],
                  [.01,.009,.009,.007,.006,.0007])


def _other(m,b,p,town,female):
    if town == 'stronghold':
        _fork(m,b,p,OAK,.052,.105)
        for i in range(3):
            _ring(m,b,BONE,p+Y*(.009*i),X*.016,Z*.016,.003)
    elif town == 'swamp-bestiary':
        _fork(m,b,p,BRONZE,.038,.113)
        m.loft(b,IVORY,[(p+v(-.009,.026),.012,.011,BONE),(p+v(-.006,.052),.025,.016),
                         (p+v(.007,.094),.033,.019),(p+v(.018,.119),.029,.012),
                         (p+v(.025,.132),.012,.008)],16,METAL,folds=.16,smooth=3)
        for s in (-1,1):
            _wire(m,b,OAK,[p+v(.021*sin(i*.4),i*.006,s*.025*cos(i*.4)) for i in range(13)],.005)
    elif town == 'dragon-utopia':
        _fork(m,b,p,GOLD,.051,.108)
        m.loft(b,GOLD,[(p+y*Y,r,r,c) for y,r,c in
                       [(.045,.008,BRONZE),(.061,.032,GOLD),(.091,.035,EDGE),
                        (.125,.020,GOLD),(.14,.004,EDGE)]],16,METAL,smooth=3)
    elif female:
        for i in range(3):
            q = p+Y*(.029+i*.053)
            sign = 1 if i%2 else -1
            _jewel(m,b,q,VIOLET,.021,.027)
            path = [q+v(sign*.031*cos(a),.024*sin(a)) for a in
                    [(i-5)*.29 for i in range(11)]]
            _wire(m,b,GOLD,path,[.002+.005*sin(tau*i/20) for i in range(11)])
        m.tube(b,GOLD,p,p+.137*Y,.003,n=12,finish=METAL)
    else:
        _fork(m,b,p,GOLD,.055,.121)
        _orb(m,b,p+.075*Y,VIOLET,.031)
        _jewel(m,b,p+.016*Y,VIOLET,.012,.023)


def _shaft(m, bone, grip, base, collar, pole, ferrule, town):
    """Fluted pole with a bound grip and turned fittings below the spear or staff."""
    finish = METAL if town=='haven' else 6
    start = len(m.xyz)
    m.loft(bone,pole,[(base,.011,.011),(grip-.12*Y,.012,.012),
                      (grip,.012,.012),(grip+.18*Y,.013,.013),
                      (collar,.013,.013)],32,finish,folds=.025)
    for i in range(start,len(m.xyz)):
        a = tau*(i-start)/32
        m.colours[i] *= .87+.15*cos(8*a)+.08*cos(4*a)
    # Each wrap lies just proud of the shaft and meets the end bands.
    wraps = [grip+v(.013*cos(i*tau/15),.0008*i-.043,.013*sin(i*tau/15)) for i in range(109)]
    _wire(m,bone,'492c22',wraps,.0037,7)
    shade = .39*colour(ferrule)
    bright = .66*colour(ferrule)+.34*colour(EDGE if ferrule in (BRONZE,GOLD) else PALE)
    for p in (base,grip-.047*Y,grip+.047*Y,collar-.152*Y,collar):
        m.loft(bone,ferrule,[(p+y*Y,r,r,c) for y,r,c in
                            [(-.013,.013,shade),(-.009,.018,ferrule),(-.006,.018,bright),
                             (-.004,.016,shade),(0,.015,ferrule),(.004,.016,shade),
                             (.006,.019,ferrule),(.01,.018,bright),(.014,.013,ferrule)]],24,METAL)
    for d in (-1,1):
        # Tapered keeper and edging at the pennant's lower fastening.
        joint = collar-.152*Y+d*.021*Y
        m.tube(bone,ferrule,joint-.002*Y,joint+.002*Y,.0145,n=20,finish=METAL)
        m.vane(bone,collar-.166*Y+.014*d*Z,collar-.213*Y+.013*d*Z,
               .006,d*Z,ferrule,bright,METAL,.2)
    m.spike(bone,ferrule,base-.009*Y,base-.025*Y,.014,METAL,16)


def add(m, town, role, sex, bone, grip):
    """Fit the entire standard to the grip. Only the cloth pivots independently."""
    female = sex == 'female'
    spear = role == 'might' and not (town == 'dragon-utopia' and female)
    ferrule = {'inferno':IRON,'dungeon':'806757','necropolis':'746857',
               'stronghold':BRONZE, 'swamp-bestiary':BRONZE}.get(town,GOLD)
    pole = {'haven':GOLD, 'inferno':'402a22','necropolis':'342f30',
            'dungeon':'443531','conflux':'945c26'}.get(town,OAK)
    # A long spear butt passes down the far side of the wolf or raptor,
    # clear of the empty gap between its withers and the reaching hand.
    length = .285
    if spear and town in ('stronghold','dungeon'):
        length = .385
    elif spear and town=='inferno':
        length = .18
    elif (spear and town=='swamp-bestiary') or (not spear and town=='stronghold'):
        length = .23
    base = grip-length*Y
    # Extend for exceptional crests. The .155 pennant needs room above helmets
    # throughout its sway, including the small downward dip in the cloth.
    highest = max((p[1] for p in m.xyz),default=grip[1])
    # Allow for the final 1.86-unit fit on tall mounts. Reserve at least .42
    # from the grip to the flag pivot even with the longest crystal finial.
    clearance = (.428*(grip[1]+.178)+1.86*.076)/(1.86-.428)
    collar = grip+Y*max(.524 if spear else .515, clearance, highest+.199-grip[1])
    _shaft(m,bone,grip,base,collar,pole,ferrule,town)
    pennant(m,bone,collar-Y*.076,town)
    if spear:
        blade = {'haven':GOLD,'inferno':IRON,'sylvan':GOLD,
                 'dragon-utopia':BRONZE}.get(town,STEEL)
        _blade(m,bone,collar,blade,ferrule,town)
    elif town in ('haven','sylvan','academy'):
        _covenant(m,bone,collar,town,female)
    elif town in ('inferno','dungeon','necropolis'):
        _ashen(m,bone,collar,town,female)
    else:
        _other(m,bone,collar,town,female)
