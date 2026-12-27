"""Broken masonry, climbing ivy and tidal margins. Heights are relative to the fitted piece."""
from math import cos, sin, pi, tau

import numpy as np

from grave_stonework import ashlar, settle, turned, X, Z
from obstacle_parts import Patch, FLINT, UP, MOSS, paint, radial


LIME = paint('acaa91')
KNOT = paint('614f37')


def runner(p, path, width, colour=MOSS):
    """Separate climbing stems. Leaf blades face alternately into and out of the wall."""
    a = np.asarray(path)
    p.tube(a, np.linspace(.009, .002, len(a)), KNOT, n=4)
    for i, centre in enumerate(a[1:]):
        yaw = i*2.39+p.u(-.36, .36)
        v = radial(yaw)
        out = radial(yaw+pi/2)
        r = width*p.u(.54, 1.24)
        shade = (colour*.57+paint('c8cd8a')*.56)*p.u(.87, 1.39)
        for t in (0, .45, 1):
            t0 = centre+v*r*t-UP*r*t*(.14+.41*t)
            row = [p.point(t0+out*r*j*.48-UP*r*.14*abs(j), shade*(.82+.34*t),
                           ((j+1)*.5, 1-t)) for j in (-1, 0, 1)]
            if t:
                p.strip('fern', prev, row)
            prev = row


def stairs(p):
    for i in range(5):
        h = .131*i+.131
        z = .32-i*.16
        seam = p.u(-.23, .24)
        for left, right in [(-.39, seam), (seam, .39)]:
            if i == 4 and right > .3:
                right -= .084
            ashlar(p, (left+right)*.5, h-.069, z, right-left-.006, .157, .241,
                   LIME*p.u(.54, .96), angle=p.u(-.095, .095), rough=.38)
        for sign in (-1, 1):
            p.rock(np.array([.358*sign, 0, z]), (.134, h*p.u(.68, 1.24), .18),
                   FLINT*p.u(.62, .99), n=7, lean=.17*sign)
    for side in (-1, 1):
        for j in range(4):
            path = [(side*(.29+.053*sin(j+q*7)), .744-q*.62+.018*j,
                     -.32+.826*q+.019*j) for q in np.linspace(0, 1, 10)]
            runner(p, path, p.u(.112, .154))


def column(p):
    i = len(p.points)
    profile = [(0, .202), (.032, .221), (.087, .213), (.106, .153), (.142, .162),
               (.17, .14), (.59, .119), (.674, .12), (.711, .139)]
    turned(p, np.zeros(3), profile, n=32, flutes=8)
    settle(p, i, -.33, .237, 0, lean=-1.73, yaw=.22)
    for j in range(9):
        x = p.u(.29, .46)
        p.rock(np.array([x, .04, p.u(-.19, .21)]), (.093, p.u(.09, .27), .115), LIME, n=7)
    for j in range(6):
        runner(p, [(-.29+j*.088+.044*cos(4*a), .223+.157*cos(a),
                    .16*sin(a)+.016*j) for a in np.linspace(-1.1, 2.45, 10)], .094)


def dolmen(p):
    for x, z, yaw in [(-.28, .056, -.19), (.27, .046, .12), (.072, -.22, .09)]:
        ashlar(p, x, .296, z, .184, .61, .294, FLINT*.86, angle=yaw, rough=.32)
        p.rock(np.array([x, 0, z]), (.196, .319, .182), FLINT*.74, n=10)
    ashlar(p, -.014, .657, -.024, .979, .184, .709, LIME*.88, angle=.067, rough=.47)
    for j in range(10):
        x, z = p.u(-.38, .36), p.u(-.22, .21)
        p.rock(np.array([x, .719+x*.047, z]), (.188, p.u(.027, .076), .155),
               MOSS*p.u(.6, 1.06), 'soil', n=7)
    for sign in (-1, 1):
        for j in range(4):
            runner(p, [(sign*(.196+j*.074+.045*sin(11*t+j)), .787-max(0, t-.31)*(.64+.07*j),
                        min(.39, .061+t)) for t in np.linspace(0, 1, 13)], .136)


