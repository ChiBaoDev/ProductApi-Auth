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
│       ├── RefreshRequestDto.cs
│       ├── AuthResponseDto.cs
│       └── UserResponseDto.cs
├── Configuration/
│   └── JwtSettings.cs
├── Models/
│   ├── User.cs
│   └── RefreshToken.cs
├── Repositories/
│   ├── IUserRepository.cs
│   ├── UserRepository.cs
│   ├── IRefreshTokenRepository.cs
│   └── RefreshTokenRepository.cs
├── Services/
│   ├── AuthService.cs
│   └── JwtTokenService.cs
└── Migrations/
    ├── 20260710020123_AddUser.cs
    └── 20260710044716_AddRefreshToken.cs
```

---

## 1. User entity

User entity hiện có các trường:

| Trường | Kiểu dữ liệu | Mô tả |
| --- | --- | --- |
| `Id` | `int` | Khóa chính |
| `Username` | `string` | Tên đăng nhập, dùng cho đăng nhập và kiểm tra trùng |
| `FullName` | `string` | Họ tên đầy đủ của người dùng |
| `Email` | `string` | Email người dùng |
| `PasswordHash` | `string` | Mật khẩu sau khi hash |
| `Role` | `string` | Vai trò người dùng, mặc định là `User` |
| `CreatedAt` | `DateTime` | Thời điểm tạo tài khoản |
| `UpdatedAt` | `DateTime` | Thời điểm cập nhật gần nhất |
| `RefreshTokens` | `ICollection<RefreshToken>` | Danh sách refresh token thuộc về user |

### Ràng buộc dữ liệu User

Database có unique index cho `Email` và `Username` để chặn dữ liệu trùng ở tầng database, ngoài phần kiểm tra nghiệp vụ trong service. `FullName` là thông tin bắt buộc để bám sát yêu cầu thông tin người dùng đầy đủ.

### RefreshToken entity

Project đã bổ sung `RefreshToken` entity để chuẩn bị cho luồng cấp lại access token khi access token hết hạn.

| Trường | Kiểu dữ liệu | Mô tả |
| --- | --- | --- |
| `Id` | `int` | Khóa chính |
| `TokenHash` | `string` | Bản hash của refresh token, không lưu token thô |
| `ExpiresAt` | `DateTime` | Thời điểm refresh token hết hạn |
| `CreatedAt` | `DateTime` | Thời điểm tạo refresh token |
| `RevokedAt` | `DateTime?` | Thời điểm token bị thu hồi, nếu có |
| `ReplacedByTokenHash` | `string?` | Hash của refresh token mới thay thế token cũ |
| `UserId` | `int` | Khóa ngoại trỏ đến user sở hữu token |
| `User` | `User` | Navigation property đến user |
| `IsExpired` | `bool` | Computed property kiểm tra token đã hết hạn chưa |
| `IsRevoked` | `bool` | Computed property kiểm tra token đã bị thu hồi chưa |
| `IsActive` | `bool` | Computed property kiểm tra token còn hiệu lực không |

Refresh token được thiết kế theo hướng an toàn: database lưu `TokenHash` thay vì lưu refresh token dạng thô. Nếu database bị lộ, attacker không thể dùng trực tiếp giá trị trong bảng để gọi API refresh token.

Quan hệ dữ liệu hiện tại:

```text
User 1 -- n RefreshToken
```

`AppDbContext` đã có `DbSet<RefreshToken>`, unique index cho `TokenHash`, index theo `UserId` và `ExpiresAt`, đồng thời cấu hình cascade delete khi user bị xóa. `AppDbContext` cũng cấu hình unique index cho `Users.Email` và `Users.Username`.

Project đã có migration `AddRefreshToken` để sinh bảng `RefreshTokens`. Sau khi clone hoặc đổi database mới, cần chạy `dotnet ef database update --project .\BasicAPI\BasicAPI.csproj` để áp dụng migration vào PostgreSQL.

---

## 2. Authentication DTO

### RegisterDto

Dữ liệu đầu vào khi đăng ký:

```json
{
  "username": "bao",
  "fullName": "Bao Nguyen",
  "password": "123456",
  "email": "bao@example.com"
}
```

Validation:

- `Username` bắt buộc nhập và tối đa 100 ký tự.
- `FullName` bắt buộc nhập và tối đa 200 ký tự.
- `Password` bắt buộc nhập.
- `Password` có tối thiểu 6 ký tự.
- `Email` bắt buộc nhập, đúng định dạng và tối đa 256 ký tự.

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

Phản hồi đăng nhập và refresh token gồm:

- `accessToken`: JWT access token đã được ký bằng HMAC SHA-256.
- `expiresAt`: thời điểm access token hết hạn theo UTC.
- `refreshToken`: token dài hạn dùng gọi `POST /api/auth/refresh` khi access token hết hạn.
- `refreshTokenExpiresAt`: thời điểm refresh token hết hạn theo UTC.
- `user`: thông tin người dùng an toàn để trả về client.

`UserResponseDto` không chứa `PasswordHash`, vì vậy hash mật khẩu không bị trả về qua API.

JWT chứa các claims chính: user id, username, full name, email, role và JWT id. API đăng ký chỉ trả thông tin user; token chỉ được cấp sau khi đăng nhập thành công.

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

Nếu email đã tồn tại, API trả lỗi `409 Conflict` với thông báo:

```text
Email đã tồn tại.
```

### Chặn username trùng

Project bổ sung kiểm tra username để tránh hai tài khoản dùng cùng một tên đăng nhập.

Nếu username đã tồn tại, API trả lỗi `409 Conflict` với thông báo:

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
  "fullName": "Bao Nguyen",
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
- Response trả `accessToken`, `expiresAt`, `refreshToken`, `refreshTokenExpiresAt` và thông tin user.
- Server lưu bản hash của refresh token vào bảng `RefreshTokens`, không lưu refresh token thô.
- `401 Unauthorized` nếu username hoặc password không chính xác.

Response mẫu:

```json
{
  "success": true,
  "message": "Đăng nhập thành công",
  "data": {
    "accessToken": "eyJhbGciOiJIUzI1NiIs...",
    "expiresAt": "2026-07-10T05:00:00Z",
    "refreshToken": "gR2...base64...",
    "refreshTokenExpiresAt": "2026-07-17T05:00:00Z",
    "user": {
      "id": 1,
      "username": "bao",
      "fullName": "Bao Nguyen",
      "email": "bao@example.com",
      "role": "User"
    }
  }
}
```

### Làm mới token

```http
POST /api/auth/refresh
Content-Type: application/json
```

Request body:

```json
{
  "refreshToken": "gR2...base64..."
}
```

Endpoint này không dùng `[Authorize]` vì access token có thể đã hết hạn. Server sẽ hash refresh token client gửi lên, tìm trong bảng `RefreshTokens`, kiểm tra token còn active hay không, sau đó cấp cặp token mới.

Kết quả:

- `200 OK` nếu refresh token còn hiệu lực.
- Trả `accessToken` mới và `refreshToken` mới.
- Refresh token cũ bị thu hồi bằng `RevokedAt` và lưu hash token mới vào `ReplacedByTokenHash`.
- `401 Unauthorized` nếu refresh token sai, đã hết hạn hoặc đã bị thu hồi.

Mini challenge chống dùng lại refresh token đã revoke:

1. Client gọi `POST /api/auth/refresh` bằng refresh token A.
2. Server kiểm tra A còn active, sau đó set `RevokedAt` cho A và tạo refresh token B.
3. Nếu client hoặc attacker tiếp tục gọi lại `POST /api/auth/refresh` bằng token A, server thấy A đã có `RevokedAt` nên trả `401 Unauthorized`.
4. Chỉ refresh token B mới được dùng cho lần refresh tiếp theo.

Luồng test nhanh trên Postman:

1. Gọi `POST /api/auth/login`.
2. Lưu `data.accessToken` vào biến `accessToken`.
3. Lưu `data.refreshToken` vào biến `refreshToken`.
4. Gọi `POST /api/auth/refresh` với body `{ "refreshToken": "{{refreshToken}}" }`.
5. Cập nhật lại cả hai biến bằng response mới.
6. Gọi lại `POST /api/auth/refresh` bằng refresh token cũ ở bước 3 để kiểm tra server trả `401 Unauthorized`.

### Đăng xuất và revoke refresh token

```http
POST /api/auth/logout
Content-Type: application/json
```

Request body:

```json
{
  "refreshToken": "gR2...base64..."
}
```

Endpoint này nhận refresh token hiện tại của client, hash token rồi tìm trong bảng `RefreshTokens`.

Kết quả:

- `200 OK` nếu refresh token còn active và revoke thành công.
- Server set `RevokedAt` cho refresh token, làm token không còn active.
- Sau khi logout, dùng lại refresh token đó để gọi `POST /api/auth/refresh` sẽ nhận `401 Unauthorized`.
- `401 Unauthorized` nếu refresh token sai, hết hạn hoặc đã bị revoke trước đó.

Ví dụ cụ thể:

1. Login nhận `refreshToken = A`.
2. Gọi `POST /api/auth/logout` với body `{ "refreshToken": "A" }`.
3. Server cập nhật bản ghi của A: `RevokedAt = thời điểm hiện tại`.
4. Gọi `POST /api/auth/refresh` lại bằng A.
5. Server kiểm tra A đã bị revoke nên trả `401 Unauthorized` và không cấp token mới.

#### Lưu ý bảo mật cho logout và refresh token

- Không lưu refresh token dạng thô trong database; project chỉ lưu `TokenHash`.
- Không ghi refresh token, access token hoặc token hash vào log.
- Khi logout phải revoke refresh token bằng `RevokedAt`, không chỉ xóa token ở phía client.
- Refresh token đã có `RevokedAt` phải bị từ chối khi gọi `POST /api/auth/refresh` để tránh reuse token.
- Access token nên có thời gian sống ngắn; refresh token có thời gian sống dài hơn nhưng phải revoke được.
- Môi trường production nên gửi request qua HTTPS và lưu refresh token ở nơi an toàn, ưu tiên HttpOnly Secure SameSite cookie thay vì localStorage.
- Nếu phát hiện refresh token cũ bị dùng lại sau khi đã revoke, có thể coi đây là dấu hiệu token bị lộ và nên yêu cầu user đăng nhập lại.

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

## Cấu hình cơ sở dữ liệu và JWT secret

Không commit connection string PostgreSQL hoặc JWT key thật vào `appsettings.json`. File `appsettings.json` chỉ giữ cấu trúc cấu hình rỗng/mặc định để public repo an toàn.

### Development: dùng User Secrets

Chạy trong thư mục `BasicAPI`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=BasicApiDb;Username=postgres;Password=your_password"
dotnet user-secrets set "Jwt:Key" "your-secret-key-at-least-32-characters"
```

