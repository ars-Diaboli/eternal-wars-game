"""Light, currents and silhouette of the Conflux portraits in fitted rig space."""
import numpy as np

from physique import bell, ramp


NAMES = set("""wisp worldwatcher psychic-elemental air-spirit storm-elemental water-spirit ice-elemental
    earth-spirit earth-elemental fire-spirit fire-elemental magic-elemental
    void-elemental energy-elemental""".split())


def _parts(m):
    """Bounds of individual curls, pleats and incandescent filaments.

    Neither the draft nor the reduced guard retains the original vertex order.
    Propagate the lowest vertex number across each connected surface.
    """
    group = np.arange(len(m.xyz))
    while True:
        root = group[m.faces].min(axis=1)
        updated = group.copy()
        for edge in m.faces.T:
            np.minimum.at(updated, edge, root)
        if np.array_equal(group, updated):
            break
        group = updated[updated]
    _, idx = np.unique(group, return_inverse=True)
    lo = np.full((idx.max()+1, 3), np.inf)
    hi = -lo
    np.minimum.at(lo, idx, m.xyz)
    np.maximum.at(hi, idx, m.xyz)
    return (lo+hi)[idx]*.5, (hi-lo)[idx]


def _wisp(m, finish):
    # The pearlescent globe sits under the fine gold orbit threads. Keep the
    # high exposure on the threads and a pin of light on the forward pole.
    delta = m.xyz-m.bones['Spine_C']
    x, y, z = delta.T
    _, extent = _parts(m)
    shell = (extent.min(axis=1) > .41) & (finish == 2)
    spark = np.exp(-((y+.015)**2+z*z)/.006)*ramp(x, .12, .23)
    tide = .5+.5*np.cos(34*y+17*z+2*np.sin(21*x+14*z))
    shade = .086+.15*tide**2+.65*spark
    m.color[shell] *= shade[shell,None]*[1., .91, 1.12]
    m.color[(finish == 2) & ~shell] *= [.79, .64, .48]


def _worldwatcher(m, finish):
    # Turn the white orbital trails above and below the eye. Both beads
    # follow their own arcs, preserving the radius around the rotating core.
    for bone, angle in (('Train_C', .49), ('Neck_C', -.36)):
        ring = m.joints[:,0] == list(m.bones).index(bone)
        trail = ring & (finish == 2)
        pivot = m.bones[bone]
        x, y, z = (m.xyz[trail]-pivot).T
        c, s = np.cos(angle), np.sin(angle)
        m.xyz[trail] = pivot+np.column_stack((x*c-y*s, y*c+x*s, z))
        # Leave clearance below the lower eyelid for the broad gold band.
        if bone == 'Train_C':
            m.xyz[ring,1] += .23*(m.xyz[ring,1]-pivot[1])


def _psychic(m, finish, trunk):
    clasp = trunk & (finish != 0)
    centre = np.array([.146, .829, 0.])
    m.xyz[clasp] = centre + (m.xyz[clasp]-centre)*[.73, .59, .64]
    m.color[clasp & (finish == 2)] *= .6
    # Draw in the hooded mantle, including the gold piping on its hem.
    mantle = m.joints[:,0] == list(m.bones).index('Mantle_C')
    x, y, z = m.xyz[mantle].T
    fall = ramp(y, .98, .60)
    m.xyz[mantle,2] = z*(.87-.18*fall)
    m.xyz[mantle,1] = y+.055*fall
    m.xyz[mantle,0] = x*(1-.073*fall)
    m.color[mantle] *= [.76, .86, .88]


def _wind(m, upper, forearm, trunk, skull):
    x, y, z = m.xyz.copy().T
    if m.name == 'air-spirit':
        # Flatten the little banks of condensed air against the funnel.
        # Shear their outer edges around it to make one continuous current.
        center, span = _parts(m)
        curl = trunk & (span[:,1] < .16)
        m.xyz[curl,1] -= .34*(y-center[:,1])[curl]
        across = np.hypot(x, z)
        turn = ramp(across, .025, .09)*bell(y, .75, .23)
        turn *= trunk
        m.xyz[:,0] -= .32*turn*x
        m.xyz[:,2] -= .27*turn*z
        m.xyz[:,1] += turn*(.24*x-.22*z)
        line = np.cos(3*np.arctan2(z,x)+33*y)
        m.color *= (.79+.33*line*turn+.16*m.normal[:,1])[:,None]
        m.xyz[skull,0] -= .046*ramp(y[skull], .965, 1.115)
    else:
        # A heavy trailing cloud over the shoulders, tapering to distinct
        # pale hands. Keep the casting hand centred on the release socket.
        bank = trunk*ramp(np.abs(z), .06, .25)
        m.xyz[:,2] *= 1-.34*bank
        m.xyz[:,0] -= .088*bank*ramp(y, .57, .96)
        m.xyz[:,1] += .048*bank
        m.xyz[skull,0] -= .074*ramp(y[skull], .87, 1.1)
        m.color[upper] *= [.56, .64, .75]
        m.color[forearm] *= (1.35+1.57*ramp(y[forearm], .75, .50))[:,None]
        m.color[trunk] *= (.36+.95*ramp(y[trunk], .63, .99))[:,None]
        m.xyz[:,2] += .047*forearm*np.sign(z)*ramp(y, .709, .55)


