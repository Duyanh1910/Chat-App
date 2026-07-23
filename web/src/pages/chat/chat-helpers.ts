import type { Conversation, Session } from "@/types/chat"

const chatTimeFormatter = new Intl.DateTimeFormat("vi-VN", {
  hour: "2-digit",
  minute: "2-digit",
})

export function getConversationName(
  conversation: Conversation,
  session: Session
): string {
  if (conversation.name) return conversation.name
  return (
    conversation.participants.find(
      (participant) => participant.id !== session.userId
    )?.username ?? "Hội thoại trực tiếp"
  )
}

export function getInitials(value: string): string {
  return value
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((part) => part[0]?.toUpperCase())
    .join("")
}

export function formatChatTime(value: string): string {
  return chatTimeFormatter.format(new Date(value))
}
