"""Meadow surface shared by the low vegetation packs.

Grass and leaves sit above petals and stems. The source meshes already
carry the colour of each plant, flower and fruit. Keep these masks neutral.
"""
import numpy as np
from PIL import Image


_SIZE = 256  # texels per quadrant
# Linear means of the four original clutter_bearberry_meadow_albedo slots.
_LIGHT = (.724364, .690294, .744440, .843941)


def _calibrate(value, target):
    """Keep the average light reflected under the existing vertex paint."""
    low, high = 120., 300.
    for _ in range(18):
        middle = (low + high) / 2
        rgb = np.clip(value + middle, 0, 255)
        if np.mean(((rgb/255 + .055) / 1.055)**2.4) < target:
            low = middle
        else:
            high = middle
    return rgb.round().astype("u1")


def _veinlets(x, y, rng):
    """A network of fine linked veins between the large secondary ribs."""
    i, j = np.floor(x).astype(int), np.floor(y).astype(int)
    offsets = rng.uniform(.06, .94, (29, 29, 2))
    first = second = np.full_like(x, 10)
    for a in range(-1, 2):
        for b in range(-1, 2):
            sites = offsets[(i+a) % 29, (j+b) % 29]
            distance = (x-i-a-sites[..., 0])**2 + (y-j-b-sites[..., 1])**2
            second = np.minimum(second, np.maximum(first, distance))
            first = np.minimum(first, distance)
    return np.exp(-13*(np.sqrt(second)-np.sqrt(first)))


def _leaf(u, v, noise, rng):
    # U spans the width. V grows from stalk to tip in the ordinary leaves.
    # The lily pads, duckweed and sundew centre their circular fans at (0, .5).
    # Let the lateral ribs spread wide through the middle for both layouts.
    x = u - .013*np.sin(8*v) - .005*noise(4, 9)
    r = np.abs(x)
    stem = np.exp(-(x/(.037-.023*v))**2)
    fold = np.exp(-(x/.105)**2)
    warp = .004*noise(9, 8) + .0013*noise(42, 33)
    ribs = np.zeros_like(u)
    roll = np.zeros_like(u)
    for i, root in enumerate((-.07, .065, .218, .37, .499, .625, .754, .862)):
        base = root + np.where(x < 0, .018, -.016)*np.cos(2.23*i)
        arc = (.36 - .14*base)*r - (.14 - .043*base)*r**2
        drift = .015*np.sin(r*7 + i*2.7)*r + warp
        d = v - base - arc - drift
        taper = 1 - .63*r
        ribs += np.exp(-(d/(.004+.005*taper))**2)*taper
        roll += np.exp(-(d/.041)**2)
        # A finer fork joins each curved rib part-way out along the blade.
        branch = r - .34 - .095*np.sin(4*i)
        ribs += .43*np.exp(-((d-.22*branch)/.005)**2)*np.clip(12*branch, 0, 1)*taper
    lattice = _veinlets(12*x + .45*noise(9, 8), 23*(v+warp) - 4*r, rng)
    bloom = noise(10, 9) + .50*noise(35, 29)
    spots = np.clip(-1.85 - noise(43, 42) - .24*bloom, 0, 1)*(.35+.65*r)
    margin = np.exp(-((1-r)/.074)**2)
    pale = .70*stem + .24*fold + .83*ribs
    tone = (64*pale - 29*roll + 13*lattice + 10*bloom + 5*noise(143, 125)
            - 61*spots - 8*margin - 9*r)
    relief = (1.48*stem + 1.28*fold + 1.19*ribs - .9*roll + .25*lattice
              + .34*bloom - .23*spots - .76*margin - 6.5*r**2)
    return tone, relief


def paint():
    """Return a native 512 px sRGB tint mask and a linear tangent-space normal map."""
    rng = np.random.default_rng(11623)

    def noise(w, h):
        grid = rng.standard_normal((h, w), dtype=np.float32)
        image = Image.fromarray(grid).resize((_SIZE, _SIZE), Image.Resampling.BICUBIC)
        return np.asarray(image)

    # The outer vertices are inset .02 in the full atlas. Extend each
    # chart into its own gutter before packing to keep mip edges clean.
    axis = np.clip(((np.arange(_SIZE)+.5)/_SIZE-.04)/.92, 0, 1)
    u, v = np.meshgrid(axis*2-1, axis)
    leaf, relief = _leaf(u, v, noise, rng)
    # Parallel grass fibres with alternating creases on the rolled blade.
    x = u + .018*np.sin(4*v) + .004*noise(5, 6)
    rib = np.exp(-(x/.094)**2)
    strands = noise(54, 4) + .56*noise(162, 8)
    blade = (18*rib + 12*np.cos(17*x) + 11*strands + 8*noise(13, 6)
             + 5*noise(114, 75) + 20*u**6)
    # Petals widen away from their throat. Separate the radial folds as
    # they open, avoiding a single hard line down the middle of a flower.
    phase = (u/(1+.43*v) + .014*noise(7, 5))*18
    flutes = np.cos(phase) + .54*np.sin(phase*2.23)
    petal = 15*flutes + 8*noise(57, 8) + 8*noise(11, 7) + 5*noise(180, 122) + 11*u**4 - 4*v
    # Berries, anthers and stalks can collapse into a line in UV space.
    # Leave that quarter flat and vary its surface through colour alone.
    solid = 5*noise(30, 8) + 5*noise(98, 91) + 5*noise(227, 231) + 7*u**2
    albedo = []
    normals = []
    for index, (tone, height) in enumerate(((blade, .46*rib + .12*strands), (leaf, relief),
                                           (petal, .33*flutes), (solid, np.zeros_like(v)))):
        albedo.append(_calibrate(tone, _LIGHT[index]))
        # Differentiate inside each quadrant. PNG rows advance downwards,
        # whereas tangent-space green points up the image.
        dy, dx = np.gradient(height)
        normal = np.stack((-dx, dy, np.ones_like(dx)), axis=2)
        normal /= np.linalg.norm(normal, axis=-1, keepdims=True)
        normals.append(np.rint(127.5*(1+normal)).astype("u1"))

    def atlas(tiles):
        return Image.fromarray(np.vstack((np.hstack(tiles[:2]), np.hstack(tiles[2:]))))

    return atlas(albedo).convert("RGB"), atlas(normals)
