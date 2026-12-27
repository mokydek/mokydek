using System.Collections.Generic;
using UnityEngine;

namespace Dental
{
    /// <summary>One tooth: its place in the jaw and the way between its own space (x across, y back, z towards the tip) and the space of the jaw.</summary>
    public class Tooth
    {
        public bool up; public int k, id; public float x, y, w, h, d, sin, cos; public Shape shape; public bool flat, chip, molar;
        public Tooth(ToothData t, bool up, int k) { this.up = up; this.k = k; id = k + (up ? Teeth.CX : 0); x = t.x; y = t.y; w = t.w; h = t.h; d = Mathf.Min(w * 0.85f, 0.34f); sin = Mathf.Sin(t.yaw); cos = Mathf.Cos(t.yaw); shape = MouthsData.Shapes[t.shape]; flat = shape.id == "crystal"; chip = shape.id == "chip"; molar = shape.id == "molar"; }
        /// <summary>Blender counts x to the right and y away from the player.</summary>
        public Vector3 Jaw(float lx, float ly, float lz) { return new Vector3(-(x + lx * cos - ly * sin), up ? 0.10f - lz : -0.10f + lz, -(y + lx * sin + ly * cos)); }
        public Vector3 Dir(float lx, float ly, float lz) { return new Vector3(-(lx * cos - ly * sin), up ? -lz : lz, -(lx * sin + ly * cos)); }
        public Vector3 Own(Vector3 q) { float a = -q.x - x, b = -q.z - y; return new Vector3(a * cos + b * sin, b * cos - a * sin, up ? 0.10f - q.y : q.y + 0.10f); }
        public Vector3 OwnDir(Vector3 q) { float a = -q.x, b = -q.z; return new Vector3(a * cos + b * sin, b * cos - a * sin, up ? -q.y : q.y); }
        /// <summary>The front of the tooth at this place.</summary>
        public Vector3 Front(float lx, float lz) { float kw, kd, sx, sy; shape.At(lz / h, out kw, out kd, out sx, out sy); return new Vector3(lx, -d * kd * shape.Deep((lx / w - sx) / Mathf.Max(0.02f, kw)) - h * sy, lz); }
        public bool Inside(float lx, float lz) { if (lz < 0f || lz > h) return false; float kw, kd, sx, sy; shape.At(lz / h, out kw, out kd, out sx, out sy); return Mathf.Abs(lx / w - sx) < kw + 0.02f; }
        /// <summary>Turned like the front of the tooth, up is up on the screen.</summary>
        public Quaternion Look { get { return Quaternion.LookRotation(Dir(0f, -1f, 0f), Vector3.up); } }
        public float HoleSize { get { return Mathf.Min(0.135f, w * 0.24f); } }
    }

    /// <summary>
    /// All teeth of a mouth: two meshes, and one small picture that says for every spot how much dirt, foam and water is on it.
    /// </summary>
    public class Teeth
    {
        public const int CX = 12, CW = 48, CH = 64, W = CX * CW, H = 2 * CH; public readonly List<Tooth> all = new List<Tooth>(); public readonly MouthData d; public Transform upT, loT;
        readonly float[] dirt = new float[W * H], foam = new float[W * H], wet = new float[W * H]; readonly byte[] solid = new byte[W * H]; readonly Color32[] px = new Color32[W * H]; public Texture2D tex; float dirt0 = 1f, sumDirt, sumFoam; int spots; bool changed = true;

        public Teeth(MouthData d, bool clean) { this.d = d; for (int i = 0; i < d.up.Length; i++) all.Add(new Tooth(d.up[i], true, i)); for (int i = 0; i < d.lo.Length; i++) all.Add(new Tooth(d.lo[i], false, i)); tex = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = "Teeth", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; Soil(clean); Write(); }
        public Tooth Get(bool up, int k) { return all[up ? k : d.up.Length + k]; }
        Transform T(Tooth t) { return t.up ? upT : loT; }
        public Vector3 World(Tooth t, Vector3 own) { return T(t).TransformPoint(t.Jaw(own.x, own.y, own.z)); }
        public Vector3 Out(Tooth t) { return T(t).TransformDirection(t.Dir(0f, -1f, 0f)); }

        // ------------------------------------------------------------------ the picture: a cell for every tooth
        static float LX(Tooth t, int i) { return ((i + 0.5f) / CW - 0.5f) / 0.94f * 1.1f * t.w; }
        static float LZ(Tooth t, int j) { return (((j + 0.5f) / CH - 0.03f) / 0.94f * 1.08f - 0.04f) * t.h; }
        public static Vector2 UV(Tooth t, float lx, float lz) { return new Vector2((t.k + 0.5f + Mathf.Clamp(lx / (1.1f * t.w), -0.5f, 0.5f) * 0.94f) / CX, ((t.up ? 1f : 0f) + 0.03f + 0.94f * Mathf.Clamp01((lz / t.h + 0.04f) / 1.08f)) / 2f); }
        static int Cell(Tooth t) { return (t.up ? CH * W : 0) + t.k * CW; }

