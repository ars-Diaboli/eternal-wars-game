"""Set MESHOPTIMIZER to the 1.1 shared library and run python tools/test_geometry_locality.py."""

import os
from pathlib import Path
import runpy
from types import SimpleNamespace
import unittest
from unittest.mock import patch

import numpy as np
from conifer_lod import card_errors, leaf_levels
from deadtree_lod import PROFILES as DEADTREE_PROFILES, deadtree_levels
from geometry_locality import Locality
from tree_lod import PROFILES, SHRUB_PROFILES, card_groups, exposure, operations, shrub_cards, shrub_levels, tree_levels

ORDER = runpy.run_path(str(Path(__file__).with_name("geometry-order.py")))
SIMPLIFY = runpy.run_path(str(Path(__file__).with_name("geometry-simplify.py")))
CATALOG = runpy.run_path(str(Path(__file__).with_name("geometry-catalog.py")))


class ScatterTests(unittest.TestCase):
    def test_partial_cut_restores_a_lost_chip_without_restoring_an_interior_edge(self):
        # A square stone with a redundant central vertex, then a small separate chip.
        surface = dict(positions=[0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1, .5, 0, .5,
                                  1.6, 0, .2, 1.8, 0, .2, 1.7, 0, .5],
                       indices=[0, 1, 4, 1, 2, 4, 2, 3, 4, 3, 0, 4, 5, 6, 7], material="scatter")
        square = [0, 1, 2, 2, 3, 0]
        result = CATALOG["recover_scatter"](surface, 1, surface["indices"], square)
        self.assertEqual(len(result), 9)
        self.assertIn([5, 6, 7], np.array(result).reshape(-1, 3).tolist())
        self.assertNotIn(4, result)

    def test_removing_the_only_visible_chip_does_not_count_as_a_cut(self):
        surface = dict(positions=[0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1],
                       indices=[0, 1, 2, 2, 3, 0], material="scatter")
        self.assertIsNone(CATALOG["recover_scatter"](surface, 1, surface["indices"], [0, 1, 2]))


class ConiferTests(unittest.TestCase):
    def setUp(self):
        self.cards = np.array([[0, 3, 2, 0, 1, 3, 2, 3, 5, 2, 5, 4]])
        self.uv = np.array([[0, 1], [1, 1], [0, .5], [1, .5], [0, 0], [1, 0]])
        self.points = np.column_stack((self.uv, np.zeros((6, 2))))

    def test_bend_and_diagonal_are_included_in_displacement(self):
        self.assertEqual(card_errors(self.points, self.uv, self.cards)[0], 0)
        self.points[[1, 3, 5], 2] = [2, 1, 0]
        self.points[[2, 3], 3] = .25
        self.assertAlmostEqual(card_errors(self.points, self.uv, self.cards)[0], .75)

    def test_unknown_strip_and_uv_seam_are_rejected(self):
        with self.assertRaises(ValueError):
            card_errors(self.points, self.uv, self.cards[:, ::-1])
        self.uv[2, 0] = .2
        with self.assertRaises(ValueError):
            card_errors(self.points, self.uv, self.cards)

    def test_only_buried_cards_are_removed_and_winding_is_kept(self):
        leaves = dict(indices=(self.cards + np.arange(3)[:, None] * 6).flatten().tolist(),
                      positions=self.points[:, :3].flatten().tolist() * 3,
                      uv=self.uv.flatten().tolist() * 3, cutout=True)
        with patch("conifer_lod.overlap", return_value=[0, 3, 5]):
            middle, far = leaf_levels([dict(positions=[0, -100, 0]), leaves], 1)
        self.assertEqual(middle, [0, 5, 4, 0, 1, 5, 6, 11, 10, 6, 7, 11])
        self.assertEqual(far, middle[:6])


