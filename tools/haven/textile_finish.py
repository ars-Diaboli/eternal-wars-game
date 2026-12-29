"""Offline woven cloth, worked leather and wooden hafts for combat figures.

The portrait supplies the broad dye and wear variation. Finer structures are
specified in repeats across the physical tile, with warp or grain along Y.
The sampler mirrors the tile, so none of the filters wrap across opposite edges.
"""
from math import pi, tau

import numpy as np


# Costume families in panels.csv. The field tunics use plain linen. The
# coarser monk's habit, zealot's wraps and work clothes show irregular yarn.
_HOMESPUN = {4, 8, 18, 20, 58, 64, 88, 89, 94, 122, 132, 138, 139, 140, 141,
             142, 143, 156, 157, 160, 161, 162, 163, 164, 165, 166, 170, 171,
             174, 175, 177, 178, 179, 193, 194, 198, 203, 204, 207, 208, 209}
_DAMASK = {1, 3, 5, 9, 11, 13, 14, 15, 16, 17, 19, 21, 27, 29, 31, 33}
_PILE = {19, 21, 26, 27, 28, 29, 30, 31, 32, 33, 56, 57, 60, 61, 63, 65, 66, 67,
         68, 69, 74, 75, 84, 85, 86, 87, 90, 91, 92, 93, 98, 99, 104, 105, 110,
         113, 128, 129, 136, 137, 146, 147, 150, 151, 152, 153, 167, 197, 200, 201}
_FROST = {26, 27}
_FIELD = {0, 2, 4, 6, 8, 12, 18, 20, 24} | _HOMESPUN
_BURIAL = {138, 139, 140, 141, 142, 143, 148, 149, 154, 155, 196, 197, 198, 199}
_REGALIA = {74, 75, 84, 85, 86, 87, 136, 137, 146, 147, 150, 151, 152, 153, 212, 213}
_SADDLE = {66, 67, 96, 97, 130, 131, 150, 151, 162, 163, 166, 167}
_DYED = {165, 167, 177, 178, 179, 205, 206}


def _leaves(x, y):
    """Alternating pairs of pointed leaves and their fine woven midribs."""
    row = y*6
    along = row-np.rint(row)
    across = x*4
    across = np.abs(across-np.rint(across))
    spine = across-.213-.34*along
    taper = np.maximum(0, .4-np.abs(along))
    border = .32*taper-np.abs(spine)
    leaf = np.clip(.45+36*border, 0, 1)
    vein = np.maximum(0, 1-59*np.abs(spine))
    # Each leaf returns to the vine on the central axis.
    veinlets = np.maximum(0, np.cos(42*(along-1.6*np.abs(spine))))**3
    vine = np.maximum(0, 1-43*across)
    return leaf*(.49+.53*vein+.3*veinlets)+.4*vine


def _braid(x, y):
    """Narrow rows of broken chevrons, used in weaving or stamped hide."""
    u = 8*x
    v = 4*y
    row = v-np.rint(v)
    edge = row-.42*np.abs(u-np.rint(u))+.105
    return np.clip(1.35-17*np.abs(edge), 0, 1)+.52*np.clip(1.2-36*np.abs(row+.22), 0, 1)


def _decay(tile):
    """Worn-through spots, with stray threads and fibres rising at the edges."""
    thread = tile.noise(21, 175)
    damage = tile.noise(17, 26)+.41*tile.noise(36, 58)
    damage += .22*thread+.19*tile.noise(191, 24)
    worn = np.clip(1.74*(damage-1.03), 0, 1)
    fringe = np.maximum(0, 1-3.1*np.abs(damage-1.08))*(.58+.22*thread)
    return worn, fringe


