# ChatApp

Ứng dụng chat realtime gồm ASP.NET Core 10/FastEndpoints, PostgreSQL, SignalR và
frontend React 19 + shadcn/ui.

## Chức năng

- Đăng nhập bằng cookie session và CSRF protection.
- Hội thoại trực tiếp hoặc nhóm; tìm kiếm và phân trang user bằng TanStack Table.
- Quản trị nhóm: đổi tên, thêm/xóa thành viên, phân quyền, chuyển owner, rời hoặc xóa nhóm.
- Lưu vị trí đã đọc mới nhất của từng thành viên.
- Phân trang tin nhắn theo opaque composite cursor, tải thêm các tin cũ khi cuộn.
- Gửi nội dung và nhiều tệp đính kèm, preview ảnh, tải tệp, sao chép và reply.
- Thả/gỡ reaction realtime với các emoji `👍 ❤️ 😂 😮 😢 🎉`.
- SignalR tự kết nối lại và đồng bộ tin nhắn/reaction.

## Chạy ứng dụng

Yêu cầu .NET SDK 10, PostgreSQL và pnpm. Cập nhật connection string
`ConnectionStrings:Database` theo môi trường, sau đó:

```bash
cd web
pnpm install
pnpm build

cd ../
dotnet run --project src/ChatApp.WebApi
```

Mở `http://localhost:5062`. Ở môi trường Development, migration và dữ liệu mẫu
được áp dụng tự động. Tài liệu OpenAPI JSON có tại
`http://localhost:5062/openapi/v1.json`.

| Email | Mật khẩu |
| --- | --- |
| `an@chatapp.local` | `ChatApp123!` |
| `binh@chatapp.local` | `ChatApp123!` |
| `chi@chatapp.local` | `ChatApp123!` |
| `dung@chatapp.local` | `ChatApp123!` |
| `linh@chatapp.local` | `ChatApp123!` |

Để phát triển frontend với HMR, chạy `pnpm dev` trong `web/` song song với
backend tại cổng 5062.

## Kiểm tra

```bash
dotnet test ChatApp.sln
cd web
pnpm lint
pnpm typecheck
pnpm test
pnpm build
```

Các ví dụ HTTP nằm trong `src/ChatApp.WebApi/ChatApp.WebApi.http`; collection
Bruno đầy đủ nằm trong `bruno/`.
