"""Run with python -B tools/qa/motion_gate_test.py."""
import unittest
from motion_gate import EXPECTED, STATES, audit


class GateTest(unittest.TestCase):
    def setUp(self):
        self.actor = dict(tag="fixture", controller="controller", bodyMeshes=["body edges3mm 1"],
                          itemsFound=["wand"], frames=[
            dict(cat=c, state=STATES[c], clip=c, t=t, tRead=t, clipLen=1, img="pose.png",
                 floorMinY=-0.05, armTorso=0, thighGap=0, shinGap=0, stretchBadPct=0,
                 items=[dict(name="wand", hand="R", gripDist=0.05, vertCount=3, penMaxDepth=0)])
            for c, t in sorted(EXPECTED)])
        self.first = self.actor["frames"][0]

    def test_limit(self):
        result = audit(self.actor)
        self.assertFalse(result["errors"] or result["failures"])
        self.first["floorMinY"] = -0.051
        self.first["items"][0]["gripDist"] = 0.051
        self.assertEqual(len(audit(self.actor)["failures"]), 2)

    def test_duplicate_replacing_pose(self):
        self.actor["frames"][-1] = self.first
        self.assertEqual(len(audit(self.actor)["errors"]), 2)

    def test_wrong_phase(self):
        self.first["tRead"] = 0
        self.assertTrue(audit(self.actor)["errors"])

    def test_missing_stretch(self):
        self.actor["bodyMeshes"] = ["body edges3mm 0"]
        self.assertEqual(audit(self.actor)["extrema"]["stretchBadPct"], "NOT RUN")

    def test_invalid_sample(self):
        self.first["floorMinY"] = float("nan")
        with self.assertRaises(ValueError):
            audit(self.actor)


if __name__ == "__main__":
    unittest.main()
