"""Guard paint regeneration tests. Run with Python, Pillow and the checked-out LFS portraits."""
from pathlib import Path
import runpy
import tempfile
import unittest

TOOLS = Path(__file__).resolve().parent
PIPELINE = runpy.run_path(str(TOOLS / "model-textures.py"))
MODELS = PIPELINE["ROOT"]
IMP = "icon_creature_inferno.imp.png"


class GuardPaintTests(unittest.TestCase):
    def setUp(self):
        tree = tempfile.TemporaryDirectory()
        self.addCleanup(tree.cleanup)
        assets = Path(tree.name) / "src/Godot/Assets"
        self.root = assets / "models"
        self.ui = assets / "textures/ui/creatures" / IMP
        self.ui.parent.mkdir(parents=True)
        self.ui.write_bytes((MODELS.parent / "textures/ui/creatures" / IMP).read_bytes())
        self.full = self.root / "creatures/textures" / IMP
        self.light = self.root / "creatures/256/textures" / IMP
        catalog = Path(tree.name) / "src/Core/data/creatures.csv"
        catalog.parent.mkdir(parents=True)
        catalog.write_text("id,name\ninferno.imp,Imp\n", encoding="utf-8")

    def refresh(self, check=False):
        run = PIPELINE["Run"](check)
        run.root = self.root
        run.guard_paints()
        return run.changes

    def test_build_from_ui_without_mesh_or_previous_outputs(self):
        unused = self.ui.with_name("icon_creature_unused.png")
        unused.write_bytes(self.ui.read_bytes())
        self.assertEqual(len(self.refresh(check=True)), 4)
        self.assertFalse(self.root.exists())
        self.assertEqual(len(self.refresh()), 4)
        self.assertFalse(self.full.with_name(unused.name).exists())
        self.assertEqual(self.full.read_bytes(), self.ui.read_bytes())
        self.assertEqual(self.light.read_bytes(), (MODELS / "creatures/256/textures" / IMP).read_bytes())
        for output, mode in ((self.full, 2), (self.light, 0)):
            text = output.with_suffix(".png.import").read_text()
            self.assertIn(f"compress/mode={mode}\n", text)
            self.assertIn("mipmaps/generate=true", text)
            self.assertNotIn("uid=", text)
        self.assertFalse(self.refresh())

    def test_portrait_edit_refreshes_both_world_tiers_preserving_all_sidecars(self):
        self.refresh()
        originals = {}
        for file in (self.ui, self.full, self.light):
            sidecar = file.with_suffix(".png.import")
            source = MODELS.parent / sidecar.relative_to(self.root.parent)
            originals[sidecar] = source.read_bytes()
            sidecar.write_bytes(originals[sidecar])
        self.ui.write_bytes((MODELS.parent / "textures/ui/creatures/icon_creature_haven.pikeman.png").read_bytes())
        stale = self.full.read_bytes(), self.light.read_bytes()
        changes = self.refresh(check=True)
        self.assertEqual(len(changes), 2)
        self.assertEqual(stale, (self.full.read_bytes(), self.light.read_bytes()))
        self.assertEqual(changes, self.refresh())
        self.assertEqual(self.full.read_bytes(), self.ui.read_bytes())
        self.assertEqual(self.light.read_bytes(),
                         (MODELS / "creatures/256/textures/icon_creature_haven.pikeman.png").read_bytes())
        for file, data in originals.items():
            self.assertEqual(file.read_bytes(), data)
        self.assertFalse(self.refresh(check=True))

    def test_ui_import_cannot_replace_world_settings(self):
        self.refresh()
        path = self.full.with_suffix(".png.import")
        ui = (MODELS.parent / "textures/ui/creatures" / (IMP + ".import")).read_bytes()
        path.write_bytes(ui)
        with self.assertRaisesRegex(ValueError, "mipmaps"):
            self.refresh()
        self.assertEqual(path.read_bytes(), ui)


if __name__ == "__main__":
    unittest.main()
