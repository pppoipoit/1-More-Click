# Rule: Strict Testing & Separation

1. **Separation of Concerns:** ห้ามฝัง Logic สำคัญไว้ใน UI Components โดยตรง ต้องแยกออกเป็นส่วน Backend/Utils
2. **Backend Testing:** ต้องทดสอบการทำงานของ Logic ผ่าน Command Line ให้มั่นใจก่อนนำไปผูกกับ UI
3. **ห้ามรายงานเท็จ:** หากรันแอปขึ้นแต่ยังไม่ได้ทดสอบการทำงานภายใน ห้ามบอกว่าผ่านเด็ดขาด