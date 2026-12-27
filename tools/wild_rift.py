"""Broken fault scarps, sinkholes and exposed seams. Build into a staging folder."""
import argparse
from math import cos, sin, tau
from pathlib import Path

import numpy as np

from cinder_detail import coal, crust, finish, join, lid, oxide
from landscape_finish import sky_access
from stone_scenery import export
from terrain_formations import Formation


# The map draws these at .847458 x 1.18, effectively one cell per authored unit.
# Heights are measured from the sunk foot. Each diagonal pair has separate feet.
FAULTS = {
    "shear": ("tilted_slate", .44, (.275, .328, .376)),
    "wash": ("chalk_scree", .32, (.447, .321, .219)),
    "cleft": ("basalt_pipes", .48, (.142, .135, .137)),
    "sink": ("tilted_slate", .31, (.319, .324, .286)),
    "seam": ("basalt_pipes", .41, (.31, .243, .193)),
    "step": ("chalk_scree", .47, (.583, .48, .356)),
}


def gorge(p, kind, stone):
    """Follow a broken centre line. Each wall has its own throw and loose flank."""
    u = p.rng.uniform
    small = kind in ("step", "seam")
    count = 12 if small else 32
    length = .93 if small else 2.46
    phase = u(0, tau)
    last = {}
    ledges = []
    for i in range(count+1):
        t = i/count
        x = (t-.5)*length
        bend = sin(9*t+phase)+.42*cos(19*t)
        # A broad rain cut turns twice around two hard shoulders. Narrower
        # fracture lines change direction abruptly at cross joints.
        amplitude = .105 if kind == "wash" else .06
        z = amplitude*bend+u(-.024, .024)
        split = max(0, sin((t-.13)*5.8))**.61 if kind == "shear" else 0
        z += .088*split
        fade = min(1., .18+min(t, 1-t)*5)
        opening = (.12 if kind == "wash" else .062)*(.93+.37*cos(t*17)+.18*bend)*fade
        bed = .058*fade if i not in (0, count) else 0
        centre = np.array([x, bed, z])
        for side in (-1, 1):
            lip = opening*u(.78, 1.17)
            reach = (.314-side*z)*fade*u(.74, 1.17)
            reach = max(reach, lip+.077*fade)
            rise = (.18+.066*sin(t*12+phase+side)+u(-.036, .037))*fade
            if kind in ("step", "shear"):
                rise *= 1.32 if (side == -1) == (t < .61) else .58
            if kind == "wash":
                rise *= .57
            # The far lip forks around a raised wedge of slate. In cross
            # section its second narrow trench dies out at each end.
            fork = split if side < 0 else 0
            row = [centre]
            floor = coal*.38
            if kind == "cleft":
                floor = oxide*np.array([3.5, 1.2, .4])*u(.24, 1.18)*(.72+.38*cos(t*21))
            elif kind == "wash":
                floor = stone*.209
            tones = [floor, stone*.19, stone*.43, stone*.85, stone*1.35,
                     stone*1.03, stone*.83, stone*.62]
            if kind == "seam":
                tones[2] = coal*.56
            tones[4] *= 1-.89*fork
            tones[5] *= 1-.98*fork
            tones[6] *= 1+.47*fork
            profile = [(0., .04), (.052, .32), (.036, .69), (.125, 1.),
                       (.29, .96-.89*fork), (.46, .74-.71*fork), (.68, .47+.44*fork), (1., 0.)]
            for f, h in profile:
                offset = lip+(reach-lip)*f
                y = 0 if f == 1 or not bed else bed+rise*h*u(.89, 1.11)
                row.append(np.array([x+length/count*u(-.21, .21), y, z+side*offset]))
            if i:
                for j, tint in enumerate(tones):
                    a, b = last[side][j:j+2]
                    c, d = row[j:j+2]
                    if side < 0:
                        b, c = c, b
                    p.facet(a, b, c, tint)
                    p.facet(c, b, d, tint)
            last[side] = row
            if 1 < i < count-1 and fork < .33:
                ledges.append((x, z, lip, rise, side))

    # Short plates dip together across the fault. The basalt cools in
    # steep jointed ribs, with old red oxide below the broken tops.
    p.colours = np.array([stone*.52, stone, stone*1.41])
    if kind == "cleft":
        for x, z, lip, rise, side in ledges:
            if (side > 0) != (-.28 < x < .33) or u(0, 1) < .31:
                continue
            p.rock(x, z+side*(lip+.087), u(.06, .105), .116, rise*1.11+u(.081, .179),
                   "pillar", .063*side, u(.14, .43), sides=6)
    else:
        pieces = 4 if kind == "step" else 7 if small else 15
        for x, z, lip, rise, side in p.rng.sample(ledges, pieces):
            width = u(.092, .176)
            if kind == "step":
                p.rock(x, z+side*(lip+.098), width, .135, .124+rise*1.15,
                       "strata", -.035, -.41, sides=6)
            else:
                tint = coal*1.24 if kind == "seam" else stone*u(.91, 1.55)
                crust(p, x, z+side*(lip+.089), width, .088, .11+rise*1.16,
                      tint, u(-.63, -.32), tilt=.31)
    for x, z, lip, rise, side in p.rng.sample(ledges, 10 if small else 32):
        radius = u(.039, .095)
        at = side*u(.218, .319)
        if kind == "wash" and u(0, 1) < .57:
            at = z+side*lip*u(.2, 1.13)
        crust(p, x, at, radius*1.42, radius*.77, radius*1.34+.061,
              stone*u(.56, 1.38), u(-1., 1.), tilt=.24, sides=6)


