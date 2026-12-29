"""Animal, hybrid and mechanical bind frames for the roster (ADR-834).

Work in workshop units, +X forward, +Y up, +Z across. Fit the existing
drivers in place. A driver often moves several anatomical segments together,
so use additional landmarks inside the skinned mesh, even between pivots.
See README.md for comparative skeletons and the fantasy adaptations.
"""
from dataclasses import dataclass

import numpy as np


@dataclass(frozen=True)
class Frame:
    reference: str
    fit: str


FRAMES = {}


def register(fit, label, names):
    for name in names.split():
        if name in FRAMES:
            raise ValueError(f'Duplicate frame for {name}')
        FRAMES[name] = Frame(label, fit)


register('runner', 'Rigify wolf', 'wolf dire-wolf')
register('runner', 'Crouched canid', 'hell-hound cerberus')
register('runner', 'Rigify horse', 'unicorn hell-charger nightmare')
register('runner', 'Cervid', 'moon-doe')
register('runner', 'Rigify cat', 'jungle-horror jungle-terror')
register('runner', 'Lion and bat', 'manticore scorpicore')
register('runner', 'Lion and eagle', 'griffin royal-griffin')
register('runner', 'Bovine', 'gorgon mighty-gorgon')
register('runner', 'Plantigrade bear', 'owlbear elder-owlbear')
register('runner', 'Elephant', 'mammoth')
register('bird', 'Rigify bird · raptor', 'roc thunderbird')
register('bird', 'Rigify bird · long train', 'fire-bird phoenix')
register('ape', 'Knuckle walker', 'ghoul alghoul')
register('ape', 'Great ape', 'behemoth ancient-behemoth')
register('tree', 'Rooted biped', 'treant ancient-treant')
register('shell', 'Anuran', 'kappa')
register('shell', 'Terrapin', 'kappa-shaman')
register('spider', 'Spider', 'death-weaver fate-weaver')
register('mantis', 'Mantid', 'mantis')
register('mantis', 'Mantid and serpent', 'serpent-fly')
register('tentacles', 'Radial tentacles', 'spectator beholder')
register('armillary', 'Concentric gimbals', 'wisp worldwatcher')
register('cobra', 'Hooded snake', 'haspid royal-haspid')
register('reptile', 'Monitor lizard', 'basilisk greater-basilisk')
register('reptile', 'Crocodilian and serpent', 'hydra chaos-hydra')
register('wyvern', 'Pterosaur', 'wyvern wyvern-monarch')
register('dragon', 'Dragon · bat wing', 'red-dragon green-dragon azure-dragon gold-dragon black-dragon')
register('dragon', 'Dragon · exposed ribs', 'bone-dragon ghost-dragon lich-dragon')
register('dragon', 'Dragon · butterfly wing', 'faerie-dragon')
register('dragon', 'Land drake', 'dragonyte')


def ramp(x, low, high):
    t = np.clip((x-low)/(high-low), 0., 1.)
    return t*t*(3.-2.*t)


def mix(a, b, t):
    return a+(b-a)*t[..., None]


def anchored(points, heights):
    """Vertical landmarks (original, fitted). Translate beyond the last mark."""
    y = points[:, 1]
    src, dst = np.array(heights).T
    return y+np.interp(y, src, dst-src)


def coordinates(x, y, z):
    return np.column_stack((x, y, z))


# Rest heights from Blender 5.3's Rigify animal metarigs. Hip, proximal
# forelimb and hock are normalised by the hip-to-shoulder distance. Our
# two-link legs omit the stifle, so do not equate the hock with the knee.
WOLF = np.array([.738, .690, .247])/.658
CAT = np.array([.246, .202, .107])/.244
HORSE = np.array([1.409, 1.160, .607])/1.314


