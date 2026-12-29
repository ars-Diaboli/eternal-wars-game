"""Rebuild every town model and its shared material bindings in isolation."""
import contextlib
import csv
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
    def test_light_tiles_keep_faces_together_and_ignore_unlit_surfaces(self):
        # A lancet at 45 degrees, a small lamp, two narrow fire and crystal
        # facets, and a piece of wall. The facets would look like panes by shape.
        pane = np.array([[0, 0, 0], [1, 0, 1], [1, 2, 1], [.5, 3, .5], [0, 2, 0]])
        p = pane[[[0, 1, 2], [0, 2, 3], [0, 3, 4]]].astype(float)
        p = np.concatenate([p, p[:1]*.03 + 5, p[:1]+7, p[:1]+9, p[:1]+11])
        slots = np.array(["Glow"]*4 + ["Flame", "Crystal", "Weathered"])
        uv = np.full((len(p), 3, 2), -1.0)
        workshop.map_sources(p, slots, uv)
        # Half-precision upload must not interpolate across shader branches.
        tiles = np.floor(uv.astype(np.float16))
        np.testing.assert_array_equal(tiles[:, 0, 0], [0, 0, 0, 3, 1, 2, -1])
        self.assertTrue(np.all(tiles == tiles[:, :1]))
        self.assertTrue(np.all(tiles[:3] == tiles[0]))
        self.assertTrue(np.all(uv[-1] == -1))
        np.testing.assert_allclose(np.ptp(uv[:3].reshape(-1, 2), axis=0), [.875, .875])
        reversed_uv = np.full_like(uv, -1.0)
        workshop.map_sources(p[::-1], slots[::-1], reversed_uv)
        np.testing.assert_allclose(uv, reversed_uv[::-1])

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
        positions = {}
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            text = scene.read_text(encoding="utf-8")
            camera = re.search(r'\[node name="Camera" type="Camera3D" parent="\."\]\n'
                               r'transform = Transform3D\(([^)]+)\)', text)[1]
            c, s = np.cos(np.radians(6)), np.sin(np.radians(6))
            np.testing.assert_allclose(np.fromstring(camera, sep=","),
                                       [1, 0, 0, 0, c, s, 0, -s, c, 3, 45, 171], atol=1e-6)
            self.assertEqual(float(re.search(r'^fov = (.+)$', text, re.M)[1]), 30)
            plots = re.findall(r'\[node name="plot_([^"]+)" type="Marker3D" parent="Town"\]\n'
                               r'transform = Transform3D\(([^)]+)\)\nmetadata/size = Vector3\(([^)]+)\)', text)
            self.assertEqual(len(workshop.catalogue(scene.stem)), len(plots))
            facings = []
            for name, pose, size in plots:
                marker = np.fromstring(pose, sep=",")
                basis = marker[:9].reshape(3, 3)
                scale = np.linalg.norm(basis, axis=0)
                self.assertGreater(basis[1, 1], 0)
                self.assertTrue(np.all(scale > 0))
                np.testing.assert_allclose(basis.T @ basis, np.diag(scale**2), atol=3e-6)
                if name != "town-hall":
                    np.testing.assert_allclose(scale, scale[1], atol=1e-6)
                self.assertTrue(np.all(np.fromstring(size, sep=",") > 0))
                facings.append(np.degrees(np.arctan2(basis[0, 2], basis[2, 2])))
                if name in ("fort", "marketplace", "tavern", "blacksmith", "caravan"):
                    site = tuple(marker[[9, 11]])
                    self.assertNotIn(site, positions.setdefault(name, set()), (scene.stem, name))
                    positions[name].add(site)
            self.assertGreater(np.ptp(facings), 45, scene.stem)

    def test_town_rock_textures_filter_at_distance(self):
        terrain = workshop.LAYOUTS.parents[1] / "textures/terrain"
        for layer in ("cliff", "cliff_ao", "rocky_ground", "rocky_ground_normal"):
            with self.subTest(layer=layer):
                settings = (terrain / f"{layer}.png.import").read_text(encoding="utf-8")
                self.assertIn("mipmaps/generate=true", settings.splitlines())

    def test_cloud_layers_cover_each_town_and_keep_linear_light_channels(self):
        # The baker projects 2.4 by .45 radians into this 8-bit RGB strip.
        # A missing file would silently leave a layout on its editor backdrop.
        folder = workshop.LAYOUTS.parents[1] / "textures/towns"
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            with self.subTest(town=scene.stem):
                with (folder / f"{scene.stem}.png").open("rb") as stream:
                    header = stream.read(26)
                self.assertEqual(header[:8], b"\x89PNG\r\n\x1a\n")
                self.assertEqual(int.from_bytes(header[16:20], "big"), 4096)
                self.assertEqual(int.from_bytes(header[20:24], "big"), 768)
                self.assertEqual(header[24:26], bytes([8, 2]))  # RGB, 8 bits per channel
                settings = (folder / f"{scene.stem}.png.import").read_text(encoding="utf-8").splitlines()
                self.assertIn("compress/mode=0", settings)
                self.assertIn("detect_3d/compress_to=0", settings)

    def test_town_shadow_coverage(self):
        # A cascade spent entirely in front of the nearest plot can't resolve
        # its shadows. The farthest building should still be inside the fade.
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            with self.subTest(town=scene.stem):
                text = scene.read_text(encoding="utf-8")
                lights = dict(re.findall(r'\[node name="([^"]+)" type="DirectionalLight3D" parent="\."\]\n([^\[]+)', text))
                self.assertEqual([name for name, light in lights.items() if "shadow_enabled = true" in light], ["Sun"])
                for name, light in lights.items():
                    keys = re.findall(r'^(\w+) = ', light, re.M)
                    self.assertEqual(len(keys), len(set(keys)), f"Repeated light setting on {name}")
                sun = dict(re.findall(r'^([\w]+) = (.+)$', lights["Sun"], re.M))
                camera = re.search(r'\[node name="Camera" [^\]]+\]\ntransform = Transform3D\(([^)]+)\)([^\[]+)', text)
                pose = np.fromstring(camera[1], sep=",")
                clip = dict(re.findall(r'^(near|far) = (.+)$', camera[2], re.M))
                forward = -pose[:9].reshape(3, 3)[:, 2]
                plots = re.findall(r'\[node name="plot_[^"]+" type="Marker3D" parent="Town"\]\n'
                                   r'transform = Transform3D\(([^)]+)\)', text)
                depths = [(np.fromstring(p, sep=",")[-3:] - pose[9:]) @ forward for p in plots]
                # Bound depth steps to a centimetre at the rear plots even on
                # 24-bit fixed-point buffers. A tiny near plane stripes the hills.
                near, far = float(clip["near"]), float(clip["far"])
                self.assertTrue(0 < near < min(depths) < max(depths) < far)
                self.assertLess(max(depths)**2 * (1 / near - 1 / far) / (2**24 - 1), .01)
                reach = float(sun["directional_shadow_max_distance"])
                self.assertGreater(reach * float(sun["directional_shadow_split_1"]), min(depths))
                self.assertGreater(reach * float(sun["directional_shadow_fade_start"]), max(depths))

    def test_deep_town_layout_and_castle_scale(self):
        # Include the rotated eaves at each plot. The harbour pier projects over water.
        with (workshop.DATA / "creatures.csv").open(encoding="utf-8-sig", newline="") as src:
            fifth = {row["town"]: "dwelling-" + row["id"].replace(".", "_")
                     for row in csv.DictReader(src) if row["tier"] == "5" and row["upgrade"]}
        for scene in sorted(workshop.LAYOUTS.glob("*.tscn")):
            with self.subTest(town=scene.stem):
                plots = re.findall(r'\[node name="plot_([^"]+)" type="Marker3D" parent="Town"\]\n'
                                   r'transform = Transform3D\(([^)]+)\)\nmetadata/size = Vector3\(([^)]+)\)', scene.read_text())
                corners = []
                spans, indices = {}, {}
                for name, pose, size in plots:
                    marker = np.fromstring(pose, sep=",")
                    basis = marker[:9].reshape(3, 3)
                    span = np.fromstring(size, sep=",")
                    spans[name] = span * np.linalg.norm(basis, axis=0)
                    indices[name] = slice(len(corners), len(corners) + 4)
                    for x, z in ((1, 1), (-1, 1), (1, -1), (-1, -1)):
                        corners.append(marker[9:] + basis @ (span * [x, 0, z] / 2))
                x, _, z = np.array(corners).T
                depth = np.sqrt(500**2 - 175**2)
                rear = 36 - depth - 50 * (1 - ((x - 3) / 250) ** 2)
                self.assertTrue(np.all(z >= rear))
                self.assertLessEqual((z - rear)[indices["fort"]].min(), 5)
                self.assertLessEqual((z - rear)[indices[fifth[scene.stem]]].min(), 15)
                hall = indices["town-hall"]
                self.assertLessEqual(z[hall].max(), 36 - (depth + 50) * 2 / 3)
                self.assertGreater(abs(x[hall].mean() - x[indices["fort"]].mean()),
                                   (spans["fort"][0] + spans["town-hall"][0]) / 2)
                ratio = spans["town-hall"] / spans["fort"]
                self.assertTrue(np.all((ratio >= .55) & (ratio <= .70)), ratio)
                self.assertLessEqual(z.max(), 36)
                self.assertGreaterEqual(np.ptp(z), 450)
                self.assertGreaterEqual(np.ptp(x), 350)
                self.assertTrue(np.all(np.abs(x - 3) <= 75 + 175 * (36 - z) / depth))
                self.assertGreater(spans["fort"][0], 5 * spans["tavern"][0])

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
