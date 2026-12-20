# Design Decisions

## D001. Keep automation infrastructure independent of Project Discovery

Keep reusable automation infrastructure in `Automaton.Core`. Keep game-specific behavior, Project Discovery rules, domain constants, settings and configuration in `Automaton`.

The infrastructure must remain reusable across future automation targets. Putting target-specific behavior into the shared library would couple those targets to Project Discovery and make subsequent extraction more expensive. The application owns the integration between shared infrastructure and domain behavior.

## D002. Separate automation phases from cross-cutting recovery

Model automation as explicit states and transitions. Each state owns one phase and reports its outcome. The orchestrator coordinates transitions, retries and interruptions that can occur across phases.

Game interaction is sequential, but different failures require different recovery behavior. Explicit transitions make those outcomes independently testable. Central handling of connection loss and client-running interruptions prevents each phase from having to implement the same recovery policy.

## D003. Use color as the primary cluster detection signal

Use HSV color information to identify candidate cell populations. The plotted cells are vivid and saturated, while much of the surrounding interface is dark or has low saturation.

Grayscale-first detection degraded the gold-standard sample set. It split some populations excessively and merged others incorrectly. Grayscale remains useful for high-contrast playfield markers and known-sample signature comparison, where the detection problem is different.

## D004. Reuse annotations for recurring playfield samples

Use existing masked annotations when a playfield matches a known sample. Fall back to cluster detection when no suitable match exists.

Recurring plots contain noisy dots that can produce less accurate results when detected again. Reusing verified annotations improves consistency at the cost of maintaining a template library. Compare playfield crops because whole-screen comparisons are sensitive to window position, display scaling, popups and surrounding UI.

## D005. Reapply geometric constraints after polygon mutation

Apply vertex randomization before final geometric restrictions. Repeatedly normalize polygons, constrain them to the marker frame, resolve collisions and enforce spacing.

A correction can invalidate an earlier correction. Clipping can introduce overlaps, and spacing can distort a previously valid boundary. A single cleanup pass is insufficient. Check the distance from each vertex to neighboring polygon edges as well. Well-separated vertices can still leave a point too close to an edge.

## D006. Submit fallback polygons when detection fails

When the playfield cannot be located or analysis yields no usable polygons, use the default fallback polygons for submission. Do not skip the sample or retry detection to obtain a better annotation.

Experience with these failures established fallback as the preferred response. It keeps submissions moving at the cost of using boundaries that may not fit the current sample. Repeated playfield misses remain a separate recovery condition.
