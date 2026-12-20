# Automaton — Project Discovery Automation

A Windows desktop tool that automates the *Project Discovery* citizen-science mini-game in *EVE Online*. The game presents scatter plots of real biological cell data and asks players to draw polygon annotations around visible cell clusters. Automaton captures the screen, identifies the clusters using computer vision, draws the polygons, and submits the result — unattended.

![Platform](https://img.shields.io/badge/platform-Windows-blue)
![Framework](https://img.shields.io/badge/.NET-10.0-purple)
![Language](https://img.shields.io/badge/language-C%23-239120)

---

> **Disclaimer**
>
> This project was built purely for learning purposes: exploring computer vision with OpenCV, practicing WPF, and designing a non-trivial state machine. It is not intended to be run against live EVE Online servers.
>
> Using automation tools in EVE Online violates the [EVE Online End User License Agreement](https://community.eveonline.com/support/policies/eve-eula/). Running this software risks permanent account suspension. The author takes no responsibility for any consequences arising from its use.

---

## What it does

1. Launches the game client and logs in with a configured pilot.
2. For each round: captures the screen, locates the playfield, detects cluster regions, builds polygon annotations, clicks them in, and submits.
3. Recovers automatically from server popups (slow-down, max-submissions, connection-lost) and restarts the game if needed.
4. Cycles through up to three pilot accounts when one exhausts its daily quota.
5. Escalates from soft recovery → game restart → OS reboot when repeated failures indicate an unrecoverable state.

Detection uses an HSV color mask as the primary signal (cell clusters are vivid and saturated; the surrounding game UI is dark). A known-sample matching shortcut can bypass re-detection for scatter-plot layouts that have been seen before, using pre-annotated gold-standard masks for higher accuracy.

> **System effects**
>
> Automation can inject keyboard and mouse input, restart the game client, reboot Windows and shut down the computer. Exhausting the available pilots or reaching scheduled downtime can trigger operating system shutdown. Use offline sample processing for detection verification.

## Offline sample processing

Use `--process-samples` to process screenshots offline without starting the interactive automation workflow. Place input screenshots in the `samples` directory under the working directory. The application analyzes the samples, writes annotated output images and exits.

## UI overview

The window has three tabs:

- **Home** — one large Start/Stop button and a live status line. The same action is bound to `Shift+Alt+F11` so the window can stay minimized.

  ![Home tab](docs/view_home.png)

- **Setup** — choose which automation state to start from and which pilot account (1–3) to use first. Also exposes a *Process Samples* action for running the detection pipeline offline against a folder of screenshots.

  ![Setup tab](docs/view_setup.png)

- **Settings** — configure paths for the settings file, telemetry output, pilot avatar images, and known-sample templates.

  ![Settings tab](docs/view_settings.png)

## Tech stack

- **.NET 10 / WPF** (Windows only)
- **OpenCvSharp** — image processing and computer vision
- **Serilog** — structured logging and telemetry
- **Microsoft.Extensions.DependencyInjection** — DI container
- **xUnit** — unit and integration tests

## Project structure

| Project | Purpose |
|:--------|:--------|
| `Automaton.Core` | Project-agnostic library: screen capture, input simulation, telemetry, common state implementations |
| `Automaton` | Domain logic and WPF UI: image analysis pipeline, automation state machine, detectors |
| `Automaton.Tests` | Test suite (unit + integration) |

## Changelogs

- [Automaton](CHANGELOG.md)
- [Automaton.Core](CHANGELOG_CORE.md)

## Documentation

- [Design decisions](docs/DECISIONS.md) explain the architecture and the trade-offs behind detection and submission.
- [Glossary](docs/GLOSSARY.md) defines Project Discovery terms.
- [Polygon detection heuristics](docs/Polygon-Detection-Heuristics.md) describe detection rules and regression cases.

## Build and test

Install the .NET 10 SDK and open `Automaton.slnx` in an IDE that supports the XML solution format.

```powershell
dotnet build Automaton.slnx --configuration Release
dotnet test Automaton.slnx --configuration Release
```
