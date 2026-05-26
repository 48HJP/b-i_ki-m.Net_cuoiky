# LUXE Hair Salon – Hệ thống đặt lịch salon trực tuyến

## 1. Giới thiệu

**LUXE Hair Salon** là hệ thống đặt lịch làm tóc trực tuyến, xây dựng theo kiến trúc **tách lớp API + MVC**, phục vụ ba nhóm người dùng: **Khách hàng**, **Stylist (Nhân viên)** và **Quản trị viên**.

| Thành phần | Công nghệ |
|------------|-----------|
| Backend API | ASP.NET Core 8.0 Web API |
| Frontend | ASP.NET Core 8.0 MVC (Razor) |
| Cơ sở dữ liệu | SQL Server + Entity Framework Core 8 |
| Xác thực | JWT Bearer + Refresh Token (lưu Session phía MVC) |
| Giao diện | CSS tùy chỉnh (`salon.css`, `landing.css`), responsive |

---

## 2. Cấu trúc dự án

```
HairSalonVN/
├── HairSalonVN.API/              # REST API – nghiệp vụ & bảo mật
│   ├── Controllers/              # Auth, Appointments, Services, Staff, Reviews, Payments
│   ├── Services/                 # AuthService, AppointmentService, ServiceService, StaffService
│   └── Services/DTOs/            # DTO request/response
├── HairSalonVN.Web/              # Ứng dụng MVC – giao diện người dùng
│   ├── Controllers/              # Home, Account, Booking, Admin, Staff
│   ├── Models/                   # ViewModel cho từng màn hình
│   ├── Services/                 # ApiService gọi HTTP tới API
│   ├── Views/                    # Razor views
│   └── wwwroot/css/              # salon.css, landing.css
└── HairSalonVN.Database/         # EF Core
    ├── Entities/                 # 9 entity
    ├── Configurations/           # Fluent API mapping
    ├── Migrations/
    └── Seeders/                  # Dữ liệu mẫu (admin, staff, dịch vụ, khách)
```

---

## 3. Tổng hợp chức năng đã triển khai

### 3.1. Khách hàng (Customer)

| Chức năng | Mô tả |
|-----------|--------|
| Trang chủ | Landing page: giới thiệu, quy trình 3 bước, dịch vụ nổi bật, đánh giá, CTA đặt lịch |
| Đăng ký / Đăng nhập | Tạo tài khoản, JWT lưu Session |
| Đặt lịch (3 bước) | Chọn dịch vụ → Chọn stylist & khung giờ (AJAX) → Xác nhận |
| Guest booking | Khách chưa đăng nhập vẫn đặt lịch (họ tên, SĐT, email) |
| Lịch của tôi | Xem, lọc theo trạng thái; hủy lịch |
| Đánh giá | Gửi review sau khi lịch **Hoàn thành** |

### 3.2. Stylist (Staff)

| Chức năng | Mô tả |
|-----------|--------|
| Dashboard ca làm | Lịch hôm nay, thống kê pending/confirmed/completed |
| Cập nhật trạng thái | Xác nhận / Hoàn thành lịch được gán |

### 3.3. Quản trị (Admin)

| Chức năng | Mô tả |
|-----------|--------|
| Dashboard | Thống kê lịch hẹn, doanh thu, lịch chờ xử lý |
| Quản lý lịch hẹn | Xem toàn bộ, đổi trạng thái (Pending → Confirmed → Completed / Cancelled) |
| Quản lý dịch vụ | CRUD dịch vụ (tên, giá, thời lượng, ảnh) |
| Quản lý nhân viên | Xem danh sách stylist, chuyên môn |

### 3.4. API & hạ tầng

- Chuẩn hóa response `ApiResponse<T>` (Success, Message, Data, Errors)
- Phân quyền theo role: `Admin`, `Staff`, `Customer`
- Endpoint khách: `POST /api/appointments/guest`
- Khung giờ trống: `GET /api/appointments/available-slots`
- Seed database: tài khoản demo, 6 dịch vụ, 3 stylist, lịch mẫu

