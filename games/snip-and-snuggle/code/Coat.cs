using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snip
{
    /// <summary>What Blender says about an animal: its furry parts and the places where hats, bows, glasses and scarves sit.</summary>
    [Serializable]
    public class PetData
    {
        public string id; public string[] parts; public int count, dyed; public float[] lo, hi, hat, neck, face, bow; public float top;
        static Vector3 U(float x, float y, float z) { return new Vector3(-x, z, -y); }
        public Vector3 Lo { get { return new Vector3(-hi[0], lo[2], -hi[1]); } }
        public Vector3 Hi { get { return new Vector3(-lo[0], hi[2], -lo[1]); } }
        /// <summary>Place, turn and size of an accessory.</summary>
        public void Anchor(string slot, out Vector3 p, out Quaternion q, out Vector3 s)
        {
            q = Quaternion.identity; s = Vector3.one;
            if (slot == "hat") { p = U(hat[0], hat[1], hat[2]); s *= hat[3] * 1.12f; }
            else if (slot == "bow") { p = U(bow[0], bow[1], bow[2]); s *= 1.18f; if (bow[0] > 0.01f) q = Quaternion.Euler(0f, 0f, 0f) * Quaternion.AngleAxis(-14f, Vector3.up) * Quaternion.AngleAxis(-18f, Vector3.forward); }
            else if (slot == "face") { p = U(0f, face[0] - 0.05f, face[1]); s *= face[2] > 0f ? face[2] / 0.17f : 2f; }
            else { p = U(0f, neck[0], neck[1]); float r = neck[2]; s = new Vector3(r, Mathf.Min(0.46f, r * 0.72f + 0.08f), r); q = Quaternion.AngleAxis(15f, Vector3.right); }
        }
    }
    [Serializable] public class PetList { public PetData[] pets; }

    /// <summary>All tufts of one animal: where they grow, how long they are before and after the haircut, their colours, and one mesh of them.</summary>
    public class Coat
    {
        const int Stride = 29; public PetData data; public int n;
        public Vector3[] p, nr, fl; public float[] a, b, w, droop, rn; public byte[] part; public bool[] curl, dyeable; public Color32[] c0, c1, dye; public Mesh mesh; public Bounds bounds; public float radius;
        static readonly Dictionary<string, Coat> all = new Dictionary<string, Coat>(); static Dictionary<string, PetData> list;

        public static PetData Data(string id) { if (list == null) { list = new Dictionary<string, PetData>(); foreach (var d in JsonUtility.FromJson<PetList>(GameAssets.I.petInfo.text).pets) list[d.id] = d; } PetData r; return list.TryGetValue(id, out r) ? r : null; }
        public static Coat Get(string id) { Coat c; if (all.TryGetValue(id, out c) && c.mesh != null) return c; c = new Coat(); c.Read(Data(id), GameAssets.I.Fur(id).bytes); c.Build(); all[id] = c; return c; }

        void Read(PetData d, byte[] f)
        {
            data = d; n = f.Length / Stride; p = new Vector3[n]; nr = new Vector3[n]; fl = new Vector3[n]; a = new float[n]; b = new float[n]; w = new float[n]; droop = new float[n]; rn = new float[n]; part = new byte[n]; curl = new bool[n]; dyeable = new bool[n]; c0 = new Color32[n]; c1 = new Color32[n]; dye = new Color32[n];
            Func<int, float> S = i => (sbyte)f[i] / 127f; bounds = new Bounds();
            for (int i = 0; i < n; i++)
            {
                int o = i * Stride; float x = d.lo[0] + (f[o] | f[o + 1] << 8) / 65535f * (d.hi[0] - d.lo[0]), y = d.lo[1] + (f[o + 2] | f[o + 3] << 8) / 65535f * (d.hi[1] - d.lo[1]), z = d.lo[2] + (f[o + 4] | f[o + 5] << 8) / 65535f * (d.hi[2] - d.lo[2]);
                p[i] = new Vector3(-x, z, -y); nr[i] = new Vector3(-S(o + 6), S(o + 8), -S(o + 7)).normalized; fl[i] = new Vector3(-S(o + 9), S(o + 11), -S(o + 10)).normalized;
                a[i] = f[o + 12] / 255f * 0.8f; b[i] = f[o + 13] / 255f * 0.8f; w[i] = f[o + 14] / 255f * 0.2f; droop[i] = f[o + 15] / 255f * 1.2f;
                c0[i] = new Color32(f[o + 16], f[o + 17], f[o + 18], 255); c1[i] = new Color32(f[o + 19], f[o + 20], f[o + 21], 255); dye[i] = new Color32(f[o + 22], f[o + 23], f[o + 24], f[o + 25]); dyeable[i] = f[o + 25] > 127; part[i] = f[o + 26]; curl[i] = f[o + 27] == 1; rn[i] = f[o + 28] / 255f;
                var tip = p[i] + nr[i] * b[i] * 0.7f; if (i == 0) bounds = new Bounds(tip, Vector3.zero); else bounds.Encapsulate(tip);
            }
            radius = Mathf.Max(new Vector2(bounds.min.x, bounds.min.z).magnitude, new Vector2(bounds.max.x, bounds.max.z).magnitude) * 0.82f;
        }

        [StructLayout(LayoutKind.Sequential)] struct Vert { public Vector3 pos; public Color32 n, g, col, k, s, i, dye; }
        static byte Sn(float v) { return (byte)(sbyte)Mathf.Clamp(Mathf.RoundToInt(v * 127f), -127, 127); }
        static byte Un(float v) { return (byte)Mathf.Clamp(Mathf.RoundToInt(v * 255f), 0, 255); }

        void Build()
        {
            const int ring = 5, rows = 3; int vt = ring * rows + 1, tt = ring * 2 * 2 + ring, segs = 7, bands = 4, vc = segs * bands + 2, tc = segs * (bands - 1) * 2 + segs * 2; int nv = 0, ni = 0; for (int i = 0; i < n; i++) { nv += curl[i] ? vc : vt; ni += (curl[i] ? tc : tt) * 3; }
            var v = new Vert[nv]; bool big = nv > 65000; var t16 = big ? null : new ushort[ni]; var t32 = big ? new int[ni] : null; int o = 0, q = 0; float[] rr = { 0.55f, 0.62f, 0.40f }, mix = { 0.10f, 0.40f, 0.80f };
            Action<int, int, int> T = (x, y, z) => { if (big) { t32[q++] = o + x; t32[q++] = o + y; t32[q++] = o + z; } else { t16[q++] = (ushort)(o + x); t16[q++] = (ushort)(o + y); t16[q++] = (ushort)(o + z); } };
            for (int i = 0; i < n; i++)
            {
                var e = new Vert { pos = p[i], n = new Color32(Sn(nr[i].x), Sn(nr[i].y), Sn(nr[i].z), 0), g = new Color32(Sn(fl[i].x), Sn(fl[i].y), Sn(fl[i].z), 0), k = new Color32(Un(a[i] / 0.8f), Un(b[i] / 0.8f), Un(w[i] / 0.2f), Un(droop[i] / 1.2f)), i = new Color32((byte)(i % 64), (byte)(i / 64), Un(rn[i]), part[i]), dye = dye[i] };
                if (!curl[i])
                {
                    for (int r = 0; r < rows; r++) { var c = Color32.Lerp(c0[i], c1[i], mix[r]); c.a = 255; var dy = Shade(dye[i], 0.66f + 0.34f * mix[r]); for (int k = 0; k < ring; k++) { float an = 2f * Mathf.PI * k / ring; e.col = c; e.dye = dy; e.s = new Color32(Sn(Mathf.Cos(an) * rr[r]), Sn(Mathf.Sin(an) * rr[r] * 0.75f), Sn(r / 3f), 0); v[o + r * ring + k] = e; } }
                    e.col = c1[i]; e.dye = dye[i]; e.s = new Color32(0, 0, 127, 0); v[o + ring * rows] = e;
                    for (int r = 0; r < rows - 1; r++) for (int k = 0; k < ring; k++) { int k2 = (k + 1) % ring, x = r * ring; T(x + k, x + k2, x + ring + k2); T(x + k, x + ring + k2, x + ring + k); }
                    for (int k = 0; k < ring; k++) T((rows - 1) * ring + k, (rows - 1) * ring + (k + 1) % ring, rows * ring); o += vt;
                }
                else
                {
                    var c = Color32.Lerp(c0[i], c1[i], 0.55f + 0.45f * rn[i]); c.a = 255; e.dye = Shade(dye[i], 0.86f + 0.14f * rn[i]);
                    for (int r = 0; r < bands; r++) { float la = Mathf.PI * (-0.5f + (r + 1f) / (bands + 1f)); var cc = Color32.Lerp(Shade(c, 0.74f), c, (Mathf.Sin(la) + 1f) * 0.6f); for (int k = 0; k < segs; k++) { float an = 2f * Mathf.PI * (k + r * 0.5f) / segs; e.col = cc; e.s = new Color32(Sn(Mathf.Cos(an) * Mathf.Cos(la)), Sn(Mathf.Sin(an) * Mathf.Cos(la)), Sn(Mathf.Sin(la)), 127); v[o + r * segs + k] = e; } }
                    int lo = segs * bands, hi = lo + 1; e.col = Shade(c, 0.7f); e.s = new Color32(0, 0, Sn(-1f), 127); v[o + lo] = e; e.col = c; e.s = new Color32(0, 0, 127, 127); v[o + hi] = e;
                    for (int r = 0; r < bands - 1; r++) for (int k = 0; k < segs; k++) { int k2 = (k + 1) % segs, x = r * segs; T(x + k, x + k2, x + segs + k2); T(x + k, x + segs + k2, x + segs + k); }
                    for (int k = 0; k < segs; k++) { int k2 = (k + 1) % segs; T(k2, k, lo); T((bands - 1) * segs + k, (bands - 1) * segs + k2, hi); } o += vc;
                }
            }
            mesh = new Mesh { name = "Fur_" + data.id, hideFlags = HideFlags.DontSave }; var f = VertexAttributeFormat.SNorm8; var u = VertexAttributeFormat.UNorm8;
            mesh.SetVertexBufferParams(nv, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, f, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, f, 4), new VertexAttributeDescriptor(VertexAttribute.Color, u, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, u, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, f, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord2, u, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord3, u, 4));
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; mesh.SetVertexBufferData(v, 0, 0, nv, 0, quiet); mesh.SetIndexBufferParams(ni, big ? IndexFormat.UInt32 : IndexFormat.UInt16); if (big) mesh.SetIndexBufferData(t32, 0, 0, ni, quiet); else mesh.SetIndexBufferData(t16, 0, 0, ni, quiet);
            mesh.subMeshCount = 1; mesh.SetSubMesh(0, new SubMeshDescriptor(0, ni), quiet); var bb = bounds; bb.Expand(1.4f); mesh.bounds = bb; mesh.UploadMeshData(true);
        }
        static Color32 Shade(Color32 c, float k) { return new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a); }
    }
}
