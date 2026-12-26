"""Bake the shared landmark finishes. Run python tools/landmark_finishes.py <staging-root>.

The mesh chooses the UV layout, the terrain variant chooses its colour. A family
shares one normal and one occlusion/roughness map across all its colourways.
"""
import argparse
from pathlib import Path

import numpy as np
from PIL import Image

from crag_materials import ASSETS, _grain, _packed


# Keys are placement finishes, not mesh names. Never overwrite the setpiece
# maps used by bedrock or the separate four-quadrant crag material.
FINISHES = {
    'adit': ('adit_coal', 'adit_rust', 'adit_slate'),
    'outcrop': ('outcrop_cold', 'outcrop_deep', 'outcrop_fire', 'outcrop_moor', 'outcrop_wet'),
    'wall': ('wall_cold', 'wall_dead', 'wall_fire', 'wall_moor', 'wall_wet'),
    'wave': ('wave_cooled', 'wave_ice', 'wave_molten'),
    'terrace': ('terrace_coal', 'terrace_deepwater', 'terrace_sulphur'),
    'spring_fire': ('spring_fire',),
}


def _save(folder, key, pixels):
    data = pixels.round().clip(0, 255).astype('u1')
    assert data.shape == (1024, 1024, 3)
    Image.fromarray(data).save(folder / (key+'.png'), compress_level=4)


def _relief(folder, family, height, roughness, occlusion):
    # The unbounded wave, shelf and scree projections wrap across the image.
    # Carry the slope across the repeat as well as the albedo.
    normal, orm = _packed(*(np.pad(ch, 1, mode='wrap') for ch in (height, roughness, occlusion)))
    _save(folder, family+'_normal', normal[1:-1, 1:-1])
    _save(folder, family+'_orm', orm[1:-1, 1:-1])


def _terrain(key):
    # Source terrain is already seamless at 1024. Keep a fixed input chain,
    # including when the published landmark PNGs have been replaced.
    with Image.open(ASSETS/'textures/terrain'/(key+'.png')) as image:
        values = np.asarray(image.convert('L'), dtype='f')
    return (values-values.mean()) / max(1, values.std())


def _noise(seed, size=1024):
    rng = np.random.default_rng(seed)

    def field(w, h=None):
        # The two extra source texels cover the support of the cubic filter.
        h = h or w
        sx, sy = size//w, size//h
        assert sx*w == sy*h == size
        samples = rng.standard_normal((h, w)).astype('f')
        if sx == sy == 1:
            return samples
        block = Image.fromarray(np.pad(samples, 2, mode='wrap'))
        return np.asarray(block.resize((size, size), Image.Resampling.BICUBIC,
                                       box=(2, 2, w+2, h+2)))
    return field


def _mix(a, b, weight):
    t = weight[..., None].clip(0, 1)
    return (1-t)*a + t*b


