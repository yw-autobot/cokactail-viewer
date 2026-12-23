using System.Collections.Generic;

namespace CokacRemoteViewer
{
    /// <summary>
    /// Scan codes (set 1, 0xE000 added for extended keys) to the W3C KeyboardEvent.code
    /// values the web viewer sends to the host. By scan code, so it does not depend on the
    /// keyboard layout of this PC.
    /// </summary>
    static class KeyMap
    {
        public static readonly Dictionary<int, string> Codes = Build();

        static Dictionary<int, string> Build()
        {
            var map = new Dictionary<int, string>();
            void Row(int first, string names)
            {
                foreach (var name in names.Split(' ')) map[first++] = name;
            }
            Row(0x01, "Escape Digit1 Digit2 Digit3 Digit4 Digit5 Digit6 Digit7 Digit8 Digit9 Digit0 Minus Equal Backspace");
            Row(0x0F, "Tab KeyQ KeyW KeyE KeyR KeyT KeyY KeyU KeyI KeyO KeyP BracketLeft BracketRight Enter");
            Row(0x1D, "ControlLeft KeyA KeyS KeyD KeyF KeyG KeyH KeyJ KeyK KeyL Semicolon Quote Backquote");
            Row(0x2A, "ShiftLeft Backslash KeyZ KeyX KeyC KeyV KeyB KeyN KeyM Comma Period Slash ShiftRight");
            Row(0x37, "NumpadMultiply AltLeft Space CapsLock F1 F2 F3 F4 F5 F6 F7 F8 F9 F10 Pause ScrollLock");
            Row(0x47, "Numpad7 Numpad8 Numpad9 NumpadSubtract Numpad4 Numpad5 Numpad6 NumpadAdd");
            Row(0x4F, "Numpad1 Numpad2 Numpad3 Numpad0 NumpadDecimal PrintScreen"); // 0x54: Alt+PrintScreen
            Row(0x56, "IntlBackslash F11 F12 NumpadEqual");
            Row(0x64, "F13 F14 F15 F16 F17 F18 F19 F20 F21 F22 F23");
            Row(0x70, "KanaMode Lang2 Lang1 IntlRo");
            map[0x76] = "F24";
            map[0x79] = "Convert";
            map[0x7B] = "NonConvert";
            map[0x7D] = "IntlYen";
            map[0x7E] = "NumpadComma";
            map[0xF1] = "Lang2";
            map[0xF2] = "Lang1";

            map[0xE01C] = "NumpadEnter";
            map[0xE01D] = "ControlRight";
            map[0xE035] = "NumpadDivide";
            map[0xE036] = "ShiftRight"; // the hook marks right Shift as extended
            map[0xE037] = "PrintScreen";
            map[0xE038] = "AltRight";
            map[0xE045] = "NumLock";
            map[0xE046] = "Pause"; // Ctrl+Pause
            Row(0xE047, "Home ArrowUp PageUp");
            map[0xE04B] = "ArrowLeft";
            map[0xE04D] = "ArrowRight";
            Row(0xE04F, "End ArrowDown PageDown Insert Delete");
            Row(0xE05B, "MetaLeft MetaRight ContextMenu");
            map[0xE010] = "MediaTrackPrevious";
            map[0xE019] = "MediaTrackNext";
            map[0xE020] = "AudioVolumeMute";
            map[0xE022] = "MediaPlayPause";
            map[0xE024] = "MediaStop";
            map[0xE02E] = "AudioVolumeDown";
            map[0xE030] = "AudioVolumeUp";
            return map;
        }
    }
}
