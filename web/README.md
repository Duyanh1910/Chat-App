# ChatApp frontend

Giao diện React 19 + TypeScript + Vite, dùng shadcn/ui, TanStack Query/Table,
SignalR, react-hook-form và Zod.

```bash
pnpm install
pnpm dev
```

Vite chạy ở chế độ phát triển và proxy `/api`, `/hubs` tới backend tại
`http://localhost:5062`.

```bash
pnpm lint
pnpm typecheck
pnpm test
pnpm build
```

Backend tự phục vụ SPA từ `web/dist` sau lệnh build.
