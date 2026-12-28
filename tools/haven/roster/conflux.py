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


def orb(name):
    large = name == 'worldwatcher'
    m = Skin(name, 1.46 if large else 1.05)
    c = v(0, .736)
    core = m.bone('Spine', 0, c)
    eye = m.bone('Skull', core, c)
    r = .326 if large else .263
    sphere(m, core, c, r, 'fff3cc' if large else 'ffefd3', METAL, 24)
    if large:
        # Eye in three concentric gold bezels.
        front = c+.29*X
        for i, (size, colour, finish) in enumerate(((.153, BRONZE, METAL), (.133, IVORY, LIGHT),
                                                   (.088, GOLD, METAL), (.046, '75410c', METAL))):
            p = front+i*.023*X
            m.tube(eye, colour, p, p+X*.028, size, size*.89, 14, finish)
        m.oval(eye, IVORY, front+v(.092,.025,.014), (.018,.019,.016), 6, LIGHT)
    else:
        sphere(m, eye, c+.2*X, .128, IVORY)
    for i in range(3):
        axis = (v(0, .27, .96), v(0, .96, -.27), Z)[i]
        forward = (X, X, Y)[i]
        band = m.bone(('Train', 'Mantle', 'Neck')[i], core, c)
        radius = r+.071+.037*i
        if large:
            arc(m, band, c, forward, axis, radius, .033, BRONZE, steps=24)
            arc(m, band, c, forward, axis, radius+.024, .012, GOLD, steps=24)
        else:
            forward, axis = unit(v(1, .2, -.2)), unit(v(0, 1, 1))
            radius = .344
            arc(m, band, c, forward, axis, radius, .056, BRONZE, i*tau/3-.6, 1.2, 9)
            arc(m, band, c, forward, axis, radius+.039, .021, GOLD, i*tau/3-.55, 1.1, 9)
        for j in range(8 if large else 3):
            a = tau*j/8 if large else i*tau/3+(j-1)*.39
            normal = cos(a)*forward+sin(a)*axis
            p = c+normal*(radius+(.035 if large else .058))
            m.oval(band, EDGE, p, (.029,.03,.029), 5, LIGHT if j%2 else TEAM)
        moon = c+(.535 if large else .422)*(forward*cos(2*i+1)+axis*sin(2*i+1))
        m.oval(band, IVORY, moon, (.038,.044,.038), 6, LIGHT)
    if not large:
        for s in SIDES:
            arc(m, eye, c, X, unit(v(0,1,.48*s)), .302, .016, IVORY, .27*s, 4.8, 24, LIGHT)
    return m


def heart(m, chest, c, paint, rainbow=False):
    # Raised facets keep the crystal readable from the side in a tight formation.
    for i, (colour, finish, scale) in enumerate(((paint, TEAM, 1.25), (paint, LIGHT, 1))):
        p = c+i*.032*X
        m.loft(chest, colour, [(p-.124*scale*Y, .01, .01),
                              (p, .073*scale, .083*scale, '84ffbb' if rainbow else colour),
                              (p+.105*scale*Y, .011, .011, 'fd83e6' if rainbow else colour)], 5, finish)
    m.vane(chest, c+v(.106,-.064), c+v(.101,.064), .019, X, paint, 'ffffff', LIGHT)


def fire(m, bone, p, scale, count):
    for i in range(count):
        a = i*tau/count
        start = p+scale*.062*(X*cos(a)+Z*sin(a))
        tip = start+scale*v(-.088-.058*cos(a), .15+.128*(i%3)/2, .059*sin(a))
        m.vane(bone, start, tip, .05*scale, v(.7,0,sin(a)+.11), 'ffdb36', 'f34108', LIGHT, .91)
        mid = .51*start+.49*tip
        m.vane(bone, mid, tip+.061*scale*Y, .021*scale, Z, 'ff9315', 'ed2808', LIGHT, -.92)


