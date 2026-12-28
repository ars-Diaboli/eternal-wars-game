"""School emblems in relief, with the icon's top pointing up the tilted disk."""

from math import cos, hypot, sin, tau

from site_art import face, finish
from site_ironwork import roundel


def emboss(at, sections, a, b, d=0.08, height=0.036, wall=0.005):
    """Left edge, high ridge and right edge of a strip, traversed upwards."""
    prev = None
    for x, y, u, v in sections:
        row = (at(x, y, wall), at(x, y, d), at((x + u) / 2, (y + v) / 2, d + height), at(u, v, d), at(u, v, wall))
        if prev is not None:
            for i, (tone, gain) in enumerate(((a, 0.56), (a, 1), (b, 1), (b, 0.52))):
                face((prev[i], prev[i + 1], row[i + 1], row[i]), tone, gain)
        else:
            face(row, a, 0.68)
        prev = row
    face(prev[::-1], b, 0.8)


def flame(at, rows, *args):
    emboss(at, [(x, y, u, y) for y, x, u in rows], *args)


def jewel(at, x, y, rx, ry, n, d, h, shade, light):
    shape = [(x + rx * u, y + ry * v) for u, v in roundel(n, 1)]
    for i, (u, v) in enumerate(shape):
        a, b = shape[i - 1]
        face((at(a, b, 0.005), at(u, v, 0.005), at(u, v, d), at(a, b, d)), shade, 0.74)
        face((at(a, b, d), at(u, v, d), at(x, y, d + h)), light, 1.04 - 0.16 * u + 0.12 * v)


def stroke(at, pts, r, pigment, d=0.12):
    rows = []
    for i, (x, y) in enumerate(pts):
        u, v = pts[max(0, i - 1)]
        a, b = pts[min(i + 1, len(pts) - 1)]
        dx, dy = a - u, b - v
        s = r / hypot(dx, dy)
        rows.append((x - dy * s, y + dx * s, x + dy * s, y - dx * s))
    emboss(at, rows, pigment, pigment, d, r * 0.38, d - 0.026)


def light(at):
    for i in range(12):
        t = tau * i / 12
        c, s = cos(t), sin(t)
        L = 0.927 if i % 2 == 0 else 0.707
        emboss(
            at,
            [
                (x * c - y * s, x * s + y * c, -x * c - y * s, -x * s + y * c)
                for x, y in [(-0.087, 0.334), (-0.121, 0.427), (-0.007, L)]
            ],
            "fff5b4",
            "eda129",
            0.053,
            0.052,
        )
    jewel(at, 0, 0, 0.409, 0.409, 18, 0.108, 0.028, "b66828", "ffd04c")
    with finish("Glow"):
        jewel(at, 0, 0, 0.318, 0.318, 16, 0.144, 0.024, "f5b247", "ffdb79")


def nature(at):
    # A single large pointed leaf. The little loop marks the curl at the base.
    stem = [(-0.159, -0.84), (-0.068, -0.755), (-0.05, -0.65), (-0.12, -0.49), (-0.16, -0.33), (-0.131, -0.19)]
    stroke(at, stem, 0.05, "9fbf4d", 0.077)
    stroke(
        at,
        [
            (0.067, -0.38),
            (-0.29, -0.45),
            (-0.393, -0.551),
            (-0.31, -0.626),
            (-0.073, -0.685),
            (0.125, -0.664),
            (0.194, -0.587),
            (0.079, -0.499),
        ],
        0.028,
        "c9d364",
        0.042,
    )
    emboss(
        at,
        [
            (-0.16, -0.336, -0.122, -0.35),
            (-0.433, -0.203, 0.049, -0.248),
            (-0.555, 0.006, 0.334, -0.15),
            (-0.53, 0.252, 0.477, 0.094),
            (-0.381, 0.469, 0.487, 0.441),
            (-0.097, 0.627, 0.496, 0.611),
            (0.452, 0.799, 0.478, 0.797),
        ],
        "9ed849",
        "569e3b",
        0.071,
        0.054,
    )
    stroke(
        at,
        [(-0.159, -0.34), (-0.13, -0.125), (-0.065, 0.104), (0.083, 0.322), (0.26, 0.554), (0.445, 0.775)],
        0.031,
        "dcee74",
        0.147,
    )
    for a, b in [
        ((-0.134, -0.081), (-0.395, 0.142)),
        ((-0.02, 0.186), (-0.194, 0.47)),
        ((-0.136, -0.139), (0.301, 0.107)),
        ((-0.039, 0.1), (0.395, 0.368)),
    ]:
        stroke(at, [a, b], 0.018, "b9e363", 0.129)


