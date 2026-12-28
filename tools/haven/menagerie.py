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


def sunburst(m, bone, p, d, r):
    # Slightly serpentine rays surrounding a repoussé central boss.
    for i in range(12):
        a = tau*i/12
        u = cos(a)*Y + sin(a)*np.cross(d, Y)
        w = np.cross(d, u)
        m.loft(bone, GOLD, [(p+.24*r*u, .095*r, .07*r, BRONZE),
                              (p+r*(.46*u+.03*w), .068*r, .067*r, EDGE),
                              (p+r*(.65*u-.03*w), .048*r, .038*r),
                              (p+r*(.82*u+.024*w), .031*r, .026*r),
                              (p+r*(u-.019*w), .005*r, .004*r, EDGE)], 4, METAL, u, w)
    boss(m, bone, p+.032*r*d, d, .375*r)


def gorget(m):
    # The hammered collar sweeps to a point on the sternum. Gold nailheads follow
    # its upper and lower edges, while the cloth pleats fan out beneath.
    for s in SIDES:
        nails = []
        for i in range(37):
            t = i/36
            a = 2.11*t
            d = cos(a)*X + s*sin(a)*Z
            drop = .129*(1-t)**3
            wave = .014*sin(31*t)+.006*sin(54*t)
            for h, shade in ((0, GOLD), (.023, GOLD), (.036, '1b304c'), (.163, '294775'),
                             (.18, GOLD), (.202, GOLD), (.211, IVORY), (.4, IVORY),
                             (.61, 'ebdec5'), (.86, LINEN), (1, LINEN)):
                p = v(.23, .343+.209*h-drop+.39*wave*(1-h))
                m.point(0, p+d*(.262-.024*h+(1-h)*wave), shade, CLOTH)
            for h, r, shade in ((0, .261, BRONZE), (.006, .266, EDGE), (.014, .265, GOLD),
                                (.019, .255, BRONZE), (.025, .253, '1e344c'), (.072, .243, '31557e'),
                                (.119, .231, '1f3a5f'), (.124, .235, BRONZE), (.128, .239, GOLD),
                                (.136, .239, EDGE), (.14, .233, BRONZE)):
                m.point(0, v(.23, .523+h-drop)+r*d, shade, METAL)
            if i:
                strip(m, 22, s, gap=11)
            if i % 2 == 1:
                for h, radius in ((.035, .253), (.11, .234)):
                    p = v(.23, .523+h-drop)+radius*d
                    nails.append((p, d))
        for p, d in nails:
            m.spike(0, GOLD, p, p+.009*d, .006, METAL, 6)
        m.vane(0, v(.2, .53, .244*s), v(.16, .338, .268*s), .052, s*Z, BLUE, BLUE, TEAM)
    m.tube(0, BRONZE, v(.445, .49), v(.505, .49), .076, .049, 14, METAL)
    sunburst(m, 0, v(.503, .49), X, .112)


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
               ('433425','544638','806b58','927861','b79d80'),
               ('524234','765f51','927e6d','b19b83','d9ba94'))
    for row in range(5 if royal else 9):
        x,y,r = stations[row]
        x2,y2,r2 = stations[row+2]
        count = round(220*r)
        bone = neck if row < 3 else blend(0, neck, .58) if row < 5 else 0
        for i in range(count):
            a = tau*(i+.47*row)/count
            d = cos(a)*X+sin(a)*Z
            tangent = -sin(a)*X+cos(a)*Z
            t = 2.8*i+row
            p = v(x,y)+r*d
            q = v(x2, y2+.011*cos(2*t))+(r2+.012+.005*sin(t))*d
            q += (.047*sin(a)+.008*cos(t))*tangent
            if royal and row >= 3 and cos(a) > -.4:
                q += (.048-.04*max(0,cos(a))**5)*Y
            feather(m,bone,p,q,.022+.003*sin(t),d,.015*d,palette[int(cos(a)+.37*sin(t) > .3)],True)


