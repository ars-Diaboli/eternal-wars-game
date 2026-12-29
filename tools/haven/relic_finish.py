"""Portrait-derived surface maps for skeletal remains, living wood and shell.

The material sampler projects about .43 bind units per tile, with Y upright.
Only the relief is directional. Lighting and the base colour come from the mesh.
"""
from math import tau

import numpy as np


def _maps(value, height, roughness):
    """Keep projected patches neutral when reduced to their smallest mip."""
    for channel in (value, height, roughness):
        channel -= channel.mean(dtype=np.float64)
        np.clip(channel, -.48, .48, out=channel)
    return value, height, roughness


def bone(tile):
    """Porous dry bone, ridged keratin, longitudinal tusk grain or enamel."""
    aged = 138 <= tile.slot <= 155 or tile.slot in (198, 199)
    horn = tile.slot in (58, 59, 94, 95, 122, 123, 132, 133, 136, 137, 186, 187)
    ivory = tile.slot in (69, 172, 173, 202)
    wash = tile.noise(6)
    chalk = tile.noise(29)
    dust = tile.noise(279)
    fibre = tile.noise(24, 164)
    grain = tile.noise(9, 47)
    # Fine longitudinal checks open only where the hard outer coat is worn.
    fissure = tile.noise(8, 24)+.067*chalk+.023*fibre
    split = np.exp(-132*fissure*fissure)*np.clip(.26+.52*wash+.31*grain, 0, 1)
    matrix = .54*tile.pigment+.61*tile.brush+.049*wash+.041*grain
    polish = .067*tile.noise(11, 6)-.062*wash-.039*fibre
    if aged:
        # Exposed cancellous patches hold soil. A narrow, chalky collar
        # survives around the larger cavities on skulls and vertebrae.
        erosion = np.clip(.46+.49*tile.noise(13)+.29*chalk, 0, 1)
        sponge = tile.noise(88)+.34*dust
        holes = np.clip(1.64*sponge-1.09, 0, 1)*erosion
        rim = np.exp(-22*(sponge-.57)**2)*erosion
        powder = np.clip(.85*chalk+.69*dust-1.22, 0, 1)
        damage = .092*rim-.303*holes-.216*split
        return _maps(matrix+.039*chalk+.097*powder+.78*damage-.068*erosion,
                     damage+.055*chalk+.049*fibre+.036*dust+.035*grain,
                     .72*polish+.115*erosion+.141*holes+.087*split+.061*dust)

    x = tile.x+.024*tile.noise(3, 5)
    y = tile.y+.022*tile.noise(6, 3)
    if horn:
        # Successive ridges have a steep shadowed root and a rubbed lip.
        phase = tau*(13*y+.047*chalk+.016*fibre)
        root = np.exp(-8*(1-np.cos(phase)))
        lip = np.exp(-4*(1-np.cos(phase-.91)))
        growth = .107*lip-.235*root+.033*np.sin(phase)
    elif ivory:
        # Faint intersecting arcs visible through the smooth tusk surface.
        cross = np.cos(tau*(31*x+19*y))*np.cos(tau*(27*x-23*y))
        growth = .055*cross+.046*tile.noise(8, 82)
    else:
        # Transverse enamel lines fade between narrow vertical furrows.
        growth = .042*np.cos(tau*57*y+.38*chalk)+.05*tile.noise(5, 121)
    relief = growth+.068*fibre+.038*grain+.032*dust-.168*split
    return _maps(matrix+.045*chalk+.6*relief+.021*dust,
                 relief, polish+.041*dust-.53*growth+.134*split)


