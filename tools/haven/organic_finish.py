"""Signed albedo, height and roughness maps for the combat creatures.

Head, hand and hair UVs repeat with mirrored edges. Only a flight feather has
a dedicated UV frame, from its root at y=0 to its tip at y=1 (wings.py).
"""
import numpy as np


# Portrait atlas IDs (panels.csv). Surface families cross faction boundaries.
_FINE = {56, 57, 60, 61, 62, 63, 66, 67, 68, 69, 90, 91, 96, 97, 98, 99,
         128, 129, 146, 147, 158, 159, 209}
_WEATHERED = {58, 59, 64, 65, 94, 95, 156, 157, 160, 161, 162, 163, 164, 165,
              166, 167, 170, 171, 172, 173, 178, 179, 193, 194, 200, 201, 202, 207, 208}
_SCORCHED = {120, 121, 122, 123, 124, 125, 126, 127, 130, 131, 132, 133, 134, 135,
             136, 137, 203, 204, 212}
_DECAY = {138, 139, 140, 141, 142, 143, 150, 151, 152, 153, 154, 198, 199}
_WET = {88, 89, 92, 93, 102, 103, 106, 107, 144, 145, 174, 175, 176, 177, 180,
        181, 182, 183, 186, 187, 188, 189, 190, 191, 205, 206, 210, 211}
_SPIRITS = {*range(74, 88), 104, 105, 148, 149, 155, 196, 197}
_SHAGGY = {58, 59, 65, 94, 95, 100, 101, 172, 173, 184, 185, 194, 202}
_FUR = {66, 67, 68, 69, 72, 73, 124, 125, 130, 131, 156, 157, 158, 159, 162,
        163, 166, 167, 168, 169, 186, 187, 192, 195, 208}


def _signed(*planes):
    for plane in planes:
        plane -= plane.mean(dtype=np.float64)
        np.clip(plane, -.48, .48, out=plane)
    return planes


def skin(tile):
    """About 20 cm per tile. The red channel carries the broad blood flush
    and cooler mottling independently of the fine physical pore structure.
    """
    # Weathered skin on the pikemen, gremlins and dwarves. The two celestial
    # orders, frost casters and djinn have a finer, less sun-spotted finish.
    wear = (1.22 if tile.slot in (2, 3, 18, 19, 20, 21) else
            .67 if tile.slot in (16, 17, 26, 27, 30, 31) else 1.)
    wash = tile.noise(6)
    flush = tile.noise(19)
    mottling = tile.noise(49)
    fine = tile.noise(123)
    grain = tile.rng.standard_normal(tile.x.shape, dtype=np.float32)

    # Broken, faint capillaries. Only parts of each contour near the surface
    # show through, never a regular lattice across the whole face.
    vessel = tile.noise(16, 23) + .11*mottling + .05*fine
    capillary = np.exp(-42*vessel*vessel)*np.clip(.18+.64*flush+.24*wash, 0, 1)
    freckles = np.clip(1.38*fine+.23*mottling-.19*wash-1.94, 0, 1)
    # Shallow furrows between irregular islands of skin. A pore is a dark
    # depression with a low raised collar, not a fully embossed black dot.
    fold = tile.noise(103, 169) + .14*grain
    furrow = np.exp(-18*fold*fold)*np.clip(.53+.33*mottling, 0, 1)
    field = tile.noise(349) + .21*grain
    pit = np.clip(1.27*field-1.09, 0, 1)
    rim = np.exp(-14*(field-.88)**2)
    pores = .049*rim-.191*pit

    value = (.53*tile.pigment + .61*tile.brush + .045*wash + .038*flush +
             .029*mottling + wear*(.056*capillary-.138*freckles-.047*furrow) +
             .41*pores + .014*grain)
    height = (.33*tile.brush + .035*mottling + .044*fine + .024*grain +
              wear*(pores-.089*furrow))
    rough = (.071*wash-.056*flush+.034*mottling + wear*(.106*pit+.083*furrow) -
             .029*fine + .017*grain)
    if tile.slot >= 56:
        _skin_detail(tile, value, height, rough, wash, flush, mottling, fine)
    return _signed(value, height, rough)


