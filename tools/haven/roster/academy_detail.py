"""Close-camera sculpture for the Academy's arcanists and wind spirits.

All measurements are in bind space. These routines attach to the same joints as
the travel meshes. Folds, metalwork and the curls of smoke move with their hosts.
"""
from math import cos, sin, tau

import numpy as np

from skin import (BRONZE, CLOTH, EDGE, FUR, GOLD, LIGHT, METAL, PALE, SIDES,
                  STEEL, X, Y, Z, blend, colour, unit, v)

FLESH, BRASS, CRYSTAL, CLOUD = 10, 13, 15, 18
SNOW, ICE, GLASS = 'f7fbff', 'a4e8ff', '457db6'
AZURE, CHARCOAL, INDIGO = '79b6ff', '1d171a', '251d45'
SILVER = 'c5d2e0'


def smooth_samples(a, steps, periodic=False):
    """Interpolate along the first dimension. Wrap the seam on closed rings."""
    stations = np.arange(len(a) if periodic else len(a)-1)
    sample = stations[None, :]+np.arange(-1, 3)[:, None]
    prev, p, q, following = a[sample % len(a) if periodic else sample.clip(0, len(a)-1)]
    t = np.arange(steps).reshape((1, steps)+(1,)*(a.ndim-1))/steps
    curve = p[:, None]+t*t*(3-2*t)*(q-p)[:, None]+.5*t*(1-t)*(
        (1-t)*(q-prev)[:, None]-t*(following-p)[:, None])
    out = curve.reshape((-1,)+a.shape[1:])
    return out if periodic else np.concatenate((out, a[-1:]))


def cord(m, bone, path, radii, colours, finish, n=6, squash=.9):
    """Transport a small elliptical profile along a strand or engraved ridge."""
    if len(path) >= 4 and len(path) < 11:
        steps = 3 if n > 6 or finish == FLESH else 2
        path = smooth_samples(np.asarray(path), steps)
        radii = np.maximum(.00032, smooth_samples(np.asarray(radii), steps))
        if not isinstance(colours, str):
            colours = np.clip(smooth_samples(np.array([colour(c) for c in colours]), steps), 0, 1)
    x = unit(path[1]-path[0])
    radial = Z if abs(x[2]) < .85 else X
    first = len(m.xyz)
    for i, p in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        radial = unit(radial-axis*np.dot(radial, axis))
        other = np.cross(axis, radial)*squash
        col = colours if isinstance(colours, str) else colours[i]
        for j in range(n):
            angle = tau*j/n
            m.point(bone, p+radii[i]*(radial*cos(angle)+other*sin(angle)), col, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(first, first+j+1, first+j), (last, last+j, last+j+1)])


def hoop(m, bone, centre, u, w, radius, wall, colour=GOLD, finish=BRASS, n=20, sides=6):
    """Swept cross section, including the returns on elliptical chain links."""
    start = len(m.xyz)
    normal = unit(np.cross(u, w))
    for j in range(n):
        a = tau*j/n
        p = centre+radius*(u*cos(a)+w*sin(a))
        out = unit(np.cross(w*cos(a)-u*sin(a), normal))
        for i in range(sides):
            b = tau*i/sides
            dye = EDGE if colour == GOLD and i == 1 else colour
            m.point(bone, p+wall*(out*cos(b)+normal*sin(b)), dye, finish)
        if j:
            m.join(start+(j-1)*sides, sides)
    end = start+(n-1)*sides
    for j in range(sides):
        k = (j+1) % sides
        m.tris.extend([(end+j, end+k, start+j), (end+k, start+k, start+j)])


