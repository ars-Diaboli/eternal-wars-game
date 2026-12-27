"""Broken timber, woodland plants and drying flax in local tile units."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, radial, soil, vec
from landscape_finish import bank, grass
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
    """A wind-scoured bole forks above the exposed roots. Keep a single arch of air below."""
    for x, z, r in ((-.536, -.026, .282), (.613, .03, .176)):
        bank(p, x, z, r, .235, r*.82, soil)
        litter(p, vec([x, .014, z+.123]), .192, 22)
        grass(p, vec([x*.78, .023, .16]), .182, 13)
    # Flared heel and a strong off-centre bend. The thinner roots turn back into the bank.
    path = list(map(vec, [(-.648, .032, -.03), (-.574, .207, .013), (-.486, .398, -.059),
                          (-.329, .446, -.064), (-.194, .473, .012), (.02, .461, .093),
                          (.24, .394, .052), (.348, .358, .002), (.459, .194, .024),
                          (.617, .132, .105), (.722, .016, .096)]))
    rows = branch(p, path, [.181, .159, .143, .121, .108, .096, .082, .076, .062, .046, .022],
                  bark, 15)
    for i, start in enumerate((1, 2, 4, 6, 7, 8)):
        sign = -1 if i < 3 else 1
        q = path[start]
        d = vec([sign*.092, -.173, (-1)**i*.167])
        a = q+d*.637
        b = a+d*.529+vec([-.071*sign, -.067, .031])
        c = vec([sign*(.482+.057*(i%3)), .114, b[2]])
        tip = vec([c[0]+sign*.116, .008, c[2]-.054])
        branch(p, [q, a, b, c, tip], [.088, .079, .053, .041, .013], dark*1.72, 8)
        for t in (.11, .43, .83):
            root = a+t*(b-a)
            bend = root+vec([sign*.094, -.071, -.032])
            end = bend+vec([-.036, -.163, .066])
            branch(p, [root, bend, end], [.026, .017, .004], bark, 5)
    for i in (2, 3, 5, 6, 9):
        q = max((v[0] for v in rows[i]), key=lambda v: v[1])
        for k in range(3):
            off = radial(k*2.4+i)
            p.tuft(q+off*.041, [.081, .034, .047], moss, 6, 3, .286)
        grass(p, q, .087, 9)
    for k in (3, 7):
        a = path[k]
        b = a+vec([.104, -.131, .022])
        c = b+vec([-.057, -.071, .06])
        branch(p, [a, b, c], [.041, .026, .01], dark, 6, True)
        for i in range(4):
            q = b+(c-b)*i*.25
            p.stem(q, q+vec([.028*cos(i), -.132, .035*sin(i)]), .009, bark, 4, .003)


def split(p):
    """The lightning scar peels back in long pale strips along the blackened trunk."""
    base = vec([-.448, 0., 0.])
    char = vec([.058, .042, .027])
    path = [base+vec([.089*t+.034*sin(4*t), .638*t, .034*sin(5*t)]) for t in np.linspace(0, 1, 8)]
    rows = branch(p, path, [.253, .227, .204, .195, .191, .162, .154, .138], char, 19, True)
    for i in range(8):
        d = radial(i*tau/8)
        branch(p, [path[3], base+d*.172+up*.083, base+d*.273, base+d*.339],
               [.102, .077, .042, .013], dark, 7)
        a = path[5]+d*.093
        tip = a+d*.062+up*(.334+.091*sin(i*1.6))
        branch(p, [a, a+d*.041+up*.216, tip], [.065, .049, .006], char if i%2 else dark, 6)
        for j in range(2, 6):
            p.stem(rows[j][2*i][0], rows[j+1][2*i][0], .019, char*.62, 4, .012)
    for i in range(4):
        offset = vec([.082-i*.068, 0., .142])
        a = path[2]+offset+vec([.066, 0., 0.])
        b = path[5]+offset
        tip = b+vec([-.019, .145+.075*i, .044])
        branch(p, [a, b, tip], [.036, .026, .004], sap*(.89-.11*i), 5)
    fall = [vec([-.292+t*1.046, .109+.342*(1-t)**2, -.042+.075*sin(t*4)]) for t in np.linspace(0, 1, 9)]
    branch(p, fall, np.linspace(.148, .091, 9), dark*1.476, 14, True)
    for i in (2, 4, 5):
        q = fall[i]
        branch(p, [q, q+vec([.027, .121, .083]), q+vec([.132, .238, .117])],
               [.059, .037, .025], char, 6, True)
        for j in range(4):
            p.tuft(q+vec([.083*sin(j), .089, .071*cos(j)]), [.082, .049, .064], moss, 5, 2, .34)
    for x in (-.443, .206, .554):
        bank(p, x, .011, .221, .183, .091, soil)
        litter(p, vec([x, .017, .131]), .193, 22)
        grass(p, vec([x, .011, .156]), .214)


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
