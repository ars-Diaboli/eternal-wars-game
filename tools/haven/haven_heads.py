"""Haven heads. Sections run from the chin up, with +X towards the enemy."""
from math import cos, sin, tau

from skin import (BLUE, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LINEN, METAL,
                  SHADOW, SIDES, STEEL, X, Y, Z, v)

FLESH = 10


def portrait(m, head, c, angel, bald):
    # A continuous jaw, cheek, eye socket and brow. Distances are thousandths of
    # a battle unit. Keep the nose on the centre seam and ears level with the eyes.
    spirit = m.name == 'radiant-spirit'
    field = 20 if bald else 21 if m.name == 'radiant-spirit' else 22 if angel else 16
    cheek, shade, high = ('eab381', 'ac6440', 'ffd599') if angel else ('c78962', '8a4932', 'efbc90')
    temple = 'af694a' if bald else 'ad7138' if angel else '4e3221'
    beard = 'b87a50' if angel else '986a52' if bald else '745341'
    lip, crease = ('c6765e', '804233') if spirit else ('ac6651', '693122')
    # From the chin to the crown, five samples across the face. The jaw
    # hinge sits higher than the chin and the orbital rim overhangs the eye.
    rows = [
        (-72, (51, 49, 40, 20, -8), 30, -26, (beard, beard, beard, shade, shade)),
        (-65, (59, 58, 51, 32, -5), 38, -34, (cheek, beard, beard, beard, shade)),
        (-52, (59, 55, 48, 30, -6), 41, -41, (beard, beard, beard, beard, shade)),
        (-46, (63, 59, 51, 32, -6), 42, -45, (lip, lip, beard, beard, shade)),
        (-42, (62, 59, 51, 34, -5), 42, -47, (crease, crease, shade, beard, shade)),
        (-34, (63, 60, 52, 37, -3), 43, -52, (cheek, beard, cheek, shade, shade)),
        (-27, (66, 65, 53, 41, -2), 45, -58, (shade, crease, cheek, cheek, temple)),
        (-21, (77, 65, 55, 43, 0), 47, -64, (high, cheek, cheek, cheek, temple)),
        (-11, (70, 59, 55, 46, 2), 48, -67, (cheek, cheek, high, high, temple)),
        (0, (62, 53, 51, 44, 1), 48, -69, (cheek, shade, shade, cheek, temple)),
        (10, (65, 65, 61, 52, 0), 49, -70, (cheek, cheek, cheek, high, temple)),
        (34, (58, 57, 55, 43, -3), 47, -65, (high, cheek, cheek, cheek, temple)),
    ]
    if bald:
        rows.extend([(57, (41, 39, 36, 26, -6), 39, -54, (cheek,)*5),
                     (72, (11, 10, 7, 0, -8), 19, -31, (high,)*5)])
    start = len(m.xyz)
    half = 7 if bald else 6
    for k, (height, profile, width, back, paint) in enumerate(rows):
        if spirit and height < -10:
            width *= 1+.004*(height+10)
            profile = tuple(x*.94 for x in profile)
        if bald and height < -30:
            width *= 1.06
        rise = max(0, -height-31)*.46
        line = [(x, height+rise*w*w, width*w, color)
                for x, w, color in zip(profile, (0, .185, .46, .74, 1), paint)]
        if bald:
            line += [(back*.55, height+rise, width*.92, temple),
                     (back*.90, height+rise, width*.56, temple)]
        else:
            line += [(back*.77, height+rise, width*.83, temple)]
        line.append((back, height+rise, 0, temple))
        for i in range(-half, half):
            x, y, z, color = line[abs(i)]
            index = m.point(head, c+.001*v(x, y, z if i < 0 else -z), color, FLESH)
            # Match the temple, eye, nose and stubble to the portrait swatch.
            # Sample a quiet patch of forehead across the back of the scalp.
            u = (.97, .855, .64, .37, .1, .035, .035, .035)[abs(i)]
            eye_y = .20 if bald else .145
            t = eye_y-y/(93 if bald else 86)
            if abs(i) >= 5:
                u, t = (.27, .05) if bald else (.03, .32)
            elif t < 0:
                u, t = min(u, .55), .035
            m.finish[index] = (field, u, max(.02, min(.98, t)))
        if k:
            m.join(start+2*half*(k-1), 2*half)
    for i in range(1, 2*half-1):
        top = len(m.xyz)-2*half
        m.tris.extend([(start, start+i+1, start+i), (top, top+i, top+i+1)])
    for s in SIDES:
        # Set the outer corners beneath the overhang and let the lids taper.
        eye = c+v(.058, .001, s*.022)
        edge = v(-.006, .001, s*.012)
        start = len(m.xyz)
        for j in range(-1, 2):
            p = eye+j*edge
            p[0] += .0015*abs(j)
            m.point(head, p-v(.001, .0014 if j else .0039), 'ae7755', FLESH)
            m.point(head, p+v(.002, 0), 'ffe4bd' if j else '2f2018', FLESH)
            m.point(head, p+v(.001, .0015 if j else .0045), '462a20', FLESH)
        for i in (0, 1, 3, 4):
            k = start+i
            m.tris.extend([(k, k+1, k+3), (k+1, k+4, k+3)] if s > 0 else
                          [(k, k+3, k+1), (k+1, k+3, k+4)])
        m.vane(head, c+v(.066, .006, s*.008), c+v(.050, .013, s*.038), .002 if spirit else .0034,
               X, '86532a' if angel else '472b21', shade)
        m.loft(head, cheek, [(c+v(.005, -.026, s*.046), .005, .005, shade),
                             (c+v(.001, -.011, s*.049), .012, .008),
                             (c+v(-.005, .005, s*.048), .009, .006, cheek)], 4, FLESH)


