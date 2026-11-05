# Rule 13: Mandatory Post-Task Build & Deploy Pipeline (บังคับทำหลังแก้โค้ดทุกครั้ง)

## หลักการ
หลังจากแก้ไขโค้ดหรือไฟล์คอนฟิก (.cs, .xaml, .json, .md) ใดๆ เสร็จสิ้น AI **ต้อง** ดำเนินการ Build และ Deploy ให้เสร็จสมบูรณ์ด้วยตนเอง ก่อนรายงานผลว่า "งานเสร็จ" ห้ามทิ้งงานค้างไว้ให้เจ้าของโปรเจคต้องกด Build เอง

## ขั้นตอนบังคับ (ต้องทำเรียงลำดับ ห้ามข้าม)
1. **Force Clean (Rule 03):** ลบโฟลเดอร์ `src/1MoreClick.App/obj` และ `src/1MoreClick.App/bin` ทิ้งทั้งหมด
2. **Build Release:** รันคำสั่ง `MSBuild src/1MoreClick.App/1MoreClick.App.csproj /p:Configuration=Release` (ต้องได้ 0 errors)
3. **Deploy:** คัดลอกไฟล์ `.exe` และ `version.json` ที่ Build ได้ ไปทับที่  `OUTPUT_READY/Portable/`
4. **Git Commit:** Commit การเปลี่ยนแปลงพร้อม Message ตามรูปแบบที่กำหนด

## ข้อยกเว้นและวิธีจัดการ
หาก Environment ของ AI ขาดเครื่องมือ Build (.NET Framework 4.8 SDK) AI **ต้อง**:
1. แจ้งเจ้าของโปรเจคทันทีว่า "เครื่อง AI ไม่มีเครื่องมือ Build"
2. เตรียมไฟล์ทั้งหมดให้พร้อม และระบุคำสั่ง (เช่น `scripts\build_release.bat`) ให้เจ้าของโปรเจคกดรันในเครื่องท้องถิ่นได้ทันที
3. ห้ามรายงานว่า "เสร็จสมบูรณ์" จนกว่าเจ้าของจะยืนยันว่า Build ผ่าน