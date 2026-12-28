"""Forest town dwellings and civic extensions. +Y up, +Z approach.

Use the 2560×1440 town camera. Keep the existing 9.5 × 5.4 × 4.6 hunter
hall, 7.4 × 2.8 × 7.4 stone circle, 6.7 × 3.4 × 6.7 dance floor,
6.5 × 4.4 × 4.22 landing, 8.3 × 10.3 × 8.3 tree court, 8 × 3.4 × 8
exposed hydra dome, 6.8 × 14.1 × 6.8 wyvern tower and the two marsh
piers within their authored 7.48 × 5.8 × 8.47 envelopes. Other dens fit
roughly 5–6 m across. Aim for 12–19k triangles at 126–323 px across.
Cap the smaller plots at 14k, or 10k below 110 px equivalent. Cap the
160+ px plots and civic buildings at 20k. The halls keep their base fit.
"""
from contextlib import contextmanager
from math import cos, sin, tau

import numpy as np

from site_architecture import bone, canopy, drum, horn, lancet, lantern, shadow, shell, swamp, sylvan, taper
from site_art import finish, m, pick, rand
from site_groves import limb, roots, spray, tuft
from site_town_bestiary import bestiary_reeds
import town_bestiary as marsh
import town_sylvan as wood
import town_forest_detail as detail


@contextmanager
def _at(x, y, z, scale):
    """Fit the same carved or woven work to the porch, tower or roof ridge."""
    first = len(m.faces)
    yield
    for i in range(first, len(m.faces)):
        p, tint, pigment = m.faces[i]
        m.faces[i] = (np.asarray(p)*scale+(x, y, z), tint, pigment)


def _verge(r, wet=False):
    """Leave a break for the entry in the irregular skirt of stones and leaves."""
    for i in range(24):
        t = .49+i*.227
        u, v = r*rand(.786, .925)*sin(t), r*rand(.781, .925)*cos(t)
        width = r*rand(.068, .137)
        m.rubble(u, .018, v, width, width*rand(.54, 1.26),
                 pick(marsh._BLOCK if wet else m.granite))
        tuft(u, .088, v, width*1.41, marsh._MOSS if wet else wood._MOSS, 5)


def _pool(x, z, r, luminous):
    drum(x, z, 0, .174, r, "3f5051" if luminous else "4e6458", 16)
    for i in range(17):
        t = i*tau/17
        u, v = x+r*sin(t), z+r*cos(t)
        m.rubble(u, 0, v, .186*r, rand(.209, .382), pick(marsh._BLOCK))
        if i%2:
            tuft(u, .18, v, r*.202, marsh._MOSS, 5)
    if luminous:
        for i in range(7):
            t = i*2.39
            with finish("Glow"):
                m.strip((x+.48*r*sin(t), .13, z+.48*r*cos(t)),
                        (x+.51*r*sin(t), .17+rand(.35, .59)*r, z+.46*r*cos(t)),
                        pick(("65d9c7", "4bb5a7", "83e5d0")),
                        [(0, .13*r), (.43, .189*r), (.81, .137*r), (1, .055*r)], 7)


def _fan(x, y, z, sign, r, palette):
    """Feathers overlap along a swept leading edge, exposing the quills."""
    for i in range(9):
        a = i*.139+.054
        d = r*(1-.047*i)
        p = x, y, z-i*.048
        q = x+sign*d*cos(a), y+d*sin(a), z-i*.048+.173
        mid = ((p[0]+q[0])*.5, (p[1]+q[1])*.5, z-i*.048+.078)
        m.strip(p, q, pick(palette),
                [(0, .041*r), (.63, .102*r), (.84, .074*r), (1, .008*r)], 6, aspect=.61)
        taper(p, mid, .033*r, .016*r, pick(palette), 4)


def _woven(x, y, z, r):
    """Nest walls woven from broken sticks. Keep the centre hollow."""
    drum(x, z, y, .185, r*.78, m.char, 12)
    for i in range(57):
        t = i*2.397
        h = y+.009*i*r
        a, b = t-.799, t+.759
        radius = r*(.79+i*.0039)
        m.rod((x+radius*sin(a), h, z+radius*cos(a)),
              (x+radius*sin(b), h+rand(-.091,.119), z+radius*cos(b)),
              r*rand(.029, .054), pick((m.bark, m.post, m.timber)), 5)


def _pavilion(x, z, y, r, h, style, roof=True):
    """A ribbed gallery with an unobstructed bay at the front."""
    drum(x, z, y, .173, r, style.foot, 12)
    for i in range(8):
        a, b = (i+.5)*tau/8, (i+1.5)*tau/8
        u, v = x+r*.867*sin(a), z+r*.867*cos(a)
        tint = sylvan.trim if style == sylvan else m.post
        taper((u, y, v), (u, y+h, v), .119, .073, tint, 7)
        for side in (-1, 1):
            t = a+.399*side
            m.beam((u, y+h*.572, v), (x+.821*r*sin(t), y+h, z+.821*r*cos(t)),
                   .099, pick(wood._HEWN))
        if i != 7:
            m.beam((u, y+.581, v), (x+.867*r*sin(b), y+.581, z+.867*r*cos(b)), .087, tint)
        if i in (0, 7):
            lantern(u, y+.82, v+.082, .156, style.light)
    if roof:
        drum(x, z, y+h-.122, .202, r, style.wall)
        if style == swamp:
            bestiary_reeds(x, z, y+h, r*1.106, r*.87)
        else:
            canopy(style, x, z, y+h, r*1.14, r*1.071)
    else:
        for i in range(8):
            a, b = (i+.5)*tau/8, (i+1.5)*tau/8
            m.beam((x+.867*r*sin(a), y+h, z+.867*r*cos(a)),
                   (x+.867*r*sin(b), y+h, z+.867*r*cos(b)), .217, style.wall)


