import { useState } from "react"
import { zodResolver } from "@hookform/resolvers/zod"
import { CopyIcon } from "lucide-react"
import { useForm } from "react-hook-form"
import { toast } from "sonner"
import { z } from "zod"

import { Badge } from "@/components/ui/badge"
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
  FieldDescription,
  FieldError,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field"
import {
  InputGroup,
  InputGroupAddon,
  InputGroupButton,
  InputGroupInput,
} from "@/components/ui/input-group"
import { Input } from "@/components/ui/input"
import { Spinner } from "@/components/ui/spinner"
import {
  ApiProblemError,
  createInvitationLink,
  ValidationProblemError,
} from "@/lib/api"
import type { ConversationInvitationLink } from "@/types/chat"

const invitationLinkSchema = z.object({
  expiresAt: z
    .string()
    .refine(
      (value) => value === "" || new Date(value).getTime() > Date.now(),
      "Thời gian hết hạn phải ở trong tương lai."
    ),
  maxUses: z
    .string()
    .trim()
    .refine(
      (value) => value === "" || (/^\d+$/.test(value) && Number(value) > 0),
      "Số lượt sử dụng phải là số nguyên lớn hơn 0."
    ),
})

type InvitationLinkFormValues = z.infer<typeof invitationLinkSchema>

const invitationExpiryFormatter = new Intl.DateTimeFormat("vi-VN", {
  dateStyle: "medium",
  timeStyle: "short",
})

interface CreateInvitationLinkDialogProps {
  conversationId: string
  open: boolean
  onOpenChange: (open: boolean) => void
}

function formatInvitationExpiry(value: string): string {
  return invitationExpiryFormatter.format(new Date(value))
}

function getAbsoluteInvitationUrl(invitationUrl: string): string {
  return new URL(invitationUrl, window.location.origin).toString()
}