`Jwt:Key` phải có ít nhất 32 ký tự. `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpireMinutes` và `Jwt:RefreshTokenExpireDays` không phải secret nên có thể giữ trong `appsettings.json`.

### Production/CI: dùng biến môi trường

Ví dụ PowerShell:

```powershell
$env:ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=BasicApiDb;Username=postgres;Password=your_password"
$env:Jwt__Key="your-secret-key-at-least-32-characters"
```

Lưu ý: nếu secret đã từng bị commit lên repository công khai, hãy đổi mật khẩu database/JWT key và cân nhắc xóa secret khỏi lịch sử Git trước khi public repo.

---

## Chạy migration

Project đã có migration tạo User và RefreshToken:

```text
20260710020123_AddUser
20260710044716_AddRefreshToken
```

Áp dụng migration vào database:

```powershell
dotnet ef database update --project .\BasicAPI\BasicAPI.csproj
```

Nếu cần tạo migration mới sau khi thay đổi entity:

```powershell
dotnet ef migrations add TenMigrationMoi --project .\BasicAPI\BasicAPI.csproj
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
| `POST /api/auth/refresh` | Cho phép nếu refresh token hợp lệ | Cho phép | Cho phép | Cho phép |
| `POST /api/auth/logout` | Cho phép nếu refresh token hợp lệ | Cho phép | Cho phép | Cho phép |
| `GET /api/auth/me` | `401 Unauthorized` | Cho phép | Cho phép | Cho phép |
| `GET /api/products` | Cho phép | Cho phép | Cho phép | Cho phép |
| `GET /api/products/{id}` | Cho phép | Cho phép | Cho phép | Cho phép |
| `POST /api/products` | `401 Unauthorized` | `403 Forbidden` | Cho phép | Cho phép |
| `PUT /api/products/{id}` | `401 Unauthorized` | `403 Forbidden` | Cho phép | Cho phép |
| `DELETE /api/products/{id}` | `401 Unauthorized` | `403 Forbidden` | `403 Forbidden` | Cho phép |
| `PATCH /api/products/{id}/restore` | `401 Unauthorized` | `403 Forbidden` | `403 Forbidden` | Cho phép |
| `GET /api/users` | `401 Unauthorized` | `403 Forbidden` | `403 Forbidden` | Cho phép |

### Ý nghĩa trạng thái phân quyền

- `401 Unauthorized`: request không có JWT, JWT không hợp lệ hoặc JWT đã hết hạn.
- `403 Forbidden`: JWT hợp lệ và server xác định được user, nhưng role không đủ quyền.
- `Cho phép`: request được chuyển vào controller để tiếp tục xử lý nghiệp vụ.

### Quy tắc nghiệp vụ

- Khách chưa đăng nhập được xem danh sách và chi tiết Product.
- `User` là người dùng thông thường, không được tạo, sửa hoặc xóa Product.
- `Staff` được tạo và cập nhật Product nhưng không được xóa Product hoặc xem danh sách Users.
- `Admin` có toàn quyền quản lý Product, bao gồm khôi phục Product đã xóa mềm, và được xem danh sách Users.
- Đăng ký công khai luôn tạo role `User`, không cho client tự chọn `Staff` hoặc `Admin`.

---

## Ghi chú sửa lỗi refresh token, logout và chống dùng lại token revoke

Các lỗi đã sửa để `POST /api/auth/refresh` và `POST /api/auth/logout` chạy được:

1. `AuthService` đã inject thêm `IRefreshTokenRepository`, vì service cần đọc, tạo và cập nhật refresh token trong database.
2. `LoginAsync` không còn chỉ `user.RefreshTokens.Add(...)`; service gọi repository để lưu refresh token thật sự xuống bảng `RefreshTokens`.
3. `RefreshTokenAsync` trả đúng kiểu `AuthResponseDto?`, vì endpoint refresh phải trả access token mới, refresh token mới và thông tin user.
4. Refresh token cũ được revoke bằng `RevokedAt` và được cập nhật xuống database.
5. `ReplacedByTokenHash` lưu hash của refresh token mới, không lưu lại hash của token cũ.
6. Refresh token mới được lưu vào database sau mỗi lần refresh. Đây là cơ chế rotation: một refresh token chỉ dùng một lần.
7. Controller `POST /api/auth/refresh` dùng `[AllowAnonymous]` và nhận `RefreshRequestDto`, vì lúc refresh thì access token thường đã hết hạn nên không thể bắt `[Authorize]`.
8. Tách hàm hash refresh token bằng SHA-256 để tránh lặp code và đảm bảo login/refresh/logout dùng cùng một cách hash.
9. Bổ sung service `LogoutAsync` để revoke refresh token khi đăng xuất.
10. Bổ sung controller action `Logout` cho endpoint `POST /api/auth/logout`.
11. `RefreshTokenAsync` kiểm tra riêng `IsRevoked` và `IsExpired`, nên refresh token đã bị revoke bởi logout hoặc rotation đều không thể dùng lại.

---

## Checklist Tuần 7 — Day 03

| # | Hạng mục | Trạng thái | Ghi chú |
| --- | --- | --- | --- |
| 1 | Tạo User entity | PASS | Có Id, Username, FullName, Email, PasswordHash, Role, CreatedAt và UpdatedAt |
| 2 | Có trường FullName đúng theo đề bài | PASS | Đã bổ sung FullName vào User, RegisterDto, UserResponseDto và JWT claim |
| 3 | Tạo RegisterDto | PASS | Có validation bắt buộc, email và mật khẩu |
| 4 | Tạo LoginDto | PASS | Có validation username và mật khẩu |
| 5 | Tạo AuthResponseDto | PASS | Trả accessToken, expiresAt và thông tin user an toàn |
| 6 | Hash password | PASS | Sử dụng `PasswordHasher<User>` |
| 7 | Không lưu plain password | PASS | Database chỉ lưu PasswordHash |
| 8 | Chặn email trùng | PASS | Kiểm tra trước khi tạo user và có unique index ở database |
| 9 | Chặn username trùng | PASS | Kiểm tra trước khi tạo user và có unique index ở database |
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
| 23 | Tạo RefreshToken entity | PASS | Có TokenHash, ExpiresAt, RevokedAt, UserId và quan hệ với User |
| 24 | POST /api/auth/refresh | PASS | Dùng refresh token để cấp access token mới và xoay refresh token |
| 25 | POST /api/auth/logout revoke token | PASS | Nhận refresh token và set RevokedAt để thu hồi token |
| 26 | Không cho refresh token đã revoke dùng lại | PASS | RefreshTokenAsync trả 401 nếu token đã có RevokedAt hoặc đã hết hạn |

---

## Sản phẩm nộp cuối ngày

- User entity có FullName và User migration.
- `RegisterDto`, `LoginDto`, `AuthResponseDto`, `UserResponseDto`.
- API đăng ký, đăng nhập và lấy thông tin user hiện tại.
- Hash và verify password bằng `PasswordHasher<User>`.
- Chặn email và username trùng bằng service và unique index ở database.
- Validate password tối thiểu 6 ký tự.
- Không lưu plain password.
- JWT access token được ký và có thời hạn.
- Endpoint `/api/auth/me` được bảo vệ bằng JWT Bearer Authentication.
- RefreshToken entity và cấu hình EF Core cho bảng RefreshTokens.
- Endpoint `/api/auth/refresh` cấp access token mới và refresh token mới theo cơ chế rotation.
- Endpoint `/api/auth/logout` revoke refresh token bằng cách cập nhật `RevokedAt`.
- Refresh token đã revoke không thể dùng lại để refresh access token.

## Commit

```text
Auth-Day03
```
