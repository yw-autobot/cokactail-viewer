# CokacRemote Viewer

An app for **Windows** and **macOS** for connecting to a computer that runs a **CokacRemote** or **TailRemote** host.

This repository is a modified version of [kstost/cokactail-viewer](https://github.com/kstost/cokactail-viewer) 1.0.10, changed on 23 December 2026: it adds a Windows app in [`windows/`](windows). The macOS app is unchanged; its signed builds are in that repository. Apart from the next section, this document describes the macOS app.

## Windows

원격 PC의 화면을 별도 창에 띄우고, **Alt+Tab, Win, Alt+F4, Ctrl+W 같은 시스템 단축키까지 모두 원격 PC로 보내는** 앱입니다. 접속**하는** 쪽 PC에 설치합니다. 접속당하는 PC에는 [CokacRemote 호스트](https://github.com/yw-autobot/cokactail)를 설치합니다.

### 설치

Windows 10(1903 이상) 또는 11, 64비트가 필요합니다.

1. [Tailscale](https://tailscale.com/download)을 설치하고 호스트와 **같은 계정**으로 로그인합니다.
2. [Releases](https://github.com/yw-autobot/cokactail-viewer/releases/latest)에서 `CokacRemoteViewer-<버전>-windows-x64-setup.exe`를 받아 실행합니다. 관리자 권한은 필요 없습니다. 코드 서명이 없어 "Windows의 PC 보호" 화면이 나오면 **추가 정보 → 실행**을 누릅니다. 받은 파일이 맞는지는 `Get-FileHash <파일>`의 결과를 릴리스의 `SHA256SUMS.txt`와 비교해 확인합니다.
3. 호스트 주소(예: `my-pc.your-tailnet.ts.net`, `https://`와 `:7443`은 생략 가능)를 입력하고, 호스트에서 정한 원격 접속 비밀번호를 입력합니다. 다음부터는 마지막 호스트에 자동으로 연결합니다.

화면은 Windows에 들어 있는 Microsoft Edge WebView2로 표시합니다. 없으면 앱이 다운로드 페이지를 안내합니다.

### 키보드

- 원격 화면이 보이고 이 앱이 맨 앞에 있으면 모든 키가 원격 PC로 갑니다. 창 제목에 `키보드 전송 중`이라고 표시됩니다.
- **`Ctrl+Alt+Shift+Esc`** 를 누르면 키보드가 이 PC로 돌아오고 창이 최소화됩니다. 창을 다시 열면 전송을 재개합니다. 창 버튼과 메뉴는 언제나 마우스로 쓸 수 있습니다.
- 로그인 화면, 앱의 대화 상자, 다른 앱이 앞에 있을 때는 키를 가로채지 않습니다.
- `Ctrl+V`는 이 PC의 클립보드를 원격에 붙여넣습니다.

**알려진 한계**

- `Ctrl+Alt+Del`은 Windows가 직접 처리하므로 보낼 수 없습니다. Windows 호스트에는 `Ctrl+Alt+End`를 누르면 `Ctrl+Alt+Del`이 전달됩니다(호스트에서 **원격 잠금 해제**가 켜져 있어야 합니다).
- `Win+L`은 이 PC를 잠글 수 있습니다.
- 최근 호스트 주소와 브라우저 데이터는 `%LOCALAPPDATA%\CokacRemoteViewer`에 저장되며, 비밀번호는 저장하지 않습니다. 앱을 제거해도 이 폴더는 남습니다.

### 직접 빌드

.NET SDK가 필요합니다(10에서 확인). 설치 파일이 `windows\dist`에 만들어집니다.

```powershell
dotnet run --project windows\Tests\Tests.csproj
dotnet build windows\CokacRemoteViewer.csproj -c Release -t:Installer
```

## Why it exists

Those hosts are normally used from a browser: you open the host's address in Chrome and the remote desktop appears in the tab. That works, but macOS keeps the system shortcuts for itself. Press `⌘Tab` and your own Mac switches apps. Press `⌘Q` and your browser quits. `⌘Space`, `⌘W`, `⌘H`, Mission Control and the screenshot shortcuts never reach the remote computer either, because the operating system acts on them before the browser sees them.

CokacRemote Viewer closes that gap. It shows the host's own web viewer in a window of its own and, while the remote screen is in front, sends **every key to the host**, system shortcuts included. Your Mac reacts to none of them.

Everything else is the host's web viewer as you know it from the browser: the same picture, sound, clipboard, file transfer and settings.

## Install

A signed and notarized macOS build is on the [Releases](https://github.com/kstost/cokactail-viewer/releases) page. Open the DMG and drag CokacRemote Viewer to Applications. It needs macOS 13 or later.

## Use

1. On first launch the app asks for **Accessibility** permission. Turn on "CokacRemote Viewer" in System Settings → Privacy & Security → Accessibility. The app does not connect to a host until you do: without the permission every key would be handled by your Mac, as in a browser. It carries on by itself as soon as the permission is on.
2. Enter the host's address, for example `my-mac.your-tailnet.ts.net` (`https://` and `:7443` can be left out). The last host you connected to is opened automatically next time.
3. If the host asks for a password or an access token, type it. A CokacRemote host asks for its remote password again whenever the app is restarted or the page is reloaded.

To quit the app, connect to another host or use local full screen, first take the keyboard back with `⌃⌥⇧⌘⎋`, then use the menu or the mouse. The window's green button and the menus always work with the mouse.

The app's menus and messages are in Korean.

## How keys are handled

When the remote screen is visible and this app is frontmost, the keyboard is **captured**:

- Ordinary keys, combinations with `⌘` `⌃` `⌥` `⇧`, modifiers pressed alone, Caps Lock, Fn (🌐), function keys, and the volume and playback keys are **all** intercepted at the HID level, before WindowServer acts on them. `⌘Tab`, `⌘Space`, `⌘Q`, `⌘W`, `⌘H`, `⌃←/→`, `⌘⇧3/4/5`, `⌘⌥⎋` and `⌃Space` all go to the host.
- Keys the host has no code for (brightness, keyboard backlight, eject, and the dedicated Mission Control, Launchpad and Dictation keys) are not passed to your Mac either. They are dropped.
- **The one exception is `⌃⌥⇧⌘⎋`.** It releases every key still held on the host, stops capturing, and hides the app so that macOS has the keyboard again. Click the app or bring it to the front to capture again.

Capture is off only in the cases below.

| When | Why |
|---|---|
| Another app is in front | The event tap is switched off entirely. Keys typed in other apps never pass through this one. |
| The viewer window is minimized, or another window of this app has the keyboard | Keys should not go to a remote screen you are not looking at. |
| The host's sign-in form is showing | It is the only text field on the page, so typing has to stay local. |
| One of this app's own dialogs is open | The connect dialog, an error, or a file chooser. |

## Clipboard

- **This Mac → host:** `⌘V` is captured for the host too, and then the app performs a real paste in the page. The viewer's clipboard sync therefore behaves exactly as it does in Chrome.
- **Host → this Mac:** the page's `navigator.clipboard.writeText` is received by the app and written to the system clipboard. Only requests from the connected host's page are honoured.
- **Reading this Mac's clipboard:** when the host's clipboard changes, the page reads this Mac's clipboard text to keep the two in step. The app answers that read itself. Left to WebKit, a scripted clipboard read shows a small "Paste" button and freezes the whole page, picture included, until it is clicked, which cannot be done from the keyboard while every key goes to the host. The app answers only while it is in front and showing the remote screen, so text copied in other apps while the viewer is in the background is not handed to the host.

## When the picture freezes

The host's web viewer changes the video receiver's `jitterBufferTarget` as conditions change. In WebKit, when that value goes from a positive number back to automatic, it can combine with the RTP `playout-delay` extension so that decoding continues but no new frame is shown; this was reproduced. In [WebKit's playout timing](https://github.com/WebKit/WebKit/blob/main/Source/ThirdParty/libwebrtc/Source/webrtc/modules/video_coding/timing/timing.cc) and its [render queue](https://github.com/WebKit/WebKit/blob/main/Source/ThirdParty/libwebrtc/Source/webrtc/video/render/video_render_frames.cc), a render time of zero, meaning "show now", can be treated as earlier than the previous frame's time.

The app removes only that extension from the video section of the SDP it sends to the host, on the first connection and when audio is renegotiated. Codec choice, bandwidth control, audio, the input channel and the browser's local SDP are left as they are. Playout delay is then decided by the receiver, so latency can differ from one environment to another.

While a connected remote screen is visible, the app compares video reception, decoding and presentation once a second. If something is wrong in two consecutive samples:

- If video packets or frames keep arriving but decoding has stopped, it asks the host for a keyframe. When the screen is still and nothing is being sent, it asks only if there was recent input. Requests are at least 5 seconds apart.
- If decoding continues and only presentation has stopped, it writes that to the log. It does not clear the video source or reconnect.
- If the video is paused, it resumes playback, keeping the video source, audio and input channel.

If the picture looks frozen while the counters look normal, choose **보기 → 영상 다시 표시** (View → Show video again) with the mouse. This writes a `manual refresh` mark to the log and asks for a keyframe, at most once every 5 seconds. The presentation callback counts frames handed to the compositor, so it cannot confirm what actually reached the display.

### Diagnostic log

The app writes to `~/.cokacremoteclient/log.txt` in UTC. The file is appended to across launches; past 5 MiB the existing content is kept as `log.previous.txt` in the same folder. Read the lines from just before a problem to just after recovery together.

| Entry | Meaning |
|---|---|
| `offer kind=initial playoutDelay=removed` | The extension was removed from the video offer sent to the host. `absent` if it was not there. |
| `timing playoutDelay=off` / `jitterTargetMs` | The host's answer confirms the extension is gone. The receiver target is in milliseconds, or `auto`. |
| `emitted` / `rendered` / `playerFrames` | Frames that left the video jitter buffer, frames rendered by WebRTC, and frames counted by the video element. |
| `frameTime` / `frameRtp` | Media time and RTP timestamp from the last presentation callback. |
| `stream pc…` | Connection number, codec, bytes received, decode rate (`fps`), presentation rate (`shown`), playback clock, loss and delay. `-` means not measurable. |
| `GAP NO-MEDIA` / `FRAME-GAP` / `DECODE-GAP` | Nothing received after input / decoding stopped while received bytes grew / decoding stopped while complete frames grew. |
| `GAP PRESENT-GAP` / `CLOCK-GAP` / `PAUSED` | Presentation callbacks stopped / no presentation statistics and the playback clock stopped / playback paused. |
| `ACTION` / `RESUMED` | What the app did / the stage at which progress was seen again, and how long it took. |
| `timer gapMs` / `main timer gapMs` | Timer delay in the web page or in the app. Read it together with sleep and window state. |

The video diagnostics record only whether there was recent input, never which keys. Other lines in the log can contain host names, shortcuts and modifier keys, so when sharing it, pick out the `stream` lines for the period you need.

## Safeguards

- **System shortcuts:** to back up the HID tap, the app turns every macOS system shortcut off while capturing (app switching, Spotlight, Mission Control, Spaces, screenshots, input source switching, keyboard focus, zoom and so on), using the private API `CGSSetSymbolicHotKeyEnabled`, which AltTab also uses. They are restored the moment capture stops, and shortcuts that were already off are left alone.
- **Caps Lock:** with "Use the Caps Lock key to switch to and from ABC", macOS switches this Mac's input source from the keyboard itself, before any event tap. So while capturing, the app has the keyboard driver report Caps Lock as F20 (with `hidutil`; your own key mappings are kept) and sends it to the host as Caps Lock. A helper process restores the mapping when capture stops, also if the app crashes or is force-quit. If the key cannot be remapped, it still goes to the host, but this Mac switches too; the log says why.
- **Abnormal exit:** on a crash, a signal handler restores the shortcuts at once. If the app was force-quit before it could, the next launch restores them. If `⌘Tab` stops working, start this app once and quit it.
- **If the app hangs:** macOS switches off an event tap that stops responding, so the keyboard returns to your Mac. You can then force-quit with `⌘⌥⎋`.
- **Secure keyboard entry:** while Secure Event Input is on, macOS hides ordinary keys from every event tap and gives them to the frontmost app, after other apps' global shortcuts have had their turn. WebKit switches it on for the host's sign-in field and can leave it on after signing in, until the app is switched away from and back; on the remote screen the app switches its own off again. When another app holds it (a password manager, for example), the app cannot switch it off: it takes the keys from its own event stream, before any menu or view acts on them, and sends them to the host, so `⌘Q` still goes to the host, but a global shortcut registered by a third app on this Mac can win. A warning naming the app that holds it is shown under the window title for as long as that lasts. The log marks such keys with `via=app`.
- **Links:** a link that leaves the host opens in your default browser, and only if it is an `http` or `https` link.

## Known limits

- **Other apps that take keys first:** each time it comes to the front the app puts its event tap ahead of every other app's. A tool that grabs the keyboard below that level (Karabiner-Elements and similar, which seize the device itself) still sees keys first, and so do the accessibility features built into the keyboard driver: pressing Shift five times toggles Sticky Keys on this Mac if that shortcut is enabled in System Settings.
- **Caps Lock as the input source key:** switching the host's input source with Caps Lock needs CokacRemote 1.3.6 or later on the host.
- **Keys handled in hardware:** the power button, Touch ID and the Caps Lock light cannot be intercepted. Some behaviour of the 🌐 key may also be handled in hardware and escape capture.
- **Video codec:** the app uses WebKit, the Safari engine, so unlike Chrome it may connect with H.264 instead of HEVC.
- **WebKit element full screen:** in full screen entered with the viewer's own full-screen button, `Esc` goes to the host as well. Leave with the toolbar or `⌃⌥⇧⌘⎋`.

## Build from source

Requires Swift 5.10 or later and a `Developer ID Application` certificate.

```sh
SIGN_IDENTITY="Developer ID Application: Your Name (TEAMID)" ./build.sh
open "/Applications/CokacRemote Viewer.app"
```

| File | Role |
|---|---|
| `KeyRouter.swift` | The rules: pass a key on, send it to the host, or drop it (no AppKit dependency) |
| `KeyMap.swift` | macOS key codes to the W3C `KeyboardEvent.code` values the host uses |
| `KeyCapture.swift` | The HID event tap, system shortcuts, crash guard, and secure-input detection |
| `StreamMonitor.swift` | Video progress checks, recovery, and the diagnostic log |
| `CapsLockRemap.swift` | Reports Caps Lock as another key while capturing, so this Mac does not act on it |
| `ViewerController.swift` | The WebKit window, page state and clipboard bridge, downloads, file chooser |
| `AppDelegate.swift` | Menus, permission, and app activation |

To test the video state decisions and recovery, run `node --test Tests/StreamMonitor.test.mjs` in the project root. To test the key rules, run `swift test` on a Mac.

Safari's Web Inspector can attach to the page only after `defaults write com.cokacdir.cokacremote.viewer WebInspector -bool YES` and a restart of the app.

### WebKit playout-delay regression test

An optional test, run on Linux, that connects a real TailRTC sender to Playwright WebKit. It needs Swift, CMake, the OpenSSL 3 development files, FFmpeg with libx264, and Python Playwright with WebKit. It also needs the `tailrtc` folder of the host repository ([cokactail](https://github.com/kstost/cokactail)), which is licensed under AGPL-3.0; pass its path with `--rtc`.

```sh
python3 Tests/playout/replay.py --ip <this computer's IPv4 address>
```

It plays a single-colour H.264 video while switching the receiver target automatic → 30 ms → automatic → 50 ms → automatic, and checks that `decoded` and `shown` rise together in each stage, before and after the fix.

### Making a release

Raise the version in `Packaging/Info.plist`, commit, and run `scripts/make-dmg.sh` on a Mac. It finds the certificate and the notarization profile, builds, signs and notarizes, writes the DMG, `SHA256SUMS.txt` and release notes to `dist/`, and tags the commit `v<version>`. It does not push or publish; it ends by printing the commands for that. `scripts/make-dmg.sh --help` lists the options.

## Disclaimer

CokacRemote Viewer is provided free of charge, "AS IS", without warranty of any kind, either express or implied. The software may contain bugs, errors, security vulnerabilities, or other defects and is not guaranteed to operate correctly, reliably, or securely under all circumstances.

**Use this software entirely at your own risk.**

To the maximum extent permitted by applicable law, the developers and contributors shall not be held liable for any damages or losses arising from the use of or inability to use this software, including but not limited to data loss, data corruption, privacy breaches, unauthorized access, unintended remote actions, system failures, financial losses, business interruptions, or any other direct, indirect, incidental, or consequential damages.

Users are responsible for maintaining appropriate backups, implementing adequate security measures, and ensuring that the software is suitable for their intended use.

## License

CokacRemote Viewer is released under the [GNU Affero General Public License v3.0](LICENSE). The source code of this version is at <https://github.com/yw-autobot/cokactail-viewer>; the original is at <https://github.com/kstost/cokactail-viewer>. The Windows setup file also contains Microsoft WebView2 SDK libraries under their [own license](windows/WebView2-LICENSE.txt).
