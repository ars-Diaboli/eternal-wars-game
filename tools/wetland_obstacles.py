"""Anchored floodplain trees, drowned masonry and plant rafts. The local flood surface is y=0."""
from math import cos, sin, tau

import numpy as np

from marsh_plants import GREEN, canopy, knees, pads, rushes
from obstacle_parts import BARK, FLINT, MOSS, PEAT, UP, paint, radial
from woodland_obstacles import fallen, fungus, nest, roots, snag


def ledge(s, centre, length, width, height, angle=0, *, timber=False, lean=0):
    """A squared block with cut corners, chipped crown and independently tilted courses."""
    u = s.u
    axis, side = radial(angle), radial(angle+tau/4)
    shape = [(-1,-.77), (-.9,-1), (.84,-1), (1,-.81), (1,.83), (.78,1), (-.84,1), (-1,.76)]
    key = 'bark' if timber else 'rock'
    colour = (BARK if timber else FLINT)*u(.75, 1.16)
    for j, (t, inset) in enumerate([(0,.96), (.16,1), (.9,1), (1,.91)]):
        ring = []
        for i, (x, z) in enumerate(shape):
            f = inset*u(.985 if timber else .91, 1.04)
            pos = centre+axis*x*length*f*.5+side*z*width*f*.5+UP*(height*t+lean*x)
            ring.append(s.point(pos, colour*(.76+.38*t)*u(.91, 1.08), ((z+1)/2, (x+1)/2)))
        if j:
            s.strip(key, prev+[prev[0]], ring+[ring[0]])
        prev = ring
    top = s.point(centre+UP*height, colour*1.14, (.5, .5))
    for j in range(8):
        s.tri(key, prev[j-1], top, prev[j])


def masonry(s, k):
    u = s.u
    if k == 'lost_landing':
        for x in (-.64, -.04, .56):
            for z in (-.235, .235):
                s.tube([[x,-.21,z],[x,.14,z],[x+.035,u(.34,.59),z]], [.061,.055,.046], n=9, split=.081)
        for z in (-.211, .211):
            ledge(s, [0,.151,z], 1.69, .1, .113, timber=True, lean=-.036)
        for j in range(13):
            if j in (2, 5, 6):
                continue
            ledge(s, [(j-6)*.123,.235-.0058*j,.01], u(.48,.78), .107, .052, tau/4+u(-.11,.11),
                  timber=True, lean=u(-.042,.042))
        ledge(s, [.21,.086,.416], .82, .132, .063, -.45, timber=True, lean=.154)
    elif k == 'sunken_arcade':
        for i in range(3):
            x = -.69+i*.68
            for j in range(4 if i != 2 else 2):
                ledge(s, [x+.015*j,.164*j-.09,0], .24,.34,.166, u(-.13,.14))
        for j in range(13):
            t = j*tau/24
            p = [-.34+.336*cos(t), .496+.364*sin(t), .014]
            ledge(s, p, .116, .344, .159, lean=.046*cos(t))
        for j in range(3):
            ledge(s, [.028+.06*j, .558+.064*j, 0], .177, .317, .128)
    elif k == 'fallen_flutes':
        for i in range(8):
            ledge(s, [-.66+.182*i, .07+.02*i, -.075], .167, .411, .19, u(-.07,.04))
        for j in range(11):
            a = tau*j/11
            start = np.array([-.71,.141,-.07])+[0, .155*cos(a), .155*sin(a)]
            s.tube([start, start+[1.12,.137,0], start+[1.39,.154,.02]], [.053,.049,.043], FLINT, 6, key='rock')
        ledge(s, [-.694,.065,-.064], .221,.535,.351)
    elif k == 'river_oracle':
        # The surviving eye sockets, brows, nose and lips of a half-buried carved head.
        s.rock([0,-.18,0], (.51,1.01,.41), FLINT, n=23, lean=-.14)
        ledge(s, [-.061,.717,0], .905, .673,.126, .11, lean=-.062)
        for i in range(7):
            s.rock([.295*cos(i), .677, .283*sin(i)], (.148, u(.127,.263), .159), FLINT*.78)
        for sign in (-1, 1):
            ledge(s, [.19*sign,.529,.349], .35,.198,.099, lean=.042*sign)
            s.rock([.195*sign,.409,.369], (.148,.112,.079), PEAT*.52, n=11)
            s.rock([.27*sign,.17,.306], (.201,.179,.172), FLINT, n=11)
        s.rock([0,.297,.394], (.106,.314,.144), FLINT, n=15)
        ledge(s, [0,.144,.423], .329, .13,.073, lean=-.026)
    for j in range(13):
        ledge(s, [u(-.75,.8),-.049,u(.26,.41)], u(.117,.252),.164,u(.1,.197),u(-.9,.9))
    rushes(s, [-.47,-.04,.26], .529, count=11, species='reed')


