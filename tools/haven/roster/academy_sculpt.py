"""Close battle meshes for Academy stone and iron. Both sizes use the guard pivots."""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, EDGE, GOLD, LIGHT, METAL, SIDES, TEAM, X, Y, Z,
                  blend, curved_sections, unit, v)

STONE, POLISHED = 14, 13
SILVER, CAVITY = 'd4dae3', '100e15'


def sweep(m, bone, paint, path, radii, n=8, finish=STONE, edge=None, across=None):
    """Transport a cross-section along a bent horn, curled finger or rolled lip."""
    if finish == STONE or (finish in (METAL, POLISHED) and len(path) >= 5):
        controls = [(p, r, r) if np.isscalar(r) else (p, *r)
                    for p, r in zip(path, radii, strict=True)]
        smooth = curved_sections(controls, 3 if finish == STONE else 2, paint)
        path = [row[0] for row in smooth]
        radii = [row[1:3] for row in smooth]
        if finish == STONE:
            n *= 2
    first = len(m.xyz)
    for i, (p, r) in enumerate(zip(path, radii, strict=True)):
        d = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        if across is None or abs(np.dot(d, across)) > .999:
            across = Z if abs(d[2]) < .9 else X
        across = unit(across-d*np.dot(d, across))
        back = np.cross(d, across)
        a, b = (r, r) if np.isscalar(r) else r
        for j in range(n):
            angle = tau*j/n
            col = edge if edge and (i == len(path)-1 or j == 0) else paint
            m.point(bone, p+a*cos(angle)*across+b*sin(angle)*back, col, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = first+(len(path)-1)*n
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])


def spindle(m, bone, paint, a, b, rx, rz, n=10, finish=STONE, across=Z, edge=None):
    d = unit(b-a)
    if abs(np.dot(d, across)) > .97:
        across = X
    m.loft(bone, paint, [(a+(b-a)*t, rx*r, rz*r, edge if edge and t > .8 else paint)
                         for t, r in ((0, .22), (.1, .61), (.32, .94), (.56, 1),
                                     (.78, .83), (.94, .46), (1, .16))], 2*n, finish, d, across,
           smooth=3)


def fissure(m, joint, path):
    # Split the obsidian along the line of tension. Keep the edges irregular.
    sweep(m, joint, '489feb', path, [.001 if i in (0, len(path)-1) else .0045
          for i in range(len(path))], 4, LIGHT, 'a0efff')


