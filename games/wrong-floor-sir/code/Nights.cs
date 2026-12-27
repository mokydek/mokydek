using System.Collections.Generic;
using UnityEngine;

namespace Lift
{
    /// <summary>Who rings when.</summary>
    public static class Nights
    {
        public const int Last = 7; static readonly int[] calls = { 7, 8, 9, 10, 11, 12, 12 }, bad = { 3, 4, 5, 6, 7, 8, 8 }, top = { 6, 7, 9, 10, 12, 13, 13 }; static readonly float[] time = { 7.8f, 7.2f, 6.7f, 6.3f, 5.9f, 5.5f, 5.2f };
        static readonly W[][] must = { new[] { W.Dark, W.Flip, W.Runner }, new[] { W.Grin, W.Red, W.Back, W.Neck }, new[] { W.MGrin, W.Float, W.MDrip, W.Crowd }, new[] { W.Number, W.MWaiter, W.Giant, W.Water }, new[] { W.Floor13, W.Still, W.Asks13, W.Phone }, new[] { W.Again, W.Ghost, W.MCoat, W.Twin, W.Empty }, new[] { W.Floor13, W.Again, W.NoShadow, W.Breath } };
        public static int Calls(int n) { return calls[Mathf.Clamp(n, 1, Last) - 1]; }
        /// <summary>Seconds from the opening of the doors until somebody stands in the lift.</summary>
        public static float Time(int n) { return time[Mathf.Clamp(n, 1, Last) - 1]; }
        public static int Top(int n) { return top[Mathf.Clamp(n, 1, Last) - 1]; }
        static int R(int a, int b) { return Random.Range(a, b); }
        static T Take<T>(List<T> l) { int i = R(0, l.Count); var x = l[i]; l.RemoveAt(i); return x; }

        public static List<Call> Make(int n)
        {
            n = Mathf.Clamp(n, 1, Last); int count = calls[n - 1], wrongs = bad[n - 1]; var plan = new List<W>(must[n - 1]); var pool = Wrong.Pool(n, w => !(w >= W.Floor13)); foreach (var w in plan) pool.Remove(w); int subtle = 0; foreach (var w in plan) if (Wrong.Subtle(w)) subtle++;
            // things nobody has seen yet come first
            var fresh = pool.FindAll(w => !Save.Seen(w) && Wrong.Since(w) == n); while (plan.Count < wrongs && pool.Count > 0) { var from = fresh.Count > 0 && Random.value < 0.75f ? fresh : pool; var w = from[R(0, from.Count)]; pool.Remove(w); fresh.Remove(w); if (Wrong.Subtle(w) && ++subtle > 2) continue; if (Wrong.Mirror(w) && plan.FindAll(Wrong.Mirror).Count >= (n < 6 ? 2 : 3)) continue; plan.Add(w); }
            var order = new List<W>(); for (int i = 0; i < count - plan.Count; i++) order.Add(W.None); if (n == 1) order = new List<W> { W.None, W.None, W.Dark, W.None, W.Flip, W.None, W.Runner }; else if (n == 2) { Mix(order, plan, W.Grin, 1); } else if (n == 3) { Mix(order, plan, W.MGrin, 1); } else if (n == 4) { Mix(order, plan, W.Number, 1); } else Mix(order, plan, W.None, 1);
            // a guest can only call again after he has been brought to his floor
            int again = order.IndexOf(W.Again); if (again >= 0) { int k = 0, at = -1; for (int i = 0; i < order.Count; i++) { if (order[i] == W.None) k++; if (k >= 2) { at = i; break; } } if (at >= 0 && again <= at) { order.RemoveAt(again); order.Insert(Mathf.Min(order.Count, at + R(0, 2)), W.Again); } }
            var l = new List<Call>(); var guests = new List<Who>(Who.All); int here = Floors.L; foreach (var w in order) { var c = One(n, w, guests, l, here); l.Add(c); here = c.wrong == W.None ? c.to : c.from == Floors.X ? here : c.from; }
            int exits = n < 5 ? 0 : n == 5 ? 1 : 2; for (int g = 0; g < 40 && exits > 0; g++) { var c = l[R(2, l.Count)]; if (c.wrong != W.None || c.exit != W.None || c.who == null) continue; c.exit = Exit(); if (c.exit == W.Number && c.to == Floors.L) continue; exits--; }
            for (int i = 0; i < l.Count; i++) l[i].hint = n == 1 || i < 2 && n == 2 || l[i].wrong == W.MGrin && n == 3 || l[i].wrong == W.Floor13 && n == 5 || l[i].exit != W.None && n == 5; return l;
        }
        static W Exit() { var x = Wrong.Pool(7, Wrong.AtExit); return x[R(0, x.Count)]; }
        /// <summary>Mixes right and wrong so that there are never more than three of a kind in a row; the first one is right, "early" comes soon.</summary>
        static void Mix(List<W> order, List<W> plan, W early, int at) { int guard = 0; var all = new List<W>(order); foreach (var w in plan) if (w != early) all.Add(w); List<W> best = null; while (guard++ < 200) { var src = new List<W>(all); var o = new List<W>(); while (src.Count > 0) o.Add(Take(src)); if (early != W.None) o.Insert(Mathf.Min(at, o.Count), early); int run = 1; bool ok = o[0] == W.None; for (int i = 1; i < o.Count; i++) { run = (o[i] == W.None) == (o[i - 1] == W.None) ? run + 1 : 1; if (run > 3) ok = false; } best = o; if (ok) break; } order.Clear(); order.AddRange(best); }

