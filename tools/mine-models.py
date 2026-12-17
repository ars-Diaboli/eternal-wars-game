"""Build the original mine, deposit and obelisk GLBs. Requires Python 3.11+ and NumPy.

Run python tools/mine-models.py .shots/mines53/objects and inspect the output before copying it
into models/objects. Coordinates are glTF Y-up, +Z front. One unit per tile. The mine occupies 3 by 2 tiles. Its entrance lies one row beyond its front (ADR-599).
"""
import argparse
import json
import random
import struct
import shutil
import zlib
from math import cos, sin, tau
from pathlib import Path

import numpy as np


def png(path, pixels):
    def chunk(tag, data):
        return struct.pack(">I", len(data)) + tag + data + struct.pack(">I", zlib.crc32(tag + data))

    data = b"".join(b"\0" + row.tobytes() for row in np.clip(pixels, 0, 255).astype("u1"))
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">2I5B", 256, 256, 8, 2, 0, 0, 0))
                     + chunk(b"IDAT", zlib.compress(data)) + chunk(b"IEND", b""))


def textures(folder):
    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(128)
    y, x = np.indices((256, 256))
    h = np.zeros_like(y, dtype=float)
    for n in (4, 8, 16, 32, 64, 128, 256):
        field = rng.normal(size=(n, n))
        u, v = x * n / 256, y * n / 256
        for i in range(2):
            for j in range(2):
                k = np.abs(1 - i - u % 1) * np.abs(1 - j - v % 1)
                h += field[(v.astype(int) + j) % n, (u.astype(int) + i) % n] * k / n ** .14
    noise = h / h.std()
    albedo = np.minimum(255, 218 + 21 * noise - 26 * (noise < -1.6))
    png(folder / "object_quarry_stone.png", np.stack([albedo + 3, albedo, albedo - 4], -1))
    normal = np.stack([np.roll(noise, -1, a) - np.roll(noise, 1, a) for a in (1, 0)]
                      + [np.full_like(noise, 4)], -1)
    png(folder / "object_quarry_normal.png", 127.5 + 127 * normal / np.linalg.norm(normal, axis=-1, keepdims=True))
    png(folder / "object_quarry_orm.png", np.stack([245 + 10 * noise, 224 - 24 * noise, 255 + 0 * noise], -1))


def unit(v):
    return v / np.linalg.norm(v)


def color(code):
    return (np.frombuffer(bytes.fromhex(code), dtype="u1") / 255.) ** 2.2


rock, shale, sand, coal = "817c76", "585561", "89725a", "25212a"
wood, bark, oak, iron, brass = "935932", "53362c", "cc9559", "54515a", "d89b47"
ore = {"ore": "c56a38", "gold": "ffca42", "sulfur": "ffeb45", "crystal": "ff4172",
       "mercury": "be3424", "lumber": oak}
rng = random.Random()
rand = rng.uniform
faces = []


def strip(a, b, finish, profile, n=8, twist=0, rough=0, aspect=1):
    """Sweep a sequence of (position, radius) rings along an axis, optionally weathering the edges."""
    a, b = np.array(a), np.array(b)
    axis = unit(b - a)
    ref = [0, 0, 1] if abs(axis[2]) < .91 else [1, 0, 0]
    x = unit(np.cross(axis, ref))
    z = np.cross(axis, x) * aspect
    angles = np.arange(n) * tau / n + twist
    cross = np.outer(np.cos(angles), x) + np.outer(np.sin(angles), z)
    tint = color(finish) * rand(.79, 1.17)
    rings = []
    for t, r in profile:
        ring = a + t * (b - a) + r * cross
        if rough:
            ring += r * np.array([[rand(-rough, rough) for _ in range(3)] for i in range(n)])
        ring[:, 1] = np.maximum(0, ring[:, 1])
        rings.append(ring)
    for lo, hi in zip(rings, rings[1:]):
        for i in range(n):
            faces.append(([lo[i-1], lo[i], hi[i], hi[i-1]], tint * rand(.92, 1.09), finish))
    for cap in (rings[0][::-1], rings[-1]):
        faces.append((list(cap), tint * 1.22, finish))


def rod(a, b, r, c, n=8):
    strip(a, b, c, [(0, r), (1, r)], n)


def beam(a, b, w, c=wood, thick=1):
    r = w * .707
    strip(a, b, c, [(0, r), (1, r)], 4, tau/8, aspect=thick)


def stone(x, y, z, r, h, c, depth=.8, n=7):
    strip((x, y, z), (x + rand(-.22, .22)*r, y+h, z), c,
          [(0, .85*r), (.46, r), (.92, .63*r)], n, rand(0, 6), .155, depth)


def wheel(x, y, z, r, n=16, axis=0, spokes=8):
    def pt(t, f=1, dz=0):
        u, v = r * f * cos(t), r * f * sin(t)
        return (x + dz, y+v, z+u) if axis else (x+u, y+v, z+dz)
    for i in range(n):
        rod(pt(i*tau/n), pt((i+1)*tau/n), .085*r, iron, 5)
    for i in range(spokes):
        rod(pt(0, 0), pt(i*tau/spokes), r*.06, oak, 4)
    rod(pt(0, 0, -.28*r), pt(0, 0, .28*r), r*.21, iron)


# Workshops use the whole two-row body. The next row belongs to the road and guards.
timber, post, plank, heart, char = "aa835b", "73533b", "bd9869", "e2bc82", "46382f"
woods = {timber, post, plank, heart, char}
limestone = ("b0a087", "c4b498", "958c7c", "a99b88", "b6ae9e")
granite = ("918679", "a39b89", "807971", "b29d85", "9a8b7b")
roof_oak = ("a97550", "b4875f", "936a50", "bd8e64", "a97b54")
slate = ("707782", "8f9290", "858783", "77818a", "969287")
tile = ("b17856", "b6825c", "8c5944", "9d6146")
brick = ("98573a", "af6a47", "c38159", "a66349")
moss = ("787b40", "65673e", "999451")
ochre = ("dfb542", "fad661", "ffe684", "ce9a38")
rust = ("b96838", "9a5636", "de8854", "634e43", "89919a")
gilt = ("e5b24a", "ffd269", "ffde86")
ruby = ("d32e4a", "a81f39", "f55769")
cinnabar = ("bf4b36", "dd6848", "a53424")
minerals = dict(gold=gilt, ore=rust, sulfur=ochre, crystal=ruby, mercury=cinnabar)
pick = rng.choice


