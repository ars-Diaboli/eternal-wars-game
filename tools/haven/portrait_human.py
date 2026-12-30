"""Portrait planes in fitted bind space. X faces the opponent and Z spans the cheeks."""
import numpy as np


# The skull joint is at the neck socket, not the eye. Measured on the finished
# skins, in thousandths of the corresponding workshop's unit. Keep a separate
# frame for each lifted gaze so the orbital ridge follows the painted lid.
# Eye depth and height, tilt, facial scale, cheek hollow, bridge relief.
_EYES = {
    'archer':          (74, 101, .045, .96, .67, .2),
    'marksman':        (75, 100, .07, .98, .83, 1.3),
    'footman':         (74, 104, .105, .98, .86, 1.5),
    'crusader':        (72, 110, .105, .99, .76, .9),
    'pikeman':         (75, 106, .18, .99, 1.12, .5),
    'guardian':        (75, 106, .181, 1., .94, .7),
    'zealot':          (76, 101, .105, 1., 1.37, 1.6),
    'inquisitor':      (76, 106, .19, 1., 1.19, 1.3),
    'radiant-spirit':  (74, 110, .105, .97, .43, -.8),
    'seraph':          (73, 115, .215, 1., .72, .35),
    'hunter':          (61, 94, .04, .91, .47, .65),
    'arcane-archer':   (61, 94, .04, .91, .57, .32),
    'druid':           (61, 101, .14, .94, .83, 1.7),
    'druid-elder':     (61, 101, .14, .94, 1.12, 1.2),
    'pixie':           (58, 97, .12, .91, .38, -.8),
    'sprite':          (58, 97, .12, .91, .42, -.5),
    'pegasus':         (51, 152, .06, .86, .65, .25),
    'silver-pegasus':  (51, 152, .06, .86, .73, .3),
    'scout':           (52, 119, .04, 1., .91, .4),
    'stalker':         (52, 119, .04, 1., 1.05, .5),
    'shadow-mistress': (53, 121, .08, .98, .76, -.3),
    'shadow-matriarch':(53, 121, .08, .98, .85, -.2),
    'dark-raider':     (47, 150, .06, .93, .69, .1),
    'grim-raider':     (46, 150, .06, .93, .73, -.2),
    'snow-maiden':     (67, 86, .145, .94, .53, -.8),
    'enchantress':     (67, 85, .124, .94, .63, -.45),
    'mage':            (66, 101, .129, .97, 1.1, 1.75),
    'sorcerer':        (65, 103, .193, .97, .76, 1.25),
    'colossus':        (65, 106, .11, 1.07, .83, .8),
    'titan':           (65, 106, .11, 1.07, .93, 1.2),
    'bandit':          (135, 80, -.02, 1.16, 1.04, .75),
    'vampire':         (95, 66, .05, 1.13, 1.38, 1.15),
    'vampire-lord':    (95, 66, .05, 1.13, 1.27, .7),
    'peasant':         (129, 74, -.025, 1.15, 1.17, .24),
    'halfling':        (103, 59, .025, 1.22, .6, -.25),
    'dwarf':           (122, 113, .04, 1.40, .9, .8),
    'dwarf-defender':  (122, 113, .04, 1.40, .88, 1.35),
    'thane':           (92, 107, .03, 1.14, 1.1, .95),
    'thunder-thane':   (93, 104, .03, 1.14, 1.15, .55),
}

