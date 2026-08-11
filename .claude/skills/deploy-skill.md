# Skill: Build Installer Application

เมื่อผู้ใช้สั่ง Build แบบตัวติดตั้ง:
1. อัปเดต `build_number` และ Version ใน `version.json` (เมื่อผ่านการทดสอบแล้ว)
2. ทำการ Force Clean ลบไฟล์แคชเก่าทั้งหมด
3. รันสคริปต์สร้างตัวติดตั้ง (Setup.exe)
4. ย้ายไฟล์ Setup ที่เสร็จสมบูรณ์มาวางไว้ที่โฟลเดอร์ `OUTPUT_READY/Installer` เท่านั้น

# Skill: Build Portable Application

เมื่อผู้ใช้สั่ง Build แบบพกพา:

1. อัปเดต `build_number` และ Version ใน `version.json` (เมื่อผ่านการทดสอบแล้ว)
2. ทำการ Force Clean ลบไฟล์แคชเก่าทั้งหมด
3. รันคำสั่งคอมไพล์ให้เป็นชุดไฟล์หรือไฟล์เดียวจบแบบไม่ต้องติดตั้ง
4. ย้ายไฟล์ผลลัพธ์ทั้งหมดมาวางไว้ที่โฟลเดอร์ `OUTPUT_READY/Portable` เท่านั้น