def _pixie(up):
    # A fly-in bower. Side branches hold amber buds on pale curling stems.
    _verge(2.121)
    for i in range(5):
        a = .871+i*1.131
        x, z = 1.414*sin(a), 1.414*cos(a)
        h = rand(2.271, 3.416)
        roots(x, z, .595)
        wood._bough([(x, 0, z, .19), (x*1.189, .53*h, z*1.172, .173),
                     (x, h-.121, z, .116), (x*.627, h, z*.627, .049)])
        tuft(x, h-.177, z, .904, wood._CROWN, 10)
        lantern(x*.627, h-.664, z*.627, .333, "e0b15f")
        for j in range(5):
            t = j*tau/5
            m.strip((x*.627, h-.744, z*.627),
                    (x*.627+.361*sin(t), h-.209, z*.627+.361*cos(t)), "acb778",
                    [(0, .071), (.54, .147), (1, .018)], 5)
    if up:
        wood._bough([(0, 0, -.22, .424), (.114, 2.14, -.39, .261), (0, 3.15, -.31, .22)])
        _pavilion(0, -.31, 3.124, 1.107, 1.171, sylvan)
        for s in (-1, 1):
            _fan(.11*s, 3.082, -.33, s, 1.948, ("71864e", "c4bd86", "9ea76c"))


def _satyr(up):
    # Open cider lodge and the rack of unequal panpipes beneath the eaves.
    _verge(2.453)
    _pavilion(0, -.327, .039, 1.897, 2.236, sylvan)
    m.table(0, -.391, 2.164, .618, .824)
    for i in range(5):
        x = i*.405-.829
        m.barrel(x, -.391, .174, .851)
    for i in range(10):
        a = i*tau/10
        x, z = 1.844*sin(a), 1.844*cos(a)-.327
        tuft(x, 2.198, z, .524, wood._CROWN, 7)
        if i%2:
            for j in range(5):
                m.stone(x+.167*sin(j), 1.537+.103*j, z+.128*cos(j), .119, .212,
                        pick(("734348", "565047", "623b3f")), n=5)
    for s in (-1, 1):
        m.barrel(s*1.17, 1.414, .381, .052)
        horn(.442*s, 2.128, 1.518, s, 1.044, bone)
        for j in range(5):
            x = s*(.719+j*.22)
            h = 1.946-.17*j
            drum(x, 1.347, .585, h, .103, pick(wood._HEWN), 7)
            drum(x, 1.347, h+.543, .107, .117, m.brass, 7)
    if up:
        for s in (-1, 1):
            _pavilion(s*1.68, -.857, 0, .842, 3.036, sylvan)
            wood._pennant(s*1.74, 2.941, .064, 1.584)
        _pavilion(0, -.327, 3.56, .751, 1.011, sylvan)


