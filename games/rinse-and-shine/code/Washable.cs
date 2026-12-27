using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Rinse
{
    /// <summary>One touch of the brush: a short cylinder of water around a ray, or the small round spot of a drone.</summary>
    public struct Stamp
    {
        public Vector3 origin, dir; public float reach, radius, easy, tough, before, behind;
    }

    /// <summary>
    /// The thing on the pad. Its dirt lives in a picture on the graphics card (washed by drawing the mesh unwrapped) and, with the
    /// same sum, in a few thousand counting points that say how clean every part is.
    /// </summary>
    public class Washable : MonoBehaviour
    {
        const int MaxStamps = 8, MaxParts = 32;
        public ThingData data; public JobSpec spec; public Dirt dirt;
        public MeshCollider body;
        public RenderTexture mask;
        public Material mat; Material wash; Mesh mesh; CommandBuffer cb;
        Vector3[] pos, nrm; int[] part; public float[] left, tough; float[] weight;
        public float[] partTotal, partLeft, partArea; public bool[] done; float[] fade, shine, low, inv;
        public int Parts { get { return data.parts.Length; } }
        public float Total { get; private set; }          // 0..1 washed
        public int DoneParts { get; private set; }
        public float Contact { get; private set; }        // how much dirt the water touched in this frame, 0..1
        public float Removed { get; private set; }        // dirt taken away in this frame, square metres
        public System.Action<int> PartDone;
        float reveal, revealWant, dry, reachable; bool dirty;
        readonly Vector4[] o = new Vector4[MaxStamps], d = new Vector4[MaxStamps], k = new Vector4[MaxStamps], parts = new Vector4[MaxParts], sub = new Vector4[MaxParts];
        static readonly int idMask = Shader.PropertyToID("_Mask"), idParts = Shader.PropertyToID("_Parts"), idReveal = Shader.PropertyToID("_Reveal"), idO = Shader.PropertyToID("_O"), idD = Shader.PropertyToID("_D"), idK = Shader.PropertyToID("_K"), idCount = Shader.PropertyToID("_Count"), idSub = Shader.PropertyToID("_Sub");

        // ------------------------------------------------------------------ making
        public static Material Look(ThingData data, Dirt dirt)
        {
            var m = new Material(GameAssets.I.thing); m.SetTexture("_AO", data.shade); m.SetTexture("_Noise", GameAssets.I.noise); Paint(m, dirt); m.SetFloat("_Bump", Settings.QualityLevel > 0 ? 1f : 0f); return m;
        }
        static void Paint(Material m, Dirt d) { m.SetColor("_Film", d.film); m.SetColor("_Mud", d.mud); m.SetColor("_Moss", d.tough); }

        public static GameObject Model(ThingData data, Material m, Transform parent)
        {
            var go = Instantiate(data.model, parent); go.name = "Model"; go.transform.localPosition = Vector3.zero;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; return go;
        }

        public static Washable Create(JobSpec spec, string dirtId, float share)
        {
            var go = new GameObject("Thing_" + spec.id); var w = go.AddComponent<Washable>(); w.spec = spec; w.data = GameAssets.I.Thing(spec.id); w.dirt = Dirt.Get(dirtId); w.Build(share); return w;
        }

        void Build(float share)
        {
            mat = Look(data, dirt); var model = Model(data, mat, transform); var mf = model.GetComponentInChildren<MeshFilter>(); mesh = mf.sharedMesh;
            body = mf.gameObject.AddComponent<MeshCollider>(); body.sharedMesh = mesh;
            data.Read(out pos, out nrm, out part); int n = pos.Length, pc = Parts;
            left = new float[n]; tough = new float[n]; weight = new float[n]; partTotal = new float[MaxParts]; partLeft = new float[MaxParts]; partArea = data.areas; done = new bool[MaxParts]; fade = new float[MaxParts]; shine = new float[MaxParts]; low = new float[MaxParts]; inv = new float[MaxParts];
            var cnt = new int[MaxParts]; var hi = new float[MaxParts]; for (int i = 0; i < MaxParts; i++) { low[i] = 99f; hi[i] = -99f; }
            for (int i = 0; i < n; i++) { int p = part[i]; cnt[p]++; low[p] = Mathf.Min(low[p], pos[i].y); hi[p] = Mathf.Max(hi[p], pos[i].y); }
            for (int i = 0; i < MaxParts; i++) { if (cnt[i] == 0) { low[i] = 0f; done[i] = i >= pc; } inv[i] = 1f / Mathf.Max(0.05f, hi[i] - low[i]); }
            reachable = 0f; float line = share <= 0f ? 2f : 1f - share; var noise = GameAssets.I.noise;
            for (int i = 0; i < n; i++) { left[i] = 1f; weight[i] = partArea[part[i]] / cnt[part[i]]; partTotal[part[i]] += weight[i]; reachable += weight[i]; tough[i] = Tough(noise, pos[i], nrm[i], line); }
            for (int i = 0; i < pc; i++) { partLeft[i] = partTotal[i]; if (partTotal[i] <= 0f) { done[i] = true; } }
            // ---- the picture of the dirt: about 1 cm per dot on a computer
            float dots = Mathf.Sqrt(data.uvShare / Mathf.Max(1f, data.meshArea)); int size = Settings.QualityLevel > 0 && !Portal.Touch && 1024f * dots < 80f ? 2048 : 1024;
            mask = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "Dirt", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, useMipMap = false }; mask.Create();
            wash = new Material(GameAssets.I.washShader); wash.SetTexture("_Noise", noise); wash.SetFloat("_Share", line); cb = new CommandBuffer { name = "Wash" };
            Fill(); mat.SetTexture(idMask, mask); Push();
        }

        void Fill() { cb.Clear(); cb.SetRenderTarget(mask); cb.ClearRenderTarget(false, true, Color.clear); cb.DrawMesh(mesh, Matrix4x4.identity, wash, 0, 0); Graphics.ExecuteCommandBuffer(cb); }
        void Draw(int pass) { cb.Clear(); cb.SetRenderTarget(mask); cb.DrawMesh(mesh, Matrix4x4.identity, wash, 0, pass); Graphics.ExecuteCommandBuffer(cb); }

        void OnDestroy()
        {
            if (mask != null) { mask.Release(); Destroy(mask); } if (mat != null) Destroy(mat); if (wash != null) Destroy(wash); if (cb != null) cb.Release();
        }

        /// <summary>Same sum as tough() in Wash.shader.</summary>
        static float Tough(Texture2D noise, Vector3 p, Vector3 n, float line)
        {
            const float s = 0.23f; float wx = n.x * n.x, wy = n.y * n.y, wz = n.z * n.z; wx *= wx; wy *= wy; wz *= wz; float w = wx + wy + wz + 1e-4f;
            float r = (noise.GetPixelBilinear(p.z * s, p.y * s).r * wx + noise.GetPixelBilinear(p.x * s, p.z * s).r * wy + noise.GetPixelBilinear(p.x * s, p.y * s).r * wz) / w;
            return Smooth(line - 0.03f, line + 0.03f, r);
        }
        static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        // ------------------------------------------------------------------ washing
        public void Wash(List<Stamp> stamps)
        {
            int c = Mathf.Min(stamps.Count, MaxStamps); Contact = 0f; Removed = 0f; if (c == 0) return;
            for (int i = 0; i < c; i++)
            {
                var s = stamps[i]; o[i] = new Vector4(s.origin.x, s.origin.y, s.origin.z, s.reach); d[i] = new Vector4(s.dir.x, s.dir.y, s.dir.z, s.radius); k[i] = new Vector4(s.easy, s.tough, s.before, s.behind);
            }
            wash.SetVectorArray(idO, o); wash.SetVectorArray(idD, d); wash.SetVectorArray(idK, k); wash.SetFloat(idCount, c); Draw(1);
            float hit = 0f, all = 0f;
            for (int j = 0; j < c; j++)
            {
                Vector3 oo = stamps[j].origin, dd = stamps[j].dir; float R = stamps[j].radius, R2 = R * R, t0 = stamps[j].reach - stamps[j].before, t1 = stamps[j].reach + stamps[j].behind, e = stamps[j].easy, h = stamps[j].tough;
                for (int i = 0; i < pos.Length; i++)
                {
                    float qx = pos[i].x - oo.x, qy = pos[i].y - oo.y, qz = pos[i].z - oo.z, t = qx * dd.x + qy * dd.y + qz * dd.z; if (t < t0 || t > t1) continue;
                    float r2 = qx * qx + qy * qy + qz * qz - t * t; if (r2 >= R2) continue;
                    float face = -(nrm[i].x * dd.x + nrm[i].y * dd.y + nrm[i].z * dd.z); if (face <= 0f) continue;
                    float f = (1f - Smooth(0.5f, 1f, Mathf.Sqrt(Mathf.Max(0f, r2)) / R)) * Smooth(0f, 0.13f, face); if (j < 5) { hit += f * left[i]; all += f; }
                    if (left[i] <= 0f || f <= 0f) continue;
                    float take = Mathf.Min(left[i], f * (e + (h - e) * tough[i])); left[i] -= take; partLeft[part[i]] -= take * weight[i]; Removed += take * weight[i]; dirty = true;
                }
            }
            if (all > 0f) Contact = Mathf.Clamp01(hit / all);
        }

        /// <summary>Everything that happens by itself: finished parts lose their last dirt, shine and dry.</summary>
        public void Tick(float dt)
        {
            bool push = false, subtract = false;
            if (dirty)
            {
                dirty = false; float l = 0f;
                for (int p = 0; p < Parts; p++)
                {
                    if (!done[p] && partLeft[p] < Mathf.Min(partTotal[p] * (partTotal[p] < 2f ? 0.12f : 0.075f), 1.10f)) Finish(p);
                    l += done[p] ? 0f : Mathf.Max(0f, partLeft[p]);
                }
                Total = DoneAll ? 1f : Mathf.Min(0.999f, 1f - l / reachable); push = true;
            }
            for (int p = 0; p < Parts; p++)
            {
                if (fade[p] > 0f) { float a = Mathf.Min(fade[p], dt * 3.2f); fade[p] -= a; sub[p] = new Vector4(a * 1.06f, 0f, 0f, 0f); subtract = true; push = true; } else sub[p] = Vector4.zero;
                if (shine[p] > 0f) { shine[p] = Mathf.Max(0f, shine[p] - dt / 0.95f); push = true; }
            }
            if (subtract) { wash.SetVectorArray(idSub, sub); Draw(2); }
            dry += dt; if (dry > 0.22f) { dry = 0f; Draw(3); }
            if (reveal != revealWant) { reveal = Mathf.MoveTowards(reveal, revealWant, dt * 5f); mat.SetFloat(idReveal, reveal); }
            if (push) Push();
        }

        void Finish(int p)
        {
            done[p] = true; DoneParts++; fade[p] = 1f; shine[p] = 1f; partLeft[p] = 0f; for (int i = 0; i < pos.Length; i++) if (part[i] == p) left[i] = 0f;
            if (PartDone != null) PartDone(p);
        }

        public bool DoneAll { get { for (int p = 0; p < Parts; p++) if (!done[p]) return false; return true; } }
        public float PartClean(int p) { return done[p] ? 1f : Mathf.Clamp01(1f - partLeft[p] / Mathf.Max(0.001f, partTotal[p])); }
        public void Reveal(bool on) { revealWant = on ? 1f : 0f; }

        void Push() { for (int p = 0; p < MaxParts; p++) parts[p] = new Vector4(p < Parts && !done[p] ? Mathf.Clamp01(partLeft[p] / Mathf.Max(0.001f, partTotal[p])) : p < Parts ? Mathf.Clamp01(fade[p]) : 0f, shine[p], low[p], inv[p]); mat.SetVectorArray(idParts, parts); }

        /// <summary>The whole thing shines from the bottom to the top (the end of a job).</summary>
        public void ShineAll() { for (int p = 0; p < Parts; p++) shine[p] = 1f; float h = data.bounds.size.y; for (int p = 0; p < Parts; p++) { low[p] = data.bounds.min.y; inv[p] = 1f / h; } Push(); }

        // ------------------------------------------------------------------ questions
        public bool Hit(Ray r, out RaycastHit h) { return body.Raycast(r, out h, 80f); }
        public int PartAt(RaycastHit h) { int i = h.triangleIndex * 3; if (i < 0) return -1; if (tris == null) { tris = mesh.triangles; uvs = mesh.uv; } return Mathf.Clamp((int)(uvs[tris[i]].y * 32f), 0, Parts - 1); }
        int[] tris; Vector2[] uvs;

        public Vector3 PartCentre(int p) { Vector3 s = Vector3.zero; int n = 0; for (int i = 0; i < pos.Length; i++) if (part[i] == p) { s += pos[i]; n++; } return n > 0 ? s / n : data.bounds.center; }

        /// <summary>A dirty point near the given place (drones, the test player); -1 when all is clean.</summary>
        public int Dirtiest(Vector3 near, float far, int skip = 3)
        {
            int best = -1; float b = 1e9f;
            for (int i = Random.Range(0, skip); i < pos.Length; i += skip) { if (left[i] < 0.12f || done[part[i]]) continue; float q = (pos[i] - near).sqrMagnitude * (1f + tough[i] * far) - left[i] * 0.05f; if (q < b) { b = q; best = i; } }
            return best;
        }
        public Vector3 Point(int i) { return pos[i]; } public Vector3 Normal(int i) { return nrm[i]; } public int PartOf(int i) { return part[i]; } public int PointCount { get { return pos.Length; } }

        /// <summary>Share of the dirt left around a place, for the colour of the splashes.</summary>
        public float DirtNear(Vector3 p, float r) { float a = 0f, n = 0f; r *= r; for (int i = 0; i < pos.Length; i++) if ((pos[i] - p).sqrMagnitude < r) { a += left[i]; n++; } return n > 0f ? a / n : 0f; }
    }
}
