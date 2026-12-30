"""Fit the combat bestiary to a common riding scale, preserving the limb rigs."""
import numpy as np

from generate import model
from skin import BELT, BRONZE, CLOTH, FUR, GOLD, IVORY, LIGHT, METAL, SIDES, TEAM, X, Y, Z, colour, v
from roster.drake import scute, spline
from mount_scales import refit_dragonyte
from roster.swamp_hide import lock
from wild_bull import bull


def _unseat(m):
    """The Raider rig appends its humanoid subtree after the mount joints."""
    split = next(i for i, (name, _, _) in enumerate(m.joints) if name == 'Rider_C')
    assert all(parent >= split for _, parent, _ in m.joints[split+1:])
    horse = np.asarray(m.bones).max(axis=1) < split
    # The original boots and stirrups were authored after the rider's
    # plume, but bound to the root. Drop the whole set, including trim.
    plume = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Plume_C')
    horse[np.flatnonzero(np.asarray(m.bones)[:,0]==plume)[0]:] = False
    names = np.array([n.split('_')[0] for n,_,_ in m.joints])[np.asarray(m.bones)[:,0]]
    # The painted mounts are two-legged, with the girth visible below the ribs.
    horse &= names != 'Arm'
    # Replace the stock neck straps rather than leaving them buried beneath
    # the new gorget at rest and poking out as the neck turns.
    finish = np.array([f[0] for f in m.finish])
    horse &= ~((names=='Neck') & (finish==7))
    x,y,z = np.asarray(m.xyz).T
    # Discard the raider's second stirrup and the disconnected forehead
    # plates. The hero carries a custom articulated brow over the same skull.
    horse &= ~((names=='Body') & ((finish==METAL) | (finish==7)) & (x>-.17))
    # Strip the two hoop stirrups and small hooked knee lames still attached
    # to the mount's body bone. Leave the long flank plates intact.
    triangles = np.asarray(m.tris)
    span = np.bincount(triangles.min(1),minlength=len(x))
    span -= np.bincount(triangles.max(1),minlength=len(x))
    begin = 0
    for stop in np.flatnonzero(np.cumsum(span)==0)+1:
        part = slice(begin,stop)
        if names[begin]=='Body' and finish[begin]==13 and np.min(abs(z[part]))>.215:
            if np.min(x[part])>-.144 and np.max(x[part])<.161:
                horse[part] = False
        begin = stop
    horse &= ~((names=='Skull') & ((finish==13)|(finish==TEAM)) & (y>.9))
    _retain(m,horse)
    m.joints = m.joints[:split]
    # Strip the arched brow cords after discarding all the old raider's
    # cross-linked tack. Each cord now has its own connected index range.
    triangles = np.asarray(m.tris)
    span = np.bincount(triangles.min(1),minlength=len(m.xyz))
    span -= np.bincount(triangles.max(1),minlength=len(m.xyz))
    keep = np.ones(len(m.xyz),dtype=bool)
    begin = 0
    for stop in np.flatnonzero(np.cumsum(span)==0)+1:
        x,y,z = m.xyz[begin]
        if (m.joints[m.bones[begin][0]][0]=='Skull_C' and m.finish[begin][0]==8
                and x>.45 and y>.97 and abs(z)<.025):
            part = slice(begin,stop)
            if np.ptp(np.asarray(m.xyz[part])[:,0])>.09:
                keep[part] = False
        begin = stop
    _retain(m,keep)


def _retain(m,horse):
    faces = np.asarray(m.tris)
    keep = horse[faces].all(axis=1)
    vertices, remap = np.unique(faces[keep].ravel(), return_inverse=True)
    m.tris = list(map(tuple, remap.reshape(-1, 3).tolist()))
    for key in ('xyz', 'bones', 'weights', 'colours', 'finish'):
        values = getattr(m, key)
        setattr(m, key, [values[i] for i in vertices])
    m._sections.clear()


