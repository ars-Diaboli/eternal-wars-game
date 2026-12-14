"""Build the original mine, deposit and obelisk GLBs. Requires Python 3.11+ and NumPy.

Run python tools/mine-models.py .shots/mines48/objects and inspect the output before copying it
into models/objects. Coordinates are glTF Y-up, +Z front. One unit per tile, entrance at the front.
"""
import argparse
import json
import random
import struct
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


def scaffold(ruin):
    x, z = -.89, -.54
    height = .84 if ruin else 1.21
    for side in (-1, 1):
        for d in (-1, 1):
            beam((x+side*.33, .05, z+d*.28), (x+side*.13, height, z+d*.16), .09, wood)
        beam((x-.27, .46, z+side*.24), (x+.15, height, z+side*.16), .062, oak)
        beam((x-.29, height-.06, z+side*.16), (x+.29, height-.06, z+side*.16), .1, bark)
    if ruin:
        wheel(-1.07, .23, .04, .22, axis=1)
        beam((-1.12, .8, z), (-.42, .09, .16), .11, bark)
    else:
        wheel(x, height, z, .32, 20)
        rod((x, height, z-.26), (x, height, z+.26), .05, brass)
        for dx in (-.03, .03):
            rod((x+.28+dx, height+.12, z), (0, .48, -.12), .012, coal)
        for i in range(6):
            beam((x-.17, .55+i*.105, z+.23), (x+.18, .55+i*.105, z+.23), .034, oak)


def roof(x, z, width, depth, h, ruin, c):
    for side in (-1, 1):
        for d in (-1, 1):
            beam((x+side*width*.42, 0, z+d*depth*.45), (x+side*width*.42, h, z+d*depth*.45), .08, bark)
        beam((x+side*width*.44, h-.06, z-depth*.55), (x+side*width*.44, h-.06, z+depth*.55), .074, wood)
        for i in range(9):
            if ruin and rng.random() < .49:
                continue
            offset = z+depth*(i-4)/8
            beam((x, h+.29, offset), (x+side*width*.55, h+rand(-.03, .02), offset), depth*.059, c, 2.25)
    beam((x, h+.31, z-depth*.57), (x, h+.31, z+depth*.57), .065, oak)


def kiln(x, z, ruin, tall=False):
    for j in range(6 if tall else 4):
        r = .26 - .023*j
        for i in range(12):
            if (j < 2 and i in (2, 3, 4)) or (ruin and j >= 3 and i % 3):
                continue
            t = (i+j*.5)*tau/12

            def pos(a):
                return x+r*cos(a), .077+j*.117, z+r*sin(a)
            beam(pos(t-.246), pos(t+.246), .114, rng.choice([rock, shale, sand]), 1.2)
    rod((x, .035, z), (x, .16, z), .22, coal)
    if not ruin:
        rod((x, .21, z), (x, .265, z), .18, "ff6927", 10)
        for i in range(12):
            stone(x+rand(-.10, .10), .12, z+rand(.09, .22), .045, .066, "ff6927", n=5)
        if tall:
            strip((x, .61, z), (x, 1.44, z), bark, [(0, .17), (.84, .103), (.88, .14), (1, .14)], 10)
            for y in (.78, 1.12, 1.37):
                rod((x, y, z), (x, y+.05, z), .152 if y > 1.3 else .166-(y-.61)*.074, iron, 10)


def logs(x, z, rows, ruin):
    for j in range(rows):
        for i in range(rows-j):
            y = .098 + .158*j
            px = x+(i-(rows-j-1)/2)*.178
            end = z+.29+rand(-.07, .07)
            rod((px, y, z-.32), (px, y, end), .092, bark if ruin else wood, 9)
            rod((px, y, end), (px, y, end+.008), .076, oak, 9)
            rod((px, y, end+.008), (px, y, end+.012), .044, wood, 8)
    if not ruin:
        for pz in (z-.17, z+.16):
            for side in (-1, 1):
                rod((x+side*.093*rows, .04, pz), (x, .18*rows, pz), .016, iron)


