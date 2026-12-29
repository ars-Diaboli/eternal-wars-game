"""Undead hosts, grave spiders and the living wanderers at their borders."""
from math import cos, sin, tau

from beasts import barrel, horse_leg
from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, FUR, LIGHT, LINEN, METAL,
                  PALE, SHADOW, SIDES, SKIN, STEEL, TEAM, WOOD, X, Y, Z, Skin,
                  blend, unit, v)

VOID, BLACK, IRON, RUST = '0b0c13', '1d1b25', '565157', '765243'
ASH, BONE, CYAN, BLOOD = '746759', 'b8a790', '54ddd8', '70182a'
BRASS, WRAP = 'b68b56', 'a89674'
LICH = ('lich', 'arch-lich')
GUARD = ('skeleton', 'skeleton-warrior')
SHADE = ('wight', 'wraith')
VAMPIRE = ('vampire', 'vampire-lord')
RISEN = ('zombie', 'flesh-golem')
GHOUL = ('ghoul', 'alghoul')


def model(name, detail=False):
    if name in ('death-weaver', 'fate-weaver'):
        builder = spider
    elif name in ('dark-knight', 'death-knight'):
        builder = cavalry
    elif name in GHOUL:
        builder = crawler
    else:
        builder = walker
    m = builder(name, detail)
    if detail:
        from .necro_relief import finish
        finish(m, builder in (spider, cavalry))
    return m


def blade(m, joint, hand, axis, length, steel, trim):
    axis = unit(axis)
    if m.detail:
        from .necro_body import sword
        sword(m, joint, hand, axis, length, steel, trim)
        return
    edge = axis[1]*X-axis[0]*Y
    wide = length > .6
    guard = hand+(.15 if wide else .085)*axis
    end = hand-(.19 if wide else .11)*axis
    w = .06 if wide else .037
    m.tube(joint, BOOT, end, guard, .021, n=5)
    m.oval(joint, BLOOD if wide else trim, end, (.039, .041, .039), 6, METAL)
    m.loft(joint, steel, [(guard, w, .015), (guard+axis*.12, w*1.13, .021),
                          (guard+axis*length*.8, w*.81, .018),
                          (guard+axis*length, .001, .001, STEEL)], 4, METAL, axis, edge)
    for s in SIDES:
        point = guard+edge*w*3.1*s
        m.tube(joint, trim, guard, point, .033, .017, 5, METAL)
        if wide:
            m.spike(joint, trim, point, point+.094*axis+.026*s*edge, .029)
            m.vane(joint, guard+.017*s*Z, guard+.47*axis+.02*s*Z, .017, s*Z,
                   BLOOD, steel, METAL, .34)


def claws(m, joint, hand, colour, reach=.112, nail=VOID):
    m.oval(joint, colour, hand, (.061, .043, .06), 6)
    for i in range(-1, 3):
        root = hand+v(.025, -.009, .023*(i-.5))
        bend = root+v(reach*(.66-.08*abs(i)), -.014*i*i, .017*(i-.5))
        m.tube(joint, colour, root, bend, .017, .011, 4)
        m.spike(joint, nail, bend, bend+v(.031, -reach*.46), .014, CLOTH, 4)


def face(m, neck, c, flesh):
    name = m.name
    skull = name in GUARD+LICH+SHADE
    beast = name in GHOUL
    dead = name in RISEN or beast
    head = m.bone('Skull', neck, c-v(.046, .069))
    jaw = m.bone('Jaw', head, c-v(.022, .023))
    if m.detail:
        from .necro_faces import visage
        visage(m, head, jaw, c, flesh)
        return head
    shade = '594d46' if skull else '654840' if dead else '695354'
    drop = .045 if beast or name == 'zombie' else .015 if skull or name in VAMPIRE else .006
    # Cheek hollow, brow ridge, receding temple and domed crown.
    muzzle = .058 if beast else .011 if skull else .005
    skin = 14 if skull else 10
    m.loft(head, flesh, [(c+v(.025+muzzle, -.041), .038, .034, shade),
                        (c+v(.009+muzzle, -.027), .059, .046),
                        (c+v(.011, -.013), .066, .068),
                        (c+v(-.009, .008), .068 if skull else .076, .065, shade),
                        (c+v(-.008, .024), .089, .071),
                        (c+v(-.021, .058), .084, .067),
                        (c+v(-.019, .084), .057, .05),
                        (c+v(-.021, .094), .027, .025)], 10, skin)
    m.loft(jaw, flesh, [(c+v(.037+muzzle, -.088-drop), .027, .027, shade),
                       (c+v(.024+muzzle, -.072-drop), .044, .044),
                       (c+v(.005+muzzle, -.05-drop), .056, .049),
                       (c+v(.002+muzzle, -.043-drop), .058, .047, shade)], 8, skin)
    m.oval(jaw, '321920', c+v(.018+muzzle, -.041-drop*.49), (.05, .01+drop*.71, .043), 6)
    if beast:
        # A long palate and heavy lower hinge keep the open biting jaw connected.
        m.loft(head, flesh, [(c-.082*X, .079, .062, ASH), (c-.012*X, .088, .081),
               (c+.064*X, .052, .071), (c+v(.121,-.023), .028, .051, shade)], 8, 10, X, Y)
    if skull:
        m.spike(head, VOID, c+v(.085, -.028), c+v(.084, .003), .014, CLOTH)
    else:
        m.loft(head, flesh, [(c+v(.08, -.027), .013, .015, shade),
               (c+v(.084, -.018), .019, .016), (c+v(.073, .021), .008, .009)], 5, skin)
    for s in SIDES:
        eye = c+v(.068, .003, .032*s)
        r = .025 if skull else .012
        m.oval(head, VOID, eye, (.012, r, .025 if skull else .018), 6)
        if not beast:
            glow = CYAN if skull or name == 'mummy' else 'ff6551' if name in VAMPIRE else 'd4c2aa'
            m.vane(head, eye+v(.012, -.001, -.009*s), eye+v(.007, .004, .011*s),
                   .005, X, glow, glow, LIGHT if skull or name in VAMPIRE else CLOTH, .25)
        m.vane(head, c+v(.086, .011, s*.004), c+v(.041, .03, s*.069), .015,
               X+s*Z, flesh, shade if skull else SHADOW, skin, .41)
        m.vane(head, c+v(.072, -.016, .026*s), c+v(.012, -.014, .078*s), .013,
               X+s*Z, flesh, shade, skin, .43)
        if skull or dead or name in VAMPIRE:
            m.vane(jaw, c+v(.045+muzzle, -.08-drop, .029*s), c+v(-.015, -.008, .06*s),
                   .016, s*Z, flesh, flesh, skin)
            for i in range(4 if dead or skull else 2):
                p = c+v(.067+muzzle-.003*i*i, -.036, (.006+.011*i)*s)
                fang = .027 if beast or name in VAMPIRE and i else .013
                m.spike(head, BONE, p, p+v(.004, -fang), .008, CLOTH, 4)
                if dead:
                    m.spike(jaw, LINEN, p-(.018+drop)*Y, p+v(.004, -drop), .008, CLOTH, 4)
        if name in VAMPIRE:
            m.spike(head, flesh, c+v(-.012, -.009, .06*s), c+v(-.05, .037, s*.1), .021, skin)
    if name in VAMPIRE+('zombie', 'halfling'):
        hair = {'vampire-lord':'c2b9b1', 'vampire':BLACK, 'halfling':'69402a'}.get(name, '544536')
        m.loft(head, hair, [(c+v(-.069, -.012), .043, .069),
               (c+v(-.038, .054), .103, .08), (c+v(-.029, .091), .095, .072),
               (c+v(-.027, .112), .043, .047)], 9, FUR)
        for i in range(0 if name == 'halfling' else 12):
            a = .84+.38*i
            root = c+v(.073*cos(a), .081, .069*sin(a))
            fall = .096 if name == 'vampire' else .225
            m.vane(head, root, root+v(-.153, -fall-.065*sin(i*7), .055*sin(a)),
                   .013 if dead else .034, v(cos(a), 0, sin(a)), hair, shade, FUR, .69)
    if name in LICH or name == 'vampire-lord':
        trim = BRASS if name == 'arch-lich' else STEEL
        m.tube(head, trim, c+.042*Y, c+.061*Y, .091, .088, 10, METAL)
        for i in range(11):
            a = tau*i/11
            d = v(cos(a), 0, sin(a))
            p = c+.08*d+.051*Y
            m.spike(head, trim, p, p+.019*d+(.033+.032*(i % 2))*Y, .019)
    if name == 'mummy':
        for h in (-.075, -.05, .026, .053):
            m.tube(head, WRAP, c+h*Y+.009*X, c+(h+.037)*Y-.004*X,
                   .081 if h < 0 else .094, .061 if h > .05 else .09, 9)
    if name in ('peasant', 'bandit'):
        m.loft(jaw, '553f32', [(c+v(.035, -.112), .029, .028),
               (c+v(.031, -.085), .055, .061), (c+v(.012, -.05), .063, .065)], 8, FUR)
    if name in SHADE or name in ('peasant', 'bandit'):
        hood = '323039' if name in SHADE else '766554' if name == 'peasant' else '695340'
        # A soft rolled lip over a shadowed, inset face. Tilt the opening
        # forward over the forehead and open it out below the chin.
        first = len(m.xyz)
        for k, (x, y, height, width, paint) in enumerate((
                (-.26, -.127, .012, .023, BLACK), (-.114, -.021, .139, .114, hood),
                (-.017, .001, .154, .122, hood), (.066, -.003, .149, .115, hood),
                (.13, -.012, .142, .112, hood), (.123, -.012, .129, .099, VOID),
                (-.011, -.032, .139, .113, VOID))):
            for i in range(14):
                a = tau*i/14
                lift = cos(a)
                drape = v(.049*lift+.008*sin(3*a), height*lift,
                          (width-.022*lift)*sin(a))
                m.point(head, c+v(x, y)+drape, paint, CLOTH)
            if k:
                m.join(first+(k-1)*14, 14)
        for s in SIDES:
            m.vane(head, c+v(.064, .093, .079*s), c+v(.075, -.197, .142*s),
                   .052, s*Z, hood, BLACK, bend=.51)
        if name == 'bandit':
            m.loft(head, '4c3227', [(c+v(.035, -.135), .081, .098),
                   (c+v(.039, -.064), .094, .102), (c+v(.036, -.011), .086, .09)], 11, folds=.08)
    return head


