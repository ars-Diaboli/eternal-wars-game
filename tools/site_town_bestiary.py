"""Bestiary town architecture. See docs/content/faction-art.md."""
from math import cos, sin, tau

from site_architecture import bone, bridge, drum, horn, lancet, lantern, shadow, shell, swamp, taper
from site_art import finish, m


def bestiary_marsh():
    # Narrow channels cut the peat between the sky wells and the low stone banks.
    outline = [(.653, 1.956), (.653, 3.08), (1.51, 3.08), (3.08, 1.505),
               (3.08, -1.505), (1.505, -3.08), (-1.505, -3.08), (-3.08, -1.505),
               (-3.08, 1.505), (-1.51, 3.08), (-.653, 3.08), (-.653, 1.956)]
    with finish("Earth"):
        for i in range(len(outline)):
            a, b = outline[i-1], outline[i]
            p = (a[0], .093, a[1])
            q = (b[0], .093, b[1])
            if i not in (1, 11):
                pivot = (0, .138, 0)
                if i in (2, 10):
                    pivot = (.653 if i == 2 else -.653, .093, 1.956)
                m.face([p, q, pivot], "294339")
            m.face([q, p, (a[0], -.52, a[1]), (b[0], -.52, b[1])], "48533b")
        for s in (-1, 1):
            m.face([(s*.653, .093, 1.956), (s*1.51, .093, 3.08), (0, .138, 0)][::s], "334638")
        for i in range(38):
            t = i*tau/38
            r = 2.894/max(abs(cos(t)), abs(sin(t)), (abs(cos(t))+abs(sin(t)))/1.452)
            x, z = r*cos(t), r*sin(t)
            if abs(x)<.876 and z>0:
                continue
            h = m.rand(.173, .598)
            m.rubble(x, .054, z, .322, h, m.pick(("485742", "3b5848", "596141")))
            m.rubble(x, h*.633, z, .276, .283, m.pick(m.moss))
            for j in range(7):
                u, v = x+m.rand(-.114, .117), z+m.rand(-.125, .123)
                m.face([(u-.034, .131, v), (u+.065, .134, v),
                        (u+m.rand(-.181, .174), h+m.rand(.162, .384), v+.036)], m.pick(m.moss))
    # Egg clusters in stone-lined pools, with a damp broken rim.
    for x, z, r in ((-1.11, 1.419, .461), (-1.734, 1.851, .339), (1.278, .348, .434)):
        drum(x, z, .111, .078, r, "203f3e", 13)
        for i in range(12):
            t = i*tau/12
            m.rubble(x+r*cos(t), .084, z+r*sin(t), r*.281, m.rand(.162, .31),
                     m.pick(("78916e", "6e7960", "939576")))
        for i in range(5):
            a = i*tau/5
            with finish("Glow"):
                m.stone(x+.412*r*cos(a), .137, z+.412*r*sin(a), r*m.rand(.198, .291),
                        r*m.rand(.542, .869), m.pick(("589e8c", "4ccfb5", "88d8bf")), 1, 6)


def bestiary_reeds(x, z, height, radius, rise):
    """Overlapping skirts of thatch, ragged along the exposed hem."""
    colours = ("9a7541", "937146", "88643f", "b7925c", "af8242")
    for j in range(3):
        base = height+rise*j*.275
        r = radius*(1-j*.286)
        for i in range(19):
            a, b = i*tau/19+j*.117, (i+1)*tau/19+j*.117
            def point(t, d, h):
                return x+cos(t)*d, h+.036*cos(t*3), z+sin(t)*d
            p, q = point(a, r, base), point(b, r, base)
            u = point(a, r-.358*radius, base+rise*.416)
            v = point(b, r-.358*radius, base+rise*.416)
            m.face([p, u, v, q], m.pick(colours))
            m.face([p, point((a+b)*.5, r*.983, base-m.rand(.048, .146)), q], m.pick(colours))
    drum(x, z, height+rise-.131, .226, .094, m.bark, 7)


def bestiary_hut(x, z, radius):
    for i in range(7):
        a = i*tau/7
        u, v = radius*cos(a), radius*sin(a)
        taper((x+.873*u, .023, z+.873*v), (x+.744*u, 1.14, z+.744*v), .048, .036, m.post, 5)
    drum(x, z, .451, .139, radius, m.timber, 10)
    drum(x, z, .578, .477, radius*.716, m.post, 10)
    bestiary_reeds(x, z, 1.052, radius*1.031, radius*.687)
    m.box(x, .568, z+.692*radius, .281, .421, .05, shadow)
    lantern(x, .592, z+.728*radius, .094, "ffad57")


