# BasicAPI — Tuần 7, Day 03: JWT Authorization và phân quyền theo Role

## Mục tiêu trong ngày

Xây dựng nền tảng xác thực người dùng cho ASP.NET Core Web API, bao gồm:

1. Tạo User entity và bảng Users trong cơ sở dữ liệu.
2. Tạo DTO cho đăng ký, đăng nhập và phản hồi xác thực.
3. Hash mật khẩu trước khi lưu.
4. Chặn đăng ký bằng email hoặc username đã tồn tại.
5. Validate mật khẩu có tối thiểu 6 ký tự.

Phần tiếp theo của bài thực hành bổ sung JWT Authentication, cấp `accessToken` khi đăng nhập và endpoint `GET /api/auth/me` đọc thông tin người dùng từ token.

---

## Công nghệ sử dụng

- .NET 9
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Npgsql Entity Framework Core Provider
- ASP.NET Core Identity `PasswordHasher<TUser>`
- Swagger/OpenAPI
- JWT Bearer Authentication

---

## Cấu trúc chức năng Authentication

```text
BasicAPI/
├── Controller/
│   └── AuthController.cs
├── Data/
│   └── AppDbContext.cs
├── Dtos/
│   └── Auth/
│       ├── RegisterDto.cs
│       ├── LoginDto.cs
│       ├── AuthResponseDto.cs
│       └── UserResponseDto.cs
├── Configuration/
│   └── JwtSettings.cs
├── Models/
│   └── User.cs
├── Repositories/
│   ├── IUserRepository.cs
│   └── UserRepository.cs
├── Services/
│   ├── AuthService.cs
│   └── JwtTokenService.cs
└── Migrations/
    └── 20260710020123_AddUser.cs
```

---

## 1. User entity

User entity hiện có các trường:

| Trường | Kiểu dữ liệu | Mô tả |
| --- | --- | --- |
| `Id` | `int` | Khóa chính |
| `Username` | `string` | Tên đăng nhập, đang được sử dụng thay cho `FullName` trong phiên bản hiện tại |
| `Email` | `string` | Email người dùng |
| `PasswordHash` | `string` | Mật khẩu sau khi hash |
| `Role` | `string` | Vai trò người dùng, mặc định là `User` |
| `CreatedAt` | `DateTime` | Thời điểm tạo tài khoản |
| `UpdatedAt` | `DateTime` | Thời điểm cập nhật gần nhất |

### Lưu ý so với đề bài

Đề bài yêu cầu trường `FullName`. Project hiện đang sử dụng `Username` để phục vụ đăng nhập và kiểm tra trùng tên. Nếu cần bám sát tuyệt đối cấu trúc đề bài, có thể bổ sung `FullName` ở ngày tiếp theo và vẫn giữ `Username` làm thông tin đăng nhập.

---

## 2. Authentication DTO

### RegisterDto

Dữ liệu đầu vào khi đăng ký:

```json
{
  "username": "bao",
  "password": "123456",
  "email": "bao@example.com"
}
```

Validation:

- `Username` bắt buộc nhập.
- `Password` bắt buộc nhập.
- `Password` có tối thiểu 6 ký tự.
- `Email` bắt buộc nhập.
- `Email` phải đúng định dạng.

### LoginDto

Dữ liệu đầu vào khi đăng nhập:

```json
{
  "username": "bao",
  "password": "123456"
}
```

Validation:

- `Username` bắt buộc nhập.
- `Password` bắt buộc nhập.
- `Password` có tối thiểu 6 ký tự.

### AuthResponseDto

Phản hồi đăng nhập gồm:

- `accessToken`: JWT access token đã được ký bằng HMAC SHA-256.
- `expiresAt`: thời điểm token hết hạn theo UTC.
- `user`: thông tin người dùng an toàn để trả về client.

`UserResponseDto` không chứa `PasswordHash`, vì vậy hash mật khẩu không bị trả về qua API.

JWT chứa các claims chính: user id, username, email, role và JWT id. API đăng ký chỉ trả thông tin user; token chỉ được cấp sau khi đăng nhập thành công.

---

## 3. Hash password

Project sử dụng `PasswordHasher<User>` của ASP.NET Core Identity.

### Khi đăng ký

1. Nhận plain password từ `RegisterDto`.
2. Gọi `HashPassword` để tạo password hash.
3. Gán kết quả vào `User.PasswordHash`.
4. Chỉ lưu `PasswordHash` xuống cơ sở dữ liệu.

### Khi đăng nhập

1. Tìm user theo username.
2. Lấy `PasswordHash` đã lưu trong cơ sở dữ liệu.
3. Gọi `VerifyHashedPassword` để kiểm tra mật khẩu.
4. Không so sánh password bằng chuỗi thuần.

### Nguyên tắc bảo mật

