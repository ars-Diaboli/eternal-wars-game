"""Close combat anatomy for Haven's griffins and mounted orders."""
from math import cos, sin, tau

import numpy as np

from skin import (BELT, BLUE, BOOT, BRONZE, CLOTH, DARK, EDGE, FUR, GOLD, IVORY,
                  LINEN, MAIL, METAL, PALE, SHADOW, SIDES, STEEL, TEAM,
                  X, Y, Z, blend, unit, v)
from wings import feather

TIMBER, LEATHER = 6, 7


def boss(m, bone, p, d, r, metal=GOLD):
    m.loft(bone, metal, [(p-.18*r*d, r, r, BRONZE), (p, r, r),
                          (p+.08*r*d, .83*r, .83*r, '755030'),
                          (p+.23*r*d, .72*r, .72*r),
                          (p+.43*r*d, .35*r, .35*r, EDGE)],
           10, METAL, d, Y)


def solar_face(m, bone, p, d, r):
    """Repoussé sun on the breast clasp and the champion's caparison."""
    side = np.cross(d,Y)
    m.loft(bone,GOLD,[(p+r*h*d,r*w,r*w,c) for h,w,c in (
           (-.15,.88,BRONZE), (0,1,'805428'),(.09,1.02,'fac978'),(.16,.97,GOLD),
           (.17,.88,'8c511c'),(.22,.85,'edb84f'),(.32,.68,'d09642'),
           (.38,.52,'d5a248'),(.43,.17,'f0be65'))],36,METAL,d,Y,smooth=2)
    for s in SIDES:
        for offset, colour, radius in ((.035,'79451b',.073),(.144,'f6cf73',.091)):
            rings = []
            for i in range(11):
                t = i/10
                q = p+r*((.078+.557*t)*s*side+(.41-.09*t*t)*d+
                         (offset+.098*sin(2.94*t)+.06*t)*Y)
                w = r*(.021+radius*sin(3.14*t))
                rings.append((q,w,.66*w))
            m.loft(bone,colour,rings,8,METAL,s*side,Y)
        m.oval(bone,'f3c664',p+r*(.369*s*side+.41*d+.084*Y),r*v(.085,.085,.085),10,METAL)
    m.loft(bone,GOLD,[(p+r*(a*Y+b*d),r*w,r*h,c) for a,b,w,h,c in (
           (-.196,.41,.074,.054,BRONZE),(-.138,.463,.145,.164,EDGE),
           (.03,.448,.083,.086,'f1bc64'),(.224,.378,.06,.044,GOLD))],
           12,METAL,Y,side,smooth=3)
    m.loft(bone,BRONZE,[(p+r*(x*side-(.372+.061*cos(4*x))*Y+.391*d),
           .038*r,.044*r) for x in np.linspace(-.317,.317,15)],8,METAL,side,Y)


def sunburst(m, bone, p, d, r):
    # Broad, folded rays rise from a dark chased backing rather than thin wires.
    m.loft(bone,BRONZE,[(p-.084*r*d,.69*r,.69*r),(p,.71*r,.71*r),
           (p+.036*r*d,.68*r,.68*r,'936527')],32,METAL,d,Y)
    for i in range(16):
        a = tau*i/16
        u = cos(a)*Y + sin(a)*np.cross(d, Y)
        w = np.cross(d, u)
        u *= .76 if i%2 else 1.08
        m.loft(bone,GOLD,[(p+r*(h*u+.056*d),r*b,r*k,c) for h,b,k,c in (
               (.31,.061,.042,BRONZE),(.49,.096,.109,'eeb558'),
               (.57,.084,.093,'f7c868'),(.92,.018,.026,GOLD),(1,.004,.004,EDGE))],
               4,METAL,u,w,smooth=3)
    solar_face(m,bone,p+.071*r*d,d,.423*r)


def gorget(m):
    # The hammered collar sweeps to a point on the sternum. Gold nailheads follow
    # its upper and lower edges, while the cloth pleats fan out beneath.
    for s in SIDES:
        nails = []
        for i in range(109):
            t = i/108
            a = 2.11*t
            d = cos(a)*X + s*sin(a)*Z
            drop = .129*(1-t)**3
            for h, shade in ((0, BRONZE),(.012,EDGE),(.023,GOLD),(.036,'1b304c'),
                             (.061,'375478'),(.163,'294775'),(.18,GOLD),(.202,GOLD),
                             (.211,IVORY),(.28,IVORY),(.36,IVORY),(.44,IVORY),
                             (.52,IVORY),(.61,'ebdec5'),(.7,LINEN),(.76,LINEN),
                             (.82,LINEN),(.88,LINEN),(.94,LINEN),(1,LINEN)):
                wave = .016*cos(39*t+2*h*t)+.008*cos(82*t-1.6*t*h)+.005*cos(58*t)
                p = v(.23, .329+.234*h-drop+(.016*cos(t*12)+.43*wave)*(1-h))
                m.point(0,p+d*(.272-.034*h+(1-h)*wave),shade,CLOTH)
            for h, r, shade in ((0, .261, BRONZE), (.006, .266, EDGE), (.014, .265, GOLD),
                                (.019, .255, BRONZE), (.025, .253, '1e344c'), (.072, .243, '31557e'),
                                (.119, .231, '1f3a5f'), (.124, .235, BRONZE), (.128, .239, GOLD),
                                (.136, .239, EDGE), (.14, .233, BRONZE)):
                m.point(0, v(.23, .523+h-drop)+r*d, shade, METAL)
            if i:
                strip(m,31,s,gap=20)
            if i%6 == 3:
                for h, radius in ((.035, .253), (.11, .234)):
                    p = v(.23, .523+h-drop)+radius*d
                    nails.append((p, d))
        for p,d in nails:
            boss(m,0,p+.002*d,d,.0058)
        for i in range(1,13):
            t = i/14
            a = 2.11*t
            d = cos(a)*X+s*sin(a)*Z
            w = unit(np.cross(d,Y))
            p = v(.23,.595-.129*(1-t)**3)+.244*d
            for direction in (w,-w,Y,-Y):
                m.loft(0,GOLD,[(p,.002,.001,BRONZE),
                       (p+.008*direction+.002*d,.004,.002,EDGE),
                       (p+.017*direction,.0007,.0007)],6,METAL,direction,d)
        # A rolled edge turns out over the shoulder and sweeps down the flank.
        for h in (.014,.131):
            rings = []
            for i in range(49):
                t = i/48
                d = cos(t*2.11)*X+s*sin(t*2.11)*Z
                q = v(.23,.523+h-.129*(1-t)**3)+(.269-.21*h)*d
                rings.append((q,.005,.006,GOLD if i%3 else 'ecc477'))
            m.loft(0,GOLD,rings,10,METAL,s*Z-X,Y)
        m.vane(0,v(.196,.538,.244*s),v(.117,.375,.264*s),.033,s*Z,BLUE,BLUE,TEAM)
    m.tube(0,BRONZE,v(.445,.489),v(.505,.489),.072,.066,28,METAL)
    sunburst(m,0,v(.508,.489),X,.117)


def strip(m, width, s, gap=0):
    for k in range(width-1):
        if k+1 == gap:
            continue
        a = len(m.xyz)-2*width+k
        b, c, d = a+1, a+width, a+width+1
        if s == 1:
            m.tris.extend([(a, b, d), (a, d, c)])
        else:
            m.tris.extend([(a, d, b), (a, c, d)])


def hackles(m, neck, royal):
    """Interleave short contour feathers along the curved crop and throat."""
    stations = [(.26,.862,.124), (.255,.815,.139), (.248,.759,.149),
                (.236,.707,.169), (.226,.652,.193), (.218,.599,.212),
                (.218,.545,.212), (.217,.487,.202), (.212,.427,.183),
                (.205,.367,.151), (.199,.307,.107)]
    palette = (('735f4a','9c866f','c4b397','d4c6b0','fff4dd'),
               ('807261','b7a688','dfd1bd','ecdfc8','fffaf1')) if royal else (
               ('332826','49392d','605042','786653','957e61'),
               ('473934','695448','897569','a59381','c3a688'))
    for row in range(5 if royal else 9):
        x,y,r = stations[row]
        x2,y2,r2 = stations[row+2]
        count = round(326*r)
        bone = neck if row < 3 else blend(0, neck, .58) if row < 5 else 0
        for i in range(count):
            a = tau*(i+.47*row+.093*sin(3*i))/count
            d = cos(a)*X+sin(a)*Z
            tangent = -sin(a)*X+cos(a)*Z
            t = 2.8*i+row
            fall = .024*cos(3*a+.6*row)+.014*sin(t)
            p = v(x,y+fall)+r*d
            q = v(x2, y2+fall+.013*cos(2*t))+(r2+.013+.008*sin(t))*d
            q += (.075*sin(a)+.01*cos(t))*tangent
            if royal and row >= 3 and cos(a) > -.4:
                q += (.083-.053*max(0,cos(a))**5)*Y
            else:
                q = .24*p+.76*q
            spread = (1+.091*cos(6*t))*(.022+.004*sin(t))
            feather(m,bone,p,q,spread,d,.009*d,palette[int(cos(a)+.37*sin(t) > .3)],True)
    # A saddle of pointed scapulars leads the shoulder into the darker wing.
    # Keep the outer tips free of the royal gorget.
    vanes = (('453e39','71624d','9b8b76','d8c6ae','fae6c6') if royal else
             ('342929','493832','70584b','90755c','bd9d78'))
    for s in SIDES:
        for layer in range(3 if royal else 5):
            for i in range(10):
                t = i/9
                y = .692-.036*layer+.023*cos(2*t)-.047*t*t
                z = .194+.066*t-.008*layer
                p = v(.123-.281*t,y+.018*sin(3*i+layer),z*s)
                q = p+v(-.149-.043*t+.028*sin(3*i+1.3*layer),
                        -.099-.029*cos(i*4.1+layer),(.043+.016*t)*s)
                if royal:
                    p += v(.003,.084*t,.121*t*s)
                    q += v(.003,.098*t,.173*t*s)
                feather(m,0,p,q,.038,s*Z+.51*Y,v(0,.026,.008*s),vanes,True)


def raptor_profile(m, neck):
    # The keel projects in front of the neck. The occiput tucks back and
    # rises above the shoulders. Keep both mandibles on the same fit.
    for i, (bone, *_) in enumerate(m.bones):
        if bone < neck:
            continue
        x,y,z = m.xyz[i]
        t = min(1., max(0., (y-.60)/.224)) if bone == neck else 1.
        tip = max(0.,x-.415)
        m.xyz[i] = v(x+t*(-.042-.076*(x-.3)-.15*tip),
                     y+t*(.073-.157*(y-.88)-.13*tip), z*(1-.23*t))


