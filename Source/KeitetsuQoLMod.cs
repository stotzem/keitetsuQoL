using System.IO.Compression;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace KeitetsuQoL
{
    /// <summary>Entry point: loads the settings and hosts the settings page.</summary>
    public class KeitetsuQoLMod : Mod
    {
        public static KeitetsuQoLSettings Settings { get; private set; }

        public KeitetsuQoLMod(ModContentPack content) : base(content)
        {
            Settings = GetSettings<KeitetsuQoLSettings>();
        }

        public override string SettingsCategory() => "KeitetsuQoL_SettingsCategory".Translate();

        public override void DoSettingsWindowContents(Rect inRect)
        {
            var listing = new Listing_Standard();
            listing.Begin(inRect);
            listing.CheckboxLabeled("KeitetsuQoL_continueButton".Translate(), ref Settings.continueButton,
                "KeitetsuQoL_continueButton_Desc".Translate());
            listing.CheckboxLabeled("KeitetsuQoL_saveCompression".Translate(), ref Settings.saveCompression,
                "KeitetsuQoL_saveCompression_Desc".Translate());
            CompressionLevelOption(listing, CompressionLevel.Fastest);
            CompressionLevelOption(listing, CompressionLevel.Optimal);
            CompressionLevelOption(listing, CompressionLevel.SmallestSize);
            listing.End();
        }

        private static void CompressionLevelOption(Listing_Standard listing, CompressionLevel level)
        {
            string key = "KeitetsuQoL_CompressionLevel_" + level;
            if (listing.RadioButton(key.Translate(), Settings.saveCompressionLevel == level, 24f,
                (key + "_Desc").Translate()))
            {
                Settings.saveCompressionLevel = level;
            }
        }
    }

    /// <summary>
    /// Applies the Harmony patches. This happens here and not in the <see cref="Mod"/> constructor,
    /// which does not run on the main thread: patching a class like MainMenuDrawer there could run
    /// its static constructor, and textures must be loaded on the main thread.
    /// The patches check their setting on every call, so they are always applied.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class HarmonyPatches
    {
        static HarmonyPatches()
        {
            new Harmony("keitetsu.KeitetsuQoL").PatchAll(typeof(HarmonyPatches).Assembly);
        }
    }
}
