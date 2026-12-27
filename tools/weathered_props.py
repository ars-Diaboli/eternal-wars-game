"""Fit and weather existing map props in their original coordinates. See the production guide."""
import argparse
from functools import lru_cache
import hashlib
import importlib
import os
from pathlib import Path
from types import SimpleNamespace
import zlib

import numpy as np

from habitats import ambient
from obstacle_fit import CARVINGS, WEATHERED_PROPS as FIT
from scenery_parts import glb
from tidal_relics import build as carve


DTYPES = {5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}
WIDTH = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4}


def read(doc, blob, index):
    field = doc['accessors'][index]
    view = doc['bufferViews'][field['bufferView']]
    dtype = np.dtype(DTYPES[field['componentType']])
    width = WIDTH[field['type']]
    start = view.get('byteOffset', 0)+field.get('byteOffset', 0)
    if view.get('byteStride', width*dtype.itemsize) != width*dtype.itemsize or 'sparse' in field:
        raise ValueError('Expected tightly packed attributes')
    return np.frombuffer(blob, dtype, field['count']*width, start).reshape(-1, width).copy()


def serialize(doc, streams):
    """Drop orphan hull buffers and write only the vertices used by each material."""
    doc['bufferViews'], doc['accessors'] = [], []
    binary = bytearray()

    def write(array, target):
        binary.extend(bytes(-len(binary)%4))
        index = len(doc['bufferViews'])
        doc['bufferViews'].append(dict(buffer=0, byteLength=array.nbytes, byteOffset=len(binary), target=target))
        binary.extend(array.tobytes())
        kind = next(k for k, dtype in DTYPES.items() if array.dtype == np.dtype(dtype))
        field = dict(bufferView=index, componentType=kind, count=len(array),
                     type=next(k for k, n in WIDTH.items() if n == array.shape[1]),
                     min=array.min(axis=0).tolist(), max=array.max(axis=0).tolist())
        if kind == 5121:
            field['normalized'] = True
        doc['accessors'].append(field)
        return index

    for p, (attributes, faces) in zip(doc['meshes'][0]['primitives'], streams, strict=True):
        used, order = np.unique(faces.ravel(), return_inverse=True)
        p['attributes'] = {k: write(a[used], 34962) for k, a in attributes.items()}
        p['indices'] = write(order.astype('<u2' if len(used) < 65535 else '<u4').reshape(-1, 1), 34963)
    doc['buffers'] = [{'byteLength': len(binary)}]
    return glb['write_glb'](doc, binary)


@lru_cache(maxsize=1)
def reducer():
    builder = importlib.import_module('geometry-simplify')
    return builder, builder.load_simplifier(Path(os.environ['MESHOPTIMIZER']))


def reduce_mesh(a, faces, target):
    if len(faces) <= target:
        return faces
    builder, simplify = reducer()
    surface = dict(positions=a['POSITION'].ravel().tolist(), indices=faces.ravel().tolist(),
                   normals=a['NORMAL'].ravel().tolist(), uv=a['TEXCOORD_0'].ravel().tolist(),
                   material='prop')
    # Prioritise long edges, then relax the tolerance for small disconnected pieces.
    for err in (.012, .04, .13):
        args = SimpleNamespace(permissive=True, normal_weight=.006, uv_weight=.011, error1=err, error2=err)
        levels = builder.make_levels(surface, simplify, args, target_triangles=target)
        if levels and len(levels[0])//3 <= target+2:
            return np.array(levels[0], dtype=np.int32).reshape(-1, 3)
    raise ValueError(f'Cannot reduce {len(faces)} to {target}')


