import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import {
  CrownIcon,
  LogOutIcon,
  MoreHorizontalIcon,
  PencilIcon,
  ShieldCheckIcon,
  Trash2Icon,
  UserMinusIcon,
  UserPlusIcon,
  UsersIcon,
} from "lucide-react"
import { useNavigate } from "react-router-dom"
import { toast } from "sonner"

import {
  Avatar,
  AvatarFallback,
  AvatarGroup,
  AvatarGroupCount,
} from "@/components/ui/avatar"
import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { ScrollArea } from "@/components/ui/scroll-area"
import { Separator } from "@/components/ui/separator"
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
  SheetTrigger,
} from "@/components/ui/sheet"
import {
  ApiProblemError,
  destroyConversation,
  removeConversationMember,
  updateConversationParticipantRole,
} from "@/lib/api"
import {
  removeConversationCache,
  updateConversationCache,
} from "@/lib/conversation-cache"
import { queryKeys } from "@/lib/query-keys"
import type {
  Conversation,
  ConversationParticipant,
  ConversationRole,
  Session,
} from "@/types/chat"
import { AddConversationMemberDialog } from "./add-conversation-member-dialog"
import { getConversationName, getInitials } from "./chat-helpers"
import { ConfirmConversationActionDialog } from "./confirm-conversation-action-dialog"
import { LeaveConversationDialog } from "./leave-conversation-dialog"
import { RenameConversationDialog } from "./rename-conversation-dialog"

const roleLabels: Record<ConversationRole, string> = {
  Owner: "Chủ nhóm",
  Admin: "Quản trị viên",
  Member: "Thành viên",
}

function canRemoveParticipant(
  currentRole: ConversationRole | undefined,
  participant: ConversationParticipant,
  currentUserId: string,
  isSystemAdmin: boolean
): boolean {
  if (participant.id === currentUserId) return false
  if (isSystemAdmin) return true
  if (currentRole === "Owner") return participant.role !== "Owner"
  return currentRole === "Admin" && participant.role === "Member"
}

function ConversationDetailsTrigger({
  participants,
}: {
  participants: ConversationParticipant[]
}) {
  const visibleParticipants = participants.slice(0, 3)

  return (
    <SheetTrigger
      render={
        <Button
          variant="ghost"
          className="h-auto px-2 py-1"
          aria-label="Xem chi tiết hội thoại"
        />
      }
    >
      <AvatarGroup>
        {visibleParticipants.map((participant) => (
          <Avatar key={participant.id} size="sm">
            <AvatarFallback>{getInitials(participant.username)}</AvatarFallback>
          </Avatar>
        ))}
        {participants.length > 3 ? (
          <AvatarGroupCount>+{participants.length - 3}</AvatarGroupCount>
        ) : null}
      </AvatarGroup>
      <UsersIcon />
    </SheetTrigger>
  )
}

function GroupManagementActions({
  onRename,
  onAddMember,
}: {
  onRename: () => void
  onAddMember: () => void
}) {
  return (
    <div className="grid grid-cols-2 gap-2 px-4">
      <Button variant="outline" onClick={onRename}>
        <PencilIcon data-icon="inline-start" />
        Đổi tên
      </Button>
      <Button variant="outline" onClick={onAddMember}>
        <UserPlusIcon data-icon="inline-start" />
        Thêm người
      </Button>
    </div>
  )
}

function ConversationMemberRow({
  participant,
  currentUserId,
  currentRole,
  isOwner,
  isSystemAdmin,
  rolePending,
  removePending,
  onRoleChange,
  onRemove,
}: {
  participant: ConversationParticipant
  currentUserId: string
  currentRole: ConversationRole | undefined
  isOwner: boolean
  isSystemAdmin: boolean
  rolePending: boolean
  removePending: boolean
  onRoleChange: (
    participant: ConversationParticipant,
    role: ConversationRole
  ) => void
  onRemove: (participant: ConversationParticipant) => void
}) {
  const mayRemove = canRemoveParticipant(
    currentRole,
    participant,
    currentUserId,
    isSystemAdmin
  )
  const mayChangeRole =
    (isOwner || isSystemAdmin) && participant.id !== currentUserId

  return (
    <div className="flex items-center gap-3 rounded-lg p-2 hover:bg-muted/50">
      <Avatar>
        <AvatarFallback>{getInitials(participant.username)}</AvatarFallback>
      </Avatar>
      <div className="min-w-0 flex-1">
        <p className="truncate text-sm font-medium">
          {participant.username}
          {participant.id === currentUserId ? " (Bạn)" : ""}
        </p>
        <p className="text-xs text-muted-foreground">
          {roleLabels[participant.role]}
        </p>
      </div>
      {mayChangeRole || mayRemove ? (
        <DropdownMenu>
          <DropdownMenuTrigger
            render={
              <Button
                variant="ghost"
                size="icon-sm"
                aria-label={`Quản lý ${participant.username}`}
                disabled={rolePending || removePending}
              />
            }
          >
            <MoreHorizontalIcon />
          </DropdownMenuTrigger>
          <DropdownMenuContent align="end">
            <DropdownMenuGroup>
              {mayChangeRole ? (
                <>
                  <DropdownMenuItem
                    onClick={() =>
                      onRoleChange(
                        participant,
                        participant.role === "Admin" ? "Member" : "Admin"
                      )
                    }
                  >
                    <ShieldCheckIcon />
                    {participant.role === "Admin"
                      ? "Chuyển thành thành viên"
                      : "Đặt làm quản trị viên"}
                  </DropdownMenuItem>
                  <DropdownMenuItem
                    onClick={() => onRoleChange(participant, "Owner")}
                  >
                    <CrownIcon />
                    Chuyển quyền chủ nhóm
                  </DropdownMenuItem>
                </>
              ) : null}
            </DropdownMenuGroup>
            {mayChangeRole && mayRemove ? <DropdownMenuSeparator /> : null}
            {mayRemove ? (
              <DropdownMenuGroup>
                <DropdownMenuItem
                  variant="destructive"
                  onClick={() => onRemove(participant)}
                >
                  <UserMinusIcon />
                  Xóa khỏi nhóm
                </DropdownMenuItem>
              </DropdownMenuGroup>
            ) : null}
          </DropdownMenuContent>
        </DropdownMenu>
      ) : null}
    </div>
  )
}

