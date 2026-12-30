"""Verify the screened static scenery recipes without a native simplifier."""
from pathlib import Path
import unittest
from unittest.mock import Mock, patch

import numpy as np

from scenery_lod import (PROFILES, builder, decode_locks, encode_locks, index_digest,
                         leaf_cards, obstacle_cut, scenery_levels)


class SceneryLevelTests(unittest.TestCase):
    def setUp(self):
        self.path = Path("obstacle_sample.json")
        self.source = [0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5]
        self.surface = dict(indices=self.source, positions=[0.] * 18)
        self.data = dict(signature="import", surfaces=[self.surface])
        self.middle = self.source[:6]
        self.far = self.source[:3]
        self.pins = [1, 0, 1, 0, 0, 1]
        self.mask = encode_locks(self.pins)
        self.catalog = Mock(return_value=[[self.source[:9], self.far]])
        self.reduce = self.enterContext(patch.object(builder, "make_levels", return_value=[self.middle]))
        self.profile = dict(signature="import", counts=[4, 2, 1], surfaces=[[[2, self.mask], "catalog"]],
                            digest=index_digest([[self.middle, self.far]]))
        self.enterContext(patch.dict(PROFILES, {self.path.stem: self.profile}))

    def replay(self):
        return scenery_levels(self.path, self.data, None, self.catalog)

    def test_existing_cheaper_far_band_keeps_its_indices(self):
        self.assertEqual(self.replay(), ([[self.middle, self.far]], [4, 2, 1]))
        self.catalog.assert_called_once_with()
        np.testing.assert_array_equal(self.reduce.call_args.kwargs["pinned"], self.pins)

    def test_refine_middle_keeps_the_approved_far_band(self):
        self.profile.update(surfaces=[["catalog", "catalog"]], refine=[[2, 0]])
        with patch.object(builder, "outline_locks", return_value=self.pins) as locks:
            self.assertEqual(self.replay(), ([[self.middle, self.far]], [4, 2, 1]))
        self.assertEqual(locks.call_args.args[1], self.source)
        self.assertEqual(self.reduce.call_args.args[0]["indices"], self.source[:9])

    def test_refine_far_with_explicit_locks_uses_the_previous_far_mesh(self):
        self.catalog.return_value = [[self.source[:9], self.middle]]
        recipe = dict(target=1, locks=self.mask, normal=.0014, uv=.0012, error=.001)
        cuts = [[self.source[:9], self.far]]
        self.profile.update(surfaces=[["catalog", "catalog"]], refine=[[0, recipe]],
                            counts=[4, 3, 1], digest=index_digest(cuts))
        self.reduce.return_value = [self.far]
        self.assertEqual(self.replay(), (cuts, [4, 3, 1]))
        self.assertEqual(self.reduce.call_args.args[0]["indices"], self.middle)
        self.assertEqual(self.reduce.call_args.args[2].error1, .001)
        np.testing.assert_array_equal(self.reduce.call_args.kwargs["pinned"], self.pins)

    def test_equal_size_refinements_share_the_middle_band(self):
        self.profile.update(surfaces=[["catalog", "catalog"]], refine=[[1, 0]],
                            counts=[4, 1, 1], digest=index_digest([[self.source[-3:]]]))
        self.reduce.return_value = [self.source[-3:]]
        with patch.object(builder, "outline_locks", return_value=self.pins):
            self.assertEqual(self.replay(), ([[self.source[-3:]]], [4, 1, 1]))

    def test_protected_surface_counts_even_when_only_far_is_reduced(self):
        self.data["surfaces"].append(dict(indices=self.far))
        cuts = [[self.source, self.middle], []]
        self.profile.update(surfaces=[["full", [2, self.mask, "fine"]], []], counts=[5, 5, 3],
                            digest=index_digest(cuts))
        self.assertEqual(self.replay(), (cuts, [5, 5, 3]))
        self.assertEqual(self.reduce.call_args.args[2].error1, .015)
        self.catalog.assert_not_called()

    def test_reject_changed_import_and_changed_indices_at_identical_counts(self):
        self.data["signature"] = "new"
        with self.assertRaisesRegex(ValueError, "changed import"):
            self.replay()
        self.reduce.assert_not_called()
        self.data["signature"] = "import"
        self.catalog.return_value = [[self.middle, [0, 3, 4]]]
        with self.assertRaisesRegex(ValueError, "regenerated cuts"):
            self.replay()

    def test_lock_size_and_unused_bits_must_match(self):
        for size in (5, 9):
            with self.assertRaisesRegex(ValueError, "lock mask"):
                decode_locks(self.mask, size)

    def test_card_patterns_preserve_membership_and_reviewed_order(self):
        recipe = dict(width=2, grid=4, groups=[[0, 1, 3], [0, 2, 3]], choice=[0, 1], order=[1, 0])
        indices = [0, 1, 2, 0, 2, 3, 5, 6, 4, 4, 6, 7]
        self.assertEqual(leaf_cards(indices, recipe), [4, 5, 7, 0, 2, 3])
        with self.assertRaisesRegex(ValueError, "card order"):
            leaf_cards(indices, dict(recipe, order=[1, 1]))
        with self.assertRaisesRegex(ValueError, "leaf card"):
            leaf_cards(indices, dict(recipe, grid=6))

    def test_mixed_surface_keeps_leaflets_out_of_the_wood_cut(self):
        medium = [0, 1, 2, 0, 2, 3, 3, 4, 5]
        self.reduce.return_value = [self.far]
        recipe = dict(target=1, locks=self.mask, normal=.01, uv=.02, error=.03,
                      from_medium=True, retain=encode_locks([0, 0, 1]))
        result = obstacle_cut(self.surface, None, recipe, [medium])
        self.assertEqual(self.reduce.call_args.args[0]["indices"], medium[:6])
        self.assertEqual(result, self.far + medium[6:])

    def test_uv_edit_must_keep_the_same_position(self):
        self.surface["positions"][-1] = 1.
        recipe = dict(target=2, locks=self.mask, normal=.01, uv=.02, error=.03, edits=[[0, 5]])
        with self.assertRaisesRegex(ValueError, "UV correction"):
            obstacle_cut(self.surface, None, recipe, [])

    def test_restore_cannot_cut_across_a_connected_component(self):
        recipe = dict(target=2, locks=self.mask, normal=.01, uv=.02, error=.03,
                      restore=encode_locks([0, 0, 1, 0]))
        with self.assertRaisesRegex(ValueError, "connected component"):
            obstacle_cut(self.surface, None, recipe, [])

    def test_far_repair_uses_the_repaired_middle_after_both_cuts(self):
        fixed = [0, 1, 2, 0, 2, 3]
        self.surface.update(indices=fixed + [4, 5, 6, 4, 6, 7, 4, 7, 8], positions=[0.] * 27)
        mask = encode_locks([1] * 4 + [0] * 5)
        middle = [0, 1, 3, 4, 5, 6, 4, 6, 8]
        self.catalog.return_value = [[middle]]
        self.reduce.return_value = [[0, 1, 3, 4, 5, 8]]
        recipe = dict(target=2, locks=mask, normal=.01, uv=.02, error=.03, from_medium=True)
        cuts = [[[4, 5, 6, 4, 6, 8] + fixed, [4, 5, 8] + fixed]]
        self.profile.update(surfaces=[["catalog", recipe]], repairs=[[0, 0, mask], [0, 1, mask]],
                            counts=[5, 4, 3], digest=index_digest(cuts))
        self.assertEqual(self.replay(), (cuts, [5, 4, 3]))
        self.assertEqual(self.reduce.call_args.args[0]["indices"], middle)

    def test_repair_requires_whole_components_and_existing_bands(self):
        self.profile["repairs"] = [[0, 0, self.mask]]
        with self.assertRaisesRegex(ValueError, "connected component"):
            self.replay()
        self.profile["repairs"] = [[0, -1, self.mask]]
        with self.assertRaisesRegex(ValueError, "repair band"):
            self.replay()

    def test_profiles_are_static_and_keep_useful_bands(self):
        from geometry_levels import retained_levels
        for model, profile in PROFILES.items():
            with self.subTest(model=model):
                self.assertFalse(model.startswith(("guard_", "object_")))
                counts = profile["counts"]
                self.assertGreater(counts[0], counts[-1])
                self.assertEqual(counts, [counts[i] for i in retained_levels(*counts)])