def bestiary_acropolis():
    # A longhouse on the broken arcade. Deep reveals separate the arches from
    # the filled-in gallery underneath the platform.
    x, z = 1.596, -1.587
    m.box(x, .061, z-.244, 2.011, 1.082, 1.154, "4c5141")
    for i in range(5):
        u = x-.982+.491*i
        taper((u, .056, -.754), (u+.034, 1.136, -.787), .115, .089, swamp.wall, 7)
        for y in (.16, .736, 1.064):
            drum(u, -.767, y, .085, .137, swamp.trim, 7)
        if i:
            m.arch(u-.241, .819, -.761, .222, 7, ("839075", "b6af81", "999877"), .118)
    m.box(x, 1.108, z, 2.181, .179, 1.698, swamp.wall)
    m.box(x, 1.266, z, 2.206, .089, 1.748, swamp.trim)
    m.box(x, 1.327, z, 1.865, .821, 1.366, m.post)
    for s in (-1, 1):
        for j in range(7):
            v = z-.806+j*.264
            a = (x+s*1.061, 2.063, v)
            b = (x+s*.526, 2.367, v)
            c = (x, 2.9+.084*cos(5*v), v)
            m.rod((x+s*.896, 1.321, v), (x+s*.858, 2.257, v), .047, m.bark, 5)
            m.rod(a, b, .043, m.timber, 4)
            m.rod(b, (x-s*.167, c[1]+.164, v), .048, m.timber, 5)
            if j:
                for k, (p, q) in enumerate(((a, b), (b, c))):
                    m.face([p, q, last[k+1], last[k]][::-s], m.pick(("9c743d", "876241", "a88753")))
                for k in range(7):
                    w, h = v-.041*k, m.rand(1.886, 2.067)
                    u = x+s*1.061
                    m.face([(u, 2.091, w), (u, 2.083, w-.053),
                            (u+s*.024, h, w-.032)][::s], m.pick(("796036", "bd9347")))
            last = a, b, c
    m.face([(x-.893, 2.111, -.896), (x+.893, 2.111, -.896), (x, 2.887, -.896)], m.bark)
    m.box(x, 1.376, -.851, .604, .899, .075, shadow)
    for s in (-1, 1):
        horn(x+s*.556, 1.546, -.791, -s, 1.09, bone)
        lantern(x+s*.419, 1.831, -.694, .081, "ffc172")
        shell(x+s*.725, 1.494, -.649, .292)
        horn(x+s*.932, 1.308, -.656, s, .817, bone)
    for j in range(10):
        m.box(x, .082, .254-j*.102, .583, .221+.119*j, .13, swamp.wall, .023)
    for s in (-1, 1):
        m.rod((x+s*.333, .419, .254), (x+s*.333, 1.551, -.694), .039, m.timber, 5)
        for j in range(4):
            drum(x+s*.333, .254-.313*j, .131+.314*j, .359+.071*j, .047, m.post, 5)
        for j in range(6):
            v = z-.744+.274*j
            m.beam((x+s*.934, 1.335, v), (x+s*.938, 1.793, v), .047, m.post)
            m.beam((x+s*.934, 1.734, v), (x+s*.934, 1.734, v+.286), .041, m.timber)
        u = x+s*.592
        m.face([(u-.121, 2.121, -.737), (u-.068, 1.623, -.731),
                (u+.111, 1.712, -.759), (u+.126, 2.121, -.737)], "763327")


