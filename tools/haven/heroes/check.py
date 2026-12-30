"""Verify the binary output, including bind transforms, live faces and both budgets."""
import argparse
import csv
import json
import struct
from pathlib import Path

import numpy as np

from assemble import ROOT, roster
from hero_export import CAPS, STRANDS, surface, relief
from skin import FUR


def verify(path, limit, motion=None):
    def require(ok, what):
        if not ok:
            raise ValueError(f'{path}: {what}')

    data = path.read_bytes()
    magic, version, length, size, kind = struct.unpack_from('<4sIII4s',data)
    require((magic,version,length,kind)==(b'glTF',2,len(data),b'JSON'),'invalid GLB')
    scene = json.loads(data[20:20+size])
    binary = memoryview(data)[28+size:]
    require(len(binary)==scene['buffers'][0]['byteLength'],'buffer length')
    for view in scene['bufferViews']:
        start = view['byteOffset']
        require(start%4==0 and start+view['byteLength']<=len(binary),'misaligned buffer')
    for image in scene['images']:
        start = scene['bufferViews'][image['bufferView']]['byteOffset']
        require(binary[start:start+8]==b'\x89PNG\r\n\x1a\n','missing embedded material')

    def read(index):
        acc = scene['accessors'][index]
        view = scene['bufferViews'][acc['bufferView']]
        dtype = {5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[acc['componentType']]
        offset = view['byteOffset']
        a = np.frombuffer(binary[offset:offset+view['byteLength']],dtype)
        require(np.isfinite(a).all(),'non-finite stream')
        return a.reshape(acc['count'],-1)

    mesh, = scene['meshes']
    face, = mesh['primitives']
    ids = read(face['indices']).reshape(-1,3)
    attrs = {k:read(i) for k,i in face['attributes'].items()}
    xyz = attrs['POSITION']
    require(0<len(ids)<=limit and ids.max()<len(xyz),'invalid count or index')
    require(all(len(a)==len(xyz) for a in attrs.values()),'attribute count')
    require(np.allclose(np.linalg.norm(attrs['NORMAL'],axis=1),1,atol=.0002),'normals')
    tangents = attrs['TANGENT']
    require(np.allclose(np.linalg.norm(tangents[:,:3],axis=1),1,atol=.0002)
            and np.all(np.abs(tangents[:,3])==1)
            and np.allclose((attrs['NORMAL']*tangents[:,:3]).sum(1),0,atol=.0002),'tangent frame')
    p,q,r = xyz[ids].transpose(1,0,2)
    require(np.all(np.linalg.norm(np.cross(q-p,r-p),axis=1)>0),'collapsed triangle')
    require(abs(xyz[:,1].min())<1.e-5 and abs(xyz[:,1].max()-1.86)<1.e-5,'fit')
    finish = attrs['TEXCOORD_0'][:,0]
    require(not np.ptp(finish[ids],axis=1).any(),'inconsistent triangle paint')
    cell = np.floor(32*attrs['TEXCOORD_1'][:,0])
    require(not np.ptp(cell[ids],axis=1).any(),'triangle crosses finish palette')
    hair = cell==STRANDS
    require(np.all((cell==finish)|((finish==2)&np.isin(cell,[23,24,25]))|
                   (hair&(finish==FUR))),'incorrect finish')
    st = attrs['TEXCOORD_1'][hair]*[32,1]-[STRANDS,0]
    require(np.all((st>0)&(st<1)),'invalid lock coordinates')
    pbr = scene['materials'][face['material']]['pbrMetallicRoughness']
    detail = scene['textures'][pbr['baseColorTexture']['index']]
    view = scene['bufferViews'][scene['images'][detail['source']]['bufferView']]
    start = view['byteOffset']
    require(struct.unpack_from('>II',binary,start+16)==(8192,512),'grain atlas size')
    packed = binary[start+41:start+41+struct.unpack_from('>I',binary,start+33)[0]]
    import zlib
    decoded = np.frombuffer(zlib.decompress(packed),dtype='u1').reshape(512,8193)
    require(not decoded[:,0].any() and np.array_equal(decoded[:,1:],surface()),'grain atlas content')
    normal = scene['materials'][face['material']]['normalTexture']
    image = scene['images'][scene['textures'][normal['index']]['source']]
    start = scene['bufferViews'][image['bufferView']]['byteOffset']
    require(normal['texCoord']==1 and struct.unpack_from('>IIBB',binary,start+16)==(8192,512,8,2),
            'normal map layout')
    packed = binary[start+41:start+41+struct.unpack_from('>I',binary,start+33)[0]]
    decoded = np.frombuffer(zlib.decompress(packed),dtype='u1').reshape(512,8192*3+1)
    require(not decoded[:,0].any() and np.array_equal(decoded[:,1:].reshape(512,8192,3),relief()),
            'normal map content')
    require(pbr['baseColorTexture']['texCoord']==1 and pbr['metallicRoughnessTexture']['texCoord']==1,
            'surface texture coordinates')
    require(np.min(attrs['COLOR_0'])>=0 and np.max(attrs['COLOR_0'])<=1,'colour range')
    skin, = scene['skins']
    joints,weights = attrs['JOINTS_0'],attrs['WEIGHTS_0']
    require(joints.max()<len(skin['joints']) and np.allclose(weights.sum(1),1),'rig')
    require(weights.min()>=0 and not weights[:,2:].any(),'skin weights')
    nodes = scene['nodes']
    parent = {child:i for i,n in enumerate(nodes) for child in n.get('children',[])}
    pivots = {}
    for i in skin['joints']:
        pivots[i] = np.asarray(nodes[i]['translation'])+pivots.get(parent.get(i),0)
    bind = read(skin['inverseBindMatrices'])
    require(np.allclose(bind[:,12:15],-np.array(list(pivots.values())),atol=.00001),'inverse bind')
    names = [nodes[i]['name'] for i in skin['joints']]
    require(len(names)==len(set(names)) and 'Rider_C_hero' in names,'joint names')
    cloth = names.index('Pennon_C_hero')
    require(np.any(finish==3) and np.all(joints[finish==3,0]==cloth),'player colour')
    require(np.any((finish!=3)&(joints[:,0]==cloth)),'neutral emblem')
    pole = pivots[skin['joints'][cloth]]
    flag = xyz[joints[:,0]==cloth]
    head = xyz[joints[:,0]==names.index('Skull_C_hero')]
    require(flag[:,0].max()<pole[0] and flag[:,0].min()<pole[0]-.29,'trailing pennant')
    require(flag[:,1].min()>head[:,1].max()+.02,'pennant clearance')
    grip = pivots[parent[skin['joints'][cloth]]]
    require(pole[1]>grip[1]+.42,'standard height')
    animations = scene['animations']
    require([a['name'] for a in animations]==['Idle','Move','Cast'],'expected idle, movement and cast')
    samples = []
    keyed = None
    poses = {}
    for animation in animations:
        clip = animation['name']
        poses[clip] = {}
        tracks, moving = set(), set()
        for channel in animation['channels']:
            sampler = animation['samplers'][channel['sampler']]
            times,values = read(sampler['input']).ravel(), read(sampler['output'])
            require(len(times)==len(values) and (np.diff(times)>0).all()
                    and times[0]==0 and times[-1]==(4 if clip=='Idle' else 1),'clip timing')
            target = channel['target']
            node, kind = nodes[target['node']], target['path']
            bone = node['name']
            require(bone in names and (bone,kind) not in tracks,'duplicated or unknown target')
            tracks.add((bone,kind))
            poses[clip][target['node'],kind] = values
            if kind=='rotation':
                require(np.allclose(np.linalg.norm(values,axis=1),1,atol=1.e-5),'rotation length')
                rest = [0,0,0,1]
            else:
                require(kind=='translation' and bone=='Body_C','unexpected root motion')
                rest = node['translation']
            require(np.allclose(values[0],values[-1],atol=1.e-5),f'{clip} discontinuity')
            if clip=='Cast':
                require(np.allclose(values[0],rest,atol=1.e-5),'cast must return to rest')
            if np.ptp(values,axis=0).max()>.001:
                moving.add(bone)
            samples.append((times.tobytes(),values.tobytes()))
        require(keyed is None or keyed==tracks,'incomplete pose reset between clips')
        keyed = tracks
        if clip=='Move':
            legs = {n for n in names if n.startswith(('Thigh_', 'Haunch_', 'Foreleg_'))
                    and not n.endswith('_hero')}
            require(len(legs)>=2 and legs|{'Body_C','Rider_C_hero'}<=moving,'stationary gait')
        if clip=='Cast':
            require({'Rider_C_hero','UpperArm_L_hero','UpperArm_R_hero'}<=moving,'stationary cast')
    if motion is not None:
        from motion_check import measure
        try:
            metrics = measure(pivots,parent,names,poses,xyz,joints,weights)
        except ValueError as error:
            raise ValueError(f'{path}: {error}') from error
        motion.append((path.stem,path.parent.name,*metrics))
    return len(ids), (nodes,bind.tobytes(),animations,samples), xyz, ids


def travel(xyz, ids):
    """Unoccluded triangle areas at 1440p for the three adventure headings."""
    measurements = []
    tilt = np.deg2rad(24.29)
    origin = xyz - [0,1.86*.44,0]
    for a in np.deg2rad([-45,0,45]):
        ahead = np.array([np.sin(a)*np.sin(tilt),np.cos(tilt),np.cos(a)*np.sin(tilt)])
        right = np.array([np.cos(a),0,-np.sin(a)])
        uv = origin @ np.stack((right,np.cross(ahead,right))).T
        uv *= (720/np.tan(np.deg2rad(37.5)))/(15-(origin@ahead)[:,None])
        a,b,c = uv[ids].transpose(1,0,2)
        u,v = (b-a).T,(c-a).T
        tiny = np.abs(u[0]*v[1]-u[1]*v[0])<4
        measurements.append((*np.ptp(uv,axis=0),100*tiny.mean()))
    return np.mean(measurements,axis=0).round(2)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root',type=Path,default=ROOT/'artifacts/mounted-heroes')
    parser.add_argument('--motion',action='store_true',help='Measure animated foot contact and cast reach')
    args = parser.parse_args()
    root = args.root
    motion = [] if args.motion else None
    names = {'-'.join(k) for k in roster()}
    savings = root/'savings.csv'
    reduced = {}
    if savings.is_file():
        with savings.open(newline='',encoding='utf-8') as fp:
            reduced = {(r['hero'],r['tier']):(int(r['original']),int(r['optimised']))
                       for r in csv.DictReader(fp)}
        if set(reduced)!={(name,tier) for name in names for tier in CAPS}:
            raise ValueError('Incomplete optimisation report')
    has_map = (root/'map').is_dir()
    for tier in [*CAPS, *(['lod1','map'] if has_map else [])]:
        if names!={p.stem for p in (root/tier).glob('*.glb')}:
            raise ValueError(f'Unexpected roster in {tier}')
    rows = []
    for name in sorted(names):
        base, lod = [verify(root/tier/(name+'.glb'),limit,motion) for tier,limit in CAPS.items()]
        if reduced:
            for tier,count in zip(CAPS,(base[0],lod[0])):
                before,after = reduced[name,tier]
                if after!=count or count>min(before,CAPS[tier])*7//10:
                    raise ValueError(f'{name} {tier}: incorrect reduction or stale report')
        if base[1]!=lod[1] or base[0]<=lod[0]:
            raise ValueError(f'{name}: mismatched hierarchy or clip, or no reduction')
        middle = verify(root/'lod1'/(name+'.glb'),35_000,motion) if has_map else None
        view = verify(root/'map'/(name+'.glb'),10_000,motion) if has_map else lod
        if middle and (view[1]!=base[1] or middle[1]!=base[1] or not view[0]<middle[0]<lod[0]):
            raise ValueError(f'{name}: incompatible map levels')
        rows.append((name,base[0],lod[0],middle[0] if middle else '',len(base[1][0])-1,view[0],*travel(*view[2:])))
    with (root/'measurements.csv').open('w',newline='',encoding='utf-8') as fp:
        csv.writer(fp).writerows([('hero','combat','lod0','lod1','joints','review_triangles',
                                  'travel_width_px','travel_height_px','under_2px2_percent'),*rows])
    print(f'{len(rows)} mounted heroes verified')
    if motion:
        with (root/'motion.csv').open('w',newline='',encoding='utf-8') as fp:
            csv.writer(fp).writerows([('hero','tier','ground_min_mm','slip_mm_per_sample',
                                       'max_slip_mm','cast_reach_mm','cast_foot_shift_mm'),*motion])
    tiers = {'combat': 1, 'lod0': 2}
    if has_map:
        tiers.update(lod1=3, lod2=5)
    for label, index in tiers.items():
        counts = [row[index] for row in rows]
        print(f'{label}: {min(counts):,} to {max(counts):,} triangles')


if __name__ == '__main__':
    main()
