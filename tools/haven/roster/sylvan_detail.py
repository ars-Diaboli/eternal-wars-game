"""Closer views of the woodland courts. Dimensions are in the shared battle bind pose."""
from math import cos, sin, tau

import numpy as np

from skin import (BOOT, BRONZE, CLOTH, EDGE, FUR, GOLD, IVORY, LIGHT, LINEN, METAL,
                  PALE, SHADOW, SIDES, STEEL, WOOD, X, Y, Z, blend, colour, unit, v)
from wings import sample


TIMBER, LEATHER, SKIN = 6, 7, 10
PINE, MOSS, EMERALD = '213824', '708039', '17987b'
UMBER, MALT, SILVER = '493323', 'a37746', 'd4d7de'


def cord(m, bone, paint, path, radius, finish, n=7, steps=2, highlight=None):
    """Transport a taper along a bent centreline, keeping the highlight on its ridge."""
    first = len(m.xyz)
    span = steps*(len(path)-1)
    nodes = [sample(path, i/span) for i in range(span+1)] if steps > 1 else path
    axis = unit(nodes[1]-nodes[0])
    right = X if abs(axis[0]) < .79 else Z
    body = colour(paint)
    light = colour(highlight) if highlight else body
    for i, p in enumerate(nodes):
        tangent = unit(nodes[min(i+1, span)]-nodes[max(0, i-1)])
        right = unit(right-tangent*np.dot(right, tangent))
        normal = np.cross(tangent, right)
        r = radius if np.isscalar(radius) else max(.00024, sample(radius, i/span))
        for j in range(n):
            a = tau*j/n
            m.point(bone, p+r*(right*cos(a)+normal*sin(a)), light if j in (0, n//2) else body, finish)
        if i:
            m.join(first+(i-1)*n, n)
    last = first+span*n
    for i in range(1, n-1):
        m.tris.extend([(first, first+i+1, first+i), (last, last+i, last+i+1)])


def band(m, bone, paint, centre, axis, radius, thickness, finish=METAL, count=20, width=None):
    from .workshop import loop
    axis = unit(axis)
    a = unit(np.cross(axis, Z if abs(axis[2]) < .95 else X))
    b = np.cross(axis, a)
    ring = [centre+radius*a*cos(i*tau/count)+(width or radius)*b*sin(i*tau/count) for i in range(count)]
    loop(m, bone, ring, thickness, paint, finish, axis, 6)


def lens(m, bone, paint, point, normal, width, height, depth, finish, vertical=Y, sides=14):
    m.loft(bone, paint, [(point+normal*depth*t, height*r, width*r)
                          for t, r in ((-.95,.23),(-.67,.75),(0,1),(.67,.75),(.95,.23))],
           sides, finish, normal, vertical, smooth=2)


def jewel(m, bone, centre, normal, r, trim, stone=EMERALD):
    n = unit(normal)
    band(m, bone, trim, centre, n, r, r*.12)
    m.loft(bone, stone, [(centre-.34*r*n, r, r, UMBER), (centre+.12*r*n, .84*r, .84*r),
                         (centre+.56*r*n, .51*r, .51*r)], 8, METAL, n, Y)
    for i in range(8):
        d = unit(np.cross(n, Y))*cos(tau*i/8)+Y*sin(tau*i/8)
        m.spike(bone, trim, centre+.94*r*d, centre+.68*r*d+.29*r*n, r*.17, METAL, 7)


def leaf_panel(m, joint, root, point, normal, width, body, edging, mat, curve):
    """Arch the lamella across its width, with a folded rim and a raised midrib."""
    side = unit(np.cross(point-root, normal))
    normal = unit(normal)
    rails = (-1, -.92, -.81, -.48, -.09, 0, .09, .48, .81, .92, 1)
    outline = [(.0,.48),(.09,.74),(.22,.97),(.35,1),(.51,.91),(.67,.78),
               (.81,.57),(.89,.36),(.963,.145),(1,.026)]
    base, rim = colour(body), colour(edging)
    for i, (t, w) in enumerate(outline):
        p = root+(point-root)*t + normal*curve*sin(t*tau*.5)
        start = len(m.xyz)
        for u in rails:
            h = (.112-.401*u*u+.058*(abs(u) == .92)+.072*(u == 0))*width*w
            pigment = rim if abs(u) >= .92 else base*(.63 if abs(u) == .81 else 1.15 if not u else 1)
            m.point(joint, p+side*u*w*width+normal*h, pigment, mat)
        if i:
            for b in range(start, start+len(rails)-1):
                a = b-len(rails)
                m.tris.extend([(a,a+1,b), (b,a+1,b+1)])
    if width>.033:
        from .sylvan_relief import veins
        grid = np.asarray(m.xyz[start-9*len(rails):]).reshape((10,len(rails),3))
        veins(m,joint,grid,normal,width,edging,body,mat)
    if mat == METAL or width > .06:
        for s in SIDES:
            for i in range(2, 6):
                k = start - (len(outline)-i)*len(rails)+5
                p = m.xyz[k]
                q = m.xyz[k+len(rails)+3*s]
                m.vane(joint, p, q, width*.049, normal, edging, body, mat, .42)


def membrane(m, joint, high, upper, root, axis, width, across, normal, edge):
    """Dragonfly cells or a scalloped butterfly wing with a band of ocelli."""
    def surface(t, u):
        sin_t = sin(t*tau*.5)
        spread = width*(.004+sin_t**(.72 if high else .84))*(1 if upper else 1-.64*t)
        if high and u > 0:
            spread *= 1-.19*u**4*sin(7*t*tau)**2
        bend = (.069 if upper else -.105)*sin_t
        return root+axis*t+across*(bend+u*spread)+normal*(.058-.025*u*u)*sin_t

    pigment = [colour(code) for code in (('282244','6754a2','5176b5','b480bf') if high else
                                         ('163321','48754e','195148','8d9445'))]
    border = colour(edge)
    gold = colour('e8b254')
    columns = 21
    for i in range(57):
        t = i/56
        start = len(m.xyz)
        for j in range(columns):
            u = j/10-1
            mark = ((t-.545)*6)**2+((u-.62)*4.1)**2
            tint = pigment[1]+(pigment[2]-pigment[1])*(.5+.47*sin(11*t+3*u))
            if high and mark < 1:
                tint = gold if mark > .64 else pigment[0] if mark > .08 else pigment[-1]
            if abs(u) >= .9:
                tint = border if abs(u) == 1 else pigment[-1]
            elif abs(u) > .3 and abs(cos(7*t*tau+u)) > .992:
                tint = gold
            idx = m.point(joint, surface(t,u), tint*(.63+.46*t+.09*sin(u*6)), 9)
            m.finish[idx] = (9, .5+.5*u, t)
        if i:
            for b in range(start, start+columns-1):
                a = b-columns
                m.tris.extend([(a, b, a+1), (b,b+1,a+1)])
    for u in (-1, 0, 1):
        line = [surface(i/56,u) for i in range(57)]
        cord(m, joint, edge, line, [.005-.003*i/56 for i in range(57)], METAL, 5, 1, GOLD)
    # Secondary cells between the main veins, elongated on the dragonfly
    # and scalloped near the ocelli on the upper butterfly wings.
    from .sylvan_relief import tracery
    cells = []
    for sign in SIDES:
        for i in range(23):
            start_t = .056+i*.037
            line = []
            for u in np.linspace(0,1,11):
                t = start_t+(.061 if high else .083)*u+.006*sin(6.28*u)
                w = (.09+.85*u) if i%2 else (.42+.53*u)
                line.append(surface(t,sign*w)+.00085*normal)
            cells.append(line)
    tracery(m,joint,cells,np.linspace(.0017,.00045,11),
            ('76579e','c39775','6671b8') if high else ('6f853d','99a254','407154'),CLOTH)
    for s in SIDES:
        for i in range(1, 7):
            vein = [surface((i-1.08+1.05*q**.74)/7.08+.014,s*q)
                    for q in (0, .19, .45, .68, .84, 1)]
            cord(m, joint, edge, vein, [.004,.003,.003,.002,.0017,.0012], METAL, 5, 2, MALT)


def shoulder_wrap(m,chest,green,trim,high,druid,archer):
    """Bias-cut shoulder yoke, split to allow each bow arm to clear the cloak."""
    fur = druid and high
    paint = colour('5e4331' if fur else green)
    for s in SIDES:
        def surface(t,h):
            a = (.86 if archer else .17)+(2.28 if archer else 2.97)*t
            d = v(cos(a),0,s*sin(a))
            edge = .754+.121*cos(a)-.024*sin(9*t)
            if archer:
                edge += .124*(1-t)**3
            ripple = sin(29*t+1.6*h)+.38*cos(51*t+3*h)
            r = (.193+.061*sin(a)+.016*ripple)*(1-h)+.088*h
            r += .034*sin(a)**4*sin(3.14*h)
            r += .039*sin(3.14*h)+.008*cos(6*tau*h+2*t)
            y = edge*(1-h)+(.932-.015*cos(a))*h+.024*sin(a)**4*sin(3.14*h)
            return v(r*d[0],y+.051*sin(3.14*h)-.007*ripple*(1-h),r*d[2])
        for i in range(53):
            for j in range(23):
                p = surface(i/52,j/22)
                hue = trim if not fur and (j in (0,2,21) or i==0) else paint*(.93+.18*cos(j*1.6))
                k = m.point(chest,p,hue,FUR if fur else CLOTH)
                if i and j:
                    m.tris.extend([(k-24,k-1,k),(k-24,k,k-23)] if s>0 else
                                  [(k-24,k,k-1),(k-24,k-23,k)])
        from .sylvan_relief import collar
        collar(m,chest,s,surface,fur,trim,druid)
        if not fur:
            for h in (.014,.131,.49):
                cord(m,chest,trim if h<.1 else green,[surface(i/52,h) for i in range(53)],
                     .004 if h<.1 else .008,CLOTH,8,1,LINEN if h<.1 else None)
            for i in range(13):
                p = surface((i+.24)/13,.181)
                q = surface((i+.8)/13,.058)
                m.vane(chest,p,q,.008,unit(v(p[0],.1,p[2])),trim,LINEN,CLOTH)
        if not archer:
            d = unit(X+.48*s*Z)
            p = v(.127,.867,.079*s)
            jewel(m,chest,p,d,.029,trim,MALT if not high else EMERALD)
            cord(m,chest,trim,[p,p+v(.009,-.016,-.037*s),v(.145,.841)],.004,METAL)


FIELD_HEMS = {'hunter': .211, 'arcane-archer': .157, 'druid-elder': .111}


def field_cloak(name,u,t):
    """Use one surface for the linen, rolled hems and leaf embroidery."""
    elder = name=='druid-elder'
    hem = FIELD_HEMS[name]+.023*u*u+.008*sin(11*u)
    rib = .016*cos(16.75*u+1.4*t)+.007*sin(35*u-2.7*t)+.003*cos(57*u+4*t)
    wrap = .211 if elder else .114
    x = -.112-.146*(1-t)**1.39+rib+wrap*u**4*(1-.39*t)
    return v(x,hem+t*(.921-hem)+.008*sin(14*u+4*t)*(1-t),
             u*(.186+(.074 if elder else .038)*(1-t)+.44*rib)-.01*u**9)


def mantle(m, bone, green, trim, high, druid):
    """Let the embroidery follow the waves and the raised hem of the cape."""
    def fold(u, t):
        if m.name in FIELD_HEMS:
            return field_cloak(m.name,u,t)
        hem = .062+.122*u*u+.032*sin(11*u)
        rib = .032*cos(16.75*u+1.4*t)+.014*sin(35*u-2.7*t)+.006*cos(57*u+4*t)
        wrap = .21 if druid else .117
        x = -.103-(.312-.43*u*u)*(1-t)**1.39+rib+wrap*u**6*(1-.31*t)
        return v(x,hem+t*(.921-hem)+.021*sin(14*u+4*t)*(1-t),
                 u*(.349-.165*t+rib)-.054*u**9)
    base = colour(green)
    braid = GOLD if high and druid else trim
    from .sylvan_relief import cape
    cape(m,bone,fold,braid,druid)
    for i in range(97):
        u = i/48-1
        start = len(m.xyz)
        for j in range(35):
            t = j/34
            tint = braid if (i in (0,3,93,96) or j in (0,2)) else base*(.89+.19*cos(16.75*u+1.4*t))
            m.point(bone, fold(u,t), tint, CLOTH)
        if i:
            for b in range(start, start+34):
                a = b-35
                m.tris.extend([(a,b,b+1),(a,b+1,a+1)])
    cord(m, bone, braid, [fold(i/32-1,0) for i in range(65)], .0035, CLOTH, 6, 1)
    for s in SIDES:
        cord(m, bone, braid, [fold(s,i/24) for i in range(25)], .0047, CLOTH)
        for i in range(20):
            t = .015+i*.046
            p = fold(.967*s,t)+.003*s*Z
            for sign in SIDES:
                q = fold((.967+.027*sign)*s,t+.038)+.003*s*Z
                m.vane(bone,p,q,.009,s*Z,braid,LINEN,CLOTH,.61)
        for i in range(19):
            p = fold(s*(i+.1)/19,.017)-.003*X
            q = fold(s*(i+.9)/19,.043)-.003*X
            m.vane(bone,p,q,.008,-X,braid,LINEN,CLOTH,.39)


def abdomen(m, chest, torso):
    """Interpolate the rib cage and lay the paired abdominal muscles into its surface."""
    side = 64
    start = len(m.xyz)
    rings = np.array([[c+a*cos(i*tau/side)*X-b*sin(i*tau/side)*Z
                       for i in range(side)] for c,a,b,*_ in torso])
    segments = len(rings)-1
    for i in range(segments*6+1):
        section = sample(rings,i/(segments*6))
        for x,y,z in section:
            p = abs(z)
            bulge = 0
            if x > 0:
                # The two fans of the chest converge at the sternum.
                u = (y-.818-.078*p)/.053
                bulge = .035*np.exp(-u**4-((p-.067)/.074)**4)
                for t in (.628,.68,.732):
                    bulge += .014*np.exp(-((y-t+.08*p)/.024)**2-((p-.031)/.031)**2)
                bulge *= min(1,x/.075)*(1-.59*np.exp(-(p/.007)**2))
            m.point(blend(0,chest,i/6) if i < 6 else chest,
                    v(x+bulge,y,z),'bb8662',SKIN)
        if i:
            m.join(len(m.xyz)-2*side,side)
    last = len(m.xyz)-side
    for k in range(1,side-1):
        m.tris.extend([(start,start+k+1,start+k),(last,last+k,last+k+1)])


def proportions(m, goat, fey, druid, dance):
    """Tailor the torso, lengthen the visible legs and keep wrist and release pins fixed."""
    p = np.array(m.xyz)
    x,y,z = p.T
    group = np.array([name.split('_')[0] for name,_,_ in m.joints])[np.array(m.bones)[:,0]]
    body = np.isin(group,('Body','Spine','Mantle','Thigh','Shin','Hoof','Pennon'))
    width = .91 if goat else .84 if druid else .875 if fey else .89
    z[body] *= np.interp(y[body], [0,.38,.555,.68,.86,.97], [1,.95,width,width-.04,width+.05,.98])
    x[body] *= np.interp(y[body],[0,.32,.6,.81,.97],[.96,.95,width,width+.015,1])
    # A higher, tighter belt makes room for the pelvis and thigh above the knee.
    y[body] += np.interp(y[body],[0,.18,.32,.49,.59,.79,.93],[0,.004,.014,.026,.024,.004,0])
    head = np.isin(group,('Skull','Plume'))
    z[head] *= .94 if goat else .91 if fey else .96
    x[head] = .036+(x[head]-.036)*(.92 if dance else .965)
    y[head] += .013 if druid else .008 if goat else .005
    if druid:
        # Thin the fur yoke and roll it away from the elder's jaw.
        collar = (group=='Spine') & (abs(z)>.095)
        y[collar] -= .026*np.clip((y[collar]-.72)/.18,0,1)
    m.xyz = list(p)


def dress_torso(m, chest, waist, breadth, coat, trim, high, raw, fey, druid):
    # A sloping deltoid joins the arm to the trapezius.
    if not druid and not fey:
        for s in SIDES:
            paint = 'bb8662' if raw else coat
            m.loft(chest,paint,[(v(.008,y,z*s),w,d) for z,y,w,d in (
                (.028,.892,.053,.038),(.066,.882,.061,.041),
                (breadth*.83,.867,.054,.041),(breadth,.86,.042,.032),
                (breadth+.017,.857,.024,.018))],20,SKIN if raw else CLOTH,s*Z,X,smooth=3)
    if not fey:
        # Studs, rolled seams and a chased leaf buckle round the waist.
        for y, a, b in ((.548,waist+.033,.141),(.587,waist+.021,.124)):
            band(m,0,trim,v(0,y),Y,a,.0036,LEATHER,36,b)
        p = v(waist+.049,.562)
        jewel(m,0,p,X,.025,trim,EMERALD if high else MALT)
        for i in range(-7,8):
            if not i:
                continue
            a = i*.369
            n = v(cos(a),0,sin(a))
            lens(m,0,trim,v((waist+.028)*cos(a),.565,.131*sin(a)),
                 n,.006,.007,.004,METAL,sides=12)
    if raw:
        # A rough overlapping hide apron below the broad leather belt.
        for i in range(-5,6):
            a = .275*i
            d = v(cos(a),0,sin(a))
            root = v(0,.543)+.129*d
            tip = v(-.018,.304+.037*sin(i*3.1)+.035*abs(sin(a)))+.212*d
            leaf_panel(m,0,root,tip,d,.053,'6d5842' if i%2 else '564834','918064',LEATHER,.022)
            for j in range(5):
                q = tip+.009*(j-2)*np.cross(Y,d)
                cord(m,0,'70563d',[.43*root+.57*q+.027*d,q,q-.023*Y+.004*d],
                     [.007,.005,.0004],FUR,6,3,MALT)
        for s in SIDES:
            cord(m,chest,'ce9975',[v(.016,.916,.029*s),v(.071,.873,.054*s),
                 v(.064,.875,.125*s),v(.009,.878,.178*s)],
                 [.008,.013,.016,.005],SKIN,12,4)
            for i in range(13):
                p = v(.112+.017*sin(i),.801+.044*cos(i*.77),s*.004*i)
                m.vane(chest,p,p+v(.002,-.033,.008*s),.0029,X,'73442f','986142',FUR,.43)
        return
    jewel(m,chest,v(waist+.056,.772),X,.025 if fey else .032,trim)
    if fey:
        for s in SIDES:
            hue = 'b7c4d2' if high else '657426'
            for i in range(4):
                q = v(.018,.845-.032*i,(.116-.006*i)*s)
                tip = v(.117-.008*i,.768-.038*i,.007*s)
                leaf_panel(m,chest,q,tip,unit(X+.64*s*Z),.031,hue,trim,
                           METAL if high else CLOTH,.042)
            for i in range(6):
                a = .159+i*.497
                d = v(cos(a),0,s*sin(a))
                q = v(.003,.627)+.092*d
                tip = v(-.008,.468+.022*cos(4*a))+.173*d
                leaf_panel(m,0,q,tip,d,.041,hue,trim,METAL if high else CLOTH,.013)
            path = [v(-.046,.85,.079*s),v(-.032,.887,.082*s),v(.004,.903,.086*s),
                    v(.047,.883,.079*s),v(.069,.857,.065*s),v(.092,.817,.032*s)]
            cord(m,chest,coat,path,[.008,.011,.011,.01,.009,.004],CLOTH,12,4)
            cord(m,chest,trim,[p+.009*s*Z for p in path],.003,METAL,8,4)
            for i in range(4):
                a = v(waist+.024,.688-.025*i,.053*s)
                m.tube(chest,trim,a,a+v(.011,-.049,-.09*s),.003,n=12,finish=METAL)
    if not druid:
        for s in SIDES:
            if not fey:
                # The harness follows the rib cage. Its flared lower edge
                # slides behind the belt when the spine twists.
                body = {'blade-dancer':'615849','war-dancer':'44523b',
                        'satyr-warrior':'72503a','hunter':'95694a',
                        'arcane-archer':'a4a594'}[m.name]
                for i in range(4):
                    a = v(.012,.865-.052*i,(breadth+.017-.012*i)*s)
                    tip = v(waist+.066-.013*i,.769-.049*i,.005*s)
                    n = unit(X+.64*s*Z)
                    leaf_panel(m,chest,a,tip,n,.049,body,trim,METAL if high else LEATHER,.046)
                    for j in (1,2):
                        t = .15*j
                        q = a+t*(tip-a)+n*(.046*sin(3.14*t)+.008)
                        lens(m,chest,trim,q,n,.0044,.0044,.003,METAL,sides=8)
                for i in range(4):
                    a = .19+i*.523
                    d = v(cos(a),0,s*sin(a))
                    root = v(0,.553)+.14*d
                    tip = v(-.031*s,.397+.041*sin(a*4))+.218*d-.038*s*Z
                    leaf_panel(m,0,root,tip,d,.068,body,trim,METAL if high else LEATHER,.027)
            for i in range(3):
                p = v(.022,.854-.049*i,breadth*.91*s)
                end = v(waist+.038-.007*i,.768-.039*i,.018*s)
                cord(m,chest,trim,[p,(p+end)*.5+v(.023,.007,.024*s),end],
                     [.002,.0036,.001],METAL,7,5)
        return
    for i in range(113):
        a = tau*i/112
        d = v(cos(a),0,sin(a))
        for j in range(23):
            t = j/22
            r = .127+.124*t+.014*sin(17*a+1.4*t)+.009*cos(29*a-2*t)
            q = v(-.029*t,.558-.498*t+.013*cos(a*7)*t)+r*d
            k = m.point(0,q,trim if j==21 else '746046' if high else '826647',CLOTH)
            if i and j:
                m.tris.extend([(k-24,k-23,k),(k-24,k,k-1)])
    for s in SIDES:
        path = [v(.113,.574,.039*s),v(.15,.417,.052*s),v(.183,.249,.086*s),v(.213,.087,.104*s)]
        for i in range(3):
            root = v(.144-.031*i,.571,(.044+.044*i)*s)
            q = v(.219-.036*i,.061+.01*i,(.096+.051*i)*s)
            leaf_panel(m,0,root,q,unit(X+.46*i*s*Z),.067,coat,trim,CLOTH,.028)
        cord(m,0,trim,path,.006,CLOTH,8,7)
        for i in range(11):
            p = sample(path,i/12)
            m.vane(0,p,p+v(.014,-.046,.029*s),.008,X,trim,LINEN,CLOTH,.63)
        jewel(m,chest,v(.146,.87,.09*s),X,.026,trim)
        if high:
            # The elder's bear pelt has a heavy pile which parts at each clasp.
            for i in range(38):
                a = .35+i*.073
                d = v(cos(a),0,s*sin(a))
                p = v(.115*cos(a),.948-.027*cos(a),.12*s*sin(a))
                q = v(.185*cos(a),.684+.117*cos(a)-.02*sin(i*7),.243*s*sin(a))
                cord(m,chest,'55392a',[p,.53*p+.47*q+.049*d+.043*Y,q+.017*d],
                     [.018,.03,.001],FUR,6,3,'956742' if i%3 else '38271c')
            # The muzzle and folded ears hang on the shoulder.
            c = v(.023,.889,.222*s)
            lens(m,chest,'6a4530',c,Z*s,.091,.077,.064,FUR)
            lens(m,chest,'957053',c+v(.051,-.041,.033*s),X,.039,.043,.071,FUR)
            lens(m,chest,'211b18',c+v(.114,-.049,.037*s),X,.026,.016,.013,FUR)
            lens(m,chest,'221919',c+v(.032,.013,.055*s),Z*s,.013,.01,.009,FUR)
            lens(m,chest,'4b3324',c+v(-.049,.043,.038*s),Z*s,.031,.033,.024,FUR)


def leg(m, thigh, shin, foot, hip, knee, ankle, s, goat, fey, druid):
    r = .092 if goat else .052 if fey else .067
    paint = '765742' if goat else 'ebb18a' if fey else '433a33'
    material = FUR if goat else SKIN if fey else LEATHER
    # Shape the kneecap, quadriceps, calf and the narrow Achilles tendon.
    stations = [(knee-.029*Y,.39,.45), (knee,.62,.65), (knee+.052*Y,.79,.78),
                (.48*knee+.52*hip+.009*X,.96,.93), (.77*hip+.23*knee,1.08,1.01),
                (hip+.011*Y,.98,.89), (hip+.05*Y,.7,.52)]
    m.loft(thigh,paint,[(p,r*a,r*b) for p,a,b in stations],22,material,hip-knee,Z,smooth=3)
    heel = .57*knee+.43*ankle-(.108 if goat else .018)*X
    w = .77 if fey else 1.24 if goat else 1
    leather = '40352a' if 'dancer' in m.name else '6b4c37'
    m.loft(shin,paint if fey or goat else leather,[
        (ankle-.017*Y,.027*w,.025*w),(ankle+.003*Y,.033*w,.028*w),
        (.72*ankle+.28*heel,.034*w,.029*w),(.34*ankle+.66*heel,.042*w,.033*w),
        (heel,.05*w,.044*w),(.45*knee+.55*heel,.051*w,.047*w),
        (.86*knee+.14*heel,.037*w,.039*w),(knee+.01*Y,.043*w,.041*w),
        (knee+.027*Y,.024*w,.025*w)],22,material,smooth=3)
    lens(m,shin,paint,knee+.027*w*X,X,.029*w,.034*w,.018*w,material)
    if fey:
        m.loft(foot,paint,[(ankle+v(.021,-.077),.009,.019),(ankle+v(.019,-.064),.015,.022),
                           (ankle+v(.006,-.039),.019,.02),(ankle-.015*Y,.025,.023),
                           (ankle+.009*Y,.022,.021)],18,SKIN,smooth=3)
        for i in range(5):
            p = ankle+v(.022,-.067,(i-2)*.008*s)
            cord(m,foot,paint,[p,p+v(.004,-.009),p+v(.008,-.02+.002*i)],
                 [.006,.0054,.003],SKIN,9)
        return
    if goat:
        if m.name=='satyr':
            # The unarmoured satyr has a heavy goat pelt following his
            # backwards knee and a shorter layer on the outside of the thigh.
            from .sylvan_relief import tracery
            for joint,levels,length in ((thigh,4,.095),(shin,3,.066)):
                paths = []
                for j in range(38*levels):
                    a = j*2.399
                    u = .09+.74*j/(38*levels)
                    line = []
                    for t in np.linspace(0,1,11):
                        d = v(cos(a+.09*sin(t*5+j)),0,sin(a+.09*sin(t*5+j)))
                        f = u+(.21+.08*sin(j*9))*t
                        if joint==thigh:
                            c = hip+(knee-hip)*f
                            w = .094-.034*f
                        else:
                            c = sample([knee,heel,ankle],f)
                            w = .046+.018*sin(f*3.14)
                        q = c+(.009*t+.006*sin(t*5+j)+w)*d
                        q -= length*t*.26*Y
                        line.append(q)
                    paths.append(line)
                tracery(m,joint,paths,.0005+.006*np.sin(np.linspace(.6,3.14,11)),
                        ('73523c','866755','523d30','9e815c','584334'),FUR)
        for i in SIDES:
            m.loft(foot,UMBER,[(ankle+v(.039,-.078,.027*i),.071,.024,SHADOW),
                               (ankle+v(.038,-.071,.027*i),.077,.026,'533e30'),
                               (ankle+v(.031,-.041,.026*i),.072,.026,'68523f'),
                               (ankle+v(.017,-.022,.022*i),.059,.024),
                               (ankle+.016*i*Z,.043,.022)],20,LEATHER,smooth=3)
        for j in range(27):
            a = tau*j/27
            d = v(cos(a),0,sin(a))
            p = ankle+.015*Y+.031*d
            cord(m,foot,'93734e',[p,p-.019*Y+.018*d,p+.033*d-(.047+.017*sin(j))*Y],
                 [.009,.014,.0008],FUR,6,3,'c4a47b')
            p = .58*hip+.42*knee+r*.84*d
            end = knee+r*.94*d-.044*Y
            cord(m,thigh,'73533c',[p,.59*p+.41*end+.008*d,end+.021*Y*cos(7*j)],
                 [.008,.019,.0006],FUR,6,3,'917253')
        return
    m.loft(foot,leather,[(ankle+v(.042,-.059),.096,.04,BOOT),
                          (ankle+v(.042,-.052),.099,.044,'211d18'),
                          (ankle+v(.042,-.044),.098,.043,UMBER),
                          (ankle+v(.041,-.028),.091,.042),
                          (ankle+v(.012,-.004),.055,.038),
                          (ankle+.018*Y,.038,.033)],24,LEATHER,smooth=3)
    if druid:
        return
    def calf(t):
        return ankle+t*(knee-ankle)-.018*sin(t*tau*.5)*X
    for t,r in ((.15,.036),(.44,.046),(.74,.047),(.85,.042)):
        p = calf(t)
        band(m,shin,leather,p,Y,r,.006,LEATHER)
        band(m,shin,MALT,p+.005*Y,Y,r+.001,.0026)
    for i in range(3):
        p = calf(1.02-.21*i)+.038*X
        q = calf(.54-.21*i)+.041*X
        leaf_panel(m,shin,p,q,X,.045-.004*i,UMBER,
                   GOLD if m.name == 'war-dancer' else MALT,METAL,.013)
    for i in range(5):
        p = calf(.23+.131*i)+s*.042*Z
        cord(m,shin,MALT,[p-.032*X,p+.017*Y,p+.025*X+.04*Y],.0034,LEATHER)
    if 'dancer' in m.name or m.name=='hunter':
        # Lacing passes under brass eyelets, crossing a dark leather tongue.
        for i in range(9):
            t = .103+.086*i
            p = calf(t)
            r = .036+.011*sin(3.14*t)
            for side in SIDES:
                d = unit(s*Z+side*.4*X)
                eyelet = p+r*d
                band(m,shin,MALT,eyelet,d,.004,.0012,count=12)
                path = [eyelet,calf(t+.037)+(r+.006)*s*Z,
                        calf(t+.086)+r*unit(s*Z-side*.4*X)]
                cord(m,shin,'aa8457',path,.0018,LEATHER,6,3)


def fingers(m, grip, hand, axis, outward, s, paint, size, radius, finish=SKIN):
    """Orient the dorsal arch and the five articulated digits around the haft."""
    from armoury import digit, scale_plate
    axis = unit(axis)
    out = unit(outward-axis*np.dot(outward,axis))
    front = s*np.cross(axis,out)
    pull = m.name in ('hunter','arcane-archer') and s == 1
    if pull:
        hand = hand-.028*Z  # The nock is inset from the existing wrist hinge.
        radius = .003
    dark, light = (('865135','f5bc95') if finish == SKIN else
                   ('626164','e3e3da') if finish == METAL else ('342219','865635'))
    palette = paint,dark,light
    k = size/.009
    first = len(m.xyz)
    m.loft(grip,paint,[(hand+x*k*front+(radius+y*k)*out,
                        w*k,h*k,tint) for x,y,w,h,tint in [
        (-.046,-.007,.019,.016,dark),(-.035,.001,.025,.018,paint),
        (-.019,.008,.032,.016,paint),(-.005,.011,.036,.014,light),
        (.007,.012,.035,.012,paint),(.014,.012,.03,.008,paint)]],
        24,finish,front,axis,smooth=3)
    for i, p in enumerate(m.xyz[first:]):
        across = np.dot(p-hand,axis)/(.036*k)
        p -= out*(.006*k*across**2)
        p += front*k*(.006*across-.002*across**2)
        m.colours[first+i] *= 1-.17*abs(across)
    for i, (h,w) in enumerate(((.025,.0092),(.008,.0091),(-.009,.0085),(-.024,.0075))):
        base = hand+h*k*axis
        root = base+(radius+k*(.013-.001*i))*out+k*(.013-.002*i*i)*front
        middle = base+(radius*.56+.009*k)*out+(radius+.008*k)*front
        last = base-.005*k*out+(radius+.009*k)*front
        end = base-(radius+.005*k)*out+(.009+.001*i)*k*front+.001*i*axis
        if pull:
            # Curl three fingers onto the string, pinkie folded below the nock.
            middle += .006*front
            end -= .014*front
            if i==3:
                end += .012*out
                last += .005*out
        digit(m,grip,(root,middle,last,end),w*k,axis,out+front,palette,finish,fine=True)
        if finish == METAL:
            scale_plate(m,grip,root,middle,axis,out+front,w*k,MALT)
            scale_plate(m,grip,middle,last,axis,front,w*k,MALT)
        tendon = hand+.7*h*k*axis+(radius+.015*k)*out-.027*k*front
        m.loft(grip,paint,[(tendon,.0018,.001),(.5*(tendon+root)+.007*k*out,.003,.002,light),
                           (root+.006*k*out,.004,.002,paint)],
               10,finish,front,axis,smooth=3)
    thumb = (hand+k*(.013*axis-.028*front)+(radius+.006*k)*out,
             hand+.029*k*axis-(radius+.009*k)*front,
             hand+k*(.036*axis-.009*front)-(radius+.008*k)*out,
             hand+k*(.022*axis+.016*front)-(radius+.012*k)*out)
    digit(m,grip,thumb,.0116*k,axis,-front-out,palette,finish,fine=True)


def spread_palm(m, grip, hand, f, s, paint, fey):
    """The sprites show their palms. The staff bearers' fingers curl under the cuff."""
    from armoury import digit
    d = unit(f+.23*X)
    up = unit(X-.76*s*Z-d*np.dot(d,X-.76*s*Z)) if fey else unit(s*np.cross(X,d))
    across = s*np.cross(d,up)
    scale = .87 if fey else 1.07
    def p(x,y,z):
        return hand+scale*.001*(x*d+y*up+z*across)
    palette = (paint,'a76a50','f7c8a9' if fey else 'e6ad7d')
    m.loft(grip,paint,[(p(x,y,0),scale*w,scale*h) for x,y,w,h in [
        (-32,0,.022,.018),(-17,0,.03,.017),(0,-1,.035,.015),
        (16,0,.036,.014),(24,1,.033,.011),(31,2,.028,.007)]],
        24,SKIN,d,across,smooth=3)
    lens(m,grip,paint,p(-5,8,18),up,.014*scale,.021*scale,.012*scale,SKIN,d)
    for i,length in enumerate((59,65,58,47)):
        t = 1.46-i
        root = p(24-i*i,1.9*t*t,15*t)
        ray = unit(d+(.144 if fey else .038)*t*across)
        bend = (.04 if fey else .43)+.089*i
        length *= scale*.001
        middle = root+.46*length*unit(ray+(.04+.35*bend)*up)
        last = middle+.30*length*unit(ray+(.18+1.6*bend)*up)
        end = last+.24*length*unit(ray+(.31+3*bend)*up)
        digit(m,grip,(root,middle,last,end),scale*(.0079,.0079,.0074,.0066)[i],
              across,-up,palette,SKIN,fine=True)
        cord(m,grip,paint,[p(-23,-14,8*t),p(-1,-14,13*t),root-.009*up],
             [.001,.0025,.003],SKIN,8,4,palette[2])
    digit(m,grip,(p(-19,3,17),p(2,13,39),p(19,22,51),p(39,34,52)),
          .011*scale,up,across,palette,SKIN,fine=True)


def arm_and_hand(m, arm, fore, grip, a, b, hand, cloth, trim, opened, dance, high, width):
    fey = m.name in ('pixie','sprite')
    goat = m.name.startswith('satyr')
    druid = m.name.startswith('druid')
    archer = m.name in ('hunter','arcane-archer')
    s = 1 if a[2] > 0 else -1
    d, f = unit(b-a), unit(hand-b)
    paint = 'ebb18a' if fey or archer else 'bb815e' if goat else 'cd9067'
    if dance or goat:
        lens(m,arm,paint,a,s*Z,.047,.061,width*1.03,SKIN)
        m.loft(arm,paint,[(a+.013*X,.029,.035),(.69*a+.31*b+.014*X,width*.87,width*.74),
                          (.41*a+.59*b+.013*X,width*.93,width*.8),
                          (b-.033*d,.039,.033),(b,.025,.027)],18,SKIN,d,Z,smooth=3)
        if dance:
            for i in range(4):
                p = a+.18*i*(b-a)+.056*s*Z
                cord(m,arm,'b7e67f' if high else PINE,[p-.024*X,p+.013*Y,p+.031*X-.007*Y],
                     [.001,.0035,.0006],LIGHT if high else CLOTH,6,4)
    if not (fey or druid or m.name == 'satyr'):
        # Two raised cuffs with rivets on the seam and a leaf-shaped vambrace.
        for t in (.23,.72):
            p = b+t*(hand-b)
            r = width*(.83 if t < .4 else .638)
            band(m,fore,trim,p,f,r,.0048)
            band(m,fore,UMBER,p+.008*f,f,r,.004,LEATHER)
        leaf_panel(m,fore,b+.047*s*Z,hand+.037*s*Z,Z*s,.042,STEEL if archer and high else UMBER,
                   trim,METAL,.014)
        for i in range(5):
            p = b+(.18+i*.105)*(hand-b)+v(.013,.014,.051*s)
            m.spike(fore,trim,p,p+.006*s*Z,.005,METAL,8)
    if druid:
        p = b+.8*(hand-b)-.09*Y
        for i in range(10):
            radial = unit(Z*cos(tau*i/10)+np.cross(f,Z)*sin(tau*i/10))
            m.vane(fore,p+.092*radial,p-.117*f+.087*radial,.017,radial,trim,
                   'd0a259' if high else '9e8159',CLOTH,.63)
    if opened:
        return spread_palm(m,grip,hand,f,s,paint,fey)
    if dance:
        axis = blade_axis(s, high)
    elif druid:
        axis = unit(v(.127,1))
    elif goat:
        axis = unit(X-.49*Y) if s == 1 else Y
    else:
        axis = v(sin(.48),cos(.48))
    fingers(m,grip,hand,axis,-f+.72*s*Z,s,paint,.009,
            .009 if archer and s == 1 else .027 if archer else .021)


def blade_axis(s, high):
    if high:
        return unit(v(1, -.114, -.34) if s > 0 else v(.85, -.68, .22))
    return unit(v(1, -.57, -.17*s))


def blade(m, grip, hand, axis, length, trim):
    up = unit(np.cross(Z, axis))
    side = unit(np.cross(axis,up))
    hilt = hand+.099*axis
    gold = m.name == 'war-dancer'
    m.tube(grip,UMBER,hand-.106*axis,hilt,.019,.018,16,LEATHER)
    wind(m,grip,hand-.092*axis,axis,.168,.02,11,MALT)
    for s in SIDES:
        p = hilt+.088*up*s
        cord(m,grip,trim,[hilt,hilt+.046*s*up-.007*axis,p,p+.025*axis],
             [.022,.012,.009,.002],METAL,12,4,IVORY)
        jewel(m,grip,hilt+.017*side*s,side*s,.018,trim)
    m.loft(grip,trim,[(hand+t*axis,r,r) for t,r in
           ((-.133,.009),(-.121,.029),(-.106,.031),(-.091,.02),(-.082,.021))],
           18,METAL,axis,up,smooth=3)
    # A fullered blade. Follow both steel bevels through the rising tip.
    profile = [v(0,0,.024),v(.33,-.01,.022),v(.64,-.006,.023),v(.79,.002,.021),
               v(.935,.027,.013),v(1,.058,.0008)]
    for i in range(64):
        x,y,w = sample(profile,i/63)
        p = hilt+axis*x*length+up*y
        k = len(m.xyz)
        for s in SIDES:
            for u,thick,paint in ((-1,0,IVORY),(-.68,.005,PALE),(-.25,.008,SILVER),
                                  (.26,.008,trim if gold else STEEL),(.38,.006,BRONZE if gold else STEEL),
                                  (.68,.009,trim),(.93,.004,PALE)):
                m.point(grip,p+s*(w*u*up+thick*side*min(1,w/.019)),paint,METAL)
        if i:
            m.join(k-14,14)
    for s in SIDES:
        edge = []
        for j in range(46):
            x,y,w = sample(profile,j/46)
            edge.append(hilt+x*axis*length+up*(y+.43*w)+s*.0085*side*min(1,w/.019))
        cord(m,grip,GOLD if gold else PALE,edge,.0017,METAL,6,1)
        leaf_panel(m,grip,hilt+.017*side*s,hilt+.111*axis+.011*s*side,
                   s*side,.019,BRONZE if gold else STEEL,trim,METAL,.004)
        leaf_panel(m,grip,hilt-.019*axis,hilt+.035*axis+.081*s*up,side,
                   .017,trim,IVORY,METAL,.009)
    if gold:
        for s in SIDES:
            for i in range(8):
                p = hilt+axis*(.029+i*.032)-.011*up+.008*s*side
                m.vane(grip,p,p+.031*axis+.011*up,.003,side*s,GOLD,IVORY,METAL)
    # Inlaid scrolls along the fuller, tapering away from the cutting edge.
    from .sylvan_relief import tracery
    for s in SIDES:
        scrolls = []
        for i in range(18):
            for sign in SIDES:
                line = []
                for u in np.linspace(0,1,12):
                    x,y,w = sample(profile,.043+.041*(i+u))
                    a = .05+.28*sign*sin(3.14*u)
                    line.append(hilt+x*axis*length+up*(y+a*w)+s*.0088*side)
                scrolls.append(line)
        tracery(m,grip,scrolls,.00041+.00068*np.sin(np.linspace(.02,3.14,12)),
                (GOLD,EDGE) if gold else (PALE,SILVER),METAL)


def wind(m,bone,p,axis,length,r,turns,paint):
    a = unit(np.cross(axis,X if abs(axis[0]) < .9 else Y))
    b = np.cross(axis,a)
    path = [p+axis*length*(i/(turns*12))+r*(a*cos(i*tau/12)+b*sin(i*tau/12))
            for i in range(turns*12+1)]
    cord(m,bone,paint,path,.0023,LEATHER,5,1)


def satyr_weapon(m,chest,grip,h,s,high):
    if s == -1:
        if not high:
            return
        normal = unit(X-.14*Z)
        mid = h+.088*normal
        side = np.cross(normal,Y)
        m.tube(grip,UMBER,h+.042*normal,mid,.193,.196,48,TIMBER)
        for i in range(9):
            z = (i-4)*.04
            span = (.19**2-z*z)**.5
            p = mid+z*side+.014*normal
            m.loft(grip,'705035' if i%2 else '64472c',[(p+t*span*Y,.0195,.022) for t in SIDES],
                   4,TIMBER,Y,side+normal)
        for r in (.19,.176,.082):
            band(m,grip,BRONZE,mid+.019*normal,normal,r,.012 if r>.18 else .004,count=48)
        for i in range(16):
            d = Y*cos(tau*i/16)+side*sin(tau*i/16)
            lens(m,grip,GOLD,mid+.029*normal+.18*d,normal,.007,.007,.008,METAL)
            if not i%2:
                m.vane(grip,mid+.029*normal+.068*d,mid+.027*normal+.15*d,
                       .015,normal,BRONZE,MALT,METAL,.33)
        lens(m,grip,BRONZE,mid+.024*normal,normal,.079,.079,.051,METAL,sides=32)
        for i in range(8):
            a = i*tau/8
            d = Y*cos(a)+side*sin(a)
            leaf_panel(m,grip,mid+.039*normal+.056*d,mid+.038*normal+.169*d,
                       normal,.021,'87643b',GOLD,METAL,.008)
        jewel(m,grip,mid+.073*normal,normal,.024,GOLD,MALT)
        return
    axis = unit(X-.49*Y)
    end = h+axis*(.32 if high else .233)
    m.tube(grip,UMBER,h-.107*axis,end,.021,.03,18,TIMBER)
    wind(m,grip,h-.094*axis,axis,.201,.023,12,MALT)
    if high:
        for t in (-.105,.092,.259,.289):
            band(m,grip,GOLD,h+t*axis,axis,.027,.006)
        jewel(m,grip,end+.024*Z,Z,.025,GOLD)
        for i in range(47):
            a = i*.0616
            radial = v(sin(a),cos(a))
            p = end-.132*Y+.132*radial
            w = .032*sin(1.48+a*.52)+.004
            k = len(m.xyz)
            for sign in SIDES:
                for u,d,col in ((1,0,EDGE),(.79,.73,GOLD),(.64,.99,BRONZE),(.1,1,GOLD),(-.62,.75,BRONZE)):
                    m.point(grip,p+w*sign*(radial*u+.414*Z*d),col,METAL)
            if i:
                m.join(k-10,10)
    else:
        m.loft(grip,'63432c',[(end-.109*axis,.024,.023),(end,.044,.041),
                              (end+.125*axis,.058,.053),(end+.169*axis,.044,.043,'95754e')],
               26,TIMBER,axis,Z,.095,smooth=4)
        for i in range(13):
            d = Z*cos(i*tau/13)+np.cross(axis,Z)*sin(i*tau/13)
            p = end+axis*(.031+.087*(i%2))
            cord(m,grip,UMBER,[end-.106*axis+.022*d,p+.044*d,p+.065*d+.017*axis],
                 [.006,.02,.011],TIMBER,9,4,MALT)
            band(m,grip,'9f7652',p+.066*d+.017*axis,d,.008,.0018,count=10)
            cord(m,grip,'50311d',[end-.064*axis+.035*d,p+.057*d,end+.151*axis+.047*d],
                 [.003,.005,.002],TIMBER,7,5,'855834')


def bow_limb(m,bow,nock,string,centre,curve,bend,tip,axis,up,high):
    trim = SILVER if high else IVORY
    profile = [(centre,.015,.014),(centre+.083*up,.013,.014),
               (curve-.099*up+.026*axis,.024,.016),(curve+.021*axis,.022,.016),
               (.5*(curve+bend)+.031*axis,.015,.011),
               (bend-.044*up,.013,.009),(bend-.018*axis,.012,.009),(tip,.007,.005)]
    m.loft(bow,'835333',profile,16,TIMBER,up,axis,smooth=5)
    for s in SIDES:
        line = [p+.96*s*depth*axis for p,depth,w in profile]
        cord(m,bow,trim if s == 1 else UMBER,line,[.006,.005,.009,.009,.007,.004,.004,.003],
             METAL if high else TIMBER,8,6)
        line = [p+.98*s*w*Z for p,depth,w in profile]
        cord(m,bow,GOLD,line,.0025,METAL,7,5)
        jewel(m,bow,line[3],s*Z,.009,trim)
        for i in (2,3,4):
            q = line[i]
            finish = SILVER if high else MALT
            leaf_panel(m,bow,q,line[i+1],s*Z,.014,finish,GOLD,METAL,.004)
            cord(m,bow,trim,[q,q+.031*axis+.029*up,q+.057*up],
                 [.004,.003,.001],METAL,7,4)
    for p,r in ((curve+.021*axis,.024),(tip,.008),(centre+.077*up,.016)):
        band(m,bow,trim,p,up,r,.0035)
    m.tube(bow,LINEN,tip,string,.0018,n=12,tip=nock)


def quiver(m,bow,centre,up,base,lip,trim,high):
    wind(m,bow,centre-.094*up,up,.133,.028,8,MALT)
    axis = unit(lip-base)
    m.loft(0,UMBER,[(base,.047,.046),(base+.023*axis,.052,.054),
                    (lip-.042*axis,.062,.062),(lip,.063,.065),(lip-.006*axis,.056,.055,SHADOW)],
           22,LEATHER,axis,Z)
    for p,r in ((base+.026*axis,.054),(lip-.052*axis,.063),(lip,.067)):
        band(m,0,trim,p,axis,r,.005)
    for i in range(-2,3):
        d = unit(v(-.66+i*.172,1,(i%2)*.24))
        p = lip+v(i*.019,-.027,.023*(-1)**i)
        tail = p+d*(.203-.012*i)
        m.tube(0,WOOD,p,tail,.006,n=12,finish=TIMBER)
        for s in SIDES:
            edge = s*unit(np.cross(d,Z))
            for j in range(7):
                a = tail-(.107-j*.012)*d
                m.vane(0,a,a+.02*d+(.023-.003*abs(j-4))*edge,.008,Z,MALT,PALE if high else LINEN,FUR)


def totem(m,grip,hand,axis,crown,tip,high):
    # Braided fibres orbit the staff. The elder's narrow silver strands
    # twist into the crystal socket, while the novice's roots remain exposed.
    from .sylvan_relief import tracery
    lines = []
    for i in range(17):
        line = []
        for t in np.linspace(0,1,75):
            angle = i*tau/17+t*14+.061*sin(t*74+5*i)
            p = hand+axis*(t*(np.linalg.norm(crown-hand)+.778)-.778)
            radial = Z*cos(angle)+np.cross(axis,Z)*sin(angle)
            line.append(p+(.017+.015*t+.002*sin(i*3+t*24))*radial+.013*X*sin(7*t))
        lines.append(line)
    tracery(m,grip,lines,np.linspace(.0013,.0033,75),
            (IVORY,PALE,GOLD) if high else (UMBER,MALT,WOOD),TIMBER)
    for j in range(5):
        line = []
        for i in range(38):
            a = tau*j/5+i*.38
            t = i/37
            p = hand+axis*(t*(np.linalg.norm(crown-hand)+.778)-.778)
            r = .013+.015*t
            line.append(p+r*(Z*cos(a)+np.cross(axis,Z)*sin(a))+.013*X*sin(7*t))
        cord(m,grip,IVORY if high else WOOD,line,.006,TIMBER,7,2,GOLD if high else MALT)
        if high:
            d = v(cos(j*tau/5),0,sin(j*tau/5))
            cord(m,grip,PALE,[crown-.133*Y,crown+.069*d,tip+.116*d,tip+.157*Y+.073*d],
                 [.014,.023,.013,.001],TIMBER,12,5,IVORY)
    for i in range(3):
        band(m,grip,GOLD if high else BRONZE,crown-i*.029*Y,axis,.054-.005*i,.005)
    for i in range(7):
        a = i*tau/7
        d = v(cos(a),0,sin(a))
        root = crown-.131*Y+.026*d
        q = crown+.017*Y+.064*d
        leaf_panel(m,grip,root,q,d,.032,IVORY if high else WOOD,GOLD if high else MALT,TIMBER,.024)
        cord(m,grip,PALE if high else WOOD,[root,q,q+.041*Y-.005*d,q+.078*Y+.019*d],
             [.005,.015,.008,.001],TIMBER,12,4,EDGE if high else LINEN)