def cart(x, z, kind, ruin):
    for side in (-1, 1):
        wheel(x+side*.25, .15, z, .14, 10, 1, 6)
        for i in range(3):
            y = .2+i*.079
            if ruin and i == 2:
                break
            beam((x+side*.2, y, z-.28), (x+side*.2, y, z+.28), .077, wood, .52)
            beam((x-.22, y, z+side*.25), (x+.22, y, z+side*.25), .077, oak, .5)
        for d in (-1, 1):
            beam((x+side*.21, .13, z+d*.255), (x+side*.21, .44, z+d*.255), .042, iron)
    for i in range(5):
        beam((x-.16+i*.08, .14, z-.25), (x-.16+i*.08, .14, z+.25), .08, bark)
    if not ruin:
        rod((x, .18, z), (x, .36, z), .194, shale)
        for i in range(15):
            stone(x+rand(-.15, .15), .345, z+rand(-.17, .17), .069, rand(.09, .17), ore[kind], n=5)


def resource(kind, x, z, size, base=0):
    c = ore[kind]
    if kind == "crystal":
        for i in range(7):
            t = i*tau/7
            a = (x+.12*size*cos(t), base, z+.11*size*sin(t))
            b = (x+.24*size*cos(t), base+size*rand(.27, .64), z+.23*size*sin(t))
            strip(a, b, c, [(0, .095*size), (.74, .084*size), (1, .009*size)], 6, t)
    else:
        stone(x, base, z, .30*size, .24*size, c)
        for i in range(16):
            t = i*tau/16
            d = rand(.08, .27)*size
            stone(x+d*cos(t), base+.2*size-.65*d, z+d*sin(t), size*rand(.05, .12), .14*size, c, n=5)