def grotesque(m, head, jaw, c, black, stone, rim, dark):
    # A receding forehead, hollow eye line and flaring zygomatic arch.
    rows = [(-.092, .021, .097, .082, dark), (-.066, .01, .119, .108, stone),
            (-.033, .009, .121, .122, stone), (-.016, .001, .115, .123, dark),
            (.009, -.009, .117, .119, dark), (.034, -.003, .13, .121, stone),
            (.064, -.004, .127, .117, stone), (.087, -.013, .108, .096, stone),
            (.11, -.027, .082, .074, stone), (.122, -.038, .047, .049, rim)]
    m.loft(head, stone, [(c+v(x, h), d, w, col) for h, x, d, w, col in rows], 30, STONE, smooth=3)
    # Mouth cavity is anchored to the jaw so the dark palate opens with it.
    m.loft(jaw, CAVITY, [(c+v(.096, -.106), .078, .074), (c+v(.088, -.074), .089, .086),
                          (c+v(.074, -.043), .091, .083)], 12, STONE)
    m.loft(jaw, stone, [(c+v(.133, -.164), .019, .025, dark),
                       (c+v(.113, -.143), .045, .046), (c+v(.105, -.126), .064, .066, rim),
                       (c+v(.081, -.112), .096, .081), (c+v(.084, -.093), .092, .085, dark)],
           22, STONE, smooth=3)
    m.loft(head, stone, [(c+v(.126, -.076), .042, .054, dark), (c+v(.121, -.065), .064, .077),
                         (c+v(.127, -.043), .064, .061), (c+v(.134, -.031), .062, .045, rim),
                         (c+v(.128, -.018), .044, .031), (c+v(.111, .018), .023, .016, rim)],
           24, STONE, smooth=3)
    for s in SIDES:
        eye = c+v(.107, .002, .071*s)
        spindle(m, head, CAVITY, eye+v(.03, -.009, -.044*s), eye+v(-.038, .018, .046*s),
                .022, .028, 8, across=Y)
        spindle(m, head, '94dfff' if black else '69615b', eye+v(.034, -.007, -.033*s),
                eye+v(-.006, .012, .038*s), .01, .015, 8, LIGHT if black else STONE, Y)
        if not black:
            m.oval(head, CAVITY, eye+v(.028, .003, .002*s), (.006, .009, .008), 6, STONE)
        # Project the two planes of the scowl past the eye sockets.
        sweep(m, head, stone, [c+v(.134, .011, .005*s), c+v(.131, .023, .044*s),
              c+v(.101, .053, .088*s), c+v(.054, .061, .128*s), c+v(-.011, .047, .155*s)],
              [.021, (.029, .026), (.037, .033), .027, .005], 9, edge=rim, across=Y)
        sweep(m, head, stone, [c+v(.153, -.042, .047*s), c+v(.113, -.027, .081*s),
              c+v(.083, -.018, .117*s), c+v(.021, -.009, .132*s)],
              [.012, .019, .024, .012], 8, edge=rim, across=Y)
        spindle(m, jaw, stone, c+v(.005, -.016, .096*s), c+v(.098, -.129, .054*s),
                .038, .042, 9, edge=dark)
        # Nostrils and individually seated, irregular upper and lower teeth.
        spindle(m, head, stone, c+v(.177, -.061, .031*s), c+v(.166, -.025, .029*s),
                .02, .022, 8, edge=rim)
        m.oval(head, CAVITY, c+v(.19, -.049, .032*s), (.008, .01, .009), 10, STONE)
        sweep(m, head, stone, [c+v(.113,-.018,.066*s), c+v(.141,-.031,.066*s),
              c+v(.153,-.044,.059*s), c+v(.143,-.059,.071*s), c+v(.109,-.067,.095*s)],
              [.008,.013,.012,.008,.003], 7, edge=rim)
        sweep(m, jaw, stone, [c+v(.17,-.092,0), c+v(.166,-.089,.036*s),
              c+v(.142,-.087,.068*s), c+v(.103,-.081,.089*s), c+v(.072,-.067,.101*s)],
              [.009,.01,.012,.016,.009], 7, edge=rim)
        for i in range(3):
            root = c+v(.109-.019*i, .047+.018*i, .026*s)
            sweep(m, head, stone, [root-.024*s*Z, root+.009*X, root+v(-.007,.014,.028*s)],
                  [.005,.008,.003], 5, edge=rim)
        for j in range(5):
            f = (j+.5)/5
            p = c+v(.179-.049*f*f, -.068+.013*f*f, .078*s*f)
            length = .035 if j == 2 else .019+.005*(j % 2)
            sweep(m, head, rim, [p, p+v(.004, -.011), p+v(-.003, -length)],
                  [.009, .008, .001], 6)
            q = p+v(-.009, -.033, .006*s)
            m.spike(jaw, rim, q, q+.019*Y, .0075, STONE, 6)
        # Recessed cup bounded by a folded rim. The top continues into a pointed ear.
        rim_path = [c+v(x, y, z*s) for x, y, z in
                    [(.042, .035, .097), (-.018, .061, .15), (-.137, .111, .226),
                     (-.082, .049, .201), (-.043, -.011, .166), (.008, -.038, .116),
                     (.038, -.027, .096)]]
        sweep(m, head, stone, rim_path, [.023, .019, .003, .014, .016, .021, .018], 7, edge=rim)
        center = c+v(-.037, .021, .146*s)
        first = m.point(head, center, dark, STONE)
        m.point(head, center-.029*X, stone, STONE)
        for p in rim_path:
            m.point(head, p, stone, STONE)
        for j in range(len(rim_path)):
            a, b = first+2+j, first+2+(j+1) % len(rim_path)
            if s > 0:
                a, b = b, a
            m.tris.extend([(first, a, b), (first+1, b, a)])
        m.vane(head, rim_path[-2], rim_path[1], .016, X, dark, rim, STONE, .9)
        # The lower rank has chipped, inward-turning hooks. The black rank
        # has long swept horns with a second curve near each tip.
        horn = c+v(.005, .068, s*.07)
        route = [(-.072, .029, .041), (-.117, .061, .058), (-.147, .129, .078),
                 (-.172, .192, .096), (-.212, .233, .107), (-.271, .255, .124),
                 (-.331, .248, .128)] if black else [
                 (-.034, .023, .031), (-.053, .049, .042), (-.064, .084, .041),
                 (-.057, .12, .029), (-.039, .139, .009), (-.011, .151, -.003)]
        path = [horn]+[horn+v(x, y, s*z) for x, y, z in route]
        radii = [.061, .058, .052, .043, .033, .021, .012, .001] if black else [
                 .06, .053, .048, .037, .026, .016, .002]
        sweep(m, head, stone, path, radii, 12, edge=rim)
        for i in (1, 2, 3):
            p, q = path[i-1], path[i]
            m.tube(head, stone, p*.16+q*.84, q, radii[i]+.003, radii[i]+.002, 18, STONE)


def talons(m, joint, palm, s, stone, rim, dark, front):
    m.loft(joint, stone, [(palm+v(.049, -.081), .108, .096, dark),
                          (palm+v(.05, -.062), .124, .103),
                          (palm+v(.041, -.027), .122, .11), (palm+v(.02, .006), .084, .089),
                          (palm+.043*Y, .061, .071)], 22, STONE, smooth=3)
    for i in (-1.5, -.5, .5, 1.5):
        d = i*s
        tip = palm+v(.167-.021*abs(i), -.04, .066*d)
        start = palm+v(.031, .022, .033*d)
        middle = tip+v(-.054, .011, -.013*d)
        sweep(m, joint, stone, [start, middle-.016*X, middle, middle+.022*X, tip-.015*X, tip],
              [.023, .033, .039, .035, .029, .031], 8, edge=rim)
        sweep(m, joint, dark, [tip-.005*X, tip+v(.026, .003), tip+v(.05, -.013),
                               tip+v(.061, -.036), tip+v(.065, -.05, .006*d)],
              [.023, .025, .017, .008, .001], 7, edge=rim)
    if front:
        thumb = palm+v(.043, -.034, -.078*s)
        sweep(m, joint, stone, [thumb, thumb+v(.028, .007, -.042*s),
              thumb+v(.075, .002, -.071*s), thumb+v(.114, -.021, -.077*s),
              thumb+v(.117, -.056, -.076*s)], [.032, .034, .03, .019, .002], 7, edge=rim)


