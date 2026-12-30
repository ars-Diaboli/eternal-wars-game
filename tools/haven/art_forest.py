"""Haven and Sylvan silhouette work on the fitted skin, in workshop units."""
import numpy as np


NAMES = set("""
crusader pikeman zealot inquisitor archer griffin lancer champion paladin
radiant-spirit seraph pixie sprite satyr blade-dancer war-dancer hunter
arcane-archer druid druid-elder moon-doe treant ancient-treant fire-bird phoenix
guardian monk royal-griffin sacred-warrior satyr-warrior unicorn
""".split())


def ramp(x, low, high):
    t = np.clip((x-low)/(high-low), 0., 1.)
    return t*t*(3.-2.*t)


def soft(x, width):
    return np.exp(-(x/width)**2)


def arms(m, on):
    """Keep the contact area at each grip rigid. Carry shifts into the forearm."""
    x, y, z = m.xyz.copy().T
    name = m.name
    if name == 'crusader':
        # Open the kite around the grip, bringing its inner rim forward.
        gx, _, gz = m.bones['Grip_L']
        g = on('Grip_L')
        s, c = np.sin(.52), np.cos(.52)
        m.xyz[g, 0] = gx+c*(x[g]-gx)+s*(z[g]-gz)
        m.xyz[g, 2] = gz-s*(x[g]-gx)+c*(z[g]-gz)-.082
        m.xyz[:, 2] -= .082*on('Forearm_L')*ramp(x, .054, .208)
    elif name in ('pikeman', 'guardian', 'inquisitor'):
        # The lower hand and the foot of the pike stay close to centre.
        # The hammer head needs a steeper cant to clear the temple.
        pike = name != 'inquisitor'
        shaft = on('Pike_C', 'Pennon_C') if pike else on('Polearm_C')
        offset = .038+.165*(y-.715) if pike else .018+.334*(y-.592)
        if name == 'guardian':
            # Keep the ferrule planted while the socket clears the visor.
            offset = (.025+.191*(y-.65))*ramp(y, .14, .57)
        elif pike:
            offset *= ramp(y, .18, .66)
        m.xyz[:, 2] -= offset*shaft
        for side in ('L', 'R'):
            hand = 'Grip_'+side
            fore = 'Forearm_'+side
            # Transfer the tilt to each palm. Match the wrist end of the sleeve.
            grip = m.bones[hand]
            elbow = m.bones[fore]
            along = (m.xyz-elbow) @ (grip-elbow) / np.sum((grip-elbow)**2)
            m.xyz[:, 2] -= offset*(on(hand)+on(fore)*ramp(along, .02, .75))
    elif name == 'paladin':
        # Keep the heavy cross and pommel while shortening the exposed fuller.
        blade = on('Greatsword_C')
        m.xyz[:, 1] -= .26*np.maximum(y-1.024, 0)*blade
    elif name == 'seraph':
        # Roll the blade towards the outside of the sword arm at the wrist.
        g = on('Sword_R')
        _, gy, gz = m.bones['Sword_R']
        s, c = np.sin(.36), np.cos(.36)
        m.xyz[g, 1] = gy+c*(y[g]-gy)-s*(z[g]-gz)
        m.xyz[g, 2] = gz+s*(y[g]-gy)+c*(z[g]-gz)
    else:
        high = name == 'lancer'
        shaft = on('Joust_C', 'Pennon_C') if high else on('Couch_C')
        arm = on('Arm_R')*ramp(x, -.065, .058 if high else .115)*ramp(y, 1.15, 1.055)
        m.xyz[:, 2] += (.065 if high else .047)*(arm+shaft)
        if high:
            m.xyz[:, 2] += .046*(y-1.057)*shaft
        else:
            m.xyz[:, 1] -= .061*(arm+shaft)+.044*(x-.137)*shaft


