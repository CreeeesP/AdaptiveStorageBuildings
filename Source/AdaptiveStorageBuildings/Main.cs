using Verse;
using UnityEngine;

namespace AdaptiveStorageBuildings
{
    public class Main : Mod
    {
        public static Settings Settings;

        public Main(ModContentPack content) : base(content)
        {
            Settings = GetSettings<Settings>();
        }

        public override string SettingsCategory() => "ASB.ModName".Translate();

        public override void DoSettingsWindowContents(Rect inRect) => SettingsWindow.Draw(inRect);
    }

    [StaticConstructorOnStartup]
    public static class Init
    {
        static Init() => StoragePatcher.PatchAll();
    }
}