using System.Collections.Generic;
using UnityEngine;

namespace Bakery
{
    /// <summary>
    /// What lies on a cake: cream (a height for every spot) and glaze (distance to its edge), both in one texture over angle and way.
    /// The cake in work changes it all the time, finished cakes make it once.
    /// </summary>
    public class Frost
    {
        const int A = Form.A, S = Form.S; public const float Goal = 0.62f, Thick = 0.10f, Out = 0.12f; const float Tau = 2f * Mathf.PI;
        public class Drip { public float a, w, len, goal, speed; }
        public readonly Form f; public readonly float[] cream = new float[A * S], goal = new float[A * S], edge = new float[A * S], cover = new float[A]; public readonly List<Drip> drips = new List<Drip>(); readonly float[] rq = new float[S], rz = new float[S];
        float covered, evened, poured; bool dirtyC, dirtyG; public Texture2D tex; ushort[] px; readonly float rmin = 9f;

        public Frost(Form f, int seed)
        {
            this.f = f; for (int s = 0; s < S; s++) f.At((s + 0.5f) / S * f.L, out rq[s], out rz[s]); foreach (float r in f.rf) rmin = Mathf.Min(rmin, r); for (int s = 0; s < S; s++) for (int a = 0; a < A; a++) goal[s * A + a] = Wanted(s, a); for (int i = 0; i < edge.Length; i++) edge[i] = -Out;
            // drips: a long one, a short one, some of both
            var rnd = new System.Random(seed); System.Func<float, float, float> R = (a, b) => a + (b - a) * (float)rnd.NextDouble(); float H = f.d.H2 > 0f ? f.d.H2 : f.d.H; int n = Mathf.RoundToInt(13f * f.d.TopR); for (int i = 0; i < n; i++) drips.Add(new Drip { a = (i + 0.5f + R(-0.27f, 0.27f)) * Tau / n, w = R(0.062f, 0.098f), goal = H * (i % 2 == 0 ? R(0.40f, 0.66f) : R(0.16f, 0.36f)), speed = R(0.55f, 0.95f) }); if (f.d.Front) foreach (var d in drips) if (Mathf.Abs(Mathf.DeltaAngle(d.a * Mathf.Rad2Deg, 0f)) < 46f) d.goal = Mathf.Min(d.goal, H * R(0.13f, 0.20f)); dirtyC = dirtyG = true;
        }
        /// <summary>The surface the scraper leaves: even, with rings or with waves.</summary>
        float Wanted(int s, int a) { if (f.d.pattern == 0) return Goal; float w = (s + 0.5f) / S * f.L; if (f.d.pattern == 1) return Goal + 0.20f * (Mathf.Abs(Mathf.Repeat(w / 0.092f, 1f) * 2f - 1f) - 0.5f); return Goal + 0.17f * Mathf.Sin(w / 0.150f * Tau + 1.15f * Mathf.Sin(a * 9f * Tau / A)); }

