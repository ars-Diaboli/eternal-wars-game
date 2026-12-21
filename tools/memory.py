"""Read the project bank, render its indexes and retrieve focused context."""
import argparse
from datetime import date
from pathlib import Path
import re
import sys

ROOT = Path(__file__).resolve().parents[1]
BANK = ROOT / "memory-bank"


def read(path):
    return path.read_text(encoding="utf-8-sig")


def slug(title):
    title = re.sub(r"\[([^]]+)\]\([^)]+\)", r"\1", title)
    title = title.replace("object_<id>", "objectid")
    return re.sub(r"[^\w -]", "", title.strip().lower()).replace(" ", "-")


def sections(text, pattern):
    hits = list(re.finditer(pattern, text, re.M))
    for i, hit in enumerate(hits):
        yield hit, text[hit.start():hits[i + 1].start() if i + 1 < len(hits) else None]


def registry(bank, addition=None):
    """Category tables own concise status labels. Keep historical status prose verbatim."""
    folder = bank / "decisions"
    index = folder / "README.md"
    original = read(index)
    expected, records, sources = {}, {}, {}
    categories = {}
    for path in sorted(folder.glob("*.md")):
        text = read(path)
        if path == index or not re.search(r"^### ADR-\d+", text, re.M):
            continue
        category = path.stem
        sources[path] = text
        statuses = {}
        for number, status in re.findall(r"^\| \[(\d+)\].* \| (.+) \|$", text, re.M):
            if number in statuses:
                raise ValueError(f"{path}: duplicate table entry {number}")
            statuses[number] = status
        if addition and category == addition[0]:
            text = text.rstrip() + "\n\n" + addition[1]
        rows = {}
        for match, body in sections(text, r"^### ADR-(\d+):? (.+)$"):
            n, title = match.groups()
            if n in records or n != f"{int(n):03}":
                raise ValueError(f"{path}: duplicate or malformed ADR-{n}")
            status = statuses.pop(n, None)
            if not status:
                field = re.search(r"^\*\*Status\*\*: (.+)$", body, re.M)
                if not field:
                    raise ValueError(f"{path}: supply a status for ADR-{n}")
                status = field[1]
            anchor = "#" + slug(match[0][4:])
            rows[int(n)] = f"| [{n}]({anchor}) | {title} | {status} |"
            records[n] = (category, title, status, anchor, body)
        if statuses:
            raise ValueError(f"{path}: rows without decisions {list(statuses)}")
        covers = re.search(r"^\*\*Covers\*\*: (.+)$", text, re.M)
        if not covers:
            raise ValueError(f"{path}: missing category description")
        categories[category] = f"| [{path.name}]({path.name}) | {covers[1]} | {len(rows)} |"
        table = "\n".join(rows[i] for i in sorted(rows)) + "\n"
        expected[path], count = re.subn(r"(?m)(?<=^\|---\|---\|---\|\n)(?:^\| \[\d+\].*\n)*",
                                        lambda _: table, text, count=1)
        if not count:
            raise ValueError(f"{path}: missing decision table header")
    if not records:
        raise ValueError("No decisions found")
    lost = set(re.findall(r"^\| \[(\d+)\]", original, re.M)) - records.keys()
    if lost:
        raise ValueError(f"Refusing to drop indexed decisions {sorted(lost)}")
    ids = sorted(records, key=int)
    if list(map(int, ids)) != list(range(1, len(ids) + 1)):
        raise ValueError("Gap in decision numbers")
    rows = []
    for n in ids:
        cat, title, status, anchor, _ = records[n]
        rows.append(f"| [{n}]({cat}.md{anchor}) | {cat} | {title} | {status} |")
    order = re.findall(r"^\| \[([\w-]+)\.md\]", original, re.M)
    order = list(dict.fromkeys([c for c in order if c in categories] + sorted(categories)))
    header, separator, _ = original.partition("|---|---|---|")
    if not separator or not re.search(r"Next free number: ADR-\d+", header):
        raise ValueError("Missing index table or next number")
    header = re.sub(r"Next free number: ADR-\d+", f"Next free number: ADR-{len(ids)+1:03}", header)
    expected[index] = (header + "|---|---|---|\n" + "\n".join(categories[c] for c in order)
                       + "\n\n## All decisions\n\n| ADR | Category | Title | Status |\n|---|---|---|---|\n"
                       + "\n".join(rows) + "\n")
    sources[index] = original
    return records, {p: (sources[p], s) for p, s in expected.items() if s != sources[p]}


