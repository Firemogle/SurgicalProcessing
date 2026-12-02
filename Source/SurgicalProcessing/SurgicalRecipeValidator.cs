using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Resolves a saved, pawn-independent sequence against the actual pawn
    /// assigned when processing is loaded. Resolved BodyPartRecords are
    /// temporary runtime values and are never written to the save.
    /// </summary>
    public static class SurgicalRecipeValidator
    {
        public sealed class ResolvedOperation
        {
            public RecipeDef Recipe;
            public BodyPartRecord TargetPart;
        }

        public static bool TryResolveSequence(
            Pawn pawn,
            IReadOnlyList<OperationRecipeEntry> entries,
            out List<ResolvedOperation> resolved,
            out string reason)
        {
            resolved = new List<ResolvedOperation>();
            reason = null;

            if (pawn == null || pawn.Destroyed || pawn.Dead)
            {
                reason = "The assigned pawn is missing, destroyed, or dead.";
                return false;
            }

            if (entries == null || entries.Count == 0)
            {
                reason = "No surgical operations have been configured.";
                return false;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                OperationRecipeEntry entry = entries[i];
                RecipeDef recipe = entry == null
                    ? null
                    : DefDatabase<RecipeDef>.GetNamedSilentFail(entry.recipeDefName);

                if (recipe == null || !recipe.IsSurgery)
                {
                    reason = "Operation " + (i + 1) + " references a missing or non-surgical recipe.";
                    resolved.Clear();
                    return false;
                }

                BodyPartRecord target;
                if (!TryResolveTarget(pawn, recipe, entry, out target, out reason))
                {
                    reason = "Operation " + (i + 1) + " (" + recipe.LabelCap + "): " + reason;
                    resolved.Clear();
                    return false;
                }

                resolved.Add(new ResolvedOperation
                {
                    Recipe = recipe,
                    TargetPart = target
                });
            }

            return true;
        }

        private static bool TryResolveTarget(
            Pawn pawn,
            RecipeDef recipe,
            OperationRecipeEntry entry,
            out BodyPartRecord target,
            out string reason)
        {
            target = null;
            reason = null;

            if (!recipe.targetsBodyPart)
            {
                if (!entry.bodyPartDefName.NullOrEmpty() || !entry.bodyPartSide.NullOrEmpty())
                {
                    reason = "This operation does not accept a body-part target.";
                    return false;
                }
                return true;
            }

            List<BodyPartRecord> candidates;
            try
            {
                candidates = recipe.Worker.GetPartsToApplyOn(pawn, recipe)?.ToList()
                    ?? new List<BodyPartRecord>();
            }
            catch (Exception ex)
            {
                reason = "The recipe worker could not enumerate valid body parts: " + ex.Message;
                return false;
            }

            if (!entry.bodyPartDefName.NullOrEmpty())
            {
                candidates = candidates
                    .Where(part => part != null && part.def != null &&
                        part.def.defName == entry.bodyPartDefName)
                    .ToList();
            }

            if (!entry.bodyPartSide.NullOrEmpty())
            {
                candidates = candidates.Where(part =>
                {
                    if (part == null) return false;
                    string label = part.Label ?? string.Empty;
                    string defName = part.def?.defName ?? string.Empty;
                    return label.IndexOf(entry.bodyPartSide, StringComparison.OrdinalIgnoreCase) >= 0 ||
                        defName.IndexOf(entry.bodyPartSide, StringComparison.OrdinalIgnoreCase) >= 0;
                }).ToList();
            }

            if (candidates.Count == 0)
            {
                reason = "No valid body part on the assigned pawn matches the configured target.";
                return false;
            }

            if (candidates.Count > 1)
            {
                reason = "The configured target matches more than one body part; choose a more specific target.";
                return false;
            }

            target = candidates[0];
            return true;
        }
    }
}