def _circle(up, druid):
    r = 3.069 if druid else 2.759
    _verge(r+.14)
    # A cut-stone ring around the druid's offering table, or curved blades
    # overlooking a raised planked training floor.
    drum(0, 0, 0, .219, .741*r, sylvan.foot, 16)
    for i in range(-8, 9):
        x = i*r*.082
        length = 2*((.724*r)**2-x*x)**.5
        m.box(x, .203, 0, r*.079, .091, length, pick(m.granite if druid else wood._HEWN))
    for i in range(24):
        a = i*tau/24
        u, v = sin(a), cos(a)
        m.rubble(.741*r*u, .013, .741*r*v, .262, .274, pick(m.granite))
        if i%2 == 0:
            tuft(.898*r*u, .158, .898*r*v, .406, wood._MOSS)
    for i in range(9):
        a = .756+i*(tau-1.512)/8
        u, v = sin(a), cos(a)
        x, z = r*.86*u, r*.86*v
        h = 1.595-.316*v+rand(-.187, .229)
        if druid:
            # A weathered pair of lintels centres on the tallest standing stone.
            h *= (1.09, .78, .92, 1.057, 1.087, 1.045, .83, .67, 1.03)[i]
            m.strip((x, .012, z), (x*.911, h, z*.911), pick(m.granite),
                    [(0, .581), (.455, .482), (.864, .381), (1, .227)], 7, a, .097)
            for s in (-1, 1):
                for j in range(3):
                    m.beam((x, .418+.253*j, z+.398),
                           (x+s*.186, .712+.22*j, z+.413), .084, sylvan.trim)
            if up:
                lantern(x*.921, h, z*.921, .241, "b8e4ba")
                if i in (1, 3, 4, 5, 8):
                    m.beam(last, (x*.922, h-.111, z*.922), .328, pick(m.granite))
            last = (x*.922, h-.111, z*.922)
        else:
            m.strip((x, 0, z), (x, h, z), m.post, [(0, .241), (.71, .156), (1, .107)], 8)
            m.rod((x, h*.646, z), (x, h*.646, z+.227), .413, m.char, 10)
            m.rod((x, h*.646, z+.211), (x, h*.646, z+.263), .343, m.timber, 10)
            for j in range(6):
                t = j*tau/6
                p = (x+.27*sin(t), h*.646+.27*cos(t), z+.257)
                m.rod(p, (p[0], p[1], z+.318), .046, m.brass, 5)
            if up:
                with finish("Alloy"):
                    horn(x, h*.816, z, 1 if x > 0 else -1, 1.399, "c1c8b3")
            if i:
                m.beam(last, (x, h*.337, z), .141, sylvan.wall)
            last = (x, h*.337, z)
    if druid:
        drum(0, 0, .232, .696, .678, sylvan.wall)
        drum(0, 0, .916, .177, .909, sylvan.trim)
        for i in range(10):
            a = i*tau/10
            x, z = .692*sin(a), .692*cos(a)
            drum(x, z, .271, .669, .107, pick(m.granite), 7)
            for h in (.28, .819):
                drum(x, z, h, .125, .14, sylvan.trim, 7)
        if up:
            for j in range(7):
                tuft(.683*cos(j), 1.08, .683*sin(j), .397, wood._CROWN)
            lantern(0, 1.073, 0, .423, "a6cf8f")
    else:
        for s in (-1, 1):
            taper((s*.869, .279, -1.546), (-s*.881, 2.576, -1.615), .169, .014, "acb7ac")
            m.beam((s*.19, .832, -1.47), (s*.908, 1.242, -1.47), .154, m.brass)
        if up:
            wood._pennant(0, 2.531, -1.428, 1.33)


def _landing():
    """Two ribbed wings split around a skylight over the cliff stables."""
    for s in (-1, 1):
        def slope(t, z):
            return s*(.437+t*4.235), 3.02+2.308*t*t+.445*(1-z*z), z*2.091

        for i in range(6):
            a, b = i/6, (i+1)/6
            for j in range(6):
                u, v = -1+j/3, -1+(j+1)/3
                panel = [slope(a, u), slope(a, v), slope(b, v), slope(b, u)][::s]
                m.face(panel, pick(wood._SLATE))
                m.face(panel[::-1], m.post)
            for z in (-1, -.5, 0, .5, 1):
                m.beam(slope(a, z), slope(b, z), .138, m.timber)
        for t in (0, .5, 1):
            for j in range(6):
                m.beam(slope(t, -1+j/3), slope(t, -1+(j+1)/3), .147, sylvan.trim)
        for z in (-1, 1):
            m.beam((3.923*s, 2.084, 1.591*z), slope(.86, .762*z), .213, m.post)
            m.beam((2.352*s, 2.392, 1.591*z), slope(.51, .762*z), .191, m.timber)
            taper(slope(1, z), (4.829*s, 6.011, z*2.128), .12, .016, sylvan.trim)


