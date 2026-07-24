import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen } from "@testing-library/react"
import { MemoryRouter } from "react-router-dom"
import { describe, expect, it, vi } from "vitest"

import type { Session } from "@/types/chat"
import { ConversationSidebar } from "./conversation-sidebar"

vi.mock("@/hooks/use-realtime-status", () => ({
  useRealtimeStatus: () => "connected",
}))

const memberSession: Session = {
  userId: "member",
  username: "member",
  email: "member@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

function renderSidebar(session: Session) {
  const queryClient = new QueryClient({
    defaultOptions: { mutations: { retry: false } },
  })

  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter>
        <ConversationSidebar
          session={session}
          conversations={[]}
          loading={false}
          hasNextPage={false}
          loadingMore={false}
          onLoadMore={vi.fn()}
        />
      </MemoryRouter>
    </QueryClientProvider>
  )
}

describe("ConversationSidebar", () => {
  it("shows the Razor admin link only to system administrators", () => {
    const { unmount } = renderSidebar({
      ...memberSession,
      roles: ["Admin"],
    })

    expect(
      screen.getByRole("link", { name: "Mở trang quản trị" })
    ).toHaveAttribute("href", "/admin")

    unmount()
    renderSidebar(memberSession)

    expect(
      screen.queryByRole("link", { name: "Mở trang quản trị" })
    ).not.toBeInTheDocument()
  })
})
