"""Silhouettes and bind-space portrait sculpts for the Woodland courts."""
from math import cos, sin, tau

import numpy as np

from skin import CLOTH, FUR, GOLD, IVORY, LIGHT, METAL, SIDES, X, Y, Z, colour, unit, v


FLESH = 10
SHADE = '231711'


def visage(m, head, c, mid, half, highline, feminine, goat, bearded):
    """Continuous orbital rim, malar, philtrum, lip and jaw contours in millimetres."""
    from wings import sample
    # Height, breadth, nape and forward ordinates from the midline to the ear.
    planes = [
        (-67,15,-14, 38,38,38,37,36,35,31,24),
        (-66,22,-17, 47,47,46,46,44,41,36,24),
        (-64,27,-20, 54,54,53,52,49,44,38,22),
        (-60,34,-26, 58,58,57,56,52,46,38,19),
        (-55,39,-30, 59,59,58,57,53,45,33,13),
        (-51,41,-33, 59,59,58,57,54,44,32,12),
        (-47,42,-36, 64,64,63,61,55,45,34,11),
        (-44,43,-39, 63,63,62,60,55,46,36,10),
        (-43,43,-40, 62,62,61,60,56,46,36,10),
        (-41,44,-41, 65,65,64,61,56,47,37,10),
        (-38,44,-43, 62,63,61,59,55,47,38,10),
        (-34,45,-46, 60,61,59,57,55,47,39,10),
        (-29,46,-50, 62,61,61,58,54,49,41,9),
        (-26,47,-53, 70,68,65,59,55,51,43,9),
        (-22,48,-56, 76,74,66,60,56,53,45,9),
        (-18,50,-59, 75,72,63,59,57,55,47,8),
        (-12,52,-62, 70,67,61,58,57,56,49,8),
        ( -6,52,-64, 66,64,58,55,54,53,47,8),
        (  0,51,-65, 64,62,57,53,51,49,44,7),
        (  6,51,-66, 64,63,60,57,55,53,47,6),
        ( 11,52,-66, 64,63,62,61,59,58,51,5),
        ( 19,52,-65, 61,61,60,59,58,56,48,4),
        ( 33,51,-63, 58,58,57,55,54,51,43,2),
        ( 47,45,-57, 49,49,48,47,46,43,35,0),
        ( 60,34,-44, 37,37,36,35,34,30,22,-3)]
    lip = 'b76b60' if feminine else '9e614e'
    sections = []
    for h, width, nape, *xs in planes:
        if feminine:
            width *= 1-.2*max(0,(-h-16)/56)
        if goat:
            width *= 1+.08*max(0,-h/72)
        ring = []
        for i in range(-10,10):
            j = abs(i)
            t = (0,.085,.185,.29,.45,.61,.8,.98,1,.75,0)[j]
            x = (*xs,-7,nape*.77,nape)[j]
            y = h+max(0,-h-28)*.22*t*t*t
            tint = mid if j < 7 else half
            if -47 <= h <= -41 and j < 5:
                tint = '452a24' if bearded else '68382c' if h == -43 else lip
                y += .8*(j==1)-1.4*(j==4)
            if bearded and -55 <= h <= -34 and j < 6:
                tint = '553829' if h != -43 else '291d17'
            if -26 <= h <= -12 and j < 3:
                x += (-3 if feminine else 2 if bearded else 0)*(1-j*.5)
                tint = highline if j == 0 else mid
            if (j in (3,4,5) and h == 0) or (h == -29 and j < 3):
                tint = half
            if h == -12 and j == 5:
                tint = highline
            ring.append([x,y,width*t*(1 if i < 0 else -1),*colour(tint)])
        sections.append(np.array(ring))
    start = len(m.xyz)
    count = 80
    for k in range(3*(len(planes)-1)+1):
        rim = sample(sections,k/(3*(len(planes)-1)))
        loop = np.vstack([rim[-1:],rim,rim[:2]])
        for j in range(count):
            p = sample(loop,(1+j/4)/(len(loop)-1))
            m.point(head,c+.001*p[:3],np.clip(p[3:],0,1),FLESH)
        if k:
            m.join(start+(k-1)*count,count)
    last = len(m.xyz)-count
    chin = m.point(head,c+v(.014,-.062),mid,FLESH)
    for i in range(count):
        m.tris.append((chin,start+(i+1)%count,start+i))
    for i in range(1,count-1):
        m.tris.append((last,last+i,last+i+1))