def face(points, c, light=1):
    faces.append((np.asarray(points), color(c)*light, c))


def box(x, y, z, w, h, d, c, rough=0):
    """Timber or cut masonry. y is the bottom, the plan is centred on x,z."""
    if rough:
        strip((x, y, z), (x, y+h, z), c, [(0, .68*w), (.81, .719*w), (1, .61*w)], 4, tau/8, rough, d/w)
    else:
        beam((x, y, z), (x, y+h, z), w, c, d/w)


def rubble(x, y, z, r, h, c, depth=.8):
    """A split stone, with an inclined irregular cap and a wider foot."""
    t = rand(0, tau)
    profile = [(0, r), (.76, r*.89), (1, r*.64)] if r > .063 else [(0, r), (1, r*.55)]
    strip((x, y, z), (x+rand(-.15, .15)*r, y+h, z), c, profile, 5, t, .19, depth)


def wall(x, z, length, courses=3, along_z=False, base=0, ruin=False):
    for j in range(courses):
        s = 0
        while s < length-.04:
            size = min(length-s, rand(.17, .32) if j%2 == 0 or s else .11)
            dist = s + size*.5
            s += size
            if ruin and j and rand(0, 1) < j*.18:
                continue
            a, b = (.165, size) if along_z else (size, .165)
            box(x+(0 if along_z else dist), base+.105*j, z+(dist if along_z else 0),
                a, rand(.113, .132), b, pick(granite), .047)


def yard(kind, abandoned):
    # A thin, torn apron. Its outline blends into the map without a rectangular plinth.
    for j in range(2):
        x, z = (0, 0) if not j else (0, .29)
        n = 34
        ring = []
        for i in range(n):
            t = i*tau/n
            a, b = cos(t), sin(t)
            extent = (abs(a)**4+abs(b)**4)**(-.25)*rand(.91, 1.0)
            ring.append((x+(1.46-j*.35)*a*extent, .002, z+(.97-j*.32)*b*extent))
        for i in range(n):
            face([ring[i], ring[i-1], (x, .06+j*.008, z)], "9f896d" if not j else "b09c7f", rand(.91, 1.04))
    for i in range(74):
        x, z = rand(-1.39, 1.39), rand(-.91, .92)
        r = rand(.015, .068)
        strip((x, .003, z), (x, rand(.045, .095), z), pick(granite+moss[:1]),
              [(0, r), (1, r*.56)], 4, rand(0, 1), .23)
    # Low tufts and fallen stone at the margins.
    for i in range(19 if abandoned else 9):
        x, z = pick([-1, 1])*rand(1.17, 1.38), rand(-.82, .83)
        for k in range(5):
            a = x+rand(-.059, .059)
            face([(a-.018, .013, z), (a+.019, .01, z),
                  (a+rand(-.05, .05), rand(.073, .16), z+rand(-.06, .06))], pick(moss))
    if kind == "lumber":
        return
    for i in range(16):
        x, z = pick([-1, 1])*rand(.24, 1.35), rand(.66, .90)
        r = rand(.021, .055)
        rubble(x, .033, z, r, r*1.14, pick(granite))


def shingle(a, b, w, c):
    """A tapered shingle between ridge and eave, dark reveal along its exposed edge."""
    start, end = np.array(a), np.array(b)
    right = np.array([w*.50, 0, 0])
    offset = np.array([0, .018, 0])
    if end[2] < start[2]:
        right *= -1
    p, q, r, s = start-right, end-right, end+right, start+right
    face([p, q, r, s], c, rand(.81, 1.15))
    # Narrow seam between adjacent shingles.
    edge = right*.056
    face([p, q, q+edge, p+edge]+np.array([0, .0011, 0]), c, .29)
    face([q, q-offset, r-offset, r], c, .52)
    face([p, p-offset, q-offset, q], c, .62)
    face([r, r-offset, s-offset, s], c, .62)


def roof(x, z, length, depth, eaves, rise, colours, ruin=False, lean=False):
    """Shingles in overlapping broken-bond courses, boarded gables and bargeboards."""
    half = depth/2
    run = depth if lean else half
    rows = max(3, round((run+rise*.55)/.132))
    ridge = z-half if lean else z
    for side in ([1] if lean else [-1, 1]):
        def slope(u, f, extra=0):
            return (x+u, eaves+rise*(1-f)+extra, ridge+side*f*run)
        for j in range(rows):
            f = j/rows
            u = -length/2
            # The battens, exposed where shingles have fallen.
            beam(slope(u, f, -.03), slope(-u, f, -.03), .044, post)
            while u < length/2-.012:
                w = min(length/2-u, .076 if u == -length/2 and j%2 else rand(.111, .155))
                mid = u+w/2
                u += w
                if ruin and (abs(mid+length*.23)<length*.16 and j >= rows*.32 or rand(0, 1)<.25):
                    continue
                shingle(slope(mid, f), slope(mid, (j+1.052)/rows, rand(.013, .021)),
                        w-.001, pick(colours if not ruin else granite))
        for g in [-1, 1]:
            end = g*(length/2-.015)
            beam(slope(end, 0), slope(end, 1.03), .048, timber)
        beam(slope(-length/2, 1, -.026), slope(length/2, 1, -.026), .048, post)
    if not lean:
        count = max(1, round(length/.31))
        for i in range(count):
            a = x-length/2+i*length/count
            rod((a, eaves+rise+.015, z), (a+length/count, eaves+rise+.015, z), .041, pick(colours), 6)


