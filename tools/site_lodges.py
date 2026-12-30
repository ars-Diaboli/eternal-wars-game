"""Regional halls and working courts for recruit dwellings.

Use each town's roof profile, masonry and light. The outlying courts draw
on the same key paintings (docs/content/art/towns). +Z faces the player.
The front centre of BBB/BAB holds the porch. Heroes stop outside.
15 m at 2560×1440, fit about 2.45 × 1.62 m, height 1.5–2.5 m (~150 × 120 px).
Target 6,400 travel triangles at 2 px², cap 12,000 or the lower fitted limit.
Six-cell planning allowance 54,000–76,500.
"""
from math import cos, sin, tau

import site_architecture as town
from site_architecture import conflux, utopia
from site_art import finish, m
from site_ironwork import panel, plate


def threshold(style, wood=False):
    """Sunken double doors and a pair of crossed spears behind the porch."""
    trim = m.oak if wood else style.trim
    door = m.wood if wood else m.bark
    if style in (town.inferno, town.dungeon, town.academy):
        door = style.roof
    if style == utopia:
        door = "9c703f"
    # A projecting pediment supports the roundel and interrupts the eave.
    m.box(0, .522, -.248, .528, .227, .231, style.wall)
    m.face([(-.285, .74, -.121), (.285, .74, -.121), (0, .996, -.121)], style.foot)
    for s in (-1, 1):
        m.beam((.302*s, .725, -.284), (0, .992, -.284), .064, style.roof, 5.69)
    # The arch sits just proud of the hall, with two iron-bound doors below.
    m.box(0, .016, -.164, .457, .405, .089, town.shadow)
    m.rod((0, .42, -.201), (0, .42, -.115), .228, town.shadow, 16)
    m.arch(0, .42, -.136, .264, 11, (trim, trim, style.wall), .084)
    for s in (-1, 1):
        m.box(s*.264, 0, -.136, .09, .43, .129, trim)
        for i in range(3):
            m.box(s*(.037+i*.067), .019, -.106, .064, .543-i*i*.021, .021, door)
        for y in (.217, .426):
            m.box(s*.127, y, -.087, .154, .031, .025, m.iron)
        m.rod((s*.062, .287, -.094), (s*.062, .287, -.061), .024, m.brass)
        m.rod((s*.185, .563, -.084), (-s*.176, .968, -.084), .021, trim, 5)
        town.taper((-s*.14, .929, -.084), (-s*.224, 1.03, -.084), .046, .003, m.iron)
    for z, r, colour in ((-.077, .135, m.brass), (-.055, .106, style.foot), (-.044, .049, trim)):
        m.rod((0, .768, z-.026), (0, .768, z), r, colour, 10)


def stoop(style, width=.65):
    """Jointed landing between masonry cheeks, spreading out at the foot."""
    for i in range(3):
        x = (i-1)*width/3
        m.box(x, 0, .125, width/3-.004, .161, .424, m.pick((style.foot, style.wall)))
    for i in range(4):
        m.box(0, 0, .405+i*.137, width+.051*i, .132-.031*i, .138, m.pick((style.foot, style.wall)), .024)
    for s in (-1, 1):
        x = s*(width/2+.058)
        m.box(x, 0, .13, .121, .272, .46, style.foot)
        for i in range(3):
            m.box(x+.024*s*i, 0, .433+i*.127, .138, .238-.066*i, .133, style.wall, .052)
        m.beam((x, .267, .368), (x+.057*s, .131, .741), .134, style.foot, .54)


def portico(style):
    """The hall's arch projects across the raised landing on two free columns."""
    stoop(style)
    for s in (-1, 1):
        x = s*.379
        town.drum(x, .337, .223, .108, .117, style.foot, 8)
        town.taper((x, .326, .337), (x, .649, .337), .079, .062, style.wall, 8)
        m.box(x, .632, .337, .19, .092, .19, style.trim)
        m.box(x, .658, .086, .124, .091, .501, style.wall)
    m.arch(0, .714, .337, .379, 11, (style.wall, style.trim), .115)
    for s in (-1, 1):
        m.beam((s*.44, .727, .337), (0, 1.179, .337), .068, style.roof)
        m.beam((0, 1.151, .337), (s*.22, .925, -.152), .049, style.roof)


def gangway(height):
    """Deck on piles, with a knee-high rail and three treads down to the road."""
    with finish("Timber"):
        for s in (-1, 1):
            x = .336*s
            m.box(x, .021, .157, .092, height-.048, .542, m.bark)
            for z in (.023, .409):
                town.drum(x, z, .003, height+.306, .053, m.post, 7)
                town.drum(x, z, height+.232, .041, .06, m.oak, 7)
            m.beam((x, height+.21, -.048), (x, height+.21, .453), .061, m.wood)
            m.beam((x, height+.209, .413), (x, height+.031, .142), .041, m.post)
        for i in range(5):
            m.box(.009*sin(i), height-.04, -.04+i*.105, .649, .04, .099, m.pick((m.wood, m.timber)))
        for i in range(3):
            m.box(0, 0, .501+i*.147, .683+.033*i, height*(3-i)/4, .144, m.pick((m.timber, m.wood)), .014)


