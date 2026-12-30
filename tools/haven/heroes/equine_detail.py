"""Fit the long stride, harness and flowing locks of the living mounts."""
from math import sin, cos, tau

import numpy as np

from roster.necro_sculpt import ball, curve
from skin import EDGE, FUR, GOLD, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v


def _stride(m, bones, s, front, coat, deer, knight):
    """One continuous surface from shoulder to pastern. Bend at the carpus."""
    limb = bones[('Foreleg' if front else 'Haunch')+('_R' if s>0 else '_L')]
    foot = bones[('Hoof' if front else 'Hock')+('_R' if s>0 else '_L')]
    raised = front and s < 0 and not deer
    depth = (.088 if deer else .112)*s
    hip = v(.214 if front else -.302, .582 if knight else .541, depth)
    if raised:
        knee, ankle = v(.474,.357,depth), v(.494,.19,depth)
    elif front and deer:
        knee = v(.253-.056*s,.304,depth)
        ankle = v(.197-.108*s,.084,depth)
    elif front:
        knee = v(.231-.066*s,.286,depth)
        ankle = v(.263-.113*s,.101,depth)
    else:
        knee = v(-.401+.07*s,.271,depth)
        ankle = v(-.399+.174*s,.096,depth)
    for bone, center in ((limb,hip),(foot,knee)):
        name, parent, _ = m.joints[bone]
        m.joints[bone] = name,parent,center
    scale = .818 if deer else 1.11 if knight else 1.026
    # Long pastern, rounded fetlock, recessed cannon between knee and heel.
    base = ankle+v(-.061,-.066,0) if raised else ankle+v(.047,-ankle[1],0)
    upper = hip+v(-.022,.135,-.051*s)
    mid = .5*knee+.5*hip+(.049 if not front else -.022)*X
    heel = base+v(.034,.031) if raised else base+v(-.019,.044)
    cannon = knee-ankle
    flex = .005 if front else -.005
    rings = [(heel,.03,.026),(.61*heel+.39*ankle,.031,.027),
             (ankle-.012*Y,.038,.032),(ankle+.004*Y,.039,.033),
             (ankle+.19*cannon,.032,.028), (ankle+.47*cannon-.003*X,.03,.026),
             (ankle+.74*cannon,.032,.028), (knee-.021*Y,.04,.034),
             (knee+flex*X,.042,.035),(knee+.022*Y,.042,.037),
             (.59*knee+.41*mid,.053,.045),(mid,.069 if front else .083,.061),
             (.56*mid+.44*hip,.089 if front else .118,.075),
             (hip,.109 if front else .129,.084),
             (.62*hip+.38*upper,.106,.082),(upper-.026*Y,.072,.054),(upper,.021,.016)]
    start = len(m.xyz)
    m.loft(limb,coat,rings,32,FUR,smooth=6)
    pts = np.asarray(m.xyz[start:])
    grid = pts.reshape(-1,32,3)
    # Tilt each ring across its tendon. Distinct near and far flexors run
    # alongside a shallower groove over the shin and the hindquarter.
    centre = grid.mean(axis=1)
    axis = np.gradient(centre,axis=0)
    bend = np.clip(-np.arctan2(axis[:,0],axis[:,1]),-.89,.89)
    bend = np.convolve(np.pad(bend,9,mode='edge'),np.ones(19)/19,mode='valid')
    bend[:3] *= np.linspace(.1,1,3)
    a = tau*np.arange(32)[None,:]/32
    h = np.arange(len(centre))[:,None]/6
    ridge = .031*np.sin(4*a+.57*h)+.022*np.cos(3*a-.45*h)+.009*np.cos(7*a+.4*h)
    ridge += .037*np.exp(-((h-5)/2.3)**2)*np.cos(5*a+.11*h)
    ridge += .059*np.exp(-((h-11.9)/2)**2)*np.cos(3*a+.74*h)
    dx = (grid[:,:,0]-centre[:,0,None])*scale*(1+ridge)
    grid[:,:,0] = centre[:,0,None]+np.cos(bend[:,None])*dx
    grid[:,:,1] = centre[:,1,None]+np.sin(bend[:,None])*dx
    grid[:,:,2] = centre[:,2,None]+(grid[:,:,2]-centre[:,2,None])*scale*(1+ridge)
    m.xyz[start:] = list(pts)
    m.bones[start:] = [(foot,limb,0,0)]*len(pts)
    m.weights[start:] = [(1-t,t,0,0) for t in np.clip((pts[:,1]-knee[1]+.045)/.09,0,1)]
    dye = np.asarray(m.colours[start:])
    volume = .85+.08*np.cos(3*a+.26*h)+.036*np.sin(8*a-h)+1.2*ridge
    dye *= volume.reshape(-1,1)
    m.colours[start:] = list(dye)
    # Dark sole and flared horn wall rounding into a lighter coronet band.
    start = len(m.xyz)
    m.loft(foot,'887460',[(base+v(-.018*t,t*.051),r*scale,r*.79*scale,c)
           for t,r,c in ((0,.046,'30252a'),(.09,.048,'392e29'),(.15,.048,'7a6350'),
                         (.64,.042,'907664'),(.91,.037,'594538'),(1,.035,'473830'))],
           32,7,smooth=4)
    for i in range(start,len(m.xyz)):
        p = m.xyz[i]-base
        a = tau*(i-start)/32
        p[0] += .006*max(0.,cos(a))**2
        p[1] += .004*sin(a)**2
        m.colours[i] *= .88+.16*sin(a*7)+.09*cos(13*a)
        if raised:
            p = v(.04*p[0]+p[1],-p[0]+.04*p[1]+.008,p[2])
        m.xyz[i] = base+p
    for i in range(31):
        a = i*.122-1.83
        p = ankle+v(-.028*cos(a),.017,.026*sin(a))*scale
        q = heel+v(-.034*cos(a),.006,.032*sin(a))*scale
        curve(m,foot,[p,.65*p+.35*q-.008*X,.37*p+.63*q-.006*X,q-.009*Y*sin(i)**2],
              (2,4,3,.18),coat,FUR,n=6,smooth=3)


