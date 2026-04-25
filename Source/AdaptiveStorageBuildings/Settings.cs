using System.Collections.Generic;
using Verse;

namespace AdaptiveStorageBuildings
{
    public class Settings : ModSettings
    {
        public Dictionary<string, StorageConfig> BuildingConfigs = new Dictionary<string, StorageConfig>();

        public StorageConfig GetOrCreateConfig(string defName)
        {
            if (!BuildingConfigs.TryGetValue(defName, out var config))
            {
                config = new StorageConfig();
                BuildingConfigs[defName] = config;
            }
            return config;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref BuildingConfigs, "BuildingConfigs");
            if (BuildingConfigs == null)
                BuildingConfigs = new Dictionary<string, StorageConfig>();
        }
    }

    public class StorageConfig : IExposable
    {
        public bool Enabled;
        public int MaxItemsPerCell;

        public StorageConfig()
        {
            Enabled = false;
            MaxItemsPerCell = 3;
        }

        public void ExposeData()
        {
            Scribe_Values.Look(ref Enabled, "Enabled");
            Scribe_Values.Look(ref MaxItemsPerCell, "MaxItemsPerCell", 3);
        }
    }
}