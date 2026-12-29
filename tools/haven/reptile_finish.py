"""Reptile hide, chitin and wing films for the mirrored combat materials."""
import numpy as np

from arcane_finish import _facets


def _maps(*channels):
    # Keep the painted colour and material response when the details mip out.
    for channel in channels:
        channel -= channel.mean(dtype=np.float64)
        np.clip(channel, -.48, .48, out=channel)
    return channels


def _shields(tile, mottling, grain):
    """Interlocking scutes in offset rows. Follow the leading edge of each
    scale into the adjacent trough. Soften the relief on sculpted coils.
    """
    snake = tile.slot in (92, 93, 106, 107, 181, 190, 191)
    fine = tile.slot in (96, 97, 110, 174, 175, 182, 183)
    nx, ny = (24, 19) if snake else (28, 27) if fine else (19, 22)
    # Warp by fractions of a scale. Bring the local grid back to its original
    # axis at mirrored boundaries to prevent narrow wedges at the join.
    x = tile.x*nx + (.19*tile.noise(5)+.055*tile.noise(17))*np.minimum(
        1, 68*tile.x*(1-tile.x))
    bow = (.028 if snake else .061)*np.sin(2*np.pi*x)**2
    y = tile.y*ny + (.21*tile.noise(6)+.041*mottling+bow)*np.minimum(
        1, 68*tile.y*(1-tile.y))
    # Compare the nearest centres of the two interleaved rows. A slight
    # difference in the two radii leaves a short flat between rounded corners.
    ix, iy = np.floor(x), np.floor(y)
    px, py = x-ix-.5, y-iy-.5
    ax, ay = np.abs(px), np.abs(py)
    aspect = 1.04 if snake else 1.34 if fine else .82
    alternate = ax+aspect*ay > .25*(1+aspect)
    u = np.where(alternate, .5-ax, ax)
    v = np.where(alternate, py-np.copysign(.5, py), py)
    i = np.where(alternate, ix+(px>0), ix).astype(np.int32)
    j = np.where(alternate, iy+(py>0), iy).astype(np.int32)
    swatches = tile.rng.uniform(-1, 1, (ny+3, nx+3, 2)).astype(np.float32)
    tint = swatches[j+1, i+1, alternate.astype(np.int32)]

    gap = np.minimum(.5-np.maximum(u, np.abs(v)), .25*(1+aspect)-u-aspect*np.abs(v))
    seam = np.exp(-((gap+.004*grain)/.036)**2)
    bevel = np.exp(-((gap-.069)/.032)**2)
    keel = np.exp(-(u/.061)**2)*np.clip(8*gap, 0, 1)
    growth = np.sin(65*(v+.78*u*u)+.73*grain+1.7*tint)
    dome = np.clip(3.2*gap, 0, 1)
    lip = bevel*(.61+v) + (.17 if snake else .37)*keel
    wear = np.clip(.8+.24*mottling+.15*grain, .19, 1.12)
    scute = .11*dome+.106*lip-.196*seam+.024*growth+.044*tint
    height = scute*wear*(.76 if snake else 1.)
    albedo = .06*tint + wear*(.069*lip-.098*seam+.036*dome)
    rough = .129*seam-.054*tint-.107*lip-.071*dome
    return albedo, height, rough


def _carapace(tile, mottling, grain):
    """Pebbled amphibian skin, dark horn on demons and polished insect shell."""
    soft = tile.slot in (88, 89, 176, 177, 210, 211)
    shell = tile.slot in (102, 103, 144, 145, 180, 186, 187)
    across, along = (44, 43) if soft else (21, 14) if shell else (33, 25)
    u, v, tint, gap = _facets(tile, across, along, .13, .14*tile.noise(8)+.035*mottling)
    radius = u*u+v*v
    pit = np.clip(.85*grain+.39*mottling-1.08, 0, 1)
    dome = np.exp(-(6.2 if soft else 3.7)*radius)*np.clip(6*gap, 0, 1)
    groove = np.exp(-(gap/.085)**2)
    if soft:
        wart = dome*np.clip(2.8*tint-.36, 0, 1)
        return (.075*tint+.077*dome+.11*wart-.088*pit,
                .166*dome+.184*wart-.065*groove-.097*pit,
                -.18*dome-.046*tint+.084*groove+.068*pit)
    # Thin transverse growth marks in the chitin, with a scarred outer rim.
    grainline = np.sin(55*radius+1.2*grain+3*tint)*np.clip(5*gap, 0, 1)
    edge = np.exp(-((gap-.165)/.066)**2)*np.clip(.6+.65*v+.26*mottling, 0, 1)
    relief = .092*dome+.075*edge-.161*groove-.084*pit
    return (.111*tint+.059*edge-.103*groove-.115*pit,
            relief+(.046 if shell else .022)*grainline+.054*tint,
            -.145*dome-.097*edge+.086*groove+.105*pit)


