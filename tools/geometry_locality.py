"""Offline meshoptimizer 1.1 measurements and permutations for indexed triangle meshes.

Positions are flat XYZ floats. The stride passed to measure is the packed vertex
size in bytes for the fetch model. All four metrics are estimates, not GPU counters.
"""

import ctypes as ct
import math
from pathlib import Path


# https://github.com/zeux/meshoptimizer/blob/v1.1/src/meshoptimizer.h#L564-L602
_UInt = ct.c_uint
_Size = ct.c_size_t
_Float = ct.c_float
_Indices = ct.POINTER(_UInt)
_Positions = ct.POINTER(_Float)
_XYZ_BYTES = 3 * ct.sizeof(_Float)
_UNUSED = 0xFFFFFFFF


class _CacheStats(ct.Structure):
    _fields_ = [("vertices_transformed", _UInt), ("warps_executed", _UInt), ("acmr", _Float), ("atvr", _Float)]


class _FetchStats(ct.Structure):
    _fields_ = [("bytes_fetched", _UInt), ("overfetch", _Float)]


class _OverdrawStats(ct.Structure):
    _fields_ = [("pixels_covered", _UInt), ("pixels_shaded", _UInt), ("overdraw", _Float)]


def _buffers(indices, positions, *, triangles=True):
    if len(positions) % 3 or (triangles and len(indices) % 3):
        raise ValueError("expected flat XYZ positions and complete triangles")
    vertices = len(positions) // 3
    if vertices > _UNUSED or len(indices) > _UNUSED:
        raise ValueError("mesh exceeds 32-bit index range")
    if any(type(i) is not int or not 0 <= i < vertices for i in indices):
        raise ValueError("invalid vertex index")
    try:
        xyz = (_Float * len(positions))(*positions)
    except (TypeError, OverflowError) as error:
        raise ValueError("expected numeric positions") from error
    if not all(map(math.isfinite, xyz)):
        raise ValueError("positions must be finite float32 values")
    return (_UInt * len(indices))(*indices), xyz, vertices


class Locality:
    def __init__(self, path):
        lib = ct.CDLL(str(Path(path).resolve(strict=True)))

        def bind(name, result, *args):
            function = getattr(lib, "meshopt_" + name)
            function.argtypes = args
            function.restype = result
            return function

        self._cache_stats = bind("analyzeVertexCache", _CacheStats, _Indices, _Size, _Size, _UInt, _UInt, _UInt)
        self._fetch_stats = bind("analyzeVertexFetch", _FetchStats, _Indices, _Size, _Size, _Size)
        self._overdraw_stats = bind("analyzeOverdraw", _OverdrawStats, _Indices, _Size, _Positions, _Size, _Size)
        self._cache = bind("optimizeVertexCache", None, _Indices, _Indices, _Size, _Size)
        self._overdraw = bind("optimizeOverdraw", None, _Indices, _Indices, _Size, _Positions, _Size, _Size, _Float)
        self._fetch = bind("optimizeVertexFetchRemap", _Size, _Indices, _Indices, _Size, _Size)

    def measure(self, indices, positions, stride) -> dict[str, int | float]:
        """Estimate FIFO transforms, fetched bytes and opaque shaded/covered pixels."""
        if type(stride) is not int or not 1 <= stride <= 256:
            raise ValueError("vertex stride must be 1 to 256 bytes")
        src, xyz, vertices = _buffers(indices, positions)
        if not src:
            return {"cache16": 0, "cache32": 0, "fetch_bytes": 0, "overdraw": 0.0}
        return {
            "cache16": self._cache_stats(src, len(src), vertices, 16, 0, 0).vertices_transformed,
            "cache32": self._cache_stats(src, len(src), vertices, 32, 0, 0).vertices_transformed,
            "fetch_bytes": self._fetch_stats(src, len(src), vertices, stride).bytes_fetched,
            "overdraw": self._overdraw_stats(src, len(src), xyz, vertices, _XYZ_BYTES).overdraw,
        }

    def cache(self, indices, positions) -> list[int]:
        """Reorder triangles within one draw to encourage vertex reuse."""
        src, _, vertices = _buffers(indices, positions)
        output = (_UInt * len(src))()
        if src:
            self._cache(output, src, len(src), vertices)
        return output[:]

    def overdraw(self, indices, positions, threshold=1.05) -> list[int]:
        """Apply to cache-ordered opaque triangles. The threshold limits cache tradeoffs."""
        if type(threshold) not in (int, float) or not 1 <= threshold <= 3.4028234663852886e38:
            raise ValueError("threshold must be a finite float32 value of at least 1")
        src, xyz, vertices = _buffers(indices, positions)
        output = (_UInt * len(src))()
        if src:
            self._overdraw(output, src, len(src), xyz, vertices, _XYZ_BYTES, threshold)
        return output[:]

    def fetch_order(self, indices, positions) -> list[int]:
        """Return old-to-new indices for every vertex, including ones only used by other LODs."""
        src, _, vertices = _buffers(indices, positions, triangles=False)
        if not src:
            return list(range(vertices))
        remap = (_UInt * vertices)()
        next_index = self._fetch(remap, src, len(src), vertices)
        for old, new in enumerate(remap):
            if new == _UNUSED:
                remap[old] = next_index
                next_index += 1
        if next_index != vertices:
            raise ValueError("incomplete vertex fetch permutation")
        return remap[:]
