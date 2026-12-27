using System;
using System.Collections.Generic;
using UnityEngine;

namespace Smith
{
    public enum Step { Heat, Bash, Grind, Fit, Slash }

    /// <summary>The piece of this order: glows, gives way to the hammer, gets ground and fitted, hops from station to station.</summary>
    public class Billet : MonoBehaviour
    {
        const int N = Strip.N, P = Strip.P;
        public ItemData d; public JobSpec spec; public MetalKind kind; public Strip strip; public Step step; public float heat; public int[] parts; public int slot; public bool Moving { get; private set; }
        public Transform Body { get; private set; } public float[] dirt = new float[(N + 1) * P]; readonly float[] glow = new float[N + 1]; Mesh mesh, ghostMesh; Material mat, ghostMat; GameObject ghost; float shine = -1f, dent, dentV, rub, coloured; bool fresh = true, dirty; public float Rough = 0.05f; Vector3 bodyTo; readonly List<Fitting> flying = new List<Fitting>(); class Fitting { public Transform t; public Vector3 from, to; public Quaternion q; public float time; }
        static readonly int idHeat = Shader.PropertyToID("_Heat"), idShine = Shader.PropertyToID("_Shine"), idColor = Shader.PropertyToID("_Color");

        public static Billet Create(JobSpec spec, int kind)
        {
            var go = new GameObject("Billet_" + spec.id); var b = go.AddComponent<Billet>(); b.spec = spec; b.d = Items.Get(spec.id); b.kind = MetalKind.Get(kind); b.Build(); return b;
        }
        void Build()
        {
            strip = new Strip(d); parts = new int[d.slots.Length]; for (int i = 0; i < dirt.Length; i++) dirt[i] = 1f; Body = new GameObject("Body").transform; Body.SetParent(transform, false); Body.localPosition = bodyTo = Lie; mat = new Material(GameAssets.I.metal); kind.Apply(mat);
            mesh = new Mesh { name = "Billet", hideFlags = HideFlags.DontSave }; mesh.MarkDynamic(); var g = new GameObject("Metal"); g.transform.SetParent(Body, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            ghostMat = new Material(GameAssets.I.ghost); ghostMat.SetColor(idColor, new Color(0.35f, 0.85f, 1f, 0.55f)); ghostMesh = new Mesh { name = "Ghost", hideFlags = HideFlags.DontSave }; var full = new Strip(d); full.Set(1f); full.Compute(); full.Fill(ghostMesh, null, null, 0f); ghost = new GameObject("Ghost"); ghost.transform.SetParent(Body, false); ghost.transform.localPosition = Vector3.up * 0.004f; ghost.AddComponent<MeshFilter>().sharedMesh = ghostMesh; var r = ghost.AddComponent<MeshRenderer>(); r.sharedMaterial = ghostMat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; ghost.SetActive(false); tongs = GameAssets.Spawn("Tool_Tongs", Body); foreach (var q in tongs.GetComponentsInChildren<Renderer>()) q.sharedMaterial = GameAssets.I.toy; tongs.transform.localPosition = Items.U(Mid_ ? 0f : 0.06f, 0f, 0f); tongs.transform.localRotation = Quaternion.Euler(0f, Mid_ ? 90f : 180f, 0f); tongs.SetActive(false);
            haloMat = new Material(GameAssets.I.blob); haloMat.SetFloat("_Ring", -1f); haloMat.renderQueue = 3050; var hq = Quad.Make("Halo", Body, haloMat); halo = hq.GetComponent<Renderer>(); halo.enabled = false; hq.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); hq.transform.localPosition = d.Mid + Vector3.up * 0.22f; hq.transform.localScale = new Vector3(d.Half.x * 2f * 1.35f + 0.9f, d.Half.y * 2f + 1.5f, 1f); Draw();
        }
        Renderer halo; Material haloMat;
        GameObject tongs; bool Mid_ { get { return d.anchor > 0.25f; } } public void Tongs(bool on) { if (tongs.activeSelf != on) { tongs.SetActive(on); if (on) Juice.Pop(tongs.transform, 1.1f); } }

