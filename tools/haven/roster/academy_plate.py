"""The Academy's riveted iron shell and chased silver harness.

Every rolled rim, row of rivets and leaf of relief follows its parent plate.
Work in the old suit's bind space, before its common stance correction.
"""
from math import cos, sin, tau

import numpy as np

from skin import BRONZE, EDGE, GOLD, METAL, SIDES, TEAM, X, Y, Z, unit, v
from roster.academy_sculpt import POLISHED, Forge, articulated_glove, plate_fit, sweep, visor


class Plate:
    """Closed sheet with a varying section, raised keel and shaped lower edge."""
    def __init__(self, f, joint, p, profile, *, axis=Y, across=X, lip=None, keel=0, n=52):
        self.f, self.joint, self.p = f, joint, p
        self.axis = unit(axis)
        self.u = unit(across - self.axis*np.dot(self.axis, across))
        self.w = np.cross(self.axis, self.u)
        self.lip, self.keel = lip, keel
        self.top = profile[-1][0]
        self.bottom = profile[0][0]
        # Roll the metal around a dark inner layer. A bright line just inside
        # the turn catches sunlight, then a second narrow incised shadow.
        edge = f.trim if f.royal else f.plate
        self.sections = []
        for y, a, b, *paint in profile:
            self.sections.append((y,a,b,paint[0] if paint else f.plate))
        y, a, b = profile[0][:3]
        self.sections[0:1] = [
            (y-.003,a-.009,b-.009,f.dark),
            (y,a,b,edge), (y+.003,a+.004,b+.004,f.bright),
            (y+.007,a+.004,b+.004,edge), (y+.01,a+.002,b+.002,edge),
            (y+.011,a-.001,b-.001,f.dark), (y+.014,a-.001,b-.001,f.plate)]
        self.h, self.depth, self.width = np.array([s[:3] for s in self.sections]).T
        assert np.all(np.diff(self.h)>0)
        m = f.m
        first = len(m.xyz)
        for i,(y,a,b,paint) in enumerate(self.sections):
            for j in range(n):
                theta = j*tau/n
                m.point(joint, self.at(theta,y,0,(a,b)),paint,f.mat)
            if i:
                m.join(first+(i-1)*n,n)
        last = first+n*(len(self.sections)-1)
        for j in range(1,n-1):
            m.tris.extend([(first,first+j+1,first+j),(last,last+j,last+j+1)])

    def normal(self, theta):
        return cos(theta)*self.u+sin(theta)*self.w

    def at(self, theta, y, rise=0, radii=None):
        a,b = radii or (np.interp(y,self.h,self.depth),np.interp(y,self.h,self.width))
        x,z = cos(theta),sin(theta)
        if self.lip:
            y += self.lip(x,z)*(self.top-y)/(self.top-self.bottom)
        return (self.p+self.axis*y+self.u*((a+rise)*x+self.keel*max(x,0)**14)
                +self.w*(b+rise)*z)

    def pins(self, y, count, radius=.008):
        for j in range(count):
            a = tau*j/count
            self.f.boss(self.joint,self.at(a,y),self.normal(a),radius)

    def chase(self, angle, y, height, width):
        """Acanthus stems, returned tips and split lobes in a curved field."""
        f = self.f
        size = min(height,width)

        def at(x,h,d=0):
            return self.at(angle+x*width/np.mean(self.width),y+h*height,d*size)

        def stem(path, thickness, col):
            sweep(f.m,self.joint,col,[at(*p) for p in path],
                  [size*r for r in thickness],8,POLISHED,f.bright)

        def leaf(path, breadth):
            # A rolled edge, raised midrib and undercut return distinguish
            # each leaf in silhouette, including on the rear quarter.
            m = f.m
            start = len(m.xyz)
            section = [(-1,0),(-.86,.023),(-.64,.018),(-.34,.026),(0,.047),
                       (.34,.026),(.64,.018),(.86,.023),(1,0),(0,-.027)]
            colours = (BRONZE,f.bright,f.trim,f.trim,EDGE,f.trim,f.trim,f.bright,BRONZE,f.dark)
            n = len(section)
            for i,(x,h,d) in enumerate(path):
                a,b = path[max(i-1,0)],path[min(i+1,len(path)-1)]
                du,dv = b[0]-a[0],b[1]-a[1]
                mag = (du*du+dv*dv)**.5
                for (u,r),col in zip(section,colours):
                    t = breadth[i]*u/mag
                    m.point(self.joint,at(x+dv*t,h-du*t,d+r),col,POLISHED)
                if i:
                    m.join(start+n*(i-1),n)
            last = start+n*(len(path)-1)
            for j in range(1,n-1):
                m.tris.extend([(start,start+j+1,start+j),(last,last+j,last+j+1)])

        stem([(0,-.46,.01),(0,-.28,.018),(0,-.15,.019),(0,.03,.021),(0,.28,.018)],
             [.019,.031,.023,.017,.007],f.trim)
        leaf([(0,.026,.008),(0,.15,.021),(0,.26,.035),(0,.39,.027),(0,.48,.002)],
             [.016,.055,.073,.04,.004])
        for side in SIDES:
            for i in range(2):
                k = side*(1-.19*i)
                h = -.398+i*.23
                leaf([(k*x,h+t,d) for x,t,d in [(0,0,.002),(.09,.148,.019),
                     (.191,.213,.023),(.278,.24,.033),(.361,.256,.045),
                     (.415,.239,.062),(.438,.192,.043),(.423,.158,.016)]],
                     [.008,.024,.044,.068,.071,.047,.024,.005])
                leaf([(k*x,h+t,d) for x,t,d in [(.092,.161,.019),(.148,.235,.024),
                     (.157,.306,.031),(.213,.376,.007)]],[.015,.046,.039,.003])
                stem([(k*.018,h+.018,.025),(k*.073,h+.139,.036),
                      (k*.21,h+.149,.026),(k*.269,h+.112,.01)],
                     [.011,.014,.024,.005],f.trim)