def trestle(x, z, width, depth, eaves, rise, colours, ruin=False, bays=1):
    for j in range(bays+1):
        a = x+width*(j/bays-.5)
        for sign in (-1, 1):
            b = z+sign*depth*.5
            for i in range(2):
                box(a, .12*i, b, .175-.012*i, .126, .18, pick(granite), .038)
            box(a, .22, b, .085, eaves-.22, .083, timber)
            beam((a, eaves-.24, b), (a, eaves-.04, b-sign*.17), .045, timber)
            beam((a, eaves-.018, b), (a, eaves+rise-.041, z), .049, plank)
            if j != bays:
                beam((a, eaves-.26, b), (a+.21, eaves-.043, b), .046, plank)
            if j:
                beam((a, eaves-.26, b), (a-.21, eaves-.043, b), .046, plank)
        box(a, eaves-.099, z, .074, .077, depth+.15, post)
        box(a, eaves-.05, z, .065, rise, .068, timber)
    for sign in (-1, 1):
        box(x, eaves-.088, z+sign*depth*.51, width+.145, .084, .074, timber)
    roof(x, z, width+.23, depth+.225, eaves, rise, colours, ruin)


def barrel(x, z, r=.111, y=.046):
    h = r*2.52
    strip((x, y, z), (x, y+h, z), timber, [(0, r*.86), (.5, r), (1, r*.86)], 10)
    for f in (.13, .78):
        rod((x, y+h*f, z), (x, y+h*(f+.096), z), r*.98, iron, 10)


def table(x, z, w, d, h=.27):
    for s in (-1, 1):
        for t in (-1, 1):
            box(x+s*(w/2-.059), .022, z+t*(d/2-.047), .044, h, .045, post)
    for i in range(4):
        box(x, h, z+d*(i-1.5)/4, w, .033, d*.238, timber)


def load(x, y, z, w, d, material, count, size=.055):
    for i in range(count):
        a, b = rand(-1, 1), rand(-1, 1)
        h = max(.026, (1.72-.65*(a*a+b*b))*size)
        rubble(x+a*(w*.5-size*.6), y, z+b*(d*.5-size*.6), size*rand(.68, 1.21), h, pick(material))


def crate(x, z, w, d, kind, y=.05, ruin=False):
    box(x, y, z, w, .068, d, char)
    for sign in (-1, 1):
        for j in range(2 if not ruin else 1):
            box(x, y+.05+.089*j, z+sign*d/2, w, .082, .029, plank)
            box(x+sign*w/2, y+.05+.089*j, z, .029, .082, d, timber)
        for t in (-1, 1):
            box(x+sign*w*.47, y, z+t*d*.52, .032, .244, .035, post)
    if not ruin:
        box(x, y+.075, z, w-.04, .114, d-.035, shale)
        load(x, y+.175, z, w-.05, d-.045, limestone if kind == "gold" else minerals[kind], 14, .064)
        if kind == "gold":
            load(x, y+.221, z, w*.83, d*.85, gilt, 10, .032)


def cords(a, b, r=.011):
    rod(a, b, r, "ad9365", 5)


def wheel_rim(x, y, z, r, axis, depth, spokes, buckets=False):
    """Two felloes enclosing paddles on the mill, one rim on a hoist or cart."""
    def pt(t, f=1, shift=0):
        u, v = r*f*cos(t), r*f*sin(t)
        return (x+shift, y+v, z+u) if axis else (x+u, y+v, z+shift)
    n = 22 if buckets else 16
    for i in range(n):
        t = i*tau/n
        for offset in ((-depth*.46, depth*.46) if buckets else (0,)):
            beam(pt(t, 1, offset), pt(t+tau/n, 1, offset), r*.122, post if buckets else timber)
        if buckets:
            beam(pt(t, .93, -depth/2), pt(t, .93, depth/2), .096, pick((timber, plank, post)))
    for i in range(spokes):
        t = i*tau/spokes
        for shift in ((-depth*.46, depth*.46) if buckets else (0,)):
            beam(pt(t, 0, shift), pt(t, 1, shift), r*.087, timber)
    rod(pt(0, 0, -depth*.71), pt(0, 0, depth*.71), r*.157, iron, 9)


def log_pile(x, z, rows, length, radius, rotten=False):
    for j in range(rows):
        for i in range(rows-j):
            y = .042+radius*(1+j*1.72)
            a = x+(2*i-rows+j+1)*radius
            b = z+length/2+rand(-.038, .038)
            rod((a, y, z-length/2), (a, y, b), radius, char if rotten else post, 9)
            rod((a, y, b), (a, y, b+.008), radius*.858, timber if rotten else heart, 9)


def boards(x, z, rows, w, d):
    for j in range(rows):
        for i in range(3):
            box(x+rand(-.054, .049), .036+j*.055, z+(i-1)*d/3, w, .05, d*.31,
                pick((plank, heart, heart)))
        if j in (0, 2):
            for s in (-1, 1):
                box(x+s*w*.34, .083+j*.055, z, .045, .023, d, post)


def sawmill(ruin):
    # A mill race along the west gable, with an overhead wooden launder feeding the paddles.
    x = -1.074
    for side in (-1, 1):
        wall(x+side*.328, -.949, 1.86, 2, True, ruin=ruin)
    for i in range(19):
        box(x, .052, -.902+i*.097, .536, rand(.044, .07), .098,
            pick(("56736e", "668581", "79918b", "738d84") if not ruin else granite))
    for j in range(2 if not ruin else 1):
        z = -.822+.44*j
        for side in (-1, 1):
            box(x+.176*side, 0, z, .06, 1.068, .059, post)
        box(x, 1.013, z, .473, .074, .079, post)
    if not ruin:
        box(x, 1.08, -.595, .298, .049, .748, timber)
        for side in (-1, 1):
            box(x+side*.15, 1.079, -.595, .037, .119, .747, timber)
        box(x, 1.127, -.596, .269, .045, .729, "678580")
    wheel_rim(x, .552 if not ruin else .422, .19, .45, True, .337, 10, True)
    rod((-1.385, .55, .19), (-.33, .55, .19), .049, post)
    # Large timber roof, dry end of the yard and a slab on the log carriage.
    trestle(.304, -.325, 1.84, .96, .786, .455, roof_oak, ruin, 3)
    for i in range(17):
        box(-.593+i*.111, .049, -.209, .108, .067, 1.124, post)
    for i in range(4):
        box(.39, .142+i*.115, -.767, 1.62, .106, .048, timber)
    table(.032, .245, 1.153, .323, .292)
    rod((-.523, .401, .259), (.69, .401, .259), .092, post, 10)
    if not ruin:
        rod((.684, .401, .259), (.696, .401, .259), .079, heart, 10)
        rod((-.008, .323, .349), (.023, .323, .349), .164, "939897", 15)
        boards(-.103, .694, 4, .976, .37)
    log_pile(1.015, .467, 5, .797, .081, ruin)
    barrel(-.583, .531)


