import { afterEach, describe, expect, it, vi } from "vitest"

import {
  addConversationMember,
  destroyConversation,
  editMessage,
  getConversationAttachments,
  getConversations,
  getUsers,
  joinInvitationLink,
  leaveConversation,
  markConversationRead,
  removeConversationMember,
  renameConversation,
  setReaction,
  updateConversationParticipantRole,
} from "./api"

describe("API antiforgery client", () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it("uses requestToken from the CSRF response for chat mutations", async () => {
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ requestToken: "csrf-token" }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        })
      )
      .mockResolvedValueOnce(
        new Response(JSON.stringify({ messageId: "message", reactions: [] }), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        })
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            conversationId: "conversation",
            messageId: "message",
            userId: "user",
            content: "Updated",
            updatedAt: "2026-07-20T00:00:00Z",
          }),
          {
            status: 200,
            headers: { "Content-Type": "application/json" },
          }
        )
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            conversationId: "conversation",
            userId: "user",
            role: "Member",
            joinedAt: "2026-07-20T00:00:00Z",
          }),
          { status: 201, headers: { "Content-Type": "application/json" } }
        )
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            conversationId: "conversation",
            name: "Nhóm mới",
            updatedAt: "2026-07-20T00:00:00Z",
          }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        )
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            id: "member",
            username: "binh",
            role: "Member",
            joinedAt: "2026-07-20T00:00:00Z",
          }),
          { status: 201, headers: { "Content-Type": "application/json" } }
        )
      )
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(new Response(null, { status: 204 }))
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            conversationId: "conversation",
            lastReadMessageId: "message",
          }),
          { status: 200, headers: { "Content-Type": "application/json" } }
        )
      )
    vi.stubGlobal("fetch", fetchMock)

    await setReaction({
      conversationId: "conversation",
      messageId: "message",
      emoji: "👍",
      selected: true,
    })
    await editMessage({
      conversationId: "conversation",
      messageId: "message",
      content: "  Updated  ",
    })
    await joinInvitationLink("invite token")
    await renameConversation({
      conversationId: "conversation",
      name: "  Nhóm mới  ",
    })
    await addConversationMember({
      conversationId: "conversation",
      userId: "member",
    })
    await updateConversationParticipantRole({
      conversationId: "conversation",
      targetUserId: "member",
      role: "Admin",
    })
    await removeConversationMember({
      conversationId: "conversation",
      targetUserId: "member",
    })
    await leaveConversation({
      conversationId: "conversation",
      transferOwnershipToUserId: "member",
    })
    await destroyConversation("conversation")
    await markConversationRead("conversation")

    expect(fetchMock).toHaveBeenCalledTimes(11)
    const reactionOptions = fetchMock.mock.calls[1][1] as RequestInit
    const editOptions = fetchMock.mock.calls[2][1] as RequestInit
    expect(new Headers(reactionOptions.headers).get("X-CSRF-TOKEN")).toBe(
      "csrf-token"
    )
    expect(new Headers(editOptions.headers).get("X-CSRF-TOKEN")).toBe(
      "csrf-token"
    )
    expect(fetchMock.mock.calls[1][0]).toContain(encodeURIComponent("👍"))
    expect(fetchMock.mock.calls[2][0]).toBe(
      "/api/conversations/conversation/messages/message"
    )
    expect(editOptions.method).toBe("PATCH")
    expect(editOptions.body).toBe(JSON.stringify({ content: "Updated" }))
    expect(fetchMock.mock.calls[3][0]).toBe(
      "/api/conversations/invitations/invite%20token/join"
    )
    expect(fetchMock.mock.calls[4][0]).toBe("/api/conversations/conversation")
    expect(fetchMock.mock.calls[5][0]).toBe(
      "/api/conversations/conversation/participants"
    )
    expect(fetchMock.mock.calls[6][0]).toBe(
      "/api/conversations/conversation/participants/member/role"
    )
    expect(fetchMock.mock.calls[8][0]).toBe(
      "/api/conversations/conversation/participants/me?transferOwnershipToUserId=member"
    )
    expect(fetchMock.mock.calls[10][0]).toBe(
      "/api/conversations/conversation/read"
    )
    for (const call of fetchMock.mock.calls.slice(1)) {
      expect(new Headers(call[1]?.headers).get("X-CSRF-TOKEN")).toBe(
        "csrf-token"
      )
    }
  })
})

describe("API pagination client", () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it("uses page and per_page for every page-number list API", async () => {
    const page = {
      items: [],
      page: 2,
      per_page: 20,
      total: 21,
      has_next: false,
    }
    const fetchMock = vi
      .fn<typeof fetch>()
      .mockImplementation(async () =>
        new Response(JSON.stringify(page), {
          status: 200,
          headers: { "Content-Type": "application/json" },
        })
      )
    vi.stubGlobal("fetch", fetchMock)

    await getConversations({ page: 2, perPage: 20 })
    await getUsers({ search: "an", page: 2, perPage: 20 })
    await getConversationAttachments({
      conversationId: "conversation",
      page: 2,
      perPage: 20,
    })

    expect(fetchMock.mock.calls.map(([url]) => url)).toEqual([
      "/api/conversations?page=2&per_page=20",
      "/api/users?search=an&page=2&per_page=20",
      "/api/conversations/conversation/attachments?page=2&per_page=20",
    ])
  })
})