def legs(m, s, flesh, cloth):
    name = m.name
    heavy = name == 'flesh-golem'
    bony = name in GUARD+LICH
    size = 1.45 if heavy else 1.23 if name == 'halfling' else .92
    hip = v(0, .509, s*.073*size)
    knee = v(.078-.069*s, .307, .112*size*s)
    ankle = v(-.014-.137*s, .074, .135*size*s)
    thigh = m.bone('Thigh', 0, hip, s)
    shin = m.bone('Shin', thigh, knee, s)
    foot = m.bone('Hoof', shin, ankle, s)
    if m.detail:
        from .necro_body import stride
        stride(m, s, thigh, shin, foot, hip, knee, ankle, flesh, cloth, size)
        return
    bare = name in RISEN or name in ('mummy', 'halfling') or bony
    hide = '352a2a' if name in VAMPIRE else BOOT
    if bony:
        m.loft(thigh, BONE, [(hip, .047, .035), (.68*hip+.32*knee, .023, .017),
               (.17*hip+.83*knee, .018, .021), (knee, .036, .038)], 6, 14, knee-hip, Z)
        m.loft(shin, BONE, [(knee, .033, .031), (.68*knee+.32*ankle, .02, .017),
               (.21*knee+.79*ankle, .013, .011), (ankle, .024, .023)], 6, 14, ankle-knee, Z)
        m.tube(shin, ASH, knee+.029*s*Z, ankle+.018*s*Z, .012, .009, 4)
        m.oval(shin, BONE, knee+.012*X, (.034, .038, .034), 5, 14)
    else:
        m.loft(thigh, flesh if heavy else cloth, [(hip, .073*size, .079*size),
               (.67*hip+.33*knee, .088*size, .098*size),
               (.22*hip+.78*knee, .065*size, .074*size),
               (knee-.015*Y, .056*size, .053*size)], 8, 10 if heavy else 7, knee-hip, Z, .06)
        m.loft(shin, flesh if bare else hide, [(ankle-.018*Y, .049*size, .042*size),
               (.76*ankle+.24*knee, .04*size, .037*size),
               (.32*ankle+.68*knee-.009*X, .069*size, .058*size),
               (knee+.013*Y, .054*size, .056*size)], 8, 10 if bare else 7)
        m.tube(shin, cloth, knee-.045*Y, knee+.028*Y, .069*size, .074*size, 7)
    m.loft(foot, flesh if bare else hide, [(ankle+v(.046, -.074), .105*size, .051*size),
           (ankle+v(.047, -.056), .117*size, .054*size),
           (ankle+v(.021, -.035), .079*size, .048*size),
           (ankle, .039*size, .041*size)], 6, 14 if bony else 10 if bare else 7)
    if bare:
        for i in range(-2, 3):
            p = ankle+v(.085*size, -.052, .019*size*i)
            m.tube(foot, flesh, p, p+X*size*(.085-.007*abs(i))-.008*Y, .014*size, .009*size, 4)
    if name in ('peasant', 'mummy', 'bandit'):
        for i in range(5):
            p = ankle+(knee-ankle)*(.09+.197*i)
            m.tube(shin, ('6e533e' if i % 2 else '4e392e') if name != 'mummy' else WRAP, p, p+v(.009*s, .031),
                   .053+.004*i, .057+.004*i, 7)
    if name == 'skeleton-warrior':
        m.tube(shin, RUST, ankle+.035*Y, knee, .041, .063, 7, METAL)
        m.oval(shin, DARK, knee, (.062, .069, .067), 7, METAL)


def ribs(m, chest, arch):
    if m.detail:
        from .necro_body import ribcage
        ribcage(m, chest, arch)
        return
    m.oval(0, ASH, v(0, .51), (.081, .055, .123), 7)
    m.tube(chest, ASH, v(-.042, .51), v(-.071, .921), .035, .043)
    m.tube(chest, BONE, v(.087, .718), v(.095, .868), .018, .025)
    if arch:
        m.oval(chest, CYAN, v(.008, .804), (.058, .078, .066), 6, LIGHT)
    for s in SIDES:
        m.tube(chest, BONE, v(.084, .868), v(-.014, .876, .165*s), .02, .024, 5)
        for i in range(5):
            y = .68+.042*i
            side = v(-.022, y-.016, (.104+.012*i)*s)
            m.loft(chest, BONE, [(v(-.086, y+.024), .012, .013, ASH), (side, .011, .011),
                   (v(.046, y-.026, side[2]*.82), .009, .011), (v(.095, y+.008), .007, .01, ASH)],
                   4, 14, X, Y)
        if m.name == 'skeleton':
            for i in range(7):
                p = v(-.047-.006*i, .544+.043*i, .009*s)
                m.loft(chest, BONE, [(p-.012*Y, .034, .032, ASH), (p+.014*Y, .036, .038)], 5, 14)
                m.spike(chest, ASH, p, p+v(-.043, .016, .038*s), .013, 14)
            for i in range(5):
                p = v(.066-.033*i, .529+.032*cos(i), .142*s)
                m.vane(0, p, p+v(-.061, -.327-.123*sin(i*3.53), s*(.089+.022*i)),
                       .022, s*Z, '665448', ASH, bend=.72)


