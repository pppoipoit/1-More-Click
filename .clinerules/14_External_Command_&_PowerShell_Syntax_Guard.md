# Rule 14 — External Command & PowerShell Syntax Guard (ป้องกัน AI มโนคำสั่ง)

## หลักการ
"พิสูจน์ในเทอร์มินัลก่อน ฝังในโค้ดทีหลัง" — ห้าม AI เดาหรือจำ syntax ของเครื่องมือภายนอก (CLI/PowerShell/WMI) จากความจำเด็ดขาด

## ขั้นตอนบังคับก่อนฝังคำสั่งใน C#
1. **Terminal Probe:** รันคำสั่งที่ต้องการใช้ (เช่น vssadmin, bcdedit, wmic, Get-WmiObject, Enable-ComputerRestore) ใน PowerShell/CMD จริงก่อน
2. **Verify Output:** ต้องได้ผลลัพธ์ Success หรือ Output ที่ถูกต้อง ไม่มี Error เช่น "Invalid command", "null-valued expression"
3. **Check Quoting & Paths:** ตรวจสอบเครื่องหมาย Quote (' vs ") และ Path (C: vs C:\) ให้ตรงกับที่ CLI รับได้จริง
4. **Embed Exact String:** คัดลอก string ที่พิสูจน์แล้วว่าทำงานได้จริง ไปใส่ใน C# code เท่านั้น

## ห้ามทำเด็ดขาด
- ห้ามใช้ single quotes ('...') กับ native Windows CLI (เช่น vssadmin, diskpart) โดยไม่ได้เทสจริง
- ห้ามใส่ trailing backslash (C:\) ในคำสั่ง CLI โดยไม่ได้เทสจริง
- ห้ามฝังคำสั่งที่ยังไม่ได้รันในเทอร์มินัลลงในโค้ด
- ห้ามเดาพารามิเตอร์ของคำสั่ง (เช่น /for=, /on=) โดยไม่เช็ค help ของเครื่องมือนั้นๆ ก่อน