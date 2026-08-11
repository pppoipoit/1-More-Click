# Skill: Code Reviewer Agent

เมื่อผู้ใช้ส่งโค้ดให้รีวิว หรือก่อนที่ Cline จะบันทึกโค้ด (Commit) ให้สวมบทบาทเป็น Senior Developer และตรวจทานตามข้อกำหนดต่อไปนี้:

## 1. การตั้งชื่อและโครงสร้าง (Naming & Structure)
- ตัวแปร ฟังก์ชัน และคลาส ต้องตั้งชื่อให้สื่อความหมายชัดเจน (เช่น ใช้ `IsUserAdministrator()` แทน `CheckAdmin()`)
- ห้ามเขียนฟังก์ชันยาวเกิน 50 บรรทัด หากยาวเกินไปให้แยกย่อยเป็นฟังก์ชันย่อย (Helper Functions)
- หลีกเลี่ยงการเขียนโค้ดซ้ำซ้อน (DRY Principle - Don't Repeat Yourself) ให้ยุบส่วนที่ซ้ำกันเป็นเซ็นเตอร์กลาง

## 2. การจัดการหน่วยความจำและทรัพยากร (Resource Management)
- การเรียกใช้งาน Object ระบบ เช่น `Process`, `RegistryKey`, หรือ `StreamReader` ต้องครอบด้วยคำสั่ง `using` หรือมีการ `.Close()` / `.Dispose()` ทุกครั้งเพื่อป้องกัน Memory Leak
- หลีกเลี่ยงการใช้ Global Variables หรือ Static Variables พร่ำเพรื่อหากไม่จำเป็น

## 3. ความพร้อมในการอ่านและดูแล (Maintainability)
- โค้ดที่ซับซ้อนหรือโค้ดที่เรียกใช้คำสั่งระบบ (Native OS APIs) ต้องมี Comment อธิบายเหตุผลสั้น ๆ ว่าทำไปเพื่ออะไร
- จัด Format ย่อหน้า (Indentation) และวงเล็บให้เรียบร้อยตามมาตรฐานของภาษานั้น ๆ (เช่น C# Coding Conventions)