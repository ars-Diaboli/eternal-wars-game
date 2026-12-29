"""Passage, information and key sites. Fixed colours belong to the lock or lens."""
from functools import partial
from math import cos, sin, tau

from site_art import finish, m
from site_ironwork import guard


# Related key bows and lens cuts use the same polygon, in addition to colour.
families = {
    "red": ("dd3931", 3),
    "green": ("3ab653", 6),
    "blue": ("4277ef", 4),
    "black": ("262433", 10),
}
amber, ivory, ink = "e78b38", "e9cfa1", "28232d"
gold, bronze = "f5ca6d", "936839"


def disc(x, y, z, r, depth, pigment, n=12):
    m.rod((x, y, z), (x, y, z+depth), r, pigment, n)


def jewel(x, z, y, r, pigment, n):
    with finish("Glow"):
        m.strip((x, y, z), (x, y+2.331*r, z), pigment,
                [(0, .39*r), (.46, r), (.63, .97*r), (1, .063*r)], n)


def key_counter():
    # Heavy oak strongbox, riveted straps, stylus and a hide-bound ledger.
    m.table(.357, .655, .704, .387, .316)
    for i in range(6):
        m.box(.079+.111*i, .066, .813, .106, .247, .04, m.pick((m.timber, m.post, m.wood)))
    for y in (.072, .264):
        m.box(.364, y, .833, .685, .039, .035, m.bark)
    m.box(.206, .347, .64, .273, .158, .205, m.bark)
    m.box(.206, .507, .641, .289, .043, .222, m.wood)
    for x in (.109, .302):
        m.box(x, .351, .749, .032, .195, .02, m.iron)
        m.box(x, .538, .641, .033, .02, .235, m.iron)
        disc(x, .479, .756, .013, .013, m.brass, 5)
    m.box(.206, .411, .754, .049, .099, .022, m.brass)
    disc(.206, .449, .766, .013, .009, m.iron, 6)
    m.box(.527, .349, .677, .24, .055, .26, "5c3329")
    for side in (-1, 1):
        m.box(.527+side*.059, .402, .68, .109, .016, .234, ivory)
    m.rod((.459, .428, .706), (.674, .432, .571), .011, m.brass, 5)
    with finish("Earth"):
        for i in range(16):
            m.rubble(.831, .006, .012+.052*i, m.rand(.053, .102), m.rand(.041, .107),
                     m.pick(m.moss+("66553f", "827266")))


def pavilion_roof(pigment, dye, n):
    """Four cloth panels meet on one short ridge above the open counter."""
    trim = "97784c" if n != 10 else "907149"
    corners = [(-.856, .336), (.856, .336), (.856, -.857), (-.856, -.857)]
    ridge = [(-.337, -.294), (.337, -.294), (.337, -.294), (-.337, -.294)]

    def cloth(side, u, t):
        j = (side+1) % 4
        def rail(i, axis):
            return corners[i][axis]*(1-t)+ridge[i][axis]*t
        x, z = (rail(side, a)*(1-u)+rail(j, a)*u for a in (0, 1))
        # Tension from each tie breaks into small folds at the hem. The centre
        # of the front gore is a flat, reinforced piece for the sewn device.
        tension = sin(t*tau*.5)
        slack = (.11*tension+.032*(1-t))*sin(u*tau*.5)
        folds = (.047*(1-t)**2+.038*tension)*sin(u*tau*(3 if side%2 else 4))**2
        if side == 0:
            flat = min(1, max(0, (abs(x)-.222)/min(.192, .634-.519*t)))
            slack = slack*flat+.047*tension*(1-flat)
            folds *= flat
        return x, .865+.764*t-slack-folds, z

    for side in range(4):
        count = 24 if side%2 else 32
        for i in range(count):
            u, v = i/count, (i+1)/count
            selvage = i in (0, count-1)
            wear = m.rand(.9, 1.06)
            for k in range(9):
                a, b = k/9, (k+1)/9
                points = [cloth(side, u, a), cloth(side, v, a), cloth(side, v, b), cloth(side, u, b)]
                if selvage:
                    m.face(points, trim, .78*wear)
                elif i in (2, count-3):
                    m.face(points, pigment, .51*dye*wear)
                else:
                    # Pigment bleaches first on the convex ridges. Preserve the
                    # clear central field behind each matching cut of the key.
                    crest = cos((u+v)*tau*(3 if side%2 else 4))
                    fade = 1+(.28 if n == 10 else .17)*crest*(1-a)
                    m.face(points, pigment, dye*wear*(.72 if k == 0 else .97)*fade)
            def hem(w, r):
                x, y, z = cloth(side, w, 0)
                fall = .084+.05*sin(w*tau*count/8)**2
                return x*(1+.012*r), y-r*fall, z+(z+.26)*.021*r
            for top, bottom, c in ((0, .74, pigment), (.74, 1, trim)):
                m.face([hem(u, bottom), hem(v, bottom), hem(v, top), hem(u, top)],
                       c, (dye*.88 if c == pigment else .87) if n == 10 else
                       (.51 if c == pigment else .64)*(.91+.15*sin(7*i)))
        # Bound corners are continuous with the ridge, even at the short ends.
        for j in range(9):
            m.rod(cloth(side, 0, j/9), cloth(side, 0, (j+1)/9), .012, bronze, 4)
    m.rod((-.37, 1.627, -.294), (.37, 1.627, -.294), .03, bronze, 8)

    # Map the key to the same piecewise slope as the cloth. Its bow has the
    # matching gate's cut, so the four variants can also be told apart by shape.
    def stitch(x, t, lift=.012):
        k = int(t*9)
        a, b = (cloth(0, .5, j/9) for j in (k, k+1))
        f = t*9-k
        return x, a[1]*(1-f)+b[1]*f+lift, a[2]*(1-f)+b[2]*f+lift
    def bow(j, r, lift):
        a = tau*j/n
        return stitch(sin(a)*r, .65-cos(a)*r, lift)
    if n == 10:
        # A double thickness of smoke-black canvas takes the strain of the
        # round bow. Fold both edges back under the rows of saddle stitches.
        for i in range(9):
            a, b = i/9, (i+1)/9
            def tape(t, u):
                return stitch((.222-.012*t)*u, t, .005 if abs(u) < 1 else .012)
            for u, v, c in ((-1, -.93, "715344"), (-.93, .93, "3d3944"), (.93, 1, "695041")):
                m.face([tape(a, u), tape(a, v), tape(b, v), tape(b, u)], c, .86+.16*cos(i))
        # The four leather loops turn over the bevel and tuck under the cloth.
        with finish("Timber"):
            for i in (1, 4, 6, 9):
                m.beam(bow(i, .09, .006), bow(i, .106, .032), .023, m.bark)
                m.beam(bow(i, .106, .032), bow(i, .172, .032), .023, "ac7846")
                m.beam(bow(i, .172, .032), bow(i, .195, .009), .023, m.bark)
    with finish("Timber"):
        for side in (-1, 1):
            for j in range(13):
                u = .09+.061*j
                x = side*(.221-.013*u)
                m.beam(stitch(x, u, .02), stitch(x, u+.041, .02), .012, "b9976b")
    with finish("Alloy"):
        # A narrow highlight along the bevel, a darker turned inner edge and
        # two wards low on the shank keep the outline distinct on pale cloth.
        profile = ([(.174, .007), (.161, .024), (.112, .024), (.098, .007)] if n == 10 else
                   [(.204, .006), (.19, .023), (.127, .023), (.114, .006)])
        for i in range(n):
            for (r, h), (s, k), metal in zip(profile, profile[1:], ("cb924a", "efc16b", "875128")):
                m.face([bow(i, r, h), bow(i+1, r, h), bow(i+1, s, k), bow(i, s, k)],
                       metal, (.85 if n == 10 else .72)+.12*cos(tau*i/n))
        for t, u in ((.119, .263), (.263, .375), (.375, .483)):
            m.rod(stitch(0, t, .026), stitch(0, u, .026), .033, "e3af5b", 8)
        for t, a, b, w in ((.195, 0, .158, .049), (.127, 0, .095, .039),
                           (.266, .084, .158, .038), (.411, -.07, .07, .041)):
            m.beam(stitch(a, t, .024), stitch(b, t, .024), w, "e6b15b")
        m.beam(stitch(.138, .19, .024), stitch(.138, .266, .024), .039, "e6b15b")
        m.rod(stitch(0, .377, .026), stitch(0, .461, .026), .05, "ebba65", 8)


