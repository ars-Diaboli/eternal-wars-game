"""Broken glacier faces and the winter fishing expedition, built at map scale."""
from math import cos, sin, tau

from cinder_detail import join, lid
from farm_scenery import radial, vec
from rural_vehicles import beam, canvas, dark, iron, oak, rope, turned
from scenery_parts import up
from winter_detail import deep, drift, frost, icicles, plate, white

axis = vec([1., 0., 0.])


def glacier(p, kind):
    u = p.rng.uniform
    if kind == "lead":
        # Opposing fracture lips follow the same shear line. Leave the dark water between them.
        left, right = [], []
        for i in range(13):
            x = (i-6)*.116
            z = .078*sin(5*x)+.059*sin(17*x)
            left.append(vec([x, .029, z-.092]))
            right.append(vec([x, .029, z+.092]))
            if i:
                p.face([left[-2], right[-2], right[-1], left[-1]], deep*.29)
            for s in (-1, 1):
                h = u(.102, .319)*(.72+.38*cos(5*x+s))
                plate(p, x, z+s*.159, .109, .134, h, u(-.53, .53), .049*s, 6)
                if i%3 == 0:
                    drift(p, x, z+s*.247, .152, .093, .074, sides=8)
        return
    if kind == "moulin":
        # Fracture planes run down the walls into a deep, displaced bore.
        prev = []
        for r, h, colour in ((.39, 0, deep), (.32, .121, frost), (.238, .237, white*.83),
                             (.17, .219, frost), (.132, .134, deep), (.096, .022, deep*.12)):
            ring = [radial(i*tau/15)*r*(.94+.08*cos(i*2.7))+
                    up*h*(1+.19*sin(i*.84))+axis*(.047-r*.154) for i in range(15)]
            if prev:
                join(p, prev, ring, colour)
            prev = ring
        lid(p, ring, deep*.11)
        for i in range(12):
            q = radial(i*2.4)*.32
            plate(p, q[0], q[2], .095, .071, u(.106, .289), i*2.4, .024, 6)
        for i in range(4):
            q = radial(i*2.4)*.248
            drift(p, q[0], q[2], .127, .116, .101, .132, 8)
        return
    if kind == "curtain":
        # The dark cliff is stepped back behind the suspended drapery and plunge shelf.
        p.colours = vec([[.107, .13, .161], [.212, .238, .261], [.469, .52, .581]])
        for i in range(8):
            x = (i-3.5)*.182
            h = 1.28+.18*cos(x*4.8)
            p.rock(x, -.317, .24, .38, h, "strata", -.07, .16, sides=9)
            drift(p, x, -.24, .226, .303, .149, h-.04, 10)
            plate(p, x, .27, .222, .319, u(.198, .477), x*.36, .053)
            drift(p, x+.011, .476, .183, .258, .126, sides=9)
        for i in range(19):
            x = (i-9)*.061
            h = 1.29+.17*cos(x*4.8)
            z = .126+.101*sin(i*1.14)+.129*cos(x*4)
            r = u(.051, .098)
            length = h*u(.26, .71) if i%5 in (0, 1) else h-.168
            turned(p, vec([x, h, z]), -up,
                   [(0, r*.77), (.136, r), (.37, r*.73), (length*.85, r*.48), (length, .005)],
                   frost*u(.63, 1.23), 8)
            if i%2 == 0:
                drift(p, x, z-.112, .154, .217, .111, h, 8)
        icicles(p, vec([-.54, 1.264, .239]), vec([.48, 1.243, .298]), 23, .891, .041)
        for i in range(5):
            drift(p, u(-.598, .59), u(.18, .51), .17, .157, .124, .229, 8)
        return
    if kind == "cavern":
        # Concentric broken arches turn into a receding tunnel. Its floor is blocked by scree.
        for i in range(20):
            a = (i+.5)*tau/40
            x, h = .679*cos(a), .787*sin(a)
            for j in range(2):
                q = vec([x*(1-.28*j), h*(1-.32*j), .193-.565*j+.124*sin(4*a)])
                p.tuft(q, [.216, .213, .408], (frost if not j else deep)*u(.61, .98), 9, 4, .21)
            if h > .51:
                icicles(p, vec([x-.087, h-.065, .391]), vec([x+.081, h-.102, .392]), 4, .316, .034)
        p.tuft(vec([0., .198, -.467]), [.551, .418, .184], deep*.171, 13, 4)
        for i in range(14):
            x = (i-6.5)*.157
            h = .734+.591*cos(x*1.33)+.093*sin(i*2.5)
            plate(p, x, -.359, .309, .383, h, .066, -.096, 8)
            drift(p, x, -.285, .301, .374, .169, h*.88, 10)
            if abs(x) > .54:
                plate(p, x, .228, .212, .273, .52+.24*cos(x), x, .038)
                drift(p, x, .433, .31, .283, .212)
        for i in range(8):
            plate(p, u(-.5, .47), u(.321, .641), .131, .154, u(.093, .273), i*.71)
        return
    raise ValueError(kind)


