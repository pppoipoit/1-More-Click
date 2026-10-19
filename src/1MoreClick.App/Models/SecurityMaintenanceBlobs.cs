using System.Collections.Generic;
using OneMoreClick.Core;

namespace OneMoreClick.Models
{
    /// <summary>
    /// REV6 (owner-verified): EXACT CheckSetting REG_BINARY blobs for the 11
    /// Security and Maintenance checkboxes, captured from the owner machine:
    ///   - CheckedBlobs   = checks_ON.reg  (checked state: small plaintext #ACBlob value)
    ///   - UncheckedBlobs = checks_OFF.reg (unchecked state: large DPAPI-encrypted value)
    /// NO fabricated/dummy bytes. Do NOT edit these hex strings by hand - regenerate
    /// from the owner .reg exports only.
    /// Note: DPAPI (unchecked) blobs are user/machine specific; they verify byte-exact
    /// on the owner machine. On other machines IsCheckedState() falls back to format
    /// detection (DPAPI prefix = unchecked, #ACBlob prefix = checked).
    /// </summary>
    public static class SecurityMaintenanceBlobs
    {
        /// <summary>Registry value name written under each Checks subkey.</summary>
        public const string ValueName = "CheckSetting";

        /// <summary>Base key (HKCU) of the Checks container.</summary>
        public const string ChecksKeyPrefix = @"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\";

        /// <summary>The 11 owner-approved subkeys (owner list, rev6).</summary>
        public static readonly IReadOnlyList<string> SubKeys = new[]
        {
            @"{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100",
            @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.101",
            @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.100",
            @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.104",
            @"{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100",
            @"{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",
            @"{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100",
            @"{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100",
            @"{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800",
            @"{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100",
            @"{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001",
        };

