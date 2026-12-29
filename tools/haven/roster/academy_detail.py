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


def anatomy(m):
    """Fit the costume, skull and neckline together without moving any pivots."""
    m.round_lofts()
    xyz = np.asarray(m.xyz)
    paint = np.asarray(m.colours)
    x, y, z = xyz.T
    names = np.array([j[0].split('_')[0] for j in m.joints])
    bone = names[np.asarray(m.bones)[:, 0]]
    finish = np.array([f[0] for f in m.finish])
    head = (bone == 'Skull') | (bone == 'Plume')
    mortal = m.name in ('sorcerer', 'mage')
    snow = m.name in ('enchantress', 'snow-maiden')
    royal = m.name == 'djinn-sultan'
    size = 1. if mortal or snow else 1.16 if royal else 1.36
    pivot = v(.035, 1.043+.045*(size-1))
    # Each portrait looks above the horizon. Rotate the cranium about the ear,
    # including hair roots, circlets and earrings, with a much smaller lift on
    # the heavy wind spirit. Keep the existing eye height relative to the staff.
    tilt = {'sorcerer': .193, 'mage': .129, 'djinn': .164, 'djinn-sultan': .17,
            'enchantress': .124, 'snow-maiden': .145}[m.name]
    profile = xyz[head]-pivot
    profile *= (.91, .973, .93) if mortal else (.934, .992, .986) if snow else (.96, 1., .972)
    profile[:, :2] = profile[:, :2] @ np.array([[cos(tilt), sin(tilt)], [-sin(tilt), cos(tilt)]])
    xyz[head] = profile+pivot+v(.004, .011 if mortal else -.006 if snow else .008)

    if mortal or snow:
        # A long V from the rib cage to the sash continues into the drape.
        # The mage keeps his heavier build. Leave the hands, staff and orb fixed.
        robe = np.isin(bone, ('Body', 'Spine', 'Mantle'))
        waist = np.exp(-((y[robe]-.591)/.185)**2)
        trim = .096 if m.name == 'mage' else .143 if mortal else .055
        x[robe] *= 1-trim*waist
        z[robe] *= 1-trim*waist
        if m.name == 'sorcerer':
            # The relaxed hand rests outside the widening skirt. Carry the
            # offset up into the right sleeve and fade out before the elbow.
            right = np.isin(np.asarray(m.bones)[:,0],
                            [i for i,j in enumerate(m.joints) if j[0] in ('Grip_R','Forearm_R')])
            z[right] += .059*np.clip((.615-y[right])/.183,0.,1.)
        if mortal:
            collar = robe & (finish == FUR) & (y > .625)
            # Stack the fur along the shoulder slope, exposing the embroidered
            # stole and sternum. Break up the old straight fringe.
            z[collar] *= .876
            x[collar] *= .91
            fringe = np.clip((.947-y[collar])/.228, 0, 1)
            y[collar] += fringe*(.056+.012*np.sin(104*z[collar]))
            paint[collar] *= (.79, .84, .93)
        else:
            # Lengthen the apparent leg line and draw out the train.
            back = robe & (x < 0)
            x[back] *= 1+.17*np.clip(1-y[back]/.625, 0, 1)
    else:
        # A softer taper below the ribs. Draw the vortex out from the waist
        # into a much less squat silhouette, preserving its grounded tip.
        abdominal = (bone == 'Spine') | (bone == 'Body')
        taper = 1-(.134 if royal else .091)*np.exp(-((y[abdominal]-.565)/.139)**2)
        x[abdominal] *= taper
        z[abdominal] *= taper
        mist = finish == CLOUD
        x[mist] *= .92
        z[mist] *= .91
        y[mist] -= .046*np.sin(np.pi*np.clip(y[mist]/.56, 0, 1))
    m.xyz = list(xyz)
    m.colours = list(paint)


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
            m.point(bone, p+wall*(out*cos(b)-normal*sin(b)), dye, finish)
        if j:
            m.join(start+(j-1)*sides, sides)
    end = start+(n-1)*sides
    for j in range(sides):
        k = (j+1) % sides
        m.tris.extend([(end+j, end+k, start+j), (end+k, start+k, start+j)])


def eye_shape(name, woman, bald):
    mage = name == 'mage'
    slope = 1.21 if woman else 1.38 if bald else .52 if mage else .86
    aperture = 2.22 if woman else 1.98 if bald else 2.04 if mage else 2.1
    centre = 20.3 if woman else 20.8
    radius = 8.86 if woman else 8.21
    return slope, aperture, centre, radius


def portrait_eye(m, head, point, feature, deep, woman, frost, bald, s):
    """A corneal patch trimmed by upper and lower lids, with the iris in the
    same surface. Its edges roll back into the socket at both canthi.
    """
    mage = m.name == 'mage'
    human = mage or m.name == 'sorcerer'
    almond, aperture, centre, side = eye_shape(m.name, woman, bald)
    glint = .47*s
    def contour(u, t):
        arch = max(0., 1-u*u)**.73
        lid = (.26+.07*u+(.28 if mage else 0))*arch
        x = 57.65-3.54*u-2.67*u*u+.94*arch*(1-t*t)
        y = 5.86+almond*u+arch*aperture*t+lid
        return x, y, centre+side*u
    white = colour('786459' if human else '829cc3' if frost else '60647c')
    iris = colour('638091' if mage else '674028' if human else '93dffa' if frost else '546484')
    pupil = colour('c5f8ff' if frost else '161418')
    limbal = colour('45819e' if frost else '292127')
    start = len(m.xyz)
    n = 43
    for k in range(17):
        t = 1-k/8
        for i,u in enumerate(np.linspace(-.997, .997, n)):
            x, y, z = contour(u, t)
            d = np.hypot(z-centre+.34, y-6.89)
            value = white if d > 3.87 else limbal if d > 3.34 else iris if d > 1.81 else pupil
            value = value*(.83-.25*t-.36*u*u)
            if (z-centre+1.25+glint)**2+(y-7.42)**2 < .54:
                value = colour('f7f5ea')
            m.point(head, point(x,y,z), value, LIGHT if frost else FLESH)
            if i and k:
                a = start+(k-1)*n+i-1
                b, d = (a+1, a+n) if s == 1 else (a+n, a+1)
                m.tris.extend([(a,b,d), (b,a+n+1,d)])
    for direction in (1,-1):
        rim, width = [], []
        for u in np.linspace(-1.,1.,21):
            x, y, z = contour(u, direction)
            rim.append((x+.14, y, z))
            width.append(.36+(1-u*u)**.55)
        feature(rim, np.array(width)*(.58 if direction == 1 else .24), deep)
    if woman:
        for i in range(10):
            u = .07+.084*i
            x,y,z = contour(u,1)
            feature([(x,y,z),(x+.83,y+.34,z+.69),(x+1.13,y+1.56,z+1.44+.07*i)],
                    [.22,.21,.103],deep,FUR,5)