def _gallery(up, pegasus):
    scale = .628 if pegasus else .869
    with _at(0, 0, -.141, scale):
        # The winged landing stays open to the cliff. The hunters have an
        # enclosed long hall with the shield targets outside the porch.
        for s in (-1, 1):
            for i in range(6):
                x = (i-2.5)*1.569
                m.rod((x, 0, s*1.591), (x, 3.195, s*1.591), .137, m.post, 7)
                for k in (-1, 1):
                    m.beam((x, 2.037, s*1.591), (x+.719*k, 3.121, s*1.591), .161, m.timber)
            if not pegasus:
                wood._gallery(s*2.381, .287, 1.59, 2.98, 2.824, 2)
                for j in range(4):
                    x = s*(.112+j*.217)
                    m.box(x, .346, .832, .202, 2.244-.418*j/4, .103, pick(wood._BARK))
                for y in (.63, 1.587):
                    m.beam((0, y, .916), (s*.821, y+.345, .916), .106, m.timber)
                # Fletching racks on the two end walls.
                for j in range(9):
                    z = -1.237+j*.306
                    x = 4.161*s
                    h = 2.507-.324*cos(j*.773)
                    m.rod((x, .337, z), (x, h, z), .051, m.post, 5)
                    taper((x, h-.036, z), (x, h+.387, z), .127, .011, m.iron, 5)
                for h in (.888, 1.714):
                    m.beam((4.184*s, h, -1.374), (4.184*s, h, 1.374), .144, m.timber)
            for j in range(3):
                x = s*(1.404+.978*j)
                if pegasus:
                    m.box(x, .378, -.42, .131, 1.367, 3.091, m.post)
                    m.beam((x, 1.741, -.418), (x+s*.874, 1.741, -.418), .139, m.timber)
                    m.rod((x, 1.734, -.429), (x, 2.761, -.429), .092, m.post, 6)
                    lantern(x, 1.829, -.331, .186, "ffca74")
                    for j in range(6):
                        m.strip((x, .416, 1.013-.394*j), (x, 1.913, 1.013-.394*j), pick(wood._HEWN),
                                [(0, .109), (.829, .102), (1, .054)], 6)
                    m.box(x, .456, 1.27, .726, .379, .497, m.post)
                    tuft(x, .819, 1.27, .53, ("b99e5a", "a6a659", "bea45a"), 9)
                    m.beam((x-.378, .816, 1.54), (x+.378, .816, 1.54), .127, m.timber)
                else:
                    for k, r in enumerate((.467, .371, .28, .137)):
                        m.rod((x, 1.237, 1.837+.108*k), (x, 1.237, 1.973+.108*k),
                              r, (m.bark, m.plank, m.post, m.brass)[k], 12)
        m.box(0, .018, 0, 8.946, .327, 4.241, m.post)
        if not pegasus:
            m.box(0, .163, -.494, 7.616, 2.883, 2.514, m.char)
        for j in range(12):
            x = -4.11+j*.746
            m.box(x, .332, .082, .733, .053, 4.091, pick(wood._HEWN))
            m.beam((x, 2.853, -2.184), (x, 2.853, 2.184), .134, m.post)
        if pegasus:
            _landing()
        else:
            wood._roof(0, 2.962, 0, 9.164, 4.461, 1.398, True)
        for i in range(3):
            m.box(0, i*.112, 2.438-.13*i, 1.884, .128, .312, pick(m.granite))
        for s in (-1, 1):
            if pegasus:
                _fan(s*.38, 2.913, 2.362, s, 2.146, ("c7cbbe", "8ca0a0", "ddd5ae"))
            if up and not pegasus:
                _pavilion(s*3.822, -.094, 2.962, 1.004, 1.862, sylvan)
                wood._pennant(s*3.784, 2.822, 2.332, 1.916)
        if up and pegasus:
            _pavilion(0, 0, 3.544, 1.167, 1.593, sylvan)
            for s in (-1, 1):
                wood._pennant(s*4.289, 4.987, 2.103, 2.146)
                m.beam((s*4.289, 4.997, 2.098), (s*3.927, 3.122, 1.594), .153, m.timber)
                for j in range(5):
                    x = s*(2.637+.424*j)
                    m.rod((x, 3.753+.315*j, 2.075), (x, 3.348, 2.075), .054, m.iron, 5)
                    lantern(x, 2.914, 2.075, .222, "e0b46a")
    if not pegasus:
        for s in (-1, 1):
            roots(s*3.646, .924, .707)
            for j in range(5):
                tuft(s*(1.338+.596*j), .193, 1.722, .483, wood._MOSS, 6)


def _moon(up):
    # Crescent entrance, still water and silver antlers in the garden.
    _verge(2.594)
    _pool(0, .731, 1.131, False)
    _pavilion(0, -.687, .117, 2.016, 2.418, sylvan, roof=up)
    for s in (-1, 1):
        x = s*1.341
        roots(x, 1.475, .727)
        roots(s*1.587, -1.433, .879)
        for i in range(3):
            tuft(s*(1.753+.213*i), .138, -.818+.734*i, .699, wood._CROWN, 8)
        limb([(x, 0, 1.475, .21), (x*1.366, 1.386, 1.484, .16),
              (x, 2.421, 1.463, .142), (x*.42, 3.367, 1.367, .053)], bone, 8)
        for j in range(4):
            t = j/4
            taper((x*(1.364-t), 1.431+2.142*t, 1.425),
                  (x*(1.749-t), 2.531+1.939*t, 1.582), .107, .016, bone)
        if up:
            _fan(x, .591, 1.443, s, 1.236, ("d2e0cd", "abb192", bone))
            lantern(x*.561, 3.12, 1.394, .222, "cde5ba")


def _treant(up):
    _verge(3.393)
    for s in (-1, 1):
        x = -.21+s*1.812
        roots(x, -.546, 1.618)
        wood._bough([(x, 0, -.54, 1.17), (x+.21, 2.92, -.714, .821),
                     (x-.261, 5.103, -.39, .659), (x, 7.571, -.431, .413)], 12)
        for i in range(7):
            a = i*tau/7
            h = 6.136+1.706*sin(i*2.514)
            u, v = x+1.119*cos(a), -.39+1.621*sin(a)
            wood._bough([(x, 3.17+.162*i, -.446, .361),
                         (u, h-.75, v, .173), (u, h, v, .078)])
            wood._crown((u, h, v), .713)
        wood._bough([(x, .14, .12, .48), (x+.23*s, 2.571, .36, .31),
                     (x-.57*s, 4.227, .548, .266), (-.21, 4.61, .38, .177)])
        if up:
            _pavilion(x, -.521, 6.697, 1.35, 1.782, sylvan)
            wood._pennant(x, 6.571, 1.332, 2.861)
    if up:
        wood._gallery(-.21, 4.387, .626, 3.37, 1.891, 3)


