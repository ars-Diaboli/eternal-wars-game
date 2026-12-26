"""Check the shipped landmark meshes against their recipes and occupied cells."""
import csv
import unittest

import numpy as np
from PIL import Image

from landmarks import WEATHERED, WEATHERED_MODELS
from landscapes import ROOT
from scenery_parts import glb


SCENERY = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/scenery'


def array(doc, blob, index):
    # landscapes.export writes tightly packed float attributes and integer indices.
    field = doc['accessors'][index]
    view = doc['bufferViews'][field['bufferView']]
    dtype = {5123: '<u2', 5125: '<u4', 5126: '<f4'}[field['componentType']]
    offset = view.get('byteOffset', 0) + field.get('byteOffset', 0)
    width = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3}[field['type']]
    return np.frombuffer(blob, dtype, field['count'] * width, offset).reshape(-1, width)


class LandmarkTests(unittest.TestCase):
    def test_cells_and_atlas_boundaries(self):
        with (ROOT / 'src/Core/data/scenery-variants.csv').open(encoding='utf-8-sig') as source:
            shapes = {row['model']: row['footprint'] for row in csv.DictReader(source)}
        self.assertEqual(len(WEATHERED_MODELS), 52)
        self.assertEqual(sum(len(group.MODELS) for group in WEATHERED), 52)
        for group in WEATHERED:
            for name in sorted(group.MODELS):
                with self.subTest(model=name):
                    doc, blob = glb['read_glb']((SCENERY / (name + '.glb')).read_bytes())
                    cells = np.array([list(row) for row in shapes[name].split('/')]) == 'B'
                    depth, width = cells.shape
                    samples = []
                    for part in doc['meshes'][0]['primitives']:
                        attrs = part['attributes']
                        points = array(doc, blob, attrs['POSITION'])
                        uv = array(doc, blob, attrs['TEXCOORD_0'])
                        tri = array(doc, blob, part['indices']).reshape(-1, 3)
                        normals = array(doc, blob, attrs['NORMAL'])
                        self.assertTrue(np.allclose(np.linalg.norm(normals, axis=1), 1, atol=.001))
                        self.assertTrue(np.all((uv >= 0) & (uv <= 1)))
                        self.assertFalse(np.ptp((uv[tri] > .5).astype(int), axis=1).any())
                        samples.extend((points, points[tri].mean(axis=1)))
                    positions = np.vstack(samples)
                    key = name.removeprefix('scenery_').removeprefix('landmark_')
                    self.assertAlmostEqual(np.ptp(positions[:, 1]), group.HEIGHTS[key], delta=.002)
                    x, z = np.floor(positions[:, [0, 2]] + [.5 * width, .5 * depth]).astype(int).T
                    self.assertEqual(set(zip(z, x)), set(zip(*np.nonzero(cells))))

    def test_family_finishes_and_light_copies(self):
        maps = set()
        hot = set()
        for group, prefix in zip(WEATHERED, ('spring_', 'vent_', 'glacial_', 'workings_'), strict=True):
            for name in sorted(group.MODELS):
                with self.subTest(model=name):
                    doc, _ = glb['read_glb']((SCENERY / (name + '.glb')).read_bytes())

                    def image(slot):
                        source = doc['textures'][slot['index']]['source']
                        path = doc['images'][source]['uri']
                        self.assertTrue(path.startswith('textures/' + prefix))
                        maps.add(path)
                        return path

                    base, *cutouts = doc['materials']
                    pbr = base['pbrMetallicRoughness']
                    image(pbr['baseColorTexture'])
                    self.assertTrue(image(base['normalTexture']).endswith('_normal.png'))
                    self.assertTrue(image(pbr['metallicRoughnessTexture']).endswith('_orm.png'))
                    self.assertEqual(base['occlusionTexture'], pbr['metallicRoughnessTexture'])
                    if 'emissiveTexture' in base:
                        self.assertEqual(image(base['emissiveTexture']), 'textures/vent_emission.png')
                        hot.add(name)
                    for leaves in cutouts:
                        self.assertEqual(leaves['alphaMode'], 'MASK')
                        self.assertTrue(leaves['doubleSided'])
                        self.assertEqual(image(leaves['pbrMetallicRoughness']['baseColorTexture']),
                                         'textures/spring_sprays_albedo.png')
        self.assertEqual(hot, {'scenery_landmark_ashen_chimneys', 'scenery_landmark_blister_field',
                               'scenery_landmark_furnace_crown', 'scenery_landmark_riven_forge',
                               'scenery_volcano_large_fire_caldera'})
        for path in maps:
            with self.subTest(texture=path), Image.open(SCENERY / path) as full, \
                    Image.open(SCENERY / '256' / path) as light:
                self.assertEqual(light.size, (256, 256))
                if path.endswith('_emission.png'):
                    self.assertEqual(full.size, light.size)
                    pixels = np.asarray(full.convert('RGB'))
                    self.assertFalse(pixels[:128].any() or pixels[:, :128].any())
                    self.assertTrue(pixels[128:, 128:].any())
                else:
                    self.assertEqual(full.size, (1024, 1024))


if __name__ == '__main__':
    unittest.main()
