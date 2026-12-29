"""Bind-space modelling of grave linen, weathered ivory and mortified skin."""
import numpy as np

from skin import CLOTH, FUR, LIGHT, METAL, TEAM
from .necropolis import GHOUL, RISEN, SHADE
from .necro_sculpt import BONE_SURFACE, SKIN_SURFACE


def _dot(a, b):
    return np.einsum('ij,ij->i', a, b)


def _height(p, faces):
    """Shortest altitude of each face. Limits relief on thin strips and caps."""
    a,b,c = p[faces.T]
    cross = np.cross(b-a,c-a)
    span = np.maximum.reduce((_dot(a-b,a-b),_dot(b-c,b-c),_dot(c-a,c-a)))
    return np.sqrt(_dot(cross,cross)/span)


def _patches(faces, mid):
    # One shared sample on each marked edge, including the transition
    # triangles between the densely sampled folds and flat areas.
    code = (mid >= 0) @ [1,2,4]
    out = [faces[code==0]]
    for rotation in range(3):
        for mask, pattern in ((1, ((0,3,2),(3,1,2))),
                              (3, ((0,3,2),(3,4,2),(3,1,4))),
                              (7, ((0,3,5),(3,1,4),(5,4,2),(3,4,5)))):
            if mask == 7 and rotation:
                continue
            select = code == (mask << rotation)%7 if mask!=7 else code==7
            columns = np.roll(np.arange(3), -rotation)
            samples = np.column_stack((faces[select][:,columns],mid[select][:,columns]))
            out.append(samples[:,pattern].reshape(-1,3))
    return np.vstack(out)


def _sample(m, p, faces, normal, remaining):
    other = faces[:,(1,2,0)]
    key = np.minimum(faces,other)*len(p)+np.maximum(faces,other)
    edges, index = np.unique(key.ravel(),return_inverse=True)
    a,b = np.divmod(edges,len(p))
    room = np.full(len(a),np.inf)
    np.minimum.at(room,index,np.repeat(_height(p,faces),3))
    skin = np.asarray(m.bones)
    field = np.array([f[0] for f in m.finish])
    # Preserve material boundaries, emissive glints and joint transitions.
    # Give the finest spacing to the masks, orbit rims and sinews.
    material = field[a]
    valid = ((skin[a]==skin[b]).all(axis=1) & (material==field[b]) &
             (material!=TEAM) & (material!=LIGHT) & (room>.00019))
    d = p[b]-p[a]
    alignment = _dot(normal[a],normal[b])
    fine = (material==BONE_SURFACE) | (material==SKIN_SURFACE)
    spacing = np.where(fine,.0021,np.where(material==METAL,.0045,.0031))
    head = np.array([j[0].startswith(('Head','Jaw','Helm')) for j in m.joints])
    spacing[head[skin[a,0]]] *= .66
    priority = np.minimum(_dot(d,d),36*room**2)*(2-alignment)/spacing**2
    chosen = np.flatnonzero(valid & (priority>1))
    if len(chosen)>remaining:
        chosen = chosen[np.argpartition(-priority[chosen],remaining)[:remaining]]
    if not len(chosen):
        return p,faces,normal
    mid = np.full(len(a),-1)
    mid[chosen] = np.arange(len(chosen))+len(p)
    a,b = a[chosen], b[chosen]
    # Halfway along a cubic Hermite arc with endpoint tangents in the
    # original skin's tangent planes. Keep hammered edges and creases.
    n = normal[a]+normal[b]
    n /= np.maximum(1e-10,np.linalg.norm(n,axis=1))[:,None]
    lift = .125*_dot(d[chosen],normal[b]-normal[a])
    lift *= np.clip((alignment[chosen]-.45)*3,0,1)
    limit = .15*room[chosen]
    points = .5*(p[a]+p[b])+n*np.clip(lift,-limit,limit)[:,None]
    for attribute in (m.weights,m.colours):
        values = np.asarray(attribute)
        attribute.extend(.5*(values[a]+values[b]))
    m.bones.extend([m.bones[i] for i in a])
    m.finish.extend([m.finish[i] for i in a])
    return np.vstack((p,points)),_patches(faces,mid[index].reshape(-1,3)),np.vstack((normal,n))


def finish(m, medium):
    """Lay the relief into the skinned mesh before the material pass."""
    p,faces,n = np.asarray(m.xyz),np.asarray(m.tris),m.normals()
    for _ in range(3):
        remaining = ((368000 if medium else 276000)-len(faces))//2
        if remaining<100:
            break
        old = len(p)
        p,faces,n = _sample(m,p,faces,n,remaining)
        if len(p)==old:
            break
    room = np.full(len(p),np.inf)
    np.minimum.at(room,faces.ravel(),np.repeat(_height(p,faces),3))
    field = np.array([recipe[0] for recipe in m.finish])
    paint = np.asarray(m.colours)
    for material in np.unique(field):
        if material in (LIGHT,TEAM):
            continue
        take = field==material
        x,y,z = p[take].T
        flow = np.sin(28*y+15*x-21*z)+.61*np.cos(49*x+7*y+37*z)
        grain = np.sin(161*x+83*y+105*z+2*flow)*np.cos(92*x-143*y+81*z)
        if material==CLOTH:
            # Hanging folds split into fine bias wrinkles at the waist.
            gathered = np.exp(-((y-.53)/.12)**2)
            wind = 57*y if m.name in SHADE else 12*y
            pleat = np.sin(112*z+79*x+wind+1.6*flow)
            tuck = np.cos(135*y+29*x-46*z+flow)
            depth = .0028*pleat+.0016*gathered*tuck+.00057*grain
            tone = .96+.096*pleat+.08*tuck*gathered+.044*grain
        elif material==BONE_SURFACE:
            # Branching fissures cut through the paler cortical surface.
            seam = np.sin(41*x+57*y+13*z+flow+.41*grain)
            crack = np.exp(-22*seam**2)*np.clip(.6+flow,0,1)
            shell = m.name in ('death-weaver','fate-weaver')
            depth = (.0015*grain+.0011*flow-.0028*crack)*(1.55 if shell else .63)
            tone = .86+.076*flow+.11*grain-.37*crack
        elif material==SKIN_SURFACE:
            dead = m.name in RISEN+GHOUL
            fibres = np.sin(132*z+63*x+29*y+1.7*flow)
            depth = (.0017*fibres+.0013*flow+.00065*grain)*(1 if dead else .28)
            tone = .93+(.051*flow+.095*grain+.045*fibres)*(1 if dead else .39)
            if dead:
                paint[take] *= np.column_stack((1+.08*flow,1-.041*grain,1-.053*flow))
        elif material==FUR:
            locks = np.sin(219*z+177*x+35*y+2.7*flow)
            depth,tone = .00081*locks,.94+.15*locks
        else:
            pits = np.maximum(0,grain-.4)
            depth,tone = .00041*grain-.0022*pits,.99+.051*flow-.39*pits
        limit = np.minimum(.19*room[take],np.maximum(0,.27*y))
        p[take] += n[take]*np.clip(depth,-limit,limit)[:,None]
        paint[take] *= tone[:,None]
    m.xyz,m.tris,m.colours = list(p),list(faces),list(np.clip(paint,0,1))
