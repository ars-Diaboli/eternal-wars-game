"""Frost-shattered glaciers, sunken snags and cave minerals in blocked cell units."""
from math import cos, sin, tau

import numpy as np

from habitats import Habitat, unit
from ice_materials import textures
from landscape_finish import sky_access
from landscapes import export
from ridge_landscapes import _charts

# Fitted height includes the buried skirt. The matching plan and intake
# numbers use the entire blocked pattern, including the low outer shoulders.
HEIGHTS = {
    'blue_archipelago': 1.987, 'driftwood_prison': 1.497, 'floes_at_anchor': .769,
    'glacier_teeth': 1.644, 'polar_crown': 1.518, 'rime_needles': 2.716,
    'shattered_shelf': 2.513, 'sunken_copse': 1.732, 'whitewater_breach': 2.063,
    'wind_cut_obelisk': 2.157, 'winter_jaws': .835,
    'blue_crystal_spray': 1.505, 'dripstone_organ': 1.763, 'flowstone_cataract': 1.716,
    'geode_cluster': 2.168, 'quartz_sanctuary': 1.918,
}
MODELS = {'scenery_landmark_'+key for key in HEIGHTS}

# Tilt and mass vary along each shear line. Each entry is x, z, half breadth,
# half depth, rise, azimuth, horizontal displacement of the top and crown taper.
RIDGES = {
    'whitewater_breach': [
        (-.55, -.25, .31, .49, 1.4, .44, -.29, .43),
        (.41, -.16, .43, .49, 1.26, -.23, .36, .39),
        (-.49, .43, .26, .37, .78, .35, -.11, .26),
        (.49, .55, .28, .21, .46, -.09, .09, .36)],
    'wind_cut_obelisk': [
        (.01, -.17, .39, .46, 1.96, -.4, .26, .56),
        (-.44, .06, .27, .49, 1.06, -.46, .12, .48),
        (.27, .45, .26, .36, .45, -.51, .29, .68)],
    'rime_needles': [
        (-.07, -.15, .26, .34, 2.32, .41, .19, .83),
        (.35, -.12, .16, .35, 1.73, .37, .46, .69),
        (-.48, -.21, .21, .28, 1.34, .28, -.16, .76),
        (-.16, .33, .22, .27, 1.09, .18, -.19, .67)],
}


