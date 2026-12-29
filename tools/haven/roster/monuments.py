"""Close combat surfaces for the four-armed guardians and bronze giants.

The parent builders supply all pivots, labels and weapon origins, so the two
resolutions export the same animation tracks.
"""
from math import cos, exp, pi, sin, tau

import numpy as np

from skin import (colour, FUR, LIGHT, METAL, SIDES, TEAM, curved_sections,
                  X, Y, Z, blend, unit, v)


PEARL, SKIN = 'dfd5d0', 10
STEEL, SILVER, DARK = '93999f', 'd4d7de', '3b3940'
BRASS, INLAY, SHINE = 'b38445', '835322', 'f7d58a'
CAST, PALE, OXIDE = 'ada49a', 'd0c8ba', '6f645f'
AMBER, SKY, LEATHER = 'ffe4ad', '89e4ff', '4b403c'


def cap(m, start, n):
    last = len(m.xyz)-n
    for i in range(1, n-1):
        m.tris.extend([(start, start+i+1, start+i), (last, last+i, last+i+1)])


def cord(m, joint, path, radii, colour, finish, n=9, guide=Z, smooth=1):
    """Sweep a round section through successive planes perpendicular to a curve."""
    if smooth > 1:
        sections = list(interpolate([(*p, r) for p, r in zip(path, np.broadcast_to(radii, len(path)))], smooth))
        path = [row[:3] for row in sections]
        radii = [max(.0002, row[3]) for row in sections]
    first = len(m.xyz)
    for i, p in enumerate(path):
        axis = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        if abs(guide @ axis) > .999:
            guide = X if abs(axis[0]) < .9 else Y
        guide = unit(guide-axis*(guide @ axis))
        across = np.cross(axis, guide)
        r = radii[i] if isinstance(radii, (list, tuple, np.ndarray)) else radii
        tone = colour if isinstance(colour, str) else colour[i]
        for j in range(n):
            angle = tau*j/n
            m.point(joint, p+r*(cos(angle)*guide+sin(angle)*across), tone, finish)
        if i:
            m.join(first+(i-1)*n, n)
    cap(m, first, n)


def fit_head(m, first, c, naga):
    # The portrait's high chin raises the line from ear to eye. Transform
    # headdress and hair with the skull without touching the skull pivot.
    angle = .176 if naga else .132
    scale = .898 if naga else .915
    x, y, z = (np.array(m.xyz[first:])-c).T*scale
    centre = c+v(-.005, .006 if naga else .013)
    m.xyz[first:] = list(centre+np.column_stack((x*cos(angle)-y*sin(angle),
                                                 y*cos(angle)+x*sin(angle), z)))


def throat(m, spine, head, c, skin, shadow, finish):
    start = len(m.xyz)
    n = 48
    neck = [(0, .085), (.28, .067), (.49, .053), (.64, .037),
            (.71, .036), (.83, .042), (.95, .046), (1., .055)]
    flesh, recess = map(colour, (skin, shadow))
    for i, (t, radius) in enumerate(interpolate(neck, 5)):
        centre = v(0, .881)*(1-t)+(c+v(-.022, -.032))*t-.014*sin(t*pi)*X
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            scm = exp(-((x-1.6+1.93*t)/.19)**2)
            hollow = max(0, x)**8*exp(-((t-.53)/.155)**2)
            depth = radius+.005*scm-.006*hollow+.002*max(0, x)**9
            tone = flesh+(recess-flesh)*min(1, .84*t*t+.36*hollow-.29*scm)
            point = centre+depth*v(.78*x, 0, .684*z)
            m.point(blend(spine, head, np.clip((t-.36)*1.6, 0, 1)), point, tone, finish)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)


