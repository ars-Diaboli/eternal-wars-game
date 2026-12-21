"""Rebuild modular objects in isolation and compare the actual shipped GLBs (requires Git LFS and NumPy)."""
import importlib
from pathlib import Path
import runpy
from tempfile import TemporaryDirectory
import unittest

TOOLS = Path(__file__).resolve().parent
MODELS = TOOLS.parent / "src/Godot/EternalWars.Godot.Assets/models"


class ModelPartsTests(unittest.TestCase):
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