def pavilion_walls(pigment, dye):
    # The poles sit inboard of the weather edge. Stays terminate at the side
    # pegs, keeping the open southern approach clear.
    for s in (-1, 1):
        for z, foot in ((-.774, -.924), (.249, .59)):
            x = s*.764
            m.rod((x, .018, z), (x, .823, z), .035, m.post, 7)
            m.box(x, .051, z, .118, .096, .118, m.pick(m.granite), .037)
            m.rod((x, .702, z), (x, .758, z), .045, m.iron)
            m.rod((s*.906, .006, foot), (s*.929, .152, foot+.016), .023, m.wood, 5)
            m.cords((x, .755, z), (s*.924, .11, foot))
        for i in range(18):
            def wall(u, t):
                f = .016*cos(u*tau*5+.59*t)+.059*(1-t)**3
                return s*(.766+f), .031+.787*t, -.791+1.052*u
            for k in range(4):
                a, b, u, v = k/4, (k+1)/4, i/18, (i+1)/18
                m.face([wall(u, a), wall(u, b), wall(v, b), wall(v, a)][::s],
                       "644435" if k == 0 else pigment, dye*m.rand(.68, .93))
        # Drawn folds spread from the leather ties down to a dusty hem.
        def curtain(u, t):
            opening = .39+.191*sin(t*tau*.5)**3-.214*t**5
            ripple = sin(u*tau*3+.73*t)
            return s*(opening+(.775-opening)*u), .052+.764*t, .254+ripple*(.015+.043*abs(t-.46))
        for k in range(8):
            lo, hi = k/8, (k+1)/8
            for j in range(14):
                a, b = j/14, (j+1)/14
                m.face([curtain(a, lo), curtain(b, lo), curtain(b, hi), curtain(a, hi)][::s],
                       pigment, dye*m.rand(.86, 1.07))
            m.rod(curtain(0, lo), curtain(0, hi), .015, "d7b77f", 5)
        m.rod(curtain(0, .49), curtain(1, .49), .032, bronze, 6)
        m.beam((s*.33, .064, -.294), (s*.33, 1.619, -.294), .064, m.post)
    m.box(0, .042, -.78, 1.559, .778, .036, "463331")
    # A faded woven runner starts inside and unrolls between the service chests.
    m.box(0, .056, -.248, 1.444, .032, .924, "463331")
    m.box(-.126, .012, .495, .221, .076, .567, "463331")
    m.box(-.126, .088, .29, .226, .012, .988, "825844")
    for s in (-1, 1):
        m.box(-.126+s*.084, .1, .29, .018, .004, .988, "bd8a52")
    for i in range(9):
        x = -.221+.024*i
        m.rod((x, .097, .779), (x, .036, .827+.018*cos(i)), .008, "b79364", 4)
    m.beam((-.767, .789, .223), (.767, .789, .223), .063, m.post)


