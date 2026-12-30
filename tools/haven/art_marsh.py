"""Refit Stronghold and Swamp figures to the painted silhouettes in rig space."""
import numpy as np

from fauna_rig import ramp


NAMES = {
    'harpy', 'fury', 'orc', 'wolf-rider', 'centaur-warchief', 'cyclops',
    'cyclops-king', 'behemoth', 'ancient-behemoth', 'lizardman', 'kappa',
    'kappa-shaman', 'basilisk', 'greater-basilisk', 'owlbear', 'gorgon',
    'mighty-gorgon', 'hydra', 'chaos-hydra',
}


def _orbit(m, skull, mat):
    """Separate the deep-set eye from the brow without stretching the iris."""
    x, y, z = m.xyz.T
    king = m.name == 'cyclops-king'
    centre = 1.076 if king else 1.087
    # The lids and brow overlap in all three axes. Identify the small shells
    # (lids, globe, iris and highlights) by their extent in the fitted face.
    triangles = m.faces[skull[m.faces].all(axis=1)]
    a, b = triangles.ravel(), triangles[:, [1, 2, 0]].ravel()
    island = np.arange(len(x))
    while True:
        lo, hi = np.minimum(island[a], island[b]), np.maximum(island[a], island[b])
        if np.array_equal(lo, hi):
            break
        np.minimum.at(island, hi, lo)
        island = island[island]
    inside = skull & (abs(z) < .032) & (abs(y-centre) < .030) & (x > .143)
    np.logical_and.at(inside, island, inside.copy())
    eye = inside[island]
    brow = skull & ~eye & (mat == 10)
    lift = brow * ramp(x, .106, .164) * ramp(abs(z), .076, .012)
    lift *= np.exp(-((y-centre-.013)/.029)**2)
    y += .015*lift
    x -= .010*lift
    x[eye] += .012 - .010*ramp(abs(z[eye]), .010, .029)
    z[eye] *= 1.14
    m.color[eye] *= (2.18, 1.94, 1.68)
    if king:
        y[skull & (mat == 1)] += .007
        # Restore volume across the weathered slab's thin axis, leaving
        # the long diagonal between the hands at its fitted length.
        rock = mat == 14
        axis = np.array([.377, -.701, -.605])
        thickness = (m.xyz[rock] - (.424, .779, .116)) @ axis
        m.xyz[rock] += 1.15 * thickness[:, None] * axis
        y[rock] -= .024


def _many_heads(m):
    # Progressively bend each stem, carrying jaws and skull together above
    # its upper bend. Sink the hard basal rings into an uneven neckline.
    x, y, z = m.xyz.T
    chaos = m.name == 'chaos-hydra'
    if chaos:
        lifts = {'L_2': (-.145, -.045), 'L_1': (.058, .042), 'C_0': (.063, .115),
                 'R_1': (-.126, -.036), 'R_2': (.108, .050)}
    else:
        lifts = {'L_2': (-.22, .102), 'C_0': (.022, .094), 'R_2': (.122, -.061)}
    p = m.xyz.copy()
    for tail, (dx, dy) in lifts.items():
        joint = np.array([key in ('Neck_'+tail, 'Skull_'+tail, 'Jaw_'+tail)
                          for key in m.bones])
        reach = (joint[m.joints] * m.weights).sum(1)
        reach *= ramp(y, .685, m.bones['Skull_'+tail][1] + .025)
        p[:, 0] += dx * reach
        p[:, 1] += dy * reach
    collar = (m.joints[:, 0] == 0) * ramp(x, -.22, .06) * ramp(y, .51, .93)
    p[:, 1] -= collar * (.104 + .076*np.cos(z*16 + .6))
    p[:, 0] -= .035*collar
    m.xyz[:] = p


