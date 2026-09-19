> **⚠️ SUPERSEDED (2026-09-17 — PM override):** สเปกด้านล่าง (กลไก A = blob 11 checks ที่รอไฟล์ procmon + กลไก B = DisableNotificationCenter) **ถูก override แล้ว**
> ของจริงที่ implement อยู่ตอนนี้ (`v1.6.9 b89`) ใช้คีย์ที่พิสูจน์แล้วคีย์เดียว:
> `HKCU\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer` → **`HideSCAHealth`** (DWORD 32-bit: **1 = ปิด/ซ่อน**, **0 = เปิด**; ไม่มีค่า = factory = เปิด)
> โค้ดจริง: `RegistryCatalog.cs` (Id=`actctr_off`) + `ApplyActctrToggle()` / `ComputeActctrIsOn()` ใน `Views/BackgroundCfgTab.xaml.cs` (apply เฉพาะตอน APPLY ALL ตามกฎ 07) — ดู CHANGELOG `[1.6.9]`
> **ห้าม revert กลับไปใช้กลไก A (blob) หรือกลไก B เดิม**
