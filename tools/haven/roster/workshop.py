"""Academy workshop crews, combat sculpts on the travel skeletons."""
from math import cos, exp, sin, sqrt, tau

import numpy as np

from roster.sylvan_heads import sweep
from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LINEN, MAIL, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  WOOD, X, Y, Z, blend, colour, unit, v)

FLESH, LEATHER, PLATE = 10, 7, 13
OLIVE, OCHRE, SHADE = '91826b', 'beb291', '5c4737'
BLUE, IRON = '233b81', '585459'


def section(m, joint, c, rows, n, material, axis=Y, across=X, folds=0):
    """Turn a profile of (height, radius, colour) about a local axis."""
    m.loft(joint, rows[0][2], [(c+h*axis, r, r, col) for h,r,col in rows],
           n, material, axis, across, folds, smooth=2)


def loop(m, joint, path, r, colour, finish, ref=Y, n=5):
    first = len(m.xyz)
    for i, p in enumerate(path):
        axis = unit(path[(i+1)%len(path)]-path[i-1])
        u = unit(np.cross(ref, axis))
        w = np.cross(axis, u)
        for k in range(n):
            t = k*tau/n
            m.point(joint, p+r*(cos(t)*u+sin(t)*w), colour, finish)
    for i in range(len(path)):
        a, b = first+i*n, first+(i+1)%len(path)*n
        for k in range(n):
            j = (k+1)%n
            m.tris.extend([(a+k, a+j, b+k), (a+j, b+j, b+k)])


def fit_crew(m, goblin):
    """Fit the loaded pose to the portrait without rescaling the skeleton."""
    xyz = np.asarray(m.xyz)
    bones = np.asarray(m.bones)[:, 0]
    for j,(label,_,pivot) in enumerate(m.joints):
        region = bones == j
        if not region.any():
            continue
        p = xyz[region]
        channel = label.split('_')[0]
        if channel in ('Skull','Jaw','Plume'):
            # Maintain the low, forward set of the chin and reveal the nape.
            center = v(.203,.925 if m.name == 'gremlin-master' else .913) if goblin else v(.051,.984)
            p = center+(p-center)*([.90,.92,.89] if goblin else [.87,.95,.84])
            p += v(-.014,.011) if goblin else v(.007,.023)
        elif channel in ('Body','Spine','Mantle'):
            if goblin:
                # The loose belt and hem should follow the rib cage while
                # exposing the knees and the bent, sinewy hind legs.
                factor = np.interp(p[:,1],[.22,.49,.59,.78,.9],[.97,.91,.85,.98,1])
                p[:,2] *= factor
                p[:,0] += (p[:,0]+.022)*(factor-1)*np.clip((p[:,0]+.26)*7,0,1)
                p[:,1] += .035*np.clip((.68-p[:,1])*3,0,1)*np.clip((p[:,1]-.18)*8,0,1)
            else:
                p[:,2] *= np.interp(p[:,1],[.25,.48,.60,.77,.88,.97],[.87,.89,.92,.95,.89,.78])
                p[:,0] *= np.interp(p[:,1],[.3,.46,.59,.76,.9],[.93,.89,.88,.96,.96])
                p[:,1] += np.interp(p[:,1],[.16,.27,.48,.74,.85,.97],[0,.045,.043,0,-.013,-.024])
        elif channel in ('Thigh','Shin','Hoof'):
            scale = (.87 if goblin else .84) if channel == 'Hoof' else (.92 if goblin else .86)
            p[:,2] = pivot[2]*.94+(p[:,2]-pivot[2])*scale
            p[:,0] = pivot[0]+(p[:,0]-pivot[0])*scale
        elif channel in ('Fist','Support','UpperArm','Shield','Forearm','Elbow'):
            # Taper the bulk of rolled sleeves and vambraces around each
            # arm's rest axis. Keep the fist or gun at the existing socket.
            child = next((q for _,parent,q in m.joints if parent == j),None)
            if child is not None:
                axis = unit(child-pivot)
                radial = p-pivot-np.outer((p-pivot) @ axis,axis)
                p -= radial*(.075 if goblin else .135)
        xyz[region] = p
    m.xyz = list(xyz)