def neckline(m, head, c, size, skin, woman):
    """Vary the throat section between the clavicles, larynx and jaw.
    Blend into the existing skull joint past the centre of neck rotation.
    """
    _, spine, pivot = m.joints[head]
    top = c[1]-.016*size
    radius = (.031 if woman else .038)*size
    start = len(m.xyz)
    n = 48
    for k,t in enumerate(np.linspace(0, 1, 25)):
        y = .875+(top-.875)*t
        u = np.clip((y-pivot[1]+.015)/.054, 0., 1.)
        joint = blend(spine, head, u*u*(3-2*u))
        p = v(.003+.016*t*t, y)
        for j in range(n):
            theta = tau*j/n
            d = v(cos(theta),0,-sin(theta))
            angle = abs(theta if theta < tau/2 else theta-tau)
            muscle = np.exp(-((angle-.13-1.68*t)/.19)**2-((t-.512)/.39)**2)
            throat = np.exp(-(angle/.264)**2-((t-.57)/.106)**2)
            r = radius*(1+1.22*(1-t)**4+.16*t**3+.081*muscle+(.053 if woman else .116)*throat)
            q = p+r*d
            q[2] *= 1+.51*(1-t)**4
            idx = m.point(joint,q,skin,FLESH)
            m.colours[idx] *= .93-.34*t*t+.115*muscle
        if k:
            m.join(start+n*(k-1), n)
    end = len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(start,start+i+1,start+i),(end,end+i,end+i+1)])


