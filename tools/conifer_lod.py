"""Visible conifer card reductions for reviewed two-strip canopies."""
import math

import numpy as np
from PIL import Image, ImageDraw


CONIFERS = {"tree_eastern_hemlock", "tree_engelmann_spruce", "tree_subalpine_fir"}


def card_errors(points, uv, cards):
    # Same interpolation check as LeafShadowLod.Error. Fourth component
    # bounds displacement from the common tree gust and rider impulse.
    a, b, l, r, c, d = cards[:, [0, 4, 2, 1, 11, 8]].T
    if not np.array_equal(cards, np.array([a, r, l, a, b, r, l, r, d, l, d, c]).T):
        raise ValueError("unexpected conifer card topology")
    x, y = uv.T
    valid = ((x[a] != x[b]) & (x[a] == x[l]) & (x[l] == x[c]) & (x[b] == x[r]) &
             (x[r] == x[d]) & (y[a] == y[b]) & (y[l] == y[r]) & (y[c] == y[d]) &
             (y[a] != y[c]))
    if not valid.all():
        raise ValueError("unexpected conifer card UVs")
    t = ((y[l] - y[a]) / (y[c] - y[a]))[:, None]
    if not ((t > 0) & (t < 1)).all():
        raise ValueError("invalid card midpoint")

    def error(left, right):
        delta = left * (1 - t) + right * t
        return np.linalg.norm(delta[:, :3], axis=1) + abs(delta[:, 3])

    return np.maximum.reduce([error(points[l] - points[a], points[l] - points[c]),
                              error(points[r] - points[b], points[r] - points[d]),
                              error(points[l] - points[a], points[r] - points[d])])


def overlap(points, cards, side):
    # Estimate overlap from front to back in the original canopy, including
    # each card's tips. Check the actual cutout masks in the renderer.
    scores = np.full(len(cards), 65535, dtype=np.int32)
    for view in range(9):
        yaw = view * math.pi / 4
        tilt = 0 if view == 8 else math.radians(26.5)
        front = np.array([math.sin(yaw) * math.sin(tilt), math.cos(tilt), math.cos(yaw) * math.sin(tilt)])
        right = [math.cos(yaw), 0, -math.sin(yaw)]
        xy = points @ np.array([right, np.cross(right, front)]).T
        grid = np.rint((xy - xy.min(axis=0)) * (160 / side)).astype(int)
        layers = np.zeros(tuple(grid.max(axis=0)[::-1] + 1), dtype=np.int32)
        coords = grid[cards]
        for i in np.argsort(-(points @ front)[cards].mean(axis=1), kind="stable"):
            x, y = coords[i].min(axis=0)
            w, h = coords[i].max(axis=0) - (x, y) + 1
            shape = Image.new("1", (w, h))
            draw = ImageDraw.Draw(shape)
            for tri in (coords[i] - (x, y)).reshape(-1, 6).tolist():
                draw.polygon(tri, fill=1)
            patch = layers[y:y+h, x:x+w]
            covered = np.asarray(shape)
            scores[i] = min(scores[i], patch[covered].min())
            patch += covered
    return scores


def leaf_levels(surfaces, side):
    if len(surfaces) != 2 or not surfaces[1]["cutout"]:
        raise ValueError("expected wood and one cutout canopy")
    leaves = surfaces[1]
    cards = np.asarray(leaves["indices"]).reshape(-1, 12)
    points = np.asarray(leaves["positions"]).reshape(-1, 3)
    uv = np.asarray(leaves["uv"]).reshape(-1, 2)
    heights = np.concatenate([s["positions"][1::3] for s in surfaces])
    height = np.ptp(heights)
    bend = ((points[:, 1] - heights.min()) / height)**2 * height * .05 * (5.4 + 1.65 * 1.09 * 1.8)
    errors = card_errors(np.column_stack((points, bend)), uv, cards)
    layers = overlap(points, cards, side)
    levels = []
    # Only drop cards covered in every projection. Keep the four corners
    # of remaining cards if flattening would shift them by at most 0.4 px.
    for pixels, depth in ((160, 5), (50, 3)):
        indices = []
        for card, error, count in zip(cards, errors, layers):
            if count < depth:
                indices.extend(card[[0, 8, 11, 0, 4, 8]] if error * pixels <= .4 * side else card)
        levels.append(list(map(int, indices)))
    return levels