def face(m, spine, head, c, naga):
    skin, shadow, lit = (PEARL, '9f8183', 'fff3eb') if naga else (CAST, OXIDE, PALE)
    finish = SKIN if naga else METAL
    if naga:
        throat(m, spine, head, c, skin, shadow, finish)
    # In thousandths of a modelling unit. A receding mandibular angle joins
    # the chin to the mastoid. The malar arch is widest just below the eye.
    profile = [(-76, 52, 33, 13), (-74, 58, 18, 20), (-71, 62, 1, 26),
               (-66, 63, -13, 30), (-60, 62, -24, 35), (-55, 61, -32, 38),
               (-50, 62, -39, 41), (-43, 62, -47, 45), (-36, 61, -53, 48),
               (-29, 60, -59, 52), (-21, 60, -64, 55), (-15, 60, -67, 57),
               (-8, 59, -69, 57), (0, 59, -71, 56), (9, 61, -72, 56),
               (16, 62, -71, 57), (28, 62, -69, 57), (43, 58, -63, 53),
               (57, 48, -56, 46), (68, 34, -42, 34), (75, 18, -28, 23), (79, 3, -13, 8)]
    if naga:
        profile[:9] = [(-74, 52, 33, 11), (-73, 56, 22, 17), (-70, 60, 6, 24),
                       (-66, 62, -10, 31), (-60, 62, -25, 37), (-55, 62, -33, 41),
                       (-50, 62, -39, 44), (-43, 62, -46, 47), (-36, 61, -53, 49)]

    def at(x, y, z=0):
        return c+.001*v(x, y, z)
    first = start = len(m.xyz)
    base, dark, bright = map(colour, (skin, shadow, lit))
    shadow_lid = colour('735359')
    lip = colour('924750' if naga else '715f57')
    seam = colour('5e3438' if naga else '52463f')
    n = 128
    # Concentrate angular samples near the philtrum and nasal wings.
    ridge = colour('37292b' if naga else '5d504a')
    for row, (y, front, rear, width) in enumerate(interpolate(profile, 6)):
        if not naga:
            width += 6*exp(-((y+59)/21)**2)+2
            front += 3.4*exp(-((y+66)/11)**2)
        for j in range(n):
            angle = tau*j/n-.53*sin(tau*j/n)
            u, f = cos(angle), -sin(angle)
            h = y+(2.6 if naga else 6)*f*f*max(0, (-y-32)/42)
            z = width*abs(f)
            mid = (front+rear)/2
            # Keep the rear cranium full without pulling in the chin.
            mid *= min(1, max(0, (-y-32)/30))
            x = mid+u*((front-mid) if u>0 else (mid-rear))
            paint = base
            if u>0:
                def g(pos, level, r, ht):
                    return exp(-((z-pos)/r)**2-((h-level)/ht)**2)
                brow_line = 6+.16*z-.014*(z-26)**2
                brow = g(22, brow_line, 18, 6.65)
                hair = g(23, brow_line+.34*sin(z*1.6), 15, 1.73 if naga else 2.45)
                orbit = g(22, -2, 14, 7)
                cheek = g(28, -19, 19, 13) if naga else g(29, -17, 16, 10)
                hollow = g(34, -35, 11, 11)
                # Fine supraorbital fold and the groove along the lacrimal rim.
                crease = g(21, 3.8+.05*z, 10, 1.15)
                tear = g(17, -10-.28*(z-19), 9, 1.9)
                x -= .84*crease+(.51 if naga else 1.06)*tear
                cheek_plane = 5.8*cheek-1.85*hollow if naga else 4.7*cheek-2*hollow
                x += u*((4.2 if naga else 6.7)*brow-5.3*orbit+cheek_plane+2*g(0, 9, 10, 7))
                if not naga:
                    x -= 1.3*g(3.2, 10, 1.7, 7)+1.4*g(19, -40, 4, 10)
                    x += 2.2*g(32, -45, 11, 12)
                # Dorsum, tip, alae and septum are continuous with the cheek.
                bridge = g(0, -13, 6.5 if naga else 8.5, 21)
                tip = g(0, -24, 7.3, 6.95)
                ala = g(8.7, -27.1, 4.7, 4.2)
                nostril = g(6.3, -29.8+.28*(z-6), 2.9, 1.46)
                x += (1 if naga else 1.13)*(10.7*bridge+7.6*tip+7.4*ala+3.1*g(0, -29, 3.8, 4.6)-2.5*nostril)
                x -= 1.6*g(13, -28, 1.95, 4.8)
                x += 2.5*g(6, -35, 14, 13)+1.4*g(2.7, -36, 1.6, 4)-1.5*g(12-.6*(h+30), -36, 2, 9)
                # The lip seam dips at the commissures. Fade vermilion into
                # surrounding skin instead of drawing a separate outline.
                mouth = -45-(.001 if naga else .003)*z*z+.42*sin(.29*z)
                size = 18.8 if naga else 21
                extent = exp(-(z/size)**4)
                line = extent*exp(-((h-mouth)/1.04)**2)
                upper = extent*exp(-((h-mouth-2.25-.8*sin(z*.32))/2.4)**2)
                lower = extent*exp(-((h-mouth+2.6)/2.7)**2)
                x += 3.9*upper+3.8*lower-1.2*line-1.45*g(0, -52, 13, 2.9)+1.2*g(0, -64, 13, 7)
                x -= 1.8*g(size-1, -46.6, 3.2, 2.4)
                darken = min(.98, .32*crease+.2*tear+.6*orbit+.2*hollow+.16*g(0, -53, 12, 4)+nostril+.18*g(0, -31, 10, 3))
                paint = base+(dark-base)*darken+(bright-base)*(.25*cheek+.16*tip+.19*brow)
                if naga:
                    paint += (shadow_lid-paint)*(.68*g(24, 1, 16, 5)+.26*tear)
                paint += (ridge-paint)*min(1, 1.44*hair)
                paint += (lip-paint)*min(1, upper+lower)*(.96 if naga else .41)
                paint += (seam-paint)*min(1, 1.37*line+1.5*nostril)
            m.point(head, at(x, h, width*f), paint, finish)
        if row:
            m.join(start+n*(row-1), n)
    cap(m, start, n)

    for s in SIDES:
        ear = at(-9, -14, 55*s)
        m.oval(head, shadow, ear, v(.011, .021, .005), 10, finish)
        cord(m, head, [ear+v(.011*cos(t), .018*sin(t), s*.004)
                   for t in np.linspace(-1.4, 4.55, 15)], .0026, skin, finish, 8)
        # Curve a narrow almond over the iris. Painting the pupil into this
        # surface crops it naturally where the upper lid covers its top.
        def eye(t, w):
            arc = sin(pi*t)**.82
            if naga:
                return at(57.8-10.9*t+2.5*arc-1.3*w*w*arc,
                          -4.4+3.1*t+(2.8 if w>0 else 2.45)*w*arc,
                          s*(12+20*t))
            return at(58-11*t+2.3*arc-1.1*w*w*arc,
                      -4+2.1*t+(2.96 if w>0 else 2.45)*w*arc,
                      s*(11+22*t))
        start = len(m.xyz)
        for i in range(19):
            w = i/9-1
            for j in range(49):
                t = .005+.99*j/48
                p = eye(t, w)
                d = np.linalg.norm(1000*(p-at(55, -2.3, s*22))[1:])
                tint = ('432916' if naga else '5d4f42') if d < (5.65 if naga else 5.3) else ('97837a' if naga else 'b2a395')
                if d<4.4:
                    tint = ('d09330' if w < .25 else '865322') if naga else '91755f'
                if d < (2.65 if naga else 2.3):
                    tint = '261d19'
                m.point(head, p, tint, finish)
                a = start+49*i+j
                if i and j:
                    m.tris.extend([(a-50, a-49, a), (a-50, a, a-1)] if s<0 else
                                  [(a-50, a, a-49), (a-50, a-1, a)])
        m.oval(head, 'fff6df', eye(.405, .35)+.00035*X, v(.00052, .00059, .00052), 7, LIGHT)
        for lid in (-1, 1):
            t = np.linspace(0, 1, 25)
            path = [eye(f, lid) for f in t]
            # Tuck the far edge of the eyelid back into the socket. The
            # tapered lash line runs only along the exposed upper edge.
            for j, p in enumerate(path):
                q = t[j]
                falloff = sin(q*pi)
                radius = .14+.86*falloff**.55
                points = [(0, -.26, shadow), (.25, .48, '302127' if naga and lid > 0 else shadow),
                          (.64, .78, shadow), (1.54, .52, skin), (2.24, -.36, skin),
                          (3.4, -2.95, shadow), (4.4, -6.4, skin), (1.1, -5.3, shadow)]
                for height, depth, tint in points:
                    m.point(head, p+.001*radius*(depth*X+height*lid*Y), tint, finish)
                if j:
                    m.join(len(m.xyz)-16, 8)
            start = len(m.xyz)-8*len(path)
            cap(m, start, 8)
            if s*lid < 0:
                a = len(m.tris)-(16*(len(path)-1)+12)
                m.tris[a:] = [(k, i, j) for k, j, i in m.tris[a:]]
            if naga and lid == 1:
                for q in np.linspace(.43, .96, 14):
                    p = eye(q, 1)
                    cord(m, head, [p, p+v(.001, .0008, .0007*s),
                         p+v(.0019, .0014+.0006*sin(24*q), .0025*s*q)], [.00035, .00029, .00011], '251921', FUR, 4)
    fit_head(m, first, c, naga)


def coil(m, path, tail, sweep):
    # Smooth control points of the exact same tail path. Keep the texture
    # distance proportional to the arc so the outer turn has broad scales.
    # Six angular samples for each scute. The painted ridge peaks at .55
    # of each row in creature_paint.gdshaderinc. Lift that same surface here
    # so foreshortening and grazing reflections agree with the grooves.
    steps = 11
    controls = np.array([(*p, r) for p, r in path])
    # Ease the neck into the first grounded coil without pinching the
    # inside curve. The controlling bones still sit on the shared path.
    for _ in range(2):
        controls[1:12, :3] = (.21*controls[:11, :3]+.58*controls[1:12, :3]+.21*controls[2:13, :3])
    points = list(interpolate(controls, steps))
    count = 16
    n = count*6
    first = len(m.xyz)
    u = Z
    distance = 0
    for i, point in enumerate(points):
        p, r = point[:3], point[3]
        if i:
            distance += np.linalg.norm(p-points[i-1][:3])
        axis = unit(points[min(i+1, len(points)-1)][:3]-points[max(0, i-1)][:3])
        u = unit(u-axis*(axis @ u))
        w = np.cross(axis, u)
        f = i/steps
        joint = blend(0, tail, np.clip((f-3)/6, 0, 1)) if f < 24 else blend(tail, sweep, min(1, (f-24)/6))
        row = distance*24
        for j in range(n+1):
            t = tau*j/n
            d = cos(t)*u+sin(t)*w
            edge = row%1-.26*cos(t*count+pi*(int(row)%2))
            relief = exp(-((edge-.55)/.2)**2)-.5*exp(-((edge-.81)/.14)**2)
            r0 = r*(1+.024*relief)
            q = p+d*r0
            q[1] = max(0, q[1]-.0015)
            col = '424965' if d[1] < -.21 else '657192' if d[1] < .43 else '939eb4'
            idx = m.point(joint, q, col, 16)
            m.finish[idx] = (16, j/n*count/26, row/110.5)
            if i and j:
                k = idx-n-2
                m.tris.extend([(k, k+1, idx-1), (k+1, idx, idx-1)])
    end = len(m.xyz)-n-1
    a = m.point(0, path[0][0], DARK, 16)
    b = m.point(sweep, path[-1][0], DARK, 16)
    m.finish[a] = (16, .5*count/26, 0)
    m.finish[b] = (16, .5*count/26, row/110.5)
    for j in range(n):
        m.tris.extend([(a, first+j+1, first+j), (b, end+j, end+j+1)])


def jewel(m, joint, c, size, blue):
    # Rhombic bezel with a faceted jewel rising from the seat.
    for i, (tone, inset, finish) in enumerate(((BRASS, 1, 13), ('2d75ae' if blue else STEEL, .73, 15 if blue else METAL))):
        q = c+i*size*.19*X
        r = size*inset
        m.loft(joint, tone, [(q, .64*r, r, INLAY if not i else tone),
               (q+.17*r*X, .61*r, .96*r), (q+.25*r*X, .53*r, .89*r),
               (q+.42*r*X, .19*r, .31*r, SKY if i and blue else SHINE)],
               4, finish, X, Z)