### 3.5. Giao diện & UX (đã cập nhật)

- **Landing page** làm lại: typography Poppins, câu chữ thường (không chữ HOA/letter-spacing mỹ), layout 2 cột hero + ảnh, nền sáng dễ đọc
- **salon.css**: theme thống nhất (navy + gold), navbar cố định, form, card, bảng, badge trạng thái
- Trang đặt lịch, xác nhận, thành công, lịch của tôi: layout card, step bar, slot picker
- Admin / Staff: dashboard riêng (sidebar / header)
- Responsive: menu hamburger mobile, grid co giãn

---

## 4. Phân tích Actors và Use Case (theo mã nguồn)

Phân tích dựa trên `Controllers` MVC (`Home`, `Account`, `Booking`, `Admin`, `Staff`) và API (`Auth`, `Appointments`, `Services`, `Staff`, `Reviews`). **Payments** chưa triển khai nghiệp vụ → không đưa vào use case.

### 4.1. Actors — **4 tác nhân**

| Mã | Actor | Mô tả |
|----|--------|--------|
| A1 | **Khách vãng lai** | Chưa có tài khoản; xem trang chủ, đặt lịch qua `POST /api/appointments/guest` |
| A2 | **Khách hàng** | `Role = Customer`; đăng ký/đăng nhập, đặt lịch, xem/hủy lịch, đánh giá |
| A3 | **Stylist** | `Role = Staff`; xem ca hôm nay, cập nhật trạng thái lịch được gán |
| A4 | **Quản trị viên** | `Role = Admin`; dashboard, quản lý lịch, CRUD dịch vụ, xem nhân viên |

### 4.2. Danh sách Use Case — **17 use case**

| Mã | Use case | Actor | Thành phần triển khai |
|----|----------|-------|----------------------|
| UC01 | Xem trang chủ | A1, A2 | `Home/Index` — dịch vụ nổi bật, đánh giá |
| UC02 | Đăng ký tài khoản | A1 | `Account/Register` → `POST /api/auth/register` |
| UC03 | Đăng nhập | A2, A3, A4 | `Account/Login` → `POST /api/auth/login` |
| UC04 | Đăng xuất | A2, A3, A4 | `Account/Logout` → `POST /api/auth/logout` |
| UC05 | Đặt lịch (khách vãng lai) | A1 | `Booking/*` → `POST /api/appointments/guest` |
| UC06 | Đặt lịch (khách hàng) | A2 | `Booking/*` → `POST /api/appointments` |
| UC07 | Xem lịch hẹn của tôi | A2 | `Booking/MyBookings` → `GET /api/appointments/my` |
| UC08 | Hủy lịch hẹn | A2 | `Booking/Cancel` → `PUT .../status` = Cancelled |
| UC09 | Đánh giá dịch vụ | A2 | `Booking/CreateReview` → `POST /api/reviews` (lịch **Completed**) |
| UC10 | Xem ca làm việc | A3 | `Staff/Index` → `GET /api/appointments/today`, `/my` |
| UC11 | Cập nhật trạng thái lịch (stylist) | A3 | `Staff/UpdateStatus` → `PUT .../status` |
| UC12 | Xem dashboard quản trị | A4 | `Admin/Index` — thống kê, lịch gần đây |
| UC13 | Quản lý lịch hẹn | A4 | `Admin/Appointments`, `UpdateAppointmentStatus` |
| UC14 | Thêm dịch vụ | A4 | `Admin/AddService` → `POST /api/services` |
| UC15 | Cập nhật dịch vụ | A4 | `Admin/UpdateService` → `PUT /api/services/{id}` |
| UC16 | Xóa dịch vụ | A4 | `Admin/DeleteService` → `DELETE /api/services/{id}` |
| UC17 | Xem danh sách nhân viên | A4 | `Admin/Staff` → `GET /api/staff` |

**Quan hệ include (bước chung đặt lịch):** UC05 và UC06 đều gồm: *Chọn dịch vụ* → *Chọn stylist & khung giờ* → *Xác nhận*. Khác nhau ở bước cuối: UC05 nhập thông tin khách; UC06 dùng JWT Session.

