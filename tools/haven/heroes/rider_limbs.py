"""Fit the harness over tapered limbs. Keep fingers and toes in bind space."""
from math import cos, sin, pi

import numpy as np

from skin import BOOT, CLOTH, DARK, FUR, LIGHT, MAIL, METAL, X, Y, Z, colour, unit, v
from roster.sylvan_detail import cord

HIDE = 7
SKIN = 10
BARBED = ('ebony', 'blade', 'queen', 'wraith')


def mold(m, j, a, b, near, paint, finish, profile, n=18):
    """Elliptical sections with independent radii across and along the limb."""
    m.loft(j, paint, [(a + (b-a)*t, r, w, c[0] if c else paint)
                      for t,r,w,*c in profile], n, finish, b-a, near)


def shell(m, j, a, b, front, pigment, edge, rows, arc=1.94, finish=METAL, peak=.18):
    """Fold a dished, ridged plate around the limb, with a returned edge."""
    axis = unit(b-a)
    normal = unit(front - axis * np.dot(axis, front))
    side = np.cross(axis, normal)
    n = 20
    paint = colour(pigment)
    for k, (t, r, w, offset) in enumerate(rows):
        for i in range(n+1):
            u = 2*i/n-1
            crest = (1-abs(u))**3
            if finish==METAL:
                # Shallow hollows on either side leave a hammered arris.
                crest += .078*sin(2.4*pi*abs(u))**2*(1-abs(u))
            p = a + t*(b-a) + axis*offset*crest
            p += normal*r*(cos(u*arc) + peak*crest) + side*w*sin(u*arc)
            shade = paint*(.77 + .26*cos(u*pi) + .37*crest)
            if k in (0,len(rows)-1) or i in (0,n):
                shade = colour(edge)*.75
            elif finish==METAL and i in (1,n-1):
                shade *= .41
            p_idx = m.point(j,p,shade,finish)
            if k and i:
                v0 = p_idx-n-2
                m.tris.extend([(v0,v0+1,p_idx),(v0,p_idx,p_idx-1)])
    start = len(m.xyz)-len(rows)*(n+1)
    for k in (0,len(rows)-1):
        row = m.xyz[start+k*(n+1):start+(k+1)*(n+1)]
        cord(m,j,edge,row,.0018,finish,7,1)
    for i in (0,n):
        row = [m.xyz[start+k*(n+1)+i] for k in range(len(rows))]
        cord(m,j,pigment,row,.0019,finish,7,1)


def boot(m, foot, ankle, s, plate, trim, metal, cut, skin):
    """Last the shoe over the instep and ball of the foot before turning out the toe."""
    first = len(m.xyz)
    bare = cut in ('steel','lich')
    finish = METAL if metal or cut=='steel' else SKIN if bare else HIDE
    leather = skin if bare else plate if metal else '593725'
    end = .098 if bare else .141 if cut=='ebony' else .128
    m.loft(foot,leather,[(ankle+v(x,h),r,w) for x,h,r,w in [
        (-.036,-.013,.018,.013),(-.027,-.004,.032,.024),
        (.001,.004,.041,.03),(.024,-.003,.034,.029),
        (.055,-.01,.027,.031),(.08,-.015,.022,.035),
        (end-.013,-.015,.019,.027),(end,-.014,.009,.012)]],
        18,finish,X,Y,smooth=3)
    if bare:
        for i in range(5):
            a = ankle + v(.079,-.022,s*(i-2)*.011)
            cord(m,foot,skin,[a,a+v(.014,.004),a+v(.036-.003*i,.001),
                              a+v(.039-.003*i,-.002)],
                 [.008,.0075,.006,.003],finish,9,2)
    else:
        # A cut heel and a continuous rand with an arch under the midfoot.
        p = ankle+v(-.009,-.043)
        m.loft(foot,BOOT,[(p-.007*Y,.027,.028,'211813'),(p,.028,.029),
                          (p+.007*Y,.028,.028,'77513e')],26,HIDE)
        for offset,h,paint in [(-.039,.006,'281d1a'),(-.034,.003,'805436')]:
            m.loft(foot,paint,[(ankle+v(x,offset+rise),h,w) for x,w,rise in [
                (-.037,.01,0),(-.028,.026,0),(-.003,.031,0),(.03,.03,.004),
                (.065,.035,0),(.092,.036,0),(.116,.029,.002),(end,.011,.007)]],
                16,HIDE,X,Y,smooth=2)
        if metal:
            for i in range(4):
                p = ankle + v(.003+.023*i,-.006-.004*i)
                h = .043-i*.006
                shell(m,foot,p,p+.034*X,Y,plate,trim,[
                    (0,h,.033,0),(.16,h+.002,.035,0),
                    (.85,h-.004,.036,.002),(1,h-.005,.037,.003)],2.04)
            shell(m,foot,ankle+v(.092,-.018),ankle+v(end,-.017),Y,plate,trim,[
                (0,.025,.038,0),(.18,.026,.038,0),(.66,.022,.032,.002),
                (.92,.015,.022,.002),(1,.009,.013,.001)],2.42)
            if cut in BARBED:
                m.vane(foot,ankle+v(.052,-.007),ankle+v(.153,-.031),
                       .024,Y,plate,trim,METAL,.11)
        else:
            for side in (-1,1):
                cord(m,foot,'9a6b45',[ankle+v(x,h,side*w) for x,h,w in [
                    (-.023,-.023,.017),(.016,-.024,.02),(.059,-.027,.023),
                    (.084,-.027,.028),(.105,-.027,.022),(.117,-.027,.011)]],
                     .0017,HIDE,7,2)
            # Cupped heel counter, toe cap and keeper over the arch.
            shell(m,foot,ankle-v(.037,.013),ankle+v(.018,-.013),Y,BOOT,'875935',[
                (0,.021,.019,0),(.26,.033,.029,0),(.79,.034,.032,0),
                (1,.029,.032,-.004)],2.22,HIDE,.03)
            shell(m,foot,ankle+v(.073,-.015),ankle+v(end,-.014),Y,'70442b','b78251',[
                (0,.024,.036,.007),(.18,.025,.037,.006),(.7,.021,.033,0),
                (.94,.016,.022,0),(1,.011,.013,0)],2.32,HIDE,.035)
            shell(m,foot,ankle+v(.015,-.007),ankle+v(.048,-.01),Y,BOOT,'aa7955',[
                (0,.039,.032,.004),(.17,.04,.034,.004),(.75,.033,.034,.002),
                (1,.032,.033,0)],2.37,HIDE,.03)
    base = ankle + v(.063,-.048)
    path = [base+v(0,t,z*s) for t,z in
            ((.089,0),(.071,.029),(.037,.042),(.002,.042),(0,.02),
             (0,-.02),(.002,-.042),(.037,-.042),(.071,-.029),(.089,0))]
    cord(m,foot,trim,path,.0045,METAL,9,2)
    # Turn shoe and iron out from the knee. The instep carries the weight.
    # Keep the heel under the calf and flare the leather over the ball.
    def fitted(p):
        x,y,z = (p-ankle).T
        length = .94 if cut in ('leaf','druid','tusk') else .982
        width = 1.048+.117*np.exp(-((x-.093)/.066)**2)
        turn = .389 if cut in ('leaf','raider','tusk') else .307
        return ankle + np.stack((length*x-turn*s*z,1.08*y-.045*x,
                                 width*z+turn*s*x),axis=-1)
    m.xyz[first:] = list(fitted(np.asarray(m.xyz[first:])))
    return fitted(base+.089*Y)


