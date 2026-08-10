# Rule: Strict Versioning & Build Management

โปรเจกต์นี้ใช้ Semantic Versioning และข้อมูลถูกเก็บไว้ที่ `version.json`

## ⚠️ กฎเหล็ก (TEST BEFORE BUMP)
ห้ามขยับเลข Version หรือ Build Number เด็ดขาด จนกว่าจะรันโค้ดทดสอบผ่านจริง 100% ไม่มี Error

## เงื่อนไขการขยับเลข:
1. **Build Number:** บวกขึ้น 1 ทุกครั้งที่ Build สำเร็จ
2. **Patch (+1 ท้าย):** กรณีแก้บั๊ก / ปรับแต่งโค้ดเล็กน้อย
3. **Minor (+1 กลาง):** กรณีเพิ่มฟีเจอร์หรือฟังก์ชันใหม่
4. **Major (+1 หน้า):** กรณีรื้อระบบโครงสร้างหลัก