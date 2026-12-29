"""Orbital rims, jaws, human portraits and head coverings for the grave host."""
from math import cos, sin, tau

import numpy as np

from haven_portraits import FRACTIONS, SECTIONS, refine
from skin import (CLOTH, FUR, LIGHT, LINEN, METAL, SIDES, STEEL, X, Y, Z, unit, v)
from .necropolis import (ASH, BLACK, BLOOD, BONE, BRASS, CYAN, GHOUL, GUARD, IRON,
                         LICH, RISEN, SHADE, VAMPIRE, VOID, WRAP)
from .necro_sculpt import (BONE_SURFACE, SKIN_SURFACE, ball, collar, curl, curve,
                           ring, rivets, tatter)


def skull(m,head,jaw,c,bone,glow=True):
    """Zygomatic arch, nasal cavity, bony orbital lip and a separate mandible."""
    field = BONE_SURFACE
    start_cranium = len(m.xyz)
    hollow = m.name=='wraith'
    relic = head==jaw
    m.loft(head,bone,[(c+v(-.018,-.054),.036,.025,ASH),
           (c+v(-.036,-.034),.044,.053),(c+v(-.04,-.003),.061,.071),
           (c+v(-.039,.016),.067,.075),(c+v(-.024,.033),.087,.076),
           (c+v(-.018,.061),.086,.072),(c+v(-.021,.083),.066,.058),
           (c+v(-.026,.098),.039,.035),(c+v(-.026,.104),.016,.014)],24,field,smooth=3)
    # Pinch the temples where the zygoma turns into the side of the skull.
    # Two distinct frontal bosses replace the round cranial dome.
    for i in range(start_cranium,len(m.xyz)):
        x,y,z = m.xyz[i]-c
        hollowing = np.exp(-((y-.026)/.022)**2-((x-.013)/.047)**2)
        brow = np.exp(-((y-.038)/.028)**2-((abs(z)-.031)/.024)**2)
        m.xyz[i] += v(.009*brow if x>0 else 0,0,-.17*z*hollowing)
        m.colours[i] *= 1-.39*hollowing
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
            h = .016-.0008*i+.004*(i==2)
            for direction,joint in ((-1,head),(1,jaw)):
                p = pos if direction<0 else pos-v(.004,.033)
                wear = .82+.21*sin(i*4.9+s+direction)
                if (i,s,direction)==(4,1,-1) and m.name in ('skeleton','wight'):
                    wear=.23
                enamel = bone if hollow else 'd7c7a8'
                tip = p+direction*Y*h*wear+dx*X
                m.loft(joint,bone,[(p-.006*direction*Y,.0036,.0032,ASH),
                       (p,.0052,.0049,bone),(p+.003*direction*Y,.0055,.0044),
                       (.35*p+.65*tip,.0048,.0041,enamel),
                       (tip,.0033,.0038,bone if hollow else LINEN)],
                       12,field,direction*Y,X,smooth=2)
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
            r = .0026 if hollow else .0048
            ball(m,head,eye,(r*.69,r*.68,r*1.31),'22749a',LIGHT,16,10)
            ball(m,head,eye+.002*X,(r*.54,r*.43,r*.79),CYAN,LIGHT)
            ball(m,head,eye+v(.003,.0007,-.001*s),(.0008,.0008,.0009),'dcffff',LIGHT)
        # A broad rising ramus behind the molars meets a tapered temporal arch.
        curve(m,jaw,[c+v(x,y,z*s) for x,y,z in (
              (.037,-.085,.032),(.014,-.079,.047),(-.009,-.071,.053),
              (-.015,-.053,.054),(-.009,-.029,.056),(.003,-.015,.057))],
              (7,13,16,16,9,2),bone,field,X,.48,16,3)
        curve(m,head,[c+v(x,y,z*s) for x,y,z in (
              (-.066,.018,.062),(-.038,.017,.074),(-.008,.022,.069),
              (.025,.029,.062),(.048,.031,.047),(.063,.026,.037))],
              (2,4,5,7,9,4),bone,field,Y,.7,12,3)
        # Lacrimal groove, infraorbital canal and mental foramen.
        for joint,x,y,z in ((head,.061,-.023,.048),(jaw,.053,-.084,.037)):
            ball(m,joint,c+v(x,y,z*s),(.0033,.0021,.0026),VOID,field)
        for i in range(4):
            root = c+v(.075-.0015*i*i,-.041,s*(.006+.008*i))
            curve(m,head,[root-.006*Y,root+.003*Y,root+v(-.007,.019,.005*s)],
                  (2,4,1),bone,field,Z,.76,9,3)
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
    if not relic:
        # Angle the lower jaw open relative to its hinge without moving the joint.
        drop = {'skeleton':.105,'skeleton-warrior':.042,'wight':.08,'arch-lich':.05,
                'lich':.04}.get(m.name,.019)
        for i in range(start_cranium,len(m.xyz)):
            x,y,z = m.xyz[i]-c
            if m.bones[i][0]==jaw:
                u,w = x+.019,y+.023
                x,y = u*cos(drop)+w*sin(drop)-.019,w*cos(drop)-u*sin(drop)-.023
                z *= .9
            # Narrow the dental arch and recess the forehead above the brow.
            z *= np.interp(y,[-.09,-.044,-.016,.031,.069],[.86,.89,.97,1.,1.04])
            if y>.022:
                x -= .26*(y-.022)
            m.xyz[i] = c+v(x,y,z)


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
        ball(m,head,eye,(.024,.017,.017),VOID,field,19,10)
        ball(m,head,eye+v(.014,.001,.009*s),(.011,.009,.01),'6e4931',field,16,10)
        ball(m,head,eye+v(.019,.001,.014*s),(.007,.008,.006),VOID,field,16,10)
        ball(m,head,eye+v(.023,.005,.017*s),(.002,.002,.002),LINEN,LIGHT)
        for sign in SIDES:
            path = [eye+v(-.027*t,.009*t+sign*.014*(1-t*t),s*(.014+.013*t-.012*t*t))
                    for t in np.linspace(-1,1,11)]
            curve(m,head,path,[2+(.36 if sign>0 else .16)*i*(10-i)
                  for i in range(11)],flesh,field,Y,n=10)
        curve(m,head,[c+v(x,y,s*z) for x,y,z in
              ((.149,.013,.024),(.139,.036,.047),(.108,.045,.072),
               (.078,.057,.076),(.022,.061,.064))],
              (3,12,13,12,2),flesh,field,Y,1.41,12,3)
        nostril=c+v(.156,.004,.033*s)
        ball(m,head,nostril,(.01,.012,.011),'341d1a')
        ring(m,head,nostril+.005*X,Y,Z,.013,.011,3.8,flesh,field)
        for k in range(5):
            root=c+v(.156-.002*k,.015+.004*k,s*.012)
            curve(m,head,[root,root+v(-.009,.004,.016*s),
                  root+v(-.015,.002,.035*s),root+v(-.036,.013,.051*s)],
                  (1,3,2,.5),flesh if k%2 else '695042',field,Y,n=9)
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
            curve(m,joint,p,10,'743533',field,Z)
            for i,a in enumerate(p[::2]):
                length = (.059 if i in (2,3,6) else .03)*(.71 if sign>0 else 1)
                length *= .9+.17*sin(i*7+s)
                ball(m,joint,a-.003*sign*Y,(.011,.012,.009),'87534b',field)
                curl(m,joint,a,a+v(-.012,length*sign,.005*s*sin(i*4)),v(.008,.002),
                     9,'927154','e9d8b8',n=14)
        tongue=[c+v(x,y,z*s) for x,y,z in
                ((-.013,-.064,.014),(.029,-.071,.009),(.066,-.079,.012),(.107,-.101,.011))]
        curve(m,jaw,tongue,(21,23,17,8),'90474a',field,Z,.55,14,4)
        if savage:
            for i in range(4):
                p = c+v(.084-.043*i,.057,s*.056)
                curl(m,head,p,p+v(-.109,.054+.014*i,.023*s),v(.016,.017),22,ASH,BONE)