def outer_greave(m,j,heel,knee,z,cut,plate,trim,armoured):
    """Work over the outer calf, before the assembled harness is fitted."""
    from rider_armour import forged, stud
    axis=unit(knee-heel)
    front=unit(X-axis*axis[0])
    def at(t,r,a):
        return heel+t*(knee-heel)+r*(cos(a)*front+sin(a)*z)
    if armoured:
        if cut in BARBED:
            path = [at(t,r,a) for t,r,a in [
                (.16,.032,.87),(.45,.042,.98),(.64,.048,1.22),
                (.81,.049,1.65),(.93,.057,1.86),(1.091,.066,2.38)]]
            forged(m,j,plate,trim,path,[.001,.008,.014,.021,.022,.0008],z,.59,22)
            path = [at(t,r,a) for t,r,a in [
                (.74,.046,1.58),(.872,.051,1.11),(.96,.055,.83),
                (1.055,.052,.59),(1.17,.071,.51)]]
            forged(m,j,plate,trim,path,[.001,.014,.025,.02,.0006],front+z,.59,20)
        else:
            path=[at(t,r,.73) for t,r in [
                (.09,.031),(.29,.034),(.54,.043),(.688,.042),(.76,.042)]]
            cord(m,j,trim,path,[.001,.0017,.0019,.0015,.0006],METAL,7,3)
            for t in (.684,.792,.9):
                stud(m,j,at(t,.044,1.2),trim,.0035)
        return
    # Turn a thin wrap diagonally across the vamp. The rangers use pale
    # thonging. Stronghold boots are reinforced with broader rawhide.
    leaf=cut=='leaf'
    for sign in (-1,1):
        for i in range(3):
            path=[]
            for a in np.linspace(-1.,1.,21):
                t=.244+.179*i+.102*sign*a
                r=np.interp(t,[.12,.24,.52,.7,.835],[.032,.036,.048,.049,.052])
                path.append(at(t,r+.0025+.0016*sign,.56+1.54*a))
            cord(m,j,'a87b4f' if leaf else '855b3a',path,.0032 if leaf else .0057,HIDE,8,2,
                 'd2a877' if leaf else 'b08b61')
    if leaf:
        q=at(.824,.054,1.11)
        stud(m,j,q,trim,.008)
        stud(m,j,q+.006*z,'456154',.0047)


def legs(m, root, seat, width, s, plate, cloth, trim, cut, skin, armoured, robed, skirt):
    hip = seat+v(.003,.004,s*.082)
    # Knees hug the saddle roll. The stirrup hangs below the rider's hip,
    # farther back on the rangers and higher on the broad-backed wolves.
    ranger = cut=='leaf'
    wolf = cut in ('raider','tusk')
    # Draw the knee into the roll and allow the heel to hang behind it.
    # Skirted riders sit farther forward, inside the cut of the robe.
    knee = seat+v(.175 if robed else .197 if wolf else .19,
                  -.132 if robed else -.104 if wolf else -.12,
                  s*(width+(.051 if robed else .042)))
    heel = seat+v(.105 if robed else .041 if ranger else .064 if wolf else .078,
                  -.352 if robed else -.328 if wolf else -.371,s*(width+.046))
    thigh = m.bone('Thigh',root,hip,s,'hero')
    if robed:
        skirt(m,thigh,seat,width,s,cut,cloth,trim)
        if cut in ('djinn','priest','veil','frost','spirit'):
            return
    shin = m.bone('Shin',thigh,knee,s,'hero')
    foot = m.bone('Hoof',shin,heel,s,'hero')
    z = s*Z
    if robed:
        mold(m,shin,heel,heel+v(.019,.209,-.048*s),z,
             skin if cut in ('lich','steel') else BOOT,METAL if cut=='steel' else HIDE,
             [(-.09,.017,.024),(0,.022,.024),(.12,.028,.03),(.22,.024,.027),
              (.48,.036,.041),(.77,.039,.043),(1,.032,.035)])
        if cut not in ('lich','steel'):
            for h in (.014,.044,.089):
                q=heel+v(.09*h,h,-.22*h*s)
                w=.031+h*.1
                mold(m,shin,q,q+.013*Y,z,'624636',HIDE,
                     [(0,w,w+.003),(.16,w+.002,w+.005),(.9,w+.002,w+.005),(1,w,w+.003,trim)])
        iron=boot(m,foot,heel,s,plate,trim,False,cut,skin)
        cord(m,shin,BOOT,[iron,iron+v(-.013,.064,-.021*s),knee-.029*z],
             [.007,.008,.01],HIDE,9,3)
        return
    material = METAL if armoured else HIDE
    trouser = '35333a' if armoured else '443935' if ranger else '4f3326'
    calf = plate if armoured else '573a27'
    exposed = cut=='tusk'
    start = len(m.xyz)
    m.loft(thigh,skin if exposed else trouser,[
        (hip+t*(knee-hip)+rise*Y,r,w) for t,r,w,rise in [
        (-.16,.045,.045,0),(.05,.068,.07,.002),(.25,.073,.067,.004),
        (.44,.069,.061,.006),(.63,.061,.056,.003),(.79,.054,.049,0),
        (.89,.047,.044,-.001),(.98,.043,.043,0),(1.07,.037,.036,0),
        (1.136,.018,.02,0),(1.145,.009,.01,0)]],
        28,SKIN if exposed else MAIL if armoured else HIDE,knee-hip,Y,smooth=3)
    if armoured:
        # Trumpet each successive lame over its neighbour. Leave the inside
        # of the thigh uncovered where the leg closes on the saddle.
        for i in range(6):
            a = hip+(.115+i*.128)*(knee-hip)
            r = (.075,.078,.074,.066,.059,.054)[i]
            shell(m,thigh,a,a+.179*(knee-hip),Y+.49*z,plate,trim,[
                (0,r-.007,r-.005,0),(.18,r-.004,r-.004,0),(.48,r,r,.001),
                (.87,r+.001,r+.001,.003),(1,r+.002,r+.001,.003)],1.74,peak=.035)
        p = knee-.13*(knee-hip)+.059*z
        m.oval(thigh,trim,p,(.011,.013,.005),16,METAL)
    elif not exposed:
        # Compressed leather creases behind the knee. Lift the ridge of each
        # fold while keeping the front smooth across the kneecap.
        p = np.asarray(m.xyz[start:])-hip
        axis = unit(knee-hip)
        t = p@axis/np.linalg.norm(knee-hip)
        h = (p-np.outer(p@axis,axis))
        phase = 73*t-56*h[:,1]+21*s*h[:,2]
        ripple = (.063*np.cos(phase)+.031*np.sin(phase*1.72))*np.exp(-((t-.815)/.185)**2)
        m.xyz[start:] = list(hip+p+ripple[:,None]*h)
        normal=unit(z-unit(knee-hip)*np.dot(unit(knee-hip),z))
        cord(m,thigh,'805f44',[hip+t*(knee-hip)+r*normal for t,r in [
            (.23,.067),(.38,.065),(.5,.06),(.68,.054),(.81,.048)]],.0014,HIDE,8,2)
    if wolf or ranger:
        for i in range(3):
            a = hip+(.12+i*.101)*(knee-hip)
            r = .072+.004*sin(1.7*i)
            shell(m,thigh,a,a+.148*(knee-hip),Y+.55*z,
                  '51422b' if ranger else '873f26',trim if ranger else '6e3b23',[
                  (0,r-.003,r,0),(.24,r,r,0),(.83,r+.002,r+.004,.01),
                  (1,r+.003,r+.004,.017)],1.57,HIDE,.041)
    # Give the calf a fuller back, the ankle a defined tendon and the knee a bend.
    shin_start = len(m.xyz)
    mold(m,shin,heel,knee,z,skin if exposed else trouser if not armoured else calf,
         SKIN if exposed else material,[
        (-.066,.022,.027),(.03,.024,.026),(.14,.026,.027),(.2,.025,.028),
        (.33,.029,.035),(.53,.037,.044),(.62,.039,.045),(.72,.038,.044),
        (.82,.033,.038),(.9,.034,.038),(.98,.036,.04),(1.064,.03,.031),
        (1.123,.013,.014)],26)
    if armoured:
        shell(m,shin,heel,knee,X,plate,trim,[
            (.04,.03,.027,-.012),(.073,.032,.029,-.011),(.19,.031,.028,0),
            (.38,.036,.034,0),(.59,.045,.04,0),(.73,.043,.039,.014),
            (.77,.042,.038,.021)],1.84,peak=.24)
        shell(m,shin,heel,knee,X+.18*z,plate,trim,[
            (.78,.043,.038,-.015),(.82,.046,.039,-.012),(.93,.049,.044,0),
            (.99,.051,.046,.004),(1.04,.05,.046,.005),(1.09,.043,.045,.009),
            (1.13,.029,.041,.013),(1.145,.021,.037,.015)],2.14,peak=.117)
        for t,r in ((.67,.045),(.77,.044)):
            shell(m,shin,heel,knee,X+.13*z,plate,trim,[
                (t,r,.039,-.012),(t+.026,r+.002,.041,-.011),
                (t+.1,r+.004,.042,-.006),(t+.132,r+.005,.043,-.004)],2.07,peak=.2)
        # A low, curved wing protects the outside of the joint. Carry the
        # contour back over the shin instead of capping it with a round boss.
        shell(m,shin,heel,knee,z-.24*X,plate,trim,[
            (.85,.036,.027,-.006),(.91,.047,.033,-.006),
            (.97,.05,.04,0),(1.014,.051,.04,.003),(1.06,.046,.036,.012),
            (1.095,.039,.027,.014)],1.18,peak=.11)
        m.oval(shin,trim,knee-.011*X+.056*z,(.007,.007,.004),14,METAL)
        cord(m,shin,trim,[heel+t*(knee-heel)+r*X for t,r in
             ((.13,.038),(.39,.045),(.59,.055),(.75,.053))],
             [.0005,.0016,.002,.001],METAL,7,3)
        if cut in BARBED:
            m.vane(shin,knee+.044*X-.02*Y,knee+v(.069,.069),.02,X,plate,trim,METAL,.19)
            if cut=='ebony':
                cord(m,shin,'ef300c',[heel+.038*X,heel+.51*(knee-heel)+.055*X,
                      heel+.71*(knee-heel)+.055*X],[.001,.0035,.001],LIGHT,7,2)
    else:
        mold(m,shin,heel,knee,z,'61432f',HIDE,[
            (.055,.024,.028),(.13,.027,.03),(.22,.028,.032),(.36,.032,.038),
            (.55,.041,.046),(.69,.042,.047),(.77,.044,.048,'986e44'),
            (.79,.044,.048),(.86,.042,.046),(.88,.045,.048,trim)])
        shell(m,shin,heel,knee,X+.4*z,'724b31','a98050',[
            (.18,.032,.029,-.01),(.24,.034,.031,-.01),(.52,.047,.042,0),
            (.71,.047,.044,.01),(.79,.05,.045,.022)],1.52,HIDE,.05)
        # Rolled cuff slants towards the back of the knee.
        shell(m,shin,heel,knee,.65*X+z,'63402c','bd8350',[
            (.738,.044,.048,-.011),(.754,.048,.05,-.012),
            (.85,.046,.05,.012),(.876,.05,.052,.016)],1.94,HIDE,.04)
        for i in range(5):
            t = .225+.095*i
            r = min(.044,.032+i*.0037)
            for sign in (-1,1):
                p = heel+t*(knee-heel)+r*z
                cord(m,shin,'ce9c67',[p+sign*.012*X,p+.014*Y+.004*z,
                                      p-sign*.012*X+.026*Y+.002*z],.0018,HIDE,7,2)
    outer_greave(m,shin,heel,knee,z,cut,plate,trim,armoured)
    for t,r in ((.09,.027),(.72,.041)):
        a = heel+t*(knee-heel)
        if armoured:
            shell(m,shin,a,a+.045*(knee-heel),-X,BOOT,'483127',
                  [(0,r+.004,r,0),(.13,r+.007,r+.001,0),
                   (.9,r+.007,r+.001,0),(1,r+.004,r,0)],1.65,HIDE,.01)
        else:
            mold(m,shin,a,a+.046*(knee-heel),z,BOOT,HIDE,
                 [(0,r,r+.004),(.11,r+.002,r+.006),(.92,r+.002,r+.006),(1,r,r+.004)])
        m.oval(shin,trim,a+(r+.002)*z,(.005,.004,.002),10,METAL)
    # Fit the whole greave, straps included, over the bulge behind the tibia.
    direction = knee-heel
    points = np.asarray(m.xyz[shin_start:])-heel
    t = points@direction/np.dot(direction,direction)
    calf = np.exp(-((t-.615)/.213)**2)
    ankle = np.exp(-((t-.081)/.101)**2)
    relief = points-t[:,None]*direction
    radius = (-.022 if ranger else .015)+.094*calf+.125*ankle
    if not armoured:
        # Compression gathers below the knee, and in front of the ankle.
        phase = 59*t+48*relief[:,0]+21*s*relief[:,2]
        folds = .069*np.exp(-((t-.182)/.143)**2)+.061*np.exp(-((t-.961)/.087)**2)
        radius += folds*(np.sin(phase)+.42*np.sin(1.69*phase))
    points += radius[:,None]*relief
    points[:,0] -= .018*calf+.003*np.exp(-((t-.226)/.147)**2)
    points[:,2] += s*(.009*calf+.007*np.exp(-((t-.86)/.13)**2))
    m.xyz[shin_start:]=list(points+heel)
    stirrup=boot(m,foot,heel,s,plate,trim,armoured,cut,skin)
    # Strap rides against the inner calf, not the front of the greave.
    cord(m,shin,BOOT,[stirrup,heel+v(.043,.056,-s*.014),
                      heel+.4*direction-.031*z,heel+.695*direction-.039*z,
                      knee+v(-.028,.002,-s*.039),seat+v(.017,-.023,width*s)],.006,HIDE,8,3)


