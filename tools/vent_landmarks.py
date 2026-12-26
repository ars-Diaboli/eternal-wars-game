"""Volcanic vents, ash beds and burnt stands in blocked-cell coordinates."""
from math import cos, sin, tau

import numpy as np

from habitats import Habitat, unit
from landscape_finish import sky_access
from landscapes import export
from ridge_landscapes import _charts, _debris, _neighbours, _surface
from vent_materials import textures


HEIGHTS = {
    'ashen_chimneys': 1.525, 'black_slag_heap': 1.376, 'blister_field': .631,
    'burnt_orchard': 1.783, 'cinderwood_stump': .686, 'coalwood_skeletons': 1.363,
    'furnace_crown': 1.691, 'glass_jaws': 1.983, 'petrified_grove': 1.332,
    'pyre_of_roots': .769, 'riven_forge': 1.772, 'smothered_hearth': 2.2,
    'volcano_large_fire_caldera': 2.266,
}
MODELS = {'scenery_'+('' if k.startswith('volcano_') else 'landmark_')+k for k in HEIGHTS}
ASH, ROCK, CHAR, MELT = range(4)


def radial(a):
    return np.array([cos(a), 0., sin(a)])


UP = np.array([0., 1., 0.])


class Fireground(Habitat):
    def __init__(self, key, pattern):
        super().__init__(key, pattern)
        self.key = key
        self.colour = {}
        self.melt = {}

    def apron(self):
        """Feather cinder drifts into the terrain. Deposit fragments along the leeward sides."""
        u, w = self.u, self.w
        n = 20*w
        rings = []
        outline = [(a, .484*u(.89, 1)/(abs(cos(a))**3+abs(sin(a))**3)**(1/3))
                   for a in (tau*j/n for j in range(n))]
        for r, h in ((1, -.109), (.91, .017), (.79, .054), (.63, .075),
                     (.46, .084), (.29, .071), (.11, .073)):
            ring = []
            for a, distance in outline:
                t = r*distance*w
                y = h+(.029*cos(4*a+5*t)+u(-.022, .022) if r < 1 else 0)
                ring.append((t*cos(a), y, t*sin(a)))
            rings.append(ring)
        self.shell(rings, ASH, .76, bottom_cap=False)
        self.soil = np.asarray(self.points)[np.asarray(self.faces)].transpose(1, 0, 2)
        for i in range(w*7):
            a = i*2.399+u(-.23, .23)
            x, _, z = radial(a)*u(.21, .399)*w
            size = u(.087, .19)
            for k in range(4):
                self.chip(x+u(-size, size), z+u(-size, size), size, size*u(.49, .85),
                          size*u(.73, 1.39), ASH if k > 1 else ROCK, 6 if not k else 5,
                          [(0, .89), (.57, 1), (1, .61)], angle=a+u(-.32, .32))
                size *= u(.56, .86)

    def pillar(self, x, z, width, depth, h, heading, lean, *, vent=False, glass=False):
        """A cleaved fin or eroded hollow chimney, with exposed joints and undercut sides."""
        u = self.u
        n = 21 if vent else 13
        phase, slope = u(0, tau), u(.12, .28)
        a = np.arange(n)*tau/n
        radius = (np.abs(np.cos(a))**4+np.abs(np.sin(a))**4)**(-.25)
        radius *= [u(.78, 1.04) for _ in a]
        split = np.maximum(0, np.cos(a+phase))**7
        crown = np.maximum(.69, 1+slope*np.cos(a-phase)-.31*split+[u(-.082, .084) for _ in a])
        profile = [(0, 1.25), (.21, 1.09), (.39, 1), (.48, .87), (.52, .94),
                   (.71, .82), (.84, .72), (.96, .65), (1, .57)]
        if glass:
            profile = [(0, 1), (.25, .92), (.74, .83), (.91, .62), (1, .17)]
        if vent:
            profile += [(.94, .45), (.83, .41), (.69, .37)]
        rings = []
        first = len(self.points)
        for j, (t, scale) in enumerate(profile):
            broken = split*max(0, 1-abs(t-.61)/.25)
            k = radius*scale*(1-.26*broken)*[u(.93, 1.06) for _ in a]
            dx, dz = width*k*np.cos(a)+lean*t, depth*k*np.sin(a)
            y = h*(t+(crown-1)*t**2+[u(-.017, .017) for _ in a])
            if vent and j == len(profile)-1:
                y = np.full(n, h*.594)
            rings.append(np.stack((x+dx*cos(heading)-dz*sin(heading), y,
                                   z+dx*sin(heading)+dz*cos(heading)), axis=1))
        self.shell(rings, ROCK, top_cap=False, bottom_cap=False)
        glowing = vent and self.key != 'smothered_hearth'
        for i in range(len(self.points)-first):
            j = i//n
            light = (.65+.37*profile[j][0])*u(.87, 1.12)
            if glass:
                tint = (.49, .54, .69)
            elif vent and j > 9:
                tint = (1., .42, .19) if glowing else (.36, .34, .33)
            else:
                tint = (1., .98, .93)
            self.colour[first+i] = np.array(tint)*light
        self.cap(rings[-1], MELT if glowing else ROCK)

    def cap(self, ring, zone):
        """Separate the recessed melt from the overhanging wall, sharing the contact edge."""
        rim = np.asarray(ring)
        centre = rim.mean(axis=0)
        first = len(self.points)
        self.points.extend(rim)
        self.points.append(centre)
        n = len(ring)
        self.slots.extend([zone]*(n+1))
        self.soft.extend([(.5, 1.)]*(n+1))
        for j in range(n):
            self.faces.append((first+n, first+(j+1)%n, first+j))
        if zone == MELT:
            local = (rim-centre)[:, [0, 2]]
            for j, uv in enumerate(local/np.abs(local).max(axis=0)):
                self.melt[first+j] = .75+.209*uv
            self.melt[first+n] = (.75, .75)

    def chimneys(self):
        """Break up the main flues with leaning spalls, clinker and collapsed rim segments."""
        self.apron()
        u = self.u
        # Positions follow linked cracks. Alter the flue count and keep each skyline asymmetric.
        layouts = {
            'ashen_chimneys': [(-.37, -.22, .39, .31, 1.37), (.32, -.05, .34, .27, .96),
                               (-.14, .39, .27, .23, .63), (.53, -.44, .21, .17, .46)],
            'blister_field': [(-.35, -.26, .46, .37, .44), (.37, .21, .41, .32, .34),
                              (.39, -.41, .31, .26, .27), (-.33, .45, .34, .28, .23)],
            'furnace_crown': [(.03, -.09, .57, .51, .84), (-.55, .28, .24, .21, .41)],
            'riven_forge': [(.03, -.21, .31, .47, .69), (-.19, .40, .27, .17, .44)],
            'smothered_hearth': [(-.21, -.18, .45, .42, 1.85), (.41, .02, .38, .32, 1.17)],
        }
        for x, z, w, d, h in layouts[self.key]:
            a = u(-.36, .36)
            self.pillar(x, z, w, d, h, a, u(-.44, .44)*w, vent=True)
            count = 4 if self.key == 'blister_field' else 5
            for j in range(count):
                b = j*tau/count+u(-.18, .18)
                pos = (x, 0, z)+radial(b)*u(.71, 1.09)*min(w, d)
                self.pillar(pos[0], pos[2], w*u(.27, .53), d*u(.17, .31),
                            h*u(.24, .79), b, u(-.21, .41)*w)
        if self.key == 'furnace_crown':
            for j in range(9):
                a = j*tau/9+u(-.23, .23)
                pos = radial(a)*u(.47, .63)
                self.pillar(pos[0], pos[2], u(.15, .26), u(.13, .22),
                            .91-.55*sin(a)+u(-.32, .22), a, u(-.032, .21))
        elif self.key == 'riven_forge':
            for side in (-1, 1):
                for j in range(7):
                    z = -.61+.194*j
                    h = 1.26-.66*abs(z)-.31*side+u(-.31, .26)
                    self.pillar(side*u(.27, .57)-.25*z, z, u(.18, .27), .189,
                                h, .24, side*u(.13, .29))
        elif self.key == 'smothered_hearth':
            self.slag(24, .65)

    def slag(self, count, h):
        """Angular spill with aligned broken clinker faces, graded from boulders to shards."""
        u = self.u
        for i in range(count):
            angle = i*2.4
            t = (i/count)**.68
            x, _, z = radial(angle)*t*.362*self.w
            size = u(.18, .29)*self.w*(1-.53*t)
            first = len(self.points)
            self.rock(x, z, -.03, size, size*u(.51, .76), (.28+.86*(1-t))*h*u(.72, 1.18),
                      ROCK, n=8, profile=[(0, 1.09), (.47, 1), (.73, .84), (.94, .72), (1, .53)],
                      lean=(.12*t, -.07*t), angle=u(.13, .61), rough=.26)
            for j in range(first, len(self.points)):
                self.colour[j] = (.67, .63, .61)

    def jaws(self):
        self.apron()
        u = self.u
        for side in (-1, 1):
            for i in range(6):
                z = -.46+i*.166
                height = (1.51-.22*side-.117*i)*u(.68, 1.07)
                self.pillar(side*u(.21, .39)-.22*z, z, u(.18, .31), u(.14, .207),
                            height, .26, side*u(.13, .39))
                for j in range(3):
                    self.pillar(side*u(.13, .37), z+u(-.25, .25), u(.073, .16), u(.042, .12),
                                height*u(.48, 1.27), .26+u(-.39, .39), side*u(-.21, .19), glass=True)

    def limb(self, pts, radii, n=7, shade=1., split=False):
        """Bend one taper along the shoot. Tear the fibres at broken ends."""
        u = self.u
        pts = np.asarray(pts)
        along = unit(np.gradient(pts, axis=0))
        side = np.eye(3)[np.argmin(abs(along[0]))]
        angles = np.arange(n)*tau/n
        flutes = np.array([u(.71, 1.22) for _ in angles])
        rings = []
        for i, (p, r, axis) in enumerate(zip(pts, radii, along)):
            side = unit(side-axis*np.dot(side, axis))
            d = np.outer(np.cos(angles), side)+np.outer(np.sin(angles), np.cross(side, axis))
            section = p+r*d*flutes[:, None]
            if split and i == len(pts)-1:
                section += r*np.outer([u(-.76, 1.47) for _ in angles], axis)
            rings.append(section)
        self.shell(rings, CHAR, tint=shade, top_cap=not split, bottom_cap=False)
        if split:
            self.cap(rings[-1], CHAR)

    def trunk(self, x, z, h, r, *, stump=False, mineral=False):
        u = self.u
        origin = np.array([x, -.014, z])
        phase = u(0, tau)
        tilt = radial(phase)*h*u(.13, .32)
        if stump:
            tilt *= .51
        path = [origin+(t*h)*UP+tilt*t+radial(phase+i*1.9)*r*u(.16, .43)
                for i, t in enumerate((0, .13, .29, .41, .56, .71, .86, 1))]
        shades = 1.07 if mineral else .76
        self.limb(path, r*np.array([1.54, 1.27, .98, .93, .76, .64, .5, .47]), 15, shades, True)
        for i in range(10 if stump else 6):
            a = i*2.4+phase
            reach = r*u(1.81, 3.14)
            end = origin+radial(a+.37)*reach
            self.limb([path[2], origin+r*radial(a)+UP*.16, origin+.68*radial(a-.22)*reach+UP*.11,
                       end+UP*.068, end*1.1], r*np.array([.31, .47, .28, .17, .068]), 6, shades)
        if stump:
            for i in range(14):
                a = i*2.4
                self.limb([path[2]+radial(a)*r*.69, path[5]+radial(a)*r*.54,
                           path[7]+radial(a+.1)*r*.43+UP*u(-.08, .21)],
                          [r*.19, r*.18, r*.052], 5, shades*u(.71, 1.27), True)
            return
        for i in range(5):
            a = i*2.4+phase
            start = path[2+i]
            length = h*u(.33, .54)
            d = radial(a)
            branch = [start, start+length*(d*.36+UP*u(-.09, .27))]
            for k in range(3):
                branch.append(branch[-1]+length*(radial(a+u(-.82, .82))*u(.156, .29)+UP*u(.11, .32)))
            width = r*u(.21, .39)
            self.limb(branch, width*np.array([1.2, 1, .77, .52, .31]), 7, shades, True)
            for k in (1, 2, 3):
                d = radial(a+(-1)**k*u(.72, 1.66))
                tip = branch[k]+(d+UP*u(.26, 1.3))*length*u(.22, .39)
                self.limb([branch[k], tip, tip+length*(.092*d+UP*u(.12, .29))],
                          [width*.49, width*.29, width*.064], 5, shades)
        if mineral:
            for i in range(4):
                foot = origin+radial(i*2.4)*r
                self.pillar(foot[0], foot[2], r*.59, r*.51, h*u(.26, .61), u(0, tau), -.018)

    def stand(self):
        self.apron()
        u = self.u
        if self.key == 'cinderwood_stump':
            self.trunk(-.061, -.14, .68, .252, stump=True)
            # Sparse burnt fireweed at the foot of the split stump.
            for x, z in ((.42, -.33), (-.54, .06), (.26, .41), (-.26, .54)):
                for i in range(12):
                    start = (x, .056, z)+radial(i*2.4)*u(.031, .151)
                    tip = start+UP*u(.104, .31)+radial(i*2.4)*u(.04, .13)
                    self.limb([start, tip, tip+UP*.067], [.016, .011, .004], 4)
            return
        if self.key == 'pyre_of_roots':
            self.trunk(-.27, -.12, .49, .151, stump=True)
            for i in range(6):
                a = i*2.4
                start = radial(a)*self.u(.42, .71)+UP*.073
                d = radial(a+tau/4)
                root = [start, start+UP*.12+d*.113, start*.57+UP*.31+d*.31,
                        start*.19+UP*.34, -.59*start+UP*.247, -.94*start+UP*.092+radial(i)*.143]
                self.limb(root, [.039, .066, .076, .092, .072, .029], 9, u(.56, .84), True)
                for j in (1, 2, 3, 4):
                    bend = root[j]+radial(a+j)*.139+UP*u(-.117, .144)
                    self.limb([root[j], bend, bend+radial(a)*.143+UP*.041], [.041, .023, .008], 5)
            return
        stands = {
            'burnt_orchard': [(-.67, -.54, 1.36), (.34, -.72, 1.13), (.71, .29, .83),
                              (-.44, .54, 1.09), (.13, .11, .61)],
            'coalwood_skeletons': [(-.46, -.37, 1.21), (.62, -.44, .77), (.48, .42, .93),
                                   (-.79, .56, .44)],
            'petrified_grove': [(-.57, -.31, 1.11), (.49, -.62, .73), (.36, .51, .93)],
        }
        stone = self.key == 'petrified_grove'
        for x, z, h in stands[self.key]:
            self.trunk(x, z, h, u(.11, .151) if stone else u(.086, .124),
                       stump=h < .7, mineral=stone)

    def caldera(self, pattern):
        """A notched fault rim stands above partly cooled lava. Preserve the four open corners."""
        x, z, margin, tris = _surface(pattern.split('/'), np.random.default_rng(41149))
        x, z = x-2.5, z-2.5
        a, b = (x-.119+.14*z)*.89, (z+.156)*1.13
        radius, theta = np.hypot(a, b), np.arctan2(b, a)
        ripple = (.046*np.sin(9*x+12*z)+.068*np.sin(9*z-2*x)+.021*np.sin(26*z+28*x))
        dip = theta+.125*radius
        radii = radius+.14*np.sin(3*dip)-.083*np.sin(5*dip)+ripple
        channel = np.sin(15*dip+.31*np.sin(x*5+z*2))*.5+.5
        cut = np.maximum(0, np.cos(dip-1.11))**14
        rim = 1.33-.22*np.sin(dip)+.14*np.sin(5*dip)-.31*channel**3-.47*cut
        y = rim*np.exp(-1.56*np.maximum(0, radii-1.04))+.23*channel+ripple
        y += .078*np.sin(13*y+3*theta)+.092*np.tanh(14*(y-.74))
        # Stepped benches fall inwards. A collapsed sector exposes a wider lava shelf.
        wall = np.clip((radii-.607-.226*cut)*3.36, 0, 1)
        level = .75+.057*ripple
        shelf = level+wall*(np.maximum(y, level+.18)-level)
        blend = np.clip((radii-1.)/.26, 0, 1)
        y = shelf+blend*(np.maximum(.11, y)-shelf)
        y = -.093+(y+.093)*np.clip(margin*2.43-.13, 0, 1)
        y = .69*y+.31*_neighbours(y, tris)
        points = np.column_stack((x, y, z))
        mean = y[tris].mean(axis=1)
        zone = np.where(mean < .32, ASH, ROCK)
        floor = wall[tris].mean(axis=1) < .15
        zone[floor] = MELT
        sign = np.tanh(12*(y-_neighbours(y, tris)))
        tints = .94+.12*sign-.094*(1-channel)+.06*np.sin(18*y+4*x)
        paint = tints[:, None]*np.ones((1, 3))
        paint[(wall < .84) & (wall > 0)] *= [1, .68, .47]
        self.melt.update((j, (.75+.195*a[j], .75+.195*b[j])) for j in np.unique(tris[floor]))
        # Loose blocks break the outer slopes. Keep the lava and lip unobstructed.
        chips, faces, tones = _debris(points, np.where(radii > 1.22, margin, 0),
                                     channel, self.rng, self.w)
        return (np.vstack((points, chips)), np.vstack((tris, faces+len(points))),
                np.concatenate((zone, np.full(len(faces), ROCK))),
                np.vstack((paint, np.repeat(tones[:, None], 3, axis=1))))

    def assemble(self, pattern):
        if self.key == 'volcano_large_fire_caldera':
            return self.caldera(pattern)
        if self.key == 'glass_jaws':
            self.jaws()
        elif self.key == 'black_slag_heap':
            self.apron()
            self.slag(97, 1.24)
        elif self.key in ('burnt_orchard', 'cinderwood_stump', 'pyre_of_roots',
                          'petrified_grove', 'coalwood_skeletons'):
            self.stand()
        else:
            self.chimneys()
        p, f = np.array(self.points), np.array(self.faces)
        p[:, [0, 2]] *= np.minimum(1, (.5*self.w-.015)/np.max(abs(p[:, [0, 2]]), axis=0))
        tint = np.repeat(np.array(self.soft)[:, 1:2], 3, axis=1)
        for i, c in self.colour.items():
            tint[i] *= c
        return p, f, np.array(self.slots)[f[:, 0]], tint

    def save(self, path, pattern):
        p, f, zone, tint = self.assemble(pattern)
        p[:, 1] = (p[:, 1]-p[:, 1].min())*HEIGHTS[self.key]/np.ptp(p[:, 1]) - (.09 if self.w == 5 else .109)
        a, b, c = p[f].transpose(1, 0, 2)
        raw = np.cross(b-a, c-a)
        flat = unit(raw)
        axis = np.argmax(abs(flat), axis=1)[:, None]
        group = f+(axis+3*(np.take_along_axis(flat, axis, axis=1)<0))*len(p)
        if self.w == 5:
            group = f
        sums = np.zeros((len(p)*6, 3))
        for k in range(3):
            np.add.at(sums, group[:, k], raw)
        normals = unit(sums)[group]
        uv = _charts(1.69*p[f], flat, zone, .096)
        hot = zone == MELT
        if hot.any():
            uv[hot] = [[self.melt[i] for i in face] for face in f[hot]]
        tone = (.51+.49*sky_access(p, f))*np.clip(.65+p[:, 1]*2.63, .63, 1.)
        tint *= tone[:, None]
        tint[np.unique(f[hot])] = 1.
        data = np.concatenate((p[f], tint[f]*255, normals, uv), axis=2)
        rows, indices = np.unique(data.reshape(-1, 11), axis=0, return_inverse=True)
        maps = ('vent_albedo', 'vent_normal', 'vent_orm') + (('vent_emission',) if hot.any() else ())
        return export(path, rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], maps), emission=3 if hot.any() else None)


def build(folder, model, pattern, family, grounds, recipe):
    key = model.removeprefix('scenery_').removeprefix('landmark_')
    return Fireground(key, pattern).save(folder / (model+'.glb'), pattern)