def cuirass(f, spine):
    m = f.m
    # Deeply overlapped core remains dark in motion between the plates.
    m.loft(spine,f.dark,[(v(0,.381),.133,.158,f.dark,0),(v(0,.488),.145,.152),
           (v(0,.673),.153,.168),(v(0,.854),.162,.207)],36,METAL)
    Plate(f,spine,v(0,.508),[(0,.162,.178),(.064,.159,.174),
          (.114,.169,.179),(.186,.177,.196),(.206,.172,.181,f.dark)])
    if f.royal:
        Plate(f,spine,v(0,.617),[(0,.181,.199),(.028,.179,.198),
              (.093,.184,.212),(.114,.176,.192)],lip=lambda x,z:-.052*max(x,0)**8,keel=.008)
    shell = Plate(f,spine,v(0,.672),[(0,.198,.22),(.021,.196,.221),
                  (.042,.198,.231),(.083,.206,.245),(.136,.212,.252),
                  (.158,.214,.252),(.18,.212,.249),(.204,.202,.241),
                  (.227,.188,.225),(.247,.16,.198),(.26,.145,.16,f.dark)],
                  lip=lambda x,z: (-.065*max(x,0)**9+.013*z*z if f.royal
                                   else .043*max(x,0)**4-.016*z*z),
                  keel=.022 if f.royal else .005,n=80)
    if f.royal:
        shell.chase(0,.128,.202,.211)
    else:
        shell.pins(.031,26)
    for s in SIDES:
        angles = [s*t for t in (1.025,.941,.904,.869,.851,.887,.932,.98,1.08)]
        levels = [.012,.041,.067,.097,.129,.161,.19,.213,.232]
        if f.royal:
            path = [shell.at(t,h,.003) for t,h in zip(angles,levels)]
            sweep(m,spine,f.trim,path,[.008,.011,.014,.015,.013,.012,.011,.01,.004],
                  14,POLISHED,EDGE)
            shell.chase(.642*s,.151,.117,.101)
        else:
            for t,h in zip(angles,levels):
                f.boss(spine,shell.at(t,h),shell.normal(t),.0075)
    collar = Plate(f,spine,v(0,.913),[(0,.197,.209),(.018,.186,.194),
                   (.031,.174,.177),(.054,.148,.152),(.062,.142,.144,f.trim),
                   (.066,.144,.146,f.bright),(.071,.14,.141,f.trim),
                   (.074,.121,.121,f.dark)],
                   lip=lambda x,z:-.026*max(x,0)**2,n=64)
    if not f.royal:
        collar.pins(.022,19,.008)
    # Flared fauld, narrower at the waist. The central apron comes down
    # between the thigh lames instead of swelling out over them.
    m.loft(0,f.dark,[(v(0,.38),.136,.174),(v(0,.41),.151,.197),
                    (v(0,.49),.152,.183),(v(0,.54),.146,.181)],36,METAL)
    tasset = Plate(f,0,v(0,.425),[(0,.174,.213),(.027,.175,.209),
                   (.074,.166,.197),(.133,.161,.177)],
                   lip=lambda x,z:-max(x,0)**10*(.091 if f.royal else .057),
                   keel=.018 if f.royal else .005)
    belt = Plate(f,spine,v(0,.53),[(0,.181,.201),(.025,.184,.2),
                 (.042,.181,.196),(.045,.18,.195,f.trim),
                 (.049,.175,.19,f.bright),(.053,.169,.185,f.dark)],
                 lip=lambda x,z:-.019*x*x)
    if not f.royal:
        belt.pins(.028,18)
    for s in SIDES:
        path = [tasset.at(s*(.161+.29*t),t*.116,.002) for t in np.linspace(.024,1,14)]
        sweep(m,0,f.trim if f.royal else f.dark,path,[.005]*14,8,f.mat,f.bright)
        if not f.royal:
            f.boss(0,tasset.at(.173*s,.029),X,.009)
    m.vane(spine,v(-.189,.904),v(-.201,.576),.079,-X,'2847aa','385dca',TEAM,.51)