def _stone_atlas(folder, family):
    from landmarks import ROCK_PALETTES

    # Quadrants match the chart assignments in landmarks.build. The lower
    # left also covers the upper weathering layer on fault and pressure ridge.
    mining = family == 'adit'
    noise = _noise(43290 if mining else 19584, 512)
    dirt = _grain('textures/terrain/rocky_ground.png')
    stone = _grain('textures/terrain/coal_mine.png' if mining else 'textures/terrain/rock.png')
    wood = _grain('models/objects/textures/object_quarry_grain.png')
    warp, mottling, grit, pores = noise(4), noise(16), noise(128), noise(512)
    z, x = np.indices((512, 512))

    bank = .73*dirt+.36*mottling+.26*noise(64)+.22*warp+.11*pores
    shear = z+.29*x+19*warp+6*mottling+1.6*grit
    beds = noise(8, 64)[shear.astype(int) % 512, x]
    cracks = np.exp(-15*abs(noise(8, 4)+.31*mottling+.08*grit+.015*pores))
    seam = np.exp(-12*abs(beds+.06*grit))
    cliff = .56*stone+.38*beds+.24*warp+.19*grit+.17*pores-1.83*cracks-.82*seam
    inclusions = .44*dirt+.35*stone+.31*noise(32)+.28*mottling+.19*pores-.85*cracks
    veins = np.clip(.51+.45*noise(8)+.33*mottling+.21*grit, 0, 1)

    # These three meshes have posts in several orientations and no beam-
    # local UVs. Fissures vary across and along the timber to break long bands.
    fibres = noise(8, 256)
    checks = np.exp(-17*abs(noise(4, 32)+.18*noise(32, 64)+.08*fibres))
    split = np.exp(-16*abs(noise(64, 8)+.29*mottling+.08*grit))
    grain = .53*wood+.42*fibres+.33*mottling+.17*grit+.15*pores-1.65*checks-.83*split

    def sheet(charts):
        return np.vstack((np.hstack(charts[:2]), np.hstack(charts[2:])))

    maps = (
        _packed(.58*bank, 219+11*bank, 241+14*bank),
        _packed(.57*cliff, (166 if mining else 185)+21*stone+24*cracks, 244+13*cliff-54*cracks),
        _packed(.37*inclusions, 156+28*veins, 249+12*inclusions-21*cracks),
        _packed(.45*grain, 206+14*grain, 244+12*grain-39*checks-21*split),
    )
    for suffix, charts in zip(('normal', 'orm'), zip(*maps)):
        _save(folder, family+'_'+suffix, sheet(charts))
    for key in FINISHES[family]:
        soil, face, mineral, bark = (np.array(list(bytes.fromhex(value)), dtype='f')
                                     for value in ROCK_PALETTES[key].split())
        # Preserve the slag, rust, frost or bog tint all the way down the
        # mip chain. A faint mineral fringe catches the edges of bedding.
        stain = .026+.127*veins**3+.24*seam
        granite = _mix(face, mineral, stain)*(1+.233*cliff[..., None])
        debris = _mix(soil, face, .24*veins)*(1+.245*bank[..., None])
        # Adit colours also dress broad horizontal stone faces on anthracite
        # fins and coal seams. Expose bright mineral in streaks there.
        blend = .86-.59*veins-.19*seam if mining else .19*(1-veins)
        flecks = _mix(mineral, face, blend)*(1+.183*inclusions[..., None])
        ash = _mix(bark, [137, 121, 105], .23*veins)*(1+.255*grain[..., None])
        if key == 'outcrop_cold':
            debris = _mix(debris, [144, 156, 162], .169+.23*veins)
            ash = _mix(ash, [161, 168, 172], .28*veins**2)
        _save(folder, key, sheet((debris, granite, flecks, ash)))


def _scree(folder):
    from landscapes import BIOMES, rgb

    # Despite their legacy wall_* names these are continuous rock projections
    # on sedge banks, talus, basalt flows and drifts. Walls use crag_* instead.
    noise = _noise(49835)
    ground, flint = _terrain('rocky_ground'), _terrain('rock')
    root, patch, grain = noise(8), noise(32), noise(128)
    moss = .335*root+.298*patch+.206*grain+.119*flint
    splits = np.exp(-18*abs(noise(8, 16)+.31*patch+.063*grain+.021*ground))
    chip = .47*flint+.39*ground+.34*patch+.247*root+.203*grain-.97*splits
    relief = .59*chip+.16*noise(1024)-.73*splits
    _relief(folder, 'wall', relief, 202+15*chip+18*moss, 244+16*chip-48*splits)

    for key in FINISHES['wall']:
        biome = key.removeprefix('wall_')
        _, base, light, growth, *_ = (np.array(rgb(code), dtype='f') for code in BIOMES[biome][1].split())
        coat = base*.66+light*.34
        if biome in ('wet', 'moor'):
            coat = _mix(coat, growth, .53*np.maximum(0, moss-.22))
        elif biome == 'cold':
            coat = _mix(coat, light, .19+.41*moss)
        else:
            coat = _mix(coat, base, .317*moss)
        _save(folder, key, coat*(1+.211*chip[..., None]))


def _flow(folder):
    from landmarks import WAVES
    from landscapes import rgb

    # Folding, curling crust changes scale from one side of the flow to
    # the other. The same fissures carry oxidised edges, frost or molten seams.
    noise = _noise(70451)
    z, x = np.indices((1024, 1024), dtype='f')
    body = _terrain('lava')
    f, grain, grit = noise(8), noise(64), noise(256)
    pitch = (2*np.pi/1024)*(x+3*z)+2.73*noise(4)+.88*f+.172*noise(32)+.044*grain
    bands = np.sin(pitch)+.39*np.sin(3*pitch+.92*f)+.28*grain
    seam = np.exp(-8*abs(np.cos(pitch)+.185*grain+.038*grit+.022*body))
    tears = np.exp(-25*abs(noise(16)+.32*grain+.084*grit))
    crust = .42*body+.39*bands+.31*f+.18*grit+.084*noise(1024)
    _relief(folder, 'wave', .55*crust+.54*bands-1.11*seam-.64*tears,
            161+18*crust+13*f-44*seam, 249+11*crust-26*tears-24*seam)
    for name, palette in WAVES.values():
        dark, mid, light = (np.array(rgb(code), dtype='f') for code in palette.split())
        surface = _mix(dark, mid, .56+.255*bands+.127*f+.091*grain)*(1+.164*crust[..., None])
        if name == 'molten':
            hot = .96*seam+.36*tears+.042*np.maximum(0, body)
        else:
            hot = .64*seam+.27*tears
        _save(folder, 'wave_'+name, _mix(surface, light, hot))


