using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Pawn-independent operation entry. The optional side selector is stored
    /// as intent ("Left"/"Right"), not as a BodyPartRecord from a specific pawn.
    /// A runtime resolver must still confirm that the assigned pawn has exactly
    /// one valid matching target before any ingredients are committed.
    /// </summary>
    public class OperationRecipeEntry : IExposable
    {
        public string recipeDefName;
        public string bodyPartDefName;
        public string bodyPartSide;

        public void ExposeData()
        {
            Scribe_Values.Look(ref recipeDefName, "recipeDefName");
            Scribe_Values.Look(ref bodyPartDefName, "bodyPartDefName");
            Scribe_Values.Look(ref bodyPartSide, "bodyPartSide");
        }
    }
}
