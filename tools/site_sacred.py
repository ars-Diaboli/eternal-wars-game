"""Original architecture for places of worship and magical travel."""
from functools import partial
from math import cos, sin, tau

import site_gothic as gothic
from site_architecture import lancet
from site_art import arch, beam, box, brass, face, finish, iron, m, oak, rand, rng, rod, roof, stone, strip
from site_waters import fountain, magic_well, vortex


ashlar = ("bcb5a2", "d3c9ac", "afa699", "c4ae90")
basalt = ("4b4450", "685d61", "615a5f", "514955")
ivory, umber, shadow = "eadaaf", "887764", "251f2c"
bronzework, gilt, honey = "996131", "f7cc73", "ffbd62"
copper = ("346664", "438581", "356b74")
choose = rng.choice


def turned(x, z, c, profile, n=10, aspect=1):
    """Turned stonework specified by absolute (height, radius) pairs."""
    strip((x, 0, z), (x, 1, z), c, profile, n, tau/(2*n), aspect=aspect)


def step(x, z, y, w, d, h, c):
    # A chamfer on both arrises catches the sun, even on a low step.
    strip((x, y, z), (x, y+h, z), c, [(0, .66*w), (.16, .707*w), (.82, .707*w), (1, .67*w)],
          4, tau/8, aspect=d/w)


def paving(x, width=.63, dark=False):
    """Tapered, broken-bond approach. All tread heights stay below a visitor's boots."""
    colors = basalt if dark else ashlar
    pitch = .144 if dark else .169
    for j in range(6):
        z = .057 + pitch*j
        w = width * (1 - j*.044)
        joint = w*(.45 if j%2 else .65)
        for start, end in [(0, joint), (joint, w)]:
            box(x + (start+end-w)/2, 0, z, end-start-.01, .047-.004*j, pitch-.005, choose(colors), .024)


def column(x, z, lo, hi, r, c=ivory):
    turned(x, z, c, [(lo, r*1.52), (lo+.068, r*1.52), (lo+.11, r), (hi-.11, r*.82),
                     (hi-.059, r*1.36), (hi, r*1.36)], 8)
    for y in [lo+.094, hi-.13]:
        turned(x, z, brass, [(y, r*1.19), (y+.03, r*1.19)], 8)


def gem(x, y, z, r, c, stretch=1.6):
    with finish("Glow"):
        turned(x, z, c, [(y-stretch*r, r*.07), (y-r*.18, r), (y+r*.22, r), (y+stretch*r, .06*r)], 6)


def votive(x, z, lo, h, r=.087, c=honey):
    y = lo+h
    turned(x, z, iron, [(lo, r*1.3), (lo+.048, r*1.22), (lo+.093, r*.55), (y-.087, r*.5),
                         (y-.031, r*1.25), (y, r*1.25)], 7)
    turned(x, z, brass, [(y-.042, r*1.31), (y-.006, r*1.31)], 7)
    gem(x, y+r*.59, z, r*.87, c)


def arc_door(x, z, y, r, tint=shadow):
    """A round-headed opening flanked by ashlar piers."""
    box(x, .033, z, 2*r, y-.033, .094, tint)
    rod((x, y, z-.044), (x, y, z+.046), r, tint, 18)
    arch(x, y, z+.047, r*1.09, 11, ashlar, r*.29)
    for s in (-1, 1):
        column(x+s*r*1.09, z+.051, 0, y, .183*r, choose(ashlar))
    box(x, y+r*.84, z+.088, r*.34, r*.51, r*.4, brass)


def spire(x, z, y, w, d, h, colors):
    """A steep hipped roof with flared courses and a gilded crown."""
    def at(u, v, t):
        f = (1-t)**1.37
        return x+w*u*f/2, y+h*t, z+d*v*f/2

    corners = [(-1, -1), (-1, 1), (1, 1), (1, -1)]
    for i, (u, v) in enumerate(corners):
        a, b = corners[i-1]
        beam(at(u, v, 0), at(a, b, 0), .043, brass)
        for j in range(4):
            low, high = j*.226, (j+1)*.226
            beam(at(u, v, low), at(u, v, high), .027, brass)
            for k in range(3):
                def point(f, t):
                    return at(u+(a-u)*f/3, v+(b-v)*f/3, t)
                face([point(k+1, low), point(k, low), point(k, high), point(k+1, high)], choose(colors))
    turned(x, z, brass, [(y+h*.82, .052), (y+h*.95, .058), (y+h+.096, .008)], 6)


def foundation(x, z, width, depth, dark=False):
    """Weathered broken courses worn low around the perimeter of a platform."""
    palette = basalt if dark else gothic.ashlar
    step(x, z, 0, width-.056, depth-.053, .088, palette[2])
    for s in (-1, 1):
        for i in range(7):
            u = x+width*(i-3)/7
            v = z+s*(depth/2-.078)
            box(u, 0, v, width/7, rand(.104, .146), .151, choose(palette), .046)
            with finish("Earth"):
                m.rubble(u, .004, v+s*.074, rand(.055, .087), rand(.073, .125),
                         choose(("6b5245", "674538", "62543d") if dark else m.moss))
        for i in range(4):
            box(x+s*(width/2-.079), 0, z+(i-1.5)*(depth-.294)/4,
                .161, .139, (depth-.294)/4, choose(palette), .04)


def ogive(x, z, top, half, palette=ashlar):
    """A two-centred arch springing from the capitals on either side."""
    for s in (-1, 1):
        def at(t):
            return x+s*half*(2*cos(t*tau/6)-1), top+half*(1.55*sin(t*tau/6)-1.342), z
        for j in range(5):
            beam(at(j/5), at((j+1)/5), .082, choose(palette), 1.49)
    strip((x, top-.114, z), (x, top+.039, z), palette[0], [(0, .037), (1, .073)], 5)


def threshold(width, dark=False):
    """Worn apron and split treads. Only the rear cell carries raised stone."""
    foundation(0, -.507, .792, .755, dark)
    palette = basalt if dark else gothic.ashlar
    for i in range(7):
        z = -.051+(.158 if dark else .139)*i
        joint = rand(-.099, .099)
        for s in (-1, 1):
            w = width*(.55-.018*i)-s*joint+rand(-.031, .031)
            box(joint+s*w/2, 0, z, w-.009, .083-i*.009, .157 if dark else .14, choose(palette), .031)
            if i < 5:
                with finish("Earth"):
                    m.rubble(joint+s*(w+.021), .002, z, rand(.044, .073),
                             rand(.039, .074), choose(("645848", "6b7042", "7b7c42")))


