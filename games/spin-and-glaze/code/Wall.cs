using System.Collections.Generic;
using UnityEngine;

namespace Potter
{
    /// <summary>
    /// The clay itself: a radius for every height. A ragged heap is slapped into a neat lump, paws pull it along the customer's outline;
    /// the mesh follows all the time.
    /// </summary>
    public class Wall
    {
        public const int N = PotData.N; const float Tau = 2f * Mathf.PI; public readonly PotData d; public readonly float[] r = new float[N]; public float rise = 1f, open = 1f, lump, squash, wob, phase, floor = 0.10f;
        class Dent { public float a, y, deep; } readonly List<Dent> dents = new List<Dent>();
        Mesh mesh; int na, nh, ni; Vector3[] v, nn; Vector4[] tg; Vector2[] uv; float[] sin, cos;

        public Wall(PotData d) { this.d = d; Array_(d.r); }
        void Array_(float[] from) { for (int i = 0; i < N; i++) r[i] = from[i]; }
        public float Top { get { return d.H * rise; } }
        public float R(float h) { float x = Mathf.Clamp(h, 0f, 0.99999f) * (N - 1); int i = (int)x; return Mathf.Lerp(r[i], r[i + 1], x - i); }

        // ------------------------------------------------------------------ the lump
        public float LumpTop { get { return 0.50f * d.H + 0.06f; } }
        /// <summary>share 0 = a ragged heap, 1 = a round lump.</summary>
        public void Heap(float share) { float s = share * share * (3f - 2f * share), high = Mathf.Lerp(1.02f, LumpTop, s), wide = Mathf.Lerp(0.58f, 0.80f, s); rise = high / d.H; open = 0f; lump = 1f - s; for (int i = 0; i < N; i++) { float h = i / (N - 1f); r[i] = Mathf.Max(0.02f, wide * Mathf.Pow(1f - Mathf.Pow(h, 2.7f), 1f / 2.2f) * (0.90f + 0.10f * Mathf.Min(1f, h / 0.10f))); } }
        public void Slap(float ang, float y) { dents.Add(new Dent { a = ang, y = y, deep = 0.17f }); squash = 1f; }
        public void Relax(float dt) { squash = Mathf.Max(0f, squash - dt * 3.2f); for (int i = dents.Count - 1; i >= 0; i--) { dents[i].deep *= Mathf.Exp(-3.4f * dt); if (dents[i].deep < 0.004f) dents.RemoveAt(i); } }

        // ------------------------------------------------------------------ shaping
        public const float Near = 0.036f;
        /// <summary>A place (0..1) is right: high enough and as wide as in the drawing.</summary>
        public bool Fits(int i) { return Mathf.Abs(r[i] - d.r[i]) < Near; }
        public float Match { get { int n = 0; for (int i = 0; i < N; i++) if (Fits(i)) n++; return (float)n / N; } }
        /// <summary>The paws pull the wall at height y to the radius x; close to the outline it snaps to it. Returns how much moved.</summary>
        public float Press(float x, float y, float R0, float speed, float dt, bool free)
        {
            float top = Top, moved = 0f; y = Mathf.Clamp(y, 0f, top); float aim = d.R(y / top); x = Mathf.Abs(x); bool snap = !free || Mathf.Abs(x - aim) < 0.17f || x < aim * 0.55f; float hard = free && x < aim * 0.55f ? 0.45f : 1f;
            for (int i = 0; i < N; i++) { float h = i / (N - 1f), u = (h * top - y) / R0, w = Mathf.Exp(-u * u); if (w < 0.02f) continue; float goal = snap ? d.r[i] : Mathf.Clamp(x + d.r[i] - aim, 0.03f, 1.16f), k = 1f - Mathf.Exp(-speed * hard * w * dt), m = (goal - r[i]) * k; r[i] += m; moved += Mathf.Abs(m); } return moved;
        }
        /// <summary>The clay grows and its mouth opens while it is worked.</summary>
        public void Grow(float dt, float speed) { rise = Mathf.MoveTowards(rise, 1f, dt * speed * (1f - LumpTop / d.H)); open = Mathf.MoveTowards(open, 1f, dt * speed * 1.3f); float k = 1f - Mathf.Exp(-2.4f * dt); for (int i = N * 3 / 4; i < N; i++) { float least = Mathf.Min(0.30f, d.r[i]); if (r[i] < least) r[i] += (least - r[i]) * k; } Even(dt * 3f); }
        /// <summary>Wet clay has no sharp steps where nobody has shaped it yet.</summary>
        void Even(float k) { k = Mathf.Min(0.25f, k); float a = r[0]; for (int i = 1; i + 1 < N; i++) { float q = r[i]; if (!Fits(i)) r[i] += ((a + r[i + 1]) * 0.5f - q) * k; a = q; } }
        public void Settle(float k) { for (int i = 0; i < N; i++) r[i] += (d.r[i] - r[i]) * k; rise += (1f - rise) * k; open += (1f - open) * k; if (k >= 1f) { rise = open = 1f; lump = squash = wob = 0f; dents.Clear(); } }
        /// <summary>The height (0..1) that needs hands most, near this one.</summary>
        public float Worst(float near) { float best = 0.004f; int at = -1; for (int i = 1; i < N; i++) { float h = i / (N - 1f), c = Mathf.Abs(r[i] - d.r[i]) * (1.4f - Mathf.Abs(h - near)); if (Fits(i)) continue; if (c > best) { best = c; at = i; } } return at < 0 ? -1f : at / (N - 1f); }

