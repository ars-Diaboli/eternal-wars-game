"""Fit humanoid bind poses to a human reference, keeping the game's motion channels.

+X faces forward and +Y is up. Values are fractions of standing stature, measured
on the Blender 5.3 Rigify human metarig. The reference is unshod and unarmed.
A grip in these skins is at the palm centre, not at the wrist. The Body channel
is a motion origin and must never be treated as the anatomical hip.
"""
from dataclasses import dataclass

import numpy as np

from skin import X, Y, Z, unit, v


@dataclass(frozen=True)
class Human:
    hip: float = .542
    knee: float = .271
    ankle: float = .043
    shoulder: float = .800
    neck: float = .838
    head: float = .900
    chin: float = .879
    half_pelvis: float = .050
    half_shoulder: float = .099
    upper_arm: float = .146
    forearm: float = .133
    palm: float = .040
    hand: float = .107


REFERENCE = Human()


@dataclass(frozen=True)
class Build:
    # Stature is relative to each workshop's existing metre scale. Helmet
    # crests, beards, horns and weapons never count toward standing height.
    stature: float
    shoulder: float
    crown: float
    width: float = 1.
    reach: float = 1.
    leg: float = 1.
    hand: float = 1.


# Each entry pairs a sculpt's shoulder line and bare head length with the
# reference. Stockier races retain their characteristic breadth and reach.
BUILDS = {}


def register(build, names):
    for name in names.split():
        if name in BUILDS:
            raise ValueError(f'Duplicate human fit for {name}')
        BUILDS[name] = build


register(Build(1.115, .88, .143), """
    archer crusader footman guardian inquisitor marksman pikeman zealot
    monk priest paladin sacred-warrior radiant-spirit seraph""")
register(Build(1.115, .875, .149, .99), """
    hunter arcane-archer blade-dancer war-dancer druid druid-elder pixie sprite""")
register(Build(1.12, .88, .155, 1.02), "scout stalker shadow-mistress shadow-matriarch")
register(Build(1.11, .86, .151), "enchantress snow-maiden mage sorcerer")
register(Build(1.15, .87, .151, 1.24, 1.06, 1., 1.06), "colossus titan")
register(Build(1.155, .86, .15, 1.02), "bandit vampire vampire-lord peasant mummy zombie")
register(Build(1.135, .86, .135, .97), "skeleton skeleton-warrior lich arch-lich")
register(Build(1.18, .86, .176, 1.36, 1.09, .96, 1.1), "flesh-golem")
register(Build(1.09, .86, .174, 1.1, 1., .94, 1.1), "halfling")
register(Build(1.09, .76, .215, 1.41, 1.04, .84, 1.22), "dwarf dwarf-defender")
register(Build(1.16, .95, .18, 1.48, 1.06, .94, 1.14), "thane thunder-thane")
register(Build(1.20, .94, .163, 1.55, 1.08, .96, 1.12), "animated-armor iron-golem")
register(Build(1.16, .86, .177, 1.55, 1.08, .96, 1.12), "golden-golem")
register(Build(1.12, .87, .16, 1.11, 1.02, .99, 1.04), "satyr satyr-warrior")
register(Build(1.19, .88, .17, 1.32, 1.13, .96, 1.11), "orc orc-berserker gnoll")
register(Build(1.2, .88, .182, 1.63, 1.16, .94, 1.15), "ogre ogre-mage troll cyclops cyclops-king")
register(Build(1.125, .88, .17, 1.06, 1.13, .96, 1.07), "goblin hobgoblin")
register(Build(1.0, .75, .21, 1.16, 1.17, .9, 1.24), "gremlin gremlin-master")
register(Build(1.38, 1.1, .213, 1.71, 1.15, .92, 1.1), "minotaur minotaur-guard")
register(Build(1.315, 1.01, .19, 1.26, 1.18, .90, 1.06), "shadow-horror shadow-reaper")
register(Build(1.12, .79, .205, 1.29, 1.16, .95, 1.16), "troglodyte deep-troglodyte")
register(Build(1.26, 1.01, .184, 1., 1., .99), "succubus succubus-mistress")
register(Build(1.35, 1.08, .202, 1.28, 1.11, .93, 1.08), "devil arch-devil")
register(Build(1.08, .83, .167, 1.11, 1.1, .96, 1.1), "imp familiar")
register(Build(1.18, .93, .185, 1.32, 1.14, .95, 1.1), "lacerator tormentor")
register(Build(1.06, .75, .212, 1.67, 1.2, .97, 1.22), "horned-demon horned-overseer")
register(Build(1.17, .92, .222, 1.76, 1.21, .94, 1.22), "juggernaut ravager")
register(Build(1.15, .9, .214, 1.55, 1.16, .96, 1.14), "pit-fiend pit-lord")
register(Build(1.08, .76, .184, 1.18, 1.14, .91, 1.14), "gog magog")
register(Build(1.11, .76, .19, 1.13, 1.1, .85, 1.09), "lizardman lizard-warrior")
register(Build(1.09, .8, .19, 1.16, 1.05, .86, 1.09), "shaman witch-doctor")
register(Build(1.145, .88, .173, 1.26, 1.09), """
    energy-elemental void-elemental fire-elemental fire-spirit air-spirit
    ice-elemental storm-elemental efreet""")