def _skin_detail(tile, value, height, rough, wash, flush, mottling, fine):
    """Keep the original mesh dyes. Broad marks carry through mip levels,
    while smaller creases follow the uneven surface within each patch.
    """
    slot = tile.slot
    if slot in _FINE or slot in _SPIRITS:
        # Preserve the smooth, cool complexions of the fey and dark elves.
        # Spirits have far less visible grain under their coloured light.
        softness = .49 if slot in _SPIRITS else .79
        value *= softness
        height *= softness
        rough *= softness
        bloom = tile.noise(8, 13)
        value += .037*bloom
        rough -= .043*bloom
    elif slot in _WEATHERED or slot in _SCORCHED:
        # A broken network of large flexion folds with a raised shoulder.
        # On mammoths the broad transverse trunk wrinkles dominate the hide.
        folds = tile.noise(36, 7) if slot == 202 else tile.noise(29, 19)
        crease = np.abs(folds + .22*mottling + .085*fine)
        strength = np.clip(.67+.34*wash-.23*flush, 0, 1)
        dark = strength*np.exp(-42*crease**2)
        edge = strength*np.exp(-33*(crease-.32)**2)
        wear = 1.33 if slot in (160, 161, 164, 165, 170, 171, 194, 202) else .89
        height += wear*(.064*edge-.16*dark)
        value += wear*(.052*edge-.094*dark-.033*flush*strength)
        rough += wear*(.094*dark-.04*edge)
        if slot in _SCORCHED:
            # Small islands of dark, matte char with glossier tissue between.
            soot = np.clip(.86*flush+.36*mottling+.17*fine-.48, 0, 1)
            value -= .109*soot
            rough += .158*soot
    elif slot in _DECAY:
        # Uneven dry patches and sunken lesions on the ghoul and flesh golem.
        bruise = tile.noise(12) + .43*mottling + .15*fine
        patch = np.clip(.82*bruise-.31, 0, 1)
        rim = np.exp(-14*(bruise-.81)**2)
        pits = patch*np.clip(.94*tile.noise(84)-.4, 0, 1)
        strength = 1.21 if slot in (140, 141, 142, 143) else .69
        value += strength*(.045*rim-.142*patch-.116*pits)
        height += strength*(.063*rim-.059*patch-.167*pits)
        rough += strength*(.105*patch-.172*pits)
    elif slot in _WET or 108 <= slot <= 114:
        # Pebbled soft tissue between scales. The full scutes have a
        # separate material, so keep these bumps small and irregular.
        humps = np.clip(.76*tile.noise(65)+.31*fine+.23*flush-.51, 0, 1)
        sheen = np.clip(.87*mottling+.37*flush-.27, 0, 1)
        value += .063*humps-.074*sheen
        height += .152*humps
        rough -= .118*humps+(.147 if slot in _WET else .082)*sheen
    else:
        # Remaining animal muzzles and exposed, non-human hide.
        value += .035*mottling
        height += .022*fine
        rough += .029*wash


def _comb(tile, offset, rows, columns):
    """Comb elongated noise along a shared lock, reflecting at either edge."""
    field = tile.noise(rows, columns)
    w = field.shape[1]
    x = (tile.x + offset)*w
    # Reflect around the first and last texels, as in the material sampler.
    x = (w-1) - np.abs(x % (2*(w-1)) - (w-1))
    i = np.minimum(x.astype(np.int32), w-2)
    u = x - i.astype(np.float32)
    a = np.take_along_axis(field, i, axis=1)
    b = np.take_along_axis(field, i+1, axis=1)
    return a + u*(b-a)


def hair(tile):
    """Vertical hair clumps with long guard hairs and much finer underfur."""
    pelt = tile.slot in (10, 11, 12, 13) or tile.slot in _FUR
    curly = tile.slot in (8, 9, 16, 17, 20, 21, 28, 29, 64, 178, 179, 200, 201, 209)
    curly |= tile.slot in _SHAGGY
    # Adjacent strands turn together, but vary in length and break up at the
    # ends. Retain the larger masses when only a few texels span the beard.
    sweep = (.041 if curly else .021)*tile.noise(4 if curly else 3, 4)
    locks = _comb(tile, sweep, 13 if pelt else 5, 24)
    sweep += .0043*tile.noise(9, 18)
    strands = _comb(tile, sweep, 21 if pelt else 8, 103)
    sweep += .0017*tile.noise(15, 51)
    fibres = _comb(tile, sweep, 35 if pelt else 13, 374)
    tips = tile.noise(17, 26)
    glint = np.clip(fibres-.77, 0, 1)*np.clip(.61+.45*tips, 0, 1)
    part = np.clip(-locks-.84, 0, 1)
    value = (.45*tile.pigment + .53*tile.brush + .059*locks + .053*strands +
             .043*fibres + .093*glint - .065*part)
    height = .064*locks+.069*strands+.056*fibres-.059*part+.23*tile.brush
    rough = .056*tips-.048*locks-.042*strands-.074*glint+.06*part-.026*fibres
    if tile.slot in _SHAGGY:
        # Secondary tufts cross the long curved locks. Large dark partings
        # beneath the guard hairs read even on a distant mammoth.
        length = 4 if tile.slot == 202 else 10
        clump = _comb(tile, sweep+.017*tile.noise(5, 7), length, 18)
        guard = _comb(tile, sweep+.011*tile.noise(7, 11), length+3, 169)
        root = np.clip(-clump-.49, 0, 1)
        value += .046*clump+.034*guard-.071*root
        height += .047*guard-.096*root
        rough += .078*root-.047*guard
    elif tile.slot in _FUR:
        # Shorter interlocking tufts with scattered, pale guard hairs.
        tufts = _comb(tile, sweep+.009*tile.noise(11, 16), 24, 164)
        stray = np.clip(tufts-1.11, 0, 1)
        value += .035*tufts+.059*stray
        height += .038*tufts
        rough -= .077*stray
        if tile.slot == 208:
            spots = np.clip(tile.noise(11)+.16*locks-.74, 0, 1)
            value -= .139*spots
    elif tile.slot in _FINE or tile.slot in _SPIRITS:
        silk = _comb(tile, sweep, 4, 247)
        value += .036*silk+.019*glint
        height += .032*silk
        rough -= .042*silk
    elif tile.slot >= 56:
        wisps = _comb(tile, sweep+.012*tile.noise(7, 13), 9, 72)
        value += .037*wisps
        height += .031*wisps
        rough -= .038*wisps
    return _signed(value, height, rough)