def eye_socket(m, bone, p, s, plumage, bird):
    """Recessed orbit with a convex cornea and a tilted, partially hooded opening."""
    out = unit(s*Z+(.49 if bird else .19)*X)
    forward = s*np.cross(Y, out)
    up = unit(Y-(.4 if bird else .23)*forward)
    along = s*np.cross(up, out)
    iris = 'e49726' if bird else '523320'
    m.loft(bone, '392621', [(p-.012*out,.023,.014), (p,.021,.011,'261912'),
                             (p+.003*out,.018,.010,'181311'), (p+.005*out,.012,.009),
                             (p+.006*out,.010,.008,iris), (p+.007*out,.008,.007,iris),
                             (p+.008*out,.006,.005 if bird else .003,'140f0f'),
                             (p+.009*out,.003,.002,'100c0c')], 32, CLOTH, out, along)
    m.oval(bone, 'fff7d6', p+.009*out+.002*along+.003*up, (.0016,.0014,.0015), 10)
    # Streaks in the iris converge on the pupil. Keep the lower corneal
    # reflection softer than the small bright catchlight under the brow.
    for i in range(34):
        a = i*tau/34
        d = cos(a)*along+sin(a)*up
        inner = p+.0079*out+.0057*d
        outer = p+.0066*out+(.0087+.00074*sin(2.4*i))*d
        tint = ('ffc65c' if i%2 else 'b8661a') if bird else ('935335' if i%2 else '48261c')
        m.tube(bone,tint,inner,outer,.00048,.00027,n=6)
    m.oval(bone,'af9e87',p+.008*out-.003*along-.002*up,(.00085,.00071,.00083),9)
    # Sweep the lid into the brow and cheek in one continuous surface. A thin
    # dark margin and fold frame the iris without a raised ring around the eye.
    for sign in SIDES:
        top = sign == 1
        h = (.004 if bird else .0065) if top else -.007
        tint = '8d7151' if bird else '645448'
        arch = .006 if top else .001
        stations = ((0.,-.004,'17100c'), (.001,.0005,'291d18'), (.003,.0015,tint),
                    (.005,-.0005,'4f3927'), (.008,arch,tint), (.014,arch,plumage),
                    (.021,-.003,plumage), (.032,-.019,plumage), (.042,-.031,plumage))
        for i in range(33):
            t = i/32
            a = sin(t*tau/2)
            q = p+(.048*t-.025)*along+a*h*up+(.015*a-.007)*out
            for width, depth, shade in stations:
                loc = q+width*((2*t-1)*along+sign*(.57+.43*a)*up)+depth*out
                m.point(bone, loc, shade, FUR)
            if i:
                strip(m, len(stations), -sign*s)


def eagle(m, head, jaw, royal, down, quill):
    m.loft(head, quill, [(v(.14, .884), .055, .074, down), (v(.219, .884), .116, .117),
                         (v(.304, .891), .117, .132), (v(.377, .898), .093, .109),
                         (v(.414, .892), .081, .085), (v(.451, .881), .045, .048)],
           28, FUR, X, Y, smooth=4)
    # The tomial edge runs level up to the hook. A separate jaw carries the tongue.
    horn = 'b58138' if royal else '905c2e'
    m.loft(head, horn, [(v(.398, .876), .067, .055, BRONZE),
                         (v(.428, .891), .058, .042), (v(.456, .89), .05, .037, GOLD),
                         (v(.486, .885), .042, .031, horn), (v(.51, .88), .033, .031, '794a30'),
                         (v(.531, .865), .026, .029, '5d4230'), (v(.541, .843), .019, .021, '453329'),
                         (v(.541, .824), .012, .012, '312622'), (v(.531, .8), .002, .002, SHADOW)],
           24, CLOTH, X-.43*Y, Z, smooth=4)
    m.loft(jaw, BRONZE, [(v(.36, .827), .041, .057, down), (v(.415, .811), .022, .045),
                          (v(.455, .77), .014, .031, horn), (v(.484, .748), .009, .019, '693f27'),
                          (v(.493, .751), .003, .005, SHADOW)], 20, CLOTH, X-.42*Y, Y, smooth=3)
    m.loft(jaw, '411213', [(v(.378, .846), .036, .049), (v(.418, .815), .022, .036),
                            (v(.442, .797), .014, .025,'752124'),
                            (v(.471, .774), .009, .012, '8e3f40'),
                            (v(.479, .781), .002, .005, 'b77968')], 16, CLOTH, X-.43*Y, Y, smooth=3)
    # Taper the crest into the nape, filling the gap between the cheek fans.
    colours = (('554130',down,quill,'f6ddb4',quill) if royal else
               ('372c26','77624d','96816c','a8947e','c6a889'))
    for row in range(4):
        for i in range(-9, 10):
            t = (i+.14*row)/9
            p = v(.433-.037*row,.926+.024*row-.042*t*t,.076*t)
            q = v(.272-.047*row+.037*cos(4*i+row),1.005+.009*row-.063*t*t+.014*sin(4*i),.122*t)
            feather(m,head,p,q,.016,Y+t*Z,v(0,.016,.008*t),colours,True)
    for s in SIDES:
        z = s*Z
        eye_socket(m,head,v(.387,.908,s*.106),s,quill,True)
        # Turn the nostril lip back into a deep, asymmetric opening in the cere.
        n = unit(.33*X+.32*Y+z)
        p = v(.458,.902,.045*s)
        m.loft(head,horn,[(p+d*n,w,h,c) for d,w,h,c in (
               (-.007,.019,.013,horn),(.003,.016,.01,'e0a240'),
               (.006,.013,.008,'e8b04c'),(.0068,.011,.006,'6d4022'),
               (.005,.01,.005,'321f10'),(.004,.006,.003,'1d1210'))],
               24,CLOTH,n,X-.18*Y,smooth=3)
        # The lower bill has a sharp cutting lip over a turned jaw.
        m.loft(jaw,horn,[(v(.385,.835,.046*s),.007,.006,BRONZE),
               (v(.418,.824,.045*s),.005,.004,'cb9639'),
               (v(.453,.784,.033*s),.003,.004,'d29b43'),
               (v(.483,.756,.017*s),.003,.002,'80613d')],12,CLOTH,X-Y,Z,smooth=5)
        m.loft(head, horn, [(v(.398, .859, .062*s), .004, .005),
                             (v(.43, .868, .058*s), .007, .006, GOLD),
                             (v(.47, .863, .044*s), .005, .005),
                             (v(.514, .848, .029*s), .003, .002, '825a33')], 10, CLOTH, X, Y, smooth=3)
        # Directional crown, cheek fans and a heavy brow swept toward the nape.
        for row in range(3):
            for i in range(14):
                p = v(.37-.052*row, .976-.013*i, s*(.076+.008*i-.00052*i*i))
                q = v(.232-.045*row+.038*cos(i*2.7+row), 1.018-.022*i+.023*sin(2.5*i+row),
                      s*(.074+.014*i-.00073*i*i+.009*row))
                feather(m, head, p, q, .017, z+.39*Y, v(0, -.006, .024*s), colours, True)
        for i in range(11):
            feather(m, head, v(.442-.004*i, .907+.004*i, .078*s),
                    v(.278-.011*i+.023*cos(i*2), .97+.006*i, (.132-.005*i)*s), .009, z,
                    v(0, .002, .034*s), colours, True)
        for i in range(6):
            feather(m, head, v(.434, .878-.005*i, .066*s),
                    v(.277-.014*i, .914-.023*i, .143*s), .015, z,
                    v(0, -.019, .025*s), colours, True)
        # Fine, shorter facial feathers run across the gap between the eye,
        # the beak and the long flight of cheek feathers.
        for i in range(23):
            t = i/22
            p = v(.436-.021*t,.899-.059*t,s*(.064+.008*t))
            q = v(.329-.021*sin(6*t),.893-.072*t+.008*cos(i*3),s*(.13-.017*t))
            feather(m,head,p,q,.006+.002*cos(i),z,v(0,-.008,.013*s),colours,True)
        for i in range(14):
            t = i/13
            p = v(.453-.076*t,.925+.049*t,s*(.038+.043*t))
            q = v(.383-.094*t,.958+.05*t,s*(.078+.029*t))
            feather(m,head,p,q,.008,z+.76*Y,v(0,.008,.008*s),colours,True)


def wisp(m,bone,p,q,lift,width,hue,light,phase):
    """Split guard hair. A broad flattened root twists into a pointed lock."""
    axis = q-p
    cross = unit(np.cross(axis,lift))
    rings = []
    for i in range(9):
        t = i/8
        wave = sin(1.38*tau*t+phase)
        arc = sin(t*tau*.5)
        centre = p+t*axis+arc*lift+width*t*(wave+.32*sin(phase+2*tau*t))*cross
        r = width*(.36+.84*arc)*(1-t**1.6)+.00023
        paint = light if wave > .42 or i==8 else hue
        rings.append((centre,r,.21*r+.00018,paint))
    m.loft(bone,hue,rings,6,FUR,axis,cross)


def haunch(m, thigh, shank, foot, hip, hock, ankle, coat):
    m.loft(thigh, coat, [(hock-.018*Y, .032, .027, '8e5732', blend(thigh, shank, .7)),
                         (hock+.019*Y, .051, .043), (.66*hock+.34*hip+.022*X, .059, .048),
                         (.52*hock+.48*hip+.048*X, .077, .061), (hip+v(.05, -.13), .112, .084),
                         (hip+v(.027, -.065), .131, .103), (hip, .139, .114),
                         (hip+.071*Y, .113, .102), (hip+.109*Y, .07, .069)], 24, FUR)
    m.loft(shank, coat, [(ankle-.018*Y, .045, .044, coat), (ankle+.023*Y, .039, .035),
                         (.47*hock+.53*ankle, .034, .032), (hock+.017*Y, .045, .036)],
           18, FUR, smooth=4)
    # Fur runs diagonally down the biceps femoris and curls back over
    # the tendon. This breaks up the sharp hock-to-calf transition.
    s = np.sign(hip[2])
    shade = 'ddab71' if m.name == 'griffin' else 'e9bf89'
    for i in range(94):
        t = (i+.41)/94
        a = i*2.39
        out = s*Z*cos(a)+X*sin(a)
        c = hip*(1-t)+hock*t+.043*cos(2*t)*X
        r = (.107-.062*t+.016*sin(t*tau))
        p = c+r*out-.012*Y
        q = c+(r+.013)*out+v(-.034-.014*cos(a),-.051+.019*cos(3*a))
        wisp(m,thigh,p,q,.011*out,.009,coat,shade,a)
    for i in range(21):
        out = X*cos(i*2.4)+Z*sin(i*2.4)
        p = hock+.029*out
        q = ankle+.044*out+.03*Y
        wisp(m,shank,p,q,.012*out,.006,coat,shade,2*i)
    m.loft(foot, coat, [(ankle-.057*Y+.029*X,.041,.046,'875132'),
                        (ankle-.046*Y+.031*X,.059,.055),
                        (ankle-.018*Y+.024*X,.067,.058),
                        (ankle+.009*Y+.018*X,.051,.041),
                        (ankle+.031*Y,.034,.029)], 18, FUR, smooth=3)
    for i in (-1.5, -.5, .5, 1.5):
        p = ankle+v(.082-.014*abs(i), -.028, .031*i)
        m.loft(foot, coat, [(p-.048*X, .024, .012, '905931'), (p-.009*X, .033, .020),
                            (p+.018*X, .032, .019), (p+.034*X, .024, .015, LINEN),
                            (p+.04*X, .011, .007)], 14, FUR, X, Y, smooth=4)
        m.loft(foot, BOOT, [(p+.033*X,.009,.009), (p+v(.047,-.006),.008,.007,'614631'),
                            (p+v(.052,-.026),.001,.001,SHADOW)], 10, CLOTH, X-Y, Z, smooth=4)
        for j in range(6):
            root = p+v(-.037,.028,.005*(j-2.5))
            tip = p+v(.035+.006*cos(4*j),.014+.009*sin(j*4),.007*(j-2.5))
            wisp(m,foot,root,tip,.008*Y,.005,coat,shade,i+j)


