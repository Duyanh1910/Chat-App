import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import type { InfiniteData } from "@tanstack/react-query"
import {
  CheckIcon,
  CopyIcon,
  DownloadIcon,
  EllipsisIcon,
  ImageIcon,
  PencilIcon,
  ReplyIcon,
  SmilePlusIcon,
  XIcon,
} from "lucide-react"
import { toast } from "sonner"

import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import { Button } from "@/components/ui/button"
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { Field, FieldError, FieldGroup } from "@/components/ui/field"
import {
  InputGroup,
  InputGroupAddon,
  InputGroupButton,
  InputGroupTextarea,
} from "@/components/ui/input-group"
import {
  Popover,
  PopoverContent,
  PopoverTrigger,
} from "@/components/ui/popover"
import { Spinner } from "@/components/ui/spinner"
import { editMessage, setReaction } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import { cn } from "@/lib/utils"
import type {
  ChatMessage,
  MessageAttachment,
  MessageListResponse,
  MessageUpdate,
  ReactionSummary,
  Session,
} from "@/types/chat"
import { formatChatTime, getInitials } from "./chat-helpers"

const reactionPalette = ["👍", "❤️", "😂", "😮", "😢", "🎉"]
const messageContentMaxLength = 4_000

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

function updateMessageReactions(
  current: InfiniteData<MessageListResponse> | undefined,
  messageId: string,
  reactions: ReactionSummary[]
) {
  if (!current) return current
  return {
    ...current,
    pages: current.pages.map((page) => ({
      ...page,
      items: page.items.map((item) =>
        item.id === messageId ? { ...item, reactions } : item
      ),
    })),
  }
}

function updateMessageContent(
  current: InfiniteData<MessageListResponse> | undefined,
  update: MessageUpdate
) {
  if (!current) return current
  return {
    ...current,
    pages: current.pages.map((page) => ({
      ...page,
      items: page.items.map((item) =>
        item.id === update.messageId
          ? {
              ...item,
              content: update.content,
              updatedAt: update.updatedAt,
            }
          : item
      ),
    })),
  }
}

function optimisticReaction(
  reactions: ReactionSummary[],
  emoji: string,
  selected: boolean,
  session: Session
): ReactionSummary[] {
  const existing = reactions.find((reaction) => reaction.emoji === emoji)
  if (selected) {
    if (existing) {
      return reactions.map((reaction) =>
        reaction.emoji === emoji
          ? {
              ...reaction,
              count: reaction.users.some((user) => user.id === session.userId)
                ? reaction.count
                : reaction.count + 1,
              reactedByCurrentUser: true,
              users: reaction.users.some((user) => user.id === session.userId)
                ? reaction.users
                : [
                    ...reaction.users,
                    { id: session.userId, username: session.username },
                  ],
            }
          : reaction
      )
    }
    return [
      ...reactions,
      {
        emoji,
        count: 1,
        reactedByCurrentUser: true,
        users: [{ id: session.userId, username: session.username }],
      },
    ]
  }

  if (!existing) return reactions
  return reactions.reduce<ReactionSummary[]>((next, reaction) => {
    if (reaction.emoji !== emoji) {
      next.push(reaction)
      return next
    }

    const count = Math.max(0, reaction.count - 1)
    if (count > 0) {
      next.push({
        ...reaction,
        count,
        reactedByCurrentUser: false,
        users: reaction.users.filter((user) => user.id !== session.userId),
      })
    }
    return next
  }, [])
}