def inward_sill():
    """The one-way receiver has a bronze channel let into its footstones."""
    foundation(0, -.507, .792, .755, True)
    for i in range(3):
        joint = rand(-.115,.115)
        for s in (-1,1):
            w = .311-.031*i-s*joint
            step(joint+s*w/2,-.214+.082*i,0,w,.087,.174-.042*i,choose(basalt))
    for s in (-1,1):
        beam((0,.176,-.229),(s*.184,.174,-.169),.032,brass)
        for i in range(4):
            x = s*rand(.294,.393)
            stone(x,.003,rand(-.173,-.109),rand(.056,.097),rand(.12,.249),choose(basalt))
            with finish("Earth"):
                m.rubble(x,0,-.077,.083,rand(.042,.114),choose(m.moss))


def portal_frame(tint, inward=False):
    """The animated face stays in shader coordinates. The stone rim is separate."""
    if inward:
        inward_sill()
    else:
        threshold(.53, True)
    step(0, -.5, .127, .823, .702, .068, "716965")

    def ring(t, extra=0, depth=0):
        # Shader coordinates are (x/.305, (y-.79)/.58).
        return ((.305+extra)*cos(t), .79+(.58+extra*.86)*sin(t)+depth*.5,
                -.49-(.302+extra*.42)*sin(t)+depth*.86)

    n = 28
    for i in range(n):
        a, b = i*tau/n, (i+1)*tau/n
        with finish("Portal"):
            face([(0, .79, -.49), ring(a), ring(b)], tint)
        # Recessed mortar joints between the tapered moonstone blocks.
        w = rand(.135, .166)
        depth = rand(.127, .158)
        colour = choose(("685f5a", "988e83", "676663", "958574", "857970"))
        profile = [(-.009, -.102), (w-.028, -.115), (w, -.065), (w, depth-.056),
                   (w-.031, depth), (.026, depth), (-.009, .062)]
        left = [ring(a+.005, *p) for p in profile]
        right = [ring(b-.005, *p) for p in profile]
        for j in range(len(profile)):
            face([left[j-1], right[j-1], right[j], left[j]], colour, 1.21 if j == 4 else 1)
        face(left, colour, .58)
        face(right[::-1], colour, .58)
        # Riveted bronze bezel and four armoured keystones.
        rod(ring(a, .018, .112), ring(b, .018, .112), .014, bronzework, 5)
        # Obsidian inner return. The field retains its original shader UVs
        # while the raised cut stone casts shade around the aperture.
        # A scorched throat behind the lighter, weathered arris.
        for r, h, outer, front, shade in ((-.034,.003,-.017,.088,"1c1824"),
                                           (-.017,.088,.017,.127,"5b5352")):
            face([ring(a,r,h),ring(a,outer,front),ring(b,outer,front),ring(b,r,h)], shade, .87)
        if i%2 == 0:
            beam(ring(a,.125,depth),ring(b,.124,depth),.047,choose(gothic.ashlar),1.78)
        if i%7 == 0:
            with finish("Alloy"):
                beam(ring(a, .083, depth), ring(b, .083, depth), .111, "986639", .489)
            gem(*ring((a+b)*.5, .079, depth+.026), .043, "cb9df2", 1.19)
        elif i%2 == 0:
            rod(ring((a+b)*.5, .071, depth-.009), ring((a+b)*.5, .071, depth+.027),
                .027, iron, 6)


def portal_marks(direction, tint):
    # Bed the glyphs in the tilted sill and crown, leaving the animated
    # opening clear. The paired arch has an opposing cap and sill.
    for d, y in ([(direction,.344)] if direction else [(-1,.344),(1,1.248)]):
        def at(x, height, depth):
            return x, height+.5*depth, -.49-.521*(height-.79)+.86*depth
        for side in (-1,1):
            a, b = .171*side, y-.066*d
            tip = y+.089*d
            beam(at(a,b,.096),at(0,tip,.096),.135,"393034")
            beam(at(a,b,.148),at(0,tip,.148),.103,"443831")
            with finish("Alloy"):
                beam(at(a,b,.204),at(0,tip,.204),.064,"f8d48c")
            # Spring the beveled wing from an actual skewback block.
            beam(at(a,b,.113),at(.244*side,y-.101*d,.105),.128,choose(gothic.ashlar))
        if y < .5:
            box(0,.097,-.156,.354,.168,.126,"494445",.045)
    if direction == 0:
        # Broken return ribs. Offset the missing stones across the two sides.
        for side in (-1,1):
            def at(t):
                return side*(.433-.164*t*t),.223+t*1.012,-.218-.272*t
            for j in range(7 if side == 1 else 5):
                beam(at(j/7),at((j+.957)/7),.092,choose(gothic.ashlar),1.18)
    elif direction < 0:
        # Two long scuffs on the road-facing edge of the split treads.
        for j in range(5):
            for side in (-1,1):
                x = side*(.119+rand(-.021,.021))
                beam((x,.081-.009*j,.158*j-.099),(x+.014,.081-.009*j,.158*j),
                     .018,choose(("534139","5b554f")))
    for s in (-1, 1):
        x = .336*s
        top = {0: .656, 1: .853, -1: .476}[direction]
        # Buttresses lean back into the ring. The one-way exit has a broken crown.
        for i in range(4):
            y = .137+i*.145
            box(x, y, -.63, .192, .149, .233, choose(gothic.ashlar), .046)
        h = {0: 1.424, 1: 1.18, -1: 1.364+.222*s}[direction]
        strip((x, .661, -.642), (x-.043*s, h, -.737), choose(basalt),
              [(0, .141), (.62, .087), (.81, .093), (1, .018)], 6, rough=.096)
        beam((x, .342, -.522), (x, .882, -.703), .147, iron)
        turned(x, -.247, "716470", [(.126, .141), (.252, .146), (.279, .104),
                                    (top-.088, .067), (top-.037, .106)], 7)
        for y in (.238, top-.065):
            turned(x, -.247, brass, [(y, .115), (y+.038, .103)], 7)
        for j in range(5):
            a = j*tau/5
            strip((x+.073*cos(a), top-.034, -.247+.073*sin(a)),
                  (x+.095*cos(a), top+.117, -.247+.095*sin(a)), iron, [(0, .032), (1, .007)], 4)
        gem(x, top+.071, -.247, .062, tint)
        for i in range(7):
            m.rubble(s*rand(.278, .384), .103, rand(-.762, -.159),
                     rand(.059, .091), rand(.084, .218), choose(basalt))