def stone_wings(m, wing, fan, s, black, stone, rim, dark):
    root, hub = m.joints[wing][2], m.joints[fan][2]
    sweep(m, wing, stone, [root, root*.64+hub*.36-.052*X, .37*root+.63*hub-.062*X,
          hub-.07*Y, hub], [.084, .082, .066, .054, .044], 10, edge=rim)
    sweep(m, fan, stone, [hub, hub+v(.042, .047), hub+v(.082, .048), hub+v(.115, .021)],
          [.049, .038, .017, .002], 10, edge=rim)
    tips = [(-.154, .604, .142), (-.356, .411, .594), (-.376, .232, .891),
            (-.343, .421, 1.045), (-.239, .777, 1.036)] if black else [
            (-.158, .506, .146), (-.463, .125, .236), (-.546, .279, .33),
            (-.62, .539, .389), (-.583, .821, .397)]
    # Define the arched ribs analytically so the membrane shares their path.
    def rib(i, t):
        x, y, z = tips[i]
        arc = v(-.079-.016*i, .048+.019*i, (.071+.011*i)*s)
        return (1-t)*hub+t*v(x, y, z*s)+4*t*(1-t)*arc

    for i in range(5):
        sweep(m, fan, stone, [rib(i, j/8) for j in range(9)],
              [.039, .042, .038, .033, .032, .026, .022, .016, .003], 8, edge=rim)
        if i == 0:
            continue
        def web(u, t):
            # Leave a trailing scallop between every pair of wing fingers.
            f = 4*u*(1-u)
            t *= 1-.201*f*t**3
            return (1-u)*rib(i-1, t)+u*rib(i, t)-v(.009, .017, .044*s)*f*sin(2.94*t)

        nu, nt = 12, 21
        n = unit(np.cross(web(1, .59)-web(0, .59), web(.5, .9)-hub))
        start = len(m.xyz)
        stride = (nu+1)*(nt+1)
        for sign in (-1, 1):
            for j in range(nt+1):
                for k in range(nu+1):
                    p = web(k/nu, .047+.953*j/nt)
                    m.point(fan, p+.009*n*sign, dark if 3 <= k <= 9 else stone, STONE)
        for j in range(nt):
            for k in range(nu):
                a = start+j*(nu+1)+k
                b = a+nu+1
                m.tris.extend([(a, b, a+1), (b, b+1, a+1),
                               (a+stride, a+stride+1, b+stride),
                               (b+stride, a+stride+1, b+stride+1)])
        # Join the rim on all sides for the returning wing stroke.
        border = ([start+i for i in range(nu)]+[start+nu+i*(nu+1) for i in range(nt)]
                  +[start+stride-i-1 for i in range(nu)]+[start+(nt-i)*(nu+1) for i in range(nt)])
        for a, b in zip(border, border[1:]+border[:1]):
            m.tris.extend([(a, b, a+stride), (b, b+stride, a+stride)])
        if black:
            lift = n*np.sign(n[0])*.012
            fissure(m, fan, [web(.53+.048*sin(j*2.7), .32+.047*j)+lift for j in range(13)])
            for j in (3, 7):
                fissure(m, fan, [web(.53+.082*sin(j*2.7), .32+.047*j)+lift,
                                  web(.24, .33+.047*j)+lift, web(.06, .412+.047*j)+lift])
            # A row of alternating incised strokes along each lightning vein.
            if i % 2:
                for j in range(9):
                    t = .439+.042*j
                    u = .51+.027*sin(j)
                    end = u+.193*(-1)**j
                    fissure(m, fan, [web(u,t)+lift, web(.5*(u+end),t+.009)+lift,
                                      web(end,t+.036)+lift])