def rail(s, colour):
    for i in range(5):
        x, z = s*(1.231-.017*i*i), .108+i*.151
        top = m.rand(.36, .44)
        town.drum(x, z, 0, top, .054, colour, 6)
        if i:
            for h in (.151, .299):
                m.rod((u, h, v), (x, h, z), .029, m.wood, 5)
        u, v = x, z


def bank(style, s, height=.28):
    for i in range(8):
        t = i*tau/20
        x, z = (.979+.227*cos(t))*s, .127+.48*sin(t)
        h = height*m.rand(.76, 1.28)
        m.stone(x, 0, z, m.rand(.127, .187), h, m.pick((style.wall, style.foot, style.foot)))
        if style in (town.sylvan, town.swamp, utopia, conflux):
            m.stone(x, h*.71, z, .112, .094, m.pick(m.moss))


def brazier(style, x, z, height):
    town.drum(x, z, 0, .124, .148, style.foot, 8)
    town.taper((x, .11, z), (x, height, z), .114, .087, style.wall, 8)
    town.drum(x, z, height-.066, .068, .132, style.trim, 8)
    town.taper((x, height, z), (x, height+.138, z), .083, .178, m.iron, 8)
    for i in (-1, 0, 1):
        town.lantern(x+i*.071, height+.119, z, .106-.047*abs(i), style.light)


def edge_stones(style):
    """Erosion along the two yard fronts, either side of the steps."""
    for s in (-1, 1):
        for i in range(6):
            x = (.728+.108*i)*s
            z = .867 if i == 2 else m.rand(.734, .861)
            m.stone(x, .003, z, .106, m.rand(.045, .117), m.pick((style.foot, style.foot, "584f41")), n=5)
        m.box(s*.907, .001, .885, .265, .047, .158, style.foot, .021)


def buttress(style, x, z, height, width=.264):
    """Flaring weathered masonry spur with a stepped coping."""
    for i in range(6):
        w = width*(1.12-.065*i)
        m.box(x, i*height/6, z-.026*i, w, height/6, w*1.14,
              m.pick((style.wall, style.foot, style.wall)), .058)
    m.box(x, height-.025, z-.129, width, .061, width, style.trim, .034)


def traceried_bay(style, x, z, y, width, height):
    """Two lancets under a pointed hood, inset in the front plane of the bay."""
    m.box(x, y, z, width, height*.648, .082, town.shadow)
    m.face([(x-width/2, y+.64*height, z+.042),
            (x+width/2, y+.64*height, z+.042), (x, y+height, z+.042)], town.shadow)
    for s in (-1, 1):
        m.box(x+s*width*.5, y, z+.042, .046, height*.68, .081, style.foot)
        m.beam((x+s*width*.5, y+height*.65, z+.048), (x, y+height, z+.048), .054, style.trim)
        town.lancet(x+s*width*.229, y+height*.056, z+.043, width*.365, height*.663, style.light)
    m.box(x, y-.043, z+.037, width+.093, .079, .148, style.trim, .012)


def haven():
    """Limestone range. One straw butt, an open arrow shed and a slate watch tower."""
    style = town.haven
    town.hall_shell(style, -.041, -.497, 1.975, .57, .81)
    threshold(style)
    stoop(style)
    # A slate hood backed by the watchtower over the muster yard.
    for side in (-1, 1):
        x = .38*side
        m.box(x, .215, .329, .083, .475, .088, m.post)
        m.beam((x, .469, .329), (x, .711, .089), .076, m.timber)
    m.box(0, .643, .329, .935, .078, .094, m.bark)
    m.roof(0, .18, .981, .534, .683, .272, ("465269", "44586e", "546479"), lean=True)
    m.roof(-.269, -.481, 2.146, .804, .82, .436,
           ("465269", "44586e", "546479", "496374"))
    town.turret(style, .995, -.302, .293, 1.176, .526)
    m.box(-1.156, .006, -.443, .317, .835, .545, style.foot, .019)
    m.box(-1.156, .086, -.443, .354, .682, .581, style.wall)
    m.box(-.678, .899, -.452, .221, .491, .194, style.foot, .035)
    m.box(-.678, 1.369, -.452, .266, .087, .246, style.trim, .018)
    m.box(-.678, 1.432, -.452, .153, .031, .126, town.shadow)
    buttress(style, -1.013, -.027, .828)
    traceried_bay(style, -.644, -.184, .226, .287, .531)
    # A straw target shows through the open south face of the rack.
    x = -.873
    for s in (-1, 1):
        m.beam((x+s*.203, 0, .433), (x-s*.028, .67, .302), .055, m.wood)
    m.beam((x, 0, .107), (x, .511, .468), .057, m.bark)
    for i, colour in enumerate((m.oak, "c1a473", "754334", "d3ba88", "853b2a")):
        z = .472+i*.01
        m.rod((x, .43, .28 if i == 0 else z-.021), (x, .43, z), .276-.055*i, colour, 16)
    for i in range(12):
        t = i*tau/12
        m.rod((x+.268*cos(t), .43+.268*sin(t), .284),
              (x+.27*cos(t), .43+.27*sin(t), .475), .024, "a2804a", 5)
    for i in range(14):
        u, y = x+m.rand(-.098, .103), m.rand(.36, .525)
        m.rod((u, y, .487), (u, y, .525), .014, m.char, 5)
    for dx, dy in ((.035, .043), (-.052, -.012)):
        m.rod((x+dx, .42+dy, .496), (x+2*dx, .457+dy, .788), .014, m.bark, 5)
    rail(1, m.bark)
    for x in (.609, 1.12):
        m.beam((x, .01, .489), (x+.045, .719, .434), .079, m.post)
        m.beam((x, .32, .468), (x, .862, -.026), .059, m.wood)
    m.roof(.897, .172, .668, .56, .63, .234, m.roof_oak, lean=True)
    m.barrel(.842, .54, .12, 0)
    for i in range(6):
        tip = .842+m.rand(-.13, .13), m.rand(.49, .584), m.rand(.567, .653)
        m.rod((.842, .238, .54), tip, .017, m.wood, 5)
        town.taper(tip, (tip[0], tip[1]+.067, tip[2]), .032, .014, town.bone, 4)
    edge_stones(style)