        public const float InFire = 1.0f;
        /// <summary>The pose in the hearth: across the coals, the broad side to the player, the held end to the right.</summary>
        public void FirePose(out Vector3 p, out Quaternion q)
        {
            strip.Compute(); if (Mid_) q = Quaternion.Euler(38f, 0f, 0f) * Quaternion.Euler(0f, -10f, 0f); else { var f = new Vector3(0.93f, 0.13f, -0.30f).normalized; var n = Vector3.ProjectOnPlane(new Vector3(0f, 0.74f, 0.67f), f).normalized; q = Quaternion.LookRotation(Vector3.Cross(-f, n), n); } int s = Mathf.RoundToInt(N * 0.54f); var c = Mid_ ? d.Mid * strip.Done : Items.U(strip.c[s].x, strip.c[s].y, 0f); p = Smithy.Fire - q * ((Lie + c) * InFire);
        }
        /// <summary>Head down over the water barrel.</summary>
        public void DivePose(out Vector3 p, out Quaternion q)
        {
            strip.Compute(); var c = Vector2.zero; float lo = 1e9f; for (int i = 0; i <= N; i++) c += strip.c[i] / (N + 1); q = Mid_ ? Quaternion.LookRotation(Vector3.up, Vector3.forward) : Quaternion.LookRotation(Vector3.right, Vector3.forward); var o = q * ((Lie + Items.U(c.x, c.y, 0f)) * 0.42f); for (int i = 0; i <= N; i++) lo = Mathf.Min(lo, (q * ((Lie + Items.U(strip.c[i].x, strip.c[i].y, 0f)) * 0.42f)).y); p = Smithy.Barrel + new Vector3(-o.x, 0.35f - lo, -o.z);
        }
        void OnDestroy() { Destroy(mesh); Destroy(ghostMesh); Destroy(mat); Destroy(ghostMat); Destroy(haloMat); if (Hot == this) Shader.SetGlobalVector("_HotC", Vector4.zero); } static Billet Hot;
        /// <summary>Where the strip lies when the middle of the finished blade is over the origin.</summary>
        Vector3 Lie { get { return -d.Mid + Vector3.up * Mathf.Max(0.05f, d.rawT); } }

        void Draw() { strip.Compute(); strip.Fill(mesh, dirt, glow, Rough); Ghost(); fresh = false; }
        static Color32[] gc;
        void Ghost() { if (!ghost.activeSelf) return; int V = Strip.Verts; if (gc == null) gc = new Color32[V]; for (int i = 0; i < V; i++) { int s = Mathf.Min(N, i / (P * 2)); if (i >= (N + 1) * P * 2) s = i < (N + 1) * P * 2 + P ? 0 : N; float k = strip.K(s); gc[i] = new Color32(255, 255, 255, (byte)(255f * (1f - 0.92f * k * k))); } ghostMesh.SetColors(gc); }

        // ------------------------------------------------------------------ steps
        public void Begin(Step s)
        {
            step = s; ghost.SetActive(s == Step.Bash); if (s == Step.Fit) bodyTo = -d.BoxMid; fresh = true;
        }
        public float Total { get { return step == Step.Heat ? heat : step == Step.Bash ? Mathf.Min(0.999f, strip.Done / 0.93f) : step == Step.Grind ? rub : step == Step.Fit ? (float)slot / d.slots.Length : 1f; } }
        public bool Formed { get { return strip.Done >= 0.93f; } }
        public bool Clean { get { return rub >= 0.93f; } }

        /// <summary>The place of the strip next to a point: section, distance from its line, reached or not.</summary>
        int Near(Vector3 world, out float lat, out float dist)
        {
            var p = Body.InverseTransformPoint(world); var q = new Vector2(-p.x, -p.z); int best = 0; float bd = 1e9f; for (int i = 0; i <= N; i++) { float e = (strip.c[i] - q).sqrMagnitude; if (e < bd) { bd = e; best = i; } }
            float a = strip.ang[best]; var o = q - strip.c[best]; lat = -Mathf.Sin(a) * o.x + Mathf.Cos(a) * o.y; dist = o.magnitude; return best;
        }
        /// <summary>Is the metal (or the place where it should be) under this spot of the anvil?</summary>
        public bool Reach(Vector3 world, float more) { float lat, dist; int i = Near(world, out lat, out dist); return dist < Mathf.Max(d.l[i], d.r[i], d.rawW) + more; }

