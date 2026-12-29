"""Town screen additions in plot metres, +Z to the street.

At 2560×1440 the measured school, guild and service plots span 111–292
equivalent pixels. The guild and service allocations fit their 36k (110–160 px)
and 48k (above 160 px) intake caps. Spend the spare faces on projecting work and light-catching
silhouettes, with clear lanes down the middle for the original entrances.
"""
from math import cos, sin, tau

from site_architecture import STYLES, bone, drum, taper
from site_art import finish, m, slots


def _dial(x, y, z, radius, frame, enamel, rays, pierced=False):
    """Enamelled brass wheel on a solid wall or the end of a support beam."""
    def pt(i, r, h):
        a = i*tau/rays
        return x+r*radius*sin(a), y+r*radius*cos(a), z+h*radius

    m.strip(pt(0, 0, -.26), pt(0, 0, .13), frame,
            [(0, .83*radius), (.6, radius), (1, .95*radius)], rays*2)
    m.rod(pt(0, 0, .11), pt(0, 0, .16), radius*.836, enamel, rays*2)
    for i in range(rays):
        m.beam(pt(i, .71, .18), pt(i, .94, .18), radius*.106, frame)
        if pierced:
            m.beam(pt(i, .71, .18), pt(i+.5, .28, .18), radius*.081, frame)
            m.beam(pt(i+1, .71, .18), pt(i+.5, .28, .18), radius*.081, frame)
    m.rod(pt(0, 0, .13), pt(0, 0, .32), radius*.281, frame, 8)


def _lamp(x, z, y, r, light, metal):
    """Glass drop clasped by four bent ribs, including the metal socket."""
    m.strip((x, y, z), (x, y+1.23*r, z), metal,
            [(0, .93*r), (.36, .51*r), (.7, .66*r), (1, 1.06*r)], 8)
    with finish("Glow"):
        m.strip((x, y+r, z), (x, y+3.46*r, z), light,
                [(0, .71*r), (.68, .99*r), (1, .19*r)], 8)
    for j in range(4):
        a = (j+.5)*tau/4
        m.rod((x+.86*r*sin(a), y+r, z+.86*r*cos(a)),
              (x+1.2*r*sin(a), y+2.69*r, z+1.2*r*cos(a)), .129*r, metal, 5)
    taper((x, y+2.64*r, z), (x, y+3.99*r, z), r*1.28, .129*r, metal, 8)


