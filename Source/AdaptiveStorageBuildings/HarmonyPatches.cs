using HarmonyLib;
using RimWorld;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Verse;

namespace AdaptiveStorageBuildings
{
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        static HarmonyPatches()
        {
            var harmony = new Harmony("CreeeesP.AdaptiveStorageBuildings");

            harmony.Patch(AccessTools.Method(typeof(Frame), nameof(Frame.CompleteConstruction)),
                prefix: new HarmonyMethod(typeof(HarmonyPatches), nameof(FixStorageSettingsCopy)));

            var targetMethods = new MethodBase[]
            {
                AccessTools.Method(typeof(Listing_TreeThingFilter), "DoCategoryChildren"),
                AccessTools.Method(typeof(QuickSearchFilter), "Matches", new[] { typeof(ThingDef) })
            };
            foreach (var m in targetMethods)
                harmony.Patch(m, transpiler: new HarmonyMethod(typeof(HarmonyPatches), nameof(FixHiddenItemsManager)));
        }

        public static void FixStorageSettingsCopy(Frame __instance)
        {
            if (__instance.storageSettings == null && __instance.GetParentStoreSettings() != null)
            {
                __instance.storageSettings = new StorageSettings();
                __instance.storageSettings.CopyFrom(__instance.GetParentStoreSettings());
            }
        }

        public static IEnumerable<CodeInstruction> FixHiddenItemsManager(IEnumerable<CodeInstruction> instructions)
        {
            var codes = new List<CodeInstruction>(instructions);
            codes.RemoveAll(c => c.operand is MethodInfo m && m.Name == "get_HiddenItemsManager" && m.DeclaringType == typeof(Find));
            for (int i = 0; i < codes.Count; i++)
            {
                if (codes[i].operand is MethodInfo m && m.Name == "Hidden" && m.DeclaringType == typeof(HiddenItemsManager))
                    codes[i].operand = AccessTools.Method(typeof(HarmonyPatches), nameof(ThingIsHidden));
            }
            return codes;
        }

        public static bool ThingIsHidden(ThingDef def)
        {
            if (def == null || Current.Game == null || Find.HiddenItemsManager == null) return false;
            return Find.HiddenItemsManager.Hidden(def);
        }
    }
}