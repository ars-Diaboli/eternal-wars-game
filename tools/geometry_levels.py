"""Choose useful switch points across all surfaces of a static model (ADR-752)."""


def retained_levels(full, middle, far):
    """Return the source band for each display band. Never move a cut closer."""
    if not full >= middle >= far > 0:
        raise ValueError(f"Invalid triangle counts: {full}, {middle}, {far}")

    def worthwhile(before, after):
        saving = before - after
        return saving >= 64 or saving * 20 >= before

    mid = 1 if worthwhile(full, middle) else 0
    last = 2 if worthwhile(middle if mid else full, far) else mid
    return 0, mid, last


def select_cuts(surfaces, cuts, totals):
    bands = retained_levels(*totals)
    if bands == (0, 1, 2):
        return cuts, totals
    selected = []
    for surface, levels in zip(surfaces, cuts, strict=True):
        source = surface["indices"]
        # A full-size placeholder tells geometry-index.gd to emit only the far edge.
        if bands[1] == 0:
            selected.append([source, levels[-1]] if bands[2] and levels else [])
        else:
            selected.append(levels[:1] if levels and levels[0] != source else [])
    return selected, [totals[band] for band in bands]