def _guild(town, level, room):
    style = STYLES[town]
    if town == "necropolis":
        # A stopped clock on the parapet. Keep the bronze bell visible below.
        h = 3.32+2.321*(level-1)
        _dial(0, h+3.23, 2.45, 1.014, style.trim, "20373d", 12, True)
        for t in (1, 8):
            a = tau*t/12
            m.beam((0, h+3.23, 2.744), (.717*sin(a), h+3.23+.717*cos(a), 2.744), .107, bone)
        for s in (-1, 1):
            x = s*1.276
            m.box(x, h+3.16, 2.22, .42, .58, .48, style.foot)
            _lamp(x, 2.22, h+3.65, .221, style.light, m.iron)
            m.beam((x, h+3.25, 2.32), (s*.59, h+3.91, 2.41), .154, style.trim)
        if room > 2800:
            for s in (-1, 1):
                for i in range(7):
                    y = .23+i*.357
                    m.box(2.27*s, y, 2.873, .94, .338, .165, style.foot if i%2 else style.wall)
                _dial(2.27*s, 1.883, 2.893, .399, style.trim, "28333d", 8)
    elif town == "haven":
        # Two carved sun standards flank the gate. The top gallery stays open.
        for s in (-1, 1):
            x = s*1.054
            m.box(x, .12, 1.879, .412, 2.98, .616, style.foot)
            m.box(x, 2.874, 1.989, .51, .246, .689, style.trim)
            taper((x, 3.12, 2.02), (x, 3.856, 2.02), .27, .036, style.roof)
            _dial(x, 2.612, 2.214, .244, m.brass, "3e566b", 6)
            if room > 1000:
                for j in range(6):
                    m.box(x, .262+.328*j, 2.208, .344, .307, .126, style.wall)
                _lamp(x, 2.251, .746, .161, style.light, m.iron)
        if room > 1900:
            for i in range(-2, 3):
                a = i*tau/12
                x, z = 2.18*sin(a), 2.18*cos(a)
                m.beam((x*.74, 3.19, z*.74), (x, 3.48, z), .211, style.trim)
                _lamp(x, z, 3.419, .156, style.light, m.brass)
    elif town == "academy":
        # Pendulum weights under the observatory, on radial brass davits.
        y = 8.59+3.92*(level-1)
        for i in range(-1, 2):
            a = i*tau/8
            x, z = .36+2.152*sin(a), -.38+2.152*cos(a)
            m.beam((.36+1.49*sin(a), y, -.38+1.49*cos(a)), (x, y, z), .166, m.brass)
            m.rod((x, y, z), (x, y-1.42, z), .043, m.iron, 6)
            _dial(x, y-1.51, z, .359, m.brass, "365f73", 6)
        if room >= 1600:
            for s in (-1, 1):
                x = .36+1.074*s
                m.beam((x, y-.629, 1.21), (x, y+.127, 1.765), .216, style.wall)
                _lamp(x, 1.765, y, .23, style.light, m.brass)
        if room > 2500:
            for s in (-1, 1):
                for j in range(7):
                    x = 1.36*s
                    m.box(x, .45+j*.39, 1.61, .437, .361, .561, style.wall, .018)
                _dial(x, 2.718, 1.876, .37, m.brass, "344a57", 8, True)
    elif town == "sylvan":
        # Suspended balcony of forked boughs and curved rails between the eave lanterns.
        top = 4.24+3.04*(level-1)
        def walk(i, h, r):
            a = i*tau/20
            return r*sin(a), top+h, r*cos(a)
        for i in range(-4, 5):
            m.rod(walk(i, -.91, 1.32), walk(i, .04, 2.224), .104, m.bark, 6)
            m.beam(walk(i, -.132, 1.574), walk(i, -.011, 2.169), .145, m.oak)
            m.rod(walk(i, -.05, 2.194), walk(i, .84, 2.292), .068, m.post, 6)
            if i < 4:
                for h, r in ((0, 2.21), (.782, 2.286)):
                    m.rod(walk(i, h, r), walk(i+1, h, r), .083, m.oak, 6)
                for k in range(4):
                    a, b = i+k*.25, i+k*.25+.237
                    m.face([walk(a, .04, 1.73), walk(a, .04, 2.22),
                            walk(b, .04, 2.22), walk(b, .04, 1.73)], m.timber)
                if room > 2500:
                    for side in (-1, 1):
                        m.beam(walk(i+.5, .661, 2.253), walk(i+.5+.46*side, .017, 2.222), .076, m.timber)
        if room > 3000:
            for i in (-4, -2, 0, 2, 4):
                x, y, z = walk(i, .732, 2.285)
                _lamp(x, z, y, .134, style.light, m.brass)
    elif town == "inferno":
        # Canted horns projecting through red-hot copper collars on the furnace crown.
        for i in range(-2, 3):
            a = i*tau/10
            def pos(h, r):
                return -.19+r*sin(a), 2.34+4.01*level+h, -.337+.897*r*cos(a)
            m.strip(pos(-.39, 1.32), pos(.629, 1.869), m.iron,
                    [(0, .244), (.48, .191), (.8, .119), (1, .073)], 7)
            taper(pos(.599, 1.85), pos(1.47, 1.83), .128, .018, style.trim)
            with finish("Glow"):
                m.rod(pos(.104, 1.585), pos(.231, 1.65), .195, "f66021", 8)
            if room > 2000:
                x, y, z = pos(.243, 1.642)
                m.beam(pos(-.31, 1.229), pos(-.16, 2.023), .195, m.iron)
                _lamp(x+.382*sin(a), z+.323*cos(a), y-.459, .161, style.light, m.iron)
    elif town == "dungeon":
        # Needle chapels carry the violet choir glass in silver flying ribs.
        h = 5.32+3.49*(level-1)
        for s in (-1, 1):
            x = .184+s*.94
            for y in (h, h-h/(level+1)):
                m.beam((x*.74, y-1.027, .173), (x, y, .86), .166, style.trim)
                m.beam((x, y, .86), (x*.817, y, .167), .179, style.foot)
                _lamp(x, .86, y-.05, .194, style.light, style.trim)
        _spire_screen(.184, -.481, h, 1.035, 12, style)


