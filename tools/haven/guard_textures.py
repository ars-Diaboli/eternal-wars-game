"""Pack mip 4 of every combat material sheet into the guards' shared palette."""
import argparse
import csv
from pathlib import Path

from PIL import Image

from patina import portrait_panels


ROOT = Path(__file__).resolve().parents[2]
TEXTURES = ROOT / 'src/Godot/EternalWars.Godot.Assets/textures'
TILE = 128
COLUMNS, ROWS = 16, 14


def build():
    slots = portrait_panels()
    with (ROOT / 'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as f:
        ids = [row['id'] for row in csv.DictReader(f)]
    if len(set(ids)) != len(ids) or len(set(slots.values())) != len(slots):
        raise ValueError('Duplicate creature ID or primary palette slot')
    if set(ids) != slots.keys():
        raise ValueError(f'Catalogue and primary panels disagree: {sorted(set(ids) ^ slots.keys())}')

    atlas = Image.new('RGB', (COLUMNS*TILE, ROWS*TILE), (128, 128, 128))
    for name, slot in slots.items():
        row, col = divmod(slot, COLUMNS)
        with Image.open(TEXTURES / 'combat' / (name+'.png')) as sheet:
            if sheet.mode != 'RGB' or sheet.size != (2048, 2048):
                raise ValueError(f'{name} needs a 2048x2048 RGB combat sheet')
            # One integer box average per channel, with no colour transform.
            # All seven region boundaries are multiples of 16 source pixels.
            atlas.paste(sheet.reduce(16), (col*TILE, row*TILE))
    return atlas


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path, default=TEXTURES / 'guard_surfaces.png',
                        help='Output PNG path')
    args = parser.parse_args()
    atlas = build()
    args.out.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(args.out, format='PNG')
    print(f'Packed {len(portrait_panels())} guard sheets into {args.out}')


if __name__ == '__main__':
    main()