function ConversationMembers({
  participants,
  currentUserId,
  currentRole,
  isOwner,
  isSystemAdmin,
  rolePending,
  removePending,
  onRoleChange,
  onRemove,
}: {
  participants: ConversationParticipant[]
  currentUserId: string
  currentRole: ConversationRole | undefined
  isOwner: boolean
  isSystemAdmin: boolean
  rolePending: boolean
  removePending: boolean
  onRoleChange: (
    participant: ConversationParticipant,
    role: ConversationRole
  ) => void
  onRemove: (participant: ConversationParticipant) => void
}) {
  return (
    <div className="flex min-h-0 flex-1 flex-col gap-2">
      <div className="flex items-center justify-between px-4">
        <h3 className="font-medium">Thành viên</h3>
        <Badge variant="secondary">{participants.length}</Badge>
      </div>
      <ScrollArea className="min-h-0 flex-1">
        <div className="flex flex-col gap-1 px-4 pb-4">
          {participants.map((participant) => (
            <ConversationMemberRow
              key={participant.id}
              participant={participant}
              currentUserId={currentUserId}
              currentRole={currentRole}
              isOwner={isOwner}
              isSystemAdmin={isSystemAdmin}
              rolePending={rolePending}
              removePending={removePending}
              onRoleChange={onRoleChange}
              onRemove={onRemove}
            />
          ))}
        </div>
      </ScrollArea>
    </div>
  )
}

function ConversationSheetActions({
  canLeave,
  canDelete,
  deleteLabel,
  onLeave,
  onDelete,
}: {
  canLeave: boolean
  canDelete: boolean
  deleteLabel: string
  onLeave: () => void
  onDelete: () => void
}) {
  return (
    <SheetFooter className="flex-col gap-2 sm:flex-col">
      {canLeave ? (
        <Button variant="destructive" className="w-full" onClick={onLeave}>
          <LogOutIcon data-icon="inline-start" />
          Rời hội thoại
        </Button>
      ) : null}
      {canDelete ? (
        <Button variant="destructive" className="w-full" onClick={onDelete}>
          <Trash2Icon data-icon="inline-start" />
          {deleteLabel}
        </Button>
      ) : null}
    </SheetFooter>
  )
}

