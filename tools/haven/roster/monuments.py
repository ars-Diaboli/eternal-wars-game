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
    angle = .217 if naga else .198
    scale = .901 if naga else .969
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
    n = 148 if naga else 176
    # Concentrate angular samples near the philtrum and nasal wings.
    ridge = colour('37292b' if naga else '5d504a')
    for row, (y, front, rear, width) in enumerate(interpolate(profile, 7 if naga else 8)):
        if naga:
            width -= 3.8*exp(-((y+54)/17)**2)
            front -= 1.8*exp(-((y+61)/9)**2)
        else:
            width += 6*exp(-((y+59)/21)**2)+2
            front += 3.4*exp(-((y+66)/11)**2)
        for j in range(n):
            angle = tau*j/n-.48*sin(tau*j/n)
            u, f = cos(angle), -sin(angle)
            h = y+(4.5 if naga else 7)*f*f*max(0, (-y-32)/42)
            z = width*abs(f)
            mid = (front+rear)/2
            # Keep the rear cranium full without pulling in the chin.
            mid *= min(1, max(0, (-y-32)/30))
            x = mid+u*((front-mid) if u>0 else (mid-rear))
            paint = base
            if u>0:
                def g(pos, level, r, ht):
                    return exp(-((z-pos)/r)**2-((h-level)/ht)**2)
                brow_line = (9.0 if naga else 6.7)+.072*z-.012*(z-29)**2
                brow = g(22, brow_line, 18, 6.65)
                hair = g(23, brow_line+.31*sin(z*1.31), 15.7, 2.13 if naga else 2.75)
                orbit = g(22, -2, 16, 8.1)
                cheek = g(28, -19, 19, 13) if naga else g(29, -17, 16, 10)
                hollow = g(34, -35, 11, 11)
                # Fine supraorbital fold and the groove along the lacrimal rim.
                crease = g(21, 3.8+.05*z, 10, 1.15)
                tear = g(17, -10-.28*(z-19), 9, 1.9)
                x -= .84*crease+(.51 if naga else 1.06)*tear
                # Continue the infraorbital rim into the cheek arch. The
                # lower plane turns away beneath the arch toward the jaw.
                malar = g(37, -17+.32*(z-31), 14, 7)
                buccal = g(30, -32-.46*(z-29), 12, 12)
                cheek_plane = 5.2*cheek-1.63*hollow if naga else 4.4*cheek-2*hollow
                cheek_plane += 3*malar-(1.4 if naga else 2.2)*buccal
                x += 2.45*g(14, -5, 5, 9)-1.4*g(10, -14, 3.4, 8)
                x += u*((4.2 if naga else 6.7)*brow-5.3*orbit+cheek_plane+2*g(0, 9, 10, 7))
                if not naga:
                    x -= 1.3*g(3.2, 10, 1.7, 7)+1.4*g(19, -40, 4, 10)
                    x += 3.2*g(32, -45, 11, 12)+1.4*g(39, 5, 12, 7)
                    x -= 1.7*g(0, -62, 3, 5)+1.1*g(34, -9+.13*z, 7, .97)
                    x += 1.4*g(10, -64, 12, 8)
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
                mouth = -45+(.0009 if naga else -.0006)*z*z+.37*sin(.29*z)+.61*f
                size = 18.9 if naga else 20.25
                extent = exp(-(z/size)**4)
                line = extent*exp(-((h-mouth)/1.04)**2)
                upper = extent*exp(-((h-mouth-2.25-.8*sin(z*.32))/2.4)**2)
                lower = extent*exp(-((h-mouth+2.6)/2.7)**2)
                x += (3.55 if naga else 2.45)*upper+(4.28 if naga else 3.1)*lower
                x -= 1.67*line+1.81*g(0, -53, 14, 3.2)-1.2*g(0, -64, 13, 7)
                x -= .68*g(18-.45*(h+42), -41, 2.4, 7)
                x += .86*g(14, -38, 6, 8)-.67*g(0, -36, 1.24, 6)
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

    # Locate details on the sculpted orbital surface. Both halves share
    # a symmetric grid in this band, so the eyelids follow the actual
    # cheek and brow even as the two portraits change profile.
    skull = (np.array(m.xyz[first:]).reshape(-1,n,3)-c)*1000
    levels = skull[:,0,1]
    def socket(y, z):
        i = np.searchsorted(levels, y)
        columns = skull[i-1:i+1,:n//3]
        a, b = [np.interp(z, -row[:,2], row[:,0]) for row in columns]
        return a+(b-a)*(y-levels[i-1])/(levels[i]-levels[i-1])

    for s in SIDES:
        ear = at(-9, -14, 55*s)
        m.oval(head, shadow, ear, v(.011, .021, .005), 10, finish)
        cord(m, head, [ear+v(.011*cos(t), .018*sin(t), s*.004)
                   for t in np.linspace(-1.4, 4.55, 15)], .0026, skin, finish, 8)
        # Curve a narrow almond over the iris. Painting the pupil into this
        # surface crops it naturally where the upper lid covers its top.
        def eye(t, w):
            arc = sin(pi*t)**.83
            z = (10.3+23.4*t) if naga else (10.2+24.4*t)
            h = -4.43+(3.17 if naga else 1.93)*t
            h += (2.96 if w>0 else 2.5)*w*arc+(1.07 if naga else -.31)*sin(t*tau)*w*.45
            depth = .34+arc*((3.76 if naga else 3.35)-2.4*w*w)
            return at(socket(h,z)+depth, h, s*z)
        start = len(m.xyz)
        # Recessed limbal ring around a radially striated iris. Keep the
        # light reflection out of the lower lid in the upward glance.
        outer = colour('412d24' if naga else '46382b')
        amber = colour('de9532' if naga else 'ac9274')
        pupil = colour('221716')
        sclera = colour('a69b90' if naga else '908475')
        for i in range(23):
            w = i/11-1
            for j in range(61):
                t = .005+.99*j/60
                p = eye(t, w)
                _, y, z = (p-c)*1000
                z = s*z-21.63
                y += 2.18
                d = np.hypot(y,z)
                radial = sin(27*np.arctan2(y,z)+.64*d)
                tint = sclera*(.85-.24*w)
                if d < 5.44:
                    tint = outer
                if d < 4.55:
                    tint = amber*(.69+.14*radial-.39*w)
                if d < (2.26 if naga else 2.68):
                    tint = pupil
                m.point(head, p, tint, finish)
                a = start+61*i+j
                if i and j:
                    m.tris.extend([(a-62, a-61, a), (a-62, a, a-1)] if s<0 else
                                  [(a-62, a, a-61), (a-62, a-1, a)])
        m.oval(head, 'fff6df', eye(.451-.049*s,.42)+.00013*X, v(.00048,.00057,.00048), 8, LIGHT)
        if naga:
            for i in range(28):
                t = i/27
                h = 6.51+4.05*sin(2.84*t)-.61*t*t+.45*sin(6*i)
                z = 9+29*t
                path = []
                for f in np.linspace(0,1,6):
                    a = z+2.7*f
                    b = h+1.14*sin(pi*f)+(1.86-4*t)*f
                    path.append(at(socket(b,a)+.21,b,a*s))
                cord(m,head,path,[.00028,.00035,.00032,.00027,.00021,.00011],
                     '3c2a28' if i%3 else '533935', FUR,5,guide=X)
        for lid in (-1, 1):
            t = np.linspace(0, 1, 38)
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
                    q = p+.001*radius*(depth*X+height*lid*Y)
                    if height>1:
                        h,z = (q-c)[1:]*1000
                        q[0] = c[0]+.001*(socket(h,abs(z))+(.75+depth)*radius)
                    m.point(head, q, tint, finish)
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


def scales(m, rings, sectors, shades, depth):
    """Stagger hammered lozenges over a continuous flexible backing.

    All four corners belong to adjacent plates and share weights. Recess
    the seams and bevel the edges, with a bright pin at each lower tip.
    """
    rim, dark, middle, pale = map(colour, shades)
    for i, (bone, c, u, w) in enumerate(rings):
        for j in range(sectors):
            a = tau*j/sectors
            q = c+cos(a)*u+sin(a)*w
            m.point(bone, q, dark, 13)
    start = len(m.xyz)-len(rings)*sectors
    for i, (bone, c, u, w) in enumerate(rings):
        for j in range(i%2, sectors, 2):
            k = start+i*sectors
            east, west = k+(j+1)%sectors, k+(j-1)%sectors
            if i == 0:
                m.tris.extend([(west, k+j, k+j+sectors), (k+j, east, k+j+sectors)])
                continue
            if i == len(rings)-1:
                m.tris.extend([(east, k+j, k+j-sectors), (k+j, west, k+j-sectors)])
                continue
            corners = [k+j-sectors, east, k+j+sectors, west]
            centre = m.xyz[k+j]
            axis = centre-c
            glint = .14+.105*sin(i*1.7+j*3.1)
            face = middle*(1-glint)+pale*glint
            m.colours[k+j] = face
            m.xyz[k+j] = centre+depth*axis
            lip = len(m.xyz)
            # A rolled edge, then a shallow dish. A narrow bright corner
            # replaces the broad brass wedge that swallowed the blue steel.
            for turn, idx in enumerate(corners):
                colour0 = (middle, face, rim, pale)[turn]
                m.point(bone, .884*m.xyz[idx]+.116*centre+depth*axis*(.84 if turn==2 else .46),
                        colour0, 13)
            for turn, idx in enumerate(corners):
                tint = face*(.83+.11*cos(.82*i+j+turn))
                m.point(bone, .651*m.xyz[idx]+.349*centre+depth*axis*(.79 if turn==2 else .72),
                        tint, 13)
            for t, a in enumerate(corners):
                b = corners[(t+1)%4]
                x, y = lip+t, lip+(t+1)%4
                m.tris.extend([(a, b, x), (x, b, y), (x, y, x+4),
                               (x+4, y, y+4), (x+4, y+4, k+j)])
    for i in (0, -1):
        bone, c, u, w = rings[i]
        centre = m.point(bone, c, dark, 13)
        k = start+(len(rings)-1 if i else 0)*sectors
        for j in range(sectors):
            a, b = k+j, k+(j+1)%sectors
            m.tris.append((centre, a, b) if i else (centre, b, a))


def coil(m, path, tail, sweep):
    controls = np.array([(*p, r) for p, r in path])
    # Carry the waist into the first curve in a forward S and draw the
    # last turn into a finer, slightly recurved point.
    controls[1:7,0] += [-.009,-.024,-.017,.008,.021,.022]
    controls[35:,3] *= np.linspace(1,.79,len(controls)-35)
    controls[-5:,0] += [-.004,.003,.018,.036,.059]
    for _ in range(2):
        controls[1:12, :3] = (.21*controls[:11, :3]+.58*controls[1:12, :3]+.21*controls[2:13, :3])
    # Measure distance in local scale widths so the lozenges taper toward
    # the tip. Use a parallel-transport frame around the return bend.
    steps = 10
    samples = np.asarray(list(interpolate(controls, steps)))
    span = np.linalg.norm(np.diff(samples[:, :3], axis=0), axis=1)
    arc = np.r_[0, np.cumsum(span/np.maximum(.011, samples[:-1, 3]*.204))]
    times = np.interp(np.linspace(0, arc[-1], round(arc[-1])+1), arc, np.arange(len(arc)))
    points = np.column_stack([np.interp(times, np.arange(len(arc)), col) for col in samples.T])
    u = Z
    rings = []
    for i, point in enumerate(points):
        p, r = point[:3], point[3]
        axis = unit(points[min(i+1, len(points)-1)][:3]-points[max(0, i-1)][:3])
        u = unit(u-axis*(axis @ u))
        w = np.cross(axis, u)
        f = times[i]/steps
        joint = blend(0, tail, np.clip((f-3)/6, 0, 1)) if f < 24 else blend(tail, sweep, min(1, (f-24)/6))
        rings.append((joint, p, r*u, r*w))
    first = len(m.xyz)
    scales(m, rings, 30, ('ddba78', '373440', '78819e', 'b5bdd4'), .042)
    for p in m.xyz[first:]:
        p[1] = max(0, p[1]-.0015)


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
    # Fine lamellar sleeves under the articulated flanks. Let the plates
    # continue onto the abdomen instead of ending in a straight belt.
    ribs = [(.492, .115, .121), (.592, .106, .115), (.665, .091, .102),
            (.72, .089, .106), (.754, .087, .108), (.794, .086, .11)]
    rings = [(blend(0, spine, np.clip((y-.493)/.087, 0, 1)), y*Y, rx*X, -rz*Z)
             for y, rx, rz in interpolate(ribs, 4)]
    scales(m, rings, 36, ('debe7e', '493f43', STEEL, SILVER), .039)
    m.loft(spine, STEEL, [(.799*Y, .08, .11), (.868*Y, .091, .125),
                          (.918*Y, .073, .09), (.938*Y, .059, .06)], 48, 13, smooth=4)
    m.vane(spine, v(-.076, .923), v(-.094, .591), .044, -X, '2847aa', '385dca', TEAM, .21)
    # Hammered steel shell swells smoothly into the raised fillets at the neckline.
    first = len(m.xyz)
    rings = [(.744, .092, .114, .008), (.754, .094, .116, .01), (.782, .092, .125, .027),
           (.809, .099, .131, .042), (.831, .105, .134, .043), (.852, .101, .136, .035),
           (.867, .098, .135, .026), (.887, .094, .128, .018), (.898, .086, .117, .013),
           (.908, .079, .105, .011), (.919, .077, .099, .004)]
    # Recess a cross-hatched chase into the domed breastplate. Carry the
    # neckline and underbust through the same contour as the underlying steel.
    n = 144
    for row, (y, rx, rz, r) in enumerate(interpolate(rings, 6)):
        i = row/6
        for j in range(n):
            a = tau*j/n
            x, z = cos(a), -sin(a)
            raised = 1.14*r*exp(-((abs(z)-.426)/.388)**2)*max(0,x)
            raised -= .003*exp(-(z/.118)**2)*max(0,x)*sin(pi*i/10)
            lattice = min(abs(sin(12*a+y*88)), abs(sin(12*a-y*88)))
            groove = exp(-12*lattice**2)
            ridge = max(0, x)**16
            lift = .0035*ridge-.0017*groove
            q = v((rx+lift)*x+raised, y-.041*max(0, x)**4*(abs(i-5)/5)**2, (rz+lift)*z)
            tint = colour(STEEL)*(1-.39*groove+.08*sin(4*a))
            edge = min(i, 10-i)
            tone = SHINE if edge < .26 else BRASS if edge < .74 else INLAY if edge < .97 else tint
            m.point(spine, q, tone, 13)
        if i:
            m.join(first+(row-1)*n, n)
    cap(m, first, n)
    for s in SIDES:
        for i in range(2):
            path = []
            for j in range(37):
                h = (40 if not i else 15)+12*sin(pi*j/72)
                idx = first+int(h)*n+(-s*j)%n
                path.append((1-h%1)*m.xyz[idx]+(h%1)*m.xyz[idx+n])
            cord(m, spine, path, .0047 if not i else .0033, BRASS, 13, 10, guide=X)
            for p in path[5:33:8]:
                m.oval(spine, SHINE, p+.003*X, (.0026, .0036, .0036), 6, 13)
    # Continue the scale corset into a narrow articulated girdle over the
    # first bend. Deep lappets cover the seam at the outer hip.
    for s in SIDES:
        path=[v(.13,.497,.034*s),v(.102,.534,.088*s),v(.059,.535,.127*s),
              v(-.018,.492,.143*s),v(-.089,.458,.128*s),v(-.146,.453,.093*s)]
        cord(m,spine,path,[.002,.004,.006,.005,.004,.001],BRASS,13,9,guide=Y,smooth=6)
        for i in range(5):
            a=.68+.41*i
            d=v(cos(a),0,s*sin(a))
            u=np.cross(Y,d)
            p=v(-.016,.561)+.137*d
            h=.116-.044*cos(a)**2
            m.loft(spine,STEEL,[(p+t*h*Y+rise*d,w,r,col) for t,rise,w,r,col in
                   [(-1,.005,.002,.001,SHINE),(-.84,.008,.016,.004,BRASS),
                    (-.79,.009,.019,.005,INLAY),(-.7,.009,.023,.005,SILVER),
                    (-.39,.005,.034,.007,STEEL),(-.08,0,.032,.006,OXIDE),
                    (.08,-.013,.019,.002,DARK)]],14,13,Y,u,smooth=3)
            cord(m,spine,[p-.96*h*Y+.008*d,p-.72*h*Y+.015*d,
                 p-.44*h*Y+.013*d,p-.12*h*Y+.006*d], [.001,.0019,.0025,.001],BRASS,13,7,smooth=3)
    # Three swept hip lames reveal scale between narrow gilded rims.
    for i in range(3):
        q = (.548+.035*i)*Y-.007*X
        w = .152-.014*i
        start = len(m.xyz)
        m.loft(spine, STEEL, [(q, .89*w, w, INLAY), (q+.004*Y, .92*w, w+.003, SHINE),
                (q+.01*Y, .92*w, w+.003, BRASS), (q+.014*Y, .89*w, w, OXIDE),
                (q+.041*Y, .8*w, .91*w), (q+.054*Y, .75*w, .88*w, DARK)], 64, 13, smooth=3)
        for j in range(start, len(m.xyz)):
            a = tau*(j-start)/64
            m.xyz[j][1] -= .082*max(0, cos(a))**4-.017*sin(a)**6
        for j in range(-14, 15, 2):
            p = m.xyz[start+64*8+j]
            m.oval(spine, SHINE, p, (.0036, .0037, .0036), 6, 13)
    for s in SIDES:
        path = [v(.131, .477), v(.132, .519, .022*s), v(.116, .573, .04*s),
                v(.092, .626, .061*s), v(.062, .669, .082*s)]
        cord(m, spine, path, [.002, .005, .006, .005, .002], BRASS, 13, 9, smooth=5)
    jewel(m, spine, v(.13, .516), .04, queen)
    jewel(m, spine, v(.14, .852), .039, queen)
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
        # Begin the curl inside the bun, keeping the broad cut ends out
        # of sight. A wisp follows either edge before curling off the tip.
        path[0] = bun+.025*sin(i)*Z
        path[1] = .45*path[0]+.55*path[2]
        lock(m, hair, path, radii, i*1.72)
        for side in (-1, 1) if i%3==0 else (1,):
            angle = i*.77+np.linspace(.1,9,len(path))
            strand = [p+r*(cos(a)*X+side*sin(a)*Z)+.005*sin(a*2.7)*Y
                      for p,r,a in zip(path,radii,angle)]
            lock(m,hair,strand,np.linspace(.0028,.00019,len(path)),i*.6+side,6)
    for s in SIDES:
        # Sweep locks over the exposed crown, splitting the roots at
        # slightly different points on each side of the centre parting.
        for i in range(14):
            t=i/13
            path=[v(.039,.071+.006*t,.004*s), v(.005,.086+.004*t,.029*t*s),
                  v(-.042,.09-.014*t,.046*t*s), v(-.095,.084-.032*t,.058*t*s),
                  v(-.135,.111-.052*t,.071*t*s), v(-.173,.083-.038*t,.046*t*s)]
            points=[c+q+.002*sin(k+i)*Y for k,q in enumerate(interpolate(path,4))]
            lock(m,head,points,[.002+.003*sin(pi*k/20) for k in range(21)],i,7)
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
        # Open arches leave the hair visible under the raised points.
        m.loft(head, BRASS, [(c+.035*Y, .078, .079, INLAY), (c+.039*Y, .081, .082, SHINE),
               (c+.045*Y, .083, .083), (c+.048*Y, .085, .085, SHINE)], 56, 13, smooth=2)
        for i in range(11):
            a = tau*i/11
            out = v(cos(a), 0, sin(a))
            u = np.cross(Y, out)
            p = c+.083*out+.045*Y
            tip = p+(.072+.064*max(0, cos(3*a)))*Y+.023*out
            m.loft(head, BRASS, [(p, .009, .004), (p+.014*Y, .005, .005, INLAY),
                   (.47*p+.53*tip, .004, .004, SHINE), (.34*p+.66*tip, .008, .005),
                   (tip, .0008, .0008, SHINE)], 12, 13, Y, u, smooth=3)
            for s in SIDES:
                path = [p+.023*s*u, p+.014*s*u+.019*Y+.008*out,
                      p+.011*s*u+.029*Y+.011*out, p+.017*s*u+.041*Y+.014*out,
                      .32*p+.68*tip]
                cord(m, head, path, [.003, .0021, .003, .0022, .002], BRASS, 13, 8, smooth=4)
            m.oval(head, SHINE, .34*p+.66*tip+.005*out, (.004, .006, .004), 8, 13)
        jewel(m, head, c+v(.096, .084), .044, True)
    fit_head(m, first, c, True)


def muscle(m, joint, skin, rings, finish, direction, guide):
    # Interpolate the profile and keep the original elbow weight transitions.
    steps = 4 if finish == SKIN else 7 if m.name == "colossus" else 5
    shape = curved_sections([r[:4] for r in rings], steps, skin)
    weights = [row[4] if len(row) > 4 else joint for row in rings]
    start = len(m.xyz)
    n = 36 if finish == SKIN else 72 if m.name == "colossus" else 48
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
            # A broad horseshoe around the triceps, a separate deltoid
            # insertion and a twisted tendon relieving the elbow silhouette.
            triceps = exp(-((u+.7)/.36)**2-((t-.53)/.22)**2)
            axilla = exp(-((t-.398+.11*abs(z))/.049)**2)
            head = exp(-((t-.21)/.15)**2-((abs(z)-.81)/.49)**2)
            inner = exp(-((z-.24*sin(4*t))/.132)**2-((t-.55)/.2)**2)
            delta = .087*biceps-.081*groove+.051*tendon+.092*triceps
            delta += .086*head-.056*axilla-.064*inner*max(0,u)
            if len(shape) < 9*steps:
                delta = .052*tendon-.042*groove+.031*cos(6*a-2*t)*sin(pi*t)**2
            if finish == SKIN:
                delta *= .5
            idx = start+i*n+j
            m.xyz[idx] += delta*(m.xyz[idx]-p)
            m.colours[idx] *= 1+.57*delta


def cuirass_arm(m, upper, fore, wrist, shoulder, elbow, hand, skin, finish, r, bright):
    # The deltoid rounds over the outer arm. Let the brachialis narrow
    # at the hinge and the flexors twist toward the inside of the wrist.
    axis = unit(elbow-shoulder)
    side = Z*np.sign(shoulder[2])
    fore_axis = unit(hand-elbow)
    front = fore_axis-axis*(axis @ fore_axis)
    front = unit(front)
    pivot = blend(upper, fore, .48)
    muscle(m, upper, skin, [(shoulder-1.106*r*axis, .44*r, .35*r),
           (shoulder-.67*r*axis, .984*r, .969*r),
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
    # Layered half-shells follow the descending upper arm, with a folded
    # edge and scalloped points that sweep outward, clear of the elbow.
    k = 1.145 if titan else .729
    layers = 4 if titan else 3
    n = 48
    for i in reversed(range(layers)):
        q = shoulder+k*v(.004, .028-.032*i, (.017 if titan else .033)*i*s)
        start = len(m.xyz)
        rows = [(-.016, .081, INLAY), (-.015, .086, BRASS), (-.012, .089, SHINE),
                (-.007, .089, BRASS), (-.004, .085, INLAY), (.002, .083, STEEL),
                (.021, .068, SILVER), (.035, .043, STEEL), (.042, .01, OXIDE)]
        size = 1-.081*i
        m.loft(joint, STEEL, [(q+k*t*Y, k*radius*size, k*radius, tone)
                            for t, radius, tone in rows], n, 13, smooth=2)
        for j in range(start, len(m.xyz)):
            a = tau*(j-start)/n
            outer = max(0, -s*sin(a))
            level = (j-start)//n/16
            scallop = .015*outer**2*cos(8*a)*(1-level)**4
            m.xyz[j][1] += .0031*k*cos(12*a)*sin(pi*level)**2
            m.xyz[j][1] -= k*((.047*outer**2-.006*cos(a)**6)*(1-level)+scallop)
            m.xyz[j][2] += k*(.031-.002*i)*outer*s*(1-level**2)
        for j in range(2, 24, 4):
            p = m.xyz[start+10*n+(-j*s)%n]
            m.oval(joint, BRASS, p, k*v(.005, .005, .005), 7, 13)
        if i == 0:
            # Tapered ridges rise from a second gold lip. The ends sink
            # into the rim to avoid hanging over the dished silhouette.
            for j in range(2, 24, 4):
                path = [m.xyz[start+t*n+(-j*s)%n] for t in range(7,15)]
                cord(m,joint,path,k*np.array([.002,.003,.0034,.003,.002,.0016,.001,.0005]),
                     SHINE,13,7)
            for j in range(0, 25, 6):
                path = [m.xyz[start+t*n+(-j*s)%n] for t in range(8, 16)]
                cord(m, joint, path, np.linspace(.0028, .0011, 8)*k, BRASS, 13, 7)


def gauntlet(m, fore, elbow, hand, r, titan):
    d = unit(hand-elbow)
    u = unit(Z-d*d[2])
    w = np.cross(d, u)
    top, base = elbow+.78*r*d, hand-.78*r*d
    def sleeve(t):
        return top*(1-t)+base*t, r*(1.145-.36*t+.04*sin(pi*t))
    if not titan:
        rings = [(fore, p, radius*u, radius*w) for t in np.linspace(0,1,13)
                 for p, radius in [sleeve(t)]]
        scales(m, rings, 16, ('d6b77c', '48404a', STEEL, SILVER), .051)
    else:
        m.loft(fore, STEEL, [(p, radius, radius) for t in np.linspace(0,1,15)
               for p, radius in [sleeve(t)]], 48, 13, d, u)
        for i in range(8):
            a = tau*i/8
            path = [p+radius*(u*cos(a)+w*sin(a)) for t in np.linspace(0,1,17)
                    for p, radius in [sleeve(t)]]
            cord(m, fore, path, [.001+.003*sin(pi*t)**2 for t in np.linspace(0,1,17)], BRASS, 13)
    for t, edge in ((0, 1), (1, -1)):
        p, radius = sleeve(t)
        start = len(m.xyz)
        m.loft(fore, BRASS, [(p+r*b*d*edge, radius+r*f, radius+r*f, tone)
                for b, f, tone in [(-.145, .01, INLAY), (-.102, .127, SHINE),
                (-.025, .134, BRASS), (.068, .101, INLAY), (.114, .089, SHINE),
                (.167, .036, BRASS)]], 32, 13, edge*d, u, smooth=2)
        for idx in range(start, len(m.xyz)):
            a = tau*(idx-start)/32
            m.xyz[idx] -= .096*r*cos(4*a)**4*edge*d


def sabre(m, wrist, hand, s, lower, d):
    # Hollow-ground curved steel, spine and cutting bevel along the whole arc.
    u = unit(v(.66, -.05, -.74*s)-d*np.dot(d, v(.66, -.05, -.74*s)))
    normal = np.cross(d, u)
    guard = hand+d*.066
    m.tube(wrist, LEATHER, hand-.072*d, guard, .012, n=20, finish=7)
    for t in (-.062, -.046, .048, .062):
        p = hand+t*d
        m.tube(wrist, BRASS, p-.003*d, p+.003*d, .015, n=9, finish=13)
    pommel = hand+.011*d
    m.loft(wrist, BRASS, [(pommel+t*d, r, r, col) for t, r, col in
           [(-.103, .006, INLAY), (-.089, .019, BRASS), (-.081, .018, SHINE), (-.069, .012, INLAY)]], 20, 13, d, u, smooth=3)
    m.loft(wrist, BRASS, [(guard+t*u+abs(t)*.32*d, r, .013, col) for t, r, col in
           [(-.057, .004, SHINE), (-.042, .011, BRASS), (-.024, .012, INLAY),
            (0, .025, BRASS), (.024, .012, INLAY), (.042, .011, BRASS), (.057, .004, SHINE)]], 16, 13, u, d, smooth=4)
    for sign in SIDES:
        m.oval(wrist, SHINE, guard+.013*normal*sign, (.01, .012, .01), 6, 13)
        p = guard+.037*sign*u
        cord(m, wrist, [p, p+.024*d-.009*sign*u, p+.049*d-.027*sign*u],
             [.005, .006, .003], BRASS, 13, smooth=5)
        for face in SIDES:
            b = p+.01*face*normal
            path = [b, b-.013*sign*u+.013*d, b-.021*sign*u+.012*d,
                    b-.022*sign*u+.006*d, b-.017*sign*u+.008*d]
            cord(m, wrist, path, [.003, .0028, .0022, .002, .001], SHINE, 13, 6, guide=normal, smooth=3)
    # The leaf guard opens around the ricasso. Inset the central stones
    # and chase each quillon with a tapering spiral of pale gold.
    for sign in SIDES:
        side = sign*normal
        c = guard+.019*side
        m.loft(wrist,BRASS,[(c+a*side,w,h,tone) for a,w,h,tone in
               [(-.01,.012,.014,INLAY),(-.003,.014,.017,SHINE),
                (.001,.012,.015,BRASS),(.002,.009,.012,INLAY),
                (.004,.007,.009,SHINE),(.006,.002,.003,BRASS)]],
               16,13,side,u)
        for arm in SIDES:
            path=[]
            for t in np.linspace(0,1,16):
                a=t*1.31*tau
                r=.009*(1-.79*t)
                path.append(guard+arm*(.037+r*cos(a))*u+(.017+r*sin(a))*d+.013*side)
            cord(m,wrist,path,np.linspace(.00215,.00048,16),SHINE,13,7,side)
    for i in range(8):
        a=tau*i/8
        path=[pommel+t*d+r*(cos(a)*u+sin(a)*normal) for t,r in
              [(-.098,.013),(-.09,.019),(-.084,.019),(-.079,.018),(-.072,.013)]]
        cord(m,wrist,path,[.0007,.0013,.0018,.0015,.0006],SHINE,13,6,d)
    # Bilateral fuller inlaid with a fine gold line, stepped ricasso
    # and contrasting edges. Flatten the steel toward the distal point.
    profile = [(1, 0, 'ffffff'), (.78, .135, 'fafbff'), (.19, .23, SILVER),
               (-.19, .255, STEEL), (-.25, .237, INLAY), (-.32, .22, SHINE),
               (-.38, .24, BRASS), (-.47, .257, SILVER), (-.84, .185, STEEL),
               (-1, 0, SILVER)]
    profile += [(x, -z, tone) for x, z, tone in profile[-2:0:-1]]
    n = len(profile)
    first = len(m.xyz)
    length = .431 if lower else .474
    for i in range(41):
        t = i/40
        p = guard+t*length*d+.176*t*t*u
        width = .0161*(1+.23*sin(pi*t)-.978*t**3.1)
        tangent = unit(length*d+.352*t*u)
        edge = unit(np.cross(normal, tangent))
        for x, z, col in profile:
            m.point(wrist, p+width*(x*edge+z*normal), SHINE if i < 3 else col, METAL)
        if i:
            m.join(first+(i-1)*n, n)
    cap(m, first, n)


def finger(m, wrist, path, widths, guide, skin, finish, nail=None):
    """The back of the finger flattens at each joint, the pad stays round."""
    base = colour(skin)
    shade = colour('ac8f89' if finish == SKIN else OXIDE)
    steps = 4 if finish == SKIN else 5
    sections = list(interpolate([(*p, r) for p, r in zip(path, widths)], steps))
    start = len(m.xyz)
    n = 16 if finish == SKIN else 22
    # Position the three folds at the actual bends on the long fingers
    # and at the two thumb joints. The pads flatten against the weapon.
    bends = (3, 5) if len(path)==8 else (3, 6, 9) if len(path)==12 else (1, 3, 6)
    fingertip = len(path)-2
    for i, row in enumerate(sections):
        point = row[:3]
        tangent = unit(sections[min(i+1, len(sections)-1)][:3]-sections[max(i-1, 0)][:3])
        guide = unit(guide-tangent*(tangent @ guide))
        normal = np.cross(tangent, guide)
        t = i/steps
        joint = sum(exp(-((t-j)/.52)**2) for j in bends)
        taper = exp(-((t-fingertip)/.86)**2)
        for j in range(n):
            x, z = cos(tau*j/n), sin(tau*j/n)
            fold = sum(exp(-((t-b-.22+.12*x*x)/.15)**2) for b in bends)
            edge = (.18*joint+.12)*x*x+.35*fold*abs(z)
            flat = .086*joint+.061*taper
            side = 1+.08*joint-.064*x**4-.07*fold
            pad = 1-flat*z*z-.11*fold*z*z+.049*x*x
            p = point+max(.0002, row[3])*(side*x*guide+z*pad*normal)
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
    origin = path[-3]+radius*.79*nail
    m.loft(wrist, bed, [(origin+radius*(x*axis+z*nail), radius*w, radius*.17, paint)
           for x, z, w, paint in [(-.08, .02, .29, tint), (.16, .08, .67, bed),
              (.76, .11, .645, bed), (1.3, .04, .56, tip), (1.48, .01, .38, tip)]],
           14, finish, axis, across, smooth=2)
    for s in SIDES:
        path = [origin+radius*(x*axis+z*nail+y*s*across) for x,y,z in
                [(-.07,0,.1),(.09,.54,.11),(.38,.66,.08),(.81,.66,.054),(1.2,.56,.035)]]
        cord(m,wrist,path,radius*np.array([.06,.091,.092,.057,.024]),
             skin,finish,6,guide=nail,smooth=2)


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
            x *= 1.03
            z *= .91
        return hand+k*.001*(x*f+y*d+z*side)
    if giant:
        # The thenar pad fills the space a sword occupies in the Naga fist.
        m.loft(wrist, skin, [(at(-3, y, -1), a*k*.001, b*k*.001) for y, a, b in
               [(-29, 8, 6), (-21, 17, 12), (5, 20, 15), (22, 19, 16),
                (30, 16, 15), (36, 11, 10), (40, 4, 4)]], 16, finish, d, f, smooth=3)
    back = len(m.xyz)
    m.loft(wrist, skin, [(at(x, y, z), w*k*.001, h*k*.001) for x, y, z, w, h in
           [(-39, 3, 5, 14, 13), (-31, 1, 8, 21, 17), (-22, -2, 12, 29, 17),
            (-9, -3, 18, 33, 14), (3, -2, 21, 32, 10), (9, -1, 21, 23, 5)]],
           44, finish, f, d, smooth=6)
    # Shape the extensor tendons within the back of the hand. Converge
    # them toward the wrist, letting them broaden toward the knuckles.
    dorsal = np.array(m.xyz[back:])-hand
    for i, p in enumerate(dorsal/(k*.001)):
        x, y, z = p@f, p@d, p@side
        t = np.clip((x+34)/37,0,1)
        if z>10:
            b = .49+.51*t
            rise = sum(exp(-((y-b*joint)/(1.6+2.3*t))**2) for joint in (24,8,-9,-24))
            m.xyz[back+i] += k*.0031*sin(pi*t)*rise*side
    for j in range(4):
        y = (24.4, 7.6, -8.7, -23.8)[j]
        delta = (-.8, 1.4, -1.6, -6.8)[j]
        bulk = (1, 1.03, .97, .86)[j]
        depth = (1.7, 2.8, 1, -2)[j]
        # Raise four separate metacarpals under the back of the hand.
        m.loft(wrist, skin, [(at(x, y, z+depth), k*r*.001, k*h*.001)
               for x,z,r,h in [(-14,22,4,3),(-7,24,7,5),(0,25,8,7),
                                (6+delta*.22,25,7,6),(11+delta*.27,23,4,3)]],
               16, finish, f, d, smooth=3)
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


def bindings(m, bone, p, d, start, end, lower, upper):
    """Overlapping cut hide, with turned edges and offset fastening studs."""
    u = unit(X-d*d[0])
    w = np.cross(d, u)
    count = 56
    # A fitted undercuff keeps the edges off the flexors where two
    # crossing straps meet on the broader part of the forearm.
    def cuff(a):
        c = p+d*(start+(end-start)*a)
        r = lower*(1-a)+upper*a+.34*(upper-lower)*sin(pi*a)
        return c, r
    m.loft(bone, LEATHER, [(c, r-.002, r-.002) for a in np.linspace(0,1,16)
           for c, r in [cuff(a)]], count, 7, d, u)
    for i in range(5):
        a = i/4
        c, r = cuff(a)
        first = len(m.xyz)
        width = (end-start)*.163
        for row, (t, lift, tone) in enumerate([(-1, -.004, DARK), (-.95, .0005, OXIDE),
                (-.86, .002, '8e7865'), (-.68, .002, LEATHER), (-.54, .002, '68594e'),
                (.4, .001, '655650'), (.77, .0015, LEATHER), (.9, .002, '837268'), (1, -.002, DARK)]):
            for j in range(count):
                angle = tau*j/count
                out = cos(angle)*u+sin(angle)*w
                offset = (-1)**i*.007*sin(angle+.78*i)
                radius = r+lift+.0019*sin(2*angle+.73*i)+.001*cos(5*angle+i)
                radial = c+radius*out+d*(width*t+offset)
                m.point(bone, radial, tone, 7)
            if row:
                m.join(first+(row-1)*count, count)
        cap(m, first, count)
        # Scored margins run along each wrap. Seat small knots in the
        # binding nearest the wrist or ankle where the lash doubles over.
        for level in (2,7):
            path=[m.xyz[first+level*count+j%count] for j in range(count+1)]
            cord(m,bone,path,.0013,'9b7c5c' if level==2 else '4d3928',7,6,d)
        if i in (0,4):
            for j in range(1,count,3):
                q = [m.xyz[first+a*count+(j+b)%count] for a,b in
                     [(2,-1),(3,-1),(4,0),(6,0),(7,1)]]
                radial=unit(q[2]-c)
                q[2] = q[2]+.0028*radial
                cord(m,bone,q,[.0007,.0011,.0013,.0011,.0007],'bda27e',7,6,radial)
        if i%2 == 0:
            for j in (-7, 7):
                q = m.xyz[first+count*5+j]
                m.oval(bone, CAST, q, (.0034, .0036, .0035), 7, METAL)


def giant_leg(m, thigh, shin, foot, hip, knee, ankle, s, titan):
    leg = len(m.xyz)
    # Raise the vastus medialis on the inside of the knee and the lateral
    # head of the calf farther up the shank. The patella keeps shared weights.
    n = 64 if titan else 104
    start = len(m.xyz)
    rows = [(0, .039, .037, 0), (.1, .043, .039, -.002), (.25, .048, .042, -.008),
          (.44, .065, .054, -.02), (.56, .072, .062, -.023), (.66, .071, .061, -.021),
          (.79, .064, .055, -.015), (.91, .055, .05, .002), (.98, .058, .053, .005),
          (1.05, .061, .055, .006), (1.17, .063, .056, .003), (1.27, .074, .063, .009),
          (1.44, .084, .07, .011), (1.65, .095, .075, .005), (1.81, .095, .079, -.002),
          (2, .081, .073, 0)]
    for i, (t, rx, rz, shift) in enumerate(interpolate(rows, 5 if titan else 7)):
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
            # Patellar tendon, two hamstrings and the asymmetric calf
            # mass merge into the ankle. A groove runs outside the shin.
            tendon = exp(-((t-.825)/.107)**2-(z/.241)**2)*max(0,x)
            cleft = exp(-((t-1.42)/.26)**2-((s*z-.44+.38*(t-1.4))/.098)**2)
            ham = exp(-((t-1.42)/.32)**2-((abs(z)-.44)/.25)**2)
            shin_line = exp(-((t-.56)/.24)**2-((s*z-.358)/.116)**2)
            heel = exp(-((t-.27)/.19)**2-(z/.27)**2)*max(0,-x)
            twin = exp(-((t-.61+.076*z*s)/.198)**2-((abs(z)-.56)/.352)**2)
            lateral = exp(-((t-1.37)/.19)**2-((z*s-.87)/.23)**2)
            extra = .005*tendon+(.008*ham+.011*twin)*min(0,x)-.007*heel
            extra -= (.005*cleft+.004*shin_line)*max(0,x)
            q = centre+v(x*rx+bulge-calf+extra,0,z*(rz+.009*lateral+.004*twin))
            tint = colour(CAST)*(1+8*bulge+.06*twin+.08*ham-.12*cleft)
            m.point(joint, q, tint, METAL)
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
                y = arc*(1 if t > .7 else .6)
                ridge = .005*sin(pi*t)*cos(8*tau*j/n)*max(0,x)
                m.point(shin, p+v((rx+.009+ridge)*x+.018*max(0,x)**10, y,(rz+.008)*z),
                        BRASS if j==0 else tone,13)
            if i:
                m.join(start+(i-1)*n, n)
        cap(m, start, n)
        sections = np.asarray(m.xyz[start:]).reshape(-1, n, 3)
        for side in SIDES:
            path = [sections[i, (side*j)%n] for i, j in
                    [(0, 1), (3, 1), (4, 2), (5, 3), (6, 4), (9, 6), (11, 9), (13, 11)]]
            cord(m, shin, path, [.001, .002, .003, .003, .004, .004, .005, .005],
                 BRASS, 13, 10, guide=Z, smooth=4)
        # Turn the fluted leaf tips into the upper gold band.
        for side in SIDES:
            for j in (3,7,11,15):
                path = [sections[i,(side*j)%n] for i in range(3,12)]
                cord(m,shin,path,[.0007,.001,.0016,.0023,.0021,.0019,.0015,.0013,.0006],
                     BRASS,13,7,smooth=3)
                for i in (7,12):
                    m.oval(shin,SHINE,sections[i,(side*j)%n],(.0042,.0042,.0042),7,13)
        for level in (1, 7, 12):
            path = [sections[level, j%n] for j in range(n+1)]
            cord(m, shin, path, .0031, SHINE, 13, 8, guide=Y)
    else:
        bindings(m, shin, ankle, axis, .002, .093, .045, .05)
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
    n = 144 if titan else 176
    steps = 9 if titan else 12
    for i, (y, rear, front, span) in enumerate(interpolate(rows, steps)):
        for j in range(n):
            x, z = cos(tau*j/n), -sin(tau*j/n)
            f = abs(z)
            height = y+.027*f**3*exp(-((y-.8)/.08)**2)
            centre = .29+.16/(1+exp(-90*(y-.79)))
            line = exp(-(f/.074)**2-((y-.752)/.174)**6)
            ridge = exp(-((f-centre)/.355)**2)
            # Draped pectorals taper into the anterior deltoid. The lower
            # edge turns under the chest and rises toward the axilla.
            chest = exp(-((y-.843-.023*f*f)/.053)**2)
            axilla = exp(-((f-.855)/.104)**2-((y-.854)/.048)**2)
            pectoral = .046*chest*ridge-.009*axilla
            pectoral += .008*exp(-((y-.825-.034*f*f)/.022)**2-((f-.44)/.28)**2)
            pectoral -= .006*exp(-((y-.886-.026*f)/.005)**2-((f-.59)/.34)**2)
            pectoral -= .007*line*chest
            clavicle = .01*exp(-((y-.922-.005*sin(4*f))/.009)**2-((f-.44)/.41)**4)
            # Offset the paired rectus blocks and keep a single recessed
            # midline. Serratus slips interleave with the oblique muscles.
            abs_y = y+.006*z+.019*f*f
            relief = sum(.022*exp(-((abs_y-h)/.026)**2) for h in (.624, .681, .74))
            relief *= 1-.64*line
            navel = exp(-((y-.621)/.008)**2-(f/.046)**2)
            relief -= .007*navel
            intercostal = 0
            for r in range(3):
                rib = .674+.034*r+.131*(f-.7)
                intercostal += exp(-((y-rib)/.016)**2-((f-.757)/.157)**2)
            flanks = exp(-((f-.59)/.077)**2-((y-.695)/.075)**2)
            oblique = exp(-((f-.72)/.18)**2-((y-.734)/.092)**2)
            cut = exp(-((y-.791-.019*f*f)/.008)**2-((f-.43)/.41)**4)
            # Back muscles fan from the spine to the shoulder blades.
            back = exp(-((f-.49)/.29)**2-((y-.854)/.116)**2)
            blade = exp(-((f-.594)/.244)**2-((y-.868+.035*f)/.046)**2)
            shoulder = exp(-((y-.927)/.046)**2)*exp(-((f-.74)/.36)**2)
            depth = x*rear-.018*back+.009*line-.014*blade if x<0 else x*front+max(0,x)**.5*(
                pectoral+relief*ridge+.013*oblique-.005*line-.009*cut+clavicle+
                .012*intercostal-.006*flanks+.011*shoulder)
            shade = cast+.4*min(1,line+cut)*(recess-cast)
            shade += min(.57,12*(pectoral+relief*ridge+.016*intercostal))*(light-cast)
            if x>0:
                shade *= 1-.15*flanks-.41*navel-.16*axilla
            joint = blend(0, spine, np.clip((y-.491)/.122, 0, 1))
            lateral = span+.006*oblique+.011*shoulder
            if y > .93:
                t = (y-.93)/.144
                scm = exp(-((x-1.16+1.39*t)/.18)**2)*sin(t*pi)
                throat = max(0,x)**8
                hollow = exp(-((x-.82)/.12)**2-((t-.32)/.23)**2)
                depth += .015*x*scm+.008*throat*exp(-((t-.59)/.12)**2)
                depth -= .004*hollow+.005*throat*exp(-((t-.17)/.114)**2)
                # The two inner neck tendons fan upward from the notch.
                tendon = exp(-((f-.07-.74*t)/.119)**2-((t-.39)/.44)**2)
                depth += x*.005*tendon
                lateral += .008*scm+.005*sin(pi*t)
                shade = shade*(1-.26*t+.18*scm+.08*tendon)
                joint = blend(spine, skull, np.clip((t-.38)*1.45, 0, 1))
            if titan and .543 < y < .922:
                shade = .73*shade+.27*colour(SILVER)*(1-.42*min(1,line+cut))
            m.point(joint, v(depth, height, lateral*z), shade, METAL)
        if i:
            m.join(start+n*(i-1), n)
    cap(m, start, n)
    if titan:
        # Chase the cast anatomical armour along its actual rib and
        # clavicle contours. The relief follows the shoulder on both sides.
        shell = np.asarray(m.xyz[start:]).reshape(-1, n, 3)
        for s in SIDES:
            for i, level in enumerate((19, 24, 29, 34, 50, 53)):
                collar = i >= 4
                path = []
                low = 0 if collar else 6
                for j in np.linspace(low, 24, 37):
                    h = (level+(.041 if collar else .41)*(j-low))*steps/6
                    row = int(h)
                    angle = j*n/80
                    a = int(angle)
                    offset = angle-a
                    left = shell[row:row+2, (-s*a)%n]
                    right = shell[row:row+2, (-s*(a+1))%n]
                    p, r = left*(1-offset)+right*offset
                    q = p*(1-h%1)+r*(h%1)
                    normal = unit(q-q[1]*Y)
                    path.append(q+.0007*normal)
                radii = [.0015+(.004 if collar else .002)*sin(pi*t)**.65
                         for t in np.linspace(0, 1, len(path))]
                cord(m, spine, path, radii, BRASS if i != 4 else SHINE, 13, 9, guide=Y)
                for q in path[5:-2:6]:
                    m.oval(spine, SHINE, q, (.004, .004, .004), 8, 13)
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
    n = 184
    first = len(m.xyz)
    for i in range(29):
        t = i/28
        for j in range(n):
            a = tau*j/n
            x, z = cos(a), -sin(a)
            torn = .004*sin(39*a)+.002*cos(78*a)+.005*cos(23*a)
            hip = abs(z)
            hem = (.321+.028*hip if titan else .333+.141*min(1,1.42*hip)**1.37)+torn
            folds = (.009*cos(16*a+1.4*t)+.006*sin(9*a-2*t)+.005*cos(21*a))
            w = 1.0 if titan else 1-.34*abs(z)
            radius = folds+.161+(.047 if titan else .068)*w*(1-t)
            if not titan:
                # Deep radial troughs and shallow secondary ripples radiate
                # from the buckle. Gather the leather as it clears the thigh.
                drape = sin(pi*t)**.86
                folds = (.014*cos(14*z/(1.36-.61*t))+.003*sin(33*a+5*t))
                radius += drape*folds*max(0,x)**10
                radius -= .009*drape*abs(z)
            y = hem+(.541-hem)*t+.66*folds*(1-t)
            shade = colour('645449')*(.95+22*folds-.16*abs(z))
            if i < 2:
                shade *= 1.25 if i else .55
            m.point(0, v((radius-.029)*x, y, radius*z), shade, 7)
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
    if not titan:
        # Top grain wrapped diagonally over the shoulder of each thigh.
        cloth = np.asarray(m.xyz[first:lip]).reshape(-1, n, 3)
        # Pieced hide panels with a double seam and punched holes just
        # inside the raw hems. Stitches sit directly on the gathered cloth.
        for k in (3,5):
            path = [cloth[k,j%n]+.0015*v(cos(tau*j/n),0,-sin(tau*j/n)) for j in range(n+1)]
            cord(m,0,path,.0013,'9a7850' if k==3 else '3b3028',7,7,guide=Y)
            for i in range(0,n,3):
                q = path[i]
                m.oval(0, OXIDE, q, (.0026,.0023,.0026), 5,7)
        for side in SIDES:
            for layer in range(2):
                start = len(m.xyz)
                for j in range(8, n//2-6):
                    for row, depth, tone in [(7, -.004, DARK), (7, .009, OXIDE),
                            (8, .013, '927565'), (10, .016, '725e51'),
                            (14, .011, LEATHER), (18, .001, DARK), (13, -.005, DARK)]:
                        q = cloth[row+6*layer, (side*j)%n]
                        normal = unit(q-q[1]*Y)
                        m.point(0, q+normal*(depth+.005*layer), tone, 7)
                    if j > 8:
                        a = start+(j-9)*7
                        if side < 0:
                            m.join(a, 7)
                        else:
                            for k in range(7):
                                b, c = a+k, a+(k+1)%7
                                m.tris.extend([(b, b+7, c), (c, b+7, c+7)])
    if titan:
        count = 18
        for i in range(count):
            for layer in (0, 1):
                a = tau*(i+.48*layer)/count
                d = v(cos(a), 0, sin(a))
                side = np.cross(Y, d)
                start = len(m.xyz)
                # Raised centre crease with a rounded turned-back gold border.
                cross = [(-1, 0, INLAY), (-.98, .005, BRASS), (-.91, .008, SHINE),
                       (-.8, .008, BRASS), (-.74, .005, OXIDE), (-.2, .01, CAST),
                       (0, .013, PALE), (.2, .01, CAST), (.74, .005, OXIDE), (.8, .008, BRASS),
                       (.91, .008, SHINE), (.98, .005, BRASS), (1, 0, INLAY), (0, -.006, DARK)]
                for k, t in enumerate((0, .018, .036, .064, .09, .12, .17, .24, .33, .45, .59, .73, .9, 1)):
                    # The short upper rank is proud of the long one
                    # until both disappear under the chevron belt.
                    radius = .231-.091*t+.009*layer+.013*sin(pi*t)
                    w = radius*pi/count*.985
                    p = radius*d-.024*t*d[0]*X
                    y = .352+.085*layer+(.189-.085*layer)*t+.023*abs(d[2])**2
                    for u, lift, tone in cross:
                        q = p+side*w*u+(lift-.003*u*u)*d+Y*(y-.025*max(0, 1-abs(u))*(1-t)**5)
                        edge = (INLAY, SHINE, BRASS, BRASS, INLAY)
                        m.point(0, q, edge[k] if k < len(edge) else tone, 13)
                    if k:
                        m.join(start+(k-1)*len(cross), len(cross))
                cap(m, start, len(cross))
                c = m.xyz[start+7*len(cross)+6]
                m.oval(0, SHINE, c, (.004, .005, .004), 8, 13)
    rows = [(.509, .163, OXIDE), (.512, .174, SHINE), (.522, .173, BRASS),
          (.531, .168, CAST), (.565, .146, CAST), (.571, .148, BRASS), (.578, .144, SHINE),
          (.583, .139, INLAY), (.59, .119, OXIDE), (.59, .101, DARK)]
    start = len(m.xyz)
    m.loft(0, LEATHER, [(y*Y, r-.018+.017*titan, r+.017*titan, tone if titan else ('837465' if tone == SHINE else LEATHER))
           for y, r, tone in rows], 64, 13 if titan else 7, smooth=2)
    if titan:
        for j in range(start, len(m.xyz)):
            m.xyz[j][1] -= .033*max(0, cos(tau*(j-start)/64))**6
        for layer in range(2):
            path = [m.xyz[start+64*(3+8*layer)+j%64] for j in range(65)]
            cord(m, 0, path, .005, SHINE, 13, 10, guide=Y)
        for j in range(0, 64, 4):
            q = m.xyz[start+64*7+j]
            m.oval(0, BRASS, q, (.006, .006, .006), 8, 13)
    else:
        for i in range(18):
            a = tau*(i+.5)/18
            m.oval(0, OXIDE, v(.143*cos(a), .548, .159*sin(a)), (.006, .006, .006), 8, METAL)
        buckle = [v(.163, .513, -.036), v(.163, .513, .036), v(.16, .52, .04),
                  v(.136, .575, .04), v(.134, .581, .036), v(.134, .581, -.036),
                  v(.136, .575, -.04), v(.16, .52, -.04), v(.163, .513, -.036)]
        cord(m, 0, buckle, .0055, PALE, METAL, 12, guide=X)
        m.tube(0, CAST, v(.148, .546, -.042), v(.155, .546, .016), .004, n=12, finish=METAL)
        for side in SIDES:
            path = [v(.159, .515, side*.061), v(.158, .517, side*.061),
                    v(.147, .533, side*.061), v(.128, .576, side*.061),
                    v(.12, .583, side*.061), v(.104, .587, side*.061)]
            m.loft(0, '6c5948', [(q, .011, .005) for q in path], 14, 7, Y, Z, smooth=3)
            for i in (0, 1):
                m.oval(0, CAST, path[2+i]+.004*X, (.004, .004, .004), 8, METAL)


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
    # Seat the brow higher over the cheek plates and cut a small notch
    # directly above the bridge. A slight axial rib catches the top light.
    for p in m.xyz[start:]:
        q = p-c
        arch = max(0,q[0]/.09)**4
        p[1] += .006*arch*(1-exp(-(q[2]/.018)**2))
        p[0] += .0031*exp(-(q[2]/.009)**2)*arch
    # An arched brow rim, a second brow fillet on the gilded helmet,
    # and tapered embossed guards framing the temples.
    shell = np.asarray(m.xyz[start:]).reshape(-1, 48, 3)
    for i, layer in enumerate((5, 12) if titan else (5,)):
        path = [shell[layer, j%48] for j in range(-13, 14)]
        cord(m, head, path, .0025, SHINE if titan else PALE, 13, guide=Y)
        if i:
            for j in range(-11, 12, 2):
                m.oval(head, BRASS, shell[9, j%48], (.0028, .0028, .0028), 7, 13)
    for s in SIDES:
        side = s*Z
        q = c+.062*side
        flap = len(m.xyz)
        m.loft(head, CAST, [(q+x*X+y*Y, .008, r, tone) for x, y, r, tone in
               [(.036, -.076, .005, trim), (.031, -.072, .022, trim), (.022, -.061, .026, CAST),
                (.006, -.028, .028, CAST), (.003, .005, .033, PALE), (.004, .028, .041, trim)]],
               32, 13, Y, Z, smooth=4)
        for point in m.xyz[flap:]:
            # Follow the cheek to the hinge and curl under the jaw.
            t = np.clip((point[1]-c[1]+.076)/.105,0,1)
            point[2] += s*(.004*sin(pi*t)-.011*(1-t)**3)
        contour = np.asarray(m.xyz[flap:]).reshape(-1,32,3)
        for j in (-5,5):
            path=[r[(j if s>0 else j+16)%32] for r in contour]
            cord(m,head,path,np.linspace(.0014,.0028,len(path)),trim,13,7,X)
        # Bind the lip to the actual cheek contour to avoid a loose end.
        cord(m, head, [q+v(x, y, (.005-.012*max(0,-y/.076)**3)*s) for x, y in
             [(.044, -.074), (.048, -.059), (.036, -.022), (.037, .013), (.044, .018)]],
             .004, trim, 13, 9, smooth=3)
        m.loft(head, trim, [(q+side*t, .022*b, .022*b, col) for t, b, col in
               [(.002, .9, OXIDE), (.01, 1, trim), (.013, .95, PALE), (.014, .79, OXIDE),
                (.015, .61, trim), (.021, .29, PALE)]], 20, 13, side, X)
        for x in (0, .009):
            cord(m, head, [q+v(.004+x, -.014, .007*s), q+v(.006+x, -.036, .008*s),
                 q+v(.023+x, -.056, .006*s), q+v(.032+x, -.072, -.001*s)],
                 [.001, .0024, .0016, .0005], trim, 13, 7, smooth=4)
        # Shorter wavy fibres break up the silver locks below the helmet.
        for i in range(14):
            p = c+v(-.081+.004*i,-.003,s*i*.004)
            path = [p-.025*t*X-(.101+.011*cos(2*i))*t*Y+
                    .007*sin(11*t+.5*i)*side+.008*cos(6*t+i)*X for t in np.linspace(0,1,18)]
            lock(m,head,path,np.linspace(.0036,.00017,len(path)),i*.7,7,True)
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
            for r in (.105,.114):
                lip=[p+r*v(cos(a),sin(a))+.029*s*Z for a in np.linspace(.92,3.33,46)]
                cord(m,plume,lip,.0023,SHINE,13,7)
            for a in np.linspace(.96,3.25,12):
                q = p+.109*v(cos(a),sin(a))+.03*s*Z
                m.oval(plume,BRASS,q,(.0038,.0038,.0038),8,13)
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
            if i%2==0:
                hairs=[q+v(.003*sin(t*9+i),.005*cos(i+6*t),.008*sin(.31*i+t))
                       for t,q in zip(np.linspace(0,1,len(path)),path)]
                lock(m,plume,hairs,np.linspace(.0035,.00014,len(path)),i,6,True)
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
        bindings(m, fore, hand, -axis, .038, .135, .047, .065)
    if throw:
        palm(m, wrist, hand, axis, -Z, CAST, METAL, 1.45)
        start = hand+v(.058, .071)
        end = start+v(.247, .148)
        # Each successive arc subdivides the last. Keep the end of the
        # discharge at the existing muzzle and let the offshoots taper.
        def stroke(a, b, seed, width, count):
            path = []
            for i in range(count+1):
                t = i/count
                q = a+t*(b-a)
                envelope = width*sin(pi*t)**.52
                shift = v(.74*sin(37*t+seed)+.51*sin(89*t),
                          1.64*sin(29*t+seed)+.69*sin(73*t+.4*seed),
                          1.2*sin(24*t-seed)+.6*sin(92*t+seed))
                path.append(q+envelope*shift)
            path[0],path[-1] = a,b
            cord(m,wrist,path,np.linspace(.72*width,.053*width,count+1),
                 'eefbff' if seed==0 else 'badcff',LIGHT,7)
            return path
        path = stroke(start,end,0,.008,48)
        for i,j in enumerate((5,11,18,26,34)):
            q = path[j]
            a = q+v(.072+.04*sin(.59*j),.052*(-1)**i,.074*sin(j))
            branch = stroke(q,a,j,.0035,24)
            for k in (8,15):
                b = branch[k]+v(.031,.023*cos(j),.039*cos(i+k))
                stroke(branch[k],b,j+k,.0014,12)
        for i in range(5):
            q = hand+v(.039+.013*cos(i),.019+.013*i,.021*sin(i))
            stroke(q,path[2+i],i+1,.0024,18)
    else:
        grasp(m, wrist, hand, unit(Y-.14*X), s, CAST, METAL, 1.34)
