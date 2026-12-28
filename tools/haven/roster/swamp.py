"""Reed marshes and the two hooded serpents of Dragon Utopia."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  SHADOW, SIDES, TEAM, WOOD, X, Y, Z, Skin, blend, unit, v)

MOSS, JADE, SEA, REED = '696137', '455952', '5eaf97', 'ab965d'
BLOOD, INK, RUST = '672632', '19171a', '9c5129'
SCALE, VEIN, FEATHER = 16, 9, 11


def quill(m, bone, a, b, width, normal, base, tip, bend=.32):
    """Orient the feather's rachis along its shaft, independent of joint rotation."""
    start = len(m.xyz)
    m.vane(bone, a, b, width, normal, base, tip, FEATHER, bend)
    m.finish[start:] = [(FEATHER, .5, 0)] + [
        (FEATHER, u, t) for t in (.32, .76) for u in (0, .5, 1, .5)] + [(FEATHER, .5, 1)]


def carapace(m, bone, p, normal, along, length, width, paint, edge, finish=METAL):
    """Rounded, overlapping scute. The arched upper rim casts a line across the next plate."""
    n = unit(normal)
    a = unit(along-n*np.dot(along, n))
    m.loft(bone, paint, [(p-.028*n, length*.92, width*.91),
                         (p, length, width, edge), (p+.029*n, length*.74, width*.64)],
           7, finish, n, a)


def winding(m, joint, path, paint, belly, n=10, finish=SCALE):
    """Round coils. Transport the lateral axis so tight bends keep their belly stripe."""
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
    m.oval(joint, paint, p+.03*X, (.101*span, .055, .074*span), 7, SCALE)
    for i in (-1, 0, 1):
        toe = p+span*v(.14-.027*abs(i), -.015, .068*i)
        m.tube(joint, paint, p+.02*X, toe, .034*span, .025*span, 5)
        if web:
            m.oval(joint, paint, toe, (.038, .031, .031), 5)
        else:
            m.spike(joint, LINEN, toe, toe+v(.054, -.027, .019*i), .024)


def legs(m, paint, ranks, height=.42, width=.145, bulk=.111):
    for s in SIDES:
        for i, x in enumerate(ranks):
            front = i == 0 and len(ranks) > 1
            hip = v(x, height, s*width)
            knee = hip+v(.08 if front else -.091, .201-height, .067*s)
            foot = knee+v(.058*s-.033 if front else .044-.043*s, -.156, .04*s)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, hip, s, str(i))
            shin = m.bone('Hock', leg, knee, s if front else -s, str(i))
            m.loft(leg, paint, [(knee, bulk*.53, bulk*.52), ((hip+knee)/2, bulk, bulk*.82),
                               (hip, bulk*1.22, bulk), (hip+.086*Y, bulk*.57, bulk*.61)], 9, SCALE)
            m.oval(shin, paint, knee, (.07, .083, .071), 7, SCALE)
            m.tube(shin, paint, knee, foot, .071, .044, 7, SCALE)
            clawed(m, shin, foot, paint, .9)


def torso(m, paint, size, y=.48, finish=CLOTH):
    length, height, width = size
    m.loft(0, paint, [(v(x*length, y+rise), ry*height, rz*width)
                      for x, rise, ry, rz in ((-1, .02, .44, .44), (-.77, .01, .84, .89),
                              (-.38, 0, .92, .99), (.05, 0, .94, .94), (.47, .031, 1.12, 1.04),
                              (.77, .043, 1, .92), (1, .039, .58, .69))], 14, finish, X, Y)


def tail(m, paint, belly, base, whip=False):
    joint = m.bone('Tail', 0, base)
    path = [(base, .127)]
    if whip:
        # Keep the whip unbroken at the narrow tip. Spiral the diminishing radius
        # through a near-vertical loop above the rear hock.
        count = 13 if m.name == 'chaos-hydra' else 18 if m.name == 'greater-basilisk' else 24
        for i in range(1, count+1):
            t = i/count
            a = 1.16*tau*t+.21
            r = .326-.203*t
            end = base+v(-.334+r*cos(a), .058-r*sin(a), .071-.403*t)
            path.append((end, .011+.088*(1-t)**2))
        m.vane(joint, end+.007*Y, end+v(-.022, -.097), .024, Z, paint, belly)
        if m.name == 'wyvern-monarch':
            m.spike(joint, 'aabd63', end+v(-.016, -.071), end+v(-.01, -.131), .008, LIGHT)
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
        m.vane(h, at(.17, .044, .083*side), at(-.123, .133, .137*side), .042*k,
               Y+side*Z, paint, throat if hunter else paint, SCALE, .65)
        m.oval(h, SHADOW, at(.249, .033, .059*side), (.016*k, .009*k, .013*k), 5)
        if not hunter:
            for i in range(4):
                q = at(.244-i*.035, -.017, side*(.069+.011*i))
                m.spike(h, LINEN, q, q+k*v(-.017, -.103 if i == 0 else -.046+i*.004), .015*k, CLOTH)
            m.spike(jaw, LINEN, at(.174, -.031-drop*.71, .086*side), at(.16, .003-drop*.71, .09*side), .012*k)
        if crest:
            for i in range(4):
                q = at(.023, .087-.038*i, .093*side)
                tip = q+k*v(-.288+.015*i, .126-.054*i, .078*side)
                m.vane(h, q, tip, .047*k, side*Z, paint, crest, TEAM if i == 2 else SCALE, .3)
                if hydra and i and i < 3:
                    # Small swept fins bridge the spines without filling in the scallops.
                    m.vane(h, q+.051*k*Y, tip+.064*k*Y+.046*k*X, .07*k, side*Z,
                           paint, crest, VEIN, .18)
        if not hydra:
            for i in range(4):
                q = at(.114-.04*i, .008, .119*side)
                m.vane(h, q, q+k*v(-.115, -.047, .031*side), .024*k, side*Z, paint, throat, SCALE, .45)
    if not (hunter or hydra):
        t = at(.383, -.101)
        m.tube(jaw, BLOOD, at(.152, -.065), t, .01*k, .006*k, 5)
        for side in SIDES:
            m.spike(jaw, RUST, t, at(.47, -.177, .049*side), .008*k)
    return h


