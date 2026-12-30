"""Keep the two-handed weapons outboard through their full striking arc."""

import numpy as np


NAMES = {'pikeman', 'guardian', 'zealot', 'inquisitor', 'peasant'}


def _sleeves(m, x, z, pole):
    # The peasant has no wrist bones. The rolled sleeve and its lining
    # are separate cloth islands beside the pitchfork on the same binds.
    cloth = (abs(m.uv[:, 0]) % 32 == 0)
    faces = m.faces[cloth[m.faces].all(axis=1)]
    labels = np.arange(len(x))
    while True:
        prev = labels.copy()
        lowest = labels[faces].min(axis=1)
        for corner in faces.T:
            np.minimum.at(labels, corner, lowest)
        labels = labels[labels]
        if np.array_equal(prev, labels):
            break
    lo = np.full((len(x), 3), np.inf)
    hi = -lo
    np.minimum.at(lo, labels, m.xyz)
    np.maximum.at(hi, labels, m.xyz)
    fore = cloth & (lo[labels, 1] > .62) & (hi[labels, 1] < .93)
    front = fore & (hi[labels, 0] > .34)
    # Longer strips at this height are threads on the collar.
    back = fore & (hi[labels, 0] > .15) & (hi[labels, 0] < .21) & (lo[labels, 0] < .005)
    # Blend along the original forearm axes, including the transverse
    # reach from the elbow. This keeps the rolled cuff round.
    for sleeve, t in [(front, (x+.56*z-.05)/.265), (back, (x-.87*z+.085)/.19)]:
        u = np.clip(t[sleeve], 0., 1.)
        m.joints[sleeve, :2] = [list(m.bones).index('Spine_C'), pole]
        m.weights[sleeve, 0] = 1-u
        m.weights[sleeve, 1] = u
    return front, back


def fit(m):
    joints = list(m.bones)
    owner = m.joints[:, 0].copy()
    pole = joints.index('Pike_C' if 'Pike_C' in joints else 'Polearm_C')
    x, y, z = m.xyz.copy().T
    if m.name == 'peasant':
        front, back = _sleeves(m, x, z, pole)
        side = .292 - .417*(y-.7)
        weapon = (owner == pole) & ~(front | back)
        m.xyz[weapon, 2] += side[weapon]
        m.xyz[weapon, 1] += .043
        m.xyz[front, 2] += (np.clip((x-.10)/.225, 0., 1.)*side)[front]
        m.xyz[back, 2] += np.clip((x+.083)*1.32, 0., .292)[back]
        m.xyz[front | back, 1] += .043*m.weights[front | back, 1]
        return

    # Start at the rear palm and tip the upper grip back towards
    # centre, keeping both hands and the pennon on the shaft.
    shift, lean = {
        'pikeman': (.148, .166),
        'guardian': (.26, .393),
        'zealot': (.137, .12),
        'inquisitor': (.158, -.01),
    }[m.name]
    side = shift-lean*(y-m.bones['Grip_R'][1])
    # Remove the old partial lateral tilt before setting a single
    # straight axis all the way from ferrule to spearhead.
    if m.name in ('guardian', 'pikeman'):
        guardian = m.name == 'guardian'
        t = np.clip((y-(.14 if guardian else .18))/(.43 if guardian else .48), 0., 1.)
        tilt = .025+.191*(y-.65) if guardian else .038+.165*(y-.715)
        side += tilt*t*t*(3.-2.*t)
    # Keep the trailing skirt tucked behind the moving ferrule.
    if m.name == 'guardian':
        skirt = owner == joints.index('Mantle_C')
        tuck = np.clip((.6-y)/.21, 0., 1.)*np.clip((.069-x)/.15, 0., 1.)
        m.xyz[skirt, 2] -= .34*tuck[skirt]*np.maximum(0., z[skirt]-.083)
    # Lean the heavier heads forward for temple clearance during windup.
    forward = {'inquisitor': .39, 'zealot': .084}.get(m.name, 0.)*(y-.52)
    weapon = np.isin(owner, [joints.index(b) for b in joints
                             if b in ('Pennon_C', 'Grip_L', 'Grip_R', joints[pole])])
    m.xyz[weapon, 2] += side[weapon]
    m.xyz[weapon, 0] += forward[weapon]
    for hand in ('L', 'R'):
        elbow = m.bones['Forearm_'+hand]
        shoulder = m.bones['Support_'+hand]
        wrist = m.bones['Grip_'+hand]
        upper = owner == joints.index('Support_'+hand)
        arm = owner == joints.index('Forearm_'+hand)
        shoulder_t = (m.xyz-shoulder)@(elbow-shoulder)/np.sum((elbow-shoulder)**2)
        bend = shift*(.69 if hand == 'R' else .26)
        m.xyz[upper, 2] += bend*np.clip(shoulder_t[upper], 0., 1.)
        t = np.clip((m.xyz-elbow)@(wrist-elbow)/(.83*np.sum((wrist-elbow)**2)), 0., 1.)
        m.xyz[arm, 0] += (forward*t)[arm]
        m.xyz[arm, 2] += (bend+(side-bend)*t)[arm]
        # Follow the gripping hand at the cuff while preserving elbow motion.
        m.joints[arm, 1] = joints.index('Grip_'+hand)
        u = np.clip((t[arm]-.10)/.77, 0., 1.)
        m.weights[arm, 0] = 1-u
        m.weights[arm, 1] = u
