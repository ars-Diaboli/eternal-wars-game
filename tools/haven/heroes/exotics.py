"""Mounted cats, wild boars, and the two very different rhinoceroses."""
from math import cos, sin, tau

import numpy as np

from roster.academy_detail import hoop, tress
from roster.dungeon_beasts import animal_eye
from roster.dungeon_fine import (BONE, INK, LEATHER, POLISH, SCALES, SKIN,
                                 cabochon, cord, leaf, muscle)
from skin import (BELT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, METAL, SIDES,
                  Skin, X, Y, Z, colour, unit, v)


def barrel(m, bone, paint, sections, finish=FUR):
    rings = [(v(x, y), ry, rz) for x, y, ry, rz in sections]
    m.loft(bone, paint, rings, 84 if finish == FUR else 76, finish, X, Y, smooth=12)


def toes(m, joint, p, paint, boar, hell, rock):
    """Split hoof, tripartite stone foot, or the long foreclaws of the demon."""
    if hell:
        # A palm carried on four spreading knuckles, with separate curved talons.
        muscle(m,joint,p+v(-.102,.07),p+v(.088,-.037),.135,.094,paint,SCALES,n=28)
        for i in (-1.5,-.5,.5,1.5):
            tip = p+v(.105-.022*abs(i),-.006,.076*i)
            a = p+v(-.066,.054,.047*i)
            mid = (a+tip)*.5
            cord(m,joint,[a,mid+.014*Y,tip,tip+v(.011,-.049),tip+v(-.019,-.079)],
                 [.042,.051,.056,.046,.017],paint,SCALES,18,'251e23')
            cord(m,joint,[tip-.018*X,tip+v(.034,.009),tip+v(.076,-.008),
                 tip+v(.109,-.049),tip+v(.119,-.092)],
                 [.029,.038,.03,.016,.001],'5c4a46',POLISH,23,'130e15',steps=5)
            for s in SIDES:
                cord(m,joint,[a+.044*Y,mid+.064*Y,tip+v(-.026,.061,.021*s),
                     tip+v(.01,.048,.036*s),tip+v(.033,.023,.04*s)],
                     [.001,.0035,.004,.003,.001],'ed6c20',LIGHT)
        return
    if boar:
        # Two separate splayed toes growing from a shared pastern.
        for s in SIDES:
            m.loft(joint,'514035',[(p+v(.041,-.098,.041*s),.067,.029,'241d19'),
                   (p+v(.043,-.092,.039*s),.072,.031),
                   (p+v(.033,-.074,.036*s),.069,.033,'665041'),
                   (p+v(.013,-.043,.03*s),.06,.029,'423127'),
                   (p+v(-.003,-.024,.023*s),.048,.025),
                   (p+v(-.019,.008,.015*s),.031,.02,paint)],22,SKIN,smooth=4)
            cord(m,joint,[p+v(-.036,.016,.026*s),p+v(-.049,-.003,.034*s),
                 p+v(-.056,-.035,.037*s)],[.01,.016,.003],'5e4d43',SKIN,10,'30231c')
        return
    for i in (-1, 0, 1):
        base = p+v(.042-.016*abs(i), -.098, i*.063)
        hue = 'aa9169' if rock else '79614f'
        wide = .043
        m.loft(joint, hue, [(base, .078, wide, '6c5947' if rock else '261c18'),
               (base+.013*Y, .08, wide), (base+v(-.009,.047), .069, wide),
               (base+v(-.023,.073), .048, wide*.88, paint),
               (base+v(-.041,.103), .039, wide*.75, paint)],
               9 if rock else 18, SCALES, smooth=1 if rock else 3)


def limbs(m, paint, pale, cat=False, boar=False, hell=False):
    rock = not (cat or boar or hell)
    finish = FUR if cat or boar else SCALES
    for s in SIDES:
        for front in (False,True):
            root = v(.253 if front else -.302, .558, (.145 if cat else .158)*s)
            knee = root+v(.025 if front else -.103,.245-root[1],.017*s)
            step = (.142 if front else -.081)*s
            if cat or hell or rock:
                # The near and far front paws must clear each other from the
                # default three-quarter view as well as a direct side view.
                # The studio projection subtracts 0.6 z from x. Account for
                # that foreshortening in the near paw's forward reach.
                stride = .141 if cat else .168 if hell else .108
                step = (stride if front else -.075)*s
                if front:
                    knee += (.107 if cat or hell else .092)*s*X
                    step -= .044
            elif front:
                knee += .079*s*X
                step = .071*s
                step -= .055
            ankle = knee+v(step+(.093 if front else .03), (.076 if cat else .098)-knee[1])
            leg = m.bone('Foreleg' if front else 'Haunch',0,root,s)
            lower = m.bone('Hoof' if front else 'Hock',leg,knee,s)
            foot = m.bone('Toe',lower,ankle,s,'front' if front else 'rear')
            # The round shoulder and tucked stifle share the same slant at the ankle.
            width = (.91 if cat else .91 if boar else 1.18 if hell and front else 1.08) * (1 if front else 1.16)
            bend = (-.026 if cat and s>0 else -.047) if front else .093
            rings = []
            for t,rx,rz in [(-.39,.039,.037),(-.28,.116,.084),(-.1,.139,.105),
                            (.14,.124,.103),(.47,.099,.085),(.72,.076,.061),
                            (.94,.061,.055),(1.05,.057,.053),(1.14,.033,.026)]:
                pt = root+t*(knee-root)+bend*max(0,sin(t*tau*.5))*X
                rings.append((pt,rx*width,rz*width))
            m.loft(leg,paint,rings,52 if not boar else 26,finish,-Y,X,smooth=8)
            # Run a raised extensor down the leg, fading into the tendon.
            side = s*Z
            a = root+width*.081*side
            b = .65*root+.35*knee+width*.094*side+bend*.81*X
            c = .3*root+.7*knee+width*.055*side+bend*.81*X
            cord(m,leg,[a,b,c,knee+.044*side],
                 [(.018,.035),(.021,.071),(.016,.039),(.007,.012)],
                 paint,finish,18,pale,guide=side,steps=6)
            span = .048 if cat else .048 if boar else .086 if hell and front else .072
            cord(m,lower,[knee+.033*Y,knee,.6*knee+.4*ankle,ankle,ankle-.045*Y],
                 np.array([.81,1.12,.87,1.09,.84])*span,paint,finish,40 if not boar else 24,
                 pale,steps=9)
            if cat:
                cord(m,foot,[ankle+.048*Y,ankle,ankle+v(.037,-.023),ankle+v(.077,-.029)],
                     [(.034,.033),(.053,.051),(.046,.066),(.033,.06)],
                     paint,FUR,26,pale,guide=Y)
                for j in (-1.5,-.5,.5,1.5):
                    toe = ankle+v(.109-.016*abs(j),-.042,.034*j)
                    muscle(m,foot,toe-.055*X,toe+.036*X,.022,.034,pale,FUR,n=20)
            else:
                toes(m,foot,ankle,paint,boar,hell and front,rock)


