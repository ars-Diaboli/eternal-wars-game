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


def key(x, y, z, r, n):
    """The bow, neck and bit of a gilded key hanging upright."""
    for i in range(n):
        def at(j):
            a = j*tau/n
            return (x+sin(a)*r, y-cos(a)*r, z)
        m.rod(at(i), at(i+1), r*.186, gold, 6)
    m.rod((x, y-.895*r, z), (x, y-3.368*r, z), .225*r, gold)
    for h in (1.423, 2.891, 3.325):
        m.rod((x-.312*r, y-h*r, z), (x+.78*r, y-h*r, z), .136*r, gold, 6)


def key_counter(pigment):
    """Waxed rain fly over the lock keeper's desk, pulled down at the front stays."""
    for s in (-1, 1):
        x = .37+.361*s
        # A braced ridge against the pavilion takes the pull from the guy ropes.
        m.rod((x, .044, -.308), (x, 1.078, -.316), .033, m.bark, 7)
        m.beam((x, .783, -.308), (x-.148*s, 1.004, -.316), .045, m.post)
        m.box(x, .012, .578, .131, .109, .134, m.pick(m.granite), .046)
        m.rod((x, .071, .578), (x+.019*s, .881, .614), .036, m.post, 7)
        m.rod((x+.019*s, .764, .614), (x+.019*s, .809, .614), .043, m.iron)
        m.beam((x, .57, .586), (x-.163*s, .756, .607), .037, m.timber)
        peg = (x+.144*s, .067, .877)
        m.rod((peg[0], .006, peg[2]), (peg[0]+s*.021, .147, peg[2]+.021), .023, m.wood, 5)
        m.cords((x+.019*s, .808, .614), peg)
    m.rod((-.062, .746, .604), (.799, .746, .604), .033, m.bark)
    m.rod((-.074, .993, -.31), (.803, .993, -.31), .037, m.post)

    def canvas(u, v, hem=0):
        sag = sin(tau*.5*v)
        seam = sin(tau*2.5*u)**2
        x = .37+(u-.5)*(.823-.041*sag)
        # The right-hand corner is reefed higher over the open ledger.
        y = 1.029-.24*v-.109*sag-.036*seam-.019*sin(u*tau*.5)
        tuck = u*u*v**3
        return x, y+.113*tuck-hem*(.062+.048*seam), -.322+.967*v+.032*hem-.082*tuck

    for i in range(25):
        a, b = i/25, (i+1)/25
        linen = m.pick(("ccac76", "cba976", "c7a576"))
        for j in range(6):
            u, v = j/6, (j+1)/6
            panel = [canvas(a, u), canvas(a, v), canvas(b, v), canvas(b, u)]
            # Narrow woven selvedge on the outside panels.
            tint = pigment if i in (1, 23) else ("a98959" if i < 5 or i > 19 else linen)
            m.face(panel, tint, (.91 if i%5 else .77) * (1-.24*v**3))
            m.face(panel[::-1], tint, .55)
        for top, bottom, tint in ((0, .72, pigment), (.72, 1, "b99054")):
            hem = [canvas(a, 1, top), canvas(a, 1, bottom), canvas(b, 1, bottom), canvas(b, 1, top)]
            m.face(hem, tint, .69)
    # A rolled storm flap hangs from the last two gores, lashed at either end.
    def fold(u):
        x, y, z = canvas(u, 1)
        return x, y-.048, z+.062
    with finish("Weathered"):
        for i in range(7):
            t = .49+i*.073
            m.rod(fold(t), fold(t+.073), .051, "b39766", 7)
        for u in (.57, .92):
            m.rod(fold(u-.019), fold(u+.019), .059, "5e4035", 7)
            m.rod(canvas(u, .807), fold(u), .014, "694939", 5)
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


