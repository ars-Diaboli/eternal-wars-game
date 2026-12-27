"""Broken funerary timber, overgrown ironwork and bone offerings."""
from math import cos, sin, tau, pi

import numpy as np

from animal_remains import BONE, HORN, horns, skull, sweep, wash
from habitats import unit
from obstacle_parts import UP, paint, radial


STONE = paint('c6beae')
OAK = paint('a57c59')
IRON = paint('655656')
RUST = paint('a16443')
THORN = paint('6e4532')
ASH = paint('534b43')
X, Z = radial(0), radial(pi/2)


def beam(p, a, b, w, d, colour=OAK, key='bark', *, side=Z, split=0):
    """A squared beam with uneven chamfers, staining and optional splintered end."""
    a, b = np.asarray(a), np.asarray(b)
    axis = unit(b-a)
    if abs(axis@side) > .99:
        side = X
    wide = unit(np.cross(axis, side))
    deep = np.cross(wide, axis)
    profile = [(-1, .77), (-.76, 1), (.84, 1), (1, .82),
               (1, -.72), (.81, -1), (-.84, -1), (-1, -.87)]
    # Ring sequence winds opposite the shaft axis.
    for j, centre in enumerate((a, b)):
        ring = []
        for i, (x, z) in enumerate(reversed(profile)):
            pt = centre+(x*w*wide+z*d*deep)*p.u(.446, .54)
            pt = pt+axis*p.u(-.83, .31)*(split if j and split else .057*w)
            shade = p.u(.84, 1.14)*np.clip(.67+pt[1]*1.3, .56, 1.)
            ring.append(p.point(pt, colour*shade, (.08+.105*i, .03+.94*j)))
        if j:
            p.strip(key, prev+[prev[0]], ring+[ring[0]])
        tip = p.point(centre, colour*(.65 if not j else 1.15), (.48, .46))
        for i in range(8):
            if j:
                p.tri(key, ring[i-1], tip, ring[i])
            else:
                p.tri(key, ring[i], tip, ring[i-1])
        prev = ring


def stone(p, x, y, z, w, h, d, tint=STONE, angle=0):
    beam(p, (x, y, z), (x, y+h, z), w, d, tint*p.u(.82, 1.07), 'rock',
         side=radial(angle+pi/2), split=.075*h)


def bar(p, path, r=.012, tint=IRON, n=5):
    sweep(p, path, [r]*len(path), tint, n, grain='crystal', start=True)


def finial(p, base, size=1, tint=RUST):
    sweep(p, [base+UP*y*size for y in (0, .027, .061, .138)],
          np.array([.026, .016, .036, .002])*size, tint, 5, grain='crystal', start=True)


def briar(p, a, b, span=.069, radius=.019, count=11):
    """Woody thorn bramble wound around a beam or an exposed edge."""
    a, b = np.array(a), np.array(b)
    axis = unit(b-a)
    side = unit(np.cross(axis, UP if abs(axis@UP) < .92 else Z))
    other = np.cross(side, axis)
    off = p.u(0, tau)
    path = []
    for i, t in enumerate(np.linspace(0, 1, count)):
        angle = off+i*p.u(.84, 1.12)
        vec = (side*sin(angle)+other*cos(angle))*span
        point = a+(b-a)*t+vec*p.u(.68, 1.3)
        path.append(point)
        if 0 < i < count-1:
            tip = point+vec*p.u(.59, 1.72)-axis*p.u(-.036, .09)
            sweep(p, [point, tip], [radius*.75, .001], THORN*1.6, 3, grain='bark')
            if i%3 == 1:
                sweep(p, [point, point+vec+axis*.05, tip+axis*.15],
                      [radius*.63, radius*.45, .001], THORN*1.29, 4, grain='bark')
    sweep(p, path, np.linspace(radius*1.28, .003, count), THORN, 5, grain='bark')


def shroud(p, start, end, length):
    for j in range(5):
        row = []
        t = j/4
        for i in range(7):
            u = i/6
            point = (1-u)*np.array(start)+u*np.array(end)
            point += Z*(.044*sin(i*3.1+t)+t*.114)+X*.03*sin(5*t)
            point -= UP*t*length*(1+.08*sin(i*7.7))
            row.append(p.point(point, paint('bcb59f')*(1-.39*t), (u, t)))
        if j:
            p.strip('silk', prev, row)
        prev = row


