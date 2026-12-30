"""Reduce both mounted hero tiers from the finished workshop masters."""
import argparse
from concurrent.futures import ProcessPoolExecutor
import csv
import json
from pathlib import Path
from struct import pack, unpack_from
import subprocess

import numpy as np

from assemble import HERE, roster
from hero_export import CAPS, STRANDS


def simplify(arrays, faces, names, pivot, target, combat, owl):
    p = arrays['POSITION']
    normals = arrays['NORMAL']
    indices = faces.astype('<u4')
    raw = subprocess.check_output(['node', HERE/'exposure.mjs', '--coverage'],
        input=pack('<2I',len(p),indices.size)+p.tobytes()+normals.tobytes()+indices.tobytes())
    views = np.frombuffer(raw,'<f4')
    # 0 can collapse in either pass, 2 only in the second, 1 is permanent.
    pins = np.where(views>0,2,0).astype('u1')
    joint = arrays['JOINTS_0'][:,0]
    paint = arrays['TEXCOORD_0'][:,0]
    skull = joint==names.index('Skull_C_hero')
    face = skull & (paint==10) & (p[:,0]>pivot[0]+.018)
    pins[face | (joint==names.index('Pennon_C_hero'))] = 1
    # Hold the axis bounds, studio framing, all articulated pieces and ground contact.
    right = np.array([1.,0.,-.53])
    up = np.cross([.53,.102,1.],right)
    axes = np.column_stack((p,p@right,p@up))
    for j in np.unique(joint):
        ix = np.flatnonzero(joint==j)
        q = axes[ix]
        pins[ix[q.argmin(0)]] = pins[ix[q.argmax(0)]] = 1
    pins[np.unique(indices[np.any(pins[indices]==1,axis=1)])] = 1
    if owl:
        # Feather cards overlap in several layers. Check the static mount
        # alone, so the swaying rider, mantle and staff cannot hide feathers.
        fixed = np.array([not n.endswith('_hero') and not n.startswith('Tail_') for n in names])
        mount = np.flatnonzero(fixed[joint[indices]].all(axis=1))
        raw = subprocess.check_output(['node', HERE/'exposure.mjs','--coverage','--plumage'],
            input=pack('<2I',len(p),mount.size*3)+p.tobytes()+normals.tobytes()+indices[mount].tobytes())
        samples = np.frombuffer(raw,'<f4',count=len(p))
        visible = np.frombuffer(raw,'u1',offset=samples.nbytes)
        # Cull only fully buried feather panels where no pixel or corner
        # was exposed from any direction. Keep the underlying body intact.
        tri = indices[mount]
        buried = (visible==0) & (samples[tri].max(axis=1)==0) & (paint[tri[:,0]]==11)
        drop = mount[buried & (pins[tri]!=1).all(axis=1)]
        if len(drop)<len(indices)-target:
            indices = np.delete(indices,drop,axis=0)
    # Penalise changing joint influences and collapsing across hair flow.
    uv = arrays['TEXCOORD_1']
    hair = np.floor(uv[:,0]*32)==STRANDS
    flow = np.where(hair[:,None],uv*[32.,1.]-[STRANDS+.5,.5],0.)
    t = np.arange(len(names))
    signature = np.stack((np.sin(2.4*t),np.cos(2.4*t),np.sin(4.44*t)),axis=1)
    bind = (signature[arrays['JOINTS_0']]*arrays['WEIGHTS_0'][:,:,None]).sum(axis=1)
    attrs = np.column_stack((normals,arrays['COLOR_0'],bind,flow))
    # Prioritise the silhouette and tonal changes at the head. Buried seams
    # are kept connected, even where an idle rotation can reveal them.
    attrs[skull,:6] *= 2.8 if combat else 1.65
    attrs[hair,:6] *= 1.35
    attrs[views==0,:6] *= .18
    packet = (pack('<4I',len(p),indices.size,target,0)+p.tobytes()
              +attrs.astype('<f4').tobytes()+indices.tobytes()+pins.tobytes())
    raw = subprocess.check_output(['node',HERE/'reduce.mjs','--optimise'],input=packet)
    triangles = np.frombuffer(raw,'<u4').reshape(-1,3)
    a,b,c = p[triangles].transpose(1,0,2)
    triangles = triangles[np.linalg.norm(np.cross(b-a,c-a),axis=1)>0]
    keep, remap = np.unique(triangles.ravel(),return_inverse=True)
    if not 0<len(triangles)<=target or not np.isin(np.flatnonzero(pins==1),keep).all():
        raise ValueError('Exceeded target or lost a protected vertex')
    return keep, remap.astype(faces.dtype)