def tent(pigment, n):
    """The tent faces its outdoor counter on the south-east service square."""
    x, z = -.033, -.467
    linen, leather = "c9ae80", "674635"
    dye = 1.07 if pigment == families["black"][0] else .56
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
                if u > -.115 and v > -.181:
                    continue
                for j in range(5):
                    d = a+m.rand(-1.18, 1.18)
                    tip = (u+.078*sin(d), m.rand(.109, .208), v+.091*cos(d))
                    m.face([(u-.021, .034, v), (u+.028, .038, v), tip], m.pick(m.moss))

    # Each gore dips between the stitched ribs and narrows around a brass cap.
    # An offset centre pole pulls the roof taut on one side of the door.
    mast = -.174
    def rim(i, y, radius):
        a = i*tau/16
        return x+.828*radius*sin(a), y, z+.405*radius*cos(a)

    def eave(i):
        return .794+.014*cos(i*tau/8)-.039*sin(i*tau/2)**2

    def canopy(i, t):
        trough = sin(i*tau/2)**2
        scale = .079+.922*(1-t)**1.493
        height = eave(i)*(1-t)+1.472*t-.225*trough*t*(1-t)
        u, y, v = rim(i, height, scale)
        return u+(mast-x)*t, y, v

    def skirt(i, t):
        # Wide wet hems break the regularity of the ground line.
        fluting = (.025+.026*(1-t))*cos(2*tau*i+t)
        radius = .909+fluting+.065*(1-t)**3
        return rim(i, (.046+.016*sin(i*tau))*(1-t)+eave(i)*t, radius)

    def valance(i, t):
        return rim(i, eave(i)-t*(.079+.042*sin(i*tau/2)**2), 1.004+.013*t)

    for i in range(16):
        for j in range(6):
            a, b = i+j/6, i+(j+1)/6
            for k in range(7):
                lo, hi = k/7, (k+1)/7
                # Dust at the eaves and one re-sewn gore at the windward shoulder.
                repair = i in (10, 11) and (k < 3 or k == 3 and j < 3)
                cloth = "9a7350" if repair else ("816449" if k == 0 else pigment)
                fade = (.73 if k == 1 else .94) - .16*sin(a*tau/2)**2
                m.face([canopy(a, lo), canopy(b, lo), canopy(b, hi), canopy(a, hi)],
                       cloth, (.78 if cloth != pigment else dye)*m.rand(.87, 1.03)*fade)
            for top, bottom, tint in ((0, .61, pigment), (.61, .78, leather), (.78, 1, linen)):
                m.face([valance(a, bottom), valance(b, bottom), valance(b, top), valance(a, top)],
                       tint, dye if tint == pigment else .87)
            if i >= 3:
                for k in range(5):
                    lo, hi = k/5, (k+1)/5
                    m.face([skirt(a, lo), skirt(b, lo), skirt(b, hi), skirt(a, hi)],
                           pigment if k else leather, dye*m.rand(.63, .82))
        if i%2 == 0:
            for k in range(7):
                m.rod(canopy(i, k/7), canopy(i, (k+1)/7), .009, "aa875f", 4)
            m.rod(rim(i, .027, .906), rim(i, eave(i), .941), .032, m.post, 6)
        if i in (0, 4, 6, 8, 10, 12, 14):
            peg = rim(i, .038, 1.105)
            m.rod(peg, rim(i, .166, 1.127), .026, m.wood, 5)
            m.cords(rim(i, eave(i), 1), rim(i, .091, 1.113), .013)

    # Recessed opening and two curtains, gathered tightly around the jambs.
    m.box(.311, .031, -.302, .752, .697, .054, "231d20")
    for s in (-1, 1):
        def curtain(u, t):
            draw = .077+.163*(1-t)+.137*sin(t*tau*.5)**4
            offset = draw+(.389-draw)*u
            pleat = sin(2*tau*u+.74*t)*(.014+.035*abs(t-.39))
            return .342+s*offset, .047+.706*t, -.091-.121*(.47+s*offset)**2+pleat
        for k in range(8):
            lo, hi = k/8, (k+1)/8
            for j in range(9):
                a, b = j/9, (j+1)/9
                m.face([curtain(a, lo), curtain(b, lo), curtain(b, hi), curtain(a, hi)][::s],
                       pigment, dye*m.rand(.84, 1.08))
            m.rod(curtain(0, lo), curtain(0, hi), .016, linen, 5)
        m.rod(curtain(0, .416), curtain(1, .416), .022, m.brass, 6)

    # Hammered socket, faceted beacon and an embroidered pennon on the peak.
    m.rod((mast, .01, z), (mast, 1.68, z), .041, m.post)
    m.strip((mast, 1.395, z), (mast, 1.569, z), m.brass,
            [(0, .144), (.18, .148), (.39, .102), (1, .051)], 12, aspect=.758)
    jewel(mast, z, 1.553, .086, pigment, n)
    m.rod((mast, 1.719, z), (mast, 2.084, z), .018, m.brass)
    def pennon(t, v):
        return (mast+.591*t, 2.057-.227*v*(1-t)-.097*t+.034*sin(t*tau),
                z+.098*sin(.83*t*tau)+.044*t*v)
    for i in range(10):
        a, b = i/10, (i+1)/10
        for u, v, tint in ((0, .14, linen), (.14, 1, pigment)):
            ribbon = [pennon(a, u), pennon(a, v), pennon(b, v), pennon(b, u)]
            m.face(ribbon, tint)
            m.face(ribbon[::-1], tint, .74)

    # Raised enamel plaque on iron-bound oak. Polygonal key bows match the locks.
    px, pz = -.487, .504
    m.box(px, .178, pz, .554, .711, .111, m.bark)
    m.box(px, .223, pz+.052, .479, .647, .061, pigment)
    for s in (-1, 1):
        post = px+s*.291
        m.box(post, 0, pz, .157, .184, .176, m.pick(m.granite), .049)
        m.box(post, .114, pz, .082, .891, .117, m.post)
        m.beam((post, .068, pz-.261), (post, .491, pz), .061, m.wood)
        for y in (.22, .804):
            m.box(post, y, pz, .113, .067, .138, m.iron)
            disc(post, y+.034, pz+.068, .025, .019, m.brass, 6)
        m.beam((px+s*.376, .875, pz), (px, 1.108, pz), .078, m.wood, 1.96)
        m.beam((px+s*.356, .884, pz+.069), (px, 1.102, pz+.069), .024, m.brass)
        m.face([(px, .855, pz+.012), (post, .855, pz+.012), (px, 1.09, pz+.012)][::s], m.post)
        m.barrel(px+s*.159, .143, .124, .051)
    for h in (.18, .848):
        m.box(px, h, pz+.063, .586, .058, .069, m.timber)
    with finish("Alloy"):
        key(px, .702, pz+.191, .119, n)
        m.rod((px, .818, pz+.191), (px, .892, pz+.071), .021, bronze, 6)
        m.rod((px, .528, pz+.073), (px, .528, pz+.191), .022, bronze, 6)
    # A lit travelling lamp on the shadowed side of the doorway.
    m.beam((.733, .652, -.373), (.772, .652, -.138), .048, m.bark)
    m.rod((.759, .539, -.151), (.759, .673, -.151), .018, m.iron, 5)
    m.strip((.759, .487, -.151), (.759, .58, -.151), m.iron,
            [(0, .102), (.21, .111), (1, .034)], 6)
    with finish("Glow"):
        m.rod((.759, .321, -.151), (.759, .487, -.151), .074, "ffbf61", 6)
    for i in range(4):
        a = i*tau/4+tau/8
        m.box(.759+.074*cos(a), .313, -.151+.074*sin(a), .018, .192, .022, m.iron)
    m.rod((.759, .289, -.151), (.759, .329, -.151), .089, m.iron, 6)
    key_counter(pigment)


