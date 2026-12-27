using Rescuer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rescuer.Game
{
    /// <summary>Keyboard + mouse and gamepad. Platform is still undecided, so both work at once.</summary>
    [RequireComponent(typeof(DroneController))]
    public class DronePlayerInput : MonoBehaviour
    {
        const string Help =
            "WASD mover   Mouse olhar   Espaço / Shift subir / descer   R reiniciar   Esc soltar mouse\n" +
            "Controle: analógicos mover / olhar   RT / LT subir / descer   Start reiniciar";

        DroneController drone;

        void Awake() => drone = GetComponent<DroneController>();

        void OnDisable()
        {
            drone.Command = default;
            Cursor.lockState = CursorLockMode.None;
        }

        void Update()
        {
            var command = new DroneCommand();
            bool respawn = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                command.Right = Axis(keyboard.dKey.isPressed, keyboard.aKey.isPressed);
                command.Forward = Axis(keyboard.wKey.isPressed, keyboard.sKey.isPressed);
                command.Up = Axis(keyboard.spaceKey.isPressed, keyboard.leftShiftKey.isPressed);
                respawn = keyboard.rKey.wasPressedThisFrame;
                if (keyboard.escapeKey.wasPressedThisFrame) Cursor.lockState = CursorLockMode.None;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 look = mouse.delta.ReadValue() * drone.Config.mouseSensitivity;
                    drone.Look(look.x, -look.y);
                }
                else if (mouse.leftButton.wasPressedThisFrame)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                }
            }

            var pad = Gamepad.current;
            if (pad != null)
            {
                Vector2 move = pad.leftStick.ReadValue();
                command.Right += move.x;
                command.Forward += move.y;
                command.Up += pad.rightTrigger.ReadValue() - pad.leftTrigger.ReadValue();
                Vector2 look = pad.rightStick.ReadValue() * (drone.Config.stickLookSpeed * Time.deltaTime);
                drone.Look(look.x, -look.y);
                respawn |= pad.startButton.wasPressedThisFrame;
            }

            drone.Command = command;
            if (respawn) drone.Respawn();
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);

        void OnGUI()
        {
            string text = Cursor.lockState == CursorLockMode.Locked ? Help : "Clique para pilotar\n" + Help;
            GUI.Box(new Rect(12, 8, 580, 58), text);
        }
    }
}
