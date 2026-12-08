using DungeonSovereign.Cameras;
using UnityEngine;

namespace DungeonSovereign.Dungeon
{
    /// <summary>Review panel for the U04 crypt demo: camera presets, named spots, cutaway and slow orbit.</summary>
    public sealed class DungeonDemoHud : MonoBehaviour
    {
        [System.Serializable]
        public struct Spot { public string name; public Vector3 pivot; public float yaw; }

        public StrategyCameraController cameraController;
        public WallCutaway cutaway;
        public Spot[] spots;
        public bool orbit;
        public float orbitSpeed = 8f;
        public bool showPanel = true;

        void Update()
        {
            if (orbit && cameraController != null) cameraController.yaw += orbitSpeed * Time.unscaledDeltaTime;
        }

        public void GoTo(int i)
        {
            if (cameraController == null || spots == null || i < 0 || i >= spots.Length) return;
            cameraController.pivot = spots[i].pivot; cameraController.yaw = spots[i].yaw;
        }

        void OnGUI()
        {
            if (!showPanel || cameraController == null) return;
            GUILayout.BeginArea(new Rect(10, 10, 230, 420), GUI.skin.box);
            GUILayout.Label("U04 · Krypta (DI-2)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Strateg.")) cameraController.SetView(0);
            if (GUILayout.Button("Taktycz.")) cameraController.SetView(1);
            if (GUILayout.Button("Blisko")) cameraController.SetView(2);
            GUILayout.EndHorizontal();
            if (spots != null)
                for (int i = 0; i < spots.Length; i++)
                    if (GUILayout.Button(spots[i].name)) GoTo(i);
            if (cutaway != null) cutaway.cutaway = GUILayout.Toggle(cutaway.cutaway, $"Ukrywanie ścian ({cutaway.Hidden})");
            orbit = GUILayout.Toggle(orbit, "Powolny obrót kamery");
            GUILayout.Label("WASD przesuw · Q/E obrót · R/F nachylenie · kółko zoom · PPM orbit");
            GUILayout.EndArea();
        }
    }
}
