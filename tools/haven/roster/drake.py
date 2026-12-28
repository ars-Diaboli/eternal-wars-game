"""Combat dragons in bind space. The travel builder owns all joint locations."""
from math import cos, exp, pi, sin, tau

import numpy as np

from skin import LIGHT, METAL, TEAM, SIDES, X, Y, Z, blend, colour, curved_sections, unit, v
from roster.dragons import PAINT, BONE, DEAD, ICE, MEDIUM, SCALES, VEINS


# Neck lift, throat width at the poll, muzzle reach, skull depth and
# jaw breadth. Work around the fixed jaw hinge of the travel skeleton.
PROPORTIONS = {
    'red':       (.047, .82, .78, .68, .75),
    'green':     (.061, .79, .75, .67, .72),
    'gold':      (.045, .84, .70, .62, .68),
    'azure':     (.037, .81, .76, .64, .70),
    'black':     (.084, .78, .89, .66, .72),
    'dragonyte': (.057, 1.0, .87, .84, .89),
    'faerie':    (.082, .62, .78, .57, .64),
    'bone':      (.070, .82, .84, .73, .78),
    'ghost':     (.069, .87, .82, .71, .76),
    'lich':      (.076, .87, .75, .65, .71),
}


def close(m, start, n):
    end = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(start, start+j+1, start+j), (end, end+j, end+j+1)])


def spine_frame(path, guide):
    for i, (p, *_) in enumerate(path):
        d = unit(path[min(i+1, len(path)-1)][0] - path[max(i-1, 0)][0])
        if abs(guide @ d) > .996:
            guide = Y if abs(d[1]) < .9 else X
        guide = unit(guide-d*(guide @ d))
        yield d, guide, np.cross(d, guide)


def spline(m, bone, paint, path, finish=BONE, n=10, steps=3, guide=Z, aspect=1, ridges=0):
    """Transport a section along a spine. Horns grow in tapering annular bands."""
    start = len(m.xyz)
    rows = curved_sections([(p, r, r*aspect, t[0] if t else paint) for p, r, *t in path], steps, paint)
    for i, ((p, r, h, tone), (_, across, depth)) in enumerate(zip(rows, spine_frame(rows, guide))):
        t = i/(len(rows)-1)
        ring = ((1+cos(tau*ridges*(t+.13*sin(pi*t))))*.5)**4 if ridges else 0
        for j in range(n):
            angle = tau*j/n
            fluting = 1+.067*ring+.028*sin(5*angle+.9*t)
            offset = r*cos(angle)*across+h*sin(angle)*depth
            joint = bone(t) if callable(bone) else bone
            m.point(joint, p+offset*fluting, tone*(1-.38*ring), finish)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)


def scute(m, bone, root, tip, normal, width, colour1, colour2, finish=SCALES, arch=.24):
    """Overlapping shield scales with a keel, turned bevel and a darker root."""
    d = unit(tip-root)
    side = unit(np.cross(normal, d))
    out = np.cross(d, side)
    first = len(m.xyz)
    section = [(-1, -.14), (-.85, .01), (-.29, .16), (0, .29), (.29, .16),
               (.85, .01), (1, -.14), (.59, -.27), (0, -.26), (-.59, -.27)]
    dark, light = colour(colour1), colour(colour2)
    for i, (t, w) in enumerate(((0, .3), (.29, .91), (.54, 1), (.79, .67), (1, .042))):
        p = (1-t)*root+t*tip+width*arch*sin(t*pi)*out
        for u, h in section:
            f = .89 if t == 1 else .61 if h == .29 else .42 if h == .01 else .05
            tone = ((1-f)*dark+f*light)*(.62 if i == 0 or h < 0 else 1)
            m.point(bone, p+max(.00054, width*w)*(-side*u+out*h), tone, finish)
        if i:
            m.join(first+(i-1)*len(section), len(section))
    close(m, first, len(section))


def thorn(m, bone, root, delta, radius, base, tip, finish=BONE, bend=Y, n=9):
    spline(m, bone, base, [(root, radius), (root+.24*delta+.48*radius*bend, .91*radius),
            (root+.66*delta+.6*radius*bend, .44*radius, tip),
            (root+delta, .0014, tip)], finish, n=n)