def eye_inlay(x, y, z, radius, tilt, pigment, n):
    """The same leaded rose sits flat in the pavement and tilted in the viewing arch."""
    def point(a, b, d):
        return x+a*radius, y+radius*(b*cos(tilt)+d*sin(tilt)), z+radius*(d*cos(tilt)-b*sin(tilt))
    def ring(t, r, d):
        return point(r*cos(t), r*sin(t), d)

    # Jewel-coloured lights separated by dark lead cames, with a burnished rim.
    m.rod(point(0, 0, -.082), point(0, 0, -.017), 1.074*radius, ink, 20)
    for i in range(20):
        a, b = tau*i/20, tau*(i+1)/20
        # Set each bevel into its lead socket. The ridges catch light on opposite
        # sides of the rose while the narrow seams stay in shadow.
        c = pigment if i%5 else "45605a"
        mid = (a+b)/2
        root = ring(mid, .389, -.011)
        left, right = ring(a+.029, .812, -.01), ring(b-.029, .812, -.01)
        tip = ring(mid, 1.006, -.004)
        ridge = ring(mid, .764, .054+.012*cos(i*2.7))
        m.face([root, left, ridge], c, .76)
        m.face([root, ridge, right], c, .5)
        m.face([left, tip, ridge], c, 1.12)
        m.face([right, ridge, tip], c, .71)
        with finish("Alloy"):
            m.face([ring(a-.016, .487, .007), ring(a-.021, .841, .016),
                    ring(a+.021, .841, .016), ring(a+.016, .487, .007)], "403932")
            for t, u, v, w in ((a+.017, .81, (a+b)/2, 1.005), ((a+b)/2, 1.005, b, .81)):
                m.face([ring(t, u-.023, 0), ring(t, u+.023, 0), ring(v, w+.023, 0),
                        ring(v, w-.023, 0)], bronze)
            for r, h, u, k, tint in ((1.014, 0, 1.044, .073, "574330"),
                                     (1.044, .073, 1.091, .065, bronze if i%4 else "647267"),
                                     (1.091, .065, 1.113, -.055, "503d32")):
                m.face([ring(a, r, h), ring(a, u, k), ring(b, u, k), ring(b, r, h)], tint)
    # Curved ivory panels fitted between two separate bevels of the bezel.
    def lid(i, side, r, depth):
        t = i/6-1
        return point(t*r, side*.565*(1-abs(t)**1.57)*r, depth)
    for i in range(12):
        corners = [lid(j, s, 1, .008) for j, s in ((i, 1), (i, -1), (i+1, -1), (i+1, 1))]
        m.face(corners[1:] if i == 0 else corners[:3] if i == 11 else corners, "ddd1aa", m.rand(.81, 1))
        for s in (-1, 1):
            with finish("Alloy"):
                for r, u, h, k, tint in ((.889, .946, .012, .064, bronze), (.946, 1.014, .064, .005, m.brass)):
                    m.face([lid(i, s, r, h), lid(i+1, s, r, h), lid(i+1, s, u, k), lid(i, s, u, k)][::s],
                           tint, m.rand(.77, 1.14))
    # Preserve the polygonal cut of the key family around the dark pupil.
    m.rod(point(0, 0, .009), point(0, 0, .027), .468*radius, ink, 16)
    for i in range(16):
        a, b = tau*i/16, tau*(i+1)/16
        m.face([ring(a+.114, .15, .076), ring(a, .428, .028), ring(b, .428, .028), ring(b+.114, .15, .076)],
               pigment, m.rand(.54, 1.23))
    with finish("Alloy"):
        m.rod(point(0, 0, .062), point(0, 0, .083), .303*radius, gold, n)
    m.rod(point(0, 0, .082), point(0, 0, .095), .154*radius, "161623", 10)
    with finish("Glow"):
        m.rod(point(-.093, .077, .094), point(-.093, .077, .106), .061*radius, "dbefec", 6)


