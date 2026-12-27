using System.Collections.Generic;
using UnityEngine;

namespace Dealer
{
    /// <summary>A visitor: walks to a car, looks at it, says what they would pay, takes the keys or leaves.</summary>
    public class Customer : MonoBehaviour
    {
        public static readonly List<Customer> All = new List<Customer>();
        enum S { Come, Look, Wait, Board, Leave }
        S state;
        public CarView car;
        public int offer, limit, mood = 3;       // current offer, the most they would pay, hearts left
        public string who;
        public bool agrees;                       // takes it at the price on the sign
        public float patience, patienceMax;
        Animator anim;
        Transform model;
        readonly List<Vector3> path = new List<Vector3>();
        float timer, speed = 2.5f, hop;
        bool talking;
        Vector3 push;

        public bool Waiting => state == S.Wait && !talking;
        public float Left => Mathf.Clamp01(patience / patienceMax);
        public string Icon { get; private set; }   // picture in the bubble over the head: think, offer, happy, angry

        public static Customer Send(CarView car)
        {
            var name = People.Names[Random.Range(0, People.Names.Length)];
            // two of the same animal never stand side by side
            for (int k = 0; k < 6; k++) { bool used = false; foreach (var o in All) if (o.who == name) used = true; if (!used) break; name = People.Names[Random.Range(0, People.Names.Length)]; }
            var go = new GameObject("Customer_" + name);
            float side = Random.value < 0.5f ? -1f : 1f;
            go.transform.position = new Vector3(side > 0 ? 29f : -10f, 0f, Layout.Walk);
            var c = go.AddComponent<Customer>();
            c.who = name; c.car = car; car.buyer = c;
            c.model = GameAssets.Spawn(name, go.transform).transform;
            c.model.localPosition = Vector3.zero; c.model.localRotation = Quaternion.identity; c.model.localScale = Vector3.one * 1.28f;
            c.anim = Chars.Setup(c.model.gameObject);
            c.speed = Random.Range(2.7f, 3.4f);
            c.GoTo(c.LookPoint());
            return c;
        }

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        Vector3 LookPoint()
        {
            var f = car.transform.position + car.transform.forward * (car.Spec.len * 0.5f + 1.15f) + car.transform.right * 1.1f;
            f.y = 0f; return f;
        }

        /// <summary>Sidewalk, the way out of the lot, the lane between the rows.</summary>
        void GoTo(Vector3 to)
        {
            path.Clear();
            var p = transform.position;
            bool fromStreet = p.z < -9.5f, toBack = to.z > -7f;
            const float laneZ = -2.9f, gateX = 5.3f;
            if (fromStreet && toBack) { path.Add(new Vector3(gateX, 0f, Layout.Walk)); path.Add(new Vector3(gateX, 0f, laneZ)); path.Add(new Vector3(to.x, 0f, laneZ)); }
            else if (fromStreet) path.Add(new Vector3(to.x, 0f, Layout.Walk));
            path.Add(to);
        }

        void Leave(bool happy)
        {
            state = S.Leave; Icon = happy ? "happy" : "angry";
            if (car != null && car.buyer == this) car.buyer = null;
            path.Clear();
            var p = transform.position;
            if (p.z > -7f) { path.Add(new Vector3(p.x, 0f, -2.9f)); path.Add(new Vector3(5.3f, 0f, -2.9f)); path.Add(new Vector3(5.3f, 0f, Layout.Walk)); }
            else path.Add(new Vector3(p.x, 0f, Layout.Walk));
            path.Add(new Vector3(Random.value < 0.5f ? 32f : -14f, 0f, Layout.Walk));
            timer = 3f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            Dodge(dt);
            bool walking = false;
            switch (state)
            {
                case S.Come:
                    walking = Walk(dt);
                    if (!walking) { state = S.Look; timer = Random.Range(1.6f, 2.6f); Icon = "think"; }
                    if (car == null || car.sold || car.slot == null) Leave(false);
                    break;
                case S.Look:
                    Face(car.transform.position, dt);
                    timer -= dt;
                    if (timer <= 0f) Decide();
                    break;
                case S.Wait:
                    Face(Player.I != null && (Player.I.transform.position - transform.position).sqrMagnitude < 16f ? Player.I.transform.position : car.transform.position, dt);
                    if (!talking) patience -= dt;
                    if (patience <= 0f) { Say("bye_wait"); Game.I.AddRep(-1); Leave(false); }
                    else if (Staff.Seller != null && !talking && patienceMax - patience > 2.5f) Staff.Seller.Serve(this);
                    break;
                case S.Board:
                    walking = Walk(dt); timer += dt;
                    if (!walking || timer > 5f) { boarded = true; model.gameObject.SetActive(false); enabled = false; Destroy(gameObject, 0.2f); }
                    break;
                case S.Leave:
                    walking = Walk(dt);
                    timer -= dt; if (timer < 0f) Icon = null;
                    if (!walking) Destroy(gameObject);
                    break;
            }
            anim.SetFloat("Speed", walking ? 0.8f : 0f, 0.08f, dt);
            anim.SetFloat("AnimSpeed", walking ? speed / 2.6f : 1f);
            if (hop > 0f) { hop -= dt; model.localPosition = new Vector3(0f, Mathf.Sin(Mathf.Clamp01(hop / 0.35f) * Mathf.PI) * 0.6f, 0f); if (hop <= 0f) model.localPosition = Vector3.zero; }
        }

