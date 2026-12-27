using System;
using System.Collections.Generic;
using UnityEngine;

namespace Smith
{
    [Serializable] public class SlotData { public string where; public string[] options; public float[] at; public int Places { get { return at.Length / 4; } } public Vector3 Place(int i) { return Items.U(at[i * 4], at[i * 4 + 1], at[i * 4 + 2]); } }
    /// <summary>One piece as it comes from Blender (export_items.py): per cross-section the finished half widths, thickness, bend.</summary>
    [Serializable]
    public class ItemData
    {
        public string id, sec; public float len, rawL, rawW, rawT, anchor; public float[] l, r, t, off, bend, bow, blade, box; public SlotData[] slots;
        /// <summary>The middle of the finished blade, of the finished piece with everything fitted, and their half sizes (own space of the game: x, height, z).</summary>
        public Vector3 Mid { get { return Items.U((blade[0] + blade[1]) * 0.5f, (blade[2] + blade[3]) * 0.5f, 0f); } } public Vector2 Half { get { return new Vector2((blade[1] - blade[0]) * 0.5f, (blade[3] - blade[2]) * 0.5f); } }
        public Vector3 BoxMid { get { return Items.U((box[0] + box[1]) * 0.5f, (box[2] + box[3]) * 0.5f, 0f); } } public Vector2 BoxHalf { get { return new Vector2((box[1] - box[0]) * 0.5f, (box[3] - box[2]) * 0.5f); } }
    }
    [Serializable] public class ItemList { public ItemData[] items; }

    public static class Items
    {
        static Dictionary<string, ItemData> list;
        /// <summary>Blender (x right, y away, z up) becomes Unity.</summary>
        public static Vector3 U(float x, float y, float z) { return new Vector3(-x, z, -y); }
        public static ItemData Get(string id) { if (list == null) { list = new Dictionary<string, ItemData>(); foreach (var q in JsonUtility.FromJson<ItemList>(GameAssets.I.itemInfo.text).items) list[q.id] = q; } ItemData d; return list.TryGetValue(id, out d) ? d : null; }

        static readonly Dictionary<string, Mesh> done = new Dictionary<string, Mesh>();
        /// <summary>The finished blade as one mesh, made once.</summary>
        public static Mesh Blade(ItemData d) { Mesh m; if (done.TryGetValue(d.id, out m) && m != null) return m; var s = new Strip(d); s.Set(1f); s.Compute(); m = new Mesh { name = "Blade_" + d.id, hideFlags = HideFlags.DontSave }; s.Fill(m, null, null, 0f); done[d.id] = m; return m; }

        /// <summary>A finished piece with its fittings; the middle of everything is at the origin, it lies flat.</summary>
        public static GameObject Make(ItemData d, int kind, int[] parts, Transform parent)
        {
            var root = new GameObject("Item_" + d.id); root.transform.SetParent(parent, false); var body = new GameObject("Body").transform; body.SetParent(root.transform, false); body.localPosition = -d.BoxMid; var b = new GameObject("Blade"); b.transform.SetParent(body, false); b.AddComponent<MeshFilter>().sharedMesh = Blade(d); b.AddComponent<MeshRenderer>().sharedMaterial = MetalKind.Get(kind).Mat();
            for (int i = 0; i < d.slots.Length; i++) Fit(d, i, parts != null && i < parts.Length ? parts[i] : 0, body); return root;
        }
        /// <summary>Puts one choice into a slot; returns what was made.</summary>
        public static List<GameObject> Fit(ItemData d, int slot, int choice, Transform body)
        {
            var l = new List<GameObject>(); var s = d.slots[slot]; for (int k = 0; k < s.Places; k++) { var g = GameAssets.Spawn("Gear_" + s.options[Mathf.Clamp(choice, 0, s.options.Length - 1)], body); g.transform.localPosition = s.Place(k); g.transform.localRotation = Quaternion.identity; foreach (var r in g.GetComponentsInChildren<Renderer>()) r.sharedMaterial = GameAssets.I.toy; l.Add(g); } return l;
        }
        /// <summary>The choices of a piece are saved as one number.</summary>
        public static int Pack(int[] p) { int v = 0; for (int i = p.Length - 1; i >= 0; i--) v = v * 4 + p[i]; return v; }
        public static int[] Unpack(int v, int n) { var p = new int[n]; for (int i = 0; i < n; i++) { p[i] = v % 4; v /= 4; } return p; }
    }

