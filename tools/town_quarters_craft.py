"""Fit raised work to the exposed faces of dwellings and upgraded halls.

At 1440p the fitted plots span 91–373 equivalent pixels. The caller budgets
against the 24k, 36k or 48k cap. Aim for 29–31k on dwellings and 38–42k
on developed halls. Keep the original bounds and the approach open.
"""
from math import cos, sin, tau

import numpy as np

import site_art as art


# Recess, trim, ceremonial metal and the outline of one blind bay. The curved
# outlines are broken into short straight pieces like the original masonry.
_CRAFT = {
    "haven": ("57443b", "d7c6a9", "eab252", ((0, .66), (.16, .86), (.5, .99))),
    "academy": ("304665", "dae6ee", "eba751", ((0, .62), (.075, .81), (.26, .95), (.5, 1))),
    "necropolis": ("241f29", "898593", "a7ccd5", ((0, .57), (.13, .78), (.5, 1))),
    "dungeon": ("30223e", "817690", "c496de", ((0, .74), (.5, 1))),
    "inferno": ("351b19", "914734", "ed8a41", ((0, .69), (.22, .97), (.5, .97))),
    "stronghold": ("452e25", "a46242", "e3ceb3", ((0, .82), (.5, 1))),
    "sylvan": ("312e27", "ac8b5a", "ded384", ((0, .41), (.12, .74), (.34, .87), (.5, 1))),
    "swamp-bestiary": ("233531", "948052", "dfbb6b", ((0, .66), (0, .77), (.22, .77),
                                                       (.22, .96), (.5, .96))),
}


def _panels():
    """Rank cladding by exposed area from the street and both side views."""
    ids = [i for i, (face, _, _) in enumerate(art.faces)
           if len(face) == 4 and art.slots.get(i) not in ("Glow", "Flame", "Crystal", "Leaf", "Fungus")]
    p = np.array([art.faces[i][0] for i in ids])
    lo, hi = p.min(axis=(0, 1)), p.max(axis=(0, 1))
    edge = np.roll(p, -1, axis=1) - p
    cross = np.cross(edge[:, 0], -edge[:, 3])
    area = np.linalg.norm(cross, axis=1)
    normal = cross / np.maximum(area[:, None], 1e-8)
    mid = p.mean(axis=1)
    # Avoid twisted stones, trunks and thatch with no common mounting plane.
    planar = abs((edge[:, 1] * normal).sum(axis=1)) < .012
    valid = (planar & (area > .038) & (mid[:, 1] > .18)
             & (np.linalg.norm(edge, axis=2).min(axis=1) > .066))
    # A coarse depth grid keeps the budget on the exterior. Sampling the
    # corners as well as the centre lets overhangs cast partial cover.
    samples = np.concatenate((p, mid[:, None]), axis=1)
    score = np.zeros(len(p))
    for dx in (0, -.62, .62):
        x, y, z = samples.transpose(2, 0, 1)
        depth = z + dx*x + .18*y
        u, v = x - dx*z, y - .18*z
        ix = ((u - u.min()) * 8).astype(int)
        iy = ((v - v.min()) * 8).astype(int)
        cell = iy*(ix.max()+1) + ix
        front = np.full(cell.max()+1, -np.inf)
        np.maximum.at(front, cell, depth)
        visible = (depth > front[cell] - .095).mean(axis=1)
        facing = normal[:, 2] + dx*normal[:, 0] + .18*normal[:, 1]
        score = np.maximum(score, visible * facing / (1 + abs(dx)))
    for i in np.argsort(-score*area, kind="stable"):
        if not valid[i] or score[i] < .05:
            continue
        # Index a course from the lower left of the face, looking in.
        start = np.argmin(p[i, :, 1] + np.roll(p[i, :, 1], -1))
        q = np.roll(p[i], -start, axis=0)
        n = normal[i]
        clearance = np.where(n > 0, hi - q.max(axis=0), q.min(axis=0) - lo)
        relief = min(.085, (clearance / np.maximum(abs(n), 1e-6)).min())
        if relief > .006:
            yield ids[i], q, n, relief