def cliff(x0, x1, rear, front, base, height, palette, count, mineral=None, phase=0):
    """An uneven bench broken into adjoining rock faces. Mineral occurs inside the cut."""
    cuts = [(x0+(x1-x0)*i/count + (rand(-.067, .067) if i not in (0, count) else 0))
            for i in range(count+1)]
    for i in range(count):
        a, b = cuts[i], cuts[i+1]
        z = front+rand(-.071, .054)+.055*cos(5*a+phase)
        h = height*rand(.926, 1.095)
        back = rear+rand(-.017, .045)
        r = min((b-a)*.185, .052)
        outline = [(a, back+r), (a-.012, z-r), (a+r, z), (b-r, z+.012),
                   (b+.014, z-r), (b, back+r), (b-r, back), (a+r, back)]
        rings = []
        seam = rand(.29, .55)
        for f, inset in [(0, -.024), (seam, -.007), (seam+.115, -.01), (.868, .006), (1, r)]:
            rings.append([(u+np.sign((a+b)*.5-u)*inset+rand(-.021, .021),
                           max(0, base+h*f+rand(-.052, .052)*h),
                           v+np.sign((back+z)*.5-v)*inset+rand(-.023, .023)) for u, v in outline])
        c = pick(palette)
        for j, (lo, hi) in enumerate(zip(rings, rings[1:])):
            for k in range(8):
                exposed = mineral and j == 1 and k in (1, 2, 3, 4) and i%4 != 2
                tint = pick(mineral) if exposed else c
                light = (.81, .87, .96, 1.16)[j]*rand(.87, 1.14)
                face([lo[k-1], lo[k], hi[k], hi[k-1]], tint, light)
        face(rings[-1], c, 1.12)
        if mineral and i%4 != 2:
            for j in range(4):
                size = rand(.021, .055)
                rubble(rand(a+r, b-r), base+h*(seam-.012), z, size, size*1.58, pick(mineral))
        for j in range(3):
            rubble(rand(a+r, b-r), base+h*.90, rand(back+r, z-r), rand(.043, .092), rand(.057, .123), pick(palette))


def wagon(x, z, kind, ruin):
    rod((x-.3, .174, z), (x+.3, .174, z), .035, iron, 6)
    for sign in (-1, 1):
        wheel_rim(x+.242*sign, .175, z, .143, True, .091, 7)
        box(x+sign*.169, .157, z, .044, .043, .573, char)
    crate(x, z, .398, .496, kind, y=.19, ruin=ruin)


def iron_mine(ruin):
    # A recessed black portal, with successive sets of pit props visible inside.
    cliff(-1.424, -.41, -.932, -.25, 0, .865, granite, 4, rust)
    cliff(.41, 1.40, -.908, -.071, 0, .851, granite, 4, rust)
    cliff(-.872, .984, -.91, -.32, .783, .386, granite, 6, rust)
    for i in range(24):
        x = rand(-1.28, 1.28)
        rubble(x, .65, rand(-.795, -.556), rand(.131, .235), .36+.29*(1-abs(x)), pick(granite))
    box(0, .019, -.839, 1, .941, .092, "171311")
    box(0, .798, -.524, .978, .126, .677, char)
    for j in range(3):
        z, width = -.143-.224*j, .435-j*.046
        top = .826-.066*j
        for s in (-1, 1):
            beam((s*width, .018, z), (s*(width-.077), top, z), .105, timber if not j else post)
            beam((s*(width-.061), top-.253, z), (s*(width-.276), top-.035, z), .058, timber)
            rod((s*(width-.061), top, z+.063), (s*(width-.061), top, z+.089), .025, iron, 6)
        box(0, top-.058, z, width*2+.154, .115, .146, plank if not j else post)
    for j in range(12):
        box(0, .057, -.667+.141*j, .573, .039, .074, post)
    for side in (-1, 1):
        box(.165*side, .093, .107, .026, .035, 1.672, "969496")
        beam((side*.159, .109, -.12), (.765+side*.16, .109, .83), .029, iron)
    if ruin:
        for i in range(5):
            beam((-.405, .156+i*.105, -.068), (.437, .23+i*.11, -.033), .067, post)
    wagon(.747, .516, "ore", ruin)
    wall(1.304, -.064, .911, 4, True, ruin=ruin)
    wall(-1.324, -.083, .931, 2, True, ruin=ruin)
    for i in (-1, 1):
        box(-.921+i*.307, 0, .393, .064, .566, .071, timber)
    table(-.941, .193, .658, .445)
    roof(-.923, .082, .857, .776, .539, .213, slate, ruin, lean=True)
    barrel(-.809, .694)
    load(1.016, .071, .015, .506, .308, rust, 15, .076)


