"""Rooted silver birches and trailing willows for the moor and winter landmarks."""
from math import cos, sin, tau

import numpy as np


UP = np.array([0., 1., 0.])


def radial(a):
    return np.array([cos(a), 0., sin(a)])


def unit(v):
    return v / max(1e-10, np.linalg.norm(v))


class _Tree:
    def __init__(self, scene, species, snow):
        self.scene = scene
        self.u = scene.u
        self.willow = species == 'willow'
        self.wood = 'bark' if self.willow else 'birch'
        self.snow = snow

    def vertex(self, point, tint, u, v):
        x, y, z = point
        return self.scene.vertex(x, z, y, tuple(tint), uv=(u, v))

    def strip(self, material, a, b):
        for i in range(len(a)-1):
            self.scene.tri(material, a[i], a[i+1], b[i])
            self.scene.tri(material, b[i], a[i+1], b[i+1])

    def limb(self, points, radii, n, tone, end):
        """Taper a fluted limb, carrying its ring frame through bends."""
        bark = np.array([128, 111, 93] if self.willow else [250, 246, 238])
        axis = unit(points[1]-points[0])
        u = unit(np.cross(axis, UP if abs(axis[1]) < .85 else radial(0)))
        grain = [self.u(.8, 1.18) for _ in range(n)]
        for j, (p, r) in enumerate(zip(points, radii)):
            t = j/(len(points)-1)
            axis = unit(points[min(j+1, len(points)-1)] - points[max(j-1, 0)])
            v = np.cross(axis, u)
            if np.linalg.norm(v) < 1e-5:
                v = np.cross(axis, UP if abs(axis[1]) < .85 else radial(0))
            v = unit(v)
            u = np.cross(v, axis)
            row = []
            for k in range(n+1):
                a = tau*k/n + t*.29
                g = grain[k % n]
                offset = (u*cos(a)+v*sin(a)) * (r*g)
                color = bark * (tone + (end-tone)*t) * (.5+.5*g)
                row.append(self.vertex(p+offset, color, k/n, 1-t))
            if j:
                self.strip(self.wood, prev, row)
            prev = row

    def drift(self, path, radii):
        """A narrow ridge of snow caught along the upper face of a low limb."""
        for i, (p, r) in enumerate(zip(path, radii)):
            v = unit(path[min(i+1, len(path)-1)]-path[max(i-1, 0)])
            across = unit(np.cross(v, UP))
            normal = np.cross(across, v)
            row = []
            for k in (-1, 0, 1):
                h = .46 if k else self.u(1.46, 1.94)
                pos = p + (normal*h + across*k*.93)*r
                color = np.array([200, 215, 222]) * (.72 if k else 1.12)
                row.append(self.vertex(pos, color, (k+1)/2, i/(len(path)-1)))
            if i:
                self.strip('stone', prev, row)
            prev = row

    def spray(self, a, b, width, twist, droop, light):
        """Fold the leaf spray around its stem, with a different roll at the tip."""
        axis = unit(b-a)
        side = unit(np.cross(axis, UP))
        normal = np.cross(axis, side)
        green = np.array([207, 220, 199] if self.willow else [217, 207, 194])
        tint = (green*(1-self.snow) + np.array([229, 238, 246])*self.snow) * light
        for j, t in enumerate((0., .52, 1.)):
            center = a+(b-a)*t + UP*(droop*t*(1-t))
            roll = twist + .61*t
            edge = (cos(roll)*side + sin(roll)*normal) * (width*.5)
            row = [self.vertex(center+edge*k, tint*(.78+.22*t), (1+k)/2, 1-t) for k in (-1, 1)]
            if j:
                self.strip('leaves', prev, row)
            prev = row


