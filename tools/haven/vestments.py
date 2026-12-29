"""Haven combat tailoring. The animated hem and legs share the hanging panels."""
from math import cos, pi, sin, tau

import numpy as np

from armoury import pin, ring, rosette, sweep
from harness import LEATHER, breast, girdle, sunburst
from skin import (BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, GOLD, IVORY, LINEN, MAIL,
                  METAL, SHADOW, SIDES, SKIN, TEAM, X, Y, Z, blend, unit, v)

INDIGO, OCHRE, IRON = '233e61', 'ceb07b', '656068'
FIELD = ('archer', 'footman', 'pikeman')
KNIGHTS = ('paladin', 'sacred-warrior')
ANGELS = ('radiant-spirit', 'seraph')
CLERGY = ('monk', 'priest')


def drape(hem,legs,z,u,pull):
    if u >= .88:
        return blend(hem,0,(u-.88)/.12)
    return blend(hem,legs[1 if z>0 else -1],pull*abs(z)*(1-u))


def mail_edge(m, first, n, hem):
    """Interleave two courses at the free edge of the hauberk.

    Follow the existing vent, including the bias cut over the leading thigh.
    Opposite inclinations let the second row thread through the first.
    """
    rim = np.asarray(m.xyz[first:first+n])
    for row in (0, 1):
        for i in range(n):
            p, q = rim[i], rim[(i+1) % n]
            tangent = unit(q-p)
            normal = unit(np.cross(tangent, Y))
            lift = unit(np.cross(normal,tangent))
            centre = p if not row else (p+q)*.5
            width = min(.010, .51*np.linalg.norm(q-p))
            tilt = unit(normal+(.62 if row else -.62)*lift)
            ring(m,hem,centre+.0023*normal+(.005 if row else -.003)*Y,tilt,
                 width,.00155,'868078' if (i+row)%3 else '676465',
                 tangent,n=12,sides=6,stretch=1.09)


def bound_edge(m, edge, facing, fine, ragged):
    """Roll the seam back under the cloth and follow the same skin weights."""
    n = 8
    for k,j in enumerate(edge):
        p = m.xyz[j]
        tangent = unit(m.xyz[edge[min(k+1,len(edge)-1)]] - m.xyz[edge[max(0,k-1)]])
        rise = unit(m.xyz[j+1]-p)
        outside = unit(np.cross(tangent,rise))
        along = unit(np.cross(outside,tangent))
        tint = 'b98b49' if fine else '876748' if ragged else '735638'
        width = .0024+.00036*cos(2.3*k)
        begin = len(m.xyz)
        for s in range(n):
            a = tau*s/n
            pos = p + width*(cos(a)*along+.83*sin(a)*outside)
            vtx = m.point(0,pos,tint,CLOTH)
            m.bones[vtx],m.weights[vtx] = m.bones[j],m.weights[j]
            m.colours[vtx] *= .87+.34*sin(a)
        if k:
            for step in range(n):
                a,b = previous+step,previous+(step+1)%n
                c,d = begin+step,begin+(step+1)%n
                m.tris.extend([(a,b,c),(b,d,c)])
        previous = begin
        # A few broken tufts at the exposed, cut ends of the coarser fabrics.
        if ragged and (k%4 != 1):
            for h in range(2 if m.name=='zealot' else 1):
                length = .004+.007*(1+sin(7.43*k+4*h))
                off = (.0026*h+.001*sin(4*k))*tangent
                start = len(m.xyz)
                m.tube(0,'b6976c',p+off,p+off+.0012*outside-length*Y+.002*cos(k)*tangent,
                       .00085,.00034,n=5,finish=CLOTH)
                for vtx in range(start,len(m.xyz)):
                    m.bones[vtx],m.weights[vtx] = m.bones[j],m.weights[j]
    if ragged:
        return
    # A shallow raised running stitch follows the folds above the binding.
    # Stitch ends take their joint pairs from the corresponding grid point.
    for i,(a,b) in enumerate(zip(edge,edge[1:])):
        a += 5
        b += 5
        p,q = m.xyz[a],m.xyz[b]
        tangent = unit(q-p)
        normal = unit(np.cross(tangent,m.xyz[a+1]-p))
        rise = unit(np.cross(normal,tangent))
        z = (-1 if i%2 else 1)*(.0027 if fine else .00064)
        if fine and facing and m.name in KNIGHTS+ANGELS:
            z *= 1.65
        start = len(m.xyz)
        for k,t in enumerate((.05,.34,.66,.95)):
            mid = (1-t)*p+t*q+(.0012+.0008*sin(pi*t))*normal+(1-2*t)*z*rise
            for j in range(6):
                angle = tau*j/6
                w = .00135 if fine else .00097
                pos = mid+w*(cos(angle)*rise+sin(angle)*normal)
                vertex = m.point(0,pos,EDGE if fine else 'c8aa79',CLOTH)
                source = a if k<2 else b
                m.bones[vertex],m.weights[vertex] = m.bones[source],m.weights[source]
            if k:
                m.join(start+6*(k-1),6)


