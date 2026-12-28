"""Bind-space material coordinates and local occlusion for portrait-painted skins."""
import csv
from functools import cache
from pathlib import Path

import numpy as np

from skin import BELT, BOOT, CLOTH, METAL, SKIN, WOOD, colour


def occlusion(points, faces, normals):
    """Voxelise the rest surface and sample outward visibility on a Fibonacci sphere."""
    # Do this once offline. Short rays emphasise seams, collars and overlapping
    # feathers, without baking the silhouette of a moving weapon into the chest.
    xyz = (points - points.min(0)) * 144 + 18
    volume = np.zeros(np.ceil(xyz.max(0)+20).astype(int), dtype=bool)
    a, b, c = xyz[faces].transpose(1, 0, 2)
    span = np.maximum.reduce([np.linalg.norm(edge, axis=1) for edge in (a-b, b-c, c-a)])
    # Subdivide each triangle according to its longest edge.
    for exponent in range(int(np.ceil(np.log2(span.max())))+1):
        n = 2 ** exponent
        mask = (span <= n) & ((span > n/2) | (n == 1))
        if not mask.any():
            continue
        i, j = np.tril_indices(n+1)
        u, v = (n-i) / n, j / n
        samples = (a[mask, None] + (b-a)[mask, None]*u[:, None]
                   + (c-a)[mask, None]*v[:, None])
        volume[tuple(np.rint(samples).astype(int).reshape(-1, 3).T)] = True
    z = (np.arange(64) + .5)/32 - 1
    t = np.arange(64) * 2.39996323
    r = np.sqrt(1-z*z)
    rays = np.column_stack((r*np.cos(t), r*np.sin(t), z))
    cosine = np.maximum(0, (normals[:, None, :]*rays).sum(2))
    hits = np.zeros_like(cosine)
    origin = (xyz + 1.24*normals)[:, None]
    for distance in (2, 3, 4, 5, 6, 8, 10, 12, 15):
        sample = np.rint(origin + distance*rays).astype(int)
        blocked = volume[tuple(sample.transpose(2, 0, 1))]
        hits = np.maximum(hits, blocked * (1-distance/18))
    return (cosine*hits).sum(1)/cosine.sum(1)


@cache
def portrait_panels():
    with Path(__file__).with_name('panels.csv').open(encoding='utf-8', newline='') as f:
        return {r['portrait']: int(r['slot']) for r in csv.DictReader(f)
                if int(r['slot']) < 36 or 56 <= int(r['slot']) < 115}


def dress(m, faction):
    slot = portrait_panels().get(f'{faction}.{m.name}')
    tailored = slot is not None
    m.angle_normals = tailored
    xyz = np.asarray(m.xyz)
    triangles = np.asarray(m.tris)
    n = m.normals()
    if not np.isfinite(n).all():
        raise ValueError(f'{m.name}: invalid bind normals')
    shade = occlusion(xyz, triangles, n)
    paint = np.asarray(m.colours)
    # Store rest depth so the weave stays fixed to the skin while a joint turns.
    m.uv = xyz[:, :2].copy()
    styles = np.array([s[0] for s in m.finish])
    def matches(code):
        return np.isclose(paint, colour(code)).all(axis=1)
    fabric = styles == CLOTH
    styles[fabric & matches(SKIN)] = 10
    styles[fabric & matches(BELT)] = 7
    styles[fabric & matches(BOOT)] = 14 if faction == 'haven' else 7
    styles[fabric & matches(WOOD)] = 6
    if m.name == 'monk':
        styles[(styles == CLOTH) & (paint[:, 0] > .07)] = 15
    # Change finish on complete primitives only. Never interpolate different
    # atlas indices across gradients painted into a ring.
    original = np.array([s[0] for s in m.finish])
    mixed = np.ptp(styles[triangles], axis=1) != 0
    while mixed.any():
        idx = triangles[mixed].ravel()
        if np.any(np.ptp(original[triangles[mixed]], axis=1)):
            raise ValueError(f'{m.name}: a face crosses material slots')
        styles[idx] = original[idx]
        mixed = np.ptp(styles[triangles], axis=1) != 0
    mapped = np.array([len(recipe) == 3 for recipe in m.finish])
    for i, recipe in enumerate(m.finish):
        if len(recipe) == 3:
            m.uv[i] = recipe[1:]
    if faction == 'conflux':
        # Keep the actual sparks separate from the luminous bodies.
        if m.name in ('fire-spirit', 'fire-elemental'):
            styles[(styles == CLOTH) | (styles == 10)] = 18
        elif m.name in ('void-elemental', 'energy-elemental'):
            styles[(styles == CLOTH) | (styles == 10)] = 19
    if styles.min() < 0 or styles.max() > (22 if faction == 'haven' else 19) or np.max(xyz[:, 2]) >= 2:
        raise ValueError(f'{m.name}: finish or rest depth outside the livery range')
    m.finish = np.column_stack((styles, xyz[:, 2]-3))
    # Cool dark iron, tarnished brass, tawny linen and umber in the folds.
    metal = (styles == METAL) | (styles == 13)
    if m.name in ('champion', 'paladin', 'sacred-warrior', 'radiant-spirit', 'seraph'):
        m.finish[metal, 0] = 13
    brass = metal & (paint[:, 0] > 1.25*paint[:, 2])
    paint[metal & ~brass] *= [.66, .64, .6]
    paint[brass] *= [.84, .74, .66]
    paint[fabric] *= [.91, .87, .84]
    paint[styles == 5] *= [1.48, 1.22, 1.0]
    paint[styles == 3] = 1
    if faction != 'haven':
        # All palettes use the same local finish codes. Keep an offset of
        # 32 per palette so cylindrical UVs (16, 17) have separate codes.
        m.finish[(styles == 16) & mapped, 0] = 17
        if faction in ('sylvan', 'academy'):
            palette = 1
        elif faction in ('necropolis', 'dungeon', 'inferno') or m.name in (
                'black-dragon', 'specter', 'banshee', 'mummy', 'lich-dragon',
                'gog', 'magog', 'breeder', 'fel-breeder', 'efreet', 'golden-golem'):
            palette = 2
        else:
            palette = 3
        m.finish[:, 0] += 32 * palette
        if faction == 'inferno':
            paint[styles == 10] *= [.79, .71, .67]
        if m.name in ('fire-bird', 'phoenix'):
            paint[styles == 2] *= [.88, .68, .47]
            paint[styles == 11] *= [1.32, .76, .46] if m.name == 'phoenix' else [1.14, .78, .68]
        if m.name in ('moon-doe', 'snow-maiden', 'enchantress'):
            paint[fabric] *= [1, 1.12, 1.23]
    # Contact occlusion, a warm reflected undertone and a darker lower hem.
    light = (.74 + .26*np.clip(xyz[:, 1]*1.65, 0, 1)) * (.9+.1*n[:, 1])
    paint *= light[:, None] * np.exp(-shade[:, None]*[1.9, 2.2, 2.35])
    if tailored:
        # Keep the integer codes exact even in half precision. The first four
        # positive groups are shared palettes. The next bank uses negative U.
        local = m.finish[:, 0] % 32
        m.finish[:, 0] = local + 128 + slot*32 if slot < 36 else -(local + (slot-55)*32)
        # Cool crevices and amber edge wear, with less saturation in old brass.
        paint *= np.exp(-shade[:, None]*[.74, .55, .42])
        paint[brass] *= [.88, .91, 1.06]
        paint[styles == 3] = np.exp(-shade[styles == 3, None] * 2.1)
    m.colours = np.clip(paint, 0, 1)
