"""Store one painted skin and its preview actions in a self-contained glTF 2.0 binary."""
import json
from pathlib import Path
from struct import pack, unpack_from
import subprocess
from tempfile import TemporaryDirectory
from types import SimpleNamespace

import numpy as np


class Buffer:
    def __init__(self):
        self.binary = bytearray()
        self.views = []
        self.accessors = []

    def store(self, values, dtype='<f4', bounds=False):
        data = np.asarray(values, dtype=dtype)
        if not np.isfinite(data).all():
            raise ValueError('Non-finite geometry or animation')
        self.views.append(dict(buffer=0, byteOffset=len(self.binary), byteLength=data.nbytes))
        self.binary.extend(data.tobytes())
        self.binary.extend(bytes(-len(self.binary) % 4))
        width = data.shape[1] if data.ndim > 1 else 1
        entry = dict(bufferView=len(self.views)-1, count=len(data),
                     type={1: 'SCALAR', 2: 'VEC2', 3: 'VEC3', 4: 'VEC4', 16: 'MAT4'}[width],
                     componentType={'<f4': 5126, '<u4': 5125, '<u2': 5123, 'u1': 5121}[dtype])
        if bounds:
            entry.update(min=np.atleast_1d(data.min(axis=0)).tolist(),
                         max=np.atleast_1d(data.max(axis=0)).tolist())
        self.accessors.append(entry)
        return len(self.accessors)-1

    def finish(self, scene):
        scene.update(buffers=[dict(byteLength=len(self.binary))], bufferViews=self.views, accessors=self.accessors)
        header = json.dumps(scene, separators=(',', ':'), allow_nan=False).encode()
        header += b' ' * (-len(header) % 4)
        total = 28 + len(header) + len(self.binary)
        return (pack('<4sIII4s', b'glTF', 2, total, len(header), b'JSON') + header
                + pack('<I4s', len(self.binary), b'BIN\0') + self.binary)


def fit_skeleton(data):
    """Retarget an unfitted workshop export before making its guard mesh."""
    from fauna_rig import FRAMES, Fauna
    from human_rig import BUILDS, Skeleton
    from skin import Skin

    end = 20 + unpack_from('<I', data, 12)[0]
    scene = json.loads(data[20:end])
    nodes = scene['nodes']
    name = nodes[0]['name']
    if (name in BUILDS) == (name in FRAMES):
        raise ValueError(f'{name} needs exactly one reference skeleton')
    skin, = scene['skins']
    if 'extras' in skin:
        raise ValueError(f'{name} already fitted')
    buf = Buffer()
    buf.views = scene['bufferViews']
    buf.accessors = scene['accessors']
    buf.binary = bytearray(data[end+8:])

    def values(i):
        acc = buf.accessors[i]
        view = buf.views[acc['bufferView']]
        dtype = np.dtype({5121: 'u1', 5123: '<u2', 5125: '<u4', 5126: '<f4'}[acc['componentType']])
        return np.frombuffer(buf.binary, dtype, view['byteLength']//dtype.itemsize,
                             view['byteOffset']).reshape(acc['count'], -1)

    primitive, = scene['meshes'][0]['primitives']
    attrs = primitive['attributes']
    scale = nodes[1]['translation'][1]/.39
    parent = {child: i for i, node in enumerate(nodes) for child in node.get('children', [])}
    joints = []
    for i, node in enumerate(nodes[1:], 1):
        p = parent.get(i)
        pivot = np.array(node['translation'])/scale
        if p is not None:
            pivot += joints[p-1][2]
        joints.append((node['name'], nodes[p]['name'] if p is not None else None, pivot))
    if name in FRAMES:
        rig = Fauna(name, joints)
        reference = {'reference': FRAMES[name].reference}
    else:
        rig = Skeleton(name, joints)
        reference = {'reference': 'Rigify human', 'stature': rig.h*scale}
    points = values(attrs['POSITION'])
    xyz, rest = rig.apply(points.astype(float)/scale, values(attrs['JOINTS_0']), values(attrs['WEIGHTS_0']))
    if not np.isfinite(xyz).all() or not np.isfinite(rest).all():
        raise ValueError(f'{name}: non-finite bind position')
    points[:] = xyz*scale
    buf.accessors[attrs['POSITION']].update(min=points.min(0).tolist(), max=points.max(0).tolist())
    mesh = Skin(name,scale,True)
    mesh.xyz = points.astype(float)
    mesh.tris = values(primitive['indices']).reshape(-1,3)
    mesh.angle_normals = True
    values(attrs['NORMAL'])[:] = mesh.normals()
    values(skin['inverseBindMatrices'])[:,12:15] = -rest*scale
    for i, node in enumerate(nodes[2:], 2):
        local = (rest[i-1]-rest[parent[i]-1])*scale
        # Keep translation animation deltas relative to the new rest pose.
        for clip in scene['animations']:
            for channel in clip['channels']:
                target = channel['target']
                if target['node']==i and target['path']=='translation':
                    output = clip['samplers'][channel['sampler']]['output']
                    values(output)[:] += local-node['translation']
        node['translation'] = local.tolist()
    skin['extras'] = reference
    return buf.finish(scene)


