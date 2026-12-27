"""Outcrops sculpted by jointing, glaciation, wind, runoff and cooling lava."""
from math import cos, sin, tau

import numpy as np

from cliff_parts import BLOCK, SHARD, SLAB, TALUS, close, scree, stitch, stone
from obstacle_parts import paint


BASALT = paint('757783')
GRANITE = paint('b5ada4')
SAND = paint('d09a69')
CHALK = paint('d9d3ba')
SCHIST = paint('8a7f8e')
SLATE = paint('777986')
OBSIDIAN = paint('635968')
PRISM = ((0, 1), (.23, 1.02), (.64, 1), (.91, .94), (.98, .83), (1, .61))
TOOTH = ((0, 1), (.19, .9), (.54, .79), (.78, .68), (.92, .4), (1, .19))


def basalt(p):
    u = p.u
    if p.name == 'basalt_fall':
        # The lower flight is still rooted. Broken shafts extend down the slide.
        for j in range(7):
            stone(p, .089*j-.27, -.27, .112, .133, u(.24, .45), BASALT*u(.88, 1.1),
                  n=9, profile=PRISM, lean=(.05, -.08))
        for x, z, y, w, a in [(-.12, .17, 0, .39, .46), (.25, .02, 0, .35, -.9),
                               (-.19, -.04, .13, .38, -.4), (.05, .09, .19, .44, .54),
                               (.1, -.1, .32, .35, -.15), (-.34, .33, 0, .19, -.51)]:
            stone(p, x, z, w, .102, .219, BASALT*u(.89, 1.12), angle=a, y=y,
                  shape=4, n=16, dip=-.27, scar=.1)
    else:
        # Polygonal joints cooling in groups. Each height field has its own fracture line.
        heights = {
            'basalt_pipes': [[.62, 1.08, .9], [.33, .77, .44, .71], [.16, .37, .25]],
            'basalt_steps': [[.51, .87, .92, .83, .67], [.45, .57, .72, .62, .5, .47],
                             [.30, .44, .52, .31, .23], [.2, .14, .26, .19]],
            'basalt_organ': [[.74, .92, 1, .84, .64, .81, .55, .46],
                             [.37, .65, .71, .61, .4, .72, .6, .35, .29],
                             [.24, .42, .51, .29, .44, .52, .32, .18],
                             [.18, .27, .32, .24, .18, .32, .13]],
        }[p.name]
        radius = .6/max(map(len, heights))
        for row, courses in enumerate(heights):
            for j, height in enumerate(courses):
                x = (2*j-len(courses)+1)*radius+u(-.02, .02)
                z = (row-.5*len(heights))*radius*1.72
                h = height*u(.93, 1.09)
                stone(p, x, z, radius*1.09, radius*1.14, h, BASALT*u(.81, 1.15), n=18 if p.name == 'basalt_organ' else 12,
                      profile=PRISM, shape=2.7, dip=u(-.085, .085), lean=(.09*h, -.047*h))
                if p.name == 'basalt_organ' and h > .4:
                    # Exfoliated splinters stand between the larger columns.
                    stone(p, x+.08, z+.081, .027, .034, h*u(.45, .87),
                          BASALT*1.18, n=8, profile=SHARD, lean=(.056, -.02))
    scree(p, BASALT, 8, size=.078)


def spires(p):
    kind = p.name
    u = p.u
    if kind == 'rift_circle':
        for j, height in enumerate([.61, .35, .21, .29, .47, .83, .9, .74, .52, .65]):
            a = tau*j/10
            x, z = .44*cos(a), .38*sin(a)
            for s in (1, .38, .28):
                scale = 1+.29*(1-s)
                stone(p, x*scale, z*scale, .175*s, .12*s, height*s, BASALT*u(.86, 1.19),
                      angle=a+1.6, n=16 if s == 1 else 9, lean=(x*.39*s, z*.36*s),
                      profile=BLOCK if j%3 else TOOTH, dip=u(-.3, .22), bands=.16)
        scree(p, BASALT, 14, span=(.6, .46))
        return
    karst = kind in ('karst_needles', 'limestone_flutes')
    tint = CHALK if karst else OBSIDIAN if kind == 'volcanic_teeth' else BASALT
    major = kind in ('limestone_flutes', 'basalt_fangs')
    cuts = [(0, -.05, 1), (-.23, -.177, .72), (.24, -.1, .78), (-.33, .079, .49),
            (.32, .146, .47), (-.134, .163, .53), (.124, .209, .31)]
    if major:
        cuts.extend([(-.42, -.14, .45), (.41, -.23, .6), (.53, .02, .38),
                     (-.51, .122, .26), (-.29, .29, .25), (.21, -.317, .42)])
    for j, (x, z, height) in enumerate(cuts):
        h = height*u(.82, 1.11)
        width = .088+.112*h
        incline = .08*sin(j*4) if karst else .51*x
        stone(p, x, z, width, width*.91, h, tint*u(.88, 1.08), lean=(incline, -.042),
              key='crystal' if karst else 'rock', n=32 if major and karst else 18,
              angle=u(-.6, .6), shape=2.6, flutes=7 if karst else 0,
              profile=TOOTH if karst or j%3 else BLOCK, dip=u(-.25, .25))
        if major or karst:
            for k in range(3 if kind == 'limestone_flutes' else 1):
                a = 1.3+k*2
                stone(p, x+width*cos(a), z+width*sin(a), .052, .06, h*u(.46, .78),
                      tint*u(.82, 1.04), profile=TOOTH, lean=(.4*incline, -.024), n=10)
    scree(p, tint, 11 if major else 6, span=(.58 if major else .4, .31), size=.093)