def raptor_profile(m, neck):
    # The keel projects in front of the neck. The occiput tucks back and
    # rises above the shoulders. Keep both mandibles on the same fit.
    for i, (bone, *_) in enumerate(m.bones):
        if bone < neck:
            continue
        x,y,z = m.xyz[i]
        t = min(1., max(0., (y-.60)/.224)) if bone == neck else 1.
        tip = max(0.,x-.415)
        m.xyz[i] = v(x+t*(-.042-.076*(x-.3)-.19*tip),
                     y+t*(.073-.157*(y-.88)-.13*tip), z*(1-.18*t))


def eye_socket(m, bone, p, s, plumage, bird):
    """Recessed orbit with a convex cornea and a tilted, partially hooded opening."""
    start = len(m.xyz)
    out = unit(s*Z+(.48 if bird else .22)*X)
    forward = s*np.cross(Y, out)
    up = unit(Y-(.33 if bird else .12)*forward)
    along = s*np.cross(up, out)
    iris = 'ca8728' if bird else '664229'
    m.loft(bone, '392621', [(p-.011*out,.032,.024), (p,.027,.019,'241610'),
                             (p+.004*out,.022,.015,'120d0b'), (p+.007*out,.015,.013),
                             (p+.008*out,.013,.012,iris), (p+.009*out,.011,.011,iris),
                             (p+.010*out,.008,.007 if bird else .004,'140f0f'),
                             (p+.011*out,.003,.003,'100c0c')], 26, CLOTH, out, along)
    m.oval(bone, 'fff7d6', p+.011*out+.003*along+.004*up, (.002,.002,.0016), 8)
    for sign in SIDES:
        rim = []
        socket = []
        top = sign > 0
        h = (.006 if bird else .011) if top else -.012
        for i in range(17):
            t = i/16
            a = sin(t*tau/2)
            q = p+(.059*t-.031)*along+a*h*up+(.021*a-.012)*out
            r = .001+.003*a
            rim.append((q,r,r,'271b16'))
            depth = (.014 if top else .008)*a+.003
            socket.append((q+sign*up*depth-.002*out,depth,depth*1.12,
                           plumage if top else '776454'))
        m.loft(bone, SHADOW, rim, 8, CLOTH, along, up)
        m.loft(bone, plumage, socket, 14, FUR, along, up)
    if not bird:
        for i in range(start,len(m.xyz)):
            m.xyz[i] = p+(m.xyz[i]-p)*v(.88,.77,.96)


