"""Haven equipment and its attachment to the combat pose channels."""
from math import cos, sin, tau

import numpy as np

import armoury
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY, LIGHT,
                  LINEN, MAIL, METAL, PALE, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, blend, unit, v)


def direction(angle):
    return v(cos(angle), sin(angle))


def shoulder(s):
    return v(0, .88, .164*s)


TIMBER, LEATHER = 6, 7


def socket(side):
    # The academy and dungeon workshops still share the broader shoulder().
    return v(0, .88, .133*side)


def hand_mesh(m, wrist, p, side, grip, plated, palm):
    skin = 'ab7255' if not plated else '939499'
    finish = METAL if plated else CLOTH
    if palm:
        axis = unit(v(.72, .24, .69*side)) if m.name == 'seraph' else direction(.21)
        across = np.cross(axis, Y)
        m.loft(wrist, skin, [(p-.041*axis, .023, .017), (p, .032, .018),
                             (p+.029*axis, .034, .012)], 6, finish, axis, across)
        for i, length in enumerate((.051, .059, .054, .041)):
            a = p+.019*axis+(i-1.5)*.015*across*side
            m.tube(wrist, skin, a, a+length*axis+.011*Y+(i-1.5)*.005*across*side, .009, .006, 4)
        m.tube(wrist, skin, p, p-.044*across*side+.028*Y+.017*axis, .016, .009, 5)
    else:
        out = side*Z
        f = unit(np.cross(grip, out))*side
        m.loft(wrist, skin, [(p-.045*grip, .023, .022), (p-.011*grip, .033, .031),
                             (p+.034*grip, .030, .032)], 6, finish, grip, f)
        # Knuckles wrap across the shaft. A contrasting thumb crosses the fist.
        for i in range(4):
            q = p+grip*(.026-i*.017)+f*.023
            m.tube(wrist, skin, q+.023*out, q+.013*f-.015*out, .012, .008, 4, finish)
        m.tube(wrist, skin, p+.028*grip-.021*f+.02*out, p+.017*grip+.026*f+.029*out,
               .016, .009, 4, finish)


