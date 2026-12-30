"""Portrait silhouettes for Inferno and Dungeon in fitted rig coordinates."""

import numpy as np


NAMES = set("""
familiar horned-demon horned-overseer hell-hound tormentor lacerator succubus-mistress
pit-fiend pit-lord juggernaut ravager troglodyte scout minotaur minotaur-guard
shadow-mistress shadow-matriarch manticore scorpicore spectator beholder
shadow-horror shadow-reaper imp succubus hell-charger nightmare arch-devil
deep-troglodyte stalker
""".split())


def ramp(x, low, high):
    t = np.clip((x-low)/(high-low), 0., 1.)
    return t*t*(3.-2.*t)


def polearm(m, part, bone, angle):
    # Rotate the entire haft about the hand. Carry the grips rigidly with
    # the haft and feather the wrist change out towards each elbow.
    p = m.xyz
    centre = m.bones[bone]
    y, z = (p-centre).T[1:]
    if bone == 'Polearm_C':
        follow = part('Grip', 'Polearm') | part('Forearm')
        bend = np.where(part('Forearm'), ramp(p[:, 0], .16, .33), 1.)
    else:
        follow = part('Pike', 'Elbow_R')
        bend = np.where(part('Elbow_R'), ramp(p[:, 0], .24, .35), 1.)
        p[follow, 0] += .067*bend[follow]
    c, s = np.cos(angle*bend[follow]), np.sin(angle*bend[follow])
    p[follow, 1] = centre[1] + y[follow]*c - z[follow]*s
    p[follow, 2] = centre[2] + z[follow]*c + y[follow]*s


def cleaver(m, blade):
    # Move the quillons towards the fist and cant the blade out from
    # the shin. The added length keeps the point on its original plane.
    pivot = m.bones['Cleaver_C']
    x, y, z = (m.xyz[blade]-pivot).T
    reach = np.maximum(0., -y)
    taper = ramp(reach, .14, .37)
    x -= .37*taper*(x-.087*reach)
    y += .055*ramp(reach, .06, .17)*(1.-reach/.74)
    z += .46*reach
    x += .23*reach
    target = pivot + np.column_stack((x, y, z))
    # Leave more clearance between the guard's nearly coplanar edge bevels.
    if m.guard:
        target = m.xyz[blade] + .8*(target-m.xyz[blade])
    m.xyz[blade] = target
    m.color[blade, :3] *= (1.+.42*taper[:, None])


def brute(m, part, finish):
    p = m.xyz
    # Tuck the low, flat pelvis ring between the femurs. Retain the
    # original waist seam where the two spine weights meet.
    pelvis = part('Body')
    x, y, z = p[pelvis].T
    tuck = ramp(y, .54, .41)
    y += tuck*(.047 + .043*ramp(abs(z), .115, .0))
    x -= .45*tuck*(x+.035)
    z *= 1.-.23*tuck
    p[pelvis] = np.column_stack((x, y, z))
    if m.name == 'juggernaut':
        # Recess the lone coal spike into the ridge of the back.
        spike = part('Spine') & (finish == 1) & (p[:, 0] < -.11)
        p[spike, 0] += .11*ramp(p[spike, 0], -.11, -.30)
    elif m.name == 'ravager':
        fist = part('Fist') & (p[:, 1] < .79)
        fire = fist & (finish == 2)
        m.color[fire, :3] += (.58, .168, .009)
        m.color[fist & (finish == 14), :3] *= (2.1, 1.65, 1.5)
        # Thin hot veins where the knuckle plates join the darker glove.
        cracks = fist & (finish == 10)
        m.color[cracks, :3] += (.18, .023, .004)
    else:
        sleeve = part('Fist')
        x, y, z = p[sleeve].T
        shoulder = ramp(y, .64, .89)
        p[sleeve, 2] *= 1.-.092*shoulder
        p[sleeve, 0] += shoulder*.029
        p[sleeve, 1] -= shoulder*.026


