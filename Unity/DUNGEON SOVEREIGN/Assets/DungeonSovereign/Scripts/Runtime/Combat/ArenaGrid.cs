using System;
using System.Collections.Generic;
using UnityEngine;

namespace DungeonSovereign.Combat
{
    /// <summary>
    /// CP027 spatial combat: the fight's floor as a 2D grid (metres, world XZ). Each cell is walkable or not and blocks
    /// line of sight or not (pillars, walls; an abyss is not walkable but does not block sight). Pure data and maths, so
    /// the simulation stays deterministic: the view samples the scene (NavMesh, colliders) once when a fight starts, a
    /// test or a headless strategy run builds an arena from shapes.
    /// </summary>
    public sealed class ArenaGrid
    {
        public const byte Walk = 1, Block = 2;
        public readonly Vector2 origin;            // world XZ of cell (0,0)'s corner
        public readonly float cell;
        public readonly int w, h;
        public readonly byte[] flags;
        public readonly float[] height;            // floor height per cell (view only)

        public ArenaGrid(Vector2 origin, float cell, int w, int h)
        {
            this.origin = origin; this.cell = cell; this.w = w; this.h = h;
            flags = new byte[w * h]; height = new float[w * h];
        }

        /// <summary>A round open arena with optional pillars (headless fights and tests).</summary>
        public static ArenaGrid Open(Vector2 center, float radius, float cell = 0.5f, IEnumerable<(Vector2 c, float r)> pillars = null)
        {
            int n = Mathf.CeilToInt(radius * 2 / cell) + 2;
            var g = new ArenaGrid(center - Vector2.one * (n * cell / 2), cell, n, n);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if ((g.Center(x, y) - center).sqrMagnitude <= radius * radius) g.flags[x + y * n] = Walk;
            if (pillars != null)
                foreach (var (c, r) in pillars)
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                            if ((g.Center(x, y) - c).sqrMagnitude <= r * r) g.flags[x + y * n] = Block;
            return g;
        }

        public Vector2 Center(int x, int y) => origin + new Vector2((x + 0.5f) * cell, (y + 0.5f) * cell);
        public bool Cell(Vector2 p, out int x, out int y)
        {
            x = Mathf.FloorToInt((p.x - origin.x) / cell); y = Mathf.FloorToInt((p.y - origin.y) / cell);
            return x >= 0 && y >= 0 && x < w && y < h;
        }
        public bool Walkable(Vector2 p) => Cell(p, out int x, out int y) && (flags[x + y * w] & Walk) != 0;
        public bool Blocks(Vector2 p) => Cell(p, out int x, out int y) && (flags[x + y * w] & Block) != 0;
        public float Height(Vector2 p) => Cell(p, out int x, out int y) ? height[x + y * w] : 0f;
        public int WalkableCells { get { int n = 0; foreach (var f in flags) if ((f & Walk) != 0) n++; return n; } }

        /// <summary>No pillar or wall between a and b (sampled at half a cell).</summary>
        public bool LineOfSight(Vector2 a, Vector2 b)
        {
            var d = b - a; float len = d.magnitude; if (len < 1e-3f) return true;
            int steps = Mathf.CeilToInt(len / (cell * 0.5f));
            for (int i = 1; i < steps; i++) if (Blocks(a + d * (i / (float)steps))) return false;
            return true;
        }

        /// <summary>Straight walk from a to b stays on walkable cells.</summary>
        public bool WalkLine(Vector2 a, Vector2 b)
        {
            var d = b - a; float len = d.magnitude; if (len < 1e-3f) return Walkable(b);
            int steps = Mathf.CeilToInt(len / (cell * 0.5f));
            for (int i = 1; i <= steps; i++) if (!Walkable(a + d * (i / (float)steps))) return false;
            return true;
        }