def tent(pigment, n):
    """Keymaster's field pavilion. A single pitched roof shelters the open shop."""
    z = -.467
    linen = "e8c991"
    dye = 1.16 if pigment == families["black"][0] else .61
    # Laid flags at the threshold fade into churned earth at the pegs.
    for i in range(6):
        x0 = .401+m.rand(-.045, .031)
        for side in (-1, 1):
            w = m.rand(.225, .322)
            m.box(x0+side*w*.5, 0, -.164+i*.159, w, .074-.008*i, .157,
                  m.pick(m.granite), .061)
    with finish("Earth"):
        for cx, cz in ((-.464, z), (.438, z), (-.493, .433)):
            m.strip((cx, 0, cz), (cx, .064, cz), m.pick(("695742", "584737", "766248")),
                    [(0, .468), (1, .411)], 11, rough=.042)
            for i in range(12):
                a = i*tau/12
                u, v = cx+.396*sin(a), cz+.388*cos(a)
                m.rubble(u, .008, v, m.rand(.071, .108), m.rand(.051, .094),
                         m.pick(m.moss+("66553f", "827266")))
                if abs(u) < .8 and v < .742:
                    continue
                for j in range(5):
                    d = a+m.rand(-1.18, 1.18)
                    tip = (u+.078*sin(d), m.rand(.109, .208), v+.091*cos(d))
                    m.face([(u-.021, .034, v), (u+.028, .038, v), tip], m.pick(m.moss))

    cloth = {3: "a5403b", 4: "4c679d", 6: "467253"}.get(n, pigment)
    pavilion_walls(cloth, dye)
    pavilion_roof(cloth, dye, n)
    # A forked pennon flies from the windward end of the ridge.
    mast, z = -.337, -.294
    m.strip((mast, 1.602, z), (mast, 1.718, z), m.brass,
            [(0, .082), (.24, .093), (.65, .05), (1, .049)], 9)
    jewel(mast, z, 1.702, .069, pigment, n)
    m.rod((mast, 1.845, z), (mast, 2.178, z), .019, m.brass, 7)
    def pennon(t, v):
        notch = .161*(1-abs(2*v-1))*t**3
        return (mast+.684*t-notch, 2.154-.233*v-.061*t+.029*sin(t*tau),
                z+.095*sin(.86*t*tau)+.04*t*v)
    for i in range(12):
        a, b = i/12, (i+1)/12
        flag = "ad2020" if n == 3 else pigment
        for u, v, tint in ((0, .11, linen), (.11, .5, flag), (.5, 1, flag)):
            ribbon = [pennon(a, u), pennon(a, v), pennon(b, v), pennon(b, u)]
            m.face(ribbon, tint)
            m.face(ribbon[::-1], tint, .74)

    # A travelling lamp and lock chest balance the counter across the aisle.
    m.beam((-.758, .688, .25), (-.629, .683, .495), .052, m.bark)
    m.rod((-.629, .551, .478), (-.629, .683, .478), .018, m.iron, 5)
    m.strip((-.629, .516, .478), (-.629, .588, .478), m.iron,
            [(0, .113), (.21, .121), (1, .034)], 6)
    with finish("Glow"):
        m.rod((-.629, .359, .478), (-.629, .516, .478), .084, "ffbf61", 6)
    for i in range(4):
        a = i*tau/4+tau/8
        m.box(-.629+.081*cos(a), .351, .478+.081*sin(a), .018, .167, .022, m.iron)
    m.rod((-.629, .332, .478), (-.629, .367, .478), .096, m.iron, 6)
    m.box(-.514, .067, .578, .509, .181, .383, m.bark)
    for i in range(6):
        m.box(-.514+.082*(i-2.5), .245, .578, .08, .045, .393, m.pick(m.roof_oak))
    for x in (-.717, -.321):
        m.box(x, .094, .775, .047, .191, .026, m.iron)
        m.box(x, .28, .578, .047, .024, .407, m.iron)
        disc(x, .204, .785, .014, .012, m.brass, 5)
    m.box(-.514, .157, .778, .073, .103, .025, m.brass)
    # Rolled permits tied with leather at the lamp end of the lock chest.
    for i in range(2):
        x = -.463+.084*i
        m.rod((x, .34, .497), (x+.027, .34, .739), .042, "c4a56e", 9)
        m.rod((x+.011, .34, .602), (x+.014, .34, .633), .047, "70432f", 8)
    key_counter()



def eye_inlay(x, y, z, radius, tilt, pigment, n):
    """The same leaded rose sits flat in the pavement and tilted in the viewing arch."""
    def point(a, b, d):
        return x+a*radius, y+radius*(b*cos(tilt)+d*sin(tilt)), z+radius*(d*cos(tilt)-b*sin(tilt))
    def ring(t, r, d):
        return point(r*cos(t), r*sin(t), d)

    # Keep bright enamel inside the iris. The outer panes sit deeper than
    # the raised stone brow, with a pair of cusps in each traceried light.
    glass = {3: "732627", 4: "284c79", 6: "2b674e", 10: "393445"}[n]
    stone = {3: "68544b", 4: "887d70", 6: "747454", 10: "928674"}[n]
    m.rod(point(0, 0, -.082), point(0, 0, -.017), 1.074*radius, ink, 16)
    for i in range(12):
        a, b = tau*i/12, tau*(i+1)/12
        # Set each bevel into its lead socket. The ridges catch light on opposite
        # sides of the rose while the narrow seams stay in shadow.
        c = glass if i%4 else "435351"
        mid = (a+b)/2
        root = ring(mid, .389, -.011)
        left, right = ring(a+.053, .765, -.01), ring(b-.053, .765, -.01)
        tip = ring(mid, 1.006, -.004)
        ridge = ring(mid, .733, .021+.012*cos(i*2.7))
        m.face([root, left, ridge], c, .76)
        m.face([root, ridge, right], c, .5)
        m.face([left, tip, ridge], c, 1.12)
        m.face([right, ridge, tip], c, .71)
        with finish("Alloy"):
            for t, u, v, w in ((a,.45,a,.787),(a,.787,mid,1.005),(mid,1.005,b,.787)):
                for sign, value in ((1, .6), (-1, 1.17)):
                    def came(theta, r):
                        return ring(theta+sign*.044,r,.004)
                    m.face([ring(t,u,.056),ring(v,w,.056),came(v,w),came(t,u)][::sign],
                           "4c514d" if n != 6 else "2c3936", value)
        for r, h, u, k, tint in ((1.004, 0, 1.045, .087, "423833"),
                                 (1.045, .087, 1.092, .074, stone),
                                 (1.092, .074, 1.115, -.055, "453932")):
            m.face([ring(a, r, h), ring(a, u, k), ring(b, u, k), ring(b, r, h)], tint)
    # Cut stone eyelids rise above the lens. Narrow the brilliant area so
    # that the rose reads as part of the floor rather than an applied sign.
    def lid(i, side, r, depth):
        t = i/6-1
        return point(t*r, side*.614*(1-abs(t)**1.57)*r, depth)
    for i in range(12):
        corners = [lid(j, s, 1, .052) for j, s in ((i, 1), (i, -1), (i+1, -1), (i+1, 1))]
        m.face(corners[1:] if i == 0 else corners[:3] if i == 11 else corners, "b8a987", m.rand(.7, 1))
        for s in (-1, 1):
            for r, u, h, k, tint in ((.781,.892,.053,.136,"413b38"), (.892,1.006,.136,.105,stone),
                                       (1.006,1.074,.105,.038,"514743")):
                m.face([lid(i, s, r, h), lid(i+1, s, r, h), lid(i+1, s, u, k), lid(i, s, u, k)][::s],
                       tint, m.rand(.77, 1.14))
    # Preserve the polygonal cut of the key family around the dark pupil.
    m.rod(point(0, 0, .041), point(0, 0, .066), .457*radius, ink, 16)
    for i in range(16):
        a, b = tau*i/16, tau*(i+1)/16
        m.face([ring(a+.114, .174, .098), ring(a, .412, .067), ring(b, .412, .067), ring(b+.114, .174, .098)],
               pigment, m.rand(.54, 1.23))
    with finish("Alloy"):
        # A tapered reveal around the key family aperture, oriented toward the road.
        for i in range(n):
            a,b = tau*(i/n+.25),tau*((i+1)/n+.25)
            for outer,inner,h,k,tint in ((.326,.254,.123,.123,"d4ab66"),
                                         (.254,.213,.123,.072,"23202b")):
                m.face([ring(a,outer,h),ring(b,outer,h),ring(b,inner,k),ring(a,inner,k)],tint)
    m.strip(point(0,0,.069),point(0,0,.099),"0e111a",[(0,.215*radius),(1,.215*radius)],n,tau/4)
    with finish("Glow"):
        m.rod(point(-.052, .06, .098), point(-.052, .06, .115), .053*radius, "dbefec", 6)


