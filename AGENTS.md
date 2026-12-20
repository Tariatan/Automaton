# Automaton Development Instructions

## Core Principles & Safety Boundaries

- Use offline samples, disposable configuration and temporary directories for verification. Automation can inject input, restart the client, reboot or shut down Windows.
- Keep credentials and private telemetry out of committed examples and diagnostics. Sanitize screenshots.
- Read [docs/PLAN.md](docs/PLAN.md) for planning context. The user maintains it exclusively. Never modify its content, status or formatting.

## Architecture & Design Patterns

- Keep `Automaton.Core` project-agnostic. All game-specific logic, domain constants, settings and configuration belong in `Automaton`.
- Read relevant [design decisions](docs/DECISIONS.md) before changing established behavior or architecture.
- Consult [polygon detection heuristics](docs/Polygon-Detection-Heuristics.md) before changing polygon detection.
- When creating a new `*Detector` class, read and follow [create-detector](.agents/skills/create-detector/SKILL.md). Substitute the target class name for `{DetectorName}`.

## Development & Workflow Conventions

- Apply the supplied global instructions and common engineering conventions. Resolve conflicting requirements explicitly.
- Identify the affected workflow and implement one usable slice at a time.
- Bump each project whose implementation changes. Whenever any project version changes, also bump `Automaton`. Leave other unchanged projects at their current versions.
- Use Major for breaking changes, Minor for compatible features and Patch for compatible fixes.

## Testing & Quality Gates

- Use the SDK and project configuration defined by `global.json` and `Automaton.slnx`. Close running Automaton instances before rebuilding.
- Build with `dotnet build Automaton.slnx --configuration Release`.
- Run xUnit tests with `dotnet test Automaton.slnx --configuration Release`.
- Protect agreed behavior with characterization tests before broader refactoring. Cover affected detection, state transitions, rate limiting, cancellation and recovery.
- Verify UI changes through native Windows mouse and keyboard interaction.
- Report implemented, verified, planned and blocked work separately. Record checks actually run. Offline verification cannot establish live client behavior.

## Project Documentation

- Maintain [README.md](README.md) for setup and usage. Keep documentation links repository-relative.
- Keep all changelogs at the repository root. Record notable changes for each affected non-test project in [Automaton](CHANGELOG.md) or [Automaton.Core](CHANGELOG_CORE.md).
- Use dated, newest-first Keep a Changelog entries. Align release versions with project metadata. Follow `check-changelog-versioning` for categories and release checks when available.
- Offer to record confirmed choices when reversal is costly, the rationale is difficult to infer and a genuine trade-off exists. Use `record-decision` for accepted choices and reversals. Preserve IDs and mark superseded decisions.
- Use `grill-with-docs` for requested design interviews and `domain-modeling` to clarify ambiguous terms. Keep the [glossary](docs/GLOSSARY.md) focused on confirmed domain definitions.
- For optional local investigations, use `to-spec` to capture the question, acceptance criteria and rejection criteria in `docs/experiment/<idea>/SPEC.md`.
- When incremental delivery helps, use `to-tickets` to define independently verifiable slices and dependencies in one sibling `TICKETS.md`. Ordinary changes need neither file.
- Treat proposals as provisional until the user explicitly accepts them. Passing checks alone do not establish acceptance.
- After acceptance, preserve the confirmed outcome through `record-decision`. Retire only the reviewed experiment after preserving evidence, resolving open work and checking references.
