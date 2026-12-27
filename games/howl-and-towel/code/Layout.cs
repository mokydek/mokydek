using System.Collections.Generic;
using UnityEngine;

namespace Howl
{
    /// <summary>The floor plan. Everything thinks in the plan (x to the right, y away from the player); P() turns it into the world.</summary>
    public static class Layout
    {
        public const float RoomW = 16f / 3f, RoomY = 9.2f, BackY = 14.8f; public const int Wings = 3;   // A in the middle, B right, C left
        public static readonly float[] X0 = { -8f, 8f, -24f }, X1 = { 8f, 24f, -8f };
        public static readonly Vector2 Entrance = new Vector2(4.3f, 0f), Bus = new Vector2(7.6f, -5.6f), BusDoor = new Vector2(6.65f, -4.5f);
        static readonly Vector2[] line = { new Vector2(-3.72f, 3.02f), new Vector2(-2.70f, 3.58f), new Vector2(-1.68f, 3.64f), new Vector2(-0.66f, 3.64f), new Vector2(0.36f, 3.64f), new Vector2(1.38f, 3.60f), new Vector2(2.38f, 3.40f), new Vector2(3.24f, 2.85f), new Vector2(3.95f, 2.10f), new Vector2(4.40f, 1.15f) };
        public static Vector2 Queue(int i) { return line[Mathf.Clamp(i, 0, line.Length - 1)]; }
        public static int WingOf(int room) { return room / 3; }

        public static Vector3 P(float x, float y, float z = 0f) { return new Vector3(-x, z, -y); }
        public static Vector3 P(Vector2 v, float z = 0f) { return new Vector3(-v.x, z, -v.y); }
        public static Vector2 Flat(Vector3 p) { return new Vector2(-p.x, -p.z); }
        /// <summary>The front of a model turns to this direction of the plan.</summary>
        public static Quaternion Face(Vector2 d) { return d.sqrMagnitude < 0.0001f ? Quaternion.identity : Quaternion.LookRotation(new Vector3(-d.x, 0f, -d.y)); }

        // ------------------------------------------------------------------ what stands in the way
        public class Block { public Vector2 c, h; public bool people; }                             // people: only guests and staff walk around it
        public static readonly List<Block> Blocks = new List<Block>();
        public static Block Add(float x, float y, float hx, float hy, bool people = false) { var b = new Block { c = new Vector2(x, y), h = new Vector2(hx, hy), people = people }; Blocks.Add(b); Grid.Dirty = true; return b; }
        public static void Remove(Block b) { if (b != null && Blocks.Remove(b)) Grid.Dirty = true; }

        /// <summary>Pushes a circle out of everything; returns true if it touched something.</summary>
        public static bool Push(ref Vector2 p, float r)
        {
            bool hit = false;
            for (int k = 0; k < 2; k++) foreach (var b in Blocks)
                {
                    if (b.people) continue; var d = p - b.c; var q = new Vector2(Mathf.Clamp(d.x, -b.h.x, b.h.x), Mathf.Clamp(d.y, -b.h.y, b.h.y)); var e = d - q; float m = e.sqrMagnitude;
                    if (m > 0.000001f) { if (m >= r * r) continue; p = b.c + q + e.normalized * r; hit = true; }
                    else { float ox = b.h.x - Mathf.Abs(d.x), oy = b.h.y - Mathf.Abs(d.y); if (ox < oy) p.x = b.c.x + Mathf.Sign(d.x) * (b.h.x + r); else p.y = b.c.y + Mathf.Sign(d.y) * (b.h.y + r); hit = true; }
                }
            return hit;
        }
    }

    /// <summary>Squares of half a metre and the shortest way over them.</summary>
    public static class Grid
    {
        const float S = 0.5f, OX = -27f, OY = -5f; const int W = 108, H = 42; public static bool Dirty = true;
        static readonly bool[] wall = new bool[W * H]; static readonly float[] cost = new float[W * H]; static readonly int[] from = new int[W * H], mark = new int[W * H]; static int run; static readonly int[] heap = new int[W * H * 2]; static readonly float[] key = new float[W * H * 2]; static int count;

