 
# README — Build OneMoreClick.Core (Phase 1)

คู่มือสั้นๆ สำหรับนำ Codebase นี้ไปคอมไพล์บนเครื่องที่มี Visual Studio หรือ .NET SDK
เพื่อนำไปแพทช์/ทดแทน `1MoreClick.exe` (โครงสร้าง Tab 5 StartupTab)

---

## 1. ความต้องการของระบบ
- Windows 10/11
- Visual Studio 2019/2022 (Workload: .NET desktop development)
  หรือ .NET Framework 4.8 Developer Pack + `dotnet` CLI / MSBuild
- สิทธิ์ Administrator (โปรแกรมรัน installer ต้องเป็น Admin)

---

## 2. ไฟล์ในโปรเจกต์
```
src/OneMoreClick.Core/
├─ OneMoreClick.Core.csproj     # โปรเจกต์ .NET Framework 4.8 (Library)
├─ Models/UtilityItem.cs        # Model + InstallStatus enum
├─ GroupDetector.cs             # ตรวจกลุ่มด้วย Keyword
├─ ProcessLauncher.cs           # รัน runas + .msi ผ่าน msiexec
├─ VerifyInstall.cs             # เช็ค Registry + Program Files snapshot
├─ UiAutomation.cs              # ขับ UI ปุ่ม Agreement→Next→Install→Finish
├─ SpecialHandlers.cs           # Phase 2: ลบแอปแถม (Advanced + Uncheck)
├─ InstallerQueue.cs            # คิว Synchronous, max 10 นาที
└─ Logger.cs                    # เก็บ log + export .txt
```

---

## 3. ตั้งค่า References (สำคัญ)
`UiAutomation.cs` ใช้ Windows UI Automation (`System.Windows.Automation`)
ต้องเพิ่ม Reference 2 ตัวนี้ในโปรเจกต์ มิฉะนั้นคอมไพล์ไม่ผ่าน:

### วิธี A: ผ่าน Visual Studio
1. ขวาคลิกโปรเจกต์ → **Add → Reference...**
2. ค้นหาและติ๊กเลือก:
   - ✅ **UIAutomationClient**
   - ✅ **UIAutomationTypes**
3. กด OK

### วิธี B: แก้ไข .csproj โดยตรง
เพิ่มบล็อกต่อไปนี้ใน `<ItemGroup>` ของ `OneMoreClick.Core.csproj`:
```xml
<ItemGroup>
  <Reference Include="UIAutomationClient" />
  <Reference Include="UIAutomationTypes" />
</ItemGroup>
```
(ทั้งสอง assembly มาพร้อม .NET Framework 4.8 ไม่ต้อง NuGet)

---

## 4. วิธี Build

### ผ่าน Visual Studio
1. เปิด `OneMoreClick.Core.csproj`
2. เลือก Configuration = **Release** | Platform = **Any CPU**
3. Build → Build Solution (Ctrl+Shift+B)
4. ผลลัพธ์อยู่ที่ `bin\Release\OneMoreClick.Core.dll`

### ผ่าน Command Line (MSBuild / dotnet)
```bat
:: ใช้ Developer Command Prompt for VS
msbuild OneMoreClick.Core.csproj /p:Configuration=Release

:: หรือถ้ามี dotnet SDK ที่รองรับ net48
dotnet build OneMoreClick.Core.csproj -c Release
```

---

## 5. การนำไปใช้แพทช์ 1MoreClick.exe
- ไฟล์นี้เป็น **Library (.dll)** สำหรับนำโลจิกไปฝังใน 1MoreClick
- หากต้องการแพทช์แบบ Decompile:
  1. ใช้ dnSpy / ILSpy เปิด `net48\1MoreClick.exe`
  2. แทนที่คลาส `InstallerQueue`, `GroupDetector`, `UiAutomation` ด้วยซอร์สนี้
  3. เพิ่ม Reference `UIAutomationClient` / `UIAutomationTypes` ในโปรเจกต์ที่ decompile
  4. คอมไพล์ใหม่ → ได้ `1MoreClick.exe` เวอร์ชันปรับปรุง
- หรือเขียน WPF/WinForms Host เล็กๆ อ้างอิง `OneMoreClick.Core.dll` เรียก `InstallerQueue.RunAll()`

---

## 6. ข้อควรระวัง
- UI Automation เปราะบาง ถ้า installer เปลี่ยน Layout อาจคลิกพลาด
- ต้องรันโปรแกรมเป็น Administrator (คำสั่ง `runas`)
- Phase 2 บางรายการ (AcroRdr, AnyDesk, PotPlayer) ยังเป็น stub รอขยาย
- โปรแกรมต้องรันบน Windows เท่านั้น (ใช้ Registry / UIAutomation)

---

## 7. สรุปสถานะ Phase 1
| ส่วน | สถานะ |
|------|-------|
| ลบ timeout 60 วิ → รอ process หาย (max 10 นาที) | ✅ |
| UI Automation หาปุ่ม Active (ไม่ใช้ static delay) | ✅ |
| VerifyInstall (Registry + Program Files) | ✅ |
| คิว Synchronous | ✅ |
| runas Admin | ✅ |
| Keyword Detection ไม่ Hardcode | ✅ |
| Phase 2: เคลียร์แอปแถม (Unlocker/Partition Wizard) | ✅ |
| Build สำเร็จบนเครื่องมี VS | ⏳ (รอคอมไพล์บนเครื่องเป้าหมาย) |
