# **Windows Update Category** 

## ✅ MD ฉบับแก้แล้ว (ก๊อปแทนที่ของเก่าได้เลย)



| รายการ                       | Type             | Target                                    | Toggle OFF   | Toggle ON      |
| ---------------------------- | ---------------- | ----------------------------------------- | ------------ | -------------- |
| Update Service (wuauserv)    | Service **+ACL** | `Services\wuauserv\Start`                 | 4 (disabled) | **3 (Manual)** |
| OS Update (NoAutoUpdate)     | Reg HKLM         | `Policies\...\WindowsUpdate\AU`           | 1            | 0 / ลบค่า       |
| Medic Service (WaaSMedicSvc) | Service **+ACL** | `Services\WaaSMedicSvc\Start`             | 4            | **3 (Manual)** |
| Store Update (AutoDownload)  | Reg HKLM         | `Policies\...\WindowsStore`               | 2            | ลบค่า / 4       |
| Orchestrator (UsoSvc)        | Service **+ACL** | `Services\UsoSvc\Start`                   | 4            | **2 (Auto)**   |
| Latest Updates (IsCont)      | Reg HKLM         | **`Microsoft\WindowsUpdate\UX\Settings`** | 0            | 1              |
| Driver Update (ExclDrv)      | Reg HKLM         | `Policies\...\WindowsUpdate`              | 1            | 0 / ลบค่า       |
| MS Products (AllowMU)        | Reg HKLM         | **`Microsoft\WindowsUpdate\UX\Settings`** | 0            | 1              |

**หมายเหตุท้ายตาราง (เพิ่มลง MD ด้วย):**

- 3 services อาจโดน ACL ล็อกบน Win11 → ต้องเขียนผ่าน registry โดย take ownership key ก่อน, ห้ามใช้ `sc config`
- ค่าโรงงานของ IsCont / AllowMU = **ไม่มีค่าอยู่ (absent)** → OriDef = ลบค่า, ไม่ใช่เขียนตัวเลข
- การเปลี่ยนค่า service มีผลเต็มที่ต้อง **reboot** (แอปไม่ start/stop service สด กันเครื่องพัง)

## 📊 ตาราง profile ฉบับแก้ (ค่าในวงเล็บ = ความหมาย)



| Profile   | wuauserv | Medic | UsoSvc | NoAutoUpd | AutoDL | IsCont | ExclDrv | AllowMU |
| --------- | -------- | ----- | ------ | --------- | ------ | ------ | ------- | ------- |
| DeadEnd   | 0        | 0     | 0      | –         | –      | –      | –       | –       |
| Store     | 1        | 0     | 1      | 1         | 4      | 0      | **1**   | 0       |
| Store+Drv | 1        | 0     | 1      | 1         | 4      | 0      | **0**   | 0       |
| Store+OS  | 1        | 0     | 1      | **0**     | 4      | 0      | 1       | 0       |
| Paradise7 | 1        | 1     | 1      | 0         | 4      | 1      | 0       | 1       |

ที่แก้: ของเดิมคอลัมน์ ExclDrv ของ Store กับ Store+Drv **สลับกัน** (Exclude=1 แปลว่า "ตัด" driver ออกจาก WU ดังนั้น Store เพียว ๆ ต้อง = 1) และ Store+OS เดิม NoAutoUpdate=1 ซึ่งขัดกับชื่อ → เป็น 0 ส่วน `–` = ไม่แตะ (สำคัญ: profile ต้อง queue เฉพาะรายการที่ระบุ)

## 🔬 ตาราง atomic ฉบับ verify แล้ว (8 สวิตช์)



| #    | สวิตช์               | Target จริง                                | OFF  | ON (=ค่า MS)    | เกราะ/หมายเหตุ                       |
| ---- | ------------------ | ----------------------------------------- | ---- | -------------- | ----------------------------------- |
| 1    | wuauserv           | `Services\wuauserv\Start`                 | 4    | **3** (Manual) | Win11 อาจล็อก ACL                    |
| 2    | หมอ (WaaSMedicSvc) | `Services\WaaSMedicSvc\Start`             | 4    | **3**          | ACL โหดสุด ต้อง take ownership        |
| 3    | UsoSvc             | `Services\UsoSvc\Start`                   | 4    | **2** (Auto)   | Win11 ล็อก ACL                       |
| 4    | NoAutoUpdate       | `Policies\...\WindowsUpdate\AU`           | 1    | 0/ลบ           | ✔                                   |
| 5    | IsContOptIn        | **`Microsoft\WindowsUpdate\UX\Settings`** | 0    | 1              | ⚠️ MD ผิด path — ให้ verify บนเครื่องจริง |
| 6    | AutoDownload       | `Policies\Microsoft\WindowsStore`         | 2    | ลบ/4           | ✔                                   |
| 7    | ExclDrv            | `Policies\...\WindowsUpdate`              | 1    | 0/ลบ           | ✔                                   |
| 8    | AllowMU            | **`Microsoft\WindowsUpdate\UX\Settings`** | 0    | 1              | ⚠️ MD ผิด path — ให้ verify บนเครื่องจริง |

## 🎛️ ชั้น Macro (Auto Mode) — ฉบับ "บวกกันได้ ไม่เหยียบกัน"

กฎทองตามที่คุณสั่ง: **แต่ละ macro แตะของของตัวเองเท่านั้น** + engine ใช้สูตรร่วมกัน:

```
engine_on = (OS หรือ Driver เปิด) และ ไม่ DeadEnd
```

| Macro               | แตะอะไร                               | ON                                      | OFF              |
| ------------------- | ------------------------------------- | --------------------------------------- | ---------------- |
| **Microsoft Store** | AutoDownload                          | ลบ/4                                    | 2                |
| **Driver Update**   | ExclDrv (+engine)                     | 0/ลบ                                    | 1                |
| **OS Update**       | NoAutoUpdate+IsCont+AllowMU (+engine) | 0/1/1                                   | 1/0/0            |
| **DeadEnd**         | **ทั้ง 8 ตัว** (master override)         | ปิดหมดทุกอย่าง                             | ปล่อยตาม macro อื่น |
| **Paradise7**       | *ปุ่ม* ไม่ใช่ toggle                      | ตั้ง 3 macro แรก ON ทั้งหมด (= ค่า MS ทุกช่อง) | —                |

ค่า engine ที่คำนวณ: `wuauserv = engine?3:4`, `UsoSvc = engine?2:4`, `หมอ = engine?3:4`



