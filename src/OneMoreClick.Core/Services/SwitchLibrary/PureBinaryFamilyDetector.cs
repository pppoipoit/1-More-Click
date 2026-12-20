// PureBinaryFamilyDetector.cs — D3 pure binary signature installer family detector.
// Reads the installer file directly: MZ magic -> PE header -> section table -> overlay.
// Matches FULL signatures only. No guessing, no heuristics, no extension-based fallback.
// Returns family = null when no signature matches.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using System.Text;

namespace OneMoreClick.Core.Services.SwitchLibrary
{
    /// <summary>
    /// Result of pure binary signature family detection.
    /// </summary>
    public class PureBinaryFamilyResult
    {
        public string Family { get; set; }
        public string Evidence { get; set; }
        public long BytesScanned { get; set; }

        public PureBinaryFamilyResult()
        {
            Family = null;
            Evidence = string.Empty;
            BytesScanned = 0;
        }
    }

    /// <summary>
    /// Pure binary signature detector for installer families.
    /// Signature table (full-match only, no partial/guess-based detection):
    ///   NullsoftInst         -> NSIS
    ///   "Inno Setup Setup Data" -> Inno
    ///   52 61 72 21 1A 07 00 -> SFX-RAR4
    ///   52 61 72 21 1A 07 01 00 -> SFX-RAR5
    ///   37 7A BC AF 27 1C     -> 7zSFX
    ///   .wixburn section name -> WiX
    ///   ISSELFREG             -> InstallShield
    /// </summary>
    public static class PureBinaryFamilyDetector
    {
        private const int MaxOverlayRead = 128 * 1024; // 128 KiB