def _raptor(m,elite):
    neck = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Neck_C')
    head = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Skull_C')
    # Full throat with a pale granular belly and jagged dorsal scutes.
    coat = '46394b' if elite else '675663'
    m.loft(neck,coat,[(v(.147,.399),.075,.092),(v(.187,.445),.143,.136),
           (v(.249,.512),.168,.166),(v(.283,.576),.168,.163),(v(.307,.649),.171,.149),
           (v(.333,.741),.161,.136),(v(.369,.844),.147,.126),
           (v(.445,.891),.112,.106)],36,8,Y,X,smooth=5)
    for j in range(8):
        y=.572+.03*j
        x=np.interp(y,[.576,.649,.741,.844],[.451,.478,.494,.516])
        spline(m,neck,'776463',[(v(x-.048,y+.039,-.091),.017),
               (v(x-.003,y,-.041),.021),(v(x+.006,y-.003),.021,'ab9687'),
               (v(x-.003,y,.041),.021),(v(x-.048,y+.039,.091),.017)],8,12,4)
    for s in SIDES:
        for i in range(9):
            p = v(.218+.028*i,.687+.034*i,.093*s)
            spline(m,neck,coat,[(p,.026),(p+v(-.057,.04,.021*s),.029),
                   (p+v(-.114,.062,.025*s),.002,'93848b')],8,12,4,Z,.52)
        # Wrap small alternating scales around the cheek side of the throat.
        for i in range(10):
            y=.496+i*.04
            x=np.interp(y,[.496,.576,.649,.741,.844],[.239,.283,.307,.333,.369])
            for j in range(5):
                a=.35*j+.16*(i%2)
                out=np.cos(a)*Z*s+np.sin(a)*X
                p=v(x,y)+out*(.167-.004*i+.016*np.sin(a))
                scute(m,neck,p+.018*Y,p-.044*Y-.01*X+.006*out,out,
                      .028,coat,'967e75' if j>=2 else '72617c',8)
    _collar(m, [(.014,.708,.128),(.096,.644,.178),(.183,.586,.181),
                (.292,.554,.189),(.393,.541,.145),(.442,.536,.072),(.454,.532,0)],
            'b4a191', '903288' if elite else '55424d')
    if not elite:
        return
    # Each overlapping shell follows the taper from cheek to nose, with
    # an inset hammered border and short swept wing over the temple.
    for i,(x,y,half) in enumerate(((.424,.944,.146),(.508,.963,.136),
                                  (.59,.947,.115),(.66,.912,.095))):
        r = 1-.105*i
        def point(t,a):
            return v(x+t*.071*r, y+.079*r*np.cos(a)-.026*t
                     +.016*(1-t)*np.cos(a)**3, half*np.sin(a)*(1-.12*t))
        for j,t in enumerate(np.linspace(-1,1,13)):
            for k,a in enumerate(np.linspace(-1.367,1.367,31)):
                tone='302537' if j==12 else '6b6376' if j<2 else '4e465c'
                m.point(head,point(t,a),tone,METAL)
                if j and k:
                    q=len(m.xyz)-1
                    m.tris.extend(((q-32,q-31,q-1),(q-31,q,q-1)))
        spline(m,head,'a69ba4',[(point(-1,a),.005) for a in np.linspace(-1.36,1.36,19)],
               METAL,8,2)
        for s in SIDES:
            p=point(-.49,1.31*s)
            spline(m,head,'554a60',[(p+.054*X,.007),(p,.02),(p-.053*X+.025*Y,.016),
                   (p-.133*X+.048*Y,.001,'aca2a7')],METAL,12,4,Y,.58)
            m.oval(head,'b9a799',p+.014*s*Z,(.008,.008,.006),10,METAL)


def _fit(m, scale, shape=None):
    # Keep Body_C on the workshop's fixed rotation centre. All distal pivots
    # undergo the same change of proportions as the geometry.
    vertices = len(m.xyz)
    points = np.vstack((m.xyz, [p for _, _, p in m.joints]))
    if shape:
        shape(*points.T)
    points *= scale
    points[:, 1] -= points[:vertices, 1].min()
    m.xyz = list(points[:vertices])
    for i, surface in enumerate(m.finish):
        if surface[0] == TEAM:
            m.colours[i] = colour(BELT)
    for i, (name, parent, _) in enumerate(m.joints[1:], 1):
        m.joints[i] = name, parent, points[vertices+i]


