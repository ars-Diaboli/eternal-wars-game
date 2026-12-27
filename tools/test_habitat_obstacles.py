"""Check fitted obstacle geometry and texture bindings in the shared asset library."""
from collections import Counter
import csv
from pathlib import Path
import unittest

import numpy as np
from PIL import Image

from habitat_obstacles import finishes, scenery_catalog
import material_library
from landscapes import ROOT
from obstacle_fit import OBSTACLES
from scenery_parts import glb
from test_weathered_landmarks import array


NATURE = ROOT / 'src/Godot/EternalWars.Godot.Assets/models/nature'
EFFECTS = {
    'obstacle_soul_font': ('Stillwater', [.004, .067, .078], .24),
    'obstacle_watch_fire': ('Ghostfire', [.015, .818, 1], .68),
}


class HabitatObstacleTests(unittest.TestCase):
    def test_bounds_and_atlas_islands(self):
        catalog = scenery_catalog()
        with (ROOT / 'src/Core/data/scenery.csv').open(encoding='utf-8-sig') as source:
            shapes = {r['id']: r['footprint'] for r in csv.DictReader(source)}
        self.assertEqual(Counter(row['family'] for row in OBSTACLES.values()),
                         dict(woodland=20, treeline=20, marsh=15, backwater=27, tidal=4,
                              scrub=37, cactus=10, bones=9, sapling=1, outcrop=56, tor=12,
                              blight=29, graves=31, fallen=5))
        for name, spec in OBSTACLES.items():
            with self.subTest(model=name):
                row = catalog[name]
                if spec['family'] == 'bones':
                    self.assertEqual((row['dresses'], row['row']), ('bones', ''))
                    self.assertEqual(shapes['scenery.bones.small'], spec['mask'])
                else:
                    self.assertEqual(shapes[row['row']], spec['mask'])
                self.assertEqual(row['seat'] == 'waterline', float(spec['bottom']) < 0)
                doc, blob = glb['read_glb']((NATURE / (name + '.glb')).read_bytes())
                mesh, = doc['meshes']
                points, count = [], 0
                for part in mesh['primitives']:
                    attrs = part['attributes']
                    points.append(array(doc, blob, attrs['POSITION']))
                    uv = array(doc, blob, attrs['TEXCOORD_0'])
                    normal = array(doc, blob, attrs['NORMAL'])
                    tri = array(doc, blob, part['indices']).reshape(-1, 3)
                    count += len(tri)
                    self.assertTrue(np.allclose(np.linalg.norm(normal, axis=1), 1, atol=.001))
                    self.assertTrue(((uv >= 0) & (uv <= 1)).all())
                    if name != 'obstacle_bald_cypress':
                        self.assertTrue(((uv >= .02) & (uv <= .98)).all())
                        self.assertGreaterEqual(abs(uv - .5).min(), .02)
                        self.assertFalse(np.ptp(np.floor(uv[tri]*2), axis=1).any())
                self.assertLessEqual(count, int(spec['intake']))
                # The game additionally limits the width of single-cell growth at placement.
                fitted = np.vstack(points) * (1.18 * float(row['scale'] or .5))
                np.testing.assert_allclose(np.ptp(fitted, axis=0),
                                           [float(spec[k]) for k in ('width', 'height', 'depth')], atol=.0002)
                self.assertAlmostEqual(fitted[:, 1].min(), float(spec['bottom']), delta=.0002)

    def test_finishes_and_light_maps(self):
        sheets = set()
        sprays = {'dryland_plants': 'scrub', 'blight': 'blight', 'sepulchre': 'blight'}
        for name, spec in OBSTACLES.items():
            with self.subTest(model=name):
                doc, blob = glb['read_glb']((NATURE / (name + '.glb')).read_bytes())
                materials = doc['materials']
                if name in finishes().meshes:
                    material_library.validate(doc, blob, finishes().bindings[name], True)
                    self.assertEqual([m['name'] for m in materials], ['ew_stone'])
                    continue
                if name in ('obstacle_obsidian_scree', 'obstacle_riven_tor'):
                    # The river shingle and lichen crown override one opaque surface each.
                    self.assertEqual(len(materials), 1)
                if name in ('obstacle_roped_lava', 'obstacle_sea_cobbles'):
                    small, data = glb['read_glb']((NATURE / '256' / (name + '.glb')).read_bytes())
                    self.assertEqual(blob, data)
                    self.assertEqual(doc['meshes'], small['meshes'])
                if name == 'obstacle_bald_cypress':
                    # Moss Matriarch binds its alternate finish by surface.
                    self.assertEqual([m['name'].split('_')[-1] for m in materials],
                                     ['backwater', 'bark', 'foliage'])
                    self.assertEqual(materials[2]['alphaMode'], 'MASK')
                    continue
                expected = 'copse'
                if name in ('obstacle_fungal_bloom', 'obstacle_puffball_bank', 'obstacle_scarlet_caps'):
                    expected = 'agaric'
                elif spec['family'] in ('marsh', 'backwater', 'tidal'):
                    expected = 'estuary'
                elif spec['family'] in ('outcrop', 'tor'):
                    expected = 'strata'
                elif spec['family'] in ('scrub', 'cactus'):
                    expected = 'dryland_plants'
                elif spec['family'] == 'blight':
                    expected = 'blight'
                elif spec['family'] == 'graves':
                    expected = 'sepulchre'
                images = [Path(i['uri']) for i in doc['images']]
                sheets.update(images)
                self.assertEqual([p.stem for p in images[:3]],
                                 [expected + '_' + k for k in ('albedo', 'normal', 'orm')])
                base, *cutouts = materials
                if spec['family'] in ('blight', 'graves', 'fallen'):
                    # The mask and the two vertex-coloured effects must stay off the opaque base.
                    parts = doc['meshes'][0]['primitives']
                    self.assertEqual([part['material'] for part in parts], list(range(len(materials))))
                    self.assertEqual(base.get('alphaMode', 'OPAQUE'), 'OPAQUE')
                    self.assertFalse(base['doubleSided'])
                    self.assertNotIn('emissiveFactor', base)
                    pbr = base['pbrMetallicRoughness']
                    self.assertEqual(pbr['baseColorTexture']['index'], 0)
                    self.assertEqual(pbr['metallicRoughnessTexture']['index'], 2)
                    self.assertEqual(pbr['metallicFactor'], int(expected == 'sepulchre'))
                    if name in EFFECTS:
                        effect, *cutouts = cutouts
                        colour = doc['accessors'][parts[1]['attributes']['COLOR_0']]
                        self.check_vertex_effect(name, effect, colour)
                    self.assertLessEqual(len(cutouts), 1)
                self.assertEqual(base['occlusionTexture'], base['pbrMetallicRoughness']['metallicRoughnessTexture'])
                self.assertEqual(base['normalTexture']['index'], 1)
                for leaf in cutouts:
                    self.assertTrue(leaf['doubleSided'])
                    self.assertEqual(leaf['alphaMode'], 'MASK')
                    self.assertEqual(leaf['alphaCutoff'], .38)
                    slot = leaf['pbrMetallicRoughness']['baseColorTexture']['index']
                    self.assertEqual(images[slot].stem, sprays.get(expected, 'copse') + '_sprays_albedo')
        self.assertEqual(len(sheets), 24)
        for path in sheets:
            with self.subTest(texture=path), Image.open(NATURE / path) as full, \
                    Image.open(NATURE / '256' / path) as small:
                self.assertEqual(full.size, (1024, 1024))
                self.assertEqual(small.size, (256, 256))

    def check_vertex_effect(self, name, effect, colour):
        label, emission, roughness = EFFECTS[name]
        self.assertEqual(effect['name'], label)
        self.assertEqual(effect['emissiveFactor'], emission)
        self.assertTrue(effect['doubleSided'])
        self.assertEqual(effect.get('alphaMode', 'OPAQUE'), 'OPAQUE')
        self.assertNotIn('emissiveTexture', effect)
        self.assertEqual(effect['pbrMetallicRoughness'], dict(metallicFactor=0, roughnessFactor=roughness))
        self.assertEqual(colour['type'], 'VEC4')
        self.assertTrue(colour['normalized'])

    def test_silk_cutout_quadrant(self):
        # Both spun webs and tattered shrouds sample the lower right quarter, replacing willow.
        for name in ('obstacle_silk_crags', 'obstacle_funnel_den', 'obstacle_shrouded_bier',
                     'obstacle_mourning_cage'):
            with self.subTest(model=name):
                doc, blob = glb['read_glb']((NATURE / (name + '.glb')).read_bytes())
                leaf, = [part for part in doc['meshes'][0]['primitives']
                         if doc['materials'][part['material']].get('alphaMode') == 'MASK']
                uv = array(doc, blob, leaf['attributes']['TEXCOORD_0'])
                self.assertTrue((uv > .5).all(axis=1).any())
        for folder in (NATURE, NATURE / '256'):
            with self.subTest(folder=folder), Image.open(folder / 'textures/blight_sprays_albedo.png') as image, \
                    Image.open(folder / 'textures/copse_sprays_albedo.png') as original:
                quadrant = np.s_[image.height//2:, image.width//2:]
                silk = np.asarray(image.getchannel('A'))[quadrant] >= .38*255
                willow = np.asarray(original.getchannel('A'))[quadrant] >= .38*255
                self.assertTrue(silk.any())
                self.assertFalse(silk.all())
                self.assertFalse(np.array_equal(silk, willow))


if __name__ == '__main__':
    unittest.main()
