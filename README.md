# BasicAPI — Tuần 7, Day 01: Authentication cơ bản

## Mục tiêu trong ngày

Xây dựng nền tảng xác thực người dùng cho ASP.NET Core Web API, bao gồm:

1. Tạo User entity và bảng Users trong cơ sở dữ liệu.
2. Tạo DTO cho đăng ký, đăng nhập và phản hồi xác thực.
3. Hash mật khẩu trước khi lưu.
4. Chặn đăng ký bằng email hoặc username đã tồn tại.
5. Validate mật khẩu có tối thiểu 6 ký tự.

> Phạm vi Day 01 tập trung vào User, đăng ký, đăng nhập và bảo vệ mật khẩu. JWT hoàn chỉnh chưa thuộc phạm vi chính của ngày này.

---

## Công nghệ sử dụng

- .NET 9
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Npgsql Entity Framework Core Provider
- ASP.NET Core Identity `PasswordHasher<TUser>`
- Swagger/OpenAPI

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
├── Models/
│   └── User.cs
├── Repositories/
│   ├── IUserRepository.cs
│   └── UserRepository.cs
├── Services/
│   └── AuthService.cs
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

Phản hồi xác thực gồm:

- `token`: token phản hồi của luồng xác thực.
- `user`: thông tin người dùng an toàn để trả về client.

`UserResponseDto` không chứa `PasswordHash`, vì vậy hash mật khẩu không bị trả về qua API.

> Token trong phiên bản Day 01 hiện chỉ là giá trị tạm để hoàn thiện cấu trúc `AuthResponseDto`; chưa phải JWT có chữ ký và chưa được dùng để bảo vệ endpoint. JWT hoàn chỉnh sẽ được triển khai ở bài tiếp theo.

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
- `401 Unauthorized` nếu username hoặc password không chính xác.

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

Không nên commit mật khẩu database thật lên repository công khai. Với môi trường thực tế, nên sử dụng User Secrets hoặc biến môi trường.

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

## Checklist Day 01

| # | Hạng mục | Trạng thái | Ghi chú |
| --- | --- | --- | --- |
| 1 | Tạo User entity | PASS | Có Id, Username, Email, PasswordHash, Role, CreatedAt và UpdatedAt |
| 2 | Có trường FullName đúng theo đề bài | TODO | Hiện project đang sử dụng Username; có thể bổ sung FullName để bám sát tuyệt đối đề bài |
| 3 | Tạo RegisterDto | PASS | Có validation bắt buộc, email và mật khẩu |
| 4 | Tạo LoginDto | PASS | Có validation username và mật khẩu |
| 5 | Tạo AuthResponseDto | PASS | Trả token và thông tin user an toàn |
| 6 | Hash password | PASS | Sử dụng `PasswordHasher<User>` |
| 7 | Không lưu plain password | PASS | Database chỉ lưu PasswordHash |
| 8 | Chặn email trùng | PASS | Kiểm tra trước khi tạo user |
| 9 | Chặn username trùng | PASS | Kiểm tra trước khi tạo user |
| 10 | Password tối thiểu 6 ký tự | PASS | Sử dụng `MinLength(6)` |
| 11 | User migration chạy được | PASS | Có migration `AddUser` |
| 12 | Project build thành công | PASS | Không còn lỗi biên dịch của chức năng Auth Day 01 |
| 13 | JWT thật | NOT IN SCOPE | Token hiện tại chỉ là placeholder, triển khai ở bài tiếp theo |

---

## Sản phẩm nộp cuối ngày

- User entity và User migration.
- `RegisterDto`, `LoginDto`, `AuthResponseDto`, `UserResponseDto`.
- API đăng ký và đăng nhập cơ bản.
- Hash và verify password bằng `PasswordHasher<User>`.
- Chặn email và username trùng.
- Validate password tối thiểu 6 ký tự.
- Không lưu plain password.

## Commit

```text
Auth-Day01
```
