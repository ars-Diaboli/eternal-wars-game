"""Verify the high-preset ground scatter paintings against their shared UV recipes."""
from io import BytesIO
import unittest

import numpy as np
from PIL import Image

import cover_materials as cover
from cover_relief import KEYS, _normal, paint
from crag_materials import ASSETS


class CoverReliefTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pairs = {key: paint(stem) for stem, key in KEYS.items()}

    def test_scatter_stems_and_reproducibility(self):
        self.assertEqual(set(self.pairs), set(cover.PIECES.values()))
        for key, pair in self.pairs.items():
            with self.subTest(surface=key):
                stem = cover.filename(key).removesuffix(".png")
                for image, regenerated in zip(pair, paint(stem)):
                    self.assertEqual((image.mode, image.size), ("RGB", (512, 512)))
                    self.assertEqual(image, regenerated)
        with self.assertRaises(ValueError):
            paint("cover_stone_normal")

    def test_tinted_surfaces_preserve_grade_and_placement_with_finer_grain(self):
        for key, data in cover.textures(ASSETS / "models"):
            with self.subTest(surface=key):
                with Image.open(BytesIO(data)) as original:
                    prior = np.asarray(original, float)
                colour = self.pairs[key][0]
                high = np.asarray(colour, float)
                np.testing.assert_allclose(high.mean(axis=(0, 1)), prior.mean(axis=(0, 1)), atol=.5)
                reduced = colour.resize((256, 256), Image.Resampling.LANCZOS)
                correlation = np.corrcoef(prior.ravel(), np.asarray(reduced).ravel())[0, 1]
                self.assertGreater(correlation, .9)
                restored = reduced.resize(colour.size, Image.Resampling.BICUBIC)
                self.assertGreater(np.abs(high - np.asarray(restored)).mean(), 2)

    def test_relief_faces_out_and_follows_the_painted_grain(self):
        for key, (colour, normal) in self.pairs.items():
            with self.subTest(surface=key):
                n = np.asarray(normal, float) / 127.5 - 1
                np.testing.assert_allclose(np.linalg.norm(n, axis=2), 1, atol=.007)
                self.assertGreater(n[..., 2].min(), 0)
                dy, dx = np.gradient(np.asarray(colour.convert("L"), float))
                self.assertGreater((-dx*n[..., 0] + dy*n[..., 1]).mean(), 0)

    def test_normal_uses_upward_green_for_top_down_rows(self):
        y, x = np.indices((4, 4), dtype=float)
        normal = np.asarray(_normal(2*x + y), float) / 127.5 - 1
        np.testing.assert_allclose(normal[1, 1], np.array([-2, 1, 1])/np.sqrt(6), atol=.004)


if __name__ == "__main__":
    unittest.main()
