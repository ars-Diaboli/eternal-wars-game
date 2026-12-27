"""Glacial blocks, frost-split tors and coastal stacks in fitted obstacle coordinates."""
from functools import lru_cache
from math import cos, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import paint


@lru_cache(maxsize=None)
def shell(nx, ny, nz):
    """A closed grid with common edges. Long beds need more samples along the strike."""
    steps = np.array([nx, ny, nz])
    corners = {}
    faces = []
    for axis in range(3):
        j, k = (axis+1) % 3, (axis+2) % 3
        for side in (0, steps[axis]):
            for u in range(steps[j]):
                for v in range(steps[k]):
                    q = []
                    for a, b in ((u, v), (u+1, v), (u+1, v+1), (u, v+1)):
                        key = tuple(np.roll((side, a, b), axis))
                        q.append(corners.setdefault(key, len(corners)))
                    if side == 0:
                        q.reverse()
                    if (u+v) % 2:
                        q = q[1:]+q[:1]
                    faces.extend((q[:3], [q[0], q[2], q[3]]))
    return np.array(list(corners))*2/steps-1, np.array(faces)


def block(p, x, z, w, d, h, color, steps, *, y=0, angle=0, lean=0, dip=0, taper=.13,
          wear=.52, key='rock', lichen=0, snow=0, cleft=None):
    """Half spans in X/Z, full height in Y. Chip a tilted bed along intersecting joints."""
    grid, faces = shell(*steps)
    rng = np.random.default_rng(p.rng.getrandbits(32))
    noise = rng.uniform
    q = grid + (abs(grid) < .999)*noise(-.43, .43, grid.shape)/steps
    # Glacial abrasion rounds the original edges. Planar breaks then expose fresh facets.
    q = q*(1-wear)+wear*unit(q)
    planes = unit(noise(-1, 1, (7, 3)))
    q /= np.maximum(1, (q@planes.T/noise(.76, 1.12, len(planes))).max(axis=1, keepdims=True))
    a, b, c = q.T
    phase = p.u(0, tau)
    scar = np.maximum(0, np.cos(a*2.7+c*1.6+phase))**3
    fault = np.exp(-48*(b+.27*a-.42*cos(phase))**2)
    edge = 1-taper*(.5+b*.5)-.21*scar*fault
    edge += .043*np.sin(b*5+c*2+phase) + noise(-.036, .036, len(q))
    dx, dz = w*a*edge, d*c*edge
    rise = (1+b)*.5
    height = h*(rise + noise(-.023, .023, len(q)) + .051*np.sin(a*4+phase+c)*rise)
    height += dip*a + p.u(-.12, .12)*h*c
    points = np.column_stack((x+dx*cos(angle)-dz*sin(angle)+lean*rise,
                              np.maximum(0, y+height), z+dx*sin(angle)+dz*cos(angle)))
    # Iron stains and thin pale seams run across the exposed face. Lichen collects on
    # shoulders in patches large enough to survive the middle distance switch.
    vein = np.sin(12*b+4*a-c*2+phase+.62*np.cos(a*3+phase))
    tone = (.81+.28*rise+noise(-.063, .063, len(q))-.23*fault*scar+.1*vein**12)
    if cleft is not None:
        # Follow a continuous grid line over the crown and into the face. Keep the
        # neighbouring lips close together so the shadow line survives at travel zoom.
        offset = grid[:, 0] - 2*cleft/steps[0]
        joint = abs(offset) < .001
        points[:, 0] += .092*c+.021*np.sin(c*4+b*3)
        lip = abs(offset) < 2.1/steps[0]
        points[lip, 0] -= offset[lip]*w*.54
        points[joint, 1] *= .82
        points[joint, 2] += (z-points[joint, 2])*.27
        tone[joint] *= .39
    tint = paint(color)*tone[:, None]
    exposure = b+.48*np.sin(4*a+phase)+.48*np.sin(6*c-a)
    if lichen:
        cover = np.clip(exposure-.36+noise(-.24, .24, len(q)), 0, 1)[:, None]*lichen
        tint = tint*(1-cover)+paint('afb264')*cover
    if snow:
        cover = np.clip((b+.26*np.sin(a*6+phase)+.33*c-.55)*4, 0, 1)
        points[:, 1] += snow*cover
        tint += (paint('f9fdff')-tint)*cover[:, None]
    start = len(p.points)
    for point, rgb in zip(points, tint):
        p.point(point, rgb)
    for i, j, k in faces:
        # Skip triangles entirely buried in the contact plane.
        if points[[i, j, k], 1].max() > 0:
            finish = 'crystal' if snow and cover[[i, j, k]].mean() > .5 else key
            p.tri(finish, start+i, start+j, start+k)


