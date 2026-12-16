using System.Collections.Generic;
using System.Linq;
using DungeonSovereign.UI.Portraits;
using NUnit.Framework;
using UnityEngine;

namespace DungeonSovereign.Tests.EditMode
{
    /// VIS-05: a raid of 40 portraits never renders more than the budget per frame, High priority always renders, and
    /// every visible portrait still refreshes within a few frames; models without eyelids report no blink.
    public sealed class U09PortraitBudgetTests
    {
        [Test]
        public void RaidPortraitsStayWithinRenderBudget()
        {
            var studio = PortraitStudio.Instance;
            var actors = new List<GameObject>();
            int budget = PortraitStudio.renderBudget;
            try
            {
                var handles = new List<PortraitHandle>();
                for (int i = 0; i < 40; i++)
                {
                    var a = GameObject.CreatePrimitive(PrimitiveType.Capsule); a.name = "Raider " + i; actors.Add(a);
                    var h = studio.Acquire(a.transform, 64);
                    h.Priority = i == 0 ? PortraitPriority.High : PortraitPriority.Normal;
                    handles.Add(h);
                }
                var cams = handles.Select(h => studio.transform.Cast<Transform>().First(r => r.name.EndsWith(h.Actor.name)).GetComponentInChildren<Camera>(true)).ToList();
                var seen = new HashSet<int>();
                for (int f = 0; f < 24; f++)
                {
                    studio.Step();
                    Assert.LessOrEqual(studio.RenderingCount, budget, "frame " + f);
                    Assert.IsTrue(cams[0].enabled, "High priority renders every frame");
                    for (int i = 0; i < cams.Count; i++) if (cams[i].enabled) seen.Add(i);
                }
                Assert.AreEqual(40, seen.Count, "every portrait refreshes within 24 frames");
                Assert.IsFalse(handles[1].CanBlink, "a capsule has no eyelids: no fake blink");
                handles[1].SetHealth(0.1f); handles[1].SetCasting(true, Color.cyan); handles[1].SetDead(true);
                studio.Step();
            }
            finally
            {
                PortraitStudio.renderBudget = budget;
                Object.DestroyImmediate(studio.gameObject);
                foreach (var a in actors) Object.DestroyImmediate(a);
            }
        }
    }
}
