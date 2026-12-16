using System.Collections.Generic;
using UnityEngine;

namespace Cykelbud
{
    public enum Surface { Road, BikeLane, Sidewalk, Grass }

    /// <summary>
    /// Low-poly 3D şehir: Kenney City Kit (Roads + Suburban) modellerinden kurulur.
    /// Yol parçaları komşularına göre otomatik seçilir ve döndürülür.
    /// </summary>
    public class City : MonoBehaviour
    {
        public const int W = 16, H = 10;
        public const float S = 4f;          // bir hücrenin kenarı
        public const int MainRow = 3;       // ana cadde (bisiklet yollu)
        const float BikeLaneWidth = 0.55f;
        const int N = 1, E = 2, So = 4, We = 8;

        bool[,] road;
        int[,] mask;
        float roadHalf = 0.4f * S;
        float curbTop = 0.08f;
        float kRoad = S, kSub = S;
        Material baseMat;
        Texture2D roadTex, subTex;
        readonly Dictionary<int, KeyValuePair<string, float>> tileChoice = new Dictionary<int, KeyValuePair<string, float>>();

        public static Vector3 CellCenter(int x, int y) => new Vector3((x + 0.5f) * S, 0f, (y + 0.5f) * S);
        public static float MainStreetZ => (MainRow + 0.5f) * S;
        public float BikeLaneOffset => roadHalf - BikeLaneWidth / 2f;

        public static City Build(Transform parent)
        {
            var go = new GameObject("City");
            go.transform.SetParent(parent, false);
            var city = go.AddComponent<City>();
            city.Generate();
            city.Construct();
            return city;
        }

