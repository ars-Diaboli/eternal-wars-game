"""Hide armour, wrapped robes and ritual jewellery for the wolf and marsh riders."""
from math import cos, exp, sin, tau

import numpy as np

from skin import CLOTH, METAL, SIDES, X, Y, Z, colour, v
from roster.sylvan_detail import cord

LEATHER, FLESH = 7, 10
BRASS, HORN, SINEW = 'bd8953', 'e3c698', 'c99b69'
# Radii of the seat-space lining, including room for the belt and collarbone.
FORM = np.array([
    (.085,.002,.095,.109),(.118,.003,.084,.098),(.170,.010,.093,.111),
    (.205,.017,.106,.124),(.235,.021,.111,.136),(.265,.020,.104,.147),
    (.297,.016,.093,.136),(.314,.017,.084,.116),(.326,.019,.075,.093),
    (.339,.026,.062,.066),(.348,.026,.055,.057),(.368,.024,.049,.049)])


def bead(m,j,q,paint,r,finish=METAL):
    m.loft(j,paint,[(q+h*r*Y,r*w,r*w) for h,w in
           [(-.93,.36),(-.58,.81),(0,1),(.58,.81),(.93,.36)]],12,finish)


def band(m,j,pos,centre,width,depth,base,rim,finish=LEATHER,span=1.86):
    """Bias-cut strip with a turned edge and a dark contact seam."""
    for t,d,c in [(-1.,-.006,'271a16'),(-.98,.001,'34211b'),(-.91,.004,rim),
                  (-.81,.004,base),(-.63,.003,base),(0,.006,base),
                  (.68,.003,base),(.88,.004,rim),(.96,.002,base),(1.,-.006,'241613')]:
        first = len(m.xyz)
        for i in range(65):
            a = (i-32)*span/32
            q = pos(a,centre(a)+t*width,depth+d)
            m.point(j,q,c,finish)
        if t>-1.:
            m.join(first-65,65)
            del m.tris[-2:]


def belt(m,j,pos,tusk,female):
    """A narrow crossing belt, an offset iron frame and bone toggles on thongs."""
    def line(a):
        return .145+.011*sin(1.6*a)+.005*cos(3*a)
    band(m,j,pos,lambda a:.122-.009*a,.018,.022,'4a3022','976945')
    band(m,j,pos,line,.019,.031,'69432d','a77a4b')
    a0 = -.44 if female else -.28
    loop = [pos(a0+a,line(a0+a)+y,.041) for a,y in [
        (-.18,-.019),(.18,-.019),(.18,.019),(-.18,.019),(-.18,-.019)]]
    cord(m,j,'a87a50',loop,.004,METAL,10,1)
    cord(m,j,BRASS,[pos(a,line(a),.042) for a in (a0-.18,a0,a0+.06)],.003,METAL)
    for a in (-1.47,-1.23,-.99,-.75,.09,.33,.57,.81,1.05):
        bead(m,j,pos(a,line(a),.036),BRASS,.0039)
    for a in (-1.06,-.81) if tusk else (-1.1,):
        path = [pos(a+.028*sin(50*h),h,.041) for h in (.155,.13,.106,.078)]
        cord(m,j,'8d5936',path,.005,LEATHER,9,3)
        q = path[-1]
        bead(m,j,q,'ad7844',.009)
        cord(m,j,HORN,[q,q+.012*X-.015*Y,q+.017*X-.049*Y,q+.013*X-.062*Y],
             [.006,.009,.006,.0007],CLOTH,11,4)


def gorget(m,j,pos,cut,female):
    """Cross-folded scarf and neck wrap tucked under the shoulder mantle."""
    base,rim = {
        'shaman': ('823325','a75234') if female else ('543829','98684a'),
        'reed': ('39332a','877252'), 'witch': ('602e29','ad7142')
    }[cut]
    # Underlap at the back of the neck. Roll the inner rim all the way
    # under the throat, leaving the folds below room to cross each other.
    for row,(h,d,tint) in enumerate((
            (.299,.003,'231917'),(.313,.011,base),(.335,.017,base),(.35,.019,rim),
            (.358,.016,base),(.363,.009,base),(.364,.003,base),(.359,-.006,'261b19'),
            (.348,-.021,'241812'))):
        first = len(m.xyz)
        for i in range(72):
            a = tau*i/72
            y = h-.022*max(0.,cos(a))**3+.005*sin(3*a+.38)
            m.point(j,pos(a,y,d+.002*cos(9*a)),tint,CLOTH)
        if row:
            m.join(first-72,72)
    for index in range(3):
        def line(a):
            slope = (-1)**index
            drop = .039*max(0.,cos(a))**2
            tension = sin(a+.19*index)*(.027 if female and cut=='shaman' else .016)
            return .312+.015*index-drop+slope*(tension+.005*sin(4*a+.41))
        band(m,j,pos,line,(.021,.014,.017)[index],.014+.003*index,base,rim,CLOTH,span=2.65)


