"""Primal Fury sites. The horn teaches Rally, the drums Intimidate and the pyres Terror."""

from math import cos, sin, tau

import numpy as np
from site_art import beam, box, face, faces, finish, rand, rng, rod, strip, unit
from site_ironwork import panel, plate, roundel

brown = "5c3521"
red = "823825"
gold = "e9b55e"
dark = "47312b"
brass = "ab6f35"
ivory = "ffe6ae"
stone = ("8e7c68", "867764", "aa9983", "9e8976", "797066")
wood = ("754323", "8a532b", "613825", "7e5233")
pick = rng.choice


def footing(x, z, w, d):
    for i in range(3):
        for j in range(3):
            box(
                x + w * (i - 1) / 3,
                0,
                z + d * (j - 1) / 3,
                w * 0.324,
                rand(0.111, 0.14),
                d * 0.322,
                pick(stone),
                0.042,
            )
    with finish("Timber"):
        for u in (-1, 1):
            box(x + u * w * 0.336, 0.093, z, 0.105, 0.112, d * 0.952, brown)
        for i in range(6):
            box(x, 0.19, z + (i - 2.5) * d * 0.157, w * 0.972, 0.072, d * 0.151, pick(wood))
    with finish("Alloy"):
        for u in (-1, 1):
            for v in (-1, 1):
                box(x + u * w * 0.35, 0.185, z + v * d * 0.425, 0.055, 0.087, d * 0.115, brass)


def horn(level):
    def centre(t):
        return np.array(
            [
                -0.38 + 0.63 * t,
                0.914 + 0.096 * t + 0.254 * t**3 + 0.092 * (level - 1),
                -0.319 - 0.62 * t + 0.462 * t**3,
            ]
        )

    def ring(t, r):
        b = unit(centre(t + 0.001) - centre(t - 0.001))
        a = unit(np.cross(b, [0, 1, 0]))
        v = np.cross(b, a)
        return [centre(t) + r * (a * cos(i * tau / 16) + v * sin(i * tau / 16)) for i in range(16)]

    # Open, fully modelled bell with a recessed cone and a rolled bronze lip.
    def sweep(knots):
        prev = None
        for t, r, c in knots:
            cur = ring(t, r)
            if prev:
                for i in range(16):
                    face([prev[i - 1], prev[i], cur[i], cur[i - 1]], c, rand(0.84, 1.08))
            prev = cur

    with finish("Weathered"):
        sweep(
            [
                (0.03, 0.046, ivory),
                (0.144, 0.063, "bf9362"),
                (0.232, 0.075, "eac997"),
                (0.46, 0.1, "ffeab8"),
                (0.63, 0.121, "fff1cb"),
                (0.78, 0.147, ivory),
                (0.932, 0.176, "e4c188"),
            ]
        )
        sweep(
            [
                (0.99, 0.157, dark),
                (0.922, 0.145, "895631"),
                (0.84, 0.113, "5c3726"),
                (0.71, 0.078, "291c19"),
                (0.689, 0.001, "180f14"),
            ]
        )
    with finish("Alloy"):
        sweep(
            [
                (-0.047, 0.001, dark),
                (-0.045, 0.049, brass),
                (0.015, 0.05, gold),
                (0.028, 0.044, dark),
                (0.04, 0.05, brass),
                (0.106, 0.066, brass),
                (0.124, 0.062, gold),
            ]
        )
        for a, b, r in ((0.193, 0.238, 0.082), (0.771, 0.807, 0.158)):
            sweep([(a - 0.012, r - 0.01, dark), (a, r, gold), (b, r + 0.004, brass), (b + 0.01, r, gold)])
        sweep(
            [
                (0.874, 0.161, dark),
                (0.883, 0.177, gold),
                (0.946, 0.183, brass),
                (0.967, 0.195, gold),
                (1, 0.195, brass),
                (1.016, 0.189, gold),
                (1.019, 0.164, ivory),
                (0.989, 0.155, brass),
            ]
        )
    with finish("Timber"):
        # A pegged oak crosspiece and two hide slings take the weight of the horn.
        top = 1.38 + 0.092 * (level - 1)
        for s in (-1, 1):
            x = s * 0.37
            box(x, 0.61, -0.775, 0.092, top - 0.59, 0.106, pick(wood))
            beam((x, top-0.234, -0.78), (0.17*s, top-0.013, -0.78), 0.066, brown)
            box(x, top-0.141, -0.775, 0.122, 0.076, 0.144, dark)
            rod((x, top-0.018, -0.674), (x, top-0.018, -0.704), 0.026, brass, 6)
        box(0, top-0.078, -0.774, 0.877, 0.116, 0.135, "764326")
        for t, rad in ((0.214, 0.065), (0.79, 0.146)):
            x, y, z = centre(t)
            beam((x, top-0.026, -0.78), (x, top-0.026, z), 0.055, brown)
            with finish("Alloy"):
                rod((x, top-0.1, z), (x, top+0.058, z), 0.033, "614637", 6)
            for s in (-1, 1):
                beam((x, y, z + s*rad), (x, top - 0.061, z), 0.031, "613422")


