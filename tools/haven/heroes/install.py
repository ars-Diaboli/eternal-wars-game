"""Install mounted heroes in the shared Godot pack without duplicating texture atlases."""
import argparse
import json
from pathlib import Path
from struct import pack, unpack_from

from assemble import ROOT, roster
from hero_export import CAPS


def runtime_model(path, textures, limit):
    data = path.read_bytes()
    size, = unpack_from('<I', data, 12)
    doc = json.loads(data[20:20+size])
    binary = memoryview(data)[28+size:]
    primitive, = doc['meshes'][0]['primitives']
    count = doc['accessors'][primitive['indices']]['count']
    if not 0 < count <= 3 * limit or count % 3:
        raise ValueError(f'{path}: invalid triangle count')
    images = doc.pop('images')
    views = doc['bufferViews']
    start = len(views) - len(images)
    if [image['bufferView'] for image in images] != list(range(start, len(views))):
        raise ValueError(f'{path}: expected trailing textures')
    for image in images:
        view = views[image['bufferView']]
        offset = view['byteOffset']
        pixels = binary[offset:offset+view['byteLength']]
        key = image['name']
        if textures.setdefault(key, pixels.tobytes()) != pixels:
            raise ValueError(f'{path}: {key} differs between heroes')
    binary = binary[:views[start]['byteOffset']]
    del views[start:]
    doc['buffers'][0]['byteLength'] = len(binary)
    del doc['textures'], doc['samplers']
    # The shared shader uses the original vertex colours and both UV sets.
    doc['materials'] = [dict(name='MountedHero', doubleSided=True)]
    header = json.dumps(doc, separators=(',', ':'), allow_nan=False).encode()
    header += b' '*(-len(header)%4)
    return (pack('<4sIII4s', b'glTF', 2, 28+len(header)+len(binary), len(header), b'JSON')
            + header + pack('<I4s', len(binary), b'BIN\0') + binary)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--root', type=Path, default=ROOT/'artifacts/mounted-heroes')
    parser.add_argument('--assets', type=Path, default=ROOT/'src/Godot/EternalWars.Godot.Assets')
    args = parser.parse_args()
    textures = {}
    for tier, limit in {**CAPS, 'lod1': 35_000, 'travel': 10_000}.items():
        target = args.assets/'scenes/mounted-heroes'/tier
        target.mkdir(parents=True, exist_ok=True)
        for key in roster():
            name = '-'.join(key)+'.glb'
            source = args.root/('map' if tier == 'travel' else tier)/name
            dest = target/name
            dest.write_bytes(runtime_model(source, textures, limit))
            sidecar = dest.with_suffix('.glb.import')
            if sidecar.exists():
                settings = sidecar.read_text().replace('animation/remove_immutable_tracks=true',
                                                       'animation/remove_immutable_tracks=false')
                sidecar.write_text(settings)
            else:
                # Godot fills out the remap, UID and remaining defaults on first import.
                sidecar.write_text('[remap]\nimporter="scene"\n\n[params]\n'
                                   'animation/remove_immutable_tracks=false\n'
                                   'meshes/generate_lods=false\nmeshes/create_shadow_meshes=false\n'
                                   'gltf/embedded_image_handling=0\ngltf/texture_map_mode=0\n')
        print(f'{tier} installed in {target}')
    for key, name in [('Grain','grain'), ('Material relief','normal')]:
        (args.assets/'textures'/f'mounted_hero_{name}.png').write_bytes(textures[key])


if __name__ == '__main__':
    main()
