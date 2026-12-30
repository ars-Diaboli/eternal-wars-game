"""Rebuild modular objects in isolation and compare the actual shipped GLBs (requires Git LFS and NumPy)."""
import csv
import importlib
import json
from pathlib import Path
import runpy
import struct
from tempfile import TemporaryDirectory
import unittest

import numpy as np

import faction_villages
import farm_scenery
import cropland
import frontier_scenery
import industrial_parts
import landscape_details
import organic_surface
import object_finishes
import regional_scenery
import rural_vehicles
import scenery_parts
import site_architecture
import stone_scenery
import terrain_edges
import terrain_formations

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

    def test_pickups(self):
        pickups = runpy.run_path(str(TOOLS / "pickup-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            pickups["generate"](out)
            self.compare_models(out, "objects", 16)

    def test_solid_artifacts(self):
        art = runpy.run_path(str(TOOLS / "artifact-models.py"))
        with (art["SRC"] / "Core/data/artifacts.csv").open(encoding="utf-8-sig", newline="") as stream:
            catalog = {row["id"] for row in csv.DictReader(stream)}
        self.assertEqual(catalog, set(art["SOLIDS"]))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for name in art["SOLIDS"]:
                with self.subTest(model=name):
                    mesh = art["sculpt"](name)
                    points, normal, uv, faces = mesh
                    self.assertTrue(np.all((uv >= 0) & (uv <= 1)))
                    np.testing.assert_allclose(np.linalg.norm(normal, axis=1), 1, atol=1e-6)
                    a,b,c = points[faces].transpose(1,0,2)
                    self.assertTrue(np.all(np.linalg.norm(np.cross(b-a,c-a),axis=1) > 1e-10))
                    # Closed shells, including the inside of a roll or ring.
                    edges = np.stack((faces, np.roll(faces, -1, axis=1)), axis=-1).reshape(-1,2)
                    forward = set(map(tuple, edges))
                    self.assertEqual(len(forward), len(edges))
                    self.assertEqual(forward, {(j,i) for i,j in forward})
                    art["write"](out, name, mesh)
            self.compare_models(out, "objects", len(art["SOLIDS"]))

    def test_ore_seam_colour_continuity(self):
        # A UV or material boundary may split one position into several vertices.
        # Only the baked crevice shade (up to 21%) should change their colour.
        path = MODELS / "objects" / "object_pile_ore.glb"
        doc, binary = scenery_parts.glb["read_glb"](path.read_bytes())
        corners = {}
        for primitive in doc["meshes"][0]["primitives"]:
            def attribute(name, dtype, width):
                attr = doc["accessors"][primitive["attributes"][name]]
                start = doc["bufferViews"][attr["bufferView"]]["byteOffset"]
                return np.frombuffer(binary, dtype, attr["count"]*width, start).reshape(-1, width)

            for point, tint in zip(attribute("POSITION", "<f4", 3), attribute("COLOR_0", "u1", 4)):
                corners.setdefault(tuple(point), []).append(tint[:3])
        for point, colours in corners.items():
            self.assertTrue(np.all(np.min(colours, axis=0) >= .79*np.max(colours, axis=0)-1), point)

    def check_atlas(self, doc, binary, primitive, quadrant=None):
        def read(index, dtype, width):
            attr = doc["accessors"][index]
            start = doc["bufferViews"][attr["bufferView"]]["byteOffset"]
            return np.frombuffer(binary, dtype, attr["count"]*width, start)

        uv = read(primitive["attributes"]["TEXCOORD_0"], "<f4", 2).reshape(-1, 2)
        faces = read(primitive["indices"], "<u2", 1).reshape(-1, 3)
        self.assertTrue(((uv >= .02) & (uv <= .98)).all())
        self.assertGreaterEqual(abs(uv-.5).min(), .02)
        self.assertFalse(np.ptp(np.floor(uv[faces]*2), axis=1).any())
        if quadrant is not None:
            self.assertTrue((np.floor(uv*2) == quadrant).all())

    def test_pickup_atlases(self):
        for model, surfaces in {
            "pile_ore": {"matte", "metal"}, "pile_sulfur": {"matte"}, "pile_crystal": {"matte"},
            "pile_mercury": {"timber"}, "pile_lumber": {"timber", "matte"}, "chest": {"timber", "metal", "matte"},
            "loot_mages-chest": {"timber", "metal", "matte"},
            "pandoras-box": {"timber", "metal", "matte"},
            "loot_campfire": {"matte", "timber"},
            "loot_supply-crates": {"timber", "metal", "matte"},
            "loot_travelers-wagon": {"timber", "metal", "matte"},
            "loot_corpse": {"timber", "metal", "matte"},
        }.items():
            with self.subTest(model=model):
                path = MODELS / "objects" / ("object_" + model + ".glb")
                doc, binary = scenery_parts.glb["read_glb"](path.read_bytes())
                seen = set()
                for primitive in doc["meshes"][0]["primitives"]:
                    slot = doc["materials"][primitive["material"]]["name"].removeprefix("Pickup_")
                    if slot in surfaces:
                        self.check_atlas(doc, binary, primitive)
                        seen.add(slot)
                self.assertEqual(seen, surfaces)

    def test_ironwork(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        quadrants = {"Timber": (0, 0), "Alloy": (1, 0), "Weathered": (1, 1)}
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("wayposts", "schools"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    name = "object_" + key.replace(".", "_")
                    if name not in object_finishes.IRONWORK:
                        continue
                    with self.subTest(model=key):
                        sites["art"].reset(key)
                        draw()
                        faces = sites["art"].faces
                        points = np.vstack([face for face, _, _ in faces])
                        centre = (points[:, 0].min() + points[:, 0].max()) / 2
                        self.assertLessEqual(np.ptp(points[:, [0, 2]], axis=0).max(), 1)
                        if key != "prison":
                            # The new barrier crosses behind the old rider position.
                            mid = (points[:, 2].min() + points[:, 2].max()) / 2
                            for face, _, _ in faces:
                                x, y, z = np.asarray(face).T
                                if y.max() > .07 and x.min() <= centre+.19 and x.max() >= centre-.19:
                                    self.assertTrue(z.max() < mid-.19 or z.min() > mid+.19)
                        sites["export"](out, name, False)
                        doc, data = scenery_parts.glb["read_glb"]((out / (name + ".glb")).read_bytes())
                        seen = set()
                        for primitive in doc["meshes"][0]["primitives"]:
                            slot = doc["materials"][primitive["material"]]["name"]
                            seen.add(slot)
                            if slot != "Glow":
                                self.check_atlas(doc, data, primitive, quadrants[slot])
                        self.assertEqual(seen, {"Alloy", "Weathered"} if key == "prison" else set(quadrants) | {"Glow"})
            self.compare_models(out, "objects", 6)

    def test_groves_and_springs(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        effects = {
            "buff.rainbow": {"Rainbow", "Water"},
            "buff.mineral-spring": {"Water", "Cascade"},
            "buff.fountain-of-youth": {"Water", "Cascade"},
            "buff.fountain-of-magic": {"Water", "Mana"},
            "buff.magic-well": {"Water"},
            "buff.mana-vortex": {"Mana"},
            "provider.mystical-garden": {"Glow"},
            "buff.clover-field": set(), "buff.faerie-ring": set(), "bank.forest-glen": set(),
            "training.tree-of-knowledge": set(), "training.garden-of-revelation": set(),
        }
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("relics", "banks", "schools", "sacred", "providers"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    if key not in effects:
                        continue
                    with self.subTest(model=key):
                        sites["art"].reset(key)
                        draw()
                        name = "object_" + key.replace(".", "_")
                        sites["export"](out, name, False)
                        doc, data = scenery_parts.glb["read_glb"]((out / (name + ".glb")).read_bytes())
                        slots = {m["name"] for m in doc["materials"]}
                        self.assertEqual(slots - set(object_finishes.SLOTS), effects[key] | {"Earth"})
                        for primitive in doc["meshes"][0]["primitives"]:
                            if doc["materials"][primitive["material"]]["name"] == "Earth":
                                self.check_atlas(doc, data, primitive)
            self.compare_models(out, "objects", len(effects))

    def check_masonry(self, path, machinery=()):
        quadrants = {"Weathered": (0, 0), "Earth": (1, 0), "Timber": (0, 1), "Alloy": (1, 1)}
        doc, data = scenery_parts.glb["read_glb"](path.read_bytes())
        slots = {m["name"] for m in doc["materials"]}
        self.assertIn("Weathered", slots)
        if path.stem != "object_obelisk":
            self.assertIn("Earth", slots)
        self.assertEqual("Portal" in slots, path.stem.startswith("object_monolith_") or path.stem == "object_town-gate")
        self.assertEqual(slots & {"Paddles", "Water", "Sails"}, set(machinery))
        for primitive in doc["meshes"][0]["primitives"]:
            slot = doc["materials"][primitive["material"]]["name"]
            if slot not in ("Glow", "Portal") and slot not in machinery:
                self.check_atlas(doc, data, primitive, quadrants[slot])

    def test_stores_and_mills(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        moving = {"provider.windmill": {"Sails"}, "provider.water-wheel": {"Paddles", "Water"}}
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for key, draw in importlib.import_module("site_providers").MODELS.items():
                if key not in moving and not key.startswith("warehouse."):
                    continue
                with self.subTest(model=key):
                    sites["art"].reset(key)
                    draw()
                    name = "object_" + key.replace(".", "_")
                    sites["export"](out, name, False)
                    self.check_masonry(out / (name + ".glb"), moving.get(key, ()))
            self.compare_models(out, "objects", 8)

    def test_service_and_training_landmarks(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("relics", "schools", "sacred", "wayposts", "village"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    name = "object_" + key.replace(".", "_")
                    if name in object_finishes.LANDMARKS:
                        sites["art"].reset(key)
                        draw()
                        sites["export"](out, name, False)
            mines = runpy.run_path(str(TOOLS / "mine-models.py"))
            mines["obelisk"]()
            mines["export"](out, "object_obelisk")
            for path in out.glob("*.glb"):
                with self.subTest(model=path.stem):
                    self.check_masonry(path)
            self.compare_models(out, "objects", 30)

    def test_shrine_footprints(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for key, draw in importlib.import_module("site_shrines").MODELS.items():
                with self.subTest(model=key):
                    level = int(key.split(".")[1])
                    width = 1 if level == 1 else 3
                    sites["art"].reset(key)
                    draw()
                    faces = sites["art"].faces
                    points = np.vstack([face for face, _, _ in faces])
                    centre = (points.min(axis=0) + points.max(axis=0)) / 2
                    self.assertLessEqual(np.ptp(points[:, 0]), width)
                    self.assertLessEqual(np.ptp(points[:, 2]), 2)
                    # Check whole faces after fitting about the bounds. Only flush paving
                    # and grass belong on V. Level II leaves both front corners clear.
                    occupied = set()
                    for face, _, _ in faces:
                        x, y, z = np.asarray(face).T
                        x, z = x - centre[0], z - centre[2]
                        if z.max() > 0 and level < 3:
                            self.assertLessEqual(abs(x).max(), .5)
                        if y.max() > .05 and z.max() > 0:
                            self.assertTrue(x.min() > .5 or x.max() < -.5)
                        if y.max() > .5:
                            occupied.add((round(x.mean()), z.mean() > 0))
                    blocked = {(i, False) for i in range(-(width // 2), width // 2 + 1)}
                    if level == 3:
                        blocked.update({(-1, True), (1, True)})
                    self.assertEqual(occupied, blocked)
                    name = "object_" + key.replace(".", "_")
                    sites["export"](out, name, False)
                    self.check_masonry(out / (name + ".glb"))
            self.compare_models(out, "objects", 24)

    def test_banks_and_training_courts(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("banks", "schools"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    if group == "banks" and key == "bank.forest-glen":
                        continue  # Understory atlas, checked with the other groves.
                    if group == "schools" and key not in {"training.arena", "training.colosseum"}:
                        continue
                    with self.subTest(model=key):
                        sites["art"].reset(key)
                        draw()
                        name = "object_" + key.replace(".", "_")
                        sites["export"](out, name, False)
                        self.check_masonry(out / (name + ".glb"))
            self.compare_models(out, "objects", 14)

    def test_interactables(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for group in ("wayposts", "sacred", "relics"):
                for key, draw in importlib.import_module("site_" + group).MODELS.items():
                    name = "object_" + key.replace(".", "_")
                    if name in object_finishes.PASSAGES or key.startswith(("border.guard.", "quest.guard", "buff.fountain")):
                        sites["art"].reset(key)
                        draw()
                        sites["export"](out, name, False)
                        if name in object_finishes.PASSAGES:
                            with self.subTest(model=key):
                                self.check_masonry(out / (name + ".glb"))
            self.compare_models(out, "objects", 32)

    def check_mine_materials(self, doc, data):
        quadrants = {"Weathered": (1, 1), "Pickup_matte": (1, 1),
                     "Timber": (0, 0), "Pickup_timber": (0, 0),
                     "Alloy": (1, 0), "Pickup_metal": (1, 0)}
        for primitive in doc["meshes"][0]["primitives"]:
            slot = doc["materials"][primitive["material"]]["name"]
            if slot in quadrants:
                self.check_atlas(doc, data, primitive, quadrants[slot])

    def test_mine_workshops(self):
        mines = runpy.run_path(str(TOOLS / "mine-models.py"))
        with TemporaryDirectory() as folder:
            mines["assemble_mines"](Path(folder))
            self.compare_models(Path(folder), "objects", 18)
            for file in Path(folder).glob("*.glb"):
                with self.subTest(model=file.stem):
                    doc, data = scenery_parts.glb["read_glb"](file.read_bytes())
                    if file.stem.startswith("object_mine_") and not file.stem.endswith(("_sulfur", "_crystal")):
                        self.check_mine_materials(doc, data)
                        continue
                    for primitive in doc["meshes"][0]["primitives"]:
                        slot = doc["materials"][primitive["material"]]["name"]
                        if slot in ("Weathered", "Pickup_metal", "Pickup_matte", "Pickup_timber"):
                            self.check_atlas(doc, data, primitive)

    def test_district_mines(self):
        # A local roof must leave the saw, cart and air effects in their original positions.
        def tracks(path):
            doc, data = scenery_parts.glb["read_glb"](path.read_bytes())
            self.check_mine_materials(doc, data)
            result = {}
            for part in doc["meshes"][0]["primitives"]:
                name = doc["materials"][part["material"]]["name"]
                if name not in ("MillSaw", "MineMotion", "MineAir", "MineHeat"):
                    continue
                for key in ("POSITION", "TEXCOORD_1"):
                    if key not in part["attributes"]:
                        continue
                    accessor = doc["accessors"][part["attributes"][key]]
                    view = doc["bufferViews"][accessor["bufferView"]]
                    start = view["byteOffset"]
                    result[name, key] = data[start:start+view["byteLength"]]
            return result

        mines = runpy.run_path(str(TOOLS / "mine-models.py"))
        with TemporaryDirectory() as folder:
            mines["assemble_districts"](Path(folder))
            self.compare_models(Path(folder), "objects", 32)
            for path in Path(folder).glob("*.glb"):
                base = path.stem.rsplit("_", 1)[0]
                self.assertTrue(tracks(path) == tracks(MODELS / "objects" / (base+".glb")), path.name)

    def test_roadside_services(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with TemporaryDirectory() as folder:
            keys = sites["assemble"](Path(folder), ["roadside"])
            self.assertCountEqual(keys, ["tavern", "marketplace"])
            for key in keys:
                self.check_masonry(Path(folder) / ("object_" + key + ".glb"))
                self.assertFalse(list((MODELS / "objects").glob("object_" + key + "_*.glb")))
            self.compare_models(Path(folder), "objects", 2)

    def test_faction_buildings(self):
        sites = runpy.run_path(str(TOOLS / "site-models.py"))
        with (TOOLS.parent / "src/Core/data/creatures.csv").open(encoding="utf-8-sig") as file:
            roster = list(csv.DictReader(file))
        upgrades = {row["upgrade"] for row in roster}
        base = [row for row in roster if row["id"] not in upgrades]
        with TemporaryDirectory() as folder:
            for faction in [*site_architecture.STYLES, "neutral"]:
                with self.subTest(faction=faction):
                    keys = sites["assemble"](Path(folder), faction=faction)
                    recruits = ["dwelling." + row["id"] for row in base if (row["town"] or "neutral") == faction]
                    if faction == "neutral":
                        self.assertCountEqual(keys, recruits)
                    else:
                        self.assertCountEqual(keys, ["dwelling." + faction, "town." + faction, *recruits])
                        self.check_masonry(Path(folder) / ("object_town_" + faction + ".glb"))
            self.compare_models(Path(folder), "objects", 20 + len(base))

    def test_rural_vehicles(self):
        with TemporaryDirectory() as folder:
            out = Path(folder)
            rural_vehicles.assemble(out)
            self.compare_models(out, "nature", 3)
            with self.assertRaisesRegex(ValueError, "chassis"):
                rural_vehicles.assemble(out, load="logs")

    def test_interchangeable_loads_keep_running_gear(self):
        def gear(blob, count):
            doc, data = scenery_parts.glb["read_glb"](blob)
            self.assertEqual(len(doc["meshes"][0]["primitives"]), 1)
            attrs = doc["meshes"][0]["primitives"][0]["attributes"]
            values = []
            for name, width in (("POSITION", 3), ("NORMAL", 3), ("TEXCOORD_0", 2), ("COLOR_0", 3)):
                view = doc["accessors"][attrs[name]]["bufferView"]
                start = doc["bufferViews"][view]["byteOffset"]
                values.append(data[start:start+count*width*4])
            return values

        with TemporaryDirectory() as folder:
            out = Path(folder)
            for name, spec in rural_vehicles.VEHICLES.items():
                chassis = scenery_parts.Part()
                rural_vehicles.running_gear(chassis, spec)
                filename = "rural_" + name + ".glb"
                default = (MODELS / "nature" / filename).read_bytes()
                for load in rural_vehicles.LOADS:
                    if load == spec.cargo:
                        continue
                    with self.subTest(vehicle=name, load=load):
                        rural_vehicles.assemble(out, name, load)
                        alternate = (out / filename).read_bytes()
                        self.assertTrue(default != alternate)
                        self.assertTrue(gear(default, len(chassis.vertices)) == gear(alternate, len(chassis.vertices)))

    def test_fields_and_villages(self):
        self.check_assemblies([farm_scenery, faction_villages], 19)

    def test_carvings_masonry_and_landforms(self):
        self.check_assemblies([stone_scenery, terrain_formations], 47)

    def test_workshops_and_terrain_edges(self):
        self.check_assemblies([industrial_parts, terrain_edges], 48)

    def test_roads_caves_and_woodland(self):
        self.check_assemblies([landscape_details], 52)

    def test_frontiers(self):
        self.check_assemblies([frontier_scenery], 54)

    def test_regional_scenery(self):
        self.check_assemblies([regional_scenery], 22)

    def test_cropland(self):
        self.check_assemblies([cropland], 10)

    def test_wild_scenery(self):
        families = ("ice", "lava", "fungi", "rift", "mound", "pine", "under", "curse")
        self.check_assemblies([importlib.import_module("wild_" + family) for family in families], 39)

    def test_shared_organic_finish(self):
        from PIL import Image
        for slot, expected in organic_surface.maps():
            path = MODELS / "nature" / "textures" / f"understory_{slot}.png"
            with self.subTest(slot=slot), Image.open(path) as image:
                np.testing.assert_array_equal(np.array(image), np.array(expected))
                self.assertEqual(image.size, (1024, 1024))
            with Image.open(MODELS / "nature" / "256" / "textures" / path.name) as small:
                self.assertEqual(small.size, (256, 256))

    def test_landscape_atlas_islands(self):
        # A triangle crossing a quadrant boundary paints wood grain on soil or leaves.
        for prefix in (*landscape_details.FAMILIES, *frontier_scenery.FAMILIES, "farm", "tidal", "village", "workshop", "regional"):
            for path in (MODELS / "nature").glob(prefix+"_*.glb"):
                if prefix == "regional" and path.stem.split("_")[-1] not in regional_scenery.TIMBER:
                    continue
                if path.stem in frontier_scenery.STONE:
                    continue  # Slate tiles across the full sheet.
                with self.subTest(model=path.stem):
                    doc, binary = scenery_parts.glb["read_glb"](path.read_bytes())
                    primitive = doc["meshes"][0]["primitives"][0]

                    self.check_atlas(doc, binary, primitive)
                    organic = path.stem in landscape_details.ORGANIC | frontier_scenery.ORGANIC
                    paint = "understory" if organic else "rural_timber_wagon_fields"
                    if path.stem == "woodlot_tracks":
                        paint = "copse"
                    elif path.stem in terrain_edges.OBSTACLES:
                        paint = "estuary"
                    self.assertIn(f"textures/{paint}_albedo.png", [i["uri"] for i in doc["images"]])

    def check_assemblies(self, recipes, expected):
        data = TOOLS.parent / "src/Core/data"
        with (data / "scenery.csv").open(encoding="utf-8-sig") as source:
            shapes = {r["id"]: r["footprint"].split("/") for r in csv.DictReader(source)}
        with (data / "scenery-models.csv").open(encoding="utf-8-sig") as source:
            rows = {r["model"]: r for r in csv.DictReader(source)}
        with TemporaryDirectory() as folder:
            out = Path(folder)
            for recipe in recipes:
                recipe.assemble(out)
            self.compare_models(out, "nature", expected)
            for path in out.glob("*.glb"):
                with self.subTest(model=path.stem):
                    row = rows[path.stem]
                    shape = shapes[row["row"]]
                    doc, binary = scenery_parts.glb["read_glb"](path.read_bytes())
                    self.assertEqual(len(doc["meshes"]), 1)
                    primitives = doc["meshes"][0]["primitives"]
                    pine = path.stem.startswith("wild_pine_")
                    self.assertEqual(len(primitives), 2 if pine else 1)
                    def positions(primitive):
                        pos = doc["accessors"][primitive["attributes"]["POSITION"]]
                        start = doc["bufferViews"][pos["bufferView"]]["byteOffset"]
                        return np.frombuffer(binary, "<f4", pos["count"] * 3, start).reshape(-1, 3)

                    vertices = np.vstack([positions(p) for p in primitives])
                    # Check the swept footprint at the largest placement scale, including intermediate turns.
                    turn = np.deg2rad(90 if shape == ["B"] else 15 if row["row"].startswith("scenery.hamlet.") else 7.2)
                    # Mirror SceneryDressing.Own for the enlarged workshop yards.
                    tight = path.stem.startswith("workshop_") and float(row["scale"]) > .9
                    if tight:
                        turn = np.deg2rad(6)
                    size = 1.18 * (1.04 if tight else 1.1) * float(row["scale"])
                    fruit = path.stem in {"farm_apple_tree", "farm_cherry_tree", "farm_orchard",
                                             "cropland_bloom", "cropland_pear", "cropland_russet", "cropland_split"}
                    if pine or fruit:
                        size *= 1.1  # SceneryArtModel.TreeGrowth after fitting
                    x, z = np.abs(vertices[:, 0]), np.abs(vertices[:, 2])
                    self.assertTrue(np.isfinite(vertices).all())
                    if (path.stem.startswith(("winter_", "remnant_", "workshop_", "regional_", "wild_", "cropland_"))
                            or path.stem in landscape_details.ORGANIC
                            or path.stem.partition("_")[0] in frontier_scenery.FAMILIES):
                        self.assertAlmostEqual(float(vertices[:, 1].min()), 0., places=5,
                                               msg="dry scenery must sit on its footprint")
                    if path.stem == "tidal_raft":
                        self.assertLess(abs(vertices[:, 1].min()), .04, "raft must sit at the surface")
                    elif path.stem.startswith("tidal_") or path.stem == "village_swamp_bestiary":
                        self.assertLess(vertices[:, 1].min(), 0, "missing submerged geometry")
                        self.assertGreater(vertices[:, 1].max(), 0, "no visible geometry above water")
                    if path.stem.startswith("peak_"):
                        self.assertEqual(shape, ["BBB", "BBB", "BB."])
                        self.assertEqual(row["facing"], "front")
                        # The diagonal x + z = 1 separates the mesh from the walkable corner.
                        # Maximise the projection for every vertex over the continuous turn range.
                        total = vertices[:, 0] + vertices[:, 2]
                        diff = np.abs(vertices[:, 0] - vertices[:, 2])
                        angle = np.minimum(turn, np.arctan2(diff, total))
                        self.assertLessEqual(size * np.max(total*np.cos(angle) + diff*np.sin(angle)), 1)
                    if pine:
                        # The spire and needles can overhang the trunk's cell.
                        self.assertEqual(shape, ["B"])
                        self.assertEqual(doc["materials"][primitives[1]["material"]]["alphaMode"], "MASK")
                        # The lowest spray can precede the foot. The trunk must reach the ground
                        # even at maximum growth after the view's .03 tile sink.
                        wood = positions(primitives[0])
                        self.assertLessEqual(size * wood[:, 1].min(), .03)
                        foot = wood[wood[:, 1] < .25]
                        self.assertLessEqual(size * np.hypot(foot[:, 0], foot[:, 2]).max(), .5)
                        self.assertLessEqual(size * np.hypot(x, z).max(), .75 * 1.1)
                        continue
                    if path.stem.startswith("wild_rift_") and len(shape) == 2:
                        self.assertEqual(shape, ["B.", ".B"])
                        # Every vertex stays on the same side of both centre lines throughout the turn.
                        self.assertTrue((vertices[:, 0] * vertices[:, 2] > 0).all())
                        self.assertTrue((np.minimum(x, z) > np.maximum(x, z) * np.tan(turn)).all())
                    for a, b, span in ((x, z, len(shape[0])), (z, x, len(shape))):
                        angle = np.minimum(turn, np.arctan2(b, a))
                        extent = np.max(a * np.cos(angle) + b * np.sin(angle))
                        if fruit:
                            # Only the crowns may overhang. Check the lowest quarter tile separately.
                            foot = vertices[:, 1] * size <= .25
                            self.assertTrue(foot.any())
                            self.assertLessEqual(size * np.max((a * np.cos(angle) + b * np.sin(angle))[foot]), span / 2)
                        self.assertLessEqual(size * extent, span / 2 + (.1 if fruit else 0))

    def test_fishing_equipment(self):
        kit = runpy.run_path(str(TOOLS / "fishing-equipment.py"))
        with TemporaryDirectory() as folder:
            kit["assemble"](Path(folder))
            self.compare_models(Path(folder), "nature", 4)


if __name__ == "__main__":
    unittest.main()