        public bool boarded;

        bool Walk(float dt)
        {
            if (path.Count == 0) return false;
            var to = path[0]; var d = to - transform.position; d.y = 0f;
            if (d.magnitude < 0.12f) { path.RemoveAt(0); return path.Count > 0; }
            // wait for a car that is passing right in front
            foreach (var c in CarView.All)
            {
                if (!c.driven && !c.sold || c == car) continue;
                var ahead = transform.position + d.normalized * 1.3f;
                if (c.DistanceTo(ahead) < 0.5f) return true;
            }
            transform.position += d.normalized * Mathf.Min(speed * dt, d.magnitude);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-10f * dt));
            return true;
        }

        /// <summary>Jumps out of the way of a moving car.</summary>
        void Dodge(float dt)
        {
            if (state == S.Board) return;
            foreach (var c in CarView.All)
            {
                if (!c.driven && !c.sold || c.DistanceTo(transform.position) > 0.45f) continue;
                var l = c.transform.InverseTransformPoint(transform.position);
                var side = c.transform.right * (l.x >= 0f ? 1f : -1f);
                push = side * 5f;
                if (hop <= 0f) { hop = 0.35f; Sfx.Play("boing", transform.position); }
            }
            if (push.sqrMagnitude > 0.01f) { transform.position += push * dt; push = Vector3.MoveTowards(push, Vector3.zero, dt * 14f); }
        }

        void Face(Vector3 p, float dt)
        {
            var d = p - transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 1f - Mathf.Exp(-8f * dt));
        }

        void Decide()
        {
            int fair = car.data.Value;
            // what this car is worth to them; everybody likes a clean, perfect one a little more
            limit = CarData.Round(fair * (0.92f + 0.38f * Random.value));
            int price = car.data.price;
            if (car.data.dirt > 0.35f && Random.value < 0.5f) { Say("bye_dirty"); Leave(false); return; }
            if (price > limit * 1.38f) { Say("bye_price"); Leave(false); return; }
            agrees = price <= limit * 1.01f;
            offer = agrees ? price : CarData.Round(Mathf.Min(limit * (0.80f + 0.12f * Random.value), price * 0.96f));
            state = S.Wait; Icon = agrees ? "happy" : "offer";
            patienceMax = patience = 38f;
            Sfx.Play("customer", transform.position);
            anim.SetInteger("Emote", agrees ? 1 : 0); CancelInvoke(nameof(Calm)); Invoke(nameof(Calm), 1f);
            Game.I.Event("customer");
        }

        void Calm() { anim.SetInteger("Emote", 0); }

        void Say(string key) { HUD.I.Say(transform, Localization.T(key)); }

        public void Talk() { if (state != S.Wait) return; talking = true; Panels.I.ShowOffer(this); }
        public void EndTalk() { talking = false; patience = Mathf.Max(patience, 8f); }

        /// <summary>The dealer asks for more. True: they went up; false: they had enough and left.</summary>
        public bool AskMore()
        {
            int price = car.data.price;
            float room = limit - offer;
            mood--;
            if (room <= Mathf.Max(5f, limit * 0.01f) || mood < 0)
            {
                if (mood <= 0) { Refuse("bye_greedy"); return false; }
                return true;      // no more money, but still here: one heart less
            }
            offer = Mathf.Min(price, CarData.Round(offer + room * Random.Range(0.35f, 0.6f)));
            Sfx.UI("offer_up");
            return true;
        }

        public void Refuse(string why) { talking = false; Say(why); anim.SetInteger("Emote", 2); CancelInvoke(nameof(Calm)); Invoke(nameof(Calm), 1.2f); Leave(false); }

        public void Accept()
        {
            talking = false;
            int price = offer; var c = car;
            state = S.Board; Icon = "happy"; timer = 0f; path.Clear();
            var d = c.Door; var o = c.DoorOther;
            path.Add((transform.position - d).sqrMagnitude < (transform.position - o).sqrMagnitude ? d : o);
            speed = 4.2f;
            Game.I.Sell(c, price, this);
        }

        /// <summary>The player drove the car away while they were looking.</summary>
        public void CarTaken()
        {
            if (car != null && car.buyer == this) car.buyer = null;
            if (talking) { talking = false; Panels.I.Close(); }
            Say("bye_taken"); Leave(false);
        }
    }

    /// <summary>A sold car: waits for the new owner, honks and drives off along the street.</summary>
    public class LeavingCar : MonoBehaviour
    {
        CarView car; Customer who; Mover mover; float wait = 0.6f, honk; bool gone;

        public static void Begin(CarView c, Customer who)
        {
            var l = c.gameObject.AddComponent<LeavingCar>(); l.car = c; l.who = who;
            var p = c.transform.position; var pts = new List<Vector3> { p };
            if (p.z > -4f) { pts.Add(new Vector3(p.x, 0, -2.85f)); pts.Add(new Vector3(5.0f, 0, -2.85f)); pts.Add(new Vector3(5.0f, 0, Layout.RoadNear)); }
            else pts.Add(new Vector3(p.x, 0, Layout.RoadNear));
            pts.Add(new Vector3(46f, 0, Layout.RoadNear));
            l.mover = new Mover(pts, 2.6f);
        }

        void Update()
        {
            if (who != null && !who.boarded) return;
            wait -= Time.deltaTime; if (wait > 0f) return;
            if (!gone) { gone = true; Sfx.Play("door", transform.position); Sfx.Play("engine_start", transform.position); Sfx.Play("honk", transform.position); car.Bounce(0.6f); Vfx.Spawn("Hearts", transform.position + Vector3.up * 1.8f); }
            honk -= Time.deltaTime;
            float v = 7f;
            // give way: somebody parked in the lane, traffic on the street
            var ahead = mover.At(mover.dist + car.Spec.len * 0.5f + 1.6f);
            foreach (var c in CarView.All) if (c != car && !c.sold && c.DistanceTo(ahead) < 0.7f && blocked < 6f) { v = 0f; blocked += Time.deltaTime; if (honk <= 0f) { honk = 1.6f; Sfx.Play("honk", transform.position); } }
            if (transform.position.z > Layout.Curb - 1.6f && ahead.z < Layout.Walk + 0.5f && !Traffic.Clear(transform.position.x, 11f, 5f, transform)) v = 0f;
            mover.speed = Mathf.MoveTowards(mover.speed, v, Time.deltaTime * (v < mover.speed ? 16f : 6f));
            mover.Step(Time.deltaTime, transform, car);
            if (mover.Done || transform.position.x > 36f) Destroy(gameObject);
        }
        float blocked;
        void OnEnable() { Traffic.Users.Add(transform); }
        void OnDisable() { Traffic.Users.Remove(transform); }
    }

    /// <summary>Drives something along a line with rounded corners.</summary>
    public class Mover
    {
        readonly List<Vector3> pts = new List<Vector3>(); readonly List<float> at = new List<float>();
        public float dist, speed; public float Length => at[at.Count - 1]; public bool Done => dist >= Length - 0.01f;

        public Mover(List<Vector3> corners, float radius)
        {
            pts.Add(corners[0]);
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Vector3 a = corners[i - 1], b = corners[i], c = corners[i + 1];
                float r = Mathf.Min(radius, (b - a).magnitude * 0.48f, (c - b).magnitude * 0.48f);
                Vector3 p0 = b + (a - b).normalized * r, p1 = b + (c - b).normalized * r;
                for (int k = 0; k <= 10; k++) { float t = k / 10f; pts.Add(Vector3.Lerp(Vector3.Lerp(p0, b, t), Vector3.Lerp(b, p1, t), t)); }
            }
            pts.Add(corners[corners.Count - 1]);
            float d = 0f; at.Add(0f);
            for (int i = 1; i < pts.Count; i++) { d += (pts[i] - pts[i - 1]).magnitude; at.Add(d); }
        }

        public Vector3 At(float d)
        {
            d = Mathf.Clamp(d, 0f, Length);
            int i = 1; while (i < at.Count - 1 && at[i] < d) i++;
            return Vector3.Lerp(pts[i - 1], pts[i], Mathf.InverseLerp(at[i - 1], at[i], d));
        }

        public void Step(float dt, Transform t, CarView car)
        {
            float move = speed * dt; dist += move;
            // the axles follow the line, so the body swings like a real car
            float half = car != null ? car.Spec.len * 0.3f : 1.3f;
            Vector3 p = At(dist), f = At(Mathf.Min(Length, dist + half)), b = dist - half < 0f ? p - t.forward * half : At(dist - half);
            var dir = f - b; dir.y = 0f;
            float old = t.eulerAngles.y;
            t.position = p;
            if (dir.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(dir);
            if (car != null) car.Roll(move, Mathf.Clamp(Mathf.DeltaAngle(old, t.eulerAngles.y) / Mathf.Max(dt, 0.001f) * 0.5f, -32f, 32f));
        }
    }
}
