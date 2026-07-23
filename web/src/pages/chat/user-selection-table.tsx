import { useMemo } from "react"
import { useQuery } from "@tanstack/react-query"
import {
  flexRender,
  getCoreRowModel,
  useReactTable,
  type ColumnDef,
  type PaginationState,
  type RowSelectionState,
} from "@tanstack/react-table"
import { SearchIcon } from "lucide-react"

import { Badge } from "@/components/ui/badge"
import { Button } from "@/components/ui/button"
import { Checkbox } from "@/components/ui/checkbox"
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group"
import { Skeleton } from "@/components/ui/skeleton"
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table"
import { getUsers } from "@/lib/api"
import { queryKeys } from "@/lib/query-keys"
import type { ConversationType, UserListItem } from "@/types/chat"

interface UserSelectionTableProps {
  conversationType: ConversationType
  selectedIds: string[]
  onSelectionChange: (ids: string[]) => void
  search: string
  onSearchChange: (value: string) => void
  page: number
  onPageChange: (page: number) => void
  disabledIds?: readonly string[]
}

const noDisabledUserIds: readonly string[] = []

export function UserSelectionTable({
  conversationType,
  selectedIds,
  onSelectionChange,
  search,
  onSearchChange,
  page,
  onPageChange,
  disabledIds = noDisabledUserIds,
}: UserSelectionTableProps) {
  const pageSize = 6
  const usersQuery = useQuery({
    queryKey: queryKeys.users(search, page, pageSize),
    queryFn: () => getUsers({ search, page, perPage: pageSize }),
  })
  const data = useMemo(() => usersQuery.data?.items ?? [], [usersQuery.data])
  const rowSelection = useMemo<RowSelectionState>(
    () => Object.fromEntries(selectedIds.map((id) => [id, true])),
    [selectedIds]
  )
  const disabledIdSet = useMemo(() => new Set(disabledIds), [disabledIds])

  const columns = useMemo<ColumnDef<UserListItem>[]>(
    () => [
      {
        id: "select",
        header: ({ table }) =>
          conversationType === "Group" ? (
            <Checkbox
              aria-label="Chọn tất cả user trên trang"
              checked={table.getIsAllPageRowsSelected()}
              onCheckedChange={(checked) =>
                table.toggleAllPageRowsSelected(checked === true)
              }
            />
          ) : null,
        cell: ({ row }) => (
          <Checkbox
            aria-label={`Chọn ${row.original.username}`}
            checked={row.getIsSelected()}
            disabled={disabledIdSet.has(row.original.id)}
            onCheckedChange={(checked) => {
              if (conversationType === "Direct") {
                onSelectionChange(checked === true ? [row.original.id] : [])
                return
              }
              row.toggleSelected(checked === true)
            }}
          />
        ),
      },
      {
        accessorKey: "username",
        header: "Tên hiển thị",
        cell: ({ row }) => (
          <div className="flex items-center gap-2">
            <span className="font-medium">{row.original.username}</span>
            {disabledIdSet.has(row.original.id) ? (
              <Badge variant="secondary">Đã tham gia</Badge>
            ) : null}
          </div>
        ),
      },
      {
        accessorKey: "email",
        header: "Email",
      },
    ],
    [conversationType, disabledIdSet, onSelectionChange]
  )

  const pagination = useMemo<PaginationState>(
    () => ({ pageIndex: page - 1, pageSize }),
    [page]
  )
  const table = useReactTable({
    data,
    columns,
    getCoreRowModel: getCoreRowModel(),
    getRowId: (row) => row.id,
    manualPagination: true,
    pageCount: usersQuery.data
      ? Math.ceil(usersQuery.data.total / pageSize)
      : -1,
    enableMultiRowSelection: conversationType === "Group",
    enableRowSelection: (row) => !disabledIdSet.has(row.original.id),
    state: { pagination, rowSelection },
    onPaginationChange: (updater) => {
      const next = typeof updater === "function" ? updater(pagination) : updater
      onPageChange(next.pageIndex + 1)
    },
    onRowSelectionChange: (updater) => {
      const next =
        typeof updater === "function" ? updater(rowSelection) : updater
      onSelectionChange(Object.keys(next).filter((id) => next[id]))
    },
  })

  return (
    <div className="flex flex-col gap-3">
      <InputGroup>
        <InputGroupAddon>
          <SearchIcon />
        </InputGroupAddon>
        <InputGroupInput
          aria-label="Tìm user"
          placeholder="Tìm theo tên hoặc email..."
          value={search}
          onChange={(event) => onSearchChange(event.target.value)}
        />
      </InputGroup>

      <div className="overflow-hidden rounded-lg border">
        <Table>
          <TableHeader>
            {table.getHeaderGroups().map((headerGroup) => (
              <TableRow key={headerGroup.id}>
                {headerGroup.headers.map((header) => (
                  <TableHead key={header.id}>
                    {header.isPlaceholder
                      ? null
                      : flexRender(
                          header.column.columnDef.header,
                          header.getContext()
                        )}
                  </TableHead>
                ))}
              </TableRow>
            ))}
          </TableHeader>
          <TableBody>
            {usersQuery.isPending
              ? Array.from({ length: 4 }).map((_, index) => (
                  <TableRow key={index}>
                    <TableCell colSpan={3}>
                      <Skeleton className="h-6 w-full" />
                    </TableCell>
                  </TableRow>
                ))
              : table.getRowModel().rows.map((row) => (
                  <TableRow
                    key={row.id}
                    data-state={row.getIsSelected() ? "selected" : undefined}
                  >
                    {row.getVisibleCells().map((cell) => (
                      <TableCell key={cell.id}>
                        {flexRender(
                          cell.column.columnDef.cell,
                          cell.getContext()
                        )}
                      </TableCell>
                    ))}
                  </TableRow>
                ))}
            {!usersQuery.isPending && table.getRowModel().rows.length === 0 ? (
              <TableRow>
                <TableCell
                  colSpan={3}
                  className="h-20 text-center text-muted-foreground"
                >
                  Không tìm thấy user phù hợp.
                </TableCell>
              </TableRow>
            ) : null}
          </TableBody>
        </Table>
      </div>

      <div className="flex items-center justify-between">
        <span className="text-sm text-muted-foreground">
          Đã chọn {selectedIds.length} user
        </span>
        <div className="flex gap-2">
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => table.previousPage()}
            disabled={!table.getCanPreviousPage()}
          >
            Trước
          </Button>
          <Button
            type="button"
            variant="outline"
            size="sm"
            onClick={() => table.nextPage()}
            disabled={!table.getCanNextPage()}
          >
            Sau
          </Button>
        </div>
      </div>
    </div>
  )
}
