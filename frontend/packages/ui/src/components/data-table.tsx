import type { ReactNode } from 'react'
import { cn } from '@locora/utils'
import { Table, TableBody, TableCell, TableHead, TableHeader, TableRow } from './table'
import { EmptyState, ErrorState } from './feedback'
import { Skeleton } from './skeleton'

export interface DataTableColumn<T> {
  key: string
  header: string
  render: (row: T) => ReactNode
  className?: string | undefined
  /** Hidden on narrow viewports; keeps mobile tables readable. */
  hideOnMobile?: boolean
}

interface DataTableProps<T> {
  columns: readonly DataTableColumn<T>[]
  rows: readonly T[]
  rowKey: (row: T) => string
  isLoading?: boolean
  error?: string | null | undefined
  onRetry?: () => void
  emptyTitle?: string | undefined
  emptyDescription?: string | undefined
  emptyAction?: { label: string; onClick: () => void }
  onRowClick?: (row: T) => void
  className?: string | undefined
}

export function DataTable<T>({
  columns,
  rows,
  rowKey,
  isLoading,
  error,
  onRetry,
  emptyTitle = 'Nothing here yet',
  emptyDescription,
  emptyAction,
  onRowClick,
  className,
}: DataTableProps<T>) {
  if (isLoading) {
    return (
      <div className={cn('rounded-card border border-border bg-card', className)} aria-hidden>
        <div className="border-b border-border px-4 py-3">
          <Skeleton className="h-4 w-40" />
        </div>
        <div className="divide-y divide-border">
          {Array.from({ length: 5 }).map((_, rowIndex) => (
            <div key={rowIndex} className="flex items-center gap-4 px-4 py-3.5">
              {columns.map((column, columnIndex) => (
                <div
                  key={column.key}
                  className={cn('flex-1', column.hideOnMobile && 'hidden sm:block')}
                >
                  <Skeleton className={columnIndex === 0 ? 'h-4 w-3/5' : 'h-4 w-2/5'} />
                </div>
              ))}
            </div>
          ))}
        </div>
      </div>
    )
  }

  if (error) {
    return <ErrorState message={error} onRetry={onRetry} className={className} />
  }

  if (rows.length === 0) {
    return (
      <EmptyState
        title={emptyTitle}
        description={emptyDescription}
        action={emptyAction}
        className={className}
      />
    )
  }

  return (
    <Table className={className}>
      <TableHeader>
        <TableRow>
          {columns.map((column) => (
            <TableHead
              key={column.key}
              className={cn(column.className, column.hideOnMobile && 'hidden sm:table-cell')}
            >
              {column.header}
            </TableHead>
          ))}
        </TableRow>
      </TableHeader>
      <TableBody>
        {rows.map((row) => (
          <TableRow
            key={rowKey(row)}
            onClick={onRowClick ? () => onRowClick(row) : undefined}
            className={onRowClick ? 'cursor-pointer' : undefined}
          >
            {columns.map((column) => (
              <TableCell
                key={column.key}
                className={cn(column.className, column.hideOnMobile && 'hidden sm:table-cell')}
              >
                {column.render(row)}
              </TableCell>
            ))}
          </TableRow>
        ))}
      </TableBody>
    </Table>
  )
}