**Chuyển trạng thái lịch** (`AppointmentStatus`): `Pending` → `Confirmed` → `Completed` | `Cancelled` (theo `CanTransition` trong code).

---

## 5. Sơ đồ Use Case

```mermaid
flowchart TB
    subgraph Actors["4 Actors"]
        A1((Khách vãng lai))
        A2((Khách hàng))
        A3((Stylist))
        A4((Quản trị viên))
    end

    subgraph SYS["Hệ thống LUXE Hair Salon — 17 UC"]
        UC01[UC01 Xem trang chủ]
        UC02[UC02 Đăng ký]
        UC03[UC03 Đăng nhập]
        UC04[UC04 Đăng xuất]
        UC05[UC05 Đặt lịch khách vãng lai]
        UC06[UC06 Đặt lịch khách hàng]
        UC07[UC07 Xem lịch của tôi]
        UC08[UC08 Hủy lịch]
        UC09[UC09 Đánh giá dịch vụ]
        UC10[UC10 Xem ca làm việc]
        UC11[UC11 Cập nhật TT lịch Stylist]
        UC12[UC12 Dashboard Admin]
        UC13[UC13 Quản lý lịch hẹn]
        UC14[UC14 Thêm dịch vụ]
        UC15[UC15 Cập nhật dịch vụ]
        UC16[UC16 Xóa dịch vụ]
        UC17[UC17 Xem nhân viên]
    end

    A1 --> UC01
    A1 --> UC02
    A1 --> UC05
    A2 --> UC01
    A2 --> UC03
    A2 --> UC04
    A2 --> UC06
    A2 --> UC07
    A2 --> UC08
    A2 --> UC09
    A3 --> UC03
    A3 --> UC04
    A3 --> UC10
    A3 --> UC11
    A4 --> UC03
    A4 --> UC04
    A4 --> UC12
    A4 --> UC13
    A4 --> UC14
    A4 --> UC15
    A4 --> UC16
    A4 --> UC17
```

---

## 6. Sơ đồ Activity (17 sơ đồ — mỗi use case một sơ đồ)

### UC01 — Xem trang chủ

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Truy cập /]
    A --> B[Gọi API dịch vụ + đánh giá]
    B --> C[Hiển thị landing: hero, bước, dịch vụ, review]
    C --> E([Kết thúc])
```

### UC02 — Đăng ký tài khoản

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[GET /Account/Register]
    A --> B[Nhập họ tên, email, SĐT, mật khẩu]
    B --> C{Hợp lệ?}
    C -->|Không| B
    C -->|Có| D[POST /api/auth/register]
    D --> E{Thành công?}
    E -->|Không| B
    E -->|Có| F[Lưu Session, Role=Customer]
    F --> G[Redirect trang chủ]
    G --> H([Kết thúc])
```

### UC03 — Đăng nhập

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[GET /Account/Login]
    A --> B[Nhập email, mật khẩu]
    B --> C{Hợp lệ?}
    C -->|Không| B
    C -->|Có| D[POST /api/auth/login]
    D --> E{Đúng tài khoản?}
    E -->|Không| B
    E -->|Có| F[Lưu Session: token, role, tên]
    F --> G{Role?}
    G -->|Admin| H[/Admin]
    G -->|Staff| I[/Staff]
    G -->|Customer| J[Trang chủ hoặc returnUrl]
    H --> K([Kết thúc])
    I --> K
    J --> K
```

### UC04 — Đăng xuất

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[POST /Account/Logout]
    A --> B[POST /api/auth/logout refresh token]
    B --> C[Xóa Session]
    C --> D[Redirect Login]
    D --> E([Kết thúc])
```