        void Soil(bool clean)
        {
            sumDirt = sumFoam = 0f; spots = 0; int seed = 7; foreach (char c in d.id) seed = seed * 31 + c; float o = seed % 97; foreach (var t in all) { int c0 = Cell(t); for (int j = 0; j < CH; j++) for (int i = 0; i < CW; i++) { float lx = LX(t, i), lz = LZ(t, j); int p = c0 + j * W + i; bool s = t.Inside(lx, lz); solid[p] = (byte)(s ? 1 : 0); float a = Mathf.PerlinNoise(o + t.id * 3.1f + lx * 5.2f, 40f + lz * 5.2f), b = Mathf.PerlinNoise(90f + t.id * 1.7f + lx * 13f, o + lz * 13f), v = clean ? 0f : Mathf.Clamp01(0.62f + 0.85f * (a - 0.42f) + 0.40f * (b - 0.5f) + 0.55f * (0.55f - lz / t.h)); dirt[p] = v; foam[p] = 0f; wet[p] = clean ? 0.6f : 0f; if (s) { sumDirt += v; spots++; } } } dirt0 = Mathf.Max(1f, sumDirt); changed = true;
        }
        /// <summary>Dirt that is still there (0..1); foam that is still there.</summary>
        public float Dirt { get { return Mathf.Clamp01(sumDirt / dirt0); } } public float Foam { get { return Mathf.Clamp01(sumFoam / Mathf.Max(1f, spots) / 0.8f); } }

        /// <summary>Something round of radius R works at this place of the world. mode 0 = brush, 1 = water. Returns how much went away.</summary>
        public float Work(Vector3 at, float R, float amount, int mode)
        {
            float got = 0f; Vector3 qu = upT.InverseTransformPoint(at), ql = loT.InverseTransformPoint(at); float R2 = R * R; foreach (var t in all)
            {
                var c = t.Own(t.up ? qu : ql); if (Mathf.Abs(c.x) > t.w * 0.55f + R || c.z < -R || c.z > t.h + R || c.y < -t.d - R * 1.3f || c.y > t.d + R) continue; int i0 = Mathf.Max(0, Mathf.FloorToInt(((c.x - R) / (1.1f * t.w) * 0.94f + 0.5f) * CW)), i1 = Mathf.Min(CW - 1, Mathf.CeilToInt(((c.x + R) / (1.1f * t.w) * 0.94f + 0.5f) * CW)), j0 = Mathf.Max(0, Mathf.FloorToInt((((c.z - R) / t.h + 0.04f) / 1.08f * 0.94f + 0.03f) * CH)), j1 = Mathf.Min(CH - 1, Mathf.CeilToInt((((c.z + R) / t.h + 0.04f) / 1.08f * 0.94f + 0.03f) * CH)), c0 = Cell(t);
                for (int j = j0; j <= j1; j++)
                {
                    float dz = LZ(t, j) - c.z; for (int i = i0; i <= i1; i++)
                    {
                        float dx = LX(t, i) - c.x, q = (dx * dx + dz * dz) / R2; if (q >= 1f) continue; int p = c0 + j * W + i; float k = amount * (1f - q * q); bool s = solid[p] != 0;
                        if (mode == 0) { float was = dirt[p], now = Mathf.Max(0f, was - k); dirt[p] = now; float f0 = foam[p], f1 = Mathf.Min(1f, f0 + k * 0.85f); foam[p] = f1; if (s) { got += was - now; sumDirt -= was - now; sumFoam += f1 - f0; } }
                        else { float was = foam[p], now = Mathf.Max(0f, was - k); foam[p] = now; wet[p] = Mathf.Min(1f, wet[p] + k); if (s) { got += was - now; sumFoam -= was - now; } }
                    }
                }
            }
            changed = true; return got / dirt0;
        }
        /// <summary>The rest goes by itself: all dirt into foam (0), all foam away (1).</summary>
        public void Fade(int mode, float k) { sumDirt = sumFoam = 0f; for (int p = 0; p < dirt.Length; p++) { if (mode == 0) { dirt[p] = k >= 1f ? 0f : dirt[p] * (1f - k); foam[p] += (Mathf.Max(foam[p], 0.72f) - foam[p]) * k; } else { foam[p] = k >= 1f ? 0f : foam[p] * (1f - k); dirt[p] = 0f; wet[p] += (1f - wet[p]) * k; } if (solid[p] != 0) { sumDirt += dirt[p]; sumFoam += foam[p]; } } changed = true; }
        public void Dry(float k) { for (int p = 0; p < wet.Length; p++) wet[p] = Mathf.Max(0.6f, wet[p] - k); changed = true; }

