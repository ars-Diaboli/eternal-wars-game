"""Read-only validation of local Markdown references and project memory."""
from functools import lru_cache
import re
import sys
from urllib.parse import unquote

from memory import BANK, read, registry, slug


def anchors(text):
    result = set(re.findall(r'<a\s+(?:name|id)="([^"]+)"', text))
    for title in re.findall(r"^#+ (.+)$", text, re.M):
        base = slug(title)
        key = base
        suffix = 0
        while key in result:
            suffix += 1
            key = f"{base}-{suffix}"
        result.add(key)
    return result


def agent_parity(root):
    """Codex and Claude Code get the same skills and the same rules (ADR-753)."""
    errors = []
    shared, entries = ({p.parent.name: read(p) for p in (root / home / "skills").glob("*/SKILL.md")}
                       for home in (".agents", ".claude"))

    def chosen_by(text):
        return re.findall(r"^(?:name|description):.*(?:\n[ \t].*)*", "".join(text.split("---")[1:2]), re.M)

    for name in sorted(shared.keys() | entries.keys()):
        entry = f".claude/skills/{name}/SKILL.md"
        if name not in shared:
            errors.append(f"{entry}: Codex lacks this skill, keep its text in .agents/skills and link to it")
        elif name not in entries:
            errors.append(f"{entry}: missing, copy the name and description from .agents/skills and link to it")
        elif chosen_by(entries[name]) != chosen_by(shared[name]):
            errors.append(f"{entry}: the name or description differs from the skill in .agents/skills")
        elif f"/.agents/skills/{name}/SKILL.md)" not in entries[name]:
            errors.append(f"{entry}: link to the skill in .agents/skills instead of repeating it")
    codex, claude = (re.split(r"^## ", read(root / name).partition("\n## Rules\n")[2], maxsplit=1, flags=re.M)[0].strip()
                     for name in ("AGENTS.md", "CLAUDE.md"))
    if not codex or codex != claude:
        errors.append("AGENTS.md and CLAUDE.md: keep the Rules sections the same")
    return errors


def check(bank=BANK):
    root = bank.parent
    errors = []
    try:
        records, changes = registry(bank)
    except (ValueError, KeyError, OSError) as exc:
        return [str(exc)]
    errors.extend(f"{p.name}: index drift, inspect and run tools/adr.ps1 reindex" for p in changes)
    handoff = read(bank / "active-context.md")
    if len(handoff.splitlines()) > 60 or len(handoff.split()) > 600:
        print("Warning: review the handoff for completed tasks and reusable procedures", file=sys.stderr)
    questions = read(bank / "open-questions.md")
    pending, sep, done = questions.partition("## Answered")
    if not sep:
        errors.append("Missing Answered heading")
    for key in re.findall(r'<a id="([^"]+)"', pending):
        if f'id="{key}"' in done or f"**{key.upper()}**" in done:
            errors.append(f"{key} appears under both open and answered questions")
    skills = root / ".agents/skills"
    guides = list(skills.rglob("*.md"))
    errors.extend(agent_parity(root))
    catalog = [*bank.rglob("*.md"), *(root/"docs").rglob("*.md"), *guides,
               *(root/".claude/skills").rglob("*.md"), *(root/".claude/agents").glob("*.md"),
               root/"AGENTS.md", root/"CLAUDE.md", root/"README.md"]
    known = {p.parent.name for p in skills.glob("*/SKILL.md")}
    papers = root / "docs/papers"
    entries = re.findall(r"^\| \[[^]]+\]\(([^)]+)\) \| [^|]+ \| (\w+) \| (.*) \|$",
                         read(papers / "README.md"), re.M)
    if sorted(row[0] for row in entries) != sorted(p.name for p in papers.glob("*.md") if p.name != "README.md"):
        errors.append("Research directory needs one row per paper")
    for paper, status, related in entries:
        if status not in {"Active", "Historical", "Implemented", "Proposed", "Superseded"}:
            errors.append(f"{paper}: unknown status {status}")
        for n in re.findall(r"ADR-(\d+)", related):
            if n not in records:
                errors.append(f"{paper}: unknown ADR-{n}")
    template = read(root / "src/Core/EternalWars.Core.Generation/MapTemplate.cs")
    version = re.search(r"CurrentFormatVersion\s*=\s*(\d+)", template)
    if version and f"MapTemplate`, format v{version[1]})" not in read(root / "docs/design/random-maps.md"):
        errors.append("Check template format in docs/design/random-maps.md against MapTemplate.cs")
    for n, (_, _, status, _, body) in records.items():
        if "<!-- Describe the decision" in body:
            errors.append(f"ADR-{n}: unfinished decision draft")
        for successor in re.findall(r"superseded (?:in part )?by ADR-(\d+)", status, re.I):
            if successor not in records or int(successor) <= int(n):
                errors.append(f"ADR-{n}: check successor ADR-{successor}")

    @lru_cache(None)
    def targets(path):
        return anchors(read(path))

    for path in catalog:
        text = read(path)
        location = path.relative_to(root)
        if path.name == "SKILL.md" and f"name: {path.parent.name}\n" not in text:
            errors.append(f"{location}: mismatched skill name")
        if "Choose a [project skill]" in text:
            for name in re.findall(r"^\| [^|\n]+ \| \x60([\w-]+)\x60 \|$", text, re.M):
                if name not in known:
                    errors.append(f"{location}: unknown skill {name}")
        for i, line in enumerate(text.splitlines(), 1):
            where = f"{location}:{i}"
            if path.parent == bank or path.parent == bank/"decisions":
                for n in re.findall(r"\bADR-(\d+)\b", line):
                    if n not in records and "Next free number:" not in line:
                        errors.append(f"{where}: unknown ADR-{n}")
            if skills in path.parents:
                for tool in re.findall(r"\btools/[\w./-]+\.(?:py|ps1|sh|cs)\b", line):
                    if not (root/tool).is_file():
                        errors.append(f"{where}: missing tool {tool}")
            for link in re.findall(r"\]\(([^ )]+)\)", line):
                if ":" in link:
                    continue
                name, _, fragment = unquote(link).partition("#")
                dest = (path.parent/name).resolve() if name else path
                if not dest.exists() or (fragment and dest.suffix == ".md" and fragment not in targets(dest)):
                    errors.append(f"{where}: unresolved {link}")
    return errors


if __name__ == "__main__":
    problems = check()
    print("\n".join(problems) or "Documentation checks passed.")
    sys.exit(bool(problems))
