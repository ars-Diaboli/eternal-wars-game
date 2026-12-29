"""Offline forged metal and four-in-one mail material maps.

The existing mesh provides the base metal colour. Return signed changes to
value, surface height and roughness, in the same order for either weave.
"""
from math import cos, sin

import numpy as np
from PIL import Image, ImageDraw


# Corresponds to portrait slots in panels.csv. The iron golem and the field
# weapons retain mill scale and pitting. Gold filigree and celestial plate
# are burnished and pick up much finer marks from polishing.
_FIELD = {0, 2, 4, 6, 18, 20, 22, 24}
_GILT = {8, 9, 10, 11, 16, 17, 26, 27, 28, 29, 30, 31, 32, 33}
#                           wear   oxide   dent   scuff
_SURFACES = {
    'iron':                 (1.25, 1.22, 1.25, 1.21),
    'golem':                (1.48, 1.7,  1.57, 1.42),
    'steel':                (1.00,  .73, 1.00, 1.00),
    'gold':                 ( .71,  .36,  .57,  .67),
    'polished':             ( .82,  .53,  .71,  .84),
    'chased':               ( .72,  .42,  .62,  .66),
    'gilded':               ( .64,  .38,  .68,  .53),
    'burnished':            ( .74,  .29,  .54,  .76),
    'damask':               ( .91,  .63,  .74,  .94),
    'fire_scale':           (1.14, 1.14, 1.11, 1.02),
    'patina':               (1.04, 1.06,  .94,  .96),
    'battered':             (1.29, 1.24, 1.36, 1.48),
    'scales':               ( .97,  .95,  .91,  .79),
}

# Slot groups from panels.csv. A creature's equipment determines the finish,
# including the metal fittings on otherwise organic or elemental actors.
_TREATMENT = {
    # Sylvan dancers' masks, bow furniture, diadems and silver horse tack.
    'chased': (56, 57, 59, 60, 61, 62, 63, 64, 65, 66, 67, 68, 69, 110),
    # Celestial instruments, royal dragons, ceremonial armour and golden golem.
    'gilded': (72, 73, 74, 75, 84, 85, 92, 95, 107, 113, 128, 129, 131,
               136, 137, 145, 153, 167, 212, 213),
    'burnished': (76, 77, 78, 79, 86, 87, 112, 149, 155, 169, 196, 197, 200, 201),
    # Blackened dungeon weaponry and the vampire courts' watered blades.
    'damask': (90, 91, 96, 97, 98, 99, 101, 102, 103, 104, 105, 114, 146, 147),
    'fire_scale': (82, 83, 108, 120, 121, 122, 123, 124, 125, 126, 127,
                   130, 132, 133, 134, 135, 203, 204, 210, 211),
    # Weathered fittings of the dead and green crust on swamp bronzes.
    'patina': (58, 70, 71, 88, 89, 93, 138, 139, 140, 141, 142, 143, 148, 150,
               151, 152, 154, 174, 175, 176, 177, 178, 179, 184, 185, 198, 199,
               205, 206),
    # Stronghold axes, hammers, wolf tack and the travellers' worn tools.
    'battered': (80, 81, 94, 100, 156, 157, 158, 159, 160, 161, 162, 163, 164,
                 165, 166, 168, 170, 171, 172, 173, 192, 193, 194, 195, 202,
                 207, 208, 209),
    'scales': (106, 109, 111, 144, 180, 181, 182, 183, 186, 187, 188, 189, 190, 191),
}
_FINISH = {slot: name for name, slots in _TREATMENT.items() for slot in slots}


def _surface(slot):
    if slot in _FINISH:
        return _SURFACES[_FINISH[slot]]
    if slot == 24:
        return _SURFACES['golem']
    if slot in _FIELD:
        return _SURFACES['iron']
    if slot in _GILT:
        return _SURFACES['gold']
    if slot in (13, 15, 21, 23, 25, 35):
        return _SURFACES['polished']
    return _SURFACES['steel']


def _signed(*planes):
    """Remove colour drift between pieces. Clamp only the deepest scars."""
    for p in planes:
        p -= p.mean(dtype=np.float64)
        np.clip(p, -.48, .48, out=p)
    return planes