- Không lưu plain password vào User entity.
- Không lưu plain password vào PostgreSQL.
- Không ghi password hoặc password hash vào log.
- Không trả `PasswordHash` về client.

---

## 4. Mini challenge

### Chặn email trùng

Trước khi tạo tài khoản, service gọi repository để kiểm tra email đã tồn tại hay chưa.

Nếu email đã tồn tại, API trả lỗi `400 Bad Request` với thông báo:

```text
Email đã tồn tại.
```

### Chặn username trùng

Project bổ sung kiểm tra username để tránh hai tài khoản dùng cùng một tên đăng nhập.

Nếu username đã tồn tại, API trả lỗi `400 Bad Request` với thông báo:

```text
Username đã tồn tại.
```

### Validate password tối thiểu 6 ký tự

`RegisterDto` và `LoginDto` sử dụng Data Annotation `MinLength(6)`.

Vì controller sử dụng `ApiController`, ASP.NET Core tự động kiểm tra DTO và trả lỗi `400 Bad Request` nếu dữ liệu không hợp lệ.

---

## API Authentication

### Đăng ký

```http
POST /api/auth/register
Content-Type: application/json
```

Request body:

```json
{
  "username": "bao",
  "password": "123456",
  "email": "bao@example.com"
}
```

Kết quả:

- Tạo user mới nếu email và username chưa tồn tại.
- Hash password trước khi lưu.
- Không trả `PasswordHash` về client.
- Không cấp token khi đăng ký; người dùng cần đăng nhập để nhận access token.

### Đăng nhập

```http
POST /api/auth/login
Content-Type: application/json
```

Request body:

```json
{
  "username": "bao",
  "password": "123456"
}
```

Kết quả:

- `200 OK` nếu username và password chính xác.
- Response trả `accessToken`, `expiresAt` và thông tin user.
- `401 Unauthorized` nếu username hoặc password không chính xác.

Response mẫu:

```json
{
  "success": true,
  "message": "Đăng nhập thành công",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIs...",
    "expiresAt": "2026-07-10T05:00:00Z",
    "user": {
      "id": 1,
      "username": "bao",
      "email": "bao@example.com",
      "role": "User"
    }
  }
}
```

### Lấy thông tin người dùng từ token

```http
GET /api/auth/me
Authorization: Bearer {accessToken}
```

Endpoint này được bảo vệ bởi `Authorize`. JWT Bearer middleware sẽ kiểm tra chữ ký, issuer, audience và thời hạn token trước khi controller được chạy.

Kết quả:

- `200 OK` và thông tin user nếu token hợp lệ.
- `401 Unauthorized` nếu thiếu token, token sai chữ ký hoặc đã hết hạn.

Thông tin user được đọc trực tiếp từ claims trong token, không cần client gửi lại id, username, email hoặc role.

---

## Cấu hình cơ sở dữ liệu

Cập nhật connection string PostgreSQL trong `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=BasicApiDb;Username=postgres;Password=your_password"
  }
}
```

Cấu hình JWT trong `appsettings.json`:

```json
{
  "Jwt": {
    "Key": "your-secret-key-at-least-32-characters",
    "Issuer": "BasicAPI",
    "Audience": "BasicAPI.Client",
    "ExpireMinutes": 60
  }
}
```

- `Key`: khóa bí mật dùng ký và kiểm tra chữ ký token; phải có ít nhất 32 ký tự.
- `Issuer`: hệ thống phát hành token.
- `Audience`: client được phép sử dụng token.
- `ExpireMinutes`: thời gian sống của access token.

Không nên commit mật khẩu database hoặc JWT key thật lên repository công khai. Với môi trường thực tế, nên sử dụng User Secrets hoặc biến môi trường.

---

## Chạy User migration

Project đã có migration tạo User:

```text
20260710020123_AddUser
```

Áp dụng migration vào database:

```powershell
dotnet ef database update --project .\BasicAPI\BasicAPI.csproj
```

Nếu cần tạo migration mới sau khi thay đổi User entity:

```powershell
dotnet ef migrations add UpdateUser --project .\BasicAPI\BasicAPI.csproj
```

---

## Chạy project

Restore package:

```powershell
dotnet restore .\BasicAPI\BasicAPI.csproj
```

Build project:

```powershell
dotnet build .\BasicAPI\BasicAPI.csproj
```

Chạy API:

```powershell
dotnet run --project .\BasicAPI\BasicAPI.csproj
```

Sau khi chạy, mở Swagger theo URL được hiển thị trong terminal.

---

## Bảng phân quyền

Hệ thống sử dụng JWT Bearer Authentication và role claim để phân quyền. Tài khoản đăng ký công khai mặc định có role `User`; role `Staff` và `Admin` phải được quản trị viên cấp.

