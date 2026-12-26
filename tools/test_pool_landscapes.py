"""Check all decorative water shapes against the shipped catalogue and their shared atlas."""
import csv
import unittest

import numpy as np

from landscapes import ROOT, SHARED_STONE
from pool_landscapes import Basin
from pool_materials import PALETTES


class PoolTests(unittest.TestCase):
    def test_water_and_bank_stay_in_their_cells_and_texture_strips(self):
        with (ROOT / 'src/Core/data/scenery-variants.csv').open(encoding='utf-8-sig') as source:
            pools = {row['model']: row['footprint'] for row in csv.DictReader(source)
                     if row['model'].startswith(('scenery_pond_', 'scenery_lake_', 'scenery_mire_'))}
        self.assertTrue(pools)
        for name, mask in pools.items():
            with self.subTest(model=name):
                if name in SHARED_STONE:
                    self.assertEqual(pools[SHARED_STONE[name]], mask)
                    continue
                mesh = Basin(name, mask)
                mesh.bed()
                mesh.scatter()
                self.assertIn(mesh.biome, PALETTES)
                points = np.array(mesh.points)[:, :3]
                uv = np.array(mesh.uv)
                faces = np.array(mesh.faces)
                self.assertTrue(np.all(np.isfinite(points)))
                self.assertTrue(np.all((uv > 0) & (uv < 1)))
                regions = np.digitize(uv[:, 1], [.25, .5])
                self.assertEqual(set(regions), {0, 1, 2})
                self.assertFalse(np.ptp(regions[faces], axis=1).any())
                np.testing.assert_allclose(points[regions == 2, 1], mesh.level)
                bank = points[regions == 1, 1]
                self.assertLess(bank.min(), 0)
                self.assertGreater(bank.max(), mesh.level)
                self.assertTrue(np.any(bank == mesh.level))

                centres = points[faces].mean(axis=1)
                samples = np.vstack((points, centres))[:, [0, 2]] + [.5*mesh.w, .5*mesh.h]
                x, z = np.floor(samples).astype(int).T
                occupied = np.array([list(row) for row in mesh.rows]) == 'B'
                self.assertTrue(np.all(samples >= 0))
                self.assertTrue(occupied[z, x].all())


if __name__ == '__main__':
    unittest.main()