    /// <summary>
    /// The metal: a strip whose cross-sections know how far they are forged on the left and on the right (0 = raw bar, 1 = finished).
    /// Width, thickness and length follow from that, and the line of the strip is bent section by section, so that a bar really curls up into a horseshoe.
    /// </summary>
    public class Strip
    {
        public const int N = 72, P = 12; static readonly float[] Y = { 1f, 0.8f, 0.36f, 0f, -0.36f, -0.8f, -1f }; static readonly int[] J = { 0, 1, 2, 3, 4, 5, 6, 5, 4, 3, 2, 1 };
        public readonly ItemData d; public readonly float[] kl = new float[N + 1], kr = new float[N + 1], arc = new float[N + 1], ang = new float[N + 1]; public readonly Vector2[] c = new Vector2[N + 1]; readonly Vector3[] ring = new Vector3[(N + 1) * P]; readonly bool round; readonly int sec;
        public static int Verts { get { return (N + 1) * P * 2 + P * 2; } }
        public Strip(ItemData d) { this.d = d; round = d.sec == "round"; sec = d.sec == "bar" ? 0 : round ? 1 : d.sec == "wedge" ? 2 : d.sec == "blade" ? 3 : 4; }
        public void Set(float k) { for (int i = 0; i <= N; i++) kl[i] = kr[i] = k; }
        public float K(int i) { return (kl[i] + kr[i]) * 0.5f; }
        public float Done { get { float s = 0f; for (int i = 0; i <= N; i++) s += kl[i] + kr[i]; return s / (2f * (N + 1)); } }

        /// <summary>Relative half thickness across the strip.</summary>
        float Height(int j, float k)
        {
            float y = Y[j], a = Mathf.Abs(y), bar = a < 0.99f ? 1f : 0.72f, f; if (sec == 0) f = a < 0.99f ? 1f : 0.62f; else if (sec == 1) f = Mathf.Sqrt(Mathf.Max(0f, 1f - a * a * 0.92f)); else if (sec == 2) f = a < 0.99f ? 1f : 0.70f; else if (sec == 3) f = a > 0.2f ? 1f - a * 0.93f : 0.86f; else f = y > 0.99f ? 0.10f : y > 0.7f ? 0.55f : a < 0.99f ? 1f : 0.85f; return Mathf.Lerp(bar, f, k);
        }

        public void Compute()
        {
            float a = 0f; var p = Vector2.zero; c[0] = p; ang[0] = 0f; arc[0] = 0f;
            for (int i = 0; i < N; i++) { float k = (kl[i] + kr[i] + kl[i + 1] + kr[i + 1]) * 0.25f, ds = Mathf.Lerp(d.rawL, d.len, k) / N, da = (d.bend[i] + d.bend[i + 1]) * 0.5f * k; a += da * 0.5f; p += new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * ds; a += da * 0.5f; c[i + 1] = p; ang[i + 1] = a; arc[i + 1] = arc[i] + ds; }
            int q = Mathf.RoundToInt(d.anchor * N); var o = c[q]; float ao = ang[q], co = Mathf.Cos(-ao), si = Mathf.Sin(-ao); for (int i = 0; i <= N; i++) { var v = c[i] - o; c[i] = new Vector2(v.x * co - v.y * si, v.x * si + v.y * co); ang[i] -= ao; }
            for (int i = 0; i <= N; i++)
            {
                float u = (float)i / N, e = u < 0.03f ? 0.8f + 0.2f * u / 0.03f : u > 0.97f ? 0.8f + 0.2f * (1f - u) / 0.03f : 1f, k = K(i), l = Mathf.Lerp(d.rawW * e, d.l[i], kl[i]), r = Mathf.Lerp(d.rawW * e, d.r[i], kr[i]), t = Mathf.Lerp(d.rawT, d.t[i], k), off = d.off[i] * k, ca = Mathf.Cos(ang[i]), sa = Mathf.Sin(ang[i]);
                for (int m = 0; m < P; m++) { int j = J[m]; float y = Y[j], w = (y > 0f ? l : r) * y + off, b = -d.bow[i] * k * y * y, h = t * Height(j, k) * (m <= 6 ? 1f : -1f); if (j == 0 || j == 6) h = 0f; ring[i * P + m] = Items.U(c[i].x - sa * w + ca * b, c[i].y + ca * w + sa * b, h); }
            }
        }

