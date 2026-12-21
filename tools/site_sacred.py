"""Original architecture for spell shrines, places of worship and magical travel."""
from functools import partial
from math import cos, sin, tau

from site_art import arch, bark, beam, box, brass, face, finish, iron, oak, rand, rng, rod, roof, stone, strip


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
    for j in range(6):
        z = .057 + .144*j
        w = width * (1 - j*.044)
        joint = w*(.45 if j%2 else .65)
        for start, end in [(0, joint), (joint, w)]:
            box(x + (start+end-w)/2, 0, z, end-start-.01, .047-.004*j, .139, choose(colors), .024)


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


def shrine(level):
    colors, jewel = [
        (("378099", "4f90ad", "386f8a"), "8eedf0"),
        (("2f5399", "466aab", "29497d"), "709fff"),
        (("684895", "4e387a", "875ca7"), "dc9efa")
    ][level-1]
    paving(.45)
    step(0, -.472, 0, 1.77, .897, .118, umber)
    step(0, -.492, .118, 1.68, .767, .102, choose(ashlar))
    step(.45, -.115, .085, .68, .19, .053, ivory)
    # Open gallery. A coloured lozenge hangs from each peak, one per spell level.
    spring = .86+.105*level
    box(0, .21, -.762, 1.507, spring-.21, .116, "3d3947")
    for i in range(4):
        x = -.741+i*.494
        column(x, -.217, .2, spring, .071)
        column(x, -.73, .2, spring, .074, choose(ashlar))
        if i:
            arch(x-.247, spring-.217, -.221, .224, 7, ashlar, .071)
    step(0, -.474, spring-.058, 1.702, .76, .115, ivory)
    for i in range(level):
        x = 1.716*((i+.5)/level-.5)
        h = .398+.047*level+(.064 if level == 3 and i == 1 else 0)
        spire(x, -.479, spring+.051, 1.706/level, .836, h, colors)
        rod((x, spring, -.47), (x, spring-.245, -.47), .016, brass)
        gem(x, spring-.32, -.47, .12, jewel)
        gem(x, spring+h+.172, -.479, .076, jewel)

    # An oversized open folio on an ivory lectern sits beside the path.
    step(-.48, .367, 0, .813, .863, .128, choose(ashlar))
    column(-.483, .357, .122, .489, .132)
    step(-.483, .357, .472, .654, .379, .077, umber)
    for s in (-1, 1):
        x = -.483 + s*.152
        box(x, .548, .361, .308, .041, .402, "672e29")
        for i in range(3):
            start = (-.483+s*.097*i, .583+.025*min(i, 2), .361)
            end = (start[0]+s*.097, .583+.025*min(i+1, 2)-.018*(i == 2), .361)
            beam(start, end, .041, "ffe9b7", 8.6)
        for j in range(4):
            rod((x-s*.101, .614, .251+j*.064), (x+s*.094, .652, .251+j*.064), .008, umber, 4)
        votive(-.48+s*.3, .683, .124, .217, .06)


def portal_frame(tint):
    """Moonstone bezel with a separately shaded aperture."""
    paving(0, .588, True)
    step(0, -.515, 0, .888, .856, .095, "433d50")
    step(0, -.508, .095, .816, .766, .093, "796979")
    step(0, -.066, 0, .612, .122, .06, basalt[2])

    def ring(t, extra=0, depth=0):
        # Shader coordinates are (x/.305, (y-.79)/.58).
        return ((.305+extra)*cos(t), .79+(.58+extra*.86)*sin(t)+depth*.5,
                -.49-(.302+extra*.42)*sin(t)+depth*.86)

    n = 28
    for i in range(n):
        a, b = i*tau/n, (i+1)*tau/n
        with finish("Portal"):
            face([(0, .79, -.49), ring(a), ring(b)], tint)
        # Individually bevelled voussoirs. Bronze binding and diamond cuts on the lip.
        bead = i%7 == 0
        c = brass if bead else choose(basalt)
        w = .138
        section = [(-.009, -.081), (w, -.081), (w, .066), (w-.028, .117), (.021, .112), (-.009, .062)]
        for j, p in enumerate(section):
            q = section[j-1]
            face([ring(a, *q), ring(b, *q), ring(b, *p), ring(a, *p)], c, 1.36 if j == 3 else 1)
        rod(ring(a, .002, .092), ring(b, .002, .092), .017, brass, 5)
        if i%2 == 0:
            gem(*ring((a+b)*.5, .065, .116), .032, "ca97ee", 1.21)