def tribunal(level):
    footing(0, -0.5, 0.866, 0.856)
    h = 0.716 + 0.082 * (level - 1)
    with finish("Timber"):
        for s in (-1, 1):
            x = s * 0.374
            box(x, 0.22, -0.776, 0.124, h - 0.164, 0.127, pick(wood))
            for y in (0.316, h - 0.09):
                with finish("Alloy"):
                    box(x, y, -0.776, 0.144, 0.062, 0.141, brass)
            beam((x, 0.27, -0.245), (x, h - 0.092, -0.775), 0.071, brown)
            box(x, 0.248, -0.168, 0.101, 0.207, 0.112, pick(wood))
            with finish("Alloy"):
                box(x, 0.435, -0.168, 0.115, 0.04, 0.123, brass)
            strip(
                (x, h + 0.044, -0.776),
                (x, h + 0.341, -0.808),
                "dfb477",
                [(0, 0.073), (0.19, 0.061), (1, 0.006)],
                7,
            )
        box(0, h - 0.108, -0.789, 0.866, 0.095, 0.102, pick(wood))
        for i in range(7):
            box((i - 3) * 0.089, 0.261, -0.849, 0.084, h - 0.303, 0.054, pick(wood))
        box(0, 0.255, -0.208, 0.618, 0.205, 0.135, brown)
        box(0, 0.445, -0.215, 0.647, 0.049, 0.166, pick(wood))
    at = panel(0, 0.521, -0.201, 0.445)
    # A shield of dyed hide under the bell.
    with finish("Alloy"):
        plate(at, roundel(14, 0.198), -0.022, 0.022, "483736", 0.983)
        plate(at, roundel(14, 0.184), 0.021, 0.034, "826247")
        plate(at, roundel(10, 0.056), 0.045, 0.091, "563f36", 0.65)
    with finish("Weathered"):
        plate(at, roundel(14, 0.164), 0.033, 0.048, red)
        for i in (-1, 1):
            beam(at(-0.09, -0.044+i*0.037, 0.052), at(0.088, 0.043+i*0.037, 0.052), 0.013, "a15b32")
    # Broad bronze nail crowns on the shield and post bands.
    with finish("Alloy"):
        for i in range(8):
            a = (i + 0.5) * tau / 8
            rod(
                at(0.151 * cos(a), 0.151 * sin(a), 0.043),
                at(0.151 * cos(a), 0.151 * sin(a), 0.061),
                0.017,
                "554e43",
                6,
            )
        for s in (-1, 1):
            for h1 in (0.324, h - 0.084):
                rod((s * 0.372, h1, -0.715), (s * 0.372, h1, -0.68), 0.023, gold, 6)
    for s in (-1, 1):
        for i in range(3):
            y = 0.311 + i * 0.053
            rod((s * 0.371, y, -0.169), (s * 0.371, y + 0.023, -0.169), 0.068, "c2995e", 8)
        box(s * 0.269, 0.254, -0.273, 0.064, 0.209, 0.204, pick(wood))
        # Threaded offerings of amber and split bone.
        for j in range(3):
            t = 0.11 * j
            z = -0.463 - t
            with finish("Weathered"):
                strip(
                    (s * 0.372, h - 0.309, z),
                    (s * 0.372, h - 0.126 + t * 0.252, z - 0.021),
                    ivory,
                    [(0, 0.004), (0.75, 0.041), (1, 0.029)],
                    6,
                )
                rod(
                    (s * 0.372, h - 0.152 + t * 0.252, z - 0.021),
                    (s * 0.372, h - 0.113 + t * 0.252, z - 0.022),
                    0.041,
                    "a9391b",
                    6,
                )
        with finish("Timber"):
            rod((s * 0.372, h - 0.13, -0.446), (s * 0.372, h - 0.034, -0.79), 0.027, "644225", 6)
    horn(level)


