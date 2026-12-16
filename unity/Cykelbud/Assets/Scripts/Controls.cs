using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#endif

namespace Cykelbud
{
    public enum PadStyle { Xbox, PlayStation, Keyboard }

    /// <summary>Bir oyuncunun kontrolleri: Xbox/PS kolu ya da klavye.</summary>
    public abstract class Controls
    {
        public abstract Vector2 Move { get; }
        public abstract bool Sprint { get; }
        public abstract bool Brake { get; }
        public abstract bool BellPressed { get; }
        public abstract bool PausePressed { get; }
        public abstract bool LangPressed { get; }
        public abstract bool ConfirmPressed { get; }
        public abstract bool BackPressed { get; }
        public abstract PadStyle Style { get; }
        public abstract object Device { get; }

        // Tuş adları kolun türüne göre otomatik değişir.
        public string Glyph(string action)
        {
            switch (Style)
            {
                case PadStyle.PlayStation:
                    switch (action)
                    {
                        case "sprint": case "confirm": return "Cross";
                        case "brake": case "back": return "Circle";
                        case "bell": return "Square";
                        case "pause": return "OPTIONS";
                        case "lang": return "SHARE";
                    }
                    break;
                case PadStyle.Keyboard:
                    switch (action)
                    {
                        case "sprint": return "Shift";
                        case "confirm": return "Enter";
                        case "brake": return "Ctrl";
                        case "back": return "Esc";
                        case "bell": return "Space";
                        case "pause": return "Esc";
                        case "lang": return "Tab";
                    }
                    break;
                default:
                    switch (action)
                    {
                        case "sprint": case "confirm": return "A";
                        case "brake": case "back": return "B";
                        case "bell": return "X";
                        case "pause": return "MENU";
                        case "lang": return "VIEW";
                    }
                    break;
            }
            return action;
        }
    }

#if ENABLE_INPUT_SYSTEM
    public class PadControls : Controls
    {
        readonly Gamepad pad;
        public PadControls(Gamepad pad) { this.pad = pad; }

        public override Vector2 Move
        {
            get
            {
                var v = pad.leftStick.ReadValue();
                var d = pad.dpad.ReadValue();
                if (d.sqrMagnitude > v.sqrMagnitude) v = d;
                return Vector2.ClampMagnitude(v, 1f);
            }
        }
        public override bool Sprint => pad.buttonSouth.isPressed || pad.rightTrigger.ReadValue() > 0.5f;
        public override bool Brake => pad.buttonEast.isPressed || pad.leftTrigger.ReadValue() > 0.5f;
        public override bool BellPressed => pad.buttonWest.wasPressedThisFrame;
        public override bool PausePressed => pad.startButton.wasPressedThisFrame;
        public override bool LangPressed => pad.selectButton.wasPressedThisFrame;
        public override bool ConfirmPressed => pad.buttonSouth.wasPressedThisFrame;
        public override bool BackPressed => pad.buttonEast.wasPressedThisFrame;
        public override PadStyle Style => pad is DualShockGamepad ? PadStyle.PlayStation : PadStyle.Xbox;
        public override object Device => pad;

        public static bool WantsToJoin(Gamepad g) => g.startButton.wasPressedThisFrame || g.buttonSouth.wasPressedThisFrame;
    }

    public class KeyControls : Controls
    {
        static Keyboard K => Keyboard.current;

        public override Vector2 Move
        {
            get
            {
                if (K == null) return Vector2.zero;
                var v = Vector2.zero;
                if (K.wKey.isPressed || K.upArrowKey.isPressed) v.y += 1;
                if (K.sKey.isPressed || K.downArrowKey.isPressed) v.y -= 1;
                if (K.dKey.isPressed || K.rightArrowKey.isPressed) v.x += 1;
                if (K.aKey.isPressed || K.leftArrowKey.isPressed) v.x -= 1;
                return v.normalized;
            }
        }
        public override bool Sprint => K != null && (K.leftShiftKey.isPressed || K.rightShiftKey.isPressed);
        public override bool Brake => K != null && (K.leftCtrlKey.isPressed || K.rightCtrlKey.isPressed);
        public override bool BellPressed => K != null && K.spaceKey.wasPressedThisFrame;
        public override bool PausePressed => K != null && K.escapeKey.wasPressedThisFrame;
        public override bool LangPressed => K != null && K.tabKey.wasPressedThisFrame;
        public override bool ConfirmPressed => K != null && (K.enterKey.wasPressedThisFrame || K.numpadEnterKey.wasPressedThisFrame);
        public override bool BackPressed => K != null && K.escapeKey.wasPressedThisFrame;
        public override PadStyle Style => PadStyle.Keyboard;
        public override object Device => K;

        public static bool WantsToJoin() => Keyboard.current != null &&
            (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
    }
#else
    // Yedek: Unity'de "Active Input Handling" eski sisteme ayarlıysa sadece klavye çalışır.
    public class KeyControls : Controls
    {
        public override Vector2 Move => new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")).normalized;
        public override bool Sprint => Input.GetKey(KeyCode.LeftShift);
        public override bool Brake => Input.GetKey(KeyCode.LeftControl);
        public override bool BellPressed => Input.GetKeyDown(KeyCode.Space);
        public override bool PausePressed => Input.GetKeyDown(KeyCode.Escape);
        public override bool LangPressed => Input.GetKeyDown(KeyCode.Tab);
        public override bool ConfirmPressed => Input.GetKeyDown(KeyCode.Return);
        public override bool BackPressed => Input.GetKeyDown(KeyCode.Escape);
        public override PadStyle Style => PadStyle.Keyboard;
        public override object Device => "keyboard";
        public static bool WantsToJoin() => Input.GetKeyDown(KeyCode.Return);
    }
#endif
}
