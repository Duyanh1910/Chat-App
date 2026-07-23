import { useCallback, useState } from "react"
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
import { Input } from "@/components/ui/input"
import { Spinner } from "@/components/ui/spinner"
import { ToggleGroup, ToggleGroupItem } from "@/components/ui/toggle-group"
import { ApiProblemError, ValidationProblemError } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import { conversationStore } from "@/lib/stores/conversation-store"
import type { Conversation, ConversationType } from "@/types/chat"
import { UserSelectionTable } from "./user-selection-table"

const conversationSchema = z
  .object({
    type: z.enum(["Direct", "Group"]),
    name: z.string().trim().max(100, "Tên hội thoại tối đa 100 ký tự."),
    participantIds: z.array(z.string()),
  })
  .superRefine((value, context) => {
    if (value.type === "Direct" && value.participantIds.length !== 1) {
      context.addIssue({
        code: "custom",
        path: ["participantIds"],
        message: "Hội thoại trực tiếp cần chọn đúng một user.",
      })
    }
    if (value.type === "Group" && value.participantIds.length < 2) {
      context.addIssue({
        code: "custom",
        path: ["participantIds"],
        message: "Nhóm chat cần chọn ít nhất hai user.",
      })
    }
    if (value.type === "Group" && !value.name) {
      context.addIssue({
        code: "custom",
        path: ["name"],
        message: "Vui lòng nhập tên nhóm.",
      })
    }
  })

type ConversationFormValues = z.infer<typeof conversationSchema>

interface CreateConversationDialogProps {
  open: boolean
  onOpenChange: (open: boolean) => void
  onSaved?: (conversation: Conversation) => void | Promise<void>
}

export function CreateConversationDialog({
  open,
  onOpenChange,
  onSaved,
}: CreateConversationDialogProps) {
  const queryClient = useQueryClient()
  const [search, setSearch] = useState("")
  const [page, setPage] = useState(1)
  const {
    control,
    register,
    handleSubmit,
    setError,
    setValue,
    formState: { errors, isSubmitting },
  } = useForm<ConversationFormValues>({
    resolver: zodResolver(conversationSchema),
    defaultValues: {
      type: "Direct",
      name: "",
      participantIds: [],
    },
  })
  const type = useWatch({ control, name: "type" })
  const participantIds = useWatch({ control, name: "participantIds" })

  const onSubmit = async (values: ConversationFormValues) => {
    try {
      const saved = await conversationStore.create({
        type: values.type,
        name: values.type === "Group" ? values.name : null,
        participantIds: values.participantIds,
      })
      void queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      toast.success("Đã tạo hội thoại mới.")
      if (onSaved) await onSaved(saved)
      onOpenChange(false)
    } catch (error) {
      if (error instanceof ValidationProblemError && error.problem.errors) {
        Object.entries(error.problem.errors).forEach(([key, messages]) => {
          const field =
            `${key.charAt(0).toLowerCase()}${key.slice(1)}` as keyof ConversationFormValues
          setError(field, { message: messages[0] })
        })
        return
      }
      if (error instanceof ApiProblemError) {
        toast.error(error.message)
        return
      }
      console.error("Lỗi tạo hội thoại:", error)
    }
  }

  const handleTypeChange = useCallback(
    (values: string[]) => {
      const nextType = values.at(-1) as ConversationType | undefined
      if (!nextType) return
      setValue("type", nextType, { shouldValidate: true })
      setValue("participantIds", [], { shouldValidate: true })
    },
    [setValue]
  )

  const handleSelectionChange = useCallback(
    (ids: string[]) =>
      setValue("participantIds", ids, { shouldValidate: true }),
    [setValue]
  )

  const handleSearchChange = useCallback((value: string) => {
    setSearch(value)
    setPage(1)
  }, [])

  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent className="max-h-[90svh] max-w-3xl gap-0 overflow-hidden p-0">
        <DialogHeader className="border-b px-6 py-5">
          <DialogTitle>Tạo hội thoại</DialogTitle>
          <DialogDescription>
            Chọn hội thoại trực tiếp hoặc tạo một nhóm mới với nhiều thành viên.
          </DialogDescription>
        </DialogHeader>

        <DialogBody>
          <form id="conversation-form" onSubmit={handleSubmit(onSubmit)}>
            <FieldGroup>
              <Field>
                <FieldLabel>Loại hội thoại</FieldLabel>
                <ToggleGroup
                  value={[type]}
                  onValueChange={handleTypeChange}
                  variant="outline"
                  spacing={2}
                >
                  <ToggleGroupItem value="Direct">Trực tiếp</ToggleGroupItem>
                  <ToggleGroupItem value="Group">Nhóm</ToggleGroupItem>
                </ToggleGroup>
              </Field>

              {type === "Group" ? (
                <Field data-invalid={Boolean(errors.name)}>
                  <FieldLabel htmlFor="conversation-name">Tên nhóm</FieldLabel>
                  <Input
                    id="conversation-name"
                    aria-label="Tên nhóm"
                    aria-invalid={Boolean(errors.name)}
                    disabled={isSubmitting}
                    {...register("name")}
                  />
                  <FieldError errors={[errors.name]} />
                </Field>
              ) : null}

              <Field data-invalid={Boolean(errors.participantIds)}>
                <FieldLabel>Thành viên</FieldLabel>
                <UserSelectionTable
                  conversationType={type}
                  selectedIds={participantIds}
                  onSelectionChange={handleSelectionChange}
                  search={search}
                  onSearchChange={handleSearchChange}
                  page={page}
                  onPageChange={setPage}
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
            onClick={() => onOpenChange(false)}
            disabled={isSubmitting}
          >
            Hủy
          </Button>
          <Button
            type="submit"
            form="conversation-form"
            disabled={isSubmitting}
          >
            {isSubmitting ? <Spinner data-icon="inline-start" /> : null}
            {isSubmitting ? "Đang tạo..." : "Tạo hội thoại"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
