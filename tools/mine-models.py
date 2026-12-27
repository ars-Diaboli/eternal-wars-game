"""Build the original mine, deposit and obelisk GLBs. Requires Python 3.11+ and NumPy.

Run python tools/mine-models.py .shots/mines53/objects and inspect the output before copying it
into models/objects. Coordinates are glTF Y-up, +Z front. One unit per tile. The mine occupies 3 by 2
tiles with an adjacent entrance on its southern edge. Lodes fit 150–170 px at travel zoom and are
capped at 10,000 triangles, below the 54,000–72,000 quarter-block planning range.
"""
import argparse
from contextlib import contextmanager
import json
import random
import struct
import shutil
import zlib
from math import cos, sin, tau
from pathlib import Path

import numpy as np
import object_finishes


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
# UV2 is constant across a triangle: part number (see mine_cycles.gdshaderinc)
# and, for individual puffs, ropes and stones, a phase or an anchor height.
motion = {}
parts = dict(stock=1, cart=2, wheel=3, pulley=4, drum=5, bucket=6, cable=7,
             boom=8, basket=9, sling=10, loose=11, stone=12, liquid=13, ember=14,
             wick=15, winding=16, dust=20, smoke=21, vapor=22, trace=23,
             lantern=24, fire=25, spark=26, heat=27)


@contextmanager
def moving(part, parameter=0):
    first = len(faces)
    yield
    if part:
        for i in range(first, len(faces)):
            motion.setdefault(i, (parts[part], parameter))


def air(part, x, y, z, count=1, offset=0):
    # Horizontal marker quads. The shader expands them in view space.
    for i in range(count):
        with moving(part, offset+i/count):
            face([(x+u*.07, y, z+v*.07) for u, v in ((-1,-1), (1,-1), (1,1), (-1,1))], "ffffff")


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
ochre = ("ffd712", "ffe21e", "ffdf40", "f0b20b")
rust = ("566178", "834930", "959ead", "596273", "645757")
gilt = ("e5b24a", "ffca51", "ffde86")
ruby = ("b70e31", "b4123b", "ff4560")
# Break the red host rock with the same silver as the mercury flask, including the upper seams.
silver = "a4b9d1"
cinnabar = (silver, "dbe6f8", "a53424")
minerals = dict(gold=gilt, ore=rust, sulfur=ochre, crystal=ruby, mercury=cinnabar)
pick = rng.choice


def pickup_material(name, finish):
    """The same PBR recipes and Godot material names for loose piles and mine fragments."""
    pbr = dict(metallicFactor=.56 if finish == "metal" else .02, roughnessFactor=.87 if finish == "matte" else .29)
    mat = dict(name="Pickup_"+finish, pbrMetallicRoughness=pbr)
    if name == "object_pile_gold" or finish == "coins":
        mat["name"] = "Pickup_coins"
        pbr.update(metallicFactor=.96, roughnessFactor=.21)
    elif name == "object_pile_crystal" and finish == "b70e31":
        mat["name"] = "Pickup_crystal"
        pbr.update(roughnessFactor=.13)
    if finish in ("coins", "jewels"):
        return mat
    if finish == "timber":
        pbr.update(baseColorTexture=dict(index=3))
        mat["normalTexture"] = dict(index=1, scale=.35)
    elif finish in ("metal", "matte"):
        pbr.update(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=2))
        mat["normalTexture"] = dict(index=1, scale=.24 if finish == "metal" else .44)
        if name == "object_pile_sulfur":
            mat["emissiveFactor"] = [.076, .045, .0003]
    elif finish == "coal":
        mat["emissiveFactor"] = [.92, .065, .002]
    elif finish == "glass":
        mat.update(alphaMode="BLEND", doubleSided=True)
        pbr.update(baseColorFactor=[1, 1, 1, .34], roughnessFactor=.13)
    else:
        mat["emissiveFactor"] = [.9, .13, .01] if finish == "fire" else (color(finish)*.085).tolist()
    return mat


# Separate the product from the structure, even when both contain wood or metal.
log_tints = ("593325", "edb970", "ae7043", "64422a", "854122")
dark_shards = ("873f48", "98454c")
product = {**dict.fromkeys(log_tints, "timber"), **dict.fromkeys(rust+ochre, "matte"),
           **dict.fromkeys(ruby+dark_shards, "b70e31"), **dict.fromkeys(gilt, "metal"),
           **dict.fromkeys(cinnabar, "metal"), "596273": "metal", "c18239": "metal", "cde9f4": "glass"}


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
    profile = [(0, r), (.76, r*.89), (1, r*.64)] if r > .063 and c not in product else [(0, r), (1, r*.55)]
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
        if not j:
            # The renderer seats the work floor at y=0. Only the downhill edge of this footing is exposed.
            rim = np.array(ring)
            lip = rim * [1.01, 1, 1.01] - [0, .062, 0]
            toe = rim * [1.016, 1, 1.016] - [0, .392, 0]
            for i in range(n):
                face([rim[i-1], rim[i], lip[i], lip[i-1]], "978770", 1-i%4*.048)
                face([lip[i-1], lip[i], toe[i], toe[i-1]], granite[i%len(granite)], .73)
    for i in range(74):
        x, z = rand(-1.39, 1.39), rand(-.91, .92)
        r = rand(.015, .068)
        strip((x, .003, z), (x, rand(.045, .095), z), pick(granite+moss[:1]),
              [(0, r), (1, r*.56)], 4, rand(0, 1), .23)
    # Low tufts and fallen stone at the margins.
    for i in range(23 if abandoned else 15):
        x, z = pick([-1, 1])*rand(1.17, 1.38), rand(-.82, .83)
        for k in range(5):
            a = x+rand(-.059, .059)
            face([(a-.018, .013, z), (a+.019, .01, z),
                  (a+rand(-.05, .05), rand(.073, .16), z+rand(-.06, .06))], pick(moss))
    # Break the apron edge into gravel instead of a continuous plinth.
    for i in range(23):
        x = rand(-1.35, 1.35)
        strip((x, .001, .888), (x, rand(.023, .06), .906), pick(granite+("9f896d",)),
              [(0, rand(.038, .081)), (1, .027)], 4, rand(0, 2), .18)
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


def crate_frame(x, y, z, w, d, ruin):
    box(x, y, z, w, .068, d, char)
    for sign in (-1, 1):
        for j in range(2 if not ruin else 1):
            box(x, y+.05+.089*j, z+sign*d/2, w, .082, .029, plank)
            box(x+sign*w/2, y+.05+.089*j, z, .029, .082, d, timber)
        for t in (-1, 1):
            box(x+sign*w*.47, y, z+t*d*.52, .032, .244, .035, post)


def crate(x, z, w, d, kind, y=.05, ruin=False):
    """Same timber frame for stocks, the hanging quarry basket and both cart bodies."""
    crate_frame(x, y, z, w, d, ruin)
    if not ruin:
        box(x, y+.075, z, w-.04, .114, d-.035, shale)
        load(x, y+.175, z, w-.035, d-.031, limestone if kind == "gold" else minerals[kind], 14, .076 if kind == "gold" else .09)
        if kind == "gold":
            load(x, y+.248, z, w*.87, d*.85, gilt, 10, .052)