FREE = unit(v(.552,-.832,.036))
ACROSS = unit(np.cross(Z,FREE))
BACK = np.cross(FREE,ACROSS)
GRIP = v(-.05,-.027,-.004)


def digit(m,j,path,across,r,skin,finish,trim):
    """Place knuckles, flattened finger pads and nails along a flexed digit.

    Each path goes through the metacarpal, both interphalangeal joints and
    the fingertip. Orient every cross-section across the bend of the joint.
    """
    base = colour(skin)
    glove = finish==METAL
    nail = .96*base+v(.24,.147,.122)*base.max()
    edge = colour(trim)
    # Centreline index, half breadth, dorsal depth, crease shading.
    sections = [
        (0,1.12,.96,.78),(1,1.12,1.09,1.),(2,.896,.88,1.),
        (2.7,.98,1.04,1.),(3,1.044,1.12,1.),(3.35,1.,1.04,.96),
        (3.62,.925,.94,.81),(4,.872,.875,1.),(5,.851,.87,.99),
        (5.65,.929,.98,1.),(6,.945,.94,.91),(6.26,.856,.85,.66),
        (6.6,.839,.799,.94),(7,.809,.786,.99),(7.7,.79,.769,1.),
        (8,.724,.709,1.),(8.4,.613,.621,1.),(8.73,.468,.463,.995),
        (8.922,.304,.305,1.),(9,.114,.116,.93)]
    n=20
    first=len(m.xyz)
    caps=[]
    for row,(t,width,height,shading) in enumerate(sections):
        i=min(8,int(t))
        w=t-i
        chord=path[i+1]-path[i]
        a=.5*(path[i+1]-path[max(0,i-1)]) if i else chord
        b=.5*(path[min(9,i+2)]-path[i]) if i<8 else chord
        # A smooth bend across the intermediate phalanx lets the nail lie
        # nearly tangent to the staff, with the pad pressed into the wrap.
        p=path[i]+chord*w*w*(3-2*w)+w*(1-w)*((1-w)*a-w*b)
        tangent=unit(6*w*(1-w)*chord+(1-w)*(1-3*w)*a+w*(3*w-2)*b)
        dorsal=unit(np.cross(tangent,across))
        side=np.cross(dorsal,tangent)
        if glove and row in (3,4,5,8,9,10,12,13,14):
            caps.append((p,side,dorsal,width,height))
        for k in range(n):
            angle=2*pi*k/n
            x,y=cos(angle),sin(angle)
            # Round the corners, keeping dorsal planes wide and pads flat
            # against the shaft. Plate gauntlets have crisper folded edges.
            power=.82 if glove else .958
            u=np.copysign(abs(x)**power,x)
            v1=np.copysign(abs(y)**power,y)
            tint=base*(shading if glove else .39+.61*shading)*(.77+.24*y)
            if not glove:
                # Deeper shadow between compressed fingers, with continuous
                # highlights across the joints rather than bright bands.
                tint*=1.-.352*abs(x)**5
                # Rosy knuckles and warm nail beds break the continuous
                # highlight running along each closed finger.
                tint*=1+v(.082,-.098,-.11)*max(0.,y)*cos(pi*t/3)**6
                v1*=1.+.117*max(0.,-y)*sin(pi*t/3)**2
            if glove:
                if y>=0 and row in (4,9,13):
                    tint=.42*edge+.58*tint
                if row in (6,11):
                    tint=base*.39
                elif y>0:
                    v1*=1.13
            elif y>0 and 6.6<=t<=8.73:
                if abs(x)<(.46 if t in (6.6,8.73) else .75):
                    tint=nail*(.78+.29*y)
                    if t==6.6:
                        tint*=.71
                    v1=.711+.31*y
            point=p+r*(width*u*side+height*v1*dorsal)
            m.point(j,point,tint,finish)
        if row:
            m.join(first+(row-1)*n,n)
    last=len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])
    if glove:
        # Three small cop plates, each with a bevel rolled over the joint.
        for i,(p,side,dorsal,w,h) in enumerate(caps):
            start=len(m.xyz)
            for a in range(11):
                angle=.31+.252*a
                lift=.12 if i%3==1 else .018
                q=p+r*(side*cos(angle)*(w+.086)+dorsal*sin(angle)*(h+.143+lift))
                tint=edge if i%3==2 or a in (0,10) else base*1.16
                m.point(j,q,tint,METAL)
            if i%3:
                m.join(start-11,11)
                del m.tris[-2:]