def academy():
    """A pale limewashed court with a single copper lantern over a columned recess."""
    style = town.academy._replace(wall="b3ae9f", trim="cfc4a5", roof="466762", foot="656665")
    town.hall_shell(style, -.081, -.487, 1.743, .608, .951)
    threshold(style)
    portico(style)
    m.roof(-.16, -.485, 1.916, .795, .952, .39, ("516869", "445955", "516865", "54716d"))
    for x in (-.964, .721):
        buttress(style, x, .08, .891)
    for x in (-.63, .462):
        traceried_bay(style, x, -.19, .248, .214, .622)
    # Sunken light behind an open, patinated observatory lantern.
    x, z = .958, -.288
    town.tower(style, x, z, .348, 1.072)
    town.drum(x, z, 1.01, .09, .43, style.trim, 12)
    for i in range(10):
        a = i*tau/10
        town.drum(x+.332*cos(a), z+.332*sin(a), 1.09, .419, .037, style.foot, 6)
    town.lantern(x, 1.071, z, .138, style.light)
    town.orbit(x, 1.248, z, .191, .45, m.brass, .016)
    town.canopy(style, x, z, 1.467, .443, .325)
    # Broad arcade to balance the one tall watch tower.
    for s in (-1, 1):
        u = 1.051*s
        m.box(u, .001, .339, .48, .131, .956, style.foot, .021)
        for t in (-1, 1):
            town.drum(u+t*.156, .583, .119, .533, .063, style.wall, 8)
            town.drum(u+t*.156, .583, .123, .111, .088, style.foot, 8)
        m.arch(u, .631, .583, .157, 8, (style.wall, style.trim), .115)
        for i in range(6):
            m.stone(u+m.rand(-.193, .193), .016, .788, .101, m.rand(.075, .134), m.pick(m.granite))
    edge_stones(style)


def crypt_door(style):
    """Recessed double grille. Each jamb steps forward to carry its own order of voussoirs."""
    at = panel(0, .018, -.236, 0)
    arch = [(.224, 0), (.224, .461), (.203, .568), (.149, .678), (0, .819)]
    outline = arch + [(-x, y) for x, y in arch[-2::-1]]
    plate(at, [(x*1.72, y*1.24) for x, y in outline], -.126, .078, style.wall)
    plate(at, outline, .066, .116, "191820")
    town.lancet(0, .494, -.12, .227, .304, "5d9bb5")
    for s in (-1, 1):
        # Battered jamb blocks with a darker outer foot and a continuous inner roll.
        for i in range(3):
            y = .018 + i*.152
            m.box(s*.274, y, -.134, .105, .15, .12, "777477", .023)
            m.box(s*.369, y, -.151, .099, .15, .188,
                  m.pick((style.wall, "605f62", "74706a")), .024)
        m.box(s*.323, .002, -.166, .228, .128, .226, "4c4a49", .026)
        m.box(s*.323, .458, -.155, .217, .063, .199, style.trim, .022)
        town.drum(s*.243, -.094, .118, .354, .029, style.trim, 6)
        for i in range(4):
            m.box((.022+i*.054)*s, .039, -.105, .035, .436, .025, m.iron)
        for y in (.103, .344, .452):
            m.box(s*.113, y, -.086, .211, .031, .025, "766354")
        m.rod((s*.052, .238, -.097), (s*.052, .238, -.061), .028, "aa875b")
        m.beam((s*.119, .498, -.088), (0, .763, -.088), .022, m.iron)
        # Two concentric courses, stepped in depth. Leave the joint shadow exposed.
        def corner(a, b, order):
            return s*a*(1+.424*order), .495+(b-.461)*(1+.366*order)
        for (x, y), (u, v) in zip(arch[1:], arch[2:]):
            for ring in range(2):
                quad = [corner(x, y, ring), corner(x, y, ring+1),
                        corner(u, v, ring+1), corner(u, v, ring)]
                plate(at, quad[::s], .043, .162+.029*ring,
                      m.pick((style.wall, "878078", style.trim)) if ring else "6e6964", .993)
    stoop(style, .596)
    # The iron fence ends in stepped obelisks above the crypt stairs.
    for s in (-1, 1):
        x = s*.361
        m.box(x, .24, .343, .193, .114, .191, style.wall)
        m.strip((x, .351, .343), (x, .798, .343), style.foot,
                [(0, .121), (.76, .073), (1, .003)], 4, tau/8)
        m.box(x, .562, .343, .134, .042, .134, style.trim)


