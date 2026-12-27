using System.Collections.Generic;
using UnityEngine;

namespace Howl
{
    public enum Gait { Walk, Blob, Float, Spider, Bat, Stand }

    /// <summary>Somebody with limbs: walks, hops, floats, crawls, carries, sleeps, howls, dances. The shader turns the limbs, this class says how far.</summary>
    public class Body : MonoBehaviour
    {
        public static readonly int LimbId = Shader.PropertyToID("_Limb"), BendId = Shader.PropertyToID("_Bend"), FlashId = Shader.PropertyToID("_Flash");
        public Vector2 pos, face = new Vector2(0f, -1f); public float z, speed, lean, roll, spin, size = 1f, tall = 1.7f, flat = 1f; public Gait gait;
        /// <summary>Wanted strength of a gesture, 0..1. lie turns the whole body onto its back at once.</summary>
        public float carry, dance, wave, sad, work, flee, howl, hold, both, sit, lie; public float grip = 0.6f;
        /// <summary>Shows the sleeping mask (limb 7).</summary>
        public bool asleep;
        float phase, aCarry, aDance, aWave, aSad, aWork, aFlee, aHowl, aHold, aBoth, aSit, own, squash, flash; Color flashCol; readonly Vector4[] limb = new Vector4[8]; MeshRenderer r; MaterialPropertyBlock mpb; Transform model, blob;
        public Transform Model { get { return model; } }
        public string who;

        public static Body Create(string who, Vector2 at, Vector2 face)
        {
            var go = new GameObject(who); var b = go.AddComponent<Body>(); b.who = who; b.pos = at; b.face = face; b.own = Random.value * 10f; b.gait = who == "slime" ? Gait.Blob : who == "ghost" || who == "boo" ? Gait.Float : who == "spider" ? Gait.Spider : who == "bat" ? Gait.Bat : who == "kraken" ? Gait.Stand : Gait.Walk; int i = System.Array.IndexOf(HowlData.Who, who); if (i >= 0) b.tall = HowlData.Tall[i];
            var m = GameAssets.Spawn("P_" + who, go.transform, GameAssets.I.folk); b.model = m.transform; b.r = m.GetComponentInChildren<MeshRenderer>(); b.mpb = new MaterialPropertyBlock();
            var q = Quad.Make("Blob", go.transform, GameAssets.I.blob); b.blob = q.transform; b.blob.localRotation = Quaternion.Euler(-90f, 0f, 0f); b.blob.localPosition = Vector3.up * 0.015f; b.blob.localScale = Vector3.one * (b.gait == Gait.Bat ? 0.6f : b.gait == Gait.Blob ? 1.4f : 1.15f); b.Tick(0f, true); return b;
        }

        public void Pop(float k = 0.16f) { squash = Mathf.Max(squash, k); }
        public void Flash(Color c, float k = 0.7f) { flashCol = c; flash = k; }
        public void Look(Vector2 d, float dt, float rate = 9f) { if (d.sqrMagnitude < 0.0004f) return; float a = Vector2.SignedAngle(face, d); face = Quaternion.Euler(0f, 0f, a * (1f - Mathf.Exp(-rate * dt))) * face; }
        /// <summary>A point of the body as in Blender: x (+ is the side of limb 4), in front, up.</summary>
        public Vector3 Point(float side, float front, float up) { return transform.TransformPoint(new Vector3(-side, up, front)); }
        public Vector3 Head { get { return lie > 0.5f ? transform.position + Vector3.up * 0.7f + Layout.P(0f, tall * 0.75f) : transform.position + Vector3.up * tall * size * flat; } }

        static float To(float a, float b, float k) { return Mathf.Lerp(a, b, k); }

