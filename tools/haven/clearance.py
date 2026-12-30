"""Fit loose cloth, armour and collars around the finished, animated anatomy."""
import numpy as np


def hems(name, p, bones, joints, weights, uv):
    names = list(bones)
    hem = names.index('Mantle_C')
    panel = (joints[:, 0] == hem) & (p[:, 1] < .636)
    x, y, z = p[panel].T
    # The rest pose has the left knee ahead and the right knee behind.
    # Gradually transfer the mantle to each advancing thigh, keeping the
    # waist and the trailing folds attached to the original mantle bone.
    fall = np.interp(y, [.1, .32, .43, .55, .636], [.74, .85, .95, .63, 0.])
    front = np.clip((x + .06)/.15, 0, 1)
    lateral = np.clip(abs(z)/.042, 0., 1.)
    swing = fall * lateral * (.19 + .62 * front)
    if name == 'pikeman':
        # The short hauberk travels with the knees as they rise.
        swing += .23 * fall * lateral * front
    joints[panel, 1] = np.where(z > 0, names.index('Thigh_R'), names.index('Thigh_L'))
    weights[panel, 0] = 1 - swing
    weights[panel, 1] = swing

    # Leave room for the second layer. The front of the hauberk underneath
    # the split tabard lies especially close to the left-hand cloth panel.
    mail = np.isin(np.abs(uv[panel, 0]) % 32, (1, 5)) if name in ('marksman', 'pikeman') else False
    inset = (.018 if name == 'pikeman' else .035) * mail * np.clip(x/.064, 0, 1)
    clearance = .045
    if name == 'priest':
        clearance += .037 * np.clip(-z/.08, 0, 1)
    elif name == 'pikeman':
        clearance += .013
    p[panel, 0] += front * np.interp(y, [.1, .32, .636], [.81, 1., 0.]) * (clearance - inset)
    p[panel, 2] *= 1 + (.145 - .14 * front * mail) * fall
    if name == 'pikeman':
        # Tuck the upper mail ridges underneath both pleats below the belt.
        taper = 1. - .27 * mail * np.clip((y - .49)/.09, 0., 1.)
        p[panel, 0] *= taper
        p[panel, 2] *= taper

    # Keep the covered portion of the thigh within the trouser silhouette.
    for side in ('L', 'R'):
        joint = 'Thigh_' + side
        hip = bones[joint]
        shaft = bones['Shin_' + side] - hip
        leg = (joints[:, 0] == names.index(joint))
        local = p[leg] - hip
        amount = np.clip(local @ shaft / (shaft @ shaft), 0., 1.)
        taper = np.interp(amount, [0., .4, .75, .91], [.40, .32, .10, 0.])
        p[leg] -= taper[:, None] * (local - amount[:, None] * shaft)


def collars(name, p, bones, joints, uv, color):
    names = list(bones)
    owner = joints[:, 0]
    finish = np.abs(uv[:, 0]) % 32
    if name == 'dire-wolf':
        # Keep the whole inlaid band on the neck joint. Tilt the lower edge
        # back towards the brisket so the mandible can swing past it.
        collar = (owner == names.index('Bite_C')) & (finish == 13)
        x, y, z = (p[collar] - (.377, .845, 0.)).T
        angle = np.deg2rad(30)
        c, s = np.cos(angle), np.sin(angle)
        p[collar, 0] = .273 + c*x + s*y
        p[collar, 1] = .786 - s*x + c*y
        p[collar, 2] = 1.16*z
    elif name in ('pegasus', 'silver-pegasus'):
        # Shorten the tall cuirass from the waist up. Let the pauldrons
        # follow it while keeping both grips, the reins and the lance fixed.
        rider = owner == names.index('Rider_C')
        neck = rider & (finish == 7)
        plate = rider & ~neck
        arms = np.isin(owner, [names.index('Arm_L'), names.index('Arm_R')])
        p[plate, 1] -= .192*np.maximum(p[plate, 1] - .860, 0.)
        near = np.clip((.232 - np.abs(p[arms, 2]))/.040, 0., 1.)
        p[arms, 1] -= .044*near*np.clip((p[arms, 1] - 1.020)/.150, 0., 1.)

        # Taper the leather neck above the new rim and seat the chin just
        # ahead of it. Leave the skull pivot and all motion tracks intact.
        top = np.clip((p[neck, 1] - 1.127)/.074, 0., 1.)
        p[neck, 1] += .035*top - .057
        axis = bones['Skull_C'][0]
        p[neck, 0] = axis + .82*(p[neck, 0] - axis) + .008*top
        p[neck, 2] *= .76
        # This lining was in full shadow inside the high plate.
        color[neck, :3] += (.035, .017, .009)
        p[owner == names.index('Skull_C')] += (.008, .008, 0.)