def broadleaf(scene, x, z, y, height, radius, budget, *, species='birch', snow=0.0, lean=(0, 0)):
    """Fit one branched tree within its share of the whole landmark's cap."""
    tree = _Tree(scene, species, snow)
    willow = tree.willow
    u = scene.u
    base = np.array([x, y, z])
    wind = np.array([lean[0], 0., lean[1]])
    # Leave room for the projecting tips of the outer sprays.
    radius *= .87
    phase = u(0, tau)
    girth = height * (u(.042, .057) if willow else u(.021, .034))
    # Reserve the trunk and exposed buttresses first. Each bough has a fixed
    # worst-case cost including all its forks, cutout sprays and snow.
    n = 7 if budget < 2100 else 10
    roots = 5 if budget < 2600 else 7
    forks = 2 if budget < 1750 else 3 if budget < 3100 else 4
    sides = 4 if budget < 2400 else 6
    sprays = 5 if budget < 2400 else 7
    frost = snow > .2
    fixed = 16*n + roots*16
    bough = 8*(sides+1) + 4*(sides+sprays)*forks + (12 if frost else 0)
    count = min(16, (int(budget)-fixed)//bough)
    if count < 4:
        raise ValueError(f'Too few triangles for a {species} at {budget}')

    for i in range(roots):
        a = phase+tau*i/roots + u(-.28, .28)
        reach = radius*u(.27, .61)
        tree.limb([base+UP*girth*2.7, base+UP*girth*.68+radial(a)*reach*.42,
                   base+radial(a+u(-.35, .35))*reach-UP*girth*.24],
                  [girth*.64, girth*.51, girth*.095], 4, .58, .37)
    leader = []
    widths = []
    for i in range(9):
        t = i/8
        axis = radial(phase+t*7.7) * (t**.55*radius*(.21 if willow else .13))
        leader.append(base+axis+wind*t+UP*height*(t*.89-.016))
        widths.append(girth*(1.55 if i == 0 else (1-t)**.81+.045))
    tree.limb(leader, widths, n, .66 if willow else .81, .94)

    for i in range(count):
        # A low fork carries a broad crown. Upper shoots close over the leader.
        t = i/(count-1)
        level = 2+5*t
        j = int(level)
        start = leader[j] + (leader[j+1]-leader[j])*(level-j)
        a = phase+i*2.4+u(-.44, .44)
        reach = radius*u(.57, .81)*(1-.68*t**2)
        rise = height*min((.89 if willow else .81)-level*.111,
                          u(.29, .45) if willow else u(.19, .37))
        bend = u(-.43, .43)
        path = [start]
        for f in (.22, .53, .78, 1.):
            lift = f+(.92 if willow else .12)*f*(1-f)
            path.append(start+radial(a+bend*f)*reach*f+UP*rise*lift+wind*f*.23)
        r = girth*(.54-.25*t)
        radii = [r, r*.82, r*.61, r*.39, r*.09]
        tree.limb(path, radii, sides+1, .82, .44 if not willow else .84)
        if frost and u(0, 1) < snow:
            tree.drift(path[1:], radii[1:])
        for k in range(forks):
            sign = (-1)**k
            origin = path[2+k%3]
            angle = a+bend+sign*u(.52, 1.38)
            ray = radial(angle)
            length = radius*u(.18, .35)
            if willow:
                # Willow twigs grow out along the shoulder of the limb before
                # curving down under the weight of the trailing shoots.
                joint = origin+radial(angle-.31*sign)*length*.52+UP*length*u(.04, .26)
                tip = origin+ray*length-UP*length*u(.11, .59)
                tree.limb([origin, joint, tip], [r*.34, r*.16, r*.04], sides, .81, .68)
            else:
                joint = origin+ray*length*.52+UP*height*u(.041, .093)
                tip = origin+ray*length+UP*height*u(.07, .14)
                tree.limb([origin, joint, tip], [r*.43, r*.24, r*.056], sides, .65, .35)
            light = u(.79, 1.18) * (.85+.15*t)
            for m in range(sprays):
                f = (m+u(.01, .98))/sprays
                root = joint*(1-f)+tip*f
                heading = angle+(-1)**m*u(.31, 1.54)
                if willow and (m == 0 or (m == 1 and (t > .45 or k == 0))):
                    # Fan the youngest leaves across the fork. The first
                    # spray arches upward, the second rolls over the rim.
                    root = origin+(joint-origin)*f*2
                    spread = angle+(heading-angle)*.72
                    lift = u(.015, .062) if m == 0 else u(-.11, -.035)
                    end = root+wind*.08+radial(spread)*radius*u(.29, .46)+UP*height*lift
                    tree.spray(root, end, radius*u(.19, .32), u(-.88, .21),
                               height*u(.12, .26), light*u(.94, 1.16))
                    continue
                if willow:
                    drop = height*u(.14, .32)*(.64+.46*f)
                    end = root+wind*.13+radial(heading)*radius*u(.08, .27)-UP*drop
                    width = radius*u(.102, .21)
                else:
                    drop = height*u(-.09, .12)
                    end = root+wind*.07+radial(heading)*radius*u(.23, .42)-UP*drop
                    width = radius*u(.21, .37)
                end[1] = min(end[1], y+height)
                tree.spray(root, end, width, u(-1.3, 1.0), height*u(.06, .17), light*u(.87, 1.12))
