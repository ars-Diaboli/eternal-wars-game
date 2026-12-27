"""Training courts. The south-east walk-on cell stays open on the old 2×2 layout."""
from math import cos, sin, tau

from site_art import bark, beam, brass, face, finish, iron, pick, rand, rod, stone, strip, wood

LIME = ("bba98d", "99897b", "a99c8a", "968477", "b6a48f")
BASALT = ("635e69", "585467", "676575", "484655", "575869")
PATINA = ("5d847d", "477773", "536964")
BENCH = ("79513a", "875f46", "694732")


def point(a, radius, y):
    return radius*cos(a), y, radius*sin(a)


def block(top, bottom, c):
    """Prismatic section, top vertices counterclockwise as seen from outside."""
    face(top, c, 1.09)
    face(bottom[::-1], c, .66)
    for i in range(len(top)):
        face([bottom[i-1], bottom[i], top[i], top[i-1]], c, .90)


def course(a, b, r, width, base, height, c):
    def rim(y):
        return [point(t, u, y) for t, u in ((a, r), (b, r), (b, r+width), (a, r+width))]
    block(rim(base+height), rim(base), c)


def arcade(a, b, level, palette, pointed):
    # The intrados is open all the way through. Rake the stone joints towards the spring.
    mid = (a+b)*.5
    def voussoir(t, outer):
        x = cos(t) * (.5*(b-a)-.048+outer*.062)
        y = level+(.144+.059*outer)*sin(t)
        if pointed:
            y += .128*(1-abs(cos(t)))
        return mid+x, y
    for i in range(8):
        u, v = tau*i/16, tau*(i+.98)/16
        corners = [voussoir(u, 0), voussoir(u, 1), voussoir(v, 1), voussoir(v, 0)]
        def edge(r):
            return [point(t, r, y) for t, y in corners]
        block(edge(.77), edge(.899), pick(palette))


def standard(a, h):
    # Folded oxblood pennant and a split tail hanging from an iron crossbar.
    def p(u, y, d=0):
        return point(a+u, .713+d, y)
    rod(p(0, h-.23), p(0, h+.41), .014, bark, 6)
    rod(p(-.127, h+.34), p(.127, h+.34), .012, iron, 5)
    for i in range(8):
        def hem(j, bottom):
            return p((j-4)*.027, h+.332-bottom*(.323-.067*(1-abs(j-4)/4)),
                     .016*sin(2.1*j)-.029*bottom)
        cloth = [hem(i, 0), hem(i+1, 0), hem(i+1, 1), hem(i, 1)]
        for side in (cloth, cloth[::-1]):
            face(side, "b68551" if i in (0, 7) else "943625")


def fighting_pit():
    # Wheel ruts and a partly erased chalk line around the trampled sand.
    with finish("Earth"):
        for i in range(48):
            a = tau*i/48
            r = rand(.126, .374)
            course(a, a+rand(.031, .234), r, rand(.023, .087), .042, rand(.002, .008),
                   pick(("b7a283", "99805d", "967353", "ab9067")))
            if i%7:
                course(a, a+.127, .349, .014, .048, .004, "d8ccaa")
    # Two crossed practice swords and iron-rimmed shields on an oak rack.
    for s in (-1, 1):
        x = -.47 + s*.115
        beam((x, .044, .415), (x, .42, .355), .039, wood)
        beam((x, .055, .233), (x, .339, .372), .027, bark)
        with finish("Alloy"):
            strip((x, .197, .443), (x, .197, .512), iron,
                  [(0, .135), (.36, .144), (.53, .128), (1, .049)], 12)
            rod((x, .197, .508), (x, .197, .536), .044, brass, 8)
            def blade(t):
                return -.47 + s*(t*.35-.176), .111+t*.484, .404
            beam(blade(0), blade(.82), .033, "a7a5a0")
            rod(blade(.81), blade(1), .019, "704537", 6)
            x0, y, z = blade(.81)
            beam((x0-.072, y+s*.052, z), (x0+.072, y-s*.052, z), .019, brass)
    beam((-.672, .341, .38), (-.261, .341, .38), .053, wood)