def gold_mine(ruin):
    # Four splayed legs, diagonal bracing, a crowned sheave and a cable to the winding house.
    x, z = -.692, -.239
    box(x, .031, z, 1.05, .067, 1.035, "201b19")
    for s in (-1, 1):
        for t in (-1, 1):
            a, b = x+s*.493, z+t*.431
            box(a, .013, b, .221, .117, .214, rock, .04)
            box(a, .13, b, .19, .12, .176, "ad9f89", .029)
            beam((a, .204, b), (x+s*.255, 1.253, z+t*.229), .105, timber)
            beam((a, .247, b), (x-s*.279, .955, z+t*.294), .064, plank)
            beam((a, .263, b), (x+s*.29, .987, z-t*.293), .056, post)
        box(x, .947, z+s*.286, .744, .082, .094, timber)
        box(x+s*.291, .966, z, .082, .076, .681, post)
        wall(x-.512, z+s*.49, 1.023, 2, ruin=ruin)
        wall(x+s*.521, z-.476, .961, 2, True, ruin=ruin)
    roof(x, z, .974, .81, 1.251, .282, slate, ruin)
    if not ruin:
        wheel_rim(x, .989, z+.457, .244, False, .121, 8)
        rod((x, .989, z-.274), (x, .989, z+.556), .044, iron)
        cords((x-.21, .19, z+.432), (x-.21, 1.126, z+.432))
        cords((x+.155, 1.177, z+.437), (.813, .481, .073), .015)
    trestle(.813, -.437, .883, .624, .737, .246, roof_oak, ruin)
    for s in (-1, 1):
        box(.813+s*.31, .035, .028, .083, .45, .123, post)
        beam((.813+s*.31, .452, .028), (.813+s*.431, .641, -.163), .062, timber)
    rod((.406, .421, .028), (1.284, .421, .028), .114, iron, 12)
    for i in range(11):
        a = .593+.042*i
        rod((a, .421, .028), (a+.039, .421, .028), .174, heart, 10)
    for a in (.536, 1.033):
        rod((a, .421, .028), (a+.056, .421, .028), .21, post, 12)
    table(-.226, .651, .807, .465)
    if not ruin:
        for a in (-.406, -.055):
            strip((a, .303, .643), (a, .387, .643), iron, [(0, .108), (1, .16), (.99, .128), (.6, .11)], 12)
            load(a, .362, .643, .199, .186, gilt, 12, .034)
    for i in range(2):
        crate(.532+i*.535, .542+.074*i, .453, .52, "gold", ruin=ruin)
    barrel(-.911, .532, .143)
    wall(-1.392, .842, .689, 2, ruin=ruin)


def shards(x, y, z, size, dead=False):
    for i in range(7):
        a = i*tau/7
        r = size*.38
        p = x+r*cos(a), y, z+r*sin(a)
        q = x+2.03*r*cos(a), y+rand(.66, 1.78)*size, z+1.57*r*sin(a)
        strip(p, q, pick(("873f48", "98454c") if dead else ruby),
              [(0, .208*size), (.72, .259*size), (1, .023*size)], 5, a)


def quarry(ruin):
    cliff(-1.392, 1.36, -.913, -.305, .411, .488, limestone, 10, ruby, 1)
    cliff(-1.385, .657, -.903, .176, .022, .50, granite, 7, ruby, 2)
    cliff(-1.38, -.612, .026, .66, 0, .283, limestone, 3, ruby)
    for x, y, z in [(-.947, .491, -.149), (-.36, .511, -.212), (.254, .049, .253),
                    (-.424, .058, .297), (-1.145, .286, .473)]:
        shards(x, y, z, rand(.122, .192), ruin)
    # The derrick stands on its own masonry pad. A suspended stone basket sits between the benches.
    x, z = 1.032, .036
    box(x, .02, z, .705, .276, .691, rock, .034)
    for side in (-1, 1):
        wall(x-.321, z+side*.276, .642, 2, base=.215, ruin=ruin)
    box(x, .36, z, .143, .966 if not ruin else .405, .149, timber)
    for t in [-1, 1]:
        beam((x+.237, .394, z+t*.265), (x, .761, z), .073, post)
        box(x, .561, z, .167, .042, .161, iron)
    if not ruin:
        tip = (-.115, 1.417, .46)
        beam((1.121, 1.199, .06), tip, .084, timber)
        beam((x, .66, z), (.16, 1.348, .358), .066, plank)
        rod((-.119, 1.39, .404), (-.119, 1.39, .532), .068, iron)
        cords(tip, (-.114, .893, .461))
        cords(tip, (1.097, 1.344, .03))
        for t in (-1, 1):
            cords((-.114, .893, .461), (-.114+t*.17, .664, .461))
        crate(-.114, .461, .324, .303, "ore", y=.459)
    table(-.852, .761, .729, .335)
    if not ruin:
        for i in range(3):
            shards(-1.068+i*.211, .302, .734, .103)
        crate(.609, .636, .416, .394, "crystal")
    barrel(1.142, .643)
    wall(1.282, -.335, .98, 2, True, ruin=ruin)


def arch(x, y, z, r, count, palette, thickness):
    # Radial voussoirs around the curved openings.
    for i in range(count):
        a = tau*.5*i/count
        b = tau*.5*(i+.98)/count
        beam((x+r*cos(a), y+r*sin(a), z), (x+r*cos(b), y+r*sin(b), z), thickness, pick(palette), 1.33)


