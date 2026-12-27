"""Silhouette, fracture and surface detail for volcanic scenery in tile units."""
from math import cos, sin, tau

import numpy as np

from farm_scenery import radial, vec
from scenery_parts import unit, up
from terrain_formations import basalt as lava, coal as carbon

basalt = vec(lava)
coal = vec(carbon)
oxide = vec([.244, .079, .032])
sulphur = vec([.625, .472, .093])
glass = vec([.037, .047, .064])


def join(p, lower, upper, colour, variation=None):
    """Connect successive contour rings. Follow the joints between courses."""
    for i, point in enumerate(upper):
        tint = colour if variation is None else colour*variation[i]
        p.facet(lower[i-1], upper[i-1], point, tint)
        p.facet(lower[i-1], point, lower[i], tint)


def lid(p, ring, colour):
    centre = np.mean(ring, axis=0)
    for i, point in enumerate(ring):
        p.facet(point, ring[i-1], centre, colour)


def crust(p, x, z, width, depth, rise, colour, turn, tilt=.0, base=0, sides=7):
    """A plate heaved along one edge. The cold surface tears away from the darker seam."""
    u = p.rng.uniform
    along, across = radial(turn), radial(turn+tau/4)
    profile = [(0., .94, .46), (.52, 1., .61), (.94, .79, 1.)]
    joint = [(i*tau/sides+u(-.14, .14), u(.71, 1.17), u(.78, 1.18)) for i in range(sides)]
    last = []
    for h, r, value in profile:
        ring = []
        for a, distance, top in joint:
            shift = along*(width*(cos(a)*r*distance+.26*h))+across*depth*sin(a)*r*distance
            y = base+rise*h*(top+tilt*cos(a))
            ring.append(vec([x, y, z])+shift)
        if last:
            join(p, last, ring, colour*value)
        last = ring
    lid(p, ring, colour*1.22)


def talus(p, x, z, width, depth, size, count, colour=basalt):
    """Pile torn spalls against a particular breach, bank or footing."""
    u = p.rng.uniform
    for i in range(count):
        a = i*2.4
        k = u(.3, 1.)
        r = size*(1.3-k*.73)*u(.65, 1.22)
        crust(p, x+width*k*cos(a), z+depth*k*sin(a), r, r*u(.52, 1.18),
              r*u(.41, 1.22), colour*u(.46, 1.36), a, .51, sides=5)


def chimney(p, x, z, width, height, lean, colour):
    """Eroded flue. Broken segments on the rim continue into a recessed, soot-black throat."""
    u = p.rng.uniform
    n = 12
    joints = [(i*tau/n, u(.76, 1.19), u(-.14, .11)) for i in range(n)]
    last = []
    for h, radius, tint in ((0., 1.37, coal), (.28, 1.04, colour*.49), (.47, .83, colour*.87),
                            (.71, .91, colour), (.94, .79, colour*1.16), (1., .52, colour*1.61),
                            (.86, .43, coal*.62), (.54, .31, coal*.11)):
        ring = []
        for a, r, fracture in joints:
            split = max(0, cos(a-lean))**9
            y = h+(.13*sin(a+lean)+fracture-.19*split)*h**2
            offset = radial(a)*width*r*radius*u(.95, 1.07)
            ring.append(vec([x, y*height, z])+offset+radial(lean)*h*width*.79)
        if last:
            join(p, last, ring, tint, [.82+.31*cos(a*3+lean) for a, _, _ in joints])
        last = ring
    lid(p, ring, coal*.09)


def fin(p, x, z, w, d, height, heading):
    """Flakes shear from the face of a flow in parallel sheets, leaving bright cleavage planes."""
    u = p.rng.uniform
    slope = u(-.47, .29)
    along, across = radial(heading), radial(heading+tau/4)
    colour = glass*u(.74, 1.49)
    joint = [(i*tau/8, u(.79, 1.06), u(-.18, .18)) for i in range(8)]
    flash = [u(.71, 1.34) if i%4 else u(1.6, 2.71) for i in range(8)]
    last = []
    for h, radius in ((0, 1.28), (.39, 1.), (.76, .87), (1., .38)):
        ring = []
        for a, r, split in joint:
            lift = h*(1+(slope*cos(a)+split)*h)
            ring.append(vec([x, lift*height, z])+along*(w*cos(a)*r*radius+height*.31*h)
                        +across*(d*sin(a)*r*radius))
        if last:
            join(p, last, ring, colour*(.54+.52*h), flash)
        last = ring
    lid(p, ring, colour*2.17)


