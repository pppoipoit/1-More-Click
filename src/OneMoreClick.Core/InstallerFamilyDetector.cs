// InstallerFamilyDetector.cs — read-only installer family detection from binary signature.
// No knowledge base required. No process launch; no network; no file write.
// Net48-safe C# (no nullable annotations, no C#8+, no string?). UTF-8 without BOM.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace OneMoreClick.Core
{
    /// <summary>
    /// Result of installer family detection.
    /// </summary>
    public class FamilyResult
    {
        public string Family { get; set; }
        public string Confidence { get; set; }
        public string Evidence { get; set; }
        public string CandidateArgs { get; set; }
        public long BytesScanned { get; set; }
        public bool Truncated { get; set; }
        public bool Success { get; set; }
        public string Error { get; set; }

        public FamilyResult()
        {
            Family = string.Empty;
            Confidence = string.Empty;
            Evidence = string.Empty;
            CandidateArgs = string.Empty;
            BytesScanned = 0;
            Truncated = false;
            Success = false;
            Error = string.Empty;
        }
    }

    /// <summary>
    /// One family entry: markers, candidate args, extension-based families.
    /// </summary>
    internal class FamilyDef
    {
        public string Family;
        public string[] Markers;
        public string CandidateArgs;
        public bool IsExtensionFamily;
        public string[] Extensions;

        public FamilyDef(string family, string[] markers, string args, bool ext, string[] exts)
        {
            Family = family;
            Markers = markers ?? new string[0];
            CandidateArgs = args ?? string.Empty;
            IsExtensionFamily = ext;
            Extensions = exts ?? new string[0];
        }
    }

    /// <summary>
    /// Pure read-only installer family detection from file extension, version info,
    /// and binary marker scan (ASCII + UTF-16LE). Never launches the installer.
    /// </summary>
    public static class InstallerFamilyDetector
    {
        private const long MaxScanBytes = 32L * 1024 * 1024;
        private const long HeadBytes = 16L * 1024 * 1024;
        private const long TailBytes = 16L * 1024 * 1024;

        private static readonly FamilyDef[] FamilyTable = new FamilyDef[]
        {
            new FamilyDef("msi",            new string[0],            "/qn /norestart",  true,  new string[]{ ".msi" }),
            new FamilyDef("msp",            new string[0],            "/qn /norestart",  true,  new string[]{ ".msp" }),
            new FamilyDef("inno",           new string[]{ "Inno Setup", "JR.Inno.Setup", "InnoSetupLdrWindow" }, "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /SP-", false, null),
            new FamilyDef("nsis",           new string[]{ "NullsoftInst", "Nullsoft.NSIS", "NSIS Error" }, "/S", false, null),
            new FamilyDef("wix",            new string[]{ ".wixburn", "WixBundle" }, "/quiet /norestart", false, null),
            new FamilyDef("installshield",  new string[]{ "InstallShield", "ISSELFREG" }, "/s /v\"\\qn\"", false, null),
            new FamilyDef("squirrel",       new string[]{ "Squirrel", "SquirrelTemp" }, "--silent", false, null),
            new FamilyDef("advancedinstaller", new string[]{ "Advanced Installer", "exenoui" }, "/exenoui /qn", false, null),
            new FamilyDef("setupfactory",   new string[]{ "Setup Factory" }, "/S", false, null),
            new FamilyDef("7zsfx",          new string[]{ "7z SFX", "7-Zip SFX" }, "-y", false, null),
            new FamilyDef("winrarsfx",      new string[]{ "WinRAR SFX", "RAR self-extracting" }, "-s", false, null),
            new FamilyDef("ghost",          new string[]{ "Ghost Installer" }, "/S", false, null),
        };

        public static FamilyResult Detect(string filePath)
        {
            var result = new FamilyResult { Success = false };

            try
            {
                if (string.IsNullOrEmpty(filePath))
                {
                    result.Family = "unknown";
                    result.Error = "filePath is null or empty";
                    return result;
                }

                if (!File.Exists(filePath))
                {
                    result.Family = "unknown";
                    result.Error = "file not found: " + filePath;
                    return result;
                }

                string ext = Path.GetExtension(filePath);
                if (string.IsNullOrEmpty(ext))
                {
                    result.Family = "unsupported";
                    result.Success = true;
                    return result;
                }

                string lowerExt = ext.ToLowerInvariant();
                bool isKnownInstallerExt =
                    lowerExt == ".exe" || lowerExt == ".msi" || lowerExt == ".msp";

                if (!isKnownInstallerExt)
                {
                    result.Family = "unsupported";
                    result.Success = true;
                    return result;
                }

                foreach (var def in FamilyTable)
                {
                    if (def.IsExtensionFamily)
                    {
                        foreach (string e in def.Extensions)
                        {
                            if (string.Equals(e, lowerExt, StringComparison.OrdinalIgnoreCase))
                            {
                                result.Family = def.Family;
                                result.Confidence = "high";
                                result.Evidence = "extension";
                                result.CandidateArgs = def.CandidateArgs;
                                result.Success = true;
                                return result;
                            }
                        }
                    }
                }

                string viFamily = null;
                string viEvidence = null;
                string viArgs = null;
                try
                {
                    System.Diagnostics.FileVersionInfo fvi = System.Diagnostics.FileVersionInfo.GetVersionInfo(filePath);
                    string[] fields = new string[]
                    {
                        fvi.CompanyName,
                        fvi.FileDescription,
                        fvi.ProductName,
                        fvi.LegalCopyright
                    };
                    foreach (string field in fields)
                    {
                        if (string.IsNullOrEmpty(field)) continue;
                        string fieldLower = field.ToLowerInvariant();
                        foreach (var def in FamilyTable)
                        {
                            if (def.IsExtensionFamily) continue;
                            foreach (string marker in def.Markers)
                            {
                                if (fieldLower.IndexOf(marker.ToLowerInvariant()) >= 0)
                                {
                                    viFamily = def.Family;
                                    viEvidence = "versioninfo:" + GetFieldName(field, fields);
                                    viArgs = def.CandidateArgs;
                                    break;
                                }
                            }
                            if (viFamily != null) break;
                        }
                        if (viFamily != null) break;
                    }
                }
                catch (Exception)
                {
                }

                byte[] scanData;
                long bytesScanned;
                bool truncated;
                ReadFileBounded(filePath, out scanData, out bytesScanned, out truncated);

                result.BytesScanned = bytesScanned;
                result.Truncated = truncated;

                string markerFamily = null;
                string markerEvidence = null;
                string markerArgs = null;

                foreach (var def in FamilyTable)
                {
                    if (def.IsExtensionFamily) continue;
                    foreach (string marker in def.Markers)
                    {
                        if (ContainsMarker(scanData, marker))
                        {
                            markerFamily = def.Family;
                            markerEvidence = "marker:" + marker;
                            markerArgs = def.CandidateArgs;
                            break;
                        }
                    }
                    if (markerFamily != null) break;
                }

                if (viFamily != null)
                {
                    result.Family = viFamily;
                    result.Confidence = "medium";
                    result.Evidence = viEvidence;
                    result.CandidateArgs = viArgs;
                }
                else if (markerFamily != null)
                {
                    result.Family = markerFamily;
                    result.Confidence = "medium";
                    result.Evidence = markerEvidence;
                    result.CandidateArgs = markerArgs;
                }
                else
                {
                    result.Family = "unknown";
                    result.Confidence = "none";
                    result.Evidence = string.Empty;
                    result.CandidateArgs = string.Empty;
                }

                result.Success = true;
                return result;
            }
            catch (Exception ex)
            {
                result.Family = "unknown";
                result.Success = false;
                result.Error = "unexpected: " + ex.Message;
                return result;
            }
        }

        public static string CandidateArgsFor(string family)
        {
            if (string.IsNullOrEmpty(family)) return string.Empty;
            foreach (var def in FamilyTable)
            {
                if (string.Equals(def.Family, family, StringComparison.OrdinalIgnoreCase))
                    return def.CandidateArgs;
            }
            return string.Empty;
        }

        public static bool IsMsiLike(string filePath)
        {
            if (string.IsNullOrEmpty(filePath)) return false;
            string ext = Path.GetExtension(filePath);
            if (string.IsNullOrEmpty(ext)) return false;
            string lower = ext.ToLowerInvariant();
            return lower == ".msi" || lower == ".msp";
        }

        private static string GetFieldName(string field, string[] fields)
        {
            if (field == null) return "unknown";
            for (int i = 0; i < fields.Length; i++)
            {
                if (string.Equals(fields[i], field, StringComparison.Ordinal))
                {
                    switch (i)
                    {
                        case 0: return "CompanyName";
                        case 1: return "FileDescription";
                        case 2: return "ProductName";
                        case 3: return "LegalCopyright";
                    }
                }
            }
            return "unknown";
        }

        private static void ReadFileBounded(string filePath, out byte[] data, out long bytesScanned, out bool truncated)
        {
            data = null;
            bytesScanned = 0;
            truncated = false;

            try
            {
                long fileSize = new FileInfo(filePath).Length;

                if (fileSize <= MaxScanBytes)
                {
                    data = File.ReadAllBytes(filePath);
                    bytesScanned = data != null ? data.LongLength : 0;
                    truncated = false;
                }
                else
                {
                    var head = new byte[HeadBytes];
                    var tail = new byte[TailBytes];
                    int headRead = 0;
                    int tailRead = 0;

                    using (var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read))
                    {
                        headRead = ReadExactly(fs, head, 0, (int)HeadBytes);
                        long tailStart = fileSize - TailBytes;
                        fs.Position = tailStart;
                        tailRead = ReadExactly(fs, tail, 0, (int)TailBytes);
                    }

                    bytesScanned = headRead + tailRead;
                    truncated = true;

                    data = new byte[headRead + tailRead];
                    Buffer.BlockCopy(head, 0, data, 0, headRead);
                    Buffer.BlockCopy(tail, 0, data, headRead, tailRead);
                }
            }
            catch (Exception)
            {
                data = null;
                bytesScanned = 0;
                truncated = false;
                throw;
            }
        }

        private static int ReadExactly(FileStream fs, byte[] buffer, int offset, int count)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                int read = fs.Read(buffer, offset + totalRead, count - totalRead);
                if (read == 0) break;
                totalRead += read;
            }
            return totalRead;
        }

        private static bool ContainsMarker(byte[] data, string marker)
        {
            if (data == null || data.Length == 0 || string.IsNullOrEmpty(marker)) return false;

            byte[] asciiBytes = Encoding.ASCII.GetBytes(marker);
            if (IndexOfBytes(data, asciiBytes) >= 0) return true;

            byte[] utf16Bytes = Encoding.Unicode.GetBytes(marker);
            if (IndexOfBytes(data, utf16Bytes) >= 0) return true;

            return false;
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