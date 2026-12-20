// PureBinaryFamilyDetectorTests.cs — D3 runtime binary signature detector tests.
// Net48-safe C# (no nullable annotations, no C#8+, no $"" interpolation). UTF-8 without BOM.

using System;
using System.IO;
using OneMoreClick.Core.Services.SwitchLibrary;

class PureBinaryFamilyDetectorTests
{
    static int fails;

    static void Check(string name, bool ok, string detail = "")
    {
        if (ok) { Console.WriteLine("[PASS] " + name); }
        else { fails++; Console.WriteLine("[FAIL] " + name + (string.IsNullOrEmpty(detail) ? "" : " :: " + detail)); }
    }

    static string WriteTestFile(string dir, byte[] data)
    {
        string path = Path.Combine(dir, Guid.NewGuid().ToString("N") + ".bin");
        File.WriteAllBytes(path, data);
        return path;
    }

    static byte[] BuildPeWithOverlay(byte[] overlaySig)
    {
        using (var ms = new MemoryStream())
        using (var bw = new BinaryWriter(ms))
        {
            // MZ header (64 bytes)
            bw.Write(new byte[] { 0x4D, 0x5A });
            bw.Write(new byte[0x3C - 2]);
            bw.Write((uint)0x80); // e_lfanew

            // Pad to PE offset
            bw.Write(new byte[0x80 - ms.Position]);

            // PE signature
            bw.Write(new byte[] { 0x50, 0x45, 0x00, 0x00 });

            // COFF header (20 bytes)
            bw.Write((ushort)0x14C); // Machine
            bw.Write((ushort)1);     // NumberOfSections
            bw.Write((uint)0);       // TimeDateStamp
            bw.Write((uint)0);       // PointerToSymbolTable
            bw.Write((uint)0);       // NumberOfSymbols
            bw.Write((ushort)0x60);  // SizeOfOptionalHeader

            // Optional header (0x60 bytes of zeros)
            bw.Write(new byte[0x60]);

            // Section table (1 section, 40 bytes)
            bw.Write(System.Text.Encoding.ASCII.GetBytes(".text\0\0\0"));
            bw.Write((uint)0x100);   // VirtualSize
            bw.Write((uint)0x1000);  // VirtualAddress
            bw.Write((uint)0x100);   // SizeOfRawData
            bw.Write((uint)0x200);   // PointerToRawData
            bw.Write(new byte[20]);  // rest of section header

            // Overlay
            bw.Write(overlaySig);

            return ms.ToArray();
        }
    }