def eagle(m, head, jaw, royal, down, quill):
    m.loft(head, quill, [(v(.14, .884), .055, .074, down), (v(.219, .884), .116, .117),
                         (v(.304, .891), .117, .132), (v(.377, .898), .093, .109),
                         (v(.414, .892), .081, .085), (v(.451, .881), .045, .048)],
           28, FUR, X, Y, smooth=4)
    # The tomial edge runs level up to the hook. A separate jaw carries the tongue.
    horn = 'dfa248' if royal else 'bf8133'
    m.loft(head, horn, [(v(.398, .876), .067, .055, BRONZE),
                         (v(.428, .891), .058, .042), (v(.456, .89), .05, .039, GOLD),
                         (v(.486, .885), .042, .033, horn), (v(.51, .88), .033, .031, '936337'),
                         (v(.531, .865), .026, .029, '5d4230'), (v(.541, .843), .019, .021, '453329'),
                         (v(.541, .824), .012, .012, '312622'), (v(.531, .8), .002, .002, SHADOW)],
           24, CLOTH, X-.43*Y, Z, smooth=4)
    m.loft(jaw, BRONZE, [(v(.36, .827), .051, .067, down), (v(.415, .811), .031, .056),
                          (v(.455, .786), .022, .041, horn), (v(.487, .775), .013, .023),
                          (v(.502, .782), .005, .006, SHADOW)], 20, CLOTH, X-.42*Y, Y, smooth=3)
    m.loft(jaw, '602323', [(v(.392, .847), .031, .055), (v(.437, .814), .022, .043),
                            (v(.465, .803), .015, .024, 'bb6251'),
                            (v(.479, .807), .005, .012, 'd67862')], 10, CLOTH, X-.43*Y, Y)
    # Taper the crest into the nape, filling the gap between the cheek fans.
    colours = ('554130', down, quill, 'f6ddb4' if royal else 'b09678', quill)
    for row in range(3):
        for i in range(-5, 6):
            t = (i+.23*row)/5
            p = v(.427-.046*row,.922+.034*row-.044*t*t,.074*t)
            q = v(.25-.054*row+.025*cos(4*i),1.01+.024*row-.053*t*t+.01*sin(4*i),.121*t)
            feather(m,head,p,q,.019,Y+t*Z,v(0,.026,.008*t),colours,True)
    for s in SIDES:
        z = s*Z
        eye_socket(m,head,v(.387,.908,s*.109),s,quill,True)
        m.oval(head, '94632d', v(.46, .901, .046*s), (.013, .008, .005), 10)
        m.oval(head, SHADOW, v(.46, .901, .05*s), (.009, .004, .003), 10)
        m.loft(head, horn, [(v(.398, .859, .062*s), .004, .005),
                             (v(.43, .868, .058*s), .007, .006, GOLD),
                             (v(.47, .863, .044*s), .005, .005),
                             (v(.514, .848, .029*s), .003, .002, '825a33')], 10, CLOTH, X, Y, smooth=3)
        # Directional crown, cheek fans and a heavy brow swept toward the nape.
        for row in range(3):
            for i in range(14):
                p = v(.37-.052*row, .976-.013*i, s*(.076+.008*i-.00052*i*i))
                q = v(.232-.057*row+.028*cos(i*2.7+row), 1.036-.022*i+.02*sin(2.5*i+row),
                      s*(.074+.014*i-.00073*i*i+.009*row))
                feather(m, head, p, q, .017, z+.39*Y, v(0, -.006, .024*s), colours, True)
        for i in range(4):
            feather(m, head, v(.444-.008*i, .902+.01*i, .074*s),
                    v(.259-.031*i, .987+.012*i, (.121-.009*i)*s), .014, z,
                    v(0, -.004, .039*s), colours, True)
        for i in range(6):
            feather(m, head, v(.434, .878-.005*i, .066*s),
                    v(.277-.014*i, .914-.023*i, .143*s), .015, z,
                    v(0, -.019, .025*s), colours, True)


def haunch(m, thigh, shank, foot, hip, hock, ankle, coat):
    m.loft(thigh, coat, [(hock-.018*Y, .032, .027, '8e5732', blend(thigh, shank, .7)),
                         (hock+.019*Y, .051, .043), (.66*hock+.34*hip+.022*X, .059, .048),
                         (.52*hock+.48*hip+.048*X, .077, .061), (hip+v(.05, -.13), .112, .084),
                         (hip+v(.027, -.065), .131, .103), (hip, .139, .114),
                         (hip+.071*Y, .113, .102), (hip+.109*Y, .07, .069)], 24, FUR)
    m.loft(shank, coat, [(ankle-.018*Y, .045, .044, coat), (ankle+.023*Y, .039, .035),
                         (.47*hock+.53*ankle, .034, .032), (hock+.017*Y, .045, .036)],
           18, FUR, smooth=4)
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