        /// <summary>Closest walkable cell centre to p within maxR (rings outward; deterministic order).</summary>
        public bool NearestWalkable(Vector2 p, float maxR, out Vector2 q)
        {
            q = p;
            if (Walkable(p)) return true;
            Cell(p, out int cx, out int cy);
            int R = Mathf.CeilToInt(maxR / cell);
            for (int r = 1; r <= R; r++)
            {
                float best = float.MaxValue; bool found = false;
                for (int y = cy - r; y <= cy + r; y++)
                    for (int x = cx - r; x <= cx + r; x++)
                    {
                        if (Math.Abs(x - cx) != r && Math.Abs(y - cy) != r) continue;
                        if (x < 0 || y < 0 || x >= w || y >= h || (flags[x + y * w] & Walk) == 0) continue;
                        var c = Center(x, y); float d = (c - p).sqrMagnitude;
                        if (d < best) { best = d; q = c; found = true; }
                    }
                if (found) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ A* (8 directions, octile), string-pulled
        int[] gScore; int[] parent; int[] heapIdx; int stamp; int[] seen;
        readonly List<int> heap = new();

        /// <summary>Walkable path from a to b (b snapped to the nearest walkable cell); null when unreachable.</summary>
        public List<Vector2> Path(Vector2 a, Vector2 b, int maxExpand = 12000)
        {
            if (!NearestWalkable(a, 3f, out a) || !NearestWalkable(b, 3f, out b)) return null;
            if (WalkLine(a, b)) return new List<Vector2> { b };
            int n = w * h;
            if (gScore == null) { gScore = new int[n]; parent = new int[n]; heapIdx = new int[n]; seen = new int[n]; }
            stamp++;
            Cell(a, out int ax, out int ay); Cell(b, out int bx, out int by);
            int start = ax + ay * w, goal = bx + by * w;
            heap.Clear();
            Visit(start, 0, -1, bx, by);
            int expanded = 0;
            while (heap.Count > 0)
            {
                int cur = Pop();
                if (cur == goal) break;
                if (++expanded > maxExpand) return null;
                int x = cur % w, y = cur / w;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        int ni = nx + ny * w;
                        if ((flags[ni] & Walk) == 0) continue;
                        if (dx != 0 && dy != 0 && ((flags[x + dx + y * w] & Walk) == 0 || (flags[x + (y + dy) * w] & Walk) == 0)) continue;   // no corner cutting
                        int g = gScore[cur] + (dx != 0 && dy != 0 ? 14 : 10);
                        if (seen[ni] == stamp && g >= gScore[ni]) continue;
                        Visit(ni, g, cur, bx, by);
                    }
            }
            if (seen[goal] != stamp) return null;
            var cells = new List<Vector2>();
            for (int c = goal; c != -1 && c != start; c = parent[c]) cells.Add(Center(c % w, c / w));
            cells.Reverse();
            if (cells.Count > 0) cells[cells.Count - 1] = b;
            // string pulling: keep only the corners a straight walk cannot skip
            var path = new List<Vector2>();
            var from = a; int k = 0;
            while (k < cells.Count)
            {
                int far = k;
                for (int j = cells.Count - 1; j > k; j--) if (WalkLine(from, cells[j])) { far = j; break; }
                path.Add(cells[far]); from = cells[far]; k = far + 1;
            }
            return path;
        }

        void Visit(int i, int g, int from, int bx, int by)
        {
            bool open = seen[i] == stamp && heapIdx[i] >= 0;
            seen[i] = stamp; gScore[i] = g; parent[i] = from;
            int x = i % w, y = i / w, dx = Math.Abs(x - bx), dy = Math.Abs(y - by);
            int f = g + 10 * Math.Max(dx, dy) + 4 * Math.Min(dx, dy);
            if (open) { Remove(i); }
            heap.Add(i); heapIdx[i] = heap.Count - 1; fCache[i] = f; Up(heap.Count - 1);
        }

        int[] fCache => _f ??= new int[w * h];
        int[] _f;

        int Pop()
        {
            int top = heap[0]; heapIdx[top] = -1;
            int last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
            if (heap.Count > 0) { heap[0] = last; heapIdx[last] = 0; Down(0); }
            return top;
        }

        void Remove(int i)
        {
            int k = heapIdx[i]; if (k < 0) return;
            int last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); heapIdx[i] = -1;
            if (k < heap.Count) { heap[k] = last; heapIdx[last] = k; Down(k); Up(k); }
        }

        bool Less(int a, int b) { int fa = fCache[heap[a]], fb = fCache[heap[b]]; return fa < fb || fa == fb && heap[a] < heap[b]; }
        void Swap(int a, int b) { (heap[a], heap[b]) = (heap[b], heap[a]); heapIdx[heap[a]] = a; heapIdx[heap[b]] = b; }
        void Up(int k) { while (k > 0) { int p = (k - 1) / 2; if (!Less(k, p)) break; Swap(k, p); k = p; } }
        void Down(int k)
        {
            while (true)
            {
                int l = 2 * k + 1, r = l + 1, m = k;
                if (l < heap.Count && Less(l, m)) m = l;
                if (r < heap.Count && Less(r, m)) m = r;
                if (m == k) return;
                Swap(k, m); k = m;
            }
        }
    }

    /// <summary>A telegraphed area: a circle or a cone that resolves at a fixed time.</summary>
    public sealed class AreaEffect
    {
        public int id;
        public string ability;
        public int source = -1;
        public bool cone;
        public Vector2 center, dir = Vector2.up;
        public float radius, halfAngle = 180f, start, resolveAt, power;
        public readonly HashSet<int> threatened = new();

        public bool Contains(Vector2 p, float margin = 0f)
        {
            var d = p - center; float m = d.magnitude;
            if (m > radius + margin) return false;
            if (!cone || m < 0.5f) return true;
            return Vector2.Angle(dir, d) <= halfAngle + Mathf.Rad2Deg * margin / Mathf.Max(m, 0.5f);
        }

        /// <summary>The nearest point just outside the area from p (direction away from the centre, or sideways for a cone).</summary>
        public Vector2 Exit(Vector2 p, float clearance)
        {
            var d = p - center; float m = d.magnitude;
            if (!cone)
            {
                var n = m > 0.05f ? d / m : new Vector2(-dir.y, dir.x);
                return center + n * (radius + clearance);
            }
            // a cone: step sideways out of the wedge (the shorter way), or back out of its reach if that is shorter
            var side = new Vector2(-dir.y, dir.x);
            float along = Vector2.Dot(d, dir), across = Vector2.Dot(d, side);
            float edge = Mathf.Tan(halfAngle * Mathf.Deg2Rad) * Mathf.Max(along, 0.5f);
            var sideways = p + side * (Mathf.Sign(across == 0 ? 1 : across) * (edge - Mathf.Abs(across) + clearance));
            var back = center + (m > 0.05f ? d / m : dir) * (radius + clearance);
            return (sideways - p).sqrMagnitude <= (back - p).sqrMagnitude ? sideways : back;
        }
    }
}
