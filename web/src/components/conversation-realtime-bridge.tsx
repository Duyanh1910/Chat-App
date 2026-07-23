import { useMountEffect } from "@/hooks/use-mount-effect"
import { realtimeStore } from "@/lib/realtime"

export function ConversationRealtimeBridge({
  conversationId,
}: {
  conversationId: string
}) {
  useMountEffect(() => {
    let active = true
    void realtimeStore
      .joinConversation(conversationId)
      .catch((error: unknown) => {
        if (active)
          console.error("Không thể tham gia hội thoại realtime:", error)
      })

    return () => {
      active = false
      void realtimeStore.leaveConversation(conversationId)
    }
  })

  return null
}
