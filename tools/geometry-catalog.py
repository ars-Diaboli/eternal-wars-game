"""Generate and screen index-only levels for a directory of geometry-index exports."""
import argparse
import csv
import importlib
import json
import math
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from scipy.ndimage import binary_dilation, minimum_filter
from artifact_solids import workshops
from conifer_lod import CONIFERS, leaf_levels
from cover_geometry import FIT as COVER
from cover_lod import PROFILES as COVER_PROFILES, cover_levels
from deadtree_lod import PROFILES as DEADTREE_PROFILES, deadtree_levels
from geometry_levels import retained_levels, select_cuts
from landmarks import WEATHERED_MODELS
from obstacle_fit import CARVINGS, GROVE, OBSTACLES, WEATHERED_PROPS
from megalith_landscapes import MODELS as MEGALITHS
from object_finishes import IRONWORK, SLOTS
from object_lod import PROFILES as OBJECT_PROFILES, object_levels
from rock_lod import PROFILES as ROCK_PROFILES, rock_levels
from scenery_lod import PROFILES as SCENERY_PROFILES, scenery_levels
from tree_lod import PROFILES as TREE_PROFILES, SHRUB_PROFILES, shrub_levels, tree_levels

builder = importlib.import_module("geometry-simplify")
SOLID_ARTIFACTS = {"object_artifact_" + name for name in workshops()}
SOLID_ARTIFACTS.update(("object_artifact_minor", "object_artifact_major", "object_artifact_relic"))
# Projected mask resolution and half-turn in radians after camera compensation.
HEAVY_GUARDS = {
    "guard_dungeon_shadow-horror": (1536, .24),
    "guard_swamp-bestiary_chaos-hydra": (1536, .24),
    "guard_inferno_lacerator": (1536, .24),
    "guard_swamp-bestiary_mantis": (1536, .24),
    "guard_swamp-bestiary_hydra": (768, 0),
    "guard_necropolis_dark-knight": (768, 0),
    "guard_sylvan_phoenix": (1024, .12),
    "guard_swamp-bestiary_wyvern-monarch": (1024, .12),
}
PROTECTED = {
    "scenery_fungus_ring", "scenery_river_sedge",
    "clutter_blackthorn",
    "clutter_dry_rosette", "clutter_horsetail", "clutter_horsetail_clump",
    "clutter_iron_nodules", "clutter_sea_thrift", "clutter_soft_rush",
    "clutter_split_pods", "clutter_sundew", "clutter_wood_chips",
}
OPTIONS = argparse.Namespace(normal_weight=0.02, uv_weight=0.01, permissive=True,
                             error1=None, error2=None)


def project(points, yaw, tilt):
    c, s = math.cos(yaw), math.sin(yaw)
    return points @ np.array([[c, 0, -s],
                              [s * math.cos(tilt), -math.sin(tilt), c * math.cos(tilt)]]).T


def mask(xy, indices):
    image = Image.new("1", tuple(xy.max(axis=0) + 2))
    draw = ImageDraw.Draw(image)
    for triangle in xy[indices].reshape(-1, 6).tolist():
        draw.polygon(triangle, fill=1)
    return np.asarray(image)


def pixels(points, scale):
    return np.rint((points - points.min(axis=0)) * scale).astype(np.int32) + 1


def equivalent_side(surfaces, guard=False):
    # Use the projected union, so overlapping surfaces don't count twice.
    points = np.vstack([np.asarray(s["positions"]).reshape(-1, 3) for s in surfaces])
    offset = 0
    indices = []
    for surface in surfaces:
        indices.append(np.asarray(surface["indices"]) + offset)
        offset += len(surface["positions"]) // 3
    scale = 384 / np.ptp(points, axis=0).max()
    sides = []
    for yaw in (-45, 0, 45):
        xy = project(points, math.radians(yaw * 0.31), math.pi / 2 - 0.24) if guard else project(
            points, math.radians(yaw), math.radians(26.5))
        sides.append(math.sqrt(mask(pixels(xy, scale), np.concatenate(indices)).sum()) / scale)
    return round(sum(sides) / len(sides), 5)


