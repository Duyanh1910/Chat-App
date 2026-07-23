import { proxy } from "valtio"

import { createConversation } from "@/lib/api"
import type { CreateConversationInput } from "@/types/chat"

const state = proxy({
  ui: {
    formOpen: false,
  },
})

export const conversationStore = {
  state,
  create: (input: CreateConversationInput) => createConversation(input),
  openFormForCreate: () => {
    state.ui.formOpen = true
  },
  setFormOpen: (open: boolean) => {
    state.ui.formOpen = open
  },
}
