import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { afterEach, describe, expect, it, vi } from "vitest"

import { ConversationAttachmentsSheet } from "./conversation-attachments-sheet"

describe("ConversationAttachmentsSheet", () => {
  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it("loads conversation attachments when opened", async () => {
    const fetchMock = vi.fn<typeof fetch>().mockResolvedValueOnce(
      new Response(
        JSON.stringify({
          items: [
            {
              id: "attachment",
              messageId: "message",
              fileName: "bao-cao.pdf",
              contentType: "application/pdf",
              fileSize: 2048,
              downloadUrl:
                "/api/conversations/conversation/messages/message/attachments/attachment",
              createdAt: "2026-07-20T00:00:00Z",
            },
          ],
          page: 1,
          per_page: 20,
          total: 1,
          has_next: false,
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
        <ConversationAttachmentsSheet conversationId="conversation" />
      </QueryClientProvider>
    )

    expect(fetchMock).not.toHaveBeenCalled()
    await user.click(screen.getByRole("button", { name: "Xem tệp đính kèm" }))

    expect(await screen.findByText("bao-cao.pdf")).toBeInTheDocument()
    const downloadLink = screen.getByRole("link", {
      name: "Tải xuống bao-cao.pdf",
    })
    expect(downloadLink).toHaveAttribute(
      "href",
      "/api/conversations/conversation/messages/message/attachments/attachment"
    )
    expect(downloadLink).toHaveAttribute("download", "bao-cao.pdf")
    expect(fetchMock).toHaveBeenCalledWith(
      "/api/conversations/conversation/attachments?page=1&per_page=20",
      expect.objectContaining({ credentials: "include" })
    )
    expect(screen.getByText("1 / 1")).toBeInTheDocument()
  })
})