def stone_sentinel(m, spine, c, head, jaw, limbs, tail, black):
    stone, rim, dark = ('393a49', '7c8294', '181623') if black else ('928981', 'beb6ab', '564e4a')
    m.loft(spine, stone, [(v(-.14, .137), .109, .125, dark, 0), (v(-.153, .288), .188, .194, stone, 0),
           (v(-.119, .456), .152, .163, stone, blend(0, spine, .44)), (v(-.066, .598), .185, .197),
           (v(-.004, .729), .223, .239), (v(.034, .828), .214, .216),
           (v(.116, .906), .159, .143), (v(.18, .942), .111, .126)], 32, STONE)
    m.vane(spine, v(-.079, .897), v(-.26, .449), .061, -X, '2847aa', '385dca', TEAM, .72)
    grotesque(m, head, jaw, c, black, stone, rim, dark)
    for s in SIDES:
        upper, fore, claw, thigh, shin, foot, wing, fan = limbs[s]
        a, b, hand, hip, knee, ankle = (m.joints[j][2] for j in limbs[s][:6])
        side = s*Z
        # Paired pectorals, collar tendons, trapezius, scapula and flank.
        spindle(m, spine, stone, v(.156, .598, .046*s), v(.152, .842, .172*s),
                .122, .102, 12, edge=rim)
        spindle(m, spine, stone, v(.19, .729, .046*s), c+v(-.111, -.001, .106*s),
                .038, .044, 8, edge=rim)
        spindle(m, spine, stone, v(-.242, .626, .101*s), v(.175, .985, .086*s),
                .087, .087, 9, edge=rim)
        for i in range(3):
            spindle(m, spine, stone, v(.033, .462+.058*i, .049*s),
                    v(-.084, .531+.068*i, .17*s), .051, .043, 7)
        # Taper the surfaces into shared joints to avoid seams as the fist strikes.
        m.loft(upper, stone, [(b-.033*Y, .064, .068, dark, blend(upper, fore, .75)),
               (b, .081, .071, stone, blend(upper, fore, .44)), (b+v(.016,.09), .098, .092),
               (a+v(.023,-.113), .116, .094, dark), (a+v(.014,-.065,.024*s), .14, .114),
               (a+.027*Y, .153, .137), (a+v(-.024,.106), .122, .103),
               (a+v(-.043,.149,-.039*s), .063, .064)], 26, STONE)
        spindle(m, upper, stone, b+.061*side, a+v(.073, -.024, .071*s), .057, .088, 10)
        spindle(m, upper, stone, b+.042*X, a+.082*X, .076, .071, 10, edge=rim)
        spindle(m, upper, stone, a+v(.064,-.09,.069*s), a+v(-.031,.137,.033*s), .085, .137, 11)
        m.loft(fore, stone, [(hand, .067, .075), (hand+v(-.041, .095), .063, .064),
               (.52*b+.48*hand, .09, .074), (.77*b+.23*hand, .114, .098),
               (.94*b+.06*hand, .094, .086), (b+Y*.039, .071, .063, dark,
               blend(fore, upper, .71))], 28, STONE)
        spindle(m, fore, stone, b+v(.017,.041,.045*s), hand+v(-.052,.101,.027*s),
                .068, .092, 10, edge=rim)
        for i in range(3):
            middle = .581*b+.419*hand+v(.079-.063*i, 0, (.039+.025*i)*s)
            sweep(m, fore, stone, [b+v(.073-.032*i, .019, (.016+.023*i)*s),
                  .79*b+.21*hand+v(.099-.055*i, .02, (.034+.026*i)*s), middle,
                  hand+v(.039-.037*i, .085, .058*s), hand+.06*side],
                  [.014, .037, .045, .023, .011], 8, edge=rim)
        m.loft(thigh, stone, [(hip-.167*Y, .079, .087, dark), (hip+v(-.035,-.076,.091*s), .157, .139),
               (hip+.132*side, .18, .154), (knee+v(-.078,-.052), .167, .156),
               (knee+v(-.032,.034), .15, .132), (knee+.103*Y, .089, .083),
               (knee+.124*Y, .047, .049)], 24, STONE, smooth=3)
        spindle(m, thigh, stone, hip+v(-.098, -.151, .158*s), knee+.091*Y, .126, .125, 12)
        spindle(m, thigh, stone, hip+v(-.103, -.106, .203*s), knee+.078*side, .089, .079, 9)
        m.loft(shin, stone, [(ankle, .066, .073), (ankle+v(.062, .087, .014*s), .064, .073),
               (knee+v(-.034, -.119, .068*s), .098, .089), (knee+v(.018,-.044,.054*s), .114, .1),
               (knee+v(.044,.045,.009*s), .081, .084)], 24, STONE, smooth=3)
        spindle(m, shin, stone, ankle+.053*side, knee+v(.059, .037, .081*s), .056, .087, 10)
        spindle(m, shin, stone, knee+v(.069,-.071,.074*s), knee+v(.006,.109,.066*s), .078, .082, 10)
        talons(m, claw, hand, s, stone, rim, dark, True)
        talons(m, foot, ankle, s, stone, rim, dark, False)
        if black:
            fissure(m, spine, [v(.255, .769, .127*s), v(.247, .732, .087*s), v(.258, .722, .066*s),
                               v(.245, .689, .042*s), v(.221, .681), v(.178, .617)])
            fissure(m, upper, [a+v(-.096, .077, .103*s), a+v(-.047, .043, .146*s),
                               a+v(.019, -.008, .153*s), a+v(.029, -.079, .133*s)])
            fissure(m, fore, [b+.111*side, b+v(.061, -.076, .129*s),
                               b+v(.061, -.129, .115*s), b+v(.12, -.213, .079*s),
                               hand+v(.004, .098, .067*s)])
        stone_wings(m, wing, fan, s, black, stone, rim, dark)
    sweep(m, tail, stone, [v(-.162, .312), v(-.273, .191), v(-.337, .133),
          v(-.47, .08), v(-.565, .077), v(-.662, .101), v(-.723, .158)],
          [.088, .076, .065, .053, .044, .024, .004], 11, edge=rim)


# The iron set has flared rolled lips and exposed rivets. The silver set has
# a sharp arris on each field and raised gilt foliage following the curvature.
class Forge:
    def __init__(self, m, royal):
        self.m, self.royal = m, royal
        self.mat = POLISHED if royal else METAL
        self.plate, self.trim, self.dark, self.bright = (
            ('c4bcba', 'eab44f', '433842', 'ffe193') if royal
            else ('807679', '936d56', '392c2b', 'c39979'))

    def shell(self, bone, center, profile, peak=0, keel=0, n=32, axis=Y, across=X):
        """Draw the lower lip into a point and raise the centre of a forged plate."""
        m = self.m
        first = len(m.xyz)
        axis = unit(axis)
        across = unit(across-axis*np.dot(axis, across))
        m.loft(bone, self.plate, [(center+axis*h, d, w, col) for h, d, w, col in profile],
               n, self.mat, axis, across)
        if peak or keel:
            for i in range(first, len(m.xyz)):
                facing = max(0, cos(tau*(i-first)/n))
                m.xyz[i] += peak*facing**5*axis+keel*facing**12*across

    def boss(self, joint, p, normal, radius=.011):
        d = unit(normal)
        u = Z if abs(d[2]) < .9 else Y
        self.m.loft(joint, self.trim, [(p+d*radius*t, radius*r, radius*r, col)
            for t, r, col in ((-.23, 1.13, self.dark), (.14, 1.18, self.dark), (.24, 1.05, self.trim),
                              (.43, .95, self.trim), (.78, .65, self.bright), (.88, .33, self.bright))],
            10, self.mat, d, u)

    def studs(self, joint, base, depth, width, count, peak=0, axis=Y, across=X):
        other = np.cross(unit(axis), unit(across))
        for i in range(count):
            angle = tau*i/count
            x, z = cos(angle), sin(angle)
            normal = unit(x*across+z*other)
            self.boss(joint, base+depth*x*across+width*z*other+peak*max(0, x)**5*axis,
                      normal, .0095)

    def foliage(self, bone, p, normal, size, rise=Y, curvature=.25):
        """Emboss an acanthus spray on a curved field. Sweep each leaf up off
        the stem and turn its split tip back over the neighbouring lobe."""
        normal = unit(normal)
        up = unit(rise-np.dot(rise, normal)*normal)
        cross = np.cross(up, normal)

        def at(x, y, depth=0):
            return p+size*(up*y+cross*x+normal*(depth-curvature*(x*x+y*y*.57)))

        sweep(self.m, bone, self.trim, [at(0, h, .018) for h in (-.48, -.21, 0, .28, .5)],
              [size*r for r in (.046, .033, .027, .023, .001)], 8, self.mat, EDGE)
        for t in SIDES:
            for i in range(3):
                root = -.43+.241*i
                fan = (1-.132*i)*t
                points = [at(fan*x, root+y, d) for x, y, d in
                          [(0, 0, .012), (.069, .131, .036), (.177, .212, .048),
                           (.281, .261, .065), (.335, .335, .063), (.305, .412, .05)]]
                sweep(self.m, bone, self.trim, points,
                      [(size*w, size*h) for w, h in ((.021, .014), (.04, .023), (.047, .029),
                       (.059, .031), (.029, .019), (.002, .002))], 8, self.mat, EDGE, up)
                self.m.vane(bone, points[1], at(.294*fan, root+.137, .061), size*.04,
                            normal, BRONZE, EDGE, self.mat, .64)
            self.m.vane(bone, at(0, .129, .016), at(.091*t, .533, .027), size*.05,
                        normal, self.trim, EDGE, self.mat, .76)

    def shield(self, bone, p, depth, width, height):
        """Pointed poleyn or fauld with a recessed field behind a returned rim."""
        m = self.m
        outline = [(0, .66), (.34, .584), (.74, .44), (1, .19), (.97, -.071), (.91, -.29),
                   (.71, -.412), (.51, -.51), (.264, -.668), (0, -.87)]
        outline += [(-z, y) for z, y in outline[-2:0:-1]]
        rings = [(.176, 0, self.plate), (.54, 0, self.plate), (.842, 0, self.plate),
                 (.884, .003, self.trim), (.917, .009, self.bright), (1, .007, self.trim),
                 (1.019, -.002, self.dark), (.994, -.023, self.dark), (.69, -.049, self.dark)]
        peak = m.point(bone, p+X*depth*1.12, self.plate, self.mat)
        for f, lift, col in rings:
            for z, y in outline:
                x = depth*(1.12-.49*(z*f)**2-.29*(y*f)**2-.109*abs(z*f))
                m.point(bone, p+v(x+lift, height*y*f, width*z*f), col, self.mat)
        bottom = m.point(bone, p+.26*depth*X, self.dark, self.mat)
        n = len(outline)
        for i in range(n):
            j = (i+1) % n
            a, b = peak+1+i, peak+1+j
            m.tris.extend([(peak, a, b), (bottom, bottom-n+j, bottom-n+i)])
            for _ in range(len(rings)-1):
                m.tris.extend([(a, a+n, b), (b, a+n, b+n)])
                a, b = a+n, b+n
        if self.royal:
            self.foliage(bone, p+v(1.13*depth, -.054*height), X, height*.91)
        else:
            for s in SIDES:
                self.boss(bone, p+v(.862*depth, .218*height, s*.592*width), X+.64*s*Z)


