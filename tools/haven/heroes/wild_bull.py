"""The Academy grey bull, with an ivory horn sweep and a cobalt saddle cloth."""
from math import sin, cos, pi
import numpy as np

from skin import Skin, SIDES, X, Y, Z, v, unit, METAL, GOLD, EDGE, FUR, CLOTH, BELT
from roster.drake import spline
from roster.swamp_anatomy import eye, nostril
from roster.swamp_hide import lock

COAT, LIGHT, DARK = '716b6b', '928c89', '454141'


def _leg(m, s, front):
    root = v(.253 if front else -.35, .513, .138*s)
    knee = root+v((.05+.098*s) if front else -.092-.036*s, -.226, .016*s)
    step = (.137 if front else -.129)*s
    ankle = knee+v(step, -.202)
    leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
    shin = m.bone('Hock', leg, knee, s, 'fore' if front else 'rear')
    m.loft(leg, COAT, [(root+.181*Y,.049,.043,DARK), (root+.112*Y,.134,.081),
                      (root,.136,.11,LIGHT), (.53*root+.47*knee,.094,.084),
                      (.24*root+.76*knee,.078,.073), (knee,.068,.062),
                      (knee-.035*Y,.042,.038)], 32, FUR, -Y, X, smooth=4)
    spline(m, shin, COAT, [(knee+.059*Y,.054),(knee,.071,COAT),
            ((knee+ankle)*.5-.012*X,.055,LIGHT),(ankle+.025*Y,.053,COAT),
            (ankle,.062,DARK),(ankle-.021*Y,.048)], FUR, 24, 5)
    # Long extensor over the cannon bone, paired dewclaws behind the fetlock.
    spline(m,shin,COAT,[(knee+.038*s*Z,.025),
           (.6*knee+.4*ankle+.044*s*Z,.018,LIGHT),
           (ankle+.024*Y+.046*s*Z,.012,DARK)],FUR,14,5)
    for j in SIDES:
        p = ankle+.033*j*Z
        spline(m,shin,'473b33',[(p-.038*X+.022*Y,.014),
               (p-.061*X,.014),(p-.065*X-.021*Y,.003,'1d1816')],CLOTH,12,4)
        m.loft(shin, '231f21', [(p+v(.035,-.085),.083,.032),
                  (p+v(.034,-.077),.084,.034,'443b38'),
                  (p+v(.024,-.042),.073,.033,'353032'),
                  (p+v(.006,-.013),.061,.029,'514947'),
                  (p+.016*Y,.038,.019,'2b2726')], 24, CLOTH, smooth=4)
    for i in range(24):
        a = i*pi/12
        d = X*cos(a)+Z*sin(a)
        p = ankle+.041*d+.024*Y
        lock(m, shin, p, .028*d-(.051+.009*sin(3*i))*Y, d, .009, COAT, DARK)


