"""Bake local colour and foliage grouping once, before writing the shared geometry (ADR-586).
The sources are Y-up, in metres. Keep UVs, winding, triangle counts, roots and overall bounds.
"""
import math
import struct


def entry(table, index):
    if type(index) is not int or not 0 <= index < len(table):
        raise ValueError("Invalid glTF table index")
    return table[index]


def element_offsets(doc, binary, accessor, width, alignment):
    """Bound each element to its view and that view to the declared GLB buffer and actual bytes."""
    view = entry(doc["bufferViews"], accessor.get("bufferView"))
    base, length = view.get("byteOffset", 0), view.get("byteLength")
    start, count = accessor.get("byteOffset", 0), accessor.get("count")
    stride = view.get("byteStride", width)
    size = doc["buffers"][0].get("byteLength")
    if (view.get("buffer") != 0 or "sparse" in accessor
            or any(type(v) is not int or v < 0 for v in (base, length, start, count, stride, size))
            or not count or stride < width or stride % alignment or start % alignment or base % alignment
            or base + length > size or size > len(binary) or start + (count - 1) * stride + width > length):
        raise ValueError("Invalid GLB element range")
    return range(base + start, base + start + count * stride, stride)


def vectors(doc, binary, index, dimensions=3):
    accessor = entry(doc["accessors"], index)
    if (accessor["type"] != f"VEC{dimensions}" or accessor["componentType"] != 5126
            or accessor.get("normalized", False)):
        raise ValueError(f"Expected float{dimensions} authoring data")
    vector = struct.Struct("<" + "f" * dimensions)
    offsets = element_offsets(doc, binary, accessor, vector.size, 4)
    values = [vector.unpack_from(binary, offset) for offset in offsets]
    if not all(math.isfinite(v) for point in values for v in point):
        raise ValueError("Nonfinite vertex")
    return offsets, values


def lobes(doc, binary, part, positions, height):
    """The two broadleaves use bent six-vertex fans. Taper tips in valleys between crown lobes."""
    offsets, points = positions
    accessor = entry(doc["accessors"], part.get("indices"))
    code = {5121: "B", 5123: "H", 5125: "I"}[accessor["componentType"]]
    width = struct.calcsize(code)
    start = element_offsets(doc, binary, accessor, width, width).start
    if len(points) % 6 or accessor["count"] != 2 * len(points):
        raise ValueError("Unexpected broadleaf fan topology")
    limits = [(min(axis), max(axis)) for axis in zip(*points)]
    for first in range(0, len(points), 6):
        indices = struct.unpack_from("<12" + code, binary, start + first * 2 * struct.calcsize("<" + code))
        if {i - first for i in indices} != set(range(6)):
            raise ValueError("Canopy cards must have independent vertices")
        x, y, z = points[first]
        valley = max(0, math.cos(5 * math.atan2(z, x) + 3 * y / height))
        for row in (2, 4):
            i = first + row
            pair = points[i:i + 2]
            # Leave extremities and both root vertices untouched.
            if any(value in limits[k] for point in pair for k, value in enumerate(point)):
                continue
            amount = 0.11 * row * valley
            for j in (0, 1):
                point = [a + (b - a) * amount / 2 for a, b in zip(pair[j], pair[1-j])]
                struct.pack_into("<fff", binary, offsets[i+j], *point)


def grade(doc, binary, part, recipe):
    if recipe in ("wood", "bark"):
        return
    attrs = part["attributes"]
    positions = vectors(doc, binary, attrs["POSITION"])
    points = positions[1]
    _, normals = vectors(doc, binary, attrs["NORMAL"])
    offsets, colours = vectors(doc, binary, attrs["COLOR_0"])
    height = max(y for _, y, _ in points)
    if height <= 0 or not len(points) == len(colours) == len(normals):
        raise ValueError("Invalid Y-up source")
    if recipe == "canopy":
        lobes(doc, binary, part, positions, height)
    for offset, (x, y, z), (_, up, _), (r, g, b) in zip(offsets, points, normals, colours):
        h = max(0, y / height)
        sky = max(0, up)
        if recipe in ("canopy", "understory"):
            # Broad areas of warm tips and cooler sheltered foliage. Keep the flower atlas intact.
            group = math.cos(5 * math.atan2(z, x) + 3 * h)
            lift = 0.86 + 0.5 * h - 0.19 * group
            gains = (lift * (0.8 + 0.34*h), lift, lift * (1.38 - 0.34*h))
        elif recipe == "granite":
            light = 0.92 + 0.30*h + 0.24*sky
            gains = (light * 0.9, light * 1.09, light * 1.29)
        elif recipe == "basalt":
            light = 0.78 + 0.30*h + 0.46*sky
            gains = (light * 0.94, light, light * 1.1)
        elif recipe == "desert":
            # Pick out upper rails, rims and the well coping against the brown ground.
            light = 0.85 + 0.46*h + 0.32*sky
            gains = (light, light * 1.11, light * 1.22)
        elif recipe == "moss":
            # The artist's green mask distinguishes growth from exposed rock.
            moss = min(1, max(0, (g-r)*10)) * sky
            light = 0.87 + 0.29*h + 0.24*sky
            gains = (light*(1+0.12*moss), light*(1+0.28*moss), light*1.14)
        else:
            raise ValueError(recipe)
        colour = [min(1, value * gain) for value, gain in zip((r, g, b), gains)]
        struct.pack_into("<fff", binary, offset, *colour)
