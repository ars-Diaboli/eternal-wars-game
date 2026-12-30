"""Keep the Royal Griffin's lifted wrist and the Mammoth's head clear during attacks."""

import numpy as np


NAMES = {'royal-griffin', 'mammoth'}


def fit(m):
    joints = list(m.bones)
    owner = m.joints[:, 0]

    if m.name == 'royal-griffin':
        # The raised digits were folded back towards the beak. Turn the
        # whole claw around its wrist so it presents the hooks at contact.
        claw = owner == joints.index('Toe_R')
        pivot = m.bones['Toe_R'][:2]
        x, y = (m.xyz[claw, :2]-pivot).T
        c, s = np.cos(1.48), np.sin(1.48)
        m.xyz[claw, :2] = pivot + np.column_stack((c*x+s*y, c*y-s*x))
        arm = owner == joints.index('Talon_R')
        end = np.clip((m.xyz[arm, 0]-.21)/.19, 0., 1.)
        m.xyz[arm, 2] += .052*end
        m.xyz[claw, 2] += .052
        return

    if m.name != 'mammoth':
        return

    # The short neck and heavy head move as one. Share their bend with
    # the withers so the nape stays covered and the ivory clears the feet.
    def support(mask, amount):
        m.joints[mask, 1] = joints.index('Body_C')
        m.weights[mask, 0] = 1.-amount
        m.weights[mask, 1] = amount

    head = owner == joints.index('Ram_C')
    tusks = np.isin(owner, [joints.index('Tusk_L'), joints.index('Tusk_R')])
    trunk = np.isin(owner, [joints.index('Trunk_C'), joints.index('TrunkTip_C')])
    x, y, _ = m.xyz.T
    support(owner == joints.index('Neck_C'), .68)
    support(head, .84-.17*np.clip((x[head]-.4)/.42, 0., 1.))
    support(tusks, .78)

    # Blend back to the tip through the body to keep two skin influences
    # throughout the curl, including on the adventure guard.
    tip = joints.index('TrunkTip_C')
    u = np.where(owner[trunk] == tip, 1., m.weights[trunk, 1])
    m.joints[trunk, 0] = np.where(u > .5, tip, joints.index('Trunk_C'))
    support(trunk, 1.-np.abs(2.*u-1.)*.3)
    # Raise the low turn of the curl just enough to clear the rest plane
    # even at the deepest point of the downward swing.
    m.xyz[trunk, 1] += .034*np.clip((.46-y[trunk])/.25, 0., 1.)
    front = head | trunk | tusks
    m.xyz[front, 0] += .11*np.clip((x[front]-.38)/.23, 0., 1.)