def naga_cuirass(m, spine, queen):
    body = len(m.xyz)
    m.loft(spine, STEEL, [(v(-.026, .485), .121, .127, STEEL, 0), (.59*Y, .097, .106),
                       (.674*Y, .079, .086), (.724*Y, .081, .094), (.762*Y, .084, .103),
                       (.795*Y, .09, .121), (.829*Y, .099, .132), (.866*Y, .097, .13),
                       (.892*Y, .084, .115), (.91*Y, .078, .099), (.937*Y, .064, .071)], 28, 16)
    m.vane(spine, v(-.076, .923), v(-.094, .591), .044, -X, '2847aa', '385dca', TEAM, .21)
    # Hammered steel shell swells smoothly into the raised fillets at the neckline.
    first = len(m.xyz)
    n = 64
    rings = [(.744, .092, .114, .008), (.754, .094, .116, .01), (.782, .092, .125, .027),
           (.809, .099, .131, .042), (.831, .105, .134, .043), (.852, .101, .136, .035),
           (.867, .098, .135, .026), (.887, .094, .128, .018), (.898, .086, .117, .013),
           (.908, .079, .105, .011), (.919, .077, .099, .004)]
    for row, (y, rx, rz, r) in enumerate(interpolate(rings, 4)):
        i = row/4
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            raised = r*exp(-((abs(z)-.39)/.42)**2)*max(0, x)
            q = v(rx*x+raised, y-.041*max(0, x)**4*(abs(i-5)/5)**2, rz*z)
            m.point(spine, q, SHINE if i < .55 or i > 9.45 else BRASS if i < 1.46 or i > 8.54 else STEEL, 13)
        if i:
            m.join(first+(row-1)*n, n)
    cap(m, first, n)
    for i in range(3):
        q = (.537+.045*i)*Y
        w = .145-.015*i
        start = len(m.xyz)
        m.loft(spine, STEEL, [(q, .9*w, w, INLAY), (q+.006*Y, .93*w, w+.004, SHINE),
                (q+.015*Y, .93*w, w+.004, BRASS), (q+.025*Y, .9*w, w),
                (q+.055*Y, .81*w, .93*w), (q+.069*Y, .77*w, .9*w, DARK)], 64, 13, smooth=3)
        for j in range(start, len(m.xyz)):
            m.xyz[j][1] -= .07*max(0, cos(tau*(j-start)/64))**3
    for s in SIDES:
        for i in range(3):
            y = .584+.047*i
            cord(m, spine, [v(.11-.009*i, y, 0), v(.092-.007*i, y+.041, .055*s),
                 v(.065-.005*i, y+.062, .083*s), v(.004, y+.091, .105*s)], .005, BRASS, 13, 12, smooth=6)
        for i in range(2):
            cord(m, spine, [v(.133, .852-.09*i, 0), v(.141, .872-.088*i, .038*s),
                 v(.103, .887-.071*i, .082*s), v(.052, .9-.068*i, .115*s),
                 v(-.018, .902-.067*i, .124*s)], .0055, BRASS, 13, 12, smooth=6)
    for y in (.531, .857):
        jewel(m, spine, v(.13, y), .044, queen)
    # Taper the cuirass at the floating ribs. Keep the wide lower edge
    # fitted to the coils and let the chest armour round over the bust.
    m.loft(spine, BRASS, [(Y*y,d,w,col) for y,d,w,col in
               [(.924,.077,.088,INLAY),(.929,.074,.082,SHINE),
                (.933,.064,.073,STEEL),(.944,.053,.058,BRASS),
                (.947,.051,.056,SHINE),(.951,.049,.054,INLAY)]], 32, 13, smooth=2)
    for p in m.xyz[body:]:
        waist = exp(-((p[1]-.697)/.115)**2)
        p[2] *= 1-.147*waist
        p[0] *= 1-.084*waist
        p[1] += .017*waist


def lock(m, bone, path, radii, seed, n=12, grey=False, orientation=Z):
    """Comb longitudinal flutes into each wavy lock, tapering to uneven ends."""
    first = len(m.xyz)
    dark, light = map(colour, ('776e65', 'eae5da') if grey else ('171519', '655359'))
    guide = orientation
    for i, p in enumerate(path):
        t = i/(len(path)-1)
        axis = unit(path[min(i+1, len(path)-1)]-path[max(0, i-1)])
        guide = unit(guide-axis*(guide @ axis))
        across = np.cross(axis, guide)
        for j in range(n):
            angle = tau*j/n+.62*sin(t*4+seed)
            groove = cos(pi*j)+.32*sin(j*4+seed)
            r = radii[i]*(1+.105*groove*sin(t*pi))
            pigment = (.52 if grey else .24)+.19*groove+.115*cos(seed+j+t*4)
            m.point(bone, p+r*(cos(angle)*guide+.83*sin(angle)*across),
                    dark+max(0, pigment)*(light-dark), FUR)
        if i:
            m.join(first+(i-1)*n, n)
    cap(m, first, n)


def naga_hair(m, head, hair, c, queen):
    first = len(m.xyz)
    ink = '201c20'
    m.loft(head, ink, [(c+v(-.041, -.044), .037, .053), (c+v(-.026, .009), .063, .066),
           (c+v(-.017, .049), .078, .068), (c+v(-.019, .072), .068, .057),
           (c+v(-.023, .085), .05, .042), (c+v(-.025, .093), .02, .022)], 32, FUR, smooth=3)
    bun = c+v(-.123, .042)
    m.loft(hair, ink, [(bun+.069*sin(a)*Y, .067*cos(a), .073*cos(a))
           for a in np.linspace(-1.5, 1.5, 17)], 28, FUR, folds=.08)
    m.tube(hair, INLAY, c+v(-.076, .047), c+v(-.094, .043), .059, .063, 18, 13)
    for i in range(12):
        t = tau*i/12
        q = c+v(-.084, .044+.058*cos(t), .062*sin(t))
        m.oval(hair, BRASS, q, (.013, .014, .013), 6, 13)
    for i in range(-13, 14):
        path = []
        radii = []
        for t in np.linspace(0, 1, 38):
            a = 21*t+1.4*i
            q = v(-.118-.201*t-.03*sin(a)+.045*cos(7*t+i*.33),
                  .045-t*(.443-.009*abs(i)+.048*sin(i))+.019*cos(16*t+.58*i),
                  i*(.004+.008*t)+.024*sin(18*t+i))
            path.append(c+q)
            radii.append((.0189+.004*sin(i))*(1-.98*t**3))
        lock(m, hair, path, radii, i*1.72)
    for s in SIDES:
        # Draw the side curls out from a centre part and up over the ear.
        for i in range(13):
            f = i/12
            path = [(v(.061-.009*f, .038+.029*f, 0), .002),
                    (v(.056-.012*f, .043+.028*f, .021*s), .007),
                    (v(.048-.014*f, .039+.026*f, .044*s), .008),
                    (v(.035-.012*f, .026+.034*f, .058*s), .009),
                    (v(.016-.021*f, .002+.042*f, .068*s), .008),
                    (v(-.015-.027*f, .001+.046*f, .072*s), .008),
                    (v(-.043-.017*f, .018+.035*f, .056*s), .009),
                    (v(-.077, .035+.023*f, .043*s), .002)]
            sections = list(interpolate([(*p, r) for p, r in path], 3))
            lock(m, head, [c+row[:3]+.0024*sin(k*.6+i*.76+s)*Y for k, row in enumerate(sections)],
                 [row[3] for row in sections], i*1.66, 14, orientation=X)
        # Fine locks follow the coarse waves from the parting, then split
        # at the temple. Vary their starting heights to soften the hairline.
        for i in range(11):
            a = i/10
            path = [c+v(.059-.009*a, .032+.037*a, 0),
                    c+v(.063-.014*a, .038+.038*a, .021*s),
                    c+v(.051-.015*a, .032+.039*a, .046*s),
                    c+v(.039-.014*a, .022+.042*a, .064*s),
                    c+v(.024-.016*a, .003+.048*a, .073*s),
                    c+v(-.015-.027*a, .001+.046*a, .078*s),
                    c+v(-.052-.017*a, .013+.035*a, .059*s)]
            cord(m, head, path, [.0006, .00135, .00175, .0016, .00145, .001, .0003],
                 ('1b1819', '352c31', '473a3e')[i%3], FUR, 6, smooth=4)
        for i in range(5):
            spiral = [c+v(.015-.004*i+.01*sin(10*t+.8*i),
                      .011-.12*t+.009*i, s*(.064+.008*sin(12*t+i))) for t in np.linspace(0,1,18)]
            lock(m, head, spiral, np.linspace(.0031, .00028, 18), i+s, 6)
        ear = c+v(-.004, -.027, .063*s)
        m.tube(head, BRASS, ear, ear-.044*Y, .003, n=6, finish=13)
        m.oval(head, SHINE, ear-.045*Y, (.007, .013, .008), 7, 13)
    if queen:
        m.loft(head, BRASS, [(c+.031*Y, .078, .079, INLAY), (c+.039*Y, .082, .083, SHINE),
               (c+.052*Y, .085, .084), (c+.058*Y, .089, .086, SHINE)], 56, 13, smooth=3)
        for i in range(11):
            a = tau*i/11
            out = v(cos(a), 0, sin(a))
            u = np.cross(Y, out)
            p = c+.083*out+.053*Y
            tip = p+(.061+.05*max(0, cos(3*a)))*Y+.017*out
            m.loft(head, BRASS, [(p, .026, .008), (p+.013*Y, .023, .012, INLAY),
                   (.47*p+.53*tip, .01, .007, SHINE), (tip, .001, .001)], 12, 13, Y, u, smooth=3)
            for s in SIDES:
                path = [p+.027*s*u, p+.017*s*u+.022*Y+.008*out,
                      p+.009*s*u+.021*Y+.009*out, p+.013*s*u+.015*Y+.008*out,
                      p+.019*s*u+.017*Y+.009*out]
                cord(m, head, path, [.004, .003, .003, .002, .001], BRASS, 13, 8, smooth=4)
            m.oval(head, SHINE, .34*p+.66*tip+.006*out, (.004, .005, .004), 8, 13)
        jewel(m, head, c+v(.097, .086), .039, True)
    fit_head(m, first, c, True)