def helm(f, head):
    m = f.m
    iron, trim, dark = f.plate, f.trim, f.dark
    c = v(.031, 1.063)
    # A fully recessed, blackened liner shows through the cut metal. The visor
    # slit wraps around the temples of the iron suit. The gilt bevor leaves
    # a tapering vertical opening below it.
    f.shell(head, c, [(-.119, .086, .091, dark), (-.102, .096, .102, CAVITY),
            (-.042, .107, .103, CAVITY), (.039, .107, .106, CAVITY),
            (.074, .089, .096, dark)], keel=.001)
    slope = -.026 if f.royal else -.004
    f.shell(head, c, [(.018, .107, .108, CAVITY), (.021, .126, .125, dark),
            (.027, .133, .129, trim if f.royal else iron), (.035, .136, .127, f.bright if f.royal else iron),
            (.043, .131, .124, trim if f.royal else iron), (.048, .128, .123, iron),
            (.061, .123, .12, iron), (.076, .114, .111, iron), (.091, .105, .102, iron),
            (.106, .09, .088, iron), (.121, .068, .069, iron), (.131, .039, .041, iron),
            (.134, .017, .017, iron)], slope, .013 if f.royal else 0, 40)
    def cheek(t, angle, r=0):
        front = max(0, cos(angle))
        d = (.13-.006*t+.013*front**6) if f.royal else .113+.004*(1-t)
        h = -.109+.105*t+.041*max(0, min(1, (abs(angle)-.762)*2.5))**2*t
        if f.royal:
            h -= .026*front**6
        return c+v((d+r)*cos(angle), h, (.119-.007*t+r)*sin(angle))
    n = 48
    gap = .151 if f.royal else .005
    profile = [(0, -.016, dark), (0, .003, trim), (.034, .006, f.bright),
               (.086, .005, trim), (.107, .002, iron), (.74, 0, iron), (.961, .001, iron),
               (1, 0, trim if f.royal else dark), (1, -.016, dark)]
    first = len(m.xyz)
    for i in range(n+1):
        a = gap+i*(tau-2*gap)/n
        for t, r, col in profile:
            m.point(head, cheek(t, a if a <= tau/2 else a-tau, r), col, f.mat)
        if i:
            m.join(first+(i-1)*len(profile), len(profile))
    for j in range(1, len(profile)-1):
        last = first+n*len(profile)
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])
    if f.royal:
        for s in SIDES:
            rail = [cheek(t, gap*s, .003) for t in (0, .085, .27, .61, .94, 1)]
            sweep(m, head, trim, rail, [.008, .009, .006, .007, .01, .007], 10, f.mat, EDGE)
            # Eyebrow scrolls return towards the crown.
            sweep(m, head, trim, [c+v(.15, .005, .006*s), c+v(.138, .024, .044*s),
                  c+v(.11, .049, .079*s), c+v(.063, .056, .114*s),
                  c+v(.028, .077, .105*s)], [.01, .009, .01, .009, .002], 9, f.mat, EDGE)
            f.foliage(head, c+v(.103, .061, .07*s), X+.84*Z*s+.51*Y, .081)
        sweep(m, head, trim, [c+v(.143, .007), c+v(.124, .056), c+v(.088, .112),
              c+v(.036, .143), c+v(-.025, .146), c+v(-.078, .121), c+v(-.119, .066)],
              [(.012,.009), (.013,.018), (.014,.019), (.015,.021), (.014,.02),
               (.01,.015), (.004,.004)], 12, f.mat, EDGE)
    else:
        for s in SIDES:
            for i in range(4):
                a = s*(1.21+.484*i)
                f.boss(head, cheek(.55, a), v(cos(a), 0, sin(a)), .007)