def eye_plinth(pigment):
    """Settled voussoirs and patches of earth flush with the road."""
    with finish("Earth"):
        m.strip((0, 0, 0), (0, .035, 0), "605440", [(0, .469), (1, .431)], 18, rough=.047)
    m.rod((0, 0, 0), (0, .044, 0), .401, ink, 18)
    seams = [i*tau/16+.042*cos(4*i) for i in range(16)]
    seams.append(seams[0]+tau)
    for i in range(16):
        a, b = seams[i], seams[i+1]-(.058 if i in (0,10) else .015)
        h, r = m.rand(.052, .094), m.rand(.414, .467)
        chip = .053 if i in (2, 7, 11) else m.rand(.008, .024)
        def block(t):
            corner = chip if t == a else .012
            return [(d*cos(t), y, d*sin(t)) for d, y in (
                (.35, .027), (r, .011), (r, h-.031), (r-corner, h), (.351, h-.006))]
        left, right = block(a), block(b)
        tint = m.pick(("48413d", "625447", "716559")) if pigment == families["red"][0] else m.pick(m.granite)
        for j in range(5):
            m.face([left[j-1], left[j], right[j], right[j-1]], tint, m.rand(.76, 1.16))
        m.face(left[::-1], tint)
        m.face(right, tint)
        if i in (3, 10):
            with finish("Alloy"):
                m.rod((.367*cos(a), h, .367*sin(a)), (.43*cos(a), h, .43*sin(a)), .014, m.brass, 5)
        if i in (1, 2, 6, 8, 11, 12, 13):
            with finish("Earth"):
                for j in range(3 if pigment == families["green"][0] else 2):
                    t = a+.104*j
                    m.rubble(.426*cos(t), .021, .426*sin(t), .061,
                             m.rand(.042, .068), m.pick(m.moss))
    return 0, .052, 0, .321, tau/4


def window_cradle(pigment, n):
    """Inclined stone tracery and hood mould over a deep, buttressed sill."""
    tilt = .558
    def point(a, r, d):
        return r*cos(a), 1.016+r*sin(a)*cos(tilt)+d*sin(tilt), -.493-r*sin(a)*sin(tilt)+d*cos(tilt)
    for i in range(20):
        a, b = tau*i/20, tau*(i+1)/20
        m.beam(point(a, .398, .023), point(b, .398, .023), .104, m.pick(m.granite), 1.49)
        with finish("Alloy"):
            m.beam(point(a, .36, .106), point(b, .36, .106), .043,
                   "3a3b42" if n==4 else "627264" if i in (2,5,6,12,14) else bronze)
            if i%5 == 0:
                m.beam(point(a, .348, .083), point(a, .445, .083), .044, m.brass)
    for s in (-1, 1):
        # The arch follows the tilt of the glazing, returning to the sill behind it.
        def arch(t):
            h = (.676 if n == 10 else .592)*t
            return s*.417*(1-t*t), 1.016+h, -.511-h*sin(tilt)/cos(tilt)
        for i in range(7):
            m.beam(arch(i/7), arch((i+1)/7), .085, m.pick(m.limestone), 1.35)
        x = .393*s
        m.strip((x, .223, -.433), (x, 1.14, -.515), m.pick(m.granite),
                [(0, .097), (.33, .093), (.44, .071), (.89, .059), (1, .081)], 7)
        m.beam((x, .134, -.157), (x, .823, -.476), .115, m.pick(m.limestone))
        for y in (.281, .641, 1.111):
            m.rod((x, y, -.408-y*.094), (x, y+.044, -.408-y*.094), .094, m.brass)
        jewel(x, -.513, 1.151, .068, pigment, n)
        m.beam((x, .311, -.499), (.117*s, .674, -.301), .108, m.pick(m.granite))
    jewel(0, -.892, 1.659 if n == 10 else 1.576, .064, pigment, n)
    if n == 6:
        # Lichen follows the wetter western jamb up to its spring line.
        with finish("Earth"):
            for j in range(11):
                m.rubble(-.373+.031*cos(j*2.7), .222+j*.076, -.35-j*.006,
                         m.rand(.047,.075),m.rand(.06,.109),m.pick(m.moss))
    for i in range(3):
        m.box(0, .091*i, -.492, .912-.062*i, .103, .812-.082*i, m.pick(m.granite), .028)
    m.strip((0, .24, -.408), (0, .717, -.345), "796e60",
            [(0, .324), (.26, .214), (.61, .154), (.83, .198), (1, .264)], 8, aspect=.742)
    for i in range(5):
        cut = m.rand(-.105, .105)
        for s in (-1, 1):
            w = .281-cut*s
            m.box(cut+s*w*.51, 0, .044+i*.179, w, .081-i*.011, .174, m.pick(m.granite), .043)
    with finish("Earth"):
        m.box(0, 0, -.453, .935, .058, .916, "5e5346", .028)
        for s in (-1, 1):
            for i in range(9):
                m.rubble(m.rand(.309, .406)*s, .013, -.066+i*.094, .068,
                         m.rand(.067, .136) if s < 0 else .075, m.pick(m.moss))
    return point(0, 0, .012) + (.317, tilt)


