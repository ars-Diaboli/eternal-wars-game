"""Regression checks for the project documentation tools. Run with python tools/test_memory.py."""
import contextlib
import io
from pathlib import Path
import shutil
import tempfile
import unittest
from unittest.mock import patch
from types import SimpleNamespace

import memory
from check_docs import agent_parity, check


class DecisionTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.bank = self.root / "memory-bank"
        shutil.copytree(memory.BANK / "decisions", self.bank / "decisions")
        self.index = self.bank / "decisions/README.md"
        self.category = self.bank / "decisions/architecture.md"

    def update(self, action):
        args = SimpleNamespace(action=action, query="Test decision", category="architecture", status="proposed")
        with patch.object(memory, "ROOT", self.root), patch.object(memory, "BANK", self.bank):
            with contextlib.redirect_stdout(io.StringIO()):
                memory.update(args)

    def test_create_preserves_history_and_reindex_is_idempotent(self):
        original, _ = memory.registry(self.bank)
        self.update("new")
        after, changes = memory.registry(self.bank)
        self.assertFalse(changes)
        self.assertEqual(len(after), len(original) + 1)
        for key in original:
            self.assertEqual(original[key][:4], after[key][:4])
            self.assertEqual(original[key][4].strip(), after[key][4].strip())
        self.index.write_text(memory.read(self.index).replace("Next free number: ADR-", "Next free number: ADR-99"),
                              encoding="utf-8")
        self.assertIn(self.index, memory.registry(self.bank)[1])
        self.update("reindex")
        self.assertFalse(memory.registry(self.bank)[1])

    def test_duplicate_decision_blocks_reindex(self):
        before = self.index.read_bytes()
        with self.category.open("a", encoding="utf-8") as file:
            file.write("\n### ADR-001: Duplicate\n")
        with self.assertRaisesRegex(ValueError, "duplicate"):
            self.update("reindex")
        self.assertEqual(before, self.index.read_bytes())

    def test_missing_category_cannot_erase_history(self):
        self.category.rename(self.category.with_suffix(".missing"))
        with self.assertRaisesRegex(ValueError, "Refusing to drop"):
            self.update("reindex")

    def test_parallel_writer_keeps_its_lock(self):
        lock = self.bank / ".adr.lock"
        lock.touch()
        with self.assertRaises(FileExistsError):
            self.update("new")
        self.assertTrue(lock.exists())

    def test_project_links_and_metadata(self):
        self.assertEqual([], check())


class AgentParityTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)
        self.write(".agents/skills/demo/SKILL.md", "---\nname: demo\ndescription: New\n---\nBody\n")
        self.entry("New")
        self.write("AGENTS.md", "# AGENTS.md\n\n## Rules\n- One\n")
        self.write("CLAUDE.md", "# CLAUDE.md\nMore\n\n## Rules\n- One\n")

    def write(self, name, text):
        path = self.root / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def entry(self, description):
        self.write(".claude/skills/demo/SKILL.md", f"---\nname: demo\ndescription: {description}\n---\n"
                   "Read [it](../../../.agents/skills/demo/SKILL.md)\n")

    def test_matching_entry_and_rules_pass(self):
        self.assertEqual([], agent_parity(self.root))

    def test_claude_settings_and_sections_pass(self):
        self.entry("New\nallowed-tools: Read")
        self.write("CLAUDE.md", "# CLAUDE.md\n\n## Rules\n- One\n\n## Claude Code\n- Two\n")
        self.assertEqual([], agent_parity(self.root))

    def test_stale_copied_or_missing_entry_is_reported(self):
        for stale in ("Old", "New\n  and a second line"):
            self.entry(stale)
            self.assertIn("demo/SKILL.md: the name or description differs", agent_parity(self.root)[0])
        self.write(".claude/skills/demo/SKILL.md", "---\nname: demo\ndescription: New\n---\nBody\n")
        self.assertIn("demo/SKILL.md: link to", agent_parity(self.root)[0])
        (self.root / ".claude/skills/demo/SKILL.md").unlink()
        self.assertIn("demo/SKILL.md: missing", agent_parity(self.root)[0])

    def test_skill_only_claude_has_is_reported(self):
        self.write(".claude/skills/solo/SKILL.md", "---\nname: solo\ndescription: Alone\n---\nBody\n")
        self.assertIn("solo/SKILL.md: Codex lacks", agent_parity(self.root)[0])

    def test_rules_that_differ_or_are_missing_are_reported(self):
        self.write("AGENTS.md", "# AGENTS.md\n\n## Rules\n- One\n- Two\n")
        self.assertIn("Rules", agent_parity(self.root)[0])
        self.write("AGENTS.md", "# AGENTS.md\n")
        self.write("CLAUDE.md", "# CLAUDE.md\n")
        self.assertIn("Rules", agent_parity(self.root)[0])

    def test_documentation_check_includes_parity(self):
        with patch("check_docs.agent_parity", return_value=["drift"]):
            self.assertIn("drift", check())


if __name__ == "__main__":
    unittest.main()