def _water(m):
    # Follow the surf from the trailing foot into a narrow rising S-curve.
    # Lift the outer lip of the breaker but keep the pool on the ground.
    x, y, z = m.xyz.copy().T
    surf = ramp(y, .64, .31)
    crest = bell(y, .268, .133)*ramp(x, -.21, .12)
    m.xyz[:,2] *= 1-surf*(.22+.25*bell(y, .27, .23))
    m.xyz[:,0] += surf*(-.2*x-.073*bell(y, .188, .113)+.063*crest)
    m.xyz[:,1] += .093*crest*ramp(y, .04, .21)
    foam = ramp(m.normal[:,1], .23, .95)*ramp(y, .12, .3)
    m.color *= (.51+.77*foam+.49*crest)[:,None]*[.81, .94, 1.14]
    m.color += (foam*crest)[:,None]*[.25, .48, .43]


def _ice(m, upper, forearm, trunk, skull):
    x, y, z = m.xyz.copy().T
    # Let the fists hang clear of the hip facets. Keep the shoulder roots
    # embedded, and taper the inside of each crystal cluster towards the neck.
    flare = (upper | forearm)*ramp(y, .968, .579)
    m.xyz[:,2] += flare*.073*np.sign(z)
    m.xyz[:,0] += flare*.048
    m.xyz[trunk,2] *= .82
    m.xyz[skull,0] += .035*ramp(y[skull], .93, 1.11)
    m.xyz[skull,1] += .047*ramp(y[skull], .93, 1.11)
    # Merge the visual noise of small outcrops into larger facets of one hue.
    center, span = _parts(m)
    shard = (span.max(axis=1) < .17) & ~skull
    m.xyz[shard,1] += .24*(y-center[:,1])[shard]
    shade = .5+.5*np.sin(15*x+9*y+13*z)
    m.color *= (.52+.44*shade+.22*ramp(m.normal[:,1], .24, .81))[:,None]
    m.color[forearm | skull] *= [1.32, 1.29, 1.25]


def _earth(m, upper, forearm):
    x, y, z = m.xyz.copy().T
    if m.name == 'earth-spirit':
        # Fluted banks of dry earth run up the sides, meeting under the ribs.
        a = np.arctan2(x+.02, z)
        base = ramp(y, .58, .24)
        flutes = np.sin(7*a+4*y)+.59*np.cos(4*a-6*y)
        taper = 1-base*(.12+.22*bell(y, .30, .20)-.056*flutes)
        m.xyz[:,0] = x*taper-.038*bell(y, .33, .16)
        m.xyz[:,2] = z*taper
        m.xyz[:,1] += base*.024*flutes*ramp(y, .008, .091)
        m.color *= (1+base*(.16*flutes-.23))[:,None]
        reach = (upper | forearm)*ramp(y, .8, .51)
        m.xyz[:,2] += .038*reach*np.sign(z)
        m.color[forearm] *= [1.92, 1.72, 1.53]
    else:
        # Break up the disc over each foot. Draw the toe rocks back over
        # the ankle and lift the inner scree, preserving ground contact.
        for side, sign in (('L', -1), ('R', 1)):
            shin = m.joints[:,0] == list(m.bones).index('Shin_'+side)
            dx, dz = x-(.105*sign+.028), z-.186*sign
            angle = np.arctan2(dz, dx)
            foot = shin*ramp(y, .261, .11)
            ridge = (np.sin(5*angle+.7*sign)+.53*np.cos(3*angle+sign))
            ridge *= ramp(np.hypot(dx, dz), .025, .121)
            height = bell(y, .103, .077)
            m.xyz[:,0] += dx*foot*(.053*ridge-.21*height)
            m.xyz[:,2] += dz*foot*(.087*ridge-.29*height)
            m.xyz[:,1] += foot*ramp(y, .015, .099)*(.042+.018*ridge)
            m.color *= (1+foot*(.18*ridge-.18))[:,None]

