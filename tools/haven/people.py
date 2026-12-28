"""Haven field dress, plate harness, vestments and the two winged orders."""
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LIGHT, LINEN, MAIL, METAL, PALE, SHADOW, SIDES, SKIN, STEEL, TEAM,
                  X, Y, Z, Skin, blend, v)
from arms import equip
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
    neck = m.bone('Skull', chest, v(.012, .956))
    cloth = {'monk': '794327', 'zealot': 'bda078'}.get(name, LINEN if field else IVORY)
    metal = 'ddaa51' if angel else 'b5bdcc' if plate else DARK
    trim = GOLD if gold or not (field or zeal or name == 'monk') else BELT
    legs = {s: boot(m, s, plate, metal, trim, angel, great, monk) for s in SIDES}
    skirt(m, cloth, trim, field, zeal, monk, plate, legs)
    torso(m, chest, metal, trim, cloth, field, zeal, monk, plate, gold)
    if monk:
        hood(m, neck, chest, cloth, trim)
    elif great:
        great_helm(m, neck, metal, trim, gold)
    else:
        face(m, neck, angel, plate, trim)
    if angel:
        wings(m, chest, True)
    equip(m, chest, metal, cloth, plate, monk)
    return m


def boot(m, s, plate, steel, trim, angel, great, monk):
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


def skirt(m, cloth, trim, field, zeal, monk, plate, legs):
    length = .47 if monk else .24 if plate or zeal else .18
    base = .55-length
    hem = m.bone('Mantle', 0, v(0, .535))
    shade = '542f1d' if m.name == 'monk' else 'af8e63' if zeal else BLUE
    start = len(m.xyz)
    if field or plate:
        m.loft(hem, DARK, [(v(0, base-.025), .148, .169), (v(0, .53), .092, .124, DARK, 0)], 10, MAIL)
    width = .214 if not monk else .246
    m.loft(hem, cloth, [
        (v(-.006, base), width*.88, width, shade),
        (v(-.005, base+.015), width*.87, width*.99, shade),
        (v(-.004, base+.025), width*.86, width*.98),
        (v(0, .476), .144, .17, cloth, blend(0, hem, .4)),
        (v(0, .556), .113, .132, cloth, 0)], 16, folds=.08)
    if not field:
        # Split front stole with coloured piping and a weighted hem.
        for s in SIDES:
            tip = v(width*.92, base-.025+(s+1)*.013, s*.045)
            belt = v(.111, .564, s*.038)
            m.loft(0, cloth, [(tip, .014, .037, trim, hem),
                             (tip+.019*Y, .014, .038, cloth, hem),
                             (v(.15, .462, s*.043), .017, .04), (belt, .017, .04)], 4)
    # Skin the cloth over each leg. Let the centre pleat swing freely between them.
    for i in range(start, len(m.xyz)):
        _, y, z = m.xyz[i]
        if y < base+.04:
            thigh, shin = legs[1 if z > 0 else -1]
            weight = min(abs(z)*12, .76)
            calf = .46 if monk else 0
            m.bones[i] = (hem, thigh, shin, 0)
            m.weights[i] = (1-weight, weight*(1-calf), weight*calf, 0)
    if m.name in ('sacred-warrior', 'crusader', 'priest', 'seraph', 'radiant-spirit'):
        for s in SIDES:
            m.vane(hem, v(-.08, .58, .08*s), v(-.35, base-.026, .175*s), .096, Z*s,
                   IVORY, BLUE, bend=.44)


