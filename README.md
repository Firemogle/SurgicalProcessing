# Surgical Processing

A RimWorld 1.7 mod that adds configurable, reusable surgical processing recipes to biosculpter pods.

## Status

Early development. The repository is being scaffolded while the RimWorld 1.7 surgery and biosculpter APIs are mapped. No release build is available yet.

## Planned features

- Surgical Processing gizmo and recipe editor on compatible biosculpter pods.
- Dynamically discover medical operations from `RecipeDef` definitions.
- Store ordered, pawn-independent operation entries, including exact body-part targets (left/right).
- Copy/paste recipe configurations between pods using RimWorld's normal copy/paste settings.
- Preflight each selected operation against the assigned pawn and reserve/haul all required ingredients before entry.
- Process operations sequentially at one in-game hour per operation, using vanilla surgery mechanics wherever supported.
- Eject removed body parts at the end of processing and handle interruptions without duplicating or losing items.
- Optional BioDeathrest compatibility, without making BioDeathrest a hard dependency.

## Development principles

1. Target RimWorld 1.7 only.
2. Keep the core mod independent of BioDeathrest.
3. Prefer vanilla surgery and biosculpter APIs over reimplementing their behavior.
4. Validate the entire recipe before consuming ingredients or allowing the pawn to enter.
5. Persist recipe and processing state safely across saves.

## Build

The project will use locally supplied RimWorld 1.7 managed assemblies. Set `RimWorldManagedDir` to the game's `RimWorldWin64_Data/Managed` directory when building.
