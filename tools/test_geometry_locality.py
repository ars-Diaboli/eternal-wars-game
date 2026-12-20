"""Set MESHOPTIMIZER to the 1.1 shared library and run python tools/test_geometry_locality.py."""

import os
from pathlib import Path
import runpy
from types import SimpleNamespace
import unittest

from geometry_locality import Locality

ORDER = runpy.run_path(str(Path(__file__).with_name("geometry-order.py")))
SIMPLIFY = runpy.run_path(str(Path(__file__).with_name("geometry-simplify.py")))


class OutlineTests(unittest.TestCase):
    def test_outer_edges_and_holes_are_locked_across_uv_seams(self):
        # A square ring on the ground, split along the diagonal into two UV islands.
        points = [0, 0, 0, 6, 0, 0, 6, 0, 6, 0, 0, 6,
                  2, 0, 2, 4, 0, 2, 4, 0, 4, 2, 0, 4,
                  0, 0, 0, 2, 0, 2, 3, 0, 3]
        ring = [0, 1, 4, 4, 1, 5, 1, 2, 5, 5, 2, 6,
                2, 3, 6, 6, 3, 7, 3, 8, 7, 7, 8, 9]
        filled = ring + [4, 5, 10, 5, 6, 10, 6, 7, 10, 7, 9, 10]
        locks = SIMPLIFY["outline_locks"]
        self.assertEqual(list(locks(points, ring, 128, 1, 8))[:10], [1] * 10)
        self.assertEqual(list(locks(points, filled, 128, 1, 8)), [1] * 4 + [0] * 4 + [1, 0, 0])

    def test_cutouts_and_exposed_branches_bypass_the_simplifier(self):
        for material in ("tree_foliage", "obstacle_tundra_stormfall_bark", "setpiece_leaves"):
            surface = dict(material=material, positions=[0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1],
                           indices=[0, 1, 2, 0, 2, 3])
            with self.subTest(material=material):
                self.assertEqual(SIMPLIFY["make_levels"](surface, None, None), [])

    def test_both_levels_keep_the_outline_and_respect_error_limits(self):
        surface = dict(material="setpiece_stone", positions=[0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1],
                       indices=[0, 1, 2, 0, 2, 3], normals=[], uv=[])
        calls = []

        def capture(*params):
            calls.append((list(params[10]), params[12]))
            return 0

        args = SimpleNamespace(error1=0.001, error2=1, normal_weight=0, uv_weight=0, permissive=True)
        SIMPLIFY["make_levels"](surface, capture, args)
        self.assertEqual(calls, [([1] * 4, 0.001), ([1] * 4, 0.012)])


class OrderTests(unittest.TestCase):
    def test_require_both_cache_wins_without_fetch_regression(self):
        choose = ORDER["choose"]
        base = dict(cache16=1000, cache32=900, fetch_bytes=4096, overdraw=1.5)
        good = dict(base, cache16=940, cache32=880)
        self.assertEqual(choose(dict(stock=base, cache=good)), "cache")
        for key, value in [("cache16", 951), ("cache32", 883), ("fetch_bytes", 4160), ("overdraw", 1.51)]:
            with self.subTest(key=key):
                self.assertEqual(choose(dict(stock=base, cache=good | {key: value})), "stock")
        self.assertEqual(choose(dict(stock=base, cache=good, opaque=good | {"overdraw": 1.4})), "opaque")

    def test_seams_and_coincident_triangles(self):
        import base64
        encode = lambda data: base64.b64encode(data).decode("ascii")
        # A shared position with a different normal must keep both vertices.
        packed = ORDER["records"]([encode(b"AABC"), encode(b"1234")], 4)
        self.assertEqual(len(set(packed)), 4)
        points = [(0, 0, 0), (1, 0, 0), (0, 1, 0), (2, 0, 0)]
        clean = ORDER["cleaned"]([0, 1, 2, 0, 1, 3, 0, 4, 2, 2, 1, 0], [0, 1, 2, 3, 0], points)
        self.assertEqual(clean, [0, 1, 2, 2, 1, 0])


class LocalityTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        path = os.environ.get("MESHOPTIMIZER")
        if not path or not Path(path).is_file():
            raise unittest.SkipTest("Set MESHOPTIMIZER to the meshoptimizer 1.1 shared library")
        cls.locality = Locality(path)

    def test_native_statistics(self):
        quad = [0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0]
        self.assertEqual(self.locality.measure([0, 1, 2, 2, 3, 0], quad, 32),
                         dict(cache16=4, cache32=4, fetch_bytes=128, overdraw=1.0))
        # The first three vertices have left the smaller FIFO when reused.
        stats = self.locality.measure(list(range(18)) + [0, 1, 2], quad * 5, 16)
        self.assertEqual((stats["cache16"], stats["cache32"]), (21, 18))

    def test_ordering_preserves_winding_and_duplicates(self):
        positions = [0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0, 1]
        indices = [0, 1, 3, 1, 2, 3, 0, 2, 1, 0, 3, 2, 0, 1, 3]
        faces = list(zip(indices[::3], indices[1::3], indices[2::3]))
        cached = self.locality.cache(indices, positions)
        for result in (cached, self.locality.overdraw(cached, positions)):
            self.assertEqual(len(result), len(indices))
            self.assertCountEqual(zip(result[::3], result[1::3], result[2::3]), faces)

    def test_first_use_fetch_order_applies_to_every_level(self):
        vertices = [(0, 0, 0), (1, 0, 0), (1, 1, 0), (0, 1, 0), (0, 2, 0), (1, 2, 0)]
        levels = [[2, 5, 0, 2, 0, 3], [2, 5, 0], [5, 4, 1]]
        remap = self.locality.fetch_order(levels[0], [v for vertex in vertices for v in vertex])
        self.assertEqual(remap, [2, 4, 0, 3, 5, 1])  # Unused 1 and 4 follow in their original order.
        reordered = [None] * len(vertices)
        for old, new in enumerate(remap):
            reordered[new] = vertices[old]
        for level in levels:
            self.assertEqual([vertices[i] for i in level], [reordered[remap[i]] for i in level])

    def test_invalid_inputs_are_rejected(self):
        p = [0, 0, 0, 1, 0, 0, 0, 1, 0]
        i = [0, 1, 2]
        for indices, positions, stride in (([-1, 1, 2], p, 16), ([0, 1, 3], p, 16), (i[:2], p, 16),
                                           (i, p[:-1], 16), (i, p[:-1] + [float("nan")], 16),
                                           (i, p[:-1] + [1e100], 16), (i, p, 0), (i, p, 257)):
            with self.subTest(indices=indices, positions=positions, stride=stride), self.assertRaises(ValueError):
                self.locality.measure(indices, positions, stride)
        with self.assertRaises(ValueError):
            self.locality.overdraw(i, p, threshold=0.9)


if __name__ == "__main__":
    unittest.main()
