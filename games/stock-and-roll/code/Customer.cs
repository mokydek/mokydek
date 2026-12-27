using System.Collections.Generic;
using UnityEngine;

namespace Mart
{
    /// <summary>Comes in with a list, fills the basket, queues, pays and leaves, happy or not.</summary>
    public class Customer : MonoBehaviour
    {
        public class Wish { public int kind, need, got; }
        public enum S { Come, Walk, Look, Pick, ToTill, Line, Pay, Solo, Leave }
        public static readonly List<Customer> All = new List<Customer>(); static readonly string[] who = { "cat", "pig", "bunny", "bear", "frog", "sheep", "duck", "fox", "hippo", "elephant" }; 
        public Body b; public Walker w; public S state = S.Come; public readonly List<Wish> list = new List<Wish>(); public Wish cur; public bool vip; public float mood = 1f, waited; public Till till; public int handed; Shelf shelf; int spot = -1; float timer, line, showTime; string shown; readonly List<int> goods = new List<int>(); readonly List<GameObject> inside = new List<GameObject>(); Transform basket, paper; public float Generous { get { return vip ? 3f : 1f; } } float party;
        public string Face { get { return showTime > 0f ? shown : null; } }
        public int Left { get { return cur != null ? cur.need - cur.got : 0; } }
        public bool Waiting { get { return state == S.Pick && shelf != null && shelf.stock == 0 && timer < -0.6f; } }
        /// <summary>1 = patient, 0 = gives this wish up.</summary>
        public float Patience { get { return Mathf.Clamp01(1f - waited / Limit); } } float Limit { get { return vip ? 40f : 22f; } }

        public static Customer Create(bool vip)
        {
            int k = Pick(); float side = Random.value < 0.65f ? -1f : 1f; if (vip) side = -1f; var at = new Vector2(side < 0f ? -21f : 19.5f, Random.Range(-2.3f, -1.4f)); var b = Body.Create(vip ? "lion" : who[k], at, new Vector2(-side, 0f)); var c = b.gameObject.AddComponent<Customer>(); c.b = b; c.vip = vip; c.w = new Walker(b) { speed = Random.Range(1.9f, 2.3f) }; c.List(); c.basket = GameAssets.Spawn("Basket", b.transform).transform; c.basket.localScale = Vector3.one * 0.86f; c.w.Go(Layout.Entrance + new Vector2(Random.Range(-0.5f, 0.5f), -0.6f)); All.Add(c); return c;
        }
        /// <summary>Somebody who is not in the shop yet, if possible.</summary>
        static int Pick() { int best = 0; float low = 1e9f; for (int i = 0; i < who.Length; i++) { float n = Random.value; foreach (var c in All) if (c.b.who == who[i]) n += 2f; if (n < low) { low = n; best = i; } } return best; }
        void OnDestroy() { All.Remove(this); if (w != null) w.Drop(); FreeSpot(); if (till != null) till.line.Remove(this); }

        void List()
        {
            var open = Game.I.shelves; int kinds = Mathf.Min(open.Count, vip ? 3 : 1 + Mathf.Min(2, Random.Range(0, 3))); var pool = new List<Shelf>(open); int top = open.Count;
            while (list.Count < kinds && pool.Count > 0) { int i = Random.Range(0, pool.Count); if (Random.value < 0.45f) i = Mathf.Max(i, Random.Range(0, pool.Count)); int k = pool[i].kind; pool.RemoveAt(i); list.Add(new Wish { kind = k, need = vip ? Random.Range(3, 6) : top == 1 ? Random.Range(1, 3) : Random.Range(1, 4) }); }
        }

        void FreeSpot() { if (shelf != null && spot >= 0 && shelf.spots[spot] == this) shelf.spots[spot] = null; spot = -1; }
        public void Show(string face, float time = 2.4f) { shown = face; showTime = time; }

        /// <summary>The nearest shelf that still has something for the list; none left: to the till, or home.</summary>
        void Next()
        {
            FreeSpot(); Wish best = null; Shelf bs = null; float bd = 1e9f; foreach (var q in list) { if (q.got >= q.need) continue; var s = Game.I.ShelfOf(q.kind); if (s == null) continue; float d = (s.pos - b.pos).magnitude + (s.stock == 0 ? 9f : 0f); int busy = 0; foreach (var x in s.spots) if (x != null) busy++; d += busy * 1.5f; if (d < bd) { bd = d; best = q; bs = s; } }
            cur = best; shelf = bs; if (best != null) { state = S.Walk; Stand(); return; }
            if (goods.Count == 0) { Leave(false); return; } till = null; float td = 1e9f; foreach (var t in Till.All) { float d = (t.pos - b.pos).magnitude * 0.5f + t.line.Count * 3f + (t.Staffed ? 0f : 4f); if (d < td) { td = d; till = t; } } if (till == null) { Leave(false); return; } till.line.Add(this); state = S.ToTill; w.Go(Layout.Queue(till.hall, till.line.Count - 1)); at = till.line.Count - 1; line = 0f;
        }
        int at;

