KNOBLY v0.9.1 — A little twist of customization.
Windows x64 | Release candidate build kit (source, not compiled)

BUILD ONCE (developer only)
1. Turn off Start with Windows in the running version if it is checked, then Exit from its tray menu.
2. Extract this ZIP into a new folder. Do not overwrite older versions.
3. Double-click BUILD_EXE.bat. It uses the .NET SDK already installed for older builds.
   The first publish may download official Microsoft runtime packs via NuGet.
4. On success, Explorer opens bin\publish\win-x64. Knobly.exe is the intended single-file output.
   Retain any companion files if the SDK emits them. Do not distribute the source kit as a binary.
5. Copy the published files into a permanent folder, e.g. D:\Knobly, and launch Knobly.exe directly.
   End users of the self-contained Windows x64 binary should not need the SDK or a separate .NET runtime.
   No PowerToys, custom driver or firmware changes are required. A native runtime component can extract
   into the user's temporary bundle cache at launch. The executable will be larger than the source ZIP.

FIRST TEST
- Confirm the previous mappings, theme and macro imported; manual launch starts disabled intentionally.
- Enable remapping and test all three actions, including scrolling and playback without volume changes.
- Hide to tray, check Task Manager (CPU and memory), then reopen from the tray. Test Emergency OFF.
- Test a simple macro in Notepad and verify settings after restarting Knobly.
- Enable Start with Windows only from the permanent location, then sign out/in to verify tray launch.
  Startup restores the last enabled state; manual launch remains disabled. Disable startup before moving
  or deleting the exe. Windows Startup Apps settings can override the registry entry.

SETTINGS AND ROLLBACK
Settings: %LOCALAPPDATA%\Knobly\settings-v09.json. Imports settings-v083.json and prior versions if absent.
Old settings files and program builds are not modified. Exit v0.9 before restarting an older build.
Do not distribute your own settings file: it may contain personal macro text.

RELEASE NOTES
v0.9.1 fixes shortcut dialog button text clipping by increasing button height, row spacing and dialog height, and specifying the 96 DPI design baseline. It retains the v0.9 settings path.
Existing UI, macro runner, shortcuts, input hook and suppression logic are retained.
Self-contained publish is not trimmed; this avoids WinForms and reflection incompatibilities.
Global media-key remapping (not device-specific). Macros are press-only and target the foreground app.
See FEATURES.txt for full feature notes. The unsigned executable may trigger SmartScreen warnings;
verify its provenance. This kit has not been compiled or tested on Windows by the assistant.
Public release is pending local binary QA, licensing review and clean-machine testing.
