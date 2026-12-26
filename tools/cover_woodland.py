"""Woodland ground cover. Keep the four existing UV islands and vertex tints."""
from functools import lru_cache

import numpy as np
from PIL import Image

from pool_materials import _noise
from scenery_parts import models
from timber_finishes import _layers


WOODLAND = 'clutter_bramble_runner_woodland_albedo'
BIRCH = 'clutter_broken_birch_woodland_albedo'
STEMS = frozenset((WOODLAND, BIRCH))
TILE = 256


def _tone(field, mean, spread):
    """Match the original grayscale tile's mean and contrast after highlight clipping."""
    for _ in range(5):
        field = np.clip(mean + spread*(field-field.mean())/field.std(), 0, 255)
    return field


def _normal(height):
    # glTF tangents point in increasing U. Image rows advance down the sheet.
    dy, dx = np.gradient(height)
    n = np.stack((-dx, dy, np.ones_like(dx)), axis=2)
    return 127.5*(1+n/np.linalg.norm(n, axis=2, keepdims=True))


def _paper_bark():
    """Circumferential lenticels cut through curled layers of pale birch bark."""
    rng = np.random.default_rng(86439)
    y, x = np.indices((TILE, TILE), float)
    with Image.open(models/'textures/tree_silver_birch_bark_albedo.png') as source:
        bark = np.asarray(source.convert('L').resize(x.shape, Image.Resampling.LANCZOS), float)
    bark = np.clip((bark-bark.mean())/bark.std(), -3, 3)
    broad = _noise(rng, x.shape, 7, 9)
    fibre = _noise(rng, x.shape, 11, 122)
    pores = rng.normal(0, 1, x.shape)
    scar = np.zeros_like(x)
    for _ in range(78):
        u, v = rng.uniform(0, TILE, 2)
        dx = (x-u)/rng.uniform(4, 33)
        dy = (y-v+rng.uniform(-1.9, 1.9)*dx+.65*broad+.19*fibre)/rng.uniform(.57, 2.73)
        mask = np.clip((1-dx**2-np.abs(dy)+.14*pores)*2.1, 0, 1)
        scar = np.maximum(scar, mask)
    # A thin raised lip with a sliver of shadow underneath the shedding skin.
    curl = np.sin(.015*x+.32*y+.81*broad+.15*pores)
    peel = np.clip(.9-.42*broad-.23*fibre, 0, 1)*np.exp(-5*np.abs(curl))
    fold = peel-.74*np.roll(peel, 2, axis=0)
    stain = 22*bark+9*fibre+13*broad+4*pores+34*fold-131*scar
    colour = _tone(stain, 218.5, 46.7)
    relief = .14*bark+.13*fibre+.048*pores+.48*fold-1.11*scar
    return colour, _normal(relief)


def _caps():
    """Mottled skins and radial folds. White tufts on red caps are already geometry."""
    rng = np.random.default_rng(871991)
    y, x = np.indices((TILE, TILE), float) + .5
    x, y = (x-128)/118, (y-128)/118
    growth = _noise(rng, x.shape, 7, 8)
    rough = _noise(rng, x.shape, 38, 42)
    pores = rng.normal(0, 1, x.shape)
    radius = np.hypot(x, y)
    angle = np.arctan2(y, x)
    edge = np.clip(2*(radius-.37), 0, 1)
    gills = np.cos(61*angle+1.3*growth+.31*rough)
    strata = np.sin(32*radius+.84*growth+2*np.sin(3*angle)+.29*rough)
    grain = (.46*strata+.41*gills+.34*np.sin(114*angle+.9*growth))*edge
    scales = np.clip(rough+.48*growth+.27*pores-1, 0, 1)
    # Caps, shelf fungi and trailing vine stems share this quarter. Reserve
    # their colour for the mesh. Keep the centre continuous across stem UVs.
    age = 19*growth+7*rough+4*pores+32*grain+23*scales-17*np.exp(-6*radius**2)
    relief = .21*growth+.12*rough+.039*pores+.31*grain+.23*scales
    return _tone(age, 215.5, 26.4), _normal(relief)