### UC05 — Đặt lịch (khách vãng lai)

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[GET /Booking — chọn dịch vụ]
    A --> B[GET /Booking/SelectSlot]
    B --> C[Chọn stylist, ngày, giờ]
    C --> D[AJAX GetSlots → available-slots]
    D --> E{Giờ trống?}
    E -->|Không| C
    E -->|Có| F[GET /Booking/Confirm]
    F --> G[Nhập họ tên, SĐT, email, ghi chú]
    G --> H{Validate?}
    H -->|Không| G
    H -->|Có| I[POST /api/appointments/guest]
    I --> J{OK?}
    J -->|Không| G
    J -->|Có| K[Trang Success + BookingCode]
    K --> L([Kết thúc])
```

### UC06 — Đặt lịch (khách hàng)

```mermaid
flowchart TD
    S([Bắt đầu]) --> A{Đã đăng nhập?}
    A -->|Không| Z[Redirect Login]
    A -->|Có| B[GET /Booking — chọn dịch vụ]
    B --> C[SelectSlot + GetSlots]
    C --> D[GET /Booking/Confirm]
    D --> E[Nhập ghi chú — dùng tài khoản]
    E --> F{Validate?}
    F -->|Không| E
    F -->|Có| G[POST /api/appointments + JWT]
    G --> H{OK?}
    H -->|Không| E
    H -->|Có| I[Success + BookingCode]
    I --> J([Kết thúc])
    Z --> J
```

### UC07 — Xem lịch hẹn của tôi

```mermaid
flowchart TD
    S([Bắt đầu]) --> A{Session token?}
    A -->|Không| B[Redirect Login]
    A -->|Có| C[GET /Booking/MyBookings]
    C --> D[GET /api/appointments/my]
    D --> E[Hiển thị danh sách + thống kê trạng thái]
    E --> F([Kết thúc])
    B --> F
```

### UC08 — Hủy lịch hẹn

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Từ MyBookings chọn Hủy]
    A --> B{Trạng thái Pending/Confirmed?}
    B -->|Không| C[Không cho hủy]
    B -->|Có| D[POST Cancel → status Cancelled]
    D --> E{API OK?}
    E -->|Có| F[Thông báo thành công]
    E -->|Không| G[Thông báo lỗi]
    F --> H([Kết thúc])
    C --> H
    G --> H
```

### UC09 — Đánh giá dịch vụ

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Lịch có status Completed?]
    A -->|Không| B[Từ chối — chưa hoàn thành]
    A -->|Có| C{Đã đánh giá?}
    C -->|Có| D[Từ chối — đã review]
    C -->|Không| E[Chọn 1–5 sao + nhận xét]
    E --> F[POST /api/reviews]
    F --> G{OK?}
    G -->|Có| H[Cảm ơn — cập nhật UI]
    G -->|Không| E
    B --> I([Kết thúc])
    D --> I
    H --> I
```

### UC10 — Xem ca làm việc (Stylist)

```mermaid
flowchart TD
    S([Bắt đầu]) --> A{Role Staff?}
    A -->|Không| B[Redirect Login]
    A -->|Có| C[GET /Staff]
    C --> D[API today + my appointments]
    D --> E[Dashboard: hôm nay, sắp tới, thống kê]
    E --> F([Kết thúc])
    B --> F
```

### UC11 — Cập nhật trạng thái lịch (Stylist)

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Chọn lịch trên dashboard]
    A --> B[Chọn trạng thái mới]
    B --> C{CanTransition hợp lệ?}
    C -->|Không| D[Báo lỗi]
    C -->|Có| E[PUT /api/appointments/id/status]
    E --> F[Refresh dashboard]
    F --> G([Kết thúc])
    D --> G
```

### UC12 — Xem dashboard quản trị

```mermaid
flowchart TD
    S([Bắt đầu]) --> A{Role Admin?}
    A -->|Không| B[Redirect Login]
    A -->|Có| C[GET /Admin]
    C --> D[GET all appointments]
    D --> E[Tính: hôm nay, pending, completed, doanh thu]
    E --> F[Hiển thị dashboard]
    F --> G([Kết thúc])
    B --> G
```

