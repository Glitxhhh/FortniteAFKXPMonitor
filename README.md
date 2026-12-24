# Fortnite AFK XP Tool

A small cross-platform (.NET 10 + Avalonia) utility for AFK XP sessions on **GeForce NOW**, **GeForce Infinity**, **Amazon Luna**, **Xbox Cloud Gaming** and the native **Fortnite** client. Runs on Windows and Linux.

> [!CAUTION]
> This tool simulates input and automates camera movement, which may be against the terms of service of Fortnite, GeForce NOW, GeForce Infinity, Amazon Luna or Xbox Cloud Gaming. There is no guarantee it won't be detected now or in the future. **Use at your own risk** - the author is not responsible for banned, suspended or restricted accounts resulting from the use of this tool.

## Features

- **Input modes**: mouse click (left/right/middle) or any keystroke, each in
  - **Auto** - repeats at a configurable interval, or
  - **Hold** - holds the button/key down continuously.
- **Camera nudge**: every ~5 minutes (±10%, capped at 6:30) the camera moves a little and returns. Each nudge varies in axis, direction, distance, speed, curve and dwell time (net movement is always zero), so the 7-minute AFK XP timeout never trips.
- **Real mouse movement resets the timers**: if you move the camera yourself while a game window is focused, the countdown restarts. The tool's own synthetic movement is ignored.
- **Focus-aware**: input is only sent while Fortnite / GeForce NOW / GeForce Infinity / Amazon Luna / Xbox Cloud (or a browser tab titled GeForce NOW / Xbox / Fortnite / Luna) is focused. Alt-tab away and input pauses automatically (held keys are released); return and it resumes, no toggling needed.
- **Countdown**: driven by the start/stop toggle, not the active window. Toggling off freezes it, toggling on resumes it. While the clicker is on, the countdown keeps running even if you're tabbed out.
- **Global hotkey** (default `F6`) to start/stop from inside the game. Click the hotkey box to rebind.

## Windows

Download the `win-x64` zip from Releases and run the exe. If the game or streaming client runs as administrator, run this tool as administrator too.

## Linux