def jerkin(m,j,pos,cut,female):
    """Sewn hide panels or a gathered underrobe, open at the throat."""
    tusk = cut=='tusk'
    base = colour({'tusk':'593b2b','shaman':'624434' if female else '4e362a',
                   'witch':'532329','reed':'35312a'}[cut])
    if tusk:
        from heads import complexion
        face = colour(complexion('stronghold','might','female'))
    def neckline(a):
        return .318-.052*max(0.,cos(a))**4
    n = 104
    # Duplicate the neckline under its piping so no triangle interpolates
    # between the leather texture strip and the skin strip.
    for row in range(43 if tusk else 42):
        first = len(m.xyz)
        for i in range(n):
            a = tau*i/n
            edge = neckline(a)
            high = .369 if tusk else .346
            h = (.106+(edge-.106)*row/32 if row<=32 else edge+(high-edge)*(row-32-int(tusk))/9)
            if tusk and row>32:
                # The upper margin blends underneath the existing neck.
                q = pos(a,h,.003-.02*max(0,(h-.324)/.045)**1.55)
                # Blend the clavicle into the side of the throat.
                notch = exp(-((h-.309-.012*abs(sin(a)))/.007)**2)
                m.point(j,q,face*(.76+.15*cos(a)-.19*notch),FLESH)
                continue
            if tusk:
                seam = max(abs(cos(62*h+6*a)),abs(cos(62*h-6*a)))**9
                lift = .007-.005*seam
                light = 1.15-.52*seam
            else:
                phase = 13*a+2.9*sin(a+8*h)+.52*cos(7*a-17*h)
                fold = .65*cos(phase)+.35*sin(phase*2)
                lift = .006+.005*fold
                light = .89+.43*fold
            m.point(j,pos(a,h,lift),base*light,LEATHER if tusk else CLOTH)
        if row and not (tusk and row==33):
            m.join(first-n,n)
    if not tusk:
        gorget(m,j,pos,cut,female)
        return
    band(m,j,pos,neckline,.009,.009,'73432e','bc8859',span=2.38)
    # Rust-coloured leather armhole facings taper into the waist.
    for s in SIDES:
        for level in range(26):
            t = level/25
            h = .158+.166*t
            first = len(m.xyz)
            for u,depth,paint in [(-1,.002,'352017'),(-.91,.012,'b7784c'),
                    (-.73,.014,'6d3522'),(0,.018,'94452c'),(.77,.015,'713323'),
                    (.94,.014,'c28151'),(1,.002,'352017')]:
                a = s*(1.46-.74*t)+u*(.13+.042*t)
                m.point(j,pos(a,h,depth),paint,LEATHER)
            if level:
                m.join(first-7,7)
                del m.tris[-2:]
        for t in (.26,.48,.7,.92):
            bead(m,j,pos(s*(1.46-.74*t),.158+.166*t,.018),BRASS,.0044)
    for n in range(4):
        y = .18+.022*n
        for s in SIDES:
            a = .128*s
            bead(m,j,pos(a,y,.012),BRASS,.0043)
            cord(m,j,'aa7651',[pos(a,y,.012),pos(0,y+.008,.015),
                 pos(-a,y+.018,.011)],.0024,LEATHER,7,3)
    necklace = [pos(a,.323+.019*sin(a)**2,.005) for a in np.linspace(-2.01,2.01,38)]
    cord(m,j,'422719',necklace,.0034,LEATHER,8,2)
    for a in (-.43,-.28,0,.28,.43):
        bead(m,j,pos(a,.323+.019*sin(a)**2,.007),BRASS,.005)
    root = pos(0,.323,.007)
    cord(m,j,HORN,[root,root+.008*X-.008*Y,root+.019*X-.026*Y],
         [.003,.005,.0004],CLOTH,10,5)


