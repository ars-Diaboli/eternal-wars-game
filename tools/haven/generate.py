"""Rebuild the combat skins and sample preview actions from the game's pose functions."""
import argparse
from collections import Counter
import csv
import json
from pathlib import Path
import subprocess

from beasts import griffin, rider
from glb import export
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


def model(faction, name):
    if faction == 'haven':
        if name in ('griffin', 'royal-griffin'):
            return griffin(name)
        if name in ('lancer', 'champion'):
            return rider(name)
        return infantry(name)
    if faction == 'neutral':
        builder, = (source for source, names in NEUTRALS.items() if name in names)
    elif name in ('haspid', 'royal-haspid'):
        builder = swamp
    elif name in ('bone-dragon', 'ghost-dragon') or faction == 'dragon-utopia':
        builder = dragons
    else:
        builder = {'academy': academy, 'conflux': conflux, 'dungeon': dungeon, 'inferno': inferno,
                   'necropolis': necropolis, 'stronghold': stronghold, 'swamp-bestiary': swamp,
                   'sylvan': sylvan}[faction]
    return builder.model(name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--work', type=Path, default=ROOT / '.shots/roster-combat')
    parser.add_argument('--out', type=Path, default=ART, help='Root of the combat scene folders')
    parser.add_argument('--faction', action='append', help='Only rebuild these catalogue groups')
    args = parser.parse_args()
    args.work.mkdir(exist_ok=True, parents=True)
    library = (args.work / 'poses.json').resolve()
    with (ROOT / 'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as source:
        ids = [row['id'] for row in csv.DictReader(source)]
    factions = {key.split('.')[0] for key in ids}
    if args.faction and not set(args.faction) <= factions:
        parser.error('Choose from ' + ', '.join(sorted(factions)))
    models = {key: model(*key.split('.')) for key in ids
              if not args.faction or key.split('.')[0] in args.faction}
    rigs = (args.work / 'joints.json').resolve()
    rigs.write_text(json.dumps({key: [bone[0] for bone in m.joints] for key, m in models.items()}), encoding='utf-8')
    subprocess.run(['dotnet', 'run', '--file', 'tools/haven/poses.cs', '--', library, rigs], cwd=ROOT, check=True)
    samples = json.loads(library.read_bytes())
    actors = samples['library']
    motions = set(samples['joints'])
    if actors.keys() != models.keys():
        raise ValueError('Pose library and model selections differ')

    # Validate the selected set before replacing any installed file.
    files = {}
    counts = Counter()
    print('Creature                          Triangles   Bones   Clips   Height (m)')
    for key, actor in actors.items():
        faction, name = key.split('.')
        m = models[key]
        if m.name != name:
            raise ValueError(f'{key} yielded the wrong model: {m.name}')
        for bone, _, _ in m.joints:
            motion, side, *_ = bone.split('_')
            if motion not in motions or side not in ('L', 'C', 'R'):
                raise ValueError(f'{key} has an unknown combat joint: {bone}')
        muzzle = sum(bone.endswith('_muzzle') for bone, _, _ in m.joints)
        if faction != 'haven' and actor['IsRanged'] and muzzle != 1:
            raise ValueError(f'{key} needs a single release socket')
        dress(m, faction)
        files[args.out / faction / f'{name}.glb'] = export(m, actor)
        counts.update(clip['name'] for clip in actor['clips'])
        print(f"{key:32} {len(m.tris):10} {len(m.joints):7} {len(actor['clips']):7} {max(p[1] for p in m.xyz)*m.metres:12.2f}")
    for path, data in files.items():
        path.parent.mkdir(exist_ok=True, parents=True)
        if not path.exists() or path.read_bytes() != data:
            path.write_bytes(data)
    print(f'{len(files)} skins. Clips: {dict(counts)}')


if __name__ == '__main__':
    main()