def portal(direction):
    """Direction is +1 in, -1 out, 0 both."""
    tint = {0: "8659cd", 1: "aa49cb", -1: "b08be4"}[direction]
    portal_frame(tint, direction == 1)
    portal_marks(direction, tint)
    # Three broad outer voussoirs crown the upper curve.
    for i in range(3):
        t = (6+i)*tau/28
        def voussoir(a,h):
            return .463*cos(a), .824+(.677+h)*sin(a), -.403-.348*sin(a)
        a = voussoir(t, .008)
        b = voussoir(t+tau/28, .008)
        beam(a,b,.119 if i == 1 else .082,choose(gothic.ashlar),1.46)
    for s in (-1,1):
        for j in range(4):
            x = s*(.379-.014*j)
            box(x, .164+j*.137, -.335, .152, .147, .186, choose(gothic.ashlar), .059)


def portal_bastion(x):
    """A round watchtower, with a crenellated gallery under a blue slate spire."""
    z = -.488
    step(x, z, .006, .681, .824, .128, choose(basalt))
    turned(x, z, umber, [(.129, .342), (.199, .347), (.31, .284)], 12)
    for i in range(7):
        y = .302+.128*i
        turned(x, z, choose(gothic.ashlar), [(y, .269), (y+.11, .266), (y+.128, .256)], 12)
    for i in range(8):
        t = i*tau/8
        u, v = sin(t), cos(t)
        if i%2:
            strip((x+.274*u, .196, z+.274*v), (x+.23*u, .868, z+.23*v), choose(ashlar),
                  [(0, .085), (.26, .078), (.9, .06), (1, .049)], 5)
        else:
            lancet(x+.255*u, .555, z+.255*v, .122, .395, honey, t)
        beam((x+.223*u, .979, z+.223*v), (x+.32*u, 1.18, z+.32*v), .079, choose(ashlar))
    turned(x, z, brass, [(.394, .277), (.435, .277)], 12)
    turned(x, z, ivory, [(1.135, .288), (1.209, .348), (1.273, .348), (1.305, .313)], 12)
    for i in range(10):
        a = i*tau/10
        b = a+.061*tau
        def merlon(t, r, h):
            return x+r*sin(t), h, z+r*cos(t)
        beam(merlon(a, .282, 1.36), merlon(b, .282, 1.36), .116, choose(ashlar))
        beam(merlon(a, .282, 1.438), merlon(b, .282, 1.438), .047, ivory, 2.71)
    turned(x, z, umber, [(1.27, .188), (1.53, .181)], 10)
    for i in range(5):
        t = i*tau/5
        lancet(x+.173*sin(t), 1.311, z+.173*cos(t), .074, .174, honey, t)
    # Stepped courses with brass hips and a luminous capstone.
    def radius(i):
        return .035+.224*(1-i/5)**1.37
    for j in range(5):
        y = 1.513+.103*j
        r = radius(j)
        turned(x, z, choose(("31445e", "435677", "334966", "426077")),
               [(y, r), (y+.022, r), (y+.107, radius(j+1)*.92)], 12)
        for k in range(6):
            t = k*tau/6+tau/24
            beam((x+r*sin(t), y, z+r*cos(t)), (x+radius(j+1)*sin(t), y+.103, z+radius(j+1)*cos(t)),
                 .016, brass)
    turned(x, z, brass, [(1.985, .046), (2.057, .065), (2.093, .032)], 8)
    gem(x, 2.118, z, .061, "71eaff", 1.53)
    gothic.creeper(x+.104, .495, z+.251, .32)


def town_gate():
    """Three blocked bays and one paved walk-in tile, with both front corners free."""
    # The portal and its towers sit entirely behind the edge of the walk-in tile.
    step(0, -.505, 0, 1.643, .883, .122, umber)
    step(0, -.48, .117, 1.488, .783, .113, choose(ashlar))
    for side in (-1, 1):
        portal_bastion(1.105*side)
        for i in range(5):
            box(side*(.744+.012*i), .12+i*.136, -.47, .274-.021*i, .138, .614-.052*i,
                choose(gothic.ashlar), .037)
        for i in range(6):
            x = side*rand(.52, 1.38)
            with finish("Earth"):
                m.rubble(x, .004, rand(-.13, -.09), .062, rand(.073, .116), choose(m.moss))
    # A shallow stair inset in the dais leads to the portal's lower lip.
    for j in range(3):
        step(0, -.218+.071*j, 0, .912, .095, .218-.07*j, choose(ashlar))
    paving(0, .837)
    for side in (-1, 1):
        for j in range(6):
            x = side*(.432-.017*j)
            box(x, .003, .064+.156*j, .076, .056-.005*j, .153, choose(basalt), .029)

    # The plane leans back so the aperture stays open from the adventure camera.
    # Match the local radii in site_portal.gdshader and the light in SiteLighting.
    def ring(angle, extra=0, depth=0):
        return ((.635+extra)*cos(angle), 1.1+(.8+.94*extra)*sin(angle)+.342*depth,
                -.49-(.291+.342*extra)*sin(angle)+.94*depth)

    n = 32
    for i in range(n):
        a, b = i*tau/n, (i+1)*tau/n
        with finish("Portal"):
            face([(0, 1.1, -.49), ring(a), ring(b)], "56cdff")
        # Leave the moving plane registered to the shader. Splay the recessed
        # throat out to a rolled bronze lip that catches the upper light.
        t = (a+b)*.5
        crest = max(0, sin(t))**8
        lip = .114+.044*crest
        face([ring(a, -.009), ring(a, .017, lip), ring(b, .017, lip), ring(b, -.009)], shadow)
        stonework = choose(gothic.ashlar)
        width = (.173 if i%4 == 0 else .148)+.124*crest
        profile = [(0, -.079), (width-.012, -.079), (width, -.052),
                   (width, lip-.017), (width-.028, lip+.029), (.039, lip+.029), (0, lip)]
        left = [ring(a+.005, *p) for p in profile]
        right = [ring(b-.005, *p) for p in profile]
        for j in range(len(profile)):
            face([left[j-1], right[j-1], right[j], left[j]], stonework)
        face(left, umber)
        face(right[::-1], umber)
        with finish("Alloy"):
            rod(ring(a, .014, lip), ring(b, .014, lip), .019, "c4ae79" if sin(t)>.4 else "776344", 6)
            rod(ring(a, width-.031, lip+.032), ring(b, width-.031, lip+.032), .014, "5e6455", 5)
        if i%4 == 0 and i != 8:
            with finish("Alloy"):
                beam(ring(a+.008, .084, lip+.031), ring(b-.008, .084, lip+.031), .105, iron, .35)
            gem(*ring(t, .084, lip+.053), .029, "658fa7", 1.12)
        elif i not in (7, 8):
            with finish("Alloy"):
                face([ring(t, .044, lip+.035), ring(t+.038, .082, lip+.035),
                      ring(t, .117, lip+.035), ring(t-.038, .082, lip+.035)], "817455")
    # One projecting keystone straddles the joint at twelve o'clock.
    def key(depth, inset):
        return [ring(tau/4+t, r, depth) for t, r in (
            (-.079+inset, .016), (-.132+inset, .334), (.132-inset, .334), (.079-inset, .016))]
    rear, crown = key(.093, 0), key(.256, .019)
    face(crown, ivory)
    face(rear[::-1], umber)
    for i in range(4):
        face([rear[i-1], rear[i], crown[i], crown[i-1]], ashlar[i])
    with finish("Alloy"):
        beam(ring(tau/4, .061, .261), ring(tau/4, .288, .261), .069, iron, .47)
    gem(*ring(tau/4, .165, .281), .037, "89bbce")