def face(m, head, spine, c, goblin):
    """Sculpt brow, orbit, nose, cheeks and nasolabial fold on one surface."""
    mid, low, high = (OLIVE, SHADE, OCHRE) if goblin else ('bd7655','7d3e2e','e6ac89')
    m.tube(spine, low, v(0,.808), c-.054*Y, .082,.068,20,FLESH,head)
    # Heights, fore-aft centre, depth and breadth in thousandths of a model unit.
    rows = np.array([(-68,64,80,68),(-57,57,99,81),(-47,43,105,92),
                     (-35,29,103,99),(-22,14,108,108),(-11,6,105,110),
                     (0,3,102,109),(10,1,107,111),(25,-3,120,115),
                     (43,-9,119,111),(69,-17,107,103),(90,-23,88,88),(111,-24,48,57)])
    if not goblin:
        rows[:6,1] -= [36,35,28,19,12,4]
        rows[:6,3] = [74,84,93,99,104,108]
    else:
        rows[8:,0] -= [1,5,12,16,24]
        rows[9:,1] -= [1,8,11,15]

    def relief(y,z):
        # Left and right cheeks share the same landmarks. A slight asymmetry in
        # the inset eyelid paint and crow's feet breaks up the reflected face.
        orbit = exp(-((y-1)/11)**2-((z-46)/24)**2)
        arch = exp(-((y-9-.13*z)/7)**2-((z-42)/35)**2)
        bag = exp(-((y+11-.05*z)/4.3)**2-((z-49)/22)**2)
        cheek = exp(-((y+28-.13*z)/11)**2-((z-70)/26)**2)
        nose = exp(-((y+36)/13)**2-(z/17)**2)
        bridge = exp(-((y+11)/23)**2-(z/13)**2)
        ala = exp(-((y+35)/7.6)**2-((z-19)/8.6)**2)
        nostril = exp(-((y+40)/3.1)**2-((z-15)/5.7)**2)
        fold = exp(-((z-27+(y+35)*.72)/3.5)**2-((y+46)/16)**2)
        snarl = exp(-((y+36-.18*z)/4)**2-((z-66)/18)**2)
        wrinkle = exp(-((z-8)/2.4)**2-((y-18)/13)**2)
        offset = (-11*orbit+13*arch+5*bag+14*cheek+30*bridge+(43 if goblin else 39)*nose+
                  27*ala-10*nostril-4*fold-3*snarl-2*wrinkle)
        tone = (.35*cheek+.18*arch+.21*nose-.68*orbit-.75*nostril-.39*fold-.21*wrinkle
                -.32*snarl-.23*bag)
        if not goblin:
            # Give the miner a broad, softly broken bridge. Blend the tip
            # and alae into the cheeks instead of sitting on their surface.
            apple = exp(-((y+23-.055*z)/21)**2-((z-61)/34)**2)
            ridge = exp(-((y+10)/30)**2-(z/18)**2)
            bulb = exp(-((y+34)/15)**2-(z/21)**2)
            wing = exp(-((y+37)/10)**2-((z-21)/12)**2)
            offset = (-7*orbit+7*arch+2*bag+9*apple+21*ridge+32*bulb+
                      15*wing-5*nostril-1.6*fold-.75*snarl-1.3*wrinkle)
            tone = (.18*apple+.11*arch+.09*bulb-.45*orbit-.83*nostril-
                    .23*fold-.16*wrinkle-.09*snarl-.14*bag)
        # Small furrows converge on the top of the nose and under the eye.
        for r in (0,1,2):
            furrow = exp(-((y-28-6*r+.088*z-1.6*cos(z*.14+r)) / 1.7)**2-(z/66)**2)
            offset -= 1.85*furrow
            tone -= .27*furrow
        return offset,tone

    def profile(y):
        j = max(0,min(len(rows)-2,rows[:,0].searchsorted(y)-1))
        a,b = rows[j:j+2].astype(float)
        t = (y-a[0])/(b[0]-a[0])
        left = rows[max(0,j-1)]
        right = rows[min(j+2,len(rows)-1)]
        u = (b-left)/(b[0]-left[0])
        w = (right-a)/(right[0]-a[0])
        full = a+t*t*(3-2*t)*(b-a)+t*(1-t)*(b[0]-a[0])*((1-t)*u-t*w)
        return full[1:]

    pigment = colour(mid)
    start = len(m.xyz)
    n = 160
    heights = np.r_[np.linspace(-68,27,73),np.linspace(30,rows[-1,0],20)]
    for j,y in enumerate(heights):
        x,d,w = profile(y)
        for i in range(n):
            t = i*tau/n
            z = -w*sin(t)
            dx,tone = relief(y,abs(z)) if cos(t)>0 else (0,-.09)
            # Pull the muzzle up near the ends of the smile.
            lift = (35 if goblin else 15)*sin(t)**2*max(0,(-y-32)/36)
            variation = .073*sin(11*t+y*.37)+.04*sin(73*t+.67*y)+.034*sin(44*t+.19*y)
            dx += (variation*4.1 if goblin else variation*.78)
            if not goblin and cos(t)<0:
                # A continuous occipital slope from helmet to nape.
                dx += cos(t)**2*(115+min(y+20,0)*.91-d+x)
            m.point(head,c+.001*v(x+d*cos(t)+dx,y+lift,z),pigment*max(.13,1+tone+variation),FLESH)
        if j:
            m.join(start+n*(j-1),n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])

    for s in SIDES:
        def point(x,y,z):
            return c+.001*v(x,y,s*z)

        def at(y,z,bias=0):
            x,d,w = profile(y)
            return point(x+d*sqrt(max(0,1-(z/w)**2))+relief(y,z)[0]+bias,y,z)

        normal = unit(X+.46*s*Z)
        # A tapered corneal exposure and inset iris behind two lid margins.
        # The corners terminate inside the orbital recess.
        upper,lower = [],[]
        first = len(m.xyz)
        for i in range(37):
            t = i/36
            z = 29+34*t
            midline = -3+5*t+s*.6
            width = (.2+sin(t*tau/2)**.78)*(3.1 if goblin else 3.8)
            for k in range(13):
                y = midline+width*(k/6-1)
                p = at(y,z,1.3+2.9*sin(t*tau/2)*sin(k*tau/24))
                distance = (z-44)**2+(y-.2)**2
                eye_paint = ('261b12' if distance<10 else ('b97826' if goblin else '435854')
                             if distance<39 else '281a17' if distance<51 else 'cfbda3')
                m.point(head,p,eye_paint,FLESH)
                if i and k:
                    a = first+(i-1)*13+k-1
                    tris = [(a,a+1,a+13),(a+1,a+14,a+13)]
                    m.tris.extend(tris if s>0 else [t[::-1] for t in tris])
            upper.append((at(midline+width,z,2.1),.0014,SHADOW))
            lower.append((at(midline-width,z,1.8),.0013,low))
        sweep(m,head,upper,6,FLESH,X)
        sweep(m,head,lower,6,FLESH,X)
        m.oval(head,IVORY,at(1,42,4.7),(.0009,.0009,.0009),6)
        for level in (-1,1):
            sweep(m,head,[(at(midline+level*(2+5*sin(t*tau/2)),29+t*34,.7),
                    .0004+.0019*sin(t*tau/2),mid if level<0 else low)
                    for t in np.linspace(0,1,15) for midline in [-3+5*t+s*.6]],7,FLESH,X)
        # Weathered skin, lateral orbital creases and individual rough brows.
        for j in range(4):
            path = [(at(1+(j-2.2)*i*.39,62+1.35*i,.10),.00055-.000029*i,low)
                    for i in range(15)]
            sweep(m,head,path,5,FLESH,X)
        for j in range(48):
            t = j/48
            z = 11+66*t
            y = 8+.12*z+2.6*cos(j*4)
            end_z = z+11+4*sin(j)
            points = [at(y,z),at(y+2,(z+end_z)*.5,2.8),at(y+4,end_z,1.2)]
            hair = ('695445','958679','534736') if goblin else ('6f381f','9a4921','562b22')
            sweep(m,head,[(p,r,hair[j%3]) for p,r in zip(points,(.0007,.00145,.00022))],5,FUR,X)
        # A turned nasal wing and open nostril seen in profile.
        if goblin:
            ala = point(157,-35,19)
            m.oval(head,mid,ala,(.014,.009,.012),14,FLESH)
            m.oval(head,'552b1c',ala+v(.003,-.006,.005*s),(.009,.004,.006),12,FLESH)
            # Exposed cheek whiskers follow the backward rake of the ear.
            for j in range(31):
                y = -24+j*.9
                z = 78+13*sin(1.34*j)
                p = at(y,z,-2)
                q = p+v(-.057,.011*sin(j),.018*s)
                sweep(m,head,[(p,.0018,SHADE),
                      (p*.47+q*.53+v(0,.005,s*.009),.0014,OLIVE),
                      (q,.0004,'756753')],6,FUR,Y)
            # Concave bat ear with rolled helix and forked cartilage.
            rim = [point(*q) for q in (
                (4,-35,96),(-16,-37,128),(-48,-29,153),(-85,-17,175),
                (-129,6,205),(-176,32,231),(-214,43,253),(-173,58,239),
                (-131,68,218),(-85,72,194),(-48,66,163),(-18,50,128),(19,29,100))]
            cup = point(-73,14,164)
            start = len(m.xyz)
            for k,(t,x,col) in enumerate(((.22,-.027,low),(.84,-.016,mid),(1,0,mid),
                                          (.94,.012,high),(.79,.014,'ae7560'),
                                          (.61,.005,'914735'),(.29,-.002,'613326'))):
                for q in rim:
                    m.point(head,cup+(q-cup)*t+x*normal,col,FLESH)
                if k:
                    a = start+(k-1)*len(rim)
                    m.join(a,len(rim))
            for i in range(1,len(rim)-1):
                m.tris.extend([(start,start+i+1,start+i),(a+13,a+13+i,a+14+i)])
            if s < 0:
                count = 14*len(rim)-4
                m.tris[-count:] = [t[::-1] for t in m.tris[-count:]]
            sweep(m,head,[(point(15,-19,105),.013,mid),(point(-19,0,141),.009,'b57058'),
                          (point(-73,19,183),.007,'d39074'),(point(-144,40,223),.001,low)],7,FLESH,X)
            for i in range(13):
                m.vane(head,point(-40,20-6*i,87),point(-186+13*cos(i*8),34-i*12,114+15*sin(i)),
                       .018,s*Z,'564739','98897a',FUR,.8)


def grin(m, head, jaw, c, master):
    m.loft(jaw,OLIVE,[(c+v(.104,-.116),.015,.022,SHADE),(c+v(.109,-.111),.031,.037),
                        (c+v(.102,-.098),.051,.055,OCHRE),(c+v(.093,-.082),.058,.083),
                        (c+v(.076,-.059),.056,.087,SHADE),(c+v(.054,-.032),.041,.084)],24,FLESH,smooth=3)
    for s in SIDES:
        def mouth(t):
            return c+v(.153-.086*t*t,-.073+.042*t**1.72,.091*s*t)

        # Wrinkles from the tip of the nose fan out to the cheekbones.
        for j in range(3):
            sweep(m,head,[(mouth(t)+v(.003-.0095*j,.011+j*.006+.004*sin(t*4),s*.004*j),
                    .0005+.0024*sin(t*3.1),('934a37','9c886f','74533b')[j])
                    for t in np.linspace(.27,1,16)],7,FLESH,X)

        for joint,h,r,col in ((jaw,0,.012,'271713'),(head,.012,.004,'94523a'),(jaw,-.011,.005,'a86950')):
            sweep(m,joint,[(mouth(i/8)+v(.003,h*(1-i*.064)),r*(1-i*.075),col)
                           for i in range(9)],7,FLESH,X)
        for i in range(10):
            for d in SIDES:
                t = (i+.53+d*.14)/10
                p = mouth(t)+(.012-.007*t)*X
                q = p+Y*d*(.012-.007*t)
                r = q-Y*d*(.012+.0017*cos(i*4)-.004*t)
                axis = unit(X+s*t*1.8*Z)
                sweep(m,head if d>0 else jaw,
                      [(q-.002*axis,.0056,'79442b'),(q*.78+r*.22,.005,'b37a48'),
                       (q*.32+r*.68+.002*axis,.0038,'dabb7c'),
                       (r+.001*axis,.0016,'f1dfb6')],9,CLOTH,X)

    if master:
        m.loft(head,BELT,[(c+.033*Y,.14,.132,BOOT),(c+.039*Y,.142,.134),
                         (c+.064*Y,.145,.139),(c+v(-.025,.073),.166,.149,BOOT),
                         (c+v(-.029,.093),.172,.153,'905539'),
                         (c+v(-.010,.123),.144,.128),(c+v(.039,.162),.102,.095),
                         (c+v(.069,.183),.064,.063),(c+v(.071,.190),.042,.039,BOOT)],32,7,folds=.038,smooth=3)
        m.loft(head,BOOT,[(c+v(.092,.04),.101,.114),(c+v(.095,.046),.114,.122,'9b6242'),
                          (c+v(.094,.052),.11,.121,BELT)],20,LEATHER)
        for s in SIDES:
            p = c+v(.026,.054,.134*s)
            m.tube(head,BRONZE,p,p+Z*s*.014,.018,n=12,finish=METAL)
            m.tube(head,GOLD,p+.013*Z*s,p+.018*Z*s,.010,n=8,finish=METAL)
        m.sun(head,c+v(.145,.124),X+.16*Y,.059,rays=5)
    else:
        # Swept grey forelock and sparse bristles at the receding temples.
        for j in range(6):
            for i in range(-24,25):
                f = i/24
                v1 = i*1.795+j*1.47
                path = []
                z = f*.096
                for k,(x,y) in enumerate(((.093,.036),(.074,.05),(.031,.076),
                                           (-.031,.092),(-.084,.097),(-.157,.101),(-.209,.09))):
                    off = k/6
                    p = c+v(x-.086*f*f*(1-off)-.013*j+.047*off*cos(v1),
                            y-.065*f*f+.004*j+.022*sin(v1+k*.7)*off,
                            z*(1+.37*off)+.007*cos(k*.89+v1))
                    path.append((p,.0002+(.0015+.0014*(j<4))*(1-off**5),
                                 ('50443c','928574','ab9d86','7f7268','57473b')[i%5]))
                # Interleave samples to soften the bent crest against sky.
                locks = []
                for k,entry in enumerate(path):
                    locks.append(entry)
                    if k+1 < len(path):
                        p,r,paint = entry
                        q,w,_ = path[k+1]
                        prev = path[max(0,k-1)][0]
                        following = path[min(k+2,len(path)-1)][0]
                        locks.append(((9*(p+q)-prev-following)/16,.5*(r+w),paint))
                sweep(m,head,locks,6,FUR,Z)


