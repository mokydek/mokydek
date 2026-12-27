using System.Collections.Generic;
using UnityEngine;

namespace Fib
{
    /// <summary>Cuts flat shapes out of paper while the game runs: the ground, the hills, the sky. x right, y up, z away from the viewer.</summary>
    public sealed class Cutter
    {
        public const int Plain = 0, Foil = 1, Glow = 2, Shine = 3, Card = 4, Felt = 5, Tissue = 6;
        readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color32> c = new List<Color32>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> t = new List<int>();
        public bool Empty { get { return v.Count == 0; } }
        static Color Lite(Color a, float k) { return Color.Lerp(a, Color.white, k); }
        void Vert(Vector3 p, Vector3 q, Color col, int kind, float ao) { v.Add(p); n.Add(q); c.Add(col); uv.Add(new Vector2((kind + 0.5f) / 8f, ao)); }

        /// <summary>One sheet: its outline (any direction, no holes), how near its front is, colour, thickness.</summary>
        public Cutter Sheet(IList<Vector2> p, float z, Color col, float th = 0.06f, int kind = Plain, float grad = 0.10f, Color? edge = null, bool sides = true)
        {
            int m = p.Count; if (m < 3) return this; float area = 0f, y0 = 1e9f, y1 = -1e9f; for (int i = 0; i < m; i++) { var a = p[i]; var b = p[(i + 1) % m]; area += a.x * b.y - b.x * a.y; y0 = Mathf.Min(y0, a.y); y1 = Mathf.Max(y1, a.y); }
            bool ccw = area > 0f; int o = v.Count; float h = Mathf.Max(0.05f, y1 - y0); for (int i = 0; i < m; i++) Vert(new Vector3(p[i].x, p[i].y, z), Vector3.back, col, kind, 1f - grad + grad * (p[i].y - y0) / h);
            foreach (int i in Ears(p, ccw)) t.Add(o + i); if (!sides) return this;
            var e = edge ?? Lite(col, 0.42f); int ek = kind == Foil || kind == Glow ? kind : Plain;
            for (int i = 0; i < m; i++) { var a = p[i]; var b = p[(i + 1) % m]; var d = b - a; if (d.sqrMagnitude < 1e-8f) continue; var q = ccw ? new Vector3(d.y, -d.x, 0f) : new Vector3(-d.y, d.x, 0f); Quad4(new Vector3(a.x, a.y, z), new Vector3(b.x, b.y, z), new Vector3(b.x, b.y, z + th), new Vector3(a.x, a.y, z + th), q.normalized, e, ek, 0.92f); }
            return this;
        }
        /// <summary>Four corners in any order round the edge; the normal says which side is seen.</summary>
        public Cutter Quad4(Vector3 a, Vector3 b, Vector3 d, Vector3 e, Vector3 q, Color col, int kind = Plain, float ao = 1f, Color? far = null)
        {
            int o = v.Count; Vert(a, q, col, kind, ao); Vert(b, q, col, kind, ao); Vert(d, q, far ?? col, kind, ao); Vert(e, q, far ?? col, kind, ao); var f = Vector3.Cross(b - a, d - a); if (Vector3.Dot(f, q) >= 0f) { t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3); } else { t.Add(o); t.Add(o + 2); t.Add(o + 1); t.Add(o); t.Add(o + 3); t.Add(o + 2); } return this;
        }
        /// <summary>A flat surface that lies: from x0 to x1, from z0 (near) to z1 (far).</summary>
        public Cutter Floor(float x0, float x1, float y, float z0, float z1, Color near, Color? far = null, int kind = Plain) { return Quad4(new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1), Vector3.up, near, kind, 1f, far); }
        /// <summary>A side wall that looks to the left (-1) or right (1).</summary>
        public Cutter Side(float x, float y0, float y1, float z0, float z1, int dir, Color col) { return Quad4(new Vector3(x, y0, z0), new Vector3(x, y1, z0), new Vector3(x, y1, z1), new Vector3(x, y0, z1), new Vector3(dir, 0f, 0f), col, Plain, 0.9f); }
        /// <summary>A standing sheet whose colour changes from its foot to its top.</summary>
        public Cutter Fade(float x0, float x1, float y0, float y1, float z, Color low, Color high, int kind = Plain) { return Quad4(new Vector3(x0, y0, z), new Vector3(x1, y0, z), new Vector3(x1, y1, z), new Vector3(x0, y1, z), Vector3.back, low, kind, 1f, high); }

        public Mesh Mesh(string name) { var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds(); return m; }
        public Transform Make(string name, Transform parent, float x = 0f, float y = 0f, float z = 0f, Material mat = null, bool shadow = true)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = new Vector3(x, y, z); go.AddComponent<MeshFilter>().sharedMesh = Mesh(name); var r = go.AddComponent<MeshRenderer>(); GameAssets.Dress(r, mat != null ? mat : GameAssets.I.paper); if (!shadow) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<OwnMesh>(); return go.transform;
        }

        // ------------------------------------------------------------------ shapes
        static System.Random R(int seed) { return new System.Random(seed); }
        static float U(System.Random r, float a, float b) { return a + (b - a) * (float)r.NextDouble(); }
        public static List<Vector2> Rect(float x0, float y0, float x1, float y1, float r = 0f, float cut = 0.012f, int seed = 1)
        {
            var l = new List<Vector2>(); var q = R(seed); if (r <= 0f) { l.Add(new Vector2(x0, y0)); l.Add(new Vector2(x1, y0)); l.Add(new Vector2(x1, y1)); l.Add(new Vector2(x0, y1)); } else { r = Mathf.Min(r, Mathf.Min(x1 - x0, y1 - y0) * 0.49f); Vector2[] m = { new Vector2(x1 - r, y0 + r), new Vector2(x1 - r, y1 - r), new Vector2(x0 + r, y1 - r), new Vector2(x0 + r, y0 + r) }; for (int k = 0; k < 4; k++) for (int i = 0; i <= 4; i++) { float a = (-90f + 90f * k + 22.5f * i) * Mathf.Deg2Rad; l.Add(m[k] + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a))); } }
            if (cut > 0f) for (int i = 0; i < l.Count; i++) l[i] += new Vector2(U(q, -cut, cut), U(q, -cut, cut)); return l;
        }
        public static List<Vector2> Ell(float x, float y, float a, float b, int m = 18, float wob = 0f, int seed = 1) { var l = new List<Vector2>(); var q = R(seed); for (int i = 0; i < m; i++) { float t = Mathf.PI * 2f * i / m, k = 1f + U(q, -wob, wob); l.Add(new Vector2(x + a * k * Mathf.Cos(t), y + b * k * Mathf.Sin(t))); } return l; }
        /// <summary>A strip with a wavy upper edge.</summary>
        public static List<Vector2> Wavy(float x0, float x1, float low, float top, float amp, float per, int seed, float step = 0.35f)
        {
            var l = new List<Vector2> { new Vector2(x1, low), }; var q = R(seed); float a = U(q, 0f, 9f), b = U(q, 0f, 9f); int m = Mathf.Max(4, Mathf.CeilToInt((x1 - x0) / step)); l.Insert(0, new Vector2(x0, low)); for (int i = m; i >= 0; i--) { float x = x0 + (x1 - x0) * i / m; l.Add(new Vector2(x, top + amp * (0.65f * Mathf.Sin(x * 6.283f / per + a) + 0.35f * Mathf.Sin(x * 6.283f / per * 2.3f + b)))); } return l;
        }
        /// <summary>A strip with a cut lower edge. kind 0 zigzag, 1 scallops, 2 tassels.</summary>
        public static List<Vector2> Fringe(float x0, float x1, float top, float low, float w, int kind, int seed)
        {
            var l = new List<Vector2>(); var q = R(seed); int m = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / w)); w = (x1 - x0) / m; l.Add(new Vector2(x1, top)); l.Add(new Vector2(x0, top)); float h = top - low;
            for (int i = 0; i < m; i++) { float a = x0 + i * w; if (kind == 0) { l.Add(new Vector2(a, top - h * U(q, 0.42f, 0.56f))); l.Add(new Vector2(a + w * U(q, 0.4f, 0.6f), top - h * U(q, 0.82f, 1.08f))); } else if (kind == 1) for (int k = 0; k <= 6; k++) { float t = Mathf.PI * k / 6f; l.Add(new Vector2(a + w * (0.5f - 0.5f * Mathf.Cos(t)), top - h * (0.45f + 0.55f * Mathf.Sin(t)))); } else { l.Add(new Vector2(a + 0.001f, top - h * 0.45f)); l.Add(new Vector2(a + w * 0.12f, top - h * U(q, 0.92f, 1.05f))); l.Add(new Vector2(a + w * 0.74f, top - h * U(q, 0.92f, 1.05f))); l.Add(new Vector2(a + w * 0.86f, top - h * 0.45f)); } }
            l.Add(new Vector2(x1, top - h * 0.45f)); return l;
        }

        // ------------------------------------------------------------------ triangles
        static List<int> Ears(IList<Vector2> p, bool ccw)
        {
            int m = p.Count; var idx = new List<int>(m); for (int i = 0; i < m; i++) idx.Add(ccw ? i : m - 1 - i); var o = new List<int>((m - 2) * 3); int guard = 0, k = 0;
            while (idx.Count > 3 && guard++ < 20000)
            {
                int c = idx.Count; k %= c; int ia = idx[(k + c - 1) % c], ib = idx[k], ic = idx[(k + 1) % c]; Vector2 a = p[ia], b = p[ib], d = p[ic]; float cr = (b.x - a.x) * (d.y - a.y) - (d.x - a.x) * (b.y - a.y); bool ear = cr > 1e-9f; float x0 = Mathf.Min(a.x, Mathf.Min(b.x, d.x)), x1 = Mathf.Max(a.x, Mathf.Max(b.x, d.x));
                if (ear) for (int j = 0; j < c; j++) { int q = idx[j]; if (q == ia || q == ib || q == ic) continue; var z = p[q]; if (z.x < x0 || z.x > x1) continue; if (In(z, a, b, d)) { ear = false; break; } }
                if (ear || Mathf.Abs(cr) <= 1e-9f && guard > c * 3 || guard > 15000) { if (ear || guard > 15000) { o.Add(ia); o.Add(ic); o.Add(ib); } idx.RemoveAt(k); guard = 0; k += 1; } else k++;
            }
            if (idx.Count == 3) { o.Add(idx[0]); o.Add(idx[2]); o.Add(idx[1]); } return o;
        }
        static bool In(Vector2 p, Vector2 a, Vector2 b, Vector2 c) { float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y); return !((d1 < 0f || d2 < 0f || d3 < 0f) && (d1 > 0f || d2 > 0f || d3 > 0f)); }
    }

    /// <summary>Throws the cut mesh away together with its object.</summary>
    public class OwnMesh : MonoBehaviour { void OnDestroy() { var f = GetComponent<MeshFilter>(); if (f != null && f.sharedMesh != null) Destroy(f.sharedMesh); } }
}
