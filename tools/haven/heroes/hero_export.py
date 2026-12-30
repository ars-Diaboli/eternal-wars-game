"""Export the mounted figure twice, sharing the rig, palette and standard."""
import copy
from functools import lru_cache
import json
from pathlib import Path
from struct import pack, unpack_from
import subprocess
import zlib

import numpy as np

from glb import export
from skin import FUR, LIGHT, TEAM, X, Y, Z, v
from casting import cast
from gait import articulate, move

CAPS = {'combat': 250_000, 'lod0': 100_000}
STRANDS = 26


def clips(m):
    """Sample the combat rig once. All four meshes share the same poses."""
    t = np.linspace(0, 2*np.pi, 33)
    rotations = {}
    for name, _, _ in m.joints:
        kind = name.split('_')[0]
        if kind == 'Pennon':
            axis, angle = Y, .14*np.sin(3*t) + .038*np.sin(7*t)
        elif kind == 'Tail':
            axis, angle = Y, .095*np.sin(t)
        elif name == 'Rider_C_hero':
            axis, angle = Z, .016*np.sin(t)
        elif name == 'Skull_C_hero':
            axis, angle = Y, .085*np.sin(t)
        elif name == 'Mantle_C_hero':
            axis, angle = X, .036*np.sin(2*t)
        else:
            continue
        rotations[name] = np.column_stack((np.sin(angle/2)[:,None]*axis, np.cos(angle/2)))
    joints = {name:(m.joints[parent][0] if parent is not None else None, pivot*m.metres)
              for name,parent,pivot in m.joints}
    feet = {name:m.xyz[m.bones[:,0]==i]*m.metres
            for i,(name,_,_) in enumerate(m.joints) if not name.endswith('_hero')}
    phase = t/(2*np.pi)
    idle = {(name,'rotation'):values for name,values in rotations.items()}
    actions = {'Idle':idle, 'Move':move(m.name,joints,phase,feet), 'Cast':cast(m.name,joints,phase)}
    # Key the rest transforms too. Switching from an interrupted stride to
    # Idle must not leave the legs bent or the saddle below its rest height.
    targets = {joint for action in actions.values() for joint,path in action if path=='rotation'}
    neutral = np.tile([0.,0.,0.,1.], (len(t),1))
    result = []
    for name, tracks in actions.items():
        turns = {j:tracks.get((j,'rotation'),neutral) for j in targets}
        body = tracks.get(('Body_C','translation'),np.zeros((len(t),3)))
        result.append(dict(name=name,times=phase*(4 if name=='Idle' else 1),
                           rotations=turns,body=body/m.metres,keep_body=True,pull=[]))
    return result


@lru_cache(maxsize=1)
def surface():
    """A repeating grain strip registered to the finish palette, in bind space."""
    rng = np.random.default_rng(413)
    y,x = np.mgrid[:512,:256]
    def field(w,h):
        tile = rng.normal(size=(h,w))
        u,v = x*w/256,y*h/512
        i,j = u.astype(int),v.astype(int)
        a,b = u-i,v-j
        return sum(tile[(j+dj)%h,(i+di)%w]*du*dv
                   for di,du in enumerate((1-a,a)) for dj,dv in enumerate((1-b,b)))
    fibres = field(171,337)
    clouds = field(21,42)+.57*field(7,14)
    grit = field(256,512)
    # Offset warp and weft around one another. Sparse skipped threads, scratches
    # and leather creases remain visible when the weave falls below a pixel.
    theta = 2*np.pi/512
    warp = (x*128+y*18)*theta+.28*clouds
    weft = (y*113-x*18)*theta+.33*field(12,21)
    twill = np.cos(warp)*np.sin(weft)+.5*np.sin(warp*.5+weft)
    slubs = np.maximum(0,field(78,12)-1.22)*np.sin(warp)
    woven = (218 + 14*clouds + 26*twill + 11*fibres + 6*grit
             + 13*field(104,24) + 9*field(10,206) + 32*slubs)
    scuff = np.maximum(0,field(12,418)-1.12)
    plate = 226+10*clouds+11*field(9,397)+5*grit-36*scuff
    hide = 218+14*clouds+12*fibres+8*grit-35*np.exp(-np.abs(field(46,68))*9)
    horn = 222+12*clouds+12*field(112,19)+7*grit
    hair = 220+11*clouds+22*field(211,43)+9*grit
    wood = 221+12*clouds+18*field(109,16)+7*grit
    skin = 239+4.4*clouds+6.6*fibres+5.2*grit
    mail = 217+9*clouds+12*grit+21*np.sin(warp*.5)*np.cos(weft*.5)
    sheet = np.full((512,32,256),255,dtype='u1')
    for k,tile in [(0,woven),(1,plate),(4,hair),(5,mail),(6,wood),(7,hide),
                   (8,horn),(10,skin),(13,plate),(16,hide),(17,horn)]:
        sheet[:,k,:] = np.clip(tile,103,255)
    # This strip follows the length of the lock. Narrow groups of fibres
    # drift apart and merge again, catching light in different places.
    phase = .5*x + 1.24*np.sin(y*.0215+x*.055) + .66*np.cos(y*.032-x*.12)
    stroke = np.interp(phase*2,np.arange(256),rng.uniform(-1,1,256))
    stray = np.sin(phase*4.7+.42*np.cos(y*.048+phase*.21))
    falloff = np.sin(np.pi*y/512)
    comb = np.sin(phase*.46)+.9*np.sin(phase*1.12+.7*np.cos(phase*.54))
    sheet[:,STRANDS,:] = np.clip(195+23*falloff+39*stroke+17*stray+16*comb+8*field(41,9),103,255)
    return sheet.reshape(sheet.shape[0],-1)