def reduce_file(source, dest, tier, reducer=None):
    data = source.read_bytes()
    end = 20+unpack_from('<I',data,12)[0]
    doc = json.loads(data[20:end])
    views = doc['bufferViews']
    buffers = [data[end+8+v['byteOffset']:end+8+v['byteOffset']+v['byteLength']] for v in views]
    accessors = doc['accessors']
    def array(i):
        a = accessors[i]
        view = a['bufferView']
        if a.get('byteOffset',0) or 'byteStride' in views[view]:
            raise ValueError('Expected separate, tightly packed workshop accessors')
        dtype = {5121:'u1',5123:'<u2',5125:'<u4',5126:'<f4'}[a['componentType']]
        return np.frombuffer(buffers[view],dtype).reshape(a['count'],-1)
    mesh, = doc['meshes']
    primitive, = mesh['primitives']
    attrs = primitive['attributes']
    arrays = {k:array(i) for k,i in attrs.items()}
    faces = array(primitive['indices']).reshape(-1,3)
    skin, = doc['skins']
    names = [doc['nodes'][i]['name'] for i in skin['joints']]
    if reducer is None:
        pivot = -array(skin['inverseBindMatrices'])[names.index('Skull_C_hero'),12:15]
        target = min(len(faces),CAPS[tier])*7//10
        owl = tier=='lod0' and source.stem.startswith('swamp-bestiary-magic-')
        keep, remap = simplify(arrays,faces,names,pivot,target,tier=='combat',owl)
    else:
        keep, remap = reducer(arrays,faces,names)
    # Copy the surviving vertex records verbatim. Keep every non-geometry
    # buffer (including the inverse binds, animation and images) byte-identical.
    def replace(i, values):
        a = accessors[i]
        buffers[a['bufferView']] = values.tobytes()
        a['count'] = len(values)
    for k,i in attrs.items():
        replace(i,arrays[k][keep])
    replace(primitive['indices'],remap)
    binary = bytearray()
    for v,b in zip(views,buffers):
        v.update(byteOffset=len(binary),byteLength=len(b))
        binary.extend(b)
        binary.extend(bytes(-len(binary)%4))
    doc['buffers'][0]['byteLength'] = len(binary)
    head = json.dumps(doc,separators=(',',':'),allow_nan=False).encode()
    head += b' '*(-len(head)%4)
    out = (pack('<4sIII4s',b'glTF',2,28+len(head)+len(binary),len(head),b'JSON')
           +head+pack('<I4s',len(binary),b'BIN\0')+binary)
    dest.write_bytes(out)
    return source.stem,tier,len(faces),len(remap)//3,len(data),len(out)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',required=True,type=Path)
    parser.add_argument('--out',required=True,type=Path)
    parser.add_argument('--jobs',type=int,default=4)
    args = parser.parse_args()
    if args.source.resolve()==args.out.resolve():
        parser.error('Choose a separate output directory to preserve the masters')
    rows = []
    with ProcessPoolExecutor(args.jobs) as pool:
        jobs = {}
        for tier in CAPS:
            (args.out/tier).mkdir(parents=True,exist_ok=True)
            for key in roster():
                rel = Path(tier)/('-'.join(key)+'.glb')
                jobs[rel] = pool.submit(reduce_file,args.source/rel,args.out/rel,tier)
        for rel,job in jobs.items():
            try:
                row = job.result()
            except Exception as exc:
                raise RuntimeError(f'Failed to optimise {rel}') from exc
            print(*row,flush=True)
            rows.append(row)
    with (args.out/'savings.csv').open('w',newline='',encoding='utf-8') as fp:
        csv.writer(fp).writerows([('hero','tier','original','optimised','bytes_before','bytes_after'),*rows])


if __name__=='__main__':
    main()