def haven(m, on):
    x, y, z = m.xyz.copy().T
    if m.name == 'zealot':
        skull = on('Skull_C')
        # The forehead slopes back. Follow the bent brow across both temples.
        height = y-1.036-.10*(x-.17)
        brow = soft(height-.008, .012)*ramp(x, .15, .175)*skull
        m.xyz[:, 0] -= .008*brow
        m.xyz[:, 2] += .154*z*soft(y-.996, .009)*ramp(x, .151, .17)*skull
        scalp = skull*ramp(y, 1.016, 1.056)
        mottling = np.sin(241*x+141*z)*np.cos(331*y-94*z)
        crease = soft(height-.015-.006*np.cos(61*z), .0023)*ramp(x, .12, .16)
        m.color *= (1.+scalp*(.19*mottling-.32*crease-.135)-.18*brow)[:, None]
        m.color += (scalp*(.018+.01*mottling))[:, None]*np.array([.5, .82, 1.])
    elif m.name == 'monk':
        # A soft rolled lining. Let the light die out well before the
        # closed back of the cowl, leaving the face entirely in shadow.
        skull = on('Skull_C')
        dark = (abs(m.uv[:, 0]) % 32 == 0) & (m.color[:, 0] < .012)
        radius = np.hypot((y-1.034)/.11, z/.069)
        depth = x-.47*(y-1.034)
        inner = dark*skull*ramp(depth, .037, .087)*ramp(radius, .53, .88)
        gather = np.cos(8*np.arctan2(z, y-1.034)+83*depth)
        roll = skull*ramp(depth, .037, .087)*soft(radius-.87, .165)
        m.xyz[:, 0] -= roll*(.009+.001*gather)
        m.xyz[:, 2] -= .068*z*roll
        m.color += (inner*(.85+.29*gather))[:, None]*np.array([.037, .013, .006])
    elif m.name == 'sacred-warrior':
        # Lift the leading arc. Fan the trailing locks in slightly
        # different directions without widening the brass mounting.
        plume = on('Plume_C') & (abs(m.uv[:, 0]) % 32 == 4)
        sweep = plume*ramp(-x, .055, .269)
        tips = sweep*ramp(y, 1.15, .836)
        wave = np.sin(61*z+9*y+4*x)
        crest = plume*ramp(-x, .058, .196)*ramp(y, 1.034, 1.16)
        m.xyz[:, 1] += .069*sweep+.028*tips*wave-.2*(y-1.159)*crest
        m.xyz[:, 0] -= .075*tips+.018*wave*sweep+.046*crest
        m.xyz[:, 2] += z*(.48*tips-.12*sweep)+.009*tips*wave
        m.color *= (1.+sweep*(.28*wave+.085))[:, None]
    elif m.name == 'archer':
        skull = on('Skull_C')
        height = y-1.047-.23*(x-.038)
        cap = skull & np.isin(abs(m.uv[:, 0]) % 32, (0, 7))
        brim = cap*ramp(height, .023, .004)
        m.xyz[:, 0] += .31*(x-.04)*brim
        m.xyz[:, 2] += .29*z*brim
        m.xyz[:, 1] -= .004*brim
        m.color[cap] *= (.77, 1.09, 1.48)
        m.color += brim[:, None]*np.array([.037, .033, .027])
        m.color *= (1.-.33*skull*(~cap)*soft(height+.006, .013))[:, None]
    elif m.name == 'radiant-spirit':
        hair = on('Plume_C')
        wing = on('HaloWing_', 'Forewing_', 'Fan_', 'Primary_')
        m.xyz[:, 0] -= .107*wing*ramp(-x, .115, .49)
        m.xyz[:, 1] += .045*hair*ramp(-x, .065, .31)
        m.color[hair] *= (1.24, 1.36, 1.72)
        m.color[wing] *= (.86, .72, .57)
    else:
        arms(m, on)