def granite(p):
    u = p.u
    if p.name == 'balanced_cairn':
        for x, y, w, h, tint in [(0, 0, .42, .27, 'aa9681'), (-.04, .226, .28, .23, 'aaa794'),
                                 (.042, .42, .35, .24, 'a7856e'), (.055, .628, .22, .26, '878789'),
                                 (-.021, .84, .196, .199, 'c1ab84'), (.019, 1., .138, .154, '717276')]:
            stone(p, x, 0, w, w*u(.64, 1), h, paint(tint), y=y, profile=SLAB,
                  n=14, shape=2.2, dip=u(-.07, .07), angle=u(0, tau))
        scree(p, GRANITE, 3, size=.058, span=(.41, .26))
        return
    forms = {
        'granite_erratic': [(-.08, 0, .42, .34, .7, 0), (.251, -.057, .21, .29, .5, 0)],
        'lichen_erratic': [(-.084, -.036, .416, .32, .65, 0), (.267, -.127, .22, .25, .42, 0),
                           (-.29, .216, .226, .135, .23, 0), (.326, .18, .23, .16, .21, 0)],
        'perched_granite': [(0, -.02, .347, .29, .587, 0), (.131, .03, .485, .379, .552, .477),
                            (-.229, .18, .232, .23, .276, 0), (.32, -.16, .136, .191, .345, 0)],
        'snow_tor': [(-.092, -.057, .316, .268, .85, 0), (.224, .123, .231, .25, .59, 0),
                     (-.301, .199, .232, .173, .362, 0), (.033, .314, .145, .109, .192, 0)],
        'split_quartzite': [(-.214, -.057, .212, .363, .78, 0), (.231, .031, .238, .314, .644, 0)],
    }[p.name]
    sharp = p.name == 'split_quartzite'
    shade = paint('dcd4c4') if sharp else SLATE if p.name == 'snow_tor' else GRANITE
    large = p.limit >= 9000
    for j, (x, z, w, d, h, y) in enumerate(forms):
        stone(p, x, z, w, d, h, shade*u(.88, 1.07), y=y, n=36 if large else 22,
              key='crystal' if sharp else 'rock', dip=(-.15 if not j else .149),
              angle=-.2 if sharp else u(-.7, .7), lean=(.22*x, -.01),
              shape=4.8 if sharp else 2.8, scar=.234, lichen=.81 if 'lichen' in p.name else .16,
              frost=p.name == 'snow_tor')
        # Thin scales detach along a joint on the exposed side.
        for _ in range(8 if large else 3):
            a = u(0, tau)
            stone(p, x+w*cos(a)*.89, z+d*sin(a)*.86, w*u(.26, .6), d*.2, h*u(.31, .82),
                  shade*u(.86, 1.13), angle=a+1.571, lean=(-.2*w*cos(a), -.24*d*sin(a)),
                  y=y, profile=SHARD, n=12, frost=p.name == 'snow_tor', lichen=.5 if large else .13)
    scree(p, shade, 15 if large else 7, size=.081, span=(.46, .336))