def robe(m, chest, cloth, trim):
    ghost = m.name in SHADE
    hem = m.bone('Mantle', 0, v(0, .56))
    if m.detail:
        from .necro_body import vestment
        vestment(m, chest, hem, cloth, trim)
        return
    # Each pleat is drawn downwind, with a different torn edge at its end.
    n = 32 if ghost else 28
    start = len(m.xyz)
    for k, (height, radius, drift) in enumerate(((.042, .257, .458 if ghost else .109),
                                                  (.191, .232, .291 if ghost else .06),
                                                  (.349, .201, .131 if ghost else .025),
                                                  (.457, .184, .067), (.59, .13, 0))):
        for i in range(n):
            a = tau*i/n+.056*(k-2)+.046*sin(i+2*k)
            d = v(cos(a), 0, sin(a))
            notch = .178*sin(i*7)**2 if k == 0 else 0
            centre = v(-drift, height+notch)
            m.point(hem if k < 4 else 0, centre+radius*(.79 if i%2 else 1)*d,
                    VOID if i%2 else cloth, CLOTH)
        if k:
            m.join(start+n*(k-1), n)
    if ghost:
        for i in range(13):
            a = tau*i/13
            d = v(cos(a), 0, sin(a))
            p = v(.003, .63+.204*cos(i*4))+.126*d
            m.vane(hem, p, v(-.43-.26*sin(4*a)**2, .071+.31*sin(i*3)**2)+.24*d,
                   .072, d, cloth, '504c50' if i%4 == 0 else BLACK, bend=.83)
    if ghost:
        m.loft(chest, VOID, [(v(0, .52), .114, .12), (v(.03, .867), .158, .231),
               (v(.058, .971), .133, .143)], 14, folds=.14)
    else:
        m.oval(chest, cloth, v(-.082, .754), (.089, .261, .191), 8)
    for s in SIDES:
        m.loft(chest, cloth, [(v(.054, .49, s*.112), .086, .071, BLACK),
               (v(.017, .71, s*.141), .117, .067), (v(0, .858, s*.165), .146, .091),
               (v(-.022, .926, s*.158), .152, .105),
               (v(-.106, .995 if ghost else 1.049, s*.175), .037, .017, trim)], 7)
        if m.name in LICH:
            for i in range(4 if m.name == 'lich' else 1):
                p = v(-.038, .936-.035*i, s*(.149+.019*i))
                m.vane(chest, p+.135*X, p+v(-.146, -.036, .179*s), .066, Y+s*Z, trim, BLACK, METAL, .99)
        m.tube(chest, trim, v(.124, .556, s*.079), v(.16, .911, s*.107), .014, .021, 5)
        if m.name == 'arch-lich':
            for i in range(3):
                p = v(.02, .901, s*(.174+.037*i))
                m.spike(chest, BONE, p, p+v(-.076, .137-.025*i, .067*s), .038)


def cape(m, joint, root, colour, rider=False):
    tail = m.bone('Mantle', joint, root)
    if m.detail:
        from .necro_body import cloak
        cloak(m, joint, tail, root, colour, rider)
        return
    # One continuous drape with folds that radiate from the neck fastening.
    n = 34 if rider else 26
    start = len(m.xyz)
    for k in range(6):
        t = k/5
        for i in range(n):
            u = 2*i/(n-1)-1
            gather = (.013+.033*t)*cos(3.21*i+.93*t)
            x = -(.77 if rider else .309)*t+.158*u*u-.073+gather
            y = -(.684 if rider else .84)*t+.052*u*u*t
            y += (.122 if rider else .049)*sin(i*7)**2*t**5
            z = (.202+.196*t)*u+.041*sin(4*t)*u+gather*u
            liner = BLOOD if not rider or m.name == 'death-knight' else '574448'
            paint = liner if abs(u) > .91 else BLACK if i%2 else colour
            m.point(blend(joint, tail, min(1., t*2.9)), root+v(x, y, z), paint, CLOTH)
        if k:
            for i in range(n-1):
                a = start+(k-1)*n+i
                m.tris.extend([(a, a+n, a+1), (a+1, a+n, a+n+1)])


def staff(m, joint, hand, arch):
    p = hand+v(.123, .62)
    if m.detail:
        from .necro_body import reliquary
        reliquary(m, joint, p, hand, arch)
        m.bone('Grip', joint, p+.072*Y+.068*X, label='muzzle')
        return
    m.tube(joint, BLACK if arch else BOOT, hand-v(.139, .699), p, .021, .034, 7)
    m.tube(joint, BRASS if arch else STEEL, p-.092*Y, p, .036, .052, 6, METAL)
    top = p+.072*Y
    if arch:
        m.oval(joint, CYAN, top, (.073, .101, .073), 8, LIGHT)
        for i in range(5):
            d = v(cos(i*tau/5), 0, sin(i*tau/5))
            root = p+.082*d+.056*Y
            m.tube(joint, BONE, p, root, .024, .015, 5)
            m.spike(joint, BONE, root, root+.071*Y-.021*d, .016)
    else:
        m.oval(joint, BONE, top, (.081, .091, .078), 8)
        m.tube(joint, BONE, p+.03*X, top+.04*X, .041, .047, 6)
        for s in SIDES:
            m.oval(joint, VOID, top+v(.061, 0, s*.034), (.023, .032, .027), 5)
            m.spike(joint, ASH, top+.05*s*Z, top+v(-.048, .128, .108*s), .036)
    m.bone('Grip', joint, top+.068*X, label='muzzle')


def weapon(m, s, arm, hand):
    name = m.name
    if name == 'skeleton-warrior' and s < 0:
        p = hand+v(.091, .013)
        if m.detail:
            from .necro_body import kite
            kite(m, arm, p)
            return
        m.loft(arm, RUST, [(p-.315*Y, .021, .036), (p-.133*Y, .033, .148),
               (p+.224*Y, .034, .163), (p+.281*Y, .029, .104, DARK)], 6, METAL)
        m.loft(arm, '582f29', [(p+v(.031, -.271), .008, .034), (p+v(.031, -.095), .015, .116),
               (p+v(.031, .207), .017, .14), (p+v(.031, .254), .014, .089)], 6, 7)
        m.oval(arm, BONE, p+.049*X, (.013, .094, .061), 5)
        for i in range(-2, 3):
            root = p+v(.052, .034, .022*i)
            m.tube(arm, BONE, root, root+v(-.009, .13-.016*abs(i), .019*i), .012, .008, 4)
        m.tube(arm, BONE, p+.047*X, p+v(.039, -.175), .022, .016, 5)
    elif name in GUARD or name == 'bandit':
        grip = m.bone('Sword', arm, hand, s)
        if name == 'skeleton':
            top = hand+v(.362, -.143)
            if m.detail:
                from .necro_body import axe
                axe(m, grip, hand, top)
                return
            m.tube(grip, WOOD, hand-v(.126, -.056), top+.039*X, .022, .019)
            m.loft(grip, RUST, [(top-.058*X, .055, .029), (top+.045*X, .045, .041),
                   (top+.136*X, .13, .023), (top+.173*X, .117, .008, ASH)], 6, METAL, X, Y)
        else:
            blade(m, grip, hand, v(.91, -.44),
                  .51 if name in GUARD else .295, RUST if name in GUARD else STEEL, BRONZE)
    elif name in LICH:
        staff(m, m.bone('Relic', arm, hand), hand, name == 'arch-lich')
    elif name == 'halfling':
        stone = hand+v(.526, .174)
        if m.detail:
            from .necro_garb import sling
            sling(m,arm,hand,stone)
        else:
            for side in SIDES:
                m.tube(arm, BELT, hand, stone+.039*side*Z, .009, .013, 5)
            m.oval(arm, BOOT, stone, (.063, .039, .071), 6)
            m.oval(arm, ASH, stone+.029*Y, (.048, .046, .043), 6)
        m.bone('Grip', arm, stone+.029*Y, label='muzzle')


