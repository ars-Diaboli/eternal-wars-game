"""Reed marshes and the two hooded serpents of Dragon Utopia."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  SHADOW, SIDES, TEAM, WOOD, X, Y, Z, Skin, blend, unit, v)
from . import swamp_anatomy as sculpt
from . import swamp_fauna as fauna
from . import swamp_tribe as tribe
from .swamp_hide import courses, tortoise_plate

MOSS, JADE, SEA, REED = '696137', '455952', '5eaf97', 'ab965d'
BLOOD, INK, RUST = '672632', '19171a', '9c5129'
SCALE, VEIN, FEATHER = 16, 9, 11


def quill(m, bone, a, b, width, normal, base, tip, bend=.32):
    """Orient the feather's rachis along its shaft, independent of joint rotation."""
    if m.detail:
        return sculpt.plume(m, bone, a, b, width, normal, base, tip, bend)
    start = len(m.xyz)
    m.vane(bone, a, b, width, normal, base, tip, FEATHER, bend)
    m.finish[start:] = [(FEATHER, .5, 0)] + [
        (FEATHER, u, t) for t in (.32, .76) for u in (0, .5, 1, .5)] + [(FEATHER, .5, 1)]


def carapace(m, bone, p, normal, along, length, width, paint, edge, finish=METAL):
    """Rounded, overlapping scute. The arched upper rim casts a line across the next plate."""
    if m.detail:
        return sculpt.scute(m, bone, p, normal, along, length, width, paint, edge, finish, 16)
    n = unit(normal)
    a = unit(along-n*np.dot(along, n))
    m.loft(bone, paint, [(p-.028*n, length*.92, width*.91),
                         (p, length, width, edge), (p+.029*n, length*.74, width*.64)],
           7, finish, n, a)


def winding(m, joint, path, paint, belly, n=10, finish=SCALE):
    """Round coils. Transport the lateral axis so tight bends keep their belly stripe."""
    if m.detail:
        return sculpt.coil(m, joint, path, paint, belly, finish)
    lateral = Z
    for i, (p, radius, *bind) in enumerate(path):
        tangent = unit(path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0])
        lateral = unit(lateral - tangent*np.dot(tangent, lateral))
        under = np.cross(tangent, lateral)
        first = len(m.xyz)
        for j in range(n):
            a = tau*j/n
            q = p+radius*(cos(a)*lateral+sin(a)*under)
            m.point(bind[0] if bind else joint, q, belly if sin(a) > .56 else paint, finish)
        if i:
            m.join(first-n, n)
        if i in (0, len(path)-1):
            for j in range(1, n-1):
                a, b = first+j, first+j+1
                m.tris.append((first, a, b) if i else (first, b, a))


def clawed(m, joint, p, paint, span=1, web=False):
    if m.detail:
        return sculpt.paw(m, joint, p, paint, span, web)
    m.oval(joint, paint, p+.036*X, (.097*span, .059, .082*span), 7, SCALE)
    if web:
        # The three long fingers share a scalloped web against the ground.
        center = p+.014*X-.018*Y
        start = m.point(joint, center, paint, SCALE)
        for i in range(-2, 3):
            tip = p+span*v((.095 if i%2 else .153)-.013*abs(i), -.028, .053*i)
            j = m.point(joint, tip, 'a18a55', SCALE)
            if i > -2:
                m.tris.append((start, j, j-1))
    for i in (-1, 0, 1):
        toe = p+span*v(.149-.021*abs(i), -.012, (.106 if web else .076)*i)
        m.tube(joint, paint, p+.023*X+.024*i*Z, toe, .036*span, .022*span, 5, SCALE)
        if web:
            m.spike(joint, '968461', toe, toe+v(.054, -.027, .031*i), .025, SCALE)
        else:
            m.spike(joint, 'b09e74', toe+.007*Y, toe+v(.062, -.031, .017*i), .023)


def legs(m, paint, ranks, height=.42, width=.145, bulk=.111):
    for s in SIDES:
        for i, x in enumerate(ranks):
            front = i == 0 and len(ranks) > 1
            hip = v(x, height, s*width)
            knee = hip+v(.08 if front else -.091, .201-height, .067*s)
            foot = knee+v(.058*s-.033 if front else .044-.043*s, -.156, .04*s)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s, str(i))
            shin = m.bone('Hock', leg, knee, s if front else -s, str(i))
            if m.detail:
                sculpt.leg(m, leg, shin, hip, knee, foot, s, bulk, paint)
                continue
            # A single taper bridges the knee and the hock.
            m.loft(leg, paint, [(foot-.018*Y, .056, .046, paint, shin),
                        (foot+.047*Y-.017*X, .046, .044, paint, shin),
                        (knee-.044*Y, .064, .061, paint, shin),
                        (knee, .072, .065, paint, blend(leg, shin, .57)),
                        (knee+.036*Y, .073, .077),
                        (.32*knee+.68*hip+.031*s*Z, bulk*1.13, bulk),
                        (hip+.013*Y, bulk*1.31, bulk*.93),
                        (hip+.122*Y, bulk*.69, bulk*.64)], 9, SCALE)
            clawed(m, shin, foot, paint, .9)


def torso(m, paint, size, y=.48, finish=CLOTH):
    length, height, width = size
    m.loft(0, paint, [(v(x*length, y+rise), ry*height, rz*width)
                      for x, rise, ry, rz in ((-1, .02, .44, .44), (-.77, .01, .84, .89),
                              (-.38, 0, .92, .99), (.05, 0, .94, .94), (.47, .031, 1.12, 1.04),
                              (.77, .043, 1, .92), (1, .039, .58, .69))], 26 if m.detail else 14,
           finish, X, Y, smooth=4 if m.detail else 1)
    if m.detail and m.name in ('basilisk','wyvern','wyvern-monarch','hydra'):
        # Exposed underside runs from flank to flank beneath the dorsal armour.
        courses(m,26,25,14,16,paint,'756441',reverse=True,arc=(1.34,3.54))


def tail(m, paint, belly, base, whip=False):
    joint = m.bone('Tail', 0, base)
    path = [(base, .127)]
    if whip:
        # Keep the whip unbroken at the narrow tip. Spiral the diminishing radius
        # through a near-vertical loop above the rear hock.
        count = 13 if m.name == 'chaos-hydra' else 18 if m.name == 'greater-basilisk' else 24
        for i in range(1, count+1):
            t = i/count
            a = 1.02*tau*t+.21
            r = .34-.207*t
            end = base+v(-.357+r*cos(a)-.11*t, .069-r*sin(a)+.082*t, .071-.383*t)
            path.append((end, .006+.101*(1-t)**1.39))
        m.vane(joint, end+.007*Y, end+v(-.055, -.097), .018, Z, paint, belly)
        if m.name == 'wyvern-monarch':
            m.spike(joint, 'aabd63', end+v(-.043, -.071), end+v(-.061, -.131), .008, LIGHT)
    else:
        for i in range(1, 12):
            t = i/11
            path.append((base+v(-.65*t+.048*t**3, -.319*sin(t*2.08), .283*t**3),
                         .008+.116*(1-t)**1.17))
    winding(m, joint, path, paint, belly, 8)


def reptile(m, parent, p, k, paint, throat, iris, crest, s=0, label=''):
    """Tapered maxilla, slit pupils set beneath supraorbital ridges and a hinged jaw."""
    hunter = m.name.startswith('lizard')
    dragon = 'wyvern' in m.name
    hydra = 'hydra' in m.name
    drop = .108 if hydra else .018 if hunter else .071
    length = 1.23 if dragon else 1
    def at(x, y, z=0):
        return p+k*v(x*length, y, z)

    h = m.bone('Skull', parent, p, s, label)
    jaw = m.bone('Jaw', h, at(.023, -.034), s, label)
    head_start = len(m.xyz)
    if m.detail:
        sculpt.reptile(m, h, jaw, at, k, paint, throat, iris, hunter, hydra, dragon)
        tilt_head(m, head_start, p, hunter, hydra, dragon)
        return h
    m.loft(h, paint, [(at(x, y), ry*k, rz*k) for x, y, ry, rz in (
        (-.093, .014, .071, .089), (-.015, .026, .097, .142), (.062, .036, .088, .146),
        (.13, .028, .068, .115), (.203, .016, .045, .086), (.265, .009, .042, .075),
        (.295, -.001, .022, .054))], 10, SCALE, X, Y)
    chin = throat if not hydra else paint
    m.loft(jaw, chin, [(at(-.048, -.038), .06*k, .109*k), (at(.026, -.056), .054*k, .132*k),
                       (at(.127, -.049-drop*.47), .033*k, .114*k),
                       (at(.241, -.046-drop), .021*k, .078*k),
                       (at(.274, -.033-drop), .016*k, .042*k)], 7, SCALE, X, Y)
    if not hunter:
        m.loft(jaw, BLOOD, [(at(.015, -.029), .046*k, .11*k),
                            (at(.105, -.027-drop*.37), .026*k, .086*k),
                            (at(.233, -.023-drop), .009*k, .059*k)], 7, CLOTH, X, Y)
    for side in SIDES:
        eye = at(.102, .049, .128*side)
        m.oval(h, INK, eye, (.042*k, .032*k, .017*k), 6)
        m.oval(h, iris, eye+k*v(.006, 0, .011*side), (.025*k, .018*k, .012*k), 6, LIGHT)
        m.oval(h, INK, eye+k*v(.011, 0, .022*side), (.005*k, .017*k, .005*k), 4)
        m.vane(h, at(.195, .031, .085*side), at(-.138, .144, .147*side), .034*k,
               Y+side*Z, paint, throat if hunter else paint, SCALE, .46)
        m.oval(h, SHADOW, at(.249, .033, .059*side), (.016*k, .009*k, .013*k), 5)
        if not hunter:
            for i in range(4):
                q = at(.244-i*.035, -.017, side*(.069+.011*i))
                m.spike(h, LINEN, q, q+k*v(-.017, -.103 if i == 0 else -.046+i*.004), .015*k, CLOTH)
            m.spike(jaw, LINEN, at(.174, -.031-drop*.71, .086*side), at(.16, .003-drop*.71, .09*side), .012*k)
        if crest:
            for i in range(4):
                q = at(.023, .087-.038*i, .093*side)
                tip = q+k*v(-.301+.022*i, .094-.043*i+.038*cos(2*i), .081*side)
                m.vane(h, q, tip, .033*k, side*Z, paint, crest, TEAM if i == 2 else SCALE, .25)
                if hydra and i and i < 3:
                    # Small swept fins bridge the spines without filling in the scallops.
                    m.vane(h, q+.051*k*Y, tip+.064*k*Y+.046*k*X, .07*k, side*Z,
                           paint, crest, VEIN, .18)
        if not hydra:
            for i in range(4):
                q = at(.114-.04*i, .008, .119*side)
                m.vane(h, q, q+k*v(-.115, -.047, .031*side), .024*k, side*Z, paint, throat, SCALE, .45)
    if not (hunter or hydra):
        t = at(.347, -.134)
        m.tube(jaw, BLOOD, at(.152, -.065), t, .01*k, .006*k, 5)
        for side in SIDES:
            m.spike(jaw, RUST, t, at(.396, -.24, .041*side), .008*k)
    # Keep both articulated pivots and draw the jaws forward to a narrow point.
    # The long-necked fliers carry their heads dipped towards the ground.
    tilt_head(m, head_start, p, hunter, hydra, dragon)
    return h