        /// <summary>One blow: how much moved, -1 = the metal is too cold.</summary>
        public float Strike(Vector3 world, float R, float force)
        {
            float lat, dist; int b = Near(world, out lat, out dist); float w = Mathf.Max(0.07f, lat > 0f ? Mathf.Lerp(d.rawW, d.l[b], strip.kl[b]) : Mathf.Lerp(d.rawW, d.r[b], strip.kr[b])), side = Mathf.Clamp(lat / w, -1.2f, 1.2f), fl = Mathf.Clamp01(0.74f + 0.46f * side), fr = Mathf.Clamp01(0.74f - 0.46f * side), sum = 0f; bool cold = heat < 0.28f; if (cold) force *= 0.12f;
            for (int i = 0; i <= N; i++)
            {
                float ds = Mathf.Abs(strip.arc[i] - strip.arc[b]) / R; if (ds > 2f) continue; float g = Mathf.Exp(-ds * ds * 1.5f); glow[i] = Mathf.Max(glow[i], cold ? 0f : g); g *= force; float x = strip.kl[i], y = strip.kr[i]; strip.kl[i] = Mathf.Min(1f, x + g * fl); strip.kr[i] = Mathf.Min(1f, y + g * fr); sum += strip.kl[i] - x + strip.kr[i] - y;
            }
            dentV = -2.2f; fresh = true; return cold ? -1f : sum;
        }

        /// <summary>The grinder takes the black scale off, along the line of sight.</summary>
        public float Rub(Vector3 world, Vector3 dir, float R, float amount)
        {
            var o = Body.InverseTransformPoint(world); var q = Body.InverseTransformDirection(dir).normalized; float took = 0f, R2 = R * R;
            for (int i = 0; i <= N; i++) { if ((strip.Point(i, 3) - o).sqrMagnitude > (R + 0.8f) * (R + 0.8f)) continue; for (int m = 0; m <= 6; m++) { int k = i * P + m; if (dirt[k] <= 0f) continue; var e = strip.Point(i, m) - o; float t = Vector3.Dot(e, q), x = e.sqrMagnitude - t * t; if (x >= R2) continue; float g = Mathf.Min(dirt[k], Mathf.Min(1f, (1f - x / R2) * 1.7f) * amount); dirt[k] -= g; took += g; if (m > 0 && m < 6) dirt[i * P + P - m] = dirt[k]; } }
            if (took > 0f) { dirty = true; float s = 0f; for (int i = 0; i <= N; i++) for (int m = 0; m <= 6; m++) s += dirt[i * P + m]; rub = Mathf.Min(0.999f, (1f - s / ((N + 1) * 7f)) / 0.95f); } return took;
        }

        public void FinishBash() { strip.Set(1f); for (int i = 0; i <= N; i++) glow[i] = 1f; Rough = 0f; ghost.SetActive(false); fresh = true; }
        public void FinishGrind() { for (int i = 0; i < dirt.Length; i++) dirt[i] = 0f; rub = 1f; dirty = true; }
        /// <summary>A choice is fitted; it flies in from the given place (world).</summary>
        public Vector3 Put(int choice, Vector3 from) { parts[slot] = choice; Vector3 c = Vector3.zero; var l = Items.Fit(d, slot, choice, Body); foreach (var g in l) { var f = new Fitting { t = g.transform, to = g.transform.localPosition, q = g.transform.localRotation }; f.from = Body.InverseTransformPoint(from); f.t.localPosition = f.from; flying.Add(f); c += Body.TransformPoint(f.to); } slot++; return c / Mathf.Max(1, l.Count); }

        /// <summary>A place with work left, for the helpers and the test player.</summary>
        public bool Todo(Vector3 near, float luck, out Vector3 at)
        {
            at = transform.position; float best = 1e9f; bool any = false;
            if (step == Step.Bash) { for (int i = 2; i <= N - 2; i += 2) for (int s = 0; s < 2; s++) { float k = s == 0 ? strip.kl[i] : strip.kr[i]; if (k > 0.96f) continue; var c = strip.c[i]; float a = strip.ang[i], w = (s == 0 ? Mathf.Lerp(d.rawW, d.l[i], k) : -Mathf.Lerp(d.rawW, d.r[i], k)) * 0.45f; var p = Body.TransformPoint(Items.U(c.x - Mathf.Sin(a) * w, c.y + Mathf.Cos(a) * w, 0.05f)); float q = k * 1.4f + (p - near).magnitude * 0.35f + UnityEngine.Random.value * luck; if (q < best) { best = q; at = p; any = true; } } return any; }
            if (step == Step.Grind) { for (int i = 0; i <= N; i++) for (int m = 0; m <= 6; m++) { if (dirt[i * P + m] < 0.12f) continue; var p = Body.TransformPoint(strip.Point(i, m)); float q = (p - near).magnitude + UnityEngine.Random.value * luck; if (q < best) { best = q; at = p; any = true; } } } return any;
        }
        public Vector3 Centre { get { return Body.TransformPoint(step >= Step.Fit ? d.BoxMid : strip.Point(N / 2, 2)); } }
        public Vector3 SlotPlace { get { return slot < d.slots.Length ? Body.TransformPoint(d.slots[slot].Place(0)) : Centre; } }

