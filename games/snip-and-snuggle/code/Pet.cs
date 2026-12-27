using System.Collections.Generic;
using UnityEngine;

namespace Snip
{
    public enum Step { Wash, Dry, Cut, Dye, Style }

    /// <summary>
    /// The customer's animal on the table. Every tuft of its fur carries its own work for every step (water, wind, clippers, dye);
    /// what it looks like at the moment is written into a small picture that the fur shader reads.
    /// </summary>
    public class Pet : MonoBehaviour
    {
        public const int Steps = 4; const int W = 64, H = 128;
        public Coat coat; public JobSpec spec; public Dirt dirt; public Step step;
        public readonly float[][] left = new float[Steps][]; float[] wet, over, dyed; byte[] tint; Color32[] px; Texture2D state; public Material fur, skin; Transform model, lids; bool changed;
        readonly float[] total = new float[24], rest = new float[24]; public readonly bool[] done = new bool[24]; public int Parts { get { return coat.data.parts.Length; } }
        public float Total { get; private set; } public int DoneParts { get; private set; } public int ToDo { get; private set; } float all;
        public System.Action<int> PartDone; public readonly List<int> fresh = new List<int>();     // tufts cut in this frame
        public int Touched { get; private set; } public float Contact { get; private set; }
        public readonly Dictionary<string, GameObject> wear = new Dictionary<string, GameObject>(); readonly float[] shine = { -1f }; float shineY = -1f, reveal, wantReveal, blink = 2f, happy, squash, squashV, wobble; public float shake; Vector4 tool, push; public bool still;
        static readonly int idTool = Shader.PropertyToID("_Tool"), idPush = Shader.PropertyToID("_Push"), idReveal = Shader.PropertyToID("_Reveal"), idStep = Shader.PropertyToID("_Step"), idShine = Shader.PropertyToID("_Shine");

        // ------------------------------------------------------------------ making
        public static Pet Create(JobSpec spec, string dirt, Transform parent, Color coatTint)
        {
            var go = new GameObject("Pet_" + spec.id); go.transform.SetParent(parent, false); var t = go.AddComponent<Pet>(); t.spec = spec; t.dirt = Dirt.Get(dirt); t.Build(coatTint); return t;
        }

        void Build(Color natural)
        {
            coat = Coat.Get(spec.id); int n = coat.n; model = new GameObject("Model").transform; model.SetParent(transform, false);
            var body = GameAssets.Spawn("Pet_" + spec.id, model); skin = new Material(GameAssets.I.toy); skin.SetFloat("_Fill", 0.45f); foreach (var r in body.GetComponentsInChildren<Renderer>()) r.sharedMaterial = skin; lids = Chars.Find(body.transform, "Lids"); if (lids != null) lids.gameObject.SetActive(false);
            var g = new GameObject("Fur"); g.transform.SetParent(model, false); g.AddComponent<MeshFilter>().sharedMesh = coat.mesh; fur = new Material(GameAssets.I.fur); g.AddComponent<MeshRenderer>().sharedMaterial = fur;
            state = new Texture2D(W, H, TextureFormat.RGBA32, false, true) { name = "FurState", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave }; px = new Color32[W * H]; fur.SetTexture("_State", state); fur.SetColor("_Mud", dirt.mud); fur.SetColor("_Mud2", dirt.lumps); fur.SetColor("_Coat", natural);
            for (int s = 0; s < Steps; s++) { left[s] = new float[n]; for (int i = 0; i < n; i++) left[s][i] = 1f; } wet = new float[n]; over = new float[n]; dyed = new float[n]; tint = new byte[n]; for (int i = 0; i < n; i++) over[i] = 1f; Begin(Step.Wash); Write(); wobble = Random.value * 9f;
        }
        void OnDestroy() { if (state != null) Destroy(state); if (fur != null) Destroy(fur); if (skin != null) Destroy(skin); }

        /// <summary>For pictures: everything still to do, or everything done.</summary>
        public void Pose(bool ready) { int n = coat.n; for (int i = 0; i < n; i++) { for (int s = 0; s < Steps; s++) left[s][i] = ready ? 0f : 1f; over[i] = ready ? 0f : 1f; wet[i] = 0f; dyed[i] = ready ? 1f : 0f; tint[i] = 0; } step = ready ? Step.Style : Step.Wash; Write(); still = true; }

