"""Guarded sites. Raised thresholds, working aprons and projecting entrance bays."""
from math import cos, sin, tau

import site_groves as grove
import site_gothic as gothic
from site_village import spire
from site_art import finish, m
from site_architecture import bone, drum, horn, lancet, lantern, shadow, taper


slate = ("384355", "536276", "4b5062", "424c61")
plum = ("52394c", "643852", "6e455a", "492e48")
basalt = ("4b424b", "605e6a", "413942", "635760")
chalk = ("aba69d", "918d88", "b6ac98", "7e7c7b")
ice, fire = "70dcfc", "ff8431"


def court(palette):
    """Split paving, two lateral aprons and the broken edges of the foundation."""
    for s in (-1, 1):
        x = s*.987
        m.strip((x, 0, .343), (x, .058, .343), m.pick(palette),
                [(0, .447), (1, .426)], 8, tau/16, rough=.018, aspect=1.285)
        for i in range(9):
            u, v = cos(i*tau/9), sin(i*tau/9)
            m.rubble(x+.371*u, .004, .327+.476*v, .077, .081, m.pick(palette))
        for i in range(13):
            u, v = x+m.rand(-.293, .293), m.rand(.029, .812)
            m.rubble(u, .027, v, m.rand(.058, .15), m.rand(.047, .105), m.pick(palette))
        for i in range(9):
            m.box(s*(.087+.139*i), 0, -.166, .138, m.rand(.06, .096), .228, m.pick(palette), .021)
    m.box(0, 0, -.537, 2.691, .063, .735, m.pick(palette))


def pier(x, z, h, palette, r=.134, trim=m.brass):
    """Stacked, fluted column with a collar between its courses."""
    for i in range(4):
        m.strip((x, i*h/4, z), (x, (i+1)*h/4, z), m.pick(palette),
                [(0, .93*r), (.083, r), (.923, r), (1, .938*r)], 9)
    for y in (.019, h-.14):
        m.box(x, y, z, 2.524*r, .124, 2.524*r, palette[0], .028)
    drum(x, z, h-.194, .061, r*1.155, trim)


def portal(palette, r=.32, h=.441, z=-.181, ironwork=False):
    """Deep round opening with a metal-bound keystone and optional grille."""
    m.box(0, 0, z, 2*r, h+.003, .088, shadow)
    m.rod((0, h, z-.044), (0, h, z+.043), r, shadow, 18)
    m.arch(0, h, z+.014, r, 13, palette, .116)
    for s in (-1, 1):
        for i in range(4):
            m.box(s*r, h*i*.25, z+.018, .133, h*.251, .179, m.pick(palette), .026)
    m.box(0, h+r-.097, z+.033, .129, .185, .197, m.brass)
    if ironwork:
        for i in range(-3, 4):
            m.box(i*r*.25, .059, z+.058, .029, h+r*(.803-abs(i)*.138), .037, m.iron)
        for y in (.183, h):
            m.box(0, y, z+.073, 2*r, .042, .042, m.iron)


def chamber(width, h, tiles, stone, rise=.407):
    """Slates along a long ridge, exposed quoins and tall front windows."""
    m.box(0, 0, -.543, width, h, .644, stone[1])
    m.box(0, .086, -.543, width+.093, .116, .71, stone[2])
    m.box(0, h-.098, -.543, width+.083, .082, .701, stone[0])
    for s in (-1, 1):
        x = s*width*.5
        for i in range(7):
            m.box(x, i*h/7, -.222, .155 if i % 2 else .21, h/7, .163, m.pick(stone), .019)
        m.face([(x, h-.031, -.54+s*.34), (x, h-.031, -.54-s*.34), (x, h+rise, -.54)], stone[0])
        for j in range(2 if width > 1.87 else 1):
            lancet(s*(.526+j*.225), .333, -.221, .164, h*.49, ice if tiles == plum else "ffc978")
    m.roof(0, -.524, width+.181, .776, h, rise, tiles)


def cairn(x, z, h, r, colors):
    """A split outcrop of upright, irregularly bedded stones."""
    for j in range(8):
        u, v = cos(j*tau/8), sin(j*tau/8)
        a = (x+.541*r*u, .039, z+.521*r*v)
        b = (x+.418*r*u, h*m.rand(.397, .87), z+.37*r*v)
        m.strip(a, b, m.pick(colors), [(0, r*.469), (.76, r*.421), (1, r*.262)], 5, j, .108)
    m.strip((x, .014, z), (x+.136*r, h, z), m.pick(colors),
            [(0, r*.75), (.74, r*.492), (.93, r*.368), (1, r*.161)], 6, 1, .084)


def stair(z, width, count, rise, run, palette, base=0):
    """Broken-bond stone steps. Each riser has a slightly different worn lip."""
    for i in range(count):
        joint = m.rand(-.19, .19)*width
        edge = width/2 - i*.019
        for s in (-1, 1):
            w = edge-s*joint
            m.box(joint+s*w/2, base, z-i*run, w-.007, rise*(i+1),
                  run*m.rand(1.02, 1.09), m.pick(palette), .021)


def porch(eaves, rise, length, half, tiles):
    """Cross-gabled canopy with overlapped slates and a pegged king post."""
    m.box(0, eaves-.068, length-.078, half*1.873, .078, .119, m.timber)
    m.box(0, eaves, length-.077, .071, rise, .091, m.wood)
    for s in (-1, 1):
        for z in (-.039, length-.076):
            m.beam((0,eaves+rise,z), (s*half,eaves,z), .076, m.bark)
        m.beam((s*half*.73, eaves-.321, length-.086),
               (s*half*.242, eaves-.044, length-.086), .055, m.wood)
        m.beam((s*half*.664,eaves,length-.076), (0,eaves+rise*.78,length-.076), .049, m.timber)
        for i in range(5):
            u, v = i/5, (i+1.15)/5
            def at(t, z, lip=0):
                return s*half*t, eaves+rise*(1-t)+lip, z
            for j in range(6):
                z = -.16+(length+.16)*j/6
                end = z+(length+.16)/6-.004
                c = m.pick(tiles)
                a, b = at(u,z), at(u,end)
                d, e = at(v,z,.019), at(v,end,.019)
                m.face([a,b,e,d][::s], c)
                m.face([d,e,at(v,end,-.014),at(v,z,-.014)][::s], c, .59)
    m.beam((0,eaves+rise,-.16), (0,eaves+rise,length), .071, tiles[1])


