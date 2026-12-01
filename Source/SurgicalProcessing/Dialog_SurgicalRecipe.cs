using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// First-pass recipe editor. The operation catalogue is sourced from
    /// RecipeDef.IsSurgery so modded medical recipes can appear automatically.
    /// Target-specific selection and vanilla-style copy/paste are subsequent
    /// implementation steps once the 1.7 surgery target API is verified.
    /// </summary>
    public class Dialog_SurgicalRecipe : Window
    {
        private readonly CompSurgicalProcessing comp;
        private Vector2 scrollPosition;

        public Dialog_SurgicalRecipe(CompSurgicalProcessing comp)
        {
            this.comp = comp;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override Vector2 InitialSize => new Vector2(620f, 700f);

        public override void DoWindowContents(Rect inRect)
        {
            Rect header = new Rect(inRect.x, inRect.y, inRect.width, 36f);
            Widgets.Label(header, "Surgical Processing — Recipe Configuration");
            Rect listRect = new Rect(inRect.x, inRect.y + 42f, inRect.width, inRect.height - 92f);
            List<RecipeDef> surgeries = DefDatabase<RecipeDef>.AllDefs
                .Where(recipe => recipe.IsSurgery)
                .OrderBy(recipe => recipe.label)
                .ToList();

            float rowHeight = 30f;
            Rect viewRect = new Rect(0f, 0f, listRect.width - 16f, surgeries.Count * rowHeight);
            Widgets.BeginScrollView(listRect, ref scrollPosition, viewRect);
            float y = 0f;
            foreach (RecipeDef recipe in surgeries)
            {
                Rect row = new Rect(0f, y, viewRect.width, rowHeight);
                bool selected = comp.Operations.Any(entry => entry.recipeDefName == recipe.defName);
                if (Widgets.ButtonText(new Rect(row.x, row.y, row.width, row.height),
                    (selected ? "✓  " : "+  ") + recipe.LabelCap))
                {
                    List<OperationRecipeEntry> updated = comp.Operations
                        .Select(entry => new OperationRecipeEntry
                        {
                            recipeDefName = entry.recipeDefName,
                            bodyPartDefName = entry.bodyPartDefName
                        }).ToList();

                    if (selected)
                        updated.RemoveAll(entry => entry.recipeDefName == recipe.defName);
                    else
                        updated.Add(new OperationRecipeEntry
                        {
                            recipeDefName = recipe.defName,
                            bodyPartDefName = null
                        });

                    comp.SetOperations(updated);
                }
                y += rowHeight;
            }
            Widgets.EndScrollView();

            Rect footer = new Rect(inRect.x, inRect.yMax - 42f, inRect.width, 36f);
            Widgets.Label(footer, "Selected operations: " + comp.Operations.Count);
        }
    }
}
