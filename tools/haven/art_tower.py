"""Portrait silhouettes for Academy and Necropolis, in fitted rig coordinates."""
import numpy as np


NAMES = frozenset("""
gremlin-master gargoyle enchantress sorcerer mage djinn djinn-sultan naga
colossus titan zombie flesh-golem ghoul alghoul death-weaver vampire
vampire-lord wight wraith dark-knight death-knight lich arch-lich ghost-dragon
""".split())


def _ramp(x, a, b):
    t = np.clip((x-a)/(b-a), 0., 1.)
    return t*t*(3.-2.*t)


def _bell(x, w):
    return np.exp(-np.square(x/w))


def _vortex(p):
    # Gather the wisps around a common sinuous spine. Ease into the broad
    # ribbon at the waist, then taper both the radius and the strand width.
    x, y, z = p.T.copy()
    t = _ramp(y, .57, .025)
    u = _ramp(y, .58, .01)
    width = 1.-.71*u
    p[:, 0] = -.106 + (x+.106)*width + t*(.020 + .066*np.sin(14*y+.55))
    p[:, 2] = z*width + .032*t*np.sin(13*y)
    p[:, 1] = y - .041*np.sin(np.pi*np.clip(y/.56, 0., 1.))


def _monument(m, owner, paint):
    xyz, color = m.xyz, m.color
    x, y, z = xyz.T.copy()
    chest = owner('Body_C') & (paint == 1)
    # Pull in the outer corners. Round out the shallow upper plane of the
    # pectoral, blending up to the neck socket.
    front = .90*_ramp(x, .005, .103) * chest
    pec = _bell(y-.882, .073)
    xyz[:, 0] += front * (.014*_bell(y-.921, .036) -
                         .031*pec*(.58+.42*_ramp(abs(z), .042, .092)))
    xyz[:, 1] += .008*front*pec*_ramp(abs(z), .051, .114)
    neck = owner('Spine_C') & (paint == 1)
    root = _ramp(y, 1.041, .97) * neck * (.22 if m.name == 'titan' else .90)
    xyz[:, 0] -= .012*root
    xyz[:, 2] *= 1.-.105*root
    color[neck, :3] *= (.88, .88, .88)
    if m.name == 'titan':
        # The crest follows the helmet. Preserve the buried end of the neck.
        head = owner('Plume_C', 'Skull_C')
        xyz[head, 1] -= .026
        xyz[neck, 1] -= .026*_ramp(y[neck], .967, 1.065)


def _academy(m, owner, paint):
    xyz, color = m.xyz, m.color
    x, y, z = xyz.T.copy()
    if m.name == 'gremlin-master':
        # Lift the brass star with the brim. Tilt around the back of the cap.
        cap = owner('Skull_C') & np.isin(paint, [1, 7])
        xyz[cap, 1] += .006+.116*(x[cap]-.06)
        eye = owner('Skull_C')*_bell(x-.267, .036)*_bell(y-.894, .015)*_bell(abs(z)-.04, .026)
        xyz[:, 1] += .75*(y-.894)*eye
        xyz[:, 0] += .007*eye
        color[:, :3] *= 1.+2.45*eye[:, None]
    elif m.name == 'gargoyle':
        arm = owner('Fist_L', 'Fist_R')
        shoulder = _bell(y-.766, .098)*arm
        xyz[:, 2] *= 1.-.122*shoulder
        xyz[:, 1] -= .044*_ramp(y, .69, .918)*_ramp(abs(z), .11, .33)*arm
        xyz[:, 0] -= .033*shoulder
        elbow = _bell(y-.505, .098)*owner('Fist_L', 'Fist_R', 'Forearm_L', 'Forearm_R')
        xyz[:, 2] += .154*elbow*(z-np.sign(z)*.24)
        xyz[:, 0] += .158*elbow*(x-.104)
    elif m.name == 'enchantress':
        skirt = owner('Mantle_C')
        # Sweep the pleats back together, blue in the shadow of each fold.
        t = _ramp(y, .68, .06)*skirt
        xyz[:, 0] -= t*(.082+.115*x+.044*np.cos(15*z+6*y))
        xyz[:, 2] *= 1.+t*(.09+.062*np.sin(9*y+6*x))
        blue = _ramp(y[skirt], .71, .17)
        color[skirt, :3] *= 1.+blue[:, None]*(-.57, -.31, .06)
    elif m.name in ('sorcerer', 'mage'):
        fur = owner('Spine_C') & (paint == 4)
        drape = _ramp(y[fur], 1.026, .79)
        middle = _ramp(x[fur], .02, .108)*_bell(z[fur], .12)
        xyz[fur, 1] += drape*(.049-.013*middle) - .020*_ramp(y[fur], .90, 1.04)
        xyz[fur, 0] -= .021*middle + .012*drape
        xyz[fur, 2] *= 1.+.18*middle
        color[fur, :3] *= (.64-.24*middle[:, None])*(.92, .91, .99)
        if m.name == 'mage':
            beard = owner('Skull_C') & (paint == 4)
            color[beard, :3] *= (1.32, 1.28, 1.18)
            xyz[beard, 0] += .012*_ramp(y[beard], 1.044, .99)
    elif m.name in ('djinn', 'djinn-sultan'):
        smoke = owner('Tail_C', 'Train_C')
        tail = xyz[smoke]
        _vortex(tail)
        xyz[smoke] = tail
    elif m.name == 'naga':
        for side in ('Sword_R_high', 'Sword_L_high'):
            grip = owner(side) & (paint == 7)
            origin = m.bones[side]
            # Widen the leather radially around its sloped centre line.
            axis = np.array([.22, 1., .48*np.sign(origin[2])])
            axis /= np.linalg.norm(axis)
            p = xyz[grip]-origin
            xyz[grip] += .30*(p-(p@axis)[:, None]*axis)
            color[grip, :3] *= (2.5, 1.9, 1.5)
    else:
        _monument(m, owner, paint)