@lru_cache(maxsize=1)
def relief():
    """Tangent-space relief in the same UV tiles as the colour grain."""
    heights = surface().reshape(512,32,256)
    atlas = np.full((512,32,256,3),[128,128,255],dtype='u1')
    # Pores are shallow, woven threads and hide creases rise considerably
    # farther. Differentiate inside each tile so metal cannot bleed into cloth.
    for k,strength in {0:.98,1:.43,4:.82,5:1.,6:.73,7:1.04,8:.63,10:.36,
                       13:.42,16:.93,17:.54,STRANDS:.78}.items():
        h = heights[:,k].astype('f4')*(strength/255.)
        dx = np.roll(h,1,1)-np.roll(h,-1,1)
        dy = np.roll(h,1,0)-np.roll(h,-1,0)
        dx[:,[0,-1]] = 0
        if k==STRANDS:
            dy *= .33
        n = np.stack((dx,dy,np.ones_like(h)),axis=2)
        atlas[:,k] = np.rint(127.5+127.5*n/np.linalg.norm(n,axis=2,keepdims=True))
    return atlas.reshape(512,-1,3)


def tangent_frame(m):
    """Follow UV1 on the reduced triangles, including individually mapped locks."""
    n = m.normals()
    a,b,c = m.tris.T
    e,f = m.xyz[b]-m.xyz[a],m.xyz[c]-m.xyz[a]
    u,v = m.uv[b]-m.uv[a],m.uv[c]-m.uv[a]
    orient = np.sign(u[:,0]*v[:,1]-u[:,1]*v[:,0])[:,None]

    def gather(d):
        # Weight by surface area, not inverse UV area at a grazing angle.
        area = np.linalg.norm(np.cross(e,f),axis=1,keepdims=True)
        d = d*orient*area/np.maximum(np.linalg.norm(d,axis=1,keepdims=True),1.e-16)
        return np.stack([np.bincount(m.tris.ravel(),np.repeat(axis,3),minlength=len(n))
                         for axis in d.T],axis=1)

    t = gather(e*v[:,1:]-f*u[:,1:])
    bitangent = gather(f*u[:,:1]-e*v[:,:1])
    t -= n*np.sum(n*t,axis=1,keepdims=True)
    fallback = np.linalg.norm(t,axis=1)<1.e-12
    if fallback.any():
        axis = np.eye(3)[np.argmin(np.abs(n[fallback]),axis=1)]
        t[fallback] = np.cross(n[fallback],axis)
    t /= np.linalg.norm(t,axis=1,keepdims=True)
    sign = np.where(np.sum(np.cross(n,t)*bitangent,axis=1)<0,-1.,1.)
    return np.column_stack((t,sign)).astype('<f4')


