"""Glacial blocks, eroded arches and standing stones in blocked-cell units."""
from math import cos, sin, tau, pi

import numpy as np

from habitats import Habitat, unit
from landscape_finish import sky_access
from ridge_landscapes import _charts


# Fitted spans at travel zoom, including the underground skirt. Shared
# albedo variants retain the same shape, projected height and footprint.
HEIGHTS = {
    'arch': 1.905, 'column_ring': 1.413, 'dolmen': 1.498, 'double_arch': 1.922,
    'erratics': .742, 'fault': 1.236, 'fins': 1.496,
    'landmark_bramble_cleft_boulders': 1.983,
    'landmark_burial_gate': 1.897,
    'landmark_cairn_of_the_north': 1.907,
    'landmark_frost_heave': 1.477,
    'landmark_old_council': 2.141,
    'landmark_reed_paired_stones': 1.15,
    'landmark_runestone_twins': 1.873,
    'landmark_smoky_erratic_field': .753,
    'landmark_smoky_paired_stones': .973,
    'landmark_tall_watch': 1.55,
    'landmark_three_sisters': 1.317,
    'landmark_tumbled_henge': .869,
    'landmark_windswept_erratic_field': .737,
    'ledges': 1.382, 'paired_stones': .94, 'pressure_ridge': 1.515, 'tor': 1.432,
}
MODELS = {'scenery_' + k for k in HEIGHTS}