def talon(m, arm, hand, root, wrist, palm, lifted, down, quill):
    m.loft(arm, down, [(wrist, .049, .043), (.68*wrist+.32*root, .086, .078),
                       (root-.046*Y, .118, .097), (root+.083*Y, .062, .069)], 13, FUR)
    for row in range(4):
        for i in range(21):
            a = tau*(i+.48*row)/21
            d = cos(a)*X+sin(a)*Z
            p = root+(.105-.012*row)*d+.195*row*(wrist-root)
            q = wrist+(.094-.014*row)*d+(.51-.18*row)*(root-wrist)-.012*sin(i*2.7)*Y
            feather(m, arm, p, q, .021-.002*row, d, .011*d, ('50372b', down, down, quill, quill), True)
    delta = palm-wrist
    m.tube(hand, '986333', wrist+.014*Y, palm, .033, .034, 16)
    if m.name == 'griffin':
        m.tube(hand, BLUE, wrist, wrist+.199*delta, .045, .043, 10, TEAM)
    for j in range(11):
        t = .19+j*.063
        p = wrist+t*delta
        r = .034+.005*cos(t*tau)
        m.loft(hand, 'cf9247', [(p, r, r, '916033'), (p+.02*delta, r+.004, r+.005),
                                 (p+.061*delta, r+.003, r+.002, 'c99a4b')], 14, CLOTH, delta, Z)
    m.oval(hand, 'b17b3d', palm, (.059, .054, .061), 10)
    for i in (-1, 0, 1, 2):
        if i == 2:
            end = palm+(v(-.073, -.016) if lifted else v(-.071, -.018))
            tip = end+v(-.046, .051 if lifted else -.033)
            arc = .018*Y-.017*X
        elif lifted:
            end = palm+v(-.023-.013*abs(i), .104-.023*abs(i), .065*i)
            tip, arc = end+v(-.08, -.048, -.02*i), v(-.014, .043)
        else:
            end = palm+v(.111-.023*abs(i), -.021, .076*i)
            tip, arc = end+v(.054, -.031, .014*i), v(.016, .023)
        rings = []
        for j in range(4):
            p = palm+(end-palm)*j*.25+.016*sin(j*.785)*(X if lifted else Y)
            r = .031-.002*j
            rings.extend([(p, r*.87, r*.87, '865327'),
                          (p+.12*(end-palm), r, r, 'df9b47')])
        m.loft(hand, GOLD, rings+[(end, .021, .021)], 7, CLOTH, end-palm, Z)
        m.loft(hand, '49392b', [(end-.08*(tip-end), .024, .023, SHADOW),
                                (end, .023, .024, '866648'), (end+.28*(tip-end)+.79*arc, .019, .018),
                                (.5*(end+tip)+arc, .015, .015), (tip-.21*(tip-end)+.67*arc, .009, .009),
                                (tip, .001, .001, '161616')], 8, CLOTH, tip-end, Z)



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
    m.loft(shank, coat, [(knee-.11*lower, .027, .03), (knee, .039, .048),
                         (knee+.16*lower, .031, .036), (knee+.44*lower, .025, .029),
                         (knee+.71*lower, .024, .027), (ankle-.13*lower, .032, .036),
                         (ankle, .038, .041), (ankle+.47*(base-ankle), .035, .033)],
           17, FUR, lower, Z, smooth=3)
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