def cords(a, b, r=.011):
    rod(a, b, r, "ad9365", 5)


def wheel_rim(x, y, z, r, axis, depth, spokes):
    def pt(t, f=1, shift=0):
        u, v = r*f*cos(t), r*f*sin(t)
        return (x+shift, y+v, z+u) if axis else (x+u, y+v, z+shift)
    n = 16
    for i in range(n):
        t = i*tau/n
        beam(pt(t), pt(t+tau/n), r*.122, timber)
    for i in range(spokes):
        t = i*tau/spokes
        beam(pt(t, 0), pt(t), r*.087, timber)
    rod(pt(0, 0, -depth*.71), pt(0, 0, depth*.71), r*.157, iron, 9)


def log_pile(x, z, rows, length, radius, rotten=False, tiers=None):
    """Free piles taper. Retained stacks interlock in alternating courses."""
    for j in range(tiers or rows):
        count = rows-(j%2 if tiers else j)
        for i in range(count):
            y = .042+radius*(1+j*1.72)
            a = x+(2*i-count+1)*radius
            b = z+length/2+rand(-.038, .038)
            rod((a, y, z-length/2), (a, y, b), radius, log_tints[3] if rotten else log_tints[0], 9)
            for k, scale in enumerate((.858, .604, .513, .241)):
                ring = [(a+radius*scale*cos(t*tau/9), y+radius*scale*sin(t*tau/9), b+.011+k*.002)
                        for t in range(9)]
                face(ring, log_tints[1 if not rotten and k % 2 == 0 else 2])
            if tiers and j+1 < tiers and 0 < i < count-1:
                continue
            for s in (-1, 1):
                rod((a+s*radius*.52, y+radius*.825, z-length/2),
                    (a+s*radius*.51, y+radius*.83, b), radius*.087, log_tints[4], 4)


def boards(x, z, rows, w, d):
    for j in range(rows):
        for i in range(3):
            box(x+rand(-.054, .049), .036+j*.055, z+(i-1)*d/3, w, .05, d*.31,
                pick((log_tints[2], log_tints[1], log_tints[1])))
        if j in (0, 2):
            for s in (-1, 1):
                box(x+s*w*.34, .083+j*.055, z, .045, .023, d, post)


# Only the working mill emits these colours. The sash and loose flakes share one surface.
blade, bevel, sash, band, shaving = "b9c9d2", "f7f5eb", "c49255", "4b4540", "ffd993"
saw_parts = {blade, bevel, sash, band, shaving}


def side_roof(x, z, width, depth, y, rise, colours, ruin, faction):
    """Shape the secondary shed without changing the random stream for the yard."""
    first = len(faces)
    roof(x, z, width, depth, y, rise, colours, ruin, lean=True)
    if not faction:
        return
    import industrial_parts
    style = industrial_parts.STYLES[faction]
    crown = np.array(industrial_parts.profile(style.crown))
    paint = industrial_parts.paint(style.roof)
    for i in range(first, len(faces)):
        points, tint, finish = faces[i]
        points = np.array(points, dtype=float)
        u = 2*(points[:, 0]-x)/width
        # A low transverse vault spans the side bays, supported at the two eaves.
        points[:, 1] += .43*np.interp(u, crown[:, 0], crown[:, 1])
        if finish not in woods or finish in colours:
            tint = .34*tint+.66*paint
        faces[i] = points, tint, finish


def saw_bench(ruin, faction=None):
    """West bay. Keep the eave behind the blade so the cut is visible from above."""
    x = -1.006
    side_roof(x, -.289, .918, 1.073, 1.098, .203, roof_oak, ruin, faction)
    for s in (-1, 1):
        a = x+s*.358
        for z in (-.731, .43):
            box(a, .013, z, .165, .16, .174, pick(granite), .061)
            box(a, .165, z, .102, (1.11 if z < 0 else .981), .111, timber)
        beam((a, 1.249, -.731), (a, 1.058, .462), .074, post)
        beam((a, .747, .43), (a, 1.103, .052), .073, plank)
        # Iron guides, log carriage rails and feet.
        box(a-s*.072, .201, .434, .041, .857, .065, iron)
        box(x+s*.211, .107, .254, .063, .095, .89, post)
        for z in (.119, .602):
            box(x+s*.216, .061, z, .089, .153, .087, timber)
    box(x, 1.044, .43, .856, .095, .131, timber)
    for s in (-1, 1):
        a = x+s*.358
        box(a, 1.048, .504, .086, .086, .03, iron)
        rod((a, 1.093, .518), (a, 1.093, .541), .024, brass, 6)
    box(x, .203, .454, .58, .057, .404, post)
    for z in (.343, .587):
        box(x, .251, z, .577, .066, .052, timber)
    if ruin:
        # The sash has come off one guide and jammed at the bottom of the stroke.
        beam((x-.288, .841, .509), (x+.274, .604, .508), .087, post)
        beam((x-.167, .785, .497), (x-.093, .239, .518), .053, "825643")
        beam((x+.116, .664, .486), (x+.204, .428, .499), .058, "764431")
        beam((x-.392, .359, .55), (x+.309, .87, .55), .094, timber)
        return
    # The cutters and their crosshead travel as a single sash in the guides.
    box(x, .802, .469, .581, .087, .108, sash)
    box(x, .877, .472, .55, .022, .107, band)
    for s in (-1, 1):
        a = x+s*.122
        box(a, .21, .465, .081, .609, .023, blade)
        box(a+s*.031, .21, .478, .017, .607, .006, bevel)
        box(a, .788, .527, .109, .104, .022, band)
        rod((a, .84, .536), (a, .84, .564), .024, bevel, 6)
        for j in range(13):
            h = .317+j*.037
            tooth = [(a-s*.038, h, .474), (a-s*.071, h-.009, .474), (a-s*.038, h+.033, .474)]
            face(tooth, bevel)
            face(tooth[::-1], bevel)
    cut_log(x, .376, .509, .566, .118)
    # A shallow bed of shavings and loose flakes that the shader throws from the cut.
    for i in range(42):
        a, b = rand(-.238, .239), rand(.661, .886)
        height = .065 - .148*abs(a)
        rubble(x+a, .042, b, rand(.024, .061), height, pick((heart, "dcab67")))
    for i in range(72):
        a, b = x+rand(-.393, .401), rand(.687, .947)
        r = rand(.01, .025)
        chip = [(a-r, .094, b-r), (a+r, .096, b), (a, .112, b+r)]
        face(chip, shaving)
        face(chip[::-1], shaving)


def cut_log(x, y, z, length, radius):
    """A crosswise billet with pale end grain and strips of bark."""
    end = length/2
    rod((x-end, y, z), (x+end, y, z), radius, log_tints[0], 10)
    for s in (-1, 1):
        a = x+s*end
        rod((a, y, z), (a+.007*s, y, z), radius*.85, log_tints[1], 10)
        rod((a+.007*s, y, z), (a+.01*s, y, z), radius*.51, log_tints[2], 8)
    for j in range(6):
        t = j*.68-.42
        h, b = y+radius*.965*sin(t), z+radius*.965*cos(t)
        rod((x-end, h, b), (x+end, h, b), .009, log_tints[4], 4)