def talon(m, arm, hand, root, wrist, palm, lifted, down, quill):
    m.loft(arm, down, [(wrist, .049, .043), (.68*wrist+.32*root, .086, .078),
                       (root-.046*Y, .118, .097), (root+.083*Y, .062, .069)], 13, FUR)
    for row in range(4):
        for i in range(21):
            a = tau*(i+.48*row)/21
            d = cos(a)*X+sin(a)*Z
            p = root+(.105-.012*row)*d+.195*row*(wrist-root)
            q = wrist+(.094-.014*row)*d+(.51-.18*row)*(root-wrist)-.012*sin(i*2.7)*Y
            q += v(-.022+.009*sin(3*i),-.021*cos(i*3+row),.007*sin(i))
            shade = 'd8cbb7' if m.name == 'royal-griffin' else '96816d'
            feather(m,arm,p,q,.024-.002*row,d,.011*d,('50372b',down,shade,quill,shade),True)
    for i in range(34):
        a = i*tau/34
        n = cos(a)*X+sin(a)*Z
        p = .71*wrist+.29*root+.067*n
        q = wrist+.052*n+v(-.036+.018*sin(3*i),-.026+.012*cos(i*2))
        feather(m,arm,p,q,.013,n,.011*n,('594431',down,shade,quill,shade),True)
    delta = palm-wrist
    m.loft(hand, '9d6330', [(wrist-.045*delta, .034, .032), (wrist+.2*delta,.036,.034),
                            (wrist+.55*delta,.032,.031), (wrist+.85*delta,.039,.037),
                            (palm,.05,.034)], 22, CLOTH, delta, Z, smooth=4)
    if m.name == 'griffin':
        m.tube(hand, BLUE, wrist, wrist+.124*delta, .041, .04, 18, TEAM)
    # Stagger the small lateral scales beside broad shields on the front
    # of the tarsus. Their edges roll into the flexor tendons behind.
    forward = unit(np.cross(Z,delta)) if not lifted else unit(np.cross(delta,Z))
    for row in range(9):
        for side in (-2,-1,0,1,2):
            t = .137+.085*row+.035*(side%2)+.009*sin(side+row*2.7)
            a = side*.989+.093*sin(row*2.7+side)
            out = cos(a)*forward+sin(a)*Z
            across = unit(np.cross(out,delta))
            p = wrist+t*delta+(.033+.003*cos(t*tau))*out
            width = (.031 if not side else .021)*(1+.067*sin(2*row+side))
            m.loft(hand,'b47736',[(p+u*delta+h*out,width*w,r,c)
                   for u,h,w,r,c in ((-.041,-.002,.59,.004,'81411e'),
                   (-.014,.001,.89,.006,'a76932'),(.023,.002,1,.006,'c18132'),
                   (.049,.003,.86,.005,'d99f55'),(.062,.001,.46,.003,'ad7036'))],
                   10,CLOTH,delta,across,smooth=2)
    m.loft(hand, 'ac703a', [(palm-.049*Y,.021,.022,'694020'), (palm-.031*Y,.042,.053),
                            (palm,.046,.054), (palm+.022*Y,.041,.045,'c48745'),
                            (palm+.032*Y,.017,.024)], 24, CLOTH, smooth=4)
    # Keratin nodules cover the plantar pad between the articulated toes.
    for i in range(48):
        a = tau*.382*i
        d = X*cos(a)+Z*sin(a)
        r = ((i+.3)/48)**.5
        q = palm+r*.043*d+(.029-.018*r*r)*Y
        m.oval(hand,'b97932' if i%2 else 'd18e44',q,(.006,.005,.006),8,CLOTH)
    for i in (-1, 0, 1, 2):
        if i == 2:
            end = palm+(v(-.073, -.016) if lifted else v(-.071, -.018))
            tip = end+v(-.046, .051 if lifted else -.033)
            arc = .018*Y-.017*X
        elif lifted:
            end = palm+v(-.024+.016*i, .126-.03*abs(i), .065*i)
            tip, arc = end+v(-.085, -.05, -.018*i), v(-.016, .05)
        else:
            end = palm+v(.116-.021*abs(i), -.01, .083*i)
            tip, arc = end+v(.057, -.042, .018*i), v(.017, .03)
        rings = []
        # Platelets overlap along the dorsal face of each phalanx.
        n = 6 if i == 2 else 9
        for j in range(n):
            t = j/n
            p = palm+(end-palm)*t+.019*sin(t*tau/2)*(X if lifted else Y)
            r = .026-.006*t+.003*cos(2*tau*t)
            rings.extend([(p,r*.972,r*.955,'995324'),
                          (p+.36/n*(end-palm),r,r,'c38335'),
                          (p+.76/n*(end-palm),r,r*.98,'c48b4b')])
            dorsal = unit(X+.39*Y) if lifted else Y
            q = p+r*dorsal
            m.loft(hand,'b67532',[(q+(end-palm)*(u/n),w*r,h,c)
                   for u,w,h,c in ((-.23,.57,.002,'8b562c'),(.26,.84,.005,'ae762c'),
                                   (.68,.76,.006,'d7a051'),(.94,.41,.002,'bc7835'))],
                   9,CLOTH,end-palm,Z,smooth=2)
        m.loft(hand, GOLD, rings+[(end, .019, .021)], 16, CLOTH, end-palm, Z)
        # Turn each section of the claw about the tangent, all the way to its hook.
        for j in range(25):
            t = j/24
            p = end+t*(tip-end)+4*t*(1-t)*arc
            d = unit(tip-end+(4-8*t)*arc)
            face = unit(np.cross(d,Z))
            side = np.cross(face,d)
            radius = (.021+.0018*cos(9*t))*(1-t**1.29)+.0006
            for k in range(16):
                a = k*tau/16
                edge = cos(a)*side*(.83+.13*sin(a))+1.16*sin(a)*face
                shade = '34251e' if j < 3 else '79614a' if k in (3,4,11) else '332a26'
                m.point(hand,p+radius*edge,shade if j < 21 else '181311',CLOTH)
            if j:
                m.join(len(m.xyz)-32,16)
        base = len(m.xyz)-400
        for k in range(1,15):
            m.tris.extend([(base,base+k+1,base+k),(base+384,base+384+k,base+385+k)])



def locks(m, joint, points, radius, hue, highlight, axis, across):
    rings = [(p, radius*w, radius*w*.72, colour)
             for p, w, colour in zip(points, (.46, .95, .88, .66, .32, .036),
                                      ('877361', hue, highlight, hue, highlight, highlight))]
    m.loft(joint, hue, rings, 7, FUR, axis, across, smooth=3)


def hair(m, tail, root, tuft, mane, flowing):
    for i in range(37):
        a = i*2.4
        r = (i/36)**.5
        ridge = v(.053*cos(a), .048*sin(a), .071*cos(a))*r
        bow = tuft + v(-.021, .016) + 1.48*ridge
        tip = bow + (v(-.197, -.144) if flowing else v(.042, -.078)) + .61*ridge
        tip += v(.031*cos(i*2.14), .046*sin(i))
        p = root+.74*ridge
        mid = .53*p+.47*bow+v(-.083, .013, .021*sin(3*a))
        flick = v(.032*sin(i), .016*cos(a), .014*sin(2*a))
        locks(m, tail, [p, mid, .56*mid+.44*bow+flick, bow,
                        .54*bow+.46*tip-flick, tip], .029-.011*r, mane,
              'fff6dd' if flowing else 'd7c3a9', tip-p, Z)
    for i in range(108):
        a = i*2.39
        out = cos(a)*Z+sin(a)*X
        p = root+.047*out
        q = tuft+v(-.197 if flowing else .018,-.133)+.128*out
        q += v(.044*cos(5*a),.057*sin(2*a),.023*sin(3*a))
        wisp(m,tail,p,q,v(-.121,.015)+out*.052,.0064,mane,
             'f5ecd4' if flowing else 'd7bda0',a)


def brush(m, joint, base, tuft, coat, royal):
    m.loft(joint, coat, [(base, .042, .042), (v(-.477, .395), .027, .027),
                         (v(-.537, .304), .022, .021), (tuft+.064*X, .023, .023),
                         (tuft, .041, .039)], 15, FUR, -X-Y, Z, smooth=4)
    for i in range(23):
        a = 2.4*i
        d = v(0, sin(a), cos(a))
        p = tuft+.022*d
        q = tuft+v(-.148+.039*sin(a), -.157+.046*cos(3*a), .066*cos(a))
        locks(m, joint, [p+.057*X, p, p-.092*X+.048*d, .5*(p+q)-.057*X+.048*d,
                         q+v(-.012, .04), q], .023, LINEN if royal else '965736',
              IVORY if royal else 'b9793f', -X-Y, Z)
    for i in range(142):
        a = 2.4*i
        d = cos(a)*Z+sin(a)*Y
        p = tuft+.041*X+.031*d
        q = tuft+v(-.155+.042*cos(3*a),-.154+.064*sin(a)+.025*cos(7*a),.083*cos(a))
        wisp(m,joint,p,q,v(-.068,.064+.026*sin(a),.018*cos(a)),
             .0064,LINEN if royal else '8b512e',IVORY if royal else 'c38349',a)


def leg(m, leg, shank, hip, knee, ankle, front, charge, s, coat, bend):
    # Shape the extensor, flexor tendon, fetlock and sloping pastern separately.
    raised = charge and front and s < 0
    if not charge:
        ankle = v(ankle[0],.073,ankle[2])
    base = ankle+(v(-.046, -.052) if raised else v(.037, -.073))
    upper = knee-hip
    lower = ankle-knee
    stifle = hip+.52*upper+bend*X
    m.loft(leg, coat, [(hip+.1*Y, .076, .081), (hip, .106, .115 if front else .145),
                       (hip+.27*upper+.61*bend*X, .099, .109 if front else .138),
                       (stifle, .077, .081 if front else .098),
                       (hip+.73*upper+.44*bend*X, .057, .068),
                       (hip+.87*upper+.12*bend*X, .041, .047),
                       (knee, .039, .048), (knee+.081*upper, .031, .041)],
           18, FUR, upper, Z, smooth=3)
    m.loft(leg, coat, [(stifle+.041*s*Z, .041, .059),
                       (.74*stifle+.26*knee+.044*s*Z, .031, .052),
                       (knee+.021*s*Z, .021, .032, coat, blend(leg, shank, .51)),
                       (knee+.18*lower+.017*s*Z, .016, .025, coat, shank)], 12, FUR, upper, Z)
    # Carry the carpus over both sides of the hinge, narrowing into the
    # cannon. Tendons stand clear of the bone towards the fetlock.
    for i in (1,6,11,16):
        t = i/19
        angle = -1.32+2.64*t
        d = X*cos(angle)+s*Z*sin(angle)
        p = stifle+.069*d
        q = knee+.043*d
        m.loft(leg,coat,[(p,.009,.006),(.51*p+.49*q+.009*d,.013,.008),
               (q,.01,.004,coat,blend(leg,shank,.5)),
               (q+.08*lower,.005,.002,coat,shank)],12,FUR,q-p,Z)
    m.loft(shank, coat, [(knee-.11*lower, .027, .03), (knee, .039, .048),
                         (knee+.079*lower,.037,.044),(knee+.16*lower, .031, .036),
                         (knee+.24*lower,.026,.032),(knee+.44*lower, .023, .027),
                         (knee+.71*lower, .022, .025), (ankle-.13*lower, .033, .035),
                         (ankle, .037, .04), (ankle+.47*(base-ankle), .035, .033)],
           22, FUR, lower, Z, smooth=3)
    m.loft(shank, coat, [(knee-.036*X, .016, .022), (knee+.28*lower-.032*X, .015, .014),
                         (ankle-.14*lower-.032*X, .019, .016),
                         (ankle-.021*X, .018, .022)], 10, FUR, lower, Z, smooth=3)
    # Coronet sits immediately above the hoof wall and iron shoe.
    horn = '736458' if charge else '59493d'
    m.loft(shank, horn, [(base, .061, .044, DARK), (base+.004*Y, .063, .046, STEEL),
                         (base+.007*Y, .062, .046, '43382e'),
                         (base+.17*(ankle-base), .06, .045),
                         (base+.52*(ankle-base), .049, .04, '938272'),
                         (base+.56*(ankle-base), .05, .041, coat),
                         (ankle, .037, .033, coat)], 24, LEATHER, ankle-base if raised else Y, X)
    for i in range(13):
        a = 1.32+i*.31
        d = cos(a)*X+sin(a)*Z
        p = ankle+.024*d
        q = .41*ankle+.59*base+.048*d+.008*cos(i*2.1)*Y
        m.loft(shank, coat, [(p+.048*Y, .008, .01), (p, .016, .013),
                             (.44*p+.56*q+.008*d, .012, .009), (q, .001, .002)],
               6, FUR, q-p-.04*Y, Z, smooth=2)
    for i in range(28):
        a = 1.15+.144*i
        d = cos(a)*X+sin(a)*Z
        p = .76*ankle+.24*knee+.023*d
        q = .32*ankle+.68*base+.055*d+(.004+.008*sin(3*i))*Y
        wisp(m,shank,p,q,.016*d,.0042,coat,'eee8d8' if charge else 'c9b394',a)
    # Iron nail heads and the heel turn of each shoe.
    for i in range(8):
        a = (i-3.5)*.51
        p = base+v(.054*cos(a),.011,.043*sin(a))
        d = unit(X*cos(a)+Z*sin(a))
        m.tube(shank,'887d6a',p-.006*d,p+.005*d,.0038,.003,n=8,finish=METAL)