function AttachmentView({ attachment }: { attachment: MessageAttachment }) {
  const [previewOpen, setPreviewOpen] = useState(false)
  const isImage = attachment.contentType.startsWith("image/")

  if (!isImage) {
    return (
      <Button
        variant="outline"
        className="h-auto w-full justify-start"
        render={
          <a
            href={attachment.downloadUrl}
            download={attachment.fileName}
            aria-label={`Tải xuống ${attachment.fileName}`}
          />
        }
      >
        <DownloadIcon data-icon="inline-start" />
        <span className="flex min-w-0 flex-col items-start">
          <span className="max-w-56 truncate">{attachment.fileName}</span>
          <span className="text-xs font-normal text-muted-foreground">
            {formatFileSize(attachment.fileSize)}
          </span>
        </span>
      </Button>
    )
  }

  return (
    <>
      <Button
        variant="ghost"
        className="h-auto overflow-hidden p-0"
        aria-label={`Xem ảnh ${attachment.fileName}`}
        data-image-attachment-id={attachment.id}
        onClick={() => setPreviewOpen(true)}
      >
        <img
          src={attachment.downloadUrl}
          alt={attachment.fileName}
          className="max-h-64 max-w-72 rounded-lg object-cover"
          loading="lazy"
        />
      </Button>
      <Dialog open={previewOpen} onOpenChange={setPreviewOpen}>
        <DialogContent className="max-w-3xl">
          <DialogHeader>
            <DialogTitle>{attachment.fileName}</DialogTitle>
            <DialogDescription>
              {formatFileSize(attachment.fileSize)}
            </DialogDescription>
          </DialogHeader>
          <div className="flex max-h-[75svh] items-center justify-center overflow-auto">
            <img
              src={attachment.downloadUrl}
              alt={attachment.fileName}
              className="max-h-[70svh] max-w-full object-contain"
            />
          </div>
        </DialogContent>
      </Dialog>
    </>
  )
}

function MessageEditor({
  draftContent,
  error,
  pending,
  onDraftChange,
  onCancel,
  onSubmit,
}: {
  draftContent: string
  error: string | null
  pending: boolean
  onDraftChange: (content: string) => void
  onCancel: () => void
  onSubmit: () => void
}) {
  return (
    <form
      onSubmit={(event) => {
        event.preventDefault()
        onSubmit()
      }}
    >
      <FieldGroup>
        <Field data-invalid={Boolean(error)}>
          <InputGroup className="w-64 max-w-full">
            <InputGroupTextarea
              aria-label="Chỉnh sửa nội dung tin nhắn"
              aria-invalid={Boolean(error)}
              autoFocus
              rows={3}
              value={draftContent}
              disabled={pending}
              onChange={(event) => onDraftChange(event.target.value)}
              onKeyDown={(event) => {
                if (event.key === "Escape") {
                  event.preventDefault()
                  onCancel()
                }
                if (event.key === "Enter" && (event.ctrlKey || event.metaKey)) {
                  event.preventDefault()
                  onSubmit()
                }
              }}
            />
            <InputGroupAddon
              align="block-end"
              className="justify-between border-t"
            >
              <span>
                {draftContent.length.toLocaleString("vi-VN")} /{" "}
                {messageContentMaxLength.toLocaleString("vi-VN")}
              </span>
              <div className="flex items-center gap-1">
                <InputGroupButton
                  size="sm"
                  onClick={onCancel}
                  disabled={pending}
                >
                  <XIcon data-icon="inline-start" />
                  Hủy
                </InputGroupButton>
                <InputGroupButton
                  type="submit"
                  variant="default"
                  size="sm"
                  disabled={Boolean(error) || pending}
                >
                  {pending ? (
                    <Spinner data-icon="inline-start" />
                  ) : (
                    <CheckIcon data-icon="inline-start" />
                  )}
                  Lưu
                </InputGroupButton>
              </div>
            </InputGroupAddon>
          </InputGroup>
          {error ? <FieldError>{error}</FieldError> : null}
        </Field>
      </FieldGroup>
    </form>
  )
}

function MessageContent({
  message,
  isOwn,
  editing,
  draftContent,
  editError,
  editPending,
  onDraftChange,
  onCancelEdit,
  onSubmitEdit,
}: {
  message: ChatMessage
  isOwn: boolean
  editing: boolean
  draftContent: string
  editError: string | null
  editPending: boolean
  onDraftChange: (content: string) => void
  onCancelEdit: () => void
  onSubmitEdit: () => void
}) {
  const wasEdited =
    new Date(message.updatedAt).getTime() >
    new Date(message.createdAt).getTime()

  return (
    <div
      className={cn(
        "flex min-w-0 flex-col gap-2 rounded-xl px-3 py-2",
        editing
          ? "bg-muted text-foreground"
          : isOwn
            ? "bg-primary text-primary-foreground"
            : "bg-muted"
      )}
    >
      {message.replyTo ? (
        <Button
          variant="ghost"
          className="h-auto min-w-0 flex-col items-start rounded-lg border-l-2 px-2 py-1 text-left opacity-80"
          onClick={() =>
            document
              .getElementById(`message-${message.replyTo?.id}`)
              ?.scrollIntoView({
                behavior: "smooth",
                block: "center",
              })
          }
        >
          <span className="text-xs font-medium">
            {message.replyTo.sender.username}
          </span>
          <span className="max-w-64 truncate text-xs">
            {message.replyTo.content || "Tệp đính kèm"}
          </span>
        </Button>
      ) : null}
      {editing ? (
        <MessageEditor
          draftContent={draftContent}
          error={editError}
          pending={editPending}
          onDraftChange={onDraftChange}
          onCancel={onCancelEdit}
          onSubmit={onSubmitEdit}
        />
      ) : message.content ? (
        <p className="text-sm break-words whitespace-pre-wrap">
          {message.content}
        </p>
      ) : null}
      {message.attachments.length > 0 ? (
        <div className="flex flex-col gap-2">
          {message.attachments.map((attachment) => (
            <AttachmentView key={attachment.id} attachment={attachment} />
          ))}
        </div>
      ) : null}
      <span
        className={cn(
          "self-end text-[0.65rem]",
          isOwn ? "opacity-70" : "text-muted-foreground"
        )}
      >
        {wasEdited ? "Đã chỉnh sửa · " : null}
        {formatChatTime(message.createdAt)}
      </span>
    </div>
  )
}