def sculpt(points, name, family):
    """Distort in object space so coincident seams, the base and connected fittings stay together."""
    size = np.ptp(points, axis=0)
    q = (points-points.min(axis=0))/size
    x, h, z = q.T
    phase = zlib.crc32(name.encode())%503 * (2*np.pi/503)
    u = np.sin(7*x + 5*z + phase)
    v = np.cos(4*x - 7*z + 3*h)
    vein = np.sin(15*x+17*z+9*h+phase)*np.cos(21*z-6*h)
    dx = h*(u*.004+.017*v)
    dz = h*(.007*v-.011*u)
    dy = h*(.016*u+.009*v)
    if family in ('rock', 'butte'):
        # Displace along oblique bedding. Stagger faces either side of the main joint.
        joint = np.tanh(14*(x-.54+.26*(z-.5)+.19*(h-.55)))
        shelf = np.sin(22*(h+.13*x-.037*z)+phase)
        erosion = .077*shelf+.068*u+.054*vein
        if family == 'butte':
            erosion *= .66
        dx = (x-.5)*erosion+.041*h*v+.019*joint
        dz = (z-.5)*erosion+.046*h*u
        dy = h*(.068*joint+.038*u+.044*vein)+.022*shelf
    elif family == 'beast':
        # Sink one side of the rib cage and let the spine settle in an unequal arc.
        dy = (.068*u+.027*v+.022*vein)*(.54+h)
        dx += .038*(z-.5)*u
        dz += .038*(x-.5)*v
    elif family == 'shore' or name in ('obstacle_broken_jetty', 'obstacle_grounded_skiff'):
        dx += .059*v*h+.024*vein*h
        dy += (.048*vein+.055*v)*h
        dz += .028*u*h
    elif family == 'house':
        # Let the ridge sag slightly between gables. Keep the sill on the ground.
        along = x if size[0] > size[2] else z
        dy = -.052*np.maximum(0, h-.3)*np.sin(np.pi*along)**2+.008*h*v
        dx *= .58
        dz *= .58
    elif name in ('rural_straw_rick', 'rural_hay_hurdle', 'rural_kiln_ruin', 'rural_skep_shelter'):
        dy += (.037*vein+.048*v)*h
        dx += .024*h*v
    elif family == 'relic':
        dy += .026*h*vein
    return points+np.column_stack((dx, dy, dz))*size


def weather(a, faces, family, name, lo, size):
    p = a['POSITION']
    scale = size.max()
    x, h, z = ((p-lo)/size).T
    # Bake only local occlusion, never a sun direction or the shadow of a neighbour.
    points = (p-lo)*(3.1/scale)
    sky = ambient(points, *points[faces].transpose(1, 0, 2))
    nx, ny, nz = a['NORMAL'].T
    rain = np.clip(ny, 0, 1)
    side = 1-abs(ny)
    grain = np.sin(79*x+33*z+6*h)*np.sin(53*z-11*x+17*h)
    streak = np.sin(36*x+29*z+2*h)*np.cos(21*z-11*x+3*h)
    patch = .52*np.sin(12*x-13*z+6*h)+.38*np.cos(23*z+6*x)+.33*grain
    ambient_dirt = (.51+.49*sky)*(.91+.09*np.minimum(h*5, 1))
    fade = np.clip(1-3.1*h+.25*patch, 0, 1)
    shade = np.ones_like(p)

    def stain(amount, rgb):
        shade[:] *= 1+np.clip(amount, 0, 1)[:, None]*(np.array(rgb)-1)

    if family == 'shore' or name in ('obstacle_broken_jetty', 'obstacle_grounded_skiff',
                                     'obstacle_stranded_wheel', 'obstacle_willow_creels', 'rural_net_boat'):
        water = np.clip((.31+.051*patch-h)*17, 0, 1)
        stain(water, (.47, .64, .65))
        stain(np.exp(-((h-.314-.045*patch)*22)**2), (1.38, 1.42, 1.36))
        stain(.51+.28*patch+.21*rain, (.96, 1.1, 1.24))
        stain(.6*water+.32*patch, (.81, .94, .71))
    elif family in ('rock', 'butte'):
        bed = h+.119*x-.073*z+.013*grain
        layers = np.sin(45*bed)+.45*np.cos(93*bed)
        stain(.44+.37*layers, (.72, .72, .76))
        stain(.21+.41*patch+.39*rain, (1.15, 1.08, .94))
        stain(fade+.15*side, (.64, .61, .56))
        stain(np.clip(.4*patch+.34, 0, 1)*side, (1.16, .83, .66))
        if family == 'butte':
            stain(.75+.16*grain, (.84, .87, .92))
    elif family == 'beast':
        stain(.37+.14*grain+.31*side, (.86, .81, .72))
        stain(np.clip(.94-1.42*h+.42*patch, 0, 1), (.58, .49, .39))
        stain(.25+.56*rain, (1.1, 1.09, 1.07))
        stain(.86*fade+np.maximum(0, streak)*.22, (.74, .77, .71))
    elif family == 'house':
        roof = np.minimum(1, h*1.72)*rain
        stain(.23+.35*roof+.15*grain, (.91, .91, .95))
        stain(.57*roof+.39*patch+.17*streak, (.72, .86, .61))
        stain(.31*streak+.14*grain+.17*side, (.72, .65, .58))
        stain(fade+.24*patch, (.59, .63, .54))
        if name in ('building_burned_byre', 'building_fire_damaged_inn'):
            stain(.22+.63*h+.36*patch, (.62, .56, .52))
        elif name in ('building_turf_longhouse', 'building_hearth_cottage', 'building_charcoal_hut'):
            stain(.29+roof*.48, (.84, .76, .83))
    else:
        stain(.71+.17*patch, (.86, .91, 1.02))
        stain(.19+.36*side+.24*grain, (.84, .81, .74))
        stain(fade+.26*patch, (.59, .64, .57))
        if name in ('rural_hay_hurdle', 'rural_straw_rick', 'rural_skep_shelter'):
            stain(.47+.3*streak+.19*grain, (.76, .75, .73))
        if name == 'rural_kiln_ruin':
            r = np.hypot(x-.5, z-.5)
            stain(.18+.64*h+.23*patch+.22*(r < .28), (.57, .51, .5))
        if name == 'rural_warp_loom':
            stain(.83+.12*grain, (.89, .8, .68))
    c = a.setdefault('COLOR_0', np.ones_like(p))
    maximum = 255 if c.dtype == np.uint8 else 1
    rgb = c[:, :3].astype(float)/maximum
    # Protect the dark timber. Desaturate vivid dyed cloth and straw.
    dilution = .24 if family in ('rural', 'house', 'relic') else .09
    rgb += dilution*(rgb.mean(axis=1, keepdims=True)-rgb)
    rgb *= shade*ambient_dirt[:, None]*(1.105+.078*grain+.057*streak)[:, None]
    c[:, :3] = np.clip(rgb, 0, 1)*maximum