def annulus(m,bone,p,u,w,rx,ry,r,shade,n=9):
    """Oval forged links, including their inner surfaces."""
    normal = unit(np.cross(u,w))
    w = np.cross(normal,u)
    start = len(m.xyz)
    for i in range(n):
        a = i*tau/n
        q = p+rx*cos(a)*u+ry*sin(a)*w
        out = unit(ry*cos(a)*u+rx*sin(a)*w)
        for j in range(5):
            b = tau*j/5
            m.point(bone,q+r*(cos(b)*out-sin(b)*normal),shade,METAL)
        if i:
            m.join(start+5*(i-1),5)
    for i in range(5):
        a,b = start+i,start+(i+1)%5
        c,d = a+5*(n-1),b+5*(n-1)
        m.tris.extend([(c,d,a),(d,b,a)])


def barding(m, charge, train):
    # Evaluate embroidery, tack and cloth on the same curved, skinned surface.
    cloth = 'efe2c5' if charge else '908e8a'
    trim = GOLD if charge else '715741'
    for s in SIDES:
        z = s*Z

        def panel(t, h):
            wave = sin(4*tau*t+1.23*h) + .43*cos(7*tau*t+1.8*h)+.21*cos(13*tau*t+4*h)
            hem = .315-.114*t-.051*cos(1.33*tau*t)+.011*wave
            if charge:
                hem += .115*t**5+.049*wave*t+.032*cos(3.24*tau*t)
            else:
                hem += .004*sin(26*tau*t)
            # Cut away the upper front corner around the withers. A tapered
            # inset wraps the shoulder instead of leaving a sharp free point.
            x = .325-.805*t-(.403 if charge else .042)*t**2*(1-h)
            x -= .112*(1-t)**5*h**4
            width = (.216+.033*cos(1.49*tau*t)+.026*(1-h)
                     +(.038 if charge else .016)*wave*(1-h)**1.37)*(1-h**13)
            width *= 1-.39*(1-t)**6*h**5
            p = v(x,hem*(1-h)+(.705-.029*sin(t*4.8)-.059*t**11)*h,s*width)
            return p, blend(0, train, max(0, (t-.67)*3)*(1-h))

        border = ((0, trim), (.007, EDGE), (.015, GOLD), (.021, '284b65'), (.057, '346b8f'),
                  (.107, '376883'), (.116, '254864'), (.123, GOLD), (.132, EDGE), (.136, cloth))
        if not charge:
            border = ((0, trim), (.013, 'b18f6d'), (.027, '67523c'), (.042, cloth), (.11, cloth))
        for j in range(129):
            t = j/128
            for h, shade in border:
                p, bone = panel(t, h)
                m.point(bone, p, shade, CLOTH if charge else MAIL)
            for k in range(1, 28):
                h = .136+.864*k/27
                p, bone = panel(t, h)
                m.point(bone, p, cloth, CLOTH if charge else MAIL)
            if j:
                strip(m,27+len(border),s)

        if charge:
            # Alternating gold foliate stitches on the blue woven band.
            for j in range(33):
                t = (j+.5)/33
                for direction in SIDES:
                    ring = []
                    for i in range(5):
                        u = i/4
                        p, bone = panel(t+.014*u*direction, .068+.038*sin(3.14*u)*direction)
                        r = .001+.003*sin(3.14*u)
                        ring.append((p+.002*z, r, .002, GOLD if i != 2 else EDGE, bone))
                    m.loft(0, GOLD, ring, 4, METAL, X, Y)
            # Relief on the flank follows the folds instead of floating above them.
            for i in range(12):
                a = tau*i/12
                rings = []
                for j in range(11):
                    u = j/10
                    r = .034+.107*u
                    wave = .004*sin(11*u)
                    t = .712+r*cos(a)-wave*sin(a)
                    h = .49+2.35*(r*sin(a)+wave*cos(a))
                    p, bone = panel(t, h)
                    rings.append((p+.005*z, .012-.011*u, .004, GOLD if j%3 else EDGE, bone))
                m.loft(0, GOLD, rings, 6, METAL, -cos(a)*X+sin(a)*Y, sin(a)*X+cos(a)*Y)
            p, bone = panel(.712, .49)
            solar_face(m,bone,p+.011*z,z,.05)
        else:
            # Individual interlocked rows finish the scalloped lower mail edge.
            for i in range(85):
                for row in (0,1,2):
                    t = (i+.2+.5*(row%2))/85
                    p,bone = panel(t,.014*row)
                    q,_ = panel(t+.001,.014*row)
                    u = unit(q-p)
                    a = unit(u+(.49 if row%2 else -.49)*z)
                    annulus(m,bone,p+.003*z,a,Y,.0059,.0076,.00142,STEEL)
            for path in range(2):
                rings = []
                for i in range(31):
                    u = i/30
                    t = .47+.494*u if path == 0 else .8+.19*u
                    h = .89-.351*u-.121*sin(3.14*u) if path == 0 else .94-.73*u
                    p, bone = panel(t, h)
                    p += .008*z
                    rings.append((p, .017, .007, '694b33', bone))
                    if i % 4 == 2:
                        boss(m, bone, p+.008*z, z, .012 if i % 8 == 2 else .006, 'be9c72')
                m.loft(0, BELT, rings, 8, LEATHER, -X-.51*Y, Y)
        # Swept shoulder gusset under the chest strap. Both stitched edges
        # have exactly the same profile as the mail or brocade beside them.
        for i in range(33):
            f = i/32
            a = 1.19
            for j in range(27):
                h = j/26
                bottom = .266+.026+.013*cos(13)
                if charge:
                    bottom += .17 if s < 0 else .032
                pleat = (.013*cos(24+h)+.006*sin(45-2*h))*(1-h)
                q = v(.218+(.211+pleat+.016*h)*cos(a),bottom*(1-h)+.585*h,
                      s*((.283+pleat-.047*h)*sin(a)+.028*(1-h)**3))
                p = panel(0,h)[0]
                seam = .025*sin(tau*.5*f)
                centre = (1-f)*p+f*q+seam*(.51*X+z)
                m.point(0,centre,trim if j==0 else cloth,CLOTH if charge else MAIL)
            if i:
                strip(m,27,s)
        # A scalloped leather saddle flap sits outside the girth but inside
        # the rider's steel cuisse.
        for i in range(35):
            a = tau*i/34
            r = .118+.014*cos(3*a)
            p = v(-.092+r*cos(a),.577+.128*sin(a),s*(.22-.016*sin(a)))
            for u,paint in ((0,BOOT),(.043,'8c6541'),(.081,'bd9768'),(.139,BOOT),
                            (.24,'77502f'),(.78,'604328'),(.99,'3e2e1f')):
                q = (1-u)*p+u*v(-.092,.577,.255*s)
                m.point(0,q,paint,LEATHER)
            if i:
                strip(m,7,-s)
        strap = [v(.048,.697,.201*s),v(.135,.631,.242*s),v(.226,.586,.263*s),
                 v(.318,.543,.279*s),v(.39,.515,.183*s),v(.436,.494,.085*s),v(.445,.481)]
        for i, (a, b) in enumerate(zip(strap, strap[1:])):
            d = unit(np.cross(b-a,Y)*s)
            r = .031 if charge else .019
            m.loft(0, '43748b' if charge else '67472e',
                   [(a, r, .012), (b, r, .012)], 10, LEATHER, b-a, Y)
            for h in SIDES:
                m.tube(0,trim,a+.87*r*h*Y,b+.87*r*h*Y,.0035,n=7,finish=METAL)
                for k in range(4):
                    q = a+(.125+.25*k)*(b-a)+.012*d+.61*r*h*Y
                    m.oval(0,'e4c47f' if charge else 'bba37d',q,(.0026,.0026,.0026),7,METAL)
            if i in (1,3,5):
                boss(m,0,a+.014*d,d,r*1.12,GOLD if charge else 'b69a73')
    m.loft(0, BOOT, [(v(-.062, .61), .235, .204), (v(-.071, .698), .204, .163, BELT),
                     (v(-.071, .731), .153, .123)], 24, LEATHER, smooth=3)
    # Split the front skirt over the two forelegs. Curved hems connect to the
    # outer panels just behind the shoulder, above the extended knee.
    for s in SIDES:
        for i in range(41):
            t = i/40
            a = 1.19*t
            for j in range(19):
                h = j/18
                bottom = .266+.083*(1-t)**5+.026*t+.013*cos(13*t)
                if charge:
                    bottom += .17*t*(s < 0)+.032*t*(s > 0)
                y = bottom*(1-h)+(.661-.076*t)*h
                pleat = (.013*cos(24*t+h)+.006*sin(45*t-2*h))*(1-h)
                p = v(.218+(.211+pleat+.016*h)*cos(a),y,
                      s*((.283+pleat-.047*h)*sin(a)+.028*(1-h)**3))
                shade = trim if j == 0 else '375e76' if charge and j == 1 else cloth
                m.point(0,p,shade,CLOTH if charge else MAIL)
            if i:
                strip(m,19,s)
    if not charge:
        m.loft(0,BELT,[(v(.428,.306),.016,.005,BOOT),(v(.444,.377),.018,.006),
               (v(.446,.489),.019,.005)],12,LEATHER,Y,Z,smooth=5)
        annulus(m,0,v(.454,.481),Y,Z,.028,.028,.005,'b1916e')
        # Continue the four-in-one mail across the open skirts between the
        # forelegs. Each row hangs into the scallop above the kneecap.
        for s in SIDES:
            for row in range(7):
                for i in range(34):
                    t = (i+.47*(row%2))/34
                    a = 1.19*t
                    h = .021*row
                    y = (.266+.083*(1-t)**5+.026*t+.013*cos(13*t))*(1-h)+(.661-.076*t)*h
                    pleat = (.013*cos(24*t+h)+.006*sin(45*t-2*h))*(1-h)
                    p = v(.218+(.211+pleat+.016*h)*cos(a),y,
                          s*((.283+pleat-.047*h)*sin(a)+.028*(1-h)**3))
                    out = cos(a)*X+s*sin(a)*Z
                    u = unit(np.cross(out,Y)+(.5 if row%2 else -.5)*out)
                    annulus(m,0,p+.004*out,u,Y,.0062,.0068,.00137,STEEL,9)
    else:
        solar_face(m,0,v(.453,.481),X,.035)


