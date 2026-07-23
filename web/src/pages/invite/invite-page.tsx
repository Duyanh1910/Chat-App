import { useMutation } from "@tanstack/react-query"
import { LogInIcon, MessageCircleMoreIcon, UserPlusIcon } from "lucide-react"
import { useNavigate, useParams } from "react-router-dom"

import { Avatar, AvatarFallback } from "@/components/ui/avatar"
import { Button } from "@/components/ui/button"
import {
  Card,
  CardContent,
  CardDescription,
  CardFooter,
  CardHeader,
  CardTitle,
} from "@/components/ui/card"
import { Spinner } from "@/components/ui/spinner"
import { ApiProblemError, joinInvitationLink } from "@/lib/api"
import { queryClient } from "@/lib/query-client"
import { queryKeys } from "@/lib/query-keys"
import type { Session } from "@/types/chat"
import { getInitials } from "@/pages/chat/chat-helpers"

function getJoinError(error: unknown): string {
  if (!(error instanceof ApiProblemError)) {
    return "Không thể tham gia hội thoại. Vui lòng thử lại."
  }

  if (error.problem.status === 404) {
    return "Liên kết mời không tồn tại hoặc đã bị thu hồi."
  }
  if (error.problem.status === 409) {
    return "Bạn đã là thành viên của hội thoại này."
  }
  if (error.problem.status === 400) {
    return "Liên kết mời đã hết hạn hoặc hết lượt sử dụng."
  }
  return error.message
}

export function InvitePage({ session }: { session: Session }) {
  const navigate = useNavigate()
  const { token = "" } = useParams()
  const joinMutation = useMutation({
    mutationFn: () => joinInvitationLink(token),
    onSuccess: async (result) => {
      await queryClient.invalidateQueries({ queryKey: queryKeys.conversations })
      await queryClient.invalidateQueries({
        queryKey: queryKeys.conversation(result.conversationId),
      })
      navigate(`/chat/${result.conversationId}`, { replace: true })
    },
  })

  return (
    <main className="flex min-h-svh items-center justify-center bg-muted/30 p-4">
      <Card className="w-full max-w-md">
        <CardHeader>
          <div className="mb-2 flex size-11 items-center justify-center rounded-full bg-primary text-primary-foreground">
            <UserPlusIcon />
          </div>
          <CardTitle>Lời mời tham gia hội thoại</CardTitle>
          <CardDescription>
            Bạn đã nhận được một liên kết mời vào nhóm trên ChatApp.
          </CardDescription>
        </CardHeader>
        <CardContent className="flex flex-col gap-4">
          <div className="flex items-center gap-3 rounded-lg border p-3">
            <Avatar>
              <AvatarFallback>{getInitials(session.username)}</AvatarFallback>
            </Avatar>
            <div className="min-w-0">
              <p className="truncate font-medium">{session.username}</p>
              <p className="truncate text-xs text-muted-foreground">
                {session.email}
              </p>
            </div>
          </div>
          {joinMutation.isError ? (
            <p role="alert" className="text-sm text-destructive">
              {getJoinError(joinMutation.error)}
            </p>
          ) : null}
        </CardContent>
        <CardFooter className="flex gap-2">
          <Button
            variant="outline"
            className="flex-1"
            onClick={() => navigate("/chat")}
            disabled={joinMutation.isPending}
          >
            <MessageCircleMoreIcon data-icon="inline-start" />
            Về ChatApp
          </Button>
          <Button
            className="flex-1"
            onClick={() => joinMutation.mutate()}
            disabled={!token || joinMutation.isPending}
          >
            {joinMutation.isPending ? (
              <Spinner data-icon="inline-start" />
            ) : (
              <LogInIcon data-icon="inline-start" />
            )}
            {joinMutation.isPending ? "Đang tham gia..." : "Tham gia nhóm"}
          </Button>
        </CardFooter>
      </Card>
    </main>
  )
}