def tilt_head(m, head_start, p, hunter, hydra, dragon):
    for i in range(head_start, len(m.xyz)):
        x, y, z = m.xyz[i]-p
        slope = .37 if dragon else .102 if not hunter else .02
        m.xyz[i] = p+v(x*(1.07 if dragon else .97), y*(.78 if dragon else .91)-slope*x,
                       z*(.72 if dragon else .84 if hydra else .93))


def hood(m, neck, p, k, paint, lining):
    spread = {s: m.bone('Plume', neck, p+k*v(-.102, -.365, .07*s), s) for s in SIDES}
    if m.detail:
        return sculpt.hood(m, neck, spread, p, k, paint, lining, False)
    # Arch the hood backwards and roll both lips toward the throat.
    rings = [(-.54, .12), (-.39, .222), (-.22, .344), (-.07, .407), (.042, .383), (.119, .29), (.141, .117)]
    for s in SIDES:
        flap = spread[s]
        starts = {}
        for i, (height, radius) in enumerate(rings):
            for face in SIDES:
                row = []
                start = len(m.xyz)
                for j in range(8):
                    t = j/7
                    x = -.102-.17*(1-t*t)*(.85+.15*cos(i*.86))+.037*face
                    y = height+.034*t*t-.046*sin(i*.88)*t
                    q = p+k*v(x, y, radius*t*s)
                    row.append(q)
                    m.point(blend(neck, flap, t), q, lining if j==7 else paint, SCALE)
                    if i and j:
                        b = len(m.xyz)-1
                        a = starts[face]+j
                        for tri in ((a-1, a, b), (b, b-1, a-1)):
                            m.tris.append(tri if s*face<0 else tri[::-1])
                starts[face] = start
                if face > 0:
                    a = p+k*v(-.068, height-.128, .076*s)
                    m.vane(flap, a, row[-1]+v(.013, .041, .018*s), .049*k, X, paint, lining, SCALE, .36)
                    m.tube(flap, lining, row[-2], row[-1], .014*k, .008*k, 5)
            if i in (0, len(rings)-1):
                for j in range(7):
                    a, b = starts[-1]+j, starts[1]+j
                    for tri in ((a, b, b+1), (b+1, a+1, a)):
                        m.tris.append(tri if (i==0)==(s>0) else tri[::-1])
            if i:
                # Stitch the two faces at their rolled outer edges.
                a, b = starts[-1]+7, starts[1]+7
                for tri in ((prev_a, prev_b, b), (b, a, prev_a)):
                    m.tris.append(tri if s>0 else tri[::-1])
            prev_a, prev_b = starts[-1]+7, starts[1]+7
        m.vane(flap, p+k*v(-.24, -.31, .172*s), p+k*v(-.285, .089, .273*s),
               .041*k, -X, paint, lining, TEAM)


def cobra_hood(m, neck, p, paint, bronze, royal):
    # The folded edge rolls forward at the crest and falls behind the jaw.
    k = 1.11 if royal else 1
    if m.detail:
        spread = {s: m.bone('Plume', neck, p+k*v(-.102, -.365, .07*s), s) for s in SIDES}
        return sculpt.hood(m, neck, spread, p, k, paint, bronze, royal)
    ribs = ((-.53, .131, -.166), (-.43, .22, -.237), (-.32, .306, -.304),
            (-.217, .377, -.362), (-.114, .412, -.379), (-.015, .411, -.341),
            (.065, .367, -.226), (.116, .294, -.091), (.132, .144, .016))
    for s in SIDES:
        flap = m.bone('Plume', neck, p+k*v(-.102, -.365, .07*s), s)
        start = len(m.xyz)
        rim, ridges, plates = [], [], []
        for i, (height, span, sweep) in enumerate(ribs):
            for face in (-s, s):
                for j in (range(9) if face == -s else reversed(range(9))):
                    t = j/8
                    depth = (.049-.037*t*t)*face
                    x = sweep-.151*(1-t*t)+depth+.012*cos(7*t)
                    y = height-.056*t*t+.029*sin(3*t)
                    q = p+k*v(x, y, span*t*s)
                    joint = blend(neck, flap, t)
                    m.point(joint, q, bronze if j == 8 or i == 8 else paint, SCALE)
                    if j == 8 and face == 1:
                        rim.append((q, .018*k, joint))
                    if j == 2 and face == 1:
                        root = q
                    if j == 5 and face == -1:
                        plate = q
            if i:
                m.join(len(m.xyz)-36, 18)
            if 1 <= i <= 7:
                # The raised ridges follow the fold instead of fanning out from a single pivot.
                tip = rim[i][0]+k*v(.014, -.013, .011*s)
                ridges.append((root-.029*Y, tip))
                plates.append((plate, rim[i][0]-.04*X))
        end = len(m.xyz)-18
        for j in range(1, 17):
            m.tris.extend([(start, start+j+1, start+j), (end, end+j, end+j+1)])
        for root, tip in ridges:
            m.vane(blend(neck, flap, .63), root, tip, .042*k, X-.48*s*Z, paint, bronze, SCALE, .48)
        for root, tip in plates:
            m.vane(blend(neck, flap, .76), root+.01*Y, tip+.017*X,
                   .06*k, -X+.7*s*Z, paint, bronze, SCALE, .19)
        winding(m, flap, rim, bronze, 'ffdb8d' if royal else 'd5b082', 6, METAL)
        a = p+k*v(-.283, -.105, .202*s)
        m.vane(flap, a, a+k*v(.103, -.242, .091*s), .036, -X+s*Z, paint, bronze, TEAM)
        if royal:
            # One long recurved horn sweeps back along the outer fold.
            winding(m, flap, [(p+v(x, y, z*s), r) for x, y, z, r in (
                (.067, .092, .119, .042), (-.126, .153, .204, .054),
                (-.28, .141, .266, .045), (-.39, .102, .292, .036),
                (-.471, .036, .313, .021), (-.503, -.082, .318, .002))], 'bb7635', EDGE, 7, METAL)


def cobra_head(m, neck, p, paint, bronze, royal):
    h = m.bone('Skull', neck, p)
    jaw = m.bone('Jaw', h, p+v(.023*.91*1.25, -.034*1.25))
    # Broad temples pinch sharply at the nasal bridge. A coloured lip separates
    # the pale fangs from the interior of the mouth at travel zoom.
    m.loft(h, paint, [(p+v(x, y), ry, rz) for x, y, ry, rz in (
        (-.137, .018, .096, .128), (-.037, .033, .117, .171), (.066, .04, .109, .167),
        (.136, .034, .084, .143), (.2, .024, .061, .113), (.266, .011, .061, .102),
        (.307, -.006, .045, .088), (.328, -.014, .022, .064))], 24 if m.detail else 12, SCALE, X, Y,
           smooth=3 if m.detail else 1)
    if m.detail:
        courses(m,24,22,14,21,paint,bronze,reverse=True,arc=(-1.61,3.22),finish=13)
    m.loft(jaw, bronze, [(p+v(x, y), ry, rz) for x, y, ry, rz in (
        (-.063, -.039, .071, .12), (.028, -.055, .066, .149),
        (.107, -.112, .042, .124), (.155, -.188, .034, .105),
        (.227, -.25, .026, .085), (.28, -.245, .013, .051))], 16 if m.detail else 9, SCALE, X, Y,
           smooth=3 if m.detail else 1)
    if m.detail:
        courses(m,16,16,12,16,bronze,'f2c583',arc=(1.45,3.38))
    m.loft(jaw, '722632', [(p+v(x, y), ry, rz) for x, y, ry, rz in (
        (.014, -.023, .06, .126), (.084, -.04, .063, .121),
        (.132, -.108, .05, .103), (.176, -.178, .027, .093),
        (.262, -.227, .012, .059))], 16 if m.detail else 8, CLOTH, X, Y, smooth=3 if m.detail else 1)
    if m.detail:
        sculpt.cobra(m, h, jaw, p, paint, bronze, royal)
    for s in SIDES:
        def at(x, y, z):
            return p+v(x, y, s*z)
        if not m.detail:
            eye = at(.129, .051, .145)
            m.oval(h, INK, eye, (.046, .032, .018), 7)
            m.oval(h, 'ffae25', eye+v(.007, 0, .011*s), (.024, .018, .012), 7, LIGHT)
            m.oval(h, INK, eye+v(.01, 0, .022*s), (.005, .017, .005), 4)
        m.loft(h, bronze, [(at(-.135, .12, .15), .012, .018),
                           (at(.018, .12, .139), .041, .041, paint),
                           (at(.103, .092, .153), .027, .024),
                           (at(.179, .052, .123), .009, .011)], 6, SCALE, X, Y)
        m.oval(h, INK, at(.286, .027, .066), (.021, .011, .014), 5)
        m.vane(h, at(.31, .018, .061), at(.198, .083, .064), .021, Y+s*Z, bronze, paint, SCALE)
        m.loft(h, bronze, [(at(x, y, z), r, r*.8) for x, y, z, r in (
            (-.048, -.023, .133, .036), (.086, -.022, .155, .023),
            (.208, -.03, .102, .019), (.303, -.042, .071, .018))], 6, SCALE, X, Y)
        winding(m, h, [(at(.268, -.032, .079), .024), (at(.277, -.072, .08), .023),
                       (at(.268, -.116, .08), .016), (at(.231, -.164, .075), .002)],
                'fff3ce', 'ce9255', 7, CLOTH)
        for i in range(4):
            q = at(.21-.033*i, -.029, .104+.012*i)
            m.spike(h, LINEN, q, q+v(-.009, -.039+i*.003), .012, CLOTH)
            q = at(.245-.023*i, -.232+.017*i, .066+.008*i)
            m.spike(jaw, LINEN, q, q+v(-.013, .032), .011, CLOTH)
        if royal:
            for d in (0, 1):
                winding(m, h, [(at(x, y, z+.061*d), r) for x, y, z, r in (
                    (.167, .067, .045, .017), (.046, .135, .055, .034),
                    (-.089, .173, .074, .031), (-.161-.068*d, .223, .091, .022),
                    (-.197-.067*d, .271, .115, .012), (-.164-.075*d, .299, .142, .001))],
                    'bd7633', EDGE, 6, METAL)
    tongue = m.bone('Pennon', h, p+v(.182, -.07))
    winding(m, tongue, [(p+v(.113, -.09), .022), (p+v(.166, -.162), .019),
                        (p+v(.245, -.191), .014), (p+v(.323, -.186), .012),
                        (p+v(.377, -.206), .011)], 'a64641', 'd87a68', 7, CLOTH)
    for s in SIDES:
        winding(m, tongue, [(p+v(.377, -.206), .009), (p+v(.412, -.251, .027*s), .008),
                            (p+v(.474, -.264, .046*s), .006), (p+v(.506, -.291, .052*s), .002)],
                'a64641', 'd87a68', 5, CLOTH)