def hood(m, neck, p, k, paint, lining):
    spread = {s: m.bone('Plume', neck, p+k*v(-.102, -.365, .07*s), s) for s in SIDES}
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
                a = p+k*v(-.068, height-.128, .076*s)
                m.vane(flap, a, row[-1]+v(.013, .041, .018*s), .079*k, X, paint, lining, SCALE, .59)
                m.tube(flap, lining, row[-2], row[-1], .021*k, .013*k, 5)
            if i in (0, len(rings)-1):
                for j in range(7):
                    a, b = starts[-1]+j, starts[1]+j
                    for tri in ((a, b, b+1), (b+1, a+1, a)):
                        m.tris.append(tri if (i==0)==(s>0) else tri[::-1])
            if i:
                m.tube(flap, paint, previous, row[-1], .038*k, .038*k, 6, SCALE)
            previous = row[-1]
        m.vane(flap, p+k*v(-.24, -.31, .172*s), p+k*v(-.285, .089, .273*s),
               .041*k, -X, paint, lining, TEAM)


def cobra_hood(m, neck, p, paint, bronze, royal):
    # The folded edge rolls forward at the crest and falls behind the jaw.
    k = 1.11 if royal else 1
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
        (.307, -.006, .045, .088), (.328, -.014, .022, .064))], 12, SCALE, X, Y)
    m.loft(jaw, bronze, [(p+v(x, y), ry, rz) for x, y, ry, rz in (
        (-.063, -.039, .071, .12), (.028, -.055, .066, .149),
        (.107, -.112, .042, .124), (.155, -.188, .034, .105),
        (.227, -.25, .026, .085), (.28, -.245, .013, .051))], 9, SCALE, X, Y)
    m.loft(jaw, '722632', [(p+v(x, y), ry, rz) for x, y, ry, rz in (
        (.014, -.023, .06, .126), (.084, -.04, .063, .121),
        (.132, -.108, .05, .103), (.176, -.178, .027, .093),
        (.262, -.227, .012, .059))], 8, CLOTH, X, Y)
    for s in SIDES:
        def at(x, y, z):
            return p+v(x, y, s*z)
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


def haspid(name):
    m = Skin(name, 2.45)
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
            (center-.093*n+.142*Z+.038*t, .039, .01, bronze)], 6, SCALE, Z, t)
    cobra_hood(m, neck, p, 'c18b49' if royal else paint, bronze, royal)
    cobra_head(m, neck, p, 'c69250' if royal else paint, bronze, royal)
    return m


def basilisk(name):
    m = Skin(name, 2.12)
    greater = name == 'greater-basilisk'
    paint, belly = ('39605b', '7bab89') if greater else ('545c4b', '999776')
    torso(m, paint, (.468, .226, .211), .356, SCALE)
    legs(m, paint, (.28, -.006, -.295), .353, .16, .099)
    tail(m, paint, belly, v(-.387, .364), greater)
    p = v(.469, .913 if greater else .704)
    neck = m.bone('Neck', 0, v(.269, .417))
    winding(m, neck, [(v(.213, .352), .167, 0), (v(.351, .54), .153),
                      (v(.364, .701), .135), (p, .133)], paint, belly)
    reptile(m, neck, p, 1.12, paint, belly, 'd7ff32' if greater else '74ff99', None if greater else belly)
    if greater:
        hood(m, neck, p, .872, paint, belly)
    for i in range(11):
        a = v(.363-.079*i, .57-.009*i)
        m.vane(0, a-.043*Y, a+v(-.103, (.17 if not greater else .093)-.007*i), .041,
               Z, paint, '978759', SCALE, .16)
        for s in SIDES:
            q = a+v(0, -.063, s*.132)
            m.vane(0, q+.058*X, q+v(-.097, .049, .043*s), .071, Y+s*Z, paint, paint, SCALE, .48)
            if greater and i in (0, 3, 6, 9):
                carapace(m, 0, q, Y+s*Z, X, .069, .061, BRONZE, REED)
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
            m.vane(bone, hip+.081*z+.108*Y, knee+.044*z, .078, z, paint, paint, SCALE, .56)
            if greater:
                t = unit(knee-hip)
                m.tube(bone, BELT, knee-.069*t, knee-.002*t, .094, .084, 10)
                for k in (.069, .002):
                    m.tube(bone, REED, knee-k*t, knee+(.013-k)*t, .099-k*.04, .099-k*.04, 8, METAL)
    if greater:
        carapace(m, 0, v(.452, .364), X, Y, .081, .081, BRONZE, REED)
    return m