        // ------------------------------------------------------------------ moving
        Vector3 p0, p1; Quaternion q0, q1; float s0, s1, mt = 1f, mTime, mArc;
        public void Move(Vector3 to, Quaternion rot, float scale, float time, float arc) { p0 = transform.position; q0 = transform.rotation; s0 = transform.localScale.x; p1 = to; q1 = rot; s1 = scale; mt = 0f; mTime = Mathf.Max(0.01f, time); mArc = arc; Moving = true; }
        public void Place(Vector3 to, Quaternion rot, float scale) { transform.position = to; transform.rotation = rot; transform.localScale = Vector3.one * scale; Moving = false; mt = 1f; }
        public void Shine() { shine = transform.position.y - 0.6f; }

        public void Tick(float dt)
        {
            if (Moving) { mt = Mathf.Min(1f, mt + dt / mTime); float u = mt * mt * (3f - 2f * mt); transform.position = Vector3.LerpUnclamped(p0, p1, u) + Vector3.up * (4f * mArc * mt * (1f - mt)); transform.rotation = Quaternion.Slerp(q0, q1, u); transform.localScale = Vector3.one * Mathf.Lerp(s0, s1, u); if (mt >= 1f) Moving = false; }
            for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.012f) { float h = Mathf.Min(left, 0.012f); dentV += (-dent * 520f - dentV * 22f) * h; dent += dentV * h; } dent = Mathf.Clamp(dent, -0.09f, 0.09f); Body.localPosition = Vector3.Lerp(Body.localPosition, bodyTo + (step == Step.Bash ? Vector3.up * dent * 0.35f : Vector3.zero), step == Step.Bash ? 1f : 1f - Mathf.Exp(-9f * dt));
            bool any = false; for (int i = 0; i <= N; i++) if (glow[i] > 0f) { glow[i] = Mathf.Max(0f, glow[i] - dt * 2.4f); any = true; } if (fresh) { Draw(); dirty = false; } else if (any || dirty) { strip.Colors(mesh, dirt, glow); dirty = false; }
            for (int i = flying.Count - 1; i >= 0; i--) { var f = flying[i]; f.time += dt / 0.34f; float u = Mathf.Clamp01(f.time); u = u * u * (3f - 2f * u); f.t.localPosition = Vector3.Lerp(f.from, f.to, u) + Vector3.up * (0.9f * u * (1f - u)); f.t.localRotation = Quaternion.Euler(0f, 0f, 360f * (1f - u)) * f.q; if (f.time >= 1f) { f.t.localPosition = f.to; f.t.localRotation = f.q; flying.RemoveAt(i); if (Landed != null) Landed(f.t.position); } }
            mat.SetFloat(idHeat, heat); if (shine > -0.9f) { shine += dt * 3f; if (shine > transform.position.y + 3.5f) shine = -1f; mat.SetFloat(idShine, shine); } if (coloured > 0f) coloured -= dt;
            Hot = this; var c = transform.position; float q = Mathf.Clamp01((heat - 0.15f) / 0.6f); Shader.SetGlobalVector("_HotP", new Vector4(c.x, c.y + 0.35f, c.z, 0.9f)); Shader.SetGlobalVector("_HotC", new Vector4(1.8f, 0.64f, 0.15f, 0f) * q); halo.enabled = q > 0.02f; if (halo.enabled) haloMat.SetColor(idColor, new Color(1f, Mathf.Lerp(0.22f, 0.66f, heat), Mathf.Lerp(0.05f, 0.20f, heat), q * (0.46f + 0.05f * Mathf.Sin(Time.time * 9f))));
        }
        public Action<Vector3> Landed; public bool Flying { get { return flying.Count > 0; } }
    }
}
