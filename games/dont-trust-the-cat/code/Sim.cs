using System;
using System.Collections.Generic;

namespace Fib
{
    /// <summary>What a thing on a page is. The look belongs to the view, the numbers to the simulation.</summary>
    public enum K : byte { Ground, Block, Cloud, Spike, Door, Fake, Star, Spring, Wheel, Punch, Stapler, Paw, Ball, Eraser, Plane, Ink, Pencil, Stamp, Button, Wind, Water, Fish, Jelly, Clone, Dot, Flip, Wall, Tree, Box, Scissors, Sheep, Bat, Hook, Anchor, Letter, Bubble, Urchin, Deco, Cucumber, Whale, Lantern, Sun, Moon, Bridge, Key, Book, Tail, Mouse, Glove }
    public enum E : byte { Lin, In, Out, IO, Back, Fall, Hop, Pulse }
    public enum C : byte { Start, X, XL, Zone, On, Touch, After, Jump, Seen, Star, Dot, Land }
    public enum Brain : byte { None, Flee, Clone, Dot, Chase }

    /// <summary>One movement of a thing: starts when a trigger fired.</summary>
    public struct Mv { public int trig; public float delay, dur, dx, dy, rot, period, hold, back; public E ease; }
    /// <summary>A condition on the page. need: only after that trigger; cool: may fire again after so many seconds.</summary>
    public sealed class Tr { public C c; public float a, b, x1, y1; public int obj = -1, need = -1; public float cool, lead; public int id; }

    public sealed class Obj
    {
        public K k; public float x, y, w, h; public bool solid, deadly, round, aim; public float inset; public readonly List<Mv> mv = new List<Mv>();
        public int show = -1, hide = -1, phase, aimTrig = -1, dead0 = -1; public float showAt, hideAt, deadFrom, deadTo, deadPeriod, power, ax, ay; public Brain brain; public float speed, range, min, max; public int dyn = -1; public int id; public string text, look; public bool paw, noVis; public int hue;
    }

    public sealed class Level
    {
        public int chapter, number; public string en, ru, name; public float w = 24f, sx = 1.6f, sy = 0f; public readonly List<Obj> o = new List<Obj>(); public readonly List<Tr> t = new List<Tr>();
        public int mirror = -1, jumps = -1, cloneN, dynN; public bool water, dark, key; public float eyesPeriod, eyesFrom, eyesTo; public string style;
        public Obj door { get { foreach (var q in o) if (q.k == K.Door) return q; return null; } }
    }

    /// <summary>Everything that changes. A page at a moment is this and nothing else.</summary>
    public sealed class State
    {
        public float x, y, vx, vy; public int f, ground, coyote, buffer, jumps, face = 1; public bool held, cut, alive, won, star, key, flip; public sbyte g = 1; public int[] fired; public float[] hx, dyn, hist; public byte why; public int killer; public bool landed, jumped, sprung, turned; public int starAt;
        public State(Level l) { fired = new int[l.t.Count]; hx = new float[l.t.Count]; dyn = new float[l.dynN * 2]; hist = new float[l.cloneN * 2]; }
        public void Copy(State s)
        {
            x = s.x; y = s.y; vx = s.vx; vy = s.vy; f = s.f; ground = s.ground; coyote = s.coyote; buffer = s.buffer; jumps = s.jumps; face = s.face; held = s.held; cut = s.cut; alive = s.alive; won = s.won; star = s.star; key = s.key; flip = s.flip; g = s.g; why = s.why; killer = s.killer; landed = s.landed; jumped = s.jumped; sprung = s.sprung; turned = s.turned; starAt = s.starAt;
            Array.Copy(s.fired, fired, fired.Length); Array.Copy(s.hx, hx, hx.Length); if (dyn.Length > 0) Array.Copy(s.dyn, dyn, dyn.Length); if (hist.Length > 0) Array.Copy(s.hist, hist, hist.Length);
        }
    }