def tapestry(a, faces):
    """Keep the original 48 by 28 dyed pattern on an 8-fold warp with stepped weft bands."""
    uv = a['TEXCOORD_0']
    grid = np.arange(432, 5808).reshape(48, 28, 4)
    if not np.allclose(uv[grid[0, 0, 0]], [.52, .02]) or not np.allclose(uv[grid[-1, -1, 2]], [.98, .48]):
        raise ValueError('Check the loom warp layout')
    cloth = (faces >= grid.min()) & (faces <= grid.max())
    if np.any(cloth.any(axis=1) != cloth.all(axis=1)):
        raise ValueError('Expected the cloth to be separate from the wood')
    field = a['COLOR_0'][grid].mean(axis=2)
    # Join adjacent threads of the same dye without losing the four red diamonds.
    # Every row follows the same folds, including rows with different colour boundaries.
    dye = np.where(field[:, :, 2] > field[:, :, 0], 0,
                   np.where(field[:, :, 0] > 2*field[:, :, 1], 1, 2))
    out = []
    for y in range(28):
        for start in range(0, 48, 6):
            left = a['POSITION'][grid[start, y, [0, 1]]]
            right = a['POSITION'][grid[start+5, y, [3, 2]]]
            x = start
            while x < start+6:
                end = x+1
                while end < start+6 and dye[end, y] == dye[x, y]:
                    end += 1
                i, j = grid[x, y, :2]
                k, l = grid[end-1, y, 2:]
                a['POSITION'][[i, j]] = left+(right-left)*((x-start)/6)
                a['POSITION'][[l, k]] = left+(right-left)*((end-start)/6)
                a['COLOR_0'][[i, j, k, l]] = field[x:end, y].mean(axis=0)
                out.extend([(i, j, k), (i, k, l)])
                x = end
    return faces[~cloth.any(axis=1)], np.asarray(out)


def ore_bed(a, faces):
    """Seat mineral inclusions in the crowns of the twelve host rocks. Drop the stalks."""
    # The source contains a soil base and chips, then a different triangle count for
    # each boulder followed by four identical 16-face stems and 32-face inclusions.
    hosts = [242, 212, 238, 240, 220, 220, 234, 242, 250, 224, 256, 210]
    if len(faces) != 7200 or faces.max()+1 != len(a['POSITION']):
        raise ValueError('Check the iron bed layout')
    points = a['POSITION']
    rock = [faces[:1748], faces[6840:]]
    nuggets = []
    start = 1748
    for i, count in enumerate(hosts):
        body = faces[start:start+count]
        start += count
        rock.append(body)
        p = points[body.ravel()]
        crown = p[p[:, 1] > np.percentile(p[:, 1], 85)].mean(axis=0)
        for j in (0, 2):
            part = faces[start+j*48+16:start+(j+1)*48]
            ids = np.unique(part)
            local = points[ids]-points[ids].mean(axis=0)
            yaw = i*2.39+j
            offset = np.array([.073*np.cos(yaw), -.012, .073*np.sin(yaw)])
            points[ids] = crown + offset + local*[1.21, .86+.24*np.cos(i+j), 1.16]
            nuggets.append(part)
        start += 192
    return np.vstack(rock), np.vstack(nuggets)


