"""Silhouette, muscle and facial planes on fitted animal and hybrid skins.

Work in the same dimensionless space as fauna_rig. Every contour has a
physical extent, independent of how many samples survive on a guard.
"""
import numpy as np

from fauna_rig import FRAMES, ramp


# Fitted orbit centres, eye span, cranial breadth and muzzle length relative
# to the skull hinge. Both jaws use the same local axes. The forward axis
# sweeps outwards on a side neck.
_MASKS = {}


def _mask(names, orbit, radius, width, reach):
    for name in names.split():
        _MASKS[name] = (np.array(orbit)*.001, radius*.001, width, reach)


_mask('wolf dire-wolf', (94, 33, 92), 22, 1.07, .96)
_mask('hell-hound cerberus', (91, 51, 90), 22, 1.09, .96)
_mask('manticore scorpicore', (213, 29, 98), 26, 1.12, .91)
_mask('jungle-horror jungle-terror', (163, -36, 88), 24, 1.04, .94)
_mask('griffin royal-griffin', (63, 100, 63), 17, 1.09, 1.15)
_mask('owlbear elder-owlbear', (283, 149, 98), 40, 1.04, .96)
_mask('unicorn', (71, 89, 80), 16, .95, 1.035)
_mask('moon-doe', (68, 112, 60), 16, .94, 1.065)
_mask('hell-charger nightmare', (80, 39, 61), 18, .98, 1.06)
_mask('gorgon mighty-gorgon', (107, 42, 154), 25, .94, .94)
_mask('mammoth', (131, 81, 209), 30, 1.06, .975)
_mask('ghoul alghoul', (152, 90, 78), 19, .97, 1.07)
_mask('behemoth ancient-behemoth', (211, 93, 80), 35, .95, 1.04)
_mask('roc thunderbird', (154, 80, 92), 34, 1.02, 1.055)
_mask('fire-bird phoenix', (58, 148, 66), 17, .96, 1.12)
_mask('haspid royal-haspid', (143, 18, 123), 21, 1.06, 1.065)
_mask('basilisk', (107, 163, 111), 21, 1.11, 1.085)
_mask('greater-basilisk', (106, 187, 111), 21, 1.08, 1.09)
_mask('hydra chaos-hydra', (120, 139, 90), 19, 1.035, .96)
_mask('wyvern wyvern-monarch', (116, 5, 57), 14, 1.04, .955)
_mask('red-dragon green-dragon azure-dragon gold-dragon', (78, 47, 83), 22, 1.105, 1.12)
_mask('black-dragon faerie-dragon', (81, 84, 76), 20, 1.07, 1.095)
_mask('bone-dragon ghost-dragon lich-dragon', (95, 57, 78), 27, 1.045, 1.06)
_mask('dragonyte', (87, 61, 108), 25, 1.08, 1.08)
_mask('kappa', (177, 173, 308), 55, .845, 1.04)
_mask('kappa-shaman', (188, 188, 284), 40, .88, 1.055)
_mask('mantis', (86, 126, 64), 29, .92, 1.06)
_mask('serpent-fly', (86, 71, 64), 29, .92, 1.06)
_mask('treant', (134, 90, 47), 24, 1.08, 1.06)
_mask('ancient-treant', (184, 151, 64), 26, 1.07, 1.045)
_mask('death-weaver fate-weaver', (257, 12, 99), 24, .93, 1.10)


def _face(name, p, color, bones, joints, weights):
    orbit, radius, width, reach = _MASKS[name]
    root = {'mammoth': 'Ram', 'unicorn': 'Rein', 'moon-doe': 'Rein',
            'death-weaver': 'Bite', 'fate-weaver': 'Bite'}.get(name, 'Skull')
    for key, pivot in bones.items():
        if not key.startswith(root+'_'):
            continue
        suffix = key[len(root):]
        # A spider has two independently rigged fangs on a single carapace.
        group = [k == key or k == 'Jaw'+suffix or
                 (root == 'Bite' and k.startswith('Jaw_')) or
                 (k == 'Pennon_C' and 'haspid' in name) for k in bones]
        blend = (weights*np.array(group)[joints]).sum(1)
        take = blend > 0
        turn = pivot[2] * (.83 if 'hydra' in name else 1.12)
        c, s = np.cos(turn), np.sin(turn)
        x, y, z = (p[take]-pivot).T
        u, v = c*x+s*z, c*z-s*x
        a, b, d = (u-orbit[0])/radius, (y-orbit[1])/radius, (abs(v)-orbit[2])/radius
        side = np.tanh(v/radius)

        def plane(front, high, wide, length, height, depth):
            return np.exp(-(((a-front)/length)**2 + ((b-high)/height)**2 +
                            ((d-wide)/depth)**2))

        socket = plane(0, 0, 0, 2.2, 1.28, 1.9)
        brow = plane(.05, 1.62, -.16, 2.85, 1.24, 1.9)
        cheek = plane(-1.3, -1.78, .08, 2.6, 1.55, 2.15)
        hollow = plane(-2.2, -4., -.12, 2.9, 1.9, 2.38)
        # The hinge stays fixed. Lengthen the nasal plane independently
        # of the crest, then sink the eye between the brow and malar arch.
        du = np.maximum(0., u)*(reach-1) + radius*(.24*brow-.22*socket+.12*cheek)
        dv = v*(width-1) + side*radius*(.29*brow-.30*socket+.36*cheek-.22*hollow)
        dy = -radius*(.17*b*socket+.12*brow)
        if name in ('ghoul', 'alghoul', 'behemoth', 'ancient-behemoth'):
            dy += .16*np.minimum(0., y)*ramp(u, .018, .155)
        if name in ('griffin', 'royal-griffin', 'fire-bird', 'phoenix', 'roc', 'thunderbird'):
            dy -= radius*.63*ramp(a, 2., 6.)*ramp(b, 1., -2.)
        w = blend[take]*ramp(y+pivot[1], .1, .32)
        if root == 'Ram':
            # Keep tusks and the trunk seated in the maxilla.
            w *= ramp(y, -.08, .045)
        p[take] += w[:, None]*np.column_stack((c*du-s*dv, dy, s*du+c*dv))
        color[take] *= (1+w*(-.26*socket-.17*hollow+.08*cheek+.07*brow))[:, None]


