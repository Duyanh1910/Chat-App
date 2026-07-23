import { fireEvent, render, screen, waitFor } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { afterEach, describe, expect, it, vi } from "vitest"

import { CreateInvitationLinkDialog } from "./create-invitation-link-dialog"

describe("CreateInvitationLinkDialog", () => {
  afterEach(() => {
    vi.restoreAllMocks()
    vi.unstubAllGlobals()
  })

  it("creates an invitation link and lets the user copy it", async () => {
    const expiresAt = "2030-01-02T03:04"
    const invitationPath = "/invite/invitation-token"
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
            id: "invitation",
            conversationId: "conversation",
            invitedByUserId: "owner",
            token: "invitation-token",
            invitationUrl: invitationPath,
            status: "Open",
            expiresAt: "2030-01-02T03:04:00Z",
            maxUses: 10,
            usesCount: 0,
            createdAt: "2026-07-20T00:00:00Z",
          }),
          {
            status: 201,
            headers: { "Content-Type": "application/json" },
          }
        )
      )
    vi.stubGlobal("fetch", fetchMock)
    const user = userEvent.setup()
    const writeTextMock = vi
      .spyOn(navigator.clipboard, "writeText")
      .mockResolvedValue()

    render(
      <CreateInvitationLinkDialog
        conversationId="conversation"
        open
        onOpenChange={vi.fn()}
      />
    )

    fireEvent.change(screen.getByLabelText("Thời gian hết hạn"), {
      target: { value: expiresAt },
    })
    await user.type(screen.getByLabelText("Giới hạn lượt dùng"), "10")
    await user.click(screen.getByRole("button", { name: "Tạo liên kết" }))

    const absoluteInvitationUrl = new URL(
      invitationPath,
      window.location.origin
    ).toString()
    expect(
      await screen.findByDisplayValue(absoluteInvitationUrl)
    ).toBeInTheDocument()
    expect(fetchMock).toHaveBeenCalledTimes(2)

    const requestOptions = fetchMock.mock.calls[1][1] as RequestInit
    expect(fetchMock.mock.calls[1][0]).toBe(
      "/api/conversations/conversation/invitations"
    )
    expect(requestOptions.method).toBe("POST")
    expect(new Headers(requestOptions.headers).get("X-CSRF-TOKEN")).toBe(
      "csrf-token"
    )
    expect(JSON.parse(requestOptions.body as string)).toEqual({
      expiresAt: new Date(expiresAt).toISOString(),
      maxUses: 10,
    })

    await user.click(
      screen.getByRole("button", { name: "Sao chép liên kết mời" })
    )
    await waitFor(() =>
      expect(writeTextMock).toHaveBeenCalledWith(absoluteInvitationUrl)
    )
  })
})
