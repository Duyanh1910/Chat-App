import { useInfiniteQuery } from "@tanstack/react-query"
import { MessageCircleMoreIcon } from "lucide-react"
import { Navigate, useNavigate, useParams } from "react-router-dom"
import { useSnapshot } from "valtio"

import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty"
import { Button } from "@/components/ui/button"
import { useMountEffect } from "@/hooks/use-mount-effect"
import { getConversations } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import { conversationStore } from "@/lib/stores/conversation-store"
import { cn } from "@/lib/utils"
import type { Session } from "@/types/chat"
import { ConversationPanel } from "./conversation-panel"
import { ConversationSidebar } from "./conversation-sidebar"
import { CreateConversationDialog } from "./create-conversation-dialog"

const conversationPageSize = 20

export function ChatPage({ session }: { session: Session }) {
  const navigate = useNavigate()
  const { conversationId } = useParams()
  const storeSnapshot = useSnapshot(conversationStore.state)
  const conversationsQuery = useInfiniteQuery({
    queryKey: queryKeys.conversations,
    queryFn: ({ pageParam }) =>
      getConversations({ page: pageParam, perPage: conversationPageSize }),
    initialPageParam: 1,
    getNextPageParam: (lastPage) =>
      lastPage.has_next ? lastPage.page + 1 : undefined,
  })

  useMountEffect(() => {
    conversationStore.setFormOpen(false)
  })

  const conversations =
    conversationsQuery.data?.pages.flatMap((page) => page.items) ?? []

  if (!conversationId && conversations.length > 0) {
    return <Navigate to={`/chat/${conversations[0].id}`} replace />
  }

  return (
    <main className="flex h-svh min-h-0 overflow-hidden bg-background">
      <ConversationSidebar
        session={session}
        conversations={conversations}
        selectedId={conversationId}
        loading={conversationsQuery.isPending}
        hasNextPage={conversationsQuery.hasNextPage}
        loadingMore={conversationsQuery.isFetchingNextPage}
        onLoadMore={() => void conversationsQuery.fetchNextPage()}
        className={cn(
          conversationId ? "hidden md:flex md:w-80" : "flex w-full md:w-80"
        )}
      />

      <div
        className={cn(
          "min-h-0 flex-1",
          conversationId ? "flex" : "hidden md:flex"
        )}
      >
        {conversationId && conversationsQuery.isSuccess ? (
          <ConversationPanel
            key={conversationId}
            conversationId={conversationId}
            session={session}
          />
        ) : conversationId ? (
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <MessageCircleMoreIcon />
              </EmptyMedia>
              <EmptyTitle>
                {conversationsQuery.isError
                  ? "Không tải được hội thoại"
                  : "Đang tải hội thoại"}
              </EmptyTitle>
              <EmptyDescription>
                {conversationsQuery.isError
                  ? "Không thể tải danh sách hội thoại. Vui lòng thử lại."
                  : "Đang kiểm tra quyền truy cập của bạn."}
              </EmptyDescription>
            </EmptyHeader>
          </Empty>
        ) : (
          <Empty>
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <MessageCircleMoreIcon />
              </EmptyMedia>
              <EmptyTitle>Chọn một hội thoại</EmptyTitle>
              <EmptyDescription>
                Chọn hội thoại ở thanh bên hoặc bắt đầu một cuộc trò chuyện mới.
              </EmptyDescription>
            </EmptyHeader>
            <EmptyContent>
              <Button onClick={conversationStore.openFormForCreate}>
                Tạo hội thoại
              </Button>
            </EmptyContent>
          </Empty>
        )}
      </div>

      <CreateConversationDialog
        key="create-conversation"
        open={storeSnapshot.ui.formOpen}
        onOpenChange={conversationStore.setFormOpen}
        onSaved={(conversation) => navigate(`/chat/${conversation.id}`)}
      />
    </main>
  )
}
