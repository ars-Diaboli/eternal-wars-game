"""Offline mineral, cloud, scale and elemental maps for mirrored material tiles.

Samples are in bind space. Each recipe produces signed changes in albedo,
height and roughness. The mesh supplies colour, including the luminous veins.
"""
import numpy as np


def _maps(value, height, roughness):
    """Keep the average material response and the reserve for painted accents."""
    for channel in (value, height, roughness):
        channel -= channel.mean()
        np.clip(channel, -.48, .48, out=channel)
    return value, height, roughness


def _facets(tile, across, along, shear, warp):
    """Distances to the nearest crystal and the closest fracture.

    Compare only the neighbouring seed cells. Keep the local co-ordinates of
    the winning seed for a facet plane with its own slope and inclusions.
    """
    x = (tile.x + shear*tile.y)*across + warp
    y = tile.y*along + .45*warp
    ix = np.floor(x).astype(np.int32)
    iy = np.floor(y).astype(np.int32)
    x -= ix
    y -= iy
    ix -= ix.min()-1
    iy -= iy.min()-1
    seeds = tile.rng.uniform(.09, .91, (iy.max()+2, ix.max()+2, 3)).astype(np.float32)
    first = np.full_like(x, 8)
    second = first.copy()
    u = v = tint = 0
    for i in (-1, 0, 1):
        for j in (-1, 0, 1):
            point = seeds[iy+i, ix+j]
            dx = x-j-point[:, :, 0]
            dy = y-i-point[:, :, 1]
            distance = dx*dx + dy*dy
            closer = distance < first
            second = np.minimum(second, np.maximum(first, distance))
            first = np.minimum(first, distance)
            u = np.where(closer, dx, u)
            v = np.where(closer, dy, v)
            tint = np.where(closer, point[:, :, 2], tint)
    radius = np.sqrt(first)
    seam = np.sqrt(second)-radius
    return u, v, tint-.5, seam


def mineral(tile):
    """Weathered porous stone, flaked volcanic glass or crystalline frost."""
    stone = tile.slot == 22
    glass = tile.slot == 23
    snow = tile.slot == 26
    macro = tile.noise(6)
    flake = tile.noise(27)
    grain = tile.noise(137)
    dust = tile.noise(435)
    portrait = tile.pigment + tile.brush
    if stone:
        # Weather eats into the soft mortar below the aggregate. Chip away
        # short sections rather than outlining every stone in the carving.
        u, v, tint, seam = _facets(tile, 8, 8, .15, .076*flake+.03*grain)
        pitting = np.clip(-.73*grain-.78*dust-.27*flake-.81, 0, 1)
        chip = np.clip(1-5*seam, 0, 1)*np.clip(.26-.83*flake, 0, 1)
        chalk = np.clip(.51*grain+.72*dust-.75, 0, 1)
        colour = .057*macro+.049*flake+.45*portrait+.103*tint+.027*grain
        return _maps(colour-.19*pitting-.16*chip+.127*chalk,
                     .058*flake+.072*tint+.037*grain-.23*pitting-.17*chip+.057*chalk,
                     .069*macro+.042*grain+.16*pitting+.113*chip-.05*chalk)

    if glass:
        u, v, tint, seam = _facets(tile, 8, 7, .27, .036*flake+.014*grain)
        # Conchoidal breaks leave a scalloped lip and concentric chatter
        # inside each polished plane. Only the freshest edges catch light.
        plane = .94*u-.51*v+1.6*tint
        chipped = np.clip(.69+.35*flake+.17*grain, 0, 1)
        lip = np.clip(1-11*seam, 0, 1)*chipped
        ridge = np.clip(1-19*np.abs(seam-.09), 0, 1)
        glint = ridge*np.clip(.61+.48*macro+.42*grain, 0, 1)*chipped
        arc = np.sin(45*np.sqrt((u-.59)**2+(v+.21)**2)+flake+.23*grain)
        polish = .053*macro+.024*arc+.031*grain+.37*portrait
        return _maps(.145*plane+polish+.28*glint-.182*lip+.016*dust,
                     .135*plane+.034*arc+.031*macro+.125*glint-.203*lip,
                     -.13*plane-.09*glint+.153*lip+.048*flake+.022*dust)

    # Snow Maiden's frost grows in windswept branches. The Enchantress
    # has much harder edges and translucent spear-shaped shards.
    bend = (.21 if snow else .062)*macro+.034*flake+.012*grain
    u, v, tint, seam = _facets(tile, 15, 6 if snow else 5, -.43, bend)
    keel = np.clip(1-6*np.abs(u), 0, 1)
    fracture = np.clip(1-10*seam, 0, 1)
    facets = .79*v-1.42*np.abs(u)+1.16*tint
    branches = np.maximum(0, np.cos(52*(v-.62*np.abs(u))+.56*grain))**4
    frost = np.clip(.58*grain+.81*dust-.38*macro-.25, 0, 1)
    if snow:
        rime = .113*branches+.093*keel+.126*frost
        return _maps(.066*macro+.042*flake+.43*portrait+.044*facets+rime,
                     .057*macro+.037*grain+.121*fracture+.067*facets+.74*rime,
                     .064*macro-.051*flake-.085*branches+.147*frost)
    edge = fracture*(.68+.21*flake)+.39*keel
    return _maps(.167*facets+.052*macro+.34*portrait+.177*edge+.092*frost,
                 .171*facets+.038*grain+.071*keel-.105*fracture+.086*branches,
                 -.16*facets+.045*flake-.14*edge+.129*frost)