def muscle(m, joint, skin, rings, finish, direction, guide):
    # Interpolate the profile and keep the original elbow weight transitions.
    steps = 4
    shape = curved_sections([r[:4] for r in rings], steps, skin)
    weights = [row[4] if len(row) > 4 else joint for row in rings]
    start = len(m.xyz)
    n = 36
    m.loft(joint, skin, [(*row, weights[round(i/steps)])
           for i, row in enumerate(shape)], n, finish, direction, guide)
    # Model the paired flexors and extensor behind the upper arm. Two
    # grooves leave the deltoid at the shoulder and merge at the elbow.
    for i, (p, rx, rz, colour) in enumerate(shape):
        t = i/(len(shape)-1)
        for j in range(n):
            a = tau*j/n
            u, z = cos(a), sin(a)
            groove = exp(-((u-.39)/.172)**2-((t-.53)/.22)**2)
            biceps = exp(-((u-.9)/.38)**2-((t-.56)/.179)**2)
            tendon = exp(-((z-.32*sin(4*t))/.155)**2-((t-.75)/.22)**2)
            delta = .125*biceps-.069*groove+.038*tendon
            if finish == SKIN:
                delta *= .5
            idx = start+i*n+j
            m.xyz[idx] += delta*(m.xyz[idx]-p)


def cuirass_arm(m, upper, fore, wrist, shoulder, elbow, hand, skin, finish, r, bright):
    # The deltoid rounds over the outer arm. Let the brachialis narrow
    # at the hinge and the flexors twist toward the inside of the wrist.
    axis = unit(elbow-shoulder)
    side = Z*np.sign(shoulder[2])
    fore_axis = unit(hand-elbow)
    front = fore_axis-axis*(axis @ fore_axis)
    front = unit(front)
    pivot = blend(upper, fore, .48)
    muscle(m, upper, skin, [(shoulder-.82*r*axis, .44*r, .35*r),
           (shoulder-.57*r*axis, 1.02*r, 1.04*r),
           (shoulder-.16*r*axis, 1.33*r, 1.28*r, bright),
           (shoulder+.32*r*axis, 1.29*r, 1.25*r),
           (shoulder+.69*r*axis, 1.12*r, 1.13*r),
           (.56*shoulder+.44*elbow+.08*r*front, 1.15*r, 1.05*r, bright),
           (.39*shoulder+.61*elbow+.105*r*front, 1.18*r, 1.02*r),
           (.23*shoulder+.77*elbow, .906*r, .89*r),
           (elbow-.32*r*axis, .81*r, .78*r, skin, blend(upper, fore, .22)),
           (elbow, .76*r, .72*r, skin, pivot),
           (elbow+.34*r*axis, .49*r, .54*r, skin, fore)], finish, axis, front)
    muscle(m, fore, skin, [(elbow-.48*r*fore_axis, .58*r, .57*r, skin, pivot),
           (elbow+.13*r*axis, .75*r, .79*r, skin, pivot),
           (elbow+.45*r*fore_axis, .86*r, .87*r),
           (elbow+.82*r*fore_axis+.06*r*side, .99*r, 1.01*r, bright),
           (.6*elbow+.4*hand, .984*r, .97*r), (.43*elbow+.57*hand, .849*r, .87*r),
           (.22*elbow+.78*hand, .622*r, .67*r, skin, blend(fore, wrist, .32)),
           (hand, .49*r, .56*r, skin, wrist)], finish, fore_axis, side)


def shell_arm(m, joint, shoulder, s, titan):
    k = 1.16 if titan else .76
    # Overlapping dished pauldrons. Lower the lip across the outer arm,
    # leaving a cutout in front of the shoulder when the weapon comes up.
    for i in reversed(range(4 if titan else 3)):
        q = shoulder+k*v(0, .027-.034*i, (.015 if titan else .029)*i*s)
        start = len(m.xyz)
        rows = [(-.015, .084, INLAY), (-.012, .087, SHINE), (-.008, .086, BRASS),
              (-.006, .082, INLAY), (.001, .08, STEEL), (.019, .065, SILVER),
              (.032, .042, STEEL), (.038, .013, DARK)]
        size = 1-.062*i
        m.loft(joint, STEEL, [(q+k*t*Y, k*radius, k*radius*.94, tone)
                            for t, radius, tone in rows], 48, 13, smooth=3)
        for j in range(start, len(m.xyz)):
            a = tau*(j-start)/48
            outer = max(0, -s*sin(a))
            level = (j-start)//48/21
            m.xyz[j][0] *= size
            m.xyz[j][1] -= k*(.038*outer**2-.006*cos(a)**6)*(1-level)
            m.xyz[j][2] += k*(.015-.003*i)*outer*s
        for a in (.25, .94, 1.57, 2.21, 2.89):
            p = q+k*v(.084*size*cos(a), -.004-.031*sin(a)**2, (.092-.003*i)*s*sin(a))
            m.oval(joint, BRASS, p, k*v(.004, .004, .004), 8, 13)
        if i == 0:
            path = [q+k*v(.072*cos(a), .013-.016*sin(a)**2, .077*s*sin(a))
                  for a in np.linspace(-.19, 3.33, 30)]
            cord(m, joint, path, .004*k, BRASS, 13)


