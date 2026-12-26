"""Build only the maps missing from the shared walkable pack's texture tiers.

Run after ground-cover.py. The original 256 px paths in the GLB remain the Low
set. CoverFinish selects these additional files at load time. No mesh changes.
"""
import argparse
from io import BytesIO
from pathlib import Path
import runpy

from PIL import Image

import cover_meadow
import cover_relief
import cover_woodland


glb = runpy.run_path(str(Path(__file__).with_name('simplify-models.py')))
models = glb['MODELS']
ROOT = models / 'cover'
MEADOW = 'clutter_bearberry_meadow_albedo'
ALPINE_RELIEF = {'granite_pebbles', 'quartz_splinter', 'scree', 'shield_lichen'}
SCALE_NORMAL = runpy.run_path(str(Path(__file__).with_name('model-textures.py')))['scaled_normal']


def additions():
    doc, _ = glb['read_glb']((models/'ground_cover.glb').read_bytes())
    for image in doc['images']:
        light = image['uri']
        source = models / light.replace('/256/', '/')
        stem = source.stem
        normal = stem.removesuffix('_albedo') + '_normal.png'
        if stem in cover_woodland.STEMS:
            pair = cover_woodland.paint(stem)
        elif stem == MEADOW:
            pair = cover_meadow.paint()
        elif stem.startswith('cover_'):
            pair = cover_relief.paint(stem)
        else:
            # Most regional atlases already have 512 and 256 px sets. Retain
            # the larger originals for the alpine and gravel source models.
            with Image.open(source) as colour:
                if colour.size == (512, 512):
                    continue
                if colour.size not in {(768, 768), (1024, 1024)}:
                    raise ValueError(f'Unexpected ground cover source size for {source}')
                yield source.name, colour.resize((512, 512), Image.Resampling.LANCZOS)
            if stem in {f'clutter_{key}_alpine_albedo' for key in ALPINE_RELIEF}:
                with Image.open(source.with_name(normal)) as relief:
                    yield normal, SCALE_NORMAL(relief, (512, 512))
            continue

        colour, relief = pair
        yield source.name, colour
        yield normal, relief
        yield '256/'+source.name, colour.resize((256, 256), Image.Resampling.LANCZOS)
        yield '256/'+normal, SCALE_NORMAL(relief, (256, 256))

    # Five gravel placements share the original two UV layouts.
    for mesh in ('shingle', 'fossil'):
        name = mesh+'_normal.png'
        with Image.open(models/'scenery/textures'/name) as relief:
            yield name, SCALE_NORMAL(relief, (512, 512))


def build(folder, check):
    seen = set()
    for name, image in additions():
        path = folder / name
        if path in seen:
            raise ValueError(f'Duplicate cover finish {name}')
        seen.add(path)
        data = BytesIO()
        image.save(data, format='PNG')
        if not path.exists() or path.read_bytes() != data.getvalue():
            if check:
                raise SystemExit(f'Regenerate {path}')
            path.parent.mkdir(parents=True, exist_ok=True)
            path.write_bytes(data.getvalue())
        # Godot assigns a unique UID and import cache paths on first import.
        sidecar = path.with_suffix('.png.import')
        if not check and not sidecar.exists():
            channel = 'normal' if name.endswith('_normal.png') else 'albedo'
            template = models / f'nature/textures/timber_relic_{channel}.png.import'
            params = template.read_text(encoding='utf-8').split('[params]', 1)[1]
            sidecar.write_text('[remap]\n\nimporter="texture"\n\n[params]'+params, encoding='utf-8')
    stale = set(folder.rglob('*.png')) - seen
    if stale:
        raise SystemExit(f'Unexpected cover maps: {sorted(stale)}')
    print(f'{len(seen)} additional cover maps in {folder}')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, default=ROOT)
    parser.add_argument('--check', action='store_true')
    args = parser.parse_args()
    build(args.out, args.check)