def equip(m, chest, metal, cloth, plate, monk):
    def sleeve(side, upper, elbow, fore, hand, wrist, open_palm=False, follow=False, grip=Y):
        begin = len(m.xyz)
        root = socket(side)
        if m.detail:
            return armoury.sleeve(m, root, side, upper, elbow, fore, hand, wrist,
                                  grip, metal, cloth, plate, monk, open_palm, follow)
        zeal = m.name == 'zealot'
        angel = m.name in ('radiant-spirit', 'seraph')
        flesh = zeal or (m.name == 'seraph')
        arm = SKIN if flesh else cloth if monk else DARK
        shader = CLOTH if monk or flesh else MAIL
        hinge = blend(fore, wrist, .27) if follow else fore
        limb, axis = unit(elbow-root), unit(hand-elbow)
        join = blend(fore, wrist, .76)
        end = hand-.052*axis
        trim = GOLD if plate else BRONZE
        if monk:
            # Drop the lower edge of the bell sleeve vertically, independent of the forearm.
            n = 12 if m.name == 'monk' else 11
            m.loft(upper, cloth, [(root-.044*limb, .055, .061), (root+.054*limb, .082, .084),
                                  (elbow, .084, .074, cloth, hinge)], n, CLOTH, limb, Z, .1)
            start = len(m.xyz)
            fall = unit(axis-Y*axis[1])
            trim = GOLD if m.name == 'priest' else BELT
            lining = BLUE if m.name == 'priest' else BOOT
            cuff = end-(.151 if side < 0 else .109)*Y
            m.loft(fore, cloth, [(elbow-.046*fall-.015*Y, .066, .097, cloth, hinge),
                                  (elbow-.082*Y, .081, .173, cloth, hinge),
                                  (elbow*.65+hand*.35-.108*Y, .094, .191, cloth, hinge),
                                  (cuff-.033*axis, .095, .217, cloth, join),
                                  (cuff, .091, .218, trim, join),
                                  (cuff+.003*axis, .079, .204, lining, join),
                                  (cuff-.049*axis, .067, .166, BOOT, join)],
                   n, CLOTH, fall, np.cross(Y, fall), .12)
            # Pull the underside back so the sleeve falls in an asymmetric sweep.
            for i in range(start, len(m.xyz)):
                below = max(0, end[1]-.06-m.xyz[i][1])
                m.xyz[i][0] -= below*.42
                m.xyz[i][1] += .041*sin(tau*(i-start)/n)*min(1, below*6)
                m.colours[i] *= .83+.20*cos(3*tau*(i-start)/n)
            m.tube(join, SKIN, end-.067*axis, hand, .032, .023, tip=wrist)
        else:
            width = .064 if zeal else .057
            m.loft(upper, arm, [(root-.049*limb, .038, .042),
                                (root+.011*limb, width, width+.005),
                                (root*.57+elbow*.43, width-.008, width-.008),
                                (root*.36+elbow*.64+.006*X, width-.008, width+.003),
                                (elbow, .041, .039, arm, hinge)], 7, shader, limb, Z)
            if plate:
                # The pauldron follows the angle of the humerus in every pose.
                hub = root+Z*(.017*side)
                great = m.name in ('sacred-warrior','paladin')
                n = 12 if great else 9 if angel else 8
                rings = [(hub-.078*limb, .031, .037, STEEL), (hub-.043*limb, .079, .082),
                         (hub+.013*limb, .093, .097), (hub+.022*limb, .096, .101, trim),
                         (hub+.027*limb, .079, .081, DARK), (hub+.066*limb, .084, .087),
                         (hub+.074*limb, .085, .089, trim)]
                if great or angel or m.name == 'guardian':
                    rings.extend([(hub+.079*limb, .067, .070, DARK),
                                  (hub+.113*limb, .074, .077),
                                  (hub+.121*limb, .075, .078, trim)])
                start = len(m.xyz)
                m.loft(upper, metal, rings, n, METAL, limb, Z)
                # Scallop the overlap where a tall plate would bite into the armpit.
                for i, p in enumerate(m.xyz[start:]):
                    outside = side*cos(tau*i/n)
                    p += limb*(.024*outside+.022*min(0, outside))
                if great or m.name == 'crusader':
                    # Attach the boss to the lip even on the raised sword arm.
                    front = unit(X-limb*limb[0])
                    m.sun(upper, hub+.093*front+.017*limb, front, .036, rays=6)
                if not (angel or m.name == 'crusader'):
                    # The gilded edge turns under into a dark, overlapping rerebrace.
                    low = root+.147*limb
                    m.loft(upper, metal, [(low-.064*limb, .055, .055, DARK),
                                          (low-.051*limb, .062, .065, trim),
                                          (low, .06, .061, STEEL)], 7, METAL, limb, Z)
            elif m.name == 'marksman':
                m.loft(upper, cloth, [(root-.055*limb, .049, .046), (root+.026*limb, .069, .068),
                                      (root+.068*limb, .069, .063, BLUE)], 7, CLOTH, limb, Z)
            if plate:
                # Fitted couter covers the mail gap through a full elbow bend.
                m.loft(hinge, metal, [(elbow-.054*limb, .052, .053, BRONZE),
                                      (elbow-.044*limb, .058, .057),
                                      (elbow+.013*limb, .055, .058),
                                      (elbow+.049*limb, .026, .027, DARK)], 7, METAL, limb, Z)
            else:
                m.oval(hinge, arm, elbow, (.045, .052, .045), 6, shader)
            bow_arm = m.name == 'marksman' or (m.name == 'archer' and side < 0)
            bracer = metal if plate else LINEN if zeal else BELT if bow_arm else DARK
            finish = METAL if plate else CLOTH if zeal else LEATHER if bracer == BELT else MAIL
            m.loft(fore, bracer, [(elbow, .039, .04, arm, hinge),
                                   (elbow*.76+hand*.24, .049, .05, BRONZE if plate else arm, hinge),
                                   (elbow*.67+hand*.33, .052, .051),
                                   (end, .035, .032, metal if plate else bracer, join),
                                   (hand, .022, .022, bracer, wrist)], 7, finish, axis, Z)
            if plate:
                m.tube(join, trim, end-axis*.005, end+axis*.003, .037, .039, 6, METAL)
                if great:
                    m.vane(hinge, elbow+.058*side*Z-.051*limb, elbow+.064*side*Z+.071*limb,
                           .035, side*Z, DARK, GOLD, METAL, .21)
            if bow_arm:
                m.tube(join, BOOT, end-axis*.022, end-axis*.01, .04, .039, 6, LEATHER)
            if zeal:
                for t in (.36, .51, .64, .77):
                    q = elbow*(1-t)+hand*t
                    r = .061-.031*t
                    m.tube(blend(fore, wrist, t), LINEN, q-axis*.012, q+axis*.012, r+.004, r, 7)
        # Wrap alternating rows of rings around the long axis of each sleeve.
        # Distances in bind space keep the weave from swimming during a draw.
        for i in range(begin, len(m.xyz)):
            if m.finish[i][0] != MAIL:
                continue
            p = m.xyz[i]
            lower = m.bones[i][0] == fore
            d, q = (axis, p-elbow) if lower else (limb, p-root)
            across = unit(np.cross(d, Z if abs(d[2]) < .88 else X))
            m.finish[i] = (MAIL, np.dot(q, across), np.dot(q, d))
        hand_mesh(m, wrist, hand, side, grip, plate and not angel, open_palm)

    if m.name in ('archer', 'marksman'):
        ranged(m, chest, sleeve)
    elif monk:
        devotion(m, chest, sleeve)
    elif m.name in ('footman', 'crusader', 'seraph'):
        duelist(m, chest, sleeve)
    else:
        two_handed(m, chest, sleeve)