        void Stand() { for (int i = 0; i < 4; i++) { int k = (i * 3 + (int)(b.pos.x * 7f) & 3) % 4; if (shelf.spots[k] == null) { spot = k; shelf.spots[k] = this; w.Go(shelf.Spot(k)); return; } } w.Go(shelf.pos + new Vector2(Random.Range(-1.6f, 1.6f), -2.0f)); spot = -1; }

        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; showTime -= dt; party = Mathf.MoveTowards(party, Disco.On ? 1f : 0f, dt * 2f); b.dance = party * (b.speed > 0.4f ? 0.45f : 1f);
            switch (state)
            {
                case S.Come: if (w.Tick(dt)) { Sfx.Play("bell", b.transform.position, vip ? 1.25f : 0f, 0.7f); if (vip) { HUD.I.Toast(Localization.T("vip"), new Color32(214, 120, 20, 255)); Sfx.UI("goal"); } Show(vip ? "love" : "happy", 1.2f); state = S.Look; w.Go(Layout.Entrance + new Vector2(Random.Range(-0.4f, 0.8f), 1.3f)); } break;
                case S.Look: if (w.Tick(dt)) Next(); break;
                case S.Walk: if (w.Tick(dt)) { b.Look(new Vector2(0f, 1f), dt); if (spot < 0) { timer -= dt; if (timer < 0f) { timer = 0.5f; Stand(); } } else { state = S.Pick; timer = 0.15f; waited = 0f; } } break;
                case S.Pick: Picking(dt); break;
                case S.ToTill: case S.Line:
                    int me = till.line.IndexOf(this); if (me < 0) { Leave(false); break; } if (me != at) { at = me; w.Go(Layout.Queue(till.hall, me)); } line += dt; if (w.Tick(dt)) { state = S.Line; b.Look(me == 0 ? new Vector2(0f, 1f) : new Vector2(-Layout.QueueDir[till.hall], 0.25f), dt); } if (line > 26f && line - dt <= 26f) { mood -= 0.25f; Show("ok"); } if (line > 60f && line - dt <= 60f) { mood -= 0.35f; Show("sad"); } break;
                case S.Pay: w.Tick(dt); b.Look(new Vector2(0f, 1f), dt); break;
                case S.Solo: if (w.Tick(dt)) b.Look(new Vector2(0f, -1f), dt); break;
                case S.Leave: if (w.Tick(dt)) { if (gone) { Destroy(gameObject); return; } gone = true; w.Go(new Vector2(Random.value < 0.5f ? -22f : 21f, Random.Range(-2.4f, -1.4f))); } break;
            }
            b.Tick(dt); Carry(dt);
        }
        bool gone;

        void Picking(float dt)
        {
            w.Tick(dt); b.Look(new Vector2(0f, 1f), dt); timer -= dt; if (shelf.stock > 0)
            {
                if (timer > 0f) return; timer = 0.34f; waited = Mathf.Max(0f, waited - 4f); Vector3 from; if (!shelf.Take(out from)) return; cur.got++; int k = cur.kind; goods.Add(k); b.Pop(0.05f); Sfx.Play("take", from, 0.95f + 0.05f * goods.Count); int n = goods.Count; Fly.Go("G_" + MartData.Goods[k], from, () => basket != null ? basket.position + Vector3.up * 0.15f : from, 0.24f, 0.35f, () => { if (this != null && basket != null) Put(k, n); }, 1f, 0.62f); if (cur.got >= cur.need) { timer = 0.2f; Next(); }
            }
            else
            {
                // the first customers wait for a player who is still learning
                int learnt = Game.I.save.tut; waited += dt * (learnt < 5 ? 0.45f : 1f); if (learnt < 3) waited = Mathf.Min(waited, Limit * 0.55f); b.sad = waited > Limit * 0.6f ? 1f : 0f; if (waited < Limit) return; b.sad = 0f; mood -= 0.45f; Show("sad", 2.6f); Sfx.Play("aww", b.transform.position); list.Remove(cur); Next();
            }
        }