def face(m, head, c, skin, hair, woman, size, bald):
    """One surface from the jaw to the crown, with an inset orbital socket.

    The centreline follows the nasal bridge, tip, philtrum, lips and chin.
    Each horizontal profile gives forward distance at the bridge, under the
    inner and outer eye, cheek and tragus, then width and rear skull depth.
    """
    human = m.name in ('mage', 'sorcerer')
    frost = m.name in ('snow-maiden', 'enchantress')
    scale = size*.001
    lip, deep, light = (
        ('987578', '542b25', 'd19770') if human else
        ('7a8aa8', '34446e', 'e6f4ff') if frost else
        ('53576c', '232433', '9da4b1') if bald else
        ('4b427c', '141432', '738adb'))
    # Angular men's jaw, tapered spirits' chin and the high cheeks of the sultan.
    rings = [
        (-68, 46, 45, 37, 26,  2, 22, -13),
        (-64, 57, 55, 48, 34,  4, 28, -19),
        (-59, 61, 58, 51, 35,  3, 35, -28),
        (-53, 61, 58, 49, 37,  1, 39, -33),
        (-48, 60, 59, 52, 38,  0, 40, -36),
        (-44, 64, 62, 53, 39, -1, 42, -41),
        (-41, 65, 63, 54, 40, -1, 43, -43),
        (-38, 65, 63, 54, 40, -1, 44, -46),
        (-34, 63, 62, 54, 41, -2, 45, -49),
        (-29, 65, 64, 54, 42, -2, 46, -52),
        (-25, 77, 65, 55, 43, -3, 47, -56),
        (-21, 79, 63, 56, 46, -3, 48, -58),
        (-16, 75, 61, 57, 48, -3, 50, -61),
        (-10, 70, 59, 55, 49, -3, 51, -64),
        ( -5, 65, 56, 50, 46, -4, 51, -65),
        (  0, 63, 53, 48, 42, -4, 51, -66),
        (  5, 64, 58, 55, 47, -3, 52, -67),
        ( 10, 66, 64, 62, 51, -3, 52, -68),
        ( 15, 65, 62, 60, 50, -3, 52, -69),
        ( 24, 62, 60, 57, 47, -4, 52, -69),
        ( 36, 58, 57, 53, 42, -5, 50, -66),
        ( 47, 51, 49, 45, 36, -6, 46, -61),
        ( 58, 40, 38, 34, 25, -7, 39, -53),
        ( 67, 25, 23, 21, 15, -7, 28, -41),
        ( 72,  8,  7,  5,  2, -8, 14, -25)]
    count = 32
    net = []
    for k, (h, bridge, inner, eye, cheek, side, width, back) in enumerate(rings):
        if woman:
            width *= .979-.164*min(1, max(0, (-h-25)/38))
            bridge -= 4 if -29 <= h <= -16 else 1
        if bald and h < -30:
            width *= 1.09
        profile = [(bridge, 0), (bridge*.74+inner*.26, .081), (inner, .18),
                   (.58*inner+.42*eye, .299), (eye, .45),
                   (.55*eye+.45*cheek+1.1, .61), (cheek, .75),
                   (.68*cheek+.32*side+3, .88), (.32*cheek+.68*side+2, .968),
                   (side, 1), (.29*back, .975), (.54*back, .88), (.72*back, .74),
                   (.85*back, .57), (.94*back, .39), (.985*back, .19), (back, 0)]
        for j in range(-16, 16):
            x, t = profile[abs(j)]
            z = width*t
            y = h+.125*x+max(0, -h-34)*t*t*.34
            if h < -34:
                y -= 3*min(1., (z/24)**2)
            shade = skin
            if -44 <= h <= -38 and abs(j) < 4:
                shade = lip
            elif h == -29 and abs(j) < 3 or -5 <= h <= 5 and 2 <= abs(j) <= 6:
                shade = deep
            elif h in (-16, -10) and abs(j) in (4, 5, 6):
                shade = light
            rgb = colour(shade)
            if human and h < -32 and shade == skin:
                rgb *= (.66, .64, .69)
            elif h < -50 or abs(j) >= 10:
                rgb *= .8
            elif h in (-21, 10, 15):
                rgb *= 1.1
            if shade == deep:
                rgb = rgb*.72+colour(skin)*.28
            net.append([x, y, z if j < 0 else -z, *rgb])
    # Interpolate pigments and positions together, without splitting the nose seam.
    rows = np.array(net).reshape(-1, count, 6)
    rows = smooth_samples(rows, 3)
    rows = smooth_samples(rows.transpose(1, 0, 2), 3, True).transpose(1, 0, 2)
    count = rows.shape[1]
    start = len(m.xyz)
    for k, row in enumerate(rows):
        for sample in row:
            m.point(head, c+scale*sample[:3], np.clip(sample[3:], 0, 1), FLESH)
        if k:
            m.join(start+count*(k-1), count)
    last = len(m.xyz)-count
    for i in range(1, count-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])

    for s in SIDES:
        def point(x, y, z):
            return c+scale*v(x, y, z*s)
        def feature(points, widths, paint, finish=FLESH, n=6):
            cord(m, head, [point(*p) for p in points], np.array(widths)*scale, paint, finish, n)
        # Eye whites recede into both corners. The lids meet at the lacrimal duct.
        eye = point(55.8, 5.3, 23.2)
        m.oval(head, ICE if frost else 'c8c0b8', eye, scale*v(6.6, 5.4, 12.1), 14,
               LIGHT if frost else FLESH)
        if not frost:
            m.oval(head, '4d321b' if human else '1c2046', point(61.5, 5.7, 22.7),
                   scale*v(2.1, 4.8, 4.35), 8)
            m.oval(head, CHARCOAL, point(63, 5.7, 22.4), scale*v(1.05, 3.8, 2.45), 6)
        m.oval(head, SNOW, point(64, 7.1, 21.3), scale*v(.72, 1.07, 1.05), 5, LIGHT)
        feature([(60, 4, 11), (63, 8, 17), (62, 10.1, 24), (58, 9.5, 31), (51, 8, 37)],
                [1.1, 2.2, 2.3, 1.9, .65], deep)
        feature([(60, 4, 11), (62, 2.6, 17), (61, 1.4, 24), (56, 3, 31), (51, 8, 37)],
                [1, 1.8, 2.2, 1.65, .71], [deep, skin, light, skin, deep])
        feature([(66, 14, 8), (65, 16, 14), (63, 19, 25), (55, 21, 35), (45, 17, 43)],
                [1.4, 3.1, 3.5 if woman else 4.7, 2.7, .61], hair if not bald else deep, FUR)
        # Ears have a dark inner bowl and a continuous outer helix.
        m.oval(head, skin, point(0, -8, 51), scale*v(10.3, 22, 7.9), 8, FLESH)
        m.oval(head, deep, point(1, -8, 57), scale*v(5.5, 14, 2.62), 6, FLESH)
        feature([(6, -14, 55), (8, -2, 58), (6, 5, 59), (-3, 8, 59), (-8, 4, 58),
                 (-9, -5, 57), (-4, -18, 55), (0, -23, 53)],
                [1., 2.3, 2.9, 3.3, 3.5, 3.1, 2.6, 1.9], skin)
        # Nose wings, nostril shadow, a curved upper lip and a closed mouth.
        m.oval(head, skin, point(64, -16.3, 8.3), scale*v(5.2, 4.6, 4.4), 12, FLESH)
        m.oval(head, deep, point(68, -19, 7.1), scale*v(1.9, 1.32, 2.84), 10, FLESH)
        feature([(64, -29, 0), (65.5, -28.1, 5), (62.3, -30.8, 13), (58, -35, 20)],
                [1.4, 1.88, 1.55, .62], lip)
        feature([(65.6, -32.9, 0), (65, -32.5, 6), (62, -33.7, 13), (57.6, -35, 20)],
                [1., 1.1, 1., .42], deep)
        if m.name == 'mage' or bald:
            feature([(61, -.9, 18), (59, -2, 25), (52, -1, 34), (46, 3, 40)],
                    [.64, 1.04, .94, .46], deep)
            feature([(64, -17, 12), (58, -23, 19), (55, -34, 23), (49, -41, 26)],
                    [.22, .61, .54, .25], lip)
        if m.name == 'mage':
            for j in range(6):
                a = j*.172
                root = point(61-43*a*a, -34+17*a, 42*a)
                p = root+scale*v(9., -15, 5*s)
                cord(m, head, [root, p, p+scale*v(6, -23, -3*s), p+scale*v(6*j-11, -57+5*j, -10*s)],
                     scale*np.array([6, 12, 9, 1.2]), ['746761', '99918b', hair, SILVER], FUR, 6)
            feature([(65, -23, .6), (71, -26, 9), (67, -34, 19), (62, -44, 25), (62, -54, 31)],
                    [2.4, 5.8, 6., 4.9, .75], SILVER, FUR)
    if not bald:
        m.loft(head, hair, [(c+size*v(-.036, -.054), .028*size, .04*size),
                            (c+size*v(-.027, .013), .051*size, .06*size),
                            (c+size*v(-.015, .048), .073*size, .064*size),
                            (c+size*v(-.018, .074), .061*size, .051*size),
                            (c+size*v(-.021, .084), .026*size, .025*size)], 32, FUR, smooth=4)
        for j in range(-19, 20):
            t = j/19
            a = abs(t)
            root = c+size*v(.055-.053*a*a, .041-.036*a**3+.003*sin(j), .058*t)
            path = [root, root+size*v(-.009, .021, .007*t),
                    c+size*v(-.019, .081-.032*a*a, .063*t),
                    c+size*v(-.064, .068-.039*a*a, .062*t),
                    c+size*v(-.097, .019+.014*sin(j), .051*t)]
            dye = light if frost else 'bbb6ac' if m.name == 'mage' else hair
            cord(m, head, path, size*np.array([.001, .007, .01, .008, .001]), [hair, dye, hair, dye, hair], FUR)
    if m.name == 'mage':
        for i in range(-21, 22):
            a = i/21
            root = c+v(.062-.035*a*a, -.034+.014*a*a, .039*a)
            tip = c+v(.07-.018*a*a, -.098+.03*a*a, .029*a)
            cord(m, head, [root, root+.009*X-.014*Y, (root+tip)*.5+v(.016, -.006, .004*sin(i)),
                           tip+v(.009, .008), tip-.009*cos(2*i)*Y], [.001, .004, .004, .003, .0005],
                 ['766862', hair, SILVER if i%2 else hair, '8e8481', SILVER], FUR, 5)


