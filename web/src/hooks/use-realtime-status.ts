import { useSyncExternalStore } from "react"

import { realtimeStore } from "@/lib/realtime"

export function useRealtimeStatus() {
  return useSyncExternalStore(
    realtimeStore.subscribe,
    realtimeStore.getSnapshot,
    realtimeStore.getSnapshot
  )
}
