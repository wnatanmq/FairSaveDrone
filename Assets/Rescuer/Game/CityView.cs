using System.Collections;
using System.Collections.Generic;
using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>
    /// The city at night after the earthquake cut the power. Light is the information:
    /// places with a base are lit, the others are dark, and calls for help pulse on the ground.
    /// </summary>
    public class CityView : MonoBehaviour
    {
        [Tooltip("Lit material with emission enabled; cloned for each district.")]
        [SerializeField] Material baseMaterial;
        [Tooltip("Transparent unlit material of the pulsing rings.")]
        [SerializeField] Material pingMaterial;

        const int WindowCells = 16, CellPixels = 8, Rings = 3;
        const float PingRadius = 15f, PingSeconds = 2.6f;

        static readonly Color Lamp = new Color(1f, 0.68f, 0.32f), Call = new Color(1f, 0.24f, 0.16f);

        class District
        {
            public Material Material;
            public float Light;
            public Transform[] Rings;
            public Coroutine Turning;
        }

        class Road
        {
            public string A, B;
            public Material Lamps;
        }

        readonly Dictionary<string, District> districts = new Dictionary<string, District>();
        readonly List<Road> roads = new List<Road>();
        readonly List<Object> created = new List<Object>();
        MaterialPropertyBlock ringColor;
        Texture2D windows;
        Mesh ringMesh;
        System.Random random;

        void Awake()
        {
            random = new System.Random(12);
            ringColor = new MaterialPropertyBlock();
            windows = Track(CreateWindows());
            ringMesh = Track(CreateRing());

            var ground = new MeshBuilder();
            ground.Box(new Vector3(0f, -0.5f, 20f), new Vector3(320f, 1f, 220f), 0f);
            Spawn("Ground", ground, CreateMaterial(new Color(0.15f, 0.20f, 0.19f), false));
            BuildRiver();
            foreach (var (a, b) in City.Roads) BuildRoad(a, b);
            foreach (var place in City.Places) BuildDistrict(place);
            BuildOutskirts();
        }

        void OnDestroy()
        {
            foreach (var item in created) Destroy(item);
        }

        public static Vector3 PositionOf(Place place) => new Vector3(place.X, 0f, place.Z);

        /// <summary>In front of the place; Beira-Rio has the water right there.</summary>
        public static Vector3 LabelPosition(Place place) => PositionOf(place) + Vector3.back * (place.Id == "beirario" ? 1.5f : 9f);

        public void Show(Career career)
        {
            foreach (var place in City.Places)
            {
                var district = districts[place.Id];
                if (district.Turning != null) StopCoroutine(district.Turning);
                SetLight(district, career != null && career.Owns(place.Id) ? 1f : 0f);
                bool calling = career != null && career.MissionAt(place.Id) != null;
                foreach (var ring in district.Rings) ring.gameObject.SetActive(calling);
            }
            foreach (var road in roads)
                SetEmission(road.Lamps, career != null && career.Owns(road.A) && career.Owns(road.B) ? 1.6f : 0f);
        }

        /// <summary>Power coming back to a place that was just bought.</summary>
        public void TurnOn(string place)
        {
            var district = districts[place];
            district.Turning = StartCoroutine(Flicker(district));
        }

        IEnumerator Flicker(District district)
        {
            for (float t = 0f; t < 1.4f; t += Time.deltaTime)
            {
                float steady = Mathf.Clamp01(t / 1.4f);
                SetLight(district, Mathf.PerlinNoise(t * 16f, 0.3f) < 0.25f + steady * 0.8f ? steady : 0.04f);
                yield return null;
            }
            SetLight(district, 1f);
        }

        void Update()
        {
            foreach (var district in districts.Values)
                for (int i = 0; i < Rings; i++)
                {
                    var ring = district.Rings[i];
                    if (!ring.gameObject.activeSelf) continue;
                    float t = Mathf.Repeat(Time.time / PingSeconds + (float)i / Rings, 1f);
                    float size = Mathf.Lerp(5f, PingRadius, t);
                    ring.localScale = new Vector3(size, 1f, size);
                    var color = Call;
                    color.a = 1f - t * t;
                    ringColor.SetColor("_BaseColor", color);
                    ring.GetComponent<Renderer>().SetPropertyBlock(ringColor);
                }
        }

        void SetLight(District district, float light)
        {
            district.Light = light;
            SetEmission(district.Material, light * 2.2f);
        }

        static void SetEmission(Material material, float strength) => material.SetColor("_EmissionColor", Lamp * strength);

        // ---- Building the city ----

        void BuildDistrict(Place place)
        {
            var mesh = new MeshBuilder();
            Vector3 c = PositionOf(place);
            switch (place.Id)
            {
                case "cohab": // Identical slabs in rows, as housing projects are.
                    for (int row = 0; row < 4; row++)
                        for (int i = 0; i < 4; i++) mesh.Box(c + new Vector3(-6.6f + i * 4.4f, 1.6f, -6f + row * 4f), new Vector3(3.6f, 3.2f, 1.3f), Lean(), Windows());
                    break;
                case "rodoviaria": // Long canopy over the platforms, shops around it.
                    mesh.Box(c + new Vector3(0f, 1.9f, 0f), new Vector3(11f, 0.35f, 4.4f), 0f);
                    for (int i = 0; i < 6; i++) mesh.Box(c + new Vector3(-4.8f + i * 1.9f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 3.6f), 0f, Windows());
                    Scatter(mesh, c, 12, 5f, 9f, () => new Vector3(Range(1.4f, 2.6f), Range(1f, 2.6f), Range(1.4f, 2.4f)));
                    break;
                case "caixa": // Houses climbing a hill, water tank on top.
                    for (int i = 0; i < 5; i++) mesh.Box(c + Vector3.up * (0.4f + i * 0.8f), new Vector3(15f - i * 2.8f, 0.8f, 13f - i * 2.5f), i * 7f);
                    mesh.Box(c + new Vector3(0f, 6f, 0f), new Vector3(0.9f, 4f, 0.9f), 0f);
                    mesh.Box(c + new Vector3(0f, 8.8f, 0f), new Vector3(3f, 1.8f, 3f), 45f, Windows());
                    for (int i = 0; i < 30; i++)
                    {
                        float angle = Range(0f, 360f), step = random.Next(4);
                        Vector3 at = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * (6.2f - step * 1.3f);
                        mesh.Box(c + at + Vector3.up * (1.2f + step * 0.8f), new Vector3(1.2f, Range(0.9f, 1.6f), 1.1f), angle, Windows());
                    }
                    break;
                case "centro":
                    for (int x = 0; x < 5; x++)
                        for (int z = 0; z < 5; z++)
                        {
                            float middle = 1f - (Mathf.Abs(x - 2f) + Mathf.Abs(z - 2f)) / 5f;
                            float height = Range(2.5f, 5f) + middle * Range(3f, 9f);
                            mesh.Box(c + new Vector3((x - 2) * 3.1f, height / 2f, (z - 2) * 3.1f), new Vector3(Range(1.7f, 2.4f), height, Range(1.7f, 2.4f)), Lean(), Windows());
                        }
                    break;
                case "industrial": // Sheds and chimneys.
                    for (int i = 0; i < 6; i++) mesh.Box(c + new Vector3(-5f + i % 3 * 5.2f, 1.1f, -3.4f + i / 3 * 6.4f), new Vector3(4.3f, 2.2f, 5f), 0f, Windows());
                    for (int i = 0; i < 3; i++) mesh.Box(c + new Vector3(-2.4f + i * 2.4f, 4f, 0f), new Vector3(0.7f, 8f, 0.7f), 0f);
                    break;
                case "operaria": // Rows of small houses, all facing the street.
                    for (int row = 0; row < 5; row++)
                        for (int i = 0; i < 8; i++) mesh.Box(c + new Vector3(-6.6f + i * 1.9f, 0.6f, -6f + row * 3f), new Vector3(1.4f, 1.2f, 1.5f), Lean(), Windows());
                    break;
                case "beirario": // Two strips along the water.
                    for (int i = 0; i < 18; i++)
                    {
                        float x = -8.5f + i % 9 * 2.1f;
                        mesh.Box(c + new Vector3(x, 0.8f, (i < 9 ? 1.4f : 4.2f) - x * 0.1f), new Vector3(1.5f, Range(1f, 2.2f), 1.5f), Lean(), Windows());
                    }
                    break;
                default: // Large houses with room between them.
                    Scatter(mesh, c, 16, 0f, 9f, () => new Vector3(Range(1.6f, 2.4f), Range(1f, 1.7f), Range(1.4f, 2.2f)));
                    break;
            }

            var district = new District { Material = CreateMaterial(new Color(0.40f, 0.46f, 0.48f), true), Rings = new Transform[Rings] };
            Spawn(place.Name, mesh, district.Material);
            for (int i = 0; i < Rings; i++)
            {
                var ring = new GameObject("Ping", typeof(MeshFilter), typeof(MeshRenderer));
                ring.transform.SetParent(transform, false);
                ring.transform.position = c + Vector3.up * 0.3f;
                ring.GetComponent<MeshFilter>().sharedMesh = ringMesh;
                ring.GetComponent<MeshRenderer>().sharedMaterial = pingMaterial;
                district.Rings[i] = ring.transform;
            }
            districts.Add(place.Id, district);
        }

        void Scatter(MeshBuilder mesh, Vector3 center, int count, float inner, float outer, System.Func<Vector3> sizeOf)
        {
            for (int i = 0; i < count; i++)
            {
                float radius = Mathf.Sqrt(Mathf.Lerp(inner * inner, outer * outer, (i + 0.5f) / count));
                Vector3 at = Quaternion.Euler(0f, i * 137.5f, 0f) * Vector3.forward * radius, size = sizeOf();
                mesh.Box(center + at + Vector3.up * size.y / 2f, size, Range(0f, 90f), Windows());
            }
        }

        void BuildRiver()
        {
            var mesh = new MeshBuilder();
            for (float x = -160f; x < 160f; x += 4f)
            {
                // Slightly longer than the step, so the bends leave no gaps.
                Vector3 from = new Vector3(x, 0.03f, RiverZ(x)), to = new Vector3(x + 4f, 0.03f, RiverZ(x + 4f));
                mesh.Strip(from, to + (to - from) * 0.15f, 7f);
            }
            var water = CreateMaterial(new Color(0.13f, 0.30f, 0.38f), false);
            water.SetFloat("_Smoothness", 0.3f);
            Spawn("River", mesh, water);
        }

        static float RiverZ(float x) => -29f - x * 0.1f + 3f * Mathf.Sin(x * 0.06f);

        void BuildRoad(string a, string b)
        {
            Vector3 from = PositionOf(City.Find(a)), to = PositionOf(City.Find(b));
            var asphalt = new MeshBuilder();
            asphalt.Strip(from + Vector3.up * 0.06f, to + Vector3.up * 0.06f, 1.1f);
            Spawn("Road", asphalt, CreateMaterial(new Color(0.30f, 0.33f, 0.34f), false));

            var lamps = new MeshBuilder();
            Vector3 along = (to - from).normalized, side = new Vector3(along.z, 0f, -along.x) * 0.8f;
            float length = Vector3.Distance(from, to);
            for (float d = 9f; d < length - 8f; d += 2.2f)
                lamps.Box(from + along * d + side + Vector3.up * 0.7f, new Vector3(0.28f, 0.28f, 0.28f), 0f);
            var material = CreateMaterial(new Color(0.2f, 0.2f, 0.2f), false);
            roads.Add(new Road { A = a, B = b, Lamps = material });
            Spawn("Lamps", lamps, material);
        }

        /// <summary>Everything between the places. Some of it did not stay upright.</summary>
        void BuildOutskirts()
        {
            var mesh = new MeshBuilder();
            for (int i = 0; i < 900; i++)
            {
                var at = new Vector3(Range(-105f, 105f), 0f, Range(-48f, 85f));
                if (Mathf.Abs(at.z - RiverZ(at.x)) < 5.5f || NearCity(at)) continue;
                var size = new Vector3(Range(1f, 2.6f), Range(0.5f, 1.9f), Range(1f, 2.4f));
                mesh.Box(at + Vector3.up * size.y / 2f, size, Range(0f, 90f), null, random.NextDouble() < 0.12 ? Range(10f, 28f) : 0f);
            }
            Spawn("Outskirts", mesh, CreateMaterial(new Color(0.21f, 0.26f, 0.26f), false));
        }

        static bool NearCity(Vector3 at)
        {
            foreach (var place in City.Places) if (Vector3.Distance(at, PositionOf(place)) < 11f) return true;
            foreach (var (a, b) in City.Roads)
            {
                Vector3 from = PositionOf(City.Find(a)), way = PositionOf(City.Find(b)) - from;
                float t = Mathf.Clamp01(Vector3.Dot(at - from, way) / way.sqrMagnitude);
                if (Vector3.Distance(at, from + way * t) < 2.4f) return true;
            }
            return false;
        }

        float Range(float min, float max) => min + (max - min) * (float)random.NextDouble();
        float Lean() => Range(-3f, 3f);
        Vector2? Windows() => new Vector2(random.Next(WindowCells), random.Next(WindowCells));

        Material CreateMaterial(Color color, bool withWindows)
        {
            var material = Track(new Material(baseMaterial));
            material.SetColor("_BaseColor", color);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", Color.black);
            if (withWindows) material.SetTexture("_EmissionMap", windows);
            return material;
        }

        void Spawn(string objectName, MeshBuilder builder, Material material)
        {
            var item = new GameObject(objectName, typeof(MeshFilter), typeof(MeshRenderer));
            item.transform.SetParent(transform, false);
            item.GetComponent<MeshFilter>().sharedMesh = Track(builder.Create());
            item.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        T Track<T>(T item) where T : Object
        {
            created.Add(item);
            return item;
        }

        /// <summary>Facade of small windows, about half of them lit. The first cell stays dark for roofs.</summary>
        Texture2D CreateWindows()
        {
            const int size = WindowCells * CellPixels;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 8 };
            var pixels = new Color[size * size];
            for (int cell = 0; cell < WindowCells * WindowCells; cell++)
            {
                bool lit = cell > 0 && random.NextDouble() < 0.55;
                float level = Range(0.55f, 1f);
                for (int y = 0; y < CellPixels; y++)
                    for (int x = 0; x < CellPixels; x++)
                    {
                        bool pane = x >= 2 && x < 6 && y >= 2 && y < 7;
                        pixels[(cell / WindowCells * CellPixels + y) * size + cell % WindowCells * CellPixels + x] = lit && pane ? Color.white * level : Color.black;
                    }
            }
            texture.SetPixels(pixels);
            texture.Apply(true, true);
            return texture;
        }

        static Mesh CreateRing()
        {
            const int segments = 48;
            var vertices = new Vector3[segments * 2];
            var triangles = new int[segments * 6];
            for (int i = 0; i < segments; i++)
            {
                float angle = 2f * Mathf.PI * i / segments;
                var direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                vertices[i * 2] = direction;
                vertices[i * 2 + 1] = direction * 0.9f;
                int next = (i + 1) % segments;
                new[] { i * 2, i * 2 + 1, next * 2, next * 2, i * 2 + 1, next * 2 + 1 }.CopyTo(triangles, i * 6);
            }
            var mesh = new Mesh { name = "Ring", vertices = vertices, triangles = triangles };
            mesh.RecalculateNormals();
            return mesh;
        }

        class MeshBuilder
        {
            const float WindowSize = 0.62f;
            readonly List<Vector3> vertices = new List<Vector3>();
            readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();

            /// <param name="windows">First window cell of the facade, or null for blind walls.</param>
            public void Box(Vector3 center, Vector3 size, float yaw, Vector2? windows = null, float tilt = 0f)
            {
                var turn = Quaternion.Euler(tilt, yaw, 0f);
                Vector3 h = size / 2f;
                Side(center, turn, new Vector3(-h.x, -h.y, -h.z), Vector3.right * size.x, Vector3.up * size.y, windows);
                Side(center, turn, new Vector3(h.x, -h.y, h.z), Vector3.left * size.x, Vector3.up * size.y, windows);
                Side(center, turn, new Vector3(h.x, -h.y, -h.z), Vector3.forward * size.z, Vector3.up * size.y, windows);
                Side(center, turn, new Vector3(-h.x, -h.y, h.z), Vector3.back * size.z, Vector3.up * size.y, windows);
                Side(center, turn, new Vector3(-h.x, h.y, -h.z), Vector3.right * size.x, Vector3.forward * size.z, null);
            }

            public void Strip(Vector3 from, Vector3 to, float width)
            {
                Vector3 along = to - from, side = new Vector3(along.z, 0f, -along.x).normalized * width;
                Side(from - side / 2f, Quaternion.identity, Vector3.zero, side, along, null);
            }

            void Side(Vector3 center, Quaternion turn, Vector3 corner, Vector3 right, Vector3 up, Vector2? windows)
            {
                int first = vertices.Count;
                vertices.Add(center + turn * corner);
                vertices.Add(center + turn * (corner + up));
                vertices.Add(center + turn * (corner + right + up));
                vertices.Add(center + turn * (corner + right));
                if (windows.HasValue)
                {
                    // Whole windows only: round to the nearest count that fits the wall.
                    var from = windows.Value / WindowCells;
                    var span = new Vector2(Mathf.Max(1f, Mathf.Round(right.magnitude / WindowSize)), Mathf.Max(1f, Mathf.Round(up.magnitude / WindowSize))) / WindowCells;
                    uvs.Add(from);
                    uvs.Add(from + new Vector2(0f, span.y));
                    uvs.Add(from + span);
                    uvs.Add(from + new Vector2(span.x, 0f));
                }
                else for (int i = 0; i < 4; i++) uvs.Add(Vector2.one * 0.5f / WindowCells);
                foreach (int i in new[] { 0, 1, 2, 0, 2, 3 }) triangles.Add(first + i);
            }

            public Mesh Create()
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
