"""Haven field dress, plate harness, vestments and the two winged orders."""
from math import cos, pi, sin

from haven_heads import FLESH, face, great_helm, hood
from harness import leggings, lame, girdle, sunburst, breast, fit_torso
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY,
                  LINEN, MAIL, METAL, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  X, Y, Z, Skin, blend, v)
from arms import LEATHER, equip
from wings import wings


def infantry(name, detail=False):
    great = name in ('paladin', 'sacred-warrior')
    angel = name in ('radiant-spirit', 'seraph')
    monk = name in ('monk', 'priest')
    field = name in ('footman', 'pikeman', 'archer')
    zeal = name == 'zealot'
    plate = not (monk or field or zeal or name == 'marksman')
    gold = name == 'sacred-warrior' or angel
    m = Skin(name, 1.8 if angel else 1.65 if great else 1.5, detail)
    chest = m.bone('Spine', 0, v(0, .56))
    offset = v(.019, -.045) if zeal else v(0, 0) if monk or great else v(.009, -.024)
    neck = m.bone('Skull', chest, v(.012, .956)+offset)
    cloth = {'monk': '714126', 'zealot': 'bc976d', 'archer': 'be9f78',
             'pikeman': 'c2a581', 'priest': 'f8e6bf'}.get(name, 'baa181' if field else 'ecdab3')
    metal = 'cdc3af' if angel else 'a8adb3' if plate else DARK
    trim = GOLD if gold or not (field or zeal or name == 'monk') else BELT
    legs = {s: stance(m, s, plate, metal, angel, great, monk) for s in SIDES}
    clothing = len(m.xyz)
    skirt(m, cloth, field, zeal, monk, plate, legs, angel, great)
    torso(m, chest, metal, cloth, field, zeal, monk, plate, angel, great)
    if detail:
        fit_torso(m, clothing, angel, great, monk, zeal)
    if monk:
        hood(m, neck, chest, cloth, trim)
    elif great:
        great_helm(m, neck, metal, trim, gold)
    else:
        # Seat the skull in the collar, with the zealot leaning into his weapon.
        first, joints = len(m.xyz), len(m.joints)
        face(m, neck, angel, plate, trim)
        for i in range(first, len(m.xyz)):
            m.xyz[i] = m.xyz[i]+offset
        for i in range(joints, len(m.joints)):
            joint, parent, pivot = m.joints[i]
            m.joints[i] = joint, parent, pivot+offset
    if angel:
        wings(m, chest, True)
    equip(m, chest, metal, cloth, plate, monk)
    # Shift the weight over the supporting foot. Move the whole upper body,
    # including the grips and all their pivots, by the same amount.
    shift = {'crusader': .036, 'guardian': .022, 'sacred-warrior': .049,
             'zealot': .063, 'monk': .018, 'seraph': -.031, 'radiant-spirit': -.022}.get(name, 0)
    if shift:
        torso_joints = {chest}
        for i, (joint, parent, pivot) in enumerate(m.joints):
            if parent in torso_joints:
                torso_joints.add(i)
            if i in torso_joints:
                m.joints[i] = joint, parent, pivot+shift*X
        for i, weights in enumerate(m.bones):
            balance = sum(w for j, w in zip(weights, m.weights[i]) if j in torso_joints)
            if chest in weights:
                balance *= min(1, max(0, (m.xyz[i][1]-.59)/.13))
            m.xyz[i] = m.xyz[i]+balance*shift*X
    return m