def barding(m, charge, train):
    # Evaluate embroidery, tack and cloth on the same curved, skinned surface.
    cloth = 'f7edd6' if charge else '9b938a'
    trim = GOLD if charge else '715741'
    for s in SIDES:
        z = s*Z

        def panel(t, h):
            wave = sin(4*tau*t+1.23*h) + .43*cos(7*tau*t+1.8*h)
            hem = .322-.114*t-.051*cos(1.33*tau*t)+.011*wave
            if charge:
                hem += .115*t**5+.05*wave*t+.039*cos(3.24*tau*t)
            else:
                hem += .007*sin(23*tau*t)
            x = .32-.79*t-(.33 if charge else .032)*t**2*(1-h)
            width = (.205+.036*cos(1.49*tau*t)+.026*(1-h)
                     +(.038 if charge else .016)*wave*(1-h)**1.37)*(1-h**13)
            p = v(x, hem*(1-h)+(.671-.031*sin(t*4.8))*h, s*width)
            return p, blend(0, train, max(0, (t-.67)*3)*(1-h))

        border = ((0, trim), (.007, EDGE), (.015, GOLD), (.021, '284b65'), (.057, '346b8f'),
                  (.107, '376883'), (.116, '254864'), (.123, GOLD), (.132, EDGE), (.136, cloth))
        if not charge:
            border = ((0, trim), (.013, 'b18f6d'), (.027, '67523c'), (.042, cloth), (.11, cloth))
        for j in range(97):
            t = j/96
            for h, shade in border:
                p, bone = panel(t, h)
                m.point(bone, p, shade, CLOTH if charge else MAIL)
            for k in range(1, 21):
                h = .136+.864*k/20
                p, bone = panel(t, h)
                m.point(bone, p, cloth, CLOTH if charge else MAIL)
            if j:
                strip(m, 20+len(border), s)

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
            boss(m, bone, p+.012*z, z, .052)
        else:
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
        strap = [v(.048, .672, .213*s), v(.16, .578, .251*s), v(.244, .55, .253*s),
                 v(.305, .53, .259*s), v(.383, .504, .156*s), v(.414, .491, .07*s), v(.423, .488)]
        for i, (a, b) in enumerate(zip(strap, strap[1:])):
            d = unit(np.cross(b-a, Y)*s)
            r = .031 if charge else .019
            m.loft(0, '315a72' if charge else '614530',
                   [(a, r, .012), (b, r, .012)], 10, LEATHER, b-a, Y)
            for h in SIDES:
                m.tube(0, trim, a+.87*r*h*Y, b+.87*r*h*Y, .004, n=7, finish=METAL)
            if i:
                boss(m, 0, a+.014*d, d, r*1.12, GOLD if charge else 'b69a73')
    m.loft(0, BOOT, [(v(-.062, .61), .235, .204), (v(-.071, .698), .204, .163, BELT),
                     (v(-.071, .731), .153, .123)], 24, LEATHER, smooth=3)
    m.loft(0, cloth, [(v(.222, .295), .16, .186, trim), (v(.222, .312), .16, .186),
                      (v(.222, .488), .179, .202), (v(.204, .637), .141, .155)],
           28, CLOTH if charge else MAIL, folds=.047, smooth=3)
    boss(m, 0, v(.431, .491), X, .046, trim)