def hide_drum(s):
    x, z = s * 0.969, -0.443
    footing(s * 0.948, -0.5, 0.902, 0.859)
    start = len(faces)

    def ring(h, r, c):
        strip((x, h, z), (x, h + 0.035, z), c, [(0, r), (0.34, r + 0.008), (1, r)], 16)

    with finish("Timber"):
        strip(
            (x, 0.26, z),
            (x, 0.943, z),
            brown,
            [(0, 0.253), (0.163, 0.237), (0.417, 0.306), (0.867, 0.342), (1, 0.321)],
            16,
        )
    with finish("Alloy"):
        ring(0.28, 0.267, brass)
        ring(0.53, 0.311, brass)
        ring(0.837, 0.344, brass)
        ring(0.908, 0.354, "a27336")
    with finish("Weathered"):
        # Rope knots and leather lacings.
        for i in range(12):
            a = i * tau / 12
            lo = (x + 0.32 * cos(a), 0.532, z + 0.32 * sin(a))
            for b in (-0.245, 0.245):
                rod(lo, (x + 0.356 * cos(a + b), 0.886, z + 0.356 * sin(a + b)), 0.013, "e0ac6d", 5)
        strip((x, 0.937, z), (x, 0.961, z), "b38355", [(0, 0.334), (1, 0.299)], 16)
        # Three tapering russet claw cuts on the stretched hide.
        at = panel(x, 0.963, z, tau / 4)
        for i in (-1, 0, 1):
            v = 0.226 - 0.05 * abs(i)
            plate(
                at,
                [
                    (0.11 * i + 0.022, -v),
                    (0.11 * i + 0.053, -v + 0.176),
                    (0.11 * i - 0.051, v),
                    (0.11 * i - 0.049, v - 0.119),
                ],
                0,
                0.006,
                "783725",
            )
    if s > 0:
        # Lean this drum inward on a wooden wedge, with a loose leather tie at the rim.
        with finish("Timber"):
            for i in range(3):
                beam((x+0.128, 0.941, z+0.31), (x+0.141+i*0.024, 0.66+i*0.055, z+0.34), 0.017, "9e6938")
        pivot = np.array([x, 0.252, z])
        a = 0.211
        rotate = np.array([[cos(a), -sin(a), 0], [sin(a), cos(a), 0], [0, 0, 1]])
        for points, _, _ in faces[start:]:
            points[:] = (points-pivot) @ rotate.T + pivot
        box(x+0.125, 0.249, z, 0.21, 0.061, 0.34, brown)
    else:
        # Splintered shingle hood shelters the rear half. Leave the drumhead visible.
        with finish("Timber"):
            for t in (-1, 1):
                u = x+t*0.355
                box(u, 0.251, -0.666, 0.065, 0.785, 0.089, pick(wood))
                beam((u, 0.853, -0.663), (u, 1.086, -0.488), 0.057, brown)
            box(x, 1.008, -0.697, 0.816, 0.075, 0.087, brown)
            for i in range(7):
                u = x + (i-3)*0.114
                lip = rand(-0.485, -0.41)
                edge = [(u-0.055, 1.162, -0.82), (u-0.055, 1.04, lip),
                        (u+0.055, 1.04, lip), (u+0.055, 1.162, -0.82)]
                face(edge, pick(wood))
                for j, a in enumerate(edge):
                    b = edge[j-1]
                    face([a, b, (b[0], b[1]-0.037, b[2]), (a[0], a[1]-0.037, a[2])], brown)