        public void Tick(float dt, bool now = false)
        {
            float k = now ? 1f : 1f - Mathf.Exp(-10f * dt); aCarry = To(aCarry, carry, k); aDance = To(aDance, lie > 0.5f ? 0f : dance, k * 0.6f); aWave = To(aWave, wave, k); aSad = To(aSad, sad, k * 0.6f); aWork = To(aWork, work, k); aFlee = To(aFlee, flee, k); aHowl = To(aHowl, howl, k); aHold = To(aHold, hold, k); aBoth = To(aBoth, both, k); aSit = To(aSit, sit, k);
            float t = Time.time + own, beat = Party.Beat * Mathf.PI, A = Mathf.Clamp01(speed / 1.1f), run = Mathf.Clamp01((speed - 2.4f) / 1.6f); phase += dt * (gait == Gait.Blob ? 5.2f * A + speed * 1.2f : gait == Gait.Spider ? speed * 7.5f : speed * 3.7f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase), up = 0f, sx = 1f, sy = 1f, idle = 1f - A; for (int i = 0; i < 8; i++) limb[i] = Vector4.zero; var bend = new Vector4(0f, 0f, 0f, gait == Gait.Bat || gait == Gait.Spider ? 9f : 0.55f); Vector4 armL = Vector4.zero, armR = Vector4.zero;
            switch (gait)
            {
                case Gait.Walk: { float w = Mathf.Lerp(0.58f, 0.86f, run); limb[1].x = w * s * A; limb[2].x = -w * s * A; limb[1].w = 0.05f * Mathf.Max(0f, c) * A; limb[2].w = 0.05f * Mathf.Max(0f, -c) * A; armL.x = -w * 0.8f * s * A; armR.x = w * 0.8f * s * A; bend.x = (-0.05f - 0.14f * run) * A; bend.z = 0.09f * s * A; bend.y = 0.035f * c * A; up = 0.030f * Mathf.Abs(c) * A; limb[5].y = -0.05f * c * A; break; }
                case Gait.Blob: { float h = Mathf.Max(0f, s); up = 0.13f * h * A; sy = 1f + (0.10f * h - 0.10f * Mathf.Max(0f, -s)) * A + 0.018f * Mathf.Sin(t * 2.6f) * idle; sx = 1f - (sy - 1f) * 0.7f; armL = new Vector4(-0.3f * c * A, -0.25f * h * A, 0f, 0f); armR = new Vector4(-0.3f * c * A, 0.25f * h * A, 0f, 0f); bend.x = -0.08f * A; limb[5].x = 0.06f * s * A; break; }
                case Gait.Float: up = 0.10f + 0.05f * Mathf.Sin(t * 2.3f); bend.x = -0.22f * A; bend.y = 0.06f * Mathf.Sin(t * 1.9f); armL = new Vector4(-0.35f * A + 0.12f * Mathf.Sin(t * 2.3f), -0.10f, 0f, 0f); armR = new Vector4(-0.35f * A - 0.12f * Mathf.Sin(t * 2.3f), 0.10f, 0f, 0f); break;
                case Gait.Spider: limb[1] = new Vector4(0.24f * s * A, 0f, 0.16f * s * A, 0.05f * Mathf.Max(0f, c) * A); limb[2] = new Vector4(-0.24f * s * A, 0f, -0.16f * s * A, 0.05f * Mathf.Max(0f, -c) * A); up = 0.02f * Mathf.Abs(c) * A + 0.012f * Mathf.Sin(t * 2.4f) * idle; limb[5].x = 0.05f * Mathf.Sin(t * 1.7f); limb[5].z = 0.22f * Mathf.Sin(t * 0.7f) * idle; break;
                case Gait.Bat: { float f = Mathf.Sin(t * 19f); armL.y = 0.75f * f; armR.y = -armL.y; up = 0.06f * Mathf.Sin(t * 3.1f) - 0.03f * f; break; }
                default: bend.y = 0.05f * Mathf.Sin(t * 1.6f); armL.x = 0.16f * Mathf.Sin(t * 2.2f); armR.x = -0.16f * Mathf.Sin(t * 2.2f); up = 0.015f * Mathf.Sin(t * 2.2f); break;
            }
            // breathing, looking around
            if (gait != Gait.Bat && gait != Gait.Spider) { bend.x += -0.012f * Mathf.Sin(t * 2.1f) * idle; armL.y += 0.035f * Mathf.Sin(t * 2.1f) * idle; armR.y -= 0.035f * Mathf.Sin(t * 2.1f) * idle; if (lie < 0.5f) { limb[5].z += 0.30f * Mathf.Sin(t * 0.63f) * Mathf.Clamp01(Mathf.Sin(t * 0.31f) * 3f) * idle * (1f - aHold); limb[5].x += 0.05f * Mathf.Sin(t * 1.3f) * idle; } } limb[6].z = 0.32f * Mathf.Sin(t * (2.4f + 5f * aDance)); limb[6].x = 0.10f * Mathf.Sin(t * 1.7f);
            if (aSit > 0.01f) { limb[1] = Vector4.Lerp(limb[1], new Vector4(1.45f, 0f, 0f, 0f), aSit); limb[2] = Vector4.Lerp(limb[2], new Vector4(1.45f, 0f, 0f, 0f), aSit); }
            // hands full, a tool in the hand
            if (aCarry > 0.01f) { armL = Vector4.Lerp(armL, new Vector4(1.22f + 0.03f * s * A, -0.20f, 0f, 0f), aCarry); armR = Vector4.Lerp(armR, new Vector4(1.22f - 0.03f * s * A, 0.20f, 0f, 0f), aCarry); bend.x = Mathf.Lerp(bend.x, 0.05f, aCarry * 0.8f); }
            if (aHold > 0.01f) { armR = Vector4.Lerp(armR, new Vector4(grip + 0.05f * s * A, -0.10f, 0f, 0f), aHold); armL = Vector4.Lerp(armL, new Vector4(grip + 0.10f, 0.42f, 0f, 0f), aHold * aBoth); bend.x = Mathf.Lerp(bend.x, -0.10f, aHold * 0.7f); }
            if (aWave > 0.01f) armR = Vector4.Lerp(armR, new Vector4(2.75f, -0.28f + 0.42f * Mathf.Sin(t * 11f), 0f, 0f), aWave);
            if (aWork > 0.01f) { armL = Vector4.Lerp(armL, new Vector4(0.95f + 0.28f * Mathf.Sin(t * 14f), -0.15f, 0f, 0f), aWork); armR = Vector4.Lerp(armR, new Vector4(0.95f - 0.28f * Mathf.Sin(t * 14f), 0.15f, 0f, 0f), aWork * (1f - aHold)); }
            if (aSad > 0.01f) { limb[5].x -= 0.42f * aSad; bend.x -= 0.10f * aSad; }
            if (aFlee > 0.01f) { armL = Vector4.Lerp(armL, new Vector4(2.7f + 0.4f * Mathf.Sin(t * 22f), 0.25f, 0f, 0f), aFlee); armR = Vector4.Lerp(armR, new Vector4(2.7f - 0.4f * Mathf.Sin(t * 22f), -0.25f, 0f, 0f), aFlee); }
            if (aDance > 0.01f)
            {
                float d = aDance, b = Mathf.Sin(beat), b2 = Mathf.Sin(beat * 2f), hop = Mathf.Abs(b2); up += 0.06f * hop * d; if (gait == Gait.Spider) { limb[1].w += 0.10f * Mathf.Max(0f, b) * d * idle; limb[2].w += 0.10f * Mathf.Max(0f, -b) * d * idle; limb[5].y += 0.2f * b * d; }
                else if (gait != Gait.Bat)
                {
                    bend.y += 0.20f * b * d; bend.z += 0.22f * b * d; limb[5].y += 0.16f * b * d; limb[5].x += 0.12f * b2 * d; if (gait == Gait.Walk && aSit < 0.5f) { limb[1].w += 0.09f * Mathf.Max(0f, b) * d * idle; limb[2].w += 0.09f * Mathf.Max(0f, -b) * d * idle; limb[1].x += 0.3f * Mathf.Max(0f, b) * d * idle; limb[2].x += 0.3f * Mathf.Max(0f, -b) * d * idle; } else if (gait == Gait.Blob) { sy *= 1f + 0.10f * b2 * d; sx *= 1f - 0.07f * b2 * d; }
                    if (aCarry < 0.5f && aWork < 0.5f && aHold < 0.5f) { float m = Mathf.Repeat(own, 3f); Vector4 dl, dr; if (m < 1f) { dl = new Vector4(2.6f, 0.18f + 0.20f * b, 0f, 0f); dr = new Vector4(2.6f, -0.18f + 0.20f * b, 0f, 0f); } else if (m < 2f) { dl = new Vector4(b > 0 ? 2.5f : 0.4f, 0.35f, 0f, 0f); dr = new Vector4(b > 0 ? 0.4f : 2.5f, -0.35f, 0f, 0f); } else { dl = new Vector4(1.2f + 0.6f * b, 0.2f, 0f, 0f); dr = new Vector4(1.2f - 0.6f * b, -0.2f, 0f, 0f); } danceL = Vector4.Lerp(danceL, dl, 0.25f); danceR = Vector4.Lerp(danceR, dr, 0.25f); armL = Vector4.Lerp(armL, danceL, d); armR = Vector4.Lerp(armR, danceR, d); }
                }
            }
            // head back, arms to the moon
            if (aHowl > 0.01f && gait != Gait.Bat && gait != Gait.Spider) { limb[5].x = Mathf.Lerp(limb[5].x, 0.62f + 0.03f * Mathf.Sin(t * 30f), aHowl); limb[5].y *= 1f - aHowl; bend.x = Mathf.Lerp(bend.x, 0.16f, aHowl); bend.y *= 1f - aHowl; armL = Vector4.Lerp(armL, new Vector4(2.2f, -0.55f, 0f, 0f), aHowl * (1f - aHold)); armR = Vector4.Lerp(armR, new Vector4(2.2f, 0.55f, 0f, 0f), aHowl * (1f - aHold)); }
            if (lie > 0.5f) { up = 0f; float br = 0.5f + 0.5f * Mathf.Sin(t * 1.9f); sx *= 1f + 0.03f * br; armL = new Vector4(0.10f, 0.05f, 0f, 0f); armR = new Vector4(0.10f, -0.05f, 0f, 0f); limb[5].x = -0.42f; limb[5].z = 0.10f * Mathf.Sin(t * 0.5f); bend = new Vector4(0f, 0f, 0f, 0.55f); }
            limb[3] = armL; limb[4] = armR; bend.x += lean; bend.y += roll * 0.5f; squash = Mathf.MoveTowards(squash, 0f, dt * 0.55f); flash = Mathf.MoveTowards(flash, 0f, dt * 2.2f); float sq = squash * Mathf.Sin(squash * 60f);
            limb[7] = asleep ? limb[5] : new Vector4(0f, 0f, 0f, -60f); mpb.SetVectorArray(LimbId, limb); mpb.SetVector(BendId, bend); mpb.SetColor(FlashId, new Color(flashCol.r, flashCol.g, flashCol.b, flash)); r.SetPropertyBlock(mpb);
            transform.position = Layout.P(pos, z + up); transform.rotation = Layout.Face(face) * Quaternion.Euler(-90f * lie, spin, roll * Mathf.Rad2Deg * 0.45f); transform.localScale = new Vector3(size * sx * (1f + sq * 0.7f), size * flat * sy * (1f - sq), size * sx * (1f + sq * 0.7f)); bool bs = !Settings.Shadows && lie < 0.3f && z < 1.9f; if (blob.gameObject.activeSelf != bs) blob.gameObject.SetActive(bs); if (bs) blob.localPosition = Vector3.up * (0.015f - (z + up) / Mathf.Max(0.1f, size * flat * sy));
        }
        Vector4 danceL, danceR;
    }

