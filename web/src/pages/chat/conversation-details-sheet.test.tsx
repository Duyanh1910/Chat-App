import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter } from "react-router-dom"
import { describe, expect, it } from "vitest"

import type { Conversation, ConversationRole, Session } from "@/types/chat"
import { ConversationDetailsSheet } from "./conversation-details-sheet"

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

function createConversation(role: ConversationRole): Conversation {
  return {
    id: "conversation",
    name: "Nhóm dự án",
    type: "Group",
    creatorId: session.userId,
    participants: [
      { id: session.userId, username: session.username, role },
      { id: "member", username: "binh", role: "Member" },
    ],
    lastMessage: null,
    lastReadMessageId: null,
    createdAt: "2026-07-20T00:00:00Z",
    updatedAt: "2026-07-20T00:00:00Z",
  }
}

function renderDetails(role: ConversationRole) {
  const queryClient = new QueryClient({
    defaultOptions: {
      queries: { retry: false },
      mutations: { retry: false },
    },
  })
  return render(
    <QueryClientProvider client={queryClient}>
      <MemoryRouter>
        <ConversationDetailsSheet
          conversation={createConversation(role)}
          session={session}
        />
      </MemoryRouter>
    </QueryClientProvider>
  )
}

describe("ConversationDetailsSheet", () => {
  it("shows group management actions to the owner", async () => {
    const user = userEvent.setup()
    renderDetails("Owner")

    await user.click(
      screen.getByRole("button", { name: "Xem chi tiết hội thoại" })
    )

    expect(screen.getByRole("button", { name: "Đổi tên" })).toBeInTheDocument()
    expect(
      screen.getByRole("button", { name: "Thêm người" })
    ).toBeInTheDocument()
    expect(
      screen.getByRole("button", { name: "Xóa nhóm vĩnh viễn" })
    ).toBeInTheDocument()
  })

  it("only offers leaving to a regular member", async () => {
    const user = userEvent.setup()
    renderDetails("Member")

    await user.click(
      screen.getByRole("button", { name: "Xem chi tiết hội thoại" })
    )

    expect(
      screen.queryByRole("button", { name: "Đổi tên" })
    ).not.toBeInTheDocument()
    expect(
      screen.queryByRole("button", { name: "Xóa nhóm vĩnh viễn" })
    ).not.toBeInTheDocument()
    expect(
      screen.getByRole("button", { name: "Rời hội thoại" })
    ).toBeInTheDocument()
  })
})