    public static int Run()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "PureBinaryFamilyDetectorTests_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            // D3: NullsoftInst -> NSIS
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(System.Text.Encoding.ASCII.GetBytes("NullsoftInst")));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: NullsoftInst -> NSIS", result.Family == "NSIS", "family=" + result.Family + " evidence=" + result.Evidence);
            }

            // D3: "Inno Setup Setup Data" -> Inno
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(System.Text.Encoding.ASCII.GetBytes("Inno Setup Setup Data")));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: Inno Setup Setup Data -> Inno", result.Family == "Inno", "family=" + result.Family);
            }

            // D3: RAR4 magic -> SFX-RAR4
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x00 }));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: RAR4 magic -> SFX-RAR4", result.Family == "SFX-RAR4", "family=" + result.Family);
            }

            // D3: RAR5 magic -> SFX-RAR5
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(new byte[] { 0x52, 0x61, 0x72, 0x21, 0x1A, 0x07, 0x01, 0x00 }));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: RAR5 magic -> SFX-RAR5", result.Family == "SFX-RAR5", "family=" + result.Family);
            }

            // D3: 7z magic -> 7zSFX
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C }));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: 7z magic -> 7zSFX", result.Family == "7zSFX", "family=" + result.Family);
            }

            // D3: ISSELFREG -> InstallShield
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(System.Text.Encoding.ASCII.GetBytes("ISSELFREG")));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: ISSELFREG -> InstallShield", result.Family == "InstallShield", "family=" + result.Family);
            }

            // D3: Unknown binary -> null
            {
                string path = WriteTestFile(tempDir, BuildPeWithOverlay(new byte[] { 0, 0, 0, 0, 0, 0, 0, 0 }));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: unknown binary -> null", result.Family == null, "family=" + result.Family);
            }

            // D3: Non-PE file -> null
            {
                string path = WriteTestFile(tempDir, new byte[] { 0x00, 0x01, 0x02, 0x03 });
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Detector: non-PE -> null", result.Family == null, "family=" + result.Family);
            }

            // D3: Null/empty path -> null
            {
                var r1 = PureBinaryFamilyDetector.Detect(null);
                var r2 = PureBinaryFamilyDetector.Detect("");
                var r3 = PureBinaryFamilyDetector.Detect("C:\\nonexistent\\file.exe");
                Check("Detector: null/empty/missing -> null", r1.Family == null && r2.Family == null && r3.Family == null);
            }

            // L7-fix-b: Overlay MAX - section table order need not equal file order.
            // Builds a two-section PE where section[0] extends farther than section[1]
            // (PointerToRawData=0x2000+0x1000=0x3000 vs 0x400+0x200=0x600).
            // overlayStart must be MAX(0x3000, 0x600)=0x3000, not last-in-table 0x600.
            static byte[] BuildTwoSectionPeNonMonotonic(byte[] overlayAtMaxEnd)
            {
                using (var ms = new MemoryStream())
                using (var bw = new BinaryWriter(ms))
                {
                    // MZ header
                    bw.Write(new byte[] { 0x4D, 0x5A });
                    bw.Write(new byte[0x3C - 2]);
                    bw.Write((uint)0x80); // e_lfanew
                    bw.Write(new byte[0x80 - ms.Position]);

                    // PE signature
                    bw.Write(new byte[] { 0x50, 0x45, 0x00, 0x00 });

                    // COFF header: 2 sections (20 bytes)
                    bw.Write((ushort)0x14C);      // Machine
                    bw.Write((ushort)2);          // NumberOfSections
                    bw.Write((uint)0);            // TimeDateStamp
                    bw.Write((uint)0);            // PointerToSymbolTable
                    bw.Write((uint)0);            // NumberOfSymbols
                    bw.Write((ushort)0x60);       // SizeOfOptionalHeader
                    bw.Write((ushort)0);          // Characteristics

                    // Optional header (0x60 bytes)
                    bw.Write(new byte[0x60]);

                    // Section table offset = 0x80 + 4 + 20 + 0x60 = 0xF8
                    // Section A (index 0): .text, SizeOfRawData=0x1000, PointerToRawData=0x2000 (ends 0x3000)
                    bw.Write(System.Text.Encoding.ASCII.GetBytes(".text\0\0\0"));
                    bw.Write((uint)0x1000);   // VirtualSize
                    bw.Write((uint)0x1000);   // VirtualAddress
                    bw.Write((uint)0x1000);   // SizeOfRawData
                    bw.Write((uint)0x2000);   // PointerToRawData
                    bw.Write(new byte[16]);   // rest of header (section header = 40 bytes total)

                    // Section B (index 1): .data, SizeOfRawData=0x200, PointerToRawData=0x400 (ends 0x600)
                    bw.Write(System.Text.Encoding.ASCII.GetBytes(".data\0\0\0"));
                    bw.Write((uint)0x2000);   // VirtualSize
                    bw.Write((uint)0x2000);   // VirtualAddress
                    bw.Write((uint)0x200);    // SizeOfRawData
                    bw.Write((uint)0x400);    // PointerToRawData
                    bw.Write(new byte[16]);   // rest of header (section header = 40 bytes total)

                    // Pad to section B raw data (0x400)
                    while (ms.Position < 0x400) bw.Write((byte)0);
                    bw.Write(new byte[0x200]);  // section B raw data

                    // Pad to MAX end (0x3000) + extra so fileLength > overlayStart
                    while (ms.Position < 0x4000) bw.Write((byte)0);

                    // Overlay signature at MAX end (0x3000)
                    if (overlayAtMaxEnd != null) bw.Write(overlayAtMaxEnd);

                    return ms.ToArray();
                }
            }

            // L7-fix-b: NSIS at MAX section end (0x3000) -> detected as overlay
            {
                string path = WriteTestFile(tempDir,
                    BuildTwoSectionPeNonMonotonic(System.Text.Encoding.ASCII.GetBytes("NullsoftInst")));
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Overlay MAX: NSIS at MAX section end -> NSIS",
                    result.Family == "NSIS", "family=" + result.Family + " evidence=" + result.Evidence);
            }

            // L7-fix-b: NSIS between last-in-table end (0x600) and MAX end (0x3000)
            // is section data, NOT overlay -> must NOT be detected.
            {
                string path = WriteTestFile(tempDir,
                    BuildTwoSectionPeNonMonotonic(null));
                // Append signature at 0x700 (between 0x600 and 0x3000) by rewriting the file
                var bytes = File.ReadAllBytes(path);
                Array.Copy(System.Text.Encoding.ASCII.GetBytes("NullsoftInst"), 0, bytes, 0x700, 12);
                File.WriteAllBytes(path, bytes);
                var result = PureBinaryFamilyDetector.Detect(path);
                Check("Overlay MAX: NSIS between section ends -> not overlay (null)",
                    result.Family == null, "family=" + result.Family + " evidence=" + result.Evidence);
            }

            Console.WriteLine();
            Console.WriteLine(fails == 0
                ? "PureBinaryFamilyDetectorTests: ALL PASS"
                : "PureBinaryFamilyDetectorTests: " + fails + " FAILURES");
            return fails == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(tempDir, true); } catch { }
        }
    }

    static void AppendAllBytes(string path, byte[] bytes)
    {
        using (var fs = new FileStream(path, FileMode.Append, FileAccess.Write))
        {
            fs.Write(bytes, 0, bytes.Length);
        }
    }
}