def sculpt(name, xyz, bones, joints, weights, finish, color):
    """Flow the outline through the shoulder, sternum, loin and pelvis."""
    fit = FRAMES[name].fit
    src = xyz.copy()
    x, y, z = src.T
    dx, dy, dz = np.zeros_like(src).T
    side = np.tanh(z/.078)
    if name in _MASKS:
        _face(name, xyz, color, bones, joints, weights)

    def swell(x0, y0, z0, length, height, depth):
        return np.exp(-(((x-x0)/length)**2+((y-y0)/height)**2+
                        ((abs(z)-z0)/depth)**2))

    if fit == 'runner':
        horse = name in ('moon-doe', 'unicorn', 'hell-charger', 'nightmare')
        cat = name in ('manticore', 'scorpicore', 'jungle-horror', 'jungle-terror')
        bull = 'gorgon' in name
        bear = 'owlbear' in name
        front = bones['Talon_L' if 'griffin' in name else 'Foreleg_L']
        rear = bones['Haunch_L']
        short = .65 if name == 'moon-doe' else 1.
        shoulder = swell(front[0], front[1]+.045, .15, .235, .235, .20)
        rump = swell(rear[0], rear[1]-.02, .129, .205, .227, .171)
        loin = swell(-.135, rear[1]-.139, .04, .174, .169, .203)
        breast = swell(front[0]+.095, front[1]-.063, .036, .153, .178, .21)
        dy += .044*loin + (.047 if horse or bull else .028)*shoulder
        dy += (.032 if cat else .014)*rump-.021*breast
        dx += .028*breast-.015*rump
        dz += side*short*(.029*shoulder+.024*rump-.018*loin)
        if horse or bull or bear or name == 'mammoth':
            # Lift through the withers and narrow the throat latch.
            poll = swell(.373, .947, .0, .391, .467, .464)
            dy += (.115 if horse else .085)*poll
            dz -= .09*z*swell(.42,.81,.062,.20,.153,.178)
            if bear:
                dx -= .053*poll
                dy += .067*poll
        elif 'griffin' in name:
            dy += .065*ramp(y,.61,1.04)*ramp(x,-.1,.22)
            dx += .031*swell(.429,.685,0,.178,.20,.225)
        elif 'jungle' in name:
            dx += .048*swell(.47,.463,.08,.314,.256,.286)
        elif cat:
            dy += .064*swell(.246,.882,0,.41,.42,.424)
        else:
            dy += .042*swell(.125,.814,.06,.34,.28,.211)
            dz += side*.021*swell(.166,.365,.146,.11,.14,.125)
    elif fit in ('dragon', 'wyvern', 'reptile', 'cobra'):
        # Make room for a deeper sternum and muscular scapulae, releasing
        # the waist behind the last rib. Skeletal dragons retain open ribs.
        drake = fit in ('dragon', 'wyvern')
        chest = swell(.241,.744 if drake else .552,.116,.28,.334,.27)
        flank = swell(-.158,.477,.121,.204,.248,.251)
        shoulder = swell(.243,.544,.213,.148,.297,.127)
        if fit == 'cobra':
            dz += z*.135*ramp(y,.41,.97)
            dx -= .062*swell(-.007,.878,.138,.42,.265,.55)
            dy += .049*ramp(y,.54,1.22)
        else:
            dx += .048*chest
            dy += .048*flank+.03*chest
            dz += side*(.036*chest+.023*shoulder-.018*flank)
            if drake:
                # Break the straight run between sternum and skull.
                if name == 'lich-dragon':
                    dx -= .077*swell(.307,1.11,.0,.305,.196,.262)
                else:
                    dx -= .061*swell(.307,1.11,.0,.362,.28,.342)
                dy += .067*ramp(y,.8,1.39)*ramp(x,-.22,.19)
                dz += .025*side*swell(-.368,.527,.211,.216,.224,.139)
            elif 'hydra' in name:
                dy += .117*ramp(y,.542,1.49)
                dx -= .116*ramp(y,.741,1.32)
                dz *= .73
            else:
                dy += .076*swell(.132,.706,0,.592,.375,.264)
    elif fit == 'ape':
        strong = 'behemoth' in name
        deltoid = swell(.062 if strong else .165,.96 if strong else .812,
                         .364 if strong else .203,.221,.24,.19)
        dy += .06*deltoid+.039*swell(-.12,.8,0,.24,.43,.294)
        dz += .037*side*deltoid-.025*side*swell(-.123,.677,.18,.239,.181,.14)
        if strong:
            dx += .073*swell(.317,.474,.451,.306,.256,.316)
        dy += (.082 if strong else .042)*ramp(y,.457,1.143)
    elif fit == 'bird':
        long_tail = name in ('phoenix', 'fire-bird')
        dx += .052*swell(.271,.789,0,.235,.234,.273)
        dz -= .145*z*swell(.142,1.024,0,.325,.28,.29)
        dy += .089*ramp(y,.698,1.3)
        if long_tail:
            # The train is made of long narrow vanes. Extend them along
            # their shafts, without a bend where the feet meet the floor.
            train = np.array([k.startswith('Train_') for k in bones])
            xyz[:, 0] += .163*np.minimum(0., x+.253)*(weights*train[joints]).sum(1)
            dx -= .068*swell(.139,1.05,0,.24,.185,.197)
        else:
            dy += .154*ramp(abs(z),.384,1.36)
    elif fit == 'shell':
        # Lift the throat and dome the shell instead of flattening the
        # forequarters. Retain the planted toes and webbing.
        if name == 'kappa':
            dy += .16*ramp(y,.23,.774)
            dy += .055*swell(.475,.674,0,.262,.241,.307)
        else:
            # The shaman blows darts from the centre of its lips. Lift
            # the shell behind the neck, leaving the beak at release height.
            dy += .14*ramp(y,.22,.79)*ramp(x,.585,.031)
            dy += .041*ramp(y,.69,.941)
        dz -= z*.065*ramp(y,.18,.59)
    elif fit == 'mantis':
        dy += .096*ramp(y,.435,1.178)
        dx += .082*ramp(y,.635,1.244)
        dz -= .118*z*swell(0,.881,0,.297,.388,.237)
    elif fit == 'spider':
        dy += .128*swell(-.26,.778,0,.415,.46,.489)
        dy += .091*ramp(y,.34,.983)
        dx -= .061*swell(-.31,.751,0,.338,.441,.438)
    elif fit == 'tree':
        dy += .151*ramp(y,.385,1.377)
        dx += .047*np.sin(7.5*y)*ramp(y,.268,.845)
        dz -= z*.098*swell(.012,.685,0,.356,.277,.317)
    elif fit == 'tentacles':
        # Almond-shaped opening, deeper lip line and long tapered tendrils.
        dy -= (y-.906)*.213*swell(.349,.916,0,.185,.166,.218)
        dx += .048*swell(.31,1.034,0,.229,.142,.27)
        dz -= .112*z*ramp(y,1.15,.643)
        dy += .059*ramp(y,.24,.681)
    elif name == 'worldwatcher':
        # Only the inset eye is organic. The rotating rings must stay true.
        eye = (weights*(joints == list(bones).index('Skull_C'))).sum(1)
        dy -= .174*(y-.781)*eye
        dz += .071*z*eye
    else:
        # Enlarge the Wisp's glowing core inside the three bronze sails.
        core = (weights*(joints == list(bones).index('Spine_C'))).sum(1)
        dx += .08*x*core
        dy += .08*(y-.8)*core
        dz += .08*z*core

    if fit in ('dragon', 'wyvern') and name != 'lich-dragon':
        # A long finger or membrane crosses several muscle contours.
        # Attenuate these changes across the outer wing, except for the
        # Lich Dragon whose vestments join the ribs to the finger bones.
        wing = np.array([k.startswith(('Shoulder_', 'Wrist_', 'Primary_')) for k in bones])
        retained = 1.-(weights*wing[joints]).sum(1)*ramp(abs(z), .27, .425)
        dx *= retained
        dy *= retained
        dz *= retained
    xyz += np.column_stack((dx, dy, dz))*ramp(y,.105,.305)[:, None]
    for key, release in bones.items():
        if key.endswith('_muzzle'):
            distance = np.linalg.norm(src-release, axis=1)
            xyz[:] = src+(xyz-src)*ramp(distance,.042,.25)[:, None]
    np.clip(color, 0., 1., out=color)
