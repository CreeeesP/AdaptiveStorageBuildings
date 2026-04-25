using RimWorld;
using UnityEngine;
using Verse;

namespace AdaptiveStorageBuildings
{
    public class Dialog_BuildingStorageSettings : Window
    {
        private readonly ThingDef def;
        private readonly StorageConfig config;
        private int tempMaxItems;
        private bool tempEnabled;
        private readonly ThingFilter workingFilter;
        private readonly ThingFilterUI.UIState filterUIState = new ThingFilterUI.UIState();

        public override Vector2 InitialSize => new Vector2(700f, 600f);

        public Dialog_BuildingStorageSettings(ThingDef buildingDef, StorageConfig storageConfig)
        {
            def = buildingDef;
            config = storageConfig;
            forcePause = true;
            doCloseX = true;
            closeOnClickedOutside = true;
            absorbInputAroundWindow = true;

            tempEnabled = config.Enabled;
            tempMaxItems = config.MaxItemsPerCell;

            if (def.building == null)
                def.building = new BuildingProperties();
            if (def.building.fixedStorageSettings == null)
                def.building.fixedStorageSettings = new StorageSettings();
            if (def.building.fixedStorageSettings.filter == null)
            {
                def.building.fixedStorageSettings.filter = new ThingFilter();
                def.building.fixedStorageSettings.filter.SetAllowAll(null);
            }

            workingFilter = def.building.fixedStorageSettings.filter;
        }

        public override void DoWindowContents(Rect inRect)
        {
            var titleRect = inRect.TopPartPixels(40f);
            var buttonRect = inRect.BottomPartPixels(40f);
            var contentRect = new Rect(inRect.x, titleRect.yMax, inRect.width, inRect.height - titleRect.height - buttonRect.height - 10f);

            Text.Font = GameFont.Medium;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(titleRect, "ASB.ConfigureTitle".Translate(def.LabelCap));
            Text.Font = GameFont.Small;
            Text.Anchor = TextAnchor.UpperLeft;
            Widgets.DrawLineHorizontal(titleRect.x, titleRect.yMax - 5f, titleRect.width);

            var leftRect = contentRect.LeftPart(0.28f);
            var rightRect = contentRect.RightPart(0.72f);

            var listing = new Listing_Standard();
            listing.Begin(leftRect);

            listing.CheckboxLabeled("ASB.EnableStorage".Translate(), ref tempEnabled);

            if (tempEnabled)
            {
                listing.GapLine();
                listing.Label("ASB.StacksPerCell".Translate(tempMaxItems));
                tempMaxItems = (int)listing.Slider(tempMaxItems, 1f, 20f);
                tempMaxItems = Mathf.Clamp(tempMaxItems, 1, 20);
                listing.GapLine();
                listing.Label("ASB.TotalCapacity".Translate(tempMaxItems * def.size.Area));
            }

            listing.End();

            if (tempEnabled)
            {
                Widgets.DrawBox(rightRect);
                var filterRect = rightRect.ContractedBy(5f);
                var filterLabelRect = filterRect.TopPartPixels(24f);

                Text.Font = GameFont.Medium;
                Widgets.Label(filterLabelRect, "ASB.StorageFilter".Translate());
                Text.Font = GameFont.Small;

                var filterContentRect = new Rect(filterRect.x, filterLabelRect.yMax + 5f, filterRect.width, filterRect.height - filterLabelRect.height - 5f);

                if (Event.current.type == EventType.ScrollWheel && Mouse.IsOver(filterRect))
                {
                    filterUIState.scrollPosition.y += Event.current.delta.y * 20f;
                    Event.current.Use();
                }

                ThingFilterUI.DoThingFilterConfigWindow(filterContentRect, filterUIState, workingFilter,
                    StorageSettings.EverStorableFixedSettings().filter, 1, null, null, false, false, false, null, null);
            }

            DrawBottomButtons(buttonRect);
        }

        private void DrawBottomButtons(Rect rect)
        {
            float btnWidth = 120f;
            var cancelRect = new Rect(rect.xMax - btnWidth, rect.y, btnWidth, rect.height);
            var acceptRect = new Rect(cancelRect.x - btnWidth - 10f, rect.y, btnWidth, rect.height);
            var resetRect = new Rect(acceptRect.x - btnWidth - 10f, rect.y, btnWidth, rect.height);

            if (Widgets.ButtonText(cancelRect, "ASB.Cancel".Translate()))
                Close();
            if (Widgets.ButtonText(acceptRect, "ASB.Accept".Translate()))
            {
                ApplyChanges();
                Close();
            }
            if (Widgets.ButtonText(resetRect, "ASB.Reset".Translate()))
                ResetToDefaults();
        }

        private void ApplyChanges()
        {
            config.Enabled = tempEnabled;
            config.MaxItemsPerCell = tempMaxItems;

            Main.Settings.BuildingConfigs[def.defName] = config;
            Main.Settings.Write();

            if (config.Enabled)
            {
                StoragePatcher.PatchSingleDef(def, config);
                if (Current.ProgramState == ProgramState.Playing)
                    StoragePatcher.UpdateExistingBuildings(def, config);
            }
        }

        private void ResetToDefaults()
        {
            tempEnabled = false;
            tempMaxItems = 3;
            workingFilter.SetAllowAll(null);
        }
    }
}