"""Shared forest floor and floodplain finishes. Linear detail is baked from local terrain and bark."""
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

from habitats import unit
from landscapes import ROOT

ASSETS = ROOT / 'src/Godot/EternalWars.Godot.Assets'
NATURE = ASSETS / 'models/nature/textures'


def image(path, mode):
    with Image.open(path) as src:
        return np.array(src.convert(mode).resize((512, 512), Image.Resampling.LANCZOS), float)


def fern(rng):
    """Underside of an arching frond. Leave individual leaflets separated at 256 px."""
    sheet = Image.new('RGBA', (1024, 1024), (86, 107, 47, 0))
    brush = ImageDraw.Draw(sheet)
    u = rng.uniform
    for j in range(19):
        t = j/19
        x, y = 538-50*np.sin(4*t), 916-860*t
        for sign in (-1, 1):
            reach = (1-t)**.65 * (285+187*np.sin(t*5)) * u(.84, 1.16)
            d = reach*u(.19, .46)
            bend = u(-48, 36)
            def point(a, width):
                return x+sign*reach*a, y-d*a+bend*a*(1-a)*4+width
            col = np.array([146, 162, 85])*u(.72, 1.1)
            for side in (-1, 1):
                edge = [point(i/26, side*(12+i%2*9)*max(0, np.sin(np.pi*i/26))**.5) for i in range(27)]
                brush.polygon(edge+[point(i/26, 0) for i in range(26, -1, -1)],
                              fill=tuple((col*(1+.16*side)).astype(int)))
            brush.line([point(i/20, 0) for i in range(21)], (179, 173, 95), 4)
    brush.line([(538-50*np.sin(4*t), 916-860*t) for t in np.linspace(-.12, 1.04, 100)], (153, 138, 72), 12)
    return np.asarray(sheet.resize((512, 512), Image.Resampling.LANCZOS), float)


def textures(folder):
    folder = Path(folder)
    folder.mkdir(exist_ok=True, parents=True)
    rng = np.random.default_rng(51570)
    terrain = ASSETS/'textures/terrain'

    def grain(path):
        field = image(path, 'L')
        return (field-field.mean())/max(field.std(), 1)

    def save(name, parts):
        atlas = np.vstack([np.hstack(parts[:2]), np.hstack(parts[2:])])
        Image.fromarray(atlas.clip(0, 255).astype('u1')).save(folder/(name+'.png'))

    soil = grain(terrain/'forest_floor.png')
    stone = grain(terrain/'cliff.png')*.74 + grain(terrain/'rock.png')*.48
    bark = grain(NATURE/'tree_black_spruce_bark_albedo.png')
    pale = grain(NATURE/'tree_silver_birch_bark_albedo.png')
    # A circular cap occupies the upper side of its UV disc. Radial gills
    # appear below the rolled rim, with cracks and tufts of veil above.
    y, x = np.indices(soil.shape)/256-1
    radius = np.hypot(x, y)
    angle = np.arctan2(y, x)
    scars = np.sin(angle*83+np.sin(angle*9)*2+soil*.21+radius*2.7)
    pits = np.asarray(Image.fromarray(rng.normal(size=(64, 64)).astype('f')).resize((512, 512)))
    veil = .49*soil+.55*pits+np.maximum(0, pits-1.42)*2
    for family in ('copse', 'agaric', 'estuary'):
        wet = family == 'estuary'
        cap = family == 'agaric'
        layers = [stone, soil*.8+stone*.32, bark, veil if cap else pale]
        albedo, bump, orm = [], [], []
        for slot, field in enumerate(layers):
            field = field+rng.normal(0, .08, field.shape)
            tone = [208, 192, 196, 220][slot]+[31, 43, 46, 37][slot]*field
            base = np.stack((tone, tone, tone*.98), axis=2)
            roughness = 209+17*field
            if slot == 1:
                base[:, :, 1] += 9*np.sin(x*11+y*13+field)
                base[:, :, 2] *= .88
            if wet:
                # The bottom strip maps to the exposed tideline on rocks and supports.
                damp = np.clip(1.7*y+.18*soil+.06, 0, 1)
                base *= 1.10-.28*damp[:, :, None]
                roughness -= 103*damp
            if cap and slot == 0:
                field = scars+.17*soil
                base[:] = (211+field*34)[:, :, None]
            if cap and slot == 3:
                base += np.maximum(0, pits-1.25)[:, :, None]*48
                base *= (.79+.28*np.sin(radius*3.4+.11*soil))[:, :, None]
                roughness -= 38
            dy, dx = np.gradient(field*[.25, .34, .41, .26][slot])
            albedo.append(base)
            bump.append(127.5*(1+unit(np.stack((-dx, dy, np.ones_like(dx)), axis=2))))
            orm.append(np.stack((246+field*14, roughness, np.zeros_like(field)), axis=2))
        for kind, maps in [('albedo', albedo), ('normal', bump), ('orm', orm)]:
            save(f'{family}_{kind}', maps)

    def bough(species, tint):
        pixels = image(NATURE/f'tree_{species}_leaves_albedo.png', 'RGBA')
        colour = pixels[:, :, :3]
        colour += np.asarray(tint)-colour[pixels[:, :, 3] > 100].mean(axis=0)
        return pixels

    # Species tints, canopy occlusion and cast shadows compound on the needle fans.
    # Keep sunlit tips distinct against the forest floor at travel distance.
    save('copse_sprays_albedo', [bough('mountain_birch', (173, 178, 126)), fern(rng),
                                  bough('bristlecone_pine', (193, 201, 168)),
                                  bough('white_willow', (138, 155, 101))])