def viewing_dial(pigment, n):
    """Low incised compass set into the split step below the lancet."""
    z = .462
    for s in (-1, 1):
        x = .331*s
        for i in range(3):
            m.box(x, .061+i*.097, .082, .156, .099, .412-.047*i, m.pick(m.granite), .049)
        m.beam((x, .283, .159), (x, .483, -.223), .137, m.pick(m.limestone))
        m.strip((x, .283, .147), (x, .545, .147), m.brass,
                [(0, .068), (.28, .071), (.5, .034), (.87, .037), (1, .062)], 8)
        m.rod((x, .509, .147), (x, .571, .147), .071, "55645a", 7)
        jewel(x, .147, .551, .039, pigment, n)
    # Each stone is a wedge with its own battered outer edge and recessed joint.
    for i in range(12):
        def segment(v, r, y):
            a = (i+v)*tau/12
            return (r*sin(a), y, z+r*cos(a))
        layers = [(.23, .403, .043), (.19, m.rand(.401, .431), .123), (.177, .384, m.rand(.157, .193))]
        for j in range(2):
            a, b, y = layers[j]
            c, d, h = layers[j+1]
            tint = m.pick(m.granite)
            m.face([segment(.017, b, y), segment(.98, b, y), segment(.98, d, h), segment(.017, d, h)], tint)
            for u, order in ((.017, 1), (.98, -1)):
                m.face([segment(u, a, y), segment(u, b, y), segment(u, d, h), segment(u, c, h)][::order], tint, .71)
        m.face([segment(.017, c, h), segment(.017, d, h), segment(.98, d, h), segment(.98, c, h)], tint)
        m.face([segment(.017, c, h),segment(.98, c, h),segment(.98,c,.081),segment(.017,c,.081)],
               tint, .52)
    m.strip((0, .055, z), (0, .166, z), "60594c",
            [(0,.325),(.74,.306),(1,.234)],12)
    m.rod((0,.149,z),(0,.169,z),.19,"4a514c" if n==6 else "655c50",16)
    with finish("Alloy"):
        for i in range(16):
            a = tau*i/16
            r = .143 if i%4 else .099
            m.beam((r*sin(a), .17, z+r*cos(a)), (.194*sin(a), .17, z+.194*cos(a)),
                   .011 if i%4 else .02, "393633")
        a = n*.293
        x, v = .17*cos(a), .17*sin(a)
        m.strip((-x,.183,z-v),(x,.183,z+v),"ab8654",[(0,.014),(.63,.024),(1,.004)],4)
        m.rod((0,.172,z),(0,.202,z),.034,"655234",8)
    with finish("Earth"):
        for i in range(30):
            a = i*tau/30
            m.rubble(.404*cos(a), .031, z+.401*sin(a), m.rand(.047, .079), m.rand(.031, .093), m.pick(m.moss))


def eye(pigment, n):
    eye_inlay(*eye_plinth(pigment), pigment, n)


def window(pigment, n):
    eye_inlay(*window_cradle(pigment, n), pigment, n)
    viewing_dial(pigment, n)


def gate_roof(x, pigment, quest):
    """Courses of overlapping coloured slate below a bronze lantern."""
    from site_ironwork import bronze, steel

    slate = {"dd3931": "443631", "3ab653": "38665d", "4277ef": "485363",
             "262433": "33313d", amber: "af6b38"}[pigment]
    # Compensate for the transverse stretch on a three-cell crossing.
    def at(side, u, t, lip=0):
        # A slight bellcast over the lowest course sheds water clear of the arms.
        r = .122-.091*t+.009*(1-t)**5+lip
        a = side*tau/4
        # Keep the bronze hip flashings out of the legacy rider lane at full yaw.
        width = r if quest else .95*r
        return (x+width*(cos(a)-u*sin(a)), .823+t*(.239 if quest else .348),
                r*1.41*(sin(a)+u*cos(a)))
    for side in range(4):
        m.face([at(side, -1, 0), at(side, -1, 1), at(side, 1, 1), at(side, 1, 0)], slate, .57)
        for j in range(5):
            for i in range(4):
                u, v = i*.5-1, i*.5-.506
                lo, hi = j/5+m.rand(-.034, .01), (j+1.12)/5
                tile = [at(side, u, lo, .005), at(side, u, hi), at(side, v, hi), at(side, v, lo+.013, .005)]
                m.face(tile, m.pick(("605958", "736858")) if j == 0 else slate, m.rand(.64, 1.17))
                m.face([tile[3], at(side, v, lo+.013), at(side, u, lo), tile[0]], slate, .49)
        with finish("Alloy"):
            m.beam(at(side, 1, -.02, .006), at(side, 1, 1, .004), .015, bronze)
            m.beam(at(side, -1, 0), at(side, 1, 0), .018, m.pick(steel))
    h = at(0, 0, 1)[1]
    with finish("Alloy"):
        m.strip((x, h-.011, 0), (x, h+.019, 0), bronze,
                [(0, .057), (1, .048)], 6, aspect=1.36)
        m.strip((x, h+.117, 0), (x, h+.196, 0), bronze,
                [(0, .057), (.14, .061), (1, .004)], 6, aspect=1.36)
    with finish("Glow"):
        m.strip((x, h+.018, 0), (x, h+.118, 0), "f3b55c" if quest else "ffda94",
                [(0, .041), (1, .041)], 6, aspect=1.26)
    for i in range(6):
        a = tau*i/6
        m.rod((x+.047*cos(a), h, .055*sin(a)), (x+.047*cos(a), h+.122, .055*sin(a)), .007, m.iron, 4)
    if pigment == families["red"][0]:
        # The split red wind pennon stays beside the lantern, clear of the lane.
        with finish("Weathered"):
            for j in range(5):
                def fly(t, fall):
                    return x+.038+.102*t, h+.109-.039*t-fall, .017*sin(5*t)
                a, b = j/5, (j+1)/5
                p = [fly(a, 0), fly(a, .066), fly(b, .066 if j < 4 else .031), fly(b, 0)]
                m.face(p, "b1362c")
                m.face(p[::-1], "942726")


