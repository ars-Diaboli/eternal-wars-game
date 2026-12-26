"""Terrain-specific colour and shared surface relief for formations and old masonry."""
from pathlib import Path

import numpy as np
from PIL import Image


ASSETS = Path(__file__).resolve().parents[1] / 'src/Godot/EternalWars.Godot.Assets'

# Talus, exposed stone, the upper weathering layer and the colour in damp joints.
# The timber quarter keeps its own grain and colour even on snow or volcanic rock.
PALETTES = {
    'green': ('827353', 'a3967f', '7c824d', '5c633d'),
    'moor':  ('786756', '968878', '9c7347', '654732'),
    'dry':   ('b68b58', 'c29b70', 'ddbd85', '934f2d'),
    'cold':  ('a9b5b8', '74818a', 'e4eff4', '485567'),
    'wet':   ('665d47', '877d64', '69723f', '425035'),
    'dead':  ('725f54', '887871', 'a79482', '65392e'),
    'fire':  ('624740', '72635f', '994c31', '502a22'),
    'deep':  ('625856', '817b86', 'a39ba8', '4b4b55'),
    'deep_crystals': ('554f50', '718188', 'a0c1ba', '4e595f'),
    'fire_crystals': ('57463e', '855d50', 'd39968', '482e29'),
}


def _grain(source):
    with Image.open(ASSETS / source) as image:
        values = np.asarray(image.convert('L').resize((512, 512), Image.Resampling.LANCZOS), float)
    return (values-values.mean()) / max(1, values.std())


def _packed(height, roughness, shade):
    dy, dx = np.gradient(height)
    n = np.stack([-dx, dy, np.ones_like(dx)], axis=2)
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return (1+n)*127.5, np.stack([shade, roughness, np.zeros_like(height)], axis=2)


def materials(out):
    """Build four equal charts. Leave a margin inside each UV quadrant on the mesh."""
    out.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(81527)
    z, x = np.indices((512, 512))

    def noise(across, down=None):
        samples = rng.standard_normal((down or across, across)).astype('f')
        return np.asarray(Image.fromarray(samples).resize((512, 512), Image.Resampling.BICUBIC), float)

    cliff = _grain('textures/terrain/cliff.png')
    rock = _grain('textures/terrain/rock.png')
    gravel = _grain('textures/terrain/rocky_ground.png')
    frost = _grain('textures/terrain/snow.png')
    grain = _grain('models/objects/textures/object_quarry_grain.png')
    dust = rng.normal(size=x.shape)
    folds, stain, grit = noise(6), noise(22), noise(96)
    # Bend the courses with the strata, then cut them with less frequent steep joints.
    # A second scale of grit keeps narrow blocks and small fragments legible.
    offset = z + 15*folds + 3*stain + .19*x
    beds = cliff[offset.astype(int) % 512, (x + 7*stain).astype(int) % 512]
    faults = np.exp(-14*abs(noise(13, 5) + .24*stain + .063*grit + .034*rock))
    exposed = .68*beds + .34*rock + .16*folds + .18*grit - 1.65*faults
    sediment = .69*gravel + .37*rock + .33*stain + .21*grit + .14*dust
    deposits = .54*frost + .24*stain + .18*rock + .13*grit + .07*dust
    timber = .61*grain + .31*noise(9, 235) + .26*grit + .27*stain
    splits = np.exp(-19*abs(noise(6, 51) + .08*noise(27, 154)))
    timber -= 1.8*splits
    wood = (1+.24*timber[..., None]) * [110, 82, 61] + (9*folds)[..., None]
    maps = (
        _packed(.44*sediment, 215+13*sediment, 239+16*sediment),
        _packed(.57*exposed, 192+16*rock+16*faults, 242+15*exposed-44*faults),
        _packed(.37*deposits, 179+18*stain, 248+9*deposits),
        _packed(.36*timber, 211+13*timber, 239+11*timber-47*splits),
    )

    def save(name, parts):
        chart = np.vstack([np.hstack(parts[:2]), np.hstack(parts[2:])])
        Image.fromarray(chart.round().clip(0, 255).astype('u1')).save(out / ('crag_'+name+'.png'))

    for name, channels in PALETTES.items():
        soil, face, cap, oxide = (np.array(list(bytes.fromhex(c)), float) for c in channels)
        patch = np.clip(.25-.32*folds+.18*grit+.18*stain, 0, 1)[..., None]
        bank = (soil + (oxide-soil)*patch*.64)*(1+.23*sediment[..., None])
        seam = np.clip(.19+.23*stain+.18*folds+.23*faults, 0, .8)[..., None]
        stone = (face + (oxide-face)*seam)*(1+.235*exposed[..., None])
        cover = (cap + (face-cap)*patch*.52)*(1+.175*deposits[..., None])
        if name == 'cold':
            # Thin, blue ice shows through the wind-scoured snow between the drifts.
            cover = (cap - patch*[53, 38, 29])*(1+.097*deposits[..., None])
        save(name, (bank, stone, cover, wood))
    for name, charts in zip(('normal', 'orm'), zip(*maps)):
        save(name, charts)