def hand(m, wrist, p, skin, forward, s, scale, hold):
    """Opposed thumb and three phalanges. Wrap the inner hand around the relic."""
    snow = m.name in ('snow-maiden', 'enchantress')
    queen = m.name == 'enchantress'
    nail = ICE if snow else 'dda789' if scale == 1 else '9fa4bf' if scale > 1.7 else '95b8ef'
    spirit = scale > 1
    if hold:
        axis = unit(v(-.358, 1)) if queen else Y
        normal = unit(np.cross(axis, Z))
        m.loft(wrist, skin, [(p+v(-.015, -.041), .014, .013), (p+v(-.018, -.021), .023, .028),
                             (p+v(-.021, .015), .022, .027), (p+v(-.018, .035), .014, .017)],
               16, FLESH, axis, normal, smooth=4)
        for i in range(4):
            q = p+axis*(.026-.017*i)
            points = [q+normal*x+Z*z for x, z in
                      ((-.022, .013), (-.008, .024), (.012, .023), (.023, .011), (.022, -.008), (.01, -.02))]
            cord(m, wrist, points, [.011, .011, .009, .01, .008, .005], skin, FLESH, 7)
        cord(m, wrist, [p+v(-.029, .01, -.012), p+v(-.021, .029, -.026),
                        p+v(.003, .034, -.021), p+v(.027, .014, -.013), p+v(.028, .009, .005)],
             [.015, .014, .013, .011, .007], skin, FLESH, 8)
        return
    along = unit(forward)
    across = unit(np.cross(along, Y if abs(along[1]) < .86 else X))
    palm = unit(np.cross(across, along))
    def pos(t, w, h):
        return p+scale*(along*t+across*w+palm*h)
    m.loft(wrist, skin, [(pos(x, 0, y), scale*w, scale*d)
                         for x, y, w, d in [(-.042, 0, .019, .016), (-.024, 0, .026, .018),
                                            (-.006, .002, .033, .02), (.013, 0, .036, .015),
                                            (.025, .001, .035, .012), (.032, 0, .024, .009)]],
           18, FLESH, along, across, smooth=4)
    for i in (-1.5, -.5, .5, 1.5):
        a = pos(.019, i*.016, 0)
        step = scale*(along*(.028-.003*i*i)+across*.004*i)
        b = a+step*.59
        d = a+step+scale*.003*palm
        e = d+.77*step+scale*(.019 if spirit else .008)*palm
        f = e+scale*(.024*palm-.009*along if spirit else .016*along+.013*palm)
        points = [a, b, d, (d+e)*.5, e, (e+f)*.5, f, f+unit(f-e)*.004*scale]
        radii = np.array([.011, .0091, .0095, .0081, .0086, .0073, .006, .0027])*scale
        cord(m, wrist, points, radii, skin, FLESH, 8)
        normal = unit(np.cross(f-e, across))
        m.vane(wrist, e-.005*scale*normal, f-.005*scale*normal, .005*scale, normal,
               skin, nail, FLESH)
        if snow:
            m.spike(wrist, ICE, f, f+unit(f-e)*.019, .0056, CRYSTAL)
        if spirit:
            cord(m, wrist, [pos(-.04, .008*i, -.01), pos(-.012, .012*i, -.017), a-.008*scale*palm],
                 [.004, .005, .003], skin, FLESH)
    opening = 1.39 if spirit else 1
    cord(m, wrist, [pos(-.023, .013*s, 0), pos(-.009, .024*s, .009), pos(.003, .037*s, .018),
                    pos(.013, .048*s, .027*opening), pos(.024, .053*s, .032*opening),
                    pos(.037, .053*s, .035*opening)],
         np.array([.015, .017, .014, .012, .011, .006])*scale, skin, FLESH, 8)


def spell(m, wrist, orb, snow, mage):
    """The socket is always at the core of the flame, star or spiral of snow."""
    if snow:
        rows = []
        for i in range(13):
            a = .16+(tau*.5-.32)*i/12
            r = .073*sin(a)
            rows.append((orb-.073*cos(a)*Y, r, r, [GLASS, ICE, PALE, AZURE][i % 4]))
        m.loft(wrist, ICE, rows, 18, CRYSTAL)
        for j in range(4):
            path = []
            for t in np.linspace(0, 1, 15):
                a = t*tau*.94+j*tau/4
                d = v(cos(a), 0, sin(a))
                b = .356+2.42*t
                path.append(orb+.076*(sin(b)*d-cos(b)*Y))
            cord(m, wrist, path, [.001+.007*sin(i*tau/28)**2 for i in range(15)],
                 SNOW if j % 2 else ICE, LIGHT, 5)
        for i in range(11):
            a = i*tau/11
            p = orb+v(.096*cos(a), .067*sin(3*a), .098*sin(a))
            m.vane(wrist, p-.005*Y, p+.007*Y, .004, X+Z, ICE, SNOW, LIGHT)
    else:
        m.oval(wrist, 'ffb431' if mage else AZURE, orb, (.046, .069, .046), 12, LIGHT)
        for i in range(9 if mage else 6):
            a = i*tau/9
            path = []
            for t in np.linspace(0, 1, 10):
                b = a+t*5.4
                d = v(cos(b), 0, sin(b))
                path.append(orb-.052*Y+.047*d*(1-t*t)+
                            t*Y*(.174+.038*sin(3*i+.21))-.051*X*t*t+.029*X*sin(t*6))
            dye = (['ffec80']*2+['ffad22']*3+['ff6f1c']*3+['bd3824']*2 if mage else
                   [SNOW]*3+[ICE]*3+[AZURE]*2+[GLASS]*2)
            cord(m, wrist, path, [.008, .016, .024, .022, .017, .014, .012, .008, .005, .0008],
                 dye, LIGHT, 6, .69)
        if not mage:
            n = unit(X+Z)
            u = unit(X-Z)
            centre = orb+.066*n
            for i in range(8):
                d = Y*cos(tau*i/8)+u*sin(tau*i/8)
                m.spike(wrist, SNOW, centre, centre+d*(.051 if i % 2 else .093), .012, LIGHT, 6)
            m.oval(wrist, SNOW, centre, (.022, .026, .022), 7, LIGHT)


def staff(m, wrist, base, p, queen):
    d = unit(p-base)
    cross = np.cross(d, Z)
    m.tube(wrist, '659ac4' if queen else '6b3f23', base, p, .014, .012, 12, CRYSTAL if queen else 6)
    if queen:
        # The shaft's spiral continues through the socket into the crescent.
        for s in SIDES:
            path = [base+t*(p-base)+.013*s*(cos(t*14)*cross+sin(t*14)*Z)
                    for t in np.linspace(0, 1, 19)]
            cord(m, wrist, path, [.0037]*19, ICE, CRYSTAL, 4)
        outline = [(0, .0, .025), (-.038, .068, .034), (-.093, .11, .069),
                   (-.124, .148, .048), (-.107, .184, .047), (-.083, .221, .042),
                   (-.049, .271, .031), (.019, .332, .017), (.101, .376, .001)]
        m.loft(wrist, GLASS, [(p+v(x, y), w, min(.018, w*.53), ICE if j > 6 else GLASS)
                              for j, (x, y, w) in enumerate(outline)], 6, CRYSTAL)
        for s in SIDES:
            cutting = [p+v(x+w*s, y) for x, y, w in outline]
            cord(m, wrist, cutting, [.005]*8+[.001], SNOW, CRYSTAL, 5)
            for i in range(6):
                x, y, w = outline[i+1]
                q = p+v(x, y, s*.016)
                m.vane(wrist, q, q+v(w*.88, .025), .004, s*Z, ICE, SNOW, CRYSTAL)
        for i in range(4):
            root = p+v(-.026-.01*i, .023+.04*i)
            m.spike(wrist, ICE, root, root+v(.067+.013*(i % 2), .061), .018, CRYSTAL, 7)
        m.spike(wrist, ICE, base+.089*d, base, .023, CRYSTAL, 8)
    else:
        for t in (.059, .213, .581, .874, .962):
            q = base+(p-base)*t
            m.loft(wrist, BRONZE, [(q-.029*Y, .018, .018), (q-.02*Y, .024, .024, GOLD),
                                   (q-.014*Y, .025, .025, EDGE), (q+.012*Y, .018, .018),
                                   (q+.019*Y, .023, .023, GOLD)], 9, BRASS)
        m.loft(wrist, GOLD, [(p-.065*Y, .021, .021), (p-.012*Y, .026, .026, BRONZE),
                             (p+.005*Y, .048, .048), (p+.017*Y, .039, .039, EDGE)], 12, BRASS)
        centre = p+.111*Y
        # Three canted brass meridians, the polar axle and its turning handles.
        hoop(m, wrist, centre, Y, unit(X-Z), .097, .006, n=24)
        hoop(m, wrist, centre, unit(Y+.6*Z), X, .076, .005, n=19)
        hoop(m, wrist, centre, unit(Z+.33*Y), X, .067, .004, n=18)
        axle = unit(X-Z+.22*Y)
        m.tube(wrist, GOLD, centre-.119*axle, centre+.119*axle, .005, n=7, finish=BRASS)
        for s in SIDES:
            m.oval(wrist, GOLD, centre+.12*s*axle, (.014, .018, .014), 7, BRASS)
        m.oval(wrist, EDGE, centre, (.034, .042, .034), 10, BRASS)
        m.sun(wrist, centre+.103*Y, unit(X+Z), .024)