def _head(m):
    neck = m.bone('Ram', 0, v(.226,.618))
    head = m.bone('Skull', neck, v(.475,.746))
    jaw = m.bone('Jaw', head, v(.565,.62))
    m.loft(neck, COAT, [(v(.099,.579),.129,.157), (v(.236,.596),.211,.219),
            (v(.321,.609),.238,.217,DARK), (v(.417,.646),.199,.186),
            (v(.543,.709),.116,.114)], 48, FUR, X, Y, smooth=6)
    m.loft(head, COAT, [(v(.41,.761),.071,.102), (v(.49,.763),.147,.161,DARK),
            (v(.579,.722),.158,.156,LIGHT), (v(.651,.666),.123,.133),
            (v(.727,.588),.084,.109), (v(.767,.545),.063,.089)],
            48, FUR, X-.65*Y, Z, smooth=5)
    m.loft(head, '594943', [(v(.687,.558),.076,.05),(v(.735,.55),.109,.071),
            (v(.784,.549),.115,.072,'7c706d'),(v(.818,.551),.094,.056),
            (v(.839,.549),.068,.043,'473e40')], 40, CLOTH, X, Z, smooth=5)
    m.loft(jaw, DARK, [(v(.505,.616),.078,.041),(v(.614,.55),.096,.076),
            (v(.709,.495),.101,.043),(v(.794,.485),.074,.023)],
            32, FUR, X-.2*Y, Z, smooth=5)
    for s in SIDES:
        z = s*Z
        eye(m, head, v(.627,.734)+.14*z, unit(.55*X+z), .018, '915d32', False, DARK)
        spline(m, head, COAT, [(v(.548,.728)+.125*z,.011),
               (v(.593,.776)+.124*z,.032,LIGHT),
               (v(.642,.758)+.121*z,.019,COAT),
               (v(.673,.727)+.102*z,.007,DARK)], FUR,22,6)
        spline(m, head, DARK, [(v(.591,.722)+.137*z,.009),
               (v(.626,.715)+.136*z,.008,COAT),
               (v(.683,.665)+.121*z,.005,LIGHT)],FUR,14,6)
        nostril(m, head, v(.825,.559)+.063*z, X+.48*z, Y-.32*z, .023, '524340', '80695e')
        spline(m,head,'2c2121',[(v(.686,.509)+.093*z,.002),
               (v(.745,.494)+.078*z,.006),(v(.803,.496)+.048*z,.005),
               (v(.815,.494),.003)],CLOTH,12,4)
        origin = v(.488,.779)+.124*z
        ear = origin-.083*X+.144*z-.064*Y
        spline(m, head, DARK, [(origin,.041), (origin-.057*X+.087*z-.051*Y,.063,COAT),
               (ear,.053,LIGHT), (ear-.035*X+.045*z-.036*Y,.005)],
               FUR, 20, 6, X-.65*Y, .43)
        spline(m, head, '644944', [(origin+.081*z-.042*Y,.012),
               (ear+.016*X+.018*z,.034), (ear-.023*X+.046*z-.031*Y,.002)],
               FUR, 16, 5, X-.65*Y, .42)
        spline(m, head, 'a18064', [(origin+.034*Y,.059),
               (origin+.025*Y+.108*z,.052,'cfb492'),
               (origin+.033*Y+.211*z,.042,'e5ccac'),
               (origin+.086*Y+.273*z+.04*X,.029,'f2e1cd'),
               (origin+.215*Y+.241*z+.144*X,.002,'fff7db')], CLOTH, 32, 12, Y)
        # Leather noseband and an angled cheek strap below the eye.
        path = [v(.606,.645)+.133*z, v(.658,.609)+.128*z,
                v(.704,.604)+.104*z, v(.749,.674)+.074*z, v(.773,.711)]
        spline(m, head, BELT, [(p,.016) for p in path], 7, 14)
        for side in SIDES:
            spline(m,head,'d8a34c',[(p+.012*side*(X-.42*Y)+.006*z,.003)
                   for p in path],METAL,8,4)
        spline(m, head, BELT, [(path[0],.014), (v(.546,.735)+.168*z,.015),
                (v(.515,.822)+.151*z,.015)], 7, 14)
        for p in path[:-1]:
            m.oval(head, GOLD, p+.011*z, (.008,.008,.007), 12, METAL)
        # Gold-set pectoral strap and a short fringe under the jaw.
        points = [v(.056,.764,.124*s), v(.132,.689,.215*s), v(.239,.598,.252*s),
                  v(.349,.512,.227*s), v(.455,.449,.156*s), v(.5,.42)]
        spline(m, neck, BELT, [(p,.025) for p in points], 7, 16, 5,Y+X,.52)
        for p in (points[1],points[3]):
            center = p+.019*z
            for side in SIDES:
                a = center+.021*side*(X+Y)
                b = center+.017*side*(X-Y)
                m.tube(neck,GOLD,a-.017*(X-Y),a+.017*(X-Y),.005,n=12,finish=METAL)
                m.tube(neck,GOLD,b-.021*(X+Y),b+.021*(X+Y),.005,n=12,finish=METAL)
        for side in (-1,1):
            spline(m,neck,'b49355',[(p+side*.015*Y+.012*z,.0025) for p in points[:-1]],7,9,5)
        for p in points[1:-1]:
            m.oval(neck, GOLD, p+.019*z, (.009,.009,.006), 14, METAL)
        for i in range(28):
            p = v(.565+i*.006,.533-.002*i,.024*s)
            lock(m, jaw, p, v(-.029,-.071+.014*sin(i*1.7)+.018*cos(i*.23),.015*s),
                 z, .022, DARK, COAT)
    p = v(.5,.42)
    m.tube(neck, GOLD, p-.024*X,p+.021*X,.062,.059,36,METAL)
    m.tube(neck, '90511d', p+.021*X,p+.024*X,.051,.05,36,METAL)
    m.sun(neck, p+.025*X, X, .047)
    for i in range(22):
        a = i/21-.5
        p = v(.515-.047*a*a,.898-.15*a*a,.215*a)
        lock(m, head, p, v(.122,-.048-.022*cos(i*.88),-.044*a),
             unit(X+Y+a*Z), .021, DARK, COAT)