def palm(m,j,q,held,skin,finish,trim):
    """Spread the metacarpals over the thigh or close them around the banner shaft."""
    glove = finish == METAL
    if held:
        rings = [(-.065,-.038,-.005,.014,.013),(-.052,-.026,-.004,.019,.016),
                 (-.043,-.018,-.003,.022,.018),(-.036,-.011,-.006,.026,.017),
                 (-.028,-.006,-.013,.029,.015),(-.021,-.002,-.018,.031,.013),
                 (-.014,.000,-.022,.031,.01),(-.005,.000,-.023,.026,.006)]
        m.loft(j,skin,[(q+v(x,y,z),h,w) for x,y,z,h,w in rings],20,finish,X,Y,smooth=2)
        # Fleshy heel of the palm extends around the near side of the grip.
        m.loft(j,skin,[(q+v(x,y,z),h,w) for x,y,z,h,w in [
            (-.051,-.026,.002,.013,.012),(-.042,-.014,.005,.016,.014),
            (-.033,-.006,.009,.02,.014),(-.025,-.002,.013,.023,.011),
            (-.018,.001,.017,.024,.008),(-.012,.003,.019,.016,.005)]],
            18,finish,X,Y,smooth=2)
        thumb = [q+v(x,y,z) for x,y,z in [
            (-.044,-.016,.005),(-.036,-.004,.014),(-.027,.007,.019),
            (-.019,.013,.022),(-.011,.015,.026),(-.003,.014,.03),
            (.005,.01,.033),(.009,.005,.034),(.012,.001,.033),(.014,-.004,.032)]]
        digit(m,j,thumb,unit(Y+.22*X-.33*Z),.0101,skin,finish,trim)
    else:
        wrist=q-.041*FREE
        base=q+.011*FREE
        m.loft(j,skin,[(q+FREE*t+BACK*h,w,d) for t,h,w,d in [
            (-.058,.001,.014,.012),(-.046,0,.019,.016),(-.035,0,.02,.015),
            (-.023,.001,.022,.014),(-.01,.002,.026,.013),
            (.003,.002,.029,.012),(.011,.001,.029,.01),(.017,-.001,.025,.007),
            (.02,-.002,.02,.004)]],20,finish,FREE,ACROSS,smooth=2)
        thumb = [q+t*FREE+u*ACROSS+h*BACK for t,u,h in [
            (-.036,.01,-.003),(-.022,.017,-.005),(-.014,.024,-.007),(-.008,.027,-.009),
            (.001,.032,-.013),(.008,.033,-.016),(.013,.034,-.02),(.018,.034,-.024),
            (.022,.034,-.029),(.023,.034,-.031)]]
        digit(m,j,thumb,ACROSS,.0095,skin,finish,trim)
        if glove:
            shell(m,j,wrist,base,BACK,skin,trim,[
                (-.24,.022,.024,0),(-.13,.023,.024,0),(.13,.02,.023,0),
                (.52,.017,.028,0),(.79,.015,.031,0),(.95,.013,.031,.005)],1.69,peak=.09)
    for i in range(4):
        r = (.0082,.0084,.0076,.0065)[i]
        u = (.022,.0063,-.0087,-.0223)[i]
        if held:
            # The middle fingertip reaches farthest around the shaft. The
            # shorter fourth and fifth fingers finish higher on its curve.
            length=(.912,1.,.871,.694)[i]
            end=(-.007,-.012,-.005,.004)[i]
            path=[]
            for h,(x,z) in enumerate([
                    (-.017,-.022),(-.003,-.024),(.011,-.023),(.021,-.016),
                    (.024,-.006),(.023,.006),(.02,.015),(.012,.021),
                    (end+.005,.022),(end,.0215)]):
                t=h/9
                y=u*(1.074-.151*t)+(.006-.00135*i)*sin(pi*t)-.016*t+.00135*i*t
                # Vary the knuckle positions along the arc. A shorter little
                # finger closes under the others, angled towards the wrist.
                angle=(.018,.199,.037,-.238)[i]*sin(pi*t)
                path.append(q+v(x*cos(angle)-z*sin(angle)-(1-length)*.014*sin(pi*t),
                                y,.94*(z*cos(angle)+x*sin(angle))+.0015*(i-1)*sin(pi*t)))
            digit(m,j,path,-Y,r*1.02,skin,finish,trim)
        else:
            p = base+u*ACROSS+FREE*(.003-.001*i*i)-.001*abs(1-i)*BACK
            length = (.92,1.,.903,.749)[i]
            path = [p+t*length*FREE+(.64*u*t-(.008+.001*i)*(t/.05)**2)*ACROSS+
                    h*(.63+.14*i)*BACK for t,h in [
                    (-.012,-.002),(.003,.002),(.014,.002),(.023,.001),(.029,-.001),
                    (.037,-.006),(.043,-.012),(.047,-.019),(.049,-.025),(.049,-.029)]]
            if glove:
                cord(m,j,skin,[p-.032*FREE+.011*BACK,p-.008*FREE+.012*BACK,
                               p+.007*FREE+.008*BACK],[.002,.005,.006],METAL,8,2,trim)
            else:
                cord(m,j,skin,[q-.033*FREE+.33*u*ACROSS+.013*BACK,
                     q-.008*FREE+.73*u*ACROSS+.014*BACK,p+.008*BACK],
                     [.001,.002,.003],SKIN,8,3)
            digit(m,j,path,ACROSS,r,skin,finish,trim)


