using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Pawn-independent recipe entry. Body-part targets are stored by defName,
    /// never as references to a particular pawn's health tracker.
    /// </summary>
    public class OperationRecipeEntry : IExposable
    {
        public string recipeDefName;
        public string bodyPartDefName;

        public void ExposeData()
        {
            Scribe_Values.Look(ref recipeDefName, "recipeDefName");
            Scribe_Values.Look(ref bodyPartDefName, "bodyPartDefName");
        }
    }
}
