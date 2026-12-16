using UnityEngine;

namespace Cykelbud
{
    /// <summary>Kurye bisikleti (3D): sol çubuğun gösterdiği yöne döner, zemine göre hızlanır.</summary>
    public class Bike : MonoBehaviour
    {
        public int Index { get; private set; }
        public Controls Controls { get; private set; }
        public Color32 Color { get; private set; }
        public float Speed => speed;
        public float DingTimer { get; private set; }
        public Surface CurrentSurface { get; private set; }

        Rigidbody rb;
        Transform visual;
        float heading;      // derece, 0 = +x (sağ), 90 = +z (yukarı)
        float speed;
        float lean;

        public void Init(int index, Controls controls, Color32 shirt, Color32 bag, Vector3 position, City city)
        {
            Index = index;
            Controls = controls;
            Color = shirt;
            transform.position = position;

            rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
            var col = gameObject.AddComponent<SphereCollider>();
            col.radius = 0.4f;
            col.center = new Vector3(0f, 0.4f, 0f);

            visual = new GameObject("Visual").transform;
            visual.SetParent(transform, false);
            BuildBike(city);
            BuildRider(city, shirt, bag);
        }

        // ---------- Görünüş ----------
        void BuildBike(City city)
        {
            var prefab = Resources.Load<GameObject>("Bike/bike");
            if (prefab == null)
            {
                // Yedek: model yoksa basit kutu bisiklet
                Part(city, PrimitiveType.Cube, new Vector3(0, 0.35f, 0), new Vector3(0.08f, 0.3f, 1.1f), Vector3.zero, new Color32(240, 200, 40, 255));
                return;
            }

            var inst = Instantiate(prefab, visual, false);
            inst.name = "BikeModel";

            // Pakette 3 bisiklet var; dağ bisikletini bırak
            bool hasMountain = false;
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            foreach (var r in renderers) if (r.name.Contains("Mountain")) hasMountain = true;
            if (hasMountain)
                foreach (var r in renderers) if (!r.name.Contains("Mountain")) r.gameObject.SetActive(false);

            var tex = Resources.Load<Texture2D>("Bike/bike_basecolor");
            if (tex != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                    foreach (var m in r.materials)
                    {
                        m.mainTexture = tex;
                        m.color = UnityEngine.Color.white;
                        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.2f);
                    }

            // Boyut, yön ve konumu normalize et: uzun eksen ileri (+z), tekerler yerde
            var b = City.BoundsOf(inst);
            float len = Mathf.Max(b.size.x, b.size.z);
            if (len > 0.0001f) inst.transform.localScale *= 1.15f / len;
            if (b.size.x > b.size.z) inst.transform.Rotate(0f, 90f, 0f, Space.World);
            b = City.BoundsOf(inst);
            inst.transform.position += visual.position - new Vector3(b.center.x, b.min.y, b.center.z);
        }

        void BuildRider(City city, Color32 shirt, Color32 bag)
        {
            var skin = new Color32(236, 190, 150, 255);
            var dark = new Color32(40, 44, 60, 255);
            var white = new Color32(245, 245, 245, 255);
            Part(city, PrimitiveType.Capsule, new Vector3(0, 0.98f, -0.06f), new Vector3(0.3f, 0.27f, 0.26f), new Vector3(32, 0, 0), shirt);       // gövde
            Part(city, PrimitiveType.Sphere, new Vector3(0, 1.33f, 0.16f), new Vector3(0.23f, 0.23f, 0.23f), Vector3.zero, skin);                // baş
            Part(city, PrimitiveType.Sphere, new Vector3(0, 1.39f, 0.15f), new Vector3(0.27f, 0.18f, 0.3f), new Vector3(10, 0, 0), white);        // kask
            Part(city, PrimitiveType.Cube, new Vector3(0, 1.08f, -0.3f), new Vector3(0.4f, 0.4f, 0.28f), new Vector3(32, 0, 0), bag);             // kurye çantası
            foreach (float s in new[] { -1f, 1f })
            {
                Part(city, PrimitiveType.Capsule, new Vector3(0.16f * s, 1.02f, 0.22f), new Vector3(0.09f, 0.2f, 0.09f), new Vector3(68, 0, 0), shirt); // kol
                Part(city, PrimitiveType.Capsule, new Vector3(0.1f * s, 0.58f, 0.02f), new Vector3(0.12f, 0.24f, 0.12f), new Vector3(-8, 0, 0), dark);   // bacak
            }
        }

        void Part(City city, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(visual, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = city.Mat(color);
        }

        // ---------- Sürüş ----------
        static float MaxSpeed(Surface s)
        {
            switch (s)
            {
                case Surface.BikeLane: return 9f;
                case Surface.Road: return 7.5f;
                case Surface.Sidewalk: return 4.5f;
                default: return 3.5f;
            }
        }

        void FixedUpdate()
        {
            var game = CykelbudGame.Instance;
            if (game == null || game.Paused) { rb.linearVelocity = Vector3.zero; return; }

            CurrentSurface = game.City.SurfaceAt(rb.position);
            Vector2 move = Controls.Move;
            float amount = Mathf.Clamp01(move.magnitude);
            bool steering = amount > 0.2f;

            float target = steering ? MaxSpeed(CurrentSurface) * amount * (Controls.Sprint ? 1.35f : 1f) : 0f;
            bool braking = Controls.Brake;
            if (braking) target = 0f;
            float accel = target > speed ? 6.5f : (braking ? 18f : 6f);
            speed = Mathf.MoveTowards(speed, target, accel * Time.fixedDeltaTime);

            float turn = 0f;
            if (steering)
            {
                float desired = Mathf.Atan2(move.y, move.x) * Mathf.Rad2Deg;
                float turnRate = Mathf.Lerp(600f, 260f, speed / 12f);
                float before = heading;
                heading = Mathf.MoveTowardsAngle(heading, desired, turnRate * Time.fixedDeltaTime);
                turn = Mathf.DeltaAngle(before, heading) / Time.fixedDeltaTime;
            }
            // dönüşe yatma
            float targetLean = Mathf.Clamp(turn / 260f, -1f, 1f) * 22f * Mathf.Clamp01(speed / 6f);
            lean = Mathf.Lerp(lean, targetLean, 10f * Time.fixedDeltaTime);

            float a = heading * Mathf.Deg2Rad;
            rb.linearVelocity = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * speed;
        }

        void Update()
        {
            float a = heading * Mathf.Deg2Rad;
            var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            visual.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0f, 0f, lean);

            if (DingTimer > 0f) DingTimer -= Time.unscaledDeltaTime;

            var game = CykelbudGame.Instance;
            if (game != null && !game.Paused && Controls.BellPressed)
            {
                DingTimer = 0.8f;
                game.PlayBell(Index);
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            // Duvara ya da başka kuryeye çarpınca hız düşer
            speed *= 0.35f;
        }
    }
}
