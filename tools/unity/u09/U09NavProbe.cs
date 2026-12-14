using System.Text;
using UnityEngine;
using UnityEngine.AI;
public static class U09NavProbe
{
    public static string Line(float x0, float z0, float x1, float z1, float y, int n)
    {
        var sb = new StringBuilder();
        for (int i = 0; i <= n; i++)
        {
            var p = Vector3.Lerp(new Vector3(x0, y, z0), new Vector3(x1, y, z1), i / (float)n);
            bool ok = NavMesh.SamplePosition(p, out var h, 1.2f, NavMesh.AllAreas);
            var hit = Physics.Raycast(p + Vector3.up * 30, Vector3.down, out var rh, 60) ? $"{rh.collider.name}@{rh.point.y:F1}" : "-";
            sb.AppendLine($"{p.x:F0},{p.z:F0}: nav {(ok ? h.position.y.ToString("F2") : "NO")} ray {hit}");
        }
        return sb.ToString();
    }
}
public static class U09NavPath
{
    public static string Path(float ax, float ay, float az, float bx, float by, float bz)
    {
        UnityEngine.AI.NavMesh.SamplePosition(new UnityEngine.Vector3(ax, ay, az), out var a, 3, -1);
        UnityEngine.AI.NavMesh.SamplePosition(new UnityEngine.Vector3(bx, by, bz), out var b, 3, -1);
        var p = new UnityEngine.AI.NavMeshPath();
        UnityEngine.AI.NavMesh.CalculatePath(a.position, b.position, -1, p);
        return $"{a.position} -> {b.position}: {p.status} " + string.Join(" ", System.Linq.Enumerable.Select(p.corners, c => c.ToString("F1")));
    }
}
