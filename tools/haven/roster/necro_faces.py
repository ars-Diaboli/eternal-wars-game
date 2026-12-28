"""Orbital rims, jaws, human portraits and head coverings for the grave host."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import FRACTIONS, SECTIONS, refine
from skin import (CLOTH, FUR, LIGHT, LINEN, METAL, SIDES, STEEL, X, Y, Z, v)
from .necropolis import (ASH, BLACK, BLOOD, BONE, BRASS, CYAN, GHOUL, GUARD, IRON,
                         LICH, RISEN, SHADE, VAMPIRE, VOID, WRAP)
from .necro_sculpt import (BONE_SURFACE, SKIN_SURFACE, ball, collar, curl, curve,
                           ring, rivets, tatter)


def skull(m,head,jaw,c,bone,glow=True):
    """Zygomatic arch, nasal cavity, bony orbital lip and a separate mandible."""
    field = BONE_SURFACE
    m.loft(head,bone,[(c+v(-.018,-.054),.036,.025,ASH),
           (c+v(-.036,-.034),.044,.053),(c+v(-.04,-.003),.061,.071),
           (c+v(-.039,.016),.067,.075),(c+v(-.024,.033),.087,.076),
           (c+v(-.018,.061),.086,.072),(c+v(-.021,.083),.066,.058),
           (c+v(-.026,.098),.039,.035),(c+v(-.026,.104),.016,.014)],24,field,smooth=3)
    m.loft(head,bone,[(c+v(.045,-.048),.028,.04,ASH),(c+v(.043,-.043),.033,.044),
           (c+v(.043,-.029),.033,.041),(c+v(.044,-.016),.025,.036,ASH),
           (c+v(.036,.004),.027,.058),(c+v(.021,.024),.042,.059)],20,field,smooth=3)
    m.loft(jaw,bone,[(c+v(.044,-.099),.012,.022,ASH),(c+v(.043,-.094),.024,.035),
           (c+v(.043,-.084),.028,.04),(c+v(.041,-.076),.027,.043),
           (c+v(.04,-.071),.021,.037,ASH)],20,field,smooth=3)
    ball(m,jaw,c+v(.025,-.058),(.039,.017,.041),VOID)
    for s in SIDES:
        curve(m,jaw,[c+v(x,y,s*z) for x,y,z in
              ((.049,-.088,.015),(.038,-.086,.036),(.011,-.078,.047),
               (-.021,-.074,.052),(-.029,-.061,.057),(-.018,-.027,.059),(-.02,-.015,.057))],
              (12,13,11,14,15,12,8),bone,field,Z,.95,13,3)
        curve(m,head,[c+v(x,y,s*z) for x,y,z in ((.058,-.035,.035),(.059,-.02,.049),
              (.045,-.01,.066),(.023,-.008,.076),(-.014,-.01,.075),(-.04,-.014,.066))],
              (9,10,12,7,5,8),bone,field,Y,1.22,12,3)
        for i in range(6):
            pos = c+v(.0735-.00123*i*i,-.044,s*(.0047+.0078*i))
            dx = .002*sin(i*7)
            h = .018-.0008*i+.004*(i==2)
            for direction,joint in ((-1,head),(1,jaw)):
                p = pos if direction<0 else pos-v(.004,.033)
                m.loft(joint,bone,[(p,.0052,.0049,ASH),
                       (p+direction*Y*.005,.0055,.0044),
                       (p+direction*Y*h*.72,.0048,.0041,'e1cda8'),
                       (p+direction*Y*h+dx*X,.0033,.0033,LINEN)],
                       8,field,direction*Y,X,smooth=2)
        # The orbit slopes back towards the temple. Its rim rolls into the
        # socket and merges with the malar bridge below the outer canthus.
        center = c+v(.071,.004,.035*s)
        outline = [(19,6),(15,14),(6,16),(-5,15),(-14,11),(-19,3),
                   (-18,-6),(-14,-14),(-6,-17),(6,-18),(16,-14),(20,-6)]
        rim = [center+.001*v(-.54*z+.22*y,y+.23*z,z*s) for z,y in outline]
        start = len(m.xyz)
        for i,(r,depth,tone) in enumerate(((1.48,-.022,ASH),(1.32,-.004,bone),
                (1.13,.004,bone),(.99,.004,ASH),(.89,.002,VOID),(.62,-.003,VOID),
                (.17,-.004,VOID))):
            for p in (rim if s<0 else rim[::-1]):
                m.point(head,center+(p-center)*r+depth*X,tone,field)
            if i:
                m.join(start+12*(i-1),12)
        refine(m,start,12,2,3)
        curve(m,head,[c+v(.079,.011,.004*s),c+v(.078,.02,.026*s),
              c+v(.061,.029,.048*s),c+v(.033,.024,.063*s)],
              (4,8,8,4),bone,field,Y,1.33,13,3)
        curve(m,head,[c+v(.062,.014,.052*s),c+v(.055,-.008,.061*s),
              c+v(.021,-.013,.072*s),c+v(-.025,-.012,.067*s)],
              (6,9,6,2),bone,field,Y,1.4,11,3)
        if glow:
            eye = center+.001*X
            curve(m,head,[eye+v(.006,-.002,-.009*s),eye,eye+v(-.005,.004,.01*s)],
                  (.5,4,.3),CYAN,LIGHT,Y,1.15,10,4)
        curve(m,head,[c+v(.078,-.027,.009*s),c+v(.079,-.018,.007*s),
                       c+v(.076,-.008,.004*s),c+v(.076,.003,.002*s)],
              (6,7,5,2),VOID,CLOTH,Z)
        curve(m,head,[c+v(.061,-.036,.027*s),c+v(.078,-.03,.017*s),
              c+v(.078,-.013,.014*s),c+v(.077,.015,.005*s)],
              (4,3,3,5),bone,field,Y)
    # A thin broken suture crosses the forehead between the parietal bones.
    path = [c+v(x,y,z) for x,y,z in ((.068,.059,.006),(.065,.065,.009),
            (.061,.07,.002),(.056,.076,.006),(.045,.083,-.005),(.037,.089,.002))]
    curve(m,head,path,(.3,1.3,1.3,1.2,1.2,.4),ASH,field,Y,n=6,smooth=1)


def beast_face(m,head,jaw,c,flesh):
    savage = m.name=='alghoul'
    field = SKIN_SURFACE
    m.loft(head,flesh,[(c+v(-.105,.031),.055,.046),(c+v(-.071,.017),.078,.066),
           (c+v(-.031,.016),.089,.088),(c+v(.029,.011),.084,.097),
           (c+v(.069,.018),.071,.092),(c+v(.113,.012),.052,.08),
           (c+v(.143,-.002),.033,.067),(c+v(.16,-.009),.021,.049,ASH)],
           24,field,X,Y,smooth=4)
    m.loft(jaw,flesh,[(c+v(-.087,-.043),.017,.042),(c+v(-.015,-.069),.04,.082),
           (c+v(.043,-.097),.023,.077),(c+v(.103,-.126),.019,.051),
           (c+v(.128,-.126),.013,.031,ASH)],22,field,X,Y,smooth=4)
    curve(m,jaw,[c+v(-.051,-.052),c+v(.036,-.073),c+v(.081,-.099),c+v(.118,-.119)],
          (47,31,16,6),'4c1c23',field,Z,.64,16,3)
    for s in SIDES:
        eye = c+v(.112,.027,.074*s)
        ball(m,head,eye,(.027,.017,.018),VOID)
        ball(m,head,eye+v(.014,.001,.009*s),(.009,.009,.009),'9f8259',field)
        ball(m,head,eye+v(.019,.001,.014*s),(.005,.007,.005),VOID)
        for sign in SIDES:
            path = [eye+v(-.027*t,.009*t+sign*.014*(1-t*t),s*(.014+.013*t-.012*t*t))
                    for t in np.linspace(-1,1,11)]
            curve(m,head,path,[2+(.52 if sign>0 else .14)*i*(10-i)
                  for i in range(11)],flesh,field,Y,n=10)
        curve(m,head,[c+v(x,y,s*z) for x,y,z in
              ((.149,.013,.024),(.139,.036,.047),(.108,.045,.072),
               (.078,.057,.076),(.022,.061,.064))],
              (3,12,13,12,2),flesh,field,Y,1.41,12,3)
        ball(m,head,c+v(.155,.002,.033*s),(.009,.013,.012),'341d1a')
        for j in range(3):
            path = [c+v(x,y-.009*j,s*(z+.004*j)) for x,y,z in (
                  (.146,.028,.017),(.105,.051,.056),(.068,.057,.086),
                  (.023,.043,.095),(-.015,.025,.089),(-.078,.016,.079))]
            curve(m,head,path,(3,6,9,8,6,2),flesh if j%2==0 else ASH,field,Y,1.16,10,3)
        curve(m,head,[c+v(x,y,s*z) for x,y,z in ((.162,-.021,.03),(.137,-.012,.061),
              (.107,-.004,.088),(.063,.003,.103),(-.012,-.003,.094))],
              (6,11,9,15,4),flesh,field,Y,1.32,12,3)
        for j in range(4):
            path = [c+v(x-.012*j,y,s*z) for x,y,z in
                    ((.033,-.018,.09),(.001,-.034,.095),(-.007,-.065,.082),(.023,-.101,.067))]
            curve(m,jaw,path,(9,16,13,6),flesh,field,Z,n=12,smooth=3)
        path = [c+v(.149-.102*t*t,-.029-.003*sin(t*9),(.009+.073*sin(t*1.52))*s)
                for t in np.linspace(0,1,16)]
        lower = [c+v(.12-.093*t*t,-.111+.036*t*t,(.008+.06*sin(t*1.53))*s)
                 for t in np.linspace(0,1,16)]
        for p,joint,sign in ((path,head,-1),(lower,jaw,1)):
            curve(m,joint,p,9,'754333',field,Z)
            for i,a in enumerate(p[::2]):
                length = (.061 if i in (2,3,6) else .031)*(.71 if sign>0 else 1)
                curl(m,joint,a,a+v(-.007,length*sign),v(.008,.002),9,ASH,'e9d8b8',n=8)
        if savage:
            for i in range(4):
                p = c+v(.084-.043*i,.057,s*.056)
                curl(m,head,p,p+v(-.109,.054+.014*i,.023*s),v(.016,.017),22,ASH,BONE)


def living(m,head,jaw,c,flesh):
    """The skin sections are shared with the Haven head, but split across the jaw hinge."""
    name = m.name
    vampire = name in VAMPIRE
    brute = name=='flesh-golem'
    dead = name in RISEN
    scale = np.array([1.31,1.28,1.69 if brute else 1.28 if vampire else 1.37])
    drop = .025 if name=='zombie' else .012 if brute or vampire else 0
    def point(x,y,z=0):
        return c+v(x,y,z)*scale*.001
    for lower,rows in ((True,SECTIONS[:9]),(False,SECTIONS[8:])):
        start = len(m.xyz)
        for k,(y,w,back,row) in enumerate(rows):
            taper = max(0.,min(1.,(-y-17)/35))
            w *= 1+taper*(.05 if brute else -.08 if vampire else 0)
            arc = [(x,w*f) for x,f in zip(row,FRACTIONS)]
            for j in range(1,8):
                a = tau*j/28
                arc.append((row[-1]+(back-row[-1])*sin(a),w*cos(a)))
            for j in range(-17,17):
                x,z = arc[abs(j)]
                h = y+max(0.,-y-32)*.27*(z/w)**3
                if -41<y<-10 and 5<=abs(j)<9 and (vampire or dead):
                    x -= (9 if dead else 6)*sin((y+41)*.1)
                if brute and -27<=y<=-10:
                    x -= max(0,x-66)*.6
                if 5<=y<=15 and 2<=abs(j)<=7:
                    h += (z/w-.55)*(9 if vampire or brute else 4)
                p = point(x,h,z if j<0 else -z)
                if lower:
                    # Preserve the masseter on both sides of the open mouth.
                    fall = max(0.,1-(z/w*1.93)**2)
                    fall += (1-fall)*min(1.,(-42-y)/20)*.69
                    p -= Y*drop*fall
                    p -= X*drop*.17*fall
                tone = flesh
                if -47<=y<=-38 and abs(j)<5:
                    tone = '6b3d3e' if dead else '914846' if vampire else 'ab6656'
                if abs(j) in range(3,8) and -10<=y<=5:
                    tone = '5f453e' if dead else '886e70' if vampire else '995e44'
                if dead and j<0:
                    tone = '846553' if brute else '796e58'
                m.point(jaw if lower else head,p,tone,SKIN_SURFACE)
            if k:
                m.join(start+34*(k-1),34)
        refine(m,start,34,3,3)
    if drop>.005:
        ball(m,jaw,point(42,-42)-.47*drop*Y,(.026,.61*drop,.029),'311619')
    for s in SIDES:
        nose = 66 if brute else 71
        ball(m,head,point(nose,-25,6*s),(.003,.002,.005),'4a342d')
        curve(m,head,[point(nose,-24,8*s),point(68,-21,10*s),
              point(64,-24,13*s),point(61,-27,11*s)],(1,4,3,.7),flesh,SKIN_SURFACE,Y)
        hair = BLACK if vampire else '523627'
        eye = point(54,0,s*21)
        ball(m,head,eye,(.005,.004,.012),'9e927c' if dead else 'b29a83',SKIN_SURFACE,16)
        ball(m,head,eye+v(.004,0,-.002*s),(.002,.004,.005),
             'b63128' if vampire else 'bab9a4' if dead else '50321e',CLOTH)
        if not dead:
            ball(m,head,eye+v(.006,0,-.002*s),(.001,.0035,.002),VOID)
        ball(m,head,eye+v(.007,.001,-.004*s),(.001,.001,.001),LINEN,LIGHT)
        for sign in SIDES:
            path = [point(58-5*t-1*t*t,1.8*t+sign*2.7*(1-t*t),s*(21+11*t))
                    for t in np.linspace(-1,1,11)]
            curve(m,head,path,1.7,'5e3b37' if sign>0 else flesh,SKIN_SURFACE,Y,n=7)
            curve(m,head,[p+v(-.003,sign*.002) for p in path],
                  [1+3*sin(i*.314) for i in range(11)],flesh,SKIN_SURFACE,Y,1.37,10)
        brow = [point(x,y,s*z) for x,y,z in ((64,7,6),(64,8,13),(61,11,22),(55,15,32),(43,12,41))]
        curve(m,head,brow,(1,4,5,3,1),hair if not dead else flesh,FUR if not dead else 10,Y,.82,8,3)
        for i in range(2):
            line = [point(x,y-i*3,s*z) for x,y,z in
                    ((58,-5,13),(55,-8,18),(53,-9,24),(49,-8,31),(42,-5,36))]
            curve(m,head,line,(.3,.7,.9,.7,.3),flesh if i else '785145',SKIN_SURFACE,Y)
        if brute and s>0:
            for i in range(7):
                p = point(62-.5*i*i,17+7*i,8+2*i)
                curve(m,head,[p-.008*Z,p+.003*X,p+.01*Z-.003*Y],
                      (1.3,2,1.2),'522723',CLOTH,Y)
        p = point(1,-6,47*s)
        ball(m,head,p,(.012,.024,.012),flesh,SKIN_SURFACE)
        ring(m,head,p+s*.01*Z,X,Y,.009,.018,2.4,flesh,SKIN_SURFACE)
        if vampire:
            curl(m,head,p,p+v(-.052,.071,.032*s),v(-.002,.008),14,flesh,'bda7a2',SKIN_SURFACE)
        if dead or vampire:
            for i in range(5):
                p = point(63-i*i*.73,-40,s*(2+4*i))
                fang = .017 if vampire and i==2 else .007
                curl(m,head,p,p+v(-.001,-fang),v(.001,0),4,LINEN,'eee3c5',n=7)
                if dead:
                    p -= drop*(1-.041*i*i)*Y+.009*X
                    curl(m,jaw,p,p+v(.002,.009+.003*cos(4*i)),v(.001,0),3,ASH,LINEN,n=8)
        if dead:
            for j in range(4):
                path = [point(x,y-2*j,s*z) for x,y,z in
                        ((66,-24,11),(60,-26,15),(55,-34,19),(52,-42,22))]
                curve(m,head,path,(.5,2,2,.4),'674137' if j%2==0 else flesh,SKIN_SURFACE,Y)
    if name in VAMPIRE+('zombie','halfling','peasant'):
        hair = {'vampire-lord':'c2b9b1','vampire':'251e23','halfling':'69402a'}.get(name,'544536')
        # Swept front locks emerge from a shaped widow's peak. Let the
        # halfling curls turn down in front of the ear and across the nape.
        for i in range(-16,17):
            u = i/16
            p = c+v(.082-.039*u*u,.041+.016*sin(abs(u)*3.2)+.004*sin(i*7),.059*u)
            crown = c+v(.024,.105+.007*cos(i*4)-.027*u*u,.066*u)
            q = c+v(-.102,.017,.068*u)
            path = [p,p+v(.004,.016,.005*u),crown+.036*X,
                    crown,crown+v(-.061,.014,.003*u),q+.054*Y,q]
            if name=='halfling':
                path = [p+v(.011,-.012+.009*sin(2*i),-.01),p+.022*X,
                        p+v(.019,.032,.011),crown+.047*X,crown,crown-.041*X,q,
                        q+v(.002,-.046,.009),q+v(.014,-.038)]
            r = .55 if name=='zombie' else 1.
            curve(m,head,path,[r*k for k in (1,8,11,13,17,14,9,7,1)],
                  hair,FUR,Z,.85,9,3)
        for i in range(35):
            a = 1.05+i*.123 if name=='halfling' else .72+i*.143
            out = v(cos(a),0,sin(a))
            u = np.cross(Y,out)
            h = (.181 if name in ('vampire-lord','zombie') else .094)+.036*sin(i*6.8)
            path = [c+.077*Y+.023*out,c+.102*Y+.051*out,c+.078*Y+.089*out,
                    c+.047*Y+.094*out-.015*X,c+.011*Y+.091*out-.035*X+.017*u,
                    c-h*.43*Y+.102*out-.043*X,c-h*.81*Y+.127*out-.081*X-.022*u,
                    c-h*Y+.133*out-.135*X]
            if name=='halfling':
                end = path[4]+(.037+.023*sin(i*3.51))*Y
                path = path[:4]+[end+.014*out,end+u*.02-.023*Y,end-.012*out-.03*Y]
            r = .45 if name=='zombie' else .76
            curve(m,head,path,[r*j for j in (6,17,20,16,16,14,11,1)],hair,FUR,u,.74,10,3)
            for j in SIDES:
                wisp = [p+.01*r*j*u+.012*r*out+.005*sin(k*2+i)*Y for k,p in enumerate(path)]
                curve(m,head,wisp,(2,6,6,5,4,3,2,.4),hair,FUR,u,.6,6)
    if name=='peasant':
        for i in range(19):
            a = (i-9)/9
            p = c+v(.076-.042*a*a,-.059+.012*abs(a),.048*a)
            curve(m,jaw,[p,p+v(.012,-.015),p+v(.005,-.037),
                  p+v(-.012,-.053+.021*abs(a)+.004*sin(i))],
                  (2,7,6,.6),'68422d' if i%2 else '4e3224',FUR,Z,n=7)
            p = c+v(.085-.01*a*a,-.035,.027*a)
            curve(m,head,[p,p+v(.003,-.012,.003*a),p+v(-.004,-.021,.009*a)],
                  (1,3,.6),'583721',FUR,Z,n=6)


def hood(m,head,c,cloth):
    ghost = m.name in SHADE
    start = len(m.xyz)
    n = 64
    rows = ((-.301,-.17,.012,.014,BLACK),(-.178,-.036,.094,.084,cloth),
            (-.106,-.027,.149,.124,cloth),(-.067,-.014,.159,.131,cloth),
            (-.014,-.006,.169,.134,cloth),(.02,.001,.158,.129,cloth),
            (.061,.002,.166,.126,cloth),(.106,-.003,.154,.117,cloth),
            (.121,-.007,.152,.117,cloth),(.13,-.011,.142,.111,BLACK if ghost else ASH),
            (.132,-.016,.134,.103,cloth),(.124,-.018,.129,.099,VOID),
            (.081,-.019,.136,.11,VOID),(-.028,-.028,.137,.121,VOID))
    for k,(x,y,r,d,paint) in enumerate(rows):
        for i in range(n):
            angle = tau*i/n
            up, side = cos(angle),sin(angle)
            ripple = sin(6*angle+.54*k)+.38*cos(11*angle-.37*k)
            gather = (.01 if k<9 else .005)*ripple*min(1.,k/3)
            point = c+v(x+.05*up+.019*max(0.,up)**19-.038*min(1.,k/6),
                        y+(r+gather)*up-.024*abs(side),side*(d-.017*up+gather))
            m.point(head,point,paint,CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n,2,1)
    for s in SIDES:
        for i in range(3):
            a = c+v(.072-.083*i,.034+.034*i,(.116-.01*i)*s)
            tatter(m,head,a,a+v(-.057-.06*i,-.192-.025*i,.064*s),s*Z,.054,cloth,BLACK)
    if m.name=='bandit':
        for i in range(4):
            path = [c+v(.122*cos(a),-.029-.022*i+.016*sin(3*a+i),.108*sin(a))
                    for a in np.linspace(-1.9,1.9,19)]
            curve(m,head,path,17,'4c3227' if i%2 else '644639',CLOTH,Y,.55,10)


def headdress(m,head,c):
    name = m.name
    if name in SHADE+('peasant','bandit'):
        hood(m,head,c,'27242b' if name in SHADE else '766554' if name=='peasant' else '68523e')
    if name in ('arch-lich','vampire-lord'):
        arch = name=='arch-lich'
        trim = BRASS if arch else STEEL
        centre = c+v(-.012,.059)
        collar(m,head,centre,Y,.101,.034,trim,METAL,IRON,34)
        for i in range(19):
            a = tau*i/19
            d = v(cos(a),0,sin(a))
            p = centre+.097*d
            reach = .133 if arch else .043
            curl(m,head,p,p+.61*reach*d+(reach+.034*(i%2))*Y,-.014*d,13,trim,LINEN)
            ball(m,head,p+.005*d,(.009,.011,.009),BLOOD if not arch else CYAN,
                 METAL if not arch else LIGHT,8,5)
    if name=='mummy':
        for i,h in enumerate((-.084,-.057,-.033,.027,.049,.071,.089)):
            rx = .082 if h<0 else .094 if h<.06 else .081 if h<.08 else .061
            rz = .067 if h<0 else .079 if h<.06 else .066 if h<.08 else .053
            path = [c+v(rx*cos(a)-.009,h+.008*sin(2*a+i)+.006*cos(a+.8*i),rz*sin(a))
                    for a in np.linspace(0,tau,28)]
            curve(m,head,path,19,WRAP if i%2 else '887556',CLOTH,Y,.27,12)
            line = [p+.015*Y+.001*X for p in path]
            curve(m,head,line,2,LINEN,CLOTH,Y,n=5,smooth=1)


def visage(m, head, jaw, c, flesh):
    start = len(m.xyz)
    if m.name in GHOUL:
        beast_face(m,head,jaw,c,flesh)
        for p in m.xyz[start:]:
            p[:] = c+(p-c)*v(.94,1.12,1.03)
        return
    if m.name in GUARD+LICH+SHADE+('mummy',):
        # Set the wight forward under the cowl. The wraith retreats into its shadow.
        center = c+v(.044 if m.name=='wight' else .023 if m.name=='wraith' else 0,-.008)
        skull(m,head,jaw,center,flesh,m.name!='lich')
    else:
        living(m,head,jaw,c,flesh)
        if m.name in ('peasant','flesh-golem'):
            for p in m.xyz[start:]:
                if m.name=='peasant':
                    p += .022*X
                else:
                    p[:] = c+(p-c)*1.06+v(.063,.022)
    headdress(m,head,c)
    # Reduce cranial volume under the hood and crown with the jaw still
    # seated on the same hinge. Lift the gaze on the forward leaning ranks.
    factor = {'flesh-golem':1.,'halfling':1.02,'bandit':.81,
              'peasant':.83,'zombie':.83,'mummy':.8}.get(
              m.name,.76 if m.name in VAMPIRE else .87 if m.name in SHADE else .81)
    pitch = .17 if m.name in ('zombie','peasant','bandit','flesh-golem') else .09
    for p in m.xyz[start:]:
        x,y,z = (p-c)*factor
        p[:] = c+v(x-y*pitch,y+x*pitch,z*.96)
