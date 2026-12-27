"""Stage the authored arid, cursed and northern scenery from the live catalog."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from desert_parts import desert_tower, heath, lime, melon, palm, sand, waterwheel
from farm_scenery import bark, radial, soil, vec
from landscape_details import (arch, assemble_catalog, channel, clay, forward, rush, side,
                               soot, stand, umber, wet)
from landscape_finish import bank, grass, scree, spray
from rural_vehicles import beam, dark, iron, oak, rope, turned
from scenery_parts import unit, up
from stone_scenery import ashlar, block, bone, curtain, debris, slate, vine
from woodland_parts import blade, branch, litter, moss, rust

brass = vec([.471, .282, .091])
basalt = vec([.153, .13, .146])
ice = vec([.564, .644, .686])


def ring(p, centre, radius, height, count, colour, gap=0):
    """Split stone curb or foundation with chipped joints and gaps."""
    for i in range(count-gap):
        a = i*tau/count
        x, y, z = centre+radial(a)*radius
        block(p, x, y, z, radius*5.96/count, height*p.rng.uniform(.78, 1.14),
              min(radius*.52, .177), colour, tau/4-a, .012*sin(i))


def snag(p, pos, size, fruit=False):
    """A wind-killed orchard tree with pollard scars, thorns and occasional shrivelled pears."""
    d = radial(p.rng.uniform(0, tau))
    top = pos+(up*.617+d*.114)*size
    branch(p, [pos, pos+up*.196*size, top-d*.16*size-up*.193*size, top],
           np.array([.114, .076, .071, .052])*size, bark, 7, True)
    for i in range(5):
        a = i*2.4
        start = top-up*size*(i%3)*.094
        fork = start+size*(radial(a)*.247+up*(.11+.072*sin(a)))
        tip = fork+size*(up*.212+radial(a+.63)*.153)
        branch(p, [start, fork, tip], np.array([.044, .026, .007])*size, dark*1.52, 5)
        for j in range(3):
            end = fork+(up*.126+radial(a-.81+j*.687)*.15)*size
            p.stem(fork, end, size*.019, bark, 4, .005)
            p.stem(end, end+size*(up*.11+radial(a+j)*.08), .011, dark, 3, .003)
            if fruit and j == 1:
                p.tuft(end-up*.056, [.047, .072, .043], rust*.64, 6, 3, .31)
                spray(p, tip, radial(a)-up*.32, size*.179, heath, 7)
        p.stem(pos+up*.166*size, pos+radial(a)*size*.206, .065*size, bark, 5, .012)


def dryland(p, kind):
    rng = p.rng
    if kind == "qanat":
        ring(p, up*0, .282, .172, 10, sand)
        for i in range(-3, 4):
            z = i*.076
            r = (.305**2-z*z)**.5
            beam(p, (-r, .176, z), (r-.048*(i == 2), .177+.009*sin(i), z), .07, .047, bark*rng.uniform(.63, 1.41))
        for x in (-.148, .148):
            beam(p, (x, .21, -.29), (x+.023, .203, .29), .042, .046, iron)
        bank(p, -.213, .156, .18, .233, .107, clay)
        scree(p, vec([-.23, .017, .227]), .192, 10)
        grass(p, vec([-.252, .021, .24]), .152)
    elif kind == "salt":
        # A fractured crust rising from darker evaporite-stained mud.
        bank(p, 0, 0, .353, .278, .08, umber)
        p.colours = vec([clay, lime, bone])
        for i in range(13):
            d = radial(i*2.4)*.085*i**.5
            r = rng.uniform(.097, .152)
            p.rock(d[0], d[2], r, r*.74, (.192-.011*i)*rng.uniform(.75, 1.07),
                   "block", .039, i, sides=7)
        debris(p, -.051, .059, .314, 13, bone)
    elif kind == "gourd":
        bank(p, 0, 0, .344, .267, .063, soil)
        melon(p, up*.01, .543)
        litter(p, up*.006, .416, 27)
    elif kind == "plum":
        snag(p, up*0, .927)
        bank(p, .074, 0, .246, .194, .049, sand)
        litter(p, up*.009, .39, 38)
    elif kind == "pack":
        for x in (-.49, .053, .544):
            for z in (-.166, .166):
                for sign in (-1, 1):
                    beam(p, (x-.223*sign, 0, z), (x+.167*sign, .412, z), .033, .047, oak)
                beam(p, (x-.201, .267, z), (x+.187, .26, z), .046, .037, bark)
            for dx in (-.134, .136):
                beam(p, (x+dx, .368, -.199), (x+dx, .371, .199), .057, .069, dark)
            for j in range(4):
                p.tuft([x, .173+j*.055, .061], [.178, .062, .24], (rust if j%2 else rope)*.68, 9, 4)
            for dx in (-.079, .083):
                for z in (-.172, .223):
                    p.stem((x+dx, .376, .052), (x+dx, .328, z), .015, rope, 4)
    elif kind == "gate":
        channel(p, -.847*side+up*.112, .807*side+up*.102, .398, sand, wet*.67)
        for z in (-.237, .237):
            curtain(p, [1, 1, 2, 2, 1, 1], -.741, z, .283, .141, .169, sand)
            beam(p, (0, 0, z), (.028, .758, z), .104, .094, dark)
        for i in range(5):
            beam(p, (0, .143+i*.077, -.214), (0, .143+i*.077, .214), .072, .068, oak)
        beam(p, (0, .701, -.315), (0, .701, .315), .098, .069, bark)
        p.stem((0, .411, 0), (0, .916, 0), .024, iron, 8)
        p.hoop(up*.898, .112, .022, iron, 14)
        bank(p, -.447, 0, .418, .271, .155, clay)
    elif kind in ("wash", "ribs", "fan"):
        p.colours = vec([clay, sand, lime])
        if kind == "fan":
            for i in range(9):
                a = .624+i*.231
                # Break the radial symmetry with two larger tongues of gravel.
                for j in range(6 if i in (2, 5) else rng.randrange(3, 6)):
                    q = radial(a)*(.256+.217*j)+vec([0, .01, -.684])
                    r = (.139-.017*j)*rng.uniform(.524, 1.16)
                    q += radial(i+j*2.4)*.073
                    p.tuft(q, [r, r*.573, r*1.38], sand*rng.uniform(.41, 1.36), 7, 3, .37)
                    scree(p, q, r*2.08, 4)
                bank(p, cos(a)*.583, sin(a)*.583-.684, .389, .446, .066, clay)
        else:
            for i in range(12):
                x = (i%6-2.5)*.291
                z = (.227 if i < 6 else -.227)+.082*sin(x*5)
                h = .157+.137*cos(i*1.31)**2
                if kind == "ribs":
                    p.rock(x, z*.74, .319, .121, h*rng.uniform(1.59, 2.63), "fin", .241, .46, sides=8)
                    bank(p, x-.138, z*.72, .293, .152, h*.46, sand)
                    scree(p, vec([x-.087, .016, z]), .18, 5)
                else:
                    z += .048*cos(i*2.41)
                    p.rock(x, z, .238, .158, h*.71, "strata" if i%3 else "block",
                           -.068, rng.uniform(-.26, .21), sides=7)
                    scree(p, vec([x, .013, z*.34]), .172, 4)
                    if i%3 == 1:
                        bank(p, x, z*1.28, .225, .128, h*.52, clay)
    elif kind == "pillars":
        for i, h in enumerate([.324, .986, .747, .254, .565]):
            pos = vec([(i-2)*.351, 0, .048*sin(i)])
            turned(p, pos, unit(up+side*.074*sin(i*1.83)),
                   [(0, .165), (.121, .166), (.158, .113), (h, .097), (h+.083, .149)], sand, 12, True)
            bank(p, pos[0], pos[2]+.086, .291, .233, .106+.133*cos(i)**2, clay)
            if i == 1:
                block(p, pos[0], h+.077, pos[2], .368, .11, .339, lime, -.161)
        debris(p, .32, .073, .394, 21, sand)
    elif kind == "wheel":
        waterwheel(p, up*.428, .407, True)
        for i in range(11):
            q = radial(i*2.4)*.281+side*rng.uniform(-.467, .467)
            beam(p, q+up*.047, q+vec([.334, .072, .054]), .067, .055, bark)
        bank(p, -.279, 0, .42, .306, .172, sand)
    elif kind == "vine":
        for x in (-.58, .48):
            beam(p, (x, 0, -.149), (x+.04, .81, -.038), .056, .064, bark)
        for y in (.378, .646):
            beam(p, (-.798, y, -.062), (.831, y+.044, -.038), .038, .046, dark)
        for x in (-.686, .027, .757):
            snag(p, side*x, .54)
        for dx in (-.136, .136):
            beam(p, (dx-.376, 0, .241), (dx+.202, .717, 0), .043, .047, oak)
        for i in range(6):
            p.box(-.34+.1*i, .044+.123*i, .229-.042*i, .34, .041, .046, bark)
    elif kind in ("melons", "grove"):
        channel(p, vec([0, .117, -.88]), vec([0, .117, .88]), .189, clay, wet)
        for s in (-1, 1):
            for i in range(3):
                q = vec([.433*s, 0., (i-1)*.517])
                bank(p, q[0], q[2], .354, .211, .095, soil)
                if kind == "melons":
                    melon(p, q+up*.026, .52)
                else:
                    palm(p, q, rng.uniform(.791, 1.359))
            for z in np.linspace(-.743, .715, 9):
                grass(p, vec([.178*s, 0., z]), .143)
    elif kind == "noria":
        waterwheel(p, up*.772, .631, False)
        for s in (-1, 1):
            z = .292*s
            for x in (-.391, .391):
                beam(p, (x, 0, z), (0, .896, z), .101, .097, bark)
            p.box(0, .723, z, .44, .101, .233, oak)
            channel(p, vec([-.859, .203, s*.51]), vec([.859, .203, s*.51]), .291, sand, wet)
            curtain(p, [1, 1, 1, 1, 1, 1, 1], -.759, s*.739, .248, .197, .15, sand)
        channel(p, vec([-.671, .046, 0]), vec([.671, .046, 0]), .312, clay, wet)
    elif kind == "brick":
        for j in range(7):
            for i in range(6):
                x, z = (i-2.5)*.278, (j-3)*.228
                for k in range(3 if j < 2 else 1):
                    block(p, x, .076*k, z, .265, .081, .193, clay*rng.uniform(.75, 1.26), rng.uniform(-.061, .061))
        for j in range(3):
            bank(p, .645, .626, .323, .266, .077+j*.057, sand)
    elif kind == "ram":
        for x in (-.514, .523):
            for z in (-.437, .437):
                beam(p, (x, 0, z), (x, .93 if x < 0 else .498, 0), .107, .122, dark)
                p.box(0, .133, z, 1.437, .114, .139, oak)
                turned(p, vec([x, .153, z]), forward, [(-.078, .176), (.087, .176)], bark, 12, True)
        for i in range(9):
            x = -.724+i*.154
            for s in (-1, 1):
                if i+s not in (2, 4, 7):
                    beam(p, (x, .847-x*.426, 0), (x, .369-x*.331, .577*s), .127, .064, bark*rng.uniform(.57, 1.33))
        p.stem((-.943, .39, 0), (.919, .189, .051), .121, oak, 13, .154, True)
        for x in (-.514, .523):
            for z in (-.124, .148):
                for j in range(3):
                    q = vec([x+.031*j, .281-x*.108, z])
                    p.stem(q, (x, .847-x*.426, 0), .017, rope*.71, 5)
                    p.stem(q, (x+.029*j, .139-x*.108, .011), .017, rope*.64, 5)
        for i in range(7):
            q = vec([rng.uniform(-.67, .53), .064, rng.choice([-.665, .713])])
            beam(p, q, q+vec([.289, .019, .073*sin(i)]), .06, .033, oak)
        for j in range(3):
            turned(p, vec([.68+j*.106, .214, .045]), side, [(-.033, .161), (.032, .173)], iron, 11)
        debris(p, .649, .515, .292, 19, basalt)
    elif kind in ("oasis", "citadel", "granary"):
        court = kind == "oasis"
        if kind == "granary":
            for i in range(7):
                z = (i-3)*.207
                arch(p, vec([-.516, .351, z]), .496, .213, umber, 15, max(0, 3-i)*3)
            for x in (-.992, -.059):
                curtain(p, [2, 2, 1, 2, 2, 2, 2], x, .644, .209, .185, .223, soot, tau/4)
            for i in range(9):
                q = vec([.261+(i%3)*.286, 0, (i//3-1)*.349+.051*cos(i*2)])
                turned(p, q, up, [(0, .076), (.136, .157), (.294, .081), (.323, .092), (.339, .064)], clay*.67, 9)
        else:
            desert_tower(p, -.914, -.351, 1.147, court)
            desert_tower(p, .973, -.301, .827, court)
            curtain(p, [4, 5, 5, 4, 3, 4, 5, 3], -.753, -.557, .221, .164, .224, sand)
            if court:
                palm(p, vec([.632, 0., .389]), 1.148)
                ring(p, up*0, .287, .196, 11, lime)
                p.tuft(up*.113, [.234, .043, .237], wet, 12, 3)
                for i in range(7):
                    x = -.979+i*.142
                    beam(p, (x, .886, -.452), (x, .635, .472), .151, .048, (rust if i%3 else lime)*.77)
                for x in (-.92, -.16):
                    p.stem((x, 0, .447), (x, .697, .461), .046, dark, 7, cap=True)
            else:
                curtain(p, [3, 5, 4, 2, 1, 2, 3, 4, 6, 5], -1.004, .324, .228, .148, .317, sand)
                arch(p, vec([.131, .327, .387]), .281, .298, lime, 12, 3)
        for j in range(7):
            x = rng.uniform(-1.04, 1.04)
            z = rng.uniform(.104, .63)
            bank(p, x, z, .471, .248, rng.uniform(.091, .318)*(.41 if court else 1), sand)
            debris(p, x, z, .213, 7, clay)
    else:
        raise ValueError(kind)


def thorn(p, start, radius, height, count=3):
    """Barbed canes winding up a broken wall, monument or bowl."""
    for j in range(count):
        q = start+radial(j*2.4)*radius
        for i in range(1, 10):
            d = radial(j*2.4+i*.473)
            end = start+up*height*i/9+d*radius*(.984+.173*sin(i+j))
            p.stem(q, end, .019, dark, 4, .013)
            spur = end+d*p.rng.uniform(.041, .118)+up*.056
            p.stem(end, spur, .013, bark, 3, .002)
            if i%3 == 0:
                blade(p, spur, spur+d*.089-up*.074, .034, heath)
            q = end


def marker(p, x, z, h, lean):
    """Carved stela with a missing shoulder and a dark recessed tablet."""
    for dx, w in [(-.081, .173), (.098, .148)]:
        top = h*(.76 if dx > 0 else .98)
        block(p, x+dx, 0, z, w, top, .121, slate, -.03, lean+dx*.17)
        block(p, x+dx+lean+dx*.17, top-.017, z, w+.04, .058, .164, ashlar, -.021, .011)
        if dx < 0:
            beam(p, (x+dx+lean*.19, h*.29, z+.067),
                 (x+dx+lean*.7-.013, h*.78, z+.067), .019, .089, basalt)
            for i in range(4):
                p.box(x+dx+lean*(.4+i*.081), h*(.43+.074*i), z+.081, .066, .009, .008, ashlar)
    block(p, x, 0, z, .512, .091, .246, basalt)
    bank(p, x-.021, z+.044, .24, .182, .073, soil)


def folds(p, x, y, z, width, length, tint):
    """Nailed cloth with torn points, loose pleats and a sag between fixings."""
    ends = [length*p.rng.uniform(.69, 1.12) for _ in range(13)]
    for i in range(12):
        def edge(j):
            t = j/12
            return [vec([x+width*(t-.5)+.043*sin(3*v)*v,
                         y-.062*sin(t*tau/2)-v*(length if v < 1 else ends[j]),
                         z+.047*sin(t*19+v*.39)+.089*v*v]) for v in (0, .24, .57, 1)]
        p.band(edge(i+1), edge(i), [unit(forward-side*.76*cos(i*1.6))]*4, tint*(.85+.22*sin(i)))


def forsaken(p, kind):
    rng = p.rng
    if kind == "marker":
        marker(p, 0, 0, .689, -.116)
        thorn(p, vec([-.028, 0, 0]), .192, .346, 2)
        debris(p, -.109, .069, .301, 14, slate)
    elif kind == "roses":
        block(p, 0, 0, 0, .433, .166, .437, basalt)
        turned(p, up*.158, unit(up-side*.119),
               [(0, .123), (.11, .073), (.278, .21), (.431, .166),
                (.457, .187), (.472, .153), (.363, .126)], slate, 17)
        thorn(p, vec([-.063, 0, 0]), .206, .735, 4)
        for i in range(7):
            q = radial((i%4)*2.4+(i+3)*.473)*.206+up*(.735*(i+3)/9)-side*.063
            p.tuft(q, [.046, .044, .042], rust*.67, 7, 3, .36)
    elif kind == "spring":
        p.colours = vec([rust*.61, basalt, slate])
        # A continuous pool edge meets the iron deposit. Overlapping domes left dry patches.
        edge = [vec([.281*cos(a), .082, .214*sin(a)]) for a in np.arange(19)*(tau/19)]
        shore = [q*[1.24, .33, 1.28] for q in edge]
        for i, point in enumerate(edge):
            p.face([up*.079, point, edge[i-1]], wet*.43)
            p.face([edge[i-1], point, shore[i], shore[i-1]], rust*.74)
        for i in range(10):
            a = tau*i/10
            x, z = .302*cos(a), .238*sin(a)
            r = rng.uniform(.094, .171)
            p.rock(x, z, r, .101, .141-.074*sin(a)+rng.uniform(-.023, .048),
                   "strata" if i%2 else "block", .047, -a, sides=7)
            if i in (0, 4, 6):
                grass(p, vec([x, .082, z]), .199)
                scree(p, vec([x, .008, z]), .178, 5)
    elif kind == "marl":
        p.colours = vec([soot, basalt, slate*.77])
        for i in range(10):
            x = (i//2-2)*.149
            z = (-1)**i*.146+.068*sin(7*x)
            p.rock(x, z, .14, .091, rng.uniform(.077, .201), "strata" if i%3 == 1 else "block",
                   .047, -.52*cos(7*x), sides=6)
            if i%2:
                scree(p, vec([x, .005, z-.134]), .093, 3)
            if i in (0, 7):
                bank(p, x, z*1.18, .139, .154, .059, soil)
                grass(p, vec([x, .036, z*1.49]), .138)
    elif kind == "pears":
        for i in range(3):
            x = (i-1)*.612
            snag(p, vec([x, 0., .063*cos(i*2)]), .783+.158*sin(i), True)
            bank(p, x, 0, .296, .179, .064, soil)
            litter(p, vec([x, .011, .102]), .217, 14)
    elif kind == "cloth":
        stand(p, 0, -.048, 1.473, .926)
        for i in range(4):
            x = (i-1.5)*.347
            folds(p, x, .946, .019, .318, rng.uniform(.494, .817), soot if i%3 else rust*.46)
            for dx in (-.122, .131):
                beam(p, (x+dx, .974, -.104), (x+dx, .932, .063), .037, .033, iron)
        for x in (-.73, .724):
            thorn(p, vec([x, 0, -.048]), .087, .539, 2)
    elif kind == "cage":
        for x, hs in [(-.702, [5, 6]), (.481, [4, 3])]:
            curtain(p, hs, x, -.043, .235, .167, .302, slate, lean=.009)
        for i in range(-4, 5):
            x = i*.117
            y = .984-x*.31
            base = .119 if i not in (0, 1) else .432
            p.stem((x, y, .069), (x, base, .061), .027, iron, 6)
            p.stem((x, base, .061), (x-.012, base-.134, .072), .055, iron, 4, .001)
        for j in range(4):
            beam(p, (-.573, .443+.236*j, .053), (.579, .112+.236*j, .066), .07, .049, iron)
        for j in range(5):
            block(p, j*.204-.412, 0, .114, .23, rng.uniform(.176, .321), .207, basalt, j)
        debris(p, .382, .133, .232, 15, slate)
    elif kind in ("paving", "drain"):
        drain = kind == "drain"
        for j in range(3):
            for i in range(7):
                x = (i-3)*.249
                z = (j-1)*.208
                if drain and j == 1:
                    continue
                h = .073+.115*(1+sin(i*1.87-.46*j))*.5
                block(p, x, 0, z, .243, h, .191, slate, .113*cos(i+j), -.026)
        if drain:
            channel(p, -.84*side+up*.041, .83*side+up*.041, .187, soot, wet*.51)
            for i in range(9):
                p.box(-.61+i*.078, .141, 0, .032, .027, .313, iron)
            debris(p, .319, 0, .228, 27, umber)
            thorn(p, side*.427, .12, .304)
        else:
            for j in range(4):
                path = [vec([-.823+.198*i, .093+.109*abs(sin(i+j)), .196*sin(.76*i+j)]) for i in range(9)]
                branch(p, path, np.linspace(.084, .021, 9), bark, 6)
            litter(p, vec([.487, .142, .102]), .249, 21)
    elif kind == "sunflowers":
        for i in range(12):
            base = vec([-.714+.278*(i%6), 0., .166*(-1)**(i//6)])
            d = radial(i*2.4)
            head = base+up*rng.uniform(.452, .784)+d*.088
            axis = unit(d*.486+forward-up*rng.uniform(.172, 1.37))
            p.stem(base, head, .022, bark, 5, .012)
            p.stem(head, head+axis*.104, .015, dark, 4, .021)
            for j in range(5):
                a = base+(head-base)*(.224+j*.127)
                blade(p, a, a+radial(j*2.4+i)*.151-up*.122, .061, heath*.8, .075)
            turned(p, head+axis*.104, axis, [(-.029, .042), (.013, .113), (.03, .088)], soot*.56, 10, True)
            right = unit(np.cross(axis, up))
            for j in range(11):
                a = j*tau/11
                b = right*cos(a)+np.cross(axis, right)*sin(a)
                q = head+axis*.118+b*.081
                p.face([q-right*.019, q+right*.022+axis*.011, q+b*.064-up*.033], rust*.56)
            grass(p, head-d*.088-up*(head[1]-.028), .111, 6)
    elif kind == "steps":
        for i in range(6):
            for j in range(4):
                x = (j-1.5)*.376
                block(p, x, 0, .671-i*.241, .379, .112*(i+1)-.087*abs(sin(j)), .249,
                      slate, rng.uniform(-.041, .046), -.044)
        for x in (-.614, .611):
            marker(p, x, -.649, 1.082, x*.134)
        curtain(p, [4, 7, 5, 6, 4, 5], -.517, -.683, .217, .154, .26, basalt)
        debris(p, .048, .526, .391, 24)
        thorn(p, vec([.546, .167, -.163]), .187, .882)
    elif kind == "fountain":
        ring(p, up*0, .642, .199, 21, slate, 3)
        p.tuft(up*.047, [.612, .077, .593], wet*.62, 18, 3, .081)
        for j, r in enumerate((.509, .323, .163)):
            turned(p, up*(.072+.307*j), unit(up-side*.052),
                   [(0, .119), (.225, .084), (.263, r*.71), (.386, r), (.418, r*.932), (.363, r*.834),
                    (.312, .072)], basalt if j == 1 else slate, 19)
        thorn(p, up*0, .212, 1.347, 6)
        for j in range(8):
            vine(p, .454*cos(j*2.4), .481, .451*sin(j*2.4), 4)
        debris(p, .313, .444, .34, 18)
    elif kind == "graves":
        for i in range(3):
            for j in range(2):
                marker(p, (i-1)*.519+.061*j, .153-.58*j, rng.uniform(.344, .709), rng.uniform(-.122, .163))
        for s in (-1, 1):
            curtain(p, [3, 3, 2, 1, 2, 2, 1], .812*s, .68, .221, .117, .143, basalt, tau/4)
            for i in range(7):
                p.stem((s*.811, .211, .68-.216*i), (s*.811, .547, .68-.216*i), .019, iron, 4, .003)
            thorn(p, vec([s*.762, 0, .491]), .143, .437, 2)
        curtain(p, [1, 2, 2, 1, 1, 1, 2, 2], -.71, .722, .202, .136, .175, slate)
        litter(p, vec([.129, .014, .453]), .327, 34)
    elif kind in ("arch", "hall"):
        hall = kind == "hall"
        centres = [-.624, .354] if hall else [0]
        for x in centres:
            z = -.514 if hall else -.047
            for sign in (-1, 1):
                u = x+sign*.358
                curtain(p, [5, 5], u-.068, z, .133, .148, .31, slate, lean=.001)
                block(p, u, .724, z, .382, .117, .379, ashlar)
                beam(p, (u, .072, z+.171), (u, .834, z+.171), .089, .081, basalt)
                vine(p, u, .921, z+.211, 7)
            arch(p, vec([x, .834, z]), .362, .257, ashlar, 14)
            folds(p, x-.138, 1.166, z+.027, .178, .672, rust*.442)
            curtain(p, [2, 1, 2, 3], x-.29, z+.071, .196, .151, .27, basalt)
        if hall:
            for x in (-1.046, .997):
                curtain(p, [1, 2, 2, 1, 2, 4, 5], x, .721, .211, .144, .242, slate, tau/4)
            for i in range(8):
                p.box((i-3.5)*.221, .29-.017*i, .32, .214, .059, .537, bark)
                if i%3 == 0:
                    p.box((i-3.5)*.221, 0, .32, .125, .291-.017*i, .468, dark)
            for i in range(7):
                turned(p, vec([-.687+.208*i, .327-.017*i, .335+.112*sin(i)]), up,
                       [(0, .031), (.111, .078), (.126, .069), (.048, .039)], iron, 8)
        else:
            for x in (-.712, .674):
                marker(p, x, .398, .764, .087)
                thorn(p, side*x+forward*.42, .184, .571, 2)
            for i in range(8):
                block(p, rng.uniform(-.491, .411), 0, rng.uniform(.094, .632), .331,
                      rng.uniform(.136, .358), .233, slate, i)
        debris(p, .312, .288, .476, 23)
    elif kind == "kiln":
        for x, z, h in [(-.641, -.174, 1.057), (.416, -.232, .721)]:
            for i in range(6):
                ring(p, vec([x, i*h/6, z]), .382-i*.037, h*.168, 12, ashlar if i < 4 else basalt)
            p.box(x, .042, z+.428, .227, .231, .08, soot*.39)
            for j in range(5):
                beam(p, (x-.099+j*.051, 0, z+.481), (x-.099+j*.051, .303, z+.481), .024, .031, iron)
        for i in range(33):
            q = vec([rng.uniform(-1, .997), .062, rng.uniform(.422, .72)])
            p.stem(q, q+radial(i*2.4)*.236, .023, bone*.68, 6)
            p.tuft(q, [.042, .036, .038], bone*.61, 5, 2)
        debris(p, .176, .426, .431, 21, ashlar)
    else:
        raise ValueError(kind)


def shelter(p, x, z, size, turf_roof=False):
    """A low pegged A-frame with sewn hides or overlapping sod and a closed end."""
    def at(u, y, v):
        return vec([x+u*size, y*size, z+v*size])
    for s in (-1, 1):
        for v in (-.413, 0, .413):
            beam(p, at(.452*s, 0, v), at(-.084*s, 1.019, v), .047, .062, bark)
        for i in range(7):
            v = (i-3)*.131
            a = at(.473*s, .059, v)
            b = at(0, .91, v)
            m = (a+b)*.5-side*s*.046
            tint = heath if turf_roof else (rust*.85 if i in (0, 5) else umber)
            for u, w in ((a, m), (m, b)):
                beam(p, u, w, size*.137, .055, tint*p.rng.uniform(.72, 1.27))
            if turf_roof:
                for j in range(4):
                    q = a+(b-a)*(.118+j*.244)
                    p.tuft(q, [.109, .161, .132], heath*p.rng.uniform(.74, 1.42), 6, 3, .31)
                    grass(p, q+up*.102, .103, 8)
            elif i%3 == 0:
                q = at(.639*s, .046, v)
                p.stem(q, b, .014, rope, 4)
                p.stem(q-up*.065, q+up*.101, .025, dark, 6, .019, True)
        p.face([at(-.44, 0, s*.405), at(.44, 0, s*.405), at(0, .898, s*.405)], bark)
    beam(p, at(0, .892, -.554), at(0, .893, .54), .071, .066, dark)
    for i in range(9):
        u = (i-4)*.089
        beam(p, at(u, 0, .423), at(u, .805-1.657*abs(u), .425), .026, size*.084, bark*(.75+.17*(i%3)))


def cold_shrub(p, foot, h, birch=False):
    for i in range(6):
        d = radial(i*2.4)
        top = foot+(up*p.rng.uniform(.391, 1.074)+d*.477+side*.368)*h
        centre = (foot+top)*.5-d*.138*h
        branch(p, [foot, centre, top], [.046*h, .03*h, .011*h], ashlar if birch else bark, 5)
        for j in range(4):
            q = centre+(top-centre)*(j/4)
            end = q+radial(i-j*1.49)*h*.246+up*.113*h
            p.stem(q, end, .009, dark, 4, .003)
            spray(p, end, d+side*.457+up*.37, .369*h, rush if birch else heath, 9)


def fell(p, kind):
    rng = p.rng
    if kind == "crowberry":
        bank(p, 0., 0., .386, .309, .103, heath)
        for i in range(22):
            q = radial(i*2.4)*rng.uniform(.031, .26)+up*.051
            d = unit(radial(i)+up*.62)*rng.uniform(.125, .196)
            spray(p, q, d, np.linalg.norm(d), heath*rng.uniform(.85, 1.33), 11)
            if i%3 == 0:
                for j in range(2):
                    p.tuft(q+d*(.48+.271*j)+up*.018, [.026, .024, .027], soot*.57, 6, 2)
    elif kind == "lichen":
        bank(p, 0, 0, .339, .357, .099, heath*.74)
        for i in range(31):
            a = i*tau/31
            q = radial(a)*(.267+.048*sin(3*a)+rng.uniform(-.026, .026))+up*.028
            r = rng.uniform(.039, .083)
            p.tuft(q, [r, r*.87, r*1.13], slate*rng.uniform(.67, 1.31), 6, 2, .37)
            if i%4:
                p.tuft(q+up*r*.63, [r, .024, r*.88], moss*rng.uniform(1.13, 1.81), 6, 2, .43)
            if i%3 == 0:
                p.tuft(radial(a)*.126+up*.077, [.057, .029, .061], rush, 6, 2)
    elif kind == "slab":
        block(p, 0, 0, 0, .47, .713, .216, slate, -.053, .061)
        block(p, .061, .692, -.01, .421, .112, .216, slate, -.051, -.028)
        points = [(-.112, .331), (-.056, .61), (.031, .466), (.153, .581), (.207, .263), (.046, .312)]
        prev = None
        for j, (x, y) in enumerate(points):
            q = vec([x, y, .118+.049*x])
            if prev is not None:
                p.stem(prev, q, .012, soot, 4)
            p.stem(q-forward*.022, q+forward*.019, .042 if j%2 else .03, ashlar, 8, .023, True)
            prev = q
        for i in range(9):
            p.rock(.23*cos(i*2.4), .174*sin(i*2.4), .113, .096, .138, "shale", .026, i, sides=6)
    elif kind in ("juniper", "birch"):
        if kind == "birch":
            for j in range(3):
                x = (j-1)*.506
                bank(p, x, 0, .334, .224, .104, soil)
                cold_shrub(p, side*x, .456+.212*sin(j), True)
        else:
            cold_shrub(p, -side*.114, .518)
            bank(p, 0, 0, .344, .259, .127, ice)
            litter(p, up*.016, .382, 26)
    elif kind == "trays":
        for x in (-.506, .106):
            for i in range(6):
                p.box(x, .043, (i-2.5)*.084, .578, .058, .081, oak)
            for z in (-.263, .261):
                p.box(x, .062, z, .635, .153, .042, dark)
            for j in range(4):
                p.box(x+(j-1.5)*.197, .049, 0, .031, .126, .518, bark)
            for j in range(18):
                p.tuft([x+.196*(j%3-1), .128, rng.uniform(-.174, .174)],
                       [.081, .077, .083], [slate, ashlar, basalt][j%3], 6, 3, .31)
        p.stem((.486, .051, -.224), (.727, .044, .234), .026, oak, 6)
        beam(p, (.363, .037, -.152), (.593, .042, -.268), .064, .056, iron)
    elif kind == "peat":
        for j in range(6):
            for k in range(2):
                for i in range(6-j//2):
                    x = (i-2.5)*.262+.076*(j%2)
                    block(p, x, j*.081, (k-.5)*.245, .254, .083, .231, soil*rng.uniform(.57, 1.37),
                          rng.uniform(-.113, .138), .016)
        bank(p, .617, .077, .272, .176, .152, soil)
        grass(p, vec([.56, .127, .094]), .193)
    elif kind == "hide":
        for x in (-.417, .414):
            for s in (-1, 1):
                beam(p, (x+s*.284, 0, .137), (x+s*.329, .846, -.068), .044, .048, bark)
                beam(p, (x+s*.32, 0, -.206), (x+s*.306, .463, .036), .044, .044, dark)
            last = None
            for i in range(25):
                a = i*tau/24
                q = vec([x+.361*cos(a), .562+.487*sin(a), 0])
                t = vec([x+(.216+.054*cos(a*6))*cos(a), .562+.393*sin(a), .032*sin(4*a)])
                if last is not None:
                    p.stem(last[0], q, .022, oak, 5)
                    p.face([last[1], t, vec([x, .56, -.037])], umber if x < 0 else rope*.73)
                p.stem(q, t, .008, rope, 3)
                last = q, t
    elif kind == "palisade":
        for i in range(16):
            q = side*(i-7.5)*.099+forward*.04*sin(i)
            head = q+up*rng.uniform(.346, .926)+side*.247*sin(.33*i)
            p.stem(q, head, .067, bark*rng.uniform(.62, 1.22), 8, .052)
            p.stem(head, head+up*.133, .052, rope*.62, 7, .003)
            p.rock(q[0], .147, .111, .119, rng.uniform(.092, .214), "shale", .074, i, sides=6)
        beam(p, (-.831, .247, .106), (.824, .376, .09), .069, .096, dark)
    elif kind == "stripe":
        for j in range(4):
            x = (j-1.5)*.422
            bank(p, x, 0, .201, .326, .176, heath)
            for i in range(15):
                q = vec([x+.166+.041*sin(i), .017, rng.uniform(-.338, .316)])
                p.tuft(q, [.064, .093, .074], slate*rng.uniform(.64, 1.52), 7, 3, .31)
            for i in range(6):
                grass(p, vec([x, .104, rng.uniform(-.157, .163)]), .146)
    elif kind == "hearth":
        ring(p, up*0, .754, .193, 24, slate, 4)
        ring(p, up*.144, .743, .111, 24, heath, 5)
        ring(p, up*0, .313, .106, 14, soot)
        for i in range(14):
            a = i*2.4
            q = radial(a)*.176+up*.067
            p.stem(q, -.81*q+up*.194, .032, soot*.39, 6, .028, True)
            if i%3:
                bank(p, .722*cos(a), .719*sin(a), .267, .211, .193, heath)
        for i in range(6):
            a = i*tau/6
            q = radial(a)*.623
            p.stem(q, q+up*rng.uniform(.248, .643), .081, dark, 7, .072, True)
        debris(p, -.267, .104, .64, 32, slate)
    elif kind == "polygon":
        for i in range(9):
            a = i*tau/11
            x, z = cos(a)*.689, sin(a)*.691
            h = rng.uniform(.247, .84)
            p.rock(x, z, .166, .143, h, "pillar", rng.uniform(-.119, .123), -a, sides=8)
            for j in range(4):
                q = radial(a+j*.148)*.709
                p.rock(q[0], q[2], .092, .106, .114, "shale", .025, -a, sides=6)
            grass(p, vec([x, .051, z+.076]), .186)
        p.rock(.453, -.477, .421, .133, .175, "pillar", .069, -.34)
        litter(p, up*.009, .63, 41)
    elif kind == "slump":
        for i in range(12):
            x = (i-5.5)*.142
            h = .32+.179*cos(4*x)+.064*sin(13*x)
            z = .202*cos(3*x)
            p.rock(x, z-.319, .182, .395, h, "strata", -.071, -.112, sides=8)
            bank(p, x, z-.33, .237, .306, .137, heath, h*.742)
            p.rock(x+.063, z+.234, .159, .167, h*.357, "shale", .041, i)
            scree(p, vec([x, .011, z+.467]), .297, 11)
    elif kind == "platform":
        for x in (-.471, .471):
            for z in (-.407, .407):
                p.stem((x, 0, z), (x, 1.617, z), .076, bark, 9, .052, True)
                p.hoop(vec([x, .514, z]), .081, .029, iron, 10)
                beam(p, (x, .151, z), (-x, .762, z), .065, .069, dark)
        for i in range(10):
            p.box(0, .748, (i-4.5)*.121, 1.278, .059, .118, oak)
        for j in range(6):
            for s in (-1, 1):
                p.box(0, .834+j*.094, .426*s, 1.023, .087, .069, bark)
                p.box(.471*s, .833+j*.094, 0, .063, .089, .894, oak*.87)
        for i in range(11):
            for s in (-1, 1):
                z = (i-5)*.107
                beam(p, (0, 1.804, z), (.661*s, 1.354, z), .109, .079, oak*rng.uniform(.74, 1.216))
                if i%4:
                    p.tuft([.393*s, 1.611, z], [.254, .062, .094], ice, 7, 3, .251)
        for j in range(7):
            p.box(-.19, .109+j*.093, .783-j*.046, .317, .043, .048, bark)
        for x in (-.352, -.028):
            beam(p, (x, 0, .853), (x, .822, .446), .037, .053, dark)
    elif kind == "herbs":
        for x in (-.431, .429):
            for s in (-1, 1):
                for i in range(3):
                    p.box(x+s*.369, .076*i, 0, .067, .071, 1.361, bark)
                p.box(x, 0, s*.654, .726, .224, .058, oak)
            bank(p, x, 0, .369, .61, .213, soil)
            for j in range(15):
                q = vec([x+.152*(j%3-1), .074, .233*(j//3-2)])
                for i in range(4):
                    spray(p, q, radial(i*2.4)+up*1.56, .197, moss, 8)
            for i in range(8):
                beam(p, (x-.346, .434, (i-3.5)*.159), (x-.046, .611, (i-3.5)*.159), .147, .061, bark)
            for dx, y in ((-.341, .411), (-.061, .584)):
                beam(p, (x+dx, y, -.637), (x+dx, y, .637), .044, .051, oak)
            for z in (-.601, .603):
                beam(p, (x-.37, .197, z), (x-.343, .449, z), .031, .034, oak)
                beam(p, (x-.371, .433, z), (x-.011, .629, z), .052, .037, oak)
    elif kind == "survey":
        for j in range(4):
            ring(p, vec([-.451, j*.127, -.215]), .493-.036*j, .142, 14, slate)
        q = vec([-.451, .486, -.215])
        turned(p, q, up, [(0, .437), (.087, .442), (.117, .37)], ashlar, 19, True)
        p.stem(q, q+up*1.424, .056, brass, 9, .027, True)
        for i in range(5):
            a = tau*i/5
            d = radial(a)
            beam(p, q+d*.297, q+up*.539, .048, .057, oak)
            hub = q+up*1.294
            p.stem(hub, hub+d*.356, .017, brass, 5)
            turned(p, hub+d*.355, np.cross(up, d), [(-.045, .032), (.034, .097), (.037, .081), (-.027, .031)], brass, 10)
        for j in range(3):
            p.hoop(q+up*(.647+.073*j), .237-.032*j, .024, brass, 20)
            for i in range(3):
                p.stem(q+up*(.647+.073*j), q+up*(.647+.073*j)+radial(i*tau/3)*(.237-.032*j),
                       .016, iron, 5)
        shelter(p, .68, -.196, .813)
        for x in (.384, .898):
            p.box(x, 0, .534, .088, .342, .241, bark)
        p.box(.641, .314, .534, .773, .076, .312, oak)
        for i in range(3):
            p.box(.412+i*.221, .393, .546, .177, .061, .231, lime)
    elif kind == "camp":
        for x, z, size in [(-.773, -.124, 1.094), (.476, -.302, .972), (1.061, .319, .629)]:
            shelter(p, x, z, size)
        ring(p, vec([-.042, 0., .434]), .227, .101, 9, slate)
        for i in range(8):
            p.stem((-.136, .097, .324+.027*i), (.121, .132, .49-.013*i), .024, soot*.51, 6)
        for x in (-1.077, 1.155):
            p.stem((x, 0, -.521), (x, 1.216, -.487), .053, dark, 9, .047, True)
            p.stem((x-.311, .916, -.536), (x+.224, 1.27, -.471), .041, bone, 7, .003)
            p.stem((x+.227, .934, -.536), (x-.207, 1.238, -.471), .041, bone, 7, .003)
        for j in range(14):
            a = j*.436
            bank(p, 1.24*cos(a), .678*sin(a), .219, .168, .113, ice)
    elif kind == "fort":
        shelter(p, -.384, -.318, 1.133, True)
        for i in range(19):
            a = i*tau/19
            x, z = 1.049*cos(a), .654*sin(a)
            p.rock(x, z, .242, .231, .244, "shale", .042, -a, sides=7)
            bank(p, x, z, .296, .294, .192, heath, .127)
            if i%5:
                for j in range(3):
                    q = vec([x+.078*j, .117, z])
                    p.stem(q, q+up*rng.uniform(.244, .83)+side*.127*sin(i), .074, dark, 6, .042, True)
        for i in range(8):
            q = vec([.292+.062*i, .061, -.325+.074*i])
            p.stem(q, q+side*.423+up*.133, .071, bark, 7, .055, True)
    else:
        raise ValueError(kind)


FAMILIES = {"dryland": (dryland, "dunes"), "forsaken": (forsaken, "fang"), "fell": (fell, "moraine")}
ORGANIC = {"dryland_gourd", "dryland_plum", "dryland_grove", "dryland_melons", "dryland_vine",
           "forsaken_pears", "forsaken_sunflowers", "forsaken_paving", "forsaken_roses",
           "fell_crowberry", "fell_juniper", "fell_birch", "fell_herbs"}
STONE = {"dryland_salt", "dryland_wash", "dryland_ribs", "dryland_pillars", "dryland_fan",
         "dryland_citadel", "dryland_granary", "forsaken_marker", "forsaken_marl", "forsaken_steps",
         "forsaken_fountain", "forsaken_graves", "forsaken_arch", "forsaken_hall", "forsaken_kiln",
         "fell_lichen", "fell_slab", "fell_stripe", "fell_polygon", "fell_slump", "fell_hearth"}


def assemble(folder, family=None):
    # These pieces already carry a fitted bed. Random rubble can choke a spring or a wash.
    grounded = {"dryland_qanat", "dryland_salt", "dryland_gourd", "dryland_melons", "dryland_wash",
                "dryland_fan", "forsaken_marl", "forsaken_spring", "fell_lichen", "fell_crowberry"}
    assemble_catalog(folder, FAMILIES, family, ORGANIC, STONE, grounded)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--family", choices=FAMILIES)
    args = parser.parse_args()
    assemble(args.folder, args.family)