def update(args):
    lock = BANK / ".adr.lock"
    lock.touch(exist_ok=False)
    try:
        records, changes = registry(BANK)
        if args.action == "new":
            if changes:
                raise ValueError("Resolve index drift before allocating an ADR")
            if args.category not in {r[0] for r in records.values()}:
                raise ValueError("Unknown category")
            if not args.query.strip() or not args.status.strip() or re.search(r"[|\r\n]", args.query + args.status):
                raise ValueError("Use a single-line title and status without table delimiters")
            number = len(records) + 1
            body = (f"### ADR-{number:03}: {args.query} ({date.today()})\n\n"
                    f"**Status**: {args.status}\n\n<!-- Describe the decision, rationale and constraints. -->\n")
            _, changes = registry(BANK, (args.category, body))
            print(f"ADR-{number:03} in {args.category}.md")
        for path, (old, new) in changes.items():
            if read(path) != old:
                raise ValueError(f"Concurrent edit in {path}, review before retrying")
            path.write_text(new, encoding="utf-8", newline="\n")
            print(path.relative_to(ROOT))
    finally:
        lock.unlink()


def lookup(args):
    query = args.query.casefold()
    if args.action == "section":
        path = (ROOT / args.query).resolve()
        if not path.is_relative_to(ROOT) or path.suffix != ".md" or not args.heading:
            raise ValueError("Supply a project Markdown path and a heading")
        text = read(path)
        for h in re.finditer(r"^(#+) (.*)$", text, re.M):
            if args.heading.casefold() in (h[2].casefold(), slug(h[2])):
                print(re.split(r"^#{1," + str(len(h[1])) + r"} ", text[h.end():], maxsplit=1, flags=re.M)[0].strip())
                return
        raise ValueError("Heading not found")
    if args.action == "open-work":
        heading = ""
        for m, block in sections(read(BANK / "roadmap.md"), r"^(?:#+ |[-] \[ \])"):
            if block.startswith("#"):
                heading = block.splitlines()[0]
            elif query in (heading + block).casefold():
                print(heading, block.strip(), sep="\n")
        return
    records, _ = registry(BANK)
    if args.action == "adr":
        pending = [f"{int(query.removeprefix('adr-')):03}"]
        seen = set()
        while pending:
            n = pending.pop(0)
            if n in seen:
                continue
            seen.add(n)
            cat, title, status, anchor, body = records[n]
            print(f"memory-bank/decisions/{cat}.md{anchor} ({status})\n{body.strip()}")
            if args.follow:
                for line in [status, *body.splitlines()]:
                    if re.search("superseded (?:in part )?by", line, re.I):
                        pending.extend(re.findall(r"ADR-(\d+)", re.split("superseded (?:in part )?by", line, flags=re.I)[1].split(". ")[0], re.I))
        return
    for n in sorted(records, key=int):
        cat, title, status, _, body = records[n]
        if args.category and cat != args.category or args.status.lower() not in status.lower():
            continue
        field = cat if args.action == "topic" else body if args.body else title
        if query in field.casefold():
            print(f"{n} {cat} | {title} | {status}")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=["check","reindex","new","section","open-work","search","topic","adr"])
    parser.add_argument("query", nargs="?", default="")
    parser.add_argument("heading", nargs="?", default="")
    parser.add_argument("--category", default="")
    parser.add_argument("--status", default="")
    parser.add_argument("--body", action="store_true")
    parser.add_argument("--follow", action="store_true")
    args = parser.parse_args()
    try:
        if args.action == "check":
            from check_docs import check
            problems = check(BANK)
            print("\n".join(problems) or "Documentation checks passed.")
            sys.exit(bool(problems))
        elif args.action in ("new", "reindex"):
            update(args)
        else:
            lookup(args)
    except (OSError, ValueError, KeyError) as error:
        sys.exit(str(error))
