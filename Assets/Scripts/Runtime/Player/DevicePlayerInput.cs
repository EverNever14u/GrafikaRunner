using UnityEngine.InputSystem;
using PlayerInput = ToTheStars.Core.Player.PlayerInput;

namespace ToTheStars.Runtime.Player
{
    /// <summary>
    /// Sterowanie z klawiatury / myszy / pada (Input System):
    /// A/D lub ←/→ (lewa gałka) — w bok; Spacja / LPM / przycisk A — docisk.
    /// </summary>
    public class DevicePlayerInput : IPlayerInputSource
    {
        public PlayerInput Read()
        {
            float horizontal = 0f;
            bool dive = false;

            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
                dive |= keyboard.spaceKey.isPressed;
            }

            var mouse = Mouse.current;
            if (mouse != null) dive |= mouse.leftButton.isPressed;

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                horizontal += gamepad.leftStick.x.ReadValue();
                dive |= gamepad.buttonSouth.isPressed || gamepad.rightTrigger.isPressed;
            }

            return new PlayerInput(horizontal, dive);
        }
    }
}
