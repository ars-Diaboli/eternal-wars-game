"""Fitted tree, shrub and snag checks on the actual shipping meshes."""
from collections import Counter
import unittest

import numpy as np

import material_library as library
from grove_models import dispersed
from obstacle_fit import GROVE
from scenery_parts import glb
from test_weathered_landmarks import array


NATURE = library.REPO / 'src/Godot/EternalWars.Godot.Assets/models/nature'


class GroveTests(unittest.TestCase):
    def test_sizes_and_connected_surfaces(self):
        self.assertEqual(Counter(row['family'] for row in GROVE.values()),
                         {'trees': 53, 'shrubs': 12, 'snags': 17})
        for name, spec in GROVE.items():
            with self.subTest(model=name):
                doc, data = glb['read_glb']((NATURE / (name + '.glb')).read_bytes())
                surfaces = doc['meshes'][0]['primitives']
                self.assertEqual(len(surfaces), 1 if spec['family'] == 'snags' else 2)
                samples, count = [], 0
                for part in surfaces:
                    attributes = part['attributes']
                    points = array(doc, data, attributes['POSITION'])
                    normals = array(doc, data, attributes['NORMAL'])
                    faces = array(doc, data, part['indices']).reshape(-1, 3)
                    self.assertTrue(np.all(np.isfinite(points)))
                    np.testing.assert_array_equal(np.unique(faces), np.arange(len(points)))
                    self.assertEqual(normals.shape, points.shape)
                    np.testing.assert_allclose(np.linalg.norm(normals, axis=1), 1, atol=.001)
                    samples.append(points)
                    count += len(faces)
                self.assertLessEqual(count, int(spec['intake']))
                points = np.vstack(samples)*float(spec['scale'])
                fitted = np.r_[np.ptp(points, axis=0), points[:, 1].min()]
                expected = [float(spec[k]) for k in ('width', 'height', 'depth', 'bottom')]
                np.testing.assert_allclose(fitted, expected, atol=.00001)

    def test_bark_and_foliage_slots(self):
        catalog = library.Catalog()
        for name, spec in GROVE.items():
            with self.subTest(model=name):
                doc, data = glb['read_glb']((NATURE / (name + '.glb')).read_bytes())
                bark, *leaves = doc['meshes'][0]['primitives']
                if name in catalog.meshes:
                    library.validate(doc, data, catalog.bindings[name], converted=True)
                else:
                    wood = doc['materials'][bark['material']]
                    self.assertEqual(wood.get('alphaMode', 'OPAQUE'), 'OPAQUE')
                    if leaves:
                        crown = doc['materials'][leaves[0]['material']]
                        self.assertEqual(crown['alphaMode'], 'MASK')
                        self.assertEqual(crown['alphaCutoff'], .39)
                        self.assertTrue(crown['doubleSided'])
                    else:
                        self.assertIn('normalTexture', wood)
                        self.assertIn('metallicRoughnessTexture', wood['pbrMetallicRoughness'])
                if leaves:
                    attrs = leaves[0]['attributes']
                    self.assertIn('COLOR_0', attrs)
                    uv = array(doc, data, attrs['TEXCOORD_0'])
                    self.assertTrue(np.all((uv >= 0) & (uv <= 1)))
                    self.assertEqual(len(uv), doc['accessors'][attrs['POSITION']]['count'])

    def test_shoot_selection_keeps_top_and_distant_tips_in_source_order(self):
        tips = np.array([[0, .8, 0], [1, .2, 0], [0, 1, 0], [-1, .2, 0], [0, .9, 0]])
        weights = np.ones(len(tips))
        np.testing.assert_array_equal(dispersed(tips, 3, weights), [1, 2, 3])
        np.testing.assert_array_equal(dispersed(tips, len(tips), weights), np.arange(len(tips)))


if __name__ == '__main__':
    unittest.main()