def gauntlet(m, fore, elbow, hand, r, titan):
    d = unit(hand-elbow)
    count = 36
    m.loft(fore, STEEL, [(elbow+.78*r*d, 1.15*r, 1.12*r, INLAY),
             (elbow+.89*r*d, 1.21*r, 1.19*r, SHINE),
             (elbow+1.04*r*d, 1.2*r, 1.19*r, BRASS),
             (elbow+1.21*r*d, 1.16*r, 1.15*r),
             (hand-1.16*r*d, .78*r, .8*r),
             (hand-1.03*r*d, .79*r, .81*r, BRASS),
             (hand-.89*r*d, .82*r, .84*r, SHINE),
             (hand-.78*r*d, .8*r, .81*r, INLAY)], count, 13, d, Z, smooth=3)
    z = unit(np.cross(d, X))
    x = np.cross(z, d)
    for i in range(5):
        a = tau*i/5
        u = x*cos(a)+z*sin(a)
        m.vane(fore, elbow+r*(1.16*u+1.07*d), hand+r*(.79*u-1.03*d),
               .13*r, u, BRASS, SHINE, 13, .4)


def sabre(m, wrist, hand, s, lower, d):
    # Hollow-ground curved steel, spine and cutting bevel along the whole arc.
    u = unit(v(.66, -.05, -.74*s)-d*np.dot(d, v(.66, -.05, -.74*s)))
    normal = np.cross(d, u)
    guard = hand+d*.066
    m.tube(wrist, LEATHER, hand-.072*d, guard, .012, n=20, finish=7)
    for t in (-.062, -.046, .048, .062):
        p = hand+t*d
        m.tube(wrist, BRASS, p-.003*d, p+.003*d, .015, n=9, finish=13)
    m.loft(wrist, BRASS, [(hand+t*d, r, r, col) for t, r, col in
           [(-.103, .006, INLAY), (-.089, .019, BRASS), (-.081, .018, SHINE), (-.069, .012, INLAY)]], 20, 13, d, u, smooth=3)
    m.loft(wrist, BRASS, [(guard+t*u+abs(t)*.32*d, r, .013, col) for t, r, col in
           [(-.057, .004, SHINE), (-.042, .011, BRASS), (-.024, .012, INLAY),
            (0, .025, BRASS), (.024, .012, INLAY), (.042, .011, BRASS), (.057, .004, SHINE)]], 16, 13, u, d, smooth=4)
    for sign in SIDES:
        m.oval(wrist, SHINE, guard+.013*normal*sign, (.01, .012, .01), 6, 13)
        p = guard+.037*sign*u
        cord(m, wrist, [p, p+.024*d-.009*sign*u, p+.049*d-.027*sign*u],
             [.005, .006, .003], BRASS, 13, smooth=5)
    n = 8
    first = len(m.xyz)
    length = .423 if lower else .462
    for i in range(41):
        t = i/40
        p = guard+t*length*d+.137*t*t*u
        width = .019*(1+.18*sin(pi*t)-.978*t**3.8)
        tangent = unit(length*d+.274*t*u)
        edge = unit(np.cross(normal, tangent))
        for x, z, col in [(1, 0, 'fafbff'), (.72, .19, SILVER), (-.15, .28, STEEL), (-.85, .14, DARK),
                        (-1, 0, SHINE), (-.85, -.14, DARK), (-.15, -.28, STEEL), (.72, -.19, SILVER)]:
            m.point(wrist, p+width*(x*edge+z*normal), col, METAL)
        if i:
            m.join(first+(i-1)*n, n)
    cap(m, first, n)


def finger(m, wrist, path, widths, guide, skin, finish, nail=None):
    """The back of the finger flattens at each joint, the pad stays round."""
    base = colour(skin)
    shade = colour('ac8f89' if finish == SKIN else OXIDE)
    sections = list(interpolate([(*p, r) for p, r in zip(path, widths)], 3))
    start = len(m.xyz)
    n = 12
    for i, row in enumerate(sections):
        point = row[:3]
        tangent = unit(sections[min(i+1, len(sections)-1)][:3]-sections[max(i-1, 0)][:3])
        guide = unit(guide-tangent*(tangent @ guide))
        normal = np.cross(tangent, guide)
        joint = max(0, cos(pi*i/3))**4
        for j in range(n):
            x, z = cos(tau*j/n), sin(tau*j/n)
            edge = (.34*joint+.16)*abs(x)**2
            shape = 1+.067*joint-.073*x**4
            p = point+max(.0002, row[3])*(shape*x*guide+z*(.966+.071*x*x)*normal)
            m.point(wrist, p, base+(shade-base)*edge, finish)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)
    if nail is None:
        return
    axis = unit(path[-1]-path[-3])
    nail = unit(nail-axis*(nail @ axis))
    across = np.cross(nail, axis)
    radius = widths[-3]
    tint = 'd8b4ac' if finish == SKIN else OXIDE
    bed = 'e4c9bf' if finish == SKIN else CAST
    tip = 'f7e1d5' if finish == SKIN else PALE
    origin = path[-3]+radius*.77*nail
    m.loft(wrist, bed, [(origin+radius*(x*axis+z*nail), radius*w, radius*.17, paint)
           for x, z, w, paint in [(-.08, .02, .29, tint), (.16, .08, .67, bed),
              (.76, .11, .645, bed), (1.3, .04, .56, tip), (1.48, .01, .38, tip)]],
           10, finish, axis, across)


def grasp(m, wrist, hand, d, s, skin, finish, k):
    giant = finish == METAL
    if giant:
        # Index knuckle forward, little finger trailing. The knuckles point
        # down in the Colossus painting, the thumb curls back over the index.
        d = unit(v(.705, .276, -.665*s))
        f = unit(-Y+d[1]*d)
    else:
        f = unit(X-(X @ d)*d)
    side = unit(np.cross(f, d))
    if side[2]*s < 0:
        side = -side
    def at(x, y, z):
        if giant:
            x *= .94
            z *= .82
        return hand+k*.001*(x*f+y*d+z*side)
    if giant:
        # The thenar pad fills the space a sword occupies in the Naga fist.
        m.loft(wrist, skin, [(at(-3, y, -1), a*k*.001, b*k*.001) for y, a, b in
               [(-29, 8, 6), (-21, 17, 12), (5, 20, 15), (22, 19, 16),
                (30, 16, 15), (36, 11, 10), (40, 4, 4)]], 16, finish, d, f, smooth=3)
    m.loft(wrist, skin, [(at(x, y, z), w*k*.001, h*k*.001) for x, y, z, w, h in
           [(-39, 3, 5, 14, 13), (-31, 1, 8, 21, 17), (-22, -2, 12, 29, 17),
            (-9, -3, 18, 33, 14), (3, -2, 21, 32, 10), (9, -1, 21, 23, 5)]],
           20, finish, f, d, smooth=3)
    for j in range(4):
        y = (24.4, 7.6, -8.7, -23.8)[j]
        delta = (-.8, 1.4, -1.6, -6.8)[j]
        bulk = (1, 1.03, .97, .86)[j]
        depth = (1.7, 2.8, 1, -2)[j]
        # Raise four separate metacarpals under the back of the hand.
        cord(m, wrist, [at(-29, .55*y, 21), at(-20, .79*y, 26),
             at(-10, y, 29+depth), at(0, y, 27+depth)],
             k*np.array([.0012, .0029, .0034, .0053]), skin, finish, 7, d, smooth=3)
        path = [at(x+delta, y+t+(.08-.047*j)*z, z+depth*max(0,z)/25)
                for x, t, z in [(-10, 0, 23), (1, 0, 26), (10, 0, 24), (18, 0, 19),
                 (22, -.6, 12), (23, -1, 3), (22, -1, -5), (18, -.4, -13),
                 (12, 0, -17), (4, 0, -19), (-2, 1, -18), (-6, 2, -15)]]
        finger(m, wrist, path, k*bulk*.001*np.array([8.2, 9.4, 7.8, 8.6, 7.9, 7.3,
               8.2, 7.4, 7.1, 7.2, 6, 2.8]), d, skin, finish, -side)
    path = [at(x, y, z) for x, y, z in [(-26, 13, 4), (-21, 22, -7), (-14, 30, -17),
            (-3, 33, -24), (6, 31, -27), (12, 25, -27), (16, 17, -25), (17, 12, -24)]]
    if giant:
        path = [at(x, y, z) for x, y, z in [(-27, 13, 1), (-19, 26, -4), (-11, 35, -7),
                (1, 39, -11), (11, 39, -14), (19, 32, -21), (22, 20, -23), (22, 14, -24)]]
    finger(m, wrist, path, k*.001*np.array([15, 14, 12.5, 11.6, 10.3, 10.1, 8, 4]),
           f, skin, finish, -side)


