# Contributing to Key Debounce

## Where to make a change

| Behavior | Implementation | Regression tests |
| --- | --- | --- |
| Per-key timing, holds, paired releases | `src/DebounceEngine.cs` | `tests/EngineTests.cs`: timed down/up events |
| Windows hook and message decoding | `src/KeyboardHook.cs` | `tests/IntegrationTests.cs`: call `KeyboardHook.FilterEvent` with synthetic messages, flags and timestamps |
| Filter controls and cutoff persistence | `src/FilterController.cs` (`Settings`); `src/MainWindow.cs` for UI and tray | `tests/IntegrationTests.cs`: read and write a disposable settings file |
| Sign-in registration and launch mode | `src/StartupRegistration.cs`; `src/Program.cs` handles `--startup` and single-instance activation | `tests/StartupTests.cs`: registration in an isolated registry key |

## Check a change

On Windows with .NET Framework 4.8, exit the app and run these from the project root:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\test.ps1
```

For a filter fix, add a failing synthetic sequence first and assert which events pass or are blocked. Keep automated tests off the live keyboard: do not install a hook, capture text, or inject input. Use disposable settings paths and the startup suite's unique HKCU test key, never the real Run key.

For a UI or hook change, smoke-test the built `KeyDebounce.exe` manually. In **Typing test**, compare a single tap, `coffee`, and a held key with filtering active and paused. Minimize to the tray, double-click its icon to restore the window, then exit. Leave **Start when I sign in** unchanged. In the PR, describe what changed, which checks you ran, and any behavior you could not verify.