def paired(m, chest, flesh, cloth, lord):
    centre = v(.269, .798) if lord else v(.238, .715)
    grip = m.bone('Fist' if lord else 'Polearm', chest, v(0, .87))
    if lord:
        blade(m, grip, centre, -Y, .634, STEEL, IRON)
        axis = Y
    else:
        axis = unit(v(.62, .77))
        fork = centre+.492*axis
        edge = v(-axis[1], axis[0])
        m.tube(grip, WOOD, centre-.771*axis, fork, .023, .021)
        if m.detail:
            from .necro_body import pitchfork
            pitchfork(m, grip, fork, axis, edge)
        else:
            m.tube(grip, IRON, fork-.098*edge, fork+.098*edge, .019)
            for i in range(-1, 2):
                p = fork+.092*edge*i
                m.spike(grip, STEEL, p, p+.265*axis, .019)
    for s in SIDES:
        hand = centre-axis*s*(.071 if lord else .147)
        hinge = v(0, .863, s*.176)
        elbow = v(.061-.059*s, .689, .216*s)
        bent = blend(chest, grip, .38)
        if m.detail:
            from .necro_body import double_grip
            double_grip(m, s, chest, bent, grip, hinge, elbow, hand, axis, cloth, flesh, lord)
            continue
        m.loft(chest, cloth, [(hinge, .078, .076), (.49*hinge+.51*elbow, .081, .069),
               (elbow-.02*Y, .056, .064, cloth, bent)], 8, CLOTH, elbow-hinge, Z)
        m.loft(bent, cloth, [(elbow, .061, .057), (.63*elbow+.37*hand, .07, .065),
               (hand, .041, .037, cloth, grip)], 8, CLOTH, hand-elbow, Z)
        if not lord:
            for i in range(4):
                p = elbow+(.26+.125*i)*(hand-elbow)
                m.tube(bent, '7b664b' if i%2 else 'b19a7a', p, p+.128*(hand-elbow),
                       .073-.006*i, .069-.006*i, 7)
            for i in range(3):
                p = hand+(.016*i-.014)*axis+.041*X
                m.tube(grip, flesh, p+.026*Z, p-.024*Z, .012, .011, 5, 10)
        m.oval(chest, cloth, hinge, (.089, .091, .074), 7)
        m.oval(grip, flesh, hand, (.059, .055, .056), 7)
        m.tube(grip, flesh, hand+.042*X, hand+v(.044, .017, -.051*s), .017, .013)


def arms(m, chest, s, flesh, cloth):
    name = m.name
    if name in ('peasant', 'vampire-lord'):
        if s == 1:
            paired(m, chest, flesh, cloth, name == 'vampire-lord')
        return
    heavy = name == 'flesh-golem'
    casting = name in LICH and s > 0
    sling = name == 'halfling' and s > 0
    cut = (name in GUARD and s > 0) or name == 'bandit'
    ghost = name in SHADE
    upright = name in VAMPIRE or (name == 'mummy' and s > 0)
    width = .245 if heavy else .189
    shoulder = v(.014, .861, width*s)
    elbow = v(.034, .648, (width+.041)*s)
    hand = v(.204, .697, .254*s)
    if ghost or name == 'zombie':
        elbow += v(.142, .097)
        hand = v(.394, .775-.078*s, .225*s)
    elif sling:
        elbow, hand = v(-.173, .9, .217), v(-.185, 1.192, .219)
    elif name in GUARD or name == 'bandit':
        hand = v(.113, .463, .247*s) if s > 0 else v(.151, .532, -.239)
    elif name == 'halfling':
        elbow, hand = v(.168, .789, -.245), v(.349, .672, -.289)
    elif heavy:
        hand = v(.159, .465+.05*s, .306*s)
    elif upright or (s < 0 and name in LICH):
        hand = v(.069, .464, .277*s)
    elif casting:
        hand += v(.083, .032)
    motion = ('Prayer' if casting else 'Throw' if sling else 'UpperArm' if cut
              else 'Cast' if ghost or name == 'zombie' else 'Fist' if heavy or upright else 'Shield')
    arm = m.bone(motion, chest, shoulder, s)
    fore = m.bone('Elbow', arm, elbow, s) if cut else arm
    if m.detail:
        from .necro_body import reach
        reach(m, s, arm, fore, shoulder, elbow, hand, flesh, cloth,
              heavy or casting or sling or cut or name == 'skeleton-warrior')
        if heavy or casting or sling or cut or name == 'skeleton-warrior':
            weapon(m, s, fore, hand)
        return
    muscle = .112 if heavy else .024 if name in GUARD else .059
    sleeve = flesh if heavy or name in GUARD else cloth
    m.oval(arm, sleeve, shoulder, (muscle*1.25, muscle*1.26, muscle*1.26), 7)
    m.loft(arm, sleeve, [(shoulder, muscle, muscle),
           (.49*elbow+.51*shoulder, muscle*1.14, muscle), (elbow, muscle*.83, muscle*.74)],
           7, 10 if heavy else CLOTH, elbow-shoulder, Z)
    m.oval(fore, sleeve, elbow, (muscle, muscle, muscle), 6)
    wide = name in SHADE+LICH
    if ghost or name in VAMPIRE+RISEN or name == 'halfling':
        fabric = cloth if ghost or name in VAMPIRE else flesh
        edge = .106 if ghost else muscle*.6
        m.loft(fore, fabric, [(elbow, muscle, muscle), (.71*elbow+.29*hand, muscle*1.14, muscle*1.21),
               (.24*elbow+.76*hand, edge*1.14, edge*1.17), (hand, edge, edge)],
               9, CLOTH if ghost or name in VAMPIRE else 10, hand-elbow, Z, .12 if ghost else 0)
    else:
        m.tube(fore, cloth if wide or name == 'bandit' else flesh,
               elbow, hand, muscle*.98, .105 if wide else muscle*.61, 7)
    for i in range(3 if name == 'mummy' else 1):
        p = elbow+(hand-elbow)*(.16+.27*i)
        m.tube(fore, WRAP if name == 'mummy' else '755443' if heavy else DARK, p, p+.13*(hand-elbow),
               muscle*(1.07-.1*i), muscle*(1.05-.1*i), 7)
    if name in ('skeleton-warrior', 'mummy'):
        m.oval(arm, RUST if name in GUARD else BRASS, shoulder, (.087, .088, .09), 7, METAL)
        m.oval(arm, ASH, shoulder+.078*s*Z, (.019, .025, .018), 5, METAL)
    if ghost or name == 'mummy':
        for i in range(3):
            p = elbow+.26*i*(hand-elbow)
            m.vane(arm, p, p+v(-.122, -.214-.057*cos(i*4), .032*s),
                   .046, s*Z, cloth, BLACK if ghost else WRAP, bend=.63)
    if name in SHADE+('lich',):
        for i in range(3):
            p = shoulder+v(.004, .022-.036*i, (.006+.021*i)*s)
            m.vane(arm, p+.13*X, p+v(-.204, -.059, s*.105), .079,
                   Y+.69*s*Z, '494047' if ghost else STEEL, BLACK, 7 if ghost else 13, .86)
    if heavy or casting or sling or cut or name == 'skeleton-warrior':
        w = .1 if heavy else .053
        m.oval(fore, flesh, hand, (w, w*1.22, w), 7)
        for i in range(4 if heavy else 3):
            p = hand+v(w*.74, w*.5*(i-1), -.29*s*w)
            m.tube(fore, flesh, p, p+.88*s*w*Z, .26*w, .21*w, 5)
        weapon(m, s, fore, hand)
    else:
        claws(m, fore, hand, flesh, .148 if ghost else .082, VOID if ghost else flesh)
        if name == 'arch-lich':
            m.oval(fore, CYAN, hand+v(.043, .064), (.055, .074, .059), 6, LIGHT)