def hair_locks(m, head, plume, c, hair, snow, mage):
    human = not snow
    for i in range(-13, 14):
        s = 1 if i >= 0 else -1
        a = i/13
        root = c+v(.049-.06*abs(a), .056-.032*a*a, .059*a)
        if human:
            end = c+v(-.093+.047*a*a, -.033-.042*abs(a), .063*a)
            path = [root, root+v(-.019, .021, .011*a), c+v(-.045, .072-.031*a*a, .07*a),
                    c+v(-.079, .044-.033*a*a, .056*a), end+v(-.017, .025, .009*a), end]
            colour = 'c8c0bd' if mage else '6c4a3c'
            cord(m, plume, path, [.005, .011, .017, .016, .012, .0018],
                 [hair, colour, hair, colour, hair, hair], FUR, 5)
        else:
            # Fine wisps frame the larger white locks and curl back from the temples.
            path = []
            queen = m.name == 'enchantress'
            lengths, tones = [], []
            for j, t in enumerate(np.linspace(0., 1., 33)):
                wave = .044*sin(8*t+i*1.14)*t
                rise = .171*sin(i*3.79)*t-(.316 if queen else .059)*t*t
                hook = .049*sin(t*12+i)*t*t
                path.append(root+v(-.421*t+.088*t**4+hook, .039*sin(3.21*t)+rise+wave,
                                   .096*a*t+.032*sin(9*t+s*1.27)*t))
                lengths.append(.0009+(.019+.005*cos(i))*(1-t**1.56)*min(1., .069*j+.38))
                tones.append((hair, SNOW, PALE, SNOW, hair, PALE)[(j//6+i)%6])
            cord(m, plume, path, lengths, tones, FUR, 8, .74)
            fine = [p+v(.004, r*.84, .006*s) for p, r in zip(path, lengths)]
            cord(m, plume, fine, np.array(lengths)*.15+.00013, SNOW, FUR, 5)
    if human:
        for s in SIDES:
            for i in range(3):
                root = c+v(.031-.014*i, .055, .046*s)
                cord(m, plume, [root, root+v(-.011, -.012, s*.017), root+v(.005, -.043, s*.013),
                                root+v(-.017, -.071, s*.009)],
                     [.008, .013, .009, .002], hair, FUR, 5)
    if mage:
        for i in range(-5, 6):
            a = i*.251
            root = c+v(.073*cos(a), .04+.002*(i % 2), .073*sin(a))
            m.vane(head, root-.012*Y, root+.015*Y, .009, unit(v(cos(a), 0, sin(a))), GOLD, EDGE, BRASS)
        m.sun(head, c+v(.075, .047), X, .026)


def quilted_boot(m, ankle, foot, shin):
    """High leather boot, turned tip, raised heel, separate welt and lacings."""
    m.loft(foot, '51342c', [(ankle+v(.045, -.058), .102, .042, '241c1c'),
                            (ankle+v(.045, -.048), .102, .043, '382420'),
                            (ankle+v(.045, -.045), .104, .044, '825839'),
                            (ankle+v(.043, -.037), .1, .042, '624433'),
                            (ankle+v(.032, -.019), .085, .042),
                            (ankle+v(.007, .004), .057, .039),
                            (ankle+.063*Y, .046, .042, '4a3429', shin),
                            (ankle+.121*Y, .042, .043, '312521', shin)], 24, 7)
    for i in range(4):
        p = ankle+v(.042-.002*i, .002+.019*i)
        for side in SIDES:
            cord(m, shin, [p+v(-.017, 0, .034*side), p+v(.007, .012, 0), p+v(-.018, .022, -.032*side)],
                 [.0036]*3, 'a18060', 7)
    for i in range(2):
        p = ankle+v(.008, -.003+.074*i)
        hoop(m, shin, p, X, .85*Z, .054, .007, '654234', 7)
        m.tube(shin, BRONZE, p+.039*Z, p+.054*Z, .011, n=6, finish=BRASS)


def crystal(m, bone, p, q, radius, axis=Z, snow=False):
    """Split facets. A white arris along the lifted edge catches the light."""
    d = unit(q-p)
    u = unit(np.cross(axis if abs(np.dot(axis, d)) < .95 else X, d))
    w = np.cross(d, u)
    col = ('9eaecf', 'c5d3ed', SNOW) if snow else ('4878ae', '88bfe9', ICE)
    start = len(m.xyz)
    n = 7
    for j, (t, r) in enumerate(((0, .58), (.18, 1), (.43, .73), (.82, .31), (1., .016))):
        for i in range(n):
            a = tau*i/n
            off = u*cos(a)+.72*w*sin(a)
            m.point(bone, p+t*(q-p)+radius*(off*r+.52*w*sin(t*3.14)),
                    col[2 if i in (0, 3) or j == 4 else (i+j) % 2], CRYSTAL)
        if j:
            m.join(start+n*(j-1), n)
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def skirt(m, hem, steps, coat, trim, snow, mage):
    """A single pleated train with stitched braid or the rolling ridges of frost.
    Evaluate the seam and the surface from the same drifting bias. The cloth
    between the shins stays on the hem bone, the flanks rise with the boots.
    """
    queen = m.name == 'enchantress'
    def surface(theta, t, lift=0):
        front = cos(theta)
        trail = (1-front)**2*.25
        low = (.014 if snow else .038)+(.018 if snow else .065)*max(0, front)**4
        low += .014*(1+sin(theta*3+.4))+.012*sin(9*theta+.2)
        a = theta+t*(1.025 if snow else .121)+.038*sin(6*t+theta*3)
        phase = 13*theta+.94*sin(3*theta+3*t)+1.4*t
        crest = .5+.5*cos(phase)
        fold = .56*crest+.44*crest**3
        r = (1-.184*(1-fold)*(1-.68*t))*(1+.043*sin(3*a))
        w = .111+(.172 if snow else .191)*(1-t)**1.61
        x = .006+r*cos(a)*w*.92-trail*(1-t)**2*(.32 if snow else .177)
        if snow:
            x += .015*t*t
            w += .016*sin(t*3.1)
        else:
            x += .029*(1-t)**2*max(front, 0)
            low += .011*sin(4*theta+1.6*t)*(1-t)**2
        outward = v(cos(a), 0, sin(a))
        rise = .034*t**3*cos(a+.8) if snow else 0
        p = v(x, low+(.612-low)*t+rise, r*w*sin(a))+lift*outward
        side = 1 if p[2] > 0 else -1
        weight = min(1., abs(p[2])/.139)*(1-t)**2*(1-trail)
        bone = 0 if t == 1 else blend(hem, steps[side], .59*weight)
        return p, bone, fold, outward

    n = 156
    levels = [0, .009, .021, .03, .043, .057, .068, *np.linspace(.081, 1, 35)]
    start = len(m.xyz)
    for j in range(n):
        theta = j*tau/n
        for i, t in enumerate(levels):
            p, bone, fold, _ = surface(theta, t)
            if snow:
                colour = SNOW if fold > .76 else PALE if fold > .39 else coat
            else:
                colour = trim if i in (1, 2, 5) or mage and min(j, n-j) in (6, 8) else coat
            k = m.point(bone, p, colour, CLOTH)
            m.colours[k] *= .64+.46*fold+.102*sin(4*theta+7*t)
    rows = len(levels)
    for j in range(n):
        a, b = start+rows*j, start+rows*((j+1) % n)
        for i in range(rows-1):
            m.tris.extend([(a+i, a+i+1, b+i), (a+i+1, b+i+1, b+i)])
    if not snow:
        # Gilt interlaced diamonds around the hem, travelling with the pleats.
        for j in range(48 if mage else 24):
            for s in SIDES:
                start = len(m.xyz)
                for i in range(13):
                    a = tau*(j+i/12)/(48 if mage else 24)
                    t = .097+.036*s*sin(tau*i/12)
                    for w in (-.006, .006):
                        p, bone, _, _ = surface(a, t+w, .0028)
                        m.point(bone, p, GOLD if mage else '6e5545', BRASS if mage else 7)
                    if i:
                        a0 = start+2*(i-1)
                        m.tris.extend([(a0, a0+1, a0+2), (a0+1, a0+3, a0+2)])
        return

    # Overlapping spirals end in crystals rather than a straight cloth edge.
    for j in range(14):
        for layer in range(3):
            a = j*tau/14+layer*.072
            t0 = .93-.275*layer
            t1 = t0-.301-.051*sin(j*2.7+layer)
            path = []
            for t in np.linspace(t0, max(.06, t1), 13):
                p, _, _, _ = surface(a-(t0-t)*.85, t, .009)
                path.append(p)
            cord(m, hem, path, [.004+.014*sin(i*tau/24) for i in range(13)],
                 ICE if queen else SNOW, CRYSTAL, 7)
            for i in (4, 6, 8, 10):
                p = path[i]
                q = path[i+2]
                length = (.041 if queen else .022)*(.86+.21*sin(5*j+i))
                tip = q+length*unit(q-p)+.014*v(cos(a), 0, sin(a))
                tip[1] = max(.013, tip[1])
                crystal(m, hem, p, tip, .013 if queen else .009, snow=not queen)


def frost_mantle(m, spine, head, c, queen):
    # Slender, outward-leaning shoulder shards and radiating chest ridges.
    for s in SIDES:
        for i in range(9):
            p = v(.087-.018*i, .842+.013*sin(2*i), .079*s)
            q = p+v(-.109-.029*sin(i*.91), .061+.043*sin(i*.56), s*(.145-.002*i))
            crystal(m, spine, p, q, .026, X, not queen)
            crystal(m, spine, p+.012*X, q-.042*Y, .016, X, not queen)
        for j in range(6):
            path = [v(.048-.008*j, .902, .089*s), v(.095-.007*j, .858, .073*s),
                    v(.128-.003*j, .806-.009*j, .045*s), v(.101, .731-.005*j, .017*s),
                    v(.092, .663-.011*j, -.039*s)]
            cord(m, spine, path, [.008, .015, .014, .009, .002],
                 [ICE, PALE, SNOW, PALE, ICE] if queen else [SNOW, PALE, SNOW, SNOW, PALE],
                 CRYSTAL, 9)
            crystal(m, spine, path[2], path[1]+v(.01, .052, s*.064), .011, X, not queen)
    if queen:
        for i in range(-9, 10):
            a = .283*i
            root = c+v(.068*cos(a), .036, .064*sin(a))
            tip = root+v(-.036-.011*abs(i), .152-.007*abs(i)-.029*(i%2), .008*i)
            crystal(m, head, root, tip, .014)
            crystal(m, head, root-.013*Y, root+.041*Y+.019*v(cos(a), 0, sin(a)), .009)
        for i in range(-2, 3):
            p = c+v(.063-.004*i*i, .041, i*.013)
            m.vane(head, p-.011*Y, p+v(0, .039, .01*i), .008, X, SNOW, ICE, CRYSTAL)


def fur(m, spine, mage):
    """Three descending rows of overlapping guard hairs follow the collar."""
    for k in range(4):
        for i in range(52):
            a = tau*(i+.33*k)/52
            forward = max(0, cos(a))
            normal = v(cos(a), 0, sin(a))
            tangent = v(-sin(a), 0, cos(a))
            h = .967-.04*k-.083*forward**6-.021*sin(a)**4
            p = v(.12*cos(a)+.009, h+.003*sin(5*i), .174*sin(a))
            p += (.014*k+.007*sin(9*a))*normal
            drift = .009*sin(2.61*i+k)
            reach = .068+.017*sin(7*a+.38*k)+.009*cos(i*2.73)
            path = [p, p+.026*normal-.019*Y+drift*tangent,
                    p+.041*normal-.046*Y+drift*.51*tangent,
                    p+.04*normal-reach*Y+drift*2*tangent]
            col = ('a7988c', 'c5b9ab') if mage else ('85796f', '998f84')
            cord(m, spine, path, [.009, .013, .009, .0009],
                 ['675f5e', col[i%2], col[(i+k)%2], '534947'], FUR, 6, .87)
            for j in SIDES:
                q = path[1]+.005*j*tangent
                m.vane(spine, q, path[-1]+.009*j*tangent-.011*Y, .005,
                       normal, col[i%2], '796a5e', FUR, .78)
                cord(m, spine, [q+.011*normal, path[2]+.01*normal+.005*j*tangent,
                                path[3]+.012*normal+.012*j*tangent-.007*Y],
                     [.002, .003, .00045], col[(i+k)%2], FUR, 4)


def regalia(m, spine, hem, mage):
    """A star clasp, belt tooling and the chains or codex of the two human ranks."""
    for i in range(20):
        a = i*tau/20
        d = v(cos(a), 0, sin(a))
        p = v(.12*cos(a), .578, .144*sin(a))
        m.tube(0, BRONZE, p-.006*d, p+.006*d, .008, .006, 7, BRASS)
        if mage:
            m.vane(0, p-.027*Y, p+.027*Y, .012, d, GOLD, EDGE, BRASS)
    m.sun(0, v(.154 if mage else .133, .579), X, .042)
    if mage:
        for s in SIDES:
            centre = v(.196, .841, s*.125)
            m.tube(spine, BRONZE, centre-.079*X, centre, .033, .031, 15, BRASS)
            hoop(m, spine, centre, Y, Z, .032, .004)
            m.sun(spine, centre+.004*X, X, .025)
            for j in range(2):
                for i in range(8):
                    t = (i+.5)/8
                    p = v(.198+.022*sin(t*2), .841-(.046+.041*j)*sin(t*tau/4), .124*s*(1-t))
                    axis = unit(v(.022, -(.074+.064*j)*cos(t*tau/4), -.124*s))
                    cross = unit(np.cross(axis, X))
                    hoop(m, spine, p, axis*1.22, X if i % 2 else cross, .0083, .0023, n=10, sides=5)
        for i in range(6):
            p = v(.132+.03*i, .511-.061*i)
            m.sun(hem, p+.025*X, X, .031-.002*(i % 2))
        for s in SIDES:
            path = [v(.13, .57, .036*s), v(.177, .433, .045*s), v(.236, .274, .051*s),
                    v(.296, .15, .056*s), v(.313, .103)]
            cord(m, hem, path, [.004, .005, .006, .006, .003], GOLD, BRASS)
    else:
        # Rounded leather spine, page block, corner clips and twin graduation cords.
        m.loft(0, 'd4b377', [(v(.018, .407, .172), .072, .023),
                              (v(.016, .534, .174), .073, .021)], 8, 6)
        for s in SIDES:
            centre = v(.016, .471, .172+.024*s)
            m.loft(0, '653923', [(centre-.069*Y, .08, .007),
                                  (centre+.07*Y, .08, .007)], 8, 7)
        for i in SIDES:
            for j in SIDES:
                p = v(.016+.064*i, .47+.057*j, .201)
                m.tube(0, BRONZE, p-.016*Z, p+.006*Z, .012, .009, 7, BRASS)
        m.sun(0, v(.018, .473, .208), Z, .036)
    for s in SIDES:
        p = v(.183, .39+.026*s, .027*s)
        m.tube(0, GOLD if mage else BRONZE, p, p-.024*Y, .012, .011, 10, BRASS)
        for i in range(6):
            a = i*tau/6
            d = v(cos(a), 0, sin(a))
            cord(m, 0, [p-.019*Y+.006*d, p-.051*Y+.008*d, p-.083*Y+.013*d],
                 [.003, .005, .004], GOLD if mage else 'b28b60', 6, 5)


def torso(m, spine, skin, royal):
    """One continuous muscular surface. Vary depth with the paired pectorals,
    serratus, spine and rectus rather than tacking separate bulges onto a trunk.
    """
    width = .169 if royal else .212
    profiles = np.array([
        [.428, -.013, .106, .121], [.496, -.004, .124, .139],
        [.554, -.003, .127, .149], [.608, .001, .132, .147],
        [.667, .007, .138, .164], [.694, .011, .146, .176],
        [.733, .014, .155, .19], [.761, .018, .167, .21],
        [.815, .017, .172, .224], [.852, .009, .157, .223],
        [.882, 0, .142, .218], [.913, -.009, .116, .183],
        [.937, -.011, .093, .123], [.963, -.003, .073, .082],
        [.986, .005, .064, .071]])
    if royal:
        profiles[:, 2] *= .79
        profiles[:, 3] *= width/.212
    sections = smooth_samples(profiles, 5)
    n = 104
    start = len(m.xyz)
    for k, (height, x, depth, breadth) in enumerate(sections):
        bone = blend(0, spine, min(1., max(0., (height-.49)/.116)))
        for j in range(n):
            angle = tau*j/n
            normal = v(cos(angle), 0, -sin(angle))
            p = v(x+normal[0]*depth, height, normal[2]*breadth)
            # Gaussian fields for shallow ridges that merge smoothly into muscle.
            z = abs(p[2])*.212/width
            h = height
            def bell(y, w):
                return np.exp(-((y/w)**2))
            if normal[0] > 0:
                chest = bell(h-.805+.11*z, .052)*bell(z-.108, .078)
                sternum = bell(z, .016)*bell(h-.803, .081)
                abs_pair = sum(bell(h-a-.13*z, .021) for a in (.569, .627, .686))
                abdominals = abs_pair*bell(z-.049, .041)
                navel = bell(h-.593, .008)*bell(z, .008)
                clavicle = bell(h-.889-.097*z, .009)*bell(z-.084, .078)
                ribs = (.5+.5*cos((h-.374*z)*106))*bell(h-.722, .089)*bell(z-.134, .035)
                fold = bell(h-.749+.09*z, .009)*bell(z-.104, .076)
                delta = (.035*chest+.018*abdominals+.009*ribs-.008*fold)*(.32 if royal else 1.)
                delta += .007*clavicle-.006*sternum-.008*navel
                p[0] += delta*min(1., 2.45*normal[0])
                tint = 1+.17*chest+.13*abdominals-.22*fold-.29*sternum-.46*navel
            else:
                scapula = bell(z-.117, .067)*bell(h-.823, .097)
                backbone = bell(z, .022)*bell(h-.764, .156)
                p[0] -= (.025*scapula-.011*backbone)*abs(normal[0])
                tint = .91+.16*scapula-.22*backbone
            i = m.point(bone, p, skin, FLESH)
            m.colours[i] *= tint
        if k:
            m.join(start+n*(k-1), n)
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])
    for s in SIDES:
        path = [v(.009, .999, .057*s), v(.043, .949, .056*s),
                v(.092, .919, .04*s), v(.127, .89, .017*s)]
        cord(m, spine, path, [.012, .014, .011, .003], skin, FLESH, 9)


def cloud(m, skin, royal, path, radius, follow):
    # Three nested scales of turbulence. Keep a single continuous core through
    # every bend so the silhouette survives a full tail sweep.
    base, mid, light = ('19255d', '284cb2', '7b9bfe') if royal else ('394350', '69788c', 'c1cadb')
    n, rows = 77, 89
    start = len(m.xyz)
    for j in range(rows):
        t = j/(rows-1)
        p = path(t)
        r = radius(t)
        for k in range(n):
            a = tau*k/n+3.1*t
            swell = sin(3*a+17*t+.65*sin(14*t-2*a))
            eddy = sin(7*a-3*t+.82*cos(6*a+29*t))
            grain = cos(13*a+36*t+1.33*sin(24*t+7*a))
            radial = 1+.145*swell+.081*eddy+.037*grain
            delta = r*v(radial*cos(a), .113*sin(3*a+19*t), -radial*sin(a))
            dye = skin if t > .905 else mid
            idx = m.point(follow(t), p+delta, dye, CLOUD)
            m.colours[idx] *= 1+.23*swell+.19*eddy+.08*grain
        if j:
            m.join(start+n*(j-1), n)
    for j in range(1, n-1):
        end = start+(rows-1)*n
        m.tris.extend([(start, start+j+1, start+j), (end, end+j, end+j+1)])
    # Curved streaks have the skin weight of each station along the spiral.
    for j in range(29):
        start = len(m.xyz)
        for i in range(43):
            u = i/42
            t = .019+.0186*j+(.38+.047*sin(1.71*j))*u
            a = 2.48*j-6.12*u+.46*sin(7*u+j)
            outward = v(cos(a), 0, -sin(a))
            p = path(t)+radius(t)*(.904+.111*sin(7*u+.76*j))*outward
            p += min(1., j*.19)*(1-u)**1.85*v(-.128, .042*sin(u*11+j), .076*sin(7*j))
            # The outer edge rolls back into the body of the cloud.
            rad = (.001+.039*sin(u*tau/2)**.88)*(.54+t)*(.95+.29*sin(16*u+j))
            n = 10
            for k in range(n):
                b = k*tau/n
                paint = light if 1 <= k <= 3 and j % 3 == 0 else mid if k <= 6 else base
                off = cos(b)*Y+.88*sin(b)*outward
                off *= 1+.183*sin(3*b+34*u+j)+.109*cos(4*b-27*u)
                idx = m.point(follow(t), p+rad*off, paint, CLOUD)
                m.colours[idx] *= .94+.16*cos(3*b+21*u)
            if i:
                m.join(start+n*(i-1), n)
        last = len(m.xyz)-n
        for i in range(1, n-1):
            m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])
    # Strands briefly separate from the central spiral before curling back.
    for j in range(14):
        u = .133+.046*j
        angle = j*1.918
        pts, widths = [], []
        for t in np.linspace(0, 1, 21):
            a = angle-t*2.7
            d = v(cos(a), 0, sin(a))
            p = path(u)+d*(radius(u)*.86+.057*sin(t*3.14))-.045*X*t
            pts.append(p+Y*(.013*sin(t*11+j)+.056*t-.021))
            widths.append(.00045+.013*sin(t*3.14)**2*(1+.27*sin(23*t)))
        cord(m, follow(u), pts, widths, light if j%5==1 else mid, CLOUD, 8, .72)