def mercury(ruin):
    # Limewashed stone hall with quoined corners and a lower battery of brick retorts.
    box(-.281, .012, -.365, 1.947, 1.013, .926, "e3d4b8" if not ruin else "aca18d")
    for x in (-1.23, .674):
        for j in range(8):
            box(x, .011+j*.124, .085, .132 if j%2 else .21, .119, .151, pick(limestone), .03)
    roof(-.277, -.361, 2.178, 1.194, 1.008, .425, slate, ruin)
    # The gable at each end.
    for s in (-1, 1):
        x = -.282+s*.965
        for j in range(8):
            box(x, 1.002+j*.051, -.36, .047, .055, .917-.114*j, "cebfa6")
        box(x, .42, -.392, .118, .389, .205, char)
        for t in (-1, 1):
            box(x, .441, -.39+t*.059, .143, .322, .014, iron)
    for x in (-.917, -.445, .161):
        box(x, .634, .103, .152, .273, .033, "302b27")
        box(x, .615, .123, .208, .046, .075, "998971")
        for t in (-1, 1):
            box(x+t*.042, .641, .126, .012, .253, .022, plank)
    box(-.307, .046, .11, .326, .387, .043, char)
    arch(-.303, .387, .15, .189, 10, granite, .079)
    for i in range(7):
        box(-.435+i*.043, .048, .153, .039, .366+.094*sin(tau*i/12), .032, post)
    for s in (-1, 1):
        box(-.305+s*.189, .037, .145, .071, .35, .074, rock)
        box(-1.024+s*.281, .043, .627, .051, .437, .05, timber)
    roof(-1.03, .41, .736, .571, .488, .162, roof_oak, ruin, lean=True)
    table(-1.038, .558, .707, .438)
    if not ruin:
        for j in range(3):
            x = -1.244+j*.196
            strip((x, .301, .647), (x, .509, .647), "b7d7da",
                  [(0, .063), (.34, .079), (.64, .035), (.91, .023), (1, .034)], 9)
    # Brick chimney, projecting courses and a dark open flue.
    for j in range(15 if not ruin else 9):
        w = (.384-.009*j)+(.077 if j in (5, 12, 14) else 0)
        box(1.111, .102*j, -.467, w, .102, w, pick(brick))
    if not ruin:
        box(1.111, 1.53, -.467, .211, .007, .208, coal)
    wall(.045, .78, 1.262, 2, base=.015, ruin=ruin)
    box(.724, .158, .354, 1.247, .388, .769, pick(brick))
    for j in range(9):
        a = tau*.5*j/9
        b = tau*.5*(j+1)/9
        for k in range(8):
            if ruin and j > 4 and k < 4:
                continue
            x = .092+k*.158
            # A continuous barrel vault with an exposed rim at each end.
            def corner(u, angle, r):
                return x+u, .517+(.284+r)*sin(angle), .362+(.425+r)*cos(angle)
            c = pick(tile)
            face([corner(0, a, 0), corner(.158, a, 0), corner(.158, b, 0), corner(0, b, 0)], c)
            face([corner(0, a, -.028), corner(.158, a, -.028), corner(.158, a, 0), corner(0, a, 0)], c, .7)
            if k in (0, 7):
                edge = 0 if not k else .158
                panel = [corner(edge, a, 0), corner(edge, b, 0), corner(edge, b, -.046), corner(edge, a, -.046)]
                face(panel if k else panel[::-1], c, .78)
    for i in range(4):
        x = .258+i*.298
        box(x, .231, .743, .203, .216, .034, coal)
        arch(x, .404, .773, .126, 7, brick, .052)
        if not ruin:
            strip((x, .221, .836), (x, .461, .836), pick(("bb7654", "d59764", "ab6643")),
                  [(0, .062), (.45, .087), (.74, .076), (.91, .04), (1, .06)], 9)
    barrel(-.599, .463, .089)


def kiln(x, z, ruin):
    # A corbelled stone dome, with a stoke hole and a short flue.
    for j in range(9 if not ruin else 5):
        h = j*.104
        r = .486*(1-(max(0, h-.198)/.733)**2)**.5
        count = round(r*30)
        for i in range(count):
            angle = tau*(i+.5*(j%2))/count
            if (j < 4 and sin(angle)>.931) or (ruin and j > 2 and rng.random()<.42):
                continue
            def step(t):
                return x+r*cos(t), .069+h, z+r*sin(t)
            beam(step(angle-.49*tau/count), step(angle+.49*tau/count),
                 .115, pick(limestone), 1.21)
    box(x, .025, z+.368, .325, .383, .053, "261d1a")
    arch(x, .308, z+.47, .182, 9, granite, .083)
    if not ruin:
        rod((x, .849, z), (x, .989, z), .148, shale, 12)
        rod((x, .982, z), (x, 1.046, z), .175, rock, 12)
        rod((x, 1.042, z), (x, 1.054, z), .116, coal, 12)
        load(x, .054, z+.449, .248, .165, ("ff8027", "fc4b17", "c23312"), 11, .041)


def sulfur(ruin):
    cliff(-1.41, 1.344, -.916, -.608, .436, .466, limestone, 9, ochre, 2)
    cliff(-1.413, .312, -.89, -.118, .152, .376, limestone, 6, ochre)
    cliff(-1.402, -.393, -.421, .228, 0, .264, granite, 4, ochre, 1)
    for j in range(29):
        x = rand(-1.332, .223)
        rubble(x, .529, rand(-.484, -.246), rand(.031, .092), rand(.048, .113), pick(ochre))
    kiln(.803, -.177, ruin)
    wagon(-.776, .604, "sulfur", ruin)
    for i in range(2):
        x, z = .336+i*.374, .738-.153*i
        strip((x, .033, z), (x, .306, z), plank, [(0, .113), (.85, .154), (1, .142)], 11)
        for j in range(4):
            y = .085+j*.059
            rod((x, y, z), (x, y+.018, z), .131+j*.007, post, 10)
        if not ruin:
            load(x, .287, z, .234, .221, ochre, 13, .049)
    wall(1.316, .063, .828, 3, True, ruin=ruin)
    wall(.928, .84, .445, 2, ruin=ruin)


