"""Solid, painted map miniatures from alpha contours and monocular depth."""
import csv
import shutil
from concurrent.futures import ProcessPoolExecutor
from itertools import repeat
import runpy

import numpy as np
from PIL import Image
from scipy import ndimage as ndi
from scipy.spatial import Delaunay

from depth import ROOT, ART, cached
from mesh import export

OUT = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/creatures'


def triangulate(mask,dist,step):
    # Dense silhouette sampling keeps thin horns, talons, reins and bowstrings.
    edge = mask & (dist <= 1.01)
    y,x = np.nonzero(edge)
    _,keep = np.unique((y//2)*512+x//2,return_index=True)
    corners = np.column_stack((x[keep],y[keep]))
    y,x = np.mgrid[0:512:step,0:512:step]
    x = (x+y//step%2*(step//2))%512
    inside = dist[y,x]>1.01
    points = np.vstack((corners,np.column_stack((x[inside],y[inside]))))
    tris = Delaunay(points).simplices
    tri = points[tris]
    good = np.ones(len(tris),bool)
    for check in [tri.mean(1),*((tri[:,i]+tri[:,i-1])*.5 for i in range(3))]:
        a,b = np.rint(check).astype(int).T
        good &= mask[b,a]
    tris = tris[good,::-1]  # PNG y runs downwards.
    used, remap = np.unique(tris,return_inverse=True)
    tris = remap.reshape(-1,3)
    points = points[used]
    edges = np.vstack([tris[:,[i,i-1]] for i in range(3)])
    _,index,count = np.unique(np.sort(edges,axis=1),axis=0,return_index=True,return_counts=True)
    rim = edges[index[count==1]]
    a,b = rim.T
    n = len(points)
    faces = np.vstack((tris,tris[:,::-1]+n,np.column_stack((a,b,a+n)),np.column_stack((b,b+n,a+n))))
    return points,faces


def surface(key):
    path=ART/f'icon_creature_{key}.png'
    # World paint has its own mipmapped import, separate from the UI portrait.
    shutil.copyfile(path,OUT/'textures'/path.name)
    rgba=np.asarray(Image.open(path).convert('RGBA'))
    depth=np.load(cached(path))
    mask=rgba[:,:,3]>68
    labels,_=ndi.label(mask)
    mask &= np.bincount(labels.ravel())[labels]>10
    dist=ndi.distance_transform_edt(np.pad(mask,1))[1:-1,1:-1]
    weight=ndi.gaussian_filter(mask.astype(float),2)
    smooth=ndi.gaussian_filter(depth*mask,2)/np.maximum(.001,weight)
    low,high=np.percentile(smooth[dist>4],[2,98])
    field=np.clip((smooth-low)/max(.001,high-low),0,1)
    step=max(2,int(np.sqrt(mask.sum()/4800)))
    while True:
        points,faces=triangulate(mask,dist,step)
        if len(faces)<25000 or step>=9:
            break
        step+=1
    x,y=points.T
    # Rounded section near the outline, broad volumes over the torso.
    # Retain soft depth discontinuities between overlapping limbs.
    radius=np.minimum(1,dist[y,x]/52)
    thickness=5+51*np.sqrt(radius*(2-radius))
    center=(field[y,x]-.5)*66
    relief=(rgba[y,x,:3].mean(1)/255-.4)*2
    front=center+thickness+relief
    rear=center*.45-thickness
    rear=np.minimum(front-4,rear)
    # Taper cropped boundaries on the mesh, leaving the painting intact.
    u,v=points.astype(float).T.copy()
    for axis,other,edge in ((u,v,0),(u,v,511),(v,u,0),(v,u,511)):
        delta=abs(axis-edge)
        border=delta==0
        if not border.any():
            continue
        coords=np.sort(other[border])
        for strip in np.split(coords,np.flatnonzero(np.diff(coords)>5)+1):
            center=(strip[0]+strip[-1])*.5
            width=strip[-1]-strip[0]+5
            t=np.clip(1-abs(other-center)/(width*.55),0,1)
            lift=min(48,width*.52)*np.sin(t*1.57)*np.clip(1-delta/42,0,1)**2
            axis+=(-1 if edge==0 else 1)*lift
    px=u-(u.min()+u.max())*.5
    py=v.max()-v
    foot=np.clip(py/75,0,1)
    front=front*foot+1
    rear=rear*foot-1
    pos=np.vstack((np.column_stack((px,py,front)),np.column_stack((px,py,rear))))
    # Keep both surfaces coincident in the projection of the painting.
    uv=np.tile((points+.5)/512,(2,1))
    return pos,faces,uv


def sculpt(row,traits):
    key=row['id']
    pos,faces,uv=surface(key)
    height=.78 if key.split('.')[1] in {'halfling','gremlin','gremlin-master','goblin','hobgoblin',
                                             'dwarf','dwarf-defender','pixie','sprite','imp','familiar'} else 1.
    pos*=min(height/pos[:,1].max(),1.24/np.ptp(pos[:,0]))
    x,y,z=pos.T
    # UV2.x/y are wing and tail influences. Flying adds one to the first channel.
    wing=np.zeros(len(pos))
    tail=np.zeros(len(pos))
    tags=traits[key]
    if tags & {'wings','bat'}:
        wing=np.clip((abs(x)-.105)*2.1,0,.91)*np.clip((y-.21)*3,0,1)
    if tags & {'snake','djinn','cobra','animal','vortex','eye','cape','robe'}:
        tail=np.clip((.46-y)*3,0,1)*np.clip((abs(x)-.04)*3,0,1)
    if 'Flying' in row['capabilities']:
        wing+=1
    return export(OUT,key,pos,faces,uv,np.column_stack((wing,tail)))


def main():
    traits={}
    for line in (ROOT/'tools/guards/motion.txt').read_text().splitlines():
        key,*tags=line.split()
        traits[key]=set(tags)
    with (ROOT/'src/Core/data/creatures.csv').open(encoding='utf-8-sig') as source:
        rows=list(csv.DictReader(source))
    assert sorted(traits)==sorted(row['id'] for row in rows)
    (OUT/'textures').mkdir(exist_ok=True,parents=True)
    with ProcessPoolExecutor(max_workers=5) as pool:
        counts=list(pool.map(sculpt,rows,repeat(traits)))
    pipeline=runpy.run_path(str(ROOT/'tools/model-textures.py'))
    run=pipeline['Run'](False)
    for path in sorted(OUT.glob('guard_*.glb')):
        run.model(path)
    print(len(counts),'guards. Triangles min, median, max:',min(counts),np.median(counts),max(counts))


if __name__=='__main__':
    main()
