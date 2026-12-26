"""Shared 256 px biome atlases for the banks and surfaces of still water."""
from pathlib import Path

import numpy as np
from PIL import Image


TERRAIN = Path(__file__).resolve().parents[1] / 'src/Godot/EternalWars.Godot.Assets/textures/terrain'
# Silt, exposed gravel, open water and reflected light. The mesh supplies
# local depth, bank darkening and colour variation on individual rocks.
PALETTES = {
    'green':  ('473e2b', '98875d', '355e59', '91a9a0'),
    'moor':   ('514039', 'a29484', '455f6b', '93a8b3'),
    'wet':    ('403728', '78694b', '374d40', '849775'),
    'deep':   ('423c3e', '928e96', '384e66', '73969f'),
    'dead':   ('4d342d', '956f59', '663e32', 'a17a65'),
    'dry':    ('966439', 'd4b787', '547d79', 'a7bebb'),
    'cold':   ('665d56', 'd3dde2', '628da4', 'bacee0'),
    'spring': ('6d5f48', 'b7af93', '458582', '97c6c1'),
}


def _grain(name, shape):
    """Neutral relief sampled from the game's terrain art at the scale of a bank."""
    h, w = shape
    with Image.open(TERRAIN / (name + '.png')) as source:
        width = min(768, source.width)
        patch = source.convert('L').crop((0, 0, width, round(width * h / w)))
        values = np.asarray(patch.resize((w, h), Image.Resampling.LANCZOS), float)
    return np.clip((values - values.mean()) / max(1, values.std()), -3, 3)


def _noise(rng, shape, nx, ny):
    values = rng.standard_normal((ny, nx)).astype('f')
    return np.asarray(Image.fromarray(values).resize(shape[::-1], Image.Resampling.BICUBIC), float)


def _joints(rng, x, y):
    """Distance to the nearest broken seam between irregularly spaced grains."""
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    points = rng.uniform(.04, .96, (2, int(np.ptp(j)) + 3, int(np.ptp(i)) + 3))
    distances = []
    for dx in (-1, 0, 1):
        for dy in (-1, 0, 1):
            u, v = points[:, j - j.min() + dy + 1, i - i.min() + dx + 1]
            distances.append(np.hypot(i + dx + u - x, j + dy + v - y))
    first, second = np.partition(distances, 1, axis=0)[:2]
    return second - first


def _land(rng):
    y, x = np.indices((56, 248))
    rock = _grain('rock', x.shape)
    gravel = _grain('rocky_ground', x.shape)
    broad = _noise(rng, x.shape, 11, 3)
    grit = _noise(rng, x.shape, 61, 18)
    fissure = np.exp(-13 * abs(_noise(rng, x.shape, 12, 4) + .13 * rock + .09 * grit))
    flake = .17 * gravel + .54 * rock + .27 * broad + .18 * grit - 1.67 * fissure
    stone = 217 + 42 * flake
    stone_maps = _maps(.65 * flake, 207 + 13 * rock, 247 - 47 * fissure)

    gaps = _joints(rng, x / 7 + .11 * grit, y / 5 + .08 * gravel)
    silt = _noise(rng, x.shape, 16, 5)
    exposure = np.clip(.52 + .38 * silt + .28 * broad, .04, 1)
    pebbles = exposure * np.sqrt(np.clip(2.4 * gaps, 0, 1))
    bank = pebbles + .12 * gravel + .10 * grit + .09 * silt
    bank_maps = _maps(1.48 * pebbles + .127 * gravel + .21 * grit,
                      126 + 86 * pebbles + 21 * silt, 247 - 47 * exposure * np.exp(-5 * gaps))
    return stone[..., None], bank[..., None], stone_maps, bank_maps


def _water(rng):
    """Two crossing wind directions modulate the reflection of a broken sky."""
    y, x = np.indices((120, 248))
    sky = _noise(rng, x.shape, 7, 5)
    wind = _noise(rng, x.shape, 13, 9)
    chop = _noise(rng, x.shape, 24, 21)
    wave = np.zeros_like(x, dtype=float)
    for period, slope, amplitude in [(12, .13, 1), (6.8, -.17, .57), (4.5, .15, .41), (3.3, -.09, .23)]:
        drift = .82 * sky + .91 * wind + .53 * chop + 2.8 * _noise(rng, x.shape, 12, 14)
        wave += amplitude * np.sin((y + x * slope) * (2 * np.pi / period) + drift)
    ripples = wave * np.clip(.95 + .27 * wind, .31, 1.43) + .17 * _noise(rng, x.shape, 85, 68)
    slope = np.gradient(ripples, axis=0)
    glints = np.clip((slope - .64) * 1.3, 0, 1) ** 2
    reflection = .11 + .16 * sky + .055 * wind + .086 * slope + .56 * glints
    water_maps = _maps(.105 * ripples, 71 + 13 * wind + 8 * chop, np.full_like(x, 254))
    # Distinct dark and bright edges follow each pressure crack in glacial ice.
    ice = _grain('ice', x.shape)
    cracks = _joints(rng, (x + .63 * ice + 1.5 * wind) / 39, (y + .7 * ice + 1.3 * chop) / 46)
    seam = np.exp(-31 * cracks) * np.clip(.76 + .31 * sky, .13, 1.2)
    frost = .41 + .17 * sky + .21 * ice + .76 * seam - .46 * np.roll(seam, 1, axis=0)
    return reflection[..., None], frost[..., None], water_maps


def _maps(height, roughness, occlusion):
    dy, dx = np.gradient(height)
    normal = np.stack((-dx, dy, np.ones_like(dx)), axis=2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    orm = np.stack((occlusion, roughness, np.zeros_like(dx)), axis=2)
    return 127.5 * (1 + normal), orm


def materials(out: Path):
    """Write all terrain variants. Extend each strip four pixels across the mip gutter."""
    out.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(81462)
    stone, bank, rock_maps, bank_maps = _land(rng)
    sky, ice, water_maps = _water(rng)

    def save(name, *strips):
        atlas = np.vstack([np.pad(strip, ((4, 4), (4, 4), (0, 0)), mode='edge') for strip in strips])
        Image.fromarray(atlas.round().clip(0, 255).astype('u1')).save(out / (name + '.png'))

    for key, palette in PALETTES.items():
        silt, gravel, water, light = (np.array(list(bytes.fromhex(c)), float) for c in palette)
        shore = silt + (gravel - silt) * bank
        surface = water + (light - water) * (ice if key == 'cold' else sky)
        save('lake_' + key, np.repeat(stone, 3, axis=2), shore, surface)
    for name, maps in zip(('pool_normal', 'pool_orm'), zip(rock_maps, bank_maps, water_maps)):
        save(name, *maps)
