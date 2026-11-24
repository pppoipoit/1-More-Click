using System;
using System.Collections.Generic;
using OneMoreClick.Core;

namespace OneMoreClick.Models
{
    public sealed class RegistryEntry
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string Category { get; set; }
        public string Hive { get; set; }
        public string Key { get; set; }
        public string ValueName { get; set; }
        public string ValueType { get; set; }
        public object CfgValue { get; set; }
        public object DefaultValue { get; set; }
        public object MicrosoftDefault { get; set; } // NEW: Microsoft factory default for OriDef (null => DELETE value)
        public object OnValue { get; set; }       // NEW: the "ON" value for IsOn comparison
        public bool MissingMeansOn { get; set; }  // NEW: if true, missing registry = ON
        public bool RequiresAclBypass { get; set; } // NEW: write via WriteValueWithAclBypass (take-ownership bypass)
        public string[] SupportedOS { get; set; }
        public bool InvertToggleValue { get; set; }
        public bool IsCmdType { get; set; } = false;
        public string Command { get; set; }
        public string ReverseCmd { get; set; }
    }

    public sealed class SecurityMaintenanceEntry
    {
        public string Id { get; set; }
        public string Label { get; set; }
        public string Category { get; set; }
        public string Key { get; set; }
        public string ValueName { get; set; }
        public byte[] CheckedBlob { get; set; }
        public byte[] UncheckedBlob { get; set; }
        // NOTE: UncheckedBlob below is a FALLBACK captured from the owner's machine.
        // The PRIMARY path uses DpapiHelper.Protect() at runtime to generate
        // machine-specific blobs. This ensures cross-machine compatibility.
        public string[] SupportedOS { get; set; }
    }

    public static class RegistryCatalog
    {
        public static readonly Dictionary<string, SecurityMaintenanceEntry> SecurityMaintenance = new()
        {
            ["actctr_off"] = new SecurityMaintenanceEntry
            {
                Id="actctr_off", Category="system", Label="Security & Maintenance Notification",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.101",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 7B 05 E4 9B 6B C1 29 FD B2 E5 B5 1C FE 05 CA ED 41 65 EE FE 99 99 00 EA F7 3F 9E A1 1B AC FE 18 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 7C 62 CC 8F DA E3 9D 9A A0 FD E3 57 A2 87 6E 85 04 F3 91 D0 A1 6D E5 6E 42 F9 FC 5E BA 91 D4 1F 30 00 00 00 4B 81 5C B6 10 C5 98 13 29 CC 92 A5 9C C5 69 D6 7F 6C F3 1F 07 2E 6F 14 27 2F E2 06 92 92 15 C0 21 1E 57 6E F8 B7 40 D8 51 1C D7 6E 30 EF 10 05 40 00 00 00 1A E8 FB D2 04 4C FD 22 EA A0 7B BB CF ED E1 60 68 6D 23 24 C0 9D E9 14 8C 63 B7 9A DA 35 53 7F 03 20 D2 25 98 69 DF 6A FA 80 36 9F 15 8E 2F 9F 20 4F 94 FE DD 14 E7 CA A0 C0 F3 00 45 A2 D2 E3"),
                SupportedOS=new[]{"win7","win10","win11"}
            },
            // B1c-Win11-24H2: actctr_off now writes to 4 storage groups (all HKCU):
            //   1. Master notification channel: HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\Enabled (DWORD: 1=on/0=off)
            //   2. 11 sub-channels: HKCU\...\Notifications\Settings\Windows.SystemToast.SecurityAndMaintenance\{sub-channel}\Enabled (DWORD: 1=on/0=off)
            //   3. 11 CheckSetting binary blobs: HKCU\...\Security and Maintenance\Checks\{GUID}.check.{N}\CheckSetting (BINARY)
            //   4. Legacy HideSCAHealth: HKCU\...\Policies\Explorer\HideSCAHealth (DWORD: 1=off/0=on) - backward compat
            // The apply/compute code in BackgroundCfgTab.xaml.cs (ApplyActctrToggle / ComputeActctrIsOn)
            // writes ALL 4 groups with read-back verification. See ActctrNotifBaseKey / ActctrNotifValueName.
            ["sec_internet"] = new SecurityMaintenanceEntry
            {
                Id="sec_internet", Category="system", Label="Internet Security Settings",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.104",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 3F ED 25 AD 5C 00 F7 E8 2E 57 DA 7C 99 3C 5B 95 FA 2C BC D9 1E 9D 42 98 27 75 07 4A CD 06 DB DC 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 E4 09 B5 EB 86 17 AA 89 43 17 41 8A 05 3D 7A EE 9C 94 71 3D 52 93 A1 50 7D B1 95 4A 6D 1C DE E3 30 00 00 00 62 A6 24 66 75 56 0E 42 2D CE B7 6C 95 5F 56 66 A4 37 E3 97 A5 5E 77 99 0A FE ED EB 9F EB 14 9A F8 A3 51 A2 73 49 E5 48 D4 24 2B 21 68 3B 1F 2A 40 00 00 00 88 C5 5E FA 44 74 C8 A2 51 66 82 01 C3 98 FF 48 D5 D6 66 45 4C E5 15 AC 12 4B 3F 2C BB 06 97 72 4E 05 9F C4 18 C4 26 D3 70 2D 3E F6 87 7D 01 4B B5 9B 2D 7F AE 53 3F 2B 08 80 A5 F3 22 DA BA 8A"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["sec_firewall"] = new SecurityMaintenanceEntry
            {
                Id="sec_firewall", Category="system", Label="Network Firewall",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.102",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 7B 05 E4 9B 6B C1 29 FD B2 E5 B5 1C FE 05 CA ED 41 65 EE FE 99 99 00 EA F7 3F 9E A1 1B AC FE 18 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 7C 62 CC 8F DA E3 9D 9A A0 FD E3 57 A2 87 6E 85 04 F3 91 D0 A1 6D E5 6E 42 F9 FC 5E BA 91 D4 1F 30 00 00 00 4B 81 5C B6 10 C5 98 13 29 CC 92 A5 9C C5 69 D6 7F 6C F3 1F 07 2E 6F 14 27 2F E2 06 92 92 15 C0 21 1E 57 6E F8 B7 40 D8 51 1C D7 6E 30 EF 10 05 40 00 00 00 1A E8 FB D2 04 4C FD 22 EA A0 7B BB CF ED E1 60 68 6D 23 24 C0 9D E9 14 8C 63 B7 9A DA 35 53 7F 03 20 D2 25 98 69 DF 6A FA 80 36 9F 15 8E 2F 9F 20 4F 94 FE DD 14 E7 CA A0 C0 F3 00 45 A2 D2 E3"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["sec_uac"] = new SecurityMaintenanceEntry
            {
                Id="sec_uac", Category="system", Label="User Account Control",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 E5 62 86 09 86 36 F4 01 34 8D A6 B6 33 76 6C 6C 35 1F 79 77 F2 74 97 AE D7 B5 3D D0 AA 9B 19 41 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 3C 24 F3 61 6D D8 13 26 65 E5 D5 3F D1 CE D5 18 21 68 8B 72 10 B9 4C 87 7F D5 3A 8D FA AF 7C F5 30 00 00 00 2A 83 23 D8 44 F0 41 1B BB 71 C1 F6 B1 E5 F5 C2 F2 49 15 4D C0 0C 84 92 28 5A 4E AB 46 39 55 51 C4 3C DB AE AC C4 D3 E9 A8 43 B5 E8 AD 16 1F 2A 40 00 00 00 7A E6 A8 42 A8 27 E0 81 53 31 12 02 86 B4 DD 74 40 1B FD E6 B4 2B CD 59 F9 8F F9 97 CA 2B 26 C0 F5 18 96 75 79 7A F0 CF 36 43 69 0F 1A DD 7D 0A 23 E2 60 2F 18 80 07 31 42 AF 0D 86 17 79 66 F9"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["sec_virus"] = new SecurityMaintenanceEntry
            {
                Id="sec_virus", Category="system", Label="Virus Protection",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{E8433B72-5842-4d43-8645-BC2C35960837}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 43 BF 99 F0 87 FD E8 21 45 85 0A DF E7 26 F8 41 BC 06 8C A9 E5 CF AF 12 E8 17 36 C1 6E 94 87 09 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 4D 0D 9C FE D7 68 C0 50 96 EE 8B 21 17 EB 2C 46 71 F5 D4 F7 5C 83 9E 48 66 97 5A 58 1F 43 7E FE 30 00 00 00 FB 2F C8 A6 66 58 3D A0 0C 1B 9F AF C2 1E 50 BD 27 D7 DB 96 58 1A 27 19 58 15 DF 05 61 71 C8 8D C9 D6 98 C8 AA C9 C5 51 A7 84 EC E3 5D 95 70 0B 40 00 00 00 C9 3D B4 3D 96 4F 7C 02 B1 F2 D9 B1 8F 15 A4 3A AA 84 AF BD 92 E9 FE 26 A9 67 A8 55 AA 94 67 B6 44 1F D7 7C EC 9B 88 9B 83 78 AD 5E 1E 6C 1C B9 9B 93 35 A8 B4 82 CE 5D 90 83 9F 04 7F 18 56 16"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_backup"] = new SecurityMaintenanceEntry
            {
                Id="maint_backup", Category="system", Label="Windows Backup",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{01979c6a-42fa-414c-b8aa-eee2c8202018}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 DB ED B2 D1 88 6A 0D 9B 17 B1 B6 51 61 19 0E BE 32 C2 6B 99 F9 73 BC 65 C8 8E B5 7B 5F F5 B4 BF 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 DF A1 F4 B7 16 07 15 BB 1A 22 6D 1C F7 FD DB EA 2B 6E 02 E6 C2 6D 89 5E AC 76 35 B9 BD 4B 15 CB 30 00 00 00 91 AD 88 54 C8 EB 2A AF 92 7C 84 04 8E B7 60 3D 9B C8 1A C7 62 33 3C C2 B4 C9 E6 15 AC 68 3A 36 2B F8 89 BC 03 2F 14 E4 4A 4A 87 96 9C 00 A4 EA 40 00 00 00 48 55 04 2B CF 28 C7 E4 07 D3 B2 F0 DA C5 11 90 86 0E B3 1B F8 48 1F C2 F0 13 4A 84 D1 0A 9F 42 E7 CE 0F 7A A6 18 EC 01 FB F8 86 BF 9B E7 D0 14 69 12 1D 98 D9 24 B9 59 FE AD DF 6D B5 66 90 03"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_auto"] = new SecurityMaintenanceEntry
            {
                Id="maint_auto", Category="system", Label="Automatic Maintenance",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{DE7B24EA-73C8-4A09-985D-5BDADCFA9017}.check.800",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 08 B5 83 D0 DE 2E AE C3 7A FF 84 B9 EE 19 AA 64 AF 97 A7 00 C1 E5 33 1E B8 12 2D 1D AD 68 9B 46 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 90 FC 8A 81 A8 BC F5 85 25 24 82 33 C9 5F 2B 3F EA DD 9F 4F 0F 62 8B 77 C1 70 0B 4F 18 DD 13 01 30 00 00 00 2F 3A 4A E3 60 23 A5 29 E1 8E 71 DB C5 80 AF 16 AB 51 97 EC 6B 7A BD AD 1E DC 36 AE B4 53 6F E4 28 B1 93 BC AA E7 4A C7 EF 0D 26 9C 96 34 C9 14 40 00 00 00 84 B6 28 49 BA 6E AE 4D CA 8C AF B8 BC 9A DA 6E 69 06 92 FB E1 F5 36 7B 49 E8 98 C9 99 D2 84 D0 F1 48 FF 4B C7 5E 41 8A 6A 38 7C 52 B8 58 4D D2 A2 91 6A 1E 56 1F D1 C2 35 AA 72 B1 B7 BB C0 AD"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_drive"] = new SecurityMaintenanceEntry
            {
                Id="maint_drive", Category="system", Label="Drive Status",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{3FF37A1C-A68D-4D6E-8C9B-F79E8B16C482}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 DD E7 C9 94 C1 02 52 F2 FB 84 F7 0D 80 AB 55 BE 7A 4A 03 11 3A 88 7B 26 F8 4C 1F D3 7C 7F 68 26 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 CD 0D A9 41 B0 85 79 BB 96 7C A6 04 1B 0A 63 72 BE 3D D3 A1 07 A2 DE 6A 09 FC 81 E2 94 87 97 9B 30 00 00 00 56 35 A2 43 EA BA 30 C1 E6 42 FA B9 D9 19 8A B7 2E BB BF D9 14 DB 2F 6E A7 15 9B 8C CB 27 86 41 BD 4F 3F CB BF 66 7A 87 20 2B B2 2A 19 36 E9 39 40 00 00 00 1A 8D DA DE 81 42 7B 70 7D 01 3E 3B 0E 97 B0 7A 83 42 B2 2C 07 A0 48 0D 59 24 6D B7 3B 11 15 49 AF DB E8 BE 1C 23 38 C8 8C 46 22 B9 39 3D 6A DA 8D 74 70 5D C2 C0 96 BC 26 C8 A2 DA CF 7C 81 67"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_trouble"] = new SecurityMaintenanceEntry
            {
                Id="maint_trouble", Category="system", Label="Windows Troubleshooting",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{A5268B8E-7DB5-465b-BAB7-BDCDA39A394A}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 09 64 F8 B7 B3 3B C9 99 83 40 BB D7 B2 58 22 7D 88 3C 5A 4E E7 13 AD C9 31 0F DA 6D 71 8F 06 1E 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 D2 AE 82 A2 D4 10 95 07 AE C7 FD CA 4E B2 E4 5E 46 3B 08 F2 4F AD 4D 22 13 91 3B C0 B7 FB CE 01 30 00 00 00 43 74 F2 A4 4B BC 64 40 DB A5 66 A0 C9 15 4D 8E B2 F8 6C 3F 47 96 45 19 50 F3 CB 2E 1E D5 CA EA A5 A0 44 D7 2D B4 FC 90 8F EA E1 91 4B 05 FA 84 40 00 00 00 B3 F8 A0 64 12 A9 1D A6 2E 69 1F 54 34 53 77 C2 21 E5 35 43 0B AE 54 21 7C 12 AA 19 0A BD 93 42 76 96 CA A1 BF 73 3F A2 CC 58 8B 32 28 A4 DB A8 24 AC 21 D6 41 EC E6 5E 80 AC 2C 81 E2 2F BE 0E"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_filehistory"] = new SecurityMaintenanceEntry
            {
                Id="maint_filehistory", Category="system", Label="File History",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{B447B4DB-7780-11E0-ADA3-18A90531A85A}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 E3 40 1E F1 F0 B7 10 BA 47 FC 0E E4 3A 8A 72 29 11 EC E8 E8 41 08 08 E9 DE 27 EB F4 4E 0C 13 48 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 63 8F D0 9D F8 AE 76 75 EA 3A 03 95 9F BC F9 15 93 E5 2D 24 83 A6 1A E3 2C 9E C3 17 5E B3 45 83 30 00 00 00 1C 2C D1 F9 EB DD B8 C8 1A C2 F9 2C 38 E1 FC D6 A1 FB 06 3C DC 44 56 4D 8F 33 3E 33 16 B1 9F 7D 90 D7 09 5F 3F 1F 17 50 0E 05 DB AF 36 D3 ED EA 40 00 00 00 2B 66 B1 14 A8 48 F5 BC 2D 40 AC B2 32 8D 67 1F B0 C9 0D 76 0D C4 BA 7E 70 35 9C A0 E4 0D 79 91 A5 36 42 E3 5A E3 6F 1F DC 84 9E 66 A6 D8 43 3C FA 65 64 25 3A 5F E0 15 D7 CF A0 5A F6 48 A9 A9"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_storage"] = new SecurityMaintenanceEntry
            {
                Id="maint_storage", Category="system", Label="Storage Spaces",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{AA4C798D-D91B-4B07-A013-787F5803D6FC}.check.100",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 8E 29 E9 3F DA 51 5F C5 F0 16 80 A8 3F A8 25 F2 10 C8 A4 26 B1 FD 1C E0 DA D3 66 97 4E F3 E5 E1 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 27 9D 05 60 93 B3 27 1F 49 36 1C 74 3A A2 54 67 E1 5F 1E 4F 7E 03 64 0E 6E 7D 56 0E 50 2E 36 5F 30 00 00 00 21 39 3E 18 60 74 A6 18 95 92 A3 C8 30 9E 82 E2 16 D8 FB F5 61 51 D8 63 08 CC 5D 15 ED 33 53 14 86 D4 18 27 68 EB CA 72 5C 50 2B 37 16 D3 B3 E1 40 00 00 00 11 FB EA B7 26 18 35 84 8A 1D 9F 82 70 39 03 3D E7 D8 C9 FC 1A D2 D8 CD 5E 86 DF C3 36 28 A4 1F F3 E0 08 D1 CD 89 D9 31 69 97 18 7E C3 F5 5B 59 8D 18 9D F0 9D 15 19 CC 00 F9 49 4E 6F EA F6 D1"),
                SupportedOS=new[]{"win10","win11"}
            },
            ["maint_workfolders"] = new SecurityMaintenanceEntry
            {
                Id="maint_workfolders", Category="system", Label="Work Folders",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{34A3697E-0F10-4E48-AF3C-F869B5BABEBB}.check.9001",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 EB 73 9A 58 00 18 1F EC C1 CA 5A 77 8B C5 CD 8C 15 B5 D1 B4 68 E3 8D 28 67 65 25 28 13 AE 1C A0 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 61 E0 40 3E 12 D5 DA 1A 20 0D AD 3F F9 BC 31 15 78 21 A8 81 B0 95 CA 2C 60 97 CC B6 7A 05 B9 CA 30 00 00 00 A5 BD 87 3C AE D4 15 1B 7E 97 21 04 FA 75 51 A2 8A 36 3B EC 94 A8 3F FF FE E5 63 D6 9A 36 9C CF BE 06 8D 2E 1A 27 02 2A DF 70 07 9E C7 C5 75 04 40 00 00 00 89 15 43 19 2B C7 2A D6 0C 6E 01 B3 A8 4F 62 B9 84 1D 03 C8 BC 5F 77 7A 64 DD 67 DF 40 DB 32 AA DB 1D 3B 0F C2 0E 2D 38 59 C7 70 31 33 B1 C2 8F 14 79 10 68 75 AD 77 E0 08 17 FE B6 D5 B1 E5 2E"),
                SupportedOS=new[]{"win10","win11"}
            },
            // NOTE: This key duplicates sec_uac ({C8E6F269...}.check.0).
            // maint_windowsupdate is GRAYED via ActctrGrayedIds so it won't be written,
            // but the duplicate exists in the registry. Kept for consistency.
            ["maint_windowsupdate"] = new SecurityMaintenanceEntry
            {
                Id="maint_windowsupdate", Category="system", Label="Windows Update",
                Key=@"Software\Microsoft\Windows\CurrentVersion\Security and Maintenance\Checks\{C8E6F269-B90A-4053-A3BE-499AFCEC98C4}.check.0",
                ValueName="CheckSetting",
                CheckedBlob = new byte[] { 0x23,0x00,0x41,0x00,0x43,0x00,0x42,0x00, 0x6C,0x00,0x6F,0x00,0x62,0x00,0x00,0x00, 0x00,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0x01,0x00,0x00,0x00,0x00,0x00,0x00,0x00, 0xE0,0xE0,0x7F,0x06 },
                UncheckedBlob = RegistryHelper.HexStringToByteArray("01 00 00 00 D0 8C 9D DF 01 15 D1 11 8C 7A 00 C0 4F C2 97 EB 01 00 00 00 61 F3 EC 85 60 19 68 4C 93 43 1B 19 69 22 9A A7 00 00 00 00 02 00 00 00 00 00 10 66 00 00 00 01 00 00 20 00 00 00 E5 62 86 09 86 36 F4 01 34 8D A6 B6 33 76 6C 6C 35 1F 79 77 F2 74 97 AE D7 B5 3D D0 AA 9B 19 41 00 00 00 00 0E 80 00 00 00 02 00 00 20 00 00 00 3C 24 F3 61 6D D8 13 26 65 E5 D5 3F D1 CE D5 18 21 68 8B 72 10 B9 4C 87 7F D5 3A 8D FA AF 7C F5 30 00 00 00 2A 83 23 D8 44 F0 41 1B BB 71 C1 F6 B1 E5 F5 C2 F2 49 15 4D C0 0C 84 92 28 5A 4E AB 46 39 55 51 C4 3C DB AE AC C4 D3 E9 A8 43 B5 E8 AD 16 1F 2A 40 00 00 00 7A E6 A8 42 A8 27 E0 81 53 31 12 02 86 B4 DD 74 40 1B FD E6 B4 2B CD 59 F9 8F F9 97 CA 2B 26 C0 F5 18 96 75 79 7A F0 CF 36 43 69 0F 1A DD 7D 0A 23 E2 60 2F 18 80 07 31 42 AF 0D 86 17 79 66 F9"),
                SupportedOS=new[]{"win10","win11"}
            }
        };

        public static readonly RegistryEntry[] All = new[]
        {
            new RegistryEntry { Id="show_hidden", Category="explorer",
                Label="Show \"Hidden Files & Folders\"",
                Hive="HKCU", Key=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                ValueName="Hidden", ValueType="DWORD", CfgValue=1, DefaultValue=2, OnValue=1, MissingMeansOn=false, MicrosoftDefault=2,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="show_ext", Category="explorer",
                Label="Show \"Filename Extension\"",
                Hive="HKCU", Key=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                ValueName="HideFileExt", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=false, MicrosoftDefault=1,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="show_sysfiles", Category="explorer",
                Label="Show \"OS Files\"",
                Hive="HKCU", Key=@"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                ValueName="ShowSuperHidden", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=0,
                SupportedOS=new[]{"win7","win10","win11"} },
            // ── B-5: Explorer additions ────────────────────────────────────────────
            // lnk_arrow_off: HKLM Shell Icons "29" = blank icon path (shortcut arrow hidden).
            //   ON  = write "29" = %ProgramData%\1MoreClick\Blank.ico,0  (ExpandString)
            //   OFF = delete "29" value (arrow restored)
            // ctx_classic: HKCU\...\CLSID\{86ca1aa0-...}\InprocServer32 — classic/modern menu.
            // Both need DELETE semantics on OFF, routed via SystemSpecialAction.
            new RegistryEntry { Id="lnk_arrow_off", Category="explorer",
                Label="Shortcut Arrow Removal",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Shell Icons",
                ValueName="29", ValueType="ExpandString",
                CfgValue=@"%ProgramData%\1MoreClick\Blank.ico,0",
                DefaultValue=null, OnValue=@"%ProgramData%\1MoreClick\Blank.ico,0",
                MicrosoftDefault=null, MissingMeansOn=false,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="ctx_classic", Category="explorer",
                Label="Classic Context Menu (Win10-style)",
                Hive="HKCU", Key=@"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}\InprocServer32",
                ValueName="(Default)", ValueType="STRING", CfgValue="", DefaultValue=null, OnValue="", MissingMeansOn=false,
                SupportedOS=new[]{"win11"} },
            new RegistryEntry { Id="uac_off", Category="system",
                Label="User Account Control (UAC)",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System",
                ValueName="EnableLUA", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=false,
                InvertToggleValue=true,
                SupportedOS=new[]{"win7","win10","win11"} },
            // B1c (PM-verified key): the proven switch for the Security & Maintenance
            // (Action Center) notification is HideSCAHealth (DWORD) under
            // HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer.
            //   1 = disable/hide the notification, 0 = enable it.
            //   Missing value = Windows factory state = notifications enabled => ON.
            // HKCU => plain write, no ACL bypass needed. Applied ONLY on APPLY ALL
            // via ApplyActctrToggle (DeferredQueue rule 07).
            new RegistryEntry { Id="actctr_off", Category="system",
                Label="Security & Maintenance Notification",
                Hive="HKCU", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer",
                ValueName="HideSCAHealth", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="sys_protect", Category="system",
                Label="System Restore Protection",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore",
                ValueName="DisableSR", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=false,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="no_remote", Category="system",
                Label="Remote Assistance",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Control\Remote Assistance",
                ValueName="fAllowToGetHelp", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=true, MicrosoftDefault=1, // B34: label-truth — toggle ON = Remote Assistance Allowed (fAllowToGetHelp=1, also the MS factory); missing value = ON
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="best_appear", Category="system",
                Label="Adjust for Appearance",
                Hive="HKCU", Key=@"Software\Microsoft\Windows\CurrentVersion\Explorer\VisualEffects",
                ValueName="VisualFXSetting", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="no_autoreboot", Category="system",
                Label="Reboot on Failure",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Control\CrashControl",
                ValueName="AutoReboot", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=true, MicrosoftDefault=1, // B34: label-truth — toggle ON = automatically restart ON (AutoReboot=1, also the MS factory); missing value = ON
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="no_logevent", Category="system",
                Label="Startup & Recovery Setting - Time to display recovery options",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Control\CrashControl",
                ValueName="LogEvent", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=false,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="bcd_timeout", Category="system",
                Label="Startup & Recovery Setting - Time to display list of operating systems",
                IsCmdType=true,
                Command="bcdedit /timeout 0",
                ReverseCmd="bcdedit /timeout 30",
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="monitor_timeoff", Category="system",
                Label="Turn off the Display & Sleep",
                IsCmdType=true,
                Command="powercfg /change monitor-timeout-ac 0",
                ReverseCmd="powercfg /change monitor-timeout-ac 10",
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="sleep_timeoff", Category="system",
                Label="When the PC Sleep",
                IsCmdType=true,
                Command="powercfg /change sleep-timeout-ac 0",
                ReverseCmd="powercfg /change sleep-timeout-ac 10",
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="autoplay_off", Category="system",
                Label="AutoPlay",
                Hive="HKCU", Key=@"Software\Microsoft\Windows\CurrentVersion\Explorer\AutoplayHandlers",
                ValueName="DisableAutoplay", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false,
                SupportedOS=new[]{"win7","win10","win11"} },
            // B2-Fix1 (PM decision): NoAutoUpdate under ...\WindowsUpdate\AU is a valid
            // Windows 11 policy - the row must NOT be grayed/disabled on Win11.
            // SupportedOS was wrongly missing "win11" (every other WU row has it).
            new RegistryEntry { Id="wu_os", Category="wu",
                Label="Windows \"OS Update\" (NoAutoUpdate)",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate\AU",
                ValueName="NoAutoUpdate", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true, MicrosoftDefault=0,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="wu_store", Category="wu",
                Label="Microsoft \"Store Update\" (WindowsStore)",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\WindowsStore",
                ValueName="AutoDownload", ValueType="DWORD", CfgValue=2, DefaultValue=2, OnValue=4, MissingMeansOn=true, MicrosoftDefault=4,
                SupportedOS=new[]{"win10","win11"} },
            // B2-Fix3 (PM decision, Windows Update Category List.md): the factory state of
            // IsContinuousInnovationOptedIn is ABSENT -> MicrosoftDefault = null so OriDef
            // DELETEs the value instead of writing the number 0.
            new RegistryEntry { Id="wu_latest", Category="wu",
                Label="\"Get the Latest\" Updates (IsContinuousInnovationOptedIn)",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",
                ValueName="IsContinuousInnovationOptedIn", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="wu_driver", Category="wu",
                Label="Windows \"Driver Update\" (ExcludeWUDriversInQualityUpdate)",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate",
                ValueName="ExcludeWUDriversInQualityUpdate", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true, MicrosoftDefault=0,
                SupportedOS=new[]{"win10","win11"} },
            // B2-Fix3 (PM decision, Windows Update Category List.md): the factory state of
            // AllowMUUpdateService is ABSENT -> MicrosoftDefault = null so OriDef DELETEs
            // the value instead of writing the number 0.
            new RegistryEntry { Id="wu_msprod", Category="wu",
                Label="\"Microsoft Products\" Updates (AllowMUUpdateService)",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\WindowsUpdate\UX\Settings",
                ValueName="AllowMUUpdateService", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false, MicrosoftDefault=null,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="wu_service", Category="wu",
                Label="Windows Update Service (wuauserv)",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Services\wuauserv",
                ValueName="Start", ValueType="DWORD", CfgValue=3, DefaultValue=4, OnValue=3, MissingMeansOn=true,
                SupportedOS=new[]{"win7","win10","win11"} },
            new RegistryEntry { Id="wu_medic", Category="wu",
                Label="WU Medic Service (WaaSMedicSvc)",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Services\WaaSMedicSvc",
                ValueName="Start", ValueType="DWORD", CfgValue=3, DefaultValue=4, OnValue=3, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="wu_uso", Category="wu",
                Label="Update Orchestrator Service (UsoSvc)",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Services\UsoSvc",
                ValueName="Start", ValueType="DWORD", CfgValue=2, DefaultValue=4, OnValue=2, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            // ── SECURITY category (SET B-3 Phase 1, reordered B-3 P5 Task 2) ─────
            // B-3 P5: display order + exact labels fixed per spec (registry ids/values
            // unchanged). Display order == catalog order (RenderList preserves it).
            // B-3 P7: EXACTLY the 11 KB rows — Device Encryption (sec_devencrypt)
            // moved to the `system` category per owner decision:
            //   1 Windows Defender            (sec_defender / master)
            //   2 Real-time Protection        (sec_rtp)
            //   3 Tamper Protection           (sec_tamper)
            //   4 Dev Drive Protection        (sec_devdrive, working on build >= 22631,
            //                                  grayed below — gated in code-behind)
            //   5 Cloud-Delivered Protection  (sec_cloudprot)
            //   6 Automatic Sample Submission (sec_samplesubmit)
            //   7 SmartScreen | Defender      (sec_ss_defender)
            //   8 SmartScreen | Edge          (sec_ss_edge)
            //   9 SmartScreen | Store         (sec_ss_store)
            //  10 SmartScreen | PUA           (sec_pua)
            //  11 Drive Exclusion             (sec_exclusion, command-type)
            // sec_smartscreen stays LAST and is HIDDEN from the security list
            // (see SecurityHiddenIds) — superseded by the 3 specific SmartScreen rows.
            // Convention: ON = feature ENABLED (write OnValue), OFF = DISABLED (DefaultValue).
            new RegistryEntry { Id="sec_defender", Category="security",
                Label="Windows Defender",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows Defender",
                ValueName="DisableAntiSpyware", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true, MicrosoftDefault=0,
                SupportedOS=new[]{"win10","win11"} },
            // ── B-3 PHASE 3 — Windows Security full catalog ────────────────────────
            // Convention identical to the rest of the security category:
            //   ON  = feature ENABLED  (write OnValue)
            //   OFF = feature DISABLED (write DefaultValue)
            //   MissingMeansOn=true where factory/absent policy = feature enabled.
            // Values verified against Microsoft Learn (see docs/headshot_reference.md §7):
            //   - DisableRealtimeMonitoring lives under Policies\...\Windows Defender\
            //     Real-Time Protection (NOT the non-policies key) — corrected from task spec.
            new RegistryEntry { Id="sec_rtp", Category="security",
                Label="Real-time Protection",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows Defender\Real-Time Protection",
                ValueName="DisableRealtimeMonitoring", ValueType="DWORD", CfgValue=0, DefaultValue=1, OnValue=0, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_tamper", Category="security",
                Label="Tamper Protection",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows Defender\Features",
                ValueName="TamperProtection", ValueType="DWORD", CfgValue=5, DefaultValue=0, OnValue=5, MissingMeansOn=true, MicrosoftDefault=5, // B33: TP factory = ON value (5), NOT 4 [PM-verified: TP ON by default for consumer devices]
                RequiresAclBypass=true,
                SupportedOS=new[]{"win10","win11"} },
            // B-3 P7 R3: Dev Drive Protection is now a WORKING toggle on supported OS
            // (Windows 11 build >= 22631 / 23H2). The OS control surface for Dev Drive
            // AV/filter policy is `fsutil devdrv` (documented; no supported registry
            // toggle exists). Implemented via the EXISTING command-type path
            // (ProcessHelper.RunPowerShell + ClassifyWriteFailure) — same machinery as
            // sec_exclusion, no new write path. Build gating lives in code-behind
            // (RenderList): below build 22631 the row renders grayed "not supported".
            new RegistryEntry { Id="sec_devdrive", Category="security",
                Label="Dev Drive Protection",
                Hive=null, Key=null, ValueName=null, ValueType=null,
                IsCmdType=true,
                Command="fsutil devdrv setFsFilterPolicy <vol> default|detachable (per Dev Drive volume)",
                ReverseCmd="(same command inverted — per-volume filter policy round-trip)",
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_cloudprot", Category="security",
                Label="Cloud-Delivered Protection",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows Defender\SpyNet",
                ValueName="SpynetReporting", ValueType="DWORD", CfgValue=2, DefaultValue=0, OnValue=2, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_samplesubmit", Category="security",
                Label="Automatic Sample Submission",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows Defender\SpyNet",
                ValueName="SubmitSamplesConsent", ValueType="DWORD", CfgValue=1, DefaultValue=2, OnValue=1, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_ss_defender", Category="security",
                Label="SmartScreen | Defender",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows\System",
                ValueName="EnableSmartScreen", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_ss_edge", Category="security",
                Label="SmartScreen | Edge",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Edge",
                ValueName="SmartScreenEnabled", ValueType="STRING", CfgValue="1", DefaultValue="0", OnValue="1", MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_ss_store", Category="security",
                Label="SmartScreen | Store",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\AppHost",
                ValueName="EnableWebContentEvaluation", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_pua", Category="security",
                Label="SmartScreen | PUA",
                Hive="HKLM", Key=@"SOFTWARE\Policies\Microsoft\Windows Defender",
                ValueName="PUAProtection", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} },
            new RegistryEntry { Id="sec_exclusion", Category="security",
                Label="Drive Exclusion",
                Hive=null, Key=null, ValueName=null, ValueType=null,
                IsCmdType=true,
                Command="(applied per-drive via Add-MpPreference at APPLY ALL)",
                ReverseCmd="(removes ONLY the drives this app added — see exclusions_added.json)",
                SupportedOS=new[]{"win10","win11"} },
            // B-3 P4: migrated from the deleted legacy `defender` category (old id: enc_off).
            // B-3 P7 (owner decision): moved OUT of `security` into the EXISTING
            // `system` category so Windows Security renders exactly the 11 KB rows.
            // NOTE: semantics preserved EXACTLY from the old row — ON = encryption DISABLED
            // (write PreventDeviceEncryption=1), OFF = MS default (write 0), MissingMeansOn=false.
            // This intentionally deviates from the security-category "ON = feature enabled"
            // convention so existing technician workflows keep their familiar toggle meaning.
            // RequiresAclBypass stays TRUE so the write keeps flowing through
            // WriteValueWithAclBypass exactly as it did while categorized `security`
            // (no new write path — same ACL-bypass helper).
            new RegistryEntry { Id="sec_devencrypt", Category="system",
                Label="Device Encryption",
                Hive="HKLM", Key=@"SYSTEM\CurrentControlSet\Control\BitLocker",
                ValueName="PreventDeviceEncryption", ValueType="DWORD", CfgValue=1, DefaultValue=0, OnValue=1, MissingMeansOn=false,
                RequiresAclBypass=true,
                SupportedOS=new[]{"win10","win11"} },
            // gpedit_home: gpedit.msc install/uninstall for Windows Home
            // Pro/Enterprise have gpedit.msc natively - this item will be grey/out when IsCompatible=false
            // Home can install via DISM packages (ClientTools + ClientExtensions)
            new RegistryEntry { Id="gpedit_home", Category="system",
                Label="Enable Group Policy Editor (Windows Home Edition)",
                Hive=null, Key=null, ValueName=null, ValueType=null,
                IsCmdType=true,
                Command="dism /online /add-package /packagepath:\"Microsoft-Windows-GroupPolicy-ClientTools-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8,Microsoft-Windows-GroupPolicy-ClientExtensions-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8\" /norestart",
                ReverseCmd="dism /online /remove-package /packagename:Microsoft-Windows-GroupPolicy-ClientTools-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8 /packagename:Microsoft-Windows-GroupPolicy-ClientExtensions-Package~31bf3856ad364e35~amd64~~.NET Framework 4.8 /norestart",
                SupportedOS=new[]{"win10","win11"}, },
            // HIDDEN from the security display list (B-3 P5 Task 2): superseded by the
            // three specific SmartScreen rows. Kept in the catalog so SysDef/OriDef/
            // Export/Import coverage is unchanged — see SecurityHiddenIds in code-behind.
            new RegistryEntry { Id="sec_smartscreen", Category="security",
                Label="SmartScreen",
                Hive="HKLM", Key=@"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer",
                ValueName="SmartScreenEnabled", ValueType="STRING", CfgValue="Warn", DefaultValue="Off", OnValue="Warn", MissingMeansOn=true,
                SupportedOS=new[]{"win10","win11"} }
        };
    }
}
