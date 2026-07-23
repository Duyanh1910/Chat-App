import { useCallback, useMemo, useState } from "react"
import { zodResolver } from "@hookform/resolvers/zod"
import { useQueryClient } from "@tanstack/react-query"
import { useForm, useWatch } from "react-hook-form"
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
  Field,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field"
import { Spinner } from "@/components/ui/spinner"
import {
  addConversationMember,
  ApiProblemError,
  ValidationProblemError,
} from "@/lib/api"
import { updateConversationCache } from "@/lib/conversation-cache"
import { queryKeys } from "@/lib/query-keys"
import type { Conversation } from "@/types/chat"
import { UserSelectionTable } from "./user-selection-table"

const addMemberSchema = z.object({
  participantIds: z
    .array(z.string())
    .length(1, "Vui lòng chọn một user để thêm vào nhóm."),
})

type AddMemberValues = z.infer<typeof addMemberSchema>

export function AddConversationMemberDialog({
  conversation,
  open,
  onOpenChange,
}: {
  conversation: Conversation
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const queryClient = useQueryClient()
  const [search, setSearch] = useState("")
  const [page, setPage] = useState(1)
  const disabledIds = useMemo(
    () => conversation.participants.map((participant) => participant.id),
    [conversation.participants]
  )
  const {
    control,
    handleSubmit,
    reset,
    setError,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<AddMemberValues>({
    resolver: zodResolver(addMemberSchema),
    defaultValues: { participantIds: [] },
  })
  const participantIds = useWatch({ control, name: "participantIds" })

  const handleOpenChange = (nextOpen: boolean) => {
    if (!nextOpen && isSubmitting) return
    if (!nextOpen) {
      reset()
      setSearch("")
      setPage(1)
    }
    onOpenChange(nextOpen)
  }

  const handleSelectionChange = useCallback(
    (ids: string[]) =>
      setValue("participantIds", ids, { shouldValidate: true }),
    [setValue]
  )

  const handleSearchChange = useCallback((value: string) => {
    setSearch(value)
    setPage(1)
  }, [])

  const onSubmit = async (values: AddMemberValues) => {
    try {
      const participant = await addConversationMember({
        conversationId: conversation.id,
        userId: values.participantIds[0],
      })
      updateConversationCache(queryClient, conversation.id, (current) => ({
        ...current,
        participants: current.participants.some(
          (currentParticipant) => currentParticipant.id === participant.id
        )
          ? current.participants
          : [...current.participants, participant],
      }))
      void queryClient.invalidateQueries({
        queryKey: queryKeys.conversation(conversation.id),
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      toast.success(`Đã thêm ${participant.username} vào nhóm.`)
      reset()
      onOpenChange(false)
    } catch (error) {
      if (error instanceof ValidationProblemError && error.problem.errors) {
        const message = error.problem.errors.UserId?.[0]
        if (message) setError("participantIds", { message })
        return
      }
      if (error instanceof ApiProblemError) {
        toast.error(error.message)
        return
      }
      console.error("Lỗi thêm thành viên:", error)
    }
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-h-[90svh] max-w-3xl gap-0 overflow-hidden p-0">
        <DialogHeader className="border-b px-6 py-5">
          <DialogTitle>Thêm thành viên</DialogTitle>
          <DialogDescription>
            Tìm và chọn một user chưa có trong nhóm để thêm vào hội thoại.
          </DialogDescription>
        </DialogHeader>
        <DialogBody>
          <form id="add-member-form" onSubmit={handleSubmit(onSubmit)}>
            <FieldGroup>
              <Field data-invalid={Boolean(errors.participantIds)}>
                <FieldLabel>Chọn user</FieldLabel>
                <UserSelectionTable
                  conversationType="Direct"
                  selectedIds={participantIds}
                  onSelectionChange={handleSelectionChange}
                  search={search}
                  onSearchChange={handleSearchChange}
                  page={page}
                  onPageChange={setPage}
                  disabledIds={disabledIds}
                />
                <FieldError errors={[errors.participantIds]} />
              </Field>
            </FieldGroup>
          </form>
        </DialogBody>
        <DialogFooter className="m-0 rounded-none border-t px-6 py-4">
          <Button
            type="button"
            variant="outline"
            onClick={() => handleOpenChange(false)}
            disabled={isSubmitting}
          >
            Hủy
          </Button>
          <Button type="submit" form="add-member-form" disabled={isSubmitting}>
            {isSubmitting ? <Spinner data-icon="inline-start" /> : null}
            {isSubmitting ? "Đang thêm..." : "Thêm thành viên"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
