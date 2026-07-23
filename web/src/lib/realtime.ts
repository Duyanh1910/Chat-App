import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr"
import type { InfiniteData } from "@tanstack/react-query"

import { removeConversationCache } from "@/lib/conversation-cache"
import { queryClient } from "@/lib/query-client"
import { queryKeys } from "@/lib/query-keys"
import type {
  ChatMessage,
  MessageListResponse,
  MessageUpdate,
  ReactionUpdate,
  Session,
} from "@/types/chat"

type RealtimeStatus = "disconnected" | "connecting" | "connected"
type Listener = () => void
type MessageListener = (message: ChatMessage) => void

let status: RealtimeStatus = "disconnected"
const listeners = new Set<Listener>()
const messageListeners = new Set<MessageListener>()
const joinedConversations = new Set<string>()
let startPromise: Promise<void> | null = null

const connection = new HubConnectionBuilder()
  .withUrl("/hubs/chat")
  .withAutomaticReconnect()
  .configureLogging(LogLevel.Warning)
  .build()

function setStatus(next: RealtimeStatus): void {
  status = next
  listeners.forEach((listener) => listener())
}

connection.onreconnecting(() => setStatus("connecting"))
connection.onreconnected(async () => {
  setStatus("connected")
  const results = await Promise.allSettled(
    [...joinedConversations].map((conversationId) =>
      invokeJoinConversation(conversationId)
    )
  )
  results.forEach((result) => {
    if (result.status === "rejected") {
      console.error("Không thể tham gia lại hội thoại realtime:", result.reason)
    }
  })
})
connection.onclose(() => setStatus("disconnected"))

connection.on("MessageReceived", (message: ChatMessage) => {
  queryClient.setQueryData<InfiniteData<MessageListResponse>>(
    queryKeys.messages(message.conversationId),
    (current) => {
      if (
        !current ||
        current.pages.some((page) =>
          page.items.some((item) => item.id === message.id)
        )
      ) {
        return current
      }

      const pages = current.pages.map((page, index) =>
        index === 0 ? { ...page, items: [...page.items, message] } : page
      )
      return { ...current, pages }
    }
  )
  void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
  if (message.attachments.length > 0) {
    void queryClient.invalidateQueries({
      queryKey: queryKeys.conversationAttachments(message.conversationId),
    })
  }
  messageListeners.forEach((listener) => listener(message))
})

connection.on("MessageUpdated", (update: MessageUpdate) => {
  queryClient.setQueryData<InfiniteData<MessageListResponse>>(
    queryKeys.messages(update.conversationId),
    (current) => {
      if (!current) return current
      return {
        ...current,
        pages: current.pages.map((page) => ({
          ...page,
          items: page.items.map((message) =>
            message.id === update.messageId
              ? {
                  ...message,
                  content: update.content,
                  updatedAt: update.updatedAt,
                }
              : message
          ),
        })),
      }
    }
  )
  void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
})

connection.on("ReactionUpdated", (update: ReactionUpdate) => {
  const session = queryClient.getQueryData<Session>(queryKeys.session)
  queryClient.setQueriesData<InfiniteData<MessageListResponse>>(
    { queryKey: ["messages"] },
    (current) => {
      if (!current) return current
      const reactions = update.reactions.map((reaction) => ({
        ...reaction,
        reactedByCurrentUser:
          session !== undefined &&
          reaction.users.some((user) => user.id === session.userId),
      }))
      return {
        ...current,
        pages: current.pages.map((page) => ({
          ...page,
          items: page.items.map((message) =>
            message.id === update.messageId
              ? { ...message, reactions }
              : message
          ),
        })),
      }
    }
  )
})

async function connect(): Promise<void> {
  if (connection.state === HubConnectionState.Connected) return
  if (startPromise) return startPromise
  if (connection.state !== HubConnectionState.Disconnected) return
  startPromise = (async () => {
    setStatus("connecting")
    try {
      await connection.start()
      setStatus("connected")
    } catch (error) {
      setStatus("disconnected")
      console.error("Không thể kết nối realtime:", error)
    } finally {
      startPromise = null
    }
  })()
  return startPromise
}

function forgetConversation(conversationId: string): void {
  joinedConversations.delete(conversationId)
  removeConversationCache(queryClient, conversationId)
}

async function invokeJoinConversation(
  conversationId: string
): Promise<boolean> {
  const joined = await connection.invoke<boolean>(
    "JoinConversation",
    conversationId
  )
  if (!joined) forgetConversation(conversationId)
  return joined
}

async function joinConversation(
  conversationId: string
): Promise<boolean | undefined> {
  joinedConversations.add(conversationId)
  await connect()
  if (connection.state === HubConnectionState.Connected) {
    return invokeJoinConversation(conversationId)
  }
}

async function leaveConversation(conversationId: string): Promise<void> {
  joinedConversations.delete(conversationId)
  if (connection.state === HubConnectionState.Connected) {
    await connection.invoke("LeaveConversation", conversationId)
  }
}

export const realtimeStore = {
  connect,
  joinConversation,
  leaveConversation,
  subscribe(listener: Listener) {
    listeners.add(listener)
    return () => {
      listeners.delete(listener)
    }
  },
  getSnapshot: () => status,
  subscribeToMessages(listener: MessageListener) {
    messageListeners.add(listener)
    return () => {
      messageListeners.delete(listener)
    }
  },
}