def debris(p, colour, sites, count, radius, *, snow=False):
    """Scatter flakes downslope from a few active joints, leaving the other feet clear."""
    u = p.u
    for x, z, angle in sites:
        for j in range(count):
            ratio = 1-j/count
            r = radius*(.31+.82*ratio**2)*u(.84, 1.19)
            a = angle+u(-.72, .72)
            d = radius*(1-ratio)*u(1.4, 2.45)
            grid = (4, 3, 3) if j == 0 else (3, 2, 2) if j < count/2 else (2, 1, 2)
            block(p, x+cos(a)*d, z+sin(a)*d, r, r*u(.48, .94), r*u(.54, 1.42),
                  p.rng.choice(colour), grid, angle=a+u(-.5, .5), y=-r*.1,
                  dip=r*u(-.22, .22), snow=.048 if snow and j < 2 else 0)


def basalt(p):
    """Tight polygonal columns with short, dislocated blocks at the broken end."""
    u = p.u
    for j, heights in enumerate(((.72, 1.31, 1.16, .91), (.43, .87, 1.14, .77, .39),
                                 (.31, .49, .85, .58), (.22, .31, .47))):
        for i, h in enumerate(heights):
            x, z = (i-(len(heights)-1)/2)*.327-.08*j, j*.286
            phase = u(-.13, .13)
            profile = np.arange(12)*tau/12+phase
            r = np.tile([.196, .169], 6)*[u(.91, 1.06) for _ in profile]
            joints = u(.37, .82)
            crown = np.sin(profile+u(0, tau))*u(.028, .077)
            colour = paint(p.rng.choice(('757981', '797979', '858784', '686e77')))
            for t, width in ((0, .96), (.16, 1), (joints-.06, 1), (joints, .912),
                             (joints+.036, 1), (.91, .986), (1, .81), (1, .43)):
                ring = []
                for n, a in enumerate(profile):
                    size = r[n]*width*u(.971, 1.03)
                    y = max(0, h*t+(crown[n]+u(-.015, .015))*t)
                    pos = (x+cos(a)*size+.12*t*h, y, z+sin(a)*size-.062*t*h)
                    value = u(.92, 1.08)*(.76+.35*t)*(.62 if t == joints else 1)
                    ring.append(p.point(pos, colour*value))
                if t:
                    p.strip('rock', prev+[prev[0]], ring+[ring[0]])
                prev = ring
            top = p.point((x+.12*h, h, z-.062*h), colour)
            for n in range(len(ring)):
                p.tri('rock', ring[n-1], top, ring[n])
    block(p, .017, .314, .754, .639, .267, '747478', (9, 3, 7), key='soil')
    block(p, -.816, .776, .251, .179, .29, '737777', (5, 4, 5), angle=-.67, dip=.132)
    block(p, .49, .685, .382, .153, .248, '888888', (7, 3, 4), angle=-.91, dip=-.104)
    debris(p, ['73736d', '696a70'], [(-.896, .269, 1.6), (.123, .932, -.39)], 7, .168)