def mine(kind, stage):
    ruin = stage == "abandoned"
    raw = stage == "deposit"
    mining = kind in ("ore", "gold", "crystal")
    # Keep the seam and the outline the same across all three stages.
    rng.seed(kind)
    # Three shallow, intersecting gravel beds join the parts, tapering to broken edges.
    for x, z, w, d in [(0, -.46, 1.39, .46), (-.98, .06, .47, .86), (.98, .06, .47, .86)]:
        strip((x, 0, z), (x, .069, z), sand, [(0, 1.02*w), (.56, w), (1, .81*w)], 18, rough=.019, aspect=d/w)
        for i in range(18):
            angle = tau*i/18
            stone(x+.86*w*cos(angle), .014, z+.91*d*sin(angle), rand(.025, .079), rand(.054, .128),
                  rng.choice([rock, shale, sand]), n=5)
    for i in range(32):
        x = rand(-1.22, 1.22)
        z = rand(-.76, -.55) if abs(x) < .68 else rand(-.76, .70)
        stone(x, 0, z, rand(.16, .23), rand(.05, .13), sand, n=6)
    for i in range(40):
        x = rand(-1.32, 1.32)
        z = rand(-.84, .85)
        if abs(x) > .55 or z < -.22:
            stone(x, 0, z, rand(.04, .10), rand(.068, .135), rng.choice([shale, sand, rock]), n=5)
    if kind != "lumber":
        for i in range(19):
            x = -1.05+i*.117
            height = rand(.39, .57) if abs(x) < .85 else rand(.18, .48)
            stone(x, 0, rand(-.68, -.52), .339, height, rock if kind != "sulfur" else sand)
        for i in range(10):
            stone(rand(.66, 1.14), 0, rand(-.56, -.30), .26, rand(.37, .65), shale)
        resource(kind, .89, -.34, .89, .48 if kind != "crystal" else .27)
        resource(kind, 1.02, .16, .79)
        for i in range(14):
            stone(rand(.55, 1.09), .31, rand(-.27, -.15), .085, .17, ore[kind], n=5)
    else:
        logs(1, -.53, 4, ruin)
        logs(.96, .41, 4, ruin)
    if raw:
        if kind == "lumber":
            logs(-.94, -.44, 5, False)
            logs(-1, .37, 4, False)
        else:
            for x, z in [(-.99, -.29), (-1, .41), (.985, .50)]:
                resource(kind, x, z, 1.05)
            for i in range(14):
                x = -.58+.065*i
                stone(x, .32, -.43, .129, rand(.20, .29), ore[kind], n=6)
        for x, z in [(-1.21, .06), (.72, .78), (-.73, .71)]:
            beam((x, 0, z), (x+.043, .41, z), .045)
            rod((x+.036, .31, z), (x+.04, .39, z), .044, "bd4936")
        beam((-.81, .18, -.31), (-.68, .54, -.22), .048, oak)
        rod((-.85, .58, -.2), (-.51, .49, -.24), .039, iron)
        return
    if mining:
        scaffold(ruin)
        # Recessed mouth with receding lintels, sill and spike heads.
        beam((-.26, .25, -.219), (.26, .25, -.219), .495, "100e14", .22)
        for k in range(3):
            z = -.227+.05*k
            for side in (-1, 1):
                beam((side*.238, .02, z), (side*.206, .48, z), .084, bark if k < 2 else wood)
                rod((side*.22, .47, z), (side*.22, .47, z+.06), .022, iron)
            beam((-.318, .51, z), (.318, .51, z), .091, wood if k < 2 else oak)
        for i in range(9):
            if ruin and i in (3, 6, 7):
                continue
            z = -.11+i*.131
            beam((-.26, .033, z), (.26, .033, z), .053, wood)
        for x in (-.146, .146):
            rod((x, .074, -.20), (x if not ruin else x*1.35, .074, .927), .018, iron, 5)
        if ruin:
            for i in range(3):
                beam((-.26, .09+i*.12, -.062), (.24, .23+i*.105, -.062), .085, bark, .47)
        cart(.89, .59, kind, ruin)
        if kind == "ore":
            kiln(-.99, .53, ruin)
        elif kind == "gold":
            for j in range(3):
                for i in range(4-j):
                    x = -1.24+i*.15+j*.075
                    beam((x, .09+.099*j, .33), (x, .09+.099*j, .72), .138, brass if ruin else ore[kind], .69)
            for x in (-1.29, -.73):
                beam((x, 0, .51), (x, .08, .51), .12, bark, 5)
        else:
            resource(kind, -.96, .5, 1.13)
    elif kind == "lumber":
        roof(-.97, -.47, .77, .78, .62 if ruin else .97, ruin, "7b4740")
        wheel(-.97, .412, .362, .38, 24, 1)
        for i in range(16):
            t = i*tau/16
            y, z = .412+.38*sin(t), .362+.38*cos(t)
            beam((-1.15, y, z), (-.79, y, z), .085, wood)
        for i in range(7):
            x = -.49+i*.154
            beam((x, .085, -.79), (x, .085, -.04), .074, oak, 2.03)
    elif kind == "mercury":
        kiln(-1.02, -.52, ruin, True)
        roof(.99, -.51, .78, .72, .69, ruin, "457a75")
        for x, z in [(-1.12, .42), (-.77, .67), (.91, .53), (1.21, .71)]:
            strip((x, 0, z), (x, .53, z), "86a8b9", [(0, .13), (.44, .16), (.72, .108), (.84, .059), (1, .062)], 12)
            rod((x, .19, z), (x, .239, z), .166, brass, 12)
            rod((x, .51, z), (x, .58, z), .066, "d9f6ff")
            rod((x, .58, z), (x, .62, z), .071, brass)
        if not ruin:
            for x, z in [(-1.12, .42), (-.77, .67)]:
                rod((-1.02, .79, -.49), (x, .603, z), .032, brass)
    else:
        kiln(-.91, -.52, ruin)
        for x, z in [(-1, .48), (.94, .58)]:
            for i in range(15):
                stone(x+.29*cos(i*tau/15), 0, z+.29*sin(i*tau/15), .085, .245, shale, n=5)
            rod((x, .045, z), (x, .129, z), .27, ore[kind], 18)
            resource(kind, x, z, .61, .123)
        roof(.99, -.44, .78, .74, .72, ruin, "826244")
    if ruin:
        for i in range(8):
            x = rng.choice([-1, 1])*rand(.68, 1.09)
            z = rand(.02, .57)
            beam((x, .085, z), (x+rand(-.19, .18), rand(.12, .28), z+.29), .061, bark)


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


