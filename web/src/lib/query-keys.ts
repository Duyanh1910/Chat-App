export const queryKeys = {
  session: ["session"] as const,
  conversations: ["conversations"] as const,
  conversation: (id: string) => ["conversation", id] as const,
  conversationAttachments: (conversationId: string) =>
    ["conversation-attachments", conversationId] as const,
  conversationAttachmentsPage: (
    conversationId: string,
    page: number,
    perPage: number
  ) => ["conversation-attachments", conversationId, page, perPage] as const,
  messages: (conversationId: string) => ["messages", conversationId] as const,
  users: (search: string, page: number, perPage: number) =>
    ["users", search, page, perPage] as const,
}