        // checked (ON) - exact bytes from checks_ON.reg
        private static readonly Dictionary<string, byte[]> Checked = new()
        {
            { @"{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00") }, // maint_trouble (36 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.101", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 7C 00 00 00 4C 00 00 00") }, // sec_firewall, actctr_off (36 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 7C 00 00 00 4C 00 00 00") }, // sec_virus (36 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.104", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 4C 00 00 00 4C 00 00 00") }, // sec_internet (36 bytes)
            { @"{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 7C 00 00 00 4C 00 00 00") }, // maint_backup (36 bytes)
            { @"{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 01 00 00 00 80 00 00 00 FD 7F 00 00 81 29 BB FC AC 5F DD 01 00 00 00 00 7B 00 43 00 38 00 45 00 36 00 46 00 32 00 36 00 39 00 2D 00 42 00 39 00 30 00 41 00 2D 00 34 00 30 00 35 00 33 00 2D 00 41 00 33 00 42 00 45 00 2D 00 34 00 39 00 39 00 41 00 46 00 43 00 45 00 43 00 39 00 38 00 43 00 34 00 7D 00 2E 00 6E 00 6F 00 74 00 69 00 66 00 69 00 63 00 61 00 74 00 69 00 6F 00 6E 00 2E 00 31 00 00 00 70 4D 8C 12 00 00 00 00 03 00 A0") }, // sec_uac, maint_windowsupdate (grayed) (163 bytes)
            { @"{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 7C 00 00 00 4C 00 00 00") }, // maint_filehistory (36 bytes)
            { @"{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00") }, // maint_drive (36 bytes)
            { @"{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00") }, // maint_auto (36 bytes)
            { @"{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 FD 7F 00 00 00 00 00 00") }, // maint_storage (36 bytes)
            { @"{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001", RegistryHelper.HexStringToByteArray("23 00 41 00 43 00 42 00 6C 00 6F 00 62 00 00 00 00 00 00 00 00 00 00 00 01 00 00 00 00 00 00 00 00 00 00 00") }, // maint_workfolders (36 bytes)
        };

        // unchecked (OFF) - exact bytes from checks_OFF.reg (DPAPI-encrypted, owner machine)
        private static readonly Dictionary<string, byte[]> Unchecked = new()
        {
            { @"{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 9A F7 01 EE 44 64 D2 CA E0 9D A6 6E 25 FE 48 82 65 F7 DC 64 16 01 FF 15 4F A7 ED C8 34 5F 9C 20 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 09 E9 8A DD 37 0B B9 5C 7B 26 5A 18 EB 20 ED 90 7F 5B 9F 4C CC 3E 70 2C 90 B6 54 76 D4 76 A7 27 30 00 00 00 96 AA AE CD 4F 3D E0 EF 8F FF 68 BC 4C 18 EE 6E A2 A0 EB DE E7 E9 7D 8A 09 29 34 AE 81 5B 4E 4D 1E 37 14 75 2D BA 9B 14 77 F5 DF 46 C6 BE 4C 61 40 00 00 00 9E D2 F1 56 1C 0F 89 B7 F3 8E F1 E1 27 BB BF A3 C3 A7 FA 36 D7 90 38 53 D1 AE BA FD 75 3F D9 9C 54 30 F8 20 D5 B1 BB 23 DE C7 AA DF 34 86 22 2B 26 FE 49 28 2B AF C4 66 B2 2A 6B A6 73 F6 A0 1B") }, // maint_trouble (262 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.101", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 C7 40 4E 95 4C B7 EB 97 53 BE D7 FA 9E BB 98 7D 43 67 DD 91 43 53 71 6E C1 E5 1C 3C BF 4E 3E BC 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 AF 2A C9 C3 17 12 A9 38 42 56 B3 27 58 66 E4 33 76 C2 FF A2 4F 3E 96 AE 3E 51 23 F8 0F 58 65 A6 30 00 00 00 33 A8 C1 E4 32 30 BA FB 87 D6 3D C0 A8 8E AA 4A 86 BC 7A 90 BB 67 98 87 11 B9 91 C0 0D A4 5E 6D ED 59 FE F7 A9 D0 F6 18 68 CC 9D B5 AC FA E8 DC 40 00 00 00 88 71 20 AC 9F 65 77 E4 03 FC 34 EF CB C6 7B DF A3 AE 21 45 AA 96 51 81 C2 93 3D 45 5D 97 1D EF BF D8 E5 19 5F B5 C6 5A 1D 07 5A AA 1B 64 8D A5 2E 60 F1 58 41 83 F3 4E 87 90 10 E2 25 29 D1 A2") }, // sec_firewall, actctr_off (262 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 E8 CB DD 7B 65 7C C4 84 55 46 14 90 7F 89 7B 3D A2 D3 84 77 CF 9D 02 A8 84 09 CB 4D 30 2B 27 16 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 96 4D 0B F7 ED 07 49 61 21 EC FD 38 B4 89 2F A0 E8 33 C0 C4 88 5D 07 4E BD 9E 38 44 8C 5F EB F4 30 00 00 00 14 98 98 96 62 8F 70 C4 EE BB C6 64 E1 F6 58 81 B8 92 0C 01 D3 20 E4 C8 50 8D 63 30 3B 19 97 A6 70 00 60 33 00 96 87 D5 D8 FF 3C 4A 2A 95 BD 85 40 00 00 00 2E 18 A4 0D BC 2E F8 BD 60 91 63 3D 39 6B 16 6E FC A5 B9 CF 6D 5A 36 4E CE 23 3B 55 D4 35 D8 ED 15 82 0A 4D 33 DA 46 6A 72 2D 51 74 A7 39 85 87 B7 CB 40 45 AB 84 25 6D B6 C5 25 3E B1 97 3C 74") }, // sec_virus (262 bytes)
            { @"{E8433B72-5842-4d43-8645-BC2C35960837}.check.104", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 32 9E AA C6 00 21 73 7F 99 E5 F4 2D FF 93 9F 81 4D BD E3 B1 7A 2C EE A6 FA 07 F6 7E C9 82 F3 07 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 AB C2 99 A6 CB 20 2B 24 A9 5D 9D D1 05 50 CC 8C 36 95 DF 97 F2 29 15 58 9D 9D CD 36 9F 28 B5 F3 30 00 00 00 B9 43 D5 F3 57 F3 CC 3A B2 CD 73 83 28 3B 2C AC 0F 5B 34 11 55 BE B6 4C A2 E5 8D 65 EA F7 7B 6F 99 51 71 69 F2 8E A2 53 67 F1 F0 EB 1F 3C 8A 47 40 00 00 00 7C C3 EB 38 EC 85 82 95 BB AA C2 E2 DF D8 AE E2 A4 27 EF 0C A3 41 49 4F 64 59 63 70 9D 58 E8 48 73 07 DA 64 84 47 9B EE 59 78 BC 8E E5 9C E3 A7 E9 78 B6 0D 96 6D 5C 39 EF AD 7F 79 F6 54 7D 0B") }, // sec_internet (262 bytes)
            { @"{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 8D 86 0D E1 DC 4B 69 30 40 79 1F B1 03 3C 03 7A F9 40 AE 14 5D 7E 22 CF 1D DE B6 5B 9A 0D 7A 57 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 FA 56 1A 88 17 1C DB 3E 11 0C C8 75 23 A3 D6 D9 54 28 F8 70 A2 8C EF 4C 98 8D 48 EE E7 C1 5F AE 30 00 00 00 32 F7 76 C5 4F E6 9D 49 71 8D A3 FF 3F 2D F8 E4 CC B9 85 F2 07 90 C6 5D 62 C5 D8 04 82 85 C7 86 7B 83 BA 7E 69 0B B9 68 25 DB 02 7B 5F D6 0A E9 40 00 00 00 6D 3B BF 32 7F 78 0A A7 B9 56 CE F6 50 62 87 CD 7C D7 D4 10 A3 4B 5E 09 EC C1 05 35 1E 05 4A B2 7D 39 1B 7F 5A 09 D1 7F 02 39 AC 00 3D B4 5D AD 83 49 1D 66 F5 89 2A 6B 85 52 C6 51 7A 56 62 44") }, // maint_backup (262 bytes)
            { @"{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 DF 34 05 1F 25 4B 2D 41 46 17 D5 72 C9 3B 46 83 91 80 4A 12 ED 82 35 38 E6 C9 78 D1 E7 D3 A9 38 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 BF 75 0A C7 13 91 D0 94 53 DD C8 E1 6E 25 47 C2 9F F6 ED 4D 66 67 48 B6 1A 13 7B ED 62 CA 1F 1C B0 00 00 00 02 23 53 09 42 CF 3C 89 5A BC 82 74 80 1C 0F AC 53 8B B4 20 65 EF 6F AA BF C0 41 9C 1D A7 12 BE 82 E4 E0 C5 AA 38 00 6E 85 92 71 EB 5A F2 EF E0 5E 64 C1 2D 3B 4F 98 3A A7 70 0D 2A 75 B8 70 FB 88 31 ED 26 2F 3F 47 49 A1 0F 1B 30 8D F2 04 82 DA C6 03 82 FD 77 89 DC B7 BB F0 0D 98 E0 7F 76 43 08 C1 D7 99 B5 2F 35 17 0D 61 C4 E2 A1 3D EC 07 F4 64 64 23 0D 55 D8 5A 1B 3A 51 16 B3 28 1F 0B 96 E1 8D 33 40 B9 C9 5C 03 5D D3 B2 8C BE A7 19 FC 68 8B E1 AF C1 67 DB F4 47 03 CF C4 9D 98 32 27 E3 A1 E0 4F 01 52 4E 35 9D A0 BD 70 99 12 40 00 00 00 AE 8E 4C 66 46 B0 AE 6E 59 27 32 82 51 E3 14 13 07 3E 65 13 F0 DD E7 85 33 C2 BD 5B 87 6F 47 84 14 C2 AB FA 9F 6B 86 BA 71 FD 95 A6 6C 3B 97 4F 0A F1 C4 32 04 56 E1 1E BE E4 A9 5F 3A 92 3A 44") }, // sec_uac, maint_windowsupdate (grayed) (390 bytes)
            { @"{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 72 2B B6 F8 8D 66 2D BF 76 8C 41 24 46 0A 40 1F B0 76 BE 6E CB 19 54 EF 18 42 02 CB 8A 4F E3 29 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 E5 0E 2D 67 A6 F9 BE 43 10 C0 63 9F 88 3B 34 51 33 6E 64 81 1B 2B 1F 91 01 C4 DC 0B 56 1B C1 DC 30 00 00 00 57 54 03 52 13 85 8F AD 56 C7 83 29 94 46 D2 6A B2 E8 DB B5 84 C8 0F 9A 94 75 98 DA A7 F4 60 ED 1B AC A6 74 B1 6F 46 3B B9 C5 41 17 EB 6C D8 E8 40 00 00 00 1F C9 96 26 72 0E 13 4E 39 9E E1 54 45 88 CE 5B 63 BD 28 E0 7C 13 3B EE 18 90 BB CA 25 E4 B5 D6 66 9E AC A8 FC 75 8E C9 71 CB B9 A7 EB 0B 19 15 33 A1 46 DA 25 01 17 83 C5 E4 86 D7 61 57 8F C8") }, // maint_filehistory (262 bytes)
            { @"{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 19 EA 13 2B 03 07 19 33 35 86 80 D9 4A 5E 61 F8 46 AD 8A 57 F0 65 41 42 4E 04 F5 35 A5 3D 27 7E 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 EB 1A B7 70 39 12 FF 75 B5 05 EC 2D A5 68 F2 B4 44 C6 15 32 E7 15 31 47 B9 F0 DB 2E 09 D7 67 B7 30 00 00 00 68 14 A2 A8 32 A3 60 A1 DC D3 F6 FC FA F8 D0 1B E0 F3 53 42 40 75 0A B9 9B AA 34 23 13 77 4D 4C 6E B9 82 65 F7 C7 66 6F AA E4 E2 D3 7A 7E 34 A2 40 00 00 00 3D 38 35 46 72 E3 62 50 39 35 CA E3 4B B8 6A F1 D7 09 D8 D2 FD 5C 91 B3 26 10 73 90 D1 DD AA 4E B4 B7 37 F1 DF 31 A2 5A 6E 13 AD 74 7D E9 8B 82 9F 36 E8 E5 6B E2 70 87 F2 32 39 47 5A 92 7A 34") }, // maint_drive (262 bytes)
            { @"{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 A6 B4 56 6D FB D0 70 7E B0 1F 4A BA 48 2B 3F 14 7A F7 43 ED FC 33 8F 96 8E 61 BA 3C B9 2C B7 FE 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 43 C7 DE 85 B0 E1 07 6B 59 90 79 D6 48 DD 0A B9 75 75 F7 4A 41 8E 45 C8 48 83 1F 7C A8 6C 66 37 30 00 00 00 46 85 97 24 1B C9 C4 CF F7 D6 DC F2 FD 70 3F 6C 37 32 75 92 0B D0 EB 20 42 C7 F8 E3 5C 19 C3 D4 C2 FA 55 75 94 80 4A 40 CC 06 60 79 75 69 B7 D2 40 00 00 00 33 AE D8 C7 E8 9C 17 57 3C 06 E2 CC DF 5D E7 3F 42 BD 81 83 25 CF 3A 8F D0 FB D9 7B 7F 90 87 A0 6F 93 F7 B3 3F E7 EA 34 76 64 8F 87 8A 9D EC 61 C4 AF 97 8E A0 A9 71 AB 8D AF FA 68 50 DF 99 A9") }, // maint_auto (262 bytes)
            { @"{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 2F A3 82 FF 05 C5 11 BD 0E 10 FE 54 F5 A4 2E E3 E7 36 5E A5 30 66 AB 00 29 7F DA 99 39 99 BE 5D 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 A0 3F 1E F3 27 C2 56 39 41 A5 8B 07 BD 2C B9 6A 7B 02 D2 8A BF 2E F7 92 D0 61 FA 4E 4F C2 86 F9 30 00 00 00 D6 61 D4 DE EA 1B FC 82 F6 96 72 28 19 C0 3D 04 0F B6 1C 13 88 82 9D 96 48 96 F5 85 F9 EC 5C 39 95 78 77 1B 07 B5 67 6B B6 B7 0E 34 FA DB 33 B3 40 00 00 00 D6 47 0A 2B 2D 44 45 56 AA 86 C1 CF 8E A0 70 0F 17 F8 75 D9 72 C8 CE 66 AF CB 03 0E D5 8B 74 90 54 7D 65 97 4D B1 40 11 CF 57 77 24 C1 0F 09 C0 3F 19 AD 7E 8B 13 3F F4 CD 8C 32 74 85 60 C6 3C") }, // maint_storage (262 bytes)
            { @"{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001", RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 75 2E B7 59 58 4F CE 43 B1 80 B3 95 62 5A 08 DB 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 FB A0 50 CD CC 85 22 5E 6A 00 31 BC 78 92 05 A6 95 3B A1 A4 A0 AA E4 63 AB 59 BB F3 35 7C D4 33 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 41 B9 51 41 02 81 5B E0 28 8E 60 67 93 49 73 19 60 EF 9B DC 13 B0 43 15 AD E7 5F 69 4B E7 9E 3D 30 00 00 00 C0 30 5B E8 86 54 9A 9F BE BB F4 D4 F3 9D 8E EE DC 43 B0 00 B0 AA 64 9D 5A 80 BA B7 84 63 B6 E3 6D 46 E6 EE 43 F3 B9 81 66 34 53 A4 4D E8 E6 63 40 00 00 00 29 10 1A 8F 04 60 19 44 96 36 F8 F1 13 ED 3A 45 F5 12 3C 44 8E C8 4D 43 E2 07 E7 BC 7A CE 83 70 F9 E1 9B 76 41 92 2C 8E C2 05 D7 7B DC 19 FF 0E D8 8C 4D DF 4E 1A 3C 04 A1 9E DB F0 4A B8 E9 DD") }, // maint_workfolders (262 bytes)
        };

        /// <summary>Full registry key path (without hive) for a Checks subkey.</summary>
        public static string FullKey(string subkey) => ChecksKeyPrefix + subkey;

        /// <summary>Extract the Checks subkey name from a full registry key path.</summary>
        public static string SubKeyFromFullKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            int idx = key.LastIndexOf('\\');
            return idx >= 0 ? key.Substring(idx + 1) : key;
        }

        /// <summary>Owner-provided checked (ON) blob for the subkey, or null if unknown.</summary>
        public static byte[] GetCheckedBlob(string subkey)
            => subkey != null && Checked.TryGetValue(subkey, out var b) ? b : null;

        /// <summary>Owner-provided unchecked (OFF) blob for the subkey, or null if unknown.</summary>
        public static byte[] GetUncheckedBlob(string subkey)
            => subkey != null && Unchecked.TryGetValue(subkey, out var b) ? b : null;

        /// <summary>True when the subkey has owner-verified blobs for both states.</summary>
        public static bool TryGetBlobs(string subkey, out byte[] checkedBlob, out byte[] uncheckedBlob)
        {
            checkedBlob = null;
            uncheckedBlob = null;
            if (subkey == null) return false;
            if (!Checked.TryGetValue(subkey, out checkedBlob)) return false;
            if (!Unchecked.TryGetValue(subkey, out uncheckedBlob)) return false;
            return true;
        }

        // UTF-16LE "#ACBlob\0" - Windows plaintext marker of the CHECKED state.
        private static readonly byte[] AcBlobPrefix =
            { 0x23, 0x00, 0x41, 0x00, 0x43, 0x00, 0x42, 0x00, 0x6C, 0x00, 0x6F, 0x00, 0x62, 0x00, 0x00, 0x00 };

        // DPAPI blob magic: 01 00 00 00 D0 8C 9D DF - UNCHECKED state (user-specific).
        private static readonly byte[] DpapiPrefix =
            { 0x01, 0x00, 0x00, 0x00, 0xD0, 0x8C, 0x9D, 0xDF };

        private static bool Matches(byte[] actual, byte[] expected)
        {
            if (actual == null || expected == null) return false;
            if (actual.Length != expected.Length) return false;
            for (int i = 0; i < actual.Length; i++)
                if (actual[i] != expected[i]) return false;
            return true;
        }

        private static bool StartsWith(byte[] value, byte[] prefix)
        {
            if (value == null || value.Length < prefix.Length) return false;
            for (int i = 0; i < prefix.Length; i++)
                if (value[i] != prefix[i]) return false;
            return true;
        }

        /// <summary>
        /// Classify a raw CheckSetting value for the given subkey.
        /// Returns true = checkbox CHECKED (ON), false = UNCHECKED (OFF).
        /// Rules:
        ///   1. null (absent)                    = factory default = CHECKED
        ///   2. byte-equal ON blob               = CHECKED (owner machine)
        ///   3. byte-equal OFF blob              = UNCHECKED (owner machine)
        ///   4. #ACBlob prefix + expected length = CHECKED (machine-written variant)
        ///   5. DPAPI prefix                     = UNCHECKED (machine-written here)
        ///   6. anything else (legacy dummy/garbage) = UNCHECKED (unparseable)
        /// </summary>
        public static bool IsCheckedState(string subkey, object rawValue)
        {
            if (rawValue == null) return true;
            if (!(rawValue is byte[] value) || value.Length == 0) return false;
            if (Matches(value, GetCheckedBlob(subkey))) return true;
            if (Matches(value, GetUncheckedBlob(subkey))) return false;
            var expectedChecked = GetCheckedBlob(subkey);
            if (expectedChecked != null && value.Length == expectedChecked.Length && StartsWith(value, AcBlobPrefix))
                return true; // Windows-written #ACBlob of the right shape => checked
            if (StartsWith(value, DpapiPrefix)) return false; // DPAPI blob => unchecked
            return false; // e.g. legacy 16-byte dummy => unparseable => unchecked
        }
    }
}