def timber_rack(ruin):
    # Three tiers with open air between pale board edges.
    for s in (-1, 1):
        a = -.071+s*.352
        for z in (.042, .478):
            box(a, .048, z, .044, .738, .058, post)
    for j in range(3):
        h = .145+j*.22
        for s in (-1, 1):
            box(-.071+s*.348, h-.045, .399, .06, .052, .763, plank)
        if ruin and j:
            continue
        for k in range(2):
            for i in range(3):
                box(-.082+rand(-.026, .026), h+k*.072, .324+i*.173, rand(.855, .891),
                    .068, .168, log_tints[2] if ruin else log_tints[1])
    if ruin:
        beam((-.48, .76, .542), (.28, .162, .604), .093, timber)
        beam((-.458, .22, .553), (.308, .686, .56), .08, post)
    else:
        boards(-.074, .855, 3, .864, .204)


def log_ramp(ruin):
    # A pair of skids drops from the mill deck toward the road.
    for s in (-1, 1):
        a = .566+s*.138
        box(a, .049, .073, .082, .408, .08, timber)
        if ruin and s == 1:
            beam((a, .462, .019), (a, .313, .344), .083, post)
            beam((a, .125, .426), (a+.089, .067, .817), .086, post)
        else:
            beam((a, .47, .019), (a, .071, .908), .086, timber)
            beam((a, .17, .086), (a, .231, .549), .045, plank)
    for b in (.127, .481, .803):
        box(.566, .391-.45*b, b, .315, .062, .047, post)
    if ruin:
        rod((.493, .129, .604), (1.072, .109, .882), .081, log_tints[3])
    else:
        for b in (.134, .448, .758):
            cut_log(.566, .646-.45*b, b, .391, .117)
            for s in (-1, 1):
                box(.566+s*.14, .448-.45*b, b+.085, .064, .139, .051, iron)


def saw_shed(ruin, faction=None):
    # Keep the timber bunk in daylight outside the final roof truss.
    first = len(faces)
    trestle(.104, -.353, 1.216, .969, .924, .447, roof_oak, ruin)
    if faction:
        # Consume exactly the plain roof's wear draws. Keep every moving part identical.
        del faces[first:]
        district_roof(faction, ruin, False)
    for i in range(11):
        box(-.464+i*.111, .049, -.229, .108, .067, 1.124, post)
    for i in range(5):
        box(.109, .142+i*.115, -.767, 1.156, .106, .048, timber)


def timber_stock(ruin):
    if ruin:
        log_pile(1.121, .304, 4, 1.131, .088, rotten=True, tiers=2)
    else:
        log_pile(1.121, .017, 4, 1.776, .091, tiers=6)
    for z in (-.523, .657):
        for x in (.761, 1.462):
            box(x, .033, z, .04, .41 if ruin else .801, .066, post)


def cliff(x0, x1, rear, front, base, height, palette, count, mineral=None, phase=0):
    """An uneven bench broken into adjoining rock faces. Mineral occurs inside the cut."""
    cuts = [(x0+(x1-x0)*i/count + (rand(-.067, .067) if i not in (0, count) else 0))
            for i in range(count+1)]
    for i in range(count):
        a, b = cuts[i], cuts[i+1]
        z = front+rand(-.071, .054)+.071*cos(5*a+phase)
        h = height*rand(.926, 1.095)
        back = rear+rand(-.017, .045)
        r = min((b-a)*.185, .052)
        outline = [(a, back+r), (a-.012, z-r), (a+r, z), (b-r, z+.012),
                   (b+.014, z-r), (b, back+r), (b-r, back), (a+r, back)]
        rings = []
        seam = rand(.26, .583)
        for f, inset in [(0, -.027), (seam, -.012), (seam+.171, -.026), (.868, .006), (1, r)]:
            rings.append([(u+np.sign((a+b)*.5-u)*inset+rand(-.021, .021),
                           max(0, base+h*f+rand(-.052, .052)*h),
                           v+np.sign((back+z)*.5-v)*inset+rand(-.023, .023)) for u, v in outline])
        c = pick(palette)
        for j, (lo, hi) in enumerate(zip(rings, rings[1:])):
            for k in range(8):
                exposed = mineral and j == 1 and k in (2, 3, 4) and i%4 != 2
                tint = pick(mineral) if exposed else c
                light = (.81, .87, .96, 1.16)[j]*rand(.87, 1.14)
                face([lo[k-1], lo[k], hi[k], hi[k-1]], tint, light)
        face(rings[-1], c, 1.12)
        if mineral and i%4 != 2:
            for j in range(4):
                size = rand(.045, .081)
                rubble(rand(a+r, b-r), base+h*(seam-.012), z+.014, size, size*1.72, pick(mineral))
        for j in range(3):
            rubble(rand(a+r, b-r), base+h*.90, rand(back+r, z-r), rand(.043, .092), rand(.057, .123), pick(palette))


def cart_axle(x, y, z, rolling):
    rod((x-.3, y, z), (x+.3, y, z), .035, iron, 6)
    for sign in (-1, 1):
        with moving("wheel" if rolling else None):
            wheel_rim(x+.242*sign, y+.001, z, .143, True, .091, 7)
        box(x+sign*.169, y-.017, z, .044, .043, .573, char)


def wagon(x, z, cargo, ruin, *, on_rails=False):
    # Motion belongs to the track, not the cargo. Wheel tags take priority over the body.
    rolling = on_rails and not ruin
    lift = .104 if rolling else 0
    with moving("cart" if rolling else None):
        cart_axle(x, .174+lift, z, rolling)
        crate(x, z, .398, .496, cargo, y=.19+lift, ruin=ruin)


def rock_face(kind, ledges):
    """Each ledge uses its own profile, with a continuous mineral palette across the cut."""
    for x0, x1, rear, front, base, height, palette, count, phase in ledges:
        cliff(x0, x1, rear, front, base, height, palette, count, minerals[kind], phase)


def ore_portal(ruin):
    # A recessed black portal, with successive sets of pit props visible inside.
    rock_face("ore", (
        (-1.391, -.41, -.914, -.25, 0, .865, granite, 4, 0),
        (.41, 1.40, -.908, -.071, 0, .851, granite, 4, 0),
        (-.872, .984, -.91, -.32, .783, .386, granite, 6, 0),
    ))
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


def ore_track(ruin):
    for j in range(12):
        box(0, .057, -.667+.141*j, .573, .039, .074, post)
    for side in (-1, 1):
        box(.242*side, .093, .107, .026, .035, 1.672, "969496")
        if ruin:
            beam((side*.242, .109, -.12), (.733+side*.21, .109, .427), .029, iron)
            box(.733+side*.21, .094, .621, .026, .035, .421, iron)
    if ruin:
        for i in range(5):
            beam((-.405, .156+i*.105, -.068), (.437, .23+i*.11, -.033), .067, post)
        wagon(.747, .516, "ore", True)
    else:
        wagon(0, .535, "ore", False, on_rails=True)
        cords((-.32, .785, -.058), (-.32, .658, -.058))
        for h in (.511, .642):
            box(-.32, h, -.058, .123, .024, .128, iron)
        with moving("wick"):
            box(-.32, .535, -.058, .091, .111, .093, "ffba57")
        air("lantern", -.32, .61, .027)
        for s in (-1, 1):
            air("dust", .242*s, .159, .584, 4, .11*s)