        static Call One(int n, W w, List<Who> guests, List<Call> done, int here)
        {
            var c = new Call { wrong = w }; int max = Top(n); int prev = done.Count > 0 ? done[done.Count - 1].from : -1; if (w == W.Floor13) { c.from = Floors.X; return c; } do c.from = R(Floors.L, max + 1); while (c.from == here || c.from == prev || w == W.Number && c.from == Floors.L); do c.to = R(Floors.L, max + 1); while (c.to == c.from); if (Random.value < 0.22f && c.from != Floors.L) c.to = Floors.L; if (w == W.Asks13) c.to = Floors.X; if (Wrong.Alone(w)) return c;
            if (w == W.Again) { var l = new List<Who>(); foreach (var d in done) if (d.wrong == W.None && d.who != null) l.Add(d.who); if (l.Count > 0) { c.who = l[R(0, l.Count)]; return c; } }
            if (guests.Count == 0) guests.AddRange(Who.All); if (w == W.Double || w == W.Empty) { var l = guests.FindAll(g => w == W.Empty ? g.hat : g.id != "knock1"); if (l.Count == 0) { l = Who.All.FindAll(g => w == W.Empty ? g.hat : g.id != "knock1"); c.who = l[R(0, l.Count)]; return c; } c.who = l[R(0, l.Count)]; guests.Remove(c.who); return c; } if (Wrong.Mirror(w) || w == W.Hollow || w == W.Upside) { System.Predicate<Who> fit = g => g.id != "knock1" && (Wrong.Mirror(w) && w != W.MFace || g.id != "owl" && g.id != "plum" && g.id != "doze"); var l = guests.FindAll(fit); if (l.Count == 0) l = Who.All.FindAll(fit); c.who = l[R(0, l.Count)]; guests.Remove(c.who); return c; } c.who = Take(guests); return c;
        }

        // ------------------------------------------------------------------ overtime
        static readonly List<string> last = new List<string>(); static readonly List<W> lastW = new List<W>(); static int runRight, runWrong;
        public static void BeginOvertime() { last.Clear(); lastW.Clear(); runRight = runWrong = 0; }
        public static float OverTime(int i) { return Mathf.Max(3.3f, 5.6f - i * 0.055f); }
        public static Call Over(int i, int here)
        {
            bool wrong = i > 0 && (runRight >= 3 || runWrong < 3 && Random.value < 0.56f); W w = W.None; if (wrong) { var pool = Wrong.Pool(7, q => q != W.Again); foreach (var q in lastW) pool.Remove(q); var fresh = pool.FindAll(q => !Save.Seen(q)); w = fresh.Count > 0 && Random.value < 0.35f ? fresh[R(0, fresh.Count)] : pool[R(0, pool.Count)]; lastW.Add(w); if (lastW.Count > 12) lastW.RemoveAt(0); runWrong++; runRight = 0; } else { runRight++; runWrong = 0; }
            var g = Who.All.FindAll(q => !last.Contains(q.id)); var c = One(7, w, g, new List<Call>(), here); if (c.who != null) { last.Add(c.who.id); if (last.Count > 5) last.RemoveAt(0); } if (w == W.None && i > 3 && Random.value < 0.18f) c.exit = Exit(); if (c.exit == W.Number && c.to == Floors.L) c.exit = W.Red; return c;
        }
    }
}