def grave_fire(style, x, z, s):
    """Blue tongues rise through an open, splayed iron basket."""
    town.drum(x, z, 0, .105, .149, style.foot, 8)
    town.taper((x, .099, z), (x, .337, z), .106, .079, style.wall, 8)
    town.drum(x, z, .314, .063, .116, style.trim, 8)
    with finish("Alloy"):
        town.taper((x, .376, z), (x, .437, z), .068, .109, "403e48", 8)
        for i in range(8):
            a, b = i*tau/8, (i+1)*tau/8
            rim = x+.153*cos(a), .557, z+.153*sin(a)
            m.beam((x+.094*cos(a), .414, z+.094*sin(a)), rim, .027, m.iron)
            m.beam(rim, (x+.153*cos(b), .557, z+.153*sin(b)), .025, "5b5650")
    with finish("Glow"):
        for i in (-1, 0, 1):
            u, v = x+.053*i, z-.026*s*i
            h = .679-.079*abs(i)+.025*s*i
            m.strip((u, .422, v), (u+.032, h, v-.015), "4aa9c9" if i else "75d2e3",
                    [(0, .029), (.381, .052), (.65, .038), (1, .003)], 6, rough=.13)


def necropolis():
    """A bell spire above a crenellated crypt and its iron graveyard."""
    style = town.necropolis._replace(wall="5e6061", trim="97928a", foot="424347", light="51b2d1")
    town.hall(style, 0, -.497, 1.685, .57, .81, .517)
    crypt_door(style)
    m.box(0, 1.059, -.495, .371, .61, .361, style.wall)
    town.lancet(0, 1.383, -.314, .161, .243, style.light)
    m.box(0, 1.609, -.495, .437, .087, .432, style.trim)
    m.strip((0, 1.68, -.495), (0, 2.273, -.495), style.roof,
            [(0, .357), (.133, .259), (.561, .105), (1, .018)], 4, tau/8)
    for s in (-1, 1):
        x = s*.995
        town.tower(style, x, -.302, .293, 1.14)
        m.box(x, 1.14, -.302, .596, .286, .596, style.wall)
        town.lancet(x, 1.171, -.004, .145, .212, "6391a6")
        m.box(x, 1.409, -.302, .691, .067, .691, style.trim)
        m.box(x, 1.473, -.302, .592, .014, .592, style.foot)
        for u in (-1, 0, 1):
            for v in (-1, 0, 1):
                if u or v:
                    height = .079 if u == 0 and v == s else m.rand(.13, .157)
                    m.box(x+.26*u, 1.48, -.302+.26*v, .145, height, .143,
                          m.pick(("716c67", "646060", style.wall)), .074)
        grave_fire(style, s*.742, .684, s)
        for z in (.148, .427):
            m.box(.893*s, 0, z, .237, .306, .116, style.wall, .04)
            m.arch(.893*s, .301, z, .081, 7, (style.trim,), .076)
        for i in range(8):
            m.stone(s*m.rand(.869, 1.172), .003, m.rand(.191, .597), m.rand(.071, .121),
                    m.rand(.056, .114), m.pick(("42473a", "535449", "413f3d")), n=5)
        for i in range(10):
            t = i*tau/23
            x, z = s*(.915+.299*cos(t)), .081+.598*sin(t)
            h = .485+.101*cos(t*3)
            town.drum(x, z, 0, h, .02, m.iron, 5)
            town.taper((x, h-.062, z), (x, h+.062, z), .041, .002, m.iron, 4)
            if i:
                for y in (.172, .324):
                    m.rod((u, y, v), (x, y, z), .021, m.iron, 5)
            u, v = x, z


def crystal(x, y, z, w, h, dx, colour):
    with finish("Glow"):
        m.strip((x, y, z), (x+dx, y+h, z), colour, [(0, .34*w), (.211, w), (.733, .841*w), (1, .014)], 5)