def _leaves(foliage):
    """A continuous midrib suits the narrow blades. The lobed leaves share one UV hub."""
    rng = np.random.default_rng(763)
    y, x = np.indices((TILE, TILE), float)+.5
    drift = _noise(rng, x.shape, 9, 10)
    pores = _noise(rng, x.shape, 66, 73)
    # The midpoint of the maple and vine fan lies at (.75, .204) in atlas UV.
    # Secondary veins spread from the spine toward the triangular margins.
    d = abs(x-TILE/2+1.17*drift+.28*pores)
    spine = np.exp(-.32*d)
    flow = y-d*.56+.002*d*d+2*drift+.34*pores
    ribs = np.exp(-3.3*abs(np.sin(np.pi*flow/21.5)))*np.exp(-d/85)
    scars = np.clip(.25*drift+.53*pores-.53, 0, 1)
    veins = spine+.56*ribs
    age = .53*foliage+67*veins+13*drift+7*pores-43*scars
    relief = .009*foliage+.87*veins+.061*pores-.36*scars
    return _tone(age, 192, 23.7), _normal(relief)


def _end_grain(fine):
    """Broader bands survive the small circular faces of the stump and sawn rounds."""
    rng = np.random.default_rng(2831)
    y, x = np.indices((TILE, TILE), float)+.5
    u, v = (x-128)/235, (y-128)/235
    grain = _noise(rng, x.shape, 74, 77)
    age = _noise(rng, x.shape, 9, 8)
    radius = np.hypot(u-.018, v+.027)
    angle = np.arctan2(v+.027, u-.018)
    ring = radius*(1+.029*np.cos(3*angle)+.016*np.sin(7*angle))+.004*age+.001*grain
    phase = 17*ring+.15*np.sin(31*ring)+.065*np.cos(72*ring)
    bands = np.exp(-2.8*abs(np.sin(np.pi*phase)))
    colour = .31*fine + 6*age + 4*grain - 90*bands
    return _tone(colour, 211.5, 26.5), _normal(.006*fine+.06*grain-.52*bands)


@lru_cache(maxsize=1)
def _woodland():
    """Reuse the timber block, cut ends and five-lobed leaf at 2× supersampling."""
    def sample(field):
        image = Image.fromarray(field.astype('f'))
        return np.asarray(image.resize((TILE, TILE), Image.Resampling.LANCZOS), float)

    bark, leaf, ends, _ = _layers()

    def wood(tile, mean, spread):
        colour, normal, _ = tile
        # Keep the breakup of the timber relief on stems and fibres,
        # without multiplying a bark hue into the yellow mushroom stems.
        tone = _tone(sample(colour.mean(axis=2)), mean, spread)
        n = np.stack([sample(c) for c in normal.transpose(2, 0, 1)], axis=2)/127.5-1
        n /= np.maximum(1e-8, np.linalg.norm(n, axis=2, keepdims=True))
        return tone, 127.5*(1+n)

    return (wood(bark, 169.4, 47.5), _leaves(sample(leaf[0].mean(axis=2))),
            _end_grain(sample(ends[0].mean(axis=2))), _caps())


def paint(stem):
    """Return full-resolution base colour and tangent normals for one source stem."""
    if stem not in STEMS:
        raise ValueError(f'Unknown woodland cover atlas {stem}')
    bark, leaves, ends, caps = _woodland()
    if stem == BIRCH:
        bark = _paper_bark()

    def sheet(parts):
        # The quadrant boundaries coincide with mip texel boundaries. Some
        # wood chips cross between the two wood regions in the left column.
        pixels = np.vstack((np.hstack(parts[:2]), np.hstack(parts[2:])))
        return Image.fromarray(np.clip(pixels.round(), 0, 255).astype('u1')).convert('RGB')

    colour, normal = zip(bark, leaves, ends, caps)
    return sheet(colour), sheet(normal)