### UC13 — Quản lý lịch hẹn (Admin)

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[GET /Admin/Appointments]
    A --> B[Xem toàn bộ lịch + lọc]
    B --> C{Thao tác?}
    C -->|Xác nhận| D[status = Confirmed]
    C -->|Hoàn thành| E[status = Completed]
    C -->|Hủy| F[status = Cancelled]
    D --> G[Cập nhật danh sách]
    E --> G
    F --> G
    G --> H([Kết thúc])
```

### UC14 — Thêm dịch vụ

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Form thêm trên /Admin/Services]
    A --> B[Nhập tên, giá, thời lượng, ảnh]
    B --> C[POST AddService]
    C --> D[POST /api/services]
    D --> E{OK?}
    E -->|Có| F[TempData success]
    E -->|Không| G[TempData error]
    F --> H([Kết thúc])
    G --> H
```

### UC15 — Cập nhật dịch vụ

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Sửa dịch vụ trên /Admin/Services]
    A --> B[POST UpdateService]
    B --> C[PUT /api/services/id]
    C --> D{OK?}
    D --> E[Thông báo kết quả]
    E --> F([Kết thúc])
```

### UC16 — Xóa dịch vụ

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[Xác nhận xóa]
    A --> B[POST DeleteService]
    B --> C[DELETE /api/services/id]
    C --> D[Thông báo + reload danh sách]
    D --> E([Kết thúc])
```

### UC17 — Xem danh sách nhân viên

```mermaid
flowchart TD
    S([Bắt đầu]) --> A[GET /Admin/Staff]
    A --> B[GET /api/staff]
    B --> C[Hiển thị tên, chuyên môn, bio]
    C --> D([Kết thúc])
```

---

## 7. Sơ đồ Class (đơn giản — lớp miền)

```mermaid
classDiagram
    class User {
        +Id, FullName, Email
        +Role, Phone
    }
    class Staff {
        +Specialty, Bio
    }
    class Service {
        +Name, Price
        +DurationMinutes
    }
    class Appointment {
        +AppointmentDate
        +Status, BookingCode
        +IsGuestBooking
    }
    class Review {
        +Rating, Comment
    }
    class WorkingHour {
        +Day, StartTime, EndTime
    }

    User "1" -- "0..1" Staff : có hồ sơ
    User "1" -- "*" Appointment : khách đặt
    Staff "1" -- "*" Appointment : phục vụ
    Service "1" -- "*" Appointment
    Staff "*" -- "*" Service : StaffService
    Staff "1" -- "*" WorkingHour
    Appointment "1" -- "0..1" Review
    Appointment "1" -- "0..1" Payment
```

---

## 8. Sơ đồ Sequence — Luồng khách hàng / khách vãng lai

### 8.1. Đăng ký (A1 → A2)

```mermaid
sequenceDiagram
    actor KV as Khách vãng lai
    participant Web as HairSalonVN.Web
    participant API as HairSalonVN.API
    participant DB as SQL Server

    KV->>Web: POST /Account/Register
    Web->>API: POST /api/auth/register
    API->>DB: INSERT User (Role=Customer)
    DB-->>API: OK
    API-->>Web: JWT + RefreshToken
    Web->>Web: Lưu Session
    Web-->>KV: Redirect / (đã là khách hàng)
```

### 8.2. Đăng nhập (Khách hàng)

```mermaid
sequenceDiagram
    actor KH as Khách hàng
    participant Web as HairSalonVN.Web
    participant API as HairSalonVN.API
    participant DB as SQL Server

    KH->>Web: POST /Account/Login
    Web->>API: POST /api/auth/login
    API->>DB: SELECT User + verify hash
    DB-->>API: User
    API-->>Web: tokens + Role
    Web->>Web: Session(AccessToken, UserRole)
    Web-->>KH: Redirect /
```

### 8.3. Đặt lịch — Khách hàng đã đăng nhập (UC06)