def duelist(m, chest, sleeve):
    seraph = m.name == 'seraph'
    raised = m.name != 'footman'
    if seraph:
        elbow, hand, angle = v(.015, .717, .295), v(.124, .79, .508), 1.18
    elif raised:
        elbow, hand, angle = v(-.034, .895, .344), v(.093, 1.062, .397), .486
    else:
        elbow, hand, angle = v(-.067, .678, .192), v(-.084, .488, .263), -.33
    arm = m.bone('UpperArm', chest, socket(1), 1)
    fore = m.bone('Elbow', arm, elbow, 1)
    grip = m.bone('Sword', fore, hand, 1)
    axis = direction(angle)
    sleeve(1, arm, elbow, fore, hand, grip, grip=axis)
    blade = len(m.xyz)
    haven_blade(m, grip, hand, axis, .673 if seraph else .533 if raised else .483,
                GOLD if raised else DARK, flame=seraph)
    if seraph:
        # Turn the flame across the open palm instead of sighting down its edge.
        for i in range(blade, len(m.xyz)):
            x, y, z = m.xyz[i] - hand
            m.xyz[i] = hand + v(.6*x+.8*z, y, -.8*x+.6*z)
    free = m.bone('Prayer' if seraph else 'Shield', chest, socket(-1), -1)
    elbow = v(.021, .742, -.317) if seraph else v(.062, .683, -.206)
    hand = v(.158, .829, -.517) if seraph else v(.267, .695, -.129)
    fore = m.bone('Forearm', free, elbow, -1)
    wrist = m.bone('Grip', fore, hand, -1)
    sleeve(-1, free, elbow, fore, hand, wrist, open_palm=seraph)
    if not seraph:
        shield(m, wrist, hand, raised)


