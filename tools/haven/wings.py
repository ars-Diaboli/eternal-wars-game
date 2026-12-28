"""Three articulated spans with overlapping lesser coverts, secondaries and primaries."""
from skin import CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, PALE, SIDES, Y, blend, unit, v


def wings(m, parent, angel=False):
    folded = m.name == 'griffin'
    amber = m.name == 'radiant-spirit'
    # Shoulder, elbow, wrist, leading tip, trailing tip and inner trailing edge.
    if folded:
        profile = [( .115, .635, .136), (-.065, .733, .257), (-.25, .776, .339),
                   (-.94, .596, .53), (-.64, .341, .326), (-.147, .413, .223)]
        root, middle, pale, dark = '925735', 'b29371', '857e7a', '433e45'
    elif angel:
        if amber:
            profile = [(-.081, .876, .094), (-.27, .98, .316), (-.37, 1.22, .553),
                       (-.85, 1.49, 1.015), (-.98, .745, .751), (-.366, .475, .239)]
            root, middle, pale, dark = 'bf4e19', 'fb962f', 'ffdf72', 'f1751b'
        else:
            profile = [(-.081, .876, .094), (-.267, 1.066, .384), (-.397, 1.419, .657),
                       (-.896, 1.703, 1.29), (-1.117, .732, .854), (-.383, .486, .258)]
            root, middle, pale, dark = 'cd913e', IVORY, 'fffdf3', '95a5bd'
    else:
        profile = [(.115, .635, .136), (-.062, .79, .311), (-.192, 1.003, .465),
                   (-.63, 1.312, .847), (-.854, .598, .672), (-.305, .39, .251)]
        root, middle, pale, dark = 'ad8052', IVORY, PALE, 'a79786'
    for s in SIDES:
        label = 'left' if s < 0 else 'right'
        a, b, c, tip, tail, flank = (v(x, y, z*s) for x, y, z in profile)
        face = unit(v(.18 if folded else .69, .16, s))
        shoulder = m.bone('HaloWing' if angel else 'Wing', parent, a, s)
        if folded:
            shoulder = m.bone('Unfurl', shoulder, a, s)
        elbow = m.bone('Forewing', shoulder, b, s)
        wrist = m.bone('Fan', elbow, c, s)
        feathers = [m.bone('Primary', wrist, c, i, label) for i in (-1, 0, 1)]
        m.tube(shoulder, root, a, b, .068, .064, 7, FUR, blend(shoulder, elbow, .5))
        m.tube(elbow, middle, b, c, .066, .053, 7, FUR, blend(elbow, wrist, .5))
        for i in range(7):
            t = i / 7
            start = a + (b-a)*t + (c-b)*t*t + .054*Y + .042*face
            m.vane(blend(shoulder, elbow, t), start, start+v(-.20, -.115, s*.071),
                   .066, face, middle, pale if i % 2 else root, FUR, .5)
        # Wing membrane fans between the two spans so there is no seam on the upstroke.
        m.loft(shoulder, root, [(a, .052, .057), ((b+flank)/2, .166, .062, middle, elbow),
                               ((c+tail)/2, .122, .036, dark, wrist)], 6, FUR,
               axis=c-a, across=Y)
        breadth = .063 if folded else .109 if angel else .085
        for i in range(9):
            t = i/8
            start = b + (c-b)*(.62+.31*t) - .032*face
            end = tail + (tip-tail)*t
            end += v(-.08, .04, s*.07)*(4*t*(1-t))
            finish = GOLD if not angel and not folded and i % 3 == 2 else dark if folded else pale
            m.vane(feathers[i//3], start, end, breadth, face, dark if i % 2 else middle,
                   finish, CLOTH, .33-t*.5)
            if amber:
                m.vane(feathers[i//3], start, .22*start+.78*end, .013, face,
                       GOLD, EDGE, LIGHT, .28)
        for i in range(8):
            t = i/7
            start = a + (b-a)*t + (c-b)*t*t*.79
            end = flank+(tail-flank)*t - Y*(.082*4*t*(1-t))
            m.vane(blend(shoulder, elbow, t), start, end, breadth, face, root, pale if i % 2 else dark,
                   FUR, .27)
        # Scalloped upper and lower surfaces of the joint, covering the primary shafts.
        for f in (face, -face):
            for i in range(8):
                t = i/7
                start = a+(b-a)*t + (c-b)*t*t*.94 + f*.038
                below = flank+(tail-flank)*t + (tip-tail)*t**3*.61
                end = .45*start+.55*below+f*.032
                m.vane(blend(shoulder, elbow, t), start+.043*Y, end, breadth*.83, f,
                       middle if i % 2 else root, pale if i > 2 else middle, FUR, .32)