def glacial(p):
    # The buttress and talus lie in the lee of the scoured dome.
    block(p, -.11, -.05, .72, .61, .89, 'c9b89d', (14, 12, 13), wear=.77, dip=.114,
          taper=.04, angle=-.31, y=-.067, lean=.072, lichen=.5, cleft=0)
    block(p, .394, .11, .26, .38, .45, 'ae9c81', (7, 7, 6), angle=-.24, dip=-.13, lean=.083)
    block(p, -.172, .38, .36, .213, .139, '978f79', (7, 3, 4), angle=-.42, key='soil')
    debris(p, ['907d68', 'adb0a0', '8f8c87'], [(.42, .45, 2.414), (-.594, .266, 1.3)], 6, .186)


def riven(p):
    # Splayed joints across the crown leave three closely spaced keystones.
    for x, z, w, d, h, tilt, a, colour in (
            (-.269, -.061, .351, .512, 1.14, -.054, .17, 'bcb5a8'),
            (.183, -.255, .365, .368, .98, .056, -.123, 'b4b1a6'),
            (.194, .258, .352, .287, .867, .071, .084, 'bfb7ab')):
        block(p, x, z, w, d, h, colour, (9, 13, 8), angle=a, lean=tilt, dip=-.058,
              wear=.18, taper=.004, lichen=.45)
    block(p, .084, .447, .327, .22, .349, 'b3a995', (6, 5, 5), dip=-.102)
    debris(p, ['978f80', 'aca9a3'], [(-.436, .49, .94), (.604, -.063, 1.64)], 6, .207)


def capstone(p):
    for i, (x, z, w, d, y, h, a, slope) in enumerate((
            (.03, .04, .59, .484, -.034, .33, .29, -.074),
            (.013, -.011, .456, .391, .18, .275, -.46, -.024),
            (-.021, .01, .393, .31, .352, .264, -.39, -.034),
            (.081, -.041, .762, .478, .506, .462, -.17, -.081))):
        block(p, x, z, w, d, h, 'bab49a' if i == 3 else '9c9688',
              (14, 7, 11) if i == 3 else (10, 4, 8), y=y, angle=a, dip=slope,
              key='bedded' if i < 3 else 'rock', wear=.51, lichen=.87, lean=.055, taper=-.07,
              cleft=-2 if i == 3 else None)
    block(p, .463, -.137, .266, .251, .319, '908e7f', (6, 4, 5), dip=-.122, lean=.077)
    debris(p, ['8f8577', 'a4a295'], [(-.538, .245, 1.22), (.428, .358, 2.93)], 7, .195)


def ironstone(p):
    for i, h in enumerate((.312, .514, .675, .79, .739, .453, .52, .23)):
        x = i*.218-.893
        width = p.u(.088, .177)
        z = .17*sin(4*x)+p.u(-.042, .042)
        block(p, x, z, width, p.u(.184, .343), h, p.rng.choice(('ac704c', 'a67957', '925940')),
              (4, 8, 6), angle=.52, lean=h*.61, dip=p.u(-.053, .012), key='bedded', taper=.32)
        if i not in (2, 6):
            block(p, x+.08, z+.221, .15, .16, h*p.u(.27, .61), '8a533c', (3, 3, 4),
                  lean=.114, angle=.56, dip=p.u(-.032, .046))
    block(p, -.04, -.073, .93, .292, .143, '937053', (10, 3, 5), angle=.231, key='soil')
    debris(p, ['b2774a', '774535', '9c8165'], [(-.76, .152, .53), (.84, .232, .12)], 6, .157)


def moraine(p):
    # Broad end moraine with a few pale travelled boulders above the darker till.
    for j, profile in enumerate(((.23, .42, .48, .35, .29), (.31, .54, .71, .58, .38, .26),
                                 (.25, .48, .48, .32, .21), (.17, .24, .28, .23))):
        for i, h in enumerate(profile):
            x = (i-(len(profile)-1)/2)*.305+p.u(-.081, .081)
            z = (j-1)*.349+.135*sin(x*3)+p.u(-.057, .057)
            colour = p.rng.choice(('a3947b', '939285', '888889', 'c5b8a7', '8e98a1'))
            block(p, x, z, h*.32+.115, p.u(.203, .34), h, colour, (6, 6, 5) if h > .4 else (3, 3, 3),
                  angle=p.u(-.7, .7), wear=.92, y=-.03, dip=p.u(-.068, .068), lichen=.24)
    block(p, -.053, .146, .847, .721, .137, '8e8777', (8, 3, 8), key='soil')
    block(p, -.316, .532, .334, .25, .389, 'a1947f', (6, 5, 6), wear=.92, angle=.382)
    debris(p, ['967858', '898880', '817c76'], [(-.79, .315, .76), (.415, .682, -.132)], 7, .163)