def bound_arm(m, upper, fore, shoulder, elbow, hand, skin, royal):
    d = unit(elbow-shoulder)
    r = .059 if royal else .087
    m.loft(upper, skin, [(shoulder-r*.908*d, r*.28, r*.42),
                         (shoulder-r*.738*d, r*.74, r*.83),
                         (shoulder-r*.413*d, r*1.07, r*1.14),
                         (shoulder, r*1.21, r*1.27),
                         (shoulder+.54*r*d, r*1.09, r*1.12),
                         (shoulder+.89*r*d, r*.987, r*.89),
                         (shoulder*.45+elbow*.55+.009*X, r*1.07, r*.926),
                         (shoulder*.34+elbow*.66+.009*X, r*1.09, r*.903),
                         (shoulder*.22+elbow*.78+.01*X, r*.94, r*.753),
                         (elbow-.02*d, r*.73, r*.69),
                         (elbow+.018*d, r*.66, r*.68),
                         (elbow+.035*d, r*.45, r*.43)], 34, FLESH, d, X, smooth=4)
    axis = unit(hand-elbow)
    band = hand-.068*axis
    m.loft(fore, skin, [(elbow-.044*axis, r*.4, r*.47),
                        (elbow-.024*axis, r*.72, r*.69),
                        (elbow, r*.78, r*.74),
                        (elbow+.048*axis, r*.986, r*.98),
                        (elbow+.071*axis, r, r*.978),
                        (band-.02*axis, r*.85, r*.804),
                        (band, r*.793, r*.772),
                        (hand-.03*axis, r*.67, r*.61),
                        (hand+.009*axis, r*.526, r*.49)], 32, FLESH, axis, Z, smooth=5)
    if not royal:
        for i in SIDES:
            # Tendons over the elbow, a subtle blue vein beside the biceps.
            out = unit(v(.7, -.1, i))
            p = shoulder+r*.87*out
            cord(m, upper, [p+.015*d, p+.076*d, p+.113*d+v(.004, .011, i*.013),
                            elbow+out*r*.74-.057*d, elbow+out*r*.58],
                 [.002, .005, .003, .003, .001], '738197', FLESH, 7)
    return axis, band, r