def deposit(kind):
    if kind == "lumber":
        log_pile(-.923, -.216, 5, 1.24, .093)
        log_pile(.711, -.283, 6, 1.157, .092)
        log_pile(-.017, -.414, 4, .978, .079)
        boards(.053, .533, 4, 1.476, .474)
        for i in range(5):
            rod((-1.281, .133+i*.109, .612), (-.331, .133+i*.109, .613), .063, post)
        for s in (-1, 1):
            box(-.816+s*.331, 0, .709, .065, .605, .071, post)
        return
    seam = minerals[kind]
    palette = dict(ore=granite, gold=("73645a", "736962", "5f5956"), crystal=granite,
                   sulfur=limestone, mercury=("ccc2af", "b3ab9e", "c2b9ae"))[kind]
    # A stepped seam in situ, with a diagonal break and a fan of scree. No buildings.
    offset = {"mercury": -.44, "ore": .34, "sulfur": -.25, "gold": .068, "crystal": -.14}[kind]
    cliff(-1.353, 1.363, -.893, -.076, .039, .594, palette, 10, seam, 1)
    cliff(-.864+offset, .891+offset, -.922, -.448, .549, .389, palette, 6, seam)
    cliff(-1.371, -.048+offset, -.197, .518, .02, .309, palette, 5, seam, 2)
    cliff(.069+offset, 1.313, -.192, .32, .012, .395, palette, 4, seam, 3)
    for j in range(27):
        x, z = rand(-1.22, 1.23), rand(.413, .761)
        r = rand(.047, .162)
        rubble(x, .034, z, r, r*1.22, pick(palette+seam))
    for i in range(8):
        x, y, z = (-1.049+i*.284, .567, -.288) if i < 4 else (i*.352-1.397, .339, .15)
        if kind == "crystal":
            shards(x, y-.065, z, rand(.129, .205))
        else:
            load(x, y-.01, z, .333, .284, seam, 10, .061)
    for i in range(6):
        x = -.984+i*.417
        if kind == "crystal":
            shards(x, .062, .64, .162)
        else:
            load(x, .101, .656, .247, .219, seam, 6, .055)


def wreck():
    # Fallen boards across the yard and ivy on the broken masonry.
    for i in range(7):
        x = rand(-1.027, .583)
        z = rand(.52, .84)
        beam((x, .082, z), (x+rand(.25, .717), rand(.153, .266), z-.284), .058, post, 1.51)
    for i in range(21):
        x, z = rand(-1.312, 1.322), rand(.456, .823)
        rubble(x, .046, z, rand(.04, .129), rand(.079, .148), pick(moss+granite))
    for _, tint, c in faces:
        if c not in moss:
            tint[:] = .48*tint+.19*tint.mean()


def mine(kind, stage):
    rng.seed(kind)
    ruined = stage == "abandoned"
    yard(kind, ruined)
    if stage == "deposit":
        deposit(kind)
    else:
        build = {"lumber": sawmill, "ore": iron_mine, "gold": gold_mine, "crystal": quarry,
                 "mercury": mercury, "sulfur": sulfur}
        build[kind](ruined)
        if ruined:
            wreck()


def obelisk():
    rng.seed("wayfinding")
    for j in range(3):
        for i in range(12):
            t = i*tau/12
            r = .399-j*.073

            def pos(a):
                return r*cos(a), .054+j*.102, -.49+r*sin(a)
            beam(pos(t-.255), pos(t+.255), .102, rng.choice([rock, shale, sand]), 1.42)
    rod((0, .06, -.49), (0, .31, -.49), .275, shale, 12)

    def shaft(lo, hi, start, end, c):
        strip((0, lo, -.49), (0, hi, -.49), c, [(0, start), (1, end)], 4, tau/8)
    shaft(.305, 1.782, .262, .154, "454755")
    shaft(1.776, 2.035, .162, .003, brass)
    for y, r in [(.315, .30), (.431, .278), (.485, .268), (1.57, .196), (1.72, .181), (1.768, .19)]:
        shaft(y, y+.048, r, r-.009, brass)
    for i in range(4):
        angle = i*tau/4

        def at(u, y, d=0):
            r = .185-(y-.305)*.051+d
            return r*cos(angle)+u*sin(angle), y, -.49+r*sin(angle)-u*cos(angle)
        for s in (-1, 1):
            rod(at(.148*s, .45), at(.094*s, 1.73), .013, brass, 5)
            for j in range(4):
                y = .58+j*.24
                rod(at(0, y), at(.069*s, y+.092), .012, brass, 5)
                rod(at(.069*s, y+.092), at(0, y+.184), .012, brass, 5)
                rod(at(0, y+.068), at(0, y+.119), .018, "4cdacf", 6)
    for i in range(26):
        t = i*tau/26
        stone(.412*cos(t), 0, -.483+.393*sin(t), .054, rand(.09, .17), rock, n=6)
    for i in range(8):
        z = .048+i*.131
        beam((-.267, .027, z), (.267, .027, z), .059, shale, 1.98)
        for s in (-1, 1):
            beam((s*.18, .063, z), (s*.232, .063, z), .013, brass)


def occlusion(p, normals):
    """Approximate sky exposure with depth samples from eight directions, baked into vertex tint."""
    probes = (p+normals[:, None, :]*.016).reshape(-1, 3)
    samples = np.vstack((p.reshape(-1, 3), p.mean(axis=1), ((p+np.roll(p, 1, axis=1))*.5).reshape(-1, 3)))
    shaded = np.zeros(len(probes))
    for i in range(8):
        t = i*tau/8
        u = np.array([cos(t), 0, sin(t)])
        w = unit(np.array([-sin(t), .67+i%2, cos(t)]))
        v = np.cross(u, w)
        def bins(points):
            xy = ((points @ np.stack((u, v), 1))*24+96).astype(int)
            return xy[:, 1]*192+xy[:, 0]
        depth = np.full(192*192, -10.)
        np.maximum.at(depth, bins(samples), samples @ w)
        gap = depth[bins(probes)] - probes @ w
        shaded += np.clip((gap-.025)*12, 0, 1)*np.clip(1.35-gap, 0, 1)
    return (1.21-.091*shaded).reshape(-1, 3, 1)