register(Build(1.06, .80, .206, 1.49, 1.14, .98, 1.16), "earth-elemental earth-spirit water-spirit")
register(Build(1.155, .88, .19), "psychic-elemental magic-elemental")
register(Build(1.14, .86, .164), "wight wraith")
register(Build(1.13, .83, .182), "specter banshee")
register(Build(1.12, .88, .155), "medusa putrid-medusa")
register(Build(1.1, .87, .151, 1.04, .98), "naga naga-queen")
register(Build(1.14, .86, .173, 1.33, 1.1, 1., 1.1), "djinn djinn-sultan")
register(Build(1.13, .89, .159), "breeder fel-breeder")
register(Build(1.16, .90, .177), "harpy fury")
register(Build(1.16, .78, .192, 1.52, 1.37, 1., 1.21), "gargoyle obsidian-gargoyle")
register(Build(1.16, .92, .17, 1.08, 1.06), "centaur centaur-warchief wolf-rider wolf-raider")
register(Build(1.09, .98, .16), "dark-raider grim-raider")
register(Build(1.09, 1., .157), "pegasus silver-pegasus")
register(Build(1.09, .99, .161, 1.13), "dark-knight death-knight")
register(Build(1.1, 1.16, .149), "lancer")
register(Build(1.1, 1.10, .149), "champion")


def between(x, a, b):
    return np.clip((x-a)/(b-a), 0., 1.)


def rigid(start, end, scale=1.):
    return lambda p: end+(p-start)*scale


def segment(a, b, start, end, girth):
    """Align the longitudinal axis without squashing the cross-section."""
    old, new = unit(b-a), unit(end-start)
    x, y, z = np.cross(old, new)
    skew = np.array(((0, -z, y), (z, 0, -x), (-y, x, 0)))
    rotation = np.eye(3)+skew+skew@skew/(1+old@new)
    stretch = np.linalg.norm(end-start)/np.linalg.norm(b-a)
    matrix = rotation*girth+np.outer(new, old)*(stretch-girth)
    return lambda p: (p-a)@matrix.T+start


def hinge(root, tip, guide, upper, lower):
    """Two-bone IK in the original bend plane. Never flip a planted knee."""
    delta = tip-root
    distance = np.linalg.norm(delta)
    axis = delta/distance
    pole = guide-root-axis*((guide-root)@axis)
    if np.linalg.norm(pole) < 1e-6:
        pole = np.cross(axis, Z if abs(axis[2]) < .9 else X)
    # A fully extended limb can carry a rigid weapon just past normal reach.
    # Split the necessary extension in proportion to the segment lengths.
    ratio = max(1., (distance+.0002)/(upper+lower))
    upper, lower = ratio*upper, ratio*lower
    along = (upper**2-lower**2+distance**2)/(2*distance)
    return root+along*axis+np.sqrt(max(0., upper**2-along**2))*unit(pole)