def shroud(m, chest, shade):
    # A shoulder-wide mantle with nested pleats. The hem recedes toward
    # the spine so knees remain clear through the stride.
    name = m.name
    ghost = name in SHADE
    lord = name == 'vampire-lord'
    ragged = name in GUARD+RISEN or name in ('peasant', 'mummy')
    short = name in ('peasant', 'halfling')+GUARD+RISEN
    height = .93 if not ragged else .59
    low = (.205 if name == 'mummy' else .25) if ragged else .48 if name in SHADE else .192
    root = 0 if ragged else chest
    count = 24
    start = len(m.xyz)
    for k in range(4):
        t = k/3
        for i in range(count):
            angle = .62+(tau-1.24)*i/(count-1)
            drape = sin(angle/2)**2
            bottom = low+.084*sin(i*8)-.089*drape
            if short:
                bottom += .152 if name == 'halfling' else .071
            height_now = bottom*(1-t)+height*t
            x = (-.078 if short else -.21)*drape*(1-t)+(.222-.077*t)*cos(angle)
            z = (.217-.053*t if short else .285-.081*t)*sin(angle)
            inset = .89 if i%2 else 1
            color = '993337' if lord and i in (0, count-1) else shade if i%2 else '4d3e35' if short or name in ('bandit', 'mummy') else BLACK
            m.point(root, v(x*inset, height_now, z*inset), color, CLOTH)
        if k:
            for i in range(count-1):
                a = start+(k-1)*count+i
                m.tris.extend([(a, a+count, a+1), (a+1, a+count, a+count+1)])
    if ghost or name in ('peasant', 'bandit', 'zombie'):
        for i in range(12):
            a = tau*i/12
            d = v(cos(a), 0, sin(a))
            tip = v(-.168 if ghost else -.076, .471+.218*sin(i*2)**2)+.254*d
            m.vane(chest, v(.038, .936)+.091*d, tip, .082, d, shade, BLACK if ghost else '48392e',
                   bend=.83)
    if name in VAMPIRE or name in ('halfling', 'bandit', 'peasant'):
        for s in SIDES:
            m.vane(chest, v(.034, .929, .084*s), v(.134, .53, .017*s),
                   .069, X, shade, BLACK, bend=.93)
        for i in range(5):
            p = v(.138+.008*cos(i), .602+i*.044)
            m.tube(chest, BRASS, p, p+.018*X, .011, .009, 5, METAL)
    if name in GUARD:
        for s in SIDES:
            for i in range(3):
                p = v(-.012, .801+i*.036, .196*s)
                m.loft(chest, RUST if name == 'skeleton-warrior' else '665546',
                       [(p, .097-.014*i, .088, ASH), (p+.014*Y, .111-.014*i, .096),
                        (p+.063*Y, .069-.013*i, .059)], 6, METAL if name != 'skeleton' else 7)
    if name in RISEN:
        for s in SIDES:
            for i in range(5):
                p = v(.158, .606+.048*i, .081*s)
                m.vane(chest, p, p+v(-.138, -.051, .133*s), .046, X+s*Z,
                       '906c57' if name == 'flesh-golem' else '84715b', '493231', 10, .45)
    if name == 'wraith':
        for i in range(16):
            p = v(.014, .655+.292*sin(i*6)**2, .17*cos(i*4))
            m.vane(chest, p, p+v(-.525-.148*sin(i*7), .084-.026*i, .091*cos(i*4)),
                   .035, Z, BLACK, '443f47', bend=1.27)


def walker(name, detail):
    m = Skin(name, .86 if name == 'halfling' else 1.69 if name in LICH or name == 'flesh-golem' else 1.5,
             detail)
    chest = m.bone('Spine', 0, v(0, .557))
    heavy = name == 'flesh-golem'
    ghost = name in SHADE
    bony = name in LICH+GUARD
    flesh = (BONE if bony or name == 'wight' else '282331' if ghost else '958879' if name == 'zombie'
             else '987562' if heavy else 'd7c6c1' if name in VAMPIRE else WRAP if name == 'mummy' else SKIN)
    cloth = {'zombie': '645a4a', 'flesh-golem': '534239', 'arch-lich': '521b2c', 'lich': '404754',
             'vampire-lord': '671320', 'mummy': '897451', 'halfling': '575031', 'peasant': '795d43',
             'skeleton-warrior': '6b3029', 'skeleton': '453f37', 'wight':'423f48',
             'bandit': '47352e'}.get(name, BLACK)
    trim = BRASS if name == 'arch-lich' else VOID if ghost else STEEL
    c = v(.164 if ghost or name == 'zombie' else .042, 1.036 if heavy or name == 'zombie' else 1.071)
    if bony:
        m.loft(chest, ASH, [(v(-.026, .866), .027, .031), (v(-.018, .964), .021, .023),
               (c-.031*X, .03, .038, BONE)], 5, 14)
    else:
        if detail:
            from .necro_body import throat
            throat(m, chest, c, flesh)
        else:
            m.tube(chest, flesh, v(0, .882), c, .072 if not heavy else .127, .062, 7)
    if bony:
        ribs(m, chest, name == 'arch-lich')
    elif not ghost:
        width = .253 if heavy else .203 if name == 'halfling' else .171
        m.loft(chest, flesh if heavy else cloth, [(v(0, .452), .123, width*.87, cloth, 0),
               (v(0, .584), .11, width*.74), (v(-.01, .694), width*.76, width*.88),
               (v(.006, .795), width*.84, width), (v(.004, .873), width*.71, width*1.07),
               (v(.028, .948), .083, .109)], 12, 10 if heavy else CLOTH)
    if ghost or name in LICH:
        robe(m, chest, cloth, trim)
    else:
        for i in range(9):
            a = tau*i/9
            d = v(cos(a), 0, sin(a))
            m.vane(0, v(0, .574)+.106*d, v(0, .362+.057*sin(i*7))+.202*d,
                   .064, d, cloth, DARK if bony else cloth, bend=.451)
    m.loft(0, BELT if not ghost else VOID, [(v(0, .531), .136, .161),
           (v(0, .584), .13, .157)], 12, 7)
    m.vane(0, v(-.091, .584, .114), v(-.186, .376, .198), .032, Z, BLUE, BLUE, TEAM)
    m.oval(0, trim, v(.135, .557), (.023, .034, .032), 5, METAL)
    if m.detail:
        from .necro_body import costume
        costume(m, chest, cloth, flesh)
    elif name not in LICH:
        shroud(m, chest, cloth)
    head = face(m, chest, c, flesh)
    for s in SIDES:
        side = ('735141' if s > 0 else 'a18d79') if heavy else flesh
        if not ghost:
            legs(m, s, side, cloth)
        arms(m, chest, s, side, cloth)
    if name in VAMPIRE:
        cape(m, chest, v(-.087, .913), BLACK if name == 'vampire' else BLOOD)
        for s in SIDES:
            m.loft(chest, BLOOD, [(v(.014, .868, .107*s), .138, .044, BLACK),
                   (v(-.042, .949, .122*s), .126, .037),
                   (v(-.073, 1.021, .129*s), .112, .029),
                   (v(-.143, 1.104, .168*s), .078, .006, VOID)], 7)
            m.vane(chest, v(.124,.908,.146*s), v(-.162,.891,.266*s), .066,
                   Y+.54*s*Z, IRON, BLACK, 13, .92)
            for i in range(4):
                m.vane(chest, v(.082, .943, .074*s), v(.181, .862-.023*i, .016*i*s),
                       .034, X, LINEN, BONE)
    if heavy and not detail:
        for s in SIDES:
            p = v(.01, .873, s*.246)
            m.loft(chest, '805944' if s>0 else '947767', [(p+v(-.061,.059), .106, .119),
                   (p+v(-.036,.109,-.053*s), .114, .121),
                   (p+v(.018,.143,-.15*s), .076, .081)], 9, 10)
            for i in range(6):
                a = p+v(.079, .062-.026*i, s*(.049+.039*sin(i*.61)))
                m.tube(chest, '472b28', a-.034*X, a+.039*X+.017*Y, .006, n=4)
        for s in SIDES:
            m.oval(chest, '887053' if s > 0 else 'af9089', v(.138, .821, .119*s), (.079, .108, .118), 8)
        for i in range(8):
            p = v(.169+.038*sin(i*.36), .687+i*.027, .032*sin(i*.57))
            m.tube(chest, BLACK, p-.037*Z, p+.034*Z+.012*Y, .006, n=4)
            p = c+v(.065-.0013*(i-4)**2, -.059+i*.018, .013)
            m.tube(head, VOID, p-.015*Z, p+.015*Z+.01*Y, .004, n=4)
    if name == 'mummy' and not detail:
        for i in range(6):
            p = v(.007, .584+.054*i)
            m.loft(chest, 'b69e73' if i % 2 else WRAP,
                   [(p, .123+.004*i, .169), (p+.048*Y, .139+.003*i, .18)],
                   9, CLOTH, Y+(.21 if i%2 else -.15)*Z, X)
        m.tube(chest, '8e7851', v(.025, .868), v(.025, .954), .194, .114, 10, 7)
        for s in SIDES:
            for i in range(3):
                p = v(.152, .882-.114*i, .065*s)
                m.vane(chest, p, p+v(-.306, -.235, .168*s), .043, s*Z, WRAP, ASH, bend=.73)
    if name == 'halfling':
        if not detail:
            for s in SIDES:
                m.vane(chest, v(.072, .913, s*.127), v(.158, .61, -.069*s),
                       .069, X, '98734e', BELT, 7, .69)
                for i in range(3):
                    p = v(.146, .78-.052*i, s*(.112-.033*i))
                    m.tube(chest, BRASS, p, p+.025*X, .014, .011, 5, METAL)
        for i in range(0 if detail else 11):
            a = i*tau/12
            m.oval(head, '603824', c+v(.072*cos(a), .083+.014*cos(i*4), .067*sin(a)),
                   (.039, .048, .041), 6, FUR)
        for s in SIDES:
            m.oval(0, BELT, v(.068, .491, s*.17), (.071, .108, .069), 7)
            m.oval(0, BRASS, v(.118, .516, s*.208), (.015, .018, .017), 5, METAL)
    if name == 'arch-lich':
        for i in range(-3, 4):
            p = c+v(-.087, -.039, i*.021)*(.81 if detail else 1.)
            if detail:
                p += v(.006,-.025)
            m.vane(head, p, p+v(-.041, .234-.022*abs(i), .044*i), .014, -X,
                   BRASS, 'dcc39d', METAL, .77)
    # Bend the torso over the leading foot. Transform the motion pivots
    # with the bind pose so the shoulders still follow the spine.
    lean = {'zombie': .248, 'skeleton': .14, 'skeleton-warrior': .085, 'bandit': .249,
            'peasant': .151, 'flesh-golem': .159, 'mummy': .053, 'wight': .11, 'wraith': .11}
    if name in lean:
        def bent(p, joint):
            shift = p[1]-.538
            # Keep each weapon straight where it crosses the hips.
            if not joint.startswith(('Polearm_', 'Sword_')):
                shift = max(0., shift)
            return p+X*lean[name]*shift
        m.xyz = [bent(p, m.joints[bones[0]][0]) for p, bones in zip(m.xyz, m.bones)]
        m.joints = [(joint, parent, bent(p, joint)) for joint, parent, p in m.joints]
    if detail:
        from .necro_body import tailor
        tailor(m)
        m.round_lofts()
    return m