def export(folder, name):
    # Split the corners where the normal or the planar UV projection changes.
    triangles, colors, metal = [], [], []
    for poly, tint, finish in faces:
        for i in range(1, len(poly)-1):
            triangles.append((poly[0], poly[i], poly[i+1]))
            colors.append(tint)
            metal.append(finish in {iron, brass, "d9f6ff", ore["gold"]})
    p = np.array(triangles)
    if name != "object_obelisk":
        # Set the tunnel face back from the hero's cell even after engine recentring.
        x, y, z = np.moveaxis(p, 2, 0)
        centre = np.abs(x) < .525
        z[centre & (y > .15) & (z > -.088)] = -.088
        y[centre] = np.minimum(y[centre], .585)
    ns = np.cross(p[:, 1]-p[:, 0], p[:, 2]-p[:, 0])
    valid = np.linalg.norm(ns, axis=1) > 1e-8
    ns, p, colors, metal = ns[valid], p[valid], np.array(colors)[valid], np.array(metal)[valid]
    # Reproduce the renderer's centring and reject invalid geometry before writing it.
    span = np.ptp(p, axis=(0, 1))
    monument = name == "object_obelisk"
    if np.any(span > ([1, 2.1, 2] if monument else [3, 1.6, 2])):
        raise ValueError(f"{name}: footprint exceeded {span}")
    mid = p.min(axis=(0, 1)) + span / 2
    centre = p[np.abs(p[:, :, 0] - mid[0]) < .5]
    if centre[centre[:, 2] > mid[2], 1].max(initial=0) > .15:
        raise ValueError(f"{name}: entrance obstructed")
    if not monument and (centre[:, 1].max(initial=0) > .6 or not 4000 <= len(p) <= 10000):
        raise ValueError(f"{name}: check banner clearance or triangle budget")
    ns /= np.linalg.norm(ns, axis=1, keepdims=True)
    colors *= (.81 + .19*ns[:, 1, None])
    colors = colors[:, None, :] * np.clip(.63+2*p[:, :, 1, None], .52, 1.15)
    axis = np.argmax(abs(ns), axis=1)
    uv = np.take_along_axis(p, ((axis[:, None, None]+np.array([1, 2])) % 3), 2)
    uv *= 1.6
    doc = dict(asset={"version": "2.0", "generator": "Eternal Wars mine-models"}, nodes=[dict(mesh=0, name=name)],
               scenes=[dict(nodes=[0])], scene=0, accessors=[], bufferViews=[], materials=[], meshes=[dict(primitives=[])],
               textures=[dict(source=i) for i in range(3)],
               images=[dict(uri=f"textures/object_quarry_{s}.png") for s in ("stone", "normal", "orm")])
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

    for metallic in (False, True):
        mask = metal == metallic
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
        pbr = dict(baseColorTexture=dict(index=0), metallicRoughnessTexture=dict(index=2),
                   metallicFactor=.57 if metallic else .01, roughnessFactor=.48 if metallic else .94)
        doc["materials"].append(dict(name="Alloy" if metallic else "Weathered", pbrMetallicRoughness=pbr,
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
    for kind in ore:
        for stage, prefix in [("active", "mine"), ("abandoned", "mine_abandoned"), ("deposit", "deposit")]:
            mine(kind, stage)
            export(folder, f"object_{prefix}_{kind}")
    obelisk()
    export(folder, "object_obelisk")