def trunk(m, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    if dead:
        if kind == 'lich':
            reliquary(m)
        for i in range(9):
            x = -.256+i*.066
            p = v(x, .682+.34*x)
            vertebra(m, 0, p, unit(X+.34*Y), .062, kind)
    else:
        thin = .70 if kind == 'faerie' else 1.09 if kind == 'dragonyte' else .94
        # The ribcage widens into a powerful chest before the waist tucks up.
        sections = [(-.51, .478, .104, .111), (-.437, .487, .171, .171),
                    (-.352, .508, .195, .191), (-.241, .55, .157, .157),
                    (-.176, .568, .148, .158), (-.093, .575, .177, .177),
                    (.042, .593, .232, .221), (.163, .615, .276, .259),
                    (.29, .622, .239, .223), (.393, .628, .18, .16), (.461, .647, .07, .08)]
        first = len(m.xyz)
        n = 48
        rows = curved_sections([(v(x, y), r*thin, w*thin) for x, y, r, w in sections], 4, hide)
        for i, (p, r, w, tone) in enumerate(rows):
            for j in range(n):
                y, z = cos(tau*j/n), sin(tau*j/n)
                lat = exp(-((p[0]-.028)/.157)**2-((y-.34)/.42)**2)
                pec = exp(-((p[0]-.194)/.12)**2-((abs(z)-.47)/.38)**2) if y < 0 else 0
                rib = .009*lat*cos(110*p[0]+y*5)
                m.point(0, p+v(0, r*y-.021*pec, w*z*(1+.112*lat)+rib*z),
                        belly if y < -.79 else hide, SCALES)
            if i:
                m.join(first+n*(i-1), n)
        close(m, first, n)
        for s in SIDES:
            for i in range(11):
                p, r, w, _ = rows[6+i*3]
                for j in range(5):
                    a = -.63+.417*j+.103*(i%2)
                    normal = v(0, sin(a), s*cos(a))
                    q = p+v(.021*(j%2), r*sin(a), s*w*cos(a))
                    scute(m, 0, q+.025*X-.014*normal, q-.101*X+.022*normal,
                          normal, .052*thin, hide, edge)
    for i in range(11):
        x = -.472+i*.067
        y = .682+.34*x if dead else .738+x*.29+.031*cos(i*.702)
        if kind == 'faerie':
            y -= .048
        a = v(x, y)
        length = .231 if kind == 'dragonyte' else .103 if not dead else .143
        height = (.119+.039*cos(i*.58))*(.47 if kind == 'faerie' else 1.38 if kind == 'dragonyte' else 1)
        thorn(m, 0, a-.046*Y, v(-length, height+.036), .072 if kind == 'dragonyte' else .041,
              hide, edge, BONE if dead else SCALES, n=12)
        if kind == 'dragonyte':
            for s in SIDES:
                scute(m, 0, a+v(.01, -.076, s*.053), a+v(-.173, .058, .097*s),
                      v(0, .71, s*.71), .064, hide, edge)


def reliquary(m):
    # Woven brass cage around the phylactery, hung between the two necks.
    p = v(.369, .518)
    for i in range(7):
        a = i*tau/7
        out = v(cos(a), 0, sin(a))
        spline(m, 0, '92724b', [(p+out*r+y*Y, .005, shade) for y, r, shade in
              [(-.122, .008, '6e4531'), (-.087, .026, 'a28054'), (-.01, .066, '6e4531'),
               (.018, .068, 'cab082'), (.074, .042, 'a28054'), (.107, .011, '6e4531')]], METAL, n=7)
    for s in SIDES:
        for i in range(12):
            t = i/11
            q = p+v(-.113*t*t, .105+.131*t, s*.153*t)
            d = Z if i%2 else X
            m.loft(0, '937448', [(q-.004*d, .014, .009), (q+.004*d, .013, .008)], 8, METAL, d, Y)
        # A frayed brocade mantle sweeps back from the radius of the wing.
        def cloth(u, t):
            wave = .023*sin(43*u+4*t)+.014*sin(76*u-2*t)
            drop = .49+.069*cos(14*u)+.033*sin(54*u)
            fall = t*drop-.072*abs(sin(pi*u*8))*t**5
            return v(.23-.6*u-.36*t-.042*t*sin(12*u+4*t),
                     .771-.046*u-.112*u*u-fall,
                     s*(.14+.206*sin(t*1.81)+wave))
        for i in range(65):
            u = i/64
            for j in range(23):
                t = j/22
                tone = '572627' if sin(43*u+4*t) > .39 else '251924'
                if i%16 == 0 or j == 20:
                    tone = '825340'
                k = m.point(0, cloth(u, t), tone, 0)
                if i and j:
                    m.tris.extend([(k-24, k-23, k), (k-24, k, k-1)])
        for i in range(5):
            path = [(cloth(i/4, t)+.008*s*Z, .004-.002*t) for t in np.linspace(.1, 1, 18)]
            spline(m, 0, 'ab8358', path, METAL, n=7, steps=1)
        for i in range(4):
            a = cloth(.14+.135*i, .27)
            scute(m, 0, a+.116*Y, a+v(-.261, -.157, .056*s), s*Z, .097, '4d3936', 'a28463', BONE)


def vertebra(m, bone, p, axis, r, kind):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    # The neural process and transverse wings grow from a pinched centrum.
    m.loft(bone, hide, [(p+x*r*axis, r*h, r*w, c) for x, h, w, c in
           [(-.66, .61, .62, belly), (-.49, .89, .92, edge), (-.21, .68, .71, hide),
            (.23, .66, .68, hide), (.53, .87, .94, edge), (.63, .67, .67, belly)]],
           12, BONE, axis, Z, smooth=2)
    for s in SIDES:
        d = unit(Z-axis[2]*axis)*s
        spline(m, bone, hide, [(p+d*.27*r, r*.46), (p+d*.91*r, r*.45, edge),
               (p+r*(d*1.57-axis*.83), r*.14, hide)], BONE, n=8, steps=2, guide=Y)


def tail_skin(m, kind, base, tip, rings):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    blade = kind in ('black', 'azure', 'gold')
    if not dead:
        height = .068 if blade else .035
        rings = [(p-height*min(1, i/4)*Y, r) for i, (p, r) in enumerate(rings)]
        if blade:
            rings[-2:] = [(v(-.204, .112, .652), .044), (v(-.034, .065, .555), .014)]
    # The long taper shares continuously varying weights across the return arc.
    steps = 8
    rows = curved_sections([(p, r, r*.91) for p, r in rings], steps, hide)
    frames = list(spine_frame(rows, Y))
    def joint(i):
        return blend(base, tip, np.clip((i/steps-3)/2, 0, 1))
    first = len(m.xyz)
    n = 16 if dead else 32
    for i, ((p, r, w, tone), (axis, up, side)) in enumerate(zip(rows, frames)):
        for j in range(n):
            angle = tau*j/n
            q = p+up*r*cos(angle)+side*w*sin(angle)
            q[1] = max(.001, q[1])
            m.point(joint(i), q, belly if dead or cos(angle) < -.71 else hide, BONE if dead else SCALES)
        if i:
            m.join(first+(i-1)*n, n)
    close(m, first, n)
    for i in range(2, len(rows)-1, 3):
        p, r, w, tone = rows[i]
        axis, up, side = frames[i]
        b = joint(i)
        if dead:
            vertebra(m, b, p, axis, r*1.16, kind)
        else:
            for j in range(-2, 3):
                angle = .62*j+.24*(i%2)
                out = up*cos(angle)+side*sin(angle)
                q = p+.88*r*out
                if q[1] < .034:
                    continue
                scute(m, b, q-axis*.023, q+axis*(.061+.43*r)+out*r*.32,
                      out, .38*r, hide, edge)
        h = (.98 if kind == 'dragonyte' else .58)*r+.018
        if kind != 'faerie' or i%2:
            thorn(m, b, p+.67*r*up, axis*h+up*(.28*r+h), h*.35,
                  hide, edge, BONE if dead else SCALES, bend=up, n=7)
        if kind == 'gold' and i < 36 and i%2:
            for s in SIDES:
                q = p+.63*r*up+.047*s*side
                spline(m, b, 'd7a456', [(q, .012), (q+.075*up+.086*axis, .019, 'ffe1a0'),
                      (q+.176*axis+.026*up+.071*s*side, .011),
                      (q+.259*axis-.013*up+.055*s*side, .001)], METAL, n=7)
        elif kind == 'ghost' and i%2:
            spline(m, b, web, [(p, .56*r), (p+.048*up+.06*axis, .69*r, edge),
                   (p+.143*axis+.068*side, .43*r), (p+.21*axis+.047*up, .001)],
                   ICE, n=9, guide=up, aspect=.61)
    p = rows[-1][0]
    if blade:
        for i in (-1, 0, 1):
            scute(m, tip, p-.097*X+.024*Y, p+v(.131-.057*abs(i), -.031, -.052+.042*i),
                  Y, .039, hide, edge, BONE)
    else:
        spline(m, tip, horn, [(rows[-4][0], .022), (p, .017, edge), (p+v(-.038, .052, -.026), .012),
               (p+v(-.102, .067, -.057), .001)], BONE, n=12, steps=4)


def limb(m, kind, s, front, hip, knee, ankle, leg, shin, paw, bulk):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    # A straighter radius under the chest and a raised heel behind the
    # stifle. Fit the flesh around the bone without moving the pivots.
    if front:
        knee = knee+v(.054, .009, .008*s)
        hip = hip+v(.024, .022, .019*s)
    else:
        knee = knee+v(.026, .024)
        hip = hip+v(-.014, .012)
    if kind != 'dragonyte':
        bulk *= .88 if front else .94
    if dead:
        for a, b, bone in ((hip, knee, leg), (knee, ankle, shin)):
            axis = unit(b-a)
            out = s*Z
            spline(m, bone, hide, [(a, .057, belly), (.9*a+.1*b, .061, edge),
                   (.74*a+.26*b-.018*X, .038), (.39*a+.61*b-.011*X, .026),
                   (.18*a+.82*b, .035), (.064*a+.936*b, .048, edge), (b, .041, horn)],
                   BONE, n=16, steps=4)
            # The ulna splays away from the thinner radius before meeting at
            # two ball-shaped condyles. Leave daylight through the gap.
            spline(m, bone, hide, [(a+.021*out, .028), (.77*a+.23*b+.059*out, .021, edge),
                   (.5*a+.5*b+.063*out+.018*X, .013), (.18*a+.82*b+.057*out, .018),
                   (b+.034*out, .026, edge)], BONE, n=10)
            for sign in SIDES:
                p = b+.032*sign*Z
                m.loft(bone, hide, [(p+axis*t, r, r*.94, c) for t, r, c in
                       [(-.038, .021, hide), (-.012, .037, edge), (.014, .038, hide), (.032, .023, horn)]],
                       12, BONE, axis, Z, smooth=3)
            if kind == 'ghost':
                for i in range(3):
                    q = a+i*.021*out
                    spline(m, bone, web, [(q, .023), (q+v(-.064, -.074, .039*s), .052, edge),
                          (.62*b+.38*q+v(-.071, .009, .067*s), .034),
                          (b+v(-.16-.031*i, -.044, .086*s), .001, edge)], ICE, n=8)
        thorn(m, shin, knee-.014*X, v(-.137, .065, .011*s), .047, hide, edge)
    else:
        hock = .38*knee+.62*ankle+(-.112*X+.031*Y if not front else .008*X)
        width = (.145 if front else .167)*bulk
        # The haunch bulges over the hip. The rear quarter turns inward
        # above a very narrow Achilles tendon, then widens over the toes.
        profile = [(ankle-.024*Y, .064*bulk, .066*bulk),
                   (ankle+.014*Y, .07*bulk, .069*bulk),
                   (.39*ankle+.61*hock, .052*bulk, .048*bulk),
                   (hock, .059*bulk, .056*bulk),
                   (.69*hock+.31*knee, .079*bulk, .069*bulk),
                   (.31*hock+.69*knee, .104*bulk, .089*bulk),
                   (knee, .091*bulk, .085*bulk),
                   (.82*knee+.18*hip, .66*width, .61*width),
                   (.54*knee+.46*hip+.019*X, .95*width, .83*width),
                   (.18*knee+.82*hip+.008*X, width, .92*width),
                   (hip+.027*Y, .99*width, .92*width),
                   (hip+.093*Y, .76*width, .74*width),
                   (hip+.126*Y, .47*width, .41*width),
                   (hip+.14*Y, .116*width, .11*width)]
        rows = curved_sections(profile, 3, hide)
        first = len(m.xyz)
        n = 32
        for i, (p, rx, rz, tone) in enumerate(rows):
            t = i/3
            joint = blend(shin, leg, np.clip((t-5)/2, 0, 1))
            for j in range(n):
                x, z = cos(tau*j/n), -sin(tau*j/n)
                deltoid = exp(-((t-9.83)/1.69)**2-((x-.23)/.57)**2)
                biceps = exp(-((t-8.06)/1.16)**2-((x-.71)/.29)**2)
                crease = exp(-((t-8.9-.76*x)/.246)**2)
                sinew = exp(-((t-3.1)/1.03)**2-((x+.73)/.18)**2)
                triceps = exp(-((t-8.5)/1.44)**2-((x+.64)/.31)**2)
                groove = exp(-((t-8.85)/1.92)**2-((x+.16+.16*(t-8.7))/.14)**2)
                relief = .22*deltoid+.14*biceps-.057*crease+.11*sinew+.18*triceps-.064*groove
                q = p+v(rx*x, 0, rz*z)*(1+relief)
                m.point(joint, q, tone*(1-.34*crease-.25*groove), SCALES)
            if i:
                m.join(first+n*(i-1), n)
        close(m, first, n)
        for i in range(2, 8):
            p, rx, rz, _ = rows[i*3]
            bone = blend(shin, leg, np.clip((i-5)/2, 0, 1))
            for j in range(3):
                a = .71*j+.28*(i%2)-.08
                normal = v(cos(a), 0, s*sin(a))
                q = p+v(rx*normal[0], 0, rz*normal[2])
                scute(m, bone, q+.033*Y-.015*normal, q-.045*Y+.009*normal,
                      normal, .034*bulk, hide, edge, arch=.12)
        for i in range(1 if kind == 'faerie' else 4 if front else 2):
            q = .24*hock+.76*knee+.062*bulk*s*Z-.028*i*Y
            thorn(m, shin, q, v(-.115+.012*i, .097-.016*i, .059*s)*bulk, .027*bulk, hide, edge)
        if kind in ('azure', 'gold', 'dragonyte'):
            for i in range(5):
                p = hip+v(.013-.036*i, .093-.019*i, s*.081)
                scute(m, leg, p, p+v(-.142, .052, .034*s), s*Z, .052, hide, edge)
    paw_skin(m, kind, s, paw, ankle, bulk)
    if front:
        m.tube(shin, '4789a6', .30*knee+.70*ankle, .251*knee+.749*ankle,
               .045 if dead else .064*bulk, .042 if dead else .06*bulk, 16, TEAM)


def paw_skin(m, kind, s, paw, ankle, bulk):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    w = bulk*(.78 if dead else 1)
    p = ankle+v(.019, -.026)
    m.loft(paw, hide, [(p+t*Y, w*rx, w*rz) for t, rx, rz in
           [(-.058, .064, .066), (-.05, .085, .081), (-.021, .096, .095),
            (.008, .09, .093), (.039, .071, .071), (.062, .04, .05)]],
           22, coat, smooth=3)
    for i in (-1.5, -.5, .5, 1.5):
        toe = ankle+v((.121-.021*abs(i))*bulk, -.043, .056*i*w)
        spread = v(.074*bulk, 0, .022*i*w)
        q = ankle+Z*i*.029*w
        spline(m, paw, hide, [(q, .032*w), (.55*q+.45*toe+.009*Y, .032*w),
               (toe-.034*X+.018*Y, .025*w), (toe-.018*X+.013*Y, .035*w, edge),
               (toe, .028*w)], coat, n=12, steps=3)
        spline(m, paw, horn, [(toe-.009*X, .023*w, edge), (toe+.18*spread+.006*Y, .027*w),
               (toe+.61*spread-.002*Y, .018*w), (toe+.89*spread-.02*Y, .01*w),
               (toe+spread-.039*Y, .0014, 'd5c7ac' if not dead else edge)], BONE, n=12, steps=3)
    thorn(m, paw, ankle+.042*s*Z, v(-.096, -.045, .047*s), .019, hide, horn)


def throat(m, kind, neck, skull, spine, side):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    lift, poll, *_ = PROPORTIONS[kind]
    def centre(t):
        # Sweep the nape back into an S before reaching the jaw.
        return spine(t)+v(-.024*sin(pi*t)**2, lift*t)
    if dead:
        for i in range(10):
            t = (i+.5)/10
            a = centre(t)
            axis = unit(centre(t+.05)-centre(t-.05))
            r = .059*poll+.024*(1-t)
            vertebra(m, neck, a, axis, r, kind)
            thorn(m, neck, a-.031*X, v(-.135, .059+.022*cos(i)), .035, hide, edge)
            if kind == 'lich':
                out = v(.078, 0, .063*side)
                scute(m, neck, a+.61*out, a+out-.098*Y, out, .076, hide, edge, BONE)
                for s in SIDES:
                    p = a+s*r*Z
                    scute(m, neck, p+.033*Y, p+v(-.093, -.061, .026*s),
                          Z*s, .046, hide, edge, BONE)
                if i%2 == 0:
                    spline(m, neck, eye, [(a+Z*side*.051, .006), (a+X*.078, .009),
                           (a+v(.056, .061), .002)], LIGHT, n=6)
        spline(m, neck, belly, [(centre(i/10), .047-.0018*i) for i in range(11)], BONE, n=12)
        if kind == 'ghost':
            for s in SIDES:
                for i in range(8):
                    q = centre(.095+.108*i)+s*.049*Z
                    spline(m, neck, web, [(q, .033), (q+v(-.1, .032, s*.04), .043, edge),
                           (q+v(-.2, .009, s*.067), .024),
                           (q+v(-.294, .037-.036*(i%3), s*.088), .001)],
                           ICE, n=9, guide=Y, aspect=.51)
        return
    thin = .58 if kind == 'faerie' else 1.06 if kind == 'dragonyte' else .94
    def radius(t):
        return .096*poll+(.263*thin-.096*poll)*max(0, 1-t)**2.1
    def joint(t):
        return blend(neck, skull, max(0, (t-.81)*3))
    def point(t, a, lift=0):
        r = radius(t)
        x = cos(a)*(r+lift)
        z = sin(a)*(.89*r+lift)
        return centre(t)+v(x, 0, z)
    start = len(m.xyz)
    n = 48
    for i in range(49):
        t = i/48
        for j in range(n):
            angle = -tau*j/n
            relief = .013*thin*exp(-((cos(angle)-.27+.21*t)/.17)**2)
            m.point(joint(t), point(t, angle, relief), hide, SCALES)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)
    # The long pointed ends of the breast plates stand proud of the next row.
    # Roll the lower edge under so every overlap casts a narrow shadow.
    for i in range(-5, 13):
        t = .091+.067*i
        start = len(m.xyz)
        width = 25
        for row, (offset, height, tone) in enumerate(((.086, -.009, hide), (.043, .006, belly),
               (.009, .014, belly), (-.019, .018, belly), (-.029, .021, edge),
               (-.035, .014, horn), (-.038, -.007, hide))):
            for j in range(width):
                a = (j/12-1)*1.23
                u = t+offset+.114*abs(a)**.83
                k = height*(.65+.38*cos(a))-.007*abs(a)**4
                if u < .05:
                    # The keel turns under the chest between the front legs.
                    z = .05-u
                    rise = (.029+.045*(1-thin))*sin(z*12.7)
                    p = point(.05, a, thin*k)+v(rise-1.24*z*z, -.79*z, -.154*z*sin(a))
                else:
                    p = point(u, a, thin*k)
                # The sternum projects farther forward than the throat.
                # Keep the breast shields outside the pectoral muscles
                # where the two lofts overlap, rolling in at the flanks.
                keel = .136 if kind == 'faerie' else .069
                p += X*keel*exp(-((u-.024)/.215)**2)*cos(a)**1.4
                c = tone if j not in (0, width-1) else hide
                shade = .42+.43*cos(a)**2
                m.point(joint(u), p, colour(c)*shade, BONE)
                if j and row:
                    f = len(m.xyz)-1
                    m.tris.extend([(f-width-1, f-width, f), (f-width-1, f, f-1)])
        if i < 0:
            continue
        a = centre(t)-.74*radius(t)*X
        h = (.179 if kind == 'dragonyte' else .106)*thin
        thorn(m, neck, a, v(-h-.047, .082), .032*thin, hide, edge, SCALES)
        for s in SIDES:
            for j in range(3):
                angle = s*(1.09+j*.68+.2*(i%2))
                out = v(cos(angle), 0, sin(angle))
                p = point(t, angle)
                scute(m, neck, p-.011*out+.038*Y, p+v(-.096, -.027-.021*j, .021*s)*thin,
                      out, .038*thin, hide, edge, arch=.13)
            if kind == 'black':
                p = point(t, 2.38*s)
                thorn(m, neck, p, v(-.153, -.092, .047*s), .029, hide, horn)
    if kind == 'gold':
        # The mane falls in individual S-curves, flaring outside the shoulder.
        for s in SIDES:
            for i in range(17):
                q = centre(.943-.029*i)+s*.071*Z
                path = []
                for j in range(17):
                    t = j/16
                    a = 12*t+i*1.7
                    p = q+v(-(.393+.099*cos(i))*t+.045*sin(a)*t,
                          .087*sin(t*pi)-(.271+.241*(i%4)/4)*t+.068*sin(a)*t,
                          s*(.204*t+.061*sin(t*pi)+.043*sin(9*t+i)))
                    path.append((p, .018*(1-t**3)+.0009, 'f4cd8a' if (i+j)%5 == 0 else 'be8942'))
                spline(m, neck, edge, path, METAL, n=8, steps=1, guide=Y, aspect=.61)


