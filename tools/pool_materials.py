"""Biome-specific lake beds, gravel and fractured ice on a shared 1024 px layout."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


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
        width = min(w, source.width)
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
    y, x = np.indices((224, 992))
    rock = _grain('rock', x.shape)
    gravel = _grain('rocky_ground_height', x.shape)
    broad = _noise(rng, x.shape, 11, 3)
    grit = _noise(rng, x.shape, 61, 18)
    fissure = np.exp(-19 * abs(_noise(rng, x.shape, 12, 4) + .09 * rock + .09 * grit))
    flake = .17 * gravel + .58 * rock + .24 * broad + .18 * grit - 1.72 * fissure
    stone = 217 + 42 * flake
    stone_maps = _maps(.98 * flake, 207 + 13 * rock, 247 - 47 * fissure)

    gaps = _joints(rng, x / 28 + .11 * grit, y / 21 + .05 * gravel)
    silt = _noise(rng, x.shape, 16, 5)
    exposure = np.clip(.52 + .38 * silt + .28 * broad, .04, 1)
    pebbles = exposure * np.sqrt(np.clip(2.4 * gaps, 0, 1))
    sand = _grain('beach', x.shape)
    fine = _joints(rng, x / 8, y / 6)
    sand = .12*sand + .31*np.minimum(1, fine*2.7) - .1
    crest = .5 * np.gradient(pebbles, axis=0)
    bank = pebbles + .13*gravel + .10*grit + .09*silt + sand + crest
    bank_maps = _maps(3.35*pebbles + .28*gravel + .51*grit + .83*sand,
                      113 + 95*pebbles + 17*silt + 24*sand, 249 - 62*exposure*np.exp(-6*gaps))
    return stone[..., None], bank[..., None], stone_maps, bank_maps


def _water(rng):
    """Broad reflections broken by short wind ripples. Only the shallow fringe shows the bed."""
    y, x = np.indices((480, 992))
    sky = _noise(rng, x.shape, 7, 5)
    wind = _noise(rng, x.shape, 13, 9)
    chop = _noise(rng, x.shape, 24, 21)
    low = _noise(rng, x.shape, 4, 3)
    wave = np.zeros_like(wind)
    for period, slope, amplitude in [(49, .13, 1), (29, -.17, .57), (17, .15, .41),
                                     (11, -.09, .24), (7, .18, .16), (4, -.04, .056)]:
        drift = .82*sky + .91*wind + .53*chop + 2.8*_noise(rng, x.shape, 12, 14)
        wave += amplitude*np.sin((y + x*slope)*(2*np.pi / period) + drift)
    ripples = wave*np.clip(.94 + .31*wind, .25, 1.36) + .11*_noise(rng, x.shape, 104, 85)
    slope = np.gradient(ripples, axis=0)*3.9
    glints = np.clip((slope - .73)*1.31, 0, 1)**3
    # Keep a few pools of calm water where the dark bottom can show through.
    gleam = np.clip(.77 - .32*low + .13*wind, .35, 1.1)
    sky = .10 + .14*sky + .057*wind + .10*slope + .063*low
    maps = _maps(.43*ripples, 63 + 13*wind + 10*chop, np.full_like(x, 254))
    distance = np.hypot((x-496)/496, (y-240)/240)
    bank = np.clip((distance - .44)*1.36 + .13*wind + .10*chop + .08*low, 0, 1)
    bed = _grain('lake_bed', x.shape) + .34*_grain('beach_height', x.shape)
    # Pollen gathers in torn rafts, broken up by the same wind that drives the highlights.
    scum = (_noise(rng, x.shape, 12, 8) + .65*_noise(rng, x.shape, 44, 35)
            + .52*_noise(rng, x.shape, 137, 89) + .41*bed + .29*ripples)
    pollen = np.clip((scum + bank*1.52 - 2.55)*1.75, 0, 1)
    return (sky, gleam*glints, bank, bed, pollen), maps


def _ice(rng):
    """Stress fractures, buried air and frost above the blue-green ice."""
    w, h = 992, 480
    y, x = np.indices((h, w))
    ice = _grain('ice', x.shape)
    frost = _noise(rng, x.shape, 7, 5) + .37*_noise(rng, x.shape, 22, 16)
    pressure = _joints(rng, x/178 + .007*ice + .051*frost,
                       y/177 + .006*ice + .047*_noise(rng, x.shape, 14, 8))
    # Alternating clear and snow-filled portions along the large cracks.
    seam = np.exp(-65*pressure) * np.clip(.95 + .37*frost, .17, 1.4)
    detail = Image.new('L', (w, h))
    draw = ImageDraw.Draw(detail)
    for _ in range(34):
        a = rng.uniform(-np.pi, np.pi)
        start = rng.uniform((0, 0), (w, h))
        for j in range(rng.integers(2, 8)):
            a += rng.normal(0, .28)
            end = start + rng.uniform(11, 51)*np.array([np.cos(a), np.sin(a)])
            draw.line([tuple(start), tuple(end)], int(rng.uniform(94, 241)), 2 if not j else 1)
            start = end
    for _ in range(112):
        center = rng.uniform((0, 0), (w, h))
        for j in range(7):
            u, v = center + rng.normal(0, 5, 2)
            r = rng.uniform(.25, 2.1)
            draw.ellipse((u-r, v-r, u+r, v+r), int(rng.uniform(51, 147)))
    chips = np.asarray(detail.filter(ImageFilter.GaussianBlur(.52)), float)/255
    powder = np.clip((frost + .63*ice - .61)*.73, 0, 1)
    value = (.29 + .095*frost + .21*ice + .31*powder + 1.45*seam
             - np.roll(seam, 3, axis=0)*.95 + .58*chips)
    maps = _maps(.28*ice + .45*powder - .91*seam - .25*chips,
                 87 + 109*powder + 33*ice + 42*seam, 252 - 27*seam)
    return value, maps


def _maps(height, roughness, occlusion):
    dy, dx = np.gradient(height)
    normal = np.stack((-dx, dy, np.ones_like(dx)), axis=2)
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    orm = np.stack((occlusion, roughness, np.zeros_like(dx)), axis=2)
    return 127.5 * (1 + normal), orm


def materials(out: Path):
    """Each strip has a 16 px gutter, preserving four pixels after light reduction."""
    out.mkdir(parents=True, exist_ok=True)
    rng = np.random.default_rng(81462)
    stone, bank, rock_maps, bank_maps = _land(rng)
    (sky, glints, edge, bed, pollen), water_maps = _water(rng)
    ice, ice_maps = _ice(rng)

    def save(name, *strips):
        atlas = np.vstack([np.pad(strip, ((16, 16), (16, 16), (0, 0)), mode='edge') for strip in strips])
        Image.fromarray(atlas.round().clip(0, 255).astype('u1')).save(out / (name + '.png'))

    for key, palette in PALETTES.items():
        silt, gravel, water, light = (np.array(list(bytes.fromhex(c)), float) for c in palette)
        shore = silt + (gravel - silt)*bank
        if key == 'cold':
            surface = water + (light - water)*ice[..., None]
        else:
            clarity = {'spring': .66, 'dry': .53, 'green': .39, 'deep': .17}.get(key, .29)
            reflection = sky + clarity*edge*(.47 + .24*bed)
            surface = water + (light - water)*reflection[..., None]
            if key in ('wet', 'green', 'dead', 'moor'):
                growth = {'wet': .81, 'green': .37, 'dead': .51, 'moor': .22}[key]
                debris = [169, 118, 72] if key == 'dead' else [144, 153, 74]
                surface += (debris - surface) * (pollen*growth)[..., None]
            sparkle = {'wet': .23, 'dead': .17, 'spring': .32, 'deep': .51}.get(key, .43)
            surface += np.array([139, 151, 156])*glints[..., None]*sparkle
        save('lake_' + key, np.repeat(stone, 3, axis=2), shore, surface)
    for prefix, surface_maps in [('pool', water_maps), ('pool_ice', ice_maps)]:
        for name, strips in zip(('normal', 'orm'), zip(rock_maps, bank_maps, surface_maps)):
            save(prefix + '_' + name, *strips)
