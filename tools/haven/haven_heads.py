"""Haven heads. Sections run from the chin up, with +X towards the enemy."""
from math import cos, sin, tau

from skin import (BLUE, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY, LINEN, METAL,
                  SHADOW, SIDES, STEEL, X, Y, Z, v)

FLESH = 10


def portrait(m, head, c, angel, bald):
    # A continuous jaw, cheek, eye socket and brow. Distances are thousandths of
    # a battle unit. Keep the nose on the centre seam and ears level with the eyes.
    spirit = m.name == 'radiant-spirit'
    chin = 'a56c4f' if bald else '71503e' if not angel else 'da9967'
    cheek, shade, high = ('eab381', 'ac6440', 'ffd599') if angel else ('ce8e65', '884b36', 'eab084')
    temple = shade if bald else 'ad7138' if angel else '583726'
    lip, crease = ('be5040', '8b392e') if spirit else ('b9664e', '6e3526')
    # Each row has five front samples from the centre to the temple, then
    # the depth of the rear skull. Shift the jaw joint up towards the ear.
    rows = [
        (-72, (54, 51, 42, 30, 12), 21, -16, (shade, chin, chin, chin, shade)),
        (-61, (62, 60, 53, 38, 12), 36, -21, (cheek, chin, chin, chin, shade)),
        (-48, (61, 58, 53, 39, 10), 42, -31, (lip, lip, shade, chin, shade)),
        (-44, (63, 61, 56, 42, 8), 44, -39, (crease, crease, chin, chin, shade)),
        (-36, (65, 62, 55, 42, 8), 46, -47, (cheek, shade, cheek, shade, shade)),
        (-28, (61, 64, 56, 46, 8), 48, -55, (shade, crease, cheek, cheek, temple)),
        (-22, (77, 66, 58, 47, 8), 49, -59, (high, cheek, cheek, cheek, temple)),
        (-10, (70, 61, 58, 49, 8), 51, -64, (cheek, cheek, high, high, temple)),
        (-2, (65, 55, 52, 45, 7), 51, -66, (high, shade, SHADOW, shade, temple)),
        (7, (64, 63, 61, 52, 6), 51, -67, (cheek, shade, shade, cheek, temple)),
        (17, (61, 61, 58, 46, 4), 51, -67, (high, cheek, cheek, cheek, temple)),
        (41, (55, 54, 51, 39, 1), 49, -60, (cheek, cheek, cheek, shade, temple)),
    ]
    if bald:
        rows.extend([(62, (35, 34, 30, 23, -2), 36, -45, (cheek,)*5),
                     (71, (13, 12, 10, 4, -4), 16, -24, (high,)*5)])
    start = len(m.xyz)
    for k, (height, profile, width, back, paint) in enumerate(rows):
        if spirit and height < -10:
            width *= 1+.003*(height+10)
            profile = tuple(x*.94 for x in profile)
        rise = max(0, -height-31)*.48
        line = [(x, height+rise*w*w, width*w, color)
                for x, w, color in zip(profile, (0, .19, .45, .72, 1), paint)]
        line += [(back*.55, height+rise, width*.92, temple),
                 (back*.90, height+rise, width*.56, temple),
                 (back, height+rise, 0, temple)]
        for i in range(-7, 7):
            x, y, z, color = line[abs(i)]
            index = m.point(head, c+.001*v(x, y, z if i < 0 else -z), color, FLESH)
            if not (angel or bald):
                # Wrap the veteran's shaded cheek and stubble around the jaw.
                u = max(.04, 1-.22*abs(i))
                m.finish[index] = (16, u, max(.0, min(1., (.13-y/83))))
        if k:
            m.join(start+14*(k-1), 14)
    for i in range(1, 13):
        top = len(m.xyz)-14
        m.tris.extend([(start, start+i+1, start+i), (top, top+i, top+i+1)])
    for s in SIDES:
        # A sliver of reflected light on each side of the shaded iris.
        eye = c+v(.058, -.001, s*.024)
        edge = v(-.006, .001, s*.012)
        start = len(m.xyz)
        for j in range(-1, 2):
            p = eye+j*edge
            m.point(head, p-v(.001, .003), '604438' if j else SHADOW, FLESH)
            m.point(head, p+v(.002, .001), 'cfad84' if j else '211816', FLESH)
            m.point(head, p+v(.001, .004), SHADOW, FLESH)
        for i in (0, 1, 3, 4):
            k = start+i
            m.tris.extend([(k, k+1, k+3), (k+1, k+4, k+3)] if s > 0 else
                          [(k, k+3, k+1), (k+1, k+3, k+4)])
        m.vane(head, c+v(.065, .006, s*.008), c+v(.051, .013, s*.038), .002 if spirit else .0038,
               X, '86532a' if angel else SHADOW, shade)
        m.oval(head, cheek, c+v(.001, -.012, s*.049), (.011, .017, .007), 4, FLESH)