def arcana(at):
    n = 28
    emboss(
        at,
        [
            ((0.59) * cos(t), (0.59) * sin(t), 0.673 * cos(t), 0.673 * sin(t))
            for t in (tau * i / n for i in range(n + 1))
        ],
        "8acfff",
        "caecff",
        0.041,
        0.018,
    )
    for i in range(8):
        t = tau * i / 8
        c, s = cos(t), sin(t)
        L = 0.934 if i % 2 == 0 else 0.813
        emboss(
            at,
            [
                (x * c - y * s, x * s + y * c, -x * c - y * s, -x * s + y * c)
                for x, y in [(-0.091, 0.139), (-0.113, 0.224), (-0.007, L)]
            ],
            "e0f6ff",
            "549df6",
            0.074,
            0.054,
        )
    jewel(at, 0, 0, 0.243, 0.243, 8, 0.117, 0.017, "3c71a9", "7ed4ff")
    with finish("Glow"):
        jewel(at, 0, 0, 0.156, 0.156, 8, 0.143, 0.025, "559adc", "a3ebff")


def death(at):
    # The skull has an underhung, upward-curving bone gorget.
    arc = []
    for i in range(17):
        t = -1.42 + 2.84 * i / 16
        a = 0.655 + 0.155 * (abs(t) / 1.42) ** 2
        arc.append((a * sin(t), -a * cos(t), 0.838 * sin(t), -0.838 * cos(t)))
    emboss(at, arc, "c5afa1", "957760", 0.057, 0.031)
    flame(
        at,
        [
            (-0.53, -0.196, 0.196),
            (-0.385, -0.273, 0.273),
            (-0.23, -0.264, 0.264),
            (-0.143, -0.488, 0.488),
            (0.038, -0.451, 0.451),
            (0.277, -0.547, 0.547),
            (0.534, -0.485, 0.485),
            (0.736, -0.296, 0.296),
            (0.80, -0.101, 0.101),
        ],
        "eee7c3",
        "d3be99",
        0.083,
        0.026,
    )
    for side in (-1, 1):
        x = 0.253 * side
        jewel(at, x, 0.146, 0.166, 0.155, 8, 0.11, 0.013, "66413b", "241f26")
        stroke(at, [(0.065 * side, 0.246), (0.208 * side, 0.335), (0.386 * side, 0.341)], 0.047, "e5d6b8", 0.122)
        with finish("Glow"):
            jewel(at, x, 0.116, 0.069, 0.061, 6, 0.138, 0.016, "236039", "62dc82")
    flame(at, [(-0.144, -0.084, 0.084), (0.031, -0.018, 0.018)], "362229", "37262a", 0.121, 0.005)
    stroke(at, [(-0.216, -0.316), (0, -0.339), (0.216, -0.316)], 0.026, "543d32", 0.128)
    for x in (-0.123, -0.042, 0.042, 0.123):
        stroke(at, [(x, -0.243), (x, -0.389)], 0.012, "6b5043", 0.137)