def palette(data, tangents):
    """Keep the PBR strips discrete and filter the matching albedo grain."""
    end = 20 + unpack_from('<I',data,12)[0]
    scene = json.loads(data[20:end])
    binary = bytearray(data[end+8:])
    scene['images'], scene['textures'] = [], []
    scene['samplers'] = [dict(magFilter=9728,minFilter=9728),dict(magFilter=9729,minFilter=9987)]
    scene['meshes'][0]['primitives'][0]['attributes']['TANGENT'] = len(scene['accessors'])
    scene['accessors'].append(dict(bufferView=len(scene['bufferViews']),componentType=5126,
                                   count=len(tangents),type='VEC4'))
    scene['bufferViews'].append(dict(buffer=0,byteOffset=len(binary),byteLength=tangents.nbytes,target=34962))
    binary.extend(tangents.tobytes())

    def chunk(key,b):
        return pack('>I',len(b))+key+b+pack('>I',zlib.crc32(key+b))

    def texture(name, pixels, grey=False):
        h,w = pixels.shape[:2] if grey or pixels.ndim==3 else (1,32)
        scan = b''.join(b'\0'+bytes(row) for row in pixels.reshape(h,-1))
        png = (b'\x89PNG\r\n\x1a\n'+chunk(b'IHDR',pack('>IIBBBBB',w,h,8,0 if grey else 2,0,0,0))
               +chunk(b'IDAT',zlib.compress(scan,3))+chunk(b'IEND',b''))
        scene['images'].append(dict(bufferView=len(scene['bufferViews']),mimeType='image/png',name=name))
        scene['bufferViews'].append(dict(buffer=0,byteOffset=len(binary),byteLength=len(png)))
        binary.extend(png)
        binary.extend(bytes(-len(binary)%4))
        scene['textures'].append(dict(sampler=int(h>1),source=len(scene['images'])-1))
        return dict(index=len(scene['textures'])-1,texCoord=1)

    mr = np.tile(np.array([255,202,0],dtype=np.uint8),(32,1))
    mr[[1,13]] = [255,117,185]
    mr[5] = [255,155,100]
    mr[STRANDS] = [255,131,0]
    mr[[2,7,10,16,17]] = [255,148,0]
    glow = np.zeros_like(mr)
    # White emission would bleach the crystals. Use separate warm and cool entries.
    glow[2], glow[23], glow[24], glow[25] = (255,64,10),(50,205,255),(255,202,53),(163,87,255)
    mat = scene['materials'][0]
    mat['pbrMetallicRoughness'] = dict(metallicRoughnessTexture=texture('Finishes',mr),
                                       baseColorTexture=texture('Grain',surface(),True))
    mat['emissiveTexture'] = texture('Fire and crystals',glow)
    mat['normalTexture'] = texture('Material relief',relief())
    mat['emissiveFactor'] = [.53,.53,.53]
    scene['buffers'][0]['byteLength'] = len(binary)
    head = json.dumps(scene,separators=(',',':'),allow_nan=False).encode()
    head += b' '*(-len(head)%4)
    return (pack('<4sIII4s',b'glTF',2,28+len(head)+len(binary),len(head),b'JSON')
            + head + pack('<I4s',len(binary),b'BIN\0') + binary)


def reduce(m, normals, exposure):
    # A continuous signature for the two influences penalizes cross-joint collapses.
    t = np.arange(len(m.joints))
    axes = np.stack((np.sin(2.4*t),np.cos(2.4*t),np.sin(4.44*t)),axis=1)
    bind = (axes[m.bones[:,:2]]*m.weights[:,:2,None]).sum(axis=1)
    # Even on the smallest braid, retain changes of direction across the lock.
    strands = (np.floor(m.uv[:,0]*32)==STRANDS)
    flow = np.where(strands[:,None],m.uv*[32.,1.]-[STRANDS+.5,.5],0.)
    factors = np.column_stack((normals,m.colours,bind,flow))
    # Reduce error costs deep inside layered cloth and barding, but retain
    # the original weighting at exposed edges and all joint transitions.
    factors[:,:6] *= np.interp(exposure, [.11,.55,.88], [.24,.93,1.])[...,None]
    factors[strands,:6] *= 1.85
    pins = np.zeros(len(m.xyz),dtype='u1')
    pins[m.xyz.argmin(axis=0)] = pins[m.xyz.argmax(axis=0)] = 1
    # Keep the whole cap at each extreme. An isolated locked tip can otherwise
    # lose its final triangle when its two neighbours collapse together.
    pins[m.tris[pins[m.tris].any(axis=1)]] = 1
    # Preserve material boundaries and small articulated pieces, including the pennant.
    for j in np.unique(m.bones[:,0]):
        ids = np.flatnonzero(m.bones[:,0]==j)
        p = m.xyz[ids]
        pins[ids[p.argmin(0)]] = pins[ids[p.argmax(0)]] = 1
    badge = np.flatnonzero(m.finish[:,0]==TEAM)
    if not len(badge):
        raise ValueError(f'{m.name}: missing player pennant')
    pins[badge[m.xyz[badge].argmax(0)]] = pins[badge[m.xyz[badge].argmin(0)]] = 1
    # Reserve the original eyelids, lips and nasal planes in the combat mesh.
    # In LOD0 the same vertices get a stronger colour/normal error penalty.
    skull = next(j for j,(n,_,_) in enumerate(m.joints) if n=='Skull_C_hero')
    skin = (m.bones[:,0]==skull)&(m.finish[:,0]==10)
    front = skin & (m.xyz[:,0] > m.joints[skull][2][0]+.021)
    factors[front,:6] *= 2.8
    pins[front & (pins==0)] = 2
    payload = (pack('<4I',len(m.xyz),m.tris.size,*CAPS.values())+m.xyz.astype('<f4').tobytes()
               +factors.astype('<f4').tobytes()+m.tris.astype('<u4').tobytes()+pins.tobytes())
    raw = subprocess.check_output(['node',Path(__file__).with_name('reduce.mjs')],input=payload)
    cursor = 0
    for tier,limit in CAPS.items():
        count, = unpack_from('<I',raw,cursor)
        cursor += 4
        faces = np.frombuffer(raw,'<u4',count,cursor).reshape(-1,3)
        cursor += count*4
        a,b,c = m.xyz[faces].transpose(1,0,2)
        faces = faces[np.linalg.norm(np.cross(b-a,c-a),axis=1)>1e-10]
        if not 0 < len(faces) <= limit:
            raise ValueError(f'{m.name}: {tier} has {len(faces)} triangles')
        keep, inverse = np.unique(faces.ravel(),return_inverse=True)
        small = copy.copy(m)
        for field in ('xyz','bones','weights','colours','finish','uv'):
            setattr(small,field,getattr(m,field)[keep])
        small.tris = inverse.reshape(-1,3)
        if not np.array_equal(np.unique(m.bones[m.weights>0]),np.unique(small.bones[small.weights>0])):
            raise ValueError(f'{m.name}: lost a weighted joint')
        # Retain original smooth normals even on the simplified mesh.
        small.normals = lambda: normals[keep]
        yield tier, small