        /// <summary>The tooth of one side that needs work most; side -1 = left half, 1 = right half, 0 = all.</summary>
        public Tooth Worst(int side, int mode, out Vector3 own)
        {
            Tooth best = null; float most = CW * CH * 0.018f; own = Vector3.zero; var a = mode == 0 ? dirt : foam; foreach (var t in all) { if (side < 0 && t.x > 0.02f || side > 0 && t.x < -0.02f) continue; float s = 0f, sx = 0f, sz = 0f; int c0 = Cell(t); for (int j = 0; j < CH; j += 3) for (int i = 0; i < CW; i += 3) { int p = c0 + j * W + i; if (solid[p] == 0) continue; float v = a[p]; s += v; sx += v * LX(t, i); sz += v * LZ(t, j); } if (s * 9f > most) { most = s * 9f; best = t; own = t.Front(sx / s, sz / s); } } return best;
        }
        /// <summary>Writes what has changed into the picture.</summary>
        public void Write() { if (!changed) return; changed = false; for (int p = 0; p < px.Length; p++) px[p] = new Color32((byte)(dirt[p] * 255f), (byte)(foam[p] * 255f), (byte)(wet[p] * 255f), 255); tex.SetPixels32(px); tex.Apply(false); }

        // ------------------------------------------------------------------ the pointer
        /// <summary>The tooth under the pointer, or the nearest one within "loose".</summary>
        public Tooth Hit(Ray r, float loose, out Vector3 at, out Vector3 normal, out Vector3 own)
        {
            Tooth best = null; float bd = loose; at = normal = own = Vector3.zero; for (int j = 0; j < 2; j++)
            {
                var tr = j == 0 ? upT : loT; Vector3 o = tr.InverseTransformPoint(r.origin), v = tr.InverseTransformDirection(r.direction); foreach (var t in all) { if (t.up != (j == 0)) continue; Vector3 a = t.Own(o), b = t.OwnDir(v); if (b.y < 0.05f) continue; float s = (-t.d * 0.46f - a.y) / b.y; float lx = a.x + b.x * s, lz = a.z + b.z * s, kw, kd, sx, sy, cz = Mathf.Clamp(lz, t.h * 0.06f, t.h * 0.90f); t.shape.At(cz / t.h, out kw, out kd, out sx, out sy); float cx = Mathf.Clamp(lx, (sx - kw) * t.w, (sx + kw) * t.w), dist = Mathf.Sqrt((lx - cx) * (lx - cx) + (lz - cz) * (lz - cz)) + s * 0.0001f; if (dist < bd) { bd = dist; best = t; own = t.Front(cx, cz); } }
            }
            if (best == null) return null; at = World(best, own); normal = T(best).TransformDirection(best.Dir(own.x / best.w * 1.1f, -1f, 0f)).normalized; return best;
        }