def ore_workshop(ruin, faction=None):
    wall(1.304, -.064, .911, 4, True, ruin=ruin)
    wall(-1.324, -.083, .931, 2, True, ruin=ruin)
    for i in (-1, 1):
        box(-.921+i*.307, 0, .393, .064, .566, .071, timber)
    table(-.941, .193, .658, .445)
    for i in range(5):
        a = -1.215+i*.125
        box(a, .29, -.081, .119, .34, .031, post)
    beam((-.976, .318, .186), (-.736, .329, .377), .024, plank)
    box(-.744, .319, .384, .112, .039, .048, iron)
    side_roof(-.923, .082, .857, .776, .539, .213, slate, ruin, faction)
    barrel(-.809, .694)


def ore_stock(ruin):
    load(1.016, .144, .018, .525, .379, rust, 15, .115)
    load(1.024, .152, .74, .419, .354, rust, 12, .102)
    load(-.243, 1.15, -.514, .789, .433, rust, 17, .096)
    if ruin:
        load(.717, .294, .499, .344, .452, rust, 10, .053)


HEADFRAME = (-.692, -.239)


def headframe(ruin):
    # Four splayed legs, diagonal bracing, a crowned sheave and a cable to the winding house.
    x, z = HEADFRAME
    box(x, .031, z, 1.05, .067, 1.035, "201b19")
    for s in (-1, 1):
        for t in (-1, 1):
            a, b = x+s*.493, z+t*.431
            box(a, .013, b, .221, .117, .214, rock, .04)
            box(a, .13, b, .19, .12, .176, "ad9f89", .029)
            beam((a, .204, b), (x+s*.255, 1.253, z+t*.229), .105, timber)
            if t < 0 or ruin:
                beam((a, .247, b), (x-s*.279, .955, z+t*.294), .064, plank)
            beam((a, .263, b), (x+s*.29, .987, z-t*.293), .056, post)
        box(x, .947, z+s*.286, .744, .082, .094, timber)
        box(x+s*.291, .966, z, .082, .076, .681, post)
        wall(x-.512, z+s*.49, 1.023, 2, ruin=ruin)
        wall(x+s*.521, z-.476, .961, 2, True, ruin=ruin)
    roof(x, z, .974, .81, 1.251, .282, slate, ruin)


def hoist(ruin):
    x, z = HEADFRAME
    if not ruin:
        with moving("pulley"):
            wheel_rim(x, .989, z+.457, .244, False, .121, 8)
        rod((x, .989, z-.274), (x, .989, z+.556), .044, iron)
        with moving("winding"):
            cords((x+.12, 1.203, z+.457), (.813, .55, .136), .019)
        # A bridle runs through the open front of the headframe.
        with moving("cable"):
            cords((x-.244, .989, z+.457), (x-.19, .681, .012), .016)
        u = x-.19
        with moving("bucket"):
            strip((u, .338, .012), (u, .534, .012), plank, [(0, .114), (1, .147)], 10)
            for h, r in ((.365, .126), (.502, .15)):
                rod((u, h, .012), (u, h+.026, .012), r, iron, 10)
            for s in (-1, 1):
                cords((u, .681, .012), (u+s*.145, .518, .012))
            load(u, .534, .012, .202, .211, gilt, 9, .049)
    else:
        with moving("loose", .986):
            cords((x, .986, .04), (x+.076, .397, .07), .018)


def winding_house(ruin):
    trestle(.813, -.437, .883, .624, .737, .246, roof_oak, ruin)
    for s in (-1, 1):
        box(.813+s*.31, .035, .028, .083, .45, .123, post)
        beam((.813+s*.31, .452, .028), (.813+s*.431, .641, -.163), .062, timber)
    with moving("drum" if not ruin else None):
        rod((.406, .421, .028), (1.284, .421, .028), .114, iron, 12)
        for i in range(11):
            a = .593+.042*i
            rod((a, .421, .028), (a+.039, .421, .028), .174, heart, 10)
        for a in (.536, 1.033):
            rod((a, .421, .028), (a+.056, .421, .028), .21, post, 12)
        if not ruin:
            for j in range(3):
                angle = tau*j/3
                rod((.564, .421+.17*cos(angle), .028+.17*sin(angle)),
                    (1.038, .421+.17*cos(angle), .028+.17*sin(angle)), .019, brass, 6)


def gold_stock(ruin):
    table(-.226, .651, .807, .465)
    if not ruin:
        for a in (-.406, -.055):
            strip((a, .303, .643), (a, .387, .643), iron, [(0, .108), (1, .16), (.99, .128), (.6, .11)], 12)
            load(a, .362, .643, .232, .219, gilt, 12, .042)
    for i in range(2):
        crate(.532+i*.535, .542+.074*i, .453, .52, "gold", ruin=ruin)
    barrel(-.911, .532, .143)
    # Planking frames the pit without filling the shaft.
    for i in range(6):
        box(.137, .035, -.711+i*.144, .443, .082, .136, post)
    wall(.367, -.833, .931, 3, ruin=ruin)
    wall(-1.392, .842, .689, 2, ruin=ruin)
    if ruin:
        # The split box has spilled nuggets through the rotten planks.
        load(.756, .162, .717, .717, .392, gilt, 18, .055)
    else:
        for x in (.524, 1.056):
            load(x, .32, .575, .343, .398, gilt, 12, .074)


def shards(x, y, z, size, dead=False):
    for i in range(7):
        a = i*tau/7
        r = size*.38
        p = x+r*cos(a), y, z+r*sin(a)
        q = x+2.03*r*cos(a), y+rand(.66, 1.78)*size, z+1.57*r*sin(a)
        strip(p, q, pick(dark_shards if dead else ruby),
              [(0, .208*size), (.72, .259*size), (1, .023*size)], 5, a)


# The ten lodes share the fractured bedding, surface sampling and mineral habits of
# the natural outcrops. Keep their unlit host rock distinct from the product shaders.
host = {
    "ore": ("6e625d", "544948", "735748", "584e4d", "726f6d"),
    "gold": ("474346", "635f5c", "524e46", "7f7061"),
    "mercury": ("875440", "78594e", "9c7461", "67423c", "5a4741"),
    "crystal": ("544e58", "484550", "6e6369", "777176"),
    "sulfur": ("726656", "7a6a4e", "635e51", "958672"),
}