def mane_tress(m, joint, p, q, arc, width, phase):
    """Twisting ribbons of guard hairs with offset roots and a fine swept tip."""
    lateral = unit(np.cross(q-p, Y))
    for j in range(25):
        t = j/24
        wave = sin(1.34*tau*t+phase)
        bow = t*(1-t)*4
        center = p+t*(q-p)+bow*(arc+.009*wave*lateral+.013*cos(t*tau+phase)*Y)
        tangent = unit(q-p+(4-8*t)*arc)
        outward = unit(np.cross(tangent,lateral))
        across = np.cross(outward,tangent)
        r = width*(.36+.7*sin(.5*tau*t)**.68)*(1-t**3.8)+.00042
        for k in range(18):
            a = tau*k/18+.36*wave
            u = cos(a)
            shade = ('b09c7f','e2d4b8','fcf2d6','d1bc9a','f1e7ce')[k%5]
            depth = (.31+.14*(k%2))*sin(a)
            loc = center+r*(u*across+depth*outward)
            m.point(joint,loc,shade if j > 1 else 'a3917a',FUR)
        if j:
            m.join(len(m.xyz)-36,18)
    start = len(m.xyz)-450
    root = m.point(joint,p,'a3917a',FUR)
    tip = m.point(joint,q,'e2d4b8',FUR)
    for k in range(18):
        nxt = (k+1)%18
        m.tris.extend([(root,start+nxt,start+k),(tip,start+432+k,start+432+nxt)])
    for sign in SIDES:
        start = p+sign*.39*width*lateral
        end = q+sign*.86*width*lateral+.028*cos(phase*3+sign)*Y
        end += .023*sin(phase*2+sign)*X
        wisp(m,joint,start,end,arc+.005*sign*Y,.22*width,
             'b7a283','f1e7cf',phase+sign)


def ear_shell(m, head, ear, s, hide):
    # Turn the ears slightly outwards. Roll the rim around a recessed concha.
    z = s*Z
    normal = unit(X+.46*z)
    across = unit(np.cross(Y,normal))
    for row,(w,d,colour) in enumerate(((.06,-.022,hide),(.65,-.018,hide),
                                      (1.,.003,hide),(.96,.014,'ded1b2'),
                                      (.83,.017,'c4b397'),(.71,.011,'735443'),
                                      (.47,-.001,'4b372a'),(.04,-.008,'38291f'))):
        for i in range(32):
            a = tau*i/32
            h = w*sin(a)
            loc = ear+v(.029+.023*h,.057+.061*h,.016*s*(h+1))
            loc += .026*w*cos(a)*(1-.66*h)*across + d*normal
            m.point(head,loc,colour,FUR)
        if row:
            m.join(len(m.xyz)-64,32)
    base = len(m.xyz)-256
    for k in range(1,31):
        m.tris.extend([(base,base+k+1,base+k),(base+224,base+224+k,base+225+k)])


def crinet(m,neck):
    """Four-in-one mail curls over the crest and hangs down over the shoulders."""
    stations = np.array(((.237,.644,.184,.155),(.253,.738,.169,.139),
                         (.281,.831,.148,.119),(.338,.922,.134,.106),
                         (.396,.972,.116,.098)))
    def point(a,y):
        x,rx,rz = (np.interp(y,stations[:,1],stations[:,j]) for j in (0,2,3))
        return v(x-(rx+.003)*cos(a),y,(rz+.003)*sin(a))
    for j in range(37):
        y = .649+.0087*j
        for i in range(-9,10):
            a = (i+.48*(j%2))*.084
            p = point(a,y)
            tangent = unit(point(a+.003,y)-p)
            across = unit(np.cross(tangent,Y))
            u = unit(tangent+(.56 if j%2 else -.56)*across)
            annulus(m,neck,p,u,Y,.0069,.0063,.00133,
                    '6a6964' if (i+j)%3 else '91908c',8)
    for sign in SIDES:
        rings = [point(sign*.815,.65+.0102*i) for i in range(32)]
        for bias,r,paint in ((0,.009,'694e37'),(-.005,.002,'b18e5f'),(.005,.002,'39281b')):
            m.loft(neck,paint,[(p+bias*X+.005*sign*Z,r,r*.79) for p in rings],
                   10,LEATHER,Y,X)
        for i in range(1,len(rings),4):
            p = rings[i]+.011*sign*Z
            boss(m,neck,p,unit(-X+sign*Z),.006,'b7a18b')


def horse(m, neck, charge, coat, mane, trim):
    hide = 'f1ebd8' if charge else '9b9085'
    crest = len(m.xyz)
    m.loft(neck, hide if charge else '898783',
           [(v(.212, .513), .128, .145), (v(.237, .644), .184, .155),
            (v(.253, .738), .169, .139), (v(.281, .831), .148, .119),
            (v(.338, .922), .134, .106), (v(.396,.972),.116,.098),
            (v(.436, .998), .067, .046)],
           26, FUR if charge else MAIL, smooth=4)
    if charge:
        for i in range(94):
            t = i/94
            a = i*2.4
            s = 1 if i%2 else -1
            p = v(.398-.254*t, .98-.251*t*t, s*(.027+.026*sin(a)))
            q = p+v(-.226+.072*sin(3*a),-.079-.064*cos(a)-.112*t,s*(.092+.048*cos(2*a)))
            arc = v(-.038,.052+.021*sin(2*a),s*.034)
            mane_tress(m,neck,p,q,arc,.015+.007*cos(4*a),a)
        for s in SIDES:
            m.loft(neck, coat, [(v(.208,.594,s*.11), .081,.045),
                                (v(.278,.685,s*.119), .069,.039),
                                (v(.345,.79,s*.086), .053,.035),
                                (v(.401,.861,s*.068), .032,.019)],
                   21,FUR,X+Y,X,smooth=4)
    else:
        crinet(m,neck)
    # Raise the poll and arch the crest without changing the reins' pivots.
    lift = v(-.018,.046) if charge else v(-.042,.086)
    for i in range(crest,len(m.xyz)):
        p = m.xyz[i]
        m.xyz[i] = p+lift*min(1,max(0,(p[1]-.59)/.35))
    head = m.bone('Rein', neck, v(.398, .912))
    start = len(m.xyz)
    muzzle = v(.648, .716) if charge else v(.607, .724)
    bit = muzzle+v(-.036, .034)
    eye = v(.506, .914)
    m.loft(head, coat, [(v(.352, .942), .066, .076), (v(.393, .929), .097, .109),
                        (v(.426, .892), .114, .142), (v(.468, .896), .104, .124),
                        (eye, .096, .094), (.76*eye+.24*muzzle, .077, .087),
                        (.42*eye+.58*muzzle, .063, .074), (bit, .063, .067),
                        (muzzle, .074, .071, '82716a'),
                        (muzzle+v(.015,-.021),.072,.066,'6a5d59'),
                        (muzzle+v(.025,-.03),.064,.058,'5d514e'),
                        (muzzle+v(.027,-.039),.057,.042,'594d4b'),
                        (muzzle+v(.023,-.045),.044,.034,'493f3b')],
           26, FUR, X-Y, Z, smooth=3)
    m.loft(head, coat, [(v(.411, .841), .087, .054), (v(.448, .815), .084, .059),
                        (bit-.056*X, .053, .041), (muzzle-.043*X, .061, .044, '716458'),
                        (muzzle+v(-.021, -.048), .047, .026, '473d38')], 17, FUR, X-Y, Z, smooth=3)
    m.loft(head, '684632', [(bit-.008*X, .077, .083), (bit+.009*X, .079, .083),
                            (bit+v(.014, -.019), .079, .084)], 24, LEATHER, X-Y, Z)
    for s in SIDES:
        z = s*Z
        ear = v(.409, .973, .052*s)
        ear_shell(m,head,ear,s,hide)
        for i in range(13):
            p = ear+v(.031+.007*cos(i),.014+.002*i,.009*s)
            q = ear+v(.04+.009*cos(2*i),.071+.026*sin(3*i),s*(.011+.016*cos(i)))
            wisp(m,head,p,q,.008*X,.0021,'706152','c0ae98',i)
        cheek = v(.439, .872, s*.129)
        paths = ([v(.379,1.005,.034*s), ear+v(.006,-.013,.059*s), cheek,
                  .53*cheek+.47*bit+.047*z, bit+.086*z],
                 [v(.365,.981,.076*s), v(.387,.945,.115*s),
                  v(.392,.865,.132*s), v(.443,.803,.106*s), v(.452,.757,.067*s)])
        for path in paths:
            for j,(a,b) in enumerate(zip(path,path[1:])):
                w = unit(np.cross(b-a,z))
                m.loft(head, '503727', [(a-.003*unit(b-a),.013,.006),(b+.003*unit(b-a),.013,.006)],
                       14, LEATHER, b-a, w)
                for side in SIDES:
                    m.tube(head,'a58457',a+.01*side*w+.004*z,b+.01*side*w+.004*z,.0011,n=6,finish=LEATHER)
                if j == 2:
                    for t in (.23,.66,.82):
                        m.oval(head,trim,a+t*(b-a)+.006*z,(.0038,.0038,.003),8,METAL)
                    p = a+.31*(b-a)+.009*z
                    annulus(m,head,p,w,unit(b-a),.019,.011,.0027,trim,16)
                    m.tube(head,trim,p-.009*unit(b-a),p+.013*unit(b-a),.002,n=9,finish=METAL)
                for t in (.19,.34,.49,.64,.79):
                    for side in SIDES:
                        q = a+t*(b-a)+.007*z+.007*side*w
                        m.tube(head,'bd9970',q,q+.006*unit(b-a),.00092,n=5,finish=LEATHER)
        boss(m, head, cheek+.006*z, z, .019, trim)
        annulus(m,head,bit+.092*z,X,Y,.026,.028,.0046,trim,22)
        m.tube(head,trim,bit+.061*z,bit+.101*z,.009,.007,14,METAL)
        eye_socket(m,head,eye+.098*z,s,hide,False)
        for i in range(16):
            t = i/15
            p = eye+v(-.022+.038*t,.006+.004*cos(3*t),s*(.105-.006*t))
            q = p+v(-.004+.005*t,.005+.004*cos(7*t),(.006+.003*sin(i))*s)
            m.spike(head,'44362b',p,q,.00069,FUR,5)
        # Zygomatic arch and angled orbital ridge, continuous with the cheek.
        m.loft(head,hide,[(eye+v(-.066,.028,.102*s),.007,.011),
                          (eye+v(-.034,.029,.109*s),.014,.009),
                          (eye+v(.005,.021,.095*s),.012,.013),
                          (eye+v(.037,-.004,.079*s),.007,.009),
                          (eye+v(.066,-.03,.057*s),.004,.005)],15,FUR,X-.4*Y,Z,smooth=4)
        m.loft(head, coat, [(v(.416,.865,s*.09),.035,.035),
                            (v(.45,.856,s*.092),.051,.032),
                            (v(.482,.847,s*.086),.041,.03),
                            (v(.512,.826,s*.071),.015,.014)], 19,FUR,X-Y,Y,smooth=4)
        nostril = muzzle+v(.041, .008, s*.055)
        out = unit(.83*X+z)
        axis = unit(Y+.26*X-.22*z)
        m.loft(head,'695953',[(nostril-.015*out,.034,.028), (nostril,.038,.023),
                              (nostril+.009*out,.032,.018,'99847a'),
                              (nostril+.011*out,.027,.014,'55423c'),
                              (nostril+.0115*out,.022,.011,'211716'),
                              (nostril+.01*out,.014,.006,'171314'),
                              (nostril+.009*out,.004,.002,'100e0e')],
               28,FUR,out,axis,smooth=3)
        for i in range(11):
            t = i/10
            p = muzzle+v(-.007+.04*t,-.029+.009*cos(i*2.4),s*(.064-.008*t))
            q = p+v(.017+.009*sin(2*i),-.01-.007*cos(i),s*(.006+.012*t))
            m.spike(head,'a9947f',p,q,.00084,FUR,5)
        m.loft(head, '352625', [(bit+v(-.036,-.02,.051*s), .004,.004),
                                (muzzle+v(-.023,-.022,.069*s), .005,.005),
                                (muzzle+v(.002,-.046,.058*s), .004,.004),
                                (muzzle+v(.006,-.056,0), .002,.003)], 7, CLOTH, X-Y, Z, smooth=3)
        # A soft prehensile upper lip, a shorter lower lip and the groove
        # between them. The dark commissure turns upwards beneath the bit.
        for sign in SIDES:
            path = [(muzzle+v(x,y+sign*r*.69,s*w),r,.72*r,c)
                    for x,y,w,r,c in ((-.061,.004,.046,.006,'594f4b'),
                    (-.034,-.012,.067,.009,'5e4d44'),(-.014,-.032,.069,.011,'796961'),
                    (.004,-.046,.058,.012,'6b5b54'),(.008,-.055,.031,.011,'544740'),
                    (.007,-.056,.001,.012,'60524c'))]
            m.loft(head,'5c514b',path,16,FUR,X-Y-z,Y,smooth=4)
    if charge:
        # A stitched browband crosses just below the forelock.
        for shade, bias, width in [('553924',0,.014),('c7a466',.011,.0015),('c7a466',-.011,.0015)]:
            rings = []
            for i in range(33):
                a = (i-16)*.104
                p = v(.433+.108*cos(a), .963+.018*cos(a)+bias, .112*sin(a))
                rings.append((p,width,.008 if not bias else .009))
            m.loft(head,shade,rings,12,LEATHER,Z,Y)
        for i in range(25):
            # Lighter, swept forelock above the browband.
            p = v(.401,1.006,.032*sin(2.4*i))
            q = v(.542+.017*cos(i),.959+.022*cos(i*1.7),.079*sin(i*2.4))
            mane_tress(m,head,p,q,v(.009,.027+.01*sin(i),.017*cos(i*2)),.008,2.4*i)
        m.loft(head,trim,[(bit+u*(X-Y),w,r,col) for u,w,r,col in (
               (-.011,.082,.085,trim),(-.009,.083,.086,EDGE),(-.006,.082,.085,BOOT),
               (.009,.082,.085,BELT),(.012,.083,.086,GOLD),(.014,.081,.084,trim))],
               32,METAL,X-Y,Z)
        boss(m,head,v(.535,.988),unit(X+Y),.025,GOLD)
    else:
        # Riveted chamfron, with scooped side openings around the eyes.
        m.loft(head, 'a39d92', [(v(.426, 1.001), .105, .055, trim),
                                (v(.483, .986), .104, .052), (v(.537, .956), .087, .047),
                                (v(.574, .907), .046, .034), (v(.612, .839), .056, .035),
                                (muzzle+v(.032, .073), .065, .038),
                                (muzzle+v(.03, .065), .067, .039, trim)], 24, METAL, X-Y, Z, smooth=3)
        for s in SIDES:
            m.loft(head, STEEL, [(v(.454, .868, .118*s), .015, .009, trim),
                                 (v(.453, .946, .112*s), .04, .016),
                                 (v(.466, 1.011, .089*s), .045, .023, trim)],
                   14, METAL, smooth=3)
            for i in range(5):
                p = v(.55+.024*i, .97-.042*i, s*(.06-.009*sin(i)))
                m.oval(head, trim, p, (.008,.009,.009), 8, METAL)
            # A dished eye opening turns out into a visor above the socket,
            # then tapers into the narrow sloping cheek piece.
            z = s*Z
            margins = []
            for j in range(33):
                a = -.36+3.51*j/32
                q = eye+v(.054*cos(a),.039*sin(a),s*(.113-.019*cos(a)))
                rim = v(.037*cos(a),.047*sin(a),-.023*s)
                margins.append((q,.005,.006,trim))
                for u,col in ((0,trim),(.09,PALE),(.17,STEEL),(.43,'aea99f'),(.91,STEEL),(1,DARK)):
                    p = q+rim*u+.006*sin(3.14*u)*z
                    m.point(head,p,col,METAL)
                if j:
                    strip(m,6,s)
            m.loft(head,trim,margins,12,METAL,-X,Y)
            m.loft(head,STEEL,[(v(.414,.868,s*.137),.023,.008,trim),
                   (v(.418,.895,s*.143),.046,.01),
                   (v(.421,.932,s*.133),.046,.012),
                   (v(.431,.983,s*.119),.053,.009,trim)],24,METAL,Y,X,smooth=4)
            boss(m,head,v(.425,.936,.147*s),z,.011,trim)
        m.loft(head,STEEL,[(v(.454,1.046),.004,.003,trim),
               (v(.524,1.015),.008,.009,PALE),(v(.594,.938),.007,.009),
               (v(.639,.853),.006,.006),(v(.667,.815),.003,.003,trim)],
               10,METAL,X-Y,Z,smooth=5)
    def profile(p):
        x,y,z = p
        # A long narrow bridge above the mobile lips, with the ears upright.
        t = min(1,max(0,(.91-y)/.23))
        return v(x-.026*t,y-.029*t+.029*max(0,(y-1.024)/.064),z*(.942-.085*t))+lift
    for i in range(start,len(m.xyz)):
        m.xyz[i] = profile(m.xyz[i])
    return head, profile(bit)