class TreeCanopyTests(unittest.TestCase):
    def test_group_disconnected_cards_even_when_triangles_are_interleaved(self):
        faces = np.array([[0, 3, 2], [4, 7, 6], [0, 1, 3], [4, 5, 7]])
        cards, groups = card_groups(faces, 8)
        self.assertEqual(cards, [[0, 2], [1, 3]])
        np.testing.assert_array_equal(groups, [0, 1, 0, 1])

    def test_exposure_respects_transparent_holes_in_the_upper_card(self):
        points = np.array([[0., 0, 0], [1, 0, 0], [0, 0, 1]])
        points = np.vstack([points, points + [0, .01, 0]])
        faces = np.arange(6).reshape(2, 3)
        uv = np.array([[.25, .25]] * 3 + [[.75, .25]] * 3)
        scores = exposure(points, faces, uv, np.array([[True, False]]), 1, np.array([0, 1]))
        self.assertGreater(scores[0], 0)
        self.assertEqual(scores[1], 0)

    def test_only_the_known_strip_is_flattened_and_keeps_winding(self):
        strip = np.array([0, 3, 2, 0, 1, 3, 2, 3, 5, 2, 5, 4])
        uv = np.array([[0, 1], [1, 1], [0, .5], [1, .5], [0, 0], [1, 0]])
        choices = operations([strip, strip[::-1]], np.zeros((6, 3)), uv, [0, 0], 1)
        self.assertEqual([(k, c.tolist()) for _, k, c in choices if c is not None],
                         [(0, [0, 5, 4, 0, 1, 5])])

    def test_changed_mesh_cannot_reuse_pins(self):
        with patch.dict(PROFILES, {"tree_test": {"signature": "old"}}):
            with self.assertRaisesRegex(ValueError, "review tree-lod.json"):
                tree_levels(Path("tree_test.json"), {"signature": "new"}, 1, None)


class ShrubCanopyTests(unittest.TestCase):
    def setUp(self):
        strip = [0, 3, 2, 0, 1, 3, 2, 3, 5, 2, 5, 4]
        self.leaves = dict(indices=strip + [6, 9, 8, 6, 7, 9], positions=[0.] * 30)

    def test_flatten_and_drop_use_first_triangle_and_respect_sample_pins(self):
        recipe = dict(flatten=[0], drop=[4])
        self.assertEqual(shrub_cards(self.leaves, recipe), [0, 5, 4, 0, 1, 5])
        pins = np.zeros(10, dtype=np.uint8)
        pins[[2, 7]] = 1
        self.assertEqual(shrub_cards(self.leaves, recipe, pins), self.leaves["indices"])

    def test_reviewed_edits_reject_invalid_card_ids_and_topology(self):
        for recipe in (dict(drop=[1]), dict(flatten=[4]), dict(drop=[0], flatten=[0]), dict(drop=[0, 4])):
            with self.subTest(recipe=recipe), self.assertRaises(ValueError):
                shrub_cards(self.leaves, recipe)

    def test_changed_mesh_cannot_reuse_card_selections(self):
        with patch.dict(SHRUB_PROFILES, {"shrub_test": {"signature": "old"}}):
            with self.assertRaisesRegex(ValueError, "review shrub-lod.json"):
                shrub_levels(Path("shrub_test.json"), {"signature": "new"}, None)