def _scores(tile, wear):
    """Groups of tapering scratches from the same stroke across the metal."""
    rng = tile.rng
    h, w = tile.x.shape
    marks = Image.new("L", (w, h))
    pen = ImageDraw.Draw(marks)
    bias = rng.uniform(-1.5, 1.5)
    for i in range(round(185*wear)):
        a = bias + rng.normal(0, .28 if i%4 else 1.7)
        u, v = cos(a), sin(a)
        x, y = rng.uniform(0, w), rng.uniform(0, h)
        reach = rng.uniform(.017, .11 if i%5 else .22)*w
        wide = rng.uniform(.00055, .0028)*w
        bend = rng.normal(0, reach*.044)
        for j in range(1 if i%4 else 4):
            span = reach*rng.uniform(.65, 1.06)
            strength = rng.uniform(.28, 1.)/(1+.38*j)
            radius = wide/(1+.4*j)
            start = (x, y)
            for k in range(1, 8):
                t = k/7
                lift = t*t*bend
                q = x+u*t*span-v*lift, y+v*t*span+u*lift
                falloff = sin((k-.5)*np.pi/7)
                pen.line([start, q], fill=int(255*strength*falloff),
                         width=max(1, round(radius*falloff)))
                start = q
            shift = rng.uniform(.002, .008)*w
            x, y = x-v*shift, y+u*shift
    return np.asarray(marks, dtype=np.float32)*(1/255)


