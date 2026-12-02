# Surgery execution design and safety gates

Target: RimWorld 1.7

## Current implementation

- A biosculpter component stores an ordered list of surgery RecipeDef names.
- Entries are pawn-independent. No Pawn or BodyPartRecord references are serialized.
- The editor permits repeated recipes, reordering, removal, recipe-declared fixed body-part targets, and generic left/right side intent.
- The editor uses RimWorld's standard CopyPasteUI controls with a session clipboard for transfer between biosculpters.
- A preflight resolver validates the configured recipes and resolves body-part targets against the actual assigned pawn through each recipe worker.
- The editor and resolver are configuration/preflight only. They do not start surgery or consume ingredients.

## Execution model

A biosculpter is not a normal medical work giver. Native surgery recipes are normally driven by a surgery job with a patient, surgeon, selected body part, medicine choice, ingredient selection, and the game's surgery outcome logic. Calling a recipe worker directly or manually applying its Hediff changes would bypass important vanilla behavior and modded RecipeWorker implementations.

The execution adapter must therefore be built against the exact 1.7 assemblies and must prove that it can preserve the native surgery context. Until that is verified, the mod must fail closed rather than simulate a successful operation.

## Required preflight

Before allowing the assigned pawn to enter:

1. Resolve the selected pawn from the biosculpter's native assignment/session.
2. Resolve every RecipeDef by defName and confirm it is still a surgery recipe.
3. Resolve each operation's target against that pawn's current anatomy and health state. A left/right intent must resolve to one unambiguous BodyPartRecord. A missing, ambiguous, already-removed, or incompatible target invalidates the entire sequence.
4. Evaluate recipe availability and all operation-specific requirements against the assigned pawn.
5. Build one aggregate ingredient manifest for the entire sequence, including the correct medicine quality and any implant/body-part items.
6. Reserve and haul the complete manifest. Do not start the cycle if any required item is unavailable.
7. Revalidate the full sequence and ingredient manifest immediately before entry/commit. If it no longer matches, release reservations and leave the pawn outside.

## Commit and recovery rules

- Ingredients must not be consumed during configuration, preflight, or hauling.
- Once the pawn enters, each operation must use native surgery success/failure and consumption semantics, or a verified adapter that delegates to them.
- An operation's consumed inputs and outputs must be committed exactly once.
- Removed parts and implants returned by native surgery must be retained as Things and ejected at completion.
- Interruption, destruction, save/load, power loss, or a failed operation must not duplicate consumed ingredients or silently delete outputs.
- The current operation index and any committed transaction state must be saved so load recovery cannot replay a completed operation.

## Body-part targeting

The persisted side selector is only intent. It is not proof that a pawn has a matching part. The runtime resolver must inspect the assigned pawn's BodyPartRecords and reject zero or multiple matches. The final target key should include enough anatomy identity to distinguish paired parts without storing a pawn-specific BodyPartRecord.

## BioDeathrest compatibility

BioDeathrest remains optional and must not be referenced as a compile-time dependency by the standalone assembly. Integration should be a separate compatibility layer that detects the mod at runtime and coordinates with its native deathrest binding/session. It must not replace or interfere with BioDeathrest's native nutrition storage, binding, or lifecycle.

## Not yet implemented

- Native surgery execution adapter and outcome handling
- Pawn assignment/target resolution
- Ingredient manifest calculation, hauling, and reservation
- Output ejection and interruption recovery
- Vanilla copy/paste clipboard integration
- Optional BioDeathrest compatibility
- RimWorld 1.7 compile and in-game tests
