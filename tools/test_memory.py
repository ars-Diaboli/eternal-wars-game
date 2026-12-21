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
from check_docs import check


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


if __name__ == "__main__":
    unittest.main()