    [Flags] public enum In : byte { None = 0, L = 1, R = 2, J = 4 }

    /// <summary>Sixty steps a second, no engine, no randomness: the same keys always give the same run.</summary>
    public sealed class Sim
    {
        public const float Dt = 1f / 60f, W = 0.62f, H = 0.90f, Run = 6.6f, AccG = 85f, AccA = 52f, GUp = 38f, GDown = 46f, JumpV = 13.3f, MaxFall = 17f, Bottom = -3.2f, Top = 15.5f;
        public const float SwimRun = 4.8f, SwimG = 11f, SwimV = 5.6f, SwimFall = 4.2f;
        public readonly Level l; readonly float[] px, py, qx, qy; readonly bool[] act, qact; readonly int n;
        public Sim(Level level) { l = level; n = l.o.Count; px = new float[n]; py = new float[n]; qx = new float[n]; qy = new float[n]; act = new bool[n]; qact = new bool[n]; }

        public State Begin()
        {
            var s = new State(l); for (int i = 0; i < s.fired.Length; i++) s.fired[i] = -1; for (int i = 0; i < s.fired.Length; i++) if (l.t[i].c == C.Start) s.fired[i] = 0;
            s.x = l.sx; s.y = l.sy; s.alive = true; s.ground = -1; s.jumps = 0; foreach (var o in l.o) if (o.dyn >= 0) { s.dyn[o.dyn * 2] = o.x; s.dyn[o.dyn * 2 + 1] = 0f; } for (int i = 0; i < l.cloneN; i++) { s.hist[i * 2] = l.sx; s.hist[i * 2 + 1] = -50f; } s.starAt = -1; return s;
        }

        static float Clamp(float v, float a, float b) { return v < a ? a : v > b ? b : v; }
        static float Abs(float v) { return v < 0f ? -v : v; }
        static float Ease(E e, float u)
        {
            switch (e) { case E.In: return u * u; case E.Out: return u * (2f - u); case E.IO: return u * u * (3f - 2f * u); case E.Back: { float k = u - 1f; return 1f + k * k * (2.4f * k + 1.4f); } } return u;
        }

