"""Portrait-specific contours in bind space. Leave all animation sockets alone."""
import numpy as np

from skin import v


def proportions(m, family):
    p = np.array(m.xyz)
    joints = np.asarray(m.bones)[:,0]
    names = [name for name,_,_ in m.joints]
    x,y,z = p.T

    def region(*prefixes):
        return np.array([s.startswith(prefixes) for s in names])[joints]

    def pivot(name):
        return m.joints[names.index(name)][2]

    def fit(mask,c,scale):
        p[mask] = c+(p[mask]-c)*scale

    def bell(coord,centre,width):
        return np.exp(-((coord-centre)/width)**2)

    def ramp(coord,start,end):
        t = np.clip((coord-start)/(end-start),0,1)
        return t*t*(3-2*t)

    # Pull the muscle belly toward its line of action, preserving the ends
    # at each joint. Leave boots, all grips, blades and shields untouched.
    def taper(prefixes,amount):
        for i,(name,_,root) in enumerate(m.joints):
            if not name.startswith(prefixes):
                continue
            tip = next((q for _,parent,q in m.joints if parent==i),None)
            if tip is None:
                continue
            idx = joints==i
            axis = tip-root
            local = p[idx]-root
            t = (local@axis)/(axis@axis)
            radial = local-t[:,None]*axis
            weight = amount*bell(t,.63,.41)
            p[idx] -= weight[:,None]*radial

    if family in ('scout','witch','medusa','raider'):
        mask = region('Skull_C_elf','Plume')
        c = pivot('Skull_C_elf')
        size = dict(scout=(.83,.89,.82), witch=(.86,.94,.87),
                    medusa=(.91,.96,.93), raider=(.79,.83,.8))[family]
        fit(mask,c+v(0,.068),size)
        # A long sternum and a clear separation at the clavicles. Maintain
        # the draw line of the crossbow and avoid shifting the arrow tip.
        torso = region('Spine','Body' if family!='raider' else 'Rider')
        waist = bell(y,.636 if family!='raider' else .804,.146)
        z[torso] *= 1-.105*waist[torso]
        x[torso] *= 1-.103*waist[torso]
        taper(('Thigh','Shin','UpperArm','Cast','Support','DrawArm','Elbow'),.144)
        if family in ('witch','scout'):
            reach = 1-ramp(x,.094,.29)
            z *= 1-(.10 if family=='witch' else .065)*ramp(y,.21,.77)*reach
            y += .042*ramp(y,.06,.57)*reach
        elif family=='medusa':
            # A long sweep up from the coils into the waist.
            reach = 1-ramp(x,.096,.264)
            y += .045*ramp(y,.23,.55)*reach
            z *= 1-.092*ramp(y,.46,.91)*reach

    if family in ('reptile','raider'):
        head = region('Skull_C','Jaw') & ~region('Skull_C_elf')
        c = pivot('Skull_C')
        fit(head,c,(.96,.79,.78) if family=='reptile' else (.84,.79,.79))
        y[head] -= .046*ramp(x[head],c[0],c[0]+.31)
        taper(('Thigh','Shin'),.205)
        if family=='reptile':
            taper(('UpperArm','Elbow'),.217)
            # Forward pitch of the blind dome and long swept nape.
            z *= 1-.129*bell(y,.53,.44)
            x += .074*ramp(y,.733,1.08)
            y += .071*ramp(y,.047,.50)-.052*ramp(x,.062,.41)*ramp(y,.68,.89)
        else:
            # A longer shank under the saddle and a narrower throat.
            z[region('Neck')] *= .858
            y += .089*ramp(y,.044,.48)

    if family=='minotaur':
        head = region('Skull','Jaw')
        c = pivot('Skull_C')
        # Carry the muzzle closer to the brisket without shortening the
        # spread of the horns. Reinforce the upward hook at each tip.
        horn = head*ramp(abs(z),.176,.298)
        x[head] = c[0]+.782*(x[head]-c[0])
        z *= 1-.203*head+.254*horn
        y[head] = c[1]+.027+.785*(y[head]-c[1])
        y += .066*horn*ramp(y,c[1]+.026,c[1]+.163)
        fit(region('Ram'),c,(.89,.91,.84))
        taper(('Support','Forearm'),.173)
        taper(('Shin','Thigh'),.108)
        z *= 1-.084*bell(y,.762,.213)
        # Plant the cloven feet farther apart.
        z *= 1+.17*ramp(y,.722,.185)
        y += .064*ramp(y,.13,.674)

    if family=='cat':
        jungle = m.name.startswith('jungle')
        c = pivot('Skull_C')
        head = region('Skull','Jaw')
        jaw = region('Jaw')
        # Open the lower jaw behind the canines. Broaden the zygoma but
        # taper the pale pads below it, narrowing the nose in front view.
        y[jaw] -= .049*ramp(x[jaw],c[0]+.082,c[0]+.271)
        z[head] *= 1-.165*ramp(x[head],c[0]+.166,c[0]+.298)
        fit(head,c,(.833,.841,.846) if jungle else (.885,.893,.897))
        taper(('Haunch','Hock','Foreleg'),.175)
        z *= 1-.116*bell(x,-.098,.219)
        y += (.034 if jungle else .083)*ramp(y,.05,.444)
        x *= 1+.079*ramp(-x,0,.4)
        if jungle:
            y -= .068*ramp(x,.233,.576)*ramp(y,.128,.432)
        else:
            y -= .079*ramp(x,.248,.578)*ramp(y,.324,.826)
            x += .064*ramp(x,.181,.537)

    if family=='eye':
        # Flatten the brow into the deep hood of the shell. Constrict the
        # sides of the skull and give the lower tentacles more reach.
        face = region('Gaze','Jaw')
        y -= .025*face*bell(y,.906,.084)*ramp(x,.22,.38)
        z *= 1-.121*face*bell(y,.75,.32)
        y += .043*ramp(y,.06,.643)*(1-ramp(x,.207,.396))
        x += .053*region('Thigh')*ramp(y,.593,.1)

    if family=='horror':
        fit(region('Skull','Plume'),v(.105,1.15),(.81,.939,.804))
        taper(('UpperArm','Elbow','Thigh'),.263)
        # Spindle torso behind the ribs and drawn-out tendon limbs.
        z *= .9-.079*bell(y,.61,.276)
        x *= 1-.127*bell(y,.637,.308)
        y += .109*ramp(y,.08,.729)

    m.xyz = list(p)
    m.angle_normals = True