        private static readonly byte[] SigNsis = Encoding.ASCII.GetBytes("NullsoftInst");
        private static readonly byte[] SigInno = Encoding.ASCII.GetBytes("Inno Setup Setup Data");
        private static readonly byte[] SigRar4 = new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x00 };
        private static readonly byte[] SigRar5 = new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 };
        private static readonly byte[] Sig7z = new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C };
        private static readonly byte[] SigWixSection = Encoding.ASCII.GetBytes(".wixburn");
        private static readonly byte[] SigIsselfreg = Encoding.ASCII.GetBytes("ISSELFREG");

        public static PureBinaryFamilyResult Detect(string filePath)
        {
            var result = new PureBinaryFamilyResult();
            try
            {
                if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
                {
                    result.Family = null;
                    result.Evidence = "file not found or empty path";
                    return result;
                }
                using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (fs.Length < 2) { result.Family = null; result.Evidence = "file too small for MZ check"; return result; }
                    byte[] mz = new byte[2];
                    fs.Read(mz, 0, 2);
                    result.BytesScanned += 2;
                    if (mz[0] != 0x4D || mz[1] != 0x5A) { result.Family = null; result.Evidence = "not a PE file (no MZ magic)"; return result; }
                    if (fs.Length < 0x40) { result.Family = null; result.Evidence = "file too small for e_lfanew"; return result; }
                    fs.Position = 0x3C;
                    byte[] eLfanewBytes = new byte[4];
                    if (ReadFull(fs, eLfanewBytes, 0, 4) < 4) { result.Family = null; result.Evidence = "failed to read e_lfanew"; return result; }
                    result.BytesScanned += 4;
                    uint peOffset = BitConverter.ToUInt32(eLfanewBytes, 0);
                    if (fs.Length < peOffset + 4) { result.Family = null; result.Evidence = "file too small for PE signature"; return result; }
                    fs.Position = peOffset;
                    byte[] peSig = new byte[4];
                    if (ReadFull(fs, peSig, 0, 4) < 4 || peSig[0] != 0x50 || peSig[1] != 0x45 || peSig[2] != 0 || peSig[3] != 0) { result.Family = null; result.Evidence = "invalid PE signature"; return result; }
                    fs.Position = peOffset + 4 + 16;
                    byte[] optHdrSizeBytes = new byte[2];
                    if (ReadFull(fs, optHdrSizeBytes, 0, 2) < 2) { result.Family = null; result.Evidence = "failed to read SizeOfOptionalHeader"; return result; }
                    ushort sizeOfOptionalHeader = BitConverter.ToUInt16(optHdrSizeBytes, 0);
                    fs.Position = peOffset + 4 + 2;
                    byte[] numSecBytes = new byte[2];
                    if (ReadFull(fs, numSecBytes, 0, 2) < 2) { result.Family = null; result.Evidence = "failed to read NumberOfSections"; return result; }
                    ushort numberOfSections = BitConverter.ToUInt16(numSecBytes, 0);
                    long sectionTableOffset = peOffset + 4 + 20 + sizeOfOptionalHeader;
                    // MAX of (PointerToRawData + SizeOfRawData) across ALL sections.
                    // Section table order need not equal file order, so tracking the
                    // last section in table order can miss a section that extends
                    // farther into the file. Using MAX guarantees overlayStart is the
                    // true end of the last section in file order.
                    long maxSectionEnd = 0;
                    bool foundWixSection = false;
                    for (int i = 0; i < numberOfSections; i++)
                    {
                        long secOffset = sectionTableOffset + (i * 40);
                        if (fs.Length < secOffset + 40) break;
                        fs.Position = secOffset;
                        byte[] secName = new byte[8];
                        if (ReadFull(fs, secName, 0, 8) < 8) break;
                        string name = Encoding.ASCII.GetString(secName).Trim('\0');
                        if (string.Equals(name, ".wixburn", StringComparison.OrdinalIgnoreCase))
                            foundWixSection = true;
                        fs.Position = secOffset + 16;
                        byte[] sizeOfRawDataBytes = new byte[4];
                        if (ReadFull(fs, sizeOfRawDataBytes, 0, 4) < 4) break;
                        uint sizeOfRawData = BitConverter.ToUInt32(sizeOfRawDataBytes, 0);
                        fs.Position = secOffset + 20;
                        byte[] ptrToRawDataBytes = new byte[4];
                        if (ReadFull(fs, ptrToRawDataBytes, 0, 4) < 4) break;
                        uint pointerToRawData = BitConverter.ToUInt32(ptrToRawDataBytes, 0);
                        long sectionEnd = (long)pointerToRawData + (long)sizeOfRawData;
                        if (sectionEnd > maxSectionEnd) maxSectionEnd = sectionEnd;
                    }
                    if (foundWixSection)
                    {
                        result.Family = "WiX";
                        result.Evidence = ".wixburn section name in PE section table";
                        return result;
                    }

                    // overlayStart is the MAX section end, clamped to [0, fileLength].
                    long overlayStart = maxSectionEnd;
                    if (overlayStart < 0) overlayStart = 0;
                    if (overlayStart > fs.Length) overlayStart = fs.Length;
                    if (overlayStart == 0 || overlayStart >= fs.Length)
                    {
                        overlayStart = fs.Length > MaxOverlayRead ? fs.Length - MaxOverlayRead : 0;
                    }

                    long bytesToRead = Math.Min(MaxOverlayRead, fs.Length - overlayStart);
                    if (bytesToRead <= 0)
                    {
                        result.Family = null;
                        result.Evidence = "no overlay data to scan";
                        return result;
                    }

                    fs.Position = overlayStart;
                    byte[] overlay = new byte[bytesToRead];
                    int read = ReadFull(fs, overlay, 0, (int)bytesToRead);
                    result.BytesScanned += read;

                    if (IndexOfBytes(overlay, SigNsis) >= 0)
                    {
                        result.Family = "NSIS";
                        result.Evidence = "NullsoftInst signature at overlay";
                        return result;
                    }

                    if (IndexOfBytes(overlay, SigInno) >= 0)
                    {
                        result.Family = "Inno";
                        result.Evidence = "Inno Setup Setup Data signature at overlay";
                        return result;
                    }

                    if (IndexOfBytes(overlay, SigRar4) >= 0)
                    {
                        result.Family = "SFX-RAR4";
                        result.Evidence = "RAR4 SFX magic at overlay";
                        return result;
                    }

                    if (IndexOfBytes(overlay, SigRar5) >= 0)
                    {
                        result.Family = "SFX-RAR5";
                        result.Evidence = "RAR5 SFX magic at overlay";
                        return result;
                    }

                    if (IndexOfBytes(overlay, Sig7z) >= 0)
                    {
                        result.Family = "7zSFX";
                        result.Evidence = "7z SFX magic at overlay";
                        return result;
                    }

                    if (IndexOfBytes(overlay, SigIsselfreg) >= 0)
                    {
                        result.Family = "InstallShield";
                        result.Evidence = "ISSELFREG evidence at overlay";
                        return result;
                    }

                    result.Family = null;
                    result.Evidence = "no full signature match in overlay";
                    return result;
                }
            }
            catch (Exception ex)
            {
                result.Family = null;
                result.Evidence = "error: " + ex.Message;
                return result;
            }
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

        private static int IndexOfBytes(byte[] haystack, byte[] needle)
        {
            if (needle == null || needle.Length == 0 || needle.Length > haystack.Length) return -1;
            for (int i = 0; i <= haystack.Length - needle.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < needle.Length; j++)
                {
                    if (haystack[i + j] != needle[j])
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return i;
            }
            return -1;
        }
    }
}