import { useMutation } from "@tanstack/react-query"
import {
  LogOutIcon,
  MessageCircleMoreIcon,
  PlusIcon,
  ShieldCheckIcon,
} from "lucide-react"
import { useNavigate } from "react-router-dom"
import { toast } from "sonner"

import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { buttonVariants } from "@/components/ui/button-variants"
import { ScrollArea } from "@/components/ui/scroll-area"
import { Separator } from "@/components/ui/separator"
import { Skeleton } from "@/components/ui/skeleton"
import { useRealtimeStatus } from "@/hooks/use-realtime-status"
import { logout } from "@/lib/api"
import { cn } from "@/lib/utils"
import { queryClient } from "@/lib/query-client"
import { conversationStore } from "@/lib/stores/conversation-store"
import type { Conversation, Session } from "@/types/chat"
import {
  formatChatTime,
  getConversationName,
  getInitials,
} from "./chat-helpers"

interface ConversationSidebarProps {
  session: Session
  conversations: Conversation[]
  selectedId?: string
  loading: boolean
  hasNextPage: boolean
  loadingMore: boolean
  onLoadMore: () => void
  className?: string
}

export function ConversationSidebar({
  session,
  conversations,
  selectedId,
  loading,
  hasNextPage,
  loadingMore,
  onLoadMore,
  className,
}: ConversationSidebarProps) {
  const navigate = useNavigate()
  const realtimeStatus = useRealtimeStatus()
  const logoutMutation = useMutation({
    mutationFn: logout,
    onSuccess: () => {
      queryClient.clear()
      navigate("/login", { replace: true })
    },
    onError: () => toast.error("Không thể đăng xuất. Vui lòng thử lại."),
  })

  return (
    <aside className={cn("min-h-0 flex-col border-r bg-muted/20", className)}>
      <div className="flex items-center justify-between px-4 py-3">
        <div className="flex min-w-0 items-center gap-3">
          <Avatar>
            <AvatarFallback>{getInitials(session.username)}</AvatarFallback>
          </Avatar>
          <div className="min-w-0">
            <p className="truncate text-sm font-medium">{session.username}</p>
            <Badge variant="secondary">
              {realtimeStatus === "connected"
                ? "Trực tuyến"
                : realtimeStatus === "connecting"
                  ? "Đang kết nối"
                  : "Ngoại tuyến"}
            </Badge>
          </div>
        </div>
        <div className="flex items-center gap-1">
          {session.roles.includes("Admin") ? (
            <a
              className={buttonVariants({ variant: "ghost", size: "icon" })}
              href="/admin"
              aria-label="Mở trang quản trị"
            >
              <ShieldCheckIcon />
            </a>
          ) : null}
          <Button
            variant="ghost"
            size="icon"
            aria-label="Đăng xuất"
            onClick={() => logoutMutation.mutate()}
            disabled={logoutMutation.isPending}
          >
            <LogOutIcon />
          </Button>
        </div>
      </div>
      <Separator />

      <div className="flex items-center justify-between px-4 py-3">
        <h1 className="font-heading font-medium">Hội thoại</h1>
        <Button size="sm" onClick={conversationStore.openFormForCreate}>
          <PlusIcon data-icon="inline-start" />
          Tạo mới
        </Button>
      </div>

      <ScrollArea className="min-h-0 flex-1">
        <div className="flex flex-col gap-1 p-2">
          {loading
            ? Array.from({ length: 5 }).map((_, index) => (
                <div key={index} className="flex items-center gap-3 p-2">
                  <Skeleton className="size-10 rounded-full" />
                  <div className="flex flex-1 flex-col gap-2">
                    <Skeleton className="h-4 w-2/3" />
                    <Skeleton className="h-3 w-full" />
                  </div>
                </div>
              ))
            : conversations.map((conversation) => {
                const name = getConversationName(conversation, session)
                const preview = conversation.lastMessage
                  ? conversation.lastMessage.content ||
                    (conversation.lastMessage.hasAttachments
                      ? "Đã gửi tệp đính kèm"
                      : "Tin nhắn mới")
                  : "Chưa có tin nhắn"
                const hasUnreadMessage = Boolean(
                  conversation.lastMessage &&
                  conversation.lastMessage.senderId !== session.userId &&
                  conversation.lastReadMessageId !== conversation.lastMessage.id
                )
                return (
                  <Button
                    key={conversation.id}
                    variant={
                      conversation.id === selectedId ? "secondary" : "ghost"
                    }
                    className="h-auto w-full justify-start px-2 py-2"
                    onClick={() => navigate(`/chat/${conversation.id}`)}
                  >
                    <Avatar size="lg">
                      <AvatarFallback>{getInitials(name)}</AvatarFallback>
                    </Avatar>
                    <span className="flex min-w-0 flex-1 flex-col items-start gap-0.5">
                      <span className="flex w-full items-center justify-between gap-2">
                        <span className="truncate">{name}</span>
                        {conversation.lastMessage ? (
                          <span className="flex items-center gap-1">
                            <span className="text-xs font-normal text-muted-foreground">
                              {formatChatTime(
                                conversation.lastMessage.createdAt
                              )}
                            </span>
                            {hasUnreadMessage ? (
                              <Badge variant="default">Mới</Badge>
                            ) : null}
                          </span>
                        ) : null}
                      </span>
                      <span className="w-full truncate text-left text-xs font-normal text-muted-foreground">
                        {preview}
                      </span>
                    </span>
                  </Button>
                )
              })}
          {!loading && conversations.length === 0 ? (
            <div className="flex flex-col items-center gap-2 px-4 py-12 text-center text-muted-foreground">
              <MessageCircleMoreIcon />
              <p className="text-sm">Chưa có hội thoại nào.</p>
            </div>
          ) : null}
          {!loading && hasNextPage ? (
            <Button
              type="button"
              variant="ghost"
              className="mx-2 mt-2"
              onClick={onLoadMore}
              disabled={loadingMore}
            >
              {loadingMore ? "Đang tải..." : "Tải thêm"}
            </Button>
          ) : null}
        </div>
      </ScrollArea>
    </aside>
  )
}