def inferno():
    """Ash-black chimneys and a clinker arch over the furnace outfall."""
    style = town.inferno
    town.hall(style, 0, -.497, 1.67, .586, .966, .292)
    threshold(style)
    stoop(style, .573)
    for s in (-1, 1):
        x = s*.34
        m.box(x, .249, .289, .171, .207, .171, m.iron)
        town.horn(x, .45, .289, s, .438, "573c32")
        for y in (.298, .41):
            m.box(x, y, .289, .19, .029, .19, "915f44")
    for s, h in ((-1, 1.41), (1, .836)):
        x = .978*s
        town.turret(style, x, -.335, .299, h, h*.308)
        for j in range(4):
            town.drum(x, -.335, .14+j*h*.213, .047, .317, m.iron, 10)
        town.horn(s*.586, .824, -.269, -s, .669, "42383b")
        for i in range(13):
            u, z = (.96+.259*cos(i*tau/13))*s, .263+.454*sin(i*tau/13)
            height = (.167+.448*(.727-z))*m.rand(.81, 1.38)
            if s > 0:
                if z < .291:
                    height *= 1.741
                elif .679 < u < 1.148:
                    # Keep the furnace outfall clear down to the lip.
                    u = .724 if u < .922 else 1.182
                    height *= .517
            m.stone(u, .002, z, m.rand(.127, .196), height, m.pick(("392f32", "4d3e3a", "352b2c")))
        traceried_bay(style, .483*s, -.182, .182, .243, .494)
    # The molten channel is set between split blocks on the right, clear of the steps.
    x = .902
    m.box(x, .022, .44, .314, .121, .791, m.char)
    with finish("Glow"):
        for i in range(5):
            m.box(x+.021*sin(i*1.38), .133, .127+.137*i, .157-.011*i, .029, .14, "c74a19", .093)
    for s in (-1, 1):
        m.box(x+s*.147, .021, .436, .116, .248, .308, style.foot, .051)
    for z in (.343, .446, .549):
        m.arch(x, .246, z, .146, 8, ("513938", "624942", "493434"), .103)
    brazier(style, -.722, .61, .361)
    edge_stones(style)


def dungeon():
    """Wet, columnar basalt. One mineral vein reaches the stained glass."""
    style = town.dungeon._replace(wall="494956", trim="565562", foot="322f3a", roof="343443")
    town.hall(style, 0, -.497, 1.674, .57, 1.061, .613)
    for s in (-1, 1):
        m.beam((0, 1.703, -.489), (s*.332, 1.056, -.096), .089, "71737e")
        m.beam((s*.292, 1.703, -.489), (s*.615, 1.056, -.096), .076, "616473")
        for i in range(7):
            x = s*(.683 + .088*i)
            z = .724 + m.rand(-.074, .042)
            m.stone(x, .007, z, .106, m.rand(.117, .279), m.pick(("4c4a4b", "4f525f", "36343a")))
    threshold(style)
    stoop(style, .581)
    for s in (-1, 1):
        x = s*.352
        for i in range(3):
            z = .075+i*.158
            h = .831-.163*i
            town.drum(x, z, .184, h-.184, .11, style.foot, 6)
            town.drum(x, z, h-.066, .068, .117, "646574", 6)
            crystal(x, h, z, .055, .174, .039*s, "8564a7")
    for s in (-1, 1):
        x = .966*s
        town.turret(style, x, -.32, .296, .954 if s < 0 else 1.155, .823)
        for i in range(9):
            u, z = s*(.923+.256*cos(i*tau/9)), .314+.402*sin(i*tau/9)
            h = (.391+(.728-z)*.608)*m.rand(.718, 1.267)
            m.strip((u, 0, z), (u+.065*s, h, z), m.pick(("43434c", "35313e", "4d505a")),
                    [(0, .179), (.834, .146), (1, .122)], 6, rough=.098)
            with finish("Alloy"):
                town.drum(u+.065*s, z, h-.044, .049, .117, "475061", 6)
    traceried_bay(style, -.529, -.185, .238, .286, .773)
    # One low crack with a small cluster jutting out of its lip.
    for i in range(5):
        h = .617-.069*i
        x = -.854-.066*i
        crystal(x, .218, .689+.042*sin(i), .071, h, -.096, "9767bf")
    with finish("Alloy"):
        m.rod((-.736, .935, -.046), (-.851, .617, .663), .034, "69537a", 5)
    edge_stones(style)