def scamp_leg(m, thigh, shin, foot, hip, knee, ankle, s):
    patella = blend(thigh,shin,.4)
    d = knee-hip
    m.loft(thigh,OLIVE,[(hip+t*d, w, r, col, bone) for t,w,r,col,bone in [
        (-.13,.052,.054,SHADE,0),(.02,.068,.071,SHADE,thigh),(.21,.068,.069,OLIVE,thigh),
        (.43,.057,.063,OCHRE,thigh),(.65,.052,.055,OLIVE,thigh),(.85,.044,.043,SHADE,thigh),
        (.98,.040,.045,OLIVE,patella),(1.06,.029,.03,SHADE,patella)]],16,FLESH,d,Z)
    m.oval(patella,OLIVE,knee+.023*X,(.028,.046,.032),14,FLESH)
    a = ankle-.018*Y
    m.loft(shin,OLIVE,[(a+t*(knee-a)-X*x,r,w,col,patella if t>.9 else shin)
                       for t,x,r,w,col in [(0,0,.033,.03,SHADE),(.14,.004,.031,.036,OLIVE),
                        (.27,.008,.028,.027,OCHRE),(.39,.016,.034,.031,OLIVE),
                        (.58,.023,.047,.042,OLIVE),(.71,.019,.045,.041,OCHRE),
                        (.86,.008,.037,.036,SHADE),(1,0,.043,.045,OLIVE),(1.13,0,.026,.023,OLIVE)]],
           16,FLESH)
    for i in SIDES:
        sweep(m,shin,[(a+.12*(knee-a)+.028*X,.004,SHADE),
                      (a+.28*(knee-a)+v(.018,0,.018*i),.006,OLIVE),
                      (a+.62*(knee-a)+v(.009,0,.029*i),.008,OCHRE),
                      (a+.89*(knee-a)+v(.023,0,.015*i),.003,OLIVE)],7,FLESH)
    m.loft(foot,OLIVE,[(ankle+v(x,y),d,r,col) for x,y,d,r,col in [
        (.043,-.063,.093,.047,SHADE),(.041,-.057,.106,.056,'81614d'),
        (.041,-.046,.107,.064,OLIVE),(.047,-.033,.099,.063,OLIVE),
        (.037,-.018,.083,.045,OCHRE),(.009,-.007,.054,.039,OLIVE),
        (0,.011,.036,.034,OLIVE),(0,.018,.024,.024,SHADE)]],24,FLESH,smooth=3)
    for j in range(5):
        d = (j-2)*s
        p = ankle+v(.089,-.035,d*.025)
        q = p+v(.057-.004*j,.004,d*.008)
        r = q+v(.02,-.015,d*.002)
        size = 1-.073*j
        sweep(m,foot,[(p-.029*X,.015*size,SHADE),(p,.021*size,OLIVE),
                      (.5*(p+q),.018*size,OLIVE),(q,.020*size,OCHRE),
                      (r,.015*size,OLIVE),(r+.008*X,.011*size,SHADE)],10,FLESH)
        sweep(m,foot,[(q+.007*Y,.010*size,'715340'),(r+.012*Y,.012*size,'dfc8a4'),
                      (r+v(.019,.003),.008*size,LINEN),(r+v(.028,-.009),.001,IVORY)],9,CLOTH)
        sweep(m,foot,[(ankle+v(.024,.009,d*.007),.002,SHADE),
                      (p+v(-.024,.016),.004,OLIVE),(p+.019*Y,.002,OCHRE)],7,FLESH)


def irons(m, ankle, shin):
    axis = unit(Y+.49*X)
    section(m,shin,ankle,[(.022,.052,DARK),(.025,.061,'877464'),(.031,.062,IRON),
                          (.035,.059,'493a34'),(.103,.061,IRON),(.106,.063,'928378'),
                          (.113,.063,IRON),(.116,.055,DARK)],28,METAL,axis,Z)
    for i in range(10):
        t = i*tau/10
        normal = Z*cos(t)+np.cross(axis,Z)*sin(t)
        p = ankle+.069*axis+.059*normal
        m.tube(shin,'8e7765',p,p+.006*normal,.009,.007,8,METAL)
    ball = ankle+v(-.313,.056,.031)
    section(m,0,ball,[(.121*sin(h),.121*cos(h),'72665d' if h>0 else '50433c')
                      for h in np.linspace(-1.54,1.54,20)],32,METAL)
    section(m,0,ball,[(.109,.035,IRON),(.12,.038,'483832'),(.131,.029,'807063')],16,METAL,X,Y)
    for i in range(5):
        t = i*.25
        p = ankle+v(-.034-.042*i,.059-.142*t+.112*t*t,.022)
        u,w = (Y,Z) if i%2 else (Z,Y)
        loop(m,blend(shin,0,t),[p+.034*X*cos(a)+.022*u*sin(a)
                                for a in np.arange(20)*tau/20],.008,IRON,METAL,w,8)