def coat_pattern(m, snow):
    """Jittered rosettes over the dense coat. Keep spots continuous across joints."""
    indices = [i for i,f in enumerate(m.finish) if f[0] == FUR]
    x,y,z = np.asarray(m.xyz)[indices].T
    base = np.asarray(m.colours)[indices]
    # Adjust the spacing on the face and paws to give smaller dots.
    u = (x+.13*np.abs(z)+.009*np.cos(41*y)+.32*np.maximum(x-.39,0))/.084
    w = (y+.23*np.abs(z)+.008*np.cos(39*x)+.27*np.minimum(y-.26,0))/.079
    u += .36*np.sin(w*2.7+x)
    i,j = np.floor(u), np.floor(w)
    phase = 24.7*i+4.713*j
    a,b = u-i-.5-.105*np.cos(phase), w-j-.5-.1*np.sin(phase*1.72)
    r = np.hypot(a,b)
    if snow:
        arc = np.cos(3*np.arctan2(b,a)+phase)
        centre = np.where((y<.27)|(x>.4), .065, .177+.057*np.cos(phase))
        ink = np.clip((.164+.045*arc-np.abs(r-centre))*15,0,1)
        ink = np.maximum(ink,.3*(r<centre))
        ink *= np.clip((y-.06)*22,.11,1)
        # Clear the orbit and the pale muzzle. The fine forehead dots below
        # replace the body rosettes instead of multiplying two sets together.
        mask=np.clip((x-.394)*11,0,1)*np.clip((y-.53)*14,0,1)
        base *= 1-.952*(ink*(1-mask))[:,None]
        # A snow leopard's forehead has tightly spaced, small solid dots,
        # diminishing at the bare bridge of the nose.
        face = (x>.396)&(y>.59)
        dx = (x+.8*y+.7*np.abs(z)+.005*np.sin(92*y))/.043
        dy = (y-.75*x+.006*np.sin(67*x))/.034
        dots = np.hypot(dx-np.round(dx),dy-np.round(dy))
        density = np.clip((.643-x)*15,0,1)*np.clip((y-.616)*8,0,1)
        base[face] *= (1-.89*density[face]*np.clip((.327-dots[face])*8,0,1))[:,None]
    else:
        light = .85+.14*np.cos(phase)-.34*np.exp(-((r-.264)/.081)**2)
        # Cool reflected light across the shoulder, cheek and lower legs.
        light += .36*np.clip((np.abs(z)-.08)*11,0,1)+.14*np.cos(17*y+8*x)
        base *= light[:,None]
    guard = np.sin(176*y+53*x+2.7*np.sin(39*z)+1.4*np.sin(38*x))
    inner = np.clip((.17-np.abs(z))*4,0,.49)*np.clip((.53-y)*6,0,1)
    base *= ((1-inner)*(1+.11*guard+.062*np.sin(379*x-158*y)))[:,None]
    for i,c in zip(indices,base):
        m.colours[i] = c


def pelt(m,boar,snow):
    """Flow the nap away from the muzzle and down the shoulder and flanks."""
    xyz=np.asarray(m.xyz)
    normal=m.normals()
    rng=np.random.default_rng(1081)
    x,y,z=xyz.T
    cheek=(x>.403)&(y>.56) if not boar else (x>.383)&(y>.324)
    visible=(normal[:,2]*z>.043)&(y>.064)&(x<(.64 if boar else .613))
    visible &= np.asarray([f[0]==FUR for f in m.finish])
    ids=np.flatnonzero(visible)
    weight=1+3*cheek[ids]+1.5*(x[ids]<-.516)
    count=2350 if boar else 2760 if snow else 1600
    for i in rng.choice(ids,size=count,p=weight/weight.sum(),replace=False):
        joint=m.bones[i][0]
        a=xyz[i]
        n=normal[i]
        if a[0]<-.51:
            axis=v(-.45,-1 if a[0]>-.735 else .95)
        else:
            axis=v(-.32 if a[1]<.37 else -1,-.3-.69*rng.random())
        axis+=rng.normal(0,.162,3)
        along=unit(axis-n*np.dot(axis,n))
        across=np.cross(n,along)
        length=(.034 if boar else .025 if snow else .014)*(.66+.78*rng.random())
        if cheek[i]:
            length*=1.28 if boar else .89
        shade=m.colours[i]*(.74+.59*rng.random())
        # A bent, ridged tuft. The tip lifts off the hide but the roots
        # start under it, so the tufts read as locks even at grazing angles.
        start=len(m.xyz)
        for t,wide,rise in ((-.17,.13,-.06),(.34,.185,.143),(.78,.088,.156)):
            for u in (-1,0,1):
                q=a+length*(t*along+u*wide*across+(rise-.076*abs(u))*n)
                m.point(joint,q,shade*(.8+.27*t+.24*(1-abs(u))),FUR)
        m.point(joint,a+length*(along+.089*n),shade*1.16,FUR)
        for k in (start,start+1,start+3,start+4):
            m.tris.extend([(k,k+3,k+1),(k+1,k+3,k+4)])
        m.tris.extend([(start+6,start+9,start+7),(start+7,start+9,start+8)])


