"""Rebuild every town model and its shared material bindings in isolation."""
import contextlib
import importlib
import io
from pathlib import Path
import re
import shutil
from tempfile import TemporaryDirectory
import unittest

import numpy as np

workshop = importlib.import_module("town-models")
models = workshop.LAYOUTS.parents[1] / "models/towns"


class TownModels(unittest.TestCase):
    def test_buildings_match_shipped_meshes_and_finishes(self):
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            town = scene.stem
            with self.subTest(town=town), TemporaryDirectory() as temp:
                root = Path(temp)
                target = root / town
                source = models / town
                target.mkdir()
                for settings in source.glob("*.glb.import"):
                    shutil.copyfile(settings, target / settings.name)
                with contextlib.redirect_stdout(io.StringIO()):
                    workshop.build(root, town)
                files = sorted(target.glob("*.glb"))
                self.assertEqual([p.name for p in files], sorted(p.name for p in source.glob("*.glb")))
                for plot, levels in workshop.catalogue(town).items():
                    # Check the vertex and index data without GLB names and metadata.
                    def geometry(level):
                        data = (target / f"{plot}_{level}.glb").read_bytes()
                        return data[28 + int.from_bytes(data[12:16], "little"):]
                    self.assertEqual(len(levels), len({geometry(level) for level in levels}), (town, plot))
                for path in files:
                    self.assertTrue(path.read_bytes() == (source / path.name).read_bytes(), path.name)
                    name = path.name + ".import"
                    self.assertEqual((target / name).read_text(), (source / name).read_text())

    def test_reserves_leave_all_plot_centres_clear(self):
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            with self.subTest(town=scene.stem):
                text = scene.read_text(encoding="utf-8")
                plots = re.findall(r'\[node name="plot_[^"]+" type="Marker3D" parent="Town"\]\n'
                                   r'transform = Transform3D\(([^)]+)\)', text)
                self.assertGreater(len(plots), 15)
                centres = [np.fromstring(p, sep=",")[-3::2] for p in plots]
                for label in ("A", "B"):
                    marker = re.search(rf'\[node name="Reserve{label}" type="Marker3D" parent="Town"\]\n'
                                       r'position = Vector3\(([^)]+)\)\nmetadata/size = Vector3\(5, 6, 5\)', text)
                    self.assertIsNotNone(marker)
                    pos = np.fromstring(marker[1], sep=",")[::2]
                    for other in centres:
                        self.assertGreaterEqual(max(abs(pos - other)), 5, (label, other))
                    centres.append(pos)


if __name__ == "__main__":
    unittest.main()