        // ---------- Yerleşim ----------
        void Generate()
        {
            road = new bool[W, H];
            mask = new int[W, H];
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                    road[x, y] = x % 3 == 0 || y % 3 == 0;

            // Çeşitlilik: bazı ara sokakları kaldır (park ve büyük ada)
            road[9, 4] = road[9, 5] = false;
            road[3, 1] = road[3, 2] = false;
            road[12, 7] = road[12, 8] = false;

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!road[x, y]) continue;
                    int m = 0;
                    if (IsRoad(x, y + 1)) m |= N;
                    if (IsRoad(x + 1, y)) m |= E;
                    if (IsRoad(x, y - 1)) m |= So;
                    if (IsRoad(x - 1, y)) m |= We;
                    mask[x, y] = m;
                }
        }

        bool IsRoad(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && road[x, y];
        static bool IsPark(int x, int y) => x >= 7 && x <= 11 && y >= 4 && y <= 5;

        public Surface SurfaceAt(Vector3 p)
        {
            int x = Mathf.FloorToInt(p.x / S), y = Mathf.FloorToInt(p.z / S);
            if (x < 0 || y < 0 || x >= W || y >= H || !road[x, y]) return Surface.Grass;

            var c = CellCenter(x, y);
            float lx = p.x - c.x, lz = p.z - c.z;
            float ax = Mathf.Abs(lx), az = Mathf.Abs(lz);
            int m = mask[x, y];
            bool inRoad = (ax <= roadHalf && az <= roadHalf)
                || ((m & N) != 0 && ax <= roadHalf && lz > 0)
                || ((m & So) != 0 && ax <= roadHalf && lz < 0)
                || ((m & E) != 0 && az <= roadHalf && lx > 0)
                || ((m & We) != 0 && az <= roadHalf && lx < 0);
            if (!inRoad) return Surface.Sidewalk;
            if (y == MainRow && az > roadHalf - BikeLaneWidth && az <= roadHalf) return Surface.BikeLane;
            return Surface.Road;
        }

        // ---------- Kurulum ----------
        void Construct()
        {
            var prim = GameObject.CreatePrimitive(PrimitiveType.Cube);
            baseMat = prim.GetComponent<Renderer>().sharedMaterial;
            prim.SetActive(false);
            Destroy(prim);

            roadTex = Resources.Load<Texture2D>("Kenney/Roads/Textures/colormap");
            subTex = Resources.Load<Texture2D>("Kenney/Suburban/Textures/colormap");

            MeasureScales();

            // Harita dışı zemin
            Box(new Vector3(W * S / 2f, -0.3f, H * S / 2f), new Vector3(W * S + 200f, 0.5f, H * S + 200f), new Color32(58, 56, 72, 255), false, false);

            BuildRoads();
            BuildLots();
            BuildBikeLanes();
            BuildStreetLights();
            BuildWalls();
        }

        void MeasureScales()
        {
            var r = Spawn("Kenney/Roads/road-straight", Vector3.zero, 0f, 1f, roadTex);
            if (r != null)
            {
                var b = BoundsOf(r);
                float size = Mathf.Max(b.size.x, b.size.z);
                if (size > 0.0001f) kRoad = S / size;
                Discard(r);
            }
            var h = Spawn("Kenney/Suburban/building-type-a", Vector3.zero, 0f, 1f, subTex);
            if (h != null)
            {
                var b = BoundsOf(h);
                float size = Mathf.Max(b.size.x, b.size.z);
                if (size > 0.0001f) kSub = S * 1.3f / size;
                Discard(h);
            }

            // Yol yarı genişliği ve kaldırım yüksekliğini modelden ölç
            var t = Spawn("Kenney/Roads/road-straight", Vector3.zero, 0f, kRoad, roadTex);
            if (t != null)
            {
                var tris = WorldTriangles(t);
                float top = TopY(tris);
                if (top > 0.001f) curbTop = top;
                // yolun uzandığı ekseni bul, diğer eksende kaldırımın başladığı yeri ara
                bool openX = IsOpen(tris, top, 0.46f * S, 0f);
                for (float d = 0.2f * S; d < 0.5f * S; d += 0.02f * S)
                {
                    float? hh = openX ? HeightAt(tris, 0f, d) : HeightAt(tris, d, 0f);
                    if (hh.HasValue && hh.Value > 0.75f * top) { roadHalf = d - 0.01f * S; break; }
                }
                Discard(t);
            }
        }

        void BuildRoads()
        {
            var parent = new GameObject("Roads").transform;
            parent.SetParent(transform, false);
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (!road[x, y]) continue;
                    var choice = ChooseTile(mask[x, y]);
                    var go = Spawn(choice.Key, CellCenter(x, y), choice.Value, kRoad, roadTex);
                    if (go == null)
                        go = Box(CellCenter(x, y) + Vector3.up * 0.02f, new Vector3(S, 0.04f, S), new Color32(90, 92, 104, 255), false, false);
                    go.transform.SetParent(parent, true);
                }
        }

        KeyValuePair<string, float> ChooseTile(int m)
        {
            if (tileChoice.TryGetValue(m, out var cached)) return cached;

            int count = ((m & N) != 0 ? 1 : 0) + ((m & E) != 0 ? 1 : 0) + ((m & So) != 0 ? 1 : 0) + ((m & We) != 0 ? 1 : 0);
            string model;
            switch (count)
            {
                case 4: model = "road-crossroad"; break;
                case 3: model = "road-intersection"; break;
                case 2: model = (m == (N | So) || m == (E | We)) ? "road-straight" : "road-bend-sidewalk"; break;
                case 1: model = "road-end"; break;
                default: model = "road-crossroad"; break;
            }
            string path = "Kenney/Roads/" + model;

            float yaw = 0f;
            bool found = false;
            var probe = Spawn(path, Vector3.zero, 0f, kRoad, roadTex);
            if (probe != null)
            {
                for (int r = 0; r < 4 && !found; r++)
                {
                    probe.transform.rotation = Quaternion.Euler(0f, 90f * r, 0f);
                    var tris = WorldTriangles(probe);
                    float top = TopY(tris);
                    int got = 0;
                    if (IsOpen(tris, top, 0f, 0.46f * S)) got |= N;
                    if (IsOpen(tris, top, 0.46f * S, 0f)) got |= E;
                    if (IsOpen(tris, top, 0f, -0.46f * S)) got |= So;
                    if (IsOpen(tris, top, -0.46f * S, 0f)) got |= We;
                    if (got == m) { yaw = 90f * r; found = true; }
                }
                Discard(probe);
            }
            if (!found) Debug.LogWarning($"[Cykelbud] Yol parçası yönü bulunamadı: {model} mask={m}");

            var result = new KeyValuePair<string, float>(path, yaw);
            tileChoice[m] = result;
            return result;
        }

        void BuildLots()
        {
            var parent = new GameObject("Lots").transform;
            parent.SetParent(transform, false);
            var lawn = new Color32(104, 190, 120, 255);
            var park = new Color32(120, 205, 110, 255);
            string types = "abcdefghij";

            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (road[x, y]) continue;
                    bool isPark = IsPark(x, y);
                    var slab = Box(CellCenter(x, y) + Vector3.up * curbTop / 2f, new Vector3(S, curbTop, S), isPark ? park : lawn, false, false);
                    slab.transform.SetParent(parent, true);

                    if (isPark)
                    {
                        int trees = 1 + (int)(Hash(x, y, 5) % 3);
                        for (int i = 0; i < trees; i++)
                        {
                            float ox = (Rand(x, y, 10 + i) - 0.5f) * S * 0.8f, oz = (Rand(x, y, 20 + i) - 0.5f) * S * 0.8f;
                            Tree(CellCenter(x, y) + new Vector3(ox, curbTop, oz), Rand(x, y, 30 + i) > 0.4f, parent);
                        }
                        continue;
                    }

                    // 2x2 hücrelik adaya bir ev
                    if (x % 3 == 1 && y % 3 == 1 && Free(x + 1, y) && Free(x, y + 1) && Free(x + 1, y + 1))
                    {
                        char t = types[(int)(Hash(x, y, 1) % (uint)types.Length)];
                        var pos = new Vector3((x + 1) * S, curbTop, (y + 1) * S);
                        var house = Spawn("Kenney/Suburban/building-type-" + t, pos, 90f * (Hash(x, y, 2) % 4), kSub, subTex);
                        if (house != null)
                        {
                            house.transform.SetParent(parent, true);
                            var b = BoundsOf(house);
                            var col = new GameObject("HouseCollider");
                            col.transform.SetParent(parent, false);
                            col.transform.position = b.center;
                            col.AddComponent<BoxCollider>().size = new Vector3(b.size.x * 0.94f, b.size.y, b.size.z * 0.94f);

                            // bahçeye iki ağaç
                            Tree(pos + new Vector3(-S * 0.8f, 0, -S * 0.8f), true, parent);
                            Tree(pos + new Vector3(S * 0.8f, 0, S * 0.8f), Rand(x, y, 3) > 0.5f, parent);
                        }
                    }
                    else if (x % 3 == 0 || y % 3 == 0)
                    {
                        // kaldırılmış sokak: adayı birleştiren yeşil şerit
                        Tree(CellCenter(x, y) + new Vector3(0, curbTop, 0), Rand(x, y, 4) > 0.5f, parent);
                    }
                }
        }

        bool Free(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && !road[x, y] && !IsPark(x, y);

        void Tree(Vector3 pos, bool large, Transform parent)
        {
            var tree = Spawn(large ? "Kenney/Suburban/tree-large" : "Kenney/Suburban/tree-small", pos, 0f, kSub, subTex);
            if (tree == null) return;
            tree.transform.SetParent(parent, true);
            var col = tree.AddComponent<CapsuleCollider>();
            col.radius = 0.3f / kSub;
            col.height = 3f / kSub;
            col.center = new Vector3(0, 1.5f / kSub, 0);
        }

        void BuildBikeLanes()
        {
            var parent = new GameObject("BikeLanes").transform;
            parent.SetParent(transform, false);
            float roadY = curbTop / 2f;
            float inset = S / 2f - roadHalf;
            float len = W * S - inset * 2f;
            float cx = W * S / 2f;
            var blue = new Color32(64, 132, 214, 255);
            var white = new Color32(240, 240, 240, 255);
            foreach (float sign in new[] { -1f, 1f })
            {
                float z = MainStreetZ + sign * BikeLaneOffset;
                Box(new Vector3(cx, roadY + 0.008f, z), new Vector3(len, 0.012f, BikeLaneWidth), blue, false, false).transform.SetParent(parent, true);
                float lineZ = MainStreetZ + sign * (roadHalf - BikeLaneWidth);
                Box(new Vector3(cx, roadY + 0.012f, lineZ), new Vector3(len, 0.012f, 0.06f), white, false, false).transform.SetParent(parent, true);
            }
        }

        void BuildStreetLights()
        {
            var parent = new GameObject("Lights").transform;
            parent.SetParent(transform, false);
            for (int x = 1; x < W - 1; x++)
            {
                if (mask[x, MainRow] != (E | We)) continue;
                bool up = x % 2 == 0;
                var pos = CellCenter(x, MainRow) + new Vector3(0, curbTop, (up ? 1 : -1) * (S / 2f - 0.2f));
                var lamp = Spawn("Kenney/Roads/light-square", pos, up ? 0f : 180f, kRoad, roadTex);
                if (lamp != null) lamp.transform.SetParent(parent, true);
            }
        }

        void BuildWalls()
        {
            float w = W * S, h = H * S;
            Wall(new Vector3(w / 2f, 1f, -0.5f), new Vector3(w + 2f, 2f, 1f));
            Wall(new Vector3(w / 2f, 1f, h + 0.5f), new Vector3(w + 2f, 2f, 1f));
            Wall(new Vector3(-0.5f, 1f, h / 2f), new Vector3(1f, 2f, h + 2f));
            Wall(new Vector3(w + 0.5f, 1f, h / 2f), new Vector3(1f, 2f, h + 2f));
        }

        void Wall(Vector3 center, Vector3 size)
        {
            var go = new GameObject("Wall");
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        // ---------- Yardımcılar ----------
        public Material Mat(Color color)
        {
            var m = new Material(baseMat) { color = color };
            if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0f);
            return m;
        }

        public GameObject Box(Vector3 center, Vector3 size, Color color, bool collider, bool castShadow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.transform.SetParent(transform, false);
            go.transform.position = center;
            go.transform.localScale = size;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = Mat(color);
            r.shadowCastingMode = castShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            if (!collider) Destroy(go.GetComponent<Collider>());
            return go;
        }

        /// <summary>Resources'tan bir modeli sarmalayıcı nesne içinde oluşturur.</summary>
        public static GameObject Spawn(string resourcePath, Vector3 position, float yaw, float scale, Texture2D fallbackTexture)
        {
            var prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) { Debug.LogWarning("[Cykelbud] Model bulunamadı: " + resourcePath); return null; }
            var wrapper = new GameObject(prefab.name);
            var inst = Instantiate(prefab, wrapper.transform, false);
            inst.name = prefab.name;
            wrapper.transform.position = position;
            wrapper.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            wrapper.transform.localScale = Vector3.one * scale;
            if (fallbackTexture != null)
                foreach (var r in inst.GetComponentsInChildren<Renderer>())
                {
                    bool missing = false;
                    foreach (var sm in r.sharedMaterials) if (sm != null && sm.mainTexture == null) missing = true;
                    if (!missing) continue;
                    foreach (var m in r.materials)
                        if (m.mainTexture == null) m.mainTexture = fallbackTexture;
                }
            return wrapper;
        }

        static void Discard(GameObject go)
        {
            go.SetActive(false);
            Destroy(go);
        }

        public static Bounds BoundsOf(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.zero);
            var b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b;
        }

        static List<Vector3> WorldTriangles(GameObject go)
        {
            var list = new List<Vector3>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = mf.sharedMesh;
                if (mesh == null) continue;
                var v = mesh.vertices;
                var t = mesh.triangles;
                var m = mf.transform.localToWorldMatrix;
                for (int i = 0; i < t.Length; i++) list.Add(m.MultiplyPoint3x4(v[t[i]]));
            }
            return list;
        }

        static float TopY(List<Vector3> tris)
        {
            float top = 0f;
            foreach (var p in tris) if (p.y > top) top = p.y;
            return top;
        }

        static bool IsOpen(List<Vector3> tris, float top, float px, float pz)
        {
            float? h = HeightAt(tris, px, pz);
            return h.HasValue && h.Value < 0.75f * top;
        }

        // XZ düzleminde verilen noktadaki en yüksek yüzey
        static float? HeightAt(List<Vector3> tris, float px, float pz)
        {
            float? best = null;
            for (int i = 0; i + 2 < tris.Count; i += 3)
            {
                Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
                float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                if (Mathf.Abs(d) < 1e-9f) continue;
                float l1 = ((b.z - c.z) * (px - c.x) + (c.x - b.x) * (pz - c.z)) / d;
                float l2 = ((c.z - a.z) * (px - c.x) + (a.x - c.x) * (pz - c.z)) / d;
                float l3 = 1f - l1 - l2;
                if (l1 < -1e-4f || l2 < -1e-4f || l3 < -1e-4f) continue;
                float y = l1 * a.y + l2 * b.y + l3 * c.y;
                if (!best.HasValue || y > best.Value) best = y;
            }
            return best;
        }

        static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        static float Rand(int x, int y, int seed) => (Hash(x, y, seed) & 0xFFFF) / 65535f;
    }
}
