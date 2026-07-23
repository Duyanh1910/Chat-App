import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { afterEach, describe, expect, it, vi } from "vitest"

import type { ChatMessage, Session } from "@/types/chat"
import { MessageBubble } from "./message-bubble"

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

const message: ChatMessage = {
  id: "message",
  conversationId: "conversation",
  sender: { id: session.userId, username: session.username },
  content: "Nội dung ban đầu",
  type: "Text",
  replyTo: null,
  attachments: [],
  reactions: [],
  createdAt: "2026-07-20T00:00:00Z",
  updatedAt: "2026-07-20T00:00:00Z",
}

describe("MessageBubble", () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it("lets the sender edit a message inline", async () => {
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
            conversationId: message.conversationId,
            messageId: message.id,
            userId: session.userId,
            content: "Nội dung mới",
            updatedAt: "2026-07-20T01:00:00Z",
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
    const user = userEvent.setup()

    render(
      <QueryClientProvider client={queryClient}>
        <MessageBubble message={message} session={session} onReply={vi.fn()} />
      </QueryClientProvider>
    )

    await user.click(screen.getByRole("button", { name: "Thao tác tin nhắn" }))
    await user.click(await screen.findByText("Chỉnh sửa"))

    const editor = screen.getByRole("textbox", {
      name: "Chỉnh sửa nội dung tin nhắn",
    })
    await user.clear(editor)
    await user.type(editor, "Nội dung mới")
    await user.click(screen.getByRole("button", { name: "Lưu" }))

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2))
    const editOptions = fetchMock.mock.calls[1][1] as RequestInit
    expect(editOptions.method).toBe("PATCH")
    expect(editOptions.body).toBe(JSON.stringify({ content: "Nội dung mới" }))
    await waitFor(() =>
      expect(
        screen.queryByRole("textbox", {
          name: "Chỉnh sửa nội dung tin nhắn",
        })
      ).not.toBeInTheDocument()
    )
  })
})