def palm(m, wrist, hand, d, side, skin, finish, k):
    across = unit(np.cross(d, side))
    out = np.cross(d, across)
    # The dorsum faces outwards from the body, palm faces the coils.
    if out @ side < 0:
        out = -out
    def at(x, y, z):
        return hand+k*.001*(x*d+y*across+z*out)
    m.loft(wrist, skin, [(at(x, 0, z), w*k*.001, h*k*.001) for x, z, w, h in
           [(-34, 0, 17, 15), (-19, 0, 21, 15), (-6, -1, 26, 15),
            (8, 0, 29, 13), (19, 0, 30, 11), (29, 0, 27, 8), (34, 0, 19, 4)]],
           22, finish, d, across, smooth=3)
    for i in range(4):
        y = (i-1.5)*14
        length = (62, 67, 61, 49)[i]
        spread = (-.245, -.053, .105, .31)[i]
        curl = (11, 18, 24, 27)[i]
        cord(m, wrist, [at(-24, .45*y, 10), at(-2, .78*y, 12),
             at(15, .95*y, 11), at(27, y, 6)], [.002*k, .0026*k, .0022*k, .0035*k],
             skin, finish, 7, across, smooth=3)
        path = [at(24+t*length, y+spread*length*t, -curl*t*t+2.3*sin(6*t))
                for t in (0, .13, .32, .44, .54, .66, .76, .83, .95, 1)]
        finger(m, wrist, path, k*(1-.05*i)*.001*np.array([8.1, 7.4, 6.5, 7.2, 6.4,
               5.9, 6.15, 5.66, 4.9, 2.1]), across, skin, finish, out)
    path = [at(x, y, z) for x, y, z in [(-14, -12, -3), (-4, -23, -5), (6, -30, -10),
            (15, -33, -17), (23, -38, -20), (31, -44, -21), (37, -49, -19), (40, -51, -18)]]
    finger(m, wrist, path, k*.001*np.array([13, 12, 10.5, 9.9, 8.4, 8, 6, 3]),
           out, skin, finish, -across)


def naga_arm(m, upper, fore, wrist, a, b, p, queen, s, lower):
    cuirass_arm(m, upper, fore, wrist, a, b, p, PEARL, SKIN, .032, 'f1e2db')
    gauntlet(m, fore, b, p, .0355, False)
    if not lower:
        shell_arm(m, upper, a, s, False)
    if queen or not lower:
        # Cant the inverted pair outboard to clear the wide return coil.
        d = unit(v(.12, -1 if lower else 1, s*(.68 if lower else .42)))
        grasp(m, wrist, p, d, s, PEARL, SKIN, .892)
        sabre(m, wrist, p, s, lower, d)
    else:
        palm(m, wrist, p, unit(p-b), s*Z, PEARL, SKIN, .892)


def giant_leg(m, thigh, shin, foot, hip, knee, ankle, s, titan):
    leg = len(m.xyz)
    # Raise the vastus medialis on the inside of the knee and the lateral
    # head of the calf farther up the shank. The patella keeps shared weights.
    n = 48
    start = len(m.xyz)
    rows = [(0, .039, .037, 0), (.1, .043, .039, -.002), (.25, .048, .042, -.008),
          (.44, .065, .054, -.02), (.56, .072, .062, -.023), (.66, .071, .061, -.021),
          (.79, .064, .055, -.015), (.91, .055, .05, .002), (.98, .058, .053, .005),
          (1.05, .061, .055, .006), (1.17, .063, .056, .003), (1.27, .074, .063, .009),
          (1.44, .084, .07, .011), (1.65, .095, .075, .005), (1.81, .095, .079, -.002),
          (2, .081, .073, 0)]
    for i, (t, rx, rz, shift) in enumerate(interpolate(rows, 4)):
        centre = ankle+(knee-ankle)*min(1, t)+(hip-knee)*max(0, t-1)+shift*X
        joint = blend(shin, thigh, np.clip((t-.86)/.28, 0, 1))
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            medial = exp(-((t-1.23)/.17)**2-((s*z+.54)/.33)**2)
            quad = exp(-((t-1.52)/.36)**2-((s*z-.21)/.52)**2)
            crest = exp(-((t-.57)/.35)**2-((s*z+.14)/.28)**2)
            patella = exp(-((t-1)/.115)**2-(z/.52)**2)
            bulge = (medial*.012+quad*.015+crest*.007+patella*.011)*max(0, x)
            calf = .008*exp(-((t-.6-.09*s*z)/.22)**2)*abs(z)*max(0, -x)
            q = centre+v(x*rx+bulge-calf, 0, z*rz)
            m.point(joint, q, PALE if bulge > .011 else CAST, METAL)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)
    axis = unit(knee-ankle)
    if titan:
        # Draw the top of the greave to an outer point behind the knee.
        start = len(m.xyz)
        rows = [(.045, .048, .044, INLAY), (.056, .05, .047, SHINE), (.076, .05, .047, BRASS),
              (.096, .05, .046, STEEL), (.33, .061, .055, STEEL), (.56, .077, .068, STEEL),
              (.63, .079, .07, BRASS), (.646, .08, .07, SHINE), (.667, .079, .069, INLAY),
              (.687, .078, .068, STEEL), (.8, .071, .064, STEEL), (.847, .07, .063, BRASS),
              (.866, .071, .065, SHINE), (.88, .07, .063, INLAY)]
        for i, (t, rx, rz, tone) in enumerate(rows):
            p = ankle+t*(knee-ankle)-.018*sin(pi*t)*X
            for j in range(n):
                x, z = cos(tau*j/n), -sin(tau*j/n)
                arc = .022*x if t < .6 else .044*z*s+.026*x
                y = arc*(.55 if .6 < t < .7 else 1)
                m.point(shin, p+v(rx*x+.015*max(0, x)**10, y, rz*z),
                        BRASS if j == 0 else tone, 13)
            if i:
                m.join(start+(i-1)*n, n)
        cap(m, start, n)
    else:
        for i in range(5):
            p = ankle+.015*i*axis
            d = unit(axis+.26*(-1)**i*X)
            r = .046+.001*i
            m.loft(shin, LEATHER, [(p+t*d, r+b, r+b-.003, tone) for t, b, tone in
                    [(-.013, -.002, DARK), (-.009, .003, '736459'), (.008, .002, LEATHER),
                     (.011, -.001, DARK)]], 28, 7, d, X, smooth=2)
    sandal(m, foot, ankle, s, titan)
    for p in m.xyz[leg:]:
        # Follow the bend instead of widening the knee and the ankle.
        t = np.clip((p[1]-ankle[1])/(knee[1]-ankle[1]), 0, 2)
        centre = ankle+(knee-ankle)*min(1,t)+(hip-knee)*max(0,t-1)
        p[0] += .09*(centre[0]-p[0])
        p[2] += .09*(centre[2]-p[2])


def interpolate(rows, steps):
    values = np.asarray(rows)
    for i, (p, q) in enumerate(zip(values, values[1:])):
        a = .5*(q-values[max(0, i-1)])
        b = .5*(values[min(len(rows)-1, i+2)]-p)
        for j in range(steps):
            t = j/steps
            yield p+(q-p)*t*t*(3-2*t)+t*(1-t)*((1-t)*a-t*b)
    yield values[-1]


