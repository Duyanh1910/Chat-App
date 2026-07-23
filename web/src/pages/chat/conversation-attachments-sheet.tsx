import { useState } from "react"
import { keepPreviousData, useQuery } from "@tanstack/react-query"
import {
  ChevronLeftIcon,
  ChevronRightIcon,
  DownloadIcon,
  FileIcon,
  FileWarningIcon,
  PaperclipIcon,
} from "lucide-react"

import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import {
  Empty,
  EmptyContent,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty"
import {
  Pagination,
  PaginationContent,
  PaginationItem,
} from "@/components/ui/pagination"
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
import { Skeleton } from "@/components/ui/skeleton"
import { getConversationAttachments } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import type { ConversationAttachment } from "@/types/chat"

const attachmentPageSize = 20
const attachmentDateFormatter = new Intl.DateTimeFormat("vi-VN", {
  dateStyle: "medium",
  timeStyle: "short",
})

function formatFileSize(bytes: number): string {
  if (bytes < 1024) return `${bytes} B`
  if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`
  return `${(bytes / (1024 * 1024)).toFixed(1)} MB`
}

function formatAttachmentDate(value: string): string {
  return attachmentDateFormatter.format(new Date(value))
}

function AttachmentListItem({
  attachment,
}: {
  attachment: ConversationAttachment
}) {
  const isImage = attachment.contentType.startsWith("image/")

  return (
    <Button
      variant="ghost"
      className="h-auto w-full justify-start px-2 py-2"
      render={
        <a
          href={attachment.downloadUrl}
          download={attachment.fileName}
          aria-label={`Tải xuống ${attachment.fileName}`}
        />
      }
    >
      {isImage ? (
        <img
          src={attachment.downloadUrl}
          alt=""
          className="size-12 shrink-0 rounded-md object-cover"
          loading="lazy"
        />
      ) : (
        <FileIcon data-icon="inline-start" />
      )}
      <span className="flex min-w-0 flex-1 flex-col items-start gap-0.5">
        <span className="w-full truncate text-left font-medium">
          {attachment.fileName}
        </span>
        <span className="text-xs font-normal text-muted-foreground">
          {formatFileSize(attachment.fileSize)} ·{" "}
          {formatAttachmentDate(attachment.createdAt)}
        </span>
      </span>
      <DownloadIcon data-icon="inline-end" />
    </Button>
  )
}

function AttachmentListSkeleton() {
  return (
    <div className="flex flex-col gap-2 p-4">
      {Array.from({ length: 5 }, (_, index) => (
        <Skeleton key={index} className="h-16 w-full" />
      ))}
    </div>
  )
}

export function ConversationAttachmentsSheet({
  conversationId,
}: {
  conversationId: string
}) {
  const [open, setOpen] = useState(false)
  const [page, setPage] = useState(1)
  const attachmentsQuery = useQuery({
    queryKey: queryKeys.conversationAttachmentsPage(
      conversationId,
      page,
      attachmentPageSize
    ),
    queryFn: () =>
      getConversationAttachments({
        conversationId,
        page,
        perPage: attachmentPageSize,
      }),
    enabled: open,
    placeholderData: keepPreviousData,
  })
  const totalPages = Math.max(
    1,
    Math.ceil((attachmentsQuery.data?.total ?? 0) / attachmentPageSize)
  )

  const handleOpenChange = (nextOpen: boolean) => {
    setOpen(nextOpen)
    if (!nextOpen) setPage(1)
  }

  return (
    <Sheet open={open} onOpenChange={handleOpenChange}>
      <SheetTrigger
        render={
          <Button variant="ghost" size="icon" aria-label="Xem tệp đính kèm" />
        }
      >
        <PaperclipIcon />
      </SheetTrigger>
      <SheetContent className="sm:max-w-md">
        <SheetHeader>
          <SheetTitle>Tệp đính kèm</SheetTitle>
          <SheetDescription>
            Tất cả hình ảnh và tài liệu đã gửi trong hội thoại.
          </SheetDescription>
        </SheetHeader>
        <Separator />

        {attachmentsQuery.isPending ? <AttachmentListSkeleton /> : null}

        {attachmentsQuery.isError ? (
          <Empty className="border-0">
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <FileWarningIcon />
              </EmptyMedia>
              <EmptyTitle>Không tải được tệp</EmptyTitle>
              <EmptyDescription>
                Vui lòng kiểm tra kết nối và thử lại.
              </EmptyDescription>
            </EmptyHeader>
            <EmptyContent>
              <Button
                variant="outline"
                onClick={() => void attachmentsQuery.refetch()}
              >
                Thử lại
              </Button>
            </EmptyContent>
          </Empty>
        ) : null}

        {attachmentsQuery.data?.items.length === 0 ? (
          <Empty className="border-0">
            <EmptyHeader>
              <EmptyMedia variant="icon">
                <PaperclipIcon />
              </EmptyMedia>
              <EmptyTitle>Chưa có tệp đính kèm</EmptyTitle>
              <EmptyDescription>
                Hình ảnh và tài liệu được gửi sẽ xuất hiện tại đây.
              </EmptyDescription>
            </EmptyHeader>
          </Empty>
        ) : null}

        {attachmentsQuery.data && attachmentsQuery.data.items.length > 0 ? (
          <>
            <ScrollArea className="min-h-0 flex-1">
              <div className="flex flex-col gap-1 p-4">
                {attachmentsQuery.data.items.map((attachment) => (
                  <AttachmentListItem
                    key={attachment.id}
                    attachment={attachment}
                  />
                ))}
              </div>
            </ScrollArea>
            <Separator />
            <SheetFooter className="mt-0">
              <Pagination>
                <PaginationContent>
                  <PaginationItem>
                    <Button
                      variant="ghost"
                      size="sm"
                      disabled={page === 1 || attachmentsQuery.isFetching}
                      onClick={() => setPage((current) => current - 1)}
                    >
                      <ChevronLeftIcon data-icon="inline-start" />
                      Trước
                    </Button>
                  </PaginationItem>
                  <PaginationItem>
                    <Badge variant="outline">
                      {page} / {totalPages}
                    </Badge>
                  </PaginationItem>
                  <PaginationItem>
                    <Button
                      variant="ghost"
                      size="sm"
                      disabled={
                        !attachmentsQuery.data?.has_next ||
                        attachmentsQuery.isFetching
                      }
                      onClick={() => setPage((current) => current + 1)}
                    >
                      Sau
                      <ChevronRightIcon data-icon="inline-end" />
                    </Button>
                  </PaginationItem>
                </PaginationContent>
              </Pagination>
            </SheetFooter>
          </>
        ) : null}
      </SheetContent>
    </Sheet>
  )
}
