using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace DungeonSovereign.Architect
{
    [Serializable]
    public class DungeonSaveFile
    {
        public int formatVersion;
        public string savedUtc;
        public string game = "DungeonSovereign";
        public DungeonLayout layout;
    }

    /// <summary>
    /// Versioned JSON save of a dungeon layout. Each format change adds one migration step (from → from + 1) that fills
    /// or converts the new fields, so older saves load through the whole chain. JsonUtility leaves fields missing from an
    /// old file at their C# defaults; a migration fixes the ones whose default would be wrong.
    /// </summary>
    public static class DungeonSave
    {
        public const int CurrentVersion = 2;

        [Serializable] class Header { public int formatVersion; }

        static readonly Dictionary<int, Action<DungeonSaveFile>> Migrations = new()
        {
            // v0 (U05 prototype before versioning): no instance type, party size or synergy limit stored
            [0] = f => { f.layout.instanceType = InstanceType.Dungeon; if (f.layout.partySize <= 0) f.layout.partySize = 5; if (f.layout.synergyLimit <= 0) f.layout.synergyLimit = 4; },
            // v1 → v2: difficulty offers (D-010 HYBRID) added; Normal is always unlocked and offered
            [1] = f =>
            {
                f.layout.difficulties ??= new List<DifficultyOffer>();
                if (!f.layout.difficulties.Exists(d => d.profile == DifficultyProfile.Normal))
                    f.layout.difficulties.Insert(0, new DifficultyOffer { profile = DifficultyProfile.Normal, unlocked = true, offered = true });
            },
        };

        public static string ToJson(DungeonLayout layout, bool pretty = true) =>
            JsonUtility.ToJson(new DungeonSaveFile { formatVersion = CurrentVersion, savedUtc = DateTime.UtcNow.ToString("o"), layout = layout }, pretty);

        public static DungeonLayout FromJson(string json, out int loadedVersion)
        {
            var header = JsonUtility.FromJson<Header>(json);
            loadedVersion = header?.formatVersion ?? 0;
            if (loadedVersion > CurrentVersion) throw new InvalidDataException($"Zapis w wersji {loadedVersion} jest nowszy niż obsługiwana {CurrentVersion}.");
            var file = JsonUtility.FromJson<DungeonSaveFile>(json);
            if (file?.layout == null) throw new InvalidDataException("Plik nie zawiera układu lochu.");
            for (int v = loadedVersion; v < CurrentVersion; v++)
                if (Migrations.TryGetValue(v, out var m)) m(file);
            file.formatVersion = CurrentVersion;
            Normalize(file.layout);
            return file.layout;
        }

        public static DungeonLayout FromJson(string json) => FromJson(json, out _);

        public static DungeonLayout Clone(DungeonLayout l) => JsonUtility.FromJson<DungeonLayout>(JsonUtility.ToJson(l));

        public static string DefaultFolder => Path.Combine(Application.persistentDataPath, "Dungeons");

        public static string Save(DungeonLayout layout, string path = null)
        {
            path ??= Path.Combine(DefaultFolder, layout.id + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var tmp = path + ".tmp";
            File.WriteAllText(tmp, ToJson(layout));
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);                                   // never leave a half-written save
            return path;
        }

        public static DungeonLayout Load(string path) => FromJson(File.ReadAllText(path));

        /// <summary>Lists JsonUtility may leave null when absent from old files.</summary>
        static void Normalize(DungeonLayout l)
        {
            l.rooms ??= new(); l.channels ??= new(); l.groups ??= new(); l.bosses ??= new(); l.wings ??= new();
            l.technologies ??= new(); l.resources ??= new(); l.loot ??= new();
            l.progression ??= new ProgressionGraph();
            l.progression.nodes ??= new(); l.progression.locks ??= new();
            foreach (var r in l.rooms) { r.customCells ??= new(); r.extraDoorways ??= new(); r.disabledDoorways ??= new(); r.placements ??= new(); }
            foreach (var n in l.progression.nodes) { n.unlock ??= new Condition(); n.groupIds ??= new(); n.bossIds ??= new(); n.activates ??= new(); }
        }
    }

    /// <summary>
    /// Editing session over a layout: every change is a named command with undo and redo. Commands are snapshots of the
    /// layout (small JSON), which keeps undo exact for every kind of edit, including ones added later.
    /// </summary>
    public sealed class ArchitectSession
    {
        public DungeonLayout Layout { get; private set; }
        public readonly ArchitectCatalog catalog;
        readonly List<(string label, string json)> undo = new(), redo = new();
        public int Revision { get; private set; }
        public event Action Changed;
        public const int MaxHistory = 200;

        public ArchitectSession(DungeonLayout layout, ArchitectCatalog cat) { Layout = layout; catalog = cat; }

        public bool CanUndo => undo.Count > 0;
        public bool CanRedo => redo.Count > 0;
        public string UndoLabel => CanUndo ? undo[^1].label : null;
        public string RedoLabel => CanRedo ? redo[^1].label : null;

        /// <summary>Apply a change; when it returns false (rejected) the layout is restored and nothing is recorded.</summary>
        public bool Execute(string label, Func<DungeonLayout, bool> change)
        {
            var before = JsonUtility.ToJson(Layout);
            bool ok;
            try { ok = change(Layout); }
            catch { Layout = JsonUtility.FromJson<DungeonLayout>(before); throw; }
            if (!ok) { Layout = JsonUtility.FromJson<DungeonLayout>(before); return false; }
            undo.Add((label, before)); if (undo.Count > MaxHistory) undo.RemoveAt(0);
            redo.Clear(); Revision++; Changed?.Invoke();
            return true;
        }

        public bool Undo()
        {
            if (!CanUndo) return false;
            var (label, json) = undo[^1]; undo.RemoveAt(undo.Count - 1);
            redo.Add((label, JsonUtility.ToJson(Layout)));
            Layout = JsonUtility.FromJson<DungeonLayout>(json); Revision++; Changed?.Invoke();
            return true;
        }

        public bool Redo()
        {
            if (!CanRedo) return false;
            var (label, json) = redo[^1]; redo.RemoveAt(redo.Count - 1);
            undo.Add((label, JsonUtility.ToJson(Layout)));
            Layout = JsonUtility.FromJson<DungeonLayout>(json); Revision++; Changed?.Invoke();
            return true;
        }

        public void Replace(DungeonLayout layout) { Layout = layout; undo.Clear(); redo.Clear(); Revision++; Changed?.Invoke(); }
    }
}
