"""Field shrines. Y up and +Z towards the approach, centred over two rows of tiles."""

from functools import partial
from math import cos, sin, tau

import site_shrine_emblems
import site_warcries
from site_art import beam, box, face, finish, rand, rng, rod, stone, strip
from site_ironwork import panel, plate, roundel
from site_sacred import column, turned

schools = {
    "haven": "light",
    "sylvan": "nature",
    "academy": "arcana",
    "necropolis": "death",
    "inferno": "chaos",
    "dungeon": "shadow",
}
# From the painted school marks and the six town guild styles. Mortar, ashlar, highlights, roof, brass, lamp, enamel.
paints = {
    "random": "504c45 88857b b3af9c 404c54 c69652 ffe6ac 252f3d",
    "light": "493c32 9f8c74 cbbd99 344455 a9824d ce802e 342a28",
    "nature": "4b3b2b 72674a 9d946f 384937 9b7345 9cbb4b 182e28",
    "arcana": "3a3941 777f80 b1ac97 335459 6c8177 56848e 122948",
    "death": "29292e 595d59 888677 354449 5c7267 71a191 141b20",
    "chaos": "231c22 423537 786059 53251e 734736 b53312 1f1416",
    "shadow": "392e45 695971 a5899e 543471 b2a29b d08dff 231634",
}


def path(tone):
    # staggered, sunk, narrowing steps. Grass and loose stones at the worn ends.
    shades = [tone, "978972", "a99c83", "938978", "a59783"]
    for j in range(5):
        z = 0.064 + j * 0.166
        w = 0.41 - 0.022 * j
        seam = rand(-0.136, 0.139)
        for s in [-1, 1]:
            edge = s * (w + rand(-0.041, 0.025))
            box(
                (seam + edge) / 2,
                0,
                z + rand(-0.007, 0.007),
                abs(edge - seam) - 0.011,
                rand(0.022, 0.035),
                rand(0.131, 0.157),
                rng.choice(shades),
                0.035,
            )
            with finish("Earth"):
                if j >= 2:
                    for _ in range(3):
                        x = edge + s * rand(0.041, 0.078)
                        zz = z + rand(-0.055, 0.058)
                        stone(x, 0, zz, rand(0.018, 0.035), 0.022, rng.choice(shades), 0.8, 5)
                        for b in (-1, 1):
                            a = [
                                (x - 0.016, 0.008, zz),
                                (x + 0.016, 0.008, zz),
                                (x + 0.026 * b, 0.045, zz - 0.025),
                            ]
                            face(a, rng.choice(["697832", "5f703d", "878839"]))
                            face(a[::-1], "81974a")


def apron():
    # Keep the south extent in line with the rear plinth so fitting about
    # the bounds leaves the raised masonry entirely on the blocked cells.
    box(-0.134, 0, 0.878, 0.279, 0.019, 0.14, "968874", 0.024)
    box(0.136, 0, 0.881, 0.241, 0.015, 0.133, "8d816e", 0.022)


def ivy(x, y, z):
    for j in range(2):
        u = x
        for i in range(6 - j):
            v = y - 0.064 * i
            a = u
            u = x + rand(-0.038, 0.057) + j * 0.089
            rod((a, v, z), (u, v - 0.068, z + 0.005), 0.007, "6b5b39", 4)
            for s in (-1, 1):
                w = rand(0.044, 0.094)
                p = [
                    (u, v, z),
                    (u + s * w, v + 0.01, z + 0.022),
                    (u + s * w * 1.17, v - 0.043, z + 0.072),
                    (u + 0.011 * s, v - 0.066, z + 0.043),
                ]
                face(p if s < 0 else p[::-1], rng.choice(["76823b", "637738", "64702a", "8c8a46"]))


def crown(x, z, y, c, r):
    for k in range(8):
        t = k * tau / 8
        u = x + r * cos(t)
        v = z + r * sin(t)
        beam((u, y, v), (x + r * 0.86 * cos(t), y + 0.128, z + r * 0.86 * sin(t)), 0.026, c)


