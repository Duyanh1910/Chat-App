import { describe, expect, it } from "vitest"

import type { Conversation, Session } from "@/types/chat"
import { getConversationName, getInitials } from "./chat-helpers"

const session: Session = {
  userId: "current-user",
  username: "an",
  email: "an@chatapp.local",
  roles: [],
  expiresAt: "2026-08-01T00:00:00Z",
}

const directConversation: Conversation = {
  id: "conversation",
  name: null,
  type: "Direct",
  creatorId: session.userId,
  participants: [
    { id: session.userId, username: "an", role: "Member" },
    { id: "other-user", username: "binh", role: "Member" },
  ],
  lastMessage: null,
  lastReadMessageId: null,
  createdAt: "2026-07-17T00:00:00Z",
  updatedAt: "2026-07-17T00:00:00Z",
}

describe("chat helpers", () => {
  it("uses the other participant as a direct conversation name", () => {
    expect(getConversationName(directConversation, session)).toBe("binh")
  })

  it("prefers an explicit group name", () => {
    expect(
      getConversationName(
        { ...directConversation, type: "Group", name: "Nhóm ChatApp" },
        session
      )
    ).toBe("Nhóm ChatApp")
  })

  it("creates compact initials", () => {
    expect(getInitials("Nguyễn Văn An")).toBe("NV")
  })
})