def cuff(m, upper, fore, shoulder, elbow, s, royal, axis, band, r):
    material = BRASS if royal else METAL
    edge = GOLD if royal else '74685c'
    centre = 'aa6c29' if royal else '39434c'
    # Rolled rims stand proud of the engraved inner cylinder.
    m.loft(fore, edge, [(band+x*axis, r*f, r*f, dye) for x, f, dye in [
        (-.049, 1.059, centre), (-.044, 1.139, edge), (-.034, 1.14, edge),
        (-.029, 1.048, centre), (.029, .904, centre), (.035, .983, edge),
        (.046, .995, edge), (.051, .889, centre)]], 34, material, axis, Z, smooth=3)
    u = unit(np.cross(axis, X))
    w = np.cross(axis, u)
    for k in range(14 if royal else 10):
        a = tau*k/(14 if royal else 10)
        out = cos(a)*u+sin(a)*w
        tangent = np.cross(axis, out)
        p = band+r*.986*out
        if royal:
            def at(x, y):
                return p+x*tangent+y*axis-.143*y*out
            # Different forked strokes run around the two rune cuffs.
            for line in ([(0, -.019), (0, .019)], [(-.01, .012), (0, -.002), (.01, .011)],
                         [(.008*s, -.016), (0, -.009)]):
                pts = [at(x, y*(-1)**k) for x, y in line]
                cord(m, fore, pts, [.0027]*len(pts), 'ffe2a3', LIGHT, 6)
        else:
            m.tube(fore, '9c8670', p-.004*out, p+.007*out, .006, .004, 9, METAL)
    if royal:
        d = unit(elbow-shoulder)
        hub = shoulder+.092*d
        cross = unit(np.cross(d, X))
        m.tube(upper, GOLD, hub-.015*d, hub+.015*d, .071, .07, 24, BRASS)
        for k in range(10):
            a = tau*k/10
            normal = cos(a)*X+sin(a)*cross
            p = hub+.071*normal
            m.vane(upper, p-.011*d, p+.032*d, .014, normal, GOLD, EDGE, BRASS)
        return
    # Alternating chain planes give each link a physical opening. The final
    # split ring ends in two short, rough-cut points.
    down = unit(v(-.28, -1, .07*s))
    across = unit(np.cross(down, Z))
    root = band-.069*Y
    for i in range(5):
        p = root+.047*i*down
        hoop(m, fore, p, 1.61*down, across if i%2 else Z,
             .022, .0072, '707680', METAL, 21, 8)
    for side in SIDES:
        p = root+.228*down
        cord(m, fore, [p-.026*down, p-.018*down+.019*side*across,
                       p+.007*down+.023*side*across, p+.029*down+.012*side*across],
             [.007, .007, .007, .004], STEEL, METAL, 8)