def lode(kind, working=False, ruin=False):
    """Folded ridge with a scooped working face. The southern centre stays open."""
    from mineral_parts import prism, slab, surface
    from obstacle_parts import Patch, paint

    patch = Patch(dict(model=kind, planning=54000, intake=10000, bottom=0, family="outcrop"))
    tones = host[kind]
    # The crest follows a different geological fault at each deposit. Leave the
    # right bank clear for the kiln or the hoist as soon as the mine is opened.
    crest = dict(gold=-.31, crystal=-.64, ore=.52, sulfur=-.73, mercury=.21)[kind]
    end = .17 if working else 1.07
    for i in range(6):
        x = -1.08+i*(end+1.08)/5
        z = rand(-.59, -.41)
        high = .57+.52*max(0, 1-abs(x-crest)*.97)+rand(-.16, .12)
        slab(patch, [x, 0, z], (rand(.31, .49), high, rand(.32, .51)),
             paint(pick(tones)), n=11, slope=rand(-.25, .17), lean=rand(-.24, .21))
    # Exposed toes and fractured wedges, in staggered fans rather than terraces.
    for i in range(9 if working else 17):
        x = rand(-1.22, end)
        z = rand(-.26, .29 if working else .57)
        w = rand(.16, .42)
        h = (.44-.37*z)*rand(.57, 1.25)
        slab(patch, [x, 0, z], (w, h, w*rand(.61, 1.24)), paint(pick(tones)),
             n=8, slope=rand(-.31, .23), moss=.12 if kind != "sulfur" else 0)
    # Anchor every growth to the actual facets of the new slope.
    hit = surface(patch)
    points = np.array(patch.points)
    for indices in patch.faces["bedded"]:
        tri = points[list(indices)]
        vertices = tri[:, :3].copy()
        vertices[:, 0] = np.clip(vertices[:, 0], -1.43, 1.43)
        vertices[:, 1] = np.maximum(0, vertices[:, 1])
        vertices[:, 2] = np.clip(vertices[:, 2], -.925, .88)
        faces.append((vertices, (tri[:, 3:6].mean(0)/255)**2.2, rock))

    pockets = [(-.98, -.42), (-.58, -.12), (-.23, .08), (-1.09, .16)]
    if not working:
        pockets += [(.41, -.41), (.75, -.15), (.95, .29), (.55, .46), (-.77, .44)]
    for cx, cz in pockets:
        scale = rand(.72, 1.26)
        count = (6 if kind == "crystal" else 11) + rng.randrange(-2, 3)
        for k in range(count):
            a = rand(-.22, .22)
            x, z = cx+a, cz+a*.5+rand(-.107, .107)
            contact = hit(np.array([x, 0, z]))
            if contact is None:
                continue
            root, normal = contact
            size = scale*rand(.055, .119)
            if kind == "crystal":
                axis = unit(normal*.41+[rand(-.72, .62), .84, rand(-.25, .69)])
                size = min(size, .095 if root[1] > .94 else .146)
                prism(patch, root, axis, size*rand(1.89, 3.18), size*.54,
                      paint(pick(dark_shards if ruin else ruby)), chipped=k%4 == 2)
            else:
                finish = pick(minerals[kind]) if k%4 else pick(tones)
                rubble(x, max(.012, root[1]-.041), z, size, size*rand(.62, 1.57), finish, rand(.45, .96))
    if kind == "crystal":
        points = np.array(patch.points)
        for indices in patch.faces.get("crystal", []):
            tri = points[list(indices)]
            faces.append((tri[:, :3], (tri[:, 3:6].mean(0)/255)**2.2, ruby[0]))

    # Fallen fragments concentrate in the runnels beside the working area.
    for j in range(3 if working else 7):
        x = rand(-1.13, -.42) if working else pick([-1, 1])*rand(.42, 1.09)
        z = rand(.24, .4 if working else .69)
        for i in range(9):
            r = rand(.04, .119)
            rubble(x+rand(-.19, .19), .024, z+rand(-.134, .134), r, r*rand(.74, 1.56),
                   pick(tones if i%3 else minerals[kind]), rand(.53, .87))


def crystal_face(ruin):
    lode("crystal", working=True, ruin=ruin)


def derrick(ruin):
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
        with moving("boom"):
            beam((1.121, 1.199, .06), tip, .084, timber)
            beam((x, .66, z), (.16, 1.348, .358), .066, plank)
            rod((-.119, 1.39, .404), (-.119, 1.39, .532), .068, iron)
            cords(tip, (1.097, 1.344, .03))
        with moving("sling"):
            cords(tip, (-.114, .893, .461), .016)
        with moving("basket"):
            for t in (-1, 1):
                cords((-.114, .893, .461), (-.114+t*.17, .664, .461))
            crate(-.114, .461, .324, .303, "crystal", y=.459)
    else:
        beam((x, .706, z), (.637, .791, .248), .067, post)
        with moving("loose", .79):
            cords((.637, .79, .248), (.609, .221, .253), .017)


def crystal_stock(ruin):
    table(-.852, .761, .729, .335)
    if not ruin:
        shards(-1.031, .302, .72, .192)
        shards(-.735, .302, .796, .106)
        load(-.812, .311, .656, .233, .107, dark_shards, 6, .055)
        crate(.609, .636, .416, .394, "crystal")
    barrel(1.142, .643)
    wall(1.282, -.335, .98, 2, True, ruin=ruin)


def arch(x, y, z, r, count, palette, thickness):
    # Radial voussoirs around the curved openings.
    for i in range(count):
        a = tau*.5*i/count
        b = tau*.5*(i+.98)/count
        beam((x+r*cos(a), y+r*sin(a), z), (x+r*cos(b), y+r*sin(b), z), thickness, pick(palette), 1.33)


def flask(x, y, z, r, working=True):
    # The silver bulb, clear glass neck and brass bands of the loose mercury pickup.
    with moving("liquid" if working else None, y+.9*r):
        strip((x, y, z), (x, y+1.85*r, z), silver,
          [(0, .48*r), (.25, .87*r), (.51, r), (.81, .748*r), (1, .301*r)], 10)
    strip((x, y+.88*r, z), (x, y+2.28*r, z), "cde9f4",
          [(0, 1.03*r), (.38, .92*r), (.75, .337*r), (1, .36*r)], 10)
    for h, width in ((.89, 1.037), (1.93, .401)):
        rod((x, y+h*r, z), (x, y+(h+.108)*r, z), width*r, "c18239", 10)
    rod((x, y+2.16*r, z), (x, y+2.43*r, z), .294*r, log_tints[2], 7)


def mercury_hall(ruin):
    # Limewashed stone hall with quoined corners and a lower battery of brick retorts.
    box(-.281, .012, -.365, 1.947, 1.013, .926, "f2e3c9" if not ruin else "aca18d")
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


def mercury_workbench(ruin):
    roof(-1.03, .41, .736, .571, .488, .162, roof_oak, ruin, lean=True)
    table(-1.038, .558, .707, .438)
    if not ruin:
        for j in range(3):
            flask(-1.263+j*.218, .301, .753, .103)
        flask(-.43, .074, .739, .207)
    else:
        flask(-1.118, .302, .735, .105, working=False)
        load(-.782, .081, .818, .665, .253, (silver, "596273"), 9, .062)


