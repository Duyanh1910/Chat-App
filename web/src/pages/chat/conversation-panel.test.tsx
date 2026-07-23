import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen, waitFor } from "@testing-library/react"
import { MemoryRouter } from "react-router-dom"
import { afterEach, describe, expect, it, vi } from "vitest"

import type { Conversation, Session } from "@/types/chat"
import { ConversationPanel } from "./conversation-panel"

const componentState = vi.hoisted(() => ({
  realtimeMounts: 0,
  timelineMounts: 0,
  composerMounts: 0,
}))

vi.mock("@/components/conversation-realtime-bridge", () => ({
  ConversationRealtimeBridge: () => {
    componentState.realtimeMounts += 1
    return null
  },
}))

vi.mock("./conversation-header", () => ({
  ConversationHeader: ({
    canAccessMessages,
  }: {
    canAccessMessages?: boolean
  }) => <p>Truy cập tin nhắn: {String(canAccessMessages)}</p>,
}))

vi.mock("./message-timeline", () => ({
  MessageTimeline: () => {
    componentState.timelineMounts += 1
    return null
  },
}))

vi.mock("./message-composer", () => ({
  MessageComposer: () => {
    componentState.composerMounts += 1
    return null
  },
}))

const adminSession: Session = {
  userId: "system-admin",
  username: "admin",
  email: "admin@chatapp.local",
  roles: ["Admin"],
  expiresAt: "2026-08-01T00:00:00Z",
}

const conversation: Conversation = {
  id: "conversation",
  name: "Nhóm được quản trị",
  type: "Group",
  creatorId: "owner",
  participants: [{ id: "owner", username: "owner", role: "Owner" }],
  lastMessage: null,
  lastReadMessageId: null,
  createdAt: "2026-07-20T00:00:00Z",
  updatedAt: "2026-07-20T00:00:00Z",
}

describe("ConversationPanel", () => {
  afterEach(() => {
    componentState.realtimeMounts = 0
    componentState.timelineMounts = 0
    componentState.composerMounts = 0
    vi.unstubAllGlobals()
  })

  it("keeps a non-participant system admin in metadata-only mode", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValue(
      new Response(JSON.stringify(conversation), {
        status: 200,
        headers: { "Content-Type": "application/json" },
      })
    )
    vi.stubGlobal("fetch", fetchMock)
    const queryClient = new QueryClient({
      defaultOptions: { queries: { retry: false } },
    })

    render(
      <QueryClientProvider client={queryClient}>
        <MemoryRouter>
          <ConversationPanel
            conversationId={conversation.id}
            session={adminSession}
          />
        </MemoryRouter>
      </QueryClientProvider>
    )

    expect(await screen.findByText("Chế độ quản trị")).toBeInTheDocument()
    expect(screen.getByText("Truy cập tin nhắn: false")).toBeInTheDocument()
    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1))
    expect(fetchMock.mock.calls[0][0]).toBe(
      `/api/conversations/${conversation.id}`
    )
    expect(componentState).toEqual({
      realtimeMounts: 0,
      timelineMounts: 0,
      composerMounts: 0,
    })
  })
})