def fissure(p):
    # Blue ice wedged between two retreating faces of gneiss.
    for sign in (-1, 1):
        block(p, .34*sign, -.162, .466, .365, .66*(1.65-sign*.28), '727984',
              (10, 13, 10), lean=sign*.234, angle=-.26, dip=-.13, wear=.29, snow=.081)
        block(p, sign*.578, .238, .287, .284, .41, '878480', (6, 6, 6),
              dip=.093, key='bedded', snow=.084)
    for i, h in enumerate((.43, .71, 1.04, .731, .644, .329)):
        x = -.48+i*.173
        block(p, x, .172+sin(x*4)*.138, p.u(.129, .207), .28, h*.842, '96c6d9',
              (5, 10, 5), key='crystal', lean=h*.12, angle=-.33, dip=p.u(-.08, .11),
              taper=.22, wear=.28)
    block(p, -.114, .383, .445, .243, .156, 'a5bcc9', (7, 4, 4), snow=.06, dip=.057)
    debris(p, ['8d8a81', 'a2a3a0'], [(-.46, .41, 1.1), (.56, .454, 2.73)], 6, .156, snow=True)


def quartz(p):
    # A dipping vein of milky quartz exposed where the surrounding schist has spalled.
    for x, z, w, h, colour in ((-.376, -.089, .305, .937, 'ebdec6'),
                               (.061, .041, .281, .612, 'dfd5bc'),
                               (.437, .173, .19, .467, 'e2daca')):
        block(p, x, z, w, .324, h, colour, (7, 10, 7), key='crystal',
              angle=-.324, lean=h*.51, dip=-.14, wear=.34, taper=.186)
    for x, z, h in ((-.627, -.183, .411), (-.461, .21, .316), (.35, -.267, .39), (.664, .114, .28)):
        block(p, x, z, .246, .207, h, '7a7977', (5, 5, 5), key='bedded',
              angle=-.38, lean=h*.46, dip=-.103)
    debris(p, ['938679', '959799', 'decaa9'], [(-.461, .349, .18), (.422, .428, 2.641)], 7, .166)
    block(p, -.068, .341, .281, .231, .309, '94918b', (7, 5, 5), angle=-.296, dip=-.123, lean=.119)


def window(p):
    # A swept opening cuts through the tilted strata. The narrow end is undercut.
    rings = 34
    phi = np.arange(rings)*tau/rings
    for j, t in enumerate(np.linspace(-1, 1, 62)):
        a = t*tau/4
        x, y = .692*sin(a)+.11*cos(a)**2, 1.089*(1-abs(t)**3.12)
        normal = unit(np.array([3.398*np.sign(t)*t*t, (.692-.22*sin(a))*tau/4*cos(a)]))
        radius = .188+.107*t*t+.052*sin(8*t+1)+.08*cos(4*t)**2
        ring = []
        for b in phi:
            r = (abs(sin(b))**3.8+abs(cos(b))**3.8)**(-1/3.8)
            r *= 1+.079*sin(26*t+cos(b))+.064*cos(3*b+t*7)+p.u(-.038, .038)
            u, v = normal*r*radius*cos(b)
            z = (.221+.193*t*t+.052*sin(t*4))*r*sin(b)+.113*t
            value = .93+.076*sin(16*(y+v)+z*3)+p.u(-.048, .048)
            ring.append(p.point((x+u, y+v, z), paint('bb9779')*value))
        if j:
            p.strip('bedded', ring+[ring[0]], prev+[prev[0]])
        prev = ring
    for sign in (1, -1):
        block(p, sign*.807, .284, .287, .339, .73-sign*.203, 'a67f65', (8, 10, 7),
              lean=-.158*sign, dip=.133, angle=-.282, key='bedded')
        block(p, sign*.812, -.331, .37, .242, .38, '95705b', (7, 5, 5), dip=.07, lean=.0499)
    block(p, -.824, -.251, .396, .375, .807, 'b18f6c', (8, 8, 6), lean=.113, dip=.085)
    debris(p, ['a58967', '968477'], [(-.837, .521, -.23), (.857, -.468, -.31)], 7, .181)


