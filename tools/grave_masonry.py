"""Weathered Gothic headstones, grave markers and funerary masonry at adventure scale."""
from math import cos, sin, tau

import numpy as np

from cliff_parts import stone
from grave_stonework import (BLACK, BRONZE, DARK, IRON, LIME, MOSS, RUST, UP, X, Z,
                             ashlar, briar, footing, hoop, settle, turned)
from habitats import unit
from obstacle_parts import paint, radial


SLATE = paint('756f74')


def plinth(p, w, d, y=.04, steps=3):
    for i in range(steps):
        ashlar(p, p.u(-.014, .014), y+.049, p.u(-.009, .009), w-.084*i, .104, d-.074*i,
               DARK*(1.12+.19*i), angle=p.u(-.023, .023))
        y += .095
    return y


def cross(p, y, w, h, z=0):
    ashlar(p, 0, y+.5*h, z, .24*w, h, .19*w)
    ashlar(p, 0, y+.713*h, z, w, .211*w, .214*w)
    for s in (-1, 1):
        ashlar(p, s*w*.475, y+.713*h, z, .124*w, .321*w, .276*w)
    ashlar(p, 0, y+h, z, .348*w, .102*w, .249*w)
    hoop(p, np.array([0, y+.712*h, z]), w*.324, .051*w, LIME*.88, key='rock', m=7, n=23)
    hoop(p, np.array([0, y+.712*h, z+w*.113]), w*.093, .018*w, BRONZE)


def monument(p):
    if p.name == 'briar_nimbus':
        y = plinth(p, .84, .561)
        cross(p, y, .93, 1.073)
        briar(p, 0, 0, .154, .183, 1.12, turns=1.94)
        for side in (-1, 1):
            ashlar(p, .193*side, 1.082, .112, .123, .043, .02, DARK)
        for j in range(4):
            ashlar(p, 0., .492+.114*j, .088, .063, .063, .022, DARK, angle=.785)
        hoop(p, UP*1.082+Z*.129, .052, .011, BRONZE, m=5)
        for side in (-1, 1):
            briar(p, side*.315, 0, .86, .126, .31, steps=10)
        settle(p, 0, lean=-.07, yaw=.094)
        footing(p, .492, .373)
    else:
        p.rock(np.zeros(3), (.575, .312, .483), DARK*1.1, 'soil', n=24)
        for i in range(12):
            a = tau*i/12
            stone(p, .513*cos(a), .443*sin(a), .146, .129, p.u(.097, .216),
                  DARK*p.u(.86, 1.4), n=9, angle=a, lichen=.74)
        start = len(p.points)
        y = plinth(p, .52, .445, .224, 2)
        cross(p, y, .552, .741)
        briar(p, 0, 0, .224, .123, .65)
        settle(p, start, x=-.067, lean=-.16)
        footing(p, .592, .501)


def tablet(p, x, z, w, h, lean, eclipse=False):
    first = len(p.points)
    ashlar(p, 0, .07, 0, w*1.21, .134, .243)
    ashlar(p, 0, h*.49, 0, w, h*.864, .151, LIME*.94)
    ashlar(p, 0, h*.843, 0, w*1.13, .053, .192)
    for s in (-1, 1):
        ashlar(p, s*w*.24, h*.934, 0, .638*w, .062, .188, angle=-.41*s)
        ashlar(p, s*w*.426, h*.475, .079, w*.105, h*.658, .043)
    ashlar(p, 0, h*.48, .074, w*.68, h*.594, .016, DARK)
    if eclipse:
        hoop(p, np.array([0., h*.582, .104]), .279*w, .019, IRON, n=22)
        for i in range(9):
            a = tau*i/9
            p.tube([(0., h*.582, .092), (.28*w*cos(a), h*.582+.28*w*sin(a), .132)],
                   [.007, .01], BRONZE, 4, key='crystal')
    else:
        for i in range(2 if p.name == 'leaning_graves' else 4):
            ashlar(p, p.u(-.013, .013), h*(.367+.067*i), .085, w*p.u(.26, .53), .013, .009, LIME*.91)
        hoop(p, np.array([0., h*.673, .092]), w*.142, .01, BRONZE, n=10, m=4)
    settle(p, first, x=x, z=z, lean=lean, yaw=p.u(-.24, .24))