def torso(m, chest, steel, trim, cloth, field, zeal, monk, plate, gold):
    is_stock = m.name == 'marksman'
    shell = SKIN if zeal else BELT if is_stock else steel if plate and gold or m.name == 'paladin' else cloth
    width = .142 if m.name == 'radiant-spirit' else .169
    m.loft(chest, shell, [(v(0, .535), .101, .116, shell, 0), (v(0, .64), .108, .125),
                          (v(.009, .80), .132, width), (v(.005, .87), .117, width+.007),
                          (v(.007, .939), .088, .102)], 12, METAL if shell == steel else CLOTH)
    m.loft(0, BELT if not zeal else LINEN, [(v(0, .522), .132, .151), (v(0, .579), .123, .14)], 12)
    m.tube(0, trim, v(.109, .557), v(.132, .557), .029, .028, 4, METAL)
    m.tube(chest, SKIN if zeal else DARK, v(.013, .91), v(.018, 1.01), .085, .067,
           8, CLOTH if zeal else MAIL)
    if plate or is_stock:
        m.loft(chest, trim, [(v(.008, .907), .125, .139), (v(.007, .95), .097, .112, steel)], 10, METAL)
    if zeal:
        for s in SIDES:
            m.oval(chest, SKIN, v(.091, .828, s*.073), (.067, .077, .081))
        m.tube(chest, LINEN, v(-.03, .917, -.135), v(.118, .61, .095), .057, .028)
    if is_stock:
        for s in SIDES:
            for i in range(4):
                m.tube(chest, BRONZE, v(.085, .623+i*.067, s*.078), v(.117, .623+i*.067, s*.078),
                       .009, .008, 4, METAL)
    m.sun(chest, v(.144 if not zeal else .16, .802), X,
          .043 if zeal or m.name == 'monk' else .061 if field else .096)
    # A narrow livery strip remains visible when the camera looks down on the back.
    m.vane(chest, v(-.092, .937), v(-.117, .574), .085, -X, BLUE, BLUE, TEAM, .39)
    if monk:
        m.loft(chest, cloth, [(v(0, .764), .163, .242, trim), (v(0, .798), .164, .237),
                              (v(0, .919), .134, .201), (v(0, .953), .114, .125)], 16, folds=.084)


def hood(m, head, chest, cloth, trim):
    # Recessed opening surrounded by a flared cowl. The face stays completely shaded.
    m.loft(head, cloth, [(v(-.169, 1.037), .038, .029), (v(-.056, 1.065), .145, .128),
                        (v(.055, 1.075), .152, .137), (v(.141, 1.08), .125, .104, trim)], 10,
           axis=X, across=Y)
    m.loft(head, SHADOW, [(v(.14, 1.081), .108, .086), (v(.148, 1.076), .104, .082)], 10,
           axis=X, across=Y)
    m.spike(head, cloth, v(.061, 1.15), v(.181, 1.167), .062, CLOTH)
    if m.name == 'priest':
        for s in SIDES:
            m.tube(chest, GOLD, v(.11, .937, s*.077), v(.149, .593, s*.061), .014, .016, 5, METAL)


def great_helm(m, head, steel, trim, plume):
    m.loft(head, steel, [(v(.016, .97), .093, .099), (v(.044, 1.037), .115, .108),
                         (v(.03, 1.144), .117, .108), (v(.022, 1.182), .094, .087)], 12, METAL)
    m.loft(head, SHADOW, [(v(.041, 1.069), .12, .109), (v(.039, 1.094), .12, .11)], 12)
    m.loft(head, trim, [(v(.032, 1.096), .134, .115), (v(.032, 1.116), .122, .111)], 12, METAL)
    m.vane(head, v(.16, 1.11), v(.144, .993), .021, X, trim, STEEL, METAL)
    if plume:
        root = v(-.014, 1.17)
        tail = m.bone('Plume', head, root)
        m.tube(tail, GOLD, root, root+.069*Y, .04, .028, 6, METAL)
        for i in range(6):
            fan = v(-.2, 1.31-.017*i, .023*(i-3))
            end = v(-.48+.026*i, 1.014-.04*i, .022*(i-3))
            m.vane(tail, root, fan-.064*X, .071, Z, LINEN, IVORY, bend=.24)
            m.vane(tail, fan+.057*X, end, .074, Z, IVORY, PALE, bend=.3)


