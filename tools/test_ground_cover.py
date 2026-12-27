"""Verify the shipped walkable meshes against their LFS sources with python tools/test_ground_cover.py."""
from pathlib import Path
import runpy
import unittest

import numpy as np
from PIL import Image

import cover_materials as cover
from cover_geometry import FIT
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
                self.assertIn("TEXCOORD_0", part["attributes"])
                self.assertIsNotNone(texture)
                image = self.pack["textures"][texture["index"]]["source"]
                bound = self.pack["images"][image]["uri"]
                if "TEXCOORD_0" not in original["attributes"]:
                    self.assertEqual(bound, cover.uri(cover.PIECES[name]))
                else:
                    self.assertNotIn(name, cover.PIECES)
                    pbr = source["materials"][original["material"]]["pbrMetallicRoughness"]
                    index = pbr["baseColorTexture"]["index"]
                    uri = override or source["images"][source["textures"][index]["source"]]["uri"]
                    self.assertIn(MODELS / bound, (path.parent / uri, path.parent / "256" / uri))
                self.assertEqual(bindings.setdefault(bound, part["material"]), part["material"])
        self.assertEqual(len(bindings), len(self.pack["images"]))
        for uri in bindings:
            with Image.open(MODELS / uri) as image:
                self.assertLessEqual(max(image.size), 256, uri)

    def test_scatter_albedos_are_shared_opaque_and_repeatable(self):
        generated = dict(cover.textures(MODELS))
        self.assertEqual(set(generated), set(cover.PIECES.values()))
        for key, pixels in generated.items():
            with self.subTest(surface=key):
                path = MODELS / cover.uri(key)
                self.assertGreaterEqual(list(cover.PIECES.values()).count(key), 2)
                self.assertTrue(path.read_bytes() == pixels, f"Regenerate {path}")
                with Image.open(path) as image:
                    self.assertEqual((image.mode, image.size), ("RGB", (256, 256)))
                    self.assertGreater(np.asarray(image.convert("L")).std(), 8)

    def test_fitted_pack_keeps_footprint_contact_and_original_intake_limits(self):
        self.assertCountEqual(self.meshes, FIT)
        for name, spec in FIT.items():
            with self.subTest(model=name):
                part, = self.meshes[name]["primitives"]
                attrs = part["attributes"]
                p = np.array(vectors(self.pack, self.data, attrs["POSITION"])[1])
                n = np.array(vectors(self.pack, self.data, attrs["NORMAL"])[1])
                np.testing.assert_allclose(np.linalg.norm(n, axis=1), 1, atol=1e-5)
                np.testing.assert_allclose(np.ptp(p, axis=0)*float(spec["scale"]),
                                           [float(spec[k]) for k in ("width", "height", "depth")], atol=1e-5)
                self.assertAlmostEqual(p[:, 1].min(), 0)
                accessor = self.pack["accessors"][part["indices"]]
                count = accessor["count"] // 3
                self.assertLessEqual(count, int(spec["intake"]))
                if spec["source"] == "keep":
                    self.assertEqual(count, int(spec["before"]))
                else:
                    self.assertLess(count, int(spec["before"]))
                offset = element_offsets(self.pack, self.data, accessor, 2, 2).start
                indices = np.frombuffer(self.data, dtype="<u2", count=count*3, offset=offset)
                a, b, c = p[indices.reshape(-1, 3)].transpose(1, 0, 2)
                self.assertGreater(np.linalg.norm(np.cross(a-b, a-c), axis=1).min(), 1e-11)

    def test_scatter_projection_preserves_reduced_geometry_and_covers_each_face(self):
        for name in cover.PIECES:
            with self.subTest(model=name):
                source = BAKER["read"](MODELS / "clutter" / (name + ".glb"), None, None)
                points, normals, _, uv, albedo, faces = BAKER["bake"](name, source)
                self.assertIsNone(uv)
                self.assertIsNone(albedo)
                part, = self.meshes[name]["primitives"]
                attrs = part["attributes"]
                for channel, values in (("POSITION", points), ("NORMAL", normals)):
                    packed = vectors(self.pack, self.data, attrs[channel])[1]
                    np.testing.assert_array_equal(packed, values.astype("<f4"))
                indices = self.pack["accessors"][part["indices"]]
                self.assertEqual(indices["componentType"], 5123)
                offsets = element_offsets(self.pack, self.data, indices, 2, 2)
                packed = np.frombuffer(self.data, dtype="<u2", count=len(offsets), offset=offsets.start)
                np.testing.assert_array_equal(packed, faces.ravel())
                uv = np.array(vectors(self.pack, self.data, attrs["TEXCOORD_0"], 2)[1])
                self.assertEqual(uv.shape, (len(points), 2))
                a, b, c = uv[faces].transpose(1, 0, 2)
                area = np.linalg.det(np.stack([b-a, c-a], axis=1))
                self.assertGreater(np.abs(area).min(), 1.e-10)

    def test_wood_and_leaves_keep_original_uvs_and_vertex_tint(self):
        # A second multiplication by the old baked albedo would darken the grain and veins.
        for item in ("broken_birch", "cut_stump", "sawn_logs", "split_firewood", "plantain", "white_water_lily"):
            name = "clutter_" + item
            with self.subTest(model=name):
                source, data = read_glb((MODELS / "clutter" / (name + ".glb")).read_bytes())
                original = source["meshes"][0]["primitives"][0]["attributes"]
                packed = self.meshes[name]["primitives"][0]["attributes"]
                source_uv = vectors(source, data, original["TEXCOORD_0"], 2)[1]
                packed_uv = vectors(self.pack, self.data, packed["TEXCOORD_0"], 2)[1]
                rgb = vectors(source, data, original["COLOR_0"])[1]
                rgba = self.pack["accessors"][packed["COLOR_0"]]
                self.assertEqual((rgba["componentType"], rgba["type"], rgba["normalized"]), (5121, "VEC4", True))
                offsets = element_offsets(self.pack, self.data, rgba, 4, 1)
                source_pairs = list(zip(source_uv, [bytes(round(v * 255) for v in col) for col in rgb], strict=True))
                packed_pairs = list(zip(packed_uv, [self.data[i:i+3] for i in offsets], strict=True))
                if item == "broken_birch":
                    self.assertLess(len(packed_pairs), len(source_pairs))
                    self.assertTrue(set(packed_pairs) <= set(source_pairs))
                else:
                    self.assertEqual(packed_pairs, source_pairs)


if __name__ == "__main__":
    unittest.main()