def _wing(town, level, points, high, pier, hall):
    """Side aisle, open cloister or a low boundary with a pierced stone rail."""
    m = art.m
    dark, pale, metal, _ = _CRAFT[town]
    wood = town in ("stronghold", "sylvan")
    sharp = town in ("inferno", "dungeon", "necropolis")
    wall = {"haven": "af9d82", "academy": "778aa3", "necropolis": "514d58",
            "dungeon": "453552", "inferno": "502f29", "stronghold": "714531",
            "sylvan": "775738", "swamp-bestiary": "626445"}[town]
    cap = {"academy": "40778e", "haven": "516079", "sylvan": "536647",
           "swamp-bestiary": "467064"}.get(town, dark)
    span_count = len(points)-1
    timber = "Timber" if wood else "Weathered"
    r = pier
    for j, (x, z) in enumerate(points):
        sides = 6 if wood or sharp else 10
        h = high * (.72 if j == 0 and not hall else 1)
        with art.finish(timber):
            # Recessed plinth, battered shaft and a flared capital.
            m.strip((x, 0, z), (x, h, z), wall,
                    [(0, 1.53*r), (.10, 1.53*r), (.14, 1.21*r), (.22, 1.21*r),
                     (.25, .86*r), (.77, .70*r), (.86, 1.19*r), (1, 1.18*r)], sides)
            for i in range(sides):
                a = tau*i/sides
                ux, uz = cos(a)*r, sin(a)*r
                # Sunlit reeds on the shaft, rising into the projecting abacus.
                m.strip((x+1.04*ux, .19*h, z+1.04*uz), (x+ux, .93*h, z+uz),
                        pale if i % 3 == 0 else wall,
                        [(0,.24*r), (.16,.184*r), (.67,.14*r), (.91,.26*r), (1,.31*r)], 5)
        with art.finish("Alloy"):
            for y, rad in ((.21, 1.29), (.85, 1.28), (.98, 1.34)):
                m.rod((x, y*h, z), (x, (y+.047)*h, z), r*rad, metal if level>1 else pale, sides)

        # Vary silhouettes at the ends. Gothic crockets, the desert's split
        # tusks, elven buds and the domed caps of the northern observatories.
        if j == span_count and not hall:
            continue
        if sharp or wood:
            for s in (-1, 1):
                m.strip((x+s*.4*r, h, z), (x+s*1.35*r, h+2.6*r, z-.38*r), metal if wood else pale,
                        [(0, .56*r), (.36,.38*r), (.74,.235*r), (1,.046*r)], 6)
            m.strip((x, h, z), (x, h+3.89*r, z), cap,
                    [(0,.86*r), (.52,.51*r), (1,.031*r)], sides)
        else:
            m.strip((x, h, z), (x, h+2.31*r, z), cap,
                    [(0,1.43*r), (.18,1.41*r), (.57,r), (.79,.72*r), (1,.21*r)], sides)
            with art.finish("Alloy"):
                m.strip((x, h+2*r, z), (x,h+3*r,z), metal, [(0,.23*r), (.55,.44*r), (1,.1*r)], 7)

    for j, ((ax, az), (bx, bz)) in enumerate(zip(points, points[1:])):
        a = np.array([ax, 0., az])
        step = np.array([bx, 0., bz]) - a
        def at(t, y):
            return a + t*step + (0, y*high, 0)
        def crown(t):
            foot = 1 - (.28*(1-t) if j == 0 and not hall else 0)
            if wood:
                return foot - .03 - .25*(1-abs(2*t-1))
            return foot - .22 + .24*(1-abs(2*t-1)**(1.05 if sharp else 2.4))

        with art.finish(timber):
            for row in range(2):
                for k in range(5):
                    m.beam(at(k/5, .04+.075*row), at((k+.989)/5, .04+.075*row),
                           high*.078, art.pick((dark, wall, wall)), 2.3)
            for y in (.16, .37):
                m.beam(at(0, y), at(1, y), .57*r, pale, 1.4)
            for k in range(1, 7):
                t = k/7
                m.strip(at(t,.14), at(t,.38), wall,
                        [(0,.35*r), (.24,.21*r), (.54,.31*r), (.80,.16*r), (1,.32*r)], 6)
            count = 8 if wood else 12
            for k in range(count):
                t, u = k/count, (k+.985)/count
                for rise, colour, width in ((0,wall,1), (.061,pale,.61), (.11,cap,.68)):
                    m.beam(at(t,crown(t)+rise), at(u,crown(u)+rise), r*width, colour, 1.65)


def _aisles(town, plot, level, room):
    """Follow the flanks of the building, preserving the street entrance."""
    hall = plot == "town-hall"
    vertices = np.concatenate([p for p, *_ in art.faces])
    lo, hi = vertices.min(axis=0), vertices.max(axis=0)
    w, h, d = hi-lo
    # Chapels and colleges have full cloisters. Keep pens and training grounds
    # open at the front. Their second rail returns behind the enclosure.
    kind = plot.split(".")[-1]
    paired = hall or kind in ("monk", "paladin", "zealot", "sorcerer", "lich", "naga",
                               "vampire", "medusa", "devil", "shaman", "druid")
    count = 4 if hall else 2 if paired else 3
    side = 1 if sum(map(ord, kind)) % 2 else -1
    depth = min(.66*d, .77*w)
    high = min(h*(.29 if paired else .22), .72*depth, .59*w)
    r = min(.091*high, .105*depth, .063*w)
    front = hi[2] - 1.91*r
    enclosure = kind in ("archer", "snow-maiden", "djinn", "skeleton", "death-weaver",
                         "shadow-mistress", "goblin", "orc", "centaur", "wolf-rider",
                         "cyclops", "ogre", "hell-hound", "pit-fiend", "tormentor", "pixie",
                         "treant", "blade-dancer", "druid", "moon-doe", "satyr", "fire-bird",
                         "basilisk", "gorgon", "owlbear", "mantis")
    for s in (side, -side) if paired or enclosure else (side,):
        x = (lo[0] if s<0 else hi[0]) - s*2.03*r
        points = [(x-s*.18*w, front), (x, front-.13*depth)]
        for i in range(1,count):
            points.append((x,front-(.13+.84*i/(count-1))*depth))
        if enclosure and s != side:
            points = [(u, hi[2]+lo[2]-v) for u, v in points]
        mark = len(art.faces)
        _wing(town, level, points, high, r, hall)
        cost = sum(len(p)-2 for p, *_ in art.faces[mark:])
        if cost > room:
            for i in range(mark,len(art.faces)):
                art.slots.pop(i,None)
            del art.faces[mark:]
            break
        room -= cost
    return room


