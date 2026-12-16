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
        public void ManyHighPriorityPortraitsStillRespectTheBudget()
        {
            var studio = PortraitStudio.Instance;
            var actors = new List<GameObject>();
            int budget = PortraitStudio.renderBudget;
            try
            {
                PortraitStudio.renderBudget = 8;
                var cams = new List<Camera>();
                for (int i = 0; i < 20; i++)
                {
                    var a = GameObject.CreatePrimitive(PrimitiveType.Capsule); a.name = "High " + i; actors.Add(a);
                    var h = studio.Acquire(a.transform, 64);
                    h.Priority = i < 12 ? PortraitPriority.High : PortraitPriority.Normal;
                    cams.Add(studio.transform.Cast<Transform>().First(r => r.name.EndsWith(a.name)).GetComponentInChildren<Camera>(true));
                }
                var seen = new HashSet<int>();
                for (int f = 0; f < 12; f++)
                {
                    studio.Step();
                    Assert.LessOrEqual(studio.RenderingCount, 8, "frame " + f + ": 12 High portraits must not exceed the cap");
                    Assert.LessOrEqual(cams.Count(c => c.enabled), 8, "enabled cameras, frame " + f);
                    for (int i = 0; i < 12; i++) if (cams[i].enabled) seen.Add(i);
                }
                Assert.AreEqual(12, seen.Count, "every High portrait refreshes in rotation");
            }
            finally
            {
                PortraitStudio.renderBudget = budget;
                Object.DestroyImmediate(studio.gameObject);
                foreach (var a in actors) Object.DestroyImmediate(a);
            }
        }

        [Test]
        public void PortraitHelmetIsAPresentationSetting()
        {
            var studio = PortraitStudio.Instance;
            var actor = new GameObject("Helmeted");
            try
            {
                var helm = GameObject.CreatePrimitive(PrimitiveType.Cube); helm.name = "HELM"; helm.transform.SetParent(actor.transform);
                var hair = GameObject.CreatePrimitive(PrimitiveType.Sphere); hair.name = "HAIR"; hair.transform.SetParent(actor.transform);
                var outfit = actor.AddComponent<DungeonSovereign.Characters.ModularOutfit>();
                outfit.pieces.Add(new DungeonSovereign.Characters.ModularOutfit.Piece { id = "HELM", slot = DungeonSovereign.Characters.EquipmentSlot.Head, renderer = helm.GetComponent<Renderer>(), hides = new[] { hair.GetComponent<Renderer>() } });
                outfit.Apply();
                var h = studio.Acquire(actor.transform, 64);
                var clone = studio.transform.Cast<Transform>().First(r => r.name.EndsWith(actor.name)).Find("Clone");
                Assert.IsTrue(clone.Find("HELM").GetComponent<Renderer>().enabled);
                Assert.IsFalse(clone.Find("HAIR").GetComponent<Renderer>().enabled, "helmet hides the hair");
                h.SetHelmetVisible(false);
                Assert.IsFalse(clone.Find("HELM").GetComponent<Renderer>().enabled, "portrait without helmet");
                Assert.IsTrue(clone.Find("HAIR").GetComponent<Renderer>().enabled, "hair shown when the helmet is hidden");
                Assert.IsTrue(helm.GetComponent<Renderer>().enabled, "the world actor keeps its helmet");
                Assert.IsTrue(outfit.IsEquipped("HELM"));
            }
            finally
            {
                Object.DestroyImmediate(studio.gameObject);
                Object.DestroyImmediate(actor);
            }
        }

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