def vapour(tile):
    """Curl the cloud into layered horizontal eddies around the Djinn's waist."""
    storm = tile.slot == 31
    plume = tile.noise(5)
    drift = tile.noise(10, 7)
    detail = tile.noise(38)
    grain = tile.noise(153)
    # Wind two bands around each local pressure minimum before folding
    # them over one another. Keep the slow roll visible at distant mips.
    x = tile.x + .042*drift+.008*detail
    y = tile.y + .063*plume+.023*drift+.004*detail
    wave = np.sin(15*x + 7*y+.43*plume)
    curl = np.sin(27*y + 2.45*wave+.51*drift)
    roll = 31*y+1.7*wave+1.14*np.sin(21*x+1.5*curl)+.11*detail
    cloud = np.cos(roll)
    core = .5+.5*cloud
    filament = np.cos(3.2*roll+.89*drift+.51*detail+.13*grain)
    fleck = np.sin(11*roll+.51*grain+detail)
    wisp = core*(.074*filament+.042*fleck+.036*grain)
    # Fine cold filaments collect around the dense folds in the Sultan's
    # thundercloud. Luminous arcs themselves belong to the geometry.
    charge = (.169 if storm else .092)*core**6*np.clip(.67+.52*plume, 0, 1)
    smoke = .059*plume+.031*drift+.09*cloud+.32*tile.pigment
    return _maps(smoke+wisp+charge+.35*tile.brush,
                 .104*cloud+.064*drift+.025*detail+.54*wisp+.24*charge,
                 -.087*cloud+.046*plume-.037*detail-.64*charge-.026*grain)


def serpent(tile):
    """Imbricated rhombic shields, with a folded rim and polished midrib."""
    queen = tile.slot == 33
    mottling = tile.noise(6)
    grain = tile.noise(94)
    fleck = tile.noise(359)
    # An integral lattice leaves the half scales at each mirrored boundary
    # aligned. The Naga Queen wears narrower, more closely fitted scales.
    x = tile.x*(10 if queen else 9)
    y = tile.y*(9 if queen else 8)
    # Bow each row over the preceding one, fading to the original axis
    # at a mirror boundary. Low frequency distortion follows the coil.
    bow = .05*np.cos(2*np.pi*x)+.028*mottling+.012*tile.noise(18)
    y = y + bow*np.clip(26*tile.y*(1-tile.y), 0, 1)
    right = x+y
    left = x-y
    i = np.floor(right+.5).astype(np.int32)
    j = np.floor(left+.5).astype(np.int32)
    right -= i
    left -= j
    variation = tile.rng.uniform(-1, 1, (i.max()+1, j.max()-j.min()+1)).astype(np.float32)
    tone = variation[i, j-j.min()]
    width = np.abs(right+left)
    length = right-left
    seam = np.maximum(0, 1-np.abs(length)-width)
    crease = np.maximum(0, 1-8*seam)
    bevel = np.maximum(0, 1-12*np.abs(seam-.145))
    keel = np.maximum(0, 1-5*width)
    facet = 1-width-.16*np.abs(length)+.18*length
    # Scalloped growth rings follow the free edge. A thin exposed lip
    # glints on one side of the joint, leaving a shadow under the overlap.
    growth = np.sin(57*(length+.59*width**1.4)+.48*grain+.32*fleck)
    polish = bevel*(.65+.46*length+.12*grain)+.32*keel
    gleam = (.19 if queen else .145)*polish
    return _maps(.135*facet+.068*tone+gleam-.30*crease+.031*mottling+
                 .026*growth+.016*fleck+.38*tile.pigment+.54*tile.brush,
                 .194*facet+.052*keel-.34*crease+.089*bevel+.027*growth+.028*tone,
                 -.17*facet-.097*polish+.18*crease+.044*mottling+.033*grain-.036*tone)