def gem(x, y, z, r, h, c):
    with finish("Glow"):
        turned(x, z, c, [(y, 0.18 * r), (y + h * 0.37, r), (y + h * 0.62, r * 0.76), (y + h, 0.025 * r)], 6)


def slate(x, z, y, h, roof, mended):
    """Five courses of overlapping slates above two open gables."""
    for s in (-1, 1):
        beam((x + 0.34*s, y, z-0.337), (x + 0.34*s, y, z+0.337), 0.05, "493833")
        for i in range(5):
            low, high = i / 5, (i+1) / 5
            u, v = 0.358*(1-low), 0.358*(1-high)
            for j in range(4):
                a = z + 0.17*(j-2)
                b = a + 0.169
                lip = rand(-0.006, 0.009)
                tone = "69736f" if mended and i == 2 and j < 3 else rng.choice([roof, "434951", "323a44"])
                pts = [(x+s*(u+lip), y+h*low, a), (x+s*v, y+h*high, a),
                       (x+s*v, y+h*high, b), (x+s*(u+lip), y+h*low, b)]
                face(pts if s > 0 else pts[::-1], tone, rand(0.82, 1.046))
                face([pts[3], pts[0], (x+s*(u-0.026), y+h*low-0.009, a),
                      (x+s*(u-0.026), y+h*low-0.009, b)][::s], "222328")
        for end in (-1, 1):
            p = z + end*0.326
            beam((x+s*0.361, y-0.016, p), (x, y+h, p), 0.039, "665247")
            triangle = [(x, y, p), (x+s*0.341, y, p), (x, y+h, p)]
            face(triangle if s*end > 0 else triangle[::-1], "534b45")
    beam((x, y+h, z-0.377), (x, y+h, z+0.36), 0.047, "333b41")


def root(x, z, y, k):
    # A trunk frames the outside of the altar. Spread real boughs under layered clumps of leaves.
    with finish("Timber"):
        for i in (-1, 0, 1):
            a = (x + 0.15 * i, 0.14, z + 0.18 * abs(i))
            b = (x + 0.035 * i, y * 0.58, z - 0.03)
            strip(a, b, "63402c", [(0, 0.084), (0.36, 0.061), (1, 0.073)], 6, rough=0.07)
            arm = (x + i * k * 0.17, y + 0.047 * i, z + i * 0.072)
            strip(b, arm, "765036", [(0, 0.077), (0.54, 0.048), (1, 0.035)], 6)
    for i in range(11):
        t = i * 2.39
        r = 0.196 * k if i < 8 else 0.09
        u = x + r * cos(t)
        v = z + r * sin(t)
        a = y - 0.112 + (i >= 8) * 0.16 + rand(-0.045, 0.047)
        strip(
            (u, a, v),
            (u, a + 0.288, v),
            rng.choice(["486b2d", "719338", "6b8833", "96a93b", "558232"]),
            [(0, 0.072), (0.42, 0.151 * k), (0.78, 0.114 * k), (1, 0.015)],
            6,
            t,
            0.13,
        )


def book(scale):
    # open book in a low reading stand facing south
    with finish("Timber"):
        box(0, 0.205, -0.207, 0.378 * scale, 0.222, 0.241, "694026")
        box(0, 0.412, -0.209, 0.482 * scale, 0.055, 0.265, "522e23")
    for s in (-1, 1):

        def at(u, v, d, s=s):
            return (s * (0.01 + 0.213 * scale * u), 0.47 + 0.028 * u + 0.065 * v + d, -0.207 - 0.114 * v)

        for size, y, c in [(1.08, 0, "71382a"), (1, 0.018, "ffe4a8")]:
            for u, v, uu, vv in [
                (0, -size, size, -size),
                (size, -size, size, size),
                (size, size, 0, size),
                (0, size, 0, -size),
            ]:
                side = [at(u, v, y - 0.035), at(uu, vv, y - 0.035), at(uu, vv, y), at(u, v, y)]
                face(side if s == 1 else side[::-1], "995927" if y == 0 else "dfc492")
            a = [at(u, v, y) for u, v in [(0, -size), (size, -size), (size, size), (0, size)]]
            face(a if s == 1 else a[::-1], c)
        for v in [-0.52, 0, 0.52]:
            rod(at(0.16, v, 0.027), at(0.78, v, 0.027), 0.009, "64382a", 4)


