import { useRef, useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import type { InfiniteData } from "@tanstack/react-query"
import { PaperclipIcon, SendIcon, XIcon } from "lucide-react"
import { toast } from "sonner"

import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  InputGroup,
  InputGroupAddon,
  InputGroupButton,
  InputGroupTextarea,
} from "@/components/ui/input-group"
import { Spinner } from "@/components/ui/spinner"
import { sendMessage } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import type { ChatMessage, MessageListResponse } from "@/types/chat"

function getFileKey(file: File): string {
  return [file.name, file.size, file.type, file.lastModified].join(":")
}

export function MessageComposer({
  conversationId,
  replyTo,
  onCancelReply,
}: {
  conversationId: string
  replyTo: ChatMessage | null
  onCancelReply: () => void
}) {
  const queryClient = useQueryClient()
  const fileInputRef = useRef<HTMLInputElement | null>(null)
  const [content, setContent] = useState("")
  const [attachments, setAttachments] = useState<File[]>([])

  const sendMutation = useMutation({
    mutationFn: sendMessage,
    onSuccess: (message) => {
      queryClient.setQueryData<InfiniteData<MessageListResponse>>(
        queryKeys.messages(conversationId),
        (current) => {
          if (!current) {
            return {
              pages: [{ items: [message], nextCursor: null }],
              pageParams: [null],
            }
          }
          if (
            current.pages.some((page) =>
              page.items.some((item) => item.id === message.id)
            )
          ) {
            return current
          }
          return {
            ...current,
            pages: current.pages.map((page, index) =>
              index === 0 ? { ...page, items: [...page.items, message] } : page
            ),
          }
        }
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      if (message.attachments.length > 0) {
        void queryClient.invalidateQueries({
          queryKey: queryKeys.conversationAttachments(conversationId),
        })
      }
      setContent("")
      setAttachments([])
      onCancelReply()
    },
    onError: () => toast.error("Không thể gửi tin nhắn."),
  })

  const submit = () => {
    if ((!content.trim() && attachments.length === 0) || sendMutation.isPending)
      return
    sendMutation.mutate({
      conversationId,
      content,
      replyToMessageId: replyTo?.id ?? null,
      attachments,
    })
  }

  const addFiles = (files: FileList | null) => {
    if (!files) return
    setAttachments((current) => {
      const next = [...current]
      const knownKeys = new Set(current.map(getFileKey))
      for (const file of files) {
        const key = getFileKey(file)
        if (knownKeys.has(key)) continue
        knownKeys.add(key)
        next.push(file)
      }
      return next.slice(0, 10)
    })
    if (fileInputRef.current) fileInputRef.current.value = ""
  }

  return (
    <footer className="border-t p-3">
      {attachments.length > 0 ? (
        <div className="mb-2 flex flex-wrap gap-2">
          {attachments.map((file) => {
            const fileKey = getFileKey(file)
            return (
              <Badge key={fileKey} variant="secondary">
                <span className="max-w-40 truncate">{file.name}</span>
                <Button
                  type="button"
                  variant="ghost"
                  size="icon-xs"
                  aria-label={`Bỏ tệp ${file.name}`}
                  onClick={() =>
                    setAttachments((current) =>
                      current.filter((item) => getFileKey(item) !== fileKey)
                    )
                  }
                >
                  <XIcon />
                </Button>
              </Badge>
            )
          })}
        </div>
      ) : null}

      <InputGroup className="h-auto">
        {replyTo ? (
          <InputGroupAddon align="block-start" className="border-b">
            <div className="flex min-w-0 flex-1 items-center justify-between gap-2">
              <span className="min-w-0 text-xs">
                Đang trả lời <strong>{replyTo.sender.username}</strong>:{" "}
                <span className="truncate">
                  {replyTo.content || "Tệp đính kèm"}
                </span>
              </span>
              <InputGroupButton
                size="icon-xs"
                aria-label="Hủy trả lời"
                onClick={onCancelReply}
              >
                <XIcon />
              </InputGroupButton>
            </div>
          </InputGroupAddon>
        ) : null}
        <InputGroupTextarea
          aria-label="Nội dung tin nhắn"
          placeholder="Nhập tin nhắn..."
          rows={2}
          value={content}
          disabled={sendMutation.isPending}
          onChange={(event) => setContent(event.target.value)}
          onKeyDown={(event) => {
            if (event.key === "Enter" && !event.shiftKey) {
              event.preventDefault()
              submit()
            }
          }}
        />
        <InputGroupAddon align="block-end" className="justify-between border-t">
          <div className="flex items-center gap-1">
            <InputGroupButton
              size="icon-sm"
              aria-label="Đính kèm tệp"
              onClick={() => fileInputRef.current?.click()}
              disabled={sendMutation.isPending}
            >
              <PaperclipIcon />
            </InputGroupButton>
            <input
              ref={fileInputRef}
              type="file"
              className="sr-only"
              aria-label="Chọn tệp đính kèm"
              multiple
              accept="image/jpeg,image/png,image/gif,image/webp,application/pdf,text/plain,.docx"
              onChange={(event) => addFiles(event.target.files)}
            />
            <span className="text-xs text-muted-foreground">Tối đa 10 tệp</span>
          </div>
          <InputGroupButton
            variant="default"
            size="sm"
            onClick={submit}
            disabled={
              sendMutation.isPending ||
              (!content.trim() && attachments.length === 0)
            }
          >
            {sendMutation.isPending ? (
              <Spinner data-icon="inline-start" />
            ) : (
              <SendIcon data-icon="inline-start" />
            )}
            Gửi
          </InputGroupButton>
        </InputGroupAddon>
      </InputGroup>
    </footer>
  )
}