def _collar(m, path, metal, stone, cord=False):
    """Studded chest strap or paired ropes beneath the throat, with a central boss."""
    for s in SIDES:
        line = [v(x, y, z*s) for x, y, z in path]
        if not cord:
            spline(m,0,'513428',[(p,.023) for p in line],7,14,6,Y,.55)
        for offset in (-1, 1):
            if cord:
                # Twist the two strands around the direction of travel.
                centres = []
                for i,(a,b) in enumerate(zip(line,line[1:])):
                    axis = (b-a)/np.linalg.norm(b-a)
                    across = np.cross(axis,Y)
                    across /= np.linalg.norm(across)
                    for t in np.arange(12)/12:
                        angle = (i+t)*4*np.pi
                        centres.append(a+(b-a)*t+.009*offset*(
                            np.sin(angle)*across+np.cos(angle)*np.cross(across,axis)))
                centres.append(line[-1])
            else:
                centres = [p + Y*.017*offset+.006*s*Z for p in line]
            spline(m, 0, 'b88a5e' if cord else 'ad8867',
                   [(p, .011 if cord else .003) for p in centres],7,10,3,Y)
        for p in line[1:-1]:
            m.oval(0, metal, p+.011*s*Z, (.012, .012, .006), 10, METAL)
    p = line[-1]
    m.tube(0, metal, p-.011*X, p+.019*X, .047, .042, 24, METAL)
    m.oval(0, stone, p+.021*X, (.011, .031, .031), 24, METAL)


def _mantle(m,s,owl):
    """Reed-stitched swamp saddle throw under the stirrup, with shell charms."""
    z=s*Z
    def at(t,u):
        x=-.441+.422*u-.077*t
        y=.758-.359*t-.065*t*(1-u)
        depth=(.136+.221*np.sin(min(1,t*2.85)*1.54)+.009*np.cos(18*u)
               +(.054 if owl else 0))
        if owl:
            # Keep the rider's skirt on top of the blanket, behind the hand.
            depth -= .15*np.clip((.7-t)/.32,0,1)
        return v(x,y,s*depth)
    nx=43
    for i in range(25):
        for j in range(nx):
            u=j/(nx-1)
            shade='24302c' if np.cos(18*u)<0 else '35413a'
            m.point(0,at(i/24,u),shade,CLOTH)
        if i:
            for j in range(nx-1):
                a=len(m.xyz)-2*nx+j
                faces=[(a,a+1,a+nx),(a+1,a+nx+1,a+nx)]
                m.tris.extend(f if s<0 else f[::-1] for f in faces)
    for u in (0,.056,.944,1):
        spline(m,0,'b29455',[(at(t,u),.005) for t in np.linspace(0,1,16)],7,8,2)
    for t in (.925,1):
        spline(m,0,'c3a36a',[(at(t,u),.005) for u in np.linspace(0,1,24)],7,8,2)
    for i in range(32):
        p=at(1,(i+.5)/32)
        m.tube(0,'bb9558',p,p-(.044+.005*np.sin(i))*Y,.005,.003,8,7)
    for k in (-1,0,1):
        path=[]
        for t in np.linspace(0,1,12):
            p=at(.92-t*(.315-.078*abs(k)),.25+k*t*t*.14)+.006*z
            path.append((p,.004+.005*np.sin(t*np.pi)))
        spline(m,0,'cfa569',path,7,8,2)
    p=at(.793,.076)+.012*z
    m.oval(0,BRONZE,p,(.017,.017,.009),14,METAL)
    spline(m,0,IVORY,[(p,.005),(p-.027*Y,.008),(p-.044*Y,.014),
                      (p-.065*Y,.003)],7,12,4)