def face(m, head, angel, plate, trim):
    c = v(.039, 1.058)
    bald = m.name in ('inquisitor', 'zealot')
    long = m.name == 'seraph'
    m.loft(head, SKIN, [(c+v(.031, -.101), .054, .05), (c+v(.013, -.056), .086, .083),
                        (c+.037*Y, .099, .089), (c+v(-.014, .096), .072, .064),
                        (c+v(-.016, .109), .045, .04)], 10)
    m.spike(head, SKIN, c+v(.094, .005), c+v(.129, -.027), .022, CLOTH, 4)
    m.tube(head, '753b32', c+v(.105, -.047, -.026), c+v(.105, -.047, .026), .005, .005, 4)
    hair = 'eeb75b' if angel else '53301e'
    for s in SIDES:
        eye = c+v(.094, -.002, s*.034)
        m.oval(head, SHADOW, eye, (.011, .012, .023), 6)
        m.oval(head, EDGE if angel else LINEN, eye+.006*X, (.007, .008, .016), 5, LIGHT if angel else CLOTH)
        m.oval(head, SHADOW, eye+.012*X, (.004, .008, .006), 5)
        m.tube(head, hair if angel else SHADOW, c+v(.103, .009, s*.012), c+v(.078, .021, s*.065), .009, .008, 4)
        if bald:
            m.vane(head, c+v(.088, -.009, s*.048), c+v(.055, -.059, s*.075), .008, s*Z,
                   '8c4537', 'ab6343')
        m.oval(head, SKIN, c+v(-.022, -.016, s*.081), (.018, .033, .018), 5)
        if not bald:
            m.tube(head, hair, c+v(-.019, .067, s*.058), c+v(-.051, -.062, s*.061), .04, .039, 5)
    if m.name in ('marksman', 'archer', 'footman'):
        m.loft(head, hair, [(c+v(.056, -.123), .034, .032), (c+v(.056, -.069), .061, .072),
                            (c+v(.047, -.048), .063, .087)], 8)
    if bald:
        return
    if angel:
        strand = m.bone('Plume', head, c-.073*X)
        for i in range(7):
            root = c+v(-.046, .08-.012*i, (i-3)*.024)
            m.vane(strand, root, root+v(-.27+.012*i, -.15-.016*i, .017*(i-3)), .06,
                   Z, GOLD, EDGE, bend=.44)
    if long:
        m.oval(head, hair, c+v(-.02, .064), (.114, .081, .101), 9, FUR)
        return
    leather = m.name == 'archer'
    mat, cap = (CLOTH, '965129') if leather else (METAL, GOLD if angel else STEEL)
    m.loft(head, cap, [(c+.046*Y, .118, .111), (c+.091*Y, .113, .102),
                       (c+.133*Y, .075, .068), (c+.146*Y, .029, .029)], 10, mat)
    brim = .123 if leather or angel or m.name in ('pikeman', 'crusader') else .179
    m.loft(head, cap, [(c+.039*Y, brim, brim*.91, trim if plate or m.name == 'marksman' else cap),
                       (c+.052*Y, brim*.96, brim*.87), (c+.076*Y, .11, .11)], 12, mat)
    if plate and not angel:
        for s in SIDES:
            m.vane(head, c+v(.03, .061, .098*s), c+v(.039, -.095, .081*s), .064, Z*s,
                   STEEL, PALE, METAL, .21)
        m.vane(head, c+v(.118, .076), c+v(.14, -.037), .018, X, GOLD, EDGE, METAL)
    if plate:
        m.sun(head, c+v(.115, .078), X, .041)
    if angel:
        for i in range(5):
            m.vane(head, c+v(.052, .09, (i-2)*.012), c+v(-.12-.022*i, .284-i*.022, .017*(i-2)),
                   .057, Z, GOLD, EDGE, METAL)