def _fire_bird(up):
    _verge(3.012)
    for i in range(11):
        t = i*tau/11
        x, z = 1.753*sin(t), 1.727*cos(t)
        h = 3.734-1.397*cos(t)
        m.stone(x, 0, z, .794, h, pick(m.granite))
        wood._bough([(x, 0, z, .311), (x*.731, 2.662, z*.74, .217),
                     (x*1.166, 4.88, z*1.166, .228)])
        if i%2:
            wood._pennant(x, 3.428, z+.427, 1.796)
    drum(0, 0, 0, 4.292, 1.42, sylvan.foot)
    drum(0, 0, 4.242, .331, 2.187, m.post)
    for i in range(11):
        a = i*tau/11
        x, z = 2.011*sin(a), 2.011*cos(a)
        tuft(x, .693, z, .764, wood._CROWN, 6)
        taper((x, 4.236, z), (x*.686, 2.876, z*.686), .171, .084, m.timber)
        drum(x, z, 4.148, .273, .216, m.brass, 7)
    _woven(0, 4.563, 0, 2.141)
    for i in range(11):
        t = i*tau/11
        with finish("Glow"):
            m.strip((1.098*sin(t), 4.68, 1.098*cos(t)), (.672*sin(t), rand(5.916, 7.978), .629*cos(t)),
                    pick(("ffa64d", "e97024", "facb60")), [(0, .431), (.42, .29), (1, .031)], 6)
    if up:
        for s in (-1, 1):
            _fan(0, 5.697, .736, s, 2.982, ("d78330", "eec693", "d25329"))
            _fan(0, 5.467, 1.038, s, 1.856, ("f9d38d", "b16a3b", "ed9536"))
        with finish("Glow"):
            taper((0, 4.692, 0), (0, 9.224, 0), .912, .067, "ffc44f")


def _pier(r, level, height):
    for i in range(10):
        a = (i+.5)*tau/10
        x, z = .884*r*sin(a), .884*r*cos(a)
        taper((1.122*x, 0, 1.122*z), (x, height, z), .145, .092, m.post, 7)
        p = .884*r*sin(a+tau/10), .884*r*cos(a+tau/10)
        if i != 9:
            m.beam((x, .061, z), (p[0], level, p[1]), .13, m.timber)
    drum(0, 0, level-.172, .224, r, m.post, 12)
    for i in range(-7, 8):
        x = i*r*.121
        m.box(x, level, 0, .12*r, .121, 2*(r*r-x*x)**.5, pick((m.timber, m.post, m.bark)))


def _hatchery(up):
    """An old open-air cistern, its broken dome shored up with curved ribs."""
    drum(0, 0, 1.34, .283, 2.293, swamp.foot, 12)
    with _at(0, 1.587, 0, 1):
        _pool(0, 0, 1.681, True)
    for j in range(9):
        a = (j+1)*tau/10
        x, z = 2.149*sin(a), 2.149*cos(a)
        h = 3.46-.543*cos(a)+.371*sin(a)
        taper((x, 1.46, z), (x, h, z), .247, .167, pick(marsh._BLOCK), 7)
        drum(x, z, h-.19, .21, .328, swamp.trim, 8)
        if j:
            m.beam(last, (x, h, z), .239, swamp.wall)
        last = (x, h, z)
        if 2 <= j <= 7:
            limb([(x, h-.08, z, .161), (x*.768, 4.211, z*.748, .14),
                  (x*.418, 4.767, z*.422, .113), (.143, 4.89, -.118, .068)], bone)
        if j in (1, 7):
            marsh._moss(x, h+.16, z, .448)
    if up:
        drum(.143, -.118, 4.746, .232, .492, swamp.trim, 8)
        lantern(.143, 4.973, -.118, .337, swamp.light)


def _hut(up, kappa):
    with _at(0, 0, -.792, 1):
        _pier(2.396, 1.268, 3.31)
        if kappa:
            _hatchery(up)
        else:
            _pavilion(0, 0, 1.379, 2.118, 2.171, swamp)
            drum(0, 0, 1.381, 2.142, 1.348, m.char, 10)
            for i in range(10):
                a = i*tau/10
                if i:
                    lancet(1.351*sin(a), 1.454, 1.351*cos(a), .695, 1.573, "f8b363", a)
                m.rod((1.353*sin(a+.314), 1.379, 1.353*cos(a+.314)),
                      (1.353*sin(a+.314), 3.537, 1.353*cos(a+.314)), .098, m.timber, 6)
            for i in range(8):
                m.box(i*.122-.427, 1.429, 1.369, .117, 1.796, .1, pick(wood._BARK))
            for j in range(2):
                m.box(0, 1.684+j*1.173, 1.413, 1.062, .133, .107, m.timber)
            for i in range(39):
                a = i*tau/39
                m.rod((2.267*sin(a), 3.376, 2.267*cos(a)),
                      (1.767*sin(a), 4.172, 1.767*cos(a)), rand(.047,.112), pick(marsh._REEDS), 5)
        for j in range(9):
            m.box(0, j*.151, 4.719-j*.297, 1.15, .22, .294, pick(wood._BARK))
        for s in (-1, 1):
            for j in range(5):
                m.rod((s*.639, .051, 4.716-j*.583), (s*.639, .743+j*.299, 4.716-j*.583),
                      .077, m.post, 6)
            m.beam((s*.639, .659, 4.716), (s*.639, 1.822, 2.39), .082, m.timber)
            if kappa:
                _pool(s*1.827, 2.84, .987, True)
                shell(s*1.036, 2.039, 1.703, .439)
            else:
                for i in range(5):
                    x, z = (1.312+i*.419)*s, 2.816-.341*i
                    m.rod((x, 0, z), (x, 2.661, z), .117, m.post, 6)
                    taper((x, 2.568, z), (x+.19*s, 3.517, z), .181, .016, bone)
                shell(s*1.813, 1.531, 2.421, .549)
                m.barrel(s*1.181, 1.722, .326, 1.414)
                for i in range(6):
                    u, v = s*(1.181+.194*sin(i)), 1.722+.194*cos(i)
                    h = rand(2.491, 3.019)
                    m.rod((u, 1.638, v), (u, h, v), .047, m.post, 5)
                    taper((u, h, v), (u, h+.257, v), .084, .013, bone, 5)
                for i in range(7):
                    tuft(s*(1.388+i*.253), .041, 3.009-i*.171, .534, marsh._MOSS)
                for h in (.822, 1.283):
                    m.beam((s*1.271, h, 2.821), (s*3.108, h, 1.376), .183, m.timber)
    if up:
        for s in (-1, 1):
            x = s*2.523
            if kappa:
                h = 3.17+.623*s
                _shaft(x, .271, 0, h)
                drum(x, .271, h*.766, .235, .548, swamp.wall)
                taper((x, h*.766+.229, .271), (x, h, .271), .503, .882, bone, 9)
                lantern(x, h, .272, .416, swamp.light)
                marsh._moss(x, h-.344, .883, .455)
            else:
                _pavilion(x, .271, .211, 1.054, 4.243, swamp)
                horn(x, 2.39, 1.362, s, 1.862, bone)


