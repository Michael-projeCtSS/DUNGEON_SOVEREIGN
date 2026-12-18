using NUnit.Framework;
using DungeonSovereign.Architect.View;
using DungeonSovereign.Combat;

namespace DungeonSovereign.Tests.EditMode
{
    public class ExpeditionExitTests
    {
        [TestCase(CombatOutcome.Wipe, 1, 3, true)]
        [TestCase(CombatOutcome.Wipe, 2, 3, true)]
        [TestCase(CombatOutcome.Wipe, 3, 3, false)]
        [TestCase(CombatOutcome.Timeout, 1, 1, false)]
        [TestCase(CombatOutcome.Timeout, 1, 2, true)]
        [TestCase(CombatOutcome.Victory, 1, 3, false)]
        [TestCase(CombatOutcome.Running, 1, 3, false)]
        public void RetryOnlyWhenAnotherAttemptExists(CombatOutcome result, int attempt, int limit, bool expected)
            => Assert.AreEqual(expected, ExpeditionExit.RetryAllowed(result, attempt, limit));

        [Test] public void RetreatEndsCaptureWithoutReportingASoftlock()
        {
            Assert.IsTrue(ExpeditionExit.Finished(PartyRunner.Outcome.Retreated));
            Assert.AreNotEqual(PartyRunner.Outcome.Stuck, PartyRunner.Outcome.Retreated);
            Assert.IsFalse(ExpeditionExit.Finished(PartyRunner.Outcome.Running));
            Assert.IsFalse(ExpeditionExit.Finished(PartyRunner.Outcome.NotRun));
        }
    }
}