def scales(tile):
    """Secondary texture at 0.48 bind units per tile, beneath the modelled plates."""
    wash = tile.noise(6)
    mottling = tile.noise(31)
    grain = tile.noise(145)
    tooth = tile.noise(397)
    chitin = (tile.slot in (88, 89, 102, 103, 104, 105, 144, 145, 176, 177,
                            180, 186, 187, 210, 211) or 120 <= tile.slot <= 137)
    value, height, rough = (_carapace if chitin else _shields)(tile, mottling, grain)
    # Broken spotting follows the colour wash rather than the regular rows.
    fleck = np.clip(.76*grain+.41*mottling+.26*tooth-1.04, 0, 1)
    value += (.61*tile.pigment+.62*tile.brush+.045*wash+.047*mottling+
              .028*grain+.021*tooth-.13*fleck)
    height += .024*mottling+.037*grain+.035*tooth+.27*tile.brush-.062*fleck
    rough += .061*wash-.039*mottling-.029*grain+.023*tooth+.093*fleck
    return _maps(value, height, rough)


def membrane(tile):
    """Wing surfaces without a required tip direction or dedicated UV chart."""
    fae = tile.slot in (56, 57, 110, 115, 116, 118)
    insect = tile.slot in (180, 181, 222)
    wash = tile.noise(5)
    field = tile.noise(13)
    grain = tile.noise(77)
    dust = tile.noise(238)
    pigment = .58*tile.pigment+.71*tile.brush
    if fae or insect:
        # Clear wing cells and the finer lattice linking their veins. Distort
        # the two networks together, with local breaks in the finer branches.
        curl = .23*wash+.056*field
        _, _, tint, gap = _facets(tile, 17 if insect else 12, 8, .21, curl)
        _, _, _, fine = _facets(tile, 44, 35, .21, 2.5*curl+.047*grain)
        vein = np.exp(-(gap/.057)**2)
        branch = np.exp(-(fine/.109)**2)*np.clip(.55+.35*field, 0, 1)
        rim = np.exp(-((gap-.108)/.041)**2)
        film = np.sin(11*field+2*grain+12*tint)
        network = .247*vein+.123*branch
        value = pigment+.079*tint+.046*wash+.029*field-.76*network+.066*rim+.024*film
        height = network+.034*grain+.039*field+.012*film+.021*dust
        rough = .61*network-.078*rim+.062*wash-.047*field+.053*film+.021*dust
        return _maps(value, height, rough)
    # The spars and main webbings are modelled. Add shallow tension folds
    # across the web, with capillaries surfacing only beneath thin patches.
    bend = tile.noise(11, 6)
    fibre = tile.noise(76, 33)+.45*bend
    fold = tile.noise(23, 12)+.44*fibre
    thin = np.clip(.54+.29*wash+.36*field, 0, 1)
    vessel = np.exp(-51*(fold+.064*grain)**2)*thin
    crinkle = np.exp(-17*fibre*fibre)*np.clip(.62+.44*bend, 0, 1)
    pore = np.clip(.78*dust+.31*grain-1.1, 0, 1)
    value = pigment+.049*wash+.051*field+.038*bend+.029*grain-.159*vessel-.097*pore
    height = .049*fold+.05*fibre+.139*vessel-.075*crinkle+.034*dust-.119*pore+.023*grain
    rough = .068*bend-.061*field-.042*fibre+.087*crinkle+.106*pore+.024*dust
    return _maps(value, height, rough)
