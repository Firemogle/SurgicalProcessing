# Surgery execution design and safety gates

Target: RimWorld 1.7

## Current implementation

- A biosculpter component stores an ordered list of surgery RecipeDef names.
- Entries are pawn-independent. No Pawn or BodyPartRecord references are serialized.
- The editor permits repeated recipes, reordering, removal, recipe-declared fixed body-part targets, and generic left/right side intent.
- The editor uses RimWorld's standard CopyPasteUI controls with a session clipboard for transfer between biosculpters.
- A preflight resolver reads the pawn selected by the vanilla biosculpter cycle workflow (`queuedPawn`) and resolves body-part targets against that pawn through each recipe worker.
- The native biosculpter already owns pawn selection and loading-job orchestration; the implementation will extend that workflow rather than replace pawn entry.
- The editor and resolver are configuration/preflight only. They do not start surgery or consume ingredients.
- The editor only exposes target controls for recipes that declare body-part targeting.

## Execution model

A biosculpter is not a normal medical work giver. Native surgery recipes are normally driven by a surgery job with a patient, surgeon, selected body part, medicine choice, ingredient selection, and the game's surgery outcome logic. Calling a recipe worker directly or manually applying its Hediff changes would bypass important vanilla behavior and modded RecipeWorker implementations.

The execution adapter must therefore be built against the exact 1.7 assemblies and must prove that it can preserve the native surgery context. Until that is verified, the mod must fail closed rather than simulate a successful operation.


## Autonomous surgery profile

The selected operator model is an autonomous pod using the ordinary multiplicative RimWorld surgery-success formula, with a fixed operator profile:

- Medical skill 15: base Medical Surgery Success Chance 1.00
- Manipulation 1.00 and sight 1.00 (uninjured baseline)
- Bed base factor 1.20
- Vitals monitor facility offset +0.05, additive to the bed base before environment modifiers
- Room cleanliness 1.06
- Light 1.00 (full light)
- Outdoors 1.00 (indoors)
- Bed quality 1.05 (Good)
- Inspired Surgery 1.00 (not applicable to an autonomous machine)

The resulting fixed bed/environment factor is (1.20 + 0.05) × 1.06 × 1.00 × 1.00 × 1.05 = 1.39125.

At runtime, each operation must additionally use the Medical Potency of the medicine actually consumed for that operation and that RecipeDef's own surgery-success multiplier. If no medicine is used, use RimWorld's medicine-free potency value; do not substitute 1.0. Apply the normal 98% maximum to ordinary success chances. Recipes with a special can't-fail outcome or custom SurgeryOutcomeEffect must retain their native semantics.

The profile intentionally does not grant the Medical Specialist role multiplier or Inspired Surgery, because the pod has no colonist operator. The autonomous profile constants and calculation are in `AutonomousSurgeryProfile.cs`.

## Native surgery execution constraint

The vanilla surgery pipeline is not a simple recipe transform. A medical bill is attached to the patient, and its completion calls the recipe worker with the patient, selected BodyPartRecord, operating pawn, ingredients, and Bill_Medical context. Vanilla surgery workers use that operating pawn to calculate surgery success from medical surgery stats, bed surgery factor, medicine potency, recipe-specific factors, and (where applicable) Inspired Surgery. Some modded workers may also inspect the operating pawn or medical bill.

A biosculpter has no natural operating pawn. The colonist who hauls ingredients is not automatically a surgeon, and passing null to native surgery workers is not safe. The implementation must not silently pretend that a direct ApplyOnPawn call is equivalent to a normal surgery.

Before the execution adapter is finalized, the design needs an explicit operating model:
- **Colonist-operated:** a designated/selected doctor is the operating pawn; their medical surgery stat and normal medicine modifiers determine outcomes.
- **Autonomous pod:** the pod supplies a defined machine surgery capability and failure model. Native workers that require a real operating pawn or Bill_Medical context must be adapted or excluded with a clear reason.

This is a gameplay decision, not just an implementation detail. The current target resolver is deliberately separate from surgery execution so this choice can be made without rewriting recipe storage or target selection.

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
