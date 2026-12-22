import unittest

from geometry_levels import retained_levels, select_cuts


class StaticLevelsTests(unittest.TestCase):
    def test_skip_small_steps_and_measure_from_last_retained_band(self):
        self.assertEqual(retained_levels(900, 898, 894), (0, 0, 0))
        self.assertEqual(retained_levels(900, 870, 850), (0, 0, 2))
        self.assertEqual(retained_levels(900, 855, 854), (0, 1, 1))
        self.assertEqual(retained_levels(8000, 7936, 7800), (0, 1, 2))
        with self.assertRaises(ValueError):
            retained_levels(900, 880, 890)

    def test_far_only_preserves_the_switch_distance_and_protected_surfaces(self):
        surfaces = [{"indices": [1]}, {"indices": [2]}, {"indices": [3]}]
        cuts = [[[4]], [[5], [6]], []]
        selected, totals = select_cuts(surfaces, cuts, [900, 870, 850])
        self.assertEqual(selected, [[[1], [4]], [[2], [6]], []])
        self.assertEqual(totals, [900, 900, 850])

    def test_drop_far_only_surface_when_far_band_is_removed(self):
        selected, totals = select_cuts([{"indices": [1]}, {"indices": [2]}],
                                       [[[3], [4]], [[2], [5]]], [900, 600, 599])
        self.assertEqual(selected, [[[3]], []])
        self.assertEqual(totals, [900, 600, 600])


if __name__ == "__main__":
    unittest.main()