def shade(xyz, normals, triangles):
    """Bake soft contact shadows from a sphere of orthographic depth maps.

    Both LODs sample the same dense source. Use both faces when measuring
    exposure on open cloth and feathers. Relax noise along mesh edges only.
    """
    points = xyz.astype('<f4')
    data = (pack('<II',len(xyz),triangles.size)+points.tobytes()
            +normals.astype('<f4').tobytes()+triangles.astype('<u4').tobytes())
    raw = subprocess.check_output(['node',Path(__file__).with_name('exposure.mjs')],input=data)
    exposure = np.frombuffer(raw,'<f4').astype(float)
    a,b,c = triangles.T
    edges = np.concatenate((a,b,c))
    degree = np.bincount(edges,minlength=len(points)).clip(min=1)
    for _ in range(2):
        amount = exposure[a]+exposure[b]+exposure[c]
        mean = np.bincount(edges,np.tile(amount,3),minlength=len(points))/(3*degree)
        exposure = .28*exposure+.72*mean
    return np.clip(.109+.96*exposure**1.65, .109, 1)


def weather(m, styles, normals, exposure):
    """Darken recesses and polish exposed edges on the actual mesh."""
    x,y,z = m.xyz.T
    r,g,b = m.colours.T
    metal = np.isin(styles,[1,5,13])
    iron = metal & (b>r*.98)
    patina = (np.sin(x*63+z*79+np.sin(53*y))*np.cos(45*y-15*x)
              +.6*np.cos(145*x-166*y+52*z)*np.cos(82*x-159*z)
              +.51*np.sin(466*x+761*y+27*z))
    a,b,c = m.tris.T
    # Mean bending of the one-ring, independent of edge length.
    bend = np.zeros(len(x))
    weight = np.zeros(len(x))
    for src,end in ((a,b),(b,c),(c,a)):
        d = m.xyz[src]-m.xyz[end]
        h = np.einsum('ij,ij->i',d,normals[src]) / np.maximum(np.linalg.norm(d,axis=1),.00001)
        bend += np.bincount(src,h,minlength=len(x))
        weight += np.bincount(src,minlength=len(x))
    curve = np.clip(bend/np.maximum(weight,1),-.38,.42)
    edge = np.maximum(0,curve)
    m.colours[iron] = .54*m.colours[iron]+.46*m.colours[iron].mean(axis=1,keepdims=True)
    m.colours[metal] *= (.97+.099*patina+1.06*curve)[metal,None]
    m.colours[iron] += (edge[iron,None]*np.array([.352,.331,.311]))
    cloth = np.isin(styles,[0,4,6,7,8,16,17])
    m.colours[cloth] *= (.966+.102*patina+.79*curve)[cloth,None]
    # Keep the worn edges of folds light even on a very dark local colour.
    # Use the bind-space convexity so this holds up when the cloak moves.
    welt = np.maximum(edge-.046,0)*np.clip(exposure*1.6,0,1)
    m.colours[cloth] += welt[cloth,None]*np.array([.093,.078,.066])
    # A thin cool glaze in creases separates brass, fur and ochre leather.
    recess = (1.-exposure)*np.clip(.46-curve*2.,0,1)
    m.colours[cloth] *= 1.+recess[cloth,None]*np.array([-.19,-.07,.14])
    # Gentle warm bounce on skin and fabrics, neutral shadows on steel.
    shade = np.repeat(exposure[:,None],3,axis=1)
    shade[~metal,0] **= .84
    shade[cloth] **= .91
    shade[styles==10] **= .82
    m.colours = np.clip(m.colours*shade,0,1)


