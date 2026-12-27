using System.Collections.Generic;
using UnityEngine;

namespace Dig
{
    public enum Act { Rest, Idle, Wake, Roar, Dance, Fly }

    /// <summary>
    /// A finished skeleton: one mesh out of all bones, moved by code. The matrices of the bones go to the shader, so even a full museum
    /// costs next to nothing.
    /// </summary>
    public class Skeleton : MonoBehaviour
    {
        class Rig { public Mesh mesh; public int[] order; public int[] role, side; public Vector3[] pivot; public int hips = -1; public bool fly, swim, four; }
        static readonly Dictionary<string, Rig> rigs = new Dictionary<string, Rig>(); static readonly int idBones = Shader.PropertyToID("_Bones"), idSkin = Shader.PropertyToID("_Skin"), idEyes = Shader.PropertyToID("_Eyes"), idShine = Shader.PropertyToID("_Shine");
        const int Skull = 0, Jaw = 1, Neck = 2, Ribs = 3, Hips = 4, Tail = 5, Tail2 = 6, Leg = 7, Fore = 8, Hind = 9, Arm = 10, Wing = 11, Fin = 12, Club = 13, Other = 14; public const int Max = 20;
        public DinoData d; public Act act = Act.Rest; public BoneKind kind; Rig rig; MeshRenderer r; MaterialPropertyBlock mpb; readonly Vector4[] rows = new Vector4[Max * 3]; Matrix4x4[] m; float t, seed, eyes, actT, shine = -1f, wake; public bool frozen; public float lookYaw, roarPitch; public float Top { get { return d.top; } }

        static int Role(string id) { if (id == "skull") return Skull; if (id == "jaw") return Jaw; if (id.StartsWith("neck")) return Neck; if (id == "ribs") return Ribs; if (id == "hips") return Hips; if (id == "tail1") return Tail; if (id == "tail2" || id == "tip") return Tail2; if (id.StartsWith("fleg")) return Fore; if (id.StartsWith("hleg")) return Hind; if (id.StartsWith("leg")) return Leg; if (id.StartsWith("arm_")) return Arm; if (id.StartsWith("wing")) return Wing; if (id.StartsWith("fin")) return Fin; if (id == "club" || id == "spikes") return Club; return Other; }

        static Rig Make(DinoData d)
        {
            Rig g; if (rigs.TryGetValue(d.id, out g) && g.mesh != null) return g; g = new Rig(); int n = d.pieces.Length; g.role = new int[n]; g.side = new int[n]; g.pivot = new Vector3[n]; var order = new List<int>(); var v = new List<Vector3>(); var nn = new List<Vector3>(); var c = new List<Color32>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int guard = 0; order.Count < n && guard < n + 2; guard++) for (int i = 0; i < n; i++) if (!order.Contains(i) && (d.pieces[i].parentIndex < 0 || order.Contains(d.pieces[i].parentIndex))) order.Add(i); g.order = order.ToArray(); int skull = 0;
            for (int i = 0; i < n; i++)
            {
                var p = d.pieces[i]; g.role[i] = Role(p.id); g.side[i] = p.pivotU.x > 0.02f ? 1 : p.pivotU.x < -0.02f ? -1 : p.centre.x > 0.02f ? 1 : p.centre.x < -0.02f ? -1 : 0; g.pivot[i] = p.pivotU; if (g.role[i] == Hips) g.hips = i; if (g.role[i] == Skull) skull = i; g.fly |= g.role[i] == Wing && d.id == "ptera"; g.swim |= g.role[i] == Fin; g.four |= g.role[i] == Fore; int b = v.Count; v.AddRange(p.v); nn.AddRange(p.n); for (int k = 0; k < p.verts; k++) { c.Add(new Color32(p.ao[k], (byte)(k * 97 % 256), 0, 0)); uv.Add(new Vector2(i, 0f)); } foreach (var x in p.t) t.Add(b + x);
            }
            // glowing eyes on both sides
            foreach (var e in d.eye) for (int s = -1; s <= 1; s += 2) { const int A = 10, B = 6; int b = v.Count; var o = new Vector3(e.x * s * 0.94f, e.y, e.z); float q = e.w * 0.92f; for (int j = 0; j <= B; j++) for (int i = 0; i <= A; i++) { float u = i * Mathf.PI * 2f / A, w = j * Mathf.PI / B; var k = new Vector3(Mathf.Sin(w) * Mathf.Cos(u), Mathf.Cos(w), Mathf.Sin(w) * Mathf.Sin(u)); v.Add(o + k * q); nn.Add(k); c.Add(new Color32(255, 128, 255, 0)); uv.Add(new Vector2(skull, 0f)); } for (int j = 0; j < B; j++) for (int i = 0; i < A; i++) { int k = b + j * (A + 1) + i; t.Add(k); t.Add(k + 1); t.Add(k + A + 1); t.Add(k + 1); t.Add(k + A + 2); t.Add(k + A + 1); } }
            g.mesh = new Mesh { name = "Skeleton_" + d.id, hideFlags = HideFlags.DontSave }; g.mesh.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16; g.mesh.SetVertices(v); g.mesh.SetNormals(nn); g.mesh.SetColors(c); g.mesh.SetUVs(0, uv); g.mesh.SetTriangles(t, 0); g.mesh.RecalculateBounds(); var bo = g.mesh.bounds; bo.Expand(1.6f); g.mesh.bounds = bo; rigs[d.id] = g; return g;
        }

