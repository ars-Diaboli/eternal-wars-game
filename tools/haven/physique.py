"""Fitted portrait anatomy. Work in bind space and leave every pivot and grip in place."""
import numpy as np

from human_rig import BUILDS, ARM


def bell(t, centre, radius):
    return np.exp(-((t-centre)/radius)**2)


def ramp(t, a, b):
    u = np.clip((t-a)/(b-a), 0., 1.)
    return u*u*(3.-2.*u)


# The elves' leaf armour and the human infantry's mail hang quite close to
# the body in the paintings. The broad war belts on the giants hang lower.
SLENDER = set("""hunter arcane-archer blade-dancer war-dancer druid druid-elder
pixie sprite shadow-mistress shadow-matriarch scout stalker snow-maiden enchantress
succubus succubus-mistress harpy fury specter banshee vampire vampire-lord""".split())
LABOUR = set("peasant bandit archer footman pikeman zealot inquisitor".split())
CAST = set("golden-golem iron-golem animated-armor skeleton skeleton-warrior lich arch-lich".split())


def trunk(name, p, bones, build):
    spine = bones.get('Rider_C', bones.get('Spine_C'))
    sh = [v for k, v in bones.items() if k.split('_')[0] in ARM
          and abs(v[1]-build.shoulder) < .1 and abs(v[2]) > .04]
    shoulder = np.median([v[1] for v in sh]) if sh else build.shoulder
    h, breadth = build.stature, build.width
    x, y, z = p.T
    t = (y-shoulder)/h
    axis = spine[0]*ramp(t, -.255, -.015) if 'Rider_C' not in bones else spine[0]
    depth = x-axis
    # Fall off before reaching back banners, capes, and the saddle.
    width = h*breadth
    lateral = np.abs(z)/width
    window = ramp(abs(depth)/width, .237, .12)*ramp(lateral, .238, .133)
    if 'Rider_C' in bones:
        window *= ramp(y, spine[1]-.02, spine[1]+.09)
    if name in CAST:
        window *= .5
    slim = name in SLENDER
    large = breadth > 1.24
    waist = bell(t, -.185, .091)
    chest = bell(t, -.057, .066)
    skirt = bell(t, -.315, .126)
    # Let the ribs project above the girdle. Preserve a broader flank below
    # the iliac crest and a hollow along the spine between the shoulder blades.
    belt = .114 if slim else (.052 if large else .081)
    hip = .151 if slim else (.083 if name in LABOUR else .036)
    z *= 1 + window*(chest*(.038 if not slim else .008)-belt*waist-hip*skirt)
    plane = bell(lateral, .044, .032)
    line = bell(lateral, 0., .013)
    front = ramp(depth/width, .01, .066)
    back = ramp(depth/width, -.01, -.065)
    relief = .5 if slim else 1.
    x += window*(depth*(-.086*waist-.075*skirt+.017*chest)
                 + width*relief*(front*chest*(.007*plane-.004*line)
                 + back*chest*(.009*line-.004*plane)))
    # Shoulder line: fill the rise to the nape, scoop the front of the
    # collar and bring down the high cylindrical mail gorget on foot troops.
    crest = bell(t, .022, .044)*bell(lateral, .046, .047)
    y += h*window*(.015*crest*(1.-.78*front) - .009*front*bell(t, .012, .038))
    if name in ('archer', 'footman', 'pikeman', 'marksman'):
        # Mail falls over both clavicles. The rolled edge at the base of
        # the neck should clear the jaw even with the head angled down.
        collar = ramp(t, -.02, .08)*window
        z *= 1. - .084*collar
        x -= .068*depth*collar
        y -= .020*h*collar
    return p


def section(p, a, b, kind, thin):
    axis = b-a
    length = np.linalg.norm(axis)
    if length < .046:
        return p
    axis /= length
    along = (p-a)@axis
    t = along/length
    radial = p-a-along[:, None]*axis
    # Outer garments and rigid attachments do not follow a muscle belly.
    weight = ramp(np.linalg.norm(radial, axis=1)/length, .77, .39)
    weight *= ramp(t, -.24, .12)*ramp(t, 1.1, .83)
    if kind == 'Thigh':
        # The vastus medialis carries a little volume right down to the knee.
        profile = .058*bell(t,.34,.28) - .074*bell(t,.9,.16)
        bow = .019*bell(t,.52,.33)
    elif kind == 'Shin':
        # High calf behind a straight tibia, a long transition to the ankle.
        profile = .065*bell(t,.31,.2) - .125*bell(t,.78,.26) - .066*bell(t,.05,.14)
        bow = -.026*bell(t,.33,.2)
    elif kind == 'Elbow':
        profile = .04*bell(t,.29,.2) - .131*bell(t,.79,.27) - .052*bell(t,.04,.14)
        bow = 0.
    else:
        profile = .048*bell(t,.16,.17) - .065*bell(t,.39,.13) + .032*bell(t,.58,.15) - .122*bell(t,.88,.17)
        bow = 0.
    if thin:
        profile -= .085
    p += (weight*profile)[:,None]*radial
    p[:,0] += length*weight*bow
    return p


