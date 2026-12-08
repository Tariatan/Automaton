# Automaton.Tests Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

Versioning rule:

- **Major** - behavior visible to other system components changes (breaking)
- **Minor** - new backward-compatible feature
- **Patch** - backward-compatible bug fix only

## [1.1.4] - 2026-12-08

### Fixed

- Cover the shifted Close button on an already-claimed daily gift popup.

## [1.1.3] - 2026-12-08

### Fixed

- Cover the shifted daily gift Claim button that previously blocked login.

## [1.1.2] - 2026-12-08

### Fixed

- Verify that max-submissions recovery logs out and captures the final pilot screen before quitting the client.

## [1.1.1] - 2026-10-10

### Added

- Verify same-day restart appending, combined telemetry publication, and separate files for starts on different days.

## [1.1.0] - 2026-10-07

### Changed

- Target .NET 10 for the existing xUnit suite.
