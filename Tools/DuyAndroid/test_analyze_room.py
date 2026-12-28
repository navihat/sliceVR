import math
import io
from contextlib import redirect_stderr
import unittest

from analyze_room import analyze, complete_lines


def trajectory(turn=1, spin=False):
    for i in range(121):
        t = turn*i*math.pi/60
        dx, dz = math.sin(t), math.cos(t)
        x, z = (0, 0) if spin else (1.9*dx, 1.9*(1-dz))
        yield dict(time=i*.1, frame_ns=(i+1)*100000000, valid="1", state="Live", epoch=1,
                   qx=0, qy=-math.sin(t/2), qz=0, qw=math.cos(t/2),
                   x=x, y=0, z=z, fx=-dx, fy=0, fz=dz, raw_x=x, raw_y=0, raw_z=z)


class RoomTests(unittest.TestCase):
    def test_incomplete_last_camera_row_is_reported(self):
        with redirect_stderr(io.StringIO()) as warning:
            self.assertEqual(list(complete_lines(io.StringIO("t,x\n1,2\n2,3."))), ["t,x\n", "1,2\n"])
        self.assertIn("dòng cuối", warning.getvalue())

    def test_small_room_orbit(self):
        for cm in (80, 120, 190):
            rows = list(trajectory())
            for row in rows:
                row.update(box_cm=str(cm), x=row["x"]*cm/190, z=row["z"]*cm/190)
            result = analyze(rows)
            self.assertTrue(result["orbit"])
            self.assertAlmostEqual(result["min_radius_m"], cm/100)
            self.assertAlmostEqual(result["winding_deg"], 360)

    def test_all_sides_do_not_prove_orbit_after_move_or_loss(self):
        for change in (dict(box_cm=100), dict(valid="0", state="Hold")):
            rows = list(trajectory())
            rows[4].update(**change)
            result = analyze(rows)
            self.assertIn("invalid_geometry", result)
            self.assertNotIn("winding_deg", result)
            self.assertEqual(len(result["viewed_sides"]), 4)

    def test_unknown_placement_cannot_be_assumed_default(self):
        rows = list(trajectory())
        rows[-1]["box_cm"] = "0"
        with self.assertRaises(ValueError):
            analyze(rows)

    def test_full_circle(self):
        for turn in [-1, 1]:
            result = analyze(list(trajectory(turn)))
            self.assertTrue(result["orbit"])
            self.assertAlmostEqual(result["winding_deg"], turn*360)
            self.assertAlmostEqual(result["fde_cm"], 0)
            self.assertAlmostEqual(result["return_angle_deg"], 0)
            self.assertAlmostEqual(result["span_cm"]["x"], 380.)
            self.assertAlmostEqual(result["span_cm"]["z"], 380.)
            self.assertEqual(result["facing_box_percent"], 100.)
            self.assertEqual(set(result["viewed_sides"]), {"front", "right", "back", "left"})

    def test_spin_and_half_circle_do_not_count(self):
        self.assertFalse(analyze(list(trajectory(spin=True)))["orbit"])
        self.assertFalse(analyze(list(trajectory(.5)))["orbit"])

    def test_passing_rear_while_looking_away_does_not_prove_four_views(self):
        rows = list(trajectory())
        for row in rows:
            row.update(fx=0, fz=-1)
        result = analyze(rows)
        self.assertTrue(result["viewed_rear"])
        self.assertFalse(result["orbit"])

    def test_repeated_frame_and_time_jump_are_not_valid_motion(self):
        rows = list(trajectory())
        for row in rows[10:16]:
            row["frame_ns"] = rows[9]["frame_ns"]
        self.assertIn("invalid_geometry", analyze(rows))
        rows = list(trajectory())
        for row in rows[30:]:
            row["frame_ns"] += 400000000
        self.assertIn("invalid_geometry", analyze(rows))

    def test_invalid_camera_direction_is_rejected(self):
        for field, value in [("qw", 0.), ("fx", math.nan), ("fy", 2.)]:
            rows = list(trajectory())
            rows[0][field] = value
            with self.assertRaises(ValueError):
                analyze(rows)

    def test_loss_or_recenter_invalidates_geometry(self):
        rows = list(trajectory())
        rows[3]["epoch"] = 0
        self.assertIn("invalid_geometry", analyze(rows))
        rows[3].update(epoch=1, state="Hold", valid="0")
        result = analyze(rows)
        self.assertNotIn("orbit", result)
        self.assertEqual(result["losses"], 1)
        self.assertAlmostEqual(result["recovered_s"][0], .1)
        rows[-1].update(state="Locate", valid="0")
        self.assertTrue(analyze(rows)["still_lost"])

    def test_linear_and_cross_errors(self):
        rows = list(trajectory(spin=True))[:5]
        for row, x in zip(rows, [0, .3, .6, .3, 0]):
            row.update(x=x, raw_x=x*.9)
        rows[2]["y"] = .01
        result = analyze(rows, "x", [0, .1, .2, .3, .4])
        self.assertAlmostEqual(result["marks"][2]["cross_cm"], 1)
        self.assertAlmostEqual(result["raw_marks"][2]["error_cm"], 6)

    def test_duplicate_unity_time_rejected(self):
        rows = list(trajectory())
        rows[1]["time"] = 0
        with self.assertRaises(ValueError):
            analyze(rows)

    def test_duplicate_camera_frames_do_not_double_frequency(self):
        rows = list(trajectory())
        for i, row in enumerate(rows):
            row["frame_ns"] = (i//2+1)*200000000
        self.assertAlmostEqual(analyze(rows)["camera_median_hz"], 5)
        for row in rows:
            row["frame_ns"] = 1
        with self.assertRaises(ValueError):
            analyze(rows)