def _cloth(m,s):
    z = s*Z
    # Individually draped pleats with gold braid and a raised star.
    def at(t,u):
        fold=cos(6*pi*u+.61*t+.39*sin(11*u))
        return v(-.49+.483*u-.03*t-.012*t*fold, .77-.386*t+.019*t*fold+.16*t*(u-.54)**2,
                 s*(.106+.178*sin(min(1,t*1.65)*pi*.49)+(.006+.009*t)*fold
                    -.061*(u-.6)**2-.032*max(0,t-.65)))
    count = 49
    for i in range(24):
        for j in range(count):
            t, u = i/23, j/(count-1)
            tone = '173374' if cos(6*pi*u) > 0 else '101d50'
            m.point(0,at(t,u),tone,CLOTH)
        if i:
            for j in range(count-1):
                a=len(m.xyz)-2*count+j
                faces = [(a,a+1,a+count), (a+1,a+count+1,a+count)]
                m.tris.extend(f if s < 0 else f[::-1] for f in faces)
    for u in (0,.055,.945,1):
        spline(m,0,GOLD,[(at(i/12,u),.005) for i in range(13)],METAL,10,2)
    for t in (.92,1):
        spline(m,0,EDGE,[(at(t,i/24),.005) for i in range(25)],METAL,10,2)
    for i in range(13):
        u = .09+.067*i
        p = at(.96,u)+.004*z
        m.oval(0, GOLD, p, (.004,.007,.004),10,METAL)
    for t,u in ((.35,.2),(.314,.51),(.77,.15),(.81,.567),(.481,.594)):
        m.sun(0,at(t,u)+.006*z,z,.017)
    for i in range(36):
        q=at(1,(i+.5)/36)
        m.tube(0,GOLD,q,q-(.028+.006*sin(3*i))*Y,.004,.002,10,METAL)
    m.sun(0, at(.615,.362)+.01*z,z,.079)


def _carriage(m):
    """Turn the bull's muzzle toward the front of the file, horns low and wide."""
    p = np.vstack((m.xyz,[pt for _,_,pt in m.joints]))
    x,y,z = p.T
    joint = np.r_[np.array(m.bones)[:,0],np.arange(len(m.joints))]
    head = np.array([name.startswith(('Skull','Jaw')) for name,_,_ in m.joints])[joint]
    xx,zz = x[head]-.477,z[head]
    x[head] = .483+.965*xx-.324*zz
    z[head] = .296*xx+.922*zz
    y[head] = .755+.89*(y[head]-.763)
    m.xyz = list(p[:len(m.xyz)])
    for i,(name,parent,_) in enumerate(m.joints):
        if head[len(m.xyz)+i]:
            m.joints[i] = name,parent,p[len(m.xyz)+i]


def bull():
    m = Skin('grey-bull', 1.86, True)
    m.loft(0, COAT, [(v(x,y),ry,rz,t) for x,y,ry,rz,t in (
        (-.53,.56,.091,.092,DARK),(-.445,.555,.183,.178,COAT),
        (-.319,.541,.204,.211,LIGHT),(-.14,.522,.215,.209,COAT),
        (.038,.523,.228,.218,COAT),(.21,.555,.256,.233,LIGHT),
        (.292,.56,.235,.215,COAT),(.398,.578,.166,.14,DARK))],
        56, FUR, X, Y, smooth=7)
    for s in SIDES:
        _leg(m,s,True)
        _leg(m,s,False)
        _cloth(m,s)
    _head(m)
    tail = m.bone('Tail',0,v(-.475,.636))
    spline(m,tail,COAT,[(v(-.461,.636),.04),(v(-.598,.589),.031),
                        (v(-.668,.47),.024),(v(-.691,.269),.021)],FUR,18,8)
    for i in range(28):
        a=i*pi/14
        d=cos(a)*X+sin(a)*Z
        lock(m,tail,v(-.689,.283)+.017*d,v(-.043,-.169+.036*cos(i),.01)+.026*d,
             d,.023,DARK,'261e1b')
    _carriage(m)
    return m, v(-.105,.785), .201
