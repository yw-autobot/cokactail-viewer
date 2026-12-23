using System.Collections.Generic;
using System.Linq;

namespace CokacRemoteViewer
{
    /// <summary>One key event for the page, in the terms of KeyboardEvent.</summary>
    struct KeyMessage
    {
        public bool Down, Repeat, Alt, Ctrl, Meta, Shift;
        public string Code, Key;
        public int VirtualKey;
    }

    /// <summary>
    /// Decides for every key whether Windows may see it or it goes to the host. No Windows
    /// calls in here, so Tests can run the rules.
    ///
    /// While armed, every key is taken: sent if the host has a name for it, dropped if not.
    /// The exception is Ctrl+Alt+Shift+Esc, which gives the keyboard back to this PC.
    /// </summary>
    sealed class KeyRouter
    {
        const int Hangul = 0x15, Hanja = 0x19, Escape = 0x1B;

        /// <summary>Keys taken from Windows and still held, by virtual key.</summary>
        readonly Dictionary<int, string?> held = new Dictionary<int, string?>();
        /// <summary>Keys that were down before arming. Windows saw the press, so it must see the release.</summary>
        readonly HashSet<int> foreign = new HashSet<int>();

        public bool Armed { get; private set; }

        public void Arm(IEnumerable<int> alreadyDown)
        {
            foreign.Clear();
            foreign.UnionWith(alreadyDown);
            Armed = true;
        }

        /// <summary>Stops taking keys and returns the releases of all keys the host still holds.</summary>
        public List<KeyMessage> Disarm()
        {
            Armed = false;
            return ReleaseAll();
        }

        public List<KeyMessage> ReleaseAll()
        {
            var releases = new List<KeyMessage>();
            foreach (var vk in new List<int>(held.Keys))
            {
                var code = held[vk];
                held.Remove(vk);
                if (code != null) releases.Add(Message(vk, code, false, false));
            }
            return releases;
        }

        /// <returns>True if the key was taken and Windows must not see it.</returns>
        public bool Route(int vk, int scan, bool extended, bool down, List<KeyMessage> send, out bool release)
        {
            release = false;
            if (!Armed) return false;
            if (foreign.Contains(vk))
            {
                if (!down) foreign.Remove(vk);
                return false;
            }
            // The Ctrl that Windows makes up in front of AltGr is not a key.
            if (scan == 0x21D) return true;

            if (!down)
            {
                if (!held.TryGetValue(vk, out var heldCode)) return vk == Hangul || vk == Hanja;
                held.Remove(vk);
                if (heldCode != null) send.Add(Message(vk, heldCode, false, false));
                return true;
            }

            if (vk == Escape && Holds("Control") && Holds("Alt") && Holds("Shift"))
            {
                held[vk] = null;
                release = true;
                return true;
            }
            KeyMap.Codes.TryGetValue(extended ? 0xE000 | scan : scan, out var code);
            bool repeat = held.ContainsKey(vk);
            // Korean keyboards may report only presses of the Hangul and Hanja keys.
            bool pressOnly = scan == 0xF1 || scan == 0xF2;
            if (!pressOnly) held[vk] = code;
            if (code == null) return true;
            send.Add(Message(vk, code, true, repeat));
            if (pressOnly) send.Add(Message(vk, code, false, false));
            return true;
        }

        /// <summary>The Hangul and Hanja keys sit on the right Alt and Ctrl of a Korean keyboard, but are not modifiers.</summary>
        bool Holds(string modifier) => held.Any(key => key.Key != Hangul && key.Key != Hanja
            && (key.Value == modifier + "Left" || key.Value == modifier + "Right"));

        KeyMessage Message(int vk, string code, bool down, bool repeat) => new KeyMessage
        {
            Down = down,
            Repeat = repeat,
            Alt = Holds("Alt"),
            Ctrl = Holds("Control"),
            Meta = Holds("Meta"),
            Shift = Holds("Shift"),
            Code = code,
            Key = KeyName(vk, code),
            // Left and right modifiers share one keyCode in the browser.
            VirtualKey = vk >= 0xA0 && vk <= 0xA5 ? 0x10 + (vk - 0xA0) / 2 : vk,
        };

        /// <summary>KeyboardEvent.key. The page goes by code; it reads key only for Escape and Hangul.</summary>
        static string KeyName(int vk, string code)
        {
            if (vk == Hangul) return "HangulMode";
            if (vk == Hanja) return "HanjaMode";
            if (code.StartsWith("Key")) return code.Substring(3).ToLowerInvariant();
            if (code.StartsWith("Digit")) return code.Substring(5);
            foreach (var modifier in new[] { "Control", "Shift", "Alt", "Meta" })
                if (code.StartsWith(modifier)) return modifier;
            return code == "NumpadEnter" ? "Enter" : code == "Space" ? " " : code;
        }
    }
}
