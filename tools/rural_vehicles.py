"""Assemble the farmyard vehicles in staging. +X is the drawbar, +Y is up."""
import argparse
from dataclasses import dataclass
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from scenery_parts import Part, export, models, unit, up, weather_wood

oak = np.array([.22, .10, .036])
dark = np.array([.088, .034, .013])
iron = np.array([.052, .042, .037])
rope = np.array([.56, .34, .135])
canvas = np.array([.463, .388, .267])
stripe = np.array([.19, .047, .027])
forward = np.array([1., 0., 0.])
side = np.array([0., 0., 1.])


def strip(part, lower, upper, normals, color, cloth=False):
    """Run the grain along the length of the piece, within one quadrant of the farm atlas."""
    start = len(part.vertices)
    for i, (a, b, normal) in enumerate(zip(lower, upper, normals)):
        u = .025 + .45*i/(len(lower)-1) + (.5 if cloth else 0)
        part.vertices.extend([(a, normal, (u, .03), color), (b, normal, (u, .47), color)])
        if i:
            j = start + i*2
            part.faces.extend([(j-2, j-1, j), (j, j-1, j+1)])


def beam(part, a, b, width, height, color):
    axis = unit(np.subtract(b, a))
    horizontal = unit(np.cross(axis, up if abs(axis[1]) < .99 else forward))
    vertical = np.cross(horizontal, axis)
    x, y = horizontal*width/2, vertical*height/2
    for v, w in ((x, y), (y, -x), (-x, -y), (-y, x)):
        strip(part, [a+v-w, a+v+w], [b+v-w, b+v+w], [unit(v)]*2, color)
    for end, sign in ((a, -1), (b, 1)):
        strip(part, [end-x-sign*y, end+x-sign*y], [end-x+sign*y, end+x+sign*y], [axis*sign]*2, color*.8)


def turned(part, origin, axis, profile, color, count=10, caps=False):
    """Sweep (distance, radius) pairs around a spindle. An open profile can form a tyre."""
    x = unit(np.cross(axis, up if abs(axis[1]) < .99 else forward))
    y = np.cross(x, axis)
    radial = [cos(a)*x + sin(a)*y for a in np.linspace(0, tau, count+1)]
    rings = [[origin + axis*t + r*n for n in radial] for t, r in profile]
    for i, ((t, r), (s, q)) in enumerate(zip(profile, profile[1:])):
        normals = [unit((s-t)*n - (q-r)*axis) for n in radial]
        strip(part, rings[i], rings[i+1], normals, color)
    if caps:
        for ring, sign in ((rings[0], -1), (rings[-1], 1)):
            start = len(part.vertices)
            for i, p in enumerate(ring[:-1]):
                angle = tau*i/count
                part.vertices.append((p, axis*sign, (.25+.21*cos(angle), .25+.21*sin(angle)), color*1.35))
                if i >= 2:
                    a, b = start+i-1, start+i
                    part.faces.append((start, b, a) if sign > 0 else (start, a, b))


