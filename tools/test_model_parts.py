"""Rebuild modular objects in isolation and compare the actual shipped GLBs (requires Git LFS and NumPy)."""
import importlib
import json
from pathlib import Path
import runpy
import struct
from tempfile import TemporaryDirectory
import unittest

import object_finishes

TOOLS = Path(__file__).resolve().parent
MODELS = TOOLS.parent / "src/Godot/EternalWars.Godot.Assets/models"


class ModelPartsTests(unittest.TestCase):
    def test_shared_structure_only(self):
        def read(name):
            with (MODELS / "objects" / (name + ".glb")).open("rb") as model:
                size = struct.unpack_from("<I", model.read(20), 12)[0]
                return json.loads(model.read(size))

        ore = read("object_mine_ore")
        active = object_finishes.bindings(ore)
        self.assertEqual(set(active), {"Weathered", "Alloy", "Timber"})
        self.assertEqual(active, object_finishes.bindings(read("object_mine_abandoned_ore")))
        town = object_finishes.bindings(read("object_town_haven"))
        self.assertNotEqual(town["Weathered"], active["Weathered"])
        self.assertEqual(object_finishes.bindings(read("object_pile_ore")), {})
        self.assertNotIn("MillSaw", object_finishes.bindings(read("object_mine_lumber")))

        ore["textures"][1]["sampler"] = 0
        with self.assertRaisesRegex(ValueError, "sampler"):
            object_finishes.bindings(ore)
        del ore["textures"][1]["sampler"]
        stone = next(m for m in ore["materials"] if m["name"] == "Weathered")
        stone["normalTexture"]["scale"] = .48
        with self.assertRaisesRegex(ValueError, "recipe"):
            object_finishes.bindings(ore)

    def test_preserve_unrelated_import_settings(self):
        sidecar = '_subresources={"nodes": {}}\ngltf/naming_version=2'
        with self.assertRaisesRegex(ValueError, "Custom subresources"):
            object_finishes.sidecar(sidecar, {})

    def compare_models(self, output, family, expected):
        files = sorted(output.glob("*.glb"))
        self.assertEqual(len(files), expected)
        for file in files:
            with self.subTest(model=file.name):
                shipped = (MODELS / family / file.name).read_bytes()
                self.assertEqual(shipped[:4], b"glTF", "Fetch the LFS models before comparing")
                self.assertTrue(file.read_bytes() == shipped, "Assembly differs from the shipped model")

    def test_interactables(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("wayposts", "sacred"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    if key.startswith(("magi.", "border.", "quest.", "monolith.", "buff.fountain")):
                        sites["art"].reset(key)
                        draw()
                        sites["export"](out, "object_" + key.replace(".", "_"), False)
            mines = runpy.run_path(str(TOOLS / "mine-models.py"))
            for stage, name in (("active", "mine"), ("abandoned", "mine_abandoned")):
                mines["mine"]("mercury", stage)
                mines["export"](out, "object_" + name + "_mercury")
            self.compare_models(out, "objects", 25)

    def test_fishing_equipment(self):
        kit = runpy.run_path(str(TOOLS / "fishing-equipment.py"))
        with TemporaryDirectory() as folder:
            kit["assemble"](Path(folder))
            self.compare_models(Path(folder), "nature", 3)


if __name__ == "__main__":
    unittest.main()
