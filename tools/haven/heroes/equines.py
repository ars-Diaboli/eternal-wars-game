"""Mounted hero coursers. All dimensions use the combat workshop's bind space."""
from math import cos, sin, tau

import numpy as np

from generate import model
from equine_detail import living, saddle_cloth
from roster import necropolis, sylvan
from roster.necro_sculpt import ball, collar, curve, ring, tatter, ribbon
from skin import (BOOT, GOLD, EDGE, FUR, LIGHT, METAL, TEAM, SIDES, X, Y, Z,
                  colour, unit, v)

IRON, NIGHT, BRIGHT = '5e5d66', '201e2b', '9f9eae'
CYAN = '4efcff'


def _joint(m, name):
    return next(i for i, j in enumerate(m.joints) if j[0] == name+'_C')


def _seat_clearance(m, reach):
    """Open the gap ahead of the rider's hand, retaining the throat attachment."""
    ids = {i for i, joint in enumerate(m.joints) if joint[0] in ('Neck_C', 'Ram_C')}
    skull = set()
    for i, (_, parent, _) in enumerate(m.joints):
        if parent in ids or parent in skull:
            skull.add(i)
    if not ids:
        return m
    owners = np.asarray(m.bones)[:, 0]
    neck = np.isin(owners, list(ids))
    head = np.isin(owners, list(skull))
    xyz = np.asarray(m.xyz)
    x, y, z = xyz.T
    # Pull the strands behind the crest up against the neck. This leaves the
    # reins and the gloved standard hand clear even when the head bobs.
    crest = neck*np.clip((y-.58)/.19, 0., 1.)
    x += .72*np.maximum(.245-x, 0)*crest
    z *= 1-.27*np.clip((.19-x)/.115, 0, 1)*crest
    factor = np.where(head, 1., neck*np.clip((y-.59)/.34, 0., 1.))
    x += reach*factor
    y -= .084*factor
    m.xyz = list(xyz)
    for i in skull:
        label, parent, pivot = m.joints[i]
        m.joints[i] = label, parent, pivot+v(reach, -.084)
    return m


def _champion(m):
    from menagerie import horse, sunburst
    # The Lancer's scooped steel visor mates with a crinet of overlapping
    # plates and the sun badge of the Champion.
    start = len(m.xyz)
    neck = m.bone('Neck', 0, v(.232, .564))
    head, _ = horse(m, neck, False, 'eee8e0', 'fff8df', '838897')
    sunburst(m, head, v(.506, 1.102), unit(X+.65*Y), .052)
    # Roll the cheek-guard rim into the headband instead of leaving a cut edge.
    for s in SIDES:
        path = [v(x-.042,y+.086,z*s) for x,y,z in
                [(.373,.887,.138),(.369,.934,.137),(.381,.982,.12),
                 (.415,.991,.118),(.477,.986,.115),(.48,.965,.13)]]
        curve(m,head,path,(2,4,5,5,4,2),'c9c4bf',METAL,n=10,smooth=4)
    def fit(p):
        return p*v(1.065, 1., .844)+.083*Y
    for i in range(start,len(m.xyz)):
        m.xyz[i] = fit(m.xyz[i])
    for i in (neck,head):
        label,parent,pivot = m.joints[i]
        m.joints[i] = label,parent,fit(pivot)


def _retain(m, mount):
    faces = np.asarray(m.tris)
    vertices, remapped = np.unique(faces[mount[faces].all(axis=1)].ravel(), return_inverse=True)
    m.tris = [tuple(f) for f in remapped.reshape(-1, 3)]
    for key in ('xyz', 'colours', 'finish', 'weights', 'bones'):
        values = getattr(m, key)
        setattr(m, key, [values[i] for i in vertices])
    m._sections.clear()