def horse(m, neck, charge, coat, mane, trim):
    hide = 'f1ebd8' if charge else '9b9085'
    crest = len(m.xyz)
    m.loft(neck, hide if charge else '938a7f',
           [(v(.212, .513), .128, .145), (v(.237, .644), .184, .155),
            (v(.253, .738), .169, .139), (v(.281, .831), .148, .119),
            (v(.338, .922), .134, .106), (v(.396,.972),.116,.098),
            (v(.436, .998), .067, .046)],
           26, FUR if charge else MAIL, smooth=4)
    if charge:
        for i in range(73):
            t = i/73
            a = i*2.4
            p = v(.393-.24*t, .99-.263*t, .05*sin(a))
            q = p+v(-.201+.052*sin(3*a), -.047-.073*cos(a)-.091*t, .114*sin(a))
            flick = v(0, .024*sin(a), .017*cos(a))
            locks(m, neck, [p, .75*p+.25*q+.045*Y, .46*(q-p)+p+.042*Y+flick,
                            .33*p+.67*q+.016*Y, .11*p+.89*q-flick, q], .014,
                  mane, 'fff7e2', q-p, Z)
        for s in SIDES:
            m.loft(neck, coat, [(v(.208,.594,s*.11), .081,.045),
                                (v(.278,.685,s*.119), .069,.039),
                                (v(.345,.79,s*.086), .053,.035),
                                (v(.401,.861,s*.068), .032,.019)],
                   21,FUR,X+Y,X,smooth=4)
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
                        (muzzle, .074, .076, '7b6e68'),
                        (muzzle+v(.025, -.035), .063, .049, '594d4b'),
                        (muzzle+v(.029, -.045), .041, .034, '493f3b')],
           26, FUR, X-Y, Z, smooth=3)
    m.loft(head, coat, [(v(.411, .841), .087, .054), (v(.448, .815), .084, .059),
                        (bit-.056*X, .053, .041), (muzzle-.043*X, .061, .044, '716458'),
                        (muzzle+v(-.021, -.048), .047, .026, '473d38')], 17, FUR, X-Y, Z, smooth=3)
    m.loft(head, '684632', [(bit-.008*X, .077, .083), (bit+.009*X, .079, .083),
                            (bit+v(.014, -.019), .079, .084)], 24, LEATHER, X-Y, Z)
    for s in SIDES:
        z = s*Z
        ear = v(.409, .973, .052*s)
        m.loft(head, hide, [(ear, .041, .033), (ear+v(.009,.049,.015*s), .031,.034),
                            (ear+v(.028,.088,.021*s), .019,.022),
                            (ear+v(.043,.115,.023*s), .002, .003, BOOT)], 12, FUR, smooth=3)
        m.vane(head, ear+.032*X, ear+v(.041,.107,.026*s), .023, X, BOOT, '937059', FUR, .61)
        cheek = v(.439, .872, s*.12)
        for path in ([ear, ear+v(.006,-.013,.051*s), cheek, .5*(cheek+bit)+.059*z, bit+.081*z],
                     [v(.366, .966, .089*s), v(.392, .865, .115*s), v(.443, .803, .095*s)]):
            for a, b in zip(path, path[1:]):
                m.tube(head, '614432', a, b, .012, n=10, finish=LEATHER)
        boss(m, head, cheek+.015*z, z, .021, trim)
        boss(m, head, bit+.092*z, z, .027, trim)
        eye_socket(m,head,eye+.098*z,s,hide,False)
        m.loft(head, coat, [(v(.416,.865,s*.09),.035,.035),
                            (v(.45,.856,s*.092),.051,.032),
                            (v(.482,.847,s*.086),.041,.03),
                            (v(.512,.826,s*.071),.015,.014)], 19,FUR,X-Y,Y,smooth=4)
        nostril = muzzle+v(.044, .014, s*.053)
        m.oval(head, '605451', nostril, (.025, .036, .018), 13, FUR)
        m.oval(head, SHADOW, nostril+v(.01, 0, .009*s), (.014, .026, .012), 12)
        m.loft(head, '352625', [(bit+v(-.036,-.02,.051*s), .004,.004),
                                (muzzle+v(-.023,-.022,.069*s), .005,.005),
                                (muzzle+v(.002,-.046,.058*s), .004,.004),
                                (muzzle+v(.006,-.056,0), .002,.003)], 7, CLOTH, X-Y, Z, smooth=3)
    if charge:
        for i in range(13):
            p = v(.401, 1.006, .043*sin(2.4*i))
            q = v(.554+.019*cos(i), .951+.036*cos(i*1.7), .084*sin(i*2.4))
            locks(m, head, [p, p+v(.033,.021), .5*(p+q)+.044*Y, .27*p+.73*q+.028*Y,
                            q+.024*Y, q], .017, mane, IVORY, X, Z)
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
    m.loft(helm, DARK, [(throat-.046*Y, .08, .078), (throat, .068, .065),
                        (throat+.116*Y, .07, .063)], 24, MAIL, smooth=2)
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
    n = 48
    for j, (h, offset, rx, rz, colour) in enumerate(crown):
        for i in range(n):
            angle = tau*i/n
            front = max(0., cos(angle))
            ridge = front**7 * max(0, 1-abs(h-.081)*10)
            shade = colour
            if .077 <= h <= .092 and front < .42:
                shade = plate
                rx0, rz0 = .085, .074
            else:
                rx0, rz0 = rx, rz
            chin = max(0, .043-h)*.32
            p = origin+v(offset+rx0*cos(angle)+.013*ridge,
                         h-front**2*(chin+.009), -rz0*sin(angle))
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
        boss(m, helm, origin+v(.005,.092,.075*s), z, .014, trim)
        for row in range(2 if charge else 3):
            for i in range(5):
                a = .24+.163*i+.046*row
                p = origin+v(.012+.085*cos(a)+.008*cos(a)**7, .05-.013*row,
                             s*.074*sin(a))
                d = unit(cos(a)*X+sin(a)*z)
                m.tube(helm, SHADOW, p-.005*d, p+.003*d, .0043, .0037, 9)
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