def mercury_kiln(ruin):
    # Brick chimney, projecting courses and a dark open flue.
    for j in range(15 if not ruin else 9):
        w = (.384-.009*j)+(.077 if j in (5, 12, 14) else 0)
        box(1.111, .102*j, -.467, w, .102, w, pick(brick))
    if not ruin:
        box(1.111, 1.53, -.467, .211, .007, .208, coal)
        air("smoke", 1.111, 1.54, -.467, 11)
    wall(.045, .78, 1.262, 2, base=.015, ruin=ruin)
    box(.724, .158, .354, 1.247, .388, .769, pick(brick))
    for j in range(12):
        a = tau*.5*j/12
        b = tau*.5*(j+1)/12
        for k in range(8):
            if ruin and j > 4 and k < 4:
                continue
            x = .092+k*.158
            # A continuous barrel vault with an exposed rim at each end.
            def corner(u, angle, r):
                return x+u, .517+(.284+r)*sin(angle), .362+(.425+r)*cos(angle)
            c = pick(tile)
            face([corner(0, a, 0), corner(.158, a, 0), corner(.158, b, 0), corner(0, b, 0)], c)
            face([corner(0, a, .002), corner(.158, a, .002), corner(.158, a+.014, .002), corner(0, a+.014, .002)], c, .43)
            face([corner(0, a, .002), corner(.008, a, .002), corner(.008, b, .002), corner(0, b, .002)], c, .55)
            if k in (0, 7):
                edge = 0 if not k else .158
                panel = [corner(edge, a, 0), corner(edge, b, 0), corner(edge, b, -.046), corner(edge, a, -.046)]
                face(panel if k else panel[::-1], c, .78)
    for i in range(4):
        x = .258+i*.298
        with moving("ember" if not ruin else None, i*.25):
            box(x, .231, .743, .203, .216, .034, coal)
        if not ruin:
            air("fire", x, .414, .844, offset=i*.25)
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
        air("fire", x, .185, z+.578, offset=1)
        air("spark", x, .128, z+.57, 6)
        air("heat", x, .417, z+.59)
        with moving("ember"):
            load(x, .054, z+.449, .248, .165, ("ff8027", "fc4b17", "c23312"), 11, .041)


def sulfur_face(ruin):
    lode("sulfur", working=True, ruin=ruin)


def sulfur_kiln(ruin):
    kiln(.803, -.177, ruin)


def sulfur_stock(ruin):
    wagon(-.776, .604, "sulfur", ruin)
    for i in range(2):
        x, z = .336+i*.374, .738-.153*i
        strip((x, .033, z), (x, .306, z), plank, [(0, .113), (.85, .154), (1, .142)], 11)
        for j in range(4):
            y = .085+j*.059
            rod((x, y, z), (x, y+.018, z), .131+j*.007, post, 10)
        if not ruin:
            load(x, .287, z, .244, .239, ochre, 11, .061)
    wall(1.316, .063, .828, 3, True, ruin=ruin)
    wall(.928, .84, .445, 2, ruin=ruin)


def log_lot(x, z, count, length, radius, yaw):
    """Fresh cuts, dark checks and ragged bark. Exposed ends stagger across the stack."""
    for row in range(count):
        for i in range(count-row):
            span = (2*i-count+row+1)*radius
            y = .043+radius*(1+row*1.72)
            r = radius*rand(.84, 1.018)
            tilt = yaw+rand(-.05, .05)
            axis = np.array([sin(tilt), rand(-.021, .021), cos(tilt)])
            centre = np.array([x+span*cos(yaw), y, z-span*sin(yaw)])
            a, b = centre-axis*length*rand(.39, .51), centre+axis*length*rand(.35, .57)
            side = unit(np.cross([0, 1, 0], axis))
            up = unit(np.cross(axis, side))
            strip(a, b, pick((log_tints[0], log_tints[3], log_tints[4])),
                  [(0, r*.94), (.48, r), (1, r*.97)], 10, rand(0, tau), .035)
            grain = rand(.56, .96)
            for k, scale in enumerate((.875, .657, .56, .31)):
                ring = [b+axis*(.009+.002*k)+r*scale*(side*cos(t*tau/10)+up*sin(t*tau/10))
                        for t in range(10)]
                face(ring, log_tints[1], grain*(1 if k%2 == 0 else .75))
            t = rand(0, tau)
            edge = b+axis*.018+r*.86*(side*cos(t)+up*sin(t))
            face([edge, edge+r*.11*(up*cos(t)-side*sin(t)), b+axis*.018], char)
            if i in (0, count-row-1):
                for angle in (.83, 1.73, 2.4):
                    off = r*.95*(up*sin(angle)+side*cos(angle))
                    rod(a+off, b+off, .082*r, pick((timber, char)), 4)


def deposit(kind):
    if kind != "lumber":
        lode(kind)
        return
    log_lot(-.68, -.196, 6, 1.241, .123, -.127)
    log_lot(.73, -.31, 5, 1.029, .122, .16)
    log_lot(.83, .568, 4, .447, .112, -.27)
    # Waney slabs and dunnage, shifted by hand. Keep the centre of the apron low.
    for i in range(5):
        a = -.682+rand(-.078, .094)
        for j in range(2 if i < 4 else 1):
            box(a, .044+i*.067, .578+j*.169+rand(-.048, .038), rand(.91, 1.27),
                .053, .161, pick((plank, log_tints[2], heart)))
    for s in (-1, 1):
        for x, z in [(-.68, -.12), (.73, -.26)]:
            beam((x+s*.61, .03, z), (x+s*.694, rand(.51, .77), z+.057), .071, post)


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
        if c not in moss and c not in product:
            tint[:] = .48*tint+.19*tint.mean()


# Parts share one origin, one seeded stream and one final occlusion bake. Keep construction
# order stable: the same recipe builds a working yard and its damaged counterpart.
WORKS = {
    "lumber": (saw_shed, saw_bench, timber_rack, log_ramp, timber_stock),
    "ore": (ore_portal, ore_track, ore_workshop, ore_stock),
    "gold": (headframe, hoist, winding_house, gold_stock),
    "crystal": (crystal_face, derrick, crystal_stock),
    "mercury": (mercury_hall, mercury_workbench, mercury_kiln),
    "sulfur": (sulfur_face, sulfur_kiln, sulfur_stock),
}


def district_roof(faction, ruined, gallery):
    import industrial_parts
    part = industrial_parts.canopy(faction, ruined, gallery)
    offset = np.array([0., 0., 0.]) if gallery else np.array([.104, 0., -.353])
    for triangle in part.faces:
        corners = [part.vertices[i] for i in triangle]
        points = np.array([v[0] for v in corners])+offset
        tint = np.mean([v[3] for v in corners], axis=0)
        finish = timber if tint[0] > tint[2]*2 else rock
        faces.append((points, tint, finish))


def mine(kind, stage, faction=None):
    if stage not in ("active", "abandoned", "deposit"):
        raise ValueError(f"Unknown mine state: {stage}")
    rng.seed(kind)
    ruined = stage == "abandoned"
    yard(kind, ruined)
    if stage == "deposit":
        deposit(kind)
    else:
        for part in WORKS[kind]:
            if faction and part in (saw_shed, saw_bench, ore_workshop):
                part(ruined, faction)
            else:
                part(ruined)
            if faction and part is ore_portal:
                district_roof(faction, ruined, True)
        if ruined:
            wreck()
            if kind != "lumber":
                x = dict(ore=.41, gold=-.71, crystal=-.48, mercury=-.24, sulfur=-.35)[kind]
                for i in range(4):
                    with moving("stone", i/4):
                        rubble(x+.094*i, .088, .59+.042*i, .046, .078, pick(granite))
    if kind == "sulfur":
        if stage == "deposit":
            vents = [(-.73, .68, -.31), (.54, .42, .12)]
        else:
            vents = [(-.67, .67, -.38), (-.21, .34, .09)]
        for i, vent in enumerate(vents):
            air("vapor" if stage == "active" else "trace", *vent, count=6, offset=i)