function MessageReactions({
  reactions,
  pending,
  onToggle,
}: {
  reactions: ReactionSummary[]
  pending: boolean
  onToggle: (emoji: string) => void
}) {
  return (
    <div className="flex flex-wrap items-center gap-1">
      {reactions.map((reaction) => (
        <Button
          key={reaction.emoji}
          variant={reaction.reactedByCurrentUser ? "secondary" : "outline"}
          size="xs"
          title={reaction.users.map((user) => user.username).join(", ")}
          onClick={() => onToggle(reaction.emoji)}
          disabled={pending}
        >
          {reaction.emoji} {reaction.count}
        </Button>
      ))}
      <Popover>
        <PopoverTrigger
          render={
            <Button variant="ghost" size="icon-xs" aria-label="Thả reaction" />
          }
        >
          <SmilePlusIcon />
        </PopoverTrigger>
        <PopoverContent
          className="w-auto flex-row gap-1"
          aria-label="Chọn reaction"
        >
          {reactionPalette.map((emoji) => (
            <Button
              key={emoji}
              variant="ghost"
              size="icon"
              onClick={() => onToggle(emoji)}
              disabled={pending}
            >
              {emoji}
            </Button>
          ))}
        </PopoverContent>
      </Popover>
    </div>
  )
}

export function MessageBubble({
  message,
  session,
  onReply,
}: {
  message: ChatMessage
  session: Session
  onReply: (message: ChatMessage) => void
}) {
  const queryClient = useQueryClient()
  const [editing, setEditing] = useState(false)
  const [draftContent, setDraftContent] = useState(message.content)
  const isOwn = message.sender.id === session.userId
  const editError = !draftContent.trim()
    ? "Nội dung tin nhắn không được để trống."
    : draftContent.length > messageContentMaxLength
      ? `Nội dung không được vượt quá ${messageContentMaxLength.toLocaleString("vi-VN")} ký tự.`
      : null
  const reactionMutation = useMutation({
    mutationFn: setReaction,
    onMutate: async (variables) => {
      const key = queryKeys.messages(message.conversationId)
      await queryClient.cancelQueries({ queryKey: key })
      const previous =
        queryClient.getQueryData<InfiniteData<MessageListResponse>>(key)
      queryClient.setQueryData<InfiniteData<MessageListResponse>>(
        key,
        updateMessageReactions(
          previous,
          message.id,
          optimisticReaction(
            message.reactions,
            variables.emoji,
            variables.selected,
            session
          )
        )
      )
      return { previous }
    },
    onError: (_error, _variables, context) => {
      queryClient.setQueryData(
        queryKeys.messages(message.conversationId),
        context?.previous
      )
      toast.error("Không thể cập nhật reaction.")
    },
    onSuccess: (update) => {
      queryClient.setQueryData<InfiniteData<MessageListResponse>>(
        queryKeys.messages(message.conversationId),
        (current) =>
          updateMessageReactions(current, message.id, update.reactions)
      )
    },
  })
  const editMutation = useMutation({
    mutationFn: editMessage,
    onSuccess: (update) => {
      queryClient.setQueryData<InfiniteData<MessageListResponse>>(
        queryKeys.messages(message.conversationId),
        (current) => updateMessageContent(current, update)
      )
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      setEditing(false)
      toast.success("Đã chỉnh sửa tin nhắn.")
    },
    onError: () => toast.error("Không thể chỉnh sửa tin nhắn."),
  })

  const copyMessage = async () => {
    try {
      await navigator.clipboard.writeText(message.content)
      toast.success("Đã sao chép tin nhắn.")
    } catch {
      toast.error("Không thể sao chép tin nhắn.")
    }
  }

  const toggleReaction = (emoji: string) => {
    const selected = !message.reactions.some(
      (reaction) => reaction.emoji === emoji && reaction.reactedByCurrentUser
    )
    reactionMutation.mutate({
      conversationId: message.conversationId,
      messageId: message.id,
      emoji,
      selected,
    })
  }

  const startEditing = () => {
    editMutation.reset()
    setDraftContent(message.content)
    setEditing(true)
  }

  const cancelEditing = () => {
    if (editMutation.isPending) return
    setDraftContent(message.content)
    setEditing(false)
  }

  const submitEdit = () => {
    const content = draftContent.trim()
    if (editError || editMutation.isPending) return
    if (content === message.content) {
      setEditing(false)
      return
    }
    editMutation.mutate({
      conversationId: message.conversationId,
      messageId: message.id,
      content,
    })
  }

  return (
    <article
      id={`message-${message.id}`}
      className={cn(
        "group flex gap-2",
        isOwn ? "justify-end" : "justify-start"
      )}
    >
      {!isOwn ? (
        <Avatar size="sm">
          <AvatarFallback>
            {getInitials(message.sender.username)}
          </AvatarFallback>
        </Avatar>
      ) : null}
      <div
        className={cn(
          "flex max-w-[85%] flex-col gap-1 md:max-w-[70%]",
          isOwn && "items-end"
        )}
      >
        {!isOwn ? (
          <span className="px-1 text-xs text-muted-foreground">
            {message.sender.username}
          </span>
        ) : null}
        <div className="flex items-start gap-1">
          {isOwn ? (
            <MessageActions
              message={message}
              onCopy={copyMessage}
              onEdit={message.content ? startEditing : undefined}
              onReply={() => onReply(message)}
            />
          ) : null}
          <MessageContent
            message={message}
            isOwn={isOwn}
            editing={editing}
            draftContent={draftContent}
            editError={editError}
            editPending={editMutation.isPending}
            onDraftChange={setDraftContent}
            onCancelEdit={cancelEditing}
            onSubmitEdit={submitEdit}
          />
          {!isOwn ? (
            <MessageActions
              message={message}
              onCopy={copyMessage}
              onReply={() => onReply(message)}
            />
          ) : null}
        </div>

        <MessageReactions
          reactions={message.reactions}
          pending={reactionMutation.isPending}
          onToggle={toggleReaction}
        />
      </div>
    </article>
  )
}