def crawler(name, detail):
    savage = name == 'alghoul'
    m = Skin(name, 1.57 if savage else 1.42, detail)
    flesh = '785846' if savage else '84766c'
    chest = m.bone('Spine', 0, v(-.211, .388))
    m.loft(chest, flesh, [(v(-.396, .526), .067, .096, flesh, 0),
           (v(-.296, .561), .139, .154, flesh, 0), (v(-.174, .618), .149, .133),
           (v(-.079, .655), .126, .154), (v(.056, .726), .184, .185),
           (v(.149, .743), .208, .226), (v(.235, .741), .197, .214),
           (v(.308, .724), .119, .137)], 12, 10, X, Y)
    neck = m.bone('Bite', chest, v(.212, .707))
    c = v(.481, .706)
    m.loft(neck, flesh, [(v(.167, .785), .141, .122), (v(.296, .801), .105, .121),
           (v(.403, .764), .081, .092), (c, .072, .065)], 9, 10, X, Y)
    head = face(m, neck, c, flesh)
    if detail:
        from .necro_fauna import haunches
        haunches(m, chest, neck, head, c, flesh, savage)
        m.round_lofts()
        return m
    for i in range(5):
        p = c+v(-.105+.04*i, .066)
        m.spike(head, ASH, p, p+v(-.106, .075-.009*i), .023, 10)
    for i in range(8):
        p = v(.248-.071*i, .939-.031*i-.014*(i-2)**2*.23)
        m.oval(chest, ASH, p, (.061, .043, .048), 5)
        if savage:
            m.vane(chest, p-.024*Y, p+v(-.225, .191-.014*i), .039, Y, ASH, BONE, 14, 1.41)
    for s in SIDES:
        hip = v(-.249, .537, .114*s)
        knee = v(-.026-.042*s, .252, .196*s)
        ankle = v(-.369-.071*s, .127, .217*s)
        leg = m.bone('Haunch', 0, hip, s)
        shank = m.bone('Hock', leg, knee, s)
        m.loft(leg, flesh, [(hip+v(-.095, .062), .068, .069), (hip, .126, .135),
               (.69*hip+.31*knee+.017*X, .123, .131), (.34*hip+.66*knee, .081, .097),
               (knee-.036*Y, .056, .059)], 9, 10, knee-hip, Z)
        m.loft(shank, flesh, [(knee+.038*X, .052, .05), (knee, .077, .081),
               (.68*knee+.32*ankle, .072, .077), (.27*knee+.73*ankle, .039, .042),
               (ankle, .045, .052)], 8, 10, ankle-knee, Z)
        m.tube(shank, flesh, ankle, ankle+v(.072, -.049), .049, .043)
        claws(m, shank, ankle+v(.108, -.022), flesh, .084)
        hinge = v(.186, .746, .184*s)
        elbow = v(.079-.061*s, .428, .303*s)
        reach = .179 if savage else .13
        hand = v(.371-.132*s, .066+.46*reach, .32*s)
        arm = m.bone('Foreleg', chest, hinge, s)
        wrist = m.bone('Talon', arm, elbow, s)
        m.loft(arm, flesh, [(hinge+.146*Y, .049, .06), (hinge+.071*Y, .117, .132),
               (hinge-.011*Y, .124, .143), (.64*hinge+.36*elbow, .103, .097),
               (.19*hinge+.81*elbow, .057, .078), (elbow, .059, .062)], 8, 10, elbow-hinge, Z)
        m.loft(wrist, flesh, [(elbow-.041*X, .041, .052), (elbow, .064, .081),
               (.72*elbow+.28*hand, .062, .074), (.35*elbow+.65*hand, .036, .041),
               (hand, .037, .033)], 8, 10, hand-elbow, Z)
        claws(m, wrist, hand, flesh, reach)
        for i in range(4):
            root = v(-.081+.044*i, .721+.036*i, (.127+.018*i)*s)
            m.vane(chest, root, root+v(.068, -.201, .008*s), .036, s*Z,
                   ASH, flesh, bend=1.36)
            if savage:
                root = hinge+v(.039-.037*i, .061, .065*s)
                m.spike(arm, BONE, root, root+v(-.107, .186-.022*i, .098*s), .041)
        for i in range(3):
            p = hinge+v(.061-.025*i, .071, s*(.059+.058*sin(.62*i)))
            m.vane(arm, p, elbow+v(.048-.038*i, -.029, .054*s), .027, s*Z,
                   '9e8776', flesh, 10, .65)
            m.vane(wrist, elbow+v(.064-.026*i, .037, .058*s),
                   hand+v(.024-.009*i, -.004, .037*s), .02, s*Z, flesh, '624539', 10, .83)
        for i in range(7):
            p = v(-.143+.052*i, .776+.025*i, (.133+.013*i)*s)
            m.vane(chest, p, p+v(.048, -.229, -.013*s), .022, s*Z,
                   'c6ac8a', flesh, 10, 1.24)
        m.vane(arm, hinge+.11*s*Z, elbow+.06*s*Z, .017, s*Z, BLUE, BLUE, TEAM, .48)
    return m