def face(m, head, angel, plate, trim):
    c = v(.039, 1.066)
    bald = m.name in ('inquisitor', 'zealot')
    start = len(m.xyz)
    joints = len(m.joints)
    portrait(m, head, c, angel, bald)
    headdress(m, head, c, angel, plate, bald)
    # Lift the gaze just enough to read from the high camera. Keep the hair
    # and its pivot together when fitting the whole head.
    tilt = .166 if angel else .124
    scale = 1.115 if angel else 1.08
    for p in m.xyz[start:]+[p for _, _, p in m.joints[joints:]]:
        x, y, z = (p-c)*scale
        p[:] = c+v(x*cos(tilt)-y*sin(tilt), x*sin(tilt)+y*cos(tilt), z)


def headdress(m, head, c, angel, plate, bald):
    if bald:
        m.vane(head, c+v(.048, .022, .037), c+v(.060, -.023, .017), .0026,
               X, 'e2ae90', '994a32')
        return
    if angel:
        flowing_hair(m, head, c)
        if m.name == 'seraph':
            return
    else:
        for s in SIDES:
            m.vane(head, c+v(-.023, .017, s*.029), c+v(-.058, -.071, s*.032), .023,
                   s*Z, '3e291d', '704a2c', FUR, .53)
    leather = m.name == 'archer'
    closed = m.name in ('crusader', 'radiant-spirit')
    cap = '85452a' if leather else GOLD if angel else STEEL
    mat = CLOTH if leather else METAL
    brim = .077 if leather or closed else .106
    band = GOLD if plate or m.name == 'marksman' else '49291c' if leather else DARK
    start = len(m.xyz)
    m.loft(head, cap, [(c-.007*Y, brim, brim*.91, band),
                       (c-.002*Y, brim, brim*.91),
                       (c+.014*Y, .076, .067, band),
                       (c+.024*Y, .075, .066, band if not leather else cap),
                       (c+.048*Y, .067, .056),
                       (c+.069*Y, .046, .039),
                       (c+.079*Y, .017, .014)], 10, mat)
    for i in range(start, len(m.xyz)):
        p = m.xyz[i]
        p[1] += .017+min(.018, (p[0]-c[0])*.25)
        if closed and i-start < 20:
            p[1] -= .058*max(0, min(1.34, 1-(p[0]-c[0])/.039))
    if closed:
        m.vane(head, c+v(.078, .031), c+v(.045, .096), .012, X, GOLD, EDGE, METAL)
    if angel:
        for s in SIDES:
            for i in range(3):
                m.vane(head, c+v(.038, .016-i*.012, s*.052),
                       c+v(-.071, .091-i*.031, s*.077), .021, s*Z, GOLD, EDGE, METAL)
        swept_plume(m, head, c+v(-.019, .081), True)


def flowing_hair(m, head, c):
    strand = m.bone('Plume', head, c-.054*X)
    m.loft(head, 'c18039', [(c+v(-.034, -.051), .043, .048),
                            (c+v(-.033, .018), .049, .066),
                            (c+v(-.012, .049), .077, .063, 'ecae56'),
                            (c+v(-.01, .077), .051, .045, 'f9d492')], 10, FUR)
    # Locks bend down behind the ears, then brush across the shoulders. Keep
    # their width low near the temples so the frontal view reads as hair.
    for s in SIDES:
        for i in range(4):
            tone = 'f7d38a' if i % 2 else 'd99744'
            rows = [
                (.036-.014*i, .056, .018+i*.009, .019, 'f9dc9d'),
                (-.024, .061-.014*i, .018+i*.015, .034, tone),
                (-.070+.018*i, -.005-.013*i, .022+i*.016, .033, 'bd7531'),
                (-.139+.021*i, -.050-.021*i, .033+i*.015, .037, tone),
                (-.194+.019*i, -.115-.007*i, .045+i*.021, .023, 'e2a35a'),
                (-.235+.013*i, -.156-.025*i, .031+i*.042, .002, tone)]
            m.loft(strand, tone, [(c+v(x, y, z*s), r, r*.78, shade) for x, y, z, r, shade in rows],
                   4, FUR, axis=-X-Y, across=Z)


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
        controls = [
            (0, 0, 0, .026, lo), (-.078, .077, .042, .049, hi),
            (-.185, .091-.017*a, .056, .054, hi),
            (-.291, .019-.024*a, .066, .052, lo),
            (-.334, -.114-.025*a, .054, .044, hi),
            (-.317-.039*a, -.265+.023*a, .038, .025, hi),
            (-.399+.022*a, -.306+.041*a, .047, .002, lo)]
        if crest:
            controls = controls[:-2]+[(-.298+.02*a, -.197, .02, .003, lo)]
        rings = [(root+size*v(x, y-.029*side**2, z*side), r*size, r*size*.48, paint)
                 for x, y, z, r, paint in controls]
        start = len(m.xyz)
        m.loft(tuft, hi, rings, 4, METAL if crest else FUR, -X, Y)
        for j, (center, *_rest) in enumerate(rings):
            angle = (.71, .47, -.18, -.86, -1.42, -1.25, -.59)[j]
            for p in m.xyz[start+4*j:start+4*j+4]:
                d = p[1]-center[1]
                p[0] += d*sin(angle)
                p[1] = center[1]+d*cos(angle)