        public void Begin(Step s)
        {
            step = s; fur.SetFloat(idStep, (int)s); DoneParts = 0; ToDo = 0; all = 0f; Total = 0f; for (int k = 0; k < total.Length; k++) { total[k] = rest[k] = 0f; done[k] = true; } if (s == Step.Style) { Total = 1f; return; }
            for (int i = 0; i < coat.n; i++) if (Counts(i)) { total[coat.part[i]]++; all++; } for (int k = 0; k < Parts; k++) { rest[k] = total[k]; done[k] = total[k] <= 0f; if (!done[k]) ToDo++; }
        }
        bool Counts(int i) { return step != Step.Dye || coat.dyeable[i]; }

        // ------------------------------------------------------------------ geometry of the moment
        public float Length(int i) { return Mathf.Lerp(coat.a[i], coat.b[i], over[i]) * (0.82f + 0.36f * coat.rn[i]) * (1f - 0.12f * wet[i]); }
        /// <summary>Middle of a tuft in the animal's own space.</summary>
        public Vector3 Mid(int i) { return coat.p[i] + coat.nr[i] * (Length(i) * 0.6f); }
        public Vector3 World(int i) { return transform.TransformPoint(Mid(i)); }
        public Vector3 WorldNormal(int i) { return transform.TransformDirection(coat.nr[i]); }
        public Vector3 Centre { get { return transform.TransformPoint(new Vector3(0f, coat.bounds.center.y, 0f)); } }
        public float Top { get { return coat.data.top; } }

        /// <summary>The first tuft under the ray (world space).</summary>
        public bool Hit(Ray r, out Vector3 at, out Vector3 normal, out int tuft)
        {
            var o = transform.InverseTransformPoint(r.origin); var d = transform.InverseTransformDirection(r.direction); float best = 1e9f; tuft = -1; var c = coat;
            for (int i = 0; i < c.n; i++)
            {
                if (c.nr[i].x * d.x + c.nr[i].y * d.y + c.nr[i].z * d.z > 0.35f) continue; float L = Length(i) * 0.6f, x = c.p[i].x + c.nr[i].x * L - o.x, y = c.p[i].y + c.nr[i].y * L - o.y, z = c.p[i].z + c.nr[i].z * L - o.z, t = x * d.x + y * d.y + z * d.z, q = x * x + y * y + z * z - t * t, R = 0.055f + L * 0.22f + (c.curl[i] ? c.w[i] : 0f);
                if (q < R * R && t < best && t > 0f) { best = t; tuft = i; }
            }
            if (tuft < 0) { at = normal = Vector3.zero; return false; } at = r.GetPoint(best); normal = WorldNormal(tuft); return true;
        }

        // ------------------------------------------------------------------ work
        /// <summary>One touch of the tool: a short tube along the look of the player, so hair under other hair is reached too. amount = work per tuft in the middle of the brush.</summary>
        public void Brush(Vector3 worldAt, Vector3 worldDir, float R, float amount, int colour = 0)
        {
            if (step == Step.Style) return; var at = transform.InverseTransformPoint(worldAt); var d = transform.InverseTransformDirection(worldDir).normalized; float R2 = R * R, near = -Mathf.Max(R, 0.45f), deep = R + 0.45f; var c = coat; var l = left[(int)step]; bool dye = step == Step.Dye;
            for (int i = 0; i < c.n; i++)
            {
                float L = Length(i) * 0.6f, x = c.p[i].x + c.nr[i].x * L - at.x, y = c.p[i].y + c.nr[i].y * L - at.y, z = c.p[i].z + c.nr[i].z * L - at.z, t = x * d.x + y * d.y + z * d.z; if (t < near || t > deep) continue; float q = x * x + y * y + z * z - t * t; if (q >= R2) continue; if (x * x + y * y + z * z > R2 * 0.9f && c.nr[i].x * d.x + c.nr[i].y * d.y + c.nr[i].z * d.z > 0.45f) continue; if (dye && !c.dyeable[i]) continue;
                float f = 1f - Smooth(0.55f, 1f, Mathf.Sqrt(Mathf.Max(0f, q)) / R); if (dye && f > 0.3f && tint[i] != colour) { tint[i] = (byte)colour; changed = true; } if (l[i] <= 0f) continue; float take = Mathf.Min(l[i], f * amount); if (take <= 0f) continue; l[i] -= take; rest[c.part[i]] -= take; Touched++; work += take; changed = true;
            }
        }
        float work; static float Smooth(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3f - 2f * x); }