def layered(p):
    u = p.u
    slate = p.name in ('slate_break', 'rose_shelves')
    wall = p.name == 'lichen_wall'
    sand = p.name == 'sandstone_steps'
    shade = SLATE if slate else SAND if sand else GRANITE*.93
    large = p.limit >= 9000
    fold = 0 if slate or sand or wall else .109 if large else .092
    if fold:
        forms = [(-.1, -.02, .44, .34, .87 if large else .48, 10 if large else 7)]
        if large:
            forms += [(.365, -.046, .213, .24, .647, 8), (-.36, .196, .276, .174, .37, 5)]
    elif wall:
        forms = [(-.323, .021, .24, .195, .41, 3), (.033, -.047, .26, .21, .53, 4),
                 (.379, -.136, .214, .18, .32, 3)]
    elif sand:
        forms = [(0, 0, .48, .292, .62, 5), (-.292, .237, .216, .131, .24, 2)]
    else:
        forms = [(-.195, -.13, .36, .229, .714, 7), (.285, -.076, .31, .213, .46, 5),
                 (-.37, .096, .224, .198, .331, 4), (.064, .165, .299, .159, .259, 3)]
    for x, z, width, depth, h, count in forms:
        for j in range(count):
            r = 1+.074*cos(4.5*j)-(.43 if sand else .241)*(j/count)**2
            tint = u(.89, 1.15) if not fold else (.69 if j%2 else 1.15)
            stone(p, x+.025*sin(j)+(.038*j if sand else 0), z-.008*j, width*r, depth*r, 1.37*h/count, shade*tint,
                  key='bedded', n=30 if large else 18, profile=SLAB if large or sand else SHARD,
                  y=j*h/count+abs(fold), angle=(-.319 if wall else .116)+u(-.071, .071),
                  fold=fold, shape=4.2, lichen=.94 if wall else .15, dip=.128)
    if fold:
        stone(p, -.061, 0, .446, .367, .228, shade*.81, n=23, key='bedded')
    if slate:
        for x, z, w, d, h, _ in forms:
            for j in range(4):
                a = u(-.18, 3.3)
                stone(p, x+w*cos(a)*1.03, z+d*sin(a), w*u(.12, .43), d*.24, h*u(.063, .18),
                      shade*u(.81, 1.07), angle=u(-.48, .48), profile=SHARD, n=10,
                      key='bedded', y=.016*j)
    scree(p, shade, 8, size=.073, span=(.47, .328))


def fins(p):
    u = p.u
    sand = p.name == 'wind_fins'
    shade = SCHIST if p.name == 'violet_schist' else SAND if sand else SLATE
    large = p.limit >= 9000
    groups = 3 if large else 2 if sand else 1
    for g in range(groups):
        offset = .244*(g-(groups-1)*.5)
        for j in range(7):
            x = ((j-3)+u(-.226, .226))*.138+offset*.39
            h = (.38+.6*abs(cos(j*.6+g*.74)))*u(.68, 1.04)
            width = u(.047, .086)
            stone(p, x, offset+.075*sin(j), width, u(.16, .238), h, shade*u(.82, 1.17),
                  key='bedded', profile=BLOCK, shape=4.2, n=20 if large else 16,
                  angle=.19 if sand else -.21, dip=u(-.28, .13),
                  lean=((-.413 if sand else .41)*h, -.06*h), bands=.16)
            if large:
                # A detached sheet on each exposed edge.
                stone(p, x-.06, offset+.165, .033, .119, h*.71, shade*u(.81, 1.21),
                      profile=SHARD, n=12, key='bedded', angle=-.31, lean=(.26*h, -.07*h))
    scree(p, shade, 10, size=.086, span=(.45, .34))


def hoodoos(p):
    twin = p.name == 'ochre_hoodoos'
    width = .245 if twin else .339
    profile = ((0, 1.09), (.13, 1), (.24, .77), (.32, .81), (.49, .63),
               (.54, .67), (.73, .55), (.9, .71), (.946, .86), (1, .84))
    for x, z, h in ([(-.132, -.117, .94), (.301, .127, .507), (-.326, .18, .21)]
                    if twin else [(0, 0, .784)]):
        pedestal = p.name == 'wind_pedestal'
        orange = paint('b98463') if twin else paint('c8ab88') if pedestal else SAND
        w = width*h**.52*(.84 if pedestal else 1)
        stone(p, x, z, w, w*.86, h, orange, profile=profile, key='bedded',
              n=20, bands=.17, dip=.04, lean=(.029, -.026))
        head = SAND if p.name == 'caprock' else paint('b06948') if twin else paint('b3845c')
        r = w*(1.12 if twin else 1.91 if pedestal else 1.48)
        stone(p, x+.076*h, z-.026, r, w, (.373 if pedestal else .46)*h, head, n=22,
              y=h*.86, shape=3.48, dip=-.233 if pedestal else -.12,
              angle=-.47 if pedestal else .157, key='bedded')
        if pedestal:
            stone(p, x+.079, z-.026, r*.75, w*1.1, h*.251, head*.924, n=19,
                  y=h*1.12, shape=3.4, dip=-.24, angle=-.41, key='bedded')
        if not twin:
            for a in range(5 if pedestal else 7):
                stone(p, x+.28*cos(a*1.39), z+.23*sin(a*1.39), .132, .153, p.u(.14, .34),
                      orange*p.u(.81, 1.19), n=12, key='bedded', profile=SHARD)
    scree(p, SAND, 6, size=.081, span=(.377, .298))