def _crawlers(m, owner, paint):
    xyz, color = m.xyz, m.color
    x, y, z = xyz.T.copy()
    back = owner('Spine_C')
    flank = back*_bell(x+.062, .223)*_bell(y-.835-.47*x, .172)
    # Sink portions of the arches under the musculature. Introduce a
    # different rhythm on each side of the spine.
    wave = .5+.5*np.sin(49*x+12*y+6*z)
    xyz[:, 0] += .011*flank*np.sin(24*x+10*z)
    xyz[:, 2] *= 1.-(.044+.136*wave)*flank
    xyz[:, 1] -= .039*wave*flank*_ramp(y, .703, .949)
    skin = (paint == 10) * flank
    bruising = _bell(y-.826-.39*x, .214)*back*_bell(x+.071, .225)*(paint == 10)
    color[:, :3] += (bruising*(.53+.41*wave))[:, None]*((.053, .031, .022)-color[:, :3])
    color[:, :3] *= 1.+skin[:, None]*wave[:, None]*(-.20, -.30, -.32)
    if m.name == 'alghoul':
        spine = back & (paint == 14)
        tip = np.maximum(y[spine]-.933-.45*x[spine], 0.)
        xyz[spine, 1] -= .4*tip
        xyz[spine, 0] += .32*tip
        color[spine, :3] *= (.71, .65, .61)


def _spider(m, owner, paint):
    xyz, color = m.xyz, m.color
    x, y, z = xyz.T.copy()
    # The ivory relief faces forward and up from the abdominal dome.
    field = owner('Tail_C')*_ramp(x+y, .68, .967)*_bell(z, .202)*_bell(x-y+1.32, .39)
    xyz[:, 0] += .066*field
    xyz[:, 1] += .069*field
    color[:, :3] *= 1.+field[:, None]*(1.21, 1.12, .94)
    # Taper the bulge of each knee into the adjacent shin.
    for joint, point in m.bones.items():
        if joint.startswith('Wrist_'):
            p = xyz-point
            xyz -= .181*_bell(np.linalg.norm(p, axis=1), .159)[:, None]*p


