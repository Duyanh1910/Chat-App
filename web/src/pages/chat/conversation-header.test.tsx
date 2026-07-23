import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { MemoryRouter } from "react-router-dom"
import { describe, expect, it, vi } from "vitest"

import type { Conversation, ConversationRole, Session } from "@/types/chat"
import { ConversationHeader } from "./conversation-header"

vi.mock("./conversation-attachments-sheet", () => ({
  ConversationAttachmentsSheet: () => null,
}))

vi.mock("./conversation-details-sheet", () => ({
  ConversationDetailsSheet: () => null,
}))

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

function createGroupConversation(role: ConversationRole): Conversation {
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

describe("ConversationHeader invitation link action", () => {
  it.each(["Owner", "Admin"] as const)(
    "lets a %s open the invitation link dialog",
    async (role) => {
      const user = userEvent.setup()

      render(
        <MemoryRouter>
          <ConversationHeader
            conversation={createGroupConversation(role)}
            session={session}
          />
        </MemoryRouter>
      )

      await user.click(screen.getByRole("button", { name: "Tạo liên kết mời" }))

      expect(
        screen.getByRole("heading", { name: "Tạo liên kết mời" })
      ).toBeInTheDocument()
    }
  )

  it("does not show the action to a member", () => {
    render(
      <MemoryRouter>
        <ConversationHeader
          conversation={createGroupConversation("Member")}
          session={session}
        />
      </MemoryRouter>
    )

    expect(
      screen.queryByRole("button", { name: "Tạo liên kết mời" })
    ).not.toBeInTheDocument()
  })
})