def write_pair(m, root):
    # The source mesh may be denser than either delivered tier. Do not send it to the pack.
    m.xyz = np.asarray(m.xyz,dtype=float)
    floor = m.xyz[:,1].min()*Y
    m.xyz -= floor
    m.joints = [(n,parent,p-floor if parent is not None else p) for n,parent,p in m.joints]
    m.metres = 1.86 / m.xyz[:,1].max()
    m.tris = np.asarray(m.tris,dtype=int)
    m.bones = np.asarray(m.bones,dtype=int)
    m.weights = np.asarray(m.weights,dtype=float)
    articulate(m)
    m.colours = np.clip(np.asarray(m.colours),0,1)
    styles = np.array([s[0] for s in m.finish],dtype=int)
    m.finish = np.column_stack((styles,m.xyz[:,2]))
    if not np.isfinite(m.xyz).all() or not np.isfinite(m.colours).all():
        raise ValueError(f'{m.name}: non-finite vertex data')
    m.angle_normals = True
    normals = m.normals()
    if not np.isfinite(normals).all():
        raise ValueError(f'{m.name}: invalid normals')
    light = styles==LIGHT
    code = styles.copy()
    r,g,b = m.colours.T
    code[light & (b>r)] = 23
    code[light & (b>g*1.6) & (b>r)] = 25
    code[light & (r>=b) & (g>.32*r)] = 24
    # A white highlight and the body of a cut gem share the same emission.
    # Otherwise UV interpolation would cross unrelated cells of the palette.
    glowing = m.tris[light[m.tris[:,0]]]
    if len(glowing):
        labels = np.arange(len(code))
        while True:
            ids = labels[glowing]
            low = ids.min(axis=1)
            if (low==ids.max(axis=1)).all():
                break
            np.minimum.at(labels,ids,low[:,None])
            labels = labels[labels]
        groups, idx = np.unique(labels[light],return_inverse=True)
        votes = np.bincount(idx*32+code[light],minlength=32*len(groups))
        code[light] = votes.reshape(-1,32).argmax(axis=1)[idx]
    x,y,z = m.xyz.T
    # Concentrate texels around the torso and preserve continuous coordinates
    # over the withers. Bias off-axis so chest and profile both have grain.
    u = .5+.309*np.arctan(5.2*(x-.06+.64*z))
    m.uv = np.column_stack(((code+u)/32,1.08*y-.42*z+.12*x))
    hair = getattr(m,'hair_uv',{})
    if hair:
        ix = np.fromiter(hair,dtype=int)
        local = np.asarray(list(hair.values()))
        if not (np.all(styles[ix]==FUR) and np.all((0<=local)&(local<=1))):
            raise ValueError(f'{m.name}: invalid lock mapping')
        m.uv[ix] = ([STRANDS+.05,.025]+local*[.90,.95])/[32.,1.]
        # Account for the darker fibre grooves in the albedo map.
        m.colours[ix] *= 1.32
    # Modulation is in linear space. Recover the mean before multiplying by
    # the material, leaving the shadow variation and lighter individual fibres.
    correction = np.ones(32)
    correction[[0,1,4,5,6,7,8,10,13,16,17]] = [1.32,1.19,1.29,1.32,1.29,1.35,1.27,1.093,1.19,1.35,1.27]
    m.colours *= correction[np.floor(m.uv[:,0]*32).astype(int),None]
    exposure = shade(m.xyz,normals,m.tris)
    exposure[light | (styles==TEAM)] = 1
    weather(m,styles,normals,exposure)
    actor = None
    counts = {'source':len(m.tris)}
    for tier, asset in reduce(m,normals,exposure):
        if actor is None:
            actor = dict(size='Large',clips=clips(asset))
        path = root/tier/(m.name+'.glb')
        path.write_bytes(palette(export(asset,actor),tangent_frame(asset)))
        counts[tier] = len(asset.tris)
    return counts
