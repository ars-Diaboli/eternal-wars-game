"""Verify the screened static scenery recipes without a native simplifier."""
from pathlib import Path
import unittest
from unittest.mock import Mock, patch

import numpy as np

from scenery_lod import PROFILES, builder, decode_locks, encode_locks, index_digest, scenery_levels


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

    def test_profiles_are_static_and_keep_useful_bands(self):
        from geometry_levels import retained_levels
        for model, profile in PROFILES.items():
            with self.subTest(model=model):
                self.assertFalse(model.startswith(("guard_", "object_")))
                counts = profile["counts"]
                self.assertGreater(counts[0], counts[-1])
                self.assertEqual(counts, [counts[i] for i in retained_levels(*counts)])
