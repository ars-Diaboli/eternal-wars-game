"""Rebuild the combat skins and sample preview actions from the game's pose functions."""
import argparse
from collections import Counter
from concurrent.futures import ProcessPoolExecutor
import csv
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

import numpy as np

from beasts import griffin, rider
from glb import export, fit_humanoid, guard
from people import infantry
from patina import dress
from roster import academy, conflux, dragons, dungeon, inferno, necropolis, stronghold, swamp, sylvan

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'src/Godot/EternalWars.Godot.Assets/scenes/battle'

# Keep relatives in the same workshop even when they live in different catalogues.
NEUTRALS = {
    academy: ('golden-golem', 'thane', 'thunder-thane'),
    conflux: ('specter', 'banshee', 'efreet', 'gog', 'magog', 'breeder', 'fel-breeder'),
    dragons: ('lich-dragon',),
    dungeon: ('jungle-horror', 'jungle-terror'),
    inferno: ('wolf', 'dire-wolf'),
    necropolis: ('mummy', 'bandit', 'peasant', 'halfling'),
    stronghold: ('gnoll', 'troll', 'mammoth'),
}


def model(faction, name, detail=False):
    if faction == 'haven':
        if name in ('griffin', 'royal-griffin'):
            return griffin(name, detail)
        if name in ('lancer', 'champion'):
            return rider(name, detail)
        return infantry(name, detail)
    if faction == 'academy':
        return academy.model(name, detail)
    if faction == 'neutral':
        builder, = (source for source, names in NEUTRALS.items() if name in names)
    elif name in ('haspid', 'royal-haspid'):
        builder = swamp
    elif name in ('bone-dragon', 'ghost-dragon') or faction == 'dragon-utopia':
        builder = dragons
    else:
        builder = {'conflux': conflux, 'dungeon': dungeon, 'inferno': inferno,
                   'necropolis': necropolis, 'stronghold': stronghold, 'swamp-bestiary': swamp,
                   'sylvan': sylvan}[faction]
    return builder.model(name, detail)


def build(job):
    key, actor, motions, scratch = job
    faction, name = key.split('.')
    m = model(faction, name)
    if m.name != name:
        raise ValueError(f'{key} yielded the wrong model: {m.name}')
    for bone, _, _ in m.joints:
        motion, side, *_ = bone.split('_')
        if motion not in motions or side not in ('L', 'C', 'R'):
            raise ValueError(f'{key} has an unknown combat joint: {bone}')
    muzzle = sum(bone.endswith('_muzzle') for bone, _, _ in m.joints)
    if faction != 'haven' and actor['IsRanged'] and muzzle != 1:
        raise ValueError(f'{key} needs a single release socket')
    # Both meshes must accept the same sampled animation, including release sockets.
    close = model(faction, name, True)
    if (not close.detail or close.name != name or close.metres != m.metres or
            len(close.joints) != len(m.joints) or
            any(a[:2] != b[:2] or not np.array_equal(a[2], b[2])
                for a, b in zip(m.joints, close.joints))):
        raise ValueError(f'{key}: combat and guard rigs differ')
    dress(close, faction)
    detailed = scratch / f'{key}.detail.glb'
    detailed.write_bytes(fit_humanoid(export(close, actor)))
    data, triangles = guard(detailed)
    (scratch / f'{key}.glb').write_bytes(data)
    return triangles, len(close.tris), len(m.joints), max(p[1] for p in close.xyz) * close.metres


def reduce_guard(job):
    key, scratch = job
    relative = Path(*key.split('.')).with_suffix('.glb')
    data, triangles = guard(ART / 'detail' / relative)
    (scratch / f'{key}.glb').write_bytes(data)
    return relative, triangles


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--work', type=Path, default=ROOT / '.shots/roster-combat')
    parser.add_argument('--out', type=Path, default=ART, help='Root of the combat scene folders')
    parser.add_argument('--faction', action='append', help='Only rebuild these catalogue groups')
    parser.add_argument('--jobs', type=int, default=1, help='Parallel model builders')
    parser.add_argument('--guards-only', action='store_true', help='Reduce the installed detailed combat skins')
    args = parser.parse_args()
    if args.jobs < 1:
        parser.error('--jobs must be positive')
    args.work.mkdir(exist_ok=True, parents=True)
    library = (args.work / 'poses.json').resolve()
    with (ROOT / 'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as source:
        ids = [row['id'] for row in csv.DictReader(source)]
    factions = {key.split('.')[0] for key in ids}
    if args.faction and not set(args.faction) <= factions:
        parser.error('Choose from ' + ', '.join(sorted(factions)))
    ids = [key for key in ids if not args.faction or key.split('.')[0] in args.faction]
    if args.guards_only:
        with TemporaryDirectory(dir=args.work) as temp:
            scratch = Path(temp)
            with ProcessPoolExecutor(args.jobs) as pool:
                results = list(pool.map(reduce_guard, [(key, scratch) for key in ids]))
            for key, (relative, triangles) in zip(ids, results):
                path = args.out / relative
                data = (scratch / f'{key}.glb').read_bytes()
                if not path.exists() or path.read_bytes() != data:
                    path.parent.mkdir(exist_ok=True, parents=True)
                    path.write_bytes(data)
                print(f'{key:32} {triangles:8}')
        return
    selection = {key: [bone[0] for bone in model(*key.split('.')).joints] for key in ids}
    rigs = (args.work / 'joints.json').resolve()
    rigs.write_text(json.dumps(selection), encoding='utf-8')
    subprocess.run(['dotnet', 'run', '--file', 'tools/haven/poses.cs', '--', library, rigs], cwd=ROOT, check=True)
    samples = json.loads(library.read_bytes())
    actors = samples['library']
    motions = set(samples['joints'])
    if actors.keys() != selection.keys():
        raise ValueError('Pose library and model selections differ')

    # Validate the selected set before replacing any installed file.
    counts = Counter()
    print('Creature                            Guard     Combat   Bones   Clips   Height (m)')
    with TemporaryDirectory(dir=args.work) as temp:
        scratch = Path(temp)
        jobs = [(key, actor, motions, scratch) for key, actor in actors.items()]
        with ProcessPoolExecutor(args.jobs) as pool:
            for (key, actor), result in zip(actors.items(), pool.map(build, jobs)):
                guard, combat, bones, height = result
                counts.update(clip['name'] for clip in actor['clips'])
                print(f"{key:32} {guard:8} {combat:10} {bones:7} {len(actor['clips']):7} {height:12.2f}")
        for key in actors:
            faction, name = key.split('.')
            for root, suffix in ((args.out, ''), (args.out / 'detail', '.detail')):
                path = root / faction / f'{name}.glb'
                data = (scratch / f'{key}{suffix}.glb').read_bytes()
                if not path.exists() or path.read_bytes() != data:
                    path.parent.mkdir(exist_ok=True, parents=True)
                    path.write_bytes(data)
    print(f'{2 * len(actors)} skins. Unique clips: {dict(counts)}')


if __name__ == '__main__':
    main()