def guard_locks(surface, density=384, turn=.4):
    """Keep the front-facing outline and thin moving parts through the guard shader's tilt."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    scale = density / np.ptp(points, axis=0).max()
    locked = np.zeros(len(points), dtype=np.uint8)
    # guard_idle compensates for 69% of camera yaw and all but 0.24 radians
    # of pitch. Include head-on and both directions of the breathing turn.
    narrow = density > 384
    tilts = (math.pi / 2 - .24,) if narrow else (math.pi / 2 - .24, math.pi / 2)
    for yaw in ((-turn, 0, turn) if turn else (0,)):
        for tilt in tilts:
            grid = pixels(project(points, yaw, tilt), scale) + 4
            silhouette = mask(grid, surface["indices"])
            inside = minimum_filter(silhouette, 3 if narrow else 5, mode="constant")
            locked[~inside[grid[:, 1], grid[:, 0]]] = 1
    return locked


def guard_views(points, motion):
    """Sample both sides of the idle stroke after guard_idle.gdshader's camera compensation."""
    upper = np.clip((points[:, 1] - .13) / .76, 0, 1)
    upper = upper**2 * (3 - 2 * upper)
    wing, tail = motion.T
    for phase in (0.7, 2.1, 4.9):
        x, y, z = points.T.copy()
        turn = math.sin(phase * .53) * math.cos(phase * .28)
        flap = (wing % 1) * np.sin(phase * 2.26 - abs(x) * 2.1)
        x += upper * .015 * turn
        y += upper * .013 * math.sin(phase) + flap * .057
        z += upper * (.014 * math.cos(phase) - x * turn * .15) + flap * .135
        x += .018 * tail * np.sin(phase + x * 6)
        y += (wing > .95) * .034 * math.sin(phase * 2.26 - 1.8)
        for yaw in (-.24, 0, .24):
            yield project(np.column_stack((x, y, z)), yaw, math.pi / 2 - .24)


