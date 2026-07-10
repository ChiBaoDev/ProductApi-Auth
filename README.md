# BasicAPI

BasicAPI là project ASP.NET Core Web API quản lý Product và Category.

## AdvancedAPI - Day 05

Day 05 tập trung demo API list Product có search, filter, pagination và bổ sung checklist pass/fail.

## Nội dung chính

- Product list hỗ trợ `search`, `categoryId`, `page`, `pageSize`, `sortBy`, `sortOrder`.
- Product response có `categoryName`.
- Product và Category dùng response format thống nhất: `success`, `message`, `data`.
- Có audit fields và soft delete.
- Có restore product đã xóa.
- Có log console khi gọi API.

## API demo list Product

Endpoint:

```http
GET /api/products?search=cà&categoryId=1&page=1&pageSize=10&sortBy=price&sortOrder=desc
```

Ý nghĩa query:

- `search`: tìm theo tên product.
- `categoryId`: lọc theo category.
- `page`: trang hiện tại.
- `pageSize`: số item mỗi trang, tối đa `100`.
- `sortBy`: sort theo `name` hoặc `price`.
- `sortOrder`: `asc` hoặc `desc`.

## API chính

### Products

- `GET /api/products`
- `GET /api/products/{id}`
- `POST /api/products`
- `PUT /api/products/{id}`
- `DELETE /api/products/{id}`
- `PATCH /api/products/{id}/restore`

### Categories

- `GET /api/categories`
- `GET /api/categories/{id}`
- `POST /api/categories`
- `PUT /api/categories/{id}`
- `DELETE /api/categories/{id}`

## Checklist pass/fail

| # | Hạng mục | Trạng thái | Ghi chú |
| --- | --- | --- | --- |
| 1 | Category API đủ CRUD | PASS | Có GET, POST, PUT, DELETE |
| 2 | Product API đủ CRUD | PASS | Có GET, POST, PUT, DELETE |
| 3 | Product list có search | PASS | Query `search` |
| 4 | Product list có filter | PASS | Query `categoryId` |
| 5 | Product list có pagination | PASS | Query `page`, `pageSize` |
| 6 | Product list có sort | PASS | Query `sortBy`, `sortOrder` |
| 7 | Product response có `categoryName` | PASS | Include Category |
| 8 | Response Product/Category đồng nhất | PASS | Dùng `ApiResponse<T>` |
| 9 | Validation cơ bản | PASS | Required, Range, check trùng tên |
| 10 | Soft delete Product/Category | PASS | Dùng `IsDeleted`, `DeletedAt` |
| 11 | Restore product đã xóa | PASS | `PATCH /api/products/{id}/restore` |
| 12 | Log console khi gọi API | PASS | Log request/response |
| 13 | Postman collection | PASS | Có trong thư mục `postman` |
| 14 | PR và review chéo | FAIL | Cần xác nhận trên GitHub |
| 15 | Danh sách nợ kỹ thuật tuần 7 | FAIL | Chưa lập chi tiết |

## Nợ kỹ thuật tuần 7

- Chuẩn hóa toàn bộ message response.
- Tách DTO riêng cho Category update nếu cần.
- Bổ sung test case Postman cho restore và soft delete.
- Kiểm tra lại naming và format code.

## Commit

```text
AdvancedAPI-Day05
```
