"""Shape the existing tree pack in its own coordinates, before material-slot conversion."""
import importlib
import os
from functools import lru_cache
from pathlib import Path
from types import SimpleNamespace
import zlib

import numpy as np

from conifer_lod import CONIFERS
from obstacle_fit import GROVE


def snag(name, catalog):
    """Keep the original single bark finish, including shared relief and catalogue variants."""
    from tempfile import TemporaryDirectory
    from obstacle_parts import Patch
    from scenery_parts import glb
    import snag_trees

    spec = GROVE[name]
    patch = Patch(spec)
    snag_trees.build(patch)
    with TemporaryDirectory() as working:
        folder = Path(working)
        patch.save(folder, float(spec['scale']), catalog)
        model = (folder/(name+'.glb')).read_bytes()
    if name in catalog.meshes:
        return model
    # Match the shared images selected by the original pack's byte de-duplication.
    species = name.removeprefix('deadtree_')
    grain = 'bleached_snag' if species == 'storm_pine' else species
    rough = {'burnt_cedar': 'charred_oak', 'crooked_juniper': 'windswept_pine',
             'dry_thorn': 'twin_birch'}.get(species, grain)
    doc, binary = glb['read_glb'](model)
    for image, wood, suffix in zip(doc['images'], (species, grain, rough), ('albedo', 'normal', 'orm'), strict=True):
        image['uri'] = f'textures/deadtree_{wood}_wood_{suffix}.png'
    doc['materials'][0]['name'] = species+'_wood'
    return glb['write_glb'](doc, binary)


@lru_cache(maxsize=1)
def reducer():
    module = importlib.import_module('geometry-simplify')
    if not os.getenv('MESHOPTIMIZER'):
        raise ValueError('Set MESHOPTIMIZER to the meshoptimizer library used by geometry-catalog.py')
    return module, module.load_simplifier(Path(os.environ['MESHOPTIMIZER']))


def normalize(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-10)