def elemental():
    """A low pool and a single crystal cage above the stepped cloister."""
    style = conflux
    town.hall(style, 0, -.497, 1.674, .57, .866, .32)
    threshold(style)
    stoop(style)
    for s in (-1, 1):
        x = .388*s
        town.taper((x, .233, .291), (x, .49, .291), .118, .068, style.wall, 8)
        town.taper((x, .479, .291), (x, .568, .291), .071, .164, style.trim, 8)
        town.drum(x, .291, .566, .018, .133, "578492")
        town.lantern(x, .581, .291, .063, "74c1d1")
    for side in (-1, 1):
        m.beam((side*.504, .869, -.101), (side*.308, 1.187, -.481), .055, style.trim)
        traceried_bay(style, side*.474, -.183, .179, .239, .609)
    x, z = -.924, -.248
    town.tower(style, x, z, .361, .956)
    town.drum(x, z, .928, .163, .438, style.trim, 12)
    crystal(x, 1.055, z, .159, .581, 0, style.light)
    for i in range(6):
        a = i*tau/6
        def spoke(radius, y):
            return x+radius*cos(a), y, z+radius*sin(a)
        for a1, a2 in (((.309, 1.048), (.297, 1.547)), ((.297, 1.547), (.195, 1.788)), ((.195, 1.788), (0, 1.941))):
            m.beam(spoke(*a1), spoke(*a2), .079, style.wall)
        b = a+tau/6
        m.beam(spoke(.297, 1.547), (x+.297*cos(b), 1.547, z+.297*sin(b)), .048, style.trim)
    town.drum(x, z, 1.88, .113, .087, m.brass, 8)
    # Stone channel from the shallow arcade to the basin.
    for u in (.817, 1.143):
        buttress(style, u, -.241, 1.147, .215)
    for y in (.378, .812, 1.062):
        m.box(.984, y, -.282, .474, .096, .294, style.foot, .024)
    m.arch(.984, .561, -.163, .166, 9, m.limestone, .073)
    town.lantern(.984, .468, -.201, .086, "5593af")
    for a in range(5):
        town.drum(.987, .004+a*.032, .447-a*.016, .055, .04, "578492", 6)
    for s in (-1, 1):
        for i in range(4):
            m.box(s*(.868+.041*i), 0, .085+i*.188, .527+.034*i, .229-.049*i, .195,
                  m.pick((style.foot, style.wall)), .093)
    x, z = .938, .151
    town.drum(x, z, .176, .129, .333, style.foot, 12)
    town.taper((x, .284, z), (x, .496, z), .181, .383, style.wall, 12)
    with finish("Glow"):
        town.drum(x, z, .493, .019, .306, "539399", 16)
    for i in range(14):
        t = i*tau/14
        m.stone(x+.336*cos(t), .454, z+.336*sin(t), .084, .092, m.pick(m.limestone))
    town.lantern(x, .499, z, .083, "74c1d1")
    brazier(style, -.902, .461, .361)
    edge_stones(style)


def timber_frame(style, pitch, reeds=False):
    """Expose the braces between the uprights, taper and stain the feet."""
    with finish("Timber"):
        for s in (-1, 1):
            for x in (.36, .827, 1.21):
                u = x*s
                m.beam((u, .015, -.068), (u, .92, -.068), .089, m.bark)
                m.beam((u, .489, -.064), (u-.28*s, .893, -.064), .068, m.wood)
            m.box(1.047*s, .28, -.428, .413, .623, .638, m.timber)
            town.lancet(1.051*s, .437, -.107, .135, .315, style.light)
        m.box(0, .844, -.432, 2.598, .094, .746, m.bark)
        m.box(0, .242, -.42, 2.527, .096, .706, m.wood)
    if reeds:
        # Dense, irregular reed bundles above the dark wall plate.
        for s in (-1, 1):
            for i in range(31):
                x = (i-15)*.084
                tint = m.pick(("99824d", "ac8b53", "ad935d", "79633d", "6f6045"))
                m.strip((x, m.rand(.774, .865), -.46+s*m.rand(.359, .395)),
                        (x, 1.414, -.457), tint,
                        [(0, .063), (.553, .071), (1, .053)], 6, rough=.064)
            m.rod((0, 1.411, -.457), (s*1.394, 1.499, -.457), .068, m.bark)
    else:
        m.roof(0, -.474, 2.65, .853, .918, .461, pitch)


def sylvan():
    """A low shingle eave borne by a live, forked bough above a wattle court."""
    style = town.sylvan
    with finish("Timber"):
        town.hall_shell(style, 0, -.497, 1.674, .57, .788)
    threshold(style, True)
    gangway(.157)
    for s in (-1, 1):
        # A bent branch from each post rises to meet the green eave.
        town.taper((s*.332, .412, .408), (s*.426, .749, .262), .066, .047, m.bark)
        town.taper((s*.426, .749, .262), (s*.281, .967, -.109), .047, .093, m.wood)
        for i in range(5):
            m.stone(s*(.408-.03*i), .734+.043*i, .242-.078*i, .096, .116, m.pick(m.moss))
    timber_frame(style, ("435348", "33473e", "435958", "526549", "596645"))
    bank(style, -1, .162)
    with finish("Timber"):
        m.strip((-1.054, 0, .326), (-.796, 1.115, -.13), m.bark,
                [(0, .24), (.22, .157), (.67, .104), (1, .144)], 8, rough=.11)
        for i in range(6):
            a = tau*i/6
            town.taper((-1.029, .339, .267), (-1.038+.333*cos(a), .019, .31+.459*sin(a)),
                       .094, .034, m.bark)
        for s in (-1, 1):
            town.taper((-.978, .598, .096), (-.84+s*.362, .966, -.081), .097, .056, m.wood)
            town.taper((-.84+s*.33, .932, -.078), (-.75+s*.481, 1.386, -.39), .064, .019, m.bark)
    for i in range(19):
        x, z = m.rand(-1.248, -.514), m.rand(-.249, -.072)
        m.stone(x, .929-.812*(z+.082), z, m.rand(.049, .112), .105, m.pick(m.moss))
    with finish("Timber"):
        # Weave the fence over alternating stakes.
        for i in range(8):
            x, z = 1.281-.013*i*i, .002+.111*i
            town.drum(x, z, 0, m.rand(.412, .559), .033, m.bark, 5)
            if i:
                for j in range(6):
                    y, off = .059+.056*j, (-1)**(i+j)*.037
                    m.rod((u-off, y, v-off), (x+off, y, z+off), .033, m.pick((m.oak, m.wood)), 5)
            u, v = x, z
    # Shingle repairs and a living ridge sweep up towards the south-west limb.
    for i in range(8):
        x = i*.237-1.071
        town.taper((x, 1.401, -.471), (x+.269, 1.402, -.473), .045, .056, m.pick((m.bark, m.wood)))
        if i in (0, 1, 6, 7):
            m.stone(x, 1.377, -.462, .104, .133, m.pick(m.moss))
    for i in range(6):
        x = -.418+i*.251
        m.shingle((x, 1.195, -.272), (x-.025, 1.069, -.143), .108, m.pick(("52654d", "706956")))
    town.lantern(.644, .424, .779, .082, style.light)
    m.barrel(.963, .281, .123, 0)
    edge_stones(style)