def tablets(p):
    if p.name == 'eclipse_grave':
        y = plinth(p, .72, .554)
        start = len(p.points)
        tablet(p, 0, 0, .392, .771, .048, True)
        settle(p, start, y=y-.021)
        briar(p, 0, 0, .199, .226, .56)
        footing(p, .436, .308)
    elif p.name == 'briar_tablets':
        for x, h, lean in [(-.397, .737, .154), (.01, .933, .067), (.39, .595, -.18)]:
            tablet(p, x, 0, .283, h, lean)
            briar(p, x-lean*.351, 0., .062, .174, h*.759)
        footing(p, .596, .212)
    else:
        tablet(p, -.436, -.087, .246, .561, .191)
        tablet(p, .07, .235, .201, .414, -.189)
        tablet(p, .323, -.091, .263, .639, -.121)
        first = len(p.points)
        cross(p, .057, .32, .655)
        settle(p, first, x=-.152, z=-.21, lean=-.105)
        for i in range(12):
            x = -.59+i*.106
            h = p.u(.386, .526)
            p.tube([(x, 0, -.323), (x, h, -.324), (x, h+.036, -.318), (x, h+.103, -.32)],
                   [.012, .012, .031, .002], IRON, 5, key='crystal')
        for h in (.101, .355):
            p.tube([(-.614, h, -.324), (.622, h, -.322)], [.017, .015], IRON, 5, key='crystal')
        footing(p, .623, .387)


def chains(p):
    if p.name == 'bound_menhir':
        stone(p, 0., 0., .29, .226, 1.198, paint('706778'), n=28, lean=(-.082, -.026),
              profile=((0, 1), (.2, .98), (.51, .897), (.74, .901), (.91, .682), (1, .308)))
        for j in range(2):
            for i in range(22):
                a = tau*i/22
                d = radial(a)
                centre = np.array([-.05, .654+(-1)**j*.199*cos(a+.844), -.016])+d*[.293, 0, .229]
                tangent = unit(radial(a+tau/4)*[.293, 0, .229]-UP*(-1)**j*.199*sin(a+.844))
                upright = unit(np.cross(tangent, d))
                hoop(p, centre, .06, .012, IRON if i%4 else RUST, n=9, m=4,
                     u=tangent, v=unit(np.cross(upright, tangent)) if i%2 else upright)
        p.rubble(9, span=.273, r=.156, y=0)
    else:
        y = plinth(p, .639, .633)
        ashlar(p, 0., y+.429, 0., .364, .874, .364, DARK*1.26)
        ashlar(p, 0., y+.88, 0., .481, .082, .481)
        turned(p, UP*(y+.917), [(0, .243), (.107, .193), (.557, .012)], LIME, n=4)
        for i in range(4):
            direction = radial(i*tau/4+.785)
            p.tube([direction*.241+UP*y, direction*.241+UP*1.195], [.041, .032], LIME, 8, key='rock')
            toe = direction*.732
            turned(p, toe, [(0, .088), (.292, .062), (.311, .083), (.428, .004)], LIME*.78, n=7)
            for k in range(11):
                t = k/10
                pos = direction*(.242+.49*t)+UP*(.852-.544*t-.091*sin(t*3.14))
                hoop(p, pos, .049, .01, IRON, n=8, m=4,
                     u=(direction-UP)*.707, v=radial(i*tau/4+2.356) if k%2 else (direction+UP)*.707)
        hoop(p, Z*.204+UP*.822, .103, .017, BRONZE, n=16)
    footing(p, .462, .439)


def jamb(p, x, y, h, w):
    for j in range(3):
        ashlar(p, x, y+(j+.5)*h/3, 0, w, h/3-.004, .224, LIME*p.u(.81, 1.08))
    for dy in (0, h):
        ashlar(p, x, y+dy, 0, w*1.381, .069, .312)
    p.tube([(x, y, .111), (x, y+h, .111)], [.039, .035], LIME*1.03, 7, key='rock')


def pointed(p, x, y, radius, height, thickness):
    for side in (-1, 1):
        for j in range(4):
            def curve(t):
                return np.array([x+side*radius*(1-t**1.67), y+height*t, 0])
            a, b = curve(j/4), curve((j+1)/4)
            mid = (a+b)/2
            dip = np.arctan2(b[1]-a[1], b[0]-a[0])
            ashlar(p, mid[0], mid[1], 0, np.linalg.norm(a-b)*1.087, thickness,
                   .218, LIME*p.u(.76, 1.09), angle=dip)


