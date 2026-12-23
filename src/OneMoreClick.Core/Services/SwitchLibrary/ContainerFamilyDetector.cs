// ContainerFamilyDetector.cs — non-PE installer container family detection.
// Verifies the container magic in the file header TOGETHER WITH the extension;
// never guesses from extension alone. Pure static: no process launch, no writes,
// no registry access. Reads at most 8 bytes for OLE/CAB and at most 65,536 bytes
// for the OPC (ZIP) check. Returns null on any I/O error.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" string interpolation).
// UTF-8 without BOM. ASCII-only comments.

using System;
using System.IO;
using System.Text;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Detects the SwitchRules.json rule key for non-PE installer containers
    /// (MSI / MSP / MSU / MSIX / MSIXBUNDLE / APPX / APPXBUNDLE).
    /// </summary>
    /// <remarks>
    /// Signature = container magic (offset 0) AND matching extension. Magic + extension
    /// is the signature; the file is never identified from extension alone.
    /// Returns a SwitchRules.json rule key (e.g. "msi", "msu", "msix"), or null when
    /// the extension/magic disagree or the file cannot be read.
    /// </remarks>
    public static class ContainerFamilyDetector
    {
        private static readonly byte[] SigOle = new byte[] { 0xD0, 0xCF, 0x11, 0xE0, 0xA1, 0xB1, 0x1A, 0xE1 };
        private static readonly byte[] SigMscf = new byte[] { 0x4D, 0x53, 0x43, 0x46 }; // "MSCF" CAB magic
        private static readonly byte[] SigPk = new byte[] { 0x50, 0x4B, 0x03, 0x04 }; // "PK\x03\x04" ZIP/OPC magic
        private const string OpcMarker = "[Content_Types].xml";
        private const int OleCabReadLimit = 8;  // at most 8 bytes for OLE/CAB
        private const int OpcReadLimit = 65536; // at most 64 KiB for OPC marker scan

        /// <summary>
        /// Returns a SwitchRules.json rule key for <paramref name="fullPath"/>, or null.
        /// Extension AND magic must agree — extension alone is never trusted.
        /// </summary>
        public static string Detect(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath)) return null;

            string ext;
            try { ext = Path.GetExtension(fullPath); }
            catch { return null; }
            if (string.IsNullOrEmpty(ext)) return null;

            bool isOle = IsOleExt(ext);
            bool isMsu = string.Equals(ext, ".msu", StringComparison.OrdinalIgnoreCase);
            bool isOpc = IsOpcExt(ext);
            if (!isOle && !isMsu && !isOpc) return null;

            int readLimit = isOpc ? OpcReadLimit : OleCabReadLimit;
            int minLen = isOpc ? SigPk.Length : SigOle.Length;

            try
            {
                using (var fs = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length < minLen) return null;
                    int toRead = (int)Math.Min(fs.Length, readLimit);
                    byte[] buf = new byte[toRead];
                    if (ReadFull(fs, buf, 0, toRead) < toRead) return null;

                    if (isOle)
                    {
                        if (!StartsWith(buf, SigOle)) return null; // magic disagreement: fail closed
                        return ext.Substring(1).ToLowerInvariant(); // "msi" / "msp"
                    }
                    if (isMsu)
                    {
                        if (!StartsWith(buf, SigMscf)) return null;
                        return "msu";
                    }
                    // OPC container: PK magic at offset 0 AND [Content_Types].xml within the first 64 KiB.
                    if (!StartsWith(buf, SigPk)) return null;
                    string text = Encoding.ASCII.GetString(buf, 0, toRead);
                    if (text.IndexOf(OpcMarker, StringComparison.Ordinal) < 0) return null;
                    string key = ext.Substring(1).ToLowerInvariant();
                    // .appxbundle has no key in the locked SwitchRules.json; it installs with the
                    // same Add-AppxPackage command as .msixbundle, so alias to "msixbundle".
                    if (string.Equals(key, "appxbundle", StringComparison.OrdinalIgnoreCase)) return "msixbundle";
                    return key;
                }
            }
            catch
            {
                return null;
            }
        }

        private static bool IsOleExt(string ext)
        {
            return string.Equals(ext, ".msi", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".msp", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsOpcExt(string ext)
        {
            return string.Equals(ext, ".msix", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".msixbundle", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".appx", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".appxbundle", StringComparison.OrdinalIgnoreCase);
        }

        private static bool StartsWith(byte[] buf, byte[] magic)
        {
            if (buf.Length < magic.Length) return false;
            for (int i = 0; i < magic.Length; i++)
                if (buf[i] != magic[i]) return false;
            return true;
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
    }
}