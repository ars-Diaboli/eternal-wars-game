"""Waterline habitats on eroded banks. The roots extend below the flood plane."""
from math import cos, sin, tau

import numpy as np

from marsh_plants import blade
from obstacle_parts import FLINT, MOSS, PEAT, UP, paint, radial


def shoal(s, x, z, width, depth, crown, *, n=16):
    """Continuous low wet lip with mud flutes and an asymmetric, drier crest."""
    rim = [s.u(.8, 1.13) for _ in range(n)]
    for j, (r, lift) in enumerate(((1, -.19), (.94, -.017), (.74, .021), (.48, .74*crown), (.22, crown))):
        ring = []
        for i, size in enumerate(rim):
            a = tau*i/n
            run = r*size*cos(a)
            y = lift+(crown*.29*(run+sin(3*a)*r)+s.u(-.014, .014) if j > 1 else 0)
            p = (x+width*(run-.2*(1-r)), y, z+depth*(r*size*sin(a)+.21*sin(run*4)))
            tint = MOSS if j >= 3 and sin(a*3) > .3 else PEAT
            ring.append(s.point(p, tint*s.u(.81, 1.16)*(.59+.116*j)))
        if j:
            s.strip('soil', prev+[prev[0]], ring+[ring[0]])
        prev = ring
    centre = s.point((x-.2*width, crown, z), PEAT)
    for i in range(n):
        s.tri('soil', prev[i-1], centre, prev[i])