def _shaman(up):
    _verge(2.612, True)
    _pier(1.942, .891, 3.83)
    _pavilion(0, 0, .93, 1.786, 2.846, swamp)
    # A hanging medicine kettle and rattles, then a second ring of spirits.
    for i in range(9):
        a = i*tau/9
        x, z = sin(a), cos(a)
        m.rod((x, 3.788, z), (x, 2.141, z), .051, m.post, 5)
        taper((x, 2.376, z), (x, 1.916, z), .178, .027, bone)
    m.strip((0, .921, 0), (0, 1.864, 0), m.iron, [(0, .51), (.37, .88), (1, .726)], 12)
    with finish("Glow"):
        drum(0, 0, 1.853, .071, .623, swamp.light)
    for s in (-1, 1):
        horn(s*.779, 1.081, 1.57, s, 2.591, bone)
        _pool(s*1.668, 1.548, .608, False)
        shell(s*1.491, 1.065, 1.801, .384)
        if up:
            for j in range(4):
                x = s*(1.343+.361*j)
                taper((x, 0, -.931), (x, 6.473-j*.851, -.931), .191, .128, m.post)
                if j%2 == 0:
                    shell(x, 5.929-j*.851, -.821, .31)
                lantern(x, 6.332-j*.851, -.931, .248, swamp.light)
    if up:
        _pavilion(0, 0, 4.56, 1.223, 1.754, swamp)


def _mantis(up):
    _verge(2.162, True)
    _pool(0, .16, 1.243, True)
    for i in range(6):
        a = 1.165+i*.791
        x, z = 1.876*sin(a), 1.771*cos(a)
        h = 3.473-1.22*cos(a)
        roots(x, z, .601)
        limb([(x, 0, z, .183), (x*1.172, h*.59, z*1.083, .151),
              (x, h, z, .126), (x*.543, h-.271, z*.519, .068)], "615733")
        tuft(x, h-.372, z, .697, marsh._MOSS)
        # Hanging ridged cocoons.
        for j in range(8):
            r = .157+.23*sin(j*.438)
            drum(x*.547, z*.531, h-.381-j*.178, .195, r, pick(marsh._MOSS), 8)
        lantern(x*.547, h-1.821, z*.531, .224, swamp.light)
    if up:
        for s in (-1, 1):
            _fan(.53*s, 3.278, -.612, s, 2.115, ("5f968b", "6e814b", "9ea271"))
            horn(.917*s, .272, 1.334, s, 3.371, bone)