def sword(m, grip, hand, axis, length, trim, great=False, flame=False):
    edge = np.cross(Z, axis)
    guard = hand+(.18 if great else .091)*axis
    pommel = hand-(.183 if great else .107)*axis
    width = .058 if great or flame else .039
    reach = .204 if great or flame else .126
    m.tube(grip, BELT, pommel, guard, .021, .024, 7)
    m.oval(grip, trim, pommel, (.038, .044, .038), 6, METAL)
    m.loft(grip, PALE, [(guard, width, .017, STEEL),
                        (guard+axis*.135, width, .02),
                        (guard+axis*length*.82, width*.67, .012),
                        (guard+axis*length, .001, .002)], 4, METAL, axis, edge)
    for s in SIDES:
        horn = guard+s*edge*reach
        m.tube(grip, trim, guard, horn, .029, .019, 6, METAL)
        if great or flame:
            m.spike(grip, trim, horn, horn+axis*.078+edge*s*.022, .028)
            m.sun(grip, guard+Z*s*.028, Z*s, .063, flame)
        if great:
            lug = guard+axis*.171
            m.spike(grip, trim, lug, lug+axis*.063+s*edge*.116, .042)
        if flame:
            for i in range(6):
                root = guard+axis*(.051+.095*i)+s*edge*.032
                tip = root+axis*(.223-.009*i)+s*edge*(.031+.037*(i % 2))
                m.vane(grip, root, tip, .042, s*Z, 'ff8a23', EDGE, LIGHT, .39)


def haven_blade(m, grip, hand, axis, length, trim, great=False, flame=False):
    if m.detail:
        return armoury.blade(m, grip, hand, axis, length, trim, great, flame)
    edge = np.cross(Z, axis)
    guard = hand+(.154 if great else .082)*axis
    pommel = hand-(.212 if great else .102)*axis
    width = .042 if great else .031 if flame else .023
    reach = .133 if great else .116 if flame else .088
    m.tube(grip, BELT, pommel, guard, .016, .018, 6, LEATHER)
    m.oval(grip, trim, pommel, (.032, .041, .032), 6, METAL)
    # A ridged blade catches light on both bevels even at the battle camera's far stop.
    m.loft(grip, PALE, [(guard, width, .011, STEEL), (guard+axis*.066, width, .012),
                        (guard+axis*length*.8, width*.64, .008),
                        (guard+axis*length, .001, .001, EDGE if flame else PALE)],
           4, LIGHT if flame else METAL, axis, edge)
    rings = []
    for t in (-1, -.88, 0, .88, 1):
        p = guard+edge*reach*t
        if flame or great:
            p += axis*.016*abs(t)
        r = .02 if abs(t) == 1 or t == 0 else .012
        rings.append((p, r, r*.8))
    m.loft(grip, trim, rings, 6, METAL, edge, axis)
    if great or flame:
        for s in SIDES:
            m.sun(grip, guard+Z*s*.014, Z*s, .044, flame, 6)
            if great:
                for t in (.103, .197):
                    lug = guard+axis*t
                    m.spike(grip, trim, lug, lug-.035*axis+s*edge*.069, .026)
            else:
                for i in range(5):
                    root = guard+axis*(.041+.099*i)+s*edge*.016
                    tip = root+axis*(.16-.003*i)+s*edge*(.013+.011*(i % 2))
                    m.vane(grip, root, tip, .018, s*Z, 'ff8a23', EDGE, LIGHT, .33)