def breastplate(f, spine):
    m = f.m
    iron, trim, dark = f.plate, f.trim, f.dark
    m.loft(spine, dark, [(v(0, .379), .137, .176, dark, 0), (v(0, .51), .156, .184),
                         (v(0, .664), .151, .176), (v(0, .899), .168, .221)], 24, METAL)
    # Overlapping abdominal lames cover the waist through the back swing.
    for i in range(2 if f.royal else 1):
        f.shell(spine, v(0, .571+.064*i), [(-.007,.161,.173,dark), (0,.173,.186,trim),
                (.009,.181,.199,trim), (.017,.184,.198,iron), (.035,.18,.196,iron),
                (.081,.177,.192,iron), (.142,.186,.201,iron), (.146,.161,.176,dark)],
                -.041 if f.royal else 0, .009)
    # A raised midrib sweeps into the keel of the enchanted cuirass.
    peak = -.054 if f.royal else .047
    keel = .024 if f.royal else .007
    f.shell(spine, v(0, .681), [
            (-.027,.179,.197,dark), (-.023,.19,.207,trim), (-.015,.198,.214,trim),
            (-.004,.2,.217,f.bright if f.royal else iron), (.001,.199,.219,iron),
            (.022,.199,.225,iron), (.044,.203,.231,iron), (.089,.209,.242,iron),
            (.124,.214,.249,iron), (.16,.211,.251,iron), (.181,.205,.251,iron),
            (.203,.193,.245,iron), (.222,.178,.228,iron), (.246,.153,.207,iron),
            (.262,.141,.182,iron), (.264,.127,.164,dark)], peak, keel, 48)
    if f.royal:
        f.foliage(spine, v(.237, .758), X, .211, curvature=.366)
        for s in SIDES:
            # Gilded rims follow the arm openings.
            sweep(m, spine, trim, [v(.113,.681,.191*s), v(.155,.73,.162*s),
                  v(.163,.809,.165*s), v(.151,.88,.166*s), v(.092,.932,.177*s),
                  v(.033,.943,.184*s)], [.012,.017,.017,.014,.014,.009], 12, f.mat, EDGE)
            f.foliage(spine, v(.157,.84,.166*s), unit(X+.68*s*Z), .114, Y-.21*s*Z)
    else:
        f.studs(spine, v(0,.691), .202, .22, 25, peak)
        for s in SIDES:
            for i, (x, z) in enumerate(((.121,.18),(.132,.178),(.144,.177),
                                        (.153,.172),(.148,.171),(.129,.166))):
                f.boss(spine, v(x, .719+.034*i, z*s), X+.65*s*Z)
    f.shell(spine, v(0,.925), [(-.023,.153,.166,dark), (-.017,.17,.181,trim),
            (-.008,.173,.183,trim), (.003,.173,.18,iron), (.038,.152,.153,iron),
            (.055,.141,.143,iron), (.064,.136,.136,trim), (.071,.134,.133,trim),
            (.073,.116,.117,dark)], -.029, .003, 36)
    if not f.royal:
        f.studs(spine, v(0,.944), .166, .166, 19, -.029)
    f.shell(0, v(0,.416), [(-.014,.146,.212,dark), (-.008,.173,.225,trim),
            (.012,.181,.231,iron), (.048,.181,.221,iron), (.117,.169,.196,iron),
            (.154,.163,.186,dark)], -.057)
    f.shield(0, v(.095,.47), .114, .126, .145)
    f.shell(spine, v(0,.559), [(-.022,.177,.201,dark), (-.014,.19,.211,trim),
            (.003,.193,.214,iron), (.026,.19,.208,iron), (.029,.187,.209,trim),
            (.034,.179,.199,dark)], -.013)
    if not f.royal:
        f.studs(spine, v(0,.569), .194, .212, 18, -.013)
    m.vane(spine, v(-.189,.904), v(-.201,.576), .079, -X, '2847aa', '385dca', TEAM, .51)