        static Vector2 At(int i) { return new Vector2(OX + (i % W + 0.5f) * S, OY + (i / W + 0.5f) * S); }
        static int Cell(Vector2 p) { return Mathf.Clamp((int)((p.y - OY) / S), 0, H - 1) * W + Mathf.Clamp((int)((p.x - OX) / S), 0, W - 1); }

        static void Rebuild()
        {
            Dirty = false; const float r = 0.30f;
            for (int i = 0; i < wall.Length; i++) { var p = At(i); bool w = false; foreach (var b in Layout.Blocks) if (Mathf.Abs(p.x - b.c.x) < b.h.x + r && Mathf.Abs(p.y - b.c.y) < b.h.y + r) { w = true; break; } wall[i] = w; }
        }

        public static bool Free(Vector2 p) { if (Dirty) Rebuild(); return !wall[Cell(p)]; }
        static bool Line(Vector2 a, Vector2 b) { float d = (b - a).magnitude; int n = Mathf.CeilToInt(d / 0.2f); for (int i = 1; i < n; i++) if (wall[Cell(Vector2.Lerp(a, b, i / (float)n))]) return false; return true; }
        /// <summary>The nearest free square: some goals lie close to a bed.</summary>
        static int Nearest(Vector2 p) { int c = Cell(p); if (!wall[c]) return c; int best = c; float bd = 1e9f; int cx = c % W, cy = c / W; for (int y = Mathf.Max(0, cy - 4); y <= Mathf.Min(H - 1, cy + 4); y++) for (int x = Mathf.Max(0, cx - 4); x <= Mathf.Min(W - 1, cx + 4); x++) { int i = y * W + x; if (wall[i]) continue; float d = (At(i) - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } } return best; }

        static void PushHeap(int i, float k) { int c = count++; while (c > 0) { int p = (c - 1) / 2; if (key[p] <= k) break; heap[c] = heap[p]; key[c] = key[p]; c = p; } heap[c] = i; key[c] = k; }
        static int PopHeap() { int r = heap[0]; count--; if (count > 0) { int i = heap[count]; float k = key[count]; int c = 0; while (true) { int n = c * 2 + 1; if (n >= count) break; if (n + 1 < count && key[n + 1] < key[n]) n++; if (key[n] >= k) break; heap[c] = heap[n]; key[c] = key[n]; c = n; } heap[c] = i; key[c] = k; } return r; }

        /// <summary>Fills the list with corners of the way (without the start). False: there is none, then it goes straight.</summary>
        public static bool Way(Vector2 a, Vector2 b, List<Vector2> way)
        {
            if (Dirty) Rebuild(); way.Clear(); if (Line(a, b) && !wall[Cell(b)]) { way.Add(b); return true; }
            int s = Nearest(a), g = Nearest(b); run++; count = 0; cost[s] = 0f; from[s] = -1; mark[s] = run; PushHeap(s, 0f); var goal = At(g); bool found = false; int guard = 0;
            while (count > 0 && guard++ < 9000)
            {
                int i = PopHeap(); if (i == g) { found = true; break; } int x = i % W, y = i / W; float ci = cost[i];
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dy == 0) continue; int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue; int n = ny * W + nx; if (wall[n]) continue; if (dx != 0 && dy != 0 && (wall[y * W + nx] || wall[ny * W + x])) continue;
                        float c = ci + (dx != 0 && dy != 0 ? 1.414f : 1f); if (mark[n] == run && cost[n] <= c) continue; mark[n] = run; cost[n] = c; from[n] = i; var d = At(n) - goal; d.x = Mathf.Abs(d.x); d.y = Mathf.Abs(d.y); PushHeap(n, c + (Mathf.Max(d.x, d.y) + 0.414f * Mathf.Min(d.x, d.y)) / S);
                    }
            }
            if (!found) { way.Add(b); return false; }
            tmp.Clear(); for (int i = g; i != -1; i = from[i]) tmp.Add(At(i)); tmp.Reverse(); tmp[tmp.Count - 1] = b;
            // straight lines where nothing is in the way
            var p = a; int k = 0; while (k < tmp.Count) { int far = k; for (int j = Mathf.Min(tmp.Count - 1, k + 40); j > k; j--) if (Line(p, tmp[j])) { far = j; break; } way.Add(tmp[far]); p = tmp[far]; k = far + 1; }
            return true;
        }
        static readonly List<Vector2> tmp = new List<Vector2>();
    }
}