def fault(x, z, width, height, lean):
    """Split rock in offset, dipping beds. Broad changes in plane break up the talus."""
    palette = ("766b60", "635b55", "514c51", "756c68", "575658", "82786a")
    angle = rand(0, tau)
    ledges = (0, rand(.21, .401), rand(.473, .684), rand(.791, .91), 1)
    for j, (a, b) in enumerate(zip(ledges, ledges[1:])):
        r = width*(1-a*.46)*rand(.859, 1.16)
        u = rand(-.051, .059)
        strip((x+lean*a+u, a*height*.911, z-.056*a), (x+lean*b, b*height, z-.056*b),
              choose(palette), [(0, r), (.729, r*.893), (1, rand(.551, .931)*r)],
              6, angle+j*.227, .204, .766)


def underpass():
    paving(0, .839, True)
    for i in range(9):
        x = (i-4)*.223
        h = rand(1.573, 2.154)-abs(x+.205)*.756
        fault(x, -.608, .33, h, rand(-.183, .175))
        fault(x, -.416, .257, h*.832, rand(-.181, .155))
    # A recessed descending vault. A second arch steps back into the shadow.
    box(0, .034, -.312, 1.28, 1.036, .258, "4b4746")
    box(0, .027, -.169, .926, .671, .076, "191722")
    rod((0, .686, -.226), (0, .686, -.132), .457, "191722", 18)
    for z, r, w, palette in ((-.154, .405, .088, basalt), (-.117, .492, .125, gothic.ashlar)):
        arch(0, .686, z, r, 17, palette, w)
        for s in (-1, 1):
            for j in range(6):
                box(s*r, .114*j, z, w, .115, w*1.206, choose(palette), .03)
    # Brass arrises on three steps descending into the shadow. The worn
    # leading edge breaks around the centre and ends in chipped stone lips.
    for i in range(3):
        y, z = .053+.014*i, -.083+.103*i
        for s in (-1, 1):
            box(s*.174, 0, z, .343, y, .125, choose(basalt), .029)
            beam((s*.284, y+.003, z+.046), (0, y+.002, z+.065), .018, brass)
            step(s*.361, z+.006, 0, .083, .136, y+rand(.006,.011), choose(ashlar))
    # Seat the flared keystone in the vault behind the projecting arch.
    # Its broad upper face must clear the centre visit tile as well.
    strip((0, 1.032, -.162), (0, 1.289, -.162), "927a62", [(0, .076), (1, .143)], 5)
    gem(0, 1.206, -.087, .073, "aa72d6")
    for s in (-1, 1):
        for j in range(5):
            z = -.197+.219*j
            for k in range(2):
                x = (.859+.228*k)*s
                h = rand(1.053, 1.394)-j*.166-.216*k
                fault(x, z, .217, h, rand(-.126, .132)*s)
        for i in range(22):
            x, z = rand(.653, 1.287)*s, rand(.242, .756)
            with finish("Earth"):
                m.rubble(x, .003, z, .139, rand(.084, .244), choose(m.moss))
            m.rubble(x, .032, z, .102, rand(.093, .347), choose(gothic.ashlar))
        # Rusted bracing, cages around warm lamps and trailing ivy on the retaining wall.
        beam((s*.608, .157, -.054), (s*.608, 1.173, -.071), .105, oak)
        beam((s*.617, .541, -.08), (s*.331, 1.155, -.118), .082, oak)
        for y in (.241, .537, .814, 1.094):
            box(s*.608, y, -.072, .129, .056, .166, iron)
        gothic.creeper(s*.641, 1.108, .014, .578)
        x, z = s*.645, .214
        votive(x, z, 0, .554, .091)
        for j in range(6):
            a = j*tau/6
            rod((x+.108*cos(a), .531, z+.108*sin(a)), (x+.076*cos(a), .769, z+.076*sin(a)),
                .013, iron, 4)
        turned(x, z, iron, [(.739, .127), (.789, .091), (.858, .023)], 6)


def narthex():
    """Project the sanctuary's gate beneath a ribbed copper porch."""
    step(0,.204,.009,1.128,.818,.128,"766e62")
    step(0,.201,.133,1.063,.797,.096,choose(ashlar))
    # Split, slightly subsided treads worn at the centre.
    for i in range(4):
        joint=rand(-.136,.19)
        for s in (-1,1):
            w=.391+.024*i-s*joint
            step(joint+s*w/2,.546+.102*i,0,w-.008,.119,.232-.051*i,choose(gothic.ashlar))
    for s in (-1,1):
        x=.39*s
        for j in range(2):
            z=.062+j*.402
            column(x,z,.205,.917,.093,choose(ashlar))
            step(x,z,.903,.273,.242,.067,choose(ashlar))
            # Dressed stones at the springing turn the vault into the aisle.
            for i in range(4):
                def point(t):
                    return x,.788+.102*sin(t),.262+.196*cos(t)
                beam(point(i*tau/8),point((i+1)*tau/8),.082,choose(gothic.ashlar))
        beam((x,.951,-.179),(x,.951,.542),.128,choose(gothic.ashlar))
        # Two canted facets and standing seams, with a projecting eaves flashing.
        with finish("Alloy"):
            for i in range(7):
                z=-.147+.106*i
                a,b,c=(0,1.322,z),(s*.352,1.029,z),(s*.539,.966,z)
                beam(a,b,.042,choose(copper),2.55)
                beam(b,c,.042,choose(copper),2.55)
                for u,v in ((a,b),(b,c)):
                    rod((u[0],u[1]+.022,z-.051),(v[0],v[1]+.022,z-.051),.012,bronzework,4)
        # Pale stone tympanum below the last bay, with a punched oculus.
        face([(0,1.311,.511),(0,.959,.511),(x,.959,.511)][::s],"b2a488")
        beam((x,.982,.531),(0,1.315,.531),.054,ivory)
        gothic.creeper(x,.915,.541,.313)
    rod((0,1.082,.514),(0,1.082,.548),.092,shadow,12)
    with finish("Glow"):
        rod((0,1.082,.547),(0,1.082,.55),.072,"ffd294",12)
    for i in range(3):
        a=i*tau/6
        beam((.077*cos(a),1.082+.077*sin(a),.557),
             (-.077*cos(a),1.082-.077*sin(a),.557),.015,brass)
    # Keep the grille at the face of the vault, visible beyond the copper ribs.
    gothic.pointed_gate(.242, .484, .443, honey)
    rod((0,1.331,-.173),(0,1.331,.576),.029,brass)


