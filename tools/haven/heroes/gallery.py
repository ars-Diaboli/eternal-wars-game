"""Package an offline contact sheet and an orbit viewer for the mounted hero exports."""
import argparse
import base64
import json
import shutil
import struct
import zlib
from pathlib import Path


# Within each faction, list the male and female Might riders before the Magic pair.
MOUNTS = {
    'haven': ('Armoured white horse',) * 2 + ('Dapple-grey horse',) * 2,
    'sylvan': ('Unicorn',) * 2 + ('Moon doe',) * 2,
    'academy': ('Grey bull',) * 2 + ('Snow leopard',) * 2,
    'necropolis': ('Dark Knight’s warhorse', 'Death Knight’s warhorse', 'Spectral horse', 'Spectral horse'),
    'inferno': ('Nightmare', 'Hell Charger', 'Demonic rhino', 'Demonic rhino'),
    'dungeon': ('Grim Raider’s raptor', 'Dark Raider’s raptor', 'Black panther', 'Black panther'),
    'stronghold': ('Giant wolf',) * 2 + ('Giant boar',) * 2,
    'swamp-bestiary': ('Gorgon bull', 'Mighty Gorgon', 'Elder Owlbear', 'Owlbear'),
    'conflux': (None, None, 'Limestone rhino', 'Moonlit spirit horse'),
    'dragon-utopia': ('Granite Dragonyte', 'Glacier Dragonyte'),
}


def triangle_count(path, packet):
    with path.open('rb') as source:
        magic, version, length, size, kind = struct.unpack('<4sIII4s', source.read(20))
        if (magic, version, length, kind) != (b'glTF', 2, path.stat().st_size, b'JSON'):
            raise ValueError(f'Invalid GLB header in {path}')
        asset = json.loads(source.read(size))
        if packet:
            length, kind = struct.unpack('<I4s', source.read(8))
            if kind != b'BIN\0':
                raise ValueError(f'No binary mesh in {path}')
            data = source.read(length)
    mesh, = asset['meshes']
    face, = mesh['primitives']
    count = asset['accessors'][face['indices']]['count']
    if face.get('mode', 4) != 4 or count % 3 or not count:
        raise ValueError(f'Expected an indexed triangle mesh in {path}')
    if packet:
        pack_orbit(asset, face, data, packet)
    return count // 3