def helmet(m, helm, throat, plate, trim, charge):
    # A flat-topped great helm and a swept sallet share cheek and brow profiles.
    # Pinch the visor towards the nose, leaving the narrow ocular recessed.
    m.loft(helm,DARK,[(throat-.046*Y,.079,.077),(throat,.067,.067),
                        (throat+v(.014,.028),.064,.061),
                        (throat+v(.016,.116),.053,.052)],28,MAIL,smooth=3)
    origin = throat+.014*X
    crown = [(0, .002, .078, .071, DARK), (.009, .004, .08, .072, trim),
             (.015, .006, .081, .073, plate), (.038, .009, .082, .073, plate),
             (.065, .011, .084, .074, plate), (.073, .012, .086, .074, trim),
             (.076, .012, .086, .074, EDGE if charge else STEEL),
             (.077, .012, .076, .071, SHADOW), (.091, .012, .076, .071, SHADOW),
             (.092, .011, .087, .074, DARK), (.095, .011, .089, .075, trim),
             (.101, .01, .088, .075, trim), (.104, .01, .085, .074, plate)]
    if charge:
        crown += [(.116, .008, .084, .073, plate), (.134, .004, .079, .07, plate),
                  (.153, .001, .067, .062, plate), (.166, 0, .052, .049, plate),
                  (.177, 0, .033, .031, trim), (.181, 0, .012, .01, trim)]
    else:
        crown += [(.139, .008, .081, .071, plate), (.161, .007, .079, .069, plate),
                  (.164, .006, .081, .071, trim), (.169, .006, .081, .071, trim),
                  (.171, .005, .075, .065, PALE)]
    start = len(m.xyz)
    n = 80
    for j, (h, offset, rx, rz, colour) in enumerate(crown):
        for i in range(n):
            angle = tau*i/n
            front = max(0., cos(angle))
            ridge = front**7 * max(0,1-abs(h-.081)*10)
            nape = max(0,-cos(angle))**3
            shade = colour
            if .077 <= h <= .092 and front < .42:
                shade = plate
                rx0, rz0 = .085, .074
            else:
                rx0, rz0 = rx, rz
            chin = max(0, .043-h)*.32
            p = origin+v(offset+rx0*cos(angle)+.013*ridge-.009*nape,
                         h-front**2*(chin+.009)-.014*nape*max(0,1-h/.079),-rz0*sin(angle))
            m.point(helm, p, shade, METAL)
        if j:
            m.join(start+n*(j-1), n)
    top = len(m.xyz)-n
    for j in range(1, n-1):
        m.tris.extend([(start, start+j+1, start+j), (top, top+j, top+j+1)])
    m.loft(helm, trim, [(origin+v(.086, -.011), .003, .005),
                        (origin+v(.101, .035), .006, .006), (origin+v(.11,.069), .004,.006),
                        (origin+v(.11, .089), .005,.005), (origin+v(.098, .103), .003,.004)],
           9, METAL, Y, Z, smooth=3)
    for s in SIDES:
        z = s*Z
        hinge = origin+v(.005,.092,.075*s)
        boss(m,helm,hinge,z,.014,trim)
        annulus(m,helm,hinge+.001*z,X,Y,.017,.017,.0021,trim,26)
        m.tube(helm,SHADOW,hinge+.006*z-.006*X,hinge+.006*z+.006*X,.0012,n=7)
        # Rear flange turns down beneath the rim of the helm. Leave a
        # channel between the visor and skirt for the pivoting eye slit.
        for i in range(39):
            a = .97+(3.14159265-.97)*i/38
            c = cos(a)
            for h,r,col in ((-.008,.079,DARK),(-.006,.082,trim),(-.003,.083,PALE),
                            (.001,.083,trim),(.006,.081,plate),(.028,.079,plate),
                            (.052,.081,plate),(.055,.078,DARK)):
                p = origin+v(.003+r*c-.009*max(0,-c)**3,h-.013*max(0,-c)**3,
                             s*.888*r*sin(a))
                m.point(helm,p,col,METAL)
            if i:
                strip(m,8,s)
        # Rolled edge along the ocular, terminating in the visor hinge.
        for h in (.074,.094):
            rings = []
            for i in range(25):
                a = i*.063
                c = cos(a)
                p = origin+v(.012+.087*c+.013*c**7,h-.009*c*c,.075*sin(a)*s)
                rings.append((p,.0023,.0026,trim if charge else STEEL))
            m.loft(helm,trim,rings,8,METAL,z-X,Y)
        for row in range(2 if charge else 3):
            for i in range(5):
                a = .24+.163*i+.046*row
                p = origin+v(.012+.085*cos(a)+.008*cos(a)**7, .05-.013*row,
                             s*.074*sin(a))
                d = unit(cos(a)*X+sin(a)*z)
                m.loft(helm,SHADOW,[(p-.005*d,.0041,.0046,plate),
                       (p+.002*d,.0044,.0049,plate),(p+.003*d,.0038,.0043,DARK),
                       (p+.0026*d,.0029,.0038,'171416')],14,METAL,d,Y)
        for h in (.014, .102, .154 if not charge else .115):
            for i in range(5):
                a = .38+.55*i
                d = cos(a)*X+sin(a)*z
                p = origin+v(.008+.081*cos(a), h-.008*max(0,cos(a)), .072*sin(a)*s)
                m.tube(helm, trim, p-.005*d, p+.004*d, .0044, .0034, 8, METAL)
    if charge:
        disk = throat+v(-.057, .128)
        m.loft(helm, GOLD, [(disk-.018*X, .079, .079, BRONZE),
                            (disk-.012*X, .098, .098), (disk+.01*X, .098, .098, EDGE),
                            (disk+.017*X, .09, .09, BRONZE),
                            (disk+.028*X, .082, .082), (disk+.047*X, .063, .063, EDGE)],
               36, METAL, X, Y, smooth=2)
        for i in range(15):
            a = -.19+.2514*i
            d = cos(a)*Z+sin(a)*Y
            w = unit(np.cross(X,d))
            r = .181 if i%2 else .158
            m.loft(helm, GOLD, [(disk+.081*d, .019, .01, BRONZE),
                                (disk+.11*d+.004*w, .014,.009),
                                (disk+.72*r*d-.004*w, .01,.007, EDGE),
                                (disk+.88*r*d+.004*w, .006,.005),
                                (disk+r*d-.002*w, .001,.001, EDGE)],
                   6, METAL, d, w, smooth=3)
        for sign in SIDES:
            annulus(m,helm,disk+.016*sign*X,Y,Z,.091,.091,.005,GOLD,52)
            for i in range(21):
                a = tau*i/21
                p = disk+.019*sign*X+.088*(cos(a)*Y+sin(a)*Z)
                boss(m,helm,p,sign*X,.0061,trim)
    else:
        # The coif emerges in short interlocking rows between the upper
        # neck lame and the back of the great helm.
        for j in range(5):
            for i in range(48):
                a = .42+(tau-.84)*(i+.49*(j%2))/48
                out = cos(a)*X+sin(a)*Z
                p = throat+(.081-.002*j)*out-(.034-.006*j)*Y
                u = unit(np.cross(out,Y)+(.52 if j%2 else -.52)*out)
                annulus(m,helm,p,u,Y,.0057,.0049,.00141,
                        '655f58' if i%2 else '918e87',9)