def obelisk():
    rng.seed("wayfinding")
    # Broken fan of ashlar steps. Keep the entire southern half low for the old walk-on approach.
    z0 = -.49
    masonry = ("7b786e", "969087", "777078", "a0917a")
    for j in range(3):
        radius = .401-j*.064
        for i in range(12):
            t = (i+j*.5)*tau/12
            def pos(a):
                return radius*cos(a), .047+j*.091, z0+radius*sin(a)
            beam(pos(t-.258), pos(t+.258), rand(.084, .103), rng.choice(masonry), 1.53)
    rod((0, .01, z0), (0, .265, z0), .258, shale, 12)
    for i in range(6):
        cut = rand(-.158, .124)
        for left, right in ((-.28, cut), (cut, .28)):
            box((left+right)*.5, 0, .061+i*.157, right-left, rand(.044, .073), .161,
                rng.choice(masonry), .026)
    for i in range(20):
        t = i*tau/20
        x, z = .406*cos(t), z0+.389*sin(t)
        if z < -.156:
            rubble(x, 0, z, rand(.055, .074), rand(.103, .226), rng.choice(masonry))
            stone(x*.94, .082, z, .053, .067, rng.choice(("616137", "514f32")), n=5)
    for s in (-1, 1):
        for j in range(7):
            rubble(rand(.271, .345)*s, 0, .046+j*.136, rand(.035, .083), rand(.042, .088),
                   rng.choice(("5c623c", "666444", "6e685a")))

    # Chamfers on the taper catch narrow highlights along the dark shaft.
    def ring(y, r):
        w = r*.78
        return [(x, y, z0+z) for x, z in
                ((w,r),(r,w),(r,-w),(w,-r),(-w,-r),(-r,-w),(-r,w),(-w,r))]
    def course(lo, hi, base, top, tint):
        a, b = ring(lo, base), ring(hi, top)
        for j in range(8):
            face([a[j-1], a[j], b[j], b[j-1]], tint, rand(.89, 1.08))
        face(b, tint, 1.15)
        face(a[::-1], tint, .72)
    course(.257, .323, .264, .25, "817970")
    course(.321, .397, .242, .209, "46454b")
    course(.393, .443, .225, .217, brass)
    course(.442, 1.697, .20, .128, "444452")
    course(1.69, 1.747, .138, .151, brass)
    course(1.744, 1.812, .16, .139, "43695f")
    course(1.81, 2.062, .144, .003, brass)

    # An eight-point compass rose in aged brass around a turquoise sight.
    for i in range(4):
        t = i*tau/4
        def at(u, y, depth=0):
            r = .20-(y-.442)*(.072/1.255)+depth
            return r*cos(t)+u*sin(t), y, z0+r*sin(t)-u*cos(t)
        for s in (-1, 1):
            beam(at(.145*s, .444), at(.091*s, 1.697), .018, brass)
            for y, h in ((.484, .372), (1.176, .465)):
                beam(at(0, y), at(.065*s, y+h*.35), .021, brass)
                beam(at(.065*s, y+h*.35), at(0, y+h), .018, brass)
        for j in range(8):
            a = tau*j/8
            def tip(r, offset=0):
                return at(r*cos(a+offset), 1.018+1.23*r*sin(a+offset), .008)
            face([tip(.048, -.38), tip(.125 if j%2==0 else .085), tip(.048, .38)], brass)
        rod(at(0, 1.018), at(0, 1.018, .027), .061, brass, 8)
        strip(at(0, 1.018, .026), at(0, 1.018, .062), "58a398", [(0, .045), (1, .012)], 6)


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