def shield(m, wrist, hand, kite):
    if m.detail:
        return armoury.shield(m, wrist, hand, kite)
    normal = unit(v(1, .035, -.122))
    centre = hand+.077*normal
    right = np.cross(Y, normal)
    for s in SIDES:
        base = hand+s*.039*Y
        m.tube(wrist, BELT, base, base+.073*normal, .014, n=5, finish=LEATHER)
    if kite:
        half = [(.013, 0), (.32, .125), (.49, .23), (.5, .31),
                (.42, .56), (.24, .78), (.008, 1)]
        outline = [(x, y) for x, y in reversed(half)]+[(-x, y) for x, y in half]
        width, depth = .469, .715
        centre -= .039*Y
    else:
        outline = [(.5*cos(tau*i/20), .5-.5*sin(tau*i/20)) for i in range(20)]
        width = depth = .399
    n = len(outline)
    rim = GOLD if kite else STEEL
    # The shield bends around the wielder. The rim wraps both faces with a raised lip.
    start = len(m.xyz)
    for k, (scale, offset, paint) in enumerate(((1, -.021, DARK), (1, .007, rim),
                                                (.94, .012, rim), (.932, .005, BRONZE))):
        for x, y in outline:
            p = centre+scale*(width*x*right+depth*(.5-y)*Y)
            m.point(wrist, p+normal*(offset-(.137*x*x if kite else 0)), paint, METAL)
        if k:
            m.join(start+n*(k-1), n)
    rear = m.point(wrist, centre-.022*normal, BOOT, METAL)
    face = m.point(wrist, centre+.005*normal, 'ffffff', CLOTH)
    code = 9 if kite else 8
    m.finish[face] = (code, .5, .5)
    for i, (x, y) in enumerate(outline):
        p = m.xyz[start+n*3+i]
        j = m.point(wrist, p, 'ffffff', CLOTH)
        m.finish[j] = (code, x+.5, y)
        nxt = (i+1) % n
        m.tris.extend([(face, j, face+1+nxt), (rear, start+nxt, start+i)])
    if not kite:
        m.loft(wrist, STEEL, [(centre, .069, .069, DARK), (centre+.018*normal, .061, .061),
                              (centre+.048*normal, .037, .037), (centre+.056*normal, .013, .013)],
               9, METAL, normal, Y)
        # Rivets sit directly over the median of each segment of the bent iron rim.
        for i in range(n):
            p = (m.xyz[start+n+i]+m.xyz[start+2*n+(i+1)%n])*.5
            m.spike(wrist, 'b1a089', p, p+normal*.005, .005, n=4)


def halberd_head(m, haft, top, axis, edge):
    # One continuous crescent. Each section runs from the concave back to the
    # polished cutting edge, narrowing to a horn above and below the socket.
    normal = np.cross(axis, edge)
    start = len(m.xyz)
    for y, inner, outer, depth in (
            (-.163, .069, .074, .002), (-.123, .091, .137, .008),
            (-.063, .070, .172, .012), (-.030, .006, .181, .016),
            ( .028, .006, .180, .016), ( .057, .065, .171, .012),
            ( .106, .075, .132, .008), ( .140, .039, .044, .002)):
        center = top + y*axis
        for t, z, colour in ((0, 0, STEEL), (.16, 1, DARK), (.85, .58, STEEL),
                             (1, 0, PALE), (.85, -.58, STEEL), (.16, -1, DARK)):
            m.point(haft, center + (inner + t*(outer-inner))*edge + z*depth*normal, colour, METAL)
        if len(m.xyz) > start+6:
            m.join(len(m.xyz)-12, 6)
    end = len(m.xyz)-6
    for i in range(1, 5):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])
    # Swept rear hook opposite the blade.
    m.loft(haft, STEEL, [(top, .028, .018), (top-.066*edge+.009*axis, .023, .012),
                         (top-.124*edge-.052*axis, .002, .002, PALE)], 4, METAL, -edge, axis)
    m.tube(haft, GOLD, top-axis*.073, top-axis*.056, .031, .031, 7, METAL)


