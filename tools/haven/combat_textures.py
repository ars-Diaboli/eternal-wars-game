"""Bake 2K combat material sheets from the original art, seeded per catalogue slot."""
import argparse
import csv
from concurrent.futures import ProcessPoolExecutor
from functools import partial
from pathlib import Path

from PIL import Image

from portrait_finish import portrait_sheet

TEXTURES = Path(__file__).resolve().parents[2] / 'src/Godot/EternalWars.Godot.Assets/textures'


def bake(slot, panels, folder):
    def crop(slot):
        row = panels[slot]
        x, y, w, h = (int(row[k]) for k in ('x', 'y', 'width', 'height'))
        with Image.open(TEXTURES / 'ui/creatures' / ('icon_creature_'+row['portrait']+'.png')) as im:
            return im.crop((x, y, x+w, y+h)).convert('L')

    image = portrait_sheet(slot, crop)
    name = panels[slot]['portrait']
    image.save(folder / (name+'.png'), compress_level=3)
    return name


def main():
    with Path(__file__).with_name('panels.csv').open(encoding='utf-8') as f:
        panels = list(csv.DictReader(f))
    slots = [*range(36), *range(56, 115), *range(120, 214)]
    factions = {i: panels[i]['portrait'].split('.')[0] for i in slots}
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--faction', action='append', choices=sorted(set(factions.values())))
    parser.add_argument('--out', type=Path, default=TEXTURES / 'combat')
    parser.add_argument('--jobs', type=int, default=1)
    args = parser.parse_args()
    if args.faction:
        slots = [i for i in slots if factions[i] in args.faction]
    args.out.mkdir(exist_ok=True, parents=True)
    render = partial(bake, panels=panels, folder=args.out)
    if args.jobs == 1:
        for name in map(render, slots):
            print(name, flush=True)
    else:
        with ProcessPoolExecutor(max_workers=args.jobs) as pool:
            for name in pool.map(render, slots):
                print(name, flush=True)


if __name__ == '__main__':
    main()
