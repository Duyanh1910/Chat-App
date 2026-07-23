import { useCallback, useMemo, useRef } from "react"
import { useInfiniteQuery, useQueryClient } from "@tanstack/react-query"
import { MessageCircleMoreIcon } from "lucide-react"

import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty"
import { Skeleton } from "@/components/ui/skeleton"
import { useMountEffect } from "@/hooks/use-mount-effect"
import { ApiProblemError, getMessages, markConversationRead } from "@/lib/api"
import {
  removeConversationCache,
  setConversationReadPosition,
} from "@/lib/conversation-cache"
import { queryKeys } from "@/lib/query-keys"
import { realtimeStore } from "@/lib/realtime"
import type { ChatMessage, Session } from "@/types/chat"
import { MessageBubble } from "./message-bubble"

export function MessageTimeline({
  conversationId,
  session,
  onReply,
}: {
  conversationId: string
  session: Session
  onReply: (message: ChatMessage) => void
}) {
  const queryClient = useQueryClient()
  const scrollRef = useRef<HTMLDivElement | null>(null)
  const messagesQuery = useInfiniteQuery({
    queryKey: queryKeys.messages(conversationId),
    queryFn: ({ pageParam }) => getMessages(conversationId, pageParam),
    initialPageParam: null as string | null,
    getNextPageParam: (lastPage) => lastPage.nextCursor ?? undefined,
  })
  const messages = useMemo(
    () =>
      messagesQuery.data
        ? [...messagesQuery.data.pages].reverse().flatMap((page) => page.items)
        : [],
    [messagesQuery.data]
  )

  const setScrollElement = useCallback((element: HTMLDivElement | null) => {
    scrollRef.current = element
    if (element) {
      requestAnimationFrame(() => {
        element.scrollTop = element.scrollHeight
      })
    }
  }, [])

  useMountEffect(() =>
    realtimeStore.subscribeToMessages((message) => {
      if (message.conversationId !== conversationId) return
      if (document.visibilityState === "visible") {
        void markConversationRead(conversationId)
          .then((result) =>
            setConversationReadPosition(
              queryClient,
              conversationId,
              result.lastReadMessageId
            )
          )
          .catch((error: unknown) => {
            if (
              error instanceof ApiProblemError &&
              error.problem.status === 404
            ) {
              removeConversationCache(queryClient, conversationId)
              return
            }

            console.error("Không thể đánh dấu hội thoại đã đọc:", error)
          })
      }
      const element = scrollRef.current
      if (!element) return
      const nearBottom =
        element.scrollHeight - element.scrollTop - element.clientHeight < 160
      if (nearBottom) {
        requestAnimationFrame(() => {
          element.scrollTop = element.scrollHeight
        })
      }
    })
  )

  const handleScroll = async () => {
    const element = scrollRef.current
    if (
      !element ||
      element.scrollTop > 80 ||
      !messagesQuery.hasNextPage ||
      messagesQuery.isFetchingNextPage
    ) {
      return
    }

    const previousHeight = element.scrollHeight
    await messagesQuery.fetchNextPage()
    requestAnimationFrame(() => {
      element.scrollTop += element.scrollHeight - previousHeight
    })
  }

  if (messagesQuery.isPending) {
    return (
      <div className="flex min-h-0 flex-1 flex-col justify-end gap-4 overflow-hidden p-4">
        <Skeleton className="h-16 w-2/3" />
        <Skeleton className="h-20 w-3/4 self-end" />
        <Skeleton className="h-14 w-1/2" />
      </div>
    )
  }

  return (
    <div
      ref={setScrollElement}
      className="min-h-0 flex-1 overflow-y-auto overscroll-contain p-4"
      onScroll={() => void handleScroll()}
    >
      {messages.length === 0 ? (
        <Empty className="h-full border-0">
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <MessageCircleMoreIcon />
            </EmptyMedia>
            <EmptyTitle>Bắt đầu cuộc trò chuyện</EmptyTitle>
            <EmptyDescription>
              Gửi tin nhắn đầu tiên cho hội thoại này.
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
      ) : (
        <div className="flex flex-col gap-4">
          {messagesQuery.isFetchingNextPage ? (
            <Skeleton className="mx-auto h-6 w-32" />
          ) : null}
          {messages.map((message) => (
            <MessageBubble
              key={message.id}
              message={message}
              session={session}
              onReply={onReply}
            />
          ))}
        </div>
      )}
    </div>
  )
}