def shale(p):
    for i in range(8):
        block(p, -.04*i, .066*sin(i), .885-i*.055, .526-.024*i, .156, '889094' if i % 2 else '818388',
              (11, 3, 7), key='bedded', y=.085*i-.05, wear=.32, taper=-.026,
              angle=.14+p.u(-.1, .1), dip=-.095+.007*i)
    block(p, .366, .47, .44, .145, .132, '979992', (7, 3, 4), angle=-.5, dip=-.08, key='bedded')
    block(p, -.292, -.448, .529, .175, .392, '76767a', (8, 3, 4), angle=.068, dip=.159, key='bedded')
    debris(p, ['808588', '9b978f'], [(-.735, .417, .18), (.634, .439, .037)], 7, .17)


def snowfield(p):
    for i in range(6):
        for j in range(3):
            x, z = (i-2.5)*.352+p.u(-.129, .129), (j-1)*.423
            h = (.954-.145*abs(i-2)-.18*j)*p.u(.72, 1.25)
            block(p, x, z+p.u(-.147, .147), p.u(.198, .342), p.u(.191, .392), h, '93979d',
                  (7, 7, 7) if h > .53 else (4, 4, 4), angle=p.u(-.791, .217), dip=p.u(-.174, .042),
                  lean=.176*h, snow=p.u(.075, .164), wear=.31)
    block(p, -.1, .089, 1.14, .74, .379, 'cddae3', (10, 4, 9), snow=.06)
    block(p, .127, .511, .617, .339, .356, 'c8d3dd', (8, 4, 6), snow=.089, dip=.092, wear=.87)
    debris(p, ['a8acb2', '868589'], [(-.703, .68, 0), (.308, .626, .02), (1.097, -.316, 1.619)],
           7, .196, snow=True)


def twins(p):
    for side, n in ((-1, 6), (1, 4)):
        for i in range(n):
            x = side*.478-.027*i+.042*cos(i*3)
            w = .442-.039*i + (.095 if i == n-1 else 0)
            block(p, x, side*.176+.064*sin(i), w, w*1.14, .48, '969793' if side < 0 else 'bea995',
                  (8, 6, 8), y=i*.279-.031, angle=.117*i, dip=.074*side,
                  key='bedded' if i % 3 else 'rock', wear=.581, lean=-.05, lichen=.41)
    block(p, -.038, -.014, .501, .384, .41, '92948a', (8, 5, 6), angle=.27)
    block(p, -.481, .2, .261, .269, .73, '848880', (6, 10, 5), angle=-.4, dip=-.14, lean=.207)
    block(p, .491, -.214, .42, .227, .64, '958b7b', (7, 7, 5), angle=.463, dip=.154, lean=.097)
    debris(p, ['a29486', '8e8883'], [(-.707, .245, .95), (.523, .496, 2.716)], 7, .223)


def build(p):
    recipes = dict(basalt_stack=basalt, blue_fissure=fissure,
                   capstone=capstone, glacial_erratic=glacial, ironstone_spine=ironstone,
                   moraine=moraine, quartz_breach=quartz, riven_tor=riven,
                   sea_window=window, shale_steps=shale, snow_scree=snowfield, twin_tors=twins)
    recipes[p.name](p)
