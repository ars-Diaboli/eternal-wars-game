"""Combed guard hair and keratin scales attached to the fitted creature skins."""
import numpy as np

from skin import FUR, X, Y, Z
from roster.dungeon_fine import SCALES


def directions(rows):
    return rows/np.maximum(np.linalg.norm(rows,axis=1,keepdims=True),1e-10)


def roots(m, count, finish, family):
    """Choose exposed points on the actual skin. Reject armour-covered roots.

    Sample triangles by surface area and look down each of the three axes.
    Keep the closest samples on both sides of each silhouette. A single bone
    pair per face keeps every lock attached as the limb swings.
    """
    rng = np.random.default_rng(375)
    points = np.asarray(m.xyz)
    faces = np.asarray(m.tris)
    a,b,c = points[faces].transpose(1,0,2)
    normal = np.cross(b-a,c-a)
    areas = np.linalg.norm(normal,axis=1)
    samples = max(60000,64*count)
    selected = rng.choice(len(faces),size=samples,p=areas/areas.sum())
    indices = faces[selected]
    weights = rng.random((samples,2))
    flip = weights.sum(1)>1
    weights[flip] = 1-weights[flip]
    weights = np.column_stack((weights,1-weights.sum(1)))
    q = np.einsum('ijk,ij->ik',points[indices],weights)
    joint = np.asarray(m.bones)[:,0]
    material = np.asarray([f[0] for f in m.finish])
    bone = joint[indices[:,0]]
    exposed = np.zeros_like(q)
    grid = np.floor((q-q.min(0))/.012).astype(int)
    for k in range(3):
        tile = grid[:,(k+1)%3]*512+grid[:,(k+2)%3]
        for s in (-1,1):
            depth = s*q[:,k]
            closest = np.full(tile.max()+1,-np.inf)
            np.maximum.at(closest,tile,depth)
            exposed[:,k] += s*(depth>=closest[tile]-.003)
    eligible = ((material[indices]==finish).all(1)&
                (joint[indices]==bone[:,None]).all(1)&(q[:,1]>.068))
    skull = np.array([label=='Skull_C' for label,_,_ in m.joints])[bone]
    pivot = next(p for name,_,p in m.joints if name=='Skull_C')
    if finish==FUR:
        # Leave the whisker pads, eyes, ears and horn sheaths uncovered.
        eligible &= ~skull|((q[:,0]<pivot[0]+.095)&(abs(q[:,2])<.207))
    elif family=='raider':
        eligible &= ~skull|(q[:,0]<pivot[0]+.025)|(q[:,0]>pivot[0]+.152)
    n = directions(normal[selected])
    facing = (n*exposed).sum(1)
    choices = np.flatnonzero(eligible&(facing>.28))
    # Avoid an artificial fringe of equally spaced tips.
    i = rng.choice(choices,size=count,replace=False)
    dye = np.einsum('ijk,ij->ik',np.asarray(m.colours)[indices[i]],weights[i])
    anchor = indices[i,0]
    return q[i],n[i],dye,anchor,skull[i],rng


def patches(m, family):
    """Sweep a pointed, closed cross section along each combed lock or scute."""
    bull = family=='minotaur'
    jungle = m.name.startswith('jungle')
    scaled = family in ('reptile','raider')
    if scaled:
        count = 1070 if family=='reptile' else 540
    elif bull:
        count = 1780 if m.name.endswith('guard') else 2270
    else:
        count = 1620 if jungle else 1110
    finish = SCALES if scaled else FUR
    q,n,dye,anchor,head,rng = roots(m,count,finish,family)
    x,y,z = q.T
    variation = rng.uniform(-1,1,(count,1))
    if scaled:
        # Scales on the skull point toward the nape, the rest down the limb.
        flow = np.where(head[:,None],-X+.17*Y,-Y-.24*X)
        if family=='raider':
            flow[x<-.34] = -X-.54*Y
        length = (.032+.008*variation)*np.where(head[:,None],.72,1.)
        width = .369*length
        rows = ((0,.19,-.12),(.17,.72,.01),(.37,1,.05),(.57,.96,.092),
                (.75,.72,.117),(.88,.4,.132),(1,.061,.116))
        sides = 8
    else:
        # The lion mane streams rearward at the temples and drops from the
        # brisket. The tiger's guard hair lies flatter, following its stripes.
        ruff = ((x>.146)&(y>.52))|head
        flow = np.where((y>.413)[:,None],-X-.46*Y,-Y-.34*X)
        if bull:
            flow = np.where(head[:,None],-X-.72*Y,-Y-.21*X)
            ruff = head|(y>1.21)
        length = (.047+.019*variation)*np.where(ruff[:,None],1.61 if jungle else 2.48,1.)
        length *= np.clip((y[:,None]-.023)/.127,.42,1)
        width = (.136 if jungle else .155)*length
        rows = ((0,.21,-.087),(.12,.81,.005),(.26,1,.084),(.48,.83,.145),
                (.68,.59,.19),(.867,.28,.184),(1,.044,.116))
        sides = 6
    flow += rng.normal(0,.122 if scaled else .217,q.shape)
    across = directions(np.cross(n,flow))
    along = np.cross(across,n)
    angle = np.arange(sides)*2*np.pi/sides
    section = (np.cos(angle)[None,:,None]*across[:,None,:]+
               (.34 if scaled else .39)*np.sin(angle)[None,:,None]*n[:,None,:])
    dye *= rng.uniform(.72,1.14,(count,1))
    start = len(m.xyz)
    for row,(t,w,h) in enumerate(rows):
        curve = variation*(.12 if scaled else .32)*(t*t-.39*t)
        center = q+length*(t*along+h*n+curve*across)
        ring = center[:,None,:]+(width*w)[:,None,:]*section
        # Dark contact line beneath each scale, with a bright keel catching light.
        shade = (.56+.62*t)+(.28 if scaled else .19)*np.sin(angle)
        colors = np.clip(dye[:,None,:]*shade[None,:,None],0,1)
        m.xyz.extend(ring.reshape(-1,3))
        m.colours.extend(colors.reshape(-1,3))
        m.finish.extend([(finish,0)]*(count*sides))
        for attr in (m.bones,m.weights):
            attr.extend(value for index in anchor for value in [attr[index]]*sides)
        if row:
            a = start+((row-1)*count+np.arange(count))[:,None]*sides
            i = (a+np.arange(sides)).ravel()
            j = (a+np.roll(np.arange(sides),-1)).ravel()
            m.tris.extend(np.column_stack((i,j,i+count*sides)))
            m.tris.extend(np.column_stack((j,j+count*sides,i+count*sides)))
    a = start+np.arange(count)*sides
    b = a+(len(rows)-1)*count*sides
    for i in range(1,sides-1):
        m.tris.extend(np.column_stack((a,a+i+1,a+i)))
        m.tris.extend(np.column_stack((b,b+i,b+i+1)))