def two_handed(m, chest, sleeve):
    # Near hand is the lower grip. The common pivot keeps both fists attached on impact.
    angle, butt, reach = {
        'pikeman': (1.55, .773, .6104),
        'guardian': (1.285, .725, .6357),
        'zealot': (.965, .465, .282),
        'inquisitor': (1.122, .391, .33),
        'radiant-spirit': (1.482, .744, .31),
        'paladin': (1.57, 0, 0),
        'sacred-warrior': (.999, 0, 0)
    }[m.name]
    angel = m.name == 'radiant-spirit'
    great = m.name in ('paladin', 'sacred-warrior')
    spear = angel or m.name in ('pikeman', 'guardian')
    kind = 'Greatsword' if great else 'Pike' if spear else 'Polearm'
    pivot = {'radiant-spirit': v(.282, .811, -.289), 'paladin': v(.251, .846),
             'sacred-warrior': v(.255, .801), 'pikeman': v(.196, .777),
             'guardian': v(.235, .703), 'zealot': v(.229, .637),
             'inquisitor': v(.224, .668)}[m.name]
    haft = m.bone(kind, chest, pivot)
    axis = unit(direction(angle)-(.025 if spear else .19)*Z)
    edge = unit(np.cross(axis, Z))
    for s in SIDES:
        root = socket(s)
        if angel:
            hand = v(-.014, .489, .328) if s > 0 else pivot
            elbow = v(-.039, .681, .275) if s > 0 else v(.054, .665, -.233)
        else:
            hand = pivot-axis*s*(.071 if great else .062 if m.name == 'pikeman' else .128)
            elbow = v(.064, .679, .194) if great else v(-.026, .662, .176)
            if s < 0:
                elbow = v(.153, .739, -.206)
            elif m.name == 'zealot':
                elbow = v(-.088, .674, .215)
        arm = m.bone('Support', chest, root, s)
        fore = m.bone('Forearm', arm, elbow, s)
        holds = not (angel and s > 0)
        wrist = m.bone('Grip', haft if holds else fore, hand, s)
        sleeve(s, arm, elbow, fore, hand, wrist, follow=holds, grip=axis)
    if great:
        haven_blade(m, haft, pivot, axis, .746, GOLD if m.name == 'sacred-warrior' else STEEL, great=True)
        return
    base = pivot-axis*butt
    top = pivot+axis*reach
    trim = BRONZE if m.name in ('zealot', 'pikeman') else GOLD
    if m.detail:
        flag = m.bone('Pennon', haft, top-axis*.083) if spear and not angel else None
        return armoury.polearm(m, haft, base, top, axis, edge, trim, flag)
    m.tube(haft, GOLD if angel else WOOD, base, top, .017, .015, 8, METAL if angel else TIMBER)
    m.tube(haft, trim, base, base+axis*.041, .023, .02, 7, METAL)
    m.tube(haft, trim, top-.068*axis, top+.047*axis, .023, .026, 7, METAL)
    if spear:
        m.vane(haft, top, top+(.248 if angel else .201)*axis, .033, Z, GOLD if angel else STEEL, PALE, METAL)
        if angel:
            for s in SIDES:
                m.sun(haft, top+.027*axis+.026*s*Z, Z*s, .121, True)
            m.spike(haft, GOLD, base, base-.065*axis, .024)
        elif m.name == 'guardian':
            halberd_head(m, haft, top, axis, edge)
        if not angel:
            tied = top-axis*.083
            flag = m.bone('Pennon', haft, tied)
            for s in SIDES:
                m.vane(flag, tied+s*.012*axis, tied-.136*edge+(.019*s-.082)*axis,
                       .013, Z, BLUE, BLUE, TEAM, .48)
    elif m.name == 'zealot':
        head = top+.111*axis
        m.tube(haft, DARK, top, head, .032, .027, 7, METAL)
        for i in range(7):
            outward = edge*cos(tau*i/7)+Z*sin(tau*i/7)
            m.loft(haft, DARK, [(top+.053*axis, .057, .013), (top+.061*axis+.042*outward, .049, .008),
                                (top+.067*axis+.069*outward, .021, .003, STEEL)], 4, METAL, outward, axis)
        m.spike(haft, STEEL, head, head+.023*axis, .021)
    else:
        def block(c, extent, width, colour):
            across = unit(axis+Z)
            m.loft(haft, colour, [(c-edge*extent, width, width), (c+edge*extent, width, width)],
                   4, METAL, edge, across)
        block(top, .102, .084, DARK)
        for s in SIDES:
            block(top+s*.095*edge, .007, .087, GOLD)
            block(top+s*.108*edge, .007, .077, STEEL)
            m.sun(haft, top+.0595*s*Z, Z*s, .048)
            m.tube(haft, BRONZE, top+.059*axis*s-.1*edge, top+.059*axis*s+.1*edge, .005, n=5, finish=METAL)