        /// <summary>Where a thing is at a step.</summary>
        public void Pos(State s, Obj o, int f, out float x, out float y) { float r; Pos(s, o, f, out x, out y, out r); }
        public void Pos(State s, Obj o, int f, out float x, out float y, out float rot)
        {
            x = o.x; y = o.y; rot = 0f; if (o.dyn >= 0) x = s.dyn[o.dyn * 2]; if (o.brain == Brain.Clone) { int k = l.cloneN; int i = (f + 1) % k; x = s.hist[i * 2]; y = s.hist[i * 2 + 1]; return; }
            if (o.aim && o.aimTrig >= 0 && s.fired[o.aimTrig] >= 0) x += s.hx[o.aimTrig] - o.x;
            var mv = o.mv; for (int i = 0; i < mv.Count; i++)
            {
                var m = mv[i]; int f0 = s.fired[m.trig]; if (f0 < 0) continue; float t = (f - f0) * Dt - m.delay; if (t <= 0f) continue;
                if (m.period > 0f) { int c = (int)(t / m.period); t -= c * m.period; if (m.ease == E.IO) { float half = m.period * 0.5f; float u = t < half ? t / half : 2f - t / half; u = Ease(E.IO, u); x += m.dx * u; y += m.dy * u; rot += m.rot * u; continue; } }
                if (m.ease == E.Fall) { y -= 0.5f * m.dy * t * t; x += m.dx * t; rot += m.rot * t; continue; }
                if (m.ease == E.Pulse) { float u = t < m.dur ? Ease(E.In, t / m.dur) : t < m.dur + m.hold ? 1f : t < m.dur + m.hold + m.back ? 1f - Ease(E.IO, (t - m.dur - m.hold) / m.back) : 0f; x += m.dx * u; y += m.dy * u; rot += m.rot * u; continue; }
                if (m.ease == E.Hop) { float u = t >= m.dur ? 1f : t / m.dur; x += m.dx * u; y += m.dy * 4f * u * (1f - u); rot += m.rot * u; continue; }
                float q = t >= m.dur ? 1f : Ease(m.ease, t / m.dur); x += m.dx * q; y += m.dy * q; rot += m.rot * q;
            }
        }
        public bool Active(State s, Obj o, int f)
        {
            if (o.show >= 0) { int a = s.fired[o.show]; if (a < 0 || (f - a) * Dt < o.showAt) return false; }
            if (o.hide >= 0) { int a = s.fired[o.hide]; if (a >= 0 && (f - a) * Dt >= o.hideAt) return false; }
            if (o.phase != 0 && (s.jumps & 1) != (o.phase - 1)) return false; if (o.k == K.Star && s.star) return false; if (o.k == K.Key && s.key) return false; return true;
        }
        /// <summary>Paws and crushers hurt only while they come down.</summary>
        public bool Hurts(State s, Obj o, int f) { if (!o.deadly) return false; if (o.dead0 < 0) return true; int a = s.fired[o.dead0]; if (a < 0) return false; float t = (f - a) * Dt; if (o.deadPeriod > 0f && t >= o.deadFrom) { t -= o.deadFrom; t -= (int)(t / o.deadPeriod) * o.deadPeriod; t += o.deadFrom; } return t >= o.deadFrom && t <= o.deadTo; }
        public bool EyesOpen(int f) { if (l.eyesPeriod <= 0f) return false; float t = f * Dt; t -= (int)(t / l.eyesPeriod) * l.eyesPeriod; return t >= l.eyesFrom && t < l.eyesTo; }

        bool Solid(int i) { return act[i] && l.o[i].solid; }
        bool Hit(float x, float y, int skip)
        {
            float a = x - W * 0.5f + 0.001f, b = x + W * 0.5f - 0.001f, c = y + 0.001f, d = y + H - 0.001f;
            for (int i = 0; i < n; i++) { if (i == skip || !Solid(i)) continue; var o = l.o[i]; float hw = o.w * 0.5f; if (b > px[i] - hw && a < px[i] + hw && d > py[i] && c < py[i] + o.h) return true; } return false;
        }
        static bool Over(float x, float y, float ox, float oy, Obj o, float grow)
        {
            float hw = W * 0.5f - 0.08f, a = x - hw, b = x + hw, c = y + 0.06f, d = y + H - 0.06f; float e = o.inset;
            if (o.round) { float r = o.w * 0.5f - e, cx = ox, cy = oy + o.h * 0.5f, nx = cx < a ? a : cx > b ? b : cx, ny = cy < c ? c : cy > d ? d : cy, dx = cx - nx, dy = cy - ny; return dx * dx + dy * dy < r * r; }
            return b > ox - o.w * 0.5f + e && a < ox + o.w * 0.5f - e && d > oy + (e < 0.12f ? e : 0.12f) && c < oy + o.h - e;
        }

        void Die(State s, byte why, int who) { if (!s.alive || s.won) return; s.alive = false; s.why = why; s.killer = who; }