def mask(m, kind, skull, jaw, p):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    face = len(m.xyz)
    # Deep temporal fossae, raised parietal vault and a long hooked upper bill.
    thin = .87 if kind == 'faerie' else 1.07 if kind == 'dragonyte' else 1
    sections = [(-.146, .008, .039, .037), (-.109, .011, .078, .091),
                (-.054, .012, .102, .127), (.012, .009, .109, .137),
                (.069, .004, .098, .126), (.112, -.004, .088, .109),
                (.157, -.012, .07, .092), (.204, -.025, .054, .083),
                (.247, -.034, .051, .081), (.276, -.039, .056, .084),
                (.314, -.049, .054, .069), (.345, -.062, .043, .049),
                (.362, -.076, .035, .027), (.363, -.105, .016, .009)]
    rows = curved_sections([(p+v(x, y), h*thin, w*thin) for x, y, h, w in sections], 3, hide)
    start = len(m.xyz)
    n = 56
    for i, (q, h, w, tone) in enumerate(rows):
        x = q[0]-p[0]
        for j in range(n):
            angle = tau*j/n
            y, z = cos(angle), sin(angle)
            orbit = exp(-((x-.093)/.066)**2-((y-.09)/.47)**2)
            ridge = exp(-((x-.068)/.083)**2-((y-.51)/.22)**2)
            nose = exp(-((x-.297)/.035)**2-((y-.19)/.38)**2)
            orbit_depth = .034 if dead else .021
            cheek = exp(-((x-.013)/.074)**2-((y+.44)/.29)**2)
            hollow = exp(-((x-.184)/.048)**2-((y+.18)/.28)**2)
            surface = w-orbit*orbit_depth+.012*ridge-.016*nose+.023*cheek-(.027 if dead else .009)*hollow
            q0 = q+v(0, h*y+.009*max(0, y)**9, surface*z)
            shade = 1-.87*orbit-.63*nose+.33*ridge+.19*cheek-(.91 if dead else .29)*hollow
            m.point(skull, q0, tone*max(.07, shade), coat)
        if i:
            m.join(start+n*(i-1), n)
    close(m, start, n)
    # A row of raised shields continues over the bridge of the snout.
    for i in range(7):
        a = p+v(.308-.042*i, .004+.018*i)
        scute(m, skull, a, a+v(-.095, .045+.004*i), Y, .026+.006*i,
              hide, edge, coat, arch=.068)
        if i in (0, 3, 6) and kind not in ('gold', 'azure', 'faerie'):
            thorn(m, skull, a, v(-.038, .052+.006*i), .017, hide, horn)
    mandible(m, kind, skull, jaw, p, thin)
    for s in SIDES:
        eye_socket(m, kind, skull, p, s, thin)
        # Recessed nostril on an inclined oval rim.
        out = unit(v(.284, .46, s))
        along = unit(np.cross(Y, out))*s
        up = np.cross(out, along)*s
        width = .029 if dead else .018
        q = p+v(.299, -.031, s*.068*thin)
        m.loft(skull, '110e12', [(q+out*z, width*r, width*.54*r) for z, r in
               [(-.013, .8), (.002, 1), (.006, .89)]], 16, 0, out, along)
        path = [(q+out*.005+width*(cos(a)*along+.56*sin(a)*up),
                 .0035+.001*sin(a), horn if sin(a) > .3 else hide) for a in np.linspace(0, tau, 22)]
        spline(m, skull, hide, path, coat, n=7, steps=1, guide=out)
        for i in range(4):
            q = p+v(.177-.053*i, .027+.019*i, s*(.064+.008*i))
            scute(m, skull, q, q+v(-.153, .086+.016*i, .053*s), v(.2, .8, s),
                  .034, hide, edge, coat)
        if not dead:
            for i in range(5):
                q = p+v(.196-.042*i, -.058+.004*i, s*(.063+.012*i))
                thorn(m, skull, q, v(-.065-.009*i, -.064+.008*i, .055*s),
                      .017+.002*i, hide, horn)
            # Tile the upper lip with small, overlapping labial shields.
            for i in range(12):
                t = i/11
                q = p+v(.109+.211*t, -.051-.026*t, s*(.091-.036*t**.75)*thin)
                out = unit(v(.13, -.28, s))
                scute(m, skull, q+.013*Y, q+v(-.012, -.021, .009*s), out,
                      .012, hide, edge, arch=.1)
        else:
            # Open arch of the jugal below the hollow cheek.
            spline(m, skull, hide, [(p+v(.021, -.048, .11*s), .021),
                   (p+v(.116, -.062, .103*s), .012, edge),
                   (p+v(.198, -.066, .076*s), .008),
                   (p+v(.253, -.056, .064*s), .014, edge)], BONE, n=11)
        horns(m, kind, skull, p, s)
    if kind == 'lich':
        coronet(m, skull, p)
    # Fit the whole articulated head together, including horns and teeth.
    # The long back-swept crests retain their reach behind the smaller face.
    lift, _, length, depth, width = PROPORTIONS[kind]
    points = np.asarray(m.xyz[face:])-p
    x, y, z = points.T
    crest = np.clip(-x/.38, 0, 1)
    nose = np.clip((x-.13)/.24, 0, 1)
    z *= width*(1-.12*nose)
    y *= depth+.09*crest
    y += lift-(.024 if dead or kind == 'dragonyte' else .012)*nose
    x *= length+.09*crest
    m.xyz[face:] = list(points+p)