def arch(p):
    for sign in (-1, 1):
        for j in range(2):
            ashlar(p, .34*sign, .128+j*.221, .0, .199, .226, .31, LIME, rough=.21)
        p.rock(np.array([.336*sign, 0, .04]), (.153, .241, .264), MOSS*.78, 'soil', n=9)
    for j in range(11):
        a = (j+.5)*pi/11
        ashlar(p, .338*cos(a), .423+.349*sin(a), p.u(-.026, .025),
               .212 if j == 5 else .175, .104, .31, LIME*p.u(.78, 1.05), angle=a+p.u(-.025, .025), rough=.26)
    for j in range(6):
        a = pi*(.12+j*.145)
        runner(p, [(.415*cos(a)+.041*sin(t*9+j), .42+.429*sin(a)-max(t-.16, 0)*(.36+.24*cos(j)),
                    min(.2, .034+t)) for t in np.linspace(0, 1, 10)], .109)
    for sign in (-1, 1):
        p.tuft(np.array([.361*sign, .073, .208]), .346, .185, count=9, key='fern')


def pool(p):
    # The exposed rim nearly surrounds a level, dark pool. Leave a channel to the sea.
    bed = np.array([-.021, .034, 0])
    p.rock(bed, (.434, .066, .331), FLINT*.59, 'soil', n=15)
    centre = p.point((0, .109, 0), (41, 66, 59))
    for j in range(19):
        a = tau*j/18
        q = p.point((.354*cos(a), .109, .272*sin(a)), (43, 55, 47))
        if j:
            p.tri('stillwater', centre, q, previous)
        previous = q
    for j in range(16):
        a = j*tau/16
        pt = np.array([.364*cos(a), 0, .281*sin(a)])
        high = .075 if j in (3, 4) else p.u(.125, .225)
        p.rock(pt, (p.u(.092, .161), high, p.u(.091, .141)), FLINT*p.u(.44, .9), n=7, lean=p.u(-.45, .32))
        if j in (2, 7, 10, 14):
            root = pt*.68+UP*.116
            for k in range(5):
                v = radial(a+1.93+.47*k)
                start = root+v*.011*k
                ribbon = p.u(.11, .205)
                for t in (0, .25, .5, .75, 1):
                    mid = start+v*ribbon*t+UP*(sin(t*pi)*.085-.025*t)
                    edge = radial(a+1.57+k*.37+sin(7*t)*.46)*(.034-.024*t)
                    row = [p.point(mid+s*edge, paint('b9a346')*(.73+.37*t), ((s+1)/2, t)) for s in (-1, 1)]
                    if t:
                        p.strip('bark', last, row)
                        p.strip('bark', row, last)
                    last = row
        if j%3 == 0:
            for k in range(2):
                p.rock(pt+.06*radial(a+k)+UP*high*.79, (.014, .026, .018), LIME, n=5)