        static Vector3[] v, n; static int[] tri;
        /// <summary>Writes the present shape into a mesh. dirt = scale per section and point, glow = fresh blows per section (both optional).</summary>
        public void Fill(Mesh mesh, float[] dirt, float[] glow, float rough)
        {
            int V = Verts; if (v == null) { v = new Vector3[V]; n = new Vector3[V]; }
            for (int i = 0; i <= N; i++) for (int m = 0; m < P; m++)
                {
                    int m1 = (m + 1) % P, o = (i * P + m) * 2, i0 = Mathf.Max(0, i - 1), i1 = Mathf.Min(N, i + 1); var a = ring[i * P + m]; var b = ring[i * P + m1]; var du = ring[i1 * P + m] + ring[i1 * P + m1] - ring[i0 * P + m] - ring[i0 * P + m1]; var dv = b - a; var q = Vector3.Cross(dv, du); float L = q.magnitude; q = L > 1e-9f ? q / L : Vector3.up; v[o] = a; v[o + 1] = b; n[o] = n[o + 1] = q;
                }
            if (round) for (int i = 0; i <= N; i++) for (int m = 0; m < P; m++) { int o = (i * P + m) * 2, p = (i * P + (m + P - 1) % P) * 2 + 1; var q = (n[o] + n[p]).normalized; n[o] = q; n[p] = q; }
            int C = (N + 1) * P * 2; for (int e = 0; e < 2; e++) { int i = e == 0 ? 0 : N; var dir = Items.U(Mathf.Cos(ang[i]), Mathf.Sin(ang[i]), 0f) * (e == 0 ? -1f : 1f); for (int m = 0; m < P; m++) { v[C + e * P + m] = ring[i * P + m]; n[C + e * P + m] = dir; } }
            if (rough > 0f) for (int i = 0; i < C; i++) { int s = i / (P * 2); float k = 1f - Mathf.Abs(2f * K(s) - 1f); if (k > 0.02f) v[i] += n[i] * ((((s * 37 + (i % (P * 2) + 1) / 2 * 91) & 31) / 31f - 0.5f) * rough * k); }
            if (tri == null)
            {
                var t = new List<int>(); for (int i = 0; i < N; i++) for (int m = 0; m < P; m++) { int a = (i * P + m) * 2, b = a + 1, a1 = a + P * 2, b1 = a1 + 1; t.Add(a); t.Add(b); t.Add(a1); t.Add(b); t.Add(b1); t.Add(a1); } for (int m = 1; m < P - 1; m++) { t.Add(C); t.Add(C + m + 1); t.Add(C + m); t.Add(C + P); t.Add(C + P + m); t.Add(C + P + m + 1); }
                tri = t.ToArray(); float vol = 0f; for (int i = 0; i < tri.Length; i += 3) vol += Vector3.Dot(v[tri[i]], Vector3.Cross(v[tri[i + 1]], v[tri[i + 2]])); if (vol < 0f) for (int i = 0; i < tri.Length; i += 3) { int x = tri[i + 1]; tri[i + 1] = tri[i + 2]; tri[i + 2] = x; }
            }
            // outward normals: the top of the strip has to look up
            if (n[(N / 2 * P + 2) * 2].y < 0f) for (int i = 0; i < C; i++) n[i] = -n[i];
            bool first = mesh.vertexCount != V; if (first) mesh.Clear(); mesh.SetVertices(v); mesh.SetNormals(n); Colors(mesh, dirt, glow); if (first) mesh.SetTriangles(tri, 0); mesh.RecalculateBounds();
        }
        static Color32[] col;
        public void Colors(Mesh mesh, float[] dirt, float[] glow)
        {
            if (col == null) col = new Color32[Verts]; int C = (N + 1) * P * 2; for (int i = 0; i < Verts; i++) { int s, m; if (i < C) { s = i / (P * 2); int f = i % (P * 2); m = (f / 2 + (f & 1)) % P; } else { s = i - C < P ? 0 : N; m = (i - C) % P; } col[i] = new Color32((byte)(glow != null ? Mathf.Clamp01(glow[s]) * 255f : 0f), (byte)(i * 97 % 256), (byte)(K(s) * 255f), (byte)(dirt != null ? dirt[s * P + m] * 255f : 0f)); } mesh.SetColors(col);
        }
        /// <summary>A point of the surface (section, place around it).</summary>
        public Vector3 Point(int i, int m) { return ring[i * P + m]; }
    }

    /// <summary>What the blade is made of. The first one is steel; the others are rare.</summary>
    public class MetalKind
    {
        public string id, ru, en; public Color light, dark, glow; public float metal = 1f, shine = 1f, pay = 1f;
        static Color H(string s) { Color c; ColorUtility.TryParseHtmlString(s, out c); return c; }
        public static readonly MetalKind[] All =
        {
            new MetalKind { id = "steel", ru = "Сталь", en = "Steel", light = H("#CBD8EA"), dark = H("#56627F"), metal = 0.85f },
            new MetalKind { id = "gold", ru = "Золото", en = "Gold", light = H("#FFD04D"), dark = H("#A85A12"), pay = 2f },
            new MetalKind { id = "ice", ru = "Лёд", en = "Ice", light = H("#C4F1FF"), dark = H("#3E93D2"), glow = H("#1C5078"), metal = 0.6f, pay = 1.5f },
            new MetalKind { id = "copper", ru = "Медь", en = "Copper", light = H("#FF9E6B"), dark = H("#8E3216"), pay = 1.6f },
            new MetalKind { id = "violet", ru = "Аметист", en = "Amethyst", light = H("#D5A8FF"), dark = H("#5A2FB0"), glow = H("#2E1258"), metal = 0.7f, pay = 1.8f },
            new MetalKind { id = "dragon", ru = "Драконья сталь", en = "Dragon steel", light = H("#FF6A5A"), dark = H("#4A0B18"), glow = H("#5A0A08"), metal = 0.8f, pay = 2.2f },
        };
        public static MetalKind Get(int i) { return All[Mathf.Clamp(i, 0, All.Length - 1)]; }
        Material mat; public Material Mat() { if (mat != null) return mat; mat = new Material(GameAssets.I.metal); Apply(mat); return mat; }
        public void Apply(Material m) { m.SetColor("_Light", light); m.SetColor("_Dark", dark); m.SetColor("_Glow", glow); m.SetFloat("_Metal", metal); m.SetFloat("_Gloss", shine); m.SetTexture("_Noise", GameAssets.I.noise); }
    }
}