def export(folder, name, faction=None):
    # Split the corners where the normal or the planar UV projection changes.
    triangles, colors, finishes, tags = [], [], [], []
    for index, (poly, tint, finish) in enumerate(faces):
        for i in range(1, len(poly)-1):
            triangles.append((poly[0], poly[i], poly[i+1]))
            colors.append(tint)
            tags.append(motion.get(index, (0, 0)))
            finishes.append(finish if finish in saw_parts else product.get(finish, "Timber" if finish in woods else
                                         "Alloy" if finish in {iron, brass, "d9f6ff", ore["gold"], "939897"} else "Weathered"))
    p = np.array(triangles)
    ns = np.cross(p[:, 1]-p[:, 0], p[:, 2]-p[:, 0])
    valid = np.linalg.norm(ns, axis=1) > 1e-8
    ns, p, colors, finishes = ns[valid], p[valid], np.array(colors)[valid], np.array(finishes)[valid]
    # Reproduce the renderer's centring and reject invalid geometry before writing it.
    span = np.ptp(p, axis=(0, 1))
    monument = name == "object_obelisk"
    if not monument:
        span[1] = p[:, :, 1].max()  # height above the work floor, excluding the buried footing
    if np.any(span > ([1, 2.1, 2] if monument else [3, 1.6, 2])):
        raise ValueError(f"{name}: footprint exceeded {span}")
    mid = p.min(axis=(0, 1)) + span / 2
    centre = p[np.abs(p[:, :, 0] - mid[0]) < .5]
    if monument and centre[centre[:, 2] > mid[2], 1].max(initial=0) > .15:
        raise ValueError(f"{name}: entrance obstructed")
    if (monument and len(p) > 6000) or (not monument and not 4000 <= len(p) <= 10000):
        raise ValueError(f"{name}: triangle budget exceeded ({len(p)})")
    ns /= np.linalg.norm(ns, axis=1, keepdims=True)
    # Product in shadow still needs to read against the dark cut and the shed.
    if not name.endswith("_gold"):
        colors[finishes == "metal"] *= 1.36
    if name.endswith("_ore"):
        colors[finishes == "matte"] *= 1.48
    colors *= (.81 + .19*ns[:, 1, None])
    colors = colors[:, None, :] * np.clip(.63+2*p[:, :, 1, None], .52, 1.15)
    axis = np.argmax(abs(ns), axis=1)
    uv = np.take_along_axis(p, ((axis[:, None, None]+np.array([1, 2])) % 3), 2)
    uv *= 1.6
    pictures = ["stone", "normal", "orm"]
    if monument:
        object_finishes.quadrant_uv(p, ns, finishes, uv, object_finishes.MASONRY)
        colors *= occlusion(p, ns)
        colors[finishes == "Alloy"] *= [.68, .68, .74]
    else:
        # Keep pickup highlights readable in recessed yards. Only the structure receives full contact shading.
        structure = np.isin(finishes, ("Weathered", "Timber", "Alloy"))
        shade = occlusion(p, ns)
        colors *= np.where(structure[:, None, None], shade, np.maximum(shade, 1.03))
        crystal_mask = finishes == "b70e31"
        colors[crystal_mask] *= np.clip(.55 + ns[crystal_mask, 0]*.32 + ns[crystal_mask, 1]*.42, .16, 1)[:, None, None]
        wood_mask = (finishes == "Timber") | (finishes == "timber")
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
            colors[finishes == "timber"] *= 1.52
        object_finishes.deposit_uv(name, p, ns, finishes, uv)
        if name.startswith("object_deposit_") or name.endswith(("_sulfur", "_crystal")):
            # Soaked lower courses and ochre runoff in the crevices. Preserve the
            # individual product shaders, keeping their best highlights on the crests.
            x, y, z = np.moveaxis(p, 2, 0)
            damp = np.clip(1-3.1*y+.15*np.sin(9*x+2*z), 0, 1)
            stain = .89+.113*np.sin(18*x+7*z+4*y)*np.sin(9*z-7*y)-.29*damp
            colors[structure] *= stain[structure, :, None]
            colors[finishes == "Timber"] *= [.63, .59, .54]
            colors[finishes == "timber"] *= [.42, .47, .51]
            colors[finishes == "b70e31"] *= [.48, .43, .52]
            colors[finishes == "matte"] *= [.71, .66, .53]
            colors[finishes == "metal"] *= .72
            if name.endswith("_sulfur"):
                colors[finishes == "Weathered"] *= [.67, .69, .74]
        if faction:
            # Dust in saw cuts and dark runoff below the working floor. Keep the
            # product, moving parts and particle channels independent of the finish.
            x, y, z = np.moveaxis(p[structure], 2, 0)
            streaks = np.sin(21*x+14*z+np.sin(8*z))*np.cos(8*y+5*x)
            value = colors[structure] @ [.213, .715, .072]
            weathered = .67*colors[structure]+.33*value[:, :, None]
            age = .71 if "_abandoned_" in name else .89
            weathered *= (age+.13*streaks-.213*np.clip(1-y*4, 0, 1))[:, :, None]
            colors[structure] = weathered
            # Cut ends remain lighter than the bark. Reduce yellow clipping on the
            # sunlit planks without changing their stock material or placement.
            lumber = finishes == "timber"
            boards = colors[lumber]
            colors[lumber] = (.72*boards+.28*boards.mean(axis=2, keepdims=True))*[.49, .46, .42]
    stem = name+"_"+faction if faction else name
    doc = dict(asset={"version": "2.0", "generator": "Eternal Wars mine-models"}, nodes=[dict(mesh=0, name=stem)],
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

    # The shader reads U=0 for the sash, U=1 for steel and the landing point
    # (negative X, Z) for each double-sided shaving. Keep both faces together.
    if name == "object_mine_lumber":
        uv[np.isin(finishes, (sash, band))] = 0
        uv[np.isin(finishes, (blade, bevel))] = 1
        chips = finishes == shaving
        uv[chips] = p[chips].mean(axis=1)[:, None, [0, 2]]
        finishes[np.isin(finishes, list(saw_parts))] = "MillSaw"

    tags = np.asarray(tags, dtype=float)[valid]
    if not monument and not name.endswith("_lumber"):
        mineral = np.isin(finishes, ("metal", "b70e31"))
        tags[mineral & (tags[:, 0] == 0), 0] = parts["stock"]
        air_mask = tags[:, 0] >= parts["dust"]
        finishes = finishes.astype("U12")
        finishes[(tags[:, 0] > 0) & ~mineral & ~air_mask] = "MineMotion"
        finishes[air_mask] = "MineAir"
        finishes[tags[:, 0] == parts["heat"]] = "MineHeat"
        # Two triangles per marker, in face() winding order.
        uv[air_mask] = np.tile([[[0, 0], [1, 0], [1, 1]], [[0, 0], [1, 1], [0, 1]]],
                               (air_mask.sum()//2, 1, 1))

    for slot in ("Weathered", "Alloy", "Timber", "MillSaw", "metal", "matte", "timber", "glass", "b70e31",
                 "MineMotion", "MineAir", "MineHeat"):
        mask = finishes == slot
        if not mask.any():
            continue
        coords = p[mask].reshape(-1, 3)
        normal = np.repeat(ns[mask], 3, 0)
        rgba = np.column_stack([np.clip(colors[mask].reshape(-1, 3)*255, 0, 255), np.full(len(coords), 255)])
        values = np.column_stack([coords, normal, uv[mask].reshape(-1, 2), rgba])
        if tags[mask].any():
            values = np.column_stack([values, np.repeat(tags[mask], 3, 0)])
        v, ind = np.unique(values.round(6), axis=0, return_inverse=True)
        if len(v) > 65535:
            raise ValueError(f'{name}: exceeds 16-bit index range')
        attrs = dict(POSITION=attr(v[:, :3], "VEC3"), NORMAL=attr(v[:, 3:6], "VEC3"),
                     TEXCOORD_0=attr(v[:, 6:8], "VEC2"), COLOR_0=attr(v[:, 8:12], "VEC4", 5121))
        if v.shape[1] > 12:
            attrs["TEXCOORD_1"] = attr(v[:, 12:14], "VEC2")
        prim = dict(attributes=attrs, indices=attr(ind.ravel(), "SCALAR", 5123), material=len(doc["materials"]))
        doc["meshes"][0]["primitives"].append(prim)
        if slot in ("MineAir", "MineHeat"):
            doc["materials"].append(dict(name=slot, alphaMode="BLEND",
                                         pbrMetallicRoughness=dict(baseColorFactor=[1, 1, 1, 0])))
            continue
        if slot in ("MillSaw", "MineMotion"):
            doc["materials"].append(dict(name=slot, pbrMetallicRoughness=dict(metallicFactor=.27, roughnessFactor=.46)))
            continue
        if slot not in ("Weathered", "Alloy", "Timber"):
            doc["materials"].append(pickup_material("object_pile_"+name.split("_")[-1], slot))
            continue
        doc["materials"].append(object_finishes.material("mine", slot))
    while len(data) % 4:
        data.append(0)
    doc["buffers"] = [dict(byteLength=len(data))]
    js = json.dumps(doc, separators=(",", ":")).encode()
    js += b" "*(-len(js) % 4)
    content = struct.pack("<I4s", len(js), b"JSON")+js+struct.pack("<I4s", len(data), b"BIN\0")+data
    (folder/(stem+".glb")).write_bytes(struct.pack("<4sII", b"glTF", 2, 12+len(content))+content)
    print(stem, len(p), span.round(2))
    faces.clear()
    motion.clear()


def assemble_districts(folder):
    import industrial_parts
    folder.mkdir(exist_ok=True, parents=True)
    for faction in industrial_parts.FACTIONS:
        for kind in ("ore", "lumber"):
            for stage, prefix in (("active", "mine"), ("abandoned", "mine_abandoned")):
                mine(kind, stage, faction)
                export(folder, f"object_{prefix}_{kind}", faction)


def assemble_mines(folder):
    for kind in ore:
        for stage, prefix in (("active", "mine"), ("abandoned", "mine_abandoned"), ("deposit", "deposit")):
            mine(kind, stage)
            export(folder, f"object_{prefix}_{kind}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--districts", action="store_true", help="Build just the regional ore and sawmill sets")
    args = parser.parse_args()
    folder = args.folder
    if args.districts:
        assemble_districts(folder)
        raise SystemExit(0)
    textures(folder/"textures")
    grain = "object_quarry_grain.png"
    shared = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models/objects/textures"
    if (shared/grain).resolve() != (folder/"textures"/grain).resolve():
        shutil.copyfile(shared/grain, folder/"textures"/grain)
    assemble_mines(folder)
    obelisk()
    export(folder, "object_obelisk")