def boot(m, s, plate, steel, trim, angel, great, monk):
    """The Sylvan workshop still uses the original stride and proportions."""
    hip = v(0, .493, s*.063)
    stride = .054 if angel or monk else .11 if great or m.name in ('zealot', 'crusader') else .084
    knee = v(.027+s*stride*.50, .284, s*.071)
    ankle = v(s*stride-.019, .074 + (.074 if angel and s < 0 else 0), s*(.12 if great else .098))
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    m.tube(thigh, DARK if plate else '574538', hip, knee, .059, .048, 7)
    m.loft(shin, steel if plate else BOOT, [
        (ankle-.029*Y, .043, .048), (ankle+.049*Y, .043, .044),
        (ankle*.35+knee*.65, .063, .056), (knee, .055, .052)], 7, METAL if plate else CLOTH)
    m.tube(shin, trim if plate else BELT, .25*ankle+.75*knee, .15*ankle+.85*knee, .064, .066,
           7, METAL if plate else CLOTH)
    if plate:
        m.oval(shin, steel, knee+.024*X, (.057, .065, .065), 7, METAL)
        m.vane(shin, knee+.08*X, ankle+.045*X, .023, X, trim, steel, METAL)
    m.loft(foot, BOOT, [(ankle+v(.045, -.07), .114, .053), (ankle+v(.045, -.052), .119, .057),
                       (ankle+v(.048, -.016), .111, .058, steel if plate else BELT),
                       (ankle+.012*X, .061, .048, steel if plate else BOOT)], 8, METAL if plate else CLOTH)
    return thigh, shin

# Stride, stance width and how far the lead knee bends, in battle units.
STANCES = {
    'footman': (.114, .094, .046), 'crusader': (.234, .141, .115),
    'pikeman': (.046, .072, .029), 'guardian': (.206, .138, .115),
    'archer': (.149, .104, .055), 'marksman': (.131, .106, .048),
    'zealot': (.195, .118, .145), 'inquisitor': (.102, .093, .043),
    'monk': (.052, .070, .025), 'priest': (.064, .072, .029),
    'paladin': (.107, .089, .047), 'sacred-warrior': (.264, .149, .136),
    'radiant-spirit': (.054, .069, .081), 'seraph': (.130, .088, .103),
}