# Enclosed faces keep the obscured expression of the source painting. Shape
# the headgear at the temples and below the cheek, keeping its opening dark.
_COVER = {
    'monk': (87, .87), 'priest': (87, .89),
    'paladin': (91, .91), 'sacred-warrior': (91, .92),
    'lancer': (53, .95), 'champion': (53, .95),
    'dark-knight': (68, .93), 'death-knight': (68, .93),
    'blade-dancer': (89, .94), 'war-dancer': (89, .94),
}
NAMES = set(_EYES) | set(_COVER)
_JAW = {'peasant', 'bandit', 'vampire', 'vampire-lord', 'halfling'}
_DROP = {
    'zealot': 23., 'inquisitor': 15., 'archer': 12., 'marksman': 11.,
    'guardian': 15., 'footman': 14., 'pikeman': 15., 'crusader': 13.,
    'seraph': 11., 'radiant-spirit': 11., 'priest': 10., 'monk': 10.,
    'paladin': 8., 'sacred-warrior': 8., 'blade-dancer': 8., 'war-dancer': 8.,
    'dark-raider': 12., 'grim-raider': 12., 'pegasus': 13., 'silver-pegasus': 13.,
    'shadow-mistress': 13., 'shadow-matriarch': 13., 'scout': 11., 'stalker': 11.,
    'titan': 12., 'colossus': 12., 'sorcerer': 6., 'mage': 6.,
}


def _smooth(t):
    a = np.clip(t, 0., 1.)
    return a*a*(3.-2.*a)


def _face(name, p, paint, field):
    depth, height, pitch, scale, age, bridge = _EYES[name]
    co, si = np.cos(pitch), np.sin(pitch)
    dx, dy, dz = ((p-(depth, height, 0.))/scale).T
    front, y, z = co*dx+si*dy, co*dy-si*dx, abs(dz)
    face = _smooth((front+42.)/34.)*_smooth((62.-z)/19.)
    # Avoid pressing shapes through a helmet brim or projecting brow ridges
    # on the surface of a hood. All cloth above the brow rolls off together.
    face *= _smooth((31.-y)/18.)*_smooth((y+83.)/18.)
    if name in ('scout', 'stalker', 'bandit'):
        face *= _smooth((y+21.)/12.)

    def pad(h, half_h, w, half_w):
        return np.exp(-((y-h)/half_h)**2-((z-w)/half_w)**2)

    # Sweep the brow up towards the temple. The lower orbit is recessed
    # under the eye, slightly fuller at the outer corner and cheekbone.
    rim = pad(8.7+.17*(z-19.), 6., 18., 16.)
    orbit = pad(-1., 7.5, 20., 12.)
    tear = pad(-8.-.35*(z-15.), 4.7, 16., 9.)
    cheek = pad(-14.+.18*(z-29.), 9., 31., 11.)
    hollow = pad(-32.+.39*(z-30.), 14., 32., 12.)
    fold = pad(-34., 12., 13.-.48*(y+29.), 4.)
    lip = pad(-42.-.055*z, 3.8, 0., 20.)
    chin = pad(-59., 9., 0., 14.)
    brow = .76+.51*age
    relief = (2.7*rim-3.1*orbit)*brow + 2.45*cheek
    relief -= age*(3.45*hollow+1.6*tear+1.23*fold)
    relief += bridge*pad(-14., 15., 0., 6.) + 1.15*pad(-23., 5., 8., 4.)
    relief -= 1.38*pad(-29., 5., 0., 8.) + .82*pad(-36., 6., 0., 3.)
    relief += (1.87*age-.25)*chin-1.6*pad(-51., 4., 0., 13.)-.78*lip
    # Small asymmetry in the set of the brow and corners of the mouth.
    lift = (.49*rim-.41*lip)*np.tanh(dz/9.)-.16*y*orbit
    lift -= 1.32*pad(-42., 7., 17., 6.)*age
    p[:, 0] += scale*face*(co*relief-si*lift)
    p[:, 1] += scale*face*(si*relief+co*lift)
    p[:, 2] *= 1.+face*(.038*cheek-.079*hollow*age-.045*pad(-52., 15., 30., 15.))

    # Pigment follows the anatomy even as the head turns. Keep highlights
    # under control around the eyes and leave polished headgear alone.
    skin = np.isin(field, [10, 16, 20, 21, 22])
    if name in ('colossus', 'titan'):
        skin = field != 2
    amount = face*skin
    shadow = .31*orbit+age*(.145*tear+.19*hollow+.16*fold)+.21*lip
    shadow += .18*pad(-27., 4., 5., 9.)+.15*pad(-50., 5., 0., 14.)
    paint *= (1.+amount*(.10*cheek+.085*rim-shadow))[:, None]
    if name not in ('colossus', 'titan', 'snow-maiden', 'enchantress'):
        warmth = cheek + .72*pad(-20., 10., 0., 10.)
        paint *= 1.+(amount*warmth)[:, None]*np.array([.073, -.065, -.061])