def _crust(tile, bed, chips, grain):
    """Broken earth and remelted rock share fissures, with different edges."""
    lava = tile.slot in (134, 135)
    clay = tile.slot == 81
    strata = tile.noise(41, 8)
    fault = .077*chips+.033*grain+.039*strata
    if lava:
        fault *= .39
    # Flat beds of packed sediment, loose clods or polygonal basalt.
    u, v, tint, gap = _facets(tile, 6 if clay or lava else 9, 12 if clay else 8,
                              -.23 if clay else .09, fault)
    plane = .74*u-.52*v+1.43*tint
    sand = tile.noise(416)
    pebble = np.clip(.46*chips+.69*grain+.63*sand-.71, 0, 1)
    pit = np.clip(-.54*grain-.63*sand-.59, 0, 1)
    crevice = np.clip(1-7*gap, 0, 1)
    if lava:
        # A cooled broken lip overhangs the bright molten fissure. The
        # Ravager has more fresh breaks than the Juggernaut's gauntlets.
        open_edge = np.clip((.92 if tile.slot == 135 else .64)+.33*bed+.23*chips, 0, 1)
        melt = np.maximum(0, 1-10*gap)*open_edge
        lip = np.maximum(0, 1-8*np.abs(gap-.146))
        clinker = pebble-.87*pit
        ash = .056*chips+.038*grain+.047*bed+.038*strata+.023*sand
        return _maps(.102*plane+.38*melt-.126*lip+ash+.42*tile.pigment,
                     .099*plane-.251*crevice+.064*lip+.059*chips+.112*clinker,
                     .066*bed+.055*chips+.084*clinker-.208*melt+.045*grain)
    # Earth Spirit is mostly friable loam. The elemental breaks into
    # heavier horizontal layers with hard rims and eroded undersides.
    fold = 68*tile.y-14*tile.x+2.8*bed+.92*chips+.43*grain
    ledge = np.sin(fold)-.44*np.cos(2*fold)
    deposit = (.058*ledge+.052*strata) if clay else (.043*strata+.056*bed)
    fracture = crevice*np.clip(.55-.43*chips, 0, 1)
    soil = .021*bed+.047*chips+.041*grain+.048*plane
    return _maps(deposit+soil+.116*pebble-.142*pit-.168*fracture+.33*tile.pigment,
                 deposit+.058*plane+.064*chips+.113*pebble-.146*pit-.19*fracture,
                 .056*strata+.046*bed-.076*pebble+.11*pit+.062*grain+.86*tile.brush)


def _ice(tile, drift, detail, grain):
    """Broad crystal faces broken by cleavage lines and trapped bubbles."""
    u, v, tint, gap = _facets(tile, 6, 5, -.19, .013*detail+.006*grain)
    face = 1.64*tint+.63*v-.91*np.abs(u+.33*v)
    bevel = np.clip(1-8*gap, 0, 1)
    split = np.maximum(0, 1-41*gap)
    inclusion = np.clip(grain+tile.noise(331)-1.51, 0, 1)
    # A change in the crystal grain turns the fine frost lines at a break.
    flutes = .021*tile.noise(11, 219)+.042*np.sin(111*(u+tint*v)+.49*detail)
    rime = .158*bevel-.076*split+.093*inclusion
    return _maps(.147*face+.043*drift+.4*tile.pigment+flutes+rime,
                 .188*face+.101*bevel-.165*split+.54*flutes+.023*grain,
                 -.138*face+.058*detail+.056*drift+.11*inclusion-.052*bevel)


def _current(tile, pressure, wake, grain):
    """Long air currents, turbulent thunderheads and rolling caps of water."""
    storm = tile.slot == 77
    water = tile.slot == 78
    eddy = tile.noise(11, 8)
    # The long axis follows the rising spiral of the air and water meshes.
    # Sweep the smaller curls along it so each crest rolls back on itself.
    bend = (.58 if water else 1.36 if storm else .44)*pressure
    x = 14*tile.x+1.12*eddy+bend
    y = 28*tile.y-15*tile.x+1.5*bend+.29*wake
    contour = y + (2.43 if water else 1.24)*np.sin(x+.73*np.sin(y*.62))
    contour += .51*np.sin(1.71*contour+.51*eddy)
    roll = np.cos(contour)
    streak = np.sin(3.21*contour+.55*eddy+.17*wake)
    spray = np.clip(.61*eddy+.49*grain+.61*wake, 0, 1)
    if water:
        # Broken, rough foam collects where two crossing fronts meet.
        # The smoother troughs catch a broader highlight.
        caustic = np.maximum(0, 1-3.1*np.abs(streak+.6*roll))
        foam = (.5+.5*roll)**5*(.47+.87*spray)
        return _maps(.093*roll+.049*pressure+.042*streak+.122*caustic+
                     .147*foam+.34*tile.pigment,
                     .133*roll+.046*eddy+.032*streak+.075*foam+.36*tile.brush,
                     -.083*roll-.062*caustic+.038*wake+.166*foam+.044*grain)
    if storm:
        # Warm lightning is geometry. Catch the scalloped lower borders
        # of its cloud bank here, leaving the centre in dense shadow.
        bulk = .78*pressure+.53*eddy+.32*wake
        billows = np.abs(bulk+.22*roll)
        silver = np.maximum(0, 1-3.35*billows)
        return _maps(-.128*billows+.08*silver+.058*roll+.035*grain+.51*tile.pigment,
                     -.131*billows+.033*grain+.05*roll+.053*pressure,
                     .092*billows-.04*silver+.066*wake-.041*streak)
    silk = .042*streak+.019*np.sin(10.3*contour+grain)
    return _maps(.103*roll+.05*pressure+silk+.48*tile.pigment+.036*wake,
                 .088*roll+.072*pressure+.052*eddy+.56*silk+.34*tile.brush,
                 -.082*roll-.034*streak+.058*pressure-.039*wake+.031*grain)


