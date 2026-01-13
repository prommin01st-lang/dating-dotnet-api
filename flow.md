ลำดับขั้นตอนการทำงานของระบบ (Application Workflows)

เอกสารนี้รวบรวม Flow สำคัญของ Dating App ตามแผนการพัฒนาที่คุณได้วางไว้ โดยใช้ Mermaid Diagram ในการอธิบาย

1. ระบบยืนยันตัวตน (Authentication Flow) - Phase 1

ขั้นตอนนี้แสดงการสมัครสมาชิกและการเข้าสู่ระบบเพื่อรับ Token สำหรับใช้งาน API อื่นๆ
```mermaid
sequenceDiagram
    participant User as ผู้ใช้งาน
    participant FE as Frontend (Next.js)
    participant BE as Backend (.NET API)
    participant DB as Database (PostgreSQL)

    User->>FE: กรอกข้อมูลสมัครสมาชิก/เข้าสู่ระบบ
    FE->>BE: POST /api/accounts/login หรือ register
    BE->>DB: ตรวจสอบข้อมูลผู้ใช้/บันทึกข้อมูล
    DB-->>BE: ส่งผลลัพธ์กลับ
    Note over BE: ตรวจสอบความถูกต้อง & สร้าง JWT Token
    BE-->>FE: ส่ง JWT Token + ข้อมูล Profile เบื้องต้น
    FE->>FE: บันทึก Token ใน Zustand/LocalStorage
    FE-->>User: แสดงหน้า Dashboard/Discovery
```

2. ระบบการปัดและการจับคู่ (Swiping & Matching Flow) - Phase 2

หัวใจหลักของแอป คือการเลือกคนที่ถูกใจและการตรวจสอบว่ามีการ Match เกิดขึ้นหรือไม่

```mermaid
flowchart TD
    Start([เริ่มหน้า Discovery]) --> GetProfiles[Frontend ขอรายชื่อโปรไฟล์ใหม่]
    GetProfiles --> API_Get[Backend ดึงข้อมูลโปรไฟล์ที่ยังไม่เคยปัด]
    API_Get --> ShowCard[แสดงการ์ดบนหน้าจอ]
    
    ShowCard --> Swipe{ผู้ใช้งานปัดเลือก}
    
    Swipe -- ปัดซ้าย (Pass) --> SavePass[บันทึกลง Swipe Table: IsLike=false]
    Swipe -- ปัดขวา (Like) --> SaveLike[บันทึกลง Swipe Table: IsLike=true]
    
    SaveLike --> CheckMatch{ตรวจสอบว่าอีกฝ่าย<br/>เคย Like เราไว้ก่อนไหม?}
    
    CheckMatch -- ไม่เคย --> EndPass([รอการปัดครั้งถัดไป])
    CheckMatch -- เคย Like เรา --> CreateMatch[สร้างข้อมูลใน Match Table]
    
    CheckMatch -- เคย Like เรา --> CreateMatch[สร้างข้อมูลใน Match Table (INSERT Matches)]
    
    CreateMatch --> Notify[แจ้งเตือน It's a Match! ทั้งสองฝ่าย (SignalR)]
    Notify --> MatchList[แสดงในแถบ New Matches (GET /api/matches)]
    MatchList --> StartChat{เริ่มคุย?}
    StartChat -- ใช่ --> CreateConvo[สร้างห้องแชท (POST /api/conversations/onetoone/{id})]
    CreateConvo --> Inbox[ย้ายไปแสดงใน Inbox (GET /api/conversations)]
    Inbox --> EndMatch([สนทนาต่อเนื่อง])
```

**หมายเหตุ: ความแตกต่างระหว่าง Matches API และ Conversations API**
- **GET /api/matches (New Matches):** แสดงรายการคนที่ Match กันแล้วทั้งหมด (รวมถึงคนที่ยังไม่เคยคุย) เปรียบเสมือนสมุดรายชื่อเพื่อน
- **GET /api/conversations (Inbox):** แสดงรายการห้องแชทที่มีการสนทนาเกิดขึ้นแล้ว โดยเรียงตามเวลาล่าสุด เปรียบเสมือนกล่องข้อความ
- **Block/Unmatch:** ผู้ใช้สามารถลบเพื่อน (Unmatch) หรือบล็อก (Block) ได้ ซึ่งจะทำให้ไม่สามารถสร้างห้องแชทหรือส่งข้อความหากันได้อีก