def haspid(name, detail=False):
    m = Skin(name, 2.45, detail)
    royal = name == 'royal-haspid'
    paint, lining = ('776554', 'edb869') if royal else ('355b6a', 'd4a674')
    bronze = 'dc953d' if royal else 'b37e51'
    # Retain the two original pivots. Ease the skin across them instead of
    # rotating entire cross-sections rigidly on opposite sides of each bend.
    def pivot(i):
        a = -.36 + 1.26*tau*i/37
        return v(-.082+(.263+.008*i)*cos(a), .17+.011*cos(2*a)-.00053*max(0, i-21)**2,
                 (.173+.011*i)*sin(a))
    curl = m.bone('Tail', 0, pivot(13))
    tip = m.bone('Train', curl, pivot(25))
    # A clockwise double coil returns across the ground to the right.
    path = []
    for i in range(38):
        a = .24 - .304*i if i <= 25 else -7.36-.38*(i-25)
        radius = .164-.00081*max(0, i-25)**2
        q = v(-.082+(.264+.0098*i)*cos(a), radius+.005+.042*max(0, 1-i/15),
              (.164+.0116*i)*sin(a)+.082*max(0, i-35))
        if i < 10:
            joint = 0
        elif i < 16:
            joint = blend(0, curl, (i-9)/7)
        elif i < 22:
            joint = curl
        else:
            joint = blend(curl, tip, (i-21)/8) if i < 29 else tip
        path.append((q, radius, joint))
    path.extend([(v(.611, .036, .459), .031, tip), (v(.757, .024, .471), .003, tip)])
    # The outer loop falls toward the viewer, with the belly down and a bronze
    # seam on each flank. Wrap the scales in arc length around the entire coil.
    if detail:
        sculpt.coil(m, 0, path, paint, lining, sections=48, ground=True)
    else:
        ground_coils(m, path, paint, lining, bronze)

    return raised_cobra(m, path, paint, lining, bronze, royal)


def ground_coils(m, path, paint, lining, bronze):
    distance = 0
    start = len(m.xyz)
    n = 16
    for i, (p, r, joint) in enumerate(path):
        tangent = path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0]
        outside = unit(np.cross(Y, tangent))
        if i:
            distance += np.linalg.norm(p-path[i-1][0])
        for j in range(n):
            angle = tau*j/n
            shade = lining if cos(angle) > .67 else bronze if j in (3, 13) else paint
            q = p+r*(sin(angle)*outside-cos(angle)*Y)
            m.point(joint, q, shade, SCALE)
            m.finish[-1] = (SCALE, .62*j/n, distance/5.6)
        if i:
            m.join(start+n*(i-1), n)
    last = start+n*(len(path)-1)
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def raised_cobra(m, path, paint, lining, bronze, royal):
    hinge, p = v(.218, .33), v(.225, 1.065)
    spine = m.bone('Spine', 0, hinge)
    neck = m.bone('Neck', spine, v(.032, .655))
    chest = [(path[0][0], .148, 0), (v(.261, .267), .164, blend(0, spine, .27)),
             (v(.263, .353), .174, blend(0, spine, .61)), (v(.213, .448), .174, spine),
             (v(.131, .536), .168, spine), (v(.051, .61), .161, blend(spine, neck, .37)),
             (v(.002, .688), .154, blend(spine, neck, .73)), (v(-.026, .763), .155),
             (v(-.028, .845), .164), (v(.003, .921), .168),
             (v(.059, .993), .158), (v(.135, 1.043), .153), (p, .127)]
    winding(m, neck, chest, paint, lining, 18)
    for i in range(2, 11):
        q, rad, *bind = chest[i]
        t = unit(chest[i+1][0]-chest[i-1][0])
        n = unit(np.cross(t, Z))
        center = q + n*rad
        # Short overlapping belly shields, arching back around the flanks.
        m.loft(bind[0] if bind else neck, lining, [
            (center-.093*n-.142*Z+.038*t, .039, .01, bronze),
            (center-.015*n-.078*Z, .079, .018),
            (center+.001*n-.013*t, .071, .015),
            (center-.015*n+.078*Z, .079, .018),
            (center-.093*n+.142*Z+.038*t, .039, .01, bronze)], 14 if m.detail else 6,
               SCALE, Z, t, smooth=3 if m.detail else 1)
    cobra_hood(m, neck, p, 'c18b49' if royal else paint, bronze, royal)
    cobra_head(m, neck, p, 'c69250' if royal else paint, bronze, royal)
    return m


def basilisk(name, detail=False):
    m = Skin(name, 2.12, detail)
    greater = name == 'greater-basilisk'
    paint, belly = ('32504c', '8a9e71') if greater else ('454939', '81825c')
    torso(m, paint, (.468, .226, .211), .356, SCALE)
    legs(m, paint, (.28, -.006, -.295), .353, .16, .099)
    tail(m, paint, belly, v(-.387, .364), greater)
    p = v(.469, .913 if greater else .704)
    neck = m.bone('Neck', 0, v(.269, .417))
    winding(m, neck, [(v(.213, .352), .182, 0), (v(.278, .429), .184, blend(0, neck, .47)),
                      (v(.321, .543), .175), (p-v(.103, .093), .157), (p, .135)], paint, belly, 14)
    reptile(m, neck, p, 1.12, paint, belly, 'd7ff32' if greater else '74ff99', None if greater else belly)
    if greater:
        hood(m, neck, p, .872, paint, belly)
    for i in range(11):
        a = v(.363-.079*i, .567-.005*i-.0019*(i-4)**2)
        m.vane(0, a-.043*Y, a+v(-.113, (.173 if not greater else .091)-.009*i), .036,
               Z, paint, '978759', SCALE, .31)
        for s in SIDES:
            q = a+v(0, -.063, s*.132)
            m.vane(0, q+.058*X, q+v(-.097, .049, .043*s), .071, Y+s*Z, paint, paint, SCALE, .48)
            if greater and i in (0, 3, 6, 9):
                carapace(m, 0, q, Y+s*Z, X, .069, .061, BRONZE, REED)
            if not greater:
                for j in range(2):
                    scute = q + v(-.023*j, -.051*j, s*(.023+.039*j))
                    carapace(m, 0, scute, Y*(1-j)+s*Z, X, .071, .039, paint, '5f6149', SCALE)
                    m.spike(0, '827844', scute, scute+v(-.11, .049, .04*s), .018, SCALE)
    for s in SIDES:
        z = s*Z
        if greater:
            a = v(.443, .359, .032*s)
            b = v(.231, .566, .142*s)
            m.tube(0, BELT, a, b, .034, .039, 8)
            m.tube(0, REED, a+.024*Y, b+.024*Y, .013, .013, 6, METAL)
            m.spike(0, LINEN, a+.049*z, a+v(.046, -.104, .094*s), .025)
        for j in range(3):
            bone = next(i for i, (name, _, _) in enumerate(m.joints) if
                      name.endswith(('_R_' if s>0 else '_L_')+str(j)) and not name.startswith('Hock'))
            knee = m.joints[bone+1][2]
            hip = m.joints[bone][2]
            for k in (-1, 0, 1):
                a = hip+.089*z+.108*Y+k*.038*X
                m.vane(bone, a, knee+.055*z+k*.022*X, .047, z, paint, belly, SCALE, .56)
            if greater:
                t = unit(knee-hip)
                m.tube(bone, BELT, knee-.069*t, knee-.002*t, .094, .084, 10)
                for k in (.069, .002):
                    m.tube(bone, REED, knee-k*t, knee+(.013-k)*t, .099-k*.04, .099-k*.04, 8, METAL)
    if greater:
        carapace(m, 0, v(.452, .364), X, Y, .081, .081, BRONZE, REED)
    if detail:
        sculpt.dorsal(m, paint, belly)
    return m


def hydra(name, detail=False):
    m = Skin(name, 3.25, detail)
    chaos = name == 'chaos-hydra'
    paint, belly = ('322f29', '702631') if chaos else ('284236', '609078')
    torso(m, paint, (.398, .198, .261), .357, SCALE)
    legs(m, paint, (.216, -.269), .345, .182)
    tail(m, paint, belly, v(-.318, .365), True)
    for i in range(-2, 3, 1 if chaos else 2):
        s = int(np.sign(i))
        spread = abs(i)
        root = v(.074-.055*spread, .402, i*.076)
        p = v(.381-.057*spread, 1.324-.161*spread, i*(.262 if chaos else .187))
        neck = m.bone('Neck', 0, root, s, str(spread))
        bend = p+v(-.215, -.213, -.025*i)
        path = [(root, .114, 0), (root+v(.015, .177, .072*i), .102, blend(0, neck, .68)),
                (.4*root+.6*bend+v(.071, .074, .031*i), .09),
                (bend, .073), (p+v(-.142, -.059), .072), (p, .076)]
        winding(m, neck, path, paint, belly, 7 if chaos else 12)
        k = (.84 if chaos else .971)-.048*spread
        h = reptile(m, neck, p, k, paint, belly, 'dfbe58', belly, s, str(spread))
        if chaos:
            m.spike(h, 'a4d652', p+k*v(.222, -.093, .074), p+k*v(.236, -.219, .074), .014, LIGHT)
        for j in range(3 if chaos else 8):
            f = j/7
            a = bend+v(-.059+.061*f*f, .158*f)
            m.spike(neck, belly, a, a+v(-.093, .074), .026, SCALE)
        if not chaos:
            for j in range(6):
                t = (j+.5)/6
                q = (1-t)*path[2][0]+t*bend+.064*X
                m.vane(neck, q+.074*Y, q-.033*Y, .076, X, paint, belly, SCALE, .54)
    if detail:
        sculpt.dorsal(m, paint, belly, True)
        return m
    for i in range(6):
        for s in SIDES:
            p = v(.028-.075*i, .528-.007*i, s*.116)
            m.vane(0, p+.03*X, p+v(-.154, .083, .041*s), .084, Y, paint, LINEN if chaos else belly)
    return m


