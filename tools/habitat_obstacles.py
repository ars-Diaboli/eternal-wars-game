"""Stage the small woodland, treeline and wetland obstacles in their original import coordinates."""
import argparse
import csv
from pathlib import Path

from landscapes import ROOT
from obstacle_fit import OBSTACLES
from obstacle_parts import Patch
from obstacle_materials import textures


def build(folder, spec, art):
    if spec['family'] == 'woodland':
        from woodland_obstacles import build as recipe
    elif spec['family'] == 'treeline':
        from treeline_obstacles import build as recipe
    elif spec['family'] == 'marsh':
        from marsh_plants import build as recipe
    else:
        from wetland_obstacles import build as recipe
    patch = Patch(spec)
    recipe(patch)
    if bool(patch.lo) != (art['seat'] == 'waterline'):
        raise ValueError(f"Check the waterline on {patch.name}")
    # Match the existing SceneryModels.BaseScale including its single-cell width limit.
    scale = 1.18*float(art['scale'] or .5)
    return patch.save(folder, scale)


def scenery_catalog():
    with (ROOT/'src/Core/data/scenery-models.csv').open(encoding='utf-8-sig') as source:
        return {row['model']: row for row in csv.DictReader(source)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    parser.add_argument('--family', choices=['woodland', 'treeline', 'marsh', 'backwater', 'tidal'])
    parser.add_argument('--meshes-only', action='store_true')
    args = parser.parse_args()
    args.out.mkdir(exist_ok=True, parents=True)
    catalog = scenery_catalog()
    if not args.meshes_only:
        textures(args.out/'textures')
    counts, over = [], []
    for model, spec in OBSTACLES.items():
        if args.family and args.family != spec['family']:
            continue
        count = build(args.out, spec, catalog[model])
        counts.append(count)
        if count > int(spec['intake']):
            over.append((model, count, spec['intake']))
    print(len(counts), 'models,', sum(counts), 'triangles before degenerate removal')
    if over:
        raise ValueError(over)


if __name__ == '__main__':
    main()