def fit(m):
    x, y, z = m.xyz.T
    mat = np.rint(-m.uv[:, 0]).astype(int) % 32
    name = m.name

    def on(*groups):
        return np.array([k.startswith(groups) for k in m.bones])[m.joints[:, 0]]

    if name in ('harpy', 'fury'):
        wing = on('Wing', 'Unfurl', 'Fan', 'Forewing', 'Primary')
        if name == 'harpy':
            # Leave a gap between the high wrist and the cheek.
            z += np.sign(z)*.050*wing*ramp(y, .48, 1.11)*ramp(abs(z), .10, .235)
            toe = on('Toe')
            x -= .18*toe*ramp(y, .19, .05)*(x+.106)
            z -= .16*toe*(z-np.sign(z)*.117)
            m.color[toe & (mat == 3)] *= .32
        else:
            # Twist the broad fan from the wrist. The primaries sweep
            # almost edge-on to the viewer during the downstroke.
            depth = wing*ramp(y, 1.09, .47)
            a = .59*depth
            u = (x+.108)*(1.-.14*depth)
            v = abs(z)-.336
            side = np.sign(z)
            x[wing] = (u*np.cos(a)+v*np.sin(a)-.108)[wing]
            z[wing] = (side*(v*np.cos(a)-u*np.sin(a)+.336))[wing]
            m.color[wing] = (.55*m.color[wing])/(1+6*m.color[wing])

    elif name == 'orc':
        for side, sign in (('L', -1), ('R', 1)):
            calf = on('Shin_'+side, 'Hoof_'+side)
            t = ramp(y, .063, .29)
            taper = calf * ramp(y, .035, .131) * ramp(y, .347, .25)
            x -= .19*taper*(x - (m.bones['Hoof_'+side][0]*(1-t) + .036*t))
            z -= .255*taper*(z - (.136+.018*t)*sign)

    elif name == 'wolf-rider':
        bib = on('Rider') & (mat == 4)
        trim = bib*ramp(x, -.176, -.024)
        y += trim*np.maximum(.962-y, 0)*.59
        x -= .024*trim*ramp(y, .96, .82)
        m.color[on('Rider') & (mat == 7)] *= (1.45, 1.53, 1.48)
        m.color[on('Neck') & (mat == 4)] *= (1.28, 1.46, 1.72)

    elif name == 'centaur-warchief':
        shell = on('Mantle') & ((mat == 7) | (mat == 1))
        y[shell] = .94+.66*(y[shell]-.94)
        z[shell] *= .87
        x[shell] = .208+.91*(x[shell]-.208)
        apron = on('Body') & ((mat == 7) | (mat == 3))
        shorten = apron*ramp(x, .14, -.06)*ramp(y, .69, .39)
        y += .087*shorten
        z *= 1-.118*shorten
        m.color[apron] *= (.81, 1.14, 1.22)

    elif name.startswith('cyclops'):
        _orbit(m, on('Skull'), mat)

    elif name == 'behemoth':
        # The two inner hooks lead, while the little claw curves inwards.
        distance = abs(z)-.463
        end = on('Grip') * ramp(x, .429, .63)
        curl = end * ramp(y, .52, .258)
        x += .040*end - .085*curl**2 - .056*end*(distance/.229)**2
        y += .052*end*(distance/.229)**2 - .042*curl*np.cos(distance*13-.66)
        z += end * distance*.18

    elif name == 'ancient-behemoth':
        fleece = on('Spine') & (mat == 4)
        length = fleece*ramp(x, .01, -.29)*ramp(y, 1.26, .725)
        y -= length*(.187+.037*np.sin(29*z))
        z *= 1-.10*length
        # Fade the pale nap to warm skin below the haunches.
        hide = on('Thigh', 'Spine', 'UpperArm') & (mat == 10)
        frost = hide*ramp(x, .094, -.12)*ramp(y+.031*np.cos(69*z+9*y), .35, .76)
        m.color[:] *= 1+frost[:, None]*np.array([.62, 1.39, 2.03])
        m.color[fleece] *= (1.21, 1.28, 1.35)

    elif name == 'lizardman':
        cape = on('Spine') & (mat == 16)
        trim = cape*ramp(y, .65, .967)
        z *= 1-.22*trim
        y -= .072*trim*ramp(abs(z), .048, .157)
        x -= .042*trim*ramp(x, .054, .165)
        throat = cape & (abs(z) < .105) & (x > .069)
        m.color[throat] *= (1.61, 1.48, 1.32)

    elif name == 'kappa':
        dome = on('Spine')
        x += .23*dome*np.maximum(0., -.13-x)
        y -= .24*dome*np.maximum(0., y-.446)
        m.color[dome] *= (.79, 1.14, .87)
        m.color[dome & (mat == 1)] *= .78
        # The frog's rear haunches are almost as wide as the shell.
        z *= 1+.115*on('Thigh')*ramp(y, .141, .40)

    elif name == 'kappa-shaman':
        face = on('Skull', 'Jaw', 'Gaze')
        snout = face*ramp(x, .387, .638)*ramp(y, .866, .738)
        z *= 1+.18*snout
        # Taper the gape towards the tip. Preserve the lower cheek at the
        # hinge and move the mouth lining along with the lower lip.
        jaw = (m.joints == tuple(m.bones).index('Jaw_C'))
        y += (m.weights*jaw).sum(1)*.056*ramp(x, .524, .680)
        x -= .56*face*np.maximum(0., x-.554)
        beak = on('Skull') & (mat == 0) & (y < .795)
        m.color[beak] *= (.28, .46, .41)
        m.color[on('Jaw') & (mat == 17)] *= (.40, .49, .45)

    elif name == 'basilisk':
        # Keep the contact patches fixed. Carve light between the shanks.
        for pair, centre in enumerate((.373, -.029, -.359)):
            leg = np.array([key.endswith('_'+str(pair)) for key in m.bones])[m.joints[:, 0]]
            narrow = leg*ramp(y, .07, .226)*ramp(y, .70, .495)
            x -= .24*narrow*(x-centre)
            z *= 1-.075*narrow
        reach = on('Neck', 'Skull', 'Jaw')*ramp(y, .58, .893)
        y += .106*reach
        x += .043*reach

    elif name == 'greater-basilisk':
        hood = on('Neck', 'Plume')*ramp(y, .676, 1.05)*ramp(x, .606, .323)
        x -= .156*hood
        y += .053*hood
        z *= 1+.166*hood
        tail = on('Tail')*ramp(x, -.52, -1.02)
        x += .123*tail
        y -= .116*tail*ramp(y, .249, .769)

    elif name == 'owlbear':
        # Fan out the outermost digits from the wrist of the raised paw.
        hook = on('Hock_R_fore')*ramp(x, .665, .872)
        width = z-.334
        z += .352*hook*width
        y += hook*(.074*(width/.14)**2 - .044)
        x -= hook*(.057*(width/.14)**2 + .090*ramp(y, .49, .30))
        m.color[on('Hock_R_fore') & (mat == 1)] *= (1.62, 1.66, 1.86)
        ankle = on('Hock_L_fore')*ramp(y, .024, .077)*ramp(y, .205, .091)
        z += .18*ankle*(z+.219)

    elif name == 'gorgon':
        beard = (on('Ram', 'Skull') & (mat == 4)) | (on('Ram', 'Jaw') & (mat == 11))
        y += .66*beard*np.maximum(.88-y, 0)
        z *= 1-.17*beard
        jaw = on('Skull', 'Jaw')
        short = jaw*ramp(y, 1.16, .975)
        x -= .31*short*np.maximum(x-.601, 0)
        y += .20*short*np.maximum(1.-y, 0)
        z *= 1+.164*short
        m.color[on('Ram') & (mat == 1)] *= (1.21, 1.58, 1.48)

    elif name == 'mighty-gorgon':
        # Pass alternating rows of wine and verdigris through one another.
        plate = (mat == 1) & on('Body', 'Haunch', 'Ram', 'Foreleg')
        overlap = x + .087*np.cos(40*y+17*abs(z)) + .065*np.sin(26*abs(z))
        copper = ramp(overlap, .174, -.232)
        tint = np.array([.50, 1.02, 1.04]) + copper[:, None]*[1.07, -.59, -.53]
        blend = plate*ramp(x, -.47, -.26)*ramp(x, .446, .112)
        luma = m.color.mean(axis=1, keepdims=True)
        m.color[:] += blend[:, None]*(luma*tint-m.color)

    elif name in ('hydra', 'chaos-hydra'):
        _many_heads(m)