        /// <summary>Everything that happens by itself: hair grows shorter, dries, takes the colour, finished parts lose their last work.</summary>
        public void Tick(float dt)
        {
            fresh.Clear(); int n = coat.n; float[] l0 = left[0], l1 = left[1], l2 = left[2], l3 = left[3]; bool wash = step == Step.Wash, dry = step == Step.Dry, cutting = step >= Step.Cut, any = changed; float kw = dt * 5f, ko = dt * 9f, kd = dt * 7f; Contact = Mathf.Clamp01(work * 0.25f); work = 0f; Touched = 0;
            if (changed)
            {
                changed = false; float r = 0f; for (int k = 0; k < Parts; k++) { if (!done[k] && rest[k] < Mathf.Max(total[k] * (total[k] < 130f ? 0.23f : total[k] < 500f ? 0.15f : 0.11f), 2.5f)) Finish(k); r += done[k] ? 0f : Mathf.Max(0f, rest[k]); } Total = AllDone ? 1f : Mathf.Min(0.999f, 1f - r / Mathf.Max(1f, all));
            }
            for (int i = 0; i < n; i++)
            {
                float w1 = wash ? (l0[i] < 0.97f ? 1f : 0f) : dry ? l1[i] : 0f, o1 = cutting ? (l2[i] > 0.5f ? 1f : 0f) : 1f, d1 = 1f - l3[i];
                if (wet[i] != w1) { wet[i] = Mathf.MoveTowards(wet[i], w1, kw); any = true; }
                if (over[i] != o1) { if (over[i] >= 1f) fresh.Add(i); over[i] = Mathf.MoveTowards(over[i], o1, ko * (0.6f + 0.8f * coat.rn[i])); any = true; }
                if (dyed[i] != d1) { dyed[i] = Mathf.MoveTowards(dyed[i], d1, kd); any = true; }
            }
            if (any) Write(); Life(dt);
        }

        void Write()
        {
            int n = coat.n; float[] l0 = left[0];
            for (int i = 0; i < n; i++) { px[i] = new Color32((byte)(l0[i] * 255f), (byte)(wet[i] * 255f), (byte)(over[i] * 255f), (byte)(dyed[i] * 255f)); px[W * 64 + i] = Dyes.Colour(tint[i]); }
            state.SetPixels32(px); state.Apply(false);
        }

        void Finish(int k)
        {
            done[k] = true; DoneParts++; rest[k] = 0f; var l = left[(int)step]; for (int i = 0; i < coat.n; i++) if (coat.part[i] == k && Counts(i)) l[i] = 0f; happy = 1.1f; if (PartDone != null) PartDone(k);
        }
        public bool AllDone { get { for (int k = 0; k < Parts; k++) if (!done[k]) return false; return true; } }
        public void FinishAll() { for (int k = 0; k < Parts; k++) if (!done[k]) { done[k] = true; rest[k] = 0f; } var l = left[(int)step]; for (int i = 0; i < coat.n; i++) if (Counts(i)) l[i] = 0f; changed = true; }
        public float PartShare(int k) { return done[k] ? 1f : Mathf.Clamp01(1f - rest[k] / Mathf.Max(1f, total[k])); }
        public Vector3 PartCentre(int k) { Vector3 s = Vector3.zero; int c = 0; for (int i = 0; i < coat.n; i++) if (coat.part[i] == k) { s += Mid(i); c++; } return transform.TransformPoint(c > 0 ? s / c : coat.bounds.center); }
        public string PartName(int k) { return PartNames.Get(coat.data.parts[k]); }

        // ------------------------------------------------------------------ looks
        public void Tool(bool on, Vector3 worldAt, Vector3 worldPush, float flutter, float radius)
        {
            var a = transform.InverseTransformPoint(worldAt); var p = transform.InverseTransformDirection(worldPush); tool = new Vector4(a.x, a.y, a.z, radius); var want = on ? new Vector4(p.x, p.y, p.z, flutter) : Vector4.zero; push = Vector4.Lerp(push, want, 1f - Mathf.Exp(-14f * Time.deltaTime)); fur.SetVector(idTool, tool); fur.SetVector(idPush, push);
        }
        public void Reveal(bool on) { wantReveal = on ? 1f : 0f; }
        public void Bounce(float v) { squashV += v; }
        public void Happy(float t) { happy = Mathf.Max(happy, t); }
        public void Shine() { shineY = transform.position.y - 0.4f; }

