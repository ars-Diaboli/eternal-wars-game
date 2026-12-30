"""Cut courses on the founding halls and the older civic monuments."""
from math import cos, sin, tau

import numpy as np

import site_art as m


def polar(angle, r, h):
    return r*sin(angle), h, r*cos(angle)


def terrace(town):
    if town == "academy":
        # Brass zodiac parapet around the upper gallery, snowy finials above the columns.
        for j in range(16):
            a = j*tau/16
            b = (j+1)*tau/16
            m.strip(polar(a, 3.08, 6.79), polar(a, 3.08, 8.28), m.brass,
                    [(0, .185), (.19, .145), (.25, .079), (.71, .078), (.76, .17), (.87, .14), (1, .012)], 8)
            for h in (7.02, 7.79):
                m.rod(polar(a, 3.08, h), polar(b, 3.08, h), .057, m.brass, 6)
            for d in (-1, 1):
                m.beam(polar(a, 3.08, 7.4), polar((a+b)/2, 3.03, 7.4+d*.38), .067, m.iron)
                m.beam(polar(b, 3.08, 7.4), polar((a+b)/2, 3.03, 7.4+d*.38), .067, m.iron)
    elif town == "dungeon":
        # Smaller intergrown crystals and exposed geode at the base.
        for j in range(37):
            a = j*tau/37
            for k in range(4):
                t = a+.051*k
                r = m.rand(2.04, 2.85)
                h = m.rand(.52, 1.96)
                c = m.pick(("301f51", "6e499b", "9061ab", "463676"))
                m.strip(polar(t, r, .09), polar(t+.06, r+.33, h), c,
                        [(0, .19), (.68, .14), (.73, .13), (1, .008)], 5, a)
            with m.finish("Glow"):
                m.rod(polar(a, 2.83, .23), polar(a, 3.01, .64), .047, "c280ff", 5)
    elif town == "necropolis":
        # The cleft obelisk is girdled by three diminishing coronets of spines.
        for h, r in ((2, 1.61), (7.2, 1.29), (14.4, .94)):
            for j in range(12):
                a = j*tau/12
                m.beam(polar(a, r, h), polar(a+tau/12, r, h), .15, m.iron)
                m.strip(polar(a, r*.82, h-.54), polar(a, r*1.29, h+1.24), "625f62",
                        [(0,.054), (.3,.182), (.45,.133), (1,.008)], 6)
                with m.finish("Glow"):
                    m.rod(polar(a, r+.14, h+.16), polar(a, r+.22, h+.34), .066, "70c5d0", 5)
    elif town == "inferno":
        # Furnace mouths set in the battered courses, flanked by black iron jambs.
        for level, r in enumerate((5.52, 4.17, 2.87)):
            h = 2.5*level
            for j in range(1, 12):
                a = j*tau/12
                for d in (-1, 1):
                    t = a+d*.32/r
                    m.strip(polar(t, r, h+.18), polar(t, r-.37, h+1.94), m.iron,
                            [(0,.194), (.15,.169), (.76,.116), (1,.182)], 5)
                for k in range(3):
                    t = a+(k-1)*.142/r
                    with m.finish("Glow"):
                        m.rod(polar(t, r-.016, h+.44), polar(t, r-.24, h+1.46-.18*abs(k-1)),
                              .047, "ff782b", 5)
    elif town == "stronghold":
        # Paired painted targets on the fence. Bone boss and a riveted iron rim.
        for j in (-4, -3, -2, -1, 1, 2, 3, 4):
            a = j*.53
            m.rod(polar(a, 4.22, .12), polar(a, 4.22, 1.84), .11, m.oak)
            for k, c in enumerate((m.iron, "954324", "dbb77b", "883622", m.brass)):
                m.rod(polar(a, 4.27-.047*k, 1.35), polar(a, 4.20-.047*k, 1.35), .575-.118*k, c, 14)
            for i in range(10):
                u = i*tau/10
                t = a+.125*sin(u)
                m.rod(polar(t, 4.23, 1.35+.51*cos(u)), polar(t, 4.12, 1.35+.51*cos(u)), .045, m.brass, 5)
    elif town == "sylvan":
        # A living spiral stair, with amber lamps woven into the rising balustrade.
        for j in range(48):
            a = j*.151
            h = .18+j*.195
            r = 3.61-h*.076
            m.beam(polar(a, r-2.1, h), polar(a, r, h), .19, m.wood, 2.65)
            m.rod(polar(a, r, h), polar(a+.151, r-.015, h+.195), .119, m.bark, 6)
            m.rod(polar(a, r, h+.86), polar(a+.151, r-.015, h+1.055), .06, m.oak, 6)
            if j%2 == 0:
                m.rod(polar(a, r, h), polar(a, r, h+.86), .065, m.wood, 6)
            if j%6 == 0:
                with m.finish("Glow"):
                    m.strip(polar(a, r, h+.86), polar(a, r, h+1.38), "ffe69a",
                            [(0,.07), (.29,.15), (.73,.12), (1,.022)], 6)


