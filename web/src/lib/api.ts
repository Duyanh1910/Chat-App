import type {
  AddedConversationParticipant,
  ChatMessage,
  Conversation,
  ConversationAttachmentListResponse,
  ConversationListResponse,
  CreateConversationInput,
  CreateInvitationLinkInput,
  ConversationInvitationLink,
  ConversationRole,
  JoinInvitationLinkResult,
  MarkConversationReadResult,
  MessageListResponse,
  MessageUpdate,
  ReactionUpdate,
  RenameConversationResult,
  Session,
  UserListResponse,
} from "@/types/chat"

export interface ProblemDetails {
  status?: number
  title?: string
  detail?: string
  errors?: Record<string, string[]>
}

export class ApiProblemError extends Error {
  readonly problem: ProblemDetails

  constructor(problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? "Yêu cầu không thành công.")
    this.problem = problem
  }
}

export class ValidationProblemError extends ApiProblemError {}

let csrfToken: string | null = null

async function parseProblem(response: Response): Promise<ProblemDetails> {
  try {
    return (await response.json()) as ProblemDetails
  } catch {
    return {
      status: response.status,
      title: response.statusText || "Yêu cầu không thành công.",
    }
  }
}

async function request<T>(
  path: string,
  options: RequestInit = {},
  antiforgery = false
): Promise<T> {
  const headers = new Headers(options.headers)
  if (antiforgery) {
    headers.set("X-CSRF-TOKEN", await getCsrfToken())
  }

  const response = await fetch(path, {
    credentials: "include",
    ...options,
    headers,
  })

  if (!response.ok) {
    if (response.status === 401) csrfToken = null
    const problem = await parseProblem(response)
    const ErrorType = problem.errors ? ValidationProblemError : ApiProblemError
    throw new ErrorType({ status: response.status, ...problem })
  }

  if (response.status === 204) return undefined as T
  return (await response.json()) as T
}

export async function getCsrfToken(): Promise<string> {
  if (csrfToken) return csrfToken
  const result = await request<{ requestToken: string }>("/api/auth/csrf-token")
  csrfToken = result.requestToken
  return result.requestToken
}

export function login(input: {
  email: string
  password: string
  rememberMe: boolean
}): Promise<Session> {
  return request<Session>("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(input),
  })
}

export function getSession(): Promise<Session> {
  return request<Session>("/api/auth/session")
}

export async function logout(): Promise<void> {
  await request<void>("/api/auth/logout", { method: "POST" }, true)
  csrfToken = null
}

export function getConversations(input: {
  page: number
  perPage: number
}): Promise<ConversationListResponse> {
  const params = new URLSearchParams({
    page: String(input.page),
    per_page: String(input.perPage),
  })
  return request<ConversationListResponse>(`/api/conversations?${params}`)
}

export function getConversation(id: string): Promise<Conversation> {
  return request<Conversation>(`/api/conversations/${id}`)
}

export function getConversationAttachments(input: {
  conversationId: string
  page: number
  perPage: number
}): Promise<ConversationAttachmentListResponse> {
  const params = new URLSearchParams({
    page: String(input.page),
    per_page: String(input.perPage),
  })
  return request<ConversationAttachmentListResponse>(
    `/api/conversations/${input.conversationId}/attachments?${params}`
  )
}

export function createConversation(
  input: CreateConversationInput
): Promise<Conversation> {
  return request<Conversation>(
    "/api/conversations",
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(input),
    },
    true
  )
}

export function createInvitationLink(
  input: CreateInvitationLinkInput
): Promise<ConversationInvitationLink> {
  return request<ConversationInvitationLink>(
    `/api/conversations/${input.conversationId}/invitations`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        expiresAt: input.expiresAt,
        maxUses: input.maxUses,
      }),
    },
    true
  )
}

export function joinInvitationLink(
  token: string
): Promise<JoinInvitationLinkResult> {
  return request<JoinInvitationLinkResult>(
    `/api/conversations/invitations/${encodeURIComponent(token)}/join`,
    { method: "POST" },
    true
  )
}