```mermaid
sequenceDiagram
    actor KH as Khách hàng
    participant Web as BookingController
    participant API as HairSalonVN.API
    participant DB as SQL Server

    KH->>Web: GET /Booking (chọn dịch vụ)
    Web->>API: GET /api/services
    API-->>Web: Danh sách dịch vụ

    KH->>Web: GET /Booking/SelectSlot
    Web->>API: GET /api/staff?serviceId
    API-->>Web: Stylist

    KH->>Web: AJAX /Booking/GetSlots
    Web->>API: GET /api/appointments/available-slots
    API->>DB: WorkingHours + Appointments
    DB-->>API: slots
    API-->>Web: JSON success/data

    KH->>Web: GET /Booking/Confirm
    KH->>Web: POST /Booking/Confirm
    Web->>API: POST /api/appointments (Bearer)
    API->>DB: INSERT Appointment, BookingCode
    DB-->>API: OK
    API-->>Web: Success
    Web-->>KH: /Booking/Success?code=...
```

### 8.4. Đặt lịch — Khách vãng lai (UC05)

```mermaid
sequenceDiagram
    actor KV as Khách vãng lai
    participant Web as BookingController
    participant API as HairSalonVN.API
    participant DB as SQL Server

    Note over KV,Web: Bước 1–2 giống UC06 (không cần token)

    KV->>Web: GET /Booking/Confirm
    KV->>Web: POST Confirm (GuestName, Phone, ...)
    Web->>API: POST /api/appointments/guest
    Note over API: IsGuest=true
    API->>DB: INSERT (IsGuestBooking=true)
    DB-->>API: BookingCode
    API-->>Web: Success
    Web-->>KV: Trang Success
```

### 8.5. Xem và hủy lịch (UC07 + UC08)

```mermaid
sequenceDiagram
    actor KH as Khách hàng
    participant Web as BookingController
    participant API as HairSalonVN.API
    participant DB as SQL Server

    KH->>Web: GET /Booking/MyBookings
    Web->>API: GET /api/appointments/my (Bearer)
    API->>DB: SELECT theo CustomerId
    DB-->>API: Danh sách
    API-->>Web: appointments
    Web-->>KH: Hiển thị + filter

    KH->>Web: POST /Booking/Cancel?id
    Web->>API: PUT /api/appointments/id/status
    Note over API: Status=Cancelled
    API->>DB: UPDATE Appointment
    API-->>Web: OK
    Web-->>KH: Redirect MyBookings
```

### 8.6. Đánh giá dịch vụ (UC09)

```mermaid
sequenceDiagram
    actor KH as Khách hàng
    participant Web as BookingController
    participant API as ReviewsController
    participant DB as SQL Server

    KH->>Web: POST CreateReview (JSON)
    Web->>API: POST /api/reviews (Bearer)
    API->>DB: SELECT Appointment
    alt Status != Completed
        API-->>Web: 400 Chưa hoàn thành
    else Đã có review
        API-->>Web: 400 Đã đánh giá
    else Hợp lệ
        API->>DB: INSERT Review
        API-->>Web: 200 OK
    end
    Web-->>KH: JSON success/error
```

---

## 9. Luồng kiến trúc tổng thể

```mermaid
flowchart TB
    Browser[Trình duyệt]
    Web[HairSalonVN.Web MVC]
    API[HairSalonVN.API]
    DB[(SQL Server)]

    Browser --> Web
    Web -->|HttpClient + JWT Session| API
    API --> DB
```

---

## 10. Cơ sở dữ liệu – Bảng chính

| Bảng | Mô tả |
|------|--------|
| Users | Tài khoản (Customer / Staff / Admin) |
| Staffs | Hồ sơ stylist, liên kết User |
| Services | Dịch vụ salon |
| StaffServices | Stylist ↔ Dịch vụ (n-n) |
| WorkingHours | Giờ làm việc theo ngày |
| Appointments | Lịch hẹn + guest fields |
| Payments | Thanh toán gắn lịch |
| Reviews | Đánh giá 1–5 sao |
| RefreshTokens | Làm mới JWT |

**Trạng thái lịch hẹn:** `Pending` → `Confirmed` → `Completed` hoặc `Cancelled`

---

## 11. API Endpoints chính

