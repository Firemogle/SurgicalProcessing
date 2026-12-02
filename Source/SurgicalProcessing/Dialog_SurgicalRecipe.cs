using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Firemogle.SurgicalProcessing
{
    /// <summary>
    /// Ordered, pawn-independent operation sequence editor.
    /// Entries are intentionally allowed to repeat: two operations using the
    /// same RecipeDef can be required at different points in a treatment plan.
    /// </summary>
    public class Dialog_SurgicalRecipe : Window
    {
        private static List<OperationRecipeEntry> recipeClipboard;
        private readonly CompSurgicalProcessing comp;
        private Vector2 availableScroll;
        private Vector2 sequenceScroll;

        public Dialog_SurgicalRecipe(CompSurgicalProcessing comp)
        {
            this.comp = comp;
            doCloseX = true;
            forcePause = true;
            absorbInputAroundWindow = true;
            closeOnClickedOutside = true;
        }

        public override Vector2 InitialSize => new Vector2(760f, 720f);

        public override void DoWindowContents(Rect inRect)
        {
            Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width - 48f, 34f),
                "Surgical Processing — Recipe Configuration");
            Rect copyPasteRect = new Rect(inRect.xMax - 42f, inRect.y, 42f, 32f);
            CopyPasteUI.DoCopyPasteButtons(copyPasteRect, CopyToClipboard,
                recipeClipboard == null ? null : PasteFromClipboard);

            float columnGap = 12f;
            float columnWidth = (inRect.width - columnGap) / 2f;
            Rect availableRect = new Rect(inRect.x, inRect.y + 42f, columnWidth, inRect.height - 100f);
            Rect sequenceRect = new Rect(availableRect.xMax + columnGap, availableRect.y,
                columnWidth, availableRect.height);

            Widgets.Label(new Rect(availableRect.x, availableRect.y, availableRect.width, 28f),
                "Available operations");
            Rect availableList = new Rect(availableRect.x, availableRect.y + 30f,
                availableRect.width, availableRect.height - 30f);

            List<RecipeDef> surgeries = DefDatabase<RecipeDef>.AllDefs
                .Where(recipe => recipe.IsSurgery)
                .OrderBy(recipe => recipe.label)
                .ToList();

            float rowHeight = 32f;
            Rect availableView = new Rect(0f, 0f, availableList.width - 16f,
                surgeries.Count * rowHeight);
            Widgets.BeginScrollView(availableList, ref availableScroll, availableView);
            float y = 0f;
            foreach (RecipeDef recipe in surgeries)
            {
                Rect row = new Rect(0f, y, availableView.width, rowHeight);
                Widgets.Label(new Rect(row.x + 4f, row.y, row.width - 78f, row.height),
                    recipe.LabelCap);
                if (Widgets.ButtonText(new Rect(row.xMax - 70f, row.y + 2f, 66f, 28f), "Add"))
                    AddOperation(recipe);
                y += rowHeight;
            }
            Widgets.EndScrollView();

            Widgets.Label(new Rect(sequenceRect.x, sequenceRect.y, sequenceRect.width, 28f),
                "Processing order (" + comp.Operations.Count + ")");
            Rect sequenceList = new Rect(sequenceRect.x, sequenceRect.y + 30f,
                sequenceRect.width, sequenceRect.height - 30f);
            float sequenceRowHeight = 62f;
            Rect sequenceView = new Rect(0f, 0f, sequenceList.width - 16f,
                comp.Operations.Count * sequenceRowHeight);
            Widgets.BeginScrollView(sequenceList, ref sequenceScroll, sequenceView);

            for (int i = 0; i < comp.Operations.Count; i++)
            {
                OperationRecipeEntry entry = comp.Operations[i];
                RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(entry.recipeDefName);
                string label = recipe == null ? "Missing recipe: " + entry.recipeDefName : recipe.LabelCap;
                Rect row = new Rect(0f, i * sequenceRowHeight, sequenceView.width, sequenceRowHeight);
                BodyPartDef targetDef = entry.bodyPartDefName.NullOrEmpty()
                    ? null : DefDatabase<BodyPartDef>.GetNamedSilentFail(entry.bodyPartDefName);
                string target = targetDef != null ? targetDef.LabelCap :
                    (entry.bodyPartSide.NullOrEmpty() ? "Any target" : entry.bodyPartSide + " side");
                Widgets.Label(new Rect(row.x + 4f, row.y + 2f, row.width - 8f, 24f),
                    (i + 1) + ". " + label + " — " + target);

                float buttonY = row.y + 29f;
                float buttonWidth = (row.width - 24f) / 4f;
                if (Widgets.ButtonText(new Rect(row.x + 2f, buttonY, buttonWidth, 27f), "Up"))
                    MoveOperation(i, i - 1);
                if (Widgets.ButtonText(new Rect(row.x + 8f + buttonWidth, buttonY, buttonWidth, 27f), "Down"))
                    MoveOperation(i, i + 1);
                Rect targetButton = new Rect(row.x + 14f + buttonWidth * 2f, buttonY, buttonWidth, 27f);
                if (recipe != null && recipe.targetsBodyPart)
                {
                    if (Widgets.ButtonText(targetButton, "Target"))
                        ChooseSide(i);
                }
                else
                {
                    Widgets.Label(targetButton, "No target");
                }
                if (Widgets.ButtonText(new Rect(row.x + 20f + buttonWidth * 3f, buttonY, buttonWidth, 27f), "Remove"))
                    RemoveOperation(i);
            }
            Widgets.EndScrollView();

            Rect footer = new Rect(inRect.x, inRect.yMax - 48f, inRect.width, 42f);
            Widgets.Label(footer,
                "Each entry runs in order. Total planned duration: " +
                (comp.Operations.Count) + " in-game hour(s).");
        }

        private void ChooseSide(int index)
        {
            if (index < 0 || index >= comp.Operations.Count) return;
            RecipeDef selectedRecipe = DefDatabase<RecipeDef>.GetNamedSilentFail(comp.Operations[index].recipeDefName);
            if (selectedRecipe == null || !selectedRecipe.targetsBodyPart) return;
            List<FloatMenuOption> options = new List<FloatMenuOption>();
            options.Add(new FloatMenuOption("Any target", () => SetTarget(index, null, null)));
            options.Add(new FloatMenuOption("Left side (resolve at loading)", () => SetTarget(index, null, "Left")));
            options.Add(new FloatMenuOption("Right side (resolve at loading)", () => SetTarget(index, null, "Right")));

            RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail(comp.Operations[index].recipeDefName);
            foreach (Def bodyPart in GetFixedBodyPartDefs(recipe))
            {
                string defName = bodyPart.defName;
                options.Add(new FloatMenuOption(bodyPart.LabelCap, () => SetTarget(index, defName, null)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void SetTarget(int index, string bodyPartDefName, string side)
        {
            List<OperationRecipeEntry> updated = CloneOperations();
            if (index < 0 || index >= updated.Count) return;
            updated[index].bodyPartDefName = bodyPartDefName;
            updated[index].bodyPartSide = side;
            comp.SetOperations(updated);
        }

        // Read the fixed-target list reflectively so the editor remains tolerant
        // of visibility changes between RimWorld minor releases.
        private static IEnumerable<Def> GetFixedBodyPartDefs(RecipeDef recipe)
        {
            if (recipe == null) yield break;
            Type type = recipe.GetType();
            object value = null;
            while (type != null && value == null)
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public |
                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
                FieldInfo field = type.GetField("appliedOnFixedBodyParts", flags);
                if (field != null) value = field.GetValue(recipe);
                if (value == null)
                {
                    PropertyInfo property = type.GetProperty("appliedOnFixedBodyParts", flags);
                    if (property != null && property.GetIndexParameters().Length == 0)
                        value = property.GetValue(recipe, null);
                }
                type = type.BaseType;
            }

            if (value is IEnumerable enumerable)
            {
                foreach (object item in enumerable)
                    if (item is Def def)
                        yield return def;
            }
        }

        private void CopyToClipboard()
        {
            recipeClipboard = CloneOperations();
        }

        private void PasteFromClipboard()
        {
            if (recipeClipboard == null) return;
            comp.SetOperations(recipeClipboard);
        }

        private void AddOperation(RecipeDef recipe)
        {
            List<OperationRecipeEntry> updated = CloneOperations();
            updated.Add(new OperationRecipeEntry { recipeDefName = recipe.defName });
            comp.SetOperations(updated);
        }

        private void RemoveOperation(int index)
        {
            List<OperationRecipeEntry> updated = CloneOperations();
            if (index < 0 || index >= updated.Count) return;
            updated.RemoveAt(index);
            comp.SetOperations(updated);
        }

        private void MoveOperation(int from, int to)
        {
            List<OperationRecipeEntry> updated = CloneOperations();
            if (from < 0 || from >= updated.Count || to < 0 || to >= updated.Count) return;
            OperationRecipeEntry item = updated[from];
            updated.RemoveAt(from);
            updated.Insert(to, item);
            comp.SetOperations(updated);
        }

        private List<OperationRecipeEntry> CloneOperations()
        {
            return comp.Operations.Select(entry => new OperationRecipeEntry
            {
                recipeDefName = entry.recipeDefName,
                bodyPartDefName = entry.bodyPartDefName,
                bodyPartSide = entry.bodyPartSide
            }).ToList();
        }
    }
}