| API | Public/không token | User | Staff | Admin |
| --- | --- | --- | --- | --- |
| `POST /api/auth/register` | Cho phép | Cho phép | Cho phép | Cho phép |
| `POST /api/auth/login` | Cho phép | Cho phép | Cho phép | Cho phép |
| `GET /api/auth/me` | `401 Unauthorized` | Cho phép | Cho phép | Cho phép |
| `GET /api/products` | Cho phép | Cho phép | Cho phép | Cho phép |
| `GET /api/products/{id}` | Cho phép | Cho phép | Cho phép | Cho phép |
| `POST /api/products` | `401 Unauthorized` | `403 Forbidden` | Cho phép | Cho phép |
| `PUT /api/products/{id}` | `401 Unauthorized` | `403 Forbidden` | Cho phép | Cho phép |
| `DELETE /api/products/{id}` | `401 Unauthorized` | `403 Forbidden` | `403 Forbidden` | Cho phép |
| `PATCH /api/products/{id}/restore` | `401 Unauthorized` | Cho phép | Cho phép | Cho phép |
| `GET /api/users` | `401 Unauthorized` | `403 Forbidden` | `403 Forbidden` | Cho phép |

### Ý nghĩa trạng thái phân quyền

- `401 Unauthorized`: request không có JWT, JWT không hợp lệ hoặc JWT đã hết hạn.
- `403 Forbidden`: JWT hợp lệ và server xác định được user, nhưng role không đủ quyền.
- `Cho phép`: request được chuyển vào controller để tiếp tục xử lý nghiệp vụ.

### Quy tắc nghiệp vụ

- Khách chưa đăng nhập được xem danh sách và chi tiết Product.
- `User` là người dùng thông thường, không được tạo, sửa hoặc xóa Product.
- `Staff` được tạo và cập nhật Product nhưng không được xóa Product hoặc xem danh sách Users.
- `Admin` có toàn quyền quản lý Product và được xem danh sách Users.
- Đăng ký công khai luôn tạo role `User`, không cho client tự chọn `Staff` hoặc `Admin`.

---

## Checklist Tuần 7 — Day 03

| # | Hạng mục | Trạng thái | Ghi chú |
| --- | --- | --- | --- |
| 1 | Tạo User entity | PASS | Có Id, Username, Email, PasswordHash, Role, CreatedAt và UpdatedAt |
| 2 | Có trường FullName đúng theo đề bài | TODO | Hiện project đang sử dụng Username; có thể bổ sung FullName để bám sát tuyệt đối đề bài |
| 3 | Tạo RegisterDto | PASS | Có validation bắt buộc, email và mật khẩu |
| 4 | Tạo LoginDto | PASS | Có validation username và mật khẩu |
| 5 | Tạo AuthResponseDto | PASS | Trả accessToken, expiresAt và thông tin user an toàn |
| 6 | Hash password | PASS | Sử dụng `PasswordHasher<User>` |
| 7 | Không lưu plain password | PASS | Database chỉ lưu PasswordHash |
| 8 | Chặn email trùng | PASS | Kiểm tra trước khi tạo user |
| 9 | Chặn username trùng | PASS | Kiểm tra trước khi tạo user |
| 10 | Password tối thiểu 6 ký tự | PASS | Sử dụng `MinLength(6)` |
| 11 | User migration chạy được | PASS | Có migration `AddUser` |
| 12 | Project build thành công | PASS | Không còn lỗi biên dịch của chức năng Auth Day 03 |
| 13 | POST /api/auth/register | PASS | Tạo tài khoản và trả thông tin user |
| 14 | POST /api/auth/login trả accessToken | PASS | Trả JWT access token khi mật khẩu đúng |
| 15 | Cấu hình JWT authentication | PASS | Kiểm tra issuer, audience, signing key và lifetime |
| 16 | GET /api/auth/me | PASS | Dùng Authorize và đọc user từ claims |
| 17 | Swagger Bearer authentication | PASS | Có nút Authorize để nhập JWT |
| 18 | GET Products public | PASS | Không yêu cầu JWT |
| 19 | POST/PUT Product cho Admin hoặc Staff | PASS | Role User nhận 403 |
| 20 | DELETE Product chỉ Admin | PASS | User và Staff nhận 403 |
| 21 | GET /api/users chỉ Admin | PASS | Không trả PasswordHash |
| 22 | Bảng phân quyền trong README | PASS | Có ma trận Public, User, Staff và Admin |

---

## Sản phẩm nộp cuối ngày

- User entity và User migration.
- `RegisterDto`, `LoginDto`, `AuthResponseDto`, `UserResponseDto`.
- API đăng ký, đăng nhập và lấy thông tin user hiện tại.
- Hash và verify password bằng `PasswordHasher<User>`.
- Chặn email và username trùng.
- Validate password tối thiểu 6 ký tự.
- Không lưu plain password.
- JWT access token được ký và có thời hạn.
- Endpoint `/api/auth/me` được bảo vệ bằng JWT Bearer Authentication.

## Commit

```text
Auth-Day03
```
