using System.Collections.Generic;
using System.Linq;
using Verse;

namespace AdaptiveStorageBuildings
{
    public static class BuildingFinder
    {
        public static List<ThingDef> GetAllBuildings()
        {
            return DefDatabase<ThingDef>.AllDefs
                .Where(d => d.category == ThingCategory.Building && d.designationCategory != null)
                .OrderBy(d => (string)d.designationCategory.label)
                .ThenBy(d => (string)d.LabelCap)
                .ToList();
        }
    }
}