def churchyard():
    gothic.precinct()
    chamber(1.812, .941, slate, chalk, .632)
    gothic.gable(.978, .731, .94, chalk[2], "ffd18a")
    gothic.pointed_gate(.225, .421, -.198, "e3af5b")
    # Open belfry with a cast bronze bell and four narrow pinnacles.
    x, z = .976, -.453
    m.box(x, 0, z, .609, 1.197, .623, chalk[2])
    for y in (.238, 1.091, 1.566):
        m.box(x, y, z, .702, .086, .693, chalk[2])
    for s in (-1, 1):
        for k in (-1, 1):
            u, v = x+s*.251, z+k*.251
            for i in range(8):
                m.box(u, .141*i, v, .186 if i%2 else .153, .142, .168,
                      m.pick(chalk), .026)
            m.box(u, 1.137, v, .101, .481, .102, chalk[1])
            # The four corner finials stand on the ledge outside the spire.
            m.box(u, 1.628, v, .155, .084, .155, chalk[2])
            taper((u, 1.706, v), (u, 1.946, v), .062, .009, chalk[2], 5)
    for i in (-1, 1):
        lancet(x+i*.087, .429, -.138, .143, .587, "efb866")
    m.strip((x, 1.206, z), (x, 1.595, z), m.brass,
            [(0, .193), (.107, .199), (.318, .134), (.723, .105), (1, .033)], 12)
    drum(x, z, 1.143, .092, .039, m.iron, 6)
    spire(x, z, .295, 1.656, .703, slate)
    # Broken cloister wall behind the sunken western graves.
    m.wall(-1.297, -.77, 1.301, 5, along_z=True, ruin=True)
    gothic.creeper(-.798, .902, -.117, .728)
    gothic.creeper(1.197, 1.161, -.094, .627)
    for s in (-1, 1):
        gothic.grille(s, .297)
        for i in range(4):
            u, v = s*(.769+.385*(i % 2)), .182+(i//2)*.338
            gothic.burial(u+m.rand(-.023, .023), v+m.rand(-.027, .027), (i+s) % 3 == 0)
    # A lychgate on dressed limestone pads over the threshold.
    stair(.768, .841, 3, .054, .15, chalk)
    m.box(0, .034, .109, .835, .124, .47, chalk[1])
    for s in (-1, 1):
        x = .377*s
        m.box(x,.01,.459,.228,.226,.307,m.pick(chalk),.039)
        m.box(x,.231,.459,.239,.062,.316,chalk[2])
        m.box(x,.288,.459,.117,.401,.126,m.post)
        m.box(x,.311,.459,.134,.078,.143,m.iron)
        m.beam((x,.661,-.15),(x,.661,.571),.075,m.timber)
        m.rod((x,.642,.527),(x,.642,.548),.021,m.brass,6)
    porch(.706,.243,.573,.494,slate)
    # Waist-high iron wicket between the two stone pads of the lychgate.
    with finish("Alloy"):
        for s in (-1,1):
            for h in (.197,.392):
                m.box(s*.157,h,.579,.303,.028,.034,m.iron)
            for j in range(4):
                x=s*(.038+.072*j)
                h=.521-.026*j
                m.box(x,.169,.551,.024,h-.169,.03,m.iron)
                taper((x,h,.551),(x,h+.059,.551),.029,.003,m.brass,5)
    m.box(0,1.035,.467,.029,.19,.037,m.iron)
    m.box(0,1.143,.467,.141,.032,.039,m.iron)


def mansion():
    gothic.precinct()
    tiles = ("4b3941", "5a4951", "42353c", "634e4d", "493845")
    chamber(2.121, 1.124, tiles, basalt, .573)
    gothic.gable(1.172, .769, .974, basalt[2], "aac8c1")
    # A deep front hall with an iron balcony and a fan of steps to the road.
    m.box(0,.01,.103,.921,.997,.698,basalt[2])
    gothic.pointed_gate(.265, .524, .443, ice)
    m.box(0,.967,.14,1.058,.084,.815,chalk[3])
    for i in range(13):
        u = (i-6)*.079
        m.box(u,1.048,.528,.024,.191,.025,m.iron)
        if not i%3:
            taper((u,1.207,.528),(u,1.317,.528),.034,.003,m.brass,5)
    for y in (1.102,1.222):
        m.box(0,y,.528,1.034,.023,.042,m.iron)
    for s in (-1,1):
        for i in range(6):
            m.box(s*.431,.158*i,.442,.139,.159,.159 if i%2 else .214,m.pick(basalt),.031)
        m.box(s*.489,1.053,.168,.034,.186,.734,m.iron)
        for j in range(7):
            m.box(s*.487,1.051,.419-j*.089,.022,.192,.025,m.iron)
    stair(.859,.989,3,.047,.12,basalt)
    for s in (-1, 1):
        x, z = 1.041*s, -.391
        h = 1.417+.149*s
        # The projecting towers have pale drip courses, cold paired lights
        # facing the road and a deep eave above the corbels.
        m.strip((x, 0, z), (x, h, z), basalt[1], [(0, .36), (.217, .306), (1, .311)], 12)
        for y in (.222, h-.533, h-.071):
            drum(x, z, y, .064, .344, chalk[1], 12)
        for i in range(12):
            t = i*tau/12
            m.box(x+.304*sin(t), h-.154, z+.304*cos(t), .074, .146, .074, m.pick(chalk))
            if i%2 == 0:
                # The lead divides cooled glass below the hood. A few dark
                # bays break the otherwise continuous necklace of lights.
                for level, y in enumerate((.323, h-.466)):
                    pane = (i//2 + level + s) % 4
                    u, v = sin(t), cos(t)
                    tint = ("47636a", "6499a4", "344954", ice)[pane]
                    lancet(x+.305*u, y, z+.305*v, .157, .369, tint, t)
                    m.rod((x+.317*u,y+.04,z+.317*v), (x+.317*u,y+.294,z+.317*v),
                          .013, m.iron, 4)
                    for side in (-1, 1):
                        x0, z0 = x+.31*u+.079*side*v, z+.31*v-.079*side*u
                        m.face([(x0, y, z0), (x0, y+.28, z0),
                                (x0+.051*u, y+.28, z0+.051*v),
                                (x0+.051*u, y, z0+.051*v)][::side], basalt[2])
                        m.beam((x0+.022*u, y+.268, z0+.022*v),
                               (x+.332*u, y+.361, z+.332*v), .032, basalt[3])
        # New lead-grey slates on the taller turret opposite the old plum tiles.
        repair = ("51545b", "697077", "54575d", "65636a", "444850", "555961")
        spire(x, z, .401, h, .727, repair if s > 0 else tiles)
        gothic.grille(s, .449)
        for i in range(2):
            u = s*(.431+i*.225)
            m.box(u, 1.278, -.681, .159, .594, .157, basalt[0])
            m.box(u, 1.831, -.681, .198, .083, .201, chalk[1])
            m.box(u, 1.913, -.681, .127, .011, .129, shadow)
        # Spiked posts rise from a slumped perimeter wall.
        m.wall(x-.359, .268, .713, 3, ruin=True)
        for i in range(3):
            u = s*(.682+i*.289)
            m.box(u, .039, .297, .131, .403, .144, m.pick(chalk), .044)
            taper((u, .415, .297), (u, .696, .297), .115, .006, basalt[0], 5)
            gothic.creeper(u, .429, .369, .288)
            with finish("Earth"):
                for j in range(5):
                    m.rubble(u+m.rand(-.082, .082), .044, m.rand(.428, .612), .097,
                             m.rand(.126, .278), m.pick(("4e5e3d", "67423f", "68804c")))
    # The copper apron catches runoff from the rose window. Standing seams
    # run down the pitch into two short scuppers above the balcony.
    with finish("Alloy"):
        for i, tint in enumerate(("4e6d65", "4d786b", "586e63", "487064")):
            x = -.418+i*.209
            a, b = (x, 1.198, -.142), (x, 1.125, .027)
            m.face([a, b, (x+.209, b[1], b[2]), (x+.209, a[1], a[2])], tint)
            m.beam(a, b, .015, "729489")
        m.box(0, 1.079, .032, .875, .055, .061, "44695f")
        for s in (-1, 1):
            m.box(s*.36, 1.088, .096, .059, .037, .157, "6c8370")


def crypt():
    gothic.precinct()
    # Barrel vault with limestone ribs and turf breaking through the joints.
    m.box(0, .019, -.226, 1.371, .574, 1.332, basalt[1])
    with finish("Earth"):
        m.rod((0, .629, -.891), (0, .629, .422), .622, "626642", 20)
        for i in range(61):
            a = m.rand(.123, .379)*tau
            m.rubble(.594*cos(a), .583+.602*sin(a), m.rand(-.807, .339),
                     m.rand(.08, .147), .154, m.pick(m.moss))
    for i in range(6):
        m.arch(0, .593, -.846+.254*i, .671, 16, chalk, .117)
    gothic.pointed_gate(.315, .477, .452, ice)
    stair(.844,.973,3,.045,.112,chalk)
    for s in (-1, 1):
        pier(s*.591, .429, .787, basalt, .109, chalk[2])
        lantern(s*.591, .806, .429, .107, ice)
        for i in range(4):
            a = i*tau/4
            m.rod((s*.591+.095*cos(a), .793, .429+.095*sin(a)),
                  (s*.591+.071*cos(a), 1.023, .429+.071*sin(a)), .016, m.iron, 4)
        taper((s*.591, 1.006, .429), (s*.591, 1.154, .429), .142, .018, m.iron)
        gothic.creeper(s*.414, 1.132, .508, .341)
        m.wall(s*1.243, -.799, 1.262, 5, along_z=True, ruin=True)
        cairn(s*1.012, -.447, .842, .339, basalt)
        # Tapered empty recesses beneath the lids, fluted corner posts,
        # and a relief sword on each of the paired stone sarcophagi.
        x, z = s*.941, .439
        for y, w, h, d, tint in ((0, .564, .134, .784, chalk[2]),
                                 (.126, .461, .224, .668, basalt[0]),
                                 (.338, .537, .069, .749, chalk[3])):
            m.box(x, y, z, w, h, d, tint, .031)
        m.strip((x, .399, z), (x, .505, z), chalk[0],
                [(0, .391), (.288, .391), (1, .239)], 4, tau/8, aspect=1.309)
        for k in (-1, 1):
            for j in range(4):
                u, v = x+k*.221, z-.304+j*.203
                m.strip((u, .112, v), (u, .356, v), m.pick(chalk),
                        [(0, .054), (.25, .039), (.78, .039), (1, .061)], 6)
        m.box(x, .501, z, .051, .033, .473, m.iron)
        m.box(x, .513, z-.128, .226, .032, .046, m.brass)
        m.box(x, .513, z-.196, .059, .037, .087, m.iron)
        for i in range(11):
            a = i*tau/11
            m.rubble(x+.316*cos(a), .012, z+.38*sin(a), .088, .149, m.pick(chalk))


def raiders_yard(colors):
    """Sunken approach through two eroded banks."""
    with finish("Earth"):
        m.strip((0,0,-.469), (0,.056,-.469), "544936",
                [(0,1.411),(.67,1.413),(1,1.25)], 14, tau/28, aspect=.331)
        for side in (-1, 1):
            x = side*.988
            m.strip((x,0,.286), (x,.088,.286), "554c38",
                    [(0,.421),(.37,.465),(1,.381)], 11, tau/22, aspect=1.392)
            for i in range(22):
                u, v = m.rand(.69,1.277)*side, m.rand(-.13,.769)
                m.stone(u,.013,v,m.rand(.051,.121),m.rand(.06,.129),
                        m.pick(("474833","5d5a39","6e684a","554932")),n=5)
    for side in (-1,1):
        for i in range(17):
            m.rubble(side*m.rand(.64,1.311),.035,m.rand(.027,.808),
                     m.rand(.032,.108),m.rand(.066,.145),m.pick(colors))
        for x,z in ((.681,.139),(.734,.717),(1.275,.613)):
            grove.tuft(x*side,.043,z,.143,count=4)
    for j in range(7):
        x,z = m.rand(-.071,.071), .807-.142*j
        for sign in (-1,1):
            m.box(x+sign*.17,0,z,.321,m.rand(.028,.062),.129,m.pick(colors),.043)


def keep_tower(x,z,height,broken):
    """Battered drum, corbelled wall walk, broken parapet and recessed arrow slits."""
    masonry = ("7f7970","93887c","6f6a63","9c9284","837d74")
    def ring(y,h,r,tint):
        m.strip((x,y,z),(x,y+h,z),tint,[(0,r*.97),(.27,r),(1,r)],16,tau/32)
    def p(t,r,y):
        return x+r*sin(t),y,z+r*cos(t)
    ring(0,.162,.443,masonry[0])
    m.strip((x,.114,z),(x,height,z),"77746e",
            [(0,.429),(.184,.349),(.815,.339),(.925,.396),(1,.396)],16,tau/32)
    for y,h,r in ((.336,.059,.373),(height-.262,.043,.359),(height-.096,.07,.415)):
        ring(y,h,r,m.pick(masonry))
    for j in range(16):
        a,b = tau*j/16, tau*(j+.926)/16
        mid = (a+b)/2
        m.beam(p(mid,.326,height-.299),p(mid,.391,height-.065),.075,m.pick(masonry))
        if not (broken and j in (0,1,13,14,15)):
            y = height+m.rand(-.023,.014)
            m.beam(p(a,.34,y),p(b,.34,y),.106,m.pick(masonry),1.25)
            if j%2 == 0:
                m.beam(p(a-.027,.34,y+.114),p(b+.027,.34,y+.114),.156,m.pick(masonry),1.14)
        if j%2 == 0:
            for k in range(2):
                h = .462+k*.392
                t = a+.392*k
                u,_,v = p(t,.34,0)
                lancet(u,h,v,.081,.239,"302d26",t)
                m.beam(p(t-.189,.34,h),p(t+.189,.34,h),.034,masonry[3],1.61)
    drum(x,z,height,.012,.291,"3b3531",16)
    for i in range(4):
        a = i*tau/4+.324
        for j in range(4):
            t = a+j*.079
            m.beam(p(t,.337,.434+.165*j),p(t+.389,.337,.434+.165*j),
                   .132,m.pick(masonry),.37)


def keep():
    """A battered gatehouse with a recessed portcullis and two flanking towers."""
    raiders_yard(chalk)
    m.box(0,.04,-.556,1.892,1.192,.601,"77736c")
    for s in (-1,1):
        keep_tower(s*.982,-.246,1.482+.099*s,s<0)
        # Water from the lower arrow slits darkens the drip course. Use the
        # drum's own radii on either side of the ledge, clear of the arch.
        for i in range(8):
            a = i*tau/8
            run = ((.455,.346,.034),(.397,.347,.046),(.393,.369,.05),
                   (.351,.369,.031),(.336,.358,.023),(.328,.346,.022),
                   (.249+.036*sin(9*i+s),.384-.012*sin(9*i+s),.004))
            def wet(row, side):
                h, r, w = row
                return (s*.982+r*sin(a)+w*side*cos(a), h, -.246+r*cos(a)-w*side*sin(a))
            for j, (top, bottom) in enumerate(zip(run, run[1:])):
                m.face([wet(top,-1),wet(bottom,-1),wet(bottom,1),wet(top,1)],
                       "615e54" if j < 4 else "5b604a", .89+.19*cos(i*4+j+s))
        # Buttresses and a short curtain collapsing towards the road.
        for i in range(6):
            m.box(s*.566,.175*i,-.229,.19,.174,.307,m.pick(chalk),.021)
        for j in range(4):
            for k in range(3+(j==0)):
                m.box(s*.976,k*.141,.166+j*.162,.248,.142,.156,m.pick(chalk),.037)
        for i in range(5):
            m.box(s*(.701+i*.125),0,.794,.12,m.rand(.153,.456),.163,m.pick(chalk),.034)
        grove.ivy(.923*s,1.427+.1*s,.137,.681)
        grove.ivy(s*1.029,.469,.864,.302)
    # A nested pointed arch with individually bedded voussoirs.
    m.box(0,.036,-.236,.709,.58,.041,shadow)
    for s in (-1,1):
        for i in range(6):
            m.box(.383*s,.097*i,-.152,.139,.096,.197,m.pick(chalk),.022)
        def arch_point(t):
            return (.383*s*(1-t*t),.566+.466*t-.043*t*t,-.144)
        for i in range(7):
            a,b = arch_point(i/7),arch_point((i+.973)/7)
            m.beam(a,b,.137,m.pick(chalk),1.27)
            m.face([(0,.546,-.214), (a[0],a[1],-.214), (b[0],b[1],-.214)][::s],shadow)
    for i in range(-4,5):
        h = .921-.051*abs(i)
        m.box(i*.072,.096,-.189,.028,h-.107,.03,m.iron)
        taper((i*.072,.139,-.189),(i*.072,.052,-.189),.029,.001,m.iron,4)
    for y in (.22,.475,.638):
        m.box(0,y,-.169,.661,.031,.043,m.iron)
    for y in (1.087,1.213):
        m.box(0,y,-.542,1.889,.079,.689,m.pick(chalk))
    for i in range(9):
        x = .178*(i-4)
        m.box(x,1.245,-.273,.172,.12,.171,m.pick(chalk),.032)
        if i%2 == 0:
            m.box(x,1.353,-.273,.161,.156,.155,m.pick(chalk),.032)
    m.roof(0,-.564,1.694,.721,1.288,.53,slate)
    for s in (-1,1):
        m.beam((.503*s,1.094,-.25),(.503*s,1.094,-.056),.039,m.iron)
        lantern(.503*s,.945,-.062,.066,"d1934c")
    # A lowered drawbridge. Iron stays hang in a catenary between the
    # gatehouse and the reinforcing straps along the outer planks.
    for i in range(10):
        z = -.024+.092*i
        m.box(0,.071,z,.912,.081,.088,m.pick((m.oak,m.wood,m.timber)))
        for s in (-1,1):
            m.rod((s*.371,.167,z),(s*.371,.179,z),.018,m.brass,5)
    for s in (-1,1):
        x = .371*s
        m.box(x,.146,.389,.072,.022,.911,m.iron)
        m.box(s*.477,.011,.351,.126,.188,.943,m.timber)
        m.box(s*.477,.011,.751,.154,.437,.151,m.bark)
        m.box(s*.477,.384,.751,.168,.044,.169,m.iron)
        for i in range(8):
            def at(t):
                return s*(.48-.082*t),1.016-.863*t-.311*t*(1-t),-.054+.791*t
            m.rod(at(i/8),at((i+1)/8),.017,m.iron,5)
            m.rod(at(i/8),at((i+.374)/8),.027,"78694f",5)
        for z in (.211,.431,.658):
            m.stone(s*.594,.013,z,.138,.199,m.pick(chalk))


def spike(x,z,h,tilt,cut=False):
    """Split stakes with a stripped tip, scars and iron staples."""
    a,b = (x,.03,z),(x+tilt,h,z+.095)
    m.strip(a,b,m.pick((m.bark,m.timber,m.wood)),[(0,.077),(.54,.066),(.86,.062)],7,.3,.086)
    with finish("Timber"):
        m.strip(a,b,"957553",[(.852,.061),(.902,.058),(1,.045 if cut else .003)],6,.2,.11)
    if h>.71:
        m.strip(a,b,m.iron,[(.692,.071),(.748,.07)],7)


def ruins():
    """Fire-split stone quarters. The clan has braced its last room with a sagging hide."""
    raiders_yard(m.granite)
    masonry = ("736862","847266","92816b","766859","5b554e")
    for i,height in enumerate((7,8,7,5,4,4,3,4,5,3,2)):
        x = (i-5)*.242
        for j in range(height):
            m.box(x+m.rand(-.014,.014), .153*j,-.691,.243,.151,.277,m.pick(masonry),.061)
        m.rubble(x,height*.153,-.691,.127,.106,m.pick(masonry))
    for s in (-1,1):
        for j in range(6):
            for k in range(max(1, (7 if s<0 else 4)-j)):
                m.box(s*1.19,k*.146,-.487+.16*j,.294,.147,.162,m.pick(masonry),.057)
        # Stagger the palisade and leave some spears snapped off at the binding.
        for j in range(6):
            spike(s*(.639+j*.128),.619+.053*sin(j*1.62),m.rand(.369,.948),m.rand(-.047,.063),j in (2,3))
        m.beam((s*.58,.316,.704),(s*1.366,.247,.689),.073,m.bark)
        m.beam((s*.704,.128,.73),(s*1.216,.513,.722),.055,m.wood)
        for i in range(6):
            m.stone(s*m.rand(.681,1.246),.068,m.rand(.096,.512),m.rand(.089,.174),m.rand(.109,.313),m.pick(masonry),n=6)
        for j in range(3):
            m.beam((s*.661,.126,.394+j*.089),(s*1.191,m.rand(.244,.386),.226+j*.053),.079,m.char)
    for x,h in ((-.852,1.133),(-.342,1.367),(.379,.825),(.87,.652)):
        spike(x,-.291,h,.033)
    m.beam((-.966,1.025,-.199),(-.275,1.259,-.216),.127,m.char)
    m.beam((-.314,1.231,-.224),(.907,.538,-.241),.133,m.bark)
    m.beam((-.333,1.015,-.189),(-.872,.135,-.214),.083,m.timber)
    # Rotting stitched canopy, laced to the surviving crossbeam.
    with finish("Timber"):
        def cloth(u,v):
            x = -.327+u*1.267
            return (x,1.234-.721*u-.139*sin(tau*.5*u)-.114*sin(tau*.5*v)+.048*v,-.754+.61*v)
        for i in range(11):
            a,b = i/11,(i+1)/11
            tint = m.pick(("734536","7c4838","815339","724531"))
            for j in range(5):
                if (i,j) in ((7,4),(2,3),(10,0)):
                    continue
                q,t = j/5,(j+1)/5
                m.face([cloth(a,q),cloth(a,t),cloth(b,t),cloth(b,q)], tint)
            u,v = cloth(a,1),cloth(b,1)
            m.face([u, (u[0],u[1]-m.rand(.065,.19),u[2]+.025),v],tint)
    for s in (-1,1):
        horn(s*.32,.805-.221*s,-.144,s,.468,bone)
    for j in range(7):
        m.beam((.481+j*.105,.15,-.451),(.771+j*.055,.417,-.16),.074,m.char)
    m.barrel(-.865,.169,.146)
    m.wheel(.966,.302,.524,.203,n=12)
    grove.ivy(-1.121,1.074,-.507,.481)
    # Gate wrenched from the palisade, leaning against a surviving hinge.
    for i in range(9):
        x = -.483 + i*.109
        top = .831-.057*i+m.rand(-.077,.123)
        m.strip((x,.035,.61), (x+.08,top,.374), m.pick((m.char,m.bark,m.timber)),
                [(0,.069),(.7,.061),(.91,.051),(1,.007)], 6, rough=.095)
    for h in (.162,.412):
        m.beam((-.472,.151+h,.63),(.456,h-.061,.607),.066,m.wood)
    m.beam((-.454,.114,.664),(.354,.502,.507),.059,m.iron)
    for s in (-1,1):
        horn(s*.419,.34-s*.133,.579,-s,.52,bone)
    m.strip((-.086,.324,.532),(-.086,.366,.687),m.iron,
            [(0,.178),(.53,.227),(.68,.206),(.87,.147),(1,.044)],9)
    for i in range(31):
        m.rubble(m.rand(-.478,.487),.03,m.rand(.682,.839),.102,m.rand(.067,.183),m.pick(masonry))


def hideout_roof():
    """Overlapping shakes sag between rafters. A tarred hide covers the worst gap."""
    def surface(x, side, t, lift=0):
        slump = .117*(1-((x+.167)/1.054)**2)
        return x, 1.351-.595*t-slump-.068*sin(t*3.14)+lift, -.517+side*t*.403
    shades = ("554439","645041","6d5745","615344","66553b","474037","83705c")
    with finish("Timber"):
        for s in (-1,1):
            for i in range(17):
                x = -.167+(i-8)*.119
                for j in range(6):
                    a,b = j/6, (j+1)/6
                    m.shingle(surface(x,s,a,-.012),surface(x,s,b+m.rand(.023,.062),.024),
                              .123,m.pick(shades))
                m.beam(surface(x-.06,s,1),surface(x+.06,s,1),.072,m.bark)
                if s>0:
                    m.beam(surface(x-.06,s,0),surface(x+.06,s,0),.068,m.wood)
            for x in (-1.181,.849):
                for i in range(4):
                    m.beam(surface(x,s,i/4),surface(x,s,(i+1)/4),.072,m.bark)
                if s>0:
                    m.face([surface(x,1,1),surface(x,-1,1),surface(x,1,0)][::1 if x>0 else -1],m.bark)
        for i in range(5):
            x = -.048+i*.087
            a,b = x-.044,x+.044
            for j in range(4):
                t = j*.117+.283
                m.face([surface(a,1,t,.063),surface(a,1,t+.119,.063),
                        surface(b,1,t+.119,.063),surface(b,1,t,.063)],m.pick(("6c4434","81543d","774735")))
        for x in (-.086,.333):
            for j in range(4):
                t = j*.117+.283
                m.rod(surface(x,1,t,.079),surface(x,1,t+.119,.079),.008,"95735a",4)


def hideout():
    """A patched woodland lean-to over a log dugout, with watch slits and a disused cart."""
    raiders_yard(m.granite)
    m.box(-.163,.031,-.534,1.811,.704,.591,"312a23")
    for s in (-1,1):
        for i in range(8):
            y = .095+i*.085
            m.rod((s*.269,y,-.211),(s*(1.105 if s<0 else .798),y,-.211),.053,
                  m.pick((m.timber,m.wood,m.bark)),7)
            x = -1.043 if s<0 else .748
            m.rod((x,y,-.128),(x,y,-.873),.058,m.pick((m.bark,m.timber)),7)
        m.beam((s*.285,.044,-.143),(s*.292,.72,-.143),.093,m.bark)
        x = -.693 if s<0 else .512
        m.box(x,.359,-.158,.285,.202,.03,shadow)
        for j in range(4):
            m.box(x+.069*(j-1.5),.362,-.132,.019,.212,.031,m.iron)
        for y in (.344,.557):
            m.box(x,y,-.127,.354,.032,.096,m.wood)
    m.beam((-.409,.691,-.131),(.397,.68,-.131),.09,m.timber)
    for i in range(7):
        m.box((i-3)*.07,.041,-.204,.068,.603,.049,m.pick((m.bark,m.char,m.timber)))
    for y in (.169,.531):
        m.box(0,y,-.172,.484,.038,.033,m.iron)
    lantern(-.344,.437,-.104,.052,"d18538")
    hideout_roof()
    for i in range(6):
        x,z = -.746,-.548
        m.box(x+.011*sin(i),1.025+.097*i,z,.203,.097,.252,m.pick(chalk),.035)
    m.box(-.746,1.6,-.548,.251,.083,.308,"776b63",.023)
    m.box(-.746,1.681,-.548,.173,.011,.217,shadow)
    cairn(1.034,-.4,1.316,.371,m.granite)
    for i in range(5):
        m.stone(-1.218,.041,-.658+.143*i,.159,m.rand(.332,.769),m.pick(m.granite))
    grove.ivy(.726,.749,-.085,.451)
    grove.ivy(-1.043,.739,-.064,.512)
    # A sagging split rail fence, plunder, wheel and crossed staves.
    for s in (-1,1):
        for j in range(4):
            x = s*(.63+.236*j)
            m.beam((x,.023,.752),(x+s*.018,m.rand(.346,.503),.792),.065,m.timber)
        for j in range(2):
            h = .193+.132*j
            m.beam((s*.591,h,.816),(s*1.372,h-.062,.761),.049,m.wood,1.51)
    m.table(-.936,.344,.654,.418)
    m.barrel(.824,.496,.158)
    m.barrel(1.147,.283,.129)
    m.wheel(-1.063,.311,.616,.219,n=14)
    for i in range(3):
        m.rod((.748+.116*i,.078,.133),(1.149-.135*i,.93,-.083),.021,m.bark)
    for i in range(5):
        m.rod((-.736-i*.108,.356,.212),(-.831-i*.103,.374,.47),.023,m.iron)
    # Makeshift shingled porch, sagging front deck and a cache of goods.
    for i in range(9):
        m.box(.121*i-.487,.061,.282,.116,m.rand(.052,.073),.809,m.pick((m.bark,m.wood,m.oak)))
    for s in (-1,1):
        x = .458*s
        m.box(x,0,.517,.142,.692,.126,m.post)
        m.box(x,.206,.517,.149,.061,.157,m.iron)
        m.beam((x,.485,.517),(x*.512,.679,.517),.061,m.wood)
        m.beam((x,.669,.614),(x,.821,-.151),.064,m.timber)
    m.beam((-.593,.67,.529),(.594,.67,.551),.073,m.oak)
    m.roof(0,.244,1.186,.781,.744,.173,("66422a","674936","84593c","76503a"),lean=True)
    m.crate_frame(-.227,.129,.428,.323,.318,False)
    m.barrel(.329,.332,.116,.122)
    m.box(.121,.015,.734,.559,.076,.134,m.timber)


def cavern(name, colors, heights, spring, rise, ashlar, glow):
    """Undercut escarpment, a sunken vault and a damaged arch of radial voussoirs."""
    from mineral_parts import prism, slab, surface
    from obstacle_parts import Patch, paint
    import numpy as np

    cliff = Patch(dict(model=name, planning=30000, intake=12000, bottom=0, family="outcrop"))
    for s in (-1, 1):
        for i, h in enumerate(heights[s > 0]):
            x, z, w, depth = ((.77, -.51, .36, .44), (1.13, -.42, .29, .45),
                              (.84, -.13, .32, .36), (1.16, .08, .27, .39))[i]
            slab(cliff, [s*x, 0, z], (w, h, depth), paint(m.pick(colors)),
                 slope=m.rand(-.25, .21), lean=s*m.rand(-.11, .26))
        for i in range(10):
            z = m.rand(.04, .74)
            w = m.rand(.14, .278)
            slab(cliff, [s*m.rand(.82, 1.21), 0, z], (w, (.86-z)*m.rand(.25, .78), w*1.14),
                 paint(m.pick(colors)), n=8, slope=m.rand(-.35, .29), lean=s*.18)
    # The roof lies over a real hollow. The rock behind the mouth comes up only
    # to the outer curve of the arch, so the opening reads against the black bore.
    for i in range(6):
        x = -.48+i*.19
        y = spring+rise*(1-1.42*abs(x))
        slab(cliff, [x, y, -.51], (.253, spring+rise-y+m.rand(.18, .45), .376),
             paint(m.pick(colors)), n=9, slope=-.21, lean=.29)
    if name == "lair":
        hit = surface(cliff)
        # A single diagonal fault is exposed on the right shelf. Adjacent
        # sections follow the break down to the front of the outcrop.
        for x, z, size in ((.874, .064, .39), (1.042, .381, .29)):
            for i in range(11):
                run = (i-5)*.045
                root = hit(np.array([x+.53*run+m.rand(-.037,.037), 0, z+run]))
                if root:
                    axis = m.unit(root[1]*.5+[run*1.65, .74, m.rand(.04, .42)])
                    length = size*(1.15-abs(run)*2.34)*m.rand(.61, 1.04)
                    prism(cliff, root[0], axis, length, size*m.rand(.096, .18),
                          paint(m.pick(("584366", "a476c6", "8666a2", "734e82"))), chipped=i%5 == 0)
                    # The final six triangles cap the hexagonal prism.
                    if length > .18 and i%3:
                        facets = cliff.faces["crystal"]
                        cliff.faces.setdefault("cleavage", []).extend(facets[-6:])
                        del facets[-6:]
    points = np.array(cliff.points)
    for layer, triangles in cliff.faces.items():
        with finish("Glow" if layer == "cleavage" else "Earth"):
            for indices in triangles:
                tri = points[list(indices)]
                p = tri[:, :3].copy()
                p[:, 0] = np.clip(p[:, 0], -1.445, 1.445)
                p[:, 2] = np.clip(p[:, 2], -.915, .915)
                # Break the cliff at the mouth, leaving the full shelves of
                # fractured stone in front instead of shearing off a square.
                throat = abs(p[:, 0]) < .404
                p[throat, 2] = np.minimum(p[throat, 2], -.106)
                m.faces.append((p, (tri[:, 3:6].mean(0)/255)**2.2, m.rock))
    with finish("Earth"):
        for s in (-1, 1):
            for i in range(31):
                r = m.rand(.04, .109)
                m.rubble(s*m.rand(.67, 1.32), 0, m.rand(.14, .816), r, r*m.rand(.39, 1.31),
                         m.pick(colors), .7)

    # Steep, two-centred arch. The sides recede to a dark throat with a
    # glimpse of reflected light on the stair treads.
    def arc(t, offset=0):
        return (.395+offset)*sin(t), spring+(rise+offset)*cos(t)*(1-.29*abs(sin(t)))

    outline = [(-.395, 0)]+[arc(i*tau/32) for i in range(-8, 9)]+[(.395, 0)]
    m.face([(x, y, -.811) for x, y in reversed(outline)], "17131a")
    lip_z = {"dragon-city": .549, "imp-cache": .194, "lair": .324}[name]
    for a, b in zip(outline, outline[1:]):
        m.face([(*a, -.811), (*b, -.811), (*b, lip_z), (*a, lip_z)], colors[0], .38)
    for i in range(4):
        for j in range(3):
            m.box((j-1)*.27, 0, -.024-i*.152, .272, m.rand(.052, .06)+i*.041, .154,
                  m.pick(ashlar if not i else colors), .052)
    with finish("Glow"):
        for i in range(17):
            x = m.rand(-.297, .263)
            m.rubble(x, .157, m.rand(-.791, -.71), m.rand(.049, .106),
                     m.rand(.052, .135)*(1-.9*abs(x)), glow, .63)
    for s in (-1, 1):
        for i in range(5):
            m.box(s*.49, i*spring/5, lip_z*.5-.168, m.rand(.191, .241), spring/5,
                  lip_z+.439, m.pick(ashlar), .045)
        for i in range(8):
            a, b = i*tau/32+.004, (i+1)*tau/32-.004
            inset = m.rand(-.017, .014)
            lip = m.rand(.131, .201)
            front = lip_z+(m.rand(.011,.081) if i != 5 else .002)
            edge = [arc(s*a, inset), arc(s*b, inset), arc(s*b, lip), arc(s*a, lip)]
            if s < 0:
                edge.reverse()
            tint = m.pick(ashlar)
            m.face([(*v, front) for v in edge], tint)
            for k, u in enumerate(edge):
                v = edge[k-1]
                m.face([(*v, -.53), (*u, -.53), (*u, front), (*v, front)], tint)


def lair():
    cavern("lair", ("50464f", "6e6369", "504958", "736974", "5a565f"),
           ((1.74, 1.28, 1.06, .48), (1.08, .83, .67, .53)), .43, .43,
           ("827773", "a09689", "7a716c", "787481"), "ab66d4")
    # Roots spill down the high shoulder into the violet geode.
    with finish("Timber"):
        for i in range(8):
            x = m.rand(-1.078, -.776)
            path = [(-.81, 1.58, -.438), (x, 1.47, -.26), (x-.084, 1.01, -.013),
                    (x+m.rand(-.16, .094), .77, .119), (x+m.rand(-.16, .154), .32, .263),
                    (x+m.rand(-.149, .181), .046, .51)]
            for j, (a, b) in enumerate(zip(path, path[1:])):
                taper(a, b, .053-.008*j, .045-.008*j, m.pick(("684837", "514035", "766051")), 6)
    # Slate flakes grade down from the fault to the trodden entry.
    for s in (-1,1):
        for i in range(9):
            x = s*(.293+.159*sin(i*.671))
            z = .395+i*.054
            with finish("Earth"):
                m.stone(x,0,z,.163,m.rand(.138,.302),m.pick(basalt),n=5)
                for j in range(3):
                    u = x+s*(.063+j*.07)
                    m.rubble(u,.053,z+.022*j,m.rand(.059,.127),.037+.014*j,
                             m.pick(("454349","656164","514f58")), .74)
    for j in range(6):
        m.box(m.rand(-.089,.095),0,.124+j*.129,.491,m.rand(.053,.081),.125,m.pick(basalt),.068)


def imp_cache():
    slag = ("473c3c", "6a4e42", "554647", "60403a", "775142")
    cavern("imp-cache", slag, ((.91, .57, .81, .38), (1.38, 1.28, 1.07, .62)),
           .33, .304, ("824932", "9d613e", "734337", "9e795c"), "ff5618")
    # A battered clamped furnace, its iron grate and a stream of clinker.
    x, z = -.84, -.388
    for j in range(7):
        r = .404-.017*j
        m.strip((x, .48+.14*j, z), (x, .62+.14*j, z), m.pick(m.brick),
                [(0, r), (.84, r), (1, r-.024)], 10, .18, .047)
    for y, r in ((.93, .391), (1.37, .321), (1.603, .303)):
        drum(x, z, y, .069, r, m.iron, 12)
    # Two courses of refractory brick surround a deep, soot-lined throat.
    # One missing brick leaves a tongue of light on the upper edge.
    for j in range(2):
        y = 1.449+j*.148
        for i in range(12):
            if j and i == 2:
                continue
            a = (i+j*.5)*tau/12
            b = a+tau/12-.024
            h = y+.16-m.rand(.003,.051 if j else .013)
            def ring(t, r, v):
                return (x+r*cos(t), v, z+r*sin(t))
            r = m.rand(.147,.184)
            tint = m.pick(("684439","8a523a","774839","523839"))
            m.face([ring(a,.289,y),ring(a,.283,h),ring(b,.283,h),ring(b,.289,y)],tint)
            m.face([ring(a,r,y),ring(b,r,y),ring(b,r,h),ring(a,r,h)],"47221c")
            m.face([ring(a,r,h),ring(b,r,h),ring(b,.283,h),ring(a,.283,h)],tint,.79)
            for t,sign in ((a,1),(b,-1)):
                m.face([ring(t,r,y),ring(t,r,h),ring(t,.283,h),ring(t,.289,y)][::sign],tint,.52)
    with finish("Glow"):
        drum(x, z, 1.465, .014, .19, "cb4015")
        for i in range(6):
            a = i*tau/6
            m.rubble(x+.073*cos(a),1.473,z+.073*sin(a),.068,m.rand(.061,.14),fire)
    for i in range(-3, 4):
        m.rod((i*.094, .053, .178), (i*.094, .644-.061*abs(i), .178), .019, m.iron, 5)
    m.box(0, .356, .206, .79, .046, .041, m.iron)
    for s, cx, cz, y, radius in ((1, 1., .48, .32, .319), (-1, .91, .34, .54, .195)):
        m.strip((s*cx, .012, cz), (s*cx, y, cz), m.iron, [(0, radius*.68), (.84, radius), (1, radius*.93)], 11)
        for i in range(18):
            t = m.rand(0, tau)
            d = m.rand(0, radius*.84)
            hot = i%3 and d < radius*.56
            with finish("Glow" if hot else "Earth"):
                m.rubble(s*cx+d*cos(t), y-.036, cz+d*sin(t), .079, .097+radius-d,
                         m.pick(("bc3b17", "ef792d", "d45414")) if hot else slag[0])
    # A thin hot seam fractures the sloping crust. The walls of the crack
    # drop to molten rock, cooling to dark red near the end of the run.
    m.box(.015,.026,.434,1.437,.067,.841,"372e31",.013)
    fault = [(-.058,.152,.213,.053), (.027,.266,.212,.064),
             (-.044,.327,.195,.037), (.103,.426,.184,.051),
             (.095,.503,.163,.023), (.247,.567,.134,.045),
             (.195,.688,.122,.023), (.319,.738,.104,.015), (.381,.814,.099,.002)]
    for j, (a, b) in enumerate(zip(fault, fault[1:])):
        def edge(p, t, lift=0):
            x, z, h, w = p
            return x+t*w, h+lift, z
        with finish("Glow"):
            for u, v, tint in ((-1,-.38,"942817"),(-.38,.29,"ee7023"),(.29,1,"b73412")):
                m.face([edge(a,u),edge(b,u),edge(b,v),edge(a,v)], tint, 1.03-.081*j)
        for s in (-1, 1):
            # Each bank cools into tilted plates. Vary their joins, bevel
            # the newly broken edge and expose baked stone on the risers.
            h = m.rand(.024,.068)
            d, e = edge(a,s,h), edge(b,s,h-.012)
            u, v = edge(a,s,h-.018), edge(b,s,h-.028)
            outer = .555 if s > 0 else -.297
            p = (outer+m.rand(-.062,.039), d[1]+.029, d[2]-.028)
            q = (outer+m.rand(-.044,.056), e[1], e[2]-.018)
            r = (d[0]+s*.042,d[1]+.011,d[2])
            t = (e[0]+s*.039,e[1]+.008,e[2])
            m.face([edge(a,s),edge(b,s),v,u][::s], "a73e1c")
            m.face([u,v,t,r][::s], "723a31")
            m.face([r,t,q,p][::s], m.pick(basalt))
            m.face([t,(t[0],.086,t[2]),(q[0],.086,q[2]),q][::s],"493636")
            m.face([p,q,(q[0],.085,q[2]),(p[0],.085,p[2])][::s],m.pick(slag))
    for j in range(12):
        m.rubble(m.rand(-.528,-.243), .081, m.rand(.433,.862),
                 .104, m.rand(.082,.239), m.pick(slag))
    for i, (points, tint, pigment) in enumerate(m.faces):
        # A compact 2 by 2 yard around the furnace.
        m.faces[i] = ([(x*.681,y,z) for x,y,z in points], tint, pigment)


def dragon_city():
    granite = ("505461", "444652", "666571", "676d79", "737373")
    cavern("dragon-city", granite, ((1.28, 1.45, .94, .72), (1.63, 1.32, 1.06, .69)),
           .55, .648, ("796f61", "958773", "756f68", "877256"), "ffad37")
    # Horizontal ledges carry the stepped strata of the cliff over the arch.
    with finish("Earth"):
        for j in range(3):
            for i in range(5):
                x = (i-2)*.253 + (.041 if j%2 else -.034)
                h = 1.303+.04*sin(8*x)-.41*abs(x)+j*.086
                m.box(x,h,-.108-j*.127,.303,.114,.64,granite[(i+j)%5],.119)
    # An upper citadel cut into the crag, with copper-capped watch spires.
    for x, z, y, r in ((.76, -.398, 2.013, .358), (-.92, -.48, 1.523, .301),
                       (-.744, .036, 1.323, .194)):
        m.strip((x, .39, z), (x, y, z), granite[4],
                [(0, 1.15*r), (.78, .87*r), (.84, r), (1, r)], 8, tau/16)
        for j in range(8):
            a = tau*j/8
            u, v = sin(a), cos(a)
            lancet(x+.924*r*u, y-.174, z+.924*r*v, .302*r, .138,
                   "f39439" if j%3 != 1 else "805938", a)
            m.box(x+r*u, y-.45, z+r*v, r*.208, .267, r*.208, granite[2], .038)
        for level in (y-.197, y):
            m.strip((x, level, z), (x, level+.043, z), m.brass,
                    [(0, r), (1, r*1.08)], 8, tau/16)
        with finish("Alloy"):
            m.strip((x, y+.034, z), (x, y+1.31*r, z), "4a5151",
                    [(0, r*1.18), (.17, r*.836), (.69, r*.323), (1, .018)], 8, tau/16)
    # Watch slits and a ruined gate flank the hoard on opposite cliffs.
    for i in range(2):
        x = -.995+.212*i
        m.box(x,.576,.193,.242,.53,.321,granite[1],.049)
        lancet(x,.705,.353,.142,.332,"362a24")
        m.box(x,.653,.38,.187,.055,.123,granite[2])
    m.box(1.001,.302,.287,.425,.556,.321,granite[0])
    m.box(1.001,.337,.452,.29,.46,.032,shadow)
    for s in (-1, 1):
        for j in range(3 if s<0 else 2):
            m.box(1.001+s*.196,.315+j*.158,.47,.12,.157,.183,m.pick(granite),.049)
        m.beam((1.001+s*.197,.795,.499),(1.001+s*.016,1.052,.499),.099,granite[4],1.61)
    m.box(1.028,.77,.403,.256,.242,.162,granite[1],.043)
    for s in (-1, 1):
        with finish("Alloy"):
            for j in range(12):
                a, r = m.rand(0, tau), m.rand(.018, .312)
                m.rubble(s*(.966+r*cos(a)), .044, .538+r*sin(a), m.rand(.059, .118),
                         .316-.78*r, m.pick(("bd8849", "ad7941", "f4c968", "dbac51", "bb8f4e")))
            for j in range(6):
                a, r = m.rand(0, tau), m.rand(.182, .315)
                drum(s*(.966+r*cos(a)), .538+r*sin(a), .024, .376-.813*r, .056,
                     m.pick(("c0975a", "daa74c", "f5cd73")), 7)
    # A bronze-bound coffer open on top of the left hoard.
    m.box(-.98, .179, .462, .434, .227, .264, m.post, .022)
    m.box(-.98, .38, .344, .434, .209, .047, m.wood, .026)
    for x in (-1.132, -.828):
        m.box(x, .174, .462, .042, .241, .281, m.iron)
        m.box(x, .392, .344, .042, .209, .066, m.iron)
    m.box(-.98, .311, .601, .071, .082, .029, m.brass)
    with finish("Alloy"):
        for j in range(13):
            m.rubble(m.rand(-1.138, -.83), .389, m.rand(.409, .54), .059, m.rand(.036, .107),
                     m.pick(("c59149", "eac468", "daa756")))
    # A stone causeway supported by spurs of the ridge. Its twin rows
    # of gold-tipped dragon teeth converge on the tunnel.
    stair(1.326,1.241,7,.046,.128,granite)
    m.box(0,0,.257,1.061,.308,.59,granite[0])
    for s in (-1,1):
        for j in range(5):
            z = 1.254-j*.155
            x = s*(.629-j*.021)
            h = .223+j*.058
            m.box(x,0,z,.227,h,.172,m.pick(granite),.049)
            m.box(x,h,z,.239,.069,.178,"a58d63")
            if not j%2:
                taper((x,h+.063,z),(x+s*.065,h+.329,z-.064),.087,.004,m.brass,5)
        for j in range(7):
            m.stone(s*(.801+j*.079),0,m.rand(.721,1.006),.194,m.rand(.19,.328),m.pick(granite),n=5)


def forest_glen():
    # Old conifers close around the hollow, with a sunken trail between the tusks.
    for x, z, h, r in ((-.983, -.475, 1.94, .437), (-.296, -.578, 1.579, .322),
                       (.242, -.571, 2.211, .337), (.945, -.499, 1.736, .384),
                       (-1.077, .375, 1.254, .317), (1.037, .466, 1.117, .322)):
        # A wind-leaning stand with open patches between branches. Short
        # sunlit tips give way to a dark, sheltered mid-storey.
        first = len(m.faces)
        grove.conifer(x, z, h, r)
        for i in range(first,len(m.faces)):
            poly, tint, pigment = m.faces[i]
            weight = 1.0
            if pigment in grove.yew:
                height = poly[0][1]/h
                weight = (.72+.43*height)*(.93+.19*cos(11*x+14*height))
                tint = tint*[(1.18 if x<0 else 1.0),1.01,.71]
            points = [(a+.093*(b/h)**2, b, z+(c-z)*(.86+.113*sin(8*x))) for a,b,c in poly]
            m.faces[i] = (points, tint*weight, pigment)
    for i in range(6):
        m.box(m.rand(-.074, .074), 0, -.116+i*.151, .532, .053, .16, m.pick(m.granite), .05)
    for s in (-1, 1):
        horn(s*.646, .081, -.229, -s, .792, bone)
        for j in range(4):
            x, z = s*m.rand(.774, 1.216), m.rand(.042, .733)
            with finish("Earth"):
                m.stone(x, 0, z, .161, .132, m.pick(m.moss))
            grove.tuft(x, .086, z, m.rand(.134, .219), count=5)
        with finish("Bark"):
            grove.limb([(s*.828, 0, -.398, .161), (s*.629, .376, -.379, .129),
                        (s*.528, .572, -.352, .113), (s*.372, .728, -.305, .092),
                        (s*.143, .81, -.286, .068), (-s*.158, .768, -.269, .035)], "654838")
        grove.ivy(s*.304, .829, -.134, .325)
    portal(m.granite, .304, .353, -.219)
    # Forked roots grip the forward lip. The broken threshold and dark
    # reveal separate the buried entrance from the pale tusks.
    m.box(0,.039,-.126,.454,.286,.054,"151512")
    for s in (-1, 1):
        m.box(.13*s,.043,.01,.228,.088+.018*s,.215,"796e5b",.046)
        with finish("Bark"):
            grove.limb([(s*.49,.611,-.208,.067),(s*.261,.752,-.111,.052),
                        (s*.034,.71,-.076,.042),(-s*.13,.647,-.067,.014)],"49372b",5)
    # Root fans crawl over a collapsed standing stone, across the
    # entrance and out into the mossy, churned earth.
    with finish("Earth"):
        m.strip((0,0,.356),(0,.154,.356),"574938",
                [(0,.764),(.53,.623),(1,.513)],10,rough=.068,aspect=.614)
    m.strip((-.233,.019,.399),(-.346,.716,.352),"736f5e",
            [(0,.247),(.74,.227),(1,.174)],6,rough=.118)
    for s in (-1,1):
        with finish("Bark"):
            for j in range(3):
                grove.limb([(s*.914,.285,.321,.103),(s*.701,.117,.263+j*.094,.091),
                            (s*.436,.209,.231+j*.123,.072),(s*.193,.133,.272+j*.136,.036),
                            (-s*.168,.047,.353+j*.141,.008)],m.pick(("754933","5b4032","826249")),5)
    for x,z,w in ((-.608,.616,.238),(-.49,.708,.166),(-.829,.65,.182),(.764,.63,.24),
                  (-1.158,.659,.169),(.51,.694,.138),(1.205,.686,.124)):
        grove.tuft(x,.074,z,w,count=5)


def treasury_court(colors):
    """Split threshold flags and fallen masonry bordering the worn approach."""
    court(colors)
    for j in range(6):
        w = m.rand(.216, .428)
        for x, width in ((-.37+w/2, w), (w/2, .74-w)):
            m.box(x, 0, .009+j*.144, width-.012, m.rand(.054, .081), .141, m.pick(colors), .034)
    for s in (-1, 1):
        for i in range(7):
            x = s*m.rand(.682, 1.24)
            z = m.rand(.351, .764)
            with finish("Earth"):
                m.stone(x, .043, z, .132, .126, m.pick(("484b32", "697047", "685940")), n=5)


def dwarven_treasury():
    stone = ("655e5a", "776c64", "88847f", "6d6862")
    copper = ("995e37", "ad8049", "8f613c", "be965e")
    treasury_court(stone)
    # Deep barrel vault under a saddle of rock, braced by splayed buttresses.
    m.box(0, .023, -.576, 2.441, .987, .597, basalt[2])
    m.rod((0, .714, -.892), (0, .714, -.301), .707, basalt[1], 28)
    for z in (-.789, -.529, -.232):
        m.arch(0, .71, z, .743, 17, stone, .186)
    for s in (-1, 1):
        cairn(s*1.013, -.548, 1.419+s*.16, .382, stone)
        for j in range(7):
            m.box(s*.683, .175*j, -.242, .367, .172, .36, m.pick(stone), .036)
        for j in range(6):
            w = .461-.027*j
            z = .266-j*.071-(.153 if s<0 else 0)
            m.box(.917*s, .072+.211*j, z, w, .211, .525, m.pick(stone), .036)
            m.box(.917*s, .255+.211*j, z, w+.04, .052, .558, basalt[0])
        x = .91*s
        m.box(x, 1.354, -.154, .369, .203, .393, stone[1], .05)
        # A pair of open furnace vents, with a heavy cast iron cap.
        with finish("Alloy"):
            for dx in (-.1, 0, .1):
                m.box(x+dx, 1.55, -.154, .052, .187, .26, "645046")
            m.box(x, 1.723, -.154, .376, .079, .368, copper[0])
            m.strip((x, 1.796, -.154), (x, 1.951, -.154), "49504a",
                    [(0, .245), (.61, .128), (1, .088)], 4, tau/8)
        with finish("Glow"):
            m.box(x, 1.56, -.154, .284, .166, .197, "ce702e")
        for j in range(4):
            m.stone(s*m.rand(1.122, 1.263), .023, m.rand(-.19, .496), .177,
                    m.rand(.271, .739), m.pick(stone))
        # Bronze-bound payroll coffers and exposed ingots under the abutments.
        x = .86*s
        z = .487 if s<0 else .663
        m.crate_frame(x, .093, z, .511, .336, False)
        with finish("Alloy"):
            for k in (-1, 1):
                u = x+k*.173
                m.box(u, .085, z, .044, .245, .382, "51463c")
                for end in (-1,1):
                    # The turned corner is rubbed bright, the pin left oxidised.
                    v = z+end*.172
                    m.box(u,.297,v,.059,.046,.069,"bd975b",.04)
                    drum(u,v,.342,.011,.014,"4c5d53",6)
            m.box(x, .139, z, .496, .149, .316, "584834")
            for i in range(4 if s<0 else 6):
                u = x-.169+.11*(i%4)+.051*(i//4)
                v = z+m.rand(-.023,.022)
                y = .277+.058*(i//4)
                m.strip((u,y,v),(u,y+.068,v),m.pick(("ac8045","87633a","d6a757")),
                        [(0,.073),(1,.061)],4,tau/8,aspect=2.38)
        if s<0:
            # A lid propped against the partly unloaded coffer.
            with finish("Timber"):
                for j in range(4):
                    y = .071+j*.066
                    m.box(x,y,z+.242-j*.018,.534,.068,.052,m.pick((m.oak,m.wood,m.timber)))
            for k in (-1,1):
                u = x+k*.181
                m.beam((u,.073,z+.269),(u,.34,z+.201),.035,"776047")

    # The lower teeth engage a rack sunk into the right jamb.
    with finish("Alloy"):
        m.box(.391,.176,-.081,.918,.091,.092,"302e2c")
        for i in range(8):
            m.box(.028+.088*i,.26,-.082,.041,.046,.078,"877351",.009)
        m.box(.615,.169,-.022,.119,.157,.061,"493d32")
    # The toothed rim sits behind the projecting jambs. Six sliding bolts
    # run in dark channels between the iron door and the wheel boss.
    with finish("Alloy"):
        def disk(r, z, c):
            m.rod((0, .678, z-.048), (0, .678, z), r, c, 32)
        for r, z, c in ((.615,-.259,"342f2c"), (.578,-.225,"835c41"), (.509,-.204,"393936"),
                        (.445,-.181,"6e5c4a"), (.397,-.163,"403c3b"), (.339,-.152,"4d5051")):
            disk(r, z, c)
        for j in range(24):
            a = tau*j/24
            def pos(r, z):
                return r*cos(a), .678+r*sin(a), z
            m.beam(pos(.432,-.166), pos(.482,-.166), .06, m.pick(copper))
            m.rod(pos(.542,-.234), pos(.542,-.201), .021, "c89a64", 6)
            if j%4 == 0:
                m.beam(pos(.115,-.13), pos(.357,-.13), .082, "272b2c")
                m.beam(pos(.095,-.103), pos(.348,-.103), .051, "b78d59")
                m.beam(pos(.257,-.097), pos(.306,-.097), .085, "84664e")
        disk(.167, -.081, "65462f")
        disk(.116, -.055, "bc9057")
        disk(.069, -.035, "524337")
    # A rail carriage moves ingots straight out of the round vault.
    for j in range(6):
        m.box(0,.061,.071+j*.139,.926,.051,.086,m.pick((m.oak,m.wood,m.timber)))
    for s in (-1,1):
        x = .264*s
        m.box(x,.112,.389,.053,.058,.952,m.iron)
        for z in (.278,.624):
            m.rod((0,.278,z),(x*1.262,.278,z),.037,m.iron,6)
            m.strip((x-.074*s,.277,z),(x+.063*s,.277,z),m.iron,
                    [(0,.12),(.201,.12),(.231,.104),(1,.104)],12)
            m.rod((x+.05*s,.277,z),(x+.08*s,.277,z),.054,m.brass,7)
    m.box(0,.271,.451,.517,.102,.592,m.timber)
    for j in range(6):
        m.box(0,.36,.176+.107*j,.706,.054,.107,m.pick((m.oak,m.wood,m.timber)))
    for j in range(3):
        for i in range(4-j):
            x = (i-1.5+j*.5)*.136
            m.strip((x,.414+j*.066,.445),(x,.48+j*.066,.445),m.pick(("987446","c5a664","ad8447")),
                    [(0,.092),(1,.078)],4,tau/8,aspect=3.061)
    for z in (.278,.625):
        m.box(0,.612,z,.338,.023,.042,m.iron)
        for s in (-1,1):
            m.beam((s*.277,.393,z),(s*.153,.628,z),.031,m.iron)
    with finish("Alloy"):
        for j in range(6):
            z = .194+j*.106
            for s in (-1,1):
                m.box(s*.295,.398,z,.029,.272,.028,"2b2926")
            m.box(0,.657,z,.619,.033,.031,"28292b")
        for x in (-.259,0,.259):
            m.box(x,.678,.459,.036,.027,.583,"524537")
        m.box(0,.501,.732,.103,.112,.058,"835c41")


def medusa_stores():
    stone = ("a1927e", "84796a", "b3ad99", "89857b", "b5a68d")
    treasury_court(stone)
    # A colonnaded storehouse, its western aisle collapsed. The portico
    # shelters a dark, barred recess behind four surviving limestone shafts.
    m.box(.07, .033, -.672, 2.095, 1.163, .403, "635c52")
    portal(stone, .29, .544, -.432, True)
    for s in (-1, 1):
        for i in range(8):
            m.box(.855*s, i*.145, -.473, .566, .142, .142, m.pick(stone), .034)
        m.wall(s*1.276, -.684, .812, 5 if s > 0 else 2, True, ruin=True)
    for x, z, h in ((-.872,-.211,1.235), (-.369,-.211,1.235), (.369,-.211,1.235),
                    (.872,-.211,1.235), (-1.145,.559,.314), (1.183,.519,.772)):
        m.box(x, .037, z, .359, .109, .361, m.pick(stone), .035)
        drum(x, z, .139, .083, .157, stone[2])
        for i in range(4):
            y = .217+(h-.217)*i/4
            taper((x,y,z), (x,y+(h-.217)/4-.003,z), .119-i*.006, .113-i*.006, m.pick(stone), 12)
        if h > 1:
            for i in range(10):
                a = i*tau/10
                m.rod((x+.113*cos(a),.218,z+.113*sin(a)), (x+.09*cos(a),1.136,z+.09*sin(a)),
                      .017, stone[2], 5)
            taper((x,1.117,z), (x,1.199,z), .093, .169, stone[0], 10)
            m.box(x, 1.199, z, .358, .087, .358, stone[2], .018)
    # Chipped cornice, alternating triglyphs, a recessed tympanum and tiled pitches.
    for i in range(7):
        m.box((i-3)*.318, 1.277, -.476, .316, .19, .759, m.pick(stone), .029)
        for j in range(3):
            m.box((i-3)*.318+.041*(j-1), 1.296, -.083, .032, .153, .059, stone[3])
    m.box(0, 1.465, -.472, 2.376, .071, .862, stone[2])
    for z in (-.127, -.824):
        m.face([(-1.106,1.511,z),(1.106,1.511,z),(0,1.971,z)][::1 if z > -.25 else -1], "74685e")
    for s in (-1, 1):
        # Lapped terracotta tiles, dark beneath the ridge. A broken run just
        # below the ridge cap leaves a fan of damp, older clay on one pitch.
        m.beam((0,1.943,-.504), (s*1.16,1.472,-.504), .073, "442f29", 11.6)
        for j in range(7):
            z = -.845+j*.117
            for k in range(6):
                u = k*.189
                v = u + m.rand(.212,.239)
                if (s,j,k) in ((1,4,0),(-1,2,3),(1,5,4)):
                    v -= .115
                rain = s>0 and abs(j-4) <= k*.5
                colour = m.pick(("513d35","625042","5c4135") if rain
                                else ("714738","8c5c43","955c46","765047"))
                m.beam((s*u,1.996-.409*u,z),(s*v,2.018-.409*v,z),.055,colour,2.11)
    for j in range(6):
        z = -.906+j*.142
        if j != 3:
            m.rod((0,2.007,z),(0,2.007,z+.138),.046,m.pick(("8e6044","8c5138")),7)
    for s in (-1,1):
        for i in range(5):
            x = i*.232
            m.beam((s*x,1.989-.407*x,-.076), (s*(x+.231),1.896-.407*x,-.076), .123, m.pick(stone))
    # Gorgoneion, deeply set eyes and writhing stone locks on the pediment.
    m.strip((0,1.708,-.146), (0,1.708,-.032), stone[2], [(0,.143),(.65,.124),(1,.076)], 10, aspect=1.168)
    for s in (-1, 1):
        with finish("Glow"):
            m.box(.05*s, 1.712, -.028, .048, .022, .021, "bdb17a")
        for i in range(3):
            x = .104+.048*i
            m.rod((s*.083,1.79,-.08), (s*x,1.845-i*.054,-.074), .026, stone[0], 6)
            m.rod((s*x,1.845-i*.054,-.074), (s*(x+.106),1.764-i*.063,-.071), .028, stone[2], 6)
    # Serpent relief under a fracture in the lintel. Carry the crack
    # across the projecting edge so it also catches from above.
    m.box(0,1.286,-.057,1.048,.166,.024,"554c40")
    def coil(t):
        return (-.466+.065*t,1.357+.047*sin(t*.94),-.031)
    for i in range(14):
        m.rod(coil(i),coil(i+1),.019+.001*i,"aaa287",5)
    m.stone(.444,1.356,-.026,.061,.071,"a49573",n=5)
    crack = ((-.227,1.472,-.028),(-.152,1.392,-.015),(-.193,1.347,-.017),(-.128,1.271,-.018))
    for a,b in zip(crack,crack[1:]):
        m.beam(a,b,.022,shadow)
    # The remaining pots sit under a surviving return of the portico.
    m.box(.92,.693,.136,.78,.118,.673,stone[0],.051)
    m.box(1.213,.091,.184,.128,.624,.446,stone[3])
    m.box(.889,.656,.134,.693,.04,.65,"514b45")
    for index,(x,z,h) in enumerate(((-.79,.154,.491),(-.604,.437,.361),
                                     (.695,.146,.564),(.98,.19,.438),(.721,.51,.352),(.978,.421,.38))):
        m.strip((x,.081,z), (x,h,z), m.pick(("8e6044", "805444", "754738")),
                [(0,.068),(.48,.131),(.68,.119),(.81,.057),(.97,.057),(1,.081)], 10)
        drum(x, z, h, .009, .063, shadow)
        # A complete lid, one cleaved in half and one missing a wedge.
        lids = {0: range(8), 2: range(4,8), 4: (0,1,2,5,6,7)}
        for j in lids.get(index, ()):
            a,b = j*tau/8, (j+1)*tau/8
            m.face([(x,h+.036,z),(x+.078*cos(b),h+.011,z+.078*sin(b)),
                    (x+.078*cos(a),h+.011,z+.078*sin(a))],"b08a69")
        for s in (-1, 1):
            m.rod((x+.109*s,h*.68,z), (x+.142*s,h*.851,z), .014, "ad7b5b", 5)
            m.rod((x+.142*s,h*.851,z), (x+.05*s,h*.946,z), .014, "ad7b5b", 5)
    with finish("Earth"):
        for i in range(14):
            x, z = m.rand(-1.095, -.621), m.rand(-.687, -.197)
            m.stone(x, 1.49+.391*(1.164+x), z, .104, .138, m.pick(m.moss), n=6)
    # Raised processional platform and three-tiered limestone altar
    # with a shallow libation dish and handles in the shape of snakes.
    stair(.812,.948,4,.059,.148,stone)
    m.box(0,.022,.032,.913,.209,.546,m.pick(stone),.031)
    for y,r,h in ((.224,.29,.085),(.302,.238,.063),(.364,.187,.241)):
        m.strip((0,y,.287),(0,y+h,.287),m.pick(stone),
                [(0,r),(.07,r*1.081),(.921,r*.948),(1,r)],10)
    with finish("Alloy"):
        m.strip((0,.574,.287),(0,.821,.287),"987142",
                [(0,.15),(.252,.167),(.68,.255),(.871,.299),(1,.298)],14)
        for s in (-1,1):
            grove.limb([(s*.159,.571,.287,.032),(s*.327,.704,.287,.041),
                        (s*.361,.828,.287,.037),(s*.316,.93,.287,.028),
                        (s*.207,.872,.287,.043)],"b59158")
    drum(0,.287,.818,.009,.256,shadow,14)


def scale_cupola(x, y, z, r, h, count):
    """Circular copper courses with folded lower edges and raised radial ribs."""
    patina = ("45625d", "3c5a51", "597c71", "59766a", "426960")
    with finish("Alloy"):
        profile = [(0,1),(.085,1.04),(.24,.927),(.467,.868),(.677,.656),(.851,.319),(1,.127)]
        m.strip((x,y-.032,z),(x,y+.085*h,z),"282d2c",[(0,r),(.74,1.065*r),(1,1.04*r)], count)
        for j in range(1,len(profile)-1):
            t, w = profile[j]
            u, v = profile[j+1]
            def pt(a, height, radius):
                return x+r*radius*cos(a), y+h*height, z+r*radius*sin(a)
            for i in range(count):
                a, b = tau*i/count, tau*(i+1)/count
                # Salt is carried straight down by runoff. Drier upper
                # plates hold onto their original red-brown cast.
                stream = .65*sin(4*a+x)+.45*cos(7*a-x+.22*j)
                if stream>.52:
                    c = m.pick(("559785","659282","658c78"))
                elif t>.59 or stream<-.71:
                    c = m.pick(("725748","95684e","81664d"))
                else:
                    c = m.pick(patina)
                left, right = pt(a,t,w+.017), pt(b,t,w+.017)
                m.face([left,pt(a,u,v),pt(b,u,v),right], c, .76 if j==1 else 1.0)
                m.face([pt(a,t,w),left,right,pt(b,t,w)], "283d38")
                if i%4 == 0:
                    m.rod(left, pt(a,u,v), .014, "ad8255", 5)
        m.strip((x,y+h-.035,z), (x,y+h+.25,z), "bc9055",
                [(0,.083),(.215,.087),(.356,.039),(.589,.055),(1,.006)], 9)


def naga_bank():
    stone = ("766b5c", "b19e7f", "938674", "a99980")
    treasury_court(stone)
    m.box(0, .051, -.541, 2.337, 1.039, .613, stone[0])
    portal(stone, .29, .541, -.188, True)
    for j in range(11):
        x = (j-5)*.212
        m.box(x, .944, -.531, .209, .134, .698, m.pick(stone), .017)
        m.box(x, .961, -.147, .129, .147, .097, stone[1])
    for s in (-1, 1):
        for i in range(3):
            x = s*(.526+.256*i)
            lancet(x, .219, -.234, .193, .601, "99bcb0")
            m.box(x, .162, -.176, .208, .061, .142, stone[2])
            taper((x+.116*s,.094,-.189), (x+.116*s,.956,-.189), .067, .046, stone[3], 8)
        x, z = .965*s, .399
        drum(x,z,.061,.161,.409,stone[0],12)
        drum(x,z,.212,.063,.425,stone[2],12)
        for j in range(6):
            a = tau*j/6
            u, v = x+.302*cos(a), z+.302*sin(a)
            m.strip((u,.269,v), (u,.884,v), m.pick(stone),
                    [(0,.087),(.154,.085),(.222,.047),(.809,.042),(.918,.088),(1,.097)], 8)
            drum(u,v,.364,.044,.068,m.brass,8)
        drum(x,z,.863,.114,.395,stone[1],12)
        drum(x,z,.951,.047,.406,m.brass,12)
        drum(x,z,.256,.298,.112,stone[0],8)
        drum(x,z,.522,.085,.179,m.brass,8)
        lantern(x,.585,z,.114,"89c3ad")
        # Raking ribs over six slate chapel pitches flank the single
        # copper dome. Stone springers sit on the drum below.
        with finish("Weathered"):
            peak = (x,1.529,z)
            for j in range(6):
                a = tau*j/6
                b = tau*(j+1)/6
                e = (x+.426*cos(a),.993,z+.426*sin(a))
                end = (x+.426*cos(b),.993,z+.426*sin(b))
                m.face([end,e,peak],slate[j%4])
                m.beam(e,peak,.039,stone[0])
                m.beam(e,end,.056,stone[2])
            drum(x,z,1.481,.097,.054,stone[2],6)
    m.box(0,1.081,-.522,2.411,.117,.791,stone[2])
    # Seat the dome on a central drum, leaving two parapeted terraces.
    for s in (-1, 1):
        m.box(s*.832,1.196,-.177,.745,.072,.089,stone[0])
        m.box(s*1.153,1.196,-.567,.104,.074,.681,stone[0])
        for i in range(4):
            m.box(s*(.55+.201*i),1.264,-.177,.108,.103,.119,stone[1])
    drum(0,-.498,1.177,.194,.424,stone[1],16)
    drum(0,-.498,1.336,.068,.438,m.brass,16)
    scale_cupola(0,1.39,-.498,.409,.683,20)
    # Recessed counting grille under the porch. No raised sill on the
    # approach, which must remain clear of the counter.
    stair(.849, .974, 5, .038,.118, stone)
    m.box(0,0,.045,.821,.179,.487,stone[1])
    for s in (-1,1):
        x = s*.379
        for z in (-.143,.424):
            m.strip((x,.062,z),(x,.936,z),stone[1],
                    [(0,.141),(.181,.133),(.226,.082),(.864,.067),(1,.138)],8)
            for y in (.212,.818):
                drum(x,z,y,.055,.113,m.brass,8)
        m.box(x,.824,.141,.174,.144,.697,stone[0])
    m.arch(0,.574,.424,.381,11,stone,.113)
    m.box(0,.918,.132,.942,.103,.72,stone[1])
    m.box(0,.171,.282,.621,.211,.152,stone[0])
    m.box(0,.378,.262,.638,.406,.086,shadow)
    m.box(0,.38,.372,.704,.061,.244,stone[1])
    for i in range(-3,4):
        m.box(.086*i,.427,.336,.026,.419-abs(i)*.041,.029,m.iron)
    for y in (.491,.693):
        m.box(0,y,.352,.668,.026,.032,m.iron)
    for s in (-1,1):
        m.beam((s*.488,1.038,.133),(0,1.319,.133),.051,slate[0],14)
        for z in (-.218,.139,.481):
            m.beam((s*.49,1.061,z),(0,1.343,z),.036,stone[3])


MODELS = {
    "bank.churchyard": churchyard,
    "bank.mansion": mansion,
    "bank.crypt": crypt,
    "bank.orc-ruins": ruins,
    "bank.lair": lair,
    "bank.keep": keep,
    "bank.hideout": hideout,
    "bank.forest-glen": forest_glen,
    "bank.dragon-city": dragon_city,
    "bank.dwarven-treasury": dwarven_treasury,
    "bank.imp-cache": imp_cache,
    "bank.medusa-stores": medusa_stores,
    "bank.naga-bank": naga_bank,
}