        // ------------------------------------------------------------------ meshes
        public Mesh Build(bool up)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var own = new List<Vector4>(); var tan = new List<Vector4>(); var tr = new List<int>(); foreach (var t in all)
            {
                if (t.up != up) continue; int n = t.shape.rows.GetLength(0), S = t.shape.seg, o = v.Count, t0 = tr.Count; float e = 2f / t.shape.power, topX = 0f, topY = 0f, topZ = -9f, sumZ = 0f; for (int i = 0; i < n; i++) for (int j = 0; j < S; j++)
                {
                    float u = t.shape.rows[i, 0], a = 2f * Mathf.PI * j / S + (t.flat ? Mathf.PI / 6f : 0f), s = Mathf.Sin(a), c = Mathf.Cos(a), lx = t.w * (t.shape.rows[i, 1] * Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), e) + t.shape.rows[i, 3]), ly = -t.d * t.shape.rows[i, 2] * Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), e) - t.h * t.shape.rows[i, 4], lz = t.h * u;
                    if (u > 0.5f) { float q = lx / t.w; if (t.molar) lz -= t.h * 0.13f * (u - 0.5f) * 2f * (Mathf.Cos(2f * Mathf.PI * q * 1.5f) * 0.5f + 0.5f); if (t.chip) lz -= t.h * 0.75f * (u - 0.5f) * Mathf.Clamp01((q + 0.02f) / 0.30f) * (0.75f + 0.25f * ((int)(Mathf.Abs(q) * 13f) % 2)); }
                    if (i == n - 1) { topX += lx / S; topY += ly / S; topZ = Mathf.Max(topZ, lz); sumZ += lz / S; } Put(t, lx, ly, lz, v, uv, own, tan);
                }
                Put(t, topX, topY, t.chip ? sumZ : topZ + t.h * 0.006f, v, uv, own, tan); int top = v.Count - 1; for (int i = 0; i + 1 < n; i++) for (int j = 0; j < S; j++) { int a = o + i * S + j, b = o + i * S + (j + 1) % S, c = a + S, d_ = b + S; tr.Add(a); tr.Add(c); tr.Add(b); tr.Add(b); tr.Add(c); tr.Add(d_); } for (int j = 0; j < S; j++) { tr.Add(o + (n - 1) * S + j); tr.Add(top); tr.Add(o + (n - 1) * S + (j + 1) % S); }
                if (t.flat) { var idx = tr.GetRange(t0, tr.Count - t0); tr.RemoveRange(t0, tr.Count - t0); foreach (int q in idx) { v.Add(v[q]); uv.Add(uv[q]); own.Add(own[q]); tan.Add(tan[q]); tr.Add(v.Count - 1); } }
                float vol = 0f; var m0 = v[o]; for (int q = t0; q < tr.Count; q += 3) vol += Vector3.Dot(v[tr[q]] - m0, Vector3.Cross(v[tr[q + 1]] - m0, v[tr[q + 2]] - m0)); if (vol < 0f) for (int q = t0; q < tr.Count; q += 3) { int x = tr[q + 1]; tr[q + 1] = tr[q + 2]; tr[q + 2] = x; }
            }
            var m = new Mesh { name = up ? "TeethUp" : "TeethLow", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, own); m.SetTangents(tan); m.SetTriangles(tr, 0); m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
        static void Put(Tooth t, float lx, float ly, float lz, List<Vector3> v, List<Vector2> uv, List<Vector4> own, List<Vector4> tan) { v.Add(t.Jaw(lx, ly, lz)); uv.Add(UV(t, lx, lz)); own.Add(new Vector4(lx, lz, t.id, t.h)); var x = t.Dir(1f, 0f, 0f); tan.Add(new Vector4(x.x, x.y, x.z, t.up ? -1f : 1f)); }

        static readonly float G = 1.618034f; static readonly Vector3[] ico = { new Vector3(-1, G, 0), new Vector3(1, G, 0), new Vector3(-1, -G, 0), new Vector3(1, -G, 0), new Vector3(0, -1, G), new Vector3(0, 1, G), new Vector3(0, -1, -G), new Vector3(0, 1, -G), new Vector3(G, 0, -1), new Vector3(G, 0, 1), new Vector3(-G, 0, -1), new Vector3(-G, 0, 1) };
        static readonly int[] icoT = { 0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8, 3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1 };
        /// <summary>Balls of foam and lumps of dirt on the teeth; the shader lets them grow and shrink with the picture.</summary>
        public Mesh Bits(bool up)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var k = new List<Vector4>(); var tr = new List<int>(); var r = new System.Random(d.id.Length * 31 + (up ? 5 : 2)); System.Func<float, float, float> R = (a, b) => a + (b - a) * (float)r.NextDouble(); Vector3 a0 = ico[0], b0 = ico[11], c0 = ico[5]; bool turn = Vector3.Dot(Vector3.Cross(b0 - a0, c0 - a0), a0 + b0 + c0) < 0f;
            foreach (var t in all)
            {
                if (t.up != up) continue; for (int i = 0; i < 22; i++)
                {
                    bool foamy = i < 16; float lx = 0f, lz = 0f; for (int q = 0; q < 12; q++) { lx = R(-0.5f, 0.5f) * t.w; lz = R(0.04f, 0.96f) * t.h; if (t.Inside(lx * 1.12f, lz)) break; } var p = t.Front(lx, lz); float size = foamy ? R(0.045f, 0.095f) : R(0.022f, 0.045f); p.y -= foamy ? R(0f, 0.02f) : 0f; var c = t.Jaw(p.x, p.y, p.z); int o = v.Count; float ph = R(0f, 6.28f); foreach (var x in ico) { var nn = x.normalized; v.Add(c); n.Add(foamy ? nn : Quaternion.Euler(ph * 57f, ph * 31f, 0f) * new Vector3(nn.x, nn.y * 0.8f, nn.z)); uv.Add(UV(t, lx, lz)); k.Add(new Vector4(size, foamy ? 0f : 1f, ph, 0f)); } for (int q = 0; q < icoT.Length; q += 3) { tr.Add(o + icoT[q]); tr.Add(o + icoT[turn ? q + 2 : q + 1]); tr.Add(o + icoT[turn ? q + 1 : q + 2]); }
                }
            }
            var m = new Mesh { name = "Bits", hideFlags = HideFlags.DontSave }; m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, k); m.SetTriangles(tr, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
    }
}
