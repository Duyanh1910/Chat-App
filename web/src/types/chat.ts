export type ConversationType = "Direct" | "Group"
export type ConversationRole = "Owner" | "Admin" | "Member"
export type InvitationStatus = "Open" | "Cancelled" | "Expired"
export type MessageType = "Text" | "Image" | "File"

export interface Session {
  userId: string
  username: string
  email: string
  roles: string[]
  expiresAt: string
}

export interface UserSummary {
  id: string
  username: string
}

export interface UserListItem extends UserSummary {
  email: string
}

export interface PaginatedResponse<T> {
  items: T[]
  page: number
  per_page: number
  total: number
  has_next: boolean
}

export type UserListResponse = PaginatedResponse<UserListItem>

export interface ConversationParticipant extends UserSummary {
  role: ConversationRole
}

export interface AddedConversationParticipant extends ConversationParticipant {
  joinedAt: string
}

export interface ConversationLastMessage {
  id: string
  senderId: string
  senderUsername: string
  content: string
  type: MessageType
  hasAttachments: boolean
  createdAt: string
}

export interface Conversation {
  id: string
  name: string | null
  type: ConversationType
  creatorId: string
  participants: ConversationParticipant[]
  lastMessage: ConversationLastMessage | null
  lastReadMessageId: string | null
  createdAt: string
  updatedAt: string
}

export interface MessageAttachment {
  id: string
  fileName: string
  contentType: string
  fileSize: number
  downloadUrl: string
}

export interface ConversationAttachment extends MessageAttachment {
  messageId: string
  createdAt: string
}

export type ConversationListResponse = PaginatedResponse<Conversation>

export type ConversationAttachmentListResponse =
  PaginatedResponse<ConversationAttachment>

export interface ReplyPreview {
  id: string
  sender: UserSummary
  content: string
  type: MessageType
}

export interface ReactionSummary {
  emoji: string
  count: number
  reactedByCurrentUser: boolean
  users: UserSummary[]
}

export interface ChatMessage {
  id: string
  conversationId: string
  sender: UserSummary
  content: string
  type: MessageType
  replyTo: ReplyPreview | null
  attachments: MessageAttachment[]
  reactions: ReactionSummary[]
  createdAt: string
  updatedAt: string
}

export interface MessageListResponse {
  items: ChatMessage[]
  nextCursor: string | null
}

export interface ReactionUpdate {
  messageId: string
  reactions: ReactionSummary[]
}

export interface MessageUpdate {
  conversationId: string
  messageId: string
  userId: string
  content: string
  updatedAt: string
}

export interface CreateConversationInput {
  type: ConversationType
  name: string | null
  participantIds: string[]
}

export interface CreateInvitationLinkInput {
  conversationId: string
  expiresAt: string | null
  maxUses: number | null
}

export interface ConversationInvitationLink {
  id: string
  conversationId: string
  invitedByUserId: string
  token: string
  invitationUrl: string
  status: InvitationStatus
  expiresAt: string
  maxUses: number | null
  usesCount: number
  createdAt: string
}

export interface JoinInvitationLinkResult {
  conversationId: string
  userId: string
  role: ConversationRole
  joinedAt: string
}

export interface RenameConversationResult {
  conversationId: string
  name: string
  updatedAt: string
}

export interface MarkConversationReadResult {
  conversationId: string
  lastReadMessageId: string | null
}
