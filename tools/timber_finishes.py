"""Repaint three single-surface woodland relics without touching their mesh buffers.

Run python tools/timber_finishes.py .shots/timber to stage the full GLBs and
shared texture maps. Keep the pack's Woodland UVs and vertex colours at all tiers.
"""
import argparse
from pathlib import Path


MODELS = frozenset({'obstacle_chopping_block', 'obstacle_leaf_fence', 'obstacle_timber_stack'})
MAPS = tuple('timber_relic_'+key for key in ('albedo', 'normal', 'orm'))


def apply_finish(document):
    """Update only image bindings and PBR parameters. Also used during pack intake."""
    material, = document['materials']
    if material.get('name') != 'Woodland':
        raise ValueError('Expected the Woodland bark, end grain, leaf and litter atlas')
    document['images'] = [dict(uri=f'textures/{key}.png', name=key) for key in MAPS]
    document['textures'] = [dict(source=i) for i in range(len(MAPS))]
    material['pbrMetallicRoughness'].update(baseColorTexture=dict(index=0),
                                           metallicRoughnessTexture=dict(index=2),
                                           roughnessFactor=1, metallicFactor=0)
    material.update(normalTexture=dict(index=1, scale=.8), occlusionTexture=dict(index=2))


def _layers():
    """Each 512 px tile has its own height field in the original atlas coordinates."""
    import numpy as np
    from PIL import Image
    from pool_materials import _grain, _maps, _noise
    from scenery_parts import models

    rng = np.random.default_rng(12881)
    y, x = np.indices((512, 512), dtype=float)
    # A 0.02 UV margin inside each quadrant survives the 256 px light tier.
    u, v = (x-20.48)/471.04, (y-20.48)/471.04
    pores = rng.normal(0, 1, x.shape)

    def noise(nx, ny):
        return _noise(rng, x.shape, nx, ny)

    def tile(tone, colours, height, roughness, occlusion):
        albedo = tone[..., None]*colours
        return albedo, *_maps(height, roughness, occlusion)

    # The long axis of every rail, billet and log follows V. Creases divert
    # around knot scars. Reuse weathering from the oak, retaining its pores.
    with Image.open(models/'textures/tree_pedunculate_oak_bark_albedo.png') as source:
        oak = np.array(source.convert('L').resize(x.shape, Image.Resampling.LANCZOS), float)
    oak = (oak-oak.mean())/max(1, oak.std())
    broad, flake, fibre = noise(10, 4), noise(67, 23), noise(243, 26)
    grain = u+.009*broad+.0024*flake+.0011*fibre
    knot = np.zeros_like(u)
    for a, b, width, length in [(.21, .71, .052, .08), (.74, .318, .034, .059), (.46, .22, .023, .034)]:
        dx, dy = (u-a)/width, (v-b)/length
        r = np.hypot(dx+.12*dy, dy)+.037*flake+.015*pores
        grain -= (u-a)*np.exp(-.4*r*r)
        knot += np.maximum(0, 1-r)+.26*np.cos(21*r)*np.exp(-.53*r*r)
    wave = np.sin(np.pi*(17*grain+.077*noise(17, 7)))
    cut = np.exp(-3.9*abs(wave)) * np.clip(.74+.26*noise(27, 8), 0, 1)
    fibres = np.sin(2*np.pi*grain*106)+fibre
    damp = np.clip(1-7*np.minimum(v, 1-v)+.23*flake, 0, 1)
    lichen = np.clip(.45*noise(15, 13)+.29*oak+.17*flake-.64, 0, 1)
    wood = 202+35*oak+14*flake+16*broad+7*fibres+6*pores-108*cut-109*knot-42*damp
    bark = tile(wood, np.stack((.86-.12*lichen, .94+.06*lichen, 1.03-.18*lichen), -1),
                .39*oak+.2*flake+.15*fibres+.064*pores-1.83*cut-1.15*knot+.33*lichen,
                209+17*oak-43*damp+14*lichen, 244-78*cut-89*knot+9*oak)

    # The packed fence mesh has pointed autumn leaves. Trace each leaf's
    # five lobes from the UV fan hub. Its ochre and rust come from vertex tint.
    x0, y0 = u-.5, v-.4
    veins = np.zeros_like(u)
    folds = np.zeros_like(u)
    for a, b in [(0, .60), (.40, .40), (-.40, .40), (.47, -.09), (-.47, -.09), (0, -.40)]:
        t = (a*x0+b*y0)/(a*a+b*b)
        d = (b*x0-a*y0)/np.hypot(a, b)
        on = (t > 0) & (t < 1)
        side = np.sin((t-.85*abs(d))*np.pi*7)
        veins += on*(np.exp(-abs(d)*112)+.43*np.exp(-abs(side)*8-abs(d)*13))
        folds += on*np.exp(-abs(d)*19)
    flecks = noise(38, 42)
    tatters = np.clip(noise(13, 14)*.42+flecks*.22+.13*pores-.26, 0, 1)
    leaf = 170+27*noise(7, 9)+13*flecks+6*pores+24*veins-81*tatters
    leaves = tile(leaf, (.99, .90, .95), .11*flecks+.043*pores-.33*tatters+.84*veins+.54*folds,
                  178+37*tatters-19*veins, 247-35*tatters)

    # Saw cuts radiate about (.25, .75) in the full sheet. Keep natural
    # eccentric growth, a band of sapwood, broken radial checks and dark rind.
    dx, dy = u-.5, v-.5
    rr = np.hypot(dx, dy)
    r = np.hypot(dx-.018, dy+.027)
    a = np.arctan2(dy+.027, dx-.018)
    chatter = noise(93, 88)
    contour = r*(1+.029*np.cos(3*a)+.016*np.sin(7*a))+.0037*noise(9, 8)+.00092*chatter
    phase = contour*32+.26*np.sin(54*contour)+.07*np.cos(89*contour)
    latewood = np.exp(-3.6*abs(np.sin(np.pi*phase)))
    checks = np.zeros_like(u)
    for angle, start, width in [(.42, .16, .005), (1.13, .33, .004), (2.43, .37, .007),
                                (3.67, .09, .005), (4.14, .39, .003), (5.69, .28, .009)]:
        run = dx*np.cos(angle)+dy*np.sin(angle)
        depth = np.clip((run-start)/(0.5-start), 0, 1)
        distance = dy*np.cos(angle)-dx*np.sin(angle)+.0065*noise(13, 17)+.0016*chatter
        checks += np.exp(-abs(distance)/(width*(depth+.19)))*np.sqrt(depth)
    rind = np.clip((rr-.433+.013*flake)*26, 0, 1)
    saw = np.sin(x*.71+y*.22+1.6*noise(7, 8))
    sap = np.clip((rr-.31)*13, 0, 1)
    end = 192+19*sap+23*broad+8*pores+6*saw+7*chatter-89*latewood-185*checks-100*rind
    grain_end = tile(end, (.96, 1., 1.12),
                     .094*pores+.13*chatter+.064*saw-.49*latewood-2.65*checks-.91*rind,
                     181+29*rind+13*chatter+18*latewood, 249-144*checks-37*rind-18*latewood)

    # Leaf litter below the fence uses the fourth tile, independently of
    # the foliage fans. Loose chips under the other two props touch wood only.
    fragments = _grain('forest_floor', x.shape)+.36*noise(43, 42)
    litter = tile(158+44*fragments, (.92, 1., 1.24),
                  .32*fragments, 228+14*fragments, 226+18*fragments)
    return bark, leaves, grain_end, litter


def textures(folder):
    import numpy as np
    from PIL import Image

    folder.mkdir(exist_ok=True, parents=True)
    for key, tiles in zip(MAPS, zip(*_layers())):
        pixels = np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:])))
        Image.fromarray(pixels.round().clip(0, 255).astype('u1')).save(folder/(key+'.png'))


def stage(folder):
    from scenery_parts import glb, models

    textures(folder/'textures')
    for name in sorted(MODELS):
        path = models/(name+'.glb')
        document, binary = glb['read_glb'](path.read_bytes())
        apply_finish(document)
        (folder/path.name).write_bytes(glb['write_glb'](document, binary))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('out', type=Path)
    stage(parser.parse_args().out)