def sanctuary():
    gothic.precinct()
    step(0, -.49, 0, 2.533, .88, .101, umber)
    step(0, -.49, .097, 2.417, .799, .114, ivory)
    # Slate side apses flank a steep ribbed crossing with a single votive cupola.
    for x, r, h in [(0, .461, 1.272), (-.937, .363, .846), (.937, .363, .846)]:
        z = -.491
        scale = .424/r if x == 0 else 1
        turned(x, z, "a79478", [(.2, .838*r), (h, .838*r)], 12, .87*scale)
        for i in range(-2, 3):
            a = i*tau/12
            lancet(x+sin(a)*.821*r, .289, z+.785*r*scale*cos(a), .129, h-.407, "ffe0a2", a)
        for j in range(3):
            y = h-.12+j*.077
            turned(x, z, choose(gothic.ashlar), [(y, .93*r), (y+.063, .941*r)], 12, scale)
        turned(x, z, ivory, [(h-.081, r*.92), (h, r), (h+.082, r)], 12, scale)
        for s in (-1, 1):
            column(x+s*r*.702, -.245, .194, h-.023, .074)
        if x:
            spire(x,z,h+.079,.778,.756,.432,("484d53","505d69","626873","474951"))
            gothic.creeper(x+.241, h-.051, -.163, .467)
            gothic.creeper(x-.183, h-.014, -.194, .336)
            continue
        # Slate courses lap the preceding ring and ribs bridge the joints.
        for j in range(5):
            y=h+.078+j*.093
            for i in range(12):
                def roof_point(k, level, lap=0):
                    a=tau*(k+.5)/12
                    radius=.538-.072*(j+level)+lap
                    return x+radius*cos(a), y+level*.093, z+radius*.85*sin(a)
                face([roof_point(i,0,.014),roof_point(i,1),roof_point(i+1,1),roof_point(i+1,0,.014)],
                     choose(("394857","4c6066","57646e","414852")))
                if i%2 == 0:
                    rod(roof_point(i,0,.022),roof_point(i,1,.022),.019,"907d60",5)
        h+=.423
        r=.223
        profile = [(h+.091, r), (h+.131, .986*r), (h+.09+.49*r, .821*r),
                   (h+.09+.747*r, .534*r), (h+.09+.896*r, .163*r)]
        with finish("Alloy"):
            # Overlapping hammered panels, each with a dark return below
            # its lower edge. Oxidation follows seams downhill to the drum.
            metals = ("946b42","b0905a","886843","b08857","987545")
            for i in range(12):
                a,b = (i+.5)*tau/12,(i+1.5)*tau/12
                def sheet(t, y, rad, lap=0):
                    return x+cos(t)*(rad+lap), y, z+sin(t)*(rad+lap)*scale
                stain = i in (2, 5, 9)
                for j, (lo, hi) in enumerate(zip(profile,profile[1:])):
                    colour = metals[(i*3+j)%5]
                    if stain and j < 2:
                        colour = "6a765f" if j else "516256"
                    face([sheet(a,*lo,.014),sheet(a,*hi),sheet(b,*hi),sheet(b,*lo,.014)],colour)
                    face([sheet(a,*lo),sheet(a,*lo,.014),sheet(b,*lo,.014),sheet(b,*lo)],"523c29")
                if stain:
                    face([sheet(a,*profile[2],.019),sheet(a,*profile[-1],.008),
                          sheet(a+.125,*profile[2],.019)],"6b7659")
            turned(x,z,"735638",[(profile[-1][0]-.009,.168*r),
                                 (profile[-1][0],.164*r)],12,scale)
            for i in range(0, 12, 1 if x == 0 else 2):
                angle = (i+.5)*tau/12
                points = [(x+cos(angle)*a, y, z+sin(angle)*a*scale) for y, a in profile]
                for a, b in zip(points, points[1:]):
                    rod(a, b, .015, "d3aa65" if i%3 else "68816d", 4)
        y = profile[-1][0]
        turned(x, z, brass, [(y-.022, .095), (y+.065, .088), (y+.227, .008)], 8)
    for s in (-1, 1):
        x = .934*s
        step(x, .337, 0, .767, 1.089, .113, "b5a68d")
        for j in range(3):
            z = .08+.269*j
            column(1.207*s, z, .094, .693, .079)
            if j:
                # The arcade follows the length of the court between the three columns.
                for k in range(6):
                    def spring(a):
                        return 1.207*s, .52+.13*sin(a), z-.134+.134*cos(a)
                    beam(spring(k*tau/12), spring((k+1)*tau/12), .082, choose(ashlar))
        box(1.207*s, .681, .247, .198, .099, 1.017, ivory)
        for i in range(8):
            v = -.175+.125*i
            beam((1.207*s, .844, v), (1.207*s, .844, v+.132), .114, choose(copper), 2.094)
            beam((1.207*s, .69, v), (1.207*s, .819, v), .047, oak, 4)
        gothic.creeper(1.204*s, .839, .734, .551)
        votive(.697*s, .663, .113, .432)
        # Feathered juniper sprays show through the cloister arches.
        turned(x, .203, oak, [(.087, .069), (1.227, .013)], 6)
        with finish("Earth"):
            for i in range(39):
                a, t = i*2.4, i/39
                h = .217+t*.968
                r = rand(.147, .229)*(1-.745*t*t)
                u, v = cos(a)*r, sin(a)*r
                tip = (x+u, h+r*(t-.49)+.084, .203+v)
                root = (x, h, .203)
                mid = (x+.629*u, h+.16, .203+.629*v)
                for k in (-1, 1):
                    edge = (x+u*.591-k*v*.565, h+.033, .203+v*.591+k*u*.565)
                    tint = choose(("476042", "395d49", "6b8045", "526d48"))
                    face([root, edge, mid][::k], tint)
                    face([mid, edge, tip][::k], tint, 1.26)
    narthex()