def arm(f, s, upper, fore, grip):
    m = f.m
    a,b,p = [m.joints[j][2] for j in (upper,fore,grip)]
    # Rivet the overlapping upper lames along the actual slope of the arm.
    # Place the stops on the lower rim so the bright lips read separately.
    axis = unit(a-b)
    m.tube(upper,f.dark,b-.014*axis,a,.092,.108,32,METAL)
    Plate(f,upper,b-.008*axis,[(0,.091,.087),(.019,.097,.092),
          (.049,.103,.096),(.083,.104,.099),(.109,.107,.101),
          (.124,.103,.1,f.dark)],axis=axis,lip=lambda x,z:.011*x*x,n=44)
    for i in range(2 if f.royal else 1):
        collar = Plate(f,upper,a-axis*(.163+i*.052),
                        [(0,.124,.119),(.029,.121,.113),
                         (.054,.115,.109),(.085,.102,.091,f.dark)],
                        axis=axis,lip=lambda x,z:.011*x*x,n=44)
        if not f.royal:
            collar.pins(.026,11,.007)
    # Shoulder cop with a pronounced point on its outside lip. The rondel
    # rolls away from the head, following the slope of the deltoid.
    hub = a+v(0,.01,.054*s)
    pauldron = Plate(f,upper,hub,[(-.106,.168,.143),(-.081,.167,.144),
                     (-.068,.166,.144),(-.044,.164,.143),(-.016,.158,.141),
                     (.016,.152,.135),(.048,.141,.129),(.073,.124,.114),
                     (.094,.1,.092),(.112,.073,.068),(.124,.041,.039),
                     (.128,.017,.017)],axis=unit(Y+.26*s*Z),
                     lip=lambda x,z:.029*x*x-(.042 if f.royal else .009)*max(0,-s*z)**10,n=64)
    if f.royal:
        pauldron.chase(-s*tau/4,-.01,.14,.181)
        for t in SIDES:
            pauldron.chase(-s*tau/4+.96*t,.003,.121,.123)
        # A turned vertical flange protects the side of the neck. Draw the
        # gold roll directly on the arc of the plate, across front and back.
        start = len(m.xyz)
        path = []
        cross = [(-.016,-.023),(-.009,-.002),(.006,0),(.012,-.022),(.041,-.111),
                 (.044,-.104),(-.034,-.101)]
        for i,t in enumerate(np.linspace(-.19,3.33,46)):
            q = hub+v(.153*cos(t),.148*sin(t),-s*(.026+.034*sin(t)))
            path.append(q)
            for j,(z,y) in enumerate(cross):
                m.point(upper,q+v(0,y,z*s),f.trim if j in (0,1,2) else f.plate,f.mat)
            if i:
                m.join(start+len(cross)*(i-1),len(cross))
        for j in range(1,len(cross)-1):
            last = start+45*len(cross)
            m.tris.extend([(start,start+j+1,start+j),(last,last+j,last+j+1)])
        sweep(m,upper,f.trim,path,[.008]*len(path),12,POLISHED,EDGE)
    else:
        pauldron.pins(-.077,16,.0085)
    # The elbow rotates in a blackened bearing. The vambrace wraps tightly
    # over it, then narrows just before meeting the cuff at the hand.
    axis = unit(b-p)
    across = unit(np.cross(axis,Z))
    size = np.linalg.norm(b-p)
    m.oval(fore,f.dark,b,(.093,.096,.092),18,METAL)
    bracer = Plate(f,fore,p,[(.05,.086,.087),(.075,.082,.084),
                   (.092,.078,.079),(.115,.079,.081),
                   (size-.072,.085,.089),(size-.048,.092,.096),
                   (size-.024,.097,.099),(size,.105,.106),
                   (size+.018,.113,.11),(size+.023,.113,.112,f.trim),
                   (size+.029,.116,.113,f.bright),(size+.033,.114,.111,f.trim),
                   (size+.035,.093,.092,f.dark)],axis=axis,across=across)
    cuff = Plate(f,fore,p,[(.022,.101,.098),(.048,.099,.098),
                 (.072,.095,.092),(.08,.091,.088,f.trim),
                 (.084,.09,.087,f.bright),(.088,.09,.087,f.trim),
                 (.09,.079,.077,f.dark)],axis=axis,across=across)
    elbow = Plate(f,fore,b,[(-.045,.111,.111),(-.019,.113,.117),(.005,.111,.114),
                   (.023,.103,.106),(.043,.085,.091),(.052,.073,.079,f.trim),
                   (.059,.062,.07,f.bright),(.062,.04,.055,f.dark)],
                  axis=axis,across=across,
                  lip=lambda x,z:-(.04 if f.royal else .014)*max(0,s*z)**8)
    if f.royal:
        elbow.chase(s*tau/4,-.004,.065,.116)
        for t in (-1,1):
            f.boss(fore,elbow.at(t*.39,.002),elbow.normal(t*.39),.006)
    else:
        elbow.pins(-.017,13,.007)
        cuff.pins(.05,12,.0065)
        for t in (-.86,.86):
            path = [bracer.at(t,y,.001) for y in np.linspace(.084,size-.04,10)]
            sweep(m,fore,f.dark,path,[.002]*10,6,METAL)