def bestiary_totem():
    # Carved throat folds, raised lids, a scaled coil and a fanged crown.
    x, z = -.199, -.511
    green = ("777951", "7f8862", "7d8257", "a5986d")
    drum(x, z, .056, .609, .726, "626748", 14)
    for i in range(11):
        a = tau*i/11
        u, v = x+.709*cos(a), z+.709*sin(a)
        drum(u, v, .051, .64, .095, "acac88", 6)
        drum(u, v, .56, .139, .149, swamp.trim, 6)
    drum(x, z, .679, .127, .864, swamp.wall, 14)
    m.strip((x, .779, z), (x, 3.585, z), "595d41",
            [(0, .556), (.182, .33), (.711, .243), (1, .162)], 12, rough=.079)
    for i in range(39):
        def coil(t):
            a = t*.418
            r = .487-.0046*t
            return x+r*cos(a), .804+.069*t, z+r*sin(a)
        u, v = coil(i), coil(i+1)
        m.rod(u, v, .148, m.pick(green), 8)
        m.strip(u, v, "bbb38b", [(.716, .157), (.841, .148)], 7)
    for i in range(4):
        m.rod((x, 1.594+.069*i, z+.29), (x, 1.668+.071*i, z+.29),
              .301+i*.043, m.pick(green), 10)
    m.strip((x, 1.834, z+.181), (x, 2.069, z+.285), "a6a67d",
            [(0, .453), (.317, .524), (.736, .474), (1, .357)], 10, aspect=.797)
    m.rod((x-.311, 1.894, z+.559), (x+.311, 1.894, z+.559), .024, shadow)
    for s in (-1, 1):
        u = x+s*.263
        m.stone(u, 1.949, z+.339, .223, .309, green[1], n=8)
        m.rod((u, 2.082, z+.431), (u, 2.082, z+.567), .096, m.brass)
        m.rod((u, 2.088, z+.558), (u, 2.088, z+.584), .052, shadow)
        m.beam((u-s*.127, 2.084, z+.561), (u+s*.116, 2.223, z+.492), .076, green[1])
        m.beam((x+s*.301, 1.897, z+.559), (x+s*.391, 1.739, z+.401), .052, "4c5141")
        taper((u, 2.009, z+.164), (x+s*.573, 1.402, z+.17), .155, .083, green[0])
    # The upper serpent has an open jaw above the elder's head.
    m.strip((x-.221, 3.287, z-.139), (x+.028, 3.844, z+.123),
            green[1], [(0, .166), (.53, .231), (1, .183)], 10)
    a, b = (x-.148, 3.796, z+.059), (x+.513, 3.971, z+.457)
    m.strip(a, b, green[2], [(0, .198), (.491, .298), (.732, .217), (1, .143)], 10, aspect=.796)
    taper((x-.076, 3.694, z+.122), (x+.54, 3.582, z+.456), .137, .061, green[3], 8)
    for s in (-1, 1):
        u, v = x+.404+s*.076, z+.411-s*.096
        taper((u, 3.884, v), (u+.022, 3.703, v), .047, .007, bone, 6)
        eye = (x+.151+s*.116, 3.912, z+.28-s*.186)
        m.stone(eye[0], eye[1]-.069, eye[2], .111, .147, m.brass)
        m.rod(eye, (eye[0]+s*.077, eye[1], eye[2]-s*.086), .055, shadow, 6)
        m.beam((eye[0]-.112, 4.038, eye[2]-.047), (eye[0]+.149, 3.987, eye[2]+.031),
               .077, green[0])
    # A ceremonial collar of hanging nacre and tapering bones.
    for j in range(13):
        t = .153+j*.231
        u, v = x+.534*cos(t), z+.526*sin(t)
        h = 1.441-.206*sin(t)
        m.rod((u, h, v), (u, h-.25, v), .017, m.timber, 4)
        taper((u, h-.206, v), (u, h-.362, v), .067, .008, bone, 6)
    for i in range(7):
        a = i*2.39
        with finish("Earth"):
            m.rubble(x+.557*cos(a), .737, z+.557*sin(a), .199, .237, m.pick(m.moss))
    for i in range(12):
        a = i*.29
        taper((x-.281, 2.637+i*.092, z), (x-.476, 2.742+i*.087, z+.198*sin(a)),
              .071, .014, bone, 5)