def planting(s, k):
    u = s.u
    if k == 'tidal_rice':
        # A breached bund and wading gaps between irregular groups of panicles.
        for j in (-1, 1):
            for i in range(3):
                s.rock([j*.72,-.209,(i-1)*.52], (.14,.32,.384), PEAT, 'soil', n=13)
        for i in range(5):
            for j in range(5):
                if (i,j) in ((0,3),(2,0),(3,2)):
                    continue
                rushes(s, [(i-2)*.253+u(-.042,.042),-.051,(j-2)*.261+u(-.06,.06)],
                       u(.327,.518), count=7, species='rice')
        for j in range(4):
            x = -.69+j*.46
            s.tube([[x,-.16,-.71],[x+u(-.08,.04),u(.223,.378),-.71]], [.031,.024], n=7, split=.023)
        ledge(s, [0,.139,-.702], 1.44,.04,.063, timber=True, lean=.011)
    elif k == 'tidal_lotus':
        pads(s, 0, 0, 12, .33, .021, seed=True)
    else:
        species = {'papyrus_bar': 'papyrus', 'pickerel_marsh': 'pickerel', 'rush_spit': 'sedge',
                   'reed_crescent': 'reed', 'windrush': 'reed', 'tidal_silt': 'sedge',
                   'tidal_arrowhead': 'arrow'}[k]
        count = 3 if k == 'tidal_arrowhead' else 11 if species in ('papyrus','pickerel') else 17
        for j in range(count):
            x = j/(count-1)-.5
            z = x*x*1.38-.16 if k == 'reed_crescent' else u(-.18, .18)
            p = [x*(.58 if species == 'arrow' else 1.492), -.042, z]
            h = (.647-.384*abs(x))*u(.51, 1.33)
            rushes(s, p, h, count=2 if species == 'arrow' else 7 if k == 'windrush' else 8,
                   species=species, wind=.245 if k == 'windrush' else u(-.089, .095))
        if k == 'tidal_silt':
            for j in range(7):
                s.rock([u(-.61,.62),-.152,u(-.11,.09)], (.35,.271,.155), PEAT, 'soil', n=12)


