"""Check the shared stone recipes against the map masks and the four atlas regions."""
import csv
from pathlib import Path
import unittest

import numpy as np
from PIL import Image

from crag_materials import PALETTES
from landmarks import SHAPES
from landscapes import BIOMES, ROOT, SHARED_STONE
import drift_landscapes
import megalith_landscapes
import pillar_landscapes
import ridge_landscapes
import rift_landscapes
import ruin_landscapes


class CragTests(unittest.TestCase):
    def test_cells_and_texture_boundaries(self):
        recipes = {
            'mountain': ridge_landscapes, 'ice': pillar_landscapes, 'pillars': pillar_landscapes,
            'ruins': ruin_landscapes, 'wall': ruin_landscapes,
            'crater': drift_landscapes, 'dune': drift_landscapes, 'mound': drift_landscapes,
            'fissure': rift_landscapes,
        }
        shapes = {'scenery_wall_segment': 'B'}
        shapes.update({key: SHAPES[key][0] for key in megalith_landscapes.MODELS if key in SHAPES})
        with (ROOT / 'src/Core/data/scenery-variants.csv').open(encoding='utf-8-sig') as source:
            for row in csv.DictReader(source):
                name = row['model']
                if name not in megalith_landscapes.MODELS and not name.startswith((
                        'scenery_mountain_', 'scenery_ice_ridge_', 'scenery_pillars_', 'scenery_ruins_',
                        'scenery_crater_', 'scenery_dune_', 'scenery_mound_', 'scenery_fissure_')):
                    continue
                mesh = SHARED_STONE.get(name, name)
                self.assertEqual(shapes.setdefault(mesh, row['footprint']), row['footprint'])

        self.assertFalse(megalith_landscapes.MODELS.difference(shapes))
        for mesh, pattern in shapes.items():
            with self.subTest(mesh=mesh):
                kind = mesh.split('_')[1]
                biome = next((token for token in mesh.split('_') if token in BIOMES), 'green')
                recipe = megalith_landscapes if mesh in megalith_landscapes.MODELS else recipes[kind]
                points, faces, detail = recipe.build(
                    Path(mesh + '.glb'), pattern, biome, lambda path, points, faces, detail: (points, faces, detail))
                self.assertEqual(set(faces), {'stone'})
                tri = np.asarray(faces['stone'])
                _, uv, maps = detail
                atlas = 'drift' if recipe in (drift_landscapes, rift_landscapes) else 'crag'
                self.assertIn(maps[0].removeprefix(atlas + '_'), PALETTES)
                self.assertEqual(maps[1:], (atlas + '_normal', atlas + '_orm'))
                self.assertTrue(np.all((uv > 0) & (uv < 1)))
                self.assertFalse(np.ptp((uv[tri] >= .5).astype(int), axis=1).any())

                cells = np.array([list(row) for row in pattern.split('/')]) == 'B'
                depth, width = cells.shape
                positions = np.asarray(points)[:, [0, 2]] + [.5 * width, .5 * depth]
                # The two diagonal fissure sections end exactly at tile corners.
                samples = np.vstack((positions, positions[tri].mean(axis=1)))
                if kind == 'fissure':
                    self.assertTrue(np.all((positions >= 0) & (positions <= [width, depth])))
                    samples = positions[tri].mean(axis=1)
                    self.assertTrue(np.all(np.ptp(positions[tri], axis=1) < 1))
                    self.assertTrue(np.any((uv > .5).all(axis=1)))
                x, z = np.floor(samples).astype(int).T
                self.assertTrue(np.all((x >= 0) & (x < width) & (z >= 0) & (z < depth)))
                self.assertEqual(set(zip(z, x)), set(zip(*np.nonzero(cells))))

    def test_only_the_fissure_bed_can_glow(self):
        path = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/scenery/textures/drift_emission.png'
        with Image.open(path) as image:
            self.assertEqual(image.size, (256, 256))
            samples = np.asarray(image.convert('RGB'))
            self.assertFalse(samples[:128].any() or samples[:, :128].any())
            self.assertTrue(samples[128:, 128:].any())


if __name__ == '__main__':
    unittest.main()