def _warhorse(town, name):
    if town == 'haven':
        from equine_barding import caparison, crinet
        m = caparison()
        _champion(m)
        _seat_clearance(m,.093)
        living(m,'champion',_retain)
        crinet(m,_joint(m,'Neck'))
        # Keep the crest below and ahead of the wrist as the standard sways.
        p = np.asarray(m.xyz)
        head = _joint(m,'Rein')
        owner = np.asarray(m.bones)[:,0]
        rise = np.where(owner == head,1.,(owner==_joint(m,'Neck'))*
                        np.clip((p[:,1]-.616)/.368,0,1))
        offset = v(.082,-.034)
        m.xyz = list(p+rise[:,None]*offset)
        label,parent,pivot = m.joints[head]
        m.joints[head] = label,parent,pivot+offset
        _reins(m,'champion')
        return m, v(-.08733,.829), .197
    # The dead cavalry's boots and stirrups are attached to Body_C after
    # the rider begins. Retain the trunk and all articulated tack.
    m = necropolis.cavalry(name,True)
    rider = _joint(m, 'Rider')
    seat = m.joints[rider][2].copy()
    keep, joints = {}, []
    for i, (label, parent, pivot) in enumerate(m.joints):
        if i != rider and (parent is None or parent in keep):
            keep[i] = len(joints)
            joints.append((label, keep.get(parent), pivot))
    owners = np.asarray(m.bones)
    mount = np.isin(owners[:, :2], list(keep)).all(axis=1)
    start = np.flatnonzero(owners[:, 0] == rider)[0]
    mount[start:] &= owners[start:, 0] != 0
    _retain(m, mount)
    m.joints = joints
    m.bones = [tuple(keep[b] for b in bs) for bs in m.bones]

    # A scalloped crimson skirt on the Death Knight, ripped dark fabric on
    # the lighter warhorse. Both leave clear space for the new rider's legs.
    death = name == 'death-knight'
    for s in SIDES:
        for j in range(13):
            p = v(-.401+.052*j, .615+.035*cos(.58*j), .127*s)
            q = p+v(-.103, -.34-.104*sin(2.42*j)**2, .081*s)
            tatter(m, 0, p, q, Z*s, .063, '922135' if death else '3f3c45',
                   '17131c', .051, .059)
            if death:
                ribbon(m, 0, [p, p+v(.01, -.042, .088*s), q+.14*Y+.04*s*Z,
                               q+.092*Y], [.034, .066, .056, .005], s*Z,
                       IRON, NIGHT, METAL, 17, 0, 1, BRIGHT)
        if death:
            for j in range(4):
                p = v(-.412+.07*j, .61, .184*s)
                m.spike(0, IRON, p, p+v(-.05, .095, .03*s), .021, n=11)
    return _seat_clearance(m, .114), seat+.073*Y, .2


def _charger(name):
    m = model('inferno', name, True)
    # Keep the trailing embers clear of the hoof plane in the mounted pose.
    p = np.asarray(m.xyz)
    tail = np.asarray(m.bones)[:, 0] == _joint(m, 'Tail')
    lift = max(0., p[~tail, 1].min()+.023-p[tail, 1].min())
    p[tail, 1] += lift*np.clip((.46-p[tail, 1])/.41, 0, 1)
    # Remove the old team ribbon and gilded side hooks, which are separate
    # surfaces. The paired horns shorten towards the poll, retaining their roots.
    owners = np.asarray(m.bones)[:, 0]
    fields = np.asarray(m.finish)[:, 0]
    discard = (fields == TEAM) | ((fields == 7) & (owners == 0) & (p[:, 1] > .62))
    if name == 'nightmare':
        horn = (owners == _joint(m, 'Skull')) & (p[:, 1] > 1.06)
        p[horn, 0] += .51*np.maximum(.43-p[horn, 0],0)*np.clip((p[horn, 1]-1.06)/.09,0,1)
        p[horn, 1] -= .36*(p[horn, 1]-1.06)
    m.xyz = list(p)
    _retain(m, ~discard)
    return m