        /// <summary>One step with these keys. Why: 1 fell, 2 trap, 3 crushed, 4 seen.</summary>
        public void Step(State s, In inp)
        {
            if (!s.alive || s.won) { s.f++; return; }
            int f0 = s.f, f = s.f + 1; s.landed = s.jumped = s.sprung = s.turned = false; bool water = false; float windX = 0f, windY = 0f;
            for (int i = 0; i < n; i++) { var o = l.o[i]; qact[i] = Active(s, o, f0); Pos(s, o, f0, out qx[i], out qy[i]); }
            // brains
            for (int i = 0; i < n; i++)
            {
                var o = l.o[i]; if (o.dyn < 0) continue; int d = o.dyn * 2; float x = s.dyn[d], v = s.dyn[d + 1], dist = s.x - qx[i];
                if (o.brain == Brain.Flee) { float want = 0f; if (Abs(dist) < o.range && (o.ay <= 0f || s.ground >= 0) && Abs(s.y - qy[i]) < 3.2f) want = dist > 0f ? -o.speed : o.speed; v += Clamp(want - v, -60f * Dt, 60f * Dt); x += v * Dt; if (x < o.min) { x = o.min; v = 0f; } if (x > o.max) { x = o.max; v = 0f; } }
                else if (o.brain == Brain.Dot || o.brain == Brain.Chase) { float want = Clamp(dist * 6f, -o.speed, o.speed); if (o.brain == Brain.Chase && o.show >= 0 && s.fired[o.show] < 0) want = 0f; v += Clamp(want - v, -o.power * Dt, o.power * Dt); x += v * Dt; x = Clamp(x, o.min, o.max); }
                s.dyn[d] = x; s.dyn[d + 1] = v;
            }
            s.f = f; bool dead = false; int by = -1; byte why = 0;
            for (int i = 0; i < n; i++) { var o = l.o[i]; act[i] = Active(s, o, f); Pos(s, o, f, out px[i], out py[i]); }
            // carried by what he stands on
            if (s.ground >= 0 && Solid(s.ground) && qact[s.ground]) { float dx = px[s.ground] - qx[s.ground], dy = py[s.ground] - qy[s.ground]; if (l.o[s.ground].ax != 0f && l.o[s.ground].k != K.Wind) dx += l.o[s.ground].ax * Dt; if (Abs(dx) > 1.2f || Abs(dy) > 1.2f) { dx = 0f; dy = 0f; } if (dx != 0f && !Hit(s.x + dx, s.y, s.ground)) s.x += dx; if (dy != 0f && dy < 0f == s.g > 0) { if (!Hit(s.x, s.y + dy, s.ground)) s.y += dy; } else if (dy != 0f) s.y += dy; }
            // pushed by what moves into him, crushed when there is no room
            for (int i = 0; i < n; i++)
            {
                if (!Solid(i)) continue; var o = l.o[i]; float hw = (o.w + W) * 0.5f, ox = s.x - px[i]; if (Abs(ox) >= hw - 0.001f || s.y >= py[i] + o.h - 0.001f || s.y + H <= py[i] + 0.001f) continue;
                float mx = qact[i] ? px[i] - qx[i] : 0f, my = qact[i] ? py[i] - qy[i] : 0f; float up = py[i] + o.h - s.y, dn = s.y + H - py[i], rt = px[i] + hw - s.x, lf = s.x - (px[i] - hw); float nx = s.x, ny = s.y;
                bool wasX = qact[i] && Abs(s.x - qx[i]) >= hw - 0.02f; if (wasX || (Abs(mx) > Abs(my) && qact[i])) nx = rt < lf ? px[i] + hw : px[i] - hw; else if (up < dn) ny = py[i] + o.h; else ny = py[i] - H;
                if (Hit(nx, ny, i)) { if (!wasX && !Hit(s.x, py[i] + o.h, i) && up < 0.35f) { ny = py[i] + o.h; nx = s.x; } else { dead = true; by = i; why = 3; continue; } }
                if (ny != s.y) { if (s.g > 0 && ny > s.y || s.g < 0 && ny < s.y) { if (s.vy * s.g < 0f) s.vy = 0f; } else if (s.vy * s.g > 0f) s.vy = 0f; } s.x = nx; s.y = ny;
            }
            for (int i = 0; i < n; i++) { if (!act[i]) continue; var o = l.o[i]; if (o.k == K.Water) { if (s.y + H * 0.5f < py[i] + o.h && Abs(s.x - px[i]) < o.w * 0.5f && s.y + H * 0.5f > py[i]) water = true; } else if (o.k == K.Wind && Over(s.x, s.y, px[i], py[i], o, 0f)) { windX += o.ax; windY += o.ay; } }
            // keys
            bool jump = (inp & In.J) != 0; int dir = ((inp & In.R) != 0 ? 1 : 0) - ((inp & In.L) != 0 ? 1 : 0); if (l.mirror >= 0 && s.fired[l.mirror] >= 0) dir = -dir; if (dir != 0) { if (s.face != dir) s.turned = true; s.face = dir; }
            if (jump && !s.held) s.buffer = 7; else if (s.buffer > 0) s.buffer--; bool grounded = s.ground >= 0; if (grounded) s.coyote = 6; else if (s.coyote > 0) s.coyote--;
            float run = water ? SwimRun : Run, acc = grounded ? AccG : water ? 26f : AccA; s.vx += Clamp(dir * run - s.vx, -acc * Dt, acc * Dt); if (windX != 0f) s.vx += windX * Dt; if (windY != 0f) s.vy += windY * Dt;
            if (water)
            {
                if (s.buffer > 0 && (l.jumps < 0 || s.jumps < l.jumps)) { s.vy = SwimV * s.g; s.buffer = 0; s.jumps++; s.jumped = true; s.ground = -1; s.coyote = 0; s.cut = true; }
            }
            else
            {
                if (s.buffer > 0 && s.coyote > 0 && (l.jumps < 0 || s.jumps < l.jumps)) { s.vy = JumpV * s.g; s.buffer = 0; s.coyote = 0; s.ground = -1; s.cut = false; s.jumps++; s.jumped = true; }
                if (!jump && !s.cut && s.vy * s.g > 0f) { s.vy *= 0.45f; s.cut = true; }
            }
            s.held = jump; float rel = s.vy * s.g; if (water) { rel -= SwimG * Dt; if (rel < -SwimFall) rel += Clamp(-SwimFall - rel, 0f, 60f * Dt); } else { rel -= (rel > 0f ? GUp : GDown) * Dt; if (rel < -MaxFall) rel = -MaxFall; } s.vy = rel * s.g;
            // sideways
            float tx = s.x + s.vx * Dt; int stop = -1; float px0 = s.x; if (tx < W * 0.5f) { tx = W * 0.5f; if (s.vx < 0f) s.vx = 0f; } if (tx > l.w - W * 0.5f) { tx = l.w - W * 0.5f; if (s.vx > 0f) s.vx = 0f; }
            for (int i = 0; i < n; i++) { if (!Solid(i)) continue; var o = l.o[i]; float hw = (o.w + W) * 0.5f; if (s.y >= py[i] + o.h - 0.001f || s.y + H <= py[i] + 0.001f) continue; if (px0 <= px[i] - hw + 0.02f && tx > px[i] - hw) { tx = px[i] - hw; stop = i; } else if (px0 >= px[i] + hw - 0.02f && tx < px[i] + hw) { tx = px[i] + hw; stop = i; } }
            if (stop >= 0) s.vx = 0f; s.x = tx;
            // up and down
            float ty = s.y + s.vy * Dt; int was = s.ground; int land = -1, head = -1; float y0 = s.y;
            for (int i = 0; i < n; i++)
            {
                if (!Solid(i)) continue; var o = l.o[i]; if (Abs(s.x - px[i]) >= (o.w + W) * 0.5f - 0.001f) continue; float t = py[i] + o.h, b = py[i];
                if (s.vy <= 0f && y0 >= t - 0.03f && ty <= t) { ty = t; if (s.g > 0) land = i; else head = i; } else if (s.vy >= 0f && y0 + H <= b + 0.03f && ty + H >= b) { ty = b - H; if (s.g < 0) land = i; else head = i; }
            }
            s.y = ty; if (land >= 0) { if (was < 0 && s.vy * s.g < -3f) s.landed = true; s.vy = 0f; s.ground = land; } else s.ground = -1; if (head >= 0 && s.vy * s.g > 0f) s.vy = 0f;
            // things
            for (int i = 0; i < n; i++)
            {
                if (!act[i]) continue; var o = l.o[i];
                if (o.k == K.Spring) { if (s.vy * s.g <= 0.01f && Over(s.x, s.y, px[i], py[i], o, 0f)) { s.vy = o.power * s.g; if (o.ax != 0f) s.vx = o.ax; s.ground = -1; s.coyote = 0; s.cut = true; s.sprung = true; } continue; }
                if (o.k == K.Flip) { bool inside = Over(s.x, s.y, px[i], py[i], o, 0f); if (inside && !s.flip) { s.g = (sbyte)-s.g; s.ground = -1; s.coyote = 0; s.sprung = true; } s.flip = inside; continue; }
                if (o.k == K.Star) { if (Over(s.x, s.y, px[i], py[i], o, 0f)) { s.star = true; s.starAt = f; } continue; }
                if (o.k == K.Key) { if (Over(s.x, s.y, px[i], py[i], o, 0f)) s.key = true; continue; }
                if (o.k == K.Door) { if ((!l.key || s.key) && (o.dyn >= 0 || qact[i] && Abs(px[i] - qx[i]) + Abs(py[i] - qy[i]) < 0.002f) && Abs(s.x - px[i]) < 0.42f && s.y >= py[i] - 0.3f && s.y < py[i] + o.h * 0.75f) { if (!dead) s.won = true; } continue; }
                if (Hurts(s, o, f) && Over(s.x, s.y, px[i], py[i], o, 0f) && !(o.brain == Brain.Clone && f < l.cloneN + 6)) { if (!dead) { dead = true; by = i; why = 2; } }
            }
            if (s.y < Bottom || s.y > Top) { if (!dead) { dead = true; why = 1; by = -1; } }
            if (l.cloneN > 0) { int k = f % l.cloneN; s.hist[k * 2] = s.x; s.hist[k * 2 + 1] = s.y; }
            // triggers
            for (int i = 0; i < l.t.Count; i++)
            {
                var t = l.t[i]; int a = s.fired[i]; if (a >= 0 && (t.cool <= 0f || (f - a) * Dt < t.cool)) continue; if (t.need >= 0 && s.fired[t.need] < 0) continue; bool on = false;
                switch (t.c)
                {
                    case C.X: on = s.x > t.a; break;
                    case C.XL: on = s.x < t.a; break;
                    case C.Zone: on = s.x > t.a && s.x < t.x1 && s.y > t.b - 0.05f && s.y < t.y1; break;
                    case C.On: on = s.ground == t.obj && s.ground >= 0; break;
                    case C.Land: on = s.ground == t.obj && s.landed; break;
                    case C.Touch: { var o = l.o[t.obj]; on = act[t.obj] && Abs(s.x - px[t.obj]) < (o.w + W) * 0.5f + 0.04f && s.y < py[t.obj] + o.h + 0.04f && s.y + H > py[t.obj] - 0.04f; break; }
                    case C.After: on = s.fired[t.obj] >= 0 && (f - s.fired[t.obj]) * Dt >= t.a; break;
                    case C.Jump: on = s.jumps >= (int)t.a && (t.x1 <= 0f || s.jumped); break;
                    case C.Seen: on = EyesOpen(f) && (Abs(s.vx) > 0.6f || Abs(s.vy) > 0.6f) && f > 20; break;
                    case C.Star: on = s.star; break;
                    case C.Dot: on = act[t.obj] && px[t.obj] > t.a && px[t.obj] < t.x1; break;
                }
                if (on) { s.fired[i] = f; s.hx[i] = t.c == C.Dot ? px[t.obj] : Clamp(s.x + s.vx * t.lead, 0.4f, l.w - 0.4f); }
            }
            if (dead && !s.won) Die(s, why, by);
        }
    }
}