def wheel(radius, loose=False):
    part = Part()
    axle, vertical = (up, side) if loose else (side, up)
    origin = np.zeros(3)
    r = radius
    # Separate felloes meet under the tyre. The sprung wheel has lost one arc.
    for i in range(8):
        if loose and i == 1:
            continue
        arc = np.linspace((i-.484)*tau/8, (i+.484)*tau/8, 4)
        rays = [forward*cos(a)+vertical*sin(a) for a in arc]
        for sign in (-1, 1):
            outer = [d*(r-.014)+sign*axle*.071 for d in rays]
            inner = [d*(r-.092)+sign*axle*.069 for d in rays]
            strip(part, inner, outer, [sign*axle]*len(arc), oak*(.58+.21*(i%3)))
            centre = rays[1]*(r-.054)
            part.stem(centre+sign*.068*axle, centre+sign*.089*axle, .017, iron, 5, cap=True)
        for depth in (r-.092, r-.014):
            strip(part, [depth*d-axle*.071 for d in rays], [depth*d+axle*.071 for d in rays],
                  [(-d if depth < r-.06 else d) for d in rays], dark)
    if loose:
        def at(t):
            return (forward*cos(t)+vertical*sin(t))*(r-.009)+up*max(0, .28-(t-1.42)**2*2)
        for i in range(20):
            a, b = (.198+i*.044)*tau, (.198+(i+1)*.044)*tau
            beam(part, at(a), at(b), .139, .021, iron)
    else:
        turned(part, origin, axle, [(-.081, r-.015), (-.07, r), (.07, r), (.081, r-.015)], iron, 24)
    turned(part, origin, axle, [(-.15, .12), (.15, .12)], dark, 12, True)
    turned(part, origin, axle, [(-.17, .071), (.17, .071)], iron, 10, True)
    for sign in (-1, 1):
        turned(part, sign*.119*axle, axle, [(-.021, .128), (.021, .128)], iron, 10)
    for i in range(8):
        if loose and i in (1, 2):
            continue
        a = i*tau/8
        direction = forward*cos(a) + vertical*sin(a)
        beam(part, direction*.09, direction*(r-.076), .049, .053, oak*(.82+.13*(i%3)))
    return part


@dataclass(frozen=True)
class Chassis:
    length: float
    width: float
    deck: float
    axles: tuple
    cargo: str
    cap: int
    wreck: bool = False


VEHICLES = {
    "timber_wagon": Chassis(3.49, 1.76, .91, ((-1.19, .60), (1.19, .60)), "logs", 10000),
    "hoop_wagon": Chassis(3.02, 1.58, .92, ((-1.01, .62), (1.01, .49)), "canvas", 10000),
    "broken_cart": Chassis(2.57, 1.72, .88, ((-.06, .58),), "ale", 6000, wreck=True),
}


def running_gear(part, spec):
    end, edge = spec.length/2, spec.width/2
    for x, radius in spec.axles:
        centre = np.array([x, radius, 0.])
        span = side*(edge+.24)
        beam(part, centre-span, centre+span, .13, .13, dark)
        rim = wheel(radius)
        for sign in (-1, 1):
            if spec.wreck and sign == 1:
                continue
            part.add(rim, centre + sign*side*(edge+.125))
            if spec.deck-radius > .22:
                z = sign*(edge-.17)
                beam(part, (x, radius, z), (x, spec.deck-.12, z), .15, .16, dark)
    for sign in (-1, 1):
        z = sign*edge*.66
        beam(part, (-end, spec.deck-.18, z), (end, spec.deck-.18, z), .12, .17, dark)
        reach = .55 if spec.wreck and sign > 0 else 1.72
        start = np.array([end-.3, spec.deck-.19, z])
        tip = np.array([end+reach, .23 if not spec.wreck else .61, z*1.22])
        beam(part, start, tip, .092, .10, oak)
        for t in (.38, .90):
            joint = start+(tip-start)*t
            beam(part, joint-.042*forward, joint+.042*forward, .118, .13, iron)
        if spec.wreck and sign > 0:
            for i in range(6):
                offset = side*.042*cos(i)+up*.044*sin(i)
                part.stem(tip+offset, tip+offset*1.41+forward*(.15+.09*sin(i)),
                          .023, oak*1.7, 4, .003)
        else:
            for i in range(4):
                t = .793+.017*i
                turned(part, start+(tip-start)*t, unit(tip-start),
                       [(-.016, .074), (.016, .074)], rope*(.56+.071*i), 7)
        for x, _ in spec.axles:
            beam(part, (x-.324, spec.deck-.272, z), (x+.324, spec.deck-.272, z), .168, .083, oak)
            for dx in (-.162, .162):
                beam(part, (x+dx, spec.deck-.33, z), (x+dx, spec.deck-.066, z), .187, .043, iron)
    if not spec.wreck:
        beam(part, (end+.48, .54, -edge*.78), (end+.48, .54, edge*.78), .09, .09, dark)
    for i in range(8):
        z = edge*((i+.5)/4-1)
        tip = end - (.28*(i-4) if spec.wreck and i > 4 else 0)
        y = spec.deck-.048
        beam(part, (-end, y, z), (tip, y, z), edge*.239, .096, oak*(.61+.17*(i%4)))
        if spec.wreck and i > 4:
            for k in range(5):
                dz = (k-2)*.036
                part.stem((tip, y, z+dz), (tip+.168+.13*cos(i*4+k), y+.064*sin(k), z+dz),
                          .028, oak*1.53, 4, .005)
        if spec.wreck:
            for x in (-end+.12, -.18):
                part.stem((x, y+.044, z), (x, y+.061, z), .025, iron, 6, cap=True)