Download the `linux-x64` archive from Releases and run `FortniteAFKXPMonitor`. Input is sent through a virtual `/dev/uinput` device and real mouse/keyboard events are read from `/dev/input`, so it works on Wayland and X11 (same approach as [CachyAutoClicker](https://github.com/Glitxhhh/CachyAutoClicker)).

### First-run setup

On launch the app checks what's in place and, if something's missing, shows a **Setup needed** card with a button for each fix:

- **Fix permissions** - asks for your password through the system's authentication dialog (polkit), then adds you to the `input` group, installs a udev rule for `/dev/uinput`, and loads the `uinput` module if the kernel doesn't already have it built in (many do, including the CachyOS handheld builds). **Log out and back in afterwards** so the group change applies, then start the app again.
- **Install focus tool** - opens a terminal running `install-focus-tool.sh` (below), since it needs your sudo password and, on Arch, a chance to review the AUR package. The card updates by itself when it's done.

There's no "setup done" flag to go stale: the checks look at the real system state every launch, and the card disappears once everything works. If `/dev/uinput` still doesn't exist after setup, your kernel was built without `uinput` and you'll need one that has it (e.g. `linux-cachyos`).

Prefer a terminal? Both steps are plain scripts in the archive:

```bash
sudo ./setup-input.sh "$USER"      # permissions: input group + udev rule (+ uinput module if needed); then log out and back in
./install-focus-tool.sh            # focus tool; add --dry-run to see what it would do first, --yes to skip prompts
```

### Focus detection

Wayland has no generic way to ask which window is focused, so the tool needed depends on your desktop:

| Desktop | Needs |
| --- | --- |
| Hyprland | `hyprctl` (included) |
| Sway | `swaymsg` (included) |
| niri | `niri` (included) |
| KDE Plasma (Wayland) | [`kdotool`](https://github.com/jinliu/kdotool) (AUR on Arch-based distros) |
| Any X11 session | `xdotool` |
| GNOME (Wayland) | not supported - turn off "Only send input while the game is focused" |

`install-focus-tool.sh` works out your session and distro and installs the right tool. It supports Arch-based distros (pacman, plus `paru`/`yay` or a manual `makepkg` for the AUR), Debian/Ubuntu, Fedora and openSUSE. `kdotool` is only packaged in the AUR, so on the other families it's built from crates.io with `cargo` (the script installs the build dependencies; if the build complains about the Rust version, install a current toolchain from [rustup.rs](https://rustup.rs)). `hyprctl`, `swaymsg` and `niri` come with their compositors, so the script only checks they're present. Immutable systems like SteamOS aren't handled.

The global hotkey on Linux is not swallowed, so the focused app also sees the key. Pick a key the game doesn't use (F6 is fine for most).

### Keyboards forwarded by Deskflow, Synergy or Input Leap

On Wayland those tools inject your keys into the compositor (through libei), so they never show up as devices in `/dev/input`, which is where the app reads its global hotkey from. A key typed on the forwarded keyboard reaches the focused window but not that reader.

So the app also registers its hotkey with your desktop through the XDG GlobalShortcuts portal, which does see those keys (tested on KDE Plasma 6 with Deskflow). This is automatic:

- **First launch:** your desktop shows a one-time confirmation dialog for the shortcut. Approve it and F6 (or your chosen key) toggles the app from any keyboard. It appears in **System Settings > Shortcuts** as "Fortnite AFK XP Tool".
- **Changing the hotkey** in the app's hotkey box silently moves the desktop's binding too (KDE; no dialog, no editor). On other desktops the desktop keeps its own key, so change it in the desktop's shortcut settings.
- The portal needs an app id, so the app writes a launcher entry, `~/.local/share/applications/org.glitxh.FortniteAFKXPMonitor.desktop` (and `~/.local/share/FortniteAFKXPMonitor/icon.png`). Delete them to remove it.
- If the portal is unavailable, a note under the hotkey box says why and the `/dev/input` hotkey keeps working for physical keyboards.

| Session | Hotkey from a forwarded keyboard | Alt+Tab pause for a forwarded keyboard |
| --- | --- | --- |
| KDE Plasma (Wayland) | desktop portal (tested) | KDE's switcher signals (tested) |
| X11 (GNOME, XFCE, Cinnamon, i3, KDE...) | X11 key grab (tested against a nested X server with XTest input, which is how Deskflow injects on X11) | X11 key state (tested the same way) |
| GNOME / Hyprland (Wayland) | desktop portal (should work, **untested**; Hyprland needs one `bind = , F6, global, org.glitxh.FortniteAFKXPMonitor:toggle` line in `hyprland.conf`) | physical keyboards only |
| Sway, niri | `--toggle` command below | not needed: they switch windows instantly, so the focus check already handles it |

On X11 sessions the app grabs the key through X instead of using the portal, and reads Alt from the X server.

Desktops without a GlobalShortcuts portal (Sway, niri) can instead bind a key in their own config to a command that talks to the running app:

```bash
FortniteAFKXPMonitor --toggle      # start if stopped, stop if running
FortniteAFKXPMonitor --start       # --stop is the opposite
FortniteAFKXPMonitor --status      # prints "running" or "stopped"; exit code 0 = running, 1 = stopped, 2 = app not running
```

For example `bindsym F6 exec /path/to/FortniteAFKXPMonitor --toggle` in Sway, or `F6 { spawn "/path/to/FortniteAFKXPMonitor" "--toggle"; }` in niri's `binds` block. The same bind also works on KDE (System Settings > Keyboard > Shortcuts > Add New > Command or Script) if you prefer it to the portal.

When more than one path fires for the same key press (for example a physical keyboard seen by both the `/dev/input` reader and the portal), toggles within about 0.8 seconds of each other count as one.

### Alt+Tab

While Alt is held the app stops sending input and releases anything it was holding, then re-checks which window is focused and waits about 0.4 seconds before resuming, so you can alt-tab away (it stays paused in the other window) or back (it resumes). On Linux this is needed because a window switcher like KDE's doesn't change the focused window until you let go of Alt. It reads Alt from the keyboards the app can see in `/dev/input`. On KDE it also listens for KWin's own window-switcher shortcut, and on X11 it asks the X server, so Alt+Tab is caught from any keyboard, including ones forwarded by Deskflow.

## Luna browser fix

For Amazon Luna in Brave or Chrome, where Luna's fullscreen captures the keyboard (so F6 and Alt+Tab stop working) and Esc can leave fullscreen instead of reaching the game. Click **Luna fix** in the app; it writes a small extension to `Documents/luna-keyboard-fix` and shows the steps:

1. Open `brave://extensions` (or `chrome://extensions`), turn on Developer mode, click **Load unpacked** and pick that folder.
2. Reload Luna, click its fullscreen button, then press **F11**.

On Luna's pages only, it makes the fullscreen button stretch the player without real page fullscreen or keyboard lock. It doesn't change how the browser identifies itself; if Luna says your browser is unsupported, a user-agent switcher set to Chrome on Windows clears it. While a game has the mouse captured, the browser may still use the first Esc to release it. Remove the extension to undo.

## Shortcut and updates

The **APP** card at the bottom of the window has:

- **Add to Start menu** (Windows) / **Add to app launcher** (Linux): puts the app in the Start menu or app launcher so you can find it by searching. Click it again after moving or updating the app and it replaces the old entry. On Windows it also removes older shortcuts, under any name, that launch an exe with the same name. On Linux it rewrites `~/.local/share/applications/org.glitxh.FortniteAFKXPMonitor.desktop` (the same entry the global hotkey needs) and refreshes its icon.
- **Check for updates**, and a checkbox to check automatically when the app starts (at most every 6 hours). When a newer GitHub release exists a green card appears with **Update now**: it downloads the release for your system, checks the size, the SHA-256 GitHub reports for the file and that it's a real executable, swaps the app for the new version and restarts it. On Windows the previous exe is kept as `FortniteAFKXPMonitor.exe.old` until the next start.

Releases aren't code-signed, so updating trusts whatever this repository publishes on GitHub (over HTTPS). If the app lives somewhere it can't write to (for example `Program Files` without administrator rights) the update says so and you can download the release yourself. A build made without a release version number, such as a local dev build, counts as older than every release and will offer to update.

## Build

```
dotnet build -c Release
```

Requires the .NET 10 SDK. Settings are stored in `%AppData%\FortniteAFKXPMonitor\settings.json` (Windows) or `~/.config/FortniteAFKXPMonitor/settings.json` (Linux).

CI builds both platforms on every push to `main`, bumps the patch version (`[minor]` / `[major]` in a commit message bumps those), and publishes a GitHub release.

The icon follows the Fortnite listing on Google Play: the `Update Fortnite Icon` workflow checks it every
6 hours and commits the new `Assets/Icon.png` and `Assets/icon.ico` when the picture changes. Installed
apps fetch those two files from `main` themselves (at startup, at most every 6 hours, and on "Check for
updates") and use them for the window/taskbar icon, the Start menu shortcut and the Linux launcher entry, so
an icon change needs no release and no version bump. The icon embedded in the exe (what Explorer shows for
the file) only changes with the next release. Turning off "check for updates" also turns this off.

To set the icon by hand, replace `Assets/Icon.png` (any resolution - it's what the window itself displays)
and push. CI regenerates `Assets/icon.ico` from it automatically and commits the result back if it
changed, so you don't need to run anything locally.

To regenerate it yourself (e.g. to preview before pushing):

```
python scripts/generate-icon.py
```

Requires Pillow (`pip install pillow`). `.ico` files can't hold anything bigger than 256x256 - that's a
limit of the format itself, not this script - so it's generated at 16 up to 256.
