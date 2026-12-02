using ToTheStars.Core.Player;
using UnityEngine.InputSystem;
using PlayerInput = ToTheStars.Core.Player.PlayerInput;

namespace ToTheStars.Runtime.Player
{
    /// <summary>
    /// Sterowanie z klawiatury / myszy / pada (Input System):
    /// <list type="bullet">
    /// <item>A/D lub ←/→ (lewa gałka) — skręt,</item>
    /// <item>Shift + A/D (←/→) lub LB/RB — dash w bok (z cooldownem); sam Shift / lewy spust — podgląd dasha (hologramy),</item>
    /// <item>Spacja / LPM / przycisk A — nurkowanie w powietrzu (jedno kliknięcie, trwa do lądowania).</item>
    /// </list>
    /// Kliknięcia są wykrywane w <see cref="Poll"/> (co klatkę) i buforowane w <see cref="InputEventLatch"/>.
    /// </summary>
    public class DevicePlayerInput : IPlayerInputSource
    {
        readonly InputEventLatch latch = new InputEventLatch();

        public void Poll()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) latch.PressDive();

                bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                bool leftPressed = keyboard.aKey.wasPressedThisFrame || keyboard.leftArrowKey.wasPressedThisFrame;
                bool rightPressed = keyboard.dKey.wasPressedThisFrame || keyboard.rightArrowKey.wasPressedThisFrame;
                bool leftHeld = keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed;
                bool rightHeld = keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed;
                bool shiftPressed = keyboard.leftShiftKey.wasPressedThisFrame || keyboard.rightShiftKey.wasPressedThisFrame;

                // Shift trzymany + kliknięcie kierunku, albo kierunek trzymany + kliknięcie Shift
                if ((shift && leftPressed) || (shiftPressed && leftHeld)) latch.PressDash(-1);
                if ((shift && rightPressed) || (shiftPressed && rightHeld)) latch.PressDash(1);
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) latch.PressDive();

            var gamepad = Gamepad.current;
            if (gamepad != null)
            {
                if (gamepad.buttonSouth.wasPressedThisFrame) latch.PressDive();
                if (gamepad.leftShoulder.wasPressedThisFrame) latch.PressDash(-1);
                if (gamepad.rightShoulder.wasPressedThisFrame) latch.PressDash(1);
            }
        }

        public PlayerInput Read() => latch.Consume(ReadHorizontal());

        public bool DashPreviewHeld
        {
            get
            {
                var keyboard = Keyboard.current;
                if (keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed)) return true;
                var gamepad = Gamepad.current;
                return gamepad != null && gamepad.leftTrigger.ReadValue() > 0.5f;
            }
        }

        static float ReadHorizontal()
        {
            float horizontal = 0f;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) horizontal -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) horizontal += 1f;
            }

            var gamepad = Gamepad.current;
            if (gamepad != null) horizontal += gamepad.leftStick.x.ReadValue();
            return horizontal;
        }
    }
}