def _spire_screen(x, z, y, radius, count, style):
    """Arcaded gallery. Triangular braces take the parapet back to the drum."""
    def pt(i, r, h):
        a = i*tau/count
        return x+r*radius*sin(a), y+h*radius, z+r*radius*cos(a)

    for i in range(count):
        m.beam(pt(i, .72, -.79), pt(i, 1, .05), .112*radius, style.foot)
        m.beam(pt(i, .71, .04), pt(i, 1, .04), .106*radius, style.wall)
        m.beam(pt(i, 1, .04), pt(i+1, 1, .04), .118*radius, style.trim)
        m.strip(pt(i, 1, 0), pt(i, 1, .71), style.trim,
                [(0, .091*radius), (.24, .061*radius), (.68, .047*radius), (1, .129*radius)], 7)
        taper(pt(i, 1, .7), pt(i, 1, 1.264), .129*radius, .012*radius, style.roof)
        for side in (-1, 1):
            m.rod(pt(i, 1, .46), pt(i+side*.5, .969, .784), .044*radius, style.wall, 6)
        with finish("Glow"):
            m.rod(pt(i, 1, .625), pt(i, 1, .696), .131*radius, style.light)


def _beacon(style, x, z, h, r, n, base=0):
    """Carved support for a pierced lantern. The roof follows the local building type."""
    # A forge has a heavy masonry base, while an elven bough forks out from
    # a slender trunk and the cave chapel stretches high into a needle.
    sill, eaves = {"vent": (.615, .814), "leaf": (.519, .636), "slate": (.469, .705),
                   "dome": (.558, .799), "reed": (.336, .637), "steeple": (.306, .623),
                   "needle": (.351, .546), "hide": (.439, .815)}[style.crown]
    def height(v):
        if v < .48:
            return v*sill/.48
        if v < .733:
            return sill+(eaves-sill)*(v-.48)/.253
        return eaves+(1-eaves)*(v-.733)/.267

    def pt(i, width, v):
        a = (i+.5)*tau/n
        return x+width*r*sin(a), base+h*height(v), z+width*r*cos(a)

    timber = style.crown in ("leaf", "hide", "reed")
    arris = m.oak if timber else style.trim
    metal = m.iron if style.crown in ("steeple", "vent", "needle") else m.brass
    profile = [(0, .959), (.067, .961), (.086, .777), (.101, .84), (.126, .836),
               (.15, .601), (.385, .502), (.416, .761), (.459, .769), (.486, .648)]
    m.strip(pt(0, 0, 0), pt(0, 0, 1), m.post if timber else style.wall,
            [(height(v), w*r) for v, w in profile], n*2)
    for lower, upper, width in ((.126, .147, .811), (.371, .412, .69), (.471, .489, .782),
                                (.686, .746, .816)):
        m.strip(pt(0, 0, lower), pt(0, 0, upper), metal,
                [(0, width*r), (.39, width*r*1.082), (.78, width*r), (1, width*r*.872)], n*2)
    with finish("Glow"):
        m.strip(pt(0, 0, .478), pt(0, 0, .706), style.light,
                [(0, .436*r), (.56, .536*r), (1, .309*r)], n)
    for i in range(n):
        m.strip(pt(i, .645, .142), pt(i, .547, .399), arris,
                [(0, .173*r), (.14, .173*r), (.21, .113*r), (.68, .101*r),
                 (.76, .124*r), (.867, .102*r), (1, .18*r)], 7)
        m.strip(pt(i, .684, .482), pt(i, .702, .704), metal,
                [(0, .148*r), (.15, .102*r), (.55, .077*r), (.78, .108*r), (1, .197*r)], 7)
        for side in (-1, 1):
            m.rod(pt(i, .681, .563), pt(i+.5*side, .668, .676), .068*r, metal, 6)
        m.rod(pt(i, .678, .688), pt(i, .998, .746), .118*r, arris)
        m.rod(pt(i, .556, .438), pt(i, .854, .438), .126*r, metal, 7)
    # Graduated slate, hide, leaf and copper courses with projecting drip edges.
    curve = {"leaf": (.936, .697, .46, .344, .228, .089),
             "needle": (.924, .618, .414, .302, .198, .076),
             "steeple": (.904, .756, .553, .337, .223, .072),
             "vent": (.961, .827, .617, .462, .577, .672),
             "reed": (.997, .736, .504, .397, .252, .111),
             "dome": (.952, .978, .879, .69, .438, .192),
             "hide": (.984, .811, .652, .39, .219, .179),
             "slate": (.978, .778, .593, .421, .249, .108)}[style.crown]
    for j, (u, v) in enumerate(zip(curve, curve[1:])):
        start = .733+j*.043
        m.strip(pt(0, 0, start), pt(0, 0, start+.046), style.roof,
                [(0, (u+.045)*r), (.189, (u+.06)*r), (1, v*r)], n*2)
        for i in range(n):
            m.rod(pt(i, u+.047, start), pt(i, v+.032, start+.048), .043*r,
                  arris if timber else metal, 5)
    if style.crown == "vent":
        with finish("Glow"):
            drum(x, z, base+h*height(.949), h*.027, .549*r, style.light, 12)
        for i in range(n):
            taper(pt(i, .624, .939), pt(i, .811, .999), .134*r, .016*r, metal)
    else:
        m.strip(pt(0, 0, .918), pt(0, 0, 1), metal,
                [(0, .086*r), (.39, .223*r), (.69, .154*r), (1, .021*r)], n)


