"""Rebuild individual interactable surfaces and keep the catalog switch contract."""
from pathlib import Path
import unittest
from unittest.mock import Mock, patch

from geometry_levels import retained_levels
from object_lod import PROFILES, builder, index_digest, object_levels
from scenery_lod import encode_locks


class ObjectLodTests(unittest.TestCase):
    def setUp(self):
        self.path = Path("object_sample.json")
        self.full = [0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5]
        self.surface = dict(indices=self.full, positions=[0.] * 18)
        self.data = dict(signature="import", surfaces=[self.surface])
        self.catalog = Mock(return_value=[[self.full[:9], self.full[:6]]])
        self.profile = dict(signature="import")

    def rebuild(self):
        with patch.dict(PROFILES, {self.path.stem: self.profile}):
            return object_levels(self.path, self.data, None, self.catalog)

    def test_repair_corners_after_assembling_parts(self):
        middle = {"parts": [["full", encode_locks([0, 1, 0, 1])]], "corners": [[4, 3]]}
        cuts = [[[0, 2, 3, 0, 3, 5]]]
        self.profile.update(surfaces=[[middle]], counts=[4, 2, 2], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 2, 2]))
        self.assertEqual(self.full[-3:], [0, 4, 5])
        for edit in ([-1, 3], [6, 3], [4, -1], [4, 6], [4, 5]):
            middle["corners"] = [edit]
            with self.subTest(edit=edit), self.assertRaisesRegex(ValueError, "corner|collapsed"):
                self.rebuild()

    def test_keep_selected_faces_from_distinct_sources_in_order(self):
        mid = [0, 1, 3, 0, 3, 5]
        recipe = [2, encode_locks([0, 0, 1, 1, 0, 0]), .004, .007, .015]
        mix = {"parts": [[recipe, encode_locks([1, 0])], ["full", encode_locks([0, 0, 1, 1])]]}
        cuts = [[mid[:3] + self.full[6:], self.full[:6]]]
        self.profile.update(surfaces=[[mix, "catalog2"]], counts=[4, 3, 2], digest=index_digest(cuts))
        with patch.object(builder, "make_levels", return_value=[mid]) as reduce:
            self.assertEqual(self.rebuild(), (cuts, [4, 3, 2]))
            self.assertEqual(reduce.call_args.kwargs["target_triangles"], 2)
            self.assertEqual(reduce.call_args.kwargs["pinned"].tolist(), [0, 0, 1, 1, 0, 0])
        self.catalog.assert_called_once_with()

    def test_protected_and_single_cut_surfaces_count_at_both_switches(self):
        self.data["surfaces"] += [self.surface, self.surface]
        cuts = [[], [self.full[:9]], [self.full, self.full[:6]]]
        self.catalog.return_value *= 3
        self.profile.update(surfaces=[[], ["catalog1"], ["full", "catalog2"]], counts=[12, 11, 9],
                            digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [12, 11, 9]))
        self.catalog.assert_called_once_with()

    def test_collapses_follow_surviving_faces_and_match_hard_edge_normals(self):
        # Vertices 1 and 6 share a position. Only 6 matches the normal of 2.
        self.surface.update(positions=[x for i in (0, 1, 2, 3, 4, 5, 1) for x in (i, i*i, 0)],
                            normals=[0, 0, 1, 0, 1, 0] + [0, 0, 1] * 5,
                            uv=[0, 0] * 6 + [.5, 0])
        cuts = [[[0, 6, 3, 0, 3, 4, 0, 4, 5], [0, 6, 3, 0, 3, 5]]]
        self.profile.update(surfaces=[[{"collapses": [[-3]]}, {"collapses": [[-6]]}]],
                            counts=[4, 3, 2], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 3, 2]))
        self.catalog.assert_not_called()

    def test_changed_import_or_reordered_faces_need_review(self):
        self.data["signature"] = "changed"
        with self.assertRaisesRegex(ValueError, "changed import"):
            self.rebuild()
        self.catalog.assert_not_called()
        self.data["signature"] = "import"
        self.profile.update(surfaces=[["catalog1", "catalog2"]], counts=[4, 3, 2],
                            digest=index_digest(self.catalog.return_value))
        self.catalog.return_value[0][1].reverse()
        with self.assertRaisesRegex(ValueError, "regenerated cuts"):
            self.rebuild()

    def test_far_collapse_can_replay_from_full_after_restoring_middle(self):
        self.surface.update(positions=[x for i in range(6) for x in (i, i*i, 0)],
                            normals=[0, 0, 1] * 6, uv=[0, 0] * 6)
        cuts = [[self.full[:9], [0, 2, 3, 0, 3, 5]]]
        far = {"from_full": True, "collapses": [[2], [8]]}
        self.profile.update(surfaces=[["catalog1", far]], counts=[4, 3, 2], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 3, 2]))

    def test_selected_parts_supply_the_first_collapse_input(self):
        self.surface.update(positions=[x for i in range(6) for x in (i, i*i, 0)],
                            normals=[0, 0, 1] * 6, uv=[0, 0] * 6)
        middle = {"parts": [["full", encode_locks([0, 1, 1, 1])]], "collapses": [[2]]}
        cuts = [[[0, 3, 4, 0, 4, 5], [0, 4, 5]]]
        self.profile.update(surfaces=[[middle, {"collapses": [[2]]}]],
                            counts=[4, 2, 1], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 2, 1]))

    def test_far_corners_precede_visibility_masks(self):
        self.surface.update(positions=[x for i in range(6) for x in (i, i*i, 0)],
                            normals=[0, 0, 1] * 6, uv=[0, 0] * 6)
        cuts = [[[0, 1, 2, 0, 2, 3], [0, 1, 2]]]
        self.profile.update(surfaces=[["catalog1", {"collapses": [[8]]}]],
                            visible=[[encode_locks([1, 1, 0]), encode_locks([1, 0])]],
                            counts=[4, 2, 1], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 2, 1]))

    def test_single_source_can_have_two_visibility_masks(self):
        cuts = [[self.full[:9], self.full[:6]]]
        self.profile.update(surfaces=[[]], visible=[[encode_locks([1, 1, 1, 0]), encode_locks([1, 1, 0, 0])]],
                            counts=[4, 3, 2], digest=index_digest(cuts))
        self.assertEqual(self.rebuild(), (cuts, [4, 3, 2]))
        self.profile["visible"][0][1] = encode_locks([0, 0, 0, 0])
        with self.assertRaisesRegex(ValueError, "visible face count"):
            self.rebuild()

    def test_profiles_only_apply_to_objects_and_retain_useful_steps(self):
        for key, profile in PROFILES.items():
            with self.subTest(model=key):
                self.assertTrue(key.startswith("object_"))
                self.assertEqual(retained_levels(*profile["counts"]), (0, 1, 2))
                self.assertTrue(all(len(s) <= 2 for s in profile["surfaces"]))


if __name__ == "__main__":
    unittest.main()