def _dragon(female):
    m = model('dragon-utopia', 'dragonyte', True)
    refit_dragonyte(m, female, _retain)
    # Keep the entire skull rigid while straightening the neck. Shorten the
    # backswept horns from the root to clear the rider's staff.
    skull = next(i for i, (name, _, _) in enumerate(m.joints) if name.startswith('Skull'))
    face = np.r_[np.asarray(m.bones)[:,0], np.arange(len(m.joints))] >= skull
    names = np.array([n.split('_')[0] for n,_,_ in m.joints])
    joints = names[np.r_[np.asarray(m.bones)[:,0], np.arange(len(m.joints))]]
    def stance(x, y, z):
        # Fold the lower jaw toward the palate.
        jaw = joints == 'Jaw'
        hinge = m.joints[skull][2][0]+.04
        y[jaw] += .405*np.maximum(0,x[jaw]-hinge)
        tail = np.isin(joints,('Tail','Train'))
        x[face] += .48*np.maximum(.416-x[face], 0)
        reach = np.clip((y-.61)*2.65, 0, 1)*np.clip((x+.05)*4, 0, 1)
        reach[face] = 1
        reach[tail] = 0
        x += .197*reach
        y -= .184*reach
        y -= np.maximum(y-.726, 0)*.91*np.exp(-((x+.182)/.296)**4)*(~tail)
        y[face] -= .048
        z *= 1-.22*np.clip((z-.4)*3.2, 0, 1)

    _fit(m, (.97, .976, .84), stance)
    if female:
        # Map luminance of the slate scutes into three shades of glacier blue.
        paint = np.asarray(m.colours)
        style = np.array([s[0] for s in m.finish])
        lit = paint @ [.29, .6, .11]
        ice = np.column_stack([np.interp(lit, [.0, .034, .084, .21, .5, 1],
                                       [colour(c)[i] for c in ('13151f', '48576f', '94aed4',
                                                               'bacde7', 'e4ecfc', 'ffffff')])
                               for i in range(3)])
        scale = (style != LIGHT) & (paint[:, 0] < paint[:, 2]*1.7)
        paint[scale] = ice[scale]
        m.colours = list(paint)
    _collar(m, [(.003,.71,.12), (.147,.673,.259), (.348,.606,.239),
                (.432,.581,.167), (.501,.564,.108), (.52,.557,0)], GOLD, '193c47')
    return m, v(-.116, .792), .198


def _wolf(male):
    m = model('neutral', 'dire-wolf' if male else 'wolf', True)
    if male:
        # Replace the stock neck ring with a tied chest harness.
        joint = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Bite_C')
        neck = np.array(m.bones)[:,0]==joint
        _retain(m,~(neck & np.array([s[0]==13 for s in m.finish])))
    # Give the hocks and forearms a heavy winter coat, tapering into the toes.
    base, tip = ('2c2a2a','504b47') if male else ('74645a','99836a')
    for limb,(name,_,knee) in enumerate(m.joints):
        if not name.startswith(('Hock','Hoof')):
            continue
        paw = knee+v(.06,-.142)
        hip = m.joints[m.joints[limb][1]][2]
        upper = .41*knee+.59*hip
        spline(m,limb,base,[(upper,.027),(.22*knee+.78*upper,.055),
               (.46*knee+.54*upper,.061),
               (knee,.057),(knee+.55*(paw-knee),.054),(paw,.054,tip)],FUR,26,6)
        for i in range(62):
            d = X*np.sin(i*2.4)+Z*np.cos(i*2.4)
            p = knee+.047*d+.056*Y+(paw-knee)*max(0,i/62-.20)
            lock(m,limb,p,.006*d+.015*X-(.064+.01*np.sin(i))*Y,d,.01,base,tip)
    bone = np.r_[np.asarray(m.bones)[:,0], np.arange(len(m.joints))]
    joints = np.array([n.split('_')[0] for n,_,_ in m.joints])[bone]
    enamel = np.r_[np.asarray(m.finish)[:,0]==7,np.zeros(len(m.joints),bool)]
    def stance(x,y,z):
        tail = joints=='Tail'
        x[tail] = -.39+.72*(x[tail]+.39)
        y[tail] = .105+.77*y[tail]
        far = np.isin(joints,('Haunch','Hock')) & (z<0)
        x[far] += .224*np.clip((.49-y[far])/.36,0,1)
        hind = np.isin(joints,('Haunch','Hock')) & (z>0)
        x[hind] -= .078*np.clip((.4-y[hind])/.29,0,1)
        body = np.isin(joints,('Body','Tail','Haunch','Hock'))
        x[body] -= .105*np.clip((.141-x[body])/.5,0,1)
        neck = joints=='Bite'
        y[neck] -= .126*np.maximum(y[neck]-.69,0)/.29
        muzzle = np.isin(joints,('Skull','Jaw'))
        # Retract the long combat fangs up to the lip of the resting wolf.
        upper = enamel & (joints=='Skull') & (x>.514)
        lip = (.684 if male else .603)-.34*(x[upper]-.481)
        y[upper] += .32*np.maximum(lip-y[upper],0)
        y[muzzle] += .031+.21*np.maximum(y[muzzle]-.755,0)
        x[muzzle] -= .04+.075*np.maximum(x[muzzle]-.54,0)
        y[muzzle] += .17*np.maximum(x[muzzle]-.49,0)
        fore = np.isin(joints,('Foreleg','Hoof'))
        # Keep each pad flat, flex the wrist and move the elbow back.
        x[fore] -= .116*np.sign(z[fore])*np.clip((.48-y[fore])/.367,0,1)
        x[fore] -= .047*np.exp(-((y[fore]-.295)/.079)**2)
        paw = np.isin(joints,('Hoof','Hock'))
        mass = .29*np.clip((.224-y[paw])/.129,0,1)
        z[paw] += mass*(z[paw]-.192*np.sign(z[paw]))
        y[paw] *= 1+.8*mass
        y[joints=='Jaw'] += .048
        # Rearward pull across the cheek gives the head a stronger taper.
        z[muzzle] *= 1+.17*np.clip((.545-x[muzzle])/.11,0,1)
        x[muzzle] += .017
    _fit(m, (1.025, 1.01, .94), stance)
    mouth = np.isin(joints[:len(m.xyz)],('Jaw','Skull')) & (np.array(m.finish)[:,0]==10)
    pigment = np.asarray(m.colours)
    gum = mouth & (pigment[:,0] > pigment[:,1]*2.2)
    pigment[gum] *= [.34,.68,.77]
    m.colours = list(pigment)
    if male:
        pigment = np.asarray(m.colours)
        fur = np.array([s[0] == FUR for s in m.finish])
        pigment[fur] *= [1.48, 1.73, 1.91]
        m.colours = list(pigment)
    else:
        pigment = np.asarray(m.colours)
        fur = np.array([s[0] == FUR for s in m.finish])
        pigment[fur] *= [.61,.48,.35]
        m.colours = list(pigment)
    _collar(m, [(-.079,.763,.10), (.101,.71,.217), (.184,.633,.273),
                (.261,.557,.304 if male else .257), (.32,.514,.237 if male else .178),
                (.369,.469,0)], BRONZE, IVORY, True)
    for s in SIDES:
        p=v(.184,.633,s*.273)
        for i in range(-2,3):
            m.oval(0,'ba986d',p+.008*i*(X-Y),(.017,.018,.02),10,7)
        spline(m,0,'886542',[(p,.016),(v(.16,.54,s*.245),.017),
               (v(.106,.38,s*.198),.016),(v(.071,.292,s*.123),.016),
               (v(.042,.269,0),.014)],7,12,6,Y,ridges=17)
    return m, v(-.156, .813 if male else .79), .199