def stronghold():
    """An offset hide watch post, a trophy beam and two rawhide drums."""
    style = town.stronghold
    with finish("Timber"):
        town.hall_shell(style, 0, -.497, 1.674, .57, .788)
        town.lodge(style, 1.018, -.287, .394, 1.24, .452, True)
        m.box(-.935, .016, -.481, .519, .769, .628, m.wood)
    threshold(style, True)
    gangway(.153)
    for s in (-1, 1):
        x = s*.336
        m.strip((x, .449, .411), (x+s*.147, .819, .363),
                town.bone, [(0, .064), (.46, .041), (1, .006)], 6)
        town.drum(x, .411, .417, .074, .085, m.iron, 7)
    m.roof(-.243, -.449, 2.035, .787, .81, .436, ("73513e", "80553f", "995e40", "734732"))
    # One carved ridge timber and horned skull, lashed behind the gable.
    m.beam((-.518, 1.243, -.45), (.36, 1.273, -.45), .109, m.bark)
    m.beam((0, .706, -.077), (0, 1.305, -.459), .099, m.wood)
    m.strip((0, 1.34, -.339), (0, 1.559, -.446), town.bone, [(0, .055), (.691, .138), (1, .115)], 7)
    for s in (-1, 1):
        m.rod((s*.062, 1.482, -.338), (s*.062, 1.482, -.302), .031, town.shadow, 6)
        town.taper((s*.072, 1.533, -.436), (s*.298, 1.639, -.44), .067, .014, town.bone)
        for i in range(9):
            x, z = s*(1.243-.009*i*i), .088+.085*i
            h = (.593-.018*i)*m.rand(.83, 1.132)
            m.strip((x, 0, z), (x, h, z), m.pick((m.bark, m.timber, m.wood)),
                    [(0, .077), (.78, .069), (1, .009)], 6)
            m.stone(x, .001, z, .107, .116, m.pick(("534234", "71624a", "564536")))
            if i:
                m.beam((u, .23, v), (x, .23, z), .052, m.bark)
            u, v = x, z
        x, z = s*.82, .31
        h = .679 if s < 0 else .474
        m.strip((x, .01, z), (x, h, z), m.wood, [(0, .171), (.39, .146), (.74, .204), (1, .212)], 10)
        town.drum(x, z, h-.028, .046, .223, "c7a676")
        for y, r in ((h*.351, .154), (h-.104, .214)):
            town.drum(x, z, y, .047, r, m.bark)
        for i in range(10):
            a, b = i*tau/10, (i+(-1)**i)*tau/10
            m.rod((x+.16*cos(a), h*.374, z+.16*sin(a)), (x+.223*cos(b), h-.058, z+.223*sin(b)),
                  .016, "b89364", 4)
    edge_stones(style)