def portal_marks(direction, tint):
    # Broad gilt chevrons point into or out of the aperture. Two-way has both.
    for s in (-1, 1):
        d = direction or s
        y = .79 + (0 if direction else .162*s)
        for u in (-1, 1):
            v = y-.096*d
            with finish("Alloy"):
                beam((u*.162, v, -.455-.521*(v-.79)), (0, y+.093*d, -.455-.521*(y+.093*d-.79)),
                     .056, "fce3a2")
        if direction:
            break
    for s in (-1, 1):
        x = .312*s
        top = {0: .656, 1: .853, -1: .476}[direction]
        turned(x, -.301, "665d72", [(.126, .142), (.301, .144), (top, .068)], 5)
        turned(x, -.301, brass, [(top-.048, .09), (top+.016, .074)], 5)
        gem(x, top+.095, -.301, .083, tint)


def portal(direction):
    """Direction is +1 in, -1 out, 0 both."""
    tint = {0: "8659cd", 1: "aa49cb", -1: "b08be4"}[direction]
    portal_frame(tint)
    portal_marks(direction, tint)


def town_gate():
    paving(0, .472)
    step(0, -.51, 0, .895, .782, .119, umber)
    step(0, -.078, 0, .523, .146, .07, ivory)
    box(0, .117, -.494, .699, .907, .416, "776f6a")
    arc_door(0, -.243, .631, .232, "274874")
    for s in (-1, 1):
        for i in range(4):
            rod((0, .47, -.191), (.157*s*cos(i*.49), .47+.347*sin(i*.49), -.191), .012, brass, 5)
    gem(0, .463, -.152, .085, "6cc7ff")
    step(0, -.482, 1.013, .764, .541, .114, ivory)
    for j in range(5):
        box((j-2)*.138, 1.118, -.288, .083, .103, .125, choose(ashlar))
    for s in (-1, 1):
        x = s*.324
        for i in range(8):
            turned(x, -.459, choose(ashlar), [(.153*i, .134), (.153*i+.144, .134)], 8)
        turned(x, -.459, umber, [(1.19, .115), (1.267, .139), (1.327, .139)], 8)
        for i in range(3):
            y = .284+i*.357
            box(x, y, -.335, .054, .176, .027, shadow)
            with finish("Glow"):
                box(x, y+.032, -.318, .021, .123, .011, honey)
        spire(x, -.459, 1.346, .247, .344, .371, ("416b9a", "385985", "2f4464"))
    # A high stepped crown is visible over the connecting battlements.
    for i in range(5):
        x = (i-2)*.079
        turned(x, -.556, brass, [(1.122, .046), (1.345+.103*(i%2 == 0), .061)], 5)
    gem(0, 1.492, -.556, .065, "8fdafe")


def underpass():
    paving(0, .839, True)
    # Split, craggy outcrop with a dressed arched opening cut into the cliff.
    for i in range(10):
        x = (i-4.5)*.24
        h = rand(1.43, 1.81)-abs(x)*.62
        stone(x, 0, -.613, .25, h, choose(basalt), .895)
        stone(x, 0, -.473, .228, h*.89, choose(basalt), .83)
    box(0, 0, -.343, 1.32, .998, .359, "524c52")
    arc_door(0, -.194, .73, .451, "17141e")
    for i in range(5):
        box(0, 0, -.125+.022*i, .818-.07*i, .181-.032*i, .042, choose(basalt))
    # Descending tooth motif repeated in brass above the entry.
    for i in range(3):
        for s in (-1, 1):
            beam((s*.18, 1.02-.112*i, -.128), (0, .896-.112*i, -.128), .039, brass)
    for s in (-1, 1):
        for j in range(5):
            z = -.252+.231*j
            for k in range(2):
                x = (.797+.319*k)*s
                stone(x, 0, z, .227, rand(.94, 1.32)-j*.169-.171*k, choose(basalt), .886, 6)
        for j in range(7):
            stone(rand(.65, 1.289)*s, 0, rand(.358, .806), .092, rand(.127, .349), umber)
        votive(.621*s, .148, 0, .532)
    gem(0, 1.244, -.101, .087, "aa72d6")


