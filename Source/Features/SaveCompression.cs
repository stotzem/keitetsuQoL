using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Xml;
using HarmonyLib;
using Verse;

namespace KeitetsuQoL.Features
{
    /// <summary>
    /// Writes saved games as gzip-compressed XML without indentation. The files keep the .rws
    /// extension. Compressed files are recognized by their content and can be loaded even when
    /// the setting is off, so both kinds of saves can be mixed.
    /// </summary>
    public static class SaveCompression
    {
        /// <summary>Opens the file the game saves to; only saved games are compressed, not settings, ideoligions etc.</summary>
        private static Stream OpenWrite(string path, FileMode mode, FileAccess access, FileShare share,
            string documentElementName)
        {
            var file = new FileStream(path, mode, access, share);
            if (!KeitetsuQoLMod.Settings.saveCompression
                || documentElementName != GameDataSaveLoader.SavedGameParentNodeName)
            {
                return file;
            }
            // The game closes this stream when done, which writes the end of the gzip data.
            return new GZipStream(file, KeitetsuQoLMod.Settings.saveCompressionLevel);
        }

        private static XmlWriter CreateWriter(Stream stream, XmlWriterSettings settings)
        {
            if (stream is GZipStream)
            {
                settings.Indent = false;
            }
            return XmlWriter.Create(stream, settings);
        }

        /// <summary>Whether the file starts with the gzip signature; reads its first two bytes.</summary>
        internal static bool IsCompressed(Stream file) => file.ReadByte() == 0x1f && file.ReadByte() == 0x8b;

        /// <summary>Opens a file for reading and unpacks it if necessary.</summary>
        private static StreamReader OpenRead(string path)
        {
            var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            try
            {
                bool compressed = IsCompressed(file);
                file.Position = 0;
                return new StreamReader(compressed ? new GZipStream(file, CompressionMode.Decompress) : file);
            }
            catch
            {
                file.Dispose();
                throw;
            }
        }

        private static MethodInfo Helper(string name) => AccessTools.Method(typeof(SaveCompression), name);

        /// <summary>
        /// Fails loudly when a game update or another mod changed the code: half a patch could
        /// write saves that cannot be read.
        /// </summary>
        private static void RequireOne(int count, string what, MethodBase method)
        {
            if (count != 1)
            {
                throw new InvalidOperationException(
                    $"Expected one {what} in {method.DeclaringType}.{method.Name}, found {count}.");
            }
        }

        [HarmonyPatch(typeof(ScribeSaver), nameof(ScribeSaver.InitSaving))]
        private static class ScribeSaver_InitSaving
        {
            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
                MethodBase original)
            {
                var openFile = AccessTools.Constructor(typeof(FileStream),
                    new[] { typeof(string), typeof(FileMode), typeof(FileAccess), typeof(FileShare) });
                var createWriter = AccessTools.Method(typeof(XmlWriter), nameof(XmlWriter.Create),
                    new[] { typeof(Stream), typeof(XmlWriterSettings) });
                var codes = instructions.ToList();
                RequireOne(codes.Count(c => c.Is(OpCodes.Newobj, openFile)), "FileStream", original);
                RequireOne(codes.Count(c => c.Calls(createWriter)), "XmlWriter", original);

                foreach (CodeInstruction code in codes)
                {
                    if (code.Is(OpCodes.Newobj, openFile))
                    {
                        // Pass documentElementName as an extra argument.
                        yield return new CodeInstruction(OpCodes.Ldarg_2).MoveLabelsFrom(code);
                        code.opcode = OpCodes.Call;
                        code.operand = Helper(nameof(OpenWrite));
                    }
                    else if (code.Calls(createWriter))
                    {
                        code.operand = Helper(nameof(CreateWriter));
                    }
                    yield return code;
                }
            }
        }

        /// <summary>Loading a game, checking its version and mod list, and showing its version in the save list.</summary>
        [HarmonyPatch]
        private static class ReadSaveFile
        {
            private static IEnumerable<MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(ScribeLoader), nameof(ScribeLoader.InitLoading));
                yield return AccessTools.Method(typeof(ScribeLoader), nameof(ScribeLoader.InitLoadingMetaHeaderOnly));
                yield return AccessTools.Method(typeof(ScribeMetaHeaderUtility),
                    nameof(ScribeMetaHeaderUtility.GameVersionOf));
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
                MethodBase original)
            {
                var openFile = AccessTools.Constructor(typeof(StreamReader), new[] { typeof(string) });
                var codes = instructions.ToList();
                RequireOne(codes.Count(c => c.Is(OpCodes.Newobj, openFile)), "StreamReader", original);

                foreach (CodeInstruction code in codes)
                {
                    if (code.Is(OpCodes.Newobj, openFile))
                    {
                        code.opcode = OpCodes.Call;
                        code.operand = Helper(nameof(OpenRead));
                    }
                    yield return code;
                }
            }
        }
    }
}
