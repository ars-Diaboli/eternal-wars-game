"""Fitted portrait coverage and deformation checks for both installed tiers."""
import unittest

import numpy as np

from fauna_rig import FRAMES
from human_rig import BUILDS
from physique import preserve_winding, rotate_normals, sculpt
from portrait_human import NAMES as HUMAN
from portrait_kindred import NAMES as KINDRED
from test_fauna_rig import ART
from test_human_rig import header


class PortraitTests(unittest.TestCase):
    def test_portrait_detail_groups_have_distinct_catalogue_entries(self):
        import art_depths
        import art_flux
        import art_forest
        import art_marsh
        import art_tower
        import art_wild
        known = set(BUILDS) | set(FRAMES)
        seen = set()
        for group in (art_forest, art_tower, art_depths, art_marsh, art_flux, art_wild):
            self.assertFalse(group.NAMES - known)
            self.assertFalse(group.NAMES & seen)
            seen.update(group.NAMES)

    def test_heads_have_one_builder(self):
        self.assertFalse(HUMAN & KINDRED)
        self.assertEqual(HUMAN | KINDRED, set(BUILDS))
        self.assertFalse(set(BUILDS) & set(FRAMES))

    def test_winding_keeps_anchors_and_smooth_normals(self):
        # A feather whose two fixed vertices lie on its long edge.
        start = np.array([[0.,0.,0.], [1.,0.,0.], [.7,.007,0.]])
        faces = np.array([[0,1,2]])
        moved = start.copy()
        moved[2,1] = -.003
        preserve_winding(start,moved,faces,np.array([0.,0.,1.]))
        np.testing.assert_array_equal(moved[:2],start[:2])
        self.assertGreater(moved[2,1],0.)
        normal = np.tile([0.,0.,1.], (3,1))
        rotate_normals(start,moved,normal,faces)
        np.testing.assert_allclose(normal, np.tile([0.,0.,1.], (3,1)))

    def test_installed_meshes_finished_once(self):
        for tier in (ART, ART/'detail'):
            seen = set()
            for path in tier.glob('*/*.glb'):
                self.assertEqual(header(path)['skins'][0]['extras']['portraitSculpt'],1,path)
                seen.add(path.stem)
            self.assertEqual(seen,set(BUILDS)|set(FRAMES))
        with self.assertRaisesRegex(ValueError,'unsculpted'):
            sculpt((ART/'haven/footman.glb').read_bytes())


if __name__ == '__main__':
    unittest.main()