def atlas_locks(surface):
    """Keep every copy of a position shared by separate texture regions."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    uv = np.asarray(surface["uv"]).reshape(len(points), 2)
    if surface.get("quadrants"):
        # A fractured rock has many hard edges within the same continuous finish.
        # Pin the boundaries between finishes, not every separate projection.
        uv = (uv >= .5).astype(float)
    _, mapping = np.unique(points, axis=0, return_inverse=True)
    mapping = mapping.ravel()
    lo = np.full(uv.shape, np.inf)
    hi = -lo
    np.maximum.at(hi, mapping, uv)
    np.minimum.at(lo, mapping, uv)
    return np.any(hi[mapping] != lo[mapping], axis=1).astype(np.uint8)


def protected_surface(surface):
    # Neither the rest pose nor the geometric outline represents animated or alpha-tested parts.
    name = surface["material"].lower()
    return (name in {"minemotion", "mineair", "mineheat", "millsaw", "sails", "paddles", "portal", "glow",
                       "stillwater", "ghostfire", "pickup_fire", "rainbow", "water", "cascade", "mana"}
            or surface["cutout"] or name.endswith(("_leaves", "_twigs", "_foliage")))


def pool_locks(surface):
    """Keep the depth tint and contact line of the three-strip pool atlas (ADR-778)."""
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    v = np.asarray(surface["uv"]).reshape(-1, 2)[:, 1]
    water = v > .5
    if not water.any() or np.ptp(points[water, 1]) > .001:
        raise ValueError("Expected a level water surface on the bottom half of the pool atlas")
    shoreline = (v > .25) & (abs(points[:, 1] - np.median(points[water, 1])) < .001)
    return (water | shoreline).astype(np.uint8)


def screen(surface, side, levels, woody, pinned, motion, refine, start=0, check_atlas=True):
    name = surface["material"].lower()
    points = np.asarray(surface["positions"]).reshape(-1, 3)
    source = surface["indices"]
    rejected = 0
    locks = np.zeros(len(points), dtype=np.uint8) if pinned is None else pinned.copy()
    for level, cut in enumerate(levels):
        if level < start or cut == source:
            continue
        # Reject cuts that lose or add coverage beyond one neighbouring pixel at
        # the upper edge of their overlap. Test each surface even when occluded.
        failed = False
        if surface.get("landscape_atlas") or (refine and check_atlas and name == "setpiece_stone"):
            # A large new UV span can pull the bank texture across the pond
            # without changing its outline. Retry with those endpoints pinned.
            uv = np.asarray(surface["uv"]).reshape(-1, 2)
            faces = np.asarray(cut).reshape(-1, 3)
            if surface.get("quadrants"):
                # Permit a longer face inside one homogeneous finish. Even a short
                # edge crossing a chart boundary would pull snow across the wood.
                chart = (uv[:, 0] >= .5).astype(int) + 2 * (uv[:, 1] >= .5)
                bad = np.ptp(chart[faces], axis=1) != 0
            else:
                original = np.asarray(source).reshape(-1, 3)
                limit = max(.13, np.ptp(uv[original], axis=1).max())
                bad = np.ptp(uv[faces], axis=1).max(axis=1) > limit
            stretched = faces[bad]
            if len(stretched):
                locks[stretched] = 1
                failed = True
        views = [project(points, view * math.pi / 4, 0 if view == 8 else math.radians(26.5))
                 for view in range(9)]
        if motion is not None:
            views.extend(guard_views(points, motion))
        for xy in views:
            grid = pixels(xy, (160, 50)[level] / side)
            reduced = mask(grid, cut)
            expanded = binary_dilation(reduced)
            def differences(indices):
                full = mask(grid, indices)
                return (full & ~expanded) | (reduced & ~binary_dilation(full))
            missed = differences(source)
            if level and levels[0] != source:
                missed |= differences(levels[0])
            if missed.any():
                failed = True
                if not woody:
                    break
                # Lock only the branch neighbourhood responsible for a failed
                # silhouette. Keep all copies of the position across UV seams.
                near = binary_dilation(missed, iterations=3)
                locks[near[grid[:, 1], grid[:, 0]]] = 1
                if refine:
                    # The pixel may lie midway along a long, thin triangle.
                    # Pin the endpoints even when neither is near the pixel.
                    triangles = np.asarray(source).reshape(-1, 3)
                    lo = grid[triangles].min(axis=1)
                    hi = grid[triangles].max(axis=1)
                    area = near.astype(np.int32).cumsum(0).cumsum(1)
                    x, y = (lo - 1).T
                    u, v = hi.T
                    locks[triangles[area[v, u] + area[y, x] > area[v, x] + area[y, u]]] = 1
        if failed:
            levels[level] = source if level == 0 else levels[0]
            rejected += 1
    return rejected, locks


def checked(surface, side, simplify, retry=False, woody=False, pinned=None, attempts=3, motion=None, refine=False,
            paired=False, middle=None, fine=False):
    name = surface["material"].lower()
    if protected_surface(surface):
        return [], 0
    profile = (384, 2, 12, 0.002, 0.004) if retry else (320, 1, 8, 0.004, 0.008)
    if refine:
        options = argparse.Namespace(**vars(OPTIONS))
        scale = .5 ** max(0, 3 - attempts)
        options.error1, options.error2 = .002 * scale, .005 * scale
        if motion is not None:
            options.motion_weight = .15
            if fine:
                options.normal_weight = .005
                options.uv_weight = .005
        else:
            options.normal_weight = .002
            options.uv_weight = .025 if name == "setpiece_stone" else .003
        levels = builder.make_levels(surface, simplify, options, pinned=pinned)
        # A retry may add locks for a lost toe or twig at 50 px. Preserve a
        # successful travel mesh and screen the new far cut against that mesh.
        if middle is not None:
            levels = [middle] + [cut for cut in levels[-1:] if len(cut) < len(middle)]
    elif name == "paint":
        raise ValueError("guards need motion-aware reduction")
    elif woody and not retry:
        # A thin branch can have no interior vertices at all. Try a tight
        # geometric error bound first, then test the same nine projections.
        options = argparse.Namespace(**vars(OPTIONS))
        options.error1, options.error2 = 0.0015, 0.004
        levels = builder.make_levels(surface, simplify, options, pinned=pinned)
    else:
        levels = builder.make_levels(surface, simplify, OPTIONS, outline=profile)
    # The 1080p travel mask lost coverage even with the bark held at full detail.
    # Keep the ground silhouette through the first switch.
    if name == "obstacle_tundra_larch_hollow_tundra" and levels:
        levels = [surface["indices"], levels[-1]]
    source = surface["indices"]
    rejected, locks = screen(surface, side, levels, woody, pinned, motion, refine)
    if len(levels) == 2 and levels[0] == levels[1]:
        levels.pop()
    if levels == [source]:
        levels.clear()
    if refine:
        if rejected and attempts:
            if paired and levels and levels[0] != source:
                middle = levels[0]
            safer, failures = checked(surface, side, simplify, woody=True, pinned=locks,
                                      attempts=attempts - 1, motion=motion, refine=True, paired=paired, middle=middle, fine=fine)
            if safer and (not levels or (len(safer[0]), len(safer[-1])) < (len(levels[0]), len(levels[-1]))):
                return safer, rejected + failures
        return levels, rejected
    if (rejected or woody) and not retry and name != "paint":
        if woody and rejected and attempts and locks.any() and not np.array_equal(locks, pinned):
            safer, failures = checked(surface, side, simplify, woody=True, pinned=locks, attempts=attempts - 1)
        else:
            safer, failures = checked(surface, side, simplify, retry=not woody)
        if safer and (not levels or len(safer[0]) < len(levels[0]) or
                      ((len(safer[0]) == len(levels[0]) if woody else safer[0] == levels[0])
                       and len(safer[-1]) < len(levels[-1]))):
            return safer, rejected + failures
    return levels, rejected


def split_islands(surface, side, far):
    """Restore one disconnected part of a far mesh, keeping UV seams together."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components

    points = np.asarray(surface["positions"]).reshape(-1, 3)
    _, mapping = np.unique(points, axis=0, return_inverse=True)
    mapping = mapping.ravel()
    full, reduced = (np.asarray(indices).reshape(-1, 3) for indices in (surface["indices"], far))
    both = mapping[np.vstack((full, reduced))]
    graph = coo_matrix((np.ones(both.size), (both.ravel(), np.roll(both, 1, axis=1).ravel())))
    count, group = connected_components(graph, directed=False)
    a, b = group[mapping[full[:, 0]]], group[mapping[reduced[:, 0]]]
    for island in range(count):
        extra = np.sum(a == island) - np.sum(b == island)
        if 0 < extra < len(full) - len(reduced):
            middle = np.vstack((full[a == island], reduced[b != island])).ravel().tolist()
            pair = [middle, far]
            if not screen(surface, side, pair, False, None, None, False)[0]:
                return pair
    return []