class Fauna:
    def __init__(self, name, joints):
        self.name = name
        self.joints = joints
        self.p = {key: pos for key, _, pos in joints}
        self.parent = {key: parent for key, parent, _ in joints}
        self.maps = {}
        getattr(self, FRAMES[name].fit)()

    def branch(self, root, transform):
        """Pass a correction through a complete chain, including sockets."""
        for key, parent, _ in self.joints:
            if key == root or (parent in self.maps and self.maps[parent] is transform):
                self.maps[key] = transform

    def roots(self, *parts):
        return [k for k in self.p if k.split('_')[0] in parts]

    def apply(self, xyz, indices, weights):
        # Both influences matter on continuous skins, especially on drakes.
        delta = np.zeros_like(xyz)
        rest = []
        for i, (name, _, pivot) in enumerate(self.joints):
            warp = self.maps[name]
            rest.append(warp(pivot[None])[0] if i else pivot)
            for slot in (0, 1):
                take = (indices[:, slot] == i) & (weights[:, slot] > 0)
                if take.any():
                    p = xyz[take]
                    delta[take] += (warp(p)-p)*weights[take, slot, None]
        points, rest = xyz+delta, np.array(rest)
        if FRAMES[self.name].fit not in ('armillary', 'tentacles'):
            # Ground the lowest pad, claw, root or coil. Leave the global
            # motion origin and the hover clearance of floating rigs alone.
            base = points[:, 1].min()
            points[:, 1] -= base
            rest[1:, 1] -= base
        return points, rest

    def head(self, key, delta, size, neck=None):
        """Close the nape into the skull and carry the jaw and muzzle together."""
        pivot = self.p[key]
        body = self.maps[key]
        where = body(pivot[None])[0]+delta

        def skull(p):
            return where+(p-pivot)*size

        if neck:
            base = self.p[neck]
            line = (pivot-base)/np.sum((pivot-base)**2)

            def throat(p):
                return mix(body(p), skull(p), ramp((p-base)@line, .06, .95))

            self.branch(neck, throat)
        self.branch(key, skull)

    def scale_branches(self, parts, scale):
        # Keep feathers, membranes and the entire fan on the same transform.
        for key in parts:
            pivot = self.p[key]
            start = self.maps[key](pivot[None])[0]
            self.branch(key, lambda p, a=pivot, b=start: b+(p-a)*scale)

    def runner(self):
        name = self.name
        griffin = 'griffin' in name
        big_cat = 'jungle' in name or name in ('manticore', 'scorpicore')
        horse = name in ('unicorn', 'nightmare', 'hell-charger', 'moon-doe')
        bear = 'owlbear' in name
        hound = name in ('hell-hound', 'cerberus')
        mammoth = name == 'mammoth'
        # Desired spacing of the two girdles, shoulder breadth and skull size.
        # Keep hunting animals in flexion. Their pads should be under the
        # supporting limbs even when the neck reaches forward.
        if horse:
            span, width, head = .615, .944, .94
            hip, shoulder, hock = HORSE*span
            hip -= .043
            if name == 'moon-doe':
                hip, shoulder, hock = .645, .6, .29
                width = .91
        elif big_cat or griffin:
            span, width, head = (.568, .95, .94) if griffin else (.602, .948, .90)
            hip, shoulder, hock = CAT*span
            hip -= .062
            shoulder += .075
            hock -= .044
        elif bear:
            span, width, head = .515, .918, .91
            hip, shoulder, hock = .612, .642, .348
        elif mammoth:
            span, width, head = .702, .97, .963
            hip, shoulder, hock = .652, .668, .123
        elif 'gorgon' in name:
            span, width, head = .66, .956, .926
            hip, shoulder, hock = .638, .658, .282
        else:
            span, width, head = .575, .908, .89
            hip, shoulder, hock = WOLF*span
            if hound:
                hip, shoulder, hock = .552, .568, .225
                width = .946
            elif name == 'dire-wolf':
                hip -= .037
                width = .953

        rear = self.p['Haunch_L']
        front = self.p['Talon_L' if griffin else 'Foreleg_L']
        ankle = self.p.get('Hock_L', self.p.get('Hock_L_rear'))
        if mammoth:
            ankle = self.p['Hoof_L']
        rise, lift = hip-rear[1], shoulder-front[1]
        # Lengthen the lumbar span between the sockets without also stretching
        # the face, the tail fan, or the pads at the ends of the limbs.
        extension = span-(front[0]-rear[0])

        def body(p):
            x, y, z = p.T
            front_mix = ramp(x, rear[0], front[0])
            shift = rise+(lift-rise)*front_mix
            t = ramp(y, ankle[1], rear[1]+(front[1]-rear[1])*front_mix)
            low = (hock-ankle[1])*ramp(y, .045, ankle[1])
            return coordinates(x+extension*(front_mix-.5), y+low+(shift-low)*t, z*width)

        self.branch('Body_C', body)

        def limb(p, fore):
            x, y, z = p.T
            a = front if fore else rear
            rise = lift if fore else hip-rear[1]
            # Upper and lower bones meet at the same flexion mark. Preserve
            # the height of the actual sole and the tips of the claws.
            t = ramp(y, ankle[1], a[1])
            bend = (hock-ankle[1])*ramp(y, .045, ankle[1])
            dy = bend+(rise-bend)*t
            if bear:
                dy += .018*ramp(y, .081, -.018)
            dx = extension*(.5 if fore else -.5)
            if horse:
                correction = -.04 if fore else .055
            elif mammoth:
                correction = .044 if fore else -.044
            elif big_cat:
                correction = .038 if fore else .021
            elif griffin:
                correction = .024 if fore else -.047
            elif bear or 'gorgon' in name:
                correction = .008 if fore else -.008
            else:
                correction = -.067 if fore else .058
            # Bring outsized paws and splayed forefeet back under the chest.
            low = 1.-ramp(y, .067, .28)
            paw = .04 if horse or mammoth else .115
            centre = a[0]+(.08 if fore else -.06)
            splay = .91 if not (horse or mammoth or bear) else .965
            return coordinates(x+dx+correction*(1.-t)-paw*low*(x-centre),
                               y+dy, z*width*(1.-(1.-splay)*(1.-t)))

        for key in self.roots('Haunch', 'Talon', 'Foreleg'):
            self.branch(key, lambda p, fore=not key.startswith('Haunch'): limb(p, fore))
        for key in (['Ram_C'] if mammoth else self.roots('Skull', 'Rein')):
            neck = self.parent[key]
            dy = .045 if hound else .018
            advance = .028 if big_cat or horse else .014
            if mammoth:
                advance, dy = .033, .035
            if 'gorgon' in name:
                dy = -.032
            if bear:
                advance, dy = .022, .066
            if griffin:
                advance, dy = .033, -.018
            self.head(key, [advance, dy, 0.], head, neck)

        if mammoth:
            # The trunk's bending joint is behind the curled end. Let the
            # flexible shaft droop while the tusks stay seated in the skull.
            head_map = self.maps['Ram_C']

            def trunk(p):
                q = head_map(p)
                q[:, 1] -= .186*ramp(p[:, 0], .63, .99)*ramp(p[:, 1], .75, .32)
                return q

            self.branch('Trunk_C', trunk)
        if 'Tail_C' in self.p and not (griffin or big_cat):
            def tail(p):
                q = body(p)
                q[:, 1] += (.073 if horse else .028)*ramp(p[:, 1], .36, 0.)
                return q
            self.branch('Tail_C', tail)
        self.scale_branches(self.roots('Wing'), [1.035, 1.055, 1.066])

    def bird(self):
        raptor = self.name in ('roc', 'thunderbird')
        # Rigify bird: hip, hock, shoulder and poll at .074, .039, .118
        # and .15 m. Match them relative to hip height in this standing pose.
        hip = .574 if raptor else .562
        hock = hip*.039/.074
        wing = hip*.118/.074
        poll = hip*.150/.074
        leg = self.p['Talon_L']
        shoulder = self.p['Wing_L']
        skull = self.p['Skull_C']
        # Retain the raptor's hunched shoulders and forward head carriage.
        perch = .752 if raptor else wing-.068

        def body(p):
            x, _, z = p.T
            y = anchored(p, [(.05, .05), (.21, hock-.044), (leg[1], hip), (shoulder[1], perch)])
            return coordinates(x*1.04, y, z*.929)

        def feet(p):
            x, y, z = p.T
            shift = ramp(y, leg[1], .1)
            q = body(p)
            q[:, 0] += (.054 if raptor else -.043)*shift-.117*x*ramp(y, .14, .04)
            q[:, 2] *= 1.-.058*shift
            return q

        self.branch('Body_C', body)
        for key in self.roots('Talon'):
            self.branch(key, feet)
        where = np.array([.327 if raptor else .246, poll-(.145 if raptor else .024), 0.])
        self.head('Skull_C', where-body(skull[None])[0], .881 if raptor else .915, 'Neck_C')
        scale = [1.01, .94, 1.058] if raptor else [1.035, 1.045, 1.085]
        self.scale_branches(self.roots('Wing'), scale)

    def dragon(self):
        # Four independently loaded limbs, and a second pectoral girdle
        # supporting the wings. A coiled tail must still reach the ground.
        land = self.name == 'dragonyte'
        faerie = self.name == 'faerie-dragon'
        dead = self.name in ('bone-dragon', 'ghost-dragon', 'lich-dragon')
        hip = .588 if land else .604
        shoulder = .736 if land else .762
        width = .938 if land else .962

        def body(p):
            x, _, z = p.T
            y = anchored(p, [(.09,.09), (.30,.351), (.49,hip), (.64,shoulder), (.96,shoulder+.304)])
            dx = (.104 if land else .085)*(ramp(x, -.33, .18)-.5)
            return coordinates(x+dx, y, z*width)

        def leg(p, fore):
            x, y, z = p.T
            q = body(p)
            # Peak of the flexed stifle and back of the elbow. Do this in
            # space, since drake limbs blend both sides of each bend.
            mid = ramp(y, .082, .29)*ramp(y, .55, .3)
            q[:, 0] += (-.027 if fore else .033)*mid
            q[:, 0] -= (x-(.25 if fore else -.33))*.096*ramp(y, .2, .08)
            q[:, 2] -= z*.065*ramp(y, .52, .12)
            return q

        self.branch('Body_C', body)
        for key in self.roots('Haunch', 'Foreleg'):
            self.branch(key, lambda p, fore=key.startswith('Foreleg'): leg(p, fore))
        for key in self.roots('Skull'):
            z = self.p[key][2]
            # Preserve the individual bite heights of the two Lich Dragon
            # skulls and clear their inside horns in profile.
            self.head(key, [.035 if land else .018, -.035 if faerie else .024, z*.16],
                      .927 if dead else .921, self.parent[key])
        self.scale_branches(self.roots('Shoulder', 'Wing'),
                   [1.022, .94, 1.045] if faerie else [1.055, 1.056, 1.095])

    def wyvern(self):
        # A pterosaur-like weight-bearing wrist. The wing's leading edge
        # ends at this contact, not at a second pair of walking feet.
        def body(p):
            x, _, z = p.T
            y = anchored(p, [(.06,.06), (.20,.238), (.43,.496), (.53,.584)])
            return coordinates(x+.087*(ramp(x, -.2, .23)-.5), y, z*1.043)

        def wing(p):
            x, y, z = p.T
            q = body(p)
            distal = ramp(y, .52, 1.65)
            q[:, 0] += .046*ramp(y,.4,.06)-.049*distal
            q[:, 1] -= .082*distal
            q[:, 2] += z*.132*distal
            return q

        self.branch('Body_C', body)
        for key in self.roots('Shoulder'):
            self.branch(key, wing)
        self.head('Skull_C', [.042,.102,0.], .962, 'Neck_C')

    def reptile(self):
        # Alternate pairs on the six-legged monitor use the same lateral
        # stance. On hydras, move each neck from its own sternum attachment.
        hydra = 'hydra' in self.name

        def body(p):
            x, _, z = p.T
            y = anchored(p, [(-.01,0.), (.07,.07), (.2,.225), (.35,.416), (.55,.591)])
            return coordinates(x+(.137 if hydra else .12)*(ramp(x,-.34,.29)-.5), y, z*.974)

        def limb(p):
            x, y, z = p.T
            q = body(p)
            q[:, 2] += z*.144*ramp(y,.38,.20)
            # Knees angle laterally, pads return a little under the body.
            q[:, 2] -= z*.091*ramp(y,.18,.05)
            return q

        self.branch('Body_C', body)
        for key in self.roots('Haunch', 'Foreleg'):
            self.branch(key, limb)
        for key in self.roots('Skull'):
            z = self.p[key][2]
            offset = [.028, -.034, z*.19] if hydra else [.054, .026, 0.]
            self.head(key, offset, .922 if hydra else .902, self.parent[key])

    def cobra(self):
        # Keep the whole ventral coil in a common plane. The inner bend
        # lifts into the hood, which stays broad even as the head narrows.
        def coil(p):
            x, y, z = p.T
            hood = ramp(y,.33,.79)
            return coordinates(x*(.946+.055*hood)-.052*hood,
                               anchored(p, [(0.,0.),(.34,.32),(.66,.707),(1.06,1.139)]),
                               z*(.935+.164*hood))

        self.branch('Body_C', coil)
        self.head('Skull_C', [.067,.008,0.], .928, 'Neck_C')

    def ape(self):
        # The crawler braces on its long arms. The Behemoth stands on both
        # feet and needs clearance beneath its blades at the end of a swing.
        crawling = 'ghoul' in self.name

        def body(p):
            x, _, z = p.T
            if crawling:
                y = anchored(p, [(.05,.05), (.25,.284), (.54,.626), (.75,.821), (.96,.992)])
                return coordinates(x*.958, y, z*.946)
            y = anchored(p, [(-.01,0.), (.07,.07), (.29,.344), (.51,.634), (.9,1.023)])
            return coordinates(x*.971, y, z*.933)

        def arm(p):
            x, y, z = p.T
            q = body(p)
            t = ramp(y, .755 if crawling else .9, .34 if crawling else .43)
            if crawling:
                # The talons have no wrist controller. Blend the knuckle
                # correction into the distal forearm, keeping the fingers flat.
                q[:, 0] += .053*t-.127*ramp(y,.4,.06)
                q[:, 2] *= 1.-.093*t
            else:
                q[:, 0] += .06*t
                q[:, 1] -= .063*t
                q[:, 2] += np.sign(z)*.026*t
            return q

        self.branch('Body_C', body)
        for key in self.roots('UpperArm', 'Foreleg'):
            self.branch(key, arm)
        if crawling:
            self.head('Skull_C', [.042,.027,0.], .927, 'Bite_C')
        else:
            self.head('Skull_C', [.079,.047,0.], .874, 'Neck_C')
            for key in self.roots('Grip'):
                # Keep the scythe-shaped claws but fit the palm to the wrist.
                pivot = self.p[key]
                centre = arm(pivot[None])[0]
                self.branch(key, lambda p, a=pivot, b=centre: b+(p-a)*.847)

    def tree(self):
        # Root spread, trunk forks and crown are the load-bearing landmarks.
        # Leave the root tips planted while separating the branch "hands".
        elder = self.name == 'ancient-treant'

        def trunk(p):
            x, y, z = p.T
            waist = ramp(y,.088,.43)
            height = anchored(p, [(.045,.045), (.21,.248), (.42,.516), (.86,.988), (1.25,1.332)])
            return coordinates(x-.043*ramp(y,.1,.76), height, z*(1.025-.101*waist))

        def limb(p):
            x, y, z = p.T
            q = trunk(p)
            t = ramp(y,.835,.42)
            q[:, 0] += t*.043
            q[:, 1] -= t*.087
            q[:, 2] += t*z*.157
            return q

        self.branch('Body_C', trunk)
        for key in self.roots('UpperArm'):
            self.branch(key, limb)
        self.scale_branches(['Plume_C'], [.961, .962, 1.046 if elder else 1.02])

    def shell(self):
        # Both sculptures have a tall carapace. Move the head out from under
        # it and shorten the throat. Keep the frog's folded hind limb visible.
        turtle = self.name == 'kappa-shaman'

        def dome(p):
            x, y, z = p.T
            height = anchored(p, [(0.,0.),(.3,.309),(.50,.47),(1.17,.944 if turtle else .89)])
            return coordinates(1.134*x-.059*ramp(y,.28,.8), height, z*.939)

        def limb(p):
            x, y, z = p.T
            q = dome(p)
            q[:, 0] -= .038*ramp(y,.43,.09)*ramp(x,.18,.61)
            q[:, 2] *= 1.-.084*ramp(y,.4,.1)
            return q

        self.branch('Body_C', dome)
        for key in self.roots('Foreleg', 'Thigh'):
            self.branch(key, limb)
        self.head('Skull_C', [.117 if turtle else .091, -.048 if turtle else -.087, 0.],
                  [.988,.872,.964], self.parent['Skull_C'])

    def spider(self):
        # All eight legs articulate from the prosoma. Shorten the gap to the
        # abdomen and splay the tips from their own radial axes, not by suffix
        # (the travelling side alternates with the leg index).
        def body(p):
            x, _, z = p.T
            y = anchored(p, [(.012,.012), (.19,.206), (.52,.584), (.90,.924), (1.22,1.20)])
            return coordinates(x*1.024, y, z*.955)

        def abdomen(p):
            x, y, z = p.T
            q = body(p)
            q[:, 0] -= .058*ramp(x,-.11,-.61)
            q[:, 1] -= .097*ramp(y,.56,1.19)
            return q

        self.branch('Body_C', body)
        self.branch('Tail_C', abdomen)
        for key in self.roots('Shoulder'):
            def leg(p, root=self.p[key]):
                q = body(p)
                reach = p-root
                q[:, 0] += .159*reach[:, 0]
                q[:, 2] += .241*reach[:, 2]
                return q
            self.branch(key, leg)

    def mantis(self):
        # Raise and incline the prothorax. Keep each opposing blade on
        # its foreleg, with the two walking pairs supporting the abdomen.
        fly = self.name == 'serpent-fly'

        def thorax(p):
            x, y, z = p.T
            height = anchored(p, [(.04,.04),(.49,.532),(.61,.668),(.95,1.108)])
            return coordinates(x+.052*ramp(y,.58,1.), height, z*.944)

        def catch(p):
            x, y, z = p.T
            t = ramp(x,.1,.41)
            q = thorax(p)
            q[:, 0] -= .063*t
            q[:, 1] += .036*t
            q[:, 2] += .137*t*z
            return q

        def abdomen(p):
            x, y, z = p.T
            q = thorax(p)
            if fly:
                q[:, 0] *= 1.+.139*ramp(y,.57,.07)
                q[:, 2] *= 1.+.12*ramp(y,.57,.07)
            else:
                q[:, 1] -= .059*ramp(x,-.12,-.67)
                q[:, 0] -= .079*ramp(x,-.12,-.75)
            return q

        self.branch('Body_C', thorax)
        self.branch('Tail_C', abdomen)
        for key in self.roots('UpperArm'):
            self.branch(key, catch)
        self.head('Skull_C', [.038,.004,0.], .91)
        self.scale_branches(self.roots('Wing'), [.956, 1.04, 1.083])

    def tentacles(self):
        # The bell and mouth rise together. Fan out the stalks and lengthen
        # the free arms from the rim without distorting the central eye.
        centre = self.p['Gaze_C']

        def bell(p):
            return centre+[0.,.094,0.]+(p-centre)*[.934,.964,.934]

        def tendril(p):
            x, y, z = p.T
            t = ramp(y, .56, .075)
            q = bell(p)
            q[:, 1] -= .091*t
            q[:, 0] += .069*x*t
            q[:, 2] += .124*z*t
            return q

        self.branch('Body_C', bell)
        for key in self.roots('Thigh'):
            self.branch(key, tendril)
        self.scale_branches(self.roots('Pulse'), [1.124, 1.13, 1.124])

    def armillary(self):
        # No animal skeleton. These are gimbals centred on one floating core.
        # Open up clearance around the light and keep every axis concentric.
        eye = self.name == 'worldwatcher'
        centre = self.p['Spine_C']
        origin = centre+[0., .045 if eye else .064, 0.]
        radius = .926 if eye else .857
        self.branch('Body_C', lambda p: origin+(p-centre)*radius)
        for key in self.roots('Neck', 'Mantle', 'Train'):
            self.branch(key, lambda p: origin+(p-centre)*1.043)
        if eye:
            # The iris still seats on the reduced sphere.
            self.branch('Skull_C', lambda p: origin+(p-centre)*[.931,1.068,1.068])
