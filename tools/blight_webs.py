"""Gossamer sheets, tattered cocoons and funnel weavers on the old wood."""
from math import pi, sin, tau

import numpy as np

from obstacle_parts import BARK, FLINT, UP, paint, radial
from woodland_obstacles import roots, snag


SILVER = paint('ddd4bc')
SHALE = paint('887f81')


def veil(s, a, b, c, d, sag=.10):
    """Top left/right then bottom left/right. Pull the silk tight at its four anchors."""
    wind = radial(s.u(0, tau))*sag*.44
    phase = s.u(0, tau)
    for j in range(5):
        y = j/4
        left, right = a+(c-a)*y, b+(d-b)*y
        row = []
        for i in range(6):
            x = i/5
            tension = sin(pi*x)
            drop = tension*sag*(1-.41*y)
            p = left+(right-left)*x-UP*drop
            p += wind*(sin(pi*y)+sin(9*x+phase)*tension*.49)
            row.append(s.point(p, SILVER*s.u(.82, 1.06), (x, y)))
        if j:
            s.strip('silk', prev, row)
        prev = row


def sac(s, base, height, radius, angle, n):
    """Twisted shroud enclosing a dark, torn-off opening. Strands meet below the split."""
    u = s.u
    axis = UP+radial(angle)*u(.16, .43)
    tint = SILVER*u(.74, 1.05)
    ribs = [u(.78, 1.17) for _ in range(n)]
    torn = u(0, 1) < .33
    tip = [(1, .38), (.94, .25), (.81, .08)] if torn else [(.93, .38), (.98, .21), (1, .044)]
    for j, (t, w) in enumerate([(0, .34), (.19, .82), (.44, 1), (.68, .93), (.87, .68)]+tip):
        row = []
        for i in range(n):
            a = i*tau/n+angle+t*.84
            edge = radial(a)*radius*w*ribs[i]
            p = base+axis*t*height+edge+UP*radius*u(-.135, .12)
            shade = (.6+t*.47) if not torn or j < 6 else .24
            row.append(s.point(p, tint*shade*u(.81, 1.13), (i/n, 1-t)))
        if j:
            s.strip('birch', prev+[prev[0]], row+[row[0]])
        prev = row
    for k in range(3):
        a = angle+k*2.35
        cord = [base+axis*height*t+radial(a+t*3.1)*radius*w for t, w in
                [(0, .36), (.34, 1.08), (.58, 1.12), (.81, .87), (.97, .23)]]
        s.tube(cord, [.004, .011, .009, .007, .002], SILVER*.83, 3, key='birch')
    return base+axis*height


def cluster(s, nursery):
    u = s.u
    for j in range(9):
        a = j*2.4
        offset = radial(a)*(.082 if j < 3 else .266)
        p = offset+UP*(u(.21, .416) if nursery else .031)
        h = u(.326, .501) if j < 3 else u(.161, .306)
        top = sac(s, p, h, h*u(.274, .43), a, 15 if j < 3 else 10)
        if j:
            veil(s, last, top, prior, p+offset*.68, .049)
        last, prior = top, p
        if nursery:
            heel = radial(a)*.177+UP*.138
            joint = offset*1.14+UP*.354
            end = radial(a+.32)*.337+UP*u(.515, 1.011)
            s.tube([heel, joint, end], [.091, .065, .021], BARK*u(.64, 1.13), 7, split=.112)
            veil(s, end, top, joint, p, .047)
        else:
            s.rock(offset*u(1.23, 1.7), (.103, u(.074, .161), .131), SHALE*u(.69, 1.12), n=8)
    if nursery:
        s.tube([UP*.002, UP*.206, UP*.426, UP*.564], [.262, .211, .214, .196],
               BARK*.77, 14, split=.241, hollow=True)
        roots(s, UP*.198, .493, .177, 12, BARK*.83, collar=.087, y=.002)
    else:
        for j in range(5):
            p = radial(j*2.4)*.391
            s.tube([p, p*.81+UP*.16, p*.74+UP*.206+radial(j)*.108], [.047, .029, .004], BARK)