def guard(source):
    """Reduce a detailed GLB from this exporter, keeping its entire animated rig."""
    with TemporaryDirectory() as directory:
        draft = Path(directory) / 'guard.glb'
        draft.write_bytes(reduce_skin(source, 'draft')[0])
        return reduce_skin(draft, 'map')


def reduce_skin(source, tier):
    """Reduce a fitted source once, before sampling motion. Never trim a shipped skin again."""
    data = source.read_bytes()
    end = 20 + unpack_from('<I', data, 12)[0]
    scene = json.loads(data[20:end])
    binary = memoryview(data)[end+8:]
    primitive, = scene['meshes'][0]['primitives']
    attrs = primitive['attributes']

    def values(i):
        accessor = scene['accessors'][i]
        view = scene['bufferViews'][accessor['bufferView']]
        dtype = {5121: 'u1', 5126: '<f4'}[accessor['componentType']]
        raw = binary[view['byteOffset']:][:view['byteLength']]
        return np.frombuffer(raw, dtype).reshape(accessor['count'], -1)

    # Keep indices into the original attribute streams. A straight shaft can
    # end in a collinear triangle after reduction, so drop it before packing.
    command = ['node', Path(__file__).with_name('guard_mesh.mjs'), source, tier]
    faces = np.frombuffer(subprocess.check_output(command), '<u4').reshape(-1, 3)
    a, b, c = values(attrs['POSITION'])[faces].astype(float).transpose(1, 0, 2)
    faces = faces[np.any(np.cross(b-a, c-a), axis=1)]
    original = scene['accessors'][primitive['indices']]['count'] // 3
    limit = 10000 if tier == 'draft' else original * 7 // 10
    if not 0 < len(faces) <= limit:
        raise ValueError(f'{source}: {tier} has {len(faces)} triangles, limit {limit}')
    fields = values(attrs['TEXCOORD_0'])[faces, 0]
    if not np.all(fields == fields[:, :1]) or not np.any(abs(fields) % 32 == 3):
        raise ValueError(f'{source}: mixed materials or missing heraldry')
    keep, compact = np.unique(faces.ravel(), return_inverse=True)
    if tier != 'draft':
        points = values(attrs['POSITION'])
        if any(not np.array_equal(op(points, axis=0), op(points[keep], axis=0))
               for op in (np.min, np.max)):
            raise ValueError(f'{source}: reduction changed the fitted bounds')
        finishes = values(attrs['TEXCOORD_0'])[:, 0]
        if not np.array_equal(np.unique(finishes), np.unique(finishes[keep])):
            raise ValueError(f'{source}: reduction lost a surface finish')
    joints, weights = values(attrs['JOINTS_0']), values(attrs['WEIGHTS_0'])
    if not np.array_equal(np.unique(joints[weights > 0]), np.unique(joints[keep][weights[keep] > 0])):
        raise ValueError(f'{source}: reduction lost an animated joint')

    # Give the guards' subpixel bowstrings a readable width. Expand each
    # ring about its own centre without moving the nock or either bow tip.
    positions = values(attrs['POSITION'])[keep]
    if tier == 'map' and scene['nodes'][0]['name'] in ('medusa', 'putrid-medusa'):
        names = [scene['nodes'][j]['name'] for j in scene['skins'][0]['joints']]
        string = np.isin(joints[keep, 0], [names.index('Bow_C'), names.index('Nock_C')])
        string &= np.abs(finishes[keep]) % 32 == 0
        rings = positions[:, 1] / (scene['nodes'][1]['translation'][1] / .39)
        for ring in (rings < .5, (rings >= .5) & (rings <= .9), rings > .9):
            part = string & ring
            positions[part] += positions[part] - positions[part].mean(axis=0)

    # Preserve accessor order, bind matrices, sampler inputs and outputs.
    buf = Buffer()
    for i, acc in enumerate(scene['accessors']):
        if i == primitive['indices']:
            buf.store(compact, '<u2' if len(keep) < 65536 else '<u4')
        elif i == attrs['POSITION']:
            buf.store(positions, bounds=True)
        elif i in attrs.values():
            buf.store(values(i)[keep], 'u1' if i == attrs['JOINTS_0'] else '<f4', bounds='min' in acc)
        else:
            samples = values(i)
            buf.store(samples.ravel() if acc['type'] == 'SCALAR' else samples, bounds='min' in acc)
    return buf.finish(scene), len(faces)