def hinge_socket(x, side):
    """A pintle between iron cheeks and a stopped stone heel beside the open lane."""
    from site_ironwork import rust, steel, stone

    pivot = x+.104*side
    for i in range(4):
        m.box(pivot, .055+i*.078, 0, .076, .077, .234-.025*i, m.pick(stone), .049)
    with finish("Alloy"):
        m.rod((pivot, .352, 0), (pivot, .692, 0), .024, m.pick(rust), 8)
        for y in (.363, .575):
            m.box(x+.109*side, y, 0, .058, .066, .091, m.pick(steel))
            m.strip((pivot, y, 0), (pivot, y+.086, 0), m.pick(steel),
                    [(0, .036), (.72, .033), (.83, .039), (1, .037)], 8, aspect=1.19)
        m.rod((pivot, .679, 0), (pivot, .709, 0), .029, bronze, 7)
        m.rod((pivot, .707, 0), (pivot, .712, 0), .018, ink, 7)


def gate_jamb(x, pigment, n, quest):
    from site_ironwork import bronze, escutcheon, panel, steel, stone, writ

    for j in range(3):
        # Bonded courses rather than a stack of monolithic square plinths.
        for s in (-1, 1):
            if j == 1:
                m.box(x+s*.062, .054*j, 0, .12, .057, .487, m.pick(m.granite), .039)
            else:
                d = .261-.021*j
                m.box(x, .054*j, s*.51*d, .268-.021*j, .057, d, m.pick(m.granite), .027)
    hinge_socket(x, 1 if x < 0 else -1)
    for i in range(7):
        y = .156+.084*i
        # Bond the stone courses around the corners, leaving a recess for the arms.
        if i%2:
            for s in (-1, 1):
                m.box(x+.051*s, y, 0, .101, .083, .31, m.pick(stone), .017)
        else:
            for s in (-1, 1):
                m.box(x, y, .078*s, .204, .083, .155, m.pick(stone), .017)
    m.box(x, .737, 0, .238, .037, .378, m.pick(stone), .025)
    for j in range(5):
        m.box(x+.052*(j-2), .774, 0, .05, .051, .448+m.rand(-.017, .014), m.pick(stone), .028)
    for s in (-1, 1):
        # Stapled side ribs, hinge straps and raised latch pins.
        u = x+.113*s
        with finish("Alloy"):
            m.box(u, .202, 0, .027, .521, .118, m.pick(steel))
            for y in (.238, .616):
                m.box(u, y, 0, .038, .046, .362, m.pick(steel))
                m.rod((u-.021, y+.024, 0), (u+.021, y+.024, 0), .027, bronze, 7)
            for z in (-.141, .141):
                m.strip((u, .148, z), (u, .876, z), m.pick(steel),
                        [(0, .025), (.147, .017), (.757, .017), (.819, .024), (.932, .021), (1, .002)], 6)
        # A rider sees the same lock from either approach, even on a turned gate.
        # Keep the entire tilted crown in front of the mounting plate.
        face = panel(0, .448, .201, .128, width=.524)
        def mounted(u, v, d):
            dx, y, z = face(u, v, d)
            return x+s*dx, .448+.82*(y-.448), z*s
        # Overhanging stone brow and recessed mounts frame the emblem.
        for j in (-1, 1):
            for i in range(5):
                m.box(x+.113*j, .149+.111*i, s*.146, .045, .109,
                      .131-.012*i, m.pick(stone), .026)
        with finish("Alloy"):
            m.box(x, .259, s*.158, .158, .372, .069, m.pick(steel))
            if not quest:
                escutcheon(mounted, pigment, n)
            elif x < 0:
                writ(mounted, pigment, n)
            else:
                # The matching half is an iron-bound wicket without a second seal.
                with finish("Timber"):
                    for j in range(-2, 3):
                        m.box(x+j*.029, .204, s*.202, .027, .451-.017*j*j, .034, m.pick(m.roof_oak))
                for y in (.281, .505):
                    m.box(x, y, s*.224, .155, .028, .016, m.iron)
            for side in (-1, 1):
                m.box(x+side*.082, .214, s*.202, .018, .424, .058, "4d4743")
                m.beam((x+side*.082, .627, s*.202), (x, .718, s*.202), .026, m.pick(steel))
            if n == 3:
                # Portcullis runners cut into the inner jamb.
                for j in range(-2, 3):
                    m.box(x+j*.037, .769, s*.225, .016, .043, .013, "251e1a")
        with finish("Earth"):
            for j in range(5):
                m.rubble(x+m.rand(-.094, .094), .006, s*m.rand(.183, .248),
                         m.rand(.032, .046), m.rand(.047, .124), m.pick(m.moss))
    gate_roof(x, pigment, quest)