def sultan(m, spine, head, hair, c):
    """Black windswept tresses, floating circlets and cloisonné sapphire drops."""
    for i in range(-19, 20):
        u = i/19
        t0 = 1.73*i
        path = []
        radii = []
        for t in np.linspace(0, 1, 26):
            curl = .049*sin(t*9.41+t0)*t
            path.append(c+v(-.026-.498*t+.114*t**5+curl,
                            .063-.021*u*u-.311*t+.172*u*t+.042*sin(8*t+i*1.65)*t,
                            .064*u+.137*u*t+.069*sin(4*t+i*.69)*t))
            radii.append(.001+(.012+.013*sin(4*t)**2)*(1-t**4))
        cord(m, hair, path, radii, ('1a1726', '30243a', '463858', '262237')[i%4], FUR, 8, .68)
    for i, rad in enumerate((.157, .198, .117, .068)):
        p = c+(.103+i*.033)*Y
        hoop(m, head, p, X, unit(Z+.128*Y*(-1)**i), rad*.85, .005, n=47, sides=8)
    hoop(m, head, c+.039*Y, X, .92*Z, .09, .009, n=34)
    for i in range(-6, 7):
        a = .213*i
        d = v(cos(a), 0, sin(a))
        p = c+v(.09*cos(a), .043, .083*sin(a))
        m.vane(head, p-.021*Y, p+.016*Y, .013, d, GOLD, EDGE, BRASS, .4)
    for s in SIDES:
        # A loop at the ear carries a smaller pear-shaped sapphire.
        q = c+v(-.001, -.054, s*.078)
        hoop(m, head, q, X, Y, .026, .004, n=19)
        m.loft(head, GOLD, [(q-.073*Y, .004, .004), (q-.055*Y, .018, .011),
                            (q-.044*Y, .015, .009), (q-.023*Y, .005, .004)], 12, BRASS)
        m.oval(head, GLASS, q+v(0, -.052, s*.011), (.011, .017, .007), 8, CRYSTAL)
        # Repeated gold petals trace the upper and lower edges of the corslet.
        for j in range(8):
            t = j/7
            p = v(.19-.054*t*t, .759+.059*t*t, (.023+.129*t)*s)
            out = unit(X+s*t*Z)
            cord(m, spine, [p-.01*Y, p+.012*out, p+.031*Y+.022*s*Z, p+.059*Y+.03*s*Z],
                 [.003, .008, .006, .001], GOLD if j%2 else EDGE, BRASS, 7)
        for i in range(7):
            a = (i-3)*.361
            p = v(.113+.093*cos(a), .785+.031*sin(a), s*(.08+.076*sin(a)))
            m.oval(spine, GOLD, p, (.009, .01, .01), 10, BRASS)
        p = v(.184, .79, s*.09)
        for j in range(3):
            arc = [p+v(.025*cos(t), .05*sin(t)+.008*j, s*.079*cos(t)) for t in np.linspace(3.35, 6.37, 17)]
            cord(m, spine, arc, [.002+.004*sin(i*tau/32) for i in range(17)], GOLD, BRASS, 7)
        for i in range(8):
            t = i/7
            p = v(.136-.104*t, .883+.059*t, s*(.091*sin(t*tau/4)))
            m.oval(spine, GOLD, p, (.016, .017, .017), 8, BRASS)
            m.oval(spine, GLASS, p+.01*unit(X+t*s*Z), (.009, .01, .008), 7, CRYSTAL)
    for j in range(3):
        p = v(.173-.011*j, .748-.034*j)
        m.loft(spine, GOLD, [(p-.028*Y, .003, .004), (p, .016, .021), (p+.025*Y, .006, .004)],
               10, BRASS)
        m.oval(spine, ICE, p+.016*X, (.007, .018, .014), 7, CRYSTAL)


