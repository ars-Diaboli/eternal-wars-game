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
           n, material, axis, across, folds, smooth=1 if len(rows)<10 else 2)


def compass(m, joint, p, normal, size, rays=8, up=Y):
    """Low embossed star. A ridge separates the burnished and shaded facets."""
    n = unit(normal)
    u = unit(np.cross(up,n))
    w = np.cross(n,u)
    center = m.point(joint,p+.149*size*n,EDGE,METAL)
    for i in range(2*rays):
        t = i*tau/(2*rays)
        r = 1 if i%2==0 else .293
        a = p+size*r*(u*sin(t)+w*cos(t))
        m.point(joint,a,EDGE if i%2==0 else BRONZE,METAL)
        m.point(joint,a-.037*size*n,BRONZE,METAL)
    for i in range(2*rays):
        a,b = center+1+2*i,center+1+2*((i+1)%(2*rays))
        m.tris.extend([(center,b,a),(a,b,b+1),(a,b+1,a+1)])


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
            # The miners look along the rim of their helmets. Let the beard
            # follow the chin but hang vertically from the jaw to the clasps.
            theta = (.051 if goblin else .178)*np.clip((p[:,1]-center[1]+.239)/.16,0,1)
            u,w = (p-center).T[:2]
            p[:,0] = center[0]+np.cos(theta)*u-np.sin(theta)*w
            p[:,1] = center[1]+np.sin(theta)*u+np.cos(theta)*w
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
        if m.name == 'gremlin' and label in ('Forearm_R','Grip_R'):
            # Clear the ragged hem with the trailing hand. The taper starts
            # below the elbow and keeps the open claws outside the skirt.
            p[:,2] += .096*np.clip((.56-p[:,1])/.18,0,1)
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
            apple = exp(-((y+25-.055*z)/19)**2-((z-60)/34)**2)
            ridge = exp(-((y+10)/30)**2-(z/18)**2)
            bulb = exp(-((y+36)/17)**2-(z/22)**2)
            wing = exp(-((y+37)/10)**2-((z-21)/12)**2)
            offset = (-10*orbit+10*arch+3*bag+14*apple+19*ridge+29*bulb+
                      17*wing-5*nostril-2.7*fold-1.1*snarl-1.3*wrinkle)
            tone = (.18*apple+.11*arch+.09*bulb-.45*orbit-.83*nostril-
                    .23*fold-.16*wrinkle-.09*snarl-.14*bag)
        # Orbital folds and the bags below them continue around the cheek.
        for r in range(2):
            line = exp(-((y+10+6*r-.009*(z-48)**2)/2.7)**2-((z-51)/19)**2)
            offset -= 1.65*line
            tone -= .27*line
        if goblin:
            # A heavy glabella and downturned hook above a raised upper lip.
            offset += 7*arch+9*exp(-((y+44)/8)**2-(z/14)**2)-4*snarl
            tone += .16*arch-.21*snarl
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
    colour_flush = colour("b28167" if goblin else "cf664b")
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
            if not goblin and cos(t)>0:
                # The round lower half of the nose rolls under the tip and
                # broadens into the fleshy wings at the top of the moustache.
                tip = exp(-((y+42)/9)**2-(z/24)**2)
                lift -= 4.2*tip
            # Redden the wind-exposed cheekbones and nasal wings. Brighter,
            # mottled skin follows the outer cheek into the sideburn.
            flush = exp(-((y+31)/18)**2-((abs(z)-61)/25)**2)
            flush += exp(-((y+36)/14)**2-(z/26)**2)
            flush *= max(0,cos(t))
            tint = pigment+(colour_flush-pigment)*flush
            weather = .082*sin(81*t+.7*y)*cos(t*51+.95*y)
            m.point(head,c+.001*v(x+d*cos(t)+dx,y+lift,z),
                    tint*max(.13,1+tone+variation+weather),FLESH)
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
            midline = -2.6+4*t+s*.44
            width = (.14+sin(t*tau/2)**.78)*(3.4 if goblin else 3.75)
            for k in range(13):
                y = midline+width*(k/6-1)
                p = at(y,z,1.3+2.9*sin(t*tau/2)*sin(k*tau/24))
                distance = (z-42)**2+(y-.45)**2
                eye_paint = ('261b12' if distance<10 else ('b97826' if goblin else '435854')
                             if distance<34 else '281a17' if distance<46 else 'a59a80')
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
            # Rounded, heavier upper lid and a red line at the lower margin.
            path = []
            for t in np.linspace(0,1,23):
                arc = sin(t*tau/2)
                y = -2.6+4*t+s*.44+level*(1.9+3.4*arc)
                p = at(y,29+t*34,1.0+1.35*arc)
                path.append((p,.00065+.0021*arc,'90503b' if not goblin and level<0 else mid))
            sweep(m,head,path,8,FLESH,X)
        # Weathered skin, lateral orbital creases and individual rough brows.
        for j in range(4):
            path = [(at(1+(j-2.2)*i*.39,62+1.35*i,.10),.00055-.000029*i,low)
                    for i in range(15)]
            sweep(m,head,path,5,FLESH,X)
        for j in range(48):
            t = j/48
            z = 11+66*t
            y = 8+.12*z+2.6*cos(j*4)
            end_z = z+13+6*sin(j)
            points = [at(y,z),at(y+2,(z+end_z)*.5,2.8),at(y+4,end_z,1.2)]
            hair = ('695445','958679','534736') if goblin else ('6f381f','9a4921','562b22')
            sweep(m,head,[(p,r,hair[j%3]) for p,r in zip(points,(.0013,.0021,.00023))],5,FUR,X)
        # The nostril is inset into the alar fold on the continuous bridge.
        if not goblin:
            ring = []
            for i in range(28):
                t = i*tau/28
                z = 17+6*cos(t)
                y = -44+2.7*sin(t)+1.2*cos(t)
                ring.append((at(y,z,.6)-.0024*Y,.00105,low))
            sweep(m,head,ring,6,FLESH,X)
            for i in range(4):
                z = 15+i
                p = at(-44,z,.9)-.0024*Y
                m.oval(head,'552d21',p,(.0015,.0026,.0023),7,FLESH)
        # A turned nasal wing and open nostril seen in profile.
        if goblin:
            ala = point(157,-35,19)
            m.oval(head,mid,ala,(.011,.008,.012),14,FLESH)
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
            if s > 0:
                count = 14*len(rim)-4
                m.tris[-count:] = [t[::-1] for t in m.tris[-count:]]
            # Trace the ear helix and subtler antihelix on the concave side.
            sweep(m,head,[(p+.009*normal,.006+.002*cos(j*.72),OCHRE if j>6 else mid)
                          for j,p in enumerate(rim)],10,FLESH,X)
            for j in range(22):
                t = j/22
                root = point(-33-104*t,49+8*t,149+66*t)
                sweep(m,head,[(root,.003,mid),(root+v(.012,.008,s*.011),.002,OCHRE),
                      (root+v(.001,.013,s*.022),.0004,SHADE)],6,FUR,Y)
            sweep(m,head,[(point(15,-19,105),.013,mid),(point(-19,0,141),.009,'b57058'),
                          (point(-73,19,183),.007,'d39074'),(point(-144,40,223),.001,low)],7,FLESH,X)
            # Wisps above the temples, at the jaw hinge and under the cap.
            for j in range(110):
                a = j/109
                phase = j*1.72
                path = []
                for i in range(9):
                    u = i/8
                    x = 68-232*u-42*a+19*cos(phase)
                    y = 47+25*sin(u*3.1)-100*a*u+8*cos(phase+i*.45)
                    z = 50+38*a+36*sin(u*2.7)+8*sin(i*.89+phase)
                    path.append((point(x,y,z),.00027+.0044*(1-u*u),
                                 ('735945','84715f','bca68d','54473d','96785e')[j%5]))
                sweep(m,head,path,6,FUR,Y)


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
        compass(m,head,c+v(.151,.124),X+.16*Y,.059,rays=5)
        # Rolled leather crown, double welt and waxed thread under the peak.
        for h in (.04,.063):
            loop(m,head,[c+v(.145*cos(t),h+.002*sin(6*t),.138*sin(t))
                         for t in np.arange(80)*tau/80],.004,'573425',LEATHER,n=7)
        for i in range(47):
            t = i*tau/47
            p = c+v(.145*cos(t),.055,.139*sin(t))
            m.tube(head,'b1845a',p,p+.009*v(-sin(t),0,cos(t)),.0016,n=5,finish=LEATHER)
        for sign in SIDES:
            sweep(m,head,[(c+v(x,y,z*sign),.003,'67402c') for x,y,z in
                 ((-.164,.073,.06),(-.126,.115,.109),(-.053,.14,.113),
                  (.034,.166,.09),(.092,.179,.046),(.136,.134,.029))],8,LEATHER,Z)
        loop(m,head,[c+v(.095+.114*cos(t),.046,.122*sin(t))
                     for t in np.arange(60)*tau/60],.004,'5c3422',LEATHER,n=7)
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
    # Pitted weld around the weight and a thick swivel at the shackle.
    loop(m,0,[ball+.12*(cos(t)*X+sin(t)*Y) for t in np.arange(60)*tau/60],
         .0027,'6b5546',METAL,Z,6)
    eye = ankle+.064*axis-.059*unit(X-.49*Y)
    m.tube(shin,IRON,eye-.018*Y,eye+.018*Y,.021,.022,14,METAL)
    loop(m,shin,[eye-.019*X+.019*X*cos(t)+.024*Y*sin(t)
                 for t in np.arange(22)*tau/22],.008,'826954',METAL,Z,8)
    for i in range(5):
        t = i*.25
        p = ankle+v(-.048-.039*i,.065-.148*t+.117*t*t,.022)
        u,w = (Y,Z) if i%2 else (Z,Y)
        loop(m,blend(shin,0,t),[p+.034*X*cos(a)+.022*u*sin(a)
                                for a in np.arange(20)*tau/20],.008,IRON,METAL,w,8)