def sabaton(f, s, thigh, shin, foot):
    m = f.m
    hip, knee, ankle = [m.joints[j][2] for j in (thigh, shin, foot)]
    iron, trim, dark = f.plate, f.trim, f.dark
    m.loft(thigh, iron, [(knee-.029*Y,.079,.084,dark), (knee+.028*Y,.088,.09,dark),
           (knee+.039*Y,.098,.098,trim), (knee+.049*Y,.101,.1,iron),
           (.58*knee+.42*hip,.109,.106), (hip,.128,.119)], 24, f.mat)
    for i in range(2):
        center = hip+v(.029, -.066*i, .043*s)
        f.shell(thigh, center, [(-.019,.103,.096,dark), (-.017,.121,.113,trim),
                (-.009,.122,.114,trim), (.001,.118,.112,iron), (.038,.114,.104,iron),
                (.072,.099,.098,iron), (.087,.086,.084,dark)], -.021)
        if not f.royal:
            f.studs(thigh, center+.006*Y, .121, .112, 9, -.021)
    m.loft(shin, iron, [(ankle-.007*Y,.094,.082,trim), (ankle+.003*Y,.098,.087,trim),
           (ankle+.014*Y,.095,.081), (.77*ankle+.23*knee,.073,.072),
           (.66*ankle+.34*knee,.069,.069), (.39*ankle+.61*knee,.084,.093),
           (.21*ankle+.79*knee,.095,.098), (knee,.082,.088,dark)], 24, f.mat)
    f.shell(shin, knee+.016*X, [(-.059,.087,.088,dark), (-.049,.091,.11,trim),
            (-.035,.097,.117,iron), (.019,.102,.116,iron), (.041,.096,.112,iron),
            (.052,.09,.11,trim), (.063,.071,.091,dark)], -.029)
    f.shield(shin, knee+v(.046,-.002), .105, .114, .102)
    # A rolled edge fits the calf over the movable instep. A second swept
    # ridge protects the exposed shin between the poleyn and the ankle.
    f.shell(shin, ankle+.029*Y, [(-.018,.083,.086,dark), (-.017,.101,.094,trim),
            (-.009,.105,.094,trim), (.008,.099,.092,iron), (.024,.093,.088,iron),
            (.029,.092,.084,trim), (.034,.081,.072,dark)], .023)
    sweep(m, shin, iron, [ankle+v(.089,.043), .69*ankle+.31*knee+.077*X,
          .5*(ankle+knee)+.081*X, knee+v(.087,-.066)], [(.019,.011),(.024,.017),
          (.028,.021),(.046,.021)], 12, f.mat, trim)
    for t in SIDES:
        f.boss(shin, knee+v(.019,.009,.113*t), Z*t, .023)
    toe = v(.078,0,.012*s)
    m.loft(foot, iron, [(ankle+toe-.079*Y,.158,.096,dark),
           (ankle+toe-.073*Y,.165,.099,dark), (ankle+toe-.061*Y,.166,.101,trim),
           (ankle+toe-.055*Y,.166,.102,iron), (ankle+toe-.03*Y,.151,.093),
           (ankle+.56*toe+.008*Y,.129,.091), (ankle+.036*Y,.079,.076)], 32, f.mat)
    for j in range(3):
        center = ankle+v(.072+.049*j, -.012-.019*j, .011*s)
        f.shell(foot, center, [(-.018,.073,.098,dark), (-.013,.081,.103,trim),
                (.004,.082,.103,iron), (.019,.076,.094,iron), (.037,.062,.074,iron),
                (.046,.034,.036,iron)], -.009, n=32)
        # Articulated toe caps have an arched edge turned down at the sides.
        arc = np.linspace(-1.39, 1.39, 19)
        sweep(m, foot, trim, [center+v(.054*cos(a), .039*cos(a), .098*sin(a)) for a in arc],
              [.005]*len(arc), 8, f.mat, f.bright)
        if not f.royal:
            f.boss(foot, center+v(.041,.011,.087*s), Z*s, .009)


def pauldron(f, s, upper, fore, grip):
    m = f.m
    shoulder, elbow, hand = [m.joints[j][2] for j in (upper, fore, grip)]
    side = s*Z
    iron, trim, dark = f.plate, f.trim, f.dark
    m.tube(upper, dark, shoulder, elbow, .108, .088, 22, METAL)
    for i in range(2 if f.royal else 1):
        f.shell(upper, shoulder+v(0,-.116-i*.052,s*(.053+.028*i)),
                [(-.036,.102,.093,dark), (-.03,.124,.112,trim), (-.023,.129,.117,trim),
                 (-.015,.128,.115,iron), (.024,.116,.107,iron), (.064,.109,.101,iron)], .021)
    dome = shoulder+.039*side
    f.shell(upper, dome, [(-.099,.153,.126,dark), (-.09,.176,.151,trim),
            (-.082,.182,.159,trim), (-.076,.181,.159,f.bright if f.royal else iron),
            (-.069,.177,.156,iron), (-.042,.174,.155,iron), (-.014,.169,.154,iron),
            (.02,.161,.151,iron), (.053,.148,.142,iron), (.081,.13,.129,iron),
            (.104,.102,.102,iron), (.119,.072,.077,iron), (.127,.035,.038,iron)], .029, n=40)
    if f.royal:
        for angle in (-.71, .1, .93):
            d = cos(angle)*side+sin(angle)*X
            f.foliage(upper, dome+(.151+.014*sin(angle)**2)*d-.009*Y, unit(d+.16*Y),
                      .132, curvature=.43)
        # A separate upstanding guard curls in toward the neck.
        m.loft(upper, iron, [(shoulder+v(0,-.042,.023*s),.173,.094,trim),
               (shoulder+v(0,.039,.023*s),.155,.095),
               (shoulder+v(0,.122,.009*s),.132,.056),
               (shoulder+v(0,.172,.003*s),.081,.025,iron),
               (shoulder+v(0,.192,0),.036,.016,trim)], 28, f.mat, smooth=3)
        path = [shoulder+v(.161*cos(a), .189*sin(a), .017*s) for a in np.linspace(.035, 3.116, 22)]
        sweep(m, upper, trim, path, [.012]*len(path), 10, f.mat, EDGE)
    else:
        f.studs(upper, dome-.054*Y, .175, .155, 17, .029)
    axis = unit(hand-elbow)
    across = unit(np.cross(Z, axis))
    spindle(m, fore, dark, elbow-.109*axis, elbow+.123*axis, .107, .102, 20, METAL)
    length = np.linalg.norm(hand-elbow)
    f.shell(fore, elbow, [(-.036,.091,.091,dark), (-.03,.122,.121,trim),
            (-.023,.124,.123,trim), (-.017,.122,.121,iron), (.011,.124,.123,iron),
            (.048,.121,.119,iron), (.076,.108,.107,iron), (.129,.086,.087,iron),
            (length-.033,.075,.078,dark)], .013, n=32, axis=axis, across=across)
    f.shell(fore, hand, [(-.098,.083,.086,dark), (-.093,.099,.095,trim),
            (-.083,.1,.095,iron), (-.057,.106,.102,iron),
            (-.043,.108,.099,trim), (-.037,.108,.099,trim),
            (-.029,.089,.073,dark)], .006, n=32, axis=axis, across=across)
    if f.royal:
        f.foliage(fore, elbow+side*.124, side, .105, rise=axis)
        f.foliage(fore, elbow+across*.125, across, .103, rise=axis)
    else:
        f.studs(fore, elbow+.007*axis, .124, .122, 12, .013, axis, across)
        f.studs(fore, hand-.061*axis, .104, .1, 11, .006, axis, across)


