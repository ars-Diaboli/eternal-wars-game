"""Shaped doublets, leaf scales and articulated armour for mounted riders."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v
from roster.sylvan_detail import cord
from wings import sample
import rider_mail


def rings(m, j, rows, position, finish=METAL, n=48):
    """Turn a profile with its own centreline, fluting and hem at each angle."""
    for index,row in enumerate(rows):
        start = len(m.xyz)
        paint = colour(row[-1]) if isinstance(row[-1], str) else row[-1]
        for i in range(n):
            p, light = position(tau*i/n, *row[:-1])
            m.point(j,p,paint*light,finish)
        if index:
            m.join(start-n,n)


def stud(m,j,p,tint,r=.004):
    m.loft(j,tint,[(p+t*r*Y,w*r,w*r) for t,w in
           [(-.93,.36),(-.58,.82),(0,1),(.58,.82),(.93,.36)]],10,METAL)


def sun_badge(m,j,p,k):
    """Low repoussé sun. Forge the twelve rays down over the curved cuirass."""
    gold,edge,shadow = 'daa139','ffd371','814416'
    centre = p+v(.012+(.137 if k<.95 else .134)*k,.238)
    m.loft(j,gold,[(centre+x*X,r,r,c) for x,r,c in [
        (-.006,.016,shadow),(.001,.017,shadow),(.003,.017,edge),(.004,.016,gold),
        (.004,.014,shadow),(.006,.013,gold),(.009,.009,gold),(.01,.004,edge)]],
        32,METAL,X,Y)
    for i in range(12):
        a = i*tau/12
        axis = cos(a)*Y+sin(a)*Z
        side = np.cross(axis,X)
        length = .044 if i%2==0 else .036
        rows = []
        for t,w in [(0,.0068),(.23,.0055),(.53,.0036),(.87,.0014),(1,.0003)]:
            d = .013+(length-.013)*t
            drape = (.0037-.0013*t)-d*d*(3.45+1.6*abs(sin(a)))
            q = centre+d*axis+drape*X
            rows.append((q,w,.72*w))
        m.loft(j,gold,rows,6,METAL,axis,side)


def forged(m,j,plate,trim,spine,span,normal,depth=.46,steps=17):
    """Concave steel flanges meeting in an arris, with a bright bevel at either edge."""
    ridge = .76*colour(plate)+.24*colour(trim)
    dark = colour(plate)*.28
    profile = [(-1,0,dark),(-.99,.18,trim),(-.945,.29,trim),(-.89,.27,plate),
               (-.8,.26,dark),(-.59,.32,plate),(-.19,.7,plate),(-.04,.96,ridge),
               (0,1,trim),(.04,.96,ridge),(.19,.7,plate),(.59,.32,plate),
               (.8,.26,dark),(.89,.27,plate),(.945,.29,trim),(.99,.18,trim),
               (1,0,dark),(.7,-.28,plate),(0,-.52,plate),(-.7,-.28,plate)]
    for i in range(steps+1):
        t = i/steps
        start = len(m.xyz)
        p = sample(spine,t)
        tangent = unit(sample(spine,min(1,t+.02))-sample(spine,max(0,t-.02)))
        edge = unit(np.cross(tangent,normal))
        out = np.cross(edge,tangent)
        w = max(.0006,sample(span,t))
        for u,h,c in profile:
            m.point(j,p+w*(u*edge+h*depth*out),c,METAL)
        if i:
            m.join(start-len(profile),len(profile))


def barbs(m,j,p,s,plate,trim,cut):
    """Flaring shoulder blades project up and back, echoing the visor."""
    z = s*Z
    if cut=='ebony':
        # A hooked silhouette with a deep notch between each swept blade.
        # The lower point turns back under the recurved horn at the top.
        for i in range(3):
            base = p+z*(.059+.012*i)+Y*(.026*i-.063)
            path = [base+v(x,y,s*w) for x,y,w in [
                (.071,.003,-.048),(.06,.018,-.015),(.038,.03,.004),
                (-.006,.032,.011),(-.052,.028,.008),(-.095,.019+.015*i,-.002),
                (-.125,.024+.028*i,-.012)]]
            widths = [.001,.015,.022,.03,.024,.016,.001]
            if i==2:
                path.extend([base+v(-.129,.115,-.02*s),base+v(-.108,.156,-.023*s)])
                widths = [.002,.022,.032,.036,.035,.034,.023,.013,.0007]
                for n in (2,4):
                    start = path[n]
                    forged(m,j,plate,'96909a',[start,start+v(-.023,.022,.001*s),
                           start+v(-.037,.048,-.005*s),start+v(-.033,.079,-.014*s)],
                           [.029,.019,.009,.0005],z+.28*Y,.61,20)
            elif i==1:
                path.append(base+v(-.157,.081,-.02*s))
                widths[-1:] = [.012,.0006]
            else:
                path[-1] += v(-.014,-.04,0)
            forged(m,j,plate,'8d8998',path,widths,z+.31*Y,.56,31)
            if i==2:
                stud(m,j,path[2]+.018*z,'ada6a0',.005)
        return
    length = .69 if cut=='wing' else .86
    for i in range(3):
        q = p+z*(.062+.013*i)-(.059-.025*i)*Y
        def point(x,y,w):
            return q+v(x*length,y*length,w*s)
        path = [point(.076,.015,-.055),point(.047,.031,-.018),point(.009,.027,.006),
                point(-.047,.023,.007),point(-.105,.044+.011*i,-.005),
                point(-.148,.008+.039*i,-.015)]
        if i==2:
            path.extend([point(-.155,.13,-.024),point(-.136,.16,-.032)])
        widths = [.001,.022,.03,.024,.018,.001] if i<2 else [.003,.022,.035,.041,.037,.023,.012,.001]
        forged(m,j,plate,trim,path,widths,z+.31*Y,.58,22)
        if i==2:
            stud(m,j,path[1]+z*.011,trim,.005)
        if i==2:
            for h in range(2):
                q0 = path[2+h]
                forged(m,j,plate,trim,[q0-.009*z,q0+v(-.031,.043,-.004*s),
                       q0+v(-.055,.071,.003*s),q0+v(-.06,.1+.022*h,.005*s)],
                       [.031,.023,.011,.0007],z,.55)
        if i==1 and cut=='gog':
            cord(m,j,'e33113',[a+z*.008-.014*Y for a in path[1:-1]],
                 [.0009,.0038,.0029,.0007],LIGHT,8,4)


def clasp(m,j,p,k,trim,cut):
    """Set a facet-cut stone or stamped silver roundel into the gorget."""
    wraith = cut=='wraith'
    q = p+v(.025+.117*k,.285)
    if wraith:
        m.loft(j,trim,[(q+x*X,r,r,c) for x,r,c in [
            (-.02,.024,'332729'),(-.003,.027,trim),(.002,.026,'d4c7a6'),(.003,.023,trim),
            (.004,.021,'493d36'),(.006,.019,trim),(.009,.013,'655443')]],32,METAL,X,Y)
        for i in range(8):
            a = tau*i/8
            m.vane(j,q+.009*X,q+.009*X+.018*(cos(a)*Y+sin(a)*Z),.004,X,
                   'd4c7a6',trim,METAL,.11)
        return
    red = cut=='queen'
    h,w = (.025,.021) if red else (.033,.024)
    m.loft(j,trim,[(q+X*d,h*r,w*r,c) for d,r,c in [
        (-.024,.84,'30252c'),(-.004,1.14,trim),(.003,1.1,'ddcfa9'),
        (.006,.96,trim),(.007,.8,'362335')]],4,METAL,X,Y)
    # Duplicate the girdle per facet to break the reflection at each cut.
    for i in range(4):
        edge = (Y*h,Z*w,-Y*h,-Z*w,Y*h)
        a,b = edge[i:i+2]
        c,d = ('740d1c','ed3136') if red else ('521366','b555d2')
        first = m.point(j,q+.006*X+.8*a,c,METAL)
        m.point(j,q+.006*X+.8*b,c,METAL)
        m.point(j,q+.015*X+.39*b,d,METAL)
        m.point(j,q+.015*X+.39*a,d,METAL)
        m.point(j,q+.016*X,'fac9c4' if red else 'e6a1ff',METAL)
        for x,y,z in [(0,1,2),(0,2,3),(3,2,4)]:
            m.tris.append((first+x,first+y,first+z))


def breast_ribs(m,j,p,k,plate,trim,cut,s):
    """Overlapping swept plates around the breast, terminating in a V at the waist."""
    z = s*Z
    if cut in ('queen','wraith','blade'):
        if s>0:
            clasp(m,j,p,k,trim,cut)
        def raised(points,widths):
            path = [p+v(.012+x*k,y,z0*s*k) for x,y,z0 in points]
            forged(m,j,plate,trim,path,widths,X+.69*z,.41,25)
        if cut=='blade':
            # Single baldric sweeping down from the diamond throat pin.
            raised([(.133,.284,.008),(.132,.265,.041),(.116,.239,.084),
                    (.081,.223,.118),(.021,.21,.128),(-.048,.218,.113)],
                   [.011,.014,.017,.017,.014,.001])
            raised([(.131,.268,.003),(.14,.245,.023),(.127,.21,.027),
                    (.113,.181,.019),(.107,.145,.002)],[.001,.006,.007,.006,.001])
        elif cut=='queen':
            # Gilded edges of the culet and arched corslet.
            raised([(.122,.303,.003),(.127,.288,.041),(.121,.27,.078),
                    (.102,.242,.096),(.073,.22,.11),(.035,.217,.124)],
                   [.001,.014,.017,.013,.009,.001])
            for h in (.145,.177):
                raised([(.112,h,.003),(.112,h+.021,.033),(.1,h+.035,.074),
                        (.07,h+.034,.106),(.015,h+.019,.125)],
                       [.001,.01,.012,.008,.001])
        else:
            raised([(.124,.297,.004),(.124,.277,.047),(.104,.268,.085),
                    (.088,.247,.108),(.054,.236,.127),(.012,.229,.131)],
                   [.009,.015,.023,.024,.021,.001])
            raised([(.13,.272,.009),(.134,.228,.018),(.123,.193,.018),
                    (.111,.137,.004)],[.001,.012,.014,.002])
        return
    if cut=='ebony':
        # The ribs rake back in shallow S-curves. Narrow incandescent
        # fissures join at the sternum and fade out beneath the overlaps.
        for i in range(5):
            y = .112+.035*i
            r = (.105,.118,.13,.138,.13)[i]
            path = [p+v(.012+(r+x)*k,y+h,s*w*k) for x,h,w in [
                (.007,-.009,.001),(.008,.015,.018),(.003,.032,.043),
                (-.013,.044,.071),(-.035,.048,.095),(-.062,.039,.114),
                (-.093,.034,.129),(-.132,.049,.133)]]
            forged(m,j,plate,'9792a3',path,[.001,.012,.019,.022,.018,.014,.01,.0007],
                   X+.61*z,.56,30)
            if i>0:
                cord(m,j,'cf1a0b',[path[0]+.001*X,path[1]+.007*X+.004*z,
                     path[2]+.011*X+.005*z,path[3]+.009*X+.007*z],
                     [.0007,.0024,.0019,.0004],LIGHT,8,4)
        return
    for i in range(3):
        y = .142+.056*i
        r = (.104,.112,.119)[i]*k
        q = p+v(.015+r,y,0)
        shape = [q+v(.006,-.013,.002*s),q+v(.002,.021,.031*s*k),
                 q+v(-.022,.031,.067*s*k),q+v(-.058,.033,.104*s*k),
                 q+v(-.114,.024,.119*s*k),q+v(-.149,.043,.124*s*k)]
        forged(m,j,plate,trim,shape,[.002,.021,.026,.024,.014,.001],X+.72*z,.71)
        if i>=2:
            cord(m,j,'ff7619',
                 [shape[0]+.004*X,shape[1]+.016*X+.006*z,shape[2]+.01*X+.012*z],
                 [.0008,.004,.0009],LIGHT,8,5)


def wing_cop(m,j,p,s,plate,trim,cut):
    z = s*Z
    if cut in ('blade','queen'):
        # A scalloped, bat-wing edge wraps around the deltoid.
        for i in range(3):
            q = p+(.064+.005*i)*z+(.03*i-.071)*Y
            tip = .044*i if cut=='blade' and plate=='373340' else .017*i
            path = [q+v(.064,-.012,-.048*s),q+v(.057,.009,-.014*s),
                    q+v(.025,.017,.007*s),q+v(-.012,.025,.009*s),
                    q+v(-.045,.017,-.003*s),q+v(-.086,.008,-.026*s),
                    q+v(-.122-.008*i,-.018+tip,-.039*s)]
            forged(m,j,plate,trim,path,[.001,.014,.026,.031,.026,.02,.0006],z+.52*Y,.6,24)
            stud(m,j,path[1]+.007*z,trim,.0035)
    if cut=='titan':
        # Rays emerge from a chased bronze medallion.
        q = p+.081*z+.003*Y
        for i in range(12):
            angle = i*tau/12
            d = cos(angle)*X+sin(angle)*Y
            radius = .048 if i%2==0 else .031
            m.vane(j,q+.008*d,q+radius*d-.015*z,.007,z,trim,trim,METAL,.16)
        m.tube(j,'986533',q-.011*z,q+.002*z,.022,.02,26,METAL)
        m.tube(j,trim,q,q+.007*z,.017,.013,24,METAL)
        stud(m,j,q+.007*z,'b5cbe4',.01)


def lames(m,j,p,s,plate,trim,cut):
    """An asymmetrical shoulder cop with a rolled scallop and sliding lames."""
    dark = colour(plate)*.16
    leaf = cut in ('leaf','shell','wyrm','ivory')
    pointed = cut in ('blade','queen','ebony','gog','wing')
    if cut in ('blade','queen','titan'):
        wing_cop(m,j,p,s,plate,trim,cut)
    elif pointed:
        barbs(m,j,p,s,plate,trim,cut)
    elbow = next(pivot for name,parent,pivot in m.joints
                 if parent==j and name.startswith('Forearm_'))
    direction = unit(p-elbow)
    tiers = 1 if leaf or pointed else 3 if cut in ('titan','raider') else 4
    broad = cut in ('titan','raider')
    for tier in range(tiers):
        # Walk the curved arm from the top of the deltoid toward the elbow.
        radius = (.061 if cut=='leaf' else .068 if pointed or leaf else .081)-.006*tier
        q = p-direction*((.021 if leaf else .012)+.022*tier)
        if cut=='sun':
            # Set the spaulder below the neck binding. The raised lance arm
            # rotates its lames up toward the throat, so trim the inner rim.
            radius -= .001
            q -= (.001 if s>0 else .012)*Y
        elif cut=='raider':
            q -= .008*tier*direction
        up = unit(Y+.55*direction) if tier==0 else direction
        if cut=='sun':
            up = unit(Y+(.24 if not tier else 1.07)*direction)
        along = unit(np.cross(up,Z))
        across = np.cross(up,along)
        def surface(a,r,h):
            front,side = cos(a),-sin(a)
            outer = side*s
            tuck = max(0,-outer)**2
            sweep = -.014*front**2+.003*outer+.009*tuck+.008*front
            if cut=='titan':
                sweep = -.019*outer**2+.004*front
            elif cut=='queen':
                sweep = .026*outer-.018*abs(front)
            elif cut=='blade':
                sweep = .011*outer+.013*front
            elif cut=='sun':
                sweep = -.023*front**2+.009*outer**2-.012*outer+.004*front-.021*tuck
                if tier>0:
                    sweep = -.012*front**2+.006*outer-.004*front-.006*tuck
            elif cut=='raider':
                sweep = -.016*outer+.005*cos(6*a)
            flute = .0008*cos(4*a)+.0004*cos(6*a)
            if cut=='raider':
                # Shallow joints between the strips of boiled hide.
                flute -= .004*(.5+.5*cos(6*a))**8
            u = radius*r+flute*r
            # The crown falls toward the arm and rises slightly towards
            # the neck. A broader front protects the exposed armpit.
            depth = u*side*(.977-.28*tuck)
            crown = h*(.94 if broad else .79) if not tier else h
            brow = .006*front**3*r if not tier else 0
            if cut=='sun' and tier==0:
                depth -= .012*s*(1-r)
                crown += .016*(1-r*r)-.006*outer*r
            loc = q+(1.052*u*front+brow)*along-depth*across+up*(crown+sweep*r*r)
            if cut=='raider':
                return loc,.95-.61*(.5+.5*cos(6*a))**8
            return loc,.94+.055*cos(6*a)
        bright = colour(trim)*1.21
        rows = [(.82,-.004,dark),(.942,-.004,dark),(.99,-.003,plate),(1.,-.001,bright),
                (1,0,bright),(.993,.001,trim),(.981,.002,plate),(.964,.004,dark),
                (.969,.006,plate),(.961,.012,plate),(.947,.019,plate)]
        if tier==0:
            rows.extend([(.89,.031,plate),(.816,.04,plate),(.735,.048,plate),
                         (.638,.055,plate),(.552,.06,plate),(.425,.065,plate),
                         (.311,.068,plate),(.162,.07,plate),(.006,.071,plate)])
        else:
            rows.extend([(.886,.029,plate),(.78,.041,dark)])
        rings(m,j,rows,surface,n=72)
        if cut=='raider':
            for a in (.37,.68,1.43,1.72,2.44,2.79):
                stud(m,j,surface(-s*a,.978,.011)[0],trim,.0047)
            continue
        for angle in ((.42,1.46,2.65) if not tier else (.61,2.45)):
            stud(m,j,surface(-s*angle,.965,.008)[0],trim,.0029)
        if tier==0 and not pointed and not leaf:
            for a in (.22,2.91):
                cord(m,j,trim,[surface(-s*a,r,h)[0] for r,h in
                     [(1,.003),(.967,.019),(.902,.031),(.83,.04),(.744,.049),
                      (.65,.056),(.565,.061),(.426,.066),(.32,.069)]],.0016,METAL)
            if cut=='sun':
                # Chamfered secondary border inset in the bell, following
                # the lower flared lip rather than the axis of the upper arm.
                cord(m,j,trim,[surface(-s*a,.965,.011+.003*cos(4*a))[0]
                     for a in np.linspace(-.11,3.25,36)],.00125,METAL,6,2)
    if leaf:
        rider_mail.shoulder(m,j,p,s,plate,trim,cut,direction)


def fauld(m,j,p,k,plate,trim,cut):
    """Lapped sliding hoops and paired tassets over the raised thighs."""
    shadow = .17*colour(plate)
    dark = cut in ('blade','queen','ebony','wraith')
    if cut=='sun':
        # Three sliding hoops overlap the belt at the bottom and disappear
        # under the rounded breastplate at the top. Each has a rolled lip.
        for i in range(3):
            def hoop(a,r,y):
                front = cos(a)
                h = .111+i*.025+y-.007*front**2
                return p+v(.007+k*(.109+r)*front,h,-k*(.124+r)*sin(a)),1.
            rings(m,j,[(-.007,-.003,shadow),(.003,-.002,shadow),(.006,0,trim),
                  (.006,.002,trim),(.004,.004,plate),(.003,.008,plate),
                  (.001,.016,plate),(-.003,.024,plate),(-.006,.028,shadow)],
                  hoop,n=80)
            for s in SIDES:
                for a in (.27,1.19):
                    stud(m,j,hoop(a*s,.002,.013)[0],trim,.0035)
        # Small gilt strap fittings at the hip.
        for s in SIDES:
            pts = [hoop(a*s,.009,y-.024)[0] for a,y in [
                (1.35,.002),(1.54,.002),(1.54,.022),(1.35,.022),(1.35,.002)]]
            cord(m,j,'c69035',pts,.0032,METAL,9,1)
    for i in range(0 if cut=='sun' else 3):
        def surface(a,r,h):
            c,side = cos(a),-sin(a)
            drop = .019*abs(c)**4+.009*max(0,c)**7
            width = (.111+i*.002+r)
            return p+v(.009+k*(.095+i*.002+r)*c,.119+.018*i+h-drop,
                       k*width*side),.85+.14*cos(4*a)
        rings(m,j,[(-.005,-.004,shadow),(.003,-.002,shadow),(.006,0,trim),
                   (.006,.002,trim),(.004,.004,plate),(.001,.013,plate),
                   (-.001,.021,plate),(-.003,.024,shadow)],surface,n=56)
    for s in SIDES:
        for i in range(3):
            def relief(t,r,h):
                a = t*1.82+.13
                flare = (.114+.012*i+r)*k
                peak = (.028 if dark else .012)*abs(2*t-1)
                edge = .013*sin(a*5) if dark else .006*sin(a*4)
                y = .055-.021*i-.027*t+.011*cos(2*t)+edge+peak+h
                return p+v(.018+flare*cos(a),y,s*1.14*flare*sin(a))
            for h,r,col in [(-.006,-.009,shadow),(-.004,0,shadow),(-.002,.002,trim),
                            (0,.002,trim),(.002,.001,plate),(.005,.001,plate),
                            (.019,-.006,plate),(.038,-.014,shadow)]:
                start = len(m.xyz)
                for n in range(29):
                    t = n/28 if s<0 else 1-n/28
                    m.point(j,relief(t,r,h),trim if n in (0,28) else col,METAL)
                if h>-.006:
                    m.join(start-29,29)
                    del m.tris[-2:]  # The plates stop at the two side seams.
            for t in (.103,.92):
                stud(m,j,relief(t,0,.009),trim,.0033)


def chest(m,j,p,k,plate,trim,cut):
    """Curve the breastplate into a peascod point above the fauld."""
    dark = colour(plate)*.22
    def pos(a,h,r,w,dip):
        c = cos(a)
        t = -sin(a)
        front = max(0.,c)
        centre = max(0,1-abs(t)*5)*front
        # A tapered waist, rounded pectorals and a cut-back armhole under
        # the cop. The flutes fan out from the belt with the ribs.
        height = (h-.154)/.18
        angle = abs(t)/(.55+.72*height)
        crest = np.exp(-((h-.249)/.05)**2)
        hollow = np.exp(-((h-.199)/.023)**2)
        bust = (.018 if k<.95 else .011)*crest-.004*hollow
        scallop = front*max(0.,(sin(angle*22+.6)+.25))**2
        flute = .0015*scallop*max(0,1-abs(height-.39)*1.74)*min(1,abs(t)*5)
        keel = centre*(.015-.007*crest)
        if cut=='sun':
            # A continuous convex sweep with no peascod or longitudinal keel.
            keel = .008*front**3
            bust = (.012 if k<.95 else .009)*crest
            dip *= .24
            flute = 0.
        x = r*c+keel+flute+bust*front*(1-.66*centre)
        light = .99+.041*cos(a*8)+.029*scallop
        if cut=='titan':
            # Hammer paired pectorals and abdominal bosses into one sheet.
            # Carry the centre groove and costal arch through to the waist.
            side = abs(t)
            pec = np.exp(-((h-.259+.018*side)/.033)**4-((side-.44)/.399)**4)
            groove = np.exp(-(side/.079)**2)
            under = np.exp(-((h-.222+.017*side)/.008)**2)
            belly = sum(np.exp(-((h-h0+.009*side)/.014)**2-((side-.251)/.225)**4)
                        for h0 in (.161,.188,.214))
            oblique = np.exp(-((side-.69+1.6*(h-.2))/.14)**2-((h-.194)/.057)**2)
            x = r*c+front*(.021*pec+.017*belly+.009*oblique-.003*groove-.004*under)
            light = 1.+front*(.095*pec+.14*belly-.31*under-.2*groove)
        if cut=='sun':
            # Pull the top of the breast inside the turned lip of the
            # gorget, without flattening the lower half or the badge.
            inset = .014*np.clip((h-.259)/.039,0.,1.)
            x = (r+.011*(1-crest)-inset)*c+keel+bust*front
        z = w*t+.009*t*c*c-.008*t**5*crest
        taper = .923+.037*crest
        return p+v(.012+k*x,h-dip*front**2,k*z*taper),light
    profile = [(.157,.081,.099,.026,dark),(.163,.088,.109,.025,trim),
               (.165,.091,.111,.025,plate),(.168,.092,.111,.026,plate),
               (.18,.094,.113,.025,plate),(.193,.099,.116,.021,plate),
               (.215,.108,.122,.017,plate),(.234,.114,.129,.011,plate),
               (.247,.116,.131,.007,plate),(.259,.115,.134,.006,plate),
               (.271,.112,.136,.004,plate),(.292,.104,.134,.004,plate),
               (.307,.094,.127,.006,plate),(.324,.08,.105,.009,trim),
               (.332,.065,.09,.007,dark)]
    if cut=='sun':
        profile[:6] = [(.176,.086,.106,.022,dark),(.179,.095,.126,.024,trim),
                       (.182,.096,.128,.024,trim),(.185,.097,.128,.022,plate),
                       (.191,.098,.127,.02,plate),(.202,.102,.127,.018,plate)]
    dense = []
    for i,interval in enumerate(zip(profile,profile[1:])):
        a,b = interval
        dense.append(a)
        if i>=3:
            steps = 4 if cut=='titan' else 2
            for step in range(1,steps):
                offset = (np.asarray(b[:4])-np.asarray(a[:4]))*(step/steps)
                dense.append((*(np.asarray(a[:4])+offset),plate))
    rings(m,j,dense+[profile[-1]],pos,n=112)
    fauld(m,j,p,k,plate,trim,cut)
    # Gorget flares over the shoulder and dips below the throat.
    def neck(a,h,r,w,dip):
        front = max(0,cos(a))
        lift = 0.
        if cut=='sun':
            r += .009*front*max(0.,min(1.,(.341-h)/.011))
            # Let the visor pivot above a low front rim. The open helmet
            # needs a closer standing collar at the sides and nape.
            lip = np.clip((h-.326)/.037,0.,1.)
            if k<.95:
                lift = lip*(.022-.016*front**2)
                w -= .013*lip
                r -= .01*lip
            else:
                lift = -.01*lip*front**2
        if cut in ('queen','gog','wraith'):
            fan = max(0,1-front**.5)
            t = max(0,(h-.33)/.033)
            if cut=='queen':
                fan = (.36+.64*abs(sin(a))**4)*(1-front)
            lift = (.078 if cut=='queen' else .022 if cut=='wraith' else .063)*fan*t*t
            r += .052*fan*t
            w += (.083 if cut=='queen' else .038)*fan*t*t
        if cut=='blade':
            dip += .009
            r += .008
        return p+v(.023+k*r*cos(a),h+lift-dip*front**2,-k*.936*w*sin(a)),.91+.14*cos(a*6)
    rings(m,j,[(.317,.101,.132,.033,dark),(.32,.107,.136,.032,trim),
               (.324,.108,.136,.032,plate),(.33,.098,.117,.029,plate),
               (.341,.077,.089,.02,plate),(.345,.073,.083,.012,dark),
               (.352,.072,.077,.009,plate),(.36,.072,.078,.008,trim),
               (.363,.062,.071,.008,dark)],neck,n=56)
    if cut in ('sun','queen','wraith'):
        for h,r,w,dip,radius in [(.321,.108,.136,.032,.0022),(.359,.072,.078,.008,.0018)]:
            path = [neck(a,h,r,w,dip)[0] for a in np.linspace(0,tau,73)]
            cord(m,j,trim,path,radius,METAL,8,1)
    if cut=='queen':
        for s in SIDES:
            # Two narrow arrises flare behind the neck to meet the crest.
            q = p+v(.023,.321,s*.078)
            forged(m,j,plate,trim,[q,q+v(.01,.023,.009*s),
                   q+v(.006,.059,.014*s),q+v(-.009,.095,.032*s),
                   q+v(-.049,.119,.065*s)], [.008,.024,.021,.014,.001],X+.41*s*Z,.52,19)
    if cut=='blade':
        for i in range(3):
            def wrap(a,r,h):
                shift = .013*sin(a+.7*i)
                return neck(a,.316+.012*i+h+shift,.093-.006*i+r,
                            .119-.013*i+r,.017)
            rings(m,j,[(-.009,-.008,'371832'),(.005,-.005,'552849'),
                 (.009,.002,'6e3763'),(.004,.009,'54244b'),(-.011,.016,'361631')],
                  wrap,CLOTH,72)
    for s in SIDES:
        if cut=='sun':
            for a in (.81,.89):
                path = [pos(s*(a+.2*t),h,r,w,d)[0]+.001*X
                        for t,(h,r,w,d,_) in zip(np.linspace(0,1,10),profile[3:13])]
                cord(m,j,trim,path,.00155,METAL,7,3)
        if cut=='titan':
            for a in (.85,.94):
                path = [pos(s*(a+t),h,r,w,dip)[0]+.0015*X for t,h,r,w,dip in [
                        (-.18,.169,.092,.112,.026),(-.11,.193,.099,.116,.021),
                        (0,.215,.108,.122,.017),(.11,.234,.114,.129,.011),
                        (.18,.247,.116,.131,.007),(.26,.271,.112,.136,.004),
                        (.29,.292,.104,.134,.004)]]
                cord(m,j,trim,path,[.0007,.0013,.0018,.0016,.0015,.0013,.0006],METAL,7,3)
            for i in range(4):
                # Sprigs grow from a single chased seam, following the curvature
                # of the breast instead of sitting on a flat decal.
                t = .16+.149*i
                q = sample(path,t)
                out = unit(X-s*Z*(.56+.48*t))
                side = unit(np.cross(out,Y))
                for b in SIDES:
                    tip = sample(path,t+.14)+s*b*.011*side-.002*out
                    middle = sample(path,t+.065)+s*b*.012*side+.001*out
                    cord(m,j,trim,[q,middle,tip],[.0005,.0016,.0005],METAL,6,3)
            cord(m,j,trim,[pos(s*a,.165,.093,.113,.025)[0] for a in
                 np.linspace(.035,1.3,18)],.0014,METAL,7,1)
        for i in range(5):
            stud(m,j,neck(s*(.19+.23*i),.327,.105,.129,.031)[0],trim,.0035)
        if cut!='sun':
            for i in range(4):
                stud(m,j,pos(s*(.38+.2*i),.178,.098,.118,.023)[0],trim,.0037)


def scales(m,j,p,k,plate,trim,cut='leaf'):
    rider_mail.body(m,j,p,k,plate,trim,cut)
    if cut in ('raider','ivory'):
        return
    for side in SIDES:
        for tier in range(3):
            base = p+v(.105*k,.009+.019*tier)
            path = [base+v(.003,.018),base+v(-.015,.009,.067*k*side),
                    base+v(-.062,-.007,.129*k*side),base+v(-.127,-.048,.154*k*side)]
            forged(m,j,plate,trim,path,[.014,.021,.029,.001],X+side*Z,.4,12)