def ruins(p):
    if p.name == 'lancet_pair':
        ashlar(p, 0, .082, 0, 1.301, .144, .394)
        for x in (-.553, 0, .553):
            jamb(p, x, .163, .768, .112)
        for x in (-.276, .276):
            pointed(p, x, .927, .272, .428, .109)
            hoop(p, np.array([x, 1.049, 0]), .116, .027, LIME, n=16, key='rock')
            for side in (-1, 1):
                p.tube([(x+side*.208, .784, 0), (x+side*.115, 1.044, 0)],
                       [.028, .021], LIME, 6, key='rock')
        briar(p, -.549, 0, .112, .104, .906)
    elif p.name == 'rose_tracery':
        for s in (-1, 1):
            jamb(p, s*.496, .076, .692, .167)
            ashlar(p, s*.282, 1.034, 0, .821, .137, .392, angle=-.766*s)
            ashlar(p, s*.282, 1.091, 0, .802, .086, .436, DARK, angle=-.766*s)
        ashlar(p, 0, .16, 0, 1.113, .147, .298)
        for r, z in ((.41, -.012), (.364, .033)):
            hoop(p, UP*.664+Z*z, r, .041, LIME, key='rock', m=6, n=22)
        for i in range(7):
            a = tau*i/7
            pos = np.array([.242*cos(a), .664+.242*sin(a), .029])
            hoop(p, pos, .109, .022, LIME, key='rock', m=5, n=12)
        hoop(p, UP*.664+Z*.049, .133, .024, LIME, key='rock', m=6)
        for x in (-.367, -.17, 0, .18, .367):
            ashlar(p, x, .228, .089, .113, .218, .156, DARK)
        briar(p, .492, 0, .065, .116, .689)
    else:
        y = plinth(p, 1.38, .648)
        for s in (-1, 1):
            jamb(p, s*.416, y, .828, .223)
            ashlar(p, s*.263, 1.324, 0, .753, .155, .436, DARK*1.24, angle=-.731*s)
            for i in range(4):
                ashlar(p, s*(i+.58)*.147, 1.674-(i+.58)*.132, 0, .228, .116, .562,
                       SLATE*p.u(.87, 1.133), angle=-.731*s)
        ashlar(p, 0., 1.171, 0, .849, .111, .194, DARK)
        turned(p, UP*.447, [(0, .243), (.032, .265), (.06, .264), (.147, .201), (.296, .164),
                           (.443, .153), (.476, .164), (.486, .154), (.536, .116), (.551, .038)],
               BRONZE, key='crystal', n=24)
        hoop(p, UP*1.058, .078, .019, IRON)
        turned(p, UP*.379, [(0, .028), (.037, .054), (.139, .029)], IRON, key='crystal', n=10)
        briar(p, -.412, 0, .121, .183, .703)
    settle(p, 0, lean=.041)
    footing(p, .641, .304)


def crypt(p):
    # A retaining wall penetrates the barrow. The grille sinks into a dark, shallow reveal.
    p.rock(np.array([0, 0, -.281]), (.869, .982, .692), MOSS*.91, 'soil', n=34, broken=.273)
    for i in range(14):
        a = i*tau/15
        if abs(.814*cos(a)) < .585 and sin(a) > 0:
            continue
        stone(p, .814*cos(a), -.209+.659*sin(a), p.u(.164, .34), p.u(.193, .342),
              p.u(.345, .836), DARK*p.u(.866, 1.439), n=15, lichen=.76)
    ashlar(p, 0, .511, .412, .944, .884, .144, DARK)
    ashlar(p, 0, .517, .492, .712, .657, .101, BLACK*.6)
    for j in range(9):
        x = -.276+.069*j
        p.tube([(x, .206, .56), (x, .841, .566)], [.013, .013], IRON, 6, key='crystal')
    for s in (-1, 1):
        for j in range(5):
            ashlar(p, s*.518, .261+.146*j, .578, .259, .145, .419, LIME*.88)
        ashlar(p, s*.36, 1.112, .54, .876, .148, .591, DARK*1.44, angle=-.451*s)
        ashlar(p, s*.36, 1.192, .54, .922, .061, .632, SLATE, angle=-.451*s)
    first = len(p.points)
    for x in (-.348, .348):
        jamb(p, x, .218, .572, .119)
    pointed(p, 0, .79, .342, .39, .142)
    settle(p, first, z=.738)
    for j in range(4):
        ashlar(p, 0, .042+j*.068, .962-.115*j, .851-.034*j, .114, .264, LIME*.92)
    briar(p, -.522, .562, .134, .232, .782)
    footing(p, .98, .809)