def sleeve(m,upper,j,start,a,b,z,k,paint,edge,cut,open_arm):
    """Pattern a single sleeve across the bent arm. The lower hem hangs from the wrist."""
    upper_axis = unit(a-start)
    lower_axis = unit(b-a)
    # Let the hem hang vertically on a raised arm and trail past the elbow on the near one.
    long = cut in ('warlock','priest','royal','steel','druid','spirit','veil')
    depth = {'warlock':.182,'priest':.162,'druid':.172,'veil':.207,
             'spirit':.173,'royal':.149,'steel':.129}.get(cut,.027)
    trailing = .086 if z[2]>0 else .034
    count = 64
    if open_arm:
        paint,edge='612e63','bd955d'
        mold(m,upper,start,a,z,edge,METAL,[
            (.577,.035,.037),(.585,.039,.04),(.602,.04,.041,'f1cc86'),
            (.64,.037,.039),(.7,.036,.038),(.726,.038,.039,'efd095'),
            (.742,.037,.038),(.754,.033,.035)],28)
    rows = [(-.32,.038),(-.24,.037),(-.17,.036),(-.09,.036)] if open_arm else [
        (-.94,.05),(-.8,.051),(-.69,.048),(-.56,.047),(-.38,.043),(-.25,.04),(-.14,.043)]
    rows += [(0,.039),(.075,.042),(.14,.042),(.22,.044),(.29,.042),(.35,.04),
             (.43,.038),(.5,.038),(.565,.036),(.625,.035),(.67,.034),(.716,.033),
             (.758,.033),(.786,.034),(.818,.033),(.84,.032),(.865,.032),(.887,.032),
             (.908,.032),(.92,.032),(.922,.029),(.908,.028),(.86,.026)]
    for row,(t,r) in enumerate(rows):
        start_idx = len(m.xyz)
        c = a+t*((a-start) if t<0 else (b-a))
        if abs(t)<.25:
            c += (.25-abs(t))**2*((b-a)-(a-start))
        w = min(1.,max(0.,.5+t*2.35))
        axis = unit(upper_axis*(1-w)+lower_axis*w)
        front = unit(z-axis*np.dot(axis,z))
        side = np.cross(axis,front)
        joint = upper if w==0 else j if w==1 else (upper,j,w)
        drape = max(0.,t)**1.64
        inside = row>=len(rows)-3
        pigment = paint
        if row in (len(rows)-5,len(rows)-4,len(rows)-10):
            pigment=edge
        elif cut=='priest' and row in range(len(rows)-9,len(rows)-5):
            pigment='42739b'
        for i in range(count):
            angle = i*pi*2/count
            normal = front*cos(angle)+side*sin(angle)
            down = (.5-.5*np.dot(normal,Y))**1.46
            # Wide, closely spaced compression folds at the elbow open towards the cuff.
            wave = 27*t+1.55*sin(angle*2+2*t)+3.6*cos(angle)
            fold = sin(wave)*.63+.41*cos(wave*1.52)
            wrinkle = .108*fold*np.exp(-((t-.18)/.57)**2)
            drop = down*drape*(1+.076*sin(5*angle+.9*t)+.06*cos(3*angle-2*t))
            # Ease in a bell below the elbow and carry its underside over
            # the lap. The near cuff must fall outside the draped skirt.
            flare = drape*(.019+.019*down) if long else .005*drape
            p = c+(r*k+flare)*normal*(1+wrinkle+.044*sin(6*angle-3*t))
            p += drop*(-depth*Y-trailing*X)+drape*.009*front*sin(5*angle+2*t)
            if long and z[2]>0:
                p += drop*.054*z
            p += .01*drape*cos(3*angle+1.3)*lower_axis
            shade = colour(pigment)*(.8+.14*fold+.086*cos(5*angle) if not inside else .44)
            m.point(joint,p,shade,CLOTH)
        if row:
            m.join(start_idx-count,count)
        if row in (len(rows)-10,len(rows)-4):
            path = m.xyz[start_idx:]+[m.xyz[start_idx]]
            # Save the loop until after the sleeve, keeping adjacent loft indices consecutive.
            if row==len(rows)-10:
                inner = path
            else:
                outer = path
    for path in (inner,outer):
        cord(m,j,edge,path,.0016,METAL,6,1)
    if not open_arm:
        mold(m,j,a,b,z,paint,CLOTH,[
            (.58,.028*k,.032*k),(.79,.024*k,.026*k),(.93,.021*k,.024*k),
            (.95,.022*k,.025*k,edge),(.98,.021*k,.024*k),(1,.019*k,.022*k)])


def bracer(m,j,a,b,z,k,cut,plate,trim):
    """Leather underlayer, laced leaf guard or overlapping rawhide bands."""
    leaf = cut=='leaf'
    n=28
    r0 = (.038 if leaf else .041)*k
    r1 = (.022 if leaf else .024)*k
    axis=unit(b-a)
    front=unit(z-axis*np.dot(axis,z))
    side=np.cross(axis,front)
    def radius(t):
        return r1+(r0-r1)*(.5+.5*cos(pi*t))+.005*sin(pi*t)
    def surface(t,angle,h):
        return a+t*(b-a)+(radius(t)+h)*(front*cos(angle)+side*sin(angle))
    for lo,hi in ((.17,1.),(.15,.202),(.875,.913),(.95,.997)):
        base=plate if lo==.17 else '6b4932'
        if lo==.17:
            # Lining puckers under the laces. Keep the inner wrist visible
            # on the raised arm, where the stiffer guard ends out of sight.
            for row,t in enumerate(np.linspace(lo,hi,29)):
                index = len(m.xyz)
                for i in range(40):
                    u=2*pi*i/40
                    fold=sin(41*t+2.6*cos(u)+sin(4*u))
                    m.point(j,surface(t,u,.0025+.0017*fold),colour(base)*(.78+.18*fold),HIDE)
                if row:
                    m.join(index-40,40)
        else:
            mold(m,j,a,b,z,base,HIDE,[(t,radius(t)+h,radius(t)+h,c) for t,h,c in [
                (lo,.002,trim),(lo+.012,.005,base),(hi-.017,.005,base),(hi,.003,trim)]],n)
    for sign in (-1,1):
        cord(m,j,'a27250',[surface(t,pi+.41*sign,.005) for t in np.linspace(.2,.87,15)],
             .002,HIDE,7,2)
    for t in np.linspace(.215,.756,5):
        for sign in (-1,1):
            point=surface(t,pi+.335*sign,.005)
            m.oval(j,trim,point,(.004,.004,.004),12,METAL)
            path=[surface(t+.116*u,pi+sign*.335*(1-2*u),.006+.001*sign)
                  for u in np.linspace(0,1,7)]
            cord(m,j,'bc8a59',path,.0021,HIDE,7,1)
    for i in range(3):
        t=.19+i*.22
        shell(m,j,a,b,z,plate,trim,[
            (u,radius(u)+h,radius(u)+h,d) for u,h,d in [
                (t,.004,-.01),(t+.038,.006,-.005),(t+.2,.005,.006),(t+.235,.006,.008)]],
            1.53,HIDE,.04)
        if leaf:
            for sign in (-1,1):
                cord(m,j,trim,[surface(t+.21*u/12,sign*(u/6-1)*.84,.007)
                                 for u in range(13)],.00125,METAL,6,1)
        else:
            for sign in (-1,1):
                m.oval(j,trim,surface(t+.14,sign*.91,.006),(.0038,.0038,.0036),10,METAL)
            # Short transverse riveted straps bridge each panel.
            for row,(u,d,c) in enumerate([(-.036,.006,'30211a'),(-.029,.011,'9b6946'),
                    (0,.011,'66432d'),(.027,.011,'956845'),(.036,.006,'39241a')]):
                index=len(m.xyz)
                for a0 in np.linspace(-1.78,1.78,23):
                    m.point(j,surface(t+.089+u+.042*sin(a0+.62*i),a0,d),c,HIDE)
                if row:
                    m.join(index-23,23)
                    del m.tris[-2:]
            for a0 in (-.68,.22,.93):
                q=surface(t+.089+.042*sin(a0+.62*i),a0,.011)
                m.oval(j,'c79458',q,(.004,)*3,12,METAL)
    if leaf:
        # Two long, recurved veins meet at the wrist.
        for sign in (-1,1):
            chain=[surface(.16+.71*u,sign*(.09+.52*sin(pi*u)),.009)
                   for u in np.linspace(0,1,21)]
            cord(m,j,'b49059',chain,.0016,METAL,7,2)