def limb(p, path, radii, colour, sides=5):
    """Carry scorched fibres continuously around the elbow of a twisted root or branch."""
    axis = unit(path[-1]-path[0])
    a = unit(np.cross(axis, up if abs(axis[1]) < .91 else radial(0)))
    b = np.cross(a, axis)
    fibres = [a*cos(i*tau/sides)+b*sin(i*tau/sides) for i in range(sides)]
    shade = [p.rng.uniform(.55, 1.48) for _ in fibres]
    last = []
    for pos, r in zip(path, radii, strict=True):
        ring = [pos+d*r for d in fibres]
        if last:
            join(p, last, ring, colour, shade)
        last = ring
    lid(p, ring, colour*1.54)


def vault(p):
    """Skylight at the collapsed end exposes a scalloped cross-section of the cooled lava."""
    u = p.rng.uniform
    ribs = 24
    # Trace the outside from right to left, then return underneath. Shear the tear line
    # back over the crown and taper down into the surviving side walls on either side.
    arch = []
    for i in range(ribs+1):
        a = i*tau/(2*ribs)
        reach = .65-.51*sin(a)**3+u(-.13, .12)
        arch.append((a, reach, u(.91, 1.1)))
    last = []
    for t, r, tint in ((0, 1., basalt*.6), (.28, .96, basalt), (.6, 1.03, basalt*.62),
                       (.88, .94, basalt), (1., .91, basalt*.7), (1., .66, oxide*.51),
                       (.87, .62, coal), (.46, .71, coal*.7), (0., .69, coal*.37)):
        ring = []
        for a, reach, k in arch:
            radius = .72*r*k*u(.91, 1.07)
            z = t*reach-(1-t)*(.66+.038*sin(7*a))
            ring.append(vec([radius*cos(a)+.11*z, radius*sin(a)*.76, z]))
        if last:
            for j in range(1, len(ring)):
                p.facet(last[j-1], last[j], ring[j], tint)
                p.facet(last[j-1], ring[j], ring[j-1], tint)
        else:
            back = ring
        last = ring
    for j in range(1, len(ring)):
        p.facet(ring[j-1], ring[j], back[j], basalt)
        p.facet(ring[j-1], back[j], back[j-1], basalt)
    for i in range(22):
        a = u(.21, 2.92)
        z = u(-.54, -.027)
        crust(p, .56*cos(a)+.11*z, z, u(.101, .212), u(.116, .231), u(.12, .23),
              basalt*u(.68, 1.5), a, .46, .403*sin(a)-.058, 6)
    for side in (-1, 1):
        talus(p, side*.555, .27, .18, .46, .153, 13)
    talus(p, -.19, .467, .34, .24, .182, 12, oxide*.61)


def finish(p, kind):
    """Project the basalt detail in tile units and temper the ash wash on obsidian."""
    pts, normals, _, colours = map(np.array, zip(*p.vertices))
    x, y, z = pts.T
    # Map the seams of adjoining stone courses at the same scale. Cylinders, boxes and
    # hewn stone otherwise use unrelated parts of the farm atlas at different densities.
    faces = np.array(p.faces)
    local = pts[faces]
    n = np.cross(local[:, 1]-local[:, 0], local[:, 2]-local[:, 0])
    axes = np.argmax(abs(n), axis=1)
    pairs = np.array([[2, 1], [0, 2], [0, 1]])[axes]
    uv = np.take_along_axis(local, pairs[:, None, :], axis=2)*1.13
    scour = np.sin(17*x+9*z+2*np.sin(23*z)-5*y)
    veins = np.sin(41*y+11*x+scour*1.9)
    colours *= (.77+.19*scour+.12*veins)[:, None]
    if kind == "glass":
        colours *= [.46, .56, .71]
    # Split the UVs where the projection changes. Share every other edge.
    keys = 3*faces + axes[:, None]
    _, first, indices = np.unique(keys.ravel(), return_index=True, return_inverse=True)
    old = faces.ravel()[first]
    p.vertices = list(zip(pts[old], normals[old], uv.reshape(-1, 2)[first], colours[old]))
    p.faces = indices.reshape(-1, 3)
