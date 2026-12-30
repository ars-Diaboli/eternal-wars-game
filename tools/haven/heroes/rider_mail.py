"""Individually curved, staggered scales fitted over the arming tunic."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, METAL, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import cord


def tile(m,j,surface,x,y,rise,step,metal,lip,cut,seed):
    """Keep the contact edge against the doublet and the rolled lip over the row below."""
    faceted = cut in ('shell','wyrm','raider')
    slope = .1*sin(x*3) if faceted else .29*sin(x*2)
    dark = metal*.24
    paint = metal*(.98+.11*cos(13.71*seed))
    rim = .34*paint+.66*lip
    ridge = paint*1.35
    if cut=='leaf':
        # A burnished midrib and rolled lip keep the individual bronze leaves
        # readable under the shadow of the hood.
        paint *= 1.21
        rim = lip*1.5
        ridge = .5*paint+.79*lip
    # Width coordinate follows the circumference from near to far. The underside
    # turns in at the edge so the overlapping scales cast a fine contact shadow.
    for row,(t,lift,tint) in enumerate((
            (0.,.0009,dark),(.036,.004,rim),(.082,.0046,paint),
            (.28,.004,paint),(.55,.003,paint),(.86,.0016,dark),(1.,-.001,dark))):
        start = len(m.xyz)
        for i,u in enumerate((-1.,-.91,-.6,-.19,0.,.19,.6,.91,1.)):
            border = abs(u)
            arc = (.67*border**2+.33*border) if faceted else border**1.25
            tip = .27 if cut=='leaf' else .28 if cut=='ivory' else .34
            a = x+step*((.508+.10*sin(t*3.14))*u+slope*(1-t))
            h = y+rise*(t+tip*arc*(1-t))
            keel = .001*(1-border)**5*(1-t)
            depth = lift+keel+.0008*(1-u*u)-.0007*border**8
            if cut=='leaf':
                depth += .0017*(1-border)**1.5*(1-t)
            point = surface(a,h,depth)
            if row in (2,3,4) and i in (0,8):
                c = dark
            elif row in (2,3,4) and i==4:
                c = ridge
            else:
                c = tint
            m.point(j,point,c,METAL)
        if row:
            for n in range(start,start+8):
                m.tris.extend([(n-9,n-8,n),(n-8,n+1,n)])


def harness(m,j,pos,trim):
    """Waxed leather baldric and counter strap over a diamond-quilted jack."""
    leather = 7
    for level in range(32):
        y = .112+.21*level/31
        start = len(m.xyz)
        for i in range(69):
            a = (i-34)*.05
            u = (y-.191)*88
            seam = max(abs(cos(u+a*9)),abs(cos(u-a*9)))**11
            q = pos(a,y,.001+.005*(1-seam))
            m.point(j,q,colour('795743')*(1.06-.65*seam),leather)
        if level:
            m.join(start-69,69)
            del m.tris[-2:]
    # Each strap has two raised stitched edges and a turnover lip. Lift
    # the second strap only where the two actually meet over the sternum.
    for number in range(4):
        def place(a,t,relief=0):
            if number<2:
                tilt = .082 if number else -.082
                y = .229+tilt*a+.014*t
                depth = .007+.008*number*np.exp(-14*a*a)
            else:
                y = .13+.034*(number-2)-.014*a+.016*t
                depth = .008+.006*min(1,abs(a))
            return pos(a,y,depth+relief)
        colourway = '62412c' if number==0 else '815438' if number==1 else '543929'
        for t,lift,shade in [(-1.,-.006,'211611'),(-.98,.003,'36261e'),
                             (-.86,.006,'996b4b'),(-.68,.005,colourway),
                             (0,.007,colourway),(.69,.005,colourway),
                             (.86,.006,'936442'),(.98,.003,'3a271b'),(1.,-.006,'251b14')]:
            start = len(m.xyz)
            for a in np.linspace(-1.39,1.39,57):
                m.point(j,place(a,t,lift),shade,leather)
            if t>-1.:
                m.join(start-57,57)
                del m.tris[-2:]
        for side in SIDES:
            for a in (.31,.72,1.14):
                m.oval(j,trim,place(a*side,0,.007),(.0038,)*3,9,METAL)
        if number in (1,2):
            a = -.63 if number==1 else -.07
            buckle = [place(a+u,t,.01) for u,t in [(-.14,-1),(.14,-1),(.14,1),
                      (-.14,1),(-.14,-1)]]
            cord(m,j,trim,buckle,.0035,METAL,9,1)
            m.tube(j,trim,place(a-.14,0,.012),place(a+.09,0,.012),.0025,n=9,finish=METAL)


def yoke(m,j,pos,plate,trim,leather):
    """A low crossing yoke pinned at each clavicle."""
    for t,d,shade in [(-1.,-.007,'2f2013'),(-.96,.004,trim),(-.85,.006,plate),
                      (-.62,.007,plate),(.48,.006,plate),(.86,.005,trim),(1.,-.003,plate)]:
        start = len(m.xyz)
        for i in range(64):
            a = i*tau/64
            h = .311-.033*max(0.,cos(a))**2+.019*t
            if leather:
                h += .016-.008*t
            m.point(j,pos(a,h,d+.009),shade,7 if leather else METAL)
        if t>-1.:
            m.join(start-64,64)
    if not leather:
        for s in SIDES:
            a = .73*s
            q = pos(a,.293,.017)
            direction = unit(X-.76*s*Z)
            m.loft(j,trim,[(q+direction*d,r,r,col) for d,r,col in [
                (-.014,.016,'563c22'),(.001,.019,trim),(.004,.018,'efcf87'),
                (.005,.014,'855734'),(.006,.011,trim),(.009,.007,'d9ae65')]],
                24,METAL,direction,Y)


def fitted_doublet(m,j,surface,plate,trim,cut):
    """Curved doublet sections between a fitted belt and a shoulder yoke."""
    leather = cut=='raider'
    silk = cut=='ivory'
    material = 7 if leather else CLOTH if silk else METAL
    tone = colour('e0ca9e' if silk else '74704a' if cut=='leaf' else '543525')
    border = colour(trim)
    def pos(a,h,lift):
        arch = max(0.,cos(a))
        fullness = .018*arch*np.exp(-((h-.233)/.043)**2) if not leather else .004
        ripple = (.0026 if silk else .0012)*cos(16*a+3*h)
        return surface(a,h,lift+fullness+ripple)
    def bind(path,r=.0018,tint=trim):
        cord(m,j,tint,path,r,material if leather else METAL,7,2)
    for level in range(24):
        h = .095+level*.01
        start = len(m.xyz)
        for i in range(72):
            a = i*tau/72
            value = .93+.12*cos(16*a+3*h)
            m.point(j,pos(a,h,0),tone*value,material)
        if level:
            m.join(start-72,72)
    if leather or silk:
        yoke(m,j,pos,plate,trim,leather)
    if leather:
        harness(m,j,pos,trim)
        return
    for s in SIDES:
        # Curved seam from the ribcage to the lower edge of the armhole.
        for a in (.08,.64,1.08):
            path = [pos(s*(a*(.74+1.6*(h-.10))),h,.0008) for h in np.linspace(.103,.299,18)]
            bind(path,.0017)
        for h in (.194,.203,.28):
            path = [pos(s*a,h+.016*sin(a*2),.0014) for a in np.linspace(0,1.42,18)]
            bind(path,.0015)
        # Twin straps loop from the shoulder to the belt buckle.
        pins=[]
        for t in range(22):
            u = t/21
            a = .105+(u**1.18)*1.07
            h = .103+.2*u
            start = len(m.xyz)
            for i in range(7):
                delta = (i-3)*.027
                q = pos(s*a+delta,h,.002+.006*sin(i*tau/12))
                paint = border if i in (0,6) else colour(plate)
                m.point(j,q,paint,METAL)
                if t%5==1 and i==3:
                    pins.append(q)
            if t:
                for n in range(start,start+6):
                    m.tris.extend([(n-7,n-6,n),(n-6,n+1,n)])
        # Defer the stud vertices until the strip is joined.
        for q in pins:
            m.oval(j,trim,q,(.0038,.0038,.0038),10,METAL)


def body(m,j,p,k,plate,trim,cut):
    # Centre shift and two radii along the doublet, measured from the seat.
    layers = np.array([(.09,.003,.085,.103),(.118,.003,.08,.094),
                       (.17,.01,.091,.109),(.235,.021,.109,.133),
                       (.265,.02,.101,.144),(.297,.016,.09,.133),
                       (.326,.019,.071,.089),(.34,.026,.058,.059)])
    def surface(a,y,d):
        x,r,w = [np.interp(y,layers[:,0],col) for col in layers.T[1:]]
        return p+v(x+(r*k+.003+d)*cos(a),y,-(w*k+.003+d)*sin(a))
    if cut in ('raider','ivory'):
        fitted_doublet(m,j,surface,plate,trim,cut)
        return
    metal,lip = colour(plate),colour(trim)
    step = {'leaf':.181,'shell':.186,'wyrm':.211}.get(cut,.217)
    separation = {'leaf':.018,'shell':.016,'wyrm':.018}.get(cut,.019)
    count = int(1.67/step)
    for row in range(int(.175/separation)+1):
        for i in range(-count,count+1-(row%2)):
            a = (i+.5*(row%2))*step
            h = .11+row*separation+.02*abs(sin(a))
            if h>.295:
                continue
            tile(m,j,surface,a,h,.032 if cut=='leaf' else .031,step,
                 metal,lip,cut,row*18+i)
    # The upper row is held by a shaped collar and edge binding.
    def collar(a,t):
        y = .275+.027*abs(sin(a))+.053*t
        if cut=='shell':
            # Turn the upper rim inward around the scaled throat.
            close = t**3
            q = surface(a,y,.007+.012*(1-t)**2)
            neck = p+v(.029+.054*cos(a),.347-.006*cos(a),-.051*sin(a))
            return q+close*(neck-q)
        return surface(a,y,.007+.012*(1-t)**2)
    width = 64
    for i,(t,tint) in enumerate(((0,metal*.17),(.045,lip),(.105,metal),
                                  (.29,metal),(.52,metal*.76),(.85,metal*.52),(1,metal*.16))):
        start = len(m.xyz)
        for n in range(width):
            m.point(j,collar(n*tau/width,t),tint,METAL)
        if i:
            m.join(start-width,width)
    for s in SIDES:
        for h in (.18,.86):
            cord(m,j,trim,[collar(s*a,h) for a in np.linspace(0,1.68,22)],.00145,METAL,6,2)
        for i in range(7):
            a = .105+i*.188
            point = collar(s*a,.44)
            m.oval(j,trim,point,(.0031,.0031,.0031),10,METAL)
    if cut=='wyrm':
        # A high split collar stands behind the beard and folds back at
        # each clavicle. The setting hides the ends of the two facings.
        n = 64
        for i,(t,tint) in enumerate(((0,metal*.34),(.18,metal),(.53,metal*.84),
                                    (.81,metal),(.88,lip),(.97,metal),(1.,lip))):
            start = len(m.xyz)
            for a in np.linspace(.18,tau-.18,n):
                flare = (1.-max(0.,cos(a))**3)
                q = p+v(.016+(.089+.038*t)*cos(a),.307+.112*flare,
                        -(.11+.032*t)*sin(a))
                m.point(j,collar(a,.18)*(1-t)+q*t,tint,METAL)
            if i:
                m.join(start-n,n)
                del m.tris[-2:]


def shoulder(m,j,p,s,plate,trim,cut,axis):
    """Shingles curve around the upper arm. Each successive row tucks under the cap."""
    front = unit(np.cross(axis,Z))
    side = np.cross(axis,front)
    centre = -s*tau/4
    top = .057 if cut=='leaf' else .069
    def surface(a,h,d,cover=False):
        # h is negative below the head of the humerus.
        underlap = 0. if cover else .014*max(0.,min(1.,(h+.049)/.026))
        r = top+.113*h+d+.001-underlap
        if cut=='leaf':
            r -= .005*cover+.007*max(0.,cos(a)**2)
        rim = -.009*cos(a)**2+.008*(-s*sin(a))**4
        return p+axis*(h+rim)+front*(1.025*r*cos(a))+side*(r*sin(a))
    metal,lip = colour(plate),colour(trim)
    step = .29 if cut=='leaf' else .4 if cut=='ivory' else .34
    for row in range(4):
        for i in range(-5,6-(row%2)):
            a = centre+(i+.5*(row%2))*step
            h = -.099+row*.018+.023*cos(a)**2
            tile(m,j,surface,a,h,.035,step,metal,lip,cut,row*11+i)
    # A scalloped cover plate bridges to the shoulder strap.
    for n,(h,dr,tint) in enumerate(((-.046,.007,metal*.19),(-.044,.011,lip),
                                     (-.041,.013,metal),(-.034,.011,metal),
                                     (-.019,-.002,metal),(-.007,-.009,metal))):
        start = len(m.xyz)
        for i in range(56):
            a = i*tau/56
            m.point(j,surface(a,h+.005*cos(6*a),dr,cover=True),tint,METAL)
        if n:
            m.join(start-56,56)