def cape(m, mantle, throat, trim):
    # Pleats radiate from a narrow clasp. The blue lining folds back under
    # the gold selvage and shares the same wind-swept trailing points.
    for s in SIDES:
        def surface(t,u):
            phase = tau*(2.15*u-.49*t)
            fold = .031*sin(phase)+.014*cos(phase*2.15)
            x = -.052-.571*t-.133*t*t*(1-u)+.041*t*sin(phase)
            y = -.051-.061*t-.413*t*u+fold+.047*t*t*sin(5*u)
            z = .114*u+.237*t**.68*u+.04*t*sin(phase*1.3)*u
            return throat+v(x,y,z*s)
        for i in range(65):
            t = i/64
            for j in range(41):
                u = j/40
                p = surface(t,u)
                colour = (trim if j in (4,35,40) or i in (58,64) else
                          '335574' if j < 4 or j > 35 or i > 58 else 'e9dcbf')
                m.point(mantle,p,colour,CLOTH)
            if i:
                strip(m,41,-s)
        for i in range(65):
            t = i/64
            for j in range(7):
                p = surface(t,.74+.16*j/6)
                m.point(mantle,p+.005*s*Z,BLUE,TEAM)
            if i:
                strip(m,7,-s)
        for i in range(19):
            t = .25+.652*i/18
            a,b = surface(t,.929),surface(t+.016,.966)
            m.tube(mantle,trim,a+.003*s*Z,b+.003*s*Z,.0025,.0018,n=7,finish=METAL)


def greaves(m, seat, s, plate, trim):
    knee = seat+v(.143, -.156, .29*s)
    foot = seat+v(.082, -.384, .307*s)
    z = s*Z
    hip = seat+.116*z
    axis = unit(knee-hip)
    m.loft(0,DARK,[(hip,.074,.081),(.52*hip+.48*knee+.024*z,.065,.066),
                    (knee,.048,.045)],18,MAIL,knee-hip,X,smooth=2)
    for i in range(4):
        t = i*.171
        p = hip+t*(knee-hip)+.026*sin(3.14*t)*z
        w = .094-.008*i
        m.loft(0, plate, [(p, w, w, DARK), (p+.014*axis, w+.003, w+.002),
                          (p+.053*axis, w-.004, w-.006),
                          (p+.06*axis, w-.004, w-.005, trim),
                          (p+.065*axis, w-.005, w-.005, trim)],
               19, METAL, axis, X, smooth=2)
    # Protect the exposed outside of the thigh with overlapping tassets.
    # Turn each edge back against the lining and chase a shallow midrib.
    for j in range(4):
        centres = []
        for i in range(31):
            a = -.99+2.18*i/30
            d = cos(a)*z+sin(a)*X
            for dy,r,paint in ((0,.0,DARK),(.009,.004,plate),(.028,.006,plate),
                               (.045,.007,plate),(.051,.008,trim),(.055,.008,PALE),
                               (.058,.004,trim),(.056,-.004,DARK)):
                t = .19+.143*j+dy/.241
                origin = hip+t*(knee-hip)+sin(3.14*t)*.025*z
                p = origin+(.096-.006*j+r+.006*cos(a)**16)*d
                p += (.014*sin(a)-.011*cos(a)**3)*Y
                m.point(0,p,paint,METAL)
                if dy==.028 and i in (3,25):
                    centres.append((p,d))
            if i:
                strip(m,8,s)
        for p,d in centres:
            boss(m,0,p+.002*d,d,.006,trim)
    m.loft(0, plate, [(foot,.046,.039, trim), (foot+.031*Y,.039,.037),
                      (.74*foot+.26*knee,.041,.039), (.49*foot+.51*knee,.053,.049),
                      (.34*foot+.66*knee,.056,.054), (.23*foot+.77*knee,.054,.052,trim),
                      (knee,.048,.048,DARK)], 20, METAL, smooth=3)
    for sgn in SIDES:
        for i in range(2):
            p = knee+sgn*(.031+.025*i)*Y-.012*i*X
            w = .065-.005*i
            m.loft(0, plate, [(p-.019*Y,w,w*.95,trim), (p-.014*Y,w,w*.95),
                              (p+.013*Y,w,w*.94), (p+.017*Y,w*.96,w*.91,DARK)],
                   16, METAL)
    m.loft(0, plate, [(knee-.056*Y,.039,.041,trim), (knee-.031*Y,.064,.058),
                      (knee+.009*X,.071,.064), (knee+.033*Y,.063,.056),
                      (knee+.057*Y,.043,.041,trim)], 20, METAL, smooth=3)
    boss(m,0,knee+.065*z,z,.021,trim)
    annulus(m,0,knee+.061*z,X,Y,.033,.031,.0031,trim,24)
    for i in range(2):
        q = foot+(.21+i*.46)*(knee-foot)
        for j in range(29):
            a = j*tau/28
            d = cos(a)*X-sin(a)*Z
            for y,r,tint in ((-.01,.0,BOOT),(-.009,.003,BELT),
                             (-.005,.004,'835736'),(.006,.004,'684229'),
                             (.009,.003,BELT),(.01,.0,BOOT)):
                m.point(0,q+y*Y+(.041+.014*i+r)*d,tint,LEATHER)
            if j:
                strip(m,6,-1)
        buckle = q+(.047+i*.014)*z-.012*X
        annulus(m,0,buckle,X,Y,.015,.013,.0026,trim,14)
        m.tube(0,trim,buckle-.014*X,buckle+.006*X,.002,n=9,finish=METAL)
    # The poleyn's swept wing guards the tendon behind the knee.
    m.loft(0,plate,[(knee+v(-.116,.016,.045*s),.007,.004,trim),
           (knee+v(-.091,.009,.054*s),.031,.006),
           (knee+v(-.061,.005,.061*s),.027,.007),
           (knee+v(-.025,.002,.066*s),.023,.008,trim),
           (knee+.062*z,.015,.006)],18,METAL,X,Y,smooth=3)
    m.loft(0,plate,[(foot+.039*X,.004,.004,trim),
           (foot+.041*X+.04*Y,.008,.005,STEEL),
           (.52*foot+.48*knee+.054*X,.012,.007,PALE),
           (.32*foot+.68*knee+.055*X,.01,.006),
           (knee-.051*Y+.047*X,.003,.003,trim)],12,METAL,Y,Z,smooth=4)
    # Overlapping sabaton lames, spur, stirrup iron and leathers.
    m.loft(0, BOOT, [(foot-.047*X,.039,.041), (foot,.054,.042),
                      (foot+v(.097,-.015),.031,.043),
                      (foot+v(.128,-.017),.021,.028)], 17, LEATHER, X, Y, smooth=2)
    for i in range(5):
        p = foot+v(.021*i,-.0031*i)
        w = .058-.006*i
        m.loft(0, plate, [(p,w,.052,DARK), (p+.011*X,w,.051), (p+.029*X,w-.003,.049),
                          (p+.032*X,w-.004,.048,trim)], 15, METAL, X, Y)
    m.tube(0,trim,foot-.035*X,foot-.092*X+.006*Y,.011,.006,12,METAL)
    c = foot-.096*X+.006*Y
    m.tube(0,trim,c-.006*Z,c+.006*Z,.01,.01,14,METAL)
    for i in range(8):
        a = i*tau/8
        out = cos(a)*X+sin(a)*Y
        m.spike(0,trim,c+.007*out,c+.018*out,.004,METAL,7)
    for side in SIDES:
        a = foot+v(.057, -.046, side*.061)
        b = foot+v(.031, .056, side*.047)
        m.tube(0, trim, a, b, .009, n=10, finish=METAL)
        m.loft(0, BELT, [(b,.011,.006), (knee+v(-.069,-.041,.056*side),.014,.007),
                         (seat+v(.02,-.054,.224*s),.016,.008)], 9, LEATHER, Y, X, smooth=3)
    m.tube(0, trim, foot+v(.057, -.046, -.065), foot+v(.057, -.046, .065),
           .011, n=10, finish=METAL)


def gauntlet(m, arm, grasp, grip_axis, plate, trim, s):
    z = s*Z
    u = unit(np.cross(grip_axis, Z))
    m.loft(arm, '463a30', [(grasp-.036*grip_axis, .034, .032), (grasp, .043, .039),
                           (grasp+.036*grip_axis, .034, .032)], 14, LEATHER, grip_axis, z, smooth=3)
    for i in range(4):
        p = grasp+(.027-.018*i)*grip_axis
        r = .0104-.00065*abs(i-1)
        shift = (.002-.005*abs(i-1))*u
        path = [p-.035*u+.014*z, p-.022*u+.032*z,
                p+.014*u+.037*z+shift, p+.034*u+.019*z+shift,
                p+.033*u-.012*z+shift, p+.018*u-.027*z]
        for j, (a, b) in enumerate(zip(path,path[1:])):
            # Narrow overlapping finger lames around a dark leather lining.
            m.tube(arm,'3e2e27',a,b,r*.9,n=10,finish=LEATHER)
            m.loft(arm, plate, [(a-.08*(b-a),r*.86,r*.92,DARK),
                                (a+.09*(b-a),r,r*1.12,trim),
                                (a+.19*(b-a),r,r*1.12),
                                (a+.72*(b-a),r*.91,r*1.04),
                                (b,r*.83,r*.89,STEEL)],
                   14, METAL, b-a, grip_axis, smooth=2)
            if j < 4:
                m.oval(arm, plate, b, (.94*r, r, r), 12, METAL)
            if j == 1:
                m.oval(arm, trim, b+.009*z, (.003,.003,.003), 9, METAL)
    p = grasp+.029*grip_axis
    m.loft(arm, plate, [(p-.02*u-.02*z,.014,.014), (p+.012*grip_axis-.035*z,.016,.015),
                        (p+.023*u-.031*z,.013,.012,trim), (p+.031*u-.021*z,.008,.01)],
           10, METAL, u, grip_axis, smooth=3)