function MessageActions({
  message,
  onCopy,
  onEdit,
  onReply,
}: {
  message: ChatMessage
  onCopy: () => void
  onEdit?: () => void
  onReply: () => void
}) {
  const imageAttachment = message.attachments.find((attachment) =>
    attachment.contentType.startsWith("image/")
  )

  return (
    <DropdownMenu>
      <DropdownMenuTrigger
        render={
          <Button
            variant="ghost"
            size="icon-xs"
            className="opacity-0 group-focus-within:opacity-100 group-hover:opacity-100"
            aria-label="Thao tác tin nhắn"
          />
        }
      >
        <EllipsisIcon />
      </DropdownMenuTrigger>
      <DropdownMenuContent>
        <DropdownMenuGroup>
          <DropdownMenuItem onClick={onReply}>
            <ReplyIcon />
            Trả lời
          </DropdownMenuItem>
          {onEdit ? (
            <DropdownMenuItem onClick={onEdit}>
              <PencilIcon />
              Chỉnh sửa
            </DropdownMenuItem>
          ) : null}
          {message.content ? (
            <DropdownMenuItem onClick={onCopy}>
              <CopyIcon />
              Sao chép
            </DropdownMenuItem>
          ) : null}
          {imageAttachment ? (
            <DropdownMenuItem
              onClick={() =>
                document
                  .querySelector<HTMLButtonElement>(
                    `[data-image-attachment-id="${imageAttachment.id}"]`
                  )
                  ?.click()
              }
            >
              <ImageIcon />
              Xem ảnh
            </DropdownMenuItem>
          ) : null}
        </DropdownMenuGroup>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