def face(m, head, angel, plate, trim):
    c = v(.039, 1.066)
    bald = m.name in ('inquisitor', 'zealot')
    start = len(m.xyz)
    joints = len(m.joints)
    if m.detail:
        from haven_portraits import combat_face, throat
        throat(m, head, angel)
        start = len(m.xyz)
        combat_face(m, head, c, angel, plate, bald)
        # Fit the skull and its headwear together without moving a hair pivot.
        for p in m.xyz[start:]:
            p[:] = c+(p-c)*v(.94, .968, .915 if bald else .94)
    else:
        portrait(m, head, c, angel, bald)
        headdress(m, head, c, angel, plate, bald)
    # Lift the gaze just enough to read from the high camera. Keep the hair
    # and its pivot together when fitting the whole head.
    tilt = {'zealot': .087, 'inquisitor': .19, 'guardian': .181, 'archer': .045,
            'pikeman': .18, 'seraph': .215, 'marksman': .07}.get(m.name, .105)
    scale = 1.035 if angel else 1.045 if bald else 1.01
    for p in m.xyz[start:]+[p for _, _, p in m.joints[joints:]]:
        x, y, z = (p-c)*scale
        p[:] = c+v(x*cos(tilt)-y*sin(tilt), x*sin(tilt)+y*cos(tilt), z)


def headdress(m, head, c, angel, plate, bald):
    if bald:
        m.vane(head, c+v(.052, .017, .032), c+v(.063, -.023, .020), .0024,
               X, 'e2ae90', '994a32')
        return
    if angel:
        flowing_hair(m, head, c)
        if m.name == 'seraph':
            return
    else:
        # Loose hair at the nape, wider and more unruly under the leather cap.
        for s in SIDES:
            wide = m.name == 'archer'
            for i in range(1 if plate else 2):
                start = c+v(-.015-i*.023, .013, s*(.044-i*.01))
                end = c+v(-.048-.022*i, -.062-.009*i, s*(.042-i*.014))
                m.vane(head, start, end, .025 if wide else .022, s*Z,
                       '47271b', 'ae7a40' if wide else '66402b', FUR, .76)
    leather = m.name == 'archer'
    closed = m.name in ('crusader', 'radiant-spirit')
    cap = '84472c' if leather else 'cfa865' if angel else STEEL
    mat = CLOTH if leather else METAL
    brim = .079 if leather or closed else .109 if m.name == 'footman' else .102
    gilded = plate or m.name == 'marksman'
    band = GOLD if gilded else '49291c' if leather else '675644'
    start = len(m.xyz)
    # A thin, turned-down lip shades the eyes. Outward flare below the
    # skull distinguishes a kettle hat from a taller fitted war helm.
    crown = .096 if closed else .081
    m.loft(head, cap, [(c-.009*Y, brim-.002, brim*.90, band),
                       (c-.004*Y, brim, brim*.92, cap),
                       (c+.009*Y, .076, .067, cap if closed else band),
                       (c+.018*Y, .075, .066, band if gilded else cap),
                       (c+.048*Y, .068, .059),
                       (c+.069*Y, .051, .043),
                       (c+crown*Y, .017, .015, EDGE if closed else cap)], 10, mat)
    for i in range(start, len(m.xyz)):
        p = m.xyz[i]
        row = (i-start)//10
        x = p[0]-c[0]
        p[1] += .016+min(.016, x*(.28 if row < 3 else .105))
        if row < 2:
            if closed:
                p[1] -= .061*max(0, min(1.33, 1-x/.047))
            elif not leather:
                p[1] -= .008+.005*abs(p[2]/brim)
        elif row > 3:
            p[0] -= .003*(row-3)
    if closed:
        m.vane(head, c+v(.079, .032), c+v(.055, .097), .012, X, GOLD, EDGE, METAL)
    if angel:
        for s in SIDES:
            for i in range(3):
                m.vane(head, c+v(.038, .016-i*.012, s*.052),
                       c+v(-.071, .091-i*.031, s*.077), .021, s*Z, GOLD, EDGE, METAL)
        swept_plume(m, head, c+v(-.019, .081), True)