def skiff(p):
    """Clinker-built boat heeled into the mud. Give each exposed strake a lap and a torn end."""
    wood = paint('936744')
    net = p.name == 'rural_net_boat'

    def plank(x, h, side):
        beam = .186*(1-.934*abs(x)**2.4)*(.56+.44*h)
        return np.array([x*.503, .061+.213*h+.115*x*x+.031*side, side*beam])

    for sign in (-1, 1):
        for j in range(5):
            tint = wood*p.u(.71, 1.28) if j > 1 else paint('625640')
            for k, x in enumerate(np.linspace(-1, 1, 13)):
                ring = []
                broken = not net and sign == 1 and j > 2 and k in (3, 4)
                for v, edge in enumerate((0, .9, 1.08)):
                    h = (j+edge)*.2
                    pos = plank(x, h, sign)
                    pos[2] += sign*(.009 if v else -.002)
                    if broken:
                        pos[0] += p.u(-.06, .02)
                    ring.append(p.point(pos, tint*(.63+.23*v), (.5*v, .5+.48*x)))
                if k and not (broken and k == 4):
                    p.strip('bark', prev if sign > 0 else ring, ring if sign > 0 else prev)
                prev = ring
        # A continuous inner skin closes the back faces of the overlapping planks.
        for k, x in enumerate(np.linspace(-1, 1, 13)):
            edge = .53 if not net and sign == 1 and k in (3, 4) else 1
            ring = [p.point(plank(x, t, sign)-Z*sign*.009, wood*(.55+.58*t),
                            (t, .5+.48*x)) for t in (0, edge*.54, edge)]
            if k:
                p.strip('bark', ring if sign > 0 else prev, prev if sign > 0 else ring)
            prev = ring
        p.tube([plank(x, 1, sign) for x in np.linspace(-1, 1, 11)], [.014]*11, wood, n=5)
        for x in (-.68, -.29, .13, .52, .78):
            p.tube([plank(x, t, sign)-Z*sign*.013 for t in (0, .4, .92)],
                   [.011, .014, .017], wood*.83, n=4)
    for x in (-.42, .34):
        p.tube([plank(x, .68, -1), plank(x, .69, 1)], [.036, .036], wood*1.16, n=4)
    p.tube([plank(x, 0, 0) for x in np.linspace(-1, 1, 9)], [.083]*9, wood*.57, n=5)
    for sign in (-1, 1):
        p.tube([plank(sign, t, 0) for t in (0, .78, 1.18)], [.027, .023, .016], wood, n=6, split=.028)
    if net:
        fishing_net(p)
        return
    for k in range(3):
        x, z = .16+k*.061, -.263+p.u(-.038, .017)
        base = np.array([x, .033, z])
        p.tuft(base, .232, .153, count=5, key='willow')
        tip = base+UP*p.u(.22, .38)+X*p.u(-.09, .07)
        p.tube([base, tip], [.006, .004], MOSS, n=4)
        p.tube([tip, tip+UP*.072], [.013, .008], KNOT, n=5)


def fishing_net(p):
    """Hang a sagging rope mesh over the near gunwale. Both directions share the same catenary."""
    def knot(u, v):
        return np.array([-.31+u*.44+.033*v, .307+.057*(u-.5)**2-.242*v-.034*sin(u*pi),
                         .179+.212*v+.037*sin(pi*v)+.023*sin(u*pi)])
    for j in range(12):
        p.tube([knot(j/11, v) for v in np.linspace(0, 1, 6)], [.004]*6, paint('bca77d'), n=4)
    for j in range(8):
        p.tube([knot(u, j/7) for u in np.linspace(0, 1, 12)], [.004]*12, paint('968560'), n=4)
    for i in range(6):
        p.rock(knot(i/5, .09), (.019, .032, .021), paint('ac7d48'), n=5)
    for j in range(3):
        p.tube([np.array([.274, .036+.012*j, .235])+.075*radial(a) for a in np.linspace(0, tau, 13)],
               [.009]*13, paint('b9a784'), n=4)
    p.tube([np.array([-.45, .249, -.117]), np.array([.396, .291, .153])], [.014, .011], KNOT, n=7)


def build(folder, spec):
    p = Patch(dict(spec, bottom=0))
    p.finish = 'estuary' if p.name in ('kelp_pool', 'grounded_skiff', 'rural_net_boat') else 'sepulchre'
    if p.name in ('grounded_skiff', 'rural_net_boat'):
        # Silt directly under the keel. Let the terrain show between the hull and the reeds.
        p.rock(np.array([0, -.014, 0]), (.401, .092, .173), FLINT*.67, 'soil', n=9)
    elif p.name != 'kelp_pool':
        p.bed(.434, .364, .073, moss=p.name in ('ivy_column', 'ivy_stairs', 'ivy_dolmen'))
    recipe = {'ivy_column': column, 'ivy_stairs': stairs, 'ivy_dolmen': dolmen,
            'flooded_arch': arch, 'kelp_pool': pool, 'grounded_skiff': skiff, 'rural_net_boat': skiff}
    recipe[p.name](p)
    if p.name in ('grounded_skiff', 'rural_net_boat'):
        p.rubble(4, span=.255, r=.041, y=.0)
    else:
        p.rubble(13, r=.054)
    return p.save(folder, float(spec['scale']))