def vortex(m, chest, paint, ridge, smoke=False):
    tail = m.bone('Tail', 0, v(0,.54))
    rings = []
    for t in np.linspace(0,1,16):
        p = v(-.079*(1-t)+.058*sin(6.7*t), .037+.677*t, .052*cos(7*t)*(1-t))
        r = .008+.163*t**.82
        rings.append((p, r, r, paint, blend(tail, chest, t)))
    m.loft(tail, paint, rings, 11)
    for i in range(4):
        # Four tightly wound spirals run continuously to the tip of the funnel.
        points, widths = [], []
        for j, (p,r,_,_,_) in enumerate(rings):
            a = tau*i/4+j*.63
            points.append(p+.87*r*(cos(a)*X+sin(a)*Z))
            widths.append(r*(.18 if smoke and i%2 else .35))
        strand(m, tail, ridge if i%2 else paint, points, widths, 7, LIGHT if smoke and i%2 else CLOTH)
    if smoke:
        for i in range(5):
            fire(m, tail, rings[3*i+2][0], .56+.12*i, 3)


def wave(m, chest):
    surf = m.bone('Tail', 0, v(0,.53))
    m.loft(surf, '066668', [(v(0,.01),.436,.315), (v(-.102,.068),.286,.239),
            (v(-.167,.27),.14,.176,'0da8a2'), (v(-.066,.44),.146,.177),
            (v(0,.69),.184,.2,'10777b',chest)], 14, METAL, folds=.071)
    for i in range(7):
        z = (i-3)*.073
        h = .32-.009*(i-3)**2
        strand(m, surf, '23c1b2', [v(-.289,.066,z),v(-.15,h*.66,z),v(.01,h,z),v(.124,h-.025,z),
                                  v(.184,h-.107,z),v(.12,h-.151,z)], [.08,.096,.073,.065,.037,.005],7,METAL)
        m.vane(surf,v(-.142,.044,z),v(.41-.012*i,.015,z*1.35),.061,Y,'04858a','93ffeb',METAL)
        m.oval(surf, 'abfffc',v(.109+.056*cos(4*i),h+.042,z),(.024,.022,.024),5,LIGHT)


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
        m.loft(bone,'99d8ed',[(p-.63*r*Y,.021,.022,'4188be'),
                (p+.014*Y,.068,.064),(p+.17*out+.41*r*Y,.056,.043,'dcf9ff'),
                (p+.069*Y+.21*out,.024,.021,'abebff')],5,METAL)
        m.vane(bone,p+.44*out-.43*r*Y,p+.68*out+.47*r*Y,.029,out,'85dafa','ffffff',METAL)


