using System.Collections.Generic;

namespace Rescuer.Core
{
    /// <summary>A part of the city where the player can own a base.</summary>
    public class Place
    {
        public readonly string Id, Name;
        /// <summary>1 to 3. Raises pay and price, shortens deadlines and brings stronger aftershocks.</summary>
        public readonly int Risk;
        public readonly int Price;
        /// <summary>Position on the city map, in map units.</summary>
        public readonly float X, Z;

        public Place(string id, string name, int risk, int price, float x, float z)
        {
            Id = id; Name = name; Risk = risk; Price = price; X = x; Z = z;
        }
    }

    /// <summary>The city: its places and the roads between them.</summary>
    public static class City
    {
        public const string StartingPlace = "cohab";

        public static readonly IReadOnlyList<Place> Places = new[]
        {
            new Place("cohab", "Cohab 2", 1, 0, -45f, 6f),
            new Place("rodoviaria", "Rodoviária Velha", 1, 900, -23f, -9f),
            new Place("caixa", "Caixa d'Água", 2, 1800, -21f, 20f),
            new Place("beirario", "Beira-Rio", 2, 1600, 4f, -21f),
            new Place("centro", "Centro", 3, 3600, 2f, 3f),
            new Place("operaria", "Vila Operária", 1, 1100, 27f, -11f),
            new Place("europa", "Jardim Europa", 2, 2000, 27f, 19f),
            new Place("industrial", "Distrito Industrial", 3, 3200, 50f, 3f),
        };

        public static readonly IReadOnlyList<(string a, string b)> Roads = new[]
        {
            ("cohab", "rodoviaria"), ("cohab", "caixa"), ("rodoviaria", "caixa"), ("rodoviaria", "centro"), ("rodoviaria", "beirario"),
            ("caixa", "centro"), ("beirario", "centro"), ("beirario", "operaria"), ("centro", "operaria"), ("centro", "europa"),
            ("operaria", "industrial"), ("europa", "industrial"),
        };

        public static Place Find(string id)
        {
            foreach (var place in Places) if (place.Id == id) return place;
            return null;
        }

        public static IEnumerable<string> Neighbours(string id)
        {
            foreach (var (a, b) in Roads)
            {
                if (a == id) yield return b;
                else if (b == id) yield return a;
            }
        }
    }
}