def _barbs(tile, t, count):
    """Irregular intervals along a vane. Extend beyond the root for swept barbs."""
    line = tile.rng.standard_normal(count+2, dtype=np.float32)
    u = np.clip((t+.36)*(count/1.44), 0, count)
    i = u.astype(np.int32)
    f = u-i.astype(np.float32)
    return line[i]+f*(line[i+1]-line[i])


def feather(tile):
    """A tapered rachis with independently combed inner and outer vanes."""
    t = tile.y
    spread = 2*np.abs(tile.x-.5)
    # The normalized UV width is constant even where the geometry narrows.
    # The narrower leading vane rises more steeply to the tip.
    arch = spread*(.158+.059*spread+.036*t)
    origin = t-arch*np.where(tile.x<.5, 1.09, .88).astype(np.float32)
    origin += .006*spread*tile.noise(9, 6)
    # Break up groups of barbs on one side without mirroring the gaps on
    # the other. The central spine covers the join between the two fields.
    def vane(count):
        return np.where(tile.x<.5, _barbs(tile, origin, count), _barbs(tile, origin, count))

    tufts = vane(26)
    barbs = vane(118)
    hooks = vane(312)
    split = np.clip(-barbs-1.03, 0, 1)*np.clip(2.4*spread-.76, 0, 1)
    radius = spread/(.071-.049*t)
    quill = np.exp(-1.65*radius**2)
    groove = np.exp(-4.3*(radius-1.13)**2)
    shaft = .238*quill-.089*groove
    web = 1-quill
    rim = spread**5
    tawny = tile.slot in (10, 16)
    value = (.49*tile.pigment+.48*tile.brush+.118*(t-.5) +
             (.095 if tawny else .067)*rim + .72*shaft +
             web*(.051*tufts+.055*barbs+.041*hooks-.137*split))
    height = shaft + web*(.041*tufts+.074*barbs+.053*hooks-.171*split) - .059*rim
    rough = (.069*tile.noise(7, 5)-.57*shaft +
             web*(.052*tufts-.05*barbs+.119*split-.028*hooks))
    if tile.slot in (158, 159, 184, 185):
        # Broken transverse bars on harpy primaries and the owlbear's
        # shoulder coverts, curving along the barb rather than across it.
        frequency = 4.1 if tile.slot < 160 else 2.7
        band = np.cos(6.283185*frequency*origin + .31*tufts + .11*barbs)
        marking = np.tanh(2.2*band)*web
        value += .096*marking
        rough += .035*marking
    elif tile.slot in (168, 169):
        # Broad dark splits and sunlit quill on the roc. The thunderbird's
        # pale outer edge echoes the blue light in the wing silhouette.
        cleft = np.clip(-tufts-.64, 0, 1)*np.clip(2.7*spread-1.48, 0, 1)
        edge = np.clip((spread-.87)*9+.26*barbs, 0, 1)
        value += .33*shaft-.158*cleft+(.147 if tile.slot == 169 else .079)*edge
        height += .23*shaft-.143*cleft-.048*split
        rough += .088*cleft-.064*edge
    elif tile.slot in (72, 73):
        glow = np.clip(t+.23*tufts+.109*barbs-.48, 0, 1)
        value += .194*glow+.031*hooks
        rough -= .087*glow
    elif tile.slot in (66, 67):
        value += .054*rim+.022*hooks
        rough -= .051*rim+.038*quill
    return _signed(value, height, rough)