def export(folder, name):
    # Split the corners where the normal or the planar UV projection changes.
    triangles, colors, finishes = [], [], []
    for poly, tint, finish in faces:
        for i in range(1, len(poly)-1):
            triangles.append((poly[0], poly[i], poly[i+1]))
            colors.append(tint)
            finishes.append(2 if finish in woods else int(finish in {iron, brass, "d9f6ff", ore["gold"], "939897", "b7d7da"}))
    p = np.array(triangles)
    ns = np.cross(p[:, 1]-p[:, 0], p[:, 2]-p[:, 0])
    valid = np.linalg.norm(ns, axis=1) > 1e-8
    ns, p, colors, finishes = ns[valid], p[valid], np.array(colors)[valid], np.array(finishes)[valid]
    # Reproduce the renderer's centring and reject invalid geometry before writing it.
    span = np.ptp(p, axis=(0, 1))
    monument = name == "object_obelisk"
    if np.any(span > ([1, 2.1, 2] if monument else [3, 1.6, 2])):
        print("OVERSIZE", name, span, p.min(axis=(0, 1)), p.max(axis=(0, 1)))
    mid = p.min(axis=(0, 1)) + span / 2
    centre = p[np.abs(p[:, :, 0] - mid[0]) < .5]
    if monument and centre[centre[:, 2] > mid[2], 1].max(initial=0) > .15:
        raise ValueError(f"{name}: entrance obstructed")
    if not monument and not 4000 <= len(p) <= 10000:
        print("CHECK TRIS", name, len(p))
    ns /= np.linalg.norm(ns, axis=1, keepdims=True)
    colors *= (.81 + .19*ns[:, 1, None])
    colors = colors[:, None, :] * np.clip(.63+2*p[:, :, 1, None], .52, 1.15)
    axis = np.argmax(abs(ns), axis=1)
    uv = np.take_along_axis(p, ((axis[:, None, None]+np.array([1, 2])) % 3), 2)
    uv *= 1.6
    pictures = ["stone", "normal", "orm"]
    if not monument:
        colors *= occlusion(p, ns)
        wood_mask = finishes == 2
        if wood_mask.any():
            pictures.append("grain")
            # Project the grain along the longest non-diagonal edge of each timber face.
            points = p[wood_mask]
            edges = np.roll(points, -1, axis=1) - points
            order = np.argsort(np.linalg.norm(edges, axis=2), axis=1)
            u = edges[np.arange(len(points)), order[:, 1]]
            u /= np.linalg.norm(u, axis=1, keepdims=True)
            v = np.cross(u, ns[wood_mask])
            uv[wood_mask] = np.stack([(points * direction[:, None, :]).sum(2) for direction in (u, v)], axis=2)
            colors[wood_mask] *= 1.28
    doc = dict(asset={"version": "2.0", "generator": "Eternal Wars mine-models"}, nodes=[dict(mesh=0, name=name)],
               scenes=[dict(nodes=[0])], scene=0, accessors=[], bufferViews=[], materials=[], meshes=[dict(primitives=[])],
               textures=[dict(source=i) for i in range(len(pictures))],
               images=[dict(uri=f"textures/object_quarry_{s}.png") for s in pictures])
    data = bytearray()

    def attr(arr, typ, component=5126):
        while len(data) % 4:
            data.append(0)
        index = len(doc["accessors"])
        buffer = arr.astype({5126: "<f4", 5123: "<u2", 5121: "u1"}[component])
        doc["bufferViews"].append(dict(buffer=0, byteLength=buffer.nbytes, byteOffset=len(data)))
        data.extend(buffer.tobytes())
        accessor = dict(bufferView=index, componentType=component, count=len(arr), type=typ)
        if typ == "VEC3":
            accessor.update(min=buffer.min(0).tolist(), max=buffer.max(0).tolist())
        if component == 5121:
            accessor["normalized"] = True
        doc["accessors"].append(accessor)
        return index

    for slot in range(3):
        metallic = slot == 1
        mask = finishes == slot
        if not mask.any():
            continue
        coords = p[mask].reshape(-1, 3)
        normal = np.repeat(ns[mask], 3, 0)
        rgba = np.column_stack([np.clip(colors[mask].reshape(-1, 3)*255, 0, 255), np.full(len(coords), 255)])
        values = np.column_stack([coords, normal, uv[mask].reshape(-1, 2), rgba])
        v, ind = np.unique(values.round(6), axis=0, return_inverse=True)
        if len(v) > 65535:
            raise ValueError(f'{name}: exceeds 16-bit index range')
        attrs = dict(POSITION=attr(v[:, :3], "VEC3"), NORMAL=attr(v[:, 3:6], "VEC3"),
                     TEXCOORD_0=attr(v[:, 6:8], "VEC2"), COLOR_0=attr(v[:, 8:], "VEC4", 5121))
        prim = dict(attributes=attrs, indices=attr(ind.ravel(), "SCALAR", 5123), material=len(doc["materials"]))
        doc["meshes"][0]["primitives"].append(prim)
        pbr = dict(baseColorTexture=dict(index=3 if slot == 2 else 0), metallicRoughnessTexture=dict(index=2),
                   metallicFactor=.57 if metallic else .01, roughnessFactor=.48 if metallic else .94)
        doc["materials"].append(dict(name=("Weathered", "Alloy", "Timber")[slot], pbrMetallicRoughness=pbr,
                                     normalTexture=dict(index=1, scale=.51), occlusionTexture=dict(index=2)))
    while len(data) % 4:
        data.append(0)
    doc["buffers"] = [dict(byteLength=len(data))]
    js = json.dumps(doc, separators=(",", ":")).encode()
    js += b" "*(-len(js) % 4)
    content = struct.pack("<I4s", len(js), b"JSON")+js+struct.pack("<I4s", len(data), b"BIN\0")+data
    (folder/(name+".glb")).write_bytes(struct.pack("<4sII", b"glTF", 2, 12+len(content))+content)
    print(name, len(p), np.ptp(p, axis=(0, 1)).round(2))
    faces.clear()


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    folder = parser.parse_args().folder
    textures(folder/"textures")
    grain = "object_quarry_grain.png"
    shared = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/objects/textures"
    if (shared/grain).resolve() != (folder/"textures"/grain).resolve():
        shutil.copyfile(shared/grain, folder/"textures"/grain)
    for kind in ore:
        for stage, prefix in [("active", "mine"), ("abandoned", "mine_abandoned"), ("deposit", "deposit")]:
            mine(kind, stage)
            export(folder, f"object_{prefix}_{kind}")
    obelisk()
    export(folder, "object_obelisk")