        void Life(float dt)
        {
            if (reveal != wantReveal) { reveal = Mathf.MoveTowards(reveal, wantReveal, dt * 5f); fur.SetFloat(idReveal, reveal); }
            if (shineY > -0.9f) { shineY += dt * 3.4f; fur.SetFloat(idShine, shineY); if (shineY > transform.position.y + Top + 1.6f) { shineY = -1f; fur.SetFloat(idShine, -1f); } }
            if (still) return; float t = Time.time + wobble; for (float left = dt; left > 0f; left -= 0.015f) { float h = Mathf.Min(left, 0.015f); squashV += (-squash * 210f - squashV * 11f) * h; squash += squashV * h; } squash = Mathf.Clamp(squash, -0.45f, 0.45f); float breathe = Mathf.Sin(t * 2.3f) * 0.007f; model.localScale = new Vector3(1f - squash * 0.5f - breathe * 0.5f, 1f + squash + breathe, 1f - squash * 0.5f - breathe * 0.5f);
            shake = Mathf.MoveTowards(shake, 0f, dt); float s = Mathf.Clamp01(shake * 1.6f); model.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 0.7f, Mathf.Sin(Time.time * 46f) * 13f * s, Mathf.Sin(Time.time * 46f + 0.9f) * 7f * s + Mathf.Sin(t * 1.4f) * 0.8f);
            happy = Mathf.Max(0f, happy - dt); blink -= dt; if (blink < -0.12f) blink = Random.Range(1.8f, 4.5f); bool shut = happy > 0f || blink < 0f || shake > 0.1f; if (lids != null && lids.gameObject.activeSelf != shut) lids.gameObject.SetActive(shut);
        }

        // ------------------------------------------------------------------ accessories: one for every place
        public void Wear(string id, bool pop = true)
        {
            var a = Accessory.Get(id); if (a == null) return; GameObject old; bool same = false; if (wear.TryGetValue(a.slot, out old)) { same = old.name == "Acc_" + id; Destroy(old); wear.Remove(a.slot); } if (same) return;
            string m = id == "shades" && coat.data.face[2] <= 0f ? "shades1" : id; var go = GameAssets.Spawn("Acc_" + m, model); go.name = "Acc_" + id; foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = skin; Vector3 p, s; Quaternion q; coat.data.Anchor(a.slot, out p, out q, out s); go.transform.localPosition = p; go.transform.localRotation = q; go.transform.localScale = s; wear[a.slot] = go; if (pop) { Juice.Pop(go.transform, 1.5f); Bounce(1.6f); }
        }
        public bool Wears(string id) { var a = Accessory.Get(id); GameObject g; return a != null && wear.TryGetValue(a.slot, out g) && g != null && g.name == "Acc_" + id; }

        // ------------------------------------------------------------------ questions
        /// <summary>A tuft with work left near a place (own space); -1 when there is none.</summary>
        public int Todo(Vector3 near, int skip = 1)
        {
            if (step == Step.Style) return -1; int best = -1; float b = 1e9f; var l = left[(int)step]; for (int i = Random.Range(0, skip); i < coat.n; i += skip) { if (l[i] < 0.12f || !Counts(i)) continue; float q = (Mid(i) - near).sqrMagnitude; if (q < b) { b = q; best = i; } } return best;
        }
        /// <summary>How many tufts with work left look at this side (degrees around the vertical axis, own space).</summary>
        public int Facing(float yaw, float min = 0.30f) { if (step == Step.Style) return 0; var d = Cam.Dir(yaw); var l = left[(int)step]; int c = 0; for (int i = 0; i < coat.n; i++) if (l[i] > 0.12f && Counts(i) && coat.nr[i].x * d.x + coat.nr[i].z * d.z + coat.nr[i].y * 0.25f > min) c++; return c; }
        public Color Hair(int i) { var c = (Color)coat.c1[i]; if (dyed[i] > 0.5f && coat.dyeable[i]) c = tint[i] > 0 ? (Color)Dyes.Colour(tint[i]) : (Color)coat.dye[i]; var t = fur.GetColor("_Coat"); if (t.a > 0f && dyed[i] < 0.5f) c = Color.Lerp(c, t * (0.25f + 0.95f * c.grayscale), t.a); c.a = 1f; return c; }
    }

    /// <summary>The colours on the palette; 0 = the pattern made for the animal.</summary>
    public static class Dyes
    {
        public static readonly Color32[] All = { new Color32(0, 0, 0, 0), new Color32(255, 111, 176, 255), new Color32(255, 92, 72, 255), new Color32(255, 170, 56, 255), new Color32(255, 226, 77, 255), new Color32(104, 208, 104, 255), new Color32(76, 178, 255, 255), new Color32(168, 112, 255, 255) };
        public static Color32 Colour(int i) { return All[Mathf.Clamp(i, 0, All.Length - 1)]; }
    }
}