def skirt(m, cloth, legs, stride, spread):
    """Bias one side of the cloth over the advancing thigh. Use a much narrower
    front piece for the split surcoats so the tassets show through at the sides.
    """
    hem = m.bone('Mantle', 0, v(0, .601))
    name = m.name
    field, cleric = name in FIELD, name in CLERGY
    angel, great = name in ANGELS, name in KNIGHTS
    soldier = name in ('crusader','guardian','inquisitor')
    zeal, stock = name == 'zealot', name == 'marksman'
    fine = angel or great or soldier or name == 'priest'
    band = INDIGO if fine or stock else '5d3925' if cleric else '4e555a'
    length = .126+.48*stride if field or stock else .207 if cleric else .079+.75*stride
    width = spread + (.085 if field else .157 if cleric or angel else .094)
    if field or stock or soldier:
        # A visible, dark mail skirt under the split cloth. Irregular ring
        # courses and a shallow rear vent replace the old straight cylinder.
        n = 56
        first = len(m.xyz)
        bottom = .303 if field else .331 if soldier else .279
        m.loft(hem,'626061',[(v(0,bottom),.103+.38*stride,.13+.42*spread,'413c3a'),
                (v(0,bottom+.006),.105+.38*stride,.132+.42*spread,'888078'),
                (v(0,bottom+.023),.104+.36*stride,.13+.42*spread),
                (v(0,.438),.104,.141),(v(0,.518),.102,.139),
                (v(0,.6),.082,.104,DARK,0)],n,MAIL)
        for i,p in enumerate(m.xyz[first:]):
            a = tau*(i%n)/n
            k = max(0,(.59-p[1])/(.59-bottom))
            p[0] += k*(.55*stride*sin(a)+.008*cos(6*a))
            p[1] += k*(.009*sin(3*a)+.034*max(0,-cos(a))**16)
            p[2] += .005*k*sin(11*a)
        mail_edge(m,first,n,hem)
    if cleric or zeal:
        # A second, heavier habit shows below the slanted overskirt.
        first = len(m.xyz)
        bottom = .063 if cleric else .235
        n = 138
        m.loft(hem,'65402b' if name=='monk' else '977152' if zeal else 'd7c6a9',
               [(v(-.015*(1-t),bottom+(.592-bottom)*t),
                 .093+.083*(1-t),.12+.085*(1-t)) for t in np.linspace(0,1,34)],n,CLOTH)
        for i,p in enumerate(m.xyz[first:]):
            a = tau*(i%n)/n
            t = (p[1]-bottom)/(.592-bottom)
            fold = sin(11*a+2*t)+.64*cos(17*a-2*t)+.58*cos(6*a-5*t)
            fold += .29*sin(28*a+.77*sin(9*a)+3*t)*(.44+.56*t)
            p += (1-t)*v(.012*fold*cos(a)-.028*sin(a),.008*fold,-.012*fold*sin(a))
            m.colours[first+i] *= .77+.12*fold

    for front in (True,False):
        half = (1.69 if cleric else 1.49 if field else 1.32 if zeal else
                1.54 if not front else 1.07 if stock else .76 if soldier else .61)
        if not front and field:
            half = 1.57
        count = 86 if field else 144 if cleric or zeal else 116 if great else 72 if front else 96
        pull = .29 if cleric else .64 if front else .47
        # Parameterise the braid as part of the underlying surface so there
        # is no second sheet to flicker or drift away as the mantle turns.
        border = .036 if fine else .029
        rows = [0,.007,.013,border,border+.008,border+.014,border+.022]
        rows.extend(np.linspace(.084,1,34 if field else 55 if cleric or zeal or great else 42))
        first = len(m.xyz)
        for i in range(count+1):
            t = 2*i/count-1
            a = half*t+(0 if front else pi)
            x,z = cos(a),-sin(a)
            h = .347 if field else .22 if stock else .236
            h += .005*sin(a*3)+.003*sin(6*a)
            wind = 0.
            if cleric:
                h = .104+.014*sin(5*a)+(.118*(.5+.5*sin(a+.28)) if name=='monk' else 0)
            if zeal:
                h = .207+.102*t+.033*cos(5*a)+.018*sin(14*a)
                h -= .025*max(0,sin(51*a+.78*sin(35*a)))**3+.024*(i%13==0)
            if soldier or great or angel:
                if front:
                    h = {'paladin':.25,'inquisitor':.146,'seraph':.173,
                         'radiant-spirit':.131}.get(name,.21)
                    h += (.042*t*t+.076*t if name!='paladin' else .008*sin(4*t))
                else:
                    h = (.096 if angel else .205)+.037*t+.035*sin(5*a)
                    wind = (.449 if angel else .185 if name=='sacred-warrior' else .045)
                    wind *= .67+.33*x*x
            # The broad folds fan asymmetrically from the belt. Smaller
            # tension creases die away before reaching the bottom.
            for j,u in enumerate(rows):
                fall = 1-u
                fold_angle = a if front else a-pi
                phase = fold_angle*(8 if field or cleric else 6)+.52*sin(5*t+2*u)+.68*u
                valley = sin(phase)+.36*cos(2*phase+.54)+.28*sin(13*t-4*u)
                ripple = cos(17*a+4*u)+.52*sin(29*a-5*u)
                depth = (.011 if field else .018)*valley*(.46+.54*fall)
                depth += .004*ripple+.006*sin(33*u+5*a)*u**4
                # Finer compression fans out from the side seam at the belt.
                bias = (a if front else a-pi)+.052*sin(11*u+3*t)+.06*u
                pinch = (.5+.5*cos(24*bias+1.5*sin(6*t)))**4
                tuck = pinch*u**2*(1-u)*.038
                depth += .002*sin(21*bias-11*u)*sin(pi*u)-tuck
                lift = (.005 if field or soldier else .009)*valley+.003*sin(8*a+4*u)
                dx = length if front else length*.89
                if front and (soldier or great or angel):
                    dx = .193+.38*stride if soldier else .188+.23*stride
                side = -.49*stride*z if not cleric else -.029*z
                if not front and (angel or great):
                    lift += .048*cos(6*t+4*u)
                    depth += .049*sin(7*t+3*u)*fall
                p = v(x*(.096*u+dx*fall+depth)+side*fall-wind*fall**1.42,
                      .617*u+(h+lift)*fall,
                      z*(.115*u+width*fall+depth))
                if front and (soldier or angel or great):
                    p[2] += (.052 if not angel else .018)*fall
                    p[0] += .023*sin(pi*u)+.03*max(0,-z)*fall
                    if name=='sacred-warrior':
                        p[2] += .081*fall
                        p[0] -= .082*fall
                if not front and angel:
                    p[2] += (.163+.096*sin(5*t+3*u))*fall**1.4
                if not front and (soldier or stock):
                    # The mail skirt flares as it approaches the knee. Leave
                    # room over its rolled edge even in the deepest pleats.
                    flare = sin(pi*min(1,fall*.78))
                    p += flare*v(.043*x,0,.027*z)
                if front and zeal:
                    p[0] += .051*fall
                if field or stock:
                    p[0] += .011*x*sin(pi*u)
                tint = cloth
                seam = min(i,count-i)
                if not zeal and name!='monk':
                    if j in (0,1,4) or (fine and seam == 0):
                        tint = GOLD if fine else OCHRE
                    elif j in (2,3) or (fine and seam in (1,2)):
                        tint = band
                    elif fine and (j == 6 or seam == 3):
                        tint = OCHRE
                    if j in (1,4) or seam == 1:
                        p += .0028*v(x,0,z)
                elif j<3:
                    tint = '825132' if name=='monk' else '866448'
                bone = drape(hem,legs,z,u,pull)
                k = m.point(bone,p,tint,CLOTH)
                m.colours[k] *= .91+.103*valley+.041*ripple-22*tuck
                if j and i and (front or j != 3):
                    l = k-len(rows)
                    m.tris.extend([(l-1,k-1,k),(l-1,k,l)])
        bound_edge(m,range(first,first+(count+1)*len(rows),len(rows)),front,fine,zeal or name=='monk')
        if not front:
            # Weave the player's colour into the back hem. Duplicate the two
            # boundary rows for the distinct material, inheriting their exact
            # creases and weights so the trim stays sewn in during movement.
            for i in range(count+1):
                a = first+i*len(rows)+2
                for idx in (a,a+1):
                    k = m.point(hem,m.xyz[idx].copy(),BLUE,TEAM)
                    m.bones[k],m.weights[k] = m.bones[idx],m.weights[idx]
                if i:
                    m.tris.extend([(k-3,k-1,k),(k-3,k,k-2)])
        elif great or angel:
            # Draped sun embroidery sits on the central portion of the tabard.
            applique(m,first,count,rows,hem,legs,half,pull)
    return hem