def eye_plinth(pigment):
    """Settled voussoirs and patches of earth flush with the road."""
    with finish("Earth"):
        m.strip((0, 0, 0), (0, .035, 0), "605440", [(0, .469), (1, .431)], 18, rough=.047)
    m.rod((0, 0, 0), (0, .044, 0), .401, ink, 18)
    for i in range(16):
        a, b = i*tau/16, (i+m.rand(.9, .978))*tau/16
        h, r = m.rand(.062, .08), m.rand(.418, .467)
        chip = .053 if i in (2, 7, 11) else m.rand(.008, .024)
        def block(t):
            corner = chip if t == a else .012
            return [(d*cos(t), y, d*sin(t)) for d, y in (
                (.35, .027), (r, .011), (r, h-.031), (r-corner, h), (.351, h-.006))]
        left, right = block(a), block(b)
        tint = m.pick(m.granite)
        for j in range(5):
            m.face([left[j-1], left[j], right[j], right[j-1]], tint, m.rand(.76, 1.16))
        m.face(left[::-1], tint)
        m.face(right, tint)
        if i%4 == 0:
            with finish("Alloy"):
                m.rod((.367*cos(a), h, .367*sin(a)), (.43*cos(a), h, .43*sin(a)), .014, m.brass, 5)
        if i in (1, 2, 6, 8, 11, 12, 13):
            with finish("Earth"):
                for j in range(3):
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
        m.beam(point(a, .398, .023), point(b, .398, .023), .094, m.pick(m.granite), 1.49)
        with finish("Alloy"):
            m.beam(point(a, .36, .094), point(b, .36, .094), .037,
                   "627264" if i in (2, 5, 6, 12, 14) else bronze)
            if i%5 == 0:
                m.beam(point(a, .348, .083), point(a, .445, .083), .044, m.brass)
    for s in (-1, 1):
        # The arch follows the tilt of the glazing, returning to the sill behind it.
        def arch(t):
            h = .562*t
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
    jewel(0, -.853, 1.556, .09, pigment, n)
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
    return point(0, 0, .052) + (.317, tilt)


