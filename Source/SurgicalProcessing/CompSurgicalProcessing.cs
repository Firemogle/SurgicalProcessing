using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Configuration holder for a biosculpter's generic surgical recipe.
    /// Execution is deliberately not enabled until the surgery adapter can
    /// invoke the game's native surgery pipeline without bypassing its checks.
    /// </summary>
    public class CompSurgicalProcessing : ThingComp
    {
        private List<OperationRecipeEntry> operations = new List<OperationRecipeEntry>();

        public IReadOnlyList<OperationRecipeEntry> Operations => operations;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Collections.Look(ref operations, "surgicalOperations", LookMode.Deep);
            if (Scribe.mode == LoadSaveMode.PostLoadInit && operations == null)
                operations = new List<OperationRecipeEntry>();
        }

        public override IEnumerable<Gizmo> CompGetGizmosExtra()
        {
            foreach (Gizmo gizmo in base.CompGetGizmosExtra())
                yield return gizmo;

            if (parent.Faction != Faction.OfPlayer)
                yield break;

            yield return new Command_Action
            {
                defaultLabel = "Surgical Processing",
                defaultDesc = "Configure an ordered sequence of medical operations for this biosculpter.",
                action = () => Find.WindowStack.Add(new Dialog_SurgicalRecipe(this))
            };
        }

        public void SetOperations(IEnumerable<OperationRecipeEntry> entries)
        {
            operations = entries?.Select(entry => new OperationRecipeEntry
            {
                recipeDefName = entry.recipeDefName,
                bodyPartDefName = entry.bodyPartDefName,
                bodyPartSide = entry.bodyPartSide
            }).ToList() ?? new List<OperationRecipeEntry>();
        }
    }
}
