"""Passage, information and key sites. Fixed colours belong to the lock or lens."""
from functools import partial
from math import cos, sin, tau

from site_art import finish, m


# Related key bows and lens cuts use the same polygon, in addition to colour.
families = {
    "red": ("dd3931", 3),
    "green": ("3ab653", 6),
    "blue": ("4277ef", 4),
    "black": ("262433", 10),
}
amber, ivory, ink = "e78b38", "e9cfa1", "28232d"
gold, bronze, silver = "f5ca6d", "936839", "b6c4cd"


def disc(x, y, z, r, depth, pigment, n=12):
    m.rod((x, y, z), (x, y, z+depth), r, pigment, n)


def cobbles(x, z, width, depth):
    for i in range(7):
        for j in range(6):
            u = x+width*((i+.5)/7-.5)
            v = z+depth*((j+.5)/6-.5)
            m.box(u, 0, v, width*.14, m.rand(.035, .063), depth*.163, m.pick(m.granite), .024)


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


def tent(pigment, n):
    """Scalloped pavilion. Two front panels drawn aside towards the visitor."""
    x, z = -.047, -.5
    cobbles(x, z, 1.703, .842)
    cobbles(-.492, .46, .773, .855)
    m.rod((x, .011, z), (x, 1.467, z), .068, m.bark)
    # The centre pole stands at the ridge of a broad oval plan.
    def at(i, y, scale):
        a = i*tau/20
        return (x+.829*scale*sin(a), y, z+.398*scale*cos(a))
    for i in range(20):
        a, b = at(i, .734, 1), at(i+1, .734, 1)
        # A change in the slope draws the silk taut at the peak.
        for lo, hi, r1, r2 in ((.734, .926, 1, .588), (.926, 1.297, .588, .142)):
            m.face([at(i, lo, r1), at(i+1, lo, r1), at(i+1, hi, r2), at(i, hi, r2)],
                   pigment if i % 5 else ivory, m.rand(.88, 1.17))
            m.rod(at(i, lo, r1), at(i, hi, r2), .012, m.oak, 4)
        m.face([a, at(i+.5, .574, 1.042), b], ivory if i % 2 else pigment)
        m.rod(a, b, .021, gold, 5)
        if i not in (0, 1, 19):
            m.face([at(i, .038, .941), at(i+1, .038, .941), at(i+1, .733, .921), at(i, .733, .921)],
                   pigment if i % 4 else ivory, m.rand(.74, 1))
        if i % 4 == 0:
            m.rod(at(i, .037, .913), at(i, .746, .914), .029, m.bark, 6)
    for a, b in ((19, 20.25), (22, 20.73)):
        drape = [at(a, .044, .987), at(a+.206, .293, 1.014), at(b, .725, .958), at(a, .725, .953)]
        m.face(drape if a < b else drape[::-1], pigment, 1.07)
        m.rod(drape[1], drape[2], .018, ivory)
    m.strip((x, 1.269, z), (x, 1.393, z), m.brass, [(0, .155), (.38, .132), (1, .05)], 10, aspect=.61)
    jewel(x, z, 1.393, .097, pigment, n)
    m.box(.163, .049, -.277, .714, .604, .038, ink)
    # Framed key on a rich enamel panel next to the open door.
    for s in (-1, 1):
        m.rod((-.482+s*.246, .028, .424), (-.482+s*.246, .971, .424), .041, m.wood)
        m.box(-.482+s*.25, .812, .433, .121, .062, .119, m.brass)
    m.box(-.482, .238, .432, .47, .633, .087, m.bark)
    m.box(-.482, .266, .486, .428, .563, .053, pigment)
    m.box(-.482, .864, .424, .68, .067, .163, m.oak)
    with finish("Alloy"):
        key(-.482, .677, .539, .104, n)
    for s in (-1, 1):
        m.barrel(-.486+s*.182, .16, .136)