def arches(p):
    """Erosion exposes a resistant band. Undercut the inside of the span more at one foot."""
    wave = p.name == 'wave_arch'
    windy = p.name == 'wind_arch'
    colour = SAND if windy else CHALK if wave else paint('968f79')
    key = 'bedded' if windy else 'rock'
    m, n = (38, 24) if wave else (28, 17)
    phi = np.arange(n)*tau/n
    ca, sa = np.cos(phi), np.sin(phi)
    h = .46 if wave else .715
    span = .45
    for j in range(m+1):
        a = (j/m-.5)*np.pi
        # The roof has a broader bearing at the sheltered left abutment.
        x = span*sin(a)-.064*cos(a)**2
        y = h*cos(a)*(1+.24*sin(a)**2)
        dx = cos(a)*(span+.128*sin(a))
        dy = -h*sin(a)*(.52+.72*sin(a)**2)
        if not j or j == m:
            dx, dy = 0, -sin(a)
        norm = np.hypot(dx, dy)
        rough = 1+.092*np.sin(3*phi+9*a)+.091*np.sin(5*phi+4*a)+.065*np.cos(23*a+2*phi)
        rough += [p.u(-.042, .042) for _ in phi]
        width = (.116 if wave else .141)+.081*abs(sin(a))**5-.048*sin(a*5)
        thick = rough*width*ca
        xx = x+dy*thick/norm
        yy = y-dx*thick/norm
        zz = .048*sin(3*a)+sa*rough*(.18+.103*abs(sin(a))**3)
        coords = np.column_stack((xx, yy, zz))
        ring = []
        for pt in coords:
            value = .86+.16*pt[1]/h+.116*cos(pt[1]*57+pt[0]*2)
            if not windy and pt[1] < .11:
                value *= .69
            ring.append(p.point(pt, colour*value*p.u(.91, 1.11)))
        if j:
            stitch(p, key, prev, ring)
        prev = ring
    for x, z, w, depth, y in [(-.476, .053, .221, .253, .31), (.488, -.041, .17, .18, .34),
                              (-.443, -.23, .142, .136, .51), (.506, .219, .163, .129, .23)]:
        stone(p, x, z, w, depth, y, colour*.908, key=key, lean=(-.09*x, -.016), n=12)
    if wave:
        for i in range(13):
            side = (-1)**i
            x, z = side*p.u(.422, .661), p.u(-.226, .257)
            w = p.u(.091, .166)
            stone(p, x, z, w, w*.76, p.u(.062, .238), colour*p.u(.61, .94),
                  profile=SLAB, n=13, key='bedded', angle=-.271, lichen=.37)
    scree(p, colour, 10, span=(.513, .271), size=.084, gap=.31)


def wave_and_flow(p):
    """Sweep folded lava ropes over the flow front or an inclined sandstone bed."""
    lava = p.name == 'roped_lava'
    shade = paint('74635b') if lava else SAND
    n, m = (7, 13) if lava else (10, 21)
    for j in range(8):
        offset = (j-3.5)*.084
        colour = shade*p.u(.82, 1.14)
        shift = p.u(-.033, .02)
        for k in range(m+1):
            t = k/m
            x = (t-.5)*(1.02-.11*cos(j*.68))+shift
            bulge = sin(t*np.pi)**.64
            y = .142*bulge if lava else (.1+.068*j)*bulge
            z = .17*cos(x*6)+.084*sin(3*x+.7)
            if lava:
                z += offset+.027*sin(x*12+j*.28)
                y += .035*cos(j*.8+x*12)
            else:
                z += .126*cos(.56*j)-.048*j
                y += .129*sin(x*5+.21*j)*bulge
            y = max(.024, y)
            ring = []
            for a in range(n):
                b = tau*a/n
                r = (.024+.067*bulge)*p.u(.83, 1.16)
                # The profile faces down-flow along X.
                pt = (x, max(0, y+r*cos(b)), z-r*sin(b))
                ring.append(p.point(pt, colour*(.86+.25*cos(b))))
            if k:
                stitch(p, 'bedded', prev, ring)
            else:
                close(p, 'bedded', ring, (x, y, z), colour*.82, bottom=True)
            prev = ring
        close(p, 'bedded', ring, (x, y, z), colour*.82)
    stone(p, -.032, -.048 if lava else -.22, .494, .398, .166, shade*.8, key='bedded', n=16)
    scree(p, shade, 4, size=.088)