def _lock(m,bone,line,radii,hair,shade,phase):
    """Silky tapered lock with alternating highlights following the flow."""
    from skin import curved_sections
    from hair import _grid
    path = curved_sections([(p,r*.001,r*.001) for p,r in zip(line,radii)],5,hair)
    centres = np.array([p[0] for p in path])
    r = np.array([p[1] for p in path])[:,None]
    tangent = np.gradient(centres,axis=0)
    tangent /= np.maximum(np.linalg.norm(tangent,axis=1,keepdims=True),1e-8)
    u = np.cross(tangent,Z)
    u /= np.maximum(np.linalg.norm(u,axis=1,keepdims=True),1e-8)
    w = np.cross(tangent,u)
    t = np.linspace(0,1,len(path))[:,None]
    twist=.48*np.sin(phase+4*t)+.18*np.cos(phase-6*t)
    u,w = u*np.cos(twist)+w*np.sin(twist),w*np.cos(twist)-u*np.sin(twist)
    a = tau*np.arange(10)[None,:]/10+.15*np.sin(phase+t*6)
    points = centres[:,None,:]+u[:,None,:]*(r*np.cos(a))[:,:,None]
    points += w[:,None,:]*(r*.72*np.sin(a))[:,:,None]
    vein = .34+.12*np.sin(phase+2*a)+.19*np.sin(phase+4*a)+.15*np.cos(phase+7*t)
    paint = colour(hair)*(1-vein[:,:,None])+colour(shade)*vein[:,:,None]
    paint *= (.88+.125*np.sin(phase+9*t+2*a)+.1*np.cos(phase*3.1))[...,None]
    # A tiny diameter is enough for the final cut, but must still span
    # several distinct vertices after skinning and LOD reduction.
    points[-1]=centres[-1]+(points[-1]-centres[-1])*max(1,.00038/max(r[-1,0],.00001))
    _grid(m,bone,points,paint.clip(0,1))


