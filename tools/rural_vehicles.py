"""Assemble the farmyard vehicles in staging. +X is the drawbar, +Y is up."""
import argparse
from dataclasses import dataclass
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from scenery_parts import Part, export, models, unit, up

oak = np.array([.22, .10, .036])
dark = np.array([.088, .034, .013])
iron = np.array([.052, .042, .037])
rope = np.array([.56, .34, .135])
canvas = np.array([.85, .68, .43])
stripe = np.array([.36, .074, .029])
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
    turned(part, origin, axle, [(-.075, r-.09), (-.075, r-.012), (.075, r-.012),
                                (.075, r-.09), (-.075, r-.09)], oak, 16)
    turned(part, origin, axle, [(-.081, r-.015), (-.07, r), (.07, r), (.081, r-.015)], iron, 16)
    turned(part, origin, axle, [(-.15, .12), (.15, .12)], dark, 12, True)
    turned(part, origin, axle, [(-.17, .071), (.17, .071)], iron, 10, True)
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
    if not spec.wreck:
        beam(part, (end+.48, .54, -edge*.78), (end+.48, .54, edge*.78), .09, .09, dark)
    for i in range(8):
        z = edge*((i+.5)/4-1)
        tip = end - (.22*(i-4) if spec.wreck and i > 4 else 0)
        beam(part, (-end, spec.deck-.048, z), (tip, spec.deck-.048, z), edge*.245, .096, oak*(.77+.09*(i%4)))


def barrel(part, origin, axis, height):
    r = height*.38
    turned(part, origin, axis, [(0, .86*r), (height*.43, r), (height*.57, r), (height, .86*r)], oak, caps=True)
    for t, scale in ((.05, .90), (.29, .98), (.71, .98), (.95, .90)):
        turned(part, origin, axis, [((t-.026)*height, scale*r), ((t+.026)*height, scale*r)], iron)
    turned(part, origin, axis, [(height, .86*r), (height+.032, .86*r), (height+.032, .75*r),
                                (height, .75*r)], dark)


def ale(part, spec):
    h = .88
    barrel(part, (-spec.length*.255, spec.deck, -.21), up, h)
    if spec.wreck:
        beam(part, (-spec.length/2, spec.deck+.17, -.85), (-spec.length/2, spec.deck+.17, .85), .095, .34, dark)
    else:
        barrel(part, (-.26, spec.deck, .37), up, h)
        barrel(part, (.62, spec.deck, -.2), up, h)
    for sign in (-1, 1):
        z = sign*(spec.width/2-.04)
        for x in (-spec.length*.44, 0, spec.length*.44):
            beam(part, (x, spec.deck-.12, z), (x, spec.deck+.38, z), .09, .087, dark)
        if spec.wreck and sign > 0:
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
            turned(part, (0, y, z), forward, [(-length/2, r), (length/2, r*.96)], dark*(1.15+.18*i), 12, True)
            for end in (-1, 1):
                turned(part, (0, y, z), forward, [(end*length/2-.004, r*.79), (end*length/2+.004, r*.79)],
                       oak, 10, True)
    for x in (-.32*spec.length, .32*spec.length):
        for sign in (-1, 1):
            z = sign*spec.width*.46
            beam(part, (x, spec.deck-.16, z), (x, spec.deck+4.4*r, z), .10, .10, oak)
        # Bind the load over its shoulders and under the bed.
        path = [(-4.3, -.55), (-4.2, 1.5), (-1.55, 5.34), (1.55, 5.34), (4.2, 1.5), (4.3, -.55)]
        for dx in (.085, .152):
            for (a, b), (c, d) in zip(path, path[1:]):
                beam(part, (x+dx, spec.deck+r*b, a*r), (x+dx, spec.deck+r*d, c*r), .042, .042, rope)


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
    normals = [up*sin(a) + side*cos(a) for a in np.linspace(0, tau/2, 13)]

    def arch(x, radius):
        centre = np.array([x, spec.deck+.68, 0.])
        return [centre + n*radius for n in normals]

    def radius(j):
        return edge+.137-.077*abs(sin(tau*j/16))

    for i in range(32):
        x = end*(i/16-1)
        color = stripe if i in (1, 3, 28, 30) else canvas*(.80+.19*cos(tau*i/8))
        strip(part, arch(x, radius(i)), arch(x+end/16, radius(i+1)), normals, color, cloth=True)
        for sign in (-1, 1):
            # Cloth skirts meet the plank sides, with a cord laced through each panel.
            points = [np.array([x+end*j/16, spec.deck+.68, sign*radius(i+j)]) for j in (0, 1)]
            hem = [np.array([p[0], spec.deck+.30+.055*cos(tau*(i+j)/4), sign*(edge+.08)])
                   for j, p in enumerate(points)]
            strip(part, points[::sign], hem[::sign], [sign*side]*2, color*.8, cloth=True)
            if i % 2 == 0:
                beam(part, hem[0], hem[0]+forward*end/8-up*.11*cos(tau*i/4), .025, .025, rope)
    for j in range(5):
        x = end*(j*.5-1)
        strip(part, arch(x-.023, edge+.143), arch(x+.023, edge+.143), normals, rope, cloth=True)
    if not spec.wreck:
        beam(part, (-end-.28, .12, .42), (-end+.06, spec.deck-.17, .42), .14, .11, dark)
        beam(part, (-end-.50, .10, .42), (-end, .10, .42), .42, .067, dark)
        barrel(part, (-end-.28, .12, .42), up, .81)


LOADS = {"logs": logs, "ale": ale, "canvas": covered}


def vehicle_mesh(spec, cargo):
    part = Part()
    running_gear(part, spec)
    LOADS[cargo](part, spec)
    if spec.wreck:
        # Tip the body onto the broken axle. Detached parts rest on the ground.
        angle = .238
        s, c = sin(angle), cos(angle)
        rotation = np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
        pivot = np.array([0, .58, -spec.width/2-.125])
        part.vertices = [(pivot + rotation @ (p-pivot), rotation @ n, uv, color)
                         for p, n, uv, color in part.vertices]
        part.add(wheel(.58, loose=True), (.63, .17, spec.width/2+.75))
        if cargo == "ale":
            barrel(part, (-1.24, .88*.38, spec.width/2+.63), forward, .88)
        for i in range(4):
            beam(part, (.52+i*.1, .05+i*.039, 1.05), (1.12+i*.19, .08, 1.83-i*.24), .095, .063, dark)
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