def funnel(s):
    u = s.u
    ring = []
    for j in range(14):
        a = j*tau/14
        p = radial(a)*u(.382, .512)
        h = (.469-.217*sin(a))*u(.74, 1.24)
        s.rock(p, (.17, h, .191), SHALE*u(.73, 1.14), n=11, lean=u(-.47, .28))
        s.rock(p*1.29, (.145, h*.49, .151), FLINT*.81, n=7)
        ring.append(p*.97+UP*h*.741)
    mouth = UP*.168+radial(1.47)*.069
    for j, p in enumerate(ring):
        q = ring[j-1]
        inner = mouth+radial(j*tau/14)*.143
        other = mouth+radial((j-1)*tau/14)*.143
        # A continuous lining darkens towards the tunnel. Silk spans the gaps above.
        rows = []
        for a, b in ((q, other), (p, inner)):
            edge = [a, a*.53+b*.47-UP*.074, b, b*.53+mouth*.47-UP*.107]
            rows.append([s.point(v, SILVER*t, (.28+.2*len(rows), i/3))
                         for i, (v, t) in enumerate(zip(edge, [.47, .49, .34, .036]))])
        s.strip('birch', rows[1], rows[0])
        veil(s, q, p, other, inner, .03)
        s.tube([p, .6*p+inner*.4-UP*.049, inner], [.007, .005, .002], SILVER*.91, 4)
        if j in (0, 6, 9):
            snag(s, p*.97, p[1]+.314, .059, forks=4)
            veil(s, p+UP*.241, q, p, inner)
    s.rock(mouth-UP*.126, (.13, .066, .118), paint('28231e'), 'soil')


def cache(s):
    left, right = radial(pi)*.475, radial(0)*.463
    snag(s, left, .891, .079, forks=6)
    snag(s, right, .937, .091, forks=6)
    arm = [left+UP*.777, np.array([-.257, .813, .045]), np.array([.055, .731, -.029]),
           np.array([.274, .779, -.044]), right+UP*.751]
    s.tube(arm, [.079, .091, .064, .071, .055], BARK, 12, split=.081)
    for j, p in enumerate(arm[1:-1]):
        base = p-UP*s.u(.282, .471)
        top = sac(s, base, .198, .077, j*2.4, 11)
        s.tube([top, p], [.016, .006], SILVER, 4, key='birch')
        veil(s, arm[j], p, base+radial(2.6)*.18, base, .091)
        foot = base.copy()
        foot[1] = .006
        s.rock(foot+radial(j*2.4)*.133, (.176, .167, .23), SHALE, n=9)
    veil(s, arm[0], arm[1], left+UP*.246, arm[1]-UP*.308)
    veil(s, arm[-2], arm[-1], right+UP*.124, right+UP*.263)
    for j in (0, 3):
        junction = arm[j]
        end = junction+radial(j*2.7)*.313+UP*.15
        s.tube([junction, junction+UP*.101, end], [.043, .033, .018], BARK, 8, split=.082)
        for i in range(5):
            v = radial(i*2.4)*.123
            s.tube([end, end+v+UP*.039, end+v*1.4+UP*.133], [.014, .009, .002], BARK, 4)
        s.tube([junction, junction+UP*.042+radial(j)*.09, arm[j+1]], [.026, .019, .008], SILVER, 6)


def crags(s):
    u = s.u
    banks = []
    for side in (-1, 1):
        p = radial(0)*side*.574
        h = .831 if side < 0 else .663
        s.rock(p, (.197, h, .262), SHALE, n=15, lean=.12*side)
        for j in range(8):
            v = radial(j*2.4)*u(.108, .171)
            s.rock(p+v, (.117, h*u(.21, .974), .141), SHALE*u(.69, 1.27),
                   n=11, lean=-.33*side)
        snag(s, p+radial(4)*.164, h+.164, .068, forks=5)
        banks.append((p+UP*h*.941, p*.873+UP*.134))
    for j in range(10):
        s.rock([u(-.517, .513), .004, u(-.33, .351)], (.139, u(.063, .159), .14),
               FLINT*u(.77, 1.11), n=8)
    (a, c), (b, d) = banks
    veil(s, a, b, c, d, .084)
    veil(s, a+UP*.136, b+UP*.173, c+radial(4)*.182, d+radial(4)*.218, .121)
    for j in range(9):
        t = j/9
        p = c+(a-c)*t
        q = d+(b-d)*(.071+t*.92)
        path = [p+(q-p)*x-UP*.165*sin(pi*x)+radial(1.57)*.048*sin(8*x) for x in np.linspace(0, 1, 9)]
        s.tube(path, [.004]*9, SILVER*.79, 3, key='birch')
    for j in range(7):
        sac(s, np.array([u(-.37, .31), .037, u(-.182, .271)]), u(.117, .262), .063, 2.4*j, 8)


def spider_site(s):
    if s.name == 'brood_nest' or s.name == 'split_nursery':
        cluster(s, s.name == 'split_nursery')
    elif s.name == 'funnel_den':
        funnel(s)
    elif s.name == 'hanging_cache':
        cache(s)
    elif s.name == 'silk_crags':
        crags(s)
    else:
        raise ValueError(s.name)