def temple():
    paving(.454)
    foundation(0, -.483, 1.782, .868)
    for i in range(1, 3):
        step(0, -.469-i*.025, i*.076, 1.811-i*.112, .894-i*.086, .079, choose(ashlar))
    box(0, .218, -.605, 1.508, .658, .406, "92745e")
    for s in (-1, 1):
        for j in range(6):
            box(s*.748, .209+.109*j, -.464, .137, .111, .192 if j%2 else .143,
                choose(gothic.ashlar), .025)
    arc_door(.414, -.371, .533, .195)
    for i in range(6):
        x = .268+.057*i
        box(x, .219, -.315, .049, .482-.049*abs(i-2.5), .031, oak)
    for y in (.309, .55):
        box(.414, y, -.291, .339, .033, .022, iron)
    for i in range(5):
        x = -.742+.371*i
        column(x, -.163, .185, .883, .076)
        for j in range(6):
            t = j*tau/6
            rod((x+.073*cos(t), .291, -.163+.073*sin(t)),
                (x+.063*cos(t), .779, -.163+.063*sin(t)), .021, choose(ashlar), 5)
        if i:
            ogive(x-.185, -.147, .869, .185, gothic.ashlar)
        if i != 3:
            lancet(x, .289, -.374, .154, .507, honey)
    step(0, -.481, .876, 1.719, .792, .094, ivory)
    roof(0, -.481, 1.768, .806, .982, .523, ("89483a", "945240", "aa6546", "764238"))
    for s in (-1, 1):
        face([(.81*s, .959, -.481-.389*s), (.81*s, 1.504, -.481), (.81*s, .959, -.481+.389*s)], "ae805d")
    # A deep splayed rose set into the inclined pediment. The worn stone
    # surround carries a thin iron tracery over the eight panes.
    peak = (0, 1.462, -.294)
    face([(-.68, 1.005, -.054), (.68, 1.005, -.054), peak], "6c3426")
    beam((-.69, .994, -.054), (.69, .994, -.054), .042, ivory)
    for s in (-1, 1):
        corner = (s*.68, 1.005, -.054)
        face([corner, (0, 1.455, -.474), peak][::s], "944637")
        beam(corner, peak, .053, ivory)
    def rose(t, r, depth):
        return r*cos(t), 1.219+.883*r*sin(t)+depth*.469, -.164-.469*r*sin(t)+depth*.883
    for i in range(16):
        a,b=i*tau/16,(i+1)*tau/16
        beam(rose(a,.187,.055),rose(b,.187,.055),.057,choose(gothic.ashlar))
        beam(rose(a,.154,.029),rose(b,.154,.029),.025,"534337")
        with finish("Glow"):
            face([rose(a,0,.016),rose(a,.153,.016),rose(b,.153,.016)],"cf6d30" if i%2 else "efab49")
        rod(rose(a,.05,.052),rose(b,.05,.052),.009,brass,4)
        if i%2==0:
            rod(rose(a,.051,.041),rose(a,.146,.041),.011,iron,4)
            for sign in (-1,1):
                rod(rose(a,.05,.036),rose(a+sign*tau/16,.124,.036),.008,"6e4937",4)
    # A rear prayer turret rises through the terracotta courses.
    x, z = -.471, -.534
    turned(x, z, "baac8f", [(1.116, .224), (1.761, .221)], 8)
    for i in range(8):
        t = i*tau/8
        lancet(x+.207*sin(t), 1.403, z+.207*cos(t), .137, .319, "dfa55e", t)
        rod((x+.225*sin(t),1.427,z+.225*cos(t)),
            (x+.225*sin(t),1.696,z+.225*cos(t)),.012,iron,4)
    turned(x, z, ivory, [(1.704, .251), (1.782, .254)], 8)
    spire(x, z, 1.781, .565, .571, .496, ("935042", "ad6042", "7e4033"))
    gothic.creeper(-.74, .934, -.105, .61)
    gothic.creeper(.726, .954, -.102, .414)
    # A votive bowl on its own dais is visible from overhead.
    dais(-.47, .395, .407, ashlar)
    for i in range(15):
        t = i*tau/15
        with finish("Earth"):
            m.rubble(-.47+.388*cos(t), 0, .395+.395*sin(t), .083, .121, choose(m.moss))
    # A ribbed copper lantern with openwork over a banked flame.
    votive(-.47, .395, .146, .579, .134, "efa45d")
    for i in range(8):
        a = i*tau/8
        strip((-.47+.147*cos(a), .701, .395+.147*sin(a)),
              (-.47+.071*cos(a), 1.003, .395+.071*sin(a)),
              iron, [(0,.018),(.54,.024),(1,.013)], 5)
        with finish("Alloy"):
            for j in range(2):
                t = a+tau/8
                def panel(angle, f):
                    r = .181-.131*f
                    return -.47+r*cos(angle), .953+.117*f, .395+r*sin(angle)
                face([panel(a,j/2),panel(a,(j+1)/2),panel(t,(j+1)/2),panel(t,j/2)],
                     ("b89052","98814d","518078","765332")[(i+j)%4])
    turned(-.47, .395, brass, [(1.051,.055),(1.112,.032),(1.181,.005)],7)
    for s in (-1,1):
        for i in range(5):
            box(.414+s*.239,.132+i*.125,-.117,.084,.127,.148,choose(gothic.ashlar),.039)
        # Spring both ribs from the jamb, clear of the rider's approach.
        for z in (-.114,-.045):
            springs=[(.239,.621),(.219,.714),(.154,.796),(.066,.871),(0,.935)]
            for (u,y),(v,h) in zip(springs,springs[1:]):
                beam((.414+s*u,y,z),(.414+s*v,h,z),.059,choose(gothic.ashlar))
    for i in range(4):
        step(.414,-.072+i*.093,0,.487-.032*i,.109,.137-.034*i,choose(gothic.ashlar))


def dais(x, z, r, colors):
    turned(x, z, colors[0], [(0, r), (.136, r*.964)], 12)
    for i in range(12):
        a, b = i*tau/12, (i+.964)*tau/12
        beam((x+r*.89*cos(a), .118, z+r*.89*sin(a)), (x+r*.89*cos(b), .118, z+r*.89*sin(b)),
             .106, choose(colors))


