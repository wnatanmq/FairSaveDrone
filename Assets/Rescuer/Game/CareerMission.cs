using Rescuer.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Rescuer.Game
{
    /// <summary>
    /// Sets up the building for the mission picked on the map, pays the shift and goes back.
    /// Does nothing when the scene is opened on its own.
    /// </summary>
    [DefaultExecutionOrder(-200)] // Before the building is generated.
    public class CareerMission : MonoBehaviour
    {
        [SerializeField] RescueMissionController mission;
        [SerializeField] BuildingBuilder building;
        [SerializeField] Aftershocks aftershocks;

        public bool Active { get; private set; }
        /// <summary>Null until the mission is over.</summary>
        public Payslip Payslip { get; private set; }

        void Awake()
        {
            var open = CareerSession.Mission;
            Active = open != null && CareerSession.Career != null;
            if (!Active) return;

            int risk = City.Find(open.place).Risk;
            building.Configure(open.seed, risk == 1 ? 1.15f : risk == 2 ? 1f : 0.85f);
            aftershocks.Spec = risk == 1
                ? new AftershockSpec { firstMin = 50f, firstMax = 65f, intervalMin = 55f, intervalMax = 75f, closed = 3 }
                : risk == 2 ? new AftershockSpec()
                : new AftershockSpec { firstMin = 28f, firstMax = 40f, intervalMin = 32f, intervalMax = 48f, closed = 5 };
            mission.Drone.DrainScale = 1f / (1f + CareerSession.Career.BatteryBonus(open.place));
            Cursor.lockState = CursorLockMode.Locked;
        }

        void Update()
        {
            if (!Active || mission.Mission.Phase != RescuePhase.Completed) return;
            if (Payslip == null)
            {
                // Saved right away, so closing the game does not undo a bad shift.
                Payslip = CareerSession.Career.FinishMission(CareerSession.Mission.place,
                    mission.Mission.Count(VictimStatus.Marked), mission.Mission.DroneLost);
                SaveStore.Write(CareerSession.Career.Save);
                return;
            }
            var keyboard = Keyboard.current;
            var pad = Gamepad.current;
            if ((keyboard != null && keyboard.enterKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame)) ReturnToMap();
        }

        public void ReturnToMap()
        {
            CareerSession.Mission = null;
            SceneManager.LoadScene(CareerSession.MapScene);
        }
    }
}