def faceplate(m, head, c, rows, mid, half, paint):
    from wings import sample
    sections = []
    for h, xs, radius, rear, centre in rows:
        if h == -70:
            xs, radius = (52,49,41,20),26
        if h == -21:
            xs = (71,60,48,9)
        across = [(xs[0],0),(.62*xs[1]+.38*xs[0], .16), (xs[1], .33),
                  (xs[2],.74),(xs[3],1), (.73*rear,.82), (rear,0)]
        ring = []
        for i in range(-6,6):
            x, z = across[abs(i)]
            y = h+max(0,-h-26)*.46*z*z
            tone = centre if i == 0 else mid if abs(i) <= 3 else half
            ring.append([x,y,z*radius*(1 if i < 0 else -1), *colour(tone)])
        sections.append(np.asarray(ring))
    count = 48
    base = len(m.xyz)
    for i in range((len(rows)-1)*3+1):
        rim = sample(sections,i/((len(rows)-1)*3))
        loop = np.vstack([rim[-1:],rim,rim[:2]])
        for j in range(count):
            p = sample(loop, (1+j/4)/(len(loop)-1))
            m.point(head,c+.001*p[:3],np.clip(p[3:],0,1),paint)
        if i:
            m.join(base+(i-1)*count,count)
    last = len(m.xyz)-count
    for i in range(1,count-1):
        m.tris.extend([(base,base+i+1,base+i),(last,last+i,last+i+1)])


def portrait(m, head, c, rows, mid, half, highline, feminine, goat, mask, high, bearded):
    from .sylvan_detail import band, cord, lens
    from wings import sample
    paint = METAL if mask else FLESH
    skin = 'c79774' if mask else mid
    if mask:
        faceplate(m, head, c, rows, mid, half, paint)
    else:
        visage(m, head, c, mid, half, highline, feminine, goat, bearded)
    for s in SIDES:
        # Set the eye behind the brow ridge. A dark liner keeps the gaze visible from afar.
        n = unit(X+.25*s*Z)
        eye = c+v(.056 if mask else .053,.0002,.024*s)
        eye_axis = unit(v(-.25,.16 if mask else .092,s))
        upper = unit(np.cross(eye_axis,n))*s
        lens(m,head,'18110d' if mask else half,eye,n,.019 if mask else .013,.0054,.0046,paint,upper)
        if not mask:
            lens(m,head,'cebdab',eye+.002*n,n,.011,.0038,.0031,FLESH,upper)
            lens(m,head,'385948' if not goat else '805031',eye+.0046*n,n,.0045,.0039,.0014,CLOTH)
            lens(m,head,'160f0c',eye+.0059*n,n,.0023,.0029,.0006,CLOTH)
            lens(m,head,IVORY,eye+.0065*n+.0015*upper,n,.00077,.00077,.0004,LIGHT,sides=8)
            nose = c+v(.061 if feminine else .063,-.024,.008*s)
            lens(m,head,mid,nose,X,.005,.0046,.0039,FLESH)
            lens(m,head,'67392b',nose+v(.0036,-.002),unit(X-Y),.0025,.0013,.0009,FLESH)
        for side in SIDES:
            lid = [eye+n*(.0049-.002*(i/4)**2)+eye_axis*(.018 if mask else .012)*i/4+
                   upper*side*(.0048 if mask else .0036)*(1-.91*(i/4)**2) for i in range(-4,5)]
            cord(m,head,('b68b49' if high else '464a3a') if mask else SHADE if side > 0 else mid,
                 lid, .0011 if side > 0 else .0015,paint,8)
            if not mask:
                cord(m,head,mid,[p-.0035*n+.002*side*upper for p in lid],
                     [.0005,.0015,.0018,.0022,.0025,.0025,.0022,.0016,.0004],FLESH,9)
        rise = .002 if feminine else -.001 if bearded else 0
        brow = [c+v(x,y+rise,s*z) for x,y,z in ((.062,.009,.01),(.060,.011,.021),
                (.056,.013,.033),(.049,.011,.042),(.042,.008,.046))]
        brown = '826345' if feminine else '9f937e' if bearded and high and not goat else '513326'
        cord(m,head,(GOLD if high else '564739') if mask else brown,brow,
             [.001,.0019 if feminine else .0031,.0019,.0012,.0004],paint,8,4,highline if mask else half)
        if mask:
            rim = GOLD if high else '8d805e'
            for path in (((.061,-.012,.013),(.055,-.008,.031),(.043,.002,.048),(.033,.035,.048)),
                         ((.059,-.058,.01),(.058,-.031,.021),(.055,-.022,.032),(.043,-.004,.045)),
                         ((.065,.017,.002),(.062,.025,.013),(.054,.031,.023),(.048,.041,.027))):
                cord(m,head,rim,[c+v(x,y,z*s) for x,y,z in path],[.0006,.002,.0016,.0005],METAL,7,3)
            if high:
                for i in range(3):
                    a = c+v(.062-.001*i,-.034+.009*i,(.019+.004*i)*s)
                    m.vane(head,a,a+v(-.009,.013,.012*s),.003,n,rim,IVORY,METAL)
        elif bearded and high:
            for i in range(3):
                a = c+v(.051,.001-.004*i,.036*s)
                cord(m,head,half,[a,a+v(-.004,-.001,.005*s),a+v(-.011,-.003,.009*s)],
                     [.0005,.001,.0004],FLESH,5)
        # Fold the outer rim of the ear around a warm concha.
        tip = .118 if goat else .076 if m.name in ('hunter','arcane-archer','druid') else .091
        shape = [(.012,.008,.046),(-.009,.014,.062),(-.055,.036,tip),(-.038,.012,.86*tip),
                 (-.021,-.013,.069),(-.003,-.031,.056),(.011,-.024,.049),(.012,.008,.046)]
        path = [c+v(x,y,z*s) for x,y,z in shape]
        cord(m,head,skin,path,[.004,.003,.0007,.003,.004,.005,.004,.004],FLESH,8,4,highline)
        hub = c+v(-.009,-.005,.061*s)
        first = m.point(head,hub,'834937',FLESH)
        for i in range(29):
            m.point(head,sample(path,i/28),skin,FLESH)
            if i:
                a = first+i
                m.tris.append((first,a,a+1) if s < 0 else (first,a+1,a))
        if high or feminine:
            band(m,head,GOLD,c+v(.002,-.033,.057*s),X,.007,.0012,count=12)


