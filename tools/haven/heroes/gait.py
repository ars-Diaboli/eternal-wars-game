"""Fit an in-place, two-tile running stride to each mounted hero's actual legs."""
from math import tau

import numpy as np


def _rotation(angle, axis=2):
    q = np.zeros((len(angle), 4))
    q[:, axis] = np.sin(angle * .5)
    q[:, 3] = np.cos(angle * .5)
    return q


def _support(points, angle):
    """Height of the bottom of the hoof or paw relative to its pivot."""
    return (np.outer(np.sin(angle), points[:, 0]) +
            np.outer(np.cos(angle), points[:, 1])).min(axis=1)


def _leg(tracks, joints, feet, hip, phase, rise, height, spread, max_bend):
    # Follow the links, including the mirrored rear hock names on the swamp rigs.
    links = [hip]
    while children := [k for k, (p, _) in joints.items() if p == links[-1]]:
        child, = children
        links.append(child)
    upper, lower, *ankle = links
    a, b = joints[upper][1][:2], joints[lower][1][:2]
    points = feet[links[-1]][:, :2]
    ground = points[:, 1].min()
    sole = points[points[:, 1] < ground + .013, 0]
    c = joints[ankle[0]][1][:2] if ankle else np.array([.5*(sole.min()+sole.max()), ground])
    u, v = b-a, c-b
    r, s = np.linalg.norm(u), np.linalg.norm(v)
    bind1, bind2 = np.arctan2([u[0], v[0]], [-u[1], -v[1]])
    # Use the sculpted flexion on strongly bent legs. In near-straight poses
    # the front knee folds forward and the hind hock trails behind the hip.
    sign = 1 if hip.startswith(('Foreleg', 'Thigh')) else -1
    if abs(bind1-bind2) > .16:
        sign = np.sign(bind1-bind2)

    # Near contact the foot sweeps backwards at ~2 m per cycle. The return
    # arc clears the ground, with the toe trailing then turning up to land.
    swing = np.maximum(0., (.72-np.cos(phase))/1.72)
    lift = height*swing**1.25
    reach = min(.318, .47*(r+s))
    dx = spread - reach*np.sin(phase)
    foot_angle = -.35*swing*np.sin(phase)
    if ankle:
        # A separate ankle lets us plant the entire sole, even on long claws.
        height_at_tip = lift - _support(points-c, foot_angle)
    else:
        height_at_tip = lift

    def pose(bend):
        # Angles are measured from down towards +X. Keep the two links
        # rigid and solve for their combined horizontal reach first.
        offset = np.arctan2(s*np.sin(bend), r+s*np.cos(bend))
        length = np.hypot(r+s*np.cos(bend), s*np.sin(bend))
        theta = np.arcsin(np.clip(dx/length, -.99, .99)) + offset
        return theta, theta-bend

    # The toe on two-link rigs is rigidly part of the shin. Account for
    # rolling across its actual contact patch as the knee bends. In particular
    # the horses have one raised, tilted hoof in their idle pose.
    lo, hi = np.full_like(phase, .21), np.full_like(phase, max_bend)
    for _ in range(11):
        mid = (lo+hi)*.5
        first, second = pose(sign*mid)
        if not ankle:
            height_at_tip = lift - _support(points-c, second-bind2)
        short = a[1]+rise-r*np.cos(first)-s*np.cos(second) > height_at_tip
        lo, hi = np.where(short, lo, mid), np.where(short, mid, hi)
    # Ease the extension around the limit of reach and around hard heel/toe
    # changes on broad paws. Sample across the seam of the closed loop.
    bend = sign*(lo+hi)*.5
    first, second = pose(.56*bend + .22*(np.r_[bend[-2],bend[:-1]] + np.r_[bend[1:],bend[1]]))
    tracks[upper, 'rotation'] = _rotation(first-bind1)
    tracks[lower, 'rotation'] = _rotation(second-bind2-first+bind1)
    if ankle:
        tracks[ankle[0], 'rotation'] = _rotation(foot_angle-second+bind2)


def move(slug, joints, times, feet):
    """Return local rotations and translation deltas for a seamless stride."""
    t = tau*np.asarray(times)
    raptor = 'Thigh_L' in joints
    dragon = slug.startswith('dragon-utopia')
    heavy = dragon or slug.startswith(('swamp-bestiary', 'stronghold-magic',
                                       'conflux-magic-male', 'academy-might', 'inferno-magic'))
    lift = .115 if raptor else .073 if heavy else .099
    bounce = .022 if raptor else .012 if heavy else .019
    # Short-legged gorgons have limited room under their bellies. The wolf's
    # long rigid forepaws need a shallower bend to avoid folding onto the heel.
    rise = (-.01 if slug.startswith('swamp-bestiary-might') else -.036) - bounce*np.cos(2*t)
    max_bend = 1.65 if slug.startswith('stronghold-might') else 2.15
    sway = (.025 if raptor or dragon else .013)*np.cos(t)
    tracks = {('Body_C', 'translation'): np.column_stack((0*t, rise, sway))}
    for hip in joints:
        if not hip.startswith(('Thigh_', 'Haunch_', 'Foreleg_')) or hip.endswith('_hero'):
            continue
        # Trot in diagonal pairs. The heavy beasts load each hind leg a
        # little earlier, with a more pronounced roll in the dragon's gait.
        rear = hip.startswith('Haunch')
        phase = t + (np.pi if hip.endswith('_L') != rear else 0)
        if rear:
            phase += .61 if dragon else .33 if heavy else .09
        spread = .055 if raptor else -.033 if rear else .044
        _leg(tracks, joints, feet, hip, phase, rise, lift, spread, max_bend)

    def turn(name, angle, axis=2):
        if name in joints:
            tracks[name, 'rotation'] = _rotation(angle, axis)

    # Neck and rider absorb the landings. The wrist counters the rider's
    # forward lean so the pole stays clear of the head and the mount's ears.
    nod = np.sin(2*t-.55)
    for neck in ('Ram_C', 'Bite_C', 'Neck_C'):
        turn(neck, (.034 if heavy else .058)*nod)
    for head in ('Skull_C', 'Rein_C'):
        turn(head, -.037*np.sin(2*t-.98))
    for tail in ('Tail_C', 'Tail_C_base'):
        turn(tail, .17*np.sin(t-.73), 1)
    turn('Train_R_tip', .24*np.sin(t-1.42), 1)
    turn('Arm_L', .25*np.sin(t))
    turn('Arm_R', -.25*np.sin(t))
    turn('Rider_C_hero', -.052+.035*nod)
    turn('Skull_C_hero', .036-.028*np.sin(2*t-.94))
    turn('Wrist_L_hero', .044-.026*np.sin(2*t-.69))
    turn('Mantle_C_hero', -.12-.065*np.sin(2*t-1.05))
    turn('Pennon_C_hero', .155*np.sin(3*t)+.06*np.sin(5*t-.25), 1)
    return tracks
