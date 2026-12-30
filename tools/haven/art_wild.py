"""Silhouette, cloth and colour studies for the Utopia and wandering creatures.

All distances are in fitted rig coordinates. Use the same landmarks on the
decimated version and the combat mesh so the small silhouette follows it.
"""
import numpy as np

from fauna_rig import ramp
from skin import CLOTH, FUR, METAL, TEAM

NAMES = {
    'red-dragon', 'dragonyte', 'green-dragon', 'azure-dragon',
    'thane', 'thunder-thane', 'golden-golem',
    'haspid', 'royal-haspid', 'faerie-dragon', 'gold-dragon', 'black-dragon',
    'wolf', 'bandit', 'troll', 'specter', 'banshee', 'mummy', 'mammoth',
    'gog', 'magog', 'jungle-terror', 'peasant', 'halfling', 'breeder', 'fel-breeder',
}


def _haspid(m, on, field):
    x, y, z = m.xyz.T
    # Carry the belly colour onto the underlying neck skin between scutes.
    # This profile follows the double bend from ground coil to jaw hinge.
    edge = np.interp(y, [.28, .45, .55, .7, .82, .93, 1.03, 1.15],
                     [.407, .38, .32, .18, .066, .052, .141, .27])
    front = ramp(x-edge, -.125, -.036)*ramp(abs(z), .16, .089)
    band = front*ramp(y, .23, .326)*ramp(y, 1.154, 1.06)*on('Body', 'Spine', 'Neck')
    if m.guard:
        # Across the neck hinge the coarser rings swing behind the jaw.
        # Tint the sides as well so their dark underside cannot break the band.
        upper = ramp(x-edge, -.227, -.094)*ramp(abs(z), .202, .135)
        band = np.maximum(band, upper*ramp(y, .68, .908)*ramp(y, 1.21, 1.135)*on('Neck', 'Spine'))
    royal = m.name == 'royal-haspid'
    shade = (.44, .237, .068) if royal else (.312, .185, .091)
    # A little of the old finish retains shadows between overlapping scales.
    mix = band*np.where(field == 16, .67 if m.guard else .37, .88)
    m.color += mix[:, None]*(shade-m.color)
    plate = on('Body', 'Spine', 'Neck') & (field == 16)
    m.xyz[plate, 0] += .011*band[plate]
    if m.guard:
        m.xyz[plate, 1] -= .015*band[plate]*ramp(y[plate], .817, 1.025)
        z[plate] *= 1+.123*band[plate]
    tongue = on('Pennon')
    if m.guard:
        # The map simplifier can truncate the projecting fork.
        reach = max(.01, x[tongue].max(initial=.45)-.45)
        x[tongue] += np.maximum(x[tongue]-.45, 0)*np.clip(.237/reach-1, 0, .7)
        y[tongue] -= .045*ramp(x[tongue], .449, .64)
    z[tongue] *= 1.33
    m.color[tongue] *= (1.45, 1.14, 1.08)