def tresses(m, head, lock, c, hair, glint, fey, goat, druid, dance, high, hooded):
    """Part the hair at the crown. Individual curls gather in the moving ponytail."""
    from .sylvan_detail import band, cord
    for s in SIDES:
        for i in range(9):
            a = c+v(.041-.008*i,.046+.016*sin(i*.37),-.002*s)
            rise = c+v(.044-.008*i,.058+.015*sin(i*.39),.015*s)
            b = c+v(.032-.009*i,.046,.048*s)
            end = c+v(-.091+.007*i,-.049-.053*abs(sin(i)),(.051+.008*sin(i*3))*s)
            cord(m,head,hair,[a,rise,b,b+v(-.043,-.034,.017*s),end],
                 [.001,.006,.009,.008,.00045],FUR,10,5,glint)
            if fey:
                end = c+v(-.146+.006*i,-.136+.033*cos(i),(.048+.011*sin(i))*s)
                cord(m,head,hair,[a,rise+.005*Y,b+.004*s*Z,b+v(-.042,-.031,.02*s),end],
                     [.0005,.002,.003,.003,.0004],FUR,6,6,glint)
    if goat or druid:
        length = .104 if goat else .19 if high else .035
        for i in range(-13,14):
            u = i/13
            p = c+v(.052-.041*u*u,-.042+.025*u*u,u*.046)
            q = c+v(.092 if high else .078,-.063-length+.047*u*u,.033*u)
            q += v(.009*sin(i),.012*cos(i*4),.011*sin(2*i))
            line = [p,p+v(.026,-.019,.008*u),.6*p+.4*q+v(.024,-.006,.012*u),
                    .28*p+.72*q+v(.017,.007,.006*u),q]
            cord(m,head,hair,line,[.009,.014,.012,.008,.00064],FUR,7,4,glint)
        for s in SIDES:
            for k in range(6):
                cord(m,head,hair,[c+v(.064,-.037+.001*k,.001*s),c+v(.067,-.043+.0017*k,.013*s),
                     c+v(.061,-.05+.001*k,.025*s),c+v(.061+.002*k,-.079+.003*k,.034*s)],
                     [.003,.004,.004,.0003],FUR,8,4,glint if k%3==0 else hair)
            if high and goat:
                for i in range(2):
                    band(m,head,GOLD,c+v(.098,-.113-.017*i,.026*s),Y,.018,.0041)
        return
    if m.name == 'hunter':
        for i in range(3):
            line = []
            for j in range(39):
                a = i*tau/3 + .47*j
                line.append(c+v(.036+.013*cos(a)-.024*cos(.114*j),-.007-j*.0074,
                                .075+.013*sin(2*a)+.0015*j))
            cord(m,lock,hair,line,.0105,FUR,8,1,glint)
        band(m,lock,GOLD,c+v(.045,-.265,.128),Y,.021,.005)
        return
    if dance:
        band(m,head,GOLD,c+v(-.079,.066),X,.034,.006)
    for i in range(-17,18):
        u = i/17
        p = c+v(-.073,.051+.012*cos(i),u*.037)
        if hooded:
            p = c+v(.012,.011,(.062+.009*u)*(-1 if i%2 else 1))
            q = p+v(.043+.016*cos(i),-.191+.044*sin(i),.055*(-1 if i%2 else 1))
        else:
            q = c+v(-.267 if dance else -.214,-.237+.051*cos(i*4),.102*u)
        line = []
        for j in range(13):
            t = j/12
            curl = .007 if dance else .014
            line.append(p+t*(q-p)+v((-.018 if hooded else -.057)*sin(t*3.14)+curl*sin(14*t+i),
                        (.111 if dance else .051)*sin(t*3.14),curl*cos(14*t+i*.55)))
        cord(m,lock,hair,line,[.014*(1-(j/12)**1.85)+.0006 for j in range(13)],
             FUR,6,1,glint)