def spider(name, detail):
    pale = name == 'fate-weaver'
    m = Skin(name, 2.26 if pale else 2.09, detail)
    plate, rim = ('ceb795', '957145') if pale else ('3c3637', '66534d')
    thorax = m.bone('Spine', 0, v(-.101, .464))
    belly = m.bone('Tail', 0, v(-.101, .51))
    m.loft(belly, plate, [(v(-.76, .936), .087, .108, rim), (v(-.699, .907), .224, .218),
           (v(-.61, .874), .319, .341), (v(-.487, .842), .382, .38), (v(-.37, .821), .369, .381),
           (v(-.27, .816), .339, .356), (v(-.144, .735), .272, .253),
           (v(-.066, .456), .091, .124, VOID)], 16, 14, X, Y)
    m.oval(thorax, BLACK, v(.152, .509), (.356, .258, .253), 11)
    m.oval(thorax, plate, v(.174, .589), (.313, .229, .241), 10, METAL)
    head = m.bone('Bite', thorax, v(.322, .521))
    if detail:
        from .necro_fauna import carapace
        carapace(m, thorax, belly, head, plate, rim, pale)
        m.round_lofts()
        return m
    m.loft(head, plate, [(v(.298, .508), .088, .141), (v(.409, .497), .16, .202),
           (v(.51, .467), .14, .197), (v(.589, .464), .096, .128)], 12, 14, X, Y)
    for s in SIDES:
        for i in range(6):
            p = v(.453-.076*i, .629+.041*i-.007*i*i, s*(.102+.014*i))
            m.vane(thorax, p, p+v(-.173, .132-.014*i, .093*s),
                   .067, Y+s*Z, plate, rim, 13, .52)
            p = v(.59-.014*i, .493+.029*(i%2), s*(.046+.025*i))
            m.spike(head, rim, p, p+v(.058, -.097-.012*i, .013*s), .021)
    # Bone mask in relief on the forward slope of the abdomen.
    mark = 'ecdbb9' if pale else '87796a'
    origin = v(-.204, 1.014)
    axis = unit(v(.72, -.69))
    normal = unit(v(.69, .72))
    m.loft(belly, mark, [(origin-.244*axis, .038, .103),
           (origin-.133*axis, .077, .206), (origin, .093, .219),
           (origin+.119*axis, .073, .171), (origin+.196*axis, .031, .092)], 16, 14, axis, normal)
    for i in range(-3, 4):
        p = origin+.139*axis+.059*normal+.025*i*Z
        m.tube(belly, mark, p, p+.099*axis, .017, .013, 6, 14)
    for s in SIDES:
        eye = origin+.046*normal+.093*s*Z
        m.oval(belly, VOID, eye+.017*normal, (.054, .061, .067), 10)
        m.vane(belly, eye+.035*normal-.051*axis-.074*s*Z,
               eye-.018*normal-.084*axis+.099*s*Z, .031, normal, mark, rim, 14, .27)
        m.spike(belly, VOID, origin+.098*axis+.077*normal+.021*s*Z,
                origin+.023*axis+.101*normal, .023, 14)
        for i in range(7):
            p = v(-.624+.077*i, 1.064-.017*i, s*(.186+.036*sin(i*.62)))
            m.vane(belly, p, p+v(.072, -.384, .149*s), .089, s*Z,
                   '812336' if pale else plate, BLACK, 7, .45)
            m.spike(belly, rim, p, p+v(-.121, .122, .06*s), .043)
        for i in range(3):
            a = v(-.535+.086*i, .863-.038*i, s*.219)
            m.vane(belly, a, a+v(-.193, -.262, s*.106), .069, s*Z,
                   BLUE if i == 1 else rim, BLACK, TEAM if i == 1 else METAL, .34)
        for i in range(4):
            pos = v(.604-.023*i, .531+.023*(i % 2), s*(.052+.039*i))
            r = .024 if i == 0 else .017
            m.oval(head, VOID, pos, (r, r, r), 7)
            m.oval(head, CYAN, pos+v(.54*r, .24*r, s*.28*r), (.61*r, .67*r, .57*r), 6, LIGHT)
        root = v(.548, .421, s*.083)
        jaw = m.bone('Jaw', head, root, s)
        m.tube(jaw, BLACK, root, root+v(.106, -.064, .053*s), .076, .054, 7)
        m.vane(jaw, root+v(.082, -.018, .059*s), root+v(.142, -.232, -.049*s),
               .045, X, rim, BONE, METAL, 1.03)
        for i, (x, y, z) in enumerate(((.687, .85, .379), (.276, .989, .565),
                                        (-.159, .911, .567), (-.584, .867, .428))):
            hip = v(.323-.117*i, .521, .144*s)
            knee = v(x, y, z*s)
            end = v(x*1.14+.025, .192, (z+.137)*s)
            toe = v(x*1.11, .005, (z+.103)*s)
            # Alternating legs on each side carry the abdomen on opposite beats.
            side = s if i % 2 else -s
            leg = m.bone('Shoulder', thorax, hip, side, str(i))
            shank = m.bone('Wrist', leg, knee, side, str(i))
            hook = m.bone('Toe', shank, end, side, str(i))
            m.oval(leg, rim, hip+.046*s*Z, (.096, .084, .092), 7, METAL)
            m.tube(leg, BLACK, hip, knee, .054, .061, 8)
            m.loft(leg, plate, [(.8*hip+.2*knee, .057, .055), (.69*hip+.31*knee, .084, .081, rim),
                   (.43*hip+.57*knee, .071, .064), (.12*hip+.88*knee, .048, .052)], 8, 14, knee-hip, X)
            m.loft(shank, plate, [(knee+.052*Y, .036, .039),
                   (knee, .078, .076, rim), (knee-.073*Y, .082, .091),
                   (.66*knee+.34*end, .059, .053),
                   (.54*knee+.46*end+.022*s*Z, .087, .082, rim),
                   (.5*knee+.5*end+.024*s*Z, .081, .076),
                   (.31*knee+.69*end+.024*s*Z, .061, .053),
                   (end, .029, .026)], 9, 14, end-knee, X)
            for j in range(3):
                p = knee+(.053+.112*j)*(end-knee)
                m.vane(shank, p+.054*s*Z, p+v(.033, -.207, .109*s), .032,
                       Z*s, plate, rim, 13, .73)
            p = knee*.81+hip*.19
            m.vane(leg, p, p+v(-.121, -.48, .016*s), .061, s*Z,
                   '802234' if pale else BLACK, VOID, bend=.47)
            m.tube(shank, BLACK, .35*knee+.65*end, end, .049, .029, 7)
            m.tube(shank, rim, .44*knee+.56*end, .37*knee+.63*end, .057, .055, 7, METAL)
            m.loft(hook, rim, [(end+.019*Y, .026, .027), (end-.041*Y+.014*s*Z, .032, .034),
                   (.51*end+.49*toe+.023*s*Z, .023, .025), (toe, .002, .002, VOID)], 6, 14, -Y, X)
            if pale:
                m.spike(shank, BONE, knee, knee+v(-.057, .141, .059*s), .055)
                for j in range(3):
                    p = knee+(end-knee)*(.154+.126*j)
                    m.spike(shank, rim, p, p+v(.019, -.102, .084*s), .032)
    return m


