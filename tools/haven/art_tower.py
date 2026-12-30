"""Portrait silhouettes for Academy and Necropolis, in fitted rig coordinates."""
import numpy as np


_WORKSHOP = frozenset("""
gremlin dwarf dwarf-defender obsidian-gargoyle iron-golem animated-armor snow-maiden
""".split())

NAMES = _WORKSHOP | frozenset("""
skeleton skeleton-warrior fate-weaver
gremlin-master gargoyle enchantress sorcerer mage djinn djinn-sultan naga
colossus titan zombie flesh-golem ghoul alghoul death-weaver vampire
vampire-lord wight wraith dark-knight death-knight lich arch-lich ghost-dragon
""".split())


def _ramp(x, a, b):
    t = np.clip((x-a)/(b-a), 0., 1.)
    return t*t*(3.-2.*t)


def _bell(x, w):
    return np.exp(-np.square(x/w))


def _mantle(m, owner, paint):
    # Keep the player's dye on the same surface. Carry folds and coarse nap
    # across its edge, including the backing where the cloth is double-sided.
    x, y, z = m.xyz.copy().T
    dyed = paint == 3
    if m.name == 'gremlin':
        back = owner('Body_C') & np.isin(paint, [0, 3])
        strip = back*_bell(z, .083)*_ramp(x, -.01, -.065)
        edge = _ramp(y, .713, .59)*strip
        ripple = np.sin(132*z+8*y)+.55*np.cos(258*z-6*y)
        m.xyz[:, 0] += .0025*ripple*strip
        m.xyz[:, 1] += .012*ripple*edge
        m.xyz[:, 2] += strip*(.003*ripple-.115*z)
        m.color[dyed] *= (.48+.2*ripple[dyed, None])*(1.14, 1., .78)
    else:
        cape = owner('Mantle_C')
        seam = _bell(z, .142)*cape
        wave = np.sin(102*z-12*y)+.48*np.cos(83*z+13*y)
        m.xyz[:, 0] += .008*wave*seam
        m.xyz[dyed, 0] -= .004
        m.xyz[:, 1] += _ramp(y, .39, .16)*seam*(.052+.02*wave)
        m.xyz[:, 2] -= .26*z*seam
        m.color[dyed] *= (.59+.21*wave[dyed, None])*(1.16, 1., .81)


def _workshop(m, owner, paint):
    x, y, z = m.xyz.copy().T
    if m.name in ('gremlin', 'dwarf'):
        _mantle(m, owner, paint)
    elif m.name == 'dwarf-defender':
        # Open the elbows and rotate the axe up about the grip. The fingers
        # travel with the haft and the forearm blends back into the elbow.
        for hand, arm, side in [('Grip_L', 'Forearm_L', -1), ('Sword_R', 'Elbow_R', 1)]:
            p = m.bones[hand]
            t = owner(hand)+owner(arm)*_ramp(x, -.026, .126)
            m.xyz[:, 2] += side*.070*t
            if side > 0:
                dx, dy = x-p[0], y-p[1]
                c, s = np.cos(.39), np.sin(.39)
                m.xyz[:, 0] += t*((c-1.)*dx-s*dy)
                m.xyz[:, 1] += t*((c-1.)*dy+s*dx)
        m.color[owner('Spine_C') & (paint == 0)] *= (1.36, 1.65, 2.26)
    elif m.name == 'obsidian-gargoyle':
        wing = owner('Wing_L', 'Wing_R', 'Forewing_L', 'Forewing_R')
        vein = wing & (paint == 2)
        # Edge glints on raised folds. Seat the fine channels just above
        # the wing skin where the reducer can flatten their shallow relief.
        edge = np.abs(m.normal[:, 1])**2*wing
        m.xyz[vein, 0] += .006
        m.color += edge[:, None]*(.013, .034, .072)
        m.color[vein] *= (1.52, 2.35, 2.81)
    elif m.name == 'iron-golem':
        # Blue steel on the face plate, retaining oxidation by the neck rim.
        face = owner('Skull_C')*_ramp(y, .993, 1.065)
        silver = m.color.mean(axis=1, keepdims=True)*(.85, .96, 1.04)
        m.color += face[:, None]*(silver-m.color)
        opening = face*_ramp(x, .016, .06)*_bell(y-1.082, .026)
        m.xyz[:, 1] += .32*opening*(y-1.082)
        m.xyz[:, 0] -= .006*opening*_bell(y-1.082, .01)
    elif m.name == 'animated-armor':
        # Set the enamel into the brass backplate. Follow the taper at
        # both ends of the lozenge to keep it seated on the spine.
        back = owner('Spine_C')*_ramp(-x, .05, .155)
        width = np.interp(y, [.688, .746, .861, .951], [0., .039, .063, 0.])
        reach = _ramp(y, .674, .723)*_ramp(y, .956, .908)*back
        frame = reach*_bell(abs(z)-width-.008, .015)*(paint == 13)
        m.xyz[:, 0] += reach*.009*_bell(z, .047)-.014*frame
        m.color *= 1.+frame[:, None]*(1.44, .99, .32)
        m.color[paint == 3] *= .64
    elif m.name == 'snow-maiden':
        collar = (paint == 15) & owner('Spine_C', 'Throw_L', 'Relic_R')
        shoulder = collar*_ramp(y, .852, .976)
        m.xyz[:, 1] -= .024*shoulder
        m.xyz[:, 2] += .018*np.tanh(21*z)*shoulder
        m.xyz[:, 0] += .004*shoulder
        m.color *= 1.+shoulder[:, None]*(-.24, -.09, .12)


