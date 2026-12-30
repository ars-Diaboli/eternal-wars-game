"""Regression checks for indexed palm frond supports and cutouts."""
import unittest

import numpy as np

from tree_lod import palm_corners, palm_stem, restore_parts, strip_corners


class PalmLodTests(unittest.TestCase):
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