def gauntlet(f, s, fore, grip, carry):
    m = f.m
    elbow, hand = m.joints[fore][2], m.joints[grip][2]
    wrist = unit(hand-elbow)
    iron, trim, dark = f.plate, f.trim, f.dark
    # The sword and all four curled fingers share a transverse axis. Each
    # phalanx has its own overlapping plate above the black leather glove.
    d = unit(v(1, .387, -.31)) if carry else unit(v(1, .294, -.146*s))
    up = unit(np.cross(Z, d))
    side = s*np.cross(d, up)
    m.loft(grip, iron, [(hand-.076*wrist,.074,.071,dark), (hand-.051*wrist,.079,.074,iron),
           (hand-.013*wrist,.096,.083,iron), (hand+.025*wrist,.095,.082,trim),
           (hand+.045*wrist,.084,.076,dark)], 24, f.mat, wrist, X)
    if not carry:
        # Bring the thumb across a closed fist instead of leaving a gap
        # where the hilt would be on the sword hand.
        spindle(m, grip, dark, hand-.085*d-.025*up, hand+.085*d-.025*up, .047, .057,
                12, METAL, up)
    for i in range(4):
        p = hand+.045*(i-1.5)*d
        path = [p+x*up+y*side for x, y in [(.037,.045), (.002,.076), (-.035,.074),
                (-.072,.053), (-.078,.008), (-.067,-.036), (-.03,-.05)]]
        sweep(m, grip, dark, path, [.02]*len(path), 10, METAL, across=d)
        for j in range(3):
            a, b, c = path[2*j:2*j+3]
            sweep(m, grip, iron, [a, .681*a+.319*b, b, .34*b+.66*c, c],
                  [(.019,.022), (.023,.028), (.023,.026), (.022,.023), (.019,.019)],
                  12, f.mat, trim, d)
        spindle(m, grip, iron, p+.041*side+.056*up, path[1]-.018*up, .025, .026, 10,
                f.mat, across=d, edge=trim)
    thumb = [hand+.038*d-.034*side+.041*up, hand+.085*d-.052*side+.009*up,
             hand+.106*d-.042*side-.029*up, hand+.103*d-.012*side-.071*up,
             hand+.059*d+.041*side-.086*up, hand+.011*d+.051*side-.083*up]
    sweep(m, grip, dark, thumb, [.027]*6, 12, METAL)
    sweep(m, grip, iron, thumb[:4], [.035,.039,.038,.03], 16, f.mat, trim)
    sweep(m, grip, iron, thumb[3:], [.034,.031,.023], 16, f.mat, trim)
    if carry:
        sword(f, grip, hand, d, up, side)


def sword(f, grip, hand, d, across, normal):
    m = f.m
    guard = hand+.152*d
    m.tube(grip, '482419', hand-.183*d, guard, .026, n=18)
    for j in range(9):
        a = hand+(-.144+.033*j)*d
        m.tube(grip, BRONZE, a, a+.009*d, .027, n=12, finish=METAL)
    m.loft(grip, GOLD, [(hand+t*d, r, r, col) for t,r,col in [
            (-.227,.012,BRONZE), (-.219,.032,EDGE), (-.206,.037,GOLD),
            (-.187,.052,GOLD), (-.171,.051,EDGE), (-.159,.034,BRONZE),
            (-.126,.031,GOLD), (-.112,.032,EDGE)]], 16, POLISHED, d, across, .09)
    # Wide double-edged blade, narrow fuller, raised flats and two ground
    # bevels running into a diamond point. Keep the crossguard perpendicular.
    section = [(-1,0),(-.83,-.64),(-.31,-.98),(-.18,-.99),(-.129,-.65),(0,-.57),
               (.129,-.65),(.18,-.99),(.31,-.98),(.83,-.64),(1,0)]
    section += [(x,-y) for x,y in section[-2:0:-1]]
    start = len(m.xyz)
    for i, (offset, width, depth) in enumerate([(0,.047,.018),(.049,.052,.018),(.064,.052,.018),
                   (.096,.045,.016),(.318,.038,.012),(.402,.031,.011),(.487,.001,.001)]):
        for x,y in section:
            color = 'f7f5ea' if abs(x) > .84 else '92868a' if abs(x) < .166 else SILVER
            m.point(grip, guard+offset*d+x*width*across+y*depth*normal, color, POLISHED)
        if i:
            m.join(start+(i-1)*len(section), len(section))
    for i in range(1, len(section)-1):
        end = start+6*len(section)
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])
    for s in SIDES:
        path = [guard+t*d+w*s*across for t,w in [(0,0),(.002,.047),(.017,.097),
               (.029,.127),(.013,.146),(-.008,.138)]]
        sweep(m, grip, GOLD, path, [.042,.033,.019,.02,.017,.007], 14, POLISHED, EDGE)
        f.boss(grip, path[3]+.013*normal, normal, .013)
        f.boss(grip, guard+.041*s*normal, s*normal, .029)
        f.foliage(grip, guard+.051*s*normal, s*normal, .104, rise=d)


def forged_suit(m, spine, head, limbs, royal):
    f = Forge(m, royal)
    breastplate(f, spine)
    helm(f, head)
    for s in SIDES:
        thigh, shin, foot, upper, fore, grip = limbs[s]
        sabaton(f, s, thigh, shin, foot)
        pauldron(f, s, upper, fore, grip)
        gauntlet(f, s, fore, grip, royal and s == 1)