def _swamp(male, magic):
    from swamp_mounts import bear_stride, gorgon_hide, saddle_throw
    if magic:
        m = model('swamp-bestiary', 'elder-owlbear' if male else 'owlbear', True)
        # Feather brows and ear tufts continue outside the eye disk, while
        # lighter, soft throat down sits between the great shoulder plumes.
        skull = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Skull_C')
        neck = next(i for i,(name,_,_) in enumerate(m.joints) if name=='Bite_C')
        for s in SIDES:
            side = s*Z
            for i in range(27):
                t = i/26
                p = v(.622-.19*t*t,1.005+.117*t,.025*s)+.18*t*side
                d = v(-.08*t,.052+.073*t+.017*np.sin(i*2.7),.059*s)
                lock(m,skull,p,d,X,.018,'684432','dc9335' if male else 'e6d3ad')
                if i>17:
                    lock(m,skull,p-.04*X,1.52*d,X,.024,'37261e','805331')
            for i in range(52):
                t = i/51
                p = v(.54-.148*t*t,.764-.017*np.cos(i*1.6),.204*t*s)
                d = v(.022-.064*t,-.154+.058*t+.028*np.cos(i*3),.028*s)
                lock(m,neck,p,d,X,.023,'7c563d','dec19d' if male else 'b48b69')
        # The combat bear strikes with an outstretched paw. Replace the
        # attacking limbs with a load-bearing stride on the same joints.
        axes = np.array([n.split('_')[0] for n,_,_ in m.joints])
        _retain(m, ~np.isin(axes[np.asarray(m.bones)[:,0]], ('Hock','Haunch','Foreleg')))
        joint = np.r_[np.asarray(m.bones)[:,0], np.arange(len(m.joints))]
        bone = axes[joint]
        def stance(x,y,z):
            head = np.isin(bone,('Skull','Jaw'))
            # The stock eye surround is exaggerated for the combat unit.
            # Bring the lids and iris in together around each socket.
            face = head & (x>.55)
            dy, dz = y[face]-.972,np.abs(z[face])-.082
            contract = .31*np.exp(-((dy*dy+dz*dz)/.008)**2)
            y[face] -= contract*dy
            z[face] -= contract*dz*np.sign(z[face])
            xx,zz = x[head]-.364,z[head]
            x[head] = .458+.922*xx-.636*zz
            z[head] = .017+.587*xx+1.18*zz
            y[head] = .947+1.21*(y[head]-.938)
            flank = np.isin(bone,('Body','Haunch','Foreleg','Bite'))
            y[flank] += .09*np.clip((.908-y[flank])/.456,0,1)
            z[flank] *= 1.09
        bear_stride(m, male, stance)
        for s in SIDES:
            _mantle(m,s,True)
        return m, v(-.174, .805), .219
    m = model('swamp-bestiary', 'gorgon' if male else 'mighty-gorgon', True)
    gorgon_hide(m, male)
    joint = np.r_[np.asarray(m.bones)[:,0], np.arange(len(m.joints))]
    bone = np.array([n.split('_')[0] for n,_,_ in m.joints])[joint]
    def posture(x, y, z):
        # Stagger the legs into opposite pairs in a full walking stride.
        legs = np.isin(bone,('Hock','Haunch','Foreleg'))
        x[legs] += .134*np.sign(x[legs]*z[legs])*np.clip((.67-y[legs])/.524,0,1)
        # A hoof's sole sits broad on the ground, with the two toes
        # spreading towards the front under the weight of the animal.
        foot = (bone=='Hock') & (y<.149)
        spread = np.maximum(0, 1-y[foot]/.149)
        z[foot] += .46*spread*(z[foot]-.191*np.sign(z[foot]))
        y[legs] -= .03*np.clip(y[legs]/.149,0,1)*np.clip((.48-y[legs])/.331,0,1)
        face = np.isin(bone,('Skull','Jaw'))
        dy,dz = y[face]-1.142,np.abs(z[face])-.178
        contract = .29*np.exp(-((dy*dy+dz*dz)/.004)**2)
        y[face] -= contract*dy
        z[face] -= contract*dz*np.sign(z[face])
        xx,zz=x[face]-.475,z[face]
        # Angle the head down into the stride, bringing both horn tips into view.
        x[face] = .505+.833*xx-.312*zz
        y[face] = .826+.87*(y[face]-.826)-.42*xx
        z[face] = .327*xx+.908*zz
        y -= np.clip((x+.03)*2.12, 0, 1)*np.clip((y-.32)*1.8, 0, 1)*(.18 if male else .095)
    _fit(m, (1.025, .786, .728), posture)
    _collar(m, [(-.047,.782,.088), (.06,.706,.28), (.19,.641,.309),
                (.317,.535,.336), (.403,.466,.287), (.497,.406,0)], BRONZE, IVORY)
    for s in SIDES:
        start = len(m.xyz)
        _mantle(m,s,False)
        saddle_throw(m, start)
    return m, v(-.119, .813 if male else .84), .213