def features(m, head, c, feminine, goat, dance, high, bearded):
    # Rows follow jaw, mouth, nose, socket, brow and temples. The side profile
    # follows the planes of the cheekbones rather than a round ball.
    if dance:
        mid, half, highline = (('e6cd98', '967442', 'fff3c9') if high else
                               ('45493d', '222925', '696754'))
        jaw = mid
    else:
        mid, half, highline = (('c68860', '573326', 'eab17f') if goat else
                               ('ebb495', '915638', 'f9d1a6') if feminine else
                               ('d49a73', '724732', 'f3bd90'))
        jaw = '68503d' if bearded else mid
    # Height, forward profile, half breadth, rearward extent, centreline paint.
    rows = [(-70, (56, 49, 35, 18), 21, -21, jaw),
            (-59, (64, 54, 41, 12), 36, -26, jaw)]
    if not dance:
        rows.extend([(-47, (62, 57, 43, 9), 41, -33, 'cb7764' if feminine else mid),
                     (-43, (64, 57, 43, 9), 42, -39, '823b31'),
                     (-37, (64, 57, 44, 9), 43, -46, mid),
                     (-28, (60, 58, 46, 8), 47, -53, half)])
    rows.extend([(-21, (77, 60, 48, 9), 50, -59, highline),
                 (-11, (70, 59, 49, 8), 52, -64, mid),
                 (-1, (66, 54, 46, 8), 52, -65, mid),
                 (8, (64, 62, 53, 6), 52, -66, highline),
                 (22, (61, 58, 47, 3), 52, -64, mid),
                 (47, (49, 46, 35, -1), 44, -58, half)])
    if m.detail:
        return portrait(m, head, c, rows, mid, half, highline, feminine, goat, dance, high, bearded)
    start = len(m.xyz)
    for k, (h, xs, radius, rear, centre) in enumerate(rows):
        if feminine and h < -10:
            radius *= 1+.003*(h+10)
        rising = max(0, -h-26)*.46
        # The mouth stops at the inner column. Carry the cheek over the
        # lip and nose rows without extending their shadows to the ears.
        cheek = highline if h == -11 else jaw if h <= -59 else mid
        inner = half if h == -1 else cheek
        if h == -43:
            inner = 'b57659' if feminine else '9b6045'
        sides = [(xs[0], 0, centre), (xs[1], .33, inner),
                 (xs[2], .74, cheek), (xs[3], 1, half),
                 (.73*rear, .82, half), (rear, 0, half)]
        for i in range(-5, 5):
            x, side, paint = sides[abs(i)]
            z = radius*side*(1 if i < 0 else -1)
            p = c+.001*v(x, h+rising*side*side, z)
            m.point(head, p, paint, METAL if dance else FLESH)
        if k:
            m.join(start+10*(k-1), 10)
    for i in range(1, 9):
        end = len(m.xyz)-10
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])
    for s in SIDES:
        eye = c+v(.059, 0, .024*s)
        # Thin almond-shaped opening. Emphasise the outer corner on masks.
        edge = v(-.005, .002 if not dance else .005, s*(.015 if not dance else .019))
        i = len(m.xyz)
        for t in (-1, 0, 1):
            p = eye+t*edge
            m.point(head, p+v(.001, -.003), SHADE, CLOTH)
            m.point(head, p+v(.003, .001), '121714' if not t or dance else 'cfa878', CLOTH)
            m.point(head, p+v(.001, .004 if not t else .002), SHADE, CLOTH)
        for j in (0, 1, 3, 4):
            k = i+j
            m.tris.extend([(k, k+1, k+3), (k+1, k+4, k+3)] if s > 0 else
                          [(k, k+3, k+1), (k+3, k+4, k+1)])
        m.vane(head, c+v(.067, .006, .006*s), c+v(.049, .016, .043*s),
               .0025 if feminine else .0045, X, 'b18c48' if dance else SHADE,
               highline if dance else half, METAL if dance else CLOTH)
        if dance and high:
            m.vane(head, c+v(.062, -.014, .02*s), c+v(.045, .031, .044*s),
                   .006, X, GOLD, 'ad803d', METAL)
        # A long swept helix and recessed concha.
        span = .154 if goat else .081 if m.name in ('hunter','arcane-archer','druid') else .115
        tip = c+v(-.056, .038 if goat else .049, span*s)
        m.vane(head, c+v(.01, -.037, .042*s), tip, .023, X, 'af7353', 'edb689', FLESH, .27)
        m.vane(head, c+v(.018, -.025, .049*s), tip+.009*X, .011, X, '682f20', 'cd8052', FLESH)


