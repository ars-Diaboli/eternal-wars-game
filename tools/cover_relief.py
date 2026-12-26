"""High-preset surfaces for the thirty scatter pieces mapped by cover_materials."""
from functools import cache
from io import BytesIO
from math import tau

import numpy as np
from PIL import Image

import cover_materials as cover
from crag_materials import ASSETS, _grain
from landmark_finishes import _noise


SIZE = 512
KEYS = {cover.filename(key).removesuffix(".png"): key for key in cover.SURFACES}


@cache
def _grades():
    """Retain the colour calibration under the vertex tint, independent of installed tiers."""
    result = {}
    for key, data in cover.textures(ASSETS / "models"):
        with Image.open(BytesIO(data)) as original:
            result[key] = np.asarray(original).mean(axis=(0, 1))
    return result


def _colour(value, stain, dye):
    return value[..., None]+stain[..., None]*dye


def _wood(sand):
    # U runs along the branch. Bleaching follows the long fibres. The
    # low-frequency wood stain is shared with the object kit.
    bark = _grain("models/objects/textures/object_wood.png")
    noise = _noise(4791, SIZE)
    y, x = np.indices(bark.shape)
    bend = y + 2.8*noise(4, 8) + .61*noise(16, 32)
    rows = bend.round().astype(int) % SIZE
    fibres = noise(8, 256)[rows, x]
    furrow = np.maximum(0, -bark-.95)
    split = np.exp(-14*abs(noise(4, 64)[rows, x]+.095*fibres+.054*sand))
    grooves = .47*bark + .29*fibres - .68*split - .68*furrow
    colour = _colour(203+28*bark+7*sand+12*fibres-33*furrow-32*split, bark, [-4, 1, 8])
    return colour, grooves+.095*sand


def _shell(sand, mud):
    # Preserve the hinge, flare, eleven ribs and nine growth stops of the
    # radial projection. The old samples lie between pairs of new texel centres.
    v, u = (np.indices(sand.shape)-.5)/SIZE
    rib = tau*(11*u+.045*np.sin(7*v)+.006*mud)
    band = tau*(9*v+.08*np.sin(18*u)+.011*sand)
    rust = np.maximum(0, -np.cos(band)-.55)*(1+np.sin(12*u+3*v))
    ribs = np.cos(rib)+.39*np.cos(3*rib)
    lip = np.cos(4*band)+.43*np.cos(8*band+.31*mud)
    striae = np.cos(9*rib+1.5*np.sin(band)+.29*sand)
    shell = 198+21*v+19*ribs+8*lip+6*striae+6*sand-41*rust
    height = 1.53*ribs+.26*lip+.12*striae+.064*sand-.26*rust
    return _colour(shell, rust, [15, -12, -32]), height


def _frozen(key, chalk, sand):
    if key == "snow":
        snow = _grain("textures/terrain/snow.png")
        melt = np.maximum(0, -.52*snow-.50*chalk-.25)
        # Exposed rims crust over. The hollows underneath remain cool.
        crust = np.exp(-4.2*abs(.52*snow+.50*chalk+.25))
        snowpack = 217+12*snow+6*sand+9*chalk-22*melt+8*crust
        return _colour(snowpack, melt, [-25, -5, 9]), .39*snow+.11*sand-.62*melt+.18*crust
    ice = _grain("textures/terrain/ice.png")
    fissure = np.maximum(0, -chalk-1)
    bubbles = np.maximum(0, .61*sand+.35*ice-1.09)
    frost = 209+21*ice+6*sand-44*fissure+28*bubbles
    return _colour(frost, ice, [8, 2, -4]), .27*ice-.53*fissure+.23*bubbles+.058*sand


def _rock(key, basalt, chalk, sand, mud):
    # The same fractures are carried by the colour and the relief. Keep
    # polished flint smoother than the surrounding chalk, clods and scoria.
    rough = np.maximum(0, -basalt-.72)
    cracks = np.maximum(0, -chalk-.97)
    if key == "scoria":
        lava = _grain("textures/terrain/lava.png")
        pores = np.maximum(0, -.75*mud-.55*sand-.4)
        slag = 198+33*lava+19*basalt-56*pores
        return _colour(slag, lava, [12, -1, -7]), .52*lava+.21*basalt-.81*pores-.22*rough
    if key == "flint":
        chips = 195+25*basalt+19*chalk+8*sand-13*rough
        return _colour(chips, chalk, [-6, -1, 5]), .21*basalt+.14*chalk-.24*rough-.27*cracks
    if key == "stone":
        grain = 208+22*chalk+10*sand-14*cracks
        return _colour(grain, basalt, [8, 2, -8]), .35*chalk+.12*sand-.42*cracks+.089*basalt
    if key == "loam":
        clay = 201+20*mud+9*sand+19*basalt-16*rough
        return _colour(clay, mud, [9, 1, -10]), .37*mud+.14*sand+.26*basalt-.44*rough
    assert key == "lichen"
    lichen = _grain("textures/terrain/rock.png")
    growth = np.clip(.65*lichen+.25*mud+.12, 0, 1)
    # Lichen stands proud of the stone despite the darker, green stain.
    edge = 4*growth*(1-growth)
    stone = 210+18*basalt+8*sand+8*edge-13*rough
    return _colour(stone, growth, [-40, -8, -91]), .35*basalt+.13*sand+.56*growth-.32*rough


def _surface(key):
    sand = _grain("textures/terrain/beach.png")
    if key == "driftwood":
        return _wood(sand)
    mud = _grain("textures/terrain/dirt.png")
    if key == "shell":
        return _shell(sand, mud)
    chalk = _grain("models/nature/textures/obstacle_chalk_scree_rock_albedo.png")
    if key in ("snow", "frost"):
        return _frozen(key, chalk, sand)
    basalt = _grain("models/nature/textures/obstacle_basalt_fall_rock_albedo.png")
    return _rock(key, basalt, chalk, sand, mud)


def _normal(height):
    # Godot expects tangent-space +Y up, the image rows increase downwards.
    dy, dx = np.gradient(height)
    n = np.stack((-dx, dy, np.ones_like(height)), axis=-1)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n+1)*127.5).round().astype("u1"))


def paint(stem):
    """Return a native RGB albedo and tangent normal for a cover_*_albedo stem."""
    if stem not in KEYS:
        raise ValueError(f"Unknown scatter finish: {stem}")
    key = KEYS[stem]
    colour, relief = _surface(key)
    target = _grades()[key]
    # Match the three channel means after clipping. No low-tier texels enter
    # the new paint. This also keeps differently tinted users of a sheet stable.
    for _ in range(3):
        colour += target-colour.clip(0, 255).mean(axis=(0, 1))
    return Image.fromarray(colour.round().clip(0, 255).astype("u1")), _normal(relief)
