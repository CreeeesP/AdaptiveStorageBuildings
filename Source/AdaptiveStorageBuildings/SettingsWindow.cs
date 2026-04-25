using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace AdaptiveStorageBuildings
{
    public static class SettingsWindow
    {
        private static Vector2 scrollPosition;
        private static string searchFilter = "";
        private static string selectedMod = "All";
        private static string selectedCategory = "All";
        private static Dictionary<string, List<ThingDef>> defsByMod;
        private static Dictionary<string, List<ThingDef>> defsByCategory;
        private static List<ThingDef> cachedFilteredDefs;

        public static void Draw(Rect inRect)
        {
            if (defsByMod == null)
                InitializeDefCache();

            var headerRect = inRect.TopPartPixels(60);
            var contentRect = new Rect(inRect.x, headerRect.yMax + 10f, inRect.width, inRect.height - headerRect.height - 20f);

            DrawHeader(headerRect);

            if (cachedFilteredDefs == null)
                cachedFilteredDefs = GetFilteredDefs();

            DrawCardsGrid(contentRect);
        }

        private static void DrawHeader(Rect inRect)
        {
            float filterWidth = 170f;
            float btnWidth = 120f;
            float spacing = 10f;

            var searchRect = new Rect(inRect.x, inRect.y, filterWidth, 30f);
            searchFilter = Widgets.TextField(searchRect, searchFilter) ?? "";

            if (!string.IsNullOrEmpty(searchFilter) && Widgets.ButtonImage(
                new Rect(searchRect.xMax - 20f, searchRect.y + 6f, 18f, 18f), TexButton.CloseXSmall))
            {
                searchFilter = "";
                cachedFilteredDefs = null;
            }

            var modRect = new Rect(searchRect.xMax + spacing, inRect.y, filterWidth, 30f);
            string modLabel = selectedMod == "All" ? "ASB.FilterAll".Translate().Resolve() : selectedMod;
            if (Widgets.ButtonText(modRect, "ASB.FilterMod".Translate(modLabel)))
                ShowModFilterMenu();

            var catRect = new Rect(modRect.xMax + spacing, inRect.y, filterWidth, 30f);
            string catLabel = selectedCategory == "All" ? "ASB.FilterAll".Translate().Resolve() : selectedCategory;
            if (Widgets.ButtonText(catRect, "ASB.FilterCategory".Translate(catLabel)))
                ShowCategoryFilterMenu();

            var resetRect = new Rect(catRect.xMax + spacing, inRect.y, btnWidth, 30f);
            if (Widgets.ButtonText(resetRect, "ASB.ResetAll".Translate()))
            {
                Find.WindowStack.Add(Dialog_MessageBox.CreateConfirmation(
                    "ASB.ResetAllConfirm".Translate(),
                    () =>
                    {
                        Main.Settings.BuildingConfigs.Clear();
                        Main.Settings.Write();
                        cachedFilteredDefs = null;
                    }));
            }
        }

        private static void ShowModFilterMenu()
        {
            var options = new List<FloatMenuOption> { new FloatMenuOption("ASB.FilterAll".Translate(), () => { selectedMod = "All"; cachedFilteredDefs = null; }) };
            if (defsByMod != null)
            {
                options.AddRange(defsByMod.Keys.OrderBy(n => n)
                    .Select(n => new FloatMenuOption(n, () => { selectedMod = n; cachedFilteredDefs = null; })));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void ShowCategoryFilterMenu()
        {
            var options = new List<FloatMenuOption> { new FloatMenuOption("ASB.FilterAll".Translate(), () => { selectedCategory = "All"; cachedFilteredDefs = null; }) };
            if (defsByCategory != null)
            {
                options.AddRange(defsByCategory.Keys.OrderBy(n => n)
                    .Select(n => new FloatMenuOption(n, () => { selectedCategory = n; cachedFilteredDefs = null; })));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static void DrawCardsGrid(Rect inRect)
        {
            var defs = cachedFilteredDefs ?? new List<ThingDef>();
            int columns = Mathf.Max(1, Mathf.FloorToInt(inRect.width / 250f));
            float spacing = 8f;
            float cardWidth = (inRect.width - 16f - (columns - 1) * spacing) / columns;
            float rowHeight = 72f;
            int rows = Mathf.CeilToInt((float)defs.Count / columns);
            float totalHeight = rows * (rowHeight + spacing);

            var viewRect = new Rect(0, 0, inRect.width - 16f, Mathf.Max(totalHeight, inRect.height));
            Widgets.BeginScrollView(inRect, ref scrollPosition, viewRect);

            if (defs.Count == 0)
            {
                float curY = 0f;
                Widgets.NoneLabel(ref curY, inRect.width - 16f, "ASB.NoBuildingsFound".Translate());
            }
            else
            {
                for (int i = 0; i < defs.Count; i++)
                {
                    int col = i % columns;
                    int row = i / columns;
                    var cardRect = new Rect(col * (cardWidth + spacing), row * (rowHeight + spacing), cardWidth, rowHeight);
                    DrawBuildingCard(cardRect, defs[i]);
                }
            }
            Widgets.EndScrollView();
        }

        private static void DrawBuildingCard(Rect cardRect, ThingDef def)
        {
            var config = Main.Settings.GetOrCreateConfig(def.defName);

            Widgets.DrawWindowBackground(cardRect);

            if (config.Enabled)
                Widgets.DrawBoxSolid(new Rect(cardRect.x, cardRect.y, 3f, cardRect.height), new Color(0.5f, 0.8f, 1f));

            var innerRect = cardRect.ContractedBy(8f);
            innerRect.xMin += 4f;

            Widgets.ThingIcon(new Rect(innerRect.x, innerRect.y + 8f, 48f, 48f), def);

            float labelX = innerRect.x + 56f;
            float labelWidth = innerRect.width - 56f - 8f;
            float curY = innerRect.y + 6f;

            float nameHeight = Text.CalcHeight(def.LabelCap, labelWidth);
            Widgets.Label(new Rect(labelX, curY, labelWidth, nameHeight), def.LabelCap);
            curY += nameHeight;

            Text.Font = GameFont.Tiny;
            GUI.color = Color.grey;
            string modName = def.modContentPack?.Name ?? "ASB.UnknownMod".Translate();
            float modHeight = Text.CalcHeight(modName, labelWidth);
            Widgets.Label(new Rect(labelX, curY, labelWidth, modHeight), modName);
            GUI.color = Color.white;

            if (config.Enabled)
            {
                curY += modHeight;
                GUI.color = new Color(0.5f, 0.8f, 1f);
                string statusText = "ASB.StorageStacks".Translate(config.MaxItemsPerCell).ToString();
                float statusHeight = Text.CalcHeight(statusText, labelWidth);
                Widgets.Label(new Rect(labelX, curY, labelWidth, statusHeight), statusText);
                GUI.color = Color.white;
            }

            Text.Font = GameFont.Small;

            if (Widgets.ButtonInvisible(cardRect))
            {
                Find.WindowStack.Add(new Dialog_BuildingStorageSettings(def, config));
            }
        }

        private static List<ThingDef> GetFilteredDefs()
        {
            var buildings = BuildingFinder.GetAllBuildings();

            if (selectedMod != "All")
                buildings = buildings.Where(d => (d.modContentPack?.Name ?? "ASB.UnknownMod".Translate()) == selectedMod).ToList();

            if (selectedCategory != "All")
                buildings = buildings.Where(d => d.designationCategory != null && (string)d.designationCategory.label == selectedCategory).ToList();

            if (!string.IsNullOrWhiteSpace(searchFilter))
            {
                string lower = searchFilter.ToLowerInvariant();
                buildings = buildings.Where(d => ((string)d.LabelCap).ToLowerInvariant().Contains(lower) || d.defName.ToLowerInvariant().Contains(lower)).ToList();
            }

            return buildings;
        }

        private static void InitializeDefCache()
        {
            var allBuildings = BuildingFinder.GetAllBuildings();
            defsByMod = allBuildings.Where(d => d.modContentPack != null).GroupBy(d => d.modContentPack.Name).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.OrderBy(d => (string)d.LabelCap).ToList());
            defsByCategory = allBuildings.Where(d => d.designationCategory != null).GroupBy(d => (string)d.designationCategory.label).OrderBy(g => g.Key).ToDictionary(g => g.Key, g => g.OrderBy(d => (string)d.LabelCap).ToList());
        }
    }
}