def leg(f, s, thigh, shin, foot):
    m = f.m
    hip,knee,ankle = [m.joints[j][2] for j in (thigh,shin,foot)]
    up = unit(hip-knee)
    m.tube(thigh,f.dark,knee-.008*up,hip,.075,.088,28,METAL)
    Plate(f,thigh,knee,[(.035,.095,.089),(.071,.098,.091),
          (.105,.105,.093),(.157,.114,.11),(.212,.12,.114),(.23,.106,.1,f.dark)],
          axis=up,lip=lambda x,z:-.022*max(0,x)**4)
    for i in range(2):
        tasset = Plate(f,thigh,hip+v(.018,-.024-.06*i,.035*s),
                       [(0,.112,.103),(.029,.111,.101),(.063,.106,.096),
                        (.101,.091,.087,f.dark)],
                       lip=lambda x,z:-.017*max(0,x)**4-.013*s*z,n=44)
        if not f.royal:
            tasset.pins(.025,11,.007)
    axis = unit(knee-ankle)
    m.oval(shin,f.dark,knee,(.083,.078,.089),20,METAL)
    # A fluted greave with a pronounced ankle and a curved side seam.
    height = np.linalg.norm(knee-ankle)
    greave = Plate(f,shin,ankle,[(0,.102,.088),(.028,.097,.086),
                   (.047,.088,.079),(.072,.083,.078),(.091,.084,.082),
                   (.115,.091,.087),(height-.044,.095,.092),
                   (height-.019,.091,.087),(height,.08,.08,f.dark)],
                   axis=axis,keel=.009,lip=lambda x,z:.033*max(x,0)**3)
    for side in (-1,1):
        path = [greave.at(side*t,h,.001) for t,h in [
            (.89,.006),(.85,.024),(.78,.057),(.69,.083),(.586,.106),
            (.55,height-.064),(.54,height-.039)]]
        sweep(m,shin,f.trim if f.royal else f.dark,path,
              [.003,.004,.004,.003,.003,.002,.001],8,f.mat)
    # Low-profile poleyn leaves the knee readable at three-quarter angles.
    collar = Plate(f,shin,knee,[(-.057,.096,.097),(-.031,.095,.099),
                   (-.013,.09,.102),(.009,.087,.101),(.036,.073,.094,f.dark)],
                   axis=axis,lip=lambda x,z:-.026*max(0,x)**7)
    poleyn = Plate(f,shin,knee+.021*X,[(-.028,.105,.105),
                   (-.008,.106,.109),(.02,.104,.103),
                   (.044,.094,.094),(.053,.081,.088,f.trim),(.06,.069,.076,f.dark)],
                   lip=lambda x,z:-.043*max(x,0)**7+.008*z*z,keel=.009,n=64)
    for side in SIDES:
        f.boss(shin,collar.at(side*tau/4,-.024),side*Z,.013)
        if not f.royal:
            f.boss(shin,poleyn.at(.64*side,.019),poleyn.normal(.64*side),.008)
    if f.royal:
        poleyn.chase(0,.004,.068,.142)
    else:
        for t in (-1.13,1.13):
            f.boss(shin,greave.at(t,.024),greave.normal(t),.008)
    # Broad iron sole and arched instep. Transverse lames slip under one
    # another on the way down to the toe cap. Keep the sole exactly at y=0.
    toe = ankle+v(.077,0,.009*s)
    m.loft(foot,f.plate,[(toe-.079*Y,.159,.092,f.dark),(toe-.075*Y,.166,.096,f.dark),
           (toe-.066*Y,.168,.096,f.trim),(toe-.061*Y,.17,.098),
           (toe-.053*Y,.17,.098),(toe-.027*Y,.153,.092),
           (ankle+v(.046,.001),.128,.089),(ankle+.025*Y,.094,.081),
           (ankle+.036*Y,.078,.069,f.dark)],52,f.mat)
    for i in range(3):
        q = toe+v(.121-.053*i,-.058+.016*i)
        start = len(m.xyz)
        Plate(f,foot,q,[(-.063,.044+.009*i,.091),(-.044,.047+.009*i,.093),
              (-.011,.048+.009*i,.093),(.01,.046+.009*i,.091),
              (.031,.041+.009*i,.083),(.04,.029+.008*i,.068),
              (.046,.014+.006*i,.04)],axis=X,across=Y,
              lip=lambda x,z:.023*z*z,n=48)
        # Curl the underside of each lame behind the welt.
        pts = np.array(m.xyz[start:])
        underside = pts[:,1] < .019
        pts[underside,1] = .019+(pts[underside,1]-.019)*.27
        m.xyz[start:] = list(pts)
        arc = np.linspace(-1.54,1.54,29)
        path = [q+v(.022*cos(t),(.048+.009*i)*cos(t),.093*sin(t)) for t in arc]
        sweep(m,foot,f.trim if f.royal else f.dark,path,[.004]*len(path),8,f.mat,f.bright)
        for t in SIDES:
            f.boss(foot,q+.094*t*Z,Z*t,.0058)


