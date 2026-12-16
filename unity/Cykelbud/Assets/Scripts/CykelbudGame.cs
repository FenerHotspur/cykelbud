using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Cykelbud
{
    /// <summary>
    /// Oyunu kendi kendine kurar: Unity'de boş bir sahnede Play'e basmak yeterli.
    /// 1-4 oyuncu Xbox/PS kolu ya da klavyeyle katılır.
    /// </summary>
    public class CykelbudGame : MonoBehaviour
    {
        public static CykelbudGame Instance { get; private set; }
        public City City { get; private set; }
        public bool Paused { get; private set; }

        const int MaxPlayers = 4;
        const float CamPitch = 56f, CamFov = 32f, CamMinDist = 24f, CamMaxDist = 75f;

        static readonly Color32[] Shirts =
        {
            new Color32(255, 140, 40, 255),  // turuncu
            new Color32(60, 200, 230, 255),  // camgöbeği
            new Color32(240, 80, 150, 255),  // pembe
            new Color32(250, 220, 60, 255),  // sarı
        };
        static readonly Color32[] Bags =
        {
            new Color32(40, 130, 70, 255),
            new Color32(200, 50, 50, 255),
            new Color32(60, 70, 160, 255),
            new Color32(90, 60, 40, 255),
        };
        static Vector3 SpawnPoint(int i, City city)
        {
            float x = (i % 2 == 0 ? 4.4f : 5.2f) * City.S;
            float z = City.MainStreetZ + (i < 2 ? -1f : 1f) * city.BikeLaneOffset;
            return new Vector3(x, 0.08f, z);
        }

        readonly List<Bike> bikes = new List<Bike>();
        Camera cam;
        AudioSource audioSource;
        AudioClip[] bellClips;
        Controls pausedBy;
        GUIStyle big, mid, small;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Instance != null) return;
            var go = new GameObject("Cykelbud");
            go.AddComponent<CykelbudGame>();
        }

        void Awake()
        {
            Instance = this;
            QualitySettings.vSyncCount = 1;
            Screen.fullScreenMode = FullScreenMode.FullScreenWindow;

            // Sahnedeki eski kamera ve ışıkları kapat, kendimizinkini kur
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            cam = new GameObject("Camera").AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = CamFov;
            cam.nearClipPlane = 1f;
            cam.farClipPlane = 400f;
            cam.backgroundColor = new Color32(58, 56, 72, 255);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.allowMSAA = true;
            cam.gameObject.AddComponent<AudioListener>();

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(48f, -38f, 0f);
            sun.color = new Color(1f, 0.96f, 0.88f);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.55f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.52f, 0.52f, 0.64f);
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowDistance = 110f;

            audioSource = gameObject.AddComponent<AudioSource>();
            bellClips = new AudioClip[MaxPlayers];
            for (int i = 0; i < MaxPlayers; i++) bellClips[i] = MakeBell(2100f + i * 180f);

            City = City.Build(transform);
            camCenter = new Vector3(4.8f * City.S, 0f, City.MainStreetZ);
            camDist = 30f;
            PlaceCamera();
        }

        void Update()
        {
            HandleJoins();
            HandlePauseAndLanguage();
        }

        // ---------- Katılma ----------
        bool IsJoined(object device)
        {
            foreach (var b in bikes) if (b.Controls.Device == device) return true;
            return false;
        }

        void HandleJoins()
        {
            if (Paused || bikes.Count >= MaxPlayers) return;
#if ENABLE_INPUT_SYSTEM
            foreach (var pad in Gamepad.all)
                if (!IsJoined(pad) && PadControls.WantsToJoin(pad)) { Join(new PadControls(pad)); return; }
            if (Keyboard.current != null && !IsJoined(Keyboard.current) && KeyControls.WantsToJoin())
                Join(new KeyControls());
#else
            if (!IsJoined("keyboard") && KeyControls.WantsToJoin()) Join(new KeyControls());
#endif
        }

        void Join(Controls controls)
        {
            int i = bikes.Count;
            var bike = new GameObject("Courier " + (i + 1)).AddComponent<Bike>();
            bike.Init(i, controls, Shirts[i], Bags[i], SpawnPoint(i, City), City);
            bikes.Add(bike);
            PlayBell(i);
        }

        // ---------- Duraklatma, dil, çıkış ----------
        void HandlePauseAndLanguage()
        {
            if (Paused)
            {
                if (pausedBy.ConfirmPressed || pausedBy.PausePressed && pausedBy.Style != PadStyle.Keyboard) SetPaused(false, null);
                else if (pausedBy.BackPressed && pausedBy.Style != PadStyle.Keyboard || KeyQuitWhilePaused()) Quit();
                if (pausedBy != null && pausedBy.LangPressed) Lang.Next();
                return;
            }

            foreach (var b in bikes)
            {
                if (b.Controls.PausePressed) { SetPaused(true, b.Controls); return; }
                if (b.Controls.LangPressed) Lang.Next();
            }

            if (bikes.Count == 0)
            {
#if ENABLE_INPUT_SYSTEM
                var k = Keyboard.current;
                if (k != null && k.escapeKey.wasPressedThisFrame) Quit();
                if (k != null && k.tabKey.wasPressedThisFrame) Lang.Next();
                foreach (var pad in Gamepad.all) if (pad.selectButton.wasPressedThisFrame) Lang.Next();
#else
                if (Input.GetKeyDown(KeyCode.Escape)) Quit();
                if (Input.GetKeyDown(KeyCode.Tab)) Lang.Next();
#endif
            }
        }

        // Klavyede: duraklatınca Esc = çıkış, Enter = devam
        bool KeyQuitWhilePaused() => pausedBy != null && pausedBy.Style == PadStyle.Keyboard && pausedBy.PausePressed;

        void SetPaused(bool value, Controls by)
        {
            Paused = value;
            pausedBy = by;
            Time.timeScale = value ? 0f : 1f;
        }

        void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- Kamera: herkesi tek ekranda tutar ----------
        Vector3 camCenter;
        float camDist;

        void LateUpdate()
        {
            if (bikes.Count > 0)
            {
                Vector3 min = bikes[0].transform.position, max = min;
                foreach (var b in bikes)
                {
                    min = Vector3.Min(min, b.transform.position);
                    max = Vector3.Max(max, b.transform.position);
                }
                Vector3 center = (min + max) / 2f;
                center.y = 0f;
                center.x = Mathf.Clamp(center.x, 6f, City.W * City.S - 6f);
                center.z = Mathf.Clamp(center.z, 4f, City.H * City.S - 4f);

                float tanV = Mathf.Tan(CamFov * 0.5f * Mathf.Deg2Rad);
                float tanH = tanV * cam.aspect;
                float needX = ((max.x - min.x) / 2f + 7f) / tanH;
                float needZ = ((max.z - min.z) / 2f + 5f) / tanV;
                float dist = Mathf.Clamp(Mathf.Max(needX, needZ), CamMinDist, CamMaxDist);

                float dt = Time.unscaledDeltaTime;
                camCenter = Vector3.Lerp(camCenter, center, 1f - Mathf.Exp(-6f * dt));
                camDist = Mathf.Lerp(camDist, dist, 1f - Mathf.Exp(-4f * dt));
            }
            PlaceCamera();
        }

        void PlaceCamera()
        {
            var rot = Quaternion.Euler(CamPitch, 0f, 0f);
            cam.transform.rotation = rot;
            cam.transform.position = camCenter - rot * Vector3.forward * camDist;
        }

        // ---------- Ses: zil ----------
        public void PlayBell(int index) => audioSource.PlayOneShot(bellClips[index % bellClips.Length], 0.6f);

        static AudioClip MakeBell(float freq)
        {
            const int rate = 44100;
            int n = (int)(rate * 0.7f);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                // iki vuruş: "di-ding"
                float hit2 = t > 0.12f ? Mathf.Exp(-(t - 0.12f) * 7f) * Mathf.Sin(2 * Mathf.PI * freq * 1.19f * (t - 0.12f)) : 0f;
                float hit1 = Mathf.Exp(-t * 9f) * Mathf.Sin(2 * Mathf.PI * freq * t);
                float overtone = Mathf.Exp(-t * 14f) * Mathf.Sin(2 * Mathf.PI * freq * 2.76f * t) * 0.3f;
                data[i] = (hit1 * 0.6f + hit2 * 0.5f + overtone) * 0.5f;
            }
            var clip = AudioClip.Create("bell", n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        // ---------- Ekran yazıları (1920x1080'e göre çizilir) ----------
        void MakeStyles()
        {
            if (big != null) return;
            big = new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            mid = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter };
        }

        void Shadowed(Rect r, string text, GUIStyle style, Color color)
        {
            var old = style.normal.textColor;
            style.normal.textColor = new Color(0, 0, 0, 0.75f);
            GUI.Label(new Rect(r.x + 3, r.y + 3, r.width, r.height), text, style);
            style.normal.textColor = color;
            GUI.Label(r, text, style);
            style.normal.textColor = old;
        }

        void OnGUI()
        {
            MakeStyles();
            float scale = Screen.height / 1080f;
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1));
            float W = Screen.width / scale;

            // Başlık
            Shadowed(new Rect(0, 20, W, 80), "CYKELBUD", big, new Color32(255, 230, 120, 255));
            Shadowed(new Rect(0, 90, W, 40), Lang.T("subtitle"), small, Color.white);

            // Zil yazısı
            foreach (var b in bikes)
            {
                if (b.DingTimer <= 0f) continue;
                Vector3 sp = cam.WorldToScreenPoint(b.transform.position + Vector3.up * 2.2f);
                var r = new Rect(sp.x / scale - 100, (Screen.height - sp.y) / scale - 30, 200, 50);
                Shadowed(r, "DING!", mid, b.Color);
            }

            // Oyuncu kutuları
            float boxW = 420, gap = 20, total = MaxPlayers * boxW + (MaxPlayers - 1) * gap;
            float x0 = (W - total) / 2f, y0 = 1080 - 140;
            for (int i = 0; i < MaxPlayers; i++)
            {
                var r = new Rect(x0 + i * (boxW + gap), y0, boxW, 110);
                GUI.color = new Color(0, 0, 0, 0.55f);
                GUI.DrawTexture(r, Texture2D.whiteTexture);
                GUI.color = Color.white;
                if (i < bikes.Count)
                {
                    var b = bikes[i];
                    Shadowed(new Rect(r.x, r.y + 8, r.width, 40), Lang.T("player", i + 1), mid, b.Color);
                    string surf = Lang.T("surface_" + SurfaceKey(b.CurrentSurface));
                    Shadowed(new Rect(r.x, r.y + 52, r.width, 30), $"{b.Speed * 2.7f:0} km/t · {surf}", small, Color.white);
                }
                else
                {
                    string hint = Lang.T("join", "A / Cross / Enter");
                    Shadowed(new Rect(r.x, r.y + 30, r.width, 50), hint, small, new Color(1, 1, 1, 0.7f));
                }
            }

            // Kontrol ipucu
            var hintCtl = bikes.Count > 0 ? bikes[0].Controls : null;
            string controls = hintCtl != null
                ? Lang.T("controls", hintCtl.Glyph("sprint"), hintCtl.Glyph("brake"), hintCtl.Glyph("bell")) + "   ·   " + Lang.T("lang", hintCtl.Glyph("lang"))
                : Lang.T("lang", "VIEW / Tab") + "   ·   " + Lang.T("quitHint");
            Shadowed(new Rect(0, y0 - 46, W, 36), controls, small, new Color(1, 1, 1, 0.85f));

            // Duraklatma ekranı
            if (Paused && pausedBy != null)
            {
                GUI.color = new Color(0, 0, 0, 0.6f);
                GUI.DrawTexture(new Rect(0, 0, W, 1080), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Shadowed(new Rect(0, 380, W, 90), Lang.T("paused"), big, Color.white);
                string resumeKey = pausedBy.Style == PadStyle.Keyboard ? "Enter" : pausedBy.Glyph("confirm");
                string quitKey = pausedBy.Style == PadStyle.Keyboard ? "Esc" : pausedBy.Glyph("back");
                Shadowed(new Rect(0, 500, W, 50), Lang.T("resume", resumeKey), mid, Color.white);
                Shadowed(new Rect(0, 560, W, 50), Lang.T("quit", quitKey), mid, Color.white);
                Shadowed(new Rect(0, 640, W, 40), Lang.Names[Lang.Current] + "  (" + Lang.T("lang", pausedBy.Glyph("lang")) + ")", small, Color.white);
            }
        }

        static string SurfaceKey(Surface s)
        {
            switch (s)
            {
                case Surface.BikeLane: return "bikelane";
                case Surface.Road: return "road";
                case Surface.Sidewalk: return "sidewalk";
                default: return "grass";
            }
        }
    }
}