def cat(m,snow):
    fur, mane, bib = (('e2d5bf','443837','fffbec') if snow else
                      ('363445','16151e','484858'))
    barrel(m,0,fur,[(-.493,.49,.032,.049),(-.438,.493,.128,.123),
           (-.317,.517,.204,.172),(-.183,.544,.173,.153),
           (-.073,.535,.186,.166),(.102,.53,.215,.198),
           (.251,.53,.234,.19),(.376,.534,.162,.137),(.427,.556,.07,.061)])
    limbs(m,fur,bib,cat=True)
    tail = m.bone('Tail',0,v(-.404,.553))
    tail_path = [v(-.368,.566),v(-.481,.538),v(-.576,.462),v(-.621,.351,.023),
         v(-.657,.23,.069),v(-.732,.143,.092),v(-.834,.139,.046),v(-.891,.203,-.02),
         v(-.88,.275,-.073),v(-.853,.302,-.087)]
    if snow:
        tail_path[3:]=[v(-.644,.36,.044),v(-.718,.27,.078),v(-.796,.24,.086),
                      v(-.862,.261,.064),v(-.891,.308,.027),v(-.889,.342),v(-.877,.357)]
    tail_start=len(m.xyz)
    cord(m,tail,tail_path,
         np.array([.054,.058,.06,.062,.063,.062,.058,.05,.033,.008])*(1 if snow else .43),
         fur,FUR,36,fur,steps=11)
    tail_stop=len(m.xyz)
    neck = m.bone('Bite',0,v(.217,.57))
    p = v(.488,.715)
    barrel(m,neck,fur,[(.175,.571,.149,.153),(.264,.599,.189,.173),
           (.348,.648,.173,.157),(.438,.694,.143,.148),(.515,.708,.125,.129)])
    head = m.bone('Skull',neck,p-.069*X)
    jaw = m.bone('Jaw',head,p+v(.058,-.077))
    barrel(m,head,fur,[(.34,.703,.109,.114),(.425,.734,.133,.137),
           (.489,.721,.141,.15),(.546,.716,.129,.143),(.581,.715,.107,.116),
           (.609,.71,.084,.085),(.655,.686,.059,.072),(.677,.681,.039,.061)])
    muscle(m,jaw,p+v(-.052,-.057),p+v(.193,-.111),.108,.06,bib,FUR,n=28)
    for s in SIDES:
        # Sweeping zygomatic arch and a broad muzzle under the short bridge.
        muscle(m,head,p+v(-.036,.025,.113*s),p+v(.115,-.051,.109*s),
               .045,.058,fur,FUR,n=32)
        muscle(m,head,p+v(.031,.094,.035*s),p+v(.183,-.028,.012*s),
               .043,.037,fur,FUR,n=30)
    coat_pattern(m,snow)
    if snow:
        for i in range(tail_start,tail_stop):
            row=(i-tail_start)//36
            a=tau*(i-tail_start)/36
            t=row/99
            ring=cos(49*t+.57*cos(3*a+9*t)+.25*sin(7*a))
            shade=.97-.91*np.clip(2*(ring+.09),0.,1.)
            if t>.35:
                m.colours[i]=colour('ffefd9')*shade
    pelt(m,False,snow)
    # Rounded, open pinnae. The nose and whisker pads sit just above the
    # chin, with the lips meeting at the base of the philtrum.
    for s in SIDES:
        side = s*Z
        out = unit(X+.65*side)
        ear = p+v(-.042,.092,.104*s)
        arch = [ear-.043*side,ear+v(.012,.053,-.023*s),ear+v(0,.066,.013*s),
                ear+v(-.01,.047,.049*s),ear+v(-.007,-.026,.061*s)]
        muscle(m,head,ear-.035*Y,ear+v(-.003,.064,.012*s),.051,.025,mane,FUR,n=24)
        muscle(m,head,ear+.018*X,ear+v(.012,.052,.009*s),.039,.014,'47322e' if snow else '151219',SKIN,n=24)
        for i in range(14):
            d=ear+v(.021,.007+.003*cos(i),s*(.035-.004*i))
            cord(m,head,[d,d+v(.013,.018,-.003*s),d+v(.007,.031+.013*sin(i),-.012*s)],
                 [.0024,.0028,.0002],fur,FUR,5,mane)
        cord(m,head,arch,[.012,.011,.009,.012,.017],fur,FUR,14,mane)
        eye = p+v(.106,.022,.109*s)
        animal_eye(m,head,eye+.006*out,out,'ffc544',.025,mane,FUR,False,True)
        cord(m,head,[eye+v(-.058,.026,.032*s),eye+v(-.011,.023,.018*s),
             eye+v(.015,.018,-.003*s),eye+v(.032,.009,-.038*s)],
             [.002,.008,.006,.001],fur,FUR,14,mane)
        cord(m,head,[eye+v(-.031,-.017,.018*s),eye+v(.007,-.016,.005*s),
             eye+v(.047,-.041,-.028*s)],[.001,.008,.003],mane,FUR,12)
        a = p+v(.102,-.043,.061*s)
        muscle(m,head,a,a+v(.113,-.028,-.033*s),.046,.043,bib,FUR,n=26)
        cord(m,head,[a+v(-.024,-.032,.041*s),a+v(.042,-.051,.029*s),
             a+v(.088,-.056,-.005*s),a+v(.106,-.041,-.061*s)],
             [.002,.004,.004,.002],INK,SKIN,14)
        for i in range(12):
            root = a+v(.079-.013*(i%4),-.021+.01*(i//4),.02*s)
            m.oval(head,mane,root,(.004,.003,.004),6,FUR)
            cord(m,head,[root,root+v(.018,.014,.042*s),
                 root+v(.022-.009*i,-.023+.004*i,.105*s),
                 root+v(-.011*i,-.065+.005*i,.134*s)],
                 [.001,.0009,.0006,.00015],bib,FUR,5)
        n=p+v(.222,-.04,.02*s)
        muscle(m,head,n-.01*Y,n+.006*Y-.008*side,.008,.004,'160f16',SKIN,side,18)
        cord(m,head,[p+v(.126,-.007,.086*s),p+v(.148,-.019,.067*s),
             p+v(.188,-.037,.033*s)],[.002,.009,.003],fur,FUR,13,mane)
        # The mouth corners fall back to the cheek, without an upturned smile.
        cord(m,jaw,[p+v(.077,-.076,.105*s),p+v(.106,-.091,.102*s),
            p+v(.149,-.102,.081*s),p+v(.191,-.104,.053*s)],
            [.004,.011,.012,.004],bib,FUR,14,mane)
    m.loft(head,'22181d',[(p+v(.209,-.066),.006,.006),
           (p+v(.209,-.046),.014,.028),(p+v(.204,-.032),.015,.043,'543036' if snow else '251825'),
           (p+v(.196,-.026),.008,.029)],24,SKIN,smooth=4)
    # Carry the skull slightly ahead of the neck with the bridge sloping
    # towards the ground. Apply the same adjustment to the jaw and pivots.
    def carriage(points):
        x,y,z = points.T
        forward = np.clip((x-.353)/.23,0,1)
        x += .061*forward
        y -= .054*forward
        z *= 1-.066*forward
        return points
    ids=np.flatnonzero(np.isin(np.asarray(m.bones)[:,0],[head,jaw]))
    for i,pt in zip(ids,carriage(np.asarray(m.xyz)[ids])):
        m.xyz[i]=pt
    for i in [head,jaw]:
        name,parent,point=m.joints[i]
        m.joints[i]=name,parent,carriage(point[None,:].copy())[0]
    trim,strap,stone = (GOLD,'293e95','fbdc6b') if snow else ('b8a48b','292131','992ac5')
    for s in SIDES:
        from wings import sample
        points = [v(.133,.773,.038*s),v(.189,.721,.147*s),v(.245,.611,.244*s),
                  v(.324,.526,.259*s),v(.403,.46,.159*s),v(.434,.425)]
        def ribbon(t,u,h):
            point=sample(points,t)
            tangent=unit(sample(points,min(1,t+.002))-sample(points,max(0,t-.002)))
            outward=unit(sample([Y,Y+s*Z,.34*Y+s*Z,.55*X+s*Z,X+.65*s*Z,X],t))
            across=unit(np.cross(tangent,s*outward))
            return point+across*u+unit(s*np.cross(across,tangent))*h
        for i in range(78):
            t=i/77
            for col in range(16):
                a=col*tau/16
                q=ribbon(t,.034*cos(a),-.011*sin(a)*s)
                m.point(0,q,strap,LEATHER)
            if i:
                m.join(len(m.xyz)-32,16)
        for sign in SIDES:
            path=[ribbon(t,.031*sign,.005) for t in np.linspace(0,1,71)]
            cord(m,0,path,[.004]*len(path),trim,POLISH,7,steps=1)
            path=[ribbon(t,.024*sign,.008) for t in np.linspace(0,1,71)]
            cord(m,0,path,[.0015]*len(path),trim,POLISH,6,steps=1)
        if snow:
            for t in (.145,.225,.31,.397,.482,.724,.823,.921):
                m.sun(0,ribbon(t,0,.012),s*Z+.38*X,.015,rays=6)
        else:
            path=[ribbon(t,.012*sin(31*t),.012) for t in np.linspace(0,1,121)]
            cord(m,0,path,[.002]*len(path),trim,POLISH,6,steps=1)
            for k in range(8):
                path=[ribbon(.128+.103*k+.036*t,(-1)**k*(.009-.021*sin(t*2.7)),.012)
                      for t in np.linspace(0,1,13)]
                cord(m,0,path,np.linspace(.004,.0005,13),trim,POLISH,6,steps=1)
        if not snow:
            continue
        spot = len(m.xyz)
        cabochon(m,0,points[3],X+s*Z,.044,trim,stone)
        hoop(m,0,points[3],X,Y,.052,.006,trim)
        gem_finish(m,spot,24 if snow else 25)
        if snow:
            for i in range(-5,6):
                cord(m,0,[points[3]+.002*i*X-.041*Y,points[3]+v(.003*i,-.071),
                     points[3]+v(.006*i,-.127+.009*cos(i))],[.004,.005,.003],GOLD,CLOTH,8)
            hoop(m,0,points[3]-.062*Y,X,Z,.018,.006,trim)
    spot = len(m.xyz)
    centre=v(.449,.425)
    cabochon(m,0,centre,X,.046,trim,stone)
    if snow:
        m.sun(0,centre+.036*X,X,.045,rays=8)
        for i in range(-5,6):
            cord(m,0,[centre+.002*i*Z-.041*Y,centre+v(.003,-.071,.003*i),
                 centre+v(.008,-.119+.009*cos(i),.006*i)],[.004,.005,.003],GOLD,CLOTH,8)
        hoop(m,0,centre-.052*Y,X,Z,.018,.006,trim)
    gem_finish(m,spot,24 if snow else 25)
    return v(-.064,.762), .173


def gem_finish(m,first,channel):
    for i in range(first,len(m.xyz)):
        if m.finish[i][0] == LIGHT:
            m.finish[i] = (channel,0)


def bristles(m,fur,pale):
    """Plant short tipped locks directly on the haunches, shoulders and jowls."""
    xyz = np.asarray(m.xyz)
    normals = m.normals()
    rng = np.random.default_rng(535)
    eligible = ((xyz[:,1]>.22) & (xyz[:,1]<.691) & (np.abs(xyz[:,2])>.142)
                & (xyz[:,0]<.495) & (normals[:,2]*xyz[:,2]>.084))
    for i in rng.choice(np.flatnonzero(eligible), size=1120, replace=False):
        joint = m.bones[i][0]
        normal = normals[i]
        a = xyz[i]-.004*normal
        direction = v(-.36-rng.random()*.41, -.68-rng.random())
        axis = unit(direction-normal*np.dot(normal,direction))
        end = a+(.034+.038*rng.random())*axis+.006*normal
        mid = a+.42*(end-a)+.005*normal
        hue = pale if i%7==0 else fur
        cord(m,joint,[a,mid,end],[(.003,.005),(.002,.0035),(.0004,.0006)],
             fur,FUR,5,hue,guide=normal,steps=2)


def ear_pair(m, head, centre, paint, inside):
    for s in SIDES:
        p = centre+.121*s*Z
        edge = p+v(-.043,.14,.088*s)
        leaf(m,head,p-.045*Y,edge,.057,X,paint,paint,FUR,.74)
        leaf(m,head,p+v(.034,-.012),edge+v(.007,-.021),.036,X,inside,paint,SKIN,.58)
        for i in SIDES:
            cord(m,head,[p,p+v(i*.041,.052,.054*s),edge],
                 [.019,.014,.002],paint,FUR)


def boar_mount(m,male):
    fur, pale, under = (('a99c87','ddd0b6','5f544c') if male else
                        ('604733','ab8967','382a23'))
    barrel(m,0,fur,[(-.529,.489,.073,.06),(-.472,.485,.178,.144),
           (-.353,.504,.216,.188),(-.188,.517,.204,.188),
           (-.075,.502,.216,.201),(.081,.522,.254,.215),
           (.225,.55,.278,.222),(.343,.542,.23,.198),(.427,.511,.136,.134)])
    limbs(m,fur,under,boar=True)
    tail = m.bone('Tail',0,v(-.457,.593))
    cord(m,tail,[v(-.449,.593),v(-.574,.507),v(-.582,.37),v(-.563,.339)],
         [.024,.016,.018,.006],fur,FUR,16)
    for i in range(13):
        a = v(-.584,.41,.018*sin(i))
        tress(m,tail,[a,a+v(-.027,.001,.005*i),a+v(-.044,-.048),
              a+v(-.035+.035*sin(i*1.7),-.149+.028*cos(i))],
              [.005,.017,.023,.001],under,pale,i)
    neck = m.bone('Bite',0,v(.217,.576))
    head = m.bone('Skull',neck,v(.336,.562))
    jaw = m.bone('Jaw',head,v(.455,.454))
    barrel(m,head,fur,[(.253,.564,.217,.162),(.387,.565,.224,.19),
           (.466,.551,.201,.181),(.566,.521,.164,.14),
           (.632,.49,.118,.115),(.71,.468,.083,.089),(.763,.457,.069,.077)])
    barrel(m,jaw,under,[(.368,.473,.085,.118),(.45,.418,.105,.151),
           (.593,.393,.07,.131),(.673,.399,.052,.102),(.727,.412,.034,.07)])
    bristles(m,fur,pale)
    pelt(m,True,False)
    ear_pair(m,head,v(.406,.687),under,'744839')
    m.loft(head,'554438',[(v(.704,.464),.069,.085), (v(.75,.459),.064,.079),
           (v(.776,.46),.065,.083,'604336'),(v(.797,.462),.061,.082,'90634e'),
           (v(.806,.464),.053,.068,'624234')],
           36,SKIN,X+.22*Y,Y,smooth=4)
    for s in SIDES:
        out = s*Z
        nostril = v(.806,.465,.036*s)
        muscle(m,head,nostril-.01*X,nostril+.006*X,.018,.023,'1f1613',SKIN)
        line=[nostril+v(.002+.006*sin(a),.025*cos(a),.019*s*sin(a)) for a in np.linspace(0,tau,27)]
        cord(m,head,line,[.0053]*27,'866253',SKIN,10,'583d32',steps=1)
        for i in range(4):
            x = .673+.024*i
            a = v(x,.568-.014*i,.015*s)
            cord(m,head,[a,a+v(.004,-.024,(.071-.005*i)*s),
                 a+v(-.023,-.08,(.093-.006*i)*s)],
                 [.001,.006,.001],under,FUR,10,fur)
        p = v(.549,.568,.154*s)
        animal_eye(m,head,p,X+1.49*out,'c29046',.022,under)
        cord(m,head,[p+v(-.095,.051,.003*s),p+v(-.026,.036,.012*s),
             p+v(.061,.01,-.018*s)],[.008,.014,.006],under,FUR,14,fur)
        # Upturned ivory tusks sweep clear of the muzzle.
        cord(m,jaw,[v(.609,.396,.092*s),v(.684,.417,.168*s),v(.734,.464,.207*s),
             v(.748,.546,.218*s),v(.712,.636,.223*s)],
             [.047,.043,.033,.02,.001],'ad7c4c',POLISH,23,'fff0c8',steps=6)
        cord(m,head,[v(.432,.439,.163*s),v(.55,.426,.15*s),v(.71,.432,.095*s)],
             [.017,.011,.002],'35241e',SKIN)
        for j in range(29):
            a = v(.536+.027*cos(j*2.7),.474-.017*(j%7),(.154-.008*(j%7))*s)
            q = a+v(-.114+.04*sin(j),-.103-.039*cos(j),.014*s)
            tress(m,jaw,[a,a+v(-.041,-.015,.035*s),.42*a+.58*q+out*.019,q],
                  [.005,.015,.009,.001],fur,under,j)
        # Braided rope cheek straps meet the frontal leather plate.
        for strand in range(3):
            a,b,c = v(.155,.748,.17*s),v(.399,.39,.255*s),v(.705,.453,.115*s)
            path = []
            for j in range(55):
                t = j/54
                phase = tau*(strand/3+9*t)
                path.append((1-t)**2*a+2*t*(1-t)*b+t*t*c+.008*(Y*sin(phase)+out*cos(phase)))
            cord(m,head,path,[.009]*len(path),('ab885b','daba80','8e6e44')[strand],FUR,7,steps=1)
    for i in range(4):
        p = v(.432+i*.063,.753-.032*i-.005*i*i)
        q = p+v(.085,-.055-.014*i)
        leaf(m,head,p-.068*X,q,.134-.015*i,Y+.5*X,'69615c','b58d57',METAL,.31,True)
        for s in SIDES:
            cabochon(m,head,p+v(.005,.032,(.094-.012*i)*s),Y+X*.22,.009,'cead7a')
    # A long bristled dorsal ridge and hanging coarse locks along the belly.
    for i in range(61):
        t = i/60
        z = .15*sin(i*2.3999)
        p = v(.086+.311*t,.736+.059*sin(t*3)-z*z*2,z)
        q = p+v(-.129+.031*cos(i),.066+.034*sin(i*1.88),z*.29)
        tress(m,neck,[p,.64*p+.36*q+.022*Y,.29*p+.71*q+.013*Y,q],
              [.009,.011,.005,.0005],fur,under if i%5 else pale,i)
    for i in range(45):
        a = v(-.19+.45*i/45,.348,.144*sin(i*2.4))
        tress(m,0,[a,a+v(-.021,-.04),a+v(-.04,-.084),a+v(-.062,-.113+.033*cos(i))],
              [.012,.017,.008,.0006],fur,under,i)
    return v(-.087,.761),.202


def stone(m,joint,p,size,seed):
    """Broken limestone scutes with a darker undercut to separate the blocks."""
    dx,dy,dz = size
    paint = ('cab08b','d9c7ac','cdb595','d8c2a7')[seed%4]
    start = len(m.xyz)
    n = 22+seed%3
    m.loft(joint,paint,[(p+v(.014,-.93*dy),.51*dx,.52*dz,'745f49'),
           (p-.67*dy*Y,.84*dx,.82*dz,'a08062'),
           (p-.26*dy*Y,1.03*dx,.99*dz),(p+v(-.007,.32*dy),.95*dx,dz),
           (p+.71*dy*Y,.82*dx,.83*dz,'e1cbb0'),
           (p+v(-.01,dy),.38*dx,.43*dz,'a48760')],n,SCALES,smooth=4)
    for j in range(len(m.xyz)-start):
        i = start+j
        phase = tau*(j%n)/n+seed*3.86+.15*(j//n)
        q=(m.xyz[i]-p)/size
        # Worn planes on projecting scutes with deep seams below them.
        chip=.014*sin(5*phase)+.009*cos(7*phase)
        extent=max(abs(q[0]),abs(q[1]),abs(q[2]))
        q*=1+.29*(.93/max(.66,extent)-1)+chip
        q[1]+=.14*q[0]*sin(seed*4.178)+.09*q[2]*cos(seed*2.39)
        m.xyz[i]=p+q*size
        m.colours[i]*=.92+.05*cos(3*phase)+.14*q[1]


def mineral_cells(points):
    """Return rounded cell relief and natural tone shifts in object space."""
    base = np.floor(points)
    d1 = np.full(len(points),9.)
    d2 = d1.copy()
    hue = np.zeros_like(d1)
    for offset in np.ndindex(3,3,3):
        tile = base+offset-1
        phase = 13.127*tile[:,0]+91.97*tile[:,1]+5.122*tile[:,2]
        jitter = np.sin(phase[:,None]+[1.1,2.4,4.7])*2735.169
        delta = tile+.21+.58*(jitter-np.floor(jitter))-points
        d = np.einsum('ij,ij->i',delta,delta)
        hue = np.where(d<d1,np.sin(7.5*phase),hue)
        d2 = np.minimum(d2,np.maximum(d1,d))
        d1 = np.minimum(d1,d)
    return np.sqrt(d2)-np.sqrt(d1), hue


def carapace(m,hell,horn_start,horn_stop):
    """Continuous scales and seams, even across articulated joints."""
    ids = np.flatnonzero([f[0]==SCALES for f in m.finish])
    p = np.array(m.xyz)[ids]
    n = m.normals()[ids]
    dye = np.array(m.colours)[ids]
    q = p.copy()
    q[:,0] += .35*p[:,1]
    gap, tint = mineral_cells(q/[.042,.033,.036] if hell else q/.092)
    edge = np.exp(-11*gap)
    rise = (.0026 if hell else .002)*(.66-edge+.17*tint)
    warm = (.86+.18*tint-.51*edge+.19*np.minimum(gap*4,1))
    if not hell:
        # Pale veins and cool shadow in the strata of the limestone.
        warm = .32+.65*warm+.08*np.exp(-30*gap)
        dye *= [1.09,1.16,1.22]
    else:
        dye *= [1.28,1.37,1.49]
    dye *= warm[:,None]
    if hell:
        on_horn = (ids>=horn_start)&(ids<horn_stop)
        # A hotter core along the organic faults, fading into the horn tip.
        h=p[on_horn].copy()
        h[:,0] += .017*np.sin(45*h[:,1]+8*h[:,2])
        h[:,1] += .009*np.sin(63*h[:,2]+19*h[:,0])
        crack, hue = mineral_cells(h/[.048,.078,.054])
        cracks = np.exp(-17*crack)
        heat = np.clip((.894-h[:,1])*3.6,.18,1)
        dye[on_horn] = (colour('852909')*(.75+.32*hue[:,None])
                         +colour('f84107')*(heat*np.exp(-4*crack))[:,None]
                         +colour('ff8818')*(heat*cracks*1.9)[:,None])
        rise[on_horn] = .002*(.45-cracks)
        # Follow the skin itself down to the claw roots. This keeps the
        # fissures continuous around each wrist during the idle motion.
        fore = (p[:,1]<.308)&(p[:,0]>.004)
        wrist = q[fore]
        crack,_ = mineral_cells(wrist/[.089,.144,.082])
        heat=np.clip((.308-wrist[:,1])*5,0,1)*np.clip(wrist[:,1]*19,0,1)
        dye[fore]+=colour('ff690b')*(heat*np.exp(-18*crack)*1.46)[:,None]
    rise *= np.clip(p[:,1]*25,0,1)
    for i,pt,col in zip(ids,p+rise[:,None]*n,dye):
        m.xyz[i] = pt
        m.colours[i] = col


def shoulder(m,s,hell):
    """Raised gorget and studded harness, following the shoulder silhouette."""
    side = Z*s
    if hell:
        # Overlapping sheets fan back from the collar. An arched lower edge
        # gives the upper arm room to extend through the gait.
        for j in range(3):
            x = .311-.085*j
            track = [v(x-.021,.792-.013*j,.012*s),v(x,.761-.013*j,.153*s),
                     v(x+.025,.685-.021*j,.232*s),v(x+.05,.59-.017*j,.289*s),
                     v(x+.069,.501+.029*j,.305*s)]
            cord(m,0,track,[(.073,.022),(.071,.018),(.076,.021),
                 (.072,.018),(.056,.013)],'453b3e',METAL,32,'312931',guide=X,steps=6)
            rim = [a+v(-.048,.013,.012*s) for a in track]
            cord(m,0,rim,[.009,.008,.007,.007,.004],'a55c2b',METAL,12,'e0a061')
        # The lower lames arch around the free leg. A contrasting bronze
        # return gives the silhouette a scalloped edge at the shoulder.
        for i in range(3):
            root=v(.337-.068*i,.683-.029*i,.242*s)
            end=v(.363-.109*i,.479+.025*i,.317*s)
            leaf(m,0,root,end,.088,side,'413639','995a32',METAL,.15,True)
            arc=[root+v(.045,-.032,.013*s),
                 root*.51+end*.49+v(.05,.008,.035*s),
                 end+v(.028,.021,.014*s),end]
            cord(m,0,arc,[.003,.009,.006,.003],'915028',METAL,11,'c99054')
            cabochon(m,0,arc[1]+.006*side,side,.007,'f3bd76')
        yoke = [v(.255,.803,.012*s),v(.27,.79,.142*s),v(.284,.716,.24*s),
                v(.26,.64,.291*s),v(.169,.604,.31*s),v(.11,.505,.289*s),
                v(.076,.432,.252*s)]
        cord(m,0,yoke,[(.027,.023)]*7,'854a2d',LEATHER,20,guide=X)
        for k in SIDES:
            cord(m,0,[a+.024*k*X for a in yoke],[.005]*7,'d39858',METAL,10)
        for a,b in zip(yoke,yoke[1:]):
            for t in (.15,.58):
                p = a+t*(b-a)
                n = unit(side+.6*Y)
                cabochon(m,0,p+.02*n,n,.006,'ddb16c')
    strap = [v(.235,.792,.022*s),v(.283,.738,.182*s),
             v(.342,.638,.252*s),v(.384,.499,.284*s),
             v(.446,.412,.23*s),v(.44,.338,.142*s),v(.405,.307)]
    if not hell:
        strap = [p+v(.008,y,z*s) for p,(y,z) in zip(strap,[
                 (.029,.011),(.036,.031),(.027,.039),(.015,.021),
                 (.01,.028),(-.009,.026),(-.019,0)])]
    cord(m,0,strap,[(.025,.014)]*7,'684731',LEATHER,21,'342220',guide=X)
    for k in SIDES:
        cord(m,0,[a+.022*k*X+.006*side for a in strap],[.004]*7,'9d6741',LEATHER)
    for a,b in zip(strap[1:4],strap[2:5]):
        for t in (.1,.47,.86):
            p = a+t*(b-a)
            cabochon(m,0,p+.014*side,side,.006,'d7a563')
    centre = strap[3]+.012*side
    hoop(m,0,centre,X,Y,.035,.008,'ca8648')
    cord(m,0,[centre-.033*Y,centre+.033*Y],[.005,.005],'d19955',METAL)


def rhino_mount(m,hell):
    paint, pale, trim = (('4a3d3a','695150','bb8044') if hell else
                         ('ae9170','ceb696','8e6636'))
    barrel(m,0,paint,[(-.527,.48,.079,.084),(-.477,.48,.175,.152),
           (-.361,.481,.235,.215),(-.201,.491,.238,.222),
           (-.071,.483,.233,.218),(.083,.502,.257,.221),
           (.215,.529,.282,.242),(.353,.527,.245,.201),(.443,.54,.157,.148)],SCALES)
    limbs(m,paint,pale,hell=hell)
    tail = m.bone('Tail',0,v(-.467,.552))
    if hell:
        path = [v(-.403,.562),v(-.559,.508),v(-.681,.401),v(-.694,.271),
                v(-.614,.21),v(-.593,.151),v(-.648,.098)]
        cord(m,tail,path,[.05,.042,.032,.025,.023,.036,.001],paint,SCALES,23,INK,steps=6)
        for s in SIDES:
            line = [a+s*r*Z for a,r in zip(path,[.036,.031,.023,.024,.022,.035,.002])]
            cord(m,tail,line,[.001,.001,.002,.003,.005,.006,.001],'8e2410',LIGHT,8,'ff740d')
            leaf(m,tail,path[-3]+v(.038,.041),path[-1],.041,Z*s,INK,'993413',METAL)
    else:
        cord(m,tail,[v(-.427,.571),v(-.535,.453),v(-.558,.317),v(-.55,.29)],
             [.055,.036,.021,.001],paint,SCALES,9,pale)
        for s in SIDES:
            for i in range(7):
                x = -.413+.121*i
                for j in range(3):
                    a = v(x+.037*(j%2),.356+.133*j+.018*sin(i),s*(.169 if j==1 else .127))
                    stone(m,0,a,(.096,.103,.096),j+3*i)
            for i, (name, _, root) in enumerate(m.joints):
                if name.startswith(('Haunch','Foreleg','Hoof','Hock')) and s*root[2]>0:
                    big = root[1]>.3
                    stone(m,i,root+s*.053*Z,(.133,.135,.087) if big else (.089,.092,.058),i)
                    if big:
                        stone(m,i,root+s*.054*Z-.166*Y,(.109,.115,.076),i+2)
                    else:
                        foot=next(pt for name,parent,pt in m.joints if parent==i)
                        stone(m,i,.58*foot+.42*root+s*.037*Z,(.093,.079,.062),i+7)
    neck = m.bone('Bite',0,v(.246,.533))
    head = m.bone('Skull',neck,v(.348,.525))
    jaw = m.bone('Jaw',head,v(.476,.421))
    barrel(m,neck,pale,[(.186,.524,.203,.208),(.291,.542,.242,.222),
           (.398,.547,.184,.198),(.476,.535,.169,.164)],SCALES)
    barrel(m,head,paint,[(.315,.517,.163,.161),(.442,.523,.188,.19),
           (.525,.494,.166,.175),(.62,.464,.119,.146),
           (.694,.447,.113,.132),(.746,.424,.093,.112),(.776,.394,.071,.089),
           (.794,.363,.042,.056),(.801,.337,.017,.024)],SCALES)
    barrel(m,jaw,paint,[(.409,.424,.063,.109),(.511,.397,.071,.134),
           (.58,.383,.059,.129),(.666,.364,.047,.104),(.723,.345,.034,.091),
           (.759,.331,.017,.05)],SCALES)
    ear_pair(m,head,v(.423,.625),pale,'321a17' if hell else '8b7159')
    for s in SIDES:
        side = s*Z
        eye = v(.566,.511,.161*s)
        if hell:
            outward = unit(X+1.6*side)
            start = eye+v(-.022,.013,.012*s)
            end = eye+v(.034,-.012,-.014*s)
            muscle(m,head,start-.018*X,end+.014*X,.024,.021,INK,SCALES,outward,24)
            muscle(m,head,start+.016*outward,end+.016*outward,
                   .016,.012,'ff5c0b',LIGHT,outward,24)
            muscle(m,head,eye+.031*outward-.014*X,eye+.031*outward+.023*X,
                   .01,.01,'ffce57',LIGHT,outward,16)
        else:
            # A polished stone inset in the limestone, with no fleshy eyelids.
            out = unit(X+1.6*side)
            across = unit(1.6*X-side)
            muscle(m,head,eye-.018*out,eye+.018*out,.035,.02,'594832',SCALES,across,24)
            muscle(m,head,eye,eye+.022*out,.024,.012,'719357',LIGHT,across,24)
        cord(m,head,[eye+v(-.091,.081,.013*s),eye+v(-.028,.051,.021*s),
             eye+v(.067,.017,-.011*s)],[.021,.028,.007],pale,SCALES,18,paint)
        cord(m,head,[v(.554,.415,.143*s),v(.604,.389,.137*s),v(.681,.382,.113*s),
             v(.731,.361,.094*s),v(.774,.334,.054*s)],
             [.002,.006,.005,.006,.001],INK,SKIN,14)
        n = v(.746,.431,.11*s)
        across = unit(X-.52*side+.38*Y)
        muscle(m,head,n-.032*across,n+.026*across,.011,.016,
               '201615' if hell else '735438',SKIN,unit(.52*X+side))
        cord(m,head,[n+v(-.059,.027,.014*s),n+v(-.015,.026,.007*s),
             n+v(.024,.024,-.009*s),n+v(.026,-.008,-.009*s),
             n+v(-.004,-.027,.001*s)],[.002,.013,.011,.007,.001],
             pale,SCALES,15,paint)
        for i in range(4 if hell else 0):
            a = v(.594+.024*i,.53+.01*i,(.141-.012*i)*s)
            cord(m,head,[a,a+v(.012,-.048,.006*s),a+v(.046,-.093,-.012*s)],
                 [.002,.009,.001],paint,SCALES,10,pale)
        if not hell:
            for i in range(3):
                stone(m,head,v(.385+.04*i,.567-.083*i,.153*s),(.102,.088,.054),i)
            stone(m,head,v(.523,.579,.112*s),(.107,.064,.071),2)
            # One sloping cheek plane, leaving space for the mouth and nostril.
            cord(m,head,[v(.492,.466,.145*s),v(.572,.45,.138*s),
                 v(.647,.43,.127*s),v(.709,.407,.092*s)],
                 [(.047,.031),(.043,.027),(.035,.019),(.017,.01)],
                 'b69b76',SCALES,18,'d9c29f',guide=Y,steps=6)
            leaf(m,head,eye+v(-.102,.088,.007*s),eye+v(.072,-.004,-.012*s),
                 .04,side,'d8bb91','a57e54',SCALES,.3)
        else:
            for i in range(5):
                p = v(.525+.013*i,.481-.02*i,(.165-.009*i)*s)
                leaf(m,head,p,p+v(-.104,.065,.016*s),.024,side,
                     '574743','302630',SCALES,.16)
            for i in range(3):
                p=v(.454+.029*i,.641-.018*i,(.134+.004*i)*s)
                leaf(m,head,p,p+v(.048,-.068,.022*s),.029,side,
                     '695455','352629',SCALES,.23)
            for i in range(2):
                a = v(-.259-.079*i,.658-.054*i,.135*s)
                leaf(m,0,a,a+v(-.131,-.164,.109*s),.12,side+.27*Y,
                     '483738','bb8447',METAL,.58,True)
        shoulder(m,s,hell)
    # Horn root grows out of the bridge of the nose, well in front of the orbit.
    horn = [v(.69,.489),v(.748,.576),v(.787,.678),v(.792,.774),v(.756,.886)]
    radii = [.097,.079,.053,.029,.002]
    start = len(m.xyz)
    cord(m,head,horn,radii,'412d2c' if hell else 'b1966e',SCALES,
         78 if hell else 40,'6f3727' if hell else IVORY,steps=28 if hell else 12)
    stop = len(m.xyz)
    if hell:
        cord(m,head,[v(.568,.582),v(.586,.638),v(.588,.715)],
             [.053,.042,.001],paint,SCALES,15)
    else:
        # A sloping brow continues into the horn root without a staircase
        # of horizontal blocks across the skull.
        m.loft(head,'d3bda1',[(v(x,y),h,w) for x,y,h,w in (
               (.34,.591,.039,.096),(.396,.614,.083,.162),
               (.468,.608,.096,.159),(.538,.583,.081,.132),
               (.613,.549,.063,.109),(.675,.51,.041,.087))],
               14,SCALES,X,Y,smooth=3)
        for s in SIDES:
            path = [v(-.06,.727,.127*s),v(.033,.647,.246*s),
                    v(.064,.576,.263*s),v(.067,.431,.239*s),v(.018,.304,.16*s),
                    v(.003,.242)]
            cord(m,0,path,[(.032,.021)]*6,'503420',LEATHER,17,guide=X)
            hoop(m,0,path[2]+.025*s*Z,X,Y,.035,.008,trim)
            for a,b in zip(path,path[1:]):
                for t in (.2,.51,.82):
                    cabochon(m,0,a+t*(b-a)+.018*s*Z,s*Z,.007,'c28951')
        for i in range(4):
            stone(m,neck,v(.146+.064*i,.725-.014*i),(.085,.084,.144),i)
    carapace(m,hell,start,stop)
    return v(-.079,.768),.218


def build(town,role,sex):
    if role!='magic':
        raise ValueError(f'No exotic mount for {town} {role}')
    m = Skin(f'{town}-{role}-{sex}',1.35,True)
    if town in ('academy','dungeon'):
        seat,width = cat(m,town=='academy')
    elif town=='stronghold':
        seat,width = boar_mount(m,sex=='male')
    elif town in ('inferno','conflux'):
        seat,width = rhino_mount(m,town=='inferno')
    else:
        raise ValueError(town)
    # Align the lowest pad to the ground without moving the canonical root joint.
    shift = min(p[1] for p in m.xyz)*Y
    m.xyz = [p-shift for p in m.xyz]
    m.joints[1:] = [(name,parent,p-shift) for name,parent,p in m.joints[1:]]
    return m,seat-shift,width