def barrel(part, origin, axis, height):
    r = height*.38
    turned(part, origin, axis, [(0, .86*r), (height*.43, r), (height*.57, r), (height, .86*r)], oak, caps=True)
    for t, scale in ((.05, .90), (.29, .98), (.71, .98), (.95, .90)):
        turned(part, origin, axis, [((t-.026)*height, scale*r), ((t+.026)*height, scale*r)], iron)
    turned(part, origin, axis, [(height, .86*r), (height+.032, .86*r), (height+.032, .75*r),
                                (height, .75*r)], dark)
    for i in range(7):
        d = (i-3)*r*.202
        reach = ((.749*r)**2-d*d)**.5
        centre = origin+axis*(height+.008)+side*d
        along = np.cross(side, axis)
        a, b = centre-reach*along, centre+reach*along
        strip(part, [a-side*r*.096, b-side*r*.096], [a+side*r*.096, b+side*r*.096],
              [axis, axis], oak*(.82+.103*(i%3)))
    turned(part, origin+side*.094, axis, [(height+.009, .036), (height+.029, .036)], dark, 7, True)


def ale(part, spec):
    h = .88
    barrel(part, (-spec.length*.255, spec.deck, -.21), up, h)
    if spec.wreck:
        beam(part, (-spec.length/2, spec.deck+.17, -.85), (-spec.length/2, spec.deck+.17, .85), .095, .34, dark)
        # A stave hoop, a fallen side rail and the hemp that held the cask.
        part.hoop(np.array([.31, spec.deck+.036, -.207]), .349, .032, iron, 16, 4)
        beam(part, (-.933, spec.deck+.092, .696), (1.107, spec.deck+.141, -.467),
             .131, .086, dark*1.53)
        for i in range(15):
            a = tau*i/15
            root = np.array([-.65+.416*cos(a), spec.deck+.027, -.207+.432*sin(a)])
            for j in range(3):
                end = root+np.array([.217*cos(i*2.4+j), .047+.067*sin(i+j)**2, .217*sin(i*2.4+j)])
                part.stem(root, end, .014, rope*(.44+.19*j), 3, .003)
        for j in range(5):
            part.hoop(np.array([-.311+.026*sin(j), spec.deck+.036*j+.046, .491]),
                      .196-.013*cos(j), .024, rope*.73, 13)
    else:
        barrel(part, (-.26, spec.deck, .37), up, h)
        barrel(part, (.62, spec.deck, -.2), up, h)
    for sign in (-1, 1):
        z = sign*(spec.width/2-.04)
        for x in (-spec.length*.44, 0, spec.length*.44):
            beam(part, (x, spec.deck-.12, z), (x, spec.deck+.38, z), .09, .087, dark)
        if spec.wreck and sign > 0:
            for x in (-1.218, 1.044):
                beam(part, (x, spec.deck+.268, z), (x*.53, spec.deck+.093, z+.114),
                     .075, .132, oak*.86)
            continue
        for y in (.11, .26):
            beam(part, (-spec.length/2, spec.deck+y, z), (spec.length/2, spec.deck+y, z), .085, .139, oak)