def sanctuary():
    paving(0, .791)
    step(0, -.49, 0, 2.533, .88, .101, umber)
    step(0, -.49, .097, 2.417, .799, .114, ivory)
    # A ribbed beaten-gold cupola and matching side apses above the cloister.
    for x, r, h in [(0, .681, 1.116), (-.91, .383, .846), (.91, .383, .846)]:
        z = -.491
        scale = .428/r
        turned(x, z, "ab9378", [(.2, .838*r), (h, .838*r)], 12, .87*scale)
        turned(x, z, ivory, [(h-.081, r*.92), (h, r), (h+.082, r)], 12, scale)
        profile = [(h+.091, r), (h+.179, .986*r), (h+.09+.49*r, .821*r),
                   (h+.09+.747*r, .534*r), (h+.09+.896*r, .163*r)]
        with finish("Alloy"):
            turned(x, z, "d89b42", profile, 12, scale)
            for i in range(0, 12, 1 if x == 0 else 2):
                angle = (i+.5)*tau/12
                points = [(x+cos(angle)*a, y, z+sin(angle)*a*scale) for y, a in profile]
                for a, b in zip(points, points[1:]):
                    rod(a, b, .017, gilt, 4)
        y = profile[-1][0]
        turned(x, z, brass, [(y-.022, .095), (y+.065, .088), (y+.227, .008)], 8)
        for s in (-1, 1):
            column(x+s*r*.702, -.245, .194, h-.023, .074)
    arc_door(0, -.151, .657, .293)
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
        box(1.207*s, .772, .247, .21, .061, 1.047, copper[0])
        votive(.697*s, .663, .113, .432)
        # Clipped cypresses leave the centre of the court completely open.
        turned(x, .212, "305648", [(.097, .082), (.247, .172), (.718, .13), (1.189, .012)], 7)


def temple():
    paving(.454)
    for i in range(3):
        step(0, -.469-i*.025, i*.076, 1.811-i*.112, .894-i*.086, .079, choose(ashlar))
    box(0, .218, -.605, 1.508, .658, .406, "ad8361")
    arc_door(.414, -.371, .533, .195)
    for i in range(5):
        x = -.742+.371*i
        column(x, -.163, .185, .883, .076)
        if i != 3:
            box(x, .341, -.397, .09, .316, .04, shadow)
    step(0, -.481, .876, 1.719, .792, .094, ivory)
    roof(0, -.481, 1.768, .806, .982, .445, ("9e503d", "b76647", "cb7951"))
    for s in (-1, 1):
        face([(.81*s, .959, -.481-.389*s), (.81*s, 1.426, -.481), (.81*s, .959, -.481+.389*s)], "ae805d")
    # The rising sun has its own pediment above the portico.
    face([(-.68, .976, -.072), (.68, .976, -.072), (0, 1.434, -.462)], "6c3426")
    for s in (-1, 1):
        beam((s*.687, .947, -.071), (0, 1.441, -.459), .057, ivory)
    for i in range(11):
        a = i*tau/20
        rod((0, .988, -.065), (.4*cos(a), .987+.216*sin(a), -.066-.183*sin(a)), .021, brass, 5)
    # A votive bowl on its own dais is visible from overhead.
    dais(-.47, .395, .407, ashlar)
    votive(-.47, .395, .146, .579, .188)
    for i in range(6):
        a = i*tau/6
        gem(-.47+.112*cos(a), .799, .395+.112*sin(a), .055, "fb803e")


def dais(x, z, r, colors):
    turned(x, z, colors[0], [(0, r), (.136, r*.964)], 12)
    for i in range(12):
        a, b = i*tau/12, (i+.964)*tau/12
        beam((x+r*.89*cos(a), .118, z+r*.89*sin(a)), (x+r*.89*cos(b), .118, z+r*.89*sin(b)),
             .106, choose(colors))


