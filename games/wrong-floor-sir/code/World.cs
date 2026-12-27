using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Lift
{
    /// <summary>The lift: cabin, gate, doors, shaft, the two cameras (the eyes of the lift boy and his round mirror) and all the light.</summary>
    public sealed class World : MonoBehaviour
    {
        public static World I; public const float Storey = 3.3f; public const int Real = 8, Glass = 9;
        public Camera eye, mir; public RenderTexture pic, mirrorPic; public Hall hall; public float open, gate, at = 1f; public Transform cabin; Kit box, gateL, gateR, hand; Material lampGlass; sealed class Floor { public Transform root; public Kit shaft, l, r; public TMPro.TextMeshPro name; public int index = -99; } readonly Floor[] floors = new Floor[4]; public Person me, reflection, reflection2; public float Tilt; public float cabinLight = 1f, shake, sway, turnTo, bump, speed; float turnNow, t, handT = -1f, needle = 1f; int handKind; Vector3 bob; public float flicker; public bool dance;
        static readonly Vector4[] lp = new Vector4[10], lc = new Vector4[10]; static readonly int LP = Shader.PropertyToID("_LP"), LC = Shader.PropertyToID("_LC"), Amb = Shader.PropertyToID("_Amb"), FogC = Shader.PropertyToID("_FogC"), FogR = Shader.PropertyToID("_FogR"), Grid = Shader.PropertyToID("_Grid"), Levels = Shader.PropertyToID("_Levels"), Clock = Shader.PropertyToID("_Clock");
        public static Vector3 Eye = new Vector3(0f, 1.60f, -1.86f); Person scare; float scareT; public float scareTime = 1f;
        Color fogC; float fogA, fogB;

        public static void Lamp(int i, Vector3 p, float range, Color c, float power) { lp[i] = new Vector4(p.x, p.y, p.z, 1f / range); lc[i] = new Vector4(c.r * power, c.g * power, c.b * power, 0f); }
        public static void Fog(Color c, float from, float to) { I.fogC = c; I.fogA = from; I.fogB = to; }

        void Awake()
        {
            I = this; eye = Cam("Eye", 0); mir = Cam("Mirror", -2); eye.tag = "MainCamera"; eye.cullingMask = ~((1 << Glass) | (1 << 5)); mir.cullingMask = ~((1 << Real) | (1 << 5) | (1 << 10)); eye.gameObject.AddComponent<AudioListener>(); cabin = new GameObject("Lift").transform; box = Kit.Spawn("Cabin", "C_cabin", null, cabin); lampGlass = box.Glow("LampGlass", 1f); box.Glow("Dial", 0.35f); box.Glow("Needle", 0.4f);
            gateL = Kit.Spawn("GateL", "C_cabin", null, cabin); gateR = Kit.Spawn("GateR", "C_cabin", null, cabin); hand = Kit.Spawn("Hand", "C_cabin", null, eye.transform); hand.Layer(10); hand.root.gameObject.SetActive(false); for (int i = 0; i < floors.Length; i++) { var f = new Floor(); f.root = new GameObject("Storey").transform; f.root.SetParent(transform, false); f.shaft = Kit.Spawn("Shaft", "C_cabin", null, f.root); f.l = Kit.Spawn("LeafL", "C_cabin", null, f.root); f.r = Kit.Spawn("LeafR", "C_cabin", null, f.root); f.name = Kit.Text(f.root, "", 3.2f, new Color(0.92f, 0.80f, 0.55f), new Vector3(0f, 2.61f, -0.035f), 0f); floors[i] = f; }
            me = Person.Guest("boy", transform); me.look = false; me.Layer(Glass); me.At(0.52f, -2.34f, 180f); mir.transform.position = new Vector3(0.0f, 1.95f, -0.40f); mir.transform.rotation = Quaternion.LookRotation(new Vector3(-0.05f, 1.03f, -2.5f) - mir.transform.position); mir.fieldOfView = 60f; mirrorPic = new RenderTexture(112, 112, 16, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "Mirror" }; mir.targetTexture = mirrorPic; Shader.SetGlobalVector(Amb, new Color(0.115f, 0.10f, 0.15f)); Shader.SetGlobalFloat(Levels, 31f); Size(480, 270, 62f); Place();
        }
        static Camera Cam(string n, int depth) { var g = new GameObject(n); DontDestroyOnLoad(g); var c = g.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.01f, 0.008f, 0.02f); c.nearClipPlane = 0.06f; c.farClipPlane = 48f; c.depth = depth; c.allowHDR = false; c.allowMSAA = false; var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; return c; }
        /// <summary>The size of the small picture and what fits into it.</summary>
        public void Size(int w, int h, float fov)
        {
            w = Mathf.Clamp(w, 64, 1024); h = Mathf.Clamp(h, 64, 1024); if (pic == null || pic.width != w || pic.height != h) { if (pic != null) { eye.targetTexture = null; pic.Release(); Destroy(pic); } pic = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point, name = "World" }; eye.targetTexture = pic; } eye.fieldOfView = fov; Shader.SetGlobalVector(Grid, new Vector4(w * 0.5f, h * 0.5f, 0f, 0f));
        }

        // ------------------------------------------------------------------ floors
        public void SetHall(Hall h) { if (hall != null) hall.Destroy(); hall = h; if (h != null) h.root.gameObject.SetActive(open > 0.001f); }
        void Place()
        {
            int low = Mathf.FloorToInt(at) - 1; for (int i = 0; i < floors.Length; i++) { var f = floors[i]; int n = low + i; if (f.index != n) { f.index = n; f.name.text = n < 0 || n > 14 ? "" : Floors.Name(n); } f.root.localPosition = new Vector3(0f, (n - at) * Storey, 0f); bool here = Mathf.Abs(n - at) < 0.02f; float o = here ? Smooth(Mathf.Clamp01(open)) : 0f; Slide(f.l, -o * 0.985f); Slide(f.r, o * 0.985f); }
            float q = Mathf.Lerp(1f, 0.17f, Smooth(gate)); foreach (var g in new[] { gateL, gateR }) { var p = g["Gate"]; if (p != null) p.localScale = new Vector3(q, 1f, 1f); } var nd = box["Needle"]; if (nd != null) { float a = 180f - (12f + 156f * needle / 13f); if (needle > 13.2f) a += Mathf.Sin(t * 40f) * 1.5f; nd.localRotation = Quaternion.Euler(0f, 0f, -a); }
        }
        static float Smooth(float x) { return x * x * (3f - 2f * x); }
        static void Slide(Kit k, float x) { var p = k["Leaf"]; if (p == null) return; k.root.localPosition = new Vector3(x * 0.92f, 0f, 0f); }
        public Vector3 Handle { get { return new Vector3(0.92f - 0.885f * Mathf.Lerp(1f, 0.17f, Smooth(gate)), 1.08f, -0.17f); } }

        // ------------------------------------------------------------------ what was bought
        Transform decor; readonly List<Material> bulbs = new List<Material>();
        public void Decor()
        {
            if (decor != null) Destroy(decor.gameObject); bulbs.Clear(); decor = new GameObject("Decor").transform; decor.SetParent(cabin, false); if (Save.Up("plant") > 0) { var k = Kit.Spawn("P_plant", "P_props", null, decor, -1.10f, 0f, -0.52f, 30f); k.root.localScale = Vector3.one * 0.62f; } if (Save.Up("gnome") > 0) { var k = Kit.Spawn("P_gnome", "P_props", null, decor, 1.12f, 0f, -0.46f, 24f); k.root.localScale = Vector3.one * 0.72f; } if (Save.Up("duck") > 0) { var k = Kit.Spawn("P_duck", "P_props", null, decor, -1.16f, 0.86f, -1.0f, -40f); k.root.localScale = Vector3.one * 0.42f; }
            if (Save.Up("lights") > 0) { var c = new[] { new Color(1f, 0.32f, 0.26f), new Color(1f, 0.82f, 0.24f), new Color(0.36f, 0.86f, 0.52f), new Color(0.36f, 0.62f, 1f) }; for (int i = 0; i < 15; i++) { float x = Mathf.Lerp(-1.24f, 1.24f, i / 14f), y = 2.16f - 0.10f * Mathf.Abs(Mathf.Sin(i / 14f * Mathf.PI * 3f)); if (Mathf.Abs(x) < 0.52f) y = 2.17f; var b = Prim.Box(decor, new Vector3(x, y, -0.24f), new Vector3(0.034f, 0.048f, 0.034f), c[i % 4], 1f); var m = new Material(b.GetComponent<MeshRenderer>().sharedMaterial); b.GetComponent<MeshRenderer>().sharedMaterial = m; bulbs.Add(m); } }
        }

        // ------------------------------------------------------------------ the hand
        /// <summary>The white glove: 0 presses a button at the side, 1 shuts the gate, 2 waves somebody in.</summary>
        public void Hand(int kind) { handT = 0f; handKind = kind; hand.root.gameObject.SetActive(true); }
        void HandTick(float dt)
        {
            if (handT < 0f) return; handT += dt; float len = handKind == 1 ? 0.55f : handKind == 2 ? 0.8f : 0.34f; float u = handT / len; if (u >= 1f) { handT = -1f; hand.root.gameObject.SetActive(false); return; } float e = Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI); bool tall = eye.aspect < 1f; var rest = tall ? new Vector3(0.28f, -0.80f, 0.52f) : new Vector3(0.75f, -0.62f, 0.55f); Vector3 to; Quaternion r;
            if (handKind == 1) { to = eye.transform.InverseTransformPoint(Handle + new Vector3(0.05f, -0.02f, -0.12f)); r = Quaternion.Euler(-14f, -24f, 0f); } else if (handKind == 2) { to = new Vector3(tall ? 0.16f : 0.34f, -0.30f, 0.86f); r = Quaternion.Euler(-34f + Mathf.Sin(handT * 17f) * 16f, -30f, -60f); } else { to = tall ? new Vector3(0.22f, -0.50f, 0.66f) : new Vector3(0.62f, -0.18f, 0.72f); r = tall ? Quaternion.Euler(30f, 10f, 0f) : Quaternion.Euler(-12f, 52f, 0f); }
            hand.root.localPosition = Vector3.Lerp(rest, to, handKind == 1 ? Mathf.Clamp01(e * 1.25f) : e); hand.root.localRotation = r;
        }

        // ------------------------------------------------------------------ fright
        /// <summary>A face right in front of the eyes.</summary>
        public void Scare(string id, bool beast, Person.F mood, float seconds) { EndScare(); scare = beast ? Person.Beast(id, transform) : Person.Guest(id, transform); scare.mood = mood; scare.Shadow(false); scare.Layer(10); scareT = 0f; scareTime = seconds; scare.look = false; scare.Say(seconds); scare.Glow(0.55f); Face(); }
        public void EndScare() { if (scare != null) { scare.Destroy(); scare = null; } }
        void Face() { float u = Mathf.Clamp01(scareT / scareTime); float z = Mathf.Lerp(0.85f, 0.36f, 1f - Mathf.Pow(1f - Mathf.Clamp01(u * 4f), 3f)); var e = scare.Eyes - scare.root.position; if (scare.monster) switch (scare.id) { case "trunk": z += 1.05f; e.y = 0.82f; break; case "grin": z += 0.62f; e.y = 0.72f; break; case "drip": z += 0.14f; e.y = 1.50f; break; case "waiter": z += 0.10f; break; case "lampo": z += 0.22f; e.y = 1.74f; break; case "coat": z += 0.12f; break; } var p = Eye + new Vector3(Mathf.Sin(scareT * 71f), Mathf.Sin(scareT * 83f), 0f) * 0.014f; scare.root.position = new Vector3(p.x, p.y - e.y - 0.02f, p.z + z); scare.root.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(scareT * 37f) * 4f); }
        public bool Scaring { get { return scare != null; } }

        // ------------------------------------------------------------------ every frame
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f); t += dt; Shader.SetGlobalFloat(Clock, Time.unscaledTime % 600f); if (hall != null) { bool on = open > 0.001f; if (hall.root.gameObject.activeSelf != on) hall.root.gameObject.SetActive(on); }
            HandTick(dt); needle = Mathf.MoveTowards(needle, at, dt * 14f); shake = Mathf.MoveTowards(shake, 0f, dt * 2.4f); bump = Mathf.MoveTowards(bump, 0f, dt * 2.2f); float s = shake + (hall != null && open > 0.1f ? hall.shake : 0f); if (scare != null) { scareT += dt; scare.Tick(dt, 0f); Face(); }
            turnNow = Mathf.Lerp(turnNow, turnTo, 1f - Mathf.Exp(-5f * dt)); float run = Mathf.Clamp01(Mathf.Abs(speed) / 2.4f); bob = new Vector3(Mathf.Sin(t * 0.83f) * 0.007f + run * Mathf.Sin(t * 37f) * 0.0022f, Mathf.Sin(t * 1.21f) * 0.008f + run * Mathf.Sin(t * 43f) * 0.0035f - Mathf.Sin(Mathf.Clamp01(bump) * Mathf.PI) * 0.035f, 0f) + new Vector3(Mathf.PerlinNoise(t * 22f, 0f) - 0.5f, Mathf.PerlinNoise(0f, t * 22f) - 0.5f, 0f) * s * 0.10f;
            var look = Look(); eye.transform.position = Eye + bob; eye.transform.rotation = Quaternion.Euler(-1.2f + Tilt - look.y * 1.6f + s * (Mathf.PerlinNoise(t * 19f, 5f) - 0.5f) * 3f, turnNow + look.x * 2.4f, sway + s * (Mathf.PerlinNoise(7f, t * 17f) - 0.5f) * 3f);
            for (int i = 0; i < bulbs.Count; i++) bulbs[i].SetFloat("_Glow", Mathf.Repeat(t * 0.8f + i * 0.25f, 1f) < 0.55f ? 1f : 0.25f); me.Tick(dt, 0f); if (reflection != null) reflection.Tick(dt, 0f); if (reflection2 != null) reflection2.Tick(dt, 0f); Place(); Lights(dt);
        }
        static Vector2 Look() { if (Portal.Touch || HUD.Film) return Vector2.zero; var m = UnityEngine.InputSystem.Mouse.current; if (m == null || Screen.width < 1) return Vector2.zero; var p = m.position.ReadValue(); return new Vector2(Mathf.Clamp(p.x / Screen.width * 2f - 1f, -1f, 1f), Mathf.Clamp(p.y / Screen.height * 2f - 1f, -1f, 1f)); }
        void Lights(float dt)
        {
            flicker = Mathf.MoveTowards(flicker, 0f, dt); float f = flicker > 0f ? (Mathf.PerlinNoise(t * 26f, 2f) > 0.46f ? 1f : 0.12f) : 1f; float c = cabinLight * f * (0.97f + Mathf.Sin(t * 47f) * 0.015f); for (int i = 1; i < 10; i++) lc[i] = Vector4.zero; Lamp(0, new Vector3(0f, 2.42f, -1.45f), 5.4f, new Color(1f, 0.83f, 0.58f), 1.28f * c); if (lampGlass != null) { lampGlass.SetFloat("_Glow", Mathf.Clamp01(c)); lampGlass.SetColor("_Tint", Color.white * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(c))); }
            if (hall != null && open > 0.001f) hall.Light(Mathf.Clamp01(open * 1.5f)); else { fogC = new Color(0.02f, 0.015f, 0.04f); fogA = 4f; fogB = 22f; } foreach (var fl in floors) fl.name.color = new Color(0.92f, 0.80f, 0.55f) * (0.25f + 0.75f * Mathf.Clamp01(c)) + new Color(0f, 0f, 0f, 1f);
            eye.backgroundColor = new Color(fogC.r, fogC.g, fogC.b, 1f); Shader.SetGlobalVectorArray(LP, lp); Shader.SetGlobalVectorArray(LC, lc); Shader.SetGlobalVector(FogC, fogC); Shader.SetGlobalVector(FogR, new Vector4(fogA, 1f / Mathf.Max(0.1f, fogB - fogA), 0f, 0f));
        }
        void OnDestroy() { if (I == this) I = null; }
    }
}
