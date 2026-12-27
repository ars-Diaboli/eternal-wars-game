"""Fitted woodland obstacles. Stems, leaf litter and animal traces share the existing landscape atlases."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, leaf, radial, soil, vec
from landscape_finish import bank, grass, scree
from organic_surface import island
from rural_vehicles import dark, oak
from scenery_parts import unit, up
from woodland_parts import branch, exposed, fungus, litter, moss, rust, sap, split

side = vec([1., 0., 0.])
front = vec([0., 0., 1.])
holly = vec([.052, .207, .073])
ochre = vec([.356, .249, .067])


def timber(p, path, radii, colour=bark, sides=8, broken=False):
    """Reuse the fluted branch sweep on the wagon atlas, with grain along each limb."""
    first = len(p.vertices)
    rings = branch(p, path, radii, colour, sides, broken)
    for k in range(first, first+2*sides*len(path)):
        pos, normal, _, paint = p.vertices[k]
        u, v = (p.islands[k]-.026)/.448
        p.vertices[k] = pos, normal, (u, v*.5), paint
        p.timber.add(k)
    return rings


def leaflets(p, q, tip, half, tint):
    """Two curved shoulders, a shaded fold and a short, drooping tooth at the tip."""
    d = tip-q
    cross = unit(np.cross(d, up))*half
    curl = p.rng.uniform(-.28, .36)
    rib = q+d*.46+up*half*.43
    for sign in (-1, 1):
        flank = sign*cross
        heel = q+d*.21+flank*.87+up*half*(.08+sign*curl)
        edge = q+d*p.rng.uniform(.55, .7)+flank+up*half*(.12-sign*curl)
        for a, b, light in ((q, heel, .78), (heel, edge, 1.), (edge, tip, 1.12)):
            p.face([rib, a, b][::sign], tint*light*(1+sign*.09))


def ivy_leaf(p, q, tip, half, tint):
    """Ivy carries two extra basal lobes."""
    d = tip-q
    cross = unit(np.cross(d, up))*half
    rib = q+d*.43+up*half*.31
    for s in (-1, 1):
        a = rib+cross*s+up*half*p.rng.uniform(-.45, .05)
        pts = [q, a, tip, rib]
        uv = [(0, .5), (.43, .5+s*.46), (1., .5), (.43, .5)]
        if s < 0:
            pts.reverse()
            uv.reverse()
        k = len(p.vertices)
        p.face(pts, tint*(1+s*.12))
        island(p, k, 1, uv)
        ear = q+cross*s*.77+up*.012-d*.12
        lobe = q+d*.68+cross*s*.77-up*.009
        p.face([q, ear, a][::s], tint*.83)
        p.face([a, lobe, tip][::s], tint*.96)


def fern(p, base, size, count=5, pairs=5):
    """Fronds unfurl from a single crown. The pinnae narrow as the rachis curls over."""
    phase = p.rng.random()*tau
    for j in range(count):
        d = radial(phase+j*2.4)
        width = np.cross(d, up)
        r = size*p.rng.uniform(.77, 1.17)
        tilt = p.rng.uniform(.36, .86)
        tint = (holly if j%3 else moss)*p.rng.uniform(.84, 1.45)
        def rib(t):
            return base+r*(d*t*tilt+up*t*(1.84-t*tilt*1.67))
        p.stem(base, rib(.52), r*.036, moss, 3, r*.019)
        p.stem(rib(.52), rib(1), r*.023, moss, 3, r*.007)
        for k in range(pairs):
            t = .19+.77*k/pairs
            for s in (-1, 1):
                q = rib(t+s*.019)
                length = (.31-.17*t)*r
                tip = q+length*(d*.59+width*s*(1.07-.43*t)+up*(.34-.72*t))
                across = unit(np.cross(tip-q, up))*length*.227
                m = .57*q+.43*tip+up*.011
                start = len(p.vertices)
                p.face([q, m+across, tip, m-across], tint*p.rng.uniform(.78, 1.18))
                island(p, start, 1, [(0, .5), (.43, .94), (1, .5), (.43, .06)])


def nest(p, foot, r, eggs=False):
    """Fine woven cup at ground level, coarse loose twigs in an abandoned crow nest."""
    rng = p.rng
    phase = rng.random()*tau
    last = []
    for radius, y, shade in ((.33, .01, .5), (.714, .23, .62), (.873, .479, .73),
                             (.781, .451, .765), (.47, .19, .43)):
        row = []
        for j in range(12):
            a = phase+j*tau/12
            d = radial(a)*radius*(1+.075*cos(3*a)+.048*sin(5*a))
            row.append(foot+r*(d+up*(y+.057*cos(a*3)+.055*sin(7*a))))
        if last:
            for j, b in enumerate(row):
                p.face([last[j-1], row[j-1], b, last[j]], bark*shade*rng.uniform(.61, 1.32))
        last = row
    for j in range(12):
        p.face([row[j-1], foot+up*r*.14, row[j]], soil)
    for layer in range(3):
        twig = []
        for i in range(17):
            a = i*tau/16+layer*1.147+phase
            d = radial(a)*(.87+.076*cos(3*a)+.038*sin(5*a))
            twig.append(foot+r*(d+up*(.412+.069*layer+.059*sin(6*a+layer))))
        for a, b in zip(twig, twig[1:]):
            p.stem(a, b, r*.052, (sap if layer == 1 else oak)*rng.uniform(.41, 1.19), 3, r*.042)
    for i in range(15 if eggs else 11):
        a = i*2.4+phase
        y = rng.uniform(.21, .64)
        radius = .574+.546*y
        q = foot+r*(radial(a)*radius+up*y)
        tint = (sap if i%3 else bark)*rng.uniform(.34, 1.05)
        for s in (-1, 1):
            end = foot+r*(radial(a+s*rng.uniform(.51, .96))*radius+up*(y+s*.118))
            if i%3 == 0:
                end += r*radial(a+1.3*s)*(.51 if eggs else .88)
            p.stem(q, end, r*(.043 if eggs else .061), tint, 3, r*.019)
    if eggs:
        for i in range(3):
            d = radial(phase+i*tau/3)
            q = foot+r*(d*.243+up*.402)
            p.tuft(q, vec([.19, .234, .183])*r, vec([.62, .669, .497]), 7, 4, .024)
            for k in range(5):
                n = radial(k*2.4+i)
                a = q+r*(n*.113+up*.181)
                p.face([a+side*r*.024, a-side*r*.027, a+front*r*.04], soil)


def bracken(p):
    bank(p, -.036, .01, .345, .362, .088, soil)
    nest(p, up*.064, .235, True)
    for i in range(3):
        q = radial(i*2.4)*.232+up*.021
        fern(p, q, .177, 2, 4)
        grass(p, q, .091, 8)


def anthill(p):
    """Needle pairs lie against the actual slopes. A sunken crown opens into dark galleries."""
    rng = p.rng
    last = []
    for y, r in ((0, .421), (.072, .311), (.207, .211), (.28, .137), (.303, .057), (.238, .034)):
        row = []
        for j in range(21):
            a = j*tau/21
            row.append(radial(a)*r*(1+.073*sin(3*a)+.063*cos(5*a))+side*y*.138
                       +up*y*(1+.027*sin(a*4)+.04*cos(3*a)))
        if last:
            for j, q in enumerate(row):
                base = dark*.35 if r < .05 else bark*rng.uniform(.65, 1.35)
                p.face([last[j-1], row[j-1], q, last[j]], base)
                if r > .05:
                    slope = q-last[j]
                    cross = row[j-1]-q
                    for k in range(5):
                        a = last[j]+slope*rng.uniform(.11, .83)+cross*rng.random()+up*.007
                        v = slope*rng.uniform(.09, .76)+cross*rng.uniform(-1.16, 1.16)
                        w = unit(np.cross(v, up))*rng.uniform(.002, .007)
                        p.face([a-w, a+w, a+v], rng.choice([oak, sap, dark])*rng.uniform(.51, 1.23))
        last = row
    for j, q in enumerate(row):
        p.face([row[j-1], up*.19+side*.04, q], dark*.12)
    for j in range(5):
        d = radial(2.4*j)
        bank(p, d[0]*.325, d[2]*.325, .123, .085, .046, moss*.67)
        grass(p, d*.324, .114, 12)
        litter(p, d*.331+up*.021, .093, 8)


def fruit(p, q, d):
    shoulder = q+d*.097+up*.032
    centre = shoulder+d*.035-up*.061
    p.stem(q, shoulder, .007, bark, 3, .005)
    p.stem(shoulder, centre, .005, moss, 3, .003)
    for i in range(5):
        pos = centre+radial(i*2.4)*.03-up*.012*i
        hue = vec([.043, .021, .046]) if i%3 else vec([.21, .03, .037])
        p.tuft(pos, vec([.029, .034, .027]), hue, 5, 2, .17)


def bramble(p):
    for j in range(4):
        d = radial(j*2.4)
        base = d*.081
        h = p.rng.uniform(.297, .492)
        path = [base+up*h*(1-(1-1.42*t)**2)+d*.254*t+radial(j*2.4+1.23)*.063*sin(5*t)
                for t in np.linspace(0, 1, 7)]
        timber(p, path, np.linspace(.024, .009, 7), dark*1.35, 5)
        for i, q in enumerate(path[1:]):
            a = radial(j*2.4+i*2.68)
            tip = q+a*.089+up*(.031+.033*cos(i*2.8))
            p.stem(q, tip, .007, moss, 3, .004)
            for angle in (-1.02, 0, 1.02):
                length = (.124-abs(angle)*.031)*p.rng.uniform(.78, 1.18)
                end = tip+radial(j*2.4+i*2.68+angle)*length+up*(.036-.018*i+.034*sin(j+i))
                leaflets(p, tip, end, length*.32, (holly if i%3 else leaf)*p.rng.uniform(.58, 1.13))
            p.face([q, q+up*.023, q-a*.039-up*.012], sap*.81)
            if i == 4 or (i == 2 and j%2):
                fruit(p, q, radial(j*2.4+.68*sin(i)))
        if j%2 == 0:
            bank(p, base[0], base[2], .231, .193, .092, soil)
        grass(p, d*.198, .181, 17)


def morel(p, foot, h, phase, tint):
    """A tilted, narrowing sponge. Stagger the honeycomb ridges and soften the pit walls."""
    d = radial(phase)
    def axis(t):
        return foot+h*(up*t+d*(.22*t+.044*sin(t*4.9)))
    p.stem(foot, axis(.26), .142*h, sap*1.31, 8, .103*h)
    p.stem(axis(.26), axis(.52), .112*h, vec([.598, .471, .304]), 8, .091*h)
    last = []
    n = 10
    for j, (t, r) in enumerate(((.366, .099), (.391, .213), (.538, .232), (.681, .192),
                                 (.833, .153), (.951, .081), (.993, .021))):
        row = []
        for i in range(n):
            a = (i+.39*sin(j*2.7)+p.rng.uniform(-.23, .23))*tau/n+phase
            radius = r*(1+.076*sin(a*3+phase)+.061*cos(a*4+j*.81))
            row.append(axis(t)+h*(radial(a)*radius+up*(.039*cos(a*3+j*.73)+.034*sin(a)+.03*sin(i*3+j))))
        if last:
            for i, q in enumerate(row):
                corners = [last[i-1], row[i-1], q, last[i]]
                shade = tint*p.rng.uniform(.74, 1.25)
                if j in (1, 6):
                    p.face(corners, shade*.91)
                    continue
                pit = np.mean(corners, axis=0)
                pit += (axis(t)-pit)*.193
                if h < .25 or (j+i*3)%5 == 0:
                    for k, point in enumerate(corners):
                        p.face([corners[k-1], point, pit], shade*1.13)
                        pos, normal, uv, _ = p.vertices[-1]
                        p.vertices[-1] = pos, normal, uv, shade*.136
                    continue
                inner = [pit+(v-pit)*p.rng.uniform(.23, .667) for v in corners]
                for k, point in enumerate(corners):
                    p.face([corners[k-1], point, inner[k], inner[k-1]], shade)
                    for index in range(-4, 0):
                        pos, normal, uv, _ = p.vertices[index]
                        nrm = unit(normal*.17+unit(pos-axis(t)+up*.082*h)*.83)
                        p.vertices[index] = pos, nrm, uv, shade*(.24 if index >= -2 else 1.28)
                p.face(inner, shade*.17)
        last = row
    for i, q in enumerate(row):
        p.face([row[i-1], axis(1.007), q], tint)


def morels(p):
    bank(p, 0, -.031, .298, .31, .092, soil)
    for i, (x, z, h) in enumerate([(-.153, .088, .334), (.116, -.093, .387),
                                   (.197, .123, .224)]):
        foot = vec([x, .024, z])
        morel(p, foot, h, i*2.4, sap*(.49+.122*i))
        grass(p, foot+side*.065, .176, 12)
        litter(p, foot+up*.049, .146, 6)
    fern(p, vec([-.183, .034, -.17]), .222, 4, 4)


def shoot(p, base, height, d, leaves=5):
    """Stagger side shoots up the rising whips. Break the line of paired leaves."""
    angle = p.rng.uniform(-1.3, 1.3)
    path = [base+height*(up*t+d*(1.48*t-.48*t*t)+radial(angle)*.046*sin(5*t))
            for t in np.linspace(0, 1, 6)]
    timber(p, path, [.044, .034, .026, .019, .011, .005], bark, 5)
    for i, q in enumerate(path[2:]):
        a = i*2.4+angle
        end = q+height*(radial(a)*.213+up*(.215-.035*i))
        p.stem(q, end, .009, oak, 4, .005)
        for j in range(leaves):
            t = (j+1)/leaves
            root = q+(end-q)*t
            size = p.rng.uniform(.084, .152)*(.86+.21*height)
            tip = root+size*(radial(a+(-1)**j*(1.71-t*1.35))+up*p.rng.uniform(-.57, .81))
            leaflets(p, root, tip, size*.409, (leaf if i%2 else holly)*p.rng.uniform(.61, 1.36))


def stool(p, q, r, h):
    """Old hazel pollard. Roots flare out below a weathered, raised lip around the cut."""
    crown = q+up*h+side*r*.18
    rings = timber(p, [q, q+up*h*.28, crown-up*h*.17, crown, crown-up*.011],
                   [r*1.36, r, r*.83, r*.96, r*.72], dark*1.51, 11)
    for j in range(11):
        a, b = rings[-1][j][0], rings[-1][j+1][0]
        p.face([a, b, crown+up*.003], sap*p.rng.uniform(.85, 1.39))
    for j in range(5):
        d = radial(2.4*j)
        root = q+d*r*1.83
        timber(p, [q+d*r*.67+up*h*.79, q+d*r*1.14+up*h*.23, root],
               [r*.44, r*.39, r*.113], bark, 5)
    bank(p, q[0], q[2], 1.74*r, 1.42*r, .61*r, soil)


def coppice(p):
    for j, (x, z, h, size) in enumerate([(-.519, .026, .24, .58), (.048, -.079, .166, .81),
                                         (.547, .08, .137, .412)]):
        base = vec([x, 0., z])
        stool(p, base, .153, h)
        for k in range(2 if j != 1 else 3):
            d = radial(j*1.66+k*2.4)
            shoot(p, base+up*.068+d*.122, size*p.rng.uniform(.84, 1.17), side*d[0]*.272, 6)
        fern(p, base+front*.141+up*.021, .257, 4, 4)


def hazel(p):
    stool(p, np.zeros(3), .307, .322)
    for j in range(11):
        d = radial(j*2.4)
        shoot(p, d*.225+up*.147, p.rng.uniform(.587, 1.043), d*(.245 if j%3 == 0 else .518), 9)
        q = d*.38
        fern(p, q+up*.03, .347, 5, 5)
        litter(p, q+up*.017, .193, 13)


def ivy(p):
    """Runners follow the bend of the fallen bough. Broad lobed leaves hang off the sides."""
    def axis(t):
        return vec([1.422*t-.741, .164+.04*sin(t*4.32), .064*sin(t*5.42)])
    path = [axis(t) for t in np.linspace(0, 1, 10)]
    timber(p, path, np.linspace(.184, .131, 10), dark*1.46, 13, True)
    timber(p, [path[1], path[0], path[0]-side*.056], [.163, .166, .151], dark, 9, True)
    for i in (2, 5, 7):
        q = path[i]
        timber(p, [q, q+vec([.061, .128, -.121]), q+vec([.033, .282, -.164])],
               [.084, .048, .022], bark, 6, True)
        bank(p, q[0], q[2], .277, .214, .098, soil)
    for i in range(3):
        last = None
        for j in range(29):
            t = j/29
            theta = t*(11.2+1.53*i)+2.38*i
            d = front*cos(theta)+up*sin(theta)
            q = axis(t)+d*(.187-.047*t)
            if last is not None:
                p.stem(last, q, .012, bark, 4, .011)
            last = q
            if d[1] < -.46:
                continue
            start = q+d*.034
            p.stem(q, start, .007, moss, 3)
            tip = start+side*(.097*(-1)**j)+d*.088-up*.043
            ivy_leaf(p, start, tip, p.rng.uniform(.043, .081), holly*p.rng.uniform(.62, 1.54))


def dam(p):
    """A low mud sill packed with crossed sticks and gnawed ends, snagged on irregular forks."""
    for x, z, h in ((-.573, -.018, .239), (-.237, .024, .305), (.123, -.036, .233), (.532, .018, .191)):
        bank(p, x, z, .326, .241, h, soil)
        grass(p, vec([x, 0., .193]), .188, 17)
    for i in range(21):
        x = p.rng.uniform(-.346, .343)
        z = p.rng.uniform(-.196, .178)
        y = .112+.017*i
        slope = p.rng.uniform(-.137, .176)
        a = vec([x-.489, y-slope, z])
        b = vec([x+.515, y+slope, -.71*z])
        c = (a+b)*.5+radial(i*2.4)*.103-up*.037
        r = p.rng.uniform(.034, .076)
        colour = (bark if i%3 else dark)*p.rng.uniform(.72, 1.67)
        timber(p, [a, (.5*a+.5*c)+up*.021, c, b], [r, r*.94, r*.79, r*.53], colour, 6)
        p.stem(a, a+unit(a-c)*r*1.57, r*.981, sap*.85, 6, .006, True)
        twig = c+radial(i*2.4)*.182+up*.112
        p.stem(c, twig, r*.56, colour, 5, r*.34)
        p.stem(twig, twig+side*.169+up*.06, r*.37, colour, 4, .006)
    for x, z, lean, h in ((-.468, .132, -.261, .431), (.246, .147, -.21, .583), (.447, -.111, .14, .411)):
        base = vec([x, 0., z])
        knee = base+vec([lean*.21, h*.47, .061])
        timber(p, [base, knee, base+vec([lean, h, .033])], [.083, .067, .044], bark, 7, True)
        timber(p, [knee, knee+vec([.226, .149, .037])], [.051, .012], oak, 5)


def windthrow(p):
    """Water fills the pit where the soil slab tipped up with the trunk."""
    bank(p, .279, -.041, .563, .584, .076, soil)
    bank(p, .323, -.03, .391, .478, .032, vec([.049, .114, .084]), .061)
    timber(p, [vec([-.731, .141, -.227]), vec([-.555, .251, -.125]), vec([-.302, .412, 0.])],
           [.167, .196, .293], dark*1.32, 13)
    timber(p, [vec([-.605, .218, -.162]), vec([-.739, .136, -.231])],
           [.174, .148], bark, 9, True)
    # Large clods cling high on one shoulder. Exposed roots rake down the torn edge.
    for i in range(12):
        d = up*cos(i*2.4)+front*sin(i*2.4)
        q = vec([-.242, .509, 0.])+d*p.rng.uniform(.239, .428)
        q[0] += q[1]*.157
        p.tuft(q, [.153, .211, .206], soil*p.rng.uniform(.73, 1.56), 9, 4, .317)
        origin = vec([-.294, .391, 0.])
        knee = q+side*.096
        tip = knee+d*p.rng.uniform(.217, .391)+side*p.rng.uniform(.064, .254)
        timber(p, [origin, q, knee, tip], [.108, .074, .041, .019], bark, 7, True)
        for j in (1, -1):
            hook = knee+d*.108+front*.129*j+side*.114
            timber(p, [knee, hook, hook-up*.183+side*.057], [.034, .021, .004], dark, 5)
    for x, z in ((.224, -.469), (.479, -.382), (-.227, .48), (.335, .454)):
        fern(p, vec([x, .011, z]), .298)
        scree(p, vec([x, .018, z]), .156, 6)


def sett(p):
    """Earth turns under at two arched mouths. Pale spoil fans lead out through the bracken."""
    bank(p, -.094, -.304, .648, .392, .371, soil)
    for x, z, s in ((-.267, .083, 1.), (.224, .007, .823)):
        base = vec([x, 0., z])
        last = []
        for dz, w, h, tint in ((-.284, .387, .356, bark), (.041, .313, .327, soil),
                                (.241, .191, .201, soil*.83), (.183, .164, .153, dark*.322)):
            row = []
            for j in range(14):
                a = j*tau/26
                q = base+vec([w*cos(a), h*abs(sin(a))**.72, dz])*s
                row.append(q+radial(j*2.4)*p.rng.uniform(.009, .032))
            if last:
                for j in range(1, len(row)):
                    p.face([last[j-1], last[j], row[j], row[j-1]], tint*p.rng.uniform(.68, 1.27))
            last = row
        for j in range(1, len(row)):
            p.face([row[j-1], row[j], base+front*.101*s], dark*.112)
        for j in (-1, 1):
            start = base+side*j*.189*s
            timber(p, [base+up*.293*s, start+up*.233*s+front*.168*s,
                       start+front*.234*s, start+front*.44*s], [.046, .044, .027, .013], dark, 6)
            q = start+front*.34*s
            bank(p, q[0], q[2], .121, .241, .094, oak*.67)
            scree(p, q+front*.121, .145, 7)
    for i in range(8):
        d = radial(2.78+i*.51)
        q = d*.587+front*.049
        fern(p, q, p.rng.uniform(.231, .312))
        grass(p, q, .211)


def ring(p):
    """Fruit in uneven flushes along a broken ring, with quiet ground left at the centre."""
    for a, count in ((.19, 3), (1.42, 4), (2.57, 2), (3.15, 3), (4.39, 4), (5.62, 2)):
        q = radial(a)*.58
        bank(p, q[0], q[2], .234, .189, .058, soil)
        fern(p, q+radial(a)*.029+up*.034, .264, 4, 4)
        litter(p, q+up*.022, .228, 22)
        hue = p.rng.choice([rust*.816, sap, oak, ochre])
        for i in range(count):
            angle = a+.192*(i-count*.5)
            root = radial(angle)*p.rng.uniform(.49, .636)
            h = p.rng.uniform(.201, .327) if i == 1 else p.rng.uniform(.114, .223)
            fungus(p, root+up*.012, h, hue)
            grass(p, root, h*.527, 8)


def rookery(p):
    """Open crooked crowns. Crooks on the sheltered side carry the abandoned stick nests."""
    for j, (x, z, h, lean) in enumerate([(-.799, .017, 1.051, -.091), (-.099, -.149, 1.396, .164),
                                         (.818, .157, .886, -.119)]):
        base = vec([x, 0., z])
        fork = base+up*h*.422+side*lean
        shoulder = base+vec([lean*.227, h*.713, -.081])
        top = base+vec([lean*.78, h, -.027])
        timber(p, [base, base+up*.172, fork, shoulder, top], [.211, .124, .102, .068, .031], dark*1.36, 10, True)
        bank(p, x, z, .297, .274, .134, soil)
        for i in range(6):
            d = radial(i*2.4+j)
            timber(p, [base+up*.239, base+d*.199+up*.084, base+d*.297],
                   [.077, .059, .019], dark*1.26, 6)
            start = fork if i%3 else shoulder
            joint = start+d*p.rng.uniform(.123, .251)+up*.162
            crook = joint+up*p.rng.uniform(.083, .226)+d*.098
            end = crook+up*p.rng.uniform(.123, .283)+radial(i)*.138
            timber(p, [start, joint, crook, end], [.067, .047, .026, .008], bark*.86, 6)
            for k in range(3):
                q = joint+(crook-joint)*k*.43
                a = q+radial(i*1.62+k*3.1)*.139+up*.069
                b = a+d*.054+up*p.rng.uniform(.056, .182)
                timber(p, [q, a, b], [.022, .014, .003], dark, 4)
                p.stem(a, a-d*.071+up*.096, .012, bark, 4, .003)
            if i == 1 or i == 5 and j == 1:
                nest(p, crook-up*.037, .172)
        if j != 2:
            nest(p, top-up*.072, .219)
        fern(p, base+front*.182+up*.028, .331, 4)


def glade(p):
    """Broken, tapering windfalls frame the clearing. Brackets run along the decaying wood."""
    for a, b, r in [((-1.044, .141, -.173), (.454, .14, -.641), .172),
                    ((.533, .151, -.616), (1.081, .129, .324), .141),
                    ((-.311, .104, .559), (-1.077, .134, .354), .114)]:
        path = [vec(a)*(1-t)+vec(b)*t+up*.037*sin(t*5)+front*.043*cos(t*4) for t in np.linspace(0, 1, 9)]
        branch(p, path, np.linspace(r, r*.71, 9), dark*1.67, 13, True)
        branch(p, [path[1], path[0]], [r, r*.91], bark, 9, True)
        for i in (2, 6):
            q = path[i]
            branch(p, [q, q+vec([.064, .156, .066]), q+vec([.132, .22, .163])],
                   [.074, .046, .021], bark, 6, True)
        for i, q in enumerate(path[1:-1]):
            p.tuft(q+up*r*.683, [.138, .043, .078], moss, 7, 3, .39)
            if i%3 == 0:
                for k in range(3):
                    a = q+front*r*.864+up*(k-.8)*.047+side*.038*k
                    p.tuft(a, [.094, .021, .071], sap*(1-k*.19), 8, 3, .13)
        litter(p, path[0]-up*(path[0][1]-.017), .26, 24)
    for x, z, s in [(-.98, .107, .38), (-.617, .493, .341), (-.169, .437, .443),
                     (.267, .512, .312), (.815, .363, .405), (.542, -.381, .376),
                     (.061, -.479, .313), (-.69, -.358, .435), (-.541, .19, .228)]:
        q = vec([x, .039, z])
        bank(p, x, z, .246, .184, .096, moss*.72)
        fern(p, q, s*.78, 7, 6)
        litter(p, q-up*.018, .226, 14)
    for j in range(6):
        fungus(p, vec([-.542+.114*sin(j), 0., .201*cos(j)]), p.rng.uniform(.107, .226), rust*.94)


HABITATS = {
    "ants": anthill, "arch": exposed, "bramble": bramble, "coppice": coppice,
    "fairy": ring, "glade": glade, "hazel": hazel, "hollow": windthrow,
    "ivy": ivy, "morels": morels, "nest": bracken, "rookery": rookery,
    "sett": sett, "split": split, "sticks": dam,
}
