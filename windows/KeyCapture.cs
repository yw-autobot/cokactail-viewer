using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CokacRemoteViewer
{
    /// <summary>
    /// Takes the keyboard from Windows with a low-level hook. The hook exists only while
    /// capturing, so keys typed in other apps never pass through this process.
    /// </summary>
    sealed class KeyCapture : IDisposable
    {
        const int WH_KEYBOARD_LL = 13, WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
        const int LLKHF_EXTENDED = 0x01, MAPVK_VK_TO_VSC_EX = 4;
        const uint EVENT_SYSTEM_DESKTOPSWITCH = 0x20;

        readonly KeyRouter router = new KeyRouter();
        readonly Action<KeyMessage> send;
        readonly Action release;
        // Fields, so the delegates outlive the hooks that call them.
        readonly HookProc hookProc;
        readonly WinEventProc desktopProc;
        readonly IntPtr desktopHook;
        IntPtr hook;

        /// <param name="send">Called for every key that goes to the host. Runs inside the hook: must return at once.</param>
        /// <param name="release">Called when the user presses the release chord. Same rule.</param>
        public KeyCapture(Action<KeyMessage> send, Action release)
        {
            this.send = send;
            this.release = release;
            hookProc = OnKey;
            // Ctrl+Alt+Del, a UAC prompt and the lock screen are on another desktop, where key
            // releases do not reach the hook: let go of everything on the host.
            desktopProc = (a, b, c, d, e, f, g) => SendAll(router.ReleaseAll());
            desktopHook = SetWinEventHook(EVENT_SYSTEM_DESKTOPSWITCH, EVENT_SYSTEM_DESKTOPSWITCH,
                IntPtr.Zero, desktopProc, 0, 0, 0);
        }

        public bool Armed => hook != IntPtr.Zero;

        public void SetArmed(bool armed)
        {
            if (armed == Armed) return;
            if (armed)
            {
                var down = new List<int>();
                for (int vk = 0x08; vk < 0xFF; vk++)
                    if (GetAsyncKeyState(vk) < 0) down.Add(vk);
                hook = SetWindowsHookEx(WH_KEYBOARD_LL, hookProc, GetModuleHandle(null), 0);
                if (hook == IntPtr.Zero) throw new Win32Exception();
                router.Arm(down);
            }
            else
            {
                UnhookWindowsHookEx(hook);
                hook = IntPtr.Zero;
                SendAll(router.Disarm());
            }
        }

        IntPtr OnKey(int code, IntPtr message, ref KeyInfo key)
        {
            if (code == 0)
            {
                bool down = (int)message == WM_KEYDOWN || (int)message == WM_SYSKEYDOWN;
                int scan = key.scanCode;
                bool extended = (key.flags & LLKHF_EXTENDED) != 0;
                if (scan == 0) // typed by a program that gives no scan code
                {
                    int mapped = MapVirtualKey(key.vkCode, MAPVK_VK_TO_VSC_EX);
                    scan = mapped & 0xFF;
                    extended = (mapped & 0xFF00) != 0;
                }
                var messages = new List<KeyMessage>();
                bool taken = router.Route(key.vkCode, scan, extended, down, messages, out bool released);
                SendAll(messages);
                if (released) release();
                if (taken) return (IntPtr)1;
            }
            return CallNextHookEx(IntPtr.Zero, code, message, ref key);
        }

        void SendAll(List<KeyMessage> messages)
        {
            foreach (var message in messages) send(message);
        }

        public void Dispose()
        {
            SetArmed(false);
            UnhookWinEvent(desktopHook);
        }

        [StructLayout(LayoutKind.Sequential)]
        struct KeyInfo
        {
            public int vkCode, scanCode, flags, time;
            public IntPtr extraInfo;
        }

        delegate IntPtr HookProc(int code, IntPtr message, ref KeyInfo key);
        delegate void WinEventProc(IntPtr hook, uint evt, IntPtr window, int obj, int child, uint thread, uint time);

        [DllImport("user32.dll", SetLastError = true)]
        static extern IntPtr SetWindowsHookEx(int id, HookProc proc, IntPtr module, uint thread);
        [DllImport("user32.dll")]
        static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, ref KeyInfo key);
        [DllImport("user32.dll")]
        static extern IntPtr SetWinEventHook(uint min, uint max, IntPtr module, WinEventProc proc, uint process, uint thread, uint flags);
        [DllImport("user32.dll")]
        static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll", EntryPoint = "MapVirtualKeyW")]
        static extern int MapVirtualKey(int code, int type);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        static extern IntPtr GetModuleHandle(string? name);
    }
}
