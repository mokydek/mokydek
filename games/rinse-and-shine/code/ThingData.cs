using UnityEngine;

namespace Rinse
{
    /// <summary>
    /// Counting points of a thing, made once in the editor (RinseBake): spots on its surface that can be seen and hit from the
    /// camera's circle. The share of washed points tells how clean every part is, the picture itself is never read back.
    /// </summary>
    public class ThingData : ScriptableObject
    {
        public string id;
        public string[] parts;
        public float[] areas;          // reachable area of each part, square metres
        public Bounds bounds;
        public float radius;           // greatest distance from the vertical axis
        public float uvShare, meshArea; // used part of the unwrap, area of the whole surface
        public Texture2D shade;        // baked soft shade, second set of texture coordinates
        public GameObject model;
        [HideInInspector] public byte[] data;    // per point: position 3 x 16 bit in the bounds, normal 3 x 8 bit, part 8 bit
        const int Stride = 10;

        public int Count { get { return data == null ? 0 : data.Length / Stride; } }

        public static byte[] Pack(Vector3[] p, Vector3[] n, int[] part, Bounds b)
        {
            var d = new byte[p.Length * Stride]; Vector3 lo = b.min, s = b.size;
            for (int i = 0; i < p.Length; i++)
            {
                int o = i * Stride;
                for (int k = 0; k < 3; k++) { int v = Mathf.Clamp(Mathf.RoundToInt((p[i][k] - lo[k]) / Mathf.Max(1e-4f, s[k]) * 65535f), 0, 65535); d[o + k * 2] = (byte)(v & 255); d[o + k * 2 + 1] = (byte)(v >> 8); d[o + 6 + k] = (byte)Mathf.Clamp(Mathf.RoundToInt(n[i][k] * 127f) + 128, 0, 255); }
                d[o + 9] = (byte)part[i];
            }
            return d;
        }

        public void Read(out Vector3[] p, out Vector3[] n, out int[] part)
        {
            int c = Count; p = new Vector3[c]; n = new Vector3[c]; part = new int[c]; Vector3 lo = bounds.min, s = bounds.size;
            for (int i = 0; i < c; i++)
            {
                int o = i * Stride; Vector3 a = Vector3.zero, b = Vector3.zero;
                for (int k = 0; k < 3; k++) { a[k] = lo[k] + (data[o + k * 2] | data[o + k * 2 + 1] << 8) / 65535f * s[k]; b[k] = (data[o + 6 + k] - 128) / 127f; }
                p[i] = a; n[i] = b.normalized; part[i] = data[o + 9];
            }
        }
    }
}