def cape(m, mantle, throat, trim):
    # Continuous ripples from each shoulder to the torn, wind-swept corners.
    for s in SIDES:
        for i in range(45):
            t = i/44
            for j in range(24):
                u = j/23
                phase = tau*(1.71*u-.54*t)
                x = -.019-.56*t-.124*t*t*(1-u)+.029*t*sin(phase)
                y = -.067*t-.299*t*u+.026*sin(phase)+.053*t*t*sin(5*u)
                z = (.049+.134*u)+.101*t+.037*t*sin(phase*1.5)
                p = throat+v(x, y, z*s)
                colour = (trim if j in (0, 3, 22) or i in (40,44) else
                          '2f526e' if j < 3 or i > 40 else 'e6d9bb')
                m.point(mantle, p, colour, CLOTH)
            if i:
                strip(m, 24, -s)
        m.loft(mantle, BLUE, [(throat+v(-.57,-.27,.262*s), .017,.054),
                              (throat+v(-.47,-.177,.221*s), .023,.107),
                              (throat+v(-.28,-.091,.191*s), .029,.084),
                              (throat+v(-.071,-.011,.092*s), .031,.086)],
               14, TEAM, X, Z, smooth=3)


def greaves(m, seat, s, plate, trim):
    knee = seat+v(.143, -.156, .29*s)
    foot = seat+v(.082, -.384, .307*s)
    z = s*Z
    hip = seat+.116*z
    axis = unit(knee-hip)
    m.loft(0, DARK, [(hip, .082, .094), (.52*hip+.48*knee+.029*z, .079, .081),
                     (knee,.054,.052)], 18, MAIL, knee-hip, X, smooth=2)
    for i in range(4):
        t = i*.171
        p = hip+t*(knee-hip)+.026*sin(3.14*t)*z
        w = .094-.008*i
        m.loft(0, plate, [(p, w, w, DARK), (p+.014*axis, w+.003, w+.002),
                          (p+.053*axis, w-.004, w-.006),
                          (p+.06*axis, w-.004, w-.005, trim),
                          (p+.065*axis, w-.005, w-.005, trim)],
               19, METAL, axis, X, smooth=2)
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
    boss(m, 0, knee+.065*z, z, .024, trim)
    # Overlapping sabaton lames, spur, stirrup iron and leathers.
    m.loft(0, BOOT, [(foot-.047*X,.039,.041), (foot,.054,.042),
                      (foot+v(.097,-.015),.031,.043),
                      (foot+v(.128,-.017),.021,.028)], 17, LEATHER, X, Y, smooth=2)
    for i in range(5):
        p = foot+v(.021*i,-.0031*i)
        w = .058-.006*i
        m.loft(0, plate, [(p,w,.052,DARK), (p+.011*X,w,.051), (p+.029*X,w-.003,.049),
                          (p+.032*X,w-.004,.048,trim)], 15, METAL, X, Y)
    m.spike(0, trim, foot-.035*X, foot-.097*X+.006*Y, .011, METAL, 9)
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
        p = grasp+(.026-.017*i)*grip_axis
        r = .011-.0007*abs(i-1)
        path = [p-.029*u+.018*z, p-.017*u+.034*z, p+.017*u+.036*z,
                p+.035*u+.017*z, p+.034*u-.014*z, p+.02*u-.028*z]
        for j, (a, b) in enumerate(zip(path,path[1:])):
            m.loft(arm, plate, [(a,r,r,trim if j==2 else DARK),
                                (a+.24*(b-a),r,r), (b,r*.93,r*.94)],
                   9, METAL, b-a, grip_axis, smooth=2)
            if j < 4:
                m.oval(arm, plate, b, (r, r, r), 8, METAL)
    p = grasp+.029*grip_axis
    m.loft(arm, plate, [(p-.02*u-.02*z,.014,.014), (p+.012*grip_axis-.035*z,.016,.015),
                        (p+.023*u-.031*z,.013,.012,trim), (p+.031*u-.021*z,.008,.01)],
           10, METAL, u, grip_axis, smooth=3)