    /// <summary>Goes along a way over the floor at a steady speed and keeps a little distance to the others.</summary>
    public class Walker
    {
        public readonly Body b; public float speed = 1.9f; readonly List<Vector2> way = new List<Vector2>(); int at; public bool Moving { get { return at < way.Count; } } Vector2 side; public Vector2 Goal { get; private set; }
        public static readonly List<Walker> All = new List<Walker>();
        public Walker(Body b) { this.b = b; All.Add(this); }
        public void Drop() { All.Remove(this); }
        public void Go(Vector2 to) { Goal = to; Grid.Way(b.pos, to, way); at = 0; }
        public void Stop() { way.Clear(); at = 0; }
        /// <summary>True when the goal is reached.</summary>
        public bool Tick(float dt)
        {
            if (at >= way.Count) { b.speed = Mathf.MoveTowards(b.speed, 0f, dt * 14f); return true; }
            var to = way[at] - b.pos; float d = to.magnitude, step = speed * dt; if (d < Mathf.Max(0.06f, step) || at < way.Count - 1 && d < 0.35f) { if (at == way.Count - 1) b.pos = way[at]; at++; if (at >= way.Count) return true; to = way[at] - b.pos; d = to.magnitude; }
            var dir = d > 0.001f ? to / d : Vector2.zero; var push = Vector2.zero;
            if (at < way.Count - 1 || d > 0.8f) foreach (var o in All) { if (o == this) continue; var e = b.pos - o.b.pos; float m = e.sqrMagnitude; if (m > 0.64f || m < 0.0001f) continue; m = Mathf.Sqrt(m); var n = e / m; if (Vector2.Dot(-n, dir) < -0.2f) continue; push += (n * 0.6f + new Vector2(-dir.y, dir.x) * 0.8f) * (0.8f - m); }
            side = Vector2.Lerp(side, push, 1f - Mathf.Exp(-8f * dt)); var v = Vector2.ClampMagnitude(dir + side * 1.6f, 1f); var next = b.pos + v * step; if (Grid.Free(next) || !Grid.Free(b.pos)) b.pos = next; else b.pos += dir * step;
            b.speed = Mathf.MoveTowards(b.speed, speed * v.magnitude, dt * 14f); b.Look(v, dt, 9f); return false;
        }
    }
}