def _brush(m,tail,hair,shade,knight):
    """Twelve loose waves. Each has a different sweep, length and curl."""
    root = v(-.452,.681 if knight else .629)
    for group in range(12):
        a = group*2.39996
        wind = .084*cos(a*2.27)
        length = .46+.06*cos(a)+(.083 if knight else 0)
        for i in range(6):
            phase = i*2.4+.49*group
            side = .062*sin(a)+.019*sin(phase)
            path = []
            for t in np.linspace(0,1,12):
                wave = .044*sin(13*t+1.53*cos(a))+.016*cos(17*t+phase)
                spread = .064*cos(a)+.013*cos(phase)
                x = -.402*t**.64+(.092+wind)*t**3
                x += (wave+spread)*sin(2.84*t)+.072*t**4*sin(a)
                y = .076*sin(tau*t)*(1-t)**2-length*t**1.42
                y += (.027*cos(a)+.017*cos(phase))*t+.026*sin(14*t+cos(a))*t**2
                z = side*(.39+.78*sin(2.55*t))+.018*sin(9*t+phase)
                path.append(root+v(x,y,z))
            radii = [w*(.72+.24*sin(phase)) for w in (25,29,30,29,25,22,18,14,9,5,2,.4)]
            _lock(m,tail,path,radii,hair if i else shade,shade if i else hair,phase)
            if i>=3:
                wisps = [p+v(.014*cos(phase+.49*j),.005,.014*sin(phase+.45*j))
                         for j,p in enumerate(path)]
                curve(m,tail,wisps,(1,2,2,2,1.8,2,1.7,1.6,1.2,1,.6,.1),
                      shade if i==3 else hair,FUR,n=5,smooth=4)


def _moon_doe(m,bones):
    """Short brow, arched cheek, fine mandible and a soft, dark rhinarium."""
    h=bones['Rein_C']
    jaw=bones['Jaw_C']
    pearl='fbf4e7'
    moon='bec8e5'
    blue='8287a6'
    start=len(m.xyz)
    m.loft(h,moon,[(v(x,y),ry,rz) for x,y,ry,rz in (
        (.427,1.059,.028,.027),(.455,1.061,.058,.053),(.502,1.063,.078,.073),
        (.543,1.052,.08,.075),(.577,1.049,.07,.07),(.607,1.037,.053,.052),
        (.645,1.019,.037,.039),(.68,1.006,.029,.03),(.703,1.002,.021,.024),
        (.713,1.003,.009,.014))],44,FUR,X,Y,smooth=6)
    p=np.asarray(m.xyz[start:])
    x,y,z=p.T
    cheek=np.exp(-((x-.552)/.042)**2-((y-1.026)/.037)**2)
    orbit=np.exp(-((x-.577)/.027)**2-((y-1.065)/.016)**2)
    z*=1+.105*cheek-.104*orbit
    pale=np.clip((1.057-y)*17+np.exp(-((y-1.081)/.009)**2)*.82,0,1)
    paint=colour(moon)+pale[:,None]*(colour(pearl)-colour(moon))
    m.colours[start:]=list(paint*(1-.59*orbit-.16*cheek)[:,None])
    m.xyz[start:]=list(p)
    m.loft(jaw,pearl,[(v(x,y),w,d) for x,y,w,d in (
        (.486,1.023,.024,.027),(.524,1.012,.042,.053),(.566,1.003,.03,.046),
        (.646,.986,.014,.026),(.69,.979,.013,.024),(.706,.984,.008,.016))],
        32,FUR,X,Y,smooth=5)
    ball(m,h,v(.704,1.008),(.017,.014,.024),'463740',FUR,26,16)
    for s in SIDES:
        pupil=v(.579,1.066,.062*s)
        ball(m,h,pupil,(.021,.013,.01),'342735',FUR,22,12)
        ball(m,h,pupil+v(.003,.001,.005*s),(.013,.011,.008),'151520',FUR,18,12)
        ball(m,h,pupil+v(.008,.004,.012*s),(.0027,.0024,.002),pearl,LIGHT,10,7)
        for dy,dye in ((.002,'4a3b46'),(.007,pearl)):
            path=[pupil+v(x,y+dy,s*z) for x,y,z in
                  [(-.03,.01,.005),(-.012,.012,.008),(.004,.01,.01),(.016,0,.005),(.029,-.014,-.006)]]
            curve(m,h,path,(1,4,4,3,1),dye,FUR,n=9,smooth=4)
        ball(m,h,v(.713,1.011,.016*s),(.007,.005,.006),'221a21',FUR,12,8)
        curve(m,jaw,[v(.647,.996,.029*s),v(.67,.989,.027*s),v(.694,.987,.023*s),
                     v(.708,.991,.009*s)],(1,1.8,1.7,.6),'684e4d',FUR,n=7,smooth=4)
        # A cupped pinna opening forward catches the reflected sky light.
        root=v(.477,1.084,.055*s)
        delta=v(-.142,.092,.098*s)
        width=unit(np.cross(unit(delta),unit(X+s*Z)))*s
        normal=unit(np.cross(width,delta))*s
        for j in range(27):
            t=j/26
            start=len(m.xyz)
            for i in range(24):
                a=tau*i/24
                q=-sin(a)*s
                r=.004*(1-t)+.043*sin(3.13*t)**.83
                p=root+t*delta+width*(r*cos(a))+normal*(r*(.64*cos(a)**2+.21*q))
                dye=moon if q<0 else pearl if q<.55 else 'c8bac2' if t>.35 else blue
                m.point(h,p,dye,FUR)
            if j:
                m.join(start-24,24)
        # Branching ivory crescents with the tips turned in.
        tine=[v(.529,1.113,.034*s),v(.508,1.151,.048*s),v(.478,1.179,.083*s),
              v(.474,1.212,.092*s),v(.501,1.248,.064*s),v(.525,1.261,.039*s)]
        curve(m,h,tine,(16,15,13,9,5,.8),'eddbc3',METAL,n=20,smooth=6)
        curve(m,h,[tine[1],tine[2]+v(-.026,-.006,.026*s),
              v(.438,1.191,.12*s),v(.439,1.214,.112*s)],(8,7,5,.5),pearl,METAL,n=11,smooth=6)
    line=[v(.586+.013*cos(a)-.004*sin(a)**2,1.116-.015*cos(a),.025*sin(a))
          for a in np.linspace(-2.2,2.2,23)]
    curve(m,h,line,[.5+6*sin(3.14*i/22) for i in range(23)],'ffe8ac',LIGHT,n=9,smooth=1)


