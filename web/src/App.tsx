import { lazy, Suspense, type ReactNode } from "react"
import { useQuery } from "@tanstack/react-query"
import { Navigate, Route, Routes, useLocation } from "react-router-dom"

import { Spinner } from "@/components/ui/spinner"
import { getSession } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"

const ChatPage = lazy(() =>
  import("@/pages/chat/chat-page").then((module) => ({
    default: module.ChatPage,
  }))
)
const LoginPage = lazy(() =>
  import("@/pages/login/login-page").then((module) => ({
    default: module.LoginPage,
  }))
)
const InvitePage = lazy(() =>
  import("@/pages/invite/invite-page").then((module) => ({
    default: module.InvitePage,
  }))
)

function PageLoader() {
  return (
    <div
      className="flex min-h-svh items-center justify-center"
      aria-label="Đang tải ứng dụng"
    >
      <Spinner />
    </div>
  )
}

function ProtectedRoute({
  children,
}: {
  children: (session: Awaited<ReturnType<typeof getSession>>) => ReactNode
}) {
  const location = useLocation()
  const sessionQuery = useQuery({
    queryKey: queryKeys.session,
    queryFn: getSession,
  })

  if (sessionQuery.isPending) {
    return <PageLoader />
  }

  if (sessionQuery.isError) {
    return (
      <Navigate
        to="/login"
        replace
        state={{ from: `${location.pathname}${location.search}` }}
      />
    )
  }
  return children(sessionQuery.data)
}

export function App() {
  return (
    <Suspense fallback={<PageLoader />}>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route
          path="/chat/:conversationId?"
          element={
            <ProtectedRoute>
              {(session) => <ChatPage session={session} />}
            </ProtectedRoute>
          }
        />
        <Route
          path="/invite/:token"
          element={
            <ProtectedRoute>
              {(session) => <InvitePage session={session} />}
            </ProtectedRoute>
          }
        />
        <Route path="*" element={<Navigate to="/chat" replace />} />
      </Routes>
    </Suspense>
  )
}

export default App