def face(m, head, c, skin, hair, woman, size, bald):
    """One surface from the jaw to the crown, with an inset orbital socket.

    The centreline follows the nasal bridge, tip, philtrum, lips and chin.
    Each horizontal profile gives forward distance at the bridge, under the
    inner and outer eye, cheek and tragus, then width and rear skull depth.
    """
    human = m.name in ('mage', 'sorcerer')
    frost = m.name in ('snow-maiden', 'enchantress')
    neckline(m, head, c, size, skin, woman)
    scale = size*.001
    lip, deep = (
        ('995f52', '552d25') if human else
        ('7a8aa8', '34446e') if frost else
        ('53576c', '232433') if bald else
        ('4b427c', '141432'))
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
    for h, bridge, inner, eye, cheek, side, width, back in rings:
        taper = min(1., max(0., (-h-15)/49))
        taper = taper*taper*(3-2*taper)
        if woman:
            width *= .977-.195*taper
            bridge -= 4 if -29 <= h <= -16 else 1
        else:
            width *= 1-(.028 if bald else .091)*taper
        if m.name == 'mage' and -29 <= h <= -16:
            bridge += 3
        profile = [(bridge, 0), (bridge*.74+inner*.26, .081), (inner, .18),
                   (.58*inner+.42*eye, .299), (eye, .45),
                   (.55*eye+.45*cheek+1.1, .61), (cheek, .75),
                   (.68*cheek+.32*side+3, .88), (.32*cheek+.68*side+2, .968),
                   (side, 1), (.29*back, .975), (.54*back, .88), (.72*back, .74),
                   (.85*back, .57), (.94*back, .39), (.985*back, .19), (back, 0)]
        for j in range(-16, 16):
            x, t = profile[abs(j)]
            z = width*t
            y = h+.125*x+taper*(11.7*t*t+max(0., 18-x)*.23)
            shade = skin
            if -44 <= h <= -38 and abs(j) < 4:
                shade = lip
            elif h == -29 and abs(j) < 3 or -5 <= h <= 5 and 2 <= abs(j) <= 6:
                shade = deep
            rgb = colour(shade)
            if human and shade == skin:
                rgb *= 1-taper*np.array([.31, .33, .29])
            if abs(j) >= 10:
                rgb *= .85
            if shade == deep:
                rgb = rgb*.51+colour(skin)*.49
            net.append([x, y, z if j < 0 else -z, *rgb])
    # Interpolate pigments and positions together, without splitting the nose seam.
    rows = np.array(net).reshape(-1, count, 6)
    rows = smooth_samples(rows, 4)
    rows = smooth_samples(rows.transpose(1, 0, 2), 5, True).transpose(1, 0, 2)
    # A lip or nose station should not travel as a horizontal contour around
    # the whole head. Blend into long, uninterrupted planes at the masseter,
    # temple and underside of the jaw while keeping the centre profile crisp.
    along = np.arange(len(rows))
    for spread, strength in ((1.38, 1.), (5.2, np.clip((55-rows[:, :, 0])/17, 0., 1.)[:, :, None])):
        gaussian = np.exp(-.5*((along[:, None]-along[None, :])/spread)**2)
        gaussian /= gaussian.sum(axis=1, keepdims=True)
        soft = (gaussian@rows.reshape(len(rows), -1)).reshape(rows.shape)
        rows += (soft-rows)*strength
    # Shape the cheekbone, nasolabial plane, lower lip, chin and under-eye pad
    # directly in the facial surface. Keep their transitions broad and soft.
    x, y, z = rows[:, :, :3].transpose(2, 0, 1)
    side = abs(z)
    front = np.clip((x-8)/31, 0, 1)
    def relief(h, radius, width, distance):
        return front*np.exp(-((y-h)/radius)**2-((side-width)/distance)**2)
    older = m.name == 'mage'
    cheek = relief(-8, 8, 31, 12)
    hollow = relief(-23, 14, 33, 11)
    bag = relief(-.6, 3.2, 21, 10)
    furrow = relief(-26, 12, 16-.61*(y+25), 2.25)
    philtrum = relief(-24, 4.5, 0, 2.15)
    chin = relief(-51, 8.5, 0, 15)
    mouth_y = -32-(.011 if bald else .002 if woman else .005)*side*side+.51*np.sin(z*.18)
    seam = relief(mouth_y, 1.03, 0, 16)
    lower = relief(mouth_y-2.61, 2.33, 0, 12)
    bow = relief(mouth_y+2.68, 1.65, 5, 7.1)
    x += 1.29*cheek-(3.69 if older or bald else 1.96)*hollow+1.36*bag
    x -= (2.43 if older else .94)*furrow+.93*philtrum
    x += (3.8 if bald else 2.65 if human else 1.61)*chin+1.35*bow+2.28*lower-1.14*seam
    x -= 1.18*relief(-51,4,0,2.77) if human or bald else 0
    # Form the lids from the orbital surface itself. Recess each cornea under
    # a hooded upper lid and blend the lower edge directly into the cheek.
    slope, aperture, centre, radius = eye_shape(m.name,woman,bald)
    u = (side-centre)/radius
    arch = np.maximum(0., 1-u*u)**.73
    level = 5.86+slope*u+(.26+.07*u+(.28 if older else 0))*arch
    margin = abs(y-level)-aperture*arch
    canopy = 57.65-3.54*u-2.67*u*u
    lid = np.exp(-((margin-1.45)/1.44)**2)
    orbit = front*np.exp(-(np.maximum(abs(u)-.92,0)/.42)**2-(np.maximum(margin-1,0)/4.3)**2)
    x += orbit*(canopy-.67+1.67*lid-x)
    # Round the alar cartilage into the cheek. The dark recess underneath
    # belongs to the same skin, avoiding a pair of angular nostril blocks.
    alar = relief(-16.46, 3.61, 8.53, 3.66)
    nostril = relief(-19.1, 1.18, 7.3, 2.46)
    x += 3.53*alar-1.32*nostril
    # The djinn's deep superciliary arch and the human's narrower aquiline
    # nose break the silhouette differently, even in a strict side view.
    browline = 12.35+.19*(side-19)+1.2*np.sin(z*.18)
    browridge = relief(browline,5.63,18,14.4)
    if human or bald:
        x += (4.15 if bald else 2.68)*browridge*np.clip((margin-.23)/3.18,0,1)
        x += (2.31 if bald else 1.33)*relief(-39,12,32,12)
        x += (2 if older else 1.12)*relief(-15,8.6,0,5.83)
        x -= 1.48*relief(14,7,5-.22*(y-12),1.68)
    else:
        x += 1.14*browridge+.96*lower+.54*bow
        x -= (2.11 if frost else 1.14)*relief(-15,10,0,7.2)
        x += .86*relief(-24,10,31,9)
    if older or bald:
        for j in range(3):
            crease = relief(23+j*4.8+.003*z*z, 1.08, 0, 25)
            x -= .85*crease
            rows[:, :, 3:] *= (1-.21*crease)[:, :, None]
    pigment = 1+.045*cheek-.12*hollow-.1*bag-.23*furrow-.09*philtrum-.71*seam+.22*lower
    pigment += .14*lid*orbit-.81*nostril
    pigment -= (.26 if bald else .19)*relief(9.4+.12*(side-20),4.6,20,13)
    pigment -= .42*relief(mouth_y,2.5,17,2.38)
    pigment += .157*relief(-49,6.8,5,11)
    if older or bald:
        crease = relief(-1+.021*(side-22)**2, 1.1, 23, 10)
        x -= .94*crease
        pigment -= .32*crease
    rows[:, :, 3:] *= pigment[:, :, None]
    if human:
        # A cool five-o'clock shadow tapers into the sideburns and upper lip.
        whisker = front*np.clip((-.56*y+.29*side-17)/10,0,1)
        whisker += .51*relief(-26,3.8,10,10)
        whisker *= 1-.97*relief(mouth_y,5,0,21)
        grain = np.sin(33*x+71*y-161*z)*np.cos(31.3*y+36.2*z)
        rows[:, :, 3:] *= 1-whisker[:, :, None]*(np.array([.482,.327,.167])+.2*grain[:,:,None])
        rows[:, :, 3:] *= 1+relief(-11,9,29,17)[:,:,None]*np.array([.11,-.097,-.135])
    else:
        rows[:, :, 3:] *= 1+lower[:,:,None]*np.array([.13,.076,.24])
    # Let the outer ends of the brows follow the temple toward the hairline.
    # Projecting pigment onto the orbital ridge keeps it continuous in profile.
    brow = colour('47312a' if human else '526d8b' if frost else '353445' if bald else hair)
    span = (side-8)/31
    height = (14.6+3.48*np.sin(span*2.85)+1.4*span if woman else
              (10.72 if bald else 11.83)+2.21*np.sin(span*2.85)+4.47*span+.67*np.sin(.07*z))
    arch = np.maximum(0., np.sin(np.pi*np.clip(span,0,1)))**.39
    depth = (.33+arch*(1.46 if woman else 2.82))*(1.25-.77*span)
    cover = front*arch*np.exp(-((y-height)/np.maximum(.05,depth))**4)
    x += .81*cover
    rows[:, :, 3:] += cover[:, :, None]*(brow-rows[:, :, 3:])
    count = rows.shape[1]
    start = len(m.xyz)
    for k, row in enumerate(rows):
        for sample in row:
            m.point(head, c+scale*sample[:3], np.clip(sample[3:], 0, 1), FLESH)
        if k:
            m.join(start+count*(k-1), count)
    last = len(m.xyz)-count
    under = m.point(head, c+scale*v(14,-55), skin, FLESH)
    crown = m.point(head, c+scale*v(-8,74), skin, FLESH)
    for i in range(count):
        j = (i+1)%count
        m.tris.extend([(under, start+j, start+i), (crown, last+i, last+j)])

    for s in SIDES:
        def point(x, y, z):
            return c+scale*v(x, y, z*s)
        def feature(points, widths, paint, finish=FLESH, n=6):
            cord(m, head, [point(*p) for p in points], np.array(widths)*scale, paint, finish, n)
        portrait_eye(m, head, point, feature, deep, woman, frost, bald, s)
        # The earlobe flares into a helix and the antihelix returns around the concha.
        m.loft(head, skin, [(point(2,-24,49), 3*scale,3*scale),
                            (point(2,-19,52), 6*scale,4*scale),
                            (point(0,-8,52), 9*scale,5*scale),
                            (point(-2,3,53), 10*scale,5*scale),
                            (point(-3,9,52), 5*scale,3*scale)], 16,FLESH,smooth=3)
        feature([(1,-13,56), (3,-8,56), (1,-4,57), (-4,1,57)],
                [1.5, 3.2, 2.8, 1.], deep)
        feature([(6,-14,54), (8,-2,56), (6,5,57), (-3,8,57), (-9,4,56),
                 (-9,-5,56), (-4,-18,55), (0,-23,52)],
                [1.,2.,2.3,2.4,2.5,2.3,2.1,1.8],skin,n=8)
        feature([(-2,-18,55), (-3,-10,57), (-4,-6,57), (-3,1,57), (1,3,56)],
                [1.,1.4,1.7,1.5,1.],skin)
        feature([(5,-6,55), (6,-9,57), (5,-11,57), (3,-14,54)],
                [1.,2.1,1.8,1.],skin)
    if bald:
        return
    m.loft(head, hair, [(c+size*v(-.046, -.037), .021*size, .035*size),
                        (c+size*v(-.034, .013), .044*size, .055*size),
                        (c+size*v(-.015, .048), .073*size, .058*size),
                        (c+size*v(-.018, .074), .057*size, .047*size),
                        (c+size*v(-.021, .084), .026*size, .025*size)], 32, FUR, smooth=4)
    grey = m.name == 'mage'
    highlights = 'e6f4ff' if frost else 'bab6b1' if grey else '704837' if human else '54405b'
    # Part the hair off centre, sweeping each temple back into its own wave.
    for j in range(-20,21):
        t = j/20
        a = abs(t)
        wave = sin(1.7*j)
        root = c+size*v(.059-.047*a*a, .039-.024*a**3+.003*wave, .054*t)
        path = [root, root+size*v(.001+.004*wave,.023,.009*t-.004),
                c+size*v(.012,.085-.034*a*a+.008*wave,.068*t+.007*cos(j)),
                c+size*v(-.039,.086-.037*a*a+.006*sin(j),.068*t),
                c+size*v(-.069,.055-.042*a*a,.058*t),
                c+size*v(-.087,.024+.018*wave,.046*t)]
        tress(m,head,path,size*np.array([.002,.007,.009,.009,.006,.0005]),
              hair,highlights,j)
    if grey:
        beard(m,head,c)


