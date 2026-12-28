"""Haven field dress, plate harness, vestments and the two winged orders."""
from math import cos, pi, sin

from haven_heads import FLESH, face, great_helm, hood
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY,
                  LINEN, MAIL, METAL, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  X, Y, Z, Skin, blend, v)
from arms import LEATHER, equip
from wings import wings


def infantry(name):
    great = name in ('paladin', 'sacred-warrior')
    angel = name in ('radiant-spirit', 'seraph')
    monk = name in ('monk', 'priest')
    field = name in ('footman', 'pikeman', 'archer')
    zeal = name == 'zealot'
    plate = not (monk or field or zeal or name == 'marksman')
    gold = name == 'sacred-warrior' or angel
    m = Skin(name, 1.8 if angel else 1.65 if great else 1.5)
    chest = m.bone('Spine', 0, v(0, .56))
    offset = v(.019, -.045) if zeal else v(0, 0) if monk or great else v(.009, -.024)
    neck = m.bone('Skull', chest, v(.012, .956)+offset)
    cloth = {'monk': '794327', 'zealot': 'bda078'}.get(name, LINEN if field else IVORY)
    metal = 'ddaa51' if angel else 'b5bdcc' if plate else DARK
    trim = GOLD if gold or not (field or zeal or name == 'monk') else BELT
    legs = {s: stance(m, s, plate, metal, angel, great, monk) for s in SIDES}
    skirt(m, cloth, field, zeal, monk, plate, legs, angel, great)
    torso(m, chest, metal, cloth, field, zeal, monk, plate, angel, great)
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
    'footman': (.126, .088, .048), 'crusader': (.206, .132, .120),
    'pikeman': (.064, .068, .035), 'guardian': (.187, .123, .125),
    'archer': (.151, .099, .062), 'marksman': (.132, .093, .045),
    'zealot': (.195, .118, .145), 'inquisitor': (.102, .093, .043),
    'monk': (.052, .070, .025), 'priest': (.064, .072, .029),
    'paladin': (.107, .085, .047), 'sacred-warrior': (.204, .128, .125),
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
    # A tapered last, broad across the toes and narrow at the heel.
    n = 10 if great else 7
    toe = v(.053, 0, s*.019)
    paint = steel if plate else '613b25'
    m.loft(foot, paint, [
        (ankle+toe-.055*Y, .096, .039, SHADOW),
        (ankle+toe-.044*Y, .099, .042, BRONZE if plate else BOOT),
        (ankle+.95*toe-.026*Y, .092, .043),
        (ankle+.36*toe+.006*Y, .059, .037),
        (ankle+.023*Y, .037, .033, DARK if plate else BOOT)], n, METAL if plate else LEATHER)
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
            (ankle-.007*Y, .052, .045, GOLD),
            (ankle+.009*Y, .048, .042),
            (ankle*.8+knee*.2, .034, .032),
            (ankle*.38+knee*.62-.007*X, .054, .046),
            (ankle*.17+knee*.83, .048, .041, BRONZE),
            (knee, .048, .044)], n, METAL)
        m.loft(shin, steel, [
            (knee+v(.029, -.055), .042, .046, GOLD),
            (knee+.023*X, .059, .060),
            (knee+v(.021, .055), .041, .049, GOLD)], n, METAL)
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
                p = ankle+(1.95-.4*i)*toe+Y*(.009*i-.022)
                m.tube(foot, GOLD, p-Z*.039, p+Z*.039, .004, n=5, finish=METAL)
    else:
        pants = '49362a'
        m.loft(thigh, SKIN if m.name == 'zealot' else pants, [
            (knee-.033*Y, .047, .046), (knee+.033*Y, .057, .048),
            (.65*knee+.35*hip, .056, .052), (hip, .068, .063)], 7, FLESH if m.name == 'zealot' else CLOTH)
        wrap = m.name == 'pikeman'
        m.loft(shin, '978165' if wrap else BOOT, [
            (ankle-.005*Y, .041, .039), (ankle+.04*Y, .038, .036),
            (.52*ankle+.48*knee, .051, .043), (.38*ankle+.62*knee, .055, .049, BELT),
            (.34*ankle+.66*knee, .047, .044, pants), (.17*ankle+.83*knee, .054, .047, pants),
            (knee, .051, .046, SKIN if m.name == 'zealot' else pants)], 7)
        for t in (.15, .32, .49) if wrap else (.12, .51):
            p = (1-t)*ankle+t*knee
            m.tube(shin, LINEN if wrap else '815337', p-.009*Y-.004*X, p+.004*Y+.003*X,
                   .042+.026*t, n=7)
    return thigh