        // ------------------------------------------------------------------ cream
        public float Covered { get { return covered / f.All_; } }
        public float Even { get { return evened / f.All_; } }
        /// <summary>Lays a blob of cream round a spot of the surface; returns how much was missing there.</summary>
        public float Lay(Vector3 p, float way, float ang, float R, float top)
        {
            var spots = f.Spots; int s0 = Mathf.Max(0, Mathf.FloorToInt((way - R) / f.L * S - 0.5f)), s1 = Mathf.Min(S - 1, Mathf.CeilToInt((way + R) / f.L * S - 0.5f)), mid = Mathf.RoundToInt(ang / Tau * A - 0.5f); float got = 0f, R2 = R * R;
            for (int s = s0; s <= s1; s++)
            {
                int w = Half(s, R), hi = w < A / 2 ? w : A / 2 - 1; for (int k = -w; k <= hi; k++) { int i = s * A + ((mid + k) & (A - 1)); float d = (spots[i] - p).sqrMagnitude; if (d >= R2) continue; float x = Mathf.Sqrt(d) / R, h = top * Mathf.Sqrt(1f - x * x) * Mathf.Min(1f, (1f - x) * 4.5f), c = cream[i]; if (h <= c) continue; if (c < 0.30f && h >= 0.30f) { covered += f.weight[s]; got += f.weight[s]; } bool was = Mathf.Abs(c - goal[i]) < 0.075f && c > 0.3f, now = Mathf.Abs(h - goal[i]) < 0.075f; if (was != now) evened += was ? -f.weight[s] : f.weight[s]; cream[i] = h; }
            }
            dirtyC = true; return got / f.All_;
        }
        int Half(int s, float R) { float q = rq[s] * rmin; if (q < R * 0.75f) return A / 2; return Mathf.Min(A / 2, Mathf.CeilToInt(R / q / Tau * A * 1.25f) + 1); }
        /// <summary>The scraper: evens the cream along its edge (half length B) in a narrow strip.</summary>
        public float Scrape(Vector3 p, float way, float ang, float B, float W, float k)
        {
            int s0 = Mathf.Max(0, Mathf.FloorToInt((way - B) / f.L * S - 0.5f)), s1 = Mathf.Min(S - 1, Mathf.CeilToInt((way + B) / f.L * S - 0.5f)), mid = Mathf.RoundToInt(ang / Tau * A - 0.5f); float took = 0f;
            for (int s = s0; s <= s1; s++)
            {
                float u = ((s + 0.5f) / S * f.L - way) / B, e = 1f - u * u * u * u; if (e <= 0f) continue; int w = Mathf.Min(A / 2 - 1, Mathf.CeilToInt(W / Mathf.Max(0.05f, rq[s]) / Tau * A)); float q = 1f - Mathf.Exp(-k * e);
                for (int m = -w; m <= w; m++) { float g = 1f - Mathf.Abs(m) / (w + 1f); int i = s * A + ((mid + m) & (A - 1)); float c = cream[i], t = goal[i], h = c + (t - c) * Mathf.Min(1f, q * (0.4f + 1.2f * g)); took += Mathf.Abs(h - c); if (c < 0.30f && h >= 0.30f) covered += f.weight[s]; bool was = Mathf.Abs(c - t) < 0.075f && c > 0.3f, now = Mathf.Abs(h - t) < 0.075f; if (was != now) evened += was ? -f.weight[s] : f.weight[s]; cream[i] = h; }
            }
            dirtyC = true; return took;
        }
        /// <summary>The last bare or rough places close by themselves.</summary>
        public void Settle(bool smooth, float k) { for (int i = 0; i < cream.Length; i++) { float t = smooth ? goal[i] : Mathf.Max(cream[i], 0.52f); cream[i] += (t - cream[i]) * k; } if (k >= 1f) { covered = f.All_; if (smooth) evened = f.All_; } dirtyC = true; }
        public float Cream(float way, float ang) { int s = Mathf.Clamp((int)(way / f.L * S), 0, S - 1), a = Mathf.FloorToInt(Mathf.Repeat(ang / Tau, 1f) * A) & (A - 1); return cream[s * A + a]; }
        /// <summary>How much of a ring of the cake is still to do (0 = done): bare in the first step, uneven in the second.</summary>
        public float Left(int s, bool smooth) { float v = 0f; for (int a = 0; a < A; a += 4) { int i = s * A + a; if (smooth ? Mathf.Abs(cream[i] - goal[i]) >= 0.075f : cream[i] < 0.30f) v += 4f; } return v / A; }

        // ------------------------------------------------------------------ glaze
        public float Poured { get { return poured; } }
        /// <summary>Glaze runs onto the rim at this angle.</summary>
        public void Pour(float ang, float W, float amount)
        {
            float q = f.RimR, c = ang / Tau * A - 0.5f; int w = Mathf.CeilToInt(W * 2.2f / q / Tau * A), mid = Mathf.RoundToInt(c); for (int k = -w; k <= w; k++) { float x = (mid + k - c) / A * Tau * q / W; int i = (mid + k) & (A - 1); cover[i] = Mathf.Min(1.3f, cover[i] + amount * Mathf.Exp(-x * x)); } float s = 0f; for (int i = 0; i < A; i++) s += Mathf.Min(1f, cover[i] / 0.92f); poured = s / A; dirtyG = true;
        }
        /// <summary>The drips run down where enough glaze lies.</summary>
        public bool Flow(float dt)
        {
            bool any = false; foreach (var d in drips) { float c = cover[Mathf.FloorToInt(Mathf.Repeat(d.a / Tau, 1f) * A) & (A - 1)], want = d.goal * Mathf.Clamp01((c - 0.30f) / 0.62f) * (0.85f + 0.5f * Mathf.Max(0f, c - 0.95f)); if (want - d.len < 0.002f) continue; d.len = Mathf.Min(want, d.len + dt * d.speed * (0.25f + 0.75f * Mathf.Clamp01((want - d.len) / 0.12f))); any = true; } dirtyG |= any; return any;
        }
        public void Flood(float k) { for (int i = 0; i < A; i++) cover[i] = Mathf.Max(cover[i], Mathf.Lerp(cover[i], 1f, k)); if (k >= 1f) poured = 1f; dirtyG = true; }
        static float Join(float a, float b, float k) { float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k; return Mathf.Max(a, b) + h * h * k * 0.25f; }