def _cloth_finish(tile, x, y, crossing, value, height, rough):
    """Weave a portrait-specific pattern or weathering into the cloth."""
    slot = tile.slot
    if slot in _BURIAL:
        # Mummy wrappings run on the bias. Torn graveyard garments have the
        # same dry broken linen but no regular banding.
        holes, fray = _decay(tile)
        value += .107*fray-.158*holes
        height += .11*fray-.197*holes
        rough += .094*holes+.047*fray
        if slot == 198:
            seam = 9*(y+.17*x)+.12*tile.noise(6)
            shadow = np.exp(-99*(seam-np.rint(seam))**2)
            value -= .132*shadow
            height -= .173*shadow
        return
    if slot in _DYED or 174 <= slot <= 191:
        # Bundled reed fibres and irregular pigment bleeds under the painted
        # bands of the shaman's and witch doctor's clothing.
        reed = tile.noise(9, 137)
        stain = np.tanh(1.8*tile.noise(9, 13))
        value += .044*stain+.021*reed
        height += .044*reed
        rough += .033*stain
        if slot not in _DYED:
            return
        motif = _braid(x+.007*reed, y+.014*stain)
    elif 56 <= slot <= 73 or slot == 110:
        # Silken leaf jacquard on elven gear. Coarser travelling cloaks use
        # the same motif with less contrast than the embroidered upgrades.
        motif = _leaves(x, y)*(.68 if slot in (58, 62, 64, 66) else 1.)
    elif slot in _REGALIA:
        # Pointed ogees enclose smaller lozenges on lined robes and capes.
        u = 5*x
        v = 4*y
        edge = np.abs(u-np.rint(u))-.24-.184*np.cos(tau*v)
        line = np.maximum(0, 1-21*np.abs(edge))
        diamond = np.abs(u-np.rint(u))+.79*np.abs(v-np.rint(v))
        motif = line+.75*np.maximum(0, 1-19*np.abs(diamond-.173))
    elif 88 <= slot <= 105 or 144 <= slot <= 145:
        # Black silk and shadow cloth reveal a fine diagonal rib in grazing
        # light, with a second thread direction on the caster's overgown.
        rib = np.cos(tau*(31*x+17*y))
        value += .028*rib
        height += .04*rib
        rough -= .05*rib
        if slot not in (92, 93, 98, 99, 104, 105, 144, 145):
            return
        motif = (.5+.5*np.cos(tau*(7*x+5*y)))**4*(.54+.46*np.cos(tau*(7*x-5*y)))
    elif 156 <= slot <= 173 or slot in (200, 201, 202, 208):
        # Coarse twill with alternating herringbone panels.
        col = 5*x
        twill = np.cos(tau*(7*np.abs(col-np.rint(col))+22*y))
        height += .046*twill
        value += .029*twill
        rough += .028*twill
        if slot not in (157, 161, 163, 171, 200, 201):
            return
        motif = .7*_braid(x, y)
    elif 120 <= slot <= 135 or slot in (203, 204, 210, 211):
        char = np.maximum(0, tile.noise(26, 32)+.37*tile.noise(148)-.81)
        value -= .117*char
        height -= .091*char
        rough += .106*char
        return
    else:
        # Plain cloth on villagers and unadorned bindings. Dyed wool has
        # larger irregular variations than the finer woven uniforms.
        dye = tile.noise(13, 23)
        value += .038*dye
        rough += .046*dye
        return
    motif *= 1+.17*crossing
    value += .114*motif
    height += .132*motif
    rough -= .167*motif


def _signed(*planes):
    """Keep the original colour and roughness of a fully filtered surface."""
    for plane in planes:
        plane -= plane.mean(dtype=np.float64)
        np.clip(plane, -.48, .48, out=plane)
    return planes


def _brocade(tile, x, y):
    """Alternating rosettes woven with a glossier supplementary weft."""
    # Mirror-symmetric rays and a meandering stem survive the smaller mips.
    # The snow queen has sixfold ice flowers, the mage an eight-pointed star,
    # and the Haven dress uniforms a small sunburst.
    count = 4 if tile.slot in _PILE else 6
    u = count*x
    v = count*y
    dx = u - np.rint(u)
    dy = v - np.rint(v)
    radius = np.sqrt(dx*dx+dy*dy)
    rays = 6 if tile.slot in _FROST else 8 if tile.slot in _PILE else 12
    petals = .5+.5*np.cos(rays*np.arctan2(dy, dx))
    line = radius - (.103+.19*petals**2)
    flower = np.clip(.55-24*line, 0, 1)
    rim = np.exp(-2100*(line+.009)**2)
    centre = np.exp(-2600*(radius-.069)**2)
    stem = np.exp(-1900*(np.abs(dx)-.34-.066*np.cos(tau*v))**2)
    return .69*flower+.45*rim+.27*stem-.68*centre