def chaos(at):
    flame(
        at,
        [
            (-0.828, -0.047, -0.02),
            (-0.691, -0.333, 0.131),
            (-0.451, -0.621, 0.476),
            (-0.208, -0.658, 0.561),
            (0.015, -0.479, 0.507),
            (0.229, -0.456, 0.275),
            (0.449, -0.297, 0.338),
            (0.672, -0.06, 0.231),
            (0.897, -0.123, -0.10),
        ],
        "f85716",
        "b42515",
        0.052,
        0.024,
    )
    flame(
        at,
        [
            (-0.733, -0.081, -0.041),
            (-0.511, -0.398, -0.082),
            (-0.297, -0.531, 0.142),
            (-0.086, -0.422, 0.237),
            (0.136, -0.214, 0.128),
            (0.341, -0.302, 0.049),
            (0.564, -0.108, 0.104),
            (0.741, 0.031, 0.047),
        ],
        "ffb124",
        "ff7f0e",
        0.088,
        0.016,
    )
    flame(
        at,
        [
            (-0.593, 0.11, 0.14),
            (-0.441, 0.14, 0.488),
            (-0.185, 0.361, 0.59),
            (0.025, 0.328, 0.553),
            (0.326, 0.419, 0.44),
        ],
        "f84c11",
        "ff9c27",
        0.091,
        0.017,
    )
    flame(
        at,
        [(-0.305, -0.542, -0.491), (-0.123, -0.703, -0.336), (0.105, -0.711, -0.482), (0.319, -0.634, -0.608)],
        "ff9c26",
        "ff6117",
        0.085,
        0.019,
    )
    with finish("Glow"):
        flame(
            at,
            [
                (-0.601, -0.132, -0.094),
                (-0.428, -0.23, -0.037),
                (-0.245, -0.289, 0.079),
                (-0.085, -0.055, 0.099),
                (0.132, -0.038, -0.023),
            ],
            "ffd359",
            "ffae11",
            0.129,
            0.017,
        )


def shadow(at):
    arc = []
    for i in range(21):
        t = -2.228 + 4.456 * i / 20
        # The two arcs meet at opposite pointed horns, to the right of the disk.
        p = t * 1.832 / 2.228
        arc.append((-0.758 * cos(t), 0.758 * sin(t), -0.598 * cos(p) + 0.31, 0.598 * sin(p)))
    emboss(at, arc, "b689fd", "e0c3ff", 0.077, 0.057)
    flame(
        at,
        [
            (0.324, -0.636, -0.602),
            (0.491, -0.646, -0.32),
            (0.652, -0.566, -0.18),
            (0.782, -0.274, -0.113),
            (0.874, -0.30, -0.269),
        ],
        "8650b4",
        "ae75df",
        0.04,
        0.018,
    )
    flame(
        at,
        [
            (-0.872, 0.108, 0.133),
            (-0.753, -0.19, 0.175),
            (-0.658, -0.448, 0.086),
            (-0.533, -0.608, -0.193),
            (-0.387, -0.675, -0.63),
        ],
        "8051ab",
        "ad73d8",
        0.04,
        0.018,
    )


def unknown(at):
    """The editor shows a raised gilded question mark until the school is set."""
    turns = [
        (-0.425, 0.285),
        (-0.384, 0.513),
        (-0.214, 0.685),
        (0.023, 0.749),
        (0.272, 0.672),
        (0.42, 0.487),
        (0.416, 0.286),
        (0.319, 0.099),
        (0.084, -0.064),
        (0, -0.172),
        (0, -0.318),
    ]
    stroke(at, turns, 0.115, "ffc855", 0.026)
    stroke(at, turns, 0.058, "fff4b1", 0.059)
    jewel(at, 0, -0.637, 0.148, 0.148, 10, 0.095, 0.044, "af783a", "ffeb96")


def draw(school, at):
    with finish("Alloy"):
        {
            "light": light,
            "nature": nature,
            "arcana": arcana,
            "death": death,
            "random": unknown,
            "chaos": chaos,
            "shadow": shadow,
        }[school](at)