        public static Skeleton Create(DinoData d, BoneKind kind, Transform parent)
        {
            var go = new GameObject("Skeleton_" + d.id); go.transform.SetParent(parent, false); var s = go.AddComponent<Skeleton>(); s.d = d; s.kind = kind; s.rig = Make(d); go.AddComponent<MeshFilter>().sharedMesh = s.rig.mesh; s.r = go.AddComponent<MeshRenderer>(); s.r.sharedMaterial = kind.Mat(); s.mpb = new MaterialPropertyBlock(); s.m = new Matrix4x4[d.pieces.Length]; s.seed = Random.value * 50f; s.Pose(); return s;
        }

        public void Play(Act a) { act = a; actT = 0f; }
        public bool Eyes { set { wantEyes = value ? 1f : 0f; } } float wantEyes; public float Beat { get; private set; }
        public void Shine() { shine = transform.position.y - 0.4f; }
        public bool Flies { get { return rig.fly; } }

        void Update()
        {
            if (frozen) return; float dt = Time.deltaTime; if (dt <= 0f) return; t += dt; actT += dt; eyes = Mathf.MoveTowards(eyes, wantEyes, dt * 3f); if (shine > -0.9f) { shine += dt * 3.2f; if (shine > transform.position.y + 5f) shine = -1f; } if (act == Act.Rest && eyes <= 0f && shine < 0f && !dirty) return; dirty = false; Pose();
        }
        bool dirty = true;
        public void Still(Act a, float time) { act = a; actT = time; t = time; eyes = wantEyes = 1f; frozen = true; Pose(); }

        // ------------------------------------------------------------------ poses
        static float S(float x) { return Mathf.Sin(x); }
        static float Ease(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }
        static float Hump(float x, float a, float b, float c, float d) { return Ease((x - a) / Mathf.Max(0.001f, b - a)) * (1f - Ease((x - c) / Mathf.Max(0.001f, d - c))); }