def woodland(m, on):
    x, y, z = m.xyz.copy().T
    side = abs(z)
    name = m.name
    if name in ('pixie', 'sprite'):
        # Lift the outer clavicle into the deltoid and soften its ball outline.
        neck = on('Spine_C', 'Skull_C', 'Plume_C', 'UpperArm_')
        m.xyz[:, 1] += neck*(.022*soft(y-.857, .074)-.016*ramp(y, .917, .986))
        collar = on('Spine_C')*soft(y-.912, .047)
        m.xyz[:, 2] += z*collar*(.16-.24*ramp(side, .031, .092))
        arm = on('UpperArm_')*ramp(y, .811, .896)
        m.xyz[:, 1] += .024*arm
        m.xyz[:, 0] += .27*arm*x
        m.xyz[:, 2] += arm*(.35*z-.048*np.sign(z))
        if name == 'sprite':
            m.xyz[:, 1] -= .088*(x-.024)*ramp(y, .928, .994)*neck
    elif name == 'satyr-warrior':
        # Expose the neck inside the mantle, gather the lower borders
        # over the deltoid and keep the leather straps underneath.
        cloth = on('Spine_C', 'Mantle_C') & (abs(m.uv[:, 0]) % 32 == 0)
        wrap = cloth*ramp(y, .64, .88)
        centre = ramp(side, .199, .087)
        m.xyz[:, 1] -= .05*wrap*centre
        m.xyz[:, 1] += .046*cloth*(1.-centre)*soft(y-.789, .088)
        m.xyz[:, 0] -= .093*x*wrap
        m.xyz[:, 2] -= .083*z*wrap
    elif name == 'satyr':
        # Radial profile along the slant of the humerus.
        limb = on('UpperArm_', 'Elbow_')
        t = np.clip((.876-y)/.159, 0., 1.)
        delta = limb*(.18*soft(y-.726, .044)-.19*soft(y-.803, .035)
                      -.105*soft(y-.874, .035))
        m.xyz[:, 0] += (x+.019*t)*delta
        m.xyz[:, 2] += (z-np.sign(z)*(.128+.044*t))*delta
    elif name in ('blade-dancer', 'war-dancer'):
        skirt = on('Body_C')*ramp(y, .642, .397)
        m.xyz[:, 2] -= .24*z*skirt
        m.xyz[:, 0] -= .205*x*skirt
        if name == 'war-dancer':
            streamers = on('Pennon_C')
            m.xyz[:, 0] += .53*np.maximum(-x-.09, 0.)*streamers
            m.xyz[:, 1] -= .105*streamers*ramp(-x, .08, .435)
            m.xyz[:, 2] -= .32*z*streamers
        else:
            m.color[on('Skull_C') & (abs(m.uv[:, 0]) % 32 == 1)] *= (1.51, 1.48, 1.31)
            m.xyz[:, 1] -= .029*on('Spine_C')*soft(y-.918, .041)
    elif name == 'druid':
        bud = on('Grip_L')*ramp(y, 1.086, 1.207)
        m.xyz[:, 0] -= .37*(x-.273)*bud
        m.xyz[:, 2] -= .37*(z+.249)*bud
        m.xyz[:, 1] -= .34*(y-1.134)*bud
        m.color *= (1.-.26*bud)[:, None]
    elif name == 'druid-elder':
        horn = on('Skull_C')*ramp(y, 1.083, 1.123)
        m.xyz[:, 1] += horn*(.54*np.maximum(y-1.097, 0)+.035*ramp(side, .05, .15))
        m.xyz[:, 2] += .085*z*horn
        m.color *= (1.-.28*horn)[:, None]
    else:
        archery(m, on)


def archery(m, on):
    lane = abs(m.uv[:, 0]) % 32
    x, y, z = m.xyz.copy().T
    string = (on('Bow_C') & ((y < .5) | (y > .9)) | on('Nock_C')) & (lane == 0)
    for section in (y < .5, (y >= .5) & (y <= .9), y > .9):
        ring = section & string
        if ring.any():
            width = 1.04 if m.guard else .52
            m.xyz[ring] += width*(m.xyz[ring]-m.xyz[ring].mean(axis=0))
    m.color[string] = .66*m.color[string]+(.26, .19, .112)
    shafts = on('Body_C') & (lane == 6)
    m.color[shafts] = .8*m.color[shafts]+(.215, .126, .056)
    m.color[on('Body_C') & (lane == 4)] *= (1.43, 1.56, 1.69)
    wrap = on('Spine_C') & (lane == 0)
    m.xyz[:, 1] += wrap*(.073*ramp(y, .908, .694)-.056*ramp(y, .866, 1.022))
    m.xyz[:, 0] -= .024*wrap*ramp(x, .058, .143)
    m.color[wrap] *= (1.21, 1.31, 1.12)

def treant(m, on):
    # The paired knots sit at different heights on a leaning trunk.
    x, y, z = m.xyz.copy().T
    elder = m.name == 'ancient-treant'
    front = .255 if elder else .218
    width = .064 if elder else .046
    u = (abs(z)-width)/(.039 if elder else .033)
    v = y-(1.235 if elder else 1.232)-.019*np.clip(z/width, -1., 1.)
    crown = on('Plume_C')*ramp(x, .05, .26)*ramp(abs(z), .29, .11)
    m.xyz[:, 1] += .119*crown*ramp(y, 1.535, 1.312)
    m.xyz[:, 0] -= .082*crown*ramp(y, 1.565, 1.334)

    # Recess crossing strips on the torso so the brow is carried by the skull.
    bark = on('Spine_C')*ramp(x, .06, front)*soft(v, .121)*soft(z, .151)
    m.xyz[:, 0] -= .091*bark
    face = on('Skull_C')*ramp(x, front-.102, front-.01)
    socket = soft(u, 1.)*soft(v, .032)
    brow = soft(u, 1.45)*soft(v-.038-.009*u, .019)
    bridge = soft(z, width*.52)*soft(v+.026, .065)
    pupil = soft(u, .7)*soft(v, .012)
    m.xyz[:, 0] += face*(.034*brow+.034*bridge-.021*socket+.011*pupil)
    m.color *= (1.-.83*face*socket)[:, None]
    m.color += (face*(.09*brow+.061*bridge))[:, None]*np.array([1., .68, .31])
    m.color += (face*pupil)[:, None]*np.array([.37, .191, .039])


