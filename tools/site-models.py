"""Build the visitable adventure sites. Run with Python 3 + NumPy and an output directory."""
import argparse
import importlib
import json
from pathlib import Path
import struct

import numpy as np
import object_finishes
import site_architecture
import site_art as art

groups = ("providers", "sacred", "village", "towns", "banks", "schools", "relics", "wayposts",
          "lodges", "roadside", "shrines", "dwellings")


def surfaces():
    points, tints, finishes = [], [], []
    for index, (poly, tint, pigment) in enumerate(art.faces):
        slot = art.slots.get(index, "Timber" if pigment in art.woods else
                             "Alloy" if pigment in (art.iron, art.brass) else "Weathered")
        for i in range(1, len(poly)-1):
            points.append((poly[0], poly[i], poly[i+1]))
            tints.append(tint)
            finishes.append(slot)
    p = np.array(points)
    ns = np.cross(p[:, 1]-p[:, 0], p[:, 2]-p[:, 0])
    valid = np.linalg.norm(ns, axis=1) > 1e-8
    ns, p, colors, slots = ns[valid], p[valid], np.array(tints)[valid], np.array(finishes)[valid]
    ns /= np.linalg.norm(ns, axis=1, keepdims=True)
    lo, hi = p.min(axis=(0, 1)), p.max(axis=(0, 1))
    # Fit even the largest keep inside the mine workshop's sky visibility probes.
    shade = art.occlusion((p-(lo+hi)/2)*min(1, 7.8/np.linalg.norm(hi-lo)), ns)
    still = np.isin(slots, ("Timber", "Weathered", "Alloy", "Earth", "Bark", "Leaf", "Fungus"))
    colors *= (.94+.14*ns[:, 1, None])
    colors = colors[:, None, :] * np.where(still[:, None, None], shade, 1.15)
    colors *= np.clip(.63+2.55*p[:, :, 1, None], .52, 1.14)
    colors[slots == "Timber"] *= 1.25
    # Interpolate bathymetric tint across the concentric shelves, retaining
    # the sharp colours of separate foam strips and crystal facets.
    for slot in ("Water", "Mana"):
        mask = (slots == slot) & (ns[:, 1] > .85)
        if mask.any():
            _, idx = np.unique(p[mask].reshape(-1, 3), axis=0, return_inverse=True)
            idx = idx.ravel()
            counts = np.bincount(idx)
            sums = np.zeros((len(counts), 3))
            np.add.at(sums, idx, colors[mask].reshape(-1, 3))
            colors[mask] = (sums / counts[:, None])[idx].reshape(-1, 3, 3)
    axis = np.argmax(abs(ns), axis=1)
    uv = np.take_along_axis(p, (axis[:, None, None]+np.array([1, 2])) % 3, 2) * 1.6
    return p, ns, colors, slots, uv


def site_uv(name, p, ns, slots, uv):
    if name in object_finishes.IRONWORK:
        tiles = {"Timber": (.25, .25), "Alloy": (.75, .25), "Weathered": (.75, .75)}
    elif (name in object_finishes.LANDMARKS or name in object_finishes.PASSAGES
          or name.startswith(("object_warehouse_", "object_shrine_"))
          or name.startswith("object_town_") or name in {"object_tavern", "object_marketplace"}
          or name in {"object_provider_windmill", "object_provider_water-wheel"}
          or name in {"object_training_arena", "object_training_colosseum"}
          or (name.startswith("object_bank_") and name != "object_bank_forest-glen")):
        slots[slots == "Bark"] = "Timber"
        slots[slots == "Leaf"] = "Earth"
        tiles = object_finishes.MASONRY
    elif name in {"object_buff_mineral-spring", "object_buff_magic-well", "object_buff_fountain-of-magic",
                  "object_buff_fountain-of-youth", "object_buff_mana-vortex"}:
        # Water sites project the plants separately.
        tiles = object_finishes.MASONRY
    elif np.isin(slots, ("Bark", "Earth", "Fungus", "Leaf")).any():
        # Understory. Preserve the tiled workshop stone and metal on the gate and book.
        tiles = {"Bark": (.25, .25), "Leaf": (.75, .25), "Fungus": (.75, .75), "Earth": (.75, .75)}
    else:
        return
    object_finishes.quadrant_uv(p, ns, slots, uv, tiles)
    # These share the same texture set and roughness. Batch them after unwrapping.
    slots[np.isin(slots, ("Bark", "Leaf", "Fungus"))] = "Earth"
    if "Rainbow" in slots:
        from site_relics import rainbow_uv
        uv[slots == "Rainbow"] = [triangle for quad in rainbow_uv.values()
                                  for triangle in (quad[[0, 1, 2]], quad[[0, 2, 3]])]