def eye_socket(m, kind, skull, p, s, thin):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    out = unit(v(.433, .136, s))
    along = unit(np.cross(Y, out))*s
    up = np.cross(out, along)*s
    c = p+v(.096, .008, .102*s*thin)
    # The pale bone rim wraps around a dark orbit. The living eye sits farther
    # forward with an iris, a narrow vertical pupil and separate lid margins.
    h = .041 if dead else .021
    m.loft(skull, '151219', [(c+z*out, w, h*r) for z, w, r in
           [(-.024, .031, .58), (-.006, .068, 1), (.009, .058, .88), (.013, .029, .43)]],
           22, 0, out, along, smooth=3)
    orb = c+.012*out
    iris = .010 if kind == 'lich' else .016 if dead else .012
    m.loft(skull, eye, [(orb+out*z, iris*w, iris*t, col) for z, w, t, col in
           [(-.008, 1.35, 1, eye), (.001, 1.16, .94, eye), (.006, .91, .81, eye),
            (.009, .67, .59, 'e9ffff' if dead else eye), (.01, .12, .16, 'ffffff' if dead else eye)]],
           18, LIGHT, out, along, smooth=2)
    if not dead:
        m.loft(skull, '16111a', [(orb+out*z, w, h0) for z, w, h0 in
               [(.006, .004, .013), (.011, .003, .011), (.012, .001, .005)]], 12, 0, out, along)
        m.oval(skull, 'ffffec', orb+.011*out+.005*up+.004*along, (.003, .003, .003), 8, LIGHT)
    else:
        # The necromantic glow trails toward the temple through the empty orbit.
        q = orb+.003*out
        spline(m, skull, eye, [(q+.033*along-.01*up, .002), (q, .011, 'b9fff8'),
               (q-.035*along+.012*up, .008), (q-.065*along+.037*up, .002)], LIGHT, n=9)
        if kind != 'lich':
            spline(m, skull, '4aeae0', [(q, .006), (q-.056*along+.038*up, .009),
                   (q-.104*along+.059*up, .004), (q-.137*along+.103*up, .001)], ICE, n=7)
    for sign in SIDES:
        path = []
        for j in range(14):
            t = j/13
            y = (.5-t)*.036+sign*h*(1 if dead else .69)*sin(pi*t)**.88
            x = (t-.5)*(.144 if dead else .104)
            pos = c+along*x+up*y+out*(.005+.012*sin(pi*t))
            path.append((pos, .003+(.012 if dead else .006)*sin(pi*t), hide if sign > 0 else web))
        spline(m, skull, hide, path, coat, n=9, steps=1, guide=out)
    spline(m, skull, hide, [(p+v(.21, -.019, s*.081), .011),
           (c+.036*up+.013*along, .022, edge), (p+v(.014, .079, s*.135), .037),
           (p+v(-.103, .103, s*.18), .022, edge), (p+v(-.214, .146, s*.222), .001, horn)],
           coat, n=12, steps=4)
    spline(m, skull, hide, [(p+v(.181, -.048, s*.077), .013),
           (p+v(.099, -.044, s*.109), .017, edge), (p+v(.012, -.037, s*.134), .024),
           (p+v(-.092, -.008, s*.167), .018, edge), (p+v(-.225, .022, s*.221), .001, horn)],
           coat, n=12, steps=4)


