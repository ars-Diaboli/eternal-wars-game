"""Stage fitted adventure obstacles in their original import coordinates."""
import argparse
import csv
from functools import lru_cache
from pathlib import Path

from landscapes import ROOT
from obstacle_fit import OBSTACLES
from obstacle_parts import Patch
from obstacle_materials import textures

MINERAL_OUTCROPS = {
    'agate_core', 'amethyst_pocket', 'ammonite_slab', 'barnacle_reef', 'crimson_creeper', 'desert_rose',
    'fern_grotto', 'fern_ledge', 'fossil_scree', 'gypsum_rose', 'heather_circle', 'ivy_crag',
    'malachite_vein', 'milky_quartz', 'moss_basin', 'moss_twins', 'mussel_outcrop', 'pine_cleft',
}
THICKETS = {
    'ash_swept', 'bloodbriar_vault', 'bracket_fall', 'briar_maw', 'coiled_bracken', 'dust_sallow',
    'hookthorn', 'pallid_bush', 'plague_cardoon', 'rust_sumac', 'silver_hedge', 'spore_bank', 'wheel_tangle',
}
MASONRY = {
    'bound_menhir', 'briar_nimbus', 'briar_tablets', 'chain_spire', 'cross_barrow', 'dusk_dial',
    'eclipse_grave', 'hillside_vault', 'lancet_pair', 'leaning_graves', 'niche_wall', 'riven_tomb',
    'rose_tracery', 'soul_font', 'toll_ruin', 'urn_pedestal',
}


@lru_cache(maxsize=1)
def finishes():
    from material_library import Catalog
    return Catalog()


def build(folder, spec, art, catalog=None):
    family = spec['family']
    if family == 'woodland':
        from woodland_obstacles import build as recipe
    elif family == 'treeline':
        from treeline_obstacles import build as recipe
    elif family == 'marsh':
        from marsh_plants import build as recipe
    elif family == 'backwater':
        from wetland_obstacles import build as recipe
    elif family == 'tidal':
        from tidal_plants import build as recipe
    elif family == 'scrub':
        from dry_scrub import build as recipe
    elif family == 'cactus':
        from cactus_obstacles import build as recipe
    elif family == 'bones':
        from animal_remains import build as recipe
    elif family == 'sapling':
        from deer_scrape import build as recipe
    elif family == 'outcrop':
        if spec['model'].removeprefix('obstacle_') in MINERAL_OUTCROPS:
            from outcrop_details import build as recipe
        else:
            from outcrop_cliffs import build as recipe
    elif family == 'tor':
        from stone_tors import build as recipe
    elif family == 'blight':
        if spec['model'].removeprefix('obstacle_') in THICKETS:
            from blight_thickets import build as recipe
        else:
            from blight_trees import build as recipe
    elif family == 'graves':
        if spec['model'].removeprefix('obstacle_') in MASONRY:
            from grave_masonry import build as recipe
        else:
            from grave_relics import build as recipe
    elif family == 'fallen':
        from fallen_timber import build as recipe
    else:
        raise ValueError(f"Unknown obstacle family {family}")
    patch = Patch(spec)
    recipe(patch)
    if bool(patch.lo) != (art['seat'] == 'waterline'):
        raise ValueError(f"Check the waterline on {patch.name}")
    # Match the existing SceneryModels.BaseScale including its single-cell width limit.
    scale = 1.18*float(art['scale'] or .5)
    if family == 'outcrop' and catalog is None:
        catalog = finishes()
    return patch.save(folder, scale, catalog)


def scenery_catalog():
    with (ROOT/'src/Core/data/scenery-models.csv').open(encoding='utf-8-sig') as source:
        return {row['model']: row for row in csv.DictReader(source)}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    parser.add_argument('--family', choices=sorted({spec['family'] for spec in OBSTACLES.values()}))
    parser.add_argument('--meshes-only', action='store_true')
    args = parser.parse_args()
    args.out.mkdir(exist_ok=True, parents=True)
    catalog = scenery_catalog()
    if not args.meshes_only:
        textures(args.out/'textures')
        from gothic_materials import textures as burial_sheets
        burial_sheets(args.out/'textures')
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
