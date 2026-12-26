"""Broken timber, woodland plants and drying flax in local tile units."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, radial, soil, vec
from landscape_finish import bank, grass, spray
from organic_surface import island
from rural_vehicles import beam, dark, oak, rope
from scenery_parts import unit, up

moss = vec([.137, .188, .047])
sap = vec([.443, .257, .116])
rust = vec([.39, .142, .053])


def branch(p, path, radii, colour=bark, sides=9, broken=False):
    """Sweep a fluted cross section. Transport its frame around the bends."""
    path = np.array(path)
    tangent = unit(path[1]-path[0])
    right = unit(np.cross(tangent, up if abs(tangent[1]) < .91 else [1, 0, 0]))
    phase = p.rng.uniform(0, tau)
    rows = []
    for j, (q, radius) in enumerate(zip(path, radii, strict=True)):
        tangent = unit(path[min(j+1, len(path)-1)]-path[max(0, j-1)])
        across = unit(np.cross(tangent, right))
        right = np.cross(across, tangent)
        row = []
        for i in range(sides):
            a = tau*i/sides+.12*sin(j*.92+phase)
            d = cos(a)*right+sin(a)*across
            r = radius*(1+.155*cos(3*a+phase)+.118*sin(7*a+j*.83))
            end = broken and j == len(path)-1
            cut = radius*p.rng.uniform(-.57, .41) if end else 0
            row.append((q+d*r+tangent*cut, d))
        rows.append(row+[row[0]])
    for i in range(sides):
        start = len(p.vertices)
        hue = colour*p.rng.uniform(.66, 1.28)
        for j, row in enumerate(rows):
            for point, d in row[i:i+2]:
                n = unit(d*.67+.33*row[i][1])
                p.vertices.append((point, n, (0, 0), hue))
            if j:
                a = len(p.vertices)-4
                p.faces.extend(((a, a+1, a+2), (a+2, a+1, a+3)))
        island(p, start, 0, ((j/(len(path)-1), k/sides) for j in range(len(path)) for k in (i, i+1)))
    if broken:
        centre = path[-1]-tangent*radius*.65
        for i, (q, d) in enumerate(row[:-1]):
            b = row[i+1][0]
            p.face([q, b, centre], sap*p.rng.uniform(.62, 1.37))
            if i%3:
                root = q*.74+centre*.26
                tip = q+radius*(tangent*p.rng.uniform(.41, 1.84)-d*.256)
                p.stem(root, tip, radius*.137, sap if i%2 else colour, 4, radius*.019)
    else:
        for i in range(sides):
            p.face([row[i][0], row[i+1][0], path[-1]], colour)
    return rows


def blade(p, q, end, width, colour, curl=.024):
    d = unit(end-q)
    r = unit(np.cross(d, up if abs(d[1]) < .96 else [1, 0, 0]))*width
    m = (end+q)*.5+up*curl
    start = len(p.vertices)
    p.face([q, m-r, end, m+r], colour)
    island(p, start, 1, [(0, .5), (.5, .04), (1, .5), (.5, .96)])


def litter(p, foot, r, count):
    for i in range(count):
        q = foot+radial(i*2.4)*r*p.rng.uniform(.11, .96)
        end = q+radial(p.rng.uniform(0, tau))*r*.31+up*.007
        blade(p, q, end, .074*r, (moss if i%3 else sap)*p.rng.uniform(.41, 1.14), .013)


def exposed(p):
    for s in (-1, 1):
        bank(p, s*.61, 0, .194, .24, .203, soil)
        litter(p, vec([s*.53, .014, .146]), .201, 16)
    for k in range(4):
        path = []
        for i in range(13):
            t = i/12
            a = tau*t/2
            path.append(vec([.662*cos(a)+.113*sin(6*t+k),
                             (.497-.051*k+.105*cos(9*t+2*k)+.088*sin(5*t))*sin(a)+.03,
                             .051*(k-1.6)+.156*sin(8*t+2*k)]))
        radii = [(.048+.044*cos(i*.53)**2)*(1-.155*k)*(1.36-.81*i/12) for i in range(13)]
        branch(p, path, radii, bark if k%2 else dark*1.55, 9)
        for i in (2, 4, 7, 9, 11):
            a = path[i]
            b = a+vec([.078*cos(i), -.117, .067])
            c = b+vec([.113*sin(i+k), -.124, .035])
            p.stem(a, b, .034, dark, 6, .024)
            p.stem(b, c, .026, bark, 5, .011)
            p.stem(b, b+vec([.079, -.106, -.077]), .019, dark, 4, .005)
            if (i+k)%2:
                p.stem(c, vec([c[0]+.087, 0, c[2]]), .014, bark, 4, .004)
            if k < 2:
                q = a+up*radii[i]*.86
                p.tuft(q, [.093, .043, .066], moss, 6, 3, .39)
                spray(p, q, radial(i)+up*.48, .179, moss, 7)
                grass(p, q, .094, 12)


def split(p):
    base = vec([-.423, 0., 0.])
    path = [base+vec([.093*t+.031*sin(4*t), .697*t, .036*sin(5*t)]) for t in np.linspace(0, 1, 7)]
    rows = branch(p, path, [.274, .227, .204, .195, .191, .176, .164], dark*1.42, 19, True)
    for i in range(9):
        d = radial(i*tau/9)
        branch(p, [path[2], base+d*.204+up*.081, base+d*.329], [.103, .077, .018], bark, 6)
        start = i%3
        for j in range(start, 5):
            p.stem(rows[j][2*i][0], rows[j+1][2*i][0], .017, dark*.69, 4, .012)
        if i%2:
            q = rows[3][2*i][0]
            spray(p, q, d+up*.62, .168, moss, 9)
    fall = [vec([-.293+t*1.048, .132+.293*(1-t)**2, -.027+.063*sin(t*4)]) for t in np.linspace(0, 1, 8)]
    branch(p, fall, np.linspace(.148, .106, 8), bark, 14, True)
    for i in (2, 4, 5):
        q = fall[i]
        branch(p, [q, q+vec([.027, .121, .083]), q+vec([.132, .233, .117])],
               [.059, .037, .025], dark, 6, True)
        for j in range(4):
            p.tuft(q+vec([.083*sin(j), .089, .071*cos(j)]), [.082, .049, .064], moss, 5, 2, .34)
    for x in (-.44, .208, .554):
        litter(p, vec([x, .011, .122]), .194, 19)
        grass(p, vec([x, .015, .104]), .179)


def fungus(p, foot, h, pigment, morel=False):
    """Bent stipe, flared gills and an uneven margin. Morels have deeply pitted caps."""
    rng = p.rng
    d = radial(rng.uniform(0, tau))
    lean = rng.uniform(.066, .296)
    def centre(t):
        return foot+h*(up*t+d*(t*lean+.051*sin(5*t)))
    bone = vec([.594, .449, .299])
    p.stem(foot, centre(.317), h*.117, bone*.72, 7, h*.068)
    p.stem(centre(.317), centre(.709), h*.07, bone, 7, h*.089)
    if morel:
        profile = [(.398, .083), (.436, .212), (.578, .233), (.731, .211), (.88, .156), (.999, .029)]
    else:
        brim = rng.uniform(.53, .751)
        profile = [(.627, .071), (brim, .401), (brim+.071, .427), (.903, .257), (.971, .114)]
    width = rng.uniform(.731, 1.27)
    n = 10 if morel else 13
    rings = []
    hue = pigment*rng.uniform(.62, 1.29)
    for j, (t, r) in enumerate(profile):
        ring = []
        for i in range(n):
            a = tau*(i+.33*(j%2) if morel else i)/n
            edge = 1+.106*sin(a*3+lean*47)+.054*cos(a*5+j*.7)
            point = centre(t)+h*r*width*(radial(a)*edge+up*(.177*sin(a+lean*21)+.106*sin(4*a)))
            ring.append(point)
        if j:
            for i, q in enumerate(ring):
                a, b = rings[-1][i-1], rings[-1][i]
                shade = bone*(.54+.18*(i%2)) if j == 1 else hue*rng.uniform(.89, 1.07)
                if morel and 1 < j:
                    corners = [a, ring[i-1], q, b]
                    pit = np.mean(corners, axis=0)-radial(tau*(i-.34)/n)*h*.069
                    for k, point in enumerate(corners):
                        p.face([corners[k-1], point, pit], shade*1.41)
                        pos, normal, uv, _ = p.vertices[-1]
                        p.vertices[-1] = pos, normal, uv, shade*.136
                else:
                    p.face([a, ring[i-1], q, b], shade)
                    if not morel and j > 1:
                        for k in range(-4, 0):
                            pos, _, uv, c = p.vertices[k]
                            normal = unit(pos-centre(.616)+up*.037*h)
                            p.vertices[k] = pos, normal, uv, c
        rings.append(ring)
    for i in range(n):
        p.face([ring[i-1], centre(1.), ring[i]], hue*1.164)


def flax(p):
    for k, z in enumerate((-.392, .384)):
        for s in (-1, 1):
            x = s*.681
            for sign in (-1, 1):
                beam(p, (x, 0, z+sign*.181), (x+.026, .844, z), .062, .067, bark)
            beam(p, (x, .374, z), (x*.61, .758, z), .046, .069, dark)
            for i in range(3):
                p.hoop(vec([x+.024, .727+i*.031, z]), .081, .017, rope, 10)
            grass(p, vec([x+.023, 0, z+.097]), .131)
        p.stem((-.785, .782, z), (.792, .771, z), .061, oak, 11, .049, True)
        for i in range(6):
            x = (i-2.5)*.216+p.rng.uniform(-.024, .028)
            q = vec([x, .825, z])
            tint = vec([.569, .371, .132])*p.rng.uniform(.59, 1.27)
            for s in (-1, 1):
                tie = q+vec([.029*sin(i), -.144, s*.074])
                tip = tie+vec([.053*sin(i*3+k), -p.rng.uniform(.348, .506), .039*s])
                p.stem(q, tie, .054, tint, 7, .041)
                p.stem(tie, tip, .036, tint*.73, 8, .073)
                p.hoop(tie, .047, .013, dark, 9)
                for j in range(12):
                    d = radial(tau*j/12)
                    a = q+d*.049
                    b = tie+d*.044
                    c = tip+d*.092-up*p.rng.uniform(-.059, .122)
                    w = np.cross(up, d)*p.rng.uniform(.009, .021)
                    start = len(p.vertices)
                    p.band([a-w, b-w, c-w*.37], [a+w, b+w, c+w*.37], [d]*3, tint*p.rng.uniform(.64, 1.34))
                    island(p, start, 2, [(0, .1), (0, .19), (.23, .1), (.23, .19), (1, .1), (1, .19)])
            for j in range(3):
                a = q+vec([.053*sin(j*3), .018, -.06])
                p.stem(a, a+vec([-.022, .007, .134]), .024, tint, 5)