def fitted_pivots(data):
    """The same global rest positions as Skeleton3D.GetBoneGlobalRest, in metres."""
    scene = json.loads(data[20:20 + unpack_from('<I', data, 12)[0]])
    skin, = scene['skins']
    if not skin.get('extras', {}).get('reference'):
        raise ValueError('Sample movement only after fitting the skeleton')
    nodes = scene['nodes']
    parents = {child: i for i, node in enumerate(nodes) for child in node.get('children', [])}
    points = {}
    for i in skin['joints']:
        p = np.array(nodes[i]['translation'], dtype=np.float32)
        if i != skin['skeleton']:
            p += points[nodes[parents[i]]['name']]
        points[nodes[i]['name']] = p.tolist()
    return points


def resample(data, actor):
    """Replace only the final animation streams of a fitted workshop GLB."""
    end = 20 + unpack_from('<I', data, 12)[0]
    scene = json.loads(data[20:end])
    nodes = scene['nodes']
    skin, = scene['skins']
    primitive, = scene['meshes'][0]['primitives']
    first = skin['inverseBindMatrices'] + 1
    streams = {s[k] for clip in scene['animations'] for s in clip['samplers'] for k in ('input', 'output')}
    if (scene['asset']['generator'] != 'Eternal Wars, tools/haven'
            or first <= max(primitive['indices'], *primitive['attributes'].values())
            or streams != set(range(first, len(scene['accessors'])))
            or any(a['bufferView'] != i for i, a in enumerate(scene['accessors']))):
        raise ValueError('Unexpected mesh or animation layout')
    buf = Buffer()
    buf.views = scene['bufferViews'][:first]
    buf.accessors = scene['accessors'][:first]
    size = buf.views[-1]['byteOffset'] + buf.views[-1]['byteLength']
    buf.binary = bytearray(memoryview(data)[end+8:end+8+size])
    model = SimpleNamespace(name=nodes[0]['name'], metres=nodes[1]['translation'][1]/.39)
    scene['animations'] = [animation(buf, model, nodes, clip) for clip in actor['clips']]
    return buf.finish(scene)


def animation(buf, m, nodes, clip):
    channels, samplers = [], []
    times = buf.store(clip['times'], bounds=True)

    def channel(node, path, values):
        channels.append(dict(sampler=len(samplers), target=dict(node=node, path=path)))
        samplers.append(dict(input=times, output=buf.store(values), interpolation='LINEAR'))

    for index, node in enumerate(nodes[1:], 1):
        kind = node['name'].split('_')[0]
        rotation = clip['rotations'].get(node['name'])
        if rotation is not None:
            if not np.allclose(np.linalg.norm(rotation, axis=1), 1):
                raise ValueError(f"{node['name']} has a non-unit rotation")
            channel(index, 'rotation', rotation)
        if kind == 'Body' and (clip.get('keep_body') or np.any(clip['body'])):
            channel(index, 'translation', node['translation'] + m.metres * np.array(clip['body']))
        if kind == 'Nock' and np.any(clip['pull']):
            axis = np.array([np.cos(.48), -np.sin(.48), 0])
            shift = np.outer(clip['pull'], -.25 * m.metres * axis)
            channel(index, 'translation', node['translation'] + shift)
    if not channels:
        raise ValueError(f"{m.name} has no movement in {clip['name']}")
    return dict(name=clip['name'], channels=channels, samplers=samplers)