def logs(part, spec):
    r = spec.width*.102
    for layer, count in enumerate((4, 3, 2)):
        for i in range(count):
            z = (i-(count-1)*.5)*2*r
            length = spec.length+.12+.11*((i+layer*2)%4)
            y = spec.deck+r+layer*1.73*r
            turned(part, (0, y, z), forward, [(-length/2, r), (-length*.19, r*1.01),
                   (length*.31, r*.929), (length/2, r*.96)], dark*(1.15+.18*i), 11, True)
            for k in range(9):
                a = k*tau/9+.73*i
                d = side*cos(a)+up*sin(a)
                foot = np.array([.293*length*sin(i*3+k), y, z])+d*r*.974
                part.stem(foot-forward*.41, foot+forward*.458, r*.121, oak*(.26+.26*(k%3)), 4, .006)
            if layer == 2:
                root = np.array([.46*cos(i+layer), y+.137, z])
                part.stem(root, root+.134*up-.163*forward, .058, oak*.6, 6, .031, True)
            for end in (-1, 1):
                turned(part, (0, y, z), forward, [(end*length/2-.004, r*.79), (end*length/2+.004, r*.79)],
                       oak, 10, True)
    for x in (-.32*spec.length, .32*spec.length):
        for sign in (-1, 1):
            z = sign*spec.width*.46
            beam(part, (x, spec.deck-.16, z), (x, spec.deck+4.4*r, z), .10, .10, oak)
        # Bind the load over its shoulders and under the bed.
        path = [(-4.3, -.55), (-4.1, 1.5), (-1.73, 5.25), (-1, 5.48), (1, 5.48),
                (1.73, 5.25), (4.1, 1.5), (4.3, -.55)]
        for dx in (.085, .152):
            for (a, b), (c, d) in zip(path, path[1:]):
                part.stem((x+dx, spec.deck+r*b, a*r), (x+dx, spec.deck+r*d, c*r), .023, rope, 5)
        for sign in (-1, 1):
            for j in range(3):
                part.hoop(np.array([x, spec.deck+.161+j*.039, sign*spec.width*.46]),
                          .083, .019, rope*.86, 8)
            a = np.array([x, spec.deck+.201, sign*spec.width*.46])
            b = a+np.array([.19, -.168, .083*sign])
            part.stem(a, b, .021, rope, 5)
            part.stem(b, b+np.array([.121, -.081, .049*sign]), .021, rope*.82, 5, .012)