        void Pose()
        {
            float T = t + seed, idle = act == Act.Rest ? 0f : 1f, roar = 0f, dance = 0f, shiver = 0f; if (act == Act.Wake) { shiver = Hump(actT, 0f, 0.15f, 0.55f, 0.8f); idle = Ease(actT * 1.5f); } if (act == Act.Roar) roar = Hump(actT, 0f, 0.30f, 1.35f, 1.85f); if (act == Act.Dance) dance = Ease(actT * 2.5f); bool air = rig.fly;
            float beat = T * Mathf.PI * 2f * 1.05f; if (act == Act.Dance) beat = actT * Mathf.PI * 2f * 1.05f; Beat = Mathf.Abs(S(beat)); float hop = dance * Beat * 0.16f, tremble = roar * S(T * 55f); float squash = 1f - dance * 0.05f * (1f - Beat) + S(T * 2.1f) * 0.008f * idle, wide = 1f + (1f - squash) * 0.5f;
            // the body as a whole
            var root = Vector3.up * hop; var rq = Quaternion.Euler(0f, dance * S(beat) * 15f, dance * S(beat) * 7f); if (air) { root.y += 0.12f * S(T * 2.4f) * idle + 0.25f * dance + 0.12f * idle; rq = Quaternion.Euler(-6f * idle + S(T * 1.3f) * 4f * idle, dance * S(beat) * 24f, S(T * 0.9f) * 6f * idle + dance * S(beat) * 14f); } var piv = rig.hips >= 0 ? rig.pivot[rig.hips] : Vector3.zero; piv.x = 0f; float lean = -roar * (rig.four || rig.swim ? 7f : 15f) - tremble * 0.6f;
            var R = Matrix4x4.TRS(root, rq, new Vector3(wide, squash, wide)); int n = d.pieces.Length;
            foreach (int i in rig.order)
            {
                float x = 0f, y = 0f, z = 0f, s = rig.side[i]; switch (rig.role[i])
                {
                    case Hips: if (!rig.four && !rig.swim) x = lean; break;
                    case Ribs: x = S(T * 2.1f) * 1.2f * idle + (rig.four || rig.swim ? lean : -roar * 4f); z = dance * S(beat + 0.4f) * 4f; break;
                    case Neck: y = (S(T * 0.55f) * 9f + lookYaw * 0.5f) * idle; x = S(T * 1.3f) * 3f * idle - roar * 12f + dance * S(beat * 2f) * 6f; z = dance * S(beat) * 8f; break;
                    case Skull: y = (S(T * 0.55f - 0.5f) * 11f + lookYaw * 0.5f) * idle; x = S(T * 1.3f + 0.7f) * 4f * idle - roar * 16f + dance * S(beat * 2f + 0.6f) * 9f; z = S(T * 0.7f) * 4f * idle - dance * S(beat) * 12f + tremble * 1.5f; break;
                    case Jaw: x = roar * (30f + S(T * 40f) * 4f) + idle * Mathf.Max(0f, S(T * 1.7f) * S(T * 0.43f)) * 9f + dance * Mathf.Abs(S(beat * 2f)) * 14f; break;
                    case Tail: y = S(T * 1.6f) * 9f * idle - dance * S(beat) * 20f; x = roar * 13f + S(T * 1.1f) * 3f * idle; break;
                    case Tail2: y = S(T * 1.6f - 0.8f) * 12f * idle - dance * S(beat - 0.6f) * 26f; x = roar * 12f + S(T * 1.1f - 0.5f) * 4f * idle; break;
                    case Club: y = S(T * 1.6f - 1.4f) * 12f * idle - dance * S(beat - 1.2f) * 26f; break;
                    case Leg: if (air) x = 18f * idle + S(T * 2.4f + s) * 6f * idle; else { x = -lean + dance * S(beat) * s * 15f; z = -dance * S(beat) * 7f; } break;
                    case Fore: x = -lean * 1.0f + dance * S(beat) * s * 17f - roar * 4f; break;
                    case Hind: x = -lean * 1.0f - dance * S(beat) * s * 17f; break;
                    case Arm: x = S(T * 1.9f + s) * 6f * idle - roar * 26f - dance * (S(beat + s * 1.57f) * 34f + 14f); z = s * (roar * 26f + dance * 12f); break;
                    case Wing: { float f = air ? S(T * 6.2f) * 24f * idle + dance * S(beat * 2f) * 10f : S(T * 2.2f) * 7f * idle; z = s * (f + roar * 24f + dance * S(beat * 2f) * 20f); y = s * (S(T * 6.2f - 0.8f) * 4f * (air ? idle : 0f)); x = -roar * 8f; } break;
                    case Fin: { float f = d.pieces[i].id.Contains("_b") ? 1.4f : 0f; z = s * (S(T * 2.0f - f) * 10f * idle + dance * S(beat * 2f + f) * 18f + roar * 16f); x = S(T * 2.0f - f + 1.2f) * 9f * idle; } break;
                }
                if (shiver > 0f) { x += S(T * 47f + i * 3.1f) * 6f * shiver; y += S(T * 41f + i * 5.7f) * 6f * shiver; z += S(T * 53f + i * 1.9f) * 6f * shiver; }
                int p = d.pieces[i].parentIndex; var c = rig.pivot[i]; var q = Quaternion.Euler(x, y, z); var L = Matrix4x4.TRS(c - q * c, q, Vector3.one); m[i] = (p < 0 ? R : m[p]) * L;
            }
            for (int i = 0; i < n && i < Max; i++) { rows[i * 3] = m[i].GetRow(0); rows[i * 3 + 1] = m[i].GetRow(1); rows[i * 3 + 2] = m[i].GetRow(2); }
            mpb.SetVectorArray(idBones, rows); mpb.SetFloat(idSkin, 1f); mpb.SetFloat(idEyes, eyes); mpb.SetFloat(idShine, shine); r.SetPropertyBlock(mpb);
        }

        /// <summary>Points all over the bones in the present pose (world), for framing a picture.</summary>
        public IEnumerable<Vector3> Points() { for (int i = 0; i < d.pieces.Length; i++) { var p = d.pieces[i]; foreach (int k in p.sm) yield return transform.TransformPoint(m[i].MultiplyPoint3x4(p.v[k])); } }
        /// <summary>The middle of a bone as it stands now (world).</summary>
        public Vector3 At(string id) { int i = d.Index(id); return i < 0 ? transform.position : transform.TransformPoint(m[i].MultiplyPoint3x4(d.pieces[i].centre)); }
        public Vector3 Mouth { get { return At("jaw"); } }
    }
}
