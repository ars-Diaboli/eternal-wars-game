"""Weathered banks and heather, bearberry, winterberry and rime sprays."""
from math import cos, sin, tau
import random

import numpy as np
from PIL import Image, ImageDraw

from landscapes import ROOT
from pool_materials import _grain, _maps, _noise, _water


def _bank():
    """Relief, weathering and roughness follow the game terrain and tree bark."""
    rng = np.random.default_rng(7928)
    size = 512
    y, x = np.indices((size, size))
    cliff, shale, gravel, humus = [_grain(key, x.shape) for key in ('cliff', 'rock', 'rocky_ground', 'forest_floor')]
    broad = _noise(rng, x.shape, 9, 12)
    streaks = _noise(rng, x.shape, 10, 58)
    fractures = np.exp(-15*abs(_noise(rng, x.shape, 5, 6)+.13*broad+.06*shale))
    seams = np.exp(-9*abs(np.sin(.115*y+.037*x+.71*broad+.14*gravel)))
    lichen = np.clip(broad*.7+gravel*.27-.35, 0, 1)
    stone = 215+24*cliff+23*shale+13*streaks-31*seams-79*fractures
    rock = np.stack((stone-11*lichen, stone-2*lichen, stone-42*lichen), -1)
    soil = .62*humus+.43*gravel+.18*broad
    peat = 182+58*soil
    bank = np.stack((peat, peat-6*humus, peat-21*soil), -1)
    source = ROOT/'src/Godot/EternalWars.Godot.Assets/models/nature/textures/tree_black_spruce_bark_albedo.png'
    with Image.open(source) as image:
        grain = np.array(image.convert('L').resize(x.shape, Image.Resampling.LANCZOS), float)
    grain = (grain-grain.mean())/max(grain.std(), 1)
    splinters = np.exp(-8*abs(_noise(rng, x.shape, 31, 4)+.17*grain))
    ribs = grain+.24*_noise(rng, x.shape, 136, 8)-1.12*splinters
    wood = 196+45*ribs
    bark = np.stack((wood, wood+2*grain, wood+4*grain), -1)

    # Reuse the pool reflection field. The spring's depth and local mineral
    # colour come from the mesh. Keep this quadrant wet under grazing light.
    sky, _, (waves, gloss) = _water(rng)
    water = 175+111*sky
    reflection = np.concatenate((water-9, water, water+5), -1)
    return [
        (rock, *_maps(.34*shale+.24*cliff-.48*seams-1.42*fractures, 195+21*streaks, 249-60*fractures)),
        (bank, *_maps(.52*soil, 217+27*soil, 236+17*soil)),
        (bark, *_maps(.48*ribs, 202+23*grain, 242+18*ribs)),
        (reflection, waves, gloss),
    ]