def _lodge(town, level):
    style = STYLES[town]
    if town == "stronghold":
        # Drum shields and tusks mounted along the front of the dais, clear of the stair.
        for x in (-1.85, -.469, .469):
            for s in (-1, 1):
                m.rod((x+s*.312, .842, 1.96), (x-s*.376, 2.051, 1.96), .067, m.oak)
                taper((x-s*.376, 2.051, 1.96), (x-s*.479, 2.449, 1.96), .116, .017, bone)
            _dial(x, 1.54, 2.03, .426, m.brass, "763e27", 8, True)
    else:
        # Ivory crooks leaning over the flood stair.
        for s in (-1, 1):
            x = s*1.211
            m.strip((x, .11, 1.96), (x+s*.223, 2.228, 1.96), bone,
                    [(0, .234), (.225, .196), (.688, .13), (1, .089)])
            taper((x+s*.223, 2.181, 1.96), (x-s*.15, 2.878, 1.96), .107, .019, bone)
            _dial(x+s*.097, 1.267, 2.142, .293, m.brass, "2c574f", 8, True)
            m.beam((x+s*.13, 1.772, 1.886), (x+s*.13, 1.83, 2.276), .131, m.iron)
            _lamp(x+s*.13, 2.277, 1.806, .144, style.light, m.brass)
    if level >= 2:
        m.beam((-1.231, 2.829, 1.229), (1.231, 2.829, 1.229), .144, m.oak)
        for s in (-1, 1):
            taper((s*1.193, .067, 1.238), (s*1.193, 2.919, 1.229), .168, .083, m.oak)
        for i in (-1, 0, 1):
            m.beam((i*.643, 2.829, 1.229), (i*.643, 3.442, 2.038), .16, m.oak)
            _lamp(i*.643, 2.038, 3.371, .158, style.light, m.iron)