def sweep(m, bone, path, count, finish, ref=Z):
    """Continuous tapered tubes along a bent centreline."""
    start = len(m.xyz)
    for k, (centre, radius, paint) in enumerate(path):
        axis = unit(path[min(k+1, len(path)-1)][0]-path[max(k-1, 0)][0])
        u = unit(np.cross(ref, axis))
        w = np.cross(axis, u)
        for i in range(count):
            angle = tau*i/count
            m.point(bone, centre+radius*(u*cos(angle)+w*sin(angle)), paint, finish)
        if k:
            m.join(start+(k-1)*count, count)
    end = len(m.xyz)-count
    for i in range(1, count-1):
        m.tris.extend([(start, start+i+1, start+i), (end, end+i, end+i+1)])


def horns(m, head, c, high):
    for s in SIDES:
        # The warrior has a broad curling ram horn, the piper a short sweep.
        curl = [(.034, .056, .037, .038), (.012, .102, .066, .035),
                (-.032, .122, .089, .032), (-.089, .096, .112, .029),
                (-.11, .047, .128, .023), (-.10, .003, .147, .018),
                (-.062, -.002, .167, .014), (-.044, .017, .174, .012),
                (-.044, .045, .17, .003)]
        if not high:
            curl = curl[:3]+[(-.075,.103,.101,.022),(-.116,.065,.114,.015),(-.164,.051,.115,.002)]
        path = [(c+v(x*1.14, y*.91, z*s), r*.89, GOLD if high and i >= 6 else '50392b'
                 if i % 2 else '855f43') for i, (x, y, z, r) in enumerate(curl)]
        if m.detail:
            from .sylvan_detail import band, cord
            from wings import sample
            points, radii, _ = zip(*path)
            intervals = 15 if high else 9
            cord(m, head, '583d2b', points, radii, FUR, 18, 5, '8e6849')
            for i in range(1, intervals+1):
                t = i/(intervals+.93)
                tangent = unit(sample(points,t+.015)-sample(points,t-.015))
                band(m, head, GOLD if high and i >= intervals-3 else '875c38',
                     sample(points, t), tangent, sample(radii,t), .0031, count=14)
            if high:
                cord(m, head, GOLD, points[-3:], [r+.0017 for r in radii[-3:]], METAL, 12, 4, IVORY)
            continue
        sweep(m, head, path, 5 if high else 7, METAL if high else FUR)


