using System;
using System.Text;
using Rescuer.Core;
using UnityEngine;
using static Rescuer.Game.HudDraw;

namespace Rescuer.Game
{
    /// <summary>Objective, victims, prompts and the final report.</summary>
    [RequireComponent(typeof(RescueMissionController))]
    public class MissionHud : MonoBehaviour
    {
        RescueMissionController controller;
        CareerMission career;

        void Awake()
        {
            controller = GetComponent<RescueMissionController>();
            career = GetComponent<CareerMission>();
        }

        void OnGUI()
        {
            float width = Begin();
            var mission = controller.Mission;
            if (mission.Phase == RescuePhase.Completed)
            {
                DrawReport(width, mission);
                return;
            }

            bool searching = mission.Phase == RescuePhase.Searching;
            float distance = Vector3.Distance(controller.Drone.transform.position, controller.Base.transform.position);
            string objective = !searching ? $"Pouse na base ({distance:0} m)"
                : mission.VictimCount == 1 ? "Encontre a vítima: siga as batidas" : "Encontre as vítimas: siga as batidas";
            Text(new Rect(0, 84, width, 30), objective, searching ? Good : Warn, Centered);
            if (mission.Elapsed - mission.LastLossAt < 5f)
                Text(new Rect(0, 114, width, 30), "O sinal de uma vítima se perdeu.", Good, Centered);

            if (controller.Building != null)
            {
                DrawVictims(mission);
                var clock = controller.Building.Aftershocks != null ? controller.Building.Aftershocks.Clock : null;
                if (clock != null && clock.Warning) Text(new Rect(0, 144, width, 40), "RÉPLICA!", Bad, Large);
                else if (clock != null && clock.SinceStrike < 6f)
                    Text(new Rect(0, 144, width, 30), "Passagens desabaram e outras se abriram", Warn, Centered);
            }
            if (controller.VictimInView >= 0) DrawScan(width / 2f, mission.HoldProgress);
            if (controller.Base.DroneLanded) DrawBase(width, mission, searching);
        }

        void DrawVictims(RescueMission mission)
        {
            int floor = Mathf.FloorToInt(controller.Drone.transform.position.y / BuildingBuilder.FloorHeight) + 1;
            Text(new Rect(24, 112, 400, 24), $"DRONE: {floor}º ANDAR", Good, Small);
            for (int i = 0; i < mission.VictimCount; i++)
            {
                var victim = controller.Victims[i];
                var status = mission.Status(i);
                bool waiting = status == VictimStatus.Waiting;
                string state = waiting ? $"{Name(victim.Severity)}  {Clock(mission.TimeLeft(i))}" : StatusName(status);
                Color color = !waiting ? new Color(0.65f, 0.7f, 0.68f)
                    : mission.TimeLeft(i) < 30f ? Bad : victim.Severity == Severity.Critical ? Warn : Good;
                Text(new Rect(24, 138 + 22 * i, 400, 24), $"{victim.Floor + 1}º andar   {state}", color, Small);
            }
        }

        void DrawBase(float width, RescueMission mission, bool searching)
        {
            Text(new Rect(0, 560, width, 30), controller.Base.Working ? "Recarregando e consertando..." : "Drone pronto", Good, Centered);
            if (!searching || controller.VictimInView >= 0) return;
            Text(new Rect(0, 590, width, 30), "Segure F / X para encerrar a missão", Good, Centered);
            Bar(width / 2f, 624, mission.HoldProgress, Good);
        }

        void DrawReport(float width, RescueMission mission)
        {
            int marked = mission.Count(VictimStatus.Marked), total = mission.VictimCount;
            string title = mission.DroneLost ? "DRONE SEM BATERIA" : marked == total ? "MISSÃO CUMPRIDA" : "MISSÃO ENCERRADA";
            var report = new StringBuilder();
            report.AppendLine($"Vítimas localizadas: {marked} de {total}     Tempo: {Clock(mission.Elapsed)}");
            if (controller.Building != null)
            {
                for (int i = 0; i < total; i++)
                    report.AppendLine($"{controller.Victims[i].Floor + 1}º andar: {StatusName(mission.Status(i))}");
                if (career != null && career.Active) AppendPayslip(report, career.Payslip);
                else report.Append($"Prédio nº {controller.Building.Plan.Seed}\n\nR / Start: mesmo prédio     N / Select: outro prédio");
            }
            else report.Append("\nR / Start: jogar de novo");

            Fill(new Rect(width / 2f - 330, 220, 660, 270), new Color(0f, 0f, 0f, 0.65f));
            Text(new Rect(0, 236, width, 40), title, mission.DroneLost ? Bad : Good, Large);
            Text(new Rect(0, 280, width, 200), report.ToString(), Good, Centered);
        }

        static void AppendPayslip(StringBuilder report, Payslip slip)
        {
            if (slip == null) return;
            if (slip.Salary == 0) report.Append("\nNinguém localizado: plantão sem pagamento");
            else report.Append($"\nSalário {Money.Format(slip.Salary)}   Vítimas {Money.Format(slip.VictimBonus)}");
            if (slip.DroneRecovery > 0) report.Append($"   Recuperar drone {Money.Format(-slip.DroneRecovery)}");
            report.Append("\n\nEnter / A: voltar à central");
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
            Bar(x, 466, progress, color);
        }

        static void Bar(float x, float y, float progress, Color color)
        {
            if (progress <= 0f) return;
            Fill(new Rect(x - 80, y, 160, 10), Back);
            Fill(new Rect(x - 80, y, 160 * progress, 10), color);
        }

        static string Clock(float seconds) => TimeSpan.FromSeconds(Mathf.CeilToInt(seconds)).ToString(@"m\:ss");

        static string Name(Severity severity) =>
            severity == Severity.Critical ? "CRÍTICO" : severity == Severity.Serious ? "GRAVE" : "ESTÁVEL";

        static string StatusName(VictimStatus status) =>
            status == VictimStatus.Marked ? "equipe a caminho" : status == VictimStatus.Lost ? "sinal perdido" : "não localizada";
    }
}