def figure(name, xyz, bones, joints, weights):
    build = BUILDS[name]
    shift = np.zeros_like(xyz)
    keys = list(bones)
    rider = 'Rider_C' in bones
    for i, key in enumerate(keys):
        kind, side, *tag = key.split('_')
        target = None
        if key in (('Rider_C',) if rider else ('Body_C','Spine_C','Mantle_C')):
            kind = 'torso'
        elif kind in ('Thigh','Shin') and not rider:
            target = ('Shin_' if kind == 'Thigh' else 'Hoof_')+side
        elif kind in ARM or kind in ('Elbow','Forearm'):
            if kind in ('Elbow','Forearm'):
                options = ('Grip','Sword','Cleaver','Fist','Shield','Pike')
                kind = 'Elbow'
            else:
                options = ('Elbow','Forearm')
            target = next((k for part in options if (k := '_'.join([part,side,*tag])) in bones), None)
        if kind != 'torso' and target not in bones:
            continue
        for slot in (0,1):
            take = np.flatnonzero((joints[:,slot] == i) & (weights[:,slot]>0))
            if not len(take):
                continue
            p = xyz[take]
            if kind == 'torso':
                trunk(name,p,bones,build)
            else:
                section(p,bones[key],bones[target],kind,name in SLENDER)
            shift[take] += (p-xyz[take])*weights[take,slot,None]
    xyz += shift



def preserve_winding(start, xyz, faces, free):
    """Keep long thin vanes from folding back across their original surface.

    Project only the residual displacement along the gradient of signed
    triangle area. The long axis of a feather stays free to bend.
    """
    a,b,c = start[faces].transpose(1,0,2)
    original = np.cross(b-a,c-a)
    area = np.linalg.norm(original,axis=1)
    axis = original/area[:,None]
    a,b,c = xyz[faces].transpose(1,0,2)
    folded = (np.cross(b-a,c-a)*axis).sum(1) < .09*area
    if not folded.any():
        return
    # Include adjacent faces, so moving a corner cannot just pass the
    # inversion along to its immediate neighbours.
    active = np.zeros(len(xyz),bool)
    active[faces[folded]] = True
    for _ in range(2):
        region = active[faces].any(axis=1)
        active[faces[region]] = True
    group = faces[region]
    n = axis[region]
    minimum = area[region]*.12
    for _ in range(16):
        a,b,c = xyz[group].transpose(1,0,2)
        loss = minimum - (np.cross(b-a,c-a)*n).sum(1)
        bad = loss > .04*minimum
        if not bad.any():
            return
        tri = group[bad]
        a,b,c = xyz[tri].transpose(1,0,2)
        grad = np.cross(np.stack((b-c,c-a,a-b),axis=1),n[bad,None,:])
        grad *= free[tri,None]
        norm = (grad*grad).sum(axis=(1,2))
        update = grad*(loss[bad]/np.maximum(norm,1e-20))[:,None,None]
        idx, repeats = np.unique(tri,return_counts=True)
        total = np.zeros_like(xyz)
        np.add.at(total,tri,update)
        xyz[idx] += total[idx]/repeats[:,None]


def rotate_normals(start, end, normal, faces):
    """Transport the original smooth normals, even on a sparse guard silhouette."""
    def face_normals(p):
        a,b,c = p[faces].transpose(1,0,2)
        n = np.cross(b-a,c-a)
        area = np.linalg.norm(n,axis=1)
        if np.any(area == 0):
            raise ValueError('Collapsed triangle')
        return n/area[:,None], area

    n0, area = face_normals(start)
    n1, _ = face_normals(end)
    # Large changes to a tiny sliver are poor estimates of the local rotation.
    w = np.sqrt(area)*np.maximum(0., (n0*n1).sum(1))**2
    delta = (n1-n0)*w[:,None]
    count = len(normal)
    den = sum(np.bincount(k,w,minlength=count) for k in faces.T)
    for i in range(3):
        d = sum(np.bincount(k,delta[:,i],minlength=count) for k in faces.T)
        normal[:,i] += d/np.maximum(den,1.e-12)
    normal /= np.linalg.norm(normal,axis=1)[:,None]