def hydra(name):
    m = Skin(name, 3.25)
    chaos = name == 'chaos-hydra'
    paint, belly = ('363b34', '832d3d') if chaos else ('344c3a', '77a99a')
    torso(m, paint, (.398, .198, .261), .357, SCALE)
    legs(m, paint, (.216, -.269), .345, .182)
    tail(m, paint, belly, v(-.318, .365), True)
    for i in range(-2, 3, 1 if chaos else 2):
        s = int(np.sign(i))
        spread = abs(i)
        root = v(.074-.055*spread, .402, i*.076)
        p = v(.381-.057*spread, 1.324-.161*spread, i*(.262 if chaos else .187))
        neck = m.bone('Neck', 0, root, s, str(spread))
        bend = p+v(-.142, -.219, -.041*i)
        winding(m, neck, [(root, .112, 0), (root+v(.013, .174, .072*i), .103, blend(0, neck, .68)),
                          (bend, .087), (p+v(-.109, -.054), .083), (p, .076)], paint, belly, 8)
        k = (.84 if chaos else .971)-.048*spread
        h = reptile(m, neck, p, k, paint, belly, 'dfbe58', belly, s, str(spread))
        if chaos:
            m.spike(h, 'a4d652', p+k*v(.222, -.093, .074), p+k*v(.236, -.219, .074), .014, LIGHT)
        for j in range(3):
            a = bend+v(-.053, j*.052)
            m.spike(neck, belly, a, a+v(-.124, .064), .037)
    for i in range(6):
        for s in SIDES:
            p = v(.028-.075*i, .528-.007*i, s*.116)
            m.vane(0, p+.03*X, p+v(-.154, .083, .041*s), .084, Y, paint, LINEN if chaos else belly)
    return m


def wyvern(name):
    m = Skin(name, 2.64)
    king = name == 'wyvern-monarch'
    paint, lining = ('33524d', '736059') if king else ('6b7039', 'a7875a')
    torso(m, paint, (.338, .149, .15), .479, SCALE)
    legs(m, paint, (-.193,), .426, .105)
    tail(m, paint, lining, v(-.263, .486), True)
    p = v(.519, .902)
    neck = m.bone('Neck', 0, v(.226, .534))
    winding(m, neck, [(v(.166, .481), .135, 0), (v(.324, .53), .092),
                      (v(.356, .653), .073), (v(.271, .871), .068), (v(.308, .99), .079), (v(.39, .997), .081),
                      (p, .081)], paint, lining)
    h = reptile(m, neck, p, .863, paint, lining, 'f8bf37', lining)
    if king:
        for i in range(-2, 3):
            a = p+v(.025, .078, i*.052)
            m.vane(h, a, a+v(-.195, .216-.026*abs(i), .047*i), .032, Z, paint, REED, METAL, .34)
    for i in range(5):
        a = v(.249+.025*cos(i), .82-.051*i)
        m.spike(neck, lining, a, a+v(-.121, .061), .023)
    for s in SIDES:
        root = v(.165, .512, .107*s)
        elbow = v(-.041, .399, .283*s)
        wrist = v(.316, .057, .383*s)
        wing = m.bone('Shoulder', 0, root, s)
        fan = m.bone('Wrist', wing, wrist, s)
        m.tube(wing, paint, root, elbow, .096, .055, 9)
        m.oval(wing, paint, elbow, (.071, .108, .074))
        m.tube(wing, paint, elbow, wrist, .065, .049, 9)
        clawed(m, fan, wrist, paint)
        # Scallops between five raised metacarpals. Bow each panel between its stiff ribs.
        tips = [v(x, y, z*s) for x, y, z in ((-.134, 1.546, .411), (-.471, 1.408, .514),
                 (-.662, 1.176, .48), (-.783, .96, .461), (-.752, .738, .426), (-.611, .585, .342), (-.324, .45, .197))]
        z = s*Z
        knuckle = v(.016, .874, .413*s)
        m.oval(fan, paint, knuckle, (.059, .063, .065), 9, SCALE)
        m.tube(fan, paint, wrist, knuckle, .047, .029, 9, SCALE)
        m.spike(fan, REED, knuckle, knuckle+v(.05, .084), .024)
        for i, tip in enumerate(tips):
            # A common wrist carries the fan. The trailing edge returns to the planted talon.
            if i==0:
                m.vane(fan, wrist, tip, .072, z, paint, lining, VEIN, .18)
            m.tube(fan, '917c57', knuckle, tip, .023, .008, 7, SCALE)
            m.spike(fan, REED, tip-.034*Y, tip+v(-.042, .066), .021)
            if not i:
                continue
            start = len(m.xyz)
            for j in range(7):
                t = j/6
                edge = (1-t)*tips[i-1]+t*tip
                for a in range(6):
                    r = (.018+.1964*a)*(1-.158*sin(t*tau/2))
                    q = knuckle+r*(edge-knuckle)+sin(tau*r/2)*v(-.025, .014, -.06*s*sin(t*tau/2))
                    m.point(fan, q, lining if a in (2, 3) else ('423836' if king else '776042'), VEIN)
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