class DeadTreeTests(unittest.TestCase):
    def replay(self, middle, far, signature="current"):
        # Vertices 0/5 and 1/6 are copies on opposite sides of a bark seam.
        surface = dict(indices=[1, 2, 0, 0, 2, 3, 5, 3, 4, 4, 7, 8],
                       positions=[0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0, -1, 1, 0,
                                  0, 0, 0, 1, 0, 0, -2, 1, 0, -1, 2, 0],
                       uv=[0, 0, .1, 0, .1, 1, .2, 1, .3, 1, 1, 0, .9, 0, .4, 1, .3, .9])
        profile = dict(signature=signature, levels=[middle, far])
        with patch.dict(DEADTREE_PROFILES, {"deadtree_test": profile}):
            return deadtree_levels(Path("deadtree_test.json"), dict(signature="current", surfaces=[surface]))

    def test_signed_corners_wrap_and_far_cut_uses_surviving_faces_in_order(self):
        cuts, totals = self.replay([[3]], [[-1]])
        self.assertEqual(totals, [4, 3, 1])
        self.assertEqual(cuts, [[[1, 2, 3, 6, 3, 4, 4, 7, 8], [4, 7, 8]]])

    def test_two_edges_can_taper_to_the_same_tip_in_one_pass(self):
        cuts, totals = self.replay([[3]], [[1, -3]])
        self.assertEqual(totals, [4, 3, 1])
        self.assertEqual(cuts[0][-1], [4, 7, 8])

    def test_reject_stale_import_and_invalid_or_conflicting_corners(self):
        with self.assertRaisesRegex(ValueError, "review deadtree-lod.json"):
            self.replay([[3]], [[-1]], signature="old")
        for batch in ([0], [13], [3, 7], [3, 1]):
            with self.subTest(batch=batch), self.assertRaises(ValueError):
                self.replay([batch], [[-1]])