def standard(s, level):
    x = s * 0.849
    z = -0.855
    h = 1.31 if level == 2 else 1.516
    with finish("Timber"):
        rod((x, 0.25, z), (x, h, z), 0.065, brown)
        rod((x - 0.3, h - 0.158, z), (x + 0.3, h - 0.158, z), 0.036, "77462a")
    with finish("Alloy"):
        strip(
            (x, h - 0.135, z),
            (x, h + 0.198, z),
            brass,
            [(0, 0.05), (0.34, 0.078), (0.54, 0.054), (0.69, 0.09), (1, 0.003)],
            6,
        )
        for u in (-1, 1):
            rod((x + u * 0.247, h - 0.158, z), (x + u * 0.307, h - 0.158, z), 0.052, gold)
    with finish("Weathered"):

        def p(i, v):
            return (
                x + s * (0.162 + i * 0.144 + 0.038 * sin(i * 1.34)),
                h - 0.138 - 0.064 * i + 0.031 * cos(i * 2) - v * (0.301 - 0.071 * i),
                z + 0.044 + 0.052 * sin(i * 2),
            )

        for i in range(3):
            for lo, hi, c in [(0, 0.14, "cd9035"), (0.14, 0.86, "b13722"), (0.86, 1, "d9a14b")]:
                pts = [p(i, lo), p(i, hi), p(i + 1, hi), p(i + 1, lo)]
                for poly in (pts, pts[::-1]):
                    face(poly, c)


def pyre(s):
    x, z = s * 0.995, 0.45
    footing(x, z, 0.827, 0.896)
    strip(
        (x, 0.254, z),
        (x, 0.729, z),
        "746152",
        [(0, 0.325), (0.21, 0.341), (0.36, 0.237), (0.81, 0.228), (1, 0.308)],
        10,
    )
    with finish("Alloy"):
        strip((x, 0.68, z), (x, 0.935, z), dark, [(0, 0.168), (0.35, 0.312), (0.816, 0.35), (1, 0.325)], 12)
        for h, r in ((0.41, 0.271), (0.836, 0.347), (0.898, 0.366)):
            rod((x, h, z), (x, h + 0.043, z), r, brass, 12)
        for i in range(10):
            a = tau * i / 10
            rod(
                (x + 0.239 * cos(a), 0.414, z + 0.239 * sin(a)),
                (x + 0.336 * cos(a), 0.846, z + 0.336 * sin(a)),
                0.03,
                brass,
                5,
            )
    for i in range(7):
        a = i * tau / 7
        with finish("Weathered"):
            strip(
                (x + 0.302 * cos(a), 0.828, z + 0.302 * sin(a)),
                (x + 0.396 * cos(a), 1.103, z + 0.396 * sin(a)),
                ivory,
                [(0, 0.06), (0.56, 0.038), (1, 0.005)],
                6,
            )
        with finish("Glow"):
            for r, h, c in ((0.174, rand(0.196, 0.312), "ff6b15"), (0.061, rand(0.28, 0.418), "ffc14a")):
                k, m = x + r * cos(a), z + r * sin(a)
                strip(
                    (k, 0.938, m),
                    (k + 0.076, 0.934 + h * (0.37 if s < 0 else 1), m - 0.04),
                    "b34820" if s < 0 else c,
                    [(0, 0.088), (0.45, 0.065), (1, 0.003)],
                    5,
                    rough=0.09,
                )
    if s < 0:
        with finish("Timber"):
            for j in range(5):
                box(x + (j-2)*0.123, 0.248, 0.09, 0.115, rand(0.68,0.87), 0.072, "392722")
            box(x, 0.463, 0.052, 0.693, 0.102, 0.055, "201b19")


def draw(level):
    tribunal(level)
    if level >= 2:
        for s in (-1, 1):
            hide_drum(s)
            standard(s, level)
            if level == 3:
                pyre(s)
