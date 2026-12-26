"""Ground, broken strata, wind deposits and a recessed channel for eroded landforms."""
import numpy as np
from PIL import Image

from crag_materials import PALETTES, _grain, _packed


SOIL = {
    'green': 'grass', 'wet': 'swamp', 'moor': 'tundra', 'deep': 'subterranean',
    'cold': 'snow', 'dry': 'sand', 'dead': 'wasteland', 'fire': 'lava',
}


def materials(out):
    out.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(81465)
    y, x = np.indices((512, 512))

    def noise(w, h=None):
        samples = rng.standard_normal((h or w, w)).astype('f')
        return np.asarray(Image.fromarray(samples).resize((512, 512), Image.Resampling.BICUBIC), float)

    def save(name, parts):
        data = np.vstack((np.hstack(parts[:2]), np.hstack(parts[2:])))
        Image.fromarray(data.round().clip(0, 255).astype('u1')).save(out / f'drift_{name}.png')

    def terrain(name):
        return _grain('textures/terrain/' + name + '.png')

    beds, dust, soil = terrain('cliff'), terrain('rocky_ground'), terrain('dirt')
    folds, stain, grit = noise(6), noise(23), noise(123)
    fine = rng.normal(size=x.shape)
    talus = .54*dust + .27*soil + .31*stain + .2*grit + .08*fine
    along = y + .17*x + 19*folds + 1.6*stain
    ledges = beds[along.astype(int) % 512, (x + 8*stain).astype(int) % 512]
    joints = np.exp(-14*abs(noise(13, 6) + .21*stain + .044*grit + .019*dust))
    face = .68*ledges + .28*soil + .22*stain + .18*grit - 1.8*joints
    top = .42*soil + .23*stain + .17*grit + .18*dust
    wave = y/4.7 + 1.48*noise(4, 8) + .41*noise(7, 17) + .07*grit
    ripples = .7*np.sin(wave) + .21*np.sin(2*wave+.8)

    # The channel runs along U. Cover the hotter centre in rafts of cooling crust.
    # A black border around the quadrant prevents emission leaking through the mips.
    offset = y - 256 + 39*noise(7, 2) + 10*stain
    warm = np.exp(-np.square(offset/136))
    fissure = noise(24, 9) + .22*grit + .16*stain
    cracks = np.exp(-4.3*abs(fissure))
    core = np.clip(warm*(.68 + .23*stain + .06*grit) + .55*cracks - .29, 0, 1)
    core *= np.clip((np.minimum.reduce([x, y, 511-x, 511-y])-12)/16, 0, 1)
    molten = np.stack((core**.65, core**1.45*.39, core**2*.075), axis=-1)
    bed = .72*ledges + .3*dust + .16*grit - .64*cracks
    maps = (
        _packed(.47*talus, 221+11*talus, 242+11*talus),
        _packed(.58*face, 197+12*soil+21*joints, 242+15*face-38*joints),
        _packed(.32*top, 208+14*stain, 246+10*top),
        _packed(.35*bed, 171+22*stain, 225+14*bed),
    )
    for channel, parts in zip(('normal', 'orm'), zip(*maps)):
        save(channel, parts)
    black = np.zeros_like(molten)
    # A single small mask is used at every preset, including the light texture set.
    emission = np.vstack((np.hstack((black, black)), np.hstack((black, molten))))
    Image.fromarray((255*emission).round().astype('u1')).resize(
        (256, 256), Image.Resampling.BOX).save(out/'drift_emission.png')

    for name, ground in SOIL.items():
        base, rock, cap, oxide = (np.array(list(bytes.fromhex(c)), float) for c in PALETTES[name])
        wear = np.clip(.25-.24*folds+.21*stain+.15*grit, 0, 1)[..., None]
        patina = np.clip(.24+.27*stain+.16*folds+.16*joints, 0, .8)[..., None]
        earth = (base + (oxide-base)*wear*.57)*(1+.23*talus[..., None])
        wall = (rock + (oxide-rock)*patina)*(1+.25*face[..., None])
        grain = terrain(ground)
        coating = (cap + (base-cap)*wear*.76)*(1+(.145*grain+.13*top)[..., None])
        if name == 'dry':
            coating = (cap - wear*[17, 26, 34])*(1+(.104*ripples+.069*grain+.043*top)[..., None])
        elif name == 'cold':
            coating = (cap - wear*[46, 37, 29])*(1+(.081*grain+.048*top)[..., None])
        channel = (.22*base+.14*rock)*(1+.27*bed[..., None])
        if name == 'fire':
            channel += molten * [216, 169, 102]
        save(name, (earth, wall, coating, channel))