def _bonework(m, owner, paint):
    x, y, z = m.xyz.copy().T
    if m.name == 'skeleton':
        # The hand is skinned to the forearm. Shorten the haft about the
        # hand socket and let the cutting edge drop below the shaft.
        axe = owner('Sword_R')
        dx, dy = x-m.bones['Sword_R'][0], y-m.bones['Sword_R'][1]
        blade = axe*_ramp(dx, .246, .4)
        m.xyz[:, 0] -= .249*dx*axe+.047*blade
        m.xyz[:, 1] -= .249*dy*axe+.037*blade
        m.xyz[:, 2] += .016*blade
        m.color[axe & (paint == 1)] *= (.8, .91, 1.16)
    elif m.name == 'skeleton-warrior':
        shoulder = owner('Shield_L', 'UpperArm_R')*(paint == 1)*_ramp(y, .773, .938)
        m.xyz[:, 1] -= .024*shoulder
        m.xyz[:, 2] += .008*shoulder*np.sign(z)
        iris = owner('Skull_C') & (paint == 2)
        m.xyz[iris, 0] += .005
        m.xyz[iris, 1] += .62*(y[iris]-1.0565)
        m.color[iris] *= (1., 3., 3.8)
        socket = owner('Skull_C')*_bell(y-1.056, .013)*_bell(abs(z)-.024, .012)
        m.color += (socket*_ramp(x, .113, .145))[:, None]*(.016, .085, .092)
    elif m.name == 'fate-weaver':
        # Each pennant has a different torn hem. Keep the high root fixed
        # where it loops around the leg armour.
        silk = (paint == 0)*_ramp(y, .801, .338)
        curl = np.sin(16*x+24*z)+.46*np.cos(42*x-9*y)
        tear = np.sin(49*x-16*z)+.37*np.sin(92*x+11*z)
        m.xyz[:, 0] += .03*silk*curl
        m.xyz[:, 1] += silk*(.031+.052*tear)
        m.xyz[:, 2] += silk*(.029*curl+.019*np.sin(17*y+8*x))
        m.color *= 1.+silk[:, None]*(.17+.28*tear[:, None])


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

    if m.name in _WORKSHOP:
        _workshop(m, owner, paint)
    elif m.name in ('skeleton', 'skeleton-warrior', 'fate-weaver'):
        _bonework(m, owner, paint)
    elif m.name in ('gremlin-master', 'gargoyle', 'enchantress', 'sorcerer', 'mage',
                  'djinn', 'djinn-sultan', 'naga', 'colossus', 'titan'):
        _academy(m, owner, paint)
    else:
        _undead(m, owner, paint)
    np.clip(m.color, 0., 1., out=m.color)