def flowing_hair(m, head, c):
    strand = m.bone('Plume', head, c-.054*X)
    m.loft(head, 'ad6726', [(c+v(-.038, -.044), .041, .043),
                            (c+v(-.033, .018), .049, .066),
                            (c+v(-.012, .053), .076, .063, 'e2a04e'),
                            (c+v(-.018, .080), .046, .044, 'f9d492')], 10, FUR)
    # Part the locks above the brow, comb over the ear, then sweep back
    # across the shoulders. The shorter strands roll over the longest ones.
    spirit = m.name == 'radiant-spirit'
    for s in SIDES:
        for i in range(4):
            tone = 'f7d38a' if i % 2 else 'd99744'
            phase = i*1.76+.53*s
            length = (.35 if spirit else .29)-.032*i
            rows = [
                (.054-.012*i, .048, .014+i*.012, .018, 'f9dc9d'),
                (-.026, .073-.015*i, .024+i*.013, .031, tone),
                (-.084+.014*i, .032-.023*i, .031+i*.014, .031, 'bd7531'),
                (-.51*length, .005-.029*i, .045+i*.013, .029, tone),
                (-.74*length, -.056-.016*i, .074+i*.019, .019, 'e2a35a'),
                (-length, -.098-.025*i, .081+i*.041, .001, tone)]
            points = []
            for j, (x, y, z, r, shade) in enumerate(rows):
                wave = max(0, j-1)*.008
                tip = c+v(x, y+wave*sin(phase+j*1.9), s*(z+.61*wave*cos(phase+j*1.9)))
                points.append((tip, r, r*.75, shade))
            m.loft(strand, tone, points, 4, FUR, axis=-X-.47*Y, across=Z)
        m.vane(strand, c+v(-.078, -.016, s*.063), c+v(-.208, -.120, s*.151),
               .014, s*Z, 'e1a358', 'fbe7b2', FUR, 1.4)


def swept_plume(m, head, root, crest):
    # Swept transverse sections follow the crest from socket to curling tip.
    tuft = head if crest else m.bone('Plume', head, root)
    m.tube(tuft, GOLD, root+.032*X, root-.033*X, .03, .038, 7, METAL)
    half = 1 if crest else 3
    for i in range(-half, half+1):
        side = i/half
        hi, lo = (EDGE, BRONZE) if crest else (IVORY, LINEN)
        a = i % 3
        size = .53 if crest else 1
        # Follow a rising arc out of the socket before turning downwards.
        # Let the outer locks lag behind at the tips.
        controls = [
            (0, 0, 0, .023, lo),
            (-.079, .071, .049, .045, hi),
            (-.181, .085-.014*a, .071, .061, hi),
            (-.280, .027-.025*a, .082, .049, lo),
            (-.363, -.074-.032*a, .094, .036, hi),
            (-.359-.041*a, -.195+.009*a, .071, .026, hi),
            (-.41+.014*a, -.303+.054*a, .056, .001, lo)]
        if crest:
            controls = controls[:-2]+[(-.359+.02*a, -.197, .02, .003, lo)]
        rings = [(root+size*v(x, y-.055*side**2, z*side), r*size, r*size*.48, paint)
                 for x, y, z, r, paint in controls]
        start = len(m.xyz)
        m.loft(tuft, hi, rings, 4, METAL if crest else FUR, -X, Y)
        for j, (center, *_rest) in enumerate(rings):
            angle = (.79, .53, -.16, -.79, -1.27, -1.32, -.65)[j]
            for p in m.xyz[start+4*j:start+4*j+4]:
                d = p[1]-center[1]
                p[0] += d*sin(angle)
                p[1] = center[1]+d*cos(angle)