def bark(tile):
    """Corky vertical plates with raised shoulders, splinters and lichen."""
    elder = tile.slot == 71
    wash = tile.noise(6)
    flake = tile.noise(46, 75)
    grit = tile.noise(263)
    # Divert the grain around a branch scar. The knot stays away from the
    # mirrored borders, where a strong isolated mark would appear doubled.
    cx, cy = tile.rng.uniform(.25, .75, 2).astype(np.float32)
    u = (tile.x-cx)*11
    v = (tile.y-cy)*6
    radius = np.sqrt(u*u+v*v)+.043*flake
    knot = np.exp(-1.6*radius*radius)
    bend = tile.x-.095*u*knot+.028*tile.noise(4, 5)+.004*tile.noise(14, 18)
    # Coarse interlocking strips split along multiple grain lines. Short
    # cross breaks interrupt long splits as the ridges shed their scales.
    grain = (13 if elder else 18)*bend+.23*tile.noise(8, 13)+.046*flake
    line = np.abs(grain-np.rint(grain))
    groove = np.exp(-91*line*line)
    shoulder = np.exp(-128*(line-.16)**2)
    lifting = tile.noise(11, 34)
    cross = np.exp(-72*(tile.noise(28, 12)+.097*flake)**2)
    check = cross*np.clip(.34+.61*lifting, 0, 1)
    web = np.cos(tau*(6.78*grain+.16*lifting+.037*grit))
    ridges = .068*shoulder-.211*groove-.156*check+.036*web
    scar = knot*(.124*np.sin(23*radius)-.21*np.exp(-28*radius*radius))
    crust = np.clip(.95*wash+.71*flake+.47*grit-(.44 if elder else 1.06), 0, 1)
    value = (.64*tile.pigment+.63*tile.brush+.038*wash+.033*lifting+
             .72*ridges+.075*crust+.033*flake+.68*scar)
    height = ridges*(1.12-.66*knot)+scar+.042*lifting+.031*grit+.035*crust
    rough = .053*wash+.04*flake+.048*grit+.09*crust-.64*ridges-.21*scar
    return _maps(value, height, rough)


def chitin(tile):
    """Polished wing cases, pitted spider armour and weathered carapaces."""
    insect = tile.slot in (180, 181)
    brittle = 120 <= tile.slot <= 137 or tile.slot in (144, 145, 210, 211)
    wash = tile.noise(6)
    patch = tile.noise(17)
    chip = tile.noise(83)
    grain = tile.noise(337)
    # Undulating growth lines run towards the tips of the shell plates.
    # Each sculpted plate supplies its own silhouette and edge bevel.
    sweep = tile.x+.063*tile.noise(5, 4)+.008*patch
    rib = np.cos(tau*19*sweep+.31*chip)
    grain_angle = 86*sweep+13*tile.y+.17*tile.noise(16)
    striae = np.cos(tau*grain_angle+.38*chip+.22*grain)
    wax = np.clip(.56+.36*wash-.32*patch, 0, 1)
    shine = np.clip(.7*rib+.52*striae+.45*chip-.52, 0, 1)*wax
    # Punctures in the wax reveal a matte layer. Dry or scorched plates
    # also carry fine fractures connecting areas of heavy abrasion.
    fleck = tile.noise(134)+.26*grain
    pit = np.clip(1.52*fleck-1.16, 0, 1)
    collar = np.exp(-19*(fleck-.64)**2)
    abrasion = np.clip(.48+.46*patch+.39*chip, 0, 1)
    crack = np.exp(-64*(tile.noise(13, 19)+.097*chip+.021*grain)**2)*abrasion
    cut = (.071*collar-.238*pit)*(.51 if insect else 1)
    cut -= (.266 if brittle else .11)*crack
    # Abrasion interrupts the ridges. Intact glossy fields retain a
    # shallow secondary groove just behind each convex growth band.
    ridge = (.081 if insect else .046)*(rib+.33*(1-2*rib*rib))
    ridge = ridge*(1-.68*abrasion)+.034*striae
    value = (.58*tile.pigment+.62*tile.brush+.051*wash+.041*chip+
             .54*ridge+.138*shine+.71*cut-.063*abrasion)
    height = ridge+.058*chip+.028*grain+cut+.038*patch
    rough = .048*patch+.039*grain-.102*wax-.143*shine-.55*cut+.055*abrasion
    return _maps(value, height, rough)
