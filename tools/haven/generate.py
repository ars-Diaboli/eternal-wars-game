"""Rebuild the skinned Haven actors and their embedded preview animations."""
import argparse
import json
from pathlib import Path
import subprocess

from beasts import griffin, rider
from glb import export
from people import infantry

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT / 'src/Godot/EternalWars.Godot.Assets/scenes/battle/haven'


def model(name):
    if name in ('griffin', 'royal-griffin'):
        return griffin(name)
    if name in ('lancer', 'champion'):
        return rider(name)
    return infantry(name)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--work', type=Path, default=ROOT / '.shots/haven-combat',
                        help='Directory for the sampled motion library')
    parser.add_argument('--out', type=Path, default=ART, help='Directory for the finished GLBs')
    args = parser.parse_args()
    args.work.mkdir(exist_ok=True, parents=True)
    library = (args.work / 'poses.json').resolve()
    subprocess.run(['dotnet', 'run', '--file', 'tools/haven/poses.cs', '--', library], cwd=ROOT, check=True)
    actors = json.loads(library.read_bytes())
    if len(actors) != 18:
        raise ValueError('Check the Haven roster before rebuilding the combat skins')

    # Validate the entire set before changing any shipped files.
    files = {}
    print('Actor             Triangles   Bones   Clips   Height (m)')
    for name, actor in actors.items():
        m = model(name)
        files[name] = export(m, actor)
        height = max(p[1] for p in m.xyz) * m.metres
        print(f"{name:16} {len(m.tris):10} {len(m.joints):7} {len(actor['clips']):7} {height:12.2f}")
    args.out.mkdir(exist_ok=True, parents=True)
    for name, data in files.items():
        path = args.out / f'{name}.glb'
        if not path.exists() or path.read_bytes() != data:
            path.write_bytes(data)


if __name__ == '__main__':
    main()