def bestiary_ruins():
    # The wet stones of the hydra dome are part submerged in the western channel.
    x, z = -1.997, -.569
    drum(x, z, .094, .794, .651, "2a433b", 13)
    for i in range(10):
        a = i*tau/10
        u, v = x+.829*cos(a), z+.829*sin(a)
        taper((u, .042, v), (u+.038, .811, v-.047), .126, .089, swamp.wall, 7)
        drum(u, v, .713, .141, .146, swamp.trim, 7)
        a += tau/20
        lancet(x+.655*cos(a), .132, z+.655*sin(a), .397, .811, "36b7ac", tau/4-a)
    drum(x, z, .844, .113, .935, swamp.wall, 16)
    m.strip((x, .937, z), (x+.114, 1.691, z-.114), "716f54",
            [(0, .878), (.39, .786), (.791, .583), (1, .314)], 14)
    for i in range(10):
        a = i*tau/10
        u, v = cos(a), sin(a)
        path = [(x+u*r+t*.114, .937+t*.754, z+v*r-t*.114)
                for r, t in ((.878, 0), (.786, .39), (.583, .791), (.314, 1))]
        for p, q in zip(path, path[1:]):
            m.beam(p, q, .077, swamp.wall)
        with finish("Earth"):
            m.rubble(x+.763*u, 1.006, z+.772*v, .172, .307, m.pick(m.moss))
    # A nest of interwoven branches claims the head of the ruined watchtower.
    x, z = -1.571, -2.189
    for i in range(7):
        a = i*tau/7
        u, v = x+.423*cos(a), z+.423*sin(a)
        taper((u, .079, v), (u-.162, 2.441, v+.092), .114, .091, swamp.wall)
        for h in (1.342, 2.296):
            drum(u-h*.066, v+h*.036, h, .126, .156, swamp.trim, 6)
    for h in (1.436, 2.434):
        drum(x-h*.066, z+h*.036, h, .14, .561, swamp.wall, 8)
    for i in range(34):
        a, y = i*2.381, 2.569+i*.012
        m.rod((x-.125+.61*cos(a), y, z+.092+.61*sin(a)),
              (x-.125+.744*cos(a+1.35), y+.049, z+.092+.744*sin(a+1.35)),
              m.rand(.029, .059), m.pick((m.timber, m.post, m.bark)), 4)


def bestiary_town():
    from site_gothic import creeper

    bestiary_marsh()
    bestiary_acropolis()
    bestiary_totem()
    bestiary_ruins()
    bestiary_hut(-2.187, .852, .638)
    bestiary_hut(2.339, .653, .634)
    for x, y, z in ((-.719, .716, -.071), (-1.463, 2.499, -1.623), (-1.849, 1.457, -1.597),
                    (-2.133, .984, .287), (-1.586, 1.001, .187), (.663, 1.344, -.648),
                    (1.143, 1.293, -.628), (2.426, 1.402, -.576)):
        creeper(x, y, z, .604)
    # A drowned face peering up through the moss by the east stairs.
    x, z = 1.361, 1.402
    m.strip((x-.249, .077, z+.124), (x+.243, .709, z-.05), "a09c75",
            [(0, .391), (.461, .481), (.856, .414), (1, .276)], 11, aspect=.792)
    m.beam((x+.136, .559, z+.242), (x-.087, .365, z+.396), .136, "bbb284")
    for s in (-1, 1):
        u, h = x+.092+s*.192, .471-.132*s
        m.beam((u-.086, h+.026, z+.342), (u+.078, h-.054, z+.321), .052, "4c5141")
        m.beam((u-.129, h+.133, z+.301), (u+.108, h-.004, z+.281), .078, "aaa477")
        for i in range(6):
            t = i*.312
            with finish("Earth"):
                m.rubble(x+s*.347*cos(t), .141, z+.36*sin(t), .133, .211, m.pick(m.moss))
    # A pair of lanterns is visible through the gaps between the towers.
    for s in (-1, 1):
        m.rod((s*.933, .067, .928), (s*.982, 1.282, .917), .044, m.post, 5)
        m.beam((s*1.092, 1.211, .917), (s*.667, 1.196, .93), .053, m.timber)
        m.rod((s*.745, 1.201, .93), (s*.745, 1.063, .93), .019, m.iron, 4)
        lantern(s*.745, .819, .93, .123, swamp.light)
    # Plank walks lead from the old water gate to the totem and the side lodges.
    bridge((-2.09, .504, .83), (-.078, .354, .626))
    bridge((.022, .354, .625), (2.116, .49, .897))
    for j in range(11):
        m.box(-.086*sin(j*.428), .159+j*.014, 1.892-j*.147, .646,
              .074, .144, m.pick((m.plank, m.timber, m.post)))
    m.arch(0, .873, 1.807, .626, 13, ("9d9a79", "767857", "a6a67c"), .197)
    for s in (-1, 1):
        for j in range(7):
            m.box(s*.637, .116+j*.112, 1.807, .214, .116, .288, swamp.wall, .024)
        lantern(.698*s, 1.017, 1.903, .099, swamp.light)
        for j in range(4):
            x, z = s*(1.054+j*.371), 2.686-.377*j
            m.stone(x, .054, z, .414, .638, m.pick(("657458", "49593d", "878e60")))
            if j%2:
                horn(x, .487, z, -s, .817, bone)
            else:
                shell(x, .667, z+.076, .312)