def relief(xyz, normals, faces, finish, color):
    """Bake soft local occlusion from paired orthographic depth samples.

    Only near surfaces contribute fully. A shield in the bind pose should
    never cast a permanent shadow across a moving arm or face.
    """
    p = xyz.astype(np.float32)
    n = len(p)
    a,b,c = p[faces].transpose(1,0,2)
    # Extra samples on broad, sparsely triangulated panels.
    area = np.linalg.norm(np.cross(b-a,c-a),axis=1)
    samples = np.vstack((p,(a+b+c)[area > .000018]/3))
    shadow = np.zeros(n)
    light = np.zeros(n)
    pitch = .005 if n>10000 else .012
    rays = 20
    for i in range(rays):
        y = (i+.5)/rays
        t = i*2.39996323
        r = np.sqrt(1-y*y)
        u,v = np.cos(t),np.sin(t)
        basis = np.array([[-v,0,u],[-u*y,r,-v*y],[u*r,y,v*r]],np.float32)
        x,y,z = (samples@basis.T).T
        ix = np.floor((x-x.min())/pitch).astype(np.int32)
        iy = np.floor((y-y.min())/pitch).astype(np.int32)
        cell = iy*(ix.max()+1)+ix
        depth = np.full(cell.max()+1,-np.inf,np.float32)
        facing = normals@basis[2]
        for sign in (-1,1):
            depth.fill(-np.inf)
            np.maximum.at(depth,cell,sign*z)
            gap = depth[cell[:n]]-sign*z[:n]
            cos = np.maximum(0.,sign*facing)
            occ = ramp(gap*cos, .46*pitch, 1.65*pitch)
            shadow += cos*occ*(.19+.81*ramp(gap,.18,.031))
            light += cos
    shade = shadow/np.maximum(light,.01)
    # Suppress point noise without bleeding across separate surfaces.
    edges = np.concatenate((faces,faces[:,::-1])).ravel()
    other = np.roll(edges.reshape(-1,3),1,axis=1).ravel()
    degree = np.bincount(edges,minlength=n)
    for _ in range(2):
        shade = (.95*shade+np.bincount(edges,shade[other],minlength=n))/(.95+degree)
    field = np.abs(finish)%32
    strength = np.where(field==2,0.,np.where(field==3,.45,1.))
    color *= (1.-.91*strength*np.minimum(shade,.79))[:,None]


def portrait_details(m):
    """Refine the silhouette and paint after fitting, on either skin density."""
    import art_depths
    import art_flux
    import art_forest
    import art_marsh
    import art_tower
    import art_wild

    for group in (art_forest, art_tower, art_depths, art_marsh, art_flux, art_wild):
        if m.name in group.NAMES:
            start = m.xyz.copy()
            group.fit(m)
            np.clip(m.color, 0., 1., out=m.color)
            if not np.array_equal(start, m.xyz):
                # Fused feet use the bottom 13 mm in rig units for motion
                # sampling. Fade ankle changes out above each resting sole.
                free = np.ones(len(start))
                if m.name in ('shadow-horror', 'orc', 'ice-elemental', 'earth-elemental',
                              'void-elemental', 'energy-elemental'):
                    owner = m.joints[np.arange(len(start)), m.weights.argmax(axis=1)]
                    for side in ('Shin_L', 'Shin_R'):
                        leg = owner == list(m.bones).index(side)
                        y = start[leg, 1]
                        free[leg] = ramp(y-y.min(), .016, .092)
                        m.xyz[leg] = start[leg]+(m.xyz[leg]-start[leg])*free[leg, None]
                preserve_winding(start, m.xyz, m.faces, free)
                m.points[:] = m.xyz * m.scale
                rotate_normals(start, m.points.astype(float) / m.scale, m.normal, m.faces)
            return


def fit_motion(m):
    """Fit the finished costume and grips around the animated joints on both tiers."""
    import fit_beasts
    import fit_launch
    import fit_mantles
    import fit_polearms
    import fit_robes

    # The pikeman needs both the sleeve adjustment and the tunic clearance.
    groups = (fit_polearms, fit_mantles, fit_launch, fit_beasts, fit_robes)
    adjustments = [group.fit for group in groups if m.name in group.NAMES]
    if not adjustments:
        return
    start = m.points.astype(float) / m.scale
    m.xyz = start.copy()
    for adjust in adjustments:
        adjust(m)
    if not np.array_equal(start, m.xyz):
        free = np.any(m.xyz != start, axis=1).astype(float)
        preserve_winding(start, m.xyz, m.faces, free)
        m.points[:] = m.xyz * m.scale
        rotate_normals(start, m.points.astype(float) / m.scale, m.normal, m.faces)