def export(m, actor):
    limit = {'Small': 300000, 'Medium': 400000, 'Large': 500000}[actor['size']] if m.detail else 10000
    if not 0 < len(m.tris) <= limit:
        raise ValueError(f'{m.name} has {len(m.tris)} triangles, limit {limit}')
    indices = np.asarray(m.tris).ravel()
    if not (0 <= indices.min() <= indices.max() < len(m.xyz)):
        raise ValueError(f'{m.name} has an invalid triangle index')
    bones, weights = np.array(m.bones), np.array(m.weights)
    if not (0 <= bones.min() <= bones.max() < len(m.joints) <= 256):
        raise ValueError(f'{m.name} has an invalid joint index')
    if weights.min() < 0 or not np.allclose(weights.sum(axis=1), 1):
        raise ValueError(f'{m.name} has invalid skin weights')
    if weights[:, 2:].any():
        raise ValueError(f'{m.name} exceeds the two influences supported by map guards')
    if not np.any(np.abs(m.finish[:, 0]) % 32 == 3):
        raise ValueError(f'{m.name} has no team colour')
    for i in range(1, 4):
        duplicated = (bones[:, :i] == bones[:, i:i+1]) & (weights[:, :i] > 0)
        if np.any(duplicated.any(axis=1) & (weights[:, i] > 0)):
            raise ValueError(f'{m.name} has repeated skin influences')

    buf = Buffer()
    xyz = np.asarray(m.xyz)
    attrs = dict(POSITION=buf.store(xyz*m.metres, bounds=True), NORMAL=buf.store(m.normals()),
                 COLOR_0=buf.store(m.colours), TEXCOORD_0=buf.store(m.finish),
                 TEXCOORD_1=buf.store(m.uv),
                 JOINTS_0=buf.store(bones, 'u1'), WEIGHTS_0=buf.store(weights))
    primitive = dict(attributes=attrs, indices=buf.store(indices, '<u4' if indices.max() >= 65535 else '<u2'), material=0)
    material = dict(name='Livery', doubleSided=True, alphaMode='OPAQUE',
                    pbrMetallicRoughness=dict(metallicFactor=.24, roughnessFactor=.6))

    # Node zero is the skin. Joint indices start at zero in the vertex stream,
    # and at one in the node graph. Rest axes are all aligned with the model.
    nodes = [dict(name=m.name, mesh=0, skin=0)]
    bind = np.tile(np.eye(4).ravel(), (len(m.joints), 1))
    for i, (name, parent, pivot) in enumerate(m.joints):
        if i == 0:
            if name != 'Body_C' or parent is not None or not np.allclose(pivot, [0, .39, 0]):
                raise ValueError(f'{m.name} needs a centred Body_C rest pivot')
            local = pivot
        else:
            nodes[parent+1].setdefault('children', []).append(i+1)
            local = pivot - m.joints[parent][2]
        nodes.append(dict(name=name, translation=(local*m.metres).tolist()))
        bind[i, 12:15] = -pivot*m.metres  # glTF stores matrices in column-major order
    skin = dict(name='Skeleton', skeleton=1, joints=list(range(1, len(nodes))),
                inverseBindMatrices=buf.store(bind))
    animations = [animation(buf, m, nodes, clip) for clip in actor['clips']]
    return buf.finish(dict(
        asset=dict(version='2.0', generator='Eternal Wars, tools/haven'), scene=0,
        scenes=[dict(nodes=[0, 1])], nodes=nodes, skins=[skin], materials=[material],
        meshes=[dict(name=m.name, primitives=[primitive])], animations=animations))
