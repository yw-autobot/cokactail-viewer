using System;
using System.Collections.Generic;
using System.Linq;
using CokacRemoteViewer;

static class Tests
{
    static int failures;

    static void Check(string what, object? expected, object? actual)
    {
        if (Equals(expected, actual)) return;
        failures++;
        Console.WriteLine($"FAIL {what}: expected {expected}, got {actual}");
    }

    /// <summary>Routes one key and describes the outcome, for example "taken +ControlLeft".</summary>
    static string Press(KeyRouter router, int vk, int scan, bool down, bool extended = false)
    {
        var sent = new List<KeyMessage>();
        bool taken = router.Route(vk, scan, extended, down, sent, out bool release);
        return Describe(sent, taken ? "taken" : "passed") + (release ? " RELEASE" : "");
    }

    static string Describe(IEnumerable<KeyMessage> sent, string prefix = "") =>
        prefix + string.Concat(sent.Select(m => " " + (m.Down ? "+" : "-") + m.Code + (m.Repeat ? "*" : "")));

    static int Main()
    {
        const int LCtrl = 0xA2, LAlt = 0xA4, RAlt = 0xA5, LShift = 0xA0, LWin = 0x5B, Tab = 0x09, Esc = 0x1B;
        var none = new int[0];

        var r = new KeyRouter();
        Check("not armed", "passed", Press(r, 'A', 0x1E, true));

        r.Arm(none);
        Check("Alt", "taken +AltLeft", Press(r, LAlt, 0x38, true));
        Check("Alt+Tab", "taken +Tab", Press(r, Tab, 0x0F, true));
        Check("repeat", "taken +Tab*", Press(r, Tab, 0x0F, true));
        Check("Tab up", "taken -Tab", Press(r, Tab, 0x0F, false));
        Check("Win", "taken +MetaLeft", Press(r, LWin, 0x5B, true, true));
        Check("held keys let go", " -AltLeft -MetaLeft", Describe(r.Disarm()));
        Check("release after disarming", "passed", Press(r, LAlt, 0x38, false));

        r.Arm(new[] { LAlt });
        Check("held before arming: repeat", "passed", Press(r, LAlt, 0x38, true));
        Check("held before arming: release", "passed", Press(r, LAlt, 0x38, false));
        Check("then it is captured", "taken +AltLeft", Press(r, LAlt, 0x38, true));
        r.Disarm();

        r.Arm(none);
        Press(r, LCtrl, 0x1D, true);
        Check("Ctrl+Esc goes to the host", "taken +Escape", Press(r, Esc, 0x01, true));
        Press(r, Esc, 0x01, false);
        Press(r, LAlt, 0x38, true);
        Press(r, LShift, 0x2A, true);
        Check("release chord", "taken RELEASE", Press(r, Esc, 0x01, true));
        // Order does not matter here: compare as a set.
        Check("chord keys let go", "-AltLeft -ControlLeft -ShiftLeft", string.Join(" ", Describe(r.Disarm()).Trim().Split(' ').OrderBy(k => k, StringComparer.Ordinal)));

        r.Arm(none);
        Check("AltGr's made-up Ctrl", "taken", Press(r, LCtrl, 0x21D, true));
        Check("unknown key is dropped", "taken", Press(r, 0xFE, 0x7F, true));
        Check("its release too", "taken", Press(r, 0xFE, 0x7F, false));
        Check("Hangul key without release", "taken +Lang1 -Lang1", Press(r, 0x15, 0xF2, true));
        Check("Hangul key on right Alt", "taken +AltRight", Press(r, 0x15, 0x38, true, true));
        Check("its release", "taken -AltRight", Press(r, 0x15, 0x38, false, true));
        Check("right Alt", "taken +AltRight", Press(r, RAlt, 0x38, true, true));

        var sent = new List<KeyMessage>();
        r.ReleaseAll();
        Press(r, LCtrl, 0x1D, true);
        r.Route('V', 0x2F, false, true, sent, out _);
        Check("Ctrl+V modifiers", (true, false, "KeyV", "v"), (sent[0].Ctrl, sent[0].Alt, sent[0].Code, sent[0].Key));

        sent.Clear();
        r.ReleaseAll();
        r.Route(0x15, 0x38, true, true, sent, out _);
        Check("Hangul key is not Alt", (false, "AltRight", "HangulMode"), (sent[0].Alt, sent[0].Code, sent[0].Key));

        Check("name only", "https://pc.net.ts.net:7443/", HostAddress.Parse(" pc.net.ts.net ")?.AbsoluteUri);
        Check("name and port", "https://pc.net.ts.net:8443/", HostAddress.Parse("pc.net.ts.net:8443")?.AbsoluteUri);
        Check("explicit 443", "https://pc.net.ts.net/", HostAddress.Parse("https://pc.net.ts.net:443")?.AbsoluteUri);
        Check("http keeps its port", "http://10.0.0.2/", HostAddress.Parse("http://10.0.0.2")?.AbsoluteUri);
        Check("empty", null, HostAddress.Parse("  "));
        Check("other scheme", null, HostAddress.Parse("file:///c:/windows"));
        Check("same origin", true, HostAddress.SameOrigin(new Uri("https://A.ts.net:7443/x"), new Uri("https://a.ts.net:7443/")));
        Check("other port", false, HostAddress.SameOrigin(new Uri("https://a.ts.net/"), new Uri("https://a.ts.net:7443/")));

        Console.WriteLine(failures == 0 ? "All tests passed" : failures + " failed");
        return failures == 0 ? 0 : 1;
    }
}
