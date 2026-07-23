import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter, Route, Routes } from "react-router-dom"
import { afterEach, describe, expect, it, vi } from "vitest"

import type { Conversation, Session } from "@/types/chat"
import { ChatPage } from "./chat-page"

const componentState = vi.hoisted(() => ({
  renderedConversationIds: [] as string[],
}))

vi.mock("./conversation-panel", () => ({
  ConversationPanel: ({ conversationId }: { conversationId: string }) => {
    componentState.renderedConversationIds.push(conversationId)
    return <p>Đã mở hội thoại {conversationId}</p>
  },
}))

vi.mock("./conversation-sidebar", () => ({
  ConversationSidebar: ({
    hasNextPage,
    loadingMore,
    onLoadMore,
  }: {
    hasNextPage: boolean
    loadingMore: boolean
    onLoadMore: () => void
  }) =>
    hasNextPage ? (
      <button type="button" onClick={onLoadMore} disabled={loadingMore}>
        Tải thêm
      </button>
    ) : null,
}))

vi.mock("./create-conversation-dialog", () => ({
  CreateConversationDialog: () => null,
}))

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

const conversation: Conversation = {
  id: "valid-conversation",
  name: "Hội thoại hợp lệ",
  type: "Group",
  creatorId: session.userId,
  participants: [
    { id: session.userId, username: session.username, role: "Owner" },
  ],
  lastMessage: null,
  lastReadMessageId: null,
  createdAt: "2026-07-20T00:00:00Z",
  updatedAt: "2026-07-20T00:00:00Z",
}

describe("ChatPage", () => {
  afterEach(() => {
    componentState.renderedConversationIds.length = 0
    vi.unstubAllGlobals()
  })

  it("keeps a deep-linked conversation open when it is not on the loaded page", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
      new Response(
        JSON.stringify({
          items: [conversation],
          page: 1,
          per_page: 20,
          total: 21,
          has_next: true,
        }),
        {
          status: 200,
          headers: { "Content-Type": "application/json" },
        }
      )
    )
    vi.stubGlobal("fetch", fetchMock)
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    })

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={["/chat/stale-conversation"]}>
          <Routes>
            <Route
              path="/chat/:conversationId?"
              element={<ChatPage session={session} />}
            />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    )

    expect(
      await screen.findByText("Đã mở hội thoại stale-conversation")
    ).toBeInTheDocument()
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1))
    expect(componentState.renderedConversationIds).toEqual([
      "stale-conversation",
    ])
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/conversations?page=1&per_page=20",
      expect.objectContaining({ credentials: "include" })
    )
  })

  it("loads the next conversation page on demand", async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            items: [conversation],
            page: 1,
            per_page: 20,
            total: 21,
            has_next: true,
          }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        )
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            items: [{ ...conversation, id: "older-conversation" }],
            page: 2,
            per_page: 20,
            total: 21,
            has_next: false,
          }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        )
      )
    vi.stubGlobal("fetch", fetchMock)
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    })
    const user = userEvent.setup()

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter initialEntries={["/chat/valid-conversation"]}>
          <Routes>
            <Route
              path="/chat/:conversationId?"
              element={<ChatPage session={session} />}
            />
          </Routes>
        </MemoryRouter>
      </QueryClientProvider>
    )

    await user.click(await screen.findByRole("button", { name: "Tải thêm" }))
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    expect(fetchMock.mock.calls.map(([url]) => url)).toEqual([
      "/api/conversations?page=1&per_page=20",
      "/api/conversations?page=2&per_page=20",
    ])
  })
})
