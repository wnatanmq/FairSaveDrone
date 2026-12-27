using System;
using Rescuer.Core;
using UnityEngine;
using static Rescuer.Game.HudDraw;

namespace Rescuer.Game
{
    /// <summary>Objective, victim prompt and maintenance status.</summary>
    [RequireComponent(typeof(RescueMissionController))]
    public class MissionHud : MonoBehaviour
    {
        RescueMissionController controller;

        void Awake() => controller = GetComponent<RescueMissionController>();

        void OnGUI()
        {
            float width = Begin();
            var condition = controller.Drone.Condition;
            if (condition.IsDown) return;

            var mission = controller.Mission;
            if (mission.Phase == RescuePhase.Completed)
            {
                var time = TimeSpan.FromSeconds(mission.Elapsed);
                Text(new Rect(0, 240, width, 80), $"MISSÃO CUMPRIDA em {time:mm\\:ss}\nR / Start para jogar de novo", Good, Large);
            }
            else
            {
                float distance = Vector3.Distance(controller.Drone.transform.position, controller.Base.transform.position);
                string objective = mission.Phase == RescuePhase.Searching
                    ? "Encontre a vítima: siga as batidas"
                    : $"Vítima confirmada. Pouse na base ({distance:0} m)";
                Text(new Rect(0, 84, width, 30), objective, mission.Phase == RescuePhase.Searching ? Good : Warn, Centered);
            }

            if (mission.Phase == RescuePhase.Searching && controller.VictimInView) DrawScan(width / 2f, mission.ScanProgress);
            if (controller.Base.DroneLanded)
                Text(new Rect(0, 600, width, 30), controller.Base.Working ? "Recarregando e consertando..." : "Drone pronto", Good, Centered);
        }

        void DrawScan(float x, float progress)
        {
            Color color = controller.CanScan ? Warn : Good;
            const float half = 60f, arm = 18f, thick = 3f;
            foreach (int sx in new[] { -1, 1 })
                foreach (int sy in new[] { -1, 1 })
                {
                    float cx = x + sx * half, cy = 360 + sy * half;
                    Fill(new Rect(sx < 0 ? cx : cx - arm, cy - thick / 2f, arm, thick), color);
                    Fill(new Rect(cx - thick / 2f, sy < 0 ? cy : cy - arm, thick, arm), color);
                }

            Text(new Rect(x - 250, 430, 500, 30), controller.CanScan ? "Segure F / X para confirmar" : "Chegue mais perto", color, Centered);
            if (progress <= 0f) return;
            Fill(new Rect(x - 80, 466, 160, 10), Back);
            Fill(new Rect(x - 80, 466, 160 * progress, 10), color);
        }
    }
}