def _toolwork(tile, tone, height, rough, cloud, grain, tooth, stamp, scale):
    """Relief, wear and polish in the actor's metal. Colour stays on the mesh."""
    finish = _FINISH[tile.slot]
    x, y = tile.x, tile.y
    phase = np.pi*2
    if finish == 'chased':
        # A graver cuts tapering leaves in pairs alongside a sinuous stem.
        # The polished lip catches light above the dark, recessed cuts.
        along = 3*y+.13*x+.016*cloud
        across = 3*x+.072*np.sin(phase*along)+.017*cloud
        w = (across+.5) % 1-.5
        t = (along+np.float32(.5)*(w < 0)) % 1
        # Each leaf slopes away from the stem. Narrow the tip to a point
        # and retain a fine vein between the two chased edges.
        vein = abs(w)-.277*t
        width = .103*np.maximum(0, np.sin(np.pi*t))**1.35
        distance = np.minimum(abs(w), abs(abs(vein)-width))
        groove = np.clip(1-distance*51, 0, 1)
        lip = np.clip(1-abs(distance-.029)*64, 0, 1)
        leaf = np.clip((width-abs(vein))*17, 0, 1)
        spine = leaf*np.clip(1-abs(vein)*63, 0, 1)
        tone += .13*lip-.153*groove+.068*leaf+.124*spine
        height += .067*lip-.14*groove+.083*leaf+.068*spine
        rough += .094*groove-.075*leaf-.077*lip-.066*spine
    elif finish == 'gilded':
        # Double-beaded annuli impressed into gold. Larger stamped sun
        # bosses on the golden golem read across the broad chest plates.
        golem = tile.slot == 213
        n = 2 if golem else 4
        u = (n*x+.025*cloud) % 1-.5
        v = (n*y+.018*stamp) % 1-.5
        radius = np.sqrt(u*u+v*v)
        ray = np.cos((12 if golem else 8)*np.arctan2(v, u))
        border = np.clip(1-abs(radius-.37)*33, 0, 1)
        bead = np.clip(1-abs(radius-.318)*57, 0, 1)
        disk = np.clip((.3-radius)*6.2, 0, 1)
        centre = np.clip(1-radius*10, 0, 1)
        flutes = disk*(.52+.48*ray)*(1-centre)
        width = 1.24 if golem else .83
        emboss = width*(.13*border+.11*bead+.18*flutes+.21*centre)
        tone += emboss-.07*disk
        height += emboss-.055*disk
        rough -= .64*emboss
    elif finish == 'burnished':
        # Sweeping arcs from the polishing wheel are clearest on the
        # thunder thanes' wide axe heads and the cold silver fittings.
        r = np.sqrt((x-.29)**2+(y-.8)**2)
        bands = np.sin(phase*(22*r+.19*cloud+.035*grain))
        buff = np.clip(.45+.24*stamp+.15*grain, 0, 1)
        tone += .061*buff*bands+.037*cloud
        height += .032*bands*buff-.024*cloud
        rough -= .074*buff*bands+.059*cloud
    elif finish == 'damask':
        # Folded layers are etched at different rates, with tighter
        # whorls where the smith ground into a hammer depression.
        layer = phase*(9*y+1.8*x+.44*cloud+.13*stamp)
        flow = np.cos(layer)+.44*np.cos(2.6*layer+.25*grain)
        tone += .077*flow
        height += .038*flow
        rough -= .049*flow
    elif finish == 'fire_scale':
        # Broken black oxide over bright metal. Leave exposed narrow
        # fracture lines along the edges of the heat-blistered flakes.
        split = abs(stamp+.29*cloud+.14*grain+.039*tooth)
        fissure = np.clip(1-6.8*split, 0, 1)
        rim = np.clip(1-8.1*abs(split-.19), 0, 1)
        flake = np.clip(.58*split+.34*scale, 0, 1)
        tone += .25*fissure-.112*rim-.084*flake
        height += .067*rim-.172*fissure+.04*flake
        rough += .087*flake-.14*fissure
    elif finish == 'patina':
        # Corrosion creeps into the hollows. Plate kept in service on
        # the two mounted knights retains more polished metal at the edges.
        amount = .71 if tile.slot in (150, 151) else 1.
        crust = np.clip(1.43*scale+.32*grain+.16*tooth-.28, 0, 1)
        edge = np.maximum(0, 1-3.1*abs(crust-.54))
        tone += amount*(.065*edge-.114*crust)
        height += amount*(.041*edge+.086*crust)
        rough += amount*(.115*crust-.041*edge)
    elif finish == 'battered':
        # Deep glancing blows flatten the middle and raise bright lips.
        gouge = tile.noise(41, 12)+.44*stamp+.26*grain
        cut = np.clip(1.7*(gouge-1.11), 0, 1)
        lip = np.maximum(0, 1-4*abs(gouge-1.16))
        tone += .156*lip-.096*cut
        height += .086*lip-.174*cut
        rough += .056*cut-.093*lip
    elif finish == 'scales':
        # Overlapping plate edges and a burnished ridge on each scale.
        row = 7*y+.052*cloud
        u = (6*x+.5*np.floor(row)+.018*grain) % 1-.5
        edge = abs((row+.89*u*u) % 1-.52)
        seam = np.clip(1-edge*16, 0, 1)
        lip = np.clip(1-abs(edge-.074)*24, 0, 1)
        ridge = np.maximum(0, 1-3*abs(u))
        tone += .085*lip-.13*seam+.055*ridge
        height += .065*lip-.087*seam+.067*ridge
        rough += .082*seam-.071*lip