def _flames(tile, heat, sparks, grain):
    """Rising tongues of flame with a hot filament on the inner curl."""
    efreet = tile.slot == 212
    # The Efreet's smoke twists around the waist. Fire spirits and
    # elementals have upright ribbons with slender or broader centres.
    along, across = (tile.x, tile.y) if efreet else (tile.y, tile.x)
    shear = tile.noise(9)
    edge = (41 if tile.slot == 82 else 29)*across - 9*along
    edge += 1.89*heat + .84*shear+.23*sparks
    edge += 1.47*np.sin(13*along+.77*edge+.41*shear)
    flame = np.cos(edge)
    wisp = np.sin(3*edge+1.23*heat+.32*sparks+.12*grain)
    core = (.5+.5*flame)**7*np.clip(.76+.41*shear, 0, 1)
    ash = .036*grain+.052*sparks+.075*heat if efreet else .023*grain+.037*heat
    return _maps(.082*flame+.047*wisp+.154*core+ash+.42*tile.pigment,
                 .106*flame+.05*shear+.036*wisp+.025*sparks+.4*tile.brush,
                 -.081*flame-.094*core+.047*heat+.049*sparks)


def _flux(tile, field, wisps, grain):
    """Luminous pearl films, threaded jewel cores and charged star fields."""
    ripple = tile.noise(12)
    if tile.slot in (74, 75):
        # Wide opal bands continue under the metal armillary rings. Avoid
        # painting an iris into the repeating surface of the Worldwatcher.
        curve = 26*tile.y+3*np.cos(8*tile.x+.55*field)+1.4*field+.42*ripple
        crossing = np.cos(14*tile.x+.58*curve+.7*ripple)
        film = np.cos(curve+.76*crossing+.17*wisps)
        pearly = np.maximum(0, film)**6*(.73+.39*crossing)
        gleam = (.116 if tile.slot == 75 else .071)*pearly
        return _maps(.067*film+.068*crossing+.059*field+gleam+.51*tile.pigment+.031*grain,
                     .072*film+.059*field+.049*ripple+.041*crossing+.37*tile.brush,
                     -.089*film-.061*crossing+.034*wisps-.49*gleam)
    # The two cloaked casters use this finish on their magical accents.
    # The Void and Energy bodies have branching currents beneath the skin.
    charge = {84: .76, 85: 1.04, 86: .57, 87: 1.36}[tile.slot]
    drift = .66*field+.51*ripple+.18*wisps+.042*grain
    column = 18*tile.x-7*tile.y+1.73*field+.57*ripple
    spiral = np.sin(column+.54*np.sin(16*tile.y+drift))
    fold = np.abs(spiral+.59*drift)
    line = np.maximum(0, 1-6*fold)
    corona = np.maximum(0, 1-1.6*fold)
    stars = np.maximum(0, tile.noise(378)+.45*wisps-1.81)
    if tile.slot == 86:
        stars += np.maximum(0, tile.noise(126)-1.51)
    thread = charge*(.185*line+.081*corona)
    return _maps(.071*field+.058*spiral+.041*ripple+.089*stars+thread+.39*tile.pigment,
                 .082*spiral+.064*field+.52*thread+.05*wisps+.29*tile.brush,
                 -.069*ripple-.059*field-.77*thread+.045*grain)


def elemental(tile):
    """Signed albedo, relief and roughness for the Conflux and molten kin."""
    broad = tile.noise(5)
    detail = tile.noise(32)
    grain = tile.noise(156)
    if tile.slot in (80, 81, 134, 135):
        return _crust(tile, broad, detail, grain)
    if tile.slot == 79:
        return _ice(tile, broad, detail, grain)
    if tile.slot in (76, 77, 78):
        return _current(tile, broad, detail, grain)
    if tile.slot in (82, 83, 212):
        return _flames(tile, broad, detail, grain)
    return _flux(tile, broad, detail, grain)