def devotion(m, chest, sleeve):
    priest = m.name == 'priest'
    elbow = v(.121, .727, -.252)
    hand = v(.331, .798, -.287)
    prayer = m.bone('Prayer', chest, socket(-1), -1)
    fore = m.bone('Forearm', prayer, elbow, -1)
    palm = m.bone('Grip', fore, hand, -1)
    sleeve(-1, prayer, elbow, fore, hand, palm, open_palm=True)
    if priest:
        link = hand+v(-.034, 0, -.024)
        censer = m.bone('Censer', palm, link)
        bowl = link-.197*Y
        if m.detail:
            armoury.thurible(m, censer, link, bowl)
        else:
            for s in SIDES:
                m.tube(censer, GOLD, link, bowl+.042*s*X, .003, n=4, finish=METAL)
            m.loft(censer, GOLD, [(bowl-.079*Y, .011, .011), (bowl-.063*Y, .037, .037, BRONZE),
                                  (bowl-.021*Y, .048, .048), (bowl, .046, .046),
                                  (bowl+.047*Y, .014, .014)], 8, METAL)
    elbow = v(-.039, .671, .267) if priest else v(.024, .67, .216)
    hand = v(.079, .796, .371) if priest else v(.135, .797, .045)
    relic = m.bone('Relic', chest, socket(1), 1)
    fore = m.bone('Forearm', relic, elbow, 1)
    wrist = m.bone('Grip', fore, hand, 1)
    sleeve(1, relic, elbow, fore, hand, wrist)
    if m.detail:
        return armoury.relic(m, wrist, hand, priest)
    if not priest:
        m.tube(wrist, BELT, hand, hand+.042*Y, .007, n=4, finish=LEATHER)
        m.sun(wrist, hand+.047*Y, X, .047)
        return
    top = hand+.172*Y
    m.tube(wrist, WOOD, hand-.745*Y, top, .016, .013, 8, TIMBER)
    for h in (.06, .466, .637, .745):
        m.tube(wrist, GOLD, top-(h+.025)*Y, top-h*Y, .023, .025, 7, METAL)
    m.tube(wrist, GOLD, top-.026*Y, top+.033*Y, .024, .031, 8, METAL)
    centre = top+.111*Y
    normal = unit(v(.72, 0, 1))
    across = np.cross(normal, Y)
    first = len(m.xyz)
    for i in range(16):
        d = cos(tau*i/16)*Y + sin(tau*i/16)*across
        p = centre+.083*d
        for k in range(5):
            m.point(wrist, p+.014*(d*cos(tau*k/5)+normal*sin(tau*k/5)), GOLD, METAL)
        for k in range(5):
            a = first+i*5+k
            b = first+i*5+(k+1)%5
            m.tris.extend([(a, (a-first+5)%80+first, b), (b, (a-first+5)%80+first, (b-first+5)%80+first)])
    for d in (Y, -Y, across, -across):
        m.tube(wrist, GOLD, centre, centre+.09*d, .015, n=5, finish=METAL)
        m.spike(wrist, GOLD, centre+.083*d, centre+.125*d, .023)
    m.oval(wrist, GOLD, centre, (.032, .032, .032), 7, METAL)


