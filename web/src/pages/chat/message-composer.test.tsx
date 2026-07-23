import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { describe, expect, it, vi } from "vitest"

import { MessageComposer } from "./message-composer"

describe("MessageComposer attachments", () => {
  it("keeps one copy of the same file and lets the user remove it", async () => {
    const queryClient = new QueryClient({
      defaultOptions: {
        queries: { retry: false },
        mutations: { retry: false },
      },
    })
    const user = userEvent.setup()
    const file = new File(["report"], "bao-cao.txt", {
      type: "text/plain",
      lastModified: 1_721_433_600_000,
    })

    render(
      <QueryClientProvider client={queryClient}>
        <MessageComposer
          conversationId="conversation"
          replyTo={null}
          onCancelReply={vi.fn()}
        />
      </QueryClientProvider>
    )

    const input = screen.getByLabelText("Chọn tệp đính kèm")
    await user.upload(input, file)
    await user.upload(input, file)

    expect(screen.getAllByText("bao-cao.txt")).toHaveLength(1)

    await user.click(screen.getByRole("button", { name: "Bỏ tệp bao-cao.txt" }))

    expect(screen.queryByText("bao-cao.txt")).not.toBeInTheDocument()
  })
})