def great_helm(m, head, steel, trim, plume):
    c = v(.025, 1.06)
    # The visor slopes down at the jaw. Give it a raised central keel, recessed
    # dark sight and rolled lips that hold their shape from the battle camera.
    start = len(m.xyz)
    m.loft(head, steel, [
        (c-.083*Y, .085, .083, BRONZE),
        (c-.077*Y, .086, .083, GOLD),
        (c-.072*Y, .083, .081),
        (c-.004*Y, .089, .078),
        (c, .092, .079, GOLD),
        (c+.002*Y, .088, .078, SHADOW),
        (c+.013*Y, .088, .078, SHADOW),
        (c+.016*Y, .094, .080, GOLD),
        (c+.021*Y, .091, .079),
        (c+.085*Y, .076, .071),
        (c+.089*Y, .077, .072, GOLD),
        (c+.092*Y, .072, .070)], 16, METAL)
    for i in range(start, len(m.xyz)):
        row, side = divmod(i-start, 16)
        p = m.xyz[i]
        if side == 0:
            p[0] += .013
        if row < 3:
            p[1] -= .26*(p[0]-c[0])
        if row in (5, 6) and 3 <= side <= 13:
            m.colours[i] = m.colours[start+16*3]
    for s in SIDES:
        m.tube(head, BRONZE, c+v(.003, .005, s*.076), c+v(.003, .005, s*.083),
               .019, .015, 8, METAL)
        m.sun(head, c+v(.003, .005, s*.084), s*Z, .017)
        for n in range(3):
            for h in range(2):
                p = c+v(.095-.008*n, -.024-.023*h, s*(.012+.012*n))
                m.vane(head, p-.005*Y, p+.005*Y, .0036, X+s*.5*Z, SHADOW, DARK)
    if plume:
        swept_plume(m, head, c+v(-.076, .038), False)


def hood(m, head, chest, cloth, trim):
    # The open rim folds back on itself to form a deep, unlit cavity.
    priest = m.name == 'priest'
    edge = GOLD if priest else 'ae7447'
    border = BLUE if priest else cloth
    dark = '10141c' if priest else '120b09'
    start = len(m.xyz)
    m.loft(head, cloth, [
        (v(-.137, 1.055), .016, .017), (v(-.104, 1.087), .064, .059),
        (v(-.062, 1.068), .113, .089), (v(-.014, 1.062), .133, .114),
        (v(.052, 1.044), .132, .115), (v(.079, 1.036), .126, .105, border),
        (v(.101, 1.032), .117, .101, border), (v(.106, 1.031), .116, .1, edge),
        (v(.102, 1.031), .108, .092, dark), (v(.052, 1.041), .083, .074, dark),
        (v(.012, 1.051), .052, .043, '050404')], 16, axis=X, across=Y)
    for i in range(start, len(m.xyz)):
        row, index = divmod(i-start, 16)
        p = m.xyz[i]
        wave = sin(tau*index/16)
        p[0] += (p[1]-1.04)*(.36 if row > 3 else .11)
        p[1] -= .019*abs(wave)
        p[2] *= 1+.08*cos(index*2.35+row*.45)
    for k in range(2):
        y = .907+.027*k
        m.loft(chest, cloth, [(v(.002, y), .134, .143), (v(.005, y+.018), .152, .147),
                              (v(-.009, y+.041), .13, .126)], 12, axis=v(.28, 1, .14*(-1)**k))