def stalker(m, part, finish):
    x, y, z = m.xyz.T
    # Keep the feet planted. Let the brow lead the hunched shoulders
    # and break the repeated arcs of the long, hooked talons.
    if m.name == 'tormentor':
        stoop = ramp(y, .28, .96)
        y -= stoop*(.069+.085*ramp(x, -.12, .39))
        x += .061*stoop
        claws = part('Elbow') & (finish == 7) & (y < .48)
        curl = ramp(y[claws], .47, .24)
        x[claws] -= .061*curl
        y[claws] += .064*curl*np.sin(21*abs(z[claws])+.31)
    else:
        horns = part('Skull', 'UpperArm', 'Spine') & np.isin(finish, (2, 7))
        sweep = ramp(y[horns], .96, 1.14)*ramp(x[horns], .31, .12)
        x[horns] -= .145*sweep
        y[horns] += .086*sweep
        m.color[horns, :3] *= (1.1, .47, .38)


def neckline(m, part, finish):
    x, y, z = m.xyz.T
    if m.name == 'scout':
        wrap = part('Spine') & (finish != 10)
        y[wrap] -= .066*ramp(y[wrap], .81, 1.06)
        z[wrap] *= 1.-.17*ramp(y[wrap], .78, .97)
        m.color[wrap, :3] *= 1.28
    else:
        # Lower the skin underneath the cuirass together with the armour
        # to keep the shoulders seated, then ease up into the original jaw.
        neck = part('Spine') & (finish == 10)
        chest = part('Spine')
        throat = ramp(y[neck], .95, 1.012)
        cut = .043 if m.name == 'shadow-matriarch' else .051
        drop = cut*ramp(y, .85, 1.015)*ramp(x, -.115, .01)
        drop[neck] *= ramp(y[neck], 1.064, 1.003)
        y[chest] -= drop[chest]
        x[neck] -= .22*throat*(x[neck]-.009)
        z[neck] *= 1.-.21*throat
        m.color[neck, :3] += throat[:, None]*(.071, .057, .069)


def sting(m, tail):
    # Extend the overlapping ends of each chitin segment along its own
    # principal axis. Keep the thin spurs and surface cords seated.
    faces = m.faces[tail[m.faces].all(axis=1)]
    labels = np.arange(len(tail))
    while True:
        before = labels.copy()
        np.minimum.at(labels, faces, labels[faces].min(1)[:, None])
        labels = labels[labels]
        if np.array_equal(before, labels):
            break
    ids = np.flatnonzero(tail)
    for k in np.unique(labels[ids]):
        mask = ids[labels[ids] == k]
        if len(mask) < (7 if m.guard else 100):
            continue
        xyz = m.xyz[mask]
        centre = xyz.mean(0)
        axis = np.linalg.eigh(np.cov(xyz.T))[1][:, -1]
        if np.ptp(xyz @ axis) < .105:
            continue
        amount = .22 if m.guard else .10
        m.xyz[mask] += amount*np.outer((xyz-centre) @ axis, axis)


def gaze(m, part, finish):
    x, y, z = m.xyz.T
    if m.name == 'spectator':
        shell = part('Gaze') & (finish != 2)
        t = np.arctan2(z[shell], x[shell]+.025)
        rim = ramp(y[shell], 1.22, .82)*ramp(x[shell], .31, .09)
        flare = 1.+rim*(.083+.058*np.cos(5*t))
        x[shell] *= flare
        z[shell] *= flare
        y[shell] -= rim*(.054+.045*np.cos(5*t))
    else:
        stalk = part('Pulse')
        rise = ramp(y[stalk], 1.21, 1.46)
        y[stalk] += rise*(.124+.069*np.cos(9*z[stalk]))
        z[stalk] *= 1.+.23*rise
        m.color[stalk & (finish == 2), :3] *= 1.65