def hood(m, head, c, high, druid):
    # Open faced hood with the edges pulled back near the jaw.
    coat = '324328' if druid else '344825' if high else '4c5c2a'
    braid = '766744' if druid else 'dbcdb1' if high else 'daa959'
    count = 48 if m.detail else 10 if high else 12
    start = len(m.xyz)
    for k, (dx, dy, r, paint) in enumerate([(-.189, -.086, .022, coat), (-.117, -.018, .101, coat),
                                           (-.021, -.009, .131, coat), (.064, 0, .126, coat),
                                           (.076, 0, .122, braid), (.075, 0, .112, coat),
                                           (.019, -.004, .108, '181d11')]):
        for i in range(count):
            a = tau*i/count
            top = cos(a)
            p = c+v(dx + (.069*top-.023 if k >= 3 else 0),
                    dy+r*top-.042*max(0,-top), r*sin(a))
            m.point(head, p, paint, CLOTH)
        if k:
            m.join(start+(k-1)*count, count)
    for i in range(1, count-1):
        m.tris.append((start, start+i+1, start+i))
    if m.detail:
        from .sylvan_detail import cord
        line = m.xyz[start+4*count:start+5*count]
        cord(m,head,braid,line+[line[0]],.0033,CLOTH,6,1)
        for i in range(-16,17):
            p = line[i]
            q = p-.027*X+.56*(line[i+1]-p)
            n = unit(v(0,p[1]-c[1],p[2]))
            m.vane(head,p,q+.008*n,.006,n,braid,'ffdc99',METAL if high else CLOTH,.76)
    if high:
        for i in range(-3, 4):
            a = tau*i/count
            normal = v(0, cos(a), sin(a))
            m.vane(head, c+v(.058*cos(a),0)+.128*normal,
                   c+v(.058*cos(a)-.045,0)+.137*normal+.016*v(0,-sin(a),cos(a)),
                   .009, normal, braid, 'ffedbc', METAL)


def diadem(m, head, c):
    for i in range(-3, 4):
        a = i*.417
        d = v(cos(a), 0, sin(a))
        base = c+v(-.009, .055+.006*(i%2))+.079*d
        if m.detail:
            m.oval(head, GOLD, base+.012*d, (.006,.008,.006), 10, METAL)
            axis = np.cross(d,Y)
            for j in range(7):
                a = tau*j/7
                p = base+.02*(Y*cos(a)+axis*sin(a))
                m.vane(head,base+.009*d,p+.011*d,.008,d,'d4a08c','fff9f0',CLOTH,.52)
            continue
        bud = m.point(head, base+.014*d, GOLD, CLOTH)
        axis = np.cross(d, Y)
        for j in range(8):
            angle = j*tau/8
            p = base+(.019 if j%2 else .012)*(cos(angle)*Y+sin(angle)*axis)
            m.point(head, p, 'ffbcb1' if i%2 else 'fff0d6', CLOTH)
            m.tris.append((bud, bud+j+1, bud+(j+1)%8+1))


