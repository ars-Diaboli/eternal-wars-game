"""Check the tree bark material bindings and regenerated maps against the LFS assets."""
from copy import deepcopy
from pathlib import Path
import runpy
import unittest

import numpy as np
from PIL import Image

import tree_finishes as trees


read_glb = runpy.run_path(str(Path(__file__).with_name("nature-models.py")))["read_glb"]
TEXTURES = trees.NATURE / "textures"


class TreeFinishTests(unittest.TestCase):
    def test_only_direct_bark_bindings_change(self):
        for name in trees.RECIPES:
            with self.subTest(model=name):
                doc, _ = read_glb((trees.NATURE / f"{name}.glb").read_bytes())
                original = deepcopy(doc)
                trees.bind(name, doc)
                if name in trees.CATALOG:
                    self.assertEqual(doc, original)
                    self.assertEqual(doc["materials"][0]["name"], "ew_bark")
                    continue
                self.assertEqual(doc["materials"][1], original["materials"][1])
                self.assertEqual(doc["materials"][1]["alphaCutoff"], .39)
                self.assertEqual(doc["images"][1], original["images"][1])
                self.assertEqual(doc["textures"][:2], original["textures"][:2])
                for key in original.keys() - {"images", "materials", "textures"}:
                    self.assertEqual(doc[key], original[key])
                bark = doc["materials"][0]
                pbr = bark["pbrMetallicRoughness"]
                maps = [pbr["baseColorTexture"], bark["normalTexture"], pbr["metallicRoughnessTexture"]]
                for channel, texture in zip(trees.CHANNELS, maps):
                    image = doc["textures"][texture["index"]]["source"]
                    self.assertEqual(doc["images"][image]["uri"], f"textures/{name}_bark_relief_{channel}.png")
                # Intake from the original pack and regeneration from the
                # shipping files must both result in the same four slots.
                pack = deepcopy(doc)
                pack["images"][0] = {"uri": f"textures/{name}_bark_albedo.png"}
                pack["images"][1] = {"uri": f"textures/{trees.crown_map(name, True)}.png"}
                del pack["images"][2:], pack["textures"][2:]
                del pack["materials"][0]["normalTexture"]
                source = pack["materials"][0]["pbrMetallicRoughness"]
                del source["metallicRoughnessTexture"]
                source["roughnessFactor"] = .91
                trees.bind(name, pack)
                trees.bind(name, pack)
                self.assertEqual(doc, pack)

    def test_crown_repaint_preserves_every_cutout(self):
        for name in trees.RECIPES:
            with self.subTest(model=name), Image.open(TEXTURES / (trees.crown_map(name, True) + ".png")) as source, \
                    Image.open(TEXTURES / (trees.crown_map(name) + ".png")) as shipped:
                self.assertEqual(shipped.size, source.size)
                self.assertTrue(trees.crown(name).tobytes() == shipped.tobytes())
                np.testing.assert_array_equal(np.asarray(source.getchannel("A")), np.asarray(shipped.getchannel("A")))
                self.assertNotEqual(source.convert("RGB").tobytes(), shipped.convert("RGB").tobytes())

    def test_unrelated_or_reordered_materials(self):
        doc, _ = read_glb((trees.NATURE / "tree_red_pine.glb").read_bytes())
        original = deepcopy(doc)
        trees.bind("deadtree_red_pine", doc)
        self.assertEqual(doc, original)
        doc["materials"].reverse()
        with self.assertRaises(ValueError):
            trees.bind("tree_red_pine", doc)

    def test_bark_repeats_and_has_valid_relief(self):
        for name in trees.RECIPES:
            with self.subTest(model=name):
                for channel, image in zip(trees.CHANNELS, trees.paint(name)):
                    path = TEXTURES / f"{name}_bark_relief_{channel}.png"
                    with Image.open(path) as shipped:
                        self.assertEqual((shipped.mode, shipped.size), ("RGB", (1024, 1024)))
                        self.assertTrue(image.tobytes() == shipped.tobytes(), f"Regenerate {path.name}")
                    pixels = np.asarray(image, dtype="f")
                    if channel == "normal":
                        vectors = pixels/127.5 - 1
                        self.assertGreater(vectors[..., 2].min(), 0)
                        self.assertLess(np.abs(np.linalg.norm(vectors, axis=2)-1).max(), .007)
                    if channel == "orm":
                        self.assertEqual(pixels[..., 2].max(), 0)
                        self.assertGreater(pixels[..., 1].std(), 5)
                    # The repeated edge should look like an ordinary texel transition.
                    for axis in (0, 1):
                        seam = np.take(pixels, 0, axis) - np.take(pixels, -1, axis)
                        self.assertLess(np.abs(seam).mean(), 1.4*np.abs(np.diff(pixels, axis=axis)).mean())


if __name__ == "__main__":
    unittest.main()