def bestiary():
    """Swamp stilt house with eel traps, a hanging shell and wet duckboards."""
    style = town.swamp
    with finish("Timber"):
        town.hall_shell(style, 0, -.497, 1.674, .57, .646, .257)
        for i in range(8):
            x = (i-3.5)*.331
            m.rod((x, 0, -.726), (x, .361, -.726), .081, m.bark, 6)
            m.rod((x, 0, -.174), (x, .361, -.174), .076, m.bark, 6)
        m.box(0, .271, -.178, .437, .529, .06, town.shadow)
        for s in (-1, 1):
            m.beam((.264*s, .275, -.145), (.264*s, .833, -.145), .063, m.wood)
            for i in range(3):
                m.box(s*(.037+i*.072), .279, -.138, .064, .508, .033, m.pick((m.timber, m.wood)))
            for y in (.39, .638):
                m.box(s*.131, y, -.119, .174, .033, .03, m.iron)
    timber_frame(style, None, reeds=True)
    gangway(.279)
    for s in (-1, 1):
        for i in range(12):
            x, z = m.rand(.713, 1.273)*s, m.rand(.063, .734)
            m.stone(x, .002, z, .137, m.rand(.036, .122), m.pick(("524330", "414332", "66553b")))
            for j in range(2):
                town.taper((x, .018, z), (x+m.rand(-.08, .08), m.rand(.133, .394), z+.033),
                           .021, .003, m.pick(("677039", "81804c", "534527")), 4)
    for s in (-1, 1):
        m.beam((s*.967, .901, -.055), (s*.768, 1.447, -.449), .063, m.bark)
        m.beam((s*.451, .892, -.058), (s*.356, 1.43, -.439), .054, m.timber)
        m.rod((s*.947, 1.42, -.444), (s*.947, 1.517, -.444), .063, m.wood, 6)
    m.beam((-.724, .865, -.178), (-.724, 1.145, .408), .069, m.bark)
    m.rod((-.724, 1.13, .379), (-.724, .764, .379), .019, m.oak, 5)
    town.shell(-.724, .646, .348, .142)
    for x, z in ((.824, .502), (1.128, .221)):
        m.strip((x, .042, z), (x, .51, z), m.timber, [(0, .12), (.45, .169), (1, .058)], 9)
        for y, r in ((.198, .161), (.298, .159), (.446, .103)):
            town.drum(x, z, y, .027, r, m.bark, 9)
        town.drum(x, z, .51, .008, .049, town.shadow)
    edge_stones(style)


def dragon_utopia():
    """A rib-vaulted entrance cut between two weathered rock bastions."""
    style = utopia
    town.hall(style, 0, -.497, 1.674, .57, .847, .157)
    threshold(style)
    stoop(style, .733)
    for s in (-1, 1):
        x = .436*s
        m.box(x, .266, .281, .206, .102, .246, style.trim, .023)
        town.taper((x, .348, .281), (x*.92, .74, .214), .113, .067, town.bone, 8)
        town.taper((x*.92, .74, .214), (x*.48, .965, .148), .069, .004, town.bone, 8)
    for s in (-1, 1):
        x = .966*s
        # Break the flanks into six fire-cracked courses of stone.
        buttress(style, x, .505, 1.073 if s < 0 else .719, .461)
        for i in range(7):
            u, v = s*(.965+.227*cos(i*tau/7)), .396+.29*sin(i*tau/7)
            m.stone(u, .002, v, .155, m.rand(.204, .527), m.pick(("47403d", "625a50", "877c69")))
        for i in range(4):
            h = (.923 if s < 0 else .62) - i*.121
            m.stone(x-.087*s, h, .511-.061*(3-i), .169, .178, m.pick(("71614b", "716255", "645749")))
        m.stone(x, 1.092 if s < 0 else .751, .416, .262, .197, "706659")
        for i in range(5):
            u, z = x+.185*s*cos(i*tau/5), -.324+.207*sin(i*tau/5)
            m.stone(u, 0, z, .237, m.rand(1.09, 1.436), m.pick((style.wall, style.foot, "6c6d6a")))
        town.drum(x, -.324, 1.028, .179, .319, style.foot, 8)
        town.turret(style, x, -.324, .213, 1.616, .399)
        # Each pair of tusks curves inwards from a carved stone shoe.
        m.box(s*.62, 0, -.135, .256, .321, .258, style.foot)
        m.box(s*.62, .298, -.135, .282, .091, .283, style.trim)
        def point(t):
            return s*(.62-.641*t*t), .364+1.236*t, -.135
        for a, b in ((0, .33), (.33, .69), (.69, 1)):
            town.taper(point(a), point(b), .114-.097*a, .114-.097*b, town.bone, 8)
        for i in range(5):
            m.stone(s*(.093+i*.142), .916, -.51, .156, m.rand(.123, .38), m.pick(m.slate))
        # Overlapping bronze scales caught below the hoard ribs.
        for i in range(5):
            x = s*(.634+.041*i)
            z = .738+.09*sin(i*1.72)
            m.strip((x, .045, z), (x, .183, z-.083), m.pick(("6c6941", "af843a", "6e4031")),
                    [(0, .011), (.62, .077), (1, .042)], 5, aspect=.27)
    for i in range(3):
        z = -.164+.067*i
        r = .563-i*.009
        m.arch(0, .418, z, r, 11, ("765335", "b89c6d", "765535"), .074)
        for s in (-1, 1):
            m.box(s*r, 0, z, .057, .417, .058, style.foot)
    for j in range(7):
        x = (j-3)*.061
        m.box(x, .042, -.067, .023, .512-.016*abs(j-3), .038, m.iron)
    for s in (-1, 1):
        m.rod((s*.143, .394, -.047), (s*.143, .394, .004), .042, m.brass, 8)
    edge_stones(style)


MODELS = {
    "dwelling.haven": haven,
    "dwelling.sylvan": sylvan,
    "dwelling.academy": academy,
    "dwelling.necropolis": necropolis,
    "dwelling.inferno": inferno,
    "dwelling.dungeon": dungeon,
    "dwelling.stronghold": stronghold,
    "dwelling.swamp-bestiary": bestiary,
    "dwelling.conflux": elemental,
    "dwelling.dragon-utopia": dragon_utopia,
}
