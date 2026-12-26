"""Verify the timber atlas against the original woodland mesh attributes."""
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import numpy as np
from PIL import Image

from scenery_parts import glb, models
from test_weathered_landmarks import array
from timber_finishes import MAPS, MODELS, apply_finish, stage


class TimberFinishTests(unittest.TestCase):
    def test_stage_preserves_packed_mesh_and_uv_regions(self):
        with TemporaryDirectory() as output:
            stage(Path(output))
            for name in sorted(MODELS):
                with self.subTest(model=name):
                    path = models/(name+'.glb')
                    original, binary = glb['read_glb'](path.read_bytes())
                    staged, blob = glb['read_glb']((Path(output)/path.name).read_bytes())
                    self.assertEqual(blob, binary)
                    for key in ('nodes', 'meshes', 'bufferViews', 'accessors'):
                        self.assertEqual(staged[key], original[key])
                    self.assertEqual([m['uri'] for m in staged['images']], [f'textures/{m}.png' for m in MAPS])
                    surface, = staged['materials']
                    self.assertEqual(surface['normalTexture']['index'], 1)
                    self.assertEqual(surface['occlusionTexture']['index'], 2)
                    self.assertEqual(surface['pbrMetallicRoughness']['metallicRoughnessTexture']['index'], 2)
                    apply_finish(original)
                    self.assertEqual(original, staged)

                    part, = staged['meshes'][0]['primitives']
                    uv = array(staged, blob, part['attributes']['TEXCOORD_0'])
                    faces = array(staged, blob, part['indices']).reshape(-1, 3)
                    cells = np.floor(2*uv).astype(int) @ [1, 2]
                    if name == 'obstacle_leaf_fence':
                        self.assertEqual(set(cells), {0, 1, 2, 3})
                        self.assertFalse(np.ptp(cells[faces], axis=1).any())
                    else:
                        # Some loose chips interpolate between bark and end grain.
                        self.assertEqual(set(cells), {0, 2})

            for key in MAPS:
                with self.subTest(map=key), Image.open(Path(output)/'textures'/(key+'.png')) as im:
                    self.assertEqual(im.size, (1024, 1024))
                    rgb = np.asarray(im, float)
                    if key.endswith('_normal'):
                        lengths = np.linalg.norm(rgb/127.5-1, axis=2)
                        self.assertTrue(np.allclose(lengths, 1, atol=.007))
                    elif key.endswith('_orm'):
                        self.assertFalse(rgb[:, :, 2].any())
                        self.assertGreater(rgb[:, :, 1].std(), 10)


if __name__ == '__main__':
    unittest.main()
