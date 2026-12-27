# F75 Studio 1.0 (build 1.0.3)

Windows only. The macOS app was removed from the project.

## Battery

- Three one-click modes: **Maximum saving** (keys off, sleep after 2 minutes), **Balanced** (dimmed light, sleep after 2 minutes) and **My settings**, which brings back your previous light, brightness and sleep.
- The app shows what uses power when the keyboard is idle: key lights, sleep time and settings that have not been sent yet.
- The last battery level the keyboard reported is remembered with its date, for when it is asleep or disconnected.
- A setting you applied without the cable is sent by itself when the cable is connected with Studio open.
- Plugging in an unrelated USB device no longer makes the app query the keyboard over 2.4 GHz.

## Fixes

- Restoring lights after turning them off always returned to per-key colors, even when an effect was running.
- Opening the app while it was hidden in the tray only said it was already open. It now shows the window.
- On small or scaled screens the window opened with its title bar above the screen.
- The maximized window went past the screen edges and over the taskbar.
- Actions in the tray menu failed silently. Windows now shows the result.
- After a send, the page jumped back to the top.
- Stopping a macro recording never showed the confirmation.
- The keyboard drawing showed per-key colors while an effect was selected.
- Bluetooth detection looked for text that Windows does not put in the device path.

## Interface

- Redesigned pages, with sleep, response and effect options visible instead of inside drop-down lists.

## Limits

- 2 minutes is the shortest sleep time in the known protocol. A sleeping keyboard still uses a little power; only its switch cuts it.
- Settings are sent over USB only. No separate permanent-save command and no side light command are known. On the tested keyboard the side light bar goes off with the key lights, but cannot be turned off on its own.

---

# F75 Studio 1.0 Final

## Windows

- New blue and charcoal interface, overview page, navigation icons, connection card and explicit pending settings.
- Responsive per-key editor with the color inspector beside the keyboard on wider windows; the inspector moves below it on compact windows.
- Battery saver sends key RGB off and the shortest documented sleep timeout (2 minutes), preserving saved colors, brightness and key response.
- Low latency now changes response only. It no longer disables sleep.
- New profiles select 2-minute sleep; existing profiles retain their selected timeout.
- Device page offers a full-profile USB send and explains how to verify keyboard memory after a power cycle.
- `--sleep-minutes 2|15|30` sends only the documented sleep command and updates the local session after USB succeeds. It refuses to run while the normal app is open.
- Offline UI capture uses a deterministic profile and renders offscreen without changing local settings or sending USB commands.
- Build metadata: 1.0 Final / 1.0.2.0. Local validation compiles both executables, tests packet construction and renders 15 UI captures.

## Hardware limits

- The documented sleep choices are 2, 15 and 30 minutes, or disabled. A 1-minute firmware timeout is not supported by the known protocol.
- Settings are sent to the keyboard over USB. Wireless configuration remains disabled; 2.4 GHz status is read-only.
- Successful USB transfer does not prove sleep behavior or nonvolatile retention. Check with the app closed, then after powering off and on. No separate permanent-save command is established.
- Key RGB off does not guarantee the side light bar is off. Its separate command remains unknown.