def sandal(m, foot, ankle, s, titan):
    d = unit(X+s*.31*Z)
    z = np.cross(d, Y)
    c = ankle-.066*Y
    # The sole narrows underneath the arch, broadens over the ball.
    profile = [(-.053, .011), (-.044, .033), (-.025, .042), (.019, .043),
             (.059, .046), (.091, .057), (.118, .054), (.141, .043), (.153, .015)]
    m.loft(foot, LEATHER, [(c+x*d+.009*Y, r, .009, OXIDE) for x, r in profile],
           24, 7, d, z, smooth=3)
    m.loft(foot, CAST, [(c+x*d+y*Y, r, h) for x, y, r, h in
           [(-.047, .042, .016, .018), (-.031, .047, .034, .033), (-.006, .052, .044, .041),
            (.021, .045, .042, .034), (.064, .037, .046, .023),
            (.09, .032, .05, .018), (.108, .029, .045, .013)]], 28, METAL, d, z, smooth=3)
    for i in range(5):
        r = .0125-.00115*i
        p = c+.096*d+.029*Y+s*z*(-.036+i*.019)
        m.loft(foot, CAST, [(p+d*x*(1-.09*i), r*b, r*b*.93, tone)
                for x, b, tone in [(0, .75, OXIDE), (.016, 1, CAST), (.028, .89, OXIDE),
                                 (.044, 1, CAST), (.049, .81, PALE), (.051, .29, CAST)]],
                12, METAL, d, z, smooth=2)
    for i, (x, h, w) in enumerate(((.013, .079, .048), (.049, .066, .048), (.087, .054, .054))):
        for j in range(2 if titan else 1):
            path = [c+d*(x+.021*(1-sin(a))+.009*j)+z*w*cos(a)+
                  Y*(.016+(h-.016+.002*j)*sin(a)) for a in np.linspace(0, pi, 21)]
            start = len(m.xyz)
            for k, p in enumerate(path):
                a = k*pi/20
                normal = z*cos(a)+Y*sin(a)
                for u, v0 in [(-1, -1), (1, -1), (1, .5), (.9, 1), (-.9, 1), (-1, .5)]:
                    m.point(foot, p-d*u*(.003 if j else .013)+.005*v0*normal,
                            SHINE if j else STEEL if titan else LEATHER, 13 if titan else 7)
                if k:
                    m.join(start+(k-1)*6, 6)
            cap(m, start, 6)


def giant_torso(m, spine, titan):
    body = len(m.xyz)
    rows = [(.468, .097, .083, .133), (.52, .111, .112, .145), (.59, .094, .1, .116),
          (.654, .105, .112, .125), (.721, .118, .119, .146), (.782, .131, .121, .169),
          (.838, .142, .133, .195), (.887, .135, .12, .199), (.916, .119, .103, .188),
          (.941, .098, .086, .146), (.965, .067, .066, .084),
          (.99, .047, .058, .053), (1.016, .038, .054, .047),
          (1.045, .032, .059, .05), (1.074, .022, .049, .046)]
    # Extend the trapezius directly into the throat. The original skull
    # follows the spine in this rig and is created just after this loft.
    skull = len(m.joints)
    # Continuous anatomy under the cast surface. Offset the creases at the
    # centreline so left and right abdominal insertions are not identical.
    start = len(m.xyz)
    cast, light, recess = map(colour, (CAST, PALE, OXIDE))
    n = 80
    for i, (y, rear, front, span) in enumerate(interpolate(rows, 6)):
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            f = abs(z)
            height = y+.027*f**3*exp(-((y-.8)/.08)**2)
            centre = .29+.16/(1+exp(-90*(y-.79)))
            line = exp(-(f/.063)**2)
            ridge = exp(-((f-centre)/.426)**4)
            chest = exp(-((y-.844)/.052)**2)
            pectoral = .032*chest*ridge
            clavicle = .01*exp(-((y-.922-.005*sin(4*f))/.009)**2-((f-.44)/.41)**4)
            abs_y = y+.014*z+.016*f*f
            relief = sum(.021*exp(-((abs_y-h)/.029)**2) for h in (.619, .68, .741))
            oblique = exp(-((f-.72)/.18)**2-((y-.734)/.092)**2)
            cut = exp(-((y-.792)/.009)**2-((f-.43)/.41)**4)
            # Back muscles fan from the spine to the shoulder blades.
            back = exp(-((f-.49)/.29)**2-((y-.854)/.116)**2)
            depth = x*rear-.018*back+.009*line if x < 0 else x*front+max(0, x)**.5*(
                pectoral+relief*ridge+.017*oblique-.004*line-.008*cut+clavicle)
            shade = cast+.4*min(1,line+cut)*(recess-cast)
            shade += min(.42,9*(pectoral+relief*ridge))*(light-cast)
            joint = blend(0, spine, np.clip((y-.491)/.122, 0, 1))
            lateral = span
            if y > .93:
                t = (y-.93)/.144
                scm = exp(-((x-1.16+1.39*t)/.18)**2)*sin(t*pi)
                depth += .011*x*scm+.005*max(0, x)**10*exp(-((t-.59)/.12)**2)
                lateral += .008*scm
                shade = shade*(1-.33*t+.16*scm)
                joint = blend(spine, skull, np.clip((t-.38)*1.45, 0, 1))
            m.point(joint, v(depth, height, lateral*z), shade, METAL)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)
    for s in SIDES:
        if titan:
            cord(m, spine, [v(.097, .921, .009*s), v(.109, .921, .046*s), v(.099, .923, .087*s),
                 v(.075, .923, .132*s), v(.013, .916, .179*s)],
                 [.004, .009, .009, .008, .003], BRASS, 13, 12, smooth=4)
            for i in range(3):
                y = .635+.047*i
                cord(m, spine, [v(.106+i*.005, y, .061*s), v(.093+i*.004, y+.016, (.089+.009*i)*s),
                     v(.062, y+.044, (.113+i*.013)*s), v(.018, y+.074, (.141+.018*i)*s)],
                     [.002, .006, .007, .002], BRASS, 13, 10)
    m.vane(spine, v(-.148, .856), v(-.12, .537), .065, -X, '2847aa', '385dca', TEAM, .06)
    giant_kilt(m, titan)
    # Raise the belt to the iliac crest and narrow the trunk in relation
    # to the legs. The flexible kilt and its bindings move together.
    for p in m.xyz[body:]:
        waist = exp(-((p[1]-.57)/.205)**2)
        p[2] *= .908-.061*waist
        p[0] *= .924-.071*waist
        p[1] += .047*waist


