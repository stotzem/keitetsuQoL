using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace KeitetsuQoL.Features
{
    /// <summary>
    /// Compresses or decompresses an existing save. Only the packaging changes, the XML inside stays
    /// byte for byte the same. The save is replaced only after the new file has been read back.
    /// </summary>
    public static class SaveConverter
    {
        /// <summary>The game uses the same suffix while saving and deletes leftovers with the next save.</summary>
        private const string TempSuffix = ".new";

        /// <summary>Does nothing if the save already is in the wanted format. Throws if anything goes wrong.</summary>
        public static void Convert(string path, bool compress)
        {
            string temp = path + TempSuffix;
            try
            {
                using (FileStream source = OpenRead(path))
                {
                    bool compressed = SaveCompression.IsCompressed(source);
                    if (compressed == compress)
                    {
                        return;
                    }
                    if (compressed)
                    {
                        CheckComplete(source);
                    }
                    source.Position = 0;
                    using (Stream input = Unpack(source, compressed))
                    using (Stream output = Pack(new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None),
                        compress))
                    {
                        input.CopyTo(output);
                    }
                }
                if (!SameContent(path, temp))
                {
                    throw new IOException("The converted save differs from the original.");
                }
                // The save list and the continue button sort by date.
                File.SetLastWriteTimeUtc(temp, File.GetLastWriteTimeUtc(path));
                File.Move(temp, path, true);
            }
            catch
            {
                File.Delete(temp);
                throw;
            }
        }

        private static FileStream OpenRead(string path) =>
            new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);

        private static Stream Unpack(Stream file, bool compressed) =>
            compressed ? new GZipStream(file, CompressionMode.Decompress) : file;

        private static Stream Pack(Stream file, bool compress) =>
            compress ? new GZipStream(file, KeitetsuQoLMod.Settings.saveCompressionLevel) : file;

        /// <summary>
        /// Gzip data ends with the unpacked size (modulo 2^32). GZipStream may accept a file that was
        /// cut off, and unpacking it would hide the damage.
        /// </summary>
        private static void CheckComplete(FileStream file)
        {
            file.Position = 0;
            uint size = 0;
            var buffer = new byte[81920];
            using (var unpacked = new GZipStream(file, CompressionMode.Decompress, true))
            {
                int read;
                while ((read = unpacked.Read(buffer, 0, buffer.Length)) > 0)
                {
                    size = unchecked(size + (uint)read);
                }
            }
            var trailer = new byte[4];
            file.Seek(-trailer.Length, SeekOrigin.End);
            file.ReadExactly(trailer);
            if (BinaryPrimitives.ReadUInt32LittleEndian(trailer) != size)
            {
                throw new InvalidDataException("The compressed save is damaged or incomplete.");
            }
        }

        private static bool SameContent(string pathA, string pathB)
        {
            using Stream a = OpenUnpacked(pathA);
            using Stream b = OpenUnpacked(pathB);
            var bufferA = new byte[81920];
            var bufferB = new byte[81920];
            while (true)
            {
                int readA = a.ReadAtLeast(bufferA, bufferA.Length, false);
                int readB = b.ReadAtLeast(bufferB, bufferB.Length, false);
                if (!bufferA.AsSpan(0, readA).SequenceEqual(bufferB.AsSpan(0, readB)))
                {
                    return false;
                }
                if (readA == 0)
                {
                    return true;
                }
            }
        }

        private static Stream OpenUnpacked(string path)
        {
            FileStream file = OpenRead(path);
            bool compressed = SaveCompression.IsCompressed(file);
            file.Position = 0;
            return Unpack(file, compressed);
        }
    }
}