def covered(part, spec):
    end, edge = spec.length/2, spec.width/2
    for sign in (-1, 1):
        z = edge*sign
        for i in range(3):
            y = spec.deck+.068+.14*i
            beam(part, (-end, y, z), (end, y, z), .08, .133, oak*(.79+i*.11))
    for j in range(5):
        x = end*(j*.5-1)
        for sign in (-1, 1):
            beam(part, (x, spec.deck-.14, sign*edge), (x, spec.deck+.64, sign*edge), .101, .074, dark)
    # Bowed canvas with sag between successive hoops and contrasting selvedges.
    # Eight facets retain the crown and rim without decimating the shared chassis.
    facets = 8
    normals = [up*sin(a) + side*cos(a) for a in np.linspace(0, tau/2, facets+1)]

    def arch(x, radius):
        centre = np.array([x, spec.deck+.68, 0.])
        sag = sin(tau*(1+x/end))**2
        return [centre+n*(radius-.128*sag*n[1]+.046*sin(3*x+2.7*j)*sag*sin(j*tau/(2*facets)))
                for j, n in enumerate(normals)]

    def radius(j):
        return edge+.137-.062*abs(sin(tau*j/16))+.014*sin(j*1.7)

    for i in range(32):
        x = end*(i/16-1)
        color = stripe if i in (2, 29) else canvas*(.68+.164*cos(tau*i/8)+.072*sin(i*1.86))
        a, b = arch(x, radius(i)), arch(x+end/16, radius(i+1))
        drape = [unit(n-forward*np.dot(n, q-p)/(end/16)) for n, p, q in zip(normals, a, b)]
        strip(part, a, b, drape, color, cloth=True)
        for sign in (-1, 1):
            # Cloth skirts meet the plank sides, with a cord laced through each panel.
            points = [np.array([x+end*j/16, spec.deck+.68, sign*radius(i+j)]) for j in (0, 1)]
            hem = [np.array([p[0], spec.deck+.30+.054*cos(tau*(i+j)/8)+.036*sin(i+j), sign*(edge+.08)])
                   for j, p in enumerate(points)]
            strip(part, points[::sign], hem[::sign], [sign*side]*2, color*.64, cloth=True)
            part.stem(hem[0], hem[1], .016, dark, 4)
            if i % 4 == 0:
                brace = np.array([x, spec.deck+.074, sign*(edge+.054)])
                part.stem(hem[0], brace, .016, rope*.83, 4)
                part.stem(brace, brace+side*sign*.061, .031, iron, 5, cap=True)
    for j in range(5):
        x = end*(j*.5-1)
        strip(part, arch(x-.023, edge+.143), arch(x+.023, edge+.143), normals, rope, cloth=True)
    for sign in (-1, 1):
        x = end*sign
        rim = arch(x, edge+.141)
        for i in range(facets):
            part.stem(rim[i], rim[i+1], .026, dark, 5)
        for i in range(4):
            width = edge*(1-.09*abs(i-1))
            beam(part, (x, spec.deck+.061+.131*i, -width),
                 (x, spec.deck+.061+.131*i, width), .074, .123, oak*(.91+.08*i))
        beam(part, (x, spec.deck+.682, -edge), (x, spec.deck+.682, edge), .112, .094, dark)
    if not spec.wreck:
        beam(part, (-end-.28, .12, .42), (-end+.06, spec.deck-.17, .42), .14, .11, dark)
        beam(part, (-end-.50, .10, .42), (-end, .10, .42), .42, .067, dark)
        barrel(part, (-end-.28, .12, .42), up, .81)


LOADS = {"logs": logs, "ale": ale, "canvas": covered}


def vehicle_mesh(spec, cargo):
    part = Part()
    running_gear(part, spec)
    # A cargo swap must leave the chassis, including its baked shading, byte identical.
    weather_wood(part)
    load = Part()
    LOADS[cargo](load, spec)
    weather_wood(load)
    part.add(load, np.zeros(3))
    if spec.wreck:
        # Tip the body onto the broken axle. Detached parts rest on the ground.
        angle = .276
        s, c = sin(angle), cos(angle)
        rotation = np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
        pivot = np.array([0, .58, -spec.width/2-.125])
        part.vertices = [(pivot + rotation @ (p-pivot), rotation @ n, uv, color)
                         for p, n, uv, color in part.vertices]
        loose = wheel(.58, loose=True)
        weather_wood(loose)
        part.add(loose, (.63, .17, spec.width/2+.75))
        if cargo == "ale":
            barrel(part, (-1.24, .88*.38, spec.width/2+.63), forward, .88)
        for i in range(7):
            beam(part, (.39+i*.14, .057+.11*sin(i)**2, .923),
                 (1.11+.106*i, .044, 1.604-.761*sin(i)), .091, .065, oak*(.57+.112*i))
    return part


def assemble(folder, vehicle=None, load=None):
    if folder.resolve() == models.resolve():
        raise ValueError("Stage rural equipment outside the source library")
    if load and not vehicle:
        raise ValueError("Select the chassis for the replacement load")
    folder.mkdir(exist_ok=True, parents=True)
    for name in ([vehicle] if vehicle else VEHICLES):
        spec = VEHICLES[name]
        part = vehicle_mesh(spec, load or spec.cargo)
        reference = vehicle_mesh(spec, spec.cargo) if load and load != spec.cargo else None
        export(part, folder, "rural_"+name, spec.cap, "Eternal Wars rural equipment", reference)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--vehicle", choices=VEHICLES)
    parser.add_argument("--load", choices=LOADS)
    args = parser.parse_args()
    assemble(args.folder, args.vehicle, args.load)