def viewing_dial(pigment, n):
    """A pivoted sight points to the engraved brass scale on a ring of twelve stones."""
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
    m.strip((0, .091, z), (0, .421, z), "736957",
            [(0, .298), (.24, .316), (.39, .244), (.82, .208), (1, .354)], 12)
    m.strip((0, .389, z), (0, .468, z), m.iron,
            [(0, .348), (.59, .388), (.8, .373), (1, .318)], 24)
    m.rod((0, .457, z), (0, .479, z), .291, "373c35", 24)
    with finish("Alloy"):
        for i in range(24):
            a = tau*i/24
            r = .268 if i%3 else .221
            m.beam((r*sin(a), .479, z+r*cos(a)), (.314*sin(a), .479, z+.314*cos(a)),
                   .012 if i%3 else .023, "5f5140" if i%3 else bronze)
        a = n*.293
        x, v = .266*cos(a), .266*sin(a)
        m.beam((-x, .506, z-v), (x, .506, z+v), .042, m.brass)
        for s in (-1, 1):
            m.strip((s*x, .481, z+s*v), (s*x, .591, z+s*v), bronze,[(0, .049), (.43, .025), (1, .039)], 7)
    m.rod((0, .476, z), (0, .539, z), .086, m.brass, 10)
    jewel(0, z, .525, .038, pigment, n)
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

    slate = {"dd3931": "a63e36", "3ab653": "3f8954", "4277ef": "4669ab",
             "262433": "33313d", amber: "af6b38"}[pigment]
    # Compensate for the transverse stretch on a three-cell crossing.
    def at(side, u, t, lip=0):
        # A slight bellcast over the lowest course sheds water clear of the arms.
        r = .122-.091*t+.009*(1-t)**5+lip
        a = side*tau/4
        return (x+r*(cos(a)-u*sin(a)), .823+t*(.239 if quest else .348),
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
        face = panel(0, .482, .179, .365 if quest else .252, width=.646)
        def mounted(u, v, d):
            dx, y, z = face(u, v, d)
            return x+s*dx, y, z*s
        # Overhanging stone brow and recessed mounts frame the emblem.
        for j in (-1, 1):
            for i in range(5):
                m.box(x+.113*j, .149+.111*i, s*.184, .045, .109,
                      .131-.012*i, m.pick(stone), .026)
        with finish("Alloy"):
            m.box(x, .283, s*.151, .158, .358, .079, m.pick(steel))
            (writ if quest else escutcheon)(mounted, pigment, n)
        with finish("Earth"):
            for j in range(5):
                m.rubble(x+m.rand(-.094, .094), .006, s*m.rand(.183, .248),
                         m.rand(.032, .046), m.rand(.047, .124), m.pick(m.moss))
    gate_roof(x, pigment, quest)


def gate(pigment, n, quest=False):
    """Permanent paired gatehouses flank a worn sill. Nothing bridges the rider lane."""
    for s in (-1, 1):
        gate_jamb(.35*s, pigment, n, quest)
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
    # Irregular flagstones bedded into the verge. The iron shoes on the stays
    # are anchored below the paving and the oak decays at the water line.
    for s in (-1, 1):
        x = -.5+s*.299
        for z in (-.269, .283):
            m.box(x, .018, z, .197, m.rand(.12, .16), .186, m.pick(m.granite), .085)
            m.box(x, .117, z, .088, .088, .092, m.iron, .028)
        m.rod((x, .177, .284), (x, .177, .335), .022, m.brass, 6)
        for y in (.22, .774):
            disc(x, y+.031, .028, .021, .015, m.brass, 6)
    for j in range(3):
        m.box(-.504, .01, .083+.141*j, .377-.021*j, .079-j*.009, .138, m.pick(m.granite), .064)
    # Roofed notice board with a folded parchment, wax seal and a shaded lamp.
    for s in (-1, 1):
        x = -.5+s*.299
        m.box(x, .009, -.038, .145, .195, .174, m.pick(m.granite), .046)
        m.box(x, .132, -.038, .091, .765, .104, m.wood)
        m.beam((x, .177, .283), (x, .471, -.038), .062, m.bark)
        for y in (.22, .774):
            m.box(x, y, -.038, .115, .052, .141, m.iron)
        m.beam((x, .13, -.284), (x, .47, -.038), .068, m.post)
    for j in range(4):
        m.box(-.5, .316+j*.132, -.016, .761, .129, .059, m.pick((m.oak, m.timber, m.wood)))
    m.box(-.5, .851, -.036, .827, .082, .133, m.bark)
    m.roof(-.5, -.029, .886, .433, .94, .203, ("655343", "6e5f50", "56473e", "896c52"))
    for s in (-1, 1):
        x = -.5+s*.299
        m.box(x, .89, -.03, .081, .211, .107, m.post)
        for v in (-1, 1):
            m.beam((x, .824, -.03), (x, .936, -.03+.18*v), .048, m.bark)
        # A pair of broken ivy runners spreading up the damp struts.
        with finish("Earth"):
            for j in range(10):
                y = .126+.029*j
                u = x+.046*sin(j*.91)
                z = .31-j*.032
                reach = .067*(-1)**j
                m.face([(u, y, z), (u+.68*reach, y+.022, z-.024),
                        (u+reach, y+.009, z+.011), (u+.39*reach, y-.019, z+.024)][::(-1)**j],
                       m.pick(m.moss))
    # A curled decree with a broken wax seal.
    fold = []
    for i in range(7):
        x = -.788+i*.071
        z = .057+.014*sin(i*1.41)
        fold.append(((x, .364+m.rand(-.028, .022), z), (x, .791, .046+.009*sin(i*1.41))))
    for a, b in zip(fold, fold[1:]):
        m.face([a[0], b[0], b[1], a[1]], ivory)
    for y in (.349, .802):
        m.rod((-.796, y, .064), (-.34, y, .064), .028, "dfb875", 6)
    for j in range(4):
        w = m.rand(.151, .299)
        m.face([(-.733, .702-j*.048, .079), (-.733+w, .706-j*.048, .079),
                (-.742+w, .725-j*.048, .079), (-.74, .718-j*.048, .079)], m.bark)
    disc(-.439, .443, .061, .067, .031, "852914", 9)
    disc(-.439, .443, .09, .044, .014, "b03a23", 7)
    x = -.218
    m.beam((x, .857, -.023), (x, .857, .272), .061, m.post)
    m.rod((x, .714, .219), (x, .846, .219), .021, m.iron, 5)
    m.strip((x, .639, .219), (x, .756, .219), m.iron, [(0, .126), (.2, .126), (1, .043)], 6)
    m.rod((x, .441, .219), (x, .491, .219), .108, m.iron, 6)
    for i in range(4):
        a = i*tau/4+tau/8
        m.box(x+.089*cos(a), .483, .219+.089*sin(a), .024, .176, .026, m.iron)
    with finish("Glow"):
        m.rod((x, .486, .219), (x, .641, .219), .081, "ffc66a", 6)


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
    m.rod((-.925, .736, .144), (-.083, .736, .144), .039, m.oak)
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
        m.beam((-.927, .788, .242), (-.08, .805, .242), .087, m.bark)
        for s in (-1, 1):
            x = -.502+s*.344
            m.beam((x, .467, .155), (x-s*.207, .737, .154), .058, m.post)
    m.barrel(-.233, .236, .131, .068)
    m.strip((-.79, .182, .237), (-.436, .182, .237), "767454",
            [(0, .113), (.44, .101), (1, .108)], 8, rough=.084)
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