def wyvern(name, detail=False):
    m = Skin(name, 2.64, detail)
    king = name == 'wyvern-monarch'
    paint, lining = ('264846', '574434') if king else ('565935', '906e3e')
    torso(m, paint, (.351, .144, .122), .479, SCALE)
    legs(m, paint, (-.193,), .426, .105)
    tail(m, paint, lining, v(-.263, .486), True)
    p = v(.519, .902)
    neck = m.bone('Neck', 0, v(.226, .534))
    path = [(v(.166, .481), .131, 0), (v(.296, .517), .108, blend(0, neck, .59)),
            (v(.369, .595), .079), (v(.357, .671), .07), (v(.284, .792), .067),
            (v(.252, .88), .063), (v(.259, .972), .061), (v(.296, 1.019), .059),
            (v(.368, 1.036), .063), (v(.441, .987), .069), (p, .074)]
    winding(m, neck, path, paint, lining, 15)
    h = reptile(m, neck, p, .863, paint, lining, 'f8bf37', lining)
    if detail:
        sculpt.mane(m, neck, path, paint, lining)
    if king and not detail:
        for i in range(-2, 3):
            a = p+v(.025, .078, i*.052)
            m.vane(h, a, a+v(-.195, .216-.026*abs(i), .047*i), .032, Z, paint, REED, METAL, .34)
    for i in range(2, 10):
        tangent = unit(path[i+1][0]-path[i-1][0])
        ridge = np.cross(Z, tangent)
        a = path[i][0]+.046*ridge
        m.vane(neck, a-.015*ridge, a+.057*ridge-.058*tangent, .017, Z, paint, lining, SCALE)
        for side in SIDES:
            scale = path[i][0]+.054*side*Z
            m.vane(neck, scale+.062*tangent, scale-.091*tangent, .041,
                   side*Z, paint, lining, SCALE, .41)
    for s in SIDES:
        root = v(.165, .512, .107*s)
        elbow = v(-.041, .399, .283*s)
        wrist = v(.316, .057, .383*s)
        wing = m.bone('Shoulder', 0, root, s)
        fan = m.bone('Wrist', wing, wrist, s)
        winding(m, wing, [(root, .093, blend(0, wing, .68)), (.6*root+.4*elbow, .084),
                          (elbow, .059), (.8*elbow+.2*wrist, .071),
                          (.44*elbow+.56*wrist, .056), (wrist, .044, blend(wing, fan, .48))],
                paint, lining, 10)
        clawed(m, fan, wrist, paint)
        # Scallops between five raised metacarpals. Bow each panel between its stiff ribs.
        tips = [v(x, y, z*s) for x, y, z in ((-.233, 1.58, .379), (-.564, 1.476, .504),
                 (-.788, 1.279, .498), (-.871, 1.016, .469), (-.798, .762, .429),
                 (-.633, .589, .324), (-.324, .45, .197))]
        z = s*Z
        knuckle = v(.016, .874, .413*s)
        m.oval(fan, paint, knuckle, (.059, .063, .065), 9, SCALE)
        m.loft(fan, paint, [(wrist, .044, .049), (.71*wrist+.29*knuckle, .058, .047),
                            (.37*wrist+.63*knuckle, .039, .035),
                            (knuckle, .036, .031)], 21 if detail else 11, SCALE, knuckle-wrist, Z,
               smooth=3 if detail else 1)
        m.spike(fan, REED, knuckle, knuckle+v(.05, .084), .024)
        if detail:
            sculpt.bat(m, fan, wrist, elbow, knuckle, tips, paint, lining, s, king)
            continue
        for i, tip in enumerate(tips):
            # A common wrist carries the fan. The trailing edge returns to the planted talon.
            if i==0:
                m.vane(fan, wrist, tip, .072, z, paint, lining, VEIN, .18)
            m.tube(fan, paint, knuckle, tip, .028, .009, 7, SCALE)
            for t in (.23, .47, .71):
                q = (1-t)*knuckle+t*tip
                m.vane(fan, q-.084*(tip-knuckle), q+.133*(tip-knuckle), .019,
                       z, paint, '8e7951', SCALE, .87)
            m.spike(fan, REED, tip-.034*Y, tip+v(-.042, .066), .021)
            if not i:
                continue
            start = len(m.xyz)
            for j in range(7):
                t = j/6
                edge = (1-t)*tips[i-1]+t*tip
                for a in range(6):
                    r = (.018+.1964*a)*(1-.133*sin(t*tau/2))
                    q = knuckle+r*(edge-knuckle)+sin(tau*r/2)*v(-.011, .012, -.075*s*sin(t*tau/2))
                    m.point(fan, q, lining if j in (2, 3, 4) else ('362821' if king else '674723'), VEIN)
                    m.finish[-1] = (VEIN, t, r)
                    if a and j:
                        b = start+j*6+a
                        for tri in ((b-7, b-6, b), (b, b-1, b-7)):
                            m.tris.append(tri if s > 0 else tri[::-1])
        start = len(m.xyz)
        for j in range(8):
            t = j/7
            for i in range(7):
                r = i/6
                a = .98*knuckle+.02*wrist+t*.98*(wrist-knuckle)
                b = (1-t)*tips[-1]+t*elbow
                q = (1-r)*a+r*b-v(.025*(1-t), .028*t-.014*(1-t), .051*s*t)*sin(tau*r/2)
                m.point(fan, q, lining if i<4 else paint, VEIN)
                m.finish[-1]=(VEIN, t, r)
                if i and j:
                    k = start+7*j+i
                    for tri in ((k-8, k-7, k), (k, k-1, k-8)):
                        m.tris.append(tri if s>0 else tri[::-1])
        for i in range(6):
            q = wrist+.15*i*(knuckle-wrist)
            m.vane(fan, q, q+v(-.013, .181, .045*s), .026, z, paint, REED, SCALE, .45)
    return m