def _cleric(p, paint):
    """Broader mandibular angle and temples drawn in above the brows."""
    x, y, z = p.T
    cheek = _smooth((x-14.)/34.)
    jaw = np.exp(-((y-54.)/17.)**2)
    z *= 1.+(.071+.15*cheek)*jaw
    y += 2.4*jaw*cheek
    temple = _smooth((y-108.)/33.)
    x -= 6.8*temple*_smooth((x+3.)/65.)
    z *= 1.-.068*temple
    y -= 8.*_smooth((y-113.)/64.)
    # Curve the rolled outer ear towards the scalp at the lobe and apex.
    # The upper rim flares out a little more than the lobe.
    ear = _smooth((abs(z)-40.)/8.)*_smooth((x-1.)/11.)*_smooth((46.-x)/10.)
    ear *= _smooth((y-68.)/10.)*_smooth((123.-y)/11.)
    lobe = _smooth((100.-y)/22.)
    helix = _smooth((y-104.)/10.)
    z *= 1.-ear*(.025+.082*lobe+.063*helix)
    x -= ear*2.7*(1.-lobe)
    paint *= (1.-.075*ear-.09*temple)[:, None]


def _neck(name, p, paint, joint_pairs, bones, head):
    # Work on the actual chest-to-skull loft, excluding plate, hair, straps,
    # and the rider's mount. The clavicular attachment flares into the chest.
    spine = list(bones).index('Spine_C')
    skull = list(bones).index(head)
    neck = (joint_pairs[:, 0] == spine) & (joint_pairs[:, 1] == skull)
    if not neck.any():
        return
    x, y, z = p[neck].T
    start = -44. if name == 'zealot' else -24.
    t = _smooth((y-start)/(74.-start))
    center = -14.+25.*t
    radius = np.hypot(x-center, z).clip(min=1.)
    forward = (x-center)/radius
    # Paired sternomastoids run from behind the ears to either side of the
    # sternal notch. Carve the hollow beside each, then bring out the larynx.
    along = np.sin(np.pi*t)**.7
    path = forward-(.96-1.11*t)
    cord = np.exp(-(path/.209)**2)*along
    hollow = np.exp(-((path+.31)/.28)**2)*along
    notch = np.exp(-((y-start-22.)/15.)**2)*np.maximum(forward, 0.)**12
    larynx = np.exp(-((y-18.)/13.)**2)*np.maximum(forward, 0.)**15
    bulk = 5.6*cord-3.1*hollow+3.45*larynx-3.*notch
    x += forward*bulk-3.5*along*np.maximum(forward, 0.)
    z *= 1.+bulk/radius+.23*(1.-t)**2
    p[neck] = np.stack((x, y, z), axis=1)
    paint[neck] *= (1.26+.32*cord-.25*hollow-.29*notch+.12*larynx-.17*t)[:, None]


