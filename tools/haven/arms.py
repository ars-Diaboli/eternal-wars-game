"""Haven equipment and its attachment to the combat pose channels."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY, LIGHT,
                  LINEN, MAIL, METAL, PALE, SIDES, SKIN, STEEL, TEAM, WOOD,
                  X, Y, Z, blend, unit, v)


def direction(angle):
    return v(cos(angle), sin(angle))


def shoulder(s):
    return v(0, .88, .164*s)


def equip(m, chest, metal, cloth, plate, monk):
    def sleeve(side, upper, elbow, fore, hand, wrist, open_palm=False, follow=False):
        root = shoulder(side)
        zeal = m.name == 'zealot'
        angel = m.name in ('radiant-spirit', 'seraph')
        flesh = zeal or monk or angel
        gauntlet = SKIN if flesh else metal if plate else BOOT
        glove = METAL if plate and not flesh else CLOTH
        # The forward edge of each cuff travels with its own hand, including on the bowstring.
        arm = SKIN if zeal else cloth if monk else DARK
        shader = CLOTH if monk or zeal else MAIL
        hinge = blend(fore, wrist, .27) if follow else fore
        radius = .084 if zeal or monk else .072
        m.tube(upper, arm, root, elbow, radius, .061, 7, shader, hinge)
        m.oval(hinge, metal if plate else arm, elbow, (.065, .075, .065), 6, METAL if plate else shader)
        if plate:
            hub = root+Z*(.017*side)
            width = .108 if m.name in ('sacred-warrior', 'seraph') else .093
            m.loft(upper, metal, [(hub-.077*Y, width, .095, GOLD),
                                  (hub-.055*Y, width+.006, .101),
                                  (hub+.028*Y, width, .094),
                                  (hub+.079*Y, width*.54, .061)], 8, METAL)
            if angel or m.name == 'sacred-warrior':
                m.sun(upper, hub+.097*side*Z, Z*side, .061)
        else:
            m.oval(upper, arm, root, (.082, .094, .087), 7, shader)
            if not (zeal or monk):
                m.tube(upper, cloth, root, root*.68+elbow*.32, .089, .087, 7)
        arm_colour = metal if plate else LINEN if zeal else arm
        cuff = GOLD if plate or m.name == 'priest' else BELT
        axis = unit(hand-elbow)
        # Keep the second ring at the elbow bound to the articulated forearm.
        join = blend(fore, wrist, .76)
        end = hand*.76+elbow*.24
        r = .1 if monk else .046
        m.loft(fore, arm_colour, [(elbow, .055, .055, arm_colour, hinge),
                                  (elbow*.74+hand*.26, .07, .07, arm_colour, hinge),
                                  (end, r, r, arm_colour, join),
                                  (hand, .041, .041, gauntlet, wrist)], 7,
               METAL if plate else shader, axis, Z)
        m.tube(join, cuff, end-axis*.022, end+axis*.009, r+.007, r+.008, 7, METAL if cuff == GOLD else CLOTH)
        if open_palm:
            m.oval(wrist, SKIN, hand, (.061, .031, .052))
            for i in range(-2, 2):
                base = hand+v(.029, 0, (i+.5)*.021)
                m.tube(wrist, SKIN, base, base+v(.066-abs(i+.5)*.009, .021, i*.004),
                       .013, .009, 4)
            m.tube(wrist, SKIN, hand, hand+v(.036, .044, -.045*side), .022, .012, 5)
        else:
            m.oval(wrist, gauntlet, hand, (.057, .069, .056), 7, glove)
            m.tube(wrist, gauntlet, hand+v(-.015, .034, .032*side),
                   hand+v(.036, .009, .046*side), .017, .014, 5, glove)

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
    elbow = v(.018, .702, .246) if raised else v(-.021, .65, .225)
    hand = v(.189, .882, .284) if raised else v(.21, .583, .242)
    arm = m.bone('UpperArm', chest, shoulder(1), 1)
    fore = m.bone('Elbow', arm, elbow, 1)
    grip = m.bone('Sword', fore, hand, 1)
    sleeve(1, arm, elbow, fore, hand, grip)
    sword(m, grip, hand, direction(1.23 if raised else .16), .825 if seraph else .58,
          GOLD if raised else DARK, flame=seraph)
    free = m.bone('Prayer' if seraph else 'Shield', chest, shoulder(-1), -1)
    elbow = v(.084, .687, -.245)
    hand = v(.349, .769, -.245) if seraph else v(.308, .687, -.177)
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


def shield(m, wrist, hand, kite):
    normal = unit(v(1, 0, .32))
    centre = hand+.081*normal
    across = np.cross(normal, Y)
    m.tube(wrist, BOOT, hand-.053*Y, hand+.053*Y, .024)
    for s in SIDES:
        base = hand+s*.054*Y
        m.tube(wrist, BELT, base, base+.084*normal, .017)
    if kite:
        # The point projects below the wrist. The gold border stays visible on all edges.
        for offset, size, colour, finish in ((0, 1, GOLD, METAL), (.016, .91, BLUE, TEAM), (.029, .81, IVORY, CLOTH)):
            c = centre+normal*offset
            m.loft(wrist, colour, [(c-.405*size*Y, .012, .012), (c-.112*size*Y, .196*size, .029),
                                   (c+.176*size*Y, .239*size, .032), (c+.246*size*Y, .159*size, .028),
                                   (c+.279*size*Y, .037, .017)], 6, finish, Y, across)
        m.sun(wrist, centre+.061*normal+.055*Y, normal, .164)
    else:
        m.tube(wrist, STEEL, centre-.026*normal, centre+.012*normal, .246, .246, 16, METAL)
        m.tube(wrist, WOOD, centre, centre+.023*normal, .229, .225, 16)
        m.tube(wrist, DARK, centre, centre+.052*normal, .095, .082, 10, METAL)
        m.tube(wrist, STEEL, centre+.042*normal, centre+.087*normal, .074, .039, 10, METAL)
        for i in range(8):
            angle = tau*i/8
            p = centre+.209*(cos(angle)*across+sin(angle)*Y)
            m.spike(wrist, STEEL, p+normal*.021, p+normal*.04, .013)


def two_handed(m, chest, sleeve):
    # Angle, butt reach, head socket. The two grips share the rotating haft.
    angle, butt, reach = {
        'pikeman': (1.51, .708, 1.01),
        'guardian': (1.18, .61, .685),
        'zealot': (.98, .264, .504),
        'inquisitor': (1.415, .258, .404),
        'radiant-spirit': (1.31, .586, .739),
        'paladin': (1.57, 0, 0),
        'sacred-warrior': (1.01, 0, 0)
    }[m.name]
    angel = m.name == 'radiant-spirit'
    great = m.name in ('paladin', 'sacred-warrior')
    spear = angel or m.name in ('pikeman', 'guardian')
    kind = 'Greatsword' if great else 'Pike' if spear else 'Polearm'
    # Offset the butt to the rear hand's side so it passes beside the ribs during a thrust.
    pivot = v(.288, .81 if m.name == 'sacred-warrior' else .739, -.126 if spear else .042)
    haft = m.bone(kind, chest, pivot)
    axis = unit(direction(angle)+.23*Z) if spear else direction(angle)
    edge = unit(np.cross(axis, Z))
    for s in SIDES:
        root = shoulder(s)
        elbow = root+v(.169, -.102, -.017) if spear and s > 0 else root+v(.072+s*.026, -.192+.058*s, s*.047)
        hand = pivot+axis*s*(.139 if spear else .081)
        arm = m.bone('Support', chest, root, s)
        fore = m.bone('Forearm', arm, elbow, s)
        wrist = m.bone('Grip', haft, hand, s)
        sleeve(s, arm, elbow, fore, hand, wrist, follow=True)
    if great:
        sword(m, haft, pivot, axis, .88, GOLD if m.name == 'sacred-warrior' else STEEL, great=True)
        return
    base = pivot-axis*butt
    socket = pivot+axis*reach
    trim = DARK if m.name in ('zealot', 'pikeman') else GOLD
    m.tube(haft, IVORY if angel else WOOD, base, socket, .023, .018, 7)
    m.tube(haft, trim, base, base+axis*.072, .031, .026, 7, METAL)
    m.tube(haft, trim, socket-.085*axis, socket+.056*axis, .031, .039, 7, METAL)
    if spear:
        m.vane(haft, socket, socket+.309*axis, .054, Z, GOLD if angel else STEEL, PALE,
               LIGHT if angel else METAL)
        if angel:
            for s in SIDES:
                m.sun(haft, socket+.07*axis+.026*s*Z, Z*s, .148, True)
        if m.name == 'guardian':
            # Splayed cutting edge and a separate back spike identify the halberd.
            m.loft(haft, STEEL, [(socket, .062, .031), (socket+.111*edge, .109, .022),
                                 (socket+.163*edge, .176, .004, PALE)], 4, METAL, edge, axis)
            m.spike(haft, STEEL, socket, socket-.168*edge-.067*axis, .053)
            m.tube(haft, GOLD, socket-axis*.106, socket-axis*.076, .042, .046, 7, METAL)
        if not angel:
            tied = socket-axis*(.142 if m.name == 'guardian' else .081)
            flag = m.bone('Pennon', haft, tied)
            for s in SIDES:
                m.vane(flag, tied+s*.039*axis+.043*edge, tied-.282*edge+(.046*s-.058)*axis,
                       .048, Z, BLUE, BLUE, TEAM, .48)
    elif m.name == 'zealot':
        head = socket+.161*axis
        m.tube(haft, DARK, socket, head, .042, .058, 7, METAL)
        for i in range(7):
            outward = edge*cos(tau*i/7)+Z*sin(tau*i/7)
            m.loft(haft, DARK, [(socket+.081*axis, .084, .016), (socket+.103*axis+.082*outward, .089, .014),
                                (socket+.119*axis+.111*outward, .042, .008, STEEL)], 4, METAL, outward, axis)
        m.spike(haft, STEEL, head, head+.102*axis, .047)
    else:
        def block(c, extent, width, colour):
            across = unit(axis+Z)
            m.loft(haft, colour, [(c-edge*extent, width, width), (c+edge*extent, width, width)],
                   4, METAL, edge, across)
        block(socket, .159, .143, DARK)
        for s in SIDES:
            block(socket+s*.134*edge, .021, .157, GOLD)
            block(socket+s*.174*edge, .024, .17, STEEL)
            m.sun(haft, socket+.105*s*Z, Z*s, .094)
        m.spike(haft, GOLD, socket+.098*axis, socket+.167*axis, .047)


def devotion(m, chest, sleeve):
    priest = m.name == 'priest'
    elbow = v(.174, .688, .167)
    hand = shoulder(0)+direction(-.42)*.48
    prayer = m.bone('Prayer', chest, shoulder(1), 1)
    fore = m.bone('Forearm', prayer, elbow, 1)
    palm = m.bone('Grip', fore, hand, 1)
    sleeve(1, prayer, elbow, fore, hand, palm, open_palm=True)
    if priest:
        link = hand+v(-.048, 0, .029)
        censer = m.bone('Censer', palm, link)
        bowl = link-.211*Y
        for s in SIDES:
            m.tube(censer, GOLD, link, bowl+.054*s*X, .006, n=4, finish=METAL)
        m.loft(censer, GOLD, [(bowl-.101*Y, .016, .016), (bowl-.078*Y, .051, .051, BRONZE),
                              (bowl-.023*Y, .076, .076), (bowl, .074, .074),
                              (bowl+.043*Y, .027, .027)], 8, METAL)
    elbow = v(.074, .646, -.227)
    hand = v(.291, .811, -.199) if priest else v(.177, .812, -.038)
    relic = m.bone('Relic', chest, shoulder(-1), -1)
    fore = m.bone('Forearm', relic, elbow, -1)
    wrist = m.bone('Grip', fore, hand, -1)
    sleeve(-1, relic, elbow, fore, hand, wrist)
    if not priest:
        m.tube(wrist, BELT, hand, hand-.12*Y, .009, n=4)
        m.sun(wrist, hand-.112*Y, X, .051)
        return
    top = hand+.539*Y
    m.tube(wrist, WOOD, hand-.753*Y, top, .024, .018, 7)
    m.tube(wrist, GOLD, top-.094*Y, top+.024*Y, .025, .049, 8, METAL)
    centre = top+.131*Y
    normal = unit(v(.72, 0, 1))
    across = np.cross(normal, Y)
    for i in range(12):
        def radial(j):
            return cos(tau*j/12)*Y + sin(tau*j/12)*across
        p = centre+.133*radial(i)
        m.tube(wrist, GOLD, p, centre+.133*radial(i+1), .019, n=5, finish=METAL)
        m.spike(wrist, GOLD, p, p+(.083 if i % 3 == 0 else .051)*radial(i), .021)
        if i % 3 == 0:
            m.tube(wrist, BRONZE, centre, p, .009, n=4, finish=METAL)
    for s in SIDES:
        m.sun(wrist, centre, s*normal, .073, True)


def ranged(m, chest, sleeve):
    stock = m.name == 'marksman'
    origin = shoulder(0)
    axis = direction(-.32 if stock else -.48)
    up = np.cross(Z, axis)
    bow = m.bone('Stock' if stock else 'Bow', chest, origin)
    centre = origin+axis*(.55 if stock else .54)
    grip = centre-axis*.184-up*.063 if stock else centre
    string = centre-axis*(.31 if stock else .22)
    nock = bow if stock else m.bone('Nock', bow, string)
    left = m.bone('Support', bow, shoulder(-1), -1)
    elbow = (shoulder(-1)+grip)*.5+v(0, -.129 if stock else -.047, -.048)
    fore = m.bone('Forearm', left, elbow, -1)
    wrist = m.bone('Grip', fore, grip, -1)
    sleeve(-1, left, elbow, fore, grip, wrist)
    draw = m.bone('Support' if stock else 'DrawArm', bow if stock else chest, shoulder(1), 1)
    elbow = shoulder(1)+v(.048, -.206, .069)
    rear = string-axis*.027-up*.072 if stock else string+.029*Z
    fore = m.bone('Forearm', draw, elbow, 1)
    wrist = m.bone('Grip', nock, rear, 1)
    sleeve(1, draw, elbow, fore, rear, wrist)
    if stock:
        # Keep the rail clear for the battle projectile, which spawns at the nose.
        m.loft(bow, WOOD, [(origin-.057*up, .073, .038), (origin+.16*axis-.052*up, .048, .032),
                           (centre+.06*axis-.041*up, .034, .036)], 8, CLOTH, axis, up)
        m.tube(bow, STEEL, origin+.158*axis, centre+.061*axis, .016, .017, 5, METAL)
        m.tube(bow, BRONZE, rear, string, .023, .017, 5, METAL)
    else:
        m.tube(bow, BOOT, centre-.067*up, centre+.067*up, .028, n=7)
    for s in SIDES:
        side = s*(Z if stock else up)
        bend = centre+side*(.223 if stock else .286)-axis*.048
        tip = centre+side*(.365 if stock else .548)-axis*.169
        finish, colour = (METAL, STEEL) if stock else (CLOTH, WOOD)
        m.tube(bow, colour, centre, bend, .032 if stock else .023, .021, 6, finish)
        m.tube(bow, colour, bend, tip, .022, .012, 6, finish)
        m.tube(bow, LINEN, tip, string, .005, .005, 4, tip=nock)
        m.tube(bow, BRONZE, tip, tip+(bend-tip)*.106, .016, .017, 5, METAL)
    # The hip quiver stays loaded during release. The airborne arrow belongs to the battle view.
    base = v(-.079, .363, .192)
    lip = base+v(-.173, .221, .028)
    m.tube(0, BELT, base, lip, .052, .069, 7)
    m.tube(0, BRONZE, lip-.017*Y, lip+.011*Y, .076, .075, 7, METAL)
    for i in range(2 if stock else 5):
        d = unit(v(-.66+(i-2)*.142, 1, (i % 2)*.19))
        root = lip+v((i-2)*.019, -.027, .012*(-1)**i)
        tail = root+d*(.154 if stock else .257-.016*i)
        m.tube(0, WOOD, root, tail, .008, n=4)
        m.vane(0, tail-.101*d, tail+.019*d, .025, Z, LINEN, IVORY)
