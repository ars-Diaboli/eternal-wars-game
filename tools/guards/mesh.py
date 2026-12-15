"""Write a single indexed primitive with UV and animation weights."""
import json
import struct
import numpy as np


def export(folder,name,pts,idx,uv,motion):
    if len(idx)>32000 or len(pts)>65535:
        raise ValueError(f'{name}: {len(idx)} triangles, {len(pts)} vertices')
    a,b,c=pts[idx].transpose((1,0,2))
    normals=np.zeros_like(pts)
    fn=np.cross(b-a,c-a)
    if not np.isfinite(pts).all() or np.min(np.linalg.norm(fn,axis=1))<1e-13:
        raise ValueError(f'{name}: invalid triangle')
    for col in idx.T:
        np.add.at(normals,col,fn)
    normals/=np.maximum(1e-10,np.linalg.norm(normals,axis=1,keepdims=True))
    doc=dict(asset=dict(version='2.0',generator='Eternal Wars guard sculptor'),
             scene=0,scenes=[dict(nodes=[0])],nodes=[dict(mesh=0,name=name)],
             images=[dict(uri=f'textures/icon_creature_{name}.png')],
             textures=[dict(source=0)],
             materials=[dict(name='Paint',pbrMetallicRoughness=dict(baseColorTexture=dict(index=0),
                             metallicFactor=0,roughnessFactor=.75))],
             accessors=[],bufferViews=[])
    blob = bytearray()

    def accessor(array, kind='VEC3'):
        ar = np.asarray(array, dtype='<u2' if kind=='SCALAR' else '<f4')
        number = len(doc['accessors'])
        doc['bufferViews'].append(dict(buffer=0,byteOffset=len(blob),byteLength=ar.nbytes))
        info = dict(bufferView=number,componentType=5123 if kind=='SCALAR' else 5126,count=len(ar),type=kind)
        if number == 0:
            info.update(min=ar.min(0).tolist(),max=ar.max(0).tolist())
        doc['accessors'].append(info)
        blob.extend(ar.tobytes())
        blob.extend(bytes(-len(blob)%4))
        return number

    attributes = dict(POSITION=accessor(pts), NORMAL=accessor(normals),
                      TEXCOORD_0=accessor(uv,'VEC2'), TEXCOORD_1=accessor(motion,'VEC2'))
    doc['meshes'] = [dict(primitives=[dict(attributes=attributes, indices=accessor(idx.ravel(),'SCALAR'), material=0)])]
    doc['buffers'] = [dict(byteLength=len(blob))]
    data = json.dumps(doc,separators=(',',':')).encode()
    data += b' '*(-len(data)%4)
    file = folder / ('guard_'+name.replace('.','_')+'.glb')
    file.write_bytes(struct.pack('<4sIIII',b'glTF',2,28+len(data)+len(blob),len(data),0x4e4f534a)+data+
                     struct.pack('<II',len(blob),0x004e4942)+blob)
    return len(idx)
