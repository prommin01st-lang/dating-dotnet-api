# Database Schema Design

เอกสารนี้รวบรวมรายละเอียดของ Table ในฐานข้อมูล ทั้งที่มีอยู่แล้ว (Existing) และที่ต้องเพิ่มใหม่ (New) ตาม `flow.md`

## 1. Users & Identity (Existing + Modification)

### `AspNetUsers` (Extended by `ApplicationUser`)
ตารางเก็บข้อมูลผู้ใช้งานหลัก (Identity Framework)

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `Id` | string (UUID) | Primary Key | ✅ Existing |
| `UserName` | string | ชื่อผู้ใช้ (Unique) | ✅ Existing |
| `Email` | string | อีเมล (Unique) | ✅ Existing |
| `PasswordHash` | string | รหัสผ่านที่เข้ารหัสแล้ว | ✅ Existing |
| `FirstName` | string | ชื่อจริง | ✅ Existing |
| `LastName` | string | นามสกุล | ✅ Existing |
| `ProfilePictureUrl` | string | URL รูปโปรไฟล์หลัก | ✅ Existing |
| `DateOfBirth` | DateTime | วันเกิด (ใช้คำนวณอายุ) | 🆕 **New** |
| `Gender` | string/enum | เพศ (Male, Female, Other) | 🆕 **New** |
| `Introduction` | string | คำแนะนำตัว (Bio) | 🆕 **New** |
| `City` | string | เมือง/ที่อยู่ปัจจุบัน | 🆕 **New** |
| `Country` | string | ประเทศ | 🆕 **New** |
| `PhoneNumber` | string | เบอร์โทรศัพท์ | 🆕 **New** |
| `IsProfileHidden` | boolean | ซ่อนโปรไฟล์จาก Discovery | 🆕 **New** |
| `LookingFor` | string | เพศที่สนใจ (male, female, all) | 🆕 **New** |
| `MinAgePreference` | int | อายุต่ำสุดที่สนใจ | 🆕 **New** |
| `MaxAgePreference` | int | อายุสูงสุดที่สนใจ | 🆕 **New** |
| `MaxDistancePreference`| int | ระยะทางสูงสุด (KM) | 🆕 **New** |
| `Latitude` | double | ละติจูดปัจจุบัน | 🆕 **New** |
| `Longitude` | double | ลองจิจูดปัจจุบัน | 🆕 **New** |
| `LocationLastUpdated`| DateTime | เวลาอัปเดตตำแหน่งล่าสุด | 🆕 **New** |
| `Created` | DateTime | วันที่สมัคร | ✅ Existing (CreatedAt) |
| `LastActive` | DateTime | ใช้งานล่าสุด | ✅ Existing (IsActive/Etc) |

---

## 2. User Photos (New)

### `UserPhotos`
เก็บรูปภาพเพิ่มเติมของผู้ใช้ (รองรับได้หลายรูป)

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `Id` | int/UUID | Primary Key | 🆕 **New** |
| `Url` | string | URL ของรูปภาพ | 🆕 **New** |
| `IsMain` | boolean | เป็นรูปหลักหรือไม่? (Index 0 = True) | 🆕 **New** |
| `OrderIndex` | int | ลำดับการแสดงผล (0, 1, 2...) | 🆕 **New** |
| `PublicId` | string | ID จาก Cloud Storage (ถ้ามี) | 🆕 **New** |
| `UserId` | string (FK) | เจ้าของรูป (FK -> AspNetUsers) | 🆕 **New** |

---

## 3. Swipe & Match (New - Phase 2 Core)

### `Swipes`
เก็บประวัติการปัด (Like/Pass)

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `LikerId` | string (FK) | ผู้ที่ทำการปัด (Source) | 🆕 **New** |
| `LikeeId` | string (FK) | ผู้ที่ถูกปัด (Target) | 🆕 **New** |
| `IsLike` | boolean | True = Like, False = Pass | 🆕 **New** |
| `CreatedAt` | DateTime | เวลาที่ปัด | 🆕 **New** |

> **Primary Key:** Composite Key (`LikerId`, `LikeeId`) เพื่อป้องกันการปัดซ้ำ

### `Matches`
เก็บข้อมูลเมื่อเกิดการใจตรงกัน (It's a Match!)

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `Id` | int/UUID | Primary Key | 🆕 **New** |
| `User1Id` | string (FK) | คู่แมตช์คนที่ 1 | 🆕 **New** |
| `User2Id` | string (FK) | คู่แมตช์คนที่ 2 | 🆕 **New** |
| `CreatedAt` | DateTime | เวลาที่เกิด Match | 🆕 **New** |

---

## 4. Messaging (Existing)

### `Conversations`
ห้องแชท (ในบริบท Dating App 1 ห้อง = 1 Match)

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `Id` | UUID | Primary Key | ✅ Existing |
| `Type` | Enum | ประเภทห้อง (OneToOne) | ✅ Existing |
| `CreatedAt` | DateTime | เวลาสร้างห้อง | ✅ Existing |

> **Note:** เมื่อเกิด Match ใหม่ในตาราง `Matches`, ระบบควรสร้าง `Conversation` ให้อัตโนมัติทันที หรือสร้างเมื่อเริ่มทักครั้งแรก

### `Messages`
เก็บข้อความสนทนา

| Column Name | Type | Description | Status |
| :--- | :--- | :--- | :--- |
| `Id` | UUID | Primary Key | ✅ Existing |
| `SenderId` | string (FK) | ผู้ส่ง | ✅ Existing |
| `RecipientId` | string (FK) | ผู้รับ (Optional ถ้า Group) | ⚠️ Adjust |
| `ConversationId`| UUID (FK)| ห้องแชท | ✅ Existing |
| `Content` | string | ข้อความ | ✅ Existing |
| `DateRead` | DateTime? | อ่านเมื่อไหร่ | 🆕 **Recommended** |
| `MessageSent` | DateTime | ส่งเมื่อไหร่ | ✅ Existing (Timestamp) |

---

## Summary of Changes Required (สรุปสิ่งที่ต้องทำ)

1.  **Modify `ApplicationUser`**: เพิ่ม `DateOfBirth`, `Gender`, `Introduction`, `City`, `Country`.
2.  **Create `UserPhoto` Entity**: สร้าง Class ใหม่และ DbSet.
3.  **Create `Swipe` Entity**: สร้าง Class ใหม่และ DbSet (+ Config Composite Key).
4.  **Create `Match` Entity**: สร้าง Class ใหม่และ DbSet.
5.  **Relation Config**: ตั้งค่า Relation ใน `ApplicationDbContext` (User -> UserPhotos, User -> Swipes).
