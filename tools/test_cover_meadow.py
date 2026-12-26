"""Verify the meadow atlas against the source masks and the UVs used by the plants."""
from pathlib import Path
import unittest

import numpy as np
from PIL import Image

from cover_meadow import paint


SOURCE = (Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets"
          / "models/clutter/textures/clutter_bearberry_meadow_albedo.png")


def _linear(mask):
    s = np.asarray(mask, float)[..., 0]/255
    return np.where(s <= .04045, s/12.92, ((s+.055)/1.055)**2.4)


class MeadowTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.albedo, cls.normal = paint()

    def test_native_rgb_paints_are_neutral_and_repeatable(self):
        for image, repeat in zip((self.albedo, self.normal), paint()):
            self.assertEqual((image.mode, image.size), ("RGB", (512, 512)))
            self.assertTrue(image.tobytes() == repeat.tobytes())
        self.assertEqual(np.ptp(np.asarray(self.albedo), axis=2).max(), 0)

    def test_lightness_under_the_original_vertex_paint(self):
        with Image.open(SOURCE) as image:
            original = _linear(image.convert("RGB"))
        current = _linear(self.albedo)
        for row, col in ((0, 0), (0, 1), (1, 0), (1, 1)):
            with self.subTest(row=row, column=col):
                old = original[128*row:128*(row+1), 128*col:128*(col+1)]
                new = current[256*row:256*(row+1), 256*col:256*(col+1)]
                self.assertAlmostEqual(new.mean(), old.mean(), delta=.001)
                self.assertGreater(new.std(), .04)
                # The taper toward a leaf or petal tip and the circular
                # lily pads sample more of the middle than of the gutters.
                v, u = (np.indices(old.shape) + .5)/128
                u = np.abs(u-.5)
                blade = (u < .46) & (v > .04) & (v < .96) & (u < 2*(.96-v))
                pad = u**2 + (v-.5)**2 < .45**2
                sub = new.reshape(128, 2, 128, 2).mean(axis=(1, 3))
                self.assertAlmostEqual(sub[blade].mean(), old[blade].mean(), delta=.016)
                if (row, col) == (0, 1):
                    self.assertAlmostEqual(sub[pad].mean(), old[pad].mean(), delta=.016)

    def test_leaf_rib_is_raised_and_aligned_with_the_paint(self):
        vectors = np.asarray(self.normal, float)/127.5 - 1
        self.assertGreater(vectors[..., 2].min(), 0)
        self.assertLess(np.abs(np.linalg.norm(vectors, axis=2)-1).max(), .007)
        # The lower-right slot includes berry triangles with zero UV area.
        self.assertLess(np.abs(vectors[256:, 256:, :2]).max(), .004)
        leaf = np.asarray(self.albedo, float)[:256, 256:, 0]
        normal = vectors[:256, 256:]
        self.assertGreater(leaf[:, 124:132].mean(), leaf.mean()+20)
        self.assertLess(normal[:, 121:127, 0].mean(), -.1)
        self.assertGreater(normal[:, 129:135, 0].mean(), .1)
        dy, dx = np.gradient(leaf)
        for gradient, channel in ((-dx, 0), (dy, 1)):
            alignment = np.corrcoef(gradient.ravel(), normal[..., channel].ravel())[0, 1]
            self.assertGreater(alignment, .4)


if __name__ == "__main__":
    unittest.main()
