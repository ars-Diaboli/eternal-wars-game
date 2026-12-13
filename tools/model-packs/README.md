# Model packs' notes

What each supplied model pack said about its models, kept when `tools/nature-models.py` takes it in (ADR-565): one folder a pack, named
as the folder of its models in the pack (the keys of `PACKS`), holding as supplied

- `grid_footprints.json` or `collision_footprints.json`: each model's outline in local X/Z metres under the pack's own names
  (`blocked_xz_m`, the suggested blocked outline; `polygon_xz_m`, a collision outline; `bounds_xz_m`, the visual bounds; `full_xz_m`,
  `canopy_xz_m`, overhangs), from which `tools/scenery-rows.py` works out a footprint;
- `visual_bounds.json` (clutter packs): each piece's extent;
- `<Pack>_index.csv`: each model's size in metres and its triangles as made;
- `README.txt`: the pack maker's notes (units, pivot, what the files hold).

The packs themselves (the models before the intake, their preview pictures) are the owner's, outside the repository
([development.md](../../docs/technical/development.md#outside-the-repository)).