def _basins(town):
    if town == "inferno":
        # Cast-iron clips, copper pipes with collar joints and a broken grate over each pit.
        for x, z in ((-1.6, 0), (1.6, .6), (0, -1.8)):
            def pt(i, r, h):
                return x+r*sin(tau*i/12), h, z+r*cos(tau*i/12)
            for i in range(12):
                for h in (.245, .507):
                    m.rod(pt(i, 1.303, h), pt(i+1, 1.303, h), .057, m.iron, 8)
                    m.strip(pt(i, 1.298, h), pt(i+.2, 1.298, h), m.brass,
                            [(0, .076), (.4, .09), (.78, .09), (1, .076)], 8)
                m.strip(pt(i+.5, 1.185, .36), pt(i+.5, 1.282, .687), m.iron,
                        [(0, .087), (.7, .049), (.82, .084), (1, .071)], 8)
                m.rod(pt(i, 1.198, .698), pt(i, .806, .698), .046, m.iron, 8)
                m.rod(pt(i, .843, .701), pt(i+1, .843, .701), .035, m.brass, 7)
                if i%2 == 0:
                    m.rod(pt(i, .854, .7), pt(i, .236, .7), .039, m.iron)
            yield
    else:
        # Copper seed pods along each pool and a woven rail festooned between them.
        for x, z, r in ((-.88, -1.15, 1.25), (1.11, -.16, .997), (-1.09, 1.27, .885)):
            def pt(i, h):
                return x+.89*r*sin(i*tau/10), h, z+.89*r*cos(i*tau/10)
            for i in range(10):
                u, y, v = pt(i, .126)
                m.strip((u, y, v), pt(i, .435), m.oak,
                        [(0, .102), (.34, .116), (.59, .064), (.8, .056), (1, .087)], 8)
                _lamp(u, v, .374, .075 if i%2 else .046, "65e3b2", m.brass)
                for k in range(6):
                    def rope(j):
                        f = j/6
                        return pt(i+f, .233+.128*(2*f-1)**2)
                    m.rod(rope(k), rope(k+1), .024, m.timber, 6)
            yield


