"""Spirits of the Wheel, funeral shades and the unbound demons."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, METAL, PALE,
                  SIDES, STEEL, TEAM, Skin, X, Y, Z, blend, unit, v)


def model(name, detail=False):
    guard = guard_model(name)
    if detail:
        from roster.conflux_combat import sculpt
        return sculpt(guard)
    return guard


def guard_model(name):
    if name in ('wisp', 'worldwatcher'):
        return orb(name)
    if name in ('psychic-elemental', 'magic-elemental', 'specter', 'banshee'):
        return shroud(name)
    if name in ('gog', 'magog'):
        return firethrower(name)
    if name in ('breeder', 'fel-breeder'):
        return queen(name)
    return spirit(name)


def strand(m, bone, paint, points, radii, n=5, finish=CLOTH):
    """Transport a section along a curving lock, horn, coil or arc."""
    first = len(m.xyz)
    u = None
    for i, (p, r) in enumerate(zip(points, radii, strict=True)):
        tangent = unit(points[min(i+1, len(points)-1)] - points[max(i-1, 0)])
        if u is None or abs(tangent @ u) > .98:
            u = X if abs(tangent[0]) < .9 else Z
        w = unit(np.cross(tangent, u))
        u = np.cross(w, tangent)
        for j in range(n):
            a = tau*j/n
            m.point(bone, p+r*(cos(a)*u+sin(a)*w), paint, finish)
        if i:
            m.join(first+(i-1)*n, n)
    end = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (end, end+j, end+j+1)])


def arc(m, bone, centre, u, w, radius, width, paint, start=0, length=tau, steps=14, finish=METAL):
    angles = np.linspace(start, start+length, steps+1)
    strand(m, bone, paint, [centre+radius*(cos(a)*u+sin(a)*w) for a in angles],
           [width]*len(angles), 5, finish)


def sphere(m, bone, centre, r, paint, finish=LIGHT, sides=12):
    m.loft(bone, paint, [(centre+r*sin(a)*Y, r*cos(a), r*cos(a))
                         for a in np.linspace(-1.32, 1.32, 8)], sides, finish)


def orbit(m, band, c, u, w, radius, start, span, complete):
    # Cambered armillary bands, thin enough to leave the iris visible.
    steps = 26 if complete else 16
    normal = unit(np.cross(u,w))
    stamps = []
    first = len(m.xyz)
    for i, angle in enumerate(np.linspace(start, start+span, steps+1)):
        direction = u*cos(angle)+w*sin(angle)
        p = c+direction*radius
        width = .049 if complete else .008+.116*sin(i*tau/(2*steps))**.77
        # A chased bronze channel between thin rolled lips.
        for offset, relief, paint in ((-1,0,BRONZE),(-.81,.009,'c18843'),(0,.004,'603410'),
                                      (.81,.009,'d6a25f'),(1,0,BRONZE),(0,-.013,'35241b')):
            m.point(band,p-normal*(offset*width)+direction*relief,paint,13)
        if i:
            m.join(first+(i-1)*6,6)
        if (complete and i%9==2) or (not complete and i in (4,8,12)):
            stamps.append((p+.007*direction,direction,width*.64))
    if not complete:
        end = len(m.xyz)-6
        for j in range(1,5):
            m.tris.extend([(first,first+j+1,first+j),(end,end+j,end+j+1)])
    for p,d,r in stamps:
        m.sun(band,p,d,r*.84,False,4)
        tangent = np.cross(normal,d)
        for side in SIDES:
            a = p+side*tangent*.058
            m.vane(band,a-normal*r*.74,a+normal*r*.74,.009,d,BRONZE,EDGE,13)


def orb(name):
    large = name == 'worldwatcher'
    m = Skin(name, 1.46 if large else 1.05)
    c = v(0,.736)
    core = m.bone('Spine',0,c)
    eye = m.bone('Skull',core,c)
    r = .364 if large else .294
    sphere(m,core,c,r,'ffe9cc',LIGHT,20)
    front = c+(r-.035)*X
    if large:
        m.loft(eye,GOLD,[(front,.137,.137,IVORY),(front+.031*X,.101,.101,'ecae40'),
                         (front+.050*X,.061,.061,'bf6907'),(front+.057*X,.043,.043,'68400c'),
                         (front+.059*X,.035,.035,'271409')],18,METAL,X,Y)
        m.oval(eye,IVORY,front+v(.062,.026,.014),(.007,.017,.017),6,LIGHT)
        for side in SIDES:
            points = [c+v(.303+.068*sin(t),side*.113*sin(t),.186*cos(t))
                      for t in np.linspace(0,tau/2,11)]
            strand(m,eye,BRONZE,points,[.005+.012*sin(i*tau/20) for i in range(11)],5,METAL)
    else:
        sphere(m,eye,c+.191*X,.108,'fff9ef')
        for i in range(3):
            arc(m,eye,c,unit(v(1,i*.5-.53,-.23)),unit(v(.04,1,.75-i*.41)),r+.009,.005,'ffde95',i*1.6,4.1,21,LIGHT)
    for i,channel in enumerate(('Train','Mantle','Neck')):
        band = m.bone(channel,core,c)
        if large:
            u,w = ((unit(v(.81,-.43,0)),Z),(unit(v(.59,0,.84)),Y),
                   (unit(v(.49,0,-.87)),unit(v(.58,.8,.327))))[i]
            radius = .387+i*.019
            orbit(m,band,c,u,w,radius,0,tau,True)
        else:
            u,w = unit(v(.48,0,-.87)),Y
            radius = .356
            orbit(m,band,c,u,w,radius,i*tau/3-.74,1.48,False)
        p = c+radius*(u*cos(i*tau/3)+w*sin(i*tau/3))
        m.oval(band,EDGE,p,(.028,.028,.028),6,TEAM)
        axis = unit(v(0,.48*(-1)**i,1))
        arc(m,band,c,X,axis,r+.022+i*.033,.005,IVORY,i*2.08,1.94,12,LIGHT)
        m.oval(band,IVORY,c+(r+.022+i*.033)*(X*cos(i*2.08)+axis*sin(i*2.08)),(.021,)*3,6,LIGHT)
    return m


def heart(m, chest, c, paint, rainbow=False):
    # Recess the crystal inside a thin metal bezel. The marque sits underneath.
    r = .48 if m.name in ('air-spirit','earth-spirit','earth-elemental','void-elemental') else .65
    for i,(colour,finish,scale) in enumerate(((paint,TEAM,1.18),(paint,LIGHT,1))):
        p = c+(i*.023+.013)*X
        m.loft(chest,colour,[(p-.124*r*scale*Y,.004,.004),
                              (p,.046*r*scale,.079*r*scale,'84ffbb' if rainbow else colour),
                              (p+.105*r*scale*Y,.004,.004,'fd83e6' if rainbow else colour)],6,finish)
    m.vane(chest,c+v(.072,-.037),c+v(.067,.041),.009,X,paint,'ffffff',LIGHT)


def fire(m, bone, p, scale, count):
    # Each lick curls around the updraft and tapers back into the wind.
    for i in range(count):
        a = i*tau/count
        points = []
        for j in range(6):
            t = j/5
            turn = a+1.85*t
            sweep = .032*sin(9*t+a)-.109*t*t
            points.append(p+scale*v(sweep+.064*cos(turn),(.126+.084*(i%3))*t,.068*sin(turn)))
        # A long curling flame with an incandescent core and a burnt orange tip.
        m.loft(bone,'ff6406',[(pt,r*scale,.52*r*scale,col) for pt,r,col in zip(points,
               (.023,.038,.03,.02,.008,.001),('ff4b03','ffb628','ff980f','ff6804','ff5102','e93302'))],
               4,LIGHT if i%3==1 else CLOTH,across=unit(v(cos(a),0,sin(a))))


def fireball(m, bone, p, scale, count):
    # Keep the demon throwers' compact fan clear of the muzzle.
    for i in range(count):
        a = i*tau/count
        points = []
        for j in range(6):
            t = j/5
            turn = a+1.5*t
            sweep = .065*sin(6*t+a)-.167*t*t
            points.append(p+scale*v(sweep+.056*cos(turn),(.13+.056*(i%3))*t,.067*sin(turn)))
        strand(m,bone,'ff6c08' if i%2 else 'ffb725',points,
               np.array([.032,.04,.031,.019,.012,.001])*scale,4,LIGHT if i%3 else CLOTH)


def vortex(m, chest, paint, ridge, smoke=False):
    tail = m.bone('Tail',0,v(0,.54))
    if m.name!='efreet':
        # Helical ribs share the funnel surface and skin weights. The outer
        # ridges turn continuously from the point up into the ribcage.
        storm = m.name=='storm-elemental'
        width = .194 if storm else .113
        first = len(m.xyz)
        sides = 26
        for j,t in enumerate(np.linspace(0,1,29)):
            c = v(.065*sin(7*t)*(1-t)-.032,.018+.738*t,.049*cos(9*t)*(1-t))
            for i in range(sides):
                a = tau*i/sides+10.2*t+.24*sin(9*t)
                k = cos(4*i*tau/sides+.54*sin(6*t))
                r = .003+width*(t**.8)*(.98+.157*k+.05*sin(6*a-13*t))
                pos = c+r*v(cos(a),.13*sin(3*a+9*t),sin(a))
                m.point(blend(tail,chest,t*t),pos,ridge if k>.65 else paint,CLOTH)
            if j:
                m.join(first+(j-1)*sides,sides)
        end = len(m.xyz)-sides
        for i in range(1,sides-1):
            m.tris.extend([(first,first+i+1,first+i),(end,end+i,end+i+1)])
        for i in range(7):
            p = m.xyz[first+(4+3*i)*sides+int(sides*(i%4)/4)]
            d = unit(v(-1,0,sin(i*3.94)))
            h = .078+.018*i
            strand(m,tail,ridge,[p,p+d*h*.46,p+d*h-.061*Y,p+d*h*1.12-.084*Y,p+d*h-.098*Y],
                   [.011,.022,.011,.006,.001],4,LIGHT if smoke else CLOTH)
        return
    rings = []
    for t in np.linspace(0,1,32):
        p = v(-.03*(1-t)+.091*sin(15*t)*(1-.66*t),.023+.687*t,.071*cos(15*t)*(1-t))
        r = .003+.164*t**.74*(.94+.14*cos(18*t))
        rings.append((p,r,r,paint,blend(tail,chest,t)))
    m.loft(tail,paint,rings,11)
    for i in range(4):
        points, widths = [], []
        for j,(p,r,_,_,_) in enumerate(rings):
            a = tau*i/4-j*.42+.3*sin(j*.81)
            points.append(p+r*(cos(a)*X+sin(a)*Z))
            widths.append(r*(.149 if i%2 else .39)*(.94+.26*sin(j*1.83)))
        strand(m,tail,'ff6407' if i%2 else '4e363b',points,widths,5,LIGHT if i%2 else CLOTH)
    for i in range(11):
        p,r,*_ = rings[8+i*2]
        d = unit(v(-1,0,sin(i*3.94)))
        m.oval(tail,'57434a' if i%2 else '392938',p+.85*r*d,(.58*r,.57*r,.49*r),7)


def wave(m, chest):
    surf = m.bone('Tail',0,v(0,.53))
    m.loft(surf,'065466',[(v(0,.012),.457,.308),(v(-.102,.068),.278,.234),
            (v(-.167,.27),.14,.176,'0da8a2'),(v(-.066,.44),.146,.177),
            (v(0,.69),.184,.2,'10777b',chest)],19,15,folds=.071)
    for i in range(11):
        z = (i-5)*.046
        h = .32-.003*(i-5)**2+.014*sin(i*2.7)
        x = .026*cos(i*2.3)
        curl = [v(-.395,.053,z),v(-.194,h*.52,z),v(-.065,h*.9,z),v(.033,h,z),
                v(.129+x,h-.012,z),v(.194+x,h-.053,z),v(.216+x,h-.117,z),v(.188+x,h-.152,z)]
        strand(m,surf,'129b9d' if i%2 else '2bcbc0',curl,[.046,.068,.071,.061,.043,.031,.013,.002],6,15)
        strand(m,surf,'bcfffc',[p+.042*Y for p in curl[2:6]],[.004,.012,.014,.002],4,LIGHT)
        m.vane(surf,v(-.142,.044,z),v(.44-.002*(i-6)**2,.015,z*1.35),.059,Y,'04858a','93ffeb',15)
        m.oval(surf,'abfffc',v(.109+.056*cos(4*i),h+.042,z),(.011,.013,.01),5,LIGHT)


def stream(m, joint, p, q, radius, paint, ridge, count, finish, flared=False):
    # Model eddies in the surface as wind-swept curls. Keep their roots embedded.
    d = unit(q-p)
    u = unit(np.cross(d,Z if abs(d[2])<.95 else X))
    w = np.cross(d,u)
    for i in range(count):
        strand_points = []
        for j in range(7):
            t = j/6
            angle = tau*i/count+1.79*t
            sweep = (-.15 if flared else -.054)*t**3
            wave = 1+.08*sin(t*9+i*7)
            r = (.62+.42*sin(t*2.9))*radius*wave
            strand_points.append(p+(q-p)*t+r*(u*cos(angle)+w*sin(angle))+sweep*X)
        strand(m,joint,ridge if i%3==0 else paint,strand_points,
               np.array([.18,.34,.36,.33,.23,.09,.009])*radius,4,finish)


def strata(m,joint,p,r,paint,edge,phase):
    # A joint-spanning shelf of weathered shale with an undercut lip.
    first = len(m.xyz)
    m.loft(joint,paint,[(p-.46*r*Y,r*.72,r*.71),(p-.19*r*Y,r*1.05,r*.98,edge),
                        (p+.07*r*Y,r*1.08,r*.97),(p+.54*r*Y,r*.76,r*.79)],12,14)
    for i,q in enumerate(m.xyz[first:]):
        a = (i%12)*tau/12+phase
        q += r*v(.126*cos(7*a),.32*sin(a)+.11*cos(5*a),.151*sin(3*a))
        q[1] = max(.005 + .002*sin(i),q[1])
        m.colours[first+i] *= .85+.53*sin(2.4*i+phase)


def muscle(m,joint,a,b,r,paint,edge,finish):
    axis = unit(b-a)
    n = 7 if m.name in ('gog','magog','breeder','fel-breeder') else 10
    m.loft(joint,paint,[(a,.88*r,.84*r),(.73*a+.27*b,1.08*r,r,edge),
                         (.45*a+.55*b,.92*r,.88*r),(.17*a+.83*b,.69*r,.68*r),
                         (b,.55*r,.54*r)],n,finish,axis=axis,across=Z)


def lightning(m, bone, a, b, paint, radius=.012):
    d = unit(b-a)
    side = unit(np.cross(d, Z if abs(d[2]) < .9 else X))
    strand(m, bone, paint, [a, .68*a+.32*b+.043*side, (a+b)/2-.031*side,
                            .36*a+.64*b+.028*side, b], [radius*k for k in (.4,1,.72,.92,.19)], 4, LIGHT)


def glacier(m, bone, c, r):
    # Interlocking slabs, stepping up into long, asymmetric peaks.
    for i in range(5):
        a = i*tau/5+.28*c[1]
        out = r*(cos(a)*X+sin(a)*Z)
        p = c+out*.72
        h = r*(.43+.55*sin(6*c[1]+i)**2)
        m.loft(bone,'77aacf',[(p-.69*r*Y,.46*r,.34*r,'34629a'),
                (p+.05*r*Y,.81*r,.58*r),(p+.23*out+.65*h*Y,.62*r,.48*r,'9ecae0'),
                (p+h*Y+.35*out,.32*r,.29*r,'d7f0ff')],5,15,across=out)
        m.vane(bone,p+.6*out-.55*r*Y,p+.81*out+.61*h*Y,.019,out,'639dc8','ffffff',15)


def current(m, bone, path, tint, width):
    # Taper the ends into the body so a luminous vein never floats off the limb.
    strand(m,bone,tint,path,[width*(.12+.88*sin(t*tau/2)) for t in np.linspace(0,1,len(path))],4,LIGHT)


def living_leg(m, thigh, shin, hip, knee, foot, s, kind, paint, edge):
    # A continuous thigh, patella and calf, with two-weight skin at the knee.
    ankle = foot+v(-.015,.008,.024*s)
    m.loft(shin,paint,[(ankle-.042*Y,.039,.037),(ankle,.043,.039),
        (.61*ankle+.39*knee-.028*X,.063,.056,edge),(.31*ankle+.69*knee-.024*X,.075,.062),
        (knee-.036*Y,.056,.055,paint,blend(shin,thigh,.23)),
        (knee+.007*X,.059,.055,edge,blend(shin,thigh,.52)),
        (knee+.05*Y,.071,.066,paint,thigh),(.37*knee+.63*hip,.103,.086,edge,thigh),
        (hip-.013*Y,.107,.099,paint,thigh),(hip+.064*Y,.075,.071,paint,thigh)],12,10)
    m.loft(shin,paint,[(ankle+v(.054,-.082),.116,.055),(ankle+v(.052,-.057),.12,.061,edge),
                        (ankle+v(.02,-.027),.083,.053),(ankle+.019*Y,.042,.04)],10,10)
    for i in range(5):
        toe = ankle+v(.162-.008*i,-.069,(i-2)*.024*s)
        m.oval(shin,edge,toe,(.042-.004*i,.018,.016-.001*i),6,10)
    hot = kind=='fire'
    if hot:
        fire(m,shin,ankle,1,4)
        fire(m,thigh,knee,1,3)
    for bone,base,dest,r in ((shin,ankle,knee,.063),(thigh,knee,hip,.095)):
        for i in range(3):
            line = []
            for t in np.linspace(0,1,9):
                a = i*tau/3 + 3.2*t + .13*sin(14*t)
                wave = .59+.55*sin(t*2.96)
                line.append(base+t*(dest-base)+r*wave*v(cos(a),0,s*sin(a)))
            current(m,bone,line,'ffad15' if hot else '569aff' if kind=='energy' else '8048aa',.007 if hot else .004)


def legs(m, s, paint, edge, kind):
    thick = kind in ('ice', 'earth')
    hip = v(0,.539,s*.102)
    knee = v(.059+.065*s,.305,s*.146)
    foot = v(-.027+.105*s,.081,s*.186)
    thigh = m.bone('Thigh',0,hip,s)
    shin = m.bone('Shin',thigh,knee,s)
    if kind in ('void','energy','fire'):
        living_leg(m,thigh,shin,hip,knee,foot,s,kind,paint,edge)
        return
    r = .142 if thick else .092
    finish = 15 if kind=='ice' else 14 if kind=='earth' else 10
    n = 6 if thick else 10
    m.loft(thigh,paint,[(knee-.038*Y,r*.81,r*.75),(knee+.058*Y,r,r*.93,edge),
                        (.52*knee+.48*hip,r*1.06,r),(hip,r*.94,r)],n,finish)
    m.loft(shin,paint,[(foot+v(.047,-.077),r*1.41,r),(foot+.022*X,r,r*.86,edge),
                       (foot+.076*Y,r*.87,r*.77),(.35*foot+.65*knee,r*1.06,r*.86,edge),
                       (knee+.019*Y,r*.87,r*.77)],n,finish)
    if kind == 'earth':
        for i in range(5):
            p = foot+v(.022*cos(i*4),.065*i,.023*sin(i*4))
            strata(m,shin if i<4 else thigh,p,.128 if i else .146,paint,edge,i*.63)
    else:
        m.loft(shin,edge,[(foot+v(.082,-.078),.147,r),(foot+v(.067,-.022),.137,r),
                          (foot+.035*Y,.079,r*.81)],n,finish)
        for j in SIDES:
            m.vane(shin,knee+.082*X,foot+v(.105,0,j*r*.72),.034,X,paint,edge,finish,.27)
        if kind == 'ice':
            glacier(m,shin,knee,.119)
            glacier(m,thigh,.39*knee+.61*hip,.144)


# Main colour, exposed ridges and heart light.
PALETTE = {
    'air': ('bdccdc', 'f3f6ff', 'f7ffff'),
    'storm': ('343043', '726881', 'fff3a1'),
    'water': ('096c73', '29beb2', '44ffda'),
    'ice': ('87cadc', 'e0faff', '86efff'),
    'earth': ('47291c', '885532', 'ffad43'),
    'clay': ('38211d', '74402d', 'ff8a21'),
    'flame': ('dd2c04', 'ff8805', 'ffdf4f'),
    'fire': ('e13d03', 'ff9708', 'fffad9'),
    'void': ('100e1d', '271d36', 'a377f7'),
    'energy': ('060e22', '0a1e54', 'e0ffff'),
    'efreet': ('8d2b1d', 'c84d28', 'ffa636'),
}

def palm(m, joint, c, side, paint, edge, finish, r):
    m.loft(joint,paint,[(c-.05*Y,r*.81,r*.39),(c,r,r*.49,edge),
                        (c+.064*Y,r*.68,r*.51)],8,finish)
    for i in range(4):
        x = (1.45-i)*r*.44
        length = (.073 if i==3 else .09)*r/.061
        p = c+v(x,-.027,0)
        strand(m,joint,paint,[p,p+v(x*.23,-length*.53,-side*.009),
               p+v(.024,-length,-side*.022),p+v(.039,-length*.96,-side*.044)],
               np.array([.24,.22,.151,.072])*r,4,finish)
    strand(m,joint,paint,[c+.52*r*X,c+v(1.11*r,-.033,-side*.3*r),
           c+v(r,-.063,-side*.54*r)],[.4*r,.25*r,.134*r],5,finish)


def spirit(name):
    kind = {'earth-elemental':'clay', 'fire-spirit':'flame'}.get(name,name.split('-')[0])
    paint, edge, light = PALETTE[kind]
    earth = kind in ('earth','clay')
    small = kind in ('air','flame')
    heavy = earth or kind in ('ice','water')
    energy = kind in ('energy','void')
    firebody = kind in ('fire','flame')
    cloud = kind in ('air','storm')
    cast = kind in ('storm','fire')
    finish = 15 if kind in ('water','ice') else 14 if earth else 10 if energy or kind=='efreet' else CLOTH
    m = Skin(name, 1.65 if name.endswith('spirit') else 2.15)
    chest = m.bone('Spine',0,v(0,.542))
    r = .18 if heavy else .178 if kind=='storm' else .082 if small else .138
    h = .84 if heavy and kind!='ice' else .92
    m.loft(chest,paint,[(v(0,.449),r*.84,r,paint,0),(v(-.026,.573),r*.84,r*1.12,edge),
        (v(-.032,.682),r,r*1.17),(v(.011,h-.08),r*1.05,r*1.54,edge),
        (v(0,h),r*1.14,r*1.59),(v(.014,h+.064),r*.78,r*.93,edge)],
        7 if kind=='ice' else 12,finish,folds=.081 if earth else 0)
    if cloud or small or kind=='efreet':
        vortex(m,chest,'442d34' if kind=='efreet' else paint,edge,firebody or kind=='efreet')
    elif kind=='water':
        wave(m,chest)
    elif kind=='earth':
        mound = m.bone('Mantle',0,v(0,.472))
        m.loft(mound,paint,[(v(0,.003),.451,.39),(v(-.025,.12),.331,.32,edge),
            (v(-.039,.319),.195,.191),(v(0,.563),.216,.198,edge,0)],18,folds=.21)
        for i in range(6):
            strata(m,mound,v(-.016,.136+.077*i),.335-.034*i,paint,edge,i)
        for i in range(18):
            a = i*tau/18
            d = cos(a)*X+sin(a)*Z
            p = (.427+.057*sin(i*7.8))*d
            m.loft(mound,paint,[(p+.005*Y,.093,.083),(p*.77+.095*Y,.087,.064,edge),
                   (p*.39+(.198+.093*sin(i*2.7)**2)*Y,.041,.065)],5,14,across=d)
    else:
        for s in SIDES:
            legs(m,s,paint,edge,'earth' if earth else kind)
    c = v(.129 if heavy else .05,h+(.095 if heavy else .129 if kind=='storm' else .154))
    head = m.bone('Skull',chest,c-.091*Y)
    skull = .129 if heavy else .077 if small or energy else .086
    m.loft(head,paint,[(c-v(.035,.157),skull,.89*skull),(c-.094*Y,skull*.85,.68*skull),
                        (c-.044*Y,skull*.97,.89*skull),(c,skull,skull,edge),
                        (c+.047*Y,.94*skull,.89*skull),(c+.079*Y,.68*skull,.67*skull),
                        (c+.092*Y,.36*skull,.36*skull)],7 if kind=='ice' else 12,finish)
    if firebody:
        fire(m,head,c,1.12,9 if small else 7)
    if kind=='ice':
        # Faceted visor, broad sternum and stepped, interlocking abdominal plates.
        m.loft(head,paint,[(c+v(.054,-.082),.058,.064),(c+.039*X,.097,.109,edge),
                            (c+.051*Y,.132,.107),(c+v(-.024,.103),.091,.082)],7,15)
        for j in range(4):
            y = .502+j*.092
            r0 = .151+.014*j
            m.loft(chest,'4d91b5',[(v(.035,y),.116,r0*.65),(v(.014,y+.062),r0,r0*1.15,edge),
                   (v(.001,y+.092),r0*.89,r0*1.26,paint)],8,15)
    if kind!='efreet':
        heart(m,chest,v(r*1.025,h-.076),light)
    if earth:
        for i in range(3):
            strata(m,head,c+v(-.051,(i-1)*.067),.159-.024*abs(i-1),paint,edge,i*.94)
        for i in range(3):
            strata(m,chest,v(-.074,h-.189+i*.109),.212,paint,edge,i+.45)
    if cloud or kind=='water':
        # Smooth crown emerging from a bank of rolling mist.
        for i in range(4):
            side = (i-1.5)*.032
            p = c+v(-.034,.041-.012*i,side)
            strand(m,head,paint if i%2 else edge,[p,p+v(-.092,.014),p+v(-.152,-.063),
                   p+v(-.171,-.104),p+v(-.225,-.113),p+v(-.231,-.083)],
                   [.043,.051,.035,.025,.013,.002],5,finish)
        stream(m,chest,v(0,.536),v(-.035,h+.077),r*1.21,paint,edge,7,finish,True)
    if cloud or kind=='water':
        # Scallop the shoulders and swept-back crest, leaving the central stone clear.
        for s in SIDES:
            for j in range(5):
                p = v(.08-.066*j,h-.046+.038*sin(.86*j),s*r*(1.04-.044*j))
                span = r*(.67-.065*j)
                m.oval(chest,paint if j%2 else edge,p,(span*1.08,span,span*.81),8,finish)
            if kind=='air':
                for j in range(3):
                    p = v(.03,.94-.054*j,.089*s)
                    strand(m,chest,edge,[p,p+v(-.134,.034),p+v(-.207,.009),p+v(-.222,-.039),
                           p+v(-.176,-.068),p+v(-.152,-.036)],[.031,.032,.024,.016,.009,.002],5)
    if kind=='storm':
        for s in SIDES:
            a = v(.248,h-.071,s*.044)
            b = v(.123,h+.034,s*.197)
            lightning(m,chest,a,b,'ffdf81',.009)
            lightning(m,chest,b,v(.073,h-.092,s*.31),'ffdf81',.007)
    if energy or kind=='efreet' or firebody:
        for s in SIDES:
            a = v(.047,h-.071,s*.034)
            b = v(.03,h+.016,s*r*1.46)
            muscle(m,chest,a,b,r*.44,paint,edge,finish)
            muscle(m,chest,v(-.065,h-.276,s*.063),b-.037*Y,r*.57,paint,edge,finish)
    for s in SIDES:
        side = Z*s
        if kind in ('water','earth','efreet'):
            eye = c+v(.135 if earth else .117 if heavy else .078,-.01,s*.038)
            m.oval(head,light,eye,(.009,.008,.015),6,LIGHT)
            if kind=='efreet':
                m.tube(head,paint,eye+v(.006,.009,-.028*s),eye+v(-.023,.024,.027*s),.013,.018)
                m.oval(head,edge,c+v(.048,-.034,s*.042),(.038,.019,.036),7,10)
                m.oval(head,paint,c+v(-.018,-.015,s*.081),(.016,.03,.021),7,10)
                if s==1:
                    m.oval(head,paint,c+v(.084,-.026),(.017,.029,.015),7,10)
                    m.oval(head,'4e1713',c+v(.079,-.06),(.008,.006,.034))
                    m.oval(head,paint,c+v(.062,-.075),(.027,.02,.034))
        width = r*1.43
        a = v(0,h-.039+(s*.056 if earth else 0),width*s)
        b = v(.037+.039*s,h-.246,(width+.098)*s)
        d = v(.259+.038*s,h-.311,(width+.124)*s) if earth or kind=='efreet' else v(
            .143+.054*s,h-.472,(width+.14)*s)
        arm = m.bone('Cast' if cast else 'UpperArm',chest,a,s)
        hand = m.bone('Elbow',arm,b,s)
        t = r*(.73 if heavy else .64)
        if earth:
            strata(m,arm,a,t*1.24,paint,edge,2.1)
            strata(m,arm,a-.08*Y,t*1.33,paint,edge,1.3)
            for i in range(6):
                p = a+v(.125*cos(i),.031*sin(i*3),.126*sin(i))
                m.oval(arm,edge if i%3==0 else paint,p,(.049,.057,.046),6,14)
        elif kind in ('storm','energy'):
            m.oval(arm,edge,a,(t*1.21,t*1.37,t*1.22),8,finish)
        else:
            sphere(m,arm,a,t*1.16,paint,finish,10)
        muscle(m,arm,a,b,t,paint,edge,finish)
        m.oval(hand,edge,b,(t*.87,t,t*.87),7,finish)
        muscle(m,hand,b,d,t*.96,paint,edge,finish)
        if energy or small or cloud or kind=='water':
            palm(m,hand,d,s,paint,edge,finish,min(.093,.95*t))
        else:
            if kind=='efreet':
                m.oval(hand,paint,d,(.079,.044,.069),6,finish)
                for i in range(4):
                    base = d+v(.054,-.008,(i-1.5)*.032*s)
                    reach = .076-.007*abs(i-1)
                    strand(m,hand,paint,[base,base+v(reach*.71,.018,.006*i*s),
                           base+v(reach,.054,.008*i*s),base+v(reach*.79,.083-.007*i,.01*i*s)],
                           [.019,.016,.014,.009],4,finish)
                m.tube(hand,edge,d+.046*side,d+v(.014,.064,.104*s),.024,.015,5,finish)
            else:
                m.oval(hand,paint,d,(t*.88,t,t*.86),7,finish)
                m.vane(arm,a+t*X,b+.071*X,.038,X,edge,paint,finish,.48)
        if cast and s>0:
            m.bone('Grip',hand,d+t*X,label='muzzle')
        if earth:
            for i in range(8):
                start,end,joint = (a,b,arm) if i<4 else (b,d,hand)
                u = i/4 if i<4 else (i-4)/3
                p = (1-u)*start+u*end
                strata(m,joint,p,t*(.95+.13*sin(i*5)),paint,edge,i*.37)
            for i in range(5):
                p = d+v(.081-.008*i,-.058,(i-2)*.046)
                m.oval(hand,paint,p,(.049,.057,.044),6,14)
                m.spike(hand,paint,p,p-v(.002,.066+.081*cos(i)**2),.009,14)
                q = p-v(.002,.096+.081*cos(i)**2)
                m.oval(hand,edge,q,(.005,.009,.005),4,14)
            for j in range(3):
                p = v(.103-.052*j,h+.031,s*.134)
                strand(m,chest,paint,[p,p+v(-.119,.053,s*.045),p+v(-.205,-.038,s*.039),
                       p+v(-.255,-.151,s*.02)],[.047,.062,.047,.006],6,14)
        if cloud or kind=='water':
            stream(m,arm,a+.032*Y,b-.063*Y,t,paint,edge,5,finish,True)
            stream(m,hand,b,d,t*.91,paint,edge,4,finish)
            if kind=='water':
                stream(m,arm,a-side*.092,a+side*.122,t,paint,'85e9e9',3,finish)
        if kind=='ice':
            glacier(m,chest,v(-.035,h,s*.13),.139)
            glacier(m,arm,a,.155)
            glacier(m,hand,b,.121)
            glacier(m,hand,d,.119)
            for i in range(4):
                p = a+v((i-2)*.063,.044,s*.069)
                m.spike(arm,edge,p,p+v(-.063,.101+.047*sin(i)**2,s*.088),.067,15)
                m.spike(hand,paint,b+v(.018*i,0,s*.044),b+v(-.109,.079,s*(.184-.021*i)),.059,15)
                m.loft(hand,paint,[(d+v(.04,-.141,(i-1.5)*.064),.031,.028),
                       (d+v(.08,-.061,(i-1.5)*.071),.067,.044,edge),
                       (d+v(.071,.011,(i-1.5)*.069),.043,.038)],5,15)
            p = v(.039,h-.044,s*.13)
            m.loft(chest,'3b799c',[(p-.119*Y,.12,.068),(p-.047*Y,.161,.125),
                   (p+.021*Y,.181,.136,edge),(p+.092*Y,.092,.096,paint)],7,15)
        if firebody:
            for joint,p in ((arm,a),(hand,b),(hand,d)):
                fire(m,joint,p,.82 if small else 1.06,5 if small else 3)
            if cast:
                sphere(m,hand,d,t*.97,'ffed88',sides=8)
        if kind=='efreet':
            m.loft(arm,paint,[(a-.098*Y,.063,.078),(a-.008*Y,.113,.11,edge),
                   (a+.067*Y,.092,.081),(a+.1*Y,.046,.039)],9,10)
        if kind in ('storm','energy'):
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(r*1.22,h-.07),a)):
                off = (side+.84*X)*.65*t
                lightning(m,joint,start+off,end+off,light)
                lightning(m,joint,start+off,(start+end)/2+1.6*off,light,.008)
        if kind=='efreet':
            m.loft(chest,paint,[(v(.092,h-.153,s*.092),.051,.074),
                   (v(.111,h-.121,s*.097),.073,.089,edge),
                   (v(.099,h-.062,s*.091),.081,.109,edge),
                   (v(.081,h+.002,s*.097),.049,.081)],10,10)
            for i in range(3):
                p = v(.104-.012*i,h-.189-i*.063,.044*s)
                m.oval(chest,edge,p,(.048,.042,.05),7,finish)
        if energy or kind=='fire':
            m.loft(chest,paint,[(v(.082,h-.139,s*.097),.037,.067),
                   (v(.113,h-.079,s*.092),.069,.093,edge),
                   (v(.074,h-.011,s*.086),.071,.11)],11,finish)
            for j in range(3):
                p = v(.173-.011*j,h-.077-.021*j,s*.016)
                current(m,chest,[p,p+v(.01,.012,s*.06),p+v(-.021,.021,s*.117),
                        p+v(-.055,.046,s*.177),a+.036*X],light,.005)
        if energy:
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(.113,.571),a)):
                stream(m,joint,start,end,t*.84,paint,edge,2,finish)
                for i in range(2):
                    u = .46*i
                    p = (1-u)*start+u*end+.074*(cos(i*4)*X+sin(i*4)*side)
                    m.oval(joint,light,p,(.011,.013,.011),5,LIGHT)
                if kind=='energy':
                    lightning(m,joint,start+side*.067,end+side*.118,'5698ff')
                else:
                    lightning(m,joint,start+side*.067,end+side*.094,'8855c4',.006)
        if kind=='efreet':
            p = .34*b+.66*d
            along = unit(d-b)
            m.loft(hand,BRONZE,[(p-.062*along,.084,.084),(p-.052*along,.093,.093,GOLD),
                   (p-.044*along,.084,.084,GOLD),(p+.023*along,.081,.081),
                   (p+.026*along,.091,.091,GOLD),(p+.036*along,.088,.088,GOLD)],10,METAL,along,Z)
            m.tube(hand,'21828e',p-.044*along,p+.026*along,.087,n=10,finish=METAL)
            chain = m.bone('Censer',hand,p,s)
            for i in range(4):
                arc(m,chain,p-Y*(.098+.047*i),Y,X if i%2 else Z,.035,.01,BRONZE,steps=7)
            m.vane(chest,a-side*.059,v(.15,.55,s*.046),.042,X,edge,paint,TEAM)
    return m


def drape(m,bone,colour,border,sections,n,fray=False):
    """Fold an open velvet mantle over the shoulders, with a bound curved edge."""
    start = len(m.xyz)
    edges = [[],[]]
    for j,(y,x,r,w,slit) in enumerate(sections):
        for i in range(n):
            angle = slit+(tau-2*slit)*i/(n-1)
            if not fray:
                # Uneven radial pleats open towards the trailing hem.
                angle += .08*sin(4*angle+3*y)*sin((angle-slit)*tau/(tau-2*slit))
            direction = v(cos(angle),0,sin(angle))
            fold = .13*(i%2) if fray else .05*(1-cos(i*2.7+.3*y))+.054*sin(7*angle+y)
            p = v(x,y)+direction*v(r,0,w)*(1-fold)
            if j==0:
                p[1] += .025*sin(angle*4)**2 if y<.03 else .064*cos(angle)
                if fray:
                    p[1] -= .117*sin(i*1.73)**2
            m.point(bone,p,border if j==0 and fray else colour,CLOTH)
            if not fray:
                m.colours[-1] *= 1.15-3.2*fold
            if i in (0,n-1):
                edges[int(i>0)].append(p)
            if i and j:
                a = start+(j-1)*n+i-1
                m.tris.extend([(a,a+n,a+1),(a+1,a+n,a+n+1)])
    for path in edges:
        strand(m,bone,border,path,[.009 if fray else .005]*len(path),5,13 if not fray else CLOTH)
    if not fray:
        hem = m.xyz[start:start+n]
        strand(m,bone,border,hem,[.004]*n,4,13)


def velvet(m, chest, cloth):
    # Fluting that travels down from the clasp into broad puddled folds at the foot.
    sections = [(.008,-.064,.293,.311),(.033,-.056,.275,.293),(.074,-.046,.241,.257),
                (.169,-.037,.213,.236),(.284,-.022,.184,.221),(.431,-.009,.143,.179),
                (.634,0,.126,.159),(.815,0,.145,.18),(.913,0,.119,.172),(.973,0,.081,.087)]
    n = 64
    start = len(m.xyz)
    for j,(y,x,r,w) in enumerate(sections):
        joint = 0 if y<.1 else blend(0,chest,min(1,y/.615)) if y<.615 else chest
        for i in range(n):
            a = -i*tau/n
            phase = a*15+.8*sin(5*a+3*y)+sin(a*3+2*y)
            k = .9+.081*cos(phase)+.055*cos(phase*2)-.024*sin(a*7)
            drape_angle = a + .17*(1-y)*sin(2*a+y)
            height = y+.034*(1-y)*sin(phase*.5)**2
            p = v(x+r*k*cos(drape_angle),height,w*k*sin(drape_angle))
            m.point(joint,p,cloth,CLOTH)
            m.colours[-1] *= .84+.42*cos(phase)
        if j:
            m.join(start+n*(j-1),n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])


def winding_sheet(m,chest,cape,cloth,trim,wail):
    # The hem pools beneath the joined hands. The outer cloth is pulled
    # backwards from the shoulders and breaks into pointed streamers.
    rings = [(.012,-.07,.293,.276),(.047,-.053,.237,.241),(.134,-.036,.203,.219),
             (.309,-.029,.146,.181),(.576,-.009,.112,.127),(.771,.016,.147,.162),
             (.888,-.012,.121,.189),(.963,0,.076,.083)]
    start = len(m.xyz)
    m.loft(chest,cloth,[(v(x,y),r,w,trim if y<.03 else cloth,
          blend(0,chest,min(1,y/.52)) if y<.52 else chest) for y,x,r,w in rings],32)
    for i,p in enumerate(m.xyz[start:]):
        j,k = divmod(i,32)
        y,x,_,_ = rings[j]
        a = k*tau/32
        fold = .137*sin(11*a+y*4)+.065*sin(5*a+2*y)+.024*cos(3*a)
        p += (p-v(x,y))*fold
        p[1] += .053*(1-y)**3*sin(13*a+.72*j)**2
        m.colours[start+i] *= .83+2.25*fold
    n = 35
    start = len(m.xyz)
    for j,(y,x,r,w) in enumerate(((.042,-.251,.344,.302),(.179,-.171,.286,.274),
            (.361,-.113,.261,.232),(.619,-.065,.194,.207),(.808,-.042,.16,.238),
            (.925,-.012,.143,.213),(.977,0,.082,.107))):
        for i in range(n):
            a = .71+(tau-1.42)*i/(n-1)
            fold = .081*sin(i*2.35+2*y)+.077*sin(i*1.35+4*y)
            p = v(x,y)+v(r*cos(a),0,w*sin(a))*(1-fold)
            p[1] += (.209 if j==0 else .058 if j==1 else .018)*sin(2.08*i)**2
            p[0] -= .121*(1-y)*sin(i*.67)**2
            m.point(cape,p,trim if (i==0 or i==n-1 or j==0) else cloth,CLOTH)
            m.colours[-1] *= .87-2.86*fold
            if j and i:
                prev = start+(j-1)*n+i-1
                m.tris.extend([(prev,prev+n,prev+1),(prev+1,prev+n,prev+n+1)])
    for i in range(2,n-1,3):
        h = m.xyz[start+i]
        d = unit(h-v(-.142,h[1]))
        m.vane(cape,m.xyz[start+i+n*5],h+v(-.101,.031)+.054*d,.069,d,
               trim,cloth,CLOTH,.65)
    drape(m,cape,'5c302d' if wail else cloth,trim,[(.681,-.024,.22,.314,.56),
        (.804,-.019,.19,.276,.37),(.924,0,.174,.196,.24),(.96,0,.129,.124,.21)],23,True)


def shroud(name):
    ghost = name in ('specter','banshee')
    wail = name=='banshee'
    magic = name=='magic-elemental'
    m = Skin(name,1.52 if ghost else 2.07)
    chest = m.bone('Spine',0,v(0,.57))
    cape = m.bone('Mantle',chest,v(-.06,.86))
    head = m.bone('Gaze' if ghost else 'Skull',chest,v(.017,.952))
    cloth = ('352932' if wail else '565459') if ghost else ('30374a' if magic else '2b252b')
    trim = ('927560' if wail else '928e8c') if ghost else ('810c1b' if magic else '651522')
    border = 'b28255' if magic or wail else '907c76' if ghost else '763437'
    if ghost:
        winding_sheet(m,chest,cape,cloth,trim,wail)
    else:
        velvet(m,chest,cloth)
    if magic:
        drape(m,cape,trim,border,[(.008,-.124,.43,.439,.764),(.068,-.101,.363,.389,.72),
              (.29,-.06,.253,.313,.68),(.62,-.037,.21,.274,.65),(.83,-.014,.193,.249,.42),
              (.936,0,.173,.206,.24),(.982,0,.113,.125,.19)],57)
    if not ghost:
        for j in range(2):
            drape(m,cape,trim,border,[(.641+j*.097,-.031,.221,.313+j*.018,.8-.19*j),
                  (.738+j*.063,-.027,.192,.28,.62-.18*j),(.824+j*.037,-.01,.185,.25,.43),
                  (.916+j*.015,0,.163,.216,.23),(.986+.011*j,0,.123,.14,.12)],45)
        for s in SIDES:
            path = [v(-.124,.962,.064*s),v(-.058,.936,.154*s),v(.076,.927,.139*s),
                    v(.137,.889,.088*s),v(.172,.858,.038*s)]
            strand(m,cape,border,path,[.009,.012,.014,.009,.006],6,13)
            m.oval(chest,border,v(.169,.861,.063*s),(.011,.013,.012),7,13)
    c = v(.049,1.068)
    if wail:
        m.loft(head,'8c8883',[(v(0,.889),.089,.091),(v(.018,.977),.051,.055),
               (v(.066,1.032),.059,.063),(v(.089,1.104),.082,.078)],10,10)
    else:
        m.loft(head,STEEL if magic else trim,[(c-v(.05,.133),.137,.137),(c-.039*Y,.108,.107),
              (c+.044*Y,.105,.1),(c+.091*Y,.079,.081),(c+.111*Y,.034,.041)],
              18,METAL if magic else CLOTH)
    face = c+.057*X
    m.loft(head,'bbbcbf' if wail else '170d18',[(face-.088*Y,.053,.041),
           (face-.046*Y,.072,.062),(face+.023*Y,.079,.078),(face+.079*Y,.048,.045)],12,10)
    if not ghost:
        for j in range(2 if magic else 3):
            points = []
            for a in np.linspace(0,tau,24):
                w = (.086+.013*j)*(.91+.14*cos(a))
                points.append(face+v(.061-.024*j+.015*cos(a),(.094+.011*j)*cos(a),w*sin(a)))
            strand(m,head,BRONZE if magic else trim,points,[.008 if magic else .015]*24,5,13 if magic else CLOTH)
    elif not wail:
        # A long open cowl whose sides fall well below the shadowed face.
        n = 27
        start = len(m.xyz)
        for j,(y,x,w,r,slit) in enumerate(((.743,-.017,.252,.21,.78),(.893,-.022,.215,.169,.55),
             (1.013,.018,.131,.148,.49),(1.112,.045,.112,.156,.54),
             (1.161,.067,.091,.128,.21),(1.188,.079,.049,.079,0))):
            for i in range(n):
                a = slit+(tau-2*slit)*i/(n-1)
                k = 1+.079*cos(i*2.31+2*y)
                p = v(x+r*k*cos(a),y+.031*(1-y)*cos(8*a),w*k*sin(a))
                m.point(head,p,trim if i in (0,n-1) else cloth,CLOTH)
                if i and j:
                    u = start+(j-1)*n+i-1
                    m.tris.extend([(u,u+n,u+1),(u+1,u+n,u+n+1)])
        # Close the crown beneath the veil.
        top = m.point(head,c+v(.029,.133),trim,CLOTH)
        for i in range(n-1):
            m.tris.append((top,start+5*n+i+1,start+5*n+i))
        for edge in (0,n-1):
            path = [m.xyz[start+n*i+edge] for i in range(6)]
            strand(m,head,trim,path,[.004,.009,.011,.008,.006,.003],5)
        for i in range(2,n-2,3):
            a = m.xyz[start+n+i]
            b = m.xyz[start+i]
            m.vane(head,a,b+v(-.049,-.129-.082*sin(6.7*i),.018*sin(i)),.047,
                   unit(v(-.66,0,sin(i))),cloth,trim,CLOTH,.49)
    for s in SIDES:
        side = Z*s
        m.vane(chest,v(.096,.96,s*.112),v(.153,.824,s*.031),.016,X,trim,cloth,TEAM)
        if ghost:
            eye = face+v(.072,.014,s*.031)
            m.oval(head,'192132' if wail else '6be7ff',eye,(.009,.008,.009),5,CLOTH if wail else LIGHT)
            p = v(.012,.833,s*.164)
            b = v(.048,.643,s*.186)
            d = v(.201,.65+s*.032,s*.021)
            arm = m.bone('Prayer',chest,v(.063,.833),s)
            m.loft(arm,cloth,[(p,.081,.086),(.5*(p+b),.093,.082),(b,.076,.067)],8,
                   axis=b-p,across=X,folds=.16)
            m.loft(arm,cloth,[(b,.095,.086),(.64*b+.36*d,.111,.114),
                   (d-.027*X,.074,.076,trim),(d-.014*X,.076,.082,trim)],9,
                   axis=d-b,across=Y,folds=.14)
            m.oval(arm,'abb5bd',d,(.042,.045,.059))
            for j in range(4):
                a = d+v(.022,.016-j*.014,.031*s)
                m.tube(arm,'ada197',a,a+v(.012,-.036,-.074*s),.009,.006,5)
                m.vane(arm,b+side*.083+j*.027*X,b+v(-.139+j*.029,-.308+.059*sin(j*4)),
                       .055,side,trim,cloth)
            if wail:
                m.tube(head,'766969',eye+.011*Y,eye+v(-.021,.024,s*.032),.009,.016)
                a = v(.015,.913,s*.177)
                m.loft(cape,'4b3329',[(a-.031*Y,.131,.079,BRONZE),
                       (a+.027*Y,.106,.064),(a+.054*Y,.057,.046)],8,13)
                m.oval(cape,BRONZE,v(.154,.886,.054*s),(.017,.027,.022),6,METAL)
        elif magic:
            for j in range(7):
                path = []
                for i in range(9):
                    z = .076*(i/4-1)
                    y = .096-j*.031+.78*s*z
                    if y*y+z*z<.0085:
                        path.append(face+v(.04+.047*(1-95*(z*z+y*y))**.5,y,z))
                if len(path)>1:
                    strand(m,head,'cbb095',path,[.0045]*len(path),5,13)
    if ghost:
        m.bone('Grip',head,face+v(.103,-.057 if wail else .014),label='muzzle')
        if wail:
            jaw = m.bone('Jaw',head,face-.023*Y)
            m.oval(jaw,'190f19',face+v(.068,-.056),(.017,.045,.026),9)
            m.oval(head,'b9b3b0',face+v(.078,-.009),(.014,.028,.011),6)
            m.tube(head,BRONZE,c+.036*Y,c+.064*Y,.107,.099,14,METAL)
            for i in range(7):
                p = c+v(.069*cos(i*4),.065,.104*sin(i*4))
                m.spike(head,'6d3d2c',p,p+v(-.025,.067+.029*sin(i)**2),.019)
                flow = sin(4*i)
                strand(m,head,'cbc6bd' if i%2 else '918e8d',[p-.036*Y,p+v(-.074,.042*flow,.022*flow),
                       p+v(-.146,.049*flow-.024,.052*flow),p+v(-.214,.076*flow-.084,.063*sin(i)),
                       p+v(-.281,.104*flow-.137,.077*sin(i)),p+v(-.341,.124*flow-.146,.081*sin(i)),
                       p+v(-.424,.164*flow-.138,.085*sin(i)),p+v(-.493,.192*flow-.156,.086*sin(i)),
                       p+v(-.56-.079*sin(i*7),.244*flow-.228,.084*sin(i))],
                       [.036,.037,.031,.028,.022,.017,.011,.007,.001],4,FUR)
    else:
        heart(m,chest,v(.145,.858),'96ddff' if magic else 'ac61ef',magic)
    return m


def demon_head(m, chest, c, paint, upgrade, queen=False):
    head = m.bone('Skull',chest,c-.071*Y)
    jaw = m.bone('Jaw',head,c-.046*Y)
    r = .077 if queen else .117
    m.loft(head,paint,[(c-.099*Y,r*.41,r*.61),(c-.039*Y,r*.85,r*.9),(c,r,r),
        (c+.042*Y,r*.95,r*.91),(c+.079*Y,r*.61,r*.59)],10,10)
    if queen:
        m.oval(jaw,paint,c+v(.043,-.063),(.032,.026,.037),7,10)
        m.oval(head,'31121a',c+v(.066,-.046),(.012,.006,.029),6)
        m.oval(head,paint,c+v(.069,-.021),(.018,.021,.013),6,10)
    else:
        m.oval(head,'31141b',c+v(.089,-.052),(.087,.061,.092),9)
        m.oval(jaw,paint,c+v(.083,-.093),(.089,.043,.088),9,10)
        m.oval(head,paint,c+v(.114,-.014),(.071,.034,.069),8,10)
    for s in SIDES:
        side = s*Z
        eye = c+v(.89*r,.003,s*r*.46)
        m.oval(head,'ff9e1d',eye,(.01,.009,.014),6,LIGHT)
        m.tube(head,paint,eye+v(.009,.009,-.024*s),eye+v(-.035,.035,.043*s),
               .011 if queen else .016,.023,7,10)
        if not queen:
            for i in range(5):
                p = c+v(.174-.003*i*i,-.023,s*(.009+.017*i))
                m.spike(head,IVORY,p,p+v(.006,-.031-.008*sin(i*2)**2),.011)
                m.spike(jaw,IVORY,p-.063*Y,p+v(.007,-.039),.009)
            m.spike(jaw,paint,c+v(.09,-.105,s*.058),c+v(.149,-.159,s*.031),.031)
            m.oval(head,'411723',c+v(.173,-.014,s*.031),(.009,.009,.009),5)
        for i in range(3 if queen and upgrade else 1):
            p = c+v(.025-.027*i,.057,r*.67*s)
            height = (.28 if upgrade else .147)-.053*i
            if queen:
                # The horns fork outwards and then sweep in over the crown.
                strand(m,head,'4c3025',[p,p+v(-.042,.046,.023*s),
                       p+v(-.089,height*.51,(.042+.013*i)*s),
                       p+v(-.168,height*.64,(.068+.014*i)*s),
                       p+v(-.208,height*.83,.089*s),p+v(-.196,height,.106*s),
                       p+v(-.141,height*1.17,.084*s)],
                       [.021,.024,.021,.016,.011,.007,.001],5,7)
            else:
                height *= .63
                strand(m,head,'5b3026',[p,p+v(-.032,.052,.049*s),p+v(-.105,height*.57,.082*s),
                       p+v(-.181,height*.48,.102*s),p+v(-.251,height*.79,.104*s),
                       p+v(-.268,height,.092*s)],[.034,.037,.031,.022,.012,.001],6,7)
        if queen:
            for i in range(4):
                p = c+v(-.044,.021,s*i*.019)
                strand(m,head,'281617' if i%2 else '4a2824',
                       [p,p+v(-.087,-.085,.024*s),p+v(-.196,-.177,.039*s),
                        p+v(-.229,-.283,.083*sin(3*i)),p+v(-.341-.034*i,-.373,.07*sin(i))],
                       [.033,.036,.027,.018,.001],5,FUR)
            m.spike(head,paint,c+side*.06,c+v(-.062,.025,.146*s),.026,10)
        else:
            m.spike(head,paint,c+side*.093,c+v(-.062,-.074,.183*s),.043,10)
    return head


def firethrower(name):
    large = name=='magog'
    m = Skin(name,1.43 if large else 1.24)
    paint = '772b26' if large else '993f2e'
    chest = m.bone('Spine',0,v(-.097,.47))
    m.loft(chest,paint,[(v(-.107,.351),.119,.122,paint,0),
         (v(-.145,.462),.086,.096,paint,blend(0,chest,.53)),
         (v(-.129,.532),.088,.097),(v(-.124,.633),.119,.129),
         (v(-.081,.747),.161,.179),(v(-.048,.815),.172,.153),
         (v(.038,.906),.141,.112),(v(.104,.935),.089,.069)],10,10)
    m.loft(0,'443023',[(v(-.096,.32),.147,.169),(v(-.096,.436),.128,.134)],10,7,folds=.19)
    for i in range(11):
        d = X*cos(tau*i/11)+Z*sin(tau*i/11)
        m.vane(0,v(-.096,.44)+.12*d,v(-.096,.213+.072*sin(i*4))+.178*d,.063,d,
               '62442b','36241c',TEAM if i==5 else 7,.29)
    m.tube(0,'56402a',v(-.096,.392),v(-.096,.431),.152,.147,10,7)
    head = demon_head(m,chest,v(.191,.883),paint,large)
    for i,(x,y) in enumerate(((.184,.951),(.128,.937),(.078,.91),(.026,.848),
                              (-.036,.825),(-.084,.797),(-.13,.755),(-.167,.705),(-.196,.647))):
        a = v(x,y)
        m.spike(head if i<2 else chest,'693427',a,a+v(-.114,.117 if large else .086),.029,10)
    if large:
        m.tube(chest,BRONZE,v(.075,.802),v(.117,.858),.155,.157,10,METAL)
    ball = v(.441,.591) if large else v(-.081,.949,.344)
    # Both hands pivot around the same point to keep the large fireball cupped.
    throw = m.bone('Cast' if large else 'Prayer',chest,v(0,.766))
    for s in SIDES:
        hip = v(-.087,.411,s*.084)
        knee = v(.071+s*.071,.259,s*.153)
        ankle = v(-.086+s*.146,.096,s*.181)
        thigh = m.bone('Thigh',0,hip,s)
        shin = m.bone('Shin',thigh,knee,s)
        muscle(m,thigh,hip,knee,.084,paint,'ad4732',10)
        hock = .3*knee+.7*ankle-.069*X
        m.loft(shin,paint,[(knee+.028*Y,.041,.045),(knee,.055,.052),
               (.57*knee+.43*hock,.061,.048,'ad4633'),(hock,.032,.033),
               (ankle,.031,.029),(ankle+v(.026,-.036),.047,.048),
               (ankle+v(.063,-.064),.087,.058),(ankle+v(.081,-.089),.078,.057)],
               7,10,-Y,X)
        for j in (-1,0,1):
            p = ankle+v(.139,-.041,.033*j)
            strand(m,shin,'b09475',[p-.035*X,p+.003*Y,p+v(.028,-.013,.009*j),p+v(.052,-.049,.016*j)],
                   [.026,.022,.015,.001],4,7)
        a = v(.012,.758,s*.146)
        b = v(.151,.553,s*.241) if large or s<0 else v(-.218,.693,.267)
        d = ball+v(-.026,-.059,s*(.113 if large else 0)) if large or s>0 else v(.356,.434,-.296)
        arm = throw if large or s>0 else m.bone('UpperArm',chest,a,s)
        m.oval(arm,paint,a,(.091,.102,.088),7,10)
        muscle(m,arm,a,b,.061,paint,'ad402c',10)
        muscle(m,arm,b,d,.046,paint,'ab4328',10)
        for i in range(3):
            p = v(-.037+.036*i,.589+.049*i,.108*s)
            m.vane(chest,p,p+v(-.147,.082,.043*s),.037,s*Z,paint,'c66848',10,.48)
        m.oval(arm,paint,d,(.051,.042,.053),6,10)
        for i in range(4):
            root = d+v(.018,.021*i-.027,(.014+.009*i)*s)
            towards = v(.078,.039*i-.031,.018*s)
            if not large and s<0:
                towards = v(.102+.021*sin(i),.046*i-.071,.016*s)
            end = root+towards
            strand(m,arm,paint,[root,.5*(root+end)+.019*Y,end,end+v(.029,-.039,-.021*s)],
                   [.017,.015,.011,.002],4,10)
        if large:
            m.tube(arm,BRONZE,.67*b+.33*d,.21*b+.79*d,.061,.055,8,METAL)
    sphere(m,throw,ball,.123 if large else .083,'ff8c09',sides=9)
    fireball(m,throw,ball,1.16 if large else .76,6)
    m.bone('Grip',throw,ball,label='muzzle')
    return m


def queen(name):
    fel = name=='fel-breeder'
    m = Skin(name,2.25 if fel else 1.99)
    shell = '5c2d23' if fel else '604131'
    paint = 'a16653' if fel else 'b1856c'
    abdomen = 'ab3928' if fel else '99665e'
    chest = m.bone('Spine',0,v(.196,.526))
    sac = m.bone('Tail',0,v(.114,.351))
    m.loft(chest,paint,[(v(.16,.263),.141,.163,shell,sac),
                (v(.2,.372),.184,.174,shell,blend(sac,chest,.45)),
                (v(.224,.493),.168,.155,shell),(v(.234,.596),.13,.131,shell),
                (v(.231,.697),.087,.093),(v(.251,.804),.093,.118),
                (v(.268,.863),.121,.129),(v(.259,.926),.091,.134),
                (v(.267,.967),.05,.058),(v(.298,1.024),.042,.046)],10,10)
    demon_head(m,chest,v(.326,1.057),paint,fel,True)
    # The underside drags while the crown of the egg sac arches up behind the waist.
    rings = []
    for i in range(25):
        t = i/24
        h = .019+(.336 if fel else .267)*sin(t*2.83)**.85
        p = v(-.779+1.016*t,.048+.92*h+.19*t)
        k = (.95,1.03,1.05,1.)[i%4]
        rings.append((p,h*.9*k,h*k,shell if i%4==0 else abdomen))
    # Deep creases divide the segmented hide. The darker undersides taper
    # towards the sternum underneath the softer, domed abdominal plates.
    start = len(m.xyz)
    m.loft(sac,abdomen,rings,16,14,axis=X,across=Z)
    for i,p in enumerate(m.xyz[start:]):
        j,k = divmod(i,16)
        p[0] += .066*sin(k*tau/16)*sin(j*tau/48)
        m.colours[start+i] *= .78-.39*sin(k*tau/16)
    for s in SIDES:
        side = Z*s
        # The opposing legs of each successive pair alternate with the stride.
        for i in range(3):
            a = v(.182-i*.189,.381,(.121+.025*i)*s)
            b = a+v(.092-.079*i,.027,.194*s)
            d = v(.418-.32*i,.107,s*.398)
            tip = d+v(.086-.056*i,-.102,.044*s)
            joint = m.bone('Haunch',0,a,-s if i==1 else s,str(i))
            shin = m.bone('Hock',joint,b,-s if i==1 else s,str(i))
            m.loft(joint,shell,[(a,.057,.052),(.4*a+.6*b+.013*Y,.048,.045,paint),
                   (b,.038,.033)],6,16,b-a,X)
            m.loft(shin,shell,[(b+.027*Y,.021,.027),(b,.056,.046,paint),
                   (.71*b+.29*d,.047,.034),(.33*b+.67*d,.019,.016,paint),
                   (d,.024,.021),(tip,.008,.009)],6,16,d-b,X)
            for k in SIDES:
                m.spike(shin,'42251c',tip+.024*Y,tip+v(.036,.001,.036*k),.013)
            m.spike(joint,shell,b,b+v(.026,.061,s*.036),.025)
        p = v(.261,.887,.129*s)
        b = p+v(-.026,-.197,.084*s)
        d = b+v(.201,-.112,.031*s)
        arm = m.bone('UpperArm',chest,p,s)
        hand = m.bone('Elbow',arm,b,s)
        m.oval(arm,shell,p,(.058,.061,.061),7,16)
        muscle(m,arm,p,b,.043,paint,'bd775b',10)
        muscle(m,hand,b,d,.038,paint,'b07554',10)
        m.oval(hand,paint,d,(.037,.028,.034),7,10)
        for i in range(4):
            root = d+v(.023,0,(i-1.5)*.017)
            strand(m,hand,'59372c',[root,root+v(.048,-.039,.011*i*s),
                   root+v(.064,-.096,.013*i*s),root+v(.048,-.154+.013*i,.014*i*s)],
                   [.011,.009,.007,.001],4,10)
        for i,(x,y,r) in enumerate(((.379,.879,.123),(.367,.829,.111),(.341,.776,.108),
               (.323,.72,.091),(.34,.659,.099),(.363,.597,.127),(.375,.536,.154),(.399,.469,.165))):
            front = v(x,y)
            m.loft(chest,shell,[(front-.012*X,.026,.008),
                   (front+v(-.025,.028,s*r*.56),.031,.016),
                   (front+v(-.103,.073,s*r),.022,.017,paint),
                   (front+v(-.159,.088,s*r*.89),.004,.003)],
                   5,16,side,Y)
            if fel and i%2==0:
                m.vane(chest,front,front+v(-.081,.059,s*r),.009,X,'ef4312','821904',LIGHT,.18)
        m.vane(chest,v(.348,.923,s*.086),v(.344,.734),.017,X,paint,shell,TEAM,.58)
        for i in range(3):
            c,r,_,_ = rings[7+i*5]
            p = c+side*r*.996
            if fel:
                arc(m,sac,p,X,Y,.052,.009,'98602d',steps=8)
                m.oval(sac,'ff5415',p,(.042,.049,.016),7,LIGHT)
            else:
                for k in range(4):
                    a = p+v(.013*k,.035*k,-.004*k*k*s)
                    m.vane(sac,a,a+v(-.107,.046,-.024*s),.034,side,abdomen,shell,14,.33)
            # Tiny horned imps cradle the ridges of the abdomen.
            if i==1:
                continue
            q = p+v(-.017,.141,-.035*s)
            m.oval(sac,shell,q,(.048,.077,.046),6)
            m.oval(sac,paint,q+.065*Y,(.044,.053,.041),7)
            for k in SIDES:
                m.spike(sac,shell,q+v(.025*k,.091),q+v(.055*k,.141),.016)
                m.oval(sac,'ffba42',q+v(.016*k,.065,s*.032),(.011,.013,.012),5,LIGHT)
                m.tube(sac,paint,q+.041*Y,q+v(.071*k,-.045,.009*s),.021,.009)
        if not fel:
            for i in range(3):
                p = v(-.273+.153*i,.641-.021*abs(i-1),s*.055)
                m.oval(sac,'7b3325',p,(.051,.039,.037),6,10)
                m.oval(sac,'aa432a',p+v(.047,.036),(.031,.041,.027),6,10)
                m.spike(sac,shell,p+v(.039,.062),p+v(.016,.095),.012)
                strand(m,sac,shell,[p,p+v(-.089,.024),p+v(-.126,.083),
                       p+v(-.083,.112),p+v(-.061,.079)],[.012,.01,.007,.006,.001],4,10)
    return m