def patinate(m, royal):
    """Keep glints on burnished borders. Age the hammer flats between them."""
    xyz = np.asarray(m.xyz)
    rgb = np.asarray(m.colours)
    x,y,z = xyz.T
    pits = (np.cos(92*x+34*y-25*z)+np.sin(75*z-62*y+36*x)
            +.57*np.sin(234*x-114*y+58*z)+.61*np.cos(123*x-97*y-306*z))
    mask = np.array([a[0] in (METAL,POLISHED) for a in m.finish])
    steel = mask & (rgb[:,2] > rgb[:,0]*.63)
    if royal:
        rgb[steel] *= [1.01,1.04,1.12]
        rgb[steel] *= np.clip(1+.108*pits[steel,None],.82,1.28)
    else:
        oxide = np.clip((pits[steel]-.32)*.53,0,.93)[:,None]
        rgb[steel] *= (1-oxide)*[1.05,1.11,1.18]+oxide*[1.77,.62,.31]
        rgb[steel] *= np.clip(1+.2*pits[steel,None],.6,1.45)
    m.colours = list(np.clip(rgb,0,1))


def harness(m, spine, head, limbs, royal):
    f = Forge(m,royal)
    f.plate,f.trim,f.dark,f.bright = (
        ('c6c2bf','d19a3c','35292b','ffe197') if royal
        else ('898288','966043','241d21','c39268'))
    cuirass(f,spine)
    visor(f,head)
    for s in SIDES:
        thigh,shin,foot,upper,fore,grip = limbs[s]
        leg(f,s,thigh,shin,foot)
        arm(f,s,upper,fore,grip)
        articulated_glove(f,s,fore,grip,royal and s == 1)
    plate_fit(m,head,limbs,royal)
    patinate(m,royal)