def tress(m,bone,path,radii,base,light,seed):
    """Tapered lock with alternating highlights running along the fibres."""
    path = smooth_samples(np.asarray(path),3)
    radii = np.maximum(.00032,smooth_samples(np.asarray(radii),3))
    start = len(m.xyz)
    cord(m,bone,path,radii,base,FUR,10,.72)
    low, high = colour(base),colour(light)
    for k in range(len(path)):
        t = k/(len(path)-1)
        for j in range(10):
            i = start+k*10+j
            strand = .35+.21*sin(seed+3*j)+.14*sin(2*seed+9*t+j)
            m.colours[i] = ((1-strand)*low+strand*high)*(.62+.37*sin(t*2.7)+.12*sin(j*4+seed))
    if seed%2:
        # A fine wisp follows the lock, separating slightly towards its end.
        ribbon = [m.xyz[start+10*k+seed%10]+v(.001,.002,.001)*sin(seed+4*k/len(path))
                  for k in range(len(path))]
        cord(m,bone,ribbon,.17*radii+.00012,light,FUR,5)


def beard(m,head,c):
    """The white beard follows the jaw, then divides into wind-swept curls."""
    for s in SIDES:
        for i in range(16):
            t = i/15
            a = 1.42*t
            ca, sa = cos(a), s*sin(a)
            def p(x,y,z):
                return c+v(x,y,s*z)
            x = .064*ca
            z = .043*abs(sa)
            root = p(x-.004,-.043+.032*t*t,z)
            curl = .007*sin(i*3.9+s)
            path = [root,p(x+.003,-.052+.035*t*t,z+.005),
                    p(x+.014,-.072+.035*t*t,z+.009),
                    p(x+.018+curl,-.091+.029*t*t,z+.002),
                    p(x+.004,-.116+.044*t*t,z+.004+curl),
                    p(x+.015+curl,-.13+.054*t*t+curl,z-.004)]
            tress(m,head,path,[.004,.008,.009,.006,.004,.00045],
                  '766f6d' if i%3 else '9f9b97','ddd9cb',s*(i+1))
        for i in range(8):
            f = i/7
            tress(m,head,[p(.063,-.022,.001+.004*f),p(.07,-.024-.008*f,.009),
                          p(.071,-.03-.011*f,.019),p(.065,-.042-.007*f,.028),
                          p(.07,-.057+.008*f,.036),p(.076,-.063+.008*f,.034)],
                  [.0019,.0042,.004,.003,.0019,.00032],'8d867d','d1c9b9',s*i)


def digit(m,wrist,line,skin,nail,radius,back):
    """Metacarpal, two knuckles and a tapered fingertip with a curved nail."""
    root, base, joint, last, tip = line
    u = unit(tip-last)
    dorsal = unit(back-u*np.dot(u,back))
    points = [root, (root+base)/2, base, base*.7+joint*.3,
              base*.28+joint*.72, joint, joint*.52+last*.48,
              last, last*.57+tip*.43, tip, tip+u*radius*.42]
    widths = np.array([1.13,1.04,1.03,.916,.826,.914,.728,.773,.689,.536,.29])
    points = smooth_samples(np.asarray(points),2)
    widths = smooth_samples(widths,2)*radius
    start = len(m.xyz)
    cord(m,wrist,points,widths,skin,FLESH,11,.935)
    for k in (3,9,13):
        for j in range(11):
            idx = start+11*k+j
            m.colours[idx] *= .83
    # The nail follows the fingertip. Recess both lateral edges in the skin.
    m.loft(wrist,nail,[(last+radius*.59*dorsal,.28*radius,.092*radius),
                       (last*.69+tip*.31+radius*.634*dorsal,.482*radius,.095*radius),
                       (last*.18+tip*.82+radius*.566*dorsal,.456*radius,.098*radius),
                       (tip+radius*.459*dorsal,.287*radius,.082*radius)],
           12,FLESH,u,unit(np.cross(u,dorsal)),smooth=2)


