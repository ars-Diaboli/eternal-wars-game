"""Mounted casting gesture in bind-local space (+X towards the other army)."""
import numpy as np


def cast(slug, joints, times):
    """Raise the standard, drive the spell forward and let the cloth settle last."""
    tracks = {}

    def pose(bone, pitch, yaw=0., roll=0.):
        # Compose Z (bend/raise), Y (turn), X (open the arm). Bind axes are
        # parallel. Each angle is relative to the moving parent, in degrees.
        if bone not in joints:
            raise ValueError(f'{slug}: missing cast joint {bone}')
        a, b, c = np.deg2rad(np.broadcast_arrays(roll, yaw, pitch)) / 2
        x, y, z = np.sin([a, b, c])
        u, v, w = np.cos([a, b, c])
        tracks[bone, 'rotation'] = np.column_stack((
            x*v*w-u*y*z, u*y*w+x*v*z, u*v*z-x*y*w, u*v*w+x*y*z))

    def pulse(start, peak, end):
        # Half cosines on either side give a continuous velocity at the
        # reversal. Both ends of the clip return to the exact bind pose.
        phase = np.minimum((times-start)/(peak-start), (end-times)/(end-peak))
        return .5-.5*np.cos(np.pi*np.clip(phase, 0, 1))

    # Mages gather the spell in the open hand. Armoured riders put a little
    # more weight behind the spear and keep their free elbow lower.
    mage = '-magic-' in slug
    gather = pulse(0, .265, .45)
    reach = pulse(.26, .45, .90)
    recover = pulse(.50, .72, 1)
    lean = 5*gather - (8 if mage else 10)*reach + 2*recover
    turn = 4*gather - 5*reach
    pose('Rider_C_hero', lean, turn)
    # The torso pivots at the saddle. Keep the legs in the stirrups by
    # applying the exact inverse rotation in each hip's local frame.
    torso = tracks['Rider_C_hero', 'rotation']
    for side in 'LR':
        tracks[f'Thigh_{side}_hero', 'rotation'] = torso * [-1, -1, -1, 1]
    pose('Skull_C_hero', 6*pulse(.015,.20,.36)-5*pulse(.25,.39,.61)-.6*lean, -turn)

    # The entire shaft and gripping fingers are children of the same wrist.
    # Aim the shaft in world space while the elbow opens below it. Lift away
    # from the mount before swinging the finial through the release.
    wrist = joints['Pennon_C_hero'][0]
    elbow = joints[wrist][0]
    shoulder = joints[elbow][0]
    raise_arm = 37*gather + 52*reach + 7*recover
    extend = -26*gather - 63*reach - 8*recover
    aim = 8*gather - (31 if mage else 37)*reach + 4*recover
    pose(shoulder, raise_arm, 0, 14*gather+16*reach)
    pose(elbow, extend, 0, -6*gather-8*reach)
    pose(wrist, aim-lean-raise_arm-extend, 0, -6*gather-4*reach)

    palm = pulse(.035, .29, .72)
    send = pulse(.31, .49, .88)
    power = 1 if mage else .77
    pose('UpperArm_R_hero', power*(18*palm+40*send), 0, -13*palm-6*send)
    pose('Forearm_R_hero', power*(64*palm+13*send), 0, 8*palm)
    pose('Wrist_R_hero', 18*palm+26*send, -9*send, 12*palm)

    sweep = pulse(.31,.53,.80)
    ripple = pulse(.54,.77,1)
    pose('Pennon_C_hero', -5*gather+10*sweep-5*ripple, 12*gather-23*sweep+13*ripple)
    if 'Mantle_C_hero' in joints:
        pose('Mantle_C_hero', -6*gather-10*sweep+3*ripple, 5*sweep, 3*ripple)
    return tracks
