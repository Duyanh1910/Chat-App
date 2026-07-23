import { useState } from "react"
import { ArrowLeftIcon, LinkIcon } from "lucide-react"
import { useNavigate } from "react-router-dom"

import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import { Button } from "@/components/ui/button"
import type { Conversation, Session } from "@/types/chat"
import { getConversationName, getInitials } from "./chat-helpers"
import { ConversationAttachmentsSheet } from "./conversation-attachments-sheet"
import { ConversationDetailsSheet } from "./conversation-details-sheet"
import { CreateInvitationLinkDialog } from "./create-invitation-link-dialog"

export function ConversationHeader({
  conversation,
  session,
  canAccessMessages = true,
}: {
  conversation: Conversation
  session: Session
  canAccessMessages?: boolean
}) {
  const navigate = useNavigate()
  const [invitationDialogOpen, setInvitationDialogOpen] = useState(false)
  const name = getConversationName(conversation, session)
  const currentParticipant = conversation.participants.find(
    (participant) => participant.id === session.userId
  )
  const isSystemAdmin = session.roles.includes("Admin")
  const canCreateInvitation =
    conversation.type === "Group" &&
    (isSystemAdmin ||
      currentParticipant?.role === "Owner" ||
      currentParticipant?.role === "Admin")

  return (
    <header className="flex h-16 items-center justify-between border-b px-4">
      <div className="flex min-w-0 items-center gap-3">
        <Button
          className="md:hidden"
          variant="ghost"
          size="icon"
          aria-label="Quay lại danh sách hội thoại"
          onClick={() => navigate("/chat")}
        >
          <ArrowLeftIcon />
        </Button>
        <Avatar>
          <AvatarFallback>{getInitials(name)}</AvatarFallback>
        </Avatar>
        <div className="min-w-0">
          <h2 className="truncate font-heading font-medium">{name}</h2>
          <p className="text-xs text-muted-foreground">
            {conversation.participants.length} thành viên
          </p>
        </div>
      </div>

      <div className="flex items-center gap-1">
        {canCreateInvitation ? (
          <Button
            variant="ghost"
            size="icon"
            aria-label="Tạo liên kết mời"
            onClick={() => setInvitationDialogOpen(true)}
          >
            <LinkIcon />
          </Button>
        ) : null}
        {canAccessMessages ? (
          <ConversationAttachmentsSheet conversationId={conversation.id} />
        ) : null}
        <ConversationDetailsSheet
          conversation={conversation}
          session={session}
        />
      </div>

      {canCreateInvitation ? (
        <CreateInvitationLinkDialog
          key={conversation.id}
          conversationId={conversation.id}
          open={invitationDialogOpen}
          onOpenChange={setInvitationDialogOpen}
        />
      ) : null}
    </header>
  )
}
