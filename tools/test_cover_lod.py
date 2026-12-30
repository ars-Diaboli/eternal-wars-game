"""Verify the paired cover profiles independently of Godot and meshoptimizer."""
import unittest
from pathlib import Path
from unittest.mock import patch

from cover_lod import PROFILES, cover_levels


class CoverLodTests(unittest.TestCase):
    def setUp(self):
        self.path = Path("clutter_test.json")
        # A strip of four triangles. Each collapse below shortens it by one.
        self.indices = [0, 1, 2, 1, 3, 2, 2, 3, 4, 3, 5, 4]
        self.surface = dict(material="Ground cover test", cutout=False,
                            positions=[0, 0, 0, 0, 1, 0, 1, 0, 0, 1, 1, 0, 2, 0, 0, 2, 1, 0],
                            indices=self.indices, uv=[0, 0, 0, 1, .5, 0, .5, 1, 1, 0, 1, 1])

    def reduce(self, levels, signature="current"):
        profile = dict(signature=signature, levels=levels)
        with patch.dict(PROFILES, {self.path.stem: profile}):
            return cover_levels(self.path, dict(signature="current", surfaces=[self.surface]))

    def test_far_level_starts_from_the_surviving_middle_triangles(self):
        cuts, totals = self.reduce([[[1]], [[1]]])
        self.assertEqual(totals, [4, 3, 2])
        self.assertEqual(cuts, [[self.indices[3:], self.indices[6:]]])

    def test_independent_far_profile_restarts_from_the_import(self):
        profile = dict(signature="current", levels=[[[1]], [[11], [9]]], far_from_source=True)
        with patch.dict(PROFILES, {self.path.stem: profile}):
            cuts, totals = cover_levels(self.path, dict(signature="current", surfaces=[self.surface]))
        self.assertEqual(totals, [4, 3, 2])
        self.assertEqual(cuts, [[self.indices[3:], self.indices[:6]]])

    def test_far_only_cut_keeps_full_placeholder(self):
        cuts, totals = self.reduce([[], [[1], [1]]])
        self.assertEqual(totals, [4, 4, 2])
        self.assertEqual(cuts, [[self.indices, self.indices[6:]]])

    def test_single_middle_cut_is_shared_by_the_far_band(self):
        cuts, totals = self.reduce([[[1]], []])
        self.assertEqual(totals, [4, 3, 3])
        self.assertEqual(cuts, [[self.indices[3:]]])

    def test_seam_copies_move_together_to_the_closest_texture_sample(self):
        # Vertices 6 and 7 share positions with 0 and 1 on a different UV island.
        self.surface["positions"].extend([0, 0, 0, 0, 1, 0])
        self.surface["uv"].extend([1, 0, 1, 1])
        self.indices[3] = 6
        cuts, totals = self.reduce([[[1]], []])
        self.assertEqual(totals, [4, 3, 3])
        self.assertEqual(cuts, [[[7, 3, 2, *self.indices[6:]]]])

    def test_reject_stale_import_inapplicable_surface_and_empty_profiles(self):
        with self.assertRaisesRegex(ValueError, "changed import"):
            self.reduce([[[1]], []], signature="old")
        for levels in ([[], []], [[[1]]], [[[0]], []], [[[1, -1]], []]):
            with self.subTest(levels=levels), self.assertRaises(ValueError):
                self.reduce(levels)
        self.surface["cutout"] = True
        with self.assertRaisesRegex(ValueError, "opaque"):
            self.reduce([[[1]], []])


if __name__ == "__main__":
    unittest.main()
