"""Stage the declared nature meshes, assignments and both finish tiers. Publish only validated outputs."""
import argparse
import hashlib
import json
from pathlib import Path
import runpy
import tempfile

import material_library as library

TOOLS = Path(__file__).parent
NATURE = runpy.run_path(str(TOOLS / "nature-models.py"))
TEXTURES = runpy.run_path(str(TOOLS / "model-textures.py"))
MODELS = NATURE["ROOT"].relative_to(library.REPO)
DATA = library.DATA.relative_to(library.REPO)
TABLES = [DATA / f"material-{table}.csv" for table in ("bindings", "finishes")]


def stage(packs, directory, data=library.DATA):
    catalog = library.Catalog(data)
    current = library.Catalog()
    if current.bindings.keys() - catalog.bindings.keys() or current.finishes.keys() - catalog.finishes.keys():
        raise ValueError("Removing live assignments or finishes needs a separate retirement review")
    directory.mkdir(parents=True, exist_ok=False)
    root = directory / MODELS
    run = NATURE["Run"](False, True, catalog, root)
    for source in sorted(packs.rglob("*.glb")):
        pack = source.parent.name
        if pack in NATURE["PACKS"] and NATURE["target_name"](pack, source.stem) in catalog.meshes:
            run.model(pack, source)
    if {p.stem for p in run.models} != catalog.meshes:
        raise ValueError("Missing pack inputs for " + str(catalog.meshes - {p.stem for p in run.models}))
    retiring = {}
    for name in catalog.meshes:
        light = MODELS / "nature/256" / (name + ".glb")
        copy = library.REPO / light
        if not copy.exists() and copy.with_suffix(".glb.import").exists():
            raise ValueError(f"Orphan light import for {name}")
        if copy.exists():
            # Only a newly enrolled, byte-identical pair can retire automatically.
            full = NATURE["ROOT"] / "nature" / copy.name
            if name in current.meshes or copy.read_bytes() != full.read_bytes():
                raise ValueError(f"Stale or nonidentical light copy of {name}")
            retiring[light] = None
            if copy.with_suffix(".glb.import").exists():
                retiring[light.with_suffix(".glb.import")] = None
    for path in TABLES:
        (directory / path).parent.mkdir(parents=True, exist_ok=True)
        (directory / path).write_bytes((data / path.name).read_bytes())
    # An override can use an existing map that belongs to a different pack.
    for filename in catalog.maps:
        for tier in ("", "256"):
            image = Path("nature") / tier / "textures" / filename
            for rel in (image.with_suffix(".png.import"), image):
                existing = NATURE["ROOT"] / rel
                if existing.exists() and not (root / rel).exists() and (not tier or rel.suffix == ".import"):
                    (root / rel).parent.mkdir(parents=True, exist_ok=True)
                    (root / rel).write_bytes(existing.read_bytes())
    textures = TEXTURES["Run"](False)
    textures.root = root
    textures.finishes(root / "nature", catalog)
    return retiring | {p.relative_to(directory): p.read_bytes() for p in directory.rglob("*") if p.is_file()}


def digest(data):
    return hashlib.sha256(data).hexdigest() if data is not None else None


def write(target, data):
    if data is None:
        target.unlink()
        return
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=target.parent, delete=False) as file:
        file.write(data)
    Path(file.name).replace(target)


def publish(bundle, repo, backup=None, restore=False):
    previous = {}
    for rel, data in bundle.items():
        target = repo / rel
        if (rel.is_absolute() or ".." in rel.parts or rel.drive or not (rel in TABLES or rel.is_relative_to(MODELS))
                or not target.resolve().is_relative_to(repo.resolve())):
            raise ValueError(f"Unsafe bundle path {rel}")
        previous[rel] = target.read_bytes() if target.exists() else None
    changed = [rel for rel in bundle if previous[rel] != bundle[rel]]
    if changed and (backup or restore):
        if backup:
            backup.mkdir(parents=True, exist_ok=False)
            manifest = {}
            for rel, old in previous.items():
                manifest[rel.as_posix()] = [digest(old), digest(bundle[rel])]
                if old is not None:
                    write(backup / rel, old)
            write(backup / "manifest.json", json.dumps(manifest, indent=2).encode())
        done = []
        try:
            for rel in changed:
                write(repo / rel, bundle[rel])
                done.append(rel)
        except Exception:
            for rel in reversed(done):
                write(repo / rel, previous[rel])
            raise
    return changed


def rollback(backup, repo):
    bundle = {}
    for name, (before, after) in json.loads((backup / "manifest.json").read_bytes()).items():
        rel = Path(name)
        if rel.is_absolute() or ".." in rel.parts or rel.drive:
            raise ValueError(name)
        old = (backup / rel).read_bytes() if before else None
        if digest(old) != before or digest((repo / rel).read_bytes() if (repo / rel).exists() else None) != after:
            raise ValueError(f"Changed since publication: {rel}")
        bundle[rel] = old
    return publish(bundle, repo, restore=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--packs", type=Path)
    parser.add_argument("--stage", type=Path, help="New directory outside src")
    parser.add_argument("--catalog", type=Path, default=library.DATA)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--apply", type=Path, metavar="NEW_BACKUP_DIR")
    mode.add_argument("--check", action="store_true")
    mode.add_argument("--restore", type=Path, metavar="BACKUP_DIR")
    args = parser.parse_args()
    for folder in (args.stage, args.apply):
        if folder and folder.resolve().is_relative_to(library.REPO / "src"):
            parser.error("Keep staging and backups outside src")
    if args.restore:
        changes = rollback(args.restore, library.REPO)
    else:
        if not args.stage or not args.packs:
            parser.error("Supply --packs and --stage")
        changes = publish(stage(args.packs, args.stage, args.catalog), library.REPO, args.apply)
    for path in changes:
        print(path)
    print(f"{len(changes)} differences")
    raise SystemExit(int(args.check and bool(changes)))