def altar():
    paving(.393, dark=True)
    step(0, -.476, 0, 1.729, .884, .099, basalt[2])
    step(0, -.476, .09, 1.551, .707, .135, "794042")
    step(.089, -.339, .213, 1.26, .469, .284, basalt[0])
    step(.089, -.339, .485, 1.425, .562, .114, "451f2d")
    # A bloodstone slab between hooked basalt horns, edged in bronze.
    for s in (-1, 1):
        beam((.09+.62*s, .598, -.09), (.09+.62*s, .598, -.572), .041, brass)
        for j, height in enumerate([1.52, 1.203, .933]):
            x = s*(.693-.208*j)
            a, b, tip = (x, .206, -.675), (x+.092*s, height*.683, -.753), (x-.087*s, height, -.635)
            strip(a, b, choose(basalt), [(0, .138), (.732, .104), (1, .123)], 6)
            strip(b, tip, "382535", [(0, .12), (.48, .074), (1, .008)], 6)
            strip(b, tip, brass, [(.27, .114), (.381, .101)], 6)
        for i in range(5):
            x = .087+i*.124*s
            rod((x-.041*s, .593, -.091), (x, .595, -.462), .015, "ba4138", 5)
    dais(-.486, .441, .39, basalt)
    votive(-.486, .441, .161, .456, .171, "ff6234")
    for i in range(9):
        a = tau*i/9
        x, z = -.486+.294*cos(a), .441+.294*sin(a)
        turned(x, z, "572b35", [(.145, .074), (.291, .068), (.422, .019)], 5)
        gem(x, .414, z, .038, "ff7d46")


def pool(x, z, y, r, c, colors):
    turned(x, z, colors[0], [(y-.144, r*.71), (y-.083, r), (y-.031, r)], 14)
    for i in range(14):
        a, b = i*tau/14, (i+.983)*tau/14
        beam((x+.93*r*cos(a), y, z+.93*r*sin(a)), (x+.93*r*cos(b), y, z+.93*r*sin(b)),
             r*.193, choose(colors), 1.11)
    with finish("Alloy"):
        turned(x, z, c, [(y-.035, .896*r), (y-.006, .903*r)], 24)
        if c != "273857":
            # Broken bright arcs above the darker water, visible with all animation disabled.
            for i in range(20):
                if i%7 in (3, 5):
                    continue
                a, b = i*tau/20, (i+1)*tau/20
                for radius in (.53*r, .72*r):
                    rod((x+radius*cos(a), y-.003, z+radius*sin(a)),
                        (x+radius*cos(b), y-.003, z+radius*sin(b)), .009, c, 4)


def magic_well():
    paving(.446)
    # Stone cistern and an offset, open-sided copper roof over the winding drum.
    x, z = .363, -.45
    dais(x, z, .434, ashlar)
    turned(x, z, umber, [(.12, .366), (.436, .338)], 12)
    pool(x, z, .515, .426, "52e0da", ashlar)
    for s in (-1, 1):
        column(x+.401*s, -.588, .08, 1.031, .067)
    rod((-.119, .774, -.585), (.862, .774, -.585), .046, bark)
    rod((.204, .774, -.585), (.473, .774, -.585), .079, oak)
    for i in range(7):
        a = .247+i*.025
        rod((a, .774, -.585), (a+.016, .774, -.585), .093, "bc9564")
    rod((x, .774, -.49), (x, .498, -.49), .013, oak)
    spire(x, -.646, 1.018, 1.046, .535, .322, copper)
    # Runoff channels feed a second, lower basin to the left of the well.
    for s in (-1, 1):
        beam((.046, .429, -.391+.083*s), (-.603, .37, -.391+.083*s), .089, choose(ashlar))
    rod((.042, .422, -.391), (-.586, .378, -.391), .065, "4babc6")
    rod((-.586, .378, -.391), (-.586, .231, -.203), .042, "acede8")
    turned(-.495, .201, umber, [(0, .369), (.227, .34)], 12)
    pool(-.495, .201, .259, .395, "54c1c6", ashlar)
    for x in (-.715, -.28):
        votive(x, .713, 0, .247, .064)


def fountain_basins(colors, c, highlight):
    paving(.409)
    # Lower catch basin next to the visitor, higher fountain in the back row.
    x, z = -.472, .354
    dais(x, z, .409, colors)
    pool(x, z, .261, .432, c, colors)
    for k in range(4):
        beam((-.48, .321+k*.093, .01-k*.138), (-.48, .321+(k+1)*.093, -.128-k*.138), .08, highlight, 1.7)
    x, z = .226, -.48
    step(0, -.473, 0, 1.724, .891, .152, colors[0])
    step(-.051, -.473, .15, 1.529, .693, .273, colors[1])
    step(-.173, -.473, .422, 1.031, .42, .192, colors[0])
    box(-.281, .595, -.47, .864, .08, .257, c)
    for s in (-1, 1):
        box(-.308, .59, -.47+s*.16, .812, .142, .073, colors[2])
    pool(x, z, .723, .427, c, colors)
    column(x, z, .688, 1.075, .096, colors[1])
    pool(x, z, 1.139, .236, c, colors)
    return x, z