def eye_inlay(x, y, z, radius, tilt, pigment, n):
    """A fitted iris in a pointed brass bezel, either on the paving or set in glass."""
    def point(a, b, d):
        return (x+a*radius, y+radius*(b*cos(tilt)+d*sin(tilt)), z+radius*(d*cos(tilt)-b*sin(tilt)))
    # Taper the white into the two corners. The pupil and facet count
    # stay the same between a viewing window and its remote eyes.
    def corner(i, side, height):
        t = i/8-1
        return point(t, side*.528*(1-abs(t)**1.43), height)
    for i in range(16):
        a, b = corner(i, 1, 0), corner(i+1, 1, 0)
        c, d = corner(i+1, -1, 0), corner(i, -1, 0)
        m.face([a, c, b] if i == 0 else [a, d, b] if i == 15 else [a, d, c, b], ivory)
        for s in (-1, 1):
            m.rod(corner(i, s, .022), corner(i+1, s, .022), .048*radius, m.brass, 6)
    for offset, r, c, sides in ((.005, .461, ink, 16), (.031, .429, pigment, 16),
                                 (.062, .301, gold, n), (.091, .218, ink, 12)):
        m.rod(point(0, 0, offset), point(0, 0, offset+.032), radius*r, c, sides)
    with finish("Glow"):
        m.rod(point(-.081, .071, .122), point(-.081, .071, .142), radius*.079, "effdff", 8)


def eye_plinth(pigment):
    """Stonework and enamel bed, with the socket just above the paving."""
    m.rod((0, .002, 0), (0, .039, 0), .446, ink, 24)
    m.rod((0, .039, 0), (0, .046, 0), .368, pigment, 24)
    for i in range(24):
        t = i*tau/24
        u, v = cos(t), sin(t)
        r = .437 if i % 2 else .461
        m.rod((u*.356, .042, v*.356), (u*r, .041, v*r), .036, gold if i % 3 == 0 else m.pick(m.limestone), 5)
    return 0, .053, 0, .339, tau/4


def window_cradle(pigment, n):
    """The raised socket has the same insert interface as the walkable plinth."""
    cobbles(0, -.512, 1.788, .846)
    cobbles(-.51, .459, .829, .853)
    for i in range(3):
        m.box(0, .054+.089*i, -.492, 1.652-.116*i, .093, .613-.064*i, m.pick(m.limestone))
    for s in (-1, 1):
        x = .673*s
        m.strip((x, .089, -.51), (x, 1.027, -.51), m.pick(m.limestone),
                [(0, .216), (.211, .241), (.31, .155), (.752, .146), (.878, .192), (1, .157)], 8)
        for y in (.364, .874, .993):
            m.rod((x, y, -.51), (x, y+.059, -.51), .189, m.brass)
        jewel(x, -.51, 1.047, .117, pigment, n)
        disc(x, .737, -.39, .123, .054, ink)
        disc(x, .737, -.349, .091, .042, pigment, n)
    x, y, z, tilt = 0, .929, -.509, .429
    def point(t, r, d):
        return (r*cos(t), y+r*sin(t)*cos(tilt)+d*sin(tilt), z-r*sin(t)*sin(tilt)+d*cos(tilt))
    for i in range(24):
        a, b = i*tau/24, (i+1)*tau/24
        m.rod(point(a, .647, 0), point(b, .647, 0), .078, m.pick(m.limestone), 8)
        m.rod(point(a, .557, .041), point(b, .557, .041), .038, m.brass, 6)
        if i % 3 == 0:
            m.rod(point(a, .551, .071), point(a, .702, .071), .043, m.brass, 6)
    m.rod(point(0, 0, -.046), point(0, 0, .027), .596, pigment, 24)
    m.rod(point(0, 0, .026), point(0, 0, .039), .459, ink, 24)
    return x, y+.048*sin(tilt), z+.048*cos(tilt), .457, tilt


def instrument_table(pigment, n):
    m.table(-.53, .484, .614, .481, .384)
    m.box(-.53, .426, .484, .506, .014, .386, ivory)
    for s in (-1, 1):
        m.rod((-.53+s*.241, .465, .262), (-.53+s*.241, .465, .693), .052, ivory)
    for i in range(6):
        t = tau*i/6
        m.rod((-.53, .447, .484), (-.53+.142*cos(t), .447, .484+.142*sin(t)), .009, ink, 4)
    jewel(-.53, .484, .452, .063, pigment, n)


