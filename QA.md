# QA record — v0.9.1 candidate

Reported by the developer/tester on their own Windows PC and AULA F75, November 29, 2026. These are user-reported local tests, not independently reproduced by the assistant.

## v0.9 functional QA

| Test | Result |
|---|---|
| Rapid rotation | PASS |
| Enable and disable | PASS |
| System tray | PASS |
| Custom shortcut | PASS |
| Macro cancellation | PASS |
| Settings persistence | PASS |
| Lighting mode | PASS |
| Sleep and wake | PASS |
| Duplicate instances | PASS |
| Clean exit | PASS |
| Automatic startup after restart | PASS |

Idle Task Manager observation: 0% displayed CPU, 15 MB memory.

## v0.9.1 regression QA

| Test | Result |
|---|---|
| Shortcut dialog Save and Cancel text no longer clipped | PASS |
| Scrolling both directions | PASS |
| Play/Pause from another browser tab | PASS |
| Custom macro executes | PASS |
| All four themes display | PASS |
| Hide to system tray | PASS |

## Pending

- Clean-machine Windows x64 test with no separately installed .NET Desktop runtime or SDK, PowerToys or prior Knobly settings.
- Test the exact archive intended for distribution, including any companion files.
- Confirm startup and clean removal on the clean machine; record Windows version, keyboard and connection mode.
- Test additional hardware and Windows configurations as available. Do not advertise them as confirmed before testing.