def vambrace(m,j,elbow,wrist,normal,cross,plate,trim,cut):
    """Relief forged over the outside half of the forearm."""
    from rider_armour import forged, stud
    axis = unit(wrist-elbow)
    def at(t,r,offset=0):
        return elbow+t*(wrist-elbow)+r*normal+offset*cross
    if cut in BARBED:
        # Two long swept flanges lock into a ridge along the ulna.
        length = .111 if cut=='ebony' else .057 if cut=='blade' else .036
        edge = '898795' if cut=='ebony' else trim
        for sign in (-1,1):
            path=[at(.89,.031),at(.68,.035,.01*sign),at(.51,.037,.021*sign),
                  at(.33,.041,.028*sign),at(.21,.045,.031*sign),
                  at(.1,.057,.032*sign),at(.06,.069,.036*sign)-axis*length]
            forged(m,j,plate,edge,path,[.001,.01,.015,.021,.022,.014,.0008],
                   normal+sign*.38*cross,.57,26)
        path=[at(.97,.03),at(.73,.035),at(.51,.042),at(.32,.048),
              at(.18,.053),at(.12,.068),at(.09,.086)-axis*length*.53]
        forged(m,j,plate,edge,path,[.001,.009,.014,.019,.022,.014,.0006],normal,.56,22)
        if cut=='ebony':
            cord(m,j,'bd240e',[at(.76,.039),at(.56,.048),at(.34,.058),
                 at(.19,.064)], [.0004,.0019,.0023,.0004],LIGHT,7,4)
    else:
        for sign in (-1,1):
            path=[at(t,r,d*sign) for t,r,d in [(.315,.041,.022),(.431,.036,.021),
                  (.605,.032,.016),(.74,.03,.01),(.862,.029,.004)]]
            forged(m,j,plate,trim,path,[.001,.005,.006,.003,.001],
                   normal+.44*sign*cross,.35,18)
            for q in (at(.36,.042,.022*sign),at(.72,.029,.016*sign)):
                stud(m,j,q,trim,.0032)
        if cut=='sun':
            q=at(.121,.057)
            for i in range(8):
                a=i*pi/4
                d=cos(a)*axis+sin(a)*cross
                m.vane(j,q+.004*d,q+.017*d-.006*normal,.0029,normal,
                       'c78b38','d9b560',METAL,.07)
            stud(m,j,q,'d6a043',.006)


def sculpt_arm(m,upper,lower,start,elbow,wrist,paint,finish,k,cut,robed,armoured):
    """Sweep one skin from the deltoid through the elbow to the carpus.

    The flexion axis stays fixed. The inside of the elbow gathers over a
    broad radius while the outside follows the tip of the ulna.
    """
    from math import exp, atan2
    proximal = elbow-start
    distal = wrist-elbow
    u,w = unit(proximal),unit(distal)
    hinge = unit(np.cross(u,w))
    angle = atan2(np.linalg.norm(np.cross(u,w)),np.dot(u,w))
    inward = np.cross(hinge,u)
    skin = finish==SKIN
    braced = cut in ('tusk','leaf','raider','shaman','wing','shell','gog')
    strength = 1. if cut in ('raider','tusk','titan','gog') else .61
    base = colour(paint)
    # Negative stations run from the shoulder to the elbow, positive ones
    # continue to the wrist. The two radii are along and across the hinge.
    profile = [
        (-1.255,.008,.008),(-1.219,.021,.022),(-1.15,.036,.038),
        (-1.055,.046,.048),(-.98,.047,.05),(-.865,.045,.047),
        (-.77,.041,.045),(-.66,.038,.042),(-.568,.037,.042),
        (-.468,.036,.041),(-.36,.033,.039),(-.29,.031,.034),
        (-.218,.029,.03),(-.146,.028,.027),(-.088,.028,.026),
        (-.035,.029,.026),(0,.03,.027),(.046,.029,.027),
        (.107,.029,.029),(.165,.03,.031),(.225,.031,.033),
        (.31,.032,.034),(.397,.03,.032),(.51,.028,.029),
        (.61,.024,.026),(.72,.021,.022),(.82,.018,.019),
        (.91,.017,.017),(1,.018,.017),(1.05,.017,.015),(1.09,.011,.01)]
    n=28
    first=len(m.xyz)
    for row,(t,width,height) in enumerate(profile):
        cover=1.
        if robed and not skin and not braced:
            cover=1-.29*max(0.,min(1.,(.97-abs(t))*6))
        if (braced or armoured) and t>0:
            cover*=1-.15*min(1.,t/.18,max(0.,(1.-t)/.23))
        follow = max(0.,min(1.,.5+t*2.7))
        joint=upper if follow==0 else lower if follow==1 else (upper,lower,follow)
        basepoint = elbow+t*(proximal if t<=0 else distal)
        for i in range(n):
            a=2*pi*i/n
            h,f=cos(a),sin(a)
            radius = .302+.18*f
            fraction = min(1.,max(0.,.5+.5*t/radius))
            turn = angle*fraction
            front = cos(turn)*inward-sin(turn)*u
            centre = basepoint + (distal-proximal)*(max(0.,radius-abs(t))**2/(4*radius))
            # The sculpt follows the elbow's local frame as the arm flexes.
            def lobe(station,span,direction,focus):
                return exp(-((t-station)/span)**2+focus*(cos(a-direction)-1.))
            deltoid = lobe(-.865,.203,-1.7,1.56)
            biceps = lobe(-.448,.196,1.56,3.8)
            brachialis = lobe(-.326,.165,.22,6.1)+lobe(-.326,.165,2.88,6.1)
            triceps = lobe(-.565,.239,-1.4,2.1)
            groove = lobe(-.666-.105*f,.07,-.07,1.55)
            elbow_tip = lobe(.013,.099,-1.57,3.19)
            crease = lobe(.038,.037,1.57,3.1)
            flexor = lobe(.283,.205,1.16-1.42*t,2.9)
            tendon = lobe(.799,.213,2.28-.37*t,18.)
            ulna = lobe(.87,.046,-1.15,4.7)
            relief = (.13*deltoid+.23*biceps+.156*triceps-.112*groove+
                      .139*flexor+.087*tendon+.125*brachialis)*strength
            relief += .186*elbow_tip-.16*crease+.086*ulna
            offset = -h*width*hinge+f*height*front
            p = centre+offset*(1+relief)*cover*k
            tone = 1.+.54*relief-.22*groove-.31*crease-.135*max(0.,-f)
            if skin:
                # A warmer half-tone over the elbow, plus the paired wrist tendons.
                tint=base*tone*(1.+v(.04,-.075,-.087)*exp(-((t+.03)/.145)**2))
                if cut in ('shell','gog') and -.99<t<-.06:
                    # Interleave the scutes directly in the arm surface
                    # so their seams follow the biceps into the elbow.
                    row_phase = (row+1)//2
                    lip = (row%2==0 and (i+row_phase)%2==0)
                    tint *= (.62 if lip else 1.16)+.086*cos(2.4*i+row_phase)
                    p += offset*(-.032 if lip else .014)
            else:
                tint=base*tone
            m.point(joint,p,tint,finish)
        if row:
            m.join(first+(row-1)*n,n)
    last=len(m.xyz)-n
    for i in range(1,n-1):
        m.tris.extend([(first,first+i+1,first+i),(last,last+i,last+i+1)])