export function CreateInvitationLinkDialog({
  conversationId,
  open,
  onOpenChange,
}: CreateInvitationLinkDialogProps) {
  const [invitation, setInvitation] =
    useState<ConversationInvitationLink | null>(null)
  const {
    register,
    handleSubmit,
    reset,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<InvitationLinkFormValues>({
    resolver: zodResolver(invitationLinkSchema),
    defaultValues: {
      expiresAt: "",
      maxUses: "",
    },
  })
  const invitationUrl = invitation
    ? getAbsoluteInvitationUrl(invitation.invitationUrl)
    : ""

  const handleOpenChange = (nextOpen: boolean) => {
    if (!nextOpen && isSubmitting) return
    if (!nextOpen) {
      setInvitation(null)
      reset()
    }
    onOpenChange(nextOpen)
  }

  const onSubmit = async (values: InvitationLinkFormValues) => {
    try {
      const createdInvitation = await createInvitationLink({
        conversationId,
        expiresAt:
          values.expiresAt === ""
            ? null
            : new Date(values.expiresAt).toISOString(),
        maxUses: values.maxUses === "" ? null : Number(values.maxUses),
      })
      setInvitation(createdInvitation)
      toast.success("Đã tạo liên kết mời.")
    } catch (error) {
      if (error instanceof ValidationProblemError && error.problem.errors) {
        Object.entries(error.problem.errors).forEach(([key, messages]) => {
          const field = `${key.charAt(0).toLowerCase()}${key.slice(1)}`
          if (field === "expiresAt" || field === "maxUses") {
            setError(field, { message: messages[0] })
          }
        })
        return
      }
      if (error instanceof ApiProblemError) {
        toast.error(error.message)
        return
      }
      console.error("Lỗi tạo liên kết mời:", error)
    }
  }

  const copyInvitationUrl = async () => {
    try {
      await navigator.clipboard.writeText(invitationUrl)
      toast.success("Đã sao chép liên kết mời.")
    } catch {
      toast.error("Không thể sao chép liên kết mời.")
    }
  }

  return (
    <Dialog open={open} onOpenChange={handleOpenChange}>
      <DialogContent className="max-w-[43rem] gap-0 overflow-hidden p-0">
        <DialogHeader className="border-b px-6 py-5">
          <DialogTitle>Tạo liên kết mời</DialogTitle>
          <DialogDescription>
            {invitation
              ? "Sao chép và gửi liên kết này cho người bạn muốn mời vào nhóm."
              : "Thiết lập thời hạn và số lượt sử dụng cho liên kết mời vào nhóm."}
          </DialogDescription>
        </DialogHeader>

        <DialogBody>
          {invitation ? (
            <FieldGroup>
              <Field>
                <FieldLabel htmlFor="invitation-link-result">
                  Liên kết mời
                </FieldLabel>
                <InputGroup>
                  <InputGroupInput
                    id="invitation-link-result"
                    aria-label="Liên kết mời"
                    value={invitationUrl}
                    readOnly
                  />
                  <InputGroupAddon align="inline-end">
                    <InputGroupButton
                      size="icon-xs"
                      aria-label="Sao chép liên kết mời"
                      onClick={() => void copyInvitationUrl()}
                    >
                      <CopyIcon />
                    </InputGroupButton>
                  </InputGroupAddon>
                </InputGroup>
                <FieldDescription>
                  Bất kỳ ai có liên kết đều có thể gửi yêu cầu tham gia nhóm.
                </FieldDescription>
              </Field>

              <div className="flex flex-wrap items-center gap-2">
                <Badge variant="secondary">Đang hoạt động</Badge>
                <span className="text-sm text-muted-foreground">
                  Hết hạn {formatInvitationExpiry(invitation.expiresAt)} ·{" "}
                  {invitation.maxUses === null
                    ? "Không giới hạn lượt dùng"
                    : `Tối đa ${invitation.maxUses} lượt dùng`}
                </span>
              </div>
            </FieldGroup>
          ) : (
            <form id="invitation-link-form" onSubmit={handleSubmit(onSubmit)}>
              <FieldGroup className="grid gap-5 sm:grid-cols-2">
                <Field data-invalid={Boolean(errors.expiresAt)}>
                  <FieldLabel htmlFor="invitation-expires-at">
                    Thời gian hết hạn
                  </FieldLabel>
                  <Input
                    id="invitation-expires-at"
                    type="datetime-local"
                    aria-label="Thời gian hết hạn"
                    aria-invalid={Boolean(errors.expiresAt)}
                    disabled={isSubmitting}
                    {...register("expiresAt")}
                  />
                  <FieldDescription>
                    Bỏ trống để liên kết hết hạn sau 7 ngày.
                  </FieldDescription>
                  <FieldError errors={[errors.expiresAt]} />
                </Field>

                <Field data-invalid={Boolean(errors.maxUses)}>
                  <FieldLabel htmlFor="invitation-max-uses">
                    Giới hạn lượt dùng
                  </FieldLabel>
                  <Input
                    id="invitation-max-uses"
                    type="number"
                    inputMode="numeric"
                    min={1}
                    step={1}
                    placeholder="Không giới hạn"
                    aria-label="Giới hạn lượt dùng"
                    aria-invalid={Boolean(errors.maxUses)}
                    disabled={isSubmitting}
                    {...register("maxUses")}
                  />
                  <FieldDescription>
                    Bỏ trống nếu không muốn giới hạn số người tham gia.
                  </FieldDescription>
                  <FieldError errors={[errors.maxUses]} />
                </Field>
              </FieldGroup>
            </form>
          )}
        </DialogBody>

        <DialogFooter className="m-0 rounded-none border-t px-6 py-4">
          {invitation ? (
            <Button type="button" onClick={() => handleOpenChange(false)}>
              Đóng
            </Button>
          ) : (
            <>
              <Button
                type="button"
                variant="outline"
                onClick={() => handleOpenChange(false)}
                disabled={isSubmitting}
              >
                Hủy
              </Button>
              <Button
                type="submit"
                form="invitation-link-form"
                disabled={isSubmitting}
              >
                {isSubmitting ? <Spinner data-icon="inline-start" /> : null}
                {isSubmitting ? "Đang tạo..." : "Tạo liên kết"}
              </Button>
            </>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}