def hand(m, wrist, p, skin, forward, s, scale, hold):
    """Opposed thumb and three phalanges. Wrap the inner hand around the relic."""
    snow = m.name in ('snow-maiden', 'enchantress')
    queen = m.name == 'enchantress'
    nail = ICE if snow else 'dda789' if scale == 1 else '9fa4bf' if scale > 1.7 else '95b8ef'
    spirit = scale > 1
    if hold:
        axis = unit(v(-.358, 1)) if queen else Y
        normal = unit(np.cross(axis, Z))
        m.loft(wrist,skin,[(p+axis*y-normal*x,r,w) for y,x,r,w in
                            [(-.036,.019,.012,.014),(-.029,.021,.017,.024),
                             (-.013,.024,.021,.027),(.009,.025,.02,.027),
                             (.023,.023,.018,.024),(.032,.023,.013,.017)]],
               22,FLESH,axis,normal,smooth=4)
        for i in range(4):
            q = p+axis*(.025-.0165*i)
            breadth = 1-.024*i
            line = [q+normal*x+Z*z*breadth+axis*(.0012*(1-i)*k) for k,(x,z) in
                    enumerate([(-.031,.014),(-.012,.025),(.013,.023),(.023,.002),
                               (.014-.002*i,-.018)])]
            digit(m,wrist,line,skin,nail,(.0091,.0094,.0089,.0081)[i],normal)
            cord(m,wrist,[q-normal*.037,q-normal*.031+Z*.018,line[1]],
                 [.0021,.0032,.0027],skin,FLESH,7)
        digit(m,wrist,[p+axis*y+normal*x+Z*z for x,y,z in
                       [(-.029,.012,-.011),(-.019,.025,-.022),(.004,.033,-.022),
                        (.022,.024,-.014),(.029,.01,.004)]],skin,nail,.0115,normal+axis)
        return
    along = unit(forward)
    across = unit(np.cross(along, Y if abs(along[1]) < .86 else X))
    palm = unit(np.cross(across, along))
    relaxed = not spirit and s>0
    if relaxed:
        # A resting hand hangs palm inward, fingers bending towards the robe.
        across,palm = palm,across
    scale *= .91 if spirit else .945 if snow else 1.
    def pos(t,w,h):
        return p+scale*(along*t+across*w+palm*h)
    m.loft(wrist,skin,[(pos(x,0,y),scale*w,scale*d)
                        for x,y,w,d in [(-.036,0,.019,.014),(-.025,0,.023,.017),
                                        (-.006,.002,.031,.018),(.012,.002,.034,.014),
                                        (.023,.001,.031,.011),(.034,.001,.021,.007)]],
           24,FLESH,along,across,smooth=4)
    for j in range(4):
        # The index lies beside the thumb. Shorten and curl the outer fingers
        # and fan the hand away from the little finger supporting the spell.
        i = (1.5-j)*s
        w = i*.015
        length = (.946,1.,.92,.767)[j]
        curl = ((.85,.78,.96,1.28) if relaxed else (1.17,.92,.78,1.01))[j]
        spread = .001 if relaxed else .0067 if spirit or snow else .0043
        a = pos(.011,w*.88,0)
        b = pos(.023+.004*length,w,.001)
        d = pos(.027+.024*length,w+spread*i,.004*curl)
        e = pos(.027+(.038 if spirit else .044)*length,w+spread*i*1.72,
                (.022 if spirit else .014 if relaxed else .009)*curl)
        f = e+scale*length*(along*(-.004 if spirit else .013)+palm*(.019 if spirit else .013)*curl
                            +across*.001*i)
        digit(m,wrist,[a,b,d,e,f],skin,nail,(.0082,.0086,.0079,.0069)[j]*scale,
              along*.89-palm*.38)
        cord(m,wrist,[pos(-.028,w*.48,-.012),pos(-.009,w*.59,-.014),
                      pos(.007,w*.81,-.012),b-.007*scale*palm],
             np.array([.0013,.0023,.0027,.001])*scale,skin,FLESH,7)
        if snow:
            m.spike(wrist,ICE,f,f+unit(f-e)*.012,.0037,CRYSTAL)
    # Thenar pad and thumb arise behind the base of the index finger.
    reach = 1.23 if spirit else .67 if relaxed else 1.
    thumb = [pos(-.022,.011*s,.002),pos(-.009,.022*s,.011),
             pos(.003,.034*s,.02*reach),pos(.021,.043*s,.028*reach),
             pos(.037,.045*s,.032*reach)]
    cord(m,wrist,[thumb[0],thumb[1],thumb[2]],[.012*scale,.014*scale,.01*scale],skin,FLESH,16)
    digit(m,wrist,thumb,skin,nail,.0106*scale,s*across)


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
        # Refracting ribs run from the tang to the fine edge. Smaller frost
        # branches connect adjacent ribs and disappear at the blade bevel.
        profile = smooth_samples(np.array(outline),5)
        for side in SIDES:
            for u in (-.62,0,.62):
                line = [p+v(x+w*u,y,side*min(.018,.53*w)*(1-.61*abs(u)))
                        for x,y,w in profile]
                cord(m,wrist,line,[.0018]*len(line),SNOW if u==0 else ICE,CRYSTAL,5)
            for x,y,w in profile[8:34:3]:
                for j in SIDES:
                    root = p+v(x,y,side*.018)
                    tip = p+v(x+j*w*.81,y+.02,side*.009)
                    cord(m,wrist,[root,.5*(root+tip)+.006*Y,tip],
                         [.0019,.0015,.0004],ICE,CRYSTAL,5)
        for k in range(8):
            a = tau*k/8
            normal = cos(a)*cross+sin(a)*Z
            crystal(m,wrist,p-.078*d+.011*normal,p+.052*d+.04*normal,.009)
        for i in range(4):
            root = p+v(-.026-.01*i, .023+.04*i)
            m.spike(wrist, ICE, root, root+v(.067+.013*(i % 2), .061), .018, CRYSTAL, 7)
        m.loft(wrist,GLASS,[(base+d*t,r,r,tint) for t,r,tint in
               ((-.004,.001,SNOW),(.057,.018,ICE),(.072,.019,GLASS),(.116,.013,ICE))],
               12,CRYSTAL,d,Z)
    else:
        # Eight chased flutes rise through the walnut shaft to the brass
        # socket. Incised helical bands and a weighted spike finish the foot.
        for j in range(8):
            line = []
            for t in np.linspace(.035,.954,29):
                angle = tau*j/8+.74*sin(t*6.28)+2*t
                line.append(base+(p-base)*t+(.014-.002*t)*(cos(angle)*cross+sin(angle)*Z))
            cord(m,wrist,line,[.0015]*29,'975c29' if j%2 else GOLD,BRASS,5)
        m.loft(wrist,BRONZE,[(base+d*t,r,r,tint) for t,r,tint in
               ((-.004,.001,GOLD),(.031,.017,BRONZE),(.041,.018,EDGE),(.05,.013,GOLD))],
               12,BRASS,d,Z)
        for t in (.059, .213, .581, .874, .962):
            q = base+(p-base)*t
            m.loft(wrist, BRONZE, [(q-.029*Y, .018, .018), (q-.02*Y, .024, .024, GOLD),
                                   (q-.014*Y, .025, .025, EDGE), (q+.012*Y, .018, .018),
                                   (q+.019*Y, .023, .023, GOLD)], 9, BRASS)
        m.loft(wrist, GOLD, [(p-.065*Y, .021, .021), (p-.012*Y, .026, .026, BRONZE),
                             (p+.005*Y, .048, .048), (p+.017*Y, .039, .039, EDGE)], 12, BRASS)
        centre = p+.111*Y
        # Three canted brass meridians, the polar axle and its turning handles.
        hoop(m,wrist,centre,Y,unit(X-Z),.097,.007,n=48)
        hoop(m,wrist,centre,unit(Y+.6*Z),X,.081,.005,n=36)
        hoop(m,wrist,centre,unit(Z+.33*Y),X,.067,.004,n=32)
        hoop(m,wrist,centre,unit(Z-.26*Y),X,.092,.006,n=42)
        for k in range(18):
            a = tau*k/18
            radial = Y*cos(a)+unit(X-Z)*sin(a)
            m.tube(wrist,EDGE,centre+.091*radial,centre+.104*radial,
                   .004,.002,6,BRASS)
        axle = unit(X-Z+.22*Y)
        m.tube(wrist, GOLD, centre-.119*axle, centre+.119*axle, .005, n=7, finish=BRASS)
        for s in SIDES:
            m.oval(wrist, GOLD, centre+.12*s*axle, (.014, .018, .014), 7, BRASS)
        m.oval(wrist,GOLD,centre,(.042,.043,.042),16,BRASS)
        hoop(m,wrist,centre,X,Z,.043,.003,EDGE,BRASS,n=30)
        m.sun(wrist, centre+.103*Y, unit(X+Z), .024)


