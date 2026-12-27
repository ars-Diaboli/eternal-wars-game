"""Waterline scenery in the rural timber atlas. +Z faces the viewer, Y=0 is the tide."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import bark, radial, vec
from rural_vehicles import beam, dark, iron, oak, turned
from scenery_parts import unit, up
from stone_scenery import ashlar, block, bone, slate

X, Z = vec([1., 0., 0.]), vec([0., 0., 1.])
sedge = vec([.208, .302, .074])
peat = vec([.081, .054, .034])
rush = vec([.486, .322, .133])
plank = vec([.298, .192, .105])
cord = vec([.436, .303, .165])


def rushes(p, x, z, height, count=10):
    """Split leaves with swept tips. A few dark seed heads rise above the sward."""
    u = p.rng.uniform
    for i in range(count):
        d = radial(i*2.4)
        foot = vec([x, -.12, z])+d*u(.019, .096)
        h = height*u(.48, .93)+.12
        if not i%4:
            tip = foot+up*(height*u(.76, 1.04)+.12)+d*.069+X*.032
            p.stem(foot, tip, .009, rush, 4, .005)
            p.stem(tip-up*.067, tip+up*.026, .016, bark, 6, .011, True)
        for j in range(3):
            along = radial(i*2.4+j*.81)
            mid = foot+up*h*u(.51, .77)+along*.049
            width = np.cross(up, along)*u(.011, .024)
            end = mid+up*h*u(-.21, .53)+along*u(.046, .124)+X*.038
            tint = (rush if (3*i+j)%5 == 0 else sedge)*u(.66, 1.43)
            p.face([foot-width*.6, mid-width, mid+width, foot+width*.6], tint*.63)
            p.face([mid-width, end, mid+width], tint)


def pollard(p):
    """The cut crown has a swollen rim. Regrowth issues from the outside of each cut."""
    u = p.rng.uniform
    crown = vec([.029, .48, .002])
    turned(p, vec([-.053, -.20, .06]), unit(vec([.082, .68, -.058])),
           [(0, .182), (.27, .146), (.47, .086), (.59, .124), (.676, .159), (.707, .118)],
           bark, 10, True)
    p.rock(-.019, -.033, .167, .159, .028, "round")
    for i in range(7):
        a = i*2.4
        d = radial(a)
        heel = d*.162+up*u(.069, .159)
        p.stem(crown-up*.24+d*.051, heel, .04, bark, 5, .068)
        knee = d*u(.198, .247)+up*.019
        p.stem(heel, knee, .069, plank*.64, 6, .046)
        p.stem(knee, d*u(.26, .351)-up*.091, .048, dark, 5, .013)
        p.tuft(heel-d*.007, vec([.065, .035, .047]), sedge*.61, 5, 2, .22)
        axis = unit(d+up*u(.81, 2.19))
        end = crown+d*u(.121, .185)+up*u(.044, .111)
        p.stem(crown+d*.063-up*.041, end, .057, plank, 6, .043, True)
        p.stem(end, end+axis*.005, .029, dark, 5, .027, True)
        for j in range(3 if i != 4 else 0):
            base = end+radial(a+j*2.34)*.035-axis*.024
            leader = unit(radial(a+(j-1)*1.03)+up*u(.51, 3.46))
            bend = base+leader*u(.102, .172)+up*.031
            tip = bend+unit(leader+X*.33-up*.43)*u(.084, .181)+up*.039
            p.stem(base, bend, .014, bark, 4, .009)
            p.stem(bend, tip, .009, bark, 3, .003)
            for k in range(11):
                start = bend+(tip-bend)*k/11
                leaf = (radial(a+2.4*k)-up*1.23+leader*.75)*u(.049, .096)
                mid = start+leaf*.54+up*.029
                width = unit(np.cross(leaf, up))*u(.011, .024)
                p.face([start, mid-width, start+leaf, mid+width], sedge*u(.46, 1.35))
    rushes(p, -.187, .116, .311, 5)


def shells(p, midden):
    """Drape shells over the bank rather than scattering flat fans on a level plane."""
    u = p.rng.uniform

    def bed(x, z):
        v = z if midden else z-.121*((x/.4)**2-.39)
        r2 = (x/.4)**2+(v/(.337 if midden else .264))**2
        y = (.211 if midden else .108)*(1-r2)+.024*sin(x*15+z*16)
        return vec([x, y, z])

    last = []
    for r in (1.064, 1, .81, .59, .33, .09):
        row = []
        for i in range(16):
            a = i*tau/16
            x = .394*r*cos(a)*(.96+.069*sin(3*a))
            z = .337*r*sin(a) if midden else .264*r*sin(a)+.121*((x/.4)**2-.39)
            row.append(bed(x, z) if last else vec([x, -.251, z]))
        if last:
            for i, t in enumerate(row):
                tone = ashlar*u(.33, .56) if i%3 else slate*.61
                p.face([last[i-1], row[i-1], t, last[i]], tone)
        last = row
    for i, t in enumerate(last):
        p.face([last[i-1], bed(0, 0), t], ashlar*.45)

    def shell(x, z, a, length, fan):
        tint = bone*u(.57, 1.09) if fan else slate*u(.38, .92)
        hinge = bed(x, z)-up*.009
        sectors = 8 if fan else 4
        for j in range(sectors+1):
            t = j/sectors
            angle = a+(1.94 if fan else .96)*(t-.5)
            d = radial(angle)*length*(.71+.29*sin(t*tau*.5))
            lip = bed(x+d[0], z+d[2])+up*(.004 if fan else -.011)
            lip += up*length*(.17*sin(t*tau*.5)+.04*(-1)**j)
            ridge = (hinge+lip)/2+up*length*(.18+.21*sin(t*tau*.5)+.071*(-1)**j)
            if j:
                shade = tint*(.83+.17*(-1)**j)
                p.face([hinge, ridge, prev], shade*.82)
                p.face([prev, ridge, lip, rim], shade)
            prev, rim = ridge, lip

    for i in range(40 if midden else 33):
        a = i*2.4
        r = (i/(49 if midden else 42))**.61
        x = .349*r*cos(a)
        z = .29*r*sin(a) if midden else .207*r*sin(a)+.113*((x/.4)**2-.39)
        shell(x, z, a+u(-2.2, 2.2), u(.096, .151), i%(4 if midden else 2) != 0)
    rushes(p, -.138, -.096, .335 if midden else .345, 7)


def kerb(p):
    """The outer course stands proud at one end and slips into the channel at the other."""
    u = p.rng.uniform
    for i in range(7):
        x = .243*(i-3)
        sink = .199*(i/6)**1.4
        for j in (-1, 0, 1):
            z = j*.194+.019*sin(i)
            high = .144-sink+u(-.026, .023)
            if j == -1:
                high += .112
            if (i, j) in ((4, 1), (3, 0), (1, 1)):
                high -= .073
                z += .047
            block(p, x, -.199, z, .24, high+.199, .188,
                  slate if j == -1 else ashlar*.74, u(-.12, .12), u(-.038, .019))
            if high > .012 and (i+j)%3 == 0:
                for k in range(4):
                    p.tuft(vec([x+.081, high, z+.04*k-.068]), vec([.065, .027, .046]),
                           sedge*u(.41, .83), 5, 2, .28)
    for i in range(9):
        x = (i-4)*.166
        p.rock(x, .298, u(.078, .145), .102, .028+.047*cos(i*3), "block", .029, i, sides=6)
    rushes(p, -.444, -.312, .442)
    rushes(p, .42, .075, .248, 8)


def kiln(p):
    """Soot-dark firebox, a fallen throat and a broken band of vitrified brick."""
    u = p.rng.uniform
    clay = vec([.371, .149, .077])
    for j in range(6):
        count = 19
        for i in range(count):
            a = (i+.5*(j%2))*tau/count
            if j > 2.44-2.27*sin(a)+.54*sin(3*a+.66) or sin(a) > .934 and j > 0:
                continue
            r = .61-.011*j+u(-.012, .012)
            high = -.223+j*.129-.046*cos(a)
            block(p, r*cos(a), high, r*sin(a), r*.331, .134, .198,
                  clay*u(.53, 1.24), tau/4-a+u(-.045, .045), u(-.025, .02))
            if j > 1:
                block(p, (r-.118)*cos(a), high, (r-.118)*sin(a), .165, .13, .045,
                      peat*.71, tau/4-a)
    for i in range(12):
        x = u(-.433, .18)
        z = u(.258, .667)
        block(p, x, -.073, z, .205, u(.11, .219), .143, clay*.65, u(0, tau), u(-.083, .032))
    for j in range(4):
        p.rock(-.555+j*.126, .298+.074*j, .203, .181, u(.034, .168), "round")
    rushes(p, .285, .321, .66, 16)
    rushes(p, -.501, -.421, .381, 8)


def coil(p, x, y, z, radius):
    """Unwind the outer turn across the deck."""
    last = None
    for t in np.linspace(0, 4.04, 53):
        r = radius*(.42+.18*t)
        point = vec([x+r*cos(t*tau), y+.014+.007*sin(t*4.8), z+.88*r*sin(t*tau)])
        if last is not None:
            p.stem(last, point, .015, cord, 5)
        last = point


def stage(p, x, z, count, length, y=.237, bed=-.329):
    """Deck boards sit across the beams and the piles bear the beams."""
    u = p.rng.uniform
    span = (count-1)*.067
    across = length*.386
    for s in (-1, 1):
        v = z+s*across
        beam(p, (x-span-.058, y-.065, v), (x+span+.058, y-.065, v), .088, .086, dark)
        for t in (-1, 1):
            a = x+t*span
            p.stem((a, bed, v), (a, y+u(.096, .163), v), .063, bark, 7, .049, True)
            beam(p, (a, y-.297, v), (a-t*span*.61, y-.07, v), .046, .078, plank*.71)
            for k in range(2):
                p.hoop(vec([a, y+.042+.02*k, v]), .055, .013, cord, 9)
    for i in range(count):
        a = x+i*.134-span
        b = y+u(-.006, .007)
        beam(p, (a, b, z-length*u(.478, .524)), (a+u(-.009, .009), b, z+length*u(.464, .514)),
             u(.116, .132), .054, plank*u(.57, 1.24))
        for t in (-1, 1):
            if 0 < i < count-1:
                p.stem((a, b+.024, z+t*across), (a, b+.031, z+t*across), .014, iron, 5, cap=True)


def pier(p):
    u = p.rng.uniform
    stage(p, -.399, 0, 6, 1.164)
    coil(p, -.413, .263, -.061, .167)
    for s in (-1, 1):
        z = s*.447
        beam(p, (-.109, .17, z), (.703, -.15, z), .093, .107, dark)
        p.stem((.689, -.336, z), (.813, .559, z-.094), .087, bark, 8, .065, True)
        for j in range(3):
            p.hoop(vec([.791, .384+.026*j, z-.079]), .067, .015, cord, 10)
        # One rail falls with the deck, the second is torn free at the collapsed span.
        a = vec([-.736, .522, z])
        b = vec([-.079, .421 if s > 0 else .293, z])
        beam(p, a-up*.36, a+up*.028, .077, .081, dark)
        beam(p, b-up*.201, b+up*.074, .059, .082, bark)
        beam(p, a, b, .053, .071, plank*.8)
        if s < 0:
            beam(p, b, (.511, -.037, z-.053), .044, .073, oak)
        rushes(p, .193, s*.496, .366, 15)
    for i in range(6):
        x, y = .051+i*.128, .184-i*.05
        if i not in (2, 4):
            beam(p, (x, y, -.547), (x+u(-.027, .027), y-u(0, .021), .547), .116, .056,
                 plank*u(.62, 1.12))
            continue
        for sign in (-1, 1):
            end = vec([x+u(-.046, .046), y-u(.033, .068), u(.207, .376)*sign])
            beam(p, (x, y, .547*sign), end, .117, .057, plank*u(.62, 1.12))
            for k in range(3):
                splinter = end+X*.032*(k-1)
                p.stem(splinter, splinter-Z*u(.054, .123)*sign-up*.024, .015, plank, 4, .003)


def peat_stage(p):
    stage(p, -.284, 0, 8, 1.301, bed=-.25)
    u = p.rng.uniform
    for i in range(3):
        for j in range(4-i):
            for k in range(3):
                x = -.605+j*.186+.091*i
                z = k*.177-.374
                block(p, x, .261+i*.109, z, .181, .116, .164,
                      peat*u(.73, 1.78), u(-.1, .1), u(-.012, .012))
    # A hand-cut sod bed and the long, offset blade of a peat spade.
    for i in range(4):
        z = i*.314-.469
        block(p, .496, -.245, z, .479, .438-.049*(i%3), .329, peat, .027*sin(i), .021)
        p.rock(.63, z, .183, .205, .227, "block")
        rushes(p, .618, z, .559-.061*i, 9)
    foot = vec([.318, .171, .351])
    tip = vec([.045, .64, .291])
    direction = unit(tip-foot)
    beam(p, foot-up*.024, foot+direction*.187, .123, .033, iron)
    beam(p, foot+Z*.056, foot+direction*.135+Z*.056, .023, .087, iron)
    p.stem(foot+direction*.097, tip, .023, plank, 7)
    p.stem(tip-Z*.089, tip+Z*.089, .029, oak, 7, cap=True)
    for i in range(3):
        block(p, -.631+i*.226, .261, .24+.053*cos(i), .196, .107, .136, peat, u(-.67, .72))


def ladders(p):
    """Kelp folds over the ridge and twists into uneven ribbons as it dries."""
    u = p.rng.uniform
    for x in (-.742, .022, .753):
        for z in (-.24, .24):
            p.stem((x, -.257, z), (x, .751, -.17*z), .046, plank*.69, 7, .034, True)
        for i in range(3):
            p.hoop(vec([x, .566+i*.027, 0]), .058, .017, cord, 9)
    for j in range(4):
        y = .174+j*.153
        z = (.631-y)*.278+.039
        p.stem((-.812, y, z), (.811, y, z), .029, oak, 7, cap=True)
    for x in (-.695, .077):
        beam(p, (x, .068, -.136), (x+.626, .599, -.031), .039, .05, dark)
    for i in range(18):
        x = (i-8.5)*.081
        if i in (5, 6, 14):
            continue
        base = vec([x, .653, .043])
        for j in range(3):
            shade = vec([.133, .143, .038]) if j else vec([.199, .085, .037])
            tone = shade*u(.49, 1.52)
            length = u(.24, .588)
            phase = i+j*1.72
            last = (base-X*.014-Z*.048-up*.109, base+X*.014-Z*.048-up*.109)
            for k in range(8):
                t = k/7
                spin = phase+5.3*t
                point = base+vec([.033*sin(spin)+.022*(j-1), .035-length*t,
                                  .039+length*t*.251+.029*cos(spin*1.73)])
                half = radial(.83*sin(spin))*u(.015, .034)*(1-.83*t**5)
                p.face([*last, point+half, point-half], tone*(1.12-.43*t))
                last = point-half, point+half


def raft(p):
    u = p.rng.uniform
    for i in range(9):
        z = (i-4)*.068
        turned(p, vec([u(-.782, -.687), .06, z]), X,
               [(0, .041), (u(1.43, 1.52), .038)], plank*u(.6, 1.13), 7, True)
    for x in (-.484, .445):
        beam(p, (x, .11, -.323), (x, .11, .326), .061, .043, dark)
        for i in range(9):
            z = (i-4)*.068
            for sign in (-1, 1):
                p.stem((x-.043, .092, z-sign*.03), (x+.043, .138, z+sign*.03), .01, cord, 4)
    for i in range(3):
        centre = vec([-.135, .208+.146*(i//2), -.034+.098*(-1)**i if i < 2 else -.034])
        # Each sheaf swells beyond its bindings. The outer reeds splay at the cut ends.
        turned(p, centre-X*.356, X, [(0, .049), (.71, .049)], rush*.65, 6, True)
        for j in range(11):
            a = tau*j/11
            d = Z*cos(a)+up*sin(a)
            origin = centre+d*.062
            a, b = origin-X*u(.327, .401)+d*.012, origin+X*u(.329, .418)+d*.021
            turned(p, a, unit(b-a), [(0, .024), (np.linalg.norm(b-a), .022)], rush*u(.55, 1.41), 5, True)
        for x in (-.247, .222):
            turned(p, centre+X*x, X, [(0, .089), (.044, .089)], dark, 11)
    coil(p, .595, .104, .082, .119)
    beam(p, (-.625, .128, .259), (.672, .418, .032), .042, .046, oak)
    beam(p, (.54, .39, .061), (.812, .484, .009), .132, .04, plank)


def weir(p):
    """Staked, woven wings feed a split-willow trap with a second funnel inside the mouth."""
    u = p.rng.uniform
    for s in (-1, 1):
        poles = []
        for i in range(12):
            t = i/11
            base = vec([s*(.779-.677*t+.058*sin(t*5)), -.175, -.654+1.031*t])
            tip = base+vec([u(-.039, .05), u(.545, .652), u(-.049, .041)])
            poles.append((base, tip))
            p.stem(base, tip, .035, bark, 6, .024, True)
            if i%5 == 0:
                for k in range(2):
                    p.hoop(tip-up*(.077+.029*k), .031, .014, cord, 8)
        offset = vec([s*.027, 0, .018])
        for j in range(9):
            previous = None
            for i, (foot, tip) in enumerate(poles):
                pos = foot+(tip-foot)*(.211+j*.078)+offset*(-1)**(j+i)
                if i:
                    p.stem(previous, pos, .018, plank*u(.63, 1.14), 4)
                previous = pos
    origin = vec([0., .163, .211])
    turns = [(0, .096), (.232, .231), (.419, .213), (.598, .136)]
    for h, r in turns:
        turned(p, origin+Z*h, Z, [(0, r+.009), (.031, r+.009)], bark, 16)
    for i in range(25):
        a = i*tau/25
        d = X*cos(a)+up*sin(a)
        end = origin+d*.035+Z*.193
        for h, r in turns:
            pos = origin+d*r+Z*(h+.018)
            p.stem(end, pos, .014, cord*u(.63, 1.24), 4)
            end = pos
    for i in range(7):
        x = i*.039-.117
        r = (.136**2-x*x)**.5
        p.stem(origin+X*x+Z*.607-up*r, origin+X*x+Z*.607+up*r, .013, plank, 4)
    rushes(p, -.651, -.524, .401)


def keel(p):
    """Bleached ribs flare out from the keel. The near side has lost its upper strakes."""
    u = p.rng.uniform

    def frame(t, h, side):
        beam_width = (.614-.531*t*t)*(.95-.08*max(0, t))
        return vec([1.173*t, .062+.531*h*h+.124*t*t,
                    side*beam_width*(1.381*h-.39*h*h)+.061*h])

    for i in range(12):
        t = i/6-1
        beam(p, frame(t, 0, 0), frame(t+1/6, 0, 0), .154, .172, dark)
    for s in (-1, 1):
        for i in range(11):
            t = (i-5)/5
            top = u(.591, 1.031) if s == 1 else u(.824, 1.019)
            colour = plank*u(.61, 1.17)
            foot = frame(t, 0, s)
            for h in (.279, .554, top):
                end = frame(t, h, s)
                beam(p, foot, end, .074, .089, colour)
                foot = end
            for k in range(4):
                splinter = foot+X*u(-.027, .027)+Z*u(-.019, .019)
                p.stem(splinter-up*.033, splinter+up*u(.029, .139)+Z*.014*s, .017, colour, 4, .003)
            if i == 10:
                continue
            for row, h in enumerate((.39, .581, .722, .84, .963)):
                if row >= (2 if s == 1 else 5) or s == 1 and i in (3, 4, 6) or i+row > 11:
                    break
                a = frame(t, h, s)+Z*.045*s
                b = frame(t+.2, h, s)+Z*.045*s
                beam(p, a, b, .053, .103, colour)
                p.stem(a, a+Z*.033*s, .012, iron, 5, cap=True)
    for s in (-1, 1):
        bow = frame(s, 0, 0)
        knee = bow+vec([s*.138, .317, 0])
        tip = knee+vec([s*.067, .409 if s > 0 else .094, .013])
        beam(p, bow-up*.094, knee, .191, .123, bark)
        beam(p, knee, tip, .142, .109, plank)
        beam(p, bow-X*.187*s, knee, .087, .112, dark)
    for z in (-.194, .192):
        beam(p, (-.652, .157, z), (.41, .083, z), .137, .055, plank)
    p.rock(.261, .062, .508, .314, .046, "round", base=-.148)
    rushes(p, -.826, .271, .465, 13)
    rushes(p, .345, -.106, .354, 10)


def house(p):
    """A closed, soot-stained gable with an overlapping reed roof and an eel rack on the apron."""
    u = p.rng.uniform
    stage(p, -.384, 0, 12, 1.362, bed=-.279)
    stage(p, .767, .201, 5, .744, bed=-.279)
    p.box(-.393, .256, -.169, 1.437, .649, .789, dark)
    for x in (-1.107, .317):
        for i in range(8):
            z = -.51+.1*i
            beam(p, (x, .266, z), (x, 1.31-abs(z+.16)*.86, z), .099, .039, plank*u(.63, .97))
        beam(p, (x, .908, -.596), (x, .908, .26), .068, .069, dark)
    for s in (-1, 1):
        z = -.169+s*.401
        for i in range(13):
            x = -1.059+.111*i
            beam(p, (x, .262, z), (x, .894, z), .109, .032, plank*u(.63, .97))
        for x in (-1.099, -.701, -.319, .318):
            p.box(x, .247, z, .074, .71, .073, dark)
        p.box(-.395, .809, z, 1.483, .067, .081, bark)
        # Thatch overlaps down the pitch. Stagger the butts along each exposed edge.
        for j in range(4):
            h = j*.138
            for i in range(17):
                x = -1.181+i*.099
                a = vec([x, 1.375-.868*h-.018*j, -.169+s*h])
                b = a+vec([u(-.016, .016), u(-.216, -.182), s*.229])
                beam(p, a, b, .112, .091, rush*u(.62, 1.07))
                for k in range(3 if j == 3 else 1):
                    tip = b+X*u(-.049, .049)+up*.021
                    p.stem(tip+up*.067-Z*.083*s, tip+Z*.029*s-up*u(.036, .107),
                           .013, rush*u(.61, .97), 4, .004)
        for j in (1, 3):
            h = j*.138
            p.box(-.394, 1.426-.973*h, -.169+s*(h+.038), 1.764, .032, .046, dark)
    beam(p, (-1.294, 1.417, -.169), (.501, 1.417, -.169), .139, .069, bark)
    # Louvered smoking vents and cross-braced plank door.
    for x in (-.902, -.491):
        p.box(x, .504, .257, .249, .246, .033, iron*.37)
        for i in range(4):
            p.box(x, .518+i*.066, .284, .259, .031, .053, plank)
    for i in range(4):
        p.box(-.146+.084*i, .257, .275, .08, .516, .041, oak*u(.68, 1.12))
    beam(p, (-.172, .28, .302), (.132, .727, .302), .039, .047, dark)
    for i in range(4):
        block(p, -.814, 1.072+i*.118, -.359, .268, .123, .256, vec([.237, .113, .067]))
    block(p, -.816, 1.546, -.359, .322, .063, .302, slate*.77)
    p.box(-.816, 1.602, -.359, .189, .012, .169, iron*.31)
    for x in (.568, .959):
        beam(p, (x, .263, .201), (x, .751, .201), .046, .058, bark)
    beam(p, (.531, .723, .201), (1.001, .723, .201), .046, .048, plank)
    for i in range(7):
        x = .619+i*.047
        root = vec([x, .73, .224])
        bend = root+vec([.011*sin(i), -.18, .017])
        p.stem(root, bend, .019, dark, 6, .017)
        p.stem(bend, bend+vec([.029, u(-.18, -.07), .024]), .017, bark, 5, .003)
    for i in range(3):
        for j in range(3-i):
            q = vec([-.887, .306+.077*i, .365+.093*j+.046*i])
            turned(p, q, X, [(0, .044), (u(.475, .547), .044)], bark, 7, True)
    rushes(p, .807, -.513, .617, 16)
    # Keep the new flue within the original height while retaining the depth of the piles.
    for i, (q, n, uv, tint) in enumerate(p.vertices):
        if q[1] > 0:
            p.vertices[i] = q*[1, .87, 1], unit(n/[1, .87, 1]), uv, tint


def build(p, kind):
    p.colours = np.array([peat, [.183, .157, .109], [.163, .191, .078]])
    if kind in ("bar", "midden"):
        shells(p, kind == "midden")
    else:
        recipes = {"pollard": pollard, "kerb": kerb, "kiln": kiln, "pier": pier,
                   "peat": peat_stage, "ladders": ladders, "raft": raft, "weir": weir,
                   "keel": keel, "house": house}
        recipes[kind](p)