**Prefetching Strategy (สำหรับการปัดที่ลื่นไหล):**
- **Frontend** จะต้องทำหน้าที่ดึงข้อมูล "Card Set" ใหม่ล่วงหน้า (Prefetching) ก่อนที่ Cards ชุดปัจจุบันจะหมด
- **Logic:** เมื่อ User ปัดมาถึง **คนที่ 7 ของชุด** (เหลือ 3 คนสุดท้าย) -> Trigger API เพื่อดึงชุดถัดไปทันทีและนำมาต่อ Array เดิม
- **Empty State:** ถ้าดึงแล้วได้ List ว่างเปล่า -> แสดงหน้า "No more users nearby" พร้อมปุ่มขยายระยะทางหรือเปลี่ยนเงื่อนไข


3. ระบบการแจ้งเตือนและการจัดการฝั่ง Frontend (Frontend Notification Handling)
```mermaid
sequenceDiagram
    participant U as User
    participant FE as Frontend (SignalR Client)
    participant Hub as SignalR Hub
    
    Note over FE: 1. Connect () ตั้งแต่เข้าแอป
    FE->>Hub: HubConnection.StartAsync()
    Hub-->>FE: Connected (OnConnectedAsync)
    
    Note over FE: 2. Listen รอรับ Event
    FE->>FE: .on("ReceiveNotification", callback)
    
    Note over Hub: 3. เมื่อมี Event (เช่น Match ใหม่)
    Hub-->>FE: Send "ReceiveNotification" (NotificationDto)
    
    Note over FE: 4. Frontend Handle ตาม Type
    FE->>FE: ตรวจสอบ notification.Type
    
    alt Type == 'Match'
        FE->>U: แสดง Full Screen Modal "It's a Match!"
        FE->>FE: อัปเดต Badge ที่ Tab "Matches"
    else Type == 'Message'
        FE->>U: แสดง Toast Notification บนหัวจอ
        FE->>FE: อัปเดต Badge ที่ Tab "Chat"
    end
```

4. ระบบแชทสด (Real-time Chat Flow) - Phase 3

การสื่อสารแบบ Real-time โดยใช้ SignalR Hub ในฝั่ง Backend

```mermaid
sequenceDiagram
    participant U1 as User A (Sender)
    participant Hub as SignalR Hub (.NET)
    participant DB as Database (PostgreSQL)
    participant U2 as User B (Receiver)

    U1->>Hub: ส่งข้อความ (SendMessage)
    Note over Hub: ตรวจสอบสิทธิ์ (JWT Auth)
    Hub->>DB: บันทึกข้อความลง Messages Table
    DB-->>Hub: บันทึกสำเร็จ
    
    par แจ้งเตือนผู้ส่ง
        Hub-->>U1: รับทราบ (Message Sent Status)
    and ส่งหาผู้รับ
        Hub-->>U2: ข้อความใหม่ (ReceiveMessage Event)
    end
```

4. โครงสร้างสถาปัตยกรรม (System Architecture)

ภาพรวมการเชื่อมต่อของเครื่องมือต่างๆ (Tech Stack)
```mermaid
graph LR
    subgraph Client_Side [Frontend]
        NextJS[Next.js App]
        Zustand[Zustand State]
    end

    subgraph Server_Side [Backend .NET]
        API[ASP.NET Core Web API]
        Hub[SignalR Hub]
        Auth[Identity / JWT]
    end

    subgraph Storage [Data & Media]
        PG[(PostgreSQL)]
        Redis[(Redis Cache)]
        Cloud[Cloudinary / S3]
    end

    NextJS <--> API
    NextJS <--> Hub
    API <--> Auth
    API <--> PG
    API <--> Redis
    API <--> Cloud
```