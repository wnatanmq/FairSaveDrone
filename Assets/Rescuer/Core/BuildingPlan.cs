using System;
using System.Collections.Generic;

namespace Rescuer.Core
{
    public enum RoomType { Stairwell, Bedroom, LivingRoom, Kitchen, Bathroom, Office }

    /// <summary>Door: normal. Low: only the bottom is open. High: only the top is open. Shaft and Hole go up and down.</summary>
    public enum PassageKind { Door, Low, High, Shaft, Hole }

    public enum Severity { Critical, Serious, Stable }

    public readonly struct Passage
    {
        public readonly int A, B;
        public readonly PassageKind Kind;
        public Passage(int a, int b, PassageKind kind) { A = a; B = b; Kind = kind; }
        public int Other(int room) => room == A ? B : A;
    }

    public readonly struct VictimPlacement
    {
        public readonly int Room;
        /// <summary>0 to 3: bit 0 set means +X side, bit 1 set means +Z side.</summary>
        public readonly int Corner;
        public readonly Severity Severity;
        public VictimPlacement(int room, int corner, Severity severity) { Room = room; Corner = corner; Severity = severity; }
    }

    /// <summary>
    /// Layout of a damaged building. The same seed always gives the same plan.
    /// Every floor is a 3 x 2 grid: an open stairwell plus one room of each type, in shuffled places.
    /// </summary>
    public class BuildingPlan
    {
        public const int Columns = 3, Rows = 2, Floors = 3;
        public const int RoomsPerFloor = Columns * Rows;
        public const int RoomCount = RoomsPerFloor * Floors;
        /// <summary>Position of the stairwell inside each floor; the street door opens into it.</summary>
        public const int StairCell = 1;

        public int Seed { get; }
        public RoomType[] Rooms { get; } = new RoomType[RoomCount];
        public List<Passage> Passages { get; } = new List<Passage>();
        public List<VictimPlacement> Victims { get; } = new List<VictimPlacement>();
        /// <summary>Rooms whose power is out.</summary>
        public bool[] Dark { get; } = new bool[RoomCount];

        public static int Room(int floor, int column, int row) => floor * RoomsPerFloor + row * Columns + column;
        public static int FloorOf(int room) => room / RoomsPerFloor;
        public static int ColumnOf(int room) => room % RoomsPerFloor % Columns;
        public static int RowOf(int room) => room % RoomsPerFloor / Columns;

        public BuildingPlan(int seed)
        {
            Seed = seed;
            var random = new Random(seed);
            for (int floor = 0; floor < Floors; floor++)
            {
                PlaceRooms(floor, random);
                ConnectFloor(floor, random);
                if (floor > 0) ConnectToFloorBelow(floor, random);
            }
            PlaceVictims(random);
        }

        public bool TryGetPassage(int a, int b, out Passage passage)
        {
            foreach (var p in Passages)
                if ((p.A == a && p.B == b) || (p.A == b && p.B == a)) { passage = p; return true; }
            passage = default;
            return false;
        }

        /// <summary>Shortest way between two rooms, or null when there is none.</summary>
        public List<Passage> FindPath(int from, int to)
        {
            var cameBy = new Passage?[RoomCount];
            var visited = new bool[RoomCount];
            var queue = new Queue<int>();
            queue.Enqueue(from);
            visited[from] = true;
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                if (room == to) break;
                foreach (var p in Passages)
                {
                    if (p.A != room && p.B != room) continue;
                    int next = p.Other(room);
                    if (visited[next]) continue;
                    visited[next] = true;
                    cameBy[next] = p;
                    queue.Enqueue(next);
                }
            }
            if (!visited[to]) return null;

            var path = new List<Passage>();
            for (int room = to; room != from; room = path[path.Count - 1].Other(room)) path.Add(cameBy[room].Value);
            path.Reverse();
            return path;
        }

        void PlaceRooms(int floor, Random random)
        {
            var types = new[] { RoomType.Bedroom, RoomType.LivingRoom, RoomType.Kitchen, RoomType.Bathroom, RoomType.Office };
            Shuffle(types, random);
            int next = 0;
            for (int cell = 0; cell < RoomsPerFloor; cell++)
            {
                int room = floor * RoomsPerFloor + cell;
                Rooms[room] = cell == StairCell ? RoomType.Stairwell : types[next++];
                Dark[room] = cell != StairCell && random.NextDouble() < 0.35;
            }
        }

        void ConnectFloor(int floor, Random random)
        {
            var walls = new List<(int a, int b)>();
            for (int row = 0; row < Rows; row++)
                for (int column = 0; column < Columns; column++)
                {
                    if (column + 1 < Columns) walls.Add((Room(floor, column, row), Room(floor, column + 1, row)));
                    if (row + 1 < Rows) walls.Add((Room(floor, column, row), Room(floor, column, row + 1)));
                }
            var order = walls.ToArray();
            Shuffle(order, random);

            // Openings that join separate groups are always made, so no room can end up sealed.
            var group = new int[RoomCount];
            for (int i = 0; i < RoomCount; i++) group[i] = i;
            foreach (var (a, b) in order)
            {
                bool needed = group[a] != group[b];
                if (!needed && random.NextDouble() < 0.5) continue;
                double roll = random.NextDouble();
                Passages.Add(new Passage(a, b, roll < 0.6 ? PassageKind.Door : roll < 0.8 ? PassageKind.Low : PassageKind.High));
                int old = group[b], joined = group[a];
                for (int i = 0; i < RoomCount; i++) if (group[i] == old) group[i] = joined;
            }
        }

        void ConnectToFloorBelow(int floor, Random random)
        {
            int stairs = floor * RoomsPerFloor + StairCell;
            Passages.Add(new Passage(stairs - RoomsPerFloor, stairs, PassageKind.Shaft));
            int room = floor * RoomsPerFloor + RandomRoomCell(random);
            Passages.Add(new Passage(room - RoomsPerFloor, room, PassageKind.Hole));
        }

        void PlaceVictims(Random random)
        {
            var severities = new[] { Severity.Critical, Severity.Serious, Severity.Stable };
            Shuffle(severities, random);
            for (int floor = 0; floor < Floors; floor++)
                Victims.Add(new VictimPlacement(floor * RoomsPerFloor + RandomRoomCell(random), random.Next(4), severities[floor]));
        }

        static int RandomRoomCell(Random random)
        {
            int cell = random.Next(RoomsPerFloor - 1);
            return cell >= StairCell ? cell + 1 : cell;
        }

        static void Shuffle<T>(T[] items, Random random)
        {
            for (int i = items.Length - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (items[i], items[j]) = (items[j], items[i]);
            }
        }
    }
}