def hair_locks(m, head, plume, c, hair, snow, mage):
    human = not snow
    # Uneven temple locks bridge the hairline and the plume. The young caster
    # has a broken fringe over the brow, the elder wears his swept away.
    for s in SIDES:
        for i in range(10):
            t = i/9
            phase = 1.7*i+.83*s
            root = c+v(.029-.076*t,.05-.012*t,.045*s)
            path = [root]
            for f in np.linspace(.13,1.,7):
                wave = .009*sin(phase+f*10)
                point = root+v(.005*sin(f*6+phase)-.042*t*f+wave,
                                -(.101+.049*t)*f+.01*sin(4*f+phase)*f,
                                (.022+.007*sin(f*9+phase))*s)
                if snow:
                    point += v(-.189*f*f,.059*sin(f*3.1+phase)*f+.066*f,.031*s*f)
                path.append(point)
            light = SNOW if snow else 'cac7bc' if mage else '6b4839'
            tress(m,plume,path,[.002,.007,.009,.009,.008,.006,.003,.00047],hair,light,i*s)
    if m.name == 'sorcerer':
        for i in range(14):
            a = (i-5)/9
            q = .006*sin(i*1.41)
            path = [c+v(.003,.074,.028*a),
                    c+v(.033,.081+q,.041*a-.011),
                    c+v(.059,.065+q,.049*a-.014),
                    c+v(.067-.018*a*a,.046,.048*a),
                    c+v(.064-.021*a*a,.036+.006*sin(i),.047*a+.01),
                    c+v(.067-.028*a*a,.026+q,.052*a+.015)]
            tress(m,plume,path,[.003,.009,.009,.007,.003,.00047],hair,'75523d',i)
    for i in range(-13, 14):
        s = 1 if i >= 0 else -1
        a = i/13
        root = c+v(.049-.06*abs(a), .056-.032*a*a, .059*a)
        if human:
            end = c+v(-.093+.047*a*a, -.033-.042*abs(a), .063*a)
            path = [root, root+v(-.019, .021, .011*a), c+v(-.045, .072-.031*a*a, .07*a),
                    c+v(-.079, .044-.033*a*a, .056*a), end+v(-.017, .025, .009*a), end]
            colour = 'b7afa9' if mage else '553d32'
            wave = v(.003*sin(i), .004*sin(3*i), .007*cos(i))
            path = [point+wave*sin(k*1.72+i) for k,point in enumerate(path)]
            cord(m, plume, path, [.003, .008, .013, .013, .009, .0011],
                 [hair, colour, hair, colour, hair, hair], FUR, 8)
            cord(m, plume, [point+v(.002, .008, .005*s) for point in path],
                 [.001, .0028, .004, .003, .002, .0006], colour, FUR, 5)
        else:
            # Fine wisps frame the larger white locks and curl back from the temples.
            path = []
            queen = m.name == 'enchantress'
            lengths, tones = [], []
            for j, t in enumerate(np.linspace(0., 1., 33)):
                wave = .071*sin(9*t+i*1.14)*t+.019*sin(11*t+.34*i)*sin(t*3.1)
                rise = .155*sin(i*3.79)*t-(.316 if queen else .065)*t*t
                hook = .054*sin(t*13+i)*t*t
                path.append(root+v(-.42*t+.087*t**4+hook, .044*sin(3.21*t)+rise+wave,
                                   .096*a*t+.043*sin(9*t+s*1.27)*t))
                lengths.append(.00049+(.010+.003*cos(i))*(1-t**1.56)*min(1., .069*j+.38))
                tones.append((hair, SNOW, PALE, 'b1c8da', hair, PALE)[(j//6+i)%6])
            cord(m, plume, path, lengths, tones, FUR, 8, .74)
            fine = [p+v(.004, r*.92, .008*s) for p, r in zip(path, lengths)]
            cord(m, plume, fine, np.array(lengths)*.15+.00013, SNOW, FUR, 5)
            second = [p+v(.003, -.92*r, s*(.009+.004*cos(.46*j+i)))
                      for j,(p,r) in enumerate(zip(path,lengths))]
            cord(m,plume,second,np.array(lengths)*.19+.00014,'b5cfeb',FUR,5)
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

    # Each tier grows into a broad overlapping flounce. The hanging corners
    # are part of the embroidered surface, sharing its exact skin assignment.
    # Trace the leading edge down from the hips, widening towards the train.
    for side in SIDES:
        for j in range(6):
            for layer in range(3):
                top = 1.-.292*layer
                drop = .366+.028*sin(2.4*j+layer)
                start = len(m.xyz)
                rows, n = 27, 11
                tips = []
                for i in range(rows):
                    u = i/(rows-1)
                    for k in range(n):
                        w = 2*k/(n-1)-1
                        t = max(.012,top-drop*u*(1-.39*abs(w)**1.16))
                        angle = .042+.506*j+.224*w+.18*layer+.33*u
                        angle += .067*sin(4*u+1.6*j)+.034*sin(8*u+.5*j)
                        a = side*angle-1.025*t
                        lip = (.5+.5*cos(w*3.14))**.61
                        drape = sin(1.71*u)**1.41
                        ridge = .63+.37*cos(3*w+u*.44)**2
                        p,bone,_,normal = surface(a,t)
                        p += normal*(.004+lip*ridge*(.015+.025*drape)-.008*abs(w)**5)
                        p[1] += .017*(1-abs(w))*sin(u*6.28)
                        if k==5:
                            tips.append((p,bone,normal))
                        paint = ('6991b8' if queen else 'afbed4') if k in (0,10) else (
                                 SNOW if k in (4,5,8) else ICE if queen else 'd7e4f2')
                        idx = m.point(bone,p,paint,CRYSTAL if queen else CLOTH)
                        m.colours[idx] *= .66+.31*lip+.13*sin(12*u+4*w+j)
                        if i and k:
                            a0 = start+(i-1)*n+k-1
                            faces = [(a0,a0+1,a0+n),(a0+1,a0+n+1,a0+n)]
                            m.tris.extend(faces if side>0 else [f[::-1] for f in faces])
                for i in (9,14,18,22):
                    p,bone,normal = tips[i]
                    q = tips[min(i+4,rows-1)][0].copy()
                    q += (.025 if queen else .014)*normal
                    q[1] = max(.009,q[1]-(.041 if queen else .029))
                    crystal(m,bone,p,q,.012 if queen else .007,snow=not queen)


def frost_mantle(m, spine, head, c, queen):
    # Slender, outward-leaning shoulder shards and radiating chest ridges.
    for s in SIDES:
        for i in range(9):
            p = v(.087-.018*i, .842+.013*sin(2*i), .079*s)
            q = p+v(-.109-.029*sin(i*.91), .061+.043*sin(i*.56), s*(.145-.002*i))
            if not queen:
                q = p+.74*(q-p)-.018*Y
            crystal(m,spine,p,q,.026,X,not queen)
            crystal(m,spine,p+.012*X,q-.042*Y,.016,X,not queen)
            # Fine hoarfrost feathers overlap the larger split shoulder spines.
            for k in range(3):
                root = p+.019*X-.011*k*Y
                end = q+v(.021,.016*cos(i*4)-.012*k,.019*s)
                line = [root,.64*root+.36*end+.013*Y,.31*root+.69*end+.008*Y,end]
                cord(m,spine,line,[.003,.006,.003,.0004],ICE if queen else SNOW,CRYSTAL,5,.55)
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
    # A continuous undercoat supports the longer, uneven outer guard hairs.
    # A dark divide at centre front keeps the V neckline clear.
    n = 64
    start = len(m.xyz)
    for i in range(n):
        a = .16+(tau-.32)*i/(n-1)
        for k in range(9):
            t = k/8
            slope = .055*sin(2.42*t)+.019*t
            h = .95-.153*t-.116*max(0,cos(a))**4-.017*sin(a)**4
            p = v(.009+(.104+slope)*cos(a),h,(.17+slope)*sin(a))
            m.point(spine,p,'736762' if mage else '554c49',FUR)
            if i and k:
                j = start+(i-1)*9+k-1
                m.tris.extend([(j,j+9,j+1),(j+1,j+9,j+10)])
    for k in range(4):
        for i in range(42):
            a = .145+(tau-.29)*(i+.35*(k%2))/42
            forward = max(0, cos(a))
            normal = v(cos(a), 0, sin(a))
            tangent = v(-sin(a), 0, cos(a))
            h = .962-.037*k-.112*forward**4-.023*sin(a)**4
            p = v(.108*cos(a)+.009, h+.009*sin(5*i), .175*sin(a))
            p += (.014*k+.011*sin(9*a))*normal
            drift = .021*sin(2.61*i+k)+.016*sin(3*a)
            reach = .063+.013*sin(7*a+.38*k)+.015*cos(i*2.73)
            path = [p, p+.026*normal-.019*Y+drift*tangent,
                    p+.041*normal-.046*Y+drift*.51*tangent,
                    p+.04*normal-reach*Y+drift*2*tangent]
            col = ('a7988c', 'c5b9ab') if mage else ('85796f', '998f84')
            cord(m, spine, path, [.012, .019, .012, .0005],
                 ['413938', col[i%2], col[(i+k)%2], '60514a'], FUR, 5, .76)
            for j in SIDES:
                q = path[1]+.01*j*tangent
                m.vane(spine, q, path[-1]+.013*j*tangent-.013*Y, .009,
                       normal, col[i%2], '847569', FUR, .76)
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
    for j in range(32):
        start = len(m.xyz)
        track = []
        stations = []
        for i in range(43):
            u = i/42
            t = .019+.017*j+(.38+.047*sin(1.71*j))*u
            a = 2.48*j-6.12*u+.46*sin(7*u+j)
            outward = v(cos(a), 0, -sin(a))
            p = path(t)+radius(t)*(.904+.111*sin(7*u+.76*j))*outward
            p += min(1., j*.145)*(1-u)**1.85*v(-.079,.042*sin(u*11+j),.042*sin(7*j))
            # The outer edge rolls back into the body of the cloud.
            rad = (.001+.038*sin(u*tau/2)**.88)*(.48+t)*(.95+.19*sin(16*u+j))
            track.append(p)
            stations.append((u,t,rad))
        # A transported cross section keeps the wisps round as the vortex
        # changes direction. Shade the crest facing the light, not the underside.
        radial = Y
        n = 16
        for i,(p,d) in enumerate(zip(track,np.gradient(track,axis=0))):
            u,t,rad = stations[i]
            direction = unit(d)
            radial = unit(radial-direction*(direction@radial))
            back = np.cross(direction,radial)
            for k in range(n):
                b = k*tau/n
                off = cos(b)*radial+.82*sin(b)*back
                off *= 1+.122*sin(3*b+23*u+j)+.08*cos(4*b-18*u)
                brightness = np.clip(off[1]+.17*sin(3*b+21*u),-1.,1.)
                paint = colour(mid)
                paint += abs(brightness)*(colour(light if brightness>0 else base)-paint)*.53
                m.point(follow(t),p+rad*off,paint,CLOUD)
            if i:
                m.join(start+n*(i-1),n)
        last = len(m.xyz)-n
        for i in range(1, n-1):
            m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])
        if j%2==0:
            # Fine wisps trace the same stations, with a shallower root that
            # blows off to one side before the silhouette rolls inward.
            for k in (3,7):
                trail = [m.xyz[start+n*i+k]+.008*Y*sin(i*.27+j) for i in range(43)]
                widths = [.00036+.0043*sin(3.14*i/42)**.71 for i in range(43)]
                first = len(m.xyz)
                cord(m,follow(stations[0][1]),trail,widths,mid if k==3 else light,CLOUD,6)
                for i in range(43):
                    j0 = start+n*i
                    for a in range(first+6*i,first+6*i+6):
                        m.bones[a],m.weights[a] = m.bones[j0],m.weights[j0]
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
    r = .052 if royal else .075
    m.loft(upper, skin, [(shoulder-r*.908*d, r*.28, r*.42),
                         (shoulder-r*.738*d, r*.74, r*.83),
                         (shoulder-r*.413*d, r*1.07, r*1.14),
                         (shoulder, r*1.16, r*1.19),
                         (shoulder+.54*r*d, r*1.07, r*1.05),
                         (shoulder+.89*r*d, r*.955, r*.89),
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
    # Retaining grooves and raised rope seams sit against the tapered cuff.
    for sign in SIDES:
        for i in range(3):
            line = []
            for t in np.linspace(0,tau,95):
                offset = sign*(.023+.0022*i)+.0016*sin(27*t+i*tau/3)
                rad = r*(.986-2.45*offset)+.0016*cos(27*t+i*tau/3)
                line.append(band+offset*axis+rad*(cos(t)*u+sin(t)*w))
            cord(m,fore,line,[.0018]*len(line),edge if i==0 else centre,material,5)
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
            m.tube(fore,'9c8670',p-.004*out,p+.007*out,.006,.004,9,METAL)
            hoop(m,fore,p+.001*out,tangent,axis,.009,.0019,'7e6a56',METAL,n=16)
            for sign in SIDES:
                rivet = p+.041*sign*axis+r*(.092-.078*sign)*out
                m.tube(fore,'8e7c68',rivet-.005*out,rivet+.005*out,.004,.003,8,METAL)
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
    # Hinged eye through the bottom of the iron shackle.
    m.loft(fore,STEEL,[(root+h*Y,r0,r0,tint) for h,r0,tint in
           ((-.016,.011,edge),(-.009,.019,centre),(.018,.021,centre),(.033,.014,edge))],
           16,METAL)
    hoop(m,fore,root-.006*Y,down,across,.023,.006,'82796f',METAL,28,8)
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
            curl = .052*sin(t*10.41+t0)*t
            path.append(c+v(.021-.53*t+.106*t**5+curl,
                            .064-.021*u*u-.298*t+.175*u*t+.067*sin(9*t+i*1.65)*t,
                            .064*u+.137*u*t+.069*sin(4*t+i*.69)*t))
            radii.append(.00078+(.012+.009*sin(4*t)**2)*(1-t**3))
        cord(m,hair,path,radii,('1b141d','261b26','332130','1d1921')[i%4],FUR,8,.68)
        edge = [q+v(.004*sin(k*.6+i),.86*r,.006*sin(k*.3+i))
                for k,(q,r) in enumerate(zip(path,radii))]
        cord(m,hair,edge,.15*np.array(radii)+.00013,'514252',FUR,5)
    for i, rad in enumerate((.157, .198, .117, .068)):
        p = c+(.103+i*.033)*Y
        u = unit(Z+.128*Y*(-1)**i)
        hoop(m,head,p,X,u,rad*.85,.0055,n=64,sides=8)
        if i<3:
            hoop(m,head,p+.005*Y,X,u,rad*.84,.0025,EDGE,BRASS,64)
            for j in range(14):
                a = tau*j/14
                out = cos(a)*X+sin(a)*u
                q = p+rad*.853*out
                m.vane(head,q-.009*Y,q+.008*Y,.006,out,GOLD,EDGE,BRASS)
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
        # Fit the raised scrolls to the changing radius of the actual cuirass
        # rather than suspending the gold leaves in front of the metal shell.
        rows = np.array([(-.069,.029,.028),(-.056,.061,.055),(-.047,.079,.067),
                         (-.028,.093,.079),(-.006,.098,.083),(.016,.089,.08),
                         (.034,.079,.077),(.046,.068,.069),(.053,.042,.046)])
        def shell(a,h,offset=.003):
            x = np.interp(h,rows[:,0],rows[:,1])
            z = np.interp(h,rows[:,0],rows[:,2])
            return v(.101+(x+offset)*cos(a),.8+h,s*(.077+(z+offset)*sin(a)))
        for k in range(3):
            line = []
            for t in np.linspace(0,1,39):
                a = -1.32+3.26*t
                h = -.029-.012*k+.021*sin(a+.7)**2
                line.append(shell(a,h,.003))
            cord(m,spine,line,[.004]*39,GOLD if k!=1 else BRONZE,BRASS,8)
        for k in range(8):
            a = -.99+.349*k
            h = -.019+.013*sin(a+.7)**2
            # A dark bronze bed separates the gilt acanthus leaves.
            line = []
            for t in np.linspace(0,1,18):
                b = a+.29*sin(t*3.14)+.13*t
                line.append(shell(b,h+(.049-h)*t,.004))
            widths = [.001+.011*sin(3.14*i/17)**.71 for i in range(18)]
            cord(m,spine,line,widths,'724426',BRASS,8,.51)
            for j in SIDES:
                line = []
                for t in np.linspace(0,1,18):
                    b = a+(.29+.119*j)*sin(t*3.14)+.13*t
                    line.append(shell(b,h+(.049-h)*t,.008))
                cord(m,spine,line,[.001+.0035*sin(3.14*i/17) for i in range(18)],
                     GOLD if j<0 else 'be8533',BRASS,6)
            m.oval(spine,GLASS,shell(a,h-.001,.007),(.006,.009,.006),8,CRYSTAL)
        # Diagonal returning straps meet at the back below the shoulder blade.
        arc = [v(.113,.769,s*.145),v(.032,.777,s*.176),v(-.048,.786,s*.163),
               v(-.105,.802,s*.133),v(-.143,.814,s*.062),v(-.147,.82,0)]
        cord(m,spine,arc,[.016,.019,.018,.018,.015,.013],BRONZE,BRASS,11,.62)
        for j in SIDES:
            cord(m,spine,[p+.013*j*Y for p in arc],[.004]*len(arc),GOLD,BRASS,7)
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
    n, rows = 85, 37
    start = len(m.xyz)
    for k in range(rows):
        t = k/(rows-1)
        for j in range(n):
            # Pin the mantle at the shoulders. Its bias falls around the elbows
            # and bunches behind the hips before the lower folds fan out again.
            u = j/(n-1)
            edge = abs(2*u-1)
            angle = tau*(.14+.72*u)+(.12*sin(t*9.1)-.05)*(2*u-1)
            ripple = cos(15*angle+2.8*t+1.12*sin(5*angle-5*t))
            crease = (.5-.5*ripple)**3
            fold = .986-.168*crease+.054*sin(21*angle-5*t)
            radius = .143+.221*t**1.19
            x = -.019+radius*fold*cos(angle)-.093*t+.043*edge**5
            z = (.206+.135*t+.042*sin(3.14*t))*fold*sin(angle)
            y = .904-(.809-.204*edge**4)*t+.035*sin(6*angle)*t**3
            y += .022*edge**3*sin(t*17)-.015*crease*t**2
            p = v(x, y, z)
            bone = blend(spine, hem, min(1., t*1.52))
            selvedge = min(j,n-1-j,rows-1-k)
            dye = trim if selvedge==0 or mage and selvedge==2 else coat
            idx = m.point(bone, p, dye, CLOTH)
            m.colours[idx] *= .91+.16*ripple-.25*crease
        if k:
            for j in range(n-1):
                a = start+(k-1)*n+j
                m.tris.extend([(a, a+1, a+n), (a+1, a+n+1, a+n)])
    # Fold the open borders under. Follow the mantle's actual skin weights,
    # including the braided leaves curling out from the embroidered edge.
    for side in SIDES:
        first = len(m.xyz)
        for k in range(rows):
            t = k/(rows-1)
            for i in range(7):
                j = i if side>0 else n-1-i
                p = m.xyz[start+k*n+j]
                bone = blend(spine, hem, min(1.,t*1.52))
                m.point(bone,p+v(-.003,0,-.005*side),
                        'd7c6a9' if mage else '292535',CLOTH)
                if i and k:
                    a = first+(k-1)*7+i-1
                    faces = [(a,a+7,a+1),(a+1,a+7,a+8)]
                    m.tris.extend(faces if side>0 else [f[::-1] for f in faces])
        if mage:
            for k in range(4,rows-2,2):
                j = 1 if side>0 else n-2
                p = m.xyz[start+k*n+j]
                q = m.xyz[start+(k+1)*n+j]
                bone = blend(spine,hem,min(1.,k*1.52/(rows-1)))
                m.vane(bone,p+.002*X,q+.003*X,.007,unit(v(.5,0,side)),GOLD,EDGE,BRASS)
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
    m.loft(upper, coat, [(root-arm*.065, .049, .051), (root, .074, .073),
                         (root+arm*.062, .078, .079), (.6*root+.4*elbow, .074, .073),
                         (elbow-.036*arm, .064, .069), (elbow, .072, .069),
                         (elbow+.042*arm, .069, .067)], 32, CLOTH, arm, Z, .13, smooth=5)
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
            folds -= .119*(.5-.5*cos(6*a-2*t))**4
            q = p+folds*d-hang*Y
            q -= (.029+.086*(1-t)) *axis*(.5+.5*sin(a))**2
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
    # The inward-facing lining returns up the sleeve to the elbow, avoiding a
    # paper-thin edge when the lifted arm is seen from the front.
    for k in range(1,9):
        for j in range(n):
            t = k/8
            q = m.xyz[start+round((1-t)*(rows-1))*n+j]
            centre = (1-t)*hand+t*elbow
            p = q+.092*(centre-q)-.025*(1-t)*axis
            m.point(fore,p,('a28a69' if k<3 else '533d32') if mage else '241f29',CLOTH)
        m.join(last+n*(k+2),n)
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