def drapery(m, spine, hem, coat, trim, mage):
    """Open cloak falling from the shoulder pins and lined in warm brocade."""
    n = 66
    rows = 36
    start = len(m.xyz)
    for k in range(rows):
        t = k/(rows-1)
        for j in range(n):
            angle = tau*(.157+.686*j/(n-1))
            ripple = sin(13*angle+3.42*t+.73*sin(5*angle-5*t))
            edge = abs(j*2/(n-1)-1)
            fold = .933+.06*ripple+.037*sin(21*angle-5*t)
            radius = .122+.176*t**1.19
            x = -.019+radius*fold*cos(angle)-.074*t+.073*edge**5
            z = (.212+.112*t)*fold*sin(angle)
            y = .903-(.772-.134*edge**4)*t+.046*sin(6*angle)*t**3
            p = v(x, y, z)
            bone = blend(spine, hem, min(1., t*1.52))
            dye = trim if j in (0, n-1, 2, n-3) or k in (rows-1, rows-3) else coat
            idx = m.point(bone, p, dye, CLOTH)
            m.colours[idx] *= .83+.21*ripple
        if k:
            for j in range(n-1):
                a = start+(k-1)*n+j
                m.tris.extend([(a, a+n, a+1), (a+1, a+n, a+n+1)])
    for s in SIDES:
        # The lapels curve in over the sternum before flaring to the belt.
        path = [v(.077, .904, s*.104), v(.147, .841, s*.127),
                v(.147, .774, s*.098), v(.104, .718, s*.074),
                v(.098, .638, s*.046), v(.124, .598, s*.02)]
        cord(m, spine, path, [.016, .029, .028, .023, .017, .011], INDIGO if mage else '302c36', CLOTH, 12)
        for d in SIDES:
            edge = [p+v(.016, 0, .016*d*s) for p in path]
            cord(m, spine, edge, [.003, .005, .006, .004, .004, .002], trim, BRASS if mage else 7, 7)
        if mage:
            # Falling ivory underskirt seen through the indigo panels.
            start = len(m.xyz)
            for i in range(24):
                t = i/23
                for j in range(15):
                    u = j/14
                    angle = .347+.333*u-.097*t
                    d = v(cos(angle), 0, sin(angle)*s)
                    r = .148+.159*t**1.52+.009*sin(u*12+t*4)
                    idx = m.point(hem, d*r+(.558-.447*t+.061*u*t)*Y,
                                  trim if j in (0, 1, 13, 14) or i in (21, 23) else 'cfc3aa', CLOTH)
                    m.colours[idx] *= .89+.19*sin(12*u+4*t)
                if i:
                    for j in range(14):
                        a = start+(i-1)*15+j
                        faces = [(a, a+15, a+1), (a+1, a+15, a+16)]
                        m.tris.extend(faces if s < 0 else [f[::-1] for f in faces])


def caster_arm(m, upper, fore, root, elbow, hand, skin, coat, trim, snow, queen, mage, wide):
    arm = unit(elbow-root)
    axis = unit(hand-elbow)
    if snow:
        # A rounded deltoid narrows to the inside of the elbow. The lower arm
        # broadens again over the flexors before drawing into the wrist.
        m.loft(upper, skin, [(root-.041*arm, .017, .022), (root-.027*arm, .036, .038),
                             (root, .047, .046), (root+.038*arm, .046, .044),
                             (root+.061*arm, .041, .041),
                             (root*.46+elbow*.54+.004*X, .041, .039),
                             (root*.19+elbow*.81, .033, .031),
                             (elbow, .031, .031), (elbow+.018*arm, .026, .027),
                             (elbow+.029*arm, .014, .016)], 23, FLESH, arm, Z, smooth=4)
        m.loft(fore, skin, [(elbow-.02*axis, .026, .027), (elbow, .032, .032),
                            (elbow+.045*axis, .036, .034), (elbow+.079*axis, .033, .033),
                            (hand-.051*axis, .023, .022), (hand-.017*axis, .019, .018),
                            (hand, .022, .019)], 24, CRYSTAL if queen else FLESH, axis, Z, smooth=5)
        for a, b, joint, radius in ((root, elbow, upper, .04), (elbow, hand, fore, .031)):
            d = unit(b-a)
            u = unit(np.cross(d, Z))
            w = np.cross(d, u)
            for j in range(11 if queen else 5):
                theta = tau*j/11
                path = []
                for t in np.linspace(.035, .891, 14):
                    rad = radius*(1.12-.33*t+.093*sin(5.43*t))
                    normal = u*cos(theta+1.91*t)+w*sin(theta+1.91*t)
                    path.append(a+t*(b-a)+rad*normal)
                cord(m, joint, path, [.001+.003*sin(i*tau/26) for i in range(14)],
                     ICE if queen else SNOW, CRYSTAL, 6)
                if queen:
                    q = path[5]
                    crystal(m, joint, path[10], q-.022*d+.016*unit(q-(a+.365*(b-a))), .008)
        return
    m.loft(upper, coat, [(root-arm*.065, .049, .051), (root, .082, .078),
                         (root+arm*.062, .089, .087), (.6*root+.4*elbow, .081, .079),
                         (elbow-.036*arm, .073, .076), (elbow, .076, .071),
                         (elbow+.042*arm, .069, .067)], 32, CLOTH, arm, Z, .092, smooth=5)
    m.loft(fore, skin, [(elbow-.018*axis, .035, .033), (elbow+.047*axis, .04, .041),
                        (hand-.057*axis, .029, .031), (hand, .024, .023)], 19, FLESH, axis, Z, smooth=4)
    if not wide:
        m.loft(fore, coat, [(elbow-.029*axis, .076, .077), (elbow+.01*axis, .082, .079),
                            (hand-.132*axis, .087, .083), (hand-.088*axis, .073, .078),
                            (hand-.067*axis, .046, .051, trim), (hand-.044*axis, .043, .048, coat),
                            (hand-.037*axis, .043, .047, trim)], 32, CLOTH, axis, Z, .1, smooth=4)
        return
    # Bell sleeves with the wrist in the upper part of the opening. The lower
    # edge hangs vertically even when the arm is outstretched at rest.
    n, rows = 56, 32
    across = unit(np.cross(axis, Y))
    fall = unit(np.cross(axis, across))
    start = len(m.xyz)
    for i in range(rows):
        t = i/(rows-1)
        p = elbow-.028*axis+t*(hand-elbow-.048*axis)
        for j in range(n):
            a = tau*j/n
            folds = .96+.057*sin(8*a+3*t)+.028*cos(13*a-t)
            d = across*(.074+.014*t)*cos(a)+fall*(.091+.031*t)*sin(a)
            hang = (.065+(.149 if mage else .097)*t)*(.5+.5*sin(a))
            q = p+folds*d-hang*Y
            q -= .077*axis*(.5+.5*sin(a))**2
            pattern = i in (rows-1, rows-2, rows-5) or i == rows-3 and j % 3 == 0
            idx = m.point(fore, q, trim if pattern else coat, CLOTH)
            m.colours[idx] *= .89+.18*sin(8*a+3*t)
        if i:
            m.join(start+n*(i-1), n)
    last = len(m.xyz)-n
    for i in range(3):
        for j in range(n):
            q = m.xyz[last+j]
            t = (i+1)/3
            m.point(fore, q-.007*axis-.022*t*axis+t*.09*(hand-q),
                    'b69e73' if mage else '28202a', CLOTH)
        m.join(last+n*i, n)
    if mage:
        for i in range(14):
            a = last+4*i
            p = m.xyz[a]
            d = unit(p-(hand-.053*axis-.084*Y))
            cord(m, fore, [p, p-.011*axis+.007*d, p-.023*axis+.009*d],
                 [.0028, .0041, .001], GOLD, BRASS)


def snow_bodice(m, spine, queen):
    # Trace the same diagonal working from the shoulder to the opposite hip.
    for s in SIDES:
        for i in range(14):
            a = i/13
            path = []
            for t in np.linspace(0, 1, 19):
                theta = (.3+1.31*a)*(1-t)-.66*t+.13*sin(t*tau)
                y = .884-.276*t+.048*(a-.5)
                radius = .086+.046*np.exp(-((y-.813)/.056)**2)+.026*np.exp(-((y-.602)/.048)**2)
                path.append(v(.009+radius*cos(theta), y, radius*sin(theta)*s))
            cord(m, spine, path, [.003+.009*sin(i*tau/36) for i in range(19)],
                 ('87a9d2', 'c5d6e8', ICE if queen else SNOW)[i%3], CRYSTAL, 8, .71)
    for j in range(16):
        a = j*tau/16
        d = v(cos(a), 0, sin(a))
        p = v(.011, .653)+d*.091
        q = p-.133*Y+d*.069-.065*np.cross(d, Y)
        crystal(m, spine, p, q, .019, snow=not queen)