def applique(m,first,count,rows,hem,legs,half,pull):
    def on_cloth(t,u):
        x = (1+t)*.5*count
        i = int(x)
        j = int(np.searchsorted(rows,u))-1
        mix = (u-rows[j])/(rows[j+1]-rows[j])
        a = first+i*len(rows)+j
        b = a+len(rows)
        p = m.xyz[a]*(1-mix)+m.xyz[a+1]*mix
        q = m.xyz[b]*(1-mix)+m.xyz[b+1]*mix
        return p+(q-p)*(x-i)+.002*X
    for j in range(24):
        a = j*tau/24
        line = []
        bindings = []
        for r in (.09,.25,.43,.65,.99):
            f = r*(.73 if j%2 else 1.)
            t,u = .57*f*sin(a),.365+.16*f*cos(a)
            line.append(on_cloth(t,u))
            bindings.append(drape(hem,legs,-sin(half*t),u,pull))
        for i,p in enumerate(line):
            d = unit(line[min(i+1,4)]-line[max(i-1,0)])
            w = unit(np.cross(X,d))*(.001,.005,.006,.003,.00025)[i]
            k = m.point(bindings[i],p-w,BRONZE,CLOTH)
            m.point(bindings[i],p+.001*X,GOLD,CLOTH)
            m.point(bindings[i],p+w,OCHRE,CLOTH)
            if i:
                m.tris.extend([(k-3,k,k-2),(k-2,k,k+1),(k-2,k+1,k-1),(k-1,k+1,k+2)])