def fauna(m, on):
    x, y, z = m.xyz.copy().T
    if m.name == 'moon-doe':
        tail = on('Tail_C')*ramp(-x, .447, .634)
        mane = on('Ram_C')*ramp(x, .241, -.073)
        m.xyz[:, 2] -= z*(.48*tail+.44*mane)
        m.xyz[:, 0] += (.282-x)*.24*mane
        m.xyz[:, 1] += .074*mane*ramp(y, 1.22, .813)
        m.xyz[:, 1] += .148*tail*ramp(y, .75, .21)
        m.xyz[:, 0] -= .08*tail*ramp(y, .68, .18)
    elif m.name == 'royal-griffin':
        # Carry the last row of feather coverts towards the haunches.
        # A tawny undercoat blends into the pale gold outer feathers.
        finish = abs(m.uv[:, 0]) % 32
        back = ramp(-x, .01, .401)
        coverts = on('Body_C')*(finish == 11)*back
        m.xyz[:, 0] -= .167*coverts
        m.xyz[:, 1] -= .072*coverts
        m.xyz[:, 2] -= .415*coverts*z
        rump = on('Body_C', 'Haunch_')*(finish == 4)*back*ramp(y, .297, .546)
        ripple = np.sin(95*z+37*x+3*np.cos(41*y))
        m.color *= 1.+rump[:, None]*(np.array([-.44, -.31, .06])+.16*ripple[:, None])
        m.color *= (1.+.39*coverts)[:, None]
    elif m.name == 'unicorn':
        # Preserve the helical ridges as the radius tapers about the
        # horn's sloping centre line. Keep gold at the base only.
        horn = on('Rein_C') & (abs(m.uv[:, 0]) % 32 == 1)
        axis = np.array([.226, .25, 0.])
        off = m.xyz[horn] - [.535, 1.197, 0.]
        t = off @ axis / (axis @ axis)
        taper = ramp(t, .01, .39)
        m.xyz[horn] -= (.34*taper)[:, None]*(off-t[:, None]*axis)
        ivory = .54+.41*ramp(t, -.05, .39)
        tone = .64+.79*m.color[horn, 0]
        pearl = tone[:, None]*np.array([.94, .876, .754])
        m.color[horn] += ivory[:, None]*(pearl-m.color[horn])
    elif m.name == 'griffin':
        wing = on('Unfurl_', 'Forewing_', 'Fan_', 'Primary_')
        tail = on('Tail_C')*ramp(-x, .451, .765)
        fold = ramp(-x, .092, .86)*wing
        m.xyz[:, 1] -= fold*(.108+.12*ramp(y, .415, .768))
        m.xyz[:, 0] += .071*fold
        m.xyz[:, 0] -= .102*tail
        m.xyz[:, 1] += .031*tail
    elif m.name == 'fire-bird':
        # The outer pair sweep behind the inner tail. Leave the quills rooted.
        outer = ramp(abs(z), .036, .211)
        train = on('Train_')*ramp(-x, .229, 1.08)
        m.xyz[:, 0] += train*(.042-.22*outer)
        m.xyz[:, 1] += train*(.056*outer+.022*(1.+np.sin(29*z)))
        m.xyz[:, 2] += train*z*.32
    elif m.name == 'phoenix':
        span = abs(z)
        wing = on('Wing_', 'Forewing_', 'Fan_', 'Primary_')
        arc = wing*ramp(span, .193, 1.51)
        leading = ramp(x, -.39, .07)
        m.xyz[:, 1] += arc*(.25+.189*leading+.048*np.sin(42*x+11*span))
        m.xyz[:, 2] -= .049*arc*z*leading
    else:
        treant(m, on)


def fit(m):
    def on(*prefixes):
        return np.array([b.startswith(prefixes) for b in m.bones])[m.joints[:, 0]]

    if m.name in ('moon-doe', 'unicorn', 'griffin', 'royal-griffin', 'fire-bird',
                  'phoenix', 'treant', 'ancient-treant'):
        fauna(m, on)
    elif m.name in ('pixie', 'sprite', 'satyr', 'satyr-warrior', 'blade-dancer', 'war-dancer',
                    'druid', 'druid-elder', 'hunter', 'arcane-archer'):
        woodland(m, on)
    elif m.name in NAMES:
        haven(m, on)