def smock(m, spine, hem, master):
    coat,trim,shade = (BLUE,'d0a04b','112040') if master else ('806248','b59a79','513927')
    m.loft(spine,coat,[(v(-.053,.397),.115,.134,coat,0),
                       (v(-.035,.492),.126,.138,shade,blend(0,spine,.45)),
                       (v(-.028,.535),.119,.133),(v(-.017,.568),.125,.14,trim if not master else coat),
                       (v(-.006,.595),.121,.132,shade),(v(.017,.652),.133,.138),
                       (v(.026,.701),.132,.142),(v(.036,.747),.139,.152),
                       (v(.041,.791),.133,.157),(v(.062,.856),.092,.104)],40,folds=.062)
    m.vane(spine,v(-.055,.827),v(-.141,.559),.054,-X,coat,BLUE,TEAM,.48)
    # Radial panels. Outward folds deepen below the belt. The lining returns
    # inside the ragged hem, so no triangle crosses the open space at the legs.
    n = 96
    start = len(m.xyz)
    for k,(h,r,col) in enumerate(((.15,-.019,shade),(0,-.013,shade),(0,0,trim),
                                  (.035,.002,trim),(.048,.002,coat),(.23,0,coat),
                                  (.5,0,coat),(.75,.002,coat),(.95,0,shade),(1.,0,shade))):
        for i in range(n):
            t = i*tau/n
            base = .25+.056*cos(t)+.031*sin(5*t)
            if master:
                base += .071*abs(sin(t))-.019*cos(2*t)
            else:
                base += .035*cos(7*t)+.024*sin(17*t)+.034*(i%2)
            ridge = .013*sin(12*t+.58*h)+.007*cos(19*t)
            radius = .209-.077*h+ridge*(1-.59*h)+r
            p = v(-.058+.034*h+radius*cos(t),base*(1-h)+.522*h,-(radius+.011)*sin(t))
            m.point(blend(hem,0,h*h),p,shade if ridge<-.014 and k>=4 else col,CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    if master:
        m.sun(hem,v(.146,.378),X+.16*Y,.068,rays=5)
        for s in SIDES:
            sweep(m,hem,[(v(.092,.497,.069*s),.007,BRONZE),
                         (v(.099,.408,.089*s),.009,GOLD),
                         (v(.111,.337,.102*s),.008,BRONZE),
                         (v(.121,.296,.113*s),.006,GOLD)],8,METAL)
        m.loft(0,BELT,[(v(-.03,h),r,r+.011,col) for h,r,col in [
            (.467,.141,BOOT),(.471,.145,BELT),(.479,.144,'926345'),
            (.486,.142,BOOT),(.523,.142,BELT),(.53,.139,'9d6441')]],32,7)
        buckle(m,0,v(.119,.498,.038),X,Z,.04,.034)
    else:
        for i in range(37):
            t = (i+.3)*tau/37
            normal = v(cos(t),0,sin(t))
            root = v(-.036,.47)+.129*normal
            tip = v(-.056,.217+.068*cos(t)+.037*sin(4*t)+.029*cos(i*4))+.218*normal
            m.vane(hem,root,tip,.024,normal,'61432f','a98c65',bend=.63)
            for k in range(3):
                m.vane(hem,.25*root+.75*tip,tip+v(.005*k,-.007*k,.003*k),
                       .0025,normal,'96784e','c8af89',bend=.9)
        for s in SIDES:
            m.vane(spine,v(.139,.824,.083*s),v(.119,.586,-.057*s),.031,X,trim,'4c3824',CLOTH,.61)
            for i in range(9):
                m.vane(spine,v(-.038,.78-i*.012,.123*s),v(-.186+.016*sin(i),.51-i*.022,.112*s),
                       .018,-X,coat,trim,FUR,.54)
        for j in range(3):
            loop(m,0,[v(-.032+.143*cos(t),.478+.019*j+.008*sin(3*t+j*.2),.154*sin(t))
                      for t in np.arange(48)*tau/48],.012,'a88353',CLOTH,n=8)
        m.tube(0,'c8a572',v(.056,.474,.106),v(.071,.519,.097),.023,.019,12,7)
        for s in SIDES:
            p = v(.097,.365+s*.04,.158+s*.041)
            sweep(m,hem,[(v(.069,.487,.111),.012,'cfac77'),(v(.09,.434,.134+s*.013),.011,'b0895c'),
                         (p,.010,'c69f6b')],8,CLOTH)
            for i in range(5):
                m.vane(hem,p+.016*Y,p+v(.005*cos(i),-.044+i*.004,.009*sin(i)),
                       .004,X,LINEN,'785336',FUR,.7)


def buckle(m, joint, p, normal, side, w, h):
    loop(m,joint,[p+x*w*side+y*h*Y for x,y in (
        (-1,.78),(-.78,1),(.78,1),(1,.78),(1,-.78),(.78,-1),(-.78,-1),(-1,-.78))],
        .006,BRONZE,METAL,normal,8)
    m.tube(joint,GOLD,p-w*side,p+.25*w*side,.004,n=8,finish=METAL)


def gun(m, spine, stock, chamber, axis, up):
    # Bandolier, cartridge loops and powder horn.
    m.loft(spine,BELT,[(v(.11,.817,.139),.049,.015,BOOT),(v(.16,.76,.081),.049,.019),
                        (v(.169,.711,.024),.049,.019),(v(.128,.636,-.052),.049,.018),
                        (v(.065,.542,-.122),.047,.015,BOOT)],14,LEATHER,-Y-Z,Y-Z)
    for i in range(5):
        p = v(.182-.003*(i-1)**2,.778-.037*i,.112-.037*i)
        section(m,spine,p,[(-.037,.018,BRONZE),(-.032,.021,GOLD),(-.017,.019,'bf8e59'),
                            (-.014,.022,BOOT),(.013,.023,BELT),(.016,.018,GOLD),
                            (.029,.018,BRONZE),(.041,.013,'d7b87f')],12,METAL,unit(Y-Z))
    sweep(m,0,[(v(-.2,.493,.148),.043,BRONZE),(v(-.217,.462,.153),.053,BOOT),
               (v(-.211,.426,.171),.055,LINEN),(v(-.185,.395,.185),.05,'b68b53'),
               (v(-.137,.376,.194),.041,IVORY),(v(-.076,.371,.188),.029,LINEN),
               (v(-.019,.389,.178),.019,'936637'),(v(.024,.41,.162),.009,GOLD)],16,CLOTH)
    m.loft(stock,WOOD,[(v(x,y,z),d,r,col) for x,y,z,d,r,col in [
        (-.117,.425,.145,.054,.041,BOOT),(-.102,.428,.14,.065,.044,BELT),
        (-.067,.438,.133,.066,.044,WOOD),(.043,.48,.116,.048,.038,BELT),
        (.101,.503,.106,.038,.033,'96552a'),(.148,.52,.094,.035,.033,BOOT),
        (.215,.55,.033,.044,.043,WOOD),(.265,.556,0,.058,.044,BELT)]],16,6,X,Y)
    # Recessed mouth with thick rolled rim and a soot-black throat.
    section(m,stock,chamber,[
        (-.058,.044,DARK),(-.046,.055,BRONZE),(-.029,.064,GOLD),(-.01,.066,BRONZE),
        (.027,.066,'ba7a31'),(.054,.065,BRONZE),(.069,.061,GOLD),(.078,.056,IRON),
        (.11,.051,'9c7140'),(.19,.049,'af8047'),(.23,.05,'916138'),(.246,.055,BRONZE),
        (.283,.063,'ae793d'),(.324,.076,'c59244'),(.359,.095,'b97e30'),(.375,.108,BRONZE),
        (.382,.116,GOLD),(.391,.119,GOLD),(.398,.116,EDGE),(.4,.108,BRONZE),
        (.392,.102,'684522'),(.36,.085,'56361c'),(.315,.062,'301e16'),(.28,.044,'14100c'),
        (.109,.035,'110e0d')],36,METAL,axis,up)
    for x,r,col in ((-.019,.066,GOLD),(.074,.065,'a14e23'),(.229,.056,'a74e24'),(.274,.063,GOLD)):
        section(m,stock,chamber+x*axis,[(-.014,r-.003,BRONZE),(-.012,r+.004,GOLD),
                (-.009,r+.005,col),(.009,r+.005,col),(.012,r+.004,GOLD),
                (.014,r-.002,BRONZE)],24,METAL,axis,up)
        for t in np.arange(10)*tau/10:
            normal = up*cos(t)+Z*sin(t)
            p = chamber+x*axis+normal*(r+.004)
            m.tube(stock,GOLD,p,p+.005*normal,.006,.004,7,METAL)
    for s in SIDES:
        p = chamber+.064*Z*s
        m.tube(stock,BRONZE,p,p+.011*s*Z,.028,.029,16,METAL)
        m.sun(stock,p+.012*s*Z,s*Z,.027,rays=5)
    loop(m,stock,[v(.205,.492,.048)+.049*cos(t)*X+.034*sin(t)*Y
                  for t in np.arange(20)*tau/20],.006,BRONZE,METAL,Z)
    sweep(m,stock,[(v(.224,.527,.051),.007,DARK),(v(.219,.491,.049),.006,IRON),
                   (v(.195,.482,.049),.002,STEEL)],7,METAL)


def fingers(m, grip, hand, axis, normal, goblin, radius, s):
    """Four knuckles fold around the actual section of haft, wrist or barrel."""
    across = s*unit(np.cross(axis,normal))
    normal = s*np.cross(across,axis)
    mid,high,shade = (OLIVE,OCHRE,SHADE) if goblin else ('bd754e','edaa7a','934c31')
    size = .013 if goblin else .0195
    scale = radius+size*.7
    m.loft(grip,mid,[(hand+axis*y*size+normal*scale, r*size,d*size,col)
                     for y,r,d,col in ((-3.6,.5,.5,shade),(-3,1.3,1.8,mid),
                          (-1.6,1.63,2.4,mid),(.3,1.8,2.4,high),
                          (2.6,1.38,1.9,mid),(3.3,.7,1.,shade))],18,FLESH,axis,normal,smooth=3)
    for i in range(4):
        base = hand+(i-1.5)*1.78*size*axis
        path = []
        for j,(t,r,col) in enumerate(((-.48,.9,mid),(.14,1.06,high),(.5,.91,mid),
                                     (.94,.93,high),(1.21,.82,shade),(1.58,.85,mid),
                                     (1.94,.76,high),(2.21,.74,shade),(2.59,.66,mid),
                                     (2.79,.39,mid))):
            a = t+.077*sin(i*3)
            p = base+scale*(normal*cos(a)+across*sin(a))-.002*j/4*axis
            path.append((p,size*r,col))
        sweep(m,grip,path,10,FLESH,axis)
        p = path[-2][0]+across*size*.33-normal*size*.47
        m.oval(grip,'bea481' if goblin else 'db9877',p,(.005,.006,.0035),8,FLESH)
        for t in (1,4,7):
            p = path[t][0]
            m.oval(grip,mid,p,(size*.85,size*.9,size*.87),8,FLESH)
    sweep(m,grip,[(hand+normal*scale-across*size,1.5*size,mid),
                  (hand+axis*size*2.7+normal*scale-across*size,1.4*size,mid),
                  (hand+axis*size*3.7-across*scale,1.2*size,high),
                  (hand+axis*size*2.7-across*scale*.9-normal*scale*.61,1.1*size,mid),
                  (hand+axis*size*1.1-across*scale*.47-normal*scale,.91*size,high),
                  (hand+axis*size*.7-normal*scale,.43*size,shade)],12,FLESH,normal)


def scamp_arm(m, upper, fore, grip, a, elbow, h, s, master):
    d = elbow-a
    joint = blend(upper,fore,.45)
    m.loft(upper,OLIVE,[(a+d*t,r,w,col,upper if t<.9 else joint)
                        for t,r,w,col in ((-.09,.048,.045,SHADE),(.1,.057,.058,OLIVE),
                            (.23,.057,.061,OLIVE),(.38,.049,.051,SHADE),
                            (.52,.049,.046,OCHRE),(.68,.044,.043,OLIVE),
                            (.86,.036,.034,SHADE),(1,.036,.037,OLIVE),(1.1,.022,.023,OLIVE))],
           16,FLESH,d,Z)
    # Tendon into the elbow, lateral triceps head and the flexor bulge.
    axis = unit(d)
    radius = unit(np.cross(axis,np.cross(X,axis)))
    for i,(theta,paint) in enumerate(((.3,OLIVE),(1.6,OCHRE),(2.6,OLIVE))):
        normal = radius*cos(theta)+s*np.cross(axis,radius)*sin(theta)
        sweep(m,upper,[(a+d*t+normal*r,w,paint) for t,r,w in (
              (.13,.032,.006),(.28,.044,.014),(.42,.042,.013),(.56,.041,.013),
              (.67,.039,.009),(.79,.034,.006),(.93,.031,.003))],9,FLESH,normal)
    coat = BLUE if master else '806047'
    trim = 'bf8b46' if master else 'bea180'
    start = len(m.xyz)
    m.loft(upper,coat,[(a+d*t,r,r+.005,col) for t,r,col in (
        (-.31,.028,coat),(-.23,.058,coat),(-.09,.069,coat),(.09,.068,coat),
        (.13,.069,trim),(.17,.069,trim),(.183,.057,'473022'))],32,CLOTH,d,Z,folds=.045)
    for j in range(32*3,32*7):
        m.xyz[start+j] += d*(.029*sin(j*tau/8) if master else .079*cos(j*tau/8)-.051)
    if master:
        m.loft(upper,LINEN,[(a+d*t,r,r,col) for t,r,col in (
            (.066,.058,'7f5a3d'),(.21,.071,'c3a781'),(.33,.061,'866343'),(.42,.075,LINEN),
            (.48,.077,'806750'),(.52,.072,'b39a79'),(.57,.059,'7a5a45'))],
            18,CLOTH,d,Z,folds=.085)
    else:
        for i in range(16):
            p = m.xyz[start+5*32+i*2]
            m.vane(upper,p-.08*d,p+d*(.074+.059*cos(i*4)),.005,p-a,trim,'7b5947',CLOTH,.65)
    d = h-elbow
    m.loft(fore,OLIVE,[(elbow+d*t,r,w,col,joint if t<.1 else grip if t>.95 else fore)
                      for t,r,w,col in ((-.08,.018,.022,SHADE),(0,.035,.034,OLIVE),
                        (.13,.042,.041,OCHRE),(.25,.041,.039,OLIVE),
                        (.41,.035,.034,OLIVE),(.61,.028,.027,OCHRE),
                        (.78,.025,.024,SHADE),(.85,.026,.027,OLIVE),
                        (1.,.026,.028,OLIVE))],18,FLESH,d,Z)
    normal = s*unit(np.cross(d,np.cross(Z,d)))
    across = unit(np.cross(d,normal))
    for j in (-1,0,1):
        sweep(m,fore,[(elbow+d*t+normal*r+across*.011*j,w,col) for t,r,w,col in (
            (.12,.035,.003,SHADE),(.28,.036,.007,OCHRE),(.59,.024,.004,OLIVE),
            (.79,.021,.003,OCHRE),(.95,.021,.001,SHADE))],7,FLESH,normal)
    if master:
        if s<0:
            axis = v(cos(.31),-sin(.31))
            up = np.cross(Z,axis)
            fingers(m,grip,h+.048*up+.022*Z,axis,-up,True,.052,1)
        else:
            fingers(m,grip,h,unit(v(.87,.41,-.26)),Z,True,.035,1)
        return
    m.loft(grip,OLIVE,[(h+Y*y,r,w,col) for y,r,w,col in (
        (-.048,.038,.019,SHADE),(-.033,.052,.026,OLIVE),
        (-.017,.049,.031,OCHRE),(.006,.037,.028,OLIVE),(.033,.023,.022,SHADE))],20,FLESH,smooth=3)
    for i in range(4):
        u = i-1.5
        p = h+v(.023*u,-.027,.007*s)
        q = p+v(.018*u,-.045-.014*cos(u),-.006*s)
        r = q+v(.006*u-.011,-.026,-.021*s)
        tip = r+v(-.007,-.009,-.022*s)
        sweep(m,grip,[(p+.013*Y,.012,OLIVE),(p,.016,OCHRE),
                      (.5*(p+q),.012,OLIVE),(q,.014,OCHRE),
                      (.73*q+.27*r,.011,SHADE),(r,.011,OLIVE),
                      (tip,.009,'b99272')],12,FLESH,X)
        sweep(m,grip,[(r-.006*Y,.008,SHADE),(tip-.004*Y,.008,'ba9776'),
                      (tip+v(-.007,.003,-.02*s),.001,IVORY)],8,CLOTH,X)
        sweep(m,grip,[(h+v(.006*u,.019,.02*s),.002,SHADE),
                      (p+v(0,.01,.018*s),.005,OCHRE),(q+Z*.009*s,.002,OLIVE)],7,FLESH)
    p = h+v(.074,-.048,-.047*s)
    sweep(m,grip,[(h+v(.021,-.006),.022,OLIVE),(h+v(.047,-.019,-.017*s),.021,OCHRE),
                  (h+v(.07,-.025,-.03*s),.016,OLIVE),(p,.012,SHADE),
                  (p+v(-.011,-.012,-.009*s),.009,OCHRE)],10,FLESH,X)
    m.spike(grip,LINEN,p,p+v(-.027,-.023,-.01*s),.009,CLOTH,8)


def ironbeard(m, head, beard, c, guard):
    m.loft(beard,'854322',[(c+v(x,y),d,r,col) for x,y,d,r,col in (
        (.177,-.349,.011,.021,'552412'),(.176,-.32,.031,.035,'984017'),
        (.15,-.269,.051,.056,'8f3911'),(.151,-.218,.059,.077,'aa4515'),
        (.137,-.152,.073,.092,'a34116'),(.109,-.112,.069,.104,'c35c1f'),
        (.079,-.087,.072,.113,'a74616'),(.054,-.043,.061,.101,'6d3217'))],
        40,FUR,folds=.12)
    # Twisted locks tumble forward over the chest. Each braid has three
    # crossing strands pinched at a chased metal clasp.
    # Fine, uneven filaments fall over the structural locks. The channels
    # beneath them stay darker at the centre where the beard parts.
    pigments = ('78381e','9a4926','542b19','ae5e31','b56434','823c1b')
    for i in range(-85,86):
        f = i/85
        strand = []
        phase = i*1.46
        for j,(x,y,r) in enumerate(((.121,-.073,.099),(.163,-.093,.109),
                        (.186,-.126,.097),(.208,-.143,.082),(.214,-.169,.087),
                        (.223,-.189,.081),(.217,-.216,.079),(.208,-.242,.062),
                        (.209,-.26,.051),(.214,-.283,.042),(.201,-.32,.031),(.192,-.36,.02))):
            a = j/11
            p = c+v(x-.043*f*f+.005*sin(phase+j*1.45)+.007*cos(6*f+j*.8),
                    y+.028*f*f+.017*a*sin(phase*3.85),
                    f*r+.006*cos(phase*.37+j*1.5))
            strand.append((p,.0002+.0029*(1-a**6),pigments[i%6]))
        sweep(m,beard,strand,5,FUR,Z)
    for i in range(-19,20):
        f = i/19
        t = i*2.4
        sweep(m,beard,[(c+v(x-.037*f*f+.006*sin(t+j*2),y+.031*f*f,
                             f*r+.008*cos(t+j*2)),w,col)
                      for j,(x,y,r,w,col) in enumerate((
                          (.137,-.072,.106,.007,'793014'),(.161,-.104,.108,.011,'bb561b'),
                          (.197,-.148,.091,.012,'df7228'),(.212,-.197,.076,.011,'953913'),
                          (.203,-.246,.056,.010,'bd4c14'),(.208,-.282,.041,.008,'913811'),
                          (.196,-.319,.031,.006,'b5571d'),
                          (.189,-.36+.023*sin(3*t),.021,.001,'572310')))],8,FUR)
    for s in SIDES:
        # Moustache grows out of the lip and curls around the cheek to
        # join the sideburn, with copper and ash-grey strands interleaved.
        for i in range(72):
            t = i/71
            phase = i*2.7
            path = []
            for j,(x,y,z) in enumerate(((.126,-.068,.001),(.15,-.073,.017),
                         (.165,-.074,.039),(.175,-.083,.062),(.175,-.096,.081),
                         (.168,-.112,.105),(.155,-.139,.119),(.138,-.145,.122))):
                p = c+v(x+.004*sin(j+phase),y+.025*t+.007*cos(phase+j*.5),
                        s*(z+.004*cos(j*1.6+phase)))
                path.append((p,.0003+.003*(1-(j/7)**4),pigments[i%6]))
            sweep(m,beard,path,6,FUR,Y)
        for i in range(58):
            t = i/57
            path = []
            for j,(x,y,z) in enumerate(((-.025,.012,.104),(-.003,-.014,.111),
                         (.013,-.039,.109),(.04,-.065,.117),(.073,-.089,.125),
                         (.122,-.123,.115),(.156,-.167,.098))):
                p = c+v(x+.073*t+.009*cos(j+i*2.53),y-.048*t+.012*sin(i*1.5+j*.87),
                        s*(z+.005*cos(j*1.56+i)-.012*t*t))
                path.append((p,.0001+.0041*(1-(j/6)**4),pigments[i%6]))
            sweep(m,beard,path,6,FUR,Z)
        for i in range(12):
            t = i/11
            sweep(m,beard,[(c+v(x,y+.022*t,z*s),w,col) for x,y,z,w,col in (
                (.138,-.069,.003,.006,'8d3213'),(.165,-.077,.026,.009,'d56d23'),
                (.164,-.089,.055,.009,'c4601d'),(.165,-.106,.084,.007,'994317'),
                (.161+.017*t,-.121-.018*t,.115,.002,'663219'))],8,FUR,X)
        # Rounded ear on the same joint as its helmet.
        ear = c+v(-.015,-.014,.107*s)
        m.oval(head,'b26b4c',ear,(.016,.031,.013),14,FLESH)
        m.oval(head,'6a382a',ear+v(0,0,.009*s),(.009,.017,.005),10,FLESH)
        loop(m,head,[ear+v((.012+.004*sin(t))*cos(t)-.005*sin(t),
                        .025*sin(t),.008*s) for t in np.arange(24)*tau/24],
                        .0037,'ce8460',FLESH,Z,7)
        sweep(m,head,[(ear+v(x,y,s*.012),r,'b86c4d') for x,y,r in (
              (.002,-.018,.002),(-.003,-.009,.004),(-.005,.005,.0035),
              (-.011,.012,.002),(-.012,.016,.001))],7,FLESH,Z)
        m.oval(head,'ca7753',ear+v(.009,-.004,.012*s),(.005,.007,.004),8,FLESH)
        for i in range(34):
            t = i/33
            path = []
            for j,(x,y,z) in enumerate(((.042,-.018,.104),(.068,-.041,.103),
                                        (.081,-.059,.109),(.102,-.078,.114),
                                        (.122,-.106,.108),(.132,-.13,.098))):
                p = c+v(x+.028*t+.005*sin(1.6*i+j),y-.028*t+.004*sin(i*1.67+j),
                        s*(z+.004*cos(j*2.7+i)-.036*t))
                path.append((p,.0002+.0039*(1-(j/5)**3),pigments[i%6]))
            sweep(m,beard,path,6,FUR,Y)
        for i in range(3):
            path = []
            for j in range(25):
                f = j/24
                t = i*tau/3+f*tau*2.1
                r = .022-.011*f
                p = c+v(.123+.094*sin(f*1.87)+r*cos(2*t),-.096-.196*f,
                        (.095-.016*f+r*sin(t))*s)
                path.append((p,.022-.012*f,('843515','af481b','cc5b1d')[i]))
            sweep(m,beard,path,10,FUR)
        p = c+v(.215,-.251,.084*s)
        section(m,beard,p,[(-.021,.023,BRONZE),(-.018,.034,GOLD),(-.014,.033,BRONZE),
                           (.012,.035,GOLD if guard else IRON),(.016,.038,GOLD),
                           (.02,.034,BRONZE)],18,METAL)
        for i in range(9):
            m.vane(beard,p-.015*Y,c+v(.241+.009*sin(i),-.304-.017*cos(i),(.071+.006*i)*s),
                   .012,X,'a84316','702a10',FUR,1.1)
    trim = GOLD if guard else '897769'
    steel = 'a4acb5' if guard else '657282'
    c = c+.006*Y
    section(m,head,c,[(.018,.121,DARK),(.022,.137,trim),(.026,.139,trim),
                      (.03,.134,BRONZE if guard else IRON),(.046,.134,trim),
                      (.05,.137,trim),(.055,.132,DARK),(.061,.128,steel),
                      (.08,.121,steel),(.102,.112,steel),(.12,.096,steel),
                      (.137,.073,steel),(.148,.042,steel),(.154,.012,steel)],40,PLATE)
    for i in range(28):
        t = i*tau/28
        normal = X*cos(t)+Z*sin(t)
        p = c+.135*normal+.038*Y
        if guard:
            m.vane(head,p-.01*Y-.008*np.cross(Y,normal),p+.01*Y+.008*np.cross(Y,normal),
                   .007,normal,BRONZE,EDGE,METAL,.65)
        else:
            m.tube(head,IRON,p,p+.005*normal,.007,.005,8,METAL)
    for i in range(-1,2):
        sweep(m,head,[(c+v(.13*cos(t),.042+.112*sin(t),i*.011),.008,trim if i else steel)
                      for t in np.linspace(0,tau/2,24)],8,METAL)
    if guard:
        # Dished nasal. Sink the rear edge into the leather lining and
        # follow the bridge all the way to the lower rolled lip.
        m.loft(head,trim,[(c+v(x,y),d,r,col) for x,y,d,r,col in (
            (.143,-.028,.005,.009,BRONZE),(.141,-.026,.010,.014,GOLD),
            (.136,-.021,.013,.013,GOLD),(.130,-.013,.013,.012,GOLD),
            (.124,-.004,.012,.011,GOLD),(.123,.007,.012,.011,GOLD),
            (.125,.018,.012,.013,GOLD),(.130,.029,.012,.017,BRONZE),
            (.131,.048,.011,.023,EDGE),(.126,.066,.007,.014,GOLD))],
            16,METAL,smooth=3)
        m.tube(head,BRONZE,c+v(.138,.030),c+v(.147,.030),.006,.005,14,METAL)


def boot(m, thigh, shin, foot, hip, knee, ankle, s, guard):
    m.loft(thigh,'654b3e',[(knee+t*(hip-knee),r,r,col) for t,r,col in (
        (-.25,.069,BOOT),(-.04,.094,BELT),(.07,.091,'584037'),
        (.21,.101,'6d5443'),(.38,.113,'493228'),(.46,.101,'392420'),
        (.72,.113,'69513f'),(1.05,.112,'45372f'))],24,LEATHER,folds=.045,smooth=2)
    m.loft(foot,BOOT,[(ankle+v(x,y),d,r,col) for x,y,d,r,col in (
        (.061,-.071,.153,.096,'261a15'),(.062,-.064,.156,.098,'422a1b'),
        (.061,-.054,.155,.099,'815639'),(.061,-.049,.152,.096,'341d15'),
        (.063,-.042,.149,.095,'875739'),(.064,-.021,.147,.097,'613c2c'),
        (.058,-.003,.136,.096,'6d503d'),(.034,.009,.114,.091,'634637'),
        (-.002,.021,.081,.086,'523520'))],32,LEATHER,smooth=2)
    d = unit(knee-ankle)
    section(m,shin,ankle,[(-.032,.073,BELT),(-.016,.082,BOOT),
                          (.029,.083,'6b4a32'),(.041,.087,'775137'),(.055,.078,BOOT),
                          (.067,.087,BELT),(.082,.083,BOOT),(.109,.095,'76553d'),
                          (.143,.096,'805f44'),(.171,.086,BOOT)],20,LEATHER,d,Z,.03)
    if guard:
        for i in range(3):
            p = ankle+v(.065+i*.048,.018-.012*i)
            w = .096-.004*i
            m.loft(foot,STEEL,[(p+v(-.015,.026),.043,w*.71,STEEL),
                               (p+v(.018,.014),.049,w*.95,'b9c9d8'),
                               (p+v(.023,-.014),.046,w,STEEL),
                               (p+v(.022,-.025),.046,w,GOLD),
                               (p+v(.02,-.029),.043,w,DARK)],20,PLATE,-Y,X,smooth=2)
        section(m,shin,ankle,[(.003,.091,DARK),(.009,.096,GOLD),(.018,.097,GOLD),
                              (.025,.093,DARK),(.033,.092,STEEL),(.094,.099,'b5c3d6'),
                              (.123,.109,STEEL),(.127,.112,GOLD),(.134,.112,BRONZE),
                              (.141,.097,IRON)],24,PLATE,d,Z)
        section(m,shin,knee+v(.063,-.017),[(-.052,.074,DARK),(-.024,.093,STEEL),
                      (.002,.093,GOLD),(.007,.088,GOLD),(.013,.083,IRON),
                      (.032,.068,STEEL),(.054,.039,STEEL),(.067,.009,PALE)],12,PLATE,X,Y)
    else:
        section(m,shin,ankle,[(.097,.101,'493728'),(.106,.109,'766353'),
                              (.123,.11,'9a826b'),(.144,.104,'726356'),
                              (.148,.093,'514031')],28,FUR,d,Z,.054)
        for i in range(36):
            t = i*tau/36
            n = Z*cos(t)+np.cross(d,Z)*sin(t)
            p = ankle+.13*d+.103*n
            m.vane(shin,p+.022*d,p-.042*d+n*(.016+.011*sin(i)),.013,n,
                   '786250','b7a089',FUR,.8)
        for i in range(5):
            p = ankle+v(.071+.012*i,.104-i*.023)
            for side in SIDES:
                sweep(m,shin,[(p+Z*side*.051,.006,BOOT),
                              (p+v(.016,-.009,.008*side),.005,'ac8762'),
                              (p+v(.015,-.022,-.048*side),.005,'836446')],8,LEATHER,X)
        for i in range(22):
            t = (i-10.5)*.117
            p = ankle+v(.061+.155*cos(t),-.047,.096*sin(t))
            m.tube(foot,'b48d62',p,p+v(-.003,0,.007),.002,n=5,finish=LEATHER)


def doublet(m, spine, cape, guard):
    coat,trim,shade = (BLUE,GOLD,'162444') if guard else ('60402f','865b40','39251e')
    cloth = CLOTH if guard else LEATHER
    m.loft(spine,coat,[(v(0,.419),.161,.187,coat,0),(.481*Y,.184,.21,shade,0),
                       (.536*Y,.173,.21,coat,blend(0,spine,.45)),(.608*Y,.181,.198),
                       (v(.011,.698),.181,.214),(v(.011,.752),.185,.227),
                       (.831*Y,.155,.214),(.907*Y,.116,.152)],32,cloth,folds=.043)
    # Part the skirt over the knees along a pair of piped front facings.
    for s in SIDES:
        n = 48
        start = len(m.xyz)
        for k,(h,r,col) in enumerate(((.282,.214,shade),(.274,.23,trim),(.284,.232,trim),
                                      (.301,.23,coat),(.352,.221,coat),(.409,.199,coat),
                                      (.455,.193,shade),(.489,.182,coat))):
            for i in range(n):
                t = (i/(n-1))*(tau*.5)+.26*(1-h/.49)*(1-i/n)
                x = r+.009*sin(t*12)+.006*sin(t*19)
                y = h+(.023*cos(t)+.031*sin(4*t)+.014*sin(9*t))*(.49-h)*3.
                m.point(0,v(x*cos(t),y,(x+.035)*sin(t)*s),trim if i<2 else col,cloth)
                if i and k:
                    a = start+(k-1)*n+i-1
                    faces = [(a,a+1,a+n),(a+1,a+n+1,a+n)]
                    m.tris.extend(faces if s<0 else [t[::-1] for t in faces])
    section(m,0,.48*Y,[(-.049,.195,BOOT),(-.046,.205,BELT),(-.041,.208,'936645'),
                       (-.037,.205,BOOT),(-.03,.206,'5c382c'),(.026,.205,'462e23'),
                       (.031,.208,'7c5035'),(.037,.207,BOOT),(.04,.198,BOOT)],40,LEATHER)
    for i in range(13):
        t = i*.35
        n = X*cos(t)+Z*sin(t)
        p = .48*Y+.204*n
        m.tube(0,BRONZE,p,p+.006*n,.007,.006,8,METAL)
    if guard:
        section(m,0,v(.199,.479),[(0,.056,BRONZE),(.009,.06,GOLD),(.016,.052,BRONZE),
                (.018,.049,GOLD),(.02,.042,'9c5723')],24,METAL,X,Y)
        m.sun(0,v(.221,.479),X,.046)
        m.loft(0,BLUE,[(v(.248,.216),.016,.023,BRONZE),(v(.248,.245),.011,.078,GOLD),
                         (v(.246,.26),.01,.082,BLUE),(v(.239,.335),.013,.079,BLUE),
                         (v(.208,.448),.012,.067,BLUE)],12,CLOTH,smooth=2)
        for s in SIDES:
            sweep(m,0,[(v(.249,.219,0),.005,GOLD),(v(.253,.25,.079*s),.007,BRONZE),
                       (v(.246,.331,.079*s),.007,GOLD),(v(.211,.444,.065*s),.006,GOLD)],8,METAL,X)
        m.sun(0,v(.256,.333),X,.066)
        for s in SIDES:
            for i in range(3):
                p = v(.12,.314+i*.062,.167*s)
                m.loft(0,STEEL,[(p+v(x,y),w,r,col) for x,y,w,r,col in [
                    (.007,-.021,.097,.097,DARK),(.008,-.015,.101,.099,GOLD),
                    (.007,-.004,.101,.098,GOLD),(.004,.003,.097,.095,IRON),
                    (-.002,.019,.088,.092,STEEL),(-.019,.063,.078,.079,PALE)]],18,PLATE,smooth=2)
    else:
        buckle(m,0,v(.215,.479),X,Z,.062,.04)
        m.loft(spine,BELT,[(v(.189,.515,-.057),.013,.051,BOOT),
                          (v(.204,.645,.03),.018,.054),(v(.166,.777,.134),.018,.055,'895742'),
                          (v(.073,.86,.212),.017,.053)],14,LEATHER,Y+Z,X,smooth=3)
        p = v(.166,.389,.166)
        m.loft(0,BOOT,[(p+v(0,h),r,w,col) for h,r,w,col in [
            (-.106,.037,.054,BOOT),(-.091,.058,.081,'70452a'),(-.063,.06,.085,'79523b'),
            (-.031,.057,.083,'5b321f'),(.006,.061,.084,BELT),(.027,.051,.081,BOOT),
            (.045,.028,.075,'835f40'),(.071,.018,.052,BOOT)]],18,LEATHER,Y,X+Z,smooth=2)
        buckle(m,0,p+.047*(X+Z)-.023*Y,X+Z,unit(X-Z),.024,.018)
    # Folded cape with a fur yoke. Vary length and rake across each row
    # rather than distributing the locks in concentric circles.
    start = len(m.xyz)
    n = 68
    for j in range(20):
        f = j/19
        for i in range(n):
            t = i*tau/n
            h = .149+.69*f+(.038*cos(3*t)+.025*sin(7*t))*(1-f)
            x = -.278+.19*f+.09*cos(t)+(.031*cos(6*t)+.013*sin(11*t))*(1-f)
            z = -(.321-.117*f)*sin(t)
            col = (trim if j==1 else coat) if guard else ('53483f' if j<2 else '796c61')
            m.point(blend(cape,spine,f**5),v(x,h,z),col,CLOTH if guard else FUR)
        if j:
            m.join(start+n*(j-1),n)
    m.vane(cape,v(-.192,.791),v(-.368,.215,.022),.078,-X,BLUE,'385dca',TEAM,.23)
    m.loft(spine,'70655b',[(v(-.092,.751),.162,.333,'65544a'),
                     (v(-.063,.842),.207,.307,'998376'),
                     (v(-.034,.904),.194,.25,'bfaf96'),
                     (v(-.037,.95),.118,.155)],36,FUR,folds=.078,smooth=3)
    for s in SIDES:
        for j in range(8):
            f = j/7
            for i in range(22):
                x = .156-.333*f+.016*sin(i*7+j)
                t = i/21
                p = v(x,.901-.058*t+.012*sin(i*2)+.052*sin(f*3.1),.124*s)
                q = v(x-.054,.828-.072*t-.056*f,
                      (.267+.082*t+.062*sin(f*3.1)-.132*f*f)*s)
                sweep(m,spine,[(p,.016,'786659'),
                      (p*.61+q*.39+v(.016,.044,.024*s),.021,'b29d87'),
                      (p*.28+q*.72+v(.004,.038,.019*s),.016,'917f6d'),
                      (q,.008,'a89380'),(q+v(-.024,-.016-.024*sin(i+j),.016*s),.001,'534438')],
                      6,FUR,X)
        # Vary the length and lay of the outer tufts of the yoke.
        for i in range(115):
            f = i/114
            t = .5+.5*cos(i*2.86)
            x = .156-.333*f+.016*sin(i*7)
            p = v(x,.908-.029*t+.052*sin(f*3.1),.124*s)
            q = v(x-.054,.809-.072*t-.056*f,
                  (.267+.082*t+.062*sin(f*3.1)-.132*f*f)*s)
            path = []
            for k in range(7):
                a = k/6
                pt = p*(1-a)+q*a+v(.01*sin(i+a*5),.059*sin(3*a),s*.034*sin(3*a))
                path.append((pt,.0003+.006*(1-a**3),('736453','928373','bba690','685a50')[i%4]))
            sweep(m,spine,path,5,FUR,X)
        p = v(.15,.834,.196*s)
        normal = unit(X+.58*s*Z)
        section(m,spine,p,[(0,.044,IRON),(.009,.051,trim),(.016,.049,trim),
                (.023,.041,BRONZE if guard else '75665a')],24,METAL,normal,Y)
        if guard:
            m.sun(spine,p+.024*normal,normal,.042)
        else:
            m.tube(spine,STEEL,p+.021*normal,p+.031*normal,.018,.011,14,METAL)


def arm(m, upper, fore, wrist, hub, elbow, hand, s, guard, tool):
    metal,trim,mat = (STEEL,GOLD,PLATE) if guard else ('755240','906747',LEATHER)
    m.loft(upper,metal,[(elbow-.02*Y,.079,.081,BOOT,fore),(hub-.141*Y,.09,.092),
                        (hub-.104*Y,.104,.119),(hub-.075*Y,.128,.139,trim),
                        (hub,.141,.129),(hub+.073*Y,.098,.109)],20,mat,folds=0 if guard else .058)
    if guard:
        for i in range(3):
            p = hub+v(0,-.153+.054*i,.031*s)
            r = .119+.013*i
            section(m,upper,p,[(0,r-.006,DARK),(.006,r+.002,GOLD),(.014,r+.001,GOLD),
                      (.017,r-.005,IRON),(.022,r-.007,STEEL),(.048,r-.011,'bdc9dc'),
                      (.064,r-.019,STEEL),(.085,r-.04,IRON)],24,PLATE)
        p = hub+.107*s*Z
        section(m,upper,p,[(0,.076,IRON),(.016,.079,GOLD),(.024,.068,BRONZE),
                (.03,.064,STEEL),(.043,.047,PALE)],16,PLATE,s*Z,X)
        m.sun(upper,p+.045*s*Z,s*Z,.047)
    else:
        section(m,upper,hub,[(-.145,.102,'684331'),(-.137,.113,'b49876'),
                      (-.123,.111,'a7937e'),(-.112,.104,'655142'),(-.098,.114,'bba486'),
                      (-.076,.125,'92745c')],24,CLOTH,folds=.062)
    axis = unit(hand-elbow)
    length = np.linalg.norm(hand-elbow)
    section(m,fore,elbow,[(-.066,.038,BOOT),(-.052,.064,metal),
                          (-.022,.088,metal),(.008,.097,trim),(.024,.094,metal),
                          (.052,.093,metal),(.49*length,.084,metal),(.7*length,.075,metal),
                          (.81*length,.073,trim),(.92*length,.052,BOOT)],20,mat,axis,Z)
    for t,r in ((.09,.098),(.27,.094),(.73,.079)):
        section(m,fore,elbow+t*length*axis,[(-.012,r-.004,DARK if guard else BOOT),
                              (-.008,r+.003,trim),(.008,r+.002,trim),
                              (.012,r-.001,BRONZE if guard else BOOT)],20,mat,axis,Z)
        for i in range(8):
            n = unit(np.cross(axis,Z))*sin(i*tau/8)+unit(np.cross(np.cross(axis,Z),axis))*cos(i*tau/8)
            p = elbow+t*length*axis+r*n
            m.tube(fore,BRONZE,p,p+.008*n,.006,.005,7,METAL)
    fingers(m,wrist,hand,tool if s>0 else Y,s*Z,False,.022,s)
    if s>0:
        forge(m,wrist,hand,tool,guard)
    elif guard:
        shield(m,wrist,hand)


def forge(m, grip, h, axis, guard):
    edge = np.cross(axis,Z)
    tip = h+(.276 if guard else .224)*axis
    base = h-axis*(.319 if guard else .356)
    m.tube(grip,WOOD if guard else '72432b',base,tip,.018,.023,20,6)
    for p in (base,tip-.148*axis):
        section(m,grip,p,[(-.023,.022,IRON),(-.019,.031,GOLD if guard else STEEL),
                          (-.015,.033,BRONZE if guard else IRON),(.024,.03,IRON),
                          (.029,.033,GOLD if guard else STEEL),(.033,.023,IRON)],20,METAL,axis,Z)
    for i in range(14):
        p = h-axis*(.085+.016*i)
        section(m,grip,p,[(-.008,.02,BOOT),(-.005,.023,BELT),(.004,.023,'81533a'),
                          (.009,.021,BOOT)],14,LEATHER,axis,Z)
    if guard:
        section(m,grip,base,[(-.074,.002,GOLD),(-.015,.022,EDGE),(-.012,.025,BRONZE)],8,METAL,axis,Z)
        section(m,grip,tip,[(-.122,.027,DARK),(-.11,.039,GOLD),(-.105,.041,BRONZE),
                      (-.094,.039,DARK),(-.088,.043,STEEL),(.059,.045,STEEL),
                      (.066,.049,IRON),(.071,.048,GOLD),(.079,.029,DARK)],14,PLATE,axis,Z)
        # Bevelled crescent. Etched panels and chasing follow both borders.
        start = len(m.xyz)
        surface = len(m.tris)
        rows = []
        for j in range(33):
            t = (j-16)/16
            p = tip+axis*(.217*t-.02)
            outer = .252-.065*t*t+.004*t
            inner = .015+.152*t*t+.012*t**4+.004*t
            rows.append((p,inner,outer))
            for f,z,col in ((0,-.011,IRON),(.04,-.023,PALE),(.12,-.024,IRON),(.19,-.025,STEEL),
                    (.69,-.023,IRON),(.74,-.023,STEEL),(.82,-.017,PALE),(1,0,'fbf9ed'),
                    (.82,.017,PALE),(.74,.023,STEEL),(.69,.023,IRON),
                    (.19,.025,STEEL),(.12,.024,IRON),(.04,.023,PALE),(0,.011,IRON)):
                m.point(grip,p+edge*(inner+f*(outer-inner))+Z*z, col,PLATE)
            if j:
                m.join(start+15*(j-1),15)
        end = start+15*32
        for i in range(1,14):
            m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
        m.tris[surface:] = [t[::-1] for t in m.tris[surface:]]
        for s in SIDES:
            for i,(p,a,b) in enumerate(rows[3:-3]):
                c = p+edge*(a+.45*(b-a))+.025*s*Z
                m.vane(grip,c-.184*(b-a)*edge-.012*axis,
                       c+.184*(b-a)*edge+.012*axis,.007,s*Z,IRON,STEEL,PLATE,.52)
            m.sun(grip,tip+.045*Z*s,s*Z,.035)
    else:
        # A forged octagonal hammer with peened striking plates.
        start = len(m.xyz)
        for i,(t,w,col) in enumerate([(-.149,.056,IRON),(-.148,.069,STEEL),
                   (-.142,.075,STEEL),(-.131,.079,IRON),(-.104,.078,'776d66'),
                   (-.09,.076,'786b60'),(.092,.076,'776e68'),(.109,.079,IRON),
                   (.124,.078,IRON),(.136,.071,STEEL),(.14,.059,IRON)]):
            for x,z in ((1,.78),(.78,1),(-.78,1),(-1,.78),(-1,-.78),(-.78,-1),(.78,-1),(1,-.78)):
                m.point(grip,tip+t*edge+w*(x*axis+z*Z),col,METAL)
            if i:
                m.join(start+8*(i-1),8)
        end = start+80
        for i in range(1,7):
            m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+1+i)])
        section(m,grip,tip,[(.071,.031,BOOT),(.081,.036,STEEL),(.085,.028,IRON),
                            (.088,.018,BELT)],14,METAL,axis,Z)


