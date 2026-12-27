using System.Collections;
using System.Collections.Generic;
using Rescuer.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rescuer.Game
{
    /// <summary>
    /// Turns a BuildingPlan into geometry and victims when the scene starts.
    /// The street door faces -Z, in the middle of the wall at z = 0.
    /// </summary>
    [DefaultExecutionOrder(-100)] // Victims must exist before the mission starts.
    public class BuildingBuilder : MonoBehaviour
    {
        public const float Cell = 4f, FloorHeight = 3f;
        const float Slab = 0.2f, Wall = 0.15f, Clear = FloorHeight - Slab;
        const float OpeningWidth = 1f, HoleSize = 1.3f, RoomLight = 1.6f;

        /// <summary>Seed for the next time the scene loads; null uses the one set in the inspector.</summary>
        public static int? NextSeed;

        [SerializeField] int seed = 1;
        [SerializeField] RescueMissionController mission;
        [SerializeField] Victim victimPrefab;
        [Tooltip("Cloned for every colour used by the building.")]
        [SerializeField] Material baseMaterial;
        [Tooltip("Seconds a victim can wait: critical, serious, stable.")]
        [SerializeField] float[] survivalTimes = { 110f, 180f, 270f };

        static readonly Color Plaster = new Color(0.74f, 0.70f, 0.62f), Concrete = new Color(0.50f, 0.49f, 0.47f),
            Glass = new Color(0.20f, 0.28f, 0.33f), Frame = new Color(0.90f, 0.50f, 0.18f);

        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly Dictionary<(int, int), GameObject> innerWalls = new Dictionary<(int, int), GameObject>();
        readonly GameObject[] floors = new GameObject[BuildingPlan.RoomCount];
        readonly List<Light> lights = new List<Light>();
        System.Random random;

        public BuildingPlan Plan { get; private set; }
        /// <summary>Null when this building does not shake.</summary>
        public Aftershocks Aftershocks { get; private set; }

        /// <summary>Middle of the room's floor.</summary>
        public static Vector3 RoomCenter(int room) => new Vector3(
            (BuildingPlan.ColumnOf(room) - 1) * Cell,
            BuildingPlan.FloorOf(room) * FloorHeight,
            (BuildingPlan.RowOf(room) + 0.5f) * Cell);

        /// <summary>Bottom and top of an opening, measured from the floor.</summary>
        public static Vector2 OpeningHeights(PassageKind kind) =>
            kind == PassageKind.Low ? new Vector2(0f, 0.85f) : kind == PassageKind.High ? new Vector2(1.4f, 2.4f) : new Vector2(0f, 2.1f);

        /// <summary>Middle of the opening between two rooms.</summary>
        public static Vector3 PassagePosition(Passage passage)
        {
            Vector3 a = RoomCenter(passage.A), b = RoomCenter(passage.B);
            if (a.y != b.y) return b; // The hole is in the floor of the upper room.
            Vector2 heights = OpeningHeights(passage.Kind);
            return (a + b) / 2f + Vector3.up * (heights.x + heights.y) / 2f;
        }

        public static bool IsInside(Vector3 point) =>
            Mathf.Abs(point.x) < 1.5f * Cell && point.z > 0f && point.z < BuildingPlan.Rows * Cell && point.y < BuildingPlan.Floors * FloorHeight;

        /// <summary>Rebuilds what an aftershock changed. The plan must already contain the change.</summary>
        public void Apply(LayoutChange change)
        {
            foreach (var p in change.Opened)
            {
                if (p.Kind == PassageKind.Hole)
                {
                    Destroy(floors[p.B]);
                    BuildFloor(p.B);
                    continue;
                }
                Destroy(innerWalls[(p.A, p.B)]);
                Vector3 a = RoomCenter(p.A), b = RoomCenter(p.B);
                InnerWall(p.A, p.B, (a + b) / 2f, a.x == b.x);
            }
            foreach (var p in change.Closed) Block(p);
        }

        /// <summary>Dims every room light, 0 to 1.</summary>
        public void SetLightLevel(float level)
        {
            foreach (var light in lights) light.intensity = RoomLight * level;
        }

        void Block(Passage passage)
        {
            Vector3 center = PassagePosition(passage), size;
            if (passage.Kind == PassageKind.Hole)
            {
                center += Vector3.down * Slab / 2f;
                size = new Vector3(HoleSize, Slab, HoleSize);
            }
            else
            {
                Vector2 heights = OpeningHeights(passage.Kind);
                bool alongX = RoomCenter(passage.A).x == RoomCenter(passage.B).x;
                float height = heights.y - heights.x;
                size = alongX ? new Vector3(OpeningWidth, height, 0.3f) : new Vector3(0.3f, height, OpeningWidth);
            }

            var pile = new GameObject("Collapse").transform;
            pile.SetParent(transform, false);
            pile.position = center;
            // One plain block seals the way; the chunks around it are only looks.
            Box("Seal", -size / 2f, size / 2f, Concrete, pile);
            for (int i = 0; i < 24; i++)
            {
                // Two layers of 3 x 4 cells with some disorder, so the pile covers the whole opening.
                float across = (i % 3 - 1) / 3f, along = (i / 3 % 4 - 1.5f) / 4f, side = i < 12 ? -0.4f : 0.4f;
                Vector3 cell = passage.Kind == PassageKind.Hole ? new Vector3(across, side, along)
                    : size.x > size.z ? new Vector3(across, along, side) : new Vector3(side, along, across);
                Vector3 at = Vector3.Scale(cell, size) + new Vector3(Jitter(), Jitter(), Jitter());
                Vector3 half = new Vector3(0.12f, 0.12f, 0.12f) + new Vector3(Jitter(), Jitter(), Jitter());
                var chunk = Box("Chunk", at - half, at + half, i % 3 == 0 ? Plaster : Concrete, pile);
                chunk.transform.localRotation = Quaternion.Euler(random.Next(360), random.Next(360), 0f);
                Destroy(chunk.GetComponent<Collider>());
            }
            StartCoroutine(Drop(pile, passage.Kind == PassageKind.Hole ? 0.6f : 1.5f));
        }

        float Jitter() => ((float)random.NextDouble() - 0.5f) * 0.12f;

        static IEnumerator Drop(Transform pile, float height)
        {
            Vector3 end = pile.position;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.3f)
            {
                pile.position = end + Vector3.up * (height * (1f - t * t));
                yield return null;
            }
            pile.position = end;
        }

        float survivalScale = 1f;
        bool configured;

        /// <summary>Chooses the building from outside. Call it before this component wakes up.</summary>
        public void Configure(int newSeed, float newSurvivalScale)
        {
            seed = newSeed;
            survivalScale = newSurvivalScale;
            configured = true;
        }

        void Awake()
        {
            if (NextSeed.HasValue && !configured) seed = NextSeed.Value;
            Plan = new BuildingPlan(seed);
            random = new System.Random(seed);

            for (int room = 0; room < BuildingPlan.RoomCount; room++)
            {
                BuildFloor(room);
                BuildWalls(room);
                BuildFurniture(room);
                BuildLight(room);
            }
            Box("Roof", new Vector3(-1.5f * Cell - Wall, BuildingPlan.Floors * FloorHeight - Slab, -Wall),
                new Vector3(1.5f * Cell + Wall, BuildingPlan.Floors * FloorHeight, BuildingPlan.Rows * Cell + Wall), Concrete);

            mission.SetBuilding(this, BuildVictims());
            Aftershocks = GetComponent<Aftershocks>();
        }

        // Aftershocks change the building, so starting over means building it again.
        void OnEnable() => mission.Drone.Respawned += ReloadSame;
        void OnDisable() => mission.Drone.Respawned -= ReloadSame;
        void ReloadSame() => Load(seed);

        void Load(int newSeed)
        {
            NextSeed = newSeed;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        void Update()
        {
            if (configured) return;
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard == null || !keyboard.nKey.wasPressedThisFrame) && (pad == null || !pad.selectButton.wasPressedThisFrame)) return;
            Load(seed + 1);
        }

        void OnDestroy()
        {
            foreach (var material in materials.Values) Destroy(material);
        }

        void BuildFloor(int room)
        {
            Vector3 c = RoomCenter(room);
            int floor = BuildingPlan.FloorOf(room);
            Color color = RoomKit.FloorColor(Plan.Rooms[room]);
            const float h = Cell / 2f, k = HoleSize / 2f;
            Vector3 low = c + Vector3.down * Slab;
            var group = floors[room] = Group("Floor");

            bool open = floor > 0 && Plan.TryGetPassage(room - BuildingPlan.RoomsPerFloor, room, out _);
            if (!open)
            {
                Box("Slab", low + new Vector3(-h, 0, -h), c + new Vector3(h, 0, h), color, group.transform);
                return;
            }
            if (Plan.Rooms[room] == RoomType.Stairwell)
            {
                // No slab here, so the front wall needs a beam to close the gap between floors.
                Box("Beam", low + new Vector3(-h, 0, -h - Wall / 2f), c + new Vector3(h, 0, -h + Wall / 2f), Plaster, group.transform);
                return;
            }

            Box("Slab", low + new Vector3(-h, 0, -h), c + new Vector3(h, 0, -k), color, group.transform);
            Box("Slab", low + new Vector3(-h, 0, k), c + new Vector3(h, 0, h), color, group.transform);
            Box("Slab", low + new Vector3(-h, 0, -k), c + new Vector3(-k, 0, k), color, group.transform);
            Box("Slab", low + new Vector3(k, 0, -k), c + new Vector3(h, 0, k), color, group.transform);
            Rubble(c + Vector3.down * FloorHeight, 0.5f);
        }

        void BuildWalls(int room)
        {
            Vector3 c = RoomCenter(room);
            int floor = BuildingPlan.FloorOf(room), column = BuildingPlan.ColumnOf(room), row = BuildingPlan.RowOf(room);
            const float h = Cell / 2f;

            // Each room builds its +X and +Z walls; the first column and row also close the outside.
            if (column + 1 < BuildingPlan.Columns) InnerWall(room, room + 1, c + Vector3.right * h, false);
            else OuterWall(room, c + Vector3.right * h, false);
            if (column == 0) OuterWall(room, c + Vector3.left * h, false);

            if (row + 1 < BuildingPlan.Rows) InnerWall(room, room + BuildingPlan.Columns, c + Vector3.forward * h, true);
            else OuterWall(room, c + Vector3.forward * h, true);
            if (row > 0) return;
            if (floor == 0 && column == BuildingPlan.StairCell) WallWithOpening(c + Vector3.back * h, true, 1.4f, 0f, 2.1f, true);
            else OuterWall(room, c + Vector3.back * h, true);
        }

        void InnerWall(int a, int b, Vector3 center, bool alongX)
        {
            if (!Plan.TryGetPassage(a, b, out Passage passage))
            {
                innerWalls[(a, b)] = WallWithOpening(center, alongX, 0f, 0f, 0f, false);
                return;
            }
            Vector2 heights = OpeningHeights(passage.Kind);
            innerWalls[(a, b)] = WallWithOpening(center, alongX, OpeningWidth, heights.x, heights.y, passage.Kind == PassageKind.Door);
            if (passage.Kind != PassageKind.Door) Rubble(center, 0.4f);
        }

        void OuterWall(int room, Vector3 center, bool alongX)
        {
            if (Plan.Rooms[room] == RoomType.Stairwell)
            {
                WallWithOpening(center, alongX, 0f, 0f, 0f, false);
                return;
            }
            // A blown-out window is one more way in; the others keep their glass.
            WallWithOpening(center, alongX, 1.2f, 1f, 2.1f, false);
            if (random.NextDouble() < 0.3) return;
            Vector3 half = alongX ? new Vector3(0.6f, 0.55f, 0.02f) : new Vector3(0.02f, 0.55f, 0.6f);
            Vector3 middle = center + Vector3.up * 1.55f;
            Box("Glass", middle - half, middle + half, Glass);
        }

        /// <summary>A wall one cell long. A zero-width opening makes it solid.</summary>
        GameObject WallWithOpening(Vector3 center, bool alongX, float width, float bottom, float top, bool trim)
        {
            const float h = Cell / 2f;
            var group = Group("Wall");
            void Piece(string name, float from, float to, float y0, float y1, float thickness, Color color)
            {
                if (to - from < 0.001f || y1 - y0 < 0.001f) return;
                float t = thickness / 2f;
                Vector3 min = alongX ? new Vector3(from, y0, -t) : new Vector3(-t, y0, from);
                Vector3 max = alongX ? new Vector3(to, y1, t) : new Vector3(t, y1, to);
                Box(name, center + min, center + max, color, group.transform);
            }

            float w = width / 2f;
            if (w == 0f)
            {
                Piece("Wall", -h, h, 0f, Clear, Wall, Plaster);
                return group;
            }
            Piece("Wall", -h, -w, 0f, Clear, Wall, Plaster);
            Piece("Wall", w, h, 0f, Clear, Wall, Plaster);
            Piece("Wall", -w, w, 0f, bottom, Wall, Plaster);
            Piece("Wall", -w, w, top, Clear, Wall, Plaster);
            if (!trim) return group;
            Piece("Trim", -w - 0.08f, -w, 0f, top + 0.08f, Wall + 0.04f, Frame);
            Piece("Trim", w, w + 0.08f, 0f, top + 0.08f, Wall + 0.04f, Frame);
            Piece("Trim", -w, w, top, top + 0.08f, Wall + 0.04f, Frame);
            return group;
        }

        void BuildFurniture(int room)
        {
            var pieces = RoomKit.Furniture[Plan.Rooms[room]];
            int shift = random.Next(4);
            for (int corner = 0; corner < 4; corner++)
            {
                bool jolted = random.NextDouble() < 0.5;
                float yaw = jolted ? (float)random.NextDouble() * 14f - 7f : 0f;
                if (HasVictim(room, corner)) continue;

                var pivot = new GameObject("Furniture").transform;
                pivot.SetParent(transform, false);
                pivot.position = CornerPosition(room, corner);
                float sx = -Side(corner, 0), sz = -Side(corner, 1);
                foreach (var part in pieces[(corner + shift) % 4])
                {
                    Box("Part", Vector3.Min(Flip(part.Min, sx, sz), Flip(part.Max, sx, sz)),
                        Vector3.Max(Flip(part.Min, sx, sz), Flip(part.Max, sx, sz)), part.Color, pivot);
                }
                // Turn around the middle of the piece, not the corner, so it stays in its area.
                Vector3 middle = pivot.position + new Vector3(sx * 0.5f, 0f, sz * 0.4f);
                pivot.RotateAround(middle, Vector3.up, yaw);
            }
        }

        List<Victim> BuildVictims()
        {
            var victims = new List<Victim>();
            foreach (var placement in Plan.Victims)
            {
                float sx = -Side(placement.Corner, 0), sz = -Side(placement.Corner, 1);
                Vector3 at = CornerPosition(placement.Room, placement.Corner) + new Vector3(sx * 0.4f, 0f, sz * 0.2f);
                var victim = Instantiate(victimPrefab, at, Quaternion.LookRotation(new Vector3(0f, 0f, sz)), transform);
                victim.Configure(BuildingPlan.FloorOf(placement.Room), placement.Severity,
                    survivalTimes[(int)placement.Severity] * survivalScale, 0.85f + 0.18f * victims.Count);
                victims.Add(victim);
            }
            return victims;
        }

        void BuildLight(int room)
        {
            if (Plan.Dark[room]) return;
            var light = new GameObject("RoomLight").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            light.transform.position = RoomCenter(room) + Vector3.up * 2f;
            light.type = LightType.Point;
            light.range = 4.5f;
            light.intensity = RoomLight;
            light.color = new Color(1f, 0.93f, 0.8f);
            lights.Add(light);
        }

        /// <summary>Loose bits without collision: they mark damage but never block the way.</summary>
        void Rubble(Vector3 center, float spread)
        {
            for (int i = 0; i < 7; i++)
            {
                float size = 0.05f + 0.12f * (float)random.NextDouble();
                Vector3 at = center + new Vector3(((float)random.NextDouble() * 2f - 1f) * spread, size * 0.3f, ((float)random.NextDouble() * 2f - 1f) * spread);
                var bit = Box("Rubble", at - Vector3.one * size / 2f, at + Vector3.one * size / 2f, Concrete);
                bit.transform.rotation = Quaternion.Euler(random.Next(360), random.Next(360), 0f);
                Destroy(bit.GetComponent<Collider>());
            }
        }

        bool HasVictim(int room, int corner)
        {
            foreach (var v in Plan.Victims) if (v.Room == room && v.Corner == corner) return true;
            return false;
        }

        static float Side(int corner, int axis) => (corner >> axis & 1) == 1 ? 1f : -1f;

        static Vector3 CornerPosition(int room, int corner)
        {
            const float inside = Cell / 2f - Wall / 2f;
            return RoomCenter(room) + new Vector3(Side(corner, 0) * inside, 0f, Side(corner, 1) * inside);
        }

        static Vector3 Flip(Vector3 v, float sx, float sz) => new Vector3(v.x * sx, v.y, v.z * sz);

        GameObject Group(string name)
        {
            var group = new GameObject(name);
            group.transform.SetParent(transform, false);
            return group;
        }

        /// <summary>A coloured box with collision, in the space of its parent (the building by default).</summary>
        GameObject Box(string name, Vector3 min, Vector3 max, Color color, Transform parent = null)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent != null ? parent : transform, false);
            box.transform.localPosition = (min + max) / 2f;
            box.transform.localScale = max - min;
            if (!materials.TryGetValue(color, out var material))
            {
                material = new Material(baseMaterial);
                material.SetColor("_BaseColor", color);
                materials.Add(color, material);
            }
            box.GetComponent<Renderer>().sharedMaterial = material;
            return box;
        }
    }
}