class Skeleton:
    """Map the reference onto the actor's existing armature in bind space."""

    def __init__(self, name, joints, reference=REFERENCE):
        self.name, self.joints, self.ref = name, joints, reference
        self.build = b = BUILDS[name]
        self.h = b.stature
        self.maps = {}
        self.parent = {k: parent for k, parent, _ in joints}
        self.p = {k: pos for k, _, pos in joints}
        self.trunk = 'Rider_C' if 'Rider_C' in self.p else 'Spine_C'
        self.rider = self.trunk == 'Rider_C'
        self.head = next(k for k in ('Skull_C_elf', 'Skull_C', 'Gaze_C') if k in self.p)
        self.shoulder = b.shoulder
        self.hip = self.p.get('Thigh_L', self.p[self.trunk])[1]
        self.walking = 'Thigh_L' in self.p and not self.rider and 'gargoyle' not in name
        self.base = self.p[self.trunk]
        # The saddle and hybrid waist are fixed attachment points. The existing
        # lower body, including a mount's own head, retains its bind transforms.
        if self.walking:
            self.hip_y = b.leg*self.h*reference.hip-.012
            # Keep crouches in the silhouettes of heavy and digitigrade actors.
            if b.leg < .97:
                self.hip_y = .65*self.hip_y+.35*self.hip
            self.shoulder_y = self.hip_y+self.h*(reference.shoulder-reference.hip)
            self.shoulder_y = np.clip(self.shoulder_y, b.shoulder-.042, b.shoulder+.04)
        else:
            self.hip_y = self.hip
            ideal = self.hip+self.h*(reference.shoulder-reference.hip)
            self.shoulder_y = np.clip(ideal, b.shoulder-.016, b.shoulder+.016)
        if name in ('horned-demon','horned-overseer','juggernaut','ravager'):
            self.shoulder_y = b.shoulder
        self.chest_width = self.width()
        self.head_scale = np.clip((1-reference.chin)*self.h*b.hand/b.crown, .80, 1.035)
        self.fit_trunk()
        if self.walking:
            self.legs()
        self.arms()

    def width(self):
        # A joint sits under the deltoid. Allow the extra depth of fitted
        # pauldrons, fur and heavy musculature on top of the reference width.
        span = [abs(p[2]) for k, p in self.p.items()
                if k.split('_')[0] in ARM and abs(p[1]-self.shoulder)<.065
                and .075<abs(p[2])<.36 and self.attached(k)]
        if not span:
            return .93
        goal = self.ref.half_shoulder*self.h*self.build.width
        return float(np.clip(.4+.6*goal/np.median(span), .79, 1.025))

    def attached(self, key):
        while key is not None:
            if key == self.trunk:
                return True
            key = self.parent[key]
        return False

    def branch(self, key, transform):
        for k, parent, _ in self.joints:
            if k == key or parent in self.maps and self.maps[parent] is transform:
                self.maps[k] = transform

    def trunk_map(self, points):
        x, y, z = points.T
        if self.walking:
            # Cloth, collars and straps cross several segments. Interpolate
            # the landmarks continuously instead of cutting them at the belt.
            y2 = np.interp(y, [0., .09, self.hip, self.shoulder, self.shoulder+.2],
                          [0., .09, self.hip_y, self.shoulder_y, self.shoulder_y+.2])
            y2 += np.minimum(0., y)+np.maximum(0., y-self.shoulder-.2)
            centre = self.base[0]*between(y, self.hip, self.shoulder)
            waist = between(y, .14, self.hip)
        else:
            t = between(y, self.hip, self.shoulder)
            y2 = y+(self.shoulder_y-self.shoulder)*t
            centre = self.base[0]
            waist = t
        chest = between(y, self.hip, self.shoulder)
        width = 1.-.065*waist+(self.chest_width-.935)*chest
        # Follow the neck socket with the top of the shoulders and collar.
        y2 += self.neck_shift*between(y, self.shoulder, self.shoulder+.099)
        return np.stack((centre+(x-centre)*(.56+.44*width), y2, z*width), axis=-1)

    def fit_trunk(self):
        skull = self.p[self.head]
        sh = self.shoulder
        ref = self.ref
        # Sculpt pivots vary between the base of the neck and the jaw.
        # Keep the offset to the chin separate from the height of the cranium.
        neck = self.h*(ref.head-ref.shoulder)
        self.neck_shift = 0.
        if sh < skull[1] and self.name not in ('harpy','fury'):
            self.neck_shift = np.clip(neck-(skull[1]-sh), -.033, .018)
        where = skull+Y*(self.shoulder_y-sh+self.neck_shift)
        self.branch(self.trunk, self.trunk_map)
        if self.walking:
            self.maps['Body_C'] = self.trunk_map
        for key, par, pivot in self.joints:
            kind = key.split('_')[0]
            if kind == 'Mantle' and not self.rider:
                self.maps[key] = self.trunk_map
            if kind in ('Wing','HaloWing','Shoulder','Unfurl') and self.attached(key):
                self.branch(key, rigid(pivot, self.trunk_map(pivot)))
            if kind == 'Tail' and self.walking and par == 'Body_C':
                self.branch(key, rigid(pivot, self.trunk_map(pivot)))
        self.branch(self.head, rigid(skull, where, self.head_scale))

    def legs(self):
        ref = self.ref
        for side in ('L','R'):
            thigh, shin, foot = (part+'_'+side for part in ('Thigh','Shin','Hoof'))
            a, b = self.p[thigh], self.p[shin]
            start = self.trunk_map(a)
            pelvis = ref.half_pelvis*self.h*self.build.width
            start[2] = np.sign(a[2])*np.clip(pelvis, abs(a[2])*.86, abs(a[2])*1.04)
            if foot not in self.p:
                # A continuous boot or a digitigrade lower leg shares the shin
                # controller. Its ankle landmark is virtual.
                knee = self.trunk_map(b)
                self.maps[thigh] = segment(a, b, start, knee, .935)
                self.maps[shin] = self.trunk_map
                continue
            ankle = self.p[foot]
            end = ankle.copy()
            end[2] *= .94
            # Anchor the soles and retain heels and the thickness of a sabaton.
            unit_leg = self.h*self.build.leg
            guide = self.trunk_map(b)
            knee = hinge(start, end, guide, unit_leg*(ref.hip-ref.knee),
                         unit_leg*(ref.knee-ref.ankle))
            self.maps[thigh] = self.thigh_map(a, b, start, knee)
            self.maps[shin] = segment(b, ankle, knee, end, .944)
            self.branch(foot, rigid(ankle, end, v(.97, 1., .94)))

    def thigh_map(self, a, b, start, knee):
        # A long skirt can carry some thigh weight to move during a step.
        # Beyond the leg the cloth follows the belt, not the femur's rotation.
        leg = segment(a,b,start,knee,.935)

        def warp(points):
            along = between((points-a)@(b-a), 0., (b-a)@(b-a))
            offset = points-a-along[...,None]*(b-a)
            mix = between(np.linalg.norm(offset,axis=-1), .135, .245)[...,None]
            return leg(points)*(1-mix)+self.trunk_map(points)*mix
        return warp

    def bow(self, reach):
        # A shot pulls the nock another .25 workshop units along the bow
        # axis. Keep the string on that line at the cheek and fit the stave's
        # brace height to the new reach. Translating the whole bow backwards
        # would pull the drawing hand through the torso.
        nock, grip = self.p['Nock_C'], self.p['Grip_L']
        axis = unit(grip-nock)
        height = (grip-nock)@axis
        length = (grip-self.p['Bow_C'])@axis
        change = min(height*.365, max(0., length-reach))
        delta = Y*(self.shoulder_y-self.shoulder)-.023*axis

        def stave(points):
            along = between((points-nock)@axis, 0., height)
            return points+delta-change*along[...,None]*axis

        self.branch('Bow_C',stave)
        self.branch('Nock_C',rigid(nock,nock+delta))
        # The Centaur has an upper arm integral to the bow driver.
        if self.parent['Forearm_L']=='Bow_C':
            elbow = self.p['Forearm_L']
            self.maps['Forearm_L'] = segment(elbow,grip,stave(elbow),stave(grip),.925)
            self.branch('Grip_L',rigid(grip,stave(grip),.92))

    def arms(self):
        ref = self.ref
        upper = self.h*self.build.reach*ref.upper_arm
        lower = self.h*self.build.reach*(ref.forearm+ref.palm*.92)
        girth = .91 if self.build.width < 1.2 else .94
        chains = []
        # Several right hands are children of the string, stock or shaft,
        # not of their forearm. Locate these before moving any weapon.
        for key, par, pivot in self.joints:
            kind, side, *tag = key.split('_')
            if kind not in ARM or not self.attached(key) or abs(pivot[1]-self.shoulder)>.13:
                continue
            if par != self.trunk and par not in ('Bow_C','Stock_C'):
                continue
            if side == 'C' and kind not in ('Fist','Throw'):
                continue
            elbow = next((child for child in self.p if self.parent[child] == key
                          and child.split('_')[0] in ('Elbow','Forearm')), None)
            palm = next((child for child in self.p if self.parent[child] == elbow
                         and child.split('_')[0] in GRIPS and not child.endswith('_muzzle')), None) if elbow else None
            if elbow and not palm and not tag:
                alt = 'Grip_'+side
                if alt in self.p and self.parent[alt].split('_')[0] in EQUIPMENT:
                    palm = alt
            start = self.trunk_map(pivot)
            if side != 'C':
                goal = self.h*ref.half_shoulder*self.build.width
                start[2] = np.sign(pivot[2])*np.clip(goal, abs(pivot[2])*.755, abs(pivot[2])*1.025)
            chains.append((key, elbow, palm, start))

        # Carry a two-handed object as a single rigid assembly. Solve for a
        # shared translation, including the arrow nock and projectile socket.
        holds = {}
        anchored = set()
        for key, elbow, palm, start in chains:
            carrier = self.parent[key]
            if palm and (self.parent[palm] != elbow or carrier in ('Bow_C','Stock_C')):
                owner = carrier if carrier in ('Bow_C','Stock_C') else self.parent[palm]
                if owner == 'Nock_C':
                    owner = self.parent[owner]
                if owner == 'Bow_C' and key.startswith('Support'):
                    # The leading shoulder rolls forward when bracing a bow.
                    start[0] += .029
                anchored.add(palm)
                holds.setdefault(owner, []).append((palm,start))
        if 'Bow_C' in self.p:
            self.bow((upper+lower)*1.12)
        for owner, contacts in holds.items():
            if owner == 'Bow_C':
                continue
            pos = self.p[owner]
            delta = self.trunk_map(pos)-pos
            if owner == 'Pike_C':
                delta[1] = 0.
            for _ in range(4):
                for palm, start in contacts:
                    reach = self.p[palm]+delta-start
                    length = np.linalg.norm(reach)
                    limit = upper+lower
                    if length > limit:
                        correction = (limit-.002-length)*unit(reach)
                        if owner == 'Pike_C':
                            correction[1] = 0.
                        delta += correction
            self.branch(owner, rigid(pos, pos+delta))

        for key, elbow, palm, start in chains:
            a = self.p[key]
            if not elbow:
                if key=='DrawArm_R' and 'Nock_C' in self.p:
                    nock = self.p['Nock_C']
                    self.maps[key] = segment(a,nock,start,self.maps['Nock_C'](nock),girth)
                    continue
                # The single-driver casting and rein arms carry their attached
                # hand as a unit. Never detach a rein from its mount.
                scale = .96 if self.rider else .90 if self.build.width<1.2 else .935
                self.branch(key, rigid(a, start, scale))
                continue
            b = self.p[elbow]
            if not palm:
                joint = start+unit(b-a)*np.clip(upper,np.linalg.norm(b-a)*.82,np.linalg.norm(b-a)*1.13)
                self.maps[key] = segment(a,b,start,joint,girth)
                self.branch(elbow, rigid(b,joint,.91))
                continue

            grip = self.p[palm]
            staff = key.startswith('Relic_') and self.name in (
                'priest','mage','sorcerer','enchantress','druid','druid-elder')
            if palm in anchored:
                end = self.maps[palm](grip)
                joint = hinge(start, end, self.trunk_map(b), upper, lower)
            elif staff:
                # The butt of a staff has a second constraint at the floor.
                end = self.trunk_map(grip)
                end[1] = grip[1]
                joint = hinge(start,end,self.trunk_map(b),upper,lower)
            elif 'gargoyle' in self.name:
                # The crouching gargoyles rest their knuckles on the ground.
                joint, end = self.trunk_map(b), grip
            else:
                joint = start+unit(b-a)*upper
                end = joint+unit(grip-b)*lower
            self.maps[key] = segment(a,b,start,joint,girth)
            self.maps[elbow] = segment(b,grip,joint,end,girth)
            # Fingers and hand plates are modelled around the palm centre.
            # Keep the grip closed and move all rigid equipment with it.
            scale = np.clip(self.h*self.build.hand*ref.hand/.132,.84,1.)
            if staff or 'gargoyle' in self.name:
                scale = 1.
            elif palm.split('_')[0] in ('Sword','Pike','Cleaver'):
                scale = .98
            self.branch(palm, rigid(grip,end,scale))
            for child in self.p:
                if self.parent[child] == palm and not child.endswith('_muzzle'):
                    self.branch(child, rigid(grip,end))

    def apply(self, xyz, indices, weights):
        moved = np.zeros_like(xyz)
        rest = []
        for i, (name, _, point) in enumerate(self.joints):
            transform = self.maps.get(name)
            rest.append(point if transform is None or i==0 else transform(point))
            if transform is None:
                continue
            for slot in (0,1):
                take = (indices[:,slot]==i) & (weights[:,slot]>0)
                if take.any():
                    p = xyz[take]
                    moved[take] += (transform(p)-p)*weights[take,slot,None]
        return xyz+moved, np.array(rest)


ARM = {'Arm','UpperArm','Support','DrawArm','Cast','Prayer','Throw','Relic','Fist','Shield','Rein'}
GRIPS = {'Grip','Sword','Cleaver','Pike','Fist','Shield'}
EQUIPMENT = {'Bow','Stock','Nock','Polearm','Greatsword','Pike'}