def cavalry(name, detail):
    death = name == 'death-knight'
    m = Skin(name, 1.81, detail)
    coat = '27232b'
    trim = '681525' if death else '433c45'
    barrel(m, coat, [(-.448, .537, .083, .097), (-.361, .521, .192, .172),
                     (-.162, .502, .156, .165), (.068, .473, .176, .171),
                     (.218, .501, .211, .184), (.349, .508, .105, .092)])
    tail = m.bone('Tail', 0, v(-.39, .629))
    neck = m.bone('Neck', 0, v(.217, .555))
    m.loft(neck, coat, [(v(.231, .536), .133, .157, coat, 0), (v(.233, .657), .153, .15),
           (v(.251, .756), .162, .127), (v(.289, .829), .147, .116),
           (v(.338, .889), .127, .111), (v(.409, .961), .097, .082)], 12, FUR)
    for i in range(11):
        p = v(.38-.023*i, .993-.028*i, .016*sin(i))
        m.vane(neck, p, p+v(-.232+.027*sin(i), .065-.019*i), .061, Z, BLACK, VOID, FUR, .44)
        p = v(-.389, .612, .01*(i-5))
        m.vane(tail, p, p+v(-.287+.073*sin(i), -.426+.063*cos(i), .007*i),
               .081, Z, BLACK, VOID, FUR, .36)
    head = m.bone('Rein', neck, v(.41, .896))
    muzzle = v(.635, .709)
    m.loft(head, coat, [(v(.362, .958), .074, .083), (v(.416, .931), .089, .113),
           (v(.465, .887), .103, .129), (v(.505, .854), .091, .102),
           (v(.562, .819), .074, .082), (v(.587, .774), .059, .069),
           (muzzle, .076, .081), (muzzle+v(.022, -.038), .056, .054, VOID)], 12, FUR, X-Y, Z)
    m.tube(head, trim, muzzle-v(.049, -.052), muzzle-v(.023, -.021), .089, .103, 9, METAL)
    m.oval(0, BOOT, v(-.061, .632), (.248, .109, .206), 9)
    if death:
        m.loft(head, IRON, [(v(.419, 1.016), .107, .044), (v(.534, .956), .126, .059),
               (muzzle+v(.032, .075), .058, .042, trim)], 8, METAL, X-Y, Z)
        m.oval(0, BLACK, v(.236, .51), (.202, .265, .232), 9, METAL)
        for i in range(4):
            p = v(.273+.027*i, .652+.059*i)
            m.loft(neck, IRON, [(p, .196-.013*i, .171-.007*i, trim),
                   (p+.014*Y, .202-.013*i, .176-.007*i),
                   (p+v(.047, .102), .151-.015*i, .145-.008*i)], 10, METAL)
    seat = v(-.08, .699)
    rider = m.bone('Rider', 0, seat)
    throat = seat+v(.047, .354)
    helm = m.bone('Skull', rider, throat)
    if detail:
        from .necro_fauna import knight
        knight(m, rider, helm, neck, tail, head, throat, muzzle, seat, trim, coat, death)
        m.round_lofts()
        return m
    m.loft(rider, BLACK, [(seat, .118, .133), (seat+.097*Y, .106, .12, trim),
           (seat+v(.033, .21), .132, .153), (seat+v(.035, .292), .127, .159),
           (throat, .087, .108, IRON)], 10, METAL)
    cape(m, rider, throat-.069*X, trim if death else BLACK, True)
    m.loft(helm, BLACK, [(throat, .079, .081), (throat+v(.036, .033), .107, .087, IRON),
           (throat+v(.029, .083), .111, .099), (throat+v(.021, .103), .104, .097, VOID),
           (throat+v(.018, .128), .119, .108), (throat+.17*Y, .094, .092),
           (throat+.202*Y, .064, .071), (throat+.216*Y, .033, .031, IRON)], 12, METAL)
    m.loft(helm, IRON, [(throat+v(.018, .112), .131, .119),
           (throat+v(.017, .124), .133, .121, '796e67'),
           (throat+v(.011, .149), .11, .099, BLACK)], 12, METAL)
    m.vane(helm, throat+v(.143, .137), throat+v(.131, -.023), .024, X, IRON, DARK, METAL, .74)
    for s in SIDES:
        horse_leg(m, coat, s, False, death)
        horse_leg(m, coat, s, True, death)
        ear = v(.406, .972, .051*s)
        bit = muzzle+v(-.042, .027, .091*s)
        m.spike(head, coat, ear, ear+v(.036, .144, .046*s), .039, FUR)
        m.tube(head, BLACK, ear, bit, .022, .016)
        m.oval(head, CYAN, v(.496, .913, .098*s), (.024, .012, .012), 7, LIGHT)
        m.vane(head, v(.544, .911, .09*s), v(.413, .964, .111*s),
               .035, Y+s*Z, IRON, BLACK, 13, .78)
        m.tube(head, trim, bit, bit+.028*s*Z, .033, .022, 7, METAL)
        for i in range(3):
            p = throat+v(.132-.012*i, .054, s*(.024+.023*i))
            m.vane(helm, p+.016*Y, p-.034*Y, .007, X, VOID, VOID, METAL)
        if not death:
            for i in range(5):
                p = v(-.173-.052*i, .682-.01*i, s*(.149+.013*i))
                m.vane(0, p, p+v(-.219, -.349-.023*i, .067*s),
                       .09, s*Z, IRON, BLACK, 13, .66)
                m.vane(0, p, p+v(-.301, -.43-.041*i, .049*s),
                       .079, s*Z, BLACK, VOID, 7, .39)
        m.oval(head, VOID, muzzle+v(.059, .007, s*.056), (.018, .028, .016), 6)
        m.vane(helm, throat+v(.144, .091, .013*s), throat+v(.094, .106, .094*s),
               .011, X+s*Z, CYAN, CYAN, LIGHT, .45)
        if death:
            p = throat+v(-.016, .156, .086*s)
            q = p+v(-.073, .038, .103*s)
            m.tube(helm, IRON, p, q, .042, .029, 6, METAL)
            m.spike(helm, STEEL, q, q+v(.027, .131, .033*s), .031)
            m.oval(0, IRON, v(-.328, .519, .115*s), (.188, .224, .104), 9, METAL)
        knee, boot = v(.049, .552, .241*s), v(-.051, .349, .241*s)
        m.tube(0, BLACK, seat+.087*s*Z, knee, .087, .071, 8, METAL)
        m.tube(0, IRON, knee, boot, .062, .043, 8, METAL)
        m.oval(0, trim, knee, (.082, .083, .063), 7, METAL)
        m.oval(0, VOID, boot+.047*X, (.106, .059, .047), 7)
        m.vane(0, seat+.148*s*Z, boot+v(-.086, -.073, .044*s), .054, s*Z, BLUE, BLUE, TEAM, .55)
        hinge = throat+v(-.009, -.063, s*.154)
        arm = m.bone('Arm', rider, hinge, s) if s > 0 else rider
        elbow = hinge+v(-.032, -.167, .063*s)
        hand = elbow+v(.151, .029, .054*s)
        m.tube(arm, BLACK, hinge, elbow, .079, .052, 7, METAL)
        m.tube(arm, IRON, elbow, hand, .067, .038, 7, METAL)
        m.oval(arm, BLACK, hand, (.061, .065, .058), 7, METAL)
        m.loft(arm, IRON, [(hinge-.084*Y, .103, .106, trim), (hinge-.053*Y, .116, .114),
               (hinge+.046*Y, .092, .089), (hinge+.077*Y, .054, .051, BLACK)], 9, METAL)
        if death:
            for i in range(3):
                p = hinge+v(.066-.061*i, .03, s*.045)
                m.spike(arm, IRON, p, p+v(-.037, .106, .086*s), .037)
        # Layered faulds, ragged caparison and neck armour hide the saddle seam.
        cloth = trim if death else BLACK
        for i in range(13):
            x = -.471+.062*i
            p = v(x, .666-.092*cos(i*.56), .172*s)
            q = v(x-.132, .154+.132*sin(i*7)**2, .227*s)
            m.vane(0, p, q, .079, s*Z, cloth, BLACK, bend=.39)
            m.vane(0, p+.021*s*Z, .36*p+.64*q+.047*s*Z, .076, s*Z,
                   IRON, trim, 13, .88)
        for i in range(8):
            p = v(.281+.018*i, .641+.036*i, s*(.176-.009*i))
            m.vane(neck, p, p+v(-.207, -.074, -.026*s), .054, s*Z, IRON, BLACK, 13, .6)
            m.spike(neck, IRON, p-.092*X, p+v(-.174, .083, .032*s), .03)
        for i in range(4):
            p = hinge+v(.012, .023-.031*i, .053*s)
            m.vane(arm, p+.057*X, p+v(-.171, -.096, .073*s), .062, s*Z,
                   '746765', IRON, 13, .88)
            p = v(.058-.018*i, .516-.043*i, s*.29)
            m.vane(0, p+.062*X, p+v(-.103, -.058), .048, s*Z, IRON, BLACK, 13, .58)
        p = throat+v(.058, -.112, .076*s)
        m.vane(rider, p, p+v(-.251, .101, .152*s), .07, Y, trim, BLACK, bend=.59)
        if s < 0:
            for j in SIDES:
                m.tube(arm, BOOT, hand, bit+.091*(j+1)*Z, .009, n=4, tip=head)
        elif death:
            blade(m, m.bone('Sword', arm, hand), hand, v(.537, -.844), .758, '79737a', IRON)
        else:
            lance = m.bone('Joust', arm, hand)
            axis = unit(v(.38, .93))
            tip = hand+.946*axis
            m.tube(lance, VOID, hand-.413*axis, tip, .033, .018, 8)
            m.spike(lance, IRON, tip, tip+.262*axis, .043)
            m.tube(lance, DARK, hand+.056*axis, hand+.178*axis, .074, .035, 8, METAL)
            flag = m.bone('Pennon', lance, tip)
            m.vane(flag, tip, tip-v(.336, .16), .057, Z, BLACK, IRON, CLOTH, .34)
    return m