class CatalogTests(unittest.TestCase):
    def setUp(self):
        self.square = [0, 1, 2, 0, 2, 3]
        self.surface = dict(material="stone", cutout=False, positions=[0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1],
                            indices=self.square * 3)

    def test_overlapping_materials_do_not_inflate_side(self):
        side = CATALOG["equivalent_side"]
        self.assertAlmostEqual(side([self.surface]), side([self.surface, self.surface]))

    def test_spray_geometry_counts_towards_both_switches(self):
        useful = CATALOG["useful_pair"]
        source = self.square * 400
        cuts = [self.square * 380, self.square * 360]
        self.assertTrue(useful(source, cuts, 0))
        self.assertFalse(useful(source, cuts, 800))
        self.assertFalse(useful(source, cuts[:1], 0))
        self.assertTrue(useful(source, [self.square * 368, self.square * 336], 800))

    def test_stone_pins_material_changes_but_allows_different_projections_on_one_face(self):
        surface = dict(positions=[0, 0, 0, 0, 0, 0, 1, 0, 0, 1, 0, 0],
                       uv=[.05, .01, .49, .49, .49, .1, .51, .1], quadrants=True)
        self.assertEqual(CATALOG["atlas_locks"](surface).tolist(), [0, 0, 1, 1])

    def test_stone_rejects_even_short_edges_between_texture_quadrants(self):
        surface = dict(self.surface, material="setpiece_stone", quadrants=True,
                       uv=[.48, .1, .49, .1, .49, .2, .48, .2, .51, .1],
                       positions=self.surface["positions"] + [1, 0, 0])
        screen = CATALOG["screen"]
        self.assertEqual(screen(surface, 1, [self.square], True, None, None, True)[0], 0)
        failures, locks = screen(surface, 1, [[0, 4, 2, 0, 2, 3]], True, None, None, True)
        self.assertEqual(failures, 1)
        self.assertEqual(locks.tolist(), [1, 0, 1, 0, 1])

    def test_landscape_cuts_keep_texture_regions_even_during_an_outline_retry(self):
        for material in ("Fieldwork", "Understory"):
            surface = dict(self.surface, material=material, quadrants=True, landscape_atlas=True,
                           uv=[.1, .1, .4, .1, .4, .4, .1, .4, .6, .1],
                           positions=self.surface["positions"] + [1, 0, 0])
            self.assertEqual(CATALOG["atlas_locks"](surface).tolist(), [0, 1, 0, 0, 1])
            cuts = [self.square, [0, 4, 2, 0, 2, 3]]
            failed, _ = CATALOG["screen"](surface, 1, cuts, True, None, None, False, check_atlas=False)
            self.assertEqual(failed, 1)
            self.assertEqual(cuts, [self.square, self.square])

    def test_thin_straps_retry_only_accepts_two_useful_steps(self):
        surface = dict(self.surface, material="Fieldwork", indices=self.square*100, quadrants=True,
                       landscape_atlas=True, uv=[.1, .1, .4, .1, .4, .4, .1, .4])

        def candidate(surface, simplify, options, *, target_triangles, pinned):
            if options.normal_weight < .1:
                return []
            return [self.square * (target_triangles//2)]

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, _ = CATALOG["complete_pair"](surface, 1, None, [], fixed=0)
        self.assertTrue(CATALOG["useful_pair"](surface["indices"], cuts, 0))

    def test_cutouts_are_never_simplified(self):
        self.surface["cutout"] = True
        self.assertEqual(CATALOG["checked"](self.surface, 1, None), ([], 0))
        self.assertEqual(CATALOG["checked"](self.surface, 1, None, woody=True), ([], 0))
        self.assertEqual(CATALOG["complete_pair"](self.surface, 1, None, []), ([], 0))

    def test_packed_miss_pins_long_face_endpoints_but_not_other_islands(self):
        surface = dict(positions=[-1, 0, 0, 1, 0, 0, 0, 0, 1, 3, 0, 0, 4, 0, 0, 4, 0, 1],
                       indices=[0, 1, 2, 3, 4, 5])
        pins = CATALOG["projection_locks"](surface, 1, np.array([1, 0, 0]), {(50, 0): [(-50, 1)]})
        self.assertEqual(pins.tolist(), [1, 1, 1, 0, 0, 0])

    def test_disconnected_far_mesh_can_restore_one_island(self):
        surface = dict(positions=self.surface["positions"] + [2, 0, 0, 3, 0, 0, 3, 0, 1, 2, 0, 1],
                       material="Ground cover")
        other = [i + 4 for i in self.square]
        surface["indices"] = (self.square + other) * 2
        far = self.square + other
        middle, last = CATALOG["split_islands"](surface, 1, far)
        self.assertEqual(middle, self.square * 2 + other)
        self.assertEqual(last, far)

    def test_equal_error_cuts_split_the_available_collapses(self):
        def candidate(*args, target_triangles, **kwargs):
            return [self.square * (2 if target_triangles > 2 else 1)]

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, _ = CATALOG["complete_pair"](self.surface, 1, None, [self.square])
        self.assertEqual(cuts, [self.square * 2, self.square])

    def test_secondary_surface_can_contribute_only_a_far_cut(self):
        def candidate(surface, simplify, options, **kwargs):
            return [self.square] if options.error1 > .008 else []

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, _ = CATALOG["complete_pair"](self.surface, 1, None, [])
        self.assertEqual(cuts, [self.surface["indices"], self.square])

    def test_motion_and_light_surfaces_do_not_lose_parts(self):
        for material in ("Sails", "Paddles", "MillSaw", "MineMotion", "MineAir", "MineHeat", "Glow", "Portal"):
            self.assertEqual(CATALOG["checked"](dict(self.surface, material=material), 1, None), ([], 0))

    def test_atlas_locks_only_positions_with_distinct_uvs(self):
        surface = dict(positions=[0, 0, 0, 1, 0, 0] * 2, uv=[0, 0, .1, 0, .5, 0, .1, 0])
        self.assertEqual(CATALOG["atlas_locks"](surface).tolist(), [1, 0, 1, 0])

    def test_pool_locks_the_tinted_water_and_its_contact_with_the_bank(self):
        surface = dict(positions=[0,.1,0, 1,.1,0, 1,.1,1, 0,.3,1, 0,.1,1],
                       uv=[.1,.8, .2,.7, .3,.35, .3,.35, .2,.1])
        self.assertEqual(CATALOG["pool_locks"](surface).tolist(), [1, 1, 1, 0, 0])
        surface["positions"][1] = .25
        with self.assertRaisesRegex(ValueError, "level water surface"):
            CATALOG["pool_locks"](surface)

    def test_pond_rejects_texture_stretch_inside_an_unchanged_outline(self):
        # Two coincident vertices at the edge of different atlas islands.
        surface = dict(self.surface, material="setpiece_stone",
                       positions=self.surface["positions"] + [0, 0, 0],
                       uv=[0, 0, .1, 0, .1, .1, 0, .1, .5, 0])
        with patch.object(CATALOG["builder"], "make_levels", return_value=[[4, 1, 2, 4, 2, 3]]):
            self.assertEqual(CATALOG["checked"](surface, 1, None, refine=True, attempts=0), ([], 1))

    def test_guard_locks_preserve_the_front_outline(self):
        front = dict(self.surface, positions=[0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0])
        self.assertEqual(CATALOG["guard_locks"](front).tolist(), [1, 1, 1, 1])
        side = CATALOG["equivalent_side"]
        self.assertGreater(side([front], guard=True), side([front]))

    def test_idle_poses_preserve_input_and_respect_motion_channels(self):
        points = np.array(self.surface["positions"], dtype=float).reshape(-1, 3)
        motion = np.zeros((len(points), 2))
        rest = list(CATALOG["guard_views"](points, motion))
        motion[1, 0], motion[2, 1] = 1.5, 1
        moving = list(CATALOG["guard_views"](points, motion))
        self.assertEqual(len(moving), 9)
        np.testing.assert_array_equal(points.flatten(), self.surface["positions"])
        np.testing.assert_array_equal(np.array(rest)[:, [0, 3]], np.array(moving)[:, [0, 3]])
        for i in (1, 2):
            self.assertFalse(np.allclose(np.array(rest)[:, i], np.array(moving)[:, i]))

    def test_branch_retry_pins_a_lost_corner_and_keeps_the_smaller_safe_cut(self):
        attempts = []

        def candidate(*args, **kwargs):
            pinned = kwargs.get("pinned")
            if pinned is not None:
                attempts.append(pinned.tolist())
                return [self.square]
            if "outline" in kwargs:
                return [self.square * 2]
            return [[0, 1, 2]]

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, rejected = CATALOG["checked"](self.surface, 1, None, woody=True)
        self.assertEqual(cuts, [self.square])
        self.assertEqual(attempts[0][3], 1)
        self.assertGreater(rejected, 0)

    def test_unsafe_medium_keeps_full_geometry_and_far_slot(self):
        def candidate(*args, **kwargs):
            return [[0, 1, 2] * 3, self.square]

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, rejected = CATALOG["checked"](self.surface, 1, None)
        self.assertEqual(cuts, [self.surface["indices"], self.square])
        self.assertGreater(rejected, 0)

    def test_unsafe_far_retains_accepted_medium(self):
        def candidate(*args, **kwargs):
            return [self.square, [0, 2, 3]]

        with patch.object(CATALOG["builder"], "make_levels", candidate):
            cuts, rejected = CATALOG["checked"](self.surface, 1, None)
        self.assertEqual(cuts, [self.square])
        self.assertGreater(rejected, 0)

    def test_far_retry_keeps_the_accepted_travel_cut(self):
        middle = self.square * 2
        # A missing triangle forces a retry. The new locks make the first
        # cut more expensive, while the new second cut is safe.
        trials = [[middle, [0, 1, 2]], [self.surface["indices"], self.square]]
        with patch.object(CATALOG["builder"], "make_levels", side_effect=trials):
            cuts, rejected = CATALOG["checked"](self.surface, 1, None, woody=True, refine=True, paired=True)
        self.assertEqual(cuts, [middle, self.square])
        self.assertEqual(rejected, 1)

    def test_far_retry_must_improve_the_travel_count(self):
        middle = self.square * 2
        trials = [[middle, [0, 1, 2]], [self.surface["indices"], middle]]
        with patch.object(CATALOG["builder"], "make_levels", side_effect=trials):
            cuts, _ = CATALOG["checked"](self.surface, 1, None, woody=True, refine=True, paired=True)
        self.assertEqual(cuts, [middle])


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
