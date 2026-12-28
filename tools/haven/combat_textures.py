"""Bake 2K combat material sheets from the original art, seeded per catalogue slot."""
import csv
from math import tau
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

TEXTURES = Path(__file__).resolve().parents[2] / 'src/Godot/EternalWars.Godot.Assets/textures'
SIDE = 1024
Y, X = np.indices((SIDE, SIDE), dtype=np.float32) / SIDE


def enlarged(data):
    return np.asarray(Image.fromarray(data).resize((SIDE, SIDE), Image.Resampling.BICUBIC))


def surface(random, sample, kind):
    """Red modulates albedo, green encodes height and blue varies roughness."""
    def noise(n, width=None):
        return enlarged(random.standard_normal((n, width or n), dtype=np.float32))

    wash = enlarged(np.asarray(sample.resize((9, 9)), dtype=np.float32))
    pigment = (wash - wash.mean())/255
    brush = (enlarged(np.asarray(sample, dtype=np.float32)) - wash)/255
    cloud = .51*noise(13) + .29*noise(41) + .2*noise(107)
    grit = random.standard_normal(X.shape, dtype=np.float32)
    if kind == 'steel':
        # Fine drawn lines in the polish and intermittent diagonal scuffs.
        scars = Image.new('L', X.shape)
        pen = ImageDraw.Draw(scars)
        for _ in range(1200):
            x, y = random.integers(0, SIDE, 2)
            dx, dy = random.normal(0, (17, 26))
            pen.line((x, y, x+dx, y+dy), int(random.integers(25, 200)))
        scratch = np.asarray(scars, dtype=np.float32)/255
        temper = noise(780, 19)
        relief = .018*temper - .27*scratch + .013*grit
        matte = .09*cloud + .38*scratch + .036*temper
    elif kind == 'hide':
        pits = np.maximum(0, noise(320)-.97)
        relief = .022*noise(125) - .092*pits + .016*grit
        matte = .055*cloud + .078*pits
    elif kind == 'grain':
        # Leather pores and branching creases.
        crease = np.exp(-10*noise(18, 30)**2)
        relief = .04*noise(221) + .027*grit - .134*crease
        matte = .083*cloud - .25*relief
    elif kind == 'barbs':
        shaft = X+.035*noise(6)
        relief = .074*np.cos(680*shaft+31*Y) + .03*noise(40, 710)
        matte = .05*cloud+.3*relief
    elif kind == 'rock':
        relief = .085*noise(90) + .036*noise(420) + .046*grit
        matte = .058*cloud-.37*relief
    elif kind == 'scales':
        # Rows of overlapping scutes with a worn edge and granular centres.
        y = 31*Y+.28*cloud
        x = 26*X+.5*np.floor(y)+.17*noise(11)
        edge = y%1 - .24 + .18*np.cos(tau*x)
        lip = np.exp(-110*edge**2)
        relief = .07*np.cos(tau*x)-.18*lip+.034*grit
        matte = .095*cloud+.22*lip-.28*relief
    elif kind == 'bark':
        line = 23*X+noise(6,16)+.27*noise(16,54)
        groove = np.maximum(0,np.cos(tau*line))**5
        relief = .07*noise(42,280)-.14*groove+.025*grit
        matte = .072*cloud+.16*groove
    elif kind == 'vapour':
        strand = np.sin(tau*(8*X+2*cloud+.7*noise(9,13)))
        relief = .086*strand+.1*cloud+.032*noise(125)
        matte = .12*cloud-.3*relief
    elif kind == 'bone':
        pits = np.maximum(0,noise(130)-1.4)
        relief = .037*noise(54,254)-.14*pits+.02*grit
        matte = .069*cloud+.12*pits
    else:
        # Over-under weave. Two thread directions bow independently.
        warp = np.cos(tau*(71*X + .16*noise(12)))
        weft = np.cos(tau*(84*Y + .15*noise(10)))
        relief = .076*(warp*weft + warp**2 + weft**2-1) + .028*grit
        matte = .045*cloud - .42*relief
    value = .55*pigment + .6*brush + .031*cloud + relief*.73
    channels = np.stack((value, relief+.36*brush, matte), axis=2)
    return np.clip(np.rint(channels*64)+32, 1, 63).astype('uint8')*4


def material_tiles(slot):
    # The slot is stable even when the catalogue order changes.
    if slot < 36:
        primary = ('rock' if slot in (22, 23) else 'steel' if slot in (14, 15, 24, 25, 34, 35)
                   else 'barbs' if slot in (10, 11) else 'weave')
        return [(slot, primary), (47 if slot < 18 else 48, 'steel'),
                ({0: 36, 4: 37, 16: 38, 17: 39}.get(slot, 52), 'hide'),
                (46, 'barbs') if slot in (10, 11, 12, 13, 16, 17) else (41 if slot < 18 else 45, 'grain')]
    plume = slot in (66,67,68,69,72,73,94,95,100,101,124,125,158,159,162,163,168,169,
                     172,173,184,185,192,195,200,201,202,208)
    if slot in (70,71):
        primary = 'bark'
    elif slot in (80,81,134,135):
        primary = 'rock'
    elif 74 <= slot < 88 or slot in (148,149,196,197,212):
        primary = 'vapour'
    elif slot in (138,139,152,153,154,155,199):
        primary = 'bone'
    elif 106 <= slot < 115 or slot in (88,89,92,93,144,145,174,175,180,181,182,183,186,187,
                                      188,189,190,191,205,206):
        primary = 'scales'
    elif slot in (150,151,213):
        primary = 'steel'
    else:
        primary = 'barbs' if plume else 'weave'
    flesh = 215 if slot in (140,141,142,143) else 52
    return [(slot,primary),(216 if 138 <= slot < 156 else 48,'steel'),
            (flesh,'hide'),(slot,'barbs') if plume else (217,'grain')]


def main():
    with Path(__file__).with_name('panels.csv').open(encoding='utf-8') as f:
        panels = list(csv.DictReader(f))

    def crop(slot):
        row = panels[slot]
        x, y, w, h = (int(row[k]) for k in ('x', 'y', 'width', 'height'))
        with Image.open(TEXTURES / 'ui/creatures' / ('icon_creature_'+row['portrait']+'.png')) as im:
            return im.crop((x, y, x+w, y+h)).convert('L')

    folder = TEXTURES / 'combat'
    folder.mkdir(exist_ok=True)
    for slot, row in enumerate(panels):
        if not (slot < 36 or 56 <= slot < 115 or 120 <= slot < 214):
            continue
        rng = np.random.default_rng(8549 + slot)
        tiles = material_tiles(slot)
        image = Image.new('RGB', (2*SIDE, 2*SIDE))
        for i, (source, kind) in enumerate(tiles):
            data = surface(rng, crop(source), kind)
            image.paste(Image.fromarray(data), (SIDE*(i%2), SIDE*(i//2)))
        image.save(folder / (row['portrait']+'.png'), compress_level=3)
        print(row['portrait'], flush=True)


if __name__ == '__main__':
    main()
