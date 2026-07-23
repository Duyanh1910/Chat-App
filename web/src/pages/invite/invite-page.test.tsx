import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter, Route, Routes } from "react-router-dom"
import { afterEach, describe, expect, it, vi } from "vitest"

import type { Session } from "@/types/chat"
import { InvitePage } from "./invite-page"

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

describe("InvitePage", () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it("joins with the route token and opens the conversation", async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ requestToken: "csrf-token" }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        })
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            conversationId: "conversation",
            userId: session.userId,
            role: "Member",
            joinedAt: "2026-07-20T00:00:00Z",
          }),
          { status: 201, headers: { "Content-Type": "application/json" } }
        )
      )
    vi.stubGlobal("fetch", fetchMock)
    const queryClient = new QueryClient({
      defaultOptions: {
        queries: { retry: false },
        mutations: { retry: false },
      },
    })
    const user = userEvent.setup()

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={["/invite/invite-token"]}>
          <Routes>
            <Route
              path="/invite/:token"
              element={<InvitePage session={session} />}
            />
            <Route
              path="/chat/:conversationId"
              element={<p>Đã mở hội thoại</p>}
            />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    )

    await user.click(screen.getByRole("button", { name: "Tham gia nhóm" }))

    expect(await screen.findByText("Đã mở hội thoại")).toBeInTheDocument()
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    expect(fetchMock.mock.calls[1][0]).toBe(
      "/api/conversations/invitations/invite-token/join"
    )
    expect(
      new Headers(fetchMock.mock.calls[1][1]?.headers).get("X-CSRF-TOKEN")
    ).toBe("csrf-token")
  })
})