def sinkhole(p, stone):
    """An undercut throat. A piece of one wall has slipped into the opening."""
    u = p.rng.uniform
    n = 27
    phase = u(0, tau)
    joints = []
    for i in range(n):
        a = i*tau/n+phase
        h = (.15+.078*cos(3*a+phase)+u(-.051, .059))
        joints.append((a, u(.76, 1.18), h))
    last = []
    for radius, rise, value in [(.33, .0, .1), (.48, .25, .31), (.403, .81, .54),
                                (.53, 1., 1.22), (.635, .92, 1.14), (.75, .51, .84),
                                (.896, .27, .73), (1., 0., .61)]:
        ring = []
        for a, distance, h in joints:
            r = distance*radius*u(.95, 1.04)
            y = 0 if radius == 1 else .055+rise*h
            ring.append(np.array([.49*r*cos(a), y, .331*r*sin(a)]))
        if last:
            join(p, ring, last, stone*value)
        else:
            lid(p, ring, coal*.24)
        last = ring
    for j in range(16):
        a = phase+j*2.4
        r = u(.63, .93) if j > 3 else .4
        crust(p, .476*r*cos(a), .313*r*sin(a), u(.071, .164), u(.051, .114),
              u(.144, .316) if j > 3 else u(.093, .163), stone*u(.81, 1.42),
              a+tau/4, tilt=.25)


def fitted(p, start, cell, height):
    """Centre the bounds that Godot uses for placement and recompute facet normals."""
    points, normals, uv, tint = map(np.array, zip(*p.vertices[start:]))
    x, y, z = points.T
    if cell:
        points[:, [0, 2]] = np.column_stack((x-z, x+z))
    x -= (x.max()+x.min())*.5
    z -= (z.max()+z.min())*.5
    if cell:
        # Corner-touching cells stay disjoint through +/-7.2 degrees of yaw.
        # Even the outer corner clears the boundary at 110% scale.
        x *= .688/np.ptp(x)
        z *= .688/np.ptp(z)
        x += cell*.452
        z += cell*.452
    else:
        x *= 2.46/np.ptp(x)
        z *= .62/np.ptp(z)
        z *= min(1., .444/(np.abs(z)+.126*np.abs(x)).max())
    y *= height/y.max()
    triangles = points.reshape(-1, 3, 3)
    n = np.cross(triangles[:, 1]-triangles[:, 0], triangles[:, 2]-triangles[:, 0])
    normals[:] = np.repeat(n/np.linalg.norm(n, axis=1, keepdims=True), 3, axis=0)
    p.vertices[start:] = list(zip(points, normals, uv, tint))


def assemble(folder: Path):
    folder.mkdir(exist_ok=True, parents=True)
    for kind, (texture, height, colour) in FAULTS.items():
        name = "wild_rift_"+kind
        p = Formation("talus", False)
        p.rng.seed(name)
        diagonal = kind in ("sink", "seam", "step")
        for cell in ((-1, 1) if diagonal else (0,)):
            start = len(p.vertices)
            if kind == "sink":
                sinkhole(p, np.array(colour))
            else:
                gorge(p, kind, np.array(colour))
            fitted(p, start, cell, height*(.73 if cell == 1 else 1))
        # Use the same stone PBR sets as the larger outcrops. Store contact
        # shadows at vertices so the pores and veins remain at stone scale.
        finish(p, kind)
        points = np.array([v[0] for v in p.vertices])
        for vertex, sky in zip(p.vertices, sky_access(points, p.faces)):
            vertex[3][:] *= .33+.67*sky
        export(p, folder, name, 3000 if diagonal else 4500, texture)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    assemble(parser.parse_args().folder)