def _shelves(folder):
    noise = _noise(61231)
    rock = _terrain('rock')
    coal = _terrain('coal_mine')
    coarse, middle, fine = noise(4), noise(32), noise(256)
    seam = noise(16, 8)+.43*middle+.118*fine+.119*rock
    veins = np.exp(-6.9*abs(seam))
    crystals = np.clip(.55+.55*middle+.25*fine+.23*coarse+.21*rock, 0, 1)
    deposit = veins*(.54+.83*crystals)+np.maximum(.62*coarse+.21*middle-.93, 0)
    bed = .43*rock+.34*coal+.29*coarse+.28*noise(16)+.22*middle+.17*fine+.09*noise(1024)
    _relief(folder, 'terrace', .68*bed+.78*deposit-.58*veins, 208+18*bed-58*deposit,
            243+17*bed-29*veins)
    for key, base, mineral in (('sulphur', [113, 96, 82], [245, 199, 55]),
                               ('deepwater', [69, 62, 89], [69, 181, 186]),
                               ('coal', [48, 47, 57], [141, 146, 151])):
        surface = (1+.264*bed[..., None])*base
        _save(folder, 'terrace_'+key, _mix(surface, mineral, deposit*.89))


def _spring(folder):
    # The existing UVs project X at .32 per cell and Z at .14. Deposits
    # sample a single row at v=.51. Keep both sides of that row in the same
    # material and vary only along U, including in the lower mips.
    noise = _noise(108842)
    v, u = np.indices((1024, 1024), dtype='f')/1024
    x = (u-.5)/.32
    z = (v-.76)/.14
    coarse, middle, fine = noise(8, 4), noise(64, 32), noise(256, 128)
    grit = _terrain('rocky_ground')
    radius = np.hypot(x, z)
    distance = radius+.018*coarse+.012*middle+.006*fine
    sinter = np.exp(-11*abs(distance-.487))
    ripples = np.sin(76*np.hypot(x-.134, z+.076)+2*coarse+.46*middle)
    water = _mix([173, 64, 21], [255, 162, 46], .78+.21*coarse+.176*middle+.047*ripples)
    water = _mix(water, [247, 200, 104], sinter+.43*np.maximum(0, fine-1.42))
    wet = .04*ripples+.13*fine+.27*middle+.73*sinter

    bank = .55*grit+.39*_terrain('lava')+.31*middle+.28*coarse+.14*fine
    lip = np.hypot(x, (v-.23)/.14)
    bloom = np.exp(-6*abs(lip-.654+.054*middle+.018*fine))
    rock = _mix([89, 72, 81], [182, 127, 50], bloom*.74)*(1+.268*bank[..., None])
    ridge = slice(round(.51*1024), round(.51*1024)+1)
    crust = bank[ridge]+.54*middle[ridge]
    sulphur = _mix([127, 74, 34], [249, 215, 91], .562+.341*crust+.241*fine[ridge])
    body = np.where((v < .47)[..., None], rock, sulphur)
    _save(folder, 'spring_fire', np.where((v > .56)[..., None], water, body))
    height = np.where(v < .47, .77*bank+.54*bloom, np.where(v < .56, .61*crust, wet))
    roughness = np.where(v < .47, 219+11*bank-35*bloom, np.where(v < .56, 184+11*crust, 62+43*sinter))
    _relief(folder, 'spring_fire', height, roughness, 247+13*height)


def textures(folder, families=None):
    """Write all variants of each requested UV family into a textures directory."""
    folder.mkdir(exist_ok=True, parents=True)
    for family in FINISHES if families is None else families:
        if family in ('outcrop', 'adit'):
            _stone_atlas(folder, family)
        else:
            {'wall': _scree, 'wave': _flow, 'terrace': _shelves, 'spring_fire': _spring}[family](folder)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    args = parser.parse_args()
    textures(args.out/'textures')
