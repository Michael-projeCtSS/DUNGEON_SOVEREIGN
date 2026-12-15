using System.Linq;
using DungeonSovereign.UI.Hud;
using UnityEngine;
using UnityEngine.UIElements;

/// CP030 UI-02: pointer over interactive HUD blocks world input; pointer over the field / talking head does not.
public static class U09UiPick
{
    static Vector2 ToScreen(Vector2 panelPos) { float s = Screen.height / 1080f; return new Vector2(panelPos.x * s, Screen.height - panelPos.y * s); }
    public static string Set(string t) { DsHud.Instance.SetTheme(t); return t; }
    public static string Measure()
    {
        var h = DsHud.Instance; if (!h) return "no hud";
        var card = h.Root.Q(className: "ds-hero");
        var btn = h.Root.Q(className: "ds-action");
        var talk = h.Root.Q(className: "ds-talk__box");
        return $"{h.theme}: card {DsHud.PointerOverUi(ToScreen(card.worldBound.center))} button {DsHud.PointerOverUi(ToScreen(btn.worldBound.center))} field {DsHud.PointerOverUi(new Vector2(Screen.width * 0.5f, Screen.height * 0.45f))} talk {DsHud.PointerOverUi(ToScreen(talk.worldBound.center))} (screen {Screen.width}x{Screen.height})";
    }
}
