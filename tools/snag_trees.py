"""Standing and fallen deadwood. Fit the broken crown, root plate and bark together."""
from math import cos, sin, tau

import numpy as np

from habitats import unit
from obstacle_parts import UP, paint, radial


# Relative thickness of the stem and the limbs carried by it.
GIRTH = {
    'bleached_snag': .78, 'burnt_cedar': .77, 'charred_oak': .76, 'crooked_juniper': .62,
    'dry_spruce': .59, 'dry_thorn': .61, 'gnarled_oak': .72, 'hanging_crown': .66,
    'marsh_willow': .77, 'shattered_chestnut': .93, 'silver_poplar': .68, 'split_ash': .68,
    'storm_pine': .67, 'twin_birch': .60, 'windswept_pine': .61, 'windthrow': .79, 'winter_elm': .53,
}


class Snag:
    def __init__(self, patch):
        self.p = patch
        self.u = patch.u
        self.name = patch.name.removeprefix('deadtree_')
        self.girth = GIRTH[self.name]
        # The original wood sheets supply the species colour. Reserve vertex paint for
        # bleach, soot, sapwood and thin shadow lines down the grain.
        self.bark = paint('eeeae7' if self.name == 'marsh_willow' else 'fffdf6')
        self.wood = paint('fff0bd')
        self.key = 'birch' if self.name in ('twin_birch', 'silver_poplar', 'bleached_snag') else 'bark'
        self.scars = []

    def bole(self, knots, radii, n=13, tear=1.6):
        """Transport a fluted section along the trunk. Twist the furrows with the grain."""
        p, u = self.p, self.u
        path = np.array(knots, float)
        phase = u(0, tau)
        side = radial(phase)
        strips = [u(.78, 1.17) for _ in range(n)]
        fissure = p.rng.randrange(n)
        surface = []
        for j, (centre, radius) in enumerate(zip(path, np.asarray(radii)*self.girth, strict=True)):
            t = j/(len(path)-1)
            axis = unit(path[min(j+1, len(path)-1)]-path[max(0, j-1)])
            if abs(axis@side) > .95:
                side = radial(phase+1.6)
            cross = unit(np.cross(side, axis))
            side = np.cross(axis, cross)
            row, rim = [], []
            for i, grain in enumerate(strips):
                a = tau*i/n+.48*t+.16*sin(5*t)
                edge = radius*grain*(cos(a)*side+sin(a)*cross)*u(.91, 1.07)
                scar = (i-fissure)%n
                pigment = self.bark
                if 0 < j < len(path)-1 and scar == 0:
                    edge *= .71
                    pigment = self.bark*.54
                if scar in (1, 2) and .42 < t < 1:
                    pigment = self.wood*u(.92, 1.19)
                split = 0.
                if j == len(path)-1:
                    split = radius*tear*(u(-.13, .57) if i%3 else u(.58, 1.23))
                pos = centre+edge+axis*split
                shade = pigment*(.71+.39*min(t*3, 1))*grain*u(.89, 1.1)
                row.append(p.point(pos, shade, (i/n, 1-t)))
                rim.append(pos)
            row.append(p.point(rim[0], p.points[row[0]][3:], (1, 1-t)))
            surface.append(rim)
            if j:
                p.strip(self.key, prev, row)
            prev = row

        # A sheared rim, then exposed grain sloping into a dark, rotten pith.
        prev = row[:-1]
        for width, drop, value in ((.8, .03, 1.22), (.57, .41, .81), (.46, 1.22, .32)):
            row = []
            for i, pos in enumerate(rim):
                a = tau*i/n
                v = centre+width*(pos-centre)-axis*radius*drop
                uv = (.5+.48*width*cos(a), .5+.48*width*sin(a))
                row.append(p.point(v, self.wood*value*u(.74, 1.14), uv))
            p.strip('birch', prev+[prev[0]], row+[row[0]])
            prev = row
        core = p.point(centre-axis*radius*1.35, self.bark*.25, (.5, .5))
        for i in range(n):
            p.tri('birch', prev[i-1], core, prev[i])
        self.scars.append((path, np.array(surface), np.asarray(radii)*self.girth))
        return path

    def splinters(self):
        """Raise curled strips on the surviving bark ridges, exposing wood beneath."""
        p = self.p
        count = {'bleached_snag': 10, 'burnt_cedar': 8, 'dry_spruce': 2, 'silver_poplar': 8,
                 'split_ash': 4, 'winter_elm': 3}.get(self.name, 4)
        for axis, surface, radii in self.scars:
            for i in range(count):
                j = i*5 % surface.shape[1]
                start = i%2
                stop = len(axis)-i%3
                if stop-start < 3:
                    continue
                outline = surface[start:stop, j]
                spine = axis[start:stop]
                thickness = radii[start:stop]*self.u(.104, .206)
                path = spine+(outline-spine)*self.u(.93, 1.04)
                path[-1] += .23*(path[-1]-spine[-1])
                thickness[-1] = .002
                tone = self.wood if i%3 else self.bark*.68
                p.tube(path, thickness, tone, n=5, key=self.key)

    def base(self, radius, span, count, collar, *, wet=False):
        """Roots leave the buttressed foot, fork and disappear into the litter."""
        p, u = self.p, self.u
        radius *= self.girth
        span *= .64+.23*self.girth
        mud = paint('adb4a3' if wet else 'c4b8aa')
        p.rock([0., .0, .0], (span*.77, radius*.77, span*.56), mud, 'soil', n=13)
        for i in range(count):
            a = tau*i/count+u(-.25, .26)
            v = radial(a)*span*u(.68, 1.24)
            turn = radial(a+1.57)*u(-.28, .26)*span
            start = np.array(collar)*u(.73, 1.09)
            shoulder = v*.32+start*.53+turn*.46
            joint = v*.63+turn+UP*radius*u(.29, .72)
            tip = v+UP*.004+radial(a+.88)*span*u(-.21, .22)
            tint = self.bark*u(.81, 1.07)
            p.tube([start, shoulder, joint, tip], radius*np.array([.78, .65, .34, .042]),
                   tint, 6, key=self.key)
            if i%2 == 0:
                p.tube([joint, v*.82+turn*1.72+UP*.025, v*.91+turn*2.35],
                       [radius*.24, radius*.11, .002], tint, 4)
        for j in range(4):
            w = u(.024, .061)*self.girth
            p.rock(radial(2.4*j)*span*.72, (w, w*u(.47, .83), w*.73),
                   (self.bark if j%2 else mud)*u(.79, .99), n=6)

    def limb(self, start, run, radius, forks, *, snap=False, sag=.0, key=None):
        """A crook at a wind-loaded elbow, with sparse side shoots or stripped stubs."""
        p, u = self.p, self.u
        key = key or self.key
        run = np.array(run)
        radius *= self.girth*(.85 if snap else .73)
        span = np.linalg.norm(run)
        cross = unit(np.cross(run, UP))
        bow = cross*span*u(-.28, .31)+UP*span*sag
        elbow = start+run*.33+bow*.71
        heel = start+run*.65+bow+radial(u(0, tau))*.08*span
        end = start+run
        shade = self.bark*u(.94, 1.21)
        p.tube([start, elbow, heel, end], [radius*1.18, radius*.85, radius*.54, radius*.43 if snap else .002],
               shade, 6 if radius > .023 else 5, key=key, split=radius*.61 if snap else 0.)
        for j in range(forks):
            anchor = (elbow, heel, heel+(end-heel)*.46, elbow+(heel-elbow)*.6)[j%4]
            lateral = cross*(1 if j%2 else -1)*u(.08, .42)
            raise_tip = u(-.07, .35) if sag < .21 else u(-.46, -.19)
            direction = span*(lateral+UP*raise_tip)+run*u(.17, .61)
            tip = anchor+direction
            joint = anchor+direction*.48+UP*sag*span*.26+cross*u(-.1, .08)*span
            p.tube([anchor, joint, tip], [radius*.45, radius*.25, .001], shade, 4, key=key)
            if j%2 == 0 and not snap:
                p.tube([joint, joint+direction*.17-lateral*span*.64], [radius*.22, .001], shade, 4, key=key)

    def spire(self):
        pine = self.name == 'storm_pine'
        white = self.name == 'bleached_snag'
        burnt = self.name == 'burnt_cedar'
        u = self.u
        curve = .086 if burnt else .041
        stem = self.bole([(0, 0, 0), (0, .12, 0), (curve*.3, .286, -.025), (-curve*.36, .494, 0),
                          (curve*.06, .684, .026), (curve, .918, 0), (curve*.54, 1.19, -.038),
                          (curve*.37, 1.382, -.027), (curve*1.45, 1.595, .017)],
                         [.145, .109, .084, .081, .074, .063, .056, .038, .019 if not white else .054],
                         13, tear=3.1)
        self.base(.095, .289, 8, stem[2])
        count = 15 if white else 11 if burnt else 22 if pine else 23
        for j in range(count):
            t = (j+u(.01, .9))/count
            a = 2.4*j+u(-.4, .45)
            h = 2+t*5.96
            k = int(h)
            anchor = stem[k]+(stem[k+1]-stem[k])*(h-k)
            length = (.49-.191*t)*u(.53, 1.13)
            if white and j%4:
                length *= .49
            run = radial(a)*length+UP*(u(.09, .31) if burnt else u(-.112, .152))
            forks = 1 if white else 3 if burnt else 1+j%3
            self.limb(anchor, run, (.046 if burnt else .037)*(1-.42*t), forks,
                      snap=white or burnt or (pine and j%3 == 0), sag=u(-.15, .12))

    def forked(self):
        """Split ash and oak retain heavy scaffold limbs above a broken junction."""
        oak = self.name == 'charred_oak'
        stem = self.bole([(0, 0, 0), (.014, .105, 0), (-.025, .24, .011), (-.066, .456, .04),
                          (-.013, .651, .013), (-.128, .82, -.036), (-.17, 1.064, -.048),
                          (-.124, 1.199, -.019)], [.19, .153, .125, .119, .11, .094, .066, .044], tear=2.58)
        self.base(.138, .389, 10, stem[2])
        if not oak:
            self.bole([stem[3], (.09, .687, .024), (.267, .836, .084), (.262, 1.04, .117),
                       (.39, 1.29, .074)], [.117, .096, .075, .047, .027], 9)
        arms = [(2, (.41, .183, .092)), (3, (-.44, .237, .089)), (4, (.419, .14, -.241)),
                (5, (-.145, .26, -.28)), (6, (-.342, .128, .141)), (5, (.055, .106, .27))]
        for i, (k, run) in enumerate(arms):
            if not oak and (k < 5 or i == 5):
                continue
            self.limb(stem[k], run, .074-i*.005, 3, snap=oak, sag=-.12)
        if not oak:
            for j in range(5):
                self.limb(np.array([.261, 1.04, .117]), radial(j*2.4)*.256+UP*self.u(.19, .46),
                          .041, 3, sag=-.12)

    def crown(self):
        """Low, spreading crowns, or a taller vase-shaped winter elm."""
        elm = self.name == 'winter_elm'
        willow = self.name == 'marsh_willow'
        thorn = self.name == 'dry_thorn'
        juniper = self.name == 'crooked_juniper'
        u = self.u
        bend = -.149 if juniper else .078
        stem = self.bole([(0, 0, 0), (-.008, .09, .012), (bend*.58, .231, -.03),
                          (bend, .417, .041), (-bend*.25, .527, .084), (-bend, .682, .022),
                          (-bend*1.84, .863, .124)], [.19, .164, .134, .111, .123, .071, .049])
        self.base(.145, .438, 9, stem[2], wet=willow)
        count = 11 if juniper else 13 if willow else 18 if thorn else 17
        for j in range(count):
            t = j/count
            a = j*2.4+u(-.43, .45)
            h = 3.28+2.72*t
            k = int(h)
            anchor = stem[k]+(stem[k+1]-stem[k])*(h-k)
            length = u(.451, .98)*(.95-.21*t)
            rise = u(.39, .87)+t*.29 if elm else u(-.064, .572)+.043*t
            if willow:
                rise = u(-.324, -.083)
            run = radial(a)*length+UP*rise
            if juniper:
                run += radial(-.041)*.221
                run[1] = .11+abs(run[1])
            width = (.062 if not thorn else .048)*(1-.43*t)
            self.limb(anchor, run, width, 3 if juniper else 4,
                      sag=u(.37, .64) if willow else u(-.23, .129), snap=j%6 == 2)
            if willow:
                for d in (-1, 1):
                    tip = anchor+run
                    end = tip+radial(a+.51*d)*.087-UP*u(.176, .378)
                    self.p.tube([tip, tip+radial(a)*.098-UP*.098, end],
                                [.009, .004, .001], self.bark*.91, 4)
            elif not juniper and j%2 == 0:
                tip = anchor+run
                self.limb(tip-run*.015, radial(a+.58)*u(.085, .25)+UP*.18, .017, 1)

    def pale(self):
        twin = self.name == 'twin_birch'
        self.base(.094, .26, 7, UP*.218)
        for i in range(2 if twin else 1):
            bend = .178*(2*i-1) if twin else .036
            stem = self.bole([(0, 0, 0), (bend*.31, .213, 0), (bend*.59, .448, .037),
                              (bend*.86, .873, -.035), (bend*1.17, 1.133, -.019),
                              (bend*.91, 1.34+.153*i, .022)], [.107, .086, .071, .052, .037, .019], 10)
            for j in range(9 if twin else 19):
                k = 2+j%3
                rise = self.u(.157, .51) if twin else self.u(.47, .84)
                run = radial(2.4*j+i)*self.u(.157, .367)+UP*rise
                self.limb(stem[k], run, .029 if twin else .038, 2, sag=-.134, snap=j%7 == 4)

    def broken(self):
        down = self.name == 'hanging_crown'
        high = self.name == 'windswept_pine'
        drift = .442 if high else .061
        stem = self.bole([(0, 0, 0), (drift*.21, .114, -.035), (drift*.44, .264, -.026),
                          (drift*.74, .493, .016), (drift*.863, .641, .027), (drift*.92, .814, -.011),
                          (drift*1.28, .983, .022)], [.158, .124, .103, .08, .069, .057, .045], tear=2.3)
        self.base(.119, .358, 8, stem[1])
        if down:
            arm = self.bole([stem[5], (.258, .742, .067), (.36, .526, .012),
                             (.438, .406, -.019), (.506, .218, -.057)],
                            [.051, .067, .055, .037, .026], 10)
            for j in range(7):
                self.limb(arm[1+j%3], radial(j*2.4)*.192-UP*self.u(.145, .289), .023, 1)
        for j in range(20 if high else 9):
            root = stem[2+j%5]
            a = self.u(-.65, .65) if high else j*2.4
            length = self.u(.421, .798) if high else self.u(.156, .37)
            run = radial(a)*length+UP*self.u(.048, .248)
            self.limb(root, run, .034, 3 if high else 2, sag=self.u(-.167, .11), snap=j%5 == 0)

    def chestnut(self):
        self.bole([(0, 0, 0), (.006, .1, -.014), (.036, .273, .033), (.031, .393, .004)],
                  [.22, .186, .169, .139], 19, tear=2.21)
        self.base(.19, .431, 11, UP*.271)
        for j in range(7):
            v = radial(j*2.4)
            height = self.u(.102, .276) if j != 3 else .544
            foot = UP*.207+v*.11
            d = UP*height+v*self.u(.008, .261)
            self.p.tube([foot, foot+d*.38, foot+d*.69, foot+d], [.069, .053, .044, .017],
                        self.wood*self.u(.73, 1.14), 6, split=.069)
        for j in range(5):
            self.limb(UP*.25, radial(j*2.4)*self.u(.242, .466)+UP*self.u(-.032, .242),
                      .062, 1, snap=True)

    def windthrow(self):
        p, u = self.p, self.u
        log = self.bole([(-.893, .174, -.096), (-.719, .157, -.079), (-.52, .134, -.035),
                         (-.163, .147, -.012), (.181, .125, .043), (.39, .151, -.031),
                         (.672, .176, .02), (.963, .137, .048)],
                        [.186, .154, .143, .124, .097, .08, .057, .043], 16, tear=1.31)
        p.rock([-.928, 0., -.076], (.168, .328, .249), paint('bda68b'), 'soil', n=16)
        for j in range(16):
            a = j*2.4
            v = np.array([u(-.161, .009), abs(sin(a))*.378-.071, cos(a)*.447])
            elbow = log[1]+v*.48
            heel = log[0]+v*.83
            tip = log[0]+v+radial(a)*.143
            p.tube([log[1], elbow, heel, tip], [.051, .041, .023, .004], self.bark*u(.71, 1.04), 6)
            p.tube([elbow, heel+radial(a-.62)*.089, tip+UP*.074], [.021, .009, .002], self.bark*.91, 4)
        for j in range(12):
            rise = u(-.094, .264)
            v = np.array([u(.141, .388), rise, u(.126, .426)*(-1 if j%2 else 1)])
            self.limb(log[2+j%5], v, u(.026, .059), 2, snap=j%3 == 1)
        for j in range(8):
            w = u(.06, .146)
            p.rock([u(-.71, .64), 0., u(-.17, .156)], (w, w*.78, .74*w), self.bark*.72, n=7)


def build(p):
    tree = Snag(p)
    if tree.name in ('bleached_snag', 'dry_spruce', 'storm_pine', 'burnt_cedar'):
        tree.spire()
    elif tree.name in ('split_ash', 'charred_oak'):
        tree.forked()
    elif tree.name in ('winter_elm', 'marsh_willow', 'gnarled_oak', 'crooked_juniper', 'dry_thorn'):
        tree.crown()
    elif tree.name in ('twin_birch', 'silver_poplar'):
        tree.pale()
    elif tree.name in ('hanging_crown', 'windswept_pine'):
        tree.broken()
    elif tree.name == 'shattered_chestnut':
        tree.chestnut()
    elif tree.name == 'windthrow':
        tree.windthrow()
    else:
        raise ValueError(tree.name)
    tree.splinters()
    # Keep the trunk foot seated. A tilted root collar or a trailing willow tip
    # below the soil would otherwise lift the whole tree in Patch.save.
    for j, (x, y, z, *colour) in enumerate(p.points):
        if y < 0:
            p.points[j] = (x, .003*y, z, *colour)
