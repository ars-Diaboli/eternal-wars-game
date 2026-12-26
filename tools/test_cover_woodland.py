"""Check the woodland sheets against their original UVs and vertex-light calibration."""
from collections import Counter
import unittest

import numpy as np
from PIL import Image

from cover_woodland import BIRCH, STEMS, WOODLAND, paint
from material_relief import vectors
from scenery_parts import glb, models


CLUTTER = models.parent/'clutter'


class WoodlandCoverTests(unittest.TestCase):
    def test_registered_source_uv_layout(self):
        names = Counter()
        for path in CLUTTER.glob('*.glb'):
            doc, binary = glb['read_glb'](path.read_bytes())
            images = {image.get('uri') for image in doc.get('images', [])}
            for stem in STEMS:
                if f'textures/{stem}.png' not in images:
                    continue
                names[stem] += 1
                attrs = doc['meshes'][0]['primitives'][0]['attributes']
                uv = np.asarray(vectors(doc, binary, attrs['TEXCOORD_0'], 2)[1])
                slots = set((uv > .5).astype(int) @ [1, 2])
                with self.subTest(model=path.stem):
                    self.assertIn('COLOR_0', attrs)
                    if stem == BIRCH or path.stem in ('clutter_sawn_logs', 'clutter_wood_chips'):
                        self.assertEqual(slots, {0, 2})
                    if path.stem in ('clutter_red_caps', 'clutter_chanterelles', 'clutter_honey_caps'):
                        self.assertEqual(slots, {0, 1, 2, 3})
                    if path.stem in ('clutter_creeping_ivy', 'clutter_maple_drift'):
                        self.assertEqual(slots, {1, 3})
        self.assertEqual(names, {WOODLAND: 23, BIRCH: 1})

    def test_material_placement_and_tangent_orientation(self):
        for stem in sorted(STEMS):
            albedo, normal = paint(stem)
            for image in (albedo, normal):
                self.assertEqual((image.mode, image.size), ('RGB', (512, 512)))
            with Image.open(CLUTTER/'textures'/(stem+'.png')) as source:
                old = np.asarray(source.convert('L'), float)
            colour = np.asarray(albedo, float)
            self.assertTrue((colour == colour[:, :, :1]).all())
            n = np.asarray(normal, float)/127.5-1
            self.assertTrue(np.allclose(np.linalg.norm(n, axis=2), 1, atol=.007))
            for y in (0, 256):
                for x in (0, 256):
                    with self.subTest(stem=stem, quadrant=(x, y)):
                        region = np.s_[y:y+256, x:x+256]
                        before, after = old[region], colour[region][:, :, 0]
                        self.assertAlmostEqual(before.mean(), after.mean(), delta=.5)
                        self.assertAlmostEqual(before.std(), after.std(), delta=1)
                        self.assertGreater(abs(before-after).mean(), 9)
                        dv, du = np.gradient(after)
                        for axis, gradient in enumerate((-du, dv)):
                            tilt = n[region][:, :, axis]
                            self.assertGreater(np.corrcoef(gradient.ravel(), tilt.ravel())[0, 1], .45)
            # Birch peels across the axis. Riven oak follows the length of the log.
            u, v = n[:256, :256, :2].std(axis=(0, 1))
            self.assertGreater(v if stem == BIRCH else u, 1.4*(u if stem == BIRCH else v))

    def test_birch_only_replaces_bark(self):
        for first, second in zip(paint(WOODLAND), paint(BIRCH)):
            changed = np.any(np.asarray(first) != np.asarray(second), axis=2)
            self.assertTrue(changed[:256, :256].any())
            self.assertFalse(changed[:, 256:].any())
            self.assertFalse(changed[256:].any())
        with self.assertRaises(ValueError):
            paint('unknown')


if __name__ == '__main__':
    unittest.main()
