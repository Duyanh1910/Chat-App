import { useMemo } from "react"
import { zodResolver } from "@hookform/resolvers/zod"
import { useQueryClient } from "@tanstack/react-query"
import { Controller, useForm } from "react-hook-form"
import { toast } from "sonner"
import { z } from "zod"

import { Button } from "@/components/ui/button"
import {
  Dialog,
  DialogBody,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuGroup,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import {
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field"
import { Spinner } from "@/components/ui/spinner"
import { ApiProblemError, leaveConversation } from "@/lib/api"
import { removeConversationCache } from "@/lib/conversation-cache"
import type { Conversation, Session } from "@/types/chat"

function createLeaveSchema(requiresTransfer: boolean) {
  return z.object({
    transferOwnershipToUserId: requiresTransfer
      ? z.string().min(1, "Vui lòng chọn chủ nhóm mới.")
      : z.string(),
  })
}

type LeaveConversationValues = {
  transferOwnershipToUserId: string
}

export function LeaveConversationDialog({
  conversation,
  session,
  open,
  onOpenChange,
  onLeft,
}: {
  conversation: Conversation
  session: Session
  open: boolean
  onOpenChange: (open: boolean) => void
  onLeft: () => void
}) {
  const queryClient = useQueryClient()
  const currentParticipant = conversation.participants.find(
    (participant) => participant.id === session.userId
  )
  const successors = conversation.participants.filter(
    (participant) => participant.id !== session.userId
  )
  const requiresTransfer =
    conversation.type === "Group" &&
    currentParticipant?.role === "Owner" &&
    successors.length > 0
  const schema = useMemo(
    () => createLeaveSchema(requiresTransfer),
    [requiresTransfer]
  )
  const {
    control,
    handleSubmit,
    formState: { errors, isSubmitting },
  } = useForm<LeaveConversationValues>({
    resolver: zodResolver(schema),
    defaultValues: { transferOwnershipToUserId: "" },
  })

  const onSubmit = async (values: LeaveConversationValues) => {
    try {
      await leaveConversation({
        conversationId: conversation.id,
        transferOwnershipToUserId: values.transferOwnershipToUserId || null,
      })
      removeConversationCache(queryClient, conversation.id)
      toast.success("Bạn đã rời hội thoại.")
      onOpenChange(false)
      onLeft()
    } catch (error) {
      if (error instanceof ApiProblemError) {
        toast.error(error.message)
        return
      }
      console.error("Lỗi rời hội thoại:", error)
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-[43rem] gap-0 overflow-hidden p-0">
        <DialogHeader className="border-b px-6 py-5">
          <DialogTitle>Rời hội thoại?</DialogTitle>
          <DialogDescription>
            Bạn sẽ không còn xem được tin nhắn và tệp trong hội thoại này.
          </DialogDescription>
        </DialogHeader>
        <DialogBody>
          <form id="leave-conversation-form" onSubmit={handleSubmit(onSubmit)}>
            <FieldGroup>
              {requiresTransfer ? (
                <Controller
                  control={control}
                  name="transferOwnershipToUserId"
                  render={({ field }) => {
                    const selected = successors.find(
                      (participant) => participant.id === field.value
                    )
                    return (
                      <Field
                        data-invalid={Boolean(errors.transferOwnershipToUserId)}
                      >
                        <FieldLabel>Chủ nhóm mới</FieldLabel>
                        <DropdownMenu>
                          <DropdownMenuTrigger
                            render={
                              <Button
                                type="button"
                                variant="outline"
                                className="w-full justify-start"
                                aria-invalid={Boolean(
                                  errors.transferOwnershipToUserId
                                )}
                                disabled={isSubmitting}
                              />
                            }
                          >
                            {selected?.username ?? "Chọn một thành viên"}
                          </DropdownMenuTrigger>
                          <DropdownMenuContent className="min-w-(--anchor-width)">
                            <DropdownMenuGroup>
                              <DropdownMenuRadioGroup
                                value={field.value}
                                onValueChange={field.onChange}
                              >
                                {successors.map((participant) => (
                                  <DropdownMenuRadioItem
                                    key={participant.id}
                                    value={participant.id}
                                  >
                                    {participant.username}
                                  </DropdownMenuRadioItem>
                                ))}
                              </DropdownMenuRadioGroup>
                            </DropdownMenuGroup>
                          </DropdownMenuContent>
                        </DropdownMenu>
                        <FieldError
                          errors={[errors.transferOwnershipToUserId]}
                        />
                      </Field>
                    )
                  }}
                />
              ) : (
                <p className="text-sm text-muted-foreground">
                  {conversation.type === "Direct"
                    ? "Hội thoại trực tiếp sẽ bị xóa khỏi danh sách của bạn."
                    : "Bạn có thể được mời lại vào nhóm sau này."}
                </p>
              )}
            </FieldGroup>
          </form>
        </DialogBody>
        <DialogFooter className="m-0 rounded-none border-t px-6 py-4">
          <Button
            type="button"
            variant="outline"
            onClick={() => onOpenChange(false)}
            disabled={isSubmitting}
          >
            Hủy
          </Button>
          <Button
            type="submit"
            form="leave-conversation-form"
            variant="destructive"
            disabled={isSubmitting}
          >
            {isSubmitting ? <Spinner data-icon="inline-start" /> : null}
            {isSubmitting ? "Đang rời..." : "Rời hội thoại"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