def offerings():
    """An offering table with a raised stone lip and a shallow beaten bronze vessel."""
    for i in range(5):
        t = i*.154
        step(.41,.069+t,0,.771,.166,.223-.038*i,choose(basalt))
        for s in (-1,1):
            x=.41+.377*s
            step(x,.064+t,0,.098,.156,.289-.038*i,choose(basalt))
            with finish("Earth"):
                m.rubble(x,.033,.075+t,.079,.12,choose(("534435","5c4832","464039")))
    for x in (.189,.628):
        for z in (.099,.361):
            turned(x,z,"493934",[(.161,.096),(.288,.098),(.313,.063),(.424,.04),(.468,.078)],6)
            turned(x,z,brass,[(.392,.069),(.427,.073)],6)
    step(.409,.219,.446,.719,.476,.113,"593637")
    for s in (-1,1):
        x=.409+s*.296
        beam((x,.572,.018),(x,.572,.432),.042,iron)
        for z in (.042,.401):
            turned(x,z,brass,[(.567,.036),(.619,.023)],6)
    with finish("Alloy"):
        turned(.41,.233,bronzework,[(.552,.104),(.589,.131),(.617,.08),
                                   (.702,.195),(.732,.201),(.744,.181)],16)
        turned(.41,.233,"362628",[(.741,.177),(.747,.164)],16)
    # Each thumb-sized coal catches a sliver of reflected light from the brazier.
    for i in range(9):
        a=i*2.4
        x,z=.41+.092*cos(a),.233+.092*sin(a)
        stone(x,.734,z,.077,rand(.064,.12),choose(basalt),n=5)
        with finish("Glow"):
            stone(x-.026,.751,z+.016,.041,.067,choose(("bc421b","9b381a","ef6c20")),n=4)


def altar():
    foundation(0, -.488, 1.744, .829, dark=True)
    step(0, -.476, .121, 1.581, .724, .103, "674b43")
    step(.036, -.342, .219, 1.334, .459, .096, basalt[2])
    step(.036, -.342, .315, 1.218, .392, .267, "372f35")
    # Sealed niches beneath the bloodstone slab.
    for i in range(5):
        x = -.445+i*.24
        ogive(x, -.138, .527, .115, basalt)
        lancet(x, .337, -.132, .096, .137, "ce5228")
        for s in (-1, 1):
            box(x+s*.092, .296, -.128, .039, .129, .082, choose(basalt))
    step(.036, -.342, .517, 1.419, .548, .132, "463032")
    # Soot blows over the front edge from the brazier. The two buried
    # sections of the seal disappear into a ragged track of carbon.
    with finish("Earth"):
        for i in range(7):
            x, z = -.197+.036*i, -.088-.040*i
            w, y = (.14-.011*i), .651+.0003*i
            face([(x-w, y, z-.017), (x+.27*w, y, z+.019),
                  (x+w, y, z-.036), (x-.32*w, y, z-.08)], ("241f22","33282a","281d1c")[i%3])
    for i in range(16):
        if i in (5,6):
            continue
        a, b = i*tau/16, (i+1)*tau/16
        def seal(angle, radius, y):
            return .036+radius*cos(angle), y, -.342+radius*sin(angle)
        # Smoked lips to the cut, with discontinuous embers in the channel.
        for r in (.164,.219):
            beam(seal(a,r,.656), seal(b,r,.656), .026, "312127")
        for radius in (.188, .197):
            beam(seal(a,radius,.651),seal(b,radius,.651),.012,bronzework)
        if i%5 != 3:
            with finish("Glow"):
                beam(seal(a,.192,.656),seal(b,.192,.656),.014,
                     ("942f15","d46226","983a1c","7a331a")[i%4])
        if i%2 == 0:
            beam((.036, .654, -.342),seal(a,.23,.654), .014, bronzework)
    for s in (-1, 1):
        for j in range(3):
            x = .036+s*(.364+.121*j)
            beam((x, .653, -.096), (x, .653, -.582), .036, iron)
            for v in (-.116, -.542):
                turned(x, v, brass, [(.664, .032), (.693, .019)], 5)
        heights = (1.652, 1.039, .861) if s == 1 else (1.408, 1.191, .768)
        for j, height in enumerate(heights):
            x = s*(.669-.232*j)
            z = -.706+rand(-.039, .024)+.047*(j%2)
            a, b, tip = (x, .134, z), (x+.112*s, height*.681, z-.04), (x-.148*s, height, z+.114)
            strip(a, b, choose(basalt), [(0, .151), (.318, .152), (.73, .098), (1, .128)], 7, j, .137)
            strip(b, tip, "49383a", [(0, .129), (.437, .097), (.77, .05), (1, .013)], 7, j, .077)
            for t in (.544, .911):
                strip(a, b, iron, [(t-.079, .133), (t, .138), (t+.045, .129)], 7)
            strip(b, tip, iron, [(.27, .127), (.381, .119)], 7)
            with finish("Alloy"):
                strip(a, b, "a98353", [(.456, .137), (.483, .138)], 7)
            for i in range(6):
                m.rubble(x+rand(-.106, .106), .132, z+rand(-.09, .069),
                         .119, rand(.273, .593), choose(basalt))
        # Chains sag between the outer horns and forged rings at the altar corners.
        for i in range(12):
            t = i/11
            x = s*(.773-.091*t)
            y = heights[0]*.681*(1-t)+.652*t-.136*sin(t*tau/2)
            v = -.639+.536*t
            rod((x-.027, y+.034, v-.032), (x+.027, y-.034, v+.032), .019, iron, 5)
            rod((x+.027, y+.034, v-.032), (x-.027, y-.034, v+.032), .019, iron, 5)
    dais(-.486, .441, .39, basalt)
    turned(-.486, .441, iron, [(.161, .197), (.244, .166), (.321, .114),
                               (.438, .092), (.567, .215), (.615, .216)], 9)
    turned(-.486, .441, brass, [(.573, .221), (.605, .224)], 9)
    for i in range(11):
        a = i*2.4
        x, z = -.486+.116*cos(a), .441+.116*sin(a)
        stone(x, .575, z, .076, .122, choose(basalt), n=5)
        with finish("Glow"):
            strip((x, .607, z), (x+.058, rand(.747, .921), z-.035),
                  choose(("ea5324", "ff8a2c", "ffbc53")), [(0, .074), (.44, .047), (1, .004)], 5, a, .178)
    for i in range(13):
        a = tau*i/13
        x, z = -.486+.294*cos(a), .441+.294*sin(a)
        h = rand(.273, .474)
        turned(x, z, choose(basalt), [(.145, .062), (h-.029, .042), (h, .044)], 5)
        gem(x, h+.036, z, .023, ("bd622f","80522b","ce6a32")[i%3])
        with finish("Earth"):
            m.rubble(-.486+.383*cos(a), 0, .441+.381*sin(a), .079, .125, "66513d")
    offerings()