def mandible(m, kind, skull, jaw, p, thin):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    gape = {'green':.012, 'gold':.009, 'azure':.011, 'red':.022,
            'black':.184, 'faerie':.153, 'dragonyte':.112}.get(kind, .159)
    def lower(t):
        return p+v(.052+(.276-.27*gape)*t, -.08-(.045+gape)*t+.023*t**6)
    if not dead:
        # The tongue, gums and chin move with the jaw. Keep the palate and
        # upper teeth on the cranium so that the roar exposes both rows.
        m.loft(jaw, hide, [(lower(t)-.016*Y, .032-.015*t, .093-.055*t**2)
               for t in (0, .23, .47, .71, .88, 1)], 22, coat, X, Y, smooth=3)
        m.loft(jaw, '511a27', [(lower(t)+.011*Y, .016-.008*t, .075-.047*t)
               for t in (0, .23, .47, .71, .91)], 18, 0, X, Y, smooth=3)
        if gape < .1:
            m.loft(jaw, eye, [(lower(t)+(.012+gape*t*.31)*Y, .011+.003*t, .066-.041*t)
                   for t in (.08, .27, .54, .79, .96)], 16, LIGHT, X, Y, smooth=2)
        else:
            spline(m, jaw, '922b48', [(lower(.17), .018), (lower(.58)+.015*Y, .024),
                   (lower(.75)+.047*Y, .014), (lower(.93)+.02*Y, .004)], 0, n=12)
    else:
        spline(m, jaw, hide, [(lower(.86)-.061*Z, .013), (lower(.99)-.037*Z, .025),
               (lower(1.02), .019, edge), (lower(.99)+.037*Z, .025), (lower(.86)+.061*Z, .013)], BONE)
    thorn(m, jaw, lower(.95), v(-.037, -.091, .002), .027, hide, horn)
    for s in SIDES:
        q = p+v(.022, -.032, s*.091)
        path = [(q, .045), (q+v(-.012, -.058, s*.014), .049, edge)]
        for t in (.19, .48, .69, .83, .97, 1.02):
            path.append((lower(t)+v(0, -.013, s*(.083-.049*t**2)), .022-.005*t, hide))
        spline(m, jaw, hide, path, coat, n=14, steps=4)
        for i in range(3):
            a = q+v(.031*i, -.031-.023*i, .016*s)
            thorn(m, jaw, a, v(-.113+.014*i, -.074, .039*s), .024-i*.003, hide, horn)
        for row in (0, 1):
            count = 12 if row else 15
            for i in range(count):
                t = (i+.33)/count
                fang = i in (2, count-2)
                if row:
                    root = lower(t)+v(0, -.004, (.078-.044*t**2)*s)
                    length = .019+.018*fang
                    delta = v(.003, length, .001*s)
                else:
                    root = p+v(.094+.251*t, -.066-.025*t, (.084-.039*t**2)*s)
                    length = .028+.034*fang
                    delta = v(-.017, length*(-1), -.002*s)
                if gape < .1:
                    delta *= .68 if kind == 'red' else .5
                delta *= .93+.18*cos(4.2*i+row)
                r = .009 if fang else .0067
                spline(m, jaw if row else skull, 'cab694',
                       [(root, r, '8c7256'), (root+.27*delta+.003*X, r*.83),
                        (root+.66*delta+.003*X, r*.49, 'e9ddc9'),
                        (root+delta, .0007, 'fff3d4')], BONE, n=8, steps=2)