def fabric(tile):
    """Flax, heavy serge or velvet over an interlaced linen ground."""
    coarse = tile.slot in _HOMESPUN
    velvet = tile.slot in _PILE
    fancy = tile.slot in _DAMASK
    # One period is one yarn, with alternating floats every other crossing.
    # Small changes of spacing keep the weave from producing a rigid grid.
    warp = 116 if coarse else 172 if velvet else 146
    weft = 98 if coarse else 154 if velvet else 128
    x = tile.x + .0034*tile.noise(6, 8)
    y = tile.y + .0031*tile.noise(8, 6)
    u = warp*x+.102*tile.noise(19, 52)
    v = weft*y+.105*tile.noise(47, 21)
    cx = np.cos(pi*u)
    cy = np.cos(pi*v)
    crossing = cx*cy
    a = cx*cx*(1+crossing)
    b = cy*cy*(1-crossing)
    # Slubs run along the warp and weft, emerging only where the yarn is
    # on top. Bundles of similarly dyed threads interrupt the uniform ground.
    warp_dye = tile.noise(19, warp)
    weft_dye = tile.noise(weft, 14)
    slubs = warp_dye*a + weft_dye*b
    bundle = .64*tile.noise(7, 42)+.45*tile.noise(52, 8)
    fuzz = tile.rng.standard_normal(tile.x.shape, dtype=np.float32)
    yarn = a+b-1
    wash = tile.noise(9)
    dye = .62*tile.pigment+.64*tile.brush+.054*wash+.047*bundle
    if velvet:
        # A crushed nap catches light in broad patches, hiding most of the
        # underlying weave. Flattened fibres have a smoother surface.
        nap = .72*tile.noise(17, 26)+.41*tile.noise(62, 95)
        pile = .86*tile.noise(168, 383)+.43*fuzz
        height = .052*yarn+.078*pile+.031*nap+.025*slubs
        value = dye+.052*nap+.035*pile+.019*slubs
        rough = .083*nap-.046*wash+.036*pile-.18*tile.brush
    else:
        # Worn linen is uneven in thickness and much more matte over
        # surviving raised yarns than where rubbed down against armour.
        scale = 1.18 if coarse else .94
        height = scale*(.132*yarn+.043*slubs+.023*bundle)+.021*fuzz
        value = dye+.36*height+.025*slubs+.014*fuzz
        rough = .055*wash+.063*bundle+.33*height+.021*fuzz
    if fancy:
        motif = _brocade(tile, x, y)
        raised = motif*(1+.17*crossing+.14*warp_dye)
        value += (.12 if velvet else .074)*raised
        height += .109*raised
        rough -= .167*motif
    elif tile.slot >= 56:
        _cloth_finish(tile, x, y, crossing, value, height, rough)
    return _signed(value, height, rough)


def leather(tile):
    """Tanned hide with rolled grain, compressed creases and waxed high spots."""
    worn = tile.slot in _FIELD
    # Two populations of creases. The wider valleys follow flexion, interrupted
    # by short branching cracks that thin out under the burnished finish.
    stress = tile.noise(8, 6)
    bend = tile.noise(19, 9)+.15*tile.noise(47, 35)
    wear = np.clip(.58+.37*stress+.25*tile.noise(15), 0, 1)
    fold = np.exp(-31*bend*bend)*wear
    ridges = np.exp(-9*bend*bend)*wear-fold
    cracks = np.exp(-48*tile.noise(31, 39)**2)*(.21+.79*wear)
    grain = tile.noise(95, 78)
    islands = np.tanh(2.6*np.abs(grain))
    pores = np.maximum(0, tile.noise(207)-.92)
    grit = tile.rng.standard_normal(tile.x.shape, dtype=np.float32)
    oil = .7*tile.noise(8)+.4*tile.noise(28)
    depth = 1.12 if worn else .88
    height = depth*(.169*islands-.237*fold-.136*cracks+.089*ridges-.101*pores)
    height += .029*grain+.021*grit+.021*stress
    # The exposed crests abrade paler on field gear. Dye remains pooled in
    # the darkest creases. Repeated handling flattens the glossy ridges.
    value = .62*tile.pigment+.58*tile.brush-.062*oil+.56*height
    value += (.088 if worn else .055)*wear+.067*ridges
    rough = -.083*oil-.48*height+.088*wear+.018*grit
    slot = tile.slot
    if slot in _DYED:
        # Painted hide. Pigment wears through at folds and islands while the
        # incised outline remains. Keep the underlying hide visible.
        stain = np.tanh(1.6*tile.noise(9))
        mark = _braid(tile.x+.011*bend, tile.y+.012*stain)
        value += .153*mark*(1-.65*wear)+.054*stain
        height -= .082*mark
        rough += .077*mark-.039*stain
    elif slot in _SADDLE:
        # Crosshatched tooling softened on the high-contact areas.
        tool = (.5+.5*np.cos(tau*(19*tile.x+13*tile.y)+.4*bend))**6
        tool += (.5+.5*np.cos(tau*(19*tile.x-13*tile.y)+.4*bend))**6
        tool *= 1-.52*wear
        height -= .116*tool
        value -= .081*tool
        rough += .044*tool-.094*wear
    elif slot in _BURIAL or slot in (193, 194, 207, 208):
        rot = np.maximum(0, tile.noise(22)+.38*grain-.63)
        value -= .118*rot
        height -= .147*rot
        rough += .12*rot
    elif 56 <= slot <= 73 or slot == 110:
        stamp = _leaves(tile.x+.006*stress, tile.y+.007*bend)
        value += .062*stamp
        height -= .089*stamp
        rough -= .104*stamp
    elif slot in _REGALIA or 90 <= slot <= 99:
        gloss = np.tanh(oil+.46*stress)
        rough -= .058*gloss
        value += .038*gloss
    elif slot >= 56:
        # Craquelure in unlined and heat-damaged hides.
        cracks = np.exp(-32*(tile.noise(23, 16)+.24*grain)**2)
        cracks *= .33+.76*wear
        height -= .127*cracks
        value -= .081*cracks
        rough += .061*cracks
    return _signed(value, height, rough)