def eye(pigment, n):
    eye_inlay(*eye_plinth(pigment), pigment, n)


def window(pigment, n):
    eye_inlay(*window_cradle(pigment, n), pigment, n)
    instrument_table(pigment, n)


def badge(x, y, z, pigment, n, quest):
    """Enamel around a lock, or a wax seal over a folded quest writ."""
    with finish("Alloy"):
        disc(x, y, z, .114, .039, gold, 8)
    disc(x, y, z+.038, .095, .024, pigment, 12)
    if quest:
        m.box(x, y-.052, z+.065, .073, .116, .013, ivory)
        disc(x, y-.029, z+.067, .036, .019, "922d26")
    else:
        disc(x, y+.029, z+.061, .043, .012, ivory, n)
        m.box(x, y-.062, z+.069, .026, .089, .017, ivory)


def gate_jamb(x, pigment):
    for i in range(6):
        m.box(x, .149+.128*i, 0, .207, .128, .319, m.pick(m.limestone), .019)
    for y in (.183, .786, .907):
        m.box(x, y, 0, .256, .057, .383, m.brass)
    m.box(x, .277, .162, .153, .479, .035, pigment)
    m.box(x, .277, -.162, .153, .479, .035, pigment)
    m.strip((x, .965, 0), (x, 1.238, 0), pigment,
            [(0, .181), (.17, .181), (.81, .066), (1, .017)], 4, tau/8, aspect=1.478)
    for z in (-.194, .194):
        m.rod((x, .951, z), (x, 1.121, z), .024, m.brass, 6)
    return x, .612, .171


def pike_post(x, pigment):
    m.rod((x, .076, -.016), (x, .772, -.016), .091, m.wood, 7)
    for y in (.191, .376, .678):
        m.rod((x, y, -.016), (x, y+.053, -.016), .108, m.iron, 8)
    for i in (-1, 1):
        z = i*.144
        m.rod((x, .069, z), (x, .699, z), .033, m.oak, 6)
        m.strip((x, .672, z), (x, .991, z), silver,
                [(0, .029), (.316, .076), (1, .006)], 4)
    m.strip((x, .235, .165), (x, .695, .165), pigment,
            [(0, .041), (.33, .139), (.939, .139), (1, .086)], 8, aspect=.246)
    return x, .496, .193


def post(pigment, n, gate, quest=False):
    """A permanent pair of dressed jambs or portable timber and split pikes.

    The clear lane through both pairs survives a hero stopping on the tile.
    """
    for s in (-1, 1):
        x = .35*s
        for i in range(3):
            m.box(x, i*.052, 0, .248-.014*i, .058, .558-.061*i, m.pick(m.granite), .018)
        socket = gate_jamb(x, pigment) if gate else pike_post(x, pigment)
        badge(*socket, pigment, n, quest)
        if not gate:
            jewel(x, -.017, .733, .109, pigment, n)
    # A flush sill, with colour visible between the posts from either side.
    for j in (-1, 1):
        for i in range(6):
            m.box((i-2.5)*.069, .004, .149*j, .064, .035, .124, pigment if i % 2 else ivory)


def verge():
    """Keep the mulch and support stones on the blocked side of BV."""
    for i in range(5):
        m.box(.104+i*.183, 0, m.rand(-.05, .05), .161, .034, m.rand(.27, .38), m.pick(m.granite), .046)
    for i in range(57):
        x, z = m.rand(-.846, -.152), m.rand(-.351, .356)
        m.rubble(x, .004, z, m.rand(.029, .089), m.rand(.042, .098), m.pick(m.granite+m.moss))
    for i in range(12):
        x, z = m.rand(-.804, -.223), m.rand(-.328, .319)
        for j in range(5):
            u, v = m.rand(-.066, .066), m.rand(-.056, .056)
            m.face([(x-.018, .013, z), (x+.018, .011, z),
                    (x+u, m.rand(.084, .193), z+v)], m.pick(m.moss))


