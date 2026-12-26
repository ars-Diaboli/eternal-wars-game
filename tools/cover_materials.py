"""Shared 256 px surfaces for the original, untextured ground-scatter.py pieces.

All grain comes from the game's own texture library. The source colours supply the
biome palette, so a single fracture pattern can serve dark coal and pale flint.
"""
from io import BytesIO
from math import tau

import numpy as np
from PIL import Image


# Material, roughness, original scatter IDs. Each material costs one opaque albedo.
SURFACES = {
    "driftwood": (.83, "beach_driftwood wasteland_charred"),
    "shell": (.56, "beach_shells sand_shells"),
    "snow": (.88, "ice_snow-dust snow_crust"),
    "frost": (.42, "ice_hoarfrost ice_shards wasteland_salt"),
    "scoria": (.91, "cursed-lands_ash lava_cinders lava_slag"),
    "flint": (.38, "anthracite field_flint lava_obsidian split_coal"),
    "stone": (.81, "bones chalk_chips highlands_slab pebbles rocky-ground_grit rough_gravel rough_stones"),
    "loam": (.96, "dirt_clods dirt_molehill pit_spoil subterranean_silt"),
    "lichen": (.75, "beach_shingle moss_cobbles shallow-water_stone"),
}
PIECES = {"clutter_" + item: key for key, (_, names) in SURFACES.items() for item in names.split()}


def filename(key):
    return f"cover_{key}_albedo.png"


def uri(key):
    return "clutter/textures/" + filename(key)


def textures(models):
    """Make albedo masks from stone fractures, wood grain and terrain microrelief."""
    terrain = models.parent / "textures/terrain"
    nature = models / "nature/textures"

    def grain(path):
        with Image.open(path) as image:
            data = np.asarray(image.convert("L").resize((256, 256), Image.Resampling.LANCZOS), float)
        return np.clip((data - data.mean()) / max(data.std(), 1), -3, 3)

    def paint(value, stain, colour):
        rgb = value[..., None] + stain[..., None] * np.array(colour)
        out = BytesIO()
        Image.fromarray(np.clip(rgb, 0, 255).round().astype("u1")).save(out, format="PNG")
        return out.getvalue()

    rock = grain(nature / "obstacle_basalt_fall_rock_albedo.png")
    chalk = grain(nature / "obstacle_chalk_scree_rock_albedo.png")
    sand = grain(terrain / "beach.png")
    ice = grain(terrain / "ice.png")
    snow = grain(terrain / "snow.png")
    mud = grain(terrain / "dirt.png")
    lava = grain(terrain / "lava.png")
    bark = grain(models / "objects/textures/object_wood.png")
    lichen = grain(terrain / "rock.png")
    v, u = np.indices((256, 256)) / 256

    # Salt-bleached bands follow the branch. Slender splits open along the fibres.
    cracks = np.maximum(0, -bark - .95)
    yield "driftwood", paint(203 + 28*bark + 8*sand - 35*cracks, bark, (-4, 1, 8))

    # Each scallop maps the hinge-to-lip distance to v and fan angle to u.
    # Fine striae ride on the broad ribs, with rusty accretions at growth stops.
    rib = tau * (11*u + .045*np.sin(7*v) + .008*mud)
    band = tau * (9*v + .08*np.sin(18*u) + .017*sand)
    rust = np.maximum(0, -np.cos(band) - .55) * (1 + np.sin(12*u + 3*v))
    shell = 198 + 21*v + 19*np.cos(rib) + 10*np.cos(3*rib) + 8*np.cos(4*band) + 7*sand - 41*rust
    yield "shell", paint(shell, rust, (15, -12, -32))

    # Cool hollows under scoured snow. Fissures, trapped air and crumbly rims in ice and brine.
    melt = np.maximum(0, -.52*snow - .50*chalk - .25)
    yield "snow", paint(217 + 12*snow + 6*sand + 9*chalk - 22*melt, melt, (-25, -5, 9))
    fissure = np.maximum(0, -chalk - 1)
    yield "frost", paint(209 + 21*ice + 5*sand - 44*fissure, ice, (8, 2, -4))

    pores = np.maximum(0, -.75*mud - .55*sand - .4)
    yield "scoria", paint(198 + 33*lava + 19*rock - 56*pores, lava, (12, -1, -7))
    yield "flint", paint(195 + 28*rock + 21*chalk + 9*sand, chalk, (-6, -1, 5))
    yield "stone", paint(208 + 24*chalk + 10*sand, rock, (8, 2, -8))
    yield "loam", paint(201 + 20*mud + 9*sand + 21*rock, mud, (9, 1, -10))
    growth = np.clip(.65*lichen + .25*mud + .12, 0, 1)
    yield "lichen", paint(210 + 19*rock + 9*sand, growth, (-40, -8, -91))