def cuirass(m,rider,seat,line,charge,plate,trim):
    """Keep the back straight and raise a pronounced keel over the breastbone."""
    m.loft(rider,DARK,[(seat-.023*Y,.108,.13),(seat+.32*line,.093,.106),
           (seat+.73*line,.11,.134),(seat+line,.09,.13),
           (seat+line+v(.018,.056),.077,.084)],28,MAIL,smooth=3)
    for i in range(3):
        p = seat+(.026+.076*i)*line
        w = .136-.01*i
        m.loft(rider,plate,[(p-.011*Y,w,w+.014,DARK),(p-.008*Y,w+.003,w+.015,trim),
               (p-.003*Y,w+.002,w+.015),(p+.02*Y,w-.009,w+.009),
               (p+.036*Y,w-.019,w-.006)],38,METAL,smooth=2)
    profile = ((.319,.094,.114,DARK),(.344,.104,.119,trim),(.36,.105,.118,plate),
               (.421,.099,.113,plate),(.438,.104,.12,trim),(.454,.108,.123,PALE),
               (.47,.102,.119,DARK),(.49,.117,.13,trim),(.507,.118,.133,plate),
               (.59,.127,.14,plate),(.68,.135,.145,plate),(.76,.137,.148,plate),
               (.82,.131,.149,plate),(.89,.123,.147,plate),(.95,.11,.142,plate),
               (1,.093,.13,plate),(1.04,.086,.107,trim),(1.06,.08,.096,DARK))
    start = len(m.xyz)
    n = 96
    for j,(t,rx,rz,colour) in enumerate(profile):
        for i in range(n):
            a = tau*i/n
            c = cos(a)
            front = max(0,c)
            rise = min(1,max(0,(t-.35)*4))*min(1,max(0,(1.08-t)*6))
            y = .023*front**4*max(0,1-abs(t-.46)*7)
            y -= .012*max(0,t-.84)*5*front**2
            r = rx*(1-.16*max(0,-c))
            x = r*c+rise*(.013*front**16+.006*front**64)
            if charge:
                x += rise*.002*cos(20*a)*front**2
            shade = trim if i == 0 and charge else colour
            m.point(rider,seat+t*line+v(x,y,-rz*sin(a)),shade,METAL)
        if j:
            m.join(start+n*(j-1),n)
    last = len(m.xyz)-n
    for j in range(1,n-1):
        m.tris.extend([(start,start+j+1,start+j),(last,last+j,last+j+1)])
    for s in SIDES:
        for i in range(4):
            a = .44+.61*i
            p = seat+.28*line+v(.109*cos(a),0,s*.12*sin(a))
            boss(m,rider,p,cos(a)*X+s*sin(a)*Z,.008,trim)
        for i in range(2):
            t = .16+.079*i
            p = seat+t*line+v(.074,-.005,.111*s)
            boss(m,rider,p,unit(X+s*Z),.006,trim)
    annulus(m,rider,seat+.287*line+.115*X,Z,Y,.025,.019,.004,trim,16)
    m.tube(rider,trim,seat+.287*line+v(.117,0,-.026),seat+.287*line+v(.117,0,.012),
           .0028,n=9,finish=METAL)


def pauldron(m,arm,hinge,elbow,plate,trim,s,charge):
    """Overlapping spaulders, swept down at the back over the upper arm."""
    for i in range(5):
        p = hinge+(.55-.137*i)*(elbow-hinge)
        w = .061+.007*i
        rings = [(-.019,1,DARK),(-.016,1.02,trim),(-.013,1.024,EDGE if charge else PALE),
                 (-.009,1.015,trim),(-.006,1,plate),(.008,.96,plate)]
        if i == 4:
            rings += [(.023,.912,plate),(.041,.81,plate),(.058,.593,plate),
                      (.069,.354,plate),(.073,.131,plate)]
        else:
            rings.append((.023,.77,plate))
        n = 44
        start = len(m.xyz)
        for j,(y,r,c) in enumerate(rings):
            for k in range(n):
                a = k*tau/n
                sweep = max(0,1-max(0,y)/.072)
                back = max(0,-cos(a))
                x = w*r*cos(a)*(1+.12*back)
                h = y+sweep*(.009*cos(a)-.013*back**3+.013*s*sin(a))
                z = -.978*w*r*sin(a)
                m.point(arm,p+v(x,h,z),c,METAL)
            if j:
                m.join(start+n*(j-1),n)
        last = len(m.xyz)-n
        for j in range(1,n-1):
            m.tris.extend([(start,start+j+1,start+j),(last,last+j,last+j+1)])
        for side in SIDES:
            q = p+v(side*w*.618,-.013+.006*side,s*w*.799)
            boss(m,arm,q,unit(side*.61*X+s*Z),.0058,trim)
    if charge:
        boss(m,arm,hinge+v(.003,.012,.09*s),s*Z,.023,GOLD)


def knight(m, rider, helm, seat, shoulder, throat, charge, plate, trim, bridle, bit):
    line = shoulder-seat
    plate = 'c8c8c3' if charge else 'bcbaba'
    trim = 'd8a552' if charge else 'b5aba1'
    cuirass(m,rider,seat,line,charge,plate,trim)
    m.loft(rider, BELT, [(seat+.24*line, .108,.121,BOOT), (seat+.25*line,.109,.123),
                         (seat+.317*line,.106,.12), (seat+.328*line,.105,.119,BOOT)], 26, LEATHER)
    for i in range(3):
        p = throat-(.018+.016*i)*Y-.006*i*X
        r = .092+.009*i
        m.loft(rider, plate, [(p-.007*Y,r,r,trim), (p,r,r), (p+.018*Y,r-.015,r-.013,DARK)],
               27, METAL)
    for s in SIDES:
        for i in range(6):
            a = .22+.169*i
            p = seat+.515*line+v(.116*cos(a), .012*sin(a), .132*s*sin(a))
            m.oval(rider, trim, p, (.005,.005,.005), 7, METAL)
    if charge:
        mantle = m.bone('Mantle', rider, throat, label='cape')
        cape(m, mantle, throat, trim)
    start = len(m.xyz)
    helmet(m, helm, throat, plate, trim, charge)
    for i in range(start,len(m.xyz)):
        x,y,z = m.xyz[i]-throat
        m.xyz[i] = throat+v(.856*x+.071*y,.902*y,.915*z)
    for s in SIDES:
        greaves(m, seat, s, plate, trim)
        hinge = shoulder+.134*s*Z
        elbow = hinge+v(-.081 if charge and s == 1 else -.006, -.151, s*.052)
        grasp = elbow+v(.15, .023 if charge else .057, .045*s if s==1 else .131)
        arm = m.bone('Arm', rider, hinge, s) if s == 1 else rider
        m.tube(arm, DARK, hinge, elbow, .058, .046, 17, MAIL)
        pauldron(m,arm,hinge,elbow,plate,trim,s,charge)
        boss(m, arm, hinge+v(.073, -.018, .046*s), unit(X+.65*s*Z), .023, trim)
        m.loft(arm, plate, [(elbow-.054*Y,.034,.031,trim), (elbow-.025*Y,.062,.054),
                             (elbow,.067,.057), (elbow+.041*Y,.059,.055,trim),
                             (elbow+.057*Y,.044,.042)], 18, METAL, smooth=3)
        boss(m, arm, elbow+.057*s*Z, s*Z, .02, trim)
        delta = grasp-elbow
        for t, w in ((.1,.059), (.29,.055), (.48,.049), (.67,.046)):
            p = elbow+t*delta
            m.loft(arm, plate, [(p,w,w,DARK), (p+.04*delta,w,w,trim),
                                (p+.07*delta,w-.001,w-.001), (p+.26*delta,w-.007,w-.006)],
                   18, METAL, delta, Y, smooth=2)
        angle = -.136 if charge and s == 1 else 1.516
        axis = cos(angle)*X+sin(angle)*Y
        gauntlet(m, arm, grasp, axis, plate, trim, s)
        if s == 1:
            lance(m, arm, grasp, axis, charge, trim)
        else:
            for z in SIDES:
                end = bit+.094*z*Z
                rings = []
                for i in range(25):
                    t = i/24
                    sag = v(0, -.076, .168*z)*(4*t*(1-t))
                    p = (1-t)*grasp+t*end+sag
                    rings.append((p,.009,.005,'583825',blend(arm,bridle,t)))
                m.loft(arm, '583825', rings, 7, LEATHER, end-grasp, Y)


def lance(m, arm, grip, axis, charge, trim):
    joint = m.bone('Couch' if charge else 'Joust', arm, grip)
    reach = 1.553 if charge else 1.191
    rear = -.573 if charge else -.832
    butt = grip+rear*axis
    tip = grip+reach*axis
    m.loft(joint,'885a39',[(butt,.022,.022),(grip-.24*axis,.022,.022),
                           (grip-.13*axis,.021,.021),(grip,.018,.018),
                           (grip+.13*axis,.023,.023),(grip+.61*axis,.019,.019),
                           (tip,.012,.012)],28,TIMBER,axis,Z,smooth=3)
    m.loft(joint, trim, [(butt-.071*axis,.003,.003,STEEL), (butt-.029*axis,.023,.023),
                         (butt-.011*axis,.031,.031,PALE), (butt,.031,.031),
                         (butt+.014*axis,.029,.029,DARK), (butt+.077*axis,.025,.025),
                         (butt+.082*axis,.03,.03), (butt+.093*axis,.029,.029)],
           18, METAL, axis, Z, smooth=2)
    m.loft(joint, trim, [(tip-.097*axis,.021,.021), (tip-.091*axis,.024,.024),
                         (tip-.083*axis,.023,.023,DARK), (tip-.016*axis,.019,.019,STEEL),
                         (tip-.004*axis,.023,.023), (tip,.022,.022)],
           19, METAL, axis, Z, smooth=2)
    # Lenticular spearhead with a raised medial rib, fullers and ground edges.
    w = unit(np.cross(Z,axis))
    for j,(h,r) in enumerate(((0,.014),(.009,.015),(.019,.024),(.028,.03),
                              (.053,.034),(.076,.033),(.107,.029),(.135,.023),
                              (.166,.015),(.193,.007),(.212,.0009))):
        for face in SIDES:
            for u,depth,colour in ((-1,0,PALE),(-.965,.04,'e8eaf2'),(-.83,.11,STEEL),
                                    (-.74,.139,'c0c5d0'),(-.33,.183,'66707e'),
                                    (-.23,.191,DARK),(-.17,.23,STEEL),(-.08,.41,PALE),
                                    (0,.48,'d7dbe0'),(.08,.41,STEEL),(.17,.23,STEEL),
                                    (.23,.191,DARK),(.33,.183,'66707e'),(.74,.139,'c0c5d0'),
                                    (.83,.11,STEEL),(.965,.04,'e8eaf2')):
                p = tip+axis*h+(u*w+depth*Z)*r*face
                m.point(joint, p, colour, METAL)
        if j:
            m.join(len(m.xyz)-64,32)
    m.spike(joint, PALE, tip+.207*axis, tip+.216*axis, .0017, METAL, 8)
    for t,r in ((-.122,.021),(-.059,.02),(.062,.021),(.19,.023)):
        q = grip+t*axis
        m.loft(joint,trim,[(q-.005*axis,r,r,DARK),(q-.003*axis,r+.002,r+.002),
               (q+.003*axis,r+.002,r+.002,PALE),(q+.005*axis,r,r,DARK)],
               24,METAL,axis,Z)
    for s in SIDES:
        p = tip-.051*axis+s*.022*Z
        boss(m,joint,p,s*Z,.0057,trim)
    if charge:
        # A bronze sleeve, a small flared hand stop and chased ferrules.
        m.loft(joint,trim,[(grip+h*axis,r,r,c) for h,r,c in (
               (.047,.025,BRONZE),(.057,.041,GOLD),(.061,.043,EDGE),
               (.067,.042,trim),(.073,.037,BRONZE),(.093,.031,trim),
               (.113,.026,GOLD),(.123,.025,BRONZE),(.124,.024,BOOT))],
               28,METAL,axis,Z,smooth=3)
        for i in range(9):
            p = grip+axis*(.137+.031*i)
            m.loft(joint,trim,[(p,.026,.026,BOOT),(p+.003*axis,.027,.027,trim),
                   (p+.007*axis,.027,.027,GOLD),(p+.009*axis,.026,.026,BRONZE)],
                   24,METAL,axis,Z)
        for i in range(8):
            a = tau*i/8
            d = cos(a)*Z+sin(a)*w
            m.loft(joint,trim,[(butt+.026*d,.004,.004,BRONZE),
                   (butt+.048*axis+.026*d,.005,.004,EDGE),
                   (butt+.091*axis+.027*d,.004,.004),
                   (butt+.169*axis+.021*d,.001,.001,BRONZE)],
                   8,METAL,axis,d,smooth=3)
    else:
        pos = tip-.044*axis
        flag = m.bone('Pennon', joint, pos)
        for i in range(33):
            t = i/32
            for j in range(9):
                h = j/8
                p = pos+v(-.293*t+.087*t**4*sin(3.14*h),
                          -.092*t-.086*h+.022*t*sin(8*t),
                          .025*sin(10*t+h))
                m.point(flag, p, BLUE, TEAM)
            if i:
                strip(m,9,-1)