def apparition(m, part, finish):
    x, y, z = m.xyz.T
    if m.name == 'shadow-horror':
        # Taper the legs into the hanging tendrils, keeping toe height.
        limbs = part('Shin', 'Thigh', 'UpperArm', 'Elbow', 'Sword')
        z[limbs] -= .31*(z[limbs]-.16*np.sign(z[limbs]))*ramp(y[limbs], .67, .24)
        for side in ('L', 'R'):
            shin = part('Shin_'+side)
            anchor = m.bones['Shin_'+side][0]
            x[shin] -= .42*ramp(y[shin], .39, .03)*(x[shin]-anchor)
        streamers = part('Spine') & (finish == 4)
        curl = ramp(y[streamers], .83, .20)
        z[streamers] *= 1.+.37*curl
        x[streamers] += .052*curl*np.sin(y[streamers]*17.)
        m.color[streamers, :3] *= 1.62
    else:
        blades = part('Sword', 'Elbow')
        swing = ramp(y[blades], .76, .27)
        z[blades] *= 1.+.57*swing
        x[blades] += .095*swing
        m.color[blades & (finish == 13), :3] *= 1.55


def imp_wings(m, part, finish):
    # Turn the lower web back under the free digits. Move both sides of
    # each seam together so the folded edge follows the fan in flight.
    wing = part('Wing', 'Forewing')
    x, y, z = m.xyz[wing].T
    edge = ramp(y, .98, .36)
    span = ramp(abs(z), .14, .61)
    scallop = np.exp(-((x+.38)/.136)**2)
    x += .098*edge*span
    y += .119*edge*scallop-.038*ramp(y, 1.18, 1.61)
    z *= 1.-.142*ramp(abs(z), .11, .38)-.22*edge*span
    m.xyz[wing] = np.column_stack((x, y, z))
    m.color[wing & (finish == 9)] *= (.8, .72, .64)


def succubus(m, part, finish):
    face = part('Skull') & (finish == 10)
    x, y, z = m.xyz[face].T
    side = abs(z)
    front = ramp(x, .049, .075)
    # The upper lid slopes up to the temple. Offset the lip corners
    # slightly on one side, with a shallower crease beneath the cheek.
    lid = np.exp(-((side-.017)/.012)**2-((y-1.153-.16*(side-.017))/.0036)**2)
    cheek = np.exp(-((side-.028)/.015)**2-((y-1.132)/.012)**2)
    hollow = np.exp(-((side-.032)/.012)**2-((y-1.113)/.012)**2)
    corner = np.exp(-((side-.015)/.009)**2-((y-1.105)/.012)**2)
    x += front*(.003*cheek-.0015*hollow+.0018*lid-.0015*corner)
    y += front*(.0028+.0016*np.tanh(90*z))*corner
    m.xyz[face] = np.column_stack((x, y, z))
    m.color[face] *= (1.+front*(.19*cheek-.25*hollow-.39*lid))[:, None]
    m.color[part('Skull') & (finish == 2)] *= (1.85, 1.44, 1.24)


def steed(m, part, finish):
    if m.name == 'hell-charger':
        # Draw the existing two heraldic tabs tight around the barrel.
        strap = finish == 3
        x, y, z = m.xyz[strap].T
        axis = .13+.14*(y-.66)
        x = axis+.42*(x-axis)-.022+.16*(y-.66)
        # Seat both ends under the hair and keep the ridge just proud
        # of the curved ribcage in the middle two cross sections.
        inset = np.interp(y, [.527, .616, .749, .838], [.092, .046, .014, .02])
        z -= np.sign(z)*(inset+(.003 if m.guard else 0.))
        m.xyz[strap] = np.column_stack((x, y, z))
        m.color[strap] *= .55
    else:
        skull = part('Skull')
        horn = skull & (finish == 7) & (m.xyz[:, 1] > 1.14)
        edge = ramp(m.normal[horn, 1], .26, .91)
        m.color[horn] += edge[:, None]*(.145, .068, .025)
        mane = part('Neck') & (finish == 4)
        strand = ramp(m.xyz[mane, 1], 1.045, 1.26)*ramp(m.normal[mane, 1], .55, .97)
        m.color[mane] += strand[:, None]*(.106, .022, .004)
        m.color[skull & (finish == 2)] *= 1.63