def horns(m, kind, skull, p, s):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    b = p+v(-.036, .061, .084*s)
    if kind == 'green':
        frill(m, skull, p, s)
        return
    if kind == 'faerie':
        for i in range(3):
            a = b+v(.054*i, 0, -.022*i*s)
            path = [(a, .034), (a+v(-.181, .065, .078*s), .024),
                    (a+v(-.304, .141, .129*s), .017, edge),
                    (a+v(-.411, .18+.081*i, .176*s), .009),
                    (a+v(-.536, .186+.122*i, .205*s), .004, edge),
                    (a+v(-.624, .263+.092*i, .235*s), .0008)]
            spline(m, skull, horn, path, BONE, n=12, steps=6, ridges=6)
        q = p+v(.059, -.097, .071*s)
        spline(m, skull, horn, [(q, .012), (q+v(.067, -.134, .096*s), .01),
               (q+v(.172, -.198, .138*s), .006, edge), (q+v(.204, -.289, .103*s), .004),
               (q+v(.149, -.34, .062*s), .002, eye)], BONE, n=9, steps=5)
    elif kind == 'red':
        # The main ram horn descends behind the ear, then curls back toward the sky.
        profile = [(0, 0, 0, .057), (-.081, .011, .061, .071), (-.195, -.009, .12, .064),
                   (-.28, -.022, .141, .05), (-.345, .012, .149, .046),
                   (-.366, .091, .149, .034), (-.325, .168, .135, .022),
                   (-.327, .203, .127, .013), (-.354, .214, .114, .008), (-.391, .19, .096, .001)]
        spline(m, skull, horn, [(b+v(x, y, s*z), r) for x, y, z, r in profile],
               BONE, n=16, steps=7, ridges=12)
        spline(m, skull, horn, [(b, .048), (b+v(-.072, .09, .037*s), .033),
               (b+v(-.152, .152, .04*s), .016, edge), (b+v(-.229, .136, .049*s), .001)],
               BONE, n=12, steps=8, ridges=5)
        for i in range(4):
            q = b+v(-.058-.046*i, .053, .062*s+i*.021*s)
            thorn(m, skull, q, v(-.062, .056, .008*s), .016, hide, horn)
    elif kind == 'gold':
        spline(m, skull, horn, [(b, .061), (b+v(-.118, .053, .094*s), .051, edge),
              (b+v(-.182, .148, .118*s), .036), (b+v(-.136, .247, .097*s), .018),
              (b+v(-.045, .293, .036*s), .001, 'ffeaba')], METAL, n=16, steps=11, ridges=9)
        for i in range(5):
            q = b+v(.037*i, -.023, .018*s)
            spline(m, skull, edge, [(q, .019), (q+v(-.122, .096, .023*s), .011),
                   (q+v(-.171, .156, .036*s), .008, horn),
                   (q+v(-.26, .162, .062*s), .001)], METAL, n=9, steps=3)
    elif kind == 'black':
        for i in range(2):
            q = b-.043*i*Y
            spline(m, skull, horn, [(q, .059), (q+v(-.136, .083, .101*s), .056, edge),
                  (q+v(-.235, .108-.057*i, .135*s), .044),
                  (q+v(-.345, .179-.107*i, .192*s), .037),
                  (q+v(-.474, .226-.138*i, .235*s), .018),
                  (q+v(-.587, .203-.178*i, .279*s), .001)],
                  BONE, n=14, steps=9, ridges=9)
    else:
        height = .059 if kind == 'azure' else .171 if kind == 'dragonyte' else .223
        length = .421 if kind == 'dragonyte' else .371
        path = [(b, .056), (b+v(-.068, .022, .059*s), .07, edge),
                (b+v(-.154, .035, .126*s), .054),
                (b+v(-.22, .04+height*.31, .156*s), .046),
                (b+v(-.301, .034+height*.46, .189*s), .032),
                (b+v(-length, .046+height, .177*s), .0012)]
        if kind == 'azure':
            path.insert(-1, (b+v(-.347, .059, .19*s), .021))
            path[-1] = (b+v(-.453, .141, .179*s), .001)
        spline(m, skull, horn, path, ICE if kind == 'azure' else BONE,
               n=14, steps=8, ridges=8)
        if kind == 'azure':
            for i in (2, 4):
                q = path[i][0]
                spline(m, skull, horn, [(q, .027), (q+v(-.059, .061, .031*s), .021),
                       (q+v(-.049, .109, .04*s), .002, 'e8faff')], ICE, n=10, steps=5)
        if kind != 'lich':
            q = b+v(.067, .009, -.026*s)
            spline(m, skull, horn, [(q, .034), (q+v(-.085, .087, .042*s), .03, edge),
                   (q+v(-.19, .114, .067*s), .018), (q+v(-.257, .211, .075*s), .001)],
                   BONE, n=12, steps=7, ridges=5)
        if kind in DEAD:
            q = b-.059*Y
            spline(m, skull, horn, [(q, .041), (q+v(-.175, .04, .119*s), .031),
                   (q+v(-.337, .096, .202*s), .019, edge),
                   (q+v(-.476, .077, .235*s), .001)], BONE, n=11, steps=7, ridges=6)
        elif kind == 'dragonyte':
            for i in range(8):
                q = b+v(-.032*i, .009+.011*i, .052*s+.017*s*i)
                scute(m, skull, q, q+v(-.116, .038, .045*s), s*Z, .048, hide, edge, BONE)
    for i in range(4):
        q = p+v(-.022, .031-.027*i, .101*s)
        d = v(-.238+.015*i, .054-.061*i, (.105+.022*i)*s)
        if kind in DEAD:
            if i%2 == 0:
                thorn(m, skull, q, 1.22*d, .036, hide, edge, n=10)
        elif kind == 'gold':
            spline(m, skull, edge, [(q, .016), (q+.6*d, .023, horn),
                   (q+d, .012), (q+1.6*d-.103*Y, .001)], METAL, n=9, steps=4)
        else:
            scute(m, skull, q, q+d, s*Z, .041, hide, edge, BONE, .56)