| Method | Endpoint | Mô tả |
|--------|----------|--------|
| POST | `/api/auth/register` | Đăng ký |
| POST | `/api/auth/login` | Đăng nhập |
| POST | `/api/auth/refresh` | Làm mới token |
| GET | `/api/auth/me` | Thông tin user hiện tại |
| GET | `/api/services` | Danh sách dịch vụ |
| GET | `/api/staff?serviceId=` | Stylist theo dịch vụ |
| GET | `/api/appointments/available-slots` | Khung giờ trống |
| POST | `/api/appointments` | Tạo lịch (đã đăng nhập) |
| POST | `/api/appointments/guest` | Tạo lịch khách vãng lai |
| GET | `/api/appointments/my` | Lịch của user |
| PUT | `/api/appointments/{id}/status` | Cập nhật trạng thái |
| POST | `/api/reviews` | Gửi đánh giá |

---

## 12. Tài khoản demo

### Admin
| Email | Mật khẩu |
|-------|-----------|
| `admin@luxehair.vn` | `Admin@123` |

### Stylist
| Email | Mật khẩu | Chuyên môn |
|-------|-----------|------------|
| `tai.nguyen@luxehair.vn` | `Staff@123` | Cắt & Nhuộm |
| `nam.tran@luxehair.vn` | `Staff@123` | Uốn & Duỗi |
| `huong.le@luxehair.vn` | `Staff@123` | Nhuộm & Tạo mẫu |

### Khách hàng
| Email | Mật khẩu |
|-------|-----------|
| `mai.pham@gmail.com` | `Customer@123` |
| `hung.le@yahoo.com` | `Customer@123` |
| `chau.tran@outlook.com` | `Customer@123` |

---

## 13. Dịch vụ mẫu (Seeder)

| Dịch vụ | Giá | Thời gian |
|---------|-----|-----------|
| Cắt tóc nam | 120.000đ | 45 phút |
| Cắt tóc nữ | 150.000đ | 60 phút |
| Uốn tóc xoăn | 450.000đ | 180 phút |
| Nhuộm tóc | 350.000đ | 120 phút |
| Gội đầu massage | 80.000đ | 30 phút |
| Duỗi tóc | 500.000đ | 180 phút |

---

## 14. Chạy ứng dụng

```bash
# Terminal 1 – API
cd HairSalonVN.API
dotnet run
# https://localhost:7098

# Terminal 2 – Web
cd HairSalonVN.Web
dotnet run
# https://localhost:7162
```

**Cấu hình:** `HairSalonVN.API/appsettings.json` (ConnectionStrings), `HairSalonVN.Web/appsettings.json` (`ApiSettings:BaseUrl`).

Migration (lần đầu):
```bash
cd HairSalonVN.API
dotnet ef database update --project ../HairSalonVN.Database
```

---

## 15. Các màn hình MVC

| Route | View | Vai trò |
|-------|------|---------|
| `/` | Home/Index | Công khai – landing |
| `/Account/Login`, `/Register` | Account | Công khai |
| `/Booking` | Booking/Index | Chọn dịch vụ |
| `/Booking/SelectSlot` | SelectSlot | Stylist + giờ |
| `/Booking/Confirm` | Confirm | Xác nhận |
| `/Booking/Success` | Success | Mã đặt lịch |
| `/Booking/MyBookings` | MyBookings | Khách đăng nhập |
| `/Admin/*` | Admin | Quản trị |
| `/Staff` | Staff/Index | Stylist |

---

## 16. Giấy phép

Dự án phục vụ mục đích **học tập** môn Lập trình ADO.NET / ASP.NET Core.

---

## 17. Hướng dẫn Demo

### Yêu cầu
- .NET 8 SDK
- SQL Server (LocalDB hoặc SQL Server Express)
- 2 terminal/command prompt

### Bước 1: Chạy API
```bash
cd HairSalonVN.API
dotnet run
```
API sẽ chạy tại `https://localhost:7098`

Swagger UI: `https://localhost:7098/swagger`

### Bước 2: Chạy Web
```bash
cd HairSalonVN.Web
dotnet run
```
Web sẽ chạy tại `https://localhost:7123`

