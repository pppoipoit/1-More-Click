# Rule: Tool Usage Policy — Shell vs C# vs File Editing

## หลักการสำคัญ

**ห้ามใช้ PowerShell/Shell แก้ไขไฟล์ C# (.cs, .xaml) เด็ดขาด**
นี่คือสาเหตุที่ `BackgroundCfgTab.xaml.cs` พัง (double-escaped quotes,
method nesting, 145+ errors) — PowerShell string manipulation ไม่เข้าใจ
C# interpolated strings, UTF-16 BE BOM, และ syntax ของ C#

## ✅ ใช้ PowerShell/Shell สำหรับ

| งาน | ตัวอย่าง |
|-----|---------|
| อ่านสถานะ Registry (วินิจฉัย) | `Get-ItemProperty` (อ่านค่ารีจิสทรีเฉพาะ, วินิจฉัย, ไม่เขียนทับ) |
| ตรวจสอบระบบ | `bcdedit /enum`, `powercfg`, `Get-Service` |
| สำรองไฟล์ / กู้คืน | `Copy-Item`, `Expand-Archive` |
| Build automation | `MSBuild`, `dotnet build` |
| คัดลอก / ตรวจสอบไฟล์ | `Copy-Item`, `fc /b`, SHA256 |
| สร้างสคริปต์ทดสอบ | `.ps1` files ใน `scripts/` |
| อ่านไฟล์เพื่อดูเนื้อหา | `Get-Content`, `Select-String` |

## ✅ ใช้ C# File Editing Tools (ของ Cline) สำหรับ

| งาน | ตัวอย่าง |
|-----|---------|
| แก้ไขไฟล์ `.cs` | แก้ method, เพิ่ม class, แก้ bug |
| แก้ไขไฟล์ `.xaml` | แก้ layout, เพิ่ม control |
| เพิ่มไฟล์ใหม่ | สร้าง `DpapiHelper.cs`, สร้าง rule file |
| ลบโค้ดที่ไม่ใช้ | ลบ method, ลบ using |
| แก้ comment / doc | แก้ XML doc, เพิ่มหมายเหตุ |

## ❌ ห้ามทำเด็ดขาด

| ห้าม | เหตุผล |
|------|--------|
| ใช้ PowerShell แก้ `.cs` / `.xaml` | PowerShell ไม่เข้าใจ C# syntax → double-escape, method nesting, encoding พัง |
| ใช้ regex แทนที่โค้ดใน `.cs` | regex ไม่เข้าใจ context ของ C# → แทนที่ผิดตำแหน่ง |
| ใช้ `Set-Content` / `Out-File` เขียน `.cs` | encoding เพี้ยน (UTF-16 BE BOM กลายเป็น UTF-8) |
| ใช้ `[System.IO.File]::WriteAllText` แก้ `.cs` | เหมือนกัน — ไม่เข้าใจ encoding เดิม |
| สร้าง `.ps1` เพื่อแก้โค้ดแล้วรัน | อ้อมเกินไป และเสี่ยงพัง |

## 🔧 วิธีแก้ไขไฟล์ C# ที่ถูกต้อง

1. **อ่านไฟล์** ด้วย file reading tools ของ Cline
2. **ระบุตำแหน่ง** ที่ต้องแก้ (บรรทัด, method, class)
3. **ใช้ file editing tools** ของ Cline แก้โดยตรง
   - `replace_in_file` สำหรับแทนที่ข้อความ
   - `insert_content` สำหรับเพิ่มโค้ด
   - `search_and_replace` สำหรับหาและแทนที่
4. **ตรวจสอบ** ว่าไฟล์ยัง compile ได้ (build test)
5. **ตรวจสอบ encoding** ว่ายังเป็น UTF-16 BE + BOM (`FE FF`)

## ⚠️ ข้อยกเว้น

ไฟล์เหล่านี้ใช้ PowerShell แก้ได้ (ไม่ใช่ C#):
- `.clinerules/*.md` (Markdown)
- `CHANGELOG.md`, `TODO.md` (Markdown)
- `version.json` (JSON — ใช้ `Set-Content` ได้)
- `.ps1` scripts (PowerShell เอง)
- `.bat` scripts (Batch)
- `.reg` files (Registry)

## 📌 กฎเหล็ก

**ถ้าต้องแก้ `.cs` หรือ `.xaml` → ใช้ file editing tools ของ Cline เท่านั้น**
**ถ้าต้องอ่าน/วินิจฉัย/ทดสอบระบบ → ใช้ PowerShell ได้**
**ถ้าไม่แน่ใจ → ถาม PM ก่อน อย่าเดา**