def _fire(m, skull, finish):
    x, y, z = m.xyz.copy().T
    center, span = _parts(m)
    # A flame is emitted as a central tongue with two nested filaments.
    # Fan the middle of each tongue and sweep the tip around its own axis.
    flame = (span[:,1] > .049) & (span[:,1] > 1.15*span[:,2]) & (span[:,1] < .41)
    flame &= (span[:,2] < .084) & (finish == 2)
    rise = np.clip(.5+(y-center[:,1])/np.maximum(.001, span[:,1]), 0, 1)
    plume = np.sin(np.pi*rise)*flame*ramp(span[:,1], .056, .151)
    phase = 13*center[:,2]+8*center[:,0]
    m.xyz[:,2] += plume*((z-center[:,2])*.63+.014*np.cos(phase+5*rise))
    m.xyz[:,0] += plume*(.44*(x-center[:,0])+.021*np.sin(phase+7*rise))
    m.xyz[:,1] -= .095*flame*rise**2*span[:,1]
    crown = skull*ramp(y, m.bones['Skull_C'][1]+.025, m.bones['Skull_C'][1]+.32)
    m.xyz[:,0] += -.057*crown+.023*np.sin(9*crown)
    m.xyz[:,2] += .029*crown*np.cos(8*crown)
    # Hot yellow folds sit on a deeper vermilion mass, flowing diagonally
    # across the chest instead of tracing each individual muscle.
    ribbon = (.5+.5*np.cos(37*y+28*z+2*np.sin(22*x+9*y)))**3
    light = finish == 2
    m.color[light] *= (.34+.64*ribbon[light,None])*[1., .68, .47]
    m.color[~light] *= [.9, .51, .56]
    m.color[~light] += ribbon[~light,None]*[.28, .096, .003]
    if m.name == 'fire-spirit':
        m.xyz[:,0] += .036*np.sin(12*y+.9)*bell(y, .54, .33)
        m.xyz[:,2] *= 1-.17*bell(y, .715, .225)


def _cloak(m):
    # Approximate the embroidered train's envelope independently of the
    # shoulder cape. Ease the close gathers into a few broader folds, keeping
    # the braid and its backing at matching angles.
    x, y, z = m.xyz.copy().T
    mantle = m.joints[:,0] == list(m.bones).index('Mantle_C')
    lower = mantle*ramp(y, .79, .53)
    dx = x+np.interp(y, [.1, .32, .62], [.054, .028, .021])
    radius = np.hypot(dx, z)
    a = np.arctan2(z, dx)
    fold = .061*np.cos(6*a+2.7*y)+.024*np.cos(4*a-4*y)
    # Preserve the outer layers and existing open front over the dark gown.
    skirt = np.interp(y, [.1, .25, .48, .64], [.302, .267, .237, .222])
    offset = .67*lower*(skirt*(1+fold)-radius)
    m.xyz[:,0] += offset*np.cos(a)
    m.xyz[:,2] += offset*np.sin(a)
    m.xyz[:,1] -= lower*.027*bell(y, .133, .143)
    gown = ~mantle & (y < .8)
    m.xyz[gown,2] *= 1-.156* ramp(y[gown], .76, .25)
    m.xyz[gown,0] *= 1-.113* ramp(y[gown], .76, .25)
    m.color[mantle] *= (.81+1.79*fold[mantle,None])*[.81, .92, 1.13]


def _ether(m, finish):
    # Submerge the gold wire and diamond into the silhouette. Use branching
    # currents on the denser upgrade and soft glancing light on the base.
    x, y, z = m.xyz.copy().T
    energy = m.name == 'energy-elemental'
    veins = finish == 2
    cuff = finish == 13
    body = finish == 19
    pulse = .5+.5*np.cos(23*y-37*z+1.75*np.sin(13*y+21*x))
    heart = bell(y,.908,.111)*bell(z,0,.086)
    if energy:
        m.color[cuff] *= [.018, .094, .61]
        m.color[veins] *= (.45+.36*pulse[veins,None])*(1-.82*heart[veins,None])
        m.color[body] += pulse[body,None]**5*[.009, .032, .086]
        m.xyz[:,2] *= 1+.08*bell(y,.896,.133)-.106*bell(y,.613,.148)
        m.xyz[:,0] += .026*bell(y,.834,.315)
    else:
        m.color[cuff] *= [.066, .035, .26]
        m.color[veins] *= (.103+.13*pulse[veins,None])*(1-.69*heart[veins,None])
        m.color[body] += pulse[body,None]**3*[.007, .003, .011]
        m.xyz[:,2] *= 1-.12*ramp(y,.124,.58)
        m.xyz[:,0] *= 1-.122*bell(y,.702,.284)


def fit(m):
    names = list(m.bones)
    joint = m.joints[:,0]
    upper = np.array([b.startswith(('UpperArm_', 'Cast_')) for b in names])[joint]
    forearm = np.array([b.startswith('Elbow_') for b in names])[joint]
    trunk = joint == names.index('Spine_C')
    skull = joint == names.index('Skull_C')
    finish = np.abs(m.uv[:,0]) % 32
    if m.name == 'wisp':
        _wisp(m, finish)
    elif m.name == 'worldwatcher':
        _worldwatcher(m, finish)
    elif m.name == 'psychic-elemental':
        _psychic(m, finish, trunk)
    elif m.name in ('air-spirit', 'storm-elemental'):
        _wind(m, upper, forearm, trunk, skull)
    elif m.name == 'water-spirit':
        _water(m)
    elif m.name == 'ice-elemental':
        _ice(m, upper, forearm, trunk, skull)
    elif m.name.startswith('earth-'):
        _earth(m, upper, forearm)
    elif m.name.startswith('fire-'):
        _fire(m, skull, finish)
    elif m.name == 'magic-elemental':
        _cloak(m)
    elif m.name in ('void-elemental', 'energy-elemental'):
        _ether(m, finish)