def smock(m, spine, hem, master):
    coat,trim,shade = (BLUE,'d0a04b','112040') if master else ('806248','b59a79','513927')
    # Hunched chest turning into a tight waist. Gathered cross-folds
    # compress above the rope and open into a rough collar binding.
    profile = [(.397,-.053,.115,.134),(.492,-.035,.126,.138),(.523,-.028,.137,.151),
               (.563,-.017,.125,.14),(.595,-.006,.121,.132),(.652,.017,.133,.138),
               (.701,.026,.132,.142),(.747,.036,.139,.152),
               (.791,.041,.133,.157),(.856,.062,.092,.104)]
    heights,centres,depths,widths = np.asarray(profile).T
    start = len(m.xyz)
    n = 82
    for j,h in enumerate(np.linspace(.397,.856,38)):
        x,d,w = [np.interp(h,heights,p) for p in (centres,depths,widths)]
        joint = blend(0,spine,float(np.clip((h-.46)/.089,0,1)))
        for i in range(n):
            t = i*tau/n
            f = (h-.49)/.366
            fold = .008*sin(t*9+2*f)+.004*sin(t*16-3*f)
            tuck = exp(-((h-.556)/.081)**2)*sin(103*h+3*sin(t+.6))
            amount = fold*(1-.33*f)+.012*tuck
            p = v(x+(d+amount)*cos(t),h,-(w+amount)*sin(t))
            tint = colour(coat)*(.92+11*fold+.17*tuck)
            m.point(joint,p,tint,CLOTH)
        if j:
            m.join(start+n*(j-1),n)
    for s in SIDES:
        facing = [(v(x,y,z*s),w,col) for x,y,z,w,col in (
                  (-.048,.831,.082,.021,shade),(.029,.844,.123,.028,coat),
                  (.109,.822,.118,.023,trim),(.158,.795,.079,.019,coat),
                  (.166,.748,.048,.016,shade),(.162,.697,.006,.009,trim))]
        sweep(m,spine,facing,12,CLOTH,Y)
        for i in range(1,5):
            p = facing[i][0]+.016*s*Z
            q = facing[i+1][0]+.012*s*Z
            for j in range(4):
                t = (j+.5)/4
                a = p*(1-t)+q*t
                if master:
                    m.tube(spine,trim,a,a+.009*X,.0017,n=5,finish=CLOTH)
                else:
                    m.vane(spine,a,a+v(.004,-.026-.012*cos(i*3+j),.016*s),
                           .005,X+s*Z,coat,trim,FUR,.61)
    m.vane(spine,v(-.055,.827),v(-.141,.559),.054,-X,coat,BLUE,TEAM,.48)
    # Radial panels. Outward folds deepen below the belt. The lining returns
    # inside the ragged hem, so no triangle crosses the open space at the legs.
    n = 142
    start = len(m.xyz)
    hem_rows = ((.15,-.019,shade),(0,-.013,shade),(0,0,trim),(.018,.002,trim),
                (.036,.002,coat),(.051,.002,trim),(.063,.001,coat),
                (.09,0,coat),(.15,0,coat),(.23,0,coat),(.35,0,coat),
                (.50,.002,coat),(.61,0,coat),(.75,.002,coat),(.95,0,shade),(1.,0,shade))
    for k,(h,r,col) in enumerate(hem_rows):
        for i in range(n):
            t = i*tau/n
            base = .25+.056*cos(t)+.031*sin(5*t)
            if master:
                base += .055*abs(sin(t))-.046*cos(2*t)+.014*sin(11*t)+.009*cos(29*t)
            else:
                base += .028*cos(7*t)+.019*sin(17*t)+.011*(i%2)
            ridge = .019*sin(11*t+.83*h)+.009*cos(19*t-1.11*h)+.004*sin(33*t+.91*h)
            radius = .209-.077*h+ridge*(1-.59*h)+r
            p = v(-.058+.034*h+radius*cos(t),base*(1-h)+.522*h,-(radius+.011)*sin(t))
            tone = colour(col)*(1+ridge*11)
            if master and k in (3,4,5) and i%3==1:
                tone = colour('e0b961')
            m.point(blend(hem,0,h*h),p,tone,CLOTH)
        if k:
            m.join(start+n*(k-1),n)
    # Individual worn threads break up the cut edge and share the hem rig.
    for i in range(n):
        p = m.xyz[start+2*n+i]
        normal = v(cos(tau*i/n),0,-sin(tau*i/n))
        for j in range(2 if master else 3):
            length = (.011 if master else .017)+.008*sin(i*1.72+j*4.2)
            end = p-length*Y+.004*normal+.005*cos(j*2.7)*np.cross(Y,normal)
            m.vane(hem,p+.004*Y,end,.0029,normal,trim,shade,FUR,.6)
    if master:
        # Separate overlapping lapel, with a folded return on the inside.
        m.loft(hem,coat,[(v(x,y),d,r,c) for x,y,d,r,c in (
                       (.168,.206,.006,.009,trim),(.172,.236,.009,.056,trim),
                       (.172,.248,.01,.067,coat),(.165,.318,.013,.081,coat),
                       (.149,.387,.012,.074,coat),(.11,.497,.012,.059,shade))],24,CLOTH,smooth=2)
        compass(m,hem,v(.173,.337),X+.17*Y,.058,rays=5)
        for s in SIDES:
            sweep(m,hem,[(v(.113,.497,.058*s),.004,BRONZE),
                         (v(.149,.387,.073*s),.005,GOLD), (v(.165,.318,.08*s),.004,BRONZE),
                         (v(.172,.248,.064*s),.005,GOLD), (v(.168,.206,.009*s),.004,BRONZE)],8,CLOTH,X)
        m.loft(0,BELT,[(v(-.03,h),r,r+.011,col) for h,r,col in [
            (.467,.141,BOOT),(.471,.145,BELT),(.479,.144,'926345'),
            (.486,.142,BOOT),(.523,.142,BELT),(.53,.139,'9d6441')]],32,7)
        buckle(m,0,v(.119,.498,.038),X,Z,.04,.034)
    else:
        for i in range(19):
            t = (i+.3)*tau/19
            normal = v(cos(t),0,sin(t))
            root = v(-.036,.47)+.129*normal
            tip = v(-.056,.217+.068*cos(t)+.037*sin(4*t)+.029*cos(i*4))+.218*normal
            m.vane(hem,root,tip,.018,normal,'61432f','a98c65',bend=.23)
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
        for k in range(3):
            for phase in (0,tau*.5):
                rope = []
                for i in range(168):
                    t = i*tau/168
                    a = t*28+phase
                    rope.append(v(-.032+(.143+.011*cos(a))*cos(t),
                                  .478+.019*k+.008*sin(3*t+k*.2)+.011*sin(a),
                                  (.154+.011*cos(a))*sin(t)))
                loop(m,0,rope,.0036,'c59d64',CLOTH,n=4)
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
    # Rolled seams on the diagonal baldric and a second strap dropping
    # behind the shoulder. The powder horn hangs from brass swivel rings.
    for sign in SIDES:
        path = [v(.113,.817,.139),v(.168,.76,.081),v(.177,.711,.024),
                v(.139,.636,-.052),v(.073,.542,-.122)]
        sweep(m,spine,[(p+.014*X+sign*.044*unit(Y-Z),.0035,'be8651')
                      for p in path],8,LEATHER,X)
    sweep(m,spine,[(v(.092,.821,.138),.033,BOOT),(v(.018,.846,.141),.032,BELT),
                   (v(-.073,.821,.132),.026,'723d29'),(v(-.146,.69,.147),.022,BELT),
                   (v(-.201,.499,.147),.014,'906043')],13,LEATHER,Z)
    buckle(m,spine,v(.139,.812,.126),X,Z,.045,.032)
    for i in range(5):
        p = v(.182-.003*(i-1)**2,.778-.037*i,.112-.037*i)
        section(m,spine,p,[(-.037,.018,BRONZE),(-.032,.021,GOLD),(-.017,.019,'bf8e59'),
                            (-.014,.022,BOOT),(.013,.023,BELT),(.016,.018,GOLD),
                            (.029,.018,BRONZE),(.041,.013,'d7b87f')],12,METAL,unit(Y-Z))
    sweep(m,0,[(v(-.2,.493,.148),.043,BRONZE),(v(-.217,.462,.153),.053,BOOT),
               (v(-.211,.426,.171),.055,LINEN),(v(-.185,.395,.185),.05,'b68b53'),
               (v(-.137,.376,.194),.041,IVORY),(v(-.076,.371,.188),.029,LINEN),
               (v(-.019,.389,.178),.019,'936637'),(v(.024,.41,.162),.009,GOLD)],16,CLOTH)
    for i in range(3):
        q = v(-.196-.004*i,.503+.026*i,.151)
        u = Z if i==1 else X
        loop(m,0,[q+.021*Y*cos(t)+.015*u*sin(t) for t in np.arange(20)*tau/20],
             .004,BRONZE,METAL,np.cross(u,Y),6)
    section(m,0,v(-.202,.481,.153),[(-.013,.051,BRONZE),(-.009,.055,GOLD),
                      (.012,.054,BRONZE),(.017,.046,GOLD),(.023,.042,BELT)],22,METAL)
    m.loft(stock,WOOD,[(v(x,y,z),d,r,col) for x,y,z,d,r,col in [
        (-.117,.425,.145,.054,.041,BOOT),(-.102,.428,.14,.065,.044,BELT),
        (-.067,.438,.133,.066,.044,WOOD),(.043,.48,.116,.048,.038,BELT),
        (.101,.503,.106,.038,.033,'96552a'),(.148,.52,.094,.035,.033,BOOT),
        (.215,.55,.033,.044,.043,WOOD),(.265,.556,0,.058,.044,BELT)]],16,6,X,Y)
    # Carved walnut comb, brass butt plate and a narrow inlaid fillet.
    heel = v(-.109,.427,.141)
    m.loft(stock,BRONZE,[(heel+h*X,w,d,col) for h,w,d,col in
               ((-.014,.052,.041,IRON),(-.011,.063,.046,BRONZE),
                (-.006,.066,.048,'ad8048'),(.006,.068,.047,'674227'),
                (.012,.066,.046,'b18450'))],26,METAL,X,Y)
    for sign in SIDES:
        for i in range(3):
            path = []
            for j in range(16):
                f = j/15
                q = v(-.097+.19*f,.421+.079*f+.008*sin(i+4*f)+.011*i,
                      .139-.032*f+sign*(.043-.009*f))
                path.append((q,.0017 if i!=1 else .0027,('502919','a05c30','4b2817')[i]))
            sweep(m,stock,path,6,6,Z)
        p = heel+.05*sign*Z
        m.tube(stock,GOLD,p,p+.004*sign*Z,.008,.006,12,METAL)
    # Recessed mouth with thick rolled rim and a soot-black throat.
    section(m,stock,chamber,[
        (-.058,.044,DARK),(-.046,.055,BRONZE),(-.029,.064,GOLD),(-.01,.066,BRONZE),
        (.027,.066,'807366'),(.054,.065,'806648'),(.069,.061,GOLD),(.078,.056,IRON),
        (.11,.051,'726859'),(.19,.049,'9c8b73'),(.23,.05,'705143'),(.246,.055,BRONZE),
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
    # Leaf chasing follows the expanding bell and the steel breech.
    def radial(t):
        return up*cos(t)+Z*sin(t)
    for j in range(12):
        t = j*tau/12
        for sign in SIDES:
            path = []
            for f in np.linspace(0,1,13):
                x = .286+f*.092
                r = np.interp(x,[.286,.324,.359,.375,.378],[.064,.076,.095,.108,.112])
                a = t+.165*sign*sin(3.14*f)
                p = chamber+x*axis+(r+.0009)*radial(a)
                path.append((p,.0017,'8b5125' if sign==1 else 'd7ad64'))
            sweep(m,stock,path,6,METAL,up+.56*Z)
        p = chamber+.331*axis+.08*radial(t)
        m.tube(stock,GOLD,p,p+.003*radial(t),.004,.003,8,METAL)
    for x,r in ((-.041,.059),(.016,.067),(.091,.054),(.351,.091),(.367,.102)):
        loop(m,stock,[chamber+x*axis+r*radial(t) for t in np.arange(48)*tau/48],
             .0023,'d9b479',METAL,axis,7)
    for s in SIDES:
        p = chamber+.064*Z*s
        m.tube(stock,BRONZE,p,p+.011*s*Z,.028,.029,16,METAL)
        compass(m,stock,p+.012*s*Z,s*Z,.027,rays=5)
        for j in range(12):
            t = j*tau/12
            a = p+.01*s*Z+.026*(axis*cos(t)+up*sin(t))
            m.tube(stock,BRONZE,a,a+.004*s*Z,.003,.002,7,METAL)
    # Pivot, cock and flint jaws sit behind the powder pan.
    pivot = chamber-.037*axis+.048*Z+.032*up
    m.tube(stock,IRON,pivot,pivot+.021*Z,.019,.018,18,METAL)
    sweep(m,stock,[(pivot+.017*Z,.014,IRON),(pivot+.028*up+.019*Z-.02*axis,.01,DARK),
                   (pivot+.048*up+.019*Z-.016*axis,.008,STEEL),
                   (pivot+.067*up+.016*Z+.006*axis,.01,IRON)],11,METAL,Z)
    for i in range(2):
        a = pivot+(.055+.018*i)*up+.015*Z-.009*axis
        m.tube(stock,STEEL,a,a+.044*axis,.008,.006,10,METAL)
    p = pivot+.063*up+.015*Z+.005*axis
    m.tube(stock,SHADOW,p,p+.035*axis,.009,.006,6,PLATE)
    loop(m,stock,[v(.205,.492,.048)+.049*cos(t)*X+.034*sin(t)*Y
                  for t in np.arange(20)*tau/20],.006,BRONZE,METAL,Z)
    sweep(m,stock,[(v(.224,.527,.051),.007,DARK),(v(.219,.491,.049),.006,IRON),
                   (v(.195,.482,.049),.002,STEEL)],7,METAL)


def nail(m, grip, p, tangent, outward, size, goblin):
    """Short nail bed under a pale translucent rim, turned down at the free edge."""
    bed, tip = ('886747','dfc9aa') if goblin else ('b56f56','e9b698')
    d = unit(tangent)
    n = unit(outward-d*np.dot(outward,d))
    m.loft(grip,bed,[(p+size*(d*t+n*h),size*w,size*r,col)
           for t,h,w,r,col in ((-.62,0,.08,.28,bed),(-.49,.07,.13,.51,bed),
                  (-.24,.11,.14,.56,tip),(.41,.1,.13,.53,tip),
                  (.51,.07,.12,.48,tip),(.57,.03,.07,.36,IVORY))],
           10,FLESH,d,n,smooth=2)


def fingers(m, grip, hand, axis, normal, goblin, radius, s):
    """Build the back of the hand and each curved digit on the actual grip."""
    across = s*unit(np.cross(axis,normal))
    normal = s*np.cross(across,axis)
    mid,high,shade,flush = ((OLIVE,OCHRE,SHADE,'a57963') if goblin else
                           ('b36e4d','da9972','753824','b45b45'))
    size = .013 if goblin else .0179
    scale = radius+size*.7
    # Narrow the base of the palm at the little finger and slope the
    # knuckle line towards the wrist. Follow it with the dorsal tendons.
    m.loft(grip,mid,[(hand+axis*y*size+normal*scale-across*size*x, r*size,d*size,col)
                     for y,x,r,d,col in ((-3.54,.81,.41,.38,shade),(-3.17,.73,.92,1.22,mid),
                       (-2.47,.56,1.02,1.7,mid),(-1.59,.48,1.08,1.97,high),
                       (-.21,.39,1.26,2.01,mid),(1.78,.41,1.16,2.02,mid),
                       (2.91,.54,.91,1.65,flush),(3.48,.65,.56,1.14,shade))],
           20,FLESH,axis,normal,smooth=3)
    for i,ratio in enumerate((.79,.92,1.00,.97)):
        # Bend the three phalanges around the haft. Barrel grips close
        # through a shorter angle. The thumb wraps from the opposite side.
        base = hand+(i-1.5)*1.79*size*axis
        path = []
        bend = min(3.21, .134/scale)*(.72+.28*ratio)
        if not goblin and m.name == 'dwarf' and s<0:
            # One hand hangs free with the smallest digit tucked further in.
            bend += (.32,.08,-.14,-.38)[i]
        for t,r,col in ((-.18,.66,shade),(-.09,.94,mid),(.0,1.04,high),
                        (.13,1.11,flush),(.19,1.08,high),(.26,.94,mid),
                        (.41,.88,mid),(.48,.97,flush),(.51,.91,shade),
                        (.53,.96,mid),(.57,.97,high),(.63,.82,mid),(.73,.79,mid),
                        (.77,.78,flush),(.80,.73,shade),(.83,.79,mid),(.89,.73,mid),
                        (.96,.69,flush),(1,.58,mid),(1.035,.39,mid),(1.05,.17,shade)):
            a = bend*t-.18*(1-ratio)
            n = normal*cos(a)+across*sin(a)
            p = base+(radius+size*ratio*(.85+.22*cos(t*tau*2)))*n
            p += size*axis*(.10*sin(t*4+i)-.16*t)
            path.append((p,size*r*ratio,col))
        sweep(m,grip,path,14,FLESH,axis)
        p = path[16][0]
        n = normal*cos(.89*bend)+across*sin(.89*bend)
        nail(m,grip,p+n*size*ratio*.51,path[19][0]-path[14][0],n,size*ratio,goblin)
        root = hand+normal*scale-axis*(1.5-i)*size
        sweep(m,grip,[(root-size*across*1.93+size*normal*.26,.08*size,shade),
                      (base-size*across+normal*size,.19*size,mid),
                      (path[2][0]+normal*size*.93*ratio,.22*size,high),
                      (path[3][0]+normal*size*.85*ratio,.07*size,mid)],
              8,FLESH,axis)
    # Opposed thumb. The terminal pad rests against the curled index finger.
    thumb = [(hand+normal*scale*.72-across*size*1.51,1.36*size,shade),
             (hand+axis*size*1.8+normal*scale*.79-across*size*1.8,1.55*size,mid),
             (hand+axis*size*2.7+normal*scale*.56-across*scale*.83,1.26*size,mid),
             (hand+axis*size*3.2-across*scale,1.14*size,flush),
             (hand+axis*size*3.09-across*scale*.88-normal*scale*.51,1.02*size,high),
             (hand+axis*size*2.52-across*scale*.52-normal*scale*.92,1.08*size,flush),
             (hand+axis*size*1.85-across*scale*.17-normal*scale,1.00*size,mid),
             (hand+axis*size*1.44+across*scale*.13-normal*scale,.83*size,high),
             (hand+axis*size*1.18+across*scale*.27-normal*scale,.44*size,mid)]
    sweep(m,grip,thumb,16,FLESH,normal)
    nail(m,grip,thumb[6][0]-.77*size*normal,thumb[8][0]-thumb[5][0],-normal,1.24*size,goblin)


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
            32,CLOTH,d,Z,folds=.052,smooth=3)
        for j in range(3):
            path = []
            for i in range(42):
                t = i*tau/42
                n = radius*cos(t)+np.cross(axis,radius)*sin(t)
                r = (.07,.076,.064)[j]+.003*cos(7*t)
                path.append(a+d*((.222,.417,.518)[j]+.031*sin(t*4+.9*j)+.032*sin(t))+n*r)
            loop(m,upper,path,.004,('a08560','cab28e','936b4c')[j],CLOTH,axis,6)
    else:
        for i in range(16):
            p = m.xyz[start+5*32+i*2]
            m.vane(upper,p-.08*d,p+d*(.074+.059*cos(i*4)),.005,p-a,trim,'7b5947',CLOTH,.65)
            for k in range(3):
                q = p+(.083+.065*sin(i*1.6+k))*d+.004*(k-1)*Z
                sweep(m,upper,[(p-.025*d,.0019,coat),(p+.003*radius,.0017,trim),
                               (q,.00065,trim)],5,CLOTH,Z)
        for i in range(22):
            p = m.xyz[start+4*32+int(i*32/22)]
            m.tube(upper,'9c7156',p-.021*d,p+.016*d,.0012,n=5,finish=CLOTH)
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
        q = p+v(.013*u,-.042-.017*cos(u),-.008*s)
        r = q+v(.004*u-.009,-.022,-.021*s)
        tip = r+v(-.006,-.008,-.021*s)
        # Long, bony fingers with a stretched skin web and a hooked claw.
        sweep(m,grip,[(p+.021*Y,.011,OLIVE),(p+.005*Y,.015,'ad856a'),
                      (p,.016,OCHRE),(.8*p+.2*q,.012,OLIVE),(.46*p+.54*q,.011,OLIVE),
                      (.11*p+.89*q,.013,'b1785d'),(q,.014,OCHRE),
                      (.83*q+.17*r,.012,'917356'),(.73*q+.27*r,.011,OLIVE),
                      (.44*q+.56*r,.009,OLIVE),(.19*q+.81*r,.011,'a67658'),
                      (r,.012,OCHRE),(.72*r+.28*tip,.01,OLIVE),(.5*(tip+r),.009,OLIVE),
                      (tip,.007,'b99272')],16,FLESH,X)
        nail(m,grip,.55*tip+.45*r-.007*Y,tip-r,-Y,.011,True)
        sweep(m,grip,[(r-.008*Y,.005,SHADE),(tip-.006*Y,.006,'b39174'),
                      (tip+v(-.002,-.004,-.009*s),.005,'d5b994'),
                      (tip+v(-.004,.003,-.015*s),.003,'e1c79f'),
                      (tip+v(-.006,.008,-.018*s),.0004,IVORY)],10,CLOTH,X)
        sweep(m,grip,[(h+v(.006*u,.019,.02*s),.002,SHADE),
                      (p+v(0,.01,.018*s),.005,OCHRE),(q+Z*.009*s,.002,OLIVE)],7,FLESH)
    p = h+v(.074,-.048,-.047*s)
    sweep(m,grip,[(h+v(.021,-.006),.022,OLIVE),(h+v(.047,-.019,-.017*s),.021,OCHRE),
                  (h+v(.07,-.025,-.03*s),.016,OLIVE),(p,.012,SHADE),
                  (p+v(-.011,-.012,-.009*s),.009,OCHRE)],10,FLESH,X)
    sweep(m,grip,[(p+.009*X,.007,'96684c'),(p,.01,'ab8a6a'),
                  (p+v(-.014,-.011,-.006*s),.006,'d7b490'),
                  (p+v(-.026,-.016,-.011*s),.001,IVORY)],12,CLOTH,Y)


def ironbeard(m, head, beard, c, guard):
    m.loft(beard,'74341b',[(c+v(x,y),d,r,col) for x,y,d,r,col in (
        (.177,-.349,.011,.021,'552412'),(.176,-.32,.031,.035,'984017'),
        (.15,-.269,.051,.056,'8f3911'),(.151,-.218,.059,.077,'aa4515'),
        (.137,-.152,.073,.092,'a34116'),(.109,-.112,.069,.104,'c35c1f'),
        (.079,-.087,.072,.113,'77331c'),(.054,-.043,.061,.101,'542914'))],
        40,FUR,folds=.12)
    # Twisted locks tumble forward over the chest. Each braid has three
    # crossing strands pinched at a chased metal clasp.
    # Fine, uneven filaments fall over the structural locks. The channels
    # beneath them stay darker at the centre where the beard parts.
    pigments = ('71341a','a14a25','5c2814','ba602a','dc7838','80371a')
    for i in range(-73,74):
        f = i/73
        strand = []
        phase = i*1.46
        for j,(x,y,r) in enumerate(((.121,-.073,.099),(.163,-.093,.109),
                        (.186,-.126,.097),(.208,-.143,.082),(.214,-.169,.087),
                        (.223,-.189,.081),(.217,-.216,.079),(.208,-.242,.062),
                        (.209,-.26,.051),(.214,-.283,.042),(.201,-.32,.031),(.192,-.36,.02))):
            a = j/11
            p = c+v(x-.043*f*f+.004*sin(phase+j*.78)+.005*cos(6*f+j*.8),
                    y+.028*f*f+.017*a*sin(phase*3.85),
                    f*r+.004*cos(phase*.37+j*.8))
            strand.append((p,.00015+.0037*(1-a**4),pigments[i%6]))
        sweep(m,beard,strand,5,FUR,Z)
    # The central plait emerges from beneath the moustache. Follow the
    # crossing locks with contrasting strands and a separate chased ring.
    for i in range(3):
        path = []
        for j in range(31):
            a = j/30
            t = i*tau/3+2.6*tau*a
            r = .024-.013*a
            p = c+v(.179+.044*sin(a*2.35)+r*cos(2*t),-.123-.216*a,r*sin(t))
            path.append((p,.022-.012*a,pigments[1+i]))
        sweep(m,beard,path,10,FUR)
        for k in range(5):
            filament = [(p+w*.93*v(cos(k*1.24),0,sin(k*1.24)),.0025,pigments[(i+2*k)%6])
                        for p,w,_ in path]
            sweep(m,beard,filament,5,FUR,Z)
    if guard:
        section(m,beard,c+v(.218,-.301),[(-.019,.025,BRONZE),(-.016,.031,GOLD),
                      (-.011,.032,BRONZE),(.009,.032,GOLD),(.013,.035,EDGE),(.018,.029,GOLD)],24,METAL)
    for s in SIDES:
        # Moustache grows out of the lip and curls around the cheek to
        # join the sideburn, with copper and ash-grey strands interleaved.
        # Seat the whiskers in the cheek and upper lip with a dense bed of
        # shorter hairs, layered below the longer curling tips.
        for i in range(34):
            a = (i+.2)/34
            r = c+v(.105-.054*a*a,-.053+.021*a+.004*sin(i*1.6),.1*s*a)
            q = c+v(.141+.022*sin(3*a),-.092-.033*a+.007*cos(i),s*(.109*a+.008))
            sweep(m,beard,[(r,.003,pigments[i%6]),
                      (r*.68+q*.32+.004*Y,.005,pigments[(i+2)%6]),
                      (r*.26+q*.74,.006,pigments[i%6]),
                      (q,.001,pigments[(i+1)%6])],6,FUR,Z)
        # A low drape across the upper lip joins a second layer over the
        # cheek, climbing gently near the centre and falling at the ends.
        for i in range(106):
            t = i/105
            phase = i*1.71
            path = []
            for j in range(12):
                a = j/11
                z = (.003+.114*a+.006*sin(phase+a*6))*s
                x = .113+.041*sin(a*2.7)+.018*sin(t*3.1)+.004*cos(a*7+phase)
                y = -.082+.029*t-.051*a**1.8+.006*sin(phase+a*4)-.016*a*a*t
                path.append((c+v(x,y,z),.00024+.0038*(1-a**5),pigments[i%6]))
            sweep(m,beard,path,5,FUR,Y)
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
                path.append((p,.022-.012*f,('713317','96431f','b25323')[i]))
            sweep(m,beard,path,10,FUR)
            for k in range(5):
                theta = k*1.257+i*.59
                filament = [(p+w*.93*v(cos(theta),0,sin(theta)),.0026,pigments[(i+2*k)%6])
                            for p,w,_ in path]
                sweep(m,beard,filament,5,FUR,Z)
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
        # Three arched lames wrap the vamp and turn into the sole.
        # Overlap front to back so no strips of daylight appear at the toe.
        for i in range(3):
            start = len(m.xyz)
            for k,(x,height,paint) in enumerate((
                    (-.045,.92,IRON),(-.035,1,STEEL),(.021,1.04,'abbaca'),
                    (.026,1.04,DARK),(.029,1.08,GOLD),(.038,1.05,BRONZE),(.041,.95,IRON))):
                for a in np.linspace(-1.63,1.63,19):
                    width = .098-.002*i-(.037 if i==2 and k>=3 else 0)
                    arch = (.094-.013*i)*height
                    p = ankle+v(.082+.051*i+x-.014*(1-cos(a)), -.042+arch*cos(a),width*sin(a))
                    m.point(foot,p,paint,PLATE)
                if k:
                    a = start+19*(k-1)
                    for b in range(a,a+18):
                        m.tris.extend([(b,b+1,b+19),(b+1,b+20,b+19)])
        # A low toe wall closes the arch where the steel meets the sole.
        m.loft(foot,STEEL,[(ankle+v(x,y),d,r,col) for x,y,d,r,col in (
                       (.115,-.054,.111,.094,IRON),(.116,-.049,.113,.095,BRONZE),
                       (.116,-.043,.114,.096,GOLD),(.116,-.038,.112,.095,DARK),
                       (.115,-.017,.11,.093,STEEL),(.111,.004,.098,.086,STEEL),
                       (.104,.014,.082,.071,PALE))],26,PLATE,smooth=2)
        section(m,shin,ankle,[(.003,.091,DARK),(.009,.096,GOLD),(.018,.097,GOLD),
                              (.025,.093,DARK),(.033,.092,STEEL),(.094,.099,'b5c3d6'),
                              (.123,.109,STEEL),(.127,.112,GOLD),(.134,.112,BRONZE),
                              (.141,.097,IRON)],24,PLATE,d,Z)
        # Faceted, downward-pointed poleyn over the rolled shin guard.
        start = len(m.xyz)
        section(m,shin,knee+v(.061,-.018),[(-.056,.081,DARK),(-.024,.096,STEEL),
                      (.002,.097,GOLD),(.007,.093,GOLD),(.013,.086,IRON),
                      (.032,.069,STEEL),(.051,.042,STEEL),(.061,.009,PALE)],20,PLATE,X,Y)
        for p in m.xyz[start:]:
            p[1] -= .031*max(0,(knee[1]-.02-p[1])/.096)**2
            p[0] += .014*exp(-((p[2]-knee[2])/.019)**2)
        for h in SIDES:
            sweep(m,shin,[(ankle+v(.1,.014,.017*h),.003,BRONZE),
                          (ankle+v(.102,.063,.029*h),.004,GOLD),
                          (ankle+v(.093,.113,.057*h),.003,BRONZE)],6,METAL,X)
    else:
        section(m,shin,ankle,[(.097,.101,'493728'),(.106,.109,'766353'),
                              (.123,.11,'9a826b'),(.144,.104,'726356'),
                              (.148,.093,'514031')],28,FUR,d,Z,.054)
        for i in range(36):
            t = i*tau/36
            n = Z*cos(t)+np.cross(d,Z)*sin(t)
            p = ankle+.13*d+.103*n
            for j in range(3):
                w = .011 if j==0 else .006
                end = p-(.029+.013*sin(4*i+j))*d+n*(.013+.011*sin(i))+.013*sin(i+j)*np.cross(n,d)
                m.vane(shin,p+.024*d+.007*j*n,end,w,n,
                       '786250' if j==0 else '908474','b7a089' if i%2 else '625549',FUR,.9)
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
        # Binding stitched a little inboard of the cut edge. Both strips
        # share the same wavy profile to stay seated over the knee opening.
        welt = [m.xyz[start+n+i]+.002*v(cos(i*tau/(2*n)),0,s*sin(i*tau/(2*n)))
                for i in range(n)]
        sweep(m,0,[(p,.0034,trim) for p in welt],6,cloth,Y)
        for i in range(1,n-1):
            a = m.xyz[start+n*3+i]
            b = m.xyz[start+n*3+i+1]
            m.tube(0,GOLD if guard else 'a07a54',a,.34*a+.66*b,.0019,
                   n=5,finish=METAL if guard else LEATHER)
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
        compass(m,0,v(.221,.479),X,.046)
        m.loft(0,BLUE,[(v(.248,.216),.016,.023,BRONZE),(v(.248,.245),.011,.078,GOLD),
                         (v(.246,.26),.01,.082,BLUE),(v(.239,.335),.013,.079,BLUE),
                         (v(.208,.448),.012,.067,BLUE)],12,CLOTH,smooth=2)
        for s in SIDES:
            sweep(m,0,[(v(.249,.219,0),.005,GOLD),(v(.253,.25,.079*s),.007,BRONZE),
                       (v(.246,.331,.079*s),.007,GOLD),(v(.211,.444,.065*s),.006,GOLD)],8,METAL,X)
        compass(m,0,v(.256,.333),X,.066)
        for sign in SIDES:
            path = []
            for i,f in enumerate(np.linspace(0,1,39)):
                x = .255-.035*f*f
                z = sign*(.065-.012*f+.005*sin(f*12*tau))
                path.append((v(x,.263+.168*f,z),.0025,'e4b85c'))
            sweep(m,0,path,5,CLOTH,X)
        for s in SIDES:
            for i in range(3):
                p = v(.12,.314+i*.062,.167*s)
                start = len(m.xyz)
                m.loft(0,STEEL,[(p+v(x,y),w,r,col) for x,y,w,r,col in [
                    (.007,-.021,.097,.097,DARK),(.008,-.015,.101,.099,GOLD),
                    (.007,-.004,.101,.098,GOLD),(.004,.003,.097,.095,IRON),
                    (-.002,.019,.088,.092,STEEL),(-.019,.063,.078,.079,PALE)]],18,PLATE,smooth=2)
                for q in m.xyz[start:]:
                    amount = np.clip((p[1]+.051-q[1])/.061,0,1)
                    q[1] -= .024*amount*max(0,(q[0]-p[0])/.108)**3
                    q[2] += s*.014*amount
                for j in range(4):
                    a = j*.45+.05
                    normal = X*cos(a)+s*Z*sin(a)
                    q = p+.011*Y+.091*normal+.009*s*Z
                    m.tube(0,BRONZE,q,q+.007*normal,.005,.004,7,METAL)
    else:
        # Welted coat fronts and worn topstitching.
        for s in SIDES:
            path = [(v(.19+.045*f,.446-.149*f,(.012+.023*f)*s),.006,
                     '9c7959' if j%2 else '6b4936') for j,f in enumerate(np.linspace(0,1,13))]
            sweep(m,0,path,7,LEATHER,X)
        buckle(m,0,v(.215,.479),X,Z,.062,.04)
        m.loft(spine,BELT,[(v(.189,.515,-.057),.013,.051,BOOT),
                          (v(.204,.645,.03),.018,.054),(v(.166,.777,.134),.018,.055,'895742'),
                          (v(.073,.86,.212),.017,.053)],14,LEATHER,Y+Z,X,smooth=3)
        p = v(.166,.389,.166)
        m.loft(0,BOOT,[(p+v(0,h),r,w,col) for h,r,w,col in [
            (-.106,.037,.054,BOOT),(-.091,.058,.081,'70452a'),(-.063,.06,.085,'79523b'),
            (-.031,.057,.083,'5b321f'),(.006,.061,.084,BELT),(.027,.051,.081,BOOT),
            (.045,.028,.075,'835f40'),(.071,.018,.052,BOOT)]],18,LEATHER,Y,X+Z,smooth=2)
        # A separate flap over the bellows and a stitched keeper.
        outward = unit(X+Z)
        tangent = unit(X-Z)
        m.loft(0,BELT,[(p+outward*x+h*Y,w,d,col) for h,x,w,d,col in
               ((-.032,.058,.048,.009,BOOT),(-.029,.065,.067,.009,'986845'),
                (-.015,.063,.081,.013,'62412a'),(.009,.058,.084,.013,'845437'),
                (.034,.04,.077,.016,'875e42'),(.044,.018,.062,.014,BOOT))],16,LEATHER,Y,tangent)
        for sign in SIDES:
            for j in range(5):
                a = p+outward*(.078-.004*j)+tangent*sign*(.056+.004*j)+Y*(-.023+.011*j)
                m.tube(0,'bb936f',a,a+.007*Y,.0018,n=5,finish=LEATHER)
        buckle(m,0,p+.059*(X+Z)-.023*Y,X+Z,unit(X-Z),.024,.018)
    # Folded cape with a fur yoke. Vary length and rake across each row
    # rather than distributing the locks in concentric circles.
    start = len(m.xyz)
    n = 68
    for j,f in enumerate((0,.009,.017,.024,.064,.071,.082,.095,.13,.19,.27,.39,.56,.68,.77,.89,1)):
        for i in range(n):
            t = i*tau/n
            h = .142+.697*f+(.029*cos(3*t)+.02*sin(7*t)+.009*cos(11*t))*(1-f)
            fold = .038*cos(6*t+.91*f)+.018*sin(11*t+1.3*f)+.011*cos(15*t-.72*f)
            x = -.298+.21*f+.083*cos(t)+fold*(1-.78*f)
            z = -(.321-.117*f)*sin(t)
            if guard:
                col = GOLD if j in (1,2,5,6) else ('192b61' if fold>.017 else coat)
                if j in (3,4):
                    col = '95632d' if i%2==j%2 else '30447a'
            else:
                col = '53483f' if j<2 or fold>.028 else '796c61'
            m.point(blend(cape,spine,f**5),v(x,h,z),col,CLOTH if guard else FUR)
        if j:
            m.join(start+n*(j-1),n)
    # Fold the edge back onto the lining to avoid exposing the reverse
    # side of the cloak behind the boots.
    hem = [m.xyz[start+i] for i in range(n)]
    loop(m,cape,hem,.0045,BRONZE if guard else '645548',cloth,n=6)
    if guard:
        # Chain stitch follows the folds in the gold-on-blue cloak hem.
        for j in (3,4):
            path = [m.xyz[start+n*(j+i%2 if j==3 else j-i%2)+i] for i in range(n)]
            loop(m,cape,path,.0034,GOLD,METAL,n=4)
    else:
        for i in range(20,49):
            a = m.xyz[start+n*8+i]
            b = m.xyz[start+i]
            for j in range(3):
                m.vane(cape,a,b+v(-.017,-.015+.025*sin(i+j),.009*(j-1)),
                       .012,-X,'53483f','998975',FUR,1.08)
    m.vane(cape,v(-.192,.791),v(-.368,.215,.022),.078,-X,BLUE,'385dca',TEAM,.23)
    m.loft(spine,'70655b',[(v(-.092,.751),.162,.333,'65544a'),
                     (v(-.063,.842),.207,.307,'998376'),
                     (v(-.034,.904),.194,.25,'bfaf96'),
                     (v(-.037,.95),.118,.155)],36,FUR,folds=.078,smooth=3)
    for s in SIDES:
        for j in range(9):
            f = j/8
            for i in range(9):
                x = .156-.333*f+.016*sin(i*7+j)
                t = i/8
                p = v(x,.901-.058*t+.012*sin(i*2)+.052*sin(f*3.1),.124*s)
                q = v(x-.083,.855-.061*t-.066*f,
                      (.235+.078*t+.059*sin(f*3.1)-.117*f*f)*s)
                sweep(m,spine,[(p,.016,'786659'),
                      (p*.61+q*.39+v(.007,.036,.027*s),.028,'aba191'),
                      (p*.28+q*.72+v(-.004,.037,.021*s),.017,'817769'),
                      (q,.007,'9c9284'),(q+v(-.052,-.014-.028*sin(i+j),.013*s),.001,'534c46')],
                      6,FUR,X)
        # Vary the length and lay of the outer tufts of the yoke.
        for i in range(68):
            f = i/67
            t = .5+.5*cos(i*2.86)
            x = .156-.333*f+.016*sin(i*7)
            p = v(x,.908-.029*t+.052*sin(f*3.1),.124*s)
            q = v(x-.079,.846-.067*t-.071*f,
                  (.235+.078*t+.059*sin(f*3.1)-.117*f*f)*s)
            path = []
            for k in range(6):
                a = k/5
                pt = p*(1-a)+q*a+v(.015*sin(i+a*5)-.046*a**3,
                                    .061*sin(3*a)+.019*a*sin(i*1.73),s*.039*sin(3*a))
                path.append((pt,.0003+.006*(1-a**3),('736453','928373','bba690','685a50')[i%4]))
            sweep(m,spine,path,4,FUR,X)
            # Fine ends crossing the broad locks break up the collar edge.
            for j in range(2):
                a = path[2][0]+.007*j*Y
                b = path[-1][0]+v(-.036+.02*sin(i+j),-.039+.035*cos(i*3.1+j),s*.018)
                m.vane(spine,a,b,.005+.004*cos(i+j),Y+.63*s*Z,
                       '544c41' if j else 'bcb4a7','81766b',FUR,.8)
        p = v(.16,.84,.194*s)
        normal = unit(X+.58*s*Z)
        section(m,spine,p,[(0,.044,IRON),(.009,.051,trim),(.016,.049,trim),
                (.023,.041,BRONZE if guard else '75665a')],24,METAL,normal,Y)
        if guard:
            compass(m,spine,p+.024*normal,normal,.042)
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
        for i in range(3):
            p = hub+v(0,-.153+.054*i,.031*s)
            r = .119+.013*i
            for j in range(7):
                t = 2.9*j/6
                n = X*cos(t)+s*Z*sin(t)
                a = p+.028*Y+(r-.012)*n
                m.tube(upper,BRONZE,a,a+.011*n,.006,.004,7,METAL)
        p = hub+.107*s*Z
        section(m,upper,p,[(0,.076,IRON),(.016,.079,GOLD),(.024,.068,BRONZE),
                (.03,.064,STEEL),(.043,.047,PALE)],16,PLATE,s*Z,X)
        compass(m,upper,p+.045*s*Z,s*Z,.047)
    else:
        for i in range(24):
            t = i*tau/24
            normal = X*cos(t)+s*Z*sin(t)
            p = hub+.14*normal
            q = hub-.065*Y+.132*normal
            m.tube(upper,'a57e59',p-.051*Y,q,.002,n=5,finish=LEATHER)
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
    for i in range(7):
        a = i*tau/7
        u = unit(np.cross(axis,Z))
        n = cos(a)*u+sin(a)*np.cross(axis,u)
        p = elbow+.285*length*axis+.092*n
        q = elbow+.706*length*axis+.076*n
        sweep(m,fore,[(p,.002,trim),(.53*p+.47*q+.002*n,.003,metal if guard else '956a4b'),
                      (q,.002,trim)],6,mat,n)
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
    # Continuous leather grip with an overlapping helical seam.
    m.tube(grip,BELT,h-.302*axis,h-.071*axis,.021,.022,18,LEATHER)
    sweep(m,grip,[(h-(.077+.222*f)*axis+.021*(Z*cos(11*tau*f)+edge*sin(11*tau*f)),
                   .0026,'966640') for f in np.linspace(0,1,132)],5,LEATHER,axis)
    for k in range(2):
        section(m,grip,h-(.079+.217*k)*axis,[(-.006,.022,BOOT),
                (-.004,.024,GOLD if guard else IRON),(.003,.024,BRONZE if guard else STEEL),
                (.006,.021,BOOT)],14,METAL,axis,Z)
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
            p = tip+axis*(.153*t-.022)
            outer = .179-.032*t*t+.004*t
            inner = .017+.105*t*t+.017*t**4+.004*t
            rows.append((p,inner,outer))
            for f,z,col in ((0,-.011,IRON),(.04,-.023,PALE),(.12,-.024,IRON),(.19,-.025,STEEL),
                    (.69,-.023,IRON),(.74,-.023,STEEL),(.82,-.017,PALE),(1,0,'fbf9ed'),
                    (.82,.017,PALE),(.74,.023,STEEL),(.69,.023,IRON),
                    (.19,.025,STEEL),(.12,.024,IRON),(.04,.023,PALE),(0,.011,IRON)):
                m.point(grip,p+edge*(inner+f*(outer-inner))+Z*z*(.82-.51*t**4),col,PLATE)
            if j:
                m.join(start+15*(j-1),15)
        end = start+15*32
        for i in range(1,14):
            m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
        m.tris[surface:] = [t[::-1] for t in m.tris[surface:]]
        for s in SIDES:
            for stripe,paint in ((.188,PALE),(.641,DARK),(.694,PALE)):
                sweep(m,grip,[(p+edge*(a+stripe*(b-a))+.0245*(.82-.51*((i-16)/16)**4)*s*Z,
                               .00155,paint) for i,(p,a,b) in enumerate(rows)],5,METAL,Z)
            # Hammer-stamped lozenges between two polished rails.
            for i in range(4,29,2):
                p,a,b = rows[i]
                q = p+edge*(a+.43*(b-a))+.025*(.82-.51*((i-16)/16)**4)*s*Z
                m.vane(grip,q-.009*axis,q+.009*axis,.081*(b-a),s*Z,
                       DARK,'80909e',PLATE,.21)
            compass(m,grip,tip+.045*Z*s,s*Z,.033)
    else:
        # A forged octagonal hammer with peened striking plates.
        start = len(m.xyz)
        for i,(t,w,col) in enumerate([(-.149,.056,'9a8d80'),(-.148,.069,PALE),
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
        for sign in SIDES:
            for k in SIDES:
                # The peened rims stand proud of the dark, heat-scaled web.
                p = tip+sign*.076*Z+k*.061*axis
                sweep(m,grip,[(p+t*edge,w,col) for t,w,col in
                              ((-.14,.001,IRON),(-.109,.0025,STEEL),(.092,.0025,'ac9784'),
                               (.129,.001,IRON))],6,METAL,Z)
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
    compass(m,grip,c+.019*facing,facing,.149)
    # Fitted corner plates follow the dished face. Their outer borders
    # disappear under the rolled rim, keeping the inlay flush at profile.
    for sign in SIDES:
        def fit(x,y):
            return c+side*(sign*x)+Y*y+facing*(.012-.87*x*x)
        for corners in (((.061,.258),(.144,.233),(.154,.143)),
                        ((.024,-.276),(.091,-.211),(.081,-.147))):
            a,b,d = [fit(*pt) for pt in corners]
            o = (a+b+d)/3+.001*facing
            loop(m,grip,[a,b,d],.005,GOLD,METAL,facing,6)
            for x,y in ((a,b),(b,d),(d,a)):
                p,q = x*.44+o*.56,y*.44+o*.56
                sweep(m,grip,[(p,.002,BRONZE),(.5*(p+q)+.004*facing,.004,GOLD),
                              (q,.002,EDGE)],6,METAL,facing)
            m.tube(grip,GOLD,o,o+.006*facing,.007,.004,9,METAL)
