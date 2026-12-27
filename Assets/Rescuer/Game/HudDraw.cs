using UnityEngine;

namespace Rescuer.Game
{
    /// <summary>Shared look of the prototype overlay. Layouts assume a 720-pixel-high screen and are scaled.</summary>
    static class HudDraw
    {
        public static readonly Color Good = new Color(0.9f, 0.95f, 0.9f);
        public static readonly Color Warn = new Color(1f, 0.75f, 0.2f);
        public static readonly Color Bad = new Color(1f, 0.25f, 0.2f);
        public static readonly Color Back = new Color(0f, 0f, 0f, 0.5f);

        public static GUIStyle Small { get; private set; }
        public static GUIStyle Centered { get; private set; }
        public static GUIStyle Large { get; private set; }

        /// <summary>Call first in OnGUI. Returns the width of the scaled screen.</summary>
        public static float Begin()
        {
            if (Small == null)
            {
                Small = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = false };
                Centered = new GUIStyle(Small) { fontSize = 20, alignment = TextAnchor.MiddleCenter };
                Large = new GUIStyle(Centered) { fontSize = 28, fontStyle = FontStyle.Bold };
            }
            float scale = Screen.height / 720f;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            return Screen.width / scale;
        }

        public static void Fill(Rect rect, Color color)
        {
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = Color.white;
        }

        public static void Text(Rect rect, string text, Color color, GUIStyle style)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.Label(new Rect(rect.x + 1.5f, rect.y + 1.5f, rect.width, rect.height), text, style);
            GUI.color = color;
            GUI.Label(rect, text, style);
            GUI.color = Color.white;
        }
    }
}