def shield(m, grip, hand):
    facing = unit(X+.16*Z)
    side = np.cross(Y,facing)
    c = hand+.083*facing
    m.tube(grip,BOOT,hand-.096*Y,hand+.096*Y,.019,n=14,finish=7)
    for s in SIDES:
        p = hand+s*.088*Y
        m.tube(grip,IRON,p,p+.062*facing,.021,n=12,finish=METAL)
    outline = [(.0,.346),(.102,.318),(.173,.281),(.197,.222),(.207,.13),
               (.203,.033),(.192,-.064),(.166,-.163),(.114,-.266),(.055,-.33),(0,-.377)]
    outline += [(-x,y) for x,y in outline[1:-1][::-1]]
    n = len(outline)
    start = len(m.xyz)
    surface = len(m.tris)
    for k,(scale,depth,col) in enumerate([(.23,-.024,BOOT),(.64,-.024,BELT),
        (1,-.031,BOOT),(1,-.004,BRONZE),(.99,.004,GOLD),(.965,.011,EDGE),
        (.936,.015,GOLD),(.893,.016,BRONZE),(.871,.013,GOLD),(.859,.005,IRON),
        (.834,.004,STEEL),(.77,.006,'97a0aa'),(.61,.009,'858e98'),(.35,.014,STEEL)]):
        for x,y in outline:
            m.point(grip,c+side*x*scale+Y*y*scale+facing*(depth-(x*scale)**2*.9),col,METAL)
        if k:
            m.join(start+n*(k-1),n)
    m.tris[surface:] = [tri[::-1] for tri in m.tris[surface:]]
    a = m.point(grip,c-.024*facing,IRON,METAL)
    b = m.point(grip,c+.023*facing,STEEL,METAL)
    for i,(x,y) in enumerate(outline):
        j = (i+1)%n
        m.tris.extend([(a,start+i,start+j),(b,start+13*n+j,start+13*n+i)])
        p = c+side*.926*x+Y*.926*y+facing*(.014-.77*x*x)
        m.tube(grip,BRONZE,p,p+.007*facing,.011,.01,9,METAL)
        m.tube(grip,GOLD,p+.007*facing,p+.012*facing,.009,.005,9,METAL)
    m.sun(grip,c+.018*facing,facing,.159,rays=8)
    for s in SIDES:
        p = c+Y*.215*s
        m.vane(grip,p-.067*Y,p+.064*Y,.029,facing,BRONZE,GOLD,METAL,.42)
        for i in range(12):
            t = i*tau/12
            n = side*cos(t)+Y*sin(t)
            q = p+side*.096*sin(t)+Y*.037*cos(t)
            m.vane(grip,q-.019*n,q+.018*n,.009,facing,'6c5434',GOLD,METAL,.26)