def living(m, kind, retain):
    bones = {joint[0]:i for i,joint in enumerate(m.joints)}
    deer, knight = kind=='doe',kind=='champion'
    coat = {'doe':'dedff3','spirit':'acbff7','dapple':'ada9aa'}.get(kind,'fffcfa')
    hair,shade = {'dapple':('554e51','90888a'),'spirit':('ffffff','dee8ff')}.get(kind,('fffdf8','e9ded1'))
    replace = [i for name,i in bones.items() if name.split('_')[0] in
               ('Foreleg','Haunch','Hoof','Hock','Tail','Ram')]
    owner = np.asarray(m.bones)[:,0]
    keep = ~np.isin(owner,replace)
    if knight:
        # The fitted steel replaces all of the mail and hide under the visor.
        keep &= owner!=bones['Neck_C']
    if deer:
        # Only the barrel precedes the four legs. Remove the combat doe's
        # body-bound streamers alongside its tail and mane.
        keep &= (owner!=0)|(np.arange(len(owner))<np.flatnonzero(owner!=0)[0])
        keep &= ~np.isin(owner,[bones['Rein_C'],bones['Jaw_C']])
    retain(m,keep)
    for s in SIDES:
        for front in (False,True):
            _stride(m,bones,s,front,coat,deer,knight)
    tail = bones['Tail_C']
    if deer:
        for i in range(16):
            s = sin(2.4*i)
            _lock(m,tail,[v(-.34,.597),v(-.449,.618,.028*s),
                   v(-.531,.666,.032*s),v(-.555,.743+.024*s,.021*s)],
                   [19,26,16,.3],'e2e4fa','a7b2c8',i)
    else:
        _brush(m,tail,hair,shade,knight)
    neck = bones['Neck_C' if knight else 'Ram_C']
    # Refine the orbit and tuck the cheek just behind it. Rotate the nasal
    # bridge slightly downwards, raising the poll into the arch of the neck.
    ids = np.asarray(m.bones)[:,0]
    selected = (ids==bones['Rein_C'])|(ids==bones.get('Jaw_C',-1))
    p = np.asarray(m.xyz)[selected]
    if not knight:
        x,y,z = p.T
        cheek = np.exp(-((x-.538)/.053)**2-((y-.918)/.058)**2)
        z *= 1-.17*cheek
        center = v(.586,.991,.055) if deer else v(.592,.969,.082)
        influence = np.exp(-((x-center[0])/.043)**4-((y-center[1])/.035)**4)
        x -= .22*(x-center[0])*influence
        y -= .34*(y-center[1])*influence
        z *= 1-.066*influence
        ridge = np.exp(-((x-.657)/.063)**2-((y-.911)/.067)**2)
        z *= 1-.088*ridge
        y -= .011*ridge
        if not deer:
            # Broaden the soft nasal tissue and carry the upper lip forward
            # while retaining the folded nostril rim above the lower lip.
            nose = np.clip((x-.692)/.04,0,1)
            x -= .009*nose
            z *= 1-.17*nose
        else:
            x -= .011*np.clip((x-.675)/.026,0,1)
    elevation = .058 if knight else .089
    def lift(xyz):
        dx,dy = xyz.T[0]-.56,xyz.T[1]-.91
        pitch = .128 if knight else .204
        return xyz+np.stack((pitch*dy,elevation-pitch*dx,0*dx),axis=-1)
    points = np.asarray(m.xyz)
    points[selected] = lift(p)
    m.xyz = list(points)
    for b in ('Rein_C','Jaw_C'):
        if b in bones:
            label,parent,pivot = m.joints[bones[b]]
            m.joints[bones[b]] = label,parent,lift(pivot)
    if not knight:
        # A forelock over the poll and narrow strands curling around the ear.
        skull = bones['Rein_C']
        if deer:
            _moon_doe(m,bones)
        else:
            muzzle = v(.722,.854)
            ball(m,skull,muzzle,(.051,.045,.055),'62575b',FUR,32,18)
            for s in SIDES:
                pit = muzzle+v(.02,.002,.048*s)
                ball(m,skull,pit,(.013,.018,.007),'201a24',FUR,18,12)
                curve(m,skull,[pit+d for d in (v(-.015,.002),v(-.008,.015,.006*s),
                      v(.008,.015,.005*s),v(.014,.004,-.003*s))],
                      (2,4,4,1),'897a76',FUR,n=9,smooth=4)
            for i in range(25):
                a = i*2.39
                side = sin(a)
                root = v(.51,1.094,.018*side)
                _lock(m,skull,[root,root+v(.029,.032,.014*side),
                      root+v(.063,.027,.039*side),
                      root+v(.096,.002,.048*side),
                      root+v(.117+.007*cos(a),-.029+.024*cos(a),.039*side)],
                      (9,12,10,7,.2),hair,shade,a)
        w = .739 if deer else .91
        start=len(m.xyz)
        m.loft(neck,coat,[(v(x,y),rx*w,rz*w) for x,y,rx,rz in
            ((.237,.461,.107,.099),(.262,.556,.172,.143),(.273,.635,.18,.15),
             (.297,.73,.154,.125),(.331,.826,.129,.104),(.378,.928,.126,.092),
             (.448,.999,.117,.086),(.505,1.029,.092,.073),(.537,1.04,.066,.048))],
             56,FUR,smooth=8)
        grid=np.asarray(m.xyz[start:]).reshape(-1,56,3)
        theta=-tau*np.arange(56)/56
        t=np.linspace(0,1,len(grid))[:,None]
        if deer:
            grid[:,:,0] -= .046*np.sin(3.14159*t)**2
            grid[:,:,2] *= 1+.08*np.sin(tau*t)
        cords=np.cos(6*theta+3*t)+.47*np.sin(10*theta+5*t)
        grid[:,:,2]*=1+.016*cords
        m.xyz[start:]=list(grid.reshape(-1,3))
        pigment=np.asarray(m.colours[start:])
        pigment*= (.94+.058*cords+.093*np.cos(theta-2*t)).reshape(-1,1)
        m.colours[start:]=list(pigment.clip(0,1))
        if deer:
            for s in SIDES:
                for off in (-.41,.2,.77):
                    line=[]
                    for j in range(10,48):
                        a=1.6+off+.39*sin(j*.1+off)
                        u=(-s*a*56/tau)%56
                        i=int(u)
                        p=grid[j,i]+(u-i)*(grid[j,(i+1)%56]-grid[j,i])
                        line.append(p+.001*v(cos(a),0,s*sin(a)))
                    dye='ffdda3'
                    curve(m,neck,line,[.2+.95*sin(3.14*i/37) for i in range(38)],
                          dye,LIGHT,n=6,smooth=1)
                    for j in range(3,36,6):
                        ball(m,neck,line[j],(.003,.004,.003),dye,LIGHT,9,6)
    if not deer:
        # A continuous undercoat follows the crest below the individual locks.
        if not knight:
            curve(m,neck,[v(.528,1.057),v(.428,1.038),v(.307,.985),
                          v(.232,.908),v(.164,.816),v(.098,.744),v(.06,.704)],
                  (32,61,63,59,48,38,5),hair,FUR,n=24,smooth=6)
        for i in range(45):
            t = i/44
            a = i*2.399
            p = v(.49-.307*t,1.045-.291*t**1.45)+(.081*Y if knight else 0)
            if knight:
                p += v(-.052+.045*t,.016-.02*t)
            for s in SIDES:
                reach = (.098 if knight else .152)+.038*cos(a)
                z = (.043 if knight else .097)+.026*sin(a)
                height=(.039 if knight else .066)+.022*cos(a)
            _lock(m,neck,[p+.016*s*Z,p+v(-.045,height,.028*s),
                      p+v(-.085+.018*sin(a),.032+.026*sin(a),.064*s),
                      p+v(-.111+.021*sin(a),-.035,z*.88*s),
                      p+v(-reach,-.079+.019*cos(a),z*.97*s),
                      p+v(-reach-.025+.038*cos(a),-.152+.048*sin(a),z*s)],
                      [18,19,15,11,5,.3],hair if i%7 else shade,shade,a)
    if kind=='dapple':
        pts = np.asarray(m.xyz)
        x,y,z = pts.T
        patch = np.cos(105*x+2*np.sin(47*y)+2*np.sin(31*z))*np.cos(92*y+4*np.sin(23*x))
        dye = np.asarray(m.colours)
        fur = np.asarray(m.finish)[:,0]==FUR
        dye[fur] *= (.81+.64*patch[fur]**2+.23*np.sin(13*y[fur]+11*x[fur]))[:,None]
        m.colours = list(np.minimum(dye,1))


