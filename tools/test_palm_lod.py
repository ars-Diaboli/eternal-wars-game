"""Regression checks for indexed palm frond supports and cutouts."""
from pathlib import Path
import unittest
from unittest.mock import patch

import numpy as np

from tree_lod import (PROFILES, collapse_stems, ordered_parts, palm_corners, palm_stem,
                      refine_branch, restore_parts, strip_corners, tree_levels)


class PalmLodTests(unittest.TestCase):
    def test_tree_card_profiles_require_counts_and_digest(self):
        data = {"signature": "source", "surfaces": [{}, {}]}
        for missing in ("counts", "digest"):
            profile = dict(signature="source", levels=[{}, {}], counts=[4, 2, 1], digest="expected")
            del profile[missing]
            with patch.dict(PROFILES, tree_sample=profile), self.assertRaisesRegex(ValueError, "index digest"):
                tree_levels(Path("tree_sample.json"), data, 1, None)

    def test_restored_cards_follow_the_reviewed_order_and_keep_winding(self):
        source = {"positions": [0] * 30, "indices": [0, 1, 2, 0, 2, 3, 4, 5, 6, 7, 8, 9]}
        result = ordered_parts(source, source["indices"], [2, 0])
        self.assertEqual(result, [4, 5, 6, 7, 8, 9, 0, 1, 2, 0, 2, 3])
        with self.assertRaisesRegex(ValueError, "order"):
            ordered_parts(source, result, [0, 0])
        with self.assertRaisesRegex(ValueError, "order"):
            ordered_parts(source, result, [3])

    def test_branch_refinement_keeps_other_components_and_stable_face_order(self):
        source = {"positions": [0] * 24, "indices": [0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7]}
        reduced = [0, 1, 3, 4, 5, 7]
        recipe = dict(part=0, pins=[2, 3], target=2, error=.01)
        with patch("tree_lod.branch_level", return_value=[0, 2, 3, 0, 1, 2]) as simplify:
            result = refine_branch(source, reduced, None, recipe)
        stem, _, pins, target, error = simplify.call_args.args
        self.assertEqual(stem["indices"], [0, 1, 2, 0, 2, 3])
        self.assertEqual((np.flatnonzero(pins).tolist(), target, error), ([2, 3], 2, .01))
        self.assertEqual(ordered_parts(source, result, "source"), [0, 2, 3, 0, 1, 2, 4, 5, 7])
        with self.assertRaisesRegex(ValueError, "component"):
            refine_branch(source, reduced, None, dict(recipe, part=-1))
        with self.assertRaisesRegex(ValueError, "pin outside"):
            refine_branch(source, reduced, None, dict(recipe, pins=[5]))

    def test_stem_collapses_remove_degenerate_faces_and_reject_chains(self):
        indices = [0, 1, 2, 0, 2, 3, 1, 4, 2]
        self.assertEqual(collapse_stems(indices, [[1, 0]]), [0, 2, 3, 0, 4, 2])
        for pairs in ([[0, 1], [1, 2]], [[1, 5]], [[1, 0], [1, 4]]):
            with self.assertRaisesRegex(ValueError, "collapse"):
                collapse_stems(indices, pairs)

    def test_restore_keeps_the_previous_band_on_only_the_exposed_component(self):
        source = {"positions": [0] * 27, "indices": [0, 1, 2, 0, 2, 3, 0, 3, 4, 5, 6, 7, 5, 7, 8]}
        middle = [0, 1, 3, 0, 3, 4, 5, 6, 7, 5, 7, 8]
        far = [0, 1, 4, 5, 6, 8]
        self.assertEqual(restore_parts(source, far, middle, [0]), [5, 6, 8, 0, 1, 3, 0, 3, 4])
        with self.assertRaisesRegex(ValueError, "component"):
            restore_parts(source, far, middle, [2])

    def test_alternate_diagonal_keeps_outer_corners_and_winding(self):
        card = np.array([0, 1, 2, 3, 1, 0, 0, 2, 4, 4, 2, 5])
        self.assertIsNone(strip_corners(card))
        self.assertEqual(palm_corners(card).tolist(), [3, 1, 5, 3, 5, 4])
        self.assertIsNone(palm_corners(card[::-1]))

    def test_stem_keeps_the_seam_and_tapers_to_the_source_tip(self):
        uv = np.array([[x / 4, y] for y in range(3) for x in range(5)] + [[0, 3]])
        # A four-sided tube with a UV seam at each end of the ring.
        faces = [[i, i + 6, i + 1, i, i + 5, i + 6] for i in range(10) if i % 5 != 4]
        faces = np.array(faces + [[10, 15, 11, 11, 15, 12], [12, 15, 13, 13, 15, 14]]).reshape(-1, 3)
        cut = palm_stem(faces, uv, 2)
        self.assertEqual(cut[:6], [0, 11, 1, 0, 10, 11])
        self.assertEqual(cut[-9:], [10, 15, 11, 11, 15, 13, 13, 15, 14])
        self.assertEqual(set(cut), {0, 1, 3, 4, 10, 11, 13, 14, 15})
        with self.assertRaisesRegex(ValueError, "rings"):
            palm_stem(faces, uv, 4)
        with self.assertRaisesRegex(ValueError, "tip"):
            palm_stem(faces[:-4], uv, 2)


if __name__ == "__main__":
    unittest.main()
