"""Oak, corroded iron, spoil and anthracite for the abandoned workings."""
import numpy as np
from PIL import Image

from crag_materials import _grain, _packed


MAPS = ('workings_albedo', 'workings_normal', 'workings_orm')
OAK, IRON, SPOIL, COAL = range(4)


def textures(folder):
    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(14081)
    z, x = np.indices((512, 512))

    def noise(w, h=None):
        n = rng.standard_normal((h or w, w)).astype('f')
        return np.asarray(Image.fromarray(n).resize((512, 512), Image.Resampling.BICUBIC), float)

    grain = _grain('models/objects/textures/object_quarry_grain.png')
    iron = _grain('models/objects/textures/object_iron.png')
    rust = _grain('models/objects/textures/object_rustmail.png')
    coal = _grain('textures/terrain/coal_mine.png')
    shale = _grain('textures/terrain/rock.png')
    gravel = _grain('textures/terrain/rocky_ground.png')
    dirt, pit, grit = noise(9), noise(36), noise(114)
    dust = rng.normal(size=x.shape)

    # Displace the fibres along the beam so even short props show split end checks.
    warp = (z+2.7*noise(4)+.48*noise(17)).astype(int) % 512
    fibres = noise(8, 177)[warp, x]
    check = np.exp(-13*abs(noise(4, 43)[warp, x]+.11*fibres+.04*grit))
    timber = .48*grain + .49*fibres + .21*pit + .16*dirt + .1*dust - 2*check
    silver = np.clip(.46+.39*noise(6, 30)+.11*pit, 0, 1)
    wood = (1+.22*timber[..., None])*([148, 108, 76] + silver[..., None]*[-12, 19, 34])

    # The surviving metal is cool and satin. Flaking oxides are warm and much rougher.
    scale = np.clip(.27+.5*rust+.14*grit+.1*dust, 0, 1)
    scab = .42*iron + .42*pit + .22*grit + .18*dust + .27*scale
    metal = (1+.224*scab[..., None])*([118, 124, 129] + scale[..., None]*[18, -47, -82])
    spoil = .64*gravel + .28*shale + .3*dirt + .25*pit + .19*grit + .1*dust
    soil = (1+.245*spoil[..., None])*[116, 105, 95] + pit[..., None]*[6, 2, -2]
    fault = np.exp(-15*abs(noise(13, 39)+.22*pit+.073*grit))
    seam = .57*coal + .32*shale + .21*grit + .1*dust - 1.65*fault
    lump = (1+.29*seam[..., None])*[66, 66, 75]
    maps = (
        _packed(.46*timber, 204+13*timber, 246+14*timber-37*check),
        _packed(.49*scab, 122+92*scale+11*iron, 247+13*scab-22*scale),
        _packed(.52*spoil, 219+11*spoil, 242+15*spoil),
        _packed(.58*seam, 135+18*coal+43*fault, 249+17*seam),
    )
    for name, tiles in zip(MAPS, [(wood, metal, soil, lump), *zip(*maps)]):
        sheet = np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:])))
        Image.fromarray(sheet.round().clip(0, 255).astype('u1')).save(folder / (name+'.png'))
