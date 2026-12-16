using System.Collections.Generic;
using DungeonSovereign.Combat;
using DungeonSovereign.UI.Portraits;
using UnityEngine;
using UnityEngine.UIElements;

namespace DungeonSovereign.UI.Hud
{
    /// <summary>
    /// Roadmap UI-02: shared HUD components (UI Toolkit). Pure presentation: look comes only from USS classes of the active
    /// theme (frames, colours, sizes), values come from <see cref="HudModel"/>. Changing a theme never changes this code.
    /// </summary>
    public static class Ds
    {
        public static VisualElement El(string cls, VisualElement parent = null, PickingMode pick = PickingMode.Ignore)
        {
            var e = new VisualElement { pickingMode = pick };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) e.AddToClassList(c);
            parent?.Add(e);
            return e;
        }

        public static Label Text(string cls, VisualElement parent, string text = "")
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            foreach (var c in cls.Split(' ')) if (c.Length > 0) l.AddToClassList(c);
            parent?.Add(l);
            return l;
        }

        /// <summary>Sets text only when it changed (no layout churn every frame).</summary>
        public static void Set(Label l, string s) { if (l.text != s) l.text = s; }
        public static void Toggle(VisualElement e, string cls, bool on) { if (e.ClassListContains(cls) != on) e.EnableInClassList(cls, on); }
        public static void Show(VisualElement e, bool on) { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.resolvedStyle.display != d || e.style.display != d) e.style.display = d; }
    }

    /// <summary>Bar: frame, background, fill (0..1), optional marks (phase thresholds) and centred label.
    /// Kind classes: hp, hp-foe, hp-boss, res-mana/rage/energy/focus, cast, cast-locked, rep.</summary>
    public sealed class DsBar : VisualElement
    {
        readonly VisualElement fill, marks;
        public readonly Label label;
        float value = -1;

        public DsBar(string kind)
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("ds-bar"); AddToClassList(kind);
            Ds.El("ds-bar__back", this);
            fill = Ds.El("ds-bar__fill", this);
            marks = Ds.El("ds-bar__marks", this);
            Ds.El("ds-bar__frame", this);
            label = Ds.Text("ds-bar__label", this);
        }

        public void SetValue(float v)
        {
            v = Mathf.Clamp01(v);
            if (Mathf.Abs(v - value) < 0.0005f) return;
            value = v;
            fill.style.width = Length.Percent(v * 100f);
        }

        public void SetMarks(IList<float> at)
        {
            if (marks.childCount == at.Count) return;
            marks.Clear();
            foreach (var a in at) { var m = Ds.El("ds-bar__mark", marks); m.style.left = Length.Percent(a * 100f); }
        }
    }

    /// <summary>Cooldown overlay on a portrait: a dark veil that shrinks from the top as the cooldown runs out, seconds
    /// in the middle (whole seconds; tenths only in the last second). Values come from the simulation's ready-at time.</summary>
    public sealed class DsCooldown : VisualElement
    {
        readonly VisualElement veil;
        readonly Label txt;
        float frac = -1;
        public DsCooldown()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("ds-cooldown");
            veil = Ds.El("ds-cooldown__veil", this);
            txt = Ds.Text("ds-cooldown__text", this);
        }

        public void SetValue(float left, float total)
        {
            float f = total > 0 ? Mathf.Clamp01(left / total) : 0;
            Ds.Toggle(this, "is-idle", f <= 0);
            Ds.Set(txt, f <= 0 ? "" : left >= 1 ? Mathf.CeilToInt(left).ToString() : left.ToString("0.0"));
            if (Mathf.Abs(f - frac) > 0.004f) { frac = f; veil.style.height = Length.Percent(f * 100f); }
        }
    }

    /// <summary>Row of status chips (semantic colour per kind, seconds left from the simulation).</summary>
    public sealed class DsStatusRow : VisualElement
    {
        readonly List<Label> chips = new();
        public DsStatusRow() { pickingMode = PickingMode.Ignore; AddToClassList("ds-status-row"); }

        public void Set(IList<HudStatus> states)
        {
            while (chips.Count < states.Count) { var l = Ds.Text("ds-chip", this); chips.Add(l); }
            for (int i = 0; i < chips.Count; i++)
            {
                bool on = i < states.Count;
                Ds.Show(chips[i], on);
                if (!on) continue;
                var s = states[i];
                Ds.Set(chips[i], s.left > 0.5f ? $"{s.label} {Mathf.CeilToInt(s.left)}" : s.label);
                foreach (var k in Kinds) Ds.Toggle(chips[i], "is-" + k, k == s.kind);
            }
        }
        static readonly string[] Kinds = { "stun", "dodge", "curse", "wall", "power", "target" };
    }

    /// <summary>Portrait slot: shows a live RenderTexture from <see cref="PortraitStudio"/> with a still fallback
    /// (class emblem letters) when the actor has no portrait yet.</summary>
    public sealed class DsPortrait : VisualElement
    {
        readonly VisualElement image;
        readonly Label fallback;
        public PortraitHandle Handle { get; private set; }
        Transform bound;

        public DsPortrait(string extra = "")
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("ds-portrait"); if (extra.Length > 0) AddToClassList(extra);
            image = Ds.El("ds-portrait__image", this);
            fallback = Ds.Text("ds-portrait__fallback", this);
            Ds.El("ds-portrait__frame", this);
        }

        public void Bind(Transform actor, string fallbackText, int size = 256)
        {
            Ds.Set(fallback, fallbackText ?? "");
            if (actor == bound && Handle != null && Handle.Valid) return;
            Release();
            bound = actor;
            if (!actor) { image.style.backgroundImage = StyleKeyword.None; Ds.Show(fallback, true); return; }
            Handle = PortraitStudio.Instance.Acquire(actor, size);
            image.style.backgroundImage = Handle != null ? Background.FromRenderTexture(Handle.Texture) : StyleKeyword.None;
            Ds.Show(fallback, Handle == null);
        }

        public void Release()
        {
            if (Handle != null && PortraitStudio.Exists) PortraitStudio.Instance.Release(Handle);
            Handle = null; bound = null;
            image.style.backgroundImage = StyleKeyword.None;
        }
    }

    /// <summary>One party member: portrait, name and spec, HP and resource bars, cast bar, statuses, cooldown radial,
    /// selection and hover. Clicking selects (UI state only; it never commands the world).</summary>
    public sealed class DsHeroCard : VisualElement
    {
        public readonly DsPortrait portrait = new();
        readonly Label name, spec, role;
        readonly DsBar hp = new("hp"), res = new("res-mana"), cast = new("cast");
        readonly DsStatusRow states = new();
        readonly DsCooldown cd = new();
        public int heroId = -1;
        float lastHp = -1;

        public DsHeroCard()
        {
            pickingMode = PickingMode.Position;
            AddToClassList("ds-hero");
            Add(portrait);
            portrait.Add(cd);
            var body = Ds.El("ds-hero__body", this);
            var head = Ds.El("ds-hero__head", body);
            name = Ds.Text("ds-hero__name", head);
            role = Ds.Text("ds-hero__role", head);
            spec = Ds.Text("ds-hero__spec", body);
            body.Add(hp); body.Add(res); body.Add(cast); body.Add(states);
        }

        public void Set(HeroVm h, Transform actor, bool selected, bool speaking)
        {
            heroId = h.id;
            Ds.Set(name, h.name);
            Ds.Set(role, h.role == "Tank" ? "OBROŃCA" : h.role == "Healer" ? "UZDROWICIEL" : "OBRAŻENIA");
            Ds.Set(spec, $"{h.spec} · {h.level}");
            hp.SetValue(h.Pct); Ds.Set(hp.label, h.alive ? $"{h.hp:0} / {h.maxHp:0}" : "POLEGŁ");
            res.SetValue(h.res / h.maxRes);
            foreach (var k in new[] { ResourceKind.Mana, ResourceKind.Rage, ResourceKind.Energy, ResourceKind.Focus })
                Ds.Toggle(res, "res-" + k.ToString().ToLowerInvariant(), k == h.resKind);
            Ds.Show(cast, h.cast != null);
            if (h.cast != null) { cast.SetValue(h.castPct); Ds.Set(cast.label, h.cast); }
            if (h.bossTarget) { var list = new List<HudStatus>(h.states) { new HudStatus { label = "Cel bossa", kind = "target", left = 0 } }; states.Set(list); }
            else states.Set(h.states);
            cd.SetValue(h.cdLeft, h.cdTotal);
            Ds.Toggle(this, "is-dead", !h.alive);
            Ds.Toggle(this, "is-selected", selected);
            Ds.Toggle(this, "is-speaking", speaking);
            Ds.Toggle(this, "is-target", h.bossTarget);
            HudModel.ClassShort.TryGetValue(h.className, out var cls);
            foreach (var c in HudModel.ClassShort.Values) Ds.Toggle(this, "cls-" + c, c == cls);
            portrait.Bind(actor, h.name.Length > 1 ? h.name.Substring(0, 2) : h.name);
            if (portrait.Handle != null)
            {
                portrait.Handle.SetDead(!h.alive);
                portrait.Handle.SetHealth(h.maxHp > 0 ? h.hp / h.maxHp : 1f); portrait.Handle.SetCasting(h.alive && !string.IsNullOrEmpty(h.cast));   // VIS-05
                if (lastHp >= 0 && h.hp < lastHp - h.maxHp * 0.04f) portrait.Handle.Hit();
                portrait.Handle.Priority = speaking || selected ? PortraitPriority.High : PortraitPriority.Normal;
            }
            lastHp = h.hp;
        }
    }

    /// <summary>Boss frame: name, HP with phase marks, phase and enrage line, cast bar (interruptible or not).</summary>
    public sealed class DsBossFrame : VisualElement
    {
        readonly Label title, sub;
        readonly DsBar hp = new("hp-boss"), cast = new("cast");
        public DsBossFrame()
        {
            pickingMode = PickingMode.Position;
            AddToClassList("ds-boss"); AddToClassList("ds-panel");
            title = Ds.Text("ds-boss__title", this);
            Add(hp);
            sub = Ds.Text("ds-boss__sub", this);
            Add(cast);
        }

        public void Set(HudModel m)
        {
            var b = m.boss;
            Ds.Set(title, $"{m.encounter}{(m.attempt > 1 ? $" · próba {m.attempt}" : "")}");
            Ds.Show(hp, b != null); Ds.Show(sub, b != null);
            Ds.Show(cast, b != null && b.cast != null);
            if (b == null) return;
            hp.SetValue(b.Pct); hp.SetMarks(b.phaseMarks);
            Ds.Set(hp.label, $"{b.name}   {b.Pct * 100:0}%");
            Ds.Set(sub, $"{(b.phase != null ? $"faza: {b.phase} · " : "")}{(b.enraged ? "SZAŁ" : $"szał za {b.enrageLeft:0} s")} · walka {m.time:0} s");
            Ds.Toggle(sub, "is-enraged", b.enraged);
            if (b.cast != null)
            {
                cast.SetValue(b.castPct);
                string ab = b.cast.Length > 60 ? b.cast.Substring(0, 58) + "…" : b.cast;
                Ds.Set(cast.label, $"{ab}  {b.castLeft:0.0} s{(b.castInterruptible ? "" : " · nie do przerwania")}");
                Ds.Toggle(cast, "cast-locked", !b.castInterruptible);
            }
        }
    }

    /// <summary>Talking head: live portrait of the speaker, name plate, subtitle and playback progress; visible only
    /// while a line is actually playing, with a short fade (USS transition). Does not pause or block the game.</summary>
    public sealed class DsTalkingHead : VisualElement
    {
        public readonly DsPortrait portrait = new("ds-portrait--large");
        readonly Label speaker, text;
        readonly VisualElement progress;
        readonly VisualElement wave;
        public DsTalkingHead()
        {
            pickingMode = PickingMode.Ignore;
            AddToClassList("ds-talk"); AddToClassList("is-hidden");
            Add(portrait);
            var box = Ds.El("ds-talk__box ds-panel", this);
            speaker = Ds.Text("ds-talk__speaker", box);
            text = Ds.Text("ds-talk__text", box);
            var pb = Ds.El("ds-talk__progress", box);
            progress = Ds.El("ds-talk__progress-fill", pb);
            wave = Ds.El("ds-talk__wave", box);
        }

        public void Set(string who, string line, float pct, float loudness, Transform actor)
        {
            bool on = !string.IsNullOrEmpty(line);
            Ds.Toggle(this, "is-hidden", !on);
            if (!on) { if (portrait.Handle != null) portrait.Handle.Priority = PortraitPriority.Hidden; return; }
            Ds.Set(speaker, who ?? "");
            Ds.Set(text, line);
            progress.style.width = Length.Percent(pct * 100);
            wave.style.scale = new Scale(new Vector3(0.25f + loudness * 1.6f, 1, 1));
            portrait.Bind(actor, who != null && who.Length > 1 ? who.Substring(0, 2) : "", 512);
            if (portrait.Handle != null) { portrait.Handle.Priority = PortraitPriority.High; portrait.Handle.SetSpeaking(loudness); }
        }
    }
}