def projection_locks(surface, side, centre, misses):
    """Pin faces near rejected samples in the orthographic packed-mesh comparison."""
    points = np.asarray(surface["positions"]).reshape(-1, 3) - centre
    faces = np.asarray(surface["indices"]).reshape(-1, 3)
    locked = np.zeros(len(points), dtype=np.uint8)
    for (size, yaw), samples in misses.items():
        xy = project(points, math.radians(yaw), math.radians(26.5)) * (size / side)
        lo = xy[faces].min(axis=1) - 1
        hi = xy[faces].max(axis=1) + 1
        for x, y in samples:
            hit = (lo[:, 0] <= x) & (hi[:, 0] >= x) & (lo[:, 1] <= y) & (hi[:, 1] >= y)
            locked[faces[hit]] = 1
    return locked


def recover_scatter(surface, side, previous, trial):
    """Restore just the changed islands around a miss, including the new faces of each collapse."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components

    points = np.asarray(surface["positions"]).reshape(-1, 3)
    source = surface["indices"]
    full, cut = (np.array(seq).reshape(-1, 3) for seq in (source, trial))
    # Compare triangles ignoring corner rotation. Join seams so a chip cannot tear.
    pairs = np.sort(np.vstack((full, cut)), axis=1)
    _, group, counts = np.unique(pairs, axis=0, return_inverse=True, return_counts=True)
    change = counts[group.ravel()] == 1
    old, new = change[:len(full)], change[len(full):]
    if not old.any():
        return None
    diff = np.vstack((full[old], cut[new]))
    _, weld = np.unique(points, axis=0, return_inverse=True)
    links = weld.ravel()[diff]
    edges = links.ravel(), np.roll(links, 1, axis=1).ravel()
    graph = coo_matrix((np.ones(links.size), edges), shape=(len(points), len(points)))
    count, labels = connected_components(graph, directed=False)
    parts = labels[links[:, 0]]
    dropped, added = parts[:old.sum()], parts[old.sum():]
    restore = np.zeros(count, bool)
    grids = [pixels(project(points, yaw * math.pi/4, 0 if yaw == 8 else math.radians(26.5)), 50/side)
             for yaw in range(9)]
    for _ in range(4):
        candidate = np.vstack([full[~old], full[old][restore[dropped]], cut[new][~restore[added]]]).ravel().tolist()
        if len(candidate) >= len(previous)*.95:
            return None
        before = restore.sum()
        for grid in grids:
            a = mask(grid, candidate)
            expanded = binary_dilation(a)
            for reference in (source,) if previous == source else (source, previous):
                b = mask(grid, reference)
                miss = (a & ~binary_dilation(b)) | (b & ~expanded)
                if not miss.any():
                    continue
                x, y = (grid[diff].min(axis=1)-1).T
                u, v = grid[diff].max(axis=1).T
                area = miss.astype(np.int32).cumsum(0).cumsum(1)
                restore[parts[area[v, u] + area[y, x] > area[v, x] + area[y, u]]] = True
        if before == restore.sum():
            check = [previous, candidate]
            if not screen(surface, side, check, False, None, None, False, start=1)[0]:
                return candidate
            break
    return None


def complete_pair(surface, side, simplify, original, protected=False, pins=None, fixed=None, scatter=False):
    """Retry each threshold independently. A failed far cut must not pin the middle mesh."""
    if protected_surface(surface):
        return [], 0
    source = surface["indices"]
    stone = surface["material"].lower() == "setpiece_stone"
    # Frost consists of tiny separate shards. Pin nearby vertices only, since
    # overlapping triangle bounds can lock most of the cluster at 50 px.
    frost = surface["material"].lower() == "ground cover cover_frost_albedo"
    base = np.zeros(len(surface["positions"]) // 3, dtype=np.uint8)
    if (stone and protected) or surface.get("landscape_atlas"):
        base = atlas_locks(surface)
    options = argparse.Namespace(**vars(OPTIONS))
    if not stone or protected:
        options.normal_weight = .002
        options.uv_weight = .025 if stone else .003
    else:
        base = np.ctypeslib.as_array(builder.outline_locks(surface["positions"], source, 320, 1, 8))
    if surface["material"].lower() in {"green_alder_bark", "bald_cypress_bark"}:
        # A coarser outline mask pins almost every crossing branch.
        base = np.ctypeslib.as_array(builder.outline_locks(surface["positions"], source, 1536, 1, 8))
    if pins is not None and pins.any():
        base |= pins
        original = []
    failures = 0

    def choose(previous, error, target, known=None, match=None):
        nonlocal failures
        locks = base.copy()
        level = len(previous)
        best = known
        for attempt in range(6):
            options.error1 = options.error2 = error
            cuts = builder.make_levels(surface, simplify, options, pinned=locks, target_triangles=target)
            if not cuts or (best is not None and len(cuts[0]) >= len(best)):
                break
            candidate = previous + cuts
            failed, retry = screen(surface, side, candidate, True, locks, None, not (frost or scatter),
                                   start=level, check_atlas=protected)
            if not failed and match is not None:
                if len(cuts[0]) <= len(match):
                    break
                failed, retry = screen(surface, side, [cuts[0], match], True, locks, None, True,
                                       start=1, check_atlas=protected)
            failures += failed
            if not failed:
                best = cuts[0]
                break
            if scatter and level and attempt == 0:
                restored = recover_scatter(surface, side, previous[0], cuts[0])
                if restored and (not best or len(restored) < len(best)):
                    best = restored
            if np.array_equal(locks, retry) or attempt >= 2:
                error *= .5
            locks = retry
        return best

    if scatter:
        # A few millimetres can span a whole chip. Screen both cuts independently
        # and retain a useful far cut even when the middle has no room to move.
        total = len(source)//3
        mid = choose([], .013, int(.88*total))
        if not mid or retained_levels(total, len(mid)//3, len(mid)//3)[1] == 0:
            mid = choose([], .032, int(.934*total), mid)
        if not mid or retained_levels(total, len(mid)//3, len(mid)//3)[1] == 0:
            mid = source
        last = choose([mid], .035, total//2)
        for ratio, error in ((.82, .023), (.92, .045), (.65, .011)):
            previous = len(mid)//3
            if last and len(last) < .84*len(mid):
                break
            last = choose([mid], error, int(previous*ratio), last)
        if last and len(last) < len(mid):
            return [mid, last], failures
        return ([mid] if mid != source else []), failures

    if fixed is not None:
        # A dense spray can leave too little work for either one of the two cuts.
        # Split the available reductions in the opaque mesh with the leaves held fixed.
        for error in (.006, .012, .003):
            last = choose([source], error, len(source) // 12)
            if not last:
                continue
            for fraction in (.50, .33, .67):
                target = (len(source) - int((len(source) - len(last)) * fraction)) // 3
                middle = choose([], error, target, match=last)
                if middle and useful_pair(source, [middle, last], fixed):
                    return [middle, last], failures
        if surface.get("landscape_atlas") and len(source)//3 > 134:
            # Narrow loops such as the harness straps can collapse into a slit.
            # Weight the opposing normals and ask for two small, independently screened cuts.
            weights = options.normal_weight, options.uv_weight
            options.normal_weight, options.uv_weight = .2, .006
            total = len(source)//3
            middle = choose([], .025, total - 66)
            if middle and len(middle)//3 > 68:
                last = choose([middle], .025, len(middle)//3 - 68)
                if last and useful_pair(source, [middle, last], fixed):
                    return [middle, last], failures
            options.normal_weight, options.uv_weight = weights

    # Start with the accepted cut. A middle level is already screened at
    # 160 px, but a former far level must also agree with the new middle.
    old = original[0] if original and original[0] != source else None
    mid = choose([], .004 if frost else .003, len(source) // 6, old)
    far = None
    if original and len(original[-1]) < len(mid or source):
        pair = [mid or source, original[-1]]
        failed, _ = screen(surface, side, pair, True, base, None, True, start=1, check_atlas=protected)
        failures += failed
        if not failed:
            far = original[-1]
    far = choose([mid or source], .009, len(source) // 12, far)
    if far and mid and len(far) < len(mid) and (not original or len(far) <= len(original[-1])):
        return [mid, far], failures

    # At a topology limit the two error bounds can give the same cut.
    # Split the available collapses instead of emitting a duplicate buffer.
    # A successful middle cut can also become the far mesh if it passes
    # both comparisons at 50 px. Try the tighter error bound first.
    if not stone and pins is None and (not mid or not far or len(far) >= len(mid)):
        last = min((cut for cut in (mid, far) if cut), key=len, default=None)
        if last:
            for fraction in (.5, .25, .125):
                target = (len(source) - int((len(source) - len(last)) * fraction)) // 3
                middle = choose([], .003, target)
                if middle and len(middle) > len(last):
                    pair = [middle, last]
                    failed, _ = screen(surface, side, pair, True, base, None, True, start=1)
                    failures += failed
                    if not failed:
                        return pair, failures
    for last in sorted([cut for cut in (far, *original[-1:]) if cut], key=len):
        if mid and last is far and len(last) < len(mid):
            return [mid, last], failures
        for fraction in (.65, .35, .15):
            target = (len(source) - int((len(source) - len(last)) * fraction)) // 3
            middle = choose([], .007, target, match=last)
            if middle:
                return [middle, last], failures
    # A previous middle mesh may lose a thin feature at 50 px. Start at
    # the far end in that case, then constrain the new middle against it.
    for error in (.006, .002, .0006):
        last = choose([source], error, len(source) // 12)
        if last:
            middle = choose([], error, (len(source) + len(last)) // 6, match=last)
            if middle:
                return [middle, last], failures
    if original and surface["material"].lower().startswith("ground cover"):
        return split_islands(surface, side, original[-1]) or original, failures
    # A secondary material may only support one switch.
    if not original and pins is None and (mid or far):
        return ([mid] if mid else [source, far]), failures
    return original, failures


def useful_pair(source, cuts, fixed):
    return len(cuts) == 2 and retained_levels(
        *(len(indices) // 3 + fixed for indices in (source, *cuts))) == (0, 1, 2)


def branch_pair(surface, side, simplify, fixed, pins):
    """Keep terminal twigs attached while cutting rings farther down the branch."""
    source = surface["indices"]
    faces = np.asarray(source).reshape(-1, 3)
    v = np.asarray(surface["uv"]).reshape(-1, 2)[:, 1]
    # The bark strip runs from v=0 to its tip, independently for each shoot.
    highest = np.full_like(v, -np.inf)
    np.maximum.at(highest, faces, v[faces].max(axis=1)[:, None])
    tips = (v == highest).astype(np.uint8)
    if pins is not None:
        tips |= pins
    options = argparse.Namespace(permissive=True, normal_weight=.002, uv_weight=.003, error1=.009, error2=.009)
    failures = 0

    def choose(previous, locks, savings):
        nonlocal failures
        target = len(faces)-savings
        for _ in range(6):
            cut = builder.make_levels(surface, simplify, options, pinned=locks, target_triangles=target)
            if not cut:
                break
            reject, retry = screen(surface, side, previous + cut, True, locks, None, True, start=len(previous))
            failures += reject
            if not reject:
                return cut[0]
            if np.array_equal(retry, locks):
                break
            locks = retry

    for base in (tips | (v == 0), tips):
        for saving in (96, 72, 64):
            mid = choose([], base, saving)
            if mid and len(source)-len(mid) >= 3*64:
                for extra in (112, 80, 66, 64):
                    far = choose([mid], base, saving+extra)
                    if far and len(far) < len(mid) and useful_pair(source, [mid, far], fixed):
                        return [mid, far], failures
    return [], failures


def build(job):
    path, library, complete, misses = job
    data = json.loads(path.read_text(encoding="utf-8"))
    surfaces = data["surfaces"]
    side = equivalent_side(surfaces, guard=path.stem.startswith("guard_"))
    scripted = path.stem in DEADTREE_PROFILES or path.stem in COVER_PROFILES
    simplify = None if scripted else builder.load_simplifier(library)
    centre = None
    if misses:
        points = np.vstack([np.asarray(s["positions"]).reshape(-1, 3) for s in surfaces])
        centre = (points.min(axis=0) + points.max(axis=0)) / 2
    if path.stem in COVER_PROFILES:
        if misses:
            raise ValueError(f"{path.stem}: review cover-lod.json before applying new silhouette constraints")
        cuts, totals = cover_levels(path, data)
        rejected = 0
    elif path.stem in ROCK_PROFILES:
        if misses:
            raise ValueError(f"{path.stem}: review rock-lod.json before applying new silhouette constraints")
        cuts, totals = select_cuts(surfaces, *rock_levels(
            path, data, side, simplify, catalog_levels, atlas_locks, screen))
        rejected = 0
    elif path.stem in SCENERY_PROFILES or path.stem in OBJECT_PROFILES:
        profile = OBJECT_PROFILES.get(path.stem)

        def original_levels():
            # A retained band must use the original catalog pass in either CLI mode.
            return catalog_levels(path, [s.copy() for s in surfaces], side, simplify,
                                  misses is not None or bool(profile and profile.get("complete")), misses, centre)[0]

        rebuild = object_levels if profile else scenery_levels
        cuts, totals = rebuild(path, data, simplify, original_levels)
        rejected = 0
    elif path.stem in DEADTREE_PROFILES:
        if misses:
            raise ValueError(f"{path.stem}: review deadtree-lod.json before applying new silhouette constraints")
        cuts, totals = select_cuts(surfaces, *deadtree_levels(path, data))
        rejected = 0
    elif path.stem in TREE_PROFILES or path.stem in SHRUB_PROFILES:
        extra = [projection_locks(s, side, centre, misses) for s in surfaces] if misses else None
        if path.stem in SHRUB_PROFILES:
            cuts, totals = shrub_levels(path, data, simplify, extra)
        else:
            cuts, totals = tree_levels(path, data, side, simplify, extra)
        cuts, totals = select_cuts(surfaces, cuts, totals)
        rejected = 0
    else:
        cuts, totals, rejected = catalog_levels(path, surfaces, side, simplify, complete, misses, centre)
    output = {"signature": data["signature"], "side": side, "surfaces": cuts}
    path.with_suffix(".lod.json").write_text(json.dumps(output, separators=(",", ":")), encoding="utf-8")
    return [path.stem, side, *totals, cuts.count([]), rejected]


def catalog_levels(path, surfaces, side, simplify, complete, misses, centre):
    pool = path.stem.startswith(("scenery_lake_", "scenery_pond_", "scenery_mire_"))
    habitat = path.stem in OBSTACLES and path.stem != "obstacle_bald_cypress"
    # Keep the existing woodland and wetland switches reproducible (ADR-783).
    balance_pair = habitat and OBSTACLES[path.stem]["family"] in {
        "scrub", "cactus", "bones", "sapling", "outcrop", "tor", "blight", "graves", "fallen", "tidal"}
    balance_pair |= path.stem in CARVINGS
    crag = habitat or path.stem in CARVINGS or path.stem in WEATHERED_MODELS or path.stem in MEGALITHS or path.stem.startswith((
        "scenery_mountain_", "scenery_pillars_", "scenery_ice_ridge_", "scenery_ruins_",
        "scenery_wall_segment", "scenery_fissure_", "scenery_crater_", "scenery_dune_", "scenery_mound_"))
    if complete and (path.stem.startswith("guard_") or path.stem in CONIFERS):
        raise ValueError("use the dedicated motion or canopy profile")
    grove = path.stem in GROVE and path.stem not in CONIFERS
    fitted_cover = path.stem in COVER and COVER[path.stem]["source"] != "keep"
    landscape = path.stem.startswith(("cinder_", "delve_", "winter_", "tidal_", "woodlot_", "workshop_", "village_",
                                      "dryland_", "forsaken_", "fell_", "regional_", "wild_", "cropland_"))
    pickup = path.stem in {"object_chest", "object_pile_lumber", "object_pile_gold", "object_pile_ore",
                           "object_pile_sulfur", "object_pile_mercury", "object_pile_crystal",
                           "object_loot_mages-chest", "object_pandoras-box", "object_loot_campfire",
                           "object_loot_supply-crates", "object_loot_travelers-wagon", "object_loot_corpse"}
    artifact = path.stem in SOLID_ARTIFACTS
    ironwork = path.stem in IRONWORK
    complete |= grove or path.stem in WEATHERED_PROPS or fitted_cover or landscape or pickup or artifact or ironwork
    cuts = []
    totals = [0, 0, 0]
    rejected = 0
    for surface in surfaces:
        if (pickup and (surface["material"] in ("Pickup_timber", "Pickup_matte")
                        or surface["material"] == "Pickup_metal" and path.stem != "object_pile_mercury")
                or ironwork and surface["material"] in SLOTS
                or landscape and surface["material"].lower() in ("fieldwork", "understory")
                or path.stem.startswith("wild_") and surface["material"] == "setpiece_stone"):
            surface["quadrants"] = surface["landscape_atlas"] = True
        if path.stem in CONIFERS and len(cuts) == 1:
            levels, failures = leaf_levels(surfaces, side), 0
        elif path.stem.startswith("guard_"):
            points = np.asarray(surface["positions"]).reshape(-1, 3)
            motion = np.asarray(surface["uv2"]).reshape(len(points), 2)
            # Do not collapse across discontinuous animation groups.
            locked = np.zeros(len(points), dtype=np.uint8)
            groups = np.floor(motion[:, 0]) + (motion[:, 0] > .95)
            triangles = np.asarray(surface["indices"]).reshape(-1, 3)
            locked[triangles[np.ptp(groups[triangles], axis=1) > 0]] = 1
            if path.stem in {"guard_necropolis_bone-dragon", "guard_inferno_imp"}:
                # The rib and wing outlines passed offline but shifted at travel zoom.
                locked |= guard_locks(surface)
            profile = HEAVY_GUARDS.get(path.stem)
            if profile:
                locked |= guard_locks(surface, *profile)
            levels, failures = checked(surface, side, simplify, woody=True, pinned=locked, motion=motion,
                                       attempts=5, refine=True, paired=bool(profile), fine=profile == (1536, .24))
        elif pool or crag:
            if crag:
                surface["quadrants"] = True
                locked = atlas_locks(surface)
            else:
                locked = pool_locks(surface)
                locked |= np.ctypeslib.as_array(builder.outline_locks(surface["positions"], surface["indices"], 384, 2, 10))
            if misses:
                locked |= projection_locks(surface, side, centre, misses)
            levels, failures = checked(surface, side, simplify, woody=True, pinned=locked,
                                       attempts=8, refine=True, paired=True)
            # Some small thickets lose only a handful of triangles at the first cut.
            # Try a screened intermediate mesh before discarding that switch.
            small_cut = habitat and levels and len(levels[0]) > .95*len(surface["indices"])
            if len(levels) < 2 or levels[0] == surface["indices"] or small_cut:
                levels, extra = complete_pair(surface, side, simplify, levels, protected=True, pins=locked)
                failures += extra
            if balance_pair and not protected_surface(surface):
                fixed = sum(len(s["indices"]) // 3 for s in surfaces if protected_surface(s))
                if not useful_pair(surface["indices"], levels, fixed):
                    retry, extra = complete_pair(surface, side, simplify, levels, protected=True,
                                                 pins=locked, fixed=fixed)
                    failures += extra
                    if useful_pair(surface["indices"], retry, fixed):
                        levels = retry
        elif path.stem in PROTECTED:
            locked = np.zeros(len(surface["positions"]) // 3, dtype=np.uint8)
            if surface["material"].lower() == "setpiece_stone":
                locked = atlas_locks(surface)
            levels, failures = checked(surface, side, simplify, woody=True, pinned=locked, attempts=6, refine=True)
        else:
            levels, failures = checked(surface, side, simplify, woody=path.stem.startswith(("tree_", "deadtree_", "shrub_")))
        if complete and not (pool or crag):
            pins = projection_locks(surface, side, centre, misses) if misses else None
            fixed = (sum(len(s["indices"])//3 for s in surfaces if protected_surface(s))
                     if grove or path.stem in WEATHERED_PROPS or pickup or artifact or ironwork else None)
            levels, extra = complete_pair(surface, side, simplify, levels, path.stem in PROTECTED, pins,
                                          fixed, scatter=fitted_cover)
            failures += extra
            # Single opaque landscapes often spend the available reduction on the far cut.
            if landscape and not useful_pair(surface["indices"], levels, 0):
                retry, extra = complete_pair(surface, side, simplify, levels, pins=pins, fixed=0)
                failures += extra
                if useful_pair(surface["indices"], retry, 0):
                    levels = retry
            if grove and not protected_surface(surface) and fixed and not useful_pair(surface["indices"], levels, fixed):
                retry, extra = branch_pair(surface, side, simplify, fixed, pins)
                failures += extra
                if retry:
                    levels = retry
        rejected += failures
        cuts.append(levels)
        sizes = [len(surface["indices"])] + [len(level) for level in levels]
        for i in range(3):
            totals[i] += sizes[min(i, len(sizes) - 1)] // 3
    if complete:
        cuts, totals = select_cuts(surfaces, cuts, totals)
    return cuts, totals, rejected


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path)
    parser.add_argument("--library", type=Path, required=True)
    parser.add_argument("--jobs", type=int, default=5)
    parser.add_argument("--complete-pairs", action="store_true", help="retry single reductions on static catalog exports")
    parser.add_argument("--misses", type=Path, help="accumulated misses.csv from geometry-pairs.gd")
    args = parser.parse_args()
    # A row, even an empty one, opts the mesh into the second pass on every rebuild.
    recipe = json.loads(Path(__file__).with_name("geometry-pairs.json").read_text(encoding="utf-8"))
    misses = {model: {(size, yaw): points for size, yaw, points in views} for model, views in recipe.items()}
    if args.misses:
        if not args.complete_pairs:
            parser.error("--misses requires --complete-pairs")
        with args.misses.open(encoding="utf-8-sig") as stream:
            for row in csv.DictReader(stream):
                if row["model"] in SCENERY_PROFILES:
                    parser.error(f"{row['model']}: review scenery-lod.json before applying new constraints")
                if row["model"] in OBJECT_PROFILES:
                    parser.error(f"{row['model']}: review object-lod.json before applying new constraints")
                group = misses.setdefault(row["model"], {})
                key = int(row["pixels"]), int(row["yaw"])
                group.setdefault(key, []).append((float(row["x"]), float(row["y"])))
    paths = sorted(p for p in args.directory.glob("*.json") if not p.name.endswith(".lod.json"))
    if not paths:
        parser.error("no exports found")
    with ProcessPoolExecutor(args.jobs) as pool, (args.directory / "levels.csv").open(
            "w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(["model", "side", "full", "medium", "low", "uncut_surfaces", "rejected_cuts"])
        jobs = ((p, args.library, args.complete_pairs or p.stem in misses, misses.get(p.stem)) for p in paths)
        writer.writerows(pool.map(build, jobs))


if __name__ == "__main__":
    main()
