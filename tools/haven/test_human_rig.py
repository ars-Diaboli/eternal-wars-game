"""Reference skeleton and two-tier export checks. Run with the workshop Python."""
import json
from pathlib import Path
import struct
import unittest

import numpy as np

from human_rig import BUILDS, REFERENCE, Skeleton, hinge
from skin import v


def header(path):
    with path.open('rb') as f:
        magic, version, _, size, kind = struct.unpack('<4sIII4s', f.read(20))
        if (magic, version, kind) != (b'glTF', 2, b'JSON'):
            raise ValueError(f'Expected a GLB at {path}')
        return json.loads(f.read(size))


class HumanRigTests(unittest.TestCase):
    def test_reference_and_bend_direction(self):
        ref = REFERENCE
        self.assertLess(ref.shoulder, ref.neck)
        self.assertLess(ref.neck, ref.head)
        for side in (-1, 1):
            shoulder, grip = v(0, .8), v(.21, .71)
            elbow = hinge(shoulder, grip, v(.05, .6, .2*side),
                          ref.upper_arm, ref.forearm+ref.palm)
            self.assertGreater(side*elbow[2], 0)
            self.assertAlmostEqual(np.linalg.norm(elbow-shoulder), ref.upper_arm)
            self.assertAlmostEqual(np.linalg.norm(grip-elbow), ref.forearm+ref.palm)

    def test_weighted_skin_and_plant(self):
        joints = [('Body_C', None, v(0, .39)), ('Spine_C','Body_C',v(0, .56)),
                  ('Skull_C','Spine_C',v(.02, .93))]
        for s, side in ((-1,'L'), (1,'R')):
            joints.extend([('Thigh_'+side, 'Body_C', v(0, .53, s*.05)),
                           ('Shin_'+side, 'Thigh_'+side, v(.09, .31, s*.08)),
                           ('Hoof_'+side, 'Shin_'+side, v(.10, .05, s*.09))])
        rig = Skeleton('footman', joints)
        p = np.array([v(.16,0,.1), v(.013,.6,.15)])
        xyz, rest = rig.apply(p, np.array([[8,0],[0,6]]), np.array([[1.,0.],[.6,.4]]))
        np.testing.assert_array_equal(rest[0], joints[0][2])
        self.assertEqual(xyz[0,1], 0.)
        np.testing.assert_allclose(xyz[1], .6*rig.maps['Body_C'](p[1])+.4*rig.maps['Thigh_R'](p[1]))
        self.assertGreater(rest[6,1], joints[6][2][1])
        np.testing.assert_allclose(rig.maps['Shin_R'](joints[7][2]), rest[7])

    def test_rider_saddle_and_mount_are_fixed(self):
        joints = [('Body_C', None, v(0,.39)), ('Skull_C','Body_C',v(.5,.84)),
                  ('Rider_C','Body_C',v(-.09,.68)), ('Skull_C_elf','Rider_C',v(-.03,1.06))]
        rig = Skeleton('dark-raider', joints)
        pts = np.array([p for _,_,p in joints])
        xyz, rest = rig.apply(pts, np.c_[np.arange(4), np.zeros(4,int)], np.tile([1.,0.],(4,1)))
        np.testing.assert_allclose(rest[:3], pts[:3])
        np.testing.assert_allclose(xyz[:3], pts[:3])
        self.assertFalse(np.allclose(pts[3],rest[3]))

    def test_installed_rigs(self):
        art = Path(__file__).resolve().parents[2]/'src/Godot/EternalWars.Godot.Assets/scenes/battle'
        found = set()
        for path in (art/'detail').glob('*/*.glb'):
            if path.stem not in BUILDS:
                continue
            with self.subTest(actor=path.stem):
                close = header(path)
                guard = header(art/path.relative_to(art/'detail'))
                for key in ('nodes','animations','skins'):
                    self.assertEqual(close[key], guard[key])
                self.assertEqual(close['skins'][0]['extras']['reference'], 'Rigify human')
                self.assertEqual(close['nodes'][1]['name'], 'Body_C')
                cap = guard['meshes'][0]['primitives'][0]['indices']
                self.assertLessEqual(guard['accessors'][cap]['count'], 30000)
                self.assertNotIn(path.stem, found)
                found.add(path.stem)
        self.assertEqual(found, set(BUILDS))


if __name__ == '__main__':
    unittest.main()