def knight(m, rider, helm, seat, shoulder, throat, charge, plate, trim, bridle, bit):
    line = shoulder-seat
    m.loft(rider, plate, [(seat-.024*Y, .113, .132, DARK), (seat+.041*Y, .117, .132, trim),
                          (seat+.29*line, .089, .105), (seat+.42*line, .097, .112, trim),
                          (seat+.45*line, .102, .119, DARK), (seat+.49*line, .113, .131, trim),
                          (seat+.63*line, .123, .139), (seat+.8*line, .125, .146),
                          (seat+.92*line, .108, .142), (shoulder, .092, .129),
                          (throat, .077, .084, trim)], 32, METAL, smooth=3)
    m.loft(rider, BELT, [(seat+.24*line, .108,.121,BOOT), (seat+.25*line,.109,.123),
                         (seat+.317*line,.106,.12), (seat+.328*line,.105,.119,BOOT)], 26, LEATHER)
    for i in range(3):
        p = throat-(.018+.016*i)*Y-.006*i*X
        r = .092+.009*i
        m.loft(rider, plate, [(p-.007*Y,r,r,trim), (p,r,r), (p+.018*Y,r-.015,r-.013,DARK)],
               27, METAL)
    m.loft(rider, trim, [(seat+.49*line+.109*X,.003,.006), (seat+.7*line+.126*X,.004,.006),
                         (seat+.88*line+.116*X,.004,.006), (shoulder+.092*X,.003,.004)],
           8, METAL, Y, Z, smooth=3)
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
        for i in range(5):
            p = hinge+(.53-.14*i)*(elbow-hinge)
            w = .064+.006*i
            rings = [(p-.028*Y, w, w*.91, DARK), (p-.024*Y, w+.001, w*.92, trim),
                     (p-.019*Y, w, w*.91, trim), (p-.015*Y, w-.001, w*.9)]
            if i == 4:
                rings.extend([(p+.013*Y, w*.94,w*.87), (p+.034*Y,w*.84,w*.78),
                              (p+.055*Y,w*.64,w*.59), (p+.068*Y,w*.39,w*.34),
                              (p+.072*Y,w*.17,w*.19, trim)])
            else:
                rings.extend([(p+.006*Y,w*.92,w*.87), (p+.018*Y,w*.77,w*.74)])
            m.loft(arm, plate, rings, 22, METAL, smooth=2)
            for x in SIDES:
                rivet = p+v(x*w*.52,-.009,s*w*.77)
                m.oval(arm, trim, rivet, (.005,.005,.006), 7, METAL)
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
    rear = -.573 if charge else -.741
    butt = grip+rear*axis
    tip = grip+reach*axis
    m.loft(joint, '765337', [(butt,.022,.022), (grip-.13*axis,.021,.021),
                             (grip,.018,.018), (grip+.13*axis,.024,.024),
                             (tip,.012,.012)], 20, TIMBER, axis, Z)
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
    w = unit(np.cross(axis,Z))
    for j, (h, r) in enumerate(((0,.014), (.027,.027), (.052,.029), (.091,.025),
                                (.132,.017), (.167,.009), (.21,.0009))):
        for face in SIDES:
            for u, depth, colour in ((-1,0,PALE),(-.83,.08,STEEL),(-.23,.27,DARK),
                                     (0,.49,PALE),(.23,.27,DARK),(.83,.08,STEEL)):
                p = tip+axis*h+(u*w+depth*Z)*r*face
                m.point(joint, p, colour, METAL)
        if j:
            m.join(len(m.xyz)-24,12)
    m.spike(joint, PALE, tip+.207*axis, tip+.216*axis, .0017, METAL, 8)
    if charge:
        m.loft(joint, trim, [(grip+.049*axis,.027,.027), (grip+.064*axis,.036,.036),
                             (grip+.073*axis,.036,.036,EDGE), (grip+.091*axis,.029,.029),
                             (grip+.144*axis,.024,.024)], 19, METAL, axis, Z, smooth=3)
        for i in range(6):
            p = grip+axis*(.153+.042*i)
            m.tube(joint, trim, p, p+.009*axis, .026, .026, 16, METAL)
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
