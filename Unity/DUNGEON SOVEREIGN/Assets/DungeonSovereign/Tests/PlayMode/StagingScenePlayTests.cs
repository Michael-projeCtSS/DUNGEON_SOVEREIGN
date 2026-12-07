using System.Collections;
using DungeonSovereign.Characters;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace DungeonSovereign.Tests.PlayMode
{
    /// <summary>Smoke: the U01 staging scene loads in Play Mode, renders frames and holds four race bodies.</summary>
    public class StagingScenePlayTests
    {
        [UnityTest]
        public IEnumerator RaceLineupLoadsAndRuns()
        {
            var op = SceneManager.LoadSceneAsync("U01_RaceLineup", LoadSceneMode.Single);
            Assert.IsNotNull(op, "Scene U01_RaceLineup missing from build settings");
            while (!op.isDone) yield return null;
            for (int i = 0; i < 60; i++) yield return null;

            var bodies = Object.FindObjectsByType<RaceBaseInstance>();
            Assert.AreEqual(4, bodies.Length, "race bodies in lineup");
            foreach (var b in bodies)
            {
                Assert.IsNotNull(b.definition, b.name);
                Assert.Greater(b.CalculateBounds().size.y, 1.0f, b.name);
            }
            Assert.IsNotNull(Camera.main, "main camera");
            Assert.Greater(Time.frameCount, 60);
            LogAssert.NoUnexpectedReceived();
        }
    }
}