def insect(name):
    m = Skin(name, 1.33)
    fly = name == 'serpent-fly'
    paint, trim = ('754328', 'c99b56') if fly else ('646128', 'b2a963')
    spine = m.bone('Spine', 0, v(0, .56))
    m.loft(spine, paint, [(v(-.118, .424), .098, .093), (v(-.023, .635), .089, .117, trim),
                          (v(.074, .818), .052, .061), (v(.136, .991), .074, .072, trim)], 10, SCALE)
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
        m.loft(abdomen, paint, [(v(-.655, .344), .012, .012), (v(-.479, .459), .114, .12),
                    (v(-.261, .473), .119, .132), (v(-.072, .496), .084, .089, trim)], 10, CLOTH, X, Y)
        for i in range(5):
            a = v(-.11-.083*i, .486-.008*i)
            m.tube(abdomen, trim, a, a-.022*X, .108, .121, 9)
        for s in SIDES:
            for i in range(5):
                a = v(-.11, .562+.013*i, .023*s*i)
                b = v(-.659+.028*i, .484-.026*i, .032*s*i)
                m.vane(abdomen, a, b, .053, Y+s*Z, paint, trim, METAL, .6)
    h = m.bone('Skull', spine, v(.12, .954))
    m.loft(h, trim, [(v(.269, .924), .032, .027), (v(.205, .991), .083, .087),
                     (v(.17, 1.041), .092, .124), (v(.098, 1.09), .051, .071, paint)], 9, METAL)
    jaw = m.bone('Jaw', h, v(.207, .96))
    for s in SIDES:
        z = s*Z
        eye = v(.213, 1.022)+.094*z
        m.oval(h, '232621', eye, (.051, .051, .039), 9, METAL)
        m.vane(h, eye-.041*X+.034*z+.014*Y, eye+.051*X+.034*z-.023*Y, .021, z,
               '54b580', 'b9fff0', LIGHT)
        m.vane(h, eye+.062*X-.014*Y, eye-.211*X+.114*Y+.091*z, .06, z, paint, trim, METAL, .4)
        for j in range(3):
            a = v(-.042+.044*j, .614+.079*j)+(.092-.016*j)*z
            m.vane(spine, a+.056*X, a+v(-.129, .105), .078, z, trim, paint, METAL, .27)
        m.spike(jaw, SHADOW, v(.239, .958)+.035*z, v(.308, .891)-.009*z, .028)
        a = v(.164, 1.069)+.044*z
        winding(m, h, [(a, .012), (a+v(-.052, .144)+.059*z, .008), (a+v(-.138, .218)+.157*z, .006),
                     (a+v(-.24, .235)+.243*z, .004), (a+v(-.394, .199)+.286*z, .002)], trim, paint, 5)
        root = v(.097, .829)+.069*z
        bend = v(.118, .518)+.232*z
        hinge = v(.434, .937)+.261*z
        tip = v(.582, .546)+.266*z
        limb = m.bone('UpperArm', spine, root, s)
        blade = m.bone('Sword', limb, hinge, s)
        m.tube(limb, paint, root, bend, .062, .043)
        m.vane(limb, bend-.043*Y, hinge+.035*Y, .091, z, paint, trim, METAL)
        m.tube(limb, paint, bend, hinge, .044, .034)
        for i in range(6):
            q = bend+(.17+i*.117)*(hinge-bend)
            m.spike(limb, trim, q, q+v(.085, -.052), .019)
        m.oval(limb, trim, hinge, (.044, .059, .042), 7, METAL)
        m.vane(spine, root, root+v(-.113, .081)+.036*z, .026, z, paint, trim, TEAM)
        arc = [(hinge+v(0, .039), .021), (hinge+v(.054, -.057), .048),
               (hinge+v(.123, -.171), .041), (hinge+v(.145, -.311), .022),
               (tip+v(-.034, -.094), .002)]
        winding(m, blade, arc, trim, '823c1b', 7, METAL)
        for i in range(6):
            a = arc[1+i//2][0]
            if i%2:
                a = .5*(a+arc[2+i//2][0])
            m.spike(blade, 'c18742', a, a+v(-.102+.009*i, -.063), .021)
        for i in range(2):
            a = v(-.024-.12*i, .613-.131*i)+.092*z
            if fly:
                b = v(-.345-.37*i, 1.253-.454*i)+(.961-.235*i)*z
                wing = m.bone('Wing', spine, a, s, str(i))
                normal = Y+.75*z
                t = unit(np.cross(normal, b-a))
                start = len(m.xyz)
                m.loft(wing, 'a68149', [(a+u*(b-a), w, .013, c)
                       for u, w, c in ((0, .019, 'ae7641'), (.33, .096, 'c09957'),
                                     (.66, .151, 'd6b376'), (.87, .111, 'd8bc82'), (1, .026, '946940'))],
                       9, VEIN, b-a, t)
                for j, q in enumerate(m.xyz[start:]):
                    m.finish[start+j]=(VEIN, .5+np.dot(q-a, t)*3.2, .25*(j//9))
                m.tube(wing, paint, a, b, .019, .008, 6)
                for j in range(3):
                    q = a+(.24+.183*j)*(b-a)
                    edge = unit(np.cross(z+Y, b-a))
                    for side in SIDES:
                        m.tube(wing, BRONZE, q, q+.099*side*edge+.09*(b-a), .009, .004, 4)
            else:
                b = v(.173-.612*i, .631-.074*i)+.294*z
                c = v(.268-.791*i, .031)+.367*z
                leg = m.bone('Thigh', 0, a, s if i else -s, str(i))
                lower = m.bone('Shin', leg, b, s if i else -s, str(i))
                m.tube(leg, paint, a, b, .044, .057)
                m.oval(leg, trim, b, (.063, .081, .058))
                m.tube(lower, paint, b, c, .039, .023)
                m.spike(lower, trim, c, c+.136*X, .03)
                for j in range(3):
                    q = (.18+.23*j)*(b-a)+a
                    m.vane(leg, q-.024*Y, q+.34*(b-a)+.079*Y, .034, z, paint, trim, METAL, .4)
                for j in SIDES:
                    m.spike(lower, '815837', c, c+v(.113, -.019, .051*j), .02)
                for j in range(4):
                    q = b+(.18+j*.175)*(c-b)
                    m.spike(lower, trim, q, q+v(-.058, .042), .015)
    return m


def owlbear(name):
    m = Skin(name, 2.15)
    elder = name == 'elder-owlbear'
    coat, disc, edge = ('422926', '83512e', 'b8703a') if elder else ('69442f', 'c7ab85', '503025')
    torso(m, coat, (.446, .332, .311), .566, FUR)
    neck = m.bone('Bite', 0, v(.188, .594))
    m.oval(neck, coat, v(.213, .733), (.264, .386, .305), 13, FUR)
    h = m.bone('Skull', neck, v(.328, .801))
    jaw = m.bone('Jaw', h, v(.498, .766))
    m.loft(h, coat, [(v(.393, .614), .109, .104), (v(.369, .727), .187, .218),
                   (v(.368, .842), .203, .258), (v(.339, .979), .183, .219),
                   (v(.286, 1.062), .107, .145), (v(.229, 1.098), .051, .072)], 14, FUR)
    m.loft(h, '665c4d', [(v(.524, .825), .062, .073), (v(.653, .788), .054, .05),
                         (v(.666, .719), .011, .012, BOOT)], 9, METAL, X-Y, Z)
    m.vane(jaw, v(.492, .816), v(.591, .557), .079, X, INK, BLOOD)
    m.spike(jaw, '886656', v(.491, .663), v(.614, .567), .061)
    for s in SIDES:
        z = s*Z
        eye = v(.527, .849)+.104*z
        for i in range(15):
            a = i*tau/15
            d = sin(a)*z+cos(a)*Y
            q = eye+.061*d
            b = eye+.171*d-.086*X-.082*Y-.024*z+.012*sin(i*7)*d
            quill(m, h, q+.017*X, b, .042, X+z, coat, disc)
            quill(m, h, q-.037*X, b+.064*d-.028*X, .051, X+z, disc, edge)
        for j, colour in enumerate((INK, 'e29a21' if elder else 'c0611a', INK)):
            r = (.063, .034, .019)[j]
            m.oval(h, colour, eye+(.023+.017*j)*X, (.034-j*.007, r, r*1.14),
                   9, LIGHT if j==1 else CLOTH)
        for i in range(4):
            q = eye+v(.096, .002+.016*i)-.095*z
            quill(m, h, q, q+v(-.217, .127+.028*i)+.264*z, .044, X+z, disc, coat)
            a = v(.382-.029*i, .939)+.171*z
            quill(m, h, a, a+v(-.088, .218-i*.025)+.105*z, .051, z, coat, edge)
        for j in range(3):
            for i in range(6):
                a = v(.428-.029*i-.033*j, .706-.074*j)+(.03+.043*i)*z
                quill(m, neck, a, a+v(.058, -.197+.014*i)+.052*z, .054, X+z,
                      coat, IVORY if elder else '946849')
        for i in range(7):
            for j in range(5):
                a = v(.22-i*.079, 1.01-.067*j-.028*i)+(.071+.061*j)*z
                quill(m, 0, a, a+v(-.235, .041-.042*j-.012*i)+.069*z, .089, Y+z,
                      coat, RUST if (i+j)%3==0 else '815334', .42)
        for front in (False, True):
            root = v(.197 if front else -.245, .526)+.183*z
            lifted = front and s > 0
            bend = root+v(.142 if lifted else -.079, -.219)+.066*z
            foot = v(.545, .339, .346) if lifted else bend+v(.096, -.241)
            limb = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            leg = m.bone('Hock', limb, bend, s if front else -s, 'fore' if front else 'rear')
            fur = IVORY if elder and front else coat
            m.tube(limb, coat, root, bend, .172, .114, 9, FUR)
            m.oval(limb, coat, root, (.198, .258, .169), 9, FUR)
            m.tube(leg, fur, bend+.043*Y, foot, .148, .11, 9, FUR)
            m.oval(leg, fur, foot, (.143, .081, .128), 9, FUR)
            for j in range(5):
                a = bend+.109*z+.034*(j-2)*X
                m.vane(leg, a+.071*Y, a-.168*Y+.044*z, .053, z, coat, fur, FUR)
            if front:
                m.tube(leg, RUST, bend, bend+.178*(foot-bend), .136, .134, 9, TEAM)
            for j in range(4):
                a = foot+.076*X+.061*(j-1.5)*Z
                b = a+(.098 if elder else .064)*X
                m.tube(leg, SHADOW, a, b, .036, .028)
                m.spike(leg, INK, b, b+v(.031, -.063), .029)
    return m


def gorgon(name):
    m = Skin(name, 2.43)
    mighty = name == 'mighty-gorgon'
    coat, plate, rump = ('192b2d', '43504b', '6b3639') if mighty else ('423925', '77704d', '736746')
    torso(m, coat, (.483, .316, .286), .535, SCALE)
    # Stagger the armour over the shoulder and tuck its edges toward the haunch.
    for i in range(7):
        x = -.398+i*.121
        shade = plate if i >= 4 else ('574147' if mighty and i == 3 else rump)
        for j in range(-4, 5):
            a = .427*(j+.45*(i%2))
            d = cos(a)*Y + sin(a)*Z
            q = v(x, .553+.059*cos(i*.68+1.93)) + (.302-.057*(i in (0, 6)))*d
            if mighty:
                m.vane(0, q+.099*X, q-.189*X+.09*d-.092*Y, .119, d,
                       shade, '88978b' if i>3 else '92504a', METAL, .49)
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
                         (v(.447, .768), .216, .188)], 12, METAL, X, Y)
    h = m.bone('Skull', neck, v(.466, .741))
    m.loft(h, plate, [(v(.398, .831), .134, .149), (v(.519, .817), .191, .201),
                      (v(.642, .717), .162, .162), (v(.735, .601), .126, .136)],
           11, METAL, X-Y, Z)
    m.oval(h, DARK, v(.737, .601), (.108, .106, .144), 10)
    jaw = m.bone('Jaw', h, v(.564, .574))
    m.oval(jaw, coat, v(.672, .529), (.13, .065, .127), 8)
    for s in SIDES:
        z = s*Z
        m.oval(h, SHADOW, v(.832, .626)+.08*z, (.035, .043, .033), 7)
        m.oval(h, INK, v(.616, .787)+.174*z, (.044, .029, .031), 8)
        m.oval(h, '81af95', v(.636, .797)+.189*z, (.019, .014, .014), 7, LIGHT)
        m.vane(h, v(.698, .785)+.106*z, v(.434, .911)+.219*z, .052, z, coat, plate, METAL)
        m.vane(h, v(.445, .796)+.14*z, v(.331, .715)+.347*z, .078, z, plate, coat)
        horn = v(.492, .896)+.13*z
        winding(m, h, [(horn, .083), (horn+v(.006, .009)+.115*z, .086),
                      (horn+v(.042, .056)+.201*z, .061), (horn+v(.105, .142)+.224*z, .032),
                      (horn+v(.129, .222)+.193*z, .005)], '685743', 'b59d73', 10, METAL)
        m.tube(h, BRONZE, horn+.077*z, horn+.117*z, .099, .095, 9, TEAM)
        for front in (False, True):
            root = v(.275 if front else -.282, .559)+.168*z
            knee = root+v(.029 if front else -.086, -.306)+.023*z
            ankle = knee+v((.028 if front else .072)+.057*s, -.156)
            leg = m.bone('Foreleg' if front else 'Haunch', 0, root, s)
            shin = m.bone('Hock', leg, knee, s if front else -s, 'fore' if front else 'rear')
            colour = plate if front else rump
            m.loft(leg, colour, [(knee, .071, .074), (.6*knee+.4*root, .106, .107),
                                (root, .161, .148), (root+.116*Y, .108, .107)], 10, SCALE)
            m.tube(shin, colour, knee+.053*Y, ankle, .082, .054, 9)
            for i in range(3):
                a = root-(.027+.083*i)*Y
                m.tube(leg, coat, a, a-.026*Y, .149-.016*i, .147-.016*i, 9, METAL)
                if mighty:
                    for d in (z, X, X+z):
                        b = a+(.116-.016*i)*unit(d)
                        m.vane(leg, b+.085*Y, b-.139*Y, .104, d, colour, plate, METAL, .57)
            for j in SIDES:
                p = ankle+.036*j*Z
                m.loft(shin, INK, [(p+v(.035, -.097), .09, .04), (p+v(.027, -.043), .085, .039),
                                   (p, .06, .029, DARK)], 7)
    for s in SIDES:
        for i in range(7):
            a = v(.39-.043*i, .799+.028*sin(i), s*(.116+.018*i))
            m.vane(neck, a+.03*Y, a+v(-.073, -.207, .11*s), .079, s*Z, plate, coat,
                   METAL if mighty else SCALE, .73)
    # Elevate the broad withers and crown while the four feet remain planted.
    def raise_neck(q):
        return q+Y*.151*np.clip((q[0]-.02)*2.65, 0, 1)*np.clip((q[1]-.46)*4, 0, 1)
    m.xyz = [raise_neck(q) for q in m.xyz]
    m.joints = [(n, b, raise_neck(q)) for n, b, q in m.joints]
    return m


def kappa(name):
    m = Skin(name, 1.15)
    elder = name == 'kappa-shaman'
    paint, shell = ('535338', '34382a') if elder else ('74613c', '534736')
    spine = m.bone('Spine', 0, v(0, .385))
    m.oval(spine, paint, v(.007, .531), (.277, .414, .259), 11, SCALE)
    m.oval(spine, '968461', v(.148, .553), (.191, .361, .207), 9, SCALE)
    base = v(-.167, .674)
    k = 1.13 if elder else .93
    m.loft(spine, shell, [(base+k*v(x, y), ry*k, rz*k, col)
            for x, y, ry, rz, col in ((-.313, 0, .109, .11, MOSS), (-.215, .021, .329, .26, shell),
                    (-.048, 0, .419, .339, shell), (0, 0, .422, .356, '716343'), (.07, 0, .354, .306, shell))],
           12, SCALE, X, Y)
    for i in range(10):
        a = i*tau/10
        d = cos(a)*Y+sin(a)*Z
        q = base+k*v(-.218, .272*cos(a), .239*sin(a))
        carapace(m, spine, q, -X+.74*d, d, .188*k, .101*k, shell, '8b7959', SCALE)
        if elder:
            m.vane(spine, q+.046*d, q+.143*d-(.224-.16*max(0, -d[1]))*Y, .029, -X+Z, MOSS, '726a31', FUR)
    carapace(m, spine, base-.29*k*X, -X, Y, .205, .168, shell, '867c54', SCALE)
    neck = m.bone('Gaze' if elder else 'Neck', spine, v(.139, .699))
    h = m.bone('Skull', neck, v(.225, .835))
    m.tube(neck, '847555', v(.126, .572), v(.229, .882), .189, .154, 9, SCALE)
    m.oval(h, paint, v(.263, .897), (.249, .21, .261), 10, SCALE)
    jaw = m.bone('Jaw', h, v(.246, .838))
    m.oval(jaw, '9d865a', v(.326, .771), (.199, .086, .213), 9, SCALE)
    m.oval(h, SHADOW, v(.357, .823), (.165, .042 if elder else .016, .197), 9)
    if elder:
        m.loft(h, REED, [(v(.384, .898), .091, .164), (v(.516, .874), .064, .093),
                         (v(.56, .813), .013, .026, BOOT)], 8, CLOTH, X-Y, Z)
        m.bone('Grip', h, v(.552, .787), label='muzzle')
        m.oval(jaw, SEA, v(.45, .806), (.076, .023, .079), 7, LIGHT)
    else:
        m.oval(h, paint, v(.361, .867), (.156, .064, .221), 9, SCALE)
    for s in SIDES:
        z = s*Z
        eye = v(.377, .992)+.157*z
        m.oval(h, paint, eye-.032*X, (.088, .103, .077), 8, SCALE)
        m.oval(h, GOLD, eye+.028*X, (.048, .051, .048), 9, METAL)
        m.oval(h, INK, eye+.069*X+.019*z, (.014, .032, .011 if not elder else .029), 6)
        m.oval(h, INK, v(.476, .922)+.087*z, (.016, .013, .012), 5)
        for j in range(4):
            q = eye+v(-.065*j, -.109+.023*sin(j))+.046*z
            m.oval(h, SEA if elder else shell, q, (.034, .027, .036), 5, LIGHT if elder else CLOTH)
        hip = v(-.067, .383)+.137*z
        knee = v(.142, .342)+.263*z
        heel = v(-.196, .103)+.276*z
        leg = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', leg, knee, s)
        m.tube(leg, paint, hip, knee, .147, .124, 9)
        m.oval(leg, paint, knee, (.152, .158, .127), 9)
        m.tube(shin, paint, knee, heel, .104, .071, 8)
        m.tube(shin, paint, heel, heel+v(.131, -.051), .069, .058)
        clawed(m, shin, heel+v(.131, -.051), paint, 1.29, not elder)
        root = v(.076, .619)+.211*z
        elbow = v(.027, .385)+.376*z
        foot = v(.329, .062)+.351*z
        limb = m.bone('Foreleg', spine, root, s)
        hand = m.bone('Hock', limb, elbow, s)
        m.tube(limb, paint, root, elbow, .103, .081, 8, SCALE)
        m.oval(limb, paint, elbow, (.086, .097, .08))
        m.tube(hand, paint, elbow, foot, .118 if elder else .081, .074, 8, SCALE)
        for i in range(5):
            q = elbow+(.21+i*.126)*(foot-elbow)+.063*z
            m.vane(hand, q-.049*X+.067*Y, q+v(.069, -.066, .034*s), .052, z, paint, shell, SCALE, .45)
        m.vane(hand, elbow+.061*z, elbow+.47*(foot-elbow)+.101*z, .036, z, SEA, paint, TEAM)
        clawed(m, hand, foot, paint, 1.19, not elder)
    # The turtle leans forward on the planted forelegs. Tilt its shell along the back.
    def squat(q):
        x, y, z = q
        return v(x*1.12-.14*y+.39*y*x, y*(.784 if elder else .697)+.142*x*y, z*1.11)
    m.xyz = [squat(q) for q in m.xyz]
    m.joints = [(n, b, squat(q) if b is not None else q) for n, b, q in m.joints]
    return m


def javelin(m, joint, base, end, barbed):
    axis = unit(end-base)
    m.tube(joint, WOOD, base, end, .016, .014, 6)
    m.tube(joint, BELT, end-.092*axis, end, .023, .019, 6)
    m.vane(joint, end-.029*axis, end+.169*axis, .038, Z, LINEN, IVORY, METAL)
    if barbed:
        for i in SIDES:
            m.spike(joint, IVORY, end+.061*axis, end-.036*axis+.059*i*np.cross(Z, axis), .019)
    return end+.169*axis


def shell_shield(m, arm, fist):
    p = fist+v(.072, .023, .068)
    axis = unit(X+Z)
    m.loft(arm, LINEN, [(p-.076*axis, .136, .111), (p, .274, .213, 'bb664b'),
                         (p+.029*axis, .282, .215, IVORY), (p+.106*axis, .167, .118),
                         (p+.126*axis, .064, .048, REED)], 16, CLOTH, axis, Y, .09)
    # A spiral ridge follows the convex surface of the ammonite shield.
    for i in range(24):
        r = .01+.0081*i
        a = i*.49
        q = p+axis*(.131-.077*(r/.201)**2)+r*(1.16*cos(a)*Y+sin(a)*unit(X-Z))
        if i:
            m.tube(arm, 'c7b68a', previous, q, .009+.0007*i, .01+.0007*i, 4)
        previous = q


def staff(m, arm, hand, doctor):
    joint = m.bone('Relic', arm, hand)
    fork = hand+v(.115, .439 if doctor else .321)
    head = fork+v(.044, .111)
    m.loft(joint, WOOD, [(v(.166, .044, hand[2]), .019, .022), (hand-.21*Y, .032, .027),
                       (hand, .022, .027), (fork-.066*Y, .028, .03), (fork, .046, .044)], 7)
    for side in SIDES:
        bend = head+v(.104*side, -.029)
        m.tube(joint, BELT, fork, bend, .037, .025)
        m.spike(joint, WOOD, bend, bend+v(-.049*side, .169), .033)
        pendant = bend-.158*Y
        m.tube(joint, BOOT, bend, pendant, .009, n=4)
        m.oval(joint, RUST if doctor else LINEN, pendant, (.037, .061, .031), 6)
        m.spike(joint, IVORY, pendant, pendant-.094*Y, .024)
    m.oval(joint, IVORY, head, (.113, .132, .075), 9)
    for j in range(12):
        a = j*.677
        q = head+v((.088-.006*j)*cos(a), (.088-.006*j)*sin(a), .076)
        if j:
            m.tube(joint, BRONZE, prev, q, .011, n=4)
        prev = q
    m.bone('Grip', joint, head+.097*X, label='muzzle')


def cowl(m, spine, doctor):
    h = m.bone('Skull', spine, v(.083, .916))
    m.loft(h, '48472b', [(v(.016, .817), .183, .218), (v(.101, .977), .181, .175),
                          (v(.102, 1.137), .15, .142), (v(-.028, 1.193), .054, .061)], 12, folds=.15)
    if doctor:
        m.loft(h, IVORY, [(v(.251, .819), .04, .058), (v(.254, .911), .049, .103, BLOOD),
                          (v(.267, 1.061), .062, .159), (v(.233, 1.23), .051, .132, BLOOD)], 8, METAL)
        m.vane(h, v(.316, 1.198), v(.328, .921), .048, X, LINEN, BLOOD)
        for i in range(-3, 4):
            q = v(.229, 1.184, .039*i)
            m.spike(h, IVORY, q, q+v(-.036, .168-.014*abs(i), .02*i), .028)
    else:
        m.loft(h, INK, [(v(.176, 1.005), .162, .154, REED), (v(.298, 1.01), .145, .131, MOSS),
                         (v(.306, 1.01), .114, .107)], 10, CLOTH, X, Y)
    for s in SIDES:
        z = s*Z
        if doctor:
            m.oval(h, '64ede0', v(.312, 1.035)+.081*z, (.022, .019, .042), 5, CLOTH)
            for i in range(6):
                a = v(.21, 1.14-.045*i)+.105*z
                m.vane(h, a, a+v(-.376, .232-i*.065)+.216*z, .06, X, BLOOD, INK, FUR, .68)
        for j in range(6):
            a = v(.09-.043*j, .938)+.119*z
            quill(m, spine, a, a+v(-.157, -.296+.058*sin(j))+.143*z, .064, z, DARK, 'b8ad96')
        for i in range(3):
            q = v(.207-.017*i, .726+.045*i)+(.026+.046*i)*z
            if doctor:
                m.oval(spine, IVORY, q, (.038, .054, .043), 6)
                m.oval(spine, BOOT, q+.036*X, (.013, .02, .021), 4)
            m.spike(spine, LINEN, q, q+v(.01, -.113), .027, CLOTH)


def lizardfolk(name):
    caster = name in ('shaman', 'witch-doctor')
    doctor = name == 'witch-doctor'
    warrior = name == 'lizard-warrior'
    m = Skin(name, 1.69 if warrior or doctor else 1.51)
    paint = '766547' if caster else ('4c5342' if warrior else '575d39')
    spine = m.bone('Spine', 0, v(0, .447))
    m.loft(spine, paint, [(v(-.071, .342), .106, .129, paint, 0), (v(-.033, .529), .113, .114),
                          (v(.009, .708), .146, .187), (v(.038, .816), .152, .214 if warrior else .19),
                          (v(.061, .918), .107, .117)], 10, SCALE)
    tail(m, paint, REED, v(-.088, .427))
    m.loft(spine, '5a492f', [(v(-.058, .324), .165, .19), (v(-.038, .48), .146, .151),
                         (v(-.034, .521), .127, .141 )], 10, folds=.13)
    m.tube(spine, BOOT, v(-.039, .479), v(-.03, .529), .158, .145, 10)
    m.vane(spine, v(-.169, .461), v(-.26, .209), .063, -X, JADE, REED, TEAM)
    if caster:
        cowl(m, spine, doctor)
        mantle = m.bone('Mantle', spine, v(0, .829))
        m.loft(mantle, '5d3833' if doctor else '5a492e', [(v(-.148, .206), .171, .273, MOSS), (v(-.081, .559), .151, .188),
                                  (v(-.022, .812), .192, .243), (v(.041, .908), .132, .156)], 14, folds=.16)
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
        if warrior:
            for i in range(3):
                for j in range(-2, 3):
                    a = v(.173-.016*abs(j)-.016*i, .819-.074*i, .064*j)
                    m.vane(spine, a+.051*Y, a-.103*Y, .049, X, JADE, '798371', METAL, .34)
    # The unshielded spearman's hands share one shaft. Blend his elbows back into the shoulders.
    throw = None if caster else m.bone('Throw', spine, v(.051, .734, -.134), -1)
    for s in SIDES:
        z = s*Z
        hip = v(-.064, .407)+.108*z
        knee = v(.119+.052*s, .261)+.141*z
        foot = v(-.041+.099*s, .045)+.174*z
        thigh = m.bone('Thigh', 0, hip, s)
        shin = m.bone('Shin', thigh, knee, s)
        m.tube(thigh, paint, hip, knee, .103, .066, 7, SCALE)
        m.oval(thigh, paint, knee, (.087, .108, .077), 6)
        m.tube(shin, paint, knee, foot, .07, .039, 7, SCALE)
        clawed(m, shin, foot, paint, .79)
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
        m.tube(spine, paint, shoulder, elbow, .089, .059, 7, tip=arm)
        m.oval(arm, paint, elbow, (.071, .08, .069), 6)
        m.tube(arm, paint, elbow, fist, .059, .037, 7, SCALE)
        m.tube(arm, BELT, .41*elbow+.59*fist, .143*elbow+.857*fist, .064, .054)
        m.oval(arm, paint, fist, (.055, .061, .051), 6, SCALE)
        for j in range(3):
            a = fist+v(.025, .027*j-.026, .025*s)
            m.tube(arm, paint, a, a+v(.031, -.007, -.039*s), .016, .01, 4, SCALE)
        if caster:
            if s < 0:
                staff(m, arm, fist, doctor)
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
    return m


def model(name):
    for build, pair in ((lizardfolk, ('lizardman', 'lizard-warrior', 'shaman', 'witch-doctor')),
                        (kappa, ('kappa', 'kappa-shaman')), (insect, ('mantis', 'serpent-fly')),
                        (gorgon, ('gorgon', 'mighty-gorgon')), (haspid, ('haspid', 'royal-haspid')),
                        (basilisk, ('basilisk', 'greater-basilisk')), (owlbear, ('owlbear', 'elder-owlbear')),
                        (wyvern, ('wyvern', 'wyvern-monarch')), (hydra, ('hydra', 'chaos-hydra'))):
        if name in pair:
            return build(name)
    raise ValueError(name)