def coffin(p, y):
    outline = [(-.548, -.121), (-.342, -.21), (.55, -.113), (.55, .113), (-.342, .21), (-.548, .121)]
    for j, (h, scale) in enumerate(((0, .92), (.035, 1), (.228, 1), (.243, 1.05), (.27, 1.05), (.30, .87))):
        ring = [p.point((x*scale, y+h, z*scale), OAK*(.69+.06*j), (.5+x*.82, .5+z*2)) for x, z in outline]
        if j:
            p.strip('bedded', prev+[prev[0]], ring+[ring[0]])
        prev = ring
    centre = p.point((0, y+.315, 0), OAK, (.5, .5))
    for i in range(6):
        p.tri('bedded', ring[i-1], centre, ring[i])
    beam(p, (-.44, y+.33, 0), (.42, y+.33, 0), .044, .079, HORN)
    beam(p, (-.241, y+.33, -.145), (-.241, y+.33, .145), .042, .068, HORN)
    for x in (-.417, .33):
        w = .197 if x < 0 else .158
        beam(p, (x, y+.316, -w), (x, y+.316, w), .032, .027, IRON, 'crystal')
        for k in (-1, 1):
            beam(p, (x, y+.298, w*k), (x, y, w*k), .031, .026, IRON, 'crystal')
            bar(p, [(x+.048*cos(a), y+.172+.057*sin(a), w*k*1.114) for a in np.linspace(0, tau, 11)],
                .01, RUST, 4)
            for h in (.06, .239):
                bar(p, [(x, y+h, w*k*.88), (x, y+h, w*k*1.161)], .019, HORN, 5)


def bier(p):
    cart = p.name == 'bier_cart'
    y = .394 if cart else .25
    coffin(p, y)
    for k in (-1, 1):
        beam(p, (-.866, y-.065, .18*k), (.714, y-.065, .18*k), .098, .092, split=.063)
    for j in range(9):
        x = -.592+j*.144
        beam(p, (x, y-.019, -.302), (x, y-.022, .31), .044, .139, OAK*p.u(.68, 1), split=.031)
    if not cart:
        for x in (-.48, .41):
            stone(p, x, 0, 0, .19, y-.057, .528)
        for k in (-1, 1):
            for x in (-.51, -.18, .129):
                shroud(p, (x, y+.292, k*.224), (x+.28, y+.274, k*.194), p.u(.37, .538))
            briar(p, [-.62, .06, k*.33], [.45, .08, k*.341])
        for j in range(3):
            shroud(p, (-.269+j*.11, y+.346, .017), (-.144+j*.11, y+.33, .029), .41)
        return
    for x in (-.413, .427):
        bar(p, [(x, .21, -.422), (x, .21, .422)], .042)
        for k in (-1, 1):
            centre = np.array([x, .215, k*.359])
            rim = [centre+.218*(X*cos(a)+UP*sin(a)) for a in np.linspace(0, tau, 17)]
            sweep(p, rim, [.032]*len(rim), OAK*.78, 6, grain='bark')
            bar(p, [centre+(v-centre)*1.133 for v in rim], .012, IRON, 4)
            bar(p, [centre-Z*.065, centre+Z*.065], .051, RUST, 8)
            for j in range(0, 16, 2):
                if not (x > 0 and k > 0 and j in (2, 4)):
                    sweep(p, [centre, rim[j]], [.021, .014], OAK, 4, grain='bark')
            beam(p, (x, y, k*.292), (x-.037, .818, k*.288), .063, .061)
            beam(p, (x-.037, .818, k*.309), (x-.064, 1.03, 0), .061, .048, ASH)
    for k in (-1, 1):
        for j in range(9):
            if (j+k)%5 == 0:
                continue
            x = -.592+.137*j
            beam(p, (x, 1.057, 0), (x+.017, .819, k*p.u(.212, .38)), .048, .135,
                 ASH*1.49, side=X, split=.093)
    beam(p, (-.685, 1.071, 0), (.614, 1.071, 0), .064, .08, ASH)