export function renameConversation(input: {
  conversationId: string
  name: string
}): Promise<RenameConversationResult> {
  return request<RenameConversationResult>(
    `/api/conversations/${input.conversationId}`,
    {
      method: "PATCH",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ name: input.name.trim() }),
    },
    true
  )
}

export function addConversationMember(input: {
  conversationId: string
  userId: string
}): Promise<AddedConversationParticipant> {
  return request<AddedConversationParticipant>(
    `/api/conversations/${input.conversationId}/participants`,
    {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ userId: input.userId }),
    },
    true
  )
}

export function updateConversationParticipantRole(input: {
  conversationId: string
  targetUserId: string
  role: ConversationRole
}): Promise<void> {
  return request<void>(
    `/api/conversations/${input.conversationId}/participants/${input.targetUserId}/role`,
    {
      method: "PATCH",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ role: input.role }),
    },
    true
  )
}

export function removeConversationMember(input: {
  conversationId: string
  targetUserId: string
}): Promise<void> {
  return request<void>(
    `/api/conversations/${input.conversationId}/participants/${input.targetUserId}`,
    { method: "DELETE" },
    true
  )
}

export function leaveConversation(input: {
  conversationId: string
  transferOwnershipToUserId: string | null
}): Promise<void> {
  const params = new URLSearchParams()
  if (input.transferOwnershipToUserId) {
    params.set("transferOwnershipToUserId", input.transferOwnershipToUserId)
  }
  const query = params.size > 0 ? `?${params}` : ""
  return request<void>(
    `/api/conversations/${input.conversationId}/participants/me${query}`,
    { method: "DELETE" },
    true
  )
}

export function destroyConversation(conversationId: string): Promise<void> {
  return request<void>(
    `/api/conversations/${conversationId}`,
    { method: "DELETE" },
    true
  )
}

export function markConversationRead(
  conversationId: string
): Promise<MarkConversationReadResult> {
  return request<MarkConversationReadResult>(
    `/api/conversations/${conversationId}/read`,
    { method: "PUT" },
    true
  )
}

export function getUsers(input: {
  search: string
  page: number
  perPage: number
}): Promise<UserListResponse> {
  const params = new URLSearchParams({
    search: input.search,
    page: String(input.page),
    per_page: String(input.perPage),
  })
  return request<UserListResponse>(`/api/users?${params}`)
}

export function getMessages(
  conversationId: string,
  cursor: string | null
): Promise<MessageListResponse> {
  const params = new URLSearchParams({ limit: "30" })
  if (cursor) params.set("cursor", cursor)
  return request<MessageListResponse>(
    `/api/conversations/${conversationId}/messages?${params}`
  )
}

export function sendMessage(input: {
  conversationId: string
  content: string
  replyToMessageId: string | null
  attachments: File[]
}): Promise<ChatMessage> {
  const body = new FormData()
  if (input.content.trim()) body.set("content", input.content.trim())
  if (input.replyToMessageId)
    body.set("replyToMessageId", input.replyToMessageId)
  input.attachments.forEach((file) => body.append("attachments", file))
  return request<ChatMessage>(
    `/api/conversations/${input.conversationId}/messages`,
    { method: "POST", body },
    true
  )
}

export function editMessage(input: {
  conversationId: string
  messageId: string
  content: string
}): Promise<MessageUpdate> {
  return request<MessageUpdate>(
    `/api/conversations/${input.conversationId}/messages/${input.messageId}`,
    {
      method: "PATCH",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ content: input.content.trim() }),
    },
    true
  )
}

export function setReaction(input: {
  conversationId: string
  messageId: string
  emoji: string
  selected: boolean
}): Promise<ReactionUpdate> {
  return request<ReactionUpdate>(
    `/api/conversations/${input.conversationId}/messages/${input.messageId}/reactions/${encodeURIComponent(input.emoji)}`,
    { method: input.selected ? "PUT" : "DELETE" },
    true
  )
}