def ossuary(p):
    y = plinth(p, 1.583, .624)
    for j in range(2):
        yy = y+j*.406
        ashlar(p, 0, yy+.195, -.085, 1.431, .366, .18, BLACK)
        for k in range(5):
            ashlar(p, (k-2)*.34, yy+.174, .084, .067, .363, .301)
        for k in range(4):
            x = (k-1.5)*.34
            ashlar(p, x, yy+.374, .053, .339, .077, .461)
            if (j, k) in ((0, 0), (0, 3), (1, 2)):
                ashlar(p, x, yy+.177, .088, .263, .311, .179, DARK*1.14)
                ashlar(p, x, yy+.176, .186, .024, .188, .019, BRONZE)
                ashlar(p, x, yy+.211, .186, .132, .023, .017, BRONZE)
                continue
            # Recessed orbits in a broken skull and a smaller separate jaw.
            bone = paint('c6baa2')*p.u(.86, 1.08)
            first = len(p.points)
            centre = np.array([0., .077, 0.])
            p.rock(centre, (.101, .186, .088), bone, n=11)
            p.rock(centre+[0, .028, .077], (.014, .039, .017), BLACK*.39, n=5)
            ashlar(p, 0, .066, .037, .103, .052, .093, bone*.92)
            for s in (-1, 1):
                p.rock(centre+[s*.041, .057, .072], (.023, .044, .017), BLACK*.86, n=6)
            settle(p, first, x=x+p.u(-.013, .013), y=yy-.009, z=.102, lean=p.u(-.23, .23), yaw=p.u(-.48, .48))
        for s in (-1, 1):
            ashlar(p, .727*s, yy+.174, .021, .123, .438, .425, DARK)
    for s in (-1, 1):
        turned(p, np.array([s*.72, 1.081, .036]), [(0, .102), (.066, .097), (.248, .004)], SLATE, n=5)
    footing(p, .769, .337)


def tomb(p):
    y = plinth(p, 1.338, .707, steps=2)
    ashlar(p, 0, y+.165, 0, 1.142, .343, .561, DARK*1.14)
    for x in (-.48, -.023, .485):
        ashlar(p, x, y+.172, .284, .093, .288, .109, LIME)
    for s in (-1, 1):
        ashlar(p, s*.24, y+.169, .291, .321, .196, .037, LIME*.88)
        ashlar(p, s*.24, y+.167, .309, .251, .127, .011, SLATE)
        first = len(p.points)
        ashlar(p, 0, 0, 0, .619, .147, .673)
        ashlar(p, 0, .081, 0, .527, .051, .511, DARK)
        ashlar(p, 0, .119, 0, .095, .041, .486, LIME)
        ashlar(p, 0, .122, .089, .45, .043, .092, LIME)
        settle(p, first, x=.342*s, y=y+.438, z=-.047*s, lean=-.114*s, yaw=.136*s)
    briar(p, -.449, .188, .061, .167, .492)
    footing(p, .684, .339)


def font(p):
    for y, r in ((0., .662), (.529, .429)):
        pos = UP*y
        turned(p, pos, [(0, r*.721), (.044, r*.853), (.139, r*.946), (.168, r),
                        (.196, r), (.218, r*.94), (.198, r*.861), (.087, r*.707)],
               DARK*1.51, n=26, flutes=7)
        water = [p.point(pos+UP*.164+radial(i*tau/32)*r*.889, paint('60908b')*p.u(.81, 1.04))
                 for i in range(32)]
        centre = p.point(pos+UP*.164, paint('384d51'))
        for i in range(32):
            p.tri('stillwater', water[i-1], centre, water[i])
        for i in range(10):
            a = tau*i/10
            pt = pos+radial(a)*r*.914
            turned(p, pt+UP*.069, [(0, .047), (.087, .069), (.113, .043)], SLATE, n=8)
            hoop(p, pt+radial(a)*.046+UP*.089, .05, .01, BRONZE, m=4, n=9, u=radial(a+1.57))
    turned(p, UP*.143, [(0, .184), (.116, .14), (.237, .089), (.413, .183)], LIME)
    turned(p, UP*.653, [(0, .086), (.147, .071), (.197, .044), (.409, .005)], SLATE, n=12)
    footing(p, .699, .693)


