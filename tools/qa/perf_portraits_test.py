"""Offline fixtures only. No Unity results."""
import unittest
from perf_portraits import analyze


def fixture():
    for n in (5, 20, 40):
        for f in range(600):
            mask = 1 | (1 << (1 + f % 6) if n > 5 else 0)
            for i in range(6):
                mask |= 1 << (1 + (6 * f + i) % (n - 1))
            yield dict(count=n, frame=f, ms=f+1, mask=mask, msaa4=n,
                       scheduled=mask.bit_count(), rendered=mask.bit_count())


class TestPerf(unittest.TestCase):
    def test_ranks(self):
        results = analyze(fixture())
        self.assertEqual(list(results), [5, 20, 40])
        for r in results.values():
            self.assertEqual((r["p95_ms"], r["p99_ms"]), (570, 594))

    def test_reject(self):
        for changes in (dict(ms="nan"), dict(frame=2), dict(msaa4=0), dict(rendered=9),
                        dict(mask=2, rendered=1, scheduled=1)):
            rows = list(fixture())
            rows[0].update(changes)
            with self.assertRaises(ValueError):
                analyze(iter(rows))
        with self.assertRaises(ValueError):
            analyze(iter(list(fixture())[:-1]))
        rows = list(fixture())
        for row in rows[:24]:
            row.update(mask=1, rendered=1, scheduled=1)
        with self.assertRaisesRegex(ValueError, "starvation"):
            analyze(iter(rows))


if __name__ == "__main__":
    unittest.main()