def tufa(p):
    for x, z, h, width in [(0, -.174, 1, .242), (-.257, -.03, .689, .148),
                            (.211, .104, .723, .17), (.003, .216, .525, .16),
                            (-.28, .221, .314, .108), (.319, -.239, .438, .097)]:
        stone(p, x, z, width, width*.91, h, CHALK*p.u(.89, 1.11), n=20,
              profile=((0, 1.31), (.214, 1.16), (.47, .873), (.64, .93), (.91, .682), (1, .77)),
              shape=2.14, key='crystal', vent=True, flutes=4, bands=.14, dip=p.u(-.11, .13))
    scree(p, CHALK, 5, size=.067)


def debris(p):
    u = p.u
    chalk = p.name == 'chalk_scree'
    cobbles = p.name == 'sea_cobbles'
    shade = CHALK if chalk else GRANITE*.93 if cobbles else paint('49475a')
    rounded = ((0, .71), (.32, 1), (.68, .93), (.952, .62), (1, .32))
    for j in range(22 if chalk else 15 if cobbles else 19):
        # The apron falls away toward the outer gravel.
        a = j*2.39996
        r = (j/25)**.58
        w = (.183-.069*r)*u(.74, 1.26)
        stone(p, .51*r*cos(a), .412*r*sin(a), w, w*u(.49, .96), w*(1.9-r)*u(.75, 1.28),
              shade*u(.57 if cobbles else .66, 1.3), key='rock' if chalk else 'crystal', shape=2 if cobbles else 3.8,
              profile=rounded if cobbles else SHARD if chalk else TALUS, n=9 if cobbles else 8,
              angle=u(0, tau), dip=u(-.23, .23))
    scree(p, shade, 1 if cobbles else 4, size=.073)


def varnish(p):
    for x, z, h, w in [(-.31, .06, .346, .221), (.045, .231, .23, .209),
                        (.32, .06, .28, .184), (.155, -.142, .382, .236),
                        (-.201, -.237, .426, .239), (-.083, -.018, .306, .16)]:
        stone(p, x, z, w, w*.85, h, paint('aa7360')*p.u(.86, 1.11), profile=SLAB,
              n=16, key='rock', dip=-.092, shape=3.41)
    scree(p, paint('9f6b50'), 6, size=.079)


def chute(p):
    u = p.u
    shade = paint('b89b81')
    for s in (-1, 1):
        for j in range(5):
            x = (.19+.059*j)*s
            z = -.312+.147*j
            h = (.98-.162*j)*u(.7, 1.08)
            stone(p, x, z, .163, .174, h, shade*u(.84, 1.09),
                  n=22, lean=(-.064*s, -.137), shape=3.6, dip=u(-.23, .23))
    for j in range(52):
        z = u(-.244, .42)
        w = u(.062, .159)
        stone(p, u(-1, 1)*(.303+.47*z), z, w, w*u(.54, 1.14), w*(1.83-z)*u(.51, 1.32),
              shade*u(.73, 1.13), profile=SHARD, n=13, angle=u(0, tau), shape=4)
    scree(p, shade, 21, size=.081, span=(.53, .42))