def weather_frontage(p, ns, colors, slots):
    """Connected damp courses, rain channels and lichen across masonry joints."""
    for finish in ("Weathered", "Timber"):
        mask = slots == finish
        x, y, z = np.moveaxis(p[mask], 2, 0)
        rain = .5 + .25*np.sin(29*x+17*z+.9*np.sin(6*x-3*y)) + .25*np.cos(21*z-11*x+2*y)
        face = 1 - abs(ns[mask, 1, None])
        wet = np.clip(1 - y*2.9 + .36*np.sin(8*x-5*z) + .28*(rain-.5), 0, 1)
        paint = colors[mask]
        # Preserve heraldic cloth, water, lamps and moving mill fittings.
        grey = paint.mean(axis=2, keepdims=True)
        paint = .91*paint+.09*grey
        paint *= (1.055 - .14*rain*face - .19*wet)[:, :, None]
        if finish == "Weathered":
            moss = wet * np.clip(2*rain-.72, 0, 1)
            paint *= 1 + moss[:, :, None]*np.array([-.12, .062, -.22])
        colors[mask] = paint


def export(folder, name, town):
    p, ns, colors, slots, uv = surfaces()
    site_uv(name, p, ns, slots, uv)
    if town or name in {"object_tavern", "object_marketplace"}:
        # A damp lower course and weather streaks across connected masonry.
        # Keep small lamps warm but avoid bleaching the large crystal facets.
        mask = slots != "Glow"
        x, y, z = np.moveaxis(p[mask], 2, 0)
        damp = np.clip(1.0 - 2.4*y + .16*np.sin(9*x+7*z), 0, 1)
        patina = .87 + .089*np.sin(13*x-6*z)*np.cos(8*z+3*y) - .24*damp
        paint = colors[mask]
        colors[mask] = (.88*paint + .12*paint.mean(axis=2, keepdims=True))*patina[:, :, None]
        colors[~mask] *= .79
    elif (name.startswith(("object_bank_", "object_warehouse_", "object_provider_", "object_training_",
                           "object_keymaster_", "object_magi_window_", "object_shrine_"))
          or name.startswith("object_dwelling")
          or name in object_finishes.IRONWORK
          or name in object_finishes.LANDMARKS and name != "object_buff_temple"
          or name in {"object_combat-place", "object_monolith_entrance"}):
        weather_frontage(p, ns, colors, slots)
    span = np.ptp(p, axis=(0, 1))
    if not np.isfinite(p).all() or np.max(span) > (7 if town else 3) or len(p) > (20000 if town else 12000):
        raise ValueError(f"{name}: check geometry ({len(p)} triangles)")
    write_model(folder, name, p, ns, colors, slots, uv)