def _spray(species):
    """Paint a full fork of shoots at 2×, with spaces between the outer tips."""
    rng = random.Random(species)
    u = rng.uniform
    image = Image.new('RGBA', (1024, 1024))
    draw = ImageDraw.Draw(image)
    heather, frost, winter = species == 'heather', species == 'rime', species == 'winterberry'

    def tone(col, v):
        return tuple(min(255, int(k*v)) for k in col)

    def blade(x, y, angle, length, width, colour):
        c, s = cos(angle), sin(angle)
        bend = u(-.4, .4)
        def edge(t, sign):
            w = width*sin(t*tau/2)**.71*(bend+sign*u(.85, 1.14))
            return x+c*length*t-s*w, y+s*length*t+c*w
        left = [edge(i/8, 1) for i in range(9)]
        right = [edge(i/8, -.74) for i in range(9)]
        draw.polygon(left, fill=colour)
        draw.polygon(right, fill=tone(colour, .68))
        for i in range(2, 7):
            v = edge((i-1)/8, 0)
            draw.line([v, left[i]], fill=tone(colour, .8), width=1)
            draw.line([v, right[i]], fill=tone(colour, .92), width=1)
        draw.line([edge(i/8, 0) for i in range(9)], fill=tone(colour, 1.18), width=max(2, int(.09*width)))

    def fruit(x, y, r, base):
        w = r*u(.45, .8) if heather else r
        for i in range(10):
            k = i/10
            a, ox, oy = 1-k, -.34*k, -.51*k
            draw.ellipse((x+w*(ox-a), y+r*(oy-a), x+w*(ox+a), y+r*(oy+a)),
                         fill=tone(base, .39+.94*k**.5))
        draw.ellipse((x-.3*w, y-.67*r, x-.08*w, y-.36*r), fill=tone(base, 1.51))
        if not heather:
            draw.ellipse((x+.08*w, y+.3*r, x+.35*w, y+.54*r), fill=tone(base, .31))

    def shoot(start, end, size, light):
        x, y = start
        dx, dy = end[0]-x, end[1]-y
        bend = u(-48, 48)
        def pt(t):
            return x+dx*t+bend*t*(1-t)*4, y+dy*t
        trail = [pt(i/10) for i in range(11)]
        draw.line(trail, fill=(69, 48, 34), width=25)
        draw.line(trail, fill=tone((145, 117, 90), light), width=10)
        flower = tone((202, 132, 164), u(.87, 1.15)*light)
        for k in range(20):
            t = (k+u(.01, .98))/20
            a, b = pt(t)
            side = (-1)**k
            angle = -tau/4 + side*u(.47, 1.29)*(1-.39*t)
            if winter and t > .44 and k%3 == 0:
                for j in range(3):
                    fruit(a+u(8, 42)*side, b+21*j, u(17, 26), tone((231, 66, 42), light))
            elif heather and t > .56:
                for q in range(3):
                    fruit(a+u(-23, 23), b+u(-18, 19), u(12, 21), tone(flower, u(.74, 1.31)))
            else:
                leaf = (104, 119, 68) if not (winter or frost) else (78, 93, 79)
                length = u(56, 117)*size*(1-.38*t)
                width = (.16 if heather or frost else .31)*length
                blade(a, b, angle, length, width, tone(leaf, u(.67, 1.54)*light))
                if (frost and rng.random() < .72) or (winter and k%6 == 0):
                    blade(a, b-6, angle, length*.94, width*.93, tone((206, 221, 225), light*u(.66, 1.24)))
        if species == 'bearberry':
            a, b = pt(.41)
            for i in range(3):
                fruit(a+26*(i-1), b+u(-20, 24), u(13, 19), (153, 43, 26))

    # Outer sprays branch lower, inner shoots reach higher. Each fan bends
    # away from the stem so a pair of crossed cards never forms a flat hedge.
    for i, (x, y) in enumerate([(112, 588), (931, 634), (176, 338), (865, 389),
                                (276, 210), (711, 175), (391, 116), (538, 100),
                                (287, 523), (693, 451), (516, 321)]):
        shoot((512+u(-31, 29), 965-i*13), (x+u(-26, 18), y+u(-13, 35)), u(.91, 1.17), u(.73, 1.15))
    pixels = np.array(image.resize((512, 512), Image.Resampling.LANCZOS), float)
    field = _grain('forest_floor', pixels.shape[:2])
    grain = np.random.default_rng(rng.getrandbits(64)).normal(0, .059, field.shape)
    pixels[:, :, :3] *= (1+.13*field+grain)[:, :, None]
    return pixels


def textures(folder):
    folder.mkdir(exist_ok=True, parents=True)
    def atlas(name, tiles):
        def patch(tile):
            im = Image.fromarray(tile.clip(0, 255).astype('u1'))
            return np.asarray(im.resize((512, 512), Image.Resampling.BICUBIC))
        tiles = list(map(patch, tiles))
        pixels = np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:])))
        Image.fromarray(pixels).save(folder / (name+'.png'))

    for suffix, tiles in zip(('albedo', 'normal', 'orm'), zip(*_bank())):
        atlas('spring_bank_'+suffix, tiles)
    atlas('spring_sprays_albedo', [_spray(s) for s in ('heather', 'bearberry', 'winterberry', 'rime')])