def tassets(m,legs,steel,heavy):
    """Flared, scalloped plates on the outside of each thigh, lapping downwards."""
    for s in SIDES:
        joint = legs[s]
        hip = m.joints[joint][2]
        knee = m.joints[joint+1][2]
        tiers = 4 if heavy else 3
        for k in range(tiers):
            def at(t,u,lift=0):
                a = t*(1.71 if heavy else 1.59)
                h = .559-k*.051+.069*u+.014*t*t-.008*cos(4*a)*(1-u)
                shift = (hip[1]-h)/(hip[1]-knee[1])
                depth = .116-.025*shift-.017*u+.006*(tiers-k)/tiers
                width = .107-.013*shift-.012*u
                return v(shift*knee[0]+sin(a)*(depth+lift),h,
                         s*(.067+shift*abs(knee[2]-hip[2])+cos(a)*(width+lift)))
            profile = [(0,-.006,DARK),(.015,.002,BRONZE),(.046,.004,EDGE),
                       (.09,.003,GOLD),(.116,.002,BRONZE),(.15,.001,steel),
                       (.47,.002,steel),(.86,0,steel),(1,-.002,IRON)]
            # The ridge fans over the upper thigh. The flange flattens
            # under the plate above it while the lower lip curls inwards.
            noble = m.name in KNIGHTS
            if noble:
                profile[6:7] = [(.186,.001,BRONZE),(.21,.0018,GOLD),(.24,.0013,steel),
                                (.36,.002,steel),(.47,.002,steel),(.68,.001,steel)]
            steps = 124 if noble else 68 if heavy else 58
            for i,t in enumerate(np.linspace(-1,1,steps+1)):
                for j,(u,r,tint) in enumerate(profile):
                    line = t*(1+.12*u)
                    flute = (.5+.5*cos((36 if noble else 24)*line))**4
                    p = at(t,u,r+.0028*flute*sin(pi*u))
                    idx = m.point(joint,p,BRONZE if i in (0,steps) else tint,METAL)
                    m.colours[idx] *= .94+.11*flute
                    if i and j:
                        b = idx-len(profile)
                        pair = [(b-1,idx-1,idx),(b-1,idx,b)]
                        m.tris.extend(pair if s>0 else [t[::-1] for t in pair])
            for t in (-.81,.81):
                pin(m,joint,at(t,.23,.002),unit(v(sin(t*1.6),.2,s*cos(t*1.6))),.005,GOLD)
            if noble:
                # Brass leaf pairs worked into the reveal between two lames.
                for t in np.linspace(-.68,.68,9):
                    d = unit(v(sin(t*1.71),.12,s*cos(t*1.71)))
                    for side in SIDES:
                        m.vane(joint,at(t,.22,.004),at(t+.066*side,.5,.005),
                               .0027,d,BRONZE,GOLD,METAL,.46)
                    pin(m,joint,at(t,.29,.003),d,.0028,'d6a64c')


