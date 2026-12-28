"""Spirits of the Wheel, funeral shades and the unbound demons."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, METAL, PALE,
                  SIDES, STEEL, TEAM, Skin, X, Y, Z, blend, unit, v)


def model(name):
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
    steps = 30 if complete else 12
    normal = unit(np.cross(u,w))
    stamps = []
    first = len(m.xyz)
    for i, angle in enumerate(np.linspace(start, start+span, steps+1)):
        direction = u*cos(angle)+w*sin(angle)
        p = c+direction*radius
        width = .044 if complete else .013+.088*sin(i*tau/(2*steps))**.61
        for offset, relief, paint in ((-1,0,GOLD),(-.83,.009,EDGE),(0,.004,BRONZE),
                                      (.83,.009,EDGE),(1,0,GOLD),(0,-.013,'613d23')):
            m.point(band,p-normal*(offset*width)+direction*relief,paint,13)
        if i:
            m.join(first+(i-1)*6,6)
        if (complete and i%10==2) or (not complete and i in (3,6,9)):
            stamps.append((p+.007*direction,direction,width*.64))
    if not complete:
        end = len(m.xyz)-6
        for j in range(1,5):
            m.tris.extend([(first,first+j+1,first+j),(end,end+j,end+j+1)])
    for p,d,r in stamps:
        m.sun(band,p,d,r,False,4)


def orb(name):
    large = name == 'worldwatcher'
    m = Skin(name, 1.46 if large else 1.05)
    c = v(0,.736)
    core = m.bone('Spine',0,c)
    eye = m.bone('Skull',core,c)
    r = .364 if large else .294
    sphere(m,core,c,r,'f7c589',LIGHT,22)
    front = c+(r-.035)*X
    if large:
        for i,(size,colour,finish) in enumerate(((.121,IVORY,LIGHT),(.094,'db9422',METAL),
                                                  (.062,GOLD,LIGHT),(.041,'55310d',METAL))):
            p = front+i*.021*X
            m.tube(eye,colour,p,p+X*.028,size,size*.89,14,finish)
        m.oval(eye,IVORY,front+v(.095,.023,.014),(.018,.019,.016),6,LIGHT)
        for side in SIDES:
            points = [c+v(.31+.078*sin(t),side*.116*sin(t),.188*cos(t))
                      for t in np.linspace(0,tau/2,11)]
            strand(m,eye,GOLD,points,[.013]*11,5,METAL)
    else:
        sphere(m,eye,c+.215*X,.098,IVORY)
        for i in range(3):
            arc(m,eye,c,unit(v(1,i*.5-.53,-.23)),unit(v(.04,1,.75-i*.41)),r+.009,.005,'ffde95',i*1.6,4.1,21,LIGHT)
    for i,channel in enumerate(('Train','Mantle','Neck')):
        band = m.bone(channel,core,c)
        if large:
            u,w = ((unit(v(1,-.28,0)),Z),(unit(v(.68,0,.72)),Y),(Y,unit(v(.63,0,-.77))))[i]
            radius = .387+i*.019
            orbit(m,band,c,u,w,radius,0,tau,True)
        else:
            u,w = unit(v(.22,0,-.97)),Y
            radius = .376
            orbit(m,band,c,u,w,radius,i*tau/3-.54,1.08,False)
        p = c+radius*(u*cos(i*tau/3)+w*sin(i*tau/3))
        m.oval(band,EDGE,p,(.028,.028,.028),6,TEAM)
        axis = unit(v(0,.48*(-1)**i,1))
        arc(m,band,c,X,axis,r+.022+i*.033,.005,IVORY,i*2.08,1.94,15,LIGHT)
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
            turn = a+1.5*t
            sweep = .065*sin(6*t+a)-.167*t*t
            points.append(p+scale*v(sweep+.056*cos(turn),(.13+.056*(i%3))*t,.067*sin(turn)))
        strand(m,bone,'ff6c08' if i%2 else 'ffb725',points,
               np.array([.032,.04,.031,.019,.012,.001])*scale,4,LIGHT if i%3 else CLOTH)


def vortex(m, chest, paint, ridge, smoke=False):
    tail = m.bone('Tail',0,v(0,.54))
    rings = []
    for t in np.linspace(0,1,21):
        p = v(-.079*(1-t)+.058*sin(6.7*t),.037+.677*t,.052*cos(7*t)*(1-t))
        r = .004+.161*t**.92
        rings.append((p,r,r,paint,blend(tail,chest,t)))
    m.loft(tail,paint,rings,13)
    for i in range(6):
        points, widths = [], []
        for j,(p,r,_,_,_) in enumerate(rings):
            a = tau*i/6-j*.49
            points.append(p+(1.12 if smoke and i%2 else .98)*r*(cos(a)*X+sin(a)*Z))
            widths.append(r*(.12 if i%2 else .36)*(.88+.12*sin(j*1.83)))
        strand(m,tail,ridge if i%2 else paint,points,widths,5,LIGHT if smoke and i%2 else CLOTH)
    for i in range(6):
        p,r,*_ = rings[4+i*3]
        d = unit(v(-1,0,sin(i*3.94)))
        strand(m,tail,ridge,[p,p+d*r,p+d*1.44*r-.055*Y,p+d*1.81*r-.092*Y,p+d*1.95*r-.068*Y],
               [.016,.032,.019,.008,.001],5,LIGHT if smoke else CLOTH)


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
    m.loft(joint,paint,[(p-.51*r*Y,r*.81,r*.75),(p-.13*r*Y,r*1.12,r*.98,edge),
                        (p+.29*r*Y,r*.98,r*.93),(p+.65*r*Y,r*.64,r*.59)],13,14)
    for i,q in enumerate(m.xyz[first:]):
        a = (i%13)*tau/13+phase
        q += r*v(.107*cos(7*a),.23*sin(2*a)+.14*cos(4*a),.131*sin(6*a))
        q[1] = max(.005 + .002*sin(i),q[1])
        m.colours[first+i] *= .84+.42*sin(2.4*i+phase)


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
    for i in range(7):
        a = i*tau/7
        out = r*(cos(a)*X+sin(a)*Z)
        p = c+out*.81
        m.loft(bone,'94c5de',[(p-.63*r*Y,.021,.022,'4188be'),
                (p+.014*Y,.068,.064),(p+.17*out+.41*r*Y,.056,.043,'dcf9ff'),
                (p+(.072+.039*sin(i)**2)*Y+.21*out,.007,.007,'d7f0ff')],5,15)
        m.vane(bone,p+.44*out-.43*r*Y,p+.68*out+.47*r*Y,.029,out,'85dafa','ffffff',15)


def legs(m, s, paint, edge, kind):
    thick = kind in ('ice', 'earth')
    hip = v(0,.539,s*.102)
    knee = v(.059+.065*s,.305,s*.146)
    foot = v(-.027+.105*s,.081,s*.186)
    thigh = m.bone('Thigh',0,hip,s)
    shin = m.bone('Shin',thigh,knee,s)
    r = .142 if thick else .092
    finish = 15 if kind=='ice' else 14 if kind=='earth' else 10
    n = 6 if thick else 10
    m.loft(thigh,paint,[(knee-.038*Y,r*.81,r*.75),(knee+.058*Y,r,r*.93,edge),
                        (.52*knee+.48*hip,r*1.06,r),(hip,r*.94,r)],n,finish)
    m.loft(shin,paint,[(foot+v(.047,-.077),r*1.41,r),(foot+.022*X,r,r*.86,edge),
                       (foot+.076*Y,r*.87,r*.77),(.35*foot+.65*knee,r*1.06,r*.86,edge),
                       (knee+.019*Y,r*.87,r*.77)],n,finish)
    if kind in ('void','energy','fire'):
        for i in range(5):
            toe = foot+v(.168-.008*i,-.058,(i-2)*.034)
            m.oval(shin,edge if kind=='fire' else paint,toe,(.064,.023,.021),6,finish)
        stream(m,shin,foot,knee,r*.89,paint,edge,4,finish)
        stream(m,thigh,knee,hip,r*.94,paint,edge,4,finish)
    if kind == 'fire':
        fire(m,shin,foot,1,4)
        fire(m,thigh,knee,1,3)
    elif kind == 'earth':
        for i in range(5):
            p = foot+v(.022*cos(i*4),.065*i,.023*sin(i*4))
            strata(m,shin if i<4 else thigh,p,.128 if i else .146,paint,edge,i*.63)
    else:
        m.loft(shin,edge,[(foot+v(.082,-.078),.147,r),(foot+v(.067,-.022),.137,r),
                          (foot+.035*Y,.079,r*.81)],n,finish)
        for j in SIDES:
            m.vane(shin,knee+.082*X,foot+v(.105,0,j*r*.72),.034,X,paint,edge,finish,.27)
        if kind == 'energy':
            lightning(m,shin,knee+v(.077,0,.048*s),foot+v(.092,0,.059*s),'7abaff')
        elif kind == 'ice':
            glacier(m,shin,knee,.119)
            glacier(m,thigh,.39*knee+.61*hip,.144)


# Main colour, exposed ridges and heart light.
PALETTE = {
    'air': ('bdccdc', 'f3f6ff', 'f7ffff'),
    'storm': ('444152', '817b8a', 'ffda72'),
    'water': ('096c73', '29beb2', '44ffda'),
    'ice': ('87cadc', 'e0faff', '86efff'),
    'earth': ('573425', '99613e', 'ffad43'),
    'clay': ('47251f', '753b29', 'ff8a21'),
    'flame': ('dd2c04', 'ff8805', 'ffdf4f'),
    'fire': ('e13d03', 'ff9708', 'fffad9'),
    'void': ('1a1428', '372c52', 'a377f7'),
    'energy': ('091637', '163680', 'e0ffff'),
    'efreet': ('872820', 'd55231', 'ffa636'),
}

def claws(m, hand, c, s, paint, tip, reach=.1):
    for i in range(-1,2):
        a = c+v(.029,.006,.029*i)
        b = a+v(reach*.56,-.014,.016*i)
        strand(m,hand,paint,[a,b,b+v(reach*.36,-reach*.43)], [.021,.018,.012])
        m.spike(hand,tip,b+v(reach*.36,-reach*.43),b+v(.015,-reach*.84),.013)
    m.spike(hand,paint,c+.027*Y,c+v(.055,.058,-s*.052),.026)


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
        for i in range(21):
            a = i*tau/21
            d = cos(a)*X+sin(a)*Z
            p = (.314+.078*sin(i*7.8))*d+(.124+.051*sin(i*3.1))*Y
            m.oval(mound,edge if i%4==0 else paint,p,(.114,.087+.016*sin(i),.103),7,14)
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
        fire(m,head,c,.98,9)
    if kind!='efreet':
        heart(m,chest,v(r*1.025,h-.076),light)
    if earth:
        for i in range(3):
            strata(m,head,c+v(-.051,(i-1)*.067),.159-.024*abs(i-1),paint,edge,i*.94)
        for i in range(3):
            strata(m,chest,v(-.074,h-.189+i*.109),.212,paint,edge,i+.45)
    if cloud or kind=='water':
        stream(m,head,c+.049*X,c+v(-.242,-.073),skull*.92,paint,edge,8,finish,True)
        stream(m,chest,v(0,.5),v(-.035,h+.077),r*1.21,paint,edge,9,finish,True)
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
            for i in range(8):
                p = a+v(.125*cos(i),.031*sin(i*3),.126*sin(i))
                m.oval(arm,edge if i%3==0 else paint,p,(.049,.057,.046),6,14)
        elif kind in ('storm','energy'):
            m.oval(arm,edge,a,(t*1.21,t*1.37,t*1.22),8,finish)
        else:
            sphere(m,arm,a,t*1.16,paint,finish,10)
        muscle(m,arm,a,b,t,paint,edge,finish)
        m.oval(hand,edge,b,(t*.87,t,t*.87),7,finish)
        muscle(m,hand,b,d,t*.96,paint,edge,finish)
        m.oval(hand,paint,d,(t*.88,t,t*.86),7,finish)
        m.vane(arm,a+t*X,b+.071*X,.038,X,edge,paint,finish,.48)
        if kind in ('water','storm','efreet') or energy or small:
            claws(m,hand,d,s,paint,edge)
        if cast and s>0:
            m.bone('Grip',hand,d+t*X,label='muzzle')
        if earth:
            for i in range(9):
                start,end,joint = (a,b,arm) if i<4 else (b,d,hand)
                u = i/4 if i<4 else (i-4)/4
                p = (1-u)*start+u*end
                strata(m,joint,p,t*(.95+.13*sin(i*5)),paint,edge,i*.37)
            for i in range(4):
                p = d+v(.042*sin(i),-.095,.067*cos(i))
                m.spike(hand,paint,p,p-v(.002,.064+.068*cos(i)**2),.011,14)
        if cloud or kind=='water':
            stream(m,arm,a+.032*Y,b-.063*Y,t,paint,edge,6,finish,True)
            stream(m,hand,b,d,t*.91,paint,edge,5,finish)
            if kind=='water':
                stream(m,arm,a-side*.092,a+side*.122,t,paint,'85e9e9',3,finish)
        if kind=='ice':
            glacier(m,chest,v(-.035,h,s*.13),.139)
            glacier(m,arm,a,.155)
            glacier(m,hand,b,.121)
            glacier(m,hand,d,.119)
            for i in range(4):
                p = a+v((i-2)*.063,.044,s*.069)
                m.spike(arm,edge,p,p+v(-.063,.16+.095*sin(i)**2,s*.088),.067)
                m.spike(hand,paint,b+v(.018*i,0,s*.044),b+v(-.109,.079,s*(.184-.021*i)),.059)
        if firebody:
            for joint,p in ((arm,a),(hand,b),(hand,d)):
                fire(m,joint,p,.82 if small else 1.06,5 if small else 4)
            if cast:
                sphere(m,hand,d,t*.97,'ffed88')
        if kind=='efreet':
            stream(m,chest,v(-.04,.616),a,t*.91,'5d3b39','ae4627',4,CLOTH,True)
        if kind in ('storm','energy'):
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(r*1.22,h-.07),a)):
                off = (side+.84*X)*.65*t
                lightning(m,joint,start+off,end+off,light)
                lightning(m,joint,start+off,(start+end)/2+1.6*off,light,.008)
        if energy or kind=='efreet' or kind=='fire':
            m.oval(chest,edge,v(r*.67,h-.082,s*.093),(.073,.086,.103),10,finish)
            for i in range(3):
                p = v(.104-.012*i,h-.189-i*.063,.044*s)
                m.oval(chest,edge,p,(.048,.042,.05),7,finish)
                if energy:
                    lightning(m,chest,p+.045*X,p+v(.022,.061,s*.092),light,.006)
        if energy:
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(.113,.571),a)):
                stream(m,joint,start,end,t*.93,paint,edge,3,finish)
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
            m.tube(hand,GOLD,p-.041*X,p+.058*X,.093,n=12,finish=METAL)
            m.tube(hand,'3dd6ff',p,p+.024*X,.095,n=12,finish=LIGHT)
            chain = m.bone('Censer',hand,p,s)
            for i in range(4):
                arc(m,chain,p-Y*(.098+.047*i),Y,X if i%2 else Z,.035,.01,BRONZE,steps=8)
            m.vane(chest,a-side*.059,v(.15,.55,s*.046),.042,X,edge,paint,TEAM)
    return m


def drape(m,bone,colour,border,sections,n,fray=False):
    """Fold an open velvet mantle over the shoulders, with a bound curved edge."""
    start = len(m.xyz)
    edges = [[],[]]
    for j,(y,x,r,w,slit) in enumerate(sections):
        for i in range(n):
            angle = slit+(tau-2*slit)*i/(n-1)
            direction = v(cos(angle),0,sin(angle))
            p = v(x,y)+direction*v(r,0,w)*(1-.13*(i%2))
            if j==0:
                p[1] += .025*sin(angle*4)**2 if y<.03 else .064*cos(angle)
                if fray:
                    p[1] -= .117*sin(i*1.73)**2
            m.point(bone,p,border if j==0 else colour,CLOTH)
            if i in (0,n-1):
                edges[int(i>0)].append(p)
            if i and j:
                a = start+(j-1)*n+i-1
                m.tris.extend([(a,a+n,a+1),(a+1,a+n,a+n+1)])
    for path in edges:
        strand(m,bone,border,path,[.009]*len(path),5,13 if not fray else CLOTH)


def shroud(name):
    ghost = name in ('specter','banshee')
    wail = name=='banshee'
    magic = name=='magic-elemental'
    m = Skin(name,1.52 if ghost else 2.07)
    chest = m.bone('Spine',0,v(0,.57))
    cape = m.bone('Mantle',chest,v(-.06,.86))
    head = m.bone('Gaze' if ghost else 'Skull',chest,v(.017,.952))
    cloth = ('48363c' if wail else '676668') if ghost else ('30374a' if magic else '2b252b')
    trim = ('8d735e' if wail else '959193') if ghost else ('a80f24' if magic else '791425')
    border = 'b28255' if magic or wail else '907c76' if ghost else '763437'
    m.loft(chest,cloth,[(v(-.046,.009),.311,.308,cloth,0),(v(-.045,.049),.272,.294,cloth,0),
          (v(-.018,.33),.169,.207,cloth,blend(chest,0,.62)),(v(0,.582),.116,.153),
          (v(0,.813),.139,.173),(v(0,.911),.119,.174),(v(0,.974),.077,.081)],
          24 if ghost else 48,folds=.25)
    if magic:
        drape(m,cape,trim,border,[(.008,-.124,.43,.439,.764),(.068,-.101,.363,.389,.72),
              (.29,-.06,.253,.313,.68),(.62,-.037,.21,.274,.65),(.83,-.014,.193,.249,.42),
              (.936,0,.173,.206,.24),(.982,0,.113,.125,.19)],57)
    if ghost:
        for i in range(10):
            a = (i-4.5)*.51
            d = v(-cos(a),0,sin(a))
            hem = v(-.18,.025+.163*sin(i)**2)+.303*d
            p = v(-.036,.91)+.134*d
            mid = v(-.066,.524)+.204*d
            m.loft(cape,cloth,[(hem,.011,.004),(hem*.79+.21*mid,.093,.028),
                (mid,.067,.034),(p,.065,.037)],6,across=np.cross(d,Y))
            m.vane(cape,p+.018*d,hem+.026*d,.044,d,trim,cloth,CLOTH,-.67)
            m.vane(cape,p,hem+v(-.101,.064),.058,d,trim,'868688',FUR,.91)
        drape(m,cape,cloth,trim,[(.701,-.024,.22,.314,.56),(.804,-.019,.19,.276,.37),
              (.924,0,.174,.196,.24),(.96,0,.129,.124,.21)],23,True)
    else:
        for j in range(2):
            drape(m,cape,trim,border,[(.641+j*.097,-.031,.221,.313+j*.018,.8-.19*j),
                  (.738+j*.063,-.027,.192,.28,.62-.18*j),(.824+j*.037,-.01,.185,.25,.43),
                  (.916+j*.015,0,.163,.216,.23),(.986+.011*j,0,.123,.14,.12)],45)
        for i in range(15):
            a = .79+i*(tau-1.58)/14
            m.vane(cape,v(.18*cos(a),.88,.221*sin(a)),v(-.033+.218*cos(a),.737+.061*cos(a),.324*sin(a)),
                   .034,v(cos(a),0,sin(a)),trim,border,13,.29)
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
    if not wail:
        arc(m,head,face+.033*X,Y,Z,.091,.012 if magic else .019,
            GOLD if magic else trim,steps=17,finish=METAL if magic else CLOTH)
    for s in SIDES:
        side = Z*s
        m.vane(chest,v(.096,.96,s*.112),v(.153,.824,s*.031),.016,X,trim,cloth,TEAM)
        if ghost:
            eye = face+v(.072,.014,s*.031)
            m.oval(head,'6be7ff',eye,(.009,.008,.009),5,LIGHT)
            p = v(.012,.833,s*.164)
            b = v(.048,.643,s*.186)
            d = v(.201,.65+s*.032,s*.021)
            arm = m.bone('Prayer',chest,v(.063,.833),s)
            m.tube(arm,cloth,p,b,.078,.073)
            m.tube(arm,trim,b,d,.114,.052)
            m.oval(arm,'abb5bd',d,(.042,.045,.059))
            for j in range(4):
                a = d+v(.022,.016-j*.014,.031*s)
                m.tube(arm,'ada197',a,a+v(.012,-.036,-.074*s),.009,.006,5)
                m.vane(arm,b+side*.083+j*.027*X,b+v(-.139+j*.029,-.308+.059*sin(j*4)),
                       .055,side,trim,cloth)
            if wail:
                m.tube(head,'766969',eye+.011*Y,eye+v(-.021,.024,s*.032),.009,.016)
        else:
            for j in range(7):
                path = []
                for i in range(9):
                    z = .076*(i/4-1)
                    y = .096-j*.031+.78*s*z
                    if y*y+z*z<.0085:
                        path.append(face+v(.04+.047*(1-95*(z*z+y*y))**.5,y,z))
                if len(path)>1:
                    strand(m,head,PALE if magic else '861d27',path,[.005 if magic else .003]*len(path),
                           5,METAL if magic else LIGHT)
    if ghost:
        m.bone('Grip',head,face+v(.103,-.057 if wail else .014),label='muzzle')
        if wail:
            jaw = m.bone('Jaw',head,face-.023*Y)
            m.oval(jaw,'190f19',face+v(.068,-.056),(.017,.045,.026),9)
            m.oval(head,'b9b3b0',face+v(.078,-.009),(.014,.028,.011),6)
            m.tube(head,BRONZE,c+.036*Y,c+.064*Y,.107,.099,14,METAL)
            for i in range(10):
                p = c+v(.069*cos(i*4),.065,.104*sin(i*4))
                m.spike(head,'885735',p,p+v(-.025,.046+.032*sin(i)**2),.017)
                flow = sin(4*i)
                strand(m,head,PALE,[p,p+v(-.074,.042*flow,.022*flow),
                       p+v(-.148,.091*flow,.052*flow),p+v(-.24,.09*flow-.042,.083*sin(i)),
                       p+v(-.34,.116*flow-.119,.081*sin(i)),
                       p+v(-.44-.069*sin(i*7),.184*flow-.113,.084*sin(i))],
                       [.038,.041,.035,.024,.012,.002],5,FUR)
        else:
            for s in SIDES:
                m.vane(head,c+.109*Y,v(.154,.65,s*.176),.104,Z*s,trim,cloth,CLOTH,.75)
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
            height = (.256 if upgrade else .151)-.04*i
            strand(m,head,'603428',[p,p+v(-.049,.063,.041*s),p+v(-.126,height*.45,.072*s),
                   p+v(-.171,height*.68,(.09+.021*i)*s),p+v(-.123-.072*i if queen else -.23,height,.098*s)],
                   [.037,.034,.026,.016,.002],7,7)
        if queen:
            for i in range(5):
                p = c+v(-.043,.038,s*i*.018)
                strand(m,head,'392020',[p,p+v(-.102,-.106,.054*s),p+v(-.189,-.25,.04*s),
                       p+v(-.243-.017*i,-.449,.062*sin(i))],[.04,.042,.034,.004],6,FUR)
            m.spike(head,paint,c+side*.06,c+v(-.062,.025,.146*s),.026,10)
        else:
            m.spike(head,paint,c+side*.093,c+v(-.062,-.074,.183*s),.043,10)
    return head


def firethrower(name):
    large = name=='magog'
    m = Skin(name,1.43 if large else 1.24)
    paint = '7d1e1b' if large else 'ad4428'
    chest = m.bone('Spine',0,v(-.097,.47))
    m.loft(chest,paint,[(v(-.107,.351),.119,.122),(v(-.135,.478),.082,.083),
         (v(-.104,.647),.112,.131),(v(-.013,.775),.148,.174),(v(.079,.858),.127,.106)],10)
    m.loft(0,'654432',[(v(-.096,.32),.157,.179),(v(-.096,.436),.128,.134)],16,7,folds=.19)
    for i in range(11):
        d = X*cos(tau*i/11)+Z*sin(tau*i/11)
        m.vane(0,v(-.096,.44)+.12*d,v(-.096,.196+.072*sin(i*4))+.206*d,.071,d,
               '775137','3f2a22',TEAM if i==5 else 7,.29)
    m.tube(0,'67412d',v(-.096,.392),v(-.096,.431),.152,.147,16,7)
    head = demon_head(m,chest,v(.191,.883),paint,large)
    for i,(x,y) in enumerate(((.184,.951),(.128,.937),(.078,.91),(.026,.848),
                              (-.036,.825),(-.084,.797),(-.13,.755),(-.167,.705),(-.196,.647))):
        a = v(x,y)
        m.spike(head if i<2 else chest,'64372a',a,a+v(-.089,.152 if large else .102),.036)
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
        muscle(m,thigh,hip,knee,.081,paint,'ae422a',10)
        hock = .3*knee+.7*ankle-.069*X
        muscle(m,shin,knee,hock,.058,paint,'af412d',10)
        m.tube(shin,paint,hock,ankle,.033,.031,7,10)
        m.oval(shin,paint,ankle+v(.058,-.044),(.124,.056,.067),7)
        for j in (-1,0,1):
            p = ankle+v(.139,-.041,.033*j)
            m.spike(shin,IVORY,p,p+v(.069,-.041,.017*j),.022)
        a = v(.012,.758,s*.146)
        b = v(.151,.553,s*.241) if large or s<0 else v(-.218,.693,.267)
        d = ball+v(-.026,-.059,s*(.113 if large else 0)) if large or s>0 else v(.356,.434,-.296)
        arm = throw if large or s>0 else m.bone('UpperArm',chest,a,s)
        m.oval(chest,paint,a,(.077,.104,.082))
        muscle(m,arm,a,b,.061,paint,'ad402c',10)
        muscle(m,arm,b,d,.046,paint,'ab4328',10)
        for i in range(3):
            p = v(-.037+.036*i,.589+.049*i,.108*s)
            m.vane(chest,p,p+v(-.147,.082,.043*s),.037,s*Z,paint,'c66848',10,.48)
        m.oval(arm,paint,d,(.053,.058,.071))
        claws(m,arm,d,s,paint,IVORY)
        if large:
            m.tube(arm,BRONZE,.67*b+.33*d,.21*b+.79*d,.061,.055,8,METAL)
    sphere(m,throw,ball,.143 if large else .091,'ffb413',sides=10)
    fire(m,throw,ball,1.32 if large else .81,7)
    m.bone('Grip',throw,ball,label='muzzle')
    return m


def queen(name):
    fel = name=='fel-breeder'
    m = Skin(name,2.25 if fel else 1.99)
    shell = '70281e' if fel else '855139'
    paint = 'a96048' if fel else 'bb876c'
    abdomen = 'b13a22' if fel else 'be8b79'
    chest = m.bone('Spine',0,v(.196,.526))
    sac = m.bone('Tail',0,v(.114,.351))
    m.loft(chest,paint,[(v(.187,.376),.18,.179),(v(.235,.583),.144,.124),
                (v(.239,.724),.074,.089),(v(.261,.851),.118,.148),
                (v(.259,.929),.086,.127),(v(.282,1.005),.059,.063)],10)
    demon_head(m,chest,v(.326,1.057),paint,fel,True)
    # The underside drags while the crown of the egg sac arches up behind the waist.
    rings = []
    for i in range(13):
        t = i/12
        h = .037+(.323 if fel else .272)*sin(t*2.85)
        p = v(-.76+1.01*t,.009+.92*h+.192*t)
        rings.append((p,h*.9,h,shell if i%2 else abdomen))
    m.loft(sac,abdomen,rings,18,14,axis=X,across=Z,folds=.053)
    for i in range(2,12,2):
        c,r,_,_ = rings[i]
        arc(m,sac,c,Y,Z,r*1.003,.012,shell,steps=13,finish=7)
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
            m.tube(joint,shell,a,b,.052,.046,7,16)
            m.oval(shin,paint,b,(.048,.052,.049),7,7)
            m.tube(shin,shell,b,d,.041,.016,7,16)
            m.vane(shin,b+side*.036,d,.035,side,paint,BRONZE,METAL,.64)
            m.spike(shin,BRONZE,d,tip,.034)
            m.spike(joint,shell,b,b+v(.076,.097,s*.036),.041)
        p = v(.261,.887,.129*s)
        b = p+v(-.026,-.197,.084*s)
        d = b+v(.201,-.112,.031*s)
        arm = m.bone('UpperArm',chest,p,s)
        hand = m.bone('Elbow',arm,b,s)
        m.oval(arm,shell,p,(.068,.089,.073),7,METAL)
        muscle(m,arm,p,b,.04,paint,'bd775b',10)
        muscle(m,hand,b,d,.035,paint,'b07554',10)
        m.oval(hand,paint,d,(.039,.034,.041),7,10)
        claws(m,hand,d,s,paint,'422218',.135)
        for i in range(6):
            p = v(.357+.022*cos(i),.893-.066*i)
            q = p+v(-.13,.052,s*(.168-.013*i+.003*i*i))
            m.vane(chest,p,q,.049,side,BRONZE if fel else shell,paint,METAL,.68)
            if fel:
                lightning(m,chest,p,q,'f84115',.006)
        m.vane(chest,v(.348,.923,s*.086),v(.344,.734),.017,X,paint,shell,TEAM,.58)
        for i in range(3):
            c,r,_,_ = rings[4+i*2]
            p = c+side*r
            if fel:
                arc(m,sac,p,X,Y,.077,.009,BRONZE,steps=9)
                m.oval(sac,'ff671a',p,(.067,.084,.023),7,LIGHT)
            else:
                for k in range(5):
                    a = p+v(-.037*k,.027*k,.011*s)
                    m.vane(sac,a,a+v(.113,.079,-.019*s),.048,side,abdomen,shell,14,.32)
            # Tiny horned imps cradle the ridges of the abdomen.
            if i==1:
                continue
            q = p+v(-.017,.086 if i%2 else .158,-.03*s)
            m.oval(sac,shell,q,(.048,.077,.046),6)
            m.oval(sac,paint,q+.065*Y,(.044,.053,.041),7)
            for k in SIDES:
                m.spike(sac,shell,q+v(.025*k,.091),q+v(.055*k,.141),.016)
                m.oval(sac,'ffba42',q+v(.016*k,.065,s*.032),(.011,.013,.012),5,LIGHT)
                m.tube(sac,paint,q+.041*Y,q+v(.071*k,-.045,.009*s),.021,.009)
    return m