class Megaliths(Habitat):
    def apron(self):
        """A low fractured apron. Keep the centre available for sunken feet."""
        n = 48 if self.d > 1 else 30
        rings = []
        rim = [self.u(.87, 1) for _ in range(n)]
        for r, h in ((1, -.095), (.95, .006), (.81, .046), (.62, .073), (.42, .07), (.18, .056)):
            ring = []
            for j in range(n):
                a = tau*j/n
                q = .488*r*rim[j]/(abs(cos(a))**3 + abs(sin(a))**3)**(1/3)
                ring.append((self.w*q*cos(a), h+self.u(-.014, .014), self.d*q*sin(a)))
            rings.append(ring)
        self.shell(rings, 0, bottom_cap=False)
        self.soil = np.asarray(self.points)[np.asarray(self.faces)].transpose(1, 0, 2)

    def stone(self, x, z, w, d, h, angle=0, lean=(0, 0), *, y=-.034, bevel=.17,
              slope=0, taper=.1, n=20, levels=11):
        """Cut an irregular prism with scoured sides and a slanting broken crown.

        w and d are half extents. A flake scar crosses several courses on one
        side. Dips are in cell units so a broad slab can tip on its bearings.
        """
        u = self.u
        phase = u(0, tau)
        a = phase + np.array([(j+u(-.18, .18))*tau/n for j in range(n)])
        ca, sa = np.cos(a), np.sin(a)
        shape = (abs(ca)**5 + abs(sa)**5)**(-.2)
        shape *= 1 + .076*np.cos(a*3+phase) + .043*np.sin(a*5-phase)
        shape *= [u(.951, 1.046) for _ in a]
        scar = np.maximum(0, np.cos(a-u(0, tau)))**9
        corner = np.maximum(0, np.sin(a+phase))**3
        seam = u(.3, .76)
        lip = min(.15, .12*min(w, d)/h + .043)
        heights = [0, lip] + list(np.linspace(lip+.073, .81, levels-4)) + [.925, 1.]
        rings = []
        for i, t in enumerate(heights):
            chipped = max(0, 1-abs(t-seam)/.26)
            edge = max(0, (t-.76)/.24)
            r = 1 - taper*t - (.105 if i == 0 else 0) - bevel*edge**2
            r -= .235*chipped*scar + .21*edge*corner
            r = shape*r*(1+.035*np.sin(t*12+a*2+phase) + [u(-.035, .035) for _ in a])
            dx, dz = w*ca*r, d*sa*r
            level = t - .104*corner*edge + [u(-.013, .013) for _ in a]
            rings.append(np.stack((x + dx*cos(angle) - dz*sin(angle) + t*lean[0],
                                   y + h*level + slope*ca*r,
                                   z + dx*sin(angle) + dz*cos(angle) + t*lean[1]), axis=1))
        self.shell(rings, 1, tint=u(.88, 1.08), top_cap=False, bottom_cap=False)
        # A fan from an interior point keeps chipped non-convex ends closed.
        first = len(self.points)-n*len(rings)
        for offset, sign, ring in ((first, 1, rings[0]), (first+n*(levels-1), -1, rings[-1])):
            centre = len(self.points)
            self.points.append(ring.mean(axis=0) - [0, sign*.026*h, 0])
            self.slots.append(1)
            self.soft.append(self.soft[-1])
            for j in range(n):
                self.faces.append((centre, offset+j, offset+(j+sign)%n))

    def span(self, x, z, radius, height, thickness, depth, angle):
        """Sweep a single eroded bridge from one splayed abutment to the other."""
        rings = []
        a = np.arange(22)*tau/22
        ca, sa = np.cos(a), np.sin(a)
        profile = (abs(ca)**3 + abs(sa)**3)**(-1/3)
        for t in np.linspace(-1, 1, 41):
            b = t*pi/2
            # Use a sharper bend on the windward shoulder.
            px = radius*(sin(b) + .083*cos(b)**2)
            py = height*(1-abs(t)**2.5)-.036
            dx = radius*pi/2*cos(b)*(1-.166*sin(b))
            dy = -height*2.5*t*abs(t)**.5
            norm = np.hypot(dx, dy)
            scour = .084*np.cos(19*t + sa*2) + .076*np.cos(31*t + ca*4)
            r = profile*(1 + scour + .079*np.sin(a*4+7*t) + [self.u(-.048, .048) for _ in a])
            width = thickness*(.78 + .78*abs(t)**3 + .28*np.cos(t*7-1.6)**2)
            xx = px + width*ca*r*dy/norm
            zz = .092*sin(4*t)+depth*(.84+.5*t*t)*sa*r
            rings.append(np.stack((x + xx*cos(angle) - zz*sin(angle),
                                   py - width*ca*r*dx/norm,
                                   z + xx*sin(angle) + zz*cos(angle)), axis=1))
        self.shell(rings, 1, bottom_cap=False, top_cap=False)

    def arches(self, key):
        if key == 'arch':
            self.span(-.02, -.08, .634, 1.61, .202, .281, -.32)
            self.stone(-.64, .29, .241, .319, 1.25, -.45, (.058, -.12), taper=.41, slope=.11)
            self.stone(.58, -.37, .231, .35, 1.12, .48, (-.08, .04), slope=-.117)
            self.stone(.74, .082, .204, .328, .71, -.22, (-.08, -.21), taper=.42)
            self.stone(-.52, -.29, .38, .32, .48, .54, taper=.23)
        else:
            self.span(-.64, .195, .62, 1.61, .18, .274, -.326)
            self.span(.601, -.123, .601, 1.17, .157, .205, -.218)
            for x, z, h in ((-1.15, .4, 1.06), (-1.11, -.02, .75), (.02, -.27, 1.01),
                            (.14, .21, .53), (1.2, -.031, .65), (1.19, -.38, .45)):
                self.stone(x, z, .226, .334, h, .39, (-.083, -.074), taper=.39, slope=-.097)


    def circle(self, key):
        # Even foundations survive. Missing lintels and displaced, recumbent
        # stones break the regularity of the ring above ground.
        fallen = key == 'tumbled_henge'
        columns = key == 'column_ring'
        if columns:
            heights = [1.01, .71, .35, .59, .87, .43, .73, 1.18, 1.31, .68, 1.05, .72]
        elif fallen:
            heights = [.45, .68, 0, .4, 0, .27, .73, .47, .76, .23, .61]
        else:
            heights = [1.44, .67, 0, .93, 1.74, 1.13, 1.85, 1.45, .84]
        for j, h in enumerate(heights):
            angle = tau*j/len(heights)-.18
            r = self.u(.926, 1.096)
            x, z = r*cos(angle), r*sin(angle)
            if not h:
                continue
            lean = self.u(-.204, .107) if not columns else -.034
            self.stone(x, z, self.u(.179, .244), self.u(.13, .182), h,
                       angle+pi/2+self.u(-.22, .22), (lean*cos(angle), lean*sin(angle)),
                       taper=self.u(-.086, .24), slope=self.u(-.096, .117), n=18)
            if columns and (j >= 6 or j == 0):
                self.stone(.73*x, .73*z, .132, .154, h*self.u(.35, .76), angle,
                           taper=.075, n=12, levels=7)
        if fallen:
            self.stone(-.51, .42, .61, .184, .291, -.72, y=.025, slope=-.072)
            self.stone(.419, .94, .46, .215, .315, .336, y=.034, slope=.066)
            self.stone(.323, -.489, .586, .212, .323, -.876, y=.062, slope=-.087)
            self.stone(-.744, -.28, .435, .181, .28, 1.32, y=.256, slope=-.217)
        elif not columns:
            self.stone(-.14, -.225, .282, .168, 2.013, -.16, (-.095, .064), slope=.181)
            self.stone(.063, .51, .49, .212, .33, .3, y=.031, slope=-.082)
        else:
            self.stone(.15, -.14, .54, .416, .25, -.28, taper=.18, slope=.063)

    def tomb(self, key):
        if key == 'dolmen':
            self.stone(-.588, .203, .236, .512, 1.09, -.38, (.16, -.084), slope=.053)
            self.stone(.556, .355, .263, .468, 1.02, .285, (-.08, -.073), slope=.082)
            self.stone(-.032, -.588, .42, .254, 1.124, -.46, (.11, .13))
            self.stone(-.055, -.038, 1.025, .758, .36, .061, y=.916, slope=-.103, n=32)
            self.stone(.857, -.355, .238, .47, .561, .11, (.166, -.111), slope=-.078)
            self.stone(-.655, .89, .512, .235, .297, -.277, slope=.076)
            self.stone(.236, .751, .416, .217, .14, .112, y=.036, slope=.052)
        else:
            # Splayed gate stones hold up a cracked, uneven lintel.
            self.stone(-.686, .105, .27, .276, 1.61, -.24, (.153, -.067), slope=.055)
            self.stone(.633, -.124, .302, .305, 1.476, -.23, (-.125, .033), slope=-.08)
            self.stone(-.035, -.038, 1.008, .323, .37, -.151, y=1.36, slope=-.096, n=28)
            for s in (-1, 1):
                self.stone(s*1.061, -.275, .235, .211, 1.1-.13*s, -.33*s,
                           (-.113*s, -.051), slope=-.109*s, taper=.31)
                self.stone(s*.541, .514, .237, .322, .46-.13*s, .3*s, taper=.25)
            self.stone(.065, .111, .55, .391, .106, -.2, y=.043)

    def cairn(self):
        # Course widths dwindle beneath the marker. Lay long axes across
        # joints in the preceding layer so the pile is self-supporting.
        self.stone(.023, -.021, .437, .402, .853, .36, taper=.52)
        for i, count in enumerate([7, 6, 5, 4, 4, 3]):
            r = .572-.074*i
            for j in range(count):
                a = tau*j/count+.61*i+self.u(-.114, .114)
                self.fracture(r*cos(a), r*sin(a), .154*i, .263-.011*i,
                              .206-.012*i, self.u(.199, .254), angle=a+pi/2, tilt=self.u(-.038, .038))
        self.stone(.019, -.03, .336, .311, .245, .39, y=.907, slope=.051)
        self.stone(-.031, -.018, .19, .145, .641, -.177, (.068, -.03),
                   y=1.091, taper=.478, slope=.135)

    def uprights(self, key):
        layouts = {
            'three_sisters': [(-.47, -.204, .285, .201, 1.13, -.39, -.091),
                              (.078, .311, .224, .155, .88, .321, .041),
                              (.348, -.351, .222, .25, 1.29, -.17, -.104)],
            'runestone_twins': [(-.405, .093, .284, .213, 1.704, -.272, .09),
                                (.377, -.122, .255, .175, 1.446, .124, -.018)],
            'tall_watch': [(.045, -.119, .342, .241, 1.47, -.3, -.175),
                           (.33, -.293, .143, .161, .529, -.12, -.04),
                           (-.43, .075, .185, .197, .283, .15, .043)],
            'smoky_paired_stones': [(-.288, -.082, .273, .218, .865, -.318, -.131),
                                    (.321, .077, .313, .212, .706, -.58, -.147)],
            'reed_paired_stones': [(-.384, .067, .224, .146, .836, -.38, .11),
                                   (.275, -.038, .263, .196, 1.047, -.209, .147)],
            'paired_stones': [(-.413, -.062, .312, .27, .824, .386, .084),
                              (.374, .041, .254, .197, .724, -.082, -.103)],
        }
        for i, (x, z, w, d, h, a, lean) in enumerate(layouts[key]):
            self.stone(x, z, w, d, h, a, (lean, -.023), taper=.247 if i else .097,
                       slope=h*(.12 if i else -.135), n=22, levels=14)
            self.stone(x-.72*w, z+.32*d, .41*w, .86*d, .39*h, a, (.35*lean, -.071),
                       taper=.31, slope=.066, n=14, levels=7)
        if key == 'runestone_twins':
            self.stone(.095, .465, .482, .291, .193, -.217, y=.031, slope=.045)
        elif key == 'tall_watch':
            self.stone(.241, .332, .526, .265, .253, -.3, slope=.079)


    def escarpment(self, key):
        if key == 'tor':
            self.stone(-.21, -.14, .482, .473, .864, .312, taper=.182)
            self.stone(-.35, -.229, .469, .39, .382, .21, y=.702, slope=-.113)
            self.stone(-.191, -.167, .598, .381, .305, .412, y=1.002, slope=-.087)
            self.stone(.281, .255, .328, .419, .767, -.242, (.101, -.071), slope=-.066)
            self.stone(.482, -.24, .26, .376, .963, -.119, (.046, -.083), slope=-.142)
            self.stone(-.31, .346, .356, .316, .427, .121, slope=.08)
        elif key == 'ledges':
            for x, z, h, w, a in [(-.185, -.409, 1.18, .535, -.245),
                                  (.124, -.036, .827, .691, -.16),
                                  (-.188, .393, .416, .504, .112)]:
                self.stone(x, z, w, .344, h, a, (.083, -.069), slope=-.098)
                self.stone(x-.028, z+.01, w+.05, .363, .187, a, y=h-.121, slope=-.094)
            self.stone(.497, .38, .242, .31, .579, -.268, slope=-.066)
        elif key in ('fault', 'bramble_cleft_boulders'):
            split = key == 'bramble_cleft_boulders'
            # The broken pair share a sloping grain. Separate the cleaved
            # faces toward the top, sinking one side of the fault.
            for s in (-1, 1):
                h = (1.64-.24*s) if split else (.842-.29*s)
                self.stone(.39*s, -.14*s, .327, .508, h, -.361,
                           (s*.112, -.047), taper=.056, slope=-.115, n=28, levels=16)
                self.stone(.49*s, .341-.13*s, .204, .261, h*.61, -.36,
                           (s*.126, -.123), taper=.25, slope=-.129)
                self.stone(.48*s, -.432-.089*s, .218, .237, h*.76, -.4,
                           (s*.072, .048), taper=.28, slope=.078)
        else:
            if key == 'pressure_ridge':
                blades = [(-1.11, .143, .488), (-.81, .072, .795), (-.485, -.012, 1.125),
                          (-.137, -.155, .937), (.246, -.229, 1.38), (.643, -.284, 1.015),
                          (.976, -.265, .689)]
            elif key == 'frost_heave':
                blades = [(-.59, -.081, .79), (-.323, .192, 1.34), (.058, -.21, 1.18),
                          (.484, -.218, .889), (.248, .29, .536)]
            else:
                blades = [(-.56, .084, 1.374), (-.152, -.104, 1.201),
                          (.234, .096, .864), (.614, -.064, .431)]
            for x, z, h in blades:
                lean = x*.553 if key == 'frost_heave' else .31*h
                self.stone(x, z, .156, self.u(.357, .486), h, .316, (lean, -.042),
                           slope=.091, taper=.32, n=18)
                self.stone(x-.139, z+.186, .096, .274, h*.54, .281, (lean*.46, -.069),
                           slope=.063, taper=.263, n=14, levels=8)

    def erratics(self, key):
        layouts = {
            'erratics': [(-.218, -.198, .531, .406, .692), (.467, -.163, .29, .34, .43),
                         (-.39, .41, .331, .237, .306), (.284, .429, .245, .281, .253)],
            'smoky_erratic_field': [(-.563, .141, .288, .287, .451), (.08, -.061, .331, .442, .695),
                                    (.548, -.419, .216, .224, .461), (.45, .406, .337, .226, .373),
                                    (-.417, -.447, .24, .244, .304)],
            'windswept_erratic_field': [(.231, -.273, .416, .387, .673), (-.437, -.218, .335, .299, .529),
                                        (-.131, .312, .342, .254, .364), (.526, .39, .212, .195, .246)],
        }
        for x, z, w, d, h in layouts[key]:
            lean = -.255*h if key == 'windswept_erratic_field' else .137*h
            a = self.u(-.696, .364)
            self.stone(x, z, w, d, h, a, (lean, -.035), slope=lean*.6, taper=.119, bevel=.331)
            self.fracture(x-.67*w, z+.465*d, -.014, .68*w, .573*d, .59*h, angle=a, lean=lean*.5)

    def compose(self, key):
        self.apron()
        if key in ('arch', 'double_arch'):
            self.arches(key)
        elif key in ('column_ring', 'old_council', 'tumbled_henge'):
            self.circle(key)
        elif key in ('dolmen', 'burial_gate'):
            self.tomb(key)
        elif key == 'cairn_of_the_north':
            self.cairn()
        elif key in ('three_sisters', 'tall_watch', 'runestone_twins') or key.endswith('paired_stones'):
            self.uprights(key)
        elif key.startswith('erratic') or key.endswith('erratic_field'):
            self.erratics(key)
        else:
            self.escarpment(key)
        # Cluster naturally split fragments beside the larger stones, with
        # empty patches between them. Limit density on a narrow footprint.
        budget = 3200 if self.d == 1 else (10000 if self.d == 3 or key == 'double_arch' else 6400)
        for i in range(7*self.d):
            a = i*2.399 + self.u(-.245, .245)
            x, z = .344*self.w*cos(a), .322*self.d*sin(a)
            scale = self.u(.086, .236) * min(1, self.d*.68)
            if len(self.faces) > budget-230:
                break
            self.fracture(x, z, .002, scale, scale*self.u(.52, .9), scale*self.u(.64, 1.39),
                          angle=a+.413, lean=.24*scale, tilt=.14*scale)
            for _ in range(5):
                if len(self.faces) > budget-30:
                    break
                r = self.u(.025, .48*scale)
                self.chip(x+self.u(-.24, .24), z+self.u(-.22, .22), r, r*.66, r*.935,
                          1, 5, [(0, .83), (.53, 1), (1, .41)], angle=self.u(0, tau))

    def save(self, path, biome, export):
        p = np.asarray(self.points)
        p[:, 0] *= min(1, (.5*self.w-.005)/abs(p[:, 0]).max())
        p[:, 2] *= min(1, (.5*self.d-.005)/abs(p[:, 2]).max())
        height = HEIGHTS[path.stem.removeprefix('scenery_')]
        p[:, 1] = (p[:, 1]-p[:, 1].min()) * height / np.ptp(p[:, 1]) - .109
        f = np.asarray(self.faces)
        a, b, c = p[f].transpose(1, 0, 2)
        cross = np.cross(b-a, c-a)
        # Near-coincident planes can leave a sliver on a convex rubble hull.
        keep = np.linalg.norm(cross, axis=1) > 1e-8
        f, cross = f[keep], cross[keep]
        flat = unit(cross)
        # Split normals along cleaved edges, preserving broad weathered faces.
        axis = np.argmax(abs(flat), axis=1)[:, None]
        side = np.take_along_axis(flat, axis, axis=1) < 0
        group = f + (axis + 3*side)*len(p)
        normals = np.zeros((len(p)*6, 3))
        for i in range(3):
            np.add.at(normals, group[:, i], cross)
        n = unit(normals)[group]
        x, y, z = p.T
        seam = np.sin(15*y + 3*x - 4*z + .62*np.sin(9*z))
        wet = np.sin(17*x + 13*z + .31*np.sin(7*y))
        tone = (.86 + .15*np.clip(3*y, 0, 1) + .061*seam + .073*wet)
        tone *= (.44 + .56*sky_access(p, f)) * np.asarray(self.soft)[:, 1]
        tint = np.minimum(255, tone[:, None]*[255, 253, 248])
        zone = np.asarray(self.slots)[f[:, 0]]
        slope = .779+.159*seam[f].mean(axis=1)+.114*wet[f].mean(axis=1)
        zone[(zone == 1) & (flat[:, 1] > slope)] = 2
        uv = _charts(1.65*p[f], flat, zone, .112)
        rows = np.concatenate((p[f], tint[f], n, uv), axis=2).reshape(-1, 11)
        rows, indices = np.unique(rows, axis=0, return_inverse=True)
        maps = ('crag_'+biome, 'crag_normal', 'crag_orm')
        return export(path, rows[:, :6], {'stone': indices.reshape(-1, 3)},
                      detail=(rows[:, 6:9], rows[:, 9:], maps))


def build(path, pattern, biome, export):
    scene = Megaliths(path.stem, pattern)
    scene.compose(path.stem.removeprefix('scenery_').removeprefix('landmark_'))
    return scene.save(path, biome, export)