def _nape(name, xyz, bones, joints, finish, color, head):
    """Narrow the exposed neck between the high gorget and the jaw hinge."""
    rider = name.endswith('-raider')
    trunk = 'Rider_C' if rider else 'Spine_C'
    neck = (joints[:, 0] == list(bones).index(trunk)) & (np.abs(finish) % 32 == 10)
    if rider:
        neck &= joints[:, 1] == list(bones).index(head)
    p = (xyz[neck]-bones[head])*1000.
    x, y, z = p.T
    if rider:
        t = _smooth((y-39.)/68.)
        axis = -24.+17.*t
        waist = _smooth((y-36.)/43.)*_smooth((132.-y)/43.)
        breadth = .276
    else:
        t = _smooth((y+49.)/93.)
        axis = 8.+22.*t
        waist = _smooth((y+65.)/57.)*_smooth((56.-y)/44.)
        breadth = .32 if name == 'vampire-lord' else .226
    depth = x-axis
    facing = depth/np.hypot(depth, z).clip(min=1.)
    tendon = np.exp(-((facing-.91+.94*t)/.19)**2)
    z *= 1.-waist*(breadth-.068*tendon)
    x -= waist*depth*(.18-.063*tendon)
    color[neck] *= (1.+waist*(.16*tendon-.07))[:, None]
    xyz[neck] = bones[head]+.001*p


def sculpt(name, xyz, bones, joints, weights, finish, color):
    head = 'Skull_C_elf' if 'Skull_C_elf' in bones else 'Skull_C'
    # A mount can have its own jaw. Never attach that jaw to the rider.
    links = [k == head or k.startswith('Plume_') or (name in _JAW and k == 'Jaw_C')
             for k in bones]
    influence = (np.array(links)[joints]*weights).sum(axis=1)
    if name in ('dark-raider', 'grim-raider'):
        # The rider's neck switches from the saddle to the skull over only
        # five thousandths. Compress its full length to keep the rings ordered.
        collar = ((joints[:, 0] == list(bones).index('Rider_C'))
                  & (joints[:, 1] == list(bones).index(head)))
        influence[collar] = _smooth((xyz[collar, 1]-bones[head][1]-.027)/.09)
    rows = influence > 0.
    start = (xyz[rows]-bones[head])*1000.
    p = start.copy()
    paint = color[rows].copy()
    x, y, z = p.T
    if name in _COVER:
        eye, width = _COVER[name]
        lower = _smooth((eye-y)/64.)
        z *= width-.065*lower
        x[:] = 16.+(x-16.)*(.96-.043*lower)
        if name in ('monk', 'priest'):
            y -= 13.*_smooth((y-eye)/113.)
    else:
        _face(name, p, paint, np.abs(finish[rows]) % 32)
        if name in _DROP and name not in ('titan', 'colossus', 'pegasus', 'silver-pegasus',
                                          'dark-raider', 'grim-raider'):
            _neck(name, p, paint, joints[rows], bones, head)
        depth, eye = _EYES[name][:2]
        # Set the cranium into the neck. Control depth independently of
        # breadth, especially on the old long-faced and oversized sculpts.
        width, length, shift = .973, .956, -2.
        if name in _JAW:
            width, length, shift = .906, .911, -8.
        elif name in ('hunter', 'arcane-archer', 'druid', 'druid-elder'):
            width, length, shift = .918, .943, 1.5
        elif name in ('thane', 'thunder-thane', 'dwarf', 'dwarf-defender'):
            width, length, shift = .94, .928, -5.
        elif name in ('zealot', 'inquisitor'):
            _cleric(p, paint)
            width, length, shift = .956, .945, -4.
        elif name in ('shadow-mistress', 'shadow-matriarch', 'dark-raider', 'grim-raider'):
            width, length, shift = .932, .973, 1.
        elif name in ('sorcerer', 'mage', 'snow-maiden', 'enchantress'):
            width, length, shift = .947, .951, -1.
        z *= width
        x += (depth*.28-x)*(1.-length)+shift
        y += (eye-y)*(.042 if name in _JAW else .018)
    y -= _DROP.get(name, 0.)
    mix = influence[rows, None]
    xyz[rows] += .001*(p-start)*mix
    color[rows] += (np.clip(paint, 0., 1.)-color[rows])*mix
    if name in ('dark-raider', 'grim-raider', 'vampire', 'vampire-lord'):
        _nape(name, xyz, bones, joints, finish, color, head)
