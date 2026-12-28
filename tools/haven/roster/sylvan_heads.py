"""Silhouettes and bind-space portrait sculpts for the Woodland courts."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, FUR, GOLD, METAL, SIDES, X, Y, Z, unit, v


FLESH = 10
SHADE = '231711'


def features(m, head, c, feminine, goat, dance, high, bearded):
    # Rows follow jaw, mouth, nose, socket, brow and temples. The side profile
    # follows the planes of the cheekbones rather than a round ball.
    if dance:
        mid, half, highline = (('e6cd98', '967442', 'fff3c9') if high else
                               ('45493d', '222925', '696754'))
        jaw = mid
    else:
        mid, half, highline = (('c68860', '573326', 'eab17f') if goat else
                               ('ebb495', '915638', 'f9d1a6') if feminine else
                               ('d49a73', '724732', 'f3bd90'))
        jaw = '68503d' if bearded else mid
    # Height, forward profile, half breadth, rearward extent, centreline paint.
    rows = [(-70, (56, 49, 35, 18), 21, -21, jaw),
            (-59, (64, 54, 41, 12), 36, -26, jaw)]
    if not dance:
        rows.extend([(-47, (62, 57, 43, 9), 41, -33, 'cb7764' if feminine else mid),
                     (-43, (64, 57, 43, 9), 42, -39, '823b31'),
                     (-37, (64, 57, 44, 9), 43, -46, mid),
                     (-28, (60, 58, 46, 8), 47, -53, half)])
    rows.extend([(-21, (77, 60, 48, 9), 50, -59, highline),
                 (-11, (70, 59, 49, 8), 52, -64, mid),
                 (-1, (66, 54, 46, 8), 52, -65, mid),
                 (8, (64, 62, 53, 6), 52, -66, highline),
                 (22, (61, 58, 47, 3), 52, -64, mid),
                 (47, (49, 46, 35, -1), 44, -58, half)])
    start = len(m.xyz)
    for k, (h, xs, radius, rear, centre) in enumerate(rows):
        if feminine and h < -10:
            radius *= 1+.003*(h+10)
        rising = max(0, -h-26)*.46
        # The mouth stops at the inner column. Carry the cheek over the
        # lip and nose rows without extending their shadows to the ears.
        cheek = highline if h == -11 else jaw if h <= -59 else mid
        inner = half if h == -1 else cheek
        if h == -43:
            inner = 'b57659' if feminine else '9b6045'
        sides = [(xs[0], 0, centre), (xs[1], .33, inner),
                 (xs[2], .74, cheek), (xs[3], 1, half),
                 (.73*rear, .82, half), (rear, 0, half)]
        for i in range(-5, 5):
            x, side, paint = sides[abs(i)]
            z = radius*side*(1 if i < 0 else -1)
            p = c+.001*v(x, h+rising*side*side, z)
            m.point(head, p, paint, METAL if dance else FLESH)
        if k:
            m.join(start+10*(k-1), 10)
    for i in range(1, 9):
        end = len(m.xyz)-10
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])
    for s in SIDES:
        eye = c+v(.059, 0, .024*s)
        # Thin almond-shaped opening. Emphasise the outer corner on masks.
        edge = v(-.005, .002 if not dance else .005, s*(.015 if not dance else .019))
        i = len(m.xyz)
        for t in (-1, 0, 1):
            p = eye+t*edge
            m.point(head, p+v(.001, -.003), SHADE, CLOTH)
            m.point(head, p+v(.003, .001), '121714' if not t or dance else 'cfa878', CLOTH)
            m.point(head, p+v(.001, .004 if not t else .002), SHADE, CLOTH)
        for j in (0, 1, 3, 4):
            k = i+j
            m.tris.extend([(k, k+1, k+3), (k+1, k+4, k+3)] if s > 0 else
                          [(k, k+3, k+1), (k+3, k+4, k+1)])
        m.vane(head, c+v(.067, .006, .006*s), c+v(.049, .016, .043*s),
               .0025 if feminine else .0045, X, 'b18c48' if dance else SHADE,
               highline if dance else half, METAL if dance else CLOTH)
        if dance and high:
            m.vane(head, c+v(.062, -.014, .02*s), c+v(.045, .031, .044*s),
                   .006, X, GOLD, 'ad803d', METAL)
        # A long swept helix and recessed concha.
        span = .154 if goat else .081 if m.name in ('hunter','arcane-archer','druid') else .115
        tip = c+v(-.056, .038 if goat else .049, span*s)
        m.vane(head, c+v(.01, -.037, .042*s), tip, .023, X, 'af7353', 'edb689', FLESH, .27)
        m.vane(head, c+v(.018, -.025, .049*s), tip+.009*X, .011, X, '682f20', 'cd8052', FLESH)


def sweep(m, bone, path, count, finish, ref=Z):
    """Continuous tapered tubes along a bent centreline."""
    start = len(m.xyz)
    for k, (centre, radius, paint) in enumerate(path):
        axis = unit(path[min(k+1, len(path)-1)][0]-path[max(k-1, 0)][0])
        u = unit(np.cross(ref, axis))
        w = np.cross(axis, u)
        for i in range(count):
            angle = tau*i/count
            m.point(bone, centre+radius*(u*cos(angle)+w*sin(angle)), paint, finish)
        if k:
            m.join(start+(k-1)*count, count)
    end = len(m.xyz)-count
    for i in range(1, count-1):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])


def horns(m, head, c, high):
    for s in SIDES:
        # The warrior has a broad curling ram horn, the piper a short sweep.
        curl = [(.034, .056, .037, .038), (.012, .102, .066, .035),
                (-.032, .122, .089, .032), (-.089, .096, .112, .029),
                (-.11, .047, .128, .023), (-.10, .003, .147, .018),
                (-.062, -.002, .167, .014), (-.044, .017, .174, .012),
                (-.044, .045, .17, .003)]
        if not high:
            curl = curl[:3]+[(-.075,.103,.101,.022),(-.116,.065,.114,.015),(-.164,.051,.115,.002)]
        path = [(c+v(x*1.14, y*.91, z*s), r*.89, GOLD if high and i >= 6 else '50392b'
                 if i % 2 else '855f43') for i, (x, y, z, r) in enumerate(curl)]
        sweep(m, head, path, 5 if high else 7, METAL if high else FUR)


def hood(m, head, c, high, druid):
    # Open faced hood with the edges pulled back near the jaw.
    coat = '324328' if druid else '344825' if high else '4c5c2a'
    braid = '766744' if druid else 'dbcdb1' if high else 'daa959'
    count = 10 if high else 12
    start = len(m.xyz)
    for k, (dx, dy, r, paint) in enumerate([(-.189, -.086, .022, coat), (-.117, -.018, .101, coat),
                                           (-.021, -.009, .131, coat), (.064, 0, .126, coat),
                                           (.076, 0, .122, braid), (.075, 0, .112, coat),
                                           (.019, -.004, .108, '181d11')]):
        for i in range(count):
            a = tau*i/count
            top = cos(a)
            p = c+v(dx + (.069*top-.023 if k >= 3 else 0),
                    dy+r*top-.042*max(0,-top), r*sin(a))
            m.point(head, p, paint, CLOTH)
        if k:
            m.join(start+(k-1)*count, count)
    for i in range(1, count-1):
        m.tris.append((start, start+i+1, start+i))
    if high:
        for i in range(-3, 4):
            a = tau*i/count
            normal = v(0, cos(a), sin(a))
            m.vane(head, c+v(.058*cos(a),0)+.128*normal,
                   c+v(.058*cos(a)-.045,0)+.137*normal+.016*v(0,-sin(a),cos(a)),
                   .009, normal, braid, 'ffedbc', METAL)


def diadem(m, head, c):
    for i in range(-3, 4):
        a = i*.417
        d = v(cos(a), 0, sin(a))
        base = c+v(-.009, .055+.006*(i%2))+.079*d
        bud = m.point(head, base+.014*d, GOLD, CLOTH)
        axis = np.cross(d, Y)
        for j in range(8):
            angle = j*tau/8
            p = base+(.019 if j%2 else .012)*(cos(angle)*Y+sin(angle)*axis)
            m.point(head, p, 'ffbcb1' if i%2 else 'fff0d6', CLOTH)
            m.tris.append((bud, bud+j+1, bud+(j+1)%8+1))


def antlers(m, head, c):
    for s in SIDES:
        base = c+v(0, .068, s*.061)
        path = [(base,.037,'603f26'),(base+v(-.036,.016,.074*s),.029,'957349'),
                (base+v(-.073,.054,.123*s),.021,'c99a61'),
                (base+v(-.081,.102,.127*s),.013,'c09a6b'),
                (base+v(-.067,.142,.094*s),.002,'eeddab')]
        sweep(m, head, path, 6, FUR, X)
        for i in range(3):
            start = path[1+i//2][0]
            sweep(m, head, [(start,.017,'896944'),
                            (start+v(.025*i,.058,-.017*s),.012,'bb8a4b'),
                            (start+v(.051+.019*i,.091+.018*i,-.041*s),.002,'eeddab')], 5, FUR, X)
    m.loft(head, 'b48449', [(c+.037*Y,.079,.076), (c+.053*Y,.086,.084,GOLD),
                            (c+.061*Y,.075,.069)],10,METAL)


def sculpt(m, head, high, goat, fey, dance, druid):
    c = v(.036, 1.046)
    feminine = fey or m.name == 'hunter'
    hooded = m.name in ('hunter','arcane-archer','druid')
    hair, glint = (('ad632f', 'ffdfa2') if fey else ('786b5d','eee6d4') if dance or druid and high
                   else ('7f3219','c76b2a') if m.name == 'hunter' else
                   ('86633a','dfc495') if m.name == 'arcane-archer' else ('452e23','876047'))
    start = len(m.xyz)
    joint = len(m.joints)
    features(m, head, c, feminine, goat, dance, high, goat or druid)
    # A swept hairline and temple locks, banded where a braid folds over.
    m.loft(head, hair, [(c+v(-.05,-.076),.043,.056), (c+v(-.03,.026),.078,.069),
                        (c+v(-.014,.055),.079,.062,glint), (c+v(-.022,.08),.049,.042)],
           10 if fey and high else 9, FUR)
    for s in SIDES:
        m.vane(head,c+v(.04,.044,.035*s), c+v(-.056,-.056,.067*s), .021,
               s*Z, glint, hair, FUR, .40)
    if hooded:
        brim = len(m.xyz)
        hood(m, head, c, high, druid)
        for p in m.xyz[brim:]:
            p[:] = c+(p-c)*v(.99, .84, .82)-.005*X
    if goat:
        horns(m, head, c, high)
    if fey and high:
        diadem(m, head, c)
    if druid and high:
        antlers(m, head, c)
    if goat or druid:
        length = .125 if goat else .186 if high else .065
        for i in range(-2,3):
            base = c+v(.051-.015*abs(i),-.029,.022*i)
            tip = c+v(.128 if high else .108,-.072-length+.021*abs(i),.012*i)
            m.vane(head,base,tip,.038,X,hair,glint,FUR,.46)
            if high and goat and abs(i)==1:
                knot = base*.21+tip*.79
                m.tube(head,GOLD,knot+.009*Y,knot-.01*Y,.017,.014,5,METAL)
    if not (goat or druid):
        lock = m.bone('Plume', head, c+v(-.066,.051))
        if m.name == 'hunter':
            path = [(c+v(.032-.021*cos(i*.53),-.006-i*.039,.071+.009*(-1)**i),
                     .022 if i<6 else .012, hair if i%2 else glint) for i in range(8)]
            sweep(m,lock,path,5,FUR)
        elif hooded:
            for s in SIDES:
                m.vane(lock,c+v(.03,0,.057*s), c+v(.059,-.211,.113*s), .031,
                       X, hair, glint, FUR,.97)
        else:
            if dance:
                m.tube(head,GOLD,c+v(-.059,.063),c+v(-.092,.074),.036,.034,7,METAL)
            strands = 2 if fey and high else 3
            for i in range(-strands, strands+1):
                base = c+v(-.054,.058,.013*i)
                tip = c+v(-.267 if dance else -.218,-.223+.054*cos(2*i),.031*i)
                # Lift the tied hair over the shoulder and fan out at the tips.
                m.vane(lock,base,tip,.064,v(-.7,.45,.4),glint,hair,FUR,1.1+.36*sin(i))
    # Keep eyes above the drawn bow. The masks tilt forward with the torso.
    pitch = .17 if fey else -.078 if dance else .103
    scale = 1.08 if goat else .96 if fey or dance else 1.
    for p in m.xyz[start:]:
        x, y, z = (p-c)*scale
        p[:] = c+v(x*cos(pitch)-y*sin(pitch), x*sin(pitch)+y*cos(pitch), z)
    # Keep the existing plume hinge in the original bind pose.
    for _, _, p in m.joints[joint:]:
        x, y, z = (p-c)*(1.05 if fey else 1.08)
        p[:] = c+v(x*cos(pitch)-y*sin(pitch), x*sin(pitch)+y*cos(pitch), z)