def gate(pigment, n, quest=False):
    """Permanent gatehouses. Drop the connecting chain into the worn sill."""
    for s in (-1, 1):
        gate_jamb(.35*s, pigment, n, quest)
    if quest or n == 10:
        # The carriage passes over the lowered links. Upright links turn
        # edge-on to meet the horizontal ones inside each recessed socket.
        with finish("Alloy"):
            for s in (-1, 1):
                m.box(s*.223, .039, .182, .049, .066, .053, "302a26")
                m.rod((s*.226, .061, .147), (s*.226, .061, .219), .015, bronze, 6)
            for i in range(-6, 7):
                x = .035*i
                def link(j, k):
                    u = j*tau/8
                    offset = .005*cos(tau*k/3)
                    r = (.014+offset)*sin(u)
                    w = .005*sin(tau*k/3)
                    y, z = (r,w) if i%2 else (-w,r)
                    return x+(.024+offset)*cos(u), .054+.66*y, .182+z
                for j in range(8):
                    for k in range(3):
                        m.face([link(j,k),link(j+1,k),link(j+1,k+1),link(j,k+1)],
                               "695345" if i%2 else "413c38")
    # Stagger the joints, wear the two wheel tracks and leave chipped margins.
    m.box(0, 0, 0, .412, .021, .424, "493f36")
    joints = [-.21, -.13, -.069, .071, .128, .21]
    for j in range(6):
        z = (j-2.5)*.084
        for i in (0, 2, 4):
            lo, hi = joints[i:i+2]
            if (i+j)%3 == 0:
                mid = .5*(lo+hi)+m.rand(-.009, .009)
                for a, b in ((lo, mid), (mid, hi)):
                    m.box((a+b)*.5, 0, z, b-a-.003, .042, .08, m.pick(m.granite), .042)
            else:
                m.box((lo+hi)*.5, 0, z, hi-lo-.003, m.rand(.036, .05), .08, m.pick(m.granite), .043)
        for s in (-1, 1):
            m.box(s*.099, 0, z, .059, .029, .08, m.pick(("806f5b", "82786a", "73685c")), .036)
    for s in (-1, 1):
        with finish("Earth"):
            for i in range(9):
                m.rubble(s*m.rand(.179, .241), .018, m.rand(-.213, .213),
                         m.rand(.018, .046), m.rand(.023, .04), m.pick(m.moss))
            # Silt gathers against the masonry, away from the wheel tracks.
            for i in range(8):
                m.rubble(s*(.226+i*.032), .019, .242-.01*cos(i*2.7),
                         m.rand(.028, .045), m.rand(.052, .121), m.pick(m.moss+("675442", "706454")))


def verge():
    """Broken turf at the edge of a one-cell footprint."""
    with finish("Earth"):
        m.strip((-.501, 0, 0), (-.501, .057, 0), "75634b",
                [(0, .446), (1, .412)], 13, rough=.079, aspect=.928)
        for i in range(13):
            a = i*tau/13
            x, z = -.514+.362*cos(a), .349*sin(a)
            m.rubble(x, 0, z, m.rand(.068, .117), m.rand(.053, .116),
                     m.pick(("73634b", "5a533c", "78703f", "64643a")))
            for j in range(5):
                u, v = m.rand(-.081, .081), m.rand(-.065, .065)
                tip = (x+u, m.rand(.106, .219), z+v)
                root = (x, .039, z)
                elbow = (x+u*.36, tip[1]*.73, z+v*.49)
                m.face([root, (x+.034, .047, z), elbow, tip], m.pick(m.moss))


def sign():
    verge()
    # A low reading board tilted towards the road. Keep the seal and lettering
    # on the same plane as the parchment, clear of the lantern and cap rail.
    def board(x, v, lift=0):
        return x, .554+.8*v+.6*lift, .104-.6*v+.8*lift

    for side in (-1, 1):
        x = -.58+.239*side
        for z in (-.272, .279):
            m.box(x, .015, z, .189, .119, .178, m.pick(m.granite), .05)
            m.box(x, .129, z, .119, .053, .121, m.iron)
        m.box(x, .047, -.031, .133, .617, .137, m.wood)
        m.box(x, .166, -.031, .152, .064, .153, m.iron)
        m.beam((x, .154, -.272), (x, .549, -.03), .078, m.bark)
        m.beam((x, .154, .279), board(x, -.18, -.067), .086, m.post)
        m.beam(board(x, -.29, -.081), board(x, .291, -.081), .094, m.oak)
        for z in (-.272, .279):
            disc(x, .153, z+.056, .022, .014, m.brass, 6)
        m.rod((x-.079, .442, -.031), (x+.079, .442, -.031), .026, m.iron, 7)
    m.beam((-.819, .326, -.036), (-.341, .326, -.036), .077, m.bark)
    for j in range(3):
        m.box(-.556, .012, .093+.14*j, .361, .084-j*.009, .134, m.pick(m.granite), .045)

    # Hewn planks and a pair of iron end straps with brass studs.
    for i in range(6):
        x = -.881+.12*i
        m.beam(board(x, -.291, -.048), board(x, .292, -.048), .118, m.pick((m.oak, m.timber, m.wood)), .79)
    for side in (-1, 1):
        v = .297*side
        m.beam(board(-.967, v, -.023), board(-.192, v, -.023), .074, m.bark)
        x = -.58+.321*side
        m.beam(board(x, -.264, .007), board(x, .265, .007), .046, m.iron, .52)
        for t in (-.218, .219):
            m.rod(board(x, t, .014), board(x, t, .032), .019, m.brass, 7)

    # Curl the vellum around a top bar and leave its bottom edge ragged.
    edge = (-.223, -.197, -.219, -.182, -.215, -.224, -.222, -.198, -.221)
    for j in range(8):
        x = -.849+j*.067
        a, b = .018+.004*sin(j*1.7), .018+.004*sin((j+1)*1.7)
        m.face([board(x, edge[j], a), board(x+.067, edge[j+1], b),
                board(x+.067, .23, b), board(x, .23, a)], "d3b480")
    m.rod(board(-.864, .226, .031), board(-.298, .226, .031), .031, "e0b577", 9)
    for x in (-.864, -.298):
        m.rod(board(x-.009, .226, .031), board(x+.009, .226, .031), .034, m.brass, 7)
    for i, length in enumerate((.31, .428, .381, .418, .374, .235, .219, .193, .137)):
        x = -.803 if i else -.737
        v = .151-.034*i
        for a,b in ((0, .37), (.422, .72), (.751, 1)):
            m.face([board(x+a*length, v, .027), board(x+b*length, v-.004, .027),
                    board(x+b*length, v+.007, .027), board(x+a*length, v+.011, .027)],
                   "822e1b" if i == 0 else "4e3929")
    for x in (-.808, -.364):
        m.rod(board(x, -.167, .018), board(x, -.167, .046), .018, m.iron, 6)
    for s in (-1, 1):
        x = -.435+s*.054
        m.face([board(x-.023, -.265, .068), board(x+.024, -.251, .068),
                board(-.414, -.085, .044), board(-.46, -.085, .044)], "881e17")
    m.strip(board(-.435, -.098, .017), board(-.435, -.098, .091), "b12312",
            [(0, .068), (.4, .085), (.88, .082), (1, .063)], 13, rough=.046)
    m.rod(board(-.435, -.098, .09), board(-.435, -.098, .098), .041, "811e14", 9)
    for j in range(6):
        t = tau*j/6
        x, v = -.435+.046*cos(t), -.098+.046*sin(t)
        m.rod(board(x, v, .082), board(x, v, .098), .012, "da4823", 5)

    # A hooded lamp on its own mortised post, beside the message.
    x, z = -.113, .154
    m.box(x, .014, z, .171, .134, .219, m.pick(m.granite), .056)
    m.box(x, .122, z, .105, .334, .106, m.oak)
    m.box(x, .202, z, .126, .065, .13, m.iron)
    m.rod((x, .431, z), (x, .486, z), .105, m.iron, 8)
    with finish("Glow"):
        m.rod((x, .481, z), (x, .655, z), .082, "ffca63", 8)
    for j in range(4):
        t = tau*(j+.5)/4
        m.box(x+.083*cos(t), .477, z+.083*sin(t), .021, .185, .021, m.iron)
    m.strip((x, .646, z), (x, .752, z), m.iron, [(0, .105), (.24, .105), (1, .036)], 8)
    m.rod((x, .747, z), (x, .789, z), .029, m.brass, 7)