def _undead(m, owner, paint):
    xyz, color = m.xyz, m.color
    x, y, z = xyz.T.copy()
    if m.name == 'zombie':
        # The long trailing locks are layers of torn cloth below the hair.
        cloth = owner('Spine_C') & (paint == 0)
        back = _ramp(x, .02, -.124)*cloth
        xyz[:, 0] += .042*back
        xyz[:, 1] += back*_ramp(y, .976, .697)*(.076+.052*np.sin(42*z))
        xyz[:, 2] += back*(.023*np.sin(17*y)+.037*np.tanh(29*z))
        color[:, :3] *= 1.+back[:, None]*(-.20, -.08, -.04)
        hair = owner('Skull_C') & (paint == 4)
        xyz[hair, 1] += .058*_ramp(y[hair], 1.064, .884)
    elif m.name == 'flesh-golem':
        upper = owner('Spine_C', 'Fist_L', 'Fist_R')
        joint = upper*_bell(y-.882, .12)*_ramp(abs(z), .129, .283)
        xyz[:, 2] *= 1.-.076*joint
        xyz[:, 1] -= .052*joint*_ramp(y, .812, .971)
        xyz[:, 0] -= .037*upper*_ramp(x, .111, .24)*_bell(y-.85, .132)
        xyz[:, 1] -= .043*upper*_ramp(y, .89, 1.031)*_ramp(-x, .0, .068)
        # Discolouration around the raised sutures bridges both skin tones.
        graft = upper*(paint == 10)*_bell(abs(z)-.19+.016*np.sin(y*63), .064)
        scar = graft*(.56+.35*np.sin(117*y+67*x+24*z))
        pigment = np.array([.044, .019, .011])
        color[:, :3] += scar[:, None]*(pigment-color[:, :3])
    elif m.name in ('alghoul', 'ghoul'):
        _crawlers(m, owner, paint)
    elif m.name == 'death-weaver':
        _spider(m, owner, paint)
    elif m.name in ('vampire', 'vampire-lord'):
        collar = owner('Spine_C') & (paint == 0)
        rise = np.maximum(y[collar]-.939, 0.)
        xyz[collar, 1] -= .56*rise
        xyz[collar, 0] += .27*rise
        color[collar, :3] *= (.75, .88, .92)
        skull = owner('Skull_C')
        teeth = skull & (paint == 14) & (y < 1.061)
        xyz[teeth, 1] = 1.045+.53*(y[teeth]-1.045)
        xyz[teeth, 0] -= .004
        hair = skull & (paint == 4)
        xyz[hair, 0] -= .043*_ramp(y[hair], 1.124, 1.03)*_ramp(x[hair], -.08, .069)
        if m.name == 'vampire-lord':
            hands = owner('Fist_C')
            xyz[hands, 0] += .027*_ramp(x[hands], .11, .191)
    elif m.name == 'wight':
        trail = (paint == 0)*_ramp(y, .64, .08)
        t = np.sin(19*z+5*y)+.31*np.cos(35*z+2*y)
        xyz[:, 0] += trail*(.079*t-.047)
        xyz[:, 2] += trail*(.018*np.sin(5*x+3*y)+.078*z)
        xyz[:, 1] += trail*(.025+.023*t)*_ramp(y, 0., .12)
    elif m.name == 'wraith':
        fingers = owner('Cast_L', 'Cast_R') & (paint == 14)
        light = .63+.37*np.clip(m.normal[fingers, 1], -1., 1.)
        color[fingers, :3] += light[:, None]*(.053, .061, .073)
        hood = owner('Skull_C') & (paint == 0)
        color[hood, :3] *= (1.3, 1.35, 1.44)
    elif m.name == 'death-knight':
        cloth = owner('Rider_C') & (paint == 0)
        t = .84*_ramp(x, -.16, -.493)*cloth
        xyz[:, 0] += t*(.037*np.cos(29*z+5*y)+.019*np.sin(12*y+6*z))
        xyz[:, 1] += t*(.034+.041*np.sin(18*z+3*y))
        xyz[:, 2] += t*(.038*np.sin(9*y)-.161*z)
        color[cloth, :3] *= (.61, .83, .91)
    elif m.name == 'ghost-dragon':
        struts = owner(*(b for b in m.bones if b.startswith('Primary_'))) & (paint == 8)
        color[struts, :3] *= (1.19, 1.27, 1.28)
    else:
        # Tilt about the existing socket so the hand still wraps the shaft.
        joust = m.name == 'dark-knight'
        weapon = owner('Joust_C', 'Pennon_C') if joust else owner('Relic_C')
        pivot = m.bones['Joust_C' if joust else 'Relic_C']
        axis = np.array([.7, 0., -.714])
        axis /= np.linalg.norm(axis)
        up = np.array([0., 1., 0.])
        angle = -.397 if joust else .314
        local = xyz[weapon]-pivot
        h = (local@up)[:, None]
        u = (local@axis)[:, None]
        xyz[weapon] += (np.cos(angle)-1.)*(h*up+u*axis)+np.sin(angle)*(h*axis-u*up)
        if joust:
            color[weapon & (paint == 0), :3] *= (1.8, 1.9, 2.)


def fit(m):
    if m.name not in NAMES:
        return
    names = list(m.bones)
    paint = np.abs(m.uv[:, 0]) % 32

    def owner(*keys):
        return np.isin(m.joints[:, 0], [names.index(k) for k in keys])

    if m.name in ('gremlin-master', 'gargoyle', 'enchantress', 'sorcerer', 'mage',
                  'djinn', 'djinn-sultan', 'naga', 'colossus', 'titan'):
        _academy(m, owner, paint)
    else:
        _undead(m, owner, paint)
    np.clip(m.color, 0., 1., out=m.color)