def stance(m, s, plate, steel, angel, great, monk):
    stride, spread, bend = STANCES[m.name]
    hip = v(0, .531, .054*s)
    ankle = v(-s*stride-.015, .055+(.086 if angel and s < 0 else 0), s*spread)
    knee = .53*hip+.47*ankle+v(bend if s < 0 else .02, .014 if angel else 0, .01*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if m.detail:
        leggings(m, thigh, shin, foot, s, steel, plate, angel, great, monk)
        return thigh
    # A tapered last, broad across the toes and narrow at the heel.
    n = 10 if great else 7
    toe = v(.040, 0, s*.017)
    iron = plate and m.name != 'crusader'
    paint = steel if iron else '65462f'
    start = len(m.xyz)
    m.loft(foot, paint, [
        (ankle+toe-.055*Y, .096, .042, SHADOW),
        (ankle+toe-.043*Y, .098, .044, BRONZE if iron else BOOT),
        (ankle+.97*toe-.022*Y, .092, .044),
        (ankle+.29*toe+.007*Y, .062, .037),
        (ankle+.031*Y, .044, .035, DARK if iron else BOOT)], n, METAL if iron else LEATHER)
    for p in m.xyz[start:]:
        # Turn out the trailing foot and round the toe of the last.
        x = p[0]-ankle[0]
        p[2] += x*(.33 if s > 0 else -.10)
        p[1] += .005*max(0, (x-.087)/.048)
    if monk:
        m.tube(thigh, BOOT, ankle, hip, .038, .054, 6, tip=0)
        return thigh
    if plate:
        # Flaring lames overlap the cuisse. The poleyn projects beyond the greave.
        m.loft(thigh, steel, [
            (knee-.009*Y, .047, .047, DARK),
            (.72*knee+.28*hip, .059, .054),
            (.48*knee+.52*hip, .066, .062),
            (hip, .063, .061, DARK)], n, METAL)
        m.loft(shin, steel, [
            (ankle-.007*Y, .056, .049, BRONZE),
            (ankle+.009*Y, .053, .046),
            (ankle*.8+knee*.2, .042, .037),
            (ankle*.38+knee*.62-.007*X, .066, .052),
            (ankle*.17+knee*.83, .057, .048, DARK),
            (knee, .055, .049)], n, METAL)
        m.loft(shin, steel, [
            (knee+v(.019, -.057), .048, .054, BRONZE),
            (knee+.021*X, .061, .067),
            (knee+v(.008, .053), .053, .061, GOLD)], n, METAL)
        if great or angel:
            m.vane(shin, ankle+v(.024, .01), knee+v(.045, -.032), .019, X, GOLD, EDGE, METAL, .18)
            m.sun(shin, knee+v(.033, 0, .057*s), s*Z, .033, rays=5)
        if great:
            for i in range(3):
                t = .25+i*.19
                origin = (1-t)*knee+t*hip
                m.loft(thigh, steel, [(origin-.034*Y, .071, .071, BRONZE),
                                      (origin-.026*Y, .071, .069, GOLD),
                                      (origin-.018*Y, .068, .067),
                                      (origin+.036*Y, .065, .065)], 9, METAL)
            for i in range(3):
                p = ankle+(2.32-.49*i)*toe+Y*(.009*i-.020)+Z*s*.018
                m.loft(foot, steel, [(p-.028*Y, .034, .042, DARK),
                                     (p-.012*Y, .031, .047, GOLD),
                                     (p+.008*Y, .012, .027)], 8, METAL)
    else:
        pants = '4c3b32'
        m.loft(thigh, SKIN if m.name == 'zealot' else pants, [
            (knee-.033*Y, .047, .046), (knee+.033*Y, .057, .048),
            (.65*knee+.35*hip, .056, .052), (hip, .068, .063)], 7, FLESH if m.name == 'zealot' else CLOTH)
        wrap = m.name == 'pikeman'
        start = len(m.xyz)
        leather = '978165' if wrap else '5d3d29'
        m.loft(shin, leather, [
            (ankle-.005*Y, .045, .041), (ankle+.034*Y, .047, .037),
            (.74*ankle+.26*knee, .048, .041, pants),
            (.59*ankle+.41*knee-.004*X, .058, .047, leather if wrap else '635040'),
            (.46*ankle+.54*knee-.007*X, .053, .045, leather if wrap else pants),
            (.32*ankle+.68*knee, .061, .051, '635040'),
            (.19*ankle+.81*knee, .051, .044, pants),
            (knee, .057, .048, SKIN if m.name == 'zealot' else pants)], 7, LEATHER)
        for j, p in enumerate(m.xyz[start:]):
            row, col = divmod(j, 7)
            if 0 < row < 7:
                p[1] += .012*sin(2*pi*col/7+row*2.35)
                p[0] += .005*cos(4*pi*col/7+row)
        for t in (.09, .21, .33, .45, .57) if wrap else (.08, .20):
            p = (1-t)*ankle+t*knee
            m.tube(shin, LINEN if wrap else '896044', p-.009*Y-.003*X, p+.007*Y+.003*X,
                   .048+.019*t, n=6)
    return thigh


def skirt(m, cloth, field, zeal, monk, plate, legs, angel, great):
    hem = m.bone('Mantle', 0, v(0, .601))
    stride, spread, _ = STANCES[m.name]
    base = .099 if monk or angel else .321 if field or m.name == 'paladin' else .211
    width = spread + (.179 if monk or angel else .098)
    length = stride + (.126 if monk or angel else .070 if field else .044)
    billow = .381 if angel else .217 if m.name == 'sacred-warrior' else .074 if plate or zeal else .024
    if m.detail:
        if field or monk:
            length = .119+stride*.53 if field else .185
            width = spread+(.082 if field else .169)
        if field:
            base = .345
    if not (great or zeal or angel):
        lining = .352 if m.detail and plate else .276
        m.loft(hem, cloth if monk else DARK, [
            (v(0, base-.039 if field or monk else lining), length*(.66 if field else .54), width*.69),
            (v(0, .458), .094, .117), (v(0, .606), .083, .103, DARK, 0)],
            32 if m.detail else 16 if monk else 10, CLOTH if monk else MAIL, folds=.12 if monk else 0)
    # Cut a front tabard and a trailing back panel, leaving slits over the thigh armour.
    crest = angel or great or m.name == 'priest'
    for front in (True, False):
        count = 20 if great or m.name == 'monk' else 16 if monk or angel or field else 12 if zeal else 10
        if m.detail:
            count *= 5
        centre = 0 if front else pi
        span = 1.72 if monk else 1.45 if field else 1.41 if zeal else .97 if front else 1.56
        if m.detail and front and angel:
            span = .64 if m.name == 'seraph' else .79
        if m.detail and front and great:
            span = .66 if m.name == 'paladin' else .78
        if m.detail and front and plate and not (great or angel):
            span = .74
        band = '49291c' if m.name == 'monk' else '957453' if zeal else '36577a'
        for i in range(count+1):
            t = i*2/count-1
            a = centre + span*t
            valley = .5-.5*cos(i*pi/5+.6*sin(8*t)) if m.detail else i%2
            x, z = cos(a), -sin(a)
            wind = billow*(1-x)*.5
            edge = base+.021*sin(3*a)+.011*cos(5*a)+(.039*(i%2) if zeal else 0)
            if front and not (monk or field):
                edge += .068*t*t+.092*t
            if not front and not (monk or field):
                edge += .035*sin(5*t)+.042*t
            if front and m.name == 'inquisitor':
                edge -= .073*(1-abs(t))
            if front and zeal:
                edge -= .081*(.6+.4*sin(6*t))
            if zeal and m.detail:
                edge += .012*sin(i*3.23)-.016*(i%2)
            if angel and front:
                edge += .118*abs(t)
                if m.detail:
                    edge += .084+.042*t
            if angel and not front:
                # The cape flies back and to one side, exposing the gilded greaves.
                wind += .124*(1-t*t)
                edge += .092*(1-t*t)+.042*sin(6*t)
            extent = (1-(.074 if field else .119)*valley)*(1+.066*sin(5*a))
            top = v(x*.084, .619, z*.103)
            sweep = -z*stride*(.35 if field else .66 if zeal else .44 if great or plate else .08)
            tip = v(x*length-wind+sweep, edge, z*width)*extent
            if angel and not front:
                tip[2] += (.21+.09*sin(5*t))*(1-t*t)
            tip[1] = edge
            if field and front:
                tip[0] += .018 if m.detail else .044
            if m.detail and (field or monk):
                # Break up the circular hem with a few broad folds running down
                # from the supporting hip, rather than a pleated bell shape.
                tip[1] = base+.016*sin(3*a)+.006*cos(4*a)
            if front and plate and not (angel or great):
                tip[0] += .035*(1-t*t)
            if m.detail and front and plate:
                # The panel drapes to the rider's right to clear the left knee.
                tip[2] += .033*(1-t*t)
            if front and angel:
                tip[0] += .067
            if front and m.name == 'sacred-warrior':
                tip[0] -= .058
            if monk and m.name == 'monk':
                tip[1] += (.009 if m.detail else .027)*valley+.052*max(0, -z)
            leg = legs[1 if z > 0 else -1]
            joint = blend(hem, leg, min(.78, abs(z)) if front else abs(z)*.48)
            edge_tint = band if abs(t) == 1 and not field else cloth
            if m.name == 'priest' and front and abs(i-count//2) == 1:
                edge_tint = band
            start = len(m.xyz)
            rows = [(0, cloth if field else GOLD if plate else band), (.047, band),
                    (.098, edge_tint), (.45, edge_tint), (.76, edge_tint), (1, edge_tint)]
            if great or m.name == 'monk':
                rows.insert(4, (.58, edge_tint))
                rows.insert(5, (.67, edge_tint))
                rows.insert(7, (.89, edge_tint))
            if m.detail:
                # Roll the hem and run a second, fine line of braid inside the facing.
                braid = 'd1b58a' if field or monk else GOLD
                rows = [(0,band), (.008,braid), (.014,band), (.048,band), (.057,braid),
                        (.066,edge_tint), (.08,braid), (.087,edge_tint)]
                rows += [(k/24,edge_tint) for k in range(3,25)]
            for u, col in rows:
                p = (1-u)*tip+u*top
                wave = sin(5*a+4*u)+.56*cos(7*a-9*u)
                ridge = .061-.036*valley+.014*wave if m.detail else (.025 if i%2 else .061)+.014*wave
                if m.detail:
                    ridge -= .034 if field or plate else .018
                    if field or monk:
                        ridge = .006*wave+.009*(.5-valley)+.003*cos(9*a+3*u)
                    if front and plate:
                        ridge = .026+.009*wave-.019*valley
                    ridge += .007*sin(a*22+u*7)+.008*cos(36*u+6*a)*u**2
                    p += (.004 if u in (.008,.057,.08) else 0)*v(x,0,z)
                p += sin(pi*u)*v(ridge*x, .017*sin(4*a+u*4), ridge*z)
                if not front and (angel or great):
                    # Wind tucks and rolls the two corners back on themselves.
                    p += (1-u)**1.4*v(.055*sin(9*t+6*u), .043*sin(7*t+2*u),
                                       .085*cos(6*t+5*u))
                if u == .76:
                    p += v(.012*x, .012*sin(2*a), .008*z)
                index = m.point(0 if u == 1 else joint, p, col, CLOTH)
                if m.detail:
                    m.colours[index] *= 1-(.24 if monk or field else .33)*valley
                elif i%2:
                    m.colours[index] *= .42 if monk else .53
                if u < .089:
                    m.colours[index] *= .84+.13*sin(9*a)
            if i:
                for j in range(start, start+len(rows)-1):
                    k = j-len(rows)
                    m.tris.extend([(k, j, j+1), (k, j+1, k+1)])
            if front and i == count//2 and crest:
                # Keep the crest on the same centre pleat as the fabric it decorates.
                emblem = m.xyz[start+(16 if m.detail else 3)]+.008*X
    if crest:
        m.sun(hem, emblem, X, .038 if monk else .047)
    if angel or great or m.name in ('inquisitor', 'crusader', 'guardian'):
        for s in SIDES:
            for i in range(3 if great else 2 if angel or m.name == 'inquisitor' else 1):
                k = i*.024
                c = v(.015, -k+.573, s*(.092+k))
                if m.detail:
                    lame(m,legs[s],c-.08*Y,Y,.101,.052,.082,'c7b89e' if angel else STEEL)
                    continue
                m.loft(legs[s], 'c7b89e' if angel else STEEL, [
                    (c-.084*Y, .111, .071, GOLD), (c-.073*Y, .107, .069),
                    (c, .076, .042, DARK)], 8 if angel or great else 7, METAL)


def travel_shirt(m, chest, shell, mode):
    n = 16 if mode == METAL else 12
    waist = .079 if m.name == 'radiant-spirit' else .092
    bodice = len(m.xyz)
    m.loft(chest, shell, [
        (v(0, .587), waist, .101, shell, 0),
        (v(0, .634), waist, .116),
        (v(.004, .655), waist+.012, .126),
        (v(0, .694), waist, .12),
        (v(.006, .766), .101, .141),
        (v(.013, .831), .117, .158),
        (v(.003, .882), .108, .165),
        (v(0, .930), .074, .109)], n, mode)
    if mode == CLOTH:
        # Gather the shirt along oblique lines where it tucks into the belt.
        for i in range(bodice, len(m.xyz)):
            p = m.xyz[i]
            angle = 2*pi*(i-bodice)/n
            pinch = sin(5*angle+21*p[1]) * max(0, 1-abs(p[1]-.68)/.17)
            p[1] += .016*pinch
            p[0] += .018*pinch*cos(angle)
            p[2] -= .014*pinch*sin(angle)
            m.colours[i] *= .81+.39*pinch
            m.finish[i] = (17, .5-.48*sin(angle), min(1., max(0., (.906-p[1])/.27)))
    if mode == METAL:
        # Form a breastplate keel over the sternum, curving into the fauld.
        for i, p in enumerate(m.xyz[bodice:]):
            row, col = divmod(i, n)
            p[1] += .021*cos(col*2*pi/n)**2 if row == 5 else -.021*cos(col*2*pi/n)**2
            if col == 0:
                p[0] += .010
            if row in (2, 4):
                m.colours[bodice+i] *= .73


def torso(m, chest, steel, cloth, field, zeal, monk, plate, angel, great):
    stock = m.name == 'marksman'
    shell = SKIN if zeal else '613a26' if stock else steel if angel or great else cloth
    mode = METAL if great or angel else FLESH if zeal else LEATHER if stock else CLOTH
    garment = len(m.tris)
    if m.detail:
        breast(m, chest, shell, mode, zeal)
    else:
        travel_shirt(m, chest, shell, mode)
    chest_faces = m.tris[garment:]
    if (field or zeal) and not m.detail:
        for s in SIDES:
            hub = v(0, .878, s*.133)
            m.loft(chest, SKIN if zeal else DARK, [
                (hub-.035*Y, .056, .054),
                (hub+.016*Y, .061, .059),
                (hub+.041*Y, .038, .034)], 7, FLESH if zeal else MAIL)
    # A narrow livery strip remains visible when the camera looks down on the back.
    m.vane(chest, v(-.070, .921), v(-.093, .611), .051, -X, BLUE, BLUE, TEAM, .14)
    belt = 'a58658' if monk or zeal else BRONZE if angel or great else BOOT
    if m.detail:
        girdle(m,belt,great or angel,m.name == 'priest')
    else:
        m.loft(0, belt, [(v(0, .593), .112, .131), (v(0, .628), .108, .125)], 12, METAL if great or angel else LEATHER)
        m.tube(0, GOLD if not field else BRONZE, v(.103, .613), v(.115, .613), .023, .017, 6, METAL)
    m.vane(0, v(.109, .617), v(.155, .474, .032), .019, X, belt, belt, LEATHER, bend=.21)
    if great or angel:
        # A scalloped gilt belt breaks up the join between cuirass and hanging fauld.
        for j in range(-2, 3):
            t = j*.45
            p = v(.106*cos(t), .603+.011*abs(j), .129*sin(t))
            m.spike(0, GOLD, p, p+v(.025*cos(t), 0, .025*sin(t)), .032, n=6)
            if great:
                m.vane(0, p, p+v(.018*cos(t), -.095, .028*sin(t)), .023, v(cos(t), 0, sin(t)),
                       GOLD, steel, METAL, .38)
    if field and m.name != 'footman' and not m.detail:
        m.tube(0, BRONZE, v(.122, .609), v(.124, .609), .017, .014, n=5, finish=METAL)
    if zeal and not m.detail:
        m.loft(chest, SKIN, [(v(.0, .887), .089, .111), (v(.014, .941), .061, .063),
                              (v(.04, .987), .042, .042)], 10, FLESH)
    elif not m.detail or monk or great:
        m.tube(chest, SHADOW if monk else DARK, v(.013, .91), v(.018, .959 if monk else 1.012),
               .060, .044, 8, MAIL)
    if not zeal and not monk:
        m.loft(chest, DARK, [(v(0, .904), .103, .139, GOLD if plate else cloth),
                              (v(.003, .924), .085, .087, steel if plate else DARK),
                              (v(.012, .951), .061, .064, BRONZE if plate else DARK)],
               44 if m.detail else 10, METAL if plate else MAIL, smooth=4 if m.detail else 1)
    if zeal:
        for s in (() if m.detail else SIDES):
            m.loft(chest, SKIN, [(v(.093, .802, s*.059), .035, .043, '996341'),
                                (v(.087, .821, s*.059), .054, .061),
                                (v(.082, .859, s*.059), .05, .073),
                                (v(.073, .887, s*.071), .028, .058)], 6, FLESH)
        m.loft(chest, LINEN, [(v(.09, .621, .022), .018, .032),
                              (v(.103, .746, .052), .016, .031),
                              (v(.122, .843, .083), .019, .028),
                              (v(.061, .911, .112), .012, .037),
                              (v(0, .946, .114), .015, .031)], 7, folds=.15)
        for i in range(3):
            y=.566+.018*i
            m.loft(0, BELT if i == 1 else 'a77e51', [(v(0, y), .122, .141), (v(0, y+.021), .119, .14)], 11)
    if monk:
        shoulder = len(m.xyz)
        collar = len(m.tris)
        m.loft(chest, cloth, [(v(0, .808), .138, .221, '85562d' if m.name == 'monk' else GOLD),
                              (v(0, .834), .14, .213), (v(0, .919), .123, .168),
                              (v(0, .956), .095, .107)], 18, folds=.119)
        chest_faces.extend(m.tris[collar:])
        for j, p in enumerate(m.xyz[shoulder:]):
            t = j*pi/9
            p[1] += (.029*cos(2*t)+.013*sin(5*t))*(1-(j//18)/3)
            if j%2:
                m.colours[shoulder+j] *= .64
        if m.name == 'monk':
            for s in SIDES:
                m.tube(chest, BRONZE, v(.064, .922, .088*s), v(.153, .842), .004, n=4, finish=METAL)
                for k in range(2):
                    m.vane(chest, v(.055, .87-.033*k, s*.151),
                           v(.101, .84-.045*k, s*.073), .024, X, '65331d', '95664b', CLOTH, .41)
        for s in SIDES:
            m.tube(0, LINEN, v(.104, .609, .013*s), v(.17, .409+.023*s, .017*s), .01, n=5)
            p = v(.17, .409+.023*s, .017*s)
            m.oval(0, 'ad7942', p, (.014, .024, .014), 5)
            m.tube(0, BRONZE if m.name == 'priest' else LINEN, p-.011*Y, p-.042*Y, .008, .018)
        if m.name == 'priest':
            for s in SIDES:
                m.vane(chest, v(.062, .957, .096*s), v(.12, .619, .049*s), .024, X, GOLD, BLUE, bend=1.81)
    if stock or great or angel:
        for s in SIDES:
            p = v(.088, .878, s*.079)
            m.vane(chest, p, v(.081, .643, s*.056), .014, X, BRONZE, GOLD, METAL, bend=1.08)
            if stock:
                for i in range(4):
                    p = v(.079+.007*i, .664+i*.057, .077*s)
                    m.tube(chest, BRONZE, p-.015*X, p+.008*X, .007, n=4, finish=METAL)
            if great or angel:
                for k in range(3):
                    a = v(.119-.006*k, .762-.046*k)
                    m.vane(chest, a, v(.039, .836-.056*k, s*.139), .012, X, GOLD, BRONZE, METAL, .94)
    if m.detail and m.name != 'monk':
        sunburst(m,chest,v(.144 if great or angel or monk else .136,.837),
                 .024 if zeal else .038 if field else .069, chest_faces)
    elif m.name != 'monk':
        m.sun(chest, v(.143 if monk or zeal or great or angel else .13, .837), X,
              .023 if zeal else .038 if field else .072)