def components(pos, links):
    """Label disconnected stones, shells or branches by welded position."""
    labels = np.arange(len(pos))
    while True:
        previous = labels.copy()
        np.minimum.at(labels, links, labels[links].min(1)[:, None])
        labels = labels[labels]
        if np.array_equal(previous, labels):
            return np.unique(labels[links[:, 0]], return_inverse=True, return_counts=True)[1:]


def _project(points, faces):
    """Box projection, keeping vertical facets sharp on the taller crystals."""
    triangles = points[faces]
    cross = np.cross(triangles[:, 1] - triangles[:, 0], triangles[:, 2] - triangles[:, 0])
    axes = np.array([[2, 1], [0, 2], [0, 1]])[np.abs(cross).argmax(1)]
    extent = np.ptp(points, axis=0).max()
    centred = points - (points.max(0) + points.min(0)) * .5
    uv = np.empty((len(points), 2))
    uv[faces] = .5 + .96 / extent * np.take_along_axis(centred[faces], axes[:, None, :], axis=2)
    return uv


def _grain_uv(key, points, faces):
    if len(np.unique(faces)) != faces.size:
        raise ValueError(f"{key} requires independent triangle corners from ground-scatter.py")
    uv = _project(points, faces)
    if key not in ("shell", "driftwood"):
        return uv

    # Work in the space of each branch or shell. Leave loose chips on the rock projection.
    pos, weld = np.unique(points, axis=0, return_inverse=True)
    groups, counts = components(pos, weld[faces])
    for group in np.flatnonzero(counts > 40):
        part = faces[groups == group].ravel()
        local = points[part] - points[part].mean(0)
        if key == "driftwood":
            # Principal length axis, then project a cross-grain coordinate on each side.
            axis = np.linalg.eigh(local.T @ local)[1][:, -1]
            axis *= np.sign(axis[np.abs(axis).argmax()])
            side = np.cross(axis, np.eye(3)[np.abs(axis).argmin()])
            side /= np.linalg.norm(side)
            along = local @ np.column_stack((axis, side, np.cross(axis, side)))
            uv[part] = _project(along, np.arange(len(part)).reshape(-1, 3))
        else:
            # The broadest axis spans the fluted lip. Find the narrow end from its width.
            plane = local[:, [0, 2]]
            axis = np.linalg.eigh(plane.T @ plane)[1][:, 0]
            radius, width = plane @ axis, plane @ [-axis[1], axis[0]]
            if np.dot(radius, width**2) < 0:
                radius, width = -radius, -width
            radius = radius - radius.min() + .08*np.ptp(radius)
            r = np.hypot(radius, width)
            uv[part] = np.column_stack((.5 + np.arctan2(width, radius) / 2.5, .96*r / r.max()))
    return uv


def finish(name, points, normals, colours, faces):
    """Restore midtones after texture multiplication and seat lower surfaces in the ground."""
    key = PIECES[name]
    height = points[:, 1] / points[:, 1].max()
    contact = np.clip(1 - 4*height, 0, 1)[:, None]
    tint = colours * (1.22 if key in ("snow", "shell", "frost") else 1.55)
    tint *= 1 - .28*contact
    if key in ("snow", "frost"):
        # Shadowed rims catch a cool tint below the sunlit surface.
        tint *= 1 - (1 - np.maximum(0, normals[:, 1:2])) * np.array([.26, .12, .02])
    return np.minimum(tint, 1), _grain_uv(key, points, faces).round(6), uri(key)