def _dragons(m, on, field):
    x, y, z = m.xyz.copy().T
    if m.name == 'red-dragon':
        # Draw the loop behind the heels. Lift and taper the returning
        # section, carrying the separate ivory barb with the last scute.
        tail = on('Tail', 'Train')
        bend = ramp(x, -.315, -.906)
        curl = ramp(z, .124, .407)
        m.xyz[:, 0] -= (.143*bend+.353*curl)*tail
        m.xyz[:, 1] += tail*(.011*bend-.064*curl-.12*curl*(y-.256))
        m.xyz[:, 2] -= .062*curl*tail
    elif m.name == 'dragonyte':
        # Keep the centre ridge high. Recess the spurs on the flanks to
        # separate the shoulder and haunch from the spine.
        stone = on('Body') & (field == 8)
        side = ramp(abs(z), .021, .187)
        wave = .5+.5*np.cos(34*x+4*z)
        relief = stone*ramp(y, .64, 1.12)
        m.xyz[:, 1] -= relief*(.046+.079*wave+.112*side)
        m.xyz[:, 2] *= 1-.22*relief
        m.color[stone] *= [.55, .63, .71]
        scales = on('Toe', 'Hock')*ramp(y, .33, .71)
        m.xyz[:, 2] *= 1-.044*scales
    elif m.name in ('green-dragon', 'azure-dragon'):
        # Sweep the whole fan together so the fingers stay in the membrane.
        wing = on('Shoulder', 'Wrist', 'Fan', 'Primary')
        membrane = wing & (field == 9)
        spread = wing*ramp(x, .033, -.927)
        if m.name == 'green-dragon':
            m.xyz[:, 1] += .131*spread
            m.xyz[:, 2] *= 1+.115*spread
            m.color[membrane] *= [.62, .60, .46]
            m.color[wing & ~membrane] *= [1.32, 1.41, 1.19]
        else:
            arc = np.exp(-((x+.52)/.492)**2)
            tips = ramp(y, 1.034, .451)
            leading = wing*ramp(y, .94, 1.62)
            m.xyz[:, 1] += spread*(.099+.123*arc+.14*tips)+.27*leading
            m.xyz[:, 0] -= spread*(.161-.132*tips)
            m.color[membrane] *= [1.41, 1.63, 1.7]
    elif m.name == 'faerie-dragon':
        # Open each membrane around its own root. Lift the rear lobe less
        # than the front one to keep a gap between the two scalloped tips.
        for key, pivot in m.bones.items():
            if not key.startswith('Forewing_'):
                continue
            take = on(key)
            angle = .49 if key.endswith('upper') else .29
            a, b, c = (m.xyz[take]-pivot).T
            side = np.sign(pivot[2])
            u = b*np.cos(angle)-a*np.sin(angle)
            m.xyz[take, 0] = pivot[0]+a*np.cos(angle)+b*np.sin(angle)
            m.xyz[take, 1] = pivot[1]+u*np.cos(.24)+side*c*np.sin(.24)
            m.xyz[take, 2] = pivot[2]+c*np.cos(.24)-side*u*np.sin(.24)
    elif m.name == 'gold-dragon':
        # Lengthen the existing golden locks. Their lower ends flow around
        # the shoulder in waves, with more light on the outside strands.
        hair = (field == METAL) & on('Neck', 'Skull')
        fall = hair*ramp(x, .41, -.17)*ramp(y, .48, .82)
        wave = np.sin(20*y+7*x+3*z)
        m.xyz[:, 0] += (.053*wave+.027)*fall
        m.xyz[:, 1] -= .163*fall
        m.xyz[:, 2] += z*fall*(.41+.12*wave)
        m.color[hair] *= (2.03, 2.38, 2.64)
    else:
        wing = on('Shoulder', 'Wrist', 'Fan', 'Primary')
        span = ramp(x, .135, -.83)*wing
        m.xyz[:, 1] += .26*span
        m.xyz[:, 2] += z*.078*span
        m.color[wing] = m.color[wing]*(1.55, 1.64, 1.74)+(.004, .006, .009)
        # Keep the team's cuff as a fine inlay.
        cuff = field == TEAM
        m.xyz[cuff, 1] = .174+(y[cuff]-.174)*.49
        m.color[cuff] *= .58