        void Put(int kind, int n) { if (inside.Count >= 6 || basket == null) return; var g = GameAssets.Spawn("G_" + MartData.Goods[kind], basket); int i = inside.Count; g.transform.localPosition = new Vector3((i % 3 - 1) * 0.105f, 0.05f + 0.09f * (i / 3), i % 2 == 0 ? 0.035f : -0.04f); g.transform.localRotation = Quaternion.Euler(0f, 70f * i, 8f * (i % 3 - 1)); g.transform.localScale = Vector3.one * 0.62f; inside.Add(g); }

        void Carry(float dt)
        {
            float s = Mathf.Sin(Time.time * 4f) * Mathf.Clamp01(b.speed); if (basket != null) { basket.localPosition = new Vector3(-0.47f, 0.25f, 0.06f + 0.06f * s); basket.localRotation = Quaternion.Euler(-10f * s, 90f, 0f); } if (paper != null) { paper.localPosition = new Vector3(0f, 0.60f, 0.47f); }
        }

        // ------------------------------------------------------------------ at the till
        public bool Ready { get { return state == S.Line && at == 0 && !w.Moving; } }
        public Vector3 HandPoint { get { return paper != null ? paper.position + Vector3.up * 0.35f : basket != null ? basket.position + Vector3.up * 0.2f : b.Point(0f, 0.4f, 0.9f); } }
        /// <summary>The basket goes away, a paper bag appears.</summary>
        public void Unpack() { state = S.Pay; handed = 0; if (basket != null) Destroy(basket.gameObject); basket = null; inside.Clear(); paper = GameAssets.Spawn("Bag", b.transform).transform; b.carry = 1f; Juice.Pop(paper, 1.25f); }
        public bool Hand(out int kind) { kind = 0; if (handed >= goods.Count) return false; kind = goods[handed++]; return true; }
        public int Pieces { get { return goods.Count; } }
        public void Paid(int sum) { till = null; bool fine = mood > 0.7f; Leave(true); Show(fine ? "love" : mood > 0.4f ? "happy" : "ok"); if (fine) Vfx.Spawn("Hearts", b.transform.position + Vector3.up * b.tall, 3f); Sfx.Play(fine ? "yay" : "hm", b.transform.position); if (vip) StartCoroutine(Encore()); }

        /// <summary>The rock star thanks with a solo in the middle of the shop.</summary>
        System.Collections.IEnumerator Encore()
        {
            state = S.Solo; int h = b.pos.x > 8f ? 1 : b.pos.x < -8f ? 2 : 0; w.Go(new Vector2((Layout.X0[h] + Layout.X1[h]) * 0.5f, 4.3f)); while (w.Moving) yield return null;
            if (paper != null) paper.gameObject.SetActive(false); b.carry = 0f; var g = GameAssets.Spawn("Guitar", b.transform).transform; g.localPosition = new Vector3(0.02f, 0.80f, 0.38f); g.localRotation = Quaternion.Euler(0f, 0f, 62f); g.localScale = Vector3.one * 1.05f; Juice.Pop(g, 1.3f); b.strum = 1f; Sfx.Play("solo", b.transform.position);
            float t = 0f; int n = 0; while (t < 3.4f) { t += Time.deltaTime; if (t > n * 0.4f) { n++; Vfx.Spawn("Notes", b.transform.position + Vector3.up * 1.6f, 3f); } yield return null; }
            b.strum = 0f; Disco.Add(0.30f); Destroy(g.gameObject); if (paper != null) paper.gameObject.SetActive(true); b.carry = 1f; state = S.Leave; gone = false; w.Go(Layout.Exit(h) + new Vector2(0f, -0.8f));
        }

        void Leave(bool paid)
        {
            FreeSpot(); if (till != null) { till.line.Remove(this); till = null; } cur = null; state = S.Leave; gone = false; int h = 0; float bd = 1e9f; foreach (var t in Till.All) { float d = Mathf.Abs(Layout.ExitX[t.hall] - b.pos.x); if (d < bd) { bd = d; h = t.hall; } } w.Go(Layout.Exit(h) + new Vector2(Random.Range(-0.3f, 0.3f), -0.8f)); if (!paid) { mood = Mathf.Min(mood, 0.15f); Show("sad", 3f); Game.I.Rate(0f); if (basket != null) { Destroy(basket.gameObject); basket = null; } }
        }
        public bool Leaving { get { return state == S.Leave; } }
    }
}
