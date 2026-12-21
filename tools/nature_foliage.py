"""Canonical obstacle maps. Tree and obstacle cutouts use different alpha thresholds."""
import json
from pathlib import Path

MODELS = Path(__file__).resolve().parents[1] / "src/Godot/EternalWars.Godot.Assets/models"
# Original pack filename -> [full image, light image]. Only obstacles use these remaps.
ALIASES = json.loads((MODELS / "nature_foliage.json").read_text(encoding="utf-8"))
LIGHT = {full: light for full, light in ALIASES.values()}


def light_name(model, filename):
    return LIGHT.get(filename, filename) if model.startswith("obstacle_") else filename


def full_name(filename):
    return ALIASES[filename][0] if filename in ALIASES else filename