        // ------------------------------------------------------------------ where a ray meets the clay (space of the pot)
        bool Inside(Vector3 p) { float top = Top; if (p.y < 0f || p.y > top) return false; float q = R(p.y / top); return p.x * p.x + p.z * p.z <= q * q; }
        public bool Hit(Vector3 o, Vector3 dir, out Vector3 p)
        {
            p = o; float far = (o - new Vector3(0f, Top * 0.5f, 0f)).magnitude, t0 = Mathf.Max(0.1f, far - 1.7f), t1 = far + 1.7f, last = t0; for (float t = t0; t <= t1; t += 0.035f) { if (Inside(o + dir * t)) { float a = last, b = t; for (int i = 0; i < 10; i++) { float m = (a + b) * 0.5f; if (Inside(o + dir * m)) b = m; else a = m; } p = o + dir * b; return true; } last = t; } return false;
        }
        /// <summary>Direction out of the wall at this angle and height.</summary>
        public Vector3 Normal(float ang, float h) { const float e = 0.012f; float dr = R(Mathf.Min(1f, h + e)) - R(Mathf.Max(0f, h - e)), dy = (Mathf.Min(1f, h + e) - Mathf.Max(0f, h - e)) * Top; return new Vector3(Mathf.Sin(ang) * dy, -dr, Mathf.Cos(ang) * dy).normalized; }
        public Vector3 Point(float ang, float h) { float q = R(h); return new Vector3(Mathf.Sin(ang) * q, h * Top, Mathf.Cos(ang) * q); }