def _mount(town, role, sex):
    """Return a detailed bind skin, the centre of the pelvis and the saddle half-width."""
    male = sex == 'male'
    if town == 'academy':
        return bull()
    if town == 'dragon-utopia':
        return _dragon(not male)
    if town == 'stronghold':
        return _wolf(male)
    if town == 'swamp-bestiary':
        return _swamp(male, role == 'magic')
    if town == 'dungeon':
        m = model(town, 'grim-raider' if male else 'dark-raider', True)
        _unseat(m)
        _raptor(m,male)
        def stride(x,y,z):
            # Separate the two planted feet in three-quarter views. Carry
            # the same displacement into knee and hock rest pivots.
            joint = np.r_[np.asarray(m.bones)[:,0],np.arange(len(m.joints))]
            leg = np.array([n.startswith(('Thigh','Shin','Hoof')) for n,_,_ in m.joints])
            x -= .262*leg[joint]*np.sign(z)*np.clip((.46-y)/.346,0,1)
            tail = np.array([n.startswith('Tail') for n,_,_ in m.joints])[joint]
            y[tail] += .118*np.clip((.53-y[tail])/.4,0,1)
            muzzle = np.array([n.startswith(('Skull','Jaw')) for n,_,_ in m.joints])[joint]
            x[muzzle] += .15*np.maximum(x[muzzle]-.559,0)
            # Lift the snout and carry that rise down the neck to the breast.
            y += .135*np.clip((x-.178)/.45,0,1)*np.clip((y-.409)/.235,0,1)
            y[muzzle] -= .034
        _fit(m, (.954, .952, .824),stride)
        return m, v(-.097, .829), .196
    raise ValueError(f'No wild mount for {town}')


