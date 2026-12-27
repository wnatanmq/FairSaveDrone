using Rescuer.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rescuer.Game
{
    /// <summary>Keyboard + mouse and gamepad. Platform is still undecided, so both work at once.</summary>
    [RequireComponent(typeof(DroneController))]
    public class DronePlayerInput : MonoBehaviour
    {
        DroneController drone;

        void Awake() => drone = GetComponent<DroneController>();

        // The cursor stays locked, so restarting the scene does not ask for another click.
        void OnDisable() => drone.Command = default;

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
                command.Confirm = keyboard.fKey.isPressed;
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
                command.Confirm |= pad.buttonWest.isPressed;
                Vector2 look = pad.rightStick.ReadValue() * (drone.Config.stickLookSpeed * Time.deltaTime);
                drone.Look(look.x, -look.y);
                respawn |= pad.startButton.wasPressedThisFrame;
            }

            drone.Command = command;
            if (respawn && CareerSession.Mission == null) drone.Respawn(); // A shift counts: no second try.
        }

        static float Axis(bool positive, bool negative) => (positive ? 1f : 0f) - (negative ? 1f : 0f);
    }
}
