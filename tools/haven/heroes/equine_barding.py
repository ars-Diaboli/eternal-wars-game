"""Sun Guard caparison, lapped crupper and articulated neck defence."""
from math import cos, sin, tau

import numpy as np

from menagerie import sunburst
from roster.necro_sculpt import ball, collar, curve
from skin import CLOTH, EDGE, FUR, GOLD, METAL, SIDES, X, Y, Z, Skin, colour, unit, v


STEEL, LINE, SHADE, LIP = '686973', '282733', '47454d', 'c5c6cb'


def _strip(m,row,cols,reverse):
    """Join two open rows. A rolled border follows the plate outline."""
    for i in range(cols-1):
        j = row+i
        faces = [(j-cols,j,j+1),(j-cols,j+1,j+1-cols)]
        m.tris.extend([face[::-1] for face in faces] if reverse else faces)


def _roll(m,bone,line,radius=.0045):
    curve(m,bone,line,radius*1000,LIP,METAL,n=8,smooth=1)


def _skirt(t,h,s):
    # The ivory skirt is shorter at the shoulder, freeing the raised knee.
    # A scalloped windward edge goes all the way around the hindquarters.
    fold = sin(t*tau*5.2+.67*h)+.41*sin(t*tau*9-.8*h)
    hem = .256+.046*sin(12*t+.4)+.016*fold+.377*t**4.7+.036*(1-t)**6
    crest = .773-.047*sin(t*tau*1.14+.92)**2-.091*(1-t)**8
    x = -.637+.997*t+(.114*(1-t)**5-.055*t**6)*h
    x += (.007*fold-.033*sin(tau*t))*(1-h)
    w = (.232-.012*t+.009*cos(12*t))*(1-.98*(1-t)**20)
    w += .043*np.exp(-((t-.856)/.116)**2)
    w += (.014+.024*fold)*(1-h)**1.25
    w *= 1-.62*t**16
    z = s*w*(1-h**8)**.58
    return v(x,hem+(crest-hem)*h,z)


def _cloth(m,s):
    # Gold piping and the azure border share the same vertices as the fabric.
    rows = [(0,'956533'),(.006,GOLD),(.012,EDGE),(.018,'254980'),
            (.026,'46729b'),(.109,'46729b'),(.116,'24477d'),(.122,GOLD),
            (.13,'f2d89a')]+[(h,'f8edd3') for h in np.linspace(.139,1,29)]
    n = 145
    for j,(h,paint) in enumerate(rows):
        start = len(m.xyz)
        for i in range(n):
            t = i/(n-1)
            shade = 1.08+.085*cos(33*t+.91*h)+.045*cos(73*t+.64*h)
            m.point(0,_skirt(t,h,s),shade*colour(paint),CLOTH)
        if j:
            _strip(m,start,n,s>0)
    # Embroidered vine of interwoven stems and needlework leaves.
    for phase in (0,tau/2):
        stem = []
        for i in range(225):
            t = i/224
            h = .066+.027*sin(17*tau*t+phase)
            stem.append(_skirt(t,h,s)+s*.005*Z)
        curve(m,0,stem,1.8,GOLD,METAL,n=6,smooth=1)
    for j in range(28):
        p = _skirt(.062+j/32,.071,s)+.006*s*Z
        ball(m,0,p,(.003,.005,.002),EDGE,METAL,7,4)
    # Turned solar badge centred on the hanging panel.
    first = len(m.xyz)
    sunburst(m,0,v(-.305,.494,.258*s),s*Z,.135)
    # Compress the relief into a shallow embroidered motif on the cloth.
    for p in m.xyz[first:]:
        p[2] = s*(.25+.35*(s*p[2]-.258))


def _crupper(m,s):
    """A domed steel shell wraps the croup on both sides of the tail."""
    # Each plate has a rolled rim, an embossed ridge and punched fasteners.
    for layer in range(3):
        def surface(t,h):
            a = 1.521*(1-t)
            x = -.36-.216*sin(a)+(.059+.035*layer)*t**2+.017*layer
            x += (.014+.028*t)*h
            y = .531+.068*layer+.097*h+.085*t
            y += .043*sin(3.04*t)-.018*sin(t*4.86)**4*(1-h)
            y += .069*t**5
            z = .267*cos(a)**.33+.007*sin(3.14*h)-.009*h+.005*layer
            z -= .066*t**7
            if layer == 2:
                # The upper plate folds back to the spine under the saddle.
                z *= 1-h**2.3
                y -= .024*h+.058*t*h
            return v(x,y,s*z)
        n = 32
        edge = []
        for j in range(13):
            start = len(m.xyz)
            for i in range(n):
                p = surface(i/(n-1),j/12)
                c = LINE if j==0 or i==n-1 else LIP if j==1 or i==n-2 else STEEL if j<9 else SHADE
                m.point(0,p,c,METAL)
                if j==1:
                    edge.append(p+.003*s*Z)
            if j:
                _strip(m,start,n,s>0)
        _roll(m,0,edge)
        for t in (.18,.44,.74):
            ball(m,0,surface(t,.23)+.002*s*Z,(.005,.005,.005),LIP,METAL)