def insect(name, detail=False):
    m = Skin(name, 1.33, detail)
    fly = name == 'serpent-fly'
    paint, trim = ('61351f', 'bf894a') if fly else ('555323', 'a7914b')
    spine = m.bone('Spine', 0, v(0, .56))
    m.loft(spine, paint, [(v(-.118, .424), .098, .093), (v(-.079, .54), .095, .081),
                          (v(-.031, .609), .081, .112, trim), (v(.013, .691), .055, .074),
                          (v(.064, .817), .048, .052), (v(.082, .883), .073, .082, trim),
                          (v(.116, .958), .054, .061)], 18 if detail else 10, SCALE,
           smooth=3 if detail else 1)
    if detail:
        courses(m,18,19,12,16,paint,trim,reverse=True,finish=METAL)
    if fly:
        coil = m.bone('Tail', 0, v(-.114, .487))
        path = [(v(-.076, .535), .106, 0), (v(-.199, .485), .115),
                (v(-.242, .411), .117), (v(-.153, .361), .116), (v(.123, .337), .103),
                (v(.232, .284), .097), (v(.231, .211), .091), (v(.047, .184), .087),
                (v(-.193, .165), .083), (v(-.339, .125, .043), .081),
                (v(-.37, .091, .149), .074), (v(-.19, .079, .236), .069),
                (v(.165, .053, .264), .044), (v(.342, .036, .313), .027),
                (v(.462, .027, .341), .003)]
        refined = [path[0]]
        for j in range(1, len(path)-1):
            c, r = path[j]
            for i in (j-1, j+1):
                q, d = path[i][:2]
                refined.append((.7*c+.3*q, .7*r+.3*d))
        winding(m, coil, refined+[path[-1]], paint, 'd5a35b', 12)
    else:
        abdomen = m.bone('Tail', 0, v(-.115, .495))
        m.loft(abdomen, paint, [(v(-.678, .212), .012, .012), (v(-.566, .319), .07, .081),
                    (v(-.447, .416), .114, .115), (v(-.261, .473), .112, .128),
                    (v(-.072, .496), .078, .074, trim)], 22 if detail else 12, SCALE, X, Y,
               smooth=3 if detail else 1)
        for i in range(5):
            a = v(-.133-.076*i, .491-.005*i*i)
            m.tube(abdomen, '796a28', a, a-v(.027, .011), .102, .116, 9, SCALE)
        for s in SIDES:
            for i in range(5):
                a = v(-.11, .562+.013*i, .023*s*i)
                b = v(-.681+.032*i, .307-.019*i, .032*s*i)
                if detail:
                    m.loft(abdomen,paint,[(a,.021,.017),(.75*a+.25*b+.021*Y,.071,.036,trim),
                                          (.43*a+.57*b+.044*Y,.078,.026),
                                          (.21*a+.79*b+.037*Y,.043,.014),(b,.002,.003,trim)],
                           15,METAL,b-a,s*Z-Y,smooth=3)
                    sculpt.moss(m,abdomen,.37*a+.63*b,.139,s,3)
                    continue
                m.vane(abdomen, a, b, .053, Y+s*Z, paint, trim, METAL, .6)
    h = m.bone('Skull', spine, v(.12, .954))
    m.loft(h, trim, [(v(.274, .911), .021, .023), (v(.236, .955), .056, .064),
                     (v(.205, .991), .066, .097), (v(.17, 1.041), .087, .122, paint),
                     (v(.098, 1.083), .051, .071, paint)], 19 if detail else 10, METAL,
           smooth=3 if detail else 1)
    if detail:
        courses(m,19,13,9,16,paint,trim,finish=METAL)
    jaw = m.bone('Jaw', h, v(.207, .96))
    for s in SIDES:
        z = s*Z
        eye = v(.213, 1.022)+.094*z
        if detail:
            fauna.mantid(m, h, jaw, spine, s, paint, trim)
        else:
            m.oval(h, '273a26', eye, (.054, .064, .042), 9, METAL)
            m.oval(h, '4f8456', eye+.016*X+.014*z, (.043, .048, .032), 7, METAL)
            m.vane(h, eye-.022*X+.044*z+.022*Y, eye+.038*X+.044*z-.012*Y, .013, z,
                   '54b580', 'b9fff0', LIGHT)
            m.vane(h, eye+.062*X-.014*Y, eye-.213*X+.134*Y+.079*z, .039, z, paint, trim, METAL, .4)
        for j in range(3):
            a = v(-.042+.044*j, .614+.079*j)+(.092-.016*j)*z
            m.vane(spine, a+.056*X, a+v(-.129, .105), .078, z, trim, paint, METAL, .27)
        winding(m, jaw, [(v(.232, .965)+.044*z, .031), (v(.288, .948)+.031*z, .022),
                         (v(.306, .917)+.019*z, .014), (v(.299, .887)-.011*z, .002)],
                '744021', SHADOW, 5, METAL)
        a = v(.164, 1.069)+.044*z
        winding(m, h, [(a, .012), (a+v(-.052, .144)+.059*z, .008), (a+v(-.138, .218)+.157*z, .006),
                     (a+v(-.24, .235)+.243*z, .004), (a+v(-.394, .199)+.286*z, .002)], trim, paint, 5)
        root = v(.097, .829)+.069*z
        bend = v(.118, .518)+.232*z
        hinge = v(.434, .937)+.261*z
        tip = v(.582, .546)+.266*z
        limb = m.bone('UpperArm', spine, root, s)
        blade = m.bone('Sword', limb, hinge, s)
        m.loft(limb, paint, [(root, .052, .036), (.52*root+.48*bend, .039, .035),
                             (bend, .047, .042, trim)], 15 if detail else 7, SCALE, bend-root, Z,
               smooth=3 if detail else 1)
        if detail:
            courses(m,15,7,9,9,paint,trim,finish=METAL)
        m.loft(limb, paint, [(bend-.026*Y, .024, .027),
                             (.8*bend+.2*hinge, .056, .042, trim),
                             (.47*bend+.53*hinge, .072, .046),
                             (.18*bend+.82*hinge, .061, .041),
                             (hinge, .035, .031, trim)], 18 if detail else 6, METAL, hinge-bend, X,
               smooth=3 if detail else 1)
        if detail:
            courses(m,18,13,15,12,paint,trim,finish=METAL)
        if not detail:
            m.vane(limb, bend-.025*Y, hinge+.031*Y, .087, z, paint, trim, METAL, .63)
        for i in range(0 if detail else 6):
            q = bend+(.17+i*.117)*(hinge-bend)
            m.spike(limb, trim, q, q+v(.085, -.052), .019)
        m.oval(limb, trim, hinge, (.044, .059, .042), 7, METAL)
        m.vane(spine, root, root+v(-.113, .081)+.036*z, .026, z, paint, trim, TEAM)
        # A sickle with a raised keel, broad heel and recurved, serrated edge.
        arc = [(hinge+v(x, y), w, d, colour) for x, y, w, d, colour in (
               (.0, .044, .012, .014, trim), (.058, -.033, .041, .023, trim),
               (.114, -.121, .051, .021, 'a66b2b'), (.151, -.209, .044, .017, '99612d'),
               (.16, -.308, .031, .012, '734224'), (.146, -.392, .019, .008, '68291a'))]
        if detail:
            fauna.sickle(m, limb, blade, bend, hinge, arc, tip, s, paint, trim)
        else:
            m.loft(blade, trim, arc+[(tip+v(-.047, -.103), .002, .002, 'b4723a')], 6, METAL, -Y, X)
        for i in range(0 if detail else 8):
            a = arc[1+i//2][0]
            if i%2:
                a = .5*(a+arc[2+i//2][0])
            m.spike(blade, 'ae692c', a, a+v(-.12+.011*i, -.07), .021)
        for i in range(2):
            a = v(-.024-.12*i, .613-.131*i)+.092*z
            if fly:
                b = v(-.479-.37*i, 1.287-.56*i)+(.783-.24*i)*z
                wing = m.bone('Wing', spine, a, s, str(i))
                normal = X*.62+.06*Y+z
                t = unit(np.cross(normal, b-a))
                if detail:
                    fauna.forewing(m, wing, a, b, t, z, paint, trim)
                    continue
                start = len(m.xyz)
                m.loft(wing, 'a68149', [(a+u*(b-a), w, .009, c)
                       for u, w, c in ((0, .019, '88572c'), (.33, .085, '926e37'),
                                     (.66, .138, 'ae884b'), (.87, .118, 'c89d60'), (1, .026, '87582a'))],
                       9, VEIN, b-a, t)
                for j, q in enumerate(m.xyz[start:]):
                    m.finish[start+j]=(VEIN, .5+np.dot(q-a, t)*3.2, .25*(j//9))
                m.tube(wing, paint, a, b, .019, .008, 6)
                for j in range(3):
                    q = a+(.24+.183*j)*(b-a)
                    edge = t
                    for side in SIDES:
                        m.tube(wing, BRONZE, q, q+.099*side*edge+.09*(b-a), .009, .004, 4)
            else:
                b = v(.173-.612*i, .631-.074*i)+.294*z
                c = v(.268-.791*i, .031)+.367*z
                leg = m.bone('Thigh', 0, a, s if i else -s, str(i))
                lower = m.bone('Shin', leg, b, s if i else -s, str(i))
                m.loft(leg, paint, [(a, .036, .038), (.51*a+.49*b, .053, .046),
                                    (b, .032, .034)], 8, SCALE, b-a, Y)
                m.oval(leg, trim, b, (.044, .055, .041))
                c = c+v(.074-.138*i, 0, .079*s)
                if detail:
                    fauna.insect_legs(m, leg, lower, a, b, c, z, paint, trim, s)
                    continue
                m.loft(lower, paint, [(b, .03, .028), (.87*b+.13*c, .048, .033, trim),
                                      (.37*b+.63*c, .026, .019), (c, .014, .012, '563522')],
                       6, SCALE, c-b, X)
                m.spike(lower, trim, c, c+v(.113, -.026), .023)
                for j in range(3):
                    q = (.18+.23*j)*(b-a)+a
                    m.vane(leg, q-.024*Y, q+.34*(b-a)+.079*Y, .034, z, paint, trim, METAL, .4)
                for j in SIDES:
                    m.spike(lower, '815837', c, c+v(.113, -.019, .051*j), .02)
                for j in range(4):
                    q = b+(.18+j*.175)*(c-b)
                    m.spike(lower, trim, q, q+v(-.058, .042), .015)
    if detail:
        fauna.insect_build(m, fly)
    return m


def owlbear(name, detail=False):
    m = Skin(name, 2.15, detail)
    elder = name == 'elder-owlbear'
    coat, disc, edge = ('362322', '905530', 'ac5929') if elder else ('543529', 'c0a986', '603925')
    torso(m, coat, (.446, .332, .311), .566, FUR)
    neck = m.bone('Bite', 0, v(.188, .594))
    m.loft(neck, coat, [(v(.219,.323), .146, .135), (v(.24,.493), .253, .259),
                        (v(.207,.708), .281, .298), (v(.178,.872), .248, .296),
                        (v(.12,.976), .157, .241), (v(.089,1.016), .086, .125)], 24 if detail else 12, FUR,
           smooth=3 if detail else 1)
    h = m.bone('Skull', neck, v(.328, .801))
    jaw = m.bone('Jaw', h, v(.498, .766))
    m.loft(h, coat, [(v(.393, .614), .109, .104), (v(.369, .727), .187, .218),
                   (v(.368, .842), .203, .258), (v(.339, .979), .183, .219),
                   (v(.286, 1.062), .107, .145), (v(.229, 1.098), .051, .072)], 24 if detail else 14,
           FUR, smooth=3 if detail else 1)
    if detail:
        fauna.owl(m, h, jaw, neck, coat, disc, edge, elder)
        for s in SIDES:
            bear_limbs(m, s, coat, elder)
        fauna.bear_build(m)
        return m
    m.loft(h, '574635', [(v(.505, .82), .071, .078), (v(.574, .812), .069, .066, '8e8267'),
                         (v(.625, .785), .052, .044), (v(.653, .739), .029, .034, BOOT),
                         (v(.644, .673), .003, .005, INK)], 9, METAL, X-Y, Z)
    m.loft(jaw, INK, [(v(.474, .762), .082, .041), (v(.536, .708), .066, .027, BLOOD),
                       (v(.587, .617), .017, .014, '9f4233')], 7, CLOTH, X-Y, Z)
    m.spike(jaw, '775744', v(.488, .667), v(.61, .589), .066)
    for s in SIDES:
        z = s*Z
        eye = v(.534, .854)+.119*z
        for i in range(15):
            a = i*tau/15
            d = sin(a)*z+cos(a)*Y
            q = eye+.061*d
            b = eye+.156*d-.037*X-.058*Y-.018*z+.012*sin(i*7)*d
            quill(m, h, q+.034*X, b, .046, X+z, coat, disc)
            quill(m, h, q+.012*X, b+.072*d-.028*X, .059, X+z, disc, edge)
        for j, colour in enumerate((INK, 'e29a21' if elder else 'c0611a', INK)):
            r = (.058, .036, .018)[j]
            m.oval(h, colour, eye+(.023+.017*j)*X, (.034-j*.007, r, r*1.14),
                   9, LIGHT if j==1 else CLOTH)
        for i in range(4):
            q = eye+v(.067, -.017+.015*i)-.083*z
            quill(m, h, q, q+v(-.131, .117+.028*i)+.259*z, .034, X+z, disc, coat)
            a = v(.382-.029*i, .939)+.171*z
            quill(m, h, a, a+v(-.077, .277-i*.032)+.097*z, .052, z, coat, edge)
        for j in range(3):
            for i in range(6):
                a = v(.46-.021*i-.027*j, .702-.072*j)+(.024+.041*i)*z
                quill(m, neck, a, a+v(.051, -.177+.012*i)+.042*z, .064, X+z,
                      coat, ('d6c1a6' if i < 3 else '774431') if elder else '8b5a3f')
        for i in range(7):
            for j in range(5):
                wave = sin(4.17*i+2.03*j)
                a = v(.232-i*.084+.02*wave, .987-.061*j-.014*i*i/4)+(.062+.053*j)*z
                b = a+v(-.17+.037*wave, -.012-.038*j-.016*i+.029*wave)+.093*z
                quill(m, 0, a, b, .084+.011*wave, Y+z, coat,
                      '5d3626' if (i+j)%3==0 else '9b552a' if elder else '875234', .56)
        bear_limbs(m, s, coat, elder)
    return m


def bear_limbs(m, s, coat, elder):
    z = s*Z
    for front in (False, True):
        root = v(.197 if front else -.245, .526)+.183*z
        lifted = front and s > 0
        bend = root+v(.142 if lifted else -.079, -.219)+.066*z
        foot = v(.545, .339, .346) if lifted else bend+v(.096, -.241)
        limb = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
        leg = m.bone('Hock', limb, bend, s if front else -s, 'fore' if front else 'rear')
        fur = 'c0aa8f' if elder and front else coat
        m.loft(limb, coat, [(root+.181*Y, .146, .126), (root, .207, .171),
                            (.52*root+.48*bend, .171, .132), (bend, .127, .116, coat, leg)],
               21 if m.detail else 11, FUR, -Y, X)
        if m.detail:
            fauna.shoulder_ruff(m, limb, root, bend, s, coat, elder and front)
            fauna.bear_paw(m, leg, bend, foot, s, front, elder, fur, coat)
            continue
        m.loft(leg, fur, [(bend-.13*(foot-bend), .106, .11, coat),
                          (.77*bend+.23*foot, .153, .133), (.23*bend+.77*foot, .129, .115),
                          (foot, .091, .114)], 11, FUR, foot-bend, z)
        m.oval(leg, fur, foot+.022*X, (.151, .087, .134), 9, FUR)
        for j in range(8):
            a = bend+.123*z+.034*(j-3)*X
            quill(m, leg, a+.075*Y, a+.75*(foot-bend)+.031*z-.036*sin(j*4)*Y,
                  .043, z, coat, fur)
        if front:
            m.tube(leg, RUST, bend, bend+.178*(foot-bend), .136, .134, 9, TEAM)
        for j in range(4):
            a = foot+.084*X+.063*(j-1.5)*Z
            b = a+v((.106 if elder else .077)-abs(j-1.5)*.021, .009, .011*(j-1.5))
            winding(m, leg, [(a, .037), (b, .031), (b+v(.034,-.026), .023),
                             (b+v(.044, -.074), .002)], '564136', INK, 5, METAL)


def gorgon(name, detail=False):
    m = Skin(name, 2.43, detail)
    mighty = name == 'mighty-gorgon'
    coat, plate, rump = ('162424', '364442', '57242e') if mighty else ('383121', '615935', '615237')
    torso(m, coat, (.483, .316, .286), .535, SCALE)
    # Stagger the armour over the shoulder and tuck its edges toward the haunch.
    for i in range(7):
        x = -.398+i*.121
        shade = plate if i >= 4 else ('574147' if mighty and i == 3 else rump)
        for j in range(-4, 5):
            a = .427*(j+.45*(i%2))
            d = cos(a)*Y + sin(a)*Z
            q = v(x, .561+.069*cos(i*.68+1.93)) + (.307-.049*(i in (0, 6)))*d
            if mighty and detail:
                fauna.shield_plate(m, 0, q, d, -X-.54*Y, .174, .108, shade,
                                   '758577' if i>3 else '834047')
            elif mighty:
                tip = q-.173*X+.087*d-(.043+.109*abs(sin(a)))*Y
                ridge = '758577' if i>3 else '834047'
                m.vane(0, q+.102*X, tip, .116, d, shade, ridge, METAL, .57)
                m.vane(0, q+.078*X+.021*d, tip+.014*d, .021, d, coat, shade, METAL, 1.53)
            elif detail:
                tortoise_plate(m,0,q,d,X,.105,.099,shade,'998557')
            else:
                carapace(m, 0, q, d, X, .105, .099, shade, '998557')
    base = v(-.431, .581)
    tailbone = m.bone('Tail', 0, base)
    tuft = v(-.632, .224)
    winding(m, tailbone, [(base, .044), (v(-.562, .489), .04), (tuft, .026)], rump, coat, 7)
    for i in range(-2, 3):
        m.vane(tailbone, tuft+.043*Y, tuft+v(-.089+i*.028, -.173, .022*i), .043, Z, rump, INK, FUR)
    neck = m.bone('Ram', 0, v(.24, .634))
    m.loft(neck, plate, [(v(.131, .611), .247, .186), (v(.298, .714), .271, .23),
                         (v(.447, .768), .216, .188)], 26 if detail else 12, METAL, X, Y,
           smooth=4 if detail else 1)
    h = m.bone('Skull', neck, v(.466, .741))
    m.loft(h, plate, [(v(.398, .831), .134, .149), (v(.519, .817), .191, .201),
                      (v(.642, .717), .162, .162), (v(.735, .601), .126, .136)],
           25 if detail else 11, METAL, X-Y, Z, smooth=4 if detail else 1)
    m.loft(h, '362c29', [(v(.683,.625), .127,.112), (v(.749,.594), .152,.109),
                         (v(.803,.586), .139,.095), (v(.838,.597), .097,.063, '574439')],
           21 if detail else 11, CLOTH, X, Z, smooth=3 if detail else 1)
    m.loft(h, plate, [(v(.497,.986), .094, .046), (v(.621,.893), .086,.053),
                      (v(.723,.773), .066,.039), (v(.794,.68), .033,.021, '988363')],
           19 if detail else 8, METAL, X-Y, Z, smooth=3 if detail else 1)
    jaw = m.bone('Jaw', h, v(.564, .574))
    m.oval(jaw, coat, v(.672, .529), (.13, .065, .127), 8)
    for s in SIDES:
        z = s*Z
        if detail:
            fauna.bull_face(m, h, jaw, neck, s, coat, plate, mighty)
            bull_limbs(m, s, plate, rump, coat, mighty)
            continue
        m.oval(h, INK, v(.832, .612)+.079*z, (.024, .031, .026), 7)
        m.oval(h, INK, v(.616, .787)+.174*z, (.044, .029, .031), 8)
        m.oval(h, '81af95', v(.636, .797)+.189*z, (.019, .014, .014), 7, LIGHT)
        m.vane(h, v(.698, .785)+.106*z, v(.434, .911)+.219*z, .052, z, coat, plate, METAL)
        m.vane(h, v(.445, .796)+.14*z, v(.331, .715)+.347*z, .078, z, plate, coat)
        horn = v(.492, .896)+.13*z
        winding(m, h, [(horn, .089), (horn+v(-.016, .006)+.104*z, .084),
                      (horn+v(-.021, .021)+.192*z, .069), (horn+v(-.017, .056)+.247*z, .058),
                      (horn+v(.008,.113)+.282*z,.042), (horn+v(.038,.169)+.293*z,.029),
                      (horn+v(.094, .229)+.281*z, .014), (horn+v(.142,.259)+.246*z,.002)],
                '524331', 'b59d73', 11, METAL)
        for i in range(4):
            p = v(.568-.021*i, .785-.066*i)+.148*z
            m.vane(h, p+.076*Y, p+v(-.087,-.112)+.032*z, .079, z,
                   coat, plate, METAL, .49)
        m.tube(h, BRONZE, horn+.077*z, horn+.117*z, .099, .095, 9, TEAM)
        bull_limbs(m, s, plate, rump, coat, mighty)
    for s in (() if detail else SIDES):
        for i in range(7):
            a = v(.39-.043*i, .799+.028*sin(i), s*(.116+.018*i))
            m.vane(neck, a+.03*Y, a+v(-.073, -.207, .11*s), .079, s*Z, plate, coat,
                   METAL if mighty else SCALE, .73)
    # Elevate the broad withers and crown while the four feet remain planted.
    def raise_neck(q):
        return q+Y*.151*np.clip((q[0]-.02)*2.65, 0, 1)*np.clip((q[1]-.46)*4, 0, 1)
    m.xyz = [raise_neck(q) for q in m.xyz]
    if detail:
        fauna.bull_build(m)
    m.joints = [(n, b, raise_neck(q)) for n, b, q in m.joints]
    return m


def bull_limbs(m, s, plate, rump, coat, mighty):
    z = s*Z
    for front in (False, True):
        root = v(.275 if front else -.282, .559)+.168*z
        knee = root+v(.029 if front else -.086, -.306)+.023*z
        ankle = knee+v((.028 if front else .072)+.057*s, -.156)
        leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
        shin = m.bone('Hock', leg, knee, s if front else -s, 'fore' if front else 'rear')
        colour = plate if front else rump
        if m.detail:
            fauna.bull_leg(m, leg, shin, root, knee, ankle, s, colour, coat, mighty)
            continue
        m.loft(leg, colour, [(knee, .071, .074), (.6*knee+.4*root, .106, .107),
                            (root, .161, .148), (root+.116*Y, .108, .107)], 10, SCALE)
        m.loft(shin, colour, [(knee+.053*Y,.079,.077), (knee,.096,.083),
               (.58*knee+.42*ankle, .072,.066), (ankle,.063,.068)], 9, METAL, -Y)
        m.tube(shin, coat, .58*knee+.42*ankle, .44*knee+.56*ankle, .083,.077,8,METAL)
        for i in range(3):
            a = root-(.027+.083*i)*Y
            m.tube(leg, coat, a, a-.026*Y, .149-.016*i, .147-.016*i, 9, METAL)
            if mighty:
                for d in (z, X, X+z):
                    b = a+(.116-.016*i)*unit(d)
                    m.vane(leg, b+.085*Y, b-.139*Y, .104, d, colour, plate, METAL, .57)
        for j in SIDES:
            p = ankle+.036*j*Z
            m.loft(shin, '241e19', [(p+v(.051, -.097), .112, .046), (p+v(.04, -.043), .098, .043),
                               (p, .068, .034, '544737')], 8)


def kappa(name, detail=False):
    m = Skin(name, 1.15, detail)
    elder = name == 'kappa-shaman'
    paint, shell = ('464938', '2b3021') if elder else ('695039', '443b31')
    spine = m.bone('Spine', 0, v(0, .385))
    m.loft(spine, paint, [(v(.041,.183),.171,.177), (v(.007,.34),.263,.267),
                          (v(.011,.511),.279,.289), (v(.047,.732),.216,.256),
                          (v(.074,.813),.167,.193)], 25 if detail else 12, SCALE, smooth=4 if detail else 1)
    m.loft(spine, 'a6926c', [(v(.099,.205), .119,.133), (v(.144,.404),.183,.214),
                        (v(.177,.605),.182,.23), (v(.218,.76),.151,.179)], 19 if detail else 10, SCALE,
           smooth=4 if detail else 1)
    base = v(-.167, .674)
    k = 1.13 if elder else .93
    m.loft(spine, shell, [(base+k*v(x, y), ry*k, rz*k, col)
            for x, y, ry, rz, col in ((-.313, 0, .109, .11, MOSS), (-.215, .021, .329, .26, shell),
                    (-.048, 0, .419, .339, shell), (0, 0, .422, .356, '716343'), (.07, 0, .354, .306, shell))],
           25 if detail else 12, SCALE, X, Y, smooth=4 if detail else 1)
    if detail:
        fauna.shell(m, spine, base, k, elder, paint, shell)
    for i in range(0 if detail else 10):
        a = i*tau/10
        d = cos(a)*Y+sin(a)*Z
        q = base+k*v(-.218, .272*cos(a), .239*sin(a))
        carapace(m, spine, q, -X+.74*d, d, .189*k, .131*k, shell, '766545', SCALE)
        if elder:
            m.vane(spine, q+.046*d, q+.143*d-(.251+.058*cos(i*4)-.16*max(0, -d[1]))*Y,
                   .05, -X+Z, MOSS, '555024', FUR)
    if not detail:
        carapace(m, spine, base-.29*k*X, -X, Y, .205, .168, shell, '867c54', SCALE)
    neck = m.bone('Gaze' if elder else 'Neck', spine, v(.139, .699))
    h = m.bone('Skull', neck, v(.225, .835))
    m.tube(neck, '847555', v(.126, .572), v(.229, .882), .189, .154, 9, SCALE)
    m.loft(h, paint, [(v(.064,.882),.099,.159), (v(.171,.896),.157,.25),
                      (v(.313,.902),.168,.257), (v(.438,.898),.105,.171),
                      (v(.51,.89),.055,.083)], 25 if detail else 10, SCALE, X, Y, smooth=3 if detail else 1)
    if detail:
        courses(m,25,13,11,18,paint,'8e8256',soft=not elder,arc=(-1.59,3.18))
    jaw = m.bone('Jaw', h, v(.246, .838))
    if detail:
        fauna.frog(m, h, jaw, paint, elder)
        if elder:
            m.bone('Grip', h, v(.552, .787), label='muzzle')
    else:
        m.oval(jaw, '9d865a', v(.326, .771), (.199, .086, .213), 9, SCALE)
        m.oval(h, SHADOW, v(.357, .823), (.165, .042 if elder else .016, .197), 9)
    if elder and not detail:
        m.loft(h, REED, [(v(.384, .898), .091, .164), (v(.516, .874), .064, .093),
                         (v(.56, .813), .013, .026, BOOT)], 8, CLOTH, X-Y, Z)
        m.bone('Grip', h, v(.552, .787), label='muzzle')
        m.oval(jaw, SEA, v(.45, .806), (.076, .023, .079), 7, LIGHT)
    elif not detail:
        m.oval(h, paint, v(.361, .867), (.156, .064, .221), 9, SCALE)
    for s in SIDES:
        z = s*Z
        if not detail:
            eye = v(.354, 1.016)+.171*z
            m.oval(h, paint, eye-.032*X, (.088, .103, .077), 8, SCALE)
            m.oval(h, 'be8b36', eye+.032*X+.008*z, (.051, .062, .046), 9, METAL)
            m.oval(h, INK, eye+.071*X+.026*z, (.015, .034, .012 if not elder else .027), 6)
            m.vane(h, eye+.076*X+.013*Y, eye-.141*X+.067*Y+.053*z, .034, z, REED, paint, SCALE, .48)
            m.oval(h, INK, v(.476, .922)+.087*z, (.016, .013, .012), 5)
            for j in range(4):
                q = eye+v(-.065*j, -.109+.023*sin(j))+.046*z
                m.oval(h, SEA if elder else shell, q, (.034, .027, .036), 5, LIGHT if elder else CLOTH)
        hip = v(-.067, .383)+.137*z
        knee = v(.142, .342)+.263*z
        heel = v(-.196, .103)+.276*z
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        m.loft(leg, paint, [(hip-.059*X,.101,.126), (hip,.143,.128),
                           (.48*hip+.52*knee+.031*Y,.177,.169), (knee,.148,.123),
                           (knee+.087*X,.083,.073)], 18 if detail else 9, SCALE, X, Y, smooth=3 if detail else 1)
        if detail:
            courses(m,18,13,8 if elder else 11,11,paint,'847654',soft=not elder,
                    arc=(s*tau/4-1.82,3.64))
        m.loft(shin, paint, [(knee,.109,.098), (.63*knee+.37*heel-.031*Y,.132,.125),
                            (heel,.071,.066)], 18 if detail else 8, SCALE, heel-knee, Z, smooth=4 if detail else 1)
        if detail:
            courses(m,18,9,8 if elder else 11,10,paint,'917453',soft=not elder,
                    arc=(s*tau/4-3.23,3.32))
        m.tube(shin, paint, heel, heel+v(.131, -.051), .069, .058)
        if detail and not elder:
            # The raised, irregular warts follow the compression of the folded hind limbs.
            for i in range(7):
                t = .09+.125*i
                p = (1-t)*hip+t*knee+.028*Y
                for j in range(7):
                    a = .44*(j-3)+.135*(i%2)
                    d = cos(a)*z+sin(a)*Y
                    r = .012+.011*abs(sin(i*3.4+j*4.1))
                    q = p+(.132+.03*sin(3.14*t))*d
                    sculpt.scute(m, leg, q, d, X, 1.24*r, r, paint, '90754e', n=8)
        clawed(m, shin, heel+v(.131, -.051), paint, 1.29, not elder)
        root = v(.076, .619)+.211*z
        elbow = v(.027, .385)+.376*z
        foot = v(.329, .062)+.351*z
        limb = m.bone('Foreleg', spine, root, s)
        hand = m.bone('Hock', limb, elbow, s)
        m.loft(limb, paint, [(root,.11,.105), (.4*root+.6*elbow,.139,.116),
                             (elbow,.105,.094), (elbow-.054*Y,.068,.071)], 18 if detail else 8,
               SCALE, elbow-root, Z, smooth=3 if detail else 1)
        if detail:
            courses(m,18,10,8 if elder else 10,12,paint,'957654',soft=not elder)
        m.loft(hand, paint, [(elbow,.094,.084), (.64*elbow+.36*foot,.136 if elder else .103,.123),
                             (foot,.075,.061)], 18 if detail else 8, SCALE, foot-elbow, Z, smooth=4 if detail else 1)
        if detail:
            if not elder:
                courses(m,18,9,12,12,paint,'96815a',soft=True)
            fauna.forearm(m, hand, elbow, foot, s, elder, paint)
        elif not elder:
            for j in range(3):
                q = elbow+(.26+j*.175)*(foot-elbow)+.091*z
                m.oval(hand, shell, q, (.037,.042,.042), 5, SCALE)
        for i in range(0 if detail else 5):
            q = elbow+(.21+i*.126)*(foot-elbow)+.063*z
            m.vane(hand, q-.049*X+.067*Y, q+v(.069, -.066, .034*s), .052, z, paint, shell, SCALE, .45)
        m.vane(hand, elbow+.061*z, elbow+.47*(foot-elbow)+.101*z, .036, z, SEA, paint, TEAM)
        clawed(m, hand, foot, paint, 1.19, not elder)
    # The turtle leans forward on the planted forelegs. Tilt its shell along the back.
    def squat(q):
        x, y, z = q
        return v(x*1.12-.14*y+.39*y*x, y*(.784 if elder else .697)+.142*x*y, z*1.11)
    # Lift the blunt nose above the belly and compress the shell's rear.
    if detail:
        fauna.terrapin(m, spine, neck, h, jaw, paint, elder)
        fauna.turtle_fit(m, elder)
    else:
        m.xyz = [squat(q)+Y*.29*np.clip(q[0]+.12,0,.61)*np.clip((q[1]-.29)*2.,0,1)
                 for q in m.xyz]
    m.joints = [(n, b, squat(q) if b is not None else q) for n, b, q in m.joints]
    return m


def javelin(m, joint, base, end, barbed):
    if m.detail:
        return tribe.spear(m, joint, base, end, barbed)
    axis = unit(end-base)
    m.tube(joint, '664228', base, end, .013, .011, 5)
    m.tube(joint, BELT, end-.092*axis, end, .02, .017, 5)
    m.vane(joint, end-.031*axis, end+.169*axis, .029, Z, '796f56', 'd4c591', METAL)
    if barbed:
        for i in SIDES:
            m.spike(joint, IVORY, end+.061*axis, end-.036*axis+.059*i*np.cross(Z, axis), .019)
    return end+.169*axis


def shell_shield(m, arm, fist):
    p = fist+v(.072, .023, .068)
    axis = unit(X+Z)
    if m.detail:
        return tribe.shell(m, arm, p, axis, .226, True)
    m.loft(arm, '998e68', [(p-.076*axis, .136, .111), (p, .254, .221, '857444'),
                         (p+.029*axis, .259, .229, 'dad2ae'), (p+.106*axis, .167, .128),
                         (p+.126*axis, .064, .048, REED)], 16, CLOTH, axis, Y, .14)
    # A spiral ridge follows the convex surface of the ammonite shield.
    coil = []
    for i in range(27):
        r = .009+.0076*i
        a = i*.42
        q = p+axis*(.131-.077*(r/.201)**2)+r*(1.16*cos(a)*Y+sin(a)*unit(X-Z))
        coil.append((q, .01+.00079*i))
    winding(m, arm, coil, 'b3966e', '695744', 4, CLOTH)


def staff(m, arm, hand, doctor):
    joint = m.bone('Relic', arm, hand)
    fork = hand+v(.115, .439 if doctor else .321)
    head = fork+v(.044, .111)
    if m.detail:
        tribe.relic(m, joint, hand, fork, head, doctor)
        m.bone('Grip', joint, head+.097*X, label='muzzle')
        return
    m.loft(joint, '714325', [(v(.166, .044, hand[2]), .014, .016), (hand-.21*Y, .027, .022),
                       (hand, .019, .023), (fork-.066*Y, .027, .026), (fork, .036, .037)], 7)
    for side in SIDES:
        bend = head+v(.104*side, -.029)
        m.tube(joint, BELT, fork, bend, .037, .025)
        m.spike(joint, WOOD, bend, bend+v(-.049*side, .169), .033)
        pendant = bend-.158*Y
        m.tube(joint, BOOT, bend, pendant, .009, n=4)
        m.oval(joint, RUST if doctor else LINEN, pendant, (.037, .061, .031), 6)
        m.spike(joint, IVORY, pendant, pendant-.094*Y, .024)
    m.oval(joint, 'b9a97e', head, (.104, .124, .071), 9)
    coil = []
    for j in range(16):
        a = j*.561
        q = head+v((.096-.005*j)*cos(a), (.096-.005*j)*sin(a), .043+.002*j)
        coil.append((q, .015-.0004*j))
    winding(m, joint, coil, '694528', REED, 4, CLOTH)
    m.bone('Grip', joint, head+.097*X, label='muzzle')


def cowl(m, spine, doctor):
    h = m.bone('Skull', spine, v(.083, .916))
    if m.detail:
        return tribe.hood(m, h, spine, doctor)
    m.loft(h, '48472b', [(v(.016, .817), .183, .218), (v(.101, .977), .181, .175),
                          (v(.077, 1.106), .164, .153), (v(-.028, 1.193), .054, .061)], 12, folds=.15)
    if doctor:
        m.loft(h, 'b59368', [(v(.27, .802), .022, .027), (v(.254, .911), .049, .103, BLOOD),
                          (v(.267, 1.061), .062, .142), (v(.233, 1.213), .051, .114, BLOOD)], 8, CLOTH)
        m.vane(h, v(.296, 1.201), v(.334, .862), .041, X, LINEN, BLOOD, CLOTH, .59)
        for i in range(-3, 4):
            q = v(.229, 1.184, .039*i)
            m.spike(h, IVORY, q, q+v(-.036, .168-.014*abs(i), .02*i), .028)
    else:
        m.loft(h, INK, [(v(-.027, 1.049), .121, .128, '43432a'), (v(.162, 1.005), .164, .152, '624d29'),
                         (v(.281, .984), .146, .131, MOSS), (v(.307, .971), .128, .116, REED),
                         (v(.311, .969), .114, .105)], 12, CLOTH, X, Y, .09)
    for s in SIDES:
        z = s*Z
        if doctor:
            m.oval(h, INK, v(.319, 1.035)+.069*z, (.019, .025, .043), 6, CLOTH)
            m.vane(h, v(.34, 1.025)+.044*z, v(.339, 1.044)+.094*z, .008, X, SEA, IVORY, LIGHT)
            for i in range(6):
                a = v(.21, 1.14-.045*i)+.105*z
                quill(m, h, a, a+v(-.346-.03*sin(i), .232-i*.079)+.23*z, .049, X, BLOOD, INK, .74)
        else:
            for i in range(5):
                q = v(.211-.061*i, 1.108-.041*i)+.092*z
                winding(m, h, [(q,.014), (q+.061*z-.104*Y,.018),
                        (q+.084*z-(.187+.037*cos(i))*Y,.005)], MOSS, REED, 4, FUR)
        for j in range(6):
            a = v(.09-.043*j, .938)+.119*z
            quill(m, spine, a, a+v(-.157, -.296+.058*sin(j))+.143*z, .064, z, DARK, 'b8ad96')
        for i in range(3):
            q = v(.207-.017*i, .726+.045*i)+(.026+.046*i)*z
            if doctor:
                m.oval(spine, IVORY, q, (.038, .054, .043), 6)
                m.oval(spine, BOOT, q+.036*X, (.013, .02, .021), 4)
            m.spike(spine, LINEN, q, q+v(.01, -.113), .027, CLOTH)


def lizardfolk(name, detail=False):
    caster = name in ('shaman', 'witch-doctor')
    doctor = name == 'witch-doctor'
    warrior = name == 'lizard-warrior'
    m = Skin(name, 1.69 if warrior or doctor else 1.51, detail)
    paint = '665136' if caster else ('414935' if warrior else '455337')
    spine = m.bone('Spine', 0, v(0, .447))
    m.loft(spine, paint, [(v(-.071, .342), .106, .129, paint, 0), (v(-.033, .529), .113, .114),
                          (v(.009, .708), .146, .187), (v(.038, .816), .152, .214 if warrior else .19),
                          (v(.061, .918), .107, .117)], 25 if detail else 10, SCALE)
    if detail and not (caster or warrior):
        courses(m,25,5,8,24,paint,'7a724c',reverse=True,extent=(.24,.98))
    tail(m, paint, REED, v(-.088, .427))
    m.loft(spine, '5a492f', [(v(-.058, .324), .165, .19), (v(-.038, .48), .146, .151),
                         (v(-.034, .521), .127, .141 )], 10, folds=.13)
    m.tube(spine, BOOT, v(-.039, .479), v(-.03, .529), .158, .145, 10)
    m.vane(spine, v(-.169, .461), v(-.26, .209), .063, -X, JADE, REED, TEAM)
    if caster:
        cowl(m, spine, doctor)
        mantle = m.bone('Mantle', spine, v(0, .829))
        m.loft(mantle, '542b27' if doctor else '5a492e', [(v(-.148, .174), .168, .254, MOSS),
                  (v(-.126, .342), .17, .237), (v(-.081, .559), .157, .182),
                  (v(-.022, .812), .192, .243), (v(.041, .908), .132, .156)], 30 if detail else 14,
               folds=.21, smooth=3 if detail else 1)
    else:
        reptile(m, spine, v(.086, 1.003), .697, paint, '857453', LINEN, '817347')
        m.tube(spine, paint, v(.033, .817), v(.093, .992), .105, .068, 8, SCALE)
        for s in SIDES:
            for i in range(3):
                q = v(.143-.016*i, .793-.067*i, .056*s)
                m.vane(spine, q+.059*Y, q-.077*Y, .071, X, paint, '978057', SCALE, .24)
            m.tube(spine, BELT, v(.077, .468, -.094*s), v(.096, .841, .167*s), .024, .029, 6)
        m.tube(spine, BELT, v(-.157, .457, -.151), v(-.183, .857, .121), .053, .071, 7)
        for j in range(2):
            a = v(-.149-.041*j, .166, -.319+.026*j)
            javelin(m, spine, a, v(-.173-.063*j, 1.169, .291+.087*j), warrior)
        if warrior and not detail:
            for i in range(3):
                for j in range(-2, 3):
                    a = v(.173-.016*abs(j)-.016*i, .819-.074*i, .064*j)
                    m.vane(spine, a+.051*Y, a-.103*Y, .049, X, JADE, '798371', METAL, .34)
    # The unshielded spearman's hands share one shaft. Blend his elbows back into the shoulders.
    if detail:
        tribe.attire(m, spine, mantle if caster else None, doctor, warrior)
        if not caster:
            tribe.hunter(m, spine, paint, warrior)
    throw = None if caster else m.bone('Throw', spine, v(.051, .734, -.134), -1)
    for s in SIDES:
        z = s*Z
        hip = v(-.064, .407)+.108*z
        knee = v(.119+.052*s, .261)+.141*z
        foot = v(-.041+.099*s, .045)+.174*z
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        m.loft(thigh, paint, [(foot,.051,.041,paint,shin),
                (.68*foot+.32*knee-.049*X,.048,.045,paint,shin),
                (.34*foot+.66*knee-.029*X,.072,.062,paint,shin),
                (knee,.071,.074,paint,blend(thigh,shin,.43)),
                (.6*knee+.4*hip+.031*X,.104,.092), (hip,.109,.094)], 18 if detail else 7, SCALE)
        if detail:
            courses(m,18,6,14 if not (warrior or caster) else 11,12,paint,'867045',
                    reverse=True,extent=(.07,.92))
        clawed(m, shin, foot, paint, .79)
        if detail and not (warrior or caster):
            # The hunter wears no leg armour. Follow his long outer tendons with
            # small granular scales, fading to lighter keratin at the ankles.
            for bone, a, b, radius in ((thigh, hip, knee, .084), (shin, knee, foot, .052)):
                for i in range(7):
                    t = .08+.129*i
                    p = (1-t)*a+t*b
                    p += (.028 if bone == thigh else -.042)*sin(3.14*t)*X
                    w = unit(np.cross(b-a, z))
                    for j in range(6):
                        angle = .48*(j-2.5+.45*(i%2))
                        d = cos(angle)*z+sin(angle)*w
                        q = p+radius*(.89+.19*sin(3.14*t))*d
                        sculpt.scute(m, bone, q, d, b-a, .023, .017, paint,
                                     '786a45' if j==0 else '526340', n=8)
        shoulder = v(.025, .796)+.161*z
        elbow = shoulder+v(-.029, -.215)+.118*z
        if not (warrior or doctor):
            for j in range(7):
                q = v(.036-j*.026, .823 if caster else .485, .132*s)
                quill(m, spine, q, q+v(-.094, -.511 if caster else -.269, .086*s), .051, z, BOOT, MOSS)
        for j in range(3 if warrior or doctor else 6):
            a = v(.069-.049*j, .819 if caster else .49, .153*s)
            q = a+v(-.058, -.453+.059*sin(j*6) if caster else -.191+.052*cos(j), .073*s)
            m.vane(spine, a, q, .036, z, '70342c' if doctor else '655638', MOSS, FUR, .47)
        if caster:
            arm = m.bone('Prayer' if s < 0 else 'Cast', spine, shoulder, s)
            fist = v(.321, .725 if s < 0 else .843)+.275*z
        elif warrior and s > 0:
            arm = m.bone('Shield', spine, shoulder, s)
            fist = v(.204, .649)+.331*z
        else:
            arm = throw
            fist = v(.158, .611, -.232) if s < 0 else v(.381, .806, -.112)
        m.loft(spine, paint, [(shoulder+.047*Y,.068,.071), (shoulder,.093,.091),
                      (.44*shoulder+.56*elbow,.079,.077,paint,blend(spine,arm,.54)),
                      (elbow,.057,.055,paint,arm)], 17 if detail else 7, SCALE, elbow-shoulder, X)
        if detail:
            courses(m,17,4,7 if warrior else 9,13,paint,'82704d')
        m.loft(arm, paint, [(elbow-.02*X,.059,.054), (.66*elbow+.34*fist,.074,.061),
                             (fist,.036,.039)], 16 if detail else 6, SCALE, fist-elbow, Y,
               smooth=3 if detail else 1)
        if detail:
            courses(m,16,7,9,13,paint,'7c6a48',extent=(.04,.91))
        if not (warrior or doctor):
            for i in range(4):
                q = hip+v(.054-.051*i,.079,.057*s)
                m.vane(thigh, q, q+v(.032-.043*i,-.192+.023*cos(i),.046*s),
                       .043, z, BELT, REED, CLOTH, .55)
        if detail:
            # Round the elbow into the upper arm. Its rotating side follows the
            # existing arm channel, leaving both spear grips on the same axis.
            m.loft(arm,paint,[(elbow-.054*Y,.021,.027),(elbow-.031*Y,.053,.05),
                              (elbow,.063,.059),(elbow+.041*Y,.055,.051),
                              (elbow+.065*Y,.03,.031)],18,SCALE,smooth=3)
            for i in range(6):
                q=elbow+(.044+.114*i)*(fist-elbow)
                for j in range(4):
                    a=(j-1.5)*.51+.21*(i%2)
                    n=cos(a)*z+sin(a)*unit(np.cross(z,fist-elbow))
                    sculpt.scute(m,arm,q+(.052+.009*sin(1.05*i))*n,n,fist-elbow,
                                 .027,.019,paint,'725535' if caster else '51683f',n=10)
            tribe.wrist(m, arm, fist, elbow, paint, s, caster, warrior, doctor)
        else:
            m.tube(arm, BELT, .41*elbow+.59*fist, .143*elbow+.857*fist, .064, .054)
            m.oval(arm, paint, fist, (.055, .061, .051), 6, SCALE)
            for j in range(3):
                a = fist+v(.025, .027*j-.026, .025*s)
                m.tube(arm, paint, a, a+v(.031, -.007, -.039*s), .016, .01, 4, SCALE)
        if caster:
            if s < 0:
                staff(m, arm, fist, doctor)
            elif detail:
                continue
            elif doctor:
                m.tube(arm, IVORY, fist+.024*Y, fist+.113*Y, .06, .128, 9)
                m.tube(arm, BLOOD, fist+.111*Y, fist+.119*Y, .108, .111, 9)
            else:
                for j in range(-1, 2):
                    a = fist+.039*j*Z
                    m.spike(arm, LINEN, a, a+v(.031, .128, .02*j), .023)
        elif s < 0:
            d = unit(v(.315, 1, 0) if warrior else v(.223, .195, .12))
            end = javelin(m, arm, fist-.603*d, fist+.797*d, warrior)
            m.bone('Grip', arm, end, label='muzzle')
        elif warrior:
            shell_shield(m, arm, fist)
    if detail:
        tribe.build(m, caster, doctor, warrior)
    return m


def model(name, detail=False):
    for build, pair in ((lizardfolk, ('lizardman', 'lizard-warrior', 'shaman', 'witch-doctor')),
                        (kappa, ('kappa', 'kappa-shaman')), (insect, ('mantis', 'serpent-fly')),
                        (gorgon, ('gorgon', 'mighty-gorgon')), (haspid, ('haspid', 'royal-haspid')),
                        (basilisk, ('basilisk', 'greater-basilisk')), (owlbear, ('owlbear', 'elder-owlbear')),
                        (wyvern, ('wyvern', 'wyvern-monarch')), (hydra, ('hydra', 'chaos-hydra'))):
        if name in pair:
            actor = build(name, detail)
            if detail and build in (hydra, wyvern, basilisk, haspid):
                actor.xyz = sculpt.reptile_build(actor)
            return actor
    raise ValueError(name)