def _service(town, plot):
    style = STYLES[town]
    if plot == "stables":
        # Sloped timber rain hoods with brackets and brass stable insignia.
        for i in range(6):
            x = (i-2.5)*2.029
            for s in (-1, 1):
                u = x+s*.887
                m.beam((u, 2.269, 1.993), (u, 3.022, 2.876), .137, m.timber)
                m.beam((u, 3.462, 1.927), (u, 2.914, 3.243), .157, m.post)
                for h in (.292, 1.343, 2.189):
                    m.box(u, h, 2.067, .198, .117, .091, m.iron)
                    m.rod((u, h+.062, 2.102), (u, h+.062, 2.139), .045, m.brass, 6)
            for j in range(4):
                for k in range(6):
                    u = x+(k-2.5)*.331
                    v, y = 2.161+.263*j, 3.439-.1095*j
                    m.beam((u, y, v), (u, y-.119, v+.287), .329, m.oak if j%2 else m.timber, .189)
            m.box(x, 2.791, 3.163, 2.012, .194, .217, m.post)
            _dial(x, 2.84, 3.29, .287, m.brass, "513528", 7, True)
            for s in (-1, 1):
                _lamp(x+s*.887, 3.154, 2.911, .127, style.light, m.iron)
            yield
        for s in (-1, 1):
            _beacon(style, 6.473*s, 2.137, 3.583, .336, 6)
            yield
    elif plot == "shell-wall":
        for x in (-7.92, -4.64, -1.35, 5.29, 8.44):
            _dial(x, .873, 1.576, .467, m.brass, "245455", 11, True)
            m.box(x, 0, 1.273, .593, .742, .594, style.foot)
            for s in (-1, 1):
                u = x+s*.677
                m.strip((u, 0, 1.454), (u, 1.071, 1.454), style.wall,
                        [(0, .241), (.27, .22), (.34, .261), (.81, .168), (1, .268)])
                _lamp(u, 1.454, 1.046, .163, style.light, m.brass)
                taper((u, .977, 1.454), (u+s*.535, 1.818, 1.454), .187, .043, bone)
                m.beam((x+s*.284, .641, 1.318), (u, .436, 1.454), .141, style.trim)
            yield
        for x in (-9.576, 10.035):
            _beacon(style, x, 1.19, 3.823, .39, 6)
            yield
    elif plot == "hall-of-records":
        for s in (-1, 1):
            _dial(s*1.85, 4.119, 1.797, .338, m.brass, "245676", 9, True)
            for i in range(3):
                x = s*(1.398+i*.469)
                for j in range(5):
                    y = 1.029+j*.518
                    for side in (-1, 1):
                        m.beam((x-side*.174, y, 1.542), (x+side*.174, y+.487, 1.542), .045, m.brass)
                    m.rod((x, y+.246, 1.507), (x, y+.246, 1.599), .051, m.iron)
            _beacon(style, s*2.731, 1.946, 4.771, .37, 8)
            yield
    elif plot == "undead-transformer":
        for s in (-1, 1):
            x = 1.826*s
            _beacon(style, x, 1.973, 4.962, .414, 10, .535)
            for j in range(3):
                m.beam((x, 1.081+j*1.086, 1.946), (x, 1.499+j*1.086, 1.332), .165, style.foot)
            _dial(x, 2.458, 2.277, .412, style.trim, "28333d", 9, True)
            yield
        _spire_screen(0, 0, .762, 1.362, 12, style)
        yield


# Distance from centre, setback, maximum rise and width of each flanking feature.
# These follow the individual plot entrances, keeping access and the central silhouette clear.
_GROWTH = {
    "academy": ((1.914, .891, 3.527, .358), (1.581, 1.471, 2.834, .413)),
    "haven": ((2.024, 1.576, 2.538, .437), (1.281, 1.667, 4.748, .409)),
    "necropolis": ((1.566, 1.814, 2.412, .397), (1.402, 1.968, 3.672, .481)),
    "dungeon": ((1.716, 1.547, 2.556, .371), (1.154, 2.941, 2.638, .329)),
    "inferno": (None, (1.871, 1.62, 4.031, .538)),
    "stronghold": ((1.627, 1.957, 2.137, .361), (2.326, 1.717, 3.594, .431)),
    "sylvan": ((1.311, 1.841, 2.721, .392), (1.867, 1.931, 3.011, .371)),
    "swamp-bestiary": (None, (1.579, 1.742, 3.551, .481)),
}


def _precinct(town, plot):
    style = STYLES[town]
    if plot.startswith("growth-"):
        plan = _GROWTH[town][int(plot[-1])-1]
        if plan is None:
            yield from _basins(town)
            return
        x, z, h, r = plan
        visitor = style
    else:
        visitor = STYLES[plot[7:]]
        x, z, h, r = 1.439, 1.451, 3.746, .431
    # In a school the guest architect builds the lanterns but the host lays the approach.
    for s in (-1, 1):
        _beacon(visitor, x*s, z, h, r, 9)
        for j in range(3):
            m.box(x*s, j*.081, z, r*(2.18-.208*j), .091, r*(2.15-.208*j), style.foot)
        yield
    for s in (-1, 1):
        m.box(x*s, h*.216, z+.526*r, .467*r, h*.08, .459*r, style.foot)
        _dial(x*s, h*.26, z+.733*r, .629*r, m.brass, style.roof, 8, True)
        for t in (-1, 1):
            u = s*x+t*r*.71
            m.beam((u, h*.206, z), (u, h*.36, z+.59*r), r*.263, style.trim)
            _lamp(u, z+.59*r, h*.338, .256*r, style.light, m.iron)
        yield
    if town == "dungeon" and plot == "school-academy":
        _spire_screen(0, 0, 4.52, 1.52, 16, visitor)
        yield
    for s in (-1, 1):
        # A lower pair of corner posts defining the far side of the court.
        _beacon(style, 1.657*s, -1.364, h*.818, .369, 6)
        yield