def draw(town, plot, level, room):
    shade, trim, gilding, arch = _CRAFT[town]
    fine = level > (2 if plot == "town-hall" else 1)
    panels = list(_panels())
    if town == "academy" and plot == "town-hall":
        # Reserve the rooftop trim allowance for the live flags on the castle.
        room -= 280 if level == 4 else 140
    room = _aisles(town, plot, level, room)
    for index, q, normal, relief in panels:
        if room < 10:
            break
        _, tint, pigment = art.faces[index]
        slot = art.slots.get(index, "Timber" if pigment in art.woods else "Weathered")
        # Average width and height also work for the tapered faces of a spire.
        w, h = (np.linalg.norm(q - np.roll(q, -1, axis=0), axis=1).reshape(2, 2).mean(axis=0))
        height = min(relief, .19 * min(w, h))

        def point(u, v, d):
            low = q[0] + u*(q[1] - q[0])
            high = q[3] + u*(q[2] - q[3])
            return low + v*(high - low) + normal*(d * height)

        def emit(points, paint, scale):
            nonlocal room
            art.slots[len(art.faces)] = slot
            art.faces.append((points, (tint if paint == pigment else art.color(paint))*scale, paint))
            room -= len(points) - 2

        def panel(u, v, du, dv, paint, depth):
            # A four-sided bevel leaves mortar lines and catches grazing light.
            corners = [(u, v), (u+du, v), (u+du, v+dv), (u, v+dv)]
            back = [point(x, y, -.12) for x, y in corners]
            front = [point(.90*x+.10*(u+du/2), .90*y+.10*(v+dv/2), depth) for x, y in corners]
            for k, brightness in enumerate((.71, .58, .89, 1.13)):
                emit([back[k-1], back[k], front[k], front[k-1]], paint, brightness)
            emit(front, paint, art.rand(.88, 1.09))

        if abs(normal[1]) < .16 and min(w, h) > .64 and h >= .91 and room >= 100:
            # Recessed bays in the broad piers. Keep the mouldings shallow so
            # existing window frames, door leaves and gallery rails stand proud.
            width = min(w*.83, 1.54)
            rise = min(h*.84, width*1.98)
            count = min(5, max(1, int(w / width)))
            for j in range(count):
                if room < 100:
                    break
                cx = (j+.5)/count
                top = .90
                xscale, yscale = width/w, rise/h
                border = [(0, 0), (1, 0)] + [(1-x, y) for x, y in arch] + list(reversed(arch[:-1]))
                def at(x, y, d, k=1):
                    return point(cx + (x-.5)*xscale*k, top - (.5-(y-.5)*k)*yscale, d)

                centre = at(.5, .5, .15)
                inner = [at(x, y, .15, .81) for x, y in border]
                crown = [at(x, y, .90, .91) for x, y in border]
                base = [at(x, y, -.12) for x, y in border]
                for i in range(len(border)):
                    emit([centre, inner[i-1], inner[i]], shade, .89)
                    emit([inner[i-1], crown[i-1], crown[i], inner[i]], trim, .65)
                    emit([crown[i-1], base[i-1], base[i], crown[i]], trim, 1.03)
                if fine:
                    panel(cx - .045*xscale, top-.86*yscale, .09*xscale, .65*yscale, gilding, 1)
            continue

        if max(w, h) > min(w, h)*3:
            # Straps on exposed ends of rafters, beam joints and palisades.
            for k in (.075, .76):
                if room < 10:
                    break
                u, v, du, dv = (k, .035, .165, .93) if w > h else (.035, k, .93, .165)
                panel(u, v, du, dv, gilding if fine and k > .5 else trim, .85)
        else:
            # Break up long roof courses with fitted slates and cap the
            # individual quoins of the staggered masonry with dressed faces.
            columns = min(6, max(1, round(w/.42)))
            rows = min(5, max(1, round(h/.4)))
            for k in range(min(columns*rows, room//10)):
                i, j = divmod(k, columns)
                panel((j+.018)/columns, (i+.018)/rows, .964/columns, .964/rows,
                      pigment, art.rand(.49, .96))
