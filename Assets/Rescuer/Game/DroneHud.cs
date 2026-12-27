using System;
using Rescuer.Core;
using UnityEngine;
using static Rescuer.Game.HudDraw;

namespace Rescuer.Game
{
    /// <summary>Prototype overlay in the style of a body camera: recording stamp, battery and the four rotors.</summary>
    [RequireComponent(typeof(DroneController))]
    public class DroneHud : MonoBehaviour
    {
        const string Help =
            "WASD mover   Mouse olhar   Espaço / Shift subir / descer   F confirmar   R reiniciar   Esc soltar mouse\n" +
            "Controle: analógicos mover / olhar   RT / LT subir / descer   X confirmar   Start reiniciar";

        DroneController drone;
        float recordingStart;

        void Awake()
        {
            drone = GetComponent<DroneController>();
            recordingStart = Time.time;
        }

        void OnGUI()
        {
            float width = Begin();
            var condition = drone.Condition;

            var elapsed = TimeSpan.FromSeconds(Time.time - recordingStart);
            if (Time.time % 1f < 0.6f) Fill(new Rect(width - 250, 27, 10, 10), Bad);
            Text(new Rect(width - 232, 20, 220, 24), $"REC  {elapsed:hh\\:mm\\:ss}  DRONE-01", Good, Small);
            Text(new Rect(width - 232, 42, 220, 24), DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"), Good, Small);

            float battery = condition.Battery;
            Color batteryColor = battery > 50f ? Good : battery > 20f ? Warn : Bad;
            bool blink = battery <= 20f && !condition.IsDown && Time.time % 0.6f < 0.25f;
            Fill(new Rect(24, 676, 164, 18), Back);
            if (!blink) Fill(new Rect(26, 678, 160 * battery / 100f, 14), batteryColor);
            Text(new Rect(24, 650, 200, 24), $"BATERIA {Mathf.CeilToInt(battery)}%", batteryColor, Small);

            DrawRotors(new Vector2(width - 80, 640), condition);

            if (condition.IsDown)
                Text(new Rect(0, 310, width, 80), "SEM BATERIA\nR / Start para reiniciar", Bad, Large);
            else if (Cursor.lockState != CursorLockMode.Locked)
                Text(new Rect(24, 20, 900, 70), "Clique para pilotar\n" + Help, Good, Small);
        }

        void DrawRotors(Vector2 center, DroneCondition condition)
        {
            Fill(new Rect(center.x - 8, center.y - 8, 16, 16), Good);
            for (int i = 0; i < DroneCondition.RotorCount; i++)
            {
                float health = condition.Rotor(i);
                var at = center + new Vector2(i % 2 == 0 ? -28 : 28, i < 2 ? -28 : 28);
                Fill(new Rect(at.x - 15, at.y - 15, 30, 30), Back);
                Fill(new Rect(at.x - 13, at.y + 13 - 26 * health, 26, 26 * health), health > 0.6f ? Good : health > 0.3f ? Warn : Bad);
            }
        }
    }
}