export function ConversationDetailsSheet({
  conversation,
  session,
}: {
  conversation: Conversation
  session: Session
}) {
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const [renameOpen, setRenameOpen] = useState(false)
  const [addMemberOpen, setAddMemberOpen] = useState(false)
  const [leaveOpen, setLeaveOpen] = useState(false)
  const [deleteOpen, setDeleteOpen] = useState(false)
  const [removeTarget, setRemoveTarget] =
    useState<ConversationParticipant | null>(null)
  const name = getConversationName(conversation, session)
  const currentParticipant = conversation.participants.find(
    (participant) => participant.id === session.userId
  )
  const isSystemAdmin = session.roles.includes("Admin")
  const canManageGroup =
    conversation.type === "Group" &&
    (isSystemAdmin ||
      currentParticipant?.role === "Owner" ||
      currentParticipant?.role === "Admin")
  const isOwner =
    conversation.type === "Group" && currentParticipant?.role === "Owner"
  const canLeave = currentParticipant !== undefined
  const canDelete = isSystemAdmin || isOwner

  const roleMutation = useMutation({
    mutationFn: updateConversationParticipantRole,
    onSuccess: (_result, variables) => {
      updateConversationCache(queryClient, conversation.id, (current) => ({
        ...current,
        participants: current.participants.map((participant) => {
          if (participant.id === variables.targetUserId) {
            return { ...participant, role: variables.role }
          }
          if (variables.role === "Owner" && participant.id === session.userId) {
            return { ...participant, role: "Admin" }
          }
          return participant
        }),
      }))
      void queryClient.invalidateQueries({
        queryKey: queryKeys.conversation(conversation.id),
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      toast.success(
        variables.role === "Owner"
          ? "Đã chuyển quyền chủ nhóm."
          : "Đã cập nhật vai trò thành viên."
      )
    },
    onError: (error) => {
      toast.error(
        error instanceof ApiProblemError
          ? error.message
          : "Không thể cập nhật vai trò."
      )
    },
  })

  const removeMutation = useMutation({
    mutationFn: removeConversationMember,
    onSuccess: (_result, variables) => {
      const removedName = removeTarget?.username
      updateConversationCache(queryClient, conversation.id, (current) => ({
        ...current,
        participants: current.participants.filter(
          (participant) => participant.id !== variables.targetUserId
        ),
      }))
      void queryClient.invalidateQueries({
        queryKey: queryKeys.conversation(conversation.id),
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      setRemoveTarget(null)
      toast.success(
        removedName
          ? `Đã xóa ${removedName} khỏi nhóm.`
          : "Đã xóa thành viên khỏi nhóm."
      )
    },
    onError: (error) => {
      toast.error(
        error instanceof ApiProblemError
          ? error.message
          : "Không thể xóa thành viên."
      )
    },
  })

  const destroyMutation = useMutation({
    mutationFn: destroyConversation,
    onSuccess: () => {
      removeConversationCache(queryClient, conversation.id)
      setDeleteOpen(false)
      setOpen(false)
      toast.success("Đã xóa hội thoại.")
      navigate("/chat", { replace: true })
    },
    onError: (error) => {
      toast.error(
        error instanceof ApiProblemError ? error.message : "Không thể xóa nhóm."
      )
    },
  })

  return (
    <>
      <Sheet open={open} onOpenChange={setOpen}>
        <ConversationDetailsTrigger participants={conversation.participants} />
        <SheetContent className="sm:max-w-md">
          <SheetHeader>
            <SheetTitle>Chi tiết hội thoại</SheetTitle>
            <SheetDescription>{name}</SheetDescription>
          </SheetHeader>
          <Separator />

          {canManageGroup ? (
            <GroupManagementActions
              onRename={() => setRenameOpen(true)}
              onAddMember={() => setAddMemberOpen(true)}
            />
          ) : null}

          <ConversationMembers
            participants={conversation.participants}
            currentUserId={session.userId}
            currentRole={currentParticipant?.role}
            isOwner={isOwner}
            isSystemAdmin={isSystemAdmin}
            rolePending={roleMutation.isPending}
            removePending={removeMutation.isPending}
            onRoleChange={(participant, role) =>
              roleMutation.mutate({
                conversationId: conversation.id,
                targetUserId: participant.id,
                role,
              })
            }
            onRemove={setRemoveTarget}
          />

          {canLeave || canDelete ? (
            <ConversationSheetActions
              canLeave={canLeave}
              canDelete={canDelete}
              deleteLabel={
                conversation.type === "Group"
                  ? "Xóa nhóm vĩnh viễn"
                  : "Xóa hội thoại vĩnh viễn"
              }
              onLeave={() => setLeaveOpen(true)}
              onDelete={() => setDeleteOpen(true)}
            />
          ) : null}
        </SheetContent>
      </Sheet>

      {canManageGroup ? (
        <>
          <RenameConversationDialog
            key={`rename-${conversation.id}`}
            conversation={conversation}
            open={renameOpen}
            onOpenChange={setRenameOpen}
          />
          <AddConversationMemberDialog
            key={`add-member-${conversation.id}`}
            conversation={conversation}
            open={addMemberOpen}
            onOpenChange={setAddMemberOpen}
          />
        </>
      ) : null}

      {canLeave ? (
        <LeaveConversationDialog
          key={`leave-${conversation.id}`}
          conversation={conversation}
          session={session}
          open={leaveOpen}
          onOpenChange={setLeaveOpen}
          onLeft={() => navigate("/chat", { replace: true })}
        />
      ) : null}

      <ConfirmConversationActionDialog
        open={removeTarget !== null}
        onOpenChange={(nextOpen) => {
          if (!nextOpen) setRemoveTarget(null)
        }}
        title={`Xóa ${removeTarget?.username ?? "thành viên"} khỏi nhóm?`}
        description="Người này sẽ mất quyền truy cập hội thoại cho đến khi được thêm hoặc mời lại."
        confirmLabel="Xóa khỏi nhóm"
        pending={removeMutation.isPending}
        onConfirm={() => {
          if (!removeTarget) return
          removeMutation.mutate({
            conversationId: conversation.id,
            targetUserId: removeTarget.id,
          })
        }}
      />

      <ConfirmConversationActionDialog
        open={deleteOpen}
        onOpenChange={setDeleteOpen}
        title={
          conversation.type === "Group"
            ? "Xóa nhóm vĩnh viễn?"
            : "Xóa hội thoại vĩnh viễn?"
        }
        description="Toàn bộ tin nhắn và tệp đính kèm sẽ bị xóa và không thể khôi phục."
        confirmLabel="Xóa hội thoại"
        pending={destroyMutation.isPending}
        onConfirm={() => destroyMutation.mutate(conversation.id)}
      />
    </>
  )
}