def _towers(town, plot, level, room):
    style = STYLES[town]
    if plot == "mage-guild":
        _guild(town, level, room)
    else:
        _lodge(town, level)
    yield
    # Corner turrets, hanging domes, treetop lights and exhausts. Each steps up at a
    # different rate to preserve the asymmetry and the dominant central tower.
    if town == "haven":
        front = [(s*1.623, 1.335, 0, 4.712+level*1.35, .547) for s in (-1, 1)]
        back = [(s*1.767, -.928, 0, 5.188+level*.913, .412) for s in (-1, 1)]
    elif town == "sylvan":
        front = [(-1.912, 1.091, 0, 4.531+level*.882, .522),
                 (1.674, 1.342, 0, 3.811+level*.711, .481)]
        back = [(s*1.88, -.711, 0, 5.374+level*1.441, .516) for s in (-1, 1)]
    elif town == "academy":
        front = [(s*1.414, 1.511, 4.265, 3.074+level*.823, .539) for s in (-1, 1)]
        back = [(s*2.186, .851, 0, 4.794, .403) for s in (-1, 1)]
    elif town == "necropolis":
        front = [(s*2.429, 2.375, 0, 6.318+level*1.372, .523) for s in (-1, 1)]
        back = [(s*2.561, -.888, 0, 7.353+level*1.773, .411) for s in (-1, 1)]
    elif town == "dungeon":
        front = [(-1.271, .727, 0, 4.483+level*1.631, .373),
                 (1.294, .719, 0, 4.47+level*2.191, .432)]
        back = [(s*1.026, -1.023, 0, 5.523+level*2.561, .386) for s in (-1, 1)]
    elif town == "inferno":
        front = [(s*1.523, 1.396, 0, 3.61+(1.383+.38*s)*level, .548) for s in (-1, 1)]
        back = [(s*1.721, -.923, 0, 4.623+(1.881-.539*s)*level, .506) for s in (-1, 1)]
    elif town == "stronghold":
        front = [(-2.51, 1.873, 0, 3.441+level*.673, .364), (1.276, 1.908, 0, 3.741+level*.373, .37)]
        back = [(s*2.418, -.672, 0, 4.617+.542*level, .434) for s in (-1, 1)]
    else:
        front = [(s*1.829, 1.548, 0, 3.114+.964*level, .54) for s in (-1, 1)]
        back = [(s*2.162, -.683, 0, 3.587+1.339*level, .467) for s in (-1, 1)]
    for x, z, base, height, radius in front:
        _beacon(style, x, z, height, radius, 10, base)
        yield
    for x, z, base, height, radius in back:
        _beacon(style, x, z, height, radius, 7, base)
        yield


def draw(town, plot, level, room):
    if plot in ("mage-guild", "war-lodge"):
        parts = _towers(town, plot, level, room)
    elif plot.startswith(("school-", "growth-")):
        parts = _precinct(town, plot)
    else:
        parts = _service(town, plot)
    start = len(m.faces)
    for _ in parts:
        count = sum(len(p)-2 for p, *_ in m.faces[start:])
        if count > room:
            for index in range(start, len(m.faces)):
                slots.pop(index, None)
            del m.faces[start:]
            return
        room -= count
        start = len(m.faces)
