"""Seven independently filtered material maps in one linear 2K sheet."""
from functools import lru_cache

import numpy as np
from PIL import Image

from arcane_finish import mineral, serpent, vapour
from metal_finish import mail, metal
from organic_finish import feather, hair, skin
from textile_finish import fabric, leather, wood


@lru_cache(maxsize=2)
def grid(side):
    y, x = (np.indices((side, side), dtype=np.float32) + .5) / side
    return x, y


class Tile:
    """Frequency bands of the original painting plus reproducible tool marks."""

    def __init__(self, slot, sample, side, index):
        self.slot = slot
        self.side = side
        self.x, self.y = grid(side)
        self.rng = np.random.default_rng([8549, slot, index])
        wash = self.enlarge(sample.resize((9, 9)))
        self.pigment = self.band(wash, .08)
        self.brush = self.band(self.enlarge(sample) - wash, .04)

    @staticmethod
    def band(data, contrast):
        return (data - data.mean()) * (contrast / max(4., float(data.std())))

    def enlarge(self, field):
        im = Image.fromarray(np.asarray(field, dtype=np.float32))
        return np.asarray(im.resize((self.side, self.side), Image.Resampling.BICUBIC))

    def noise(self, rows, cols=None):
        return self.enlarge(self.rng.standard_normal((rows, cols or rows), dtype=np.float32))


def court_tiles(slot):
    # Feathers replace timber on winged units. Neither ice caster wears plate.
    wing = {10: 10, 11: 43, 16: 53, 17: 54}
    face = {0: 36, 2: 36, 3: 36, 4: 37, 5: 37, 6: 36, 16: 38, 17: 39}
    primary = {22: mineral, 23: mineral, 30: vapour, 31: vapour, 32: serpent, 33: serpent}
    steel = 47 if slot < 14 else 50 if slot < 18 else 48
    return [
        (primary.get(slot, fabric), slot),
        (mineral, slot) if slot in (26, 27) else (metal, steel),
        (skin, face.get(slot, 52)),
        (hair, slot if slot in (10, 11, 18, 20) else 46),
        (leather, 41 if slot < 18 else 45),
        (feather, wing[slot]) if slot in wing else (wood, 42),
        (mail, 40),
    ]


def roster_tiles(slot):
    from arcane_finish import elemental
    from relic_finish import bark, bone, chitin
    from reptile_finish import membrane, scales

    # Primary body surface. Keep woven clothes independent of the scales on
    # the marsh figures and of the light under the two Conflux casters' robes.
    primary = fabric
    if slot in (70, 71):
        primary = bark
    elif 74 <= slot < 88 or slot in (134, 135, 212):
        primary = elemental
    elif slot in (144, 145, 180, 181, 210, 211):
        primary = chitin
    elif (slot in (92, 93, 203, 204) or 106 <= slot < 115 or 174 <= slot < 192):
        primary = scales
    elif slot in (154, 155, 199):
        primary = bone
    elif slot in (196, 197):
        primary = vapour

    secondary = skin
    if slot in (84, 85) or 174 <= slot < 192:
        secondary = fabric
    elif slot in (138, 139, 150, 151, 152, 153):
        secondary = bone
    elif slot in (70, 71):
        secondary = wood

    plumage = {66, 67, 72, 73, 158, 159, 168, 169, 174, 178, 179, 184, 185, 186, 187}
    web = {56, 57, 100, 101, 108, 110, 111, 112, 113, 114, 120, 121, 128, 129,
           136, 137, 154, 155, 181, 188, 189, 190, 191, 199}
    wing_sample = {56: 115, 57: 116, 100: 117, 101: 117, 110: 118, 181: 222}
    vane_sample = {168: 218, 169: 218, 184: 220, 185: 220}
    if 120 <= slot < 138:
        wing_sample[slot] = 214
    elif 188 <= slot <= 191:
        wing_sample[slot] = 221
    if slot in (200, 201):
        small = mail, 40
    elif slot in plumage:
        small = feather, vane_sample.get(slot, slot)
    elif slot in (124, 125, 128, 129, 132, 133, 134, 135, 144, 145, 210, 211):
        small = chitin, slot
    else:
        small = bone, slot
    return [
        (primary, slot),
        (metal, 216 if 138 <= slot < 156 else 50 if slot == 213 else 48),
        (secondary, 215 if slot in (140, 141) else slot),
        (hair, 219 if slot in (172, 173) else slot),
        (leather, 217 if slot >= 120 else 45),
        (membrane, wing_sample.get(slot, slot)) if slot in web else (wood, 42),
        small,
    ]


# Pixel origins and extents correspond to portrait_finish.gdshaderinc.
REGIONS = ((0, 0, 1024), (1024, 0, 1024), (0, 1024, 1024), (1024, 1024, 512),
           (1536, 1024, 512), (1024, 1536, 512), (1536, 1536, 512))


def portrait_sheet(slot, crop):
    tiles = court_tiles(slot) if slot < 36 else roster_tiles(slot)
    image = Image.new('RGB', (2048, 2048))
    for i, ((x, y, side), (bake, source)) in enumerate(zip(REGIONS, tiles, strict=True)):
        channels = np.stack(bake(Tile(slot, crop(source), side, i)), axis=2)
        if channels.shape != (side, side, 3) or not np.isfinite(channels).all():
            raise ValueError(f'Invalid {bake.__name__} map for slot {slot}')
        data = np.clip(np.rint(channels*64)+32, 1, 63).astype('uint8')*4
        image.paste(Image.fromarray(data), (x, y))
    return image
