using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Dig
{
    /// <summary>
    /// A boulder made of small cells. Tools take material away, the surface is rebuilt block by block ("surface nets": one point per
    /// cell that the surface runs through). Everything is in the rock's own space: the floor is y = 0, the middle x = z = 0.
    /// </summary>
    public class Rock : MonoBehaviour
    {
        public const int NX = 48, NY = 32, NZ = 40, CX = 12, CY = 8, CZ = 10; public const float C = 0.076f; public static readonly Vector3 Origin = new Vector3(-NX * C * 0.5f, -C * 1.5f, -NZ * C * 0.5f);
        const int BX = NX / CX, BY = NY / CY, BZ = NZ / CZ, S = NX * NY * NZ; const byte Iso = 128;
        readonly byte[] d = new byte[S]; readonly float[] soft = new float[S]; readonly Block[] blocks = new Block[BX * BY * BZ]; readonly List<int> dirty = new List<int>(); public Material mat; public float Left { get { return total > 0 ? (float)solid / total : 0f; } } int solid, total;
        class Block { public Mesh mesh; public bool dirty; public MeshRenderer r; }
        static int I(int x, int y, int z) { return x + NX * (y + NY * z); }

        // ------------------------------------------------------------------ making
        public static Rock Create(Transform parent, int seed, Vector3 size, RockKind kind)
        {
            var go = new GameObject("Rock"); go.transform.SetParent(parent, false); var r = go.AddComponent<Rock>(); r.mat = new Material(GameAssets.I.rock); kind.Apply(r.mat); r.Fill(seed, size);
            for (int i = 0; i < r.blocks.Length; i++) { var b = new GameObject("B" + i); b.transform.SetParent(go.transform, false); var m = new Mesh { name = "Block", hideFlags = HideFlags.DontSave }; m.MarkDynamic(); b.AddComponent<MeshFilter>().sharedMesh = m; var mr = b.AddComponent<MeshRenderer>(); mr.sharedMaterial = r.mat; r.blocks[i] = new Block { mesh = m, r = mr }; r.Mark(i); }
            r.Rebuild(999); return r;
        }
        void OnDestroy() { foreach (var b in blocks) if (b != null) Destroy(b.mesh); Destroy(mat); }

        public static float Shape(Vector3 p, Vector3 size, int seed)
        {
            // a box with very round corners, bent by slow noise; positive = inside, in metres
            float n = (Noise(p * 1.15f, seed) - 0.5f) * 0.34f + (Noise(p * 2.9f, seed + 7) - 0.5f) * 0.13f; float ax = Mathf.Abs(p.x) / (size.x * 0.5f), ay = Mathf.Abs(p.y - size.y * 0.46f) / (size.y * 0.54f), az = Mathf.Abs(p.z) / (size.z * 0.5f);
            float k = Mathf.Pow(ax * ax * ax + ay * ay * ay + az * az * az, 1f / 3f); return (1f - k) * Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.5f + n * (0.35f + 0.65f * Mathf.Clamp01(p.y / 0.4f));
        }
        void Fill(int seed, Vector3 size)
        {
            total = 0; for (int z = 0; z < NZ; z++) for (int y = 0; y < NY; y++) for (int x = 0; x < NX; x++)
                    {
                        int i = I(x, y, z); var p = Origin + new Vector3(x, y, z) * C; float s = Shape(p, size, seed); if (y == 0 || x == 0 || z == 0 || x == NX - 1 || y == NY - 1 || z == NZ - 1) s = -1f; if (p.y < 0f) s = Mathf.Min(s, p.y); d[i] = (byte)Mathf.Clamp(128f + s / C * 70f, 0f, 255f); if (d[i] > Iso) total++;
                        // harder and softer layers
                        soft[i] = 0.72f + 0.56f * Noise(new Vector3(p.x * 0.9f, p.y * 4.2f, p.z * 0.9f), seed + 31);
                    }
            solid = total;
        }
        static float Hash(int x, int y, int z, int s) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; } }
        public static float Noise(Vector3 p, int s)
        {
            int x = Mathf.FloorToInt(p.x), y = Mathf.FloorToInt(p.y), z = Mathf.FloorToInt(p.z); float u = p.x - x, v = p.y - y, w = p.z - z; u = u * u * (3f - 2f * u); v = v * v * (3f - 2f * v); w = w * w * (3f - 2f * w);
            float a = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z, s), Hash(x + 1, y, z, s), u), Mathf.Lerp(Hash(x, y + 1, z, s), Hash(x + 1, y + 1, z, s), u), v), b = Mathf.Lerp(Mathf.Lerp(Hash(x, y, z + 1, s), Hash(x + 1, y, z + 1, s), u), Mathf.Lerp(Hash(x, y + 1, z + 1, s), Hash(x + 1, y + 1, z + 1, s), u), v); return Mathf.Lerp(a, b, w);
        }

        // ------------------------------------------------------------------ questions (own space)
        /// <summary>0..255, more than 128 = stone.</summary>
        public float Density(Vector3 p)
        {
            float x = (p.x - Origin.x) / C, y = (p.y - Origin.y) / C, z = (p.z - Origin.z) / C; int a = (int)x, b = (int)y, c = (int)z; if (x < 0f || y < 0f || z < 0f || a >= NX - 1 || b >= NY - 1 || c >= NZ - 1) return 0f; float u = x - a, v = y - b, w = z - c; int i = I(a, b, c); const int Y = NX, Z = NX * NY;
            float q = Mathf.LerpUnclamped(Mathf.LerpUnclamped(d[i], d[i + 1], u), Mathf.LerpUnclamped(d[i + Y], d[i + Y + 1], u), v), r = Mathf.LerpUnclamped(Mathf.LerpUnclamped(d[i + Z], d[i + Z + 1], u), Mathf.LerpUnclamped(d[i + Z + Y], d[i + Z + Y + 1], u), v); return q + (r - q) * w;
        }
        public Vector3 Normal(Vector3 p) { const float e = C * 0.9f; var g = new Vector3(Density(p - new Vector3(e, 0, 0)) - Density(p + new Vector3(e, 0, 0)), Density(p - new Vector3(0, e, 0)) - Density(p + new Vector3(0, e, 0)), Density(p - new Vector3(0, 0, e)) - Density(p + new Vector3(0, 0, e))); return g.sqrMagnitude > 1e-6f ? g.normalized : Vector3.up; }

        /// <summary>Where a ray enters the stone.</summary>
        public bool Hit(Vector3 o, Vector3 dir, out float t)
        {
            var lo = Origin; var hi = Origin + new Vector3(NX - 1, NY - 1, NZ - 1) * C; float a = 0f, b = 99f; t = 0f; for (int k = 0; k < 3; k++) { if (Mathf.Abs(dir[k]) < 1e-6f) { if (o[k] < lo[k] || o[k] > hi[k]) return false; continue; } float x = (lo[k] - o[k]) / dir[k], y = (hi[k] - o[k]) / dir[k]; if (x > y) { float q = x; x = y; y = q; } a = Mathf.Max(a, x); b = Mathf.Min(b, y); } if (a > b) return false;
            const float step = C * 0.55f; for (t = a; t < b; t += step) if (Density(o + dir * t) > Iso) { float u = Mathf.Max(a, t - step), v = t; for (int k = 0; k < 5; k++) { float m = (u + v) * 0.5f; if (Density(o + dir * m) > Iso) v = m; else u = m; } t = v; return true; } return false;
        }

        // ------------------------------------------------------------------ digging
        /// <summary>Takes stone away in a ball; returns how many cells became empty.</summary>
        public int Dig(Vector3 p, float R, float amount, bool all = false)
        {
            var q = (p - Origin) / C; float r = R / C; int x0 = Mathf.Max(1, Mathf.FloorToInt(q.x - r)), x1 = Mathf.Min(NX - 2, Mathf.CeilToInt(q.x + r)), y0 = Mathf.Max(1, Mathf.FloorToInt(q.y - r)), y1 = Mathf.Min(NY - 2, Mathf.CeilToInt(q.y + r)), z0 = Mathf.Max(1, Mathf.FloorToInt(q.z - r)), z1 = Mathf.Min(NZ - 2, Mathf.CeilToInt(q.z + r)); int n = 0; float r2 = r * r; bool any = false;
            for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
                    {
                        float e = (x - q.x) * (x - q.x) + (y - q.y) * (y - q.y) + (z - q.z) * (z - q.z); if (e >= r2) continue; int i = I(x, y, z); byte old = d[i]; if (old == 0) continue; float f = 1f - e / r2; f = f * (2f - f); int now = Mathf.Max(0, old - (all ? (f > 0.25f ? 255 : (int)(f * 700f)) : Mathf.CeilToInt(amount * f * (0.85f + 0.3f * soft[i]) / 1f))); if (now == old) continue; d[i] = (byte)now; any = true; if (old > Iso && now <= Iso) { n++; solid--; }
                    }
            if (any) MarkBox(x0 - 1, y0 - 1, z0 - 1, x1 + 1, y1 + 1, z1 + 1); return n;
        }
        void MarkBox(int x0, int y0, int z0, int x1, int y1, int z1)
        {
            for (int z = Mathf.Max(0, z0 / CZ); z <= Mathf.Min(BZ - 1, z1 / CZ); z++) for (int y = Mathf.Max(0, y0 / CY); y <= Mathf.Min(BY - 1, y1 / CY); y++) for (int x = Mathf.Max(0, x0 / CX); x <= Mathf.Min(BX - 1, x1 / CX); x++) Mark(x + BX * (y + BY * z));
        }
        void Mark(int b) { if (blocks[b] == null || blocks[b].dirty) return; blocks[b].dirty = true; dirty.Add(b); }

        /// <summary>Loose lumps that hang in the air fall apart; their places are returned for the dust.</summary>
        static readonly int[] queue = new int[S]; static readonly byte[] seen = new byte[S];
        public int Loose(List<Vector3> at)
        {
            System.Array.Clear(seen, 0, S); int h = 0, t = 0; for (int z = 0; z < NZ; z++) for (int x = 0; x < NX; x++) for (int y = 1; y < 4; y++) { int i = I(x, y, z); if (d[i] > Iso && seen[i] == 0) { seen[i] = 1; queue[t++] = i; } }
            const int Y = NX, Z = NX * NY; while (h < t) { int i = queue[h++]; Try(i - 1, ref t); Try(i + 1, ref t); Try(i - Y, ref t); Try(i + Y, ref t); Try(i - Z, ref t); Try(i + Z, ref t); }
            int n = 0; for (int i = 0; i < S; i++) if (d[i] > Iso && seen[i] == 0) { n++; solid--; int x = i % NX, y = i / NX % NY, z = i / Z; if (n % 26 == 1 && at.Count < 14) at.Add(Origin + new Vector3(x, y, z) * C); d[i] = 0; for (int k = -1; k <= 1; k += 2) { Fade(i + k); Fade(i + k * Y); Fade(i + k * Z); } MarkBox(x - 1, y - 1, z - 1, x + 1, y + 1, z + 1); } return n;
        }
        void Try(int i, ref int t) { if (i >= 0 && i < S && d[i] > Iso && seen[i] == 0) { seen[i] = 1; queue[t++] = i; } }
        void Fade(int i) { if (i >= 0 && i < S && d[i] <= Iso) d[i] = 0; }

        // ------------------------------------------------------------------ surface
        static readonly List<Vector3> vs = new List<Vector3>(4000), ns = new List<Vector3>(4000); static readonly List<int> ts = new List<int>(12000); static readonly int[] at = new int[(CX + 2) * (CY + 2) * (CZ + 2)];
        public void Rebuild(int most) { while (dirty.Count > 0 && most-- > 0) { int b = dirty[0]; dirty.RemoveAt(0); blocks[b].dirty = false; Build(b); } }
        public bool Waiting { get { return dirty.Count > 0; } }

        void Build(int b)
        {
            int bx = b % BX * CX, by = b / BX % BY * CY, bz = b / (BX * BY) * CZ; vs.Clear(); ns.Clear(); ts.Clear(); const int W = CX + 2, H = CY + 2, Y = NX, Z = NX * NY; for (int i = 0; i < at.Length; i++) at[i] = -1;
            for (int z = -1; z < CZ; z++) for (int y = -1; y < CY; y++) for (int x = -1; x < CX; x++)
                    {
                        int gx = bx + x, gy = by + y, gz = bz + z; if (gx < 0 || gy < 0 || gz < 0 || gx >= NX - 1 || gy >= NY - 1 || gz >= NZ - 1) continue; int i = I(gx, gy, gz);
                        int a0 = d[i], a1 = d[i + 1], a2 = d[i + Y], a3 = d[i + Y + 1], a4 = d[i + Z], a5 = d[i + Z + 1], a6 = d[i + Z + Y], a7 = d[i + Z + Y + 1]; int m = (a0 > Iso ? 1 : 0) | (a1 > Iso ? 2 : 0) | (a2 > Iso ? 4 : 0) | (a3 > Iso ? 8 : 0) | (a4 > Iso ? 16 : 0) | (a5 > Iso ? 32 : 0) | (a6 > Iso ? 64 : 0) | (a7 > Iso ? 128 : 0); if (m == 0 || m == 255) continue;
                        float px = 0f, py = 0f, pz = 0f; int c = 0; E(a0, a1, 0, 0, 0, 0, ref px, ref py, ref pz, ref c); E(a2, a3, 0, 0, 1, 0, ref px, ref py, ref pz, ref c); E(a4, a5, 0, 0, 0, 1, ref px, ref py, ref pz, ref c); E(a6, a7, 0, 0, 1, 1, ref px, ref py, ref pz, ref c); E(a0, a2, 1, 0, 0, 0, ref px, ref py, ref pz, ref c); E(a1, a3, 1, 1, 0, 0, ref px, ref py, ref pz, ref c); E(a4, a6, 1, 0, 0, 1, ref px, ref py, ref pz, ref c); E(a5, a7, 1, 1, 0, 1, ref px, ref py, ref pz, ref c); E(a0, a4, 2, 0, 0, 0, ref px, ref py, ref pz, ref c); E(a1, a5, 2, 1, 0, 0, ref px, ref py, ref pz, ref c); E(a2, a6, 2, 0, 1, 0, ref px, ref py, ref pz, ref c); E(a3, a7, 2, 1, 1, 0, ref px, ref py, ref pz, ref c);
                        float k = 1f / c; at[x + 1 + W * (y + 1 + H * (z + 1))] = vs.Count; vs.Add(Origin + new Vector3(gx + px * k, gy + py * k, gz + pz * k) * C); var g = new Vector3(a0 + a2 + a4 + a6 - a1 - a3 - a5 - a7, a0 + a1 + a4 + a5 - a2 - a3 - a6 - a7, a0 + a1 + a2 + a3 - a4 - a5 - a6 - a7); ns.Add(g.sqrMagnitude > 0.01f ? g.normalized : Vector3.up);
                    }
            for (int z = 0; z < CZ; z++) for (int y = 0; y < CY; y++) for (int x = 0; x < CX; x++)
                    {
                        int gx = bx + x, gy = by + y, gz = bz + z; if (gx < 1 || gy < 1 || gz < 1 || gx >= NX - 1 || gy >= NY - 1 || gz >= NZ - 1) continue; int i = I(gx, gy, gz), q = x + 1 + W * (y + 1 + H * (z + 1)); bool s = d[i] > Iso;
                        if (s != d[i + 1] > Iso) Quad(at[q], at[q - W], at[q - W - W * H], at[q - W * H], s); if (s != d[i + Y] > Iso) Quad(at[q], at[q - W * H], at[q - W * H - 1], at[q - 1], s); if (s != d[i + Z] > Iso) Quad(at[q], at[q - 1], at[q - 1 - W], at[q - W], s);
                    }
            var me = blocks[b].mesh; me.Clear(); blocks[b].r.enabled = ts.Count > 0; if (ts.Count == 0) return; me.SetVertices(vs); me.SetNormals(ns); me.SetTriangles(ts, 0, false); me.bounds = new Bounds(Origin + new Vector3(bx + CX * 0.5f, by + CY * 0.5f, bz + CZ * 0.5f) * C, new Vector3(CX + 2, CY + 2, CZ + 2) * C);
        }
        static void E(int a, int b, int axis, int x, int y, int z, ref float px, ref float py, ref float pz, ref int c) { if (a > Iso == b > Iso) return; float t = (Iso - a + 0.001f) / (b - a); if (axis == 0) { px += t; py += y; pz += z; } else if (axis == 1) { px += x; py += t; pz += z; } else { px += x; py += y; pz += t; } c++; }
        static void Quad(int a, int b, int c, int e, bool s) { if (a < 0 || b < 0 || c < 0 || e < 0) return; if (s) { ts.Add(a); ts.Add(b); ts.Add(c); ts.Add(a); ts.Add(c); ts.Add(e); } else { ts.Add(a); ts.Add(c); ts.Add(b); ts.Add(a); ts.Add(e); ts.Add(c); } }
        public void Shown(bool on) { foreach (var b in blocks) b.r.forceRenderingOff = !on; }
    }

    /// <summary>Colours of the layers.</summary>
    public class RockKind
    {
        public string id; public Color a, b, c, e; public float glow; static Color H(string s) { Color x; ColorUtility.TryParseHtmlString(s, out x); return x; }
        static RockKind K(string id, string a, string b, string c, string e, float glow = 0f) { return new RockKind { id = id, a = H(a), b = H(b), c = H(c), e = H(e), glow = glow }; }
        public static readonly RockKind[] All = { K("sand", "#CFA070", "#B98656", "#DDB88A", "#7A4E36"), K("clay", "#BC6E50", "#A2583E", "#D08A68", "#6E3426"), K("slate", "#7C86A0", "#68718C", "#99A3B9", "#454C64"), K("moss", "#B5A27A", "#949C66", "#CBBB93", "#5E6B40"), K("lime", "#DDD0B0", "#C8B792", "#EEE4CA", "#9C8460"), K("violet", "#8E78AE", "#78639C", "#AB97C6", "#4E3C72"), K("lava", "#5A4E58", "#483E48", "#6E606C", "#FF7A2E", 1f), K("ice", "#A9D3E6", "#8CBDD8", "#CBE8F4", "#6C9CC0") };
        public static RockKind Get(string id) { foreach (var k in All) if (k.id == id) return k; return All[0]; }
        public Color Dust { get { return Color.Lerp(a, c, 0.4f); } }
        public void Apply(Material m) { m.SetColor("_A", a); m.SetColor("_B", b); m.SetColor("_C", c); m.SetColor("_E", e); m.SetFloat("_Lava", glow); m.SetTexture("_Noise", GameAssets.I.noise); }
    }
}
