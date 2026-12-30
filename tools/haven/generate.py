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
from glb import export, fit_skeleton, fitted_pivots, guard, reduce_skin, resample
from people import infantry
from physique import sculpt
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
    key, size, scratch = job
    faction, name = key.split('.')
    m = model(faction, name)
    if m.name != name:
        raise ValueError(f'{key} yielded the wrong model: {m.name}')
    # Both meshes must accept the same sampled animation, including release sockets.
    close = model(faction, name, True)
    if (not close.detail or close.name != name or close.metres != m.metres or
            len(close.joints) != len(m.joints) or
            any(a[:2] != b[:2] or not np.array_equal(a[2], b[2])
                for a, b in zip(m.joints, close.joints))):
        raise ValueError(f'{key}: combat and guard rigs differ')
    dress(close, faction)
    detailed = scratch / f'{key}.detail.glb'
    detailed.write_bytes(fit_skeleton(export(close, dict(size=size, clips=[]))))
    data, triangles = guard(detailed)
    (scratch / f'{key}.glb').write_bytes(sculpt(data, guard=True))
    combat, count = reduce_skin(detailed, 'combat')
    detailed.write_bytes(sculpt(combat))
    return triangles, count, len(m.joints), max(p[1] for p in close.xyz) * close.metres


def reduce_guard(job):
    key, scratch = job
    relative = Path(*key.split('.')).with_suffix('.glb')
    data, triangles = guard(ART / 'detail' / relative)
    (scratch / f'{key}.glb').write_bytes(data)
    return relative, triangles


def animate(ids, work, scratch):
    selection = {key: fitted_pivots((scratch / f'{key}.glb').read_bytes()) for key in ids}
    rigs = (work / 'joints.json').resolve()
    rigs.write_text(json.dumps(selection), encoding='utf-8')
    library = (work / 'poses.json').resolve()
    subprocess.run(['dotnet', 'run', '--file', 'tools/haven/poses.cs', '--', library, rigs], cwd=ROOT, check=True)
    actors = json.loads(library.read_bytes())['library']
    if actors.keys() != selection.keys():
        raise ValueError('Pose library and model selections differ')
    counts = Counter()
    for key, actor in actors.items():
        muzzle = sum(bone.endswith('_muzzle') for bone in selection[key])
        if not key.startswith('haven.') and actor['IsRanged'] and muzzle != 1:
            raise ValueError(f'{key} needs a single release socket')
        counts.update(clip['name'] for clip in actor['clips'])
        for suffix in ('', '.detail'):
            path = scratch / f'{key}{suffix}.glb'
            data = path.read_bytes()
            if fitted_pivots(data) != selection[key]:
                raise ValueError(f'{key}: fitted combat and guard rigs differ')
            path.write_bytes(resample(data, actor))
    print(f'{2 * len(actors)} skins. Unique clips: {dict(counts)}')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--work', type=Path, default=ROOT / '.shots/roster-combat')
    parser.add_argument('--out', type=Path, default=ART, help='Root of the combat scene folders')
    parser.add_argument('--faction', action='append', help='Only rebuild these catalogue groups')
    parser.add_argument('--jobs', type=int, default=1, help='Parallel model builders')
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument('--guards-only', action='store_true', help='Reduce the installed detailed combat skins')
    mode.add_argument('--motion-only', action='store_true', help='Resample both installed rigs without changing geometry')
    args = parser.parse_args()
    if args.jobs < 1:
        parser.error('--jobs must be positive')
    args.work.mkdir(exist_ok=True, parents=True)
    with (ROOT / 'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as source:
        sizes = {row['id']: row['size'] for row in csv.DictReader(source)}
    factions = {key.split('.')[0] for key in sizes}
    if args.faction and not set(args.faction) <= factions:
        parser.error('Choose from ' + ', '.join(sorted(factions)))
    ids = [key for key in sizes if not args.faction or key.split('.')[0] in args.faction]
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
    # Validate the selected set before replacing any installed file.
    with TemporaryDirectory(dir=args.work) as temp:
        scratch = Path(temp)
        if args.motion_only:
            for key in ids:
                relative = Path(*key.split('.')).with_suffix('.glb')
                for root, suffix in ((ART, ''), (ART / 'detail', '.detail')):
                    (scratch / f'{key}{suffix}.glb').write_bytes((root / relative).read_bytes())
        else:
            print('Creature                            Guard     Combat   Bones   Height (m)')
            jobs = [(key, sizes[key], scratch) for key in ids]
            with ProcessPoolExecutor(args.jobs) as pool:
                for key, result in zip(ids, pool.map(build, jobs)):
                    guards, combat, bones, height = result
                    print(f"{key:32} {guards:8} {combat:10} {bones:7} {height:12.2f}")
        animate(ids, args.work, scratch)
        for key in ids:
            faction, name = key.split('.')
            for root, suffix in ((args.out, ''), (args.out / 'detail', '.detail')):
                path = root / faction / f'{name}.glb'
                data = (scratch / f'{key}{suffix}.glb').read_bytes()
                if not path.exists() or path.read_bytes() != data:
                    path.parent.mkdir(exist_ok=True, parents=True)
                    path.write_bytes(data)


if __name__ == '__main__':
    main()
