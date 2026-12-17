"""Verify the material audit's files.csv dependencies against a Windows Desktop PCK v4 index."""
import argparse
import csv
import json
import struct
import re
import material_library as library
from pathlib import Path


def index(stream, remaps=None):
    magic, version, _, _, _, flags, base, directory = struct.unpack("<4s5IQQ", stream.read(40))
    if magic != b"GDPC" or version != 4 or flags & 1:
        raise ValueError("Expected a standalone unencrypted Godot v4 pack index")
    stream.seek(directory)
    count, = struct.unpack("<I", stream.read(4))
    entries = {}
    for _ in range(count):
        length, = struct.unpack("<I", stream.read(4))
        name = stream.read(length).rstrip(b"\0").decode()
        offset, size, checksum, _ = struct.unpack("<QQ16sI", stream.read(36))
        if base + offset + size > directory:
            raise ValueError("Invalid pack entry " + name)
        if remaps is not None and name.startswith("shared/models/materials/") and name.endswith(".tres.remap"):
            position = stream.tell()
            stream.seek(base + offset)
            match = re.search(rb'path="res://([^"]+)"', stream.read(size))
            if not match:
                raise ValueError(f"Invalid material remap {name}")
            remaps[name] = match[1].decode()
            stream.seek(position)
        entries[name] = (size, checksum.hex())
    return entries


def verify_finishes(entries, remaps, catalog):
    targets = set()
    for name in catalog.meshes:
        if (f"shared/models/nature/{name}.glb.import" not in entries
                or f"shared/models/nature/256/{name}.glb.import" in entries):
            raise ValueError(f"Missing or duplicated converted mesh {name}")
    for tier in ("", "256/"):
        for name, row in catalog.finishes.items():
            key = f"shared/models/materials/{tier}finishes/{name}.tres.remap"
            target = remaps.get(key)
            if target not in entries or target in targets:
                raise ValueError(f"Missing or aliased exported finish {key}")
            targets.add(target)
            for channel in library.CHANNELS:
                if row[channel] == "-":
                    continue
                image = f"shared/models/nature/{tier}textures/{row[channel]}.png.import"
                if image not in entries:
                    raise ValueError(f"Missing {image}")
    return targets


def verify_log(logs, tier, catalog):
    """Cover every registered resource across fixtures. Reject duplicate loads within each process."""
    expected = {f"materials/{tier}finishes/{name}.tres" for name in catalog.finishes}
    expected.update(f"nature/{tier}textures/{name}" for name in catalog.maps)
    other = {p.replace("/256/", "/") if tier else p.replace("/", "/256/", 1) for p in expected}
    missing = expected.copy()
    for log in logs:
        text = log.read_text(encoding="utf-8")
        loaded = re.findall(r"Completed load for: 'res://shared/models/([^']+)'", text)
        seen = expected.intersection(loaded)
        if not seen or other.intersection(loaded) or any(loaded.count(p) != 1 for p in seen):
            raise ValueError(f"No loads, duplicates or wrong tier in {log}")
        missing -= seen
    if missing:
        raise ValueError(f"Missing loads {sorted(missing)}")
    print(f"Verified {len(expected)} paths across {len(logs)} logs")


def verify(pack, folder):
    with pack.open("rb") as stream:
        remaps = {}
        entries = index(stream, remaps)
    targets = verify_finishes(entries, remaps, library.Catalog())
    print(f"{len(targets)} distinct exported finish resources verified")
    missing = []
    total = 0
    with (folder / "files.csv").open(encoding="utf-8") as files, \
            (folder / "package.csv").open("w", newline="", encoding="utf-8") as output:
        writer = csv.writer(output)
        writer.writerow(["path", "import_bytes", "resource", "resource_bytes", "pack_md5"])
        for row in csv.DictReader(files):
            path = row["path"]
            sidecar = "shared/models/" + path + ".import"
            resources = json.loads(row["export_resources"])
            present = [dest for dest in resources if dest in entries]
            if sidecar not in entries or not present:
                missing.append(path)
                continue
            for dest in present:
                size, checksum = entries[dest]
                writer.writerow([path, entries[sidecar][0], dest, size, checksum])
                total += size
    print(f"{len(entries)} entries, {total} model and texture payload bytes, {len(missing)} missing")
    if missing:
        raise SystemExit("\n".join(missing))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("pack", type=Path)
    parser.add_argument("--audit", type=Path, default=Path(".perf/materials/audit"))
    parser.add_argument("--full-log", type=Path, action="append")
    parser.add_argument("--light-log", type=Path, action="append")
    args = parser.parse_args()
    for file, tier in ((args.full_log, ""), (args.light_log, "256/")):
        if file:
            verify_log(file, tier, library.Catalog())
    verify(args.pack, args.audit)
