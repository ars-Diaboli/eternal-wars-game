"""Verify the shipped walkable meshes against their LFS sources with python tools/test_ground_cover.py."""
from pathlib import Path
import runpy
import unittest

from PIL import Image

from material_relief import element_offsets, vectors

BAKER = runpy.run_path(str(Path(__file__).with_name("ground-cover.py")))
MODELS = BAKER["MODELS"]
read_glb = BAKER["GLB"]["read_glb"]


class GroundCoverTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.pack, cls.data = read_glb(BAKER["PACK"].read_bytes())
        cls.meshes = {node["name"]: cls.pack["meshes"][node["mesh"]] for node in cls.pack["nodes"]}

    def test_one_opaque_surface_and_one_shared_material_per_albedo(self):
        sources = list(BAKER["sources"]())
        self.assertCountEqual([node["name"] for node in self.pack["nodes"]], [s[0] for s in sources])
        bindings = {}
        for name, path, override, _ in sources:
            with self.subTest(model=name):
                source, _ = read_glb(path.read_bytes())
                original, = source["meshes"][0]["primitives"]
                part, = self.meshes[name]["primitives"]
                material = self.pack["materials"][part["material"]]
                self.assertEqual(material.get("alphaMode", "OPAQUE"), "OPAQUE")
                self.assertIn("COLOR_0", part["attributes"])
                texture = material["pbrMetallicRoughness"].get("baseColorTexture")
                if "TEXCOORD_0" not in original["attributes"]:
                    self.assertIsNone(texture)
                    self.assertNotIn("TEXCOORD_0", part["attributes"])
                    continue

                self.assertIn("TEXCOORD_0", part["attributes"])
                pbr = source["materials"][original["material"]]["pbrMetallicRoughness"]
                index = pbr["baseColorTexture"]["index"]
                uri = override or source["images"][source["textures"][index]["source"]]["uri"]
                self.assertIsNotNone(texture)
                image = self.pack["textures"][texture["index"]]["source"]
                bound = self.pack["images"][image]["uri"]
                self.assertIn(MODELS / bound, (path.parent / uri, path.parent / "256" / uri))
                self.assertEqual(bindings.setdefault(bound, part["material"]), part["material"])
        self.assertEqual(len(bindings), len(self.pack["images"]))
        for uri in bindings:
            with Image.open(MODELS / uri) as image:
                self.assertLessEqual(max(image.size), 256, uri)

    def test_unreduced_wood_and_leaves_keep_original_uvs_and_vertex_tint(self):
        # A second multiplication by the old baked albedo would darken the grain and veins.
        for item in ("broken_birch", "cut_stump", "sawn_logs", "split_firewood", "plantain", "white_water_lily"):
            name = "clutter_" + item
            with self.subTest(model=name):
                source, data = read_glb((MODELS / "clutter" / (name + ".glb")).read_bytes())
                original = source["meshes"][0]["primitives"][0]["attributes"]
                packed = self.meshes[name]["primitives"][0]["attributes"]
                self.assertEqual(vectors(source, data, original["TEXCOORD_0"], 2)[1],
                                 vectors(self.pack, self.data, packed["TEXCOORD_0"], 2)[1])
                rgb = vectors(source, data, original["COLOR_0"])[1]
                rgba = self.pack["accessors"][packed["COLOR_0"]]
                self.assertEqual((rgba["componentType"], rgba["type"], rgba["normalized"]), (5121, "VEC4", True))
                offsets = element_offsets(self.pack, self.data, rgba, 4, 1)
                self.assertEqual([bytes(round(v * 255) for v in colour) for colour in rgb],
                                 [self.data[i:i + 3] for i in offsets])


if __name__ == "__main__":
    unittest.main()
