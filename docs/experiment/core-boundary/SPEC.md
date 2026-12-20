# Can Automaton.Core support another target without game-specific behavior?

This investigation is provisional. [D001](../../DECISIONS.md#d001-keep-automation-infrastructure-independent-of-project-discovery) requires a reusable library. Core currently contains pilot login timing, avatar settings, client button detection and recovery thresholds.

## Ideas to test

- Pilot login. Move pilot selection, avatar configuration and login timing into Automaton. Check whether a second offline caller can use capture and input without supplying pilot data.
- Client controls. Move recognition of the Play Now button and client-specific key sequences into Automaton. Test whether the same capture and input operations can drive a synthetic window with different controls.
- Recovery. Let Automaton decide when to restart the client or request a reboot. Use a fake action service to compare recovery and cancellation outcomes without affecting Windows.

## Acceptance criteria

- An offline caller can use the shared operations without game assets, pilot settings or Project Discovery policies. Core has no dependency on Automaton.
- Characterization tests preserve existing settings compatibility, login outcomes, action order, cancellation and recovery for each workflow under investigation.

## Rejection criteria

Reject a proposed split if it changes an observed workflow, requires the second caller to understand game concepts, or duplicates shared capture and input logic. Evaluate each idea independently.
