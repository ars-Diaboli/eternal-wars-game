"""Abandoned coal workings in blocked-cell units. All machinery is stationary."""
from math import cos, sin, tau

import numpy as np

from habitats import Habitat, unit
from landscape_finish import sky_access
from landscapes import export
from ridge_landscapes import _charts
from rural_vehicles import beam, forward, side, strip, turned
from scenery_parts import Part, up
from workings_materials import COAL, IRON, MAPS, OAK, SPOIL, textures


HEIGHTS = {
    'blackstone_span': 1.908, 'broken_incline': 1.393, 'broken_winch': 2.538,
    'derelict_trestle': 1.391, 'lost_ore_tram': 1.538, 'pit_props_stockpile': 1.443,
    'pithead_gallows': 2.538, 'ruined_hoist': 1.718, 'twin_wagons': 1.067,
}
MODELS = {'scenery_landmark_'+key for key in HEIGHTS}
WHITE = np.ones(3)


class Workings(Habitat):
    def __init__(self, key, pattern):
        super().__init__(key, pattern)
        assert pattern == 'BBB/BBB'
        self.kit = Part()
        self.key = key
        self.apron()

    def apron(self):
        # A scalloped gangue fan. Leave the rim below grade, hide the toe
        # under small heaps where broken members run down to the ground.
        n = 49
        edge = [self.u(.843, 1) for _ in range(n)]
        rings = []
        for r, h in ((1, -.091), (.95, .002), (.83, .031), (.67, .053), (.4, .061), (.13, .06)):
            ring = []
            for i in range(n):
                a = tau*i/n
                k = r*edge[i]/(abs(cos(a))**4+abs(sin(a))**4)**.25
                ring.append((1.496*k*cos(a), h+self.u(-.017, .017), .994*k*sin(a)))
            rings.append(ring)
        self.shell(rings, SPOIL, .65, .71, bottom_cap=False)
        self.soil = np.asarray(self.points)[np.asarray(self.faces)].transpose(1, 0, 2)
        for i in range(10):
            a = i*2.39
            x, z = 1.17*cos(a), .74*sin(a)
            for _ in range(self.rng.randint(3, 7)):
                w = self.u(.038, .151)
                self.chip(x+self.u(-.21, .21), z+self.u(-.12, .12),
                          w, w*self.u(.52, 1), w*self.u(.56, 1.14),
                          COAL if i % 3 == 0 else SPOIL, 5, [(0, .8), (.43, 1), (1, .49)], a)

    def pile(self, x, z, w, d, h, count, y=.025):
        """Half-buried heart, exposed seams, then individual blocks of spilt coal."""
        self.rock(x, z, y, w*.84, d*.82, h*.89, COAL, profile=[(0, 1), (.6, .7), (1, .35)])
        for i in range(count):
            a = i*2.4
            r = (i/count)**.68
            t = self.u(.14, .33)*(1-.42*r)
            self.rock(x+r*w*cos(a), z+r*d*sin(a), y+h*max(0, .75-.85*r*r),
                      w*t, d*t, h*t*1.52, COAL, 5, [(0, .8), (.47, 1), (1, .51)], angle=a)

    def append(self, part, slot, length, width, tint):
        """Vehicle strips have their long edge along V. Rotate to follow the oak grain."""
        pts, nn, uv, color = map(np.array, zip(*part.vertices))
        uv = uv[:, ::-1]
        span = np.clip(np.array([length, width])*1.44, .07, 1)
        uv = .25+(uv-.25)*span + (1-span)*[self.u(-.21, .21), self.u(-.21, .21)]
        uv += [.5*(slot % 2), .5*(slot // 2)]
        self.kit.faces.extend(np.array(part.faces)+len(self.kit.vertices))
        self.kit.vertices.extend(zip(pts, nn, uv, color*tint))

    def bar(self, a, b, w, h=None, slot=OAK, tone=1., split=False):
        a, b = np.array(a), np.array(b)
        part = Part()
        h = h or w
        if slot != OAK or (max(w, h) < .097 and not split):
            beam(part, a, b, w, h, WHITE)
        else:
            # Clip the arrises and tear out fibres at the broken end of a sill.
            axis = unit(b-a)
            x = unit(np.cross(axis, up if abs(axis[1]) < .99 else forward))
            y = np.cross(x, axis)
            corners = [(-.72, -1), (.83, -1), (1, -.72), (1, .8),
                       (.66, 1), (-.8, 1), (-1, .63), (-1, -.77)]
            vs = [x*(i*w/2)+y*(j*h/2) for i, j in corners]
            lo = [a+v+axis*w*self.u(-.054, .054) for v in vs]
            hi = [b+v*self.u(.93, 1.04)+axis*w*self.u(-.44 if split else -.08, .74 if split else .08)
                  for v in vs]
            for i, v in enumerate(vs):
                normal = unit(np.cross(axis, v-vs[i-1]))
                strip(part, [lo[i-1], lo[i]], [hi[i-1], hi[i]], [normal]*2, WHITE)
            for ring, sign in ((lo, -1), (hi, 1)):
                start = len(part.vertices)
                for i, v in enumerate(ring):
                    u, t = corners[i]
                    part.vertices.append((v, axis*sign, (.25+u*.19, .25+t*.19), WHITE*1.17))
                    if i >= 2:
                        ia, ib = start+i-1, start+i
                        part.faces.append((start, ib, ia) if sign > 0 else (start, ia, ib))
        value = self.u(.69, 1.09)
        # Older exposed timbers grey with weather, sheltered posts retain a
        # warmer heartwood colour. Keep a distinct value on each whole piece.
        if slot == OAK and value > .951:
            value *= np.array([.88, .99, 1.11])
        self.append(part, slot, np.linalg.norm(b-a), max(w, h), tone*value)

    def lathe(self, centre, axis, profile, slot=IRON, tone=1., n=12, caps=True):
        part = Part()
        turned(part, np.array(centre), axis, profile, WHITE, n, caps)
        t, r = np.array(profile).T
        self.append(part, slot, np.ptp(t), tau*r.max(), tone)

    def rod(self, a, b, r, slot=IRON, tone=.85, n=7):
        delta = np.subtract(b, a)
        self.lathe(a, unit(delta), [(0, r), (np.linalg.norm(delta), r)], slot, tone, n)

    def cable(self, a, b, slack=.075, radius=.016):
        pt = a
        for t in np.linspace(.125, 1, 8):
            end = a+np.subtract(b, a)*t-4*slack*t*(1-t)*up
            self.bar(pt, end, radius*2, slot=OAK, tone=.78)
            pt = end

    def rails(self, start, end, z=.26, gauge=.51, wreck=False):
        # Each pair of shoes sits on a sleeper. Run the exposed rail heads
        # through the missing seats and pull the outer rail sideways.
        x0, y0 = start
        x1, y1 = end
        count = round((x1-x0)*5.5)
        for j in range(count):
            t = (j+.5)/count
            x, y = x0+t*(x1-x0), y0+t*(y1-y0)
            if wreck and j == count-2:
                continue
            shift = self.u(-.062, .069) if wreck else self.u(-.022, .022)
            d = gauge*.5+.177+self.u(-.045, .031)
            self.bar((x-shift, y, z-d), (x+shift, y, z+d), .116, .079, tone=.86, split=wreck)
            for sign in (-1, 1):
                at = np.array([x+sign*shift*.62, y+.044, z+sign*gauge*.5])
                self.bar(at-side*.067, at+side*.067, .092, .02, IRON, .63)
        for sign in (-1, 1):
            a = np.array([x0, y0+.082, z+sign*gauge*.5])
            b = np.array([x1, y1+.082, z+sign*gauge*.5])
            points = [a, b]
            if wreck and sign > 0:
                points = [a, .29*a+.71*b, b+[0, .08, .20]]
            for lo, hi in zip(points, points[1:]):
                self.bar(lo, hi, .036, .064, IRON, .71)
                self.bar(lo+up*.028, hi+up*.028, .064, .027, IRON, 1.11)

    def wagon(self, x, z, y, loaded, yaw, broken=False):
        """Riveted, flared coal tub. The bogie and exposed flanges fit the tram gauge."""
        dx = cos(yaw)*forward+sin(yaw)*side
        dz = cos(yaw)*side-sin(yaw)*forward
        def at(a, b, c):
            return np.array([x, y, z])+dx*a+dz*c+up*(b-(.16*c+.051*a if broken else 0))
        for sign in (-1, 1):
            self.rod(at(.293*sign, .136, -.326), at(.293*sign, .136, .326), .035)
            for hand in (-1, 1):
                hub = at(sign*.293, .136, .257*hand)
                self.lathe(hub, dz*hand, [(-.053, .151), (-.033, .151), (-.025, .134),
                                          (.036, .134), (.037, .103), (.025, .102),
                                          (.025, .056), (.063, .056)], n=13)
            for row in range(3):
                t = row/2
                h = .32+t*.239
                inset = sign*(.229+t*.079)
                self.bar(at(-.391-t*.068, h, inset), at(.391+t*.068, h, inset), .047, .118)
                self.bar(at(sign*(.38+.068*t), h, -.215-.072*t),
                         at(sign*(.38+.068*t), h, .215+.072*t), .047, .118, tone=.86)
            for a in (-.43, -.253, .233, .43):
                self.bar(at(a*.8, .257, sign*.231), at(a, .619, sign*.351), .05, .028, IRON)
                for t in (0, 1):
                    head = at(a*(.83+t*.14), .31+t*.26, sign*(.248+t*.109))
                    self.rod(head-dz*sign*.016, head+dz*sign*.016, .014, n=5)
            self.bar(at(-.487, .251, .195*sign), at(.487, .251, .195*sign), .089, .071, tone=.6)
            self.bar(at(-.491, .629, .317*sign), at(.491, .629, .317*sign), .08, .048, IRON)
            self.bar(at(.457*sign, .629, -.303), at(.457*sign, .629, .303), .071, .05, IRON)
        for j in range(-2, 3):
            self.bar(at(-.393, .279, j*.086), at(.393, .279, j*.086), .086, .039)
        if loaded:
            self.pile(x, z, .405, .264, .33, 24, y+.447)


    def rolling_stock(self):
        if self.key == 'twin_wagons':
            self.rails((-1.43, .122), (1.43, .122), .036)
            self.wagon(-.642, .036, .239, True, 0)
            self.wagon(.552, .164, .212, False, -.148, True)
            self.pile(.872, -.508, .456, .297, .364, 21)
            for i in range(13):
                x, z = self.u(.193, 1.133), self.u(.561, .749)
                self.rock(x, z, .022, .088, .067, self.u(.061, .138), COAL, 5,
                          [(0, .81), (.65, 1), (1, .61)], angle=i)
            for i in range(4):
                z = -.514-.082*i
                self.bar((-1.25, .08, z), (-.078, .074, z+.03), .075, split=True)
            self.rod((-.227, .43, .061), (.136, .376, .045), .029)
        else:
            self.rails((-1.411, .12), (1.35, .117), .232, wreck=True)
            self.wagon(-.347, .308, .21, True, .213, True)
            self.pile(.907, -.363, .488, .436, .67, 25)
            # A half-collapsed run of pit props emerges behind the tram.
            for j in range(2):
                z = -.788+.337*j
                for sign in (-1, 1):
                    x = -.51+sign*.655
                    self.bar((x, .013, z), (x+.207-sign*.092, 1.18-.207*j-.136*sign, z), .13)
                    self.bar((x+.093, .574, z), (x+.163-.304*sign, 1.122-.207*j-.085*sign, z),
                             .096, split=True)
                self.bar((-1.183, 1.344-.268*j, z), (.415, 1.024-.164*j, z), .157)
            for i in range(7):
                x = -.975+i*.138
                if i == 2:
                    continue
                self.bar((x, 1.44-.19*(x+1), -.893),
                         (x+.047, 1.108-.14*(x+1), -.304+self.u(-.048, .152)), .131, .053, split=True)
            for x in (-1.11, -.96, .176):
                self.fracture(x, -.546, -.031, .255, .237, self.u(.341, .703), SPOIL)

    def bent(self, x, height, z, width=.385):
        for sign in (-1, 1):
            self.bar((x, -.014, z+sign*(width+.136)), (x, height, z+sign*width), .124)
            self.bar((x+sign*.082, .129, z+sign*(width+.111)),
                     (x+sign*.082, height-.037, z-sign*width), .073)
            for y in (.158, height-.1):
                at = z+sign*(width+.121*(1-y/height))
                self.rod((x-.104, y, at), (x+.104, y, at), .034)
        self.bar((x, height, z-width-.12), (x, height, z+width+.12), .143, .114)

    def viaduct(self):
        # The incline pitches towards its broken nose. On the trestle a whole
        # bay has dropped through, taking the eastern span down into the wash.
        slope = self.key == 'broken_incline'
        z = -.099
        if slope:
            spans = [(-1.428, 1.11, .259, .622), (.393, .207, 1.362, .118)]
        else:
            spans = [(-1.429, .924, -.213, .924), (.174, .267, 1.36, .975)]
        for x0, y0, x1, y1 in spans:
            def at(t, dy=0, dz=0):
                return np.array([x0+t*(x1-x0), y0+t*(y1-y0)+dy, z+dz])
            for t in (.152, .825):
                p = at(t, -.19)
                if p[1] > .216:
                    self.bent(p[0], p[1], z)
            for sign in (-1, 1):
                edge = sign*.352
                self.bar(at(0, -.107, edge), at(1, -.107, edge), .118, .135, split=True)
                if min(y0, y1) > .42:
                    self.bar(at(.149, -.246, edge), at(.812, .143-y1, edge*1.41), .076)
                    self.bar(at(.149, .148-y0, edge*1.39), at(.825, -.178, edge*1.1), .078)
                if not slope and x0 < 0:
                    for t in (.04, .57, .901):
                        self.bar(at(t, -.136, edge*1.3), at(t, .317, edge*1.4), .074, split=True)
                    self.bar(at(.043, .292, edge*1.4), at(.925, .254, edge*1.4), .065)
            self.rails((x0, y0), (x1, y1), z, wreck=True)
        for i in range(7):
            x = self.u(-.538, .247)
            self.bar((x-.722, .048, .563+self.u(-.13, .15)),
                     (x+.63, .122+i*.029, .812+self.u(-.16, .08)), .092, .083, split=True)
        self.pile(.693, .518, .47, .28, .327, 17)
        if slope:
            self.bar((-.249, .771, -.441), (1.352, .037, -.668), .083, .136, split=True)
            self.cable((-1.322, 1.189, -.486), (1.218, .171, -.392), .231)
            for i in range(3):
                self.fracture(-1.19+i*.164, .358, -.021, .207, .218, .457-.11*i, SPOIL)
        else:
            self.bar((-.235, .929, -.376), (.192, .173, -.317), .126, split=True)
            self.bar((1.17, .714, .226), (.913, .073, .546), .128, split=True)
            for i in range(4):
                self.fracture(1.195, -.574, -.041+.146*i, .224, .269, .218, SPOIL)

    def bridge(self):
        for sign in (-1, 1):
            for j in range(5):
                for i in (-1, 1):
                    self.fracture(sign*1.013, -.066+i*.242, .153*j-.034,
                                  .323, .292, .205, SPOIL, wear=.078)
            self.bent(sign*1.128, 1.114, .522, .228)
            self.bar((sign*1.128, 1.093, .729), (sign*1.128, 1.579, .409), .116)
            self.bar((sign*.844, .664, -.423), (sign*1.228, 1.569, -.423), .121)
        # Separate voussoirs follow the radial bed joints. A dark inner arch
        # in a second course is visible from below the jagged edge of the deck.
        for j in range(15):
            angle = (j+.5)*tau/30
            for z in (-.299, .142):
                hub = np.array([0, .666, z])
                radial = cos(angle)*forward+sin(angle)*up
                across = -sin(angle)*forward+cos(angle)*up
                rings = []
                for dz, fit in ((-.225, .88), (-.198, 1), (.194, 1), (.222, .88)):
                    ring = []
                    for r, sign in ((.697, -1), (.697, 1), (.986, 1), (.986, -1)):
                        ring.append(hub+radial*(.841+(r-.841)*fit+self.u(-.016, .016))+
                                    sign*across*r*.102*fit+dz*side)
                    rings.append(ring)
                self.shell(rings, SPOIL, .17, self.u(.73, 1.126))
        for z in (-.444, .408):
            self.bar((-1.407, 1.62, z), (1.4, 1.604, z), .117, .118, tone=.76)
            for x in (-1.171, -.842, .917, 1.27):
                self.bar((x, .648, z), (x+.056, 1.578, z), .116)
        self.rails((-1.416, 1.719), (1.412, 1.708), -.012, wreck=True)
        self.pile(-.487, .571, .408, .31, .284, 16)

    def drum(self, hub, axis, radius=.206):
        # Paired retaining flanges, weathered battens and coils around the spindle.
        self.lathe(hub, axis, [(-.46, .064), (.46, .064)], tone=.76)
        self.lathe(hub, axis, [(-.312, radius), (.312, radius)], OAK, .76)
        for sign in (-1, 1):
            self.lathe(hub, axis*sign, [(.283, radius*1.32), (.321, radius*1.34),
                                        (.328, radius*1.16), (.322, .094)], n=16, caps=False)
        coils = []
        for i in range(8):
            x = -.261+i*.063
            coils.extend(((x, radius+.036), (x+.045, radius+.04), (x+.055, radius+.008)))
        self.lathe(hub, axis, coils, OAK, 1.08, 14, False)

    def sheave(self, hub, radius, depth=.065):
        r, d = radius, depth
        self.lathe(hub, side, [(-d, r*.815), (-d, r), (-d*.6, r), (-d*.51, r*.918),
                               (d*.51, r*.918), (d*.6, r), (d, r), (d, r*.815),
                               (-d, r*.815)], n=22, caps=False)
        self.lathe(hub, side, [(-d*1.52, r*.208), (d*1.52, r*.208)])
        for i in range(8):
            a = tau*i/8+.15
            self.bar(hub, hub+(cos(a)*forward+sin(a)*up)*(r*.899), d*.78, d*.72, OAK)

    def derrick(self):
        # Cross-braced sills support the ladder and the sheave platform.
        for sign in (-1, 1):
            z = sign*.412-.118
            for hand in (-1, 1):
                self.bar((-.188+hand*.651, -.046, z), (-.188+hand*.21, 1.817, z), .153)
                self.bar((-.188+hand*.537, .256, z+.087),
                         (-.188-hand*.356, 1.403, z+.087), .069)
                self.rod((-.188+hand*.359, 1.236, z-.119),
                         (-.188+hand*.359, 1.236, z+.119), .035)
            self.bar((-.66, 1.798, z), (.295, 1.798, z), .156)
            self.bar((-.941, .151, z), (.61, .151, z), .172)
            self.bar((-.412, 1.725, z), (-1.337, -.025, z), .115)
            self.bar((-.188+sign*.331, 1.946, -.727), (-.188+sign*.331, 1.946, .485), .137)
        for i in range(7):
            self.bar((-.625+i*.134, 1.886, -.764), (-.625+i*.134, 1.887, -.007), .124, .044)
            self.bar((-.625+i*.134, 1.886, .287), (-.625+i*.134, 1.887, .59), .124, .044)
        for z in (-.032, .311):
            self.bar((-.516, 1.904, z), (-.112, 2.088, z), .096)
            self.bar((.166, 1.904, z), (-.112, 2.088, z), .096)
        for x in (-.43, -.15):
            self.bar((x, .053, .675), (x, 2.094, .536), .047)
        for i in range(11):
            self.bar((-.451, .139+i*.169, .704-i*.012), (-.122, .139+i*.169, .704-i*.012), .043)
        self.sheave(np.array([-.112, 2.061, .147]), .398)
        self.rod((-.112, 2.061, -.699), (-.112, 2.061, .401), .061)
        hub = np.array([1.028, .396, .147])
        self.drum(hub, side)
        for z in (.52, -.224):
            self.bar((.754, -.013, z), (1.023, .468, z), .102)
            self.bar((1.296, -.013, z), (1.023, .468, z), .094)
        self.cable((.189, 2.31, .147), (1.206, .501, .147), .065)
        self.cable((-.47, 2.13, .147), (-.596, .132, .147), .069)
        self.pile(-1.129, .495, .275, .293, .381, 15)

    def crane(self):
        tall = self.key == 'broken_winch'
        x = -.557 if tall else -.804
        h = 2.337 if tall else 1.343
        for sign in (-1, 1):
            z = -.153+sign*.369
            self.bar((x-.51, -.045, z), (x+.164, h, z), .145, split=True)
            self.bar((x+.716, -.019, z), (x+.132, h*.854, z), .139)
            self.bar((x-.52, .083, z), (x+.841, .083, z), .142)
            self.bar((x-.449, .411, z), (x+.695, .411, z), .124)
            self.bar((x-.25, h*.51, z), (x+.44, h*.51, z), .091)
            self.bar((x+.237, .067, z), (x+.252, .712, z), .126)
            for y in (.402, .585):
                self.rod((x+.244, y, z-.094), (x+.244, y, z+.097), .035)
        self.bar((x+.151, h-.084, -.742), (x+.151, h-.084, .449), .149, split=True)
        self.drum(np.array([x+.243, .594, -.153]), side, .241)
        # The heavy winch has shed its boom. Its broken tip lies by the
        # spilled bucket, still tethered to the elevated head pulley.
        tip = np.array([.816, .322 if tall else 1.339, -.153])
        for sign in (-1, 1):
            delta = side*sign*.152
            self.bar((x+.093, .866, -.153+.152*sign), tip+delta, .086, .124, split=tall)
            self.bar((x+.534, .076, -.153+.265*sign), tip+delta-forward*.209+up*(.093 if tall else 0), .083)
        self.sheave(tip, .21)
        self.rod(tip-side*.249, tip+side*.249, .042)
        if tall:
            crown = np.array([x+.175, h-.084, -.153])
            self.sheave(crown, .248)
            self.rod(crown-side*.427, crown+side*.427, .044)
            self.cable(crown+.22*forward+.076*up, tip+up*.189, .164)
            self.cable(crown-.231*forward, (x-.026, .661, -.153), .037)
        else:
            self.cable((x+.212, h-.093, -.152), tip+up*.189, .047)
            self.cable(tip+forward*.193, (1.055, .524, -.153), .053)
        self.lathe((1.055, .178, -.153), up, [(0, .144), (.312, .208)], OAK, .761)
        for t in (0, .283):
            r = .152+.22*t
            self.lathe((1.055, .178, -.153), up, [(t, r), (t+.042, r+.004)], caps=False)
        self.pile(1.055, -.153, .178, .18, .161, 11, .428)
        if tall:
            self.sheave(np.array([-.257, .457, .51]), .414)
            self.rod((-.257, .457, .214), (-.257, .457, .63), .051)
            self.bar((-.62, .238, .658), (.326, .107, .58), .102, split=True)
        else:
            for i in range(6):
                z = .392+(i%3)*.131
                self.rod((-.581, .123+i//3*.13, z), (.604+self.u(-.18, .16), .093+i//3*.135, z+.034),
                         .076, OAK, self.u(.69, 1), 9)

    def stockpile(self):
        # Cribbed timber, fastened with iron dogs. The cut ends face the camera.
        for sign in (-1, 1):
            z = sign*.535
            for x in (-1.133, -.006):
                self.bar((x, -.043, z), (x+.061, 1.238, z+.054), .125, split=True)
                self.bar((x, .148, z), (x+.016, .476, z*.15), .094)
                self.rod((x+.062, 1.089, z) - .08*side, (x+.062, 1.089, z)+.14*side, .033)
            self.bar((-1.304, .11, z), (.224, .11, z), .148)
            self.bar((-1.207, 1.102, z+.151), (.183, 1.137, z+.151), .125)
        for i in range(5):
            for j in range(5-int(i%2)):
                x, y = -.941+j*.199+i%2*.094, .254+i*.172
                length = self.u(1.292, 1.596)
                start = np.array([x, y, -.785])
                r = self.u(.086, .104)
                self.lathe(start, side, [(0, .81*r), (.025, r), (length-.027, r), (length, .85*r)],
                           OAK, self.u(.59, .93), 9)
                self.lathe(start+length*side, side, [(-.002, .771*r), (.004, .744*r)], OAK, 1., 8)
        for i in range(5):
            x = -1.004+i*.259
            self.bar((x, 1.193, -.722), (x+.063, 1.273, .767+self.u(-.192, .077)), .215, .088, split=True)
        for i in range(8):
            x = .253+i*.121
            self.bar((x, .149, -.725), (x+.041, .121, .736), .122, .16, tone=.79)
        for i in range(4):
            self.bar((.143, .326+i*.15, -.681), (1.29, .317+i*.15, -.451), .131, split=True)
        for i in range(4):
            self.bar((.287+i*.191, .767+i*.054, -.555),
                     (.547+i*.238, .227, .539+self.u(-.176, .156)), .139, .094, split=True)

    def save(self, path):
        # Cleaved spoil uses dominant-plane UVs. Keep the hardware's grain
        # projections and lathe normals intact when joining the two meshes.
        p, f = np.array(self.points), np.array(self.faces)
        a, b, c = p[f].transpose(1, 0, 2)
        raw = np.cross(b-a, c-a)
        keep = np.linalg.norm(raw, axis=1) > 1e-8
        f, normals = f[keep], unit(raw[keep])
        zone = np.asarray(self.slots)[f[:, 0]]
        uv = _charts(2.6*p[f], normals, zone, .13)
        tone = np.asarray(self.soft)[:, 1:]*np.ones(3)
        rows = np.concatenate((p[f], tone[f], np.repeat(normals[:, None, :], 3, axis=1), uv), axis=2)
        flat, indices = np.unique(rows.reshape(-1, 11), axis=0, return_inverse=True)
        hardware, normal, texture, tint = map(np.array, zip(*self.kit.vertices))
        points = np.vstack((flat[:, :3], hardware))
        faces = np.vstack((indices.reshape(-1, 3), len(flat)+np.asarray(self.kit.faces)))
        nn = np.vstack((flat[:, 6:9], normal))
        coords = np.vstack((flat[:, 9:], texture))
        color = np.vstack((flat[:, 3:6], tint))
        low, high = points[:, 1].min(), points[:, 1].max()
        scale = np.minimum(1, np.array([1.499, 10., .999])/abs(points).max(axis=0))
        scale[1] = HEIGHTS[self.key]/(high-low)
        points *= scale
        points[:, 1] -= .109+low*scale[1]
        x, y, z = points.T
        stain = .051*np.sin(19*x+9*z+2*y)+.037*np.cos(17*y-14*z)
        light = (.59+.41*sky_access(points, faces))*(.81+.19*np.clip(y*3, 0, 1)+stain)
        tone = np.clip(color*light[:, None]*255, 0, 255)
        return export(path, np.column_stack((points, tone)), {'stone': faces},
                      detail=(unit(nn/scale), coords, MAPS))


def build(folder, model, pattern, family, grounds, recipe):
    key = model.removeprefix('scenery_landmark_')
    site = Workings(key, pattern)
    if key in ('lost_ore_tram', 'twin_wagons'):
        site.rolling_stock()
    elif key in ('broken_incline', 'derelict_trestle'):
        site.viaduct()
    elif key == 'blackstone_span':
        site.bridge()
    elif key in ('broken_winch', 'ruined_hoist'):
        site.crane()
    elif key == 'pithead_gallows':
        site.derrick()
    else:
        assert key == 'pit_props_stockpile'
        site.stockpile()
    return site.save(folder/(model+'.glb'))
