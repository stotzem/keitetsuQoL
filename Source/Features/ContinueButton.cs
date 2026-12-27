using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KeitetsuQoL.Features
{
    /// <summary>
    /// Adds a "Continue" button at the top of the main menu that loads the most recent save,
    /// autosaves included. The game's own checks for a different version or mod list still apply.
    /// </summary>
    public static class ContinueButton
    {
        /// <summary>The most recent save, or null. Cached, since the menu is drawn every frame.</summary>
        private static FileInfo latestSave;

        private static bool searched;

        /// <summary>True from the start of the main menu until its first button list is drawn.</summary>
        private static bool addToNextList;

        private static FileInfo LatestSave
        {
            get
            {
                // The first main menu may be initialized before the patches are applied.
                if (!searched)
                {
                    Refresh();
                }
                return latestSave;
            }
        }

        private static void Refresh()
        {
            searched = true;
            latestSave = GenFilePaths.AllSavedGameFiles.FirstOrDefault();
        }

        private static void Load()
        {
            // The file may have been deleted outside the game; the button then disappears.
            Refresh();
            if (latestSave != null)
            {
                GameDataSaveLoader.CheckVersionAndLoadGame(Path.GetFileNameWithoutExtension(latestSave.Name));
            }
        }

        /// <summary>A menu button with the name and date of the save as its tooltip.</summary>
        private class Option : ListableOption
        {
            private readonly FileInfo save;

            public Option(FileInfo save) : base("KeitetsuQoL_Continue".Translate(), Load)
            {
                this.save = save;
            }

            public override float DrawOption(Vector2 pos, float width)
            {
                float height = base.DrawOption(pos, width);
                var rect = new Rect(pos.x, pos.y, width, height);
                if (Mouse.IsOver(rect))
                {
                    TooltipHandler.TipRegion(rect, Path.GetFileNameWithoutExtension(save.Name) + "\n"
                        + save.LastWriteTime.ToString("yyyy-MM-dd HH:mm"));
                }
                return height;
            }
        }

        /// <summary>Looks for the latest save when the main menu opens, e.g. after leaving a game.</summary>
        [HarmonyPatch(typeof(MainMenuDrawer), nameof(MainMenuDrawer.Init))]
        private static class MainMenuDrawer_Init
        {
            private static void Postfix() => Refresh();
        }

        /// <summary>Looks again when the save list is reloaded, e.g. after deleting a save.</summary>
        [HarmonyPatch(typeof(Dialog_SaveFileList), "ReloadFiles")]
        private static class Dialog_SaveFileList_ReloadFiles
        {
            private static void Postfix() => Refresh();
        }

        /// <summary>This method also draws the in-game menu, which does not get the button.</summary>
        [HarmonyPatch(typeof(MainMenuDrawer), nameof(MainMenuDrawer.DoMainMenuControls))]
        private static class MainMenuDrawer_DoMainMenuControls
        {
            private static void Prefix() =>
                addToNextList = KeitetsuQoLMod.Settings.continueButton
                    && Current.ProgramState == ProgramState.Entry
                    && LatestSave != null;

            private static void Finalizer() => addToNextList = false;
        }

        /// <summary>The first list drawn by the main menu holds its buttons, the second the web links.</summary>
        [HarmonyPatch(typeof(OptionListingUtility), nameof(OptionListingUtility.DrawOptionListing))]
        private static class OptionListingUtility_DrawOptionListing
        {
            private static void Prefix(List<ListableOption> optList)
            {
                if (addToNextList)
                {
                    addToNextList = false;
                    optList.Insert(0, new Option(LatestSave));
                }
            }
        }
    }
}