def sign():
    verge()
    # Roofed notice board with a folded parchment, wax seal and a shaded lamp.
    for s in (-1, 1):
        x = -.5+s*.299
        m.box(x, .009, -.038, .145, .195, .174, m.pick(m.granite), .046)
        m.box(x, .132, -.038, .091, .765, .104, m.wood)
        m.beam((x, .177, .283), (x, .471, -.038), .062, m.bark)
        for y in (.22, .774):
            m.box(x, y, -.038, .115, .052, .141, m.iron)
    for j in range(4):
        m.box(-.5, .316+j*.132, -.016, .761, .129, .059, m.pick((m.oak, m.timber, m.wood)))
    m.box(-.5, .851, -.036, .827, .082, .133, m.bark)
    m.roof(-.5, -.029, .886, .393, .94, .139, m.tile)
    m.box(-.568, .354, .029, .412, .446, .018, ivory)
    for y in (.349, .802):
        m.rod((-.796, y, .056), (-.34, y, .056), .028, "dfb875")
    for j in range(5):
        w = m.rand(.157, .298)
        m.box(-.719+w*.5, .713-j*.045, .041, w, .014, .012, m.bark)
    disc(-.439, .443, .039, .057, .023, "962220")
    x = -.233
    m.beam((x, .857, -.023), (x, .857, .189), .058, m.oak)
    m.rod((x, .711, .153), (x, .846, .153), .017, m.iron, 5)
    m.strip((x, .49, .153), (x, .744, .153), m.iron,
            [(0, .081), (.667, .077), (.81, .115), (1, .035)], 6)
    with finish("Glow"):
        m.rod((x, .527, .153), (x, .657, .153), .085, "ffca74", 6)


def lean_to():
    verge()
    # Leaning rain fly, a brush windbreak and a rolled blanket at the open side.
    for i in range(8):
        x = -.855+i*.099
        m.rod((x, .015, -.327), (x, m.rand(.271, .341), -.331), .055, m.wood, 7)
    for i in range(5):
        m.box(-.492, .027, -.187+i*.12, .714, .047, .109, m.timber)
    for x in (-.844, -.154):
        m.rod((x, .044, .152), (x, .789, .152), .039, m.bark, 7)
        m.rod((x, .293, -.394), (x, .835, .238), .041, m.wood, 7)
        m.rod((x, .678, .168), (x, .012, .407), .013, m.oak, 5)
        for j in range(3):
            m.rod((x, .683+.027*j, .152), (x, .703+.027*j, .152), .056, "ceb683", 8)
    m.rod((-.925, .736, .144), (-.083, .736, .144), .039, m.oak)
    for i in range(12):
        x = -.932+.072*i
        y = .808-.042*sin(i*tau/22)
        m.beam((x, .308, -.391), (x, y, .235), .078,
               m.pick(("a27847", "9f7441", "c79c64", "977143")), .562)
        m.rod((x, y-.018, .221), (x, y-.118, .249), .035, m.pick(m.roof_oak), 5)
    m.barrel(-.233, .236, .131, .068)
    m.rod((-.786, .166, .237), (-.438, .166, .237), .096, "667255", 11)
    for x in (-.719, -.501):
        m.rod((x, .166, .237), (x+.035, .166, .237), .104, m.bark, 10)


MODELS = {
    "quest.guard": partial(post, amber, 8, False, quest=True),
    "quest.gate": partial(post, amber, 8, True, quest=True),
    "sign": sign,
    "loot.lean-to": lean_to,
}
for colour, (tint, sides) in families.items():
    MODELS["keymaster."+colour] = partial(tent, tint, sides)
    MODELS["magi.window."+colour] = partial(window, tint, sides)
    MODELS["magi.eye."+colour] = partial(eye, tint, sides)
    MODELS["border.gate."+colour] = partial(post, tint, sides, True)
    MODELS["border.guard."+colour] = partial(post, tint, sides, False)