def _nightmare():
    m = _charger('nightmare')
    head = _joint(m, 'Skull')
    # Use the charger's articulated metalwork as the foundation. The rider's
    # armour uses blackened ridges with hot red channels under the plates.
    for i, (entry, pigment) in enumerate(zip(m.finish, m.colours)):
        if entry[0] in (METAL, 13):
            light = float(pigment.max())
            m.colours[i] = colour('191625') + light*colour('7b7784')
    for s in SIDES:
        side = s*Z
        edge = [v(.434, 1.064, .016*s), v(.484, 1.026, .085*s),
                v(.563, .961, .072*s), v(.633, .863, .026*s)]
        ribbon(m, head, edge, [.047, .058, .042, .016], unit(X+Y+side),
               '4f4b5a', '171220', METAL, 24, 0, 1, BRIGHT)
        curve(m, head, [v(.464, 1.032, .077*s), v(.509, .99, .103*s),
                        v(.555, .955, .087*s), v(.631, .842, .05*s)],
              (8, 14, 9, 2), IRON, METAL, n=12, smooth=4)
        for j in range(5):
            p = v(.241+.029*j, .631+.072*j, s*(.135-.012*j))
            q = p+v(-.146, .133, -.01*s)
            neck = _joint(m, 'Neck')
            ribbon(m,neck,[p+.17*X-.044*Y-.076*side,p+.12*X+.052*side,
                          p-.048*X+.069*Y+.057*side,q],
                   [.011, .107, .064, .002], side, '494756', NIGHT,
                   METAL, 24, 0, 1, BRIGHT)
            curve(m,neck,[p+.14*X-.025*Y-.028*side,p+.07*X+.043*side,
                         p+.061*Y+.046*side,q],(2,7,5,1),IRON,METAL,n=10,smooth=5)
        for x in (-.299, .229):
            for j in range(3):
                p = v(x-.012*j, .549+.061*j, (.23+.014*j)*s)
                path = [p+v(.116, -.045, -.027*s), p+.021*Y,
                        p+v(-.081, .006, -.003*s), p+v(-.163, -.007, -.043*s)]
                curve(m, 0, path, (1, 5, 6, 1), 'fa2b12', LIGHT, n=9, smooth=6)
                ribbon(m, 0, [p+.125*X, p+.074*X+.048*Y,
                               p-.113*X+.071*Y, p+v(-.192, -.037, -.034*s)],
                       [.021, .04, .058, .001], side, '56525f', NIGHT,
                       METAL, 22, 0, 1, BRIGHT)
        for j in range(2):
            a = v(.448, .501+.149*j)
            curve(m, 0, [a, a+v(-.019, .067, .097*s), a+v(-.127, .116, .191*s)],
                  (3, 8, 1), 'ff3517', LIGHT, n=9, smooth=5)
    skull = v(.448, .607)
    ball(m, 0, skull, (.039, .053, .055), IRON, METAL, 25, 16)
    for s in SIDES:
        ball(m, 0, skull+v(.034, .002, .022*s), (.008, .012, .015), 'ff3517', LIGHT)
        m.spike(0, IRON, skull+v(.023, -.029, .015*s), skull+v(.03, -.08, .021*s), .018)
    return _seat_clearance(m, .182), v(-.115, .774), .193


def _breast_collar(m, kind):
    """Fitted breast straps and chased heraldry, with a leaf-shaped tip."""
    deer = kind == 'doe'
    sylvan = deer or kind == 'unicorn'
    metal = 'e3c18f' if deer else 'c99550' if sylvan else 'd8a44f'
    leather = 'baaca0' if deer else '795c40' if sylvan else BOOT
    c = v(.388 if deer else .423,.55)
    width = .165 if deer else .209
    for s in SIDES:
        path = [c, c+v(-.062,.027,(.115 if deer else .144)*s),
                v(.208,.628,width*s),v(.113,.686,.155*s),v(.017,.719,.099*s),
                v(-.023,.692,.051*s)]
        curve(m,0,path,(31,28,21,17,14,9),leather,7,Y,.46,16,6)
        for k in SIDES:
            trim = [p+k*w*Y+.006*unit(Z*s+X*(4-i)) for i,(p,w) in
                    enumerate(zip(path,[.027,.023,.02,.016,.013,.008]))]
            curve(m,0,trim,(3,3,2,2,2,1),metal,METAL,n=9,smooth=6)
        ring(m,0,path[2]+s*.011*Z,unit(X-.45*Y),unit(Y+.45*X),.023,.024,4,metal)
        for i in (1,2,3):
            ball(m,0,path[i]+.011*s*Z,(.007,.007,.007),EDGE,METAL)
        if sylvan:
            for j in range(3):
                p = c+v(-.017+.007*j,-.027+.031*j,.06*s)
                q = p+v(-.051,.045,.054*s)
                curve(m,0,[p,p+v(-.02,.04,.031*s),q],(1,6,1),metal,METAL,n=9,smooth=6)
    if sylvan:
        m.loft(0,leather,[(c+v(x,y),w,h,paint) for x,y,w,h,paint in
               ((-.019,-.098,.004,.003,metal),(-.012,-.06,.023,.013,leather),
                (0,-.015,.056,.019,leather),(0,.037,.068,.015,leather),
                (-.006,.052,.054,.008,metal))],26,7,Y,Z,smooth=4)
        for s in SIDES:
            path = [c+v(-.018,-.095),c+v(.004,-.05,.029*s),c+v(.013,.012,.064*s),
                    c+v(.002,.047,.061*s),c+v(.002,.051)]
            curve(m,0,path,(3,4,4,3,3),metal,METAL,n=9,smooth=4)
            for i in range(3):
                p = c+v(.019,-.049+i*.024)
                curve(m,0,[p,p+v(.003,.018,.012*s),p+v(-.004,.026,.034*s)],
                      (2,4,1),metal,METAL,n=8,smooth=4)
        ring(m,0,c+.02*X,Y,Z,.03,.021,3,metal)
        ball(m,0,c+.025*X,(.015,.025,.016),'ffad2e' if deer else GOLD,
             LIGHT if deer else METAL,18,12)
    else:
        collar(m,0,c,X,.044,.035,metal,METAL,'9c6a38',28)
        ring(m,0,c+.02*X,Y,Z,.034,.034,5,EDGE)
        ball(m,0,c+.021*X,(.009,.029,.029),'324153',METAL,20,12)
        if kind=='spirit':
            line = [c+.036*X+.022*(Z*sin(a)-Y*cos(a)) for a in np.linspace(-2.,2.,17)]
            curve(m,0,line,[1+5*sin(tau*i/32) for i in range(17)],'fffced',LIGHT,n=9)
        else:
            ball(m,0,c+.03*X,(.009,.021,.021),GOLD,METAL,20,10)