def pack_orbit(doc, face, data, target):
    """Keep the original triangles and clips. Quantize only the browser copy."""
    import numpy as np

    def array(i, width):
        accessor = doc['accessors'][i]
        view = doc['bufferViews'][accessor['bufferView']]
        dtype = {5121:'u1', 5123:'<u2', 5125:'<u4', 5126:'<f4'}[accessor['componentType']]
        offset = view.get('byteOffset', 0) + accessor.get('byteOffset', 0)
        if 'byteStride' in view:
            raise ValueError('Expected tightly packed attributes')
        return np.frombuffer(data, dtype, accessor['count'] * width, offset).reshape(-1, width)

    attr = face['attributes']
    xyz = array(attr['POSITION'], 3)
    low, high = xyz.min(0), xyz.max(0)
    q = np.rint((xyz - low) / (high - low) * 65535).astype('<u2')
    n = np.rint(np.clip(array(attr['NORMAL'], 3), -1, 1) * 127).astype('i1')
    rgb = np.rint(np.clip(array(attr['COLOR_0'], 3), 0, 1)**(1/2.2) * 255).astype('u1')
    style = (np.abs(array(attr['TEXCOORD_0'], 2)[:,0]) % 32).astype('u1')
    detail = array(attr['TEXCOORD_1'],2)
    hair = (detail[:,0]*32).astype(int)==26
    # Preserve the continuous V coordinate across tile boundaries. Wrapping the
    # vertices individually would stretch the weave over triangles at a seam.
    if np.max(np.abs(detail[:,1])) >= 8:
        raise ValueError('Orbit texture coordinate out of range')
    flow = np.empty((len(style),2),dtype='<u2')
    flow[:,0] = np.rint(65535*np.mod(detail[:,0]*32,1))
    flow[:,1] = np.rint(4096*detail[:,1]+32768)
    style[hair] = 26
    indices = array(face['indices'], 1)[:, 0]
    # Separate streams for better compression. Index deltas wrap at the original width.
    raw = b''.join([q.tobytes(), n.tobytes(), rgb.tobytes(), flow.tobytes(),style.tobytes(),
                    np.diff(indices, prepend=indices[:1]*0).tobytes()])
    packet = dict(vertices=len(xyz), min=low.tolist(), max=high.tolist(), width=indices.itemsize)
    if doc.get('animations') and 'JOINTS_0' in attr:
        # The workshop limits every vertex to two joints. Keep the actual local
        # keyframes in the packet so the offline and GLB viewers sample one way.
        joints = array(attr['JOINTS_0'],4)
        weight = array(attr['WEIGHTS_0'],4)
        if weight[:,2:].any() or joints.max()>255:
            raise ValueError('Expected two workshop influences with byte joint indices')
        influences = np.column_stack((joints[:,:2],np.rint(weight[:,1]*255))).astype('u1')
        raw += influences.tobytes()
        skin = doc['skins'][0]
        streams = {skin['inverseBindMatrices']}
        for clip in doc['animations']:
            for sampler in clip['samplers']:
                streams.update((sampler['input'],sampler['output']))
        offsets = {}
        blocks = bytearray()
        for index in sorted(streams):
            view = doc['bufferViews'][doc['accessors'][index]['bufferView']]
            pos = view['byteOffset']
            offsets[index] = (len(blocks),view['byteLength']//4)
            blocks.extend(data[pos:pos+view['byteLength']])
        packet['rig'] = dict(nodes=doc['nodes'],skins=[skin],animations=doc['animations'],
                             offsets=offsets,size=len(blocks))
        raw += blocks
    packet['mesh'] = base64.b64encode(zlib.compress(raw, 3)).decode('ascii')
    target.write_text('document.currentScript.packet='+json.dumps(packet)+';', encoding='ascii')


def collect(root, offline=False):
    if offline:
        (root / 'orbit').mkdir(exist_ok=True)
    for faction, mounts in MOUNTS.items():
        sheet = Path(__file__).resolve().parents[3] / 'docs/content/art/mounted-heroes' / f'{faction}.png'
        reference = None
        if sheet.is_file():
            with sheet.open('rb') as source:
                if source.read(8) != b'\x89PNG\r\n\x1a\n':
                    raise ValueError(f'Check out the LFS reference before packaging {sheet}')
            reference = f'references/{sheet.name}'
            (root / 'references').mkdir(exist_ok=True)
            shutil.copyfile(sheet, root / reference)
        for i, mount in enumerate(mounts):
            if not mount:
                continue
            role = ('Might', 'Magic')[i // 2]
            sex = ('Male', 'Female')[i % 2]
            slug = f'{faction}-{role.lower()}-{sex.lower()}'
            if not (root / 'combat' / f'{slug}.glb').exists():
                continue
            preview = root / 'previews' / f'{slug}.png'
            if not preview.is_file():
                raise FileNotFoundError(preview)
            counts = {tier: triangle_count(root / tier / f'{slug}.glb',
                                           root / 'orbit' / f'{slug}-{tier}.js' if offline else None)
                      for tier in ('combat', 'lod0','lod1','map') if (root/tier/f'{slug}.glb').exists()}
            yield dict(slug=slug, faction=faction.replace('-', ' ').title(), reference=reference,
                       portrait=(root / 'portraits' / f'{slug}.png').is_file(),
                       motion=(root / 'motion' / f'{slug}.png').is_file(),
                       travel=(root / 'travel' / f'{slug}.png').is_file(),
                       role=role, sex=sex, mount=mount, **counts)


PAGE = """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<link rel="icon" href="data:,">
<title>Mounted heroes · Eternal Wars</title>
<style>
@STYLES@
</style>
</head>
<body>
<img id="grain" hidden alt="" src="data:image/png;base64,@GRAIN@">
<img id="relief" hidden alt="" src="data:image/png;base64,@RELIEF@">
<header>
  <small>Eternal Wars &nbsp; / &nbsp; Model collection</small>
  <h1>Mounted heroes</h1>
  <p>Choose a rider to compare with the concept art. Select a 3D tier to rotate the model,
  watch the mount move or inspect a spellcast.</p>
</header>
<div class="bar"><nav aria-label="Filter riders">
  <select id="where" aria-label="Faction"><option value="">All factions</option></select>
  <div class="group" role="group" aria-label="Hero class">
    <button data-role="">Both</button><button data-role="Might">Might</button><button data-role="Magic">Magic</button>
  </div>
  <div class="group" role="group" aria-label="Figure">
    <button data-sex="">Both</button><button data-sex="Male">Male</button><button data-sex="Female">Female</button>
  </div>
  <div id="framing" class="group" role="group" aria-label="Gallery view">
    <button data-frame="studio">Mounted</button><button data-frame="portrait">Portraits</button>
  </div>
  <output id="count"></output>
</nav></div>
<main id="gallery"></main>
<dialog id="inspect" aria-labelledby="name">
  <div class="line"><small id="meta"></small>
    <div class="row"><button id="prev" title="Previous rider" aria-label="Previous rider">‹</button>
    <button id="next" title="Next rider" aria-label="Next rider">›</button>
    <button id="close" title="Close" aria-label="Close">×</button></div>
  </div>
  <div id="stage">
    <div id="reference" role="img" aria-label="Original rider concept" hidden></div>
    <img id="still" alt="">
    <canvas id="model" hidden tabindex="0" aria-label="3D model. Drag to rotate and scroll to zoom."></canvas>
  </div>
  <div class="line"><h2 id="name"></h2>
    <div class="group" role="group" aria-label="Preview mode">
      <button data-view="studio">Studio</button><button data-view="portrait">Portrait</button><button data-view="compare">Compare</button><button data-view="combat">Combat</button><button data-view="lod0">LOD0</button><button data-view="lod1">LOD1</button><button data-view="map">LOD2</button>
    </div>
  </div>
  <div id="motion" class="line" hidden>
    <div class="group" role="group" aria-label="Animation">
      <button data-clip="Idle">Idle</button><button data-clip="Move">Move</button><button data-clip="Cast">Cast</button>
    </div>
    <button id="play" aria-label="Play animation">▶</button>
    <input id="time" type="range" min="0" max="1" step=".001" value="0" aria-label="Animation position">
  </div>
  <div class="line"><p id="status" role="status"></p><button id="reset" hidden>Reset</button></div>
  <input id="upload" type="file" accept=".glb" hidden>
  <div id="links"></div>
</dialog>
<script>
const heroes = @HEROES@;
const offline = @OFFLINE@;
@SCRIPT@
</script>
</body>
</html>"""


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, required=True)
    parser.add_argument('--offline', action='store_true', help='Bundle compact orbit geometry for file:// viewing')
    args = parser.parse_args()
    heroes = list(collect(args.root, args.offline))
    if not heroes or len(heroes) != len(list((args.root / 'combat').glob('*.glb'))):
        parser.error('No combat models or unknown hero filenames')
    html = PAGE.replace('@HEROES@', json.dumps(heroes, ensure_ascii=False))
    # The same embedded map is shared by the roster. Inline one exact copy for
    # the interactive views so file:// works without cross-origin requests.
    with (args.root/'combat'/(heroes[0]['slug']+'.glb')).open('rb') as source:
        size = struct.unpack('<4sIII4s',source.read(20))[3]
        doc = json.loads(source.read(size))
        material = doc['materials'][0]
        for token,texture in [('@GRAIN@',material['pbrMetallicRoughness']['baseColorTexture']),
                              ('@RELIEF@',material['normalTexture'])]:
            img = doc['images'][doc['textures'][texture['index']]['source']]
            view = doc['bufferViews'][img['bufferView']]
            source.seek(28+size+view.get('byteOffset',0))
            html = html.replace(token,base64.b64encode(source.read(view['byteLength'])).decode('ascii'))
    html = html.replace('@OFFLINE@', json.dumps(args.offline))
    for part, extension in [('STYLES', 'css'), ('SCRIPT', 'js')]:
        html = html.replace(f'@{part}@', Path(__file__).with_name(f'hero_viewer.{extension}').read_text('utf-8'))
    (args.root / 'index.html').write_text(html, encoding='utf-8')
    print(f'{len(heroes)} riders in {args.root / "index.html"}')


if __name__ == '__main__':
    main()