def reaper(m, part):
    # Cant the scythe forward about the right hand, rotating the fingers
    # with it and blending the turn through the gauntlet.
    pivot = m.bones['Pike_C']
    arm = part('Pike', 'Elbow_R')
    x, y, z = (m.xyz[arm]-pivot).T
    angle = .297*np.where(part('Pike')[arm], 1., ramp(x, -.21, -.012))
    c, s = np.cos(angle), np.sin(angle)
    m.xyz[arm] = pivot + np.column_stack((x*c+y*s, y*c-x*s, z))


def quills(m, part, finish):
    x, y, z = m.xyz.T
    # Tall dorsal spines over the neck, falling away to a finer fringe
    # above the tail. Keep the muzzle and spear at their original reach.
    crest = part('Spine', 'Neck', 'Skull') & (finish == 8)
    fan = crest*ramp(x, .293, .066)*ramp(y, .914, 1.168)
    x -= .143*fan
    y += .136*fan
    z *= 1.+.23*fan
    m.color += fan[:, None]*(.092, .042, .023)


def crossbow(m, part, finish):
    # Shorten the butt behind the sling pivot. The front track and the
    # bolt exit must stay in register with the release pose.
    stock = part('Stock')
    pivot = m.bones['Stock_C']
    x, y, z = (m.xyz[stock]-pivot).T
    trim = .49*ramp(x, .014, -.085)
    m.xyz[stock] = pivot + np.column_stack((x*(1.-trim), y*(1.-trim), z))
    m.color[stock & (finish == 7)] *= (.29, .41, .61)
    m.color[stock & (finish != 7)] *= .52


def fit(m):
    def part(*prefix):
        return np.array([b.startswith(prefix) for b in m.bones])[m.joints[:, 0]]

    finish = np.abs(m.uv[:, 0]) % 32
    x, y, z = m.xyz.T
    if m.name == 'imp':
        imp_wings(m, part, finish)
    elif m.name == 'succubus':
        succubus(m, part, finish)
    elif m.name in ('hell-charger', 'nightmare'):
        steed(m, part, finish)
    elif m.name == 'arch-devil':
        reaper(m, part)
    elif m.name == 'deep-troglodyte':
        quills(m, part, finish)
    elif m.name == 'stalker':
        crossbow(m, part, finish)
    elif m.name == 'familiar':
        polearm(m, part, 'Pike_C', -.32)
    elif m.name in ('horned-demon', 'horned-overseer', 'juggernaut', 'ravager'):
        brute(m, part, finish)
    elif m.name == 'hell-hound':
        cuff = finish == 3
        y[cuff] = .19 + .52*(y[cuff]-.19)
        m.color[cuff, :3] *= .46
    elif m.name in ('tormentor', 'lacerator'):
        stalker(m, part, finish)
    elif m.name == 'succubus-mistress':
        for side, sign in [('L', -1), ('R', 1)]:
            tail = part('Tail_'+side)
            t = ramp(y[tail], .67, .28)
            z[tail] += sign*t*(.26+.066*np.sin(9*x[tail]))
            y[tail] -= (.077+.055*sign)*t
            x[tail] -= (.095-.060*sign)*t
    elif m.name in ('pit-fiend', 'pit-lord'):
        cleaver(m, part('Cleaver'))
    elif m.name == 'troglodyte':
        trunk = part('Spine', 'Neck')
        z[trunk] *= .78
        x[trunk] -= .19*(x[trunk]+.083)*ramp(x[trunk], .17, -.08)
        y[trunk] += .048*ramp(y[trunk], .64, 1.06)
    elif m.name in ('minotaur', 'minotaur-guard'):
        polearm(m, part, 'Polearm_C', -.52)
    elif m.name in ('scout', 'shadow-mistress', 'shadow-matriarch'):
        neckline(m, part, finish)
    elif m.name in ('manticore', 'scorpicore'):
        sting(m, part('Tail', 'Sting'))
    elif m.name in ('spectator', 'beholder'):
        gaze(m, part, finish)
    elif m.name in ('shadow-horror', 'shadow-reaper'):
        apparition(m, part, finish)