def _reins(m,kind):
    head = _joint(m,'Rein')
    knight = kind=='champion'
    if kind=='doe':
        return
    sylvan = kind=='unicorn'
    metal = 'c49c64' if sylvan else 'ce9e47'
    leather = '533421'
    for s in SIDES:
        z = s*Z
        bit = v(.716,.826,.082*s) if knight else v(.682,.858,.062*s)
        if not knight:
            ear = v(.524,1.065,.096*s)
            cheek = v(.548,.986,.103*s)
            path = [v(.512,1.115), ear, cheek, .51*cheek+.49*bit+.012*z,bit]
            belt = 6 if sylvan else 10
            curve(m,head,path,(7,belt,belt,belt,7),leather,7,n=12,smooth=6)
            for k in SIDES:
                curve(m,head,[p+.006*z+.0008*k*belt*unit(X+Y) for p in path],
                      (1,1.5,1.5,1.5,1),metal,METAL,n=7,smooth=5)
            curve(m,head,[bit,bit+v(.026,.034,-.006*s),v(.716,.921,.031*s),v(.715,.924)],
                  (6,8,7,7),leather,7,n=11,smooth=6)
            for p in (ear,cheek,bit):
                collar(m,head,p+.009*z,z,.012,.009,metal,METAL,EDGE,16)
            ring(m,head,bit+.005*z,X,Y,.017,.017,3,metal)
        if not sylvan:
            path = [bit,bit+v(-.043,-.055,.019*s),v(.49,.737,.177*s),
                    v(.277,.761,(.232 if knight else .178)*s),v(.034,.744,.091*s)]
            if knight:
                # The chain return is secured on the lower throat band.
                path = [bit,bit+v(-.04,-.048,.019*s),v(.529,.751,.169*s),
                        v(.405,.749,.218*s),v(.266,.758,.215*s)]
                collar(m,0,path[-1]-.018*z,z,.018,.052,'76737c',METAL,BRIGHT,16)
                ring(m,0,path[-1]+.005*z,X,Y,.016,.016,3,GOLD)
            curve(m,0,path,(5,7,8,7,5),leather,7,Y,.62,12,8)
            curve(m,0,[p+.004*Y+.004*z for p in path],(1,1,1.3,1,1),metal,METAL,n=6,smooth=6)


def _bridle(m, head, nose, bit, ear, metal=GOLD):
    for s in SIDES:
        ring(m, head, bit*s*Z+nose, X, Y, .021, .021, 4, metal)
        q = nose+bit*s*Z
        curve(m, head, [q, .52*q+.48*ear+.078*s*Z, ear+.082*s*Z,
                        ear+.051*Y], (8, 11, 12, 9), BOOT, 7, n=12, smooth=5)
        curve(m, head, [q, q+v(.029, .034, -.019*s), nose+v(.04, .047)],
              (9, 11, 9), BOOT, 7, n=12, smooth=4)
        ball(m, head, q+.007*s*Z, (.014, .014, .012), metal, METAL)