def finish(model, blob, *, alternate=False):
    """Process a source once. Keep masked silk fixed and its position tied to the carapace."""
    spec = FIT[model]
    doc, data = glb['read_glb'](blob)
    if 'weatheredFrom' in doc['asset'].get('extras', {}):
        raise ValueError('Expected the undecorated model')
    streams = []
    for part in doc['meshes'][0]['primitives']:
        attrs = {key: read(doc, data, n) for key, n in part['attributes'].items()}
        streams.append((attrs, read(doc, data, part['indices']).reshape(-1, 3)))
    cap = min(int(spec[k]) for k in ('intake', 'planning'))
    if model == 'scenery_rock_small_rock':
        cap = 1050
    a, f = streams[0]
    original = np.vstack([attrs['POSITION'] for attrs, _ in streams])
    lo = original.min(axis=0)
    size = np.ptp(original, axis=0)
    reserve = sum(len(t) for _, t in streams[1:])
    detail = None
    if model == 'rural_warp_loom':
        f, detail = tapestry(a, f)
        cap = 2960
    elif model == 'scenery_river_sedge':
        # Retain whole four-triangle blades across every tuft, with room for the stones.
        colours = a['COLOR_0'][f].mean(axis=1)
        green = colours[:, 1] > colours[:, 0]
        detail = f[green].reshape(-1, 4, 3)[::3].reshape(-1, 3)
        f = f[~green]
    elif model == 'scenery_hummock':
        f, detail = ore_bed(a, f)
    if detail is not None:
        reserve += len(detail)
    chassis = doc['asset'].get('generator') == 'Eternal Wars rural equipment'
    if len(f)+reserve > cap and not (chassis and alternate):
        f = reduce_mesh(a, f, cap-reserve-6)
    if detail is not None:
        f = np.vstack([f, detail])
    streams[0] = a, f
    points = np.vstack([a['POSITION'] for a, _ in streams])
    if chassis:
        # Cargo can be swapped independently. Only the position on the running gear
        # determines road spray and bleaching, even under a taller or wider load.
        x, y, z = a['POSITION'].T
        dust = np.exp(-3.2*y)
        bleached = .5+.29*np.sin(x*11+z*13)+.18*np.cos(y*31+x*7)
        c = a['COLOR_0']
        c += .23*(c.mean(axis=1, keepdims=True)-c)
        c[:] = np.clip(c*(.91+.18*bleached-.29*dust)[:, None]*[.91, .94, 1.04], 0, 1)
    else:
        shaped = sculpt(points, model, spec['family'])
        pieces = np.split(shaped, np.cumsum([len(a['POSITION']) for a, _ in streams[:-1]]))
        used = np.vstack([p[f.ravel()] for p, (_, f) in zip(pieces, streams, strict=True)])
        bottom = used.min(axis=0)
        factor = size/np.ptp(used, axis=0)
        for p, (a, _) in zip(pieces, streams, strict=True):
            a['POSITION'][:] = (p-bottom)*factor+lo
        weather(*streams[0], spec['family'], model, lo, size)
    doc['asset'].setdefault('extras', {})['weatheredFrom'] = hashlib.sha256(blob).hexdigest()
    return serialize(doc, streams)


def stage(source, out, families):
    out.mkdir(exist_ok=True, parents=True)
    for name, spec in FIT.items():
        if families and spec['family'] not in families:
            continue
        path = source/(name+'.glb')
        blob = path.read_bytes()
        if hashlib.sha256(blob).hexdigest() != spec['sha256']:
            raise ValueError('Check original geometry for '+name)
        if name in CARVINGS:
            count = carve(out, spec)
        else:
            result = finish(name, blob)
            (out/path.name).write_bytes(result)
            doc, _ = glb['read_glb'](result)
            count = sum(doc['accessors'][p['indices']]['count']//3 for p in doc['meshes'][0]['primitives'])
        if count > int(spec['intake']):
            raise ValueError(f'{name} has {count} triangles')
        print(name, count)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('source', type=Path)
    parser.add_argument('out', type=Path)
    parser.add_argument('--family', action='append', choices=sorted({r['family'] for r in FIT.values()}))
    args = parser.parse_args()
    stage(args.source, args.out, args.family)