def well(p):
    for j in range(5):
        for i in range(11):
            a = tau*(i+.48*j)/11
            point = radial(a)*.361
            stone(p, point[0], j*.105, point[2], .209, .108, .171 if j < 4 else .214, angle=a-pi/2)
    for k in (-1, 1):
        beam(p, (k*.443, 0, 0), (k*.468, 1.035, .026), .088, .096, split=.068)
        briar(p, [k*.461, .026, 0], [k*.474, .866, .036])
        briar(p, [k*.389, .217, .227], [.11*k, .489, .409])
    sweep(p, [(-.55, .86, 0), (.56, .86, 0)], [.061, .072], OAK, 11, start=True, grain='bark')
    coil = [np.array([.004*a-.119, .86+.081*cos(a), .081*sin(a)]) for a in np.linspace(0, 8*tau, 81)]
    sweep(p, coil+[(.089, .052, -.034)], [.015]*82, HORN, 5, grain='bark')
    bar(p, [(.493, .85, 0), (.591, .85, .008), (.595, .674, .081), (.703, .674, .081)], .023, RUST)
    p.rock(np.zeros(3), (.308, .041, .297), ASH*.48, 'soil', 14)
    briar(p, [-.287, .529, .233], [.222, .451, .384], .057, .013, 12)


def fences(p):
    woven = p.name == 'wattle_fold'
    pales = p.name == 'dead_pales'
    count = 15 if pales else 9 if woven else 6
    positions = []
    for i, x in enumerate(np.linspace(-.918, .918, count)):
        z = p.u(-.065, .065)-(.42*(1-x*x) if woven else 0)
        h = p.u(.46, .877)-(.365 if abs(x) < .3 else 0)
        width = .107 if not woven else .078
        top = (x+p.u(-.15, .12), h, z+p.u(-.064, .082))
        beam(p, (x, 0, z), top, width, width, OAK*p.u(.65, 1.12), split=.173)
        positions.append(np.array([x, 0, z]))
        for j in range(3):
            pt = np.array(top)+radial(j*2.39)*.033
            sweep(p, [pt-UP*.15, pt+UP*p.u(0, .108)], [.022, .002], OAK, 4, grain='bark')
        if i%2 == 0:
            briar(p, [x, .018, z], top)
    if woven:
        for j in range(8):
            path = []
            for i, v in enumerate(positions):
                path.append(v+UP*(.077+j*.071)+Z*(.063*(-1)**(i+j)))
                if i < count-1:
                    path.append(.5*(v+positions[i+1])+UP*(.066+j*.072))
            sweep(p, path, [.023]*len(path), OAK*p.u(.54, 1.12), 5, grain='bark', start=True)
        for k in (-1, 1):
            for j in range(6):
                z = -.35+j*.182
                beam(p, (.938*k, 0, z), (.951*k, p.u(.407, .787), z+.06), .071, .072, split=.09)
            for j in range(6):
                path = [(.951*k+(-1)**(j+i)*.047, .09+j*.068, -.37+i*.191) for i in range(6)]
                sweep(p, path, [.024]*6, OAK, 5, grain='bark')
            briar(p, [k*.91, .589, -.04], [k*.82, .053, .504])
    else:
        for k in (-1, 1):
            for j in range(2):
                a = np.array([.948*k, .328+j*.285, .11])
                b = np.array([k*(.125-j*.234), .057+j*.075, .224])
                beam(p, a, b, .093, .074, split=.112)
                briar(p, a, b)
                bar(p, [a-Z*.22, a+Z*.059], .021, RUST)
    for j in range(2 if pales else 4 if woven else 6):
        v = radial(j*2.47)*.19
        briar(p, v+[-.74, .049, .019], v+[.71, .31+j*.041, 0], .113, .018, 19)


def pier(p, x, height):
    for j in range(6):
        y = j*height/6
        w = .301 if j in (0, 5) else .242
        stone(p, x, y, 0, w, height/6, w, angle=p.u(-.042, .042))
    for y in (.11, height-.179, height):
        stone(p, x, y, 0, .334, .047, .334, STONE*1.14)
    for k in (-1, 1):
        beam(p, (x+k*.095, .156, .126), (x+k*.095, height-.171, .126), .027, .032, STONE, 'rock')
    stone(p, x, .163, .124, .161, height-.333, .016, ASH)
    bar(p, [(x, .237, .149), (x, height-.22, .149)], .018)
    bar(p, [(x-.073, height*.58, .159), (x+.073, height*.58, .159)], .015, RUST)


