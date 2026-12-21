"""Check the audit graph, pilot selection, and accounting against actual inputs."""
import argparse
import csv
import json
from pathlib import Path
import material_library as library


def check(folder, usage):
    def rows(name):
        with (folder / (name + ".csv")).open(encoding="utf-8") as file:
            return list(csv.DictReader(file))

    files = {f["path"]: f for f in rows("files")}
    surfaces = rows("surfaces")
    models = rows("models")
    overrides = rows("overrides")
    assert files and all(f["lfs"] in ("True", "working-copy") and json.loads(f["export_resources"]) for f in files.values())
    assert len({m["model"] for m in models if "protected" in m["classifications"]}) == 23
    for part in surfaces:
        assert part["classification"]
        for role, path in json.loads(part["maps"]).items():
            assert role in json.loads(files[path]["roles"])
            assert part["surface"] in json.loads(files[path]["consumers"])
    for row in overrides:
        assert "override:" + row["variant"] in json.loads(files[row["path"]]["consumers"])
    for row in files.values():
        for key in json.loads(row["equivalent_pixels"]):
            assert all(files[key][field] == row[field] for field in ("tier", "dimensions", "rgba", "roles"))
    for model in models:
        key = model["folder"] + "/" + model["model"] + ".glb"
        parts = [p for p in surfaces if p["model"] == key]
        assert sum(int(p["triangles"]) for p in parts) == int(model["triangles"])
        consumers = {p["surface"] for p in parts}
        images = {im for part in parts for im in json.loads(part["maps"]).values()}
        owned = {im for im in images if set(json.loads(files[im]["consumers"])) <= consumers}
        assert sum(int(files[im]["bytes"]) for im in owned) == int(model["exclusive_bytes"])
        assert int(model["redundant_bytes"]) <= int(model["exclusive_bytes"])
    # Binding records include an emission column. Only placement rows have five fields.
    records = csv.reader(usage.read_text(encoding="utf-8-sig").splitlines(), delimiter="\t")
    pilot = {(row[1], row[2], row[4]) for row in records if row and row[0] == "materials.ewmap.json"}
    for x, y, name in [(10, 12, "charred_oak"), (10, 13, "shattered_chestnut"), (11, 14, "split_ash"),
                       (12, 11, "gnarled_oak"), (12, 7, "split_ash")]:
        assert (str(x), str(y), "deadtree_" + name) in pilot, name
    catalog = library.Catalog()
    for tier in ("", "256/"):
        for channel in ("albedo", "normal", "orm"):
            key = f"nature/{tier}textures/deadtree_gnarled_oak_wood_{channel}.png"
            assert set(json.loads(files[key]["consumers"])) == {
                f"nature/{name}.glb#0.0" for name in catalog.meshes if catalog.bindings[name][0]["finish"] == "bark_dead"}
    print("Verified pilot, protected originals, references, duplicate semantics and last-consumer accounting.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("usage", type=Path)
    parser.add_argument("--audit", type=Path, default=Path(".perf/materials/audit"))
    args = parser.parse_args()
    check(args.audit, args.usage)
