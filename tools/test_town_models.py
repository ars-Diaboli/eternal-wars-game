"""Rebuild every town model and its shared material bindings in isolation."""
import contextlib
import importlib
import io
import json
from pathlib import Path
import re
import shutil
from tempfile import TemporaryDirectory
import unittest

import numpy as np

workshop = importlib.import_module("town-models")
models = workshop.LAYOUTS.parents[1] / "models/towns"


def profile(path):
    """Width and depth above ten cuts, independent of paint, overall scale and vertex count."""
    data = path.read_bytes()
    length = int.from_bytes(data[12:16], "little")
    doc = json.loads(data[20:20+length])
    groups = []
    for primitive in doc["meshes"][0]["primitives"]:
        accessor = doc["accessors"][primitive["attributes"]["POSITION"]]
        view = doc["bufferViews"][accessor["bufferView"]]
        offset = 28 + length + view.get("byteOffset", 0) + accessor.get("byteOffset", 0)
        groups.append(np.ndarray((accessor["count"], 3), "<f4", buffer=data, offset=offset,
                                 strides=(view.get("byteStride", 12), 4)))
    points = np.concatenate(groups)
    y = points[:, 1]
    height = np.ptp(y)
    widths = [np.ptp(points[y >= cut, ::2], axis=0) for cut in np.linspace(y.min(), y.max(), 10, endpoint=False)]
    return tuple(np.round(np.concatenate(widths) / height, 2))


class TownModels(unittest.TestCase):
    def test_equivalent_buildings_have_distinct_profiles(self):
        seen = {}
        for path in sorted(models.glob("*/*.glb")):
            key = path.name, profile(path)
            self.assertNotIn(key, seen, (path, seen.get(key)))
            seen[key] = path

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

    def test_distinct_views_and_street_fronts(self):
        shots = set()
        positions = {}
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            text = scene.read_text(encoding="utf-8")
            camera = re.search(r'\[node name="Camera" type="Camera3D" parent="\."\]\n'
                               r'transform = Transform3D\(([^)]+)\)', text)[1]
            shot = tuple(np.fromstring(camera, sep=","))
            self.assertNotIn(shot, shots, scene.stem)
            shots.add(shot)
            plots = re.findall(r'\[node name="plot_([^"]+)" type="Marker3D" parent="Town"\]\n'
                               r'transform = Transform3D\(([^)]+)\)\nmetadata/size = Vector3\(([^)]+)\)', text)
            self.assertEqual(len(workshop.catalogue(scene.stem)), len(plots))
            facings = []
            for name, pose, size in plots:
                marker = np.fromstring(pose, sep=",")
                basis = marker[:9].reshape(3, 3)
                scale = basis[1, 1]
                self.assertGreater(scale, 0)
                np.testing.assert_allclose(basis.T @ basis, np.eye(3)*scale**2, atol=3e-6)
                self.assertTrue(np.all(np.fromstring(size, sep=",") > 0))
                facings.append(np.degrees(np.arctan2(basis[0, 2], basis[2, 2])))
                if name in ("fort", "marketplace", "tavern", "blacksmith", "caravan"):
                    site = tuple(marker[[9, 11]])
                    self.assertNotIn(site, positions.setdefault(name, set()), (scene.stem, name))
                    positions[name].add(site)
            self.assertGreater(np.ptp(facings), 45, scene.stem)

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
