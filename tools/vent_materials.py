"""Lapilli, jointed basalt, charred wood and fissured melt for volcanic landmarks."""
import numpy as np
from PIL import Image

from crag_materials import _grain, _packed


def textures(folder):
    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(763414)
    y, x = np.indices((512, 512))

    def noise(w, h=None):
        grid = rng.normal(size=(h or w, w)).astype('f')
        return np.asarray(Image.fromarray(grid).resize(x.shape, Image.Resampling.BICUBIC), float)

    def joints(u, v):
        """Distances to the two closest crystal centres. Their difference vanishes along a joint."""
        cols, rows = np.floor(u).astype(int), np.floor(v).astype(int)
        offsets = rng.uniform(.11, .89, (32, 32, 2))
        near = far = np.full(x.shape, np.inf)
        for i in (-1, 0, 1):
            for j in (-1, 0, 1):
                a, b = cols+i, rows+j
                dx, dy = offsets[a % 32, b % 32].transpose(2, 0, 1)
                d = np.hypot(u-a-dx, v-b-dy)
                far = np.minimum(far, np.maximum(d, near))
                near = np.minimum(near, d)
        return far-near

    def colour(base, tone, accents, stain):
        return (base+stain[..., None]*accents)*np.maximum(.24, 1+tone[..., None])

    def save(name, parts, small=False):
        data = np.vstack((np.hstack(parts[:2]), np.hstack(parts[2:])))
        im = Image.fromarray(data.round().clip(0, 255).astype('u1'))
        if small:
            im = im.resize((256, 256), Image.Resampling.BOX)
        im.save(folder / ('vent_'+name+'.png'))

    cliff = _grain('textures/terrain/cliff.png')
    grit = _grain('textures/terrain/rocky_ground.png')
    oak = _grain('models/nature/textures/deadtree_charred_oak_wood_albedo.png')
    smoke, blot, fine = noise(5), noise(19), noise(99)
    warp = 12*noise(6)+4*blot+.83*fine
    grain = rng.normal(size=x.shape)
    ash = .61*grit + .29*blot + .24*fine + .16*grain
    talus = colour([92, 81, 76], .204*ash, [8, 4, 2], smoke)
    cut = joints((x+warp)/45, (y+8*smoke+1.7*blot)/74)
    seam = np.exp(-18*cut)
    layers = cliff[((y+.24*x+warp) % 512).astype(int), ((x+smoke*9) % 512).astype(int)]
    basalt = .57*layers+.32*grit+.18*blot+.14*fine-2.42*seam
    iron = np.clip(.51*noise(7)+.21*blot+.13*fine, 0, 1)
    rock = colour([125, 118, 116], .196*basalt, [22, -9, -18], iron)

    # Narrow splinters and cross-grain checks expose pale ash in a scorched trunk.
    bands = noise(6, 116)[((y+warp*.27) % 512).astype(int), x]
    cracks = np.exp(-17*joints(x/108, (y+warp*.22)/23))
    bark = .54*oak+.43*bands+.26*fine+.15*grain-1.6*cracks
    wood = colour([115, 93, 79], .296*bark, [12, 14, 14], smoke)

    # Rafts of darker scoria expose a meandering incandescent network. Give the
    # narrow seams enough width to read from the travel camera as embers.
    field = joints((x+warp+.4*y)/114, (y+14*smoke+2.7*blot)/95)
    vein = np.exp(-11*field)
    blister = np.clip(.29+.32*smoke+.25*blot+.056*fine, 0, 1)
    core = np.clip(vein*(.9+.66*blister)+.54*blister**3, 0, 1)
    core *= np.clip((np.minimum.reduce([x, y, 511-x, 511-y])-12)/26, 0, 1)
    heat = np.stack((core**.53, .88*core**1.5, .47*core**3), axis=2)
    crust = .41*layers+.34*blot+.26*fine+.18*grain-1.46*vein
    molten = np.array([63, 39, 39])*(1+.23*crust[..., None])+heat*[189, 113, 42]
    save('albedo', (talus, rock, wood, molten))
    channels = (
        _packed(.48*ash, 216+12*ash, 241+14*ash),
        _packed(.64*basalt, 171+23*blot+17*seam, 242+14*basalt-26*seam),
        _packed(.53*bark, 206+14*bark, 231+16*bark-48*cracks),
        _packed(.44*crust, 148+27*blot, 244+9*crust),
    )
    for name, quadrants in zip(('normal', 'orm'), zip(*channels)):
        save(name, quadrants)
    dark = np.zeros_like(heat)
    save('emission', (dark, dark, dark, 255*heat), small=True)