        // ------------------------------------------------------------------ mesh: foot, outside (uv.y 0..1), lip and inside (uv.y > 1)
        public Mesh Build(int na, int nh, int ni, bool moves)
        {
            this.na = na; this.nh = nh; this.ni = ni; int rows = Rows, n = rows * (na + 1); v = new Vector3[n]; nn = new Vector3[n]; tg = new Vector4[n]; uv = new Vector2[n]; sin = new float[na + 1]; cos = new float[na + 1]; for (int a = 0; a <= na; a++) { sin[a] = Mathf.Sin(a % na * Tau / na); cos[a] = Mathf.Cos(a % na * Tau / na); }
            for (int i = 0; i < rows; i++) { float y = i == 0 ? 2.5f : i <= nh + 1 ? (i - 1f) / nh : i <= nh + 4 ? 1.01f * (1f + 0.01f * (i - nh - 1)) : 1.05f + 0.95f * (i - nh - 4) / (ni + 1f); for (int a = 0; a <= na; a++) uv[i * (na + 1) + a] = new Vector2((float)a / na, y); }
            var tr = new int[(rows - 1) * na * 6]; int k = 0; for (int i = 0; i + 1 < rows; i++) for (int a = 0; a < na; a++) { int o = i * (na + 1) + a, q = o + na + 1; tr[k++] = o; tr[k++] = q; tr[k++] = o + 1; tr[k++] = o + 1; tr[k++] = q; tr[k++] = q + 1; }
            mesh = new Mesh { name = "Pot_" + d.id, hideFlags = HideFlags.DontSave }; if (n > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32; if (moves) mesh.MarkDynamic(); Points(); float vol = 0f; for (int i = 0; i < tr.Length; i += 3) vol += Vector3.Dot(v[tr[i]], Vector3.Cross(v[tr[i + 1]], v[tr[i + 2]])); if (vol < 0f) for (int i = 0; i < tr.Length; i += 3) { int x = tr[i + 1]; tr[i + 1] = tr[i + 2]; tr[i + 2] = x; }
            mesh.vertices = v; mesh.normals = nn; mesh.tangents = tg; mesh.uv = uv; mesh.triangles = tr; mesh.bounds = new Bounds(new Vector3(0f, 0.95f, 0f), new Vector3(2.9f, 2.5f, 2.9f)); if (!moves) { mesh.UploadMeshData(true); v = nn = null; tg = null; uv = null; } return mesh;
        }
        int Rows { get { return nh + ni + 6; } }
        public void Redraw() { if (v == null) return; Points(); mesh.vertices = v; mesh.normals = nn; mesh.tangents = tg; }

        static float Bumps(float a, float h) { return 0.50f * Mathf.Sin(2f * a + 1.3f + 3f * h) + 0.36f * Mathf.Sin(3f * a - 8f * h + 0.7f) + 0.26f * Mathf.Sin(5f * a + 9f * h + 2f); }
        void Points()
        {
            float top = Top, w = d.wall, low = Mathf.Lerp(0.97f, floor, open), bounce = Mathf.Sin(squash * 9f) * squash, sy = 1f - 0.20f * bounce, sx = 1f + 0.10f * bounce; int rows = Rows, m = na + 1; bool rough = lump > 0.004f || dents.Count > 0; float px = Mathf.Cos(phase), pz = Mathf.Sin(phase);
            for (int i = 0; i < rows; i++)
            {
                float q, y, nr, ny, h; if (i == 0) { q = 0f; y = 0f; h = 0f; nr = 0f; ny = -1f; }
                else if (i <= nh + 1) { h = (i - 1f) / nh; q = R(h); y = h * top; float a = Mathf.Max(0f, h - 0.012f), b = Mathf.Min(1f, h + 0.012f), dr = R(b) - R(a), dy = (b - a) * top, l = 1f / Mathf.Sqrt(dr * dr + dy * dy + 1e-9f); nr = dy * l; ny = -dr * l; }
                else if (i <= nh + 4) { int k = i - nh - 1; h = 1f; float r1 = R(1f), ww = Mathf.Min(w, r1); q = r1 - ww * (k == 1 ? 0.25f : k == 2 ? 0.75f : 1f); y = top + (k < 3 ? 0.022f * Mathf.Min(1f, ww / 0.05f) : 0f); nr = k == 1 ? 0.5f : k == 2 ? -0.5f : -0.95f; ny = k < 3 ? 0.86f : 0.3f; }
                else { float t = (i - nh - 4f) / (ni + 1f); h = Mathf.Lerp(1f, low, t); bool end = i == rows - 1; q = end ? 0f : Mathf.Max(0f, R(h) - w); y = h * top; float a = Mathf.Max(0f, h - 0.012f), b = Mathf.Min(1f, h + 0.012f), dr = R(b) - R(a), dy = (b - a) * top, l = 1f / Mathf.Sqrt(dr * dr + dy * dy + 1e-9f); nr = end ? 0f : -dy * l; ny = end ? 1f : dr * l; }
                float ox = wob * h * h * px, oz = wob * h * h * pz, round = Mathf.Max(0.05f, q * Tau); int o = i * m;
                for (int a = 0; a <= na; a++)
                {
                    float s = sin[a], c = cos[a], g = q; if (rough) { float ang = a % na * Tau / na, e = 1f + 0.17f * lump * Bumps(ang, h) * Mathf.Min(1f, h * 5f + 0.25f); foreach (var z in dents) { float u = Mathf.DeltaAngle(z.a * Mathf.Rad2Deg, ang * Mathf.Rad2Deg) * Mathf.Deg2Rad * Mathf.Max(q, 0.25f) / 0.24f, x = (y - z.y) / 0.22f; e -= z.deep / Mathf.Max(q, 0.35f) * Mathf.Exp(-u * u - x * x); } g *= e; }
                    v[o + a] = new Vector3(s * g * sx + ox, y * sy, c * g * sx + oz); nn[o + a] = new Vector3(s * nr, ny, c * nr); tg[o + a] = new Vector4(c, 0f, -s, round);
                }
            }
            if (!rough) return; for (int i = 1; i <= nh + 4; i++) for (int a = 0; a <= na; a++) { int o = i * m, b = a % na, l = o + (b + na - 1) % na, k = o + (b + 1) % na; var up = v[o + a + (i < rows - 1 ? m : 0)] - v[o + a - (i > 1 ? m : 0)]; var side = v[k] - v[l]; var n = Vector3.Cross(up, side); if (n.sqrMagnitude < 1e-10f) continue; n.Normalize(); if (Vector3.Dot(n, nn[o + a]) < 0f) n = -n; nn[o + a] = n; }
        }
        /// <summary>A lump as it lay on the wheel at the start.</summary>
        public void Forget() { if (mesh != null) Object.Destroy(mesh); }
    }
}
