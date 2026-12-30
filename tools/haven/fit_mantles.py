"""Fit the moving folds around the shoulders, under-robe and trousers."""
import numpy as np


NAMES = {'pikeman', 'satyr-warrior', 'druid', 'druid-elder'}


def _tunic(m):
    import clearance

    # Transfer the split skirt and the mail under it to the leading leg.
    # Keep the mail hem tucked inside the linen at the high point of a step.
    clearance.hems(m.name, m.xyz, m.bones, m.joints, m.weights, m.uv)


def _cloak(m):
    names = list(m.bones)
    cape = m.joints[:, 0] == names.index('Mantle_C')
    x, y, z = m.xyz[cape].T
    # The upper folds stay sewn to the collar as the back twists. Leave
    # the lower half free to trail behind the shoulder movement.
    anchor = np.interp(y, [.48, .67, .72], [0., .94, 1.])
    m.joints[cape, 1] = names.index('Spine_C')
    m.weights[cape, 0] = 1. - anchor
    m.weights[cape, 1] = anchor
    elder = m.name == 'druid-elder'
    if not elder:
        # The satyr's leather belt projects farther than either robe. Leave
        # room for it while nesting the collar below the shoulder mantle.
        if m.name == 'satyr-warrior':
            tuck = np.interp(y, [.41, .54, .585, .73, .78], [0., -.06, -.061, .031, .04])
        else:
            tuck = np.interp(y, [.34, .54, .64, .77, .87], [0., -.022, -.017, .013, .02])
        x += tuck * np.clip(-x/.085, 0., 1.)
        z *= 1. - .15 * anchor
        y -= .026 * anchor

    # Separate the inner robe and the outside pleats at the rear.
    drape = np.clip(-x/.11, 0., 1.) * np.clip((.7-y)/.32, 0., 1.)
    depth = {'druid-elder': .075, 'satyr-warrior': .038, 'druid': .021}
    x -= depth[m.name] * drape
    m.xyz[cape] = np.column_stack((x, y, z))
    if m.name != 'satyr-warrior':
        robe = (m.joints[:, 0] == names.index('Body_C')) & (abs(m.uv[:, 0]) % 32 == 0)
        x, y, z = m.xyz[robe].T
        rear = np.clip(-x/.13, 0., 1.) * np.clip((.66-y)/.2, 0., 1.)
        m.xyz[robe, 0] += .046 * rear
        m.xyz[robe, 2] *= 1. - .10 * rear


def fit(m):
    if m.name == 'pikeman':
        _tunic(m)
    else:
        _cloak(m)