def collar(m,chest,plate,steel):
    # The collar rests on a dark mail standard. The throat of the cuirass
    # rises behind the chin, with a folded rim and a lower articulated flange.
    if plate:
        # Tuck the mail under the two sloping plates at the throat.
        m.loft(chest,'4b4643',[(v(0,.881),.083,.112),(v(.003,.916),.074,.089),
               (v(.009,.948),.063,.068),(v(.011,.96),.059,.061)],40,MAIL,smooth=2)
    else:
        m.loft(chest,'4b4643',[(v(0,.881),.102,.139),(v(.003,.916),.094,.103),
               (v(.012,.948),.069,.074),(v(.014,.964),.061,.063)],40,MAIL,smooth=2)
    if plate:
        for j in range(2):
            start = len(m.xyz)
            n = 148
            for i,(h,d,w,col) in enumerate([
                    (.888,.118,.165,BRONZE),(.89,.124,.167,EDGE),
                    (.894,.125,.166,GOLD),(.898,.122,.165,BRONZE),
                    (.9,.121,.163,steel),(.91,.109,.138,steel),
                    (.92,.099,.111,steel),(.926,.095,.102,IRON)] if not j else [
                    (.909,.111,.132,BRONZE),(.912,.116,.135,EDGE),
                    (.915,.114,.133,GOLD),(.919,.109,.125,steel),
                    (.932,.091,.102,steel),(.942,.084,.093,steel),
                    (.946,.084,.093,BRONZE),(.948,.087,.095,GOLD),
                    (.951,.087,.095,EDGE),(.952,.08,.087,IRON)]):
                for a in np.arange(n)*tau/n:
                    front = max(0,cos(a))
                    drop = (.029 if not j else .016)*front**4
                    # The forward edge needs clearance over both the breast
                    # and the mail. Return the top lip towards the neck.
                    flare = .018*front**2*min(1.,(.953-h)/.04)
                    p = v(.002+(d+flare)*cos(a),h-drop+.006*sin(a)**2,
                          -(w+.009*front)*sin(a))
                    flute = (.5+.5*cos(24*a+.28*i))**4
                    if i in (4,5):
                        p += .0023*flute*v(cos(a),0,-sin(a))
                    k = m.point(chest,p,col,METAL)
                    m.colours[k] *= .92+.13*flute
                if i:
                    m.join(start+n*(i-1),n)
            # Flush rivet heads and folded brass piping follow the dip of
            # each plate below the jaw, including the hidden rear closure.
            if m.name != 'sacred-warrior':
                for k in range(0,n,7):
                    a = k*tau/n
                    axis = unit(v(cos(a),.58,-sin(a)))
                    p = m.xyz[start+n*4+k]
                    pin(m,chest,p,axis,.0034,GOLD)
                    ring(m,chest,p+.0007*axis,axis,.0038,.00088,BRONZE,n=12)
                edge = [(m.xyz[start+n+k%n],.0018,.0018,GOLD) for k in range(n+1)]
                sweep(m,chest,edge,Y,METAL,8)
    else:
        # Bound edge around the open neck of the sleeveless linen surcoat.
        n = 52
        m.loft(chest,'927855',[(v(0,.886),.108,.156,'76583a'),
               (v(0,.89),.109,.158,'d1ac76'),(v(0,.896),.107,.155,'886e51'),
               (v(0,.9),.103,.15,'bd9f75')],n,CLOTH)
        # Alternate link pitch at the exposed neck of the mail shirt. The
        # upper course shrinks towards the throat under the helmet rim.
        for j in range(2 if m.name=='footman' else 3):
            for i in range(n):
                a = tau*(i+.5*(j%2))/n
                p = v(.002+.002*j+(.101-.006*j)*cos(a),.902+.011*j,
                      -(.121-.011*j)*sin(a))
                normal = v(cos(a),1.25 if j%2 else .13,-sin(a))
                ring(m,chest,p,normal,.0078-.0005*j,.00156,
                     'a1998d' if (i+j)%3 else '67605a',v(sin(a),0,cos(a)),
                     n=12,sides=5,stretch=1.09)


