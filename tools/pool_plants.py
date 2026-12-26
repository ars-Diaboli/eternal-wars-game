"""Rooted bank grasses and floating leaves for the opaque pool meshes."""
from math import cos, sin, tau


# Young blade, weathered tip, half-width, reach, seed probability.
_GRASSES = {
    'sedge': ((85, 100, 58), (156, 154, 95), .046, .38, 0),
    'rush':  ((69, 92, 75), (143, 151, 105), .026, .23, .42),
    'reed':  ((97, 103, 63), (181, 161, 98), .036, .29, .84),
    'dry':   ((125, 102, 69), (201, 173, 124), .028, .36, .34),
}


def _shade(color, gain):
    return tuple(round(c*gain) for c in color)


def _pads(add, tri, u, x, z, y, angle, scale):
    # Older leaves have a broad scalloped edge. Leave the slit open all
    # the way back to the depressed point where the stalk meets the blade.
    leaves = [(-.09, -.07, .206, 14), (.237, -.115, .151, 11),
              (.047, .232, .135, 10), (-.27, .146, .086, 8)]
    theta = angle+u(-.85, .85)
    for i, (dx, dz, r, sections) in enumerate(leaves):
        cx = x+scale*(dx*cos(theta)-dz*sin(theta)+u(-.027, .027))
        cz = z+scale*(dx*sin(theta)+dz*cos(theta)+u(-.027, .027))
        size = scale*r*u(.9, 1.07)
        level = y+.0053+i*.0007
        slit = u(.24, .58)
        start = theta+u(0, tau)
        tone = _shade((81, 102, 68) if i else (86, 93, 54), u(.82, 1.15))
        centre = add(cx, cz, level, _shade(tone, .63))
        for j in range(sections+1):
            a = start+(tau-slit)*j/sections
            length = size*(.96+.09*cos(2*a-theta)+u(-.04, .04))
            if j in (0, sections):
                length *= .77
            vx, vz = length*cos(a), length*sin(a)
            curl = .002+.0013*cos(3*a+theta)+u(0, .0011)
            inner = add(cx+.52*vx, cz+.52*vz, level+.0008, _shade(tone, 1.1 if j%2 else .93))
            edge = add(cx+vx, cz+vz, level+curl, _shade(tone, u(.84, 1.21)))
            if j:
                tri(centre, inner, prev)
                tri(prev, inner, rim)
                tri(rim, inner, edge)
            prev, rim = inner, edge


def _seed(add, tri, u, x, z, y, angle, h, color):
    """A thin stalk and a rust-brown, tapered seed spike in 21 triangles."""
    dx, dz = h*.16*cos(angle), h*.16*sin(angle)
    rings = [(-.09, .013, _shade(color, .49)), (.78, .008, color),
             (.81, .033, (87, 56, 38)), (.966, .026, (146, 97, 58))]
    for i, (t, r, shade) in enumerate(rings):
        row = []
        for j in range(3):
            a = angle+tau*j/3
            row.append(add(x+dx*t+r*h*cos(a), z+dz*t+r*h*sin(a), y+h*t, _shade(shade, u(.84, 1.16))))
        if i:
            for j in range(3):
                tri(prev[j-1], row[j-1], prev[j])
                tri(prev[j], row[j-1], row[j])
        prev = row
    tip = add(x+dx, z+dz, y+h, (184, 145, 90))
    for j in range(3):
        tri(row[j-1], tip, row[j])


def clump(add, tri, rng, x, z, y, angle, height, style):
    """Place one clump at the waterline. The local wind bends it toward the pool."""
    u = rng.uniform
    if style == 'pad':
        _pads(add, tri, u, x, z, y, angle, height)
        return
    blade, tip, width, reach, seed = _GRASSES[style]
    stalk = rng.random() < seed
    if stalk:
        _seed(add, tri, u, x, z, y, angle+u(-1.6, 1.6), height*u(.87, 1.), blade)
    # Two strips with separate normals. Ten triangles per blade including
    # its back, with an outward fold and a slight roll at the last joint.
    count = rng.randint(6, 7) if stalk else rng.randint(8, 10)
    for i in range(count):
        a = angle+i*2.4+u(-.39, .39)
        h = height*u(.52, .97)
        w = width*height*u(.68, 1.18)
        out = height*reach*u(.49, 1.03)
        foot = height*u(.018, .086)
        sway = .056*height
        bend = u(-.48, .48)
        tone = _shade(blade, u(.78, 1.21))
        blade_points = []
        for t, rise, breadth, light in [(0, -.1, .53, .42), (.17, .45, 1, .86), (.56, .80, .64, 1.13)]:
            turn = a+bend*t
            cx = x+foot*cos(a)+t*(out*cos(turn)+sway*cos(angle))
            cz = z+foot*sin(a)+t*(out*sin(turn)+sway*sin(angle))
            for side in (-1, 1):
                b = side*w*breadth
                blade_points.append((cx-b*sin(turn), cz+b*cos(turn), y+rise*h,
                                     _shade(tone, light*(1+.08*side))))
        droop = u(.61, .92) if style in ('dry', 'sedge') and i%2 else 1
        blade_points.append((x+foot*cos(a)+out*cos(a+bend)+sway*cos(angle),
                             z+foot*sin(a)+out*sin(a+bend)+sway*sin(angle),
                             y+droop*h, _shade(tip, u(.73, 1.14))))
        for back in (False, True):
            v = [add(*p) for p in blade_points]
            for j in range(5):
                a1, a2 = (j+1, j) if (j%2) != back else (j, j+1)
                tri(v[a1], v[a2], v[j+2])