def wood(tile):
    """Longitudinal growth rings, split fibres and darker latewood on a haft."""
    # Offset the centre of one growth disturbance. The neighbouring bands
    # flow around a small branch knot, with an elliptical heart at its core.
    x = tile.x
    y = tile.y
    cx, cy = tile.rng.uniform(.25, .75, 2).astype(np.float32)
    dx = x-cx
    dy = y-cy
    distance = np.sqrt((dx/.071)**2+(dy/.132)**2)
    deflection = dx*np.exp(-.65*distance**2)
    axis = x-.84*deflection+.017*tile.noise(4, 7)+.003*tile.noise(8, 35)
    spacing = 21 if tile.slot in _FIELD else 28
    band = tau*(spacing*axis+.059*tile.noise(14, 53))
    heart = np.exp(-3.1*distance**2)
    rings = (.5+.5*np.cos(band))**5
    curled = (.5+.5*np.cos(23*distance+tile.noise(9)))**4
    latewood = rings+.63*np.exp(-1.27*distance**2)*curled
    strand = tile.noise(13, 192)
    fibre = .63*strand+.37*tile.noise(8, 367)
    ray = np.maximum(0, tile.noise(48, 225)-1.04)
    split = np.maximum(0, strand-1.11)*np.maximum(0, tile.noise(8, 39))
    oil = .69*tile.noise(6, 15)+.43*tile.noise(23, 68)
    # Abrasion scoops out softer earlywood between denser, darker crests.
    height = .151*latewood+.071*fibre-.196*split-.093*ray-.073*heart+.03*oil
    value = .56*tile.pigment+.58*tile.brush+.063*oil-.151*latewood-.22*heart
    value += .058*fibre-.116*split-.089*ray
    rough = -.1*oil-.114*latewood+.126*split+.061*ray+.043*fibre
    slot = tile.slot
    if slot in (64, 65, 70, 71, 165, 177, 178, 179, 194, 205, 206):
        # Rootwood staffs keep twisting bark beneath the carved details.
        furrow = (.5+.5*np.cos(.53*band+1.6*tile.noise(4, 15)))**4
        lichen = np.maximum(0, tile.noise(16, 24)+.36*tile.noise(140)-.98)
        value += .074*lichen-.117*furrow
        height += .091*lichen-.135*furrow
        rough += .109*lichen+.042*furrow
    elif 56 <= slot <= 73 or slot in _REGALIA or slot in (90, 91, 200, 201):
        # Polished figured grain on bows and ceremonial implements.
        curl = np.cos(tau*(18*y+1.14*axis)+.52*tile.noise(7, 6))
        value += .053*curl
        height += .021*curl
        rough -= .063*curl
    elif slot >= 56:
        # Roughly split timber has longer checks on the grain. On charred
        # Inferno weapons, the darker cracks also break across the grain.
        check = np.exp(-57*(tile.noise(6, 47)+.15*strand)**2)
        if 120 <= slot <= 137 or slot in (203, 204):
            check += .8*np.exp(-41*(tile.noise(31, 23)+.13*strand)**2)
        value -= .119*check
        height -= .149*check
        rough += .086*check
    return _signed(value, height, rough)
