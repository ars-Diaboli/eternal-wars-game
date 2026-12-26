"""Glacial and mineral quadrants for the compact landmark meshes."""

import numpy as np
from PIL import Image

from crag_materials import _grain, _packed


def textures(folder):
    """Reuse the terrain grain and quarry wood below new glazed fracture planes."""
    from scipy.spatial import cKDTree

    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(69232)
    y, x = np.indices((512, 512))

    def noise(w, h=None):
        data = rng.standard_normal((h or w, w)).astype('f')
        return np.asarray(Image.fromarray(data).resize((512, 512), Image.Resampling.BICUBIC), float)

    def edges(count, skew, strength):
        # Paired narrow light and dark seams where pressure plates split. The
        # finer cracks die away in patches instead of outlining each polygon.
        sites = rng.uniform(-100, 612, (count, 2))
        field = np.stack((x + skew*y + strength*(noise(17)+.25*noise(78)),
                          y + strength*(noise(11)+.34*noise(44))), axis=2)
        d, i = cKDTree(sites).query(field, 2)
        gap = d[:, :, 1] - d[:, :, 0]
        return gap, np.sign(i[:, :, 0] - i[:, :, 1])

    ice = _grain('textures/terrain/ice.png')
    frost = _grain('textures/terrain/snow.png')
    rock = _grain('textures/terrain/cliff.png')
    wood = _grain('models/objects/textures/object_quarry_grain.png')
    body, bloom, grit = noise(6), noise(19), noise(96)
    joint, side = edges(90, -.32, 1.53)
    vein, _ = edges(460, .11, .77)
    fractures = np.exp(-joint*.39)*(side+.39) + np.exp(-vein*.95)*np.clip(.36+.51*bloom, 0, 1)
    # Lenses of milky ice trapped between older, glassier layers.
    bands = np.sin(.164*y+.055*x+3.1*body+.48*bloom+.18*grit)
    cloud = .41*ice+.36*bloom+.21*body+.17*grit+.18*bands
    cloudy = np.clip(.27+.29*body+.31*bloom+.25*bands, 0, .85)
    facets = cloud[..., None]*[26, 22, 18]+fractures[..., None]*[67, 45, 37]
    glacier = [111, 165, 190] + cloudy[..., None]*[89, 46, 31] + facets
    quartz = [164, 166, 191] + cloudy[..., None]*[57, 55, 37] + facets

    # Chalk, hoarfrost and entrained dark silt have rougher faces.
    powder = .63*frost+.21*body+.26*bloom+.12*grit+.21*fractures
    flakes = np.clip(.23+.41*body+.23*bloom+.12*grit, 0, 1)
    snow = [230, 240, 244] + powder[..., None]*15 - flakes[..., None]*[54, 37, 27]
    spar = [210, 197, 173] + powder[..., None]*24 - flakes[..., None]*[62, 59, 48]
    debris = .74*rock+.23*ice+.24*bloom+.27*grit-.67*np.exp(-joint*.26)
    granite = [97, 113, 127] + debris[..., None]*25
    matrix = [92, 82, 84] + debris[..., None]*23
    fibre = .67*wood+.31*noise(11, 198)+.18*bloom+.18*grit
    splits = np.exp(-12*abs(noise(8, 61)+.14*grit))
    bark = [117, 96, 76] + (fibre-1.6*splits)[..., None]*29

    def write(name, parts):
        atlas = np.vstack((np.hstack(parts[:2]), np.hstack(parts[2:])))
        Image.fromarray(atlas.round().clip(0, 255).astype('u1')).save(folder / ('glacial_'+name+'.png'))

    write('ice', (granite, glacier, snow, bark))
    write('quartz', (matrix, quartz, spar, bark))
    fields = (
        _packed(.57*debris, 187+14*debris, 236+17*debris),
        _packed(.31*cloud+.69*fractures, 77+47*cloudy+16*grit, 249+17*fractures),
        _packed(.32*powder, 167+17*powder, 245+8*powder),
        _packed(.46*fibre-.77*splits, 209+17*grit, 238+13*fibre-37*splits),
    )
    for name, quadrants in zip(('normal', 'orm'), zip(*fields)):
        write(name, quadrants)
