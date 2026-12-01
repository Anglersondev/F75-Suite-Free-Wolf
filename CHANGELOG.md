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

## macOS

- Matching blue accent and neutral panels.
- Battery saver, 2-minute default sleep and low latency that preserves the sleep setting.
- Build metadata: 1.0 / 1.0.2. The Windows overview/editor redesign is specific to the WPF app; macOS keeps its native AppKit layout.

## Hardware limits

- The documented sleep choices are 2, 15 and 30 minutes, or disabled. A 1-minute firmware timeout is not supported by the known protocol.
- Settings are sent to the keyboard over USB. Wireless configuration remains disabled; 2.4 GHz status is read-only.
- Successful USB transfer does not prove sleep behavior or nonvolatile retention. Check with the app closed, then after powering off and on. No separate permanent-save command is established.
- Key RGB off does not guarantee the side light bar is off. Its separate command remains unknown.