def legs(m, s, paint, edge, kind):
    thick = kind in ('ice', 'earth')
    hip = v(0,.539,s*.102)
    knee = v(.059+.065*s,.305,s*.146)
    foot = v(-.027+.105*s,.081,s*.186)
    thigh = m.bone('Thigh',0,hip,s)
    shin = m.bone('Shin',thigh,knee,s)
    r = .142 if thick else .092
    finish = METAL if kind in ('ice','energy') else CLOTH
    n = 6 if thick else 9
    m.loft(thigh,paint,[(knee-.038*Y,r*.81,r*.75),(knee+.058*Y,r,r*.93,edge),
                        (.52*knee+.48*hip,r*1.06,r),(hip,r*.94,r)],n,finish)
    m.loft(shin,paint,[(foot+v(.047,-.077),r*1.41,r),(foot+.022*X,r,r*.86,edge),
                       (foot+.076*Y,r*.87,r*.77),(.35*foot+.65*knee,r*1.06,r*.86,edge),
                       (knee+.019*Y,r*.87,r*.77)],n,finish)
    if kind == 'fire':
        fire(m,shin,foot,1,7)
        fire(m,thigh,knee,1,6)
    elif kind == 'earth':
        for i in range(6):
            p = foot+v(.047*cos(i*4),.036*i,.041*sin(i*4))
            m.oval(shin,edge if i%2 else paint,p,(.156,.09,.149),7)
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
    'storm': ('373347', '716c87', 'ffca35'),
    'water': ('096c73', '29beb2', '44ffda'),
    'ice': ('87cadc', 'e0faff', '86efff'),
    'earth': ('78452b', 'ae7248', 'ffad43'),
    'clay': ('4b221d', '914229', 'ff8a21'),
    'flame': ('ec4006', 'ff9c13', 'ffdf4f'),
    'fire': ('ff7710', 'ffd73d', 'fffad9'),
    'void': ('160f26', '382659', 'a377f7'),
    'energy': ('102265', '3b6fde', 'e0ffff'),
    'efreet': ('a52b17', 'e54a23', 'ffa636'),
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
    finish = METAL if energy or kind in ('water','ice') else CLOTH
    m = Skin(name, 1.65 if name.endswith('spirit') else 2.15)
    chest = m.bone('Spine',0,v(0,.542))
    r = .212 if heavy else .096 if small else .144
    h = .849 if heavy and kind!='ice' else .932
    m.loft(chest,paint,[(v(0,.449),r*.84,r,paint,0),(v(-.026,.573),r*.84,r*1.12,edge),
        (v(-.032,.682),r,r*1.17),(v(.011,h-.08),r*1.23,r*1.54,edge),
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
        for i in range(13):
            a = i*tau/13
            d = cos(a)*X+sin(a)*Z
            m.vane(mound,.139*d+.485*Y,.454*d+.013*Y,.116,d,paint,edge,CLOTH,.52)
    else:
        for s in SIDES:
            legs(m,s,paint,edge,'earth' if earth else kind)
    c = v(.154 if heavy else .046,h+(.127 if heavy else .158))
    head = m.bone('Skull',chest,c-.091*Y)
    m.loft(head,paint,[(c-v(.01,.159),.093,.098),(c-.094*Y,.107,.099),
                      (c,.15 if heavy else .107,.142 if heavy else .101,edge),
                      (c+.081*Y,.101,.091),(c+.112*Y,.044,.038)],6 if kind=='ice' else 12,finish)
    if firebody:
        fire(m,head,c,.86,10)
    if kind!='efreet':
        heart(m,chest,v(r*1.18,h-.091),light)
    if earth or cloud:
        for i in range(16):
            p = c+v(.096*cos(4*i),.071*sin(i*1.4),.088*sin(4*i))
            t = (.032 if earth else .044)+.018*sin(i)**2
            m.oval(head,edge if i%4==0 else paint,p,(t,t,t),6)
    for s in SIDES:
        side = Z*s
        if kind in ('water','earth','efreet'):
            eye = c+v(.125 if heavy else .097,-.02,s*.056)
            m.oval(head,light,eye,(.014,.014,.025),6,LIGHT)
            if kind=='efreet':
                m.tube(head,paint,eye+v(.009,.007,-.031*s),eye+v(-.012,.025,.031*s),.018)
                m.oval(head,paint,c+v(.11,-.04),(.026,.039,.023))
        width = r*1.43
        a = v(0,h-.039+(s*.056 if earth else 0),width*s)
        b = v(.037+.039*s,h-.246,(width+.098)*s)
        d = v(.282+.043*s,h-.289,(width+.096)*s) if earth or cast or kind=='efreet' else v(
            .143+.054*s,h-.472,(width+.14)*s)
        arm = m.bone('Cast' if cast else 'UpperArm',chest,a,s)
        hand = m.bone('Elbow',arm,b,s)
        t = r*(.73 if heavy else .64)
        m.oval(arm,edge,a,(t*1.21,t*1.37,t*1.22),8,finish)
        m.tube(arm,paint,a,b,t,t*.71,8,finish)
        m.oval(hand,edge,b,(t*.87,t,t*.87),7,finish)
        m.tube(hand,paint,b,d,t*.95,t*.61,8,finish)
        m.oval(hand,edge,d,(t,t*1.08,t*.96),7,finish)
        m.vane(arm,a+t*X,b+.071*X,.038,X,edge,paint,finish,.48)
        if kind in ('water','storm','efreet') or energy or small:
            claws(m,hand,d,s,paint,edge)
        if cast and s>0:
            m.bone('Grip',hand,d+t*X,label='muzzle')
        if earth or cloud or kind=='water':
            for i in range(21):
                u = (i%7)/6
                start,end,joint = ((a,b,arm),(b,d,hand),(a,a-.116*Y,chest))[i//7]
                p = (1-u)*start+u*end+t*.79*(cos(i*4)*X+sin(i*4)*side)
                size = t*(.44+.23*cos(i*7)**2)
                m.oval(joint,edge if i%3==0 else paint,p,(size,.96*size,size),6,finish)
        if kind=='ice':
            glacier(m,arm,a,.155)
            glacier(m,hand,b,.121)
            glacier(m,hand,d,.119)
            for i in range(4):
                p = a+v((i-2)*.063,.044,s*.069)
                m.spike(arm,edge,p,p+v(-.063,.16+.095*sin(i)**2,s*.088),.067)
                m.spike(hand,paint,b+v(.018*i,0,s*.044),b+v(-.109,.079,s*(.184-.021*i)),.059)
        if firebody:
            for joint,p in ((arm,a),(hand,b),(hand,d)):
                fire(m,joint,p,.93 if small else 1.17,6)
            if cast:
                sphere(m,hand,d,t*.97,'ffed88')
        if kind in ('storm','energy','clay'):
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(r*1.22,h-.07),a)):
                off = (side+.84*X)*.65*t
                lightning(m,joint,start+off,end+off,light)
                lightning(m,joint,start+off,(start+end)/2+1.6*off,light,.008)
        if energy or kind=='efreet':
            m.oval(chest,edge,v(r*.69,h-.082,s*.093),(.095,.106,.114),9,finish)
            for i in range(3):
                p = v(.104-.012*i,h-.189-i*.063,.044*s)
                m.oval(chest,edge,p,(.057,.056,.053),7,finish)
                if energy:
                    lightning(m,chest,p+.045*X,p+v(.022,.061,s*.092),light,.006)
        if energy:
            for joint,start,end in ((arm,a,b),(hand,b,d),(chest,v(.113,.571),a)):
                for i in range(5):
                    u = .18*i
                    p = (1-u)*start+u*end+.074*(cos(i*4)*X+sin(i*4)*side)
                    m.oval(joint,light,p,(.011,.013,.011),5,LIGHT)
                if kind=='energy':
                    lightning(m,joint,start+side*.067,end+side*.118,'5698ff')
        if kind=='efreet':
            p = .34*b+.66*d
            m.tube(hand,GOLD,p-.041*X,p+.058*X,.093,n=12,finish=METAL)
            m.tube(hand,'3dd6ff',p,p+.024*X,.095,n=12,finish=LIGHT)
            chain = m.bone('Censer',hand,p,s)
            for i in range(4):
                arc(m,chain,p-Y*(.098+.047*i),Y,X if i%2 else Z,.035,.01,BRONZE,steps=8)
            m.vane(chest,a-side*.059,v(.15,.55,s*.046),.042,X,edge,paint,TEAM)
    return m


def shroud(name):
    ghost = name in ('specter','banshee')
    wail = name=='banshee'
    magic = name=='magic-elemental'
    m = Skin(name,1.52 if ghost else 2.07)
    chest = m.bone('Spine',0,v(0,.57))
    cape = m.bone('Mantle',chest,v(-.06,.86))
    head = m.bone('Gaze' if ghost else 'Skull',chest,v(.017,.952))
    cloth = ('534650' if wail else '787e86') if ghost else ('27354e' if magic else '272632')
    trim = ('84634a' if wail else 'b1b8bc') if ghost else ('c7162c' if magic else '891529')
    r = .273 if ghost else .295
    m.loft(chest,cloth,[(v(-.088,.014),r*1.12,r,cloth,0),(v(-.062,.083),r,r,cloth,0),
          (v(-.018,.33),r*.63,r*.68,cloth,blend(chest,0,.62)),(v(0,.582),.116,.143),
          (v(0,.813),.139,.173),(v(0,.911),.119,.174),(v(0,.974),.077,.081)],24,folds=.22)
    for i in range(13):
        a = (i-6)*.403
        d = v(-cos(a),0,sin(a))
        hem = v(-.134,.025+.075*sin(i)**2 if ghost else .009)+r*1.21*d
        p = v(-.036,.91)+.134*d
        if magic:
            hem -= .115*X
        mid = v(-.066,.524)+.204*d
        m.loft(cape,trim if magic else cloth,[(hem,.047,.012),(hem*.79+.21*mid,.093,.028),
            (mid,.067,.034),(p,.065,.037)],6,across=np.cross(d,Y))
        if ghost or magic:
            m.vane(cape,p+.018*d,hem+.026*d,.044,d,trim,cloth if ghost else '741324',CLOTH,-.67)
        if ghost:
            m.vane(cape,p,hem+v(-.15,.064),.058,d,trim,'a4b9c5',FUR,.91)
        else:
            m.vane(cape,p,mid+.135*d+.09*Y,.108,d,trim,'741128',CLOTH,.52)
            m.tube(cape,'681122',p,mid+.122*d+.091*Y,.018,.009)
    c = v(.049,1.063)
    m.loft(head,STEEL if magic else trim,[(c-v(.05,.173),.154,.154),(c-.039*Y,.145,.143),
          (c+.07*Y,.125,.129),(c+.117*Y,.087,.092),(c+.143*Y,.038,.057)],
          14,METAL if magic else CLOTH)
    face = c+.081*X
    m.oval(head,'b9c3c4' if wail else '170d18',face,(.092,.153,.104),12)
    for s in SIDES:
        side = Z*s
        m.vane(chest,v(.096,.96,s*.112),v(.182,.701,s*.031),.041,X,trim,cloth,TEAM)
        if ghost:
            m.oval(head,'6be7ff',face+v(.081,.014,s*.045),(.014,.013,.012),5,LIGHT)
            p = v(.012,.833,s*.164)
            b = v(.048,.643,s*.186)
            d = v(.201,.65+s*.032,s*.021)
            arm = m.bone('Prayer',chest,v(.063,.833),s)
            m.tube(arm,cloth,p,b,.078,.073)
            m.tube(arm,trim,b,d,.114,.052)
            m.oval(arm,'abb5bd',d,(.042,.045,.059))
            m.vane(arm,b+side*.083,b+v(-.139,-.308),.094,side,trim,cloth)
        else:
            # Raised silver lattice or ember mesh over the sealed face.
            for j in range(6):
                a = face+v(.051,.112-j*.031,.089*s)
                b = face+v(.098,.053-j*.031)
                d = face+v(.05,-.012-j*.026,-.086*s)
                strand(m,head,PALE if magic else 'ae2c37',[a,b,d],[.006,.009,.006],5,
                       METAL if magic else LIGHT)
    if ghost:
        m.bone('Grip',head,face+v(.103,-.057 if wail else .014),label='muzzle')
        if wail:
            jaw = m.bone('Jaw',head,face-.023*Y)
            m.oval(jaw,'190f19',face+v(.084,-.057),(.021,.071,.044),9)
            m.tube(head,BRONZE,c+.026*Y,c+.063*Y,.156,.151,14,METAL)
            for i in range(10):
                p = c+v(.069*cos(i*4),.065,.104*sin(i*4))
                strand(m,head,PALE,[p,p+v(-.156,.136),p+v(-.302,.069,.083*sin(i)),
                       p+v(-.37-.077*sin(i*7),.132*cos(i),.084*sin(i))],[.038,.033,.026,.004],5,FUR)
        else:
            for s in SIDES:
                m.vane(head,c+.15*Y,v(.154,.65,s*.176),.104,Z*s,trim,cloth,CLOTH,.75)
    else:
        heart(m,chest,v(.161,.823),'96ddff' if magic else 'ac61ef',magic)
        for i in range(14):
            a = tau*i/14
            m.vane(chest,v(.105*cos(a),.971,.115*sin(a)),v(.229*cos(a),.671,.312*sin(a)),
                   .099,v(cos(a),0,sin(a)),trim,'6a1023',CLOTH,.71)
    return m


def demon_head(m, chest, c, paint, upgrade, queen=False):
    head = m.bone('Skull',chest,c-.071*Y)
    jaw = m.bone('Jaw',head,c-.046*Y)
    r = .083 if queen else .128
    m.oval(head,paint,c,(r,.137,r),10)
    m.oval(head,'431820',c+v(.62*r,-.05),(r*.64,.059,r*.91),8)
    m.oval(jaw,paint,c+v(.61*r,-.091),(r*.68,.056,r*.79),8)
    for s in SIDES:
        side = s*Z
        eye = c+v(.89*r,.003,s*r*.46)
        m.oval(head,'ff9e1d',eye,(.023,.019,.023),6,LIGHT)
        m.tube(head,paint,eye+v(.017,.007,-.036*s),eye+v(-.035,.051,.056*s),.024,.033)
        for i in range(3):
            p = c+v(r*(1.24-.064*i),-.029,s*r*(.1+.225*i))
            m.spike(head,IVORY,p,p+v(.009,-.032-.009*i),.012)
        for i in range(3 if queen and upgrade else 1):
            p = c+v(.041-.043*i,.057,r*.67*s)
            strand(m,head,'512922',[p,p+v(-.049,.063,.041*s),p+v(-.146,.092,.078*s),
                   p+v(-.239 if upgrade else -.16,(.224 if upgrade else .118)-.041*i,.114*s)],
                   [.046,.041,.027,.003],7,METAL)
        if queen:
            for i in range(7):
                p = c+v(-.061,.038,s*i*.013)
                strand(m,head,'311722',[p,p+v(-.102,-.106,.054*s),p+v(-.189,-.25,.04*s),
                       p+v(-.243-.017*i,-.449,.062*sin(i))],[.04,.042,.034,.004],6,FUR)
        else:
            m.spike(head,paint,c+side*.093,c+v(-.062,-.074,.183*s),.043)
    return head


def firethrower(name):
    large = name=='magog'
    m = Skin(name,1.43 if large else 1.24)
    paint = '9c241b' if large else 'd64d26'
    chest = m.bone('Spine',0,v(-.097,.47))
    m.loft(chest,paint,[(v(-.107,.351),.119,.122),(v(-.135,.478),.082,.083),
         (v(-.104,.647),.112,.131),(v(-.013,.775),.148,.174),(v(.079,.858),.127,.106)],10)
    m.loft(0,'654432',[(v(-.096,.244),.136,.174),(v(-.096,.436),.128,.134)],14,TEAM,folds=.19)
    head = demon_head(m,chest,v(.191,.883),paint,large)
    for i,(x,y) in enumerate(((.184,.951),(.128,.937),(.078,.91),(.026,.848),
                              (-.036,.825),(-.084,.797),(-.13,.755),(-.167,.705),(-.196,.647))):
        a = v(x,y)
        m.spike(head if i<2 else chest,'64372a',a,a+v(-.089,.152 if large else .102),.036)
    if large:
        m.tube(chest,BRONZE,v(.075,.802),v(.117,.858),.155,.157,10,METAL)
    ball = v(.421,.616) if large else v(.149,.907,.311)
    # Both hands pivot around the same point to keep the large fireball cupped.
    throw = m.bone('Cast' if large else 'Prayer',chest,v(0,.766))
    for s in SIDES:
        hip = v(-.087,.411,s*.084)
        knee = v(.071+s*.071,.259,s*.153)
        ankle = v(-.086+s*.146,.096,s*.181)
        thigh = m.bone('Thigh',0,hip,s)
        shin = m.bone('Shin',thigh,knee,s)
        m.tube(thigh,paint,hip,knee,.089,.056,8)
        m.tube(shin,paint,knee,ankle,.067,.038,7)
        m.oval(shin,paint,ankle+v(.058,-.044),(.124,.056,.067),7)
        for j in (-1,0,1):
            p = ankle+v(.139,-.041,.033*j)
            m.spike(shin,IVORY,p,p+v(.069,-.041,.017*j),.022)
        a = v(.012,.758,s*.146)
        b = v(.151,.553,s*.241) if large or s<0 else v(-.092,.642,.303)
        d = ball+v(-.026,-.059,s*(.113 if large else 0)) if large or s>0 else v(.356,.434,-.296)
        arm = throw if large or s>0 else m.bone('UpperArm',chest,a,s)
        m.oval(chest,paint,a,(.077,.104,.082))
        m.tube(arm,paint,a,b,.065,.036,7)
        m.tube(arm,paint,b,d,.052,.033,7)
        m.oval(arm,paint,d,(.053,.058,.071))
        claws(m,arm,d,s,paint,IVORY)
        if large:
            m.tube(arm,BRONZE,.67*b+.33*d,.21*b+.79*d,.061,.055,8,METAL)
    sphere(m,throw,ball,.143 if large else .091,'ffb413',sides=10)
    fire(m,throw,ball,1 if large else .76,8)
    m.bone('Grip',throw,ball,label='muzzle')
    return m


def queen(name):
    fel = name=='fel-breeder'
    m = Skin(name,2.25 if fel else 1.99)
    shell = '6b211f' if fel else '954f42'
    paint = '9a3129' if fel else 'b6775c'
    abdomen = 'b03c35' if fel else 'c59a8f'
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
        h = .064+(.258 if fel else .207)*sin(t*3.03)
        p = v(-.686+.943*t,.021+h+.156*t)
        rings.append((p,h*.9,h,shell if i%2 else abdomen))
    m.loft(sac,abdomen,rings,14,axis=X,across=Z)
    for i in range(2,12,2):
        c,r,_,_ = rings[i]
        arc(m,sac,c,Y,Z,r*1.058,.019,shell,steps=12)
    for s in SIDES:
        side = Z*s
        # The opposing legs of each successive pair alternate with the stride.
        for i in range(3):
            a = v(.182-i*.189,.381,(.121+.025*i)*s)
            b = a+v(.151-.041*i,.012,.191*s)
            d = v(.405-.266*i,.107,s*.411)
            tip = d+v(.086-.056*i,-.102,.044*s)
            joint = m.bone('Haunch',0,a,-s if i==1 else s,str(i))
            shin = m.bone('Hock',joint,b,-s if i==1 else s,str(i))
            m.tube(joint,shell,a,b,.073,.059,7,METAL)
            m.oval(shin,paint,b,(.064,.081,.068),7)
            m.tube(shin,shell,b,d,.063,.024,7,METAL)
            m.vane(shin,b+side*.036,d,.035,side,paint,BRONZE,METAL,.64)
            m.spike(shin,BRONZE,d,tip,.034)
            m.spike(joint,shell,b,b+v(.076,.097,s*.036),.041)
        p = v(.261,.887,.129*s)
        b = p+v(-.026,-.197,.084*s)
        d = b+v(.201,-.112,.031*s)
        arm = m.bone('UpperArm',chest,p,s)
        hand = m.bone('Elbow',arm,b,s)
        m.oval(arm,shell,p,(.068,.089,.073),7,METAL)
        m.tube(arm,paint,p,b,.048,.03,7)
        m.tube(hand,paint,b,d,.043,.023,7)
        m.oval(hand,paint,d,(.051,.045,.054),7)
        claws(m,hand,d,s,paint,'422218',.135)
        for i in range(6):
            p = v(.357+.022*cos(i),.893-.066*i)
            q = p+v(-.13,.052,s*(.168-.013*i+.003*i*i))
            m.vane(chest,p,q,.049,side,BRONZE if fel else shell,paint,METAL,.68)
            if fel:
                lightning(m,chest,p,q,'f84115',.006)
        m.vane(chest,v(.372,.934,s*.06),v(.364,.666),.046,X,paint,shell,TEAM,.58)
        for i in range(3):
            c,r,_,_ = rings[4+i*2]
            p = c+side*r
            if fel:
                arc(m,sac,p,X,Y,.09,.014,BRONZE,steps=8)
                for j in range(3):
                    q = p+v(.041*sin(j*2.1),.048*cos(j*2.1),.024*s)
                    m.oval(sac,'ff6825',q,(.034,.047,.044),5,LIGHT)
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