def fountain_crown(x, z, magic, highlight):
    if magic:
        gem(x, 1.418, z, .173, highlight, 1.87)
        for i in range(8):
            a = tau*i/8
            strip((x, 1.029, z), (x+.298*cos(a), 1.37, z+.298*sin(a)), brass,
                  [(0, .042), (.56, .075), (1, .008)], 5)
    else:
        turned(x, z, ivory, [(1.13, .098), (1.303, .077), (1.389, .106), (1.47, .017)], 8)


def fountain_jets(x, z, highlight):
    for i in range(8):
        a = tau*i/8
        def spray(t):
            r = .068+t*.309
            return x+r*cos(a), 1.169-.459*t+.911*t*(1-t), z+r*sin(a)
        with finish("Alloy"):
            for j in range(5):
                rod(spray(j/5), spray((j+1)/5), .019, highlight, 5)
        gem(*spray(.971), .035, highlight)


def fountain(magic):
    c, highlight = ("775aec", "d7aaff") if magic else ("329696", "abefe0")
    x, z = fountain_basins(basalt if magic else ashlar, c, highlight)
    fountain_crown(x, z, magic, highlight)
    fountain_jets(x, z, highlight)


def vortex():
    paving(.462, dark=True)
    step(0, -.48, 0, 1.709, .872, .164, basalt[2])
    for x, z, r in [(.369, -.47, .431), (-.49, .36, .418), (-.562, -.485, .339)]:
        dais(x, z, r, basalt)
        pool(x, z, .249, .97*r, "7146a1", basalt)
    # A broken spiral of lapis and gold flares above a black mirror.
    for i in range(66):
        def coil(f):
            t = f/66
            a = tau*t*2.7
            return (.084+(.156+.604*t)*cos(a), .286+1.241*t, -.466+(.083+.303*t)*sin(a))
        beam(coil(i), coil(i+.972), .088, brass if i%6 == 0 else choose(("573484", "5a3a9c", "8559bf")), 1.41)
        with finish("Glow"):
            a, b = coil(i), coil(i+.975)
            rod((a[0], a[1]+.052, a[2]), (b[0], b[1]+.052, b[2]), .016, "ce90f9", 5)
    gem(.084, .992, -.466, .199, "d599ff", 2.769)
    for i in range(12):
        a = tau*i/12
        gem(-.49+.321*cos(a), .277+.124*i/12, .36+.321*sin(a), .045, "ab83d9")


def star_axis():
    paving(.447)
    step(0, -.469, 0, 1.724, .859, .153, umber)
    step(0, -.469, .15, 1.531, .71, .141, basalt[2])
    # A meridian, an inclined ecliptic and a graduated equatorial ring.
    x, z = -.018, -.476
    column(x, z, .286, .649, .168)
    for s in (-1, 1):
        stars = [(.286, .199), (.503, .142), (.441, -.032), (.634, -.191), (.282, -.234)]
        for i, (u, v) in enumerate(stars):
            gem(x+s*u, .291, z+v, .034, gilt, 1.1)
            if i:
                a, b = stars[i-1]
                rod((x+s*a, .291, z+b), (x+s*u, .291, z+v), .009, brass, 4)
    for j in range(3):
        def orbit(t):
            u, v = cos(t), sin(t)
            dx, dy, dz = [(.647*u, .642*v, 0), (.542*u, .351*v, .392*v),
                          (.28*u, .456*u, .336*v)][j]
            return x+dx, 1.24+dy, z+dz
        for i in range(32):
            a, b = i*tau/32, (i+1)*tau/32
            rod(orbit(a), orbit(b), .036 if j == 0 else .024, brass if j != 2 else iron, 6)
            if j == 1 and i%4 == 0:
                gem(*orbit(a), .049, "96d2ec")
    rod((-.42, .618, z), (.394, 1.883, z), .041, brass)
    gem(x, 1.24, z, .192, "ffda82", 1.19)
    dais(-.46, .426, .42, ashlar)
    pool(-.46, .426, .239, .373, "273857", ashlar)
    for i in range(8):
        a = tau*i/8
        r = .264 if i%2 == 0 else .174
        strip((-.46, .25, .426), (-.46+r*cos(a), .252, .426+r*sin(a)), brass,
              [(0, .057), (1, .009)], 4)


MODELS = {
    **{f"shrine.{n}": partial(shrine, n) for n in range(1, 4)},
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
