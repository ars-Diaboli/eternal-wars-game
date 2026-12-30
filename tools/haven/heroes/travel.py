"""Fit LOD0 riders to a 1.86-unit figure on one cell, ~100 × 95 px at 1440p.

The map uses 10,000 triangles at travel zoom and 35,000 at intermediate zoom.
Keep the original paint, rig, UVs and authored shading on surviving vertices.
"""
import argparse
from functools import partial
from concurrent.futures import ProcessPoolExecutor
from pathlib import Path
from struct import pack
import subprocess

import numpy as np

from assemble import HERE, roster
from check import travel, verify
from optimise import reduce_file


LIMITS = {'travel': 10_000, 'lod1': 35_000}


def protect_tack(arrays, mount, locks, attrs):
    """Keep long leather reins intact, including the small fitting at the bit."""
    p = arrays['POSITION']
    finish = arrays['TEXCOORD_0'][:,0]
    leather = mount[finish[mount[:,0]]==7]
    # Find individual straps by connectivity. Never pin a nearby breastplate
    # in place of a rein, even if they have the same finish and owner bone.
    parent = np.arange(len(p))
    while True:
        roots = parent[leather]
        low = roots.min(axis=1)
        if (roots==low[:,None]).all():
            break
        np.minimum.at(parent,roots,low[:,None])
        parent = parent[parent]
    components = parent[leather[:,0]]
    for root in np.unique(components):
        strip = leather[components==root]
        ids = np.unique(strip)
        x,y,_ = p[ids].T
        # A long return runs across the open space below the jaw. Short
        # cheek and nose bands meet it at the front of the head.
        if x.max()<.62 or y.min()<.72 or y.min()>1.0 or np.ptp(x)<.35:
            continue
        attrs[ids] *= 3
        # Pin triangles, not single vertices. Otherwise the tube can collapse
        # into disconnected slivers even with the two end points held.
        for at in np.linspace(x.min(),x.max(),1+int(np.ceil(np.ptp(x)/.10))):
            nearest = np.abs(p[strip,0]-at).mean(axis=1).argmin()
            locks[strip[nearest]] = 1
        bit = p[ids[x.argmax()]]
        nearby = np.linalg.norm(p-bit,axis=1)<.034
        ring = mount[(finish[mount[:,0]]==1) & nearby[mount].all(axis=1)]
        if len(ring):
            centres = p[ring,:2].mean(axis=1)
            locks[ring[centres.argmin(axis=0)]] = 1
            locks[ring[centres.argmax(axis=0)]] = 1
        cheek = leather[nearby[leather].any(axis=1)]
        attrs[np.unique(cheek)] *= 2


def simplify(arrays, faces, names, cap):
    p = arrays['POSITION']
    joint = arrays['JOINTS_0'][:,0]
    cloth = joint == names.index('Pennon_C_hero')
    flag = cloth[faces[:,0]]
    hero = np.array([n.endswith('_hero') for n in names])[joint[faces[:,0]]]
    indices = np.concatenate((faces[flag],faces[hero&~flag],faces[~hero])).astype('<u4')
    locks = np.zeros(len(p),dtype='u1')
    # Lock an entire triangle at each extremum so the last collapse of a
    # small, disconnected detail cannot remove its anchor (e.g. spear tip).
    a,b,c = p[indices].transpose(1,0,2)
    area = np.linalg.norm(np.cross(b-a,c-a),axis=1)
    # At travel zoom the silhouettes of narrow feathers and mantles are
    # important. Hold representative upward-facing panels over the rider.
    shoulder = np.isin(joint,[names.index(n) for n in ('UpperArm_L_hero','UpperArm_R_hero','Skull_C_hero')])
    candidates = np.flatnonzero(shoulder[indices[:,0]] & (area>.000025))
    center = (a[candidates]+b[candidates]+c[candidates])/3
    top = center[:,1].argsort()[::-1]
    _, first = np.unique(np.floor(center[top][:,[0,2]]/.035),axis=0,return_index=True)
    locks[indices[candidates[top[first]]]] = 1
    anchors = [p.argmin(0),p.argmax(0)]
    for bone in ('Skull_C_hero','Wrist_L_hero','Wrist_R_hero'):
        selected = np.flatnonzero(joint==names.index(bone))
        anchors.extend([selected[p[selected].argmin(0)],selected[p[selected].argmax(0)]])
    for v in np.unique(anchors):
        adjacent = np.flatnonzero((indices==v).any(axis=1))
        locks[indices[adjacent[area[adjacent].argmax()]]] = 1
    attrs = np.column_stack((arrays['NORMAL'],arrays['COLOR_0']))
    attrs *= np.asarray([4 if n.startswith(('Skull_','Wrist_')) else 1.6
                         if n.endswith('_hero') else 1 for n in names])[joint,None]
    protect_tack(arrays,faces[~hero],locks,attrs)
    packet = (pack('<5I',len(p),indices.size,int(flag.sum())*3,cap,int(hero.sum())*3)
              +p.tobytes()+attrs.astype('<f4').tobytes()+indices.tobytes()+locks.tobytes())
    raw = subprocess.check_output(['node',HERE/'travel.mjs'],input=packet)
    triangles = np.frombuffer(raw,'<u4').reshape(-1,3)
    a,b,c = p[triangles].transpose(1,0,2)
    triangles = triangles[np.linalg.norm(np.cross(b-a,c-a),axis=1)>0]
    keep, remap = np.unique(triangles.ravel(),return_inverse=True)
    if not 0<len(triangles)<=cap or not np.isin(np.flatnonzero(locks),keep).all():
        raise ValueError(f'Travel mesh has {len(triangles)} triangles or lost an extremum')
    return keep, remap.astype(faces.dtype).ravel()


def build(source, dest, tier):
    cap = LIMITS[tier]
    reduce_file(source,dest,tier,partial(simplify,cap=cap))
    count, _, xyz, ids = verify(dest,cap)
    width,height,tiny = travel(xyz,ids)
    return f'{source.stem} {count} triangles, {width} × {height} px, {tiny}% below 2 px²'


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--source',required=True,type=Path,help='LOD0 GLB directory')
    parser.add_argument('--out',required=True,type=Path,help='Map GLB directory')
    parser.add_argument('--tier', choices=LIMITS, default='travel')
    parser.add_argument('--only',nargs='+',choices=['-'.join(k) for k in roster()])
    parser.add_argument('--jobs',type=int,default=4)
    args = parser.parse_args()
    if args.source.resolve()==args.out.resolve():
        parser.error('Choose a separate output directory to preserve LOD0')
    args.out.mkdir(parents=True,exist_ok=True)
    names = args.only or ['-'.join(k) for k in roster()]
    with ProcessPoolExecutor(args.jobs) as pool:
        jobs = [pool.submit(build,args.source/(n+'.glb'),args.out/(n+'.glb'),args.tier) for n in names]
        for job in jobs:
            print(job.result(),flush=True)


if __name__=='__main__':
    main()