def arrowhead(s):
    """Sagittaria has two basal lobes on each blade and whorls of three-petalled flowers."""
    shoal(s, 0, 0, .39, .31, .068)
    for k in range(10):
        a = k*2.4
        foot = np.array([-.11 if k%2 else .118, -.058, .035*sin(a)])
        out, side = radial(a), radial(a-tau/4)
        scale = s.u(.64, 1.12)
        node = foot+out*.121+UP*s.u(.175, .38)
        s.tube([foot, (foot+node)*.5+UP*.04-out*.031, node], [.014, .009, .005], MOSS, 4)
        along = out*.72+UP*s.u(.4, 1.12)
        tint = paint('8c9d51')*s.u(.74, 1.18)
        # A continuous midrib from the petiole socket to the point, between swept-back wings.
        points = []
        for x, y, shade in ((0, 0, .65), (-.076, -.119, .96), (-.081, .027, .78),
                            (-.051, .133, 1.06), (0, .239, 1.27), (.056, .114, 1.13),
                            (.075, .016, .9), (.052, -.108, .86)):
            p = node+scale*(side*x+along*y+UP*(y*.32-abs(x)*.39))
            points.append(s.point(p, tint*shade, (.5+5*x, .68-2.7*y)))
        for sign in (-1, 1):
            rib = s.point(node+scale*(along*.088+UP*(.029+sign*.012)), tint*(1+.29*sign), (.5, .47))
            for i, v in enumerate(points):
                if sign > 0:
                    s.tri('birch', rib, points[i-1], v)
                else:
                    s.tri('birch', rib, v, points[i-1])
    for k in range(2):
        tip = np.array([.094-.21*k, .59-.14*k, -.03-.05*k])
        s.tube([[.04, -.04, 0], [.02, .27, -.04], tip], [.012, .008, .004], MOSS, 5)
        for i in range(4):
            start = tip-.052*(i//2)*UP
            a = i*2.4+k
            node = start+.06*radial(a)+UP*.027
            s.tube([start, node], [.006, .003], MOSS, 3)
            for j in range(3):
                b = a+j*tau/3
                p = node+radial(b)*.045+UP*(.019+.013*cos(b-a))
                side = radial(b-tau/4)*.024
                ring = (node, (node+p)*.5-side, p-.58*side, p+.58*side, (node+p)*.5+side)
                rim = [s.point(q, paint('fff5dc'), uv) for q, uv in
                       zip(ring, ((.5, 1), (0, .5), (.25, 0), (.75, 0), (1, .5)))]
                for h in range(1, 4):
                    s.tri('birch', rim[0], rim[h], rim[h+1])
            s.rock(node, (.015, .018, .015), paint('e2a53e'), 'soil', n=5)
    for i in range(6):
        s.rock([.28*cos(i), -.059, .21*sin(i)], (.09, s.u(.061, .115), .062), FLINT, n=6)


def lotus(s):
    """Fluted shields rise out of the water towards tilted, pitted receptacles."""
    shoal(s, -.1, -.043, .35, .29, .052)
    for j in range(11):
        a = j*2.4
        centre = radial(a)*(.34*(j/11)**.56)+UP*(.033+s.u(0, .05) if j > 3 else .145-.017*j)
        r = s.u(.108, .174)
        tint = paint('9a954b' if j in (5, 10) else '7b914e')*s.u(.81, 1.13)
        s.tube([centre*.86-UP*.23, centre], [.012, .005], MOSS, 4)
        hub = s.point(centre, tint*.68, (.5, .5))
        for band, reach in enumerate((.58, 1)):
            rim = []
            for i in range(18):
                b = tau*i/18
                radius = reach*(.78 if i == 3 and j%2 else s.u(.95, 1.05))
                rise = .21*reach**2+.23*sin(b+a)*reach+.087*cos(5*b+a)*reach**2
                p = centre+r*(radial(b)*radius+UP*rise)
                uv = (.5+.46*radius*cos(b), .5+.46*radius*sin(b))
                rim.append(s.point(p, tint*(.86+.17*(i%2)+.13*band), uv))
            if not band:
                for i in range(18):
                    s.tri('birch', hub, rim[i], rim[i-1])
            else:
                s.strip('birch', rim+[rim[0]], inner+[inner[0]])
            inner = rim
    for j, (x, z, h, lean) in enumerate(((-.157, .044, .314, -.39), (.083, -.06, .42, .31),
                                         (.218, .124, .225, .55))):
        tip = np.array([x, h, z])
        axis = np.array([sin(lean), cos(lean), 0])
        across = np.array([cos(lean), -sin(lean), 0])
        side = np.array([0., 0., 1.])
        s.tube([[x*.43, -.138, z], tip-axis*.17-UP*.065, tip], [.013, .011, .008], MOSS, 5)
        tint = paint('bd8b46' if j == 1 else '906539')
        for k, (rise, radius) in enumerate(((0, .012), (.045, .059), (.088, .078), (.08, .061))):
            rim = []
            for i in range(14):
                a = tau*i/14
                t = tip+axis*rise+(across*cos(a)+side*sin(a))*radius*s.u(.96, 1.04)
                rim.append(s.point(t, tint*(.6, .93, 1.24, .93)[k], (i/14, 1-k/3)))
            if k:
                s.strip('birch', prev+[prev[0]], rim+[rim[0]])
            prev = rim
        top = tip+axis*.081
        hub = s.point(top, tint*.82, (.5, .5))
        for i in range(14):
            s.tri('birch', prev[i-1], hub, prev[i])
        for i in range(8):
            a = tau*i/7
            p = top+(across*cos(a)+side*sin(a))*(.044 if i else 0)
            dark = s.point(p+axis*.003, PEAT*.21)
            ring = [s.point(p+axis*.006+.014*(across*cos(b*tau/6)+side*sin(b*tau/6)), PEAT*.6)
                    for b in range(6)]
            for k in range(6):
                s.tri('soil', ring[k-1], dark, ring[k])


def rice(s):
    """Erosion has cut through one bund and bowed the woven retaining hurdles."""
    u = s.u
    for side in (-1, 1):
        for j in range(3):
            if side > 0 and j == 1:
                continue
            shoal(s, side*.735, (j-1)*.52, .16, .423, u(.09, .156))
    for j in range(6):
        x = -.69+j*.274
        s.tube([[x, -.156, -.71], [x+u(-.061, .041), u(.167, .34), -.71]], [.031, .019],
               n=6, split=.037)
    for j in range(4):
        path = [[-.69+i*.274, .015+j*.046+u(-.02, .014), -.71+.039*(-1)**(i+j)]
                for i in range(6 if j < 2 else 4)]
        s.tube(path, [.025]*len(path), paint('967356'), 4)
    for i in range(5):
        for j in range(5):
            if (i, j) in ((0, 3), (2, 0), (3, 2), (4, 2)):
                continue
            base = np.array([(i-2)*.253+u(-.042, .042), -.056, (j-2)*.261+u(-.06, .06)])
            h = (.64-.053*j)*u(.75, 1.08)
            for k in range(7):
                drift = radial(k*2.4)*u(.05, .203)+[.073, 0, 0]
                tint = paint('9b9b42' if k%3 else 'ccb15e')
                tip = base+drift+UP*h*u(.22, .76)
                blade(s, base+.16*drift, tip, u(.011, .022), tint*u(.61, 1.07), bow=h*.228)
            for k in range(2):
                out = np.array([.131, 0, .057*(-1)**k])+radial(u(-2, 2))*.095
                tip = base+out*.59+UP*h*u(.67, .93)
                s.tube([base, base+UP*h*.37, tip], [.012, .007, .004], paint('a38444'), 4)
                for side in (-1, 0, 1):
                    head = tip+out*(.64-.2*abs(side))+[0, -.076, side*.041]
                    bend = (tip+head)*.5+UP*u(.041, .082)
                    s.tube([tip-UP*.031*abs(side), bend, head], [.003, .016, .004],
                           paint('e2b15d')*u(.79, 1.13), 5, key='birch')


def silt(s):
    """A tapered sandbar, trailing reed roots and a few stranded flood sticks."""
    u = s.u
    for j in range(5):
        x = (j-2)*.315
        z = .08*sin(j*1.72)
        shoal(s, x, z, .359, .309-.04*j, .156-.018*j)
        for k in range(5-j//2):
            a = u(.37, 2.85)
            base = np.array([x, .11-.016*j, z])
            out = radial(a)*(.34-.047*j)
            s.tube([base, base+.41*out+UP*.039, base+.69*out-UP*.015, base+out-UP*.146],
                   [.021, .016, .008, .004], PEAT*1.23, 4)
        for k in range(4):
            t = (k-2)*.07
            foot = np.array([x+t, -.045, z+u(-.106, .106)])
            h = u(.383, .758)*(1-.138*j)
            for m in range(6):
                a = 2.4*m+j
                end = foot+UP*h*u(.33, .85)+radial(a)*u(.058, .22)+[.142, 0, 0]
                tint = paint('85843d' if m%3 else 'b19a5c')
                blade(s, foot+radial(a)*.023, end, u(.011, .023), tint*u(.73, 1.13), bow=h*.272)
            if k in (0, 3):
                tip = foot+UP*h*1.183+[.205, 0, .032]
                s.tube([foot, foot+UP*h*.57+[.043, 0, 0], tip], [.015, .009, .004], MOSS, 4)
                for m in range(4):
                    wisp = radial(m*2.4)*.044+UP*.091+[.064, 0, 0]
                    bud = tip-UP*(.032*m)
                    s.tube([bud, bud+wisp*.46, bud+wisp], [.004, .014, .003],
                           paint('b48861')*u(.81, 1.11), 4, key='birch')
    s.tube([[-.43, -.041, .345], [.19, .093, .22], [.773, .04, .125]],
           [.052, .042, .024], n=8, split=.091)
    s.tube([[.177, .086, .215], [.32, .114, .244], [.421, .221, .19]], [.024, .016, .01], n=6)
    for j in range(11):
        s.rock([u(-.89, .78), -.05, u(.19, .317)], (u(.061, .14), u(.061, .145), .078),
               FLINT*u(.6, 1.09), n=7)


def build(s):
    {"tidal_arrowhead": arrowhead, "tidal_lotus": lotus, "tidal_rice": rice, "tidal_silt": silt}[s.name](s)
