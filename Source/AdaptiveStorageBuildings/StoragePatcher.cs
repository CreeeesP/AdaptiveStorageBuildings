using AdaptiveStorage;
using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace AdaptiveStorageBuildings
{
    public static class StoragePatcher
    {
        public static void PatchAll()
        {
            int count = 0;
            foreach (var kvp in Main.Settings.BuildingConfigs)
            {
                if (!kvp.Value.Enabled)
                    continue;
                var def = DefDatabase<ThingDef>.GetNamed(kvp.Key, false);
                if (def == null)
                    continue;
                try
                {
                    PatchDef(def, kvp.Value);
                    count++;
                }
                catch (Exception ex)
                {
                    Log.Error($"AdaptiveStorageBuildings: Failed to patch {kvp.Key}: {ex.Message}");
                }
            }
            if (count > 0)
                Log.Message($"AdaptiveStorageBuildings: Patched {count} buildings");
        }

        public static void PatchSingleDef(ThingDef def, StorageConfig config)
        {
            if (!config.Enabled)
                return;
            PatchDef(def, config);
        }

        private static void PatchDef(ThingDef def, StorageConfig config)
        {
            def.thingClass = typeof(AdaptiveStorage.ThingClass);

            if (def.modExtensions == null)
                def.modExtensions = new List<DefModExtension>();
            if (!def.modExtensions.Any(e => e is AdaptiveStorage.Extension))
                def.modExtensions.Add(new AdaptiveStorage.Extension());

            if (def.building == null)
                def.building = new BuildingProperties();
            def.building.maxItemsInCell = config.MaxItemsPerCell;

            if (def.inspectorTabs == null)
                def.inspectorTabs = new List<Type>();
            else
                def.inspectorTabs.Clear();
            def.inspectorTabs.Add(typeof(ITab_Storage));

            if (def.inspectorTabsResolved == null)
                def.inspectorTabsResolved = new List<InspectTabBase>();
            else
                def.inspectorTabsResolved.Clear();
            def.inspectorTabsResolved.Add(InspectTabManager.GetSharedInstance(typeof(ITab_Storage)));

            if (def.building.fixedStorageSettings == null)
                def.building.fixedStorageSettings = new StorageSettings { filter = new ThingFilter() };
            if (def.building.fixedStorageSettings.filter.AllowedDefCount == 0)
                def.building.fixedStorageSettings.filter.SetAllowAll(null);

            if (def.building.defaultStorageSettings == null)
                def.building.defaultStorageSettings = new StorageSettings();
            def.building.defaultStorageSettings.CopyFrom(def.building.fixedStorageSettings);
            def.building.defaultStorageSettings.Priority = StoragePriority.Preferred;

            def.building.blueprintClass = typeof(Blueprint_Storage);
            def.building.storageGroupTag = "Shelf";
            def.building.preventDeteriorationOnTop = true;
            def.building.ignoreStoredThingsBeauty = true;
            def.drawGUIOverlay = true;

            if (def.blueprintDef != null)
            {
                def.blueprintDef.thingClass = typeof(Blueprint_Storage);
                def.blueprintDef.building = def.building;
            }
            if (def.frameDef != null)
                def.frameDef.building = def.building;

            EnsureGraphicsDefExists(def);
        }

        public static void UpdateExistingBuildings(ThingDef def, StorageConfig config)
        {
            if (!config.Enabled || Current.ProgramState != ProgramState.Playing)
                return;
            var maps = Find.Maps;
            if (maps == null)
                return;

            foreach (var map in maps)
            {
                var buildings = map.listerBuildings.allBuildingsColonist;
                for (int i = 0; i < buildings.Count; i++)
                {
                    var building = buildings[i];
                    if (building.def != def && building.def.entityDefToBuild != def)
                        continue;
                    if (building is ThingClass adaptive)
                    {
                        adaptive.CurrentSlotLimit = config.MaxItemsPerCell * adaptive.def.size.Area;
                        if (adaptive.settings != null)
                        {
                            adaptive.settings.filter.SetDisallowAll();
                            adaptive.settings.filter.SetAllowAll(null);
                        }
                        adaptive.Notify_SettingsChanged();
                    }
                }
            }
        }

        private static void EnsureGraphicsDefExists(ThingDef def)
        {
            if (GraphicsDef.Database.TryGetValue(def, out var existingList) && existingList.Count > 0)
                return;

            var data = StorageGraphicData.GetOrMakeFor(def.graphicData);
            if (data == null)
                return;

            var gDef = new GraphicsDef
            {
                defName = $"ASB_Auto_{def.defName}_Graphics",
                showContainedItems = false,
                showBaseGraphic = true,
                contentLabelStyle = DefDatabase<ContentLabelStyleDef>.GetNamed("TotalCount", false)
            };
            gDef.targetDefs.Add(def);

            var sg = new StorageGraphic();
            sg.graphicDatas.Add(data);
            sg.minimumStackCount = 0;
            sg.showContainedItems = false;
            sg.showBaseGraphic = true;
            gDef.graphics.Add(sg);

            if (!GraphicsDef.Database.TryGetValue(def, out var list))
            {
                list = new List<GraphicsDef>();
                GraphicsDef.Database[def] = list;
            }
            list.Add(gDef);

            gDef.ResolveReferences();
            foreach (var graphic in gDef.graphics)
                graphic.Initialize(gDef);
            gDef.graphics.Sort((x, y) => x.minimumStackCount.CompareTo(y.minimumStackCount));
        }
    }
}