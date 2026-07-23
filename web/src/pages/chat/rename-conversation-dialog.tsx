import { zodResolver } from "@hookform/resolvers/zod"
import { useQueryClient } from "@tanstack/react-query"
import { useForm } from "react-hook-form"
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
import { Input } from "@/components/ui/input"
import { Spinner } from "@/components/ui/spinner"
import {
  ApiProblemError,
  renameConversation,
  ValidationProblemError,
} from "@/lib/api"
import { updateConversationCache } from "@/lib/conversation-cache"
import type { Conversation } from "@/types/chat"

const renameConversationSchema = z.object({
  name: z
    .string()
    .trim()
    .min(1, "Vui lòng nhập tên nhóm.")
    .max(100, "Tên nhóm tối đa 100 ký tự."),
})

type RenameConversationValues = z.infer<typeof renameConversationSchema>

export function RenameConversationDialog({
  conversation,
  open,
  onOpenChange,
}: {
  conversation: Conversation
  open: boolean
  onOpenChange: (open: boolean) => void
}) {
  const queryClient = useQueryClient()
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<RenameConversationValues>({
    resolver: zodResolver(renameConversationSchema),
    values: { name: conversation.name ?? "" },
  })

  const onSubmit = async (values: RenameConversationValues) => {
    try {
      const result = await renameConversation({
        conversationId: conversation.id,
        name: values.name,
      })
      updateConversationCache(queryClient, conversation.id, (current) => ({
        ...current,
        name: result.name,
        updatedAt: result.updatedAt,
      }))
      toast.success("Đã đổi tên nhóm.")
      onOpenChange(false)
    } catch (error) {
      if (error instanceof ValidationProblemError && error.problem.errors) {
        const message = error.problem.errors.Name?.[0]
        if (message) setError("name", { message })
        return
      }
      if (error instanceof ApiProblemError) {
        toast.error(error.message)
        return
      }
      console.error("Lỗi đổi tên hội thoại:", error)
    }
  }

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-w-[43rem] gap-0 overflow-hidden p-0">
        <DialogHeader className="border-b px-6 py-5">
          <DialogTitle>Đổi tên nhóm</DialogTitle>
          <DialogDescription>
            Tên mới sẽ hiển thị cho tất cả thành viên trong hội thoại.
          </DialogDescription>
        </DialogHeader>
        <DialogBody>
          <form id="rename-conversation-form" onSubmit={handleSubmit(onSubmit)}>
            <FieldGroup>
              <Field data-invalid={Boolean(errors.name)}>
                <FieldLabel htmlFor="rename-conversation-name">
                  Tên nhóm
                </FieldLabel>
                <Input
                  id="rename-conversation-name"
                  aria-label="Tên nhóm"
                  aria-invalid={Boolean(errors.name)}
                  disabled={isSubmitting}
                  autoFocus
                  {...register("name")}
                />
                <FieldError errors={[errors.name]} />
              </Field>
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
            form="rename-conversation-form"
            disabled={isSubmitting}
          >
            {isSubmitting ? <Spinner data-icon="inline-start" /> : null}
            {isSubmitting ? "Đang lưu..." : "Lưu thay đổi"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