def _den(up, beast):
    _verge(2.696, True)
    # The petrified arch, the owl's cave and the gorgon's bronze stockade
    # share the old aqueduct's piers, with the approach between them.
    m.box(0, 0, -.612, 3.418, 2.08, 2.787, swamp.foot)
    m.box(0, .014, .864, 2.437, 2.008, .22, shadow)
    m.arch(0, 1.389, 1.221, 1.378, 11, marsh._BLOCK, .508)
    for i in range(12):
        t = i*tau/12
        h = rand(1.641, 2.819)-.644*cos(t)
        m.stone(1.631*sin(t), 0, -.921+1.016*cos(t), .792, h, pick(marsh._BLOCK))
        marsh._moss(1.631*sin(t), h*.778, -.921+1.016*cos(t), min(.597, h*.202))
    for s in (-1, 1):
        x = s*1.397
        marsh._column(x, 1.229, 1.383, .338)
        marsh._moss(x, 1.637, 1.269, .49)
        if beast == "basilisk":
            # Outward-facing stone masks sunk into the rubble.
            m.stone(x, 1.657, 1.215, .614, 1.137, swamp.wall)
            roots(x, 1.399, .931)
            for j in range(4):
                m.stone(x+rand(-.274,.247), .085, 1.912+.146*j, .311, .586, pick(marsh._BLOCK))
            for k in (-1, 1):
                m.beam((x+.073*k, 2.246, 1.757), (x+.423*k, 2.383, 1.667), .169, swamp.trim)
                lantern(x+.199*k, 2.113, 1.689, .117, swamp.light)
            if up:
                for i in range(5):
                    u = s*(.423+i*.495)
                    m.strip((u, 1.882, -.421), (u+.431*s, 5.917-i*.491, -.483),
                            pick(marsh._BLOCK), [(0, .483), (.53, .347), (1, .137)], 7, rough=.081)
        elif beast == "owlbear":
            _fan(s*.356, 2.311, 1.344, s, 2.028, ("665440", "977f5e", bone))
            for j, r in enumerate((.499, .322, .179)):
                m.rod((.672*s, 2.854, 1.348+j*.112), (.672*s, 2.854, 1.474+j*.112),
                      r, (m.char, "a2834c", shadow)[j], 12)
            m.beam((.016*s, 2.751, 1.799), (1.311*s, 3.457, 1.71), .261, bone)
            if s > 0:
                taper((0, 2.799, 1.838), (0, 2.329, 1.989), .181, .021, bone)
            if up:
                _fan(s*.294, 3.161, .836, s, 2.581, ("986339", "714f36", "bd9869"))
        else:
            horn(s*1.011, 1.532, 1.607, s, 2.674, bone)
            shell(s*1.512, 1.169, 1.588, .461)
            for h in (.788, 1.584):
                m.beam((s*2.319, h, 1.722), (s*2.319, h, -.941), .131, m.iron)
                m.beam((s*2.319, h, 1.722), (s*1.231, h, 1.611), .131, m.iron)
            for j in range(4):
                drum(s*2.312, 1.678-j*.861, 1.499, .193, .244, m.iron)
            for j in range(4):
                z = 1.677-.861*j
                m.rod((s*2.257, 0, z), (s*2.419, 2.176, z), .176, m.post, 6)
            if up:
                with finish("Alloy"):
                    horn(s*.577, 2.735, .384, s, 3.394, "ac884b")
                    for i in range(6):
                        drum(s*2.362, 1.674-i*.517, 1.843, .283, .325, m.iron)
    if up:
        for s in (-1, 1):
            lantern(s*1.432, 1.071, 1.641, .244, swamp.light)


def _ruin(up, wyvern):
    # The high nest tower and drowned rotunda share the broken arcade.
    r = 2.182 if wyvern else 3.194
    if not wyvern:
        _verge(3.496, True)
    floors = (0, 4.074, 8.148) if wyvern and up else (0, 4.074) if wyvern else (0,)
    h = 4.074 if wyvern else 2.046
    for level in floors:
        drum(0, 0, level, .254, r+.368, swamp.wall, 12)
        for i in range(10):
            a = (i+.5)*tau/10
            x, z = r*sin(a), r*cos(a)
            if level:
                _shaft(x, z, level, h)
            else:
                marsh._column(x, z, .773*h, .269)
            for s in (-1, 1):
                u, v = r*sin(a+s*.314), r*cos(a+s*.314)
                taper((x, level+h*.611, z), (u, level+h, v), .243, .217, pick(marsh._BLOCK))
            if i%3 == 0:
                marsh._moss(x, level+h, z, .497)
        drum(0, 0, level+h-.231, .373, r+.291, swamp.trim, 12)
    top = floors[-1]+h
    if wyvern:
        _woven(0, top, 0, 2.897)
        for s in (-1, 1):
            m.stone(s*.665, top+.243, .244, .758, 1.375, bone, 1, 9)
            if up:
                wood._pennant(s*1.712, top, 1.795, 2.716)
    else:
        # The dome's lower half lies beneath the waterline in the key art.
        drum(0, 0, .226, .137, 3.004, "335a54", 16)
        m.strip((0, 1.986, 0), (0, 3.342, 0), "657551",
                [(0, 3.393), (.39, 2.98), (.75, 2.33), (1, 1.168)], 16)
        with finish("Glow"):
            drum(0, 0, .26, 1.751, 1.337, "368579", 12)
        for i in range(12):
            t = i*tau/12
            x, z = sin(t), cos(t)
            m.beam((3.21*x, 2.286, 3.21*z), (2.247*x, 3.115, 2.247*z), .131, swamp.wall)
            marsh._moss(2.992*x, 2.346, 2.992*z, .451)
            if up:
                horn(3.09*x, .111, 3.063*z, 1 if x > 0 else -1, 2.088, bone)
                lantern(2.673*x, 2.689, 2.673*z, .261, swamp.light)
        if up:
            for i in range(5):
                t = i*.847-.143
                x, z = 1.446*sin(t), 1.451*cos(t)
                limb([(0, .16, 0, .354), (x, 1.233, z, .273),
                      (x+.509, 1.914, z+.344, .168)], swamp.foot, 7)
                m.stone(x+.508, 1.819, z+.519, .297, .438, swamp.foot, 1.3, 7)


