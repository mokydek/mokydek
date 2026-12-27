using System.Collections.Generic;
using UnityEngine;

namespace Mart
{
    /// <summary>A turtle on roller skates that brings crates from the pallets to the shelves.</summary>
    public class Turtle : MonoBehaviour
    {
        enum S { Rest, Fetch, Load, Bring, Empty }
        Body b; Walker w; Tower tower; S state; Shelf goal; int want; float timer; int index; Vector2 home;
        public static Turtle Create(int index, bool fresh) { var home = new Vector2(index == 0 ? -1.7f : index == 1 ? 1.7f : 0f, index == 2 ? 13.2f : 14.4f); var b = Body.Create("turtle", home, new Vector2(0f, -1f)); var t = b.gameObject.AddComponent<Turtle>(); t.b = b; t.home = home; t.index = index; t.w = new Walker(b); t.tower = new Tower(b, 0.86f, 0.52f, 0.62f); if (fresh) b.Pop(0.4f); return t; }
        void OnDestroy() { if (w != null) w.Drop(); if (goal != null) goal.coming -= want * Shelf.PerCrate; if (tower != null) tower.Clear(); }

        Shelf Choose()
        {
            Shelf best = null; float top = 0f; foreach (var s in Game.I.shelves) { int room = s.Room - s.coming; if (room < Shelf.PerCrate) continue; int q = 0; foreach (var x in s.spots) if (x != null) q++; float v = room * (1f + 0.7f * q) * Mathf.Sqrt(s.Price) / (10f + (s.pallet - b.pos).magnitude) * (s.stock < 3 ? 1.8f : 1f); if (v > top) { top = v; best = s; } } return best;
        }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; w.speed = Power.StaffSpeed * (Disco.On ? 1.3f : 1f); timer -= dt; b.dance = state == S.Rest && !w.Moving ? (Disco.On ? 1f : 0.45f) : Disco.On ? 0.3f : 0f; b.carry = tower.Count > 0 ? 1f : 0f; bool there = w.Tick(dt); b.roll = Mathf.Lerp(b.roll, 0f, dt * 6f);
            switch (state)
            {
                case S.Rest: if (there) b.Look(new Vector2(0f, -1f), dt); if (timer > 0f) break; timer = 0.4f; goal = Choose(); if (goal == null) { if (there && (b.pos - home).sqrMagnitude > 1f) w.Go(home); break; } want = Mathf.Min(Power.StaffCrates, (goal.Room - goal.coming) / Shelf.PerCrate); goal.coming += want * Shelf.PerCrate; state = S.Fetch; w.Go(goal.pallet + new Vector2(0.45f * (index - 1), -1.12f)); break;
                case S.Fetch: if (there) { state = S.Load; timer = 0.1f; } break;
                case S.Load: b.Look(new Vector2(0f, 1f), dt); if (timer > 0f) break; if (tower.Count >= want) { state = S.Bring; w.Go(goal.pos + new Vector2(0.75f * (index - 1), 1.05f)); break; } timer = 0.24f; tower.Add(goal.kind, goal.Pallet.position + Vector3.up * 0.8f); b.Pop(0.05f); break;
                case S.Bring: if (there) { state = S.Empty; timer = 0.1f; } break;
                case S.Empty: b.Look(new Vector2(0f, -1f), dt); if (timer > 0f) break; if (tower.Count == 0) { goal = null; want = 0; state = S.Rest; timer = 0.05f; break; } timer = 0.22f; Vector3 at; Quaternion rot; if (!tower.Take(goal.kind, out at, out rot)) break; want--; goal.coming -= Shelf.PerCrate; var g = goal; Fly.Go("Crate_" + MartData.Goods[g.kind], at, () => g.Middle, 0.24f, 0.5f, () => { g.Fill(Shelf.PerCrate); Vfx.Spawn("Puff", g.Middle, 2f); }, 0.86f, 0.55f, default(Vector3), rot); break;
            }
            tower.Tick(dt); b.Tick(dt);
        }
    }

    /// <summary>The goose at the door: nobody leaves with a full sack.</summary>
    public class Goose : MonoBehaviour
    {
        public static Goose I; Body b; Walker w; float again, look; public static readonly Vector2 Post = new Vector2(-2.7f, 1.0f);
        public static void Create(bool fresh) { var b = Body.Create("goose", Post, new Vector2(-0.6f, -1f)); I = b.gameObject.AddComponent<Goose>(); I.b = b; I.w = new Walker(b); if (fresh) b.Pop(0.4f); }
        void OnDestroy() { if (w != null) w.Drop(); if (I == this) I = null; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; var r = Raccoon.I; bool hunt = r != null && r.Alarm; w.speed = hunt ? 3.9f : 1.8f; again -= dt; look -= dt; b.dance = Disco.On && !hunt ? 0.8f : 0f;
            if (hunt) { if (again <= 0f) { again = 0.35f; w.Go(r.Ahead(0.5f)); if (Random.value < 0.35f) Sfx.Play("goose", b.transform.position); } if ((r.b.pos - b.pos).magnitude < 0.95f) { Sfx.Play("goose", b.transform.position); r.Caught(false); again = 0.6f; } }
            else if (!w.Moving && (b.pos - Post).sqrMagnitude > 0.5f && again <= 0f) { again = 1f; w.Go(Post); }
            if (w.Tick(dt) && !hunt) { if (look < -3f) look = 3f; b.Look(look > 0f ? new Vector2(-0.8f, -1f) : new Vector2(0.4f, -1f), dt, 3f); } b.Tick(dt);
        }
    }

    /// <summary>The raccoon: tiptoes in, fills his sack and runs. Bump into him!</summary>
    public class Raccoon : MonoBehaviour
    {
        public static Raccoon I; enum S { Sneak, Take, Run, Flee } public Body b; Walker w; S state; Shelf goal; float timer; int loot, value; Transform sack; public bool Alarm { get { return state == S.Take || state == S.Run; } } public bool Thief { get { return state != S.Flee; } } bool outside;
        public static void Create()
        {
            var g = Game.I; Shelf best = null; int n = 0; foreach (var s in g.shelves) if (s.stock >= 4 && Random.Range(0, ++n) == 0) best = s; if (best == null) return; var b = Body.Create("raccoon", new Vector2(-20f, -1.8f), new Vector2(1f, 0f)); I = b.gameObject.AddComponent<Raccoon>(); I.b = b; b.sneak = true; I.w = new Walker(b) { speed = 1.75f }; I.goal = best; I.sack = GameAssets.Spawn("Sack", b.transform).transform; I.sack.localPosition = new Vector3(0f, 0.86f, -0.42f); I.sack.localScale = Vector3.one * 0.62f; I.w.Go(Layout.Entrance + new Vector2(0f, 0.8f));
        }
        void OnDestroy() { if (w != null) w.Drop(); if (I == this) I = null; }
        /// <summary>Where he will be in a moment.</summary>
        public Vector2 Ahead(float t) { return b.pos + b.face * (b.speed * t); }
        bool inside, peel;
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; bool there = w.Tick(dt); timer -= dt;
            switch (state)
            {
                case S.Sneak: if (!there) break; if (!inside) { inside = true; w.Go(goal.pos + new Vector2(goal.pos.x < 0f ? 1.75f : -1.75f, -0.55f)); break; } state = S.Take; timer = 0.5f; HUD.I.Alarm(); Sfx.UI("alarm"); break;
                case S.Take: b.Look(goal.pos - b.pos, dt); if (timer > 0f) break; Vector3 from; if (loot < 5 && goal.Take(out from)) { timer = 0.26f; loot++; value += goal.Price; Fly.Go("G_" + MartData.Goods[goal.kind], from, () => sack != null ? sack.position : from, 0.22f, 0.5f, null, 1f, 0.5f); Sfx.Play("take", from); sack.localScale = Vector3.one * (0.62f + 0.09f * loot); b.Pop(0.06f); break; } state = S.Run; b.sneak = false; w.speed = 3.35f + 0.05f * Game.I.shelves.Count; Sfx.Play("cackle", b.transform.position); w.Go(Layout.Entrance + new Vector2(0f, -1.0f)); break;
                case S.Run: if (!peel && timer < -0.9f && b.pos.y > 1.5f) { peel = true; Peel.Drop(b.pos); } if (!there) break; if (!outside) { outside = true; w.Go(new Vector2(-23f, -1.8f)); break; } HUD.I.Toast(Localization.T("robbed"), UISkin.I.bad); Game.I.Rate(0.2f); Destroy(gameObject); return;
                case S.Flee: if (!there) break; if (!outside) { outside = true; w.Go(new Vector2(-23f, -1.8f)); break; } Destroy(gameObject); return;
            }
            b.Tick(dt);
        }
        public void Caught(bool byPlayer)
        {
            if (state == S.Flee) return; int pay = Mathf.Max(20, Mathf.RoundToInt((value + goal.Price * 4) * Power.Pay * (byPlayer ? 3f : 1.5f))); var at = b.transform.position; state = S.Flee; b.sneak = false; b.flee = 1f; b.Flash(Color.white); b.Pop(0.35f); if (sack != null) Destroy(sack.gameObject); sack = null; w.speed = 5.2f; outside = false; if (b.pos.y < 0.2f) { outside = true; w.Go(new Vector2(-23f, -1.8f)); } else w.Go(Layout.Entrance + new Vector2(0f, -1.0f));
            Sfx.Play("bump", at); Sfx.UI("caught"); Cam.Shake(0.35f); Vfx.Spawn("Stars", at + Vector3.up * 1.1f, 3f); Vfx.Spawn("Smoke", at + Vector3.up * 0.6f, 3f); for (int i = 0; i < 8; i++) { float a = i * 0.785f; Fly.Go("Coin", at + Vector3.up * 0.9f, () => Player.I.b.Point(0f, 0f, 0.9f), 0.55f + 0.05f * i, 1.4f + 0.2f * (i % 3), null, 0.9f, 0.4f, new Vector3(0f, 720f, 0f)); }
            Game.I.Earn(pay); HUD.I.Toast(Localization.T(byPlayer ? "caught" : "caught_goose") + "  +" + UIText.Money(pay), new Color32(52, 146, 70, 255)); Disco.Add(0.20f);
        }
    }

    /// <summary>A banana peel the raccoon leaves behind: whoever skates over it spins round once.</summary>
    public class Peel : MonoBehaviour
    {
        Vector2 pos; float life = 9f;
        public static void Drop(Vector2 at) { var go = GameAssets.Spawn("Peel"); go.transform.position = Layout.P(at, 0.01f); var p = go.AddComponent<Peel>(); p.pos = at; Juice.Pop(go.transform, 1.4f); }
        void Update() { life -= Time.deltaTime; if (life < 0.4f) transform.localScale = Vector3.one * Mathf.Max(0.01f, life / 0.4f); if (life <= 0f) { Destroy(gameObject); return; } var p = Player.I; if (p == null || life < 0.4f || (p.b.pos - pos).magnitude > 0.55f || p.Speed < 1.5f) return; p.Slip(); Fly.Go("Peel", transform.position, () => Layout.P(pos + new Vector2(1.6f, 1.2f), 0f), 0.7f, 1.8f, null, 1f, 0.2f, new Vector3(400f, 600f, 0f)); Destroy(gameObject); }
    }
}