def frill(m, skull, p, s):
    # A scalloped frill spreads radially behind the cheek. The recessed
    # membrane follows the root and tip of each projecting ray exactly.
    def spoke(i, t):
        root = p+v(.023-.021*i, .061-.025*i, s*.109)
        reach = v(-.346+.009*i, .249-.09*i, s*(.158+.01*i))
        return root+t*reach+sin(t*pi)*v(-.026, .041-.014*i, .026*s)
    for i in range(7):
        path = [(spoke(i, t), .002+.024*(1-t), '83714d' if t > .77 else '52603a')
                for t in np.linspace(0, 1, 16)]
        spline(m, skull, '52603a', path, BONE, n=10, steps=1)
        if i == 0:
            continue
        for j in range(13):
            f = j/12
            arc = sin(f*pi)
            for k in range(15):
                t = k/14
                r = t*(.921-.264*arc*t*t)
                q = spoke(i-1+f, r)-.033*s*arc*Z*sin(t*pi)
                colour = 'a0894b' if k == 14 else '293725' if not j or j == 12 else '556434'
                u = m.point(skull, q, colour, VEINS)
                if j and k:
                    m.tris.extend([(u-16, u-15, u), (u-16, u, u-1)])


def coronet(m, skull, p):
    c = p+v(-.013, .079)
    m.loft(skull, '745436', [(c+t*Y, w, w*.96, col) for t, w, col in
           [(0, .119, '3c291f'), (.006, .129, 'b08a54'), (.014, .127, '683e29'),
            (.033, .125, '52382a'), (.039, .132, '9e7749'), (.045, .127, '37231b')]], 36, METAL)
    for i in range(9):
        a = i*tau/9
        out = v(cos(a), 0, sin(a))
        q = c+.122*out+.029*Y
        tip = q+v(-.058, .113+.043*cos(3*a))+.019*out
        scute(m, skull, q-.017*Y, tip, out, .023, '735435', 'd0ad7b', METAL)
        thorn(m, skull, q, tip-q, .013, '88633d', 'c4a06a', METAL, bend=out, n=7)
    for j in range(2):
        q = c+.139*X+.048*Y+.012*j*X
        r = .044-.015*j
        m.loft(skull, 'af905a' if not j else '36ffeb',
               [(q, .71*r, r), (q+.011*X, .6*r, .85*r), (q+.021*X, .23*r, .36*r)],
               4, LIGHT if j else METAL, X, Z)