def urn(p):
    y = plinth(p, .616, .523, steps=2)
    ashlar(p, 0, y+.213, 0, .446, .448, .385, DARK*1.18)
    ashlar(p, 0, y+.436, 0, .547, .08, .516)
    for s in (-1, 1):
        ashlar(p, s*.192, y+.204, .179, .067, .409, .098, LIME)
        hoop(p, X*(.24*s)+UP*.972, .116, .028, BRONZE, n=12)
    turned(p, UP*(y+.468), [(0, .143), (.048, .17), (.096, .124), (.183, .157), (.294, .242),
                           (.419, .271), (.489, .207), (.543, .147), (.586, .186), (.619, .185),
                           (.617, .136), (.47, .119)], paint('9f9982'), key='crystal', n=21, flutes=8)
    briar(p, 0, 0, .17, .261, .883, steps=15)
    footing(p, .415, .322)


def dial(p):
    y = plinth(p, .661, .652, steps=2)
    turned(p, UP*y, [(0, .263), (.053, .26), (.089, .19), (.429, .152),
                     (.477, .199), (.503, .207), (.556, .349)], LIME, n=25, flutes=9)
    centre = UP*(y+.554)
    turned(p, centre, [(0, .391), (.026, .458), (.074, .465), (.103, .43)],
           paint('819484'), key='crystal', n=32)
    for r in (.287, .429):
        hoop(p, centre+UP*.109, r, .018, BRONZE, n=32, u=X, v=Z)
    for i in range(24):
        d = radial(i*tau/24)
        p.tube([centre+UP*.108+d*.287, centre+UP*.108+d*(.411 if i%3 == 0 else .359)],
               [.012, .008], BRONZE, 4, key='crystal')
    # A thin, triangular gnomon. The edge rises towards the polar end.
    rows = []
    for side in (-1, 1):
        rows.append([p.point(centre+[x, h, side*.019], BRONZE)
                     for x, h in ((-.188, .101), (.225, .101), (-.174, .426))])
    p.tri('crystal', *reversed(rows[0]))
    p.tri('crystal', *rows[1])
    p.strip('crystal', rows[1]+rows[1][:1], rows[0]+rows[0][:1])
    briar(p, 0, 0, .099, .211, .672)
    footing(p, .449, .436)


def webbing(p):
    def web(x, y, z, width, drop):
        rows = []
        for j in range(4):
            v = j/3
            row = []
            for i in range(5):
                u = i/4
                sag = .219*sin(u*3.14)
                pt = (x+width*u, y-drop*(v+sag), z+.06*sin(v*1.6)*sin(u*3.14))
                row.append(p.point(pt, paint('bcb4a8'), (u, v)))
            if j:
                p.strip('silk', rows[-1], row)
            rows.append(row)
    if p.name == 'lancet_pair':
        web(-.491, .914, -.032, .431, .39)
        web(.047, .901, .044, .414, .164)
    elif p.name == 'briar_tablets':
        web(-.412, .58, .048, .282, .276)
    elif p.name == 'dusk_dial':
        web(-.368, .794, .172, .223, .259)
    elif p.name == 'urn_pedestal':
        web(-.246, .694, .142, .129, .384)
    else:
        web(-.36, 1.012, .038, .276, .451)


def build(p):
    recipes = {
        'bound_menhir': chains, 'chain_spire': chains,
        'briar_nimbus': monument, 'cross_barrow': monument,
        'briar_tablets': tablets, 'eclipse_grave': tablets, 'leaning_graves': tablets,
        'lancet_pair': ruins, 'rose_tracery': ruins, 'toll_ruin': ruins,
        'hillside_vault': crypt, 'niche_wall': ossuary, 'riven_tomb': tomb,
        'soul_font': font, 'urn_pedestal': urn, 'dusk_dial': dial,
    }
    recipes[p.name](p)
    if p.name in ('lancet_pair', 'briar_tablets', 'briar_nimbus', 'dusk_dial', 'urn_pedestal'):
        webbing(p)
    growth = {
        'cross_barrow': (-.358, .154, .231), 'briar_nimbus': (.381, .07, .243),
        'niche_wall': (-.659, .113, .246), 'riven_tomb': (-.497, .108, .267),
        'lancet_pair': (.416, .143, .143), 'toll_ruin': (.465, .081, .275),
        'rose_tracery': (-.493, .073, .139), 'hillside_vault': (.648, .183, .513),
        'leaning_graves': (-.276, .067, .093), 'dusk_dial': (-.235, .107, .254),
        'soul_font': (.463, .062, .431), 'briar_tablets': (-.223, .036, .081),
        'chain_spire': (.274, .062, .228), 'bound_menhir': (-.235, .074, .197),
    }
    if p.name in growth:
        p.tuft(np.array(growth[p.name]), .182, .144, count=10, tint=(161, 151, 106))