def saddle_cloth(m,deer):
    """Split, gold-edged panels with raised branch embroidery."""
    for s in SIDES:
        for i in range(2):
            x = -.216+.119*i
            root = v(x,.69,.083*s)
            z = (.16 if deer else .214)+.017*i
            path = [root,v(x-.022,.643,(z-.028)*s),v(x-.048,.54,z*s),
                    v(x-.105,.466,(z+.01)*s),v(x-.161,.411,(z+.016)*s)]
            from skin import curved_sections
            rows = curved_sections([(p,r,.009) for p,r in
                                    zip(path,[.082,.095,.082,.059,.002])],12,'254a43')
            def surface(j,u):
                p,w,r,_ = rows[j]
                return p+u*w*X+s*Z*(r*(1-u*u)+.003*cos(8*u+.15*j))
            for j in range(len(rows)):
                start = len(m.xyz)
                for k in range(41):
                    d = min(k,40-k)
                    shade = {0:'80552b',1:'d7a75d',2:'c58c3e',3:'193333',4:'b19664'}.get(d,'244f48')
                    m.point(0,surface(j,k/20-1),shade,0)
                    if j and k:
                        b = start+k
                        faces = [(b-42,b-1,b),(b-42,b,b-41)]
                        m.tris.extend(faces if s>0 else [f[::-1] for f in faces])
            stem = [surface(j,0)+.002*s*Z for j in range(8,48)]
            curve(m,0,stem,2,'d1a256',METAL,n=7,smooth=1)
            for k in SIDES:
                # The rolled gold wire sits on top of a single woven surface.
                edge=[surface(j,k*.92)+.002*s*Z for j in range(len(rows))]
                curve(m,0,edge,1.8,'ca9e54',METAL,n=7,smooth=1)
                for j in (13,24,34):
                    leaf = [surface(j+q,k*.68*sin(q*.173))+.002*s*Z for q in range(10)]
                    curve(m,0,leaf,[.7+3*sin(tau*q/18) for q in range(10)],
                          'e0bd7d',METAL,n=8,smooth=1)