def courses(town, hall):
    """Fit staggered relief to the trapezoids of a tower, even across a changing batter."""
    if not hall:
        terrace(town)
    if not hall and town == "sylvan":
        return
    # Keep the Academy's share for the live castle flags out of its automatic cladding.
    budget = 19460 if hall and town == "academy" else 19600
    room = budget - sum(len(p)-2 for p, _, _ in m.faces)
    panels = []
    wood = town in ("stronghold", "sylvan")
    for idx, (poly, tint, pigment) in enumerate(m.faces):
        if len(poly) != 4 or idx in m.slots or pigment in (m.brass, m.iron):
            continue
        p = np.asarray(poly)
        if np.ptp(p[:, 1]) < .32:
            continue
        if abs(p[0, 1]-p[1, 1]) > .01:
            p = np.roll(p, 1, axis=0)
        if abs(p[0, 1]-p[1, 1]) > .01 or abs(p[2, 1]-p[3, 1]) > .01:
            continue
        if p[0, 1] > p[2, 1]:
            p = np.roll(p, 2, axis=0)
        width = np.linalg.norm(p[1]-p[0])
        rise = np.linalg.norm(p[3]-p[0])
        if width < .33 or rise < .33 or np.linalg.norm(p[2]-p[3]) < .16:
            continue
        n = np.cross(p[1]-p[0], p[3]-p[0])
        n /= max(np.linalg.norm(n), 1e-8)
        if n[1] < -.25 or n[2] < -.65:
            continue
        panels.append((width*rise*(1+.55*n[2]), p, n, width, rise, tint, pigment))
    # Process complete panels in order of importance. Edge returns taper into the original backing.
    for _, p, n, width, rise, tint, pigment in sorted(panels, key=lambda a: -a[0]):
        boards = wood or pigment in m.woods
        roof = n[1] > .25
        rows = max(1, round(rise/(.41 if roof else 2.48 if boards else .57)))
        cols = max(1, round(width/(.33 if boards or roof else .93)))
        cost = (rows*cols + (rows//2 if not boards else 0))*10
        if cost > room:
            continue
        room -= cost
        for row in range(rows):
            low, high = (row+.018)/rows, (row+.982)/rows
            u, v = p[:2]*(1-low)+p[3:1:-1]*low
            w, x = p[:2]*(1-high)+p[3:1:-1]*high
            stagger = .5 if row%2 and not boards else 0
            for col in range(cols+int(stagger>0)):
                a = (max(0, col-stagger)+.019)/cols
                b = (min(cols, col+1-stagger)-.019)/cols
                depth = n*m.rand(.023, .056)
                q = np.array([u+(v-u)*a, u+(v-u)*b, w+(x-w)*b, w+(x-w)*a])
                front = q + depth
                if roof:
                    front[2:] -= depth*.8
                shade = tint*m.rand(.73, 1.06)
                m.faces.append((front, shade, pigment))
                for i in range(4):
                    m.faces.append(([q[i-1], q[i], front[i], front[i-1]], shade*.69, pigment))
        if room < 10:
            break