def skirt(m, cloth, field, zeal, monk, plate, legs, angel, great):
    hem = m.bone('Mantle', 0, v(0, .601))
    stride, spread, _ = STANCES[m.name]
    base = .112 if monk or angel else .344 if field or m.name == 'paladin' else .221
    width = spread + (.159 if monk or angel else .101)
    length = stride + (.116 if monk or angel else .078 if field else .049)
    billow = .254 if angel else .197 if m.name == 'sacred-warrior' else .026
    if not (great or zeal or angel):
        m.loft(hem, cloth if monk else DARK, [
            (v(0, base-.045 if field or monk else .308), length*.71, width*.72),
            (v(0, .477), .099, .126), (v(0, .606), .084, .109, DARK, 0)],
            16 if monk else 10, CLOTH if monk else MAIL, folds=.12 if monk else 0)
    # Cut a front tabard and a trailing back panel, leaving slits over the thigh armour.
    crest = angel or great or m.name == 'priest'
    for front in (True, False):
        count = 16 if monk or angel or great or field else 10
        centre = 0 if front else pi
        span = 1.68 if monk else 1.48 if field else 1.16 if zeal else .61 if front else 1.43
        band = '6b422c' if m.name == 'monk' else '967441' if zeal else '466887'
        for i in range(count+1):
            t = i*2/count-1
            a = centre + span*t
            x, z = cos(a), -sin(a)
            wind = billow*(1-x)*.5
            edge = base+.022*sin(3*a)+.014*cos(5*a)+(.033*(i%2) if zeal else 0)
            if angel and front:
                edge += .118*abs(t)
            if angel and not front:
                # The cape flies back and to one side, exposing the gilded greaves.
                wind += .124*(1-t*t)
                edge += .092*(1-t*t)+.042*sin(6*t)
            extent = (1-.14*(i%2))*(1+.045*sin(5*a))
            top = v(x*.084, .619, z*.103)
            sweep = -z*stride*.32 if field or zeal else 0
            tip = v(x*length-wind+sweep, edge, z*width)*extent
            if angel and not front:
                tip[2] += (.21+.09*sin(5*t))*(1-t*t)
            tip[1] = edge
            if field and front:
                tip[0] += .026
            if front and angel:
                tip[0] += .055
            if monk and m.name == 'monk':
                tip[1] += .027*(i%2)+.052*max(0, -z)
            leg = legs[1 if z > 0 else -1]
            joint = blend(hem, leg, min(.78, abs(z)) if front else abs(z)*.48)
            edge_tint = band if abs(t) == 1 and not field else cloth
            if m.name == 'priest' and front and abs(i-count//2) == 1:
                edge_tint = band
            start = len(m.xyz)
            for u, col in ((0, cloth if field else GOLD if plate else band), (.046, band),
                           (.089, edge_tint), (.53, edge_tint), (.79, edge_tint), (1, edge_tint)):
                p = (1-u)*tip+u*top
                p += sin(pi*u)*v(.029*x, .017*sin(4*a+u*4), .023*z)
                if u == .79:
                    p += v(.009*x, .009*sin(2*a), .008*z)
                index = m.point(0 if u == 1 else joint, p, col, CLOTH)
                if i%2:
                    m.colours[index] *= .66 if monk else .78
            if i:
                for j in range(start, start+5):
                    m.tris.extend([(j-6, j, j+1), (j-6, j+1, j-5)])
            if front and i == count//2 and crest:
                # Keep the crest on the same centre pleat as the fabric it decorates.
                emblem = m.xyz[start+3]+.002*X
    if crest:
        m.sun(hem, emblem, X, .038 if monk else .047)
    if angel or great or m.name in ('inquisitor', 'crusader', 'guardian'):
        for s in SIDES:
            for i in range(3 if great else 2 if angel or m.name == 'inquisitor' else 1):
                k = i*.024
                c = v(.015, -k+.573, s*(.092+k))
                m.loft(legs[s], 'dab268' if angel else STEEL, [(c-.084*Y, .105, .068, GOLD), (c-.068*Y, .102, .064),
                                        (c, .076, .042, BRONZE)], 8 if angel or great else 7, METAL)


def torso(m, chest, steel, cloth, field, zeal, monk, plate, angel, great):
    stock = m.name == 'marksman'
    shell = SKIN if zeal else '613a26' if stock else steel if angel or great else cloth
    mode = METAL if great or angel else FLESH if zeal else LEATHER if stock else CLOTH
    n = 18 if mode == METAL else 12
    waist = .082 if m.name == 'radiant-spirit' else .096
    bodice = len(m.xyz)
    m.loft(chest, shell, [
        (v(0, .587), waist, .101, shell, 0),
        (v(0, .634), waist, .116),
        (v(.004, .657), waist+.013, .123),
        (v(0, .71), waist, .125),
        (v(.013, .827), .115, .154),
        (v(.003, .889), .11, .16),
        (v(0, .930), .067, .101)], n, mode, folds=.053 if not zeal and mode == CLOTH else 0)
    if mode == CLOTH:
        # Gather the shirt along oblique lines where it tucks into the belt.
        for i in range(bodice, len(m.xyz)):
            p = m.xyz[i]
            angle = 2*pi*(i-bodice)/n
            pinch = sin(4*angle+13*p[1]) * max(0, 1-abs(p[1]-.67)/.17)
            p[1] += .017*pinch
            p[0] += .014*pinch*cos(angle)
            m.finish[i] = (17, .5-.48*sin(angle), min(1., max(0., (.906-p[1])/.27)))
    if field or zeal:
        for s in SIDES:
            hub = v(0, .878, s*.133)
            m.loft(chest, SKIN if zeal else DARK, [
                (hub-.06*Y, .056, .054),
                (hub-.009*Y, .070, .067),
                (hub+.031*Y, .061, .057),
                (hub+.049*Y, .036, .038)], 8, FLESH if zeal else MAIL)
    # A narrow livery strip remains visible when the camera looks down on the back.
    m.vane(chest, v(-.070, .921), v(-.093, .611), .051, -X, BLUE, BLUE, TEAM, .14)
    belt = 'a58658' if monk or zeal else BRONZE if angel or great else BOOT
    m.loft(0, belt, [(v(0, .595), .105, .123), (v(0, .626), .103, .119)], 12, METAL if great or angel else LEATHER)
    m.tube(0, GOLD if not field else BRONZE, v(.103, .613), v(.115, .613), .023, .017, 6, METAL)
    m.vane(0, v(.109, .617), v(.155, .474, .032), .019, X, belt, belt, LEATHER, bend=.21)
    if zeal:
        m.loft(chest, SKIN, [(v(.0, .887), .089, .111), (v(.014, .941), .061, .063),
                              (v(.04, .987), .042, .042)], 10, FLESH)
    else:
        m.tube(chest, SHADOW if monk else DARK, v(.013, .91), v(.018, .959 if monk else .99),
               .060, .044, 8, MAIL)
    if not zeal and not monk:
        m.loft(chest, DARK, [(v(0, .906), .115, .155, GOLD if plate else DARK),
                              (v(.003, .935), .083, .095, steel if plate else DARK),
                              (v(.012, .951), .065, .070, GOLD if plate else DARK)], 10, METAL if plate else MAIL)
    if zeal:
        for s in SIDES:
            m.oval(chest, SKIN, v(.092, .84, s*.065), (.05, .067, .067), 7, FLESH)
        m.loft(chest, LINEN, [(v(.09, .621, .022), .018, .032),
                              (v(.103, .746, .052), .016, .031),
                              (v(.122, .843, .083), .019, .028),
                              (v(.061, .911, .112), .012, .037),
                              (v(0, .946, .114), .015, .031)], 7, folds=.15)
        for i in range(3):
            y=.566+.018*i
            m.loft(0, BELT if i == 1 else 'a77e51', [(v(0, y), .122, .141), (v(0, y+.021), .119, .14)], 11)
    if monk:
        m.loft(chest, cloth, [(v(0, .808), .138, .221, '85562d' if m.name == 'monk' else GOLD),
                              (v(0, .834), .14, .213), (v(0, .919), .123, .168),
                              (v(0, .956), .095, .107)], 18, folds=.119)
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
            p = v(.099, .878, s*.079)
            m.vane(chest, p, v(.099, .643, s*.056), .017, X, BRONZE, GOLD, METAL, bend=.45)
            if stock:
                for i in range(4):
                    p = v(.082, .664+i*.057, .077*s)
                    m.tube(chest, BRONZE, p-.015*X, p+.014*X, .007, n=4, finish=METAL)
            if great or angel:
                for k in range(3):
                    a = v(.121, .762-.046*k)
                    m.vane(chest, a, v(.039, .836-.056*k, s*.139), .018, X, EDGE, GOLD, METAL, .76)
    m.sun(chest, v(.14 if monk or zeal else .128, .832), X,
          .033 if zeal or m.name == 'monk' else .042 if field else .066)
