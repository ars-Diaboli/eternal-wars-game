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
    angle = .139 if naga else .105
    scale = .898 if naga else .915
    x, y, z = (np.array(m.xyz[first:])-c).T*scale
    centre = c+v(-.005, .006 if naga else .013)
    m.xyz[first:] = list(centre+np.column_stack((x*cos(angle)-y*sin(angle),
                                                 y*cos(angle)+x*sin(angle), z)))


def face(m, spine, head, c, naga):
    skin, shadow, lit = (PEARL, '9f8183', 'fff3eb') if naga else (CAST, OXIDE, PALE)
    finish = SKIN if naga else METAL
    # Neck muscles taper under the jaw and meet the sternum as one surface.
    start = len(m.xyz)
    n = 48
    neck = ([(0, .085), (.28, .067), (.49, .053), (.64, .037),
             (.71, .036), (.83, .042), (.95, .046), (1., .055)] if naga else
            [(0, .083), (.18, .064), (.34, .05), (.58, .045), (.83, .047), (1., .055)])
    flesh, recess = map(colour, (skin, shadow))
    for i, (t, radius) in enumerate(interpolate(neck, 5 if naga else 4)):
        centre = v(0, .881 if naga else .921)*(1-t)+(c+v(-.022, -.032))*t
        if naga:
            centre -= .014*sin(t*pi)*X
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            if naga:
                # The narrow cords fan from the collarbone beneath the ear.
                # Shape the hollow at the base of the throat between the two.
                scm = exp(-((x-1.6+1.93*t)/.19)**2)
                hollow = max(0, x)**8*exp(-((t-.53)/.155)**2)
                depth = radius+.005*scm-.006*hollow+.002*max(0, x)**9
                tone = flesh+(recess-flesh)*min(1, .84*t*t+.36*hollow-.29*scm)
                point = centre+depth*v(.78*x, 0, .684*z)
            else:
                scm = exp(-((x-.94+.84*t)/.21)**2)
                depth = radius+(.008*scm+.003*max(0, x)**9)*sin(t*pi)
                tone = flesh+(recess-flesh)*(.62*t*t+.13*(1-scm))
                point = centre+depth*v(x, 0, z)
            m.point(blend(spine, head, np.clip((t-.36)*1.6, 0, 1)), point, tone, finish)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)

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
    lip = colour('995859' if naga else '796961')
    seam = colour('5e3438' if naga else '52463f')
    n = 128
    for row, (y, front, rear, width) in enumerate(interpolate(profile, 5)):
        if not naga:
            width += 7*exp(-((y+64)/22)**2)+2
            front += 5*exp(-((y+66)/10)**2)
        for j in range(n):
            u, f = cos(tau*j/n), -sin(tau*j/n)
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
                brow = g(21, 8+.15*z, 17, 5.8)
                orbit = g(22, -2, 14, 7)
                cheek = g(28, -19, 19, 13) if naga else g(29, -17, 16, 10)
                hollow = g(34, -35, 11, 11)
                # Fine supraorbital fold and the groove along the lacrimal rim.
                crease = g(21, 3.8+.05*z, 10, 1.15)
                tear = g(17, -10-.28*(z-19), 9, 1.9)
                x -= .84*crease+(.51 if naga else 1.06)*tear
                cheek_plane = 5.2*cheek-1.45*hollow if naga else 7*cheek-3*hollow
                x += u*((3.2 if naga else 7)*brow-5*orbit+cheek_plane+2*g(0, 9, 10, 7))
                # Dorsum, tip, alae and septum are continuous with the cheek.
                bridge = g(0, -14, 6.4, 19)
                tip = g(0, -25, 7, 5.8)
                ala = g(8, -28, 4.6, 4)
                nostril = g(6.7, -30, 2.4, 1.52)
                x += (1 if naga else 1.19)*(10*bridge+12*tip+7*ala+5*g(0, -29, 3, 4)-3*nostril)
                x += 2.5*g(6, -35, 14, 13)+1.4*g(2.7, -36, 1.6, 4)-1.5*g(12-.6*(h+30), -36, 2, 9)
                # The lip seam dips at the commissures. Fade vermilion into
                # surrounding skin instead of drawing a separate outline.
                mouth = -45-(.0023 if naga else .004)*z*z+.44*sin(.29*z)
                size = 18.8 if naga else 21
                extent = exp(-(z/size)**4)
                line = extent*exp(-((h-mouth)/1.04)**2)
                upper = extent*exp(-((h-mouth-2.25-.8*sin(z*.32))/2.4)**2)
                lower = extent*exp(-((h-mouth+2.6)/2.7)**2)
                x += 3.3*upper+3.5*lower-1.6*line-1.6*g(0, -52, 10, 2.5)+1.4*g(0, -65, 11, 6)
                darken = min(.98, .32*crease+.2*tear+.6*orbit+.2*hollow+.16*g(0, -53, 12, 4)+nostril+.18*g(0, -31, 10, 3))
                paint = base+(dark-base)*darken+(bright-base)*(.25*cheek+.16*tip+.19*brow)
                if naga:
                    paint += (shadow_lid-paint)*(.5*g(24, 1, 15, 5)+.22*tear)
                paint += (lip-paint)*min(1, upper+lower)*(.96 if naga else .41)
                paint += (seam-paint)*min(1, line+nostril)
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
            return at(58-11*t+2.7*arc-1.3*w*w*arc,
                      -4+2.1*t+(3.65 if w>0 else 2.75)*w*arc,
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
                    tint = 'b27a2d' if naga else 'bda47d'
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
            weight = 1.43 if naga and lid==1 else 1
            cord(m, head, path, [weight*(.00045+.00042*sin(pi*f)) for f in t],
                 '402c2b' if naga and lid==1 else shadow, finish, 8, Y)
            cord(m, head, [p+.0024*lid*Y-.0021*X for p in path],
                 [.0014+.00165*sin(pi*f) for f in t], skin, finish, 10, Y)
        cord(m, head, [at(63, 5, 9*s), at(62, 8, 16*s), at(59, 12, 25*s),
             at(53, 13, 34*s), at(42, 9, 43*s)],
             [.0006, .00185, .00185, .0014, .0004] if naga else [.002, .0034, .0036, .003, .001],
             '403033' if naga else OXIDE, finish, 10, smooth=4)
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
    for i in range(-11, 12):
        path = []
        samples = 49
        for j in range(samples):
            t = j/(samples-1)
            a = 18*t+1.4*i
            q = v(-.118-.201*t-.034*sin(a)+.048*cos(7*t+i*.33),
                .045-t*(.443-.009*abs(i)+.048*sin(i))+.019*cos(16*t+.58*i),
                i*(.004+.009*t)+.025*sin(16*t+i))
            path.append(c+q)
        cord(m, hair, path, [.021*(1-.96*t**4) for t in np.linspace(0, 1, samples)],
             ['392932' if (i+j)%9 == 0 else ink if i%2 else '2b2026' for j in range(samples)], FUR, 10)
    for s in SIDES:
        for i in range(4):
            path = [c+v(.054, .045, 0), c+v(.049, .054-.007*i, .034*s),
                  c+v(.03, .045-.009*i, .059*s), c+v(.016, .017-.012*i, .069*s),
                  c+v(-.016, .005-.006*i, .074*s), c+v(-.047, .013-.01*i, .058*s)]
            cord(m, head, path, [.007, .014, .016, .009, .012, .007], '302229' if i%2 else ink, FUR, 12, smooth=4)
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
    # Individual waves break up the centre parting, then recede into
    # the long locks behind the ears.
    for s in SIDES:
        for i in range(7):
            a = .001*i
            path = [c+v(.054+a, .046, 0), c+v(.049+a, .041+.002*i, .025*s),
                    c+v(.04+.001*i, .029+.002*i, .049*s),
                    c+v(.024+.001*i, .019+.003*i, .065*s),
                    c+v(-.007, .014+.002*i, .072*s), c+v(-.068, .011, .058*s)]
            cord(m, head, path, [.001, .002, .003, .002, .003, .001],
                 '463339' if i%2 else '2b2026', FUR, 7, smooth=4)
        spiral = [c+v(.012+.014*sin(9*t), -.011-.119*t,
                      s*(.067+.007*sin(9*t+.9))) for t in np.linspace(0, 1, 24)]
        cord(m, head, spiral, np.linspace(.004, .00032, 24), ink, FUR, 8)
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


def grasp(m, wrist, hand, d, s, skin, finish, k):
    # In a closed fist bars run along the index-to-pinky line. Each finger
    # has a full palm knuckle and two progressively narrower distal joints.
    f = unit(X-(X @ d)*d)
    # Turn the giant's palm inward and set the knuckles obliquely to
    # its forearm. The sword hands keep the exact axis of the hilt.
    if finish == METAL:
        f = unit(.73*f-.68*s*Z)
    side = unit(np.cross(f, d))
    if side[2]*s < 0:
        side = -side
    q = hand-k*.014*f
    m.loft(wrist, skin, [(q+k*(t*d+.013*side), k*r, k*r*.91)
              for t, r in [(-.034, .014), (-.023, .024), (.01, .027), (.032, .024), (.039, .015)]],
              24, finish, d, f, smooth=3)
    for j in range(4):
        p = hand+k*(.0165*(1.5-j)*d-.0033*((j-1)**2)*f-.0017*j*side)
        cord(m, wrist, [p+k*(x*f+z*side+(.18-.083*j)*z*d) for x, z in [(-.02, .024), (.001, .027), (.015, .021),
             (.023, .009), (.021, -.007), (.013, -.018), (-.001, -.017), (-.009, -.012)]],
             k*np.array([.009, .0096, .008, .009, .0076, .008, .0073, .0052])*(1-.09*(j == 3)),
             skin, finish, 12, d, smooth=3)
    cord(m, wrist, [hand+k*(x*f+z*side+y*d) for x, z, y in
         [(-.017, -.015, .009), (-.011, -.022, .028), (.002, -.027, .031),
          (.017, -.025, .024), (.022, -.021, .009)]], k*np.array([.016, .014, .013, .012, .0095]),
         skin, finish, 12, d, smooth=4)


def palm(m, wrist, hand, d, side, skin, finish, k):
    across = unit(np.cross(d, side))
    out = np.cross(d, across)
    m.loft(wrist, skin, [(hand+t*d*k, w*k, h*k) for t, w, h in
            [(-.029, .018, .017), (-.011, .023, .016), (.011, .028, .014), (.03, .026, .011)]],
            20, finish, d, across, smooth=3)
    for i in range(4):
        q = hand+.02*k*d+.013*k*(i-1.5)*across
        reach = d+(.21*(i-1.5))*across
        length = .069-.007*abs(i-1)-.006*(i == 3)
        path = [q+k*(reach*length*t-out*(.021*t*t+.004*sin(i*t))) for t in (0, .18, .42, .55, .72, .85, .96, 1)]
        cord(m, wrist, path, k*np.array([.008, .007, .0065, .007, .0055, .005, .0046, .002]), skin, finish, 12, smooth=3)
    cord(m, wrist, [hand+k*(x*d+y*across+z*out) for x, y, z in
         [(-.013, -.011, 0), (.002, -.026, 0), (.017, -.035, -.011), (.032, -.041, -.015), (.038, -.049, -.02)]],
         k*np.array([.012, .011, .01, .007, .004]), skin, finish, 12, smooth=3)


def naga_arm(m, upper, fore, wrist, a, b, p, queen, s, lower):
    cuirass_arm(m, upper, fore, wrist, a, b, p, PEARL, SKIN, .032, 'f1e2db')
    gauntlet(m, fore, b, p, .034, False)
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
          (.941, .098, .086, .146), (.965, .077, .068, .084), (.999, .055, .05, .058)]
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
            m.point(blend(0, spine, np.clip((y-.491)/.122, 0, 1)), v(depth, height, span*z),
                    shade, METAL)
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
        for i in range(12):
            p = c+v(-.073+.0041*i, -.003, s*i*.005)
            path = [p-.027*t*X-.094*t*Y+.011*sin(6*t+.6*i)*side
                  for t in np.linspace(0, 1, 13)]
            cord(m, head, path, [.014*(1-.94*(i/12)**3) for i in range(13)],
                 'bab4ae' if i%2 else '918887', FUR, 8)
    if titan:
        # Gilded comb and a tapering horsehair fan combed behind the nape.
        p = c+v(-.018, .024)
        m.loft(head, BRASS, [(c+v(-.025, .071), .069, .023, INLAY),
               (c+v(-.028, .088), .071, .025), (c+v(-.034, .112), .059, .021, SHINE)],
               26, 13, smooth=3)
        for s in SIDES:
            path = [p+.111*v(cos(a), sin(a), .178*s) for a in np.linspace(.92, 3.33, 46)]
            cord(m, plume, path, .011, BRASS, 13, 12)
        for i in range(58):
            a = .936+2.42*i/57
            path = []
            radii = []
            for j in range(18):
                t = j/17
                angle = a+.224*t*t+.029*sin(i*.68+t*5)
                r = .084+.151*t+.005*t*sin(i)
                path.append(p+r*v(cos(angle), sin(angle))-.034*t*X-.029*t*t*Y+
                            .014*sin(i*1.72+t)*Z)
                radii.append(.01+.012*sin(t*pi)-.007*t**8)
            cord(m, plume, path, radii, ['8e877e']*3+['e6e2de' if i%2 else 'fcfaf8']*15, FUR, 10)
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
            r = .043+.005*i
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