def _resting_palm(m,seat,rest,k,robed):
    """Seat the hand on the outer slope of this rider's dressed thigh."""
    thigh = next(i for i,b in enumerate(m.joints) if b[0]=='Thigh_R_hero')
    # Boots and stirrups have their own joints. The thigh is generated
    # immediately before the near arm, with all earlier bones below it.
    first = next(i for i in range(len(m.bones)-1,-1,-1) if m.bones[i][0]<thigh)
    points = np.asarray([p for p,b in zip(m.xyz[first+1:],m.bones[first+1:])
                         if b[0]==thigh])-seat
    outward = unit(.64*Y+Z) if robed else unit(.42*Y+Z)
    slope = unit(np.cross(X,outward))
    d = points-rest
    # Tangential distance penalises a tall pleat beside the knuckles.
    support = np.max(d@outward-16*(d@slope)**2-14*d[:,0]**2)
    return rest+outward*np.clip(support+.012*k,-.045,.055)


def arms(m,root,seat,width,s,grip,design,skin,female,armoured,robed,shoulder,hands):
    plate,cloth,trim,cloak,cut = design
    held = s==-1
    start = seat+v(.01,.293,s*(.115 if female else .136))
    ranger = cut=='leaf'
    stocky = cut in ('raider','tusk','shaman','shell')
    open_arm = cut=='warlock' and female
    elbow = seat+(v(.084,.151,-.144) if held else
                  v(-.019 if robed else -.026,.142 if robed else .125,width+.028))
    # Lay the palm over the outside seam, below the top of the thigh.
    # The upper arm clears the belt before the forearm turns towards the knee.
    rest = v(.126,.015,width+.092) if robed else v(.119,-.029,width+.064)
    if cut in ('priest','royal','spirit','frost','veil','druid','djinn','ivory','steel'):
        rest += v(.009,.015,-.017)
    elif cut in ('wyrm','warlock','reed','witch','shaman'):
        rest += v(-.014,.004,.001)
    if cut=='wing' and not held:
        elbow = seat+v(-.03,.145,.174)
        rest = v(.173,.061,width*.82)
    if not robed and (ranger or stocky):
        rest[0] -= .009
        rest[2] += .006 if stocky else -.005
    k = (.86 if female else 1.)*(.86 if ranger else 1.08 if stocky else 1.)
    if not held and cut not in ('wing','lich'):
        rest = _resting_palm(m,seat,rest,k,robed)
        if cut in ('warlock','steel'):
            # The narrow raised placket crosses the finger pads further
            # forward than the palm. Ease the hand over its piped edge.
            rest += v(-.018,.006,.008)
    palm_c = grip if held else seat+rest
    hand_scale = k*(.982 if stocky else 1.046 if ranger else 1.016)
    wrist = palm_c+hand_scale*(GRIP if held else -.041*FREE)
    if not held and cut!='lich':
        # Aim the forearm at the thigh, then turn the palm into the fabric.
        # A small bend here moves the fingertips substantially in the side view.
        reach = unit(palm_c-elbow)
        aim = unit(.34*reach+.53*FREE+(.64*X+.32*Z if robed else .13*X+.18*Z))
        wrist = palm_c-hand_scale*.041*aim
    j = m.bone('UpperArm',root,start,s,'hero')
    fore = m.bone('Forearm',j,elbow,s,'hero')
    hand = m.bone('Wrist',fore,wrist,s,'hero')
    bare = open_arm or cut in ('djinn','titan','shell','tusk','wing','lich','gog','leaf','raider')
    z = s*Z
    if cut=='lich':
        shoulder(m,j,start,s,plate,cloth,trim,cut)
        mold(m,j,start,elbow,z,skin,SKIN,[
            (-.08,.015,.017),(.03,.025,.023),(.25,.014,.014),(.69,.012,.014),
            (.92,.019,.02),(1,.021,.022),(1.095,.012,.011)])
        # A pair of slender shafts meet at the carpus. Pronate the resting hand.
        across = unit(np.cross(wrist-elbow,z))
        for side in (-1,1):
            path = []
            for t in (0.,.08,.31,.66,.9,1.):
                turn = t*(.4 if held else 1.15)
                path.append(elbow+t*(wrist-elbow)+side*(.011+.003*sin(t*pi))*(
                    across*cos(turn)+z*sin(turn)))
            cord(m,fore,skin,path,[.014,.011,.008,.007,.01,.013],SKIN,14,3)
        hands(m,hand,palm_c,held,skin,SKIN,trim)
        return hand
    tint = skin if bare else (DARK if armoured else cloth)
    finish = SKIN if bare else MAIL if armoured else CLOTH
    if cut=='titan':
        tint,finish = 'aaa69e',METAL
    under_bracer = cut in ('tusk','raider','leaf','shaman')
    arm_start = len(m.xyz)
    sculpt_arm(m,j,fore,start,elbow,wrist,tint,finish,k,cut,robed,armoured)
    if cut=='wing':
        # Follow the upper arm from the pauldron to the elbow, using the
        # sculpt's own cross sections to keep the inlay flush against skin.
        rings = np.asarray(m.xyz[arm_start:]).reshape(-1,28,3)[4:13]
        for d in (-1,1):
            path = []
            for f in np.linspace(0,1,39):
                row = f*(len(rings)-1)
                a = min(int(row),len(rings)-2)
                ring = rings[a]+(row-a)*(rings[a+1]-rings[a])
                middle = ring.mean(axis=0)
                angle = np.argmax(ring@z)+d*2.7*sin(2.5*pi*f)
                b = int(angle%28)
                point = ring[b]+(angle%1)*(ring[(b+1)%28]-ring[b])
                path.append(middle+1.026*(point-middle))
            cord(m,j,'efd2ac',path,[.0007,.0024,.0016,.0023,.0004],SKIN,7,1)
    if not open_arm:
        shoulder(m,j,start,s,plate,cloth,trim,cut)
    if armoured or cut=='shell':
        start_plate = len(m.xyz)
        if not bare:
            mold(m,j,start,elbow,z,plate,METAL,[
                (.24,.052,.054),(.46,.049,.054),(.69,.045,.045),
                (.74,.046,.044,trim),(.77,.043,.042),(.85,.041,.039)])
            shell(m,j,start,elbow,z,plate,trim,[
                (.61,.048,.049,-.004),(.665,.049,.048,0),(.77,.048,.046,.006),
                (.79,.05,.047,.006)],2.61,peak=.046)
            mold(m,j,start,elbow,z,plate,METAL,[
                (.752,.042,.044),(.788,.045,.045),(.894,.043,.044),
                (.909,.045,.045,trim),(.934,.044,.044),(.991,.036,.038)])
            for i,t in enumerate((.445,.555,.79)):
                r=(.051,.049,.045)[i]
                shell(m,j,start,elbow,z,plate,trim,[
                    (t-.04,r-.004,r,0),(t,r,r+.001,.001),
                    (t+.096,r+.001,r+.002,.005),(t+.12,r+.002,r+.003,.005)],
                    2.43,peak=.049 if cut=='sun' else .112)
        fore_start = len(m.xyz)
        # A flared couter, tapering articulated vambrace and raised wrist seam.
        mold(m,fore,elbow,wrist,z,plate,METAL,[
            (-.235,.009,.009),(-.19,.023,.024),(-.14,.033,.034),(-.08,.039,.041),
            (.06,.043,.043),(.16,.041,.043),(.21,.039,.041)])
        shell(m,fore,elbow,wrist,z-.12*X,plate,trim,[
            (-.19,.027,.028,-.005),(-.12,.036,.038,-.003),
            (-.04,.042,.042,0),(.11,.043,.042,0),(.23,.042,.044,.009)],1.86)
        mold(m,fore,elbow,wrist,z,plate,METAL,[
            (.13,.039,.041,DARK),(.25,.043,.046),(.52,.035,.038),
            (.84,.026,.028),(.92,.025,.027),(.976,.028,.029,trim),
            (1,.027,.028)])
        shell(m,fore,elbow,wrist,z,plate,trim,[
            (.23,.043,.045,-.012),(.31,.044,.045,0),(.63,.032,.035,0),
            (.78,.029,.031,.011),(.81,.029,.031,.012)],1.74)
        axis=unit(wrist-elbow)
        outward=unit(z-axis*np.dot(axis,z))
        across=unit(np.cross(axis,outward))
        for i in range(2):
            t=.038+i*.125
            shell(m,fore,elbow,wrist,z,plate,trim,[
                (t,.044,.043,-.004),(t+.026,.046,.045,-.004),
                (t+.117,.048,.047,.006),(t+.14,.046,.045,.009)],2.26,peak=.115)
        ferrule=elbow+.025*axis+.05*outward
        mold(m,fore,ferrule-.007*outward,ferrule+.005*outward,axis,plate,METAL,
             [(0,.015,.014),(.34,.014,.014,trim),(.61,.011,.011),(1,.006,.006,trim)])
        # Turned borders and a fluted central rib follow the taper of the plate.
        cord(m,fore,trim,[elbow+t*(wrist-elbow)+r*z for t,r in
             ((.28,.051),(.33,.051),(.58,.041),(.76,.035),(.84,.031))],
             [.0006,.0023,.0017,.0014,.0005],METAL,7,2)
        for t,r in ((.33,.047),(.72,.034)):
            mold(m,fore,elbow+t*(wrist-elbow),elbow+(t+.056)*(wrist-elbow),z,plate,METAL,[
                (0,r-.003,r-.002),(.25,r,r+.001,trim),(.61,r,r+.001),(1,r-.004,r-.003)])
        # Articulated flaring cuff overlaps the glove, with the rim set back
        # on the inside of the wrist to allow flexion.
        shell(m,fore,elbow,wrist,z,plate,trim,[
            (.795,.029,.031,-.009),(.824,.032,.034,-.009),(.89,.031,.033,-.003),
            (.958,.028,.03,0),(1,.029,.03,.004),(1.034,.03,.031,.004)],2.46,peak=.065)
        vambrace(m,fore,elbow,wrist,outward,across,plate,trim,cut)
        # Preserve joint pivots while fitting a fuller muscle belly over the
        # ulna. Apply this to all the plates, so borders stay flush.
        if fore_start>start_plate:
            p = np.asarray(m.xyz[start_plate:fore_start])-start
            d = unit(elbow-start)
            m.xyz[start_plate:fore_start] = list(p+start+(k-1)*(p-np.outer(p@d,d)))
        p = np.asarray(m.xyz[fore_start:])-elbow
        t = p@axis/np.linalg.norm(wrist-elbow)
        belly = np.exp(-((t-.36)/.235)**2)
        radius = k*(.854+.083*belly+.086*np.exp(-((t-.015)/.14)**2))
        off = p-np.outer(p@axis,axis)
        m.xyz[fore_start:] = list(elbow+p+(radius-1)[:,None]*off+
                                  .005*belly[:,None]*outward)
    elif under_bracer:
        if cut=='shaman':
            # The shaman's coloured sleeves break into hide strips over
            # the bracer. Stagger the seam as the sleeve turns at the elbow.
            tint = 'b37632' if female else '963f29'
            for i,(t,r) in enumerate(((.18,.065),(.39,.061),(.61,.054),(.79,.046))):
                rim = ('563329',tint,'773425','c4a684')[i]
                mold(m,j,start,elbow,z,rim,CLOTH,[
                     (t-.18,r*.82,r*.87),(t-.059,r,r),(t,r*1.04,r*1.01),
                     (t+.096,r*1.12,r*1.12),(t+.127,r,r,'43241e')],32)
                for a in np.linspace(-1.38,1.38,19):
                    d = cos(a)*z+sin(a)*X
                    p = start+t*(elbow-start)+r*d
                    q = p+(.024+.011*cos(24*a))*(unit(elbow-start)+.48*d)
                    m.vane(j,p,q,.008,d,rim,'ab774c' if i<3 else 'ebd1a3',FUR,.32)
        if cut in ('tusk','leaf','raider'):
            r = (.046 if cut=='leaf' else .05)*k
            mold(m,j,start,elbow,z,'624633',7,[
                (.42,r*.84,r*.9),(.45,r,r,'b59163'),(.48,r,r,'41291f'),
                (.55,r*.98,r*.99),(.58,r,r,'b08258'),(.59,r*.89,r*.91)],28)
        bracer(m,fore,elbow,wrist,z,k,cut,plate,trim)
    elif cut in ('djinn','wing'):
        if cut=='djinn':
            for t,r in ((.316,.047),(.402,.045)):
                mold(m,j,start,elbow,z,trim,METAL,[
                    (t,r*k,r*k,'a85924'),(t+.018,r*k+.003,r*k+.005,'ffdb79'),
                    (t+.053,r*k+.003,r*k+.004),(t+.064,r*k,r*k)],30)
            m.oval(j,'284cbe',start+.38*(elbow-start)+z*.048*k,(.009,.013,.008),14,METAL)
        for i in range(2 if cut=='djinn' else 4):
            a = wrist+(.193*i)*(elbow-wrist)
            r = (.024+.006*i)*k
            mold(m,fore,a,a+.21*(elbow-wrist),z,plate if cut!='djinn' else trim,
                 METAL,
                 [(0,r,r+.003,trim),(.16,r+.001,r+.004),
                  (.8,r+.006,r+.008),(1,r+.006,r+.008,trim)])
        if cut=='djinn':
            axis=unit(elbow-wrist)
            face=unit(z-axis*np.dot(axis,z))
            tangent=np.cross(axis,face)
            for side in (-1,1):
                path=[]
                for t in np.linspace(0,1,25):
                    angle=side*.57*sin(pi*t)
                    radial=face*cos(angle)+tangent*sin(angle)
                    path.append(wrist+(.027+.34*t)*(elbow-wrist)+(.026*k+.013*t)*radial)
                cord(m,fore,'ffe097',path,.0021,METAL,7,1)
    elif robed and cut!='lich':
        sleeve(m,j,fore,start,elbow,wrist,z,k,cloth,trim,cut,open_arm)
    glove = armoured and cut not in ('titan','gog','shell','leaf')
    begin = len(m.xyz)
    hands(m,hand,palm_c,held,plate if glove else skin,METAL if glove or cut in ('steel','titan') else SKIN,trim)
    p = (np.asarray(m.xyz[begin:])-palm_c)*hand_scale
    if held:
        # Pin the finger arc to the pole diameter regardless of glove size.
        blend=np.clip((p[:,0]/hand_scale+.047)/.028,0.,1.)
        blend=blend*blend*(3-2*blend)
        p[:,[0,2]] *= (1.+blend*(1./hand_scale-1.))[:,None]
    else:
        p += .041*hand_scale*FREE
        if stocky:
            # Curl knuckles in a loose fist. The little finger flexes first.
            length = p@FREE
            curl = np.clip((length-.042)/.048,0.,1.)
            p -= curl[:,None]**2*(.022*FREE+.014*BACK)
        side=unit(np.cross(Z,aim))
        normal=np.cross(aim,side)
        roll=.62 if robed else .24 if ranger else .11
        thumb=side*cos(roll)-normal*sin(roll)
        local = p@np.stack((FREE,ACROSS,BACK)).T
        p = local@np.stack((aim,thumb,np.cross(aim,thumb))) - .041*hand_scale*aim
        if cut in ('warlock','steel'):
            p += np.clip((local[:,0]-.043)/.035,0,1)[:,None]*v(0,.004,.008)
    m.xyz[begin:] = list(palm_c+p)
    return hand