def metal(tile):
    """Broad planishing facets survive mips. Smaller scars break up close highlights."""
    wear, oxide, dent, scuff = _surface(tile.slot)
    cloud = tile.noise(6)
    grain = tile.noise(73)
    tooth = tile.noise(246)
    # A shallow hammer dimple has a flattened centre and an upset rim.
    # Combine two stamp sizes to avoid a regular pattern of identical dents.
    stamp = tile.noise(19) + .38*tile.noise(42)
    cup = np.clip((stamp-.32)*1.13, 0, 1)
    lip = np.maximum(0, 1-abs(stamp-.47)*2.65)
    forge = lip*.064-cup*.16
    # Patchy dark scale collects in the hollows. Erosion opens small pinholes
    # preferentially within those patches, leaving bright flecks at their lips.
    scale = np.clip(.84*cloud+.38*stamp+.41*grain+.26*tooth-.58, 0, 1)
    pore = tooth+.57*grain+.81*scale
    pit = np.clip(1.48*(pore-1.64), 0, 1)
    burr = np.maximum(0, 1-abs(pore-1.52)*3.3)
    # The directional grain of the final rubbing is finer than the hammer.
    brush = tile.noise(427, 27) if tile.slot % 2 else tile.noise(31, 392)
    stroke = _scores(tile, scuff)
    # A burnished groove is bordered by two irregular bright edges.
    raised = np.maximum(np.roll(stroke, 1, axis=0), np.roll(stroke, 1, axis=1))
    raised = np.maximum(raised-stroke, 0)
    grit = tile.rng.standard_normal(tile.x.shape, dtype=np.float32)
    fleck = .052*burr-.18*pit
    portrait = np.clip(tile.pigment, -.2, .2)*.61+tile.brush*.54
    tone = (portrait + .025*cloud + .024*brush + wear*(.033*grain+.022*grit)
            + oxide*(fleck-.083*scale) + .52*dent*forge
            + scuff*(.29*raised-.205*stroke))
    height = (dent*forge + oxide*(.76*fleck-.039*scale)
              + .018*grain+.013*tooth+.008*brush+.004*grit
              + scuff*(.099*raised-.163*stroke)+.15*tile.brush)
    rough = (oxide*(.131*scale+.12*pit)+.047*grain+.024*tooth
             + .033*brush-.035*cloud-.38*tile.pigment
             - scuff*(.22*stroke+.093*raised))
    if tile.slot in _FINISH:
        _toolwork(tile, tone, height, rough, cloud, grain, tooth, stamp, scale)
    return _signed(tone, height, rough)


def mail(tile):
    """Project two staggered families of inclined rings.

    Each ellipse overlaps the two links above and the two below. Alternating
    the inclination swaps the uppermost wire at the two intersections of
    each pair. The companion height field follows the actual visible wire.
    """
    wear, oxide, _, _ = _surface(tile.slot)
    # A slight variation of pitch within the drape, vanishing on the edges.
    x = tile.x*10 + .085*tile.noise(5)*tile.x*(1-tile.x)
    y = tile.y*13 + .11*tile.noise(4)*tile.y*(1-tile.y)
    # Work in units of one horizontal link spacing. Rows one pitch apart
    # have a half-link offset. Links of the same family never overlap.
    diameter = np.clip(.167+.006*tile.noise(31), .154, .18)
    noise = tile.noise(144)

    def wire(odd):
        dx = (x+(.5 if not odd else 0)) % 1 - .5
        dy = ((y+(0 if odd else 1)) % 2 - 1)*(10/13)
        u, v = dx/.414, dy/.704
        radius = np.sqrt(u*u+v*v)
        # Approximate signed distance to the ellipse along its own normal,
        # keeping the wire thickness constant on the ends and flanks.
        dist = (radius-1)*(.414+.29*v*v/(.001+radius*radius))
        f = dist/(.5*diameter)
        roundness = np.sqrt(np.maximum(0, 1-f*f))
        # A small peened rivet closes the front flank of each ring.
        side = -1 if odd else 1
        pin = np.maximum(0, 1-((dx*side-.394)**2+(dy+.211)**2)*262)
        depth = side*.414*dx+.102*roundness+.048*pin
        mask = np.clip(3.9-3.55*abs(f), 0, 1)
        return depth, mask, roundness+.41*pin

    a, ma, ra = wire(False)
    b, mb, rb = wire(True)
    # Antialias the leading edge even where another link passes underneath.
    front = np.where(a > b, ma, 1-mb)
    z = front*a+(1-front)*b
    arc = front*ra+(1-front)*rb
    cover = ma+mb-ma*mb
    # The oxidized inner radius frames the polished crown. Vary the patina
    # slowly across whole rows so the weave survives at mid-distance.
    patina = tile.noise(8)
    bright = cover*(.102+.148*arc+.44*z)
    tone = (bright+.36*tile.pigment+.43*tile.brush+.025*wear*noise
            - .041*oxide*patina)
    height = cover*(.108+.6*z+.056*arc)+.009*noise+.012*patina
    rough = -.57*bright+.034*oxide*patina+.021*wear*noise-.19*tile.brush
    return _signed(tone, height, rough)
