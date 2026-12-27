using System.Collections.Generic;
using Rescuer.Core;
using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>
    /// Hand-made furniture for each room type, as boxes. Each piece fits in one corner of the room:
    /// X and Z grow from the corner towards the middle and stay under 1.3 m, which keeps every
    /// doorway and the centre of the room free for the drone.
    /// </summary>
    static class RoomKit
    {
        public readonly struct Part
        {
            public readonly Vector3 Min, Max;
            public readonly Color Color;
            public Part(float x0, float y0, float z0, float x1, float y1, float z1, Color color)
            {
                Min = new Vector3(x0, y0, z0);
                Max = new Vector3(x1, y1, z1);
                Color = color;
            }
        }

        static readonly Color Wood = new Color(0.58f, 0.38f, 0.22f), Pale = new Color(0.76f, 0.62f, 0.44f),
            White = new Color(0.88f, 0.89f, 0.88f), Dark = new Color(0.13f, 0.14f, 0.16f), Steel = new Color(0.55f, 0.58f, 0.62f),
            Red = new Color(0.66f, 0.24f, 0.20f), Blue = new Color(0.25f, 0.38f, 0.58f), Green = new Color(0.30f, 0.48f, 0.34f);

        /// <summary>Four pieces per room, one for each corner.</summary>
        public static readonly Dictionary<RoomType, Part[][]> Furniture = new Dictionary<RoomType, Part[][]>
        {
            [RoomType.Stairwell] = new[]
            {
                // What is left of the stairs, and rubble under them.
                new[] { new Part(0, 0.55f, 0, 0.9f, 0.7f, 1.1f, Steel), new Part(0, 0, 0, 0.7f, 0.18f, 0.3f, Steel), new Part(0, 0.18f, 0.3f, 0.7f, 0.36f, 0.6f, Steel) },
                new[] { new Part(0, 1.7f, 0, 0.9f, 1.85f, 1.1f, Steel) },
                new[] { new Part(0.1f, 0, 0.1f, 0.6f, 0.3f, 0.7f, Steel), new Part(0.3f, 0.3f, 0.2f, 0.7f, 0.5f, 0.5f, Steel) },
                new Part[0],
            },
            [RoomType.Bedroom] = new[]
            {
                new[] { new Part(0, 0, 0, 0.95f, 0.3f, 1.3f, Wood), new Part(0.03f, 0.3f, 0.03f, 0.92f, 0.45f, 1.27f, Blue), new Part(0.15f, 0.45f, 0.08f, 0.8f, 0.55f, 0.4f, White) },
                new[] { new Part(0, 0, 0, 1.1f, 1.9f, 0.55f, Pale) },
                new[] // Crib.
                {
                    new Part(0, 0.25f, 0, 1.1f, 0.35f, 0.6f, White), new Part(0, 0.35f, 0, 0.05f, 0.85f, 0.6f, Pale), new Part(1.05f, 0, 0, 1.1f, 0.85f, 0.6f, Pale),
                    new Part(0, 0.35f, 0.55f, 1.1f, 0.42f, 0.6f, Pale), new Part(0, 0.78f, 0.55f, 1.1f, 0.85f, 0.6f, Pale), new Part(0, 0, 0, 0.05f, 0.35f, 0.6f, Pale),
                },
                new[] { new Part(0, 0, 0, 0.5f, 0.5f, 0.45f, Wood), new Part(0.17f, 0.5f, 0.15f, 0.33f, 0.8f, 0.31f, White) },
            },
            [RoomType.LivingRoom] = new[]
            {
                new[] { new Part(0, 0, 0, 1.3f, 0.42f, 0.8f, Red), new Part(0, 0.42f, 0, 1.3f, 0.85f, 0.22f, Red) },
                new[] { new Part(0, 0, 0, 1.2f, 0.45f, 0.4f, Wood), new Part(0.1f, 0.5f, 0.12f, 1.1f, 1.1f, 0.18f, Dark) },
                new[] { new Part(0, 0, 0, 1.0f, 2.0f, 0.35f, Wood), new Part(0.05f, 1.0f, 0.35f, 0.5f, 1.25f, 0.38f, Green) },
                new[] // Table still set.
                {
                    new Part(0.05f, 0.7f, 0.05f, 1.05f, 0.76f, 1.05f, Pale), new Part(0.5f, 0, 0.5f, 0.6f, 0.7f, 0.6f, Pale),
                    new Part(0.2f, 0.76f, 0.2f, 0.42f, 0.78f, 0.42f, White), new Part(0.65f, 0.76f, 0.65f, 0.87f, 0.78f, 0.87f, White),
                },
            },
            [RoomType.Kitchen] = new[]
            {
                new[] { new Part(0, 0, 0, 1.3f, 0.88f, 0.6f, White), new Part(0, 0.88f, 0, 1.3f, 0.93f, 0.62f, Dark) },
                new[] { new Part(0, 0, 0, 0.7f, 1.8f, 0.7f, White), new Part(0.6f, 0.9f, 0.7f, 0.64f, 1.5f, 0.74f, Steel) },
                new[] { new Part(0, 0, 0, 0.65f, 0.9f, 0.6f, Steel), new Part(0.08f, 0.9f, 0.1f, 0.57f, 0.92f, 0.5f, Dark), new Part(0, 1.6f, 0, 0.65f, 1.9f, 0.4f, Steel) },
                new[] { new Part(0.05f, 0.7f, 0.05f, 0.95f, 0.75f, 0.95f, Wood), new Part(0.45f, 0, 0.45f, 0.55f, 0.7f, 0.55f, Wood), new Part(0.95f, 0, 0.3f, 1.25f, 0.45f, 0.6f, Pale) },
            },
            [RoomType.Bathroom] = new[]
            {
                new[] { new Part(0, 0, 0, 1.3f, 0.12f, 0.7f, White), new Part(0, 0.12f, 0, 0.08f, 0.55f, 0.7f, White), new Part(1.22f, 0.12f, 0, 1.3f, 0.55f, 0.7f, White), new Part(0.08f, 0.12f, 0.62f, 1.22f, 0.55f, 0.7f, White) },
                new[] { new Part(0.1f, 0, 0.2f, 0.5f, 0.42f, 0.75f, White), new Part(0.1f, 0, 0, 0.5f, 0.85f, 0.2f, White) },
                new[] { new Part(0.2f, 0, 0.1f, 0.4f, 0.75f, 0.3f, White), new Part(0, 0.75f, 0, 0.6f, 0.9f, 0.45f, White), new Part(0.05f, 1.2f, 0, 0.55f, 1.8f, 0.03f, Steel) },
                new[] { new Part(0, 0, 0, 0.5f, 1.5f, 0.4f, Pale) },
            },
            [RoomType.Office] = new[]
            {
                new[] { new Part(0, 0.7f, 0, 1.3f, 0.75f, 0.7f, Wood), new Part(0, 0, 0, 0.35f, 0.7f, 0.6f, Wood), new Part(1.24f, 0, 0, 1.3f, 0.7f, 0.6f, Wood), new Part(0.45f, 0.85f, 0.15f, 1.0f, 1.2f, 0.2f, Dark), new Part(0.68f, 0.75f, 0.12f, 0.77f, 0.88f, 0.22f, Dark) },
                new[] { new Part(0, 0, 0, 0.5f, 1.3f, 0.6f, Steel), new Part(0.52f, 0, 0, 1.02f, 1.3f, 0.6f, Steel) },
                new[] { new Part(0, 0, 0, 1.1f, 2.1f, 0.35f, Pale), new Part(0.1f, 1.2f, 0.35f, 0.8f, 1.45f, 0.38f, Blue) },
                new[] { new Part(0.1f, 0, 0.1f, 0.6f, 0.4f, 0.5f, Pale), new Part(0.15f, 0.4f, 0.12f, 0.55f, 0.7f, 0.45f, Pale), new Part(0.65f, 0, 0.2f, 1.05f, 0.35f, 0.6f, Pale) },
            },
        };

        public static Color FloorColor(RoomType type)
        {
            switch (type)
            {
                case RoomType.Bedroom: return new Color(0.46f, 0.36f, 0.30f);
                case RoomType.LivingRoom: return new Color(0.44f, 0.30f, 0.20f);
                case RoomType.Kitchen: return new Color(0.62f, 0.56f, 0.44f);
                case RoomType.Bathroom: return new Color(0.48f, 0.62f, 0.66f);
                case RoomType.Office: return new Color(0.30f, 0.34f, 0.42f);
                default: return new Color(0.42f, 0.42f, 0.42f);
            }
        }
    }
}
