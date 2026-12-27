"""Fit walkable scatter to travel size while retaining source colour, UV seams and ground contact."""
import csv
from functools import lru_cache
import importlib
import os
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import cover_fragments
import cover_sprigs

from cover_materials import components


with Path(__file__).with_name('cover-fit.csv').open(encoding='utf-8') as file:
    FIT = {r['model']: r for r in csv.DictReader(file)}


@lru_cache(maxsize=1)
def reducer():
    builder = importlib.import_module('geometry-simplify')
    if not os.environ.get('MESHOPTIMIZER'):
        raise ValueError('Set MESHOPTIMIZER to the meshoptimizer shared library before baking ground cover')
    return builder, builder.load_simplifier(Path(os.environ['MESHOPTIMIZER']))


def refit(points, bounds):
    lo, hi = bounds
    return lo + (points - points.min(0)) * (hi-lo) / np.maximum(1e-10, np.ptp(points, axis=0))


def islands(points, faces):
    vertices, links = np.unique(points.round(6), axis=0, return_inverse=True)
    return components(vertices, links.reshape(-1)[faces])


def simplify(mesh, target, nw, uw):
    p, normals, _, uv, _, faces = mesh
    if len(faces) <= target:
        return faces
    builder, reduce = reducer()
    surface = dict(positions=p.astype('<f4').ravel().tolist(), indices=faces.ravel().tolist(),
                   material='scatter', normals=normals.ravel().tolist(),
                   uv=[] if uv is None else uv.ravel().tolist())
    options = SimpleNamespace(permissive=True, normal_weight=nw, uv_weight=uw, error1=.25, error2=.25)
    cuts = builder.make_levels(surface, reduce, options, target_triangles=target)
    return np.asarray(cuts[0]).reshape(-1, 3) if cuts else faces


def compact(mesh, faces, bounds):
    points, normals, colours, uv, albedo, _ = mesh
    # Box and grain projection run after simplification and need one corner per face.
    if uv is None:
        ids = faces.ravel()
        index = np.arange(len(ids))
    else:
        ids, index = np.unique(faces.ravel(), return_inverse=True)
    vertices = refit(points[ids], bounds)
    return (vertices, normals[ids], colours[ids], None if uv is None else uv[ids],
            albedo, index.reshape(-1, 3))


def broaden(mesh, width):
    """Widen thin ribbons across the stem. Keep branch lengths and leaf tips."""
    p, n, c, u, b, f = mesh
    p = p.copy()
    labels, counts = islands(p, f)
    for i, count in enumerate(counts):
        ids = np.unique(f[labels == i])
        pts = p[ids]
        offset = pts-pts.mean(0)
        _, axes = np.linalg.eigh(offset.T @ offset)
        axis = axes[:, -1]
        along = (offset @ axis)[:, None]*axis
        if count <= 96:
            p[ids] += (width-1)*(offset-along)
    return p, n, c, u, b, f


def prepare(base, raw, source, width):
    points = base[0]
    bounds = points.min(0), points.max(0)
    mesh = raw if source == 'source' else base
    if width != 1:
        mesh = broaden(mesh, width)
    return mesh, bounds


def jaw(mesh, target, nw, uw):
    p, n, c, u, b, f = mesh
    labels, sizes = islands(p, f)
    result = []
    for group, count in enumerate(sizes):
        src = f[labels == group]
        if count == 56:
            continue
        if count in (50, 48, 264, 84):
            # Taper each tooth from its base; keep the two rows separate.
            ids = np.unique(src)
            axis = 1 if count in (50, 48) else 0
            base = ids[np.argsort(p[ids, axis])[:len(ids)//2]]
            mid = p[base].mean(0)
            angles = np.arange(3)*np.pi*2/3
            tips = base[np.argmax((p[base]-mid)[:, [1-axis,2]] @ np.array([np.cos(angles),np.sin(angles)]),axis=0)]
            top = ids[np.argmax(p[ids,axis])]
            for i, t in enumerate(tips):
                if tips[i-1] != t:
                    result.append((tips[i-1], top, t))
        else:
            local, inv = np.unique(src.ravel(), return_inverse=True)
            part = p[local], n[local], c[local], u[local], b, inv.reshape(-1, 3)
            result.extend(local[simplify(part, target, nw, uw)])
    return np.array(result)


def fit(spec, base, raw):
    profile = spec['source']
    name = spec['model'].removeprefix('clutter_')
    width = float(spec['width_factor'])
    bounds = base[0].min(0), base[0].max(0)
    if profile == 'rings':
        return cover_fragments.TravelScatter(name, int(spec['sides']), width, int(spec['parts'])).mesh(bounds)
    if name == 'jackrabbit_jaw':
        faces = jaw(raw, int(spec['target']), float(spec['normal_weight']), float(spec['uv_weight']))
        return compact(raw, faces, bounds)
    if profile == 'whorl':
        mesh = cover_fragments.whelk(base[4], int(spec['sides']))
        return compact(mesh, mesh[-1], bounds)
    if profile == 'flowers':
        mesh = cover_sprigs.flowers(raw, *islands(raw[0], raw[-1]), name)
    elif profile == 'pads':
        mesh = cover_sprigs.pads(raw, *islands(raw[0], raw[-1]))
    elif profile == 'blades':
        mesh = cover_sprigs.blades(raw, *islands(raw[0], raw[-1]), width, float(spec['density']), name)
    else:
        mesh, bounds = prepare(base, raw, profile, width)
    faces = simplify(mesh, int(spec['target']), float(spec['normal_weight']), float(spec['uv_weight']))
    if spec['leaves']:
        fitted = compact(mesh, faces, bounds)
        mesh = cover_sprigs.basal(fitted, bounds, int(spec['leaves']), bytes.fromhex(spec['green']),
                                 [int(spec['chart']), 0], float(spec['breadth']))
        faces = mesh[-1]
    return compact(mesh, faces, bounds)
