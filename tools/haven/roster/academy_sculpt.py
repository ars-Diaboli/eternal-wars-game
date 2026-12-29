"""Close battle meshes for Academy stone and iron. Both sizes use the guard pivots."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, EDGE, GOLD, LIGHT, METAL, SIDES, TEAM, X, Y, Z,
                  blend, colour, curved_sections, unit, v)

STONE, POLISHED = 14, 13
SILVER, CAVITY = 'd4dae3', '100e15'


def sweep(m, bone, paint, path, radii, n=8, finish=STONE, edge=None, across=None):
    """Transport a cross-section along a bent horn, curled finger or rolled lip."""
    if finish == STONE or (finish in (METAL, POLISHED) and len(path) >= 5):
        controls = [(p, r, r) if np.isscalar(r) else (p, *r)
                    for p, r in zip(path, radii, strict=True)]
        smooth = curved_sections(controls, 3 if finish == STONE else 2, paint)
        path = [row[0] for row in smooth]
        radii = [row[1:3] for row in smooth]
        if finish == STONE:
            n *= 2
    first = len(m.xyz)
    for i, (p, r) in enumerate(zip(path, radii, strict=True)):
        d = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        if across is None or abs(np.dot(d, across)) > .999:
            across = Z if abs(d[2]) < .9 else X
        across = unit(across-d*np.dot(d, across))
        back = np.cross(d, across)
        a, b = (r, r) if np.isscalar(r) else r
        for j in range(n):
            angle = tau*j/n
            col = edge if edge and (i == len(path)-1 or j == 0) else paint
            m.point(bone, p+a*cos(angle)*across+b*sin(angle)*back, col, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = first+(len(path)-1)*n
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])


def spindle(m, bone, paint, a, b, rx, rz, n=10, finish=STONE, across=Z, edge=None):
    d = unit(b-a)
    if abs(np.dot(d, across)) > .97:
        across = X
    m.loft(bone, paint, [(a+(b-a)*t, rx*r, rz*r, edge if edge and t > .8 else paint)
                         for t, r in ((0, .22), (.1, .61), (.32, .94), (.56, 1),
                                     (.78, .83), (.94, .46), (1, .16))], 2*n, finish, d, across,
           smooth=3)


def fissure(m, joint, path, width=.0034):
    # Split the obsidian along the line of tension. Keep the edges irregular.
    lengths = np.linalg.norm(np.diff(path,axis=0),axis=1)
    if not np.all(lengths > .00001):
        path = [path[0]]+[p for p,d in zip(path[1:],lengths) if d>.00001]
    if len(path)<2:
        return
    rough = []
    radii = []
    for i,p in enumerate(path):
        if i==0 or i==len(path)-1:
            rough.append(p)
            radii.append(.0006)
            continue
        rough.append(p+.0022*np.sin(p[[2,0,1]]*531+4*i))
        radii.append(width*(.91+.2*cos(i*4.2)))
    sweep(m,joint,'468ded',rough,radii,6,LIGHT,'b3e8ff')


def vein(m, joint, axis, path):
    """Seat the luminous fault in the outer face of the carved muscle.
    Find the outermost triangle along the view axis at each short interval."""
    faces = np.asarray(m.tris)
    anchors = np.asarray(m.bones)[:,0]
    rock = np.asarray([f[0] == STONE for f in m.finish])
    faces = faces[(anchors[faces[:,0]] == joint) & rock[faces[:,0]]]
    a,b,c = np.asarray(m.xyz)[faces].transpose(1,0,2)
    edge = b-a
    cross = np.cross(axis,c-a)
    det = np.einsum('ij,ij->i',edge,cross)
    live = np.abs(det)>1e-10
    a,edge,cross,det,c = (x[live] for x in (a,edge,cross,det,c))
    normal = np.cross(edge,c-a)
    q = np.cross(edge,axis)
    samples = []
    for p,r in zip(path,path[1:]):
        for t in np.arange(0,1,.125):
            pos = p+(r-p)*t
            u,w,d = (np.einsum('ij,ij->i',pos-a,col)/det for col in (cross,q,normal))
            hits = d[(u>=0)&(w>=0)&(u+w<=1)]
            if len(hits):
                samples.append(pos+axis*(hits.max()+.001))
    if len(samples) > 2:
        fissure(m,joint,samples)


def carved_horn(m,head,path,radii,black,stone,rim):
    """Twisted triangular ridges with chisel marks across the growth lines."""
    stations = curved_sections([(p,r,r) for p,r in zip(path,radii)],10,stone)
    first = len(m.xyz)
    n = 52
    guide = Z
    base = colour(stone)
    highlight = colour(rim)
    for i,(p,r,_,_) in enumerate(stations):
        t = i/(len(stations)-1)
        axis = unit(stations[min(i+1,len(stations)-1)][0]-stations[max(i-1,0)][0])
        guide = unit(guide-axis*(axis@guide))
        side = np.cross(axis,guide)
        for j in range(n):
            theta = tau*j/n
            flute = cos(theta*(4 if black else 5)+2.5*t)
            band = tau*(11 if black else 8)*(t+.13*sin(t*tau*.5))
            band += .72*sin(theta*2+t)+.39*flute
            ring = (.5+.5*cos(band))**3
            cut = (.5+.5*cos(band+1.93))**6
            # Carve the hooks deeper into the base and polish the high arris.
            depth = 1+.067*ring-.046*cut+.109*flute+.017*cos(11*theta-3*t)
            pos = p+r*depth*(cos(theta)*guide+sin(theta)*side)
            wear = .094*ring+.151*max(0,flute)**5+.101*t*t
            m.point(head,pos,(base+(highlight-base)*wear)*(1-.31*cut),STONE)
        if i:
            m.join(first+(i-1)*n,n)
    last = first+n*(len(stations)-1)
    # Fluting makes the boundary concave. Close each end from the centre
    # so no triangles cut through the grooves at the fine tip.
    base = m.point(head,path[0],stone,STONE)
    tip = m.point(head,path[-1]+.0007*axis,rim,STONE)
    for i in range(n):
        j = (i+1)%n
        m.tris.extend([(base,first+j,first+i),(tip,last+i,last+j)])


def grotesque(m, head, jaw, c, black, stone, rim, dark):
    # The upper lip, nose, cheeks, brow, temples and occiput are one shell.
    # Shape the bony ridges and cut the folds in the same surface.
    rows = [(-.082,.065,.115,.071,dark),(-.079,.059,.13,.076,stone),
            (-.074,.042,.149,.084,stone),(-.068,.034,.15,.095,stone),
            (-.055,.019,.147,.108,stone),(-.039,.014,.134,.122,stone),
            (-.025,.01,.131,.126,stone),(-.009,.008,.125,.12,stone),
            (.009,.007,.128,.116,dark),(.023,.006,.136,.121,stone),
            (.043,.002,.137,.126,stone),(.069,-.01,.126,.118,stone),
            (.09,-.017,.11,.102,stone),(.107,-.024,.09,.078,stone),
            (.12,-.032,.053,.041,stone),(.124,-.031,.016,.018,stone)]
    start = len(m.xyz)
    m.loft(head,stone,[(c+v(x,h),d,w,col) for h,x,d,w,col in rows],136,STONE,smooth=7)
    skull = np.array(m.xyz[start:])-c
    x,h,z = skull.T
    z = np.abs(z)
    def plane(y, width, mid, depth):
        return np.exp(-((h-y)/width)**2-((z-mid)/depth)**2)
    facing = np.clip(x/.065,0,1)
    eye = .002+.24*(z-.064)
    socket = plane(eye,.019,.065,.037)
    lid = plane(eye-.015,.0045,.065,.034)
    arch = plane(eye+.029,.019,.065,.069)
    cheek = plane(-.025+.26*(z-.074),.016,.087,.048)
    bridge = plane(.002,.059,0,.03)
    nose = plane(-.043,.021,0,.024)
    nasal_fold = plane(-.045,.013,.037,.014)
    frown = plane(.051,.031,.013+.37*(h-.034),.006)
    snarl = plane(-.057,.022,.053-.56*(h+.053),.005)
    x += facing*(.034*bridge+.049*arch+.037*cheek-.036*socket+.011*lid+
                 .051*nose+.029*nasal_fold-.013*frown-.013*snarl)
    # Pinch the bridge and broaden the lip into the masseter before turning
    # the corners down. Avoid flat parallel rows along the mouth.
    x += facing*plane(-.074,.016,.061,.027)*.014
    x -= facing*(.006*plane(.067+.24*z,.004,.039,.037)+
                 .004*plane(.077+.23*z,.003,.035,.038)+
                 .008*plane(eye-.023,.004,.074,.032))
    # Turn the cheek down toward the narrow, clenched mouth. Deep, angular
    # folds lead back under the eye, with the malar ridge above the hollow.
    trough = plane(-.046+.28*(z-.077),.013,.094,.035)
    canine = plane(-.069,.018,.062,.015)
    furrow = plane(-.049-.44*(z-.065),.005,.074,.022)
    x += facing*(.008*canine-.012*trough-.008*furrow-.018*nose)
    skull[:,2] *= 1+facing*(.12*cheek-.13*trough-.055*snarl)
    h += facing*(.009*plane(-.078,.012,.057,.024)-.005*arch-
                 .012*plane(-.079,.024,.077,.014))
    h -= np.exp(-((h+.081)/.038)**2)*(.018*(z/.084)**2+.013*np.clip((.09-x)/.09,0,1))
    tone = np.array(m.colours[start:])
    cut = np.clip(socket+.6*frown+.63*snarl+.46*furrow+.39*trough,0,1)
    m.colours[start:] = list(tone*(1+facing*(.31*cheek+.27*arch-.56*cut))[:,None])
    m.xyz[start:] = list(skull+c)

    m.loft(jaw,CAVITY,[(c+v(.105,-.121),.063,.052),(c+v(.1,-.101),.082,.071),
           (c+v(.098,-.084),.085,.08),(c+v(.082,-.064),.082,.069)],36,STONE)
    start = len(m.xyz)
    m.loft(jaw,stone,[(c+v(.157,-.163),.006,.009,dark),(c+v(.14,-.146),.029,.03),
           (c+v(.106,-.128),.076,.054),(c+v(.083,-.115),.102,.079),
           (c+v(.084,-.103),.096,.089),(c+v(.089,-.096),.099,.089),
           (c+v(.107,-.09),.074,.072,dark)],80,STONE,smooth=6)
    chin = np.array(m.xyz[start:])-c
    x,h,z = chin.T
    z = np.abs(z)
    h -= .015*(z/.085)**2*np.exp(-((h+.09)/.024)**2)
    h += .042*np.clip((.112-x)/.091,0,1)**2
    h += .004*plane(-.095,.016,.06,.02)
    x += .014*plane(-.104,.017,.058,.024)-.006*plane(-.124,.016,0,.006)
    m.xyz[start:] = list(chin+c)
    for s in SIDES:
        eye = c+v(.112,.001,.064*s)
        spindle(m,head,CAVITY,eye+v(.026,-.008,-.034*s),eye+v(-.039,.012,.043*s),
                .013,.019,10,across=Y)
        spindle(m,head,'95defc' if black else '635d5a',eye+v(.031,-.005,-.022*s),
                eye+v(-.011,.008,.024*s),.009,.014,9,LIGHT if black else STONE,Y)
        if not black:
            m.oval(head,CAVITY,eye+v(.023,.001,0),(.005,.007,.006),10,STONE)
        # Wrap a lower lid under the inset eye and split the deep orbital
        # ridge at the temple. Both lids taper into the carved bridge.
        fold = [eye+v(.027,-.006,-.028*s),eye+v(.021,-.014,-.011*s),
                eye+v(.008,-.015,.009*s),eye+v(-.009,-.007,.027*s),
                eye+v(-.026,.007,.04*s)]
        sweep(m,head,stone,fold,[.002,.005,.006,.005,.002],11,edge=rim,across=Y)
        sweep(m,head,dark,[q-.006*Y for q in fold],
              [.001,.002,.003,.002,.001],6,across=Y)
        sweep(m,head,stone,[c+v(.15,.021,.029*s),c+v(.165,.033,.049*s),
              c+v(.14,.047,.077*s),c+v(.096,.059,.096*s),c+v(.042,.083,.101*s)],
              [.004,.011,.014,.013,.003],13,edge=rim,across=Y)
        sweep(m,head,stone,[c+v(.092,-.041,.081*s),c+v(.122,-.031,.096*s),
              c+v(.092,-.018,.116*s),c+v(.033,-.006,.125*s)],
              [.003,.01,.014,.004],11,edge=rim,across=Y)
        # Bridge the brow to the root of the ear with a blade of stone.
        sweep(m,head,stone,[c+v(.128,.029,.081*s),c+v(.101,.037,.107*s),
              c+v(.049,.04,.123*s),c+v(-.012,.05,.144*s)],
              [.009,(.013,.018),(.012,.024),.006],10,edge=rim,across=Y)
        sweep(m,jaw,stone,[c+v(.023,-.028,.089*s),c+v(.029,-.071,.083*s),
              c+v(.065,-.093,.079*s),c+v(.112,-.118,.052*s)],
              [.021,(.043,.033),(.036,.024),.017],10,edge=dark)
        # Undercut the nostril at the flare of the nose.
        m.oval(head,CAVITY,c+v(.191,-.05,.031*s),(.005,.006,.009),10,STONE)
        sweep(m,head,stone,[c+v(.191,-.055,.017*s),c+v(.193,-.043,.029*s),
              c+v(.183,-.038,.042*s),c+v(.175,-.051,.045*s)],
              [.003,.006,.007,.003],7)
        for j in range(5):
            f = (j+.5)/5
            p = c+v(.184-.059*f*f,-.075-.026*f*f,.073*s*f)
            length = .036 if j == 3 else .019+.004*(j%2)
            sweep(m,head,rim,[p+.006*Y,p+v(.003,-.006),p+v(.004,-.011),
                  p+v(-.004,-length)],
                  [.007,.0085 if j==3 else .006,.006,.001],10,edge=stone)
            q = p+v(-.005,-.023,.005*s)
            m.spike(jaw,rim,q,q+.013*Y,.006,STONE,7)
        # A cupped auricle. Turn a second fold down towards the ear canal.
        route = [(.027,-.02,.105,.038,.024),(-.008,.009,.139,.043,.027),
                 (-.048,.033,.166,.037,.024),(-.096,.065,.205,.02,.014),
                 (-.16,.086,.222,.002,.002)]
        path = [c+v(x,y,s*z) for x,y,z,_,_ in route]
        sweep(m,head,stone,path,[(a,b) for _,_,_,a,b in route],15,across=Y)
        axis = unit(v(.65,-.08,s))
        sweep(m,head,dark,[p+axis*d for p,d in zip(path,[.015,.021,.022,.012,0])],
              [(.017,.007),(.034,.009),(.029,.008),(.013,.005),.001],10,across=Y)
        for side in (-1,1):
            fold = [p+axis*d+a*side*Y for p,d,a in
                    zip(path,[.02,.026,.027,.014,0],[.02,.035,.031,.017,0])]
            sweep(m,head,stone,fold,[.011,.012,.008,.005,.001],8,edge=rim)
        sweep(m,head,stone,[path[0]+axis*.019,path[1]+axis*.032-Y*.017,
              path[2]+axis*.034-Y*.011,path[3]+axis*.017],
              [.008,.009,.007,.002],7,edge=rim)
        # The lower rank has chipped, inward-turning hooks. The black rank
        # has long swept horns with a second curve near each tip.
        horn = c+v(.005, .068, s*.07)
        route = [(-.072, .029, .041), (-.117, .061, .058), (-.147, .129, .078),
                 (-.172, .192, .096), (-.212, .233, .107), (-.271, .255, .124),
                 (-.331, .248, .128)] if black else [
                 (-.034, .023, .031), (-.053, .049, .042), (-.064, .084, .041),
                 (-.057, .12, .029), (-.039, .139, .009), (-.011, .151, -.003)]
        path = [horn]+[horn+v(x, y, s*z) for x, y, z in route]
        radii = [.061, .058, .052, .043, .033, .021, .012, .001] if black else [
                 .06, .053, .048, .037, .026, .016, .002]
        carved_horn(m,head,path,radii,black,stone,rim)



def talons(m, joint, palm, s, stone, rim, dark, front):
    """A load-bearing heel, fanned metacarpals and knuckles ahead of the wrist."""
    m.loft(joint,stone,[(palm+v(.029,-.084),.079,.062,dark),
        (palm+v(.039,-.079),.099,.078),(palm+v(.051,-.063),.109,.091),
        (palm+v(.059,-.041),.108,.099),(palm+v(.051,-.019),.083,.084),
        (palm+v(.019,.004),.069,.076),(palm+v(-.005,.029),.053,.054),
        (palm+v(-.018,.06),.039,.044)],32,STONE,smooth=3)
    for i,offset in enumerate((-.091,-.031,.032,.09)):
        spread = s*offset
        tip = palm+v((.14,.165,.159,.129)[i],-.044,spread)
        root = palm+v(-.009,.034,.39*spread)
        knuckle = tip+v(-.04,.022,-.137*spread)
        # Descending tendons crest the joint at the back of each digit.
        sweep(m,joint,stone,[root,root+v(.041,-.015,.15*spread),
              knuckle+v(-.03,.005,-.1*spread),knuckle,tip-.018*X,tip,tip+.018*X],
              [(.013,.026),(.024,.024),(.028,.03),(.032,.036),(.026,.036),
               (.029,.035),(.021,.027)],9,edge=rim)
        sweep(m,joint,stone,[root+v(-.009,.017),root+v(.041,.003,.151*spread),
              knuckle+v(-.036,.033,-.124*spread),knuckle+Y*.031,tip+Y*.026],
              [.004,.01,.009,.006,.003],6,edge=rim)
        # Cast each talon with a raised ridge and a dark cuticle.
        start = len(m.xyz)
        sweep(m,joint,dark,[tip,tip+v(.013,.003),tip+v(.028,.004),
              tip+v(.048,-.005),tip+v(.062,-.02),tip+v(.069,-.045,.076*spread)],
              [(.027,.027),(.026,.026),(.024,.023),(.019,.017),(.012,.012),.001],
              14,edge=rim,across=Y)
        p = np.array(m.xyz[start:])-tip
        ridge = np.maximum(0,1-np.abs(p[:,2])/.012)*np.clip(p[:,1]/.014,0,1)
        p[:,1] += .008*ridge
        shine = np.array(m.colours[start:])
        m.colours[start:] = list(shine+(.09*ridge)[:,None])
        m.xyz[start:] = list(p+tip)
        seam = [tip+v(.008,.028*sin(t),.027*cos(t)) for t in np.linspace(-.3,3.54,8)]
        sweep(m,joint,stone,seam,[.003,.004,.005,.006,.006,.005,.004,.003],5,edge=rim)
    if front:
        thumb = palm+v(.034,-.029,-.077*s)
        sweep(m,joint,stone,[thumb,thumb+v(.023,.011,-.038*s),
              thumb+v(.051,.008,-.053*s),thumb+v(.068,-.008,-.057*s)],
              [.029,.031,.027,.02],9,edge=rim)
        sweep(m,joint,dark,[thumb+v(.057,0,-.055*s),thumb+v(.08,-.003,-.063*s),
              thumb+v(.105,-.023,-.067*s),thumb+v(.112,-.057,-.069*s)],
              [.017,.019,.011,.002],8,edge=rim)


def tool_marks(m, black):
    """Sample the same fractured rock at seams shared by independent carvings."""
    points = np.asarray(m.xyz)
    pigment = np.array(m.colours)
    # Cut broad irregular planes across the deltoid, patella and outer
    # forearm. The faults and the tendons must follow the same cut.
    anchors = np.asarray(m.bones)[:,0]
    rng = np.random.default_rng(413)
    planes = rng.normal(size=(30 if black else 39,3))
    planes /= np.linalg.norm(planes,axis=1)[:,None]
    planes = np.vstack((planes,-planes))
    for j,(name,_,origin) in enumerate(m.joints):
        joint = name.split('_')[0]
        if joint not in ('Fist','Forearm','Shin'):
            continue
        s = np.sign(origin[2])
        center,scale = {
            'Fist':(v(-.009,.013,.004*s),v(.142,.147,.122)),
            'Forearm':(v(.04,-.09,.009*s),v(.108,.151,.093)),
            'Shin':(v(.038,-.012,.07*s),v(.106,.13,.092)),
        }[joint]
        ids = anchors == j
        q = (points[ids]-origin-center)/scale
        radial = np.linalg.norm(q,axis=1)
        facets = np.partition(q@planes.T,-2,axis=1)[:,-2:]
        falloff = np.clip(1-2.2*abs(radial-1),0,1)
        depth = (radial-facets[:,1]-.015)*falloff
        # A few broken corners stake out the contour of the carved muscle.
        # Retreat into the high plane before catching light on its lip.
        flake = np.maximum(0,(q@v(.27,-.32,.93*s)-.804)*falloff)
        notch = np.maximum(0,(q@v(-.48,.76,.48*s)-.843)*falloff)
        depth = depth*(1.31 if black else .94)-.56*flake-.53*notch
        points[ids] += scale*q*depth[:,None]
        edge = np.maximum(0,1-(facets[:,1]-facets[:,0])/.022)*falloff
        pigment[ids] *= np.clip(1+.59*edge-2.7*depth,.51,1.58)[:,None]
    # Obsidian takes long angular flakes. Old limestone pits more evenly.
    mask = np.array([f[0]==STONE for f in m.finish])
    p = points[mask]
    rock = np.zeros(len(p))
    for scale,amp in ((42,.52),(86,.33),(164,.15)):
        x,y,z = p.T*scale
        chips = np.sin(2.4*x+1.6*y-z)+np.sin(y+2*z-.7*x)+np.cos(2.6*z-1.6*y+1.5*x)
        rock += amp*(np.abs(chips)-1 if black else chips*.63)
    pigment[mask] *= np.clip(.92+rock*(.55 if black else .43),.31,1.68)[:,None]
    m.colours = list(pigment)
    # A position-dependent vector keeps intersecting planes moving together.
    # Leave the fine cuts around eyes, fingers and teeth intact.
    coarse = np.array([not j[0].startswith(('Jaw','Skull','Grip','Hoof')) for j in m.joints])
    fade = np.where(coarse[anchors[mask]],1.,.51)
    relief = (.0035 if black else .0031)*np.clip(p[:,1]/.09,0,1)*rock*fade
    points[mask] += relief[:,None]*np.sin(p[:,[2,0,1]]*44+p*22)
    m.xyz = list(points)


def stone_wings(m, wing, fan, s, black, stone, rim, dark):
    root, hub = m.joints[wing][2], m.joints[fan][2]
    base = colour(stone)
    field = .83*colour(dark)+.17*base
    # A forked elbow and two arched tendons support the stone span.
    elbow = .64*root+.36*hub-.072*X
    ulna = .37*root+.63*hub-.079*X
    sweep(m, wing, stone, [root, .5*(root+elbow), elbow, ulna,
          hub-.08*Y-.029*X,hub], [.084,.092,.074,.054,.04,.044], 16, edge=rim)
    for sign in SIDES:
        sweep(m,wing,stone,[root+v(-.026,.03,.046*sign),elbow+v(-.019,0,.052*sign),
              ulna+v(.03,.017,.041*sign),hub+v(-.023,-.087,.026*sign),
              hub+v(0,-.015,.035*sign)], [.012,.029,.017,.014,.007],11,edge=rim)
    hook = [hub+v(-.048,-.017),hub+v(-.012,.003),hub+v(.034,.031),
            hub+v(.077,.044),hub+v(.12,.033),hub+v(.141,.002)]
    sweep(m,fan,stone,hook,[(.046,.048),(.057,.053),(.042,.039),(.021,.022),
          (.011,.01),.001],18,edge=rim,across=Y)
    sweep(m,fan,stone,[p+d*Y for p,d in zip(hook,[.036,.051,.035,.021,.011,0])],
          [.009,.014,.011,.006,.003,.001],8,edge=rim)
    tips = [(-.154, .604, .142), (-.356, .411, .594), (-.376, .232, .891),
            (-.343, .421, 1.045), (-.239, .777, 1.036)] if black else [
            (-.158, .506, .146), (-.463, .125, .236), (-.546, .279, .33),
            (-.62, .539, .389), (-.583, .821, .397)]
    # Define the arched ribs analytically so the membrane shares their path.
    def rib(i, t):
        x, y, z = tips[i]
        arc = v(-.079-.016*i, .048+.019*i, (.071+.011*i)*s)
        return (1-t)*hub+t*v(x, y, z*s)+4*t*(1-t)*arc

    for i in range(5):
        # Sharpen the trailing stone fingers. Two broad knuckles beneath
        # the upper skin bend into a long grooved arris and a spalled tip.
        path = [rib(i,j/16) for j in range(17)]
        radii = [.04,.037,.033,.031,.034,.029,.025,.023,.02,
                 .018,.021,.018,.016,.013,.01,.006,.001]
        sweep(m,fan,stone,path,[(r*1.12,r*.81) for r in radii],13,edge=rim,across=X)
        sweep(m,fan,stone,[p+X*r for p,r in zip(path,radii)],
              [r*.27 for r in radii],7,edge=rim,across=Y)
        if i == 0:
            continue
        def web(u, t):
            # A central concavity flanked by taut folds at the two ribs.
            # Draw a worn scallop between successive stone fingers.
            f = 4*u*(1-u)
            fold = sin(5*tau*u+2*t)*.005+sin(11*tau*u+t)*.0015
            nick = max(0,cos(6*tau*u+.82*i))**7
            t *= 1-(.24+.022*nick)*f*t**4
            return ((1-u)*rib(i-1,t)+u*rib(i,t)
                    -v(.025,.018,(.059+fold)*s)*f*sin(2.94*t))

        nu, nt = 28, 44
        n = unit(np.cross(web(1, .59)-web(0, .59), web(.5, .9)-hub))
        start = len(m.xyz)
        stride = (nu+1)*(nt+1)
        for sign in (-1, 1):
            for j in range(nt+1):
                for k in range(nu+1):
                    p = web(k/nu, .047+.953*j/nt)
                    # Pale broken edge gives way to a recessed web. Avoid
                    # parallel bright bands running through the middle.
                    margin = min(k,nu-k)
                    shade = np.clip(1-margin/7,0,1)**2
                    depth = .007+.009*shade
                    paint = (1-shade)*field+shade*base
                    if j == nt:
                        paint = base*1.08
                    m.point(fan,p+depth*n*sign,paint,STONE)
        for j in range(nt):
            for k in range(nu):
                a = start+j*(nu+1)+k
                b = a+nu+1
                m.tris.extend([(a, b, a+1), (b, b+1, a+1),
                               (a+stride, a+stride+1, b+stride),
                               (b+stride, a+stride+1, b+stride+1)])
        # Join the rim on all sides for the returning wing stroke.
        border = ([start+i for i in range(nu)]+[start+nu+i*(nu+1) for i in range(nt)]
                  +[start+stride-i-1 for i in range(nu)]+[start+(nt-i)*(nu+1) for i in range(nt)])
        for a, b in zip(border, border[1:]+border[:1]):
            m.tris.extend([(a, b, a+stride), (b, b+stride, a+stride)])
        sweep(m,fan,stone,[web(t,1) for t in np.linspace(.024,.976,29)],
              [.007+.004*cos(6*tau*t+i)**2 for t in np.linspace(.024,.976,29)],
              6,edge=rim)
        if black:
            lift = n*np.sign(n[0])*.008
            # Sparse lightning breaks across the second membrane. Carved
            # runes on neighbouring panels follow their own curved seams.
            if i in (1,3):
                trace = [web(.51+.051*sin(2.7*j+i),.42+.028*j)+lift for j in range(13)]
                fissure(m,fan,trace,.0038)
                for j in (2,4,7,9):
                    u = .51+.051*sin(2.7*j+i)
                    t = .42+.028*j
                    for d in SIDES:
                        fissure(m,fan,[trace[j],web(u+.078*d,t+.014)+lift,
                               web(u+.142*d,t+.009)+lift,web(u+.21*d,t+.047)+lift],.0026)
            elif i==2:
                trace = [web(u,t)+lift for u,t in ((.01,.36),(.21,.42),(.37,.45),
                         (.53,.54),(.72,.58),(.81,.66),(.97,.72))]
                fissure(m,fan,trace,.0042)
                fissure(m,fan,[trace[3],web(.38,.6)+lift,web(.37,.69)+lift,
                               web(.21,.78)+lift,web(.2,.87)+lift],.0032)


def stone_sentinel(m, spine, c, head, jaw, limbs, tail, black):
    stone, rim, dark = ('323340', '8992aa', '161622') if black else ('787572', 'c1bdb4', '484343')
    # Sculpt the sternum, obliques and pectorals into the ribcage. Keep the
    # shoulder insertions behind the deltoid through the downstroke.
    trunk = [(-.18,.155,.084,.093),(-.181,.288,.157,.148),(-.143,.416,.146,.131),
             (-.093,.509,.16,.154),(-.07,.59,.185,.182),(-.037,.648,.205,.211),
             (-.015,.681,.221,.224),(-.002,.747,.222,.235),(.027,.817,.204,.211),
             (.059,.858,.179,.182),(.113,.898,.149,.143),(.15,.927,.117,.127),
             (.188,.961,.115,.118),(.196,.985,.08,.102)]
    start = len(m.xyz)
    m.loft(spine,stone,[(v(x,y),rx,rz) for x,y,rx,rz in trunk],80,STONE,smooth=6)
    body = np.array(m.xyz[start:])
    x,y,z = body.T
    z = abs(z)
    front = np.clip((x+.036)/.099,0,1)
    pec = np.exp(-((y-.722-.3*z)/.093)**2-((z-.108)/.088)**2)
    sternum = np.exp(-((y-.714)/.135)**2-(z/.018)**2)
    flank = np.exp(-((y-.6+.38*z)/.096)**2-((z-.062)/.053)**2)
    # A furrow separates the two pectoral heads. Bend the lower edge
    # toward the arm and let the serratus ribs emerge around the flank.
    lower = np.exp(-((y-.648-.31*z)/.018)**2-((z-.085)/.114)**2)
    clavicle = np.exp(-((y-.802-.23*z)/.021)**2-((z-.114)/.108)**2)
    hollow = np.exp(-((y-.844)/.046)**2-(z/.028)**2)
    lats = np.exp(-((y-.573-.59*z)/.108)**2-((z-.146)/.071)**2)
    ribs = lats*np.cos(113*y-76*z)
    x += front*(.077*pec-.028*sternum+.029*flank-.021*lower+
                .013*clavicle-.019*hollow+.01*ribs)
    x -= .016*np.exp(-((y-.345)/.139)**2-(z/.027)**2)
    # Draw a groove down the back, then fan both scapulae toward the wings.
    scapula = np.exp(-((y-.66-.47*z)/.093)**2-((z-.115)/.069)**2)
    x -= (1-front)*(.031*scapula-.025*sternum)
    pigment = np.array(m.colours[start:])
    m.colours[start:] = list(pigment*(1-.42*sternum-.39*lower+.18*clavicle+.19*ribs)[:,None])
    m.xyz[start:] = list(body)
    for i, t in enumerate(np.clip((y-.296)/.313,0,1),start):
        if t < 1:
            m.bones[i] = (0,spine,0,0)
            m.weights[i] = (1-t,t,0,0)
    m.vane(spine, v(-.079, .897), v(-.26, .449), .061, -X, '2847aa', '385dca', TEAM, .72)
    start = len(m.xyz)
    grotesque(m, head, jaw, c, black, stone, rim, dark)
    face = np.asarray(m.xyz[start:])-c
    # The long hooks sweep back over the neck, while the brows slope down
    # toward the nose. Both ranks have a compact wedge-shaped head.
    face *= v(.86,.855,.823) if black else v(.83,.848,.804)
    face[:,1] -= .055*face[:,0]
    m.xyz[start:] = list(face+c+v(.004,.006))
    for s in SIDES:
        upper, fore, claw, thigh, shin, foot, wing, fan = limbs[s]
        a, b, hand, hip, knee, ankle = (m.joints[j][2] for j in limbs[s][:6])
        side = s*Z
        sweep(m,spine,stone,[v(.176,.684,.045*s),v(.23,.777,.076*s),
              v(.225,.871,.096*s),c+v(-.102,-.019,.091*s)],
              [.026,.036,.035,.02],9,edge=rim)
        spindle(m,spine,stone,v(-.204,.655,.102*s),v(.177,.987,.082*s),
                .079,.07,10,edge=rim)
        for i in range(3):
            spindle(m,spine,stone,v(.011,.452+.058*i,.058*s),
                    v(-.081,.541+.057*i,.14*s),.038,.029,8)
        # One tapered upper arm with a deltoid insertion and diverging
        # triceps heads. Cut the grooves into the mass, avoiding round cuffs.
        start = len(m.xyz)
        arm = [(b-.032*Y,.054,.06),(b,.073,.069),(b+v(.001,.043),.077,.072),
               (b+v(.005,.086),.097,.083),(b+v(.002,.126),.109,.091),
               (a+v(.035,-.106,.02*s),.112,.095),(a+v(.022,-.075,.022*s),.117,.102),
               (a+v(.01,-.035,.023*s),.132,.116),(a+v(-.004,.012,.018*s),.142,.125),
               (a+v(-.016,.057,.006*s),.135,.121),(a+v(-.024,.093,-.012*s),.107,.097),
               (a+v(-.031,.126,-.03*s),.067,.064),(a+v(-.038,.14,-.046*s),.025,.024)]
        m.loft(upper,stone,arm,64,STONE,smooth=5)
        section = np.array(m.xyz[start:])
        x,y,z = section.T
        lat = np.clip((s*z-.229)/.086,0,1)
        groove = np.exp(-((y-.652-.71*abs(x-.083))/.017)**2)
        ridge = np.exp(-((y-.626)/.082)**2-((x-.148)/.056)**2)
        cap = np.exp(-((y-.751)/.096)**2-((x-.079)/.059)**2)
        triceps = np.exp(-((y-.626)/.075)**2-((x-.023)/.044)**2)
        tendon = np.exp(-((y-.635)/.105)**2-((x-.076+.18*(y-.66))/.012)**2)
        z += s*lat*(.022*ridge+.022*cap-.023*groove+.016*triceps-.014*tendon)
        z -= s*.014*np.exp(-((y-.72)/.18)**2)
        x += .017*np.exp(-((y-.623)/.072)**2)*np.clip((x-.15)/.04,0,1)
        # Undercut the axilla and the insertion where the elbow folds.
        flexion = np.exp(-((y-.534-.096*(s*z-.22))/.026)**2)*np.clip((x-.122)/.058,0,1)
        x -= .018*flexion
        m.colours[start:] = list(np.array(m.colours[start:])*
              (1+lat*(.16*cap-.42*groove-.34*tendon)-.3*flexion)[:,None])
        m.xyz[start:] = list(section)
        for i, t in enumerate(np.clip((.561-y)/.102,0,1),start):
            if t > 0:
                m.bones[i] = (upper,fore,0,0)
                m.weights[i] = (1-t,t,0,0)
        # The forearm has a high extensor belly and narrows into the wrist.
        start = len(m.xyz)
        m.loft(fore,stone,[(hand-.011*Y,.065,.067),(hand+v(-.016,.051),.054,.058),
               (hand+v(-.046,.108),.057,.059),(.47*b+.53*hand,.083,.073),
               (.67*b+.33*hand,.101,.092),(.78*b+.22*hand,.106,.094),
               (.9*b+.1*hand,.097,.083),(b,.076,.068),(b+.037*Y,.057,.05)],
               52,STONE,smooth=5)
        section = np.array(m.xyz[start:])
        x,y,z = section.T
        u = x-.292+.47*(y-.109)
        exposed = np.clip((s*z-.198)/.078,0,1)
        # Cut two channels between the extensor cords. Taper the long
        # outer surface all the way to the tendons crossing the palm.
        belly = np.exp(-((y-.364)/.112)**2)
        fold = np.exp(-((u-.021-.22*(y-.32))/.011)**2)
        crest = np.exp(-((u+.014-.18*(y-.32))/.042)**2)
        z += s*exposed*belly*(.026*crest-.012*fold)
        m.xyz[start:] = list(section)
        m.colours[start:] = list(np.array(m.colours[start:])*
              (1+exposed*belly*(.14*crest-.46*fold))[:,None])
        for i in range(3):
            sweep(m,fore,stone,[b+v(.047-.034*i,.02,(.013+.018*i)*s),
                  .79*b+.21*hand+v(.082-.057*i,.026,(.032+.022*i)*s),
                  .57*b+.43*hand+v(.076-.06*i,0,(.038+.013*i)*s),
                  hand+v(.03-.026*i,.082,.046*s),hand+.049*side],
                  [.014,.026,.031,.016,.009],8,edge=rim)
        start = len(m.xyz)
        m.loft(thigh, stone, [(hip+v(-.024,-.154,.068*s),.026,.03,dark),
               (hip+v(-.041,-.131,.079*s),.092,.076),
               (hip+v(-.035,-.076,.091*s), .157, .139),
               (hip+.132*side, .18, .154), (knee+v(-.078,-.052), .167, .156),
               (knee+v(-.032,.034), .15, .132), (knee+.103*Y, .089, .083),
               (knee+.124*Y, .031, .032)], 48, STONE, smooth=5)
        section = np.array(m.xyz[start:])
        x,y,z = section.T
        haunch = np.clip((s*z-.353)/.094,0,1)
        line = y-.471-.79*x
        groove = np.exp(-((line+.043)/.012)**2)
        lobe = np.exp(-((line-.009)/.049)**2)
        z += s*haunch*(.031*lobe-.024*groove)
        m.xyz[start:] = list(section)
        m.colours[start:] = list(np.array(m.colours[start:])*(1+haunch*(.21*lobe-.39*groove))[:,None])
        spindle(m, thigh, stone, hip+v(-.098, -.151, .158*s), knee+.091*Y, .117, .109, 12)
        start = len(m.xyz)
        m.loft(shin, stone, [(ankle-.029*Y,.041,.046),(ankle, .064, .063),
               (ankle+v(.062, .087, .014*s), .064, .073),
               (knee+v(-.034, -.119, .068*s), .098, .089), (knee+v(.018,-.044,.054*s), .114, .1),
               (knee+v(.044,.045,.009*s), .081, .084)], 48, STONE, smooth=5)
        section = np.array(m.xyz[start:])
        x,y,z = section.T
        crest = np.exp(-((x+.227-.79*y)/.033)**2)*np.clip((s*z-.368)/.093,0,1)
        knee_fold = np.exp(-((y-.349-.68*abs(x-.053))/.018)**2)
        z += s*(.022*crest-.017*knee_fold*np.clip((s*z-.389)/.09,0,1))
        m.xyz[start:] = list(section)
        m.colours[start:] = list(np.array(m.colours[start:])*(1+.18*crest-.37*knee_fold)[:,None])
        spindle(m, shin, stone, ankle+.053*side, knee+v(.059, .037, .081*s), .043, .063, 10)
        spindle(m, shin, stone, knee+v(.069,-.071,.074*s), knee+v(.006,.109,.066*s), .074, .077, 10)
        talons(m, claw, hand, s, stone, rim, dark, True)
        talons(m, foot, ankle, s, stone, rim, dark, False)
        if black:
            vein(m,spine,X,[v(.2,.8,.111*s),v(.23,.777,.065*s),v(.25,.762,.048*s),
                            v(.21,.733),v(.21,.68)])
            vein(m,upper,side,[a+v(.074,.042),a+v(.054,.019),a+v(.019,-.008),
                                a+v(-.028,-.041)])
            vein(m,fore,side,[b+v(.011,-.102),b+v(.05,-.101),b+v(.061,-.129),
                              b+v(.117,-.149)])
            vein(m, spine, X, [v(.25, .769, .127*s), v(.266, .732, .087*s), v(.263, .722, .066*s),
                               v(.227, .689, .042*s), v(.19, .681), v(.164, .617)])
            vein(m, upper, side, [a+v(-.087, .069, .096*s), a+v(-.047, .043, .126*s),
                               a+v(.019, -.008, .145*s), a+v(.029, -.079, .126*s)])
            vein(m, fore, side, [b+.071*side, b+v(.052, -.076, .118*s),
                               b+v(.061, -.129, .103*s), b+v(.12, -.213, .059*s),
                               hand+v(.004, .098, .067*s)])
            vein(m,thigh,side,[hip+v(-.085,.087),hip+v(-.062,.051),hip+v(.021,.077),
                               hip+v(.053,.151),hip+v(.148,.189)])
            vein(m,shin,side,[knee+v(-.021,-.08),knee+v(-.062,-.142),
                              knee+v(-.11,-.159),ankle+v(.046,.089)])
        stone_wings(m, wing, fan, s, black, stone, rim, dark)
    sweep(m, tail, stone, [v(-.162, .312), v(-.273, .191), v(-.337, .133),
          v(-.47, .08), v(-.565, .077), v(-.662, .101), v(-.723, .158)],
          [.088, .076, .065, .053, .044, .024, .004], 11, edge=rim)


    tool_marks(m, black)


# The iron set has flared rolled lips and exposed rivets. The silver set has
# a sharp arris on each field and raised gilt foliage following the curvature.
class Forge:
    def __init__(self, m, royal):
        self.m, self.royal = m, royal
        self.mat = POLISHED if royal else METAL
        self.plate, self.trim, self.dark, self.bright = (
            ('c4bcba', 'eab44f', '433842', 'ffe193') if royal
            else ('807679', '936d56', '392c2b', 'c39979'))

    def shell(self, bone, center, profile, peak=0, keel=0, n=32, axis=Y, across=X):
        """Draw the lower lip into a point and raise the centre of a forged plate."""
        m = self.m
        first = len(m.xyz)
        axis = unit(axis)
        across = unit(across-axis*np.dot(axis, across))
        m.loft(bone, self.plate, [(center+axis*h, d, w, col) for h, d, w, col in profile],
               n, self.mat, axis, across)
        if peak or keel:
            for i in range(first, len(m.xyz)):
                facing = max(0, cos(tau*(i-first)/n))
                m.xyz[i] += peak*facing**5*axis+keel*facing**12*across

    def boss(self, joint, p, normal, radius=.011):
        d = unit(normal)
        u = Z if abs(d[2]) < .9 else Y
        self.m.loft(joint, self.trim, [(p+d*radius*t, radius*r, radius*r, col)
            for t, r, col in ((-.23, 1.13, self.dark), (.14, 1.18, self.dark), (.24, 1.05, self.trim),
                              (.43, .95, self.trim), (.78, .65, self.bright), (.88, .33, self.bright))],
            10, self.mat, d, u)

    def studs(self, joint, base, depth, width, count, peak=0, axis=Y, across=X):
        other = np.cross(unit(axis), unit(across))
        for i in range(count):
            angle = tau*i/count
            x, z = cos(angle), sin(angle)
            normal = unit(x*across+z*other)
            self.boss(joint, base+depth*x*across+width*z*other+peak*max(0, x)**5*axis,
                      normal, .0095)

    def foliage(self, bone, p, normal, size, rise=Y, curvature=.25):
        """Emboss an acanthus spray on a curved field. Sweep each leaf up off
        the stem and turn its split tip back over the neighbouring lobe."""
        normal = unit(normal)
        up = unit(rise-np.dot(rise, normal)*normal)
        cross = np.cross(up, normal)

        def at(x, y, depth=0):
            return p+size*(up*y+cross*x+normal*(depth-curvature*(x*x+y*y*.57)))

        sweep(self.m, bone, self.trim, [at(0, h, .018) for h in (-.48, -.21, 0, .28, .5)],
              [size*r for r in (.046, .033, .027, .023, .001)], 8, self.mat, EDGE)
        for t in SIDES:
            for i in range(3):
                root = -.43+.241*i
                fan = (1-.132*i)*t
                points = [at(fan*x, root+y, d) for x, y, d in
                          [(0, 0, .012), (.069, .131, .036), (.177, .212, .048),
                           (.281, .261, .065), (.335, .335, .063), (.305, .412, .05)]]
                sweep(self.m, bone, self.trim, points,
                      [(size*w, size*h) for w, h in ((.021, .014), (.04, .023), (.047, .029),
                       (.059, .031), (.029, .019), (.002, .002))], 8, self.mat, EDGE, up)
                self.m.vane(bone, points[1], at(.294*fan, root+.137, .061), size*.04,
                            normal, BRONZE, EDGE, self.mat, .64)
            self.m.vane(bone, at(0, .129, .016), at(.091*t, .533, .027), size*.05,
                        normal, self.trim, EDGE, self.mat, .76)

    def shield(self, bone, p, depth, width, height):
        """Pointed poleyn or fauld with a recessed field behind a returned rim."""
        m = self.m
        outline = [(0, .66), (.34, .584), (.74, .44), (1, .19), (.97, -.071), (.91, -.29),
                   (.71, -.412), (.51, -.51), (.264, -.668), (0, -.87)]
        outline += [(-z, y) for z, y in outline[-2:0:-1]]
        rings = [(.176, 0, self.plate), (.54, 0, self.plate), (.842, 0, self.plate),
                 (.884, .003, self.trim), (.917, .009, self.bright), (1, .007, self.trim),
                 (1.019, -.002, self.dark), (.994, -.023, self.dark), (.69, -.049, self.dark)]
        peak = m.point(bone, p+X*depth*1.12, self.plate, self.mat)
        for f, lift, col in rings:
            for z, y in outline:
                x = depth*(1.12-.49*(z*f)**2-.29*(y*f)**2-.109*abs(z*f))
                m.point(bone, p+v(x+lift, height*y*f, width*z*f), col, self.mat)
        bottom = m.point(bone, p+.26*depth*X, self.dark, self.mat)
        n = len(outline)
        for i in range(n):
            j = (i+1) % n
            a, b = peak+1+i, peak+1+j
            m.tris.extend([(peak, a, b), (bottom, bottom-n+j, bottom-n+i)])
            for _ in range(len(rings)-1):
                m.tris.extend([(a, a+n, b), (b, a+n, b+n)])
                a, b = a+n, b+n
        if self.royal:
            self.foliage(bone, p+v(1.13*depth, -.054*height), X, height*.91)
        else:
            for s in SIDES:
                self.boss(bone, p+v(.862*depth, .218*height, s*.592*width), X+.64*s*Z)


def helm(f, head):
    m = f.m
    iron, trim, dark = f.plate, f.trim, f.dark
    c = v(.031, 1.063)
    # A fully recessed, blackened liner shows through the cut metal. The visor
    # slit wraps around the temples of the iron suit. The gilt bevor leaves
    # a tapering vertical opening below it.
    f.shell(head, c, [(-.119, .086, .091, dark), (-.102, .096, .102, CAVITY),
            (-.042, .107, .103, CAVITY), (.039, .107, .106, CAVITY),
            (.074, .089, .096, dark)], keel=.001)
    slope = -.026 if f.royal else -.004
    f.shell(head, c, [(.018, .107, .108, CAVITY), (.021, .126, .125, dark),
            (.027, .133, .129, trim if f.royal else iron), (.035, .136, .127, f.bright if f.royal else iron),
            (.043, .131, .124, trim if f.royal else iron), (.048, .128, .123, iron),
            (.061, .123, .12, iron), (.076, .114, .111, iron), (.091, .105, .102, iron),
            (.106, .09, .088, iron), (.121, .068, .069, iron), (.131, .039, .041, iron),
            (.134, .017, .017, iron)], slope, .013 if f.royal else 0, 40)
    def cheek(t, angle, r=0):
        front = max(0, cos(angle))
        d = (.13-.006*t+.013*front**6) if f.royal else .113+.004*(1-t)
        h = -.109+.105*t+.041*max(0, min(1, (abs(angle)-.762)*2.5))**2*t
        if f.royal:
            h -= .026*front**6
        return c+v((d+r)*cos(angle), h, (.119-.007*t+r)*sin(angle))
    n = 48
    gap = .151 if f.royal else .005
    profile = [(0, -.016, dark), (0, .003, trim), (.034, .006, f.bright),
               (.086, .005, trim), (.107, .002, iron), (.74, 0, iron), (.961, .001, iron),
               (1, 0, trim if f.royal else dark), (1, -.016, dark)]
    first = len(m.xyz)
    for i in range(n+1):
        a = gap+i*(tau-2*gap)/n
        for t, r, col in profile:
            m.point(head, cheek(t, a if a <= tau/2 else a-tau, r), col, f.mat)
        if i:
            m.join(first+(i-1)*len(profile), len(profile))
    for j in range(1, len(profile)-1):
        last = first+n*len(profile)
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])
    if f.royal:
        for s in SIDES:
            rail = [cheek(t, gap*s, .003) for t in (0, .085, .27, .61, .94, 1)]
            sweep(m, head, trim, rail, [.008, .009, .006, .007, .01, .007], 10, f.mat, EDGE)
            # Eyebrow scrolls return towards the crown.
            sweep(m, head, trim, [c+v(.15, .005, .006*s), c+v(.138, .024, .044*s),
                  c+v(.11, .049, .079*s), c+v(.063, .056, .114*s),
                  c+v(.028, .077, .105*s)], [.01, .009, .01, .009, .002], 9, f.mat, EDGE)
            f.foliage(head, c+v(.103, .061, .07*s), X+.84*Z*s+.51*Y, .081)
        sweep(m, head, trim, [c+v(.143, .007), c+v(.124, .056), c+v(.088, .112),
              c+v(.036, .143), c+v(-.025, .146), c+v(-.078, .121), c+v(-.119, .066)],
              [(.012,.009), (.013,.018), (.014,.019), (.015,.021), (.014,.02),
               (.01,.015), (.004,.004)], 12, f.mat, EDGE)
    else:
        for s in SIDES:
            for i in range(4):
                a = s*(1.21+.484*i)
                f.boss(head, cheek(.55, a), v(cos(a), 0, sin(a)), .007)


def breastplate(f, spine):
    m = f.m
    iron, trim, dark = f.plate, f.trim, f.dark
    m.loft(spine, dark, [(v(0, .379), .137, .176, dark, 0), (v(0, .51), .156, .184),
                         (v(0, .664), .151, .176), (v(0, .899), .168, .221)], 24, METAL)
    # Overlapping abdominal lames cover the waist through the back swing.
    for i in range(2 if f.royal else 1):
        f.shell(spine, v(0, .571+.064*i), [(-.007,.161,.173,dark), (0,.173,.186,trim),
                (.009,.181,.199,trim), (.017,.184,.198,iron), (.035,.18,.196,iron),
                (.081,.177,.192,iron), (.142,.186,.201,iron), (.146,.161,.176,dark)],
                -.041 if f.royal else 0, .009)
    # A raised midrib sweeps into the keel of the enchanted cuirass.
    peak = -.054 if f.royal else .047
    keel = .024 if f.royal else .007
    f.shell(spine, v(0, .681), [
            (-.027,.179,.197,dark), (-.023,.19,.207,trim), (-.015,.198,.214,trim),
            (-.004,.2,.217,f.bright if f.royal else iron), (.001,.199,.219,iron),
            (.022,.199,.225,iron), (.044,.203,.231,iron), (.089,.209,.242,iron),
            (.124,.214,.249,iron), (.16,.211,.251,iron), (.181,.205,.251,iron),
            (.203,.193,.245,iron), (.222,.178,.228,iron), (.246,.153,.207,iron),
            (.262,.141,.182,iron), (.264,.127,.164,dark)], peak, keel, 48)
    if f.royal:
        f.foliage(spine, v(.237, .758), X, .211, curvature=.366)
        for s in SIDES:
            # Gilded rims follow the arm openings.
            sweep(m, spine, trim, [v(.113,.681,.191*s), v(.155,.73,.162*s),
                  v(.163,.809,.165*s), v(.151,.88,.166*s), v(.092,.932,.177*s),
                  v(.033,.943,.184*s)], [.012,.017,.017,.014,.014,.009], 12, f.mat, EDGE)
            f.foliage(spine, v(.157,.84,.166*s), unit(X+.68*s*Z), .114, Y-.21*s*Z)
    else:
        f.studs(spine, v(0,.691), .202, .22, 25, peak)
        for s in SIDES:
            for i, (x, z) in enumerate(((.121,.18),(.132,.178),(.144,.177),
                                        (.153,.172),(.148,.171),(.129,.166))):
                f.boss(spine, v(x, .719+.034*i, z*s), X+.65*s*Z)
    f.shell(spine, v(0,.925), [(-.023,.153,.166,dark), (-.017,.17,.181,trim),
            (-.008,.173,.183,trim), (.003,.173,.18,iron), (.038,.152,.153,iron),
            (.055,.141,.143,iron), (.064,.136,.136,trim), (.071,.134,.133,trim),
            (.073,.116,.117,dark)], -.029, .003, 36)
    if not f.royal:
        f.studs(spine, v(0,.944), .166, .166, 19, -.029)
    f.shell(0, v(0,.416), [(-.014,.146,.212,dark), (-.008,.173,.225,trim),
            (.012,.181,.231,iron), (.048,.181,.221,iron), (.117,.169,.196,iron),
            (.154,.163,.186,dark)], -.057)
    f.shield(0, v(.095,.47), .114, .126, .145)
    f.shell(spine, v(0,.559), [(-.022,.177,.201,dark), (-.014,.19,.211,trim),
            (.003,.193,.214,iron), (.026,.19,.208,iron), (.029,.187,.209,trim),
            (.034,.179,.199,dark)], -.013)
    if not f.royal:
        f.studs(spine, v(0,.569), .194, .212, 18, -.013)
    m.vane(spine, v(-.189,.904), v(-.201,.576), .079, -X, '2847aa', '385dca', TEAM, .51)


def sabaton(f, s, thigh, shin, foot):
    m = f.m
    hip, knee, ankle = [m.joints[j][2] for j in (thigh, shin, foot)]
    iron, trim, dark = f.plate, f.trim, f.dark
    m.loft(thigh, iron, [(knee-.029*Y,.079,.084,dark), (knee+.028*Y,.088,.09,dark),
           (knee+.039*Y,.098,.098,trim), (knee+.049*Y,.101,.1,iron),
           (.58*knee+.42*hip,.109,.106), (hip,.128,.119)], 24, f.mat)
    for i in range(2):
        center = hip+v(.029, -.066*i, .043*s)
        f.shell(thigh, center, [(-.019,.103,.096,dark), (-.017,.121,.113,trim),
                (-.009,.122,.114,trim), (.001,.118,.112,iron), (.038,.114,.104,iron),
                (.072,.099,.098,iron), (.087,.086,.084,dark)], -.021)
        if not f.royal:
            f.studs(thigh, center+.006*Y, .121, .112, 9, -.021)
    m.loft(shin, iron, [(ankle-.007*Y,.094,.082,trim), (ankle+.003*Y,.098,.087,trim),
           (ankle+.014*Y,.095,.081), (.77*ankle+.23*knee,.073,.072),
           (.66*ankle+.34*knee,.069,.069), (.39*ankle+.61*knee,.084,.093),
           (.21*ankle+.79*knee,.095,.098), (knee,.082,.088,dark)], 24, f.mat)
    f.shell(shin, knee+.016*X, [(-.059,.087,.088,dark), (-.049,.091,.11,trim),
            (-.035,.097,.117,iron), (.019,.102,.116,iron), (.041,.096,.112,iron),
            (.052,.09,.11,trim), (.063,.071,.091,dark)], -.029)
    f.shield(shin, knee+v(.046,-.002), .105, .114, .102)
    # A rolled edge fits the calf over the movable instep. A second swept
    # ridge protects the exposed shin between the poleyn and the ankle.
    f.shell(shin, ankle+.029*Y, [(-.018,.083,.086,dark), (-.017,.101,.094,trim),
            (-.009,.105,.094,trim), (.008,.099,.092,iron), (.024,.093,.088,iron),
            (.029,.092,.084,trim), (.034,.081,.072,dark)], .023)
    sweep(m, shin, iron, [ankle+v(.089,.043), .69*ankle+.31*knee+.077*X,
          .5*(ankle+knee)+.081*X, knee+v(.087,-.066)], [(.019,.011),(.024,.017),
          (.028,.021),(.046,.021)], 12, f.mat, trim)
    for t in SIDES:
        f.boss(shin, knee+v(.019,.009,.113*t), Z*t, .023)
    toe = v(.078,0,.012*s)
    m.loft(foot, iron, [(ankle+toe-.079*Y,.158,.096,dark),
           (ankle+toe-.073*Y,.165,.099,dark), (ankle+toe-.061*Y,.166,.101,trim),
           (ankle+toe-.055*Y,.166,.102,iron), (ankle+toe-.03*Y,.151,.093),
           (ankle+.56*toe+.008*Y,.129,.091), (ankle+.036*Y,.079,.076)], 32, f.mat)
    for j in range(3):
        center = ankle+v(.072+.049*j, -.012-.019*j, .011*s)
        f.shell(foot, center, [(-.018,.073,.098,dark), (-.013,.081,.103,trim),
                (.004,.082,.103,iron), (.019,.076,.094,iron), (.037,.062,.074,iron),
                (.046,.034,.036,iron)], -.009, n=32)
        # Articulated toe caps have an arched edge turned down at the sides.
        arc = np.linspace(-1.39, 1.39, 19)
        sweep(m, foot, trim, [center+v(.054*cos(a), .039*cos(a), .098*sin(a)) for a in arc],
              [.005]*len(arc), 8, f.mat, f.bright)
        if not f.royal:
            f.boss(foot, center+v(.041,.011,.087*s), Z*s, .009)


def pauldron(f, s, upper, fore, grip):
    m = f.m
    shoulder, elbow, hand = [m.joints[j][2] for j in (upper, fore, grip)]
    side = s*Z
    iron, trim, dark = f.plate, f.trim, f.dark
    m.tube(upper, dark, shoulder, elbow, .108, .088, 22, METAL)
    for i in range(2 if f.royal else 1):
        f.shell(upper, shoulder+v(0,-.116-i*.052,s*(.053+.028*i)),
                [(-.036,.102,.093,dark), (-.03,.124,.112,trim), (-.023,.129,.117,trim),
                 (-.015,.128,.115,iron), (.024,.116,.107,iron), (.064,.109,.101,iron)], .021)
    dome = shoulder+.039*side
    f.shell(upper, dome, [(-.099,.153,.126,dark), (-.09,.176,.151,trim),
            (-.082,.182,.159,trim), (-.076,.181,.159,f.bright if f.royal else iron),
            (-.069,.177,.156,iron), (-.042,.174,.155,iron), (-.014,.169,.154,iron),
            (.02,.161,.151,iron), (.053,.148,.142,iron), (.081,.13,.129,iron),
            (.104,.102,.102,iron), (.119,.072,.077,iron), (.127,.035,.038,iron)], .029, n=40)
    if f.royal:
        for angle in (-.71, .1, .93):
            d = cos(angle)*side+sin(angle)*X
            f.foliage(upper, dome+(.151+.014*sin(angle)**2)*d-.009*Y, unit(d+.16*Y),
                      .132, curvature=.43)
        # A separate upstanding guard curls in toward the neck.
        m.loft(upper, iron, [(shoulder+v(0,-.042,.023*s),.173,.094,trim),
               (shoulder+v(0,.039,.023*s),.155,.095),
               (shoulder+v(0,.122,.009*s),.132,.056),
               (shoulder+v(0,.172,.003*s),.081,.025,iron),
               (shoulder+v(0,.192,0),.036,.016,trim)], 28, f.mat, smooth=3)
        path = [shoulder+v(.161*cos(a), .189*sin(a), .017*s) for a in np.linspace(.035, 3.116, 22)]
        sweep(m, upper, trim, path, [.012]*len(path), 10, f.mat, EDGE)
    else:
        f.studs(upper, dome-.054*Y, .175, .155, 17, .029)
    axis = unit(hand-elbow)
    across = unit(np.cross(Z, axis))
    spindle(m, fore, dark, elbow-.109*axis, elbow+.123*axis, .107, .102, 20, METAL)
    length = np.linalg.norm(hand-elbow)
    f.shell(fore, elbow, [(-.036,.091,.091,dark), (-.03,.122,.121,trim),
            (-.023,.124,.123,trim), (-.017,.122,.121,iron), (.011,.124,.123,iron),
            (.048,.121,.119,iron), (.076,.108,.107,iron), (.129,.086,.087,iron),
            (length-.033,.075,.078,dark)], .013, n=32, axis=axis, across=across)
    f.shell(fore, hand, [(-.098,.083,.086,dark), (-.093,.099,.095,trim),
            (-.083,.1,.095,iron), (-.057,.106,.102,iron),
            (-.043,.108,.099,trim), (-.037,.108,.099,trim),
            (-.029,.089,.073,dark)], .006, n=32, axis=axis, across=across)
    if f.royal:
        f.foliage(fore, elbow+side*.124, side, .105, rise=axis)
        f.foliage(fore, elbow+across*.125, across, .103, rise=axis)
    else:
        f.studs(fore, elbow+.007*axis, .124, .122, 12, .013, axis, across)
        f.studs(fore, hand-.061*axis, .104, .1, 11, .006, axis, across)


def gauntlet(f, s, fore, grip, carry):
    m = f.m
    elbow, hand = m.joints[fore][2], m.joints[grip][2]
    wrist = unit(hand-elbow)
    iron, trim, dark = f.plate, f.trim, f.dark
    # The sword and all four curled fingers share a transverse axis. Each
    # phalanx has its own overlapping plate above the black leather glove.
    d = unit(v(1, .387, -.31)) if carry else unit(v(1, .294, -.146*s))
    up = unit(np.cross(Z, d))
    side = s*np.cross(d, up)
    m.loft(grip, iron, [(hand-.076*wrist,.074,.071,dark), (hand-.051*wrist,.079,.074,iron),
           (hand-.013*wrist,.096,.083,iron), (hand+.025*wrist,.095,.082,trim),
           (hand+.045*wrist,.084,.076,dark)], 24, f.mat, wrist, X)
    if not carry:
        # Bring the thumb across a closed fist instead of leaving a gap
        # where the hilt would be on the sword hand.
        spindle(m, grip, dark, hand-.085*d-.025*up, hand+.085*d-.025*up, .047, .057,
                12, METAL, up)
    for i in range(4):
        p = hand+.045*(i-1.5)*d
        path = [p+x*up+y*side for x, y in [(.037,.045), (.002,.076), (-.035,.074),
                (-.072,.053), (-.078,.008), (-.067,-.036), (-.03,-.05)]]
        sweep(m, grip, dark, path, [.02]*len(path), 10, METAL, across=d)
        for j in range(3):
            a, b, c = path[2*j:2*j+3]
            sweep(m, grip, iron, [a, .681*a+.319*b, b, .34*b+.66*c, c],
                  [(.019,.022), (.023,.028), (.023,.026), (.022,.023), (.019,.019)],
                  12, f.mat, trim, d)
        spindle(m, grip, iron, p+.041*side+.056*up, path[1]-.018*up, .025, .026, 10,
                f.mat, across=d, edge=trim)
    thumb = [hand+.038*d-.034*side+.041*up, hand+.085*d-.052*side+.009*up,
             hand+.106*d-.042*side-.029*up, hand+.103*d-.012*side-.071*up,
             hand+.059*d+.041*side-.086*up, hand+.011*d+.051*side-.083*up]
    sweep(m, grip, dark, thumb, [.027]*6, 12, METAL)
    sweep(m, grip, iron, thumb[:4], [.035,.039,.038,.03], 16, f.mat, trim)
    sweep(m, grip, iron, thumb[3:], [.034,.031,.023], 16, f.mat, trim)
    if carry:
        sword(f, grip, hand, d, up, side)


def sword(f, grip, hand, d, across, normal):
    """The animated suit's short, broad blade has two ground bevels and a
    raised central ridge. The gilt guard follows the lobes in the portrait."""
    m = f.m
    guard = hand+.144*d
    m.tube(grip,'412014',hand-.167*d,guard,.028,n=28)
    for j in range(13):
        a = hand+(-.135+.021*j)*d
        m.tube(grip,BRONZE,a,a+.004*d,.029,n=22,finish=METAL)
    pommel = [(-.225,.006,BRONZE),(-.222,.014,EDGE),(-.217,.019,GOLD),
              (-.212,.022,GOLD),(-.207,.021,BRONZE),(-.205,.023,GOLD),
              (-.197,.039,EDGE),(-.187,.046,GOLD),(-.181,.047,GOLD),
              (-.177,.046,BRONZE),(-.169,.049,GOLD),(-.165,.05,EDGE),
              (-.159,.047,GOLD),(-.149,.033,BRONZE),(-.142,.032,BRONZE),
              (-.136,.037,GOLD),(-.129,.037,EDGE),(-.125,.03,BRONZE)]
    m.loft(grip,GOLD,[(hand+t*d,r,r,col) for t,r,col in pommel],
           40,POLISHED,d,across,.081)
    # A spiral wire turns over the leather tang. Spiral ends disappear
    # into the ferrules instead of ending in an exposed cylinder.
    winding = []
    for t in np.linspace(0,1,161):
        a = 10*t*tau
        x = -.13+.239*t
        winding.append(hand+x*d+.028*(normal*cos(a)+across*sin(a)))
    sweep(m,grip,'976336',winding,[.0015]*len(winding),6,METAL,GOLD,d)
    # The flats catch a darker reflection than the silver cutting edges.
    section = [(-1,0),(-.986,-.06),(-.752,-.52),(-.735,-.54),(-.718,-.53),
               (-.105,-.919),(-.027,-.958),(0,-1),(.027,-.958),(.105,-.919),
               (.718,-.53),(.735,-.54),(.752,-.52),(.986,-.06),(1,0)]
    section += [(x,-y) for x,y in section[-2:0:-1]]
    start = len(m.xyz)
    stations = [(0,.048,.015),(.036,.054,.017),(.054,.055,.018),
                (.069,.055,.018),(.081,.054,.018),(.093,.053,.018),
                (.186,.052,.017),(.282,.051,.016),(.396,.049,.015),
                (.439,.047,.014),(.453,.045,.013),(.473,.038,.011),
                (.528,.015,.006),(.553,.001,.001)]
    for i,(offset,width,depth) in enumerate(stations):
        for x,y in section:
            color = ('fffdf4' if abs(x)>.75 else '77767e' if abs(x)>.7 else
                     'eff4ff' if abs(x)<.03 else 'c6cee0')
            m.point(grip,guard+offset*d+x*width*across+y*depth*normal,color,POLISHED)
        if i:
            m.join(start+(i-1)*len(section),len(section))
    for i in range(1,len(section)-1):
        end = start+(len(stations)-1)*len(section)
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
    # Cast diamond langets on both sides. A swept, collared quillon sits
    # close to the fist, with a returned finial at each end.
    m.loft(grip,GOLD,[(guard+h*d,a,b,col) for h,a,b,col in [
           (-.053,.032,.031,BRONZE),(-.044,.039,.037,EDGE),(-.037,.04,.038,GOLD),
           (-.016,.063,.041,GOLD),(-.008,.076,.039,EDGE),(.003,.084,.037,GOLD),
           (.022,.073,.03,BRONZE),(.029,.069,.027,EDGE),(.033,.063,.023,GOLD)]],
           36,POLISHED,d,across)
    for s in SIDES:
        path = [guard+t*d+w*s*across for t,w in [(0,0),(.002,.047),(.004,.069),
               (.011,.091),(.021,.111),(.019,.126),(.007,.131),(-.002,.125)]]
        sweep(m,grip,GOLD,path,[.034,.03,.021,.015,.019,.016,.009,.004],
              22,POLISHED,EDGE,normal)
        for t in SIDES:
            f.boss(grip,path[4]+.017*t*normal,t*normal,.009)
            scroll = [(0,.012,.043),(.022,.028,.034),(.026,.049,.026),
                      (.017,.072,.022),(.004,.078,.018),(-.004,.07,.018)]
            sweep(m,grip,GOLD,[guard+x*d+y*t*across+z*s*normal for x,y,z in scroll],
                  [.009,.01,.009,.011,.008,.004],10,POLISHED,EDGE)
        f.boss(grip,guard+.041*s*normal,s*normal,.026)
        f.boss(grip,guard+.064*s*normal,s*normal,.011)
        # A fine pair of cut fullers converges at the shoulder of the
        # point. Their ends turn back into the flats before the bevel.
        for t in SIDES:
            path = []
            for h,w,r in stations[2:12]:
                a = .35 if h <= .39 else .35-2.8*(h-.39)
                path.append(guard+d*h+t*a*w*across+s*(.984-.63*a)*r*normal)
            sweep(m,grip,'878795',path,[.0004]+[.00145]*8+[.0004],
                  7,POLISHED,'eaedfa',normal)


def visor(f, head):
    """Two forged shells with a real ocular cut. The enchanted suit's
    pointed bevor has a continuous open throat below the bridge."""
    m, royal = f.m, f.royal
    c = v(.031,1.063)
    plate, gold = f.plate, f.trim
    edge = gold if royal else plate
    f.shell(head,c,[(-.125,.094,.1,CAVITY),(-.097,.103,.106,CAVITY),
            (.033,.109,.106,CAVITY),(.072,.093,.092,CAVITY)],n=64)
    slope = -.03 if royal else 0
    f.shell(head,c,[(.017,.107,.106,CAVITY),(.017,.119,.116,f.dark),
            (.018,.126,.122,edge),(.021,.129,.124,edge),
            (.026,.13,.125,f.bright if royal else plate),(.033,.13,.125,edge),
            (.036,.129,.124,edge),(.038,.127,.123,plate),
            (.053,.125,.121,plate),(.07,.121,.118,plate),(.085,.115,.111,plate),
            (.104,.102,.098,plate),(.12,.085,.081,plate),(.132,.066,.062,plate),
            (.14,.045,.043,plate),(.145,.022,.021,plate),(.146,.008,.008,plate)],
            slope,.017 if royal else 0,n=96)
    def cheek(angle,t,r):
        front = max(0,cos(angle))
        d = .13+.011*front**6 if royal else .128
        rise = min(1,max(0,(abs(angle)-.79)/.094))
        h = -.116+(.111+.041*rise)*t+slope*front**6
        return c+v((d+r-.003*t)*cos(angle),h,(.127+r-.006*t)*sin(angle))
    gap = .197 if royal else 0
    profile = [(0,-.013,f.dark),(0,0,edge),(.025,.003,edge),(.061,.003,edge),
               (.088,.002,edge),(.107,.001,plate),(.24,0,plate),(.55,0,plate),
               (.82,0,plate),(.936,0,plate),(.947,.001,edge),(.989,.001,edge),
               (1,0,edge),(1,-.005,f.dark),(1,-.017,CAVITY)]
    start = len(m.xyz)
    n = 120
    for i,angle in enumerate(np.linspace(gap,tau-gap,n+1)):
        a = angle if angle<=tau/2 else angle-tau
        for t,r,color in profile:
            m.point(head,cheek(a,t,r),color,f.mat)
        if i:
            m.join(start+(i-1)*len(profile),len(profile))
    for j in range(1,len(profile)-1):
        end = start+n*len(profile)
        m.tris.extend([(start,start+j+1,start+j),(end,end+j,end+j+1)])
    for s in SIDES:
        # Follow the ocular with turned steel. A shadow line between the
        # rolled edge and the forged cheek gives the slit physical depth.
        span = np.linspace(gap,.787,27)
        for t,radius,paint in ((.878,.0019,f.dark),(.974,.0034,edge)):
            path = [cheek(s*a,t,.0006) for a in span]
            sweep(m,head,paint,path,[radius]*len(path),10,f.mat,
                  EDGE if royal and t>.9 else None,Y)
        # Curl the vertical hem at the return into the shadow of the skull.
        path = [cheek(s*a,1,-.002) for a in np.linspace(.777,.907,22)]
        sweep(m,head,edge,path,[.0034]*len(path),9,f.mat,across=X)
        # Riveted pivot pin and washer on either temple.
        p = cheek(1.38*s,.566,.001)
        axis = unit(v(.21,0,s))
        m.loft(head,edge,[(p+axis*h,r,r,color) for h,r,color in [
            (-.005,.014,f.dark),(.001,.014,f.dark),(.002,.012,edge),
            (.004,.012,edge),(.005,.009,plate),(.006,.007,f.dark)]],
            28,f.mat,axis,Y)
        f.boss(head,p+.005*axis,axis,.007)
        for i in range(4):
            a = s*(.6+.64*i)
            f.boss(head,cheek(a,.25,0),v(cos(a),0,sin(a)),.004)
        if royal:
            rail = [cheek(gap*s,t,.002) for t in (0,.032,.29,.58,.96,1)]
            sweep(m,head,gold,rail,[.005,.006,.005,.005,.006,.006],16,f.mat,EDGE)
            sweep(m,head,gold,[c+v(.14,.009,.006*s),c+v(.133,.02,.046*s),
                  c+v(.115,.033,.066*s),c+v(.091,.045,.094*s),
                  c+v(.071,.061,.099*s),c+v(.054,.074,.102*s)],
                  [.007,.007,.006,.01,.006,.001],16,f.mat,EDGE)
            f.foliage(head,c+v(.108,.063,.065*s),X+.7*s*Z+.5*Y,.079)
        else:
            # Interlocked halves of the forged iron bevor.
            path = [cheek(s*1.72,t,.001) for t in np.linspace(.049,.938,13)]
            sweep(m,head,f.dark,path,[.0023]*len(path),7,METAL)
            for t in (.354,.585,.792):
                f.boss(head,cheek(s*1.86,t,.001),v(-.29,0,s),.005)
    if royal:
        # Raised comb seated into the skull, two chased flutes on each side.
        ridge = [(.143,.002),(.136,.032),(.126,.055),(.11,.082),(.092,.109),
                 (.068,.126),(.041,.139),(0,.148),(-.041,.14),(-.082,.12),
                 (-.112,.087),(-.125,.046)]
        sweep(m,head,gold,[c+v(x,y) for x,y in ridge],
              [(.008,.009)]+[(.013,.009)]*10+[(.009,.008)],20,f.mat,EDGE,Z)
        for s in SIDES:
            sweep(m,head,gold,[c+v(x,y,.012*s) for x,y in ridge],
                  [.002]+[.004]*10+[.002],10,f.mat,EDGE,Z)


def articulated_glove(f,s,fore,grip,carry):
    """Metacarpal shield, overlapping phalanges and a thumb folding across
    the index finger. The hilt passes through the hollow of the closed hand."""
    m = f.m
    elbow,hand = m.joints[fore][2],m.joints[grip][2]
    wrist = unit(hand-elbow)
    axis = unit(v(1,.387,-.31)) if carry else unit(v(1,.24,-.084*s))
    up = unit(np.cross(Z,axis))
    side = s*np.cross(axis,up)
    trim = f.trim if f.royal else f.plate
    m.loft(grip,f.dark,[(hand+wrist*h,a,b) for h,a,b in [
        (-.09,.068,.07),(-.068,.08,.07),(-.021,.086,.061),
        (.011,.088,.059),(.032,.077,.055)]],32,f.mat,wrist,X,smooth=3)
    # Raised knuckle ridges across the back of the hand.
    f.shell(grip,hand,[(-.086,.072,.077,f.dark),(-.061,.08,.074,trim),
            (-.042,.088,.071,f.plate),(-.009,.095,.073,f.plate),
            (.002,.098,.074,trim),(.006,.097,.073,trim),
            (.009,.092,.063,f.dark)],axis=wrist,across=axis,n=48)
    if not carry:
        spindle(m,grip,f.dark,hand-.083*axis-.029*up,hand+.081*axis-.029*up,
                .046,.055,14,METAL,up)
    def splint(path,span,width):
        # Flatten the top of each plate, leaving a separate narrow folded
        # edge at both sides and a recessed black leather liner below.
        academy = m.name in ('iron-golem','animated-armor')
        sweep(m,grip,f.dark,path,[(.79 if academy else .5)*width]*len(path),
              12,METAL,across=span)
        for a,b,c in zip(path[::2],path[1::2],path[2::2]):
            profile = [(0,.86,f.dark),(.04,.98,trim),(.11,1,trim),
                       (.15,1,f.plate),(.5,.99,f.plate),(.85,.96,f.plate),
                       (.95,.93,trim),(.98,.89,trim),(1,.81,f.dark)]
            if academy:
                # The leading lip arches over the end of the next digit.
                # Fold it back under, leaving a separate shadowed joint.
                profile[:1] = [(-.041,.73,f.dark),(-.043,.87,trim),
                               (-.011,.98,trim),(.018,1.012,f.bright)]
                profile.insert(7,(.32,1.016,f.plate))
            start = len(m.xyz)
            for i,(t,r,col) in enumerate(profile):
                center = a*(1-t)**2+2*b*t*(1-t)+c*t*t
                d = unit((b-a)*(1-t)+(c-b)*t)
                u = unit(span-d*np.dot(d,span))
                n = np.cross(d,u)
                for j in range(24):
                    x,y = cos(j*tau/24),sin(j*tau/24)
                    bevel = (abs(x)**4+abs(y)**4)**(-.25)
                    m.point(grip,center+width*r*bevel*(x*u+1.12*y*n),col,f.mat)
                if i:
                    m.join(start+24*(i-1),24)
            end = start+24*(len(profile)-1)
            for j in range(1,23):
                m.tris.extend([(start,start+j+1,start+j),(end,end+j,end+j+1)])
    for i,offset in enumerate((-.069,-.024,.022,.066)):
        p = hand+offset*axis
        length = (.86,.99,1.,.945)[i]
        path = [p+x*up*length+.88*y*side for x,y in [
                (.039,.051),(.026,.079),(-.015,.079),(-.058,.08),
                (-.076,.054),(-.095,.032),(-.088,-.005),
                (-.084,-.044),(-.042,-.052)]]
        splint(path,axis,.021 if i else .0195)
        f.boss(grip,path[2]+side*.023,side,.0055)
        sweep(m,grip,trim,[p+.061*side+.056*up,p+.068*side+.042*up,
              p+.077*side+.029*up,p+.08*side+.017*up,p+.081*side+.011*up],
              [.004,.005,.006,.005,.002],10,f.mat)
    thumb = [hand+x*axis+y*up+z*side for x,y,z in [
        (.047,.026,-.036),(.086,.004,-.045),(.096,-.031,-.042),
        (.101,-.061,-.045),(.082,-.085,-.031),
        (.063,-.103,-.013),(.03,-.092,.007)]]
    if not carry:
        # Cinch the fingers into the palm, bringing the thumb pad over them.
        thumb = [p+(.016*up+.019*side) * sin(t*tau/12) for t,p in enumerate(thumb)]
        spindle(m,grip,f.plate,hand+.075*axis-.029*up,hand+.093*axis-.024*up,
                .043,.042,12,f.mat,up)
    splint(thumb,side,.027)
    f.boss(grip,thumb[2]+axis*.029,axis,.008)
    if carry:
        sword(f,grip,hand,axis,up,side)


def forged_suit(m, spine, head, limbs, royal):
    from roster.academy_plate import harness
    harness(m, spine, head, limbs, royal)


def plate_fit(m, head, limbs, royal):
    """Tailor the plates around the existing steel skeleton before the shared
    stance correction. Keep the sword and fingers together as one rigid grip."""
    original = np.asarray(m.xyz)
    points = original.copy()
    bind = np.asarray(m.bones)[:,0]
    h = points[:,1].copy()
    # Lengthen the visible thigh by raising the pointed fauld and taper the
    # belt under a broad breast. Roll the shoulders back into the axilla.
    stations = [0,.08,.23,.33,.41,.53,.6,.72,.84,.93,1.,1.16]
    stretch = [0,.075,.233,.335,.436,.547,.608,.72,.845,.94,1.,1.16]
    points[:,1] = np.interp(h, stations, stretch)
    points[:,0] *= np.interp(h, stations,
        [.84,.87,.88,.92,.9,.87,.83,.88,.91,.92,.91,.91])
    points[:,2] *= np.interp(h, stations,
        [.88,.89,.87,.9,.87,.86,.84,.91,.91,.9,.89,.89])
    skull = bind == head
    pts = points[skull]
    # Steel crown seated in the gorget. Counteract the rearward lean of
    # the tall suit, keeping the narrow ocular aligned with the face.
    pts[:,0] = .039+(pts[:,0]-.028)*(.92 if royal else .93)+.19*(pts[:,1]-1)
    pts[:,1] = 1.+(h[skull]-1)*.86
    pts[:,2] *= .92
    if not royal:
        taper = np.interp(h[skull], [1.046,1.083,1.107,1.153,1.197], [1.04,1.,.945,.994,1.])
        pts[:,0] = .048+(pts[:,0]-.048)*taper
        pts[:,2] *= taper
    points[skull] = pts
    badge = np.asarray([f[0] == TEAM for f in m.finish])
    points[badge,0] = np.interp(h[badge],[.55,.65,.75,.84,.91],[-.168,-.164,-.195,-.205,-.178]) + .29*(points[badge,0]+.17)
    for s in SIDES:
        thigh, shin, foot, upper, fore, grip = limbs[s]
        # A human elbow tapers inward toward the waist. The iron hands
        # hang below the belt without the padded roundness of the knuckles.
        for joint, scale, dy in ((grip,.81,-.026), (fore,.85,-.016), (upper,.88,0)):
            p = m.joints[joint][2]
            mask = bind == joint
            coords = original[mask]-p
            q = coords*v(scale, .84 if joint == grip else 1, scale)
            q += v(p[0],p[1]+dy,p[2]*(.84 if joint != upper else .9))
            if joint == upper:
                q[:,2] -= .042*s*np.clip((p[1]-q[:,1])/.2,0,1)
                q[:,0] -= .03*np.clip((q[:,1]-.65)/.24,0,1)
            points[mask] = q
        # Widen the top of the stance slightly, away from the poleyn lips.
        points[(bind == thigh) | (bind == shin),2] += .008*s
        points[bind == foot,2] += .005*s
    m.xyz = list(points)
