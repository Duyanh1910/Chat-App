import { useState } from "react"
import { useQuery, useQueryClient } from "@tanstack/react-query"
import { MessageCircleOffIcon } from "lucide-react"

import { ConversationRealtimeBridge } from "@/components/conversation-realtime-bridge"
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty"
import { Skeleton } from "@/components/ui/skeleton"
import { useMountEffect } from "@/hooks/use-mount-effect"
import {
  ApiProblemError,
  getConversation,
  markConversationRead,
} from "@/lib/api"
import {
  removeConversationCache,
  removeConversationFromList,
  setConversationReadPosition,
} from "@/lib/conversation-cache"
import { queryKeys } from "@/lib/query-keys"
import type { ChatMessage, Conversation, Session } from "@/types/chat"
import { ConversationHeader } from "./conversation-header"
import { MessageComposer } from "./message-composer"
import { MessageTimeline } from "./message-timeline"

export function ConversationPanel({
  conversationId,
  session,
}: {
  conversationId: string
  session: Session
}) {
  const queryClient = useQueryClient()
  const conversationQuery = useQuery({
    queryKey: queryKeys.conversation(conversationId),
    queryFn: async () => {
      try {
        return await getConversation(conversationId)
      } catch (error) {
        if (error instanceof ApiProblemError && error.problem.status === 404) {
          removeConversationFromList(queryClient, conversationId)
        }
        throw error
      }
    },
    staleTime: 0,
    refetchOnMount: "always",
  })

  if (
    conversationQuery.isPending ||
    (!conversationQuery.isFetchedAfterMount && conversationQuery.isFetching)
  ) {
    return (
      <section className="flex min-h-0 flex-1 flex-col">
        <div className="flex h-16 items-center gap-3 border-b px-4">
          <Skeleton className="size-9 rounded-full" />
          <Skeleton className="h-5 w-48" />
        </div>
        <div className="flex flex-1 flex-col justify-end gap-4 p-4">
          <Skeleton className="h-16 w-2/3" />
          <Skeleton className="h-16 w-1/2 self-end" />
        </div>
      </section>
    )
  }

  if (conversationQuery.isError) {
    return (
      <Empty>
        <EmptyHeader>
          <EmptyMedia variant="icon">
            <MessageCircleOffIcon />
          </EmptyMedia>
          <EmptyTitle>Không mở được hội thoại</EmptyTitle>
          <EmptyDescription>
            Hội thoại không tồn tại hoặc bạn không còn quyền truy cập.
          </EmptyDescription>
        </EmptyHeader>
      </Empty>
    )
  }

  return (
    <ConversationContent
      conversation={conversationQuery.data}
      session={session}
    />
  )
}

function ConversationContent({
  conversation,
  session,
}: {
  conversation: Conversation
  session: Session
}) {
  const isParticipant = conversation.participants.some(
    (participant) => participant.id === session.userId
  )

  if (!isParticipant) {
    return (
      <section className="flex min-h-0 flex-1 flex-col bg-background">
        <ConversationHeader
          conversation={conversation}
          session={session}
          canAccessMessages={false}
        />
        <Empty>
          <EmptyHeader>
            <EmptyMedia variant="icon">
              <MessageCircleOffIcon />
            </EmptyMedia>
            <EmptyTitle>Chế độ quản trị</EmptyTitle>
            <EmptyDescription>
              Bạn có thể quản lý thông tin hội thoại, nhưng phải là thành viên
              mới có thể xem, gửi hoặc đánh dấu tin nhắn đã đọc.
            </EmptyDescription>
          </EmptyHeader>
        </Empty>
      </section>
    )
  }

  return (
    <ParticipantConversationContent
      conversation={conversation}
      session={session}
    />
  )
}

function ParticipantConversationContent({
  conversation,
  session,
}: {
  conversation: Conversation
  session: Session
}) {
  const queryClient = useQueryClient()
  const [replyTo, setReplyTo] = useState<ChatMessage | null>(null)

  useMountEffect(() => {
    void markConversationRead(conversation.id)
      .then((result) =>
        setConversationReadPosition(
          queryClient,
          conversation.id,
          result.lastReadMessageId
        )
      )
      .catch((error: unknown) => {
        if (error instanceof ApiProblemError && error.problem.status === 404) {
          removeConversationCache(queryClient, conversation.id)
          return
        }

        console.error("Không thể đánh dấu hội thoại đã đọc:", error)
      })
  })

  return (
    <section className="flex min-h-0 flex-1 flex-col bg-background">
      <ConversationRealtimeBridge
        key={conversation.id}
        conversationId={conversation.id}
      />
      <ConversationHeader conversation={conversation} session={session} />
      <MessageTimeline
        conversationId={conversation.id}
        session={session}
        onReply={setReplyTo}
      />
      <MessageComposer
        conversationId={conversation.id}
        replyTo={replyTo}
        onCancelReply={() => setReplyTo(null)}
      />
    </section>
  )
}