def _guard_hairs(m, paint, fur, wolf):
    """Sample by skin area so that sparse broad surfaces also carry guard hair."""
    points = np.asarray(m.xyz)
    faces = np.asarray(m.tris)
    faces = faces[fur[faces].all(axis=1)]
    a,b,c = points[faces].transpose(1,0,2)
    normal = np.cross(b-a,c-a)
    area = np.linalg.norm(normal,axis=1)
    x,y,z = a.T
    # Keep short fur around the eyes, toes and muzzle smooth.
    area[(y<.127)|(x>.539)] = 0
    i = np.arange(2310 if wolf else 1840)
    cumulative = np.cumsum(area)
    pick = np.searchsorted(cumulative,cumulative[-1]*(i+.5)/len(i))
    out = normal[pick]/area[pick,None]
    u = np.sqrt((i*.618034)%1)[:,None]
    w = ((i*.414214)%1)[:,None]
    roots = (1-u)*a[pick]+u*((1-w)*b[pick]+w*c[pick])
    direction = np.column_stack((-.28-.72*np.clip((roots[:,1]-.3)*4,0,1),
                                 -.82+.22*np.sin(i*1.72),.21*np.cos(i*2.39)))
    direction -= (out*direction).sum(1)[:,None]*out
    for k,j in enumerate(pick):
        index = faces[j,0]
        p,d,n = roots[k],direction[k],out[k]
        if d@d < .08:
            continue
        length = (.065 if wolf else .044)*(1+.29*np.sin(k*2.31))
        pigment = paint[index]
        m.vane(m.bones[index][0],p-.003*n,p+length*d+.009*n,
               length*.095,n,pigment*.73,pigment*(1.55+.45*np.cos(k)),FUR,.68)


def build(town, role, sex):
    """Paint the undercoat and weather the upper edges of the scales."""
    m,seat,width = _mount(town,role,sex)
    paint = np.asarray(m.colours)
    x,y,z = np.asarray(m.xyz).T
    finish = np.array([s[0] for s in m.finish])
    fur = finish == FUR
    # Short streaks follow the underlying muscles and break the flat gradients
    # on broad surfaces. The light belly contrasts against the lower legs.
    phase = x*166-y*112+36*z+np.sin(38*z+12*y)*1.5
    grain = np.sin(phase)*np.sin(x*63+z*24)+.52*np.cos(phase*1.65)
    dapples = np.cos(61*y-21*z)*np.cos(26*x+15*y)
    shade = .89+.155*grain+.122*dapples+.11*np.sin(21*y+13*x)
    paint[fur] *= shade[fur,None]
    if town == 'stronghold':
        silver = np.exp(-((y-.76)/.155)**2)*np.clip((x+.08)*4,0,1)
        paint[fur] += silver[fur,None]*colour('635f63' if sex=='male' else '75553c')
    if town == 'dragon-utopia':
        scales = finish==16
        paint[scales] *= (1.18+.16*dapples+.12*grain)[scales,None]
        if sex == 'male':
            paint[scales] *= [.98,1.08,1.32]
    if town == 'dungeon':
        scales = finish==8
        belly = np.exp(-((x-.462)/.08)**2-((y-.661)/.21)**2)
        paint[scales] *= (1.21+.23*dapples+.21*grain)[scales,None]
        paint[scales] += belly[scales,None]*colour('927356')
    if town == 'swamp-bestiary' and role == 'might':
        scales = (finish==METAL) & (y>.23)
        paint[scales] *= (1+.21*dapples+.14*grain)[scales,None]
        if sex == 'male':
            paint[scales] *= [1.32,.93,1.23]
            paint[finish==LIGHT] = colour('b37b32')
        else:
            paint[scales] *= [1.07,1.27,1.49]
    m.colours = list(paint)
    if town == 'stronghold' or (town == 'swamp-bestiary' and role=='magic'):
        _guard_hairs(m,paint,fur,town=='stronghold')
    return m,seat,width
