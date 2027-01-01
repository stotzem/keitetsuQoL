using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace KeitetsuQoL.Features
{
    /// <summary>
    /// Shows in the save and load dialogs whether a saved game is compressed. This does not depend
    /// on the setting: with the compression off, it shows which saves still need the mod.
    /// Clicking the icon opens a menu to compress or decompress this save or all saves.
    /// </summary>
    [StaticConstructorOnStartup]
    public static class SaveCompressionIcon
    {
        private const float Size = 18f;

        private static readonly Texture2D CompressedIcon =
            ContentFinder<Texture2D>.Get("KeitetsuQoL/SaveCompressed");

        private static readonly Texture2D UncompressedIcon =
            ContentFinder<Texture2D>.Get("KeitetsuQoL/SaveUncompressed");

        /// <summary>Filled by the game's background task that reads the versions of the saves.</summary>
        private static readonly ConditionalWeakTable<SaveFileInfo, object> Compressed =
            new ConditionalWeakTable<SaveFileInfo, object>();

        private static readonly AccessTools.FieldRef<Dialog_FileList, List<SaveFileInfo>> Files =
            AccessTools.FieldRefAccess<Dialog_FileList, List<SaveFileInfo>>("files");

        private static readonly Action<Dialog_FileList> ReloadFiles =
            AccessTools.MethodDelegate<Action<Dialog_FileList>>(
                AccessTools.Method(typeof(Dialog_FileList), "ReloadFiles"));

        private static string Megabytes(long bytes) => (bytes / 1e6).ToString("F1") + " MB";

        private static void OpenMenu(SaveFileInfo clicked, bool compressed)
        {
            // Saves whose state is not known yet are still being read by the game.
            var dialog = Find.WindowStack.WindowOfType<Dialog_SaveFileList>();
            List<FileInfo> With(bool state) => dialog == null
                ? new List<FileInfo>()
                : Files(dialog).Where(f => Compressed.TryGetValue(f, out object value) && (bool)value == state)
                    .Select(f => f.FileInfo).ToList();
            List<FileInfo> plain = With(false);
            List<FileInfo> packed = With(true);

            var options = new List<FloatMenuOption>
            {
                new FloatMenuOption(
                    (compressed ? "KeitetsuQoL_DecompressSave" : "KeitetsuQoL_CompressSave").Translate(),
                    () => Convert(new List<FileInfo> { clicked.FileInfo }, !compressed)),
            };
            if (plain.Count > 0)
            {
                options.Add(new FloatMenuOption("KeitetsuQoL_CompressAll".Translate(plain.Count),
                    () => Convert(plain, true)));
            }
            if (packed.Count > 0)
            {
                options.Add(new FloatMenuOption("KeitetsuQoL_DecompressAll".Translate(packed.Count),
                    () => Convert(packed, false)));
            }
            Find.WindowStack.Add(new FloatMenu(options));
        }

        /// <summary>Converts the saves behind the game's "please wait" box; a failed save stays unchanged.</summary>
        private static void Convert(List<FileInfo> saves, bool compress)
        {
            LongEventHandler.QueueLongEvent(() =>
            {
                int done = 0;
                long before = 0;
                long after = 0;
                var failed = new List<string>();
                foreach (FileInfo save in saves)
                {
                    try
                    {
                        long oldSize = new FileInfo(save.FullName).Length;
                        SaveConverter.Convert(save.FullName, compress);
                        before += oldSize;
                        after += new FileInfo(save.FullName).Length;
                        done++;
                    }
                    catch (Exception ex)
                    {
                        Log.Error($"[KeitetsuQoL] Could not convert the save {save.Name}: {ex}");
                        failed.Add(Path.GetFileNameWithoutExtension(save.Name));
                    }
                }

                if (Find.WindowStack.WindowOfType<Dialog_SaveFileList>() is Dialog_SaveFileList dialog)
                {
                    ReloadFiles(dialog);
                }
                if (done > 0)
                {
                    Messages.Message((compress ? "KeitetsuQoL_CompressedSaves" : "KeitetsuQoL_DecompressedSaves")
                        .Translate(done, Megabytes(before), Megabytes(after)),
                        MessageTypeDefOf.TaskCompletion, false);
                }
                if (failed.Count > 0)
                {
                    Messages.Message("KeitetsuQoL_ConvertFailed".Translate(string.Join(", ", failed)),
                        MessageTypeDefOf.RejectInput, false);
                }
            }, "KeitetsuQoL_ConvertingSaves", false, null);
        }

        /// <summary>The same class is used for scenarios, mod lists etc., which are never compressed.</summary>
        private static bool IsSavedGame(SaveFileInfo info) =>
            info.FileInfo.Extension == GenFilePaths.SavedGameExtension;

        [HarmonyPatch(typeof(SaveFileInfo), nameof(SaveFileInfo.LoadData))]
        private static class SaveFileInfo_LoadData
        {
            private static void Postfix(SaveFileInfo __instance)
            {
                if (IsSavedGame(__instance))
                {
                    using FileStream file = File.OpenRead(__instance.FileInfo.FullName);
                    Compressed.AddOrUpdate(__instance, SaveCompression.IsCompressed(file));
                }
            }
        }

        /// <summary>Draws the icon below the date, to the right of the game version.</summary>
        [HarmonyPatch(typeof(Dialog_FileList), nameof(Dialog_FileList.DrawDateAndVersion))]
        private static class Dialog_FileList_DrawDateAndVersion
        {
            private static void Postfix(SaveFileInfo sfi, Rect rect)
            {
                if (!Compressed.TryGetValue(sfi, out object value))
                {
                    return;
                }
                bool compressed = (bool)value;
                var iconRect = new Rect(rect.xMax - Size - 6f, rect.yMax - Size - 1f, Size, Size);
                if (Widgets.ButtonImage(iconRect, compressed ? CompressedIcon : UncompressedIcon,
                    compressed ? Color.white : SaveFileInfo.UnimportantTextColor))
                {
                    OpenMenu(sfi, compressed);
                }
                GUI.color = Color.white;
                if (Mouse.IsOver(iconRect))
                {
                    // Replaces the tooltip of the game version, which covers the whole row.
                    TooltipHandler.ClearTooltipsFrom(iconRect);
                    TooltipHandler.TipRegion(iconRect, (compressed
                        ? "KeitetsuQoL_SaveCompressed"
                        : "KeitetsuQoL_SaveUncompressed").Translate(
                            Megabytes(sfi.FileInfo.Length)));
                }
            }
        }
    }
}