def caparison():
    m = Skin('champion',1.65,True)
    m.bone('Tail',0,v(-.428,.68))
    for s in SIDES:
        for front in (False,True):
            limb = m.bone('Foreleg' if front else 'Haunch',0,v(0,.52),s)
            m.bone('Hoof' if front else 'Hock',limb,v(0,.24),s)
    m.loft(0,'eee5d8',[(v(x,y),h,w) for x,y,h,w in (
        (-.491,.563,.054,.072),(-.415,.557,.144,.158),(-.318,.566,.175,.176),
        (-.164,.579,.157,.16),(.01,.535,.186,.187),(.18,.553,.168,.182),
        (.302,.55,.124,.132),(.397,.572,.084,.085))],36,FUR,X,Y,smooth=5)
    for s in SIDES:
        _cloth(m,s)
        _crupper(m,s)
    return m


def crinet(m,neck):
    """A fluted peytral, four articulated throat bands and a raised crest."""
    profile = np.array([
        (.476,.278,.417,.108),(.55,.185,.446,.173),(.627,.125,.451,.201),
        (.704,.122,.443,.191),(.78,.165,.428,.168),(.85,.2,.419,.142),
        (.922,.23,.433,.11),(.992,.272,.469,.102),(1.05,.34,.503,.085),
        (1.114,.383,.506,.063),(1.146,.453,.501,.04)])
    def skin(y,a,r=0.):
        back,front,width = (np.interp(y,profile[:,0],col) for col in profile.T[1:])
        h = .5+.5*cos(a)
        x = back+(front-back)*h+r*cos(a)
        f = np.clip((.735-y)*7,0,1)
        z = (width+r+.009*sin(a)**2)*sin(a)
        y += (.116-.07*f)*(.47-h)+.018*sin(a)**2
        y += f*(.033*sin(a)**2-.018*h**5)
        return v(x,y,z)
    # The narrow interleaved margins catch light on all four bands. A dark
    # underlayer shows in the gap instead of polished metal to the sternum.
    n = 64
    for j,y in enumerate(np.linspace(.47,1.14,36)):
        start=len(m.xyz)
        for i in range(n):
            m.point(neck,skin(y,-tau*i/n,-.002),LINE,METAL)
        if j:
            m.join(start-n,n)
    for layer,(base,top) in enumerate(zip((.479,.604,.688,.788,.891,.991),
                                         (.641,.727,.822,.925,1.028,1.142))):
        for j in range(19):
            t = j/18
            start = len(m.xyz)
            for i in range(n):
                a = -tau*i/n
                y = base+t*(top-base)
                if layer==0:
                    y += (.049*abs(sin(a))**4+.032*abs(sin(3*a))**.81)*(1-t)
                expansion = .006+.009*(1-t)+.003*cos(4*a)
                expansion += .0028*sin(10*a)**2*(1-t)**2
                if j==1:
                    expansion += .004
                c = LINE if j==0 else LIP if j==1 else STEEL if j<12 else SHADE
                m.point(neck,skin(y,a,expansion),c,METAL)
            if j:
                m.join(start-n,n)
        for s in SIDES:
            for a in (.37,.74,1.09,1.42,1.78):
                p = skin(base+(.081 if not layer else .019),s*a,.019)
                ball(m,neck,p,(.005,.005,.005),LIP,METAL,9,6)
    for s in SIDES:
        rim = [skin(.488+.049*sin(a)**4+.032*abs(sin(3*a))**.81,s*a,.02)
               for a in np.linspace(0,2.38,51)]
        _roll(m,neck,rim)
        # Broader staggered nape plates descend over the sides. Their outer
        # edges form a second, steeper rhythm against the horizontal bands.
        for j in range(5):
            def surface(u,t):
                a = s*(tau/2-1.41*u)
                y = .702+.079*j+.104*t+.042*u**5-.029*sin(tau*u/2)
                return skin(y,a,.023+.013*sin(2.86*t)+.014*(1-u))
            line = []
            for row in range(13):
                start = len(m.xyz)
                for i in range(25):
                    p = surface(i/24,row/12)
                    c = LINE if row==0 or i==24 else LIP if row==1 or i==23 else STEEL
                    m.point(neck,p,c,METAL)
                    if row==1:
                        line.append(p+.002*s*Z)
                if row:
                    _strip(m,start,25,s<0)
            _roll(m,neck,line,.003)
            for u in (.37,.82):
                ball(m,neck,surface(u,.26),(.005,.005,.005),LIP,METAL)
    # One central sun brooch holds the meeting edges of the breastplate.
    p = skin(.591,0,.022)
    collar(m,neck,p,X,.037,.021,GOLD,METAL,EDGE,28)
    ball(m,neck,p+.011*X,(.012,.025,.025),GOLD,METAL,22,12)
    for i in range(12):
        a = tau*i/12
        ray = Y*cos(a)+Z*sin(a)
        curve(m,neck,[p+.017*X+.018*ray,p+.014*X+.033*ray,
                       p-.004*X+.047*ray],(4,3,.6),GOLD,METAL,n=7,smooth=3)
