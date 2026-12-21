"""Compatibility entry point for the project documentation validator."""
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[4] / "tools"))
from check_docs import check

if __name__ == "__main__":
    errors = check()
    print("\n".join(errors) or "Documentation checks passed.")
    sys.exit(bool(errors))
