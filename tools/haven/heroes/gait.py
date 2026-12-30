"""Fit an in-place, two-tile running stride to each mounted hero's actual legs."""
from math import tau

import numpy as np


def articulate(m):
    """Split fused shin/foot bones before reduction. Preserve existing ankles."""
    from skin import FUR
    parents = {parent for _, parent, _ in m.joints}
    for i, (_, parent, _) in enumerate(tuple(m.joints)):
        if i in parents or parent is None:
            continue
        hip = m.joints[parent][0]
        if not hip.startswith(('Foreleg_', 'Haunch_')) or hip.endswith('_hero'):
            continue
        ids = np.flatnonzero(m.bones[:, 0] == i)
        pts = m.xyz[ids]*m.metres
        y = pts[:, 1]
        ground = y.min()
        # A lifted equine forehoof is sculpted pointing almost straight down.
        # Its fetlock is above and a little behind the end of the pastern.
        offset = .135 if m.name.startswith('swamp-bestiary-magic') else .088
        height = ground + (.095 if ground > .04 else offset)
        band = pts[np.abs(y-height) < .024]
        pivot = .5*(band.max(axis=0)+band.min(axis=0))
        pivot[1] = height
        raised = ground > .04
        if raised:
            # A folded hoof has a nearly vertical sole in the sculpt. Its
            # heel sits as high as the joint, but must rotate with the toe.
            pivot[0] += .012
        side = hip[-1]
        suffix = 'rear' if hip.startswith('Haunch') else 'front'
        toe = len(m.joints)
        m.joints.append((f'Toe_{side}_{suffix}', i, pivot/m.metres))
        # Smooth weights across the ankle, keeping heel, claws and toe together.
        width = .061
        f = np.clip(.5+(height-y)/(2*width), 0, 1)
        f = f*f*(3-2*f)
        if raised:
            shell = np.array([m.finish[j][0] != FUR for j in ids])
            f[shell & (y < ground+.125)] = 1.
        rows = ids[f > 0]
        f = f[f > 0]
        m.bones[rows, 0] = np.where(f >= .5, toe, i)
        m.bones[rows, 1] = np.where(f >= .5, i, toe)
        m.weights[rows, 0] = np.maximum(f, 1-f)
        m.weights[rows, 1] = np.minimum(f, 1-f)


def _rotation(angle, axis=2):
    q = np.zeros((len(angle), 4))
    q[:, axis] = np.sin(angle * .5)
    q[:, 3] = np.cos(angle * .5)
    return q


def _support(points, angle):
    """Height of the bottom of the hoof or paw relative to its pivot."""
    return (np.outer(np.sin(angle), points[:, 0]) +
            np.outer(np.cos(angle), points[:, 1])).min(axis=1)


def _leg(tracks, joints, feet, hip, phase, rise, height, wide):
    # Follow the links, including the mirrored rear hock names on the swamp rigs.
    links = [hip]
    while children := [k for k, (p, _) in joints.items() if p == links[-1]]:
        child, = children
        links.append(child)
    upper, lower, ankle = links
    a, b, c = (joints[k][1][:2] for k in links)
    points = feet[ankle][:, :2]
    u, v = b-a, c-b
    r, s = np.linalg.norm(u), np.linalg.norm(v)
    bind1, bind2 = np.arctan2([u[0], v[0]], [-u[1], -v[1]])
    # Raptors, dragon hind legs and horse forelegs flex forward. Respect
    # the sculpted bend of the gorgon's exceptionally short leading joint.
    raised = points[:, 1].min() > .04
    forward = (hip.startswith('Thigh') or
               (hip.startswith('Haunch') and 'Train_R_tip' in joints) or
               (hip.startswith('Foreleg') and ('Rein_C' in joints or raised)) or
               (bind2 < -.4 and s < .16))
    sign = 1 if forward else -1

    # Sweep back exactly two metres per cycle through stance, decelerate
    # smoothly at lift-off and swing forward to catch the ground again.
    phase = np.arctan2(np.sin(phase), np.cos(phase))
    d = abs(phase)
    stance = min(.63, 1.33*(r+s))
    # Owlbears and dragons need a wider stance and a shorter follow-through
    # to clear the long hind claws as the forefoot passes them.
    spread = (-1 if hip.startswith('Haunch') else 1)*(.18 if wide else .061)
    peak = (1.28 if wide else 1.49)*stance
    ease = np.maximum(0., d-stance)
    arc = d - .5*ease**2/(peak-stance)
    arc = np.where(d < peak, arc,
                   .5*(peak+stance)*np.cos((d-peak)*np.pi/(2*(np.pi-peak))))
    dx = spread - np.sign(phase)*arc/np.pi
    # Unload the heel before deceleration. Leave two millimetres for
    # interpolated keys and variation among the simplified meshes.
    # The short gorgon stride and long claws need to start lifting before
    # the return stroke, otherwise they drag across the last part of stance.
    short = height < .06
    toe_off = (.32 if wide or short else .54)*stance
    swing = np.sin(np.pi*.5*np.maximum(0., d-toe_off)/(np.pi-toe_off))**(1.52 if short else 1.73)
    lift = .002+height*swing
    foot_angle = -.26*swing*np.sin(phase)
    if raised:
        foot_angle += 1.60-1.20*swing
    dy = a[1]+rise-lift+_support(points-c, foot_angle)

    # Smooth the angular velocity near maximum extension.
    bend = np.arccos(np.clip((dx*dx+dy*dy-r*r-s*s)/(2*r*s), -1, 1))
    bend = sign*np.clip(bend, .31, 2.15)
    bend = .72*bend + .14*(np.r_[bend[-2],bend[:-1]] + np.r_[bend[1:],bend[1]])
    first = np.arctan2(dx, dy) + np.arctan2(s*np.sin(bend), r+s*np.cos(bend))
    second = first-bend
    tracks[upper, 'rotation'] = _rotation(first-bind1)
    tracks[lower, 'rotation'] = _rotation(second-bind2-first+bind1)
    tracks[ankle, 'rotation'] = _rotation(foot_angle-second+bind2)


def move(slug, joints, times, feet):
    """Return local rotations and translation deltas for a seamless stride."""
    t = tau*np.asarray(times)
    raptor = 'Thigh_L' in joints
    dragon = slug.startswith('dragon-utopia')
    heavy = dragon or slug.startswith(('swamp-bestiary', 'stronghold-magic',
                                       'conflux-magic-male', 'academy-might', 'inferno-magic'))
    lift = .115 if raptor else .073 if heavy else .099
    if slug.startswith('swamp-bestiary-might'):
        lift = .056
    bounce = .022 if raptor else .012 if heavy else .019
    rise = -.041 - bounce*np.cos(2*t)
    wide = slug.startswith('swamp-bestiary-magic') or dragon
    sway = (.011 if raptor or dragon else .007)*np.cos(t)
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
        _leg(tracks, joints, feet, hip, phase, rise, lift, wide)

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