        /// <summary>Distance to the edge of the glaze for every spot (inside positive).</summary>
        void Edges()
        {
            float R0 = f.Rim, L = f.L; for (int s = 0; s < S; s++) { float m = L - (s + 0.5f) / S * L; int row = s * A; if (m > R0 + 0.32f) { for (int a = 0; a < A; a++) edge[row + a] = -Out; continue; } for (int a = 0; a < A; a++) { float c = cover[a]; if (c < 0.02f) { edge[row + a] = -Out; continue; } float o = R0 - 0.10f + 0.155f * Mathf.Min(1f, c * 1.6f), n = R0 * (1f - 1.18f * c) - 0.08f, e = o - m; if (n > 0f) e = Mathf.Min(e, m - n); edge[row + a] = Mathf.Clamp(e, -Out, Out); } }
            foreach (var d in drips)
            {
                if (d.len < 0.01f) continue; float q = f.RimR * f.Rf(d.a), c = d.a / Tau * A - 0.5f; int mid = Mathf.RoundToInt(c), w = Mathf.CeilToInt((d.w * 1.2f + 0.13f) / q / Tau * A); int s1 = Mathf.Min(S - 1, Mathf.CeilToInt((L - R0 + 0.10f) / L * S)), s0 = Mathf.Max(0, Mathf.FloorToInt((L - R0 - d.len - 0.16f) / L * S));
                for (int s = s0; s <= s1; s++) { float m = L - (s + 0.5f) / S * L - R0, u = Mathf.Clamp01(m / d.len), y = m - Mathf.Clamp(m, -0.1f, d.len), r = d.w * (1.05f - 0.42f * u + 0.62f * u * u * u); for (int k = -w; k <= w; k++) { float x = (mid + k - c) / A * Tau * q, e = r - Mathf.Sqrt(x * x + y * y); int i = s * A + ((mid + k) & (A - 1)); if (e > -Out) edge[i] = Mathf.Clamp(Join(edge[i], e, 0.09f), -Out, Out); } }
            }
        }

        /// <summary>How high cream and glaze stand at a spot, just as the shader reads it from the texture; g = distance to the edge of the glaze.</summary>
        public float Height(float turn, float way, out float g)
        {
            float x = turn * A - 0.5f, y = Mathf.Clamp(way / f.L * S - 0.5f, 0f, S - 1.001f); int a = Mathf.FloorToInt(x), s = (int)y; float fx = x - a, fy = y - s; int a0 = a & (A - 1), a1 = (a + 1) & (A - 1), r0 = s * A, r1 = r0 + A;
            float c = Mathf.Lerp(Mathf.Lerp(cream[r0 + a0], cream[r0 + a1], fx), Mathf.Lerp(cream[r1 + a0], cream[r1 + a1], fx), fy); g = Mathf.Lerp(Mathf.Lerp(edge[r0 + a0], edge[r0 + a1], fx), Mathf.Lerp(edge[r1 + a0], edge[r1 + a1], fx), fy); float q = Mathf.Clamp01(g / 0.055f + 0.04f); return c * Thick + (q >= 0.0405f ? 0.034f * Mathf.Sqrt(q * (2f - q)) : 0f);
        }

        // ------------------------------------------------------------------ texture
        /// <summary>Finished at once: for the glass case and the pictures.</summary>
        public void Finish(bool glazed = true) { Settle(true, 1f); if (!glazed) return; for (int i = 0; i < A; i++) cover[i] = 1f; foreach (var d in drips) d.len = d.goal; poured = 1f; dirtyG = true; }
        /// <summary>Writes what has changed into the texture (step 2 = half as fine).</summary>
        public Texture2D Write(int step = 1)
        {
            int w = A / step, h = S / step; if (tex == null) { tex = new Texture2D(w, h, TextureFormat.RGHalf, false, true) { name = "Frost", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave }; px = new ushort[w * h * 2]; dirtyC = dirtyG = true; }
            if (!dirtyC && !dirtyG) return tex; if (dirtyG) Edges();
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { int i = y * step * A + x * step, o = (y * w + x) * 2; if (step == 1) { if (dirtyC) px[o] = Mathf.FloatToHalf(cream[i]); if (dirtyG) px[o + 1] = Mathf.FloatToHalf(edge[i]); } else { px[o] = Mathf.FloatToHalf((cream[i] + cream[i + 1] + cream[i + A] + cream[i + A + 1]) * 0.25f); px[o + 1] = Mathf.FloatToHalf((edge[i] + edge[i + 1] + edge[i + A] + edge[i + A + 1]) * 0.25f); } }
            tex.SetPixelData(px, 0); tex.Apply(false); dirtyC = dirtyG = false; return tex;
        }
    }
}