def build(p):
    key = p.name
    if key in ('basalt_fall', 'basalt_organ', 'basalt_pipes', 'basalt_steps'):
        basalt(p)
    elif key in ('karst_needles', 'limestone_flutes', 'basalt_fangs', 'rift_circle', 'volcanic_teeth'):
        spires(p)
    elif key in ('balanced_cairn', 'granite_erratic', 'lichen_erratic', 'perched_granite',
                 'snow_tor', 'split_quartzite'):
        granite(p)
    elif key in ('slate_break', 'rose_shelves', 'lichen_wall', 'sandstone_steps', 'folded_gneiss', 'gneiss_fold'):
        layered(p)
    elif key in ('wind_fins', 'violet_schist', 'tilted_slate'):
        fins(p)
    elif key in ('caprock', 'ochre_hoodoos', 'wind_pedestal'):
        hoodoos(p)
    elif key in ('tidal_arch', 'wave_arch', 'wind_arch'):
        arches(p)
    elif key in ('roped_lava', 'sandstone_wave'):
        wave_and_flow(p)
    elif key == 'tufa_vents':
        tufa(p)
    elif key in ('chalk_scree', 'sea_cobbles', 'obsidian_scree'):
        debris(p)
    elif key == 'varnish_reef':
        varnish(p)
    elif key == 'rockfall_chute':
        chute(p)
    else:
        raise ValueError(key)
    # A flora accent belongs only on the hand-picked ledges of these outcrops.
    if key == 'rose_shelves':
        alpine_plants(p, 'c07186', [(-.26, -.05), (.29, -.03), (.137, .2), (-.36, .173)], .104)
    elif key == 'violet_schist':
        alpine_plants(p, 'a797d2', [(-.337, .33), (-.151, .37), (.301, .409), (.45, .34)], .094)
    elif key == 'lichen_erratic':
        alpine_plants(p, 'cc9398', [(-.302, .182), (.35, .199), (.116, -.03)], .085)
    elif key == 'perched_granite':
        alpine_plants(p, 'eadfcc', [(.343, .221), (.287, .274), (-.29, .317)], .095)
    elif key == 'lichen_wall':
        alpine_plants(p, 'aaa873', [(-.293, .21), (.23, .153)], .089)
    elif key == 'slate_break':
        alpine_plants(p, 'be9d77', [(-.322, .22), (.217, .227)], .074)


def alpine_plants(p, flowers, sites, width):
    """Plants root on broken ledges, including those below a tilted block."""
    from obstacle_parts import radial, UP

    pts = np.asarray(p.points)[:, :3]
    tri = np.vstack(list(p.faces.values()))
    a, b, c = pts[tri].transpose(1, 0, 2)
    dx, dy, dz = (b-a).T
    ex, ey, ez = (c-a).T
    area = dx*ez-ex*dz
    area[abs(area) < 1e-10] = np.inf

    def surface(x, z):
        x0, _, z0 = a.T
        v = ((x-x0)*ez-(z-z0)*ex)/area
        w = ((z-z0)*dx-(x-x0)*dz)/area
        inside = np.isfinite(area) & (v >= 0) & (w >= 0) & (v+w <= 1)
        return (a[:, 1]+v*dy+w*ey)[inside].max(initial=0.)

    u = p.u
    green, petal = paint('8c984d'), paint(flowers)
    for x, z in sites:
        for i in range(7):
            radius = width*u(.38, .82)
            offset = radial(i*2.4)*width*u(0, .98)
            xx, zz = x+offset[0], z+offset[2]
            foot = np.array([xx, surface(xx, zz)-.012, zz])
            for j in range(9):
                direction = j*2.4+i
                across = radial(direction+1.57)
                out = radial(direction)
                pos = foot+out*radius*.52+UP*u(.41, .98)*radius
                tip = pos+out*radius*.48
                leaf = green*u(.7, 1.21)
                indices = [p.point(pt, colour) for pt, colour in (
                    (foot, leaf*.41), (pos+across*radius*.32, leaf),
                    (tip, leaf*1.12), (pos-across*radius*.32, leaf*.78))]
                root, left, end, right = indices
                for ii, jj in ((left, end), (end, right)):
                    p.tri('crystal', root, ii, jj)
                ridge = p.point(pos-UP*radius*.3, leaf*.57)
                p.tri('crystal', root, ridge, left)
                p.tri('crystal', root, right, ridge)
                p.tri('crystal', left, ridge, end)
                p.tri('crystal', right, end, ridge)
            if i%2 == 0:
                peak = foot+UP*radius*1.01
                middle = p.point(peak, paint('d6ae5d'))
                tint = petal*u(.81, 1.24)
                for j in range(5):
                    ang = j*tau/5
                    edge = peak+radial(ang)*radius*.426+UP*.012
                    side = radial(ang+1.57)*radius*.27
                    l = p.point(edge+side, tint)
                    r = p.point(edge-side, tint*.9)
                    tip = p.point(edge+radial(ang)*radius*.171, tint*1.19)
                    p.tri('crystal', middle, l, tip)
                    p.tri('crystal', middle, tip, r)
