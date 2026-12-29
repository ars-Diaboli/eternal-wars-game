"""Forward-kinematics checks on the installed 1.5-unit travel clips."""
import csv
import json
from pathlib import Path
import struct
import unittest

import numpy as np

from foot_contacts import ART, ROOT, chains
from glb import fitted_pivots


def sample(path):
    data = path.read_bytes()
    end = 20 + struct.unpack_from('<I', data, 12)[0]
    scene = json.loads(data[20:end])
    nodes = scene['nodes']
    clip, = (c for c in scene['animations'] if c['name'] == 'travel')
    scale = nodes[1]['translation'][1] / .39
    rest = {k: np.array(p) / scale for k, p in fitted_pivots(data).items()}
    parents = {nodes[c]['name']: n['name'] for n in nodes for c in n.get('children', [])}
    tracks = {}
    for channel in clip['channels']:
        target = channel['target']
        acc = scene['accessors'][clip['samplers'][channel['sampler']]['output']]
        view = scene['bufferViews'][acc['bufferView']]
        raw = memoryview(data)[end+8+view['byteOffset']:][:view['byteLength']]
        tracks[nodes[target['node']]['name'], target['path']] = np.frombuffer(raw, '<f4').reshape(acc['count'], -1)
    body = tracks['Body_C', 'translation'] / scale - rest['Body_C']
    # Restore the eased travel path that the game applies outside the skeleton.
    t = np.linspace(0, 1, len(body))
    ramp = .16
    body[:, 0] += 1.5 / (1 - ramp) * np.where(t < ramp, t*t / (2*ramp),
        np.where(t > 1-ramp, 1-ramp - (1-t)**2 / (2*ramp), t - ramp/2))

    def world(bone, point):
        while bone:
            rotation = tracks.get((bone, 'rotation'))
            if rotation is not None:
                xyz = rotation[:, :3]
                v = point - rest[bone]
                point = point + 2 * np.cross(xyz, rotation[:, 3:4]*v + np.cross(xyz, v))
            bone = parents.get(bone)
        return point + body

    return rest, world


class GroundTravelTests(unittest.TestCase):
    def test_support_on_both_tiers(self):
        count = legs = 0
        with (ROOT / 'src/Core/data/creatures.csv').open(encoding='utf-8-sig', newline='') as source:
            for actor in csv.DictReader(source):
                if 'Flying' in actor['capabilities']:
                    continue
                key = actor['id']
                path = Path(*key.split('.')).with_suffix('.glb')
                rest, combat = sample(ART / path)
                biped = 'Thigh_L' in rest and 'Hoof_L' in rest
                contacts = [([f'Thigh_{s}', f'Shin_{s}', f'Hoof_{s}'], None) for s in 'LR'] if biped else chains(key)
                if not contacts:
                    continue
                count += 1
                _, guard = sample(ART.parent / path)
                for names, patch in contacts:
                    legs += 1
                    with self.subTest(actor=key, hip=names[0]):
                        point = rest[names[-1]] if patch is None else patch
                        foot = combat(names[-1], point)
                        np.testing.assert_allclose(foot, guard(names[-1], point), atol=1e-6)
                        # Require both a moving swing and a stationary plant
                        # away from the zero-speed ends of the clip.
                        drift = np.linalg.norm(np.diff(foot, axis=0), axis=1)
                        self.assertGreater(np.max(drift), .04)
                        self.assertGreaterEqual(np.count_nonzero(drift[3:-3] < .0001), 2)
        self.assertEqual((125, 328), (count, legs))


if __name__ == '__main__':
    unittest.main()
