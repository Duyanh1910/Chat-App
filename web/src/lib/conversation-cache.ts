import type { InfiniteData, QueryClient } from "@tanstack/react-query"

import { queryKeys } from "@/lib/query-keys"
import type { Conversation, ConversationListResponse } from "@/types/chat"

type ConversationPages = InfiniteData<ConversationListResponse>

export function updateConversationCache(
  queryClient: QueryClient,
  conversationId: string,
  updater: (conversation: Conversation) => Conversation
): void {
  queryClient.setQueryData<Conversation>(
    queryKeys.conversation(conversationId),
    (current) => (current ? updater(current) : current)
  )
  queryClient.setQueryData<ConversationPages>(
    queryKeys.conversations,
    (current) =>
      current
        ? {
            ...current,
            pages: current.pages.map((page) => ({
              ...page,
              items: page.items.map((conversation) =>
                conversation.id === conversationId
                  ? updater(conversation)
                  : conversation
              ),
            })),
          }
        : current
  )
}

export function removeConversationCache(
  queryClient: QueryClient,
  conversationId: string
): void {
  removeConversationFromList(queryClient, conversationId)
  queryClient.removeQueries({
    queryKey: queryKeys.conversation(conversationId),
    exact: true,
  })
  queryClient.removeQueries({ queryKey: queryKeys.messages(conversationId) })
  queryClient.removeQueries({
    queryKey: queryKeys.conversationAttachments(conversationId),
  })
}

export function removeConversationFromList(
  queryClient: QueryClient,
  conversationId: string
): void {
  queryClient.setQueryData<ConversationPages>(
    queryKeys.conversations,
    (current) => {
      if (!current) return current
      const containsConversation = current.pages.some((page) =>
        page.items.some((conversation) => conversation.id === conversationId)
      )
      if (!containsConversation) return current

      return {
        ...current,
        pages: current.pages.map((page) => {
          const total = Math.max(0, page.total - 1)
          return {
            ...page,
            items: page.items.filter(
              (conversation) => conversation.id !== conversationId
            ),
            total,
            has_next: page.page * page.per_page < total,
          }
        }),
      }
    }
  )
}

export function setConversationReadPosition(
  queryClient: QueryClient,
  conversationId: string,
  lastReadMessageId: string | null
): void {
  updateConversationCache(queryClient, conversationId, (conversation) => ({
    ...conversation,
    lastReadMessageId,
  }))
}
