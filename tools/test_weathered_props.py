"""Check the fitted, non-interactive props against the shared models and their source records."""
from collections import Counter
from pathlib import Path
from tempfile import TemporaryDirectory
import unittest

import numpy as np

import material_library
from obstacle_fit import CARVINGS, WEATHERED_PROPS
from scenery_parts import glb
from tidal_relics import build
from weathered_props import finish, read


MODELS = Path(__file__).resolve().parents[1] / 'src/Godot/EternalWars.Godot.Assets/models'


def model(name):
    folder = 'scenery' if name.startswith('scenery_') else 'nature'
    return MODELS / folder / (name + '.glb')


class WeatheredPropsTests(unittest.TestCase):
    def test_fitted_meshes(self):
        catalog = material_library.Catalog()
        self.assertEqual(Counter(row['family'] for row in WEATHERED_PROPS.values()),
                         dict(relic=19, shore=7, rural=12, rock=11, butte=8, beast=12, house=24))
        self.assertEqual(set(WEATHERED_PROPS) & set(catalog.meshes),
                         {'obstacle_dry_well', 'obstacle_caravan_cart'})
        for name, spec in WEATHERED_PROPS.items():
            with self.subTest(model=name):
                path = model(name)
                blob = path.read_bytes()
                doc, binary = glb['read_glb'](blob)
                self.assertFalse((path.parent / '256' / path.name).exists())
                self.assertTrue((MODELS / 'lods' / (name + '.res')).is_file())
                if name in catalog.meshes:
                    material_library.validate(doc, binary, catalog.bindings[name], True)
                if name not in CARVINGS:
                    self.assertEqual(doc['asset']['extras']['weatheredFrom'], spec['sha256'])
                    with self.assertRaisesRegex(ValueError, 'undecorated'):
                        finish(name, blob)
                self.assertEqual(len(doc['meshes']), 1)
                points, count = [], 0
                for part in doc['meshes'][0]['primitives']:
                    arrays = {key: read(doc, binary, idx) for key, idx in part['attributes'].items()}
                    pos = arrays['POSITION']
                    points.append(pos)
                    for key in ('POSITION', 'NORMAL', 'COLOR_0', 'TEXCOORD_0'):
                        self.assertEqual(len(arrays[key]), len(pos))
                        self.assertTrue(np.isfinite(arrays[key]).all())
                    faces = read(doc, binary, part['indices']).reshape(-1, 3)
                    count += len(faces)
                    self.assertLess(faces.max(), len(pos))
                    mat = doc['materials'][part['material']]
                    if mat['name'] == 'Spun_silk':
                        self.assertEqual(mat['alphaMode'], 'MASK')
                        self.assertEqual(len(faces), 3136)
                    if mat['name'] == 'Stillwater':
                        self.assertEqual(name, 'obstacle_kelp_pool')
                        self.assertLess(np.ptp(pos[:, 1]), .00001)
                    elif name in CARVINGS:
                        quadrants = (arrays['TEXCOORD_0'][faces] > .5).astype('i')
                        self.assertFalse(np.ptp(quadrants, axis=1).any())
                self.assertLessEqual(count, int(spec['intake']))
                size = np.ptp(np.vstack(points), axis=0) * float(spec['scale'])
                np.testing.assert_allclose(size, [float(spec[k]) for k in ('width', 'height', 'depth')],
                                           atol=.00002)

    def test_rebuild_ivy_boats_and_tidal_pool(self):
        with TemporaryDirectory() as temp:
            for name in sorted(CARVINGS):
                with self.subTest(model=name):
                    build(Path(temp), WEATHERED_PROPS[name])
                    path = model(name)
                    self.assertTrue(path.read_bytes() == (Path(temp) / path.name).read_bytes())


if __name__ == '__main__':
    unittest.main()
