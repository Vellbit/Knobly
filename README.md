# Knobly

*A little twist of customization.*

A free, lightweight Windows utility for remapping multimedia knob controls. Change the way your keyboard's dial behaves without installing an entire suite of utilities.

**Version:** v0.9.1 — initial beta candidate. Windows x64 only. AULA F75 is the confirmed test device; broader compatibility is not yet verified.

## Development transparency

Knobly was created by Vellbit with substantial AI-assisted development using ChatGPT.

The majority of the source code was generated with AI assistance, while I directed the project's requirements, interface design, feature selection, hardware testing, debugging, and quality assurance.

I am currently learning software development and do not claim to have independently written or fully mastered all of the code in this project. Knobly represents both a practical solution to a personal problem and an opportunity to learn through hands-on software development.

## Features

- Customize clockwise rotation, counterclockwise rotation and knob press.
- Choose scrolling, page navigation, media playback, volume, zoom, tab navigation or custom keyboard shortcuts.
- Optional press-only macros with shortcuts, delays and text.
- Four color themes: Coffee, Slate, Lavender and Graphite, with Light and Dark appearance.
- System-tray operation, an activity indicator, emergency OFF and optional start at Windows sign-in.
- Local settings; no accounts, subscriptions, telemetry or network features in the application source.
- No PowerToys dependency, custom driver or firmware changes.

## Screenshots

Four carefully designed color themes, each available in Light and Dark mode.

| Theme | Dark | Light |
| --- | --- | --- |
| Coffee | ![Coffee Dark](screenshots/coffee-dark.png) | ![Coffee Light](screenshots/coffee-light.png) |
| Slate | ![Slate Dark](screenshots/slate-dark.png) | ![Slate Light](screenshots/slate-light.png) |
| Lavender | ![Lavender Dark](screenshots/lavender-dark.png) | ![Lavender Light](screenshots/lavender-light.png) |
| Graphite | ![Graphite Dark](screenshots/graphite-dark.png) | ![Graphite Light](screenshots/graphite-light.png) |

## Installation

Use the Windows x64 binary archive attached to the release, once available. Extract the entire archive into a permanent folder you control and open `Knobly.exe`. The self-contained publish is designed to run without installing a separate .NET runtime or SDK. Clean-machine validation is pending for this candidate. The executable is unsigned; Windows may show a reputation warning. Verify the source and published SHA-256 checksum before running it, and do not disable Windows security protections.

## Getting started

1. Select the actions for each knob control.
2. Turn remapping ON. A green status dot and logo LED indicate the active state.
3. Click Hide to tray to keep it running. Closing the window with X also hides it.
4. Double-click its tray icon to reopen settings. Use the tray menu's Emergency OFF to restore the normal controls, or Exit to quit completely.
5. Optionally check Start with Windows after placing the executable in its permanent folder. Startup restores the last enabled state; manual launches start disabled. Windows Startup Apps settings can override this setting.

For appearance, click the theme button to cycle the four palettes. Click the sun/moon button to switch light/dark; right-click it for System, Light or Dark.

For custom shortcuts, select Custom shortcut and use Edit. For a macro, select Custom macro under Press and use the editor. Editing pauses remapping; turn it back on when finished. Macros run once per press, with up to 12 steps, delays up to 5 seconds each (30 seconds combined), and text up to 300 printable characters per step. Turning OFF cancels remaining steps, not actions already sent. Test new macros in Notepad first; do not store passwords or other secrets.

## Compatibility and limitations

- Tested on one Windows PC with the AULA F75. Other devices that deliver standard Windows volume-up, volume-down and mute keyboard events may work, but are unverified. Connection modes, Windows editions and keyboard models beyond the test setup are not individually certified.
- **Remapping is global**, not device-specific. Other keyboards and utilities that emit the same media commands may be affected. Disable other remappers for these commands to avoid conflicts.
- Lighting-mode behavior passed the local F75 test. Knobly does not modify keyboard firmware or remap firmware-only controls.
- Media play/pause is routed by Windows and the active media session; it does not select a specific YouTube tab or player.
- Macros and shortcuts target the foreground application; elevated or protected apps may reject synthetic input. App behavior and keyboard layouts can vary.
- Windows x64 only; macOS, Linux and Windows ARM64 are not currently supported targets.
- The executable is unsigned. No installer or automatic updater is provided.

## Beta Release Notice

Knobly is currently in public beta (v0.9.1).

The application has been successfully tested on the developer's Windows PC using an AULA F75 keyboard, passing all 10 functional tests and 6 regression tests.

The standalone executable includes the required .NET runtime and is intended to run without additional software installations. However, independent testing on a clean Windows installation is still pending.

Other keyboards with standard multimedia controls may be compatible but have not yet been officially tested.

Feedback, compatibility reports, and bug reports are greatly appreciated. Thank you for trying Knobly!

## Performance and testing

On the developer's PC, v0.9 showed 0% CPU (Task Manager's displayed idle value) and approximately 15 MB memory in the tray. These are observations from one machine, not guarantees or a benchmark of peak resource use. Ten functional QA tests passed on v0.9, and six regression tests passed on v0.9.1. See [QA.md](QA.md) for details and outstanding clean-machine validation.

## Settings and removal

Settings are plain JSON at `%LOCALAPPDATA%\Knobly\settings-v09.json`. Previous Knobly settings are imported if the new settings file is absent. To remove Knobly, uncheck Start with Windows, exit from the tray, then delete the application folder. Optionally back up or delete the Knobly settings directory if you no longer need your mappings. Do not share personal settings files.

## Build from source

On Windows with the .NET 8 SDK (or compatible newer SDK), run `BUILD_EXE.bat`. The first build can require internet access to restore Microsoft runtime packs. The script publishes a self-contained, untrimmed, single-file Windows x64 application to `bin\publish\win-x64`. Keep any companion output files. Building is not required for users of the binary release.

The implementation uses C#, Windows Forms, a Win32 low-level keyboard hook, and SendInput. The hook accepts injected media events while ignoring inputs tagged by Knobly itself to avoid recursion.

## Feedback

Use the repository's Issues tab to report a bug or request a feature. Include the Knobly version, Windows version, keyboard model, connection mode, steps to reproduce, and expected versus actual behavior. Remove personal information and macro text from screenshots or logs.

## License

MIT — see [LICENSE](LICENSE). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for reference and runtime notices. Knobly is independent of AULA and Microsoft PowerToys.