class Shrine:
    def __init__(self, school):
        self.school = school
        self.dark, self.wall, self.cut, self.roof, self.metal, self.lamp, self.background = paints[school].split()

    def podium(self, x, z, w, d, y=0.18):
        box(x, 0, z, w - 0.025, y - 0.03, d - 0.025, self.dark)
        for side in (-1, 1):
            for j in range(3):
                box(
                    x + w * (j - 1) / 3,
                    0.023,
                    z + side * (d / 2 - 0.063),
                    w / 3 - 0.01,
                    y * 0.55,
                    0.125,
                    rng.choice([self.cut, self.dark, self.wall]),
                    0.017,
                )
            for j in (-1, 1):
                box(
                    x + side * (w / 2 - 0.064),
                    0.02,
                    z + j * (d - 0.26) * 0.25,
                    0.126,
                    y * 0.5,
                    (d - 0.26) / 2 - 0.006,
                    self.wall,
                    0.012,
                )
        box(x, y - 0.064, z, w - 0.006, 0.064, d - 0.005, self.cut, 0.008)
        box(x, y - 0.017, z, w - 0.075, 0.047, d - 0.08, self.wall)

    def column_cap(self, x, z, y, r):
        turned(x, z, self.cut, [(y, r), (y + 0.055, r), (y + 0.08, r * 0.84)], 8)
        turned(x, z, self.metal, [(y + 0.077, r * 0.66), (y + 0.136, r * 0.74)], 8)
        gem(x, y + 0.133, z, r * 0.48, 0.18, self.lamp)

    def blade(self, x, z, y, h, r, sign):
        with finish("Alloy"):
            a = (x, y, z)
            b = (x + sign * 0.116, y + h * 0.63, z - 0.026)
            c = (x - sign * 0.012, y + h, z - 0.08)
            strip(a, b, self.roof, [(0, r), (0.12, r * 1.13), (0.23, r), (0.84, r * 0.63), (1, r * 0.48)], 6)
            strip(b, c, self.metal, [(0, r * 0.5), (1, 0.006)], 6)

    def dome(self, x, z, y, r):
        turned(x, z, self.metal, [(y, r * 1.05), (y + 0.07, r * 1.04)], 12)
        for j in range(4):
            a = j * 0.25
            b = a + 0.25
            turned(
                x,
                z,
                self.roof,
                [(y + 0.07 + r * a, r * (1.015 - a * a) ** 0.5), (y + 0.07 + r * b, r * (1.015 - b * b) ** 0.5)],
                12,
            )
        for i in range(6):
            t = i * tau / 6

            def pt(j, t=t):
                return (
                    x + cos(t) * r * 1.02 * cos(j * tau / 16),
                    y + 0.08 + r * sin(j * tau / 16),
                    z + sin(t) * r * 1.02 * cos(j * tau / 16),
                )

            for j in range(4):
                rod(pt(j), pt(j + 1), 0.012, self.metal, 4)

    def shadow_lantern(self, x, z, y):
        """A violet coal in a deep stone lantern with a pointed hood facing the path."""
        turned(x, z, self.wall, [(y, 0.302), (y + 0.088, 0.273), (y + 0.112, 0.235)], 8)
        turned(x, z, self.dark, [(y + 0.102, 0.239), (y + 0.126, 0.239)], 8)
        # Set the coal just behind the front posts. At travel pitch the ridge
        # would hide a light at the centre of the vault.
        gem(x, y + 0.117, z + 0.122, 0.101, 0.236, self.lamp)
        for side in (-1, 1):
            for end in (-1, 1):
                u, v = x + side*0.176, z + end*0.134
                box(u, y + 0.103, v, 0.079, 0.234, 0.098, self.cut, 0.023)
                beam((u, y + 0.315, v), (x, y + 0.5, v), 0.076, self.wall, 1.24)
            self.blade(x + side*0.234, z, y, 0.429, 0.066, side)
            for j in range(3):
                a, b = 0.205*j/3, 0.205*(j + 1)/3
                beam((x + side*a, y + 0.544 - a, z), (x + side*b, y + 0.565 - b, z),
                     0.056, self.roof if j != 1 else self.dark, 8.13)
        beam((x, y + 0.545, z - 0.24), (x, y + 0.545, z + 0.24), 0.062, self.metal)

    def wing(self, s, n):
        x = s * 1.015
        z = -0.514
        self.podium(s * 0.986, -0.5, 0.9, 0.899)
        box(s * 0.535, 0.19, -0.57, 0.356, 0.46, 0.43, self.dark)
        for i in range(3):
            box(s * 0.55, 0.24 + i * 0.15, -0.34, 0.27, 0.14, 0.143, self.wall, 0.025)
        box(s * 0.55, 0.68, -0.54, 0.337, 0.09, 0.624, self.cut, 0.016)
        if self.school == "nature":
            root(x, z, 0.988 + 0.115 * (n - 2) + 0.097 * s, 0.88 + 0.087*s)
            if s < 0:
                # Pollard trained across the side wall into the nave.
                for j in (0, 1):
                    bough = [(x, 0.627), (-0.832, 0.777+j*0.105), (-0.64, 0.824-j*0.103), (-0.36, 1.032)]
                    for (a, b), (u, v) in zip(bough, bough[1:]):
                        strip((a, b, -0.317), (u, v, -0.317), "65492e", [(0, 0.047), (1, 0.031)], 6)
                ivy(-0.664, 0.865, -0.301)
            for i in range(6):
                t = tau * i / 6
                u = x + 0.256 * cos(t)
                v = z + 0.245 * sin(t)
                strip((u, 0.18, v), (x, 0.59, z), "705034", [(0, 0.066), (0.42, 0.063), (1, 0.098)], 5)
                for j in (-1, 1):
                    stone(u + j * 0.037, 0.17, v, 0.072, 0.149, rng.choice(["697836", "536b2d"]), 0.76, 6)
            ivy(x - 0.065, 0.565, z + 0.13)
            for j in (-1, 1):
                self.column_cap(x + 0.238 * j, -0.225, 0.195, 0.112)
            return
        h = 0.865 + 0.132 * (n - 2)
        if self.school in ("light", "random", "arcana"):
            h -= 0.064 if s == 1 else 0.135
        for j in range(4):
            u = 0.207 + j * (h - 0.2) / 4
            box(x, u, z, 0.624, (h - 0.2) / 4 - 0.005, 0.605, self.wall, 0.014)
            for k in (-1, 1):
                box(x + k * 0.292, u, z + 0.259, 0.122, (h - 0.2) / 4 - 0.002, 0.153, self.cut, 0.018)
        box(x, h, z, 0.745, 0.079, 0.735, self.cut, 0.01)
        box(x, h + 0.076, z, 0.684, 0.053, 0.695, self.metal)
        high_shadow = self.school == "shadow" and n == 3
        for j in (-1, 0, 1):
            u = x + 0.154 * j
            box(u, 0.26, -0.193, 0.116, h - 0.34, 0.052, self.dark)
            if high_shadow:
                # The central lancet remains lit above its transom. Side bays are blind.
                if j == 0:
                    with finish("Glow"):
                        box(u, 0.489, -0.161, 0.061, 0.301, 0.013, "9165b8")
                for y in (0.416, 0.648):
                    box(u, y, -0.151, 0.132, 0.038, 0.048, self.wall)
            else:
                with finish("Glow"):
                    box(u, 0.361, -0.161, 0.043, h - 0.512, 0.01, self.lamp)
            for si in (-1, 1):
                beam((u + 0.06 * si, h - 0.13, -0.166), (u, h - 0.035, -0.173), 0.03, self.cut)
        for i in [-1, 1]:
            for j in range(3):
                box(x + i * 0.308, 0.198 + j * 0.188, z + 0.299, 0.109, 0.179, 0.121, self.cut, 0.033)
            box(x + i * 0.29, h - 0.095, z + 0.305, 0.118, 0.141, 0.129, self.metal, 0.016)
        if self.school in ("light", "death"):
            ivy(x + 0.174 * s, h + 0.059, -0.119)
        y = h + 0.127
        if self.school in ("light", "random"):
            # Mottled slate. One roof carries a lighter course of replacement tiles.
            slate(x, z, y, 0.594 if s > 0 else 0.476, self.roof, s > 0)
            if s > 0:
                ivy(x + 0.054, h + 0.114, -0.116)
        elif self.school == "arcana":
            self.dome(x, z, y, 0.342)
            turned(x, z, "52736a", [(y + 0.387, 0.069), (y + 0.455, 0.063), (y + 0.556, 0.009)], 6)
        elif high_shadow:
            self.shadow_lantern(x, z, y)
        elif self.school == "death":
            # Steep, patinated copper spires, with a folded seam on each face.
            turned(x, z, self.roof, [(y, 0.366), (y + 0.066, 0.362), (y + 0.172, 0.189), (y + 0.541, 0.025)], 8)
            for i in range(8):
                a = tau*i/8
                beam((x + 0.19*cos(a), y+0.168, z + 0.19*sin(a)), (x, y+0.551, z), 0.021, self.metal)
            for dx in [-0.27, 0.27]:
                for dz in [-0.267, 0.267]:
                    turned(x + dx, z + dz, "d8cab1", [(y, 0.083), (y + 0.091, 0.055), (y + 0.32, 0.007)], 5)
            gem(x, y + 0.514, z, 0.042, 0.089, self.lamp)
        else:
            for i in (-1, 1):
                self.blade(x + i * 0.17, z, y, 0.46, 0.104, i)
            turned(x, z, self.metal, [(y, 0.15), (y + 0.146, 0.211)], 9)
            gem(x, y + 0.132, z, 0.142, 0.173, self.lamp)
            if self.school == "chaos":
                # The side vents have burned down. Keep the highest flame behind the central grille.
                for i in range(7):
                    alpha = tau * i / 7
                    u = x + 0.143 * cos(alpha)
                    v = z + 0.143 * sin(alpha)
                    with finish("Glow"):
                        strip(
                            (u, y + 0.145, v),
                            (u + 0.05, y + rand(0.186, 0.262), v + 0.029),
                            "c2491d" if i % 2 else "852f1c",
                            [(0, 0.061), (0.39, 0.062), (1, 0.002)],
                            5,
                        )
                crown(x, z, y + 0.108, self.metal, 0.229)
                with finish("Earth"):
                    for j in range(5):
                        stone(x + 0.094*j - 0.19, 0.197, -0.078, 0.039, 0.043, "372e2c", 0.52, 5)
            else:
                for i in [-1, 1]:
                    u = x + i * 0.242
                    strip(
                        (u, y, z + 0.238),
                        (u - i * 0.084, y + 0.298, z + 0.148),
                        self.metal,
                        [(0, 0.083), (0.56, 0.043), (1, 0.005)],
                        6,
                    )
                for i in range(3):
                    turned(
                        x,
                        z,
                        self.metal,
                        [(y + 0.033 * i, 0.259 - 0.02 * i), (y + 0.029 + 0.033 * i, 0.248 - 0.02 * i)],
                        8,
                    )

    def court(self, s):
        x = s * 0.999
        self.podium(x, 0.455, 0.86, 0.906, 0.137)
        for j in range(5):
            box(s * 1.335, 0.14, 0.098 + 0.171 * j, 0.142, 0.216, 0.16, self.wall, 0.02)
        box(s * 1.342, 0.34, 0.44, 0.173, 0.06, 0.861, self.cut)
        # low wall and matching heraldic beacon at the end of each arm
        for j in (-1, 1):
            for i in range(2):
                box(
                    x + 0.152 * j,
                    0.157,
                    0.194 + i * 0.182,
                    0.285,
                    0.054,
                    0.172,
                    self.dark if i == 0 else self.wall,
                    0.018,
                )
        z = 0.455 if s < 0 and self.school == "random" else 0.617
        box(x, 0.184, z, 0.501, 0.082, 0.478, self.dark, 0.022)
        box(x, 0.25, z, 0.419, 0.087, 0.423, self.cut, 0.024)
        turned(x, z, self.wall, [(0.314, 0.211), (0.404, 0.166), (0.634, 0.124), (0.704, 0.194)], 8)
        turned(x, z, self.metal, [(0.65, 0.147), (0.718, 0.221), (0.76, 0.234), (0.79, 0.198)], 9)
        if self.school == "nature" and s < 0:
            with finish("Timber"):
                for j in range(5):
                    a = j * tau/5
                    p = (x + 0.228*cos(a), 0.335, z + 0.228*sin(a))
                    q = (x + 0.142*cos(a+0.45), 0.543, z + 0.142*sin(a+0.45))
                    strip(p, q, "553b24", [(0, 0.047), (1, 0.061)], 5)
                    strip(q, (x + 0.241*cos(a+0.64), 0.844, z + 0.241*sin(a+0.64)), "745332",
                          [(0, 0.062), (1, 0.026)], 5)
        if self.school == "nature":
            for i in range(5):
                a = i * tau / 5
                strip(
                    (x, 0.75, z),
                    (x + 0.173 * cos(a), 1.01, z + 0.173 * sin(a)),
                    self.roof,
                    [(0, 0.01), (0.65, 0.071), (1, 0.001)],
                    5,
                )
        if self.school in ("chaos", "shadow", "death"):
            for t in (-1, 1):
                self.blade(x + t * 0.142, z, 0.72, 0.323, 0.063, t)
        if self.school in ("light", "death", "random"):
            for j in (-1, 1):
                for k in (-1, 1):
                    rod(
                        (x + j * 0.125, 0.772, z + k * 0.125),
                        (x + j * 0.125, 1.001, z + k * 0.125),
                        0.016,
                        self.metal,
                        5,
                    )
            turned(x, z, self.roof, [(0.99, 0.224), (1.027, 0.218), (1.18, 0.018)], 4, tau / 8)
        crown(x, z, 0.745, self.metal, 0.217)
        for j in range(3):
            turned(
                x,
                z,
                self.metal,
                [(0.361 + 0.089 * j, 0.179 - 0.015 * j), (0.392 + 0.089 * j, 0.178 - 0.015 * j)],
                8,
            )
        if self.school == "arcana":
            # Hinged astrolabe inside the lamp fork.
            with finish("Alloy"):
                for j in range(12):
                    a, b = tau*j/12, tau*(j + 1)/12
                    rod((x + 0.172*cos(a), 0.923 + 0.152*sin(a), z - 0.08*sin(a)),
                        (x + 0.172*cos(b), 0.923 + 0.152*sin(b), z - 0.08*sin(b)), 0.019, "907145", 5)
        if self.school == "chaos" and s < 0:
            gem(x, 0.778, z, 0.096, 0.419, "e76b25")
        elif self.school == "shadow":
            # Low lights caught in a small set of iron claws, below the tower lanterns.
            gem(x, 0.772, z, 0.088, 0.195, "996abf")
            with finish("Alloy"):
                for i in range(5):
                    a = tau*i/5
                    strip((x + 0.151*cos(a), 0.747, z + 0.151*sin(a)),
                          (x + 0.068*cos(a), 0.902, z + 0.068*sin(a)),
                          self.metal, [(0, 0.028), (0.6, 0.019), (1, 0.004)], 5)
        else:
            gem(x, 0.778, z, 0.096, 0.207, self.lamp)

    def recess(self, n, h):
        # Set the school mark deep in a pitched, pointed stone recess. The reveal,
        # hood and voussoirs are actual courses so the edge catches travelling light.
        r = (0, 0.278, 0.306, 0.327)[n]
        f = panel(0, h + 0.047, -0.431, 0.565)

        def at(x, y, z):
            return f(x * r, y * r, z * r)

        border = [
            (0, 1.53), (-0.55, 1.19), (-0.87, 0.863), (-1.038, 0.492),
            (-1.053, 0.16), (-1.053, -0.411), (-1.053, -1.02), (1.053, -1.02),
            (1.053, -0.411), (1.053, 0.16), (1.038, 0.492), (0.87, 0.863), (0.55, 1.19),
        ]
        plate(at, [(a * 1.3, b * 1.3) for a, b in border], -0.506, -0.01, self.dark)
        plate(at, border, -0.032, 0.001, self.background)
        # Deep stone returns, then the chamfer above each block.
        section = [(0.96, -0.01), (1.01, 0.169), (1.07, 0.243), (1.226, 0.245),
                   (1.285, 0.192), (1.285, -0.026)]
        for i, (x, y) in enumerate(border):
            u, v = border[i - 1]
            courses = []
            for a, b in [(x, y), (u, v)]:
                # Hairline deep joints. The dark backing is visible between stones.
                courses.append([at((a * 0.979 + (u+x)*0.0105)*m, (b * 0.979 + (v+y)*0.0105)*m, d)
                                for m, d in section])
            end, start = courses
            for j, tint in enumerate([self.dark, self.wall, self.cut, self.wall, self.dark]):
                face([start[j], start[j+1], end[j+1], end[j]], tint, rand(0.82, 1.035))
            face(start, self.dark)
            face(end[::-1], self.dark)
            if y > 0.2 or v > 0.2:
                beam(at(x*1.35, y*1.35, 0.068), at(u*1.35, v*1.35, 0.068), r*0.153, self.roof)
        with finish("Alloy"):
            # A small trefoil at the crown locks the arch to the ridge.
            for x, y in ((-0.082, 1.16), (0.082, 1.16), (0, 1.283)):
                plate(at, roundel(5, 0.084, x, y), -0.003, 0.044, self.metal, 0.82)
            if self.school in ("light", "arcana"):
                # Eight leaded panels leave the centre free for the gilded sun or star.
                for j in range(8):
                    a = tau * (j + 0.5) / 8
                    c, s = cos(a), sin(a)
                    for side in (-1, 1):
                        b = a + side * tau / 16
                        beam(at(0.532*c, 0.532*s, 0.024), at(0.948*cos(b), 0.948*sin(b), 0.026),
                             0.017, "645849" if self.school == "light" else "424852")
            elif self.school == "random":
                for y in (-0.823, 0.016, 0.881):
                    for s in (-1, 1):
                        beam(at(0.97*s, y, 0.037), at(0.59*s, y, 0.037), 0.024, "906849")
                if n == 3:
                    for x in (-0.444, 0, 0.444):
                        beam(at(x, -0.94, -0.017), at(x, 0.977, -0.017), 0.04, "61452d")
            elif self.school == "chaos":
                for s in (-1, 1):
                    for x in (0.762, 0.89):
                        rod(at(x*s, -0.985, 0.065), at(x*s, 0.77, 0.075), 0.014, "271d20", 5)
        if self.school == "nature":
            with finish("Timber"):
                for s in (-1, 1):
                    trunk = [(s*0.78, 0.987), (s*1.12, 0.331), (s*1.051, -0.726), (s*0.437, -1.15), (-0.156, -0.786)]
                    for (x, y), (xx, yy) in zip(trunk, trunk[1:]):
                        strip(at(x, y, 0.227), at(xx, yy, 0.227), "61482e", [(0, 0.022), (1, 0.028)], 6)
        if self.school == "light":
            for s in (-1, 1):
                box(0.247*s, 0.278, -0.21, 0.074, 0.171, 0.11, self.dark)
                rod((0.247*s, 0.449, -0.21), (0.247*s, 0.55, -0.21), 0.027, "b99b62", 6)
                gem(0.247*s, 0.55, -0.21, 0.026, 0.071, "ffa938")
        site_shrine_emblems.draw(self.school, at)

    def draw(self, n):
        # flush procession stones in the rider's unobstructed cell
        high_shadow = self.school == "shadow" and n == 3
        if high_shadow:
            self.dark, self.wall, self.cut = "302e3c", "565160", "978b90"
            self.roof, self.metal, self.lamp = "453955", "90847a", "ae79dc"
        path(self.wall)
        self.podium(0, -0.5, 0.919 if n == 1 else 1.058, 0.912)
        h = 0.962 + 0.192 * (n - 1)
        box(0, 0.201, -0.654, 0.667, h - 0.249, 0.284, self.dark)
        for i in range(4):
            for s in [-1, 1]:
                box(
                    0.172 * s,
                    0.201 + i * (h - 0.268) / 4,
                    -0.537,
                    0.335,
                    (h - 0.268) / 4 - 0.007,
                    0.128,
                    self.wall,
                    0.019,
                )
        for s in (-1, 1):
            channel = 0.341 if n == 1 else 0.432
            column(s * channel, -0.653, 0.189, h + 0.048, 0.076, self.cut)
            column(s * channel, -0.263, 0.188, h - 0.32, 0.071, self.cut)
            box(s * channel, h - 0.383, -0.452, 0.182, 0.094, 0.515, self.cut)
            if self.school == "nature":
                for v in (-1, 1):
                    strip(
                        (s * channel, 0.178, -0.273),
                        (s * channel + v * 0.046, h - 0.213, -0.334),
                        "634127",
                        [(0, 0.081), (0.46, 0.036), (1, 0.057)],
                        6,
                    )
            elif self.school in ("chaos", "shadow"):
                self.blade(s * (channel - 0.018), -0.65, h - 0.175, 0.502, 0.079, s)
            else:
                self.column_cap(s * channel, -0.647, h + 0.023, 0.073)
            if n > 1:
                self.wing(s, n)
            if n == 3:
                self.court(s)
        if self.school in ("nature", "death") or (self.school == "light" and n > 1):
            ivy(-0.346, h - 0.301, -0.18)
        if self.school == "nature":
            ivy(0.206, h - 0.301, -0.15)
        box(0, 0.188, -0.291, 0.474, 0.074, 0.312, self.metal, 0.01)
        book(0.87 if high_shadow else 0.78)
        self.recess(n, h)
        if high_shadow:
            # The pair of hooded lanterns on the wings replaces the row of gems.
            return
        for i in range(n):
            x = (i - (n - 1) * 0.5) * 0.198
            y = h + 0.216 + n * 0.025
            rod((x, h - 0.06, -0.844), (x, y, -0.844), 0.051, self.metal, 7)
            gem(x, y - 0.016, -0.844, 0.075, 0.187, self.lamp)


def build(level, school="random"):
    # Share the same surface variation across all builds of one design.
    rng.seed(f"{school}{level}")
    if school == "warcry":
        path("7d695b")
        site_warcries.draw(level)
    else:
        Shrine(school).draw(level)
    apron()


MODELS = {
    **{f"shrine.{n}": partial(build, n) for n in range(1, 4)},
    **{
        f"shrine.{n}.{key}": partial(build, n, school)
        for key, school in (schools | {"warcry": "warcry"}).items()
        for n in range(1, 4)
    },
}