def living(m,head,jaw,c,flesh):
    """Blend the Haven face sections across the moving mandible."""
    name = m.name
    vampire = name in VAMPIRE
    brute = name=='flesh-golem'
    dead = name in RISEN
    scale = np.array([1.31,1.28,1.69 if brute else 1.28 if vampire else 1.37])
    drop = .025 if name=='zombie' else .012 if brute or vampire else 0
    def point(x,y,z=0):
        return c+v(x,y,z)*scale*.001
    start = len(m.xyz)
    for k,(y,w,back,row) in enumerate(SECTIONS):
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
            if y<=-42:
                # Preserve the masseter on both sides of the open mouth.
                fall = max(0.,1-(z/w*1.93)**2)
                fall += (1-fall)*min(1.,(-42-y)/20)*.69
                p -= Y*drop*fall
                p -= X*drop*.17*fall
                if y==-42 and drop:
                    p -= X*.024*fall
            tone = flesh
            if -47<=y<=-38 and abs(j)<5:
                tone = '6b3d3e' if dead else '914846' if vampire else 'ab6656'
            if abs(j) in range(3,8) and -10<=y<=5:
                tone = '5f453e' if dead else '886e70' if vampire else '995e44'
            if dead and j<0:
                tone = '60433e' if brute else '796e58'
            if y==-42 and abs(j)<5:
                tone = '351517'
            m.point(head,p,tone,SKIN_SURFACE)
        if k:
            m.join(start+34*(k-1),34)
    refine(m,start,34,3,3)
    # Orbital bags, ridge of the cheekbone, hollow beside the mouth and
    # the nasolabial fold all live in the moving cheek, below its stubble.
    x,y,z = (np.array(m.xyz[start:])-c).T*1000
    side = abs(z)
    def region(height,width,dy,dz):
        return np.exp(-((y-height)/dy)**2-((side-width)/dz)**2)*np.clip(x/48,0,1)
    bag = region(-10,27,5,16)
    cheek = region(-21,45,11,15)
    hollow = region(-38,49,14,16)
    crease = region(-40,20-(y+35)*.51,16,2.4)
    lift = 2*bag+4*cheek-(8 if dead or vampire else 3.5)*hollow-2.6*crease
    for i in range(start,len(m.xyz)):
        k = i-start
        m.xyz[i] += .001*lift[k]*v(1,0,z[k]/54)
        m.colours[i] *= 1+.08*cheek[k]-.22*hollow[k]-.36*crease[k]-.18*bag[k]
    for i in range(start,len(m.xyz)):
        x,y,z = m.xyz[i]-c
        w = max(0.,min(1.,(-y-.04)/(.027+drop*.52)))
        w *= max(0.,min(1.,(.069-abs(z))/.032))
        m.bones[i] = (head,jaw,0,0)
        m.weights[i] = (1-w,w,0,0)
        if name in ('halfling','peasant'):
            # Grow short bristles directly on the refined cheek surface.
            # Use its skin blend so the roots follow the lip and mandible.
            chin = y < -.065+.023*min(1.,abs(z)/.056)**2
            lip = -.048 < y < -.039 and .003 < abs(z) < .029
            if x > .009 and (chin or lip):
                m.colours[i] *= .79+.09*sin(i*3.79)
                if sin(i*8.15) > -.26:
                    p = m.xyz[i]
                    out = unit(v(x,-.016,z))
                    across = unit(np.cross(out,Y))
                    length = (.004 if name=='halfling' or lip else .009)*(.94+.3*sin(i*4))
                    end = p+.0026*out-length*Y+.0021*sin(i*2.7)*across
                    curve(m,(head,jaw,w),[p-.0006*out,p+.0016*out-.32*length*Y,end],
                          (.61,.54,.11),'5e3926' if i%3 else '422d23',FUR,across,n=6,smooth=1)
    if drop>.005:
        ball(m,jaw,point(42,-42)-.47*drop*Y,(.026,.61*drop,.029),'311619')
    for s in SIDES:
        nose = 66 if brute else 71
        ball(m,head,point(nose,-25,6*s),(.003,.002,.005),'4a342d')
        curve(m,head,[point(nose,-24,8*s),point(68,-21,10*s),
              point(64,-24,13*s),point(61,-27,11*s)],(1,4,3,.7),flesh,SKIN_SURFACE,Y)
        hair = BLACK if vampire else '523627'
        eye = point(54,0,s*21)
        blind = brute and s<0
        iris = 'b71928' if vampire else 'e6d9ba' if blind else '739895' if dead else '65462a'
        size = 1.36 if blind else .78 if brute else 1.
        ball(m,head,eye,(.007,.007*size,.014*size),'a08870' if dead else 'ccb59f',SKIN_SURFACE,20,12)
        ball(m,head,eye+v(.006,0,-.001*s),(.002,.0056*size,.0053*size),iris,
             LIGHT if vampire or dead else CLOTH,20,11)
        if not blind:
            ball(m,head,eye+v(.0075,0,-.001*s),(.0013,.004*size,.0026*size),VOID)
        ball(m,head,eye+v(.009,.0018,-.003*s),(.0009,.0012,.0012),'ffebdc',LIGHT)
        for sign in SIDES:
            path = [point(59-3*t-3*t*t,2.1*t+sign*3.4*size*(1-t*t),s*(21+11*size*t))
                    for t in np.linspace(-1,1,11)]
            curve(m,head,path,1.7,'5e3b37' if sign>0 else flesh,SKIN_SURFACE,Y,n=7)
            curve(m,head,[p+v(-.003,sign*.002) for p in path],
                  [1+3*sin(i*.314) for i in range(11)],flesh,SKIN_SURFACE,Y,1.37,10)
        brow = [point(x,y,s*z) for x,y,z in ((64,7,6),(64,8,13),(61,11,22),(55,15,32),(43,12,41))]
        curve(m,head,brow,(1,4,5,3,1),hair if not dead else flesh,FUR if not dead else 10,Y,.82,8,3)
        for i in range(14):
            t=i/14
            p=point(64-19*t*t,7+7*sin(2*t)+1.2*sin(31*t),s*(7+32*t))
            curve(m,head,[p,p+v(.003,.003,.004*s),p+v(-.003,.005,.009*s)],
                  (1,1.3,.22),hair if not dead else '654c41',FUR,Y,n=6)
        # Upper and lower vermilion, upturned into the snarl at each corner.
        for lower in (False,True):
            line=[]
            for t in np.linspace(0,1,13):
                fall=max(0.,1-t**2)
                x=65-10*t*t-(2 if dead else 0)
                y=(-45 if lower else -39)+(-2 if dead or vampire else -1)*t*t
                y+=1.3*sin(t*5) if not lower else -.6*sin(t*4)
                line.append(point(x,y,s*20*t)-(.92*drop*fall*Y if lower else 0))
            curve(m,jaw if lower else head,line,[.91+1.1*sin(i*.27) for i in range(13)],
                  '63332c' if dead else '875251' if vampire else '9b5745',SKIN_SURFACE,Y,1.12,11,3)
        for i in range(2):
            p = point(52,-1,33*s)
            curve(m,head,[p,p+v(-.011,.002-.005*i,.008*s),p+v(-.024,.005-.009*i,.014*s)],
                  (.31,.7,.32),'9d7568' if not dead else '624d41',SKIN_SURFACE,Y,n=7)
        for j in range(1 if vampire else 2):
            path = [point(x-j*.84,y+6*j+sin(z+j*7),s*z) for x,y,z in (
                    (64,19,1),(64,18,8),(62,21,19),(59,21,28),(53,18,36))]
            curve(m,head,path,(.28,.6,.77,.48,.21),'a27c6a' if not dead else '664738',SKIN_SURFACE,Y)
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
                fang = .025 if vampire and i==3 else .009+.002*cos(i+s)
                curl(m,head,p,p+v(-.002,-fang),v(.004,0),4.4,LINEN,'eee3c5',n=12)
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
        for i in range(-16,17,3 if name=='zombie' else 1):
            u = i/16
            p = c+v(.082-.039*u*u,.041+.016*sin(abs(u)*3.2)+.004*sin(i*7),.059*u)
            crown = c+v(.024+.014*sin(i*.8),.105+.007*cos(i*4)-.027*u*u,.066*u)
            p += v(.006*sin(i*2),.012*cos(i*4),-.008*sin(i*.76))
            if name=='zombie':
                p += v(-.023,.031)
            q = c+v(-.102,.017,.068*u)
            path = [p,p+v(.004,.016,.005*u),crown+.036*X,
                    crown,crown+v(-.061,.014,.003*u),q+.054*Y,q]
            if name=='halfling':
                path = [p+v(.011,-.012+.009*sin(2*i),-.01),p+.022*X,
                        p+v(.019,.032,.011),crown+.047*X,crown,crown-.041*X,q,
                        q+v(.002,-.046,.009),q+v(.014,-.038)]
            r = .55 if name=='zombie' else .71 if name=='halfling' else .9
            curve(m,head,path,[r*k for k in (1,8,11,13,17,14,9,7,1)],
                  hair,FUR,Z,.85,9,3)
            # Flyaways trace the comb direction and break up the solid fringe.
            for j in SIDES:
                wisp = [a+r*(.006*j*Z+.009*Y+.005*cos(k+i)*X)+
                        .003*sin(k*1.4+i*4)*Z for k,a in enumerate(path)]
                curve(m,head,wisp,(.3,1.3,2,2.6,2.1,1.5,.4,.4,.2),
                      hair if j<0 else '947352' if name=='halfling' else hair,FUR,Z,n=6)
        for i in range(0,35,2 if name=='zombie' else 1):
            a = 1.05+i*.123 if name=='halfling' else .72+i*.143
            out = v(cos(a),0,sin(a))
            u = np.cross(Y,out)
            h = (.176 if name in ('vampire-lord','zombie') else .11)+.047*sin(i*5.6)
            path = [c+.077*Y+.023*out,c+.102*Y+.051*out,c+.078*Y+.089*out,
                    c+.047*Y+.094*out-.015*X,c+.011*Y+.091*out-.035*X+.017*u,
                    c-h*.43*Y+.102*out-.043*X,c-h*.81*Y+.127*out-.081*X-.022*u,
                    c-h*Y+.133*out-.135*X]
            if name=='halfling':
                end = path[4]+(.037+.023*sin(i*3.51))*Y
                path = path[:4]+[end+.014*out,end+u*.02-.023*Y,end-.012*out-.03*Y]
            r = .39 if name=='zombie' else .74
            wave = .028 if vampire else .013
            path = [p+wave*sin(.9*i+k*1.83)*u+.018*sin(i*2.7+.66*k)*out
                    for k,p in enumerate(path)]
            curve(m,head,path,[r*j for j in (6,17,20,16,16,14,11,1)],hair,FUR,u,.74,10,3)
            for j in SIDES:
                wisp = [p+.01*r*j*u+.012*r*out+.005*sin(k*2+i)*Y for k,p in enumerate(path)]
                curve(m,head,wisp,(2,6,6,5,4,3,2,.4),hair,FUR,u,.6,6)
    if name=='halfling':
        for j in range(36):
            a=tau*j/36
            root=c+v(.071*cos(a),.059+.023*sin(j*4),.072*sin(a))
            t=v(-sin(a),0,cos(a))
            path=[root+.013*(cos(b)*t+sin(b)*Y)+.003*b*v(cos(a),0,sin(a))
                  for b in np.linspace(0,6.6,12)]
            curve(m,head,path,[2+5*sin(.28*k) for k in range(12)],
                  '804b2b' if j%3 else '533322',FUR,Y,n=7)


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
            point = c+v(x+.05*up+.019*max(0.,up)**19-(.038 if ghost else .067)*min(1.,k/6),
                        y+(r+gather)*up-.024*abs(side),side*(d-.017*up+gather))
            m.point(head,point,paint,CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    refine(m,start,n,2,1)
    # A worn double welt and broken overcasting on the hood opening.
    line = m.xyz[start+18*n:start+19*n]
    edging = '403c45' if ghost else '987757'
    curve(m,head,line+[line[0]],3.8,edging,CLOTH,X,n=8)
    for i,p in enumerate(line):
        if i%7 and not ghost:
            normal = unit(p-c-.065*X)
            curve(m,head,[p-.008*X+.006*normal,p+.004*X+.006*normal,
                          p+.006*X-.004*normal],(1,1.6,.6),LINEN,CLOTH,X,n=6)
    for s in SIDES:
        for i in range(3):
            a = c+v(.072-.083*i,.034+.034*i,(.116-.01*i)*s)
            tatter(m,head,a,a+v(-.057-.06*i,-.192-.025*i,.064*s),s*Z,.054,cloth,BLACK)
    if m.name=='bandit':
        for i in range(4):
            path = [c+v(.122*cos(a),-.029-.022*i+.016*sin(3*a+i),.108*sin(a))
                    for a in np.linspace(-1.9,1.9,19)]
            curve(m,head,path,17,'4c3227' if i%2 else '644639',CLOTH,Y,.55,10)


def crown_helm(m,head,c):
    """Ivory skullcap, articulated cheek guards and a pierced bronze coronet."""
    brass, gold, recess = '996231', 'edbc69', '38241d'
    centre = c-.014*X
    m.loft(head,'dfcbab',[(centre+h*Y,r,.92*r) for h,r in
           ((.022,.097),(.062,.11),(.094,.103),(.126,.079),(.145,.044),(.15,.009))],
           32,BONE_SURFACE,smooth=3)
    collar(m,head,centre+.046*Y,Y,.112,.032,brass,METAL,gold,48)
    for s in SIDES:
        # Keep the zygomatic arch and eye socket exposed below the brow.
        jaw = [(centre+v(x,y,s*z),w,.014) for x,y,z,w in
               ((-.004,-.08,.054,.047),(-.029,-.055,.066,.059),
                (-.034,-.012,.076,.064),(-.023,.024,.077,.081),(-.008,.049,.071,.088))]
        m.loft(head,'ccb28a',jaw,18,BONE_SURFACE,smooth=3)
        curve(m,head,[p+w*X for p,w,_ in jaw],5,gold,METAL)
        curve(m,head,[p+.71*w*X+.01*s*Z for p,w,_ in jaw],3,brass,METAL)
    for i in range(8):
        a = i*tau/8
        d, side = v(cos(a),0,sin(a)),v(-sin(a),0,cos(a))
        # Open pointed arches stand proud of the dome. The front arch is tallest.
        foot = centre+.108*d+.059*Y
        apex = .126 if i==0 else .094 if i%2==0 else .077
        for s in SIDES:
            path = [foot+t*apex*Y+s*w*side-r*d for t,w,r in
                    ((0,.034,0),(.44,.031,.003),(.72,.02,.008),(1,0,.014))]
            curve(m,head,path,(8,8,7,5),brass,METAL,side)
            curve(m,head,[p+.006*d for p in path],3,gold,METAL,side)
        ball(m,head,foot+apex*Y-.014*d,(.006,.008,.006),gold,METAL,9,6)
        # Recessed lozenges sit between the ribs of the coronet.
        p = foot+.35*apex*Y
        m.loft(head,brass,[(p-.016*d,.33*apex,.019),(p+.003*d,.33*apex,.019,gold),
               (p+.006*d,.23*apex,.012,recess),(p+.009*d,.09*apex,.005,brass)],
               4,METAL,d,Y)
        for j in range(2):
            b = a+j*tau/16
            p = centre+.114*v(cos(b),0,sin(b))+.046*Y
            ball(m,head,p,(.006,.008,.006),recess,METAL,8,5)
    # Planar stone facets on a stepped gold bezel.
    bezel = centre+.046*Y
    m.loft(head,brass,[(bezel+.102*X,.038,.027),(bezel+.121*X,.037,.026,gold),
           (bezel+.126*X,.03,.021,recess),(bezel+.128*X,.026,.016,'0b6867'),
           (bezel+.139*X,.011,.007,'56cfbe')],4,METAL,X,Y)


def headdress(m,head,c):
    name = m.name
    if name in SHADE+('peasant','bandit'):
        hood(m,head,c,'27242b' if name in SHADE else '766554' if name=='peasant' else '68523e')
    if name=='lich':
        collar(m,head,c+v(-.028,.051),Y,.086,.013,'878077',METAL,IRON,34)
        for k in range(9):
            d=v(cos(k*tau/9),0,sin(k*tau/9))
            p=c+v(-.028,.049)+.086*d
            ball(m,head,p,(.006,.009,.006),STEEL,METAL)
    if name=='arch-lich':
        crown_helm(m,head,c)
    if name=='vampire-lord':
        trim = STEEL
        centre = c+v(-.012,.059)
        collar(m,head,centre,Y,.101,.034,trim,METAL,IRON,34)
        for i in range(19):
            a = tau*i/19
            d = v(cos(a),0,sin(a))
            p = centre+.097*d
            reach = .043
            curl(m,head,p,p+.61*reach*d+(reach+.034*(i%2))*Y,-.014*d,13,trim,LINEN)
            ball(m,head,p+.005*d,(.009,.011,.009),BLOOD,METAL,8,5)
    if name=='mummy':
        ball(m,head,c+v(-.012,.075),(.08,.035,.068),'836c50',CLOTH,24,12)
        for j in range(-2,3):
            path=[c+v(.084*cos(a)-.009,.051+.057*sin(a)-.002*j*j,
                      .021*j+.007*cos(a)) for a in np.linspace(.09,3.2,21)]
            curve(m,head,path,15,'ae916e' if j%2 else WRAP,CLOTH,Z,.35,12)
            curve(m,head,[p+.013*Z+.003*Y for p in path],2,LINEN,CLOTH,Z,n=6)
        for i,h in enumerate((-.084,-.057,-.033,.027,.049,.071,.089)):
            rx = .082 if h<0 else .094 if h<.06 else .081 if h<.08 else .061
            rz = .067 if h<0 else .079 if h<.06 else .066 if h<.08 else .053
            path = [c+v(rx*cos(a)-.004,h+.016*sin(a+i*.6)+.006*cos(a+.8*i),rz*sin(a))
                    for a in np.linspace(-2.7,tau-2.42,32)]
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
        center = c+v(.029 if m.name=='wight' else .002 if m.name=='wraith' else 0,-.008)
        skull(m,head,jaw,center,flesh)
    else:
        living(m,head,jaw,c,flesh)
        if m.name in ('peasant','bandit','flesh-golem'):
            for p in m.xyz[start:]:
                if m.name!='flesh-golem':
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
        if m.name in GUARD+LICH:
            p[:] += v(.006,-.025)