def antlers(m, head, c):
    for s in SIDES:
        base = c+v(0, .068, s*.061)
        path = [(base,.037,'603f26'),(base+v(-.036,.016,.074*s),.029,'957349'),
                (base+v(-.073,.054,.123*s),.021,'c99a61'),
                (base+v(-.081,.102,.127*s),.013,'c09a6b'),
                (base+v(-.067,.142,.094*s),.002,'eeddab')]
        if m.detail:
            from .sylvan_detail import cord, band
            points, radii, _ = zip(*path)
            cord(m,head,'c0986e',points,radii,FUR,14,5,IVORY)
            band(m,head,GOLD,base,unit(v(-.036,.016,.074*s)),.036,.004)
        else:
            sweep(m, head, path, 6, FUR, X)
        for i in range(3):
            start = path[1+i//2][0]
            if m.detail:
                cord(m,head,'d8af82',[start,start+v(.025*i,.058,-.017*s),
                     start+v(.051+.019*i,.091+.018*i,-.041*s)], [.017,.011,.0007],FUR,12,4,IVORY)
                continue
            sweep(m, head, [(start,.017,'896944'),
                            (start+v(.025*i,.058,-.017*s),.012,'bb8a4b'),
                            (start+v(.051+.019*i,.091+.018*i,-.041*s),.002,'eeddab')], 5, FUR, X)
    m.loft(head, 'b48449', [(c+.037*Y,.079,.076), (c+.053*Y,.086,.084,GOLD),
                            (c+.061*Y,.075,.069)],10,METAL)


def sculpt(m, head, high, goat, fey, dance, druid):
    c = v(.036, 1.046)
    feminine = fey or m.name == 'hunter'
    hooded = m.name in ('hunter','arcane-archer','druid')
    hair, glint = (('ad632f', 'ffdfa2') if fey else ('786b5d','eee6d4') if dance or druid and high
                   else ('7f3219','c76b2a') if m.name == 'hunter' else
                   ('86633a','dfc495') if m.name == 'arcane-archer' else ('452e23','876047'))
    start = len(m.xyz)
    joint = len(m.joints)
    features(m, head, c, feminine, goat, dance, high, goat or druid)
    # A swept hairline and temple locks, banded where a braid folds over.
    if m.detail:
        m.loft(head,hair,[(c+v(-.055,-.052),.026,.041),(c+v(-.033,.003),.049,.058),
                          (c+v(-.023,.028),.064,.060),(c+v(-.012,.045),.068,.057),
                          (c+v(-.016,.063),.056,.048),(c+v(-.019,.077),.033,.029),
                          (c+v(-.021,.082),.009,.008)],28,FUR,smooth=3)
    else:
        m.loft(head, hair, [(c+v(-.05,-.076),.043,.056), (c+v(-.03,.026),.078,.069),
                            (c+v(-.014,.055),.079,.062,glint), (c+v(-.022,.08),.049,.042)],
               10 if fey and high else 9, FUR)
    for s in SIDES:
        m.vane(head,c+v(.04,.044,.035*s), c+v(-.056,-.056,.067*s), .021,
               s*Z, glint, hair, FUR, .40)
    if hooded:
        brim = len(m.xyz)
        hood(m, head, c, high, druid)
        for p in m.xyz[brim:]:
            p[:] = c+(p-c)*v(.99, .84, .82)-.005*X
    if goat:
        horns(m, head, c, high)
    if fey and high:
        diadem(m, head, c)
    if druid and high:
        antlers(m, head, c)
    if m.detail:
        lock = head if goat or druid else m.bone('Plume', head, c+v(-.066,.051))
        tresses(m,head,lock,c,hair,glint,fey,goat,druid,dance,high,hooded)
    elif goat or druid:
        length = .125 if goat else .186 if high else .065
        for i in range(-2,3):
            base = c+v(.051-.015*abs(i),-.029,.022*i)
            tip = c+v(.128 if high else .108,-.072-length+.021*abs(i),.012*i)
            m.vane(head,base,tip,.038,X,hair,glint,FUR,.46)
            if high and goat and abs(i)==1:
                knot = base*.21+tip*.79
                m.tube(head,GOLD,knot+.009*Y,knot-.01*Y,.017,.014,5,METAL)
    if not m.detail and not (goat or druid):
        lock = m.bone('Plume', head, c+v(-.066,.051))
        if m.name == 'hunter':
            path = [(c+v(.032-.021*cos(i*.53),-.006-i*.039,.071+.009*(-1)**i),
                     .022 if i<6 else .012, hair if i%2 else glint) for i in range(8)]
            sweep(m,lock,path,5,FUR)
        elif hooded:
            for s in SIDES:
                m.vane(lock,c+v(.03,0,.057*s), c+v(.059,-.211,.113*s), .031,
                       X, hair, glint, FUR,.97)
        else:
            if dance:
                m.tube(head,GOLD,c+v(-.059,.063),c+v(-.092,.074),.036,.034,7,METAL)
            strands = 2 if fey and high else 3
            for i in range(-strands, strands+1):
                base = c+v(-.054,.058,.013*i)
                tip = c+v(-.267 if dance else -.218,-.223+.054*cos(2*i),.031*i)
                # Lift the tied hair over the shoulder and fan out at the tips.
                m.vane(lock,base,tip,.064,v(-.7,.45,.4),glint,hair,FUR,1.1+.36*sin(i))
    # Keep eyes above the drawn bow. The masks tilt forward with the torso.
    pitch = .17 if fey else -.078 if dance else .103
    scale = 1.08 if goat else .96 if fey or dance else 1.
    for p in m.xyz[start:]:
        x, y, z = (p-c)*scale
        p[:] = c+v(x*cos(pitch)-y*sin(pitch), x*sin(pitch)+y*cos(pitch), z)
    # Keep the existing plume hinge in the original bind pose.
    for _, _, p in m.joints[joint:]:
        x, y, z = (p-c)*(1.05 if fey else 1.08)
        p[:] = c+v(x*cos(pitch)-y*sin(pitch), x*sin(pitch)+y*cos(pitch), z)