def build(s):
    k, u = s.name, s.u
    plants = ('papyrus_bar', 'pickerel_marsh', 'reed_crescent', 'rush_spit', 'windrush')
    forest = ('bald_cypress','copper_cypress','red_mangrove','curtain_willow',
              'stilt_thicket','rockbound_mangrove','willow_stool','tide_arch')
    # Break the waterline in separate shoals, with open water reaching between them.
    for j in range(6):
        x = (j-2.5)*.216
        height = u(.194,.267) if k not in plants else u(.145,.211)
        s.rock([x,-.21,.13*sin(j*2.4)], (u(.21,.36),height,u(.24,.395)), PEAT, 'soil', n=12)
    if k in forest:
        count = 2 if k in ('copper_cypress','stilt_thicket','tide_arch') else 1
        for j in range(count):
            canopy(s, (j-.5)*.811 if count == 2 else -.044, -.052, 1.63 if j == 0 else 1.29,
                   k in ('curtain_willow', 'willow_stool'), 2860 if count==1 else 2170)
        if k == 'tide_arch':
            s.tube([[-.44, .23, .14],[-.26,.62,.22],[.02,.715,.274],[.28,.619,.189],[.46,-.106,.151]],
                   [.116,.092,.126,.112,.083], n=11)
        if k in ('red_mangrove','stilt_thicket','rockbound_mangrove'):
            for j in range(14):
                a = j*2.4
                base = np.array([(.407 if j%2 else -.407) if count==2 else -.044,0,-.052])
                reach = u(.33,.56)
                s.tube([base+UP*u(.41,.69), base+radial(a)*reach*.56+UP*u(.28,.55),
                        base+radial(a+.14)*reach*.81+UP*.211, base+radial(a+.33)*reach-UP*.16],
                       [.052,.033,.021,.009], paint('874c37')*u(.68,1.11), 6)
        if 'cypress' in k:
            knees(s, 0, .014, 14)
            if k == 'bald_cypress':
                for j in range(16):
                    a = j*2.4
                    p = radial(a)*u(.22,.47)-UP*.093
                    s.rock(p, (.17, u(.14,.28), .15), MOSS, 'soil', n=9)
                for j in range(4):
                    rushes(s, radial(2.4*j)*.4-UP*.049, .396)
        if k == 'rockbound_mangrove':
            for j in range(11):
                s.rock(radial(2.4*j)*.57-UP*.17, (.168,u(.24,.73),.21), FLINT)
        if k == 'willow_stool':
            snag(s, np.array([.041,0,.231]), .58,.268, forks=3)
            for j in range(5):
                rushes(s, radial(j*2.4)*.459, .61, count=10, species='reed')
    elif k in ('fallen_flutes','lost_landing','sunken_arcade','river_oracle'):
        masonry(s, k)
    elif k in ('fern_cairn','moss_shoal','lotus_spine','lotus_steps'):
        for j in range(13):
            v = np.array([u(-.624,.624),-.16,u(-.165,.151)])
            h = u(.223, .46)+(.33 if k == 'fern_cairn' else .17)*cos(v[0]*2)
            if k == 'lotus_steps':
                ledge(s, v, .293, .258, h*.723)
            else:
                s.rock(v, (.184, h, .226), MOSS if k == 'moss_shoal' else FLINT, n=12)
            if k in ('fern_cairn', 'moss_shoal'):
                s.tuft(v+UP*(h-.059), .24,.269, 9)
        if k.startswith('lotus'):
            pads(s, 0, .28, 17,.471,.021)
    elif k in plants or k.startswith('tidal_'):
        planting(s, k)
    elif k in ('flood_weir','root_raft','snag_jam'):
        for j in range(5 if k == 'root_raft' else 8):
            path = fallen(s, u(-.231,.21), u(-.29,.29), j*.029+.016,
                          u(-.713,.55) if k != 'flood_weir' else u(-.17,.142), u(.82,1.56), .091, forks=5)
            if k == 'root_raft':
                roots(s, path[0], .42,.376, 6, y=-.072)
        if k == 'flood_weir':
            for i in range(6):
                x = (i-3)*.286
                s.tube([[x,-.21,.217],[x+u(-.13,.071),u(.162,.44),.249]], [.041,.028], split=.084)
    elif k in ('nest_snag','fungal_hollow','hollow_stools'):
        snag(s, np.array([-.19,-.089,0]), 1.28 if k == 'nest_snag' else .49, .19)
        if k == 'nest_snag':
            nest(s, np.array([-.26,1.193,-.065]), .32, 33)
            fallen(s, .187, .111, .126, -.41, .87, .094)
            for j in range(4):
                rushes(s, radial(j*2.4)*.41, .536, count=11)
        else:
            snag(s, np.array([.31,-.077,.12]), .362,.23)
            if k == 'fungal_hollow':
                for i in range(9):
                    fungus(s, radial(i*2.4)*.165+[-.19,.071+.026*i,0], .071, u(.09,.174), 'shelf')
            s.tuft([.23,.063,-.193], .48,.35, 18)
    else:
        raise ValueError(k)
    if k != 'bald_cypress':
        s.rubble(22, span=.53, r=.136, y=-.068)
        for j in range(6):
            if s.count()+300 > s.limit:
                break
            rushes(s, [u(-.55,.55), -.03, u(-.36,.391)], u(.193,.429))