def ranged(m, chest, sleeve):
    stock = m.name == 'marksman'
    origin = socket(0)
    axis = direction(-.32 if stock else -.48)
    up = np.cross(Z, axis)
    bow = m.bone('Stock' if stock else 'Bow', chest, origin)
    centre = origin+axis*(.55 if stock else .54)
    grip = centre-axis*.184-up*.063 if stock else centre
    string = centre-axis*(.31 if stock else .22)
    nock = bow if stock else m.bone('Nock', bow, string)
    left = m.bone('Support', bow, socket(-1), -1)
    elbow = (socket(-1)+grip)*.5+v(0, -.129 if stock else -.047, -.048)
    fore = m.bone('Forearm', left, elbow, -1)
    wrist = m.bone('Grip', fore, grip, -1)
    sleeve(-1, left, elbow, fore, grip, wrist, grip=up)
    draw = m.bone('Support' if stock else 'DrawArm', bow if stock else chest, socket(1), 1)
    elbow = socket(1)+v(.048, -.206, .069)
    rear = string-axis*.027-up*.072 if stock else string+.029*Z
    fore = m.bone('Forearm', draw, elbow, 1)
    wrist = m.bone('Grip', nock, rear, 1)
    sleeve(1, draw, elbow, fore, rear, wrist, grip=up)
    if m.detail:
        return armoury.bow(m, bow, nock, origin, centre, string, axis, up, rear, stock)
    if stock:
        # Keep the rail clear for the battle projectile, which spawns at the nose.
        m.loft(bow, WOOD, [(origin-.057*up, .073, .038), (origin+.16*axis-.052*up, .048, .032),
                           (centre+.06*axis-.041*up, .034, .036)], 8, TIMBER, axis, up)
        m.tube(bow, STEEL, origin+.158*axis, centre+.061*axis, .016, .017, 5, METAL)
        m.tube(bow, BRONZE, rear, string, .023, .017, 5, METAL)
    else:
        m.tube(bow, BOOT, centre-.067*up, centre+.067*up, .019, n=7, finish=LEATHER)
    for s in SIDES:
        side = s*(Z if stock else up)
        bend = centre+side*(.223 if stock else .286)-axis*.048
        tip = centre+side*(.365 if stock else .548)-axis*.169
        finish, colour = (METAL, STEEL) if stock else (TIMBER, WOOD)
        # A continuous curved stave keeps the string taut without a hinged silhouette.
        rings = []
        for i in range(8):
            t = i/7
            p = centre+(tip-centre)*t+axis*(.169*t*(1-t))
            rings.append((p, .014-.007*t*t, .022-.014*t))
        m.loft(bow, colour, rings, 6, finish, side, axis)
        m.tube(bow, LINEN, tip, string, .003, .003, 4, tip=nock)
        m.tube(bow, BRONZE, tip, tip+(bend-tip)*.106, .01, .011, 5, METAL)
    # The hip quiver stays loaded during release. The airborne arrow belongs to the battle view.
    base = v(-.072, .451, .139)
    lip = base+v(-.087, .188, .028)
    m.tube(0, BELT, base, lip, .042, .049, 7, LEATHER)
    m.tube(0, BRONZE, lip-.017*Y, lip+.011*Y, .055, .056, 7, METAL)
    for i in range(2 if stock else 5):
        d = unit(v(-.46+(i-2)*.109, 1, (i % 2)*.19))
        root = lip+v((i-2)*.019, -.027, .012*(-1)**i)
        tail = root+d*(.106 if stock else .132-.005*i)
        m.tube(0, WOOD, root, tail, .005, n=4, finish=TIMBER)
        m.vane(0, tail-.068*d, tail+.012*d, .014, Z, LINEN, IVORY)