class IceField(Habitat):
    def __init__(self, key, pattern):
        super().__init__(key, pattern)
        self.key = key
        self.height = HEIGHTS[key]
        self.mineral = key in ('geode_cluster', 'quartz_sanctuary', 'blue_crystal_spray',
                               'dripstone_organ', 'flowstone_cataract')
        self.wood = []

    def apron(self):
        """A low, eroded edge where the central mass joins the terrain."""
        n = 54 if self.w == 3 else 40
        phase = self.u(0, tau)
        a = np.arange(n)*tau/n
        edge = .9+.065*np.sin(5*a+phase)+.046*np.sin(9*a)+[self.u(-.06, .06) for _ in a]
        rings = []
        for r, h in ((1, -.102), (.95, -.014), (.81, .046), (.64, .077), (.39, .099), (.15, .099)):
            radius = .499*r*edge/(abs(np.cos(a))**3+abs(np.sin(a))**3)**(1/3)
            x, z = radius*self.w*np.cos(a), radius*self.d*np.sin(a)
            y = h+.027*np.sin(6*x+4*z+phase)+[self.u(-.017, .017) for _ in a]
            rings.append(np.stack((x, y, z), axis=1))
        self.shell(rings, 0 if self.mineral else 1, bottom_cap=False, tint=.83)
        self.soil = np.asarray(self.points)[np.asarray(self.faces)].transpose(1, 0, 2)

    def slab(self, x, z, w, d, h, angle, lean, taper, *, slot=1, chips=False):
        """Steep joint planes are interrupted by a melt notch and a slanting broken lip."""
        u = self.u
        n = 7 if chips else 13
        phase = u(0, tau)
        a = np.array([tau*(i+u(-.22, .22))/n for i in range(n)])+phase
        ca, sa = np.cos(a), np.sin(a)
        radius = (abs(ca)**4.5+abs(sa)**4.5)**(-1/4.5)
        radius *= [u(.91, 1.08) for _ in a]
        scar = np.maximum(0, np.cos(a-u(0, tau)))**5
        split = np.maximum(0, np.cos(a-u(0, tau)))**6
        tilt = u(.09, .29)*self.rng.choice((-1, 1))
        dip = u(-.22, .22)
        bevel = u(.021, .088)
        shoulder = u(.38, .72)
        drift = u(-.47, .47)*d
        rings = []
        levels = (0, .71, 1) if chips else (0, .14, shoulder-.083, shoulder, shoulder+.076, .86, .956, 1)
        for t in levels:
            notch = max(0, 1-abs(t-shoulder)/.14)
            worn = max(0, (t-.82)/.18)
            k = 1-t*taper-.24*scar*notch-.19*split*worn
            k -= bevel*max(0, (t-.955)/.045)
            k += np.array([u(-.035, .035) for _ in a])
            r = radius*np.maximum(.16, k)
            dx = w*ca*r + lean*t
            dz = d*sa*r + drift*t
            # Scale dip by local breadth so the ends of the narrowest
            # splinters cannot turn into paper-thin vertical fins.
            rise = t + min(1, (w+d)/h)*t*(tilt*ca+dip*sa) - .072*split*worn
            y = -.038+h*(rise+np.array([u(-.013, .013) for _ in a]))
            rings.append(np.stack((x+dx*cos(angle)-dz*sin(angle),
                                   y, z+dx*sin(angle)+dz*cos(angle)), axis=1))
        self.shell(rings, slot, tint=u(.79, 1.08), bottom_cap=False, top_cap=False)
        # Keep the dip across the broad top. An inset lip catches grazing light.
        start = len(self.points)-n
        self.points.append(rings[-1].mean(axis=0)+[0, .038*h, 0])
        self.slots.append(slot)
        self.soft.append(self.soft[-1])
        self.faces.extend((start+n, start+(i+1)%n, start+i) for i in range(n))

    def ledge(self, x, z, w, d, h, angle, lean, dip):
        """A fragment of a sloping table of ice, with a notched waterline."""
        u = self.u
        # A few long shears separate the broad plates. Indent a vertical
        # channel in the front edge and leave a lip of snow above it.
        corners = np.array([(-1, -.56), (-.68, -.94), (.47, -1), (.91, -.74),
                            (1, .21), (.79, .76), (.32, 1), (.13, .68),
                            (.04, .94), (-.67, .91), (-1, .66), (-.94, .09)])
        mid = (corners+np.roll(corners, -1, axis=0))*.5
        rim = np.stack((corners, mid), axis=1).reshape(-1, 2)
        rim *= np.array([u(.88, 1.07) for _ in rim])[:, None]
        a, b = rim.T
        rings = []
        drift = u(-.14, .14)
        for t, size in ((0, .94), (.14, 1), (.23, .79), (.28, .96), (.53, .89),
                        (.65, .82), (.69, .91), (.89, .93), (.98, .86), (1, .72)):
            r = size + .073*np.sin(9*a+3*b+t*7) + [u(-.039, .039) for _ in a]
            dx = w*a*r + lean*t
            dz = d*b*r + drift*t
            y = -.037+t*(h+r*(dip*a-.117*h*b))+[u(-.013, .013) for _ in a]
            rings.append(np.stack((x+dx*cos(angle)-dz*sin(angle),
                                   y, z+dx*sin(angle)+dz*cos(angle)), axis=1))
        self.shell(rings, 1, tint=u(.88, 1.02), bottom_cap=False, top_cap=False)
        start = len(self.points)-len(a)
        top = len(self.points)
        self.points.append(rings[-1].mean(axis=0)+[0, .009, 0])
        self.slots.append(1)
        self.soft.append(self.soft[-1])
        self.caps.extend(range(len(self.faces), len(self.faces)+len(a)))
        self.faces.extend((top, start+(i+1)%len(a), start+i) for i in range(len(a)))

    def shelf(self):
        if self.key == 'shattered_shelf':
            # One high face sheared along a fault, with stepped fallen slabs.
            groups = [(-.32, -.38, .69, .55, 1.87, .28, -.16, -.26),
                      (.56, -.27, .32, .56, 1.62, .28, .14, -.19),
                      (-.57, .17, .41, .32, 1.16, .22, -.09, -.19),
                      (.03, .29, .24, .26, .77, .23, .12, .09),
                      (.52, .47, .31, .26, .66, .34, .18, .16),
                      (-.47, .63, .42, .24, .45, .35, -.15, -.12)]
        else:
            # Tilted, separated bergs with a narrow ice-choked channel.
            groups = [(-.43, -.31, .41, .53, 1.42, -.52, -.29, .31),
                      (-.11, -.52, .23, .34, 1.17, -.51, .06, .14),
                      (.53, -.34, .24, .53, .61, -.28, .23, -.15),
                      (.34, .47, .47, .39, .87, -.47, .21, -.29),
                      (.69, .21, .24, .23, .65, -.31, .22, -.11),
                      (-.55, .55, .39, .29, .39, -.36, -.16, .11)]
        for x, z, w, d, h, angle, lean, dip in groups:
            self.ledge(x, z, w, d, h, angle, lean, dip)
            self.slab(x-.19*w, z+.78*d, w*.59, d*.31, h*.61, angle, lean*.88, .27)

    def glacier(self):
        u = self.u
        key = self.key
        if key in RIDGES:
            groups = RIDGES[key]
        elif key == 'glacier_teeth':
            # Narrow pressure plates, all faulted along the same oblique line.
            groups = [((j-3.5)*.303, .27*sin(j*.81), u(.17, .24), u(.32, .54),
                       h, -.41, u(.16, .33), u(.54, .79))
                      for j, h in enumerate((.47, .81, .56, 1.52, 1.21, .69, .93, .34))]
        elif key in ('polar_crown', 'winter_jaws'):
            groups = []
            for j in range(12):
                a = j*tau/12+u(-.073, .073)
                radius = u(.75, 1.05)
                h = u(.42, .9)*(1-.52*sin(a)) if key == 'polar_crown' else u(.19, .62)
                groups.append((radius*cos(a), radius*sin(a), u(.28, .44), u(.23, .36),
                               h, a, .21 if key == 'polar_crown' else -.19, u(.32, .73)))
        else:
            # Thin floes under and around individual waterlogged snags.
            groups = []
            for j in range(9 if self.w == 2 else 13):
                a = j*2.4
                r = u(.13, .34)*self.w
                groups.append((r*cos(a), r*sin(a), u(.19, .42), u(.27, .44), u(.17, .51),
                               a+.54, u(-.08, .12), u(.16, .36)))
            self.snags()
        for x, z, w, d, h, angle, lean, taper in groups:
            self.slab(x, z, w, d, h, angle, lean, taper)
            for _ in range(3 if len(groups) < 6 else 1):
                sign = self.rng.choice((-1, 1))
                dx = w*sign*u(.73, .97)
                dz = d*u(-.73, .91)
                self.slab(x+dx*cos(angle)-dz*sin(angle), z+dx*sin(angle)+dz*cos(angle),
                          w*u(.33, .51), d*u(.41, .86), h*u(.37, .72), angle+u(-.24, .24),
                          lean*.77+sign*w*.29, u(.32, .75))

    def snag(self, foot, end, size, last, n=6):
        """Bark follows each segment's grain, even on the horizontal driftwood."""
        tangent = unit(end-foot)
        a = unit(np.cross(tangent, [.314, .14, .94]))
        b = np.cross(a, tangent)
        jitter = self.u(0, tau)
        contour = [a*cos(j*tau/n+jitter)+b*sin(j*tau/n+jitter) for j in range(n)]
        rings = []
        for t in (0, .81, 1):
            centre = foot+t*(end-foot)
            ring = [centre+(size*(1-t)+last*t)*self.u(.8, 1.14)*r
                    + tangent*size*self.u(-.36, .41) for r in contour]
            rings.append(ring)
        self.wood.append((len(self.faces), tangent, a))
        self.shell(rings, 3, tint=self.u(.64, 1.04))

    def snags(self):
        u = self.u
        # The buried stumps vary in age, break height and direction of fall.
        if self.key == 'sunken_copse':
            trunks = [(-.68, -.52, .83), (.15, -.63, 1.49), (.73, .03, 1.21),
                      (-.57, .22, 1.25), (.25, .51, .73)]
        elif self.key == 'driftwood_prison':
            trunks = [(-.39, -.27, 1.27), (.42, -.31, .91)]
        else:
            trunks = []
        for x, z, h in trunks:
            foot = np.array([x, .014, z])
            direction = np.array([u(-.34, .31), 1., u(-.27, .33)])
            for j in range(4):
                t = 1-.17*j
                end = foot+.25*h*direction+[u(-.08, .08), 0, u(-.07, .07)]
                self.snag(foot, end, .116*t, .086*t, 8)
                for k in range(self.rng.choice((1, 2, 3)) if j else 3):
                    a = 2.4*j+u(-.51, .51)+k*2.85
                    root = j == 0
                    start = foot+(end-foot)*u(.31, .98)
                    vector = np.array([cos(a), u(.05, 1.14) if j else -.53, sin(a)])
                    elbow = start+vector*(.41 if root else u(.093, .29))
                    self.snag(start, elbow, .054*t, .029*t)
                    tip = elbow+vector*u(.073, .21)+[u(-.12, .12), u(-.05, .26) if j else 0, u(-.17, .17)]
                    self.snag(elbow, tip, .03*t, .006)
                    if j and self.rng.random() < .78:
                        self.snag(elbow, elbow+[-.16*sin(a), u(.07, .24), .16*cos(a)], .018, .005, 4)
                foot = end
        if self.key in ('driftwood_prison', 'floes_at_anchor'):
            for j in range(3):
                turn = (-.41, .84, .12)[j]
                step = np.array([cos(turn), u(.08, .14), sin(turn)])*self.w*.213
                root = np.array([-.31, .084, u(-.19, .17)])*self.w
                for k in range(3):
                    tip = root+step+[0, u(-.085, .087), u(-.11, .12)]
                    if k == 2:
                        tip[1] = min(tip[1], .23)
                    self.snag(root, tip, .121-.023*k, .096-.023*k, 9)
                    stub = tip+[u(-.23, .19), u(.12, .28), u(-.21, .19)]
                    self.snag(tip, stub, .042, .016)
                    if k == 2:
                        for _ in range(6):
                            splinter = tip+step*u(.06, .27)+[0, u(-.094, .088), u(-.083, .062)]
                            self.snag(tip, splinter, .019, .005, 4)
                    root = tip

    def crystal(self, x, z, width, rise, angle, reach, *, broken=False):
        """Doubly inclined prismatic quartz, with an off-axis termination and dark root."""
        u = self.u
        bias = u(-.22, .28)
        a = np.arange(6)*tau/6+u(0, tau)
        facets = np.stack((np.cos(a), np.sin(a)), axis=1)*np.array([u(.81, 1.14) for _ in a])[:, None]
        tip = np.array([u(-.29, .21), u(-.21, .28)])
        rings = []
        extent = (1, .74) if broken else (1, .064)
        ends = ((0, .84), (.24, 1), (.69, 1.05), (.817, .98), extent)
        for t, r in ends:
            dx, dz = width*(r*facets+tip*(1-r)).T
            tilt = (bias*dx+.15*dz)*t
            dx += reach*t
            y = rise*t + tilt + [u(-.051, .051)*width for _ in a]
            rings.append(np.stack((x+dx*cos(angle)-dz*sin(angle),
                                   y-.026, z+dx*sin(angle)+dz*cos(angle)), axis=1))
        self.shell(rings, 1, tint=u(.79, 1.12), bottom_cap=False)

    def geode(self):
        u = self.u
        key = self.key
        if key == 'geode_cluster':
            # Split host rock facing the camera. The two halves are offset.
            for j in range(8):
                a = j*.53-.25
                h = .94-.53*sin(a)+u(-.18, .18)
                self.slab(-.626*cos(a), -.54*sin(a), .29, .33, h, a, -.23, .36, slot=0)
            centres = [(-.16, -.16, .85, .29), (.25, .34, .56, .14), (-.33, .36, .33, .13)]
        elif key == 'quartz_sanctuary':
            centres = [(-.58, -.63, 1.48, .27), (.55, -.39, 1.72, .41), (.81, .57, .53, .26),
                       (-.81, .53, .72, .24), (-.02, .52, .33, .14)]
        else:
            centres = [(.06, -.21, 1.16, .22), (-.37, .17, .68, .18), (.32, .48, .41, .13)]
        for x, z, h, r in centres:
            azimuth = u(0, tau)
            if key != 'geode_cluster':
                self.fracture(x, z, -.064, r*1.63, r*1.76, h*.42, 0, azimuth, .16, .08)
            self.crystal(x, z, r, h, azimuth, h*.18)
            for i in range(19):
                a = i*2.4+azimuth
                f = (i+1)/19
                length = h*u(.63, 1.05)*(1-.76*f)
                size = r*(1-.69*f)*u(.39, .91)
                step = r*(.92+1.67*f)
                self.crystal(x+step*cos(a), z+step*sin(a), size, length, a,
                             length*(.31+.46*f), broken=self.rng.random() < .18)

    def curtain(self):
        """Deposits coat the limestone face and extend over each lower spill lip."""
        u = self.u
        # The same furrows continue over the apron and up the back wall.
        a = np.linspace(-1, 1, 69)
        x = 1.24*a+.015*np.sin(23*a)
        crest = 1.44-.53*a*a+.15*np.sin(5*a)+.091*np.sin(23*a+.44)
        run = .13*np.sin(4*a)+.047*np.sin(7*a+.7)
        for j in range(7):
            i = 9*j+6
            self.slab(x[i], run[i]-.42, .27, .39, crest[i]*.84, .13, .06, .24, slot=0)
        # Work from the toe, up the terraces and back beneath the host rock.
        rows = [(-.08, .72), (.035, .76), (.16, .71), (.19, .62), (.21, .56), (.34, .55),
                (.37, .49), (.39, .39), (.53, .36), (.61, .32), (.65, .24), (.68, .21),
                (.74, .21), (.89, .16), (.97, .12), (1, -.08), (.93, -.33), (.76, -.48),
                (.59, -.57), (-.04, -.56)]
        first = len(self.points)
        for j, (t, d) in enumerate(rows):
            r = 1-.17*t-.041*t*np.sin(9*a)
            flutes = .076*np.cos(44*a+2*t)+.032*np.sin(74*a+4*t)
            for i, dx in enumerate(x):
                lip = t*crest[i]*(1+.037*np.sin(19*a[i]+t*2))
                self.points.append((r[i]*dx, lip, run[i]+d+flutes[i]+u(-.011, .011)))
                self.slots.append(2)
                self.soft.append((1., u(.92, 1.04)+.35*flutes[i]))
                if j and i:
                    k = len(self.points)-1
                    m = k-len(a)
                    self.faces.extend(((m-1, m, k), (m-1, k, k-1)))
        for i in (0, len(a)-1):
            ids = [first+j*len(a)+i for j in range(len(rows))]
            if i:
                ids.reverse()
            centre = len(self.points)
            self.points.append(np.asarray(self.points)[ids].mean(axis=0))
            self.slots.append(2)
            self.soft.append((1., .88))
            for j in range(len(rows)):
                self.faces.append((centre, ids[j-1], ids[j]))

    def calcite(self):
        """Small cones accrete at the feet of older ribbed stalagmites."""
        u = self.u
        for j, (x, z, h) in enumerate(((-.77, -.44, 1.34), (.02, -.64, 1.69), (.78, -.31, .91),
                                   (-.71, .56, .58), (.04, .31, .89), (.83, .64, .45))):
            self.rock(x, z, -.052, .41, .42, .33, 2)
            for k in range(6):
                a = k*2.4+j
                dx = .29*cos(a) if k else 0
                dz = .29*sin(a) if k else 0
                w = u(.087, .185) if k else .24
                height = h*u(.29, .83) if k else h
                phase = u(0, tau)
                b = np.arange(11)*tau/11+phase
                flutes = .973+.14*np.sin(4*b)+.074*np.sin(2*b+phase)
                rings = []
                for t, r in ((0, 1.81), (.17, 1.26), (.31, 1.08), (.46, .79), (.62, .67),
                            (.77, .68), (.84, .59), (.95, .51), (.98, .36), (1, .19)):
                    radius = w*flutes*(r+.069*sin(t*19+phase))
                    rings.append(np.stack((x+dx+radius*np.cos(b)+.03*sin(5*t+phase),
                                           height*t*(1+.043*np.sin(3*b+phase))-.028,
                                           z+dz+radius*np.sin(b)+.026*sin(8*t+phase)), axis=1))
                self.shell(rings, 2, soft=.92, tint=u(.69, 1.06), bottom_cap=False)


    def compose(self):
        self.apron()
        if self.key == 'flowstone_cataract':
            self.curtain()
        elif self.key == 'dripstone_organ':
            self.calcite()
        elif self.mineral:
            self.geode()
        elif self.key in ('shattered_shelf', 'blue_archipelago'):
            self.shelf()
        else:
            self.glacier()
        # Separate drifts of rock flour, ice fragments and detached tabular slabs.
        limit = 9200 if self.d == 2 else 12300
        for i in range(10*self.w):
            a = i*2.4+self.u(-.21, .21)
            x, z = self.w*.33*cos(a), self.d*.34*sin(a)
            if len(self.faces) > limit-130:
                break
            scale = self.u(.09, .24)
            slot = int(not self.mineral and i%6 != 2)
            self.slab(x, z, scale, scale*self.u(.36, .86), scale*self.u(.72, 1.97),
                      a+.35, .05, .22, slot=slot, chips=True)
            for _ in range(3):
                r = self.u(.031, .109)
                self.chip(x+self.u(-.22, .22), z+self.u(-.22, .22), r, r*.61, r*self.u(.43, 1.24),
                          slot, 5, [(0, .86), (.48, 1), (1, .54)], angle=self.u(0, tau))

    def save(self, path):
        p = np.asarray(self.points)
        for axis, span in ((0, self.w), (2, self.d)):
            p[:, axis] = ((p[:, axis]-p[:, axis].min()) / np.ptp(p[:, axis])-.5)*(span-.01)
        p[:, 1] = (p[:, 1]-p[:, 1].min()) * self.height / np.ptp(p[:, 1]) - .109
        f = np.asarray(self.faces)
        a, b, c = p[f].transpose(1, 0, 2)
        cross = np.cross(b-a, c-a)
        good = np.linalg.norm(cross, axis=1) > 1e-8
        f, cross = f[good], cross[good]
        flat = unit(cross)
        # Keep the split edges of the blue ice, while smoothing tiny flutes in
        # the wet flowstone. Texture chart cuts must not split the lighting.
        axis = np.argmax(abs(flat), axis=1)[:, None]
        side = np.take_along_axis(flat, axis, axis=1) < 0
        group = f + (axis + 3*side)*len(p)
        n = np.zeros((len(p)*6, 3))
        for i in range(3):
            np.add.at(n, group[:, i], cross)
        smooth, shade = np.asarray(self.soft).T
        normals = unit(n)[group]
        rounded = np.zeros_like(p)
        for i in range(3):
            np.add.at(rounded, f[:, i], cross)
        blend = np.clip((smooth[f, None]-.35)*1.41, 0, 1)
        normals = unit((1-blend)*normals+blend*unit(rounded)[f])
        x, y, z = p.T
        tier = np.clip(y/self.height, 0, 1)
        frost = np.sin(12*y+5*x+3*z+.46*np.sin(17*z))*np.cos(8*z+3*y)
        shade *= .51+.49*sky_access(p, f)
        shade *= .86+.17*np.sqrt(tier)+.038*frost
        palette = {
            'blue_crystal_spray': [.58, .91, 1.07],
            'quartz_sanctuary': [.97, .93, 1.],
            'geode_cluster': [.91, .69, 1.],
        }
        tint = np.ones_like(p)
        zone = np.asarray(self.slots)
        exposed = zone == 1
        tint[exposed] *= palette.get(self.key, [1., 1., 1.])
        # Filtered light shifts from deep blue at the embedded foot to milkier
        # whites where air is trapped at the exposed, frost-shattered crest.
        tint[exposed] *= 1-(1-np.sqrt(tier[exposed, None]))*[.37, .14, .035]
        tint = np.minimum(255, 255*shade[:, None]*tint)
        chart = zone[f[:, 0]]
        if not self.mineral:
            threshold = .67+.134*frost[f].mean(axis=1)
            chart[(chart == 1) & (flat[:, 1] > threshold)] = 2
            # A continuous snow crust caps each sloping table, even where
            # the rim's dip crosses the projection or snow slope threshold.
            if self.caps:
                cap = np.isin(np.flatnonzero(good), self.caps)
                chart[cap] = 2
                normals[cap] = unit(rounded)[f[cap, 0], None]
                flat[cap] = [0, 1, 0]
        uv = _charts(1.59*p[f], flat, chart, .09)
        if self.wood:
            offsets, tangents, laterals = zip(*self.wood)
            mask = chart == 3
            # Use coordinates along the trunk for the long axis of the bark.
            index = np.searchsorted(offsets, np.flatnonzero(good)[mask], side='right')-1
            dirs = np.asarray(tangents)[index]
            across = np.asarray(laterals)[index]
            wood = p[f[mask]]
            coords = np.stack(((wood*dirs[:, None]).sum(axis=2),
                               (wood*across[:, None]).sum(axis=2)), axis=2)
            uv[mask] = .75+.224*coords/max(1, abs(coords).max())
        rows = np.concatenate((p[f], tint[f], normals, uv), axis=2).reshape(-1, 11)
        rows, indices = np.unique(rows, axis=0, return_inverse=True)
        maps = ('glacial_quartz' if self.mineral else 'glacial_ice', 'glacial_normal', 'glacial_orm')
        return export(path, rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], maps))


def build(folder, model, pattern, family, grounds, recipe):
    scene = IceField(model.removeprefix('scenery_landmark_'), pattern)
    scene.compose()
    return scene.save(folder/(model+'.glb'))