def sculpt(data, *, guard=False):
    """Finish each reduced mesh once. Keep the rig and motion tracks intact."""
    import json
    from types import SimpleNamespace
    from struct import unpack_from
    from glb import Buffer
    import clearance
    import portrait_fauna
    import portrait_human
    import portrait_kindred

    end = 20+unpack_from('<I',data,12)[0]
    scene = json.loads(data[20:end])
    skin, = scene['skins']
    if not skin['extras'].get('reference') or skin['extras'].get('portraitSculpt'):
        raise ValueError('Expected an unsculpted fitted mesh')
    buf = Buffer()
    buf.views = scene['bufferViews']
    buf.accessors = scene['accessors']
    buf.binary = bytearray(data[end+8:])

    def stream(i):
        acc = buf.accessors[i]
        view = buf.views[acc['bufferView']]
        dtype = np.dtype({5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[acc['componentType']])
        return np.frombuffer(buf.binary,dtype,view['byteLength']//dtype.itemsize,
                             view['byteOffset']).reshape(acc['count'],-1)

    primitive, = scene['meshes'][0]['primitives']
    attrs = primitive['attributes']
    name = scene['nodes'][0]['name']
    scale = scene['nodes'][1]['translation'][1]/.39
    rest = -stream(skin['inverseBindMatrices'])[:,12:15].astype(float)/scale
    bones = dict(zip([scene['nodes'][i]['name'] for i in skin['joints']],rest))
    points,normal,color,uv,joints,weights = (stream(attrs[k]) for k in
            ('POSITION','NORMAL','COLOR_0','TEXCOORD_0','JOINTS_0','WEIGHTS_0'))
    faces = stream(primitive['indices']).reshape(-1,3)
    start = points.astype(float)/scale
    xyz = start.copy()
    if name in BUILDS:
        figure(name,xyz,bones,joints,weights)
        actor = portrait_human if name in portrait_human.NAMES else portrait_kindred
    else:
        actor = portrait_fauna
    actor.sculpt(name,xyz,bones,joints,weights,uv[:,0],color)
    # Retain exact sole locations used by locomotion and contact sampling.
    # Owlbears hold the right forepaw above the floor in the bind pose.
    floor = .148 if 'owlbear' in name else .075
    free = ramp(start[:,1],floor,floor+.07)
    if name in ('fire-bird', 'phoenix'):
        # Train feathers trail all the way to the ground. Their tips must
        # move horizontally with the quills even at the height of the talons.
        train = np.array([k.startswith('Train_') for k in bones])
        free[train[joints[:,0]]] = 1.
    xyz = start+(xyz-start)*free[:,None]
    preserve_winding(start,xyz,faces,free)
    points[:] = xyz*scale
    rotate_normals(start,points.astype(float)/scale,normal,faces)
    relief(xyz,normal,faces,uv[:,0],color)
    # Fit the seams against the final rounded positions. Only the loose
    # hems need a second, leg-driven influence during the stride.
    if name in ('footman', 'marksman', 'priest', 'pegasus', 'silver-pegasus', 'dire-wolf'):
        start = points.astype(float)/scale
        xyz = start.copy()
        if name in ('footman', 'marksman', 'priest'):
            clearance.hems(name, xyz, bones, joints, weights, uv)
        else:
            clearance.collars(name, xyz, bones, joints, uv, color)
        points[:] = xyz*scale
        rotate_normals(start, points.astype(float)/scale, normal, faces)
    np.clip(color,0.,1.,out=color)
    fitted = SimpleNamespace(
        name=name, guard=guard, bones=bones, points=points, scale=scale,
        xyz=points.astype(float)/scale, normal=normal, color=color, uv=uv,
        joints=joints, weights=weights, faces=faces)
    portrait_details(fitted)
    fit_motion(fitted)
    if not all(np.isfinite(s).all() for s in (points,normal,color)):
        raise ValueError(f'{name} has non-finite sculpt data')
    buf.accessors[attrs['POSITION']].update(min=points.min(0).tolist(),max=points.max(0).tolist())
    skin['extras']['portraitSculpt'] = 1
    return buf.finish(scene)