def _cloth(m, on, field):
    x, y, z = m.xyz.copy().T
    if m.name in ('peasant', 'bandit'):
        hood = on('Skull') & (field == CLOTH)
        nape = hood*ramp(x, .14, -.055)*ramp(y, 1.214, 1.08)
        m.xyz[:, 0] += .069*nape
        m.xyz[:, 2] -= .292*z*nape
        m.color[hood] = .66*m.color[hood]+(.018, .011, .006)
        if m.name == 'bandit':
            wrap = hood*ramp(x, .099, .223)*ramp(y, 1.111, 1.096)*ramp(y, .952, 1.045)
            m.xyz[:, 1] -= .023*wrap
            m.xyz[:, 0] -= .014*wrap
            m.color[on('Skull') & (field == 10)] *= (1.44, 1.37, 1.27)
        else:
            skirt = on('Body')*ramp(y, .691, .36)
            m.xyz[:, 2] -= .247*z*skirt
            m.xyz[:, 0] -= .364*x*skirt
            m.xyz[:, 1] += .052*skirt
            # Trim the fanned shoulder fringe as well as the belt.
            cape = on('Spine')*ramp(abs(z), .14, .31)
            m.xyz[:, 2] -= .253*z*cape
    elif m.name == 'halfling':
        # Tuck the biceps into the sleeve and thicken its outer seam,
        # easing off before the bare elbow starts to turn into the forearm.
        arm = on('Shield', 'Throw')
        sleeve = (field == CLOTH) & arm
        muscle = arm & (field == 10)
        blend = ramp(y, .64, .72)*ramp(y, .874, .805)
        width = blend*(.11*sleeve-.37*muscle)
        m.xyz[:, 0] += width*(x-.01)
        m.xyz[:, 2] += width*(z-np.sign(z)*(.144+.24*(.817-y)))
    elif m.name == 'mummy':
        # Gravity bends each loose end below the shoulder bindings.
        strip = on('Spine')*(field == CLOTH)*ramp(-x, .103, .278)*ramp(y, .948, .817)
        m.xyz[:, 0] += .076*strip
        m.xyz[:, 1] -= .122*strip*ramp(y, .16, .391)
        m.xyz[:, 2] += .016*strip*np.sin(23*y)
    else:
        # Draw the shroud back from the wrists and vary the fall of the hem.
        wail = m.name == 'banshee'
        veil = on('Mantle') & (field == CLOTH)
        lower = ramp(y, .98, .36)*veil
        m.xyz[:, 2] -= z*(.21*lower+.067*veil)
        m.xyz[:, 0] -= ramp(y, .968, .602)*veil*(.061+.04*np.sin(21*z))
        m.xyz[:, 1] += .077*lower*ramp(y, .57, .17)*(.5+.5*np.sin(29*z+7*x))
        if wail:
            bronze = on('Mantle') & (field == 13)
            m.xyz[bronze, 2] *= .87
            m.xyz[bronze, 1] = .875+.787*(y[bronze]-.875)
            m.xyz[bronze, 0] *= .875
            m.color[bronze] *= .68
        else:
            m.color[on('Prayer') & (field == 10)] *= 1.48


def _troll(m, on, field):
    x, y, z = m.xyz.copy().T
    nose = on('Skull')*ramp(x, .26, .346)*ramp(abs(z), .067, .026)*ramp(y, 1.078, 1.042)
    m.xyz[:, 0] -= .036*nose
    m.xyz[:, 1] -= .014*nose
    m.xyz[:, 2] += .136*z*nose
    locks = on('Skull', 'Jaw') & (field == FUR)
    loose = locks*ramp(y, 1.003, .688)
    m.xyz[:, 0] += loose*(.033*np.sin(26*y+27*z)-.029)
    m.xyz[:, 2] += loose*(.039*np.sin(23*y+11*x)+.167*z)
    m.color[locks] *= (.78, .78, .72)


def _gog(m, on, field):
    x, y, z = m.xyz.copy().T
    if m.name == 'magog':
        crest = on('Spine', 'Skull')*(field == 16)*ramp(y, .855, 1.034)
        m.xyz[:, 0] -= .089*crest
        m.xyz[:, 1] += .044*crest
        m.xyz[:, 2] += z*.312*crest
        hide = (field == 10)
        m.color[hide] *= (.53, .48, .55)
        # Follow the rib arc across the back.
        ridge = np.cos(112*y-27*x)*on('Spine')*ramp(y, .49, .623)*ramp(y, .96, .817)
        m.color[hide] *= 1+.26*ridge[hide, None]
        m.xyz[:, 2] += .035*z*ridge
    else:
        loin = on('Spine', 'Body')*ramp(y, .4, .571)*ramp(y, .886, .746)
        m.xyz[:, 0] -= .31*loin*(x+.085)
        m.xyz[:, 2] -= .186*loin*z
        limbs = on('Throw', 'UpperArm', 'Thigh', 'Shin')
        strength = limbs*ramp(y, .096, .26)*ramp(y, .819, .711)
        m.xyz[:, 2] -= .28*strength*(z-np.sign(z)*(.229-.146*y))
        m.xyz[:, 0] -= .243*strength*(x-.049)
        wrist = on('Throw', 'UpperArm')*ramp(y, .66, .39)
        m.xyz[:, 0] += .059*wrist
        m.xyz[:, 1] -= .048*wrist


