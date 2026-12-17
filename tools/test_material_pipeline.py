"""Run with python tools/test_material_pipeline.py. Uses only repository inputs and a temporary directory."""
import hashlib
from pathlib import Path
import runpy
import shutil
import struct
import tempfile
import unittest

import material_library as library

BUILD = runpy.run_path(str(Path(__file__).with_name("material-build.py")))
EXPORT = runpy.run_path(str(Path(__file__).with_name("material-export.py")))
MODELS = BUILD["MODELS"]
ROOT = library.REPO / MODELS
TOOLS = BUILD["TEXTURES"]
NAME = "deadtree_split_ash"


class PipelineTests(unittest.TestCase):
    def setUp(self):
        temp = tempfile.TemporaryDirectory()
        self.addCleanup(temp.cleanup)
        self.temp = Path(temp.name)
        self.catalog = library.Catalog()
        self.slots = self.catalog.bindings[NAME]
        self.doc, self.binary = TOOLS["read_glb"]((ROOT / "nature" / (NAME + ".glb")).read_bytes())

    def test_hash_chain_rejects_stale_simplification(self):
        self.doc["materials"][0]["name"] = self.slots[0]["source"]
        self.doc["asset"].pop("extras")
        normalized = TOOLS["write_glb"](self.doc, self.binary)
        sha = hashlib.sha1(normalized).hexdigest()
        self.doc["asset"]["extras"] = {"simplifiedFrom": sha}
        simplified = TOOLS["write_glb"](self.doc, self.binary)
        data = library.convert(NAME, normalized, self.catalog, simplified)
        doc, _ = TOOLS["read_glb"](data)
        self.assertEqual(doc["asset"]["extras"], dict(normalizedFrom=sha, simplifiedFrom=sha,
                         convertedFrom=hashlib.sha256(simplified).hexdigest()))
        with self.assertRaisesRegex(ValueError, "Stale"):
            library.convert(NAME, normalized, self.catalog, normalized)

    def test_invalid_uv(self):
        attrs = self.doc["meshes"][0]["primitives"][0]["attributes"]
        uv = self.doc["accessors"][attrs["TEXCOORD_0"]]
        for field, value in (("type", "VEC3"), ("count", 0), ("byteOffset", len(self.binary))):
            with self.subTest(field=field), self.assertRaises(ValueError):
                previous = uv.get(field, 0)
                uv[field] = value
                try:
                    library.validate(self.doc, self.binary, self.slots, True)
                finally:
                    uv[field] = previous
        with self.assertRaisesRegex(ValueError, "collapsed"):
            library.validate(self.doc, bytes(len(self.binary)), self.slots, True)
        del attrs["TEXCOORD_0"]
        with self.assertRaises(ValueError):
            library.validate(self.doc, self.binary, self.slots, True)

    def test_uv_must_have_a_face_with_area(self):
        part = self.doc["meshes"][0]["primitives"][0]
        uv = self.doc["accessors"][part["attributes"]["TEXCOORD_0"]]
        data = bytearray(self.binary)
        for i, offset in enumerate(library.element_offsets(self.doc, data, uv, 8, 4)):
            struct.pack_into("<ff", data, offset, i, i)
        with self.assertRaisesRegex(ValueError, "collapsed"):
            library.validate(self.doc, data, self.slots, True)

    def test_negative_references_and_out_of_buffer_views(self):
        part = self.doc["meshes"][0]["primitives"][0]
        attrs = part["attributes"]
        uv = self.doc["accessors"][attrs["TEXCOORD_0"]]
        view = self.doc["bufferViews"][uv["bufferView"]]
        for table, field, value in ((attrs, "TEXCOORD_0", -1), (attrs, "POSITION", -1),
                                    (part, "indices", -1), (uv, "bufferView", -1),
                                    (view, "byteOffset", -4), (view, "byteLength", len(self.binary)+4)):
            saved = dict(table)
            with self.subTest(field=field), self.assertRaises(ValueError):
                table[field] = value
                try:
                    library.validate(self.doc, self.binary, self.slots, True)
                finally:
                    table.clear()
                    table.update(saved)

    def test_wood_checks_unmodified_vectors(self):
        attrs = self.doc["meshes"][0]["primitives"][0]["attributes"]
        self.doc["materials"][0]["name"] = self.slots[0]["source"]
        for name in ("POSITION", "NORMAL", "COLOR_0"):
            accessor = self.doc["accessors"][attrs[name]]
            original = dict(accessor)
            for key, value in (("byteOffset", -12), ("componentType", 5123), ("normalized", True)):
                with self.subTest(attribute=name, field=key), self.assertRaises(ValueError):
                    accessor[key] = value
                    try:
                        library.convert(NAME, TOOLS["write_glb"](self.doc, self.binary), self.catalog)
                    finally:
                        accessor.clear()
                        accessor.update(original)

    def test_registered_mesh_layouts(self):
        for name in self.catalog.meshes:
            with self.subTest(mesh=name):
                path = ROOT / "nature" / (name + ".glb")
                doc, binary = TOOLS["read_glb"](path.read_bytes())
                library.validate(doc, binary, self.catalog.bindings[name], True)
                self.assertFalse((path.parent / "256" / path.name).exists())

    def test_merged_and_reordered(self):
        slots = self.slots + [dict(slot="end")]
        with self.assertRaisesRegex(ValueError, "Merged"):
            library.validate(self.doc, self.binary, slots, True)
        parts = self.doc["meshes"][0]["primitives"]
        parts.append(dict(parts[0], material=1))
        self.doc["materials"].append(dict(name="ew_end"))
        library.validate(self.doc, self.binary, slots, True)
        parts.reverse()
        with self.assertRaisesRegex(ValueError, "reordered"):
            library.validate(self.doc, self.binary, slots, True)

    def test_protected_and_unknown(self):
        for table in BUILD["TABLES"]:
            shutil.copyfile(library.REPO / table, self.temp / table.name)
        bindings = self.temp / "material-bindings.csv"
        text = bindings.read_text()
        for value in (text.replace(NAME, sorted(library.protected())[0]), text.replace(",bark_dead,bark_dead", ",bark_dead,unknown")):
            bindings.write_text(value)
            with self.assertRaises(ValueError):
                library.Catalog(self.temp)

    def test_override_only_maps_survive_cleanup_and_wrong_tiers_fail_check(self):
        nature = self.temp / "nature"
        textures = nature / "textures"
        textures.mkdir(parents=True)
        for mesh in self.catalog.meshes:
            shutil.copy(ROOT / "nature" / (mesh + ".glb"), nature)
        for table in BUILD["TABLES"]:
            shutil.copyfile(library.REPO / table, self.temp / table.name)
        with (self.temp / "material-finishes.csv").open("a") as out:
            out.write("\nfixture,fixture_albedo,fixture_normal,fixture_orm,wood\n")
        with (self.temp / "material-bindings.csv").open("a") as out:
            out.write(f"\nfixture,{NAME},split_ash_wood,bark_dead,fixture\n")
        catalog = library.Catalog(self.temp)
        for image in self.catalog.maps:
            for suffix in ("", ".import"):
                path = ROOT / "nature/textures" / (image + suffix)
                shutil.copy(path, textures)
                if image.startswith("deadtree_gnarled_oak_"):
                    shutil.copy(path, textures / ("fixture_" + image.split("_")[-1] + suffix))
        run = TOOLS["Run"](False)
        run.root = self.temp
        run.finishes(nature, catalog)
        run.remove_stale(nature)
        light = nature / "256/textures/fixture_normal.png"
        self.assertTrue(light.is_file())
        check = TOOLS["Run"](True)
        check.root = self.temp
        check.finishes(nature, catalog)
        self.assertFalse(check.changes)
        path = library.finish_file(self.temp, "256/", "fixture")
        path.write_text(path.read_text().replace("/256/", "/").replace("channel = 1", "channel = 0"))
        light.write_bytes(b"stale")
        check.finishes(nature, catalog)
        self.assertEqual(len(check.changes), 2)
        (textures / "fixture_normal.png").unlink()
        with self.assertRaises(FileNotFoundError):
            check.finishes(nature, catalog)
        (nature / "256" / (NAME + ".glb")).touch()
        with self.assertRaisesRegex(ValueError, "single GLB"):
            check.finishes(nature, catalog)

    def test_duplicate_or_wrong_tier_loads(self):
        paths = ["nature/256/textures/" + m for m in self.catalog.maps]
        paths += ["materials/256/finishes/" + name + ".tres" for name in self.catalog.finishes]
        log = self.temp / "loads.log"
        def record(items):
            log.write_text("".join(f"Completed load for: 'res://shared/models/{p}'\n" for p in items))
            EXPORT["verify_log"]([log], "256/", self.catalog)
        record(paths)
        for invalid in (paths[:-1], paths + paths[:1], paths + [paths[0].replace("/256/", "/")]):
            with self.assertRaises(ValueError):
                record(invalid)
        with self.assertRaises(ValueError):
            EXPORT["verify_finishes"]({}, {}, self.catalog)

    def test_cutouts_and_simple_bark_are_distinct(self):
        for name in ("tree_pedunculate_oak", "tree_norway_maple", "shrub_black_elder", "shrub_common_hazel"):
            slots = self.catalog.bindings[name]
            bark, leaves = [self.catalog.finishes[x["finish"]] for x in slots]
            self.assertNotIn(bark["albedo"] + ".png", self.catalog.cutouts)
            self.assertIn(leaves["albedo"] + ".png", self.catalog.cutouts)
            self.assertNotIn("transparency", library.resource("", bark))
            self.assertIn("alpha_scissor_threshold = 0.39", library.resource("256/", leaves))
            self.assertEqual(leaves["normal"] == "-", name.startswith("tree_"))
            self.assertNotIn("/-.png", library.resource("", leaves))

    def test_invalid_fan_and_missing_source_alpha(self):
        name = "tree_pedunculate_oak"
        doc, binary = TOOLS["read_glb"]((ROOT / "nature" / (name + ".glb")).read_bytes())
        slots = self.catalog.bindings[name]
        for mat, slot in zip(doc["materials"], slots):
            mat["name"] = slot["source"]
        with self.assertRaisesRegex(ValueError, "incompatible"):
            library.validate(doc, binary, slots, False)
        part = doc["meshes"][0]["primitives"][1]
        doc["accessors"][part["indices"]]["count"] -= 3
        with self.assertRaisesRegex(ValueError, "fan topology"):
            library.grade(doc, bytearray(binary), part, "canopy")

    def test_retired_pair_is_restored_with_bindings(self):
        repo = self.temp / "repo"
        backup = self.temp / "backup"
        light = BUILD["MODELS"] / "nature/256/legacy.glb"
        table = BUILD["TABLES"][0]
        BUILD["write"](repo / light, b"old")
        BUILD["write"](repo / table, b"before")
        BUILD["publish"]({light: None, table: b"after"}, repo, backup)
        self.assertFalse((repo / light).exists())
        BUILD["rollback"](backup, repo)
        self.assertEqual((repo / light).read_bytes(), b"old")
        self.assertEqual((repo / table).read_bytes(), b"before")

    def test_publish_noop_and_rollback_preserve_generation(self):
        repo = self.temp / "repo"
        backup = self.temp / "backup"
        mesh = MODELS / "nature/a.glb"
        table = BUILD["TABLES"][0]
        bundle = {mesh: b"new", table: b"bindings"}
        BUILD["write"](repo / table, b"prior")
        BUILD["publish"](bundle, repo, backup)
        self.assertFalse(BUILD["publish"](bundle, repo, backup))
        (repo / mesh).write_bytes(b"edited")
        with self.assertRaises(ValueError):
            BUILD["rollback"](backup, repo)
        self.assertEqual((repo / table).read_bytes(), b"bindings")
        (repo / mesh).write_bytes(b"new")
        BUILD["rollback"](backup, repo)
        self.assertFalse((repo / mesh).exists())
        self.assertEqual((repo / table).read_bytes(), b"prior")


if __name__ == "__main__":
    unittest.main()
