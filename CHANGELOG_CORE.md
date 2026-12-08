# Automaton.Core Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Versioning rule:

- **Major** - behavior visible to other system components changes (breaking)
- **Minor** - new backward-compatible feature
- **Patch** - backward-compatible bug fix only

## [1.1.1] - 2026-10-10

### Fixed

- Name logs by the local startup date (`yyyy-MM-dd.log`), appending subsequent sessions to the same day's file and publishing the combined log to telemetry on exit. Remove the file-size cap so logging continues throughout the day.

## [1.1.0] - 2026-10-07

### Changed

- Target .NET 10 for shared infrastructure.

## [1.0.1] - 2026-10-07

### Fixed

- Removed pre-login window closing from `CommonLoginState` so callers can handle login-screen windows before selecting a pilot. Post-login window cleanup remains active.