def _shaft(x, z, y, h):
    taper((x, y, z), (x, y+.787*h, z), .274, .239, pick(marsh._BLOCK), 10)
    for t in (.11, .691):
        drum(x, z, y+t*h, .141, .327, swamp.trim, 9)


def _court(level):
    wood.hall(level)
    # Braided lower galleries wrap the original living towers.
    for s in (-1, 1):
        x = -1.63+s*5.877
        _pavilion(x, -.84, 5.619, 2.454, 2.291, sylvan, roof=False)
        for i in range(10):
            a = i*tau/10
            u, v = sin(a), cos(a)
            wood._bough([(x+u, 3.344, -.84+v, .152), (x+u*2.351, 5.663, -.84+v*2.351, .101)])
            tuft(x+u*2.052, 5.686, -.84+v*2.052, .542, wood._MOSS, 4)
    if level >= 3:
        for s in (-1, 1):
            x = -1.63+s*3.778
            _pavilion(x, -.21, 9.883, 1.456, 2.988, sylvan)
            drum(x, -.21, 10.071, 2.832, .74, m.post)
            for i in range(6):
                a = i*tau/6
                lancet(x+.749*sin(a), 10.336, -.21+.749*cos(a), .493, 2.392, "d99b50", a)
            wood._pennant(x, 8.67, 2.424, 3.313)
    if level == 4:
        # The crown emerges from behind the high gable.
        _pavilion(-1.63, -2.874, 10.679, 1.941, 3.821, sylvan)
        for s in (-1, 1):
            _fan(-1.63+.434*s, 12.969, .517, s, 2.976, ("9e7134", "e0b567", "ad914f"))
            # The outer galleries receive projecting gilded ribs at the Capitol.
            x = -1.63+s*5.877
            for i in range(10):
                a = i*tau/10
                u, v = sin(a), cos(a)
                m.rod((x+1.822*u, 12.221, -.84+1.822*v),
                      (x+1.116*u, 13.952, -.84+1.116*v), .078, m.brass, 5)
                m.rod((x+1.116*u, 13.952, -.84+1.116*v),
                      (x+.076*u, 15.762, -.84+.076*v), .063, m.brass, 5)
                lantern(x+1.886*u, 11.714, -.84+1.886*v, .193, sylvan.light)
            for k in range(3):
                x = -1.63+s*(2.217+k*.896)
                m.rod((x, 8.514, 2.619), (x, 10.153, 2.619), .061, m.brass, 6)
                lantern(x, 10.11, 2.619, .209, sylvan.light)


def _acropolis(level):
    marsh.hall(level)
    # A gallery of trophies on the overhang, followed by two reed watch fires.
    for s in (-1, 1):
        for j in range(4):
            z = 2.017-j*1.497
            shell(4.015*s, 4.858, z+.256, .626)
            horn(3.987*s, 4.087, z, s, 1.768, bone)
            marsh._moss(s*4.141, 4.116, z, .447)
    if level >= 3:
        for s in (-1, 1):
            # One roofed watch fire and a lower, exposed horn lookout.
            h = 2.153 if s < 0 else (3.061 if level == 3 else 3.68)
            _pavilion(s*3.173, -1.849, 7.129, 1.273, h, swamp, roof=s > 0)
            lantern(s*3.173, 7.326+h*.36, -1.849, .617, swamp.light)
            if s < 0:
                for j in (-1, 1):
                    horn(s*3.173+j*.926, 9.166, -1.849, j, 1.919, bone)
            m.beam((3.173*s, 7.128, -1.847), (3.173*s, 4.038, -1.847), .412, m.post)
            _fan(s*1.238, 7.439, 2.837, s, 2.764, (bone, "c4a26b", "957047"))
    if level == 4:
        for s in (-1, 1):
            horn(.675*s, 8.117, 2.244, s, 3.718, bone)
            for i in range(5):
                x = s*(1.834+i*.543)
                horn(x, 7.151, 2.291, -s, 2.786-i*.39, bone)
                if i%2 == 0:
                    shell(x, 7.203, 2.722, .352)
        shell(0, 9.881, 2.371, 1.293)
        lantern(0, 9.578, 2.669, .447, swamp.light)


_DWELLINGS = {
    "pixie": _pixie, "satyr": _satyr, "hunter": lambda up: _gallery(up, False),
    "blade-dancer": lambda up: _circle(up, False), "druid": lambda up: _circle(up, True),
    "pegasus": lambda up: _gallery(up, True), "moon-doe": _moon, "treant": _treant,
    "fire-bird": _fire_bird, "lizardman": lambda up: _hut(up, False), "kappa": lambda up: _hut(up, True),
    "mantis": _mantis, "shaman": _shaman, "basilisk": lambda up: _den(up, "basilisk"),
    "owlbear": lambda up: _den(up, "owlbear"), "gorgon": lambda up: _den(up, "gorgon"),
    "wyvern": lambda up: _ruin(up, True), "hydra": lambda up: _ruin(up, False),
}


def draw(town, plot, level):
    if plot == "town-hall":
        (_court if town == "sylvan" else _acropolis)(level)
        detail.civic(town == "sylvan", level)
    else:
        name = plot.removeprefix("dwelling-" + town + ".")
        _DWELLINGS[name](level == 2)
        detail.dress(name, level == 2)