def _pelts(m, on, field):
    x, y, z = m.xyz.copy().T
    if m.name == 'wolf':
        tail = on('Tail')
        m.xyz[:, 1] += .233*tail*ramp(y, .727, 0.)
        m.xyz[:, 2] -= .25*z*tail
        # Preserve the heavy neck ruff, tuck the flank over the hind legs.
        flank = on('Body')*ramp(x, .255, -.157)*ramp(y, .735, .396)
        m.xyz[:, 1] += .089*flank
        m.xyz[:, 2] -= .225*z*flank
    elif m.name == 'mammoth':
        coat = on('Body')
        loose = coat*ramp(y, .94, .262)
        m.xyz[:, 1] += .166*loose
        m.xyz[:, 2] -= .187*z*loose
        m.xyz[:, 0] -= .127*loose*(x+.19)
        m.color[coat] = m.color[coat]*(1.23, 1.18, 1.1)+(.009, .004, .001)
    else:
        # Ease the faceted ring towards an elliptical arc. Round only the
        # outside turn, leaving the hook and base in their original places.
        u, v = (x+.473)/.255, (y-.853)/.224
        r = np.hypot(u, v)
        tail = on('Tail')*ramp(y, .611, .78)*ramp(x, -.225, -.374)
        t = .26*tail*(1/np.maximum(.65, r)-1)
        m.xyz[:, 0] += .255*u*t
        m.xyz[:, 1] += .224*v*t
        m.xyz[:, 2] += .26*z*tail
        back = on('Body')*(field == FUR)*ramp(y, .49, .702)*ramp(x, .38, .20)
        m.xyz[:, 1] += .036*back
        m.color *= (1-.33*back)[:, None]
        ridge = on('Body')*(field == 10)*ramp(y, .865, .762)
        m.xyz[:, 1] -= .061*ridge
        m.color *= (1-.596*ridge)[:, None]


def _thane(m, on, field):
    x, y, z = m.xyz.copy().T
    braid = on('Plume')
    root = braid*ramp(y, .981, 1.086)
    m.color *= (1-.76*root)[:, None]
    m.xyz[:, 0] += .005*root
    # Keep both braids in front of the fur, with the blue plate rim visible.
    fur = on('Spine') & (field == FUR)
    edge = fur*ramp(x, -.065, .153)
    fall = fur*ramp(y, 1.054, .776)
    m.xyz[:, 0] -= .051*edge
    m.xyz[:, 1] += .105*fall-.028*edge
    m.xyz[:, 2] *= 1-.082*fall
    m.color[fur] *= [.56, .61, .65]
    if m.name == 'thunder-thane':
        m.xyz[:, 2] += braid*.018*np.sign(z)*ramp(y, 1.065, .891)
        m.color[on('Support', 'Spine') & (field == 13)] *= [1.06, 1.27, 1.57]


def _golem(m, on, field):
    # Dark bronze recesses under the raised plates. Let outward facing
    # bevels retain their light gold edges across the moving joints.
    metal = (field == 13) | (field == METAL)
    recess = ramp(m.normal[:, 1], .05, -.68)
    y = m.xyz[:, 1]
    groove = np.exp(-((y-.647)/.042)**2)*on('Spine', 'Body')
    shade = .91-.46*recess-.26*groove
    m.color[metal] *= shade[metal,None]*[.91, .95, 1.19]


def fit(m):
    def on(*prefixes):
        return np.array([b.startswith(prefixes) for b in m.bones])[m.joints[:, 0]]

    field = abs(m.uv[:, 0]) % 32
    if m.name in ('thane', 'thunder-thane'):
        _thane(m, on, field)
    elif m.name == 'golden-golem':
        _golem(m, on, field)
    elif m.name.endswith('haspid'):
        _haspid(m, on, field)
    elif m.name.endswith('-dragon') or m.name == 'dragonyte':
        _dragons(m, on, field)
    elif m.name in ('wolf', 'mammoth', 'jungle-terror'):
        _pelts(m, on, field)
    elif m.name in ('gog', 'magog'):
        _gog(m, on, field)
    elif m.name == 'troll':
        _troll(m, on, field)
    elif m.name in ('breeder', 'fel-breeder'):
        # Fit the existing team inlay into the upper lip of the shell.
        edge = field == TEAM
        x, y, z = m.xyz[edge].T
        # The map shell chords sit inside the more convex combat scutes.
        lip = .382-.091*abs(z)-4.1*z*z if m.guard else .385-3.08*z*z
        m.xyz[edge, 0] = lip+.55*(x+.58*abs(z)-.376)
        m.xyz[edge, 1] = .828+.53*(y-.844)
        m.color[edge] *= .52
    else:
        _cloth(m, on, field)
