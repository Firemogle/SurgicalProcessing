# Surgical Processing

A RimWorld 1.7 mod that adds configurable, reusable surgical processing recipes to biosculpter pods.

## Status

Early development. The current draft implements the biosculpter configuration component and an ordered operation editor. It is **not yet a playable or test-ready build**: surgery execution, ingredient handling, pawn assignment, transaction recovery, and optional BioDeathrest integration remain in development.

## Implemented in the current draft

- Adds a Surgical Processing configuration gizmo to the vanilla biosculpter pod.
- Discovers surgery operations from loaded `RecipeDef` definitions, including modded surgery recipes.
- Stores a pawn-independent ordered sequence; repeated recipes are allowed.
- Supports adding, removing, and reordering operations.
- Shows the configured sequence in the biosculpter inspection panel.
- Exposes fixed body-part targets declared by a recipe, so entries such as left/right shoulders can be selected separately.
- Persists the selected recipe and target intent in the save.
- Adds an assigned-pawn preflight resolver wired to the vanilla biosculpter's queued pawn; it resolves body-part targets through the recipe worker and rejects missing or ambiguous matches.

## Planned execution features

- Resolve each configured operation against the pawn assigned when processing is loaded, not against a pawn selected during recipe configuration.
- Validate the entire sequence and aggregate all required ingredients before the pawn enters.
- Haul and reserve medicine, implants, and replacement parts using the same recipe requirements as normal surgery.
- Run operations sequentially at one in-game hour per operation, preserving native surgery outcome and failure behavior.
- Eject removed body parts and other returned products at completion.
- Recover safely from interruption, save/load, power loss, or failed operations without duplicating or losing ingredients or outputs.
- Uses RimWorld's standard CopyPasteUI buttons to copy/paste recipe configurations between biosculpters during the current game session.
- Provide optional BioDeathrest compatibility without a hard dependency or interference with its deathrest binding and nutrition system.

## Development principles

1. Target RimWorld 1.7 only.
2. Keep the core mod independent of BioDeathrest.
3. Delegate to native surgery workers and outcome handling wherever technically possible; do not emulate surgery by directly editing Hediffs.
4. Validate the entire sequence before committing ingredients or allowing entry.
5. Persist recipe and processing state so recovery cannot replay completed operations.

## Build

The project targets the RimWorld 1.7 runtime. Set `RimWorldManagedDir` to the game's managed assembly directory when building locally.

See [Docs/SURGERY_PIPELINE.md](Docs/SURGERY_PIPELINE.md) for the execution, validation, and recovery design.