def focus():
    # A bronze armature suspends the violet focus over an inlaid star.
    x, z = -.155, -.091
    def mark(a, r, y):
        return x+r*cos(a), y, z+r*sin(a)
    for i in range(12):
        a = i*tau/12
        with finish("Alloy"):
            beam(mark(a, .307, .06), mark(a+tau/12, .307, .06), .015, brass)
            beam(mark(a, .306, .06), mark(a+tau/3, .306, .06), .009, "96704a")
    strip((x, .045, z), (x, .283, z), "51465a",
          [(0, .174), (.21, .175), (.34, .128), (.71, .105), (.83, .152), (1, .146)], 10)
    for i in range(5):
        a = tau*i/5
        with finish("Alloy"):
            strip(mark(a, .085, .182), mark(a, .168, .413), brass,
                  [(0, .042), (.56, .025), (1, .003)], 6)
    with finish("Glow"):
        strip((x, .28, z), (x, .76, z), "9875bd",
              [(0, .008), (.33, .115), (.68, .091), (1, .004)], 6, rough=.09)


def stadium(magic):
    palette = BASALT if magic else LIME
    with finish("Earth"):
        strip((0, 0, 0), (0, .044, 0), "504e55" if magic else "ad9271",
              [(0, .941), (.45, .952), (1, .906)], 32, rough=.01)
    # Recessed gangways divide the tiers of seats. A high rear gallery leaves
    # a clear view of the court across the open southern edge.
    angles = [2.4+i*.41 for i in range(10)]
    for i, a in enumerate(angles):
        spring = .765 if magic else .556
        h = spring+(.336 if magic else .202)
        for y, high, radius in ((.035, .343, .115), (.378, spring-.377, .069), (spring-.03, .061, .089)):
            strip(point(a, .836, y), point(a, .836, y+high), pick(palette),
                  [(0, radius), (.17, radius*.86), (.85, radius*.79), (1, radius)], 7)
        if magic:
            strip(point(a, .826, spring), point(a, .826, h+.208), pick(palette),
                  [(0, .069), (.65, .041), (.707, .065), (1, .007)], 6)
            if i%2 == 0:
                rod(point(a, .826, spring+.217), point(a, .826, spring+.251), .077, brass, 7)
        elif i in (1, 4, 6, 9):
            standard(a, h)
        if i == len(angles)-1:
            break
        b = angles[i+1]
        for j in range(4):
            radius = .43+j*.085
            level = .061+j*.083
            if i in (1, 5, 8):
                for k in range(2):
                    course(a, b-.012, radius+.042*k, .042, .027, level+.04*k, pick(palette))
            else:
                course(a, b-.009, radius, .084, .017, level, pick(palette))
                if not magic:
                    with finish("Timber"):
                        course(a, b-.015, radius, .081, level+.017, .024, pick(BENCH))
        arcade(a, b, spring, palette, magic)
        course(a, b-.005, .757, .155, h-.019, .064, pick(palette))
        if magic:
            course(a, b, .739, .188, h+.042, .036, pick(PATINA))
            with finish("Alloy"):
                beam(point(a, .757, spring+.028), point(b, .757, spring+.028), .021, brass)
        else:
            for k in range(2):
                start = a+k*.205
                course(start, start+.124, .78, .111, h+.044, rand(.077, .124), pick(palette))
    for i in range(20):
        a = rand(2.51, 5.94)
        with finish("Earth"):
            stone(.888*cos(a), .016, .888*sin(a), rand(.034, .071), rand(.074, .161),
                  pick(("596038", "564b3b", "636038")), n=5)
    if magic:
        focus()
    else:
        fighting_pit()