def expedition(p, kind):
    u = p.rng.uniform
    if kind == "freight":
        # An inverted bed with upturned runners, a snapped trace and two spilled bundles.
        for i in range(10):
            x = (i-5)*.093
            beam(p, (x, .116, -.26), (x+.021, .162, .142), .085, .039, oak*u(.52, 1.34))
        for z in (-.223, .103):
            for i in range(4):
                x = -.424+i*.258
                beam(p, (x, .122, z), (x-.028, .374, z), .055, .061, dark)
            path = [(-.612, .383), (.307, .354), (.437, .298), (.494, .18), (.491, .105)]
            for (x, y), (a, b) in zip(path, path[1:]):
                beam(p, (x, y, z), (a, b, z), .058, .063, oak)
                beam(p, (x, y+.034, z), (a, b+.034, z), .058, .013, iron)
            for x in (-.435, -.18, .078):
                for i in range(3):
                    p.hoop(vec([x, .216+i*.023, z]), .049, .008, rope, 9)
        for i in range(2):
            c = vec([.598-i*.654, .089, .014+i*.233])
            p.tuft(c, [.183, .13, .121], canvas*.55, 9, 4, .21)
            for k in (-1, 1):
                turned(p, c+axis*.066*k, axis, [(0, .121), (.02, .12)], dark, 9)
        for i in range(6):
            drift(p, u(-.63, .6), u(-.23, .258), .289, .148, u(.083, .217), sides=9)
        for i in range(7):
            drift(p, -.531+i*.141, -.066, .175, .159, u(.092, .19), .171, 8)
        for i in range(3):
            x = .534+.036*i
            beam(p, (x, .056, -.312), (x+.167, .126, -.237), .039, .05, dark)
        return
    if kind == "shelter":
        # A low bent roof, open gable, drifted plank wall and a fishing line drying frame.
        for i in range(4):
            z = -.57+i*.281
            for s in (-1, 1):
                beam(p, (-.19+s*.466, 0, z), (-.247, .973, z), .076, .083, dark)
                beam(p, (-.19+s*.418, .123, z), (-.19+s*.424, .367, z), .066, .065, oak)
            beam(p, (-.61, .275, z), (.16, .275, z), .05, .047, oak)
        for s in (-1, 1):
            for i in range(9):
                z = -.682+i*.126
                x = -.205+s*u(.451, .503)
                beam(p, (x, .061, z), (-.232, .962, z), .119, .052, oak*u(.76, 1.26))
                if i%4 != 0:
                    drift(p, -.231+.14*s, z, .181, .155, .137, .814, 9)
            for i in range(5):
                x = -.219+s*(.135+i*.068)
                beam(p, (x, .01, .278), (x, .989-(.126+i*.069)*1.95, .278), .069, .056, dark*1.47)
            drift(p, -.184+s*.44, -.081, .254, .603, .245)
        for z in (-.34, .431):
            beam(p, (.54, 0, z), (.581, .576, z), .037, .058, oak)
        beam(p, (.58, .54, -.426), (.58, .54, .516), .067, .055, dark)
        for i in range(8):
            x, z = .586+.035*sin(i), -.32+.092*i
            p.stem((.58, .566, z), (x, .282, z+.025), .011, rope, 5)
            p.tuft([x, .248, z+.025], [.032, .104, .044], frost*.38, 6, 3)
        drift(p, .508, .267, .273, .454, .18)
        icicles(p, vec([-.673, .21, -.67]), vec([-.669, .199, .415]), 12, .18, .019)
        return
    raise ValueError(kind)