def stole(m,hem,zeal):
    """Front length of the priest's stole or the zealot's torn votive cloth."""
    n = 36
    w = .051 if zeal else .057
    rows = 32
    def at(t,u):
        x = .133+.131*(1-u)**.69+.006*cos(4*t+u*5)
        z = .014+.042*(1-u) if zeal else .018*sin(4*u)
        low = .155+.014*sin(22*t)+.021*t if zeal else .102+.056*abs(t)
        return v(x,low*(1-u)+.61*u,z-w*t*(1.25-.36*u))
    for i,t in enumerate(np.linspace(-1,1,n+1)):
        for j,u in enumerate(np.linspace(0,1,rows+1)):
            edge = min(i,n-i)
            tint = ('b79259' if edge < 2 else 'dec598') if zeal else (
                BRONZE if edge==0 or j==0 else GOLD if edge in (1,3) or j==1 else
                '725032' if edge==2 else IVORY)
            k = m.point(blend(hem,0,max(0,5*u-4)),at(t,u),tint,CLOTH)
            if i and j:
                l = k-rows-1
                m.tris.extend([(l-1,k-1,k),(l-1,k,l)])
    if zeal:
        rosette(m,hem,at(0,.27)+.007*X,X,.041,rays=16)
    else:
        # Finish the contiguous cloth grid before attaching fringe to its edge.
        for t in np.linspace(-1,1,n//2+1):
            p = at(t,0)
            m.tube(hem,OCHRE,p,p-.021*Y+.004*t*Z,.0025,.0015,7,CLOTH)
        for k in range(7):
            mid = .15+.108*k
            for s in SIDES:
                path = [at(.49*s*sin(pi*t),mid+.054*cos(pi*t))+.002*X for t in np.linspace(0,1,12)]
                sweep(m,hem,[(p,.002,.003,GOLD) for p in path],X,CLOTH,6)
            pin(m,hem,at(0,mid)+.002*X,X,.005,BRONZE)


def habit(m,chest,cloth,priest):
    # A short, separate shoulder cape with an asymmetric dip on the breast.
    first = len(m.xyz)
    n = 184
    for j,u in enumerate(np.linspace(0,1,36)):
        for a in np.arange(n)*tau/n:
            front = max(0,cos(a))
            pleat = (.5+.5*sin(22*a+5*u+sin(7*a)))**3
            wave = .009*sin(11*a+u)+.007*cos(6*a-2*u)-.007*pleat
            depth = .104+(.059+wave)*(1-u)**.56
            width = .122+(.115+wave)*(1-u)**.64
            low = .801-.086*front**3+.013*sin(4*a)
            p = v(depth*cos(a),low*(1-u)+.966*u,-width*sin(a))
            if j < 5:
                p += (.0025 if j in (1,3) else -.0006)*v(cos(a),0,-sin(a))
            tint = (GOLD if priest else '45291b') if j in (0,3) else cloth
            if priest and j in (1,2):
                tint = INDIGO
            index = m.point(chest,p,tint,CLOTH)
            m.colours[index] *= .87+wave*11
        if j:
            m.join(first+(j-1)*n,n)
    if priest:
        # A scalloped bullion edging, worked into the lower fold of the cape.
        for i in range(0,n,4):
            path = []
            for k in range(9):
                t = k/8
                a = tau*(i+4*t)/n
                idx = first+(i+k//2)%n
                j = 4+round(2.8*sin(t*pi))
                p = m.xyz[idx+j*n]
                b = m.xyz[first+(i+k//2+1)%n+j*n]
                mid = (p+b)*.5 if k%2 else p
                path.append((mid+.002*v(cos(a),0,-sin(a)),.0016,.0014,GOLD))
            sweep(m,chest,path,Y,CLOTH,7)
    if not priest:
        # Cast a broken shadow across the sleeves with loose, uneven yarns
        # issuing from the edge of the coarse wool capelet.
        for idx in range(n):
            p,q = m.xyz[first+idx],m.xyz[first+(idx+1)%n]
            a = tau*idx/n
            normal = v(cos(a),0,-sin(a))
            for k in range(3):
                phase = 7.18*idx+2.3*k
                root = p+(q-p)*(k+.5)/3
                length = .004+.007*(1+sin(phase))+.003*cos(7*a)
                yarn = []
                for t in (0,.25,.61,1):
                    pos = root+normal*(.002+.003*sin(4*t+phase)*t)-Y*t*length
                    r = .0013*(1-.72*t)
                    yarn.append((pos,r,r,'99724f' if k else '57311d'))
                sweep(m,chest,yarn,q-p,CLOTH,5)
        # Small hanging medallion and individual links in the neck chain.
        for s in SIDES:
            for j in range(16):
                t = j/16
                p = v(.172-.061*t*t,.766+.137*t,s*.112*t)
                ring(m,chest,p,unit(X+.86*s*Z*(j%2)),.006,.0013,BRONZE,n=10,sides=5,stretch=1.28)
        rosette(m,chest,v(.169,.753),X,.027)
    # Twisted cord drawn in above the hip and tied at the front.
    for strand in range(3):
        path=[]
        for a in np.linspace(0,tau,217):
            twist = 32*a+strand*tau/3
            p = v((.128+.004*cos(twist))*cos(a),.61+.004*sin(twist)-.008*cos(a),
                  (.147+.004*cos(twist))*sin(a))
            path.append((p,.005,.005,'d5b27b' if strand else '88603c'))
        sweep(m,0,path,Y,CLOTH,7)
    for s in SIDES:
        p = v(.144,.601,.052*s if priest else .013*s)
        q = v(.211,.36+.027*s,.089*s if priest else .026*s)
        for j in range(3):
            path=[]
            for t in np.linspace(0,1,69):
                a = tau*(t*9+j/3)
                r = (1-t)*p+t*q+v(.004*cos(a)+.008*sin(pi*t),0,.004*sin(a))
                path.append((r,.004,.004,LINEN if j else '90704d'))
            sweep(m,0,path,Z,CLOTH,6)
        m.oval(0,LINEN,q,(.013,.018,.013),14)
        # Bound neck and splayed, uneven ends of each tassel.
        for j in range(4):
            ring(m,0,q-(.005+j*.003)*Y,Y,.012-.0006*j,.0019,
                 GOLD if priest else '9b7643',across=X,n=22)
        for j in range(32):
            a = tau*j/32
            strands = []
            for t in np.linspace(0,1,7):
                direction = a+.18*sin(5*t+j)
                radius = .008+(.007+.004*sin(3.57*j))*t**2
                pos = q + radius*v(cos(direction),0,sin(direction))
                pos += t*v(.008*t,-.061+.006*sin(2.3*j),.006*s*t)
                strands.append((pos,.0018,.0018,OCHRE if j%3 else LINEN))
            sweep(m,0,strands,Z,CLOTH,6)


def leather_jerkin(m,chest):
    # Riveted leather courses curve around the Marksman's chest. The straps
    # run over both shoulders and end at a pair of pierced buckles.
    for i in range(4):
        y = .637+.032*i
        d,w = .117+.003*i,.139+.003*i
        m.loft(chest,'76462b',[(v(.002,y+h),d+r,w+r,c) for h,r,c in [
            (0,-.003,BOOT),(.003,.002,'b18251'),(.006,.002,'835032'),
            (.023,0,'62402c'),(.037,-.004,'412c22')]],56,LEATHER)
        for j in range(14):
            a = (j+.5*(i%2))*tau/14
            pin(m,chest,v(.002+d*cos(a),y+.015,w*sin(a)),v(cos(a),0,sin(a)),.004,BRONZE)
    for s in SIDES:
        path = [v(x,y,s*z) for x,y,z in [
            (.099,.667,.079),(.105,.74,.082),(.111,.79,.095),(.103,.852,.108),
            (.082,.903,.119),(.029,.933,.122),(-.036,.929,.117),(-.083,.894,.104),
            (-.106,.812,.085),(-.088,.676,.073)]]
        sweep(m,chest,[(p,.019,.005,'764127') for p in path],Z,LEATHER,12)
        for edge in SIDES:
            sweep(m,chest,[(p+edge*.016*Z,.002,.004,'bb8850') for p in path],Z,LEATHER,7)
        p = v(.112,.84,s*.103)
        for edge in SIDES:
            m.tube(chest,GOLD,p+.022*edge*Y-.021*Z,p+.022*edge*Y+.021*Z,.003,n=9,finish=METAL)
            m.tube(chest,GOLD,p+.021*edge*Z-.022*Y,p+.021*edge*Z+.022*Y,.003,n=9,finish=METAL)
        m.tube(chest,GOLD,p+.002*X,p+.003*X+.025*Y,.002,n=9,finish=METAL)


def fauld(m,chest,steel,angel):
    """Three dished waist lames seated inside one another, each with a
    rolled edge. The lowest one pulls down into the belt at the sternum."""
    for k in range(3):
        y = .629+k*.039
        d = .121+.006*k
        w = .142+.002*k
        start = len(m.xyz)
        m.loft(chest,steel,[(v(.002,y+h),d+r,w+r,col) for h,r,col in [
                (0,-.005,SHADOW),(.002,.003,BRONZE),(.005,.004,EDGE),
                (.008,.003,GOLD),(.011,.001,BRONZE),(.013,.001,steel),
                (.032,-.004,steel),(.049,-.008,IRON)]],64,METAL)
        for i,p in enumerate(m.xyz[start:]):
            a = tau*(i%64)/64
            ridge = max(0,cos(a))
            p[1] += .022-.033*ridge**3-.01*abs(sin(a))
            p[0] += .009*ridge**18
            if angel:
                p[1] += .008*cos(6*a)
        for s in SIDES:
            p = v(.002+.62*d,y+.028,.79*w*s)
            pin(m,chest,p,unit(v(.62,0,s*.79)),.005,GOLD)
    for i in range(-4,5):
        a = i*.352
        d = v(cos(a),0,sin(a))
        p = v(.123*d[0],.612,.14*d[2])
        m.loft(0,BRONZE,[(p+d*offset,r,r*1.36,col) for offset,r,col in [
                (-.009,.013,BRONZE),(.002,.017,GOLD),(.006,.016,EDGE),
                (.007,.013,BRONZE),(.01,.009,GOLD)]],14,METAL,d,Y)
    rosette(m,0,v(.144,.612),X,.034,rays=10)


def pilgrim(m,chest):
    # The zealot wears a torn sash over the right clavicle and a pendant
    # on the bare side of his chest, with rough cord over the folded waist.
    path = [v(x,y,z) for x,y,z in [
            (.115,.603,.03),(.125,.668,.05),(.12,.766,.066),(.122,.835,.082),
            (.099,.885,.107),(.054,.918,.117),(.011,.928,.121),
            (-.051,.912,.108),(-.093,.86,.089),(-.108,.785,.069),(-.107,.606,.022)]]
    for i in range(6):
        strip = [(p+v(.003*sin(t*4+i),0,.012*(i-2.5)+.003*cos(t*3+i)),.01,.006,
                  'b3966f' if i%2 else 'bfa783') for t,p in enumerate(path)]
        sweep(m,chest,strip,Z,CLOTH,10)
    for s in SIDES:
        # Carry the cord over both clavicles and around the nape. Interpolate
        # in the direction of the chain so the flat lace never twists at the top.
        knots = [v(x,y,s*z+shift) for x,y,z,shift in (
            (.146,.77,.002,-.032),(.135,.812,.025,-.024),(.114,.851,.048,-.015),
            (.088,.883,.067,-.007),(.057,.909,.081,0),(.021,.923,.087,0),
            (-.009,.925,.084,0),(-.039,.92,.075,0),(-.063,.913,.048,0),
            (-.074,.91,.023,0),(-.075,.909,0,0))]
        line = [(p,.0028,.0028,BOOT) for p in knots]
        sweep(m,chest,line,unit(Y-X),LEATHER,10)
        for i in range(1,4):
            p = knots[i]
            ring(m,chest,p,unit(knots[i+1]-knots[i-1]),.0032,.00093,BRONZE,X,n=12)
    rosette(m,chest,v(.146,.759,-.032),X,.024)
    for i in range(4):
        for strand in range(3):
            path=[]
            for a in np.linspace(0,tau,216):
                turn = 19*a+strand*tau/3+.9*i
                r = .006*cos(turn)-.003*i
                p = v((.125+r)*cos(a),.56+.015*i+.016*sin(a+1.6*i)+.006*sin(turn),
                      (.143+r)*sin(a))
                path.append((p,.006,.006,('835339','ad895c','b89970')[(i+strand)%3]))
            sweep(m,0,path,Y,CLOTH,7)


def dress_infantry(m,chest,legs,stride,spread,steel,cloth):
    name = m.name
    angel, great = name in ANGELS, name in KNIGHTS
    zeal, cleric = name=='zealot', name in CLERGY
    stock, field = name=='marksman', name in FIELD
    plated = not (cleric or field or zeal or stock)
    hem = skirt(m,cloth,legs,stride,spread)
    start = len(m.tris)
    shell = SKIN if zeal else '613a26' if stock else steel if angel or great else cloth
    mode = METAL if great or angel else 10 if zeal else LEATHER if stock else CLOTH
    breast(m,chest,shell,mode,zeal)
    surface = m.tris[start:]
    if cleric:
        start = len(m.tris)
        habit(m,chest,cloth,name=='priest')
        if name=='priest':
            sunburst(m,chest,v(.149,.808),.061,surface+m.tris[start:])
            stole(m,hem,False)
        return
    if zeal:
        pilgrim(m,chest)
        stole(m,hem,True)
        return
    collar(m,chest,plated,steel)
    girdle(m,BRONZE if great or angel else BOOT,great or angel,False)
    if plated:
        tassets(m,legs,steel,angel or great)
    if angel or great:
        fauld(m,chest,steel,angel)
    if stock:
        leather_jerkin(m,chest)
    if not (angel or great):
        sweep(m,0,[(v(x,y,z),w,.004,'604027') for x,y,z,w in [
              (.12,.622,.038,.016),(.133,.603,.037,.016),(.131,.573,.036,.015),
              (.158,.515,.039,.015),(.172,.458,.046,.014),(.17,.448,.049,.004)]],
              Z,LEATHER,12)
    size = .034 if field else .06 if stock else .074
    sunburst(m,chest,v(.14,.822 if plated else .825),size,surface)
