<h1><img src="docs/media/cover.svg" width="1200" alt="Key Debounce: One tap, not two. A keyboard chatter filter for Windows."></h1>

If one tap gives you `ff` instead of `f`, Key Debounce lets the first press through immediately and drops a repeat that arrives too soon. Each key has its own timer: typing `f` and then `g` quickly still gives you `fg`.

[Run it](#run-it) · [Tune your keyboard](#tune-your-keyboard) · [How it works](#how-it-works) · [Contributing](CONTRIBUTING.md)

## Run it

**Already have `KeyDebounce.exe`?** Double-click it. The filter starts at **40 ms** on first launch. No installer, driver, or administrator access is needed.

**Starting with the source?** On Windows with .NET Framework 4.8, open Windows PowerShell in the repository folder and run:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
.\KeyDebounce.exe
```

The build uses the .NET Framework C# compiler on Windows, with no NuGet packages to restore. It writes one portable executable in the project root. The execution-policy flag applies only to the build process. To get a prebuilt copy, open a successful [Windows build](https://github.com/waggynotfound/key-debounce/actions/workflows/windows.yml) while signed in to GitHub and download `KeyDebounce-Windows` under **Artifacts**. Extract the ZIP to find the executable.

## Tune your keyboard

Open **Typing test**. Tap the problem key several times, then type **coffee** at your normal speed. You want one letter per tap *and* both intentional `f`s. Use **Pause** to compare the same test with no filtering.

| What you see | What to change |
| :--- | :--- |
| A single tap still types twice | Raise the window by 5–10 ms and try again. |
| `coffee` becomes `cofee` | Lower the window by 5–10 ms. |
| Both tests feel right | Keep the smallest cutoff that works. The range is 5–200 ms. |

<p align="center"><img src="docs/media/control-panel.png" width="420" alt="Key Debounce control panel showing the active filter, 40 ms window, sign-in checkbox, and typing test."></p>

**Keep it running:** Minimize to the tray. Double-click the tray icon or open the executable again to restore the panel. Closing the window or choosing **Exit** stops the filter.

**Start with Windows:** Check **Start when I sign in** to start filtering in the tray with your saved cutoff. It’s off by default and applies only to your account. Uncheck it to stop future sign-in launches. If you move the executable, open the new copy and select the option there. Windows Startup Apps can also disable the entry.

## How it works

The window starts when a key is **released**. If the same key goes down again *before* the cutoff, the filter drops that press and its matching release. A burst of bouncing contacts must go quiet before another tap is accepted. The engine also catches duplicate down signals right after an initial press while allowing normal hold-to-repeat.

For example, with a 40 ms cutoff and no other events, a fresh press **12 ms** after release is blocked; one **40 ms** after release is accepted. Timing alone can’t distinguish a bounce from an intentional fast double tap, which is why the cutoff is adjustable.

<details>
<summary><strong>Which apps and keyboards does this affect?</strong></summary>

The user-mode Windows hook targets normal desktop apps in your session. Raw-input games, elevated or protected apps, and secure desktop prompts may bypass it. It does not filter the sign-in screen or software-injected input. Matching physical key positions on two keyboards share a timer. The filter cannot repair a switch or recover a missed press.

</details>

<details>
<summary><strong>What gets saved? How do I remove it?</strong></summary>

There is no network access or typed-text log. The filter keeps per-key timing and state plus a session count in memory. The typing test is a local text box; its contents disappear on exit.

- **Cutoff:** `%LOCALAPPDATA%\KeyDebounce\window-ms.txt`
- **Optional sign-in entry:** the `Key Debounce` value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
- **To remove:** uncheck **Start when I sign in**, exit, then delete the executable and optionally its settings folder. No Windows keyboard settings need restoring.

</details>

## Development

Run `powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\test.ps1` for the timing, Windows-message, settings, and startup registration tests. They use synthetic records and disposable settings, not live keystrokes or the real Windows startup key.

The [contributor guide](CONTRIBUTING.md) maps the engine, hook, UI, and tests. For a filtering bug, the most useful report is a small example like “one tap on F produces two letters at 40 ms,” not a log of what you typed.

## License

Key Debounce, including the v1.0 release, is licensed under the [GNU General Public License, version 3 only](LICENSE) (`GPL-3.0-only`).
