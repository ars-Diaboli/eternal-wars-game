"""Build the original mine, deposit and obelisk GLBs. Requires Python 3.11+ and NumPy.

Run python tools/mine-models.py .shots/mines53/objects and inspect the output before copying it
into models/objects. Coordinates are glTF Y-up, +Z front. One unit per tile. The mine occupies 3 by 2
tiles with an adjacent entrance on its southern edge. Lodes fit 150вЂ“170 px at travel zoom and are
capped at 10,000 triangles, below the 54,000вЂ“72,000 quarter-block planning range.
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
        mill_drive(x, True)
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
    mill_drive(x, False)


def mill_drive(x, ruin):
    """The fixed flywheel and bearings sit above the full travel of the sash."""
    for s in (-1, 1):
        a = x+s*.358
        for y in (.212, .931):
            box(a, y, .43, .118, .053, .128, iron)
        beam((a, .289, -.724), (a, .951, .273), .069, char)
        beam((a, 1.07, .435), (x, 1.389, .425), .076, post)
        beam((a, 1.075, .428), (x, 1.259, .428), .051, char)
    box(x, 1.122, .403, .093, .296, .115, timber)
    # A slipped bearing leaves the broken wheel hanging below a snapped shaft.
    cx, y = (x-.148, 1.096) if ruin else (x, 1.261)
    rod((cx, y, .216), (cx, y, .631), .047, iron, 9)
    rod((cx, y, .605), (cx, y, .654), .028, brass, 6)
    def rim(t, r):
        return cx+r*cos(t), y+r*sin(t), .562
    for j in range(12):
        if ruin and j in (2, 3, 4):
            continue
        t = j*tau/12
        beam(rim(t, .168), rim(t+tau/12, .168), .041, iron, 1.67)
        if j%2 == 0:
            beam(rim(t, .024), rim(t, .162), .029, post, 1.36)
        if ruin and j%3:
            continue
        beam(rim(t, .178), rim(t, .212), .035, iron, 1.57)
    for s in (-1, 1):
        beam((cx+s*.12, 1.105, .302), (cx, y, .355), .049, post)
    if ruin:
        # Splintered timbers bridging the empty carriage, blackened at their ends.
        for i in range(5):
            a = x+rand(-.262,.193)
            beam((a, .088, .878), (a+rand(-.087, .133), rand(.262, .447), .289),
                 rand(.041, .067), pick((char, post, timber)), 1.46)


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


def mill_trunk(a, b, r, rotten=False, exposed=False):
    """Debarked patches, tapered split ends and an off-centre heart on the exposed saw cut."""
    a, b = np.array(a), np.array(b)
    axis = unit(b-a)
    side = unit(np.cross([0, 1, 0], axis))
    up = unit(np.cross(axis, side))
    def radial(t):
        return side*cos(t)+up*sin(t)
    bark_tint = pick((log_tints[0], log_tints[3], log_tints[4]))
    strip(a, b, bark_tint, [(0, r*.912), (.49, r), (1, r*.956)], 9, rand(0, tau), .047)
    heartwood = log_tints[2 if rotten else 1]
    core = b+axis*.009
    shift = radial(rand(0, tau))*.146*r
    brightness = rand(.613, .906)
    for k, scale in enumerate((.841, .631, .528, .279)):
        start = core+axis*k*.002+shift*k/3
        ring = [start+r*scale*radial(i*tau/9) for i in range(9)]
        face(ring, heartwood, brightness*(1 if k%2 == 0 else .659))
    for j in range(1+rotten):
        angle = rand(0, tau)
        edge = core+axis*.011+radial(angle)*r*.865
        face([edge, edge+r*.129*radial(angle+tau/4), core+axis*.011+shift], char)
    if exposed:
        for i in range(4):
            t = rand(.139, 2.935)
            q = radial(t)*r
            prev = a+.916*q
            # Ridges taper away into the bark, each strip following the grain.
            mid = (a+b)*.5+q
            tip = b+.956*q
            off = radial(t+tau/4)*r*.147
            for u, v in ((prev, mid), (mid, tip)):
                face([u, u+off, v], log_tints[4], rand(.615, .913))
        t = rand(.641, 1.929)
        root = (a+b)*.5+radial(t)*r*.81
        tip = root+radial(t)*r*.626+axis*.034
        strip(root, tip, log_tints[0], [(0,r*.307),(1,r*.176)], 6)
        rod(tip, tip+radial(t)*.005, r*.146, heartwood, 5)


def runner_board(x, y, z, width, row, faction):
    """Re-cut the top and the two long faces to carry continuous, worn wheel grooves."""
    # Start with the same stock as the rest of the rack. Keep the end grain,
    # underside and random sequence for the moving mill behind it.
    first = len(faces)
    box(x, y, z, width, .059, .156, log_tints[2])
    ends = [f for f in faces[first:] if np.ptp(np.asarray(f[0])[:, 0]) < .001]
    del faces[first:]
    faces.extend(ends)
    u = -.078+.017*sin(6*row+3*z)
    left, right = u-.177, u+.177+.012*cos(row+13*z)
    sections = [(x-width/2, 0), (left-.038, 0), (left, .021), (left+.034, .003),
                (right-.046, .003), (right, .023), (right+.034, 0), (x+width/2, 0)]
    for i, ((a, da), (b, db)) in enumerate(zip(sections, sections[1:])):
        # A fresh edge, dark tracks and a broad sawdust stain between them.
        finish = log_tints[2] if i in (0, 6) else log_tints[4 if i == 3 else 3]
        if i in (0, 6) and (z > .6 or z < .36):
            finish = log_tints[1]
        top, bottom = [], []
        for side in (-1, 1):
            v = z+side*.078
            edge = [(a, y+.059-da, v), (b, y+.059-db, v)]
            base = [(a, y, v), (b, y, v)]
            face((base+edge[::-1])[::side], finish, .82)
            top.extend(edge[::side])
            bottom.extend(base[::-side])
        face(top, finish, .71 if faction == "sylvan" else .89)
        face(bottom, post)


def timber_rack(ruin, faction=None):
    """Stickered plank courses, leaving narrow shadow gaps and a few live edges."""
    worn = not ruin and faction in (None, "academy", "stronghold", "inferno", "necropolis", "swamp-bestiary")
    for s in (-1, 1):
        a = -.071+s*.346
        # Put the upright behind the board ends and cantilever the shelves.
        for z in (.042, .179):
            box(a, .048, z, .054, .711, .058, post)
        beam((a, .079, .543), (a, .119, .178), .043, char)
        box(a, .659, .179, .067, .055, .074, iron)
    for j in range(3):
        h = .149+j*.216
        for s in (-1, 1):
            box(-.071+s*.348, h-.046, .399, .06, .052, .763, timber)
        if ruin and j:
            continue
        for k in range(2):
            for i in range(3):
                x = -.078+rand(-.019, .019)
                z = .308+i*.171+rand(-.008, .008)
                w = rand(.732,.796)
                y = h+k*.059
                if worn:
                    x += .038*sin(8*j+5*i+2*k)
                    w += .043*cos(i+4*j+2*k)
                    box(x, y, z, w, .059, .156, log_tints[2] if j or faction != "swamp-bestiary" else log_tints[3])
                    if k:
                        # Short chatter marks, cut by the saw across the fibres.
                        for end in (-1, 1):
                            u = x+end*(w*.5-.038-.019*sin(j+2*i))
                            face([(u, y+.06, z-.075), (u+.015, y+.06, z+.062),
                                  (u+.034, y+.06, z-.075)], char)
                elif not ruin and k:
                    runner_board(x, y, z, w, j, faction)
                else:
                    box(x, y, z, w, .059, .156, log_tints[2 if ruin or (j+i)%3 == 0 else 1])
                if i == 2:
                    # Wane and a dark split close to one end.
                    beam((x-w*.49,y+.011,z+.079), (x+w*.383,y+.022,z+.078), .017, log_tints[3])
                    face([(x+w*.501,y+.031,z+.081), (x+w*.501,y+.046,z+.081),
                          (x+w*.216,y+.021,z+.081)], char)
    if ruin:
        beam((-.48, .76, .542), (.28, .162, .604), .093, timber)
        beam((-.458, .22, .553), (.308, .686, .56), .08, post)
        for i in range(7):
            a = -.416+i*.107
            v, height = rand(.819,.946), rand(.36,.74)
            if faction is None and i in (2, 5):
                height *= .36
                a -= .058
            beam((a, .064, v), (a+.144, height, .597),
                 .059, pick((char, timber, post)), 1.416)
    else:
        for i in range(3):
            box(-.09+rand(-.028,.028), .054+i*.057, .854, .775-i*.078,
                .051, .133, log_tints[2 if i else 3] if worn else log_tints[1+i%2])
        for a in (-.301,.132):
            box(a, .044, .855, .043, .013, .145, post)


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
            y = .631-.45*b
            mill_trunk((.377, y, b), (.746, y, b), .117)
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
        box(.109, .142+i*.115, -.767, 1.156, .106, .048, post if i%2 else timber)
    if not faction:
        # These details belong only to the plain roof. Isolate their tint draws
        # so the animated shavings land identically under every regional roof.
        state = rng.getstate()
        # A pegged king post and braces fill each exposed gable. A broken roof
        # reveals the short purlins that used to carry the outer shakes.
        for x in (-.504, .712):
            for s in (-1, 1):
                beam((x, .923, -.353), (x, 1.146, -.353+s*.238), .042, post)
                beam((x, .892, -.353+s*.431), (x, 1.029, -.353+s*.312), .051, char)
        if ruin:
            for j in range(5):
                x = -.463+j*.154
                beam((x, 1.324, -.353), (x+.023, 1.059-.045*j, -.047+.066*j), .044, char)
        else:
            # Iron storm straps over the top of the roof at the two trusses.
            for x in (-.504, .712):
                for s in (-1, 1):
                    beam((x, 1.408, -.353), (x, .955, -.353+s*.595), .025, iron, 1.73)
                    beam((x, .955, -.353+s*.595), (x, .865, -.353+s*.595), .043, iron, .51)
        rng.setstate(state)


def timber_stock(ruin, faction=None):
    """The upper logs nest between the lower ones. Keep their uneven ends in view."""
    for z in (-.523,.557):
        box(1.114,.029,z,.71,.077,.091,post)
        for s in (-1,1):
            x = 1.114+s*.343
            h = rand(.189,.61) if ruin else rand(.733,.924)
            beam((x,.052,z),(x+s*.011,h,z+.025),.046,post,1.51)
            box(x,h-.087,z+.023,.064,.043,.089,iron)
    for j, count in enumerate((3,2) if ruin else (3,2,3,2,1)):
        for i in range(count):
            x = 1.114+(2*i-count+1)*.105
            y = .209+j*.181
            a = (x+rand(-.005,.005),y,rand(-.872,-.607))
            b = (x+rand(-.005,.005),y+rand(-.005,.005),rand(.638,.911))
            mill_trunk(a,b,rand(.105,.109),ruin,exposed=(j>=3 or ruin))
    if ruin:
        # Cross the fallen trunks in separate layers above the surviving stack.
        mill_trunk((.878,.589,-.618),(1.322,.591,.381),.112,True,True)
        end = (.713,.593,.653) if faction is None else (.93,.593,.723)
        mill_trunk((1.284,.953,-.636),end,.101,True,True)
        for i in range(14):
            x,z = rand(.845,1.315),rand(-.607,.739)
            stone(x,.262,z,rand(.052,.126),rand(.064,.158),pick(moss),n=5)
    else:
        # Tensioned lashings over the crown, held by the two flanking stakes.
        for z in (-.521,.504):
            for i in range(2):
                v = z+.033*i
                for s in (-1,1):
                    a = (1.114+s*.345,.622,v)
                    b = (1.114+s*.204,.961,v)
                    cords(a,b,.016)
                    cords(b,(1.114,1.059,v),.016)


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


def ore_portal(ruin, faction=None):
    """Faulted ironstone with a low central saddle behind the regional canopy."""
    # The same fractures continue through a working and a deserted adit.
    state = rng.getstate()
    rng.seed("ironstone")
    bedrock = ("70635d", "84796a", "736962", "5a5654", "958774", "665852")

    def outcrop(x, z, bottom, height, w, d, lean, seam):
        # Inclined laminae and a thin tapering seam follow the fold in the host.
        outline = [(-.85, -.71), (-1, .34), (-.54, .91), (.34, 1),
                   (.97, .44), (.81, -.73), (.21, -.98)]
        rings = []
        for j, (level, radius) in enumerate(((0, 1), (.22, .97), (seam, .98),
                                             (seam+.105, 1.03), (.856, .87), (1, .61))):
            points = []
            for u, v in outline:
                a = x+lean*level+w*radius*u+rand(-.026, .026)
                b = z+d*radius*v+rand(-.032, .032)-.068*level
                dip = .088*u-.042*v+rand(-.034, .034)
                if j == 0:
                    dip = 0
                points.append((a, bottom+height*(level+dip), max(-.942, b)))
            rings.append(points)
        c = pick(bedrock)
        for j, (lo, hi) in enumerate(zip(rings, rings[1:])):
            vein = pick(rust)
            for k in range(len(outline)):
                ore_face = j == 2 and k in (1, 2, 3, 4)
                surface = vein if ore_face else c
                light = (.66, .84, .73, .94, 1.05)[j]*rand(.86, 1.144)
                face([lo[k-1], lo[k], hi[k], hi[k-1]], surface, light)
        # A fractured cap and ironstone fragments across the shoulder break
        # the broad top planes seen at travel pitch.
        crown = (x+lean, bottom+height*1.049, z-.048)
        for k, b in enumerate(rings[-1]):
            face([rings[-1][k-1], b, crown], c, rand(.94, 1.14))
        for k in (1, 3, 5):
            a, y, b = rings[-1][k]
            r = rand(.079, .131)
            rubble(.69*a+.31*crown[0], y-.061, .68*b+.32*crown[2],
                   r, r*1.327, pick(rust if k == 1 else bedrock))
        for k in (2, 3):
            a, y, b = rings[2][k]
            rubble(a, y, b-.013, rand(.044, .111), height*.157, pick(rust))

    for x, z, base, height, w, d, lean, seam in (
        (-1.194, -.588, .02, .795, .21, .316, .063, .434),
        (-.905, -.587, .018, 1.075, .272, .352, -.085, .54),
        (-.682, -.507, .004, .823, .285, .32, .087, .61),
        (-.39, -.672, .822, .503, .354, .269, -.121, .414),
        (.074, -.642, .815, .313, .336, .245, .058, .481),
        (.426, -.614, .802, .452, .257, .283, .017, .362),
        (.712, -.553, .014, 1.126, .289, .426, .104, .493),
        (.913, -.647, .009, 1.326, .264, .281, .123, .588),
        (1.202, -.502, .026, .904, .22, .4, -.094, .471),
        (.993, -.272, .011, .846, .312, .342, -.054, .523),
        (1.277, -.189, .012, .532, .137, .266, -.012, .387),
    ):
        outcrop(x, z, base, height, w, d, lean, seam)
    for i in range(13):
        x = .393+.077*i
        rubble(x, .031, rand(-.072, .113), rand(.073, .127),
               rand(.11, .339), pick(bedrock+rust))
    rng.setstate(state)
    box(0, .019, -.839, 1, .941, .092, "171311")
    box(0, .798, -.524, .978, .126, .677, char)
    # Dovetailed caps, triangular knee braces and iron straps across the joints.
    for j in range(3):
        z, width = -.143-.224*j, .435-j*.046
        top = .826-.066*j
        for s in (-1, 1):
            beam((s*width, .018, z), (s*(width-.077), top, z), .105, post if j else timber)
            beam((s*(width-.061), top-.253, z), (s*(width-.276), top-.035, z), .068, post)
            if j == 0:
                box(s*.414, .02, z, .167, .14, .192, pick(granite), .046)
                box(s*.388, top-.22, z+.061, .082, .247, .024, iron)
                box(s*.414, .252, z+.061, .107, .052, .017, iron)
                for y in (top-.047, top-.182):
                    rod((s*.389, y, z+.062), (s*.389, y, z+.094), .022, brass, 5)
        box(0, top-.058, z, width*2+.154, .115, .146, post if j else timber)
    if ruin:
        end = (.233, .831, .133) if faction == "swamp-bestiary" else (.433, .773, -.035)
        beam((-.405, .11, -.052), end, .089, char)
        beam((.398, .116, -.011), (-.331, .626, .017), .082, post)


def tipped_cart(first):
    """Settle the idle axle and its cargo into the scree, preserving the active track."""
    for i in range(first, len(faces)):
        corners, tint, finish = faces[i]
        p = np.asarray(corners)
        u, v = p[:, 0]-.747, p[:, 1]-.169
        p[:, 0], p[:, 1] = .747+.937*u-.349*v, .103+.349*u+.937*v
        faces[i] = p, tint*(.51 if finish in rust else .87), finish


def ore_track(ruin, faction=None):
    for j in range(12):
        z = -.667+.141*j
        if ruin and j in (5, 6):
            continue
        beam((-.337, .077, z), (.334, .077, z+rand(-.026, .022)), .051, pick((post, timber, char)), 1.62)
        if j%2 and j > 3:
            for s in (-1, 1):
                box(s*.277, .096, z, .065, .018, .059, iron)
    for s in (-1, 1):
        if ruin:
            box(s*.242, .096, -.317, .039, .035, .849, iron)
            beam((s*.242, .109, .096), (.733+s*.214, .109, .427), .039, iron)
            box(.733+s*.214, .094, .621, .038, .035, .421, iron)
        else:
            box(.242*s, .093, .107, .042, .022, 1.672, iron)
            box(.242*s, .113, .107, .032, .022, 1.672, "939897")
        for i in range(8):
            rubble(rand(.339, .47)*s, .043, rand(.209, .882), .045, .069, pick(granite))
    if ruin:
        for i in range(3):
            beam((-.405, .156+i*.161, -.068), (.437, .23+i*.161, -.033), .067, char)
        first = len(faces)
        wagon(.747, .516, "ore", True)
        if faction is None:
            tipped_cart(first)
    else:
        wagon(0, .535, "ore", False, on_rails=True)
        with moving("cart"):
            for s in (-1, 1):
                box(s*.219, .343, .535, .022, .168, .053, iron)
                box(0, .492, .535+s*.257, .439, .047, .044, iron)
                box(.148*s, .307, .814, .039, .213, .026, iron)
        cords((-.32, .785, -.058), (-.32, .658, -.058))
        for h in (.511, .642):
            box(-.32, h, -.058, .123, .024, .128, iron)
        with moving("wick"):
            box(-.32, .535, -.058, .091, .111, .093, "ffba57")
        air("lantern", -.32, .61, .027)
        for s in (-1, 1):
            air("dust", .242*s, .159, .584, 4, .11*s)


def ore_workshop(ruin, faction=None):
    wall(1.304, -.064, .911, 3, True, ruin=ruin)
    wall(-1.324, -.083, .931, 2, True, ruin=ruin)
    # Seat the header beneath the outer corners of the curved shed roof.
    top = .54
    if faction:
        import industrial_parts
        ribs = np.array(industrial_parts.profile(industrial_parts.STYLES[faction].crown))
        top += .43*np.interp(.352/.4285, ribs[:, 0], ribs[:, 1])
    for s in (-1, 1):
        x = -.921+s*.307
        box(x, 0, .393, .074, top-.037, .071, post)
        beam((x, top-.215, .391), (x-.163*s, top-.039, .391), .046, timber)
    state = rng.getstate()
    box(-.921, top-.047, .393, .669, .049, .071, timber)
    rng.setstate(state)
    table(-.941, .193, .658, .445)
    for i in range(5):
        a = -1.215+i*.125
        box(a, .29, -.081, .119, .34, .031, post)
    beam((-.976, .318, .186), (-.736, .329, .377), .024, plank)
    box(-.744, .319, .384, .112, .039, .048, iron)
    side_roof(-.923, .082, .857, .776, .539, .213, slate, ruin, faction)
    barrel(-.809, .694)
    # A stayed loading jib. In the wreck the shoe is split and the beam
    # has dropped across the spoils, with the chain still on its sheave.
    box(1.168, .063, .348, .218, .216, .231, granite[2], .038)
    top = .624 if ruin else 1.041
    beam((1.164, .176, .345), (1.143, top, .345), .109, post)
    # Carry the sheave on its axle, clear of the jib and the wrecked wagon.
    tip = (1.016, .391, .67) if ruin else (.709, .964, .543)
    bearing = (tip[0]+.071, tip[1], tip[2])
    beam((1.288, top-.103, .303), bearing, .089, timber)
    beam((1.119, .409, .345), (1.033, top-.102, .401), .061, post)
    box(1.148, top-.076, .345, .122, .06, .126, iron)
    wheel_rim(*tip, .112, True, .107, 6)
    # A hand crank and a winding drum on the upright.
    rod((1.039, .511, .419), (1.281, .511, .419), .069, char, 8)
    for x in (1.042, 1.237):
        rod((x, .511, .419), (x+.036, .511, .419), .093, iron, 8)
    if ruin:
        cords((1.127, .51, .487), (1.028, .396, .559), .016)
    else:
        beam((1.271, .511, .419), (1.271, .442, .561), .032, iron)
        rod((1.268, .442, .561), (1.379, .442, .561), .025, timber, 6)
        cords((1.117, .573, .439), (.713, 1.075, .543), .016)
    if not ruin:
        cords((.713, .966, .432), (.713, .528, .432), .017)
        cords((.713, .966, .654), (.713, .528, .654), .017)
        rod((.713, .512, .427), (.713, .512, .662), .022, iron, 6)
        for side in (-1, 1):
            cords((.713, .516, .54), (.713+.101*side, .351, .54))
        strip((.713, .159, .54), (.713, .39, .54), post,
              [(0, .119), (.944, .141), (1, .138)], 8)
        for h in (.186, .34):
            rod((.713, h, .54), (.713, h+.026, .54), .142, iron, 8)
        load(.713, .37, .54, .225, .214, rust, 5, .047)


def ore_stock(ruin, faction=None):
    # A sorting crib at the retaining wall and a low, spreading fan of tailings.
    for i in range(2 if ruin else 3):
        box(.919, .054+i*.086, .203, .538, .078, .049, post if i%2 else timber)
    for x in (.719, 1.101):
        box(x, .033, .236, .061, .197 if ruin else .314, .059, char)
    load(.912, .137, .066, .515, .249, rust, 12, .103)
    for i in range(18):
        x, z = rand(.743, 1.267), rand(.59, .842)
        h = max(.058, .288-abs(x-1.072)*.74-abs(z-.734)*.563)
        rubble(x, .029, z, rand(.067, .11), h, pick(rust+granite[:2]))
    if ruin:
        first = len(faces)
        load(.717, .294, .499, .344, .452, rust, 10, .053)
        if faction is None:
            tipped_cart(first)


HEADFRAME = (-.692, -.239)


def headframe(ruin):
    x, z = HEADFRAME
    # Deep shadow behind the masonry lining. Leave the bucket's full drop open.
    box(x, .054, z, 1.029, .054, 1.017, "160f10")
    for s in (-1, 1):
        for i in range(5):
            u = (i-2)*.184
            box(x+u, .039, z+s*.454, .184, rand(.161, .211), .159, pick(granite), .046)
            box(x+s*.491, .039, z+u, .173, rand(.178, .236), .182, pick(granite), .049)
        box(x+s*.491, .232, z, .168, .072, .853, pick((timber, post)))
        box(x, .233, z+s*.46, .842, .066, .123, post)
        for t in (-1, 1):
            a, b = x+s*.493, z+t*.431
            box(a, .016, b, .221, .314, .214, pick(granite), .053)
            # Splayed posts with iron shoes and a bolted upper tie.
            beam((a, .277, b), (x+s*.255, 1.228, z+t*.229), .105, timber)
            box(a-.027*s, .307, b-.025*t, .149, .099, .144, iron)
            if t < 0:
                beam((a, .291, b), (x-s*.279, .955, z+t*.294), .064, plank)
            if not (ruin and s == 1 and t == 1):
                beam((a, .29, b), (x+s*.29, .987, z-t*.293), .061, post)
            box(x+s*.288, .918, z+t*.284, .132, .154, .143, iron)
            rod((x+s*.288, .994, z+t*.331), (x+s*.288, .994, z+t*.374), .034, brass, 6)
        box(x, .947, z+s*.286, .744, .082, .094, timber)
        box(x+s*.291, .966, z, .082, .076, .681, post)
        # Trussed end gables under the slate cap.
        for t in (-1, 1):
            beam((x+s*.289, 1.179, z+t*.304), (x+s*.289, 1.466, z), .064, timber)
            beam((x+s*.289, .984, z), (x+s*.289, 1.178, z+t*.277), .053, plank)
        box(x+s*.288, 1.148, z, .093, .074, .749, timber)
        box(x+s*.288, 1.166, z, .075, .308, .081, post)
    roof(x, z, .847, .76, 1.201, .335, slate, ruin)
    # Iron straps pin the folded ridge to the timber frame.
    for s in (-1, 1):
        for t in (-1, 1):
            beam((x+s*.351, 1.568, z), (x+s*.351, 1.214, z+t*.388), .039, iron)
        for t in (-1, 1):
            beam((x+s*.43, .332, z+t*.397), (x+s*.383, .579, z+t*.339), .061, post)
            box(x+s*.424, .478, z+t*.373, .158, .058, .143, iron)
    # Access ladder on the outside of the frame opposite the drum.
    for t in (-1, 1):
        beam((x-.581, .031, z+t*.119), (x-.346, 1.173, z+t*.119), .038, post)
    for i in range(8):
        if not ruin or i not in (2, 5, 6):
            box(x-.563+i*.029, .132+i*.136, z, .044, .032, .265, plank)
    if ruin:
        for i in range(6):
            beam((x-.417, .312, z+.046*i), (x+rand(-.15, .329), rand(.127, .212), z-.412+i*.066),
                 .067, pick((char, timber, post)), 1.84)
        for i in range(17):
            rubble(x+rand(-.487, .48), .078, z+rand(-.426, .441), rand(.063, .154),
                   rand(.107, .315), pick(granite+moss))


def hoist(ruin):
    x, z = HEADFRAME
    # The sheave, drum and lower bridle share the pivot coordinates of mine_motion.
    if ruin:
        rod((x, .989, z-.274), (x, .989, z+.315), .045, iron)
        with moving("loose", .986):
            cords((x, .986, z+.279), (x+.076, .397, z+.317), .018)
            for i in range(4):
                cords((x+.076, .407, z+.317), (x+rand(.031, .128), rand(.281, .362), z+.334), .007)
        # Fallen sheave leans against the broken curb.
        wheel_rim(x-.194, .272, .364, .228, False, .121, 6)
        return
    with moving("pulley"):
        wheel_rim(x, .989, z+.457, .244, False, .121, 8)
        def rim(t):
            return x+.243*cos(t), .989+.243*sin(t), z+.483
        for i in range(16):
            beam(rim(i*tau/16), rim((i+1)*tau/16), .024, iron)
        rod((x, .989, z+.502), (x, .989, z+.539), .079, brass, 8)
    rod((x, .989, z-.274), (x, .989, z+.556), .044, iron)
    with moving("winding"):
        cords((x+.12, 1.203, z+.457), (.813, .55, .136), .019)
    with moving("cable"):
        cords((x-.244, .989, z+.457), (x-.19, .681, -.041), .016)
    u = x-.19
    with moving("bucket"):
        strip((u, .338, -.041), (u, .534, -.041), timber, [(0, .114), (1, .147)], 10)
        for h, r in ((.365, .126), (.502, .15)):
            rod((u, h, -.041), (u, h+.026, -.041), r, iron, 10)
        for s in (-1, 1):
            cords((u, .681, -.041), (u+s*.145, .518, -.041))
        load(u, .525, -.041, .202, .211, gilt, 9, .049)


def winding_house(ruin):
    # A half-timbered winding shed with a stone back wall and closed gables.
    x, z = .813, -.437
    box(x, .036, -.797, .914, .689 if not ruin else .278, .161, "978774", .032)
    for s in (-1, 1):
        u = x+s*.417
        for t in (-1, 1):
            v = z+t*.284
            box(u, .013, v, .181, .329, .17, pick(granite), .051)
            box(u, .295, v, .089, .51, .084, timber)
            beam((u, .772, v), (u, 1.126, z), .064, post)
            beam((u, .541, v), (u-.189*s, .765, v), .057, plank)
        box(u, .72, z, .103, .091, .758, post)
        for i in range(6):
            if ruin and i in (0, 3):
                continue
            box(u, .061, z+(i-2.5)*.084, .054, .711, .081, pick((post, timber, plank)))
        for j in range(3):
            box(u+s*.044, .074+j*.101, z, .089, .102, .521, pick(granite), .036)
        beam((u+s*.034, .368, z-.242), (u+s*.034, .733, z+.249), .055, post)
        box(x, .724, z+s*.284, .941, .084, .081, timber)
        box(x+s*.31, .035, .028, .083, .45, .123, post)
        box(x+s*.31, .385, .028, .106, .114, .142, iron)
        beam((x+s*.31, .452, .028), (x+s*.417, .697, -.163), .062, timber)
    roof(x, z, 1.007, .774, .795, .358, roof_oak, ruin)
    if not ruin:
        for i in range(5):
            box(x+(i-2)*.108, .387, -.699, .084, .25, .038, "e3af60")
    with moving("drum" if not ruin else None):
        rod((.406, .421, .028), (1.284, .421, .028), .074, iron, 10)
        # The cable winds at radius .174. Raised iron bands catch light as it turns.
        for i in range(8 if not ruin else 3):
            a = .593+.055*i
            strip((a, .421, .028), (a+.055, .421, .028), "ad9365",
                  [(0, .152), (.442, .174), (1, .149)], 9)
        for a in (.536, 1.033):
            strip((a, .421, .028), (a+.056, .421, .028), post,
                  [(0, .198), (.223, .221), (1, .207)], 12)
        for j in range(3):
            angle = tau*j/3
            rod((.564, .421+.17*cos(angle), .028+.17*sin(angle)),
                (1.038, .421+.17*cos(angle), .028+.17*sin(angle)), .019, brass, 6)
        beam((1.262, .421, .028), (1.262, .543, .158), .044, iron)
        rod((1.233, .543, .158), (1.378, .543, .158), .032, plank, 6)
        # A toothed brake wheel rides the right bearing.
        rod((1.177, .421, .028), (1.223, .421, .028), .163, iron, 12)
        for i in range(12):
            t = i*tau/12
            beam((1.201, .421+.137*cos(t), .028+.137*sin(t)),
                 (1.201, .421+.191*cos(t), .028+.191*sin(t)), .037, brass)
    if ruin:
        for i in range(9):
            u = x+rand(-.416, .288)
            beam((u, .622, -.702), (u+.087, .108, rand(-.391, -.171)), .067, pick((post, timber)), 1.4)


def gold_stock(ruin):
    # Sorting bench, hammered pan, assay tray and an assayer's hammer.
    table(-.268, .651, .887, .43)
    strip((-.521, .303, .644), (-.521, .389, .644), iron,
          [(0, .108), (.768, .166), (1, .14), (.654, .121)], 10)
    for s in (-1, 1):
        box(-.268, .172, .651+s*.176, .839, .056, .048, post)
    beam((-.31, .323, .762), (-.369, .328, .491), .033, post)
    beam((-.433, .339, .496), (-.308, .339, .481), .061, iron)
    if not ruin:
        load(-.521, .362, .644, .232, .219, gilt, 9, .042)
        box(-.078, .302, .647, .352, .026, .344, char)
        for side in (-1, 1):
            box(-.078+side*.165, .312, .647, .027, .048, .344, iron)
            box(-.078, .313, .647+side*.165, .32, .052, .026, post)
        load(-.078, .33, .647, .222, .199, gilt, 7, .049)
        # A low retaining course lining the pit below the sheave.
        for j in range(4):
            box(-1.029+j*.224, .035, .172, .212, .133, .107, granite[j], .04)
    for i in range(2):
        x, z = .532+i*.535, .542+.074*i
        crate_frame(x, .052, z, .453, .502, ruin)
        if not ruin:
            box(x, .117, z, .412, .164, .464, shale)
            load(x, .248, z, .361, .432, limestone, 7, .093)
            load(x, .315, z, .372, .441, gilt, 12, .067)
    barrel(-1.166, .557, .126)
    for i in range(15):
        u, v = rand(-1.299, -.813), rand(.611, .791)
        rubble(u, .027, v, rand(.044, .111), rand(.086, .151), pick(granite+moss))
    if not ruin:
        wall(-1.334, .841, .566, 2)
        # Iron protection on the transport boxes, plus a small pile of unrefined ore.
        for x, z in ((.532, .542), (1.067, .616)):
            for s in (-1, 1):
                box(x+s*.159, .058, z+.267, .036, .211, .022, iron)
                box(x+s*.23, .058, z+.154*s, .034, .211, .034, iron)
        load(-.941, .092, .622, .238, .204, limestone, 7, .071)
        load(-.941, .149, .622, .171, .143, gilt, 5, .04)
    for i in range(6):
        box(.137, .035, -.711+i*.144, .443, .082, .136, post)
    if ruin:
        # Rotten planks, split boxes, and a trail of precious ore below the collapsed wall.
        wall(-1.392, .842, .689, 3, ruin=True)
        for i in range(24):
            x, z = rand(-1.276, -.623), rand(.552, .834)
            rubble(x, .081, z, rand(.047, .104), rand(.089, .176), pick(moss+granite))
        beam((.357, .093, .584), (.859, .158, .602), .044, char, 5)
        for z in (.466, .721):
            beam((.357, .102, z), (.867, .183, z+.018), .045, post)
        beam((-.692, .992, .075), (-.247, .251, .122), .045, char)
        beam((-.247, .251, .122), (-.144, .106, .252), .045, char)
        load(.756, .139, .652, .717, .348, gilt, 13, .058)
        load(.211, .083, .704, .326, .202, gilt, 8, .042)
        for i in range(18):
            u, v = rand(.237, 1.26), rand(.444, .782)
            rubble(u, .083, v, rand(.046, .094), rand(.073, .117), pick(moss+granite))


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


def seam(hit, kind, x, z, slope, length, count, ruin):
    """Interrupted mineral ribbon following the actual fracture, with a dark oxidised selvage."""
    for i in range(count):
        u = length * ((i+.5)/count-.5)
        a = x+u
        b = z+slope*u+.036*sin(13*u)
        contact = hit(np.array([a, 0, b]))
        if contact is None:
            continue
        point, normal = contact
        tangent = np.array([1., 0, slope+.31*cos(13*u)])
        along = tangent - normal*np.dot(normal, tangent)
        if np.linalg.norm(along) < .22:
            continue
        run = unit(along)*length/count*rand(.52, .87)
        half = rand(.024, .053)
        side = np.cross(unit(along), normal)*half
        foot = point-normal*.019
        # A strip of country rock around the ore keeps the bright fragments embedded.
        crest = point+normal*rand(.018, .046)
        for s in (-1, 1):
            lip = point+side*s+normal*.011
            edge = foot+side*s*1.72
            if kind == "mercury":
                mineral = silver if z > 0 and i%3 else cinnabar[-1]
                bed = "5b3832"
            elif kind == "gold":
                mineral, bed = pick(gilt), "342e2a"
            elif kind == "sulfur":
                mineral, bed = pick(ochre) if x < 0 and z < 0 else "d6bc65", "b7a16b"
            else:
                mineral, bed = pick(dark_shards if ruin else ruby), "422632"
            face([edge-run, edge+run, lip+run, lip-run][::s], bed)
            face([lip-run, lip+run, crest+run*.77, crest-run*.79][::s], mineral, rand(.42, .94))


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
    if kind != "ore":
        # Small breaks in the same seam catch the light, rather than a scattering of nuggets.
        if kind == "mercury":
            pockets = [(-.72, -.35), (.62, .258)]
            seam(hit, kind, -.64, -.32, .32, 1.18, 19, ruin)
            seam(hit, kind, .41, .18, .39, 1.52, 23, ruin)
        else:
            seam(hit, kind, -.67, -.32, .47, 1.07, 15, ruin)
            seam(hit, kind, -.66, .072, -.25, .71, 9, ruin)
            if not working:
                seam(hit, kind, .49, -.294, -.49, 1.22, 17, ruin)
                seam(hit, kind, .56, .223, .42, 1.03, 13, ruin)
    for cx, cz in pockets:
        scale = rand(.72, 1.26)
        count = (6 if kind == "crystal" else 11) + rng.randrange(-2, 3)
        if kind != "ore":
            count = 6 if kind == "mercury" else (5 if kind == "crystal" else 4)
        for k in range(count):
            a = rand(-.22, .22)
            x, z = cx+a, cz+a*.5+rand(-.107, .107)*(1 if kind == "ore" else .42)
            contact = hit(np.array([x, 0, z]))
            if contact is None:
                continue
            root, normal = contact
            size = scale*rand(.055, .119)
            if kind == "crystal":
                axis = unit(normal*.41+[rand(-.72, .62), .84, rand(-.25, .69)])
                size = min(size, .095 if root[1] > .94 else .146)
                bright = cx == -.58 and not ruin
                prism(patch, root-axis*.025, axis, size*rand(1.52, 3.18 if bright else 2.45), size*.54,
                      paint(pick(ruby if bright else dark_shards)), chipped=k%4 == 2)
            else:
                finish = pick(minerals[kind]) if k%4 else pick(tones)
                if kind != "ore":
                    size *= .68
                    if kind == "mercury":
                        finish = silver if cz > 0 and k%2 else cinnabar[-1]
                    if kind == "sulfur" and cx != -.98:
                        finish = pick(("b7a16b", "c4ae6e", "b99452"))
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
                   pick(tones if i%3 or kind != "ore" else minerals[kind]), rand(.53, .87))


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
            beam((1.121, 1.199, .06), tip, .089, post)
            beam((x, .66, z), (.16, 1.348, .358), .066, timber)
            rod((x, 1.207, z-.12), (x, 1.207, z+.12), .074, iron)
            box(x, 1.161, z, .189, .117, .176, iron)
            rod((-.119, 1.39, .404), (-.119, 1.39, .532), .068, iron)
            cords(tip, (1.097, 1.344, .03))
        with moving("sling"):
            cords(tip, (-.114, .893, .461), .016)
        with moving("basket"):
            for t in (-1, 1):
                cords((-.114, .893, .461), (-.114+t*.17, .664, .461))
            crate(-.114, .461, .324, .303, "crystal", y=.459)
    else:
        beam((x, .706, z), (.637, .791, .248), .091, post)
        beam((.666, .768, .231), (.231, .081, .515), .081, char)
        beam((.587, .665, .246), (.33, .381, .347), .026, plank)
        box(.673, .717, .228, .139, .101, .116, iron)
        with moving("loose", .79):
            cords((.637, .79, .248), (.609, .221, .253), .017)


def crystal_stock(ruin):
    table(-.852, .761, .729, .335)
    if not ruin:
        shards(-1.031, .302, .72, .162)
        shards(-.735, .302, .796, .096, dead=True)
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
    # A slate laboratory with an open gable above the double door. Failed rafters
    # expose the attic over the bench, with soot trails under the broken roof.
    plaster = "92897b" if ruin else "bcac94"
    box(-.281, .012, -.365, 1.947, .959, .926, plaster)
    for x in (-1.23, .674):
        for j in range(8):
            box(x, .011+j*.119, .085, .132 if j%2 else .21, .116, .151, pick(limestone), .03)
    for s in (-1, 1):
        x = -.282+s*.965
        face([(x, .961, -.828), (x, 1.448, -.36), (x, .961, .098)][::s], plaster)
        box(x, .42, -.392, .118, .389, .205, char)
        for t in (-1, 1):
            box(x, .441, -.39+t*.059, .143, .322, .014, iron)
            beam((x, .959, -.36+t*.464), (x, 1.416, -.36), .068, post)
    tiles = ("5e6975", "4f5665", "4a515c", "686b72", "696969")
    for s in (-1, 1):
        def pitch(x, t, offset=0):
            return x, 1.427-.473*t+offset, -.365+s*.552*t
        for i in range(8):
            x = -1.32+.296*i
            beam(pitch(x, 0, -.057), pitch(x, 1.041, -.176 if ruin and i in (1, 2) else -.067), .063, post)
        for j in range(5):
            if j < 4 or s < 0:
                beam(pitch(-1.36, j/5, -.029), pitch(.811, j/5, -.029), .046, char)
            for i in range(14):
                x = -1.36+.157*i
                if ruin and (-1.21<x<-.46 and j >= 1 or rand(0, 1)<.23):
                    continue
                t = (j+rand(1.03, 1.12))/5
                c = pick(tiles if not ruin else granite)
                a, b = pitch(x, j/5), pitch(x+.155, j/5)
                p, q = pitch(x, t, .02), pitch(x+.155, t, .02)
                face([a, p, q, b][::s], c, rand(.78, 1.1))
                face([p, pitch(x, t), pitch(x+.155, t), q][::s], c, .52)
        for a, b in ((-1.36, -.576), (-.087, .81)) if s == 1 else ((-1.36, .81),):
            beam(pitch(a, 1), pitch(b, 1), .063, post)
    for j in range(8):
        x = -1.357+j*.273
        rod((x, 1.423, -.365), (x+.27, 1.423, -.365), .044, pick(tiles), 6)

    # Recessed paired lights and a projecting stone pediment over the doors.
    for x in (-.908, .092, .436):
        box(x, .441, .104, .199, .347, .032, coal)
        box(x, .435, .131, .258, .047, .097, pick(limestone))
        for t in (-1, 1):
            beam((x+t*.111, .741, .133), (x, .865, .133), .064, pick(granite))
            if not ruin:
                box(x+t*.043, .487, .125, .058, .266, .018, "e3af67")
            box(x+t*.091, .47, .138, .031, .286, .043, post)
        box(x, .595, .151, .184, .024, .031, iron)
    box(-.332, .02, .112, .469, .988, .115, "918271")
    face([(-.572, 1, .169), (-.093, 1, .169), (-.332, 1.271, .169)], "918271")
    for s in (-1, 1):
        x = -.332+s*.281
        face([(x, .989, .207), (-.332, 1.291, .207), (-.332, 1.291, -.236), (x, .989, -.236)][::s], pick(tiles))
        beam((x, .989, .209), (-.332, 1.291, .209), .063, pick(limestone))
        box(-.332+.206*s, .031, .213, .089, .406, .103, pick(granite))
    rod((-.332, .894, .165), (-.332, .894, .191), .15, coal, 12)
    for j in range(8):
        a = tau*j/8
        beam((-.332, .894, .202), (-.332+.151*cos(a), .894+.151*sin(a), .202), .023, brass)
    box(-.332, .03, .17, .409, .399, .053, coal)
    arch(-.332, .416, .204, .205, 11, granite, .086)
    for i in range(8):
        box(-.488+i*.045, .048, .199, .043, .396+.135*sin(tau*i/14), .028, pick((char, post)))
    for y in (.158, .373):
        box(-.332, y, .218, .354, .031, .025, iron)
    if ruin:
        for i in range(14):
            rubble(rand(-1.17, -.547), .955, rand(-.675, .046), .088, .094, pick(moss+granite))
        beam((-1.16, 1.292, -.248), (-.861, .394, .64), .073, char)
        for i in range(12):
            x = -.706+rand(-.067, .055)
            rubble(x, .954-.061*i, .138, .084, .094, pick(moss))


def mercury_workbench(ruin):
    # Crock shelf, spill rails and a pitched shingle awning, torn loose to the west.
    for s in (-1, 1):
        x = -1.012+s*.326
        box(x, .042, .633, .059, .582 if not ruin else .308, .067, post)
        beam((x, .801, .157), (x, .297 if ruin else .628, .675), .048, timber)
        box(x, .167, .133, .052, .634, .083, post)
    for j in range(6):
        x = -1.383+j*.123
        if ruin and j<4:
            continue
        shingle((x+.061, .794, .144), (x+.061, .324 if ruin else .641, .692), .123, pick(roof_oak))
    table(-1.035, .593, .714, .457)
    box(-1.035, .308, .812, .707, .052, .044, timber)
    for j in range(4):
        box(-1.353+j*.211, .294, .707, .023, .11, .219, post)
    for j in range(6):
        box(-.201+.117*(j%2), .007, .315+.193*(j//2), .112, .061, .184, pick(granite), .023)
    if not ruin:
        for j in range(3):
            flask(-1.249+j*.216, .301, .565 if j == 1 else .691, .082 if j == 1 else .096)
        flask(-.429, .107, .715, .158)
        rod((-.429, .049, .715), (-.429, .121, .715), .159, iron, 10)
        # A banded cradle with feet bolted to a pair of iron sleepers.
        state = rng.getstate()
        for s in (-1, 1):
            x = -.429+s*.144
            box(x, .033, .715, .063, .056, .362, iron)
            for t in (-1, 1):
                z = .715+t*.139
                beam((x, .071, z), (x, .265, .715+t*.091), .042, iron)
                rod((x, .075, z), (x, .104, z), .026, brass, 6)
            beam((x, .236, .589), (x, .236, .841), .039, iron)
        for z in (.574, .856):
            beam((-.593, .169, z), (-.265, .169, z), .046, iron)
        rng.setstate(state)
    else:
        flask(-1.118, .302, .735, .105, working=False)
        load(-.782, .081, .818, .665, .253, (silver, "596273"), 9, .062)
        for j in range(9):
            rubble(rand(-1.29, -.868), .3, rand(.438, .634), .065, .058, pick(moss))


def mercury_kiln(ruin):
    # A linked pair of sooty flues. Open caps preserve the main stack's smoke origin.
    for x, z, count, size in ((1.111, -.467, 14, .37), (.671, -.55, 13, .256)):
        h = 0
        for j in range(count if not ruin else count-6):
            w = size*(1-.021*j)+(.067 if j in (5, 11) else 0)
            for s in (-1, 1):
                box(x+s*w/4, h, z, .49*w, .099, w, pick(brick), .022)
            h += .101
        box(x, .4, z, size*.998, .044, size*.998, iron)
        for j in range(4):
            a = tau*j/4
            if ruin and j%2:
                continue
            w = size*.38
            beam((x+w*cos(a)-w*sin(a), h+.053, z+w*sin(a)+w*cos(a)),
                 (x+w*cos(a)+w*sin(a), h+.053, z+w*sin(a)-w*cos(a)), .087, pick(tile), 1.23)
        box(x, h, z, size*.64, .014, size*.64, coal)
    if not ruin:
        air("smoke", 1.111, 1.54, -.467, 11)
    else:
        for i in range(13):
            rubble(rand(.839, 1.272), .006, rand(-.591, -.102), rand(.073, .16), .182, pick(brick+moss))

    # Ribbed barrel vault over four independent fire mouths. A gap exposes the
    # scorched ribs where the lower retorts have imploded.
    box(.724, .048, .354, 1.247, .483, .768, "563f36")
    for j in range(10):
        a, b = tau*j/20, tau*(j+.96)/20
        def arc(x, angle, r=0):
            return x, .518+(.294+r)*sin(angle), .362+(.425+r)*cos(angle)
        for k in range(8):
            if ruin and j > 1 and k < 4:
                continue
            x = .092+k*.158
            c = pick(tile)
            face([arc(x, a), arc(x+.156, a), arc(x+.156, b), arc(x, b)], c)
            face([arc(x, a), arc(x, a, -.041), arc(x+.156, a, -.041), arc(x+.156, a)], c, .56)
        # Dark brick cheeks close the vault even when seen from the road at a turn.
        for x, s in ((.09, -1), (1.358, 1)):
            if ruin and s < 0:
                continue
            face([(x, .514, .362), arc(x, b), arc(x, a)][::s], pick(brick), .67)
        for x in (.094, .722, 1.345):
            beam(arc(x, a), arc(x, b), .046, iron)
    for i in range(6):
        box(1.362, .027+i*.081, .366, .06, .076, .767, pick(brick), .026)
    if ruin:
        for j in range(16):
            rubble(rand(.223, .638), .517, rand(.044, .628), rand(.073, .119),
                   rand(.076, .204), pick(moss+brick))
    for i in range(4):
        x = .258+i*.298
        with moving("ember" if not ruin else None, i*.25):
            box(x, .221, .757, .207, .221, .047, coal)
        if not ruin:
            air("fire", x, .414, .844, offset=i*.25)
        arch(x, .398, .783, .126, 7, brick, .052)
        for j in range(3):
            box(x-.138, .031+.114*j, .774, .089, .113, .132, pick(brick))
        box(x, .149, .81, .281, .071, .205, pick(granite))
        if not ruin:
            strip((x, .221, .851), (x, .404, .851), pick(("97634b", "b57652", "88523b")),
                  [(0, .051), (.38, .076), (.81, .049), (1, .055)], 7)
        elif i < 2:
            rubble(x, .188, .822, .095, .162, pick(brick))
    for j in range(3):
        box(1.29, .031+.114*j, .774, .089, .113, .132, pick(brick))
    # Paired copper receivers and inclined connecting pipes over the furnace.
    for x in ((1.045,) if ruin else (.373, 1.045)):
        strip((x, .703, .331), (x, 1.047, .331), "61817b",
              [(0, .173), (.29, .166), (.657, .136), (.84, .061), (1, .054)], 9)
        rod((x, .841, .331), (x, .879, .331), .164, brass, 9)
        rod((x, 1.031, .331), (x+.092, 1.184, .222), .048, brass, 7)
        rod((x+.092, 1.184, .222), (x+.247 if x < .5 else x+.119, 1.067, -.465 if not ruin else .044), .044, iron, 7)
    barrel(-.599, .463, .089)


def kiln(x, z, ruin):
    # A corbelled stone dome, with a stoke hole and a short flue.
    for j in range(9 if not ruin else 5):
        h = j*.104
        r = .486*(1-(max(0, h-.198)/.733)**2)**.5
        count = round(r*30)
        for i in range(count):
            angle = tau*(i+.5*(j%2)+.18*sin(2.4*j))/count
            if (j < 4 and sin(angle)>.931) or (ruin and j > 1 and (cos(angle)>.51 or rng.random()<.26)):
                continue
            def step(t):
                return x+r*cos(t), .069+h+.014*sin(3*t+j), z+r*sin(t)
            beam(step(angle-.49*tau/count), step(angle+.49*tau/count),
                 .115, pick(limestone), 1.21)
    box(x, .025, z+.368, .325, .383, .053, "261d1a")
    arch(x, .308, z+.47, .182, 9, granite, .083)
    if ruin:
        for i in range(12):
            rubble(x+rand(.08, .42), .035, z+rand(-.16, .21), .115, rand(.073, .146), pick((coal, shale)))
        for j in range(3):
            box(x+.32, .152, z-.168+j*.158, .175, .104, .136, granite[j], .149)
    else:
        rod((x, .849, z), (x, .989, z), .148, coal, 12)
        strip((x, .982, z), (x, 1.046, z), shale, [(0, .175), (1, .168), (1, .119)], 12)
        rod((x, 1.044, z), (x, 1.055, z), .116, "12100e", 12)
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
        # Leave the stoke hole and the path of the fire clear.
        x, z = -.044+i*.379, .702-.074*i
        strip((x, .033, z), (x, .306, z), plank, [(0, .113), (.85, .154), (1, .142)], 11)
        for j in range(4):
            y = .085+j*.059
            rod((x, y, z), (x, y+.018, z), .131+j*.007, post, 10)
        if not ruin:
            load(x, .287, z, .244, .239, ochre, 11, .061)
            for j in range(7):
                angle = j*.53+i
                rubble(x+.133*cos(angle), .284, z+.133*sin(angle), .033, .045, "dacc91")
    wall(1.316, .063, .828, 3, True, ruin=ruin)
    wall(.928, .84, .445, 2, ruin=ruin)


def log_lot(x, z, count, length, radius, yaw, *, braced=False):
    """Fresh cuts, dark checks and ragged bark. Exposed ends stagger across the stack."""
    # Warehouse posts contain a looser load. Free stacks need each trunk
    # seated in the two hollows below it.
    radius_range, tilt_limit, slope_limit = (
        ((.84, 1.018), .05, .021) if braced else ((.99, 1.025), .009, .004))
    for row in range(count):
        for i in range(count-row):
            span = (2*i-count+row+1)*radius
            y = .043+radius*(1+row*1.72)
            r = radius*rand(*radius_range)
            tilt = yaw+rand(-tilt_limit, tilt_limit)
            axis = np.array([sin(tilt), rand(-slope_limit, slope_limit), cos(tilt)])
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


def exposed_ore():
    """Two inclined breaks in the same ochre seam on the dry side of the ridge."""
    for left, right, lift in ((-1.144, -.476, 0), (-.432, .303, .092)):
        # A steep return on either lip leaves the fissure dark. Carry the
        # broken stripe over the whole face, with a thin edge of fresh oxide.
        rows = []
        for i in range(8):
            x = left+(right-left)*i/7
            crest = .923+.159*x+lift
            v = .37+.121*x+rand(-.061,.042)
            row = []
            for u in (0, .13, v, v+.032, v+.117, v+.151, v+.332, .93, 1):
                ridge = .044*sin(12*x+3*u)
                h = crest-(.248+.167*lift)*u-.236*u*u+ridge
                z = -.389+.806*u+.036*cos(8*x)
                row.append(np.array([x+.031*cos(11*u+3*x), h, z]))
            rows.append(row)
        for i, (a,b) in enumerate(zip(rows, rows[1:])):
            for j, tint in enumerate(("887669","76635b","5d4237","bc7440",
                                      "dfac68","826656","66585a","584b48")):
                # Split the rusty vein into angular flakes of uneven brightness.
                face([a[j],a[j+1],b[j+1]],tint,rand(.82,1.18))
                face([a[j],b[j+1],b[j]],"e3b378" if j==3 and i%3==1 else tint,rand(.78,1.09))
        edge = [row[0] for row in rows] + rows[-1][1:] + [row[-1] for row in rows[-2::-1]] + rows[0][-2:0:-1]
        for i, a in enumerate(edge):
            b = edge[i-1]
            face([b,a,a*[1,.25,1],b*[1,.25,1]],pick(("483c39","5e5251","574b42")))
    # A broken fan falling away from the lower ledge. Leave the opposite,
    # damper bank and the central path clear.
    for i in range(5):
        z = .393+.091*i
        for j in range(4+i):
            x = -.747+rand(-.13-.067*i,.11+.061*i)
            size = rand(.131,.167)-i*.023
            top = .372-.076*i+rand(-.03,.026)
            rubble(x,.035,z+rand(-.039,.039),size,top-.016,
                   pick(("6b5750","5c5250","785d4a","706566")),1.16)
            if j%3 != 1:
                rubble(x,top-.02,z,size*.64,size*.56,pick(("b7804e","98613d","d7a367")))


def split_timber():
    """A half round on the front boards. The hewn face is open to the light."""
    start = np.array([-1.213,.467,.574])
    end = np.array([-.243,.467,.736])
    axis = unit(end-start)
    across = np.cross(axis,[0,1,0])
    up = np.array([0,1,0])
    prev = None
    for i in range(8):
        p = start+(end-start)*i/7
        r = .097-.009*i/7+.005*cos(i*2)
        rim = [p+r*(cos(t)*across-sin(t)*up) for t in np.linspace(0,tau/2,9)]
        rim += [p+u*r*across+h*up for u,h in ((-.81,.01),(-.56,-.012),(.15,.007),(.72,.012))]
        if prev is not None:
            for j in range(len(rim)):
                tint = pick((log_tints[0], log_tints[3])) if 1 <= j <= 8 else log_tints[1]
                face([prev[j-1],prev[j],rim[j],rim[j-1]],tint,rand(.84,1.33))
        if i in (0,7):
            face(rim[::1 if i else -1],log_tints[1],1.29)
        prev = rim
    # The outer chocks bite into the runners either side of the short stack.
    for side in (-1, 1):
        x = .779+side*.519
        for z in (.381,.753):
            box(x,.049,z,.147,.059,.139,post)
            beam((x-side*.067,.085,z),(x+side*.057,.193,z),.086,timber,1.42)


def deposit(kind):
    if kind != "lumber":
        lode(kind)
        if kind == "ore":
            exposed_ore()
        return
    first = len(faces)
    log_lot(-.702, -.246, 5, 1.19, .13, -.061)
    log_lot(.708, -.396, 5, .99, .125, .049)
    log_lot(.779, .562, 4, .578, .124, -.063)
    for _, tint, pigment in faces[first:]:
        if pigment == log_tints[1]:
            tint *= [1.71, 2.08, 2.47]
    # Waney slabs and dunnage, shifted by hand. Keep the centre of the apron low.
    for i in range(5):
        a = -.682+rand(-.078, .094)
        for j in range(2 if i < 4 else 1):
            box(a, .044+i*.067, .639+j*.169+rand(-.004, .004), rand(.91, 1.27),
                .067, .161, pick((plank, log_tints[2], heart)))
    for s in (-1, 1):
        for x, z, width in [(-.702, -.246, .65), (.708, -.396, .625), (.779, .562, .496)]:
            beam((x+s*(width+.035), .03, z), (x+s*(width+.059), rand(.51, .77), z+.057), .066, post)
    split_timber()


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


def roof_wear(points, tint, faction, ruined, gallery):
    """Distress the local canopy before fitting it to a mine. Shared scenery stays intact."""
    x, y, z = points.T
    eave = .907 if gallery else .933
    if faction == "inferno":
        # Taper one chimney and break the rim of the survivor on a wreck.
        height = np.clip((y-eave-.226)/.273, 0, 1)
        side = np.sign(x)
        flue = (np.abs(abs(x)-.286) < .16) & (np.abs(z+.141) < .16)
        x -= flue*height*(x-side*.286)*.19
        y -= flue*height*(np.where(x < -.27, .173, .043) if ruined else np.where(x < 0, .107, .022))
        soot = np.exp(-13*(abs(x)-.29)**2-6*(z+.28)**2)
        tint *= 1-.64*soot.mean()*np.clip((y.mean()-eave)*6, 0, 1)
        if ruined:
            y -= np.clip((z-.031)*3, 0, 1)*np.clip(y-eave, 0, .24)*.51
    elif faction == "stronghold" and ruined:
        # Let the loose front sheet hang from the ridge rather than hinge both halves evenly.
        drop = np.clip((z+.21)*2.8, 0, 1)*np.clip(-x*2, 0, 1)*np.clip((y-.71)*6, 0, 1)
        y -= .28*drop
        z += .081*drop
    elif faction == "swamp-bestiary":
        if gallery:
            y -= .056*np.clip((z-.245)*11, 0, 1)*(.5+.5*np.cos(31*x))
        else:
            tint *= [.52, .69, .47] if y.mean() < .42 else 1
    elif faction == "necropolis" and ruined:
        y -= np.clip((z-.019)*4, 0, 1)*np.clip((-x-.1)*3, 0, 1)*np.clip(y-eave, 0, .27)*.73
    elif faction == "academy" and ruined:
        y -= .084*((x < -.34) & (z > .52) & (y < .88))
        if x.mean() < -.17 and z.mean() > .31:
            tint *= [.42, .77, .64]
    return tint


def district_roof(faction, ruined, gallery):
    import industrial_parts
    part = industrial_parts.canopy(faction, ruined, gallery, mine=True)
    # Keep the mill's front posts behind the log ramp and its eaves inside the side bays.
    scale = np.ones(3) if gallery else np.array([.857, 1., .786])
    offset = np.zeros(3) if gallery else np.array([.089, 0., -.473])
    distress = faction in ("inferno", "stronghold") or (faction == "swamp-bestiary" and not ruined) or (
        ruined and (faction == "necropolis" or (faction == "academy" and not gallery)))
    for triangle in part.faces:
        corners = [part.vertices[i] for i in triangle]
        points = np.array([v[0] for v in corners])
        tint = np.mean([v[3] for v in corners], axis=0)
        finish = timber if tint[0] > tint[2]*2 else rock
        if distress:
            tint = roof_wear(points, tint, faction, ruined, gallery)
        faces.append((points*scale+offset, tint, finish))

    # Tie the roof to the lintel without bridging a missing bay in a wreck.
    if not ruined:
        kind = industrial_parts.STYLES[faction].crown
        x, y, z = (0, .907, .15) if gallery else (.089, .933, -.09)
        height = max(h for _, h in industrial_parts.profile(kind))
        state = rng.getstate()
        beam((x, y, z), (x, y+height-.026, z), .062, post)
        for side in (-1, 1):
            beam((x+side*.336, y, z), (x, y+height*.69, z), .046, timber)
        rng.setstate(state)


def pit_wreckage(faction):
    """Local material failures. All traces stop at the edge of the cart route."""
    if faction is None:
        for j in range(16):
            rubble(rand(.402, .67), .042, rand(.313, .694), rand(.073, .121), rand(.064, .182), pick(granite))
        for j in range(7):
            rubble(.324+.045*j, .088, rand(.57, .81), .053, .061, "ae5930")
    elif faction == "swamp-bestiary":
        for i in range(8):
            y = .821+i*.016
            beam((-.418, y+.061, .261), (.082+rand(-.087, .054), y-.036, .273), .022, pick((oak, post)))
            beam((.09+rand(-.024, .061), y-.083, .286), (.408, y-.247, .361), .018, timber)
        for x, y in ((-.287, .849), (-.107, .806), (.277, .617)):
            box(x, y, .302 if x > 0 else .265, .032, .151, .058, char)
    elif faction == "sylvan":
        beam((-.492, .979, .229), (-.28, .941, .326), .083, post)
        beam((-.28, .941, .326), (.044, 1.114, .346), .079, post)
        for i in range(4):
            beam((.021, 1.103+.011*i, .329+.012*i), (.147+.034*i, 1.161+.062*i, .414),
                 .024, plank if i%2 else char)
    elif faction == "dungeon":
        beam((-.239, .302, .003), (.226, .669, .013), .036, plank)
        beam((-.239, .302, .003), (-.04, .392, .031), .026, post)
        for i in range(15):
            rubble(-.36+.043*i, .105, .281+.019*i+rand(-.037, .037), .063, .045, pick(("ab734e", "794534")))


def mill_details(ruin, faction):
    if ruin and faction == "swamp-bestiary":
        # A section of reed roof caught across the two crossed logs.
        for i in range(12):
            z = -.302+i*.045
            beam((.812, .943-.19*z, z), (1.13, .994-.236*z, z), .046, pick(roof_oak))
            beam((1.13, .994-.236*z, z), (rand(1.322, 1.427), .743-.128*z, z+.047), .033, plank)
        for x, h in ((.923, .987), (1.173, .975)):
            beam((x, h+.062, -.301), (x, h-.027, .198), .032, char)
        for j in range(14):
            x = -.404+j*.031
            h = 1.401-.784*abs(x-.089)
            beam((x, h, -.031), (x+.014, h-rand(.076, .206), .047), .014, pick((plank, timber)))
    elif not ruin and faction == "sylvan":
        for s in (-1, 1):
            x = .089+s*.505
            beam((x, .54, -.089), (x-s*.082, .818, -.012), .072, char)
            beam((x-s*.082, .818, -.012), (x-s*.246, .981, .046), .064, timber)
            for j in range(3):
                h = .232+j*.216
                beam((-.072+s*.38, h, .187), (-.072+s*(.373+.031*sin(6*j)), h+.021, .716), .041, bark)
    elif not ruin and faction == "dungeon":
        for s in (-1, 1):
            box(-.09+s*.227, .139, .846, .083, .039, .179, iron)
            box(-.09+s*.227, .132, .931, .086, .073, .018, iron)
    elif not ruin and faction == "haven":
        for j in range(17):
            beam((rand(-.19, .017), .70, .313+.019*j),
                 (rand(.019, .064), .701, .33+.019*j), .009, plank)


def work_details(gallery, ruin, faction):
    """Roof fastenings and contact details, added after the seeded tool and cargo layout."""
    x, y, front = (0., .907, .286) if gallery else (.089, .933, .017)
    if faction == "academy" and gallery:
        # Two narrow trails of copper salts on the left springer.
        for u, h in ((-.522, .431), (-.477, .321)):
            face([(u, .942-h, .255), (u+.029, .942, .255), (u-.018, .942, .255)], "51786d")
    elif faction == "necropolis" and gallery and not ruin:
        for side in (-1, 1):
            beam((side*.277, 1.261, -.453), (side*.277, 1.261, .286), .028, "bac2c8")
            for j in range(3):
                z = .194+.246*j
                box(side*.242, .134, z, .028, .004, .226, "bfc8d0")
    elif faction == "inferno":
        for side in (-1, 1):
            if ruin and side == 1:
                # The missing flue rests across the collapsed feed platform.
                if not gallery:
                    strip((-.36, .59, .611), (.119, .419, .698), "3e3734",
                          [(0, .123), (.24, .117), (.94, .102), (1, .128)], 7, rough=.09)
                continue
            u, v = (side*.286, -.141) if gallery else (x+side*.245, -.584)
            for i in range(4):
                a = tau*i/4
                box(u+.124*cos(a), y+.191, v+.124*sin(a), .11 if i%2 == 0 else .19,
                    .055 if not ruin else .04+.014*i, .19 if i%2 == 0 else .11, granite[i], .054)
    elif faction == "stronghold":
        if ruin:
            beam((x-.51, y-.131, front), (x+.08, y+.305, front), .071, char)
            box(x-.113, y+.105, front+.015, .099, .088, .067, iron)
        else:
            for s in (-1, 1):
                beam((x+s*.512, y-.101, front), (x, y+.213, front), .091, post)
                for j in range(3):
                    u = x+s*(.328+.042*j)
                    box(u, y-.069-.024*j, front, .027, .147, .117, iron)
            if not gallery:
                for i in range(17):
                    rubble(rand(.323, .591), .049, rand(.161, .818), .044, .034, plank)
    elif faction == "necropolis":
        if ruin:
            beam((x-.412, y+.025, front+.041), (x-.126, y+.279, front-.102), .067, char)
            box(x-.27, y+.042, front+.01, .223, .103, .167, limestone[1], .092)
        elif not gallery:
            # A recessed lancet in the end wall, clear of the moving saw.
            box(x, y+.015, front, .194, .192, .062, "231e24")
            for s in (-1, 1):
                beam((x+s*.088, y+.169, front+.033), (x, y+.296, front+.033), .042, shale)
            box(-1.006, 1.032, .494, .543, .049, .064, char)
    elif faction == "academy" and not ruin and not gallery:
        box(x, 1.411, -.441, .134, .071, .572, char)
        box(x, 1.481, -.441, .188, .041, .634, "65857b")
        for i in range(4):
            box(x, 1.41, -.698+.17*i, .151, .076, .032, iron)
    elif faction == "swamp-bestiary":
        for s in (-1, 1):
            for j in range(4):
                h = .232+.034*j
                u = x+s*(.546 if gallery else .553)
                v = .15 if gallery else -.09
                rod((u, h, v), (u, h+.026, v), .088, char if gallery else moss[j%3], 7)
    elif not faction:
        if gallery:
            for s in (-1, 1):
                beam((.433*s, .662, -.054), (.217*s, .867, -.054), .053, iron)
                for j in range(5):
                    z = .597+.062*j
                    for side in (-1, 1):
                        box(.242*s+.065*side, .046, z, .069, .044+.009*j, .064, sand, .056)
        else:
            for s in (-1, 1):
                beam((.104+s*.49, .821, .185), (.104-s*.419, .969, .183), .044, post)
            box(.104, .939, .221, 1.136, .047, .134, timber)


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
            if faction and part in (saw_shed, saw_bench, timber_rack, timber_stock,
                                    ore_portal, ore_track, ore_workshop, ore_stock):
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
        if kind in ("ore", "lumber") and (not ruined or faction in ("inferno", "stronghold", "necropolis")):
            work_details(kind == "ore", ruined, faction)
        if kind == "ore" and ruined:
            pit_wreckage(faction)
        if kind == "lumber":
            mill_details(ruined, faction)
    if kind == "sulfur":
        if stage == "deposit":
            vents = [(-.73, .68, -.31), (.54, .42, .12)]
        else:
            vents = [(-.67, .67, -.38), (-.21, .34, .09)]
        for i, vent in enumerate(vents):
            air("vapor" if stage == "active" else "trace", *vent, count=6, offset=i)


def obelisk():
    rng.seed("wayfinding")
    # A compact eight-point wayfinder, with the sight centred above the compass plinth.
    z0 = 0
    masonry = ("7b786e", "969087", "777078", "a0917a")
    # Tapered voussoirs follow the step curve. Spalls cut into the exposed
    # lip of each block, leaving a dark joint and a lighter broken face.
    for j in range(3):
        radius = .401-j*.064
        y = .091*j
        for i in range(12):
            t = (i+j*.5)*tau/12
            tint = rng.choice(masonry)
            outer = radius+rand(.062, .087)
            chip = rand(.012, .048)
            def tread(height, lip, trim):
                angles = (t-.25+trim, t-.105, t+.25-trim)
                radii = (outer-lip-chip, outer-lip, outer-lip)
                return [(r*cos(a), y+height, z0+r*sin(a)) for a,r in
                        [*zip(angles, radii), (angles[2], radius-.082), (angles[0], radius-.082)]]
            bottom = tread(0, .008, 0)
            rim = tread(rand(.059, .078), 0, .003)
            top = tread(rand(.086, .097), rand(.014, .03), .025)
            for low, high, value in ((bottom, rim, .73), (rim, top, 1.04)):
                for k in range(5):
                    face([low[k-1], high[k-1], high[k], low[k]], tint, value*rand(.88, 1.10))
            face(top[::-1], tint, rand(.94, 1.12))
            face(bottom, tint, .62)
    rod((0, .01, z0), (0, .265, z0), .258, shale, 12)
    for i in range(8):
        t = tau*i/8
        x, z = cos(t), sin(t)
        if i%2:
            # Low, fractured corner buttresses and moss at the drip line.
            for j in range(3):
                w = .197-.022*j
                box(.347*x, j*.099, .347*z, w, .102, w, rng.choice(masonry), .026)
            for j in range(3):
                a = t+rand(-.34,.34)
                u, v = .443*cos(a), .443*sin(a)
                rubble(u, 0, v, rand(.034,.059), rand(.057,.145), rng.choice(masonry))
                stone(u*.96, .081, v*.96, .041, .049, rng.choice(("64683c","51562d")), n=5)
        else:
            beam((.361*x,.105,.361*z),(.442*x,.105,.442*z),.015,"baac91",2.1)

    # Chamfers on the taper catch narrow highlights along the dark shaft.
    def ring(y, r):
        w = r*.78
        return [(x, y, z0+z) for x, z in
                ((w,r),(r,w),(r,-w),(w,-r),(-w,-r),(-r,-w),(-r,w),(-w,r))]
    def course(lo, hi, base, top, tint, carved=False):
        a, b = ring(lo, base), ring(hi, top)
        for j in range(8):
            if not carved or j%2:
                face([a[j-1], a[j], b[j], b[j-1]], tint, rand(.89, 1.08))
                continue
            # Cut an arched channel directly into each broad face. The bronze index
            # lies at the bottom of the channel and cannot catch light like a stud.
            previous = None
            for height, aperture in ((0, 0), (.135, .53), (.65, .49), (.84, .32), (1, 0)):
                def point(u, depth=0):
                    r = base+(top-base)*height
                    if not aperture:
                        depth = 0
                    t = (j+2)*tau/8
                    return ((r-depth)*cos(t)+r*u*sin(t), lo+height*(hi-lo),
                            (r-depth)*sin(t)-r*u*cos(t))
                inset = min(aperture, .12)
                line = min(.065, aperture-inset)
                row = [point(-.78), point(-aperture), point(inset-aperture, .038),
                       point(-line, .038), point(line, .038), point(aperture-inset, .038),
                       point(aperture), point(.78)]
                if previous:
                    for k, finish in enumerate((tint, "ad9f89", "363238", brass, "363238", "5a5756", tint)):
                        face([previous[k], previous[k+1], row[k+1], row[k]], finish)
                previous = row
        face(b, tint, 1.15)
        face(a[::-1], tint, .72)
    course(.257, .323, .264, .25, "817970")
    course(.321, .397, .242, .209, "46454b")
    course(.393, .443, .225, .217, "978e80")
    for lo, hi, tint in ((.442, .886, "848281"), (.886, 1.317, "918f86"), (1.317, 1.697, "99998e")):
        r, s = (.20-(y-.442)*(.072/1.255) for y in (lo, hi))
        course(lo, lo+.013, r-.012, r, "333337")
        course(lo+.013, hi-.012, r, s, tint, carved=True)
        course(hi-.012, hi, s, s-.012, "626263")
    course(1.69, 1.747, .138, .151, "978e80")
    # Keep the worn limestone tip light against the road and dark trees.
    course(1.747, 1.792, .123, .122, "242827")
    course(1.792, 1.834, .168, .17, "43695f")
    course(1.834, 1.867, .17, .14, "c4ae80")
    course(1.867, 2.062, .14, .003, "f2d89e")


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


def workshop_finish(name, faction, positions, finishes, colors):
    """Local stains on the static work surfaces. Leave the rig and air markers untouched."""
    x, y, z = np.moveaxis(positions, 2, 0)
    if name == "object_mine_ore" and faction == "academy":
        # Four transverse copper seams. Keep a glint on the crest of each rib.
        seam = np.abs(np.sin((z+.471)*tau*2/.757))
        arch = (y > .905) & (np.abs(x) < .689) & (z > -.529) & (z < .326)
        edge = np.clip((.65-seam)*2, 0, 1)*arch
        colors *= 1+edge[:, :, None]*[-.52, -.11, .13]
    elif name == "object_mine_mercury":
        # The fire mouths below and the flue above darken a common strip of brick.
        smoke = np.exp(-14*(x-1.11+.08*np.sin(9*y+4*z))**2)*np.clip(2*y, 0, 1)
        colors[finishes == "Weathered"] *= (1-.61*smoke[finishes == "Weathered"])[:, :, None]
        colors[finishes == "metal"] *= [.54, .62, .68]
        colors[finishes == "Alloy"] *= [.69, .79, .76]
    elif name == "object_mine_lumber" and faction in ("sylvan", "haven", "dungeon"):
        # Keep pale ends beside the worn central runner.
        wear = np.exp(-((x+.078)/.242)**4)*np.clip(3*(z-.166), 0, 1)
        colors[finishes == "timber"] *= (1-.29*wear[finishes == "timber"])[:, :, None]
        if faction == "dungeon":
            roof = (y > .964) & (z < .063) & (colors[:, :, 2] > colors[:, :, 1]*1.12)
            colors[roof] *= [.71, .84, .76]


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
    if np.any(span > ([1, 2.1, 1] if monument else [3, 1.6, 2])):
        raise ValueError(f"{name}: footprint exceeded {span}")
    mid = p.min(axis=(0, 1)) + span / 2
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
        elif name.startswith("object_mine_"):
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
            if name == "object_mine_lumber" and faction in (None, "academy", "stronghold", "inferno",
                                                            "necropolis", "swamp-bestiary"):
                # Vertical stains follow the roof drip edge and recede at the fresh cut ends.
                x, y, z = np.moveaxis(p[lumber], 2, 0)
                drip = np.exp(-15*(z-.31)**2)*(.6+.4*np.cos(18*x+3*y))
                colors[lumber] *= (1-.42*drip-.21*np.clip(1-2*y, 0, 1))[:, :, None]
            if name == "object_mine_abandoned_lumber" and faction == "stronghold":
                x, y, z = np.moveaxis(p[lumber], 2, 0)
                wet = np.clip((x-.51)*5, 0, 1)*np.exp(-2*(z+.28)**2)
                colors[lumber] *= (1-.58*wet)[:, :, None]
    workshop_finish(name, faction, p, finishes, colors)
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
