// AppxBlockMapVerifier.cs — P4 MSIX/Appx block-map gate.
// Pure function over a Stream: opens the package read-only as a zip, locates AppxBlockMap.xml,
// parses Block Size+Hash entries, and verifies every block hash against the raw bytes block-by-block
// (bounded memory: the whole package is never loaded).
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Xml;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    public static class AppxBlockMapVerifier
    {
        private const string BlockMapEntryName = "AppxBlockMap.xml";
        private static readonly byte[] EocdSignature = new byte[] { 0x50, 0x4B, 0x05, 0x6 }; // PK\x05\x06
        private const int MaxEocdScan = 64 * 1024;

        /// <summary>
        /// Verify an appx/msix/msixbundle/appxbundle package stream against its embedded block map.
        /// Pass -> runnable. Fail/missing block map -> not runnable.
        /// Never loads the whole package into memory; blocks are hashed one at a time.
        /// </summary>
        public static bool VerifyBlockMap(Stream packageStream)
        {
            if (packageStream == null || !packageStream.CanRead || !packageStream.CanSeek) return false;

            long length;
            try { length = packageStream.Length; }
            catch { return false; }
            if (length == 0) return false;

            // 1. Locate End Of Central Directory (EOCD) by scanning the tail of the stream.
            long eocdPos = FindEocd(packageStream, length);
            if (eocdPos < 0) return false;

            // 2. Parse EOCD: central directory size + offset.
            byte[] eocd = new byte[22];
            try
            {
                packageStream.Position = eocdPos;
                if (ReadFull(packageStream, eocd, 0, 22) < 22) return false;
            }
            catch { return false; }
            uint centralSize = BitConverter.ToUInt32(eocd, 12);
            uint centralOffset = BitConverter.ToUInt32(eocd, 16);

            // 3. Scan central directory for AppxBlockMap.xml -> local header offset.
            long blockMapLocalOffset = FindBlockMapLocalOffset(packageStream, centralOffset, centralSize);
            if (blockMapLocalOffset < 0) return false;

            // 4. Read AppxBlockMap.xml from its local header.
            byte[] blockMapXml;
            try
            {
                blockMapXml = ReadEntryData(packageStream, blockMapLocalOffset);
            }
            catch { return false; }
            if (blockMapXml == null || blockMapXml.Length == 0) return false;

            // 5. Parse blocks (Size, Hash) in file order; verify each block hash against raw bytes.
            List<BlockEntry> blocks;
            try { blocks = ParseBlocks(blockMapXml); }
            catch { return false; }
            if (blocks == null || blocks.Count == 0) return false;

            long offset = 0;
            using (var sha = SHA256.Create())
            {
                foreach (var block in blocks)
                {
                    if (block.Size <= 0 || string.IsNullOrEmpty(block.Hash)) return false;
                    byte[] data;
                    try
                    {
                        data = ReadRange(packageStream, offset, block.Size);
                    }
                    catch { return false; }
                    if (data == null || data.Length != block.Size) return false;
                    byte[] hash;
                    try { hash = sha.ComputeHash(data); }
                    catch { return false; }
                    string expected = NormalizeHash(block.Hash);
                    string actual = Convert.ToBase64String(hash);
                    if (!string.Equals(expected, actual, StringComparison.OrdinalIgnoreCase)) return false;
                    offset += block.Size;
                }
            }
            return true;
        }
        private static long FindEocd(Stream stream, long length)
        {
            long scanStart = length > MaxEocdScan ? length - MaxEocdScan : 0;
            int scanLen = (int)(length - scanStart);
            byte[] buf = new byte[scanLen];
            try
            {
                stream.Position = scanStart;
                if (ReadFull(stream, buf, 0, scanLen) < scanLen) return -1;
            }
            catch { return -1; }
            // EOCD is the LAST PK\x05\x06 signature in the scanned tail.
            long found = -1;
            for (int i = scanLen - 4; i >= 0; i--)
            {
                if (buf[i] == 0x50 && buf[i + 1] == 0x4B && buf[i + 2] == 0x05 && buf[i + 3] == 0x06)
                {
                    found = scanStart + i;
                    break;
                }
            }
            return found;
        }

        private static long FindBlockMapLocalOffset(Stream stream, uint centralOffset, uint centralSize)
        {
            if (centralSize == 0) return -1;
            byte[] cd = new byte[centralSize];
            try
            {
                stream.Position = centralOffset;
                if (ReadFull(stream, cd, 0, (int)centralSize) < (int)centralSize) return -1;
            }
            catch { return -1; }

            int i = 0;
            while (i + 46 <= cd.Length)
            {
                // Central file header signature PK\x01\x02.
                if (cd[i] != 0x50 || cd[i + 1] != 0x4B || cd[i + 2] != 0x01 || cd[i + 3] != 0x02) break;
                uint nameLen = BitConverter.ToUInt16(cd, i + 28);
                uint extraLen = BitConverter.ToUInt16(cd, i + 30);
                uint commentLen = BitConverter.ToUInt16(cd, i + 32);
                uint localHeaderOffset = BitConverter.ToUInt32(cd, i + 42);
                int nameStart = i + 46;
                int nameEnd = nameStart + (int)nameLen;
                if (nameEnd > cd.Length) break;
                string name = Encoding.UTF8.GetString(cd, nameStart, (int)nameLen);
                if (string.Equals(name, BlockMapEntryName, StringComparison.OrdinalIgnoreCase))
                    return localHeaderOffset;
                i = nameEnd + (int)extraLen + (int)commentLen;
            }
            return -1;
        }

        private static byte[] ReadEntryData(Stream stream, long localHeaderOffset)
        {
            try
            {
                stream.Position = localHeaderOffset;
                byte[] lh = new byte[30];
                if (ReadFull(stream, lh, 0, 30) < 30) return null;
                if (lh[0] != 0x50 || lh[1] != 0x4B || lh[2] != 0x03 || lh[3] != 0x04) return null;
                ushort method = BitConverter.ToUInt16(lh, 8);
                uint compressedSize = BitConverter.ToUInt32(lh, 18);
                ushort nameLen = BitConverter.ToUInt16(lh, 26);
                ushort extraLen = BitConverter.ToUInt16(lh, 28);
                long dataStart = localHeaderOffset + 30 + nameLen + extraLen;

                // Only stored (method 0) entries are verified; deflate would need full re-inflation.
                if (method != 0) return null;

                stream.Position = dataStart;
                byte[] data = new byte[compressedSize];
                if (ReadFull(stream, data, 0, (int)compressedSize) < (int)compressedSize) return null;
                return data;
            }
            catch { return null; }
        }

        private static List<BlockEntry> ParseBlocks(byte[] xml)
        {
            var doc = new XmlDocument();
            doc.LoadXml(Encoding.UTF8.GetString(xml));
            var blocks = new List<BlockEntry>();
            foreach (XmlNode node in doc.GetElementsByTagName("Block"))
            {
                var el = node as XmlElement;
                if (el == null) continue;
                string sizeAttr = el.GetAttribute("Size");
                string hashAttr = el.GetAttribute("Hash");
                if (string.IsNullOrEmpty(sizeAttr) || string.IsNullOrEmpty(hashAttr)) continue;
                long size;
                if (!long.TryParse(sizeAttr, out size)) continue;
                blocks.Add(new BlockEntry { Size = size, Hash = hashAttr.Trim() });
            }
            return blocks.Count > 0 ? blocks : null;
        }

        private static byte[] ReadRange(Stream stream, long offset, long count)
        {
            byte[] buf = new byte[count];
            stream.Position = offset;
            int read = ReadFull(stream, buf, 0, (int)count);
            if (read < (int)count) return null;
            return buf;
        }

        private static int ReadFull(Stream stream, byte[] buf, int offset, int count)
        {
            int total = 0;
            while (total < count)
            {
                int read = stream.Read(buf, offset + total, count - total);
                if (read == 0) break;
                total += read;
            }
            return total;
        }

        private static string NormalizeHash(string hash)
        {
            if (string.IsNullOrEmpty(hash)) return null;
            hash = hash.Trim();
            // Block map hashes are base64-encoded SHA-256; accept hex too for synthetic packages.
            try
            {
                byte[] bytes = Convert.FromBase64String(hash);
                return Convert.ToBase64String(bytes);
            }
            catch
            {
                if (hash.Length == 64) return hash.ToLowerInvariant(); // hex SHA-256
                return hash;
            }
        }

        private sealed class BlockEntry
        {
            public long Size { get; set; }
            public string Hash { get; set; }
        }
    }
}