def great_helm(m, head, steel, trim, plume):
    c = v(.025, 1.06)
    if m.detail:
        from haven_portraits import combat_helm
        start = len(m.xyz)
        combat_helm(m, head, c, steel, trim, plume)
        for p in m.xyz[start:]:
            p[:] = c+(p-c)*v(.935,.96,.874)
        return
    # A ridged face plate, turned lower lip and separate visor flanges.
    # The crown narrows toward the back and the jaw protects the gorget.
    start = len(m.xyz)
    m.loft(head, steel, [
        (c-.077*Y, .082, .077, BRONZE),
        (c-.072*Y, .084, .078, GOLD),
        (c-.069*Y, .081, .076, STEEL),
        (c-.006*Y, .088, .075),
        (c-.002*Y, .091, .076, GOLD),
        (c+.001*Y, .080, .073, SHADOW),
        (c+.011*Y, .080, .073, SHADOW),
        (c+.014*Y, .094, .077, GOLD),
        (c+.018*Y, .091, .076),
        (c+.079*Y, .076, .069),
        (c+.082*Y, .077, .070, GOLD),
        (c+.085*Y, .071, .068)], 16, METAL)
    for i in range(start, len(m.xyz)):
        row, side = divmod(i-start, 16)
        p = m.xyz[i]
        if side == 0:
            p[0] += .017 if row < 9 else .004
        if row < 3:
            p[1] -= .24*(p[0]-c[0])
        if row in (5, 6) and 3 <= side <= 13:
            m.colours[i] = m.colours[start+16*3]
        if row >= 9:
            p[0] -= .008
            p[1] += .12*(p[0]-c[0])
    for s in SIDES:
        m.tube(head, BRONZE, c+v(.003, .005, s*.071), c+v(.003, .005, s*.079),
               .019, .015, 8, METAL)
        m.sun(head, c+v(.003, .005, s*.080), s*Z, .017)
        # Breathing slots and the rivets around the crown and cheek plates.
        for n in range(3):
            p = c+v(.094-.008*n, -.036+.002*n, s*(.011+.012*n))
            m.vane(head, p-.011*Y, p+.011*Y, .0036, X+s*.5*Z, SHADOW, DARK)
        for dx, dy, dz in ((.030, .057, .065), (-.036, .049, .066),
                           (-.058, -.033, .054), (.036, -.056, .069)):
            p = c+v(dx, dy, s*dz)
            m.spike(head, GOLD, p-.006*s*Z, p+.005*s*Z, .006, METAL, 4)
    if plume:
        swept_plume(m, head, c+v(-.076, .038), False)


def hood(m, head, chest, cloth, trim):
    if m.detail:
        from haven_portraits import combat_hood
        start = len(m.xyz)
        combat_hood(m, head, chest, cloth)
        for i in range(start,len(m.xyz)):
            if m.bones[i][0] == head:
                p = m.xyz[i]
                p[0] += .017*(p[1]-1.02)/.099
                p[2] *= .89
        return
    # The open rim folds back on itself to form a deep, unlit cavity.
    priest = m.name == 'priest'
    edge = GOLD if priest else 'ae7447'
    border = BLUE if priest else '75472c'
    dark = '10141c' if priest else '120b09'
    start = len(m.xyz)
    # The cloth droops from the brow and folds against the collar. Pull
    # the outer shell away from the crown on one side at the rear.
    m.loft(head, cloth, [
        (v(-.153, 1.072), .015, .015), (v(-.101, 1.109), .045, .046),
        (v(-.075, 1.071), .105, .083), (v(-.016, 1.057), .118, .096),
        (v(.047, 1.044), .123, .104), (v(.081, 1.035), .118, .095, border),
        (v(.103, 1.030), .114, .091, border), (v(.107, 1.030), .111, .088, edge),
        (v(.101, 1.030), .106, .084, dark), (v(.004, 1.037), .074, .059, '050404')],
        16, axis=X, across=Y)
    for i in range(start, len(m.xyz)):
        row, j = divmod(i-start, 16)
        p = m.xyz[i]
        a = tau*j/16
        gather = sin(3*a+.48*row)
        p[0] += (p[1]-1.04)*(.34 if row > 3 else .11)
        p[1] += .012*gather*(1 if row < 5 else .41)-.016*abs(sin(a))
        p[2] += (.012 if row < 5 else .006)*sin(a)*cos(5*a+.47*row)
        if j == 0 and row > 3:
            p[0] += .021
        if j == 8 and row > 3:
            p[1] -= .017
        if row >= 8 and p[1] < .99:
            p[1] += .046*(.99-p[1])/.08
    for k in range(2):
        y = .904+.031*k
        start = len(m.xyz)
        m.loft(chest, cloth, [(v(.002, y), .134, .143), (v(.005, y+.018), .152, .147),
                              (v(-.009, y+.041), .13, .126)], 11, axis=v(.28, 1, .14*(-1)**k))
        for i, p in enumerate(m.xyz[start:]):
            p[1] += .019*sin(22*p[2]+2*k)-.008*cos(28*p[0]+k)
            # Keep the collar in shadow where the opening cuts across it.
            if k and i >= 22:
                m.colours[start+i] *= .009
    if priest:
        m.oval(chest, GOLD, v(.138, .904), (.012, .032, .032), 4, METAL)
