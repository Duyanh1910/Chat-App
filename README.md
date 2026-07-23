# ChatApp

Ứng dụng chat realtime gồm ASP.NET Core 10/FastEndpoints, PostgreSQL, SignalR và
frontend React 19 + shadcn/ui.

## Chức năng

- Đăng nhập bằng cookie session và CSRF protection.
- RBAC cấp hệ thống với role Admin; Admin quản trị mọi conversation và xem audit log.
- Hội thoại trực tiếp hoặc nhóm; tìm kiếm và phân trang user bằng TanStack Table.
- Quản trị nhóm: đổi tên, thêm/xóa thành viên, phân quyền, chuyển owner, rời hoặc xóa nhóm.
- Lưu vị trí đã đọc mới nhất của từng thành viên.
- Phân trang tin nhắn theo opaque composite cursor, tải thêm các tin cũ khi cuộn.
- Gửi nội dung và nhiều tệp đính kèm, preview ảnh, tải tệp, sao chép và reply.
- Thả/gỡ reaction realtime với các emoji `👍 ❤️ 😂 😮 😢 🎉`.
- SignalR tự kết nối lại và đồng bộ tin nhắn/reaction.

## Yêu cầu và cài đặt

Yêu cầu .NET SDK 10, PostgreSQL, Node.js và pnpm.

```bash
dotnet restore ChatApp.sln
cd web
pnpm install
cd ..
```

Tạo cấu hình local từ file mẫu rồi thay các giá trị `change-me` và
`your-*` bằng thông tin của môi trường đang chạy:

```bash
cp src/ChatApp.WebApi/appsettings.example.json \
  src/ChatApp.WebApi/appsettings.Development.json
```

`ConnectionStrings:Database` và toàn bộ nhóm `Mail` là bắt buộc. Endpoint
OpenTelemetry là tùy chọn; để `OTEL_EXPORTER_OTLP_ENDPOINT` rỗng nếu không chạy
OTLP collector. File `appsettings.Development.json` được Git bỏ qua và không được
commit.

Cũng có thể cấu hình bằng user secrets hoặc biến môi trường. Với biến môi trường,
dùng hai dấu gạch dưới (`__`) cho các key lồng nhau, ví dụ:

```bash
export ConnectionStrings__Database='Host=localhost;Port=5432;Database=chat_app;Username=postgres;Password=your-password'
```

Áp dụng migration thủ công khi cần:

```bash
dotnet ef database update \
  --project src/ChatApp.Infrastructure \
  --startup-project src/ChatApp.WebApi
```

## Chạy ứng dụng

Chạy backend tại `http://localhost:5062`:

```bash
dotnet run --project src/ChatApp.WebApi
```

Chạy frontend HMR trong terminal khác:

```bash
cd web
pnpm dev
```

Hoặc build frontend để ASP.NET Core phục vụ trực tiếp:

```bash
cd web
pnpm build
cd ..
dotnet run --project src/ChatApp.WebApi
```

Ở môi trường Development, ứng dụng tự áp dụng migration và seed dữ liệu mẫu.
OpenAPI JSON có tại `http://localhost:5062/openapi/v1.json`.

| Quyền | Email | Mật khẩu mặc định |
| --- | --- | --- |
| Admin hệ thống | `admin@chatapp.local` | `ChatApp123!` |
| User | `an@chatapp.local` | `ChatApp123!` |
| User | `binh@chatapp.local` | `ChatApp123!` |
| User | `chi@chatapp.local` | `ChatApp123!` |
| User | `dung@chatapp.local` | `ChatApp123!` |
| User | `linh@chatapp.local` | `ChatApp123!` |

Mật khẩu seed lấy từ `DemoData:Password`; `ChatApp123!` chỉ là giá trị fallback
cho môi trường Development.

## RBAC và audit log

- `Admin` là role hệ thống, độc lập với role Owner/Admin/Member trong từng group.
- Admin có thể list/get mọi conversation, quản lý participant/role/invitation và
  xóa cả conversation direct hoặc group. Direct conversation vẫn không có tên.
- Chỉ Admin truy cập được `GET /api/audit-logs` và
  `GET /api/audit-logs/{auditLogId}`.
- API list audit log hỗ trợ `userId` (khớp chính xác) và `username` (contains,
  không phân biệt hoa thường), ngoài các filter event/entity/time hiện có.

## Kiểm tra

Backend:

```bash
dotnet build ChatApp.sln
dotnet test ChatApp.sln
dotnet format ChatApp.sln --verify-no-changes --no-restore
```

Frontend:

```bash
cd web
pnpm typecheck
pnpm doctor
pnpm lint:oxlint
pnpm lint
pnpm test
pnpm build
```

Chạy toàn bộ kiểm tra hệ thống bắt buộc bằng một lệnh:

```bash
bash scripts/verify_full_stack.sh
```

Các ví dụ HTTP nằm trong `src/ChatApp.WebApi/ChatApp.WebApi.http`; collection
Bruno đầy đủ nằm trong `bruno/`.