def branches(wood, target):
    """Thin the hidden sides of branch tubes. Hold the trunk foot in place."""
    points, faces = wood['POSITION'], wood['indices']
    if target >= len(faces):
        return
    module, simplify = reducer()
    surface = dict(positions=points.ravel().tolist(), indices=faces.ravel().tolist(), material='bark',
                   normals=wood['NORMAL'].ravel().tolist(), uv=wood['TEXCOORD_0'].ravel().tolist())
    settings = SimpleNamespace(permissive=True, normal_weight=.003, uv_weight=.004, error1=.009, error2=.009)
    foot = points[:, 1] < points[:, 1].min()+.008*np.ptp(points[:, 1])
    # Reserve round rings on the bole for bark lighting and later distance reductions.
    foot[:min(len(points)//3, int(target*.23))] = True
    cuts = module.make_levels(surface, simplify, settings, pinned=foot, target_triangles=target)
    if cuts:
        wood['indices'] = np.array(cuts[0]).reshape(-1, 3)


def understory(wood, limit):
    """Keep the original curved canes and seat each lateral twig in its leaves."""
    uv = wood['TEXCOORD_0']
    starts = np.where((uv == 0).all(axis=1))[0]
    sizes = np.diff(np.append(starts, len(uv)))
    if not set(sizes) == {15, 42}:
        raise ValueError('Expected six cane rings or three twig rings')
    full = limit > 1500
    strips = []
    for start, n in zip(starts, sizes):
        if n == 15:
            # A four-sided, two-section shoot now narrows to a single tip.
            if full:
                strips.extend(start+np.array([[a, a+1, 6+a], [a, 6+a, 5+a], [5+a, 6+a, 12]])
                              for a in range(4))
            else:
                strips.append(start+np.array([[0, 1, 12], [1, 3, 12], [3, 4, 12]]))
            continue
        # Omit every other cross section in the densest thickets.
        rings = [0, 1, 3, 4, 5] if not full and len(starts)>90 else range(6)
        for r, s in zip(rings, rings[1:]):
            strips.extend(start+a+np.array([[7*r, 7*r+1, 7*s+1], [7*r, 7*s+1, 7*s]]) for a in range(6))
    wood['indices'] = np.vstack(strips)


def outline(points, phase, shrub, pine):
    """Bend neighbouring wood and leaf bases together, letting the lowest boughs droop."""
    height = points[:, 1].max()
    radius = np.ptp(points[:, (0, 2)], axis=0).max()*.5
    x, y, z = (points / (radius, height, radius)).T
    r = np.hypot(x, z)
    a = np.arctan2(z, x)
    w = np.minimum(1, y*(3.3 if shrub else 2.2))
    lean = (.15 if shrub else .104)*y*y
    wind = np.sin(phase+2.7*y)
    # Offsets are continuous at the trunk and vanish at the root collar.
    lobe = .13*np.sin(3*a+phase+2*y)+.087*np.cos(5*a-phase-4*y)
    pocket = np.maximum(0, np.cos(a*4+phase+3*y))**3
    scale = 1+w*(lobe-.14*pocket)
    points[:, 0] = radius*(x*scale+lean*np.cos(phase)+.055*y*wind)
    points[:, 2] = radius*(z*scale+lean*np.sin(phase)-.032*y*wind)
    drape = .075 if pine else .042
    points[:, 1] += height*w*r*(.053*np.sin(a+phase+3*y)-drape*r*pocket)


def dispersed(points, n, weight):
    """Farthest-first selection over shoot tips keeps sparse sprays and leaves natural gaps."""
    if n >= len(points):
        return np.arange(len(points))
    distance = np.full(len(points), np.inf)
    chosen = []
    j = points[:, 1].argmax()
    for _ in range(n):
        chosen.append(j)
        delta = points-points[j]
        np.minimum(distance, np.einsum('ij,ij->i', delta, delta), out=distance)
        distance[j] = -1
        j = (distance*weight).argmax()
    return np.sort(chosen)


def fans(leaves):
    """Split older blade margins along the traveller's palm's parallel veins."""
    blades = leaves['POSITION'].reshape(-1, 14, 3, 3)
    colors = leaves['COLOR_0'].reshape(blades.shape)
    for j, blade in enumerate(blades):
        age = .5+.5*np.cos(j*2.7)
        edge = blade-blade[:, 1:2]
        for side in (0, 2):
            rip = 3+(5*j+side*2)%9
            blade[rip, side] -= edge[rip, side]*(.38+.52*age)
            blade[rip-1, side, 1] -= .16
            colors[j, rip-1:rip+1, side] *= [1, .63, .37]
        blade[:, :, 2] += np.sin(.69*np.arange(14)+j)[:, None]*(.07+age*.13)
        colors[j] *= [1.05, .86-.22*age, .69]


def sprays(name, leaves, allowance, phase):
    """Retain the UV islands and orientation of the source strips, including reversed palm fronds."""
    p = leaves['POSITION']
    faces = leaves['indices']
    if name == 'tree_travellers_tree':
        fans(leaves)
        return
    step = 2*len(p)//(len(p)-len(faces))
    if step not in (6, 8):
        raise ValueError(f'Unexpected strip width for {name}')
    cards = p.reshape(-1, step, 3)
    starts = np.arange(len(cards))*step
    source = faces.reshape(len(cards), step-2, 3)
    if not np.all(source//step == np.arange(len(cards))[:, None, None]):
        raise ValueError(f'Canopy strips share vertices on {name}')
    ordered = name in CONIFERS or name in ('tree_pedunculate_oak', 'tree_norway_maple')
    # Preserve the two-strip cards required by the dedicated conifer reducer.
    # A palm leaflet tapers at both ends, so never discard its widest joint.
    target = min(len(cards), allowance//4 if ordered or step == 8 else int(allowance/2.57))
    if target < 8:
        raise ValueError(f'Woody mesh leaves too little room for {name}')
    base = cards[:, :2].mean(axis=1)
    tip = cards[:, -2:].mean(axis=1)
    centre = (tip+base)*.5
    h = centre[:, 1]/p[:, 1].max()
    theta = np.arctan2(centre[:, 2], centre[:, 0])
    age = .5+.5*np.cos(theta*3+phase+h*5)
    span = np.linalg.norm(tip-base, axis=1)
    chosen = dispersed(.8*tip+.2*base, target, (.78+.43*age)*np.maximum(.05, span)**.6)
    # Longer primary sprays and shorter lateral growth avoid a spherical clipped outline.
    t = np.linspace(0, 1, step//2)
    behind = .5+.5*np.sin(theta*5-phase+2*h)
    length = .84+.19*age+.055*np.cos(starts*.73)
    width = min(1.37, (len(cards)/target)**.39)
    if step == 8:
        width = min(2.65, (len(cards)/target)**.65)
    rows = cards.reshape(len(cards), -1, 2, 3)
    mid = rows.mean(axis=2)
    edge = rows-mid[:, :, None]
    mid = base[:, None]+(mid-base[:, None])*length[:, None, None]
    mid[:, :, 1] -= span[:, None]*t**2*(.035+.128*behind[:, None])
    rows[:] = mid[:, :, None]+edge*(width*(.94+.14*age))[:, None, None, None]
    if ordered:
        leaves['indices'] = source[chosen].reshape(-1, 3)
        return
    # Straight leaflets can lose an interior crease. Curled ones keep a joint.
    bend = np.linalg.norm(mid[:, 1]-(mid[:, 0]*(1-t[1])+mid[:, -1]*t[1]), axis=1)
    joints = min((allowance-2*target)//2, target*(step//2-2))
    order = chosen[np.argsort(-bend[chosen], kind='stable')]
    count = np.ones(len(cards), dtype=int)
    for start in range(0, joints, target):
        count[order[:joints-start]] += 1
    out = []
    for i in chosen:
        if count[i] == step//2-1:
            out.extend(source[i])
            continue
        indices = [0, step-2] if count[i] == 1 else [0, 2, step-2]
        flip = source[i, 0, 0] != starts[i]
        for j, k in zip(indices, indices[1:]):
            pair = np.array([[j, k, k+1], [j, k+1, j+1]])+starts[i]
            out.extend(pair[:, ::-1] if flip else pair)
    leaves['indices'] = np.array(out)


def tone(leaves, phase, pine):
    """Cool shaded shoots and vary the age of sunlit tips in linear colour."""
    points = leaves['POSITION']
    x, y, z = points.T
    h = y/y.max()
    a = np.arctan2(z, x)
    old = .5+.5*np.cos(4*a+phase-4*h)
    exposure = .66+.31*h+.13*np.cos(2*a+phase+3*h)
    c = leaves['COLOR_0']
    c *= exposure[:, None]*np.stack((.93+.18*old, .93+.05*old, 1.14-.21*old), axis=1)
    # Soften highly saturated blossom and lime green paint without tinting pale petals.
    grey = c.mean(axis=1, keepdims=True)
    c[:] = np.clip(.83*c+.17*grey, .01, 1.)
    norm = leaves['NORMAL']
    outward = normalize(points-[0, .56*y.max(), 0])
    norm[:] = normalize(.82*norm+.14*outward+[0, .09 if pine else .16, 0])


def shape(name, doc, binary):
    """Operate only on the two tightly packed, static surfaces from the source packs."""
    spec = GROVE[name]
    parts = doc['meshes'][0]['primitives']
    streams = []
    attrs = [dict(p['attributes'], indices=p['indices']) for p in parts]
    for part in attrs:
        stream = {}
        for key, index in part.items():
            field = doc['accessors'][index]
            view = doc['bufferViews'][field['bufferView']]
            dtype = {5123: '<u2', 5125: '<u4', 5126: '<f4'}[field['componentType']]
            if 'byteStride' in view or field.get('byteOffset', 0):
                raise ValueError('Expected tightly packed attributes')
            a = np.frombuffer(binary, dtype=dtype, count=view['byteLength']//np.dtype(dtype).itemsize,
                              offset=view.get('byteOffset', 0))
            stream[key] = a.reshape(-1, 2 if key == 'TEXCOORD_0' else 3).copy()
        streams.append(stream)
    wood, leaves = streams
    points = np.vstack([s['POSITION'] for s in streams])
    size = np.ptp(points, axis=0)
    centre = (points.min(axis=0)+points.max(axis=0))*.5
    phase = (zlib.crc32(name.encode()) % 8192)*np.pi/4096
    shrub = spec['family'] == 'shrubs'
    pine = any(k in name for k in ('pine', 'larch', 'cypress', 'juniper', 'hemlock', 'spruce', 'fir'))
    outline(points, phase, shrub, pine)
    wood['POSITION'][:], leaves['POSITION'][:] = np.split(points, [len(wood['POSITION'])])
    limit = min(int(spec['planning']), int(spec['intake']))
    if name == 'tree_travellers_tree':
        doc['materials'][0]['pbrMetallicRoughness']['baseColorFactor'] = [.44, .36, .29, 1.]
    if name in ('tree_betel_nut_palm', 'tree_joshua_tree'):
        # Narrow fronds on the small palms otherwise disappear between adjacent pixels.
        limit = int(limit*.79)
    if shrub:
        understory(wood, limit)
    else:
        branches(wood, int(limit*(.34 if name in CONIFERS else .41)))
    sprays(name, leaves, limit-len(wood['indices']), phase)
    tone(leaves, phase, pine)
    # Preserve the authored extents, seating and root pivot. The game uses them to fit a cell.
    used = np.vstack([s['POSITION'][np.unique(s['indices'])] for s in streams])
    mid = (used.max(axis=0)+used.min(axis=0))*.5
    mid[[0, 2]] = centre[[0, 2]] = 0
    factor = size / np.ptp(used, axis=0)
    out = bytearray()
    for attr, stream in zip(attrs, streams, strict=True):
        stream['POSITION'][:] = (stream['POSITION']-mid)*factor+centre
        stream['NORMAL'][:] = normalize(stream['NORMAL']/factor)
        ids, inverse = np.unique(stream['indices'], return_inverse=True)
        for key, index in attr.items():
            field = doc['accessors'][index]
            view = doc['bufferViews'][field['bufferView']]
            if key == 'indices':
                values = inverse.astype({5123:'<u2', 5125:'<u4'}[field['componentType']]).reshape(-1, 1)
            else:
                values = stream[key][ids]
            out += b'\0'*(-len(out)%4)
            view.update(byteOffset=len(out), byteLength=values.nbytes)
            field.update(count=len(values), min=values.min(axis=0).tolist(), max=values.max(axis=0).tolist())
            out.extend(values.tobytes())
    doc['buffers'][0]['byteLength'] = len(out)
    return bytes(out)