def lean_to():
    verge()
    # Leaning rain fly, a brush windbreak and a rolled blanket at the open side.
    for i in range(8):
        x = -.855+i*.099
        m.rod((x, .015, -.327), (x, m.rand(.271, .341), -.331), .055, m.post, 5)
    for i in range(5):
        m.box(-.492, .027, -.187+i*.12, .714, .047, .109, m.timber)
    for x in (-.844, -.154):
        m.rod((x, .044, .152), (x, .789, .152), .039, m.bark, 7)
        m.rod((x, .293, -.394), (x, .835, .238), .041, m.wood, 7)
        m.rod((x, .678, .168), (x, .012, .407), .013, m.oak, 5)
        for j in range(2):
            m.rod((x, .683+.027*j, .152), (x, .703+.027*j, .152), .056, "ceb683", 8)
    m.rod((-.925, .736, .144), (-.507, .684, .161), .039, m.oak, 6)
    m.rod((-.507, .684, .161), (-.083, .736, .144), .039, m.oak, 6)
    # Warped split shakes, overlapping at the knees of the rafters.
    with finish("Timber"):
        for i in range(8):
            x = -.882+.109*i
            def tile(t, extra):
                return (x, .298+t*.527-.054*sin(i*tau/15)+extra, -.366+t*.607)
            m.beam(tile(0, -.031), tile(1, -.031), .115, m.post, .374)
            for j in range(3):
                m.shingle(tile((j+1)/3, .011), tile((j-.094)/3, m.rand(.031, .056)),
                          .108, m.pick(("937355", "866c4e", "776450", "675340")))
        m.beam((-.927, .788, .242), (-.507, .729, .248), .087, m.bark)
        m.beam((-.507, .729, .248), (-.08, .805, .242), .087, m.bark)
        for s in (-1, 1):
            x = -.502+s*.344
            m.beam((x, .467, .155), (x-s*.207, .737, .154), .058, m.post)
            # The guy line pulls the ends into the pegs at either corner.
            m.rod((x, .821, .247), (x+s*.051, .071, .407), .012, "b69a66", 5)
            m.rod((x+s*.051, .015, .408),(x+s*.064,.144,.419),.024,m.wood,5)
    m.barrel(-.233, .236, .131, .068)
    m.strip((-.79, .174, .237), (-.436, .178, .237), "676646",
            [(0,.106),(.208,.091),(.423,.112),(.596,.098),(.848,.088),(1,.106)],8,rough=.084)
    for j in range(5):
        x = -.789+.068*j
        m.face([(x,.154,.318),(x-.014,.064,.412),(x+.076,.048,.383),(x+.068,.149,.322)],
               "847e51" if j%2 else "6b6245")
    for x in (-.719, -.501):
        m.rod((x, .182, .237), (x+.041, .182, .237), .114, m.bark, 8)
    # Stacked firewood behind the roll and brushwood woven between two stakes.
    for i in range(6):
        y = .137+.084*(i//3)
        u = -.694+.103*(i%3)+.053*(i//3)
        end = m.rand(.027, .071)
        m.strip((u, y, -.248), (u+.014, y, end), m.bark,[(0, .048), (1, .054)], 6, rough=.113)
        m.rod((u+.014, y, end), (u+.014, y, end+.013), .044, m.heart, 6)
    for x in (-.856, -.163):
        for z in (-.124, .016):
            m.rod((x, .021, z), (x, .471+z*.91, z), .026, m.bark, 6)
        for j in range(6):
            y = .112+.046*j
            start = (x, y, -.324)
            for i, z in enumerate((-.124, .016, .149)):
                next_point = (x+.029*(-1)**(j+i), y+.009*sin(j*4+i), z)
                m.rod(start, next_point, .024, m.pick((m.oak, m.wood, m.timber)), 5)
                start = next_point


MODELS = {
    "quest.guard": partial(guard, amber, 8, quest=True),
    "quest.gate": partial(gate, amber, 8, quest=True),
    "sign": sign,
    "loot.lean-to": lean_to,
}
for colour, (tint, sides) in families.items():
    MODELS["keymaster."+colour] = partial(tent, tint, sides)
    MODELS["magi.window."+colour] = partial(window, tint, sides)
    MODELS["magi.eye."+colour] = partial(eye, tint, sides)
    MODELS["border.gate."+colour] = partial(gate, tint, sides)
    MODELS["border.guard."+colour] = partial(guard, tint, sides)
