"""Regression checks for the installed animal frames. Run with the workshop Python."""
import csv
import json
from pathlib import Path
import struct
import unittest

import numpy as np

from fauna_rig import FRAMES, WOLF
from human_rig import BUILDS

ROOT = Path(__file__).resolve().parents[2]
ART = ROOT/'src/Godot/EternalWars.Godot.Assets/scenes/battle'


def read_rig(path):
    """Read the bind and animation buffers without loading the triangle soup."""
    with path.open('rb') as f:
        magic, version, _, size, kind = struct.unpack('<4sIII4s', f.read(20))
        if (magic, version, kind) != (b'glTF', 2, b'JSON'):
            raise ValueError(f'Check out the LFS object at {path}')
        doc = json.loads(f.read(size))
        base = f.tell()+8

        def stream(index):
            acc = doc['accessors'][index]
            view = doc['bufferViews'][acc['bufferView']]
            f.seek(base+view['byteOffset'])
            return f.read(view['byteLength'])

        skin, = doc['skins']
        bind = np.frombuffer(stream(skin['inverseBindMatrices']), '<f4').reshape(-1, 16)
        samples = [(stream(s['input']), stream(s['output']))
                   for clip in doc['animations'] for s in clip['samplers']]
    return doc, bind, samples


def positions(nodes):
    parent = {child: i for i, node in enumerate(nodes) for child in node.get('children', [])}
    world = {0: np.zeros(3)}
    for i, node in enumerate(nodes[1:], 1):
        world[i] = world[parent.get(i, 0)]+node['translation']
    return {nodes[i]['name']: world[i] for i in range(1, len(nodes))}


class FaunaTests(unittest.TestCase):
    def test_reference_coverage(self):
        with (ROOT/'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as source:
            names = [entry['id'].split('.')[1] for entry in csv.DictReader(source)]
        self.assertCountEqual(names, [*BUILDS, *FRAMES])

    def test_fitted_landmarks(self):
        wolf, _, _ = read_rig(ART/'neutral/wolf.glb')
        p = positions(wolf['nodes'])
        span = p['Foreleg_L'][0]-p['Haunch_L'][0]
        heights = np.array([p[k][1] for k in ('Haunch_L', 'Foreleg_L', 'Hock_L')])
        np.testing.assert_allclose(heights/span, WOLF, atol=.006)
        for name in ('wisp', 'worldwatcher'):
            orb, _, _ = read_rig(ART/'conflux'/f'{name}.glb')
            p = positions(orb['nodes'])
            for axis in ('Neck_C', 'Train_C', 'Mantle_C', 'Skull_C'):
                np.testing.assert_allclose(p[axis], p['Spine_C'])

    def test_bind_matrices_and_animation_samples(self):
        seen = set()
        for path in (ART/'detail').glob('*/*.glb'):
            if path.stem not in FRAMES:
                continue
            with self.subTest(actor=path.stem):
                close, bind, animations = read_rig(path)
                guard, other, samples = read_rig(ART/path.relative_to(ART/'detail'))
                for key in ('nodes', 'skins', 'animations'):
                    self.assertEqual(close[key], guard[key])
                self.assertEqual(animations, samples)
                np.testing.assert_array_equal(bind, other)
                frame = FRAMES[path.stem]
                self.assertEqual(close['skins'][0]['extras']['reference'], frame.reference)
                p = positions(close['nodes'])
                np.testing.assert_allclose(-bind[:, 12:15], list(p.values()), atol=1e-6)
                primitive = guard['meshes'][0]['primitives'][0]
                self.assertLessEqual(guard['accessors'][primitive['indices']]['count'], 30000)
                mesh = close['meshes'][0]['primitives'][0]
                floor = close['accessors'][mesh['attributes']['POSITION']]['min'][1]
                if frame.fit in ('armillary', 'tentacles'):
                    self.assertGreater(floor, 0.)
                else:
                    self.assertAlmostEqual(floor, 0.)
                self.assertNotIn(path.stem, seen)
                seen.add(path.stem)
        self.assertEqual(seen, set(FRAMES))


if __name__ == '__main__':
    unittest.main()