def gate(p):
    fire = p.name == 'watch_fire'
    if fire:
        pier(p, 0, .781)
        for i in range(9):
            v = radial(i*tau/9)
            bar(p, [v*.088+UP*.822, v*.182+UP*.928, v*.217+UP*1.04], .023)
        for y, r in ((.905, .16), (.988, .202)):
            bar(p, [UP*y+radial(a)*r for a in np.linspace(0, tau, 17)], .018)
        for i in range(11):
            v = radial(i*2.4)*p.u(0, .111)
            w = p.u(.041, .081)
            bend = radial(i*2.381)*.041
            sweep(p, [v+UP*.879, v+UP*.97+bend, v+UP*1.051-bend, v+UP*p.u(1.09, 1.311)+X*.067+2*bend],
                  [w*.67, w, w*.56, .002], paint('9ec5cd')*p.u(.75, 1.08), 6, grain='ghostfire')
    else:
        for k in (-1, 1):
            pier(p, .732*k, .994)
            finial(p, X*.732*k+UP*1.033, 1.52, HORN)
    for k in (-1, 1):
        span = np.linspace(.166, 1.031, 7) if fire else np.linspace(.025, .613, 6)
        top = []
        for i, t in enumerate(span):
            x = t*k
            z = .159*(1-t) if k == 1 else -.117*t
            y = .684-.214*t if fire else .982-.65*t*t
            v = np.array([x, y, z])
            top.append(v)
            bar(p, [(x+.018, .075, z), v], .015)
            finial(p, v, p.u(.71, 1.07))
            if i:
                w = (t-span[i-1])*.488
                mid = (v+top[-2])*.5-UP*.181
                bar(p, [mid+w*(X*cos(a)+UP*1.52*sin(a)) for a in np.linspace(0, tau, 9)], .012, RUST*.77, 4)
        for offset in (0, .096):
            bar(p, [v-UP*offset for v in top], .021)
            bar(p, [(v[0], .113+offset, v[2]) for v in top], .016)
        briar(p, top[0]*[1, .11, 1], top[-1], count=15)
        briar(p, top[-1]*[1, .16, 1], top[0]*[1, .46, 1], count=13)


def cage(p):
    for y, w in ((0, .97), (.081, .911), (.172, .847), (.263, .97)):
        stone(p, 0, y, 0, w, .089, w)
    for i in range(12):
        a = i*tau/12
        v = radial(a)*.432
        top = v+UP*1.189
        bar(p, [v+UP*.329, top, v*.416+UP*1.385, UP*1.479], .021)
        finial(p, top, .86, HORN)
        side = radial(a+pi/2)
        mid = radial(a+pi/12)*.42+UP*.921
        bar(p, [mid+.107*(side*cos(t)+UP*1.46*sin(t)) for t in np.linspace(0, tau, 13)], .014)
        if i%2 == 0:
            shroud(p, top, top+side*.218, .69)
    for y in (.409, .757, 1.081, 1.19):
        bar(p, [radial(t)*.432+UP*y for t in np.linspace(0, tau, 19)], .021)
    finial(p, UP*1.451, 1.52, HORN)
    for i in range(4):
        v = radial(i*1.571)*.423
        briar(p, v+UP*.054, v+UP*.754)
    for i in range(5):
        p.rock(radial(i*2.4)*.154+UP*.298, (.142, .236, .135), STONE, n=8)


def chapel(p):
    for k in (-1, 1):
        ridge = UP*1.046
        eave = Z*k*.651+UP*.141
        for j in range(8):
            x = -.872+.243*j
            beam(p, ridge+X*x, eave+X*x, .085, .087, side=X, split=.087)
            if j in (2, 4, 6):
                shroud(p, ridge+X*x, ridge+X*(x+.23), .95)
                web = eave*.69+ridge*.31+Z*.054*k
                shroud(p, web+X*x, web+X*(x+.186), .377)
        for j in range(5):
            a = ridge+(eave-ridge)*j*.19
            b = a+(eave-ridge)*.23
            beam(p, a-X*.923, a+X*.922, .062, .069)
            tint = paint('85838a')
            for i in range(13):
                if p.u(0, 1) < .23 or (j > 1 and i in (2, 6, 9)):
                    continue
                x = -.912+i*.149
                lift = Z*.023*k+UP*.046
                beam(p, a+X*x+lift, b+X*(x+p.u(-.021, .021))+lift+UP*.016, .035, .152,
                     tint*p.u(.81, 1.14), 'rock', side=X, split=.042)
        briar(p, eave+X*.702, ridge+X*.663, count=17)
        briar(p, eave-X*.768, ridge-X*.711, count=13)
        for j in range(10):
            x = -.826+.18*j
            stone(p, x, 0, .591*k, .179, p.u(.131, .218), .156, STONE*.8)
    beam(p, (-1, 1.128, 0), (.992, 1.128, 0), .101, .112, ASH)
    bar(p, [(-.832, 1.129, 0), (-.867, 1.414, 0)], .026)
    bar(p, [(-.953, 1.325, 0), (-.766, 1.325, 0)], .021)
    for i in range(16):
        stone(p, p.u(-.9, .9), 0, p.u(.43, .754), .214, .174, .191, angle=p.u(-.49, .62))