def pinion(m, kind, s, shoulder, ulna, fan, joints, root, elbow, wrist, lift):
    hide, belly, horn, web, eye, edge = PAINT[kind]
    dead = kind in DEAD
    coat = BONE if dead else SCALES
    # Lift the carpus and taper into it along a swept leading edge.
    wrist = wrist+v(.054, .068 if kind != 'black' else .023)
    # Deltoid and triceps swell at the shoulder. The forearm has a narrow
    # second shaft and a pronounced wrist with a recurved thumb claw.
    spline(m, shoulder, hide, [(root, .087), (.81*root+.19*elbow, .069 if dead else .105, edge),
            (.55*root+.45*elbow, .033 if dead else .076), (.19*root+.81*elbow, .041),
            (elbow, .067, edge)], coat, n=16, steps=4)
    spline(m, ulna, hide, [(elbow, .061), (.82*elbow+.18*wrist, .043 if dead else .063),
            (.47*elbow+.53*wrist, .028 if dead else .05),
            (.21*elbow+.79*wrist, .022 if dead else .035), (wrist, .054, edge)],
            coat, n=14, steps=4)
    spline(m, ulna, hide, [(elbow-.02*X, .026), (.63*elbow+.37*wrist-.054*X, .018, edge),
            (.28*elbow+.72*wrist-.05*X, .014), (wrist-.019*X, .031)], coat, n=10)
    spline(m, ulna, horn, [(wrist-.018*Y, .039), (wrist+v(.038, .062), .033, edge),
            (wrist+v(.086, .069), .021), (wrist+v(.117, .044), .012),
            (wrist+v(.122, -.012), .001)], BONE, n=12, steps=4)
    thorn(m, ulna, elbow, v(-.164, -.054, .047*s), .051, hide, horn)
    if not dead:
        for i in range(7):
            t = .16+.117*i
            q = (1-t)*root+t*elbow+.053*s*Z
            scute(m, shoulder, q, q+v(-.147, -.093, .049*s), Z*s, .049, hide, edge)
    fold = .16 if kind == 'black' else .034
    if dead:
        ribs = [v(-.898, 1.18+lift, s*.999), v(-1.036, .893+lift*.87, s*.878),
                v(-1.056, .594+lift*.71, s*.692), v(-.919, .407+lift*.58, s*.493),
                v(-.61, .408+lift*.36, s*.312)]
    else:
        ribs = [v(-.893, .968+lift, s*(.97-fold)), v(-1.004, .748+lift*.71, s*(.891-fold)),
                v(-.98, .463+lift*.48, s*(.778-fold)), v(-.841, .362+lift*.44, s*(.596-fold)),
                v(-.604, .448+lift*.27, s*.403)]
    fingers = [joints[2], joints[2], joints[1], joints[0], joints[0]]
    def curve(i, t):
        if i == len(ribs):
            return (1-t)*wrist+t*elbow
        arc = v(-.046, .044, s*.049) if dead else v(-.054, .052, s*.079)
        return (1-t)*wrist+t*ribs[i]+arc*sin(pi*t)
    for i, bone in enumerate(fingers):
        path = []
        for j in range(25):
            t = j/24
            knuckle = exp(-((t-.36)/.044)**2)+exp(-((t-.73)/.038)**2)
            r = (.024-.016*t+.013*knuckle) if dead else (.034-.026*t+.006*knuckle)
            path.append((curve(i, t), r*(1.36 if not i else .89), edge if knuckle > .41 else hide))
        spline(m, bone, hide, path, coat, n=11, steps=1)
        end = ribs[i]
        thorn(m, bone, end, unit(end-curve(i, .93))*.104, .018, edge, horn)
        if i == 0:
            for j in range(5):
                q = curve(0, .15+j*.095)
                thorn(m, bone, q, v(-.101, .027, .059*s), .023, hide, horn)
        if dead:
            for t in (.36, .73):
                q = curve(i, t)
                thorn(m, bone, q, v(-.055, -.046, -.06*s), .026, hide, edge)
                m.oval(bone, hide, q, (.036, .039, .037), 10, BONE)
    # Use the same parametric boundary for ribs, membranes and veins so
    # the whole assembly stretches with its two neighbouring finger bones.
    fingers.append(ulna)
    for i in range(4 if dead else 5):
        if kind == 'bone' and i != 0:
            for j in range(3):
                q = curve(i, .24+j*.26)
                scute(m, fingers[i], q, q+v(-.046, -.13-.054*cos(i*3+j), .051*s),
                      s*Z, .024, '745b49', '392f2b', BONE, .42)
            continue
        def surface(t, f):
            arc = sin(t*pi)
            if dead:
                depth = .17*arc+.236*abs(sin(t*pi*4))**.61
                if kind == 'bone':
                    depth = .43*arc+.223*abs(sin(t*pi*5))**.52
            else:
                depth = .224*arc**.74+.024*abs(sin(t*pi*5))
            r = f-depth*f**4
            q = (1-t)*curve(i, r)+t*curve(i+1, r)
            billow = arc*sin(f*pi)
            wrinkle = .013*arc*sin(t*31+2*f)*f
            q += v(.033, -.048, -.048*s)*billow+s*wrinkle*Z
            return q
        def weight(t):
            return blend(fingers[i], fingers[i+1], t)
        steps = 20
        apex = m.point(fan, wrist, hide, VEINS)
        grid = {}
        def corner(k, j):
            if j == 0:
                return apex
            if (k, j) not in grid:
                t = k/20
                tone = edge if j == steps else web
                grid[k, j] = m.point(weight(t), surface(t, j/steps), tone, VEINS)
            return grid[k, j]
        for k in range(21):
            t = k/20
            for j in range(1, steps+1):
                # Emit only referenced corners around the two open windows.
                if kind == 'bone':
                    if not k or (k-5)**2+(j-13)**2 < 6 or (k-14)**2+(j-8)**2 < 7:
                        continue
                    m.tris.append((corner(k-1, j), corner(k, j-1), corner(k, j)))
                    if j > 1:
                        m.tris.append((corner(k-1, j), corner(k-1, j-1), corner(k, j-1)))
                    continue
                f = j/steps
                tone = web
                if k in (0, 20) or j == 1:
                    tone = hide
                elif j == steps:
                    tone = edge
                elif j >= 18 and k%5:
                    tone = belly if kind == 'gold' else web
                if kind == 'ghost' and (k in (1, 19) or j > 18):
                    tone = 'aedddb'
                u = m.point(weight(t), surface(t, f), tone, VEINS)
                if not k:
                    continue
                m.tris.append((u-steps, apex if j == 1 else u-1, u))
                if j > 1:
                    m.tris.append((u-steps, u-steps-1, u-1))
        if kind == 'bone':
            continue
        # Narrow veins fork out of the web and terminate in the scallops.
        for j in range(3):
            start = .24+.17*j
            target = .23+.216*j
            def vein_t(t):
                return .012+(target-.012)*t**1.36
            path = [(surface(vein_t(t), start+(1-start)*t), .0038-.0024*t)
                    for t in np.linspace(0, 1, 13)]
            spline(m, lambda t: weight(vein_t(t)), hide if kind != 'ghost' else edge,
                   path, VEINS, n=5, steps=1)
        path = [(surface(t, 1), .004+.002*abs(sin(5*pi*t))) for t in np.linspace(0, 1, 21)]
        spline(m, weight, edge if kind == 'ghost' else horn, path, VEINS, n=6, steps=1)


def moth(m, bone, pos, face, lobe):
    # The silken wing is framed by a broad dark rim and a branching vein
    # network. Violet ocelli grow lighter in the centre of each cell.
    def surface(h, t):
        end = .93-.169*h*h-.071*abs(sin(2*pi*h))**.61
        return pos(.019+t*end, h)+face*(.017*sin(t*pi)*sin(4*pi*h))
    for j in range(49):
        h = j/24-1
        for i in range(31):
            t = i/30
            q = surface(h, t)
            spot = exp(-((t-.63)/.099)**2-((abs(h)% .5-.25)/.107)**2)
            rim = exp(-((t-.878)/.027)**2)
            brightness = .6+.42*sin(t*pi)+.31*abs(sin(2*pi*h))
            paint = colour('682371')*brightness+colour('cc73db')*(spot+.18*rim)
            if i < 4 or i >= 29 or abs(h) > .96:
                paint = colour('38143d')
            u = m.point(bone, q, paint, VEINS)
            if i and j:
                m.tris.extend([(u-32, u-1, u), (u, u-31, u-32)])
    for i in range(5):
        h = i*.5-1
        spline(m, bone, '3e143e', [(surface(h, t), .016-.011*t) for t in np.linspace(0, 1, 26)],
               BONE, n=8, steps=1)
        q = surface(h, 1)
        thorn(m, bone, q, .106*unit(q-surface(h, .9)), .013, '602661', '321534')
        if i == 4:
            continue
        for j in range(3):
            for branch in SIDES:
                start = .14+.16*j
                path = []
                for t in np.linspace(0, 1, 13):
                    x = h+.25+branch*.25*(1-t**.93)
                    y = start+(.38-.079*j)*t
                    path.append((surface(x, y)+.006*face, .007-.003*t))
                spline(m, bone, '381631', path, VEINS, n=5, steps=1)
    spline(m, bone, '361232', [(surface(h, 1), .006) for h in np.linspace(-1, 1, 49)], BONE, n=7, steps=1)