def _courser(town, role):
    sylvan_mount = town == 'sylvan'
    deer = sylvan_mount and role == 'magic'
    if sylvan_mount:
        m = model('sylvan', 'moon-doe' if deer else 'unicorn', True)
    else:
        m = sylvan.courser('horse', True)
        m.round_lofts()
    head = _joint(m, 'Rein')
    if deer:
        # A compact crescent below the swallowtail of the standard.
        p = np.asarray(m.xyz)
        high = (np.asarray(m.bones)[:, 0] == head) & (p[:, 1] > 1.048)
        p[high, 1] -= .37*(p[high, 1]-1.048)
        p[high,2] *= .66
        m.xyz = list(p)
    if not sylvan_mount:
        spirit = town == 'conflux'
        dye = np.asarray(m.colours)
        positions = np.asarray(m.xyz)
        x, y, z = positions.T
        coat = np.array([f[0] == FUR for f in m.finish])
        hair = np.asarray(m.bones)[:, 0] == _joint(m, 'Tail')
        # Separate the cream mane strands from the back and shoulder hair.
        hair |= (np.asarray(m.bones)[:, 0] == _joint(m, 'Ram')) & (x < .245)
        if spirit:
            dye[coat] *= [.42, .56, .93]
            dye[hair] = np.clip(dye[hair]*[1.65, 1.51, 1.14], 0, 1)
        else:
            dapple = .45+.09*np.sin(78*x+14*np.cos(7*y))*np.cos(92*y+5*np.sin(9*z))
            dye[coat] *= dapple[coat, None]*[.96, 1., 1.1]
            dye[hair] *= [.19, .19, .21]
        m.colours = list(dye)
        if spirit:
            _moonlight(m, head)
    _seat_clearance(m,.123)
    kind = ('doe' if deer else 'unicorn') if sylvan_mount else ('dapple' if town=='haven' else 'spirit')
    living(m,kind,_retain)
    if sylvan_mount:
        saddle_cloth(m,deer)
    _reins(m,kind)
    _breast_collar(m,kind)
    return m, v(-.102, .766), .112 if deer else .151


def _moonlight(m, head):
    # The crescent follows the slope of the forehead. Stars settle at actual
    # hair-surface vertices so they follow the horse as it flexes its neck.
    q = v(.533, 1.012)
    path = [q+.046*(Z*sin(a)+unit(X-Y)*cos(a)) for a in np.linspace(-2., 2., 19)]
    curve(m, head, path, [2+11*sin(tau*i/36) for i in range(19)],
          'fffaff', LIGHT, n=11, smooth=2)
    xyz = np.asarray(m.xyz)
    owners = np.asarray(m.bones)[:, 0]
    for s in SIDES:
        ball(m, head, v(.478, 1.06, .092*s), (.018, .01, .01), CYAN, LIGHT)
        for bone, center, halfspan in ((0, v(-.327, .587), .089),
                                       (_joint(m, 'Ram'), v(.264, .902), .086)):
            pts = xyz[owners == bone]
            for i in range(19):
                target = center+halfspan*(.57*X*cos(i*2.39)+Y*sin(i*1.52))
                local = pts[((pts[:, :2]-target[:2])**2).sum(1) < .00087]
                if len(local):
                    star = local[np.argmax(local[:, 2]*s)]+.002*Z*s
                    r = .009 if i%4 == 0 else .004
                    ball(m, bone, star, (r, 1.2*r, .005), 'c2faff', LIGHT, 9, 5)


def build(town, role, sex):
    if town == 'haven' and role == 'might':
        return _warhorse(town, 'champion')
    if town == 'necropolis':
        if role == 'magic':
            from equine_spectral import spectral
            m, seat, width = spectral()
            return _seat_clearance(m, .124), seat, width
        return _warhorse(town, 'dark-knight' if sex == 'male' else 'death-knight')
    if town == 'inferno':
        if sex == 'male':
            return _nightmare()
        m = _charger('hell-charger')
        _bridle(m, _joint(m, 'Skull'), v(.599, .795), .077, v(.389, 1.013))
        return _seat_clearance(m, .182), v(-.112, .764), .156
    return _courser(town, role)
