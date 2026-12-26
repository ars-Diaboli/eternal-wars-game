"""Rooted conifers for the snow and ice landmarks. Coordinates are (x, z, height)."""
from math import cos, sin, tau, pi, hypot


def fir(scene, x, z, y, height, radius, budget, *, species='fir', snow=.65, lean=(0, 0)):
    """Spend one tree's share of a landmark on a bole, forked sprays and drifts."""
    u, vertex = scene.u, scene.vertex
    phase = u(0, tau)
    wind = u(0, tau)
    pine, spruce = species == 'pine', species == 'spruce'
    bend = radius * u(.04, .13 if pine else .075)
    base = u(.155, .296) if pine else u(.145, .205)
    trunk = height * u(.019, .029)
    spent = 0

    def face(material, a, b, c):
        nonlocal spent
        scene.tri(material, a, b, c)
        spent += 1

    def join(material, prev, cur):
        for a, b, c, d in zip(prev, prev[1:], cur, cur[1:]):
            face(material, a, b, c)
            face(material, c, b, d)

    def axis(t):
        sway = bend * sin(pi * t)
        return (x + lean[0]*t*t + sway*cos(phase+4*t),
                z + lean[1]*t*t + sway*sin(phase+3*t), y + height*t)

    # A flared base with roots tapering into the soil. Split the bark UV seam.
    sides = 6 if budget < 1900 else 8
    prev = []
    for t, width in ((-.019, 1.65), (.052, 1.18), (base, 1), (.43, .76),
                     (.68, .47), (.89, .26), (1, .06)):
        px, pz, py = axis(t)
        ring = []
        for j in range(sides+1):
            a = tau*j/sides
            r = width*trunk*(1+.1*sin(3*a+phase))
            light = (.66+.26*t+.1*cos(5*a+phase)) if t > 0 else .44
            ring.append(vertex(px+r*cos(a), pz+r*sin(a), py,
                               tuple(k*light for k in (168, 129, 106)), (j/sides, 1-3*t)))
        if prev:
            join('bark', ring, prev)
        prev = ring
    for j in range(4):
        a = phase + j*pi/2 + u(-.46, .46)
        tip = u(3, 5)
        root = [vertex(x+trunk*r*cos(a+w), z+trunk*r*sin(a+w), y+h*trunk,
                       (105, 78, 60), (w+.5, 1-.34*h)) for w, r, h in
                ((-.47, 1.18, -.35), (0, 1, 2.71), (.47, 1.18, -.35), (0, tip, -.25))]
        face('bark', root[0], root[1], root[3])
        face('bark', root[3], root[1], root[2])

    # Charge all arms and snow patches before drawing. Larger trees gain curved
    # side shoots and more wind-sculpted ridges without growing a denser core.
    forks = 3 if budget < 1200 else 5
    segments = 2 if budget < 1600 else 3 if budget < 2900 else 5
    shoulders = budget >= 2100
    drift_cost = (8 if shoulders else 4)*segments
    arm_cost = 6 + 8 + 2*forks
    count = min(54, int((budget-spent-12) / (arm_cost + drift_cost*snow)))
    if count < 10:
        raise ValueError(f'Conifer budget too small: {budget}')
    # Rank exposure independently of draw order so the lower branches never
    # consume the snow allowance before the crown is reached.
    patches = min(round(snow*count), (budget-spent-12-arm_cost*count) // drift_cost)
    exposure = [u(0, 1) + .28*i/count + .14*cos(phase+i*2.39996-wind) for i in range(count)]
    snowy = set(sorted(range(count), key=exposure.__getitem__, reverse=True)[:patches])
    colour = (207, 220, 244) if spruce else (233, 239, 211) if pine else (213, 237, 228)
    for i in range(count):
        f = (i+u(.08, .93))/count
        t = base + f*(.961-base)
        a = phase + i*2.39996 + u(-.24, .24)
        ca, sa = cos(a), sin(a)
        across = cos(a-wind)
        px, pz, py = axis(t)
        scale = (1-f)**(.58 if pine else .83 if spruce else .74)
        reach = radius * (.125+.83*scale) * u(.76, 1.08) * (1+.1*across)
        if pine:
            reach *= .83+.25*sin(pi*f)
        # A sparse sapling needs wider sprays around its exposed centre.
        spread = reach * u(.26, .37) * (1+.19*max(0, 1-count/54)+.19*f)
        curl = u(-.17, .17)
        weighted = i in snowy
        slope = u(-.27, .04) + .4*f**3 + (.2 if pine else -.1 if spruce else 0)
        sag = u(.073, .16) + (.072 if weighted else 0)
        light = u(.72, .93) + .11*f

        def point(r, w, rise):
            length = reach*r
            lateral = spread*w + curl*length*r
            h = reach*(slope*r - sag*sin(pi*r)) + spread*rise
            # Low branches turn outward as they meet the snow on the ground.
            bottom = -.45*(py-y)
            if h < bottom:
                h = bottom + bottom*(h-bottom)/h
            length_ratio = hypot(length, lateral)/radius
            if length_ratio > .88:
                inset = (.88+.12*(length_ratio-.88)/(length_ratio-.76))/length_ratio
                length *= inset
                lateral *= inset
            return px+ca*length-sa*lateral, pz+sa*length+ca*lateral, py+h

        def at(r, w, rise, tint, uv):
            return vertex(*point(r, w, rise), tint, uv)

        def needles(k):
            return tuple(min(255, v*light*k) for v in colour)

        # The woody arm disappears into a long folded spray. The spine is
        # higher than the wings, which sag irregularly under the snow load.
        twig = []
        for r, width in ((0, .058), (.56, .023)):
            ring = [at(r, width*cos(j*tau/3), width*sin(j*tau/3),
                       (105, 75, 58), (j/3, r)) for j in range(3)]
            if twig:
                join('bark', ring+ring[:1], twig+twig[:1])
            twig = ring
        prev = []
        roll = u(-.32, .32)
        spray = []
        for r, width, lift in ((0, .71, -.11), (.52, .94, .08), (1, .73, -.085)):
            spray.append([point(r, w*width, lift-.34*abs(w)+w*roll) for w in (-1, 0, 1)])
            row = [vertex(*p, needles(.68+.42*r-.09*abs(w)), ((w+1)*.5, 1-r))
                   for w, p in zip((-1, 0, 1), spray[-1])]
            if prev:
                join('needles', prev, row)
            prev = row
        for j in range(forks):
            r = .11 + .56*(j+u(0, 1))/forks
            side = (-1 if (i+j)%2 else 1)
            run = u(.20, .39)
            sweep = side*u(.66, 1.18)*(1-.31*r)
            drop = u(-1.17, .39) - (.26 if spruce else 0)
            roll = u(-.49, .49)
            wing = u(.35, .63)
            prev = []
            for v in (0, 1):
                row = [at(r+run*v-.18*sweep*w, v*sweep+wing*w, v*drop+w*roll,
                          needles(.72+.31*v), ((1+w)*.5, 1-v)) for w in (-1, 1)]
                if prev:
                    join('needles', prev, row)
                prev = row
        if weighted:
            start = u(.065, .42)
            end = u(.55, .91)
            depth = u(.32, .77)
            prev = []
            for j in range(segments+1):
                v = j/segments
                r = start+(end-start)*v
                ridge = sin(pi*v)**.47
                offset = u(-.15, .15)
                row = []
                for w in ((-1, -.62, 0, .62, 1) if shoulders else (-1, 0, 1)):
                    w1 = offset + w*depth*u(.69, 1.13)*(.22+.67*ridge)
                    lift = (.13*ridge*(1-w*w) - .052*(1-ridge) + u(-.055, .044))*spread
                    value = u(.89, 1) - .21*w*w
                    step = (end-start)/segments
                    pos = _bough(spray, r+u(-.26, .26)*min(step, r, 1-r), w1)
                    row.append(vertex(pos[0], pos[1], pos[2]+lift,
                                      tuple(c*value for c in (212, 230, 245))))
                if prev:
                    join('stone', prev, row)
                prev = row
    # Fold three upright terminal sprays around the exposed leader.
    for i in range(3):
        angle = phase + i*tau/3
        prev = []
        for t, w in ((.918, .069), (.96, .093), (1.004, .064)):
            a, b, h = axis(t)
            row = [vertex(a+radius*w*k*cos(angle), b+radius*w*k*sin(angle), h, colour,
                          ((k+1)/2, (1.004-t)/.086)) for k in (-1, 1)]
            if prev:
                join('needles', prev, row)
            prev = row
    assert spent <= budget
    return spent


def _bough(rows, r, w):
    """Set snow on the actual folded spray, including its roll and sag."""
    i, j = int(r >= .52), int(w >= 0)
    v = (r - .52*i) / (.48 if i else .52)
    u = w + 1 - j
    a, b = rows[i][j:j+2]
    c, d = rows[i+1][j:j+2]
    if u+v > 1:
        a, b, c = d, c, b
        u, v = 1-u, 1-v
    return tuple(x + u*(y-x) + v*(z-x) for x, y, z in zip(a, b, c))
