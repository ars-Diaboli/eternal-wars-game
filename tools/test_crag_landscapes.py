"""Check the shared stone recipes against the map masks and the four atlas regions."""
import csv
from pathlib import Path
import unittest

import numpy as np

from crag_materials import PALETTES
from landscapes import BIOMES, ROOT, SHARED_STONE
import pillar_landscapes
import ridge_landscapes
import ruin_landscapes


class CragTests(unittest.TestCase):
    def test_cells_and_texture_boundaries(self):
        recipes = {
            'mountain': ridge_landscapes, 'ice': pillar_landscapes, 'pillars': pillar_landscapes,
            'ruins': ruin_landscapes, 'wall': ruin_landscapes,
        }
        shapes = {'scenery_wall_segment': 'B'}
        with (ROOT / 'src/Core/data/scenery-variants.csv').open(encoding='utf-8-sig') as source:
            for row in csv.DictReader(source):
                name = row['model']
                if not name.startswith(('scenery_mountain_', 'scenery_ice_ridge_', 'scenery_pillars_', 'scenery_ruins_')):
                    continue
                mesh = SHARED_STONE.get(name, name)
                self.assertEqual(shapes.setdefault(mesh, row['footprint']), row['footprint'])

        for mesh, pattern in shapes.items():
            with self.subTest(mesh=mesh):
                kind = mesh.split('_')[1]
                biome = next((token for token in mesh.split('_') if token in BIOMES), 'green')
                points, faces, detail = recipes[kind].build(
                    Path(mesh + '.glb'), pattern, biome, lambda path, points, faces, detail: (points, faces, detail))
                self.assertEqual(set(faces), {'stone'})
                tri = np.asarray(faces['stone'])
                _, uv, maps = detail
                self.assertIn(maps[0].removeprefix('crag_'), PALETTES)
                self.assertEqual(maps[1:], ('crag_normal', 'crag_orm'))
                self.assertTrue(np.all((uv > 0) & (uv < 1)))
                self.assertFalse(np.ptp((uv[tri] >= .5).astype(int), axis=1).any())

                cells = np.array([list(row) for row in pattern.split('/')]) == 'B'
                depth, width = cells.shape
                positions = np.asarray(points)[:, [0, 2]] + [.5 * width, .5 * depth]
                x, z = np.floor(np.vstack((positions, positions[tri].mean(axis=1)))).astype(int).T
                self.assertTrue(np.all((x >= 0) & (x < width) & (z >= 0) & (z < depth)))
                self.assertEqual(set(zip(z, x)), set(zip(*np.nonzero(cells))))


if __name__ == '__main__':
    unittest.main()
