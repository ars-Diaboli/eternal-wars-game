"""Check all decorative water shapes against the shipped catalogue and their shared atlas."""
import csv
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import numpy as np
from PIL import Image

from landscapes import ROOT, SHARED_STONE
from pool_landscapes import Basin
from pool_materials import PALETTES, materials
from scenery_parts import glb


class PoolTests(unittest.TestCase):
    def test_bank_and_water_maps(self):
        scenery = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/scenery'
        with TemporaryDirectory() as output:
            folder = Path(output)
            materials(folder)
            self.assertEqual(len(list(folder.glob('*.png'))), len(PALETTES) + 4)
            for path in folder.glob('*.png'):
                with self.subTest(map=path.name), Image.open(path) as made, \
                        Image.open(scenery/'textures'/path.name) as full, \
                        Image.open(scenery/'256/textures'/path.name) as light:
                    self.assertEqual(full.size, (1024, 1024))
                    self.assertEqual(light.size, (256, 256))
                    self.assertTrue(made.tobytes() == full.tobytes())
                    pixels = np.asarray(full)
                    for y in (0, 256, 512):
                        self.assertTrue((pixels[y:y+16] == pixels[y+16]).all())
                    if path.stem.startswith('pool_ice_'):
                        with Image.open(folder/path.name.replace('ice_', '')) as open_water:
                            water = np.asarray(open_water)
                            np.testing.assert_array_equal(pixels[:512], water[:512])
                            self.assertFalse(np.array_equal(pixels[512:], water[512:]))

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
                path = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/scenery' / (name + '.glb')
                self.assertIn('nature_tiers.gd', Path(str(path) + '.import').read_text())
                doc, _ = glb['read_glb'](path.read_bytes())
                finish = 'pool_ice' if mesh.biome == 'cold' else 'pool'
                self.assertEqual([x['uri'] for x in doc['images']], [
                    f'textures/lake_{mesh.biome}.png', f'textures/{finish}_normal.png', f'textures/{finish}_orm.png'])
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