### Bước 3: Truy cập trên trình duyệt
1. Mở trình duyệt → `https://localhost:7123`
2. Trang chủ hiện lên → click **Đặt lịch ngay**

### Bước 4: Đăng nhập tài khoản demo

| Vai trò | Email | Mật khẩu |
|---|---|---|
| **Admin** | admin@luxehair.vn | Admin@123 |
| **Stylist** | tai.nguyen@luxehair.vn | Staff@123 |
| **Khách hàng** | mai.pham@gmail.com | Customer@123 |

> Đăng nhập tại trang `/Account/Login`

### Bước 5: Các flow chính

#### Flow đặt lịch (khách chưa đăng nhập)
1. Vào trang chủ → **Đặt lịch ngay**
2. **Bước 1**: Chọn dịch vụ (VD: Cắt Tóc Nam — 120.000đ)
3. **Bước 2**: Chọn ngày trên lịch → Stylist tự động tải từ API
   - Click chọn stylist (VD: Nguyễn Minh Tài)
   - Khung giờ trống tự động hiện
   - Click chọn giờ → Thanh tómt hiện dưới cùng
   - Click **Xác nhận đặt lịch**
4. **Bước 3**: Điền thông tin (họ tên, SĐT) → Submit
5. Mã đặt lịch hiện lên (VD: HS260525XXXXXX) → Lưu lại

#### Flow đặt lịch (khách đã đăng nhập)
1. Đăng nhập với tài khoản khách hàng
2. Vào **Đặt lịch** → Chọn dịch vụ → Stylist → Giờ → Xác nhận
3. Lịch hẹn tự động ghi nhận thông tin khách từ tài khoản

#### Flow Admin quản lý
1. Đăng nhập `admin@luxehair.vn` / `Admin@123`
2. Vào **Admin Dashboard**:
   - **Dashboard**: Tổng quan — số lịch hẹn, doanh thu tháng
   - **Lịch hẹn**: Duyệt lịch (Chờ → Xác nhận → Hoàn thành)
   - **Dịch vụ**: Thêm/sửa/xóa dịch vụ
   - **Stylist**: Phân công giờ làm việc
   - **Thanh toán**: Xem mã QR MoMo — quét thanh toán
   - **Báo cáo**: Doanh thu, dịch vụ top, nhân viên xuất sắc

#### Flow Stylist
1. Đăng nhập `tai.nguyen@luxehair.vn` / `Staff@123`
2. Dashboard hiện lịch hẹn hôm nay
3. Cập nhật trạng thái: Chờ → Xác nhận → Hoàn thành

#### Flow đánh giá
1. Đăng nhập khách hàng → **Lịch của tôi**
2. Tìm lịch có trạng thái **Hoàn thành** + chưa đánh giá
3. Click **Đánh giá** → Chọn sao (1-5) + nhận xét → Gửi

### Bước 6: Test API trực tiếp (Swagger)
1. Mở `https://localhost:7098/swagger`
2. Endpoint công khai (không cần token):
   - `GET /api/services` — Danh sách dịch vụ
   - `GET /api/staff?serviceId={id}` — Stylist theo dịch vụ
   - `GET /api/appointments/available-slots?staffId=&serviceId=&date=` — Khung giờ trống
   - `GET /api/payment/momo-qr` — Mã QR MoMo
3. Endpoint cần token:
   - Đăng nhập tại `POST /api/auth/login`
   - Copy token từ response
   - Click **Authorize** → Dán token → Xác nhận
   - Giờ có thể test: tạo lịch hẹn, xem lịch cá nhân, đánh giá...

### Bước 7: Thông tin thanh toán MoMo
- SĐT: **0966985404**
- Tên: **Nguyễn Minh Nhật**
- Mã QR: Vào **Admin → Thanh toán** để xem mã QR

### Lưu ý
- API và Web phải chạy **đồng thời** trên 2 terminal
- Nếu port bị trùng, đổi trong `launchSettings.json` hoặc `appsettings.json`
- Database seed sẵn 15 lịch hẹn, 10 khách hàng, 3 stylist, 8 đánh giá mẫu
