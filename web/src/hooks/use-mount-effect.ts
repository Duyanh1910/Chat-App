import { useEffect } from "react"

export function useMountEffect(effect: () => void | (() => void)): void {
  // Repository-approved wrapper for true mount-only external synchronization.
  // eslint-disable-next-line react-hooks/exhaustive-deps
  useEffect(effect, [])
}
