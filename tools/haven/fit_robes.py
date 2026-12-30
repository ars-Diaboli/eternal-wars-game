"""Close co-moving costume and neck gaps on the finished combat and guard skins."""
import numpy as np


NAMES = {'enchantress', 'sorcerer', 'flesh-golem'}


def _ramp(x, lo, hi):
    u = np.clip((x-lo)/(hi-lo), 0., 1.)
    return u*u*(3.-2.*u)


def fit(m):
    names = list(m.bones)
    parent = m.joints[:, 0]
    x, y, z = m.xyz.copy().T
    if m.name == 'enchantress':
        # The boot shaft ends below the knee. Tuck its top ring inside the
        # gown and let the knee follow the train while the sole keeps its plant.
        shin = np.isin(parent, [names.index('Shin_L'), names.index('Shin_R')])
        cuff = shin & (y > .15)
        m.xyz[cuff, 0] += np.where(z[cuff] < 0, -.052, .114)
        m.xyz[cuff, 1] += .131
        m.joints[cuff, 1] = names.index('Mantle_C')
        m.weights[cuff, :2] = .25, .75
        # Give the advancing knee space inside the front pleats.
        skirt = parent == names.index('Mantle_C')
        m.xyz[:, 0] += skirt*.058*_ramp(x, -.118, .11)*_ramp(y, .55, .094)
    elif m.name == 'sorcerer':
        # Take in the robe locally under the right arm. Carry the wrist
        # outward with its cuff, tapering the adjustment to zero at the elbow.
        robe = parent == names.index('Mantle_C')
        m.xyz[:, 2] -= .063*robe*_ramp(z, .125, .262)*np.exp(-((y-.473)/.182)**2)
        arm = np.isin(parent, [names.index('Forearm_R'), names.index('Grip_R')])
        m.xyz[:, 2] += .065*arm*_ramp(y, .713, .51)
    elif m.name == 'flesh-golem':
        # Round the projecting nape into the shoulder mass, leaving the
        # collarbone and frontal neck tendons in place.
        back = (parent == names.index('Spine_C'))*_ramp(y, .81, .96)
        m.xyz[:, 0] += back*.65*np.maximum(-x, 0.)
        m.xyz[:, 1] -= back*.038*_ramp(-x, .0, .145)
