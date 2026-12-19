# Automaton Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Versioning rule:

- **Major** - behavior visible to other system components changes (breaking)
- **Minor** - new backward-compatible feature
- **Patch** - backward-compatible bug fix only

## [1.4.0] - 2026-12-19

### Added

- The Home status line shows the current pilot index during automation and updates when pilots switch.

## [1.3.3] - 2026-12-19

### Fixed

- Handle delayed maximum submissions and slow down popups before drawing polygons or triggering playfield recovery.

## [1.3.2] - 2026-12-08

### Fixed

- Detect shifted daily gift Close buttons after claiming a reward.

## [1.3.1] - 2026-12-08

### Fixed

- Detect daily gift Claim buttons shifted beyond the initial search area.

## [1.3.0] - 2026-12-08

### Added

- Publish script to build self-containing single executable
- Record the application version in the startup log entry.

### Fixed

- Accept the daily gift Claim button at a slightly lower template match score so pilot login can proceed.
- Align the release version with the Automaton.Tests patch.

## [1.2.1] - 2026-10-10

### Fixed

- Use the shared daily logging update from Automaton.Core.

## [1.2.0] - 2026-10-07

### Changed

- Target .NET 10 for the WPF application and its publish profile; deployments require the .NET 10 desktop runtime unless self-contained.
- Migrate the solution to Automaton.slnx, preserving projects, configuration mappings, and solution items; select the .NET 10 SDK with global.json.

## [1.1.3] - 2026-10-07

### Added

- Display the application version.

## [1.1.2] - 2026-10-07

### Added

- Saved daily gift captures outline the detected window and Claim/Close button, using the login-screen overlay style.
- Login logs report gift window detection, claiming or already-claimed status, and closing.

## [1.1.1] - 2026-10-07

### Fixed

- Locate the daily gift window by its title within the expanded search region, then verify anchors and return button bounds relative to the detected window origin. Reject clipped windows safely.

## [1.1.0] - 2026-10-07

### Added

- `DailyGiftDetector` identifies the daily login campaign window and returns Claim or Close button bounds.
- `LoginState` claims available daily gifts, waits five seconds, detects and clicks Close, and verifies dismissal before pilot login. Persistent windows trigger recovery after bounded checks; waits respect cancellation.