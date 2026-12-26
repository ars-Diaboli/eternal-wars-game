"""Verify the placed finishes without modifying the shipped texture tiers."""
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import numpy as np
from PIL import Image

from landmark_finishes import FINISHES, textures
from landmarks import shared_models


class LandmarkFinishesTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        scratch = TemporaryDirectory()
        cls.addClassCleanup(scratch.cleanup)
        cls.folder = Path(scratch.name)
        textures(cls.folder)

    def test_variant_coverage(self):
        names = ('boulder fault mine_portal mineral_spring ore_crib pressure_ridge '
                 'river_sedge river_stones terrace wave windfall').split()
        models = {'scenery_'+name for name in names}
        uses = [Path(paint).stem for mesh, paint, *_ in shared_models().values() if mesh in models]
        # Five placements retain their existing high-resolution crag finishes.
        self.assertEqual(len(uses), 34)
        albedos = {name for family in FINISHES.values() for name in family}
        self.assertEqual({name for name in uses if not name.startswith('crag_')}, albedos)
        auxiliary = {key+'_'+suffix for key in FINISHES for suffix in ('normal', 'orm')}
        self.assertEqual({path.stem for path in self.folder.glob('*.png')}, albedos | auxiliary)

    def test_resolution_and_channels(self):
        for family, colors in FINISHES.items():
            for name in (*colors, family+'_normal', family+'_orm'):
                with self.subTest(texture=name), Image.open(self.folder/(name+'.png')) as image:
                    self.assertEqual(image.size, (1024, 1024))
                    self.assertEqual(image.mode, 'RGB')
                    rgb = np.asarray(image, dtype='f')
                    if name.endswith('_normal'):
                        self.assertTrue(np.all(rgb[..., 2] > 127))
                        self.assertTrue(np.allclose(np.linalg.norm(rgb/127.5-1, axis=2), 1, atol=.007))
                    elif name.endswith('_orm'):
                        self.assertGreater(rgb[..., 0].std(), 1)
                        self.assertGreater(rgb[..., 1].std(), 1)
                        self.assertFalse(rgb[..., 2].any())
                    else:
                        # Detail must survive above the light tier's highest frequency.
                        light = image.resize((256, 256), Image.Resampling.LANCZOS)
                        restored = light.resize(image.size, Image.Resampling.BICUBIC)
                        self.assertGreater(np.abs(rgb-np.asarray(restored)).mean(), 1.5)
                    if family in ('wave', 'wall', 'terrace'):
                        # UVs extend past both edges of these repeating materials.
                        for rows in (rgb, rgb.transpose(1, 0, 2)):
                            seam = np.abs(rows[0]-rows[-1]).mean()
                            self.assertLess(seam, 1.5*np.abs(np.diff(rows, axis=0)).mean())

    def test_spring_water_and_sulphur(self):
        with Image.open(self.folder/'spring_fire_orm.png') as image:
            roughness = np.asarray(image)[..., 1]
            self.assertLess(roughness[705:857].mean(), roughness[:425].mean()*.55)
        with Image.open(self.folder/'spring_fire.png') as image:
            # The deposit vertices all sample v=.51. Provide a generous gutter.
            band = np.asarray(image)[491:552]
            self.assertTrue((band == band[0]).all())
            self.assertGreater(band[0, :, 0].std(), 15)

    def test_partial_regeneration(self):
        target = self.folder/'walls'
        textures(target, ('wall',))
        stems = (*FINISHES['wall'], 'wall_normal', 'wall_orm')
        self.assertEqual({p.stem for p in target.iterdir()}, set(stems))
        for key in stems:
            name = key+'.png'
            self.assertEqual((self.folder/name).read_bytes(), (target/name).read_bytes())


if __name__ == '__main__':
    unittest.main()