def shaman(m,j,pos,female):
    """Contrasting fur coat edges, laced over the ribs with polished toggles."""
    rim = 'e09a47' if female else 'c59567'
    for s in SIDES:
        def centre(t):
            return s*(.34+.52*t-.126*sin(4*t))
        for row in range(30):
            t = row/29
            h = .135+.176*t
            first = len(m.xyz)
            for u,d,c in [(-1,.003,'392219'),(-.88,.016,rim),(-.79,.019,'774532'),
                          (-.65,.018,'40281e'),(0,.021,'6e412b'),(.65,.018,'40281e'),
                          (.79,.019,'774532'),(.88,.016,rim),(1,.003,'392219')]:
                m.point(j,pos(centre(t)+u*.144,h,d),c,LEATHER)
            if row:
                m.join(first-9,9)
                del m.tris[-2:]
        for t in (.26,.58,.88):
            bead(m,j,pos(centre(t),.135+.176*t,.022),BRASS,.006)
    for i in range(3):
        h = .188+.033*i
        a = .29+.09*i
        path = [pos(u,h+.015*(u/a)**2,.019) for u in np.linspace(-a,a,9)]
        cord(m,j,'9a6944',path,.0047,LEATHER,8,3)
        q = path[4]+.005*X
        cord(m,j,HORN,[q-.017*Z-.003*Y,q+.003*X,q+.017*Z+.003*Y],
             [.003,.006,.003],CLOTH,10,4)
    if not female:
        # A strip of embroidered buckskin braces the coat diagonally
        # between the toggle row and the blunt edge of the fur mantle.
        path = []
        for i in range(36):
            t = i/35
            a = -1.12+.86*t
            first = len(m.xyz)
            for u,relief,tint in [(-1,.005,'4d3323'),(-.92,.025,'c69662'),
                    (-.75,.026,'74472f'),(0,.029,'895735'),(.75,.026,'74472f'),
                    (.92,.025,'c69662'),(1,.005,'4d3323')]:
                m.point(j,pos(a+u*.129,.141+.158*t,relief),tint,LEATHER)
            if i:
                m.join(first-7,7)
                del m.tris[-2:]
            path.append(pos(a+.043*sin(i*1.1),.141+.158*t,.03))
        cord(m,j,SINEW,path,.0016,CLOTH,7,2)


def marsh(m,j,pos,witch):
    """Braided grass girdle, bone-bead collar, painted fringe or fluted shell."""
    for t in range(3):
        path = [pos(a,.127+.014*t+.005*sin(21*a+2*t),.026+.004*cos(21*a+2*t))
                for a in np.linspace(-1.88,1.88,84)]
        cord(m,j,'976540' if t!=1 else '5d3b27',path,.009,LEATHER,9,2,SINEW)
    clasp = pos(-.23,.14,.039)
    for a in (.27,-.48):
        d = Y*cos(a)+Z*sin(a)
        cord(m,j,'86532b',[clasp-.027*d,clasp+.007*X,clasp+.027*d],
             [.006,.014,.006],LEATHER,11,5,SINEW)
    def line(a):
        return .243+.068*sin(a)**2
    band(m,j,pos,line,.011,.018,'6b3d25' if witch else '544330',BRASS)
    def necklace(a):
        return pos(a,line(a),.026)
    chain = [necklace(a) for a in np.linspace(-1.28,1.28,35)]
    cord(m,j,BRASS,chain,.0038,METAL,8,2)
    if witch:
        for index in range(-9,10):
            a = index*.114
            q = necklace(a)
            bead(m,j,q,BRASS if index%2 else '644630',.0085,LEATHER)
            if index%3==0:
                length = .062 if index==0 else .046
                cord(m,j,HORN,[q,q+.003*X-.013*Y,q+.002*X-length*.65*Y,
                     q-.005*X-length*Y],[.005,.009,.005,.0004],CLOTH,10,4)
        for s in SIDES:
            for i in range(11):
                a = s*(.6+.068*i)
                q = necklace(a)-.014*X
                cord(m,j,'c39356',[q,q-.018*Y,q-.042*Y-.008*X,
                     q-.074*Y-.024*X+.006*sin(4*i)*Z],
                     [.002,.006,.004,.0003],CLOTH,7,3)
        return
    q = necklace(0)
    bead(m,j,q,BRASS,.009)
    # Curved flutes of the large freshwater shell and its gold suspension.
    m.loft(j,HORN,[(q+X*.005+Y*h,r*.51,r,c) for h,r,c in [
        (-.066,.003,'9d6740'),(-.058,.014,'d9b685'),(-.042,.022,'fcdfad'),
        (-.028,.021,'edd1a2'),(-.014,.011,'b48752'),(-.01,.006,BRASS)]],
        32,CLOTH,Y,X,folds=.13)
    for a in (-.43,0,.43):
        cord(m,j,'b7874e',[q+v(.01,-.015,.009*a),q+v(.017,-.036,.022*a),
             q+v(.015,-.05,.02*a),q+v(.009,-.064,.006*a)],.00145,METAL,6,3)


def dress(m,bone,seat,k,design,female):
    cut = design[-1]
    def pos(a,h,d):
        x,r,w = [np.interp(h,FORM[:,0],col) for col in FORM.T[1:]]
        if female:
            fullness = .016*exp(-((h-.233)/.044)**2)*max(0.,cos(a))
            d += fullness*(1-.45*exp(-sin(a)**2/.033))
        return seat+v(x+(k*r+d)*cos(a),h,-(k*w+d)*sin(a))
    jerkin(m,bone,pos,cut,female)
    if cut in ('tusk','shaman'):
        if cut=='shaman':
            shaman(m,bone,pos,female)
        belt(m,bone,pos,cut=='tusk',female)
    else:
        marsh(m,bone,pos,cut=='witch')
