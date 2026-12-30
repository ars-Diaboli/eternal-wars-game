"""Keep the loaded weapon and its grips together on ranged attack poses."""
import numpy as np


NAMES = {'centaur', 'cyclops-king'}


def _archer(m, owner, joint):
    # The string is on the far side of the rider at full draw. Bring its
    # whole plane to the cheek on the drawing side, including the bow hand.
    x, y, _ = m.xyz.copy().T
    bow = (owner == joint['Bow_C']) & (np.abs(m.uv[:, 0]) % 32 != 10)
    grip = np.isin(owner, (joint['Nock_C'], joint['Grip_L']))
    support = np.isin(owner, (joint['Bow_C'], joint['Forearm_L']))
    reach = np.clip((x-.278)/.303, 0., 1.)
    m.xyz += np.where(bow | grip, 1., support*reach)[:, None]*(0., .045, .247)

    # The hand belongs to the nock, but the bracer used to rotate with
    # the upper arm in the opposite direction. Transfer the pull gradually
    # from shoulder to elbow and let the cuff follow the nock rigidly.
    arm = owner == joint['DrawArm_R']
    elbow = np.clip((.929-y[arm])/.142, 0., 1.)
    along = np.clip((x[arm]-.258)/.178, 0., 1.)
    m.xyz[arm, 0] += .033*along
    m.xyz[arm, 1] += .072*elbow*(1.-along) + .045*along
    m.xyz[arm, 2] += .076*elbow + .091*along
    pull = np.maximum(elbow, along)
    m.joints[arm, 1] = joint['Nock_C']
    m.weights[arm, 0] = 1.-pull
    m.weights[arm, 1] = pull


def _thrower(m, owner, joint):
    # Keep a generous clearance around the crown throughout the windup.
    # Both hands share the boulder's rotation. Reposition their padding
    # points with its surface, keeping the fingers at their original size.
    rock = (owner == joint['Throw_C']) & (np.abs(m.uv[:, 0]) % 32 == 14)
    origin = np.array([.424, .755, .116])
    carry = np.array([.486, .535, .108])
    size = .71
    m.xyz[rock] = carry + size*(m.xyz[rock]-origin)
    for side, contact in [('L', (.298, .812, -.133)), ('R', (.446, .658, .318))]:
        shift = carry-origin+(size-1.)*(np.array(contact)-origin)
        forearm = owner == joint['Forearm_'+side]
        hand = owner == joint['Grip_'+side]
        arm = (owner == joint['Throw_C']) & ~rock & ((m.xyz[:, 2] > 0) == (side == 'R'))
        elbow = np.clip((.94-m.xyz[arm, 1])/.24, 0., 1.)
        m.xyz[arm] += elbow[:, None]*shift*.55
        reach = np.clip((m.xyz[forearm, 0]-.10)/.24, 0., 1.)
        m.xyz[forearm] += (.55 + .45*reach[:, None])*shift
        m.xyz[hand] += shift


def fit(m):
    joint = {name: i for i, name in enumerate(m.bones)}
    owner = m.joints[np.arange(len(m.joints)), m.weights.argmax(axis=1)]
    if m.name == 'centaur':
        _archer(m, owner, joint)
    elif m.name == 'cyclops-king':
        _thrower(m, owner, joint)