def spiral(p):
    for j in range(13):
        s = 1.55+j*.415
        v = radial(s)*.472
        y = .076+j*.109
        stone(p, v[0], y, v[2], .264, .127, .764, angle=s-pi/2)
        beam(p, v*.34+UP*(y-.039), v*1.52+UP*(y+.027), .098, .131, STONE*.86, 'rock', side=UP)
        pos = radial(s)*.798
        stone(p, pos[0], y+.115, pos[2], .292, .045, .117, angle=s-pi/2)
        if j in (4, 5, 8):
            continue
        cap = pos+UP*(y+.489)
        bar(p, [pos+UP*y, cap], .024)
        finial(p, cap, .543)
        if j < 12 and j not in (3, 7):
            bar(p, [cap, radial(s+.415)*.798+UP*(y+.598)], .022)
    for j in range(11):
        stone(p, 0, j*.151, 0, .437, .155, .437, angle=.182*j)
        for k in (-1, 1):
            v = radial(j*.65+k*pi)*.241
            briar(p, v+UP*(.037+j*.117), radial((j+2)*.65+k*pi)*.259+UP*(.381+j*.117),
                  .061, .016, 7)
    for i in range(4):
        v = radial(i*pi/2)*.161
        finial(p, v+UP*1.637, 1.256)
    p.rock(UP*1.556, (.244, .157, .247), STONE, n=15)
    for j in range(8):
        direction = radial(1.27+.237*j)
        v = direction*p.u(.283, .671)
        stone(p, v[0], .003, v[2], .239, p.u(.067, .277), .209, angle=.412*j)


def span(p):
    for k in (-1, 1):
        for j in range(4):
            x = k*(1.042-.109*j)
            for i in range(4):
                stone(p, x, .158*j, -.429+.284*i, .259, .178, .288)
            stone(p, x, .158*j+.153, 0, .252, .045, 1.146)
        for j in range(5):
            x = k*(1.071-.084*j)
            for side in (-1, 1):
                stone(p, x, .17*j, .53*side, .246, .161, .161)
    for i in range(15):
        a = .176+i*(pi-.352)/14
        for j in range(5):
            x = .684*cos(a)
            y = .031+.717*sin(a)
            z = -.474+.237*j
            beam(p, (x, y, z), (x+.186*cos(a), y+.242*sin(a), z), .172, .245, STONE*p.u(.86, 1.1), 'rock')
        if 3 <= i <= 11:
            stone(p, x, .879, 0, .188, .098, 1.074)
    for side in (-1, 1):
        for j in range(4):
            briar(p, [-1+.493*j, .898-.532*abs(cos(j*pi/4)), side*.586],
                  [-.499+.493*j, .9-.512*abs(cos((j+1)*pi/4)), side*.575], .097, .025, count=13)
        briar(p, [-.47, .924, .43*side], [.41, .989, .46*side], .096, .027, 16)
    for j in range(7):
        p.rock(np.array([p.u(-.42, .43), .948, p.u(-.4, .4)]), (.144, .191, .179), STONE, n=9)


def offerings(p):
    ram = p.name == 'ram_cairn'
    if ram:
        p.name = 'ram'
        horns(p)
        p.name = 'ram_cairn'
    else:
        skull(p, 'stag')
        for k in (-1, 1):
            root = np.array([k*.081, .254, -.062])
            path = [root, root+[k*.046, .107, -.048], root+[k*.15, .193, -.069],
                    root+[k*.199, .294, -.103], root+[k*.205, .39, -.142],
                    root+[k*.152, .472, -.121]]
            sweep(p, path, [.044, .03, .021, .018, .012, .002], HORN, 7)
            for j in range(1, 5 if k < 0 else 4):
                a = path[j]
                sweep(p, [a, a+[-k*.034, .069, .032], a+[-k*.108, .124, .045]],
                      [.019, .011, .002], BONE*.87, 5)
    scale = .94 if ram else 1.41
    for i, (x, y, z, *colour) in enumerate(p.points):
        p.points[i] = (scale*x, (.362 if ram else .592)+scale*(y-.199*z), scale*z+.073, *colour)
    if ram:
        for j in range(3):
            count = 10-3*j
            for i in range(count):
                v = radial((i+.34*j)*tau/count)*(.365-.124*j)
                p.rock(v+UP*.132*j, (.188, .211, .167), STONE*p.u(.62, .95), n=10, broken=.321)
        briar(p, [-.383, .038, .214], [-.317, .387, .098])
    else:
        for j in range(5):
            for i in range(4):
                h = .073+.114*j
                a, b = (-.59, h, -.434+.267*i), (.59, h, -.418+.267*i)
                if j%2:
                    a, b = a[::-1], b[::-1]
                beam(p, a, b, .143, .138, ASH*p.u(.76, 1.52), split=.194)
        for k in (-1, 1):
            beam(p, (k*.643, 0, -.418), (k*.779, 1.143, -.512), .123, .133, ASH, split=.266)
            for j in range(4):
                briar(p, [k*.653, .16, -.401], [k*.702, .897, -.459], count=9)
            briar(p, [-.566, .076, k*.579], [.621, .394, k*.562])
            for j in range(6):
                v = [k*.712, .432+j*.113, -.467]
                sweep(p, [v, v+radial(j*1.551)*.132+UP*.115], [.042, .002], ASH, 5, grain='bark')