def giant_kilt(m, titan):
    # Gathered hide cut high above the outside of each thigh.
    n = 112
    first = len(m.xyz)
    for i in range(15):
        t = i/14
        for j in range(n):
            a = tau*j/n
            x, z = cos(a), -sin(a)
            hem = .329 if titan else .348+.143*min(1, 1.71*abs(z))
            folds = (.006*cos(16*a+2*t)+.004*sin(9*a-2*t)+.003*cos(21*a))
            w = 1.0 if titan else 1-.56*abs(z)
            radius = folds+.153+.072*w*(1-t)
            y = hem+(.541-hem)*t+folds*(1-t)
            m.point(0, v((radius-.029)*x, y, radius*z), '554741' if folds < 0 else '766861', 7)
        if i:
            m.join(first+(i-1)*n, n)
    # The slit skirt must follow the raised hem on both sides, rather than
    # stretching a fan of triangles from the front tab to the knees.
    lip = len(m.xyz)
    for j in range(n):
        p = m.xyz[first+j]
        m.point(0, p*v(.954, 1, .954)+.004*Y, DARK, 7)
    for j in range(n):
        k = (j+1)%n
        m.tris.extend([(lip+j, lip+k, first+j), (lip+k, first+k, first+j)])
    if titan:
        for i in range(20):
            for layer in (0, 1):
                a = tau*(i+.5*layer)/20
                d = v(cos(a), 0, sin(a))
                side = np.cross(Y, d)  # outward winding across the plates
                start = len(m.xyz)
                # Raised centre crease with a rounded turned-back gold border.
                cross = [(-1, 0, INLAY), (-.98, .005, BRASS), (-.91, .008, SHINE),
                       (-.8, .008, BRASS), (-.74, .005, OXIDE), (-.2, .01, CAST),
                       (0, .013, PALE), (.2, .01, CAST), (.74, .005, OXIDE), (.8, .008, BRASS),
                       (.91, .008, SHINE), (.98, .005, BRASS), (1, 0, INLAY), (0, -.006, DARK)]
                for k, t in enumerate((0, .03, .075, .11, .21, .38, .73, .96, 1)):
                    w = .037-.01*t-.004*layer
                    p = (.236-.074*t-.013*layer)*d-.026*t*d[0]*X
                    y = .354+.086*layer+(.19-.086*layer)*t
                    for u, lift, tone in cross:
                        q = p+side*w*u+lift*d+Y*(y-.025*max(0, 1-abs(u))*(1-t)**5)
                        m.point(0, q, (INLAY, SHINE, BRASS)[k] if k < 3 else tone, 13)
                    if k:
                        m.join(start+(k-1)*len(cross), len(cross))
                cap(m, start, len(cross))
    rows = [(.511, .157, OXIDE), (.515, .165, SHINE), (.525, .165, BRASS),
          (.533, .161, CAST), (.565, .149, CAST), (.571, .151, BRASS), (.578, .149, SHINE), (.583, .144, INLAY)]
    start = len(m.xyz)
    m.loft(0, LEATHER, [(y*Y, r-.018, r, tone if titan else ('837465' if tone == SHINE else LEATHER))
           for y, r, tone in rows], 64, 13 if titan else 7, smooth=2)
    if titan:
        for j in range(start, len(m.xyz)):
            m.xyz[j][1] -= .033*max(0, cos(tau*(j-start)/64))**6
    else:
        for i in range(18):
            a = tau*(i+.5)/18
            m.oval(0, OXIDE, v(.139*cos(a), .548, .156*sin(a)), (.006, .006, .006), 8, METAL)
        buckle = [v(.142, .52, -.034), v(.142, .52, .034), v(.133, .576, .034),
                v(.133, .576, -.034), v(.142, .52, -.034)]
        cord(m, 0, buckle, .005, PALE, METAL, 9)
        m.tube(0, OXIDE, v(.142, .546, -.034), v(.144, .546, .018), .004, n=9, finish=METAL)


def helmet(m, head, plume, c, titan):
    first = len(m.xyz)
    trim = BRASS if titan else OXIDE
    rows = [(.014, .081, .073, OXIDE), (.016, .09, .078, trim), (.021, .092, .079, SHINE if titan else PALE),
          (.028, .091, .078, trim), (.033, .088, .076, CAST), (.058, .081, .07, PALE),
          (.076, .067, .058, CAST), (.092, .047, .039, CAST), (.1, .022, .021, trim), (.103, .002, .002, trim)]
    start = len(m.xyz)
    m.loft(head, CAST, [(c+t*Y-.009*X, rx, rz, tone) for t, rx, rz, tone in rows], 48, 13, smooth=3)
    for p in m.xyz[start:]:
        p[1] -= .055*max(0, (c[0]+.01-p[0])/.11)**2
    for s in SIDES:
        side = s*Z
        q = c+.062*side
        m.loft(head, CAST, [(q+x*X+y*Y, .008, r, tone) for x, y, r, tone in
               [(.036, -.076, .005, trim), (.031, -.072, .022, trim), (.022, -.061, .026, CAST),
                (.006, -.028, .028, CAST), (.003, .005, .033, PALE), (.004, .028, .041, trim)]],
               22, 13, Y, Z, smooth=3)
        cord(m, head, [q+v(x, y, .005*s) for x, y in
             [(.044, -.074), (.048, -.059), (.036, -.022), (.037, .013), (.044, .018)]],
             .004, trim, 13, 9, smooth=3)
        m.loft(head, trim, [(q+side*t, .022*b, .022*b, col) for t, b, col in
               [(.002, .9, OXIDE), (.01, 1, trim), (.013, .95, PALE), (.014, .79, OXIDE),
                (.015, .61, trim), (.021, .29, PALE)]], 20, 13, side, X)
        for i in range(21):
            p = c+v(-.083+.003*i, -.001, s*i*.003)
            path = [p-.02*t*X-(.083+.014*sin(i))*t*Y+
                    .008*sin(7*t+.6*i)*side+.004*cos(8*t+i)*X for t in np.linspace(0, 1, 17)]
            lock(m, head, path, [.009*(1-.96*(k/16)**3) for k in range(17)], i, 12, True)
    if titan:
        # Gilded comb and a tapering horsehair fan combed behind the nape.
        p = c+v(-.018, .024)
        m.loft(head, BRASS, [(c+v(-.025, .071), .069, .023, INLAY),
               (c+v(-.028, .088), .071, .025), (c+v(-.034, .112), .059, .021, SHINE)],
               26, 13, smooth=3)
        for s in SIDES:
            path = [p+.111*v(cos(a), sin(a), .178*s) for a in np.linspace(.92, 3.33, 46)]
            cord(m, plume, path, .011, BRASS, 13, 12)
        # Short bristles under the longer crest remove gaps when viewed
        # edge-on. The outer strands sweep back and drop under their own weight.
        for i in range(169):
            a = .895+2.42*i/168
            path = []
            radii = []
            length = .124+.023*sin(i*1.63)+.012*cos(i*3.1)
            for t in np.linspace(0, 1, 16):
                angle = a+.31*t*t+.025*sin(i*.68+t*5)
                r = .102+length*t
                path.append(p+r*v(cos(angle), sin(angle))-.024*t*X-.044*t*t*Y+
                            .019*sin(i*1.72+.57*t)*Z)
                radii.append((.006+.005*sin(t*pi))*(1-.956*t**7))
            lock(m, plume, path, radii, i, 10, True)
    fit_head(m, first, c, False)


def giant_arm(m, upper, fore, wrist, shoulder, elbow, hand, titan, s, throw):
    # The elbow hangs just clear of the waist. Leave the casting hand
    # on the exact line between the forearm and the release socket.
    shoulder = shoulder*v(1,1,.902)
    elbow = elbow*v(1,1,.85 if not throw else .965)
    if not throw:
        hand = hand*v(1,1,.832)+.016*Y
    cuirass_arm(m, upper, fore, wrist, shoulder, elbow, hand, CAST, METAL, .057, PALE)
    axis = unit(hand-elbow)
    if titan:
        gauntlet(m, fore, elbow, hand, .058, True)
        if not throw:
            shell_arm(m, upper, shoulder, s, True)
        else:
            d = unit(elbow-shoulder)
            for i in range(3):
                q = shoulder+(.023+.027*i)*d
                r = .079-.004*i
                m.loft(upper, STEEL, [(q-.019*d, r, r), (q, r+.002, r+.002),
                        (q+.007*d, r+.003, r+.003, SHINE), (q+.011*d, r, r, INLAY)],
                        36, 13, d, Z, smooth=2)
    else:
        for i in range(5):
            p = hand-(.044+.022*i)*axis
            d = unit(axis+.13*X*(-1)**i)
            r = .045+.0057*i
            m.loft(fore, LEATHER, [(p+t*d, r+b, r+b, tone) for t, b, tone in
                    [(-.017, 0, DARK), (-.012, .003, '786859'), (.011, .002, LEATHER),
                     (.016, -.003, DARK)]], 28, 7, d, Z, smooth=2)
    if throw:
        palm(m, wrist, hand, axis, -Z, CAST, METAL, 1.45)
        start = hand+v(.058, .071)
        end = start+v(.247, .148)
        # Forks spring from the same stroke and taper to blue-white points.
        path = [start+(end-start)*i/20+v(.006*sin(i*3), .012*sin(i*2), .013*sin(i*7))
              for i in range(20)]+[end]
        cord(m, wrist, path, np.linspace(.009, .0015, 21), 'ceeaff', LIGHT, 9)
        for j in (2, 7, 10, 14):
            fork = [path[j]+v(.013*i, .008*i*(-1)**j+.008*sin(i*7), .009*sin(i*2+j)*i)
                  for i in range(6)]
            cord(m, wrist, fork, np.linspace(.004, .0005, 6), SKY, LIGHT, 7)
    else:
        grasp(m, wrist, hand, unit(Y-.14*X), s, CAST, METAL, 1.34)