def write_model(folder, name, p, ns, colors, slots, uv, *,
                generator="Eternal Wars site-models", materials=None):
    """Write one indexed mesh. Use quarry textures unless given a complete finish table."""
    doc = dict(asset={"version": "2.0", "generator": generator}, nodes=[dict(mesh=0, name=name)],
               scenes=[dict(nodes=[0])], scene=0, accessors=[], bufferViews=[], materials=[], meshes=[dict(primitives=[])])
    if materials is None:
        pictures = ["stone", "normal", "orm"]
        if "Timber" in slots:
            pictures.append("grain")
        doc["textures"] = [dict(source=i) for i in range(len(pictures))]
        doc["images"] = [dict(uri=f"textures/object_quarry_{s}.png") for s in pictures]
    data = bytearray()

    def attr(arr, typ, component=5126):
        data.extend(bytes(-len(data) % 4))
        index = len(doc["accessors"])
        buffer = arr.astype({5126: "<f4", 5125: "<u4", 5123: "<u2", 5121: "u1"}[component])
        doc["bufferViews"].append(dict(buffer=0, byteLength=buffer.nbytes, byteOffset=len(data)))
        data.extend(buffer.tobytes())
        accessor = dict(bufferView=index, componentType=component, count=len(arr), type=typ)
        if typ == "VEC3":
            accessor.update(min=buffer.min(0).tolist(), max=buffer.max(0).tolist())
        if component == 5121:
            accessor["normalized"] = True
        doc["accessors"].append(accessor)
        return index

    for slot in np.unique(slots):
        mask = slots == slot
        coords = p[mask].reshape(-1, 3)
        normal = np.repeat(ns[mask], 3, 0)
        rgba = np.column_stack([np.clip(colors[mask].reshape(-1, 3)*255, 0, 255), np.full(len(coords), 255)])
        values = np.column_stack([coords, normal, uv[mask].reshape(-1, 2), rgba])
        v, ind = np.unique(values.round(6), axis=0, return_inverse=True)
        # glTF reserves the maximum value of each index type for primitive restart.
        index_type = 5123 if len(v) <= 65535 else 5125
        attrs = dict(POSITION=attr(v[:, :3], "VEC3"), NORMAL=attr(v[:, 3:6], "VEC3"),
                     TEXCOORD_0=attr(v[:, 6:8], "VEC2"), COLOR_0=attr(v[:, 8:12], "VEC4", 5121))
        prim = dict(attributes=attrs, indices=attr(ind.ravel(), "SCALAR", index_type), material=len(doc["materials"]))
        doc["meshes"][0]["primitives"].append(prim)
        doc["materials"].append(materials[slot] if materials is not None else object_finishes.material("site", slot))
    data.extend(bytes(-len(data) % 4))
    doc["buffers"] = [dict(byteLength=len(data))]
    js = json.dumps(doc, separators=(",", ":")).encode()
    js += b" "*(-len(js) % 4)
    content = struct.pack("<I4s", len(js), b"JSON")+js+struct.pack("<I4s", len(data), b"BIN\0")+data
    (folder/(name+".glb")).write_bytes(struct.pack("<4sII", b"glTF", 2, 12+len(content))+content)
    print(name, len(p), np.ptp(p, axis=(0, 1)).round(2), *np.unique(slots))


def assemble(folder, selected=None, faction=None):
    """Build complete sites from the same workshop parts, optionally for one style."""
    folder.mkdir(parents=True, exist_ok=True)
    built = []
    for group in selected or groups:
        if faction and group not in ("towns", "lodges", "dwellings"):
            continue
        for key, draw in importlib.import_module("site_"+group).MODELS.items():
            if faction and key.split(".")[1] != faction:
                continue
            art.reset(key)
            draw()
            export(folder, "object_"+key.replace(".", "_"), group == "towns")
            built.append(key)
    return built


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    parser.add_argument("--group", choices=groups, action="append")
    parser.add_argument("--faction", choices=[*site_architecture.STYLES, "neutral"],
                        help="Build one faction's town exterior, lodge and recruit dwellings.")
    args = parser.parse_args()
    if not assemble(args.folder, args.group, args.faction):
        parser.error("No buildings of this faction in the selected groups")
