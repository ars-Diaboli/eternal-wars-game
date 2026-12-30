"""Rock cut recipe checks independent of a native meshoptimizer build."""
from pathlib import Path
import unittest
from unittest.mock import Mock, patch

import numpy as np

from rock_lod import PROFILES, builder, rock_levels


class RockLevelTests(unittest.TestCase):
    def setUp(self):
        self.path = Path("scenery_rock_test.json")
        # Six vertices at different heights distinguish the footprint, hull,
        # middle outline, UV seam and manually protected samples.
        self.surface = dict(positions=[0, .01, 0, 0, .04, 1, 1, 2, 1, 1, 1, 0, 2, 1, 1, 2, 1, 0],
                            indices=[0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5])
        self.data = dict(signature="current", surfaces=[self.surface])
        self.middle = dict(target=2, error=.09, ground_height=.02, pins=[5])
        self.far = dict(target=1, error=.09, pins=[1])
        self.catalog = Mock()
        self.screen = Mock(return_value=(0, None))
        self.reduce = self.enterContext(patch.object(builder, "make_levels",
                                                   side_effect=[[[0, 1, 2, 2, 4, 5]], [[0, 1, 5]]]))
        self.enterContext(patch.object(builder, "hull_locks", return_value=np.eye(6, dtype=np.uint8)[2]))
        self.enterContext(patch.object(builder, "outline_locks", return_value=np.eye(6, dtype=np.uint8)[3]))

    def replay(self):
        profile = dict(signature="current", levels=[self.middle, self.far])
        with patch.dict(PROFILES, {self.path.stem: profile}):
            return rock_levels(self.path, self.data, 1, None, self.catalog,
                               lambda _: np.eye(6, dtype=np.uint8)[4], self.screen)

    def test_small_far_keeps_seams_and_samples_without_middle_locks(self):
        cuts, totals = self.replay()
        self.assertEqual(totals, [4, 2, 1])
        pins = [call.kwargs["pinned"].tolist() for call in self.reduce.call_args_list]
        self.assertEqual(pins, [[1, 0, 1, 1, 1, 1], [0, 1, 0, 0, 1, 0]])
        self.assertEqual(self.screen.call_args.args[2], cuts[0])
        self.catalog.assert_not_called()

    def test_relative_ground_threshold_and_independent_catalog_far(self):
        self.middle = dict(target=2, error=.04, ground_fraction=.03, pins=[])
        self.far = dict(use_catalog=True, triangles=1)
        self.catalog.return_value = ([[[0, 2, 4, 3, 4, 5], [0, 2, 4]]], [4, 2, 1], 0)
        cuts, _ = self.replay()
        self.assertEqual(self.reduce.call_args.kwargs["pinned"].tolist(), [1, 1, 1, 1, 1, 0])
        self.assertEqual(cuts, [[[0, 1, 2, 2, 4, 5], [0, 2, 4]]])
        self.assertEqual(self.screen.call_args.args[2], cuts[0])

    def test_missing_catalog_far_cannot_fall_back_to_middle(self):
        self.far = dict(use_catalog=True, triangles=1)
        self.catalog.return_value = ([[[0, 2, 4, 3, 4, 5]]], [4, 2, 2], 0)
        with self.assertRaisesRegex(ValueError, "catalog far cut"):
            self.replay()

    def test_coverage_failure_rejects_pair(self):
        self.screen.return_value = (1, None)
        with self.assertRaisesRegex(ValueError, "coverage"):
            self.replay()

    def test_stale_import_cannot_reuse_pins(self):
        self.data["signature"] = "changed"
        with self.assertRaisesRegex(ValueError, "review rock-lod.json"):
            self.replay()
        self.reduce.assert_not_called()


if __name__ == "__main__":
    unittest.main()
