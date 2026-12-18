using NUnit.Framework;
using DungeonSovereign.Architect;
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

        [Test] public void FinalReserveUsesAuthoredDependencyNotBossNameOrOrder()
        {
            var layout = new DungeonLayout();
            var boss = new ProgressionNode { kind = NodeKind.Boss, id = "gate" };
            var end = new ProgressionNode { kind = NodeKind.End, unlock = new Condition(ConditionKind.NodeDone, boss.id) };
            layout.progression.nodes.Add(end);
            layout.progression.nodes.Add(boss);
            Assert.IsTrue(ExpeditionRunner.UnlocksFinale(layout, boss));
            end.unlock = new Condition(ConditionKind.AnyNodeDone, "alt", boss.id);
            Assert.IsTrue(ExpeditionRunner.UnlocksFinale(layout, boss));
            end.unlock = new Condition(ConditionKind.NodeDone, "other");
            Assert.IsFalse(ExpeditionRunner.UnlocksFinale(layout, boss));
        }

        [Test] public void FinalReserveIsOptInAndSurvivesPlanCopy()
        {
            var plan = LordPlan.Preset("balanced");
            Assert.IsFalse(plan.reserveFinalWill);
            plan.reserveFinalWill = true;
            Assert.IsTrue(plan.Clone().reserveFinalWill);
        }

        [Test] public void RetreatEndsCaptureWithoutReportingASoftlock()
        {
            Assert.IsTrue(ExpeditionExit.Finished(PartyRunner.Outcome.Retreated));
            Assert.AreNotEqual(PartyRunner.Outcome.Stuck, PartyRunner.Outcome.Retreated);
            Assert.IsFalse(ExpeditionExit.Finished(PartyRunner.Outcome.Running));
            Assert.IsFalse(ExpeditionExit.Finished(PartyRunner.Outcome.NotRun));
        }
    }
}