def armillary(x, y, z, radius, solar):
    """Meridian, inclined ecliptic and equatorial bands on a common spindle."""
    from site_prison import forging

    with finish("Alloy"):
        for j, normal in enumerate(((0, 0, 1), (.6, -.8, 0), (0, -.6, .8))):
            def orbit(t):
                u, v = radius*cos(t), radius*sin(t)
                dx, dy, dz = [(u, v, 0), (.729*u, .547*u, .91*v), (.733*u, .586*v, .44*v)][j]
                return x+dx, y+dy, z+dz
            bands = (brass, "56827c", "be9053") if solar else ("b69a69", "456762", "625142")
            forging([orbit(i*tau/24) for i in range(25)], normal,
                    (.038 if j == 0 else .028) if solar else (.029 if j == 0 else .02), bands[j], 5)
            if j == 1 and solar:
                for i in range(6):
                    a, b, c = orbit(i*tau/6)
                    turned(a, c, "b78d59", [(b-.055, .029), (b, .061), (b+.055, .029)], 6)
        if not solar:
            # Rub marks on the meridian, with a single gilded north pointer.
            for i in range(2, 11):
                a = i*tau/24
                rod((x+.86*radius*cos(a), y+.86*radius*sin(a), z),
                    (x+.99*radius*cos(a), y+.99*radius*sin(a), z), .011, "d3bc93", 4)
            strip((x+.48*radius, y+.77*radius, z), (x+.677*radius, y+1.09*radius, z),
                  gilt, [(0, .034), (.31, .06), (1, .003)], 6)
        rod((x-.53*radius, y-.85*radius, z), (x+.53*radius, y+.85*radius, z),
            .034 if solar else .023, brass if solar else iron)
    if solar:
        gem(x, y, z, .148, "ffca78", 1.24)
    else:
        turned(x, z, "394365", [(y-.139, .051), (y-.069, .124), (y, .143),
                                (y+.069, .124), (y+.139, .051)], 12)
        turned(x, z, "766349", [(y-.014, .147), (y+.014, .147)], 12)


def star_axis():
    # A raised meridian table rests on the same basalt terrace as the instrument.
    z = -.433
    step(0, z, 0, .926, .861, .119, umber)
    step(0, z, .118, .818, .759, .117, basalt[2])
    column(0, z, .215, .745, .158, "857873")
    for s in (-1, 1):
        beam((s*.301, .204, z), (s*.155, .603, z), .127, choose(basalt))
        with finish("Earth"):
            for i in range(6):
                stone(s*rand(.256, .359), .207, z+rand(-.276, .256), .069, .103,
                      choose(("535937", "636844", "696139")), n=5)
    turned(0, z, iron, [(.729, .22), (.799, .263), (.838, .198)], 12)
    armillary(0, 1.254, z, .445, True)
    # A forked yoke picks up both trunnions. Split the metal cap from
    # the bearing below with a band of graphite and two exposed bolts.
    for s in (-1, 1):
        a = (s*.137,.771,z)
        b = (s*.369,.889,z)
        c = (s*.407,1.254,z)
        with finish("Alloy"):
            beam(a,b,.105,"3a393b")
            beam(b,c,.081,"443d38")
            rod((s*.361,1.254,z),(s*.476,1.254,z),.046,iron,9)
            for y,paint in ((1.205,"87714f"),(1.267,"627565")):
                box(s*.414,y,z,.087,.047,.186,paint,.033)
            for v in (-.066,.066):
                turned(s*.414,z+v,brass,[(1.314,.019),(1.34,.016)],5)
            rod((s*.229,.773,z-.066),(s*.396,1.117,z-.041),.023,bronzework,6)
            rod((s*.419,1.254,z),(s*.464,1.254,z),.062,"473a37",10)
    for j in range(10):
        angle = j*tau/10
        x,u = .274*cos(angle), z+.244*sin(angle)
        box(x,.218,u,.128,.077,.102,choose(gothic.ashlar),.049)
    foundation(0,.405,.806,.966,True)
    for s in (-1,1):
        beam((s*.371,.167,-.237),(s*.371,.167,.828),.112,choose(basalt))
        beam((s*.371,.224,-.237),(s*.371,.224,.828),.022,brass)
        for j in range(5):
            x,v=s*.337,.067+.163*j
            stone(x,.087,v,.078,rand(.142,.217),choose(basalt))
        gothic.creeper(s*.291,.328,.724,.249)
    # A low, battered granite dial. Its cuts darken towards the gnomon.
    turned(0,.411,"716860",[(.07,.343),(.193,.361),(.239,.298),(.278,.343)],12)
    strip((0,.254,.411),(0,.312,.411),"8e8172",[(0,.348),(.74,.363),(1,.315)],16,rough=.048)
    for i in range(24):
        a=tau*i/24
        r=.29 if i%3 else .243
        beam((r*cos(a),.312,.411+r*sin(a)),(.319*cos(a),.312,.411+.319*sin(a)),
             .013,"3e3836")
    for i in range(8):
        a = tau*i/8
        r = .266 if i%2 == 0 else .173
        strip((0, .311, .411), (r*cos(a), .311, .411+r*sin(a)), "453931",
              [(0, .023), (1, .005)], 4,aspect=.43)
    # Cast gnomon points along the axis into the armillary.
    for s in (-1,1):
        face([(.028*s,.315,.492),(.028*s,.315,.22),(0,.588,.22)][::s],bronzework)
    beam((0,.329,.49),(0,.596,.214),.038,bronzework)
    beam((0,.298,.22),(0,.592,.22),.042,iron)


MODELS = {
    "monolith.two-way": partial(portal, 0),
    "monolith.entrance": partial(portal, 1),
    "monolith.exit": partial(portal, -1),
    "gate.subterranean": underpass,
    "town-gate": town_gate,
    "sanctuary": sanctuary,
    "buff.temple": temple,
    "sacrificial-altar": altar,
    "buff.magic-well": magic_well,
    "buff.mana-vortex": vortex,
    "buff.fountain-of-youth": partial(fountain, False),
    "buff.fountain-of-magic": partial(fountain, True),
    "training.star-axis": star_axis,
}