def hollow(p):
    for j in range(9):
        x = -.897+j*.218
        y = .275+.089*sin(j*.47)
        z = .111*cos(j*.57)
        v = np.array([x, y, z])
        sweep(p, [v-.143*X, v-.058*X, v+.049*X, v+.121*X],
              [(.151, .172), (.118, .108), (.132, .137), (.162, .181)], BONE*p.u(.84, 1.09), 11, start=True)
        sweep(p, [v, v+UP*.171+X*.053, v+UP*.249+X*.098], [.079, .066, .029], BONE, 7)
        for k in (-1, 1):
            w = (.421+.187*sin(j*.42))*k
            h = (.512+.266*sin(j*.4))*p.u(.75, 1.15)
            path = [v, v+[0, -.111, w*.41], v+[.035, -.145, w*.75], v+[.067, -.067, w],
                    v+[.119, .246, w*1.107], v+[.127, h*.721, w*.932], v+[.103, h, w*.66]]
            if (k, j) in ((1, 1), (-1, 6), (1, 4)):
                path = path[:4]
            sweep(p, path, [.115, .091, .081, .072, .062, .047, .013][:len(path)], BONE*p.u(.83, 1.06),
                  9, light=[.7, .79, .62, .81, .91, 1., 1.02])
            p.rock(np.array([x, .004, w*.65]), (.196, .209, .198), STONE*p.u(.45, .81), n=11)
    for k in (-1, 1):
        briar(p, [-.888, .053, .434*k], [.864, .245, .521*k], .104, .022, 24)
        briar(p, [-.833, .312, .221*k], [-.324, .102, .41*k], .091, .021, 12)


RECIPES = dict(bier_cart=bier, bramble_well=well, broken_rails=fences, chapel_fall=chapel,
               dead_pales=fences, graveyard_gate=gate, hart_pyre=offerings, lost_stair=spiral,
               mourning_cage=cage, ram_cairn=offerings, rib_hollow=hollow, shrouded_bier=bier,
               thorn_span=span, watch_fire=gate, wattle_fold=fences)


def build(p):
    RECIPES[p.name](p)
    # Uneven settling of the timber and stone. Skew the ironwork and drapes with their supports.
    tilt = p.u(.026, .058) * p.rng.choice((-1, 1))
    for i, (x, y, z, *tint) in enumerate(p.points):
        p.points[i] = (x+y*tilt, y*(1+.051*x), z+.036*y, *tint)
    lo, hi = np.array(p.points)[:, :3].min(axis=0), np.array(p.points)[:, :3].max(axis=0)
    for k in (-1, 1):
        x, z = (hi[0]-lo[0])*.304*k, (hi[2]-lo[2])*.142
        wash(p, x, z, .202, .162, .062)
        if p.count()+162 < p.limit:
            p.rock(np.array([x, .002, z]), (.106, .132, .122), STONE*.73, n=8)
            p.tuft(np.array([x, .029, z]), .183, .091, 6, tint=(161, 138, 84))
    for j in range(15):
        if p.count()+56 > p.limit*.946:
            break
        pos = np.array([p.u(lo[0], hi[0])*.823, .005, p.u(lo[2], hi[2])*.764])
        w = p.u(.038, .139)
        p.rock(pos, (w, w*.727, w*.729), STONE*p.u(.61, .86), n=7, broken=.39)
