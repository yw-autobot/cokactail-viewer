using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace CokacRemoteViewer
{
    /// <summary>Shows the host's web viewer and sends it every key while the remote screen is in front.</summary>
    sealed class ViewerForm : Form
    {
        const string AppName = "CokacRemote Viewer";
        public const string ReleaseChord = "Ctrl+Alt+Shift+Esc";

        static readonly string DataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CokacRemoteViewer");
        static readonly string HostsFile = Path.Combine(DataFolder, "hosts.txt");

        /// <summary>
        /// Reports whether the remote screen is showing. Not while the sign-in form is up: it is
        /// the page's only text field, so typing has to stay on this PC.
        /// </summary>
        const string StateScript = @"
if (window === window.top) document.addEventListener('DOMContentLoaded', () => {
  let last = null;
  const shown = id => { const el = document.getElementById(id); return !!el && !el.hidden; };
  const report = () => {
    const remote = shown('viewer') && !(shown('connection') && shown('authForm'));
    if (remote !== last) window.chrome.webview.postMessage(last = remote);
  };
  report();
  new MutationObserver(report).observe(document.documentElement,
    { subtree: true, childList: true, attributes: true, attributeFilter: ['hidden'] });
});";

        readonly WebView2 web = new WebView2 { Dock = DockStyle.Fill };
        readonly MenuStrip menu = new MenuStrip();
        readonly KeyCapture capture;
        readonly JavaScriptSerializer json = new JavaScriptSerializer();
        Uri? host;
        bool remoteShowing, active, menuOpen;
        int dialogs;
        FormWindowState stateBeforeFullScreen;

        public ViewerForm(string? address)
        {
            Text = AppName;
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition = FormStartPosition.CenterScreen;
            var area = Screen.PrimaryScreen.WorkingArea;
            Size = new Size(Math.Min(1440, area.Width), Math.Min(930, area.Height));

            menu.Items.Add("연결(&C)…", null, (s, e) => PromptConnect());
            menu.Items.Add("새로 고침(&R)", null, (s, e) => { if (host == null) PromptConnect(); else Open(host); });
            menu.Items.Add("종료(&X)", null, (s, e) => Close());
            menu.MenuActivate += (s, e) => { menuOpen = true; UpdateCapture(); };
            menu.MenuDeactivate += (s, e) => { menuOpen = false; UpdateCapture(); };
            MainMenuStrip = menu;
            Controls.Add(web);
            Controls.Add(menu);

            // Out of the hook first: Windows drops a hook that is slow to return. BeginInvoke keeps the order.
            capture = new KeyCapture(
                message => BeginInvoke((Action)(() => SendKey(message))),
                () => BeginInvoke((Action)(() => WindowState = FormWindowState.Minimized)));

            Activated += (s, e) => { active = true; web.Focus(); UpdateCapture(); };
            Deactivate += (s, e) => { active = false; UpdateCapture(); };
            Shown += (s, e) => Start(address);
        }

        async void Start(string? address)
        {
            try
            {
                // Sound starts without a click, as the host's page expects of its app window.
                var options = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                await web.EnsureCoreWebView2Async(await CoreWebView2Environment.CreateAsync(
                    null, Path.Combine(DataFolder, "WebView2"), options));
                await web.CoreWebView2.AddScriptToExecuteOnDocumentCreatedAsync(StateScript);
            }
            catch (WebView2RuntimeNotFoundException)
            {
                if (Ask("Microsoft Edge WebView2 런타임이 필요합니다. 다운로드 페이지를 열까요?", MessageBoxButtons.YesNo) == DialogResult.Yes)
                    OpenExternally("https://developer.microsoft.com/microsoft-edge/webview2/");
                Close();
                return;
            }

            var core = web.CoreWebView2;
            core.Settings.AreBrowserAcceleratorKeysEnabled = false;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsZoomControlEnabled = false;
            core.Settings.IsPasswordAutosaveEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.WebMessageReceived += (s, e) =>
            {
                if (IsHost(e.Source)) SetRemoteShowing(e.WebMessageAsJson == "true");
            };
            core.PermissionRequested += (s, e) =>
            {
                // The viewer keeps both clipboards in step. Chromium allows it only while the page has the focus.
                if (e.PermissionKind == CoreWebView2PermissionKind.ClipboardRead && IsHost(e.Uri))
                    e.State = CoreWebView2PermissionState.Allow;
            };
            core.NavigationStarting += (s, e) =>
            {
                if (IsHost(e.Uri))
                {
                    SetRemoteShowing(false);
                    return;
                }
                e.Cancel = true;
                OpenExternally(e.Uri);
            };
            core.NavigationCompleted += (s, e) =>
            {
                if (!e.IsSuccess && e.WebErrorStatus != CoreWebView2WebErrorStatus.OperationCanceled)
                    ShowLoadError(e.WebErrorStatus.ToString());
            };
            core.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                OpenExternally(e.Uri);
            };
            core.ProcessFailed += (s, e) =>
            {
                SetRemoteShowing(false);
                if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessExited)
                    BeginInvoke((Action)(() => ShowLoadError("페이지를 표시하는 프로세스가 종료되었습니다.")));
                else if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
                    BeginInvoke((Action)(() =>
                    {
                        Ask("브라우저 엔진이 종료되어 앱을 닫습니다. 다시 실행해 주세요.", MessageBoxButtons.OK);
                        Close();
                    }));
            };
            core.ContainsFullScreenElementChanged += (s, e) => SetFullScreen(core.ContainsFullScreenElement);

            var url = HostAddress.Parse(address ?? RecentHosts().FirstOrDefault() ?? "");
            if (url != null) Open(url); else PromptConnect();
        }

        bool IsHost(string uri) =>
            host != null && Uri.TryCreate(uri, UriKind.Absolute, out var url) && HostAddress.SameOrigin(url, host);

        void Open(Uri url)
        {
            if (web.CoreWebView2 == null) return;
            host = url;
            SaveHost(url);
            SetRemoteShowing(false);
            web.CoreWebView2.Navigate(url.AbsoluteUri);
            web.Focus();
        }

        // Keys

        void SetRemoteShowing(bool showing)
        {
            remoteShowing = showing;
            UpdateCapture();
        }

        void UpdateCapture()
        {
            capture.SetArmed(active && remoteShowing && !menuOpen && dialogs == 0 && WindowState != FormWindowState.Minimized);
            Text = (host == null ? AppName : AppName + " — " + host.Host)
                + (capture.Armed ? "   [키보드 전송 중 · 해제: " + ReleaseChord + "]" : "");
        }

        /// <summary>
        /// Through DevTools rather than as script events, so the page gets real key events:
        /// Ctrl+V becomes a real paste, with images and files.
        /// </summary>
        async void SendKey(KeyMessage key)
        {
            var args = new Dictionary<string, object>
            {
                ["type"] = key.Down ? "rawKeyDown" : "keyUp",
                ["code"] = key.Code,
                ["key"] = key.Key,
                ["windowsVirtualKeyCode"] = key.VirtualKey,
                ["autoRepeat"] = key.Repeat,
                ["modifiers"] = (key.Alt ? 1 : 0) | (key.Ctrl ? 2 : 0) | (key.Meta ? 4 : 0) | (key.Shift ? 8 : 0),
                ["location"] = key.Code.StartsWith("Numpad") ? 3
                    : key.Key == key.Code || !key.Code.StartsWith(key.Key) ? 0
                    : key.Code.EndsWith("Left") ? 1 : key.Code.EndsWith("Right") ? 2 : 0,
            };
            if (key.Down && key.Code == "KeyV" && key.Ctrl && !key.Alt && !key.Meta) args["commands"] = new[] { "paste" };
            try
            {
                await web.CoreWebView2.CallDevToolsProtocolMethodAsync("Input.dispatchKeyEvent", json.Serialize(args));
            }
            catch (Exception e) when (e is InvalidOperationException || e is System.Runtime.InteropServices.COMException || e is NullReferenceException)
            {
                // The page or the window is gone, and with it the connection the key was for.
                Debug.WriteLine(e);
            }
        }

        // Window

        void SetFullScreen(bool full)
        {
            menu.Visible = !full;
            if (full)
            {
                stateBeforeFullScreen = WindowState;
                // From maximized straight to borderless, Windows would keep the taskbar's space free.
                WindowState = FormWindowState.Normal;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Maximized;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = stateBeforeFullScreen;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) capture.Dispose();
            base.Dispose(disposing);
        }

        // Dialogs

        /// <summary>Runs a dialog of this app with the keyboard left to this PC.</summary>
        T Local<T>(Func<T> dialog)
        {
            dialogs++;
            UpdateCapture();
            try { return dialog(); }
            finally
            {
                dialogs--;
                UpdateCapture();
            }
        }

        DialogResult Ask(string text, MessageBoxButtons buttons) =>
            Local(() => MessageBox.Show(this, text, AppName, buttons, MessageBoxIcon.Warning));

        void ShowLoadError(string reason)
        {
            SetRemoteShowing(false);
            var answer = Ask("호스트에 연결하지 못했습니다.\n\n" + host + "\n" + reason
                + "\n\n이 PC와 호스트 모두 Tailscale에 연결되어 있는지 확인하세요.\n다시 시도할까요? ('아니요'를 누르면 주소를 바꿀 수 있습니다)",
                MessageBoxButtons.YesNoCancel);
            if (answer == DialogResult.Yes && host != null) Open(host);
            else if (answer == DialogResult.No) PromptConnect();
        }

        void PromptConnect()
        {
            using (var dialog = new Form
            {
                Text = "CokacRemote 호스트에 연결",
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(12),
                Font = SystemFonts.MessageBoxFont,
            })
            {
                var label = new Label { Text = "호스트 주소 (예: my-pc.your-tailnet.ts.net, 포트를 생략하면 7443)", AutoSize = true };
                var box = new ComboBox { Width = 440, Margin = new Padding(3, 8, 3, 12) };
                box.Items.AddRange(RecentHosts().ToArray<object>());
                box.Text = host?.AbsoluteUri ?? RecentHosts().FirstOrDefault() ?? "";
                var ok = new Button { Text = "연결", DialogResult = DialogResult.OK, AutoSize = true };
                var cancel = new Button { Text = "취소", DialogResult = DialogResult.Cancel, AutoSize = true };
                var buttons = new FlowLayoutPanel { AutoSize = true, Anchor = AnchorStyles.Right };
                buttons.Controls.AddRange(new Control[] { ok, cancel });
                var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 1 };
                layout.Controls.Add(label);
                layout.Controls.Add(box);
                layout.Controls.Add(buttons);
                dialog.Controls.Add(layout);
                dialog.AcceptButton = ok;
                dialog.CancelButton = cancel;

                while (Local(() => dialog.ShowDialog(this)) == DialogResult.OK)
                {
                    var url = HostAddress.Parse(box.Text);
                    if (url != null)
                    {
                        Open(url);
                        return;
                    }
                    Ask("주소를 이해하지 못했습니다: " + box.Text, MessageBoxButtons.OK);
                }
            }
        }

        /// <summary>Web links only: the page must not be able to start other apps or open local files.</summary>
        static void OpenExternally(string uri)
        {
            if (Uri.TryCreate(uri, UriKind.Absolute, out var url) && HostAddress.IsWeb(url))
                Process.Start(new ProcessStartInfo(url.AbsoluteUri) { UseShellExecute = true });
        }

        // Recent hosts, newest first

        static List<string> RecentHosts() =>
            File.Exists(HostsFile) ? File.ReadAllLines(HostsFile).Where(line => line.Length > 0).ToList() : new List<string>();

        static void SaveHost(Uri url)
        {
            Directory.CreateDirectory(DataFolder);
            // Without the query: a Direct Network address can carry an access token there.
            var address = url.GetLeftPart(UriPartial.Path);
            File.WriteAllLines(HostsFile, new[] { address }.Concat(RecentHosts().Where(h => h != address)).Take(10));
        }
